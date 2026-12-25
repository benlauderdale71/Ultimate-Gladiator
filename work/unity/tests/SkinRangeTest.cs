using System;
using System.IO;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using UnityEngine;

namespace Gladiators {
    static class SkinRangeTest {
        static void Main(string[] args){
            AssemblyLoadContext.Default.Resolving+=(context,name)=>
                name.Name.StartsWith("UnityEngine.")?context.LoadFromAssemblyPath(Path.Combine(args[0],name.Name+".dll")):null;
            Run();
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        static void Run()=>FighterView.VerifyRanges();
    }
    internal sealed partial class FighterView {
        internal static void VerifyRanges()=>FieldBody.CompareRanges();
        sealed partial class FieldBody {
            // Read the authored weights and geometry directly. Only transforms
            // and pending cloth offsets are synthetic. No renderer is created.
            FieldBody(int id,int workers){
                identity=id;skinWorkers=workers;
                using var r=new BinaryReader(File.OpenRead($"Unity/Assets/StreamingAssets/Expansion/{id}.bytes"));
                if(r.ReadInt32()!=0x31505247||r.ReadInt32()!=id)throw new InvalidDataException();
                int n=r.ReadInt32();r.ReadInt32();int bones=r.ReadInt32();
                transform=new Matrix4x4[bones];
                for(int j=0;j<bones;j++){r.ReadString();V(r);}
                source=new Vector3[n];normal=new Vector3[n];world=new Vector3[n];direction=new Vector3[n];
                hems=new float[n];sleeves=new float[n];
                for(int i=0;i<n;i++){
                    source[i]=V(r);
                    if(i%7==0)hems[i]=.71f;
                    if(i%13==0)sleeves[i]=.34f;
                }
                for(int i=0;i<n;i++)normal[i]=V(r);
                r.BaseStream.Position+=8*n;
                joints=r.ReadBytes(4*n);weights=r.ReadBytes(4*n);
            }
            // Reference path before work partitioning.
            void Serial(Matrix4x4 body,float floor){
                for(int i=0;i<source.Length;i++){
                    Vector3 p=Vector3.zero,n=Vector3.zero;
                    for(int j=i*4;j<i*4+4;j++){
                        if(weights[j]==0)continue;
                        float w=weights[j]/255f;
                        ref var t=ref transform[joints[j]];
                        p+=t.MultiplyPoint3x4(source[i])*w;
                        n+=t.MultiplyVector(normal[i])*w;
                    }
                    if((identity==49||identity==29||identity==35||identity==37)&&hems[i]>0){
                        var local=source[i];
                        float fold=Ramp(.124f,.023f,Mathf.Abs(local.x))*Ramp(.041f,.111f,local.z)*hems[i];
                        p=Vector3.Lerp(p,body.MultiplyPoint3x4(local)+Vector3.up*.05f,fold*.74f);
                    }
                    p+=hems[i]*trailing[0]+sleeves[i]*trailing[source[i].x<0?1:2];
                    if(source[i].y<.15f)p.y=Mathf.Max(.001f-floor,p.y);
                    world[i]=p;direction[i]=n.normalized;
                }
            }
            static long Check(int id,int workers,bool measure){
                var actor=new FieldBody(id,workers);
                var body=Matrix4x4.identity;body.m13=.035f;
                int n=actor.source.Length;
                var p=new Vector3[n];var v=new Vector3[n];
                int poses=measure?12:3;
                for(int step=0;step<poses;step++){
                    for(int j=0;j<actor.transform.Length;j++){
                        ref var mat=ref actor.transform[j];
                        mat=body;
                        float a=.0013f*j*(step-3);
                        mat.m00=mat.m11=(float)Math.Cos(a);
                        mat.m01=-(mat.m10=(float)Math.Sin(a));
                        mat.m03=.041f*j;mat.m13=.04f*(step-4);
                    }
                    actor.trailing[0]=new Vector3(.011f*step,.001f*step,.014f);
                    actor.trailing[1]=new Vector3(.014f,.02f,.007f);
                    actor.trailing[2]=new Vector3(-.009f,.001f,-.015f);
                    actor.Serial(body,.002f);
                    actor.world.CopyTo(p,0);actor.direction.CopyTo(v,0);
                    Array.Clear(actor.world,0,n);Array.Clear(actor.direction,0,n);
                    actor.SkinBody(body,.002f);
                    for(int i=0;i<n;i++)if(!p[i].Equals(actor.world[i])||!v[i].Equals(actor.direction[i]))
                        throw new Exception($"Range mismatch {id} {i} phase {step}");
                }
                if(measure){
                    var times=new double[2,11];const int reps=32;
                    for(int k=0;k<13;k++)for(int i=0;i<2;i++){
                        int j=(k+i)&1;
                        long start=Stopwatch.GetTimestamp();
                        for(int r=0;r<reps;r++){
                            if(j==0)actor.Serial(body,.002f);
                            else actor.SkinBody(body,.002f);
                        }
                        if(k>1)times[j,k-2]=(Stopwatch.GetTimestamp()-start)*1000d/(Stopwatch.Frequency*reps);
                    }
                    double Median(int j){var row=new double[11];for(int i=0;i<11;i++)row[i]=times[j,i];Array.Sort(row);return row[5];}
                    Console.WriteLine($"Actor {id} n={n} workers={workers} CPU median {Median(0):F4} ms -> {Median(1):F4} ms");
                }
                return n*poses;
            }
            internal static void CompareRanges(){
                long count=0;int models=0;
                foreach(var path in Directory.GetFiles("Unity/Assets/StreamingAssets/Expansion","*.bytes")){
                    if(!int.TryParse(Path.GetFileNameWithoutExtension(path),out int id))continue;
                    count+=Check(id,models%3==0?1:models%3==1?2:4,false);models++;
                }
                foreach(int id in new[]{49,51,72,74})count+=Check(id,4,true);
                if(models!=94)throw new Exception("Missing expansion geometry");
                Console.WriteLine($"{models} meshes, {count} matching position and normal pairs");
            }
        }
    }
}
