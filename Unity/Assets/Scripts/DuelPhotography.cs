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
        float impactWeight,actionTime,focusDistance,trackAngle,angularVelocity,dolly,dollyVelocity,coverage;
        Vector3 aimVelocity;
        int subjectSide,cutSeed;
        float lensYaw,lensYawRate,craneHeight,craneRate;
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
                if(take==7||since<(duel.FreeFloor?.42f:.19f))return;
                take=7;cutTime=elapsed;return;
            }
            // Keep the hips, supporting leg and landing in the same shot.
            // A face close-up during a grip obscures the counter and the fall.
            if(grasper!=null||duel.left.Down||duel.right.Down){
                if(take!=6){take=6;cutTime=elapsed;}
                cutAt=Mathf.Max(cutAt,elapsed+.38f);
                return;
            }
            if(LooseWeaponCue>0)return;
            // Read the approach, contact and recoil from the same side of the line.
            if(duel.FreeFloor&&(!release||since<.29f)){
                if(take==1||take==2||take==5||take==0){take=6;cutTime=elapsed;}
                cutAt=Mathf.Max(cutAt,elapsed+.30f);
                return;
            }
            if(elapsed<cutAt)return;
            if(!release&&since>.18f&&elapsed<cutAt+(sequence==0?.48f:1.02f))return;
            if(duel.FreeFloor&&since<.12f)return;
            bool close=gap<2.1f;
            int who=subjectSide==0?(cutSeed%2==0?1:-1):subjectSide;
            int shoulder=who>0?2:1;
            int pick;
            if(sequence==0)pick=legStrike||!close?3:1;
            else if(gap>2.71f)pick=take==4?6:4;
            else if(take==1||take==2||take==5)pick=legStrike?3:(sequence%2==0?4:6);
            else if(legStrike&&since<.24f)pick=3;
            else if(close&&since<.82f&&(parry||impactWeight>.55f||sequence%3==1))pick=shoulder;
            else if(close&&sequence%4==1&&since<.34f)pick=5;
            else if(close)pick=sequence%2==1?3:6;
            else pick=4;
            if(pick==take)pick=take==6?3:6;
            take=pick;cutTime=elapsed;sequence++;
            cutAt=elapsed+(take<=2?1.68f:take==5?2.12f:3.42f)+.14f*((cutSeed+sequence*7)%5);
        }
        void Direct(float dt){
            Vector3 l=left.root.position,r=right.root.position,mid=(l+r)*.5f;
            float gap=Vector3.Distance(l,r);
            if(!steadyView)NextAngle(gap);
            float t=elapsed-cutTime;
            float slide=1-Mathf.Exp(-.73f*t);
            float height=Mathf.Max(left.fighter.stature,right.fighter.stature);
            float yaw=-61+slide*27,high=2.18f-1.12f*slide,dist=5.32f-slide*1.02f,fov=34;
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
                yaw=(nearLeft?1:-1)*(55+slide*10-wide*7);
                high=1.52f+slide*.18f;
                fov=30+wide*6;dist=2.48f-.22f*slide+.34f*gap;
            }else if(take==3){
                yaw=47-19*slide;high=.63f+.29f*slide;dist=3.96f;fov=37;
            }else if(take==4){
                yaw=-54+20*slide;high=3.96f-1.51f*slide;dist=3.78f;fov=36;
            }else if(take==5){
                yaw=13-26*slide;high=1.28f;dist=3.32f;fov=31;
                target.y=height*1.28f;
            }else if(take==6){
                // A shallow three-quarter view separates shield, fist and target.
                float guard=left.CarriesShield||right.CarriesShield?1:0;
                // Open the sight line as the two bodies overlap. Approach
                // side-on without changing sides or cutting on contact.
                // Begin the correction before bodies enter striking distance.
                float crowded=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.78f,2.78f,gap));
                yaw=-21-8*slide+guard*8;high=1.35f+.21f*slide+guard*.31f;
                yaw=Mathf.Lerp(yaw,-3,crowded);
                high+=.21f*crowded;
                dist=4.42f-.28f*slide+.18f*crowded;fov=35;
            }else if(take==7){
                var winner=duel.winner>0?l:duel.winner<0?r:mid;
                target=Vector3.Lerp(mid,winner,.28f)+Vector3.up*.81f;
                yaw=18+slide*26;high=1.09f+slide*2.13f;dist=4.25f+slide*.61f;fov=37;
            }
            // Open the line of sight continuously as the fighters step into
            // clinch range. Retain the side of the established camera.
            if(take!=7&&take!=6){
                float close=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.78f,2.62f,gap));
                // At contact a steep angle projects the point across the
                // defender. Preserve the camera side while showing the gap.
                float turn=Mathf.Clamp(yaw,-3f,3f);
                yaw=Mathf.Lerp(yaw,turn,close);
                high=Mathf.Lerp(high,1.61f+(left.CarriesShield||right.CarriesShield?.27f:0),close);
                target=Vector3.Lerp(target,mid+Vector3.up*1.17f,close);
                dist=Mathf.Lerp(dist,Mathf.Max(dist,4.23f),close);
                fov=Mathf.Lerp(fov,36f,close);
            }
            // Keep the defender's face and the striking hand readable
            // through the approach. Ease a mixed weapon/unarmed exchange
            // higher before the blade reaches an open palm.
            if(take!=7&&left.fighter.unarmed!=right.fighter.unarmed){
                float danger=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.4f,2.52f,gap));
                high+=.33f*danger;
                dist+=.17f*danger;
                float offsetAngle=left.fighter.unarmed?-23f:23f;
                yaw=Mathf.Lerp(yaw,offsetAngle,danger);
            }
            // A steep angle can put a raised shield directly over the
            // other fighter's head. Reduce the angle before committing to
            // the shot, and ease out as the two silhouettes separate.
            if(!steadyView&&take!=7&&(left.CarriesShield||right.CarriesShield)){
                var headA=left.root.TransformPoint(left.FaceCenter);
                var headB=right.root.TransformPoint(right.FaceCenter);
                float projected=Mathf.Abs(Vector3.Dot(headB-headA,
                    Quaternion.Euler(0,axisAngle+yaw,0)*Vector3.right));
                float blocked=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.51f,1.09f,projected));
                yaw=Mathf.Lerp(yaw,Mathf.Clamp(yaw,-9,9),blocked);
                high=Mathf.Lerp(high,Mathf.Max(1.96f,high),blocked);
                target=Vector3.Lerp(target,mid+Vector3.up*1.19f,blocked*.66f);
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
            if(steadyView){
                shoulder=false;
                target=mid+Vector3.up*height;
                dist=Mathf.Clamp(4.5f+gap*.19f,4.5f,5.9f);high=1.44f;fov=34;yaw=0;
            }
            bool cut=t<dt*1.1f||elapsed<.05f;
            // Soften changes of direction, let the operator catch up to a turn,
            // and hold screen direction through a complete revolution.
            float line=duel.FreeFloor?axisAngle:(shoulder?.88f:.43f)*axisAngle+pairFacing*.33f;
            if(cut){
                aim=target;trackAngle=line;dolly=dist;
                aimVelocity=Vector3.zero;angularVelocity=dollyVelocity=0;
            }else if(dt>0){
                aim=Vector3.SmoothDamp(aim,target,ref aimVelocity,shoulder?.116f:.18f,6,dt);
                trackAngle=Mathf.SmoothDampAngle(trackAngle,line,ref angularVelocity,shoulder?.19f:.37f,96,dt);
                float margin=shoulder?9:18;
                trackAngle=line+Mathf.Clamp(Mathf.DeltaAngle(line,trackAngle),-margin,margin);
                dolly=Mathf.SmoothDamp(dolly,dist,ref dollyVelocity,.29f,4,dt);
            }
            // Dampen the orbit and crane as well as the focus target.
            // Previously a fast change in distance could turn the camera
            // across both bodies in one tick even though tracking was smooth.
            if(cut||steadyView){
                lensYaw=yaw;craneHeight=high;lensYawRate=craneRate=0;
            }else if(dt>0){
                float closing=Mathf.Abs(yaw)<Mathf.Abs(lensYaw)?.070f:.156f;
                lensYaw=Mathf.SmoothDampAngle(lensYaw,yaw,ref lensYawRate,closing,156,dt);
                craneHeight=Mathf.SmoothDamp(craneHeight,high,ref craneRate,.109f,3.3f,dt);
            }
            high=craneHeight;yaw=lensYaw;
            dist=Mathf.Max(dolly,dist-.21f);
            float since=elapsed-impactTime;
            float pulse=!steadyView&&since<.32f?Mathf.Exp(-since*14)*Mathf.Sin(54*since)*impactWeight:0;
            var offset=Quaternion.Euler(0,yaw+trackAngle,0)*Vector3.back*dist;
            Vector3 cam=aim+offset;cam.y=high+pulse*.008f;
            // Stay inside the dressed set even on a tall window.
            var flat=new Vector2(cam.x,cam.z);
            if(flat.magnitude>6.67f){
                var safe=flat.normalized*6.67f;
                cam.x=safe.x;cam.z=safe.y;
                fov=Mathf.Min(87,2*Mathf.Atan(tan*dist/Mathf.Max(1,(cam-aim).magnitude))*Mathf.Rad2Deg);
            }
            var orientation=Quaternion.LookRotation(aim-cam,Vector3.up);
            // A wide shot has to fit the nearer boot, not just the line between
            // the two roots. Leave space inside the letterbox. Hold the lens
            // through brief changes in stance, opening immediately if necessary.
            // An over-shoulder angle which has swung side-on to avoid
            // occlusion now shows both bodies. Reserve the same foot room.
            if(!shoulder||Mathf.Abs(yaw)<22){
                var view=Quaternion.Inverse(orientation);
                float fit=Mathf.Tan(.5f*Mathf.Deg2Rad*fov);
                // Retain room for the toes and the contact shadow beneath the
                // nearer heel. Sole() is a centre, not the projected toe.
                float previousFit=fit;
                void Include(Vector3 point,float padding){
                    var p=view*(point-cam);
                    float x=(Mathf.Abs(p.x)+padding)/(.91f*eye.aspect);
                    float depth=Mathf.Max(.7f,p.z);
                    float y=Mathf.Abs(p.y)+padding;
                    previousFit=Mathf.Max(previousFit,Mathf.Max(x,y/.86f)/depth);
                    float limit=p.y<0?.748f:.824f;
                    fit=Mathf.Max(fit,Mathf.Max(x,y/limit)/depth);
                }
                for(int i=0;i<2;i++){
                    var actor=i==0?left:right;
                    Include(actor.Sole(0),.043f);Include(actor.Sole(1),.043f);
                    Include(actor.root.TransformPoint(actor.FaceCenter),.215f);
                    if(duel.FreeFloor&&!actor.lostWeapon&&(i==0?duel.left:duel.right).attack!=null){
                        var tip=actor.Tip;
                        if((tip-actor.root.position).sqrMagnitude<12)Include(tip,.088f);
                    }
                }
                float required=Mathf.Min(87,2*Mathf.Atan(fit)*Mathf.Rad2Deg);
                coverage=cut?required:Mathf.Max(required,coverage-3.2f*dt);
                fov=coverage;
                if(timing)RecordFraming(cam,view,previousFit,Mathf.Tan(.5f*Mathf.Deg2Rad*fov),cut,dt);
            }
            eye.fieldOfView=fov;
            eye.transform.SetPositionAndRotation(cam,orientation);
            float focus=Vector3.Dot((shoulder?farEye:aim)-cam,eye.transform.forward);
            focusDistance=cut?focus:Mathf.Lerp(focusDistance,focus,1-Mathf.Exp(-dt*7.8f));
            film.SetVector("_Lens",new Vector4(focusDistance,shoulder?.44f:.94f,shoulder?13:7,.053f));
            film.SetVector("_Grade",new Vector4(Mathf.SmoothStep(0,1,elapsed/.55f),arena==1||arena==11?.96f:1,0,0));
        }
    }
}
