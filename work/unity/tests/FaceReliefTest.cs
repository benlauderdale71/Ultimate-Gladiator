using System;
using System.IO;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gladiators {
    internal sealed partial class FighterView {
        float time,effort,floorY,eyelids,inhale,exhale,focusLoad,flinch;
        Vector2 gaze;
        float skinDelta;
        object filmOpponent;
        int skinFlash;
        static float Ramp(float a,float b,float x)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x));
        sealed partial class FieldBody {
            readonly int skinWorkers=4;
            readonly SpanTeam fieldTeam=new SpanTeam();
            sealed class SpanTeam {
                public void For(int n,Action<int> solve){
                    // Reverse partition order to catch reads of a previous lane.
                    for(int i=n-1;i>=0;i--)solve(i);
                }
            }
            // Stand-ins only for native mesh upload and material properties.
            // RefineHead, the shape functions and BakeRelief are the live code.
            class Input {
                internal Vector3 left,right;
                internal Vector3 GetVector(string id)=>id=="_FieldL"?left:right;
                internal void SetVectorArray(string key,Vector4[] volumes){
                    if(key!="_BodyShelter"||volumes.Length!=9)throw new InvalidDataException("Missing posed volumes");
                    foreach(var v in volumes)if(!(v.w>.05f && v.w<.30f && v.sqrMagnitude<25))
                        throw new InvalidDataException("Incorrect posed volume");
                }
            }
            class Output {
                internal IndexFormat indexFormat;
                internal Bounds bounds;
                internal Vector3[] vertices,normals;
                internal Vector2[] uv;
                internal Color32[] colors32;
                internal List<int> faces;
                internal void Clear(){}
                internal void GetUVs(int i,List<Vector4> values){values.AddRange(new Vector4[vertices.Length]);}
                internal void SetUVs<T>(int i,IEnumerable<T> values){}
                internal void SetTriangles(List<int> indices,int sub,bool bounds){faces=indices;}
                int count;
                bool loaded;
                internal void SetVertexBufferParams(int size,VertexAttributeDescriptor[] attrs){
                    count=size;
                    if(attrs.Length!=7||attrs[0].stream!=0||attrs[1].stream!=1||attrs[6].stream!=2||
                       System.Runtime.InteropServices.Marshal.SizeOf<SurfaceBind>()!=52)
                        throw new InvalidDataException("Unexpected field stream layout");
                }
                internal void SetVertexBufferData<T>(T[] data,int start,int dst,int size,int stream,MeshUpdateFlags flags=MeshUpdateFlags.Default){
                    if(start!=0||dst!=0||data.Length!=size||size!=count||stream>2)
                        throw new InvalidDataException("Mis-sized field stream");
                    if(stream==2){
                        if(loaded||typeof(T)!=typeof(SurfaceBind))throw new InvalidDataException("Static data updated during pose");
                        loaded=true;
                    }else if(typeof(T)!=typeof(Vector3))throw new InvalidDataException("Field pose stream type");
                }
            }
            Output mesh=new Output();
            // This isolated fixture never enters the fall solver.
            static void SupportLanding(Vector3[] p,Vector3[] n,float floor)=>throw new InvalidOperationException("Unexpected landing in head-only fixture");
            Input material=new Input();
            MeshRenderer surface;
            int identity;
            Vector3[] source,normal,world,direction,bind;
            Vector3[] trailing=new Vector3[3];
            Matrix4x4[] transform;
            int hips,chest,spine,spine1,head;
            int[] leg,arm;
            readonly Vector3[] holdPoint=new Vector3[2];
            byte[] weights,joints;
            bool falling;
            static Vector3 Read(BinaryReader r)=>new Vector3(r.ReadSingle(),r.ReadSingle(),-r.ReadSingle());
            static short[] Depth(string name){
                byte[] bytes=File.ReadAllBytes("Unity/Assets/Resources/Desktop/"+name+".bytes");
                var data=new short[bytes.Length/2];
                Buffer.BlockCopy(bytes,0,data,0,bytes.Length);
                return data;
            }
            static bool stress;
            static void Main(string[] args){
                stress=Array.IndexOf(args,"--stress")>=0;
                var depth=Depth("FacialDepth");var pages=Depth("PortraitDepth");
                headformDepth=Depth("HeadformDepth");
                if(headformDepth.Length!=5*65*136)throw new InvalidDataException("Unexpected headform dimensions");
                string chart=File.ReadAllText("Unity/Assets/Scripts/FieldMaterials.cs");
                foreach(Match m in Regex.Matches(chart,@"case (\d+): Register\(Weave\.\w+,\s*(.*?)\);")){
                    int id=int.Parse(m.Groups[1].Value);
                    var val=Array.ConvertAll(m.Groups[2].Value.Split(','),x=>int.Parse(x));
                    new FieldBody().Verify(id,val,depth,pages);
                }
                Console.WriteLine($"{models} expressive heads, {changed} expression vertices, {sampleCount} normal comparisons, {seams} matching UV duplicates.");
                Console.WriteLine($"Arcade one-frame expression step at 60 Hz, {sampledHeads} heads and {samples} vertices. RMS {1000*Math.Sqrt(snap/samples):F4} mm direct, {1000*Math.Sqrt(eased/samples):F4} mm filtered. Reduction {(1-Math.Sqrt(eased/snap))*100:F2}%.");
                if(sampledHeads<70||!(snap>eased && eased>0))throw new InvalidDataException("Arcade response regression");
                Console.WriteLine($"Mean angular error vs recomputed normal change: frozen {before/sampleCount:F4} deg, baked {after/sampleCount:F4} deg. Reduction {(1-after/before)*100:F2}%.");
                Console.WriteLine($"Form use small/medium/large/long/short {string.Join("/",profileUse)}. Adjusted {adjusted} vertices over 0.1 mm, max offset {peak:F3} mm.");
                if(adjusted<10000||peak>3.86f)throw new InvalidDataException("Headform influence or bound");
                if(failed!=0||models<30||seams==0||before<=0||!(after<.2*before))throw new InvalidDataException("Facial relief regression");
            }
            static int models,changed,seams,sampleCount,failed;
            static int samples,sampledHeads;
            static double snap,eased;
            static int[] profileUse=new int[5];
            static int adjusted;
            static float peak;
            static double before,after;
            void Verify(int id,int[] val,short[] depth,short[] pages){
                identity=id;
                material.left=new Vector3(val[0],val[1],val[2]);
                material.right=new Vector3(val[3],val[4],val[5]);
                int[] triangles;
                using(var r=new BinaryReader(File.OpenRead("Unity/Assets/StreamingAssets/Expansion/"+id+".bytes"))){
                    if(r.ReadUInt32()!=0x31505247||r.ReadInt32()!=id)throw new InvalidDataException("Wrong model");
                    int count=r.ReadInt32(),size=r.ReadInt32(),bones=r.ReadInt32();
                    var ids=new Dictionary<string,int>();
                    bind=new Vector3[bones];transform=new Matrix4x4[bones];
                    for(int i=0;i<bones;i++){
                        ids.Add(r.ReadString(),i);bind[i]=Read(r);transform[i]=Matrix4x4.identity;
                    }
                    head=ids["Head"];hips=ids["Hips"];chest=ids["Spine2"];
                    if(id==51){spine=ids["Spine"];spine1=ids["Spine1"];}
                    leg=new[]{ids["RightUpLeg"],ids["LeftUpLeg"]};arm=new[]{ids["RightArm"],ids["LeftArm"]};
                    source=new Vector3[count];normal=new Vector3[count];world=new Vector3[count];
                    for(int i=0;i<count;i++)source[i]=Read(r);
                    for(int i=0;i<count;i++)normal[i]=Read(r);
                    r.BaseStream.Position+=count*8;
                    joints=r.ReadBytes(count*4);weights=r.ReadBytes(count*4);
                    triangles=new int[size];
                    for(int i=0;i<size;i+=3){triangles[i]=r.ReadUInt16();triangles[i+2]=r.ReadUInt16();triangles[i+1]=r.ReadUInt16();}
                }
                triangles=FitHeadPieces(id,triangles,source,normal,bind[head]);
                if(id==51)FitRikishi(triangles);
                else {
                    var eyes=bind[head]+.0005f*new Vector3(val[0]+val[3],val[1]+val[4],-val[2]-val[5]);
                    float unit=Mathf.Clamp((val[3]-val[0])/64f,.81f,1.48f);
                    FitFieldSurface(id,triangles,source,normal,world,eyes,unit,(bind[arm[0]]+bind[arm[1]])*.5f,depth,pages);
                }
                mesh.vertices=source;
                RefineHead(triangles,new Vector2[source.Length],new Color32[source.Length]);
                if(expression.Length==0)return;
                float eyeUnit=Mathf.Clamp((val[3]-val[0])/64f,.81f,1.48f);
                var pivot=bind[head]+.0005f*new Vector3(val[0]+val[3],val[1]+val[4],-val[2]-val[5]);
                int profile=ChooseHeadform(portrait,pivot,eyeUnit,out float bias);
                if(profile<0)throw new InvalidDataException("Insufficient landmarks on "+id);
                profileUse[profile]++;
                foreach(var e in expression){
                    var p=(portrait[e.i]-pivot)*(1000/eyeUnit);
                    float x=Mathf.Abs(p.x),y=p.y;
                    float offset=Mathf.Abs(e.calibration)*1000;
                    if(offset>.1f)adjusted++;
                    peak=Mathf.Max(peak,offset);
                    if((Mathf.Abs(x-32)<10&&Mathf.Abs(y)<3||x<18&&Mathf.Abs(y+59)<4)&&offset>.001f)
                        throw new InvalidDataException("Headform moved protected eyes or mouth "+id);
                }
                if(id==51){
                    Array.Copy(source,portrait,source.Length);Array.Copy(normal,shading,normal.Length);
                    for(int j=0;j<spans.Length;j++){
                        var s=spans[j];
                        portrait[source.Length+j]=(source[s.a]+source[s.b])*.5f+s.lift;
                        shading[source.Length+j]=(normal[s.a]+normal[s.b]).normalized;
                    }
                    DrapeRikishi(new FighterView());
                }
                models++;changed+=expression.Length;
                var map=new int[portrait.Length];
                var welded=new Dictionary<Vector3,int>();
                for(int j=0;j<expression.Length;j++){
                    var p=portrait[expression[j].i];
                    if(!welded.TryGetValue(p,out int slot))welded[p]=slot=j+1;
                    else {
                        for(int k=0;k<6;k++)
                            if(!expression[slot-1].Shape(k).Equals(expression[j].Shape(k)))
                                throw new InvalidDataException("UV split in facial shape "+id);
                        seams++;
                    }
                    map[expression[j].i]=slot;
                }
                var rest=new Vector3[expression.Length+1];
                var posed=new Vector3[rest.Length];
                var points=(Vector3[])portrait.Clone();
                int flips=0;
                double oldError=0,newError=0;
                var poses=new (float effort,float inhale,float lids,float hit,float aim)[]{
                    (0,0,0,0,0),(.3f,1,0,0,1.55f),(.8f,-1,0,0,-1.55f),(1,.5f,1,1,0),
                    (.6f,-.75f,.33f,.25f,.6f),(.15f,0,1,0,0)
                };
                if(stress){
                    int fixedCount=poses.Length;
                    Array.Resize(ref poses,fixedCount+32);
                    var rng=new System.Random(51779+id);
                    float Rand()=>(float)rng.NextDouble();
                    for(int j=fixedCount;j<poses.Length;j++){
                        float hit=j%4==0?Rand():0;
                        float lid=Math.Max(hit,j%3==0?Rand():0);
                        poses[j]=(Rand(),2*Rand()-1,lid,hit,(2*Rand()-1)*1.55f*(1-lid));
                    }
                }
                foreach(var pose in poses){
                    Vector3 Eval(Expression e)=>e.Pose(pose.effort,pose.inhale,pose.lids,pose.hit,pose.aim);
                    foreach(var e in expression){
                        var expected=e.rest+e.strain*pose.effort+e.breath*pose.inhale+e.blink*pose.lids+e.flinch*pose.hit+e.track*pose.aim;
                        if((Eval(e)-expected).sqrMagnitude>1e-14f)throw new InvalidDataException("Expression mismatch "+id);
                        points[e.i]=portrait[e.i]+Eval(e);
                    }
                    Array.Clear(rest,0,rest.Length);Array.Clear(posed,0,posed.Length);
                    var f=mesh.faces;
                    for(int t=0;t<f.Count;t+=3){
                        int a=f[t],b=f[t+1],c=f[t+2];
                        if((map[a]|map[b]|map[c])==0)continue;
                        Vector3 Area(Vector3[] x)=>Vector3.Cross((x[b]-x[a])*1000,(x[c]-x[a])*1000);
                        var initial=Area(portrait);var actual=Area(points);
                        if(initial.sqrMagnitude>1&&Vector3.Dot(initial,actual)<0){
                            if(flips<2)Console.WriteLine($"Face {id} fold {a}/{b}/{c} {pose} {(portrait[a]-pivot)*1000/eyeUnit:F2}");
                            flips++;
                        }
                        for(int h=t;h<t+3;h++){rest[map[f[h]]]+=initial;posed[map[f[h]]]+=actual;}
                    }
                    for(int j=0;j<expression.Length;j++){
                        int i=expression[j].i,slot=map[i];
                        Vector3 r=rest[slot].normalized,n=posed[slot].normalized;
                        if(r.sqrMagnitude<.99f||n.sqrMagnitude<.99f)continue;
                        Vector3 d=Vector3.ClampMagnitude(Eval(relief[j]),.65f)*Mathf.Sign(Vector3.Dot(r,shading[i]));
                        double Error(Vector3 q)=>2*Math.Asin(Math.Min(1,.5*(n-q).magnitude))*180/Math.PI;
                        oldError+=Error(r);newError+=Error((r+d).normalized);sampleCount++;
                    }
                }
                before+=oldError;after+=newError;
                Console.WriteLine($"{id}: {expression.Length} vertices, angular error reduction {(1-newError/oldError)*100:F1}%, reversed triangles {flips}");
                if(flips>0 || !(newError<.2*oldError))failed++;
                if(id!=51){
                    // Exercise the live response, recovery and cut reset on the real expression mesh.
                    direction=normal;
                    Array.Copy(source,world,source.Length);
                    foreach(var mode in new[]{new object(),null}){
                        expressionReady=false;
                        var v=new FighterView { filmOpponent=mode,skinDelta=1f/60 };
                        UploadPortrait(v);
                        v.time+=v.skinDelta;
                        v.effort=v.flinch=v.inhale=1;v.gaze=Vector2.up;
                        UploadPortrait(v);
                        float peakHit=cheekDrive,peakBreath=breathDrive;
                        if(!(peakHit>0 && peakHit<1 && browDrive>0 && browDrive<.78f && eyeDrive>0 && eyeDrive<1))
                            throw new InvalidDataException("Missing expression easing on "+id);
                        if(mode==null){
                            // Q11e Arcade passed these targets straight through.
                            // Measure the first 1/60 s of a full response, then
                            // check convergence independently of this first step.
                            foreach(var e in expression){
                                snap+=(e.Pose(.78f,1.19f,0,1,1)-e.rest).sqrMagnitude;
                                eased+=(e.Pose(browDrive,breathDrive,0,cheekDrive,eyeDrive)-e.rest).sqrMagnitude;
                                samples++;
                            }
                            sampledHeads++;
                        }
                        UploadPortrait(v);
                        if(peakHit!=cheekDrive || peakBreath!=breathDrive)throw new InvalidDataException("Double step on refit "+id);
                        v.effort=v.flinch=v.inhale=0;v.gaze=Vector2.zero;
                        v.skinDelta=0;UploadPortrait(v);
                        if(cheekDrive!=peakHit||!expressionReady)throw new InvalidDataException("Changed frozen expression "+id);
                        v.skinDelta=1f/60;v.time+=v.skinDelta;
                        UploadPortrait(v);
                        if(!(cheekDrive>0 && cheekDrive<peakHit && breathDrive>0 && breathDrive<peakBreath))throw new InvalidDataException("Lost recovery "+id);
                        v.skinDelta=.2f;v.time+=v.skinDelta;UploadPortrait(v);
                        if(cheekDrive!=0 || browDrive!=0 || eyeDrive!=0 || breathDrive!=0)throw new InvalidDataException("Carry after cut "+id);
                        v.skinDelta=1f/60;v.effort=v.inhale=v.flinch=1;
                        for(int step=0;step<12;step++){v.time+=v.skinDelta;UploadPortrait(v);}
                        if(browDrive<.77f || breathDrive<1.18f || cheekDrive<.99f)throw new InvalidDataException("Slow settling "+id);
                        v.flinch=0;
                        v.filmOpponent=mode==null?new object():null;v.skinDelta=0;UploadPortrait(v);
                        if(cheekDrive!=0)throw new InvalidDataException("Carry between modes "+id);
                    }
                }
            }
        }
    }
}
