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
            const int Width=40, Rows=12;
            internal Lamellar(FighterView view,int side,Material mat){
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
                    // Loft all three plates on one moving surface. Adjacent
                    // rims keep their overlap when the elbow rises or twists.
                    for(int row=0;row<=Rows;row++){
                        float v=(float)row/Rows;
                        float r=k+Mathf.Lerp(-.61f,.57f,v);
                        int a=r<1?0:1;
                        float t=r-a;
                        var center=Vector3.LerpUnclamped(tops[a],tops[a+1],t);
                        int near=t<.5f?a:a+1;
                        var z=UnitOr(Vector3.Lerp(across[a],across[a+1],t),across[near],Vector3.forward);
                        var x=PlaneOr(Vector3.Lerp(axes[a],axes[a+1],t),axes[near],z);
                        var y=Vector3.Cross(z,x)*sign;
                        float width=(red?.116f:.132f)-.005f*r;
                        float height=(red?.063f:.065f)-.003f*r;
                        float lip=row==0||row==Rows?-.009f:row==1||row==Rows-1?.002f:0;
                        for(int col=0;col<=Width;col++,i++){
                            float u=2f*col/Width-1;
                            float edge=col==0||col==Width?-.008f:0;
                            float bow=.004f*(1-u*u);
                            float offset=.043f-.005f*k+lip+edge-height*u*u;
                            offset+=Mathf.Lerp(lift[a],lift[a+1],t);
                            float frontBias=(red?.035f:.018f)*Mathf.Clamp01(1-r*.43f);
                            pos[i]=center+x*bow+y*offset+z*(width*u-frontBias);
                            norm[i]=(y+z*(2*height*u/width)+x*(row==0?-.7f:row==Rows?.7f:0)).normalized;
                        }
                    }
                }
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
        void BindNeckGuard(){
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
                var across=restGuard[plate+row*97+System.Math.Min(96,col+1)]-restGuard[plate+row*97+System.Math.Max(0,col-1)];
                var down=restGuard[plate+System.Math.Min(10,row+1)*97+col]-restGuard[plate+System.Math.Max(0,row-1)*97+col];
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
            for(int i=0;i<restGuard.Length;i++){
                guardVertices[i]=m.MultiplyPoint3x4(restGuard[i]);
                guardNormals[i]=m.MultiplyVector(restAxes[i]).normalized;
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
