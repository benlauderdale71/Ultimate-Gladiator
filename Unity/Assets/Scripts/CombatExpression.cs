using UnityEngine;

namespace Gladiators {
    internal sealed partial class FighterView {
        // The clip supplies a calibrated contact frame. A technique supplies
        // its own approach, braking and return, even if it shares that clip.
        // x/y/z are centimetres. Angles are local to the attacking shoulder.
        readonly struct StrokeShape {
            public readonly float advance,level,circle,turn,lift,cover,tempo;
            public StrokeShape(float x,float y,float z,float yaw,float arc,float guard,float pace){
                advance=x;level=y;circle=z;turn=yaw;lift=arc;cover=guard;tempo=pace;
            }
        }
        static StrokeShape ShapeOf(CombatMove m){
            switch(m.stroke){
                // Front hand actions beat the shoulder to the target. Rear
                // hand punches wind into the floor and carry past the ribs.
                case "jab":return new StrokeShape(1,-1,2,4,2,8,.124f);
                case "check":return new StrokeShape(2,-1,-2,-4,4,9,.114f);
                case "palm":return new StrokeShape(-2,-4,1,5,-5,6,.035f);
                case "cross":return new StrokeShape(-3,-2,3,11,1,7,-.035f);
                case "hook":return new StrokeShape(-1,-3,5,14,6,7,-.072f);
                case "body":return new StrokeShape(1,-6,4,10,-4,9,-.045f);
                case "lift":return new StrokeShape(-2,-7,2,9,-11,5,-.09f);
                case "elbow":return new StrokeShape(1,-1,4,13,8,4,.016f);
                case "ram":case "frame":return new StrokeShape(-4,-5,1,4,1,10,-.05f);
                // Lower the level for a shot, then lift into the turn.
                case "drop":case "pin":return new StrokeShape(2,-8,2,7,-8,-4,-.071f);
                case "turn":case "drag":return new StrokeShape(3,-3,5,14,3,4,-.042f);
                case "grip":case "bind":case "hold":case "neck":
                    return new StrokeShape(2,-4,-2,6,4,7,.055f);
                // The leverage is different at the point, haft, rim and edge.
                case "stop":case "beat":return new StrokeShape(1,-1,-1,-4,3,5,.13f);
                case "point":return new StrokeShape(-3,-2,1,4,-1,3,.078f);
                case "rise":return new StrokeShape(-2,-5,1,5,-11,3,-.049f);
                case "low":return new StrokeShape(-2,-3,2,7,6,8,.037f);
                case "lunge":return new StrokeShape(-5,-3,0,7,1,-7,-.084f);
                case "rim":return new StrokeShape(1,-1,4,8,-4,13,.073f);
                case "board":return new StrokeShape(-4,-4,2,6,-5,9,-.027f);
                case "chop":case "pound":return new StrokeShape(-4,2,3,8,15,4,-.138f);
                case "draw":return new StrokeShape(2,-2,-4,-9,-5,6,.091f);
                case "rake":case "lowbar":return new StrokeShape(-2,-5,5,12,7,7,-.071f);
                case "back":return new StrokeShape(1,-2,-5,-12,-4,4,.022f);
                case "carve":return new StrokeShape(-2,-4,4,9,-12,5,-.06f);
                case "haft":case "butt":case "lever":
                    return new StrokeShape(2,-2,-4,-8,-3,9,.097f);
                case "swing":return new StrokeShape(-3,-1,5,15,7,2,-.114f);
                case "cut":return new StrokeShape(-2,0,3,10,9,4,-.062f);
            }
            switch(m.legPath){
                case LegPath.Knee:return new StrokeShape(2,-4,2,5,7,9,.03f);
                case LegPath.HighRound:case LegPath.Crescent:
                    return new StrokeShape(-3,-3,5,12,5,-6,-.087f);
                case LegPath.LowRound:return new StrokeShape(1,-4,4,9,6,-4,-.04f);
                case LegPath.FrontKick:case LegPath.HeelPush:
                    return new StrokeShape(-4,-2,2,4,5,7,-.026f);
                case LegPath.Reap:case LegPath.Hook:case LegPath.Trip:
                    return new StrokeShape(2,-5,3,11,-4,6,-.043f);
                case LegPath.Sweep:case LegPath.Pivot:
                    return new StrokeShape(-2,-6,5,14,3,-4,-.06f);
                default:return new StrokeShape(-1,-2,2,4,4,5,.103f);
            }
        }
        StrokeShape strokeShape;
        CombatMove previousStroke;
        float entryBias,exitBias;
        bool backDash;
        void PreparePhrasing(CombatMove m){
            strokeShape=ShapeOf(m);
            float rhythmBias=(balance.cadence-1)*.21f;
            float inertia=Mathf.Clamp01((m.hit-5)*.035f+.0075f*m.push);
            bool counter=m.defense==GuardKind.Parry||m.defense==GuardKind.Check;
            entryBias=Mathf.Clamp(strokeShape.tempo+rhythmBias+(counter?.021f:0)+.018f-.048f*inertia,-.145f,.145f);
            exitBias=Mathf.Clamp(.107f-.183f*inertia+rhythmBias+.27f*strokeShape.tempo,-.117f,.14f);
        }
        // Pin both value and velocity at rest, contact and release. The
        // derivative of 16u²(1-u)² is bounded by 3.08 so this never reverses.
        static float AccentTime(float u,float bias){
            float arc=4*u*(1-u);
            return u+bias*arc*arc;
        }
        float CommandCursor(float cursor,float beat,float span,bool linked){
            if(cursor<=0||cursor>=span||cursor==beat||beat<=0||beat>=span)return cursor;
            if(cursor<beat)return beat*AccentTime(cursor/beat,linked?.34f*entryBias:entryBias);
            return beat+(span-beat)*AccentTime((cursor-beat)/(span-beat),exitBias);
        }
        // The hips, shoulder and striking hand peak in sequence. The guard
        // closes before the return. Separate these events from the contact
        // interval so neither the grip nor the attack clock is retargeted.
        // Carry the striking side off the return line. Use continuous arcs
        // with zero velocity at both ends. The first arc moves the hips,
        // then the ribs uncoil into the chosen exit. Contact, block timing
        // and world translation remain owned by the combat clock.
        void RecoverLine(ref Motion p,CombatMove m,float u,float direction,float gain){
            if(u<=0||u>=1)return;
            float v=u*u*(3-2*u);
            float roll=4*v*(1-v);
            float load=roll*(1.55f-1.1f*v);
            float unwind=roll*(.35f+1.3f*v);
            float carry=Mathf.Lerp(.44f,1,Ramp(5,15,moveRecoveryTicks));
            float plant=Mathf.Clamp(balance.length*1.75f,.65f,1.12f);
            float lateral=Mathf.Clamp(balance.width*3,.68f,1.14f);
            float x=0,y=0,z=0,tilt=0,yaw=0;
            switch(m.slot/4){
                case 1: x=2.6f;y=-3.2f;z=1.8f;tilt=-3.4f;yaw=3;break; // stay inside
                case 2: x=-3;y=-1;z=-3.2f;tilt=3;yaw=-5;break; // roll away
                case 3: x=1;y=-2;z=-3.5f;tilt=-1;yaw=-6;break; // check
                case 4: x=-1.7f;y=-3.6f;z=2.5f;tilt=1;yaw=5;break;
                case 5: x=2;y=1;z=-2.8f;tilt=2;yaw=4;break; // parry and return
                case 6: x=-3;y=1;z=2.6f;tilt=-2;yaw=-4;break;
                case 7: x=3.9f;y=-1;tilt=-4;yaw=-3;break;
                case 8: x=-4.3f;y=.5f;tilt=4;yaw=3;break;
                case 9: y=-4.6f;z=-1.9f;tilt=-3;yaw=2;break;
                case 10: x=1.2f;y=.4f;z=2.2f;tilt=1;yaw=-4;break;
                case 11: x=-2;y=-1;z=-2.1f;tilt=2;yaw=6;break;
                case 12: x=1.5f;y=-2.5f;z=3;tilt=-2;yaw=4;break;
                case 13: x=2.3f;y=1;z=-2;tilt=-3;yaw=-5;break;
                default: x=-1.25f;z=-direction*1.1f;yaw=direction*2;break;
            }
            if(m.lower){x*=.69f;z*=.74f;}
            if(m.impact==ImpactKind.Lock||m.impact==ImpactKind.Throw)carry*=.48f;
            // A thrust recoils in line. Cuts carry around the shoulder,
            // body blows rise from the supporting leg and hooks roll out.
            float arc=m.impact==ImpactKind.Cut?.86f:m.stroke=="hook"?1:m.lower?.52f:0;
            float rise=m.line==3||m.stroke=="body"?1.5f:0;
            float scale=gain*carry;
            p.Add(scale*load,x*plant,y,z*lateral,tilt,0,0);
            p.Add(scale*unwind,-.46f*arc,rise,arc*direction,tilt*.4f,
                yaw+2.4f*arc*direction,0,2.8f,-tilt*.43f,-yaw*.38f);
        }
        void ExpressStroke(ref Motion p,CombatMove m){
            float t=moveTime;
            if(m.ranged||m.impact==ImpactKind.Disarm||t<=0||t>=2||t>=.9f&&t<=1.1f)return;
            var s=strokeShape;
            bool entry=t<1;
            float u=entry?t/.90f:(t-1.10f)/.90f;
            float dir=m.lower?(m.leg==1?1:-1):m.yaw<0?-1:1;
            bool linked=entry&&linkStartup>0;
            float swing=entry?1:-1;
            float pace=entry?entryBias:exitBias;
            float mid=(entry?.49f:.41f)-pace*.61f-(linked?.075f:0);
            float drive=Bell(u,0,mid-.125f,mid-.095f,.92f);
            float ribs=Bell(u,.035f,mid,mid+.048f,.98f);
            float arm=Bell(u,.12f,mid+.102f,mid+.147f,1);
            float cover=Bell(u,.02f,mid-.04f,mid+.13f,.97f);
            float collect=entry?0:Bell(u,.36f,.73f,.755f,1);
            float blend=(linked?.43f:1)*(filmOpponent==null?1:.63f);
            // Shorter startups have fewer frames to wind up. Carry the
            // leading shoulder, avoiding a full backswing on a fast check.
            blend*=entry?Mathf.Lerp(.43f,1,Ramp(4,12,moveContactTick)):1;
            if(!entry)RecoverLine(ref p,m,u,dir,blend);
            float torque=Mathf.Clamp(.65f+balance.blade*.015f,.74f,1.32f);
            float step=Mathf.Clamp(.48f+balance.step*1.28f,.77f,1.18f);
            float side=dir*s.circle*carriage.sway*48;
            float level=entry?s.level:Mathf.Min(-1,-.42f*s.lift);
            float ahead=entry?s.advance:Mathf.Clamp(-s.advance*.66f,-1.8f,3);
            float tilt=entry?-.47f*s.advance:-.22f*s.lift;
            switch(balance.form){
                case GuardForm.Wall:case GuardForm.Shield:
                    torque*=.66f;side*=.57f;p.guard+=4*cover*blend;break;
                case GuardForm.Pike:case GuardForm.Point:
                    side*=.43f;step*=1.24f;torque*=.68f;break;
                case GuardForm.Axe:case GuardForm.Longsword:
                    if(!entry){level-=1.5f;p.edge+=3*collect*blend;}break;
                case GuardForm.Sabre:case GuardForm.Pole:case GuardForm.Staff:
                    side*=1.16f;torque*=1.1f;break;
                case GuardForm.Dagger:case GuardForm.Rifle:
                    side*=.72f;level-=1.15f;step*=.78f;break;
                case GuardForm.Boxer:
                    // Roll under the counter rather than rewinding the shot.
                    level-=entry?1:2.3f;side+=dir*(entry?1.6f:1.9f);break;
                case GuardForm.Kicker:case GuardForm.Karate:
                    if(m.lower)tilt+=entry?3:-1;else step*=1.13f;break;
                case GuardForm.Wrestler:
                    ahead+=1.7f;level-=BeltFight?1:2.1f;tilt-=2;break;
                case GuardForm.Flow:side*=1.22f;torque*=1.19f;break;
            }
            float shield=m.lower?.7f:1;
            // Give directional commands a visible preparatory action. This
            // is a level change or a slip over the base, never extra range.
            float route=entry?blend*drive:blend*collect*.54f;
            switch(m.slot/4){
                case 1:p.Add(route,1,-3,0,-2,3,0);break;
                case 2:p.Add(route,-1,-2,-3.6f,2,-4,0);break;
                case 3:p.Add(route,2,-2.5f,2,-3,-3,0);break;
                case 4:p.Add(route,-2,-1,2,3,4,0);break;
                case 5:p.Add(route,-3,0,-2,2,5,0);break;
                case 6:p.Add(route,3,0,-2,-2,-5,0);break;
                case 7:p.Add(route,2,-3,-2,-4,-4,0);break;
                case 8:p.Add(route,-3.5f,0,2,3,2,0);break;
                case 9:p.Add(route,0,-4.5f,-2,1,3,0);break;
                case 10:p.Add(route,2,1,0,-1,-4,0);break;
                case 11:p.Add(route,-1,2,2,2,5,0);break;
                case 12:p.Add(route,0,-2,3,-1,-4,0);break;
                case 13:p.Add(route,-2,-2,-3,2,4,0);break;
            }
            p.Add(blend,step*(ahead*drive-1.6f*collect),level*drive,
                Mathf.Clamp(side,-6,6)*(swing*drive+.52f*collect),
                tilt*ribs,dir*torque*s.turn*(.4f*drive+.6f*ribs)*swing,
                s.lift*(swing*arm+.44f*collect),shield*s.cover*cover,
                s.lift*.48f*arm*swing,dir*s.circle*1.42f*ribs*swing);
        }
        // Blend the outgoing limb into the incoming guard. A low-to-high
        // combination rises out of the loaded knee and a same-hand repeat
        // chambers under the previous extension. Leave contact unchanged.
        void RelayStroke(ref Motion p,CombatMove m,CombatMove prior){
            if(moveTime<=0||moveTime>=.87f||prior.ranged||m.ranged||
                m.impact==ImpactKind.Disarm||prior.impact==ImpactKind.Disarm)return;
            float relay=Bell(moveTime,0,.21f,.27f,.87f);
            float side=prior.lower?(prior.leg==1?1:-1):prior.yaw<0?-1:1;
            bool repeat=prior.lower?m.leg==prior.leg:!m.lower&&LeadingHand(prior)==LeadingHand(m);
            float drive=repeat?-.6f:1;
            float flex=prior.line==3||prior.lower?-2.55f:prior.line==1?1.45f:-.76f;
            p.Add(relay,1.85f*drive,flex,side*2.7f,flex*.72f,
                side*drive*6,repeat?-6:3,repeat?6:3,prior.pitch*.32f,-4*side);
        }
        // In close range keep the lead foot forward while closing or
        // opening distance. Farther out, keep the travelling walk cycle.
        // Two feet have independent world anchors, using the same combat
        // floor planner as the cinematic player. Jumps and lower commands
        // own their own ankle and planted-foot paths.
        void PlanArcadeSteps(Combatant actor,float dt){
            bool retreat=actor.dash>0&&actor.dashBack;
            backDash=retreat;
            bool reset=sourcePose||actor.y>.001f||actor.clip==3||actor.stun>0||
                currentMove?.lower==true||actor.hp<=0||palmDistance<=0;
            if(reset){
                steps=default;pressureSide=pressureRate=0;return;
            }
            bool driving=currentMove!=null&&!currentMove.ranged&&currentMove.step!=0;
            float engage=balance.form==GuardForm.Point||balance.form==GuardForm.Pike?2.79f:2.21f;
            bool advance=actor.dash>0||driving||actor.clip==1&&palmDistance<engage+(steps.weight>0?.39f:0);
            if(!advance&&steps.weight<=0)return;
            float width=.5f*balance.width,depth=.5f*balance.length;
            float plant=driving?currentMove.step*Bell(moveTime,0,.67f,1.18f,1.93f)*(.069f+.121f*balance.step):0;
            var rear=new Vector3(-depth+Mathf.Min(0,plant),0,-width);
            var lead=new Vector3(depth+Mathf.Max(0,plant),0,width);
            float tempo=(actor.dash>0?.73f:.93f)/balance.cadence;
            steps.Advance(root.localToWorldMatrix,rear,lead,tempo,style.lift,dt);
            steps.weight=Mathf.MoveTowards(steps.weight,advance?1:0,dt*(advance?14:5.7f));
            Settle(ref pressureSide,ref pressureRate,steps.supportSide*steps.weight,39,dt);
            if(steps.weight<=0)steps=default;
        }
    }
}
