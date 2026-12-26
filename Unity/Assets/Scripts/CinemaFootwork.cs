using UnityEngine;

namespace Gladiators {
    internal sealed partial class FighterView {
        // Feet stay on the arena floor while the two actors orbit, change
        // distance or turn their guards. Only the unloaded leg changes place.
        struct FootPlan {
            public Vector3 anchor,target;
            public float roll,load;
        }
        struct FencingSteps {
            FootPlan rear,lead;
            Vector3 previous,travel,departure,arrival,headingAxis;
            float turnRate;
            static float PivotLead(float rate)=>rate*Ramp(17,47,Mathf.Abs(rate));
            bool ready;
            int moving;
            float phase,seconds,clearance;
            public float supportSide,weight;
            public FootPlan Foot(int side)=>side==0?rear:lead;
            static Vector3 Floor(Vector3 v){v.y=0;return v;}

            static Vector3 Turn(Vector3 v,float degrees){
                float a=degrees*Mathf.Deg2Rad,c=Mathf.Cos(a),s=Mathf.Sin(a);
                return new Vector3(c*v.x+s*v.z,0,c*v.z-s*v.x);
            }

            public void Advance(Matrix4x4 stage,Vector3 back,Vector3 front,float tempo,float lift,float dt){
                if(ready&&dt<=0)return;
                var frame=stage.inverse;
                var origin=Floor(stage.MultiplyPoint3x4(Vector3.zero));
                var displacement=origin-previous;
                var facing=Floor(stage.MultiplyVector(Vector3.right)).normalized;
                bool reset=!ready||dt>.22f||displacement.sqrMagnitude>.49f;
                if(reset){
                    ready=true;moving=-1;travel=Vector3.zero;turnRate=0;phase=0;
                    rear.anchor=Floor(stage.MultiplyPoint3x4(back));
                    lead.anchor=Floor(stage.MultiplyPoint3x4(front));
                }else if(dt>0){
                    // Filter velocity in the arena frame to keep prediction
                    // continuous through a change of facing or a stopped hit.
                    travel=Vector3.Lerp(travel,Vector3.ClampMagnitude(displacement/dt,3.7f),1-Mathf.Exp(-dt*21));
                    float spin=Vector3.SignedAngle(headingAxis,facing,Vector3.up)/dt;
                    turnRate=Mathf.Lerp(turnRate,Mathf.Clamp(spin,-95,95),1-Mathf.Exp(-dt*15));
                }
                headingAxis=facing;
                previous=origin;
                var speed=frame.MultiplyVector(travel);
                var pace=speed.magnitude;
                var rearError=Floor(back-frame.MultiplyPoint3x4(rear.anchor));
                var leadError=Floor(front-frame.MultiplyPoint3x4(lead.anchor));
                float backGap=rearError.magnitude,frontGap=leadError.magnitude;
                if(moving<0&&!reset&&dt>0){
                    // Open the distance with the rear foot. On an entry the
                    // lead moves first. The trailing leg closes the stance.
                    float threshold=Mathf.Lerp(.091f,.052f,Ramp(.15f,1.22f,pace));
                    if(Mathf.Max(backGap,frontGap)>threshold){
                        var offset=rearError+leadError;
                        // During a pivot, lead with the foot on the opening side.
                        float heading=Mathf.Abs(offset.x)>Mathf.Abs(offset.z)?offset.x:offset.z;
                        if(offset.sqrMagnitude<.005f&&Mathf.Abs(turnRate)>14)
                            heading=Vector3.Dot(leadError,front)-Vector3.Dot(rearError,back);
                        moving=frontGap>backGap+.041f?1:backGap>frontGap+.041f?0:heading>=0?1:0;
                        departure=Foot(moving).anchor;
                        seconds=Mathf.Clamp((.206f-.064f*pace)*tempo,.109f,.226f);
                        float loadTime=Mathf.Min(seconds,.53f*Mathf.Abs(heading>=0?back.x:front.x)/Mathf.Max(.1f,pace));
                        var stride=Vector3.ClampMagnitude(travel*(seconds+.65f*loadTime),.363f);
                        var reach=Floor(stage.MultiplyVector(moving==0?back:front));
                        arrival=origin+Turn(reach,PivotLead(turnRate)*seconds)+stride;
                        float distance=(arrival-departure).magnitude;
                        clearance=Mathf.Clamp(.018f+.092f*distance+.00045f*lift,.036f,.095f);
                        phase=0;
                    }
                }
                float height=0;
                supportSide=0;
                if(moving>=0){
                    // Hasten the landing if the supporting leg is approaching
                    // full extension or about to cross behind the moving leg.
                    var planted=Floor(frame.MultiplyPoint3x4(Foot(1-moving).anchor));
                    float sign=moving==0?1:-1;
                    float span=sign*planted.x,track=sign*planted.z;
                    float urgency=Mathf.Max(Mathf.Max(Ramp(.38f,.509f,span),Ramp(.149f,.06f,span)),
                        Mathf.Max(Ramp(.217f,.259f,track),Ramp(.072f,.02f,track)));
                    // Estimate the remaining load time from the actual root
                    // velocity. A long frame still needs an airborne sample.
                    var velocity=dt>0?frame.MultiplyVector(displacement/dt):speed;
                    float vx=sign*velocity.x;
                    float safe=vx>.02f?(span-.067f)/vx:vx<-.02f?(.507f-span)/-vx:1;
                    float timeLeft=(1-phase)*seconds/(1+1.5f*urgency);
                    float remaining=Mathf.Min(timeLeft,Mathf.Max(0,safe));
                    if(phase>0&&safe<dt*1.35f)remaining=0;
                    // When reversing at speed, the supporting foot can be near
                    // its lateral limit even with ample forward reach.
                    float lateral=sign*velocity.z;
                    float margin=lateral>.02f?(track-.024f)/lateral:lateral<-.02f?(.275f-track)/-lateral:1;
                    if(phase>0&&margin<dt*1.5f)remaining=0;
                    float advance=dt<=0?0:remaining<=dt?1-phase:(1-phase)*dt/remaining;
                    phase=Mathf.Min(1,phase+Mathf.Min(phase==0?.55f:1,advance));
                    // Commit the landing once the arch reaches the contact band.
                    if(phase>.97f)phase=1;
                    ref var foot=ref (moving==0?ref rear:ref lead);
                    var home=moving==0?back:front;
                    // Revise only during early swing. The boot settles onto
                    // a fixed point through the last third of its flight.
                    var predict=Vector3.ClampMagnitude(travel*(seconds*(1-phase)+Mathf.Min(.43f*seconds,.093f/Mathf.Max(.1f,pace))),.363f);
                    float turn=PivotLead(turnRate)*seconds*(1-phase);
                    var goal=origin+Turn(stage.MultiplyVector(home),turn)+predict;
                    arrival=Vector3.Lerp(arrival,goal,(1-Mathf.Exp(-dt*19))*Ramp(.71f,.27f,phase));
                    // Minimum-jerk swing. Zero velocity and acceleration at both plants.
                    float swing=Mathf.Clamp01((phase-.015f)/.965f);
                    swing=swing*swing*swing*(10+swing*(6*swing-15));
                    foot.anchor=Vector3.Lerp(departure,arrival,swing);
                    float arch=Ramp(0,.43f,phase)*Ramp(1,.43f,phase);
                    height=clearance*arch;
                    supportSide=(moving==0?1:-1)*arch;
                }
                for(int s=0;s<2;s++){
                    ref var foot=ref (s==0?ref rear:ref lead);
                    var home=s==0?back:front;
                    var local=Floor(frame.MultiplyPoint3x4(foot.anchor));
                    // A knockback or sudden reversal can outpace the free leg.
                    // Bound reach rather than stretch a shin across the arena.
                    var constrained=home+Vector3.ClampMagnitude(local-home,.328f);
                    // A planted boot can pass under the hip as the trunk advances.
                    // Preserve stance length against the opposite boot instead of
                    // dragging each anchor with a moving centre line.
                    float sign=s==0?-1:1;
                    var other=frame.MultiplyPoint3x4(Foot(1-s).anchor);
                    float limit=s==moving?Mathf.Max(.055f,.111f+sign*other.x):-.052f;
                    constrained.x=sign*Mathf.Clamp(sign*constrained.x,limit,.523f);
                    constrained.z=s==0?Mathf.Clamp(constrained.z,-.282f,-.018f):Mathf.Clamp(constrained.z,.018f,.282f);
                    if((local-constrained).sqrMagnitude>.000001f)
                        foot.anchor=Floor(stage.MultiplyPoint3x4(constrained));
                    foot.target=constrained;
                    foot.roll=0;
                    foot.load*=Mathf.Exp(-dt*16);
                    if(s!=moving)continue;
                    foot.target.y=height;
                    // The ball releases after the heel, then the heel leads
                    // into contact. A backwards step reverses that sequence.
                    float direction=frame.MultiplyVector(arrival-departure).x;
                    foot.roll=Mathf.Clamp(direction*6,-1,1)*(9*Ramp(.25f,.64f,phase)-5)*height/clearance;
                    if(phase>=1)foot.load=clearance*10;
                }
                if(phase>=1)moving=-1;
            }
        }

        FencingSteps steps;
        float pressureSide,pressureRate;
        void PlanFilmSteps(Combatant actor,float age,float dt){
            var d=Direction;
            bool grounded=actor.y<=.001f&&actor.clip!=3&&!sourcePose;
            if(!grounded){
                steps=default;pressureSide=pressureRate=0;
                return;
            }
            bool heavy=d.form==Form.Wall||d.form==Form.Maul||d.form==Form.Clinch;
            bool point=d.form==Form.Point||d.form==Form.Staff;
            float depth=(point?.256f:heavy?.217f:.198f)+.0006f*style.width;
            float width=(heavy?.152f:point?.103f:.128f)+Mathf.Abs(d.lean)*.7f;
            depth=Mathf.Lerp(depth,balance.length*.5f,.83f);
            width=Mathf.Lerp(width,balance.width*.5f,.83f);
            float stance=0;
            var a=actor.attack;
            if(a!=null&&!a.ranged){
                float press=Ramp(0,Mathf.Max(1,a.hit*.55f),age)*Ramp(a.total,a.LastBeat+2,age);
                stance=press*(a.withdrawing||a.step<0?-.105f:a.line==2?.143f:a.line==3?.11f:a.key=='d'?.091f:.052f);
            }
            var rear=new Vector3(-depth+Mathf.Min(0,stance)-.108f*filmSlip,0,-width);
            var lead=new Vector3(depth+Mathf.Max(0,stance)+.094f*Mathf.Abs(filmFeint),0,width);
            rear+=partner.rear;
            lead+=partner.lead;
            var stage=Matrix4x4.Rotate(Quaternion.AngleAxis(filmAxis,Vector3.up))*root.localToWorldMatrix;
            steps.Advance(stage,rear,lead,(heavy?1.08f:.98f)*style.cycle/balance.cadence,style.lift,dt);
            steps.weight=Mathf.Min(1,steps.weight+dt*9);
            Settle(ref pressureSide,ref pressureRate,steps.supportSide,34,dt);
        }
    }
}
