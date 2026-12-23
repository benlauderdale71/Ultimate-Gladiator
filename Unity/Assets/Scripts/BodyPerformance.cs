using System.IO;
using UnityEngine;

namespace Gladiators {
    internal sealed partial class FighterView {
        // One row per fighter and attack family. The capture displacements
        // are in the attack plane, relative to the rig's own strike path.
        const int BodyChannels=35;
        static short[] bodySamples,guardSamples,weaponSamples;
        internal float StudyMotion {get;private set;}
        float guardAge;
        static void BindBodyPerformance(){
            if(bodySamples!=null)return;
            using(var stream=Read("Desktop/BodyPerformance")){
                var data=new short[20*3*33*BodyChannels];
                if(stream.BaseStream.Length!=data.Length*2)throw new InvalidDataException("Body sample count");
                for(int i=0;i<data.Length;i++)data[i]=stream.ReadInt16();
                using(var auxiliary=Read("Desktop/GuardTakes")){
                    var rows=new short[20*33*BodyChannels];
                    if(auxiliary.BaseStream.Length!=rows.Length*2)throw new InvalidDataException("Guard sample count");
                    for(int i=0;i<rows.Length;i++)rows[i]=auxiliary.ReadInt16();
                    guardSamples=rows;
                }
                using(var studies=Read("Desktop/WeaponStudies")){
                    var rows=new short[20*33*BodyChannels];
                    if(studies.BaseStream.Length!=rows.Length*2)throw new InvalidDataException("Weapon sample count");
                    for(int i=0;i<rows.Length;i++)rows[i]=studies.ReadInt16();
                    weaponSamples=rows;
                }
                bodySamples=data;
            }
        }
        struct BodyTake {
            public Vector3 root,chest,gaze,weapon,guard,elbow,offElbow,front,rear,knee,backKnee;
            public float shoulder,hip;
            public void Blend(BodyTake other,float t){
                root+=(other.root-root)*t;chest+=(other.chest-chest)*t;gaze+=(other.gaze-gaze)*t;
                weapon+=(other.weapon-weapon)*t;guard+=(other.guard-guard)*t;
                elbow+=(other.elbow-elbow)*t;offElbow+=(other.offElbow-offElbow)*t;
                front+=(other.front-front)*t;rear+=(other.rear-rear)*t;
                knee+=(other.knee-knee)*t;backKnee+=(other.backKnee-backKnee)*t;
                shoulder+=(other.shoulder-shoulder)*t;hip+=(other.hip-hip)*t;
            }
        }
        BodyTake take;
        static BodyTake ReadTake(int track,float t,float gain,short[] source=null){
            var samples=source??bodySamples;
            float sample=Mathf.Clamp(t*16,0,32);
            int k=Mathf.Min(31,(int)sample);
            int b=(track*33+k)*BodyChannels;
            float u=sample-k;
            float Scalar(int j){
                int p=b+j;
                float y=samples[p],z=samples[p+BodyChannels];
                float a=k==0?y:samples[p-BodyChannels],d=k==31?z:samples[p+2*BodyChannels];
                return gain*.001f*(y+.5f*u*(z-a+u*(2*a-5*y+4*z-d+u*(3*(y-z)+d-a))));
            }
            Vector3 Part(int j,float scale,float limit){
                var p=new Vector3(Scalar(j),Scalar(j+1),Scalar(j+2))*scale;
                return p*(limit/Mathf.Sqrt(limit*limit+p.sqrMagnitude));
            }
            return new BodyTake{
                root=Part(0,.43f,.048f),chest=Part(3,.47f,.061f),gaze=Part(6,.6f,.024f),
                weapon=Part(9,.19f,.097f),elbow=Part(12,.51f,.108f),
                guard=Part(15,.28f,.116f),offElbow=Part(18,.48f,.096f),
                front=Part(21,.18f,.069f),knee=Part(24,.49f,.103f),
                rear=Part(27,.18f,.059f),backKnee=Part(30,.46f,.086f),
                shoulder=Mathf.Clamp(Scalar(33)*32,-14,14),hip=Mathf.Clamp(Scalar(34)*44,-9,9)
            };
        }
        void FollowBody(Combatant actor,float age,float dt){
            var action=actor.attack;
            if(dt<=0)return;
            var next=new BodyTake();
            bool film=filmOpponent!=null;
            // The cast recording bank is indexed by the published slot.
            // Field actors can have the same donor skeleton while carrying
            // entirely different movement. Keep raw rig previews supported.
            bool castTake=fighter.number>0 && fighter.id>=0 && fighter.id<114;
            if(film||(capture&&castTake&&(action!=null||actor.blocking)))BindCinemaTakes();
            TrackExchange(action,age);
            float gripWeight=0;
            // Blend one complete weight transfer into a raised guard. On
            // release, ease out from the current phase without reversing time.
            if(film&&action==null){
                CinemaDefense(ref next,actor,dt);
            }else if(capture&&actor.blocking&&action==null&&actor.stun<=0){
                float tempo=1.36f+.25f*rhythm[fighter.Rig].tempo;
                guardAge=Mathf.Min(2,guardAge+dt*tempo);
                float gain=.58f*Ramp(0,.35f,guardAge)*Ramp(2,1.51f,guardAge);
                next=castTake?ReadTake(fighter.id*4+3,guardAge,gain,cinemaSamples):
                    ReadTake(fighter.Rig,guardAge,gain,guardSamples);
                next.root*=.71f;next.shoulder*=.62f;next.hip*=.68f;
                // Preserve the existing weapon line and keep both soles grounded.
                next.weapon*=.51f;next.guard*=gear.HasShield?.73f:.52f;
                next.front=next.rear=Vector3.zero;
            }else guardAge=0;
            if((capture||film)&&action!=null){
                if(film){defenseMix=defenseTime=0;hadDefense=false;}
                for(int i=0;i<action.Count;i++){
                    float contact=action.Beat(i);
                    float before=i==0?0:(contact+action.Beat(i-1))*.5f;
                    float after=i+1==action.Count?action.total:(contact+action.Beat(i+1))*.5f;
                    if(age<before||age>after)continue;
                    int slot=action.key=='s'?1:action.key=='d'?2:0;
                    if(action.special!=null||action.finisher!=null){
                        int pose=action.special!=null?action.special.poses[i]:action.finisher.pose;
                        slot=pose==6||pose==10?2:film&&(pose==5||pose==9)?1:0;
                    }
                    bool primary=slot==2||action.ranged;
                    bool hasTake=!action.ranged&&!(slot==2&&(fighter.Rig==2||fighter.Rig==4||fighter.Rig==17));
                    float t=age<contact?Mathf.InverseLerp(before,contact,age):1+Mathf.InverseLerp(contact,after,age);
                    float weight=Ramp(0,.4f,t)*Ramp(2,1.6f,t)*(action.Chain>1?.86f:1);
                    // Return strokes reverse the sweep around the spine without
                    // flipping the support leg or swapping the gripping hand.
                    // Authored weight transfer replaces the reused upper body
                    // take. Preserve the calibrated step and support contacts.
                    next=Perform(primary?2:slot,action.ranged,t,weight);
                    // Keep the original actor's foot plant and calibrated
                    // contact, including throws with an authored aim.
                    if(!film&&hasTake){
                        var actorTake=ReadTake(3*fighter.Rig+slot,t,weight);
                        next.front=actorTake.front;next.rear=actorTake.rear;
                        if(fighter.Rig!=0){
                            next.elbow+=actorTake.elbow*.36f;
                            next.offElbow+=actorTake.offElbow*.32f;
                            next.knee+=actorTake.knee*.32f;next.backKnee+=actorTake.backKnee*.28f;
                            next.chest+=actorTake.chest*.24f;next.root+=actorTake.root*.21f;
                            next.shoulder+=actorTake.shoulder*.31f;
                            next.hip+=actorTake.hip*.28f;
                        }
                    }
                    if(fighter.Rig==0&&primary){
                        // Keep measured weight transfer under the authored spear
                        // and throwing motions. Only hip and supporting leg data
                        // enter this layer. No blending of the hand or arm arcs.
                        var feet=ReadTake(0,t,weight,weaponSamples);
                        var transfer=Vector3.ClampMagnitude(feet.root,.065f)*.22f;
                        next.root+=transfer;
                        next.hip+=.18f*feet.hip;
                        next.backKnee+=.24f*feet.backKnee;
                        StudyMotion+=transfer.magnitude;
                    }else if(primary&&(!action.ranged||action.key=='d')){
                        // Synchronize the generated weapon study to each hit.
                        // Retain calibrated wrist paths and actual foot plants.
                        var study=ReadTake(fighter.Rig,t,weight,weaponSamples);
                        float mix=action.ranged?.43f:.61f;
                        float load=Ramp(0,.67f,Mathf.Abs(t-1));
                        study.weapon=next.weapon;
                        study.guard=next.guard;
                        study.front=next.front;
                        study.rear=next.rear;
                        if(action.ranged){
                            study.elbow*=.20f;study.offElbow*=.20f;
                            study.shoulder*=.35f;study.hip*=.61f;
                        }
                        study.root*=.47f+.32f*load;
                        study.gaze*=.32f;
                        var prior=next;
                        next.Blend(study,mix);
                        StudyMotion+=(prior.root-next.root).magnitude+(prior.chest-next.chest).magnitude;
                    }
                    if(film&&!action.ranged)CinemaStrike(ref next,action,slot,t,weight);
                    if(!film&&castTake&&!action.ranged){
                        // Move into and out of a roster-specific performance.
                        // Preserve the old impact solution and avoid driving
                        // the grip or feet off their procedural constraints.
                        float open=Ramp(.15f,.49f,Mathf.Abs(t-1));
                        if(open>0){
                            var cast=ReadTake(fighter.id*4+slot,t,weight,cinemaSamples);
                            cast.front=next.front;cast.rear=next.rear;
                            cast.root*=.81f;cast.chest*=.74f;cast.gaze*=.61f;
                            cast.hip*=.61f;cast.shoulder*=.72f;
                            cast.weapon=Vector3.Lerp(next.weapon,cast.weapon,.48f);
                            cast.guard=Vector3.Lerp(next.guard,cast.guard,gear.HasShield?.48f:.76f);
                            next.Blend(cast,.84f*open);
                        }
                    }
                    if(slot==2&&((i+action.Chain-1)&1)!=0){
                        next.shoulder*=-1;next.hip*=-1;
                        next.chest.z*=-1;next.weapon.z*=-1;next.gaze.z*=-1;
                        next.elbow.z*=-1;next.offElbow.z*=-1;
                    }
                    Phrase(ref next,action,slot,i,t,weight);
                    IndividualStrike(ref next,action,slot,i,t,weight);
                    gripWeight=Ramp(.01f,.55f,Mathf.Abs(t-1));
                    break;
                }
            }
            if(action==null&&(film||capture))IndividualGuard(ref next,actor);
            FollowCapture(next,gripWeight,dt);
            take.Blend(next,1-Mathf.Exp(-dt*(action!=null?30:37)));
        }
        // Rotate the bend plane without altering the two segment lengths.
        // This preserves both ends of a grip or a planted leg.
        static Vector3 BendDirection(Vector3 pole,Vector3 axis,Vector3 offset){
            var q=Vector3.ProjectOnPlane(offset,axis);
            var lateral=q-pole*Vector3.Dot(q,pole);
            return (pole+Vector3.ClampMagnitude(lateral*5.2f,.45f)).normalized;
        }
    }
}
