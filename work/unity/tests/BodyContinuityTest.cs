using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using UnityEngine;

namespace Gladiators {
    internal sealed partial class FighterView {
        // Exercise production ring interpolation against each character's
        // actual bind landmarks and a broad set of opposing chest twists.
        internal static void CheckBodyContinuity(){
            using var r=new BinaryReader(File.OpenRead("Unity/Assets/Resources/Desktop/Contact.bytes"));
            for(int i=0;i<11;i++){
                int n=r.ReadInt32();
                r.BaseStream.Seek(n*2L,SeekOrigin.Current);
            }
            int sections=0;
            float radiusError=0,anchorError=0,beltError=0;
            for(int rig=0;rig<20;rig++){
                r.BaseStream.Seek(24,SeekOrigin.Current);
                var p=new Vector3[18];
                for(int j=0;j<18;j++){r.ReadInt32();p[j]=Point(r);}
                var root=(p[9]+p[15])*.5f;
                for(int twist=-78;twist<=78;twist+=3){
                    var low=new Quaternion(0,.70710678f,0,.70710678f);
                    float yaw=.5f*twist*Mathf.Deg2Rad;
                    var high=low*new Quaternion(0,Mathf.Sin(yaw),0,Mathf.Cos(yaw));
                    if(twist<0)high=new Quaternion(-high.x,-high.y,-high.z,-high.w);
                    var a=root+new Vector3(.14f,-.17f,.025f);
                    var b=p[3]+new Vector3(-.038f,-.22f,.079f);
                    Vector3 InRing(float y,Vector3 at){
                        WaistSection(root,p[3],a,b,low,high,y,out var q,out var off);
                        return q*at+off;
                    }
                    for(int k=0;k<=64;k++){
                        float t=k/64f;
                        var section=Vector3.Lerp(root,p[3],t);
                        var at=InRing(section.y,section);
                        anchorError=Mathf.Max(anchorError,Vector3.Distance(at,Vector3.Lerp(a,b,t)));
                        foreach(var radius in new[]{.175f*Vector3.right,.138f*Vector3.forward}){
                            float width=Vector3.Distance(at,InRing(section.y,section+radius));
                            radiusError=Mathf.Max(radiusError,Mathf.Abs(width-radius.magnitude));
                        }
                        sections++;
                    }
                    if(rig!=2)continue;
                    float line=(.991f-root.y+.14f)/(p[3].y-root.y+.16f)*WaistSteps;
                    int row=(int)line;
                    float delta=(p[3].y-root.y+.16f)/WaistSteps;
                    float y0=root.y-.14f+row*delta;
                    for(int i=0;i<48;i++){
                        float u=2*Mathf.PI*i/48;
                        var pt=new Vector3(.175f*Mathf.Cos(u),.991f,.138f*Mathf.Sin(u));
                        var belt=InRing(.991f,pt);
                        var body=Vector3.Lerp(InRing(y0,pt),InRing(y0+delta,pt),line-row);
                        beltError=Mathf.Max(beltError,Vector3.Distance(body,belt));
                    }
                }
            }
            Console.WriteLine($"{sections} torso sections. Maximum radius error {1000*radiusError:F5} mm, centre error {1000*anchorError:F5} mm, SEAL belt interpolation error {1000*beltError:F4} mm.");
            if(!(sections==20*53*65&&radiusError<.00001f&&anchorError<.00001f&&beltError<.0005f))
                throw new Exception("Waist frame discontinuity");
            FieldBody.CheckLandings();
        }
        sealed partial class FieldBody {
            internal static void CheckLandings(){
                int checks=0;
                float worst=1;
                for(int depth=1;depth<=180;depth+=3){
                    var points=new Vector3[641];var normals=new Vector3[points.Length];
                    for(int i=0;i<points.Length;i++){
                        points[i]=new Vector3(.03f,.004f+.001f*(i-depth),-.022f);
                        normals[i]=new Vector3(.6f,.8f,0);
                    }
                    SupportLanding(points,normals,.004f);
                    for(int i=0;i<points.Length;i++){
                        if(!(points[i].y>=.003999f&&Mathf.Abs(normals[i].magnitude-1)<.00001f))throw new Exception("Floor contact or normal regression");
                        if(i>0)worst=Mathf.Min(worst,(points[i].y-points[i-1].y)*1000);
                        checks++;
                    }
                    if(Mathf.Abs(points[640].y-(.004f+.001f*(640-depth)))>1e-6f)throw new Exception("Landing moved a distant point");
                }
                Console.WriteLine($"{checks} floor samples, minimum retained vertical spacing {100*worst:F2}%.");
                if(!(worst>.399f))throw new Exception("Flattened joint or clothing seam");
            }
        }
    }
    static class BodyContinuityTest {
        static void Main(string[] args){
            AssemblyLoadContext.Default.Resolving+=(context,name)=>name.Name.StartsWith("UnityEngine.")?
                context.LoadFromAssemblyPath(Path.Combine(args[0],name.Name+".dll")):null;
            Run();
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        static void Run(){FighterView.CheckBodyContinuity();}
    }
}
