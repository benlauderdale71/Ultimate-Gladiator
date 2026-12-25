using Math = System.Math;
using UnityEngine;
using System.Collections.Generic;
namespace Gladiators {
    internal sealed partial class FighterView {
        // Three overlapping lames follow the shoulder surface. Sample nearby
        // vertices on both sides of the cap, away from the torn outer edge.
        sealed class Lamellar {
            internal Mesh mesh;
            internal MeshRenderer renderer;
            internal Vector3[] pos,norm;
            internal int[][] pins=new int[9][];
            readonly Vector3[] axes=new Vector3[3],tops=new Vector3[3],across=new Vector3[3];
            readonly int sign;
            readonly bool red;
            readonly FighterView owner;
            readonly Spring[] hinge=new Spring[3];
            readonly Vector3[] previousAxis=new Vector3[3],suspended=new Vector3[3];
            bool live;
            const int Width=40, Rows=12;
            internal Lamellar(FighterView view,int side,Material mat){
                owner=view;
                sign=side;red=view.fighter.Rig==18;
                var go=new GameObject("Lacquered shoulder guard");
                go.transform.SetParent(view.root,false);
                mesh=new Mesh{name="Shoulder lames"};mesh.MarkDynamic();
                go.AddComponent<MeshFilter>().sharedMesh=mesh;
                renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterial=mat;
                var indices=new List<int>();
                var uv=new List<Vector2>();
                var band=new List<Vector2>();
                for(int k=0;k<3;k++){
                    float width=red?.060f:.068f;
                    for(int j=-1;j<=1;j++){
                        float x=(.163f+k*width)*side;
                        float y=(red?1.487f:1.447f)-.009f*k-j*j*.018f;
                        float z=(red?.048f:.027f)+j*.065f;
                        var goal=new Vector3(x,y,z);
                        var verts=new List<int>();
                        for(int i=0;i<view.rest.Length;i++)
                            if((view.rest[i]-goal).sqrMagnitude<.0025f)verts.Add(i);
                        verts.Sort((a,b)=>(view.rest[a]-goal).sqrMagnitude.CompareTo((view.rest[b]-goal).sqrMagnitude));
                        if(verts.Count==0)throw new System.IO.InvalidDataException("Missing armor anchor "+view.fighter.Rig);
                        pins[3*k+1+j]=verts.GetRange(0,Mathf.Min(10,verts.Count)).ToArray();
                    }
                    for(int row=0;row<=Rows;row++)for(int col=0;col<=Width;col++){
                        int a=uv.Count;
                        uv.Add(new Vector2((float)col/Width,(float)row/Rows));
                        band.Add(new Vector2(k,side));
                        if(row==Rows||col==Width)continue;
                        int b=a+1,c=a+Width+1,d=c+1;
                        if(side>0)indices.AddRange(new[]{a,b,c,c,b,d});
                        else indices.AddRange(new[]{a,c,b,b,c,d});
                    }
                }
                pos=new Vector3[uv.Count];norm=new Vector3[uv.Count];
                mesh.vertices=pos;mesh.SetUVs(0,uv);mesh.SetUVs(1,band);
                mesh.SetTriangles(indices,0,false);
                mesh.bounds=new Bounds(Vector3.up,new Vector3(4,4,4));
            }
            Vector3 Center(int slot,Vector3[] positions){
                var sum=Vector3.zero;
                foreach(int i in pins[slot])sum+=positions[i];
                return sum/pins[slot].Length;
            }
            float Clearance(Vector3[] p,int band,Vector3 up){
                float peak=0;
                for(int j=0;j<3;j++){
                    foreach(int i in pins[3*band+j]){
                        var d=p[i]-tops[band];
                        float depth=Vector3.Dot(d,across[band]);
                        float rise=Vector3.Dot(d,up)+3.6f*depth*depth;
                        peak=Mathf.Max(peak,rise);
                    }
                }
                return Mathf.Clamp(peak-(.024f-.005f*band),0,.016f);
            }
            readonly float[] lift=new float[3];
            internal void Reset(){
                live=false;
                System.Array.Clear(hinge,0,hinge.Length);
            }
            // Independent plate frames pivot at the upper lace. Acceleration
            // excites a short, damped return, with more play in the lower
            // suspension. Zero-time contact refits do not advance the hinge.
            void Suspend(int k,ref Vector3 x,Vector3 z,float spacing){
                float dt=owner.skinDelta;
                var raised=Vector3.Cross(z,x)*sign;
                if(!live||dt>.16f||Vector3.Dot(previousAxis[k],x)<.35f){
                    previousAxis[k]=x;hinge[k]=default;
                }else if(dt>.00001f){
                    float turn=Vector3.Dot(x-previousAxis[k],raised)/dt;
                    float slack=(1+k)*.0027f;
                    float target=Mathf.Clamp(-turn*slack,-.07f,.07f);
                    hinge[k].Step(target,33-k*4,16-k*2,dt);
                    previousAxis[k]=x;
                }
                var tilted=UnitOr(x+raised*Mathf.Clamp(hinge[k].value,-.082f,.082f),x,x);
                // Limit the gap between laces on a compressed shoulder.
                // Each sheet retains the same length and curved profile.
                var anchor=tops[k]+(tilted-x)*(.5f*spacing);
                if(k>0){
                    var d=anchor-suspended[k-1];
                    float span=Mathf.Clamp(d.magnitude,.76f*spacing,1.064f*spacing);
                    anchor=suspended[k-1]+UnitOr(d,x,x)*span;
                }
                suspended[k]=anchor;x=tilted;
            }
            // Preserve an orthonormal display frame even if captured anchor
            // distances briefly collapse or two adjacent plate axes cancel.
            static Vector3 UnitOr(Vector3 value,Vector3 prior,Vector3 fallback){
                if(value.sqrMagnitude>1e-8f)return value.normalized;
                return prior.sqrMagnitude>1e-8f?prior.normalized:fallback;
            }
            static Vector3 PlaneOr(Vector3 value,Vector3 prior,Vector3 normal){
                var projected=Vector3.ProjectOnPlane(value,normal);
                if(projected.sqrMagnitude>1e-8f)return projected.normalized;
                var previous=Vector3.ProjectOnPlane(prior,normal);
                var reference=Mathf.Abs(normal.x)<.8f?Vector3.right:Vector3.up;
                var fallback=Vector3.ProjectOnPlane(reference,normal).normalized;
                return UnitOr(previous,Vector3.zero,fallback);
            }
            internal void Fit(Vector3[] p){
                for(int k=0;k<3;k++){
                    var front=Center(3*k,p);var back=Center(3*k+2,p);
                    tops[k]=Center(3*k+1,p);
                    across[k]=UnitOr(back-front,across[k],Vector3.forward);
                }
                for(int k=0;k<3;k++){
                    var along=tops[Mathf.Min(2,k+1)]-tops[Mathf.Max(0,k-1)];
                    axes[k]=PlaneOr(along,axes[k],across[k]);
                    lift[k]=Clearance(p,k,Vector3.Cross(across[k],axes[k])*sign);
                }
                int i=0;
                for(int k=0;k<3;k++){
                    // Take one orthonormal frame across the whole sheet. The
                    // overlap changes at the laces instead of stretching steel.
                    int a=k==0?0:1,near=k;
                    float t=k==0?.08f:k==1?.046f:.92f;
                    var z=UnitOr(Vector3.Lerp(across[a],across[a+1],t),across[near],Vector3.forward);
                    var x=PlaneOr(Vector3.Lerp(axes[a],axes[a+1],t),axes[near],z);
                    float spacing=red?.060f:.068f;
                    Suspend(k,ref x,z,spacing);
                    var y=Vector3.Cross(z,x)*sign;
                    for(int row=0;row<=Rows;row++){
                        float v=(float)row/Rows;
                        float r=k+Mathf.Lerp(-.61f,.57f,v);
                        var center=suspended[k]+x*((r-k)*spacing);
                        float width=(red?.116f:.132f)-.005f*r;
                        float height=(red?.063f:.065f)-.003f*r;
                        float lip=row==0||row==Rows?-.009f:row==1||row==Rows-1?.002f:0;
                        for(int col=0;col<=Width;col++,i++){
                            float u=2f*col/Width-1;
                            float edge=col==0||col==Width?-.008f:0;
                            float bow=.004f*(1-u*u);
                            float offset=.043f-.005f*k+lip+edge-height*u*u;
                            offset+=lift[k];
                            float frontBias=(red?.035f:.018f)*Mathf.Clamp01(1-r*.43f);
                            pos[i]=center+x*bow+y*offset+z*(width*u-frontBias);
                            norm[i]=(y+z*(2*height*u/width)+x*(row==0?-.7f:row==Rows?.7f:0)).normalized;
                        }
                    }
                }
                live=true;
                mesh.SetVertices(pos);mesh.SetNormals(norm);
            }
        }
        // Sloping, laced shikoro plates. Bind the entire neck guard to
        // the helmet, independent of shoulder skinning and the jaw.
        Mesh shikoro;
        MeshRenderer neckGuard;
        readonly Vector3[] guardVertices=new Vector3[4*97*11];
        readonly Vector3[] guardNormals=new Vector3[4*97*11];
        Vector3[] restGuard,restAxes;
        readonly Spring[] neckLatch=new Spring[4];
        Vector3 priorGuard;
        void BindNeckGuard(){
            if(fighter.number==17)menpo=new Menpo(root);
            shikoro=new Mesh{name="Shikoro"};shikoro.MarkDynamic();
            var go=new GameObject("Kabuto neck guard");
            go.transform.SetParent(root,false);
            go.AddComponent<MeshFilter>().sharedMesh=shikoro;
            neckGuard=go.AddComponent<MeshRenderer>();neckGuard.sharedMaterial=enamel;
            var uv=new List<Vector2>();var bands=new List<Vector2>();var tris=new List<int>();
            restGuard=new Vector3[guardVertices.Length];restAxes=new Vector3[restGuard.Length];
            for(int k=0;k<4;k++)for(int row=0;row<=10;row++)for(int i=0;i<=96;i++){
                int a=uv.Count;
                float u=i/96f,v=row*.1f,t=(k+v*1.20f)*.25f;
                float angle=(u-.5f)*Mathf.Deg2Rad*(244-23*t);
                float x=Mathf.Sin(angle),z=Mathf.Cos(angle);
                float ridge=row==0||row==10?-.006f:row==9?.002f:0;
                float r=.115f+.063f*t-.004f*k+ridge+.008f*Ramp(.31f,.84f,t)*Ramp(.05f,.75f,z);
                restGuard[a]=new Vector3(x*r,1.605f-.169f*t+.009f*(1-z),z*(r+.009f+.022f*t)-.005f);
                restAxes[a]=new Vector3(x,.37f+(row==10?-.91f:0),z).normalized;
                uv.Add(new Vector2(u,v));bands.Add(new Vector2(k+4,0));
                if(row<10&&i<96)tris.AddRange(new[]{a,a+97,a+1,a+1,a+97,a+98});
            }
            // Derive each plate's surface directions from its actual curved
            // mesh instead of using a generic radial normal. Stay within the
            // plate, so the overlapping ribs retain their intended edge.
            for(int k=0;k<4;k++)for(int row=0;row<=10;row++)for(int col=0;col<=96;col++){
                int plate=k*97*11,index=plate+row*97+col;
                var across=restGuard[plate+row*97+Math.Min(96,col+1)]-restGuard[plate+row*97+Math.Max(0,col-1)];
                var down=restGuard[plate+Math.Min(10,row+1)*97+col]-restGuard[plate+Math.Max(0,row-1)*97+col];
                var n=Vector3.Cross(down,across);
                if(n.sqrMagnitude>1e-16f){
                    n/=Mathf.Sqrt(n.sqrMagnitude);
                    if(Vector3.Dot(n,restAxes[index])<0)n=-n;
                    if(n.sqrMagnitude>.5f)restAxes[index]=n;
                }
            }
            shikoro.vertices=restGuard;shikoro.SetUVs(0,uv);shikoro.SetUVs(1,bands);
            shikoro.SetTriangles(tris,0,false);shikoro.bounds=new Bounds(Vector3.up,new Vector3(5,4,5));
        }
        void FitNeckGuard(){
            var m=pose[headIndex];if(dynamicPose)m=skull*m;
            menpo?.Pose(m,eyePoint);
            var up=m.MultiplyVector(Vector3.up).normalized;
            var forward=m.MultiplyVector(Vector3.forward).normalized;
            float dt=skinDelta;
            bool teleport=priorGuard.sqrMagnitude<.5f||Vector3.Dot(priorGuard,up)<.4f||dt>.16f;
            float rate=teleport||dt<=.00001f?0:Vector3.Dot(up-priorGuard,forward)/dt;
            if(teleport||dt>0)priorGuard=up;
            const int sheet=97*11;
            for(int band=0;band<4;band++){
                float pitch=Vector3.Dot(forward,Vector3.up);
                float target=Mathf.Clamp(-pitch*3f+rate*.22f,-1.55f,1.55f)*band;
                if(teleport)neckLatch[band]=default;
                else if(dt>0)neckLatch[band].Step(target,34-4*band,16-2*band,dt);
                // Hinge at the rear lacing, leaving the top affixed.
                var pivot=new Vector3(0,1.605f-.04225f*band,.109f+.017f*band);
                var hinge=Quaternion.AngleAxis(neckLatch[band].value,Vector3.right);
                for(int i=band*sheet;i<(band+1)*sheet;i++){
                    guardVertices[i]=m.MultiplyPoint3x4(pivot+hinge*(restGuard[i]-pivot));
                    guardNormals[i]=m.MultiplyVector(hinge*restAxes[i]).normalized;
                }
            }
            shikoro.SetVertices(guardVertices);shikoro.SetNormals(guardNormals);
        }
        Lamellar[] plates;
        Material enamel;
        void BindPlates(){
            if(fighter.Rig!=1&&fighter.Rig!=18)return;
            enamel=new Material(Resources.Load<Shader>("Lamellar"));
            enamel.SetFloat("_Red",fighter.Rig==18?1:0);
            if(fighter.Rig==1)BindNeckGuard();
            plates=new[]{new Lamellar(this,-1,enamel),new Lamellar(this,1,enamel)};
        }
    }
}
