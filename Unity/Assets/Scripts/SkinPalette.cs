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
            readonly object gate=new object();
            readonly System.Threading.Thread thread;
            Action<int> solve;
            Exception failure;
            bool busy,stopping;
            readonly int index;
            public MeshLane(int index){
                this.index=index;
                thread=new System.Threading.Thread(Run){IsBackground=true,Name="Gladiators pose "+index};
                thread.Start();
            }
            void Run(){
                while(true){
                    lock(gate){
                        while(!stopping&&solve==null)System.Threading.Monitor.Wait(gate);
                        if(stopping)return;
                    }
                    Claim();
                }
            }
            // Either the worker or the caller owns a range. If another
            // thread was descheduled before starting, execute its untouched
            // range here instead of waiting for a Windows scheduling slice.
            internal void Claim(){
                Action<int> work;
                lock(gate){
                    work=solve;
                    if(work==null)return;
                    solve=null;
                }
                Exception error=null;
                try{work(index);}
                catch(Exception ex){error=ex;}
                finally{
                    lock(gate){
                        failure=error;busy=false;
                        System.Threading.Monitor.PulseAll(gate);
                    }
                }
            }
            internal void Begin(Action<int> action){
                if(action==null)throw new ArgumentNullException(nameof(action));
                lock(gate){
                    if(stopping)throw new ObjectDisposedException(nameof(MeshLane));
                    if(busy)throw new InvalidOperationException("Overlapping vertex jobs");
                    busy=true;solve=action;
                    System.Threading.Monitor.Pulse(gate);
                }
            }
            internal Exception Wait(){
                lock(gate){
                    while(busy)System.Threading.Monitor.Wait(gate);
                    return failure;
                }
            }
            public void Dispose(){
                lock(gate){
                    while(busy)System.Threading.Monitor.Wait(gate);
                    stopping=true;System.Threading.Monitor.PulseAll(gate);
                }
                thread.Join();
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
                    for(int i=sent;i>=1;i--)lanes[i].Claim();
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
        int nextGroup;
        void SkinGroups(Vector3[] shape,bool[] active=null){
            int count=groupStart.Length-1;
            if(active!=null||shape.Length<16000||System.Environment.ProcessorCount<8){
                SkinGroupsRange(shape,active,0,count);
                return;
            }
            // Rigid and multi-bone groups can differ by thousands of vertices.
            // Claim groups once. All writes finish before surface refinement.
            batchShape=shape;nextGroup=0;
            meshTeam.For(count>=1024?meshWorkers:2,paletteTask??(paletteTask=SkinBatch));
        }
        void SkinBatch(int i){
            int count=groupStart.Length-1;
            const int block=96;
            for(;;){
                int first=System.Threading.Interlocked.Add(ref nextGroup,block)-block;
                if(first>=count)return;
                SkinGroupsRange(batchShape,null,first,Math.Min(first+block,count));
            }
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
