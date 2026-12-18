using UnityEngine;
using System.IO;

namespace Gladiators {
    internal sealed partial class FighterView {
        // CMU motion windows. Each row contains pelvis-relative upper body,
        // shoulder line, effector displacement, pelvic yaw and stance spread.
        // See work/unity/BakeCapture.cjs for the recorded source windows.
        const int Samples=33, Channels=9, Variants=13;
        static short[] recording;
        static void LoadStrikeData(){
            if(recording!=null)return;
            using(var r=Read("Desktop/StrikeCurves")){
                if(r.BaseStream.Length!=Variants*Samples*Channels*2)
                    throw new InvalidDataException("Strike capture layout");
                var values=new short[Variants*Samples*Channels];
                for(int i=0;i<values.Length;i++)values[i]=r.ReadInt16();
                recording=values;
            }
        }
        struct Performance {
            internal Vector3 mass,grip;
            internal float winding,hip,support;
        }
        // Outward and returning cuts have different captured shoulder paths.
        static readonly int[] firstCut={9,5,0,7,1,6,8,8,3,9,7,4,5,7,6,8,9,2,3,4};
        static readonly int[] returnCut={8,6,1,5,2,7,9,10,4,8,5,3,4,6,3,9,8,0,4,3};
        Performance measured;
        static float Curve(int clip,float sample,int channel){
            int i=Mathf.Min(31,(int)sample);
            int k=(clip*Samples+i)*Channels+channel;
            float t=sample-i,b=recording[k],c=recording[k+Channels];
            float a=i==0?b:recording[k-Channels],d=i==31?c:recording[k+2*Channels];
            return b+.5f*t*(c-a+t*(2*a-5*b+4*c-d+t*(3*(b-c)+d-a)));
        }
        void FollowCapture(Attack a,float age,float dt){
            if(dt<=0)return;
            var target=new Performance();
            if(capture&&a!=null&&!a.ranged){
                int id=fighter.id;
                for(int i=0;i<a.Count;i++){
                    float beat=a.Beat(i);
                    float before=i==0?0:.5f*(a.Beat(i-1)+beat);
                    float after=i+1==a.Count?a.total:.5f*(a.Beat(i+1)+beat);
                    if(age<before||age>after)continue;
                    int action=a.special!=null?a.special.poses[i]:a.finisher!=null?a.finisher.pose:a.move.pose;
                    bool blade=a.special!=null||a.finisher!=null?action==6||action==10:a.key=='d';
                    bool kick=!blade&&a.key=='s'&&a.finisher==null&&
                        (fighter.moves[1]=="Boot"||fighter.moves[1]=="Kick"||fighter.moves[1]=="Knee");
                    bool back=((i+a.Chain-1)&1)!=0;
                    int index=kick?((id&1)==0?11:12):blade?(back?returnCut:firstCut)[id]:(id+a.Chain+i)%3;
                    float t=age<beat?Mathf.InverseLerp(before,beat,age):1+Mathf.InverseLerp(beat,after,age);
                    float u=t*16;
                    float envelope=Ramp(0,.34f,t)*Ramp(2,1.5f,t);
                    float v=envelope*(a.finisher!=null?1.06f:a.Chain>1?.78f:1);
                    target.mass=Vector3.ClampMagnitude(new Vector3(Curve(index,u,0)*.48f,
                        Curve(index,u,1)*.61f,Curve(index,u,2)*.27f)*(.001f*v),.068f);
                    target.winding=Mathf.Clamp((Curve(index,u,3)-Curve(index,u,7))*.025f,-11,11)*v;
                    target.hip=Curve(index,u,7)*.028f*v;
                    target.support=Mathf.Clamp(Curve(index,u,8)*.00012f,-.021f,.021f)*v;
                    // Keep captured wrist timing while retaining each weapon's
                    // actual contact socket. Kicks use the free arm for balance.
                    float avoid=Ramp(.01f,.55f,Mathf.Abs(t-1));
                    var limb=new Vector3(Curve(index,u,4),Curve(index,u,5),Curve(index,u,6));
                    target.grip=Vector3.ClampMagnitude(limb*(kick?-.000033f:.000091f),.074f)*v*avoid;
                    break;
                }
            }
            float mix=1-Mathf.Exp(-dt*49);
            measured.mass=Vector3.LerpUnclamped(measured.mass,target.mass,mix);
            measured.grip=Vector3.LerpUnclamped(measured.grip,target.grip,mix);
            measured.winding=Mathf.LerpUnclamped(measured.winding,target.winding,mix);
            measured.hip=Mathf.LerpUnclamped(measured.hip,target.hip,mix);
            measured.support=Mathf.LerpUnclamped(measured.support,target.support,mix);
        }
    }
}
