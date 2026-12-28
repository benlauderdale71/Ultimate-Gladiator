using UnityEngine;

namespace Gladiators {
    internal sealed partial class FighterView {
        // The move book's stroke is shared by the move list, CPU and live
        // inputs. Slot numbers select variations within a fighter's syllabus.
        // No move names, display strings or imported clip IDs drive this layer.
        int linkBeat;
        bool enteredHold;
        bool BeltFight=>fighter.number==51;
        bool ShoulderPost(CombatMove m)=>m.stroke=="ram"||m.stroke=="frame";
        bool HandTie(CombatMove m)=>m.stroke=="grip"||m.impact==ImpactKind.Throw||
            m.impact==ImpactKind.Lock||m.defense==GuardKind.Clinch&&m.lower;
        bool PalmDrive(CombatMove m)=>m.stroke=="palm"||m.stroke=="frame"||m.stroke=="check"||
            BeltFight&&(m.stroke=="lift"||m.stroke=="beat"||m.stroke=="ram"||m.stroke=="hook");
        bool LeadingHand(CombatMove m){
            if(lostWeapon && gear!=null&&gear.HasShield)return false;
            if(BeltFight){
                // Tsuppari changes hands while both feet stay under the hips.
                if(m.slot==40||m.slot==41||m.slot==5)return false;
                if(m.slot==0||m.slot==4||m.slot==20)return true;
            }
            if(fighter.number==58 && (m.slot==9||m.slot==17||m.slot==44))return true;
            return m.pose==4;
        }

        // Within each side of a protected hit, load the stance first, let
        // the elbow lead the hand, then recover the tool to the guard. Values
        // are local millimetres. Two-hand ownership remains with the rig.
        void StrokeArc(ref BodyTake b,CombatMove m,float u,float gain,float sign,bool entering,int link){
            if(!m.ranged&&(fighter.number==77||fighter.number==97))
                CounterEntry(ref b,fighter.number,u,gain*(link>0?.60f:1),sign,entering);
            float cadence=Mathf.Clamp((balance.cadence-1)*.24f,-.06f,.06f);
            float pivot=(entering?.46f:.38f)-cadence+(m.hit-11)*.005f;
            if(entering&&link>0)pivot-=.07f;
            float baseBeat=gain*WeightCurve(u,pivot-.11f);
            float arm=gain*WeightCurve(u,pivot+.012f);
            float follow=gain*WeightCurve(u,pivot+.148f);
            float across=(m.yaw<0?-1:1)*sign;
            float way=entering?1:-1;
            float draw=0,lift=0,side=0,guard=0,post=0,kneel=0,twist=0;
            switch(m.stroke){
                case "board":case "rim":
                    // Raise the shield from the elbow with the weapon withdrawn.
                    draw=-16;lift=m.stroke=="rim"?22:6;guard=27;post=21;kneel=8;twist=3;break;
                case "point":case "stop":case "lunge":case "rise":case "low":
                    draw=m.stroke=="lunge"?-29:-17;lift=m.stroke=="rise"?-19:m.stroke=="low"?13:0;
                    twist=balance.form==GuardForm.Point?4:1.8f;
                    guard=balance.form==GuardForm.Pike?10:-12;side=5;post=12;kneel=m.step>0?11:4;break;
                case "chop":case "pound":
                    draw=-19;lift=32;side=12;twist=4;guard=-12;post=6;kneel=entering?4:15;break;
                case "haft":case "lever":case "butt":
                    draw=10;lift=-9;side=-23;guard=13;post=12;twist=-3;kneel=9;break;
                case "cut":case "swing":case "back":case "rake":case "draw":case "carve":case "lowbar":
                    draw=m.stroke=="draw"?16:-14;
                    lift=m.stroke=="carve"?-25:m.stroke=="lowbar"||m.stroke=="rake"?18:9;
                    side=balance.form==GuardForm.Sabre?32:balance.form==GuardForm.Longsword?14:23;
                    guard=13;post=-6;twist=4.3f;kneel=7;break;
                case "release":
                    // Recoil follows release, with less arc for a braced rifle.
                    draw=m.impact==ImpactKind.Shot?7:-17;lift=m.impact==ImpactKind.Shot?-6:19;
                    post=7;kneel=m.step<0?7:3;twist=m.impact==ImpactKind.Shot?1:3;break;
                case "drag":case "turn":case "drop":case "bind":case "hold":case "grip":case "neck":case "pin":
                    draw=14;guard=15;post=m.stroke=="drag"?20:11;kneel=m.stroke=="drop"?18:11;
                    lift=m.stroke=="drag"?19:-12;side=14;twist=m.stroke=="turn"?5.7f:2.7f;break;
                case "strip":
                    // The grip solver already owns the release trajectory.
                    return;
                default:
                    if(m.lower){
                        bool arc=m.legPath==LegPath.HighRound||m.legPath==LegPath.Crescent;
                        draw=arc?22:-10;guard=arc?-16:12;side=arc?26:12;
                        twist=arc?5:2;lift=arc?16:5;post=9;kneel=m.impact==ImpactKind.Sweep?9:4;
                    }else{
                        draw=ShoulderPost(m)?10:-13;post=ShoulderPost(m)?14:-8;
                        lift=m.stroke=="lift"?-28:12;side=m.stroke=="hook"?32:7;
                        twist=m.stroke=="cross"?4:2;kneel=BeltFight?16:6;guard=11;
                    }
                    break;
            }
            float stance=Mathf.Clamp(.68f+balance.step*.78f,.85f,1.13f);
            float swing=Mathf.Clamp(.71f+balance.blade*.011f,.74f,1.21f);
            // A linked strike starts inside the previous guard. Shorten the
            // backswing, keep the hips moving, and let the third beat settle.
            float backswing=entering&&link>0?.49f:1;
            float carry=entering&&link>0?link==1?14:19:0;
            float mass=balance.form==GuardForm.Wall||BeltFight?1.2f:1;
            var tool=new Vector3(draw*stance,lift,side*across*swing)*(.001f*way*backswing);
            var cover=new Vector3(guard,post,-.43f*side*across)*.001f;
            b.root+=new Vector3(carry+post*way*.5f,-kneel*mass,.22f*side*across)*(.001f*baseBeat);
            b.hip+=twist*across*baseBeat*way*.56f;
            b.shoulder+=twist*across*arm*way*swing;
            b.chest+=new Vector3(carry*.6f,-kneel*.35f,-.38f*side*across)*(.001f*arm);
            b.elbow+=tool*(arm*.65f);
            b.offElbow+=cover*(arm*.54f);
            // Roll off at the outer edge of the hand displacement budget.
            b.weapon+=tool*(follow*Ramp(.198f,.144f,b.weapon.magnitude));
            b.guard+=cover*(baseBeat*Ramp(.198f,.152f,b.guard.magnitude));
        }

        // The two late counters otherwise share nearly the same guard.
        // Keep the SAS movement narrow and recover behind the lead elbow.
        // SOG gathers lower, rolls across the ribs, then returns on an arc.
        // This layer vanishes before contact and during rifle handling.
        static void CounterEntry(ref BodyTake pose,int id,float u,float weight,float sign,bool entering){
            if(u<=0||u>=1||weight<=0)return;
            bool narrow=id==77;
            float load=weight*WeightCurve(u,entering?(narrow?.33f:.44f):.35f);
            float arm=weight*WeightCurve(u,entering?(narrow?.57f:.63f):narrow?.32f:.56f);
            float cover=weight*WeightCurve(u,entering?.40f:narrow?.58f:.46f);
            float phase=entering?1:-1;
            if(narrow){
                pose.chest+=new Vector3(-.009f,-.003f,.008f*sign)*load;
                pose.guard+=new Vector3(.018f,.015f,-.006f*sign)*cover;
                pose.elbow+=new Vector3(-.011f,.002f,-.014f*sign)*arm;
                pose.shoulder-=sign*phase*2.1f*arm;
            }else{
                pose.root.y-=.012f*load;
                pose.chest+=new Vector3(.006f,-.007f,-.014f*sign)*load;
                pose.guard+=new Vector3(-.009f,.006f,.012f*sign)*cover;
                pose.elbow+=new Vector3(.005f,-.008f,.019f*sign)*arm;
                pose.shoulder+=sign*phase*3.2f*arm;
                pose.hip+=sign*phase*2.4f*load;
            }
        }

        // Route the hands through the command's actual entry. These are
        // guide offsets in millimetres, disappearing at contact. A low entry
        // drops the working palm while the other protects the temple. A
        // repeated attack carries the previous limb back into its guard.
        static Vector3 ChamberHand(int entry,float sign,bool working){
            Vector3 p;
            switch(entry){
                case 1: p=new Vector3(-22,-48,-9);break; // sink and step
                case 2: p=new Vector3(24,-9,42);break;  // yield and circle
                case 3: p=new Vector3(32,-36,10);break; // step and lower
                case 4: p=new Vector3(-18,28,29);break; // draw to a cover
                case 5: p=new Vector3(-35,8,-27);break; // reverse off the rear foot
                case 6: p=new Vector3(37,7,-18);break;  // touch and withdraw
                case 7: p=new Vector3(-53,-26,4);break; // load a rush
                case 8: p=new Vector3(19,38,2);break;   // keep the frame on retreat
                case 9: p=new Vector3(13,-72,25);break; // level change
                case 10:p=new Vector3(31,15,27);break;  // collect the lead
                case 11:p=new Vector3(-20,45,-10);break;
                case 12:p=new Vector3(-8,-24,48);break;
                case 13:p=new Vector3(23,-8,-51);break;
                default:return Vector3.zero;
            }
            if(!working)p=new Vector3(-.63f*p.x,-.73f*p.y,-.7f*p.z);
            p.z*=sign;
            return p*.001f;
        }

        // Shoulder-relative targets. The working arm arcs out and returns
        // on a different track. The covering arm guards or takes a second
        // hold. Mark tracking is strongest on contact and stays reach-limited.
        Vector3 BareDelivery(CombatMove m,bool lead,Vector3 shoulder,float length,Vector3 sample){
            float t=moveTime,sign=lead?1:-1;
            bool wrestling=balance.form==GuardForm.Wrestler;
            bool tie=HandTie(m);
            bool sumo=BeltFight;
            bool doublePalm=sumo&&(m.slot==29||m.slot==52)||fighter.number==49&&m.slot==40;
            bool shoulderPost=ShoulderPost(m);
            bool both=doublePalm||tie||sumo&&shoulderPost;
            bool active=both||!m.lower&&lead==LeadingHand(m);
            bool heavy=shoulderPost||sumo&&m.slot==29;
            bool highCover=balance.form==GuardForm.Boxer||fighter.number==50;
            bool alternating=sumo&&m.slot==40;
            // Do not compound the donor's windup and an eased extension.
            // One eased transfer moves the hand the full distance to impact.
            float attack=Ramp(0,both&&lead?.919f:1,t);
            float leave=Ramp(1,tie?1.96f:heavy?1.94f:1.85f,t);
            float extend=attack*(1-leave);
            float wind=4*attack*(1-attack);
            float returning=4*leave*(1-leave);
            var route=ChamberHand(m.slot/4,sign,active);
            float tempo=Mathf.Clamp01((m.hit-4)*.19f);
            float lane=(linkBeat>0?.66f:1)*(.52f+.48f*tempo);
            var rejoin=new Vector3(-route.x*.36f,route.y*.51f,-route.z*.67f);
            var entry=route*(wind*lane)+rejoin*returning;
            float effort=Mathf.Clamp01((m.push-12)/36f);
            float roll=Bell(t,.94f,1.35f,1.42f,1.86f);
            float chestHeight=highCover?.129f:wrestling?-.085f:.047f;
            var cover=new Vector3(lead?.236f:.167f,chestHeight,-sign*(highCover?.055f:.033f));
            if(sumo)cover=new Vector3(lead?.34f:.307f,-.114f,-sign*.056f);
            if(fighter.number==49||fighter.number==53)cover=lead?
                new Vector3(.251f,.07f,-.051f):new Vector3(.104f,-.167f,.024f);
            if(fighter.number==55)cover=new Vector3(.165f,.119f,-sign*.096f);
            if(!active){
                // Push with one hand as the other strips back to the ribs.
                if(alternating||sumo&&m.stroke=="palm"){
                    cover.x+=.118f*wind-.052f*extend+.094f*returning;
                    cover.y+=.075f*wind-.035f*extend;
                }else if(m.lower&&!highCover&&!sumo){
                    float balanceArm=(m.leg==1)==lead?1:-1;
                    cover+=new Vector3(.057f*balanceArm,-.077f,.091f*sign)*extend;
                }else if(!wrestling)cover+=new Vector3(-.032f,.035f,-sign*.028f)*extend;
                return Vector3.ClampMagnitude(Vector3.Lerp(sample,cover,extend*(sumo?.94f:.72f))+entry,length);
            }

            float height=m.line==1?.11f:m.line==3?-.27f:-.067f;
            float spread=-sign*.096f;
            float extension=.975f;
            float lateral=0,level=0,draw=0;
            switch(m.stroke){
                case "hook":
                    // Carry the elbow around the outside. The glove cuts in.
                    extension=sumo?.89f:.78f;spread=-sign*.164f;
                    lateral=sign*(.164f*wind-.084f*returning);
                    level=.041f*wind;break;
                case "body":
                    extension=.89f;height=-.185f;lateral=sign*.109f*wind;
                    level=-.083f*wind;break;
                case "lift":
                    extension=.84f;height=.136f;level=-.187f*wind+.053f*returning;
                    draw=-.047f*wind;break;
                case "elbow":
                    extension=.49f;spread=-sign*.168f;level=.049f*wind;
                    lateral=sign*.135f*wind;break;
                case "ram":
                    extension=sumo?.82f:.65f;height=sumo&&m.slot==13?-.203f:-.126f;
                    spread=-sign*.056f;break;
                case "beat":
                    lateral=sign*(.13f*wind-.072f*returning);
                    level=.12f*wind-.077f*returning;extension=.83f;break;
                case "cross":
                    spread=-sign*.161f;draw=-.052f*wind;break;
                case "frame":case "check":
                    extension=m.stroke=="frame"?.92f:.83f;spread=-sign*.06f;break;
                case "palm":
                    height=sumo?(m.slot==4?.091f:m.slot==52?-.118f:-.052f):-.046f;
                    level=-(m.slot==4?.162f:.079f)*wind-.037f*returning;
                    extension=doublePalm?.96f:.985f;break;
            }
            if(tie){
                // Under- and over-arm engagements straddle different levels.
                bool over=sumo&&(m.slot==44||m.slot==45||m.slot==25);
                bool low=m.stroke=="drop"||m.stroke=="pin"||m.slot==36;
                float separation=over?.105f:low?.041f:.068f;
                height=(low?-.31f:m.stroke=="neck"?.08f:sumo?-.232f:-.111f)+
                    sign*(over?-separation:separation);
                if(m.stroke=="drag")height=.047f-.215f*roll+sign*.033f;
                if(m.stroke=="turn"||m.legPath==LegPath.Hook){
                    float direction=over?-1:1;
                    lateral+=direction*.123f*roll;
                    level+=sign*direction*.086f*roll;
                }
                if(m.stroke=="hold"){
                    // An overhook draws up toward the shoulder. An arm bar
                    // draws one wrist back and keeps the far elbow extended.
                    bool shoulderHold=m.slot==45;
                    height+=shoulderHold?.118f:.022f;
                    level+=sign*(shoulderHold?.084f:-.067f)*roll;
                    draw-=(lead?.093f:-.042f)*roll;
                    lateral-=sign*.053f*roll;
                }
                if(sumo&&m.stroke=="drop")level+=.189f*roll;
                spread=-sign*(sumo?.097f:.078f);
                draw-=(m.stroke=="drag"?.182f:.103f)*roll;
                extension=m.lower?.84f:.937f;
            }
            var palm=new Vector3(length*extension,height+.0027f*m.pitch,spread+.001f*m.side);
            if(filmOpponent!=null&&insideWeight>0&&!m.lower){
                var contact=insideMark-shoulder;
                contact.x=Mathf.Max(.11f,contact.x-(tie?.058f:.082f));
                if(both)contact.z+=sign*(sumo?.134f:.096f);
                if(tie)contact.y=Mathf.Lerp(contact.y,height,.69f);
                contact.x=Mathf.Min(contact.x,length*extension);
                palm=Vector3.Lerp(palm,contact,insideWeight*(m.stroke=="elbow"?.4f:.91f));
            }
            var anchor=Vector3.Lerp(sample,cover,.54f*wind+.70f*returning);
            var pose=Vector3.Lerp(anchor,Vector3.ClampMagnitude(palm,length),extend);
            pose+=entry+new Vector3(draw,level,lateral)*(.5f+.5f*tempo);
            if(sumo&&heavy)pose.x+=.014f*effort*roll;
            return Vector3.Lerp(sample,Vector3.ClampMagnitude(pose,length),sumo?.98f:tie?.96f:.90f);
        }

        // An extended guard occupies space in front of the torso. A flat
        // chest stop alone lets the checking wrist disappear into a sleeve,
        // even when the fingers stop short of the chest. Begin wrapping the
        // elbow before the hand reaches it and retain the lower belt track.
        void SumoGuardPass(ref Vector3 wrist,Vector3 shoulder,float sign,float drop,float chest){
            var m=currentMove;
            float gap=palmDistance-chest-wrist.x;
            float overlap=Ramp(.52f,.25f,gap)*(1-drop);
            if(overlap<=0)return;
            bool hold=m!=null&&HandTie(m);
            bool over=hold&&(m.slot==44||m.slot==45||m.slot==25)&&sign<0;
            bool pushing=m!=null&&!m.lower&&PalmDrive(m)&&
                (LeadingHand(m)==(sign>0)||ShoulderPost(m)||m.slot==29||m.slot==52);
            // The shoulder tracks in and out with the trunk. The sleeve is
            // opposite the fighter centreline, independent of that turn.
            float width=palmPartner==51?.382f:palmPartner==49?.318f:.307f;
            float clear=Ramp(-.30f,-.119f,wrist.y-shoulder.y);
            float lane=Mathf.Lerp(.226f,width,clear);
            float load=overlap*(m==null?.43f:.43f+.57f*moveLoad);
            wrist.z+=sign*Mathf.Max(0,lane-sign*wrist.z)*load;
            if(over||pushing){
                // Come over a forearm on the high grip, or show the heel
                // of the palm on a push. Keep the low charge at belt level.
                float lift=over?.096f:m.stroke=="ram"?.035f:.069f;
                wrist.y+=lift*overlap*moveLoad*clear;
            }
        }

        // The wrist is only the root of an open hand. Reserve the remaining
        // length of the fingers and the other fighter's chest in front of the
        // wrist. Work in fighter space so a lunge advances the shoulder but
        // cannot carry the hand through a stationary opponent. The shoulder
        // and elbow can continue to load once the palm has arrived.
        float CheckPalm(ref Vector3 point,Vector3 shoulder,float sign,float drop){
            if(palmDistance<=0||palmDistance>1.7f||currentMove?.impact==ImpactKind.Disarm)return 0;
            bool heavy=BeltFight;
            bool hold=currentMove!=null&&HandTie(currentMove);
            float chest=palmPartner==51?.302f:palmPartner==49?.164f:.181f;
            if(heavy)SumoGuardPass(ref point,shoulder,sign,drop,chest);
            float fingers=heavy?(hold?.143f:.195f):hold?.086f:palmPartner==51?.156f:.114f;
            float face=palmDistance-chest-fingers;
            // The measured simulation mark may be nearer than the root
            // estimate when the other fighter leans into a push.
            if(filmOpponent!=null&&insideWeight>0&&!hold&&currentMove!=null&&!currentMove.lower)
                face=Mathf.Min(face,Mathf.Lerp(face,insideMark.x-fingers,insideWeight));
            face=Mathf.Max(shoulder.x+(heavy?.177f:.132f),face);
            float excess=point.x-face;
            if(excess<=-.048f)return 0;
            // Ease the approach over the last 48 mm on either side of
            // contact. Unlike a one-frame pushback, velocity tends to zero.
            float s=excess+.048f;
            float back=(excess>=.048f?excess:s*s/.192f)*(1-drop);
            point.x-=back;
            float turn=Ramp(0,.128f,back);
            // When crowded, use the outside lane so the bent elbow isn't
            // forced into the other forearm or the fighter's own chest.
            float spread=(heavy?.203f:.119f)+Mathf.Min(.122f,back*.53f);
            point.z+=sign*Mathf.Max(0,spread-point.z*sign)*turn;
            if(heavy&&!hold)point.y+=.052f*turn;
            else if(palmPartner==51&&!hold)point.y-=.043f*turn;
            return turn;
        }

        // Joint rotations are applied after the two-link reach solve. A
        // palm press opens the digits as the wrist turns. A hold closes once
        // the checking hand has arrived and opens before the arms withdraw.
        float PressHand(CombatMove m,bool lead){
            if(m==null||m.impact==ImpactKind.Disarm||HandTie(m))return 0;
            if(!PalmDrive(m))return 0;
            float work=lead==LeadingHand(m)||BeltFight&&(m.slot==29||m.slot==52||ShoulderPost(m))?1:.36f;
            return work*Bell(moveTime,.09f,.78f,1.15f,1.79f);
        }
        float TieHand(CombatMove m,bool lead){
            if(m==null||!HandTie(m))return 0;
            bool high=m.slot==44||m.slot==45;
            bool first=lead!=high;
            float reach=Ramp(first?.56f:.69f,first?.94f:1.065f,moveTime);
            float release=Ramp(enteredHold?1.86f:1.61f,enteredHold?1.42f:1.22f,moveTime);
            return reach*release;
        }

        // Let the trailing heel rise as the hip passes the ankle. The foot
        // and toes share one rigid transform on this scan. Rotate about the
        // end of the loaded sole, not its ankle, to keep the toes planted.
        // Distances are measured along each foot's fitted longitudinal axis.
        static void RollRikishiFoot(int side,Vector3 hip,Vector3 toeLine,float height,
                          float support,float compression,float press,ref Vector3 ankle,ref Quaternion facing){
            if(support<=0)return;
            var forward=facing*toeLine;
            var horizontal=Vector3.ProjectOnPlane(forward,Vector3.up).normalized;
            if(horizontal.sqrMagnitude<.95f)return;
            float drive=Ramp(.065f,.31f,Vector3.Dot(hip-ankle,horizontal));
            // A crouching drive can load a long rear shin without
            // shortening the hip-to-ankle line. Include its inclination.
            float slope=Mathf.Atan2(Vector3.Dot(hip-ankle,horizontal),
                Mathf.Max(.1f,hip.y-ankle.y))*Mathf.Rad2Deg;
            float heel=Mathf.Clamp((slope-10f)*.68f,0,17);
            float desired=drive*Mathf.Min(27f,heel+13f*compression+(10f-6f*compression)*press);
            float pitch=Mathf.Asin(Mathf.Clamp(-forward.y,-1,1))*Mathf.Rad2Deg;
            float angle=support*Mathf.Max(0,desired-Mathf.Max(0,pitch));
            if(angle<.001f)return;
            var pivot=toeLine*(side==0?.2664f:.2708f)-Vector3.up*height;
            var tipped=Quaternion.AngleAxis(-angle,Vector3.Cross(horizontal,Vector3.up))*facing;
            ankle+=facing*pivot-tipped*pivot;
            facing=tipped;
        }

        // Sumo-style foot checks stay low. The foot can slide into a block
        // or stop beside the ankle before a heel draws back. The other foot
        // keeps the planner's anchor and only swivels on the ball.
        void WrestlingStep(Vector3 hip,float sign,float length,float heel,
                            ref Vector3 knee,ref Vector3 foot,ref Vector3 toe){
            var m=currentMove;
            bool block=m.legPath==LegPath.ShinBlock;
            bool turn=m.legPath==LegPath.Pivot;
            bool hook=m.legPath==LegPath.Hook||m.legPath==LegPath.Reap;
            float t=moveTime;
            float arc=Ramp(.45f,1.23f,t);
            float open=Ramp(.76f,1.49f,t);
            float rise=Bell(t,.07f,.54f,.65f,1.03f);
            float settle=Bell(t,1.01f,1.34f,1.49f,1.92f);
            float forward=block?.228f:turn?.135f:m.legPath==LegPath.Trip?.365f:hook?.436f:.413f;
            float later=block?.102f:turn?.118f:.022f;
            if(hook){forward-=.13f*open;later+=.119f-.196f*arc;}
            if(turn){forward-=.194f*arc;later+=.096f*arc;}
            if(m.legPath==LegPath.Sweep)later+=.142f-.28f*arc;
            if(m.slot==30||m.slot==31)forward+=.064f;
            if(m.slot==14)forward+=.052f;
            if(m.slot==50)later-=.067f;
            // Reach around the far ankle then hook it inward. Move the hip
            // with the foot to keep the shin low through contact.
            if(m.slot==39||m.slot==2){
                float enter=Bell(t,.26f,.9f,1.08f,1.71f);
                if(m.slot==39){
                    forward+=.154f*enter;
                    later+=enter*(.165f-.295f*Ramp(.84f,1.37f,t));
                    forward-=.092f*settle;
                }else forward+=.122f*enter;
            }
            float clearance=(block?.017f:.033f)+(block?.039f:.067f)*rise+.044f*settle;
            if(m.slot==14)clearance+=.113f*moveLoad;
            if(turn)clearance*=.41f;
            var target=new Vector3(forward*length,heel+clearance-hip.y,sign*later*length);
            foot=hip+Vector3.ClampMagnitude(target,.977f*length);
            knee=hip+new Vector3(.417f,-.235f+rise*.053f,sign*(later*.57f+.097f))*length;
            toe=new Vector3(1,(hook?-.163f:.063f)*rise,sign*((turn?.38f:.216f)+later*.38f)).normalized;
        }

        void WrestlingPosture(CombatMove m,ref Vector3 pelvis,ref Quaternion facing,Vector3 up){
            if(!BeltFight)return;
            float t=moveTime;
            float coil=Bell(t,.015f,.44f,.50f,.96f);
            float drive=Bell(t,.32f,.985f,1.13f,1.86f);
            float pull=Bell(t,.87f,1.34f,1.47f,1.95f);
            bool throwTurn=m.stroke=="turn"||m.legPath==LegPath.Hook||m.legPath==LegPath.Reap;
            bool charging=m.stroke=="ram"||m.slot==29;
            float side=m.slot==25||m.slot==45||m.slot==39?-1:1;
            float forward=charging?.061f:m.stroke=="drag"?.016f:m.lower?.011f:.026f;
            float transfer=throwTurn?.028f:charging?.006f:.019f;
            float yaw=throwTurn?side*(14*pull-6*coil):charging?1.5f*drive:(LeadingHand(m)?-1:1)*(5*drive-2*pull);
            float low=(charging?.045f:.026f)*coil+(m.stroke=="drop"?.048f:.022f)*drive;
            if(m.stroke=="drop")low-=.046f*pull;
            if(m.slot==39){
                forward+=.075f;
                low+=.056f*drive;
                yaw+=side*(8*drive-13*pull);
            }
            if(m.slot==2){forward+=.042f;low+=.026f*drive;}
            float retreat=m.stroke=="drag"?.084f:m.step<0?.032f:0;
            float bank=m.lower?(m.leg==1?1:-1):side;
            pelvis+=new Vector3(forward*drive-.014f*coil-retreat*pull,-low,bank*transfer*(drive-.5f*pull));
            facing=Quaternion.AngleAxis(yaw,up)*facing;
        }
    }
}
