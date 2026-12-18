using UnityEngine;

namespace Gladiators {
    internal sealed partial class FighterView {
        struct Performance {
            internal Vector3 mass,grip;
            internal float winding,hip,support;
        }
        Performance measured;
        // Use the same actor and time as the limb solve. The old auxiliary
        // layer sampled a different performer for the trunk and sword.
        void FollowCapture(BodyTake poseSample,float gripWeight,float dt){
            float mix=1-Mathf.Exp(-dt*49);
            var mass=Vector3.Scale(poseSample.chest,new Vector3(.82f,.49f,.49f));
            mass.y+=poseSample.root.y*.68f;
            measured.mass=Vector3.LerpUnclamped(measured.mass,mass,mix);
            measured.grip=Vector3.LerpUnclamped(measured.grip,poseSample.weapon*(gripWeight*.46f),mix);
            float twist=poseSample.shoulder*.82f-poseSample.hip*.58f;
            measured.winding=Mathf.LerpUnclamped(measured.winding,twist,mix);
            measured.hip=Mathf.LerpUnclamped(measured.hip,.67f*poseSample.hip,mix);
            float stance=Mathf.Clamp((poseSample.front.x-poseSample.rear.x)*.28f,-.021f,.021f);
            measured.support=Mathf.LerpUnclamped(measured.support,stance,mix);
        }
    }
}
