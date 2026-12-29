using System;
using System.IO;
using UnityEngine;
namespace Gladiators {
    internal sealed partial class FighterView {
        byte[] weights,joints;
        readonly int meshWorkers=4;
        Vector3[] rest,normal,points,normals;
        Matrix4x4[] pose;
        bool sourcePose=true;
        Vector3[] dressed=>rest;
        static Vector3 PoseNormal(Vector3 v,Vector3 fallback) {
            if(v.sqrMagnitude>1e-10f)return v/Mathf.Sqrt(v.sqrMagnitude);
            return fallback.sqrMagnitude>1e-10f?fallback/Mathf.Sqrt(fallback.sqrMagnitude):Vector3.up;
        }
        static Vector3 Read(BinaryReader r)=>new Vector3(r.ReadSingle(),r.ReadSingle(),-r.ReadSingle());
        static void Main(){
            // Alternate jobs and worker counts so that a late signal cannot
            // run a stale range, lose a range or poison the next pose.
            using(var team=new MeshTeam()){
                var hits=new int[4];
                for(int k=0;k<4096;k++){
                    int count=1+k%4;
                    Array.Clear(hits,0,hits.Length);
                    team.For(count,i=>System.Threading.Interlocked.Increment(ref hits[i]));
                    for(int j=0;j<hits.Length;j++)
                        if(hits[j]!=(j<count?1:0))throw new Exception("Range claim failed");
                }
                bool failed=false;
                try{team.For(4,i=>{if(i==2)throw new InvalidDataException("worker");});}
                catch(InvalidOperationException e){failed=e.InnerException is InvalidDataException;}
                if(!failed)throw new Exception("Worker exception lost");
                team.For(4,i=>{});
            }
            Console.WriteLine("4096 pose partitions and worker recovery verified.");
            var v=new FighterView();
            long vertices=0,groups=0,checks=0;float worst=0;
            var rand=new System.Random(5211);
            for(int rig=0;rig<20;rig++){
                int n;
                using(var stream=new BinaryReader(File.OpenRead($"Unity/Assets/Resources/Models/{rig}.bytes"))){
                    if(stream.ReadUInt32()!=0x31574247)throw new InvalidDataException();
                    n=stream.ReadInt32();v.pose=new Matrix4x4[stream.ReadInt32()+4];stream.ReadInt32();
                    v.rest=new Vector3[n];v.normal=new Vector3[n];v.points=new Vector3[n];v.normals=new Vector3[n];
                    for(int j=0;j<n;j++)v.rest[j]=Read(stream);
                    for(int j=0;j<n;j++)v.normal[j]=Read(stream);
                    stream.BaseStream.Position+=n*8;
                    v.joints=stream.ReadBytes(n*4);v.weights=stream.ReadBytes(n*4);
                }
                v.GroupSkin();vertices+=n;groups+=v.groupStart.Length-1;
                for(int test=0;test<12;test++){
                    for(int k=0;k<v.pose.Length;k++){
                        var m=Matrix4x4.identity;
                        if(test!=0){
                            for(int j=0;j<12;j++)m[j%3,j/3]=(float)(rand.NextDouble()-.5)*.65f;
                            m.m00+=test%3==0?-1:1;m.m11+=.8f;m.m22+=1.2f;
                            if(test==2)m.m20=m.m21=m.m22=0;
                        }
                        v.pose[k]=m;
                    }
                    v.SolveMesh();
                    var positions=(Vector3[])v.points.Clone();var normals=(Vector3[])v.normals.Clone();
                    var active=new bool[v.groupStart.Length-1];
                    for(int g=0;g<active.Length;g++)active[g]=(g+test)%3==0;
                    Array.Clear(v.points,0,n);Array.Clear(v.normals,0,n);
                    v.SkinGroups(v.rest,active);
                    for(int g=0;g<active.Length;g++){
                        for(int k=v.groupStart[g];k<v.groupStart[g+1];k++){
                            int j=v.groupVertices[k];
                            var expected=active[g]?positions[j]:Vector3.zero;
                            var direction=active[g]?normals[j]:Vector3.zero;
                            if(!((expected-v.points[j]).magnitude<1e-6f && (direction-v.normals[j]).magnitude<1e-6f))
                                throw new InvalidDataException($"Masked skin regression {rig}/{g}/{j}");
                        }
                    }
                    v.SkinGroups(v.rest);
                    for(int j=0;j<n;j++){
                        float error=Math.Max((v.points[j]-positions[j]).magnitude,(v.normals[j]-normals[j]).magnitude);
                        if(!(error<1e-6f))throw new InvalidDataException($"Rig {rig}, vertex {j}, test {test}: {error}");
                        worst=Math.Max(worst,error);checks++;
                    }
                }
            }
            Console.WriteLine($"20 rigs, {vertices} source vertices, {groups} transforms, {checks} position/normal comparisons, maximum error {worst}.");
        }
    }
}
