using UnityEngine;

namespace Gladiators {
    internal enum GuardForm { Wall,Pike,Shield,Axe,Sabre,Longsword,Point,Pole,Staff,Dagger,Rifle,Boxer,Kicker,Wrestler,Flow,Karate }

    internal sealed partial class FighterView {
        // Step timing follows actual ground displacement. Retain some stagger
        // throughout the cycle when a lead-follow advance suits the guard.
        readonly struct Carriage {
            internal readonly float advance,lift,width,turn,sway,beat;
            internal Carriage(float reach,float lift,float width,float turn,float sway,float beat){
                advance=reach;this.lift=lift;this.width=width;this.turn=turn;this.sway=sway;this.beat=beat;
            }
        }
        Carriage carriage;
        Carriage FitCarriage(){
            switch(balance.form){
                case GuardForm.Wall: return new Carriage(.31f,.48f,.76f,3,.013f,1.85f);
                case GuardForm.Pike: return new Carriage(.39f,.4f,.59f,2,.010f,1.70f);
                case GuardForm.Shield:return new Carriage(.28f,.82f,.62f,5,.021f,2.02f);
                case GuardForm.Axe:return new Carriage(.16f,.92f,.54f,9,.024f,1.88f);
                case GuardForm.Sabre:return new Carriage(.32f,.60f,.52f,7,.019f,2.14f);
                case GuardForm.Longsword:return fighter.number==17?new Carriage(.06f,.54f,.36f,3,.012f,1.73f):new Carriage(.26f,.72f,.53f,6,.016f,1.96f);
                case GuardForm.Point:return new Carriage(.54f,.40f,.45f,4,.012f,2.19f);
                case GuardForm.Pole:return new Carriage(.25f,.77f,.65f,6,.019f,1.96f);
                case GuardForm.Staff:return new Carriage(.22f,.75f,.71f,8,.023f,2.25f);
                case GuardForm.Dagger:return new Carriage(.24f,.68f,.62f,7,.018f,2.39f);
                case GuardForm.Rifle:return new Carriage(.13f,.87f,.47f,4,.014f,2.03f);
                case GuardForm.Boxer:return new Carriage(.46f,.44f,.72f,7,.023f,3.78f);
                case GuardForm.Kicker:return new Carriage(.34f,.84f,.65f,8,.024f,3.30f);
                case GuardForm.Wrestler:return fighter.number==51?
                    new Carriage(.52f,.12f,.92f,3,.035f,1.55f):
                    new Carriage(.32f,.45f,.81f,6,.024f,2.1f);
                case GuardForm.Flow:return fighter.number==49?new Carriage(.25f,.69f,.72f,8,.022f,2.34f):new Carriage(.10f,1.03f,.85f,14,.042f,3.21f);
                default:return new Carriage(.44f,.47f,.63f,5,.016f,2.25f);
            }
        }
        float GuardClock=>stanceTime*carriage.beat*balance.cadence;
        // Use the same beat for the weight change, the free arm and the feet.
        // The raised foot always returns before the other one leaves the floor.
        void RestFoot(int side,ref Vector3 home){
            float room=(1-travelling)*standing*(1-steps.weight);
            if(room<.001f)return;
            if(fighter.number==55){
                float t=Mathf.Repeat(GuardClock/(2*Mathf.PI)+side*.5f,1);
                float outBack=Ramp(.012f,.208f,t)*Ramp(.51f,.304f,t);
                float lift=Mathf.Sin(4*Mathf.PI*Mathf.Clamp01(t*2)*.5f);
                home.x=Mathf.Lerp(home.x,.075f-.326f*outBack,room);
                home.y+=.044f*room*lift*lift;
                home.z+=(side==0?1:-1)*.048f*outBack*room;
            }else if(balance.form==GuardForm.Kicker&&side==1){
                float pulse=Mathf.Pow(.5f+.5f*Mathf.Cos(GuardClock),3);
                home.y+=room*pulse*(fighter.number==50?.029f:.016f);
                home.x-=room*pulse*.019f;
            }
        }
        void CarryGuard(ref Vector3 goal,ref float arc,ref float guard,ref float yaw,float weight){
            if(weight<=0)return;
            float breath=Mathf.Sin(GuardClock),sway=Mathf.Cos(GuardClock);
            float wave=Mathf.Lerp(breath,Mathf.Sin(stridePhase*2*Mathf.PI),travelling);
            float lift=0,cover=0,turning=0,x=0,z=0;
            switch(balance.form){
                case GuardForm.Wall: lift=-2;cover=5;turning=-2;x=.011f;break;
                case GuardForm.Pike: lift=1;cover=-2;x=.017f;turning=wave*1.6f;break;
                case GuardForm.Shield:cover=4+2*wave;lift=-3*wave;z=.012f;break;
                case GuardForm.Axe:lift=3+3*wave;cover=1-3*wave;turning=-4*wave;break;
                case GuardForm.Sabre: lift=3*wave;cover=-4;turning=5*wave;break;
                case GuardForm.Longsword:lift=2;cover=2;turning=2*wave;break;
                case GuardForm.Point:lift=-3;cover=-7;turning=4*wave;x=.016f*sway;break;
                case GuardForm.Pole:lift=2;cover=-3;turning=wave*4;break;
                case GuardForm.Staff:lift=wave*4;cover=4-3*wave;turning=6*sway;break;
                case GuardForm.Dagger:cover=3+sway*2;lift=-4+wave*2;turning=2*wave;break;
                case GuardForm.Rifle:lift=-3;cover=3;turning=1.4f*wave;break;
                case GuardForm.Boxer:lift=3-2*sway;cover=4+2*sway;turning=wave*5;z=wave*.012f;break;
                case GuardForm.Kicker:lift=1+wave*3;cover=3-wave*2;x=-.015f*sway;turning=wave*4;break;
                case GuardForm.Wrestler:lift=-4+3*wave;cover=-4-3*wave;x=.021f+.009f*sway;z=.014f*wave;break;
                case GuardForm.Flow:
                    if(fighter.number==49){lift=6*wave;cover=5-7*wave;turning=7*wave;x=.018f*sway;break;}
                    lift=9*wave;cover=-9*wave;turning=14*wave;z=-.065f*wave;x=.027f*Mathf.Cos(GuardClock*2);break;
                case GuardForm.Karate:lift=-6;cover=3;turning=wave*2;break;
            }
            // Keep the order-specific sword poses readable even where the
            // skeleton and source clip are identical. Vary arm carriage without
            // separating the hands of a two-handed grip.
            switch(fighter.number){
                case 9: turning*=.45f;cover+=3*wave;break;
                case 14: lift-=6;turning+=4;break;
                case 15: turning-=5;lift+=2;x-=.014f;break;
                case 16: lift+=12+2*sway;turning+=7;break;
                case 18: lift-=8;turning+=6*wave;break;
                case 22: lift+=9;turning*=.55f;break;
                case 23: lift+=4;turning+=3*wave;break;
                case 52: lift+=6;cover+=1;x-=.014f;turning+=4*wave;break;
                case 54: cover+=6;lift-=3;x+=.012f;break;
                case 57: cover+=4+4*wave;turning+=5*wave;break;
                case 59: lift-=5;cover-=3;x-=.043f;break;
                case 105: turning+=6;lift+=5;break;
                case 106: lift+=9;cover-=4;break;
            }
            if(gear.RifleActive)weight*=.24f;
            goal+=new Vector3(x,0,z)*weight;arc+=lift*weight;guard+=cover*weight;yaw+=turning*weight;
        }
        // Style-specific transfer through contact, then branch according to
        // what the simulation actually resolved. No forecast of a parry or
        // impact is used during preparation. The rear hand and hips carry a
        // missed swing, while a checked weapon recoils before it can travel
        // through the guard. Resolution, timing and sockets stay authoritative.
        void FinishExchange(ref BodyTake b,Attack a,float t,float gain){
            var m=a.technique;
            if(m==null||gain<=0||sourcePose||classic)return;
            float side=m.lower?(m.leg==1?1:-1):(m.yaw<0?-1:1);
            float set=Bell(t,.03f,.39f,.46f,.88f)*gain;
            float drive=Bell(t,.45f,.91f,1.04f,1.34f)*gain;
            float gather=Bell(t,1.27f,1.65f,1.7f,2)*gain;
            float settle=Bell(t,1.02f,1.27f,1.33f,1.83f)*gain;
            // Keep upper-body braces distinct, including under a firearm
            // transition. The rifle attachment and aim are resolved later.
            if(!m.lower)switch(fighter.number){
                case 13: // plant behind the rim, drop through the return
                    b.root+=new Vector3(-.016f*set+.017f*drive,-.017f*set-.012f*settle,0);
                    b.guard+=new Vector3(.023f*set,.031f*set+.018f*gather,0);
                    b.hip+=side*(3.6f*set-3*drive);
                    b.shoulder+=side*(3*set-3.2f*settle);
                    break;
                case 17: // shorter, centered preparation and earlier brake
                    b.root+=new Vector3(-.009f*set+.012f*drive-.014f*settle,-.007f*drive,0);
                    b.chest.z-=.012f*side*set;
                    b.hip+=side*(2*drive-2.3f*settle);
                    b.shoulder-=side*3.1f*gather;
                    break;
                case 49: // shifting guard and alternating redirection
                    b.root+=new Vector3(-.009f*set,.007f*drive-.009f*settle,.023f*side*(set-settle));
                    b.chest.z+=.015f*side*(settle-set);
                    b.guard+=new Vector3(.026f*set,.017f*gather,.019f*side*set);
                    b.shoulder+=side*(3*drive-4*settle);
                    break;
                case 51: // the drive stays low until the partner yields
                    b.root+=new Vector3(.018f*drive-.009f*set,-.027f*set-.012f*drive,0);
                    b.chest.x+=.009f*drive;
                    b.knee.x+=.013f*drive;
                    b.backKnee.x+=.011f*set;
                    if(m.impact==ImpactKind.Throw)b.hip+=side*(4*drive-5*settle);
                    break;
                case 71: // compact, early collection with tucked elbows
                    b.root+=new Vector3(-.013f*settle,-.013f*set-.008f*drive,-.009f*side*set);
                    b.chest.x+=.011f*set;
                    b.elbow.z-=.018f*(set+settle);
                    b.offElbow.z+=.016f*drive;
                    break;
                case 74: // longer stride, later rear-leg catch
                    b.root+=new Vector3(.008f*set+.02f*drive+.012f*settle-.014f*gather,-.006f*set-.012f*settle,0);
                    b.knee.x+=.024f*drive;
                    b.backKnee.x+=.021f*settle;
                    b.shoulder+=side*(2.5f*set-2.9f*settle);
                    break;
            }
            if(t<=1||m.ranged)return;
            // In the unresolved contact window, follow the original line.
            // Delay a whiff until all three possible hit ticks have passed.
            float missStart=1+3f/Mathf.Max(1,a.total-a.hit);
            float missed=a.struck<0&&!a.connected?
                Bell(t,missStart,missStart+.17f,1.49f,1.95f)*gain:0;
            float checkedHit=a.struck>=0&&!a.connected?settle:0;
            float held=a.connected?settle:0;
            float inertia=Mathf.Clamp01(.031f*m.push+.017f*m.damage);
            float travel=(.67f+.42f*inertia)*Mathf.Clamp(balance.step*2.45f,.75f,1.21f);
            float carry=travel*(missed-.93f*checkedHit+.19f*held);
            if(m.lower){
                b.hip+=side*2.9f*carry;
                b.chest.x-=.013f*carry;
                b.guard.y+=.018f*checkedHit;
                return;
            }
            bool control=ControlStroke(m)||m.defense==GuardKind.Clinch;
            float rotation=m.impact==ImpactKind.Cut?5.3f:m.impact==ImpactKind.Thrust?1.6f:3.4f;
            b.root.x+=.022f*carry;
            b.root.y-=.011f*missed+.006f*checkedHit;
            b.chest.z-=side*.012f*carry;
            b.hip+=side*1.5f*carry;
            b.shoulder+=side*rotation*carry;
            b.gaze.x-=.006f*checkedHit;
            if(!control){
                b.weapon.x-=.033f*checkedHit;
                b.guard.y+=.019f*checkedHit+.009f*missed;
                b.elbow.y+=.018f*(checkedHit-missed);
            }
        }
        // Shape the movement before and after each contact separately. The
        // combat clock, hit events, grips and reach stay with the original rig.
        void Phrase(ref BodyTake b,Attack a,int slot,int beat,float t,float gain){
            if(a.ranged||gain<=0)return;
            float sign=((beat+a.Chain-1)&1)==0?1:-1;
            float lever=.78f+.45f*(balance.step-.3f)+.18f*balance.width;
            float load=Mathf.Clamp(.49f+(1-balance.cadence)*.34f+(slot==2?.067f:-.048f),.32f,.65f);
            float q=Ramp(0,load,t)*Ramp(.94f,load,t);
            float transfer=Ramp(load-.15f,.9f,t)*Ramp(1.56f,1.05f,t);
            float turn=Ramp(load,.99f,t)*Ramp(1.66f,1.16f,t);
            float tail=Ramp(.98f,1.29f,t)*Ramp(1.98f,1.31f,t);
            float recover=Ramp(1.21f,1.58f,t)*Ramp(2,1.63f,t);
            float open=Ramp(.015f,.49f,Mathf.Abs(t-1));
            float hip=0,chest=0,forward=0,drop=0,side=0,hand=0,high=0,cover=0;
            switch(balance.form){
                case GuardForm.Wall:
                    forward=34*transfer-9*q;drop=13*q+5*turn;hip=3*(q-transfer);chest=4*turn;cover=24*q+14*tail;hand=-16*q+14*turn;break;
                case GuardForm.Pike:
                    forward=34*transfer-18*q;chest=5*(q-turn);hip=-4*transfer;hand=-32*q+19*tail;high=-6*tail;cover=11*turn;break;
                case GuardForm.Shield:
                    forward=24*transfer;side=14*q-9*tail;hip=-6*transfer;chest=7*(turn-q);cover=26*q+15*recover;high=19*q-18*tail;break;
                case GuardForm.Axe:
                    hip=8*(q-transfer);chest=11*q-9*turn-7*tail;forward=25*transfer-16*q;drop=14*tail-6*q;high=51*q-43*tail;cover=17*recover;break;
                case GuardForm.Sabre:
                    hip=6*(transfer-q);chest=12*(turn-q)+7*tail;side=19*(q-tail);hand=-22*q;high=26*q-12*tail+17*recover;cover=9*tail;break;
                case GuardForm.Longsword:
                    hip=6*(q-transfer);chest=8*q-10*turn;forward=19*transfer;high=36*q-24*tail;hand=22*tail;cover=high*.72f;break;
                case GuardForm.Point:
                    hip=5*(q-transfer);chest=4*q-8*turn;forward=42*transfer-13*recover;drop=10*transfer;hand=-13*q+27*turn;cover=-27*transfer;break;
                case GuardForm.Pole:
                    forward=28*transfer-15*q;chest=9*(q-turn);hip=-7*transfer;high=34*q-28*tail;cover=-17*q+18*turn;side=11*tail;break;
                case GuardForm.Staff:
                    side=24*(transfer-tail);chest=13*turn-9*q-7*recover;hip=7*transfer;high=38*q-20*tail;cover=-27*q+18*tail;break;
                case GuardForm.Dagger: case GuardForm.Rifle:
                    forward=18*transfer-12*recover;drop=7*q+8*tail;hip=4*(q-transfer);chest=8*turn-6*q;high=-18*q+14*tail;cover=16*transfer;break;
                case GuardForm.Boxer:
                    forward=21*transfer-8*recover;side=12*q;hip=7*(q-transfer);chest=10*(turn-q);cover=19*turn;hand=-14*q+24*turn;break;
                case GuardForm.Kicker:
                    hip=10*transfer-4*q;chest=7*q-10*turn;side=20*transfer;forward=12*transfer;high=-22*turn;cover=22*turn;break;
                case GuardForm.Wrestler:
                    drop=26*q+13*transfer-9*tail;forward=32*transfer-7*q;side=12*turn;hip=4*transfer;chest=5*tail;hand=19*transfer;cover=22*tail;break;
                case GuardForm.Flow:
                    side=36*(transfer-q);hip=12*(transfer-q);chest=14*turn-10*q;drop=24*transfer;high=43*(q-tail);cover=-high;break;
                case GuardForm.Karate:
                    hip=9*(transfer-q);chest=8*(turn-q);forward=26*transfer;hand=23*turn;cover=-34*turn+18*recover;break;
            }
            // Secondary actions within a discipline. Differentiate turn,
            // return and level change on either side of the shared impact.
            switch(fighter.number){
                case 9: chest*=.46f;hip*=.55f;cover+=16*tail;break;
                case 14: high-=22*q;hand-=23*recover;forward+=12*transfer;break;
                case 15: forward*=.43f;chest*=.59f;hand-=27*tail;high+=15*recover;break;
                case 16: high+=42*q-33*tail;drop+=12*tail;hip+=3*turn;break;
                case 18: high-=22*recover;drop+=17*transfer;side+=15*tail;break;
                case 22: high+=35*recover;hand-=20*tail;break;
                case 23: forward+=16*transfer;high+=14*tail;hip+=4*q;break;
                case 29: case 106: case 108: case 113:
                    float lag=Ramp(1,1.42f,t)*Ramp(1.99f,1.53f,t);
                    high+=43*tail-53*lag;chest+=7*tail-8*lag;hand+=16*lag;break;
                case 52: drop*=.33f;hip+=8*(turn-tail);cover+=29*q;hand-=24*tail;break;
                case 54: drop+=24*transfer;hand+=31*q;cover+=26*q;forward+=15*transfer;break;
                case 57: drop*=slot==0?.25f:1.23f;chest+=8*(turn-q);cover+=22*recover;break;
                case 59: forward-=16*q;drop+=21*q;hand+=34*q;cover+=30*q;break;
                case 70: high*=.58f;hip+=5*tail;hand-=14*recover;break;
                case 105: case 107: high*=.72f;side+=19*(transfer-tail);forward-=11*tail;break;
            }
            float factor=gain*lever*(slot==2?1:slot==0?.75f:.59f);
            float continuity=factor*(.23f+.77f*open);
            b.hip+=hip*sign*continuity;b.shoulder+=chest*sign*continuity;
            b.root+=new Vector3(forward,-drop,side*sign)*(.001f*continuity);
            b.chest+=new Vector3(forward*.46f,-drop*.39f,-side*.64f*sign)*(.001f*continuity);
            b.gaze+=new Vector3(-forward*.13f,0,-side*sign*.22f)*(.001f*factor);
            b.weapon+=new Vector3(hand,high,10*sign*(q-tail))*(.001f*factor*open);
            b.guard+=new Vector3(cover*.55f,cover,0)*(.001f*factor*open);
            b.elbow+=new Vector3(-q*19,high*.53f,sign*14*turn)*(.001f*factor);
            b.offElbow+=new Vector3(-turn*11,cover*.52f,-sign*16*q)*(.001f*factor);
        }
    }
}
