using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gladiators {
    internal sealed partial class FighterView {
        // Identical joint/weight tuples share the same affine transform and
        // normal cofactor, even across UV islands. Group once after all bind
        // corrections. Keep stable vertex indices for seam and cloth solvers.
        int[] groupStart,groupVertices;
        void GroupSkin(){
            int n=rest.Length;
            var lookup=new Dictionary<ulong,int>(n);
            var keys=new int[n];var count=new int[n];
            for(int i=0;i<n;i++){
                int j=i*4;
                ulong key=0;
                for(int k=j;k<j+4;k++)
                    if(weights[k]!=0)key=(key<<16)|((ulong)joints[k]<<8)|weights[k];
                if(!lookup.TryGetValue(key,out var id)){id=lookup.Count;lookup.Add(key,id);}
                keys[i]=id;count[id]++;
            }
            groupStart=new int[lookup.Count+1];
            for(int j=0;j<lookup.Count;j++)groupStart[j+1]=groupStart[j]+count[j];
            groupVertices=new int[n];
            for(int i=n-1;i>=0;i--){
                int id=keys[i];
                groupVertices[groupStart[id]+(--count[id])]=i;
            }
        }
        // Reuse the same worker per lane. A phase owns disjoint vertex ranges
        // and always joins them before updating Unity objects on the main thread.
        sealed class MeshLane:IDisposable {
            readonly System.Threading.AutoResetEvent ready=new System.Threading.AutoResetEvent(false);
            readonly System.Threading.ManualResetEventSlim done=new System.Threading.ManualResetEventSlim(true,20);
            readonly System.Threading.Thread thread;
            Action<int> solve;
            Exception failure;
            readonly int index;
            public MeshLane(int index){
                this.index=index;
                thread=new System.Threading.Thread(Run){IsBackground=true,Name="Gladiators pose "+index};
                thread.Start();
            }
            void Run(){
                while(true){
                    ready.WaitOne();
                    var work=solve;
                    if(work==null)return;
                    try{work(index);}
                    catch(Exception ex){failure=ex;}
                    finally{solve=null;done.Set();}
                }
            }
            internal void Begin(Action<int> action){
                if(action==null)throw new ArgumentNullException(nameof(action));
                if(!done.IsSet)throw new InvalidOperationException("Overlapping vertex jobs");
                done.Reset();failure=null;solve=action;ready.Set();
            }
            internal Exception Wait(){done.Wait();return failure;}
            public void Dispose(){
                done.Wait();solve=null;ready.Set();thread.Join();
                ready.Dispose();done.Dispose();
            }
        }
        sealed class MeshTeam:IDisposable {
            readonly MeshLane[] lanes=new MeshLane[4];
            internal void For(int count,Action<int> job){
                if(count<=1){job(0);return;}
                int sent=0;
                Exception error=null;
                try{
                    for(int i=1;i<count;i++){
                        (lanes[i]??(lanes[i]=new MeshLane(i))).Begin(job);
                        sent=i;
                    }
                    job(0);
                }finally{
                    for(int i=1;i<=sent;i++){
                        var ex=lanes[i].Wait();if(error==null)error=ex;
                    }
                }
                if(error!=null)throw new InvalidOperationException("Could not solve pose range",error);
            }
            public void Dispose(){foreach(var lane in lanes)lane?.Dispose();}
        }
        readonly MeshTeam meshTeam=new MeshTeam();
        MeshLane poseLane;
        Vector3[] batchShape;
        System.Action<int> paletteTask;
        void SkinGroups(Vector3[] shape,bool[] active=null){
            int count=groupStart.Length-1;
            if(active!=null||shape.Length<16000||System.Environment.ProcessorCount<8){
                SkinGroupsRange(shape,active,0,count);
                return;
            }
            // Each vertex belongs to exactly one weight group. Use two
            // ranges per actor, keeping sparse boot-only passes serial.
            batchShape=shape;
            meshTeam.For(2,paletteTask??(paletteTask=SkinBatch));
        }
        void SkinBatch(int i){
            int count=groupStart.Length-1;
            SkinGroupsRange(batchShape,null,i*count/2,(i+1)*count/2);
        }
        void SkinGroupsRange(Vector3[] shape,bool[] active,int from,int to){
            for(int g=from;g<to;g++){
                if(active!=null&&!active[g])continue;
                int first=groupStart[g],end=groupStart[g+1],start=groupVertices[first]*4;
                Matrix4x4 m=default;
                bool rigid=false;
                for(int j=start;j<start+4;j++){
                    if(weights[j]==0)continue;
                    ref readonly var a=ref pose[joints[j]];
                    if(weights[j]==255){m=a;rigid=true;break;}
                    float w=weights[j]*(1f/255f);
                    m.m00+=a.m00*w;m.m01+=a.m01*w;m.m02+=a.m02*w;m.m03+=a.m03*w;
                    m.m10+=a.m10*w;m.m11+=a.m11*w;m.m12+=a.m12*w;m.m13+=a.m13*w;
                    m.m20+=a.m20*w;m.m21+=a.m21*w;m.m22+=a.m22*w;m.m23+=a.m23*w;
                }
                // Keep inverse-transpose lighting for nonuniform stretches,
                // and the previous fallback for nearly singular poses.
                float xx=m.m00,xy=m.m01,xz=m.m02;
                float yx=m.m10,yy=m.m11,yz=m.m12;
                float zx=m.m20,zy=m.m21,zz=m.m22;
                if(!rigid){
                    float ixx=m.m11*m.m22-m.m21*m.m12;
                    float iyx=m.m21*m.m02-m.m01*m.m22;
                    float izx=m.m01*m.m12-m.m11*m.m02;
                    float det=m.m00*ixx+m.m10*iyx+m.m20*izx;
                    if(Mathf.Abs(det)>=1e-6f){
                        float sign=det<0?-1f:1f;
                        xx=ixx*sign;yx=iyx*sign;zx=izx*sign;
                        xy=(m.m12*m.m20-m.m22*m.m10)*sign;
                        yy=(m.m22*m.m00-m.m02*m.m20)*sign;
                        zy=(m.m02*m.m10-m.m12*m.m00)*sign;
                        xz=(m.m10*m.m21-m.m20*m.m11)*sign;
                        yz=(m.m20*m.m01-m.m00*m.m21)*sign;
                        zz=(m.m00*m.m11-m.m10*m.m01)*sign;
                    }
                }
                for(int k=first;k<end;k++){
                    int i=groupVertices[k];
                    ref readonly var v=ref shape[i];
                    ref var p=ref points[i];
                    p.x=m.m00*v.x+m.m01*v.y+m.m02*v.z+m.m03;
                    p.y=m.m10*v.x+m.m11*v.y+m.m12*v.z+m.m13;
                    p.z=m.m20*v.x+m.m21*v.y+m.m22*v.z+m.m23;
                    ref readonly var n=ref normal[i];
                    float x=xx*n.x+xy*n.y+xz*n.z;
                    float y=yx*n.x+yy*n.y+yz*n.z;
                    float z=zx*n.x+zy*n.y+zz*n.z;
                    float len=x*x+y*y+z*z;
                    if(len<=1e-10f)normals[i]=PoseNormal(Vector3.zero,n);
                    else{
                        float d=Mathf.Sqrt(len);
                        ref var dst=ref normals[i];dst.x=x/d;dst.y=y/d;dst.z=z/d;
                    }
                }
            }
        }
    }
}
