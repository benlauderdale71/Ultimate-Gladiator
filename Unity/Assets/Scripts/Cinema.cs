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
            horizon.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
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
                t.localScale=Vector3.one*.528f;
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
            DressCinemaSet();SetGround();
            cutSeed=player*13+cpu*31+arena*7;subjectSide=0;actionTime=-10;parry=legStrike=false;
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
            DisposeCinemaSet();Destroy(earth);Destroy(relief);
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
    }
    internal sealed partial class FighterView {
        internal float filmGuard,filmWear,filmFeint,filmSlip,filmPivot;
    }
}
