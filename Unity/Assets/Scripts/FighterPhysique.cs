using UnityEngine;

namespace Gladiators
{
    internal sealed partial class FighterView
    {
        // Percent change in chest, waist, upper arm and thigh radii. These
        // are art direction for individual characters, not population averages.
        static readonly Vector4[] physique={
            new Vector4(15,-5,19,13), // Spartan
            new Vector4(5,-3,6,10),   // Samurai
            new Vector4(10,-4,8,9),   // SEAL
            new Vector4(16,12,20,16), // Viking
            new Vector4(6,4,8,14),    // Mongol
            new Vector4(11,7,9,8),    // Crusader
            new Vector4(12,3,15,14),  // Legionary
            new Vector4(7,-9,11,5),   // Zulu
            new Vector4(7,-4,8,6),    // Rajput
            new Vector4(8,-3,6,7),    // Immortal
            new Vector4(13,-6,17,12), // Jaguar
            new Vector4(17,9,20,19),  // Maori
            new Vector4(6,-5,9,10),   // Mamluk
            new Vector4(13,3,17,11),  // Highlander
            new Vector4(6,2,7,9),     // Ming
            new Vector4(10,6,12,9),   // Janissary
            new Vector4(3,-8,5,4),    // Musketeer
            new Vector4(8,-8,13,4),   // Nubian
            new Vector4(2,-6,4,7),    // Onna-bugeisha
            new Vector4(8,-6,14,15)   // Agojie
        };
        Vector3[] dressed;
        internal float MaxFitOffset {get;private set;}
        void FitPhysique(){
            // Estimate local limb centres from each mesh's weighted bind pose.
            // Blend the radial changes with the same four bone influences as
            // skinning. A hard region switch would split sleeves at the elbow.
            var centers=new Vector3[bones];
            var counts=new float[bones];
            for(int i=0;i<rest.Length;i++)for(int k=i*4;k<i*4+4;k++){
                if(weights[k]==0)continue;
                int j=joints[k];
                centers[j]+=rest[i]*weights[k];counts[j]+=weights[k];
            }
            for(int j=0;j<bones;j++)if(counts[j]>0)centers[j]/=counts[j];
            var build=physique[fighter.Rig]*.01f;
            dressed=new Vector3[rest.Length];
            for(int i=0;i<rest.Length;i++){
                var p=rest[i];
                Vector3 change=Vector3.zero;
                for(int k=i*4;k<i*4+4;k++){
                    if(weights[k]==0)continue;
                    int j=joints[k];
                    var d=p-centers[j];
                    if(j<=3||j==8||j==32){
                        float fraction=Mathf.Lerp(build.y,build.x,Ramp(1.07f,1.37f,p.y));
                        float envelope=Ramp(.86f,1.04f,p.y)*Ramp(1.60f,1.43f,p.y);
                        d=new Vector3(p.x,0,d.z*.77f)*(fraction*envelope);
                    }else if(j==9||j==10||j==33||j==34){
                        bool upper=j==9||j==33;
                        float x=Mathf.Abs(p.x);
                        d=new Vector3(Mathf.Sign(p.x)*.125f*build.x*Ramp(.49f,.26f,x),d.y*build.z,d.z*build.z);
                        d*=Ramp(.70f,.49f,x)*(upper?1:.64f);
                    }else if(j==56||j==57||j==61||j==62){
                        bool thigh=j==56||j==61;
                        d.y=0;
                        d*=build.w*(thigh?1:.72f)*Ramp(.12f,.30f,p.y)*Ramp(1.04f,.86f,p.y);
                    }else continue;
                    change+=d*(weights[k]/255f);
                }
                // Soft limit for loose clothes, packs and projecting plates.
                change*=.039f/Mathf.Sqrt(.039f*.039f+change.sqrMagnitude);
                // Keep armour and webbing on the same continuous volume as the
                // underlying ribs. Taper toward the collar, straps and belt.
                var fitted=p+change;
                float ax=Mathf.Abs(fitted.x);
                if(fitted.y>1.04f && fitted.y<1.54f && ax<.27f){
                    float y=fitted.y-1.31f;
                    float shell=Ramp(.27f,.17f,ax)*Ramp(1.04f,1.17f,fitted.y)*Ramp(1.54f,1.43f,fitted.y)
                        *Ramp(.032f,.106f,Mathf.Abs(fitted.z))*Ramp(.34f,.21f,Mathf.Abs(fitted.z));
                    float rib=(ax-.092f)/.087f, h=(y-.19f*ax)/.079f;
                    float blade=(ax-.125f)/.075f, back=(y+.01f)/.106f;
                    float front=(.004f+.022f*build.x)*Mathf.Exp(-rib*rib-h*h);
                    float rear=.005f*Mathf.Exp(-blade*blade-back*back);
                    float waist=(y+.135f+.21f*ax)/.026f;
                    float gather=.0024f*(Mathf.Exp(-waist*waist)-.74f*Mathf.Exp(-(waist+1.6f)*(waist+1.6f)));
                    // The Musketeer's narrow garment triangles reverse at full relief.
                    float room=fighter.Rig==16 ? .35f : 1f;
                    change.z+=room*Mathf.Sign(fitted.z)*shell*((fitted.z<0?front:rear)+gather);
                }
                change=Vector3.ClampMagnitude(change,.039f);
                MaxFitOffset=Mathf.Max(MaxFitOffset,change.magnitude);
                dressed[i]=p+change;
            }
        }
    }
}
