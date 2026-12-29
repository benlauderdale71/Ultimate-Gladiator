using System.Collections.Generic;
using UnityEngine;

namespace Gladiators
{
    internal sealed partial class FighterView
    {
        // All corrections live in the fighter's unmirrored frame (+X forward).
        // The exact damped oscillator solution is independent of render frequency.
        internal struct Spring {
            public float value,speed;
            public void Push(float impulse){speed=Mathf.Clamp(speed+impulse,-1650,1650);}
            public void Step(float goal,float frequency,float damping,float dt){
                if(dt<=0)return;
                float x=value-goal,c=Mathf.Cos(frequency*dt),s=Mathf.Sin(frequency*dt);
                float y=(speed+damping*x)/frequency,decay=Mathf.Exp(-damping*dt);
                value=goal+decay*(x*c+y*s);
                speed=decay*((y*frequency-damping*x)*c-(x*frequency+damping*y)*s);
            }
        }
        Spring spine,neck,sink,twist,deflection,braceHand;
        Vector3 wear;
        Vector2 gaze;
        internal Vector3 Wear=>wear;
        internal float lookHeight;
        internal void BeginRound(){
            resistanceTime=resistanceGain=0;
            airPhase=fighter.number*.874f;
            inhale=focusLoad=exhale=flinch=lidResponse=0;
            drapeReadyPose=false;clothPath=clothRate=Vector3.zero;
            walkFit=0;
            support[0].fit=support[1].fit=0;
            if(plates!=null)foreach(var plate in plates)plate.Reset();
            priorGuard=Vector3.zero;
            fieldBody?.ResetDrape();
            if(anatomy){
                System.Array.Clear(armPole,0,armPole.Length);
                System.Array.Clear(armVelocity,0,armVelocity.Length);
                ResetGrasps();shieldShift=Vector3.zero;crestReady=false;
            }
            stripsLive=tabReady=false;priorAnchor=Vector3.zero;ResetDynamics();wear=Vector3.zero;gaze=Vector2.zero;
        }
        // A phase integral keeps the ribs, nostrils and jaw in sync even
        // when fatigue and attack intensity change late in a long fight.
        float airPhase,inhale,exhale,focusLoad,flinch,lidResponse;
        Vector3 clothPath,clothRate,oldFloorPoint;
        bool drapeReadyPose;
        Vector3 ClothRoot=>filmOpponent!=null&&drapeReadyPose?
            new Vector3(clothPath.x,floorY,clothPath.z):new Vector3(floorX,floorY,0);

        void PerformanceClock(Combatant actor,float age,float dt){
            if(dt<=0)return;
            float step=Mathf.Min(dt,.10f);
            bool conscious=actor==null||actor.hp>0;
            var move=actor?.attack;
            var incoming=filmOpponent?.attack;
            float stress=conscious?Mathf.Clamp01(.65f*filmWear+.42f*effort+
                (actor!=null?.31f*(1-actor.hp*.01f):0)):0;
            float rate=2.12f+Mathf.Clamp((fighter.stats.agility-65)*.008f,-.23f,.22f);
            if(conscious)airPhase=Mathf.Repeat(airPhase+step*(rate+1.87f*stress),Mathf.PI*2);
            float drive=move==null?0:Ramp(move.hit-5,move.hit,age)*Ramp(move.hit+10,move.hit,age);
            exhale=Mathf.Lerp(exhale,drive,1-Mathf.Exp(-step*(drive>exhale?38:13)));
            float breath=conscious?Mathf.Sin(airPhase)*(.72f+.28f*stress)-.55f*exhale:0;
            inhale=Mathf.Lerp(inhale,breath,1-Mathf.Exp(-step*26));
            float attention=incoming==null||!conscious?0:Ramp(0,Mathf.Max(1,incoming.hit*.61f),incoming.age)*
                Ramp(incoming.hit+6,incoming.hit,incoming.age);
            focusLoad=Mathf.Lerp(focusLoad,attention,1-Mathf.Exp(-step*23));
            flinch*=Mathf.Exp(-step*12);
            lidResponse=Mathf.Lerp(lidResponse,conscious?Mathf.Clamp01(flinch+.12f*attention+.08f*exhale):1,
                1-Mathf.Exp(-step*(conscious?40:6)));

            // Integrate true ground displacement in the wearer's frame. Turning
            // about a fixed point cannot impart a fictitious fabric impulse.
            if(filmOpponent==null){drapeReadyPose=false;clothRate=Vector3.zero;return;}
            var axis=Quaternion.AngleAxis(filmAxis,Vector3.up);
            var point=axis*root.localPosition;
            var delta=point-oldFloorPoint;oldFloorPoint=point;
            if(!drapeReadyPose||delta.sqrMagnitude>.36f||dt>.15f){
                clothPath=clothRate=Vector3.zero;drapeReadyPose=true;
            }else{
                var local=root.InverseTransformVector(Quaternion.Inverse(axis)*delta);
                local.y=0;
                clothPath+=local;
                clothRate=Vector3.Lerp(clothRate,Vector3.ClampMagnitude(local/dt,4),1-Mathf.Exp(-step*26));
            }
        }
        Vector4 ExpressionPulse=>new Vector4(inhale,exhale,focusLoad,Mathf.Clamp01(flinch));
        void UpdateExpression(float dt){
            // Short eye movements with a dwell between targets. Keep the
            // displacement in millimetres so different eye spacing is safe.
            float cycle=(time+.171f*fighter.number)*.88f;
            float beat=Mathf.Floor(cycle);
            float dx=.91f*Mathf.Sin(beat*5.91f+fighter.Rig*1.14f);
            float dy=.41f*Mathf.Sin(beat*2.91f+fighter.Rig*1.72f);
            var threat=filmOpponent?.attack;
            float level=threat==null?0:threat.line==3?-.86f:threat.line==1?.16f:-.29f;
            var aim=new Vector2(dx*(1-.83f*focusLoad)+.25f*focusLoad*filmPivot,
                Mathf.Clamp(dy*(1-.74f*focusLoad)+lookHeight+level*focusLoad,-1.55f,1.55f));
            // Acquire the leading hand quickly, then settle as it withdraws.
            // A fast glance should not pull the eyes down for all of recovery.
            float tracking=threat==null?0:1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(threat.hit,threat.total,threat.age));
            aim.y=Mathf.Clamp(aim.y-(1-tracking)*level*focusLoad,-1.55f,1.55f);
            gaze=Vector2.LerpUnclamped(gaze,aim,1-Mathf.Exp(-(27+22*tracking)*dt));
            skin.SetVector("_ExpressionPulse",ExpressionPulse);
            skin.SetVector("_FocusOffset",new Vector4(gaze.x,gaze.y,0,0));
            skin.SetVector("_WearZones",wear*(blood>0?Mathf.Min(1,blood*4):0));
        }
        Matrix4x4 upper,skull;
        bool dynamicPose;
        readonly List<int>[] soles={new List<int>(),new List<int>()};
        readonly Vector3[] soleCenters=new Vector3[2];
        Vector2[] influence;
        internal Vector3 Sole(int side)=>root.TransformPoint(soleCenters[side]);
        internal float Brace=>sink.value;
        internal float GripRecoil=>deflection.value;
        internal float GuardCompression=>braceHand.value;
        internal float HeadPitch=>neck.value;
        internal float BodyPitch=>spine.value;
        internal float BodyTurn=>twist.value;
        // Project the attacker's authored path into the defender's frame.
        // A straight thrust has little lateral torque. A descending cut
        // compresses the stance while a rising contact lifts the chin.
        static Vector2 ContactLine(Duel.ContactReport hit){
            if(hit.ranged||hit.source==null)return Vector2.zero;
            int id=hit.source.fighter.Rig;
            bool weapon=hit.special||hit.finisher?hit.pose==6||hit.pose==10:hit.key=='d';
            if(!weapon){
                bool low=hit.key=='s'&&Duel.LowSecondary(id);
                return new Vector2(hit.key=='a'?-.33f:.28f,low?-.22f:hit.pose==5?.35f:0);
            }
            var stroke=strokes[id];
            var line=stroke.exit-stroke.load;
            if((hit.beat&1)!=0&&(id==11||id==14||id==19))line.z=-line.z;
            float vertical=hit.pose==10?Mathf.Min(-52,line.y):line.y;
            return Vector2.ClampMagnitude(new Vector2(-line.z,vertical)/88,1);
        }

        void MapBody(){
            influence=new Vector2[rest.Length];
            for(int i=0;i<rest.Length;i++){
                var p=rest[i];
                if(p.y<.025f)soles[p.x<0?0:1].Add(i);
                float face=joints[i*4]==headIndex?1:0;
                if(fighter.Rig==3){
                    // The fur and beard cross the neck. Retain their actual
                    // partial attachment through a head turn.
                    face=0;
                    for(int j=i*4;j<i*4+4;j++)
                        if(joints[j]==headIndex)face+=weights[j]*(1f/255);
                }
                float collar=Ramp(eyePoint.y-.235f,eyePoint.y-.10f,p.y);
                float head=Mathf.Max(face,collar*Ramp(.178f,.109f,Mathf.Abs(p.x)));
                influence[i]=new Vector2(Ramp(.78f,1.17f,p.y),head);
            }
            BindMotion();
            foreach(var foot in soles)if(foot.Count<8)throw new System.IO.InvalidDataException("Sole "+fighter.title);
        }
        void MeasureFeet(){
            for(int side=0;side<2;side++){
                if(bindPoints!=null&&!sourcePose){LocateSole(side);continue;}
                float low=10;
                foreach(int i in soles[side])low=Mathf.Min(low,points[i].y);
                float sum=0,x=0,z=0;
                foreach(int i in soles[side]){
                    var p=points[i];
                    // Smooth the contribution as heel and toe vertices enter
                    // or leave the existing contact band. A linear weight has
                    // a slope discontinuity at both ends and can nudge the
                    // visual sole center as the boot rolls.
                    float band=Mathf.Clamp01(1-(p.y-low)/.044f);
                    float w=band*band*(3-2*band);
                    x+=w*p.x;z+=w*p.z;sum+=w;
                }
                soleCenters[side]=new Vector3(x/sum,low,z/sum);
            }
        }
        internal void ResetDynamics(){
            ResetAction();
            RelaxFabric(1);clothSway=default;lastSpeed=flow=0;
            trackingHair=false;trackingHead=false;torsoCorrection=Vector3.zero;
            spine=neck=sink=twist=deflection=braceHand=default;
            dynamicPose=false;
            upper=skull=Matrix4x4.identity;
        }
        internal void Respond(Duel.ContactReport hit,bool defending){
            float force=Mathf.Clamp(.48f+.024f*hit.damage+.011f*hit.absorbed+
                (hit.finisher?.25f:0),.42f,1.35f);
            BeginResistance(hit,defending,force);
            if(!defending){
                // A parried swing recoils harder than an unopposed cut.
                if(!hit.ranged&&(hit.parried||hit.blocked)){
                    deflection.Push((hit.parried?513:222)*force);
                    spine.Push(hit.parried?118:44);twist.Push(hit.parried?-132:-57);
                }
                return;
            }
            if(!hit.blocked&&hit.damage>0){
                int zone=hit.zone=="HEAD"?0:hit.zone=="LEGS"?2:1;
                wear[zone]=Mathf.Clamp01(wear[zone]+hit.damage*.028f);
            }
            flinch=Mathf.Max(flinch,(hit.blocked?.24f:hit.zone=="HEAD"?1.62f:.68f)*force);
            Vector2 line=ContactLine(hit);
            float across=line.x,down=-line.y;
            if(hit.armored)force*=.32f;
            else if(hit.chain>1&&!hit.blocked)force*=1+.055f*Mathf.Min(3,hit.chain-1);
            HitAction(hit,force);
            force*=Mathf.Clamp(1.14f-fighter.stats.armor*.0026f,.81f,1.12f);
            if(hit.blocked){
                float brace=hit.parried?.42f:.79f;
                braceHand.Push((gear.HasShield?2750:1980)*brace*force);
                spine.Push(91*brace*force);neck.Push(-44*brace*force);
                sink.Push((485+218*down)*brace*force);
                twist.Push(156*across*brace*force);
            }else if(hit.zone=="HEAD"){
                neck.Push((342-136*down)*force);spine.Push((112-80*down)*force);
                twist.Push((225*across-28)*force);sink.Push(321*Mathf.Max(0,down)*force);
            }else if(hit.zone=="LEGS"){
                sink.Push((1250+166*down)*force);spine.Push(-91*force);neck.Push(60*force);
                twist.Push(-155*across*force);
            }else{
                spine.Push((-147-58*down)*force);neck.Push((87-46*down)*force);
                sink.Push((704+265*down)*force);twist.Push((43+247*across)*force);
            }
        }
        internal void Drive(Combatant actor,float age,float dt){
            PerformanceClock(actor,age,dt);
            if(actor==null||classic||illustrated||actor.hp<=0){
                if(engaged||dynamicPose)ResetDynamics();
                return;
            }
            Choreograph(actor,age,dt);
            var attack=actor.attack;
            float pulse=0,rotation=0,drop=0;
            if(attack!=null&&!attack.ranged){
                // Shift weight back while loading the strike, then rotate
                // through the nearest contact. The feet remain independent.
                for(int i=0;i<attack.Count;i++){
                    float t=age-attack.Beat(i);
                    float spacing=i==0?attack.Beat(0):attack.Beat(i)-attack.Beat(i-1);
                    float windup=Mathf.Min(6,spacing*.67f);
                    float load=Ramp(-windup-2,-windup,t)*(1-Ramp(-windup,-1,t));
                    float drive=Ramp(-windup,-1,t)*(1-Ramp(0,5,t));
                    pulse+=drive-.55f*load;
                    rotation+=(i%2==0?1:-1)*(drive-.8f*load);
                }
                float weight=attack.finisher!=null?1.2f:attack.special!=null?1:
                    attack.key=='a'?.48f:attack.key=='s'?.71f:.95f;
                pulse*=weight;rotation*=weight;
                if(attack.key=='s'&&attack.special==null&&attack.finisher==null){
                    string move=fighter.moves[1];
                    if(move=="Kick"||move=="Boot"||move=="Knee")pulse*=-.68f;
                }
                drop=7*Mathf.Abs(pulse);
            }
            float run=Mathf.Clamp(actor.vx*actor.direction/Mathf.Max(.1f,fighter.speed),-1,1);
            float lean=actor.dash>0?2.5f:actor.blocking?1.4f:1.48f*run;
            float torque=2.6f+.017f*fighter.stats.strength;
            deflection.Step(0,28,17,dt);
            braceHand.Step(0,24,19,dt);
            spine.Step(-lean-2.7f*pulse,24,24,dt);
            neck.Step(.48f*lean+.96f*pulse,31,21,dt);
            twist.Step(torque*rotation,25,21,dt);
            sink.Step(drop+(actor.blocking?15:0),22,20,dt);
            dynamicPose=engaged||Mathf.Abs(spine.value)+Mathf.Abs(neck.value)+Mathf.Abs(twist.value)+Mathf.Abs(sink.value)>.002f;
        }
        static Matrix4x4 Around(Vector3 point,Quaternion q,Vector3 translation){
            return Matrix4x4.TRS(point+translation-q*point,q,Vector3.one);
        }
        Vector3 headTarget,headFollow,headVelocity,headCorrection,torsoCorrection,carriedHead,displayHead;
        bool trackingHead;
        // Follow the moving target with a critically damped mass. Integrating
        // a linear ramp instead of a held sample keeps the lag consistent on
        // 30, 60 and 120 Hz displays. Keep the neck inside a short range.
        void BalanceHead(float dt){
            bool striking=clip>=4&&clip<=8||clip==12||clip==13;
            Vector3 correction=skull.MultiplyVector(capturedOffset);
            Vector3 target=skull.MultiplyPoint3x4(pose[headIndex].MultiplyPoint3x4(eyePoint))+correction;
            if(!trackingHead||dt>.12f){
                trackingHead=true;
                displayHead=carriedHead=headTarget=headFollow=target;
                headVelocity=Vector3.zero;headCorrection=correction;
            }else if(dt<=0){
                // A paused presentation can still be reposed. Translate the
                // spring reference with that zero-time edit, preserving its
                // existing offset and momentum. Do not treat the edit as
                // physical target velocity on the first resumed frame.
                headFollow+=target-headTarget;
                headTarget=target;
                carriedHead=target-correction+headCorrection;
            }else{
                // If lag builds on a fast return, start catching up before the
                // spine reaches its travel limit. A hard stop there caused a
                // single-frame jump on the Immortal's second spear thrust.
                float tension=Ramp(.176f,.29f,headCorrection.magnitude);
                float omega=30.5f-7*rhythm[fighter.Rig].pause+9*tension;
                Vector3 speed=(target-headTarget)/dt;
                Vector3 offset=headFollow-headTarget+speed*(2/omega);
                Vector3 slope=headVelocity-speed+omega*offset;
                float decay=Mathf.Exp(-omega*dt);
                headFollow=target-speed*(2/omega)+(offset+slope*dt)*decay;
                headVelocity=speed+(headVelocity-speed-omega*slope*dt)*decay;
                headTarget=target;
                Vector3 delta=headFollow-target;
                // Absorb fast reversals at the hips and chest before solving
                // the neck. Limit displacement from the original track.
                Vector3 residual=correction+delta*.96f;
                const float radius=.275f;
                float ratio=residual.sqrMagnitude/(radius*radius);
                headCorrection=residual/Mathf.Sqrt(Mathf.Sqrt(1+ratio*ratio));
                // Full-body entries can reverse faster than the prior clip
                // releases. Carry excess travel into subsequent frames using
                // a smooth speed limit in metres per second. The chest shares
                // the correction and the hand solver retains the contact.
                Vector3 basePoint=target-correction;
                Vector3 stride=basePoint+headCorrection-carriedHead;
                float distance=stride.magnitude;
                const float onset=1.70f,band=.97f;
                if(distance>dt*onset){
                    float excess=(distance/dt-onset)/band;
                    float span=dt*(onset+band*(1-Mathf.Exp(-excess)));
                    Vector3 next=carriedHead+stride*(span/distance);
                    // Share any remaining excess across chest and pelvis. Never
                    // add to neck extension when the weapon changes direction.
                    // Unwind the pelvis over several ticks. Projecting onto a
                    // fixed sphere in a single tick snaps at extreme extension.
                    Vector3 lag=next-basePoint;
                    var overflow=Vector3.ClampMagnitude(lag,.314f)-lag;
                    headCorrection=lag+Vector3.ClampMagnitude(overflow,dt*.37f);
                }
                // Integrate the final speed-limited trajectory as a linear ramp.
                // This removes the sharp acceleration when the limit releases
                // without feeding a delayed head back into the contact solve.
                var sample=basePoint+headCorrection;
                // Fast light guards recover sooner. Broad, loaded stances
                // distribute shoulder reversals over a little more time.
                // Deep spring returns need more time for the eyes to settle
                // while the hips reverse. The support profile sets the damping.
                float recovery=striking?Ramp(42,48,style.land):0;
                // Carry the mass of the Corinthian helmet through a reversal.
                // The same linear-ramp integration handles variable frame rates.
                float helmetLoad=fighter.Rig==0&&striking?.82f:1;
                float k=dt*helmetLoad*(striking?.83f-.18f*recovery:1)*Mathf.Lerp(47,37,Mathf.InverseLerp(16,48,style.land)),fade=Mathf.Exp(-k);
                float weight=k<.001f?1-k*.5f:(1-fade)/k;
                displayHead=sample+(displayHead-carriedHead)*fade-(sample-carriedHead)*weight;
                carriedHead=sample;
            }
            // The chest takes most of the correction. Carry the hands with
            // it, but leave the intended line of contact at the hit beat.
            var settling=displayHead-carriedHead;
            float length=settling.magnitude;
            // During a cut the chest carries the extra displacement. Increasing
            // the travel budget here avoids pinning the head to its hard stop.
            float onsetDistance=striking?.054f+.009f*Ramp(42,48,style.land):.032f;
            float allowance=striking?.033f+.008f*Ramp(42,48,style.land):.014f;
              if(fighter.Rig==0&&striking){onsetDistance+=.009f;allowance+=.009f;}
            if(length>onsetDistance){
                float eased=onsetDistance+allowance*(1-Mathf.Exp(-(length-onsetDistance)/allowance));
                settling*=eased/length;
            }
            var follow=headCorrection+settling;
            torsoCorrection=follow-Vector3.ClampMagnitude(follow*.35f,.028f);
            upper=Matrix4x4.Translate(torsoCorrection)*upper;
            skull=Matrix4x4.Translate(follow)*skull;
        }
        void PositionBody(float dt){
            FitStance(dt);
            if(!dynamicPose)return;
            var hip=pose[0].MultiplyPoint3x4(pivot);
            var hinge=pose[headIndex].MultiplyPoint3x4(eyePoint+new Vector3(0,-.121f,.073f));
            var chest=Quaternion.Euler(-take.chest.z*87,turn+Mathf.Clamp(twist.value,-6,6),waist-take.chest.x*90+Mathf.Clamp(spine.value,-6,6));
            upper=Around(hip,chest,shift+Vector3.up*(heightFit-.001f*Mathf.Clamp(sink.value,-3,38)));
            skull=upper*Around(hinge,Quaternion.Euler(-take.gaze.z*130,-turn*.84f-twist.value*.41f,look-take.gaze.x*154+Mathf.Clamp(neck.value,-8,9)),Vector3.zero);
            if(engaged){BalanceHead(dt);SetArms(dt);}
            else for(int j=0;j<4;j++)pose[bones+j]=upper*pose[bones+j];
        }
        Vector3 PoseAnchor(Vector3 p,int bone,Vector3 bind){
            if(!dynamicPose)return p;
            if(bone==headIndex)return skull.MultiplyPoint3x4(p);
            float torso=Ramp(.78f,1.17f,bind.y);
            if(!engaged)return Vector3.LerpUnclamped(p,upper.MultiplyPoint3x4(p),torso);
            var limb=Anatomy(bind);
            var posed=LimbPoint(p,bind,limb.x,limb.y,limb.z,limb.w);
            int side=bind.x<0?0:1;
            ref var leg=ref support[side];
            if(leg.fit>0){
                int index=side==0?15:9;
                if(bone==landmarks[index+2]&&bind==bindPoints[index+2])return Vector3.Lerp(posed,leg.fittedFoot,leg.fit);
                if(bone==landmarks[index+1]&&bind==bindPoints[index+1])return Vector3.Lerp(posed,leg.fittedKnee,leg.fit);
            }
            return posed;
        }
        // Mesh normals are directions, not lengths. A blended normal can
        // collapse during a turn or cuff/sole transition; preserve a valid
        // direction before downstream surface subdivision and strand anchoring.
        static Vector3 PoseNormal(Vector3 candidate,Vector3 fallback){
            float lengthSq=candidate.sqrMagnitude;
            if(lengthSq>1e-10f)return candidate/Mathf.Sqrt(lengthSq);
            float fallbackSq=fallback.sqrMagnitude;
            return fallbackSq>1e-10f?fallback/Mathf.Sqrt(fallbackSq):Vector3.up;
        }
        // Walk animation supplies a cross-section for each leg. After the
        // plant solver moves the knee and ankle, the original tilted section
        // can become almost parallel to the new centre line. Transport the
        // fitted rings to the posed bones while retaining the original soles.
        const int WalkLevels=45;
        readonly Matrix4x4[] walkRings=new Matrix4x4[2*WalkLevels];
        Matrix4x4 beltFrame;
        // Transport a horizontal cross-section as a rigid unit. Blending two
        // skin matrices on the inside of a deep twist can collapse the waist.
        // The line between anatomical centres is shared by skin and equipment.
        static void WaistSection(Vector3 bindHip,Vector3 bindChest,Vector3 hip,Vector3 chest,
            Quaternion low,Quaternion high,float height,out Quaternion rotation,out Vector3 offset){
            float u=Mathf.Clamp01((height-bindHip.y)/Mathf.Max(.001f,bindChest.y-bindHip.y));
            float w=u*u*(3-2*u);
            float t=Quaternion.Dot(low,high)<0?-w:w;
            rotation=new Quaternion(low.x*(1-w)+high.x*t,low.y*(1-w)+high.y*t,
                low.z*(1-w)+high.z*t,low.w*(1-w)+high.w*t).normalized;
            offset=Vector3.LerpUnclamped(hip,chest,u)-rotation*Vector3.LerpUnclamped(bindHip,bindChest,u);
        }
        struct WaistVertex {
            internal int index,row;
            internal float mix,fit;
        }
        WaistVertex[] waistVertices;
        const int WaistSteps=64;
        readonly Matrix4x4[] waistRings=new Matrix4x4[WaistSteps+1];
        void BindWaist(){
            // Cache a compact list. A stationary body needs no second walk
            // over the thousands of vertices in the head, hands and boots.
            var list=new List<WaistVertex>();
            float hip=.5f*(bindPoints[9].y+bindPoints[15].y);
            float top=bindPoints[3].y;
            for(int i=0;i<rest.Length;i++){
                var p=rest[i];
                float fit=Ramp(hip-.137f,hip+.025f,p.y)*Ramp(top+.016f,top-.117f,p.y)
                    *Ramp(.388f,.259f,Mathf.Abs(p.x))*(1-Mathf.Abs(articulation[i].x));
                if(fit<=0)continue;
                float line=Mathf.Clamp01((p.y-hip+.14f)/(top-hip+.16f))*WaistSteps;
                int row=Mathf.Min(WaistSteps-1,(int)line);
                list.Add(new WaistVertex{index=i,row=row,mix=line-row,fit=fit});
            }
            waistVertices=list.ToArray();
        }
        void FitWaist(Vector3 baseHip,Vector3 hip,Vector3 chest,Quaternion low){
            var baseChest=bindPoints[3];
            var high=Orientation(upper*pose[landmarks[3]],low);
            // A hard yaw reversal should turn the pelvis with the rib cage,
            // rather than wind a full half-turn through the lumbar region.
            low=Quaternion.RotateTowards(high,low,78);
            if(fighter.Rig==2){
                WaistSection(baseHip,baseChest,hip,chest,low,high,.991f,out var turn,out var position);
                beltFrame=Matrix4x4.TRS(position,turn,Vector3.one);
            }
            for(int r=0;r<=WaistSteps;r++){
                float y=baseHip.y-.14f+(baseChest.y-baseHip.y+.16f)*(r/(float)WaistSteps);
                WaistSection(baseHip,baseChest,hip,chest,low,high,y,out var q,out var offset);
                waistRings[r]=Matrix4x4.TRS(offset,q,Vector3.one);
            }
            if(waistVertices==null)BindWaist();
            for(int k=0;k<waistVertices.Length;k++){
                ref readonly var cut=ref waistVertices[k];
                var m=Blend(waistRings[cut.row],waistRings[cut.row+1],cut.mix);
                int i=cut.index;
                points[i]=Vector3.LerpUnclamped(points[i],m.MultiplyPoint3x4(dressed[i]),cut.fit);
                normals[i]=PoseNormal(Vector3.LerpUnclamped(normals[i],m.MultiplyVector(normal[i]),cut.fit),normal[i]);
            }
        }
        float walkFit;
        void FitWalkingLegs(){
            if(sourcePose||!engaged||fieldBody!=null||bindPoints==null)return;
            walkFit=Mathf.MoveTowards(walkFit,clip==1?1:0,Mathf.Max(0,skinDelta)*10);
            bool fitLegs=walkFit>0||support[0].fit>0||support[1].fit>0;
            if(!fitLegs&&clip==11)return;
            Vector3 P(int i)=>PoseAnchor(Joint(i),landmarks[i],bindPoints[i]);
            var rootBind=(bindPoints[9]+bindPoints[15])*.5f;
            var center=(P(9)+P(15))*.5f;
            var across=P(9)-P(15);
            var torso=P(3);
            var up=torso-center;
            // The belt bears weight on the iliac crest. It follows the
            // hip line, taking only part of the upper body's forward lean.
            var level=Vector3.Lerp(Vector3.up,up.normalized,.26f);
            var rear=Vector3.Cross(across,level);
            var backAxis=Vector3.Cross(across,up);
            if(rear.sqrMagnitude<.00001f||backAxis.sqrMagnitude<.00001f)return;
            var pelvis=Quaternion.LookRotation(rear,level);
            var spineFrame=Quaternion.LookRotation(backAxis,up);
            if(!fitLegs){
                FitWaist(rootBind,center,torso,pelvis);
                return;
            }
            for(int s=0;s<2;s++){
                int j=s==0?15:9;
                var ha=bindPoints[j];var ka=bindPoints[j+1];var fa=bindPoints[j+2];
                var hb=P(j);var kb=P(j+1);var fb=P(j+2);
                ref var leg=ref support[s];
                if(leg.fit>0){kb=leg.fittedKnee;fb=leg.fittedFoot;}
                var thigh=Quaternion.FromToRotation(pelvis*(ka-ha),kb-hb)*pelvis;
                var shin=Quaternion.FromToRotation(pelvis*(fa-ka),fb-kb)*pelvis;
                if(leg.fit>0)shin=leg.fittedShin;
                for(int r=0;r<WalkLevels;r++){
                    float y=r/32f;
                    float t=y<ka.y?Mathf.InverseLerp(fa.y,ka.y,y):Mathf.InverseLerp(ka.y,ha.y,y);
                    var a=y<ka.y?Vector3.Lerp(fa,ka,t):Vector3.Lerp(ka,ha,t);
                    var b=y<ka.y?Vector3.Lerp(fb,kb,t):Vector3.Lerp(kb,hb,t);
                    float belt=Ramp(leg.fit>0?ha.y-.182f:ka.y+.02f,ha.y+.035f,y);
                    var q=Quaternion.Slerp(shin,thigh,Ramp(ka.y-.086f,ka.y+.09f,y));
                    if(leg.fit>0)q=Quaternion.Slerp(leg.fittedTurn,q,CuffTurn(y));
                    q=Quaternion.Slerp(q,pelvis,belt);
                    // A single waist frame keeps the two hips sewn together.
                    float back=Ramp(rootBind.y,bindPoints[3].y,y);
                    q=Quaternion.Slerp(q,spineFrame,back);
                    var offset=Vector3.Lerp(b-q*a,center-q*rootBind,belt);
                    offset+=back*(torso-center-q*(bindPoints[3]-rootBind));
                    walkRings[s*WalkLevels+r]=Matrix4x4.TRS(offset,q,Vector3.one);
                }
            }
            if(walkMap==null)BindWalkingLegs();
            walkWorkers=walkMap.Length>=4000?meshWorkers:1;
            if(walkWorkers==1)WalkRange(0);
            else meshTeam.For(walkWorkers,walkJob??(walkJob=WalkRange));
            if(clip!=11)FitWaist(rootBind,center,torso,pelvis);
        }
        // The template dimensions, binding weights and shared seam
        // memberships are invariant over every stride of this performer.
        struct WalkSample {internal int index,side,row;internal float f,share,fit,sole;}
        WalkSample[] walkMap;
        int walkWorkers;
        System.Action<int> walkJob;
        void BindWalkingLegs(){
            bool robe=fighter.Rig==17;
            float bottom=robe?.076f:.162f;
            var samples=new System.Collections.Generic.List<WalkSample>();
            for(int i=0;i<rest.Length;i++){
                var p=rest[i];
                if(p.y>=1.26f||Mathf.Abs(p.x)>.418f)continue;
                float fit=Ramp(1.26f,1.012f,p.y)*Ramp(.418f,.293f,Mathf.Abs(p.x))*(1-Mathf.Abs(articulation[i].x));
                if(fit<=0)continue;
                float shared=sharedSupport==null?0:sharedSupport[i];
                if(robe)shared=Mathf.Max(shared,.5f*Ramp(.141f,0,Mathf.Abs(p.x))*Ramp(.046f,.101f,p.z));
                float h=Mathf.Max(0,p.y*32);
                int row=(int)h;
                samples.Add(new WalkSample{index=i,side=p.x<0?0:1,row=row,f=h-row,share=shared,fit=fit,
                    sole=Ramp(bottom,robe?.118f:.325f,p.y)});
            }
            walkMap=samples.ToArray();
        }
        void WalkRange(int batch){
            int stop=(batch+1)*walkMap.Length/walkWorkers;
            for(int a=batch*walkMap.Length/walkWorkers;a<stop;a++){
                ref readonly var item=ref walkMap[a];
                int side=item.side,i=item.index;
                float fit=support[side].fit;
                fit=(fit>0?fit:walkFit*item.sole)*item.fit;
                if(fit<=0)continue;
                int k=side*WalkLevels+item.row;
                var m=Blend(walkRings[k],walkRings[k+1],item.f);
                if(item.share>0){
                    k=(1-side)*WalkLevels+item.row;
                    m=Blend(m,Blend(walkRings[k],walkRings[k+1],item.f),item.share);
                }
                points[i]=Vector3.Lerp(points[i],m.MultiplyPoint3x4(dressed[i]),fit);
                normals[i]=PoseNormal(Vector3.Lerp(normals[i],m.MultiplyVector(normal[i]),fit),normal[i]);
            }
        }
        Vector3 hipLeftOffset,hipRightOffset;
        int bodyWorkers;
        // Keep the pelvis, knee and foot weights identical to LegOffset.
        // The torso blend was bound from the same vertex height in Fit.
        Vector3 BoundLeg(int side,float hip,float bend,Vector3 pivot,float torso){
            ref readonly var leg=ref support[side];
            return leg.ankle*(1-hip-bend)+pivot*hip*(1-torso)+leg.knee*bend;
        }
        System.Action<int> bodyTask;
        void ApplyBody(){
            if(!dynamicPose)return;
            AlignSleeves();
            hipLeftOffset=engaged?Pelvis(0):Vector3.zero;
            hipRightOffset=engaged?Pelvis(1):Vector3.zero;
            bodyWorkers=!proxyPose&&points.Length>=14000?meshWorkers:1;
            if(bodyWorkers==1)ApplyBodyRange(0);
            else meshTeam.For(bodyWorkers,bodyTask??(bodyTask=ApplyBodyRange));
            FitWalkingLegs();
        }
        void ApplyBodyRange(int batch){
            // Sleeves and plant transforms are frozen. Only the assigned
            // vertex range is written until the walking-leg solve joins.
            var hip0=hipLeftOffset;var hip1=hipRightOffset;
            // The sleeve and boot regions have very different costs.
            // Distribute aligned blocks, keeping each vertex on one lane.
            const int block=256;
            for(int start=batch*block;start<points.Length;start+=block*bodyWorkers)
                ApplyBodyBlock(start,Mathf.Min(start+block,points.Length),hip0,hip1);
        }
        void ApplyBodyBlock(int start,int end,Vector3 hip0,Vector3 hip1){
            for(int i=start;i<end;i++){
                if(proxyPose&&!bootSamples[i])continue;
                Vector2 w=influence[i];
                var limb=articulation[i];
                var lower=engaged&&rest[i].y<1.17f?BoundLeg(rest[i].x<0?0:1,limb.z,limb.w,rest[i].x<0?hip0:hip1,w.x):Vector3.zero;
                if(engaged&&sharedSupport!=null&&sharedSupport[i]>0){
                    var other=BoundLeg(rest[i].x<0?1:0,limb.z,limb.w,rest[i].x<0?hip1:hip0,w.x);
                    lower=Vector3.LerpUnclamped(lower,other,sharedSupport[i]);
                }
                if(engaged&&rest[i].y<.91f){
                    ref var foot=ref support[rest[i].x<0?0:1];
                    if(foot.sweeping){
                        float weight=clip==1?Ramp(.39f,.16f,rest[i].y):Ramp(.91f,.64f,rest[i].y);
                        points[i]=Vector3.LerpUnclamped(points[i],foot.sweep.MultiplyPoint3x4(points[i]),weight);
                        var soleNormal=normals[i];
                        normals[i]=PoseNormal(Vector3.LerpUnclamped(soleNormal,foot.sweep.MultiplyVector(soleNormal),weight),soleNormal);
                    }
                }
                if(w.x<=0){points[i]+=lower;continue;}
                var p=points[i];var n=normals[i];
                var a=upper.MultiplyPoint3x4(p);var b=upper.MultiplyVector(n);
                if(engaged&&limb.x!=0){
                    // Reuse the transformed torso point already in a.
                    ref readonly var armMatrix=ref (limb.x<0?ref rightArm:ref leftArm);
                    Vector3 bentPoint=armMatrix.MultiplyPoint3x4(p);
                    ref readonly var glove=ref (limb.x<0?ref rightHand:ref leftHand);
                    var bent=armMatrix.MultiplyVector(n);
                    if(limb.y>0){
                        bentPoint=Vector3.LerpUnclamped(bentPoint,glove.MultiplyPoint3x4(p),limb.y);
                        bent=Vector3.LerpUnclamped(bent,glove.MultiplyVector(n),limb.y);
                    }
                    int joint=limb.x<0?12:6;
                    bentPoint+=(limb.x<0?rBend:lBend)*Ramp(Mathf.Abs(bindPoints[joint].x),Mathf.Abs(bindPoints[joint+1].x),Mathf.Abs(rest[i].x))*(1-limb.y);
                    a=Vector3.LerpUnclamped(a,bentPoint,Mathf.Abs(limb.x));
                    b=Vector3.LerpUnclamped(b,bent,Mathf.Abs(limb.x));
                    int side=limb.x<0?0:1;
                    if(posedSpan[side].live){
                        var info=sleeveChart[i];
                        if(info.y>0){
                            float mix=info.y*Mathf.Abs(limb.x);
                            var rotation=posedSpan[side].Rotation(info.x/foreLength[side]);
                            a=Vector3.LerpUnclamped(a,CarryRing(side,info.x,p,rotation),mix);
                            b=Vector3.LerpUnclamped(b,rotation*n,mix);
                        }
                    }
                }
                if(w.y>0){
                    a=Vector3.LerpUnclamped(a,skull.MultiplyPoint3x4(p),w.y);
                    b=Vector3.LerpUnclamped(b,skull.MultiplyVector(n),w.y);
                }
                points[i]=Vector3.LerpUnclamped(p,a,w.x)+lower;
                normals[i]=PoseNormal(Vector3.LerpUnclamped(n,b,w.x),n);
            }
        }
    }
}
