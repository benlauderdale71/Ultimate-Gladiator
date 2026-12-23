using UnityEngine;
namespace Gladiators {
    internal sealed partial class FighterView {
        // Hand paths are keyed as separate preparations, holds and releases.
        // The authored action still owns the contact frame.
        readonly Pattern cut;
        float guardBlend,guardSpeed,guardHead,headRate;
        float spearSet,spearRate;
        Vector3 restOffset,restRate;
        void ActGuard(ref Vector3 goal,ref float arm,ref float off,ref float bend,ref float turnGoal,float relaxed,float dt){
            Settle(ref guardBlend,ref guardSpeed,relaxed,relaxed<guardBlend?49:18,dt);
            float breath=0,feint=0;
            if(fighter.Rig==0){
                // The long shaft carries more angular inertia than the
                // empty hand. Let it rise out of low guard over the windup.
                Settle(ref spearSet,ref spearRate,relaxed,relaxed<spearSet?28:18,dt);
                breath=Mathf.Sin(time*1.912f+.33f*Mathf.Sin(time*.964f));
                float pulse=Mathf.Sin(.827f*time-.68f);
                feint=Ramp(.78f,1,pulse);
            }
            float t=Mathf.Repeat(stanceTime/cut.period+.173f*fighter.Rig,1);
            float Lift(float start,float peak,float hold,float end)=>Ramp(start,peak,t)*Ramp(end,hold,t);
            float a=Lift(.035f,.17f,.27f,.415f),b=Lift(.505f,.68f,.73f,.93f);
            float check=Lift(.345f,.415f,.456f,.57f);
            float u=a-b*.41f;
            // Offsets in mm at the hip, degrees at each shoulder.
            float x=0,y=0,z=0,blade=0,free=0,twistGuard=0;
            switch(fighter.Rig){
                case 0:
                    // Settle behind the shield, test the line with the point,
                    // then ease the weight back onto the rear foot.
                    var plant=GuardChannel(t,0);var shoulder=GuardChannel(t,4);
                    var test=GuardChannel(t,3);
                    x=plant.x*730+27*b;y=plant.y*810-22*b;z=plant.z*610-10*check;
                    blade=4*a-7*b+79*shoulder.x;free=9*b-4*a+119*test.y;
                    x+=7.2f*feint;y+=4.3f*breath-4.6f*feint;
                    blade+=1.31f*breath-3.1f*feint;free+=2.2f*feint-.91f*breath;
                    twistGuard=6*check-4*b+99*shoulder.z+1.8f*feint;break;
                case 1: y=-13*a;blade=-12*b+4*a;twistGuard=-6*b;break;
                case 2: x=18*a;blade=-7*a;free=13*check-6*b;y=-17*b;break;
                case 3: x=-26*a;y=23*a-24*b;blade=15*a;free=12*b;break;
                case 4: z=16*a;blade=-13*a;free=9*b;twistGuard=12*a;break;
                case 5: x=-11*b;y=-11*a;blade=13*b;twistGuard=6*check;break;
                case 6: x=24*a;y=-9*a;free=15*a;blade=-9*b;break;
                case 7: x=31*u;y=-31*(a+b)+11*check;blade=-17*b;free=17*a;break;
                case 8: z=-22*b;free=14*b;blade=15*u;twistGuard=10*u;break;
                case 9: y=9*b;blade=11*b;free=-7*a;break;
                case 10: y=-32*a;x=-26*a+17*b;blade=17*a;free=-14*b;break;
                case 11: z=28*u;y=-21*b;blade=19*u;twistGuard=17*u;break;
                case 12: x=-17*a;blade=-16*u;free=11*a;twistGuard=7*b;break;
                case 13: y=14*a-19*b;blade=13*a-7*b;twistGuard=-13*a;break;
                case 14: y=-16*b;blade=11*check;free=-12*a;twistGuard=9*b;break;
                case 15: x=17*u;free=10*b;blade=19*a;twistGuard=-9*u;break;
                case 16: x=37*a-14*b;y=-19*a;blade=9*u;free=-21*a;break;
                case 17: z=-12*b;free=12*a;blade=13*b;twistGuard=-10*b;break;
                case 18: y=-23*a;z=-23*b;blade=-16*u;twistGuard=13*b;break;
                case 19: x=28*u;y=-29*b;blade=26*b;free=16*u;twistGuard=-12*a;break;
            }
            var custom=fighter.guardPose;
            if(custom!=null){
                // Separate foot pressure, hand feints and the change of guard.
                // Both arms stay in the original contact solver on attacks.
                float pause=Lift(.082f,.215f,.338f,.545f),returning=Lift(.59f,.716f,.82f,.973f);
                float beat=.75f*pause-.47f*returning;
                float inhale=Mathf.Sin(stanceTime*(1.37f+.49f*custom[0]/6)+custom[3]*.173f);
                x=.34f*x+custom[1]*(.68f+beat);
                y=.29f*y+custom[2]*(1+.32f*returning)+3.5f*inhale;
                z=.3f*z+custom[3]*(pause-returning);
                twistGuard=.33f*twistGuard+custom[3]*(.58f+.41f*beat);
                blade=.27f*blade+custom[4]*(.69f+beat)+.78f*inhale;
                free=.29f*free+custom[5]*(.93f+.52f*check-.38f*beat)-.67f*inhale;
            }
            float f=guardBlend*(1-.53f*moveWeight);
            if(filmGuard>0||filmWear>0){
                float lateral=fighter.unarmed?1.4f:fighter.stats.armor>65?.58f:1;
                float pressure=filmGuard*lateral;
                float breathRate=2.2f+filmWear*2.4f+fighter.stats.agility*.005f;
                float pulse=Mathf.Sin(stanceTime*breathRate);
                arm+=f*(pressure*6.8f-filmWear*4.6f);
                off+=f*(pressure*5.3f+1.8f*pulse);
                bend+=f*(pressure*3.8f+filmWear*4.2f);
                turnGoal+=f*pressure*(fighter.unarmed?8:3.6f);
                goal+=f*new Vector3(.014f*pressure,-.028f*pressure-.011f*filmWear+.005f*pulse,.009f*pulse);
            }
            arm+=(cut.main+blade)*f;off+=(cut.off+free)*f;
            bend-=cut.lean*f;turnGoal+=(cut.turn+twistGuard)*f;
            goal+=new Vector3(x+cut.lean*2,y,z)*(.001f*f);
            Settle(ref guardHead,ref headRate,(cut.look+cut.salute*check)*f,19,dt);
            var reach=new Vector3((fighter.Rig==16?66:cut.main*-.72f)+x*.49f,blade*.63f,.88f*cut.turn)*(.001f*f);
            if(fighter.Rig==0){
                reach+=(new Vector3(.020f+.036f*b,-.053f+.014f*a,-.070f)+GuardChannel(t,1))*f;
                reach+=new Vector3(.018f*feint,-.005f*breath,.004f*feint)*f;
                shieldShift=(GuardChannel(t,2)+new Vector3(.006f*feint+.002f,.005f*breath+.037f,.004f*feint+.013f))*f;
            }
            Settle(ref restOffset.x,ref restRate.x,reach.x,35,dt);
            Settle(ref restOffset.y,ref restRate.y,reach.y,35,dt);
            Settle(ref restOffset.z,ref restRate.z,reach.z,35,dt);
        }

        // Filter the final hand frame, including clip switches. Use one rigid
        // correction for a two-handed grip so its spacing cannot change.
        struct GripFollower {
            bool valid;
            Vector3 delivered,handVelocity;
            Vector3 last,filtered,carried,displayed;
            Quaternion rotation;
            internal Matrix4x4 Follow(Matrix4x4 world,float dt,float contact,Vector3 correction,bool attack,bool linked,bool independent,bool spear=false,bool chainEnd=false){
                Vector3 source=world.GetColumn(3);
                Vector3 target=source+correction;
                Quaternion q=Orientation(world);
                if(!valid||dt>.32f||(target-last).sqrMagnitude>.85f){
                    handVelocity=Vector3.zero;carried=displayed=filtered=last=delivered=target;rotation=q;valid=true;
                    return Matrix4x4.Translate(correction);
                }
                if(dt==0)return Around(source,rotation*Quaternion.Inverse(q),delivered-source);
                Vector3 prev=filtered;
                float rate=attack?Mathf.Lerp(45,68,contact):Mathf.Lerp(45,128,contact);
                float k=rate*dt,decay=Mathf.Exp(-k);
                float w=k<.0001f?1:(1-decay)/k;
                filtered=target+(filtered-last)*decay-(target-last)*w;
                last=target;
                if(attack){
                    // Round very fast reversals while allowing the strike to extend.
                    Vector3 step=filtered-prev;
                    float distance=step.magnitude,limit=6.3f*dt,band=dt*2.6f;
                    if(distance>limit&&band>0)
                        filtered=prev+step*((limit+band*(1-Mathf.Exp((limit-distance)/band)))/distance);
                }
                // Centre the leash partway along the symmetric clip correction.
                // Anchoring it to the raw sample reintroduces the wrist spike
                // as the forearm reaches its limit. Tighten it at contact.
                // A shared hilt is fitted as one rigid transform below. Moving
                // its two centres independently can amplify grip rotation.
                var center=attack&&!linked?source+correction*Mathf.Lerp(.64f,.25f,contact):source;
                Vector3 residual=filtered-center;
                float radius=attack?Mathf.Lerp(.13f,.098f,contact):Mathf.Lerp(.068f,.008f,contact);
                if(attack&&residual.magnitude>radius){
                    const float band=.076f;
                    residual=residual.normalized*(radius+band*(1-Mathf.Exp((radius-residual.magnitude)/band)));
                }else residual=Vector3.ClampMagnitude(residual,radius);
                filtered=center+residual;
                residual=filtered-source;
                // The nonlinear leash above has a sharp release on quick
                // extension/retraction. Integrate its output along the segment
                // without feeding the extra easing back into the next solve.
                if(attack&&dt>0){
                    float tau=dt*Mathf.Lerp(linked?83:73,116,contact);
                    float fade=Mathf.Exp(-tau);
                    displayed=filtered+(displayed-carried)*fade-(filtered-carried)*((1-fade)/tau);
                    var offset=displayed-filtered;
                    float room=Mathf.Lerp(linked?.036f:.046f,.015f,contact);
                    residual+=offset/Mathf.Sqrt(1+offset.sqrMagnitude/(room*room));
                }else displayed=filtered;
                carried=filtered;
                rotation=Quaternion.Slerp(rotation,q,1-decay);
                rotation=Quaternion.RotateTowards(q,rotation,Mathf.Lerp(12,1.8f,contact));
                if(!independent&&dt>0){
                    var step=source+residual-delivered;
                    if(attack){
                        // The contact-dependent leash already acts above. A
                        // second release at the strike frame creates a snap.
                        // Track the final target at a constant rate instead.
                        // A half-frame lag at 60 Hz damps the change of
                        // direction without retiming the combat simulation.
                        step*=1-Mathf.Exp(-65f*dt);
                        float speed=step.magnitude/dt;
                        if(speed>8.4f){
                            float eased=8.4f+3.2f*(1-Mathf.Exp((8.4f-speed)/3.2f));
                            step*=eased/speed;
                        }
                    }else{
                        const float window=.018f;
                        var lag=(step-dt*handVelocity*.48f)*Mathf.Exp(-dt*Mathf.Lerp(34,70,contact));
                        step-=lag/Mathf.Sqrt(1+lag.sqrMagnitude/(window*window));
                    }
                    handVelocity=Vector3.ClampMagnitude(step/dt,6f);
                    delivered+=step;
                    residual=delivered-source;
                }
                if(independent&&dt>0){
                    var current=source+residual;
                    if(attack){
                        // Roll off abrupt wrist reversals on each arm independently.
                        // Bound the extra travel at impact, so the tip can land
                        // on the same simulation tick as the damage event.
                        var diff=current-delivered;
                        // Exponential smoothing avoids ringing after
                        // a fast change of direction. Saturate the delay, then
                        // limit travel to the arc the arm can cover this frame.
                        float pull=Mathf.Exp(-Mathf.Lerp(35,51,contact)*dt);
                        float room=Mathf.Lerp(.111f,.069f,contact);
                        var lag=diff*pull;
                        diff-=lag/Mathf.Sqrt(1+lag.sqrMagnitude/(room*room));
                        float speed=diff.magnitude/dt;
                        if(speed>4.7f)diff*=(4.7f+2.7f*(1-Mathf.Exp((4.7f-speed)/2.7f)))/speed;
                        current=delivered+diff;
                    }
                    // Carry velocity across transitions including attack -> guard.
                    // A short, bounded lag rounds reversals without softening
                    // the contact phase or letting the tip drift on recovery.
                    var stepNow=current-delivered;
                    float ease=Mathf.Exp(-dt*Mathf.Lerp(49,72,contact));
                    var delay=(stepNow-handVelocity*dt)*ease;
                    float slack=attack?.038f:.025f;
                    current-=delay/Mathf.Sqrt(1+delay.sqrMagnitude/(slack*slack));
                    var speedNow=(current-delivered)/dt;
                    float v=speedNow.magnitude;
                    // Ease the last part of a Spartan combination so the
                    // elbow can follow the handle through its change of plane.
                    float soft=chainEnd?4.49f:5.16f;
                    float bandSpeed=chainEnd?1.14f:1.29f;
                    if(v>soft)speedNow*=(soft+bandSpeed*(1-Mathf.Exp((soft-v)/bandSpeed)))/v;
                    if(spear&&attack){
                        // Ease the first push out of the windup. Leave braking
                        // and follow-through free to return to the guard.
                        var change=speedNow-handVelocity;
                        float dv=change.magnitude;
                        float threshold=(chainEnd?112:134)*dt;
                        if(dv>threshold&&Vector3.Dot(change,speedNow)>0){
                            float cushion=(chainEnd?74:82)*dt;
                            float allowed=threshold+cushion*(1-Mathf.Exp((threshold-dv)/cushion));
                            speedNow=handVelocity+change*(allowed/dv);
                        }
                    }
                    handVelocity=speedNow;
                    delivered+=dt*speedNow;
                    residual=delivered-source;
                }
                return Around(source,rotation*Quaternion.Inverse(q),residual);
            }
        }
        GripFollower mainGrip,freeGrip;
        Vector3 hiltCenter,hiltDirection;
        // Smooth the whole hilt after the two independent hand targets have
        // been reconciled. A common rigid transform preserves their spacing.
        // Track the end points *after* fitting both hands to the hilt. Even
        // a smooth center can let the other hand whip around the pivot.
        Vector3 previousHiltA,previousHiltB;
        Matrix4x4 LimitHiltTravel(Matrix4x4 fitted,float dt,bool strike){
            var a=fitted.MultiplyPoint3x4(rawGrip[1]);
            var b=fitted.MultiplyPoint3x4(rawGrip[0]);
            var oldLine=previousHiltB-previousHiltA;
            if(strike&&dt>0&&dt<.1f&&oldLine.sqrMagnitude>.0025f){
                float speed=Mathf.Max(Vector3.Distance(a,previousHiltA),Vector3.Distance(b,previousHiltB))/dt;
                const float onset=7.8f,band=2.45f;
                if(speed>onset){
                    // Advance both grips the same fraction along the arc.
                    // Only a rigid rotation and translation are allowed.
                    float t=(onset+band*(1-Mathf.Exp((onset-speed)/band)))/speed;
                    var turn=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(b-a,oldLine),1-t);
                    var center=(a+b)*.5f;
                    var push=((previousHiltA+previousHiltB)*.5f-center)*(1-t);
                    var adjust=Around(center,turn,push);
                    fitted=adjust*fitted;
                    a=adjust.MultiplyPoint3x4(a);b=adjust.MultiplyPoint3x4(b);
                }
            }
            previousHiltA=a;previousHiltB=b;
            return fitted;
        }
        Matrix4x4 FollowHilt(Matrix4x4 fitted,float dt){
            var a=fitted.MultiplyPoint3x4(rawGrip[1]);
            var b=fitted.MultiplyPoint3x4(rawGrip[0]);
            var axis=(b-a).normalized;
            var center=.5f*(a+b);
            if(dt>0&&dt<.1f&&Vector3.Dot(axis,hiltDirection)>.20f){
                // Keep a continuous response through contact. A sudden change in
                // damping here would release accumulated movement in one frame.
                float carry=Mathf.Exp(-dt*63);
                var gap=(hiltCenter-center)*carry;
                const float radius=.032f;
                var slide=gap/Mathf.Sqrt(1+gap.sqrMagnitude/(radius*radius));
                var turn=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(axis,hiltDirection),carry);
                const float limit=4;
                turn=Quaternion.RotateTowards(Quaternion.identity,turn,limit);
                fitted=Around(center,turn,slide)*fitted;
                axis=turn*axis;
                center+=slide;
            }
            hiltDirection=axis;hiltCenter=center;
            return fitted;
        }
        Vector3 lastRightPole,lastLeftPole,priorRBend,priorLBend;
        void ClearGuard(){
            spearSet=spearRate=guardBlend=guardSpeed=guardHead=headRate=0;restRate=restOffset=Vector3.zero;
            catchingShaft=false;handleTilt=Vector3.zero;carriedShaft=Vector3.zero;mainGrip=freeGrip=default;hiltDirection=previousHiltA=previousHiltB=Vector3.zero;
            lastRightPole=lastLeftPole=priorRBend=priorLBend=Vector3.zero;
        }
        Vector3 CarryElbow(int start,Vector3 pole,Vector3 axis,float dt){
            ref var previous=ref (start==12?ref lastRightPole:ref lastLeftPole);
            var projected=Vector3.ProjectOnPlane(previous,axis);
            if(projected.sqrMagnitude>.002f&&dt<.12f){
                projected.Normalize();
                if(pole.sqrMagnitude<.01f)pole=projected;
                float angle=Mathf.Atan2(Vector3.Dot(axis,Vector3.Cross(projected,pole)),Vector3.Dot(projected,pole));
                bool idle=clip==0||clip==14;
                float limit=dt*(idle?2.3f:16);
                float step=Mathf.Clamp(angle*(1-Mathf.Exp(-dt*(idle?17:53))),-limit,limit);
                pole=Quaternion.AngleAxis(step*Mathf.Rad2Deg,axis)*projected;
            }
            previous=pole;
            return pole;
        }
    }
}
