using UnityEngine;
namespace Gladiators {
    internal sealed partial class FighterView {
        internal CombatMove currentMove;
        internal bool lostWeapon;
        float palmDistance;
        int palmPartner;
        int moveContactTick,moveRecoveryTicks;
        // One supporting ankle per lower move. Both mesh paths arrive here
        // after setting the stance width for this body. Store the active
        // anchor in the arena lane, not relative to the shifting pelvis.
        bool braceSet;
        Vector2 braceMark;
        void BraceFoot(ref Vector3 ankle,ref Vector3 hinge){
            // In cinema the independent step planner already binds the foot
            // to the moving arena frame. Never pin a jump to a stale anchor.
            if(filmOpponent!=null||steps.weight>0||Mathf.Abs(floorY)>.025f||moveLoad<.34f){
                braceSet=false;
                return;
            }
            Vector2 site=new Vector2(ankle.x+floorX,ankle.z);
            if(!braceSet){
                braceSet=true;
                braceMark=site;
            }
            var error=braceMark-site;
            // Release during re-chamber and ease off the anchor on a long
            // forced slide. Never make the supporting leg stretch to follow.
            float authority=Bell(moveTime,.18f,.5f,1.31f,1.75f)*
                Ramp(.155f,.091f,error.magnitude);
            var delta=new Vector3(error.x,0,error.y)*authority;
            ankle+=delta;
            hinge+=delta*.5f;
        }
        internal void SetPalmDistance(float distance,int rival){
            palmDistance=distance;
            palmPartner=rival;
        }
        internal void SetCommand(Combatant actor,float age){
            // Arcade supplies the rendered spacing after its screen projection.
            // In film the opposing surface is measured in world coordinates.
            if(filmOpponent!=null&&opponent!=null&&opponent.valid){
                var local=root.InverseTransformPoint(opponent.origin+opponentStep);
                SetPalmDistance(local.x,filmOpponent.fighter.number);
            }
            lostWeapon=actor!=null&&actor.disarmed;
            var a=actor!=null&&actor.hp>0?actor.attack:null;
            float priorTime=moveTime;
            var priorMove=currentMove;
            currentMove=a?.technique;
            if(currentMove!=null&&priorMove!=currentMove)PreparePhrasing(currentMove);
            previousStroke=a?.transfer;
            moveContactTick=currentMove==null?0:a.hit;
            moveRecoveryTicks=currentMove==null?0:a.total-a.hit;
            linkBeat=a?.linkBeat??0;
            enteredHold=a?.connected==true;
            moveTime=currentMove==null?0:Mathf.Clamp(age<=a.hit?age/Mathf.Max(1,a.hit):
                1+(age-a.hit)/Mathf.Max(1,a.total-a.hit),0,2);
            moveLoad=currentMove?.lower==true?LegLoad(LegProgress(moveTime)):Bell(moveTime,.035f,.76f,1.14f,1.94f);
            if(currentMove!=priorMove||currentMove==null||moveTime+.001f<priorTime)braceSet=false;
        }
        // Partition one stroke between the planted foot, the bent chamber
        // and the extended ankle. The same weights drive both rig families.
        // Feed enough of the ankle displacement in early that short checks
        // never have to snap the shin straight in the last two frames.
        // Weapon vs weapon in Simulation uses continuous swept contacts.
        // Its two weapon arcs are calibrated to the original hip and leg
        // curves. Use the same clock on both sides for the entire exchange.
        bool PairedWeapons=>filmOpponent!=null&&!fighter.unarmed&&!filmOpponent.fighter.unarmed;
        float kneeLead=>PairedWeapons?.66f:.28f;
        static float LegProgress(float phase)=>Ramp(0,1,phase<=1?phase:(2-phase)/.98f);
        float LegLoad(float p)=>p*(1+kneeLead*(1-p));
        static float Bell(float x,float start,float peak,float hold,float end){
            return Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,peak,x))*Mathf.SmoothStep(0,1,Mathf.InverseLerp(end,hold,x));
        }
        internal float moveTime,moveLoad;
        void FreeHand(ref Matrix4x4 hand,bool lead){
            int arm=lead?6:12;
            var shoulder=upper.MultiplyPoint3x4(Joint(arm));
            Vector3 grip=(hand*pose[bones+(lead?0:1)]).GetColumn(3);
            float length=Vector3.Distance(bindPoints[arm],bindPoints[arm+1])+Vector3.Distance(bindPoints[arm+1],bindPoints[arm+2]);
            Vector3 cover=new Vector3(lead?.293f:.195f,lead?.074f:.107f,lead?-.064f:.042f);
            bool routed=currentMove!=null&&currentMove.impact!=ImpactKind.Disarm;
            var reach=filmOpponent==null||routed?cover:EmptyHand(cover,shoulder,lead);
            if(routed)reach=BareDelivery(currentMove,lead,shoulder,length-.012f,reach);
            var desired=shoulder+Vector3.ClampMagnitude(reach,length-.012f);
            hand=Matrix4x4.Translate(Vector3.ClampMagnitude(desired-grip,.48f))*hand;
        }
        internal void StrikeLeg(Vector3 hip,float sign,float length,out Vector3 knee,out Vector3 foot,out Vector3 toe){
            var m=currentMove;
            // The support solver supplies a measured leg length. Work in
            // fractions of that length and preserve a bend at full extension.
            bool sweep=m.impact==ImpactKind.Sweep;
            // Match angular speed through contact in seconds. The windup
            // and recovery normally have different numbers of simulation
            // ticks so a single curve in normalized phase kinks at impact.
            float mark=Ramp(.44f,1.36f,1);
            float approach=.8f*Mathf.Max(1,moveContactTick>0?moveContactTick:m.hit);
            float release=.62f*Mathf.Max(1,moveRecoveryTicks>0?moveRecoveryTicks:m.recovery);
            float crossingSpeed=.85f*Mathf.Min(mark/approach,(1-mark)/release);
            float u=Mathf.InverseLerp(.2f,1,moveTime);
            float v=Mathf.InverseLerp(1,1.62f,moveTime);
            float across=moveTime<=1?mark*u*u*(3-2*u)-crossingSpeed*approach*u*u*(1-u):
                mark+(1-mark)*v*v*(3-2*v)+crossingSpeed*release*v*(1-v)*(1-v);
            if(PairedWeapons)across=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.44f,1.36f,moveTime));
            float start=.48f,end=1.61f,turn=.15f,travel=.96f;
            float contactY=.16f,chamberY=-.31f,toeY=.36f,guideY=.155f;
            switch(m.legPath){
                case LegPath.FootCheck:
                    start=.39f;end=1.44f;contactY=-.53f;chamberY=-.52f;travel=.88f;break;
                case LegPath.LowRound:
                    contactY=-.46f;chamberY=-.46f;turn=.39f;toeY=-.15f;guideY=.03f;break;
                case LegPath.Knee:
                    start=.36f;contactY=-.12f;turn=.09f;toeY=-.63f;guideY=.21f;break;
                case LegPath.FrontKick:
                    start=.59f;end=1.47f;turn=.06f;contactY=.11f;break;
                case LegPath.HeelPush:
                    start=.45f;end=1.69f;turn=.05f;toeY=.5f;break;
                case LegPath.Crescent:
                    start=.32f;contactY=.49f;chamberY=-.23f;turn=.53f;toeY=.17f;break;
                case LegPath.HighRound:
                    start=.4f;end=1.71f;contactY=.53f;chamberY=-.21f;turn=.58f;toeY=-.14f;break;
                case LegPath.Sweep:
                    start=.39f;contactY=-.71f;chamberY=-.54f;turn=.39f;break;
                case LegPath.Reap:
                    end=1.72f;contactY=-.73f;chamberY=-.58f;turn=-.44f;break;
                case LegPath.Trip:
                    start=.35f;contactY=-.73f;chamberY=-.65f;travel=.85f;turn=.18f;break;
                case LegPath.Hook:
                    contactY=-.71f;chamberY=-.58f;travel=.86f;turn=-.31f;break;
                case LegPath.ShinBlock:
                    start=.34f;contactY=-.55f;chamberY=-.61f;travel=.66f;turn=.23f;toeY=-.34f;break;
                case LegPath.Pivot:
                    start=.28f;contactY=-.72f;chamberY=-.64f;travel=.83f;turn=.37f;guideY=-.08f;break;
            }
            if(sweep){toeY=-.18f;guideY=-.11f;}
            // A fast check may have only five ticks to arrive. Two nested
            // ease-in curves left most of the travel to the last two ticks.
            // Instead use a quadratic arc about the chamber. After the outer
            // blend by LegLoad, the tip has weight p*(1-lag*(1-p)) and the
            // chamber has (kneeLead+lag)*p*(1-p). Both end at the exact hit.
            float speed=Mathf.Clamp(balance.cadence-.98f,-.20f,.20f);
            float lag=(PairedWeapons?1f:.46f)*Mathf.Clamp((moveTime<=1?start:end-1)*.80f+.024f*m.step+.23f*speed,.26f,.59f);
            float remaining=1-LegProgress(moveTime);
            float open=(1-lag*remaining)/(1+kneeLead*remaining);
            float z=m.side*.001f+sign*turn*(.71f-across);
            float y=contactY+.0038f*m.pitch;
            float x=m.legPath==LegPath.Knee?.26f:Mathf.Sqrt(Mathf.Max(.05f,travel*travel-y*y-z*z));
            // The heel folds in as the knee returns, without retracing the
            // leading edge of a round kick. Keep the lateral change out of
            // the impact position and inside the measured two-link reach.
            float folding=EasePhase(Mathf.InverseLerp(.83f,1.72f,moveTime));
            float width=Mathf.Clamp(balance.width-.28f,-.06f,.15f);
            var chamber=new Vector3(.19f,chamberY,sign*.098f);
            var fold=new Vector3(.019f*m.step-.062f*folding,
                (sweep?.032f:-.037f)*folding,
                sign*(.39f*width+turn*(.09f-.29f*folding))+.0016f*m.side);
            foot=hip+length*(Vector3.Lerp(chamber,new Vector3(x,y,z),open)+fold*(1-open));
            knee=hip+length*new Vector3(.46f,guideY+.46f*Mathf.Max(y,0)*open,
                z*.68f+sign*(1-open)*(.031f+width*.18f));
            toe=new Vector3(1,toeY-.22f*(1-open)*folding,-sign*.13f+z).normalized;
        }
        // Open the supporting hip for a round strike. Turn the shoe on its
        // existing anchor and guide the loaded knee along the same line. Both
        // scanned bodies and field meshes use the same pivot in local degrees.
        float SupportTurn(float sign){
            float angle;
            switch(currentMove.legPath){
                case LegPath.HighRound:angle=29;break;
                case LegPath.Crescent:angle=23;break;
                case LegPath.LowRound:angle=15;break;
                case LegPath.Reap:case LegPath.Hook:angle=10;break;
                case LegPath.Pivot:case LegPath.Sweep:angle=17;break;
                case LegPath.HeelPush:angle=8;break;
                default:return 0;
            }
            float turn=moveTime<.82f?EasePhase(moveTime/.82f):EasePhase((1.86f-moveTime)/.69f);
            return -sign*turn*angle*Mathf.Clamp(.78f+.007f*balance.blade,.8f,1.08f);
        }
        static bool ControlStroke(CombatMove m)=>m.impact==ImpactKind.Lock||m.impact==ImpactKind.Throw||m.impact==ImpactKind.Disarm;
        void PartnerAction(Combatant actor,ref Motion pose){
            var other=filmOpponent?.attack;
            if(other?.technique==null||!other.connected||actor.hp<=0||actor.stun==0)return;
            var m=other.technique;
            float age=other.age-other.hit;
            float arc=Bell(age,0,5,9,other.total-other.hit);
            float turn=m.yaw<0?-1:1;
            // Receiving the turn or losing the weapon has a different balance
            // response from a blow to the chest. Release before the next entry.
            switch(m.impact){
                case ImpactKind.Lock:pose.Add(arc,4,-4,3*turn,-9,-17*turn,-7,-8,6,13*turn);break;
                case ImpactKind.Throw:pose.Add(arc,1,-9,6*turn,15,21*turn,7,-11,7,-8*turn);break;
                case ImpactKind.Sweep:pose.Add(arc,-3,-6,-3*turn,12,-10*turn,8,9);break;
                case ImpactKind.Disarm:pose.Add(arc,3,-2,4*turn,5,16*turn,5,-12,12,-20*turn);break;
            }
        }
        void CommandMotion(ref Motion pose){
            var m=currentMove;
            if(!PairedWeapons){
                ExpressStroke(ref pose,m);
                if(previousStroke!=null)RelayStroke(ref pose,m,previousStroke);
            }
            float wind=Bell(moveTime,0,.46f,.49f,.9f);
            float hit=Bell(moveTime,.39f,1,1.11f,1.87f);
            float through=Bell(moveTime,.82f,1.23f,1.26f,1.9f);
            float evade=m.defense==GuardKind.Slip||m.defense==GuardKind.Retreat?1:0;
            float grapple=ControlStroke(m)?1:0;
            float guard=m.defense==GuardKind.None?0:1;
            pose.Add(wind,-1.2f-evade*2,-.9f-evade*1.9f,m.side*.068f,
                -m.lean*.44f,-m.yaw*.62f,-m.pitch*.44f,guard*9,0,-m.yaw*.33f);
            pose.Add(hit,m.step*1.4f+grapple*1.4f,m.lower?.8f:-1.5f*grapple,m.side*.061f,
                m.lean*.69f-(m.lower?4:0),m.yaw*.86f,m.pitch*.89f,m.lower?7:guard*3,m.pitch*.52f,m.yaw*.49f);
            pose.Add(through,.46f,-.64f,-m.side*.028f,grapple*5,m.yaw*.32f,-m.pitch*.46f,-2,-m.yaw*.38f,grapple*8);
        }
        sealed partial class FieldBody {
            partial void CommandLeg(FighterView owner,int side,Vector3 origin,float sign,ref Vector3 hinge,
                ref Vector3 target,ref Quaternion facingFoot){
                if(owner.currentMove.leg!=side+1){
                    if(!owner.currentMove.lower)return;
                    owner.BraceFoot(ref target,ref hinge);
                    float angle=owner.SupportTurn(sign);
                    if(angle!=0){
                        var swivel=Quaternion.AngleAxis(angle,Vector3.up);
                        facingFoot=swivel*facingFoot;
                        var center=(origin+target)*.5f;
                        hinge=center+swivel*(hinge-center);
                    }
                    return;
                }
                float w=owner.moveLoad;
                owner.StrikeLeg(origin,sign,legLength[side]+shinLength[side],out var k,out var a,out var toe);
                if(identity==51)owner.WrestlingStep(origin,sign,legLength[side]+shinLength[side],
                    bind[leg[side]+2].y,ref k,ref a,ref toe);
                hinge=Vector3.Lerp(hinge,k,w);target=Vector3.Lerp(target,a,w);
                facingFoot=Quaternion.Slerp(facingFoot,Quaternion.FromToRotation(toeLine[side],toe),w);
            }
            partial void CommandHand(FighterView owner,int side,Vector3 shoulder,float reachLimit,ref Vector3 reach){
                var m=owner.currentMove;
                if(m.impact!=ImpactKind.Disarm){
                    reach=owner.BareDelivery(m,side==1,shoulder,reachLimit,reach);
                    return;
                }
                // Preserve the two measured release points on either side of
                // the handle. The checking hand arrives first.
                float sign=side==0?-1:1,t=owner.moveTime;
                float extension=Bell(t,.34f,.989f,1.08f,1.69f);
                Vector3 cover=new Vector3(.22f,.014f+sign*.046f,-.036f*sign);
                Vector3 palm=new Vector3(reachLimit,-.131f+.004f*m.pitch,m.yaw*.004f-sign*.073f+m.side*.0009f);
                if(owner.filmOpponent!=null&&owner.insideWeight>0){
                    var contact=owner.insideMark-shoulder;
                    float close=Ramp(.37f,side==1?.82f:.98f,t);
                    float roll=Ramp(1.01f,1.27f,t);
                    contact.x-=.070f+.063f*(1-close);
                    contact.y+=sign*.032f-.082f*roll;
                    contact.z+=sign*(.121f-.069f*close)+.052f*roll;
                    palm=Vector3.Lerp(palm,contact,owner.insideWeight*.92f);
                }
                palm.x-=.24f*Bell(t,1,1.35f,1.42f,1.88f);
                var goal=Vector3.Lerp(cover,Vector3.ClampMagnitude(palm,reachLimit),extension);
                reach=Vector3.Lerp(reach,goal,owner.moveLoad*.96f);
            }
        }
    }
}
