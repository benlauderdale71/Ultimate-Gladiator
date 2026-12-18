using System.IO;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Gladiators
{
    internal sealed partial class FighterView
    {
        MeshRenderer hair;
        Mesh strands;
        Material strandMaterial;
        float[] anchors;
        Vector3[] locks,directions;

        // Each guide follows a barycentric point on the final deformed surface.
        void ReadFibres(BinaryReader r){
            anchors=Block(r,11);
            float[] tex=Block(r,10),attr=Block(r,15);
            if(anchors.Length==0)return;
            int n=anchors.Length/11;
            if(tex.Length!=10*n||attr.Length!=15*n)throw new InvalidDataException("Hair guides");
            locks=new Vector3[5*n];directions=new Vector3[5*n];
            var lookup=new Vector2[5*n];var arc=new Vector3[5*n];var indices=new int[9*n];
            int[] strip={0,1,2,1,3,2,2,3,4};
            for(int i=0;i<5*n;i++){
                lookup[i]=new Vector2(tex[2*i],1-tex[2*i+1]);
                arc[i]=new Vector3(attr[3*i],attr[3*i+1],attr[3*i+2]);
            }
            for(int i=0;i<indices.Length;i++)indices[i]=i/9*5+strip[i%9];
            strands=new Mesh{name="Groom"};
            strands.MarkDynamic();strands.vertices=locks;strands.uv=lookup;
            strands.SetUVs(1,arc);strands.triangles=indices;
            strands.bounds=new Bounds(Vector3.up,new Vector3(5,4,4));
            strandMaterial=new Material(Resources.Load<Shader>("Fibres"));
            var child=new GameObject("Hair and fur");
            child.transform.SetParent(root,false);
            child.AddComponent<MeshFilter>().sharedMesh=strands;
            hair=child.AddComponent<MeshRenderer>();hair.sharedMaterial=strandMaterial;
            hair.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        void Comb(int flash){
            if(!hair||!hair.enabled)return;
            strandMaterial.mainTexture=skin.mainTexture;
            var head=pose[headIndex];
            var side=head.MultiplyVector(Vector3.right);
            var down=head.MultiplyVector(new Vector3(0,-.94f,-.36f));
            float wind=.039f*Mathf.Sin(time*3.72f+fighter.id)+.42f*Mathf.Clamp01(flash*.15f);
            var p=anchors;
            for(int i=0,j=0;i<p.Length;i+=11,j+=5){
                int a=(int)p[i]/3,b=(int)p[i+1]/3,c=(int)p[i+2]/3;
                float s=p[i+3],t=p[i+4],h=p[i+5],len=p[i+6];
                float wave=Mathf.Sin(p[i+8]+time*2.88f),bend=p[i+7]+.055f*wave+wind;
                bool fur=p[i+10]>.5f;
                var pos=points[a]*s+points[b]*t+points[c]*h;
                var nn=normals[a]*s+normals[b]*t+normals[c]*h;
                var span=side*p[i+9];
                // A long lock trails the moving head more than a short tuft.
                bend-=flow*Mathf.Min(.36f,len*3.6f)*(fur?.38f:1);
                var mid=pos+len*(.52f*down+nn*(fur?.38f:.21f)+side*(.42f*bend+.04f*wave));
                locks[j]=pos-span-nn*.00041f;locks[j+1]=pos+span-nn*.00041f;
                locks[j+2]=mid-.5f*span;locks[j+3]=mid+.5f*span;
                locks[j+4]=pos+len*(down+nn*(fur?.32f:.16f)+side*bend);
                directions[j]=directions[j+1]=(mid-pos).normalized;
                directions[j+2]=directions[j+3]=(locks[j+4]-pos).normalized;
                directions[j+4]=(locks[j+4]-mid).normalized;
            }
            strands.SetVertices(locks);strands.SetUVs(2,directions);
        }
        void ReleaseFibres(){
            if(strands)Object.Destroy(strands);
            if(strandMaterial)Object.Destroy(strandMaterial);
        }
    }
}
