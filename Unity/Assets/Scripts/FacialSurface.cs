using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gladiators {
    internal sealed partial class FighterView {
        // The depth buffer loses an arm behind the near sleeve. Approximate
        // the missing part of the ambient hemisphere with the final skeleton
        // in mesh space, so a camera cut or stage turn cannot detach it.
        const string BodyShelterName="_BodyShelter";
        readonly Vector4[] shelterVolumes=new Vector4[9];
        static Vector4 Occluder(Vector3 p,float radius)=>new Vector4(p.x,p.y,p.z,radius);
        void TorsoShelter(Vector3 pelvis,Vector3 chest,Vector3 head,float build){
            shelterVolumes[0]=Occluder(Vector3.LerpUnclamped(pelvis,chest,.21f),.174f*build);
            shelterVolumes[1]=Occluder(Vector3.LerpUnclamped(pelvis,chest,.88f),.192f*build);
            shelterVolumes[2]=Occluder(head,.112f);
        }
        void LimbShelter(int side,Vector3 shoulder,Vector3 elbow,Vector3 wrist,Vector3 hip,Vector3 knee,float build){
            int slot=3+3*side;
            shelterVolumes[slot]=Occluder(Vector3.LerpUnclamped(shoulder,elbow,.57f),.087f*build);
            shelterVolumes[slot+1]=Occluder(Vector3.LerpUnclamped(elbow,wrist,.63f),.078f*build);
            shelterVolumes[slot+2]=Occluder(Vector3.LerpUnclamped(hip,knee,.68f),.115f*build);
        }
        // Match Unity's attribute order within stream 2. Keep all source
        // precision and the exact bind data for the sculpt and depth passes.
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        struct SurfaceBind {
            public Color32 color;
            public Vector2 uv;
            public Vector3 position,normal;
            public Vector4 field;
        }
        static readonly VertexAttributeDescriptor[] SurfaceLayout={
            new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3,0),
            new VertexAttributeDescriptor(VertexAttribute.Normal,VertexAttributeFormat.Float32,3,1),
            new VertexAttributeDescriptor(VertexAttribute.Color,VertexAttributeFormat.UNorm8,4,2),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,2,2),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord1,VertexAttributeFormat.Float32,3,2),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord2,VertexAttributeFormat.Float32,3,2),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord3,VertexAttributeFormat.Float32,4,2)
        };
        sealed partial class FieldBody {
            // Keep the authored skeleton and cloth connectivity. Subdivide the
            // rendered head only, using the same splits on both sides of a seam.
            struct Span {
                internal int a,b;
                internal Vector3 lift;
                // Scalar curvature follows the posed limb normals. Only
                // facial offsets are transformed by the head joint.
                internal float camber;
                internal bool body;
            }
            struct Expression {
                internal int i;
                internal float calibration;
                internal Vector3 rest,strain,breath,blink,flinch,track;
                internal Vector3 Pose(float effort,float inhale,float lids,float hit,float aim) =>
                    new Vector3(
                        rest.x+strain.x*effort+breath.x*inhale+blink.x*lids+flinch.x*hit+track.x*aim,
                        rest.y+strain.y*effort+breath.y*inhale+blink.y*lids+flinch.y*hit+track.y*aim,
                        rest.z+strain.z*effort+breath.z*inhale+blink.z*lids+flinch.z*hit+track.z*aim);
                internal Vector3 Shape(int j) => j==0?rest:j==1?strain:j==2?breath:j==3?blink:j==4?flinch:track;
            }
            Span[] spans;
            Expression[] expression,relief;
            Vector3[] portrait,shading;

            // Symmetric aggregate headforms derived from CDC/NIOSH RD-1013-2020-0.
            // See ArtSource/headforms for the mesh conversion and registration.
            static short[] headformDepth;
            static void LoadHeadforms(){
                if(headformDepth!=null)return;
                var atlas=Resources.Load<TextAsset>("Desktop/HeadformDepth");
                var bytes=atlas?atlas.bytes:null;
                if(bytes==null||bytes.Length!=5*65*136*2)throw new InvalidOperationException("Facial depth atlas missing or corrupt");
                var table=new short[5*65*136];
                Buffer.BlockCopy(bytes,0,table,0,bytes.Length);
                headformDepth=table;
            }
            static float HeadformZ(int page,float x,float y){
                x=Mathf.Min(63.999f,Mathf.Abs(x));y=Mathf.Clamp(y+98,0,134.999f);
                int i=(int)x,j=(int)y,k=(page*136+j)*65+i;
                float u=x-i,v=y-j;
                return .01f*((1-v)*((1-u)*headformDepth[k]+u*headformDepth[k+1])+
                    v*((1-u)*headformDepth[k+65]+u*headformDepth[k+66]));
            }
            // One vote per landmark, independent of vertex density. Compare
            // actual nose, cheek and jaw relief in the fighter's eye frame.
            static readonly Vector2[] profileSites={
                new Vector2(0,-14),new Vector2(0,-31),new Vector2(14,-34),
                new Vector2(28,-22),new Vector2(44,-27),new Vector2(46,-46),
                new Vector2(33,-62),new Vector2(15,-80),new Vector2(22,16)
            };
            static readonly int[] pupilSpan={59,62,71,62,67};
            static int ChooseHeadform(Vector3[] points,Vector3 origin,float unit,out float offset){
                offset=0;
                var totals=new float[profileSites.Length];
                var weights=new float[profileSites.Length];
                foreach(var point in points){
                    var p=(point-origin)*(1000/unit);
                    if(p.y< -88||p.y>24||Mathf.Abs(p.x)>54||Mathf.Abs(p.z)>45)continue;
                    var xy=new Vector2(Mathf.Abs(p.x),p.y);
                    for(int i=0;i<profileSites.Length;i++){
                        float d=(xy-profileSites[i]).sqrMagnitude;
                        if(d>=64)continue;
                        float w=(1-d/64)*(1-d/64);
                        totals[i]-=w*p.z;weights[i]+=w;
                    }
                }
                float best=float.PositiveInfinity;int winner=-1;
                for(int page=0;page<5;page++){
                    // The registration planes are approximate. Permit a small
                    // depth translation, without moving the eyes or scale.
                    int votes=0;float sum=0;
                    for(int i=0;i<profileSites.Length;i++){
                        if(weights[i]<.1f)continue;
                        var s=profileSites[i];
                        sum+=Mathf.Clamp(totals[i]/weights[i]-HeadformZ(page,s.x,s.y),-12,12);votes++;
                    }
                    if(votes<5)continue;
                    float bias=Mathf.Clamp(sum/votes,-8,8);
                    float cost=.092f*Mathf.Abs(unit*64-pupilSpan[page]);
                    for(int i=0;i<profileSites.Length;i++){
                        if(weights[i]<.1f)continue;
                        var s=profileSites[i];
                        float diff=HeadformZ(page,s.x,s.y)+bias-totals[i]/weights[i];
                        cost+=Mathf.Min(14,Mathf.Abs(diff))/votes;
                    }
                    if(cost<best){best=cost;winner=page;offset=bias;}
                }
                return winner;
            }
            // Move only the anterior plane. The eyes and mouth seam must stay
            // registered to the fighter's own texture. Fade away from hollow
            // regions, projecting equipment and unsupported silhouette samples.
            static float PlaneOffset(int page,float bias,Vector3 p){
                float x=Mathf.Abs(p.x),y=p.y;
                // Stop above the mandible. Jaw motion, beard edges and
                // chin straps have their own silhouettes below the lip.
                if(page<0||x>=56||y<=-70||y>=30)return 0;
                float target=HeadformZ(page,x,y);
                float error=target+bias+p.z;
                if(target< -34||Mathf.Abs(error)>=24)return 0;
                float dx=x-32;
                float rim=Ramp(1,3.5f,dx*dx/400+y*y/110);
                float mouth=Ramp(1,3.1f,x*x/576+(y+59)*(y+59)/49);
                float gate=Ramp(56,42,x)*Ramp(30,16,y)*Ramp(-70,-48,y)*rim*mouth;
                gate*=Ramp(-34,-22,target)*Ramp(24,13,Mathf.Abs(error));
                return gate*2.1f*error/Mathf.Sqrt(72+error*error);
            }

            // A millimetre of depth can buckle a slender triangle on an
            // eyelid or nostril. Feather out only the added depth around any
            // facet that would lose over a quarter of its projected area.
            // The spatial fade keeps both sides of UV splits together.
            static void ProtectContours(Vector3[] points,List<int> faces,List<int> active,int[] map,Expression[] shapes){
                float Offset(int vertex)=>map[vertex]>0?shapes[map[vertex]-1].calibration:0;
                Vector3 Exhale(int vertex){
                    if(map[vertex]==0)return Vector3.zero;
                    ref var e=ref shapes[map[vertex]-1];
                    return e.rest+e.strain-e.breath;
                }
                var keep=new List<Vector3>();
                foreach(int t in active){
                    int a=faces[t],b=faces[t+1],c=faces[t+2];
                    float da=Offset(a),db=Offset(b),dc=Offset(c);
                    if(da==db&&da==dc)continue;
                    var ab=points[b]-points[a];var ac=points[c]-points[a];
                    var area=Vector3.Cross(ab,ac);
                    if(area.sqrMagnitude<1e-14f)continue;
                    ab.z+=db-da;ac.z+=dc-da;
                    // Reserve room for jaw compression during a forceful
                    // exhale, even on facets which are stable at rest.
                    float neutral=Vector3.Dot(area,Vector3.Cross(ab,ac));
                    var daPose=Exhale(a);
                    ab+=Exhale(b)-daPose;ac+=Exhale(c)-daPose;
                    float flex=Vector3.Dot(area,Vector3.Cross(ab,ac));
                    if(neutral<.75f*area.sqrMagnitude||flex<.42f*area.sqrMagnitude)
                        keep.Add((points[a]+points[b]+points[c])/3);
                }
                for(int j=0;j<shapes.Length;j++){
                    ref var e=ref shapes[j];
                    if(e.calibration==0)continue;
                    float d=.000225f;
                    foreach(var p in keep)d=Mathf.Min(d,(points[e.i]-p).sqrMagnitude);
                    e.calibration*=Ramp(.000036f,.000225f,d);
                    e.rest.z+=e.calibration;
                }
            }

            // Bake the change in area-weighted normal for each shape once.
            // Use the same delta on both sides of a UV split, preserving
            // sculpted normals and avoiding a full mesh rebuild at each blink.
            static Expression[] BakeRelief(Vector3[] points,Vector3[] normals,List<int> faces,Expression[] shapes){
                int count=shapes.Length;
                var baked=new Expression[count];
                if(count==0)return baked;
                var weld=new Dictionary<Vector3,int>();
                var map=new int[points.Length];
                for(int j=0;j<count;j++){
                    int i=shapes[j].i;
                    if(!weld.TryGetValue(points[i],out int slot))weld.Add(points[i],slot=j+1);
                    map[i]=slot;
                }
                var active=new List<int>();
                for(int t=0;t<faces.Count;t+=3)
                    if((map[faces[t]]|map[faces[t+1]]|map[faces[t+2]])!=0)active.Add(t);
                ProtectContours(points,faces,active,map,shapes);
                var reference=new Vector3[count+1];
                var areas=new Vector3[count+1];
                var displaced=new Vector3[count+1];
                for(int ch=-1;ch<6;ch++){
                    Array.Clear(areas,0,areas.Length);
                    if(ch>=0)for(int j=0;j<count;j++)displaced[j+1]=shapes[j].Shape(ch);
                    foreach(int t in active){
                        int a=faces[t],b=faces[t+1],c=faces[t+2];
                        int u=map[a],v=map[b],w=map[c];
                        var p=points[a]+displaced[u];
                        // mm keeps small triangles clear of Vector3.normalize's epsilon.
                        var area=Vector3.Cross((points[b]+displaced[v]-p)*1000,(points[c]+displaced[w]-p)*1000);
                        areas[u]+=area;areas[v]+=area;areas[w]+=area;
                    }
                    for(int j=0;j<count;j++){
                        int i=shapes[j].i,slot=map[i];
                        var n=areas[slot].normalized;
                        if(ch<0){reference[slot]=n;continue;}
                        var r=reference[slot];
                        if(Vector3.Dot(n,r)<.6f)continue;
                        var delta=Vector3.ClampMagnitude(n-r,.42f)*Mathf.Sign(Vector3.Dot(r,normals[i]));
                        switch(ch){
                            case 0:baked[j].rest=delta;break;
                            case 1:baked[j].strain=delta;break;
                            case 2:baked[j].breath=delta;break;
                            case 3:baked[j].blink=delta;break;
                            case 4:baked[j].flinch=delta;break;
                            case 5:baked[j].track=delta;break;
                        }
                    }
                }
                return baked;
            }

            void RefineHead(int[] triangles,Vector2[] uv,Color32[] shade) {
                Vector3 left=material.GetVector("_FieldL"),right=material.GetVector("_FieldR");
                float unit=Mathf.Clamp((right.x-left.x)/64f,.81f,1.48f);
                Vector3 origin=bind[head]+Vector3.Scale((left+right)*.0005f,new Vector3(1,1,-1));
                var inHead=new bool[source.Length];
                var edges=new Dictionary<(int,int),int>();
                var bent=new List<Span>();
                var output=new List<int>(triangles.Length+6000);
                var motion=new List<Expression>();
                var region=new List<Vector4>();
                mesh.GetUVs(3,region);
                // Position averaged normals make the added midpoint identical
                // on coincident UV edges even when tangents disagree.
                var sums=new Dictionary<Vector3,Vector3>(source.Length);
                var border=new HashSet<Vector3>();
                int extraBodyFaces=0,curved=0;
                for(int i=0;i<source.Length;i++){
                    var p=source[i]-origin;
                    inHead[i]=Mathf.Abs(p.x)<=.122f*unit && Mathf.Abs(p.y)<=.155f*unit &&
                              p.z<=.155f*unit && p.z>=-.082f*unit;
                    if(sums.TryGetValue(source[i],out var old))border.Add(source[i]);
                    sums[source[i]]=old+normal[i];
                }
                int Edge(int a,int b){
                    bool face=inHead[a]&&inHead[b];
                    if(a>b)(a,b)=(b,a);
                    if(edges.TryGetValue((a,b),out int index))return index;
                    var ab=source[b]-source[a];
                    // Use only shared edge data for topology. Keep the same
                    // split on both UV islands and pin duplicated endpoints.
                    float length2=ab.sqrMagnitude;
                    if(face){
                        if(length2<.000003f||length2>.0016f)return -1;
                    }else{
                        float height=(source[a].y+source[b].y)*.5f;
                        // Resolve shoe edges, knuckles and the shoulder silhouette
                        // more finely than long planar sections of a garment.
                        float spacing=height<.28f?.0058f:height>1.08f?.0065f:.008f;
                        if(length2<spacing*spacing||length2>.0225f)return -1;
                    }
                    Vector3 na=sums[source[a]].normalized,nb=sums[source[b]].normalized;
                    float blend=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.51f,.88f,Vector3.Dot(na,nb)));
                    // Cubic point-normal patch along a boundary at t=0.5.
                    var lift=(nb*Vector3.Dot(ab,nb)-na*Vector3.Dot(ab,na))*(.125f*blend);
                    index=source.Length+bent.Count;
                    edges.Add((a,b),index);
                    if(face)bent.Add(new Span{a=a,b=b,lift=Vector3.ClampMagnitude(lift,.0018f)});
                    else{
                        var axis=(na+nb).normalized;
                        float limit=Mathf.Min(.0042f,.101f*Mathf.Sqrt(length2));
                        float curve=Vector3.Dot(lift,axis);
                        // Round convex forms. Leave tight concavities shallow
                        // to avoid drawing a fold into the underlying skin.
                        curve*=curve>0?1.31f:.78f;
                        float sag=border.Contains(source[a])||border.Contains(source[b])?0:
                            Mathf.Clamp(curve,-limit,limit);
                        if(Mathf.Abs(sag)>.00001f)curved++;
                        bent.Add(new Span{a=a,b=b,body=true,camber=sag,lift=axis*sag});
                    }
                    return index;
                }
                void Tri(int a,int b,int c){output.Add(a);output.Add(b);output.Add(c);}
                void Split(int a,int b,int c,int x,int y){
                    Tri(a,x,c);
                    if(y<0)Tri(x,b,c);
                    else{Tri(x,b,y);Tri(x,y,c);}
                }
                int full=0;
                for(int i=0;i<triangles.Length;i+=3){
                    int a=triangles[i],b=triangles[i+1],c=triangles[i+2];
                    int x=Edge(a,b),y=Edge(b,c),z=Edge(c,a);
                    if(x>=0&&bent[x-source.Length].body)extraBodyFaces++;
                    if(y>=0&&bent[y-source.Length].body)extraBodyFaces++;
                    if(z>=0&&bent[z-source.Length].body)extraBodyFaces++;
                    if(x>=0&&y>=0&&z>=0){
                        Tri(a,x,z);Tri(x,b,y);Tri(z,y,c);Tri(x,y,z);full++;
                    }else if(x>=0&&z<0)Split(a,b,c,x,y);
                    else if(y>=0&&x<0)Split(b,c,a,y,z);
                    else if(z>=0&&y<0)Split(c,a,b,z,x);
                    else Tri(a,b,c);
                }
                spans=bent.ToArray();
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
                if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-verifyCast")>=0)
                    Debug.Log($"BODY_DETAIL fighter={identity} before={output.Count/3-extraBodyFaces} after={output.Count/3} curved={curved}");
#endif
                int count=source.Length+spans.Length;
                portrait=new Vector3[count];shading=new Vector3[count];
                Array.Copy(source,portrait,source.Length);Array.Copy(normal,shading,normal.Length);
                Array.Resize(ref uv,count);Array.Resize(ref shade,count);
                for(int k=0;k<spans.Length;k++){
                    var span=spans[k];int a=span.a,b=span.b,i=source.Length+k;
                    portrait[i]=(source[a]+source[b])*.5f+span.lift;
                    shading[i]=(normal[a]+normal[b]).normalized;
                    uv[i]=(uv[a]+uv[b])*.5f;
                    shade[i]=Color32.Lerp(shade[a],shade[b],.5f);
                    region.Add((region[a]+region[b])*.5f);
                }
                // These faces have exposed mouths and known eye landmarks.
                // Keep masks, face plates, bands and hanging beards rigid.
                bool open=(identity>=49&&identity<=57)||identity==60||identity==91||
                    identity==3||identity==6||identity==23||identity==30||
                    (identity>=31&&identity<=38)||identity==44||identity==47||
                    identity==59||(identity>=61&&identity<=67)||identity>=101||
                    identity==10||identity==11||identity==16||identity==18||identity==22||
                    identity==24||identity==25||identity==26||identity==28||identity==39||
                    identity==40||identity==42||identity==45||identity==48||identity==58||
                    identity==68||identity==69||identity==70||identity==72||identity==73||
                    identity==75||identity==77||identity==78||identity==79||identity==80||
                    identity==83||identity==84||identity==85||identity==87||identity==88||
                    identity==89||identity==90||identity==92||identity==93||identity==94||
                    identity==95||identity==97||identity==98||identity==99||identity==100;
                int profile=-1;float bias=0;
                if(open){
                    LoadHeadforms();
                    profile=ChooseHeadform(portrait,origin,unit,out bias);
                }
                if(open)for(int i=0;i<count;i++){
                    var p=(portrait[i]-origin)*(1000f/unit);
                    float x=Mathf.Abs(p.x),y=p.y;
                    if(x>69 || y>37 || y< -98 || Mathf.Abs(p.z)>46)continue;
                    float Patch(float u,float v,float w,float h){
                        float a=(x-u)/w,b=(y-v)/h;
                        return Mathf.Exp(-a*a-b*b);
                    }
                    float fade=Mathf.SmoothStep(1,0,Mathf.InverseLerp(22,46,Mathf.Abs(p.z)))*
                        Mathf.SmoothStep(1,0,Mathf.InverseLerp(56,69,x));
                    float brow=Patch(27,13,18,7),malar=Patch(39,-27,17,14);
                    float jaw=Patch(19,-77,29,16),wing=Patch(13,-36,7,7);
                    float socket=Patch(32,-2,15,7),lip=Patch(13,-60,13,5);
                    // A step in sign across the glabella can pull the two
                    // inner brows through one another on the narrowest facets.
                    float s=Mathf.Clamp(p.x/10f,-1,1),side=.9f+.1f*Mathf.Sin(identity*7+p.x*.055f);
                    float scale=fade*unit*.001f*(identity==51?.79f:1);
                    if(scale<.00001f)continue;
                    // Raise the cheeks around the eye and set the inner brow.
                    // These offsets follow the face, in eye-normalized millimetres.
                    float inner=Patch(13,14,11,9);
                    float corner=Patch(21,-60,8,6);
                    float pinch=(identity==51?1.25f:.18f+.29f*side);
                    float tilt=identity==51?2.4f:.45f;
                    // The registered eye projection closes completely. Move
                    // the eyelid rims with it so their silhouette also changes
                    // in three-quarter view. Preserve both corners and the
                    // bridge, tapering the displacement through the socket.
                    float orbital=Ramp(20,8,Mathf.Abs(p.z));
                    float upper=orbital*Patch(32,4.8f,11.8f,5.2f);
                    float lower=orbital*Patch(32,-5.4f,12.2f,4.8f);
                    float squint=.69f*lower-.36f*upper;
                    float philtrum=Patch(8,-52,9,6),chin=Patch(8,-86,22,12);
                    float recoil=side*(.93f*malar+.64f*wing+.69f*philtrum+.75f*lower);
                    motion.Add(new Expression {i=i,
                        calibration=-PlaneOffset(profile,bias,p)*scale,
                        rest=new Vector3(s*(.85f*malar+.37f*wing-1.6f*pinch*inner),.4f*brow-pinch*(3.1f*inner+1.12f*brow-.85f*malar)-tilt*corner,
                            1.45f*socket-1.12f*brow-1.06f*malar-.66f*lip-pinch*(1.2f*inner+1.14f*brow))*scale,
                        strain=new Vector3(s*(.9f*wing+.52f*jaw-.76f*brow),
                            side*(1.8f*malar-2.26f*brow)+1.24f*jaw-.66f*inner-.84f*corner+squint,
                            -.65f*malar-.98f*jaw+.58f*lip)*scale,
                        blink=new Vector3(0,-1.94f*upper+.53f*lower,-.54f*upper-.19f*lower)*scale,
                        breath=new Vector3(s*.51f*wing,.36f*wing-1.64f*jaw-.87f*chin-.40f*lip,
                            .46f*jaw-.32f*wing-.26f*philtrum)*scale,
                        flinch=new Vector3(-s*(.71f*inner+.53f*corner),recoil-.9f*inner-.45f*jaw,
                            -.48f*recoil+.58f*jaw)*scale,
                        track=new Vector3(0,.47f*upper+.22f*lower,-.09f*upper)*scale});
                }
                expression=motion.ToArray();
                if(identity==51){
                    CutSinglet(output,ref uv,ref shade,region);
                    count=portrait.Length;
                }
                mesh.Clear();
                if(count>=65535)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
                // Use the same split streams as the sculpted actors. UVs, bind
                // vectors, visibility and color are static for the whole bout.
                if(region.Count!=count||shade.Length!=count||uv.Length!=count)
                    throw new InvalidOperationException("Mismatched field streams for "+identity);
                var attributes=new SurfaceBind[count];
                for(int i=0;i<count;i++)attributes[i]=new SurfaceBind{
                    color=shade[i],uv=uv[i],position=portrait[i],normal=shading[i],field=region[i]};
                mesh.SetVertexBufferParams(count,SurfaceLayout);
                WritePose();
                mesh.SetVertexBufferData(attributes,0,0,count,2);
                mesh.SetTriangles(output,0,false);
                if(identity==51){
                    FitProportions(triangles);
                    // The jersey fighter is resized after material registration.
                    // Bake on the final face while retaining original coordinates
                    // for the knot guides and projected albedo.
                    var fitted=(Vector3[])portrait.Clone();
                    var axes=(Vector3[])shading.Clone();
                    Array.Copy(source,fitted,source.Length);Array.Copy(normal,axes,normal.Length);
                    for(int k=0;k<spans.Length;k++){
                        var s=spans[k];int i=source.Length+k;
                        fitted[i]=(source[s.a]+source[s.b])*.5f+s.lift;
                        axes[i]=(normal[s.a]+normal[s.b]).normalized;
                    }
                    relief=BakeRelief(fitted,axes,output,expression);
                }else relief=BakeRelief(portrait,shading,output,expression);
                mesh.bounds=new Bounds(Vector3.up,new Vector3(5,5,5));
#if UNITY_EDITOR
                Debug.Log($"Head fit {identity} patches={full} added={spans.Length} expressions={expression.Length}");
#endif
            }
            float browDrive,cheekDrive,eyeDrive,breathDrive,expressionClock;
            bool expressionReady,filmExpression;
            void LightFieldBody(FighterView v){
                Vector3 Mark(int i)=>transform[i].MultiplyPoint3x4(bind[i]);
                float build=identity==51?1.43f:1;
                v.TorsoShelter(Mark(hips),Mark(chest),Mark(head)+transform[head].MultiplyVector(Vector3.up*.064f),build);
                for(int side=0;side<2;side++){
                    int a=arm[side],l=leg[side];
                    v.LimbShelter(side,Mark(a),Mark(a+1),Mark(a+2),Mark(l),Mark(l+1),build);
                }
                material.SetVectorArray(BodyShelterName,v.shelterVolumes);
            }
            System.Action<int> spanTask;
            Matrix4x4 spanHead;
            int spanWorkers;
            void PoseSpans(int lane){
                int end=spans.Length*(lane+1)/spanWorkers;
                for(int k=spans.Length*lane/spanWorkers;k<end;k++){
                    ref readonly var span=ref spans[k];int i=source.Length+k;
                    var sum=direction[span.a]+direction[span.b];
                    float len2=sum.sqrMagnitude;
                    shading[i]=len2>.0001f?sum/Mathf.Sqrt(len2):direction[span.a];
                    var offset=span.body?shading[i]*span.camber:spanHead.MultiplyVector(span.lift);
                    portrait[i]=(world[span.a]+world[span.b])*.5f+offset;
                }
            }
            void UploadPortrait(FighterView v) {
                LightFieldBody(v);
                var face=transform[head];
                Array.Copy(world,portrait,world.Length);
                Array.Copy(direction,shading,direction.Length);
                // Hands have finished conforming to the grip. Each midpoint
                // now reads only the immutable original endpoint arrays.
                spanHead=face;
                spanWorkers=spans.Length>=12000?skinWorkers:1;
                if(spanWorkers<=1)PoseSpans(0);
                else fieldTeam.For(spanWorkers,spanTask??(spanTask=PoseSpans));
                float inhale=v.inhale+.64f*v.exhale+.19f*v.effort;
                float strain=Mathf.Clamp01(v.effort*.78f+.52f*v.focusLoad+.29f*v.exhale);
                float hit=Mathf.Clamp01(Mathf.Max(v.skinFlash*.12f,v.flinch)),aim=v.gaze.y*(1-v.eyelids);
                // Use the same muscle response in Arcade and film. A late
                // weapon or hand correction can upload this mesh again in the
                // same pose. Never advance a cheek twice on that clock tick.
                if(filmExpression!=(v.filmOpponent!=null)){
                    filmExpression=v.filmOpponent!=null;
                    expressionReady=false;
                }
                if(!expressionReady || (v.skinDelta>0 && expressionClock!=v.time)){
                    float dt=v.skinDelta;
                    float Ease(float last,float next,float rate)=>!expressionReady||dt>.18f?next:Mathf.Lerp(last,next,1-Mathf.Exp(-rate*dt));
                    strain=browDrive=Ease(browDrive,strain,strain>browDrive?24:9);
                    hit=cheekDrive=Ease(cheekDrive,hit,hit>cheekDrive?59:13);
                    aim=eyeDrive=Ease(eyeDrive,aim,32);
                    inhale=breathDrive=Ease(breathDrive,inhale,inhale>breathDrive?30:17);
                    expressionClock=v.time;
                    expressionReady=true;
                }else{
                    // Hold the filtered expression through hit-stop and pause.
                    strain=browDrive;hit=cheekDrive;aim=eyeDrive;inhale=breathDrive;
                }
                for(int j=0;j<expression.Length;j++){
                    ref var e=ref expression[j];
                    portrait[e.i]+=face.MultiplyVector(e.Pose(strain,inhale,v.eyelids,hit,aim));
                    var d=relief[j].Pose(strain,inhale,v.eyelids,hit,aim);
                    shading[e.i]=(shading[e.i]+face.MultiplyVector(Vector3.ClampMagnitude(d,.65f))).normalized;
                }
                // Bounds are fixed at binding and include all possible falls.
                if(identity==51){DrapeRikishi(v);PoseCrown(face);}
                if(falling)SupportLanding(portrait,shading,.004f-v.floorY);
                WritePose();
            }
            void WritePose(){
                const MeshUpdateFlags flags=MeshUpdateFlags.DontRecalculateBounds;
                mesh.SetVertexBufferData(portrait,0,0,portrait.Length,0,flags);
                mesh.SetVertexBufferData(shading,0,0,shading.Length,1,flags);
            }
        }
    }
}
