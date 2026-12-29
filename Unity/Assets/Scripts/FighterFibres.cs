using System.IO;
using UnityEngine.Rendering;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Gladiators
{
    internal sealed partial class FighterView
    {
        MeshRenderer hair;
        Mesh strands;
        Mesh wideStrands;
        int[] wideOffsets;
        int wideCount;
        // Stiff strands use only the two root corners and tip. Make the
        // CPU ranges match the index buffer, including at worker boundaries.
        internal static int[] WideOffsets(float[] weights){
            var offsets=new int[weights.Length+1];
            for(int i=0;i<weights.Length;i++)
                offsets[i+1]=offsets[i]+(weights[i]==0?3:5);
            return offsets;
        }
        MeshFilter hairFilter;
        // The two unused quarter vertices need neither storage nor an upload
        // in a wide shot. Keep dye, taper and the exact same root and tip.
        internal static int PackedStrandVertex(int index,int first,bool stiff)=>first+Mathf.Min(stiff?2:4,index%7);
        // Keep every root, mid-point and tip. At full-body scale the last
        // quarter segment is subpixel, so rasterize a single tapered tip.
        internal static int[] DistanceGroom(int count){
            int[] triangles=new int[9*count];
            int[] pattern={0,1,2,1,3,2,2,3,6};
            for(int i=0;i<triangles.Length;i++)triangles[i]=i/9*7+pattern[i%9];
            return triangles;
        }
        internal static bool WideCorner(bool stiff,int corner)=>!stiff||corner==0||corner==1||corner==8;
        Material strandMaterial;
        float[] anchors;
        Vector3[] locks,directions;

        // Baked short strands use the final triangles for skinning, including
        // jaw motion, with their dye sampled from the fighter's own UVs.
        void AddShortHair(ref float[] tex,ref float[] attr){
            using(var r=DesktopAssets.Reader("Groom")){
                if(r.ReadInt32()!=0x314d5247)throw new InvalidDataException("Groom signature");
                r.BaseStream.Position=4+fighter.Rig*4;
                int first=r.ReadInt32(),count=r.ReadInt32()-first,old=anchors.Length/11;
                if(count==0)return;
                if(count<0||old+count>30000)throw new InvalidDataException("Groom count");
                r.BaseStream.Position=88+12*first;
                var uv=mesh.uv;
                System.Array.Resize(ref anchors,11*(old+count));
                System.Array.Resize(ref tex,10*(old+count));
                System.Array.Resize(ref attr,15*(old+count));
                for(int k=old;k<old+count;k++){
                    int a=r.ReadUInt16(),b=r.ReadUInt16(),c=r.ReadUInt16(),j=11*k;
                    float s=r.ReadByte()/255f,t=r.ReadByte()/255f,h=1-s-t;
                    float length=r.ReadByte()*.0000625f,bend=(r.ReadByte()-128)/64f;
                    float pick=r.ReadByte()/255f;
                    int style=r.ReadByte();
                    if(style==2){
                        float level=rest[a].y*s+rest[b].y*t+rest[c].y*h;
                        float bridge=Ramp(.184f,.129f,eyePoint.y-level);
                        length=.022f+.045f*pick+bridge*(.033f+.022f*pick);
                    }
                    if(style==4)length=.006f+(fighter.Rig==13?.023f:.011f)*pick;
                    if(style==3)length=.005f+.006f*pick;
                    if(style==5)length=.0026f+.0042f*pick;
                    if(style==6)length=.007f+.016f*pick;
                    anchors[j]=3*a;anchors[j+1]=3*b;anchors[j+2]=3*c;
                    anchors[j+3]=s;anchors[j+4]=t;anchors[j+5]=h;
                    anchors[j+6]=length;anchors[j+7]=bend;anchors[j+8]=pick*6.28f;
                    anchors[j+9]=style==2?.00019f+.00034f*pick:.00019f+pick*.00019f;
                    anchors[j+10]=-1-style;
                    var dye=s*uv[a]+t*uv[b]+h*uv[c];
                    for(int v=0;v<5;v++){
                        int i=5*k+v;
                        tex[2*i]=dye.x;tex[2*i+1]=1-dye.y;
                        attr[3*i]=v==4?1:v>=2?.5f:0;
                        attr[3*i+1]=.83f+.38f*pick;
                        attr[3*i+2]=style>=5?4:style==2?3:style==4?1:2;
                    }
                }
            }
        }

        // Each guide follows a barycentric point on the final deformed surface.
        void ReadFibres(BinaryReader r){
            anchors=Block(r,11);
            float[] tex=Block(r,10),attr=Block(r,15);
            AddShortHair(ref tex,ref attr);
            if(anchors.Length==0)return;
            int n=anchors.Length/11;
            if(tex.Length!=10*n||attr.Length!=15*n)throw new InvalidDataException("Hair guides");
            locks=new Vector3[7*n];directions=new Vector3[7*n];
            clumpIndex=new byte[n];guideFraction=new Vector2[n];
            strandWeight=new float[n];
            strandScatter=new Vector2[n];strandPhase=new Vector2[n];strandCurl=new Vector2[n];
            for(int i=0;i<n;i++){
                float angle=anchors[i*11+8];
                strandPhase[i]=new Vector2(Mathf.Sin(angle),Mathf.Cos(angle));
                strandScatter[i]=new Vector2(Mathf.Sin(angle*15.34f),Mathf.Cos(angle*3.58f));
                var rootPoint=rest[(int)anchors[i*11]/3];
                if(anchors[i*11+10]==-3){
                    float group=131*rootPoint.x+24*rootPoint.y;
                    strandCurl[i]=new Vector2(.18f*Mathf.Sin(group)+.056f*Mathf.Sin(group*3.19f),.05f*Mathf.Cos(group*1.7f));
                    if(fighter.Rig==3){
                        // Vary the chin bundles around their two comb lines.
                        // Rest-space positions make the grouping repeatable.
                        // Interpolate at the actual follicle. Grouping by
                        // the first triangle corner made entire fans flare
                        // out together at the side of a turning beard.
                        int k=11*i;
                        var centre=rootPoint*anchors[k+3]+rest[(int)anchors[k+1]/3]*anchors[k+4]
                                      +rest[(int)anchors[k+2]/3]*anchors[k+5];
                        float part=Mathf.Abs(centre.x)-.033f;
                        float braid=Ramp(.089f,.036f,Mathf.Abs(centre.x));
                        float pull=Mathf.Clamp(-part*3.2f,-.095f,.095f)*Mathf.Clamp(centre.x*110,-1,1);
                        group=131*centre.x+24*centre.y;
                        float grain=strandScatter[i].x;
                        strandCurl[i].x=.125f*Mathf.Sin(group)+.039f*Mathf.Sin(group*3.19f)
                            +braid*(pull+.054f*Mathf.Sin(group*1.92f))+.032f*grain;
                        strandCurl[i].y=.043f*Mathf.Cos(group*1.7f+.21f*grain);
                        anchors[k+6]*=1+braid*.057f*Mathf.Sin(group)+.066f*grain;
                        anchors[k+9]*=.91f+.085f*strandScatter[i].y;
                    }
                }
                // Use each strand's actual follicle and interpolate between
                // guides. Sharing a triangle corner made whole rows of hair
                // switch spring direction at once.
                int baseKey=11*i;
                var p=rootPoint*anchors[baseKey+3]+rest[(int)anchors[baseKey+1]/3]*anchors[baseKey+4]+
                    rest[(int)anchors[baseKey+2]/3]*anchors[baseKey+5]-eyePoint;
                // The Highlander's old beard guides hung well below the
                // new jawline and hid the plaid even on a clean-shaven mesh.
                if(fighter.Rig==13){
                    var root=rest[(int)anchors[i*11]/3];
                    if(root.y<eyes.z*.001f-.019f && Mathf.Abs(root.x)<.125f){
                        anchors[11*i+6]=.00083f+.00043f*Mathf.Abs(strandScatter[i].x);
                        anchors[11*i+9]=.00014f;
                    }
                }
                // Once the style overrides above have run, strand length and type are fixed.
                float kind=anchors[i*11+10];
                // Follow the jaw on either side of a beard. A shared parting
                // across adjacent roots avoids the old parallel combed rows.
                if(kind==-3||kind==0){
                    float part=Mathf.Clamp(p.x/.045f,-1,1);
                    float curl=Mathf.Sin(p.x*167f+6*p.y+fighter.Rig*.68f);
                    float longLock=Ramp(.028f,.105f,anchors[11*i+6]);
                    anchors[i*11+7]+=longLock*(curl*.097f-.13f*part);
                    anchors[i*11+6]*=1+longLock*(.061f*curl-.048f*part*part);
                }
                strandWeight[i]=(kind>.5f?.16f:kind==-3?.93f:.54f)*Ramp(.011f,.096f,anchors[i*11+6]);
                float x=Mathf.Clamp(p.x/.019f+5.5f,0,11);
                float y=Mathf.Clamp((p.y+.25f)*16-.5f,0,5);
                int col=Mathf.Min((int)x,10),row=Mathf.Min((int)y,4);
                guideFraction[i]=new Vector2(x-col,y-row);
                clumpIndex[i]=(byte)(row*12+col);
            }
            var lookup=new Vector2[7*n];var arc=new Vector3[7*n];var indices=new int[15*n];
            int[] strip={0,1,2,1,3,2,2,3,4,3,5,4,4,5,6};
            for(int j=0;j<n;j++){
                int b=7*j;
                for(int k=0;k<5;k++){
                    int i=5*j+k,dst=b+(k==4?6:k);
                    lookup[dst]=new Vector2(tex[2*i],1-tex[2*i+1]);
                    arc[dst]=new Vector3(attr[3*i],attr[3*i+1],attr[3*i+2]);
                }
                for(int k=b+4;k<b+6;k++){
                    lookup[k]=Vector2.Lerp(lookup[k-2],lookup[b+6],.53f);
                    arc[k]=Vector3.Lerp(arc[k-2],arc[b+6],.53f);
                }
            }
            for(int i=0;i<indices.Length;i++)indices[i]=i/15*7+strip[i%15];
            strands=new Mesh{name="Groom"};
            if(locks.Length>65535)strands.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            // Static dye and taper data never change during the duel. Keep them
            // in their own streams so advancing the hair only uploads the two
            // animated attributes, with no interleaving or UV repacking.
            strands.MarkDynamic();
            strands.SetVertexBufferParams(locks.Length,
                new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3,0),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,2,1),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord1,VertexAttributeFormat.Float32,3,2),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord2,VertexAttributeFormat.Float32,3,3));
            strands.SetVertexBufferData(locks,0,0,locks.Length,0);
            strands.SetVertexBufferData(lookup,0,0,lookup.Length,1);
            strands.SetVertexBufferData(arc,0,0,arc.Length,2);
            strands.SetVertexBufferData(directions,0,0,directions.Length,3);
            var wideStrips=DistanceGroom(n);
            int written=0;
            wideOffsets=WideOffsets(strandWeight);
            wideCount=wideOffsets[n];
            var colour=new Vector2[wideCount];var taper=new Vector3[wideCount];
            for(int i=0;i<wideStrips.Length;i++){
                int src=wideStrips[i],root=src/7;
                // Short, stiff tufts need no bend station in a wide
                // shot. Keep the two seated corners and the moving tip.
                bool stiff=strandWeight[root]==0;
                if(!WideCorner(stiff,i%9))continue;
                int dst=PackedStrandVertex(src,wideOffsets[root],stiff);
                colour[dst]=lookup[src];taper[dst]=arc[src];
                wideStrips[written++]=dst;
            }
            if(written!=wideStrips.Length)System.Array.Resize(ref wideStrips,written);
            wideStrands=new Mesh{name="Wide groom"};
            if(wideCount>65535)wideStrands.indexFormat=IndexFormat.UInt32;
            wideStrands.MarkDynamic();
            wideStrands.SetVertexBufferParams(wideCount,strands.GetVertexAttributes());
            wideStrands.SetVertexBufferData(colour,0,0,wideCount,1);
            wideStrands.SetVertexBufferData(taper,0,0,wideCount,2);
            wideStrands.SetIndices(wideStrips,MeshTopology.Triangles,0,false);
            wideStrands.bounds=new Bounds(Vector3.up,new Vector3(5,4,4));
            strands.triangles=indices;
            strands.bounds=new Bounds(Vector3.up,new Vector3(5,4,4));
            // Submit depth-writing alpha-to-coverage fibres before the body.
            // Covered samples can reject the material underneath.
            strandMaterial=new Material(Resources.Load<Shader>("Fibres")){renderQueue=2000};
            var child=new GameObject("Hair and fur");
            child.transform.SetParent(root,false);
            hairFilter=child.AddComponent<MeshFilter>();hairFilter.sharedMesh=strands;
            hair=child.AddComponent<MeshRenderer>();hair.sharedMaterial=strandMaterial;
            hair.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        // Independent spring guides across the brow, beard and scalp.
        // Rotation feeds the ends of a beard differently from the temples.
        byte[] clumpIndex;
        Vector2[] guideFraction;
        readonly Vector3[] tuft=new Vector3[72],tuftRate=new Vector3[72],lastPin=new Vector3[72];
        bool combPrimed;
        void AdvanceGroom(Matrix4x4 head){
            float dt=skinDelta;
            int ticks=Mathf.Clamp(Mathf.CeilToInt(dt*120),1,15);
            float h=dt/ticks;
            for(int i=0;i<tuft.Length;i++){
                float x=(i%12-5.5f)*.019f,y=(i/12+.5f)/16-.25f;
                var pin=head.MultiplyPoint3x4(eyePoint+new Vector3(x,y,.018f));
                var move=pin-lastPin[i];lastPin[i]=pin;
                if(!combPrimed||dt>.12f||move.sqrMagnitude>.04f){
                    tuftRate[i]=tuft[i]=Vector3.zero;continue;
                }
                if(dt<=0)continue;
                float frequency=17f+1.75f*(i/12)+1.8f*Mathf.Sin(i*.83f);
                var breeze=new Vector3(-.004f*flow,.0011f*Mathf.Sin(time*4+41*x),.0027f*Mathf.Sin(time*3.7f+31*x+11*y));
                for(int j=0;j<ticks;j++){
                    tuft[i]-=move/ticks;
                    tuftRate[i]+=h*((breeze-tuft[i])*(frequency*frequency)-tuftRate[i]*(1.37f*frequency));
                    tuft[i]=Vector3.ClampMagnitude(tuft[i]+h*tuftRate[i],.047f);
                }
            }
            combPrimed=true;
        }
        Vector3 lastRoot,hairDrift,hairSpeed;
        bool trackingHair;
        void FollowHead(Vector3 root){
            float dt=skinDelta;
            var step=root-lastRoot;
            lastRoot=root;
            if(!trackingHair||!engaged||dt>.1f||step.sqrMagnitude>.0225f){
                trackingHair=engaged;hairDrift=hairSpeed=Vector3.zero;return;
            }
            // A presentation pause/hit-stop freezes existing hair momentum.
            // Resetting the spring every zero-time frame made the locks snap straight.
            if(dt<=0)return;
            // Integrate the free end in head-relative space. Use substeps
            // to keep the damped spring stable on slower frames.
            int count=Mathf.CeilToInt(dt*120);
            float h=dt/count;
            for(int k=0;k<count;k++){
                hairDrift-=step/count;
                hairSpeed-=(hairDrift*414+hairSpeed*26)*h;
                hairDrift+=hairSpeed*h;
            }
            const float limit=.048f;
            if(hairDrift.sqrMagnitude>limit*limit){
                var outward=hairDrift.normalized;
                hairDrift=outward*limit;
                // Remove only velocity trying to push beyond the physical limit.
                // Tangential motion and inward spring release remain smooth.
                float escape=Vector3.Dot(hairSpeed,outward);
                if(escape>0)hairSpeed-=outward*escape;
            }
        }
        bool solveHair;
        // One fighter already solves concurrently with its opponent. Limit nested
        // parallelism and always join a phase before its arrays are consumed.
        readonly int meshWorkers=System.Environment.ProcessorCount>=12?4:System.Environment.ProcessorCount>=8?2:1;
        Vector2[] strandScatter,strandPhase,strandCurl;
        float[] strandWeight;
        Matrix4x4 combHead;
        float combWind;
        int combWorkers;
        System.Action<int> combTask;
        // The mesh and material stay on the main thread. The deforming
        // strands only consume solved vertex arrays and per-fighter springs.
        void Comb(int flash){
            var head=pose[headIndex];
            if(dynamicPose)head=skull*head;
            FollowHead(head.MultiplyPoint3x4(eyePoint));
            AdvanceGroom(head);
            combHead=head;
            combWind=.039f*Mathf.Sin(time*3.72f+fighter.Rig)+.42f*Mathf.Clamp01(flash*.15f);
            combWorkers=anchors.Length>=4096*11?meshWorkers:1;
            if(combWorkers==1)CombRange(0);
            else meshTeam.For(combWorkers,combTask??(combTask=CombRange));
        }
        void CombRange(int batch){
            var head=combHead;
            float wind=combWind;
            float sinTime=Mathf.Sin(time*2.88f),cosTime=Mathf.Cos(time*2.88f);
            float sinTrail=Mathf.Sin(time*4.6f),cosTrail=Mathf.Cos(time*4.6f);
            var side=head.MultiplyVector(Vector3.right);
            var vertical=head.MultiplyVector(Vector3.up);
            var forwardHair=head.MultiplyVector(Vector3.back);
            var down=head.MultiplyVector(new Vector3(0,-.94f,-.36f));
            var p=anchors;
            var follicle=FullSurface?surfacePoints:points;
            var roots=FullSurface?surfaceNormals:normals;
            // Spread long animated locks and the cheaper tufts across all lanes.
            int total=p.Length/11;
            const int block=256;
            for(int first=batch*block;first<total;first+=block*combWorkers){
                int stop=Mathf.Min(total,first+block);
                for(int i=first*11;i<stop*11;i+=11){
                    int root=i/11,j=wideSurface?wideOffsets[root]:root*7;
                    bool stiff=wideSurface&&strandWeight[root]==0;
                    int stride=wideSurface?(stiff?3:5):7;
                    int a=(int)p[i]/3,b=(int)p[i+1]/3,c=(int)p[i+2]/3;
                    float s=p[i+3],t=p[i+4],h=p[i+5],len=p[i+6];
                    // The per-strand phase is fixed. Rotate it once per batch
                    // with the shared wind clock, preserving each lock's motion.
                    var phase=strandPhase[root];
                    float wave=phase.x*cosTime+phase.y*sinTime;
                    bool fur=p[i+10]>.5f;
                    var pos=follicle[a]*s+follicle[b]*t+follicle[c]*h;
                    // Barycentric normals shorten across curved follicles. Keep the
                    // authored lift and root seating in metric units.
                    var nn=PoseNormal(roots[a]*s+roots[b]*t+roots[c]*h,roots[a]);
                    Vector3 mid,span,tip;
                    if(p[i+10]>=0){
                        span=side*p[i+9];
                        float bend=p[i+7]+.055f*wave+wind;
                        // A long lock trails the moving head more than a short tuft.
                        bend-=flow*Mathf.Min(.36f,len*3.6f)*(fur?.38f:1);
                        mid=pos+len*(.52f*down+nn*(fur?.38f:.21f)+side*(.42f*bend+.04f*wave));
                        locks[j]=pos-span-nn*.00041f;locks[j+1]=pos+span-nn*.00041f;
                        if(!stiff){locks[j+2]=mid-.5f*span;locks[j+3]=mid+.5f*span;}
                        tip=pos+len*(down+nn*(fur?.32f:.16f)+side*bend);
                    }else{
                        bool brow=p[i+10]==-2;
                        bool longHair=p[i+10]==-3,curled=p[i+10]==-4;
                        bool cropped=p[i+10]==-6,swept=p[i+10]==-7;
                        float tilt=p[i+7];
                        if(longHair){
                            tilt=.55f*tilt+.029f*wave-.15f*flow+wind;
                            var curl=strandCurl[root];
                            tilt+=curl.x+curl.y*wave;
                            // Let the chin locks clear the crest of the braid.
                            nn=PoseNormal(Vector3.LerpUnclamped(nn,forwardHair,.71f),nn);
                        }
                        Vector3 rootOffset=nn*.00034f;
                        Vector3 pointing;
                        var start=pos+rootOffset;
                        if(cropped||swept){
                            Vector3 strand;
                            if(cropped)strand=side*phase.x+vertical*phase.y;
                            else{
                                float part=fighter.Rig==18?.012f:0;
                                float outwards=Mathf.Clamp((rest[a].x-part)*62,-1,1);
                                strand=side*(.63f*outwards+.12f*tilt)+vertical*(fighter.Rig==13?.8f:-.76f);
                            }
                            var tangent=Vector3.ProjectOnPlane(strand,nn);
                            // On the curved scalp a groom direction can align with
                            // its normal. Choose a valid head-relative tangent
                            // rather than collapse both widths of the ribbon.
                            if(tangent.sqrMagnitude<=1e-10f){
                                var lateral=Vector3.ProjectOnPlane(side,nn);
                                var upright=Vector3.ProjectOnPlane(vertical,nn);
                                tangent=lateral.sqrMagnitude>upright.sqrMagnitude?lateral:upright;
                            }
                            pointing=tangent.normalized;
                            span=Vector3.Cross(pointing,nn).normalized*p[i+9]*(cropped?1.23f:.84f);
                            mid=start+len*(pointing*.53f+nn*(cropped?.51f:.16f))+span*(wave+flow*.42f);
                            locks[j]=start-span;locks[j+1]=start+span;
                            if(!stiff){locks[j+2]=mid-.57f*span;locks[j+3]=mid+.57f*span;}
                            tip=start+len*(pointing+nn*(cropped?.26f:.052f));
                        }else{
                            pointing=(side*tilt-vertical*(brow?.13f:1)).normalized;
                            span=(brow?vertical:side)*p[i+9];
                            mid=start+len*(.48f*pointing+nn*(longHair?.59f:curled?.51f:.24f));
                            if(curled)mid+=side*(.0022f*phase.y);
                            locks[j]=start-span;locks[j+1]=start+span;
                            if(!stiff){locks[j+2]=mid-.59f*span;locks[j+3]=mid+.59f*span;}
                            tip=start+len*(pointing+nn*(longHair?.72f:curled?.28f:.19f));
                        }
                    }
                    float loose=strandWeight[root];
                    var trail=Vector3.zero;
                    if(loose>0){
                        int cell=clumpIndex[root];
                        var coord=guideFraction[root];
                        var guide=Vector3.LerpUnclamped(Vector3.LerpUnclamped(tuft[cell],tuft[cell+1],coord.x),
                            Vector3.LerpUnclamped(tuft[cell+12],tuft[cell+13],coord.x),coord.y);
                        if(p[i+10]==-3){
                            // Tips trail neighbouring braids by different amounts.
                            // Derive lag from the integrated spring velocity so pause
                            // and hit-stop hold the strand rather than free-running.
                            var rate=Vector3.LerpUnclamped(tuftRate[cell],tuftRate[cell+1],coord.x);
                            guide-=Vector3.ClampMagnitude(rate*(.008f+.005f*phase.y),.009f);
                            guide+=side*len*(.022f*phase.x+.014f*wave);
                        }
                        trail=Vector3.ProjectOnPlane(.31f*hairDrift+.69f*guide,nn)*loose;
                    }
                    var scatter=strandScatter[root];
                    trail+=side*(len*.052f*scatter.x)+nn*(len*.026f*scatter.y);
                    trail.y-=loose*len*.085f;
                    // Constrain the tip to its styled length. Project inward
                    // motion away from the surface to avoid burying a clump.
                    var arc=tip-pos;
                    trail+=side*(loose*.0042f*(phase.x*cosTrail+phase.y*sinTrail));
                    // Include flutter in the final constraints. Adding it later
                    // let tips stretch and move through a turning jaw.
                    var bent=arc+trail;
                    float limitSquared=arc.sqrMagnitude*(1.025f*1.025f);
                    float lengthSquared=bent.sqrMagnitude;
                    if(lengthSquared>limitSquared)bent*=Mathf.Sqrt(limitSquared/lengthSquared);
                    bent+=nn*Mathf.Max(0,-Vector3.Dot(bent,nn)-.001f);
                    trail=bent-arc;
                    mid+=trail*.23f;
                    if(!stiff){locks[j+2]+=trail*.23f;locks[j+3]+=trail*.23f;}
                    tip+=trail;
                    var quarter=mid*.75f+tip*.375f-pos*.125f+span*(.27f*wave);
                    if(!wideSurface){locks[j+4]=quarter-span*.29f;locks[j+5]=quarter+span*.29f;}
                    locks[j+stride-1]=tip;
                    // The fibre vertex shader normalizes in world space.
                    // Retain valid tangents even at a collapsed bend station.
                    directions[j]=directions[j+1]=StrandDirection(mid-pos,nn);
                    if(!stiff)directions[j+2]=directions[j+3]=StrandDirection(quarter-pos,nn);
                    if(!wideSurface)directions[j+4]=directions[j+5]=StrandDirection(tip-mid,nn);
                    directions[j+stride-1]=StrandDirection(tip-quarter,nn);
                }
            }
        }
        internal static Vector3 StrandDirection(Vector3 direction,Vector3 fallback)=>
            direction.sqrMagnitude>1e-10f?direction:fallback;

        void UploadGroom(){
            LightFittedBody();
            if(!solveHair)return;
            if(strandMaterial.mainTexture!=skin.mainTexture)strandMaterial.mainTexture=skin.mainTexture;
            var target=wideSurface?wideStrands:strands;
            int count=wideSurface?wideCount:locks.Length;
            const MeshUpdateFlags flags=MeshUpdateFlags.DontRecalculateBounds;
            target.SetVertexBufferData(locks,0,0,count,0,flags);
            target.SetVertexBufferData(directions,0,0,count,3,flags);
            if(hairFilter.sharedMesh!=target)hairFilter.sharedMesh=target;
        }
        void ReleaseFibres(){
            if(strands)Object.Destroy(strands);
            if(wideStrands)Object.Destroy(wideStrands);
            if(strandMaterial)Object.Destroy(strandMaterial);
        }
    }
}
