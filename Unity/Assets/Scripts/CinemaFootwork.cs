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
            Vector3 previous,travel,departure,arrival;
            bool ready;
            int moving;
            float phase,seconds,clearance;
            public float supportSide,weight;
            public FootPlan Foot(int side)=>side==0?rear:lead;
            static Vector3 Floor(Vector3 v){v.y=0;return v;}

            public void Advance(Matrix4x4 stage,Vector3 back,Vector3 front,float tempo,float lift,float dt){
                var frame=stage.inverse;
                var origin=Floor(stage.MultiplyPoint3x4(Vector3.zero));
                var displacement=origin-previous;
                bool reset=!ready||dt>.22f||displacement.sqrMagnitude>.49f;
                if(reset){
                    ready=true;moving=-1;travel=Vector3.zero;
                    rear.anchor=Floor(stage.MultiplyPoint3x4(back));
                    lead.anchor=Floor(stage.MultiplyPoint3x4(front));
                }else if(dt>0){
                    // Filter velocity in the arena frame to keep prediction
                    // continuous through a change of facing or a stopped hit.
                    travel=Vector3.Lerp(travel,Vector3.ClampMagnitude(displacement/dt,3.7f),1-Mathf.Exp(-dt*21));
                }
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
                        float heading=Mathf.Abs(offset.x)>Mathf.Abs(offset.z)?offset.x:offset.z;
                        moving=frontGap>backGap+.041f?1:backGap>frontGap+.041f?0:heading>=0?1:0;
                        departure=Foot(moving).anchor;
                        seconds=Mathf.Clamp((.206f-.064f*pace)*tempo,.096f,.226f);
                        var stride=Vector3.ClampMagnitude(travel*seconds*1.44f,.363f);
                        arrival=Floor(stage.MultiplyPoint3x4(moving==0?back:front))+stride;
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
                    phase=Mathf.Min(1,phase+(1+1.50f*urgency)*dt/seconds);
                    ref var foot=ref (moving==0?ref rear:ref lead);
                    var home=moving==0?back:front;
                    // Revise only during early swing. The boot settles onto
                    // a fixed point through the last third of its flight.
                    var predict=Vector3.ClampMagnitude(travel*seconds*(1.44f-phase),.363f);
                    var goal=Floor(stage.MultiplyPoint3x4(home))+predict;
                    arrival=Vector3.Lerp(arrival,goal,(1-Mathf.Exp(-dt*19))*Ramp(.71f,.27f,phase));
                    foot.anchor=Vector3.Lerp(departure,arrival,Ramp(.025f,.957f,phase));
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
                    constrained.x=s==0?Mathf.Clamp(constrained.x,-.523f,-.055f):Mathf.Clamp(constrained.x,.055f,.523f);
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
