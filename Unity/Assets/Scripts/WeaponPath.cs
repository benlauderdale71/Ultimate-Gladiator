using UnityEngine;

namespace Gladiators
{
    internal sealed partial class FighterView
    {
        // Additive control points in fighter space, relative to each captured
        // grip. Millimetres forward, up, across and degrees of wrist pitch.
        readonly struct Stroke {
            internal readonly Vector4 ready,load,hit,exit;
            internal readonly float sweep,close,delay;
            internal Stroke(Vector4 ready,Vector4 load,Vector4 hit,Vector4 exit,
                            float sweep,float close,float delay){
                this.ready=ready;this.load=load;this.hit=hit;this.exit=exit;
                this.sweep=sweep;this.close=close;this.delay=delay;
            }
        }
        static Vector4 K(float x,float y,float z,float pitch)=>new Vector4(x,y,z,pitch);
        // An offset is never a position target in world space. Neither the
        // opponent's movement nor the camera can redirect a stroke in progress.
        static readonly Stroke[] strokes={
            // Shield-side cover, high spear chamber, short downward line.
            new Stroke(K(-22,42,-5,6),K(-63,81,-18,-8),K(37,31,0,-4),K(-54,34,-9,2),-4,12,.46f),
            // Center guard, two-hand cut and check the point in front.
            new Stroke(K(18,-23,0,-10),K(-7,52,4,10),K(9,-7,0,-2),K(-14,-42,1,-6),3,0,.61f),
            // Close knife guard and compact draw cut.
            new Stroke(K(4,19,0,5),K(-38,21,-19,-6),K(28,4,0,2),K(-16,-27,36,-8),-9,0,.44f),
            // Shield leads as the axe travels outside and over.
            new Stroke(K(-15,19,-24,7),K(-43,48,-48,10),K(11,-7,0,-3),K(17,-55,42,-14),-17,15,.57f),
            // Reverse through a short diagonal after a shield entry.
            new Stroke(K(9,17,-16,4),K(-22,42,-36,9),K(16,-4,1,-3),K(-43,-28,39,-9),-19,14,.45f),
            // High diagonal carried to a low guard.
            new Stroke(K(-9,26,-4,10),K(-34,50,34,8),K(9,-4,0,-2),K(-13,-45,-36,-10),13,0,.55f),
            // Gladius returns behind the shield without a wide backswing.
            new Stroke(K(-36,-13,-11,-10),K(-58,-17,-26,-7),K(46,5,1,0),K(-64,-13,-19,-6),3,17,.33f),
            // Short spear comes up from below the hide shield.
            new Stroke(K(-26,-39,-15,-14),K(-36,-68,-22,-17),K(38,-13,-3,4),K(-19,38,17,9),7,23,.41f),
            // Talwar, draw across the edge instead of pushing through.
            new Stroke(K(6,35,-20,8),K(-13,34,-44,8),K(6,4,3,-3),K(-59,-18,41,-12),-22,11,.48f),
            // Longer horizontal spear action, return in the original line.
            new Stroke(K(26,7,0,-8),K(-72,11,12,0),K(54,4,0,0),K(-47,8,4,3),1,0,.38f),
            // Broad wooden spine, recover after the heavy impact.
            new Stroke(K(-22,3,-20,8),K(-42,39,-42,12),K(9,-21,2,-3),K(2,-51,25,-8),-14,0,.66f),
            // Alternate lines of the two-ended staff.
            new Stroke(K(12,-19,19,-11),K(-33,-13,49,7),K(14,8,0,-1),K(-5,18,-53,-6),23,0,.39f),
            // Passing saber stroke and withdraw.
            new Stroke(K(-5,17,13,3),K(-18,38,41,5),K(9,8,0,-3),K(-64,-36,-27,-13),18,0,.48f),
            // Claymore. Let the long blade continue below the hands.
            new Stroke(K(-25,35,6,11),K(-42,57,26,11),K(6,-18,0,-4),K(20,-69,-22,-11),9,0,.67f),
            // Deflect and return on the opposite diagonal.
            new Stroke(K(15,6,14,-3),K(-31,-25,37,-8),K(11,4,-1,1),K(-19,29,-35,13),17,0,.54f),
            // Short rising yatagan.
            new Stroke(K(-26,-14,-5,-8),K(-34,-49,-19,-9),K(18,0,1,3),K(17,53,20,13),-9,0,.31f),
            // Extend the rapier before committing the shoulders.
            new Stroke(K(48,3,-3,-16),K(35,13,14,-7),K(62,1,0,0),K(-29,8,-4,2),2,0,.18f),
            // Drive past the rim and recover behind cover.
            new Stroke(K(-9,15,-9,-6),K(-58,17,9,-3),K(48,3,0,0),K(-32,1,-9,3),3,9,.39f),
            // Move both hands together through a broad naginata sweep.
            new Stroke(K(10,-42,-13,-9),K(-29,-31,-49,4),K(14,-5,0,0),K(-7,-18,58,-5),-24,0,.58f),
            // Fast alternating short-blade returns.
            new Stroke(K(7,23,-12,5),K(-15,23,-32,10),K(18,3,0,-1),K(-17,-26,36,-9),-16,0,.35f)
        };
        Vector4 handPath;
        float swingPlane,shieldLead;
        int linkStartup;

        // Start a linked strike on the exit line of the previous blow.
        // A compact check retracts directly. Long cuts clear the opposing
        // guard on the return. Both offsets vanish at the contact tick.
        void LinkStroke(Attack a,float age,Stroke profile,ref Vector4 path,ref float plane,ref float cover){
            if(a==null||a.ranged||a.BlendStartup==0||age>=a.hit)return;
            char previous=a.PreviousClip;
            bool cut=previous=='d'&&!fighter.ranged;
            bool repeated=previous==a.key;
            float t=Mathf.Clamp01(age/a.hit);
            float arc=16*t*t*(1-t)*(1-t);
            float carry=1-t*t*(3-2*t);
            float lateral=cut?profile.exit.z:profile.load.z*.46f;
            path+=(cut?profile.exit:profile.ready*.3f)*carry;
            path.x-=arc*(repeated?49:cut?32:19);
            path.y+=arc*(previous=='s'?22:cut?profile.exit.y*.48f:-13);
            path.z+=arc*lateral*.64f;
            path.w+=arc*(cut?profile.exit.w*.68f:-3);
            plane-=profile.sweep*(cut?.55f:.18f)*arc;
            cover+=arc*(previous=='a'?.85f:.48f);
        }
        void TraceStroke(Combatant actor,float age,float dt){
            filmStrike=filmOpponent!=null?actor.attack:null;
            if(filmOpponent!=null){
                bool covering=actor.blocking&&actor.stun<=0&&actor.hp>0&&filmStrike==null;
                filmCover=Mathf.MoveTowards(filmCover,covering?1:0,dt*(covering?17:10));
            }else filmCover=0;
            if(dt<=0)return;
            int id=fighter.Rig;
            var profile=strokes[id];
            var a=actor.attack;
            float cover=actor.blocking?1.5f:.62f,plane=0;
            float free=a==null?1:age<a.BlendStartup?0:1-Ramp(0,Mathf.Min(a.hit*.57f,6),age)*Ramp(a.total,a.LastBeat+2,age);
            Vector4 path=profile.ready*(free*(actor.stun>0||actor.y>0?0:actor.blocking?.42f:1));
            if(a!=null)for(int j=0;j<a.Count;j++){
                float beat=a.Beat(j),t=age-beat;
                float before=Mathf.Min(21,beat-(j>0?a.Beat(j-1):0));
                float after=Mathf.Min(23,(j+1<a.Count?a.Beat(j+1):a.total)-beat);
                if(t< -before||t>after)continue;
                float peak=-before*(1-profile.delay)*.85f;
                float prep=Ramp(-before,peak,t)*Ramp(0,peak,t);
                float strike=Ramp(peak,0,t)*Ramp(after*.43f,0,t);
                float follow=Ramp(0,after*.43f,t)*Ramp(after,after*.43f,t);
                int pose=a.special!=null?a.special.poses[j]:a.finisher!=null?a.finisher.pose:a.move.pose;
                bool blade=a.special!=null||a.finisher!=null?pose==6||pose==10:a.key=='d';
                if(a.ranged){
                    if(id==2){path.x-=27*Ramp(0,1.8f,t)*Ramp(10,1.8f,t);continue;}
                    continue;
                }else if(!blade){
                    if(gear.HasShield&&(a.special!=null?pose==4:id==8?a.key=='s':a.key=='a'))
                        cover+=1.72f*strike-.43f*prep;
                    continue;
                }
                float side=(j%2==1&&(id==11||id==14||id==19))?-1:1;
                var v=profile.load*prep+profile.hit*strike+profile.exit*follow;
                v.z*=side;
                if(id==11||id==19)v.w*=side;
                path+=v;
                plane+=side*profile.sweep*(prep-follow);
                cover+=.45f*prep+.67f*follow;
            }
            LinkStroke(a,age,profile,ref path,ref plane,ref cover);
            float mix=1-Mathf.Exp(-dt*54);
            handPath=Vector4.LerpUnclamped(handPath,path,mix);
            swingPlane=Mathf.LerpUnclamped(swingPlane,plane,mix);
            shieldLead=Mathf.LerpUnclamped(shieldLead,cover*profile.close,mix);
        }

        // The simulator uses the same clock as the duel, including its changed
        // startup, counters and abbreviated links. A beat and a reach use the
        // working end of the weapon. A bash, punch or kick keeps its own limb.
        Attack filmStrike;
        Vector3 filmStop,heldGrip,heldLine;
        float stopWeight,filmCover,filmWeaponMix;
        internal bool BladeAttack(Attack a){
            if(a==null||a.ranged||fighter.unarmed)return false;
            if(a.technique!=null)return a.technique.weapon&&a.technique.pose==6;
            if(a.key=='d')return true;
            if(a.key=='a')return fighter.moves[0]=="Tap"||fighter.moves[0]=="Feint";
            return a.key=='s'&&(fighter.moves[1]=="Swing"||fighter.moves[1]=="Reach");
        }
        internal void FilmContact(Vector3 worldPoint,float weight){
            stopWeight=Mathf.Clamp01(weight);
            if(stopWeight>0)filmStop=root.InverseTransformPoint(worldPoint);
        }

        // Grip coordinates are measured from the shoulder girdle in metres.
        // The second vector is the direction of the actual cutting point from
        // that grip. Interpolating the directions on a sphere preserves length.
        readonly struct BladePose {
            internal readonly Vector3 grip,line;
            internal BladePose(Vector3 grip,Vector3 line){
                this.grip=grip;this.line=line.normalized;
            }
            internal static BladePose Between(BladePose a,BladePose b,float t)=>
                new BladePose(Vector3.Lerp(a.grip,b.grip,t),Vector3.Slerp(a.line,b.line,t));
        }
        BladePose Chamber(int line,bool point,bool beat,bool linked){
            bool high=line==1,reverse=line==2,low=line==3;
            if(beat)return new BladePose(new Vector3(.27f,-.16f,-.16f),new Vector3(.66f,.42f,-.51f));
            if(point){
                // A high cast starts beside the ear. A low probe starts under
                // the rim. The second thrust winds around a displaced guard.
                float back=gear.IsSpear?.015f:linked?.21f:.145f;
                float side=linked?-.055f:gear.ForwardHand?-.154f:gear.IsSpear?-.28f:-.211f;
                if(high)return new BladePose(new Vector3(back,.105f,side),new Vector3(1,.19f,-.11f));
                if(low)return new BladePose(new Vector3(back,-.30f,side),new Vector3(1,-.42f,.065f));
                if(reverse)return new BladePose(new Vector3(back+.055f,-.21f,side+.056f),new Vector3(1,-.29f,.31f));
                return new BladePose(new Vector3(back,-.135f,side),new Vector3(1,.26f,-.22f));
            }
            // Keep the rear of a long haft clear of the ribs. A head-heavy
            // weapon goes up over the shoulder instead of leading with a point.
            float outside=linked?-.155f:-.326f;
            if(high)return new BladePose(new Vector3(.154f,.233f,linked?-.047f:-.214f),
                new Vector3(gear.IsHammer?-.39f:-.14f,1,-.13f));
            if(reverse)return new BladePose(new Vector3(.265f,-.134f,gear.HasShield?-.097f:.113f),
                new Vector3(.37f,.33f,gear.HasShield?.39f:.93f));
            if(low)return new BladePose(new Vector3(.108f,-.32f,outside),
                new Vector3(.27f,gear.IsHammer?.4f:-.17f,-.87f));
            if(gear.IsHammer)return new BladePose(new Vector3(.089f,.05f,outside),new Vector3(.04f,.71f,-.73f));
            if(gear.IsStaff)return new BladePose(new Vector3(.203f,-.081f,-.16f),new Vector3(.53f,.28f,-.82f));
            return new BladePose(new Vector3(.154f,-.043f,outside),new Vector3(.31f,.53f,-.81f));
        }
        // The same strike may be chambered behind a shield, wound up
        // for a draw, or intercepted halfway through a parry. Keep every
        // variation outside the contact pose used by the collision solver.
        BladePose Approach(Attack a,BladePose load,BladePose hit,bool point,bool linked){
            float outside=a.line==2&&!gear.HasShield?1:-1;
            switch(a.passage){
                case Passage.ShieldPress:
                    return new BladePose(load.grip+new Vector3(-.034f,.04f,-.052f),
                        Vector3.Slerp(load.line,hit.line,.21f));
                case Passage.DrawCut:
                    return new BladePose(load.grip+new Vector3(.021f,a.line==3?-.033f:.046f,
                        outside*(linked?.032f:.068f)),Quaternion.AngleAxis(-outside*9,Vector3.up)*load.line);
                case Passage.LongPoint:
                    if(!point)return load;
                    return new BladePose(load.grip+new Vector3(-.021f,.02f,-.019f),
                        Vector3.Slerp(load.line,hit.line,.44f));
                case Passage.Rush:
                    return BladePose.Between(load,hit,.175f);
                case Passage.Combination:
                    if(a.Chain<2)return load;
                    var shift=new Vector3(-.023f,(a.Chain&1)==0?-.057f:.057f,0);
                    return new BladePose(load.grip+shift,load.line);
                case Passage.StopHit:
                    // Fire a short answer from the last guard. No excursion
                    // to the full overhead chamber in the middle of a bind.
                    return BladePose.Between(load,hit,linked?.26f:.42f);
                default:return load;
            }
        }

        // A parry's strong third crosses the attacking line. Sample the
        // incoming shaft on approach only. Near the beat the attacking
        // point is already tracking this guard, so stop chasing it.
        BladePose Parry(BladePose from,Vector3 chest,bool linked){
            float weight=partner.beat;
            if(weight<.001f||gear.HasShield)return from;
            float sweep=partner.redirect;
            var shift=new Vector3(.064f*weight,.011f*weight,(linked?.043f:.074f)*sweep);
            var incoming=filmOpponent.attack;
            if(incoming!=null&&opponent!=null&&opponent.valid&&opponent.weapon){
                float sample=Ramp(-1,-5,incoming.age-incoming.hit)*weight;
                var tip=root.InverseTransformPoint(opponent.mid+opponentStep);
                float dy=tip.y-chest.y-from.grip.y-from.line.y*.32f;
                shift.y+=Mathf.Clamp(dy*.23f,-.054f,.054f)*sample;
            }
            var swivel=Quaternion.AngleAxis(-sweep*(linked?12:21),Vector3.up);
            return new BladePose(from.grip+shift,swivel*from.line);
        }
        BladePose StrokeAt(Attack a,Vector3 chest,float length,bool linked,out float mix,out Vector3 cutting){
            bool beat=a.key=='a',reach=a.key=='s';
            int line=beat?0:reach?2:Mathf.Max(a.line,0);
            bool high=line==1,reverse=line==2,low=line==3;
            bool knife=length<.38f;
            bool point=!beat&&(!reach||fighter.moves[1]=="Reach")&&(gear.IsSpear||!gear.IsHammer&&
                (gear.IsThrustingSword&&!low||reverse&&(linked||knife||fighter.moves[1]=="Reach"||a.riposte)));
            bool heavy=gear.IsHammer||linked&&!point;
            bool close=a.Chain>1||a.riposte||a.answer||beat;
            float age=linkAge,elapsed=age-a.hit;
            float gather=a.hit*Mathf.Clamp(Direction.gather+(heavy?.045f:point?-.085f:0),.30f,
                heavy&&high?.48f:heavy?.56f:.65f);
            float recover=a.total-a.hit;
            float flight=Mathf.Clamp01(Mathf.InverseLerp(gather,a.hit,age));
            // Shoulder and elbow lead, the edge catches up near impact.
            float drive=Ramp(gather*.81f,a.hit,age);
            float whip=flight*flight*(2.22f-1.22f*flight);
            float release=Ramp(a.total, a.hit+recover*(heavy?.63f:.49f),age);
            mix=Ramp(0,gather,age)*release;
            var load=Chamber(line,point,beat,linked);
#if JADE_HDRP
            if(a.jadeStroke!=0)load=JadeChamber(load,a.jadeStroke);
#endif
            float level=(high?1.55f:low?.69f:1.146f)*filmOpponent.fighter.stature/fighter.stature;
            float raise=Mathf.Clamp((level-chest.y)*(knife?.86f:point?.57f:.42f),-.34f,.185f);
            float extend=beat?.323f:gear.ForwardHand?.29f:
                linked?.44f:point||knife?.54f:.482f;
            var hand=new Vector3(extend,raise,linked?-.037f:gear.HasShield?-.187f:-.111f);
            var aim=new Vector3(length,level-chest.y-raise,.045f-hand.z);
            var impact=new BladePose(hand,aim);
            load=Approach(a,load,impact,point,linked);
            if(close)load=BladePose.Between(load,impact,beat?.13f:.235f);
            var offered=new BladePose(Vector3.Lerp(load.grip,impact.grip,drive),
                Vector3.Slerp(load.line,impact.line,point?Ramp(.03f,.93f,flight):whip));
            float side=reverse?-1:1;
            cutting=point?Vector3.zero:new Vector3(0,high?-1:low?.16f:heavy?-.65f:-.28f,high?.15f:side);
            if(elapsed<=0)return offered;

            // An intercepted edge springs back to the attacking side. A landed
            // cut draws out along the surface. A miss expends its arc beyond
            // the intended line, while a thrust retracts on its own axis.
            bool bound=a.struck>=0&&!a.connected;
            float drain=Ramp(bound?0:.55f,Mathf.Min(recover*.6f,bound?5:heavy?10:7),elapsed);
            Vector3 pull,turn;
            if(bound){
                pull=new Vector3(-.161f,high?-.032f:.077f,-side*.102f);
                turn=new Vector3(-.17f,low?.21f:.42f,-side*(point?.27f:.59f));
            }else if(point){
                pull=new Vector3(-.285f,low?.111f:high?-.134f:-.072f,-.076f);
                turn=new Vector3(0,low?.42f:high?-.22f:.19f,reverse?-.37f:-.09f);
            }else{
                float through=a.connected?.52f:1;
                pull=new Vector3(a.connected||beat?-.171f:-.075f,high?-.23f:low?.112f:-.119f,
                    side*(gear.HasShield?.094f:.212f)*through);
                turn=cutting.normalized*(beat?.44f:through*1.47f)-Vector3.right*(through*.38f);
            }
            if(!bound){
                // Draw away from the torso before crossing the blade
                // back into guard. A quick answer retracts on the line.
                if(a.passage==Passage.DrawCut&&!point){
                    pull.x-=.061f;
                    pull.z+=side*(gear.HasShield?.026f:.06f);
                    turn.y+=low?.22f:-.16f;
                }else if(a.passage==Passage.StopHit||a.passage==Passage.ShieldPress){
                    pull.z*=.56f;
                    turn*=.64f;
                    pull.x-=.031f;
                }else if(a.passage==Passage.LongPoint&&point){
                    pull.y*=.5f;
                    turn*=.51f;
                }
            }
            var finish=new BladePose(hand+pull,AboveGround(impact.line+turn,length,chest.y+hand.y+pull.y));
            return BladePose.Between(impact,finish,drain);
        }

        // A long missed cut runs out along the ground, never into it.
        static Vector3 AboveGround(Vector3 direction,float length,float height){
            var axis=direction.normalized;
            float floor=Mathf.Clamp((.115f-height)/length,-1,0);
            if(axis.y>=floor)return axis;
            var across=new Vector3(axis.x,0,axis.z).normalized;
            return across*Mathf.Sqrt(1-floor*floor)+Vector3.up*floor;
        }

        BladePose GuardLine(){
            int line=filmOpponent.attack?.line??0;
            if(gear.HasShield)return new BladePose(new Vector3(.114f,-.154f,-.289f),
                gear.IsSpear?new Vector3(1,.30f,-.21f):new Vector3(.33f,.97f,-.24f));
            if(gear.IsSpear)return new BladePose(new Vector3(.108f,-.152f,-.183f),
                new Vector3(.74f,line==3?-.36f:line==1?.68f:.45f,.33f));
            // Cross the opponent's line with the strong part of the weapon.
            if(line==3)return new BladePose(new Vector3(.309f,-.235f,-.059f),new Vector3(.35f,-.71f,.61f));
            if(line==1)return new BladePose(new Vector3(.308f,.098f,-.192f),new Vector3(.26f,.39f,.87f));
            return new BladePose(new Vector3(.304f,-.187f,-.16f),new Vector3(.36f,.84f,.5f));
        }
        // Project a proposed grip back onto the arm's reach sphere. Use a
        // common translation for both wrists on a connected handle.
        Vector3 LimitGrip(int joint,Matrix4x4 arm,Matrix4x4 wrist,Vector3 shift){
            Vector3 shoulder=arm.MultiplyPoint3x4(Joint(joint));
            float span=Vector3.Distance(bindPoints[joint],bindPoints[joint+1])+
                Vector3.Distance(bindPoints[joint+1],bindPoints[joint+2]);
            var gap=wrist.MultiplyPoint3x4(Joint(joint+2))+shift-shoulder;
            return shift+(Vector3.ClampMagnitude(gap,span+.021f)-gap)*filmWeaponMix;
        }
        void GuideFilmStroke(bool linked,float dt){
            if(filmOpponent==null||sourcePose||fighter.unarmed||clip==7||clip==11){
                filmWeaponMix=0;
                return;
            }
            var chest=upper.MultiplyPoint3x4((Joint(12)+Joint(6))*.5f);
            Vector3 edge=gear.MainTip;
            bool attacking=BladeAttack(filmStrike);
            float mix=filmCover;
            Vector3 cutting=Vector3.zero;
            var route=attacking?StrokeAt(filmStrike,chest,edge.magnitude,linked,out mix,out cutting):Parry(GuardLine(),chest,linked);
            if(!attacking&&filmStrike==null)mix=Mathf.Max(mix,partner.beat);
            // Ease out a broken attack instead of snapping to the interrupted
            // donor clip. The same blend is used by expansion spear carriers.
            if(mix<filmWeaponMix-dt*11){
                mix=filmWeaponMix-dt*11;
                route=new BladePose(heldGrip,heldLine);
            }
            // A changing threat can replace a low block with a rising
            // cross, or turn that block straight into an answering cut.
            // Slew the hand and blade together until the strike takes over.
            if(filmWeaponMix>.001f&&mix>.001f){
                float lockOn=attacking?Ramp(.36f,.82f,linkAge/Mathf.Max(1,filmStrike.hit)):0;
                float turn=linked?10:14;
                var carry=new BladePose(Vector3.MoveTowards(heldGrip,route.grip,dt*3.8f),
                    Vector3.RotateTowards(heldLine,route.line,dt*turn,0));
                route=BladePose.Between(carry,route,lockOn);
            }
            filmWeaponMix=mix;
            if(mix<=.0001f)return;
            heldGrip=route.grip;heldLine=route.line;
            var tool=rightHand*pose[bones+(pose[bones+2].m13>.01f?2:1)];
            Vector3 pivot=tool.GetColumn(3);
            Quaternion socket=Orientation(tool);
            var from=(socket*edge).normalized;
            var goal=chest+route.grip;
            var line=route.line;
            // Meet the actual guard or body surface at the beat. A target
            // inside full extension takes bend out of the stroke at the elbow,
            // never by scaling the prop or detaching a hand from its socket.
            float contact=attacking?stopWeight*stopWeight:0;
            if(contact>0){
                var delta=filmStop-goal;
                delta.x=Mathf.Max(.05f,delta.x);
                var direction=delta.normalized;
                var close=filmStop-direction*edge.magnitude;
                close.x=Mathf.Max(chest.x+(gear.IsSpear?.015f:.128f),close.x);
                goal+=Vector3.ClampMagnitude(close-goal,.30f)*contact;
                line=Vector3.Slerp(line,direction,contact);
            }
            if(gear.IsSpear){
                // Draw a crowded haft outside the head and shield rim. The
                // rear of the shaft stays on the weapon side of the chest.
                float side=gear.ForwardHand?.143f:gear.HasShield?.267f:.224f;
                goal.z=Mathf.Min(goal.z,chest.z-side);
                if(contact>0){
                    var at=filmStop-goal;
                    at.x=Mathf.Max(.15f,at.x);
                    line=Vector3.Slerp(line,at.normalized,contact);
                }
                line.z=Mathf.Max(line.z,-.14f);
            }
            line=AboveGround(line,edge.magnitude,goal.y);
            var swing=Quaternion.FromToRotation(from,line);
            if(cutting.sqrMagnitude>.01f){
                // Roll the sharpened edge into the cutting plane within the
                // available wrist turn. The tip stays fixed under this change.
                var bevel=Vector3.ProjectOnPlane(swing*(socket*Vector3.back),line);
                var across=Vector3.ProjectOnPlane(cutting,line);
                float roll=Vector3.SignedAngle(bevel,across,line);
                swing=Quaternion.AngleAxis(Mathf.Clamp(roll,-34,34)*Ramp(178,135,Mathf.Abs(roll)),line)*swing;
            }
            var rotation=Quaternion.Slerp(Quaternion.identity,swing,mix);
            var around=Around(pivot,rotation,Vector3.zero);
            var shift=(goal-pivot)*mix;
            if(linked){
                shift=LimitGrip(12,rightArm,around*rightHand,shift);
                shift=LimitGrip(6,leftArm,around*leftHand,shift);
            }
            shift=LimitGrip(12,rightArm,around*rightHand,shift);
            var correction=Matrix4x4.Translate(shift)*around;
            rightHand=correction*rightHand;
            if(linked)leftHand=correction*leftHand;
        }
    }
}
