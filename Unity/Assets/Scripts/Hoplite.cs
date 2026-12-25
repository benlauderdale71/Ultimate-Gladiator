using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace Gladiators {
    internal sealed partial class FighterView {
        // Share the immutable scan, forgings and textures in mirror matches.
        // Expression and inertia belong to the instance, including in replays.
        sealed class PortraitAssets {
            public readonly Mesh[] surfaces=new Mesh[5]; // face, eyes, helmet, beard and crest
            public readonly Texture2D albedo,relief;
            public static readonly string[] labels={"Facial scan","Corneas","Corinthian helmet","Beard and brows","Crest"};
            public PortraitAssets(){
                using(var reader=DesktopAssets.Reader("Hoplite")){
                    if(reader.ReadUInt32()!=0x31504F48)throw new System.IO.InvalidDataException("Hoplite heroHead");
                    for(int layer=0;layer<surfaces.Length;layer++){
                        int count=reader.ReadInt32(),length=reader.ReadInt32();
                        var v=new Vector3[count];var uv=new Vector2[count];var color=new Color32[count];
                        int[] triangles=new int[length];
                        for(int i=0;i<count;i++){
                            v[i]=RegaliaFit.HopliteVertex(layer,Point(reader));
                            uv[i]=new Vector2(reader.ReadSingle(),reader.ReadSingle());
                            color[i]=new Color32(reader.ReadByte(),reader.ReadByte(),reader.ReadByte(),reader.ReadByte());
                        }
                        for(int i=0;i<length;i+=3){
                            triangles[i]=reader.ReadInt32();triangles[i+2]=reader.ReadInt32();triangles[i+1]=reader.ReadInt32();
                        }
                        var m=new Mesh{name=labels[layer],indexFormat=count>65535?IndexFormat.UInt32:IndexFormat.UInt16};
                        m.vertices=v;m.uv=uv;m.colors32=color;m.triangles=triangles;
                        m.RecalculateNormals();m.RecalculateTangents();
                        m.bounds=new Bounds(Vector3.zero,Vector3.one*.77f);
                        m.UploadMeshData(true);
                        surfaces[layer]=m;
                    }
                    albedo=DesktopAssets.ImageMap(reader.ReadBytes(reader.ReadInt32()));
                    relief=DesktopAssets.ImageMap(reader.ReadBytes(reader.ReadInt32()),true);
                }
            }
            public void Release(){
                foreach(var m in surfaces)Object.Destroy(m);
                Object.Destroy(albedo);Object.Destroy(relief);
            }
        }
        static PortraitAssets portraitData;
        static int activePortraits;
        Transform heroHead;
        Material[] portraitMats;
        Vector3 lastTemple,templeSpeed,crestDrag,crestSpeed;
        bool crestReady;
        bool HeroOn=>heroHead&&!gearHidden&&!classic&&!illustrated&&ShowCuffs;
        void BuildPortrait(){
            if(portraitData==null||!portraitData.albedo)portraitData=new PortraitAssets();
            activePortraits++;
            heroHead=new GameObject("Spartan head and helmet").transform;
            heroHead.SetParent(root,false);
            heroHead.localScale=Vector3.one*1.082f;
            portraitMats=new Material[5];
            var shader=Resources.Load<Shader>("Hoplite");
            for(int i=0;i<5;i++){
                var mat=portraitMats[i]=new Material(shader);
                mat.SetFloat("_Layer",i);
                mat.SetTexture("_Diffuse",portraitData.albedo);
                mat.SetTexture("_Detail",portraitData.relief);
                mat.SetTexture("_Chasing",DetailRoll());
                DesktopAssets.Part(heroHead,PortraitAssets.labels[i],portraitData.surfaces[i],mat);
            }
        }
        void PosePortrait(){
            var basis=pose[headIndex];
            if(dynamicPose)basis=skull*basis;
            var q=Quaternion.LookRotation(basis.MultiplyVector(Vector3.forward),basis.MultiplyVector(Vector3.up));
            // Keep the chin tucked over the near shoulder, with the eyes
            // looking down the line of the spear under the brow.
            q*=Quaternion.Euler(-4.65f-.63f*Mathf.Sin(1.71f*time)-1.9f*effort,0,0);
            var temple=FaceCenter+q*new Vector3(0,-.018f,.095f);
            heroHead.SetLocalPositionAndRotation(temple,q);
            float dt=skinDelta;
            if(!crestReady||dt>.1f||Vector3.Distance(lastTemple,temple)>.18f){
                crestReady=true;templeSpeed=crestSpeed=crestDrag=Vector3.zero;
            }else if(dt>0){
                Vector3 speed=(temple-lastTemple)/dt;
                var impulse=Quaternion.Inverse(q)*Vector3.ClampMagnitude(speed-templeSpeed,3.2f);
                crestSpeed-=impulse*.38f;templeSpeed=speed;
                int steps=Mathf.CeilToInt(dt*120);float h=dt/steps;
                for(int i=0;i<steps;i++){
                    var gust=new Vector3(Mathf.Sin(time*5)*.55f,0,1.1f*velocity+.7f*flow);
                    crestSpeed=(crestSpeed+h*(gust-crestDrag*148))*Mathf.Exp(-h*10.1f);
                    crestDrag=Vector3.ClampMagnitude(crestDrag+h*crestSpeed,.044f);
                }
            }
            lastTemple=temple;
            for(int i=0;i<5;i++){
                var m=portraitMats[i];
                m.SetVector("_Sway",new Vector4(crestDrag.x,crestDrag.y,crestDrag.z,time));
                m.SetVector("_Expression",new Vector4(eyelids,gaze.x,gaze.y,Mathf.Clamp01(effort+.4f*skinFlash)));
                m.SetVector("_Weather",new Vector4(blood,integrity,Mathf.Clamp01(skinFlash*.18f),time));
            }
        }
        internal bool ShowPortrait => HeroOn;
        internal Vector3 PortraitCenter => root.TransformPoint(heroHead.localPosition+
            heroHead.localRotation*new Vector3(0,-.012f,-.079f));
        bool PortraitReady(){
            if(!HeroOn||!heroHead.gameObject.activeInHierarchy||heroHead.childCount!=5||
                !portraitMats[0].shader.isSupported||heroHead.localPosition.sqrMagnitude>=10)return false;
            foreach(var part in new[]{sandals[0],sandals[1],mantleYoke}){
                if(part==null||!part.surface||part.position.Length!=part.surface.vertexCount)return false;
                foreach(var v in part.position)if(!(v.sqrMagnitude<10))return false;
            }
            return true;
        }
        void ReleasePortrait(){
            if(!heroHead)return;
            foreach(var mat in portraitMats)Object.Destroy(mat);
            if(--activePortraits==0){portraitData.Release();portraitData=null;}
        }
    }
}
