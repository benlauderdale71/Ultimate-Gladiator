using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
namespace Gladiators {
    internal sealed partial class FighterView {
        float time,effort,floorY,inhale;
        static float Ramp(float a,float b,float x)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x));
        sealed partial class FieldBody {
            readonly int identity=51;
            Vector3[] source,normal,world,portrait,shading,bind;
            Mesh mesh=null;
            MeshRenderer surface=null;
            Material material=null;
            Vector3[] trailing=new Vector3[3];
            Matrix4x4[] transform;
            int hips,chest,spine,spine1,head;
            int[] leg,arm;
            byte[] weights,joints;
            bool falling;
            static Vector3 Read(BinaryReader r)=>new Vector3(r.ReadSingle(),r.ReadSingle(),-r.ReadSingle());
            static void Main(){new FieldBody().Run();}
            static void Check(bool ok,string why){if(!ok)throw new InvalidDataException(why);}
            void Run(){
                int count;
                var armIds=new HashSet<int>();
                Vector2[] uv;int[] triangles;
                using(var r=new BinaryReader(File.OpenRead("Unity/Assets/StreamingAssets/Expansion/51.bytes"))){
                    Check(r.ReadUInt32()==0x31505247 && r.ReadInt32()==51,"Incorrect fighter");
                    count=r.ReadInt32();int n=r.ReadInt32(),bones=r.ReadInt32();
                    var ids=new Dictionary<string,int>();
                    bind=new Vector3[bones];transform=new Matrix4x4[bones];
                    for(int i=0;i<bones;i++){
                        ids.Add(r.ReadString(),i);bind[i]=Read(r);
                        transform[i]=Matrix4x4.identity;
                    }
                    foreach(string arm in new[]{"RightArm","LeftArm","RightForeArm","LeftForeArm"})armIds.Add(ids[arm]);
                    head=ids["Head"];hips=ids["Hips"];chest=ids["Spine2"];spine=ids["Spine"];spine1=ids["Spine1"];
                    leg=new[]{ids["RightUpLeg"],ids["LeftUpLeg"]};
                    arm=new[]{ids["RightArm"],ids["LeftArm"]};
                    source=new Vector3[count];normal=new Vector3[count];world=new Vector3[count];uv=new Vector2[count];
                    for(int i=0;i<count;i++)source[i]=Read(r);
                    for(int i=0;i<count;i++)normal[i]=Read(r);
                    for(int i=0;i<count;i++)uv[i]=new Vector2(r.ReadSingle(),1-r.ReadSingle());
                    joints=r.ReadBytes(count*4);weights=r.ReadBytes(count*4);
                    triangles=new int[n];
                    for(int i=0;i<n;i+=3){triangles[i]=r.ReadUInt16();triangles[i+2]=r.ReadUInt16();triangles[i+1]=r.ReadUInt16();}
                }
                var before=(Vector3[])source.Clone();
                var originalUV=(Vector2[])uv.Clone();
                triangles=CleanShells(triangles);
                FitRikishi(triangles);
                // Check specific anatomical changes separately from aggregate
                // counts so a moved tunic cannot stand in for a changed face.
                int eyeSamples=0,lipSamples=0,earSamples=0,cheekSamples=0;
                float socket=0,seamMotion=0,earRetraction=0,cheekRetraction=0;
                float tieMin=1,tieMax=-1,bunMin=1,bunMax=-1;
                var weld=new Dictionary<Vector3,int>();
                int welded=0;
                for(int i=0;i<count;i++){
                    Vector3 p=before[i],q=source[i],d=q-p;
                    if(p.y<1.35f||Mathf.Abs(p.x)>.20f)continue;
                    if(weld.TryGetValue(p,out int twin)){
                        Check((source[twin]-q).sqrMagnitude<1e-12f,"Face seam separated");
                        welded++;
                    }else weld.Add(p,i);
                    float x=Mathf.Abs(p.x),z=-p.z;
                    float drift=Mathf.Sqrt(d.x*d.x+d.y*d.y);
                    if(Mathf.Abs(x-.049f)<.012f&&Mathf.Abs(p.y-1.539f)<.005f&&z>.182f){
                        socket=Mathf.Max(socket,drift);eyeSamples++;
                    }
                    if(x<.017f&&Mathf.Abs(p.y-1.452f)<.004f&&z>.196f){
                        seamMotion=Mathf.Max(seamMotion,drift);lipSamples++;
                    }
                    if(x>.115f&&p.y>1.49f&&p.y<1.585f&&z>.032f&&z<.077f){
                        earRetraction+=x-Mathf.Abs(q.x);earSamples++;
                    }
                    if(x>.08f&&z>.07f&&p.y>1.46f&&p.y<1.48f){
                        cheekRetraction+=x-Mathf.Abs(q.x);cheekSamples++;
                    }
                    if(p.y>1.702f&&p.y<=1.708f){tieMin=Mathf.Min(tieMin,q.x);tieMax=Mathf.Max(tieMax,q.x);}
                    if(p.y>1.734f&&p.y<=1.750f){bunMin=Mathf.Min(bunMin,q.x);bunMax=Mathf.Max(bunMax,q.x);}
                }
                Check(eyeSamples>=16&&socket<.002f&&lipSamples>=10&&seamMotion<.004f,"Eye or lip registration drift");
                Check(earSamples>300&&earRetraction/earSamples>.004f,"Pinna lost its contour");
                Check(cheekSamples>=15&&cheekRetraction/cheekSamples>.011f,"Lost jowl taper");
                Check(tieMax-tieMin>.05f && bunMax-bunMin>(tieMax-tieMin)*1.5f,"Unformed knot");
                Check(welded>50,"No split vertices tested");
                Console.WriteLine($"Eye/lip peak planar drift {1000*socket:F2}/{1000*seamMotion:F2} mm. Mean ear/jowl inset {1000*earRetraction/earSamples:F2}/{1000*cheekRetraction/cheekSamples:F2} mm. Welds {welded}.");
                Console.WriteLine($"Root width {(tieMax-tieMin)*1000:F1} mm, fan width {(bunMax-bunMin)*1000:F1} mm.");
                int facePoints=0,changed=0;
                float sculpt=0;
                for(int i=0;i<count;i++){
                    var p=before[i];
                    float d=(source[i]-p).magnitude;
                    if(d>.0005f){changed++;if(p.y>1.38f&&Mathf.Abs(p.x)<.18f)facePoints++;}
                    sculpt=Mathf.Max(sculpt,d);
                    if(Mathf.Abs(p.x)>.6f||p.y<.6f)Check(d<1e-6f,"Sculpt moved a hand or leg");
                }
                Check(changed>500 && facePoints>400 && sculpt<.035f,"Missing or excessive surface displacement");
                int staticFold=0;
                for(int i=0;i<triangles.Length;i+=3){
                    int a=triangles[i],b=triangles[i+1],c=triangles[i+2];
                    var prev=Vector3.Cross(before[b]-before[a],before[c]-before[a]);
                    var actual=Vector3.Cross(source[b]-source[a],source[c]-source[a]);
                    if(prev.sqrMagnitude>1e-11f&&Vector3.Dot(prev,actual)<0){
                        staticFold++;
                        if(staticFold<6)Console.WriteLine($"Sculpt fold {before[a]:F4} {before[b]:F4} {before[c]:F4}");
                    }
                }
                Check(staticFold==0,"Sculpture reversed scan triangles");
                FitWrap();
                var faces=new List<int>(triangles);var shade=new Color32[count];
                var regions=new List<Vector4>(count);
                for(int i=0;i<count;i++){
                    float limb=0;
                    for(int k=4*i;k<4*i+4;k++)if(armIds.Contains(joints[k]))limb+=weights[k]/255f;
                    regions.Add(new Vector4(0,0,0,limb));
                }
                portrait=(Vector3[])source.Clone();shading=(Vector3[])normal.Clone();
                CutSinglet(faces,ref uv,ref shade,regions);
                var guides=CombCrown(portrait,shading);
                foreach(int hz in new[]{24,30,60,120}){
                    var knot=new KnotMotion();float dt=1f/hz;
                    var pivot=Vector3.up*1.71f;
                    knot.Step(pivot,dt);
                    for(int i=0;i<hz/2;i++){
                        pivot+=Vector3.right*(1.25f*dt);
                        knot.Step(pivot,dt);
                    }
                    var hold=knot.lag;
                    Check(hold.x<-.0018f&&hold.magnitude<.001851f,"Knot acceleration");
                    knot.Step(pivot,0);
                    Check(knot.lag.Equals(hold),"Repeated pose moved hair");
                    float guideMotion=0;
                    foreach(var g in guides){
                        var bent=knot.Bend(g.across,g.along);
                        Check(Mathf.Abs(bent.magnitude-g.along.magnitude)<.000001f,"Guide stretched");
                        guideMotion=Mathf.Max(guideMotion,(bent-g.along).magnitude);
                    }
                    Check(guideMotion>.0008f&&guideMotion<=.001851f,"Guide bend outside flyaway range");
                    for(int i=0;i<hz/2;i++)knot.Step(pivot,dt);
                    Check(knot.lag.sqrMagnitude<1e-12f,"Knot did not settle");
                    knot.Step(pivot+Vector3.right,dt);
                    Check(knot.lag.Equals(Vector3.zero),"Camera reset left hair offset");
                    Console.WriteLine($"Knot at {hz} Hz, {guideMotion*1000:F3} mm peak lateral movement");
                }
                var seen=new HashSet<Vector3>();
                float tallest=0;
                foreach(var g in guides){
                    Check(seen.Add(portrait[g.vertex]),"Hair roots duplicated at UV seam");
                    Check(g.along.magnitude>=.0039f&&g.along.magnitude<=.0121f&&
                        Mathf.Abs(Vector3.Dot(g.along.normalized,shading[g.vertex]))<.001f,
                        "Guide length or tangent outside bounds");
                    Check(g.lift>0&&g.lift<.0035f,"Floating hair");
                    tallest=Mathf.Max(tallest,g.lift);
                }
                Check(guides.Length>=200&&guides.Length<=512,"Knot silhouette density");
                Console.WriteLine($"{guides.Length} distinct strand roots, {guides.Length*3} ribbon triangles, max guide lift {1000*tallest:F2} mm.");
                var studio=(Vector3[])source.Clone();
                FitProportions(triangles);
                float span=(Proportions(new Vector3(.051f,1.538f,-.199f))-
                            Proportions(new Vector3(-.047f,1.538f,-.199f))).magnitude;
                int changedArms=0,changedCalves=0,flipped=0;
                for(int i=0;i<count;i++){
                    Vector3 p=studio[i];
                    float distance=(p-source[i]).magnitude;
                    if(p.y<.073f||Mathf.Abs(p.x)>.739f)Check(distance<1e-6f,"Contact surface displaced");
                    if(distance>.001f&&p.y<.46f)changedCalves++;
                    if(distance>.001f&&Mathf.Abs(p.x)>.339f&&p.y>1.19f)changedArms++;
                    Check(normal[i].sqrMagnitude>.5f&&normal[i].sqrMagnitude<1.1f,"Invalid transported normal");
                }
                for(int j=0;j<triangles.Length;j+=3){
                    int a=triangles[j],b=triangles[j+1],c=triangles[j+2];
                    var old=Vector3.Cross(studio[b]-studio[a],studio[c]-studio[a]);
                    var next=Vector3.Cross(source[b]-source[a],source[c]-source[a]);
                    if(old.sqrMagnitude>1e-11f&&Vector3.Dot(old,next)<=0)flipped++;
                }
                Console.WriteLine($"Fitted eye spacing {1000*span:F2} mm, {changedArms} arm and {changedCalves} lower leg samples, {flipped} inverted faces.");
                Check(span>.069f&&span<.077f&&flipped==0&&changedCalves>200&&changedArms>200,"Envelope regression");
                Array.Copy(source,portrait,count);Array.Copy(normal,shading,count);
                for(int i=0;i<knitEdges.Length;i++){
                    var e=knitEdges[i];
                    portrait[count+i]=(portrait[e.a]+portrait[e.b])*.5f;
                    shading[count+i]=(shading[e.a]+shading[e.b]).normalized;
                }
                int size=portrait.Length;
                int locks=0,cloth=0,digits=0;
                foreach(var cut in knitPoints){
                    if(cut.chest>2.5f)digits++;
                    else if(cut.chest>1.5f)locks++;
                    else cloth++;
                }
                Console.WriteLine($"Vertices {size}. Combed locks {locks}. Finger points {digits}.");
                var beds=new int[10];
                foreach(var cut in knitPoints){
                    if(cut.chest<2.5f || shade[cut.index].b<20)continue;
                    int side=portrait[cut.index].x<0?0:1;
                    int distal=cut.frame-arm[side]-5;
                    if(distal>=0&&distal<15&&distal%3==0)beds[5*side+distal/3]++;
                }
                Console.WriteLine($"Integrated nail samples by digit {string.Join(",",beds)}.");
                foreach(int samples in beds)Check(samples>=3,"Missing nail plate");
                Check(locks>1600&&cloth>8000,"Missing combed knot or jersey folds");
                Check(uv.Length==size&&shade.Length==size&&regions.Count==size&&shading.Length==size,"Misaligned vertex streams");
                for(int i=0;i<count;i++)Check(uv[i].Equals(originalUV[i]),"UV moved");
                Check(size>count+100 && size<40000 && faces.Count%3==0,"Unexpected density");
                var flat=(Vector3[])portrait.Clone();var normals=(Vector3[])shading.Clone();
                var v=new FighterView();
                var lookup=new Dictionary<Vector3,int>();var pairs=new List<(int,int)>();
                for(int j=0;j<size;j++){
                    if(lookup.TryGetValue(flat[j],out int old))pairs.Add((old,j));
                    else lookup.Add(flat[j],j);
                }
                int inversions=0;float peak=0,seam=0,minArea=1,maxArea=1;
                var previous=new Vector3[size];float motion=0;
                for(int sample=0;sample<16;sample++){
                    float t=sample*Mathf.PI/8;
                    v.time=.5f*t;v.effort=.5f+.5f*Mathf.Sin(t);v.floorY=0;
                    v.inhale=Mathf.Cos(t)*(.72f+.28f*v.effort)-.55f*v.effort;
                    falling=false;
                    trailing[0]=new Vector3(.024f*Mathf.Sin(t),.030f*Mathf.Cos(t),-.02f*Mathf.Sin(t));
                    trailing[1]=new Vector3(0,.03f*Mathf.Sin(t),0);
                    trailing[2]=-trailing[1];
                    Array.Copy(flat,portrait,size);Array.Copy(normals,shading,size);
                    DrapeRikishi(v);
                    foreach(var pair in pairs)seam=Mathf.Max(seam,(portrait[pair.Item1]-portrait[pair.Item2]).magnitude);
                    for(int i=0;i<size;i++){
                        float d=(portrait[i]-flat[i]).magnitude;
                        Check(d<.05f && shading[i].sqrMagnitude<1.1f,"Non-finite or excessive change");
                        peak=Mathf.Max(peak,d);
                        if(sample>0)motion=Mathf.Max(motion,(portrait[i]-previous[i]).magnitude);
                        previous[i]=portrait[i];
                    }
                    for(int i=0;i<faces.Count;i+=3){
                        int a=faces[i],b=faces[i+1],c=faces[i+2];
                        var rest=Vector3.Cross(flat[b]-flat[a],flat[c]-flat[a]);
                        if(rest.sqrMagnitude<1e-11f)continue;
                        var next=Vector3.Cross(portrait[b]-portrait[a],portrait[c]-portrait[a]);
                        float area=Vector3.Dot(rest,next)/rest.sqrMagnitude;
                        if(area<0){
                            inversions++;
                            if(sample==0 || inversions<3)Console.WriteLine($"Cloth fold {flat[a]:F4} {flat[b]:F4} {flat[c]:F4}");
                        }
                        minArea=Mathf.Min(area,minArea);maxArea=Mathf.Max(area,maxArea);
                    }
                }
                Console.WriteLine($"{count} scan vertices, {changed} sculpted over 0.5 mm incl. {facePoints} head/neck. Peak {sculpt*1000:F2} mm.");
                Console.WriteLine($"Additional {knitEdges.Length} vertices and {(faces.Count-triangles.Length)/3} triangles, {cloth} cloth and {locks} combed-knot samples.");
                Console.WriteLine($"16 breathing/lag samples. Peak offset {peak*1000:F2} mm, peak change {motion*1000:F2} mm, {pairs.Count} seam pairs, gap {seam*1000:F4} mm, projected area {minArea:F3} to {maxArea:F3}, inversions {inversions}.");
                Check(motion>.001f && motion<.010f && seam<.00001f && inversions==0 &&
                      minArea>.24f && maxArea<2f,"Motion, orientation or seam regression");

                // Isolate the corrective deformation at identical breath and
                // lag. Keep the input mesh fixed and bend one side's joints.
                for(int side=0;side<2;side++){
                    int elbow=arm[side]+1,hip=leg[side];
                    float angle=(side==0?-85:85)*Mathf.Deg2Rad;
                    var r=Matrix4x4.identity;
                    r.m00=r.m22=Mathf.Cos(angle);r.m02=Mathf.Sin(angle);r.m20=-r.m02;
                    var offset=bind[elbow]-r.MultiplyVector(bind[elbow]);
                    r.m03=offset.x;r.m13=offset.y;r.m23=offset.z;
                    transform[elbow]=r;
                    angle=64*Mathf.Deg2Rad;
                    r=Matrix4x4.identity;
                    r.m11=r.m22=Mathf.Cos(angle);r.m21=Mathf.Sin(angle);r.m12=-r.m21;
                    transform[hip]=r;
                    Array.Copy(flat,portrait,size);Array.Copy(normals,shading,size);
                    DrapeRikishi(v);
                    float bulge=0,hem=0,leak=0;
                    foreach(var f in armFlexions){
                        int i=f.vertex;
                        float d=(portrait[i]-previous[i]).magnitude;
                        if(f.side==side)bulge=Mathf.Max(bulge,d);
                        else leak=Mathf.Max(leak,d);
                        Check(shading[i].sqrMagnitude>.99f&&shading[i].sqrMagnitude<1.01f,"Bent elbow normal invalid");
                    }
                    foreach(var cut in knitPoints){
                        if(cut.gather<=.01f)continue;
                        int i=cut.index;
                        float lift=portrait[i].y-previous[i].y;
                        if(Mathf.Abs(cut.seat-side)<.01f)hem=Mathf.Max(hem,lift);
                        if(Mathf.Abs(cut.seat-side)>.99f)leak=Mathf.Max(leak,Mathf.Abs(lift));
                    }
                    foreach(var pair in pairs)seam=Mathf.Max(seam,(portrait[pair.Item1]-portrait[pair.Item2]).magnitude);
                    Console.WriteLine($"Side {side} elbow correction {1000*bulge:F2} mm, raised hem {1000*hem:F2} mm, opposite side {1000*leak:F3} mm, seam gap {1000*seam:F4} mm.");
                    Check(bulge>.003f&&bulge<.014f&&hem>.008f&&hem<.020f&&seam<.00001f&&leak<.00025f,"One-sided flexion regression");
                    // Skin the bent arm using its actual scan weights. Compare
                    // the same pose before and after the muscle correction.
                    Array.Copy(flat,portrait,size);Array.Copy(normals,shading,size);
                    for(int i=0;i<count;i++){
                        var q=Vector3.zero;
                        for(int k=i*4;k<i*4+4;k++)
                            q+=transform[joints[k]].MultiplyPoint3x4(flat[i])*(weights[k]/255f);
                        portrait[i]=q;
                    }
                    var skinned=(Vector3[])portrait.Clone();
                    FlexArms();
                    int flexFaces=0,flexFlips=0;
                    for(int i=0;i<triangles.Length;i+=3){
                        int a=triangles[i],b=triangles[i+1],c=triangles[i+2];
                        float x=flat[a].x*(side==0?-1:1);
                        if(x<.34f||x>.665f||flat[a].y<1.22f)continue;
                        var prior=Vector3.Cross(skinned[b]-skinned[a],skinned[c]-skinned[a]);
                        if(prior.sqrMagnitude<1e-11f)continue;
                        var after=Vector3.Cross(portrait[b]-portrait[a],portrait[c]-portrait[a]);
                        flexFaces++;
                        if(Vector3.Dot(prior,after)<=0)flexFlips++;
                    }
                    Console.WriteLine($"Side {side} bent arm with {flexFaces} weighted triangles, {flexFlips} inverted by flexion.");
                    Check(flexFaces>100&&flexFlips==0,"Bent arm surface regression");
                    transform[elbow]=transform[hip]=Matrix4x4.identity;
                }
                // Pose both hands with their actual skinning weights. Compare
                // each displaced triangle to the same flexion before detail.
                int reversed=0,checkedFaces=0;
                float relief=0,gap=0;
                for(int sample=0;sample<=4;sample++){
                    for(int side=0;side<2;side++){
                        int palm=arm[side]+2;
                        for(int j=0;j<5;j++)for(int k=0;k<3;k++){
                            int bone=palm+1+j*3+k;
                            // Sweep the unarmed press through a 79% hold.
                            // Use a single bend plane as a repeatable stress pose.
                            float open=j==4?7:k==0?-13+j*2:k==1?3+j:6;
                            float curl=j==4?(k==0?36:k==1?25:22):(k==0?76:k==1?88:56)+1.3f*j;
                            float bend=sample==0?open:Mathf.Lerp(j==4?5:9+4*k+j,curl,(sample-1)*.79f/3);
                            float angle=(side==0?1:-1)*bend*Mathf.Deg2Rad;
                            var r=Matrix4x4.identity;
                            r.m00=r.m11=Mathf.Cos(angle);r.m10=Mathf.Sin(angle);r.m01=-r.m10;
                            var t=bind[bone]-r.MultiplyVector(bind[bone]);
                            r.m03=t.x;r.m13=t.y;r.m23=t.z;
                            transform[bone]=transform[k==0?palm:bone-1]*r;
                        }
                    }
                    Array.Copy(flat,portrait,size);Array.Copy(normals,shading,size);
                    for(int i=0;i<count;i++){
                        if(Mathf.Abs(flat[i].x)<.60f)continue;
                        var q=Vector3.zero;
                        for(int k=4*i;k<4*i+4;k++)
                            q+=transform[joints[k]].MultiplyPoint3x4(flat[i])*(weights[k]/255f);
                        portrait[i]=q;
                    }
                    for(int k=0;k<knitEdges.Length;k++){
                        var e=knitEdges[k];
                        portrait[count+k]=(portrait[e.a]+portrait[e.b])*.5f;
                    }
                    var bare=(Vector3[])portrait.Clone();
                    DrapeRikishi(v);
                    foreach(var pair in pairs){
                        int i=pair.Item1,j=pair.Item2;
                        if(Mathf.Abs(flat[i].x)>.68f)
                            gap=Mathf.Max(gap,((portrait[i]-bare[i])-(portrait[j]-bare[j])).magnitude);
                    }
                    for(int i=0;i<faces.Count;i+=3){
                        int a=faces[i],b=faces[i+1],c=faces[i+2];
                        if(Mathf.Abs(flat[a].x)<.68f)continue;
                        relief=Mathf.Max(relief,(portrait[a]-bare[a]).magnitude);
                        var prev=Vector3.Cross(bare[b]-bare[a],bare[c]-bare[a]);
                        if(prev.sqrMagnitude<1e-11f)continue;
                        checkedFaces++;
                        var now=Vector3.Cross(portrait[b]-portrait[a],portrait[c]-portrait[a]);
                        if(Vector3.Dot(prev,now)<0)reversed++;
                    }
                }
                Console.WriteLine($"Five test grips, {checkedFaces} hand triangles. Peak relief {relief*1000:F2} mm, added seam gap {gap*1000:F4} mm, inversions {reversed}.");
                Check(checkedFaces>20000 && relief>.001f && relief<.0021f && gap<.00001f && reversed==0,"Hand grip regression");
            }
        }
    }
}
