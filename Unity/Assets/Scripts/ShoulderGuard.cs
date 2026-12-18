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
                sign=side;red=view.fighter.id==18;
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
                        if(verts.Count==0)throw new System.IO.InvalidDataException("Missing armor anchor "+view.fighter.id);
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
            internal void Fit(Vector3[] p){
                for(int k=0;k<3;k++){
                    var front=Center(3*k,p);var back=Center(3*k+2,p);
                    tops[k]=Center(3*k+1,p);
                    across[k]=(back-front).normalized;
                }
                for(int k=0;k<3;k++){
                    var along=tops[Mathf.Min(2,k+1)]-tops[Mathf.Max(0,k-1)];
                    axes[k]=Vector3.ProjectOnPlane(along,across[k]).normalized;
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
                        var z=Vector3.Lerp(across[a],across[a+1],t).normalized;
                        var x=Vector3.ProjectOnPlane(Vector3.Lerp(axes[a],axes[a+1],t),z).normalized;
                        var y=Vector3.Cross(z,x)*sign;
                        float width=(red?.116f:.132f)-.005f*r;
                        float height=(red?.063f:.065f)-.003f*r;
                        float lip=row==0||row==Rows?-.009f:row==1||row==Rows-1?.002f:0;
                        for(int col=0;col<=Width;col++,i++){
                            float u=2f*col/Width-1;
                            float edge=col==0||col==Width?-.008f:0;
                            float bow=.004f*(1-u*u);
                            float offset=.043f-.005f*k+lip+edge-height*u*u;
                            float frontBias=(red?.035f:.018f)*Mathf.Clamp01(1-r*.43f);
                            pos[i]=center+x*bow+y*offset+z*(width*u-frontBias);
                            norm[i]=(y+z*(2*height*u/width)+x*(row==0?-.7f:row==Rows?.7f:0)).normalized;
                        }
                    }
                }
                mesh.SetVertices(pos);mesh.SetNormals(norm);
            }
        }
        Lamellar[] plates;
        Material enamel;
        void BindPlates(){
            if(fighter.id!=1&&fighter.id!=18)return;
            enamel=new Material(Resources.Load<Shader>("Lamellar"));
            enamel.SetFloat("_Red",fighter.id==18?1:0);
            plates=new[]{new Lamellar(this,-1,enamel),new Lamellar(this,1,enamel)};
        }
    }
}
