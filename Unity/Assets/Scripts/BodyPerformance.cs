using System.IO;
using UnityEngine;

namespace Gladiators {
    internal sealed partial class FighterView {
        // One row per fighter and attack family. The capture displacements
        // are in the attack plane, relative to the rig's own strike path.
        const int BodyChannels=35;
        static short[] bodySamples,guardSamples,weaponSamples,strikeSamples;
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
                using(var reader=Read("Desktop/StrikeStudies")){
                    var rows=new short[StudyCount*33*BodyChannels];
                    if(reader.BaseStream.Length!=rows.Length*2)throw new InvalidDataException("Strike samples");
                    for(int i=0;i<rows.Length;i++)rows[i]=reader.ReadInt16();
                    strikeSamples=rows;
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
        BodyTake take,carryRate;
        // Retain incoming velocity when a strike is checked or a counter
        // interrupts the recovery. Preserve the grip clock and contact keys.
        static void FollowPoint(ref Vector3 p,ref Vector3 speed,Vector3 target,float rate,float dt){
            if(dt<=0)return;
            var d=p-target;
            var b=speed+rate*d;
            float k=Mathf.Exp(-rate*dt);
            p=target+(d+b*dt)*k;
            speed=(speed-rate*dt*b)*k;
        }
        void TransferMass(BodyTake target,Attack a,float age,float dt){
            if(dt>.12f){take=target;carryRate=default;return;}
            float urgency=a==null?0:Ramp(5,0,Mathf.Abs(age-a.hit));
            float agility=Mathf.Clamp((fighter.stats.agility-61)*.02f,-.4f,.6f);
            // Allow the previous action to carry through the first six
            // ticks. Contact urgency still takes priority on quick counters.
            float rate=(a==null?32:30+13*Ramp(1,7,age))+5*agility+30*urgency;
            FollowPoint(ref take.root,ref carryRate.root,target.root,rate*1.13f,dt);
            FollowPoint(ref take.chest,ref carryRate.chest,target.chest,rate,dt);
            FollowPoint(ref take.gaze,ref carryRate.gaze,target.gaze,rate*.87f,dt);
            FollowPoint(ref take.elbow,ref carryRate.elbow,target.elbow,rate*1.14f,dt);
            FollowPoint(ref take.offElbow,ref carryRate.offElbow,target.offElbow,rate*1.08f,dt);
            FollowPoint(ref take.knee,ref carryRate.knee,target.knee,rate*1.22f,dt);
            FollowPoint(ref take.backKnee,ref carryRate.backKnee,target.backKnee,rate*1.22f,dt);
            Settle(ref take.hip,ref carryRate.hip,target.hip,rate*1.20f,dt);
            Settle(ref take.shoulder,ref carryRate.shoulder,target.shoulder,rate,dt);
            float grip=1-Mathf.Exp(-dt*(a==null?37:30));
            take.weapon=Vector3.LerpUnclamped(take.weapon,target.weapon,grip);
            take.guard=Vector3.LerpUnclamped(take.guard,target.guard,grip);
            take.front=Vector3.LerpUnclamped(take.front,target.front,grip);
            take.rear=Vector3.LerpUnclamped(take.rear,target.rear,grip);
        }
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
        // Unarmed secondary buttons include pulls, hooks, checks and shoves.
        // They are not the capture source for the command book's leg actions.
        // A value below zero is an authored low contact. These stay on the
        // ground and do not borrow the pelvic lift of a high kick.
        // Other values are saved fighter slots from CinemaTakes.csv with
        // measured F/G (foot) windows. The bake mirrors left into right.
        static int LegSource(CombatMove move){
            switch(move.legPath){
                case LegPath.Knee: return move.leg==1?6:38;
                case LegPath.ShinBlock: return 52;
                case LegPath.LowRound: return 103;
                case LegPath.FrontKick: return move.leg==1?0:1;
                case LegPath.HeelPush: return move.leg==1?82:106;
                case LegPath.Crescent: return 104;
                case LegPath.HighRound:return move.leg==1?75:45;
                case LegPath.FootCheck: case LegPath.Pivot:
                case LegPath.Reap: case LegPath.Sweep:
                case LegPath.Trip: case LegPath.Hook: return -1;
                default: throw new InvalidDataException("Unmapped lower action "+move.legPath);
            }
        }
        // Recorded windows follow technique and lead side. The rig still
        // controls the grip, ground anchors and exact impact pose.
        internal const int StudyCount=52;
        internal static int StrikeStudy(CombatMove m){
            if(m==null||m.ranged)return -1;
            int side=m.side<0?1:0;
            switch(m.stroke){
                case "jab":return 8+side;
                case "cross":return 10+side;
                case "body":return (m.pitch<-8?18:12)+side;
                case "check":return 16+side;
                case "palm":case "ram":return 6+side;
                case "hook":return 20+side;
                case "lift":return 22+side;
                case "elbow":case "beat":return 24+side;
                case "frame":case "pin":case "hold":return 26+side;
                case "grip":case "drag":case "neck":return 28+side;
                case "bind":case "strip":case "lever":return 30+side;
                case "point":case "stop":case "low":case "lunge":return 32+side;
                case "chop":case "pound":return 34+side;
                case "cut":case "rake":case "swing":case "lowbar":return 36+side;
                case "back":case "rise":case "carve":case "draw":return 38+side;
                case "haft":case "butt":case "tap":return 40+side;
                case "rim":case "board":return 42+side;
                case "turn":case "drop":return 50+side;
                default:return -1;
            }
        }
        static int LegStudy(CombatMove m){
            // Front and heel strikes use a fixed leg in the command book.
            // Select by the approach line. The baker mirrors the active leg.
            int side=m.side<0?1:0;
            switch(m.legPath){
                case LegPath.FrontKick:return side;
                case LegPath.HighRound:case LegPath.Crescent:return 2+side;
                case LegPath.HeelPush:return 4+side;
                case LegPath.LowRound:return 44+side;
                case LegPath.Knee:case LegPath.ShinBlock:return 46+side;
                case LegPath.Sweep:case LegPath.Pivot:case LegPath.FootCheck:return 48+side;
                case LegPath.Reap:case LegPath.Trip:case LegPath.Hook:return 50+side;
                default:return -1;
            }
        }
        // Warp the recorded preparation and release independently using
        // each fighter's choreography. Zero displacement and unit slope at
        // entry, contact and recovery keep all hit and plant clocks fixed.
        internal static float RecordedPhase(int id,float t){
            if(id<1||id>Repertoire.cast.Length||t<=0||t>=2)return t;
            ref readonly var score=ref Repertoire.cast[id-1];
            float u=t<1?t:t-1;
            float shift=t<1?.48f-score.gather:.48f-score.release;
            shift+=.23f*(t<1?score.main.x:score.free.x);
            float window=4*u*(1-u);
            return t+Mathf.Clamp(shift*.65f,-.115f,.115f)*window*window;
        }
        // Direct the centre of mass and counter-rotation from the
        // authored preparation/recovery, independent of the donor clip.
        // Preserve all contacts and both feet. Recovery starts after impact.
        internal static Vector3 LoadPath(int id,int slot,float t,out float yaw){
            yaw=0;
            if(id<1||id>Repertoire.cast.Length||t<=0||t>=2)return Vector3.zero;
            ref readonly var score=ref Repertoire.cast[id-1];
            var path=slot==0?score.opener:slot==1?score.secondary:score.finish;
            bool entry=t<1;
            var key=entry?path.entry:path.exit;
            float u=entry?t/.90f:(t-1.10f)/.90f;
            if(u<=0||u>=1)return Vector3.zero;
            float peak=Mathf.Clamp(entry?score.gather:score.release,.26f,.74f);
            float load=Ramp(0,peak,u)*Ramp(1,peak,u);
            float counter=Ramp(0,peak+.09f,u)*Ramp(1,peak+.09f,u);
            yaw=counter*Mathf.Clamp(.27f*key.yaw+.14f*score.angle,-4,4);
            var line=key.weight*.36f+(entry?score.main:score.free)*.14f;
            return Vector3.ClampMagnitude(line,.021f)*load;
        }
        // A hand check loads the near shoulder first. A cover turns the
        // opposite side forward. Use the fighter's own keyed elbow paths
        // and timing, returning to the recorded guard as the hold settles.
        internal static Vector3 CoverPath(int id,bool check,float t,out Vector3 free){
            free=Vector3.zero;
            if(id<1||id>Repertoire.cast.Length||t<=0||t>=2)return Vector3.zero;
            ref readonly var style=ref Repertoire.cast[id-1];
            var key=check?style.secondary.entry:style.opener.exit;
            float peak=Mathf.Clamp(check?style.gather:style.release,.26f,.74f);
            float brace=Ramp(0,peak,t)*Ramp(1.58f,peak,t);
            float settle=Ramp(peak,1.24f,t)*Ramp(2,1.24f,t);
            free=Vector3.ClampMagnitude(.54f*key.free+style.free*.35f,.032f)*brace
                 -Vector3.ClampMagnitude(style.main,.021f)*(.46f*settle);
            return Vector3.ClampMagnitude(.42f*key.hand+style.main*.52f,.029f)*brace+
                Vector3.ClampMagnitude(style.finish.exit.weight,.025f)*(.54f*settle);
        }
        void TransferStance(ref BodyTake pose,int slot,float t,float gain){
            var delta=LoadPath(fighter.number,slot,t,out float yaw);
            pose.root+=delta*gain;
            pose.chest+=new Vector3(-.35f*delta.x,.24f*delta.y,-.40f*delta.z)*gain;
            pose.hip+=yaw*gain;
            pose.shoulder-=.53f*yaw*gain;
        }
        static void RecordedLine(ref BodyTake pose,int track,float t,float gain){
            if(track<0)return;
            float influence=.70f*Ramp(.08f,.46f,Mathf.Abs(t-1));
            if(influence<=0)return;
            var sample=ReadTake(track,t,gain,strikeSamples);
            sample.front=pose.front;sample.rear=pose.rear;
            sample.root*=.72f;
            sample.knee*=.46f;sample.backKnee*=.46f;
            sample.elbow*=.65f;sample.offElbow*=.74f;
            sample.weapon=Vector3.Lerp(pose.weapon,sample.weapon,.61f);
            sample.guard=Vector3.Lerp(pose.guard,sample.guard,.62f);
            if(track>=26){
                // A lever or partner recording supplies torso turn, never a
                // replacement wrist trajectory for a blade or second hand.
                sample.weapon=pose.weapon;sample.guard=pose.guard;
                sample.elbow=Vector3.Lerp(pose.elbow,sample.elbow,.32f);
                sample.offElbow=Vector3.Lerp(pose.offElbow,sample.offElbow,.32f);
                influence*=.77f;
            }
            pose.Blend(sample,influence);
        }
        BodyTake LegTransfer(CombatMove move,float t,float gain){
            // Support foot in the actor's facing space. The stance knee
            // softens before lifting, with the ribs trailing the pelvis.
            float supportSide=move.leg==1?1:-1;
            float advance,level,turn,bank,catchTime;
            switch(move.legPath){
                // Forward, vertical and lateral movement in millimetres,
                // hip turn in degrees, and the end of the loaded phase.
                case LegPath.FootCheck:advance=8;level=-6;turn=2;bank=20;catchTime=1.39f;break;
                case LegPath.ShinBlock:advance=-14;level=-4;turn=4;bank=33;catchTime=1.51f;break;
                case LegPath.LowRound:advance=7;level=-9;turn=10;bank=28;catchTime=1.66f;break;
                case LegPath.Knee:advance=23;level=12;turn=4;bank=32;catchTime=1.62f;break;
                case LegPath.FrontKick:advance=-11;level=8;turn=2;bank=36;catchTime=1.59f;break;
                case LegPath.HeelPush:advance=-18;level=9;turn=6;bank=39;catchTime=1.69f;break;
                case LegPath.Crescent:advance=-15;level=12;turn=12;bank=41;catchTime=1.73f;break;
                case LegPath.HighRound:advance=-21;level=13;turn=15;bank=45;catchTime=1.78f;break;
                case LegPath.Sweep:advance=14;level=-26;turn=11;bank=31;catchTime=1.75f;break;
                case LegPath.Reap:advance=19;level=-20;turn=-9;bank=29;catchTime=1.71f;break;
                case LegPath.Trip:advance=22;level=-14;turn=5;bank=25;catchTime=1.67f;break;
                case LegPath.Hook:advance=11;level=-19;turn=-8;bank=22;catchTime=1.62f;break;
                case LegPath.Pivot:advance=-7;level=-10;turn=9;bank=25;catchTime=1.52f;break;
                default:throw new InvalidDataException("Missing leg transfer");
            }
            float tempo=Mathf.Clamp(balance.cadence-.98f,-.18f,.22f);
            float hold=Bell(t,0,.54f-tempo*.32f,1.09f,catchTime+.12f)*gain;
            float load=Bell(t,.01f,.37f,.42f,.91f)*gain;
            float reach=Bell(t,.26f,.94f,1.06f,catchTime)*gain;
            float land=Bell(t,1.20f,catchTime-.04f,catchTime,2)*gain;
            float bankMetres=.001f*bank*supportSide*Mathf.Clamp(balance.width*3.4f,.83f,1.23f);
            float swivel=supportSide*turn*(reach-.42f*load+.25f*land);
            BodyTake pose=default;
            int source=LegSource(move);
            if(source>=0&&cinemaSamples!=null){
                // Extract only the measured trunk and bend plane residual.
                // StrikeLeg and the floor own both ankles. A hand, hilt and
                // shield must never be dragged along a performer's foot arc.
                var leg=ReadTake(source*4+1,t,gain,cinemaSamples);
                // Paired films already have measured body and weapon timing.
                int track=filmOpponent==null?LegStudy(move):-1;
                if(track>=0)leg=ReadTake(track,RecordedPhase(fighter.number,t),gain,strikeSamples);
                // Retain a fighter's own foot window as a secondary timing
                // accent only where the original bank actually recorded feet.
                if(HasLegTake(fighter)){
                    var personal=ReadTake(fighter.id*4+1,t,gain,cinemaSamples);
                    leg.Blend(personal,.31f);
                }
                pose.chest=Vector3.Scale(leg.chest,new Vector3(.37f,.23f,.31f*supportSide));
                pose.gaze=Vector3.Scale(leg.gaze,new Vector3(.31f,.26f,.31f*supportSide));
                pose.hip=.31f*supportSide*leg.hip;
                pose.shoulder=.26f*supportSide*leg.shoulder;
                var brace=Vector3.Scale(leg.backKnee,new Vector3(.17f,0,.16f*supportSide));
                if(move.leg==1)pose.backKnee=brace;
                else pose.knee=brace;
            }
            if(source<0&&filmOpponent==null&&strikeSamples!=null){
                // Ground work takes the recorded torso only. Preserve the
                // two foot locks and fade out before the plant or impact.
                int track=LegStudy(move);
                if(track>=0){
                    float envelope=gain*Ramp(.10f,.54f,Mathf.Abs(t-1));
                    var loadTake=ReadTake(track,RecordedPhase(fighter.number,t),envelope,strikeSamples);
                    pose.chest=Vector3.Scale(loadTake.chest,new Vector3(.38f,.21f,.27f*supportSide));
                    pose.hip=.30f*supportSide*loadTake.hip;
                    pose.shoulder=.34f*supportSide*loadTake.shoulder;
                }
            }
            pose.root=new Vector3(.001f*advance*reach-.009f*load,
                .001f*level*reach-.013f*load-.012f*land,bankMetres*hold);
            pose.chest+=new Vector3(.00048f*advance*reach,0,-.38f*bankMetres*reach);
            pose.hip+=swivel;
            pose.shoulder-=swivel*.68f;
            pose.guard=new Vector3(-.016f*load,.017f*hold,-.0019f*swivel);
            pose.weapon=new Vector3(-.011f*reach,.009f*hold,.0014f*swivel);
            pose.elbow=new Vector3(-.018f*reach,.01f*hold,.0022f*swivel);
            pose.offElbow=new Vector3(.009f*load,.012f*hold,-.0023f*swivel);
            return pose;
        }
        static bool HasLegTake(Fighter actor){
            if(actor.number<1||(uint)actor.id>=114||actor.moves==null||actor.moves.Length<2)return false;
            string key=actor.moves[1];
            return key=="Kick"||key=="Knee"||key=="Boot";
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
                if(fighter.unarmed){
                    int track=(actor.LastDefense==GuardKind.Check||actor.guard<42?14:16)+(fighter.number&1);
                    next.Blend(ReadTake(track,guardAge,gain,strikeSamples),.58f);
                }
                next.root*=.71f;next.shoulder*=.62f;next.hip*=.68f;
                // Preserve the existing weapon line and keep both soles grounded.
                next.weapon*=.51f;next.guard*=gear.HasShield?.73f:.52f;
                if(!gear.RifleActive&&!sourcePose){
                    var brace=CoverPath(fighter.number,actor.LastDefense==GuardKind.Check,guardAge,out var protect);
                    next.weapon+=brace;next.elbow+=brace*.68f;
                    next.guard+=protect*(gear.HasShield?.48f:1f);next.offElbow+=protect*.59f;
                    next.gaze-=new Vector3(brace.x*.23f,Mathf.Abs(protect.y)*.39f,protect.z*.34f);
                }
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
                    if(action.technique?.lower==true){
                        next=LegTransfer(action.technique,t,weight);
                        // Film already has a paired root track. An extra weight
                        // shift during recovery can displace the following guard.
                        if(!film)TransferStance(ref next,1,t,weight*.68f);
                        IndividualStrike(ref next,action,1,i,t,weight);
                        FinishExchange(ref next,action,t,weight);
                        break;
                    }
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
                        // Carry the roster-specific performance across contact,
                        // keeping the original grip and foot constraints.
                        float open=Ramp(.15f,.49f,Mathf.Abs(t-1));
                        var cast=ReadTake(fighter.id*4+slot,t,weight,cinemaSamples);
                        cast.front=next.front;cast.rear=next.rear;
                        cast.root*=.81f;cast.chest*=.74f;cast.gaze*=.61f;
                        cast.hip*=.61f;cast.shoulder*=.72f;
                        cast.weapon=Vector3.Lerp(next.weapon,cast.weapon,.48f);
                        cast.guard=Vector3.Lerp(next.guard,cast.guard,gear.HasShield?.48f:.76f);
                        next.Blend(cast,.84f*open);
                        float carry=.31f*(1-open);
                        next.root=Vector3.LerpUnclamped(next.root,cast.root,carry);
                        next.chest=Vector3.LerpUnclamped(next.chest,cast.chest,carry);
                        next.hip=Mathf.LerpUnclamped(next.hip,cast.hip,carry);
                    }
                    if(!film&&!action.ranged&&action.special==null&&action.finisher==null)
                        RecordedLine(ref next,StrikeStudy(action.technique),RecordedPhase(fighter.number,t),weight);
                    if(slot==2&&((i+action.Chain-1)&1)!=0){
                        next.shoulder*=-1;next.hip*=-1;
                        next.chest.z*=-1;next.weapon.z*=-1;next.gaze.z*=-1;
                        next.elbow.z*=-1;next.offElbow.z*=-1;
                    }
                    if(!film&&!action.ranged&&action.special==null&&action.finisher==null)TransferStance(ref next,slot,t,weight);
                    Phrase(ref next,action,slot,i,t,weight);
                    IndividualStrike(ref next,action,slot,i,t,weight);
                    FinishExchange(ref next,action,t,weight);
                    gripWeight=Ramp(.01f,.55f,Mathf.Abs(t-1));
                    break;
                }
            }
            if(action==null&&(film||capture))IndividualGuard(ref next,actor);
            FollowCapture(next,gripWeight,dt);
            TransferMass(next,action,age,dt);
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
