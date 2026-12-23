using UnityEngine;
namespace Gladiators {
    [System.Serializable]
    internal sealed class MovementStyle {
        public string label,note;
        // Linear offsets in mm, joint rotations in degrees, cycle and cloth are ratios.
        public float cycle,width,sink,lean,yaw,bob,lift,sway,swing,knee,trail,twist,carry,land,cloth;
        [System.Serializable] sealed class Table { public MovementStyle[] styles; }
        static MovementStyle[] all;
        internal static MovementStyle Load(int id){
            if(all==null){
                all=JsonUtility.FromJson<Table>(Resources.Load<TextAsset>("MovementStyles").text).styles;
                if(all.Length!=20)throw new System.IO.InvalidDataException("Movement roster");
            }
            var s=all[id];
            if(s.cycle<.75f||s.cycle>1.3f||s.cloth<.2f||s.cloth>2)
                throw new System.IO.InvalidDataException("Movement style "+id);
            return s;
        }
    }
    internal sealed partial class FighterView {
        internal readonly MovementStyle style;
        readonly Combatant standby;
        internal Combatant Standby=>standby;
        internal float jumpPhase;
        float flight,liftOff,landingPulse,landingAge,landingStrength,moveWeight,moveRate;
        bool airborne;
        Vector3 frontFold,rearFold,frontRate,rearRate;
        // A monotone time warp preserves the endpoints and the distance
        // travelled. Profiles differ in double-support time and push-off.
        internal float StepTime(float t){
            float bias=(style.swing-10)*.00165f;
            return Mathf.Repeat(t+bias*Mathf.Sin(4*Mathf.PI*t),1);
        }
        void ClearFootwork(){
            airborne=false;flight=liftOff=landingPulse=landingStrength=moveWeight=moveRate=0;
            landingAge=1;frontFold=rearFold=frontRate=rearRate=Vector3.zero;
        }
        void TrackStep(Combatant actor,float dt,float pace){
            Settle(ref moveWeight,ref moveRate,pace,38-8*(style.cycle-1),dt);
            bool rising=actor.clip==3&&actor.stun==0;
            if(airborne&&!rising&&actor.y<=.001f){
                landingAge=0;landingStrength=Mathf.Clamp01(actor.jumpSpeed/16f);
            }
            airborne=rising;
            landingAge+=dt;
            float body=landingAge/(.205f+style.land*.0021f);
            landingPulse=landingStrength*Ramp(0,.21f,body)*Ramp(1,.22f,body);
            float u=Mathf.Clamp01(jumpPhase);
            float apex=.46f+.0012f*(style.knee-style.trail);
            float envelope=rising?Ramp(.01f,apex,u)*Ramp(.998f,apex,u):0;
            liftOff=rising?Ramp(0,.25f,u)*Ramp(.75f,.28f,u):0;
            flight=envelope;
            // The raised knee leads on ascent, the rear heel folds later.
            for(int side=0;side<2;side++){
                bool front=side==1;
                float amt=front?style.knee:style.trail;
                float lead=front?1:-1;
                float fold=rising?Ramp(0,apex-lead*.11f,u)*Ramp(.975f,apex-lead*.11f,u):0;
                // Let a high knee travel forward and keep the trailing heel
                // underneath the hip on compact, heavily equipped guards.
                float extension=front?.98f:1.24f;
                float rise=amt+(amt-28)*.49f;
                var goal=new Vector3(lead*(amt-12)*extension,rise,lead*style.twist*1.21f)*(.001f*fold);
                ref var p=ref (front?ref frontFold:ref rearFold);
                ref var v=ref (front?ref frontRate:ref rearRate);
                Settle(ref p.x,ref v.x,goal.x,43,dt);
                Settle(ref p.y,ref v.y,goal.y,51,dt);
                Settle(ref p.z,ref v.z,goal.z,43,dt);
            }
        }
        // These offsets feed the two-bone solve before the weapon is seated.
        // Fade the guard overlay out before an authored strike or recoil.
        void ShapePosture(ref Vector3 goal,ref float arm,ref float off,ref float bendTarget,
                          ref float turnTarget,float relaxed,float phase){
            float step=2*Mathf.PI*stridePhase;
            float stride=moveWeight*relaxed;
            float wave=Mathf.Sin(step),heel=Mathf.Cos(2*step);
            float breath=Mathf.Sin(phase*.71f+.28f*style.lean);
            float load=relaxed*style.sink+landingPulse*style.land;
            goal+=new Vector3(.0028f*style.lean*relaxed-.0011f*style.knee*flight*.24f,
                -.001f*load+.0008f*style.bob*stride*heel+.0025f*breath*relaxed,
                .001f*style.sway*stride*wave+.0008f*style.twist*flight);
            bendTarget+=-style.lean*relaxed-.15f*style.land*landingPulse+flight*(style.lean-3);
            turnTarget+=style.yaw*relaxed+style.twist*flight+style.swing*wave*stride*.39f;
            arm+=style.carry*(flight+.2f*liftOff)-style.swing*stride*wave*.48f+breath*.89f*relaxed;
            off+=flight*(gear.HasShield?10+style.swing*.25f:-.72f*style.carry)+style.swing*stride*wave*.73f;
        }
    }
}
