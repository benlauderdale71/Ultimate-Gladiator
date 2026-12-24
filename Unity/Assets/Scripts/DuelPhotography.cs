using UnityEngine;

namespace Gladiators {
    public sealed partial class BattleArena {
        // Surface is independent of the skyline. A new pair is needed only when
        // changing ground type. Keep sampler state and mip chains in the player.
        static readonly string[] materials={"forest_ground_04","grassy_cobblestone","snow_02","park_sand","stone_floor","weathered_planks"};
        static readonly int[] terrain={0,1,2,3,3,0,1,5,4,0,4,1,4,0,0,4,4,4};
        static readonly Vector4[] properties={
            new Vector4(2.18f,.11f,1.19f,1),new Vector4(2.84f,.94f,.78f,0),
            new Vector4(2.81f,.21f,.54f,.6f),new Vector4(3.66f,.03f,1.29f,.81f),
            new Vector4(3.18f,.27f,.92f,0),new Vector4(2.12f,.08f,1.21f,0)};
        Texture2D earth,relief;
        int groundType=-1;
        float impactWeight,actionTime,focusDistance;
        int subjectSide,cutSeed;
        bool parry,legStrike;
        static Texture2D SurfaceMap(string key,bool linear){
            var src=Resources.Load<TextAsset>("Stages/"+key);
            var tex=new Texture2D(2,2,TextureFormat.RGB24,true,linear){
                name=key,wrapMode=TextureWrapMode.Repeat,anisoLevel=12,filterMode=FilterMode.Trilinear
            };
            if(!tex.LoadImage(src.bytes,true))throw new System.IO.InvalidDataException(key);
            Resources.UnloadAsset(src);
            return tex;
        }
        void SetGround(){
            if(groundType==terrain[arena])return;
            Destroy(earth);Destroy(relief);
            groundType=terrain[arena];
            earth=SurfaceMap(materials[groundType],false);
            relief=SurfaceMap(materials[groundType]+"_n",true);
            ground.SetTexture("_Soil",earth);ground.SetTexture("_SoilNR",relief);
            ground.SetVector("_GroundProps",properties[groundType]);
        }
        void RegisterBeat(Duel.ContactReport hit){
            float force=hit.parried?.6f:hit.blocked?.22f:Mathf.Clamp01(.12f+hit.damage*.043f+(hit.finisher?.25f:0));
            if(elapsed-impactTime<.07f&&impactWeight>force)return;
            impactTime=elapsed;impactWeight=force;
            subjectSide=(hit.parried?hit.target:hit.source)==duel.left?1:-1;
            parry=hit.parried;legStrike=hit.zone=="LEGS";
            if(hit.finisher||hit.damage>=20||hit.parried&&hit.chain>1)actionTime=elapsed;
        }
        float BeatTempo(){
            // Briefly dwell on a significant contact, without hit-stop.
            float d=elapsed-actionTime;
            return d>.16f?1:Mathf.Lerp(.86f,1f,Mathf.SmoothStep(0,1,d/.16f));
        }
        // Cut on a specific change of initiative. Maintain the projected
        // left/right order. Keep wide coverage for ranged attacks and kicks.
        void NextAngle(float gap){
            float since=elapsed-impactTime;
            bool release=duel.left.attack==null&&duel.right.attack==null;
            if(duel.finished){
                if(take==7||since<.19f)return;
                take=7;cutTime=elapsed;return;
            }
            if(LooseWeaponCue>0)return;
            if(elapsed<cutAt)return;
            if(!release&&since>.18f&&elapsed<cutAt+.78f)return;
            bool close=gap<2.1f;
            int who=subjectSide==0?(cutSeed%2==0?1:-1):subjectSide;
            int shoulder=who>0?2:1;
            int pick;
            if(sequence==0)pick=cutSeed%2==0?3:6;
            else if(gap>2.71f)pick=take==4?6:4;
            else if(take==1||take==2||take==5)pick=legStrike?3:(sequence%2==0?4:6);
            else if(legStrike&&since<.24f)pick=3;
            else if(close&&since<.52f&&(parry||impactWeight>.55f))pick=shoulder;
            else if(close&&sequence%4==1&&since<.34f)pick=5;
            else if(close)pick=sequence%2==1?3:6;
            else pick=4;
            if(pick==take)pick=take==6?3:6;
            take=pick;cutTime=elapsed;sequence++;
            cutAt=elapsed+(take<=2?1.05f:take==5?1.18f:2.9f)+.14f*((cutSeed+sequence*7)%5);
        }
        void Direct(float dt){
            Vector3 l=left.root.position,r=right.root.position,mid=(l+r)*.5f;
            float gap=Vector3.Distance(l,r);
            NextAngle(gap);
            float t=elapsed-cutTime;
            float slide=1-Mathf.Exp(-.73f*t);
            float height=Mathf.Max(left.fighter.stature,right.fighter.stature);
            float yaw=-40+slide*33,high=2.48f-1.42f*slide,dist=5.72f-slide*1.14f,fov=34;
            Vector3 target=mid+Vector3.up*(height*1.02f);
            bool shoulder=take==1||take==2;
            Vector3 farEye=target;
            if(shoulder){
                bool nearLeft=take==1;
                var subject=nearLeft?right:left;
                farEye=subject.root.TransformPoint(subject.FaceCenter);
                // Use a longer lens for a clean read of the threatened face.
                float wide=Mathf.InverseLerp(1.64f,2.68f,gap);
                target=Vector3.Lerp(mid+Vector3.up*1.20f,farEye,.72f-wide*.32f);
                yaw=(nearLeft?1:-1)*(53+slide*10-wide*7);
                high=1.52f+slide*.18f;
                fov=27+wide*6;dist=2.49f-.23f*slide+.32f*gap;
            }else if(take==3){
                yaw=38-28*slide;high=.44f+.36f*slide;dist=3.96f;fov=39;
            }else if(take==4){
                yaw=-49+31*slide;high=4.35f-1.55f*slide;dist=3.56f;fov=36;
            }else if(take==5){
                yaw=15-38*slide;high=1.21f;dist=3.58f;fov=34;
                target.y=height*1.28f;
            }else if(take==6){
                yaw=-21+53*slide;high=.95f+.26f*slide;dist=4.54f;fov=34;
            }else if(take==7){
                var winner=duel.winner>0?l:duel.winner<0?r:mid;
                target=Vector3.Lerp(mid,winner,.28f)+Vector3.up*.81f;
                yaw=18+slide*26;high=1.09f+slide*2.13f;dist=4.25f+slide*.61f;fov=37;
            }
            float release=LooseWeaponCue;
            if(release>0){
                target=Vector3.Lerp(target,mid+Vector3.up*.92f,.86f*release);
                dist=Mathf.Lerp(dist,Mathf.Max(dist,4.14f),release);
                fov=Mathf.Lerp(fov,Mathf.Max(fov,38),release);
            }
            float tan=Mathf.Tan(fov*Mathf.Deg2Rad*.5f);
            if(!shoulder){
                dist=Mathf.Max(dist,(gap*.5f+.86f)/Mathf.Max(.2f,tan*eye.aspect)+.32f);
                if(take!=5&&take!=4)dist=Mathf.Max(dist,height*1.15f/tan+.34f*gap);
            }
            bool cut=t<dt*1.1f||elapsed<.05f;
            if(cut)aim=target;
            else aim=Vector3.Lerp(aim,target,1-Mathf.Exp(-dt*7));
            float since=elapsed-impactTime;
            float pulse=since<.32f?Mathf.Exp(-since*14)*Mathf.Sin(54*since)*impactWeight:0;
            var offset=Quaternion.Euler(0,yaw+(shoulder?.88f:.43f)*axisAngle+pairFacing*.33f,0)*Vector3.back*dist;
            Vector3 cam=aim+offset;cam.y=high+pulse*.023f;
            // Stay inside the dressed set even on a tall window.
            var flat=new Vector2(cam.x,cam.z);
            if(flat.magnitude>6.67f){
                var safe=flat.normalized*6.67f;
                cam.x=safe.x;cam.z=safe.y;
                fov=Mathf.Min(87,2*Mathf.Atan(tan*dist/Mathf.Max(1,(cam-aim).magnitude))*Mathf.Rad2Deg);
            }
            eye.fieldOfView=fov;
            eye.transform.SetPositionAndRotation(cam,Quaternion.LookRotation(aim-cam,Vector3.up));
            float focus=Vector3.Dot((shoulder?farEye:aim)-cam,eye.transform.forward);
            focusDistance=cut?focus:Mathf.Lerp(focusDistance,focus,1-Mathf.Exp(-dt*7.8f));
            film.SetVector("_Lens",new Vector4(focusDistance,shoulder?.44f:.94f,shoulder?13:7,.053f));
            film.SetVector("_Grade",new Vector4(Mathf.SmoothStep(0,1,elapsed/.55f),arena==1||arena==11?.96f:1,0,0));
        }
    }
}
