using System;
using System.IO;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Gladiators
{
    // The v10 rig stores affine skin matrices in model space. Preserve the small
    // non-uniform limb stretches instead of decomposing them into bone rotations.
    internal sealed partial class FighterView : IDisposable
    {
        public readonly Transform root;
        public readonly Fighter fighter;
        readonly Mesh mesh;
        readonly Material skin;
        readonly Texture2D[] maps = new Texture2D[3];
        readonly Transform[] sockets = new Transform[4];
        readonly Matrix4x4[][] clips = new Matrix4x4[10][];
        readonly Matrix4x4[] pose, start;
        readonly Vector3[] rest, normal, points, normals;
        readonly Vector4[] tangent, tangents;
        readonly byte[] joints, weights;
        readonly int bones;
        readonly Equipment gear;
        int clip = -1;
        float progress;

        static BinaryReader Read(string key)
        {
            var bytes = Resources.Load<TextAsset>(key);
            if (bytes == null) throw new InvalidDataException("Missing resource " + key);
            return new BinaryReader(new MemoryStream(bytes.bytes, false));
        }

        static Vector3 Point(BinaryReader r)
        {
            return new Vector3(r.ReadSingle(), r.ReadSingle(), -r.ReadSingle());
        }

        static Matrix4x4 TransformFrame(BinaryReader r)
        {
            // Three and Unity are both column-major. Reflect both sides of the
            // matrix to keep world-space Z and local handedness consistent.
            Matrix4x4 a = new Matrix4x4();
            for (int i=0; i<16; ++i) {
                float v = r.ReadSingle();
                a[i] = ((i%4==2) != (i/4==2)) ? -v : v;
            }
            return a;
        }

        public FighterView(Fighter data, Transform parent)
        {
            fighter = data;
            root = new GameObject(data.title).transform;
            root.SetParent(parent, false);
            mesh = new Mesh { name=data.title };
            mesh.MarkDynamic();
            using (var r = Read("Models/" + data.id)) {
                if (r.ReadUInt32()!=0x31574247) throw new InvalidDataException("Mesh format");
                int count = r.ReadInt32();
                bones = r.ReadInt32();
                int indexCount = (r.ReadInt32()-count*40)/2;
                rest = new Vector3[count]; normal = new Vector3[count];
                points = new Vector3[count]; normals = new Vector3[count];
                tangents = new Vector4[count];
                var uv = new Vector2[count];
                for (int i=0; i<count; ++i) rest[i]=Point(r);
                for (int i=0; i<count; ++i) normal[i]=Point(r);
                for (int i=0; i<count; ++i) uv[i]=new Vector2(r.ReadSingle(),1-r.ReadSingle());
                joints = r.ReadBytes(4*count);
                weights = r.ReadBytes(4*count);
                var triangles = new int[indexCount];
                for (int i=0; i<indexCount; i+=3) {
                    triangles[i]=r.ReadUInt16();
                    triangles[i+2]=r.ReadUInt16();
                    triangles[i+1]=r.ReadUInt16();
                }
                PrepareSurface(triangles);
                mesh.vertices=rest;
                mesh.normals=normal;
                mesh.uv=uv;
                mesh.SetUVs(1,rest);
                mesh.triangles=triangles;
                mesh.RecalculateTangents();
                tangent=mesh.tangents;
                for (int i=0; i<3; ++i) {
                    var tex=maps[i]=new Texture2D(2,2,TextureFormat.RGB24,true,i!=0);
                    if (!tex.LoadImage(r.ReadBytes(r.ReadInt32()),true)) throw new InvalidDataException(data.title);
                    tex.anisoLevel=4;
                    tex.filterMode=FilterMode.Trilinear;
                    tex.wrapMode=TextureWrapMode.Clamp;
                }
            }
            root.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            skin=new Material(Resources.Load<Shader>("Forge"));
            skin.mainTexture=maps[0]; skin.SetTexture("_Detail",maps[1]); skin.SetTexture("_Metal",maps[2]);
            visual=root.gameObject.AddComponent<MeshRenderer>();
            visual.sharedMaterial=skin;
            skin.SetVector("_Eyes",eyes);
            skin.SetFloat("_OtherEye",otherEye);
            skin.SetFloat("_Fighter",data.id);
            int width=bones+4;
            using (var r=Read("Motion/"+data.id)) {
                if (r.ReadInt32()!=bones) throw new InvalidDataException("Wrong motion set for "+data.title);
                for(int k=0;k<clips.Length;++k) {
                    int frames=r.ReadInt32();
                    if(frames<2 || frames>1000)throw new InvalidDataException("Motion frame count");
                    clips[k]=new Matrix4x4[frames*width];
                    for(int m=0;m<clips[k].Length;++m) clips[k][m]=TransformFrame(r);
                }
            }
            pose=new Matrix4x4[width];
            start=new Matrix4x4[width];
            string[] names={"Left hand","Right hand","Weapon","Shield"};
            for(int k=0;k<4;++k) {
                sockets[k]=new GameObject(names[k]).transform;
                sockets[k].SetParent(root,false);
            }
            gear=new Equipment(data.id,sockets[0],sockets[1]);
            gear.Bind(clips[0][bones+2].GetColumn(3).y>.01f?sockets[2]:null,
                      clips[0][bones+3].GetColumn(3).y>.01f?sockets[3]:null);
            Animate(0,0,1,0);
        }

        static Matrix4x4 Blend(Matrix4x4 a, Matrix4x4 b, float t)
        {
            for(int i=0;i<16;++i) a[i]+=(b[i]-a[i])*t;
            return a;
        }
        public void Animate(int next, float phase, float dt, int flash)
        {
            if(next!=clip) {
                progress=clip<0?1:0;
                Array.Copy(pose,start,pose.Length);
                clip=next;
            }
            progress=Mathf.Min(1,progress+dt*(next>=4?21:12));
            float mix=Mathf.SmoothStep(0,1,progress);
            if(!capture && authored==null)ReadAuthored();
            Matrix4x4[] track=(capture?clips:authored)[clip];
            int width=pose.Length, last=track.Length/width-1;
            float cursor=Mathf.Clamp01(phase)*last;
            int f=Mathf.Min(last-1,(int)cursor);
            for(int k=0;k<width;++k) {
                var frame=Blend(track[f*width+k],track[(f+1)*width+k],cursor-f);
                pose[k]=progress<1?Blend(start[k],frame,mix):frame;
            }
            for(int k=0;k<4;++k) {
                var m=pose[bones+k];
                sockets[k].localPosition=m.GetColumn(3);
                Vector3 forward=m.GetColumn(2), up=m.GetColumn(1);
                if(forward.sqrMagnitude>.0001f && Vector3.Cross(up,forward).sqrMagnitude>.0001f)
                    sockets[k].localRotation=Quaternion.LookRotation(forward,up);
            }
            gear.Pose(clip,phase);
            if(!BeginPose(phase,dt,flash))return;
            for (int i=0;i<rest.Length;++i) {
                Vector3 v=Vector3.zero,n=Vector3.zero,t=Vector3.zero;
                for(int j=i*4;j<i*4+4;++j) {
                    if(weights[j]==0) continue;
                    var m=pose[joints[j]];
                    float w=weights[j]*(1f/255f);
                    v+=m.MultiplyPoint3x4(rest[i])*w;
                    n+=m.MultiplyVector(normal[i])*w;
                    t+=m.MultiplyVector(tangent[i])*w;
                }
                points[i]=v; normals[i]=n.normalized;
                t.Normalize(); tangents[i]=new Vector4(t.x,t.y,t.z,tangent[i].w);
            }
            Deform(dt,flash);
            mesh.SetVertices(points); mesh.SetNormals(normals); mesh.SetTangents(tangents);
            mesh.bounds=new Bounds(Vector3.up,new Vector3(5,4,4));
            skin.SetFloat("_Impact",Mathf.Clamp01(flash*.22f));
        }
        public void Dispose()
        {
            ReleaseViews();
            gear.Dispose();
            Object.Destroy(root.gameObject);
            Object.Destroy(skin);
            Object.Destroy(mesh);
            foreach(var tex in maps) Object.Destroy(tex);
        }
    }
}
