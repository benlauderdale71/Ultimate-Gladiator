using UnityEngine;

namespace Gladiators {
    internal sealed partial class FighterView {
        WarriorPosture balance;
        float standing, travelling, strideAngle, heightFit, lastHeightFit;
        readonly Vector3[] strideHip=new Vector3[2];
        bool gaitStarted;
        internal float WidthScale=>FieldModel||fighter.build<=0?1:fighter.build;
        internal float WorldCycle=>WalkMetres*fighter.stature*WidthScale;
        // Use travel in model metres. In the support interval the foot travels
        // opposite to the arena root at exactly the same speed. The last part
        // of the cycle picks up the heel and brings the foot past its partner.
        Vector3 FootMark(int side,float ankle,out float roll,float sampleOffset=0){
            float sign=side==0?-1:1;
            var home=new Vector3(sign*balance.length*.5f,ankle,sign*balance.width*.5f);
            RestFoot(side,ref home);
            float t=Mathf.Repeat(strideAngle+sampleOffset+(side==0?.5f:0),1);
            float supportTime=Mathf.Clamp(.552f+.072f*(1-balance.cadence)+.035f*carriage.advance,.54f,.593f);
            float swing=Mathf.InverseLerp(supportTime,1,t);
            float pass=swing*swing*swing*(10+swing*(-15+6*swing));
            float arch=Mathf.Sin(Mathf.PI*swing);
            float travel=(supportTime*.5f-t+pass)*WalkMetres;
            float track=.5f*Mathf.Lerp(.15f,balance.width,carriage.width);
            float clearance=arch*arch*carriage.lift;
            // Roll over the ball before toe-off, then show the heel at
            // contact. Pivot around the loaded part of the sole, so the
            // ankle can follow a long stride without stretching the shin.
            float toe=Ramp(supportTime-.15f,supportTime+.09f,t)*Ramp(.93f,supportTime+.09f,t);
            float heel=Ramp(.81f,.986f,t)+Ramp(.143f,0,t);
            float rocker=(heel*8.5f-toe*17f)*carriage.lift;
            float angle=rocker*Mathf.Deg2Rad;
            float pivot=angle>0?-.059f:.139f;
            float dx=pivot*(1-Mathf.Cos(angle))-.092f*Mathf.Sin(angle);
            float dy=.092f*(Mathf.Cos(angle)-1)-pivot*Mathf.Sin(angle);
            // A long fencing guard has to collect during travel. Otherwise
            // the lead leg reaches for a lunge on every other footfall.
            float stagger=balance.length*carriage.advance;
            float movingLead=.047f*stagger/(.09f+stagger);
            var walk=new Vector3(travel+sign*movingLead+dx,
                ankle+clearance*(.032f+.052f*balance.step)+dy,sign*(track+.014f*clearance));
            var mark=Vector3.Lerp(home,walk,travelling);
            roll=travelling*(rocker+clearance*Mathf.Lerp(-12,10,swing));
            if(steps.weight>0){
                var foot=steps.Foot(side);
                mark=Vector3.Lerp(mark,foot.target+Vector3.up*ankle,steps.weight);
                roll=Mathf.Lerp(roll,foot.roll,steps.weight);
            }
            return mark;
        }
        // Vertical reach at the requested angle, accounting for the actual
        // horizontal distance to this ankle. The shorter support wins.
        float HipHeight(Vector3 hip,Vector3 ankle,float femur,float shin){
            float flex=Mathf.Lerp(balance.knee,balance.walk,travelling);
            if(clip==2)flex+=9;
            float reach2=femur*femur+shin*shin+2*femur*shin*Mathf.Cos(flex*Mathf.Deg2Rad);
            float x=ankle.x-hip.x,z=ankle.z-hip.z;
            return ankle.y+Mathf.Sqrt(Mathf.Max(.10f,reach2-x*x-z*z));
        }
        // Round the handoff between loaded legs. Sample reach on both
        // sides of the footfall without filtering or delaying the ankle.
        static float LowerArc(float a,float b,float radius){
            float h=Mathf.Max(0,radius-Mathf.Abs(a-b));
            return Mathf.Min(a,b)-h*h/(4*radius);
        }
        float SupportArc(int side,Vector3 hip,float ankle,float upperLen,float lowerLen){
            return HipHeight(hip,FootMark(side,ankle,out _),upperLen,lowerLen);
        }
        // Filter the two contacts together. A raised ankle must never
        // contribute its extra height to the next supporting leg.
        // Project the whole stride onto its fundamental (lead/trail
        // asymmetry) and second harmonic (two transfers per cycle). This
        // removes the corner where the more extended leg changes. Sampling
        // in distance space keeps the same contact on a pause or reversal.
        const int ArcSamples=24;
        readonly float[] hipWindow=new float[ArcSamples];
        static readonly float[] arcWeights=ArcWeights();
        static float[] ArcWeights(){
            var weights=new float[ArcSamples];
            for(int k=0;k<ArcSamples;k++){
                float a=k*2*Mathf.PI/ArcSamples;
                weights[k]=(1+1.91f*Mathf.Cos(a)+1.60f*Mathf.Cos(2*a))/ArcSamples;
            }
            return weights;
        }
        float ContactPair(int side,Vector3 hip,float ankle,float a,float b,float offset){
            float centre=SupportArc(side,hip,ankle,a,b)-offset;
            if(side==0)hipWindow[0]=centre;
            else hipWindow[0]=LowerArc(hipWindow[0],centre,.007f+.018f*travelling);
            float blend=Ramp(0,.94f,travelling)*Ramp(.45f,0,steps.weight);
            if(blend<=0)return hipWindow[0];
            float sum=hipWindow[0]*arcWeights[0];
            for(int k=1;k<ArcSamples;k++){
                var foot=FootMark(side,ankle,out _,k/(float)ArcSamples);
                float y=HipHeight(hip,foot,a,b)-offset;
                if(side==0)hipWindow[k]=y;
                else hipWindow[k]=LowerArc(hipWindow[k],y,.007f+.018f*travelling);
                sum+=hipWindow[k]*arcWeights[k];
            }
            // Retain a soft knee and a reach limit on unusually long steps.
            float envelope=LowerArc(hipWindow[0]+.011f,sum-.0055f,.012f);
            return Mathf.Lerp(hipWindow[0],envelope,blend);
        }
        // Use the unwarped distance phase for planted contacts. The upper
        // half keeps the timing of the captured clip.
        internal float travelPhase=float.NaN;
        void ReadyBalance(Combatant actor,float dt){
            bool grounded=actor.y<.004f && actor.dash==0 && actor.stun==0;
            bool free=grounded && actor.attack==null && !classic && !sourcePose;
            float target=free?1:0;
            standing=gaitStarted?Mathf.MoveTowards(standing,target,dt*(free?6.8f:8.5f)):target;
            gaitStarted=true;
        }
        void FitStance(float dt){
            heightFit=0;
            strideHip[0]=strideHip[1]=Vector3.zero;
            if(!engaged||bindPoints==null||!dynamicPose||sourcePose||classic||clip==3||clip==11){
                lastHeightFit=0;return;
            }
            if(clip==1)strideAngle=float.IsNaN(travelPhase)?stridePhase:travelPhase;
            travelling=Mathf.MoveTowards(travelling,clip==1 && steps.weight<.5f?1:0,dt*7.5f);
            // A sidelong combat clip may leave the leading hip 15 cm ahead
            // even when that leg is trailing. Square the pelvis on the walk,
            // rotating the loaded hip back as the opposite leg swings through.
            float cycle=strideAngle*2*Mathf.PI;
            float yaw=Mathf.Lerp(.075f*Mathf.Sin(balance.blade*Mathf.Deg2Rad)+.028f,
                .019f*Mathf.Cos(cycle-.18f),travelling);
            float sway=carriage.sway*Mathf.Sin(cycle)*travelling;
            var center=(Joint(15)+Joint(9)+Pelvis(0)+Pelvis(1))*.5f;
            var adjust=10f;
            for(int s=0;s<2;s++){
                int i=s==0?15:9;
                Vector3 hip=Joint(i)+Pelvis(s);
                float sign=s==0?-1:1;
                float neutral=.002f*balance.lean;
                var aim=new Vector3(neutral+sign*yaw,center.y,sign*.085f+sway);
                strideHip[s]=Vector3.ClampMagnitude(aim-hip,.213f)*standing*(1-steps.weight);
                hip+=strideHip[s];
                float ground=Mathf.Clamp(bindPoints[i+2].y,.108f,.148f);
                float upperLength=Vector3.Distance(bindPoints[i],bindPoints[i+1]);
                float lowerLength=Vector3.Distance(bindPoints[i+1],bindPoints[i+2]);
                adjust=ContactPair(s,hip,ground,upperLength,lowerLength,hip.y);
            }
            float goal=Mathf.Clamp(adjust+.009f+.001f*travelling,-.102f,.29f)*standing;
            if(dt>0)lastHeightFit=Mathf.MoveTowards(lastHeightFit,goal,dt*1.7f);
            heightFit=lastHeightFit;
        }
        // Aim the patella over the toes when an imported bend plane is
        // unreliable. Keep the original trajectory for kicks and falls.
        void SetSupport(int side,Vector3 hip,Vector3 knee,Vector3 ankle,float dt){
            if(standing<=0||dt<=0||sourcePose||clip==3||clip==11)return;
            ref var leg=ref support[side];
            int index=side==0?15:9;
            var foot=FootMark(side,0,out float pitch);
            // AlignBoot already rotates the stance shoe for authored film steps.
            pitch*=1-steps.weight;
            var desired=new Vector3(foot.x-ankle.x,foot.y-soleCenters[side].y-floorY,foot.z-ankle.z);
            float blend=standing;
            leg.ankle=Vector3.Lerp(leg.ankle,desired,blend);
            if(blend>.55f){
                leg.sweeping=Mathf.Abs(pitch)>.3f;
                if(leg.sweeping)leg.sweep=Around(ankle,Quaternion.AngleAxis(pitch,Vector3.forward),Vector3.zero);
                leg.down=foot.y<.004f;
                leg.unlocking=0;
                leg.anchor=soleCenters[side].x+floorX+leg.ankle.x;
                leg.anchorZ=soleCenters[side].z+leg.ankle.z;
            }
            var h=hip+Pelvis(side);
            var distance=ankle+leg.ankle-h;
            var axis=distance.normalized;
            var guide=new Vector3(1,0,(side==0?-1:1)*Mathf.Lerp(side==0?.34f:.12f,.09f,travelling));
            var pole=Vector3.ProjectOnPlane(guide,axis).normalized;
            float a=Vector3.Distance(bindPoints[index],bindPoints[index+1]);
            float b=Vector3.Distance(bindPoints[index+1],bindPoints[index+2]);
            float length=Mathf.Clamp(distance.magnitude,Mathf.Abs(a-b)+.002f,a+b-.002f);
            float projected=(length*length+a*a-b*b)/Mathf.Max(.01f,2*length);
            float rise=Mathf.Sqrt(Mathf.Max(.00025f,a*a-projected*projected));
            leg.pole=Vector3.Slerp(leg.pole,pole,blend);
            // Keep the supporting knee soft, even where a scan's boot ring and
            // source skeleton disagree on the ankle height or shin length.
            float desiredFlex=Mathf.Lerp(balance.knee,balance.walk,travelling)+(clip==2?9:0);
            float contact=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.004f,.063f,foot.y));
            float arc=.5f*length*Mathf.Tan(.5f*Mathf.Deg2Rad*desiredFlex);
            float settle=contact*(1-steps.weight);
            rise=Mathf.Lerp(rise,Mathf.Clamp(rise,arc*.88f,arc+.031f),settle*.85f);
            var target=h+axis*projected+pole*rise;
            leg.knee=Vector3.Lerp(leg.knee,target-knee,blend);
            if(FieldModel||settle<=0||blend<.6f)return;
            // The original scans use smooth ring weights around the shin.
            // Check the final weighted landmarks as well as the rigid hinge.
            // Keep both on the forward side of the ankle-to-hip line.
            Vector3 Marker(int i)=>PoseAnchor(Joint(i),landmarks[i],bindPoints[i]);
            var top=Marker(index);
            var chord=Marker(index+2)-top;
            var tangent=Vector3.ProjectOnPlane(Vector3.right,chord).normalized;
            float bend=Vector3.Dot(Marker(index+1)-top,tangent);
            float minBend=Mathf.Max(.022f,arc*.7f);
            float correction=Mathf.Clamp(bend,minBend,arc+.043f)-bend;
            correction=Mathf.Clamp(correction,Mathf.Max(-.047f,.017f-rise),.061f);
            leg.knee+=tangent*(correction*settle*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.6f,1,blend)));
        }
    }
}
