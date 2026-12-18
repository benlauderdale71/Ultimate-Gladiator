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

        // Baked short strands use the final triangles for skinning, including
        // jaw motion, with their dye sampled from the fighter's own UVs.
        void AddShortHair(ref float[] tex,ref float[] attr){
            using(var r=DesktopAssets.Reader("Groom")){
                if(r.ReadInt32()!=0x314d5247)throw new InvalidDataException("Groom signature");
                r.BaseStream.Position=4+fighter.id*4;
                int first=r.ReadInt32(),count=r.ReadInt32()-first,old=anchors.Length/11;
                if(count==0)return;
                if(count<0||old+count>30000)throw new InvalidDataException("Groom count");
                r.BaseStream.Position=88+12*first;
                var uv=mesh.uv;
                System.Array.Resize(ref anchors,11*(old+count));
                System.Array.Resize(ref tex,10*(old+count));
                System.Array.Resize(ref attr,15*(old+count));
                for(int k=old;k<old+count;k++){
                    int a=r.ReadUInt16(),b=r.ReadUInt16(),c=r.ReadUInt16(),j=11*k;
                    float s=r.ReadByte()/255f,t=r.ReadByte()/255f,h=1-s-t;
                    float length=r.ReadByte()*.0000625f,bend=(r.ReadByte()-128)/64f;
                    float pick=r.ReadByte()/255f;
                    int style=r.ReadByte();
                    if(style==2){
                        float level=rest[a].y*s+rest[b].y*t+rest[c].y*h;
                        float bridge=Ramp(.184f,.129f,eyePoint.y-level);
                        length=.022f+.045f*pick+bridge*(.033f+.022f*pick);
                    }
                    if(style==4)length=.006f+(fighter.id==13?.023f:.011f)*pick;
                    if(style==3)length=.005f+.006f*pick;
                    if(style==5)length=.0026f+.0042f*pick;
                    if(style==6)length=.007f+.016f*pick;
                    anchors[j]=3*a;anchors[j+1]=3*b;anchors[j+2]=3*c;
                    anchors[j+3]=s;anchors[j+4]=t;anchors[j+5]=h;
                    anchors[j+6]=length;anchors[j+7]=bend;anchors[j+8]=pick*6.28f;
                    anchors[j+9]=style==2?.00019f+.00034f*pick:.00019f+pick*.00019f;
                    anchors[j+10]=-1-style;
                    var dye=s*uv[a]+t*uv[b]+h*uv[c];
                    for(int v=0;v<5;v++){
                        int i=5*k+v;
                        tex[2*i]=dye.x;tex[2*i+1]=1-dye.y;
                        attr[3*i]=v==4?1:v>=2?.5f:0;
                        attr[3*i+1]=.83f+.38f*pick;
                        attr[3*i+2]=style>=5?4:style==2?3:style==4?1:2;
                    }
                }
            }
        }

        // Each guide follows a barycentric point on the final deformed surface.
        void ReadFibres(BinaryReader r){
            anchors=Block(r,11);
            float[] tex=Block(r,10),attr=Block(r,15);
            AddShortHair(ref tex,ref attr);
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
            if(locks.Length>65535)strands.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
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
            if(dynamicPose)head=skull*head;
            var side=head.MultiplyVector(Vector3.right);
            var vertical=head.MultiplyVector(Vector3.up);
            var down=head.MultiplyVector(new Vector3(0,-.94f,-.36f));
            float wind=.039f*Mathf.Sin(time*3.72f+fighter.id)+.42f*Mathf.Clamp01(flash*.15f);
            var p=anchors;
            var follicle=FullSurface?surfacePoints:points;
            var roots=FullSurface?surfaceNormals:normals;
            for(int i=0,j=0;i<p.Length;i+=11,j+=5){
                int a=(int)p[i]/3,b=(int)p[i+1]/3,c=(int)p[i+2]/3;
                float s=p[i+3],t=p[i+4],h=p[i+5],len=p[i+6];
                float wave=Mathf.Sin(p[i+8]+time*2.88f),bend=p[i+7]+.055f*wave+wind;
                bool fur=p[i+10]>.5f;
                var pos=follicle[a]*s+follicle[b]*t+follicle[c]*h;
                var nn=roots[a]*s+roots[b]*t+roots[c]*h;
                var span=side*p[i+9];
                // A long lock trails the moving head more than a short tuft.
                bend-=flow*Mathf.Min(.36f,len*3.6f)*(fur?.38f:1);
                var mid=pos+len*(.52f*down+nn*(fur?.38f:.21f)+side*(.42f*bend+.04f*wave));
                locks[j]=pos-span-nn*.00041f;locks[j+1]=pos+span-nn*.00041f;
                locks[j+2]=mid-.5f*span;locks[j+3]=mid+.5f*span;
                locks[j+4]=pos+len*(down+nn*(fur?.32f:.16f)+side*bend);
                if(p[i+10]<0){
                    bool brow=p[i+10]==-2;
                    bool longHair=p[i+10]==-3,curled=p[i+10]==-4;
                    bool cropped=p[i+10]==-6,swept=p[i+10]==-7;
                    float tilt=p[i+7];
                    if(longHair){
                        tilt=.55f*tilt+.029f*wave-.15f*flow+wind;
                        float group=131*rest[a].x+24*rest[a].y;
                        tilt+=.18f*Mathf.Sin(group)+.056f*Mathf.Sin(group*3.19f);
                        tilt+=.05f*Mathf.Cos(group*1.7f)*wave;
                        // Let the chin locks clear the crest of the braid.
                        nn=Vector3.LerpUnclamped(nn,head.MultiplyVector(Vector3.back),.71f).normalized;
                    }
                    Vector3 rootOffset=nn*.00034f;
                    Vector3 pointing=(side*tilt-vertical*(brow?.13f:1)).normalized;
                    span=(brow?vertical:side)*p[i+9];
                    var start=pos+rootOffset;
                    mid=start+len*(.48f*pointing+nn*(longHair?.59f:curled?.51f:.24f));
                    if(curled)mid+=side*(.0022f*Mathf.Cos(p[i+8]));
                    if(cropped||swept){
                        float rx=rest[a].x;
                        float part=fighter.id==18?.012f:0;
                        float outwards=Mathf.Clamp((rx-part)*62,-1,1);
                        var strand=side*(.63f*outwards+.12f*tilt)+vertical*(fighter.id==13?.8f:-.76f);
                        if(cropped)strand=side*Mathf.Sin(p[i+8])+vertical*Mathf.Cos(p[i+8]);
                        pointing=Vector3.ProjectOnPlane(strand,nn).normalized;
                        span=Vector3.Cross(pointing,nn).normalized*p[i+9]*(cropped?1.23f:.84f);
                        mid=start+len*(pointing*.53f+nn*(cropped?.51f:.16f))+span*(wave+flow*.42f);
                        locks[j]=start-span;locks[j+1]=start+span;
                        locks[j+2]=mid-.57f*span;locks[j+3]=mid+.57f*span;
                        locks[j+4]=start+len*(pointing+nn*(cropped?.26f:.052f));
                    }else{
                        locks[j]=start-span;locks[j+1]=start+span;
                        locks[j+2]=mid-.59f*span;locks[j+3]=mid+.59f*span;
                        locks[j+4]=start+len*(pointing+nn*(longHair?.72f:curled?.28f:.19f));
                    }
                }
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
