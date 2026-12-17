using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Gladiators
{
    internal static class DesktopAssets
    {
        public static string ModelName(int id) => (id==1?"samurai":id==3?"viking":id.ToString())+".glb";
        public static string ModelPath(int id)
        {
#if UNITY_EDITOR
            string src = Path.GetFullPath(Path.Combine(Application.dataPath,"../../work/heroes9",ModelName(id)));
            if (File.Exists(src)) return src;
#endif
            return Path.Combine(Application.streamingAssetsPath,"Fighters",ModelName(id));
        }

        [Serializable] class View {public int byteOffset=0, byteLength=0;}
        [Serializable] class Image {public int bufferView=0;}
        [Serializable] class Texture {public int source=0;}
        [Serializable] class Slot {public int index=0;}
        [Serializable] class Pbr {public Slot baseColorTexture=null, metallicRoughnessTexture=null;}
        [Serializable] class Surface {public Pbr pbrMetallicRoughness=null; public Slot normalTexture=null;}
        [Serializable] class Model {public Image[] images=null; public View[] bufferViews=null; public Texture[] textures=null; public Surface[] materials=null;}

        // Read original JPEG and PNG payloads directly. No WebP decompressor or glTF runtime.
        public static byte[][] Maps(string path)
        {
            using(var r=new BinaryReader(File.OpenRead(path))){
                if(r.ReadUInt32()!=0x46546c67 || r.ReadUInt32()!=2 || r.ReadUInt32()!=r.BaseStream.Length)
                    throw new InvalidDataException("Invalid GLB "+path);
                int n=r.ReadInt32();
                if(r.ReadUInt32()!=0x4e4f534a || n<1 || n>16000000)throw new InvalidDataException("GLB header");
                var m=JsonUtility.FromJson<Model>(System.Text.Encoding.UTF8.GetString(r.ReadBytes(n)));
                var surface=m.materials[0]; var p=surface.pbrMetallicRoughness;
                var slots=new[]{p.baseColorTexture,surface.normalTexture,p.metallicRoughnessTexture};
                var result=new byte[3][];
                r.ReadInt32();
                if(r.ReadUInt32()!=0x004e4942)throw new InvalidDataException("Missing BIN");
                long start=r.BaseStream.Position;
                for(int i=0;i<3;i++){
                    var v=m.bufferViews[m.images[m.textures[slots[i].index].source].bufferView];
                    if(v.byteOffset<0||v.byteLength<=0||start+v.byteOffset+v.byteLength>r.BaseStream.Length)throw new InvalidDataException("Texture bounds");
                    r.BaseStream.Position=start+v.byteOffset;
                    result[i]=r.ReadBytes(v.byteLength);
                }
                return result;
            }
        }
        public static byte[] Bytes(string name)
        {
            var data=Resources.Load<TextAsset>("Desktop/"+name);
            if(!data)throw new InvalidDataException("Missing Desktop/"+name);
            return data.bytes;
        }
        public static BinaryReader Reader(string name,bool zip=false)
        {
            Stream s=new MemoryStream(Bytes(name),false);
            if(zip){
                var decoded=new MemoryStream();
                using(var g=new GZipStream(s,CompressionMode.Decompress))g.CopyTo(decoded);
                decoded.Position=0;s=decoded;
            }
            return new BinaryReader(s);
        }
        public static Texture2D ImageMap(byte[] bytes,bool linear=false)
        {
            var tex=new Texture2D(2,2,TextureFormat.RGBA32,true,linear);
            if(!tex.LoadImage(bytes,true)){Object.Destroy(tex);throw new InvalidDataException("Texture decode");}
            tex.filterMode=FilterMode.Trilinear;
            tex.anisoLevel=4;
            tex.wrapMode=TextureWrapMode.Clamp;
            return tex;
        }
        public static Mesh Geometry(BinaryReader r,bool stage)
        {
            int count=r.ReadInt32(),n=r.ReadInt32();
            if(count<=0||count>1500000||n<=0||n>9000000||n%3!=0)throw new InvalidDataException("Mesh bounds");
            var p=new Vector3[count];var v=new Vector3[count];var c=new Color32[count];var uv=new Vector3[count];
            float unit=1f/(stage?4096:12000);
            for(int i=0;i<count;i++){
                p[i]=new Vector3(r.ReadInt16(),r.ReadInt16(),-r.ReadInt16())*unit;
                v[i]=new Vector3(r.ReadByte()-127.5f,r.ReadByte()-127.5f,127.5f-r.ReadByte()).normalized;
                c[i]=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),r.ReadByte());
                uv[i]=new Vector3(r.ReadByte()/255f,r.ReadByte(),r.ReadByte()/255f);
            }
            int[] index=new int[n];
            for(int i=0;i<n;i+=3)for(int j=0;j<3;j++)index[i+(j==0?0:3-j)]=count>65535?r.ReadInt32():r.ReadUInt16();
            var mesh=new Mesh();
            if(count>65535)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.vertices=p;mesh.normals=v;mesh.colors32=c;mesh.SetUVs(0,uv);mesh.triangles=index;
            mesh.UploadMeshData(true);
            return mesh;
        }
        public static Transform Part(Transform parent,string name,Mesh mesh,Material mat)
        {
            var t=new GameObject(name).transform;t.SetParent(parent,false);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=mat;
            return t;
        }
    }

    // Rigid sections come from the Windows procedural rig, including authored
    // cloth and hair geometry. Hands and weapons stay bound to the shared sockets.
    internal sealed class ClassicView : IDisposable
    {
        public readonly Transform root;
        readonly Transform[] pieces;
        readonly Mesh[] meshes;
        readonly Material mat;
        struct Frame { public Vector3 p,s; public Quaternion q; }
        readonly Frame[] frames;
        public ClassicView(Transform parent,int id){
            root=new GameObject("Classic").transform;root.SetParent(parent,false);
            mat=new Material(Resources.Load<Shader>("Pigment"));
            using(var r=DesktopAssets.Reader("Classic"+id,true)){
                int n=r.ReadInt32();
                pieces=new Transform[n];meshes=new Mesh[n];
                for(int i=0;i<n;i++)pieces[i]=DesktopAssets.Part(root,"Section "+i,meshes[i]=DesktopAssets.Geometry(r,false),mat);
                frames=new Frame[2*10*20*n];
                for(int i=0;i<frames.Length;i++){
                    frames[i].p=new Vector3(r.ReadSingle(),r.ReadSingle(),-r.ReadSingle());
                    frames[i].q=new Quaternion(-r.ReadSingle(),-r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                    frames[i].s=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                }
            }
        }
        public void Pose(int clip,float phase,bool capture,float stain,float effort){
            float f=Mathf.Clamp01(phase)*19;int k=Mathf.Min((int)f,18);
            int n=pieces.Length,first=(((capture?0:10)+clip)*20+k)*n;
            for(int i=0;i<n;i++){
                Frame a=frames[first+i],b=frames[first+i+n];var part=pieces[i];
                part.SetLocalPositionAndRotation(Vector3.Lerp(a.p,b.p,f-k),Quaternion.Slerp(a.q,b.q,f-k));
                part.localScale=Vector3.Lerp(a.s,b.s,f-k);
            }
            mat.SetFloat("_Blood",stain);mat.SetFloat("_Effort",effort);
        }
        public void Dispose(){foreach(var m in meshes)Object.Destroy(m); Object.Destroy(mat);Object.Destroy(root.gameObject);}
    }

    internal sealed class IllustratedView : IDisposable
    {
        readonly Texture2D[] images;
        readonly Vector2[] offset,size;
        readonly Transform plate;
        readonly Material mat;
        public IllustratedView(Transform root,int id){
            mat=new Material(Resources.Load<Shader>("ArenaPlate")){renderQueue=2970};
            mat.SetFloat("_Sprite",1);
            plate=GameObject.CreatePrimitive(PrimitiveType.Quad).transform;
            Object.Destroy(plate.GetComponent<Collider>());
            plate.SetParent(root,false);plate.GetComponent<Renderer>().sharedMaterial=mat;
            using(var r=DesktopAssets.Reader("Cels"+id)){
                int n=r.ReadInt32();images=new Texture2D[n];offset=new Vector2[n];size=new Vector2[n];
                for(int i=0;i<n;i++){
                    offset[i]=new Vector2(.5f-r.ReadSingle(),.5f-r.ReadSingle());
                    size[i]=new Vector2(r.ReadSingle(),r.ReadSingle());
                    images[i]=DesktopAssets.ImageMap(r.ReadBytes(r.ReadInt32()));
                }
            }
        }
        public void Pose(int i,float flash){
            plate.gameObject.SetActive(true);mat.mainTexture=images[i];
            mat.SetColor("_Tint",Color.white*(1+flash*.4f));
            var s=size[i];plate.localScale=new Vector3(s.x,s.y,1);
            plate.localPosition=new Vector3(s.x*offset[i].x,s.y*offset[i].y,-.09f);
        }
        public void Hide()=>plate.gameObject.SetActive(false);
        public void Dispose(){foreach(var t in images)Object.Destroy(t);Object.Destroy(mat);Object.Destroy(plate.gameObject);}
    }
}
