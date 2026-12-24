using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using UnityEngine;

namespace Gladiators {
    static class ImperialHandsTest {
        static int Main(string[] args){
            AssemblyLoadContext.Default.Resolving+=(context,name)=>name.Name.StartsWith("UnityEngine.") ?
                context.LoadFromAssemblyPath(Path.Combine(args[0],name.Name+".dll")) : null;
            try { Run(); return 0; }
            catch(Exception error){ Console.Error.WriteLine(error); return 1; }
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        static void Run()=>FighterView.TestImperialHands();
    }

    internal sealed partial class FighterView {
        internal static void TestImperialHands(){
            using var reader=new BinaryReader(File.OpenRead("Unity/Assets/StreamingAssets/Expansion/48.bytes"));
            new FieldBody(reader);
        }
        sealed partial class FieldBody {
            // Test-only loader. Use the original and repaired weights on
            // exactly the same mesh, without allocating a renderer.
            internal FieldBody(BinaryReader reader){
                if(reader.ReadUInt32()!=0x31505247||reader.ReadInt32()!=48)
                    throw new InvalidDataException("Wrong Imperial Guard asset");
                identity=48;
                int count=reader.ReadInt32(),size=reader.ReadInt32(),bones=reader.ReadInt32();
                names=new string[bones];bind=new Vector3[bones];source=new Vector3[count];
                for(int i=0;i<bones;i++){names[i]=reader.ReadString();bind[i]=V(reader);}
                for(int i=0;i<count;i++)source[i]=V(reader);
                reader.BaseStream.Position+=count*20; // normals and UVs
                joints=reader.ReadBytes(count*4);weights=reader.ReadBytes(count*4);
                var indices=new int[size];
                for(int i=0;i<size;i++)indices[i]=reader.ReadUInt16();
                for(int side=0;side<2;side++){
                    string prefix=side==0?"Right":"Left";
                    arm[side]=Required(prefix+"Arm");
                    int wrist=Required(prefix+"Hand"),end=wrist+1;
                    while(end<bones&&names[end].StartsWith(prefix+"Hand",StringComparison.Ordinal))end++;
                    if(arm[side]+2!=wrist||end-wrist!=16)throw new InvalidDataException("Hand skeleton changed");
                    fingerEnd[side]=end;
                }
                Console.WriteLine($"Imperial Guard, {count} vertices. Five closure levels per rig.");
                for(int pass=0;pass<2;pass++){
                    if(pass==1){
                        for(int s=0;s<2;s++)GuardHandPivots(s,s==0?"Right":"Left",arm[s]+2);
                        GuardHandWeights();
                    }
                    for(int k=0;k<=4;k++)MeasureHands(indices,k*.25f,pass==1);
                }
            }
            // A standardised open-to-fist stress pose. No weapon projection,
            // animation, cloth or wrist filtering is applied in this test.
            static Quaternion RotateJoint(float degrees,Vector3 axis){
                float half=Mathf.Deg2Rad*degrees*.5f;
                var u=axis.normalized*Mathf.Sin(half);
                return new Quaternion(u.x,u.y,u.z,Mathf.Cos(half));
            }
            void MeasureHands(int[] indices,float curl,bool repaired){
                var q=new Quaternion[bind.Length];
                var t=new Vector3[bind.Length];
                Array.Fill(q,Quaternion.identity);
                for(int s=0;s<2;s++){
                    int wrist=arm[s]+2,sign=s*2-1;
                    var offset=bind[Required(names[wrist]+"Pinky1")]-bind[Required(names[wrist]+"Index1")];
                    float yaw=Mathf.Clamp(Mathf.Atan2(offset.x,offset.z),-.68f,.68f);
                    var row=new Vector3(Mathf.Sin(yaw),0,Mathf.Cos(yaw));
                    var tangent=new Vector3(row.z,0,-row.x);
                    for(int j=wrist+1;j<fingerEnd[s];j++){
                        int k=(j-wrist-1)%3,parent=k==0?wrist:j-1;
                        bool thumb=names[j].Contains("Thumb");
                        var axis=thumb?(k==0?-tangent:-sign*Vector3.up):row;
                        float degrees=thumb?(k==0?36:k==1?25:22):-sign*(k==0?76:k==1?88:56);
                        q[j]=q[parent]*RotateJoint(curl*degrees,axis);
                        if(thumb&&k==0)q[j]*=RotateJoint(-sign*29*curl,row);
                        t[j]=q[parent]*bind[j]+t[parent]-q[j]*bind[j];
                    }
                }
                var posed=new Vector3[source.Length];
                var seams=new Dictionary<Vector3,Vector3>();
                float gap=0;
                for(int i=0;i<source.Length;i++){
                    int sum=0;
                    for(int k=4*i;k<4*i+4;k++){
                        int j=joints[k];
                        posed[i]+=(q[j]*source[i]+t[j])*(weights[k]/255f);
                        sum+=weights[k];
                    }
                    if(sum!=255||!float.IsFinite(posed[i].sqrMagnitude))
                        throw new InvalidDataException($"Invalid deformation at vertex {i}");
                    if(Math.Abs(source[i].x)<.615f)continue;
                    if(seams.TryGetValue(source[i],out var prior))gap=Math.Max(gap,(prior-posed[i]).magnitude);
                    seams[source[i]]=posed[i];
                }
                // Directed triangle edges starting beyond the cuffs. Exclude
                // tiny UV splits from ratios and measure their gap separately.
                var ratios=new List<float>();
                int stretched=0;
                for(int i=0;i<indices.Length;i++){
                    int a=indices[i],b=indices[i%3==2?i-2:i+1];
                    if(Math.Abs(source[a].x)<.615f)continue;
                    float length=(source[a]-source[b]).magnitude;
                    if(length<.002f)continue;
                    float ratio=(posed[a]-posed[b]).magnitude/length;
                    if(ratio>2)stretched++;
                    ratios.Add(ratio);
                }
                if(ratios.Count<4000)throw new InvalidDataException("Insufficient hand samples");
                ratios.Sort();
                float p99=ratios[(int)(ratios.Count*.99f)];
                Console.WriteLine($"{(repaired?"Repaired":"Original")} {curl:P0}, over 2x {stretched}/{ratios.Count}, p99 {p99:F2}, peak {ratios[ratios.Count-1]:F2}, seam {gap*1000:F3} mm");
                if(repaired&&(gap>.00001f||stretched>0||p99>1.7f||curl==1&&p99<1.1f))
                    throw new InvalidDataException("Missing hand flexion, separated seam or excessive stretch");
            }
        }
    }
}
