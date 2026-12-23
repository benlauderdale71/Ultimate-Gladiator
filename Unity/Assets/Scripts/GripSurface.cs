using System.Collections.Generic;
using UnityEngine;

namespace Gladiators {
    internal sealed partial class FighterView {
        sealed partial class FieldBody {
            readonly HandleSection[] contacts=new HandleSection[2];
            readonly int[][] palmSites=new int[2][],armSites=new int[2][];
            readonly Quaternion[] turnPads=new Quaternion[2];
            readonly Vector3[] fromWrist=new Vector3[2],palmSide=new Vector3[2];
            readonly float[] palmLength=new float[2];
            void IndexHands(){
                // Build compact sets once. Unrelated skin and loose sleeves do
                // not inherit a knuckle correction when the body is skinned.
                for(int side=0;side<2;side++){
                    var sites=new List<int>();var fore=new List<int>();
                    int first=arm[side]+2;
                    for(int i=0;i<source.Length;i++){
                        int w=0,a=0;
                        for(int j=i*4;j<i*4+4;j++){
                            int joint=joints[j];
                            if(joint>=first&&joint<fingerEnd[side])w+=weights[j];
                            else if(joint==first-1||joint==first-2)a+=weights[j];
                        }
                        if(w>=104)sites.Add(i);
                        else if(a>=152)fore.Add(i);
                    }
                    palmSites[side]=sites.ToArray();armSites[side]=fore.ToArray();
                }
            }
            static Vector3 ElbowClearance(Vector3 pole,Vector3 dir,float bend,Vector3 pivot,HandleSection grip){
                // Projection of the elbow onto the longitudinal grip. The
                // remaining degree of freedom is a rotation about dir.
                Vector3 tangent=Vector3.Cross(dir,pole);
                float reach=Vector3.Dot(grip.center-pivot-bend*pole,grip.axis);
                float slope=bend*Vector3.Dot(tangent,grip.axis);
                float excess=reach-Mathf.Clamp(reach,-.092f,.092f);
                float change=Mathf.Clamp(excess*slope/(.0081f+slope*slope),-.77f,.77f);
                return (pole+change*tangent).normalized;
            }
            void SetPalmFrame(int side,HandleSection handle,Quaternion palm,Vector3 wristPoint){
                var row=palm*knuckleLine[side];
                var axis=Vector3.Dot(row,handle.axis)<0?-handle.axis:handle.axis;
                turnPads[side]=Quaternion.RotateTowards(Quaternion.identity,Quaternion.FromToRotation(row,axis),31);
                fromWrist[side]=wristPoint;
                palmSide[side]=palm*(Quaternion.Inverse(handFrame[side])*Vector3.up);
                palmLength[side]=Mathf.Max(.045f,Vector3.Distance(wristPoint,handle.center));
            }
            float FitDigit(HandleSection h,int j,Matrix4x4 parent,Vector3 pivot,float sign,float curl,int k,int side){
                // The first two links touch the wrap tangentially. Measure the
                // distance to the centre line at the plane of this finger.
                var radial=pivot-h.At(pivot);
                float d=radial.magnitude;
                float r=h.radius+(k==0?.0102f:.0086f);
                if(d<=r+.00001f)return curl;
                var axis=parent.MultiplyVector(knuckleLine[side]).normalized;
                var direction=parent.MultiplyVector(bind[j+1]-bind[j]);
                var tangent=Vector3.Cross(axis,radial)*-sign;
                var toward=tangent.normalized*r-radial.normalized*Mathf.Sqrt(d*d-r*r);
                float angle=-sign*Vector3.SignedAngle(Vector3.ProjectOnPlane(direction,axis),toward,axis);
                float shift=Mathf.Clamp(Mathf.DeltaAngle(curl,angle),-17,16);
                return curl+shift*.83f*closure[side];
            }
            void ConformHands(Equipment equipment){
                for(int s=0;s<2;s++){
                    var h=contacts[s];
                    var obstacle=equipment.OtherHandle(s);
                    if(!h.active&&!obstacle.active)continue;
                    var orientation=turnPads[s];
                    var outward=orientation*palmSide[s];
                    int hand=arm[s]+2;
                    var wristPoint=h.active?fromWrist[s]:transform[hand].MultiplyPoint3x4(bind[hand]);
                    float length=palmLength[s];
                    int fore=arm[s]+1;
                    var elbowPoint=transform[fore].MultiplyPoint3x4(bind[fore]);
                    foreach(int i in armSites[s]){
                        var before=world[i];
                        var displaced=obstacle.ClearArm(before,wristPoint,elbowPoint);
                        var after=h.ClearArm(displaced,wristPoint,elbowPoint);
                        var change=after-before;
                        if(change.sqrMagnitude>.0000001f){
                            var line=(after-displaced).sqrMagnitude>.00000001f?h:obstacle;
                            var toward=(line.At(after)-after).normalized;
                            float weight=Mathf.Clamp01(change.magnitude*39);
                            if(Vector3.Dot(toward,direction[i])>-.1f)
                                direction[i]=Vector3.Lerp(direction[i],toward,.56f*weight).normalized;
                            world[i]=after;
                        }
                    }
                    if(!h.active){
                        foreach(int i in palmSites[s])world[i]=obstacle.ClearArm(world[i],wristPoint,elbowPoint);
                        continue;
                    }
                    foreach(int i in palmSites[s]){
                        var p=world[i];
                        float t=Ramp(length*.20f,length*.88f,(p-wristPoint).magnitude);
                        var offset=p-h.center;
                        p+=t*(orientation*offset-offset);
                        var n=Vector3.Lerp(direction[i],orientation*direction[i],t).normalized;
                        var vertical=Vector3.Dot(p-h.center,h.axis);
                        var c=h.center+vertical*h.axis;
                        var radial=p-c;
                        float r=radial.magnitude;
                        float reach=Mathf.Min(vertical-h.low,h.high-vertical);
                        if(reach>-.011f&&r<h.radius+.019f){
                            // Soft tissue compresses toward the handle but may
                            // never pass through its core. End the constraint at
                            // the physical grip instead of an infinite line.
                            // At the centre of a rectangular stock a direction
                            // recovered from the palm can land on a different
                            // flat. Evaluate the bevel along that final direction.
                            var away=Vector3.ProjectOnPlane(r>.0001f?radial:outward,h.axis).normalized;
                            if(away.sqrMagnitude<.5f)away=Vector3.Cross(h.axis,Mathf.Abs(h.axis.y)<.8f?Vector3.up:Vector3.right).normalized;
                            float bore=h.RadiusAt(away,1);
                            float amount=Ramp(-.011f,0,reach);
                            float gap=r-bore;
                            if(gap<.00065f)p=Vector3.Lerp(p,c+away*(bore+.00065f),amount);
                            float contact=Ramp(.005f,-.002f,gap)*amount;
                            if(Vector3.Dot(n,away)<.15f)n=Vector3.Lerp(n,-away,.49f*contact).normalized;
                        }
                        world[i]=p;direction[i]=n;
                    }
                }
            }
        }
    }
}
