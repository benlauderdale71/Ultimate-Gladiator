using UnityEngine;
namespace Gladiators {
    public sealed partial class BattleArena {
        Transform location,ring;
        Mesh vault;
        FilmLens lens;
        Material ground,panorama,stone,film;
        float elapsed,cutAt,cutTime,axisAngle,impactTime;
        int take,sequence,previousGrade;
        bool inFilm,previousArt,previousCapture;
        Vector3 aim;
        readonly int[] marks={Shader.PropertyToID("_Step0"),Shader.PropertyToID("_Step1"),Shader.PropertyToID("_Step2"),Shader.PropertyToID("_Step3")};

        void CreateSet(){
            var shader=Resources.Load<Shader>("FilmStage");
            location=Make("Location");
            ground=new Material(shader);ground.SetFloat("_Kind",1);
            stone=new Material(shader);stone.SetFloat("_Kind",2);
            panorama=new Material(shader);
            var floor=Primitive(PrimitiveType.Plane,location,ground,"Fighting surface");
            floor.localScale=new Vector3(2.6f,1,2.6f);
            floor.localPosition=Vector3.down*.012f;
            var horizon=Primitive(PrimitiveType.Sphere,location,panorama,"Panorama");
            horizon.localScale=Vector3.one*25;
            ring=new GameObject("Roman vaulted gallery").transform;
            ring.SetParent(location,false);
            using(var r=StudioArt.Read("Vault")){
                int count=r.ReadInt32(),indices=r.ReadInt32();
                var v=new Vector3[count];var uv=new Vector2[count];var colors=new Color[count];
                for(int i=0;i<count;i++){
                    v[i]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                    uv[i]=new Vector2(r.ReadSingle(),r.ReadSingle());
                    colors[i]=Color.white*(r.ReadSingle()<.5f?1:.13f);r.ReadSingle();
                }
                var tri=new int[indices];for(int i=0;i<indices;i++)tri[i]=r.ReadInt32();
                vault=new Mesh{name="Barrel vault",vertices=v,uv=uv,colors=colors,triangles=tri};
                vault.RecalculateNormals();
            }
            for(int i=0;i<20;i++){
                Quaternion q=Quaternion.AngleAxis(i*18,Vector3.up);
                var t=DesktopAssets.Part(ring,"Gallery "+i,vault,stone);
                t.localPosition=q*Vector3.forward*8.18f-Vector3.up*.03f;
                t.localRotation=q*Quaternion.Euler(0,180,0);
                t.localScale=Vector3.one*.52f;
            }
            film=new Material(Resources.Load<Shader>("FilmLens"));
            lens=eye.gameObject.AddComponent<FilmLens>();lens.grade=film;
        }
        void EnterFilm(){
            if(!inFilm){
                previousGrade=grade;previousArt=illustrated;previousCapture=capture;
                grade=3;ApplyQuality();illustrated=false;capture=true;
            }
            if(!location)CreateSet();
            inFilm=true;location.gameObject.SetActive(true);lens.enabled=true;
            stone.mainTexture=ground.mainTexture=panorama.mainTexture=photo;
            ring.gameObject.SetActive(arena==3||arena==4);
            plate.gameObject.SetActive(false);
            eye.orthographic=false;eye.nearClipPlane=.055f;eye.farClipPlane=36;
            elapsed=cutTime=axisAngle=0;impactTime=-10;take=0;cutAt=2.65f;sequence=0;
            aim=Vector3.up*1.1f;
            intro=178;
        }
        void ExitFilm(){
            if(!inFilm)return;
            inFilm=false;location.gameObject.SetActive(false);lens.enabled=false;
            eye.orthographic=true;eye.nearClipPlane=.3f;eye.farClipPlane=24;
            eye.transform.rotation=Quaternion.identity;plate.gameObject.SetActive(true);
            shadowL.gameObject.SetActive(true);shadowR.gameObject.SetActive(true);
            grade=previousGrade;illustrated=previousArt;capture=previousCapture;ApplyQuality();
            left.filmGuard=right.filmGuard=left.filmWear=right.filmWear=0;
        }
        void ReleaseCinema(){
            if(!location)return;
            Destroy(vault);Destroy(ground);Destroy(panorama);Destroy(stone);Destroy(film);
        }
        void StagePair(float dt){
            elapsed+=dt;
            axisAngle=Mathf.LerpAngle(axisAngle,duel.Axis,1-Mathf.Exp(-6*dt));
            var rotation=Quaternion.Euler(0,axisAngle,0);
            for(int i=0;i<2;i++){
                var t=i==0?left.root:right.root;
                t.localPosition=rotation*t.localPosition;
                t.localRotation=rotation*t.localRotation;
            }
            shadowL.gameObject.SetActive(false);shadowR.gameObject.SetActive(false);
            for(int i=0;i<4;i++){
                var f=(i<2?left:right).Sole(i%2);
                ground.SetVector(marks[i],new Vector4(f.x,f.z,1-Mathf.SmoothStep(0,1,Mathf.Max(0,f.y)/.32f),0));
            }
        }
        // Keep screen direction through the exchange. Cross to the reverse
        // shoulder only on recovery or as the fighters change initiative.
        void Direct(float dt){
            if(duel.finished&&take!=7){take=7;cutTime=elapsed;}
            bool swinging=duel.left.attack!=null||duel.right.attack!=null;
            if(!duel.finished&&elapsed>=cutAt&&(!swinging||elapsed>cutAt+.52f||elapsed-impactTime<.12f)){
                int focus=duel.LeftStruck?1:2;
                switch(sequence++%6){
                    case 0:take=3;break;
                    case 1:take=focus;break;
                    case 2:take=4;break;
                    case 3:take=5;break;
                    case 4:take=3-focus;break;
                    default:take=6;break;
                }
                cutTime=elapsed;cutAt=elapsed+(take==1||take==2?2.1f:3.25f);
            }
            Vector3 l=left.root.position,r=right.root.position;
            float gap=Vector3.Distance(l,r);
            Vector3 mid=(l+r)*.5f;
            float t=elapsed-cutTime;
            float slide=1-Mathf.Exp(-.65f*t);
            float yaw=-27+slide*33,high=1.65f-.78f*slide,dist=4.9f-slide*.83f,fov=35;
            Vector3 target=mid+Vector3.up*1.05f;
            bool shoulder=take==1||take==2;
            if(shoulder){
                bool nearLeft=take==1;
                var subject=nearLeft?right:left;
                Vector3 face=subject.root.TransformPoint(subject.FaceCenter);
                target=Vector3.Lerp(mid+Vector3.up*1.27f,face,.67f);
                yaw=(nearLeft?1:-1)*(54+slide*12);high=1.48f+slide*.18f;
                fov=29;dist=2.7f-.37f*slide+.2f*gap;
            }else if(take==3){yaw=34-21*slide;high=.48f+.25f*slide;dist=3.6f;fov=39;}
            else if(take==4){yaw=-42+24*slide;high=3.05f-.94f*slide;dist=3.58f;fov=36;}
            else if(take==5){yaw=12-36*slide;high=1.17f;dist=2.86f;fov=33;target.y=1.29f;}
            else if(take==6){yaw=-20+44*slide;high=.86f;dist=4.3f;fov=34;}
            else if(take==7){
                var winner=duel.winner>=0?l:r;
                target=Vector3.Lerp(mid,winner,.28f)+Vector3.up*.79f;
                yaw=20+slide*22;high=1.15f+slide*1.72f;dist=4+slide*.49f;fov=37;
            }
            float tan=Mathf.Tan(fov*Mathf.Deg2Rad*.5f);
            if(!shoulder)dist=Mathf.Max(dist,(gap*.5f+.72f)/Mathf.Max(.2f,tan*eye.aspect)+.28f);
            if(t<dt*1.1f||elapsed<.05f)aim=target;
            else aim=Vector3.Lerp(aim,target,1-Mathf.Exp(-dt*6));
            float since=elapsed-impactTime;
            float pulse=since<.32f?Mathf.Exp(-since*14)*Mathf.Sin(54*since):0;
            var offset=Quaternion.Euler(0,yaw+axisAngle,0)*Vector3.back*dist;
            Vector3 cam=aim+offset;cam.y=high+pulse*.019f;
            eye.fieldOfView=fov;
            eye.transform.SetPositionAndRotation(cam,Quaternion.LookRotation(aim-cam,Vector3.up));
            film.SetVector("_Lens",new Vector4((cam-aim).magnitude,shoulder?.49f:1.05f,shoulder?9:4,.053f));
            lamps[2].color=arena==3||arena==4?new Color(1,.85f,.63f):new Color(.65f,.79f,1);
        }
    }
    internal sealed partial class FighterView {
        internal float filmGuard,filmWear;
    }
}
