using System.IO;
using UnityEngine;

namespace Gladiators {
    internal sealed partial class FighterView {
        // One row per fighter and attack family. The capture displacements
        // are in the attack plane, relative to the rig's own strike path.
        const int BodyChannels=35;
        static short[] bodySamples;
        static void BindBodyPerformance(){
            if(bodySamples!=null)return;
            using(var stream=Read("Desktop/BodyPerformance")){
                var data=new short[20*3*33*BodyChannels];
                if(stream.BaseStream.Length!=data.Length*2)throw new InvalidDataException("Body sample count");
                for(int i=0;i<data.Length;i++)data[i]=stream.ReadInt16();
                bodySamples=data;
            }
        }
        struct BodyTake {
            public Vector3 root,chest,gaze,weapon,guard,elbow,offElbow,front,rear,knee,backKnee;
            public float shoulder,hip;
            public void Blend(BodyTake other,float t){
                root+=(other.root-root)*t;chest+=(other.chest-chest)*t;gaze+=(other.gaze-gaze)*t;
                weapon+=(other.weapon-weapon)*t;guard+=(other.guard-guard)*t;
                elbow+=(other.elbow-elbow)*t;offElbow+=(other.offElbow-offElbow)*t;
                front+=(other.front-front)*t;rear+=(other.rear-rear)*t;
                knee+=(other.knee-knee)*t;backKnee+=(other.backKnee-backKnee)*t;
                shoulder+=(other.shoulder-shoulder)*t;hip+=(other.hip-hip)*t;
            }
        }
        BodyTake take;
        static BodyTake ReadTake(int track,float t,float gain){
            float sample=Mathf.Clamp(t*16,0,32);
            int k=Mathf.Min(31,(int)sample);
            int b=(track*33+k)*BodyChannels;
            float u=sample-k;
            float Scalar(int j){
                int p=b+j;
                float y=bodySamples[p],z=bodySamples[p+BodyChannels];
                float a=k==0?y:bodySamples[p-BodyChannels],d=k==31?z:bodySamples[p+2*BodyChannels];
                return gain*.001f*(y+.5f*u*(z-a+u*(2*a-5*y+4*z-d+u*(3*(y-z)+d-a))));
            }
            Vector3 Part(int j,float scale,float limit){
                var p=new Vector3(Scalar(j),Scalar(j+1),Scalar(j+2))*scale;
                return p*(limit/Mathf.Sqrt(limit*limit+p.sqrMagnitude));
            }
            return new BodyTake{
                root=Part(0,.43f,.048f),chest=Part(3,.47f,.061f),gaze=Part(6,.6f,.024f),
                weapon=Part(9,.19f,.097f),elbow=Part(12,.51f,.108f),
                guard=Part(15,.28f,.116f),offElbow=Part(18,.48f,.096f),
                front=Part(21,.18f,.069f),knee=Part(24,.49f,.103f),
                rear=Part(27,.18f,.059f),backKnee=Part(30,.46f,.086f),
                shoulder=Mathf.Clamp(Scalar(33)*32,-14,14),hip=Mathf.Clamp(Scalar(34)*44,-9,9)
            };
        }
        void FollowBody(Attack action,float age,float dt){
            if(dt<=0)return;
            var next=new BodyTake();
            float gripWeight=0;
            if(capture&&action!=null&&!action.ranged){
                for(int i=0;i<action.Count;i++){
                    float contact=action.Beat(i);
                    float before=i==0?0:(contact+action.Beat(i-1))*.5f;
                    float after=i+1==action.Count?action.total:(contact+action.Beat(i+1))*.5f;
                    if(age<before||age>after)continue;
                    int slot=action.key=='s'?1:action.key=='d'?2:0;
                    if(action.special!=null||action.finisher!=null){
                        int pose=action.special!=null?action.special.poses[i]:action.finisher.pose;
                        slot=pose==6||pose==10?2:0;
                    }
                    if(slot==2&&(fighter.id==2||fighter.id==4||fighter.id==17))slot=0;
                    float t=age<contact?Mathf.InverseLerp(before,contact,age):1+Mathf.InverseLerp(contact,after,age);
                    float weight=Ramp(0,.4f,t)*Ramp(2,1.6f,t)*(action.Chain>1?.86f:1);
                    // Return strokes reverse the sweep around the spine without
                    // flipping the support leg or swapping the gripping hand.
                    next=ReadTake(3*fighter.id+slot,t,weight);
                    if(slot==2&&((i+action.Chain-1)&1)!=0){
                        next.shoulder*=-1;next.hip*=-1;
                        next.chest.z*=-1;next.weapon.z*=-1;next.gaze.z*=-1;
                        next.elbow.z*=-1;next.offElbow.z*=-1;
                    }
                    gripWeight=Ramp(.01f,.55f,Mathf.Abs(t-1));
                    break;
                }
            }
            FollowCapture(next,gripWeight,dt);
            take.Blend(next,1-Mathf.Exp(-dt*37));
        }
        // Rotate the bend plane without altering the two segment lengths.
        // This preserves both ends of a grip or a planted leg.
        static Vector3 BendDirection(Vector3 pole,Vector3 axis,Vector3 offset){
            var q=Vector3.ProjectOnPlane(offset,axis);
            var lateral=q-pole*Vector3.Dot(q,pole);
            return (pole+Vector3.ClampMagnitude(lateral*5.2f,.45f)).normalized;
        }
    }
}
