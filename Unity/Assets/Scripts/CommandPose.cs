using UnityEngine;
namespace Gladiators {
    internal sealed partial class FighterView {
        internal CombatMove currentMove;
        internal bool lostWeapon;
        internal void SetCommand(Combatant actor,float age){
            lostWeapon=actor!=null&&actor.disarmed;
            var a=actor!=null&&actor.hp>0?actor.attack:null;
            currentMove=a?.technique;
            moveTime=currentMove==null?0:Mathf.Clamp(age<=a.hit?age/Mathf.Max(1,a.hit):
                1+(age-a.hit)/Mathf.Max(1,a.total-a.hit),0,2);
            moveLoad=Bell(moveTime,.035f,.76f,1.14f,1.94f);
        }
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
            var reach=filmOpponent==null?cover:EmptyHand(cover,shoulder,lead);
            if(currentMove?.lower==true)reach=cover;
            var desired=shoulder+Vector3.ClampMagnitude(reach,length-.012f);
            hand=Matrix4x4.Translate(Vector3.ClampMagnitude(desired-grip,.48f))*hand;
        }
        internal void StrikeLeg(Vector3 hip,float sign,float length,out Vector3 knee,out Vector3 foot,out Vector3 toe){
            var m=currentMove;
            // The support solver supplies a measured leg length. Work in
            // fractions of that length and preserve a bend at full extension.
            bool sweep=m.impact==ImpactKind.Sweep;
            float across=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.44f,1.36f,moveTime));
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
            float open=Bell(moveTime,start,1,1.045f,end);
            float z=m.side*.001f+sign*turn*(.71f-across);
            float y=contactY+.0038f*m.pitch;
            float x=m.legPath==LegPath.Knee?.26f:Mathf.Sqrt(Mathf.Max(.05f,travel*travel-y*y-z*z));
            var chamber=new Vector3(.19f,chamberY,sign*.098f);
            foot=hip+length*Vector3.Lerp(chamber,new Vector3(x,y,z),open);
            knee=hip+length*new Vector3(.46f,guideY+.46f*Mathf.Max(y,0)*open,z*.68f);
            toe=new Vector3(1,toeY,-sign*.13f+z).normalized;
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
                if(owner.currentMove.leg!=side+1)return;
                float w=owner.moveLoad;
                owner.StrikeLeg(origin,sign,legLength[side]+shinLength[side],out var k,out var a,out var toe);
                hinge=Vector3.Lerp(hinge,k,w);target=Vector3.Lerp(target,a,w);
                facingFoot=Quaternion.Slerp(facingFoot,Quaternion.FromToRotation(toeLine[side],toe),w);
            }
            partial void CommandHand(FighterView owner,int side,Vector3 shoulder,float reachLimit,ref Vector3 reach){
                var m=owner.currentMove;
                float sign=side==0?-1:1,t=owner.moveTime;
                bool take=ControlStroke(m);
                bool drive=!m.lower&&(take||side==(m.pose==4?1:0));
                float extension=Bell(t,.34f,.989f,1.08f,1.69f);
                Vector3 cover=new Vector3(.22f,.014f+sign*.046f,-.036f*sign);
                float height=m.line==1?.127f:m.line==3?-.327f:-.131f;
                float swing=Mathf.Lerp(.134f,-.132f,Mathf.InverseLerp(.56f,1.26f,t));
                float turn=m.yaw*.004f+sign*(take?-.073f:swing);
                Vector3 palm=new Vector3(reachLimit,height+.004f*m.pitch,turn+m.side*.0009f);
                if(drive&&owner.filmOpponent!=null&&owner.insideWeight>0){
                    var contact=owner.insideMark-shoulder;
                    contact.x-=.042f;
                    if(take){
                        contact.z+=sign*.115f;
                        contact.y+=side==1?.062f:-.044f;
                    }
                    palm=Vector3.Lerp(palm,contact,owner.insideWeight*.92f);
                }
                if(take)palm.x-=.24f*Bell(t,1,1.35f,1.42f,1.88f);
                var goal=Vector3.Lerp(cover,Vector3.ClampMagnitude(palm,reachLimit),drive?extension:0);
                reach=Vector3.Lerp(reach,goal,owner.moveLoad*(take?.96f:drive?.82f:.62f));
            }
        }
    }
}
