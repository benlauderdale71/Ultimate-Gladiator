using UnityEngine;

namespace Gladiators
{
    internal sealed partial class FighterView
    {
        // Distances in metres, angles in degrees. The fighter faces local +X.
        // Each entry sets stance depth, lateral weight transfer, shoulder turn,
        // weapon lift on the load, and how far the arm carries through.
        readonly struct Style {
            internal readonly float crouch,travel,turn,lift,finish;
            internal Style(float c,float x,float t,float l,float f){
                crouch=c*.001f;travel=x*.001f;turn=t;lift=l;finish=f;
            }
        }
        static readonly Style[] styles={
            new Style(52, 65,12,  8, 5), // Spartan
            new Style(66, 79,17, 15,14), // Samurai
            new Style(70, 54, 7,  2, 3), // SEAL
            new Style(48, 64,14, 20,18), // Viking
            new Style(54, 73,16, 13,12), // Mongol
            new Style(40, 60,12, 14,12), // Crusader
            new Style(65, 74,13,  6, 8), // Legionary
            new Style(77, 83,17,  8, 7), // Zulu
            new Style(41, 74,17, 12,15), // Rajput
            new Style(49, 83,12,  7, 6), // Immortal
            new Style(72, 73,16, 21,16), // Jaguar
            new Style(68, 85,16, 12,12), // Maori
            new Style(43, 68,16, 12,15), // Mamluk
            new Style(46, 61,14, 15,13), // Highlander
            new Style(58, 78,18, 17,16), // Ming
            new Style(48, 71,15, 10,12), // Janissary
            new Style(61,100,12,  4, 4), // Musketeer
            new Style(63, 78,12,  7, 5), // Nubian
            new Style(65, 79,16,  9,11), // Onna
            new Style(76, 85,19, 14,17)  // Agojie
        };
        // Per-rig shoulder and wrist pitch offsets at the recorded D contact.
        // Blend the calibrated correction across the stroke, never steer the
        // edge toward a moving point each frame (that stalls a downward cut).
        static readonly Vector2[] cutAngles={
            new Vector2(0.45f,0.64f), // SPARTAN
            new Vector2(0.87f,0.42f), // SAMURAI
            new Vector2(0f,0f), // NAVY SEAL
            new Vector2(17.86f,17f), // VIKING
            new Vector2(0f,0f), // MONGOL WARRIOR
            new Vector2(12.05f,5.34f), // CRUSADER
            new Vector2(7.06f,0.7f), // ROMAN LEGIONARY
            new Vector2(5.17f,2.57f), // ZULU WARRIOR
            new Vector2(-1.55f,-0.64f), // RAJPUT
            new Vector2(-1.75f,-1f), // PERSIAN IMMORTAL
            new Vector2(1.74f,1.21f), // AZTEC JAGUAR
            new Vector2(1.39f,2.56f), // MĀORI WARRIOR
            new Vector2(-11.32f,-8.51f), // MAMLUK
            new Vector2(12.69f,7.5f), // HIGHLANDER
            new Vector2(-11.05f,-7.63f), // MING GUARD
            new Vector2(-5.45f,-3.9f), // JANISSARY
            new Vector2(-1.96f,-0.98f), // MUSKETEER
            new Vector2(0f,0f), // NUBIAN SPEARMAN
            new Vector2(-4.32f,-2.95f), // ONNA-BUGEISHA
            new Vector2(7.41f,4.6f), // AGOJIE
        };
        Vector2 pitchOffset;
        int[] landmarks;
        Vector3[] bindPoints;
        internal void UseLandmarks(int[] indices,Vector3[] positions){
            if(bindPoints!=null)return;
            landmarks=indices;bindPoints=positions;
            FitLowerBody();FitPattern();
            for(int i=0;i<rest.Length;i++)articulation[i]=Anatomy(rest[i]);
        }
        Vector3 Joint(int index)=>pose[landmarks[index]].MultiplyPoint3x4(bindPoints[index]);
        // Never mix an incoming track into the old grip with a component-wise
        // matrix blend. At 180 degrees that blend can collapse both basis axes.
        static bool IndependentAxes(Vector3 a,Vector3 b){
            float aa=a.sqrMagnitude,bb=b.sqrMagnitude;
            return aa>1e-8f&&bb>1e-8f&&Vector3.Cross(a,b).sqrMagnitude>1e-6f*aa*bb;
        }
        static Quaternion Orientation(Matrix4x4 m)=>Orientation(m,Quaternion.identity);
        static Quaternion Orientation(Matrix4x4 m,Quaternion fallback){
            Vector3 right=m.GetColumn(0),up=m.GetColumn(1),forward=m.GetColumn(2);
            // Keep the original up/forward frame whenever it is usable. If
            // authored/interpolated axes collapse, a surviving orthogonal pair
            // can still establish local handedness without a world-space snap.
            if(IndependentAxes(up,forward))return Quaternion.LookRotation(forward,up);
            if(IndependentAxes(right,up))return Quaternion.LookRotation(Vector3.Cross(right.normalized,up.normalized),up);
            if(IndependentAxes(forward,right))return Quaternion.LookRotation(forward,Vector3.Cross(forward.normalized,right.normalized));
            // One surviving axis cannot determine roll: carry the known
            // neighbouring joint/socket rotation rather than inventing one.
            return Quaternion.Dot(fallback,fallback)>.9f?fallback:Quaternion.identity;
        }
        Vector3 shift;
        float waist,turn,look,armArc,offArc,aim,carve,shoulderRoll;
        float bodyHit,legHit,impactAge,impactScale;
        internal bool FoldOnHit=>bodyHit>0||legHit>0;
        float stanceTime,blendIn;
        internal float stridePhase;
        float driveState,driveVelocity,rotationState,rotationVelocity;
        // An exact critically damped response to the current pose target.
        // The support leg takes weight before the shoulders turn through.
        static float Settle(ref float value,ref float velocity,float target,float omega,float dt){
            if(dt<=0)return value;
            float delta=value-target,rate=velocity+omega*delta,decay=Mathf.Exp(-omega*dt);
            value=target+(delta+rate*dt)*decay;
            velocity=(velocity-omega*rate*dt)*decay;
            return value;
        }
        float stepBack,stepIn,cutLow;
        Vector3 pelvisVelocity;
        float offVelocity,arcVelocity,bankVelocity,turnVelocity;
        float footLoad,loadRate,footBias,biasRate;
        bool engaged;
        Matrix4x4 rightArm,leftArm,rightHand,leftHand;
        Vector4[] articulation;
        Vector4 Anatomy(Vector3 p){
            int slot=p.x<0?12:6;
            float x=Mathf.Abs(p.x);
            var shoulder=bindPoints[slot];
            float start=Mathf.Abs(shoulder.x),elbow=Mathf.Abs(bindPoints[slot+1].x);
            float end=Mathf.Abs(bindPoints[slot+2].x);
            float center=Mathf.Lerp(shoulder.y,bindPoints[slot+1].y,Ramp(start,elbow,x));
            float arm=Ramp(start-.025f,Mathf.Lerp(start,elbow,.64f),x)*Ramp(.226f,.124f,Mathf.Abs(p.y-center));
            float wrist=Ramp(elbow,end,x);
            float hip=bindPoints[slot+3].y;
            float knee=fighter.Rig==2?.478f:Mathf.Clamp(bindPoints[slot+4].y,.44f,.57f);
            float ankle=Mathf.Clamp(bindPoints[slot+5].y,.105f,.147f);
            float high=Ramp(knee,hip,p.y);
            // A shin rotates about the ankle. Leave the boot rigid and
            // avoid an S-shaped bend caused by easing the whole segment.
            float shin=Mathf.InverseLerp(ankle+.012f,knee,p.y);
            float leg=Mathf.Lerp(shin,shin*shin*(3-2*shin),.32f)*(1-high);
            return new Vector4(p.x<0?-arm:arm,wrist,high,leg);
        }
        void BindMotion(){
            BindBodyPerformance();
            articulation=new Vector4[rest.Length];
            for(int i=0;i<rest.Length;i++){
                Vector3 p=rest[i];
                float x=Mathf.Abs(p.x);
                float arm=Ramp(1.14f,1.29f,p.y)*Ramp(1.55f,1.43f,p.y)*Ramp(.185f,.326f,x);
                float wrist=Ramp(.56f,.71f,x)*arm;
                float pelvis=Ramp(.18f,.81f,p.y)*(1-influence[i].x);
                articulation[i]=new Vector4(p.x<0?-arm:arm,wrist,pelvis,Ramp(.19f,.53f,p.y)*Ramp(.81f,.53f,p.y));
            }
        }
        void ResetAction(){
            defensiveLean=0;checkingHands=pullingLeg=false;
            standing=travelling=heightFit=lastHeightFit=strideAngle=0;
            gaitStarted=false;travelPhase=float.NaN;
            measured=default;take=carryRate=default;guardAge=StudyMotion=0;linkStartup=0;handPath=Vector4.zero;swingPlane=shieldLead=0;
            braceSet=false;
            engaged=false;
            hasRotationHistory=false;
            pelvisVelocity=Vector3.zero;
            offVelocity=arcVelocity=bankVelocity=turnVelocity=footLoad=loadRate=footBias=biasRate=0;
            driveState=driveVelocity=rotationState=rotationVelocity=0;
            blendIn=impactAge=bodyHit=legHit=stepBack=stepIn=cutLow=0;
            pitchOffset=Vector2.zero;stanceTime=0;shift=Vector3.zero;
            waist=turn=look=armArc=offArc=aim=carve=shoulderRoll=0;
            support[0]=support[1]=default;
            steps=default;pressureSide=pressureRate=0;
            backDash=false;previousStroke=null;
            partner=default;partnerRate=default;
            ClearFootwork();ClearGuard();
        }
        void HitAction(Duel.ContactReport hit,float scale){
            if(hit.blocked||hit.armored)return;
            bodyHit=hit.zone=="TORSO"?1:0;
            legHit=hit.zone=="LEGS"?1:0;
            impactAge=0;impactScale=scale;
        }
        // Every beat has a load, acceleration, contact, carry and retraction.
        // The hips lead the shoulders. The gaze and guard counter-rotate.
        float defensiveLean;
        bool checkingHands,pullingLeg;
        void Choreograph(Combatant actor,float age,float dt){
            if(landmarks==null)return;
            if(actor.evadeTicks>0){checkingHands=actor.handFight;pullingLeg=actor.lowPull;}
            defensiveLean=Mathf.Lerp(defensiveLean,actor.EvadeLoad,1-Mathf.Exp(-dt*47));
            ReadyBalance(actor,dt);
            engaged=true;
            if(filmOpponent!=null){
                backDash=false;
                PlayPartner(actor,age,dt);
                PlanFilmSteps(actor,age,dt);
            }else {
                partner=default;
                PlanArcadeSteps(actor,dt);
                // Contact used to arm both clocks but only Simulation sampled
                // them. Arcade plays the weight response without the film AI.
                if(dt>0&&resistanceGain>0)PlayResistance(actor,dt,ref partner.body);
            }
            linkStartup=actor.attack?.BlendStartup??0;
            linkAge=age;
            FollowBody(actor,age,dt);
            TraceStroke(actor,age,dt);
            var s=styles[fighter.Rig];
            var a=actor.attack;
            float run=Mathf.Clamp(actor.vx*actor.direction/fighter.speed,-1,1);
            stanceTime+=dt;
            blendIn=Mathf.Min(1,blendIn+dt*6);
            float phase=stanceTime*rhythm[fighter.Rig].tempo+fighter.Rig*1.137f;
            float gait=actor.clip==1?Mathf.Sin(2*Mathf.PI*stridePhase):0;
            var cadence=rhythm[fighter.Rig];
            float pace=actor.clip==1?Mathf.Clamp01(Mathf.Abs(run)*1.47f):0;
            TrackStep(actor,dt,pace);
            float rollStep=pace*Mathf.Cos(2*Mathf.PI*stridePhase);
            float toeOff=pace*Mathf.Sin(4*Mathf.PI*stridePhase-.46f);
            if(steps.weight>0){
                // Follow the actual supporting leg through a shuffle, even
                // while the upper half is in an attack or block clip.
                gait=pressureSide*.48f;
                rollStep=pressureSide*.34f;
                toeOff=.54f*Mathf.Abs(steps.supportSide);
            }
            float sway=(.08f+.8f*pace)*(Mathf.Sin(phase)+.33f*Mathf.Sin(.59f*phase+1.8f));
            float ready=actor.y>0||actor.dash>0?0:actor.blocking?.5f:1;
            float retreat=0,drive=0,arc=0,guard=0,rotate=0,follow=0,bend=0,wind=0;
            float lowArc=0,targetWeight=0,wrist=0,roll=0;
            Vector2 requestedPitch=Vector2.zero;
            if(a!=null&&!a.ranged){
                for(int i=0;i<a.Count;i++){
                    float hit=a.Beat(i),t=age-hit;
                    float gap=i==0?hit:hit-a.Beat(i-1);
                    float next=i+1<a.Count?a.Beat(i+1)-hit:a.total-hit;
                    float prep=Mathf.Min(gap*.86f,13),release=Mathf.Min(next*.79f,17);
                    float load=Ramp(-prep,-prep*.54f,t)*Ramp(-.4f,-prep*.54f,t);
                    float punch=Ramp(-prep*.68f,-.4f,t)*Ramp(release,1,t);
                    float carry=Ramp(-.4f,release*.31f,t)*Ramp(release,release*.34f,t);
                    float contact=Ramp(-Mathf.Min(6,prep),-.15f,t)*Ramp(Mathf.Min(7,release),.6f,t);
                    int action=a.special!=null?a.special.poses[i]:a.finisher!=null?a.finisher.pose:a.move.pose;
                    bool blade=a.special!=null||a.finisher!=null?action==6||action==10:a.key=='d';
                    if(filmOpponent!=null&&fighter.unarmed)blade=false;
                    bool high=action==10&&(a.special!=null||a.finisher!=null)||
                        a.key=='d'&&(fighter.Rig==3||fighter.Rig==5||fighter.Rig==13);
                    bool kick=a.key=='s'&&a.finisher==null&&
                        (fighter.moves[1]=="Boot"||fighter.moves[1]=="Kick"||fighter.moves[1]=="Knee");
                    if(a.technique!=null){
                        kick=a.technique.lower;
                        blade=a.technique.weapon&&a.technique.pose==6;
                        high=a.technique.line==1;
                    }
                    if(kick&&(a.technique!=null?a.line==3:Duel.LowSecondary(fighter.Rig)&&fighter.moves[1]!="Knee")&&actor.y<=0)
                        lowArc=Ramp(-8,-1,t)*Ramp(10,2,t);
                    float leverage=blade?1:kick?.53f:a.step!=0?.82f:.62f;
                    float sign=blade?1:-1;
                    if(filmOpponent!=null){
                        var form=Direction.form;
                        if(a.line==2&&form!=Form.Point&&form!=Form.Staff)sign=-1;
                        if(fighter.unarmed&&a.key!='a'&&a.key!='e')sign=1;
                    }
                    float strength=a.finisher!=null?1.08f:1;
                    drive+=leverage*(punch-.88f*load)+.18f*carry;
                    rotate+=sign*leverage*(.92f*load-.65f*punch-.95f*carry);
                    wind+=load;follow+=carry;
                    bend+=kick?-3*punch:leverage*(3.5f*load-4.8f*carry);
                    if(blade){
                        arc+=strength*(s.lift*load-s.finish*carry);
                        guard+=6*load-8*carry;
                        wrist+=10*load-12*carry;
                        roll+=6*load-7*carry;
                        if(contact>targetWeight){
                            targetWeight=contact;
                            requestedPitch=a.special==null&&a.finisher==null?cutAngles[fighter.Rig]:
                                high?new Vector2(11,8):new Vector2(2,1);
                        }
                    }else{
                        guard+=kick?9*punch:8*load-7*carry;
                        arc+=kick?8*load-9*punch:6*load-8*carry;
                    }
                }
                if(a.step<0)retreat=Ramp(0,5,age)*Ramp(a.hit,5,age);
                if(a.step>0)drive+=.65f*Ramp(0,a.hit,age)*Ramp(a.hit+9,a.hit+1,age);
            }
            Motion technique=Technique(actor,age,gait,phase,ready);
            if(currentMove!=null)CommandMotion(ref technique);
            if(filmOpponent!=null)PartnerAction(actor,ref technique);
            if(filmOpponent!=null)CinemaAction(ref technique,a,age);
            float motionScale=Ramp(0,.63f,blendIn)*(actor.stun>0?.12f:1);
            bend+=technique.tilt;arc+=technique.lift*motionScale;
            guard+=technique.guard*motionScale;
            wrist+=technique.edge;roll+=technique.roll;
            impactAge+=dt;
            float recoil=Ramp(0,.072f,impactAge)*Ramp(.33f,.083f,impactAge)*impactScale;
            float gut=recoil*bodyHit,low=recoil*legHit;
            if(impactAge>.34f&&actor.stun==0)bodyHit=legHit=0;
            float alpha=1-Mathf.Exp(-dt*21);
            float poseMix=1-Mathf.Exp(-dt*33);
            float combat=Ramp(0,1,blendIn)*ready;
            if(a!=null&&a.ranged)combat*=.25f;
            float rate=72-21*cadence.pause;
            drive=Settle(ref driveState,ref driveVelocity,drive,rate,dt);
            rotate=Settle(ref rotationState,ref rotationVelocity,rotate,rate*.9f,dt);
            // Let the pelvis lead. The loaded leg compresses before the chest
            // turns through the hit. Keep a quiet base when aiming or blocking.
            float mass=Mathf.InverseLerp(.94f,1.15f,fighter.stature);
            float transfer=Mathf.Sin(phase*.72f+.45f);
            float settle=a==null&&!actor.blocking?1-pace:0;
            float loadLeg=Mathf.Clamp01(wind);
            float extend=Mathf.Clamp01(drive);
            float bank=settle*transfer*.095f;
            // Transfer the trunk toward the supporting foot, then absorb
            // touchdown through the pelvis. Both feet use the preceding solve.
            float lateral=(support[0].down?1:0)-(support[1].down?1:0);
            float loading=Mathf.Max(support[0].compression,support[1].compression);
            Settle(ref footBias,ref biasRate,lateral*ready,26-4*mass,dt);
            Settle(ref footLoad,ref loadRate,loading*ready,45-7*mass,dt);
            float dip=.012f*settle*(1-transfer*transfer)+.016f*loadLeg-.012f*extend+s.crouch*(.68f+.18f*sway+.23f*Mathf.Abs(run))+.025f*wind+.024f*follow;
            var goal=new Vector3(.022f*sway+.021f*gait+.039f*run+.026f*bank+.031f*extend-.023f*loadLeg+.011f*toeOff+s.travel*drive-.116f*retreat,
                -dip+.016f*toeOff,.004f*Mathf.Cos(phase)+gait*.029f+rollStep*.018f+.018f*bank)*combat;
            goal+=new Vector3(technique.x,technique.y,technique.z)*(.01f*motionScale);
            goal=Vector3.ClampMagnitude(goal+take.root+.38f*take.chest+.35f*measured.mass,.191f);
            goal+=new Vector3(-.082f*gut-.036f*low,-.077f*gut-.106f*low,0);
            goal+=new Vector3(-.009f*footBias,-.013f*footLoad,.014f*footBias);
            float easeOut=a==null?1:Ramp(a.LastBeat+1,a.total,age);
            float idle=easeOut*ready*(actor.stun>0?0:1)*Ramp(0,.85f,blendIn);
            float posture=0,windup=0;
            ShapePosture(ref goal,ref arc,ref guard,ref posture,ref windup,idle,phase);
            ActGuard(ref goal,ref arc,ref guard,ref posture,ref windup,idle,dt);
            float readyWeight=standing*(1-.35f*travelling);
            posture=Mathf.Lerp(posture,-balance.lean,readyWeight*.83f);
            windup+=Mathf.Clamp(balance.blade-25,-19,19)*.62f*readyWeight;
            arc+=balance.guard*readyWeight;
            guard+=balance.guard*.78f*readyWeight;
            goal.y=Mathf.Lerp(goal.y,Mathf.Clamp(goal.y*.17f,-.02f,.012f),standing);
            CarryGuard(ref goal,ref arc,ref guard,ref windup,readyWeight*idle);
            if(filmOpponent==null&&steps.weight>0){
                // Carry the hips over the supporting boot as the other leg
                // passes. Keep the chin covered while the rear leg opens.
                float load=Mathf.Abs(pressureSide);
                goal+=new Vector3(-.011f*pressureSide,-.023f*load,.034f*pressureSide);
                windup-=carriage.turn*pressureSide;
                arc+=3*pressureSide;guard-=4*pressureSide;
                if(backDash){
                    float t=1-actor.dash/(float)Mathf.Max(1,fighter.dash);
                    float recoilStep=Bell(t,0,.31f,.55f,1.13f);
                    goal+=new Vector3(-.061f,-.062f,.018f)*recoilStep;
                    posture+=5*recoilStep;guard+=11*recoilStep;arc+=6*recoilStep;
                }
                goal=Vector3.ClampMagnitude(goal,.218f);
            }
            // The shoulder girdle follows the hips. A continuous velocity
            // matters most when changing direction on a single support.
            if(filmOpponent!=null||resistanceGain>0){
                var reply=partner.body;
                if(filmOpponent==null){
                    // Release the actor into the next attack before its strike
                    // frame. The defender can still yield behind the block.
                    float weight=resistanceReceiver?.94f:.72f;
                    if(a!=null&&!a.connected)weight*=1-Ramp(0,Mathf.Max(1,a.hit-2),age);
                    if(pair.Active)weight*=1-Mathf.Clamp01(pair.load);
                    goal+=new Vector3(reply.x,reply.y,reply.z)*(.01f*weight);
                    posture+=reply.tilt*weight;windup+=reply.yaw*weight;
                    arc+=reply.lift*weight;roll+=reply.roll*weight;
                }else{
                goal+=new Vector3(reply.x,reply.y,reply.z)*.01f;
                posture+=reply.tilt;windup+=reply.yaw;
                arc+=reply.lift;guard+=reply.guard;roll+=reply.roll;
                goal+=new Vector3(.018f*pressureSide,-.013f*Mathf.Abs(pressureSide),.021f*pressureSide);
                }
                goal=Vector3.ClampMagnitude(goal,.226f);
            }
            if(filmOpponent==null&&actor.evadeTicks>0){
                float load=actor.EvadeLoad;
                if(actor.lowPull){
                    goal+=new Vector3(-.092f,.011f,-.054f)*load;
                    windup-=13*load;posture+=6*load;roll-=7*load;
                    guard+=8*load;arc+=5*load;
                }else if(actor.handFight){
                    goal+=new Vector3(.026f,-.061f,-.015f)*load;
                    windup-=11*load;posture-=7*load;
                    arc+=16*load;guard+=14*load;
                }else{
                    float depth=load*(1-.17f*mass);
                    goal+=new Vector3(-.055f,-.091f,.079f)*depth;
                    windup+=19*depth;posture-=9*depth;roll+=11*depth;
                    guard+=10*load;
                }
                goal=Vector3.ClampMagnitude(goal,.226f);
            }
            float response=a!=null||actor.stun>0?56:39-4*mass;
            Settle(ref shift.x,ref pelvisVelocity.x,goal.x,response,dt);
            Settle(ref shift.y,ref pelvisVelocity.y,goal.y,response*1.08f,dt);
            Settle(ref shift.z,ref pelvisVelocity.z,goal.z,response*.89f,dt);
            Settle(ref waist,ref bankVelocity,posture+(bend+7*retreat-1.6f*sway-2.3f*run)*combat-18*gut-7*low,1.24f*response,dt);
            Settle(ref turn,ref turnVelocity,windup+take.shoulder+take.hip+.32f*(measured.winding+measured.hip)+s.turn*rotate+technique.yaw*motionScale+combat*(4.4f*sway-7*gait+3.8f*rollStep+bank*(6-3*mass)+3*extend)-11*gut,1.31f*response,dt);
            look=Mathf.LerpUnclamped(look,guardHead+partner.tuck-waist*.67f-2.2f*combat,alpha);
            Settle(ref armArc,ref arcVelocity,arc+combat*(4.2f*sway+4*gait-3*bank)-12*gut,1.21f*response,dt);
            Settle(ref offArc,ref offVelocity,guard+combat*(1.14f*Mathf.Cos(phase)-6*gait+4*bank)-16*gut,1.13f*response,dt);
            carve=Mathf.LerpUnclamped(carve,wrist,poseMix);
            shoulderRoll=Mathf.LerpUnclamped(shoulderRoll,roll,poseMix);
            if(dt>0){
                aim=targetWeight>aim?targetWeight:Mathf.Max(targetWeight,aim-12*dt);
                pitchOffset=Vector2.LerpUnclamped(pitchOffset,requestedPitch,1-Mathf.Exp(-dt*56));
            }
            if(dt>0)cutLow=Mathf.Max(lowArc,cutLow-10*dt);
            stepBack=Mathf.LerpUnclamped(stepBack,retreat,poseMix);
            stepIn=Mathf.LerpUnclamped(stepIn,Mathf.Clamp01(drive),poseMix);
        }
        // In a closed hand the shaft passes across the palm. A large
        // forearm component along that shaft forces the wrist to fold.
        // Adjust the complete prop/hand pair before solving the elbow.
        Vector3 GuardTilt(bool main,Vector3 center){
            var hand=main?rightHand:leftHand;
            var elbow=main?rightArm.MultiplyPoint3x4(Joint(13))+priorRBend:
                leftArm.MultiplyPoint3x4(Joint(7))+priorLBend;
            var fore=(center-elbow).normalized;
            var shaft=(hand*pose[bones+(main?1:0)]).MultiplyVector(Vector3.up).normalized;
            var cross=Vector3.Cross(shaft,fore);
            float slope=Mathf.Asin(Mathf.Clamp(Vector3.Dot(shaft,fore),-1,1))*Mathf.Rad2Deg;
            float excess=Mathf.Max(0,Mathf.Abs(slope)-12);
            return -cross.normalized*(Mathf.Sign(slope)*excess*Ramp(.015f,.23f,cross.magnitude));
        }
        Vector3 handleTilt;
        void SettleHandle(bool linked,float dt){
            var center=(Vector3)(rightHand*pose[bones+1]).GetColumn(3);
            var other=(Vector3)(leftHand*pose[bones]).GetColumn(3);
            var correction=GuardTilt(true,center);
            if(linked){
                var off=GuardTilt(false,other);
                // Work from the more constrained hand. The other grip stays
                // fixed to its point on the same hilt through this rotation.
                float weight=(off.sqrMagnitude+1)/(correction.sqrMagnitude+off.sqrMagnitude+2);
                correction=Vector3.Lerp(correction,off,weight);
            }
            float max=linked?18:fighter.Rig==16?24:20;
            correction=Vector3.ClampMagnitude(correction,max)*guardBlend;
            handleTilt=Vector3.Lerp(handleTilt,correction,1-Mathf.Exp(-dt*24));
            var turn=Quaternion.AngleAxis(handleTilt.magnitude,handleTilt.normalized);
            var rotate=Around(linked?(center+other)*.5f:center,turn,Vector3.zero);
            rightHand=rotate*rightHand;
            if(linked)leftHand=rotate*leftHand;
        }
        void SetArms(float dt){
            var attacker=Joint(12);
            var guard=Joint(6);
            bool linked=!lostWeapon&&!fighter.unarmed&&(fighter.Rig==1||fighter.Rig==5||fighter.Rig==11||fighter.Rig==13||fighter.Rig==18);
            bool ranged=!fighter.unarmed&&(fighter.ranged&&(clip==6||clip==8)||clip==7);
            bool jointAim=ranged&&fighter.Rig!=0&&fighter.Rig!=4&&fighter.Rig!=17;
            if(linked||jointAim)attacker=Vector3.Lerp(attacker,guard,.5f);
            rightArm=upper*Around(attacker,Quaternion.Euler(shoulderRoll,0,ranged?Mathf.Clamp(armArc,-8,8):armArc),Vector3.zero);
            leftArm=linked||jointAim?rightArm:upper*Around(guard,Quaternion.Euler(0,0,offArc),Vector3.zero);
            // A hidden grip must not float beside a face with its weapon
            // removed. Rotate each arm around its own shoulder, including
            // the matching cuff. A move preview retains its original pose.
            if(gearHidden&&!FieldModel&&clip==0&&!sourcePose){
                rightArm=upper*Around(Joint(12),Quaternion.AngleAxis(-42f,Vector3.forward),Vector3.zero);
                leftArm=upper*Around(guard,Quaternion.AngleAxis(-42f,Vector3.forward),Vector3.zero);
            }
            var tool=pose[bones+2];
            if(tool.m13<.01f)tool=pose[bones+1];
            Vector3 origin=tool.GetColumn(3);
            float adjustment=0;
            if(aim>0&&!ranged&&tool.m13>.01f){
                var raise=Around(attacker,Quaternion.AngleAxis(pitchOffset.x*aim,Vector3.forward),Vector3.zero);
                rightArm=rightArm*raise;
                if(linked||jointAim)leftArm=rightArm;
                adjustment=pitchOffset.y*aim;
            }
            var cut=Around(origin,Quaternion.AngleAxis(adjustment+(ranged?0:carve*(1-aim)),Vector3.forward),Vector3.zero);
            // Move both grips in the same frame for a two-handed action.
            // Keep the shield independent of the striking arm.
            Vector3 hand=rightArm.MultiplyPoint3x4(origin);
            Vector3 travel=restOffset+(Vector3)handPath*.001f-torsoCorrection*aim+(take.weapon+.32f*measured.grip)*(1-aim);
            // An intercepted blade turns away at the grip. On defense, give
            // ground at the forearm before the shield springs back.
            float deflect=Mathf.Clamp(deflection.value,-4,14);
            float brace=Mathf.Clamp(braceHand.value,-12,56)*.001f;
            travel+=new Vector3(-.0021f*deflect-(gear.HasShield?0:brace),.0013f*deflect,0);
            var axis=Quaternion.Euler(0,swingPlane+.53f*deflect,ranged?0:handPath.w+deflect);
            if(fighter.Rig==0){
                float held=(HeroOn?spearSet:guardBlend)*(1-aim);
                axis=Quaternion.AngleAxis((HeroOn?-41f:-19f)*held,Vector3.forward)*axis;
                if(HeroOn)axis=Quaternion.AngleAxis(-2f*held,Vector3.up)*axis;
            }
            var path=Around(hand,axis,travel);
            rightHand=path*rightArm*cut;
            leftHand=linked?rightHand:jointAim?path*leftArm:
                Matrix4x4.Translate(shieldShift+take.guard*(gear.HasShield?.62f:1)+new Vector3(.001f*shieldLead-brace,.00043f*shieldLead-.24f*brace,.21f*brace))*leftArm;
            // Follow the wrist through a two-link elbow solve rather than
            // stretching the last centimetres of forearm under the cuff.
            rawGrip[0]=(leftHand*pose[bones]).GetColumn(3);
            rawGrip[1]=(rightHand*pose[bones+1]).GetColumn(3);
            bool strike=engaged&&(clip>=4&&clip<=8||clip==12||clip==13);
            var adjust=mainGrip.Follow(rightHand*pose[bones+1],dt,aim,rightHand.MultiplyVector(wristCurve[1]),strike,linked,fighter.Rig==0,clip==4||clip==6||clip==7||clip==12||clip==13,clip==12||clip==13);
            var other=freeGrip.Follow(leftHand*pose[bones],dt,aim,leftHand.MultiplyVector(wristCurve[0]),strike,linked,fighter.Rig==0);
            if(strike&&(linked||jointAim)){
                // Fit a single rigid transform to both filtered wrists. A rotation
                // about only the weapon hand amplifies steps at the other end.
                Vector3 a=adjust.MultiplyPoint3x4(rawGrip[1]),b=other.MultiplyPoint3x4(rawGrip[0]);
                var gripAxis=adjust.MultiplyVector(rawGrip[0]-rawGrip[1]);
                if(gripAxis.sqrMagnitude>.001f&&(b-a).sqrMagnitude>.001f){
                    var q=Quaternion.RotateTowards(Quaternion.identity,Quaternion.FromToRotation(gripAxis,b-a),Mathf.Lerp(20,9,aim));
                    var translation=Vector3.ClampMagnitude((b-a-q*gripAxis)*.44f,.047f);
                    adjust=Around(a,q,translation)*adjust;
                }
            }
            if(linked)adjust=LimitHiltTravel(FollowHilt(adjust,dt),dt,strike);
            rightHand=adjust*rightHand;
            if(HeroOn&&!lostWeapon)CarrySpear(dt,strike);
            leftHand=(linked||jointAim?adjust:other)*leftHand;
            if(!lostWeapon&&!fighter.unarmed&&fighter.Rig!=0&&fighter.Rig!=2)SettleHandle(linked,dt);
            if(filmOpponent!=null&&!sourcePose&&gear.HasShield&&!linked&&!jointAim&&partner.shield.sqrMagnitude>1e-8f){
                var wrist=leftHand.MultiplyPoint3x4(Joint(8));
                var shoulder=leftArm.MultiplyPoint3x4(Joint(6));
                float span=Vector3.Distance(bindPoints[6],bindPoints[7])+Vector3.Distance(bindPoints[7],bindPoints[8]);
                var target=wrist+partner.shield-shoulder;
                // Do not introduce a discontinuity if the base pose is
                // already at full extension when the check starts.
                float radius=Mathf.Max(span,Vector3.Distance(wrist,shoulder));
                var push=partner.shield+Vector3.ClampMagnitude(target,radius)-target;
                leftHand=Around(wrist,Quaternion.Euler(0,partner.shield.z*120,partner.shield.y*85),push)*leftHand;
            }
            if(!sourcePose&&fighter.Rig!=0&&!linked&&!jointAim){
                // An outward shield feint may ask for more than an arm's length.
                // Keep the boss, straps, grip and sleeve on the same reachable arc.
                var originL=upper.MultiplyPoint3x4(guard);
                Vector3 gripL=(leftHand*pose[bones]).GetColumn(3);
                var reachL=gripL-originL;
                float spanL=Vector3.Distance(bindPoints[6],bindPoints[7])+Vector3.Distance(bindPoints[7],bindPoints[8]);
                float radius=Mathf.Clamp(spanL+.018f,.502f,.636f);
                if(gear.HasShield)radius-=.028f;
                leftHand=Matrix4x4.Translate(Vector3.ClampMagnitude(reachL,radius)-reachL)*leftHand;
            }
            if(!lostWeapon&&fighter.Rig==1&&!fighter.bespoke&&!sourcePose){
                // Move the *pair* out of the skirt. The pommel sits below the
                // lead fist, with a second hand's breadth clear of the guard.
                Vector3 hilt=(rightHand*pose[bones+1]).GetColumn(3);
                var blade=(rightHand*pose[bones+1]).MultiplyVector(Vector3.up).normalized;
                float rest=Mathf.Clamp01(guardBlend);
                var carry=Vector3.ClampMagnitude(new Vector3(.355f-hilt.x,1.16f-hilt.y,-.043f-hilt.z),.177f)*rest;
                var aim=Vector3.Slerp(blade,new Vector3(.77f,.628f,.12f).normalized,rest*.64f);
                var set=Around(hilt,Quaternion.FromToRotation(blade,aim),carry);
                rightHand=set*rightHand;
                leftHand=set*leftHand;
            }
            if(!lostWeapon)GuideFilmStroke(linked,dt);
            CloseStrike(linked);
            if(!lostWeapon)LimitFilmPenetration(linked,dt);
            else if(fieldBody==null&&!sourcePose){
                if(!gear.HasShield)FreeHand(ref leftHand,true);
                FreeHand(ref rightHand,false);
            }
            rBend=SolveArm(12,rightArm,rightHand,dt);
            lBend=SolveArm(6,leftArm,leftHand,dt);
            pose[bones]=leftHand*pose[bones];
            pose[bones+1]=rightHand*pose[bones+1];
            pose[bones+2]=rightHand*pose[bones+2];
            pose[bones+3]=leftHand*pose[bones+3];
            for(int k=0;k<2;k++)solvedGrip[k]=pose[bones+k].GetColumn(3);
        }

        internal readonly Vector3[] rawGrip=new Vector3[2],solvedGrip=new Vector3[2];
        Vector3 rBend,lBend;
        Vector3 SolveArm(int start,Matrix4x4 arm,Matrix4x4 wrist,float dt){
            var h=arm.MultiplyPoint3x4(Joint(start));
            var e=arm.MultiplyPoint3x4(Joint(start+1));
            var p=arm.MultiplyPoint3x4(Joint(start+2));
            var target=wrist.MultiplyPoint3x4(Joint(start+2));
            var d=target-h;
            float length=d.magnitude;
            if(length<.05f)return Vector3.zero;
            var axis=d/length;
            var pole=Vector3.ProjectOnPlane(e-h,p-h);
            // Reproject the observed bend before deciding its reliability.
            // A redirected wrist can make the old elbow direction nearly
            // parallel to the new shoulder-wrist axis; normalizing that tiny
            // remainder used to amplify noise into a full-strength bend.
            pole=Vector3.ProjectOnPlane(pole,axis);
            float weight=Ramp(.008f,.042f,pole.magnitude);
            pole=pole.normalized;
            pole=BendDirection(pole,axis,start==12?take.elbow:take.offElbow);
            pole=CarryElbow(start,pole,axis,dt);
            float upperSq=(h-e).sqrMagnitude,lowerSq=(p-e).sqrMagnitude;
            float upperLength=Mathf.Sqrt(upperSq),lowerLength=Mathf.Sqrt(lowerSq);
            if(Mathf.Min(upperLength,lowerLength)<.001f||pole.sqrMagnitude<.5f)
                return Vector3.ClampMagnitude((target-p)*.47f,.072f);
            // The two visual limb spheres may not intersect when a captured
            // wrist is beyond its calibrated reach. Keep that wrist target
            // unchanged, but calculate the elbow at the nearest feasible span.
            const float inset=.0005f;
            float minReach=Mathf.Abs(upperLength-lowerLength)+inset;
            float maxReach=upperLength+lowerLength-inset;
            float reach=Mathf.Clamp(length,minReach,maxReach);
            float along=(reach*reach+upperSq-lowerSq)/(2*reach);
            var solved=h+axis*along+pole*Mathf.Sqrt(Mathf.Max(0,upperSq-along*along));
            var desired=Vector3.ClampMagnitude(Vector3.Lerp((target-p)*.47f,solved-e,weight),.072f);
            if(filmOpponent!=null){
                // A redirected thrust or a hard stop changes the wrist
                // target considerably. Keep both segments at their measured
                // lengths wherever the captured elbow plane is reliable.
                var articulated=Vector3.ClampMagnitude(solved-e,.171f);
                desired=Vector3.Lerp(desired,articulated,weight);
            }
            ref var previous=ref (start==12?ref priorRBend:ref priorLBend);
            bool idle=(clip==0||clip==14)&&filmOpponent==null;
            var next=Vector3.Lerp(previous,desired,1-Mathf.Exp(-dt*(idle?21:63)));
            previous=idle?Vector3.MoveTowards(previous,next,dt*.28f):next;
            return previous;
        }

        struct Support {
            internal bool down;
            internal float unlocking,compression,lastLift,impact,flex,flexSpeed;
            internal float anchor,releaseX,releaseZ,anchorZ;
            internal float planted;
            internal Vector3 ankle,knee,pole;
            internal Matrix4x4 sweep;
            internal bool sweeping;
            // Scanned rigs use a separate boot surface. Both it and the
            // trouser rings need the same ankle and toe axis after IK.
            internal float fit;
            internal Vector3 fittedKnee,fittedFoot;
            internal Quaternion fittedTurn,fittedShin;
            internal Matrix4x4 fittedShoe;
        }
        readonly Support[] support=new Support[2];
        internal float floorX,floorY;
        // The source clip already contains the stride. Only cancel residual
        // travel during support. Unlock on lift and on over-extension.
        // Vertical angle of ToeBase - Foot sampled through swing from the
        // Meshy SEAL walking take. Reduce the excursion for a fighting shuffle.
        static readonly float[] Roll={-3,-7,-12,-18,-20,-20,-17,-14,-9,-4,0,4,7,8,6,4,1};
        void Plant(int side,float dt){
            ref var f=ref support[side];
            if(dt<=0){
                if(clip!=1&&currentMove==null)f.fit=0;
                return;
            }
            f.fit=0;
            f.unlocking=Mathf.Max(0,f.unlocking-dt);
            int index=side==0?15:9;
            Vector3 hip=Joint(index),knee=hingeKnee[side],ankle=hingeAnkle[side];
            // Use the load-bearing part of the boot. Locking the ankle makes
            // the toes skate whenever the heel rolls over the planted sole.
            float world=soleCenters[side].x+floorX;
            float depth=soleCenters[side].z;
            float lift=soleCenters[side].y+floorY;
            float falling=Mathf.Clamp01((f.lastLift-lift)/Mathf.Max(.001f,dt)*.83f);
            f.lastLift=lift;
            f.compression*=Mathf.Exp(-dt*17);
            f.impact=Mathf.Max(falling,f.impact*Mathf.Exp(-dt*24));
            // Rotate raised kicks into the same strike zone used by the duel.
            // The hip pivot preserves shin length and the supporting boot's lock.
            f.sweeping=false;
            if(clip==1&&lift>.01f){
                float t=Mathf.Repeat(lastPhase+(side==0?0:.5f)-.282f,1);
                float cursor=Mathf.Min(16,t*36);
                int k=Mathf.Min(15,(int)cursor);
                float q=cursor-k;
                float a=Roll[Mathf.Max(0,k-1)],b=Roll[k],c=Roll[k+1],lastRoll=Roll[Mathf.Min(16,k+2)];
                float curve=b+.5f*q*((c-a)+q*((2*a-5*b+4*c-lastRoll)+q*(3*(b-c)+lastRoll-a)));
                float angle=curve*Ramp(.013f,.072f,lift)*(.65f+.013f*style.lift);
                f.sweep=Around(ankle,Quaternion.AngleAxis(angle,Vector3.forward),Vector3.zero);
                f.sweeping=true;
            }
            if(currentMove==null&&cutLow>0&&lift>.48f){
                Vector3 pivot=hip+shift;
                Vector3 toe=soleCenters[side]-pivot;
                float radius=Mathf.Sqrt(toe.x*toe.x+toe.y*toe.y);
                if(toe.x>.18f){
                    float desired=Mathf.Asin(Mathf.Clamp((.54f-pivot.y)/radius,-1,1));
                    float arc=Mathf.Clamp(Mathf.Atan2(toe.y,toe.x)-desired,0,.82f);
                    f.sweep=Around(pivot,Quaternion.AngleAxis(-arc*cutLow*Mathf.Rad2Deg,Vector3.forward),Vector3.zero);
                    f.sweeping=true;
                }
            }
            if(f.down&&lift>.029f)f.down=false;
            if(f.down&&(Mathf.Abs(world-f.anchor)>.112f||Mathf.Abs(depth-f.anchorZ)>.084f)){
                // Transfer to the next support over a small lift. An abrupt
                // reset to zero here used to pull the boot along the floor.
                f.down=false;f.unlocking=.15f;
                f.releaseX=f.anchor;f.releaseZ=f.anchorZ;
            }
            if(!f.down&&f.unlocking<=0&&lift<.024f){
                f.compression=f.impact;
                f.down=true;f.anchor=world+f.ankle.x;f.anchorZ=depth+f.ankle.z;
            }
            float travel=f.down?f.anchor-world:0;
            float raised=side==0?stepIn:stepBack;
            // A weight-bearing sole can settle a small distance down as well as up.
            // Otherwise residual height in a planted clip stays visibly suspended.
            // Swing keeps its original lift rule.
            float vertical=f.down?Mathf.Clamp(-lift,-.024f,.036f):Mathf.Clamp(-lift,0,.036f);
            var goal=new Vector3(travel,vertical,0);
            if(!f.down){
                // Describe the side arc only in swing. Zero at lift-off and
                // touchdown, and absent for jumps and high kicks.
                var pace=rhythm[fighter.Rig];
                float swing=Ramp(.014f,.064f,lift)*Ramp(.205f,.105f,lift)*Ramp(.055f,0,floorY);
                goal.y+=.037f*Mathf.Sin(Mathf.PI*Mathf.Clamp01(f.unlocking/.15f))*Ramp(.09f,0,lift);
                goal.y+=swing*(.014f*raised+.00038f*(pace.step-16)+.001f*style.lift*moveWeight);
                goal+=(side==1?frontFold:rearFold)*Ramp(.026f,.133f,lift);
                goal.x+=swing*moveWeight*.00072f*style.sway*(side==1?1:-1);
                goal.z+=(side==0?1:-1)*.001f*pace.step*swing;
                goal+=(side==0?take.front:take.rear)*Ramp(.06f,.19f,lift)*(1-aim);
                goal.y=Mathf.Max(goal.y,-lift);
            }
            f.ankle=Vector3.LerpUnclamped(f.ankle,goal,1-Mathf.Exp(-dt*(f.down?122:29)));
            if(f.down){
                f.ankle.x=travel;f.ankle.z=f.anchorZ-depth;
            }else if(f.unlocking>0){
                // Interpolate in world space. Blending the initial offset
                // towards zero lets the whole lunge drag the sole on frame two.
                float unload=1-f.unlocking/.15f;
                float swing=Ramp(.14f,.87f,unload);
                float blend=1-Ramp(.07f,.19f,lift);
                float toe=Mathf.Sin(Mathf.PI*unload);
                var landing=new Vector3(f.releaseX-world,0,f.releaseZ-depth);
                landing*=1-swing;
                landing.z+=(side==0?1:-1)*.017f*toe*toe;
                landing=Vector3.ClampMagnitude(landing,.235f);
                f.ankle.x=Mathf.Lerp(f.ankle.x,landing.x,blend);
                f.ankle.z=Mathf.Lerp(f.ankle.z,landing.z,blend);
                f.ankle.y=Mathf.Max(f.ankle.y,.055f*toe-lift);
            }
            // Do not let the smoothing lag on a downward-moving sole leave it
            // below the floor. Limit the correction to the existing 36 mm budget;
            // the visual adjustment does not change actor motion or simulation.
            f.ankle.y=Mathf.Max(f.ankle.y,Mathf.Clamp(-lift,-.024f,.036f));
            // Keep jumps and raised kicks on their recorded arcs. The
            // loaded foot follows the arena anchor down to heel contact.
            f.planted=steps.weight*Ramp(.27f,.112f,lift);
            if(f.planted>0){
                var foot=steps.Foot(side);
                Vector3 correction=foot.target-new Vector3(ankle.x,lift,ankle.z);
                f.ankle=Vector3.Lerp(f.ankle,correction,f.planted);
                if(f.planted>.5f){
                    f.down=foot.target.y<.004f;
                    f.sweeping=false;f.unlocking=0;
                    f.anchor=world+f.ankle.x;f.anchorZ=depth+f.ankle.z;
                    f.compression=foot.load;
                }
            }
            if(insideWeight>0&&!fighter.unarmed&&filmStrike?.key=='s'&&lift>.205f&&
                (fighter.moves[1]=="Boot"||fighter.moves[1]=="Kick")){
                // The boot, not the ankle, arrives at the guard. Respect
                // the authored leg plane and cap corrections on a miss.
                Vector3 point=ankle+Vector3.right*.16f;
                if(f.sweeping)point=f.sweep.MultiplyPoint3x4(point);
                f.ankle+=Vector3.ClampMagnitude(insideMark-point-f.ankle,.131f)*insideWeight*Ramp(.205f,.401f,lift);
            }
            // Bend at the ball of the foot only during the unloaded part of
            // a low step. The weight-bearing sole remains flat.
            float toeBend=f.down?0:Ramp(.013f,.067f,lift+f.ankle.y)*Ramp(.225f,.114f,lift);
            Settle(ref f.flex,ref f.flexSpeed,toeBend,54,dt);
            // Solve the knee on the intersection of the thigh and shin spheres.
            // Use the existing knee plane to preserve kicking direction.
            Vector3 h=hip+Pelvis(side),d=ankle+f.ankle-h;
            float len=d.magnitude;
            if(len<.03f){f.knee=Vector3.zero;return;}
            Vector3 axis=d/len,pole=Vector3.ProjectOnPlane(knee-hip,ankle-hip);
            // Track the toes as the knee straightens. Suppress the sudden
            // inward flip of the pole near full extension.
            var forward=footwear[side].heading;
            forward.y=0;
            if(forward.sqrMagnitude<.01f)forward=Vector3.right;
            forward=Vector3.ProjectOnPlane(forward.normalized,axis).normalized;
            float lean=Ramp(.19f,.035f,lift);
            var observed=Vector3.ProjectOnPlane(pole,axis);
            var guide=KneeToeGuide(forward,axis,lean);
            pole=Vector3.Lerp(guide,observed.normalized,Ramp(.012f,.083f,observed.magnitude)*(1-.36f*lean)).normalized;
            pole=BendDirection(pole,axis,side==0?take.knee:take.backKnee);
            // Transport the knee plane near full extension to avoid a flip.
            Vector3 prior=Vector3.ProjectOnPlane(f.pole,axis);
            if(prior.sqrMagnitude>.001f&&pole.sqrMagnitude>.01f){
                float speed=Mathf.Lerp(16,65,Ramp(.022f,.132f,observed.magnitude));
                float turnAngle=Mathf.Atan2(Vector3.Dot(Vector3.Cross(prior,pole),axis),Vector3.Dot(prior,pole));
                float change=Mathf.Clamp(turnAngle*(1-Mathf.Exp(-dt*speed)),-dt*19,dt*19);
                pole=Quaternion.AngleAxis(change*Mathf.Rad2Deg,axis)*prior.normalized;
            }
            f.pole=pole;
            float u=(hip-knee).sqrMagnitude,v=(ankle-knee).sqrMagnitude;
            float thighLength=Mathf.Sqrt(u),shinLength=Mathf.Sqrt(v);
            if(Mathf.Min(thighLength,shinLength)<.001f||pole.sqrMagnitude<.5f){
                f.knee=Vector3.zero;return;
            }
            // If the planted ankle and visual hip lie beyond the two segment
            // lengths, solve the display knee at the closest feasible span.
            // Do not move the ankle anchor or the underlying actor.
            const float inset=.0005f;
            float minReach=Mathf.Abs(thighLength-shinLength)+inset;
            float maxReach=thighLength+shinLength-inset;
            float reach=Mathf.Clamp(len,minReach,maxReach);
            float along=(reach*reach+u-v)/(2*reach);
            Vector3 target=h+axis*along+pole*Mathf.Sqrt(Mathf.Max(0,u-along*along));
            f.knee=Vector3.ClampMagnitude(target-knee,.137f);
            if(f.planted>0)f.knee=Vector3.Lerp(f.knee,Vector3.ClampMagnitude(target-knee,.34f),f.planted);
            SetSupport(side,hip,knee,ankle,dt);
            FitScannedLeg(side);
        }
        // Retarget the source take on a measured two-bone chain. A donor
        // can step with the opposite leg, so solve the support side as
        // well. Never pass a borrowed ankle trajectory into a high kick.
        void FitScannedLeg(int side){
            if(FieldModel||!dynamicPose||sourcePose||classic||clip==11||bindPoints==null)return;
            bool attack=currentMove!=null&&currentMove.lower&&moveLoad>0;
            float walk=clip==1?standing*travelling*(1-steps.weight):0;
            bool pull=side==1&&pullingLeg&&defensiveLean>.001f&&!attack;
            if(!attack&&!pull&&walk<=0)return;
            int j=side==0?15:9;
            ref var leg=ref support[side];
            var hip=PoseAnchor(Joint(j),landmarks[j],bindPoints[j]);
            var ankle=bindPoints[j+2];
            float a=Vector3.Distance(bindPoints[j+1],bindPoints[j]);
            float b=Vector3.Distance(ankle,bindPoints[j+1]);
            if(Mathf.Min(a,b)<.05f)return;
            float sign=side==0?-1:1;
            var axis=footwear[side].axis;
            if(axis.sqrMagnitude<.5f)axis=Vector3.back;
            var toe=Quaternion.AngleAxis(-sign*(side==0?26:8),Vector3.up)*Vector3.right;
            Vector3 target,guide;
            if(pull){
                target=new Vector3(hip.x+.036f,ankle.y-floorY+.187f,hip.z+sign*.042f);
                guide=new Vector3(1,.17f,sign*.19f);
                toe=Quaternion.AngleAxis(-18,Vector3.forward)*toe;
                leg.fit=defensiveLean;
            }else if(attack){
                var plant=new Vector3(hip.x-.072f,ankle.y-floorY,hip.z+sign*.053f);
                if(steps.weight>0)plant=Vector3.Lerp(plant,steps.Foot(side).target+Vector3.up*ankle.y,steps.weight);
                target=plant;
                guide=toe;
                if(currentMove.leg==side+1){
                    StrikeLeg(hip,sign,a+b,out var k,out var foot,out var toes);
                    target=Vector3.Lerp(plant,foot,moveLoad);
                    toe=Vector3.Slerp(toe,toes,moveLoad);
                    guide=Vector3.Lerp(guide,(k-hip).normalized,moveLoad);
                }else{
                    // The scanned knee is reconstructed from the final ankle
                    // and pivot direction below. Only lock the anchor here.
                    Vector3 hinge=default;
                    BraceFoot(ref target,ref hinge);
                    guide=toe=Quaternion.AngleAxis(SupportTurn(sign),Vector3.up)*toe;
                }
                leg.fit=Ramp(0,.37f,moveLoad);
            }else{
                // Sole vertices sampled from the raw walk still carry the
                // donor's heel lift. Use the same rocker as the hip solver
                // so the shoe cannot inject a second impulse into the shin.
                target=FootMark(side,ankle.y,out float roll);
                target.y-=floorY;
                guide=new Vector3(1,0,sign*.09f);
                toe=Quaternion.AngleAxis(roll,Vector3.Cross(guide,Vector3.up))*guide.normalized;
                leg.fit=walk;
            }
            var line=target-hip;
            float length=line.magnitude;
            if(length<.01f){leg.fit=0;return;}
            var along=line/length;
            var bend=Vector3.ProjectOnPlane(guide,along);
            if(bend.sqrMagnitude<.0001f)bend=Vector3.ProjectOnPlane(Vector3.up,along);
            float d=Mathf.Clamp(attack||pull?length:WalkingReach(length,a+b),Mathf.Abs(a-b)+.002f,a+b-.002f);
            float u=(d*d+a*a-b*b)/(2*d);
            float h=Mathf.Sqrt(Mathf.Max(0,a*a-u*u));
            leg.fittedKnee=hip+along*(u+a/(a+b)*(length-d))+bend.normalized*h;
            leg.fittedFoot=target;
            var shin=target-leg.fittedKnee;
            if(attack&&currentMove.leg==side+1){
                // The ball of the foot can reach away from the shin, but the
                // instep cannot rotate back through it as the knee extends.
                float anklePitch=Mathf.Atan2(shin.x,-shin.y)*Mathf.Rad2Deg;
                float toePitch=Mathf.Atan2(toe.y,toe.x)*Mathf.Rad2Deg;
                float tilt=Mathf.Clamp(toePitch,anklePitch-42,anklePitch+30)-toePitch;
                toe=Quaternion.AngleAxis(tilt*moveLoad,Vector3.forward)*toe;
            }
            var rotation=Quaternion.LookRotation(-toe,Vector3.up)*Quaternion.Inverse(Quaternion.LookRotation(-axis,Vector3.up));
            leg.fittedTurn=rotation;
            leg.fittedShin=Quaternion.FromToRotation(rotation*(ankle-bindPoints[j+1]),shin)*rotation;
            leg.fittedShoe=Matrix4x4.TRS(target-rotation*ankle,rotation,Vector3.one);
        }
        Vector3 DressedKnee(int side)=>Vector3.Lerp(hingeKnee[side]+support[side].knee,
            support[side].fittedKnee,support[side].fit);
        Vector3 DressedAnkle(int side)=>Vector3.Lerp(hingeAnkle[side]+support[side].ankle,
            support[side].fittedFoot,support[side].fit);
        static float CuffTurn(float y)=>Ramp(.064f,.182f,y);
        // The fighter faces local +X. A planted boot's nearly vertical,
        // reversed or limb-parallel toe axis cannot reliably identify the
        // knee's bending plane. Retain the forward guide in those cases.
        // This does not rotate a boot or override the observed authored bend.
        static Vector3 KneeToeGuide(Vector3 toe,Vector3 axis,float lean){
            var facing=Vector3.ProjectOnPlane(Vector3.right,axis);
            float full=toe.sqrMagnitude;
            toe.y=0;
            float horizontal=toe.sqrMagnitude/Mathf.Max(1e-8f,full);
            if(horizontal<.015f||toe.sqrMagnitude<1e-8f)return facing;
            toe.Normalize();
            float forwardTrust=Ramp(-.05f,.35f,Vector3.Dot(toe,Vector3.right));
            var projected=Vector3.ProjectOnPlane(toe,axis);
            float projectionTrust=Ramp(.006f,.09f,projected.sqrMagnitude);
            float trust=Ramp(.015f,.18f,horizontal)*forwardTrust*projectionTrust;
            if(trust<=0)return facing;
            return Vector3.Lerp(facing,projected.normalized,lean*trust);
        }
        // The head stabilizer runs after FitStance. Feeding its late
        // correction back into the planted hips adds a one-frame kick.
        // Keep it above the waist during walking and restore it for strikes.
        Vector3 Pelvis(int side)=>shift+strideHip[side]+Vector3.up*heightFit+
            torsoCorrection*(.34f*(1-travelling*standing))+
            Vector3.right*(side==0?-1:1)*(measured.support+.0013f*take.hip)-take.chest*.29f;
        Vector3 LegOffset(int side,float y,float hip,float bend){
            return LegOffset(side,y,hip,bend,Pelvis(side));
        }
        Vector3 LegOffset(int side,float y,float hip,float bend,Vector3 pivotOffset){
            ref readonly var leg=ref support[side];
            float boot=1-hip-bend;
            // The weights form a partition of unity even on a deep lunge.
            return leg.ankle*boot+pivotOffset*hip*(1-Ramp(.78f,1.17f,y))+leg.knee*bend;
        }
        Vector3 LimbPoint(Vector3 p,Vector3 restPoint,float arm,float hand,float pelvis,float bend){
            if(arm!=0){
                Matrix4x4 m=arm<0?rightArm:leftArm;
                Vector3 v=m.MultiplyPoint3x4(p);
                if(hand>0)v=Vector3.LerpUnclamped(v,(arm<0?rightHand:leftHand).MultiplyPoint3x4(p),hand);
                float span=Mathf.Abs(restPoint.x);
                int joint=arm<0?12:6;
                v+=(arm<0?rBend:lBend)*Ramp(Mathf.Abs(bindPoints[joint].x),Mathf.Abs(bindPoints[joint+1].x),span)*(1-hand);
                return Vector3.LerpUnclamped(upper.MultiplyPoint3x4(p),v,Mathf.Abs(arm));
            }
            var foot=support[restPoint.x<0?0:1];
            if(foot.sweeping&&restPoint.y<.91f)
                p=Vector3.LerpUnclamped(p,foot.sweep.MultiplyPoint3x4(p),clip==1?Ramp(.39f,.16f,restPoint.y):Ramp(.91f,.64f,restPoint.y));
            return Vector3.LerpUnclamped(p,upper.MultiplyPoint3x4(p),Ramp(.78f,1.17f,restPoint.y))+
                LegOffset(restPoint.x<0?0:1,restPoint.y,pelvis,bend);
        }
    }
}
