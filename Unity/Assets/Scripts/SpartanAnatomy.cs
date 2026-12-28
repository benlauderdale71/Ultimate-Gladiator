using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;
namespace Gladiators {
    internal sealed partial class FighterView {
        Mesh anatomy;
        MeshRenderer anatomyView;
        Material fleshMaterial;
        Vector3[] muscle,skinNormals;
        Vector3[] formation;
        Vector3 shieldShift;
        Vector3 GuardChannel(float t,int channel){
            float k=Mathf.Repeat(t,1)*144;
            int j=Mathf.Min(143,(int)k);
            // Periodic Catmull-Rom keeps velocity continuous at the wrap.
            Vector3 Key(int n)=>formation[5*((j+n+144)%144)+channel];
            var a=Key(-1);var b=Key(0);var c=Key(1);var d=Key(2);
            float u=k-j;
            return b+.5f*u*((c-a)+u*(2*a-5*b+4*c-d+u*(3*(b-c)+d-a)));
        }
        readonly Vector3[] armVelocity=new Vector3[2];
        readonly Vector3[] upperLine=new Vector3[2],armPole=new Vector3[2],elbows=new Vector3[2];
        readonly Vector3[] armRoots=new Vector3[2],legRoots=new Vector3[2],knees=new Vector3[2];
        static float Bell(float x)=>Mathf.Exp(-x*x);
        readonly List<int>[] shinRim={new List<int>(),new List<int>()};
        void BuildAnatomy(){
            if(fighter.Rig!=0)return;
            for(int i=0;i<rest.Length;i++){
                var p=rest[i];
                if(p.y>.335f&&p.y<.38f&&Mathf.Abs(p.x)>.066f&&Mathf.Abs(p.x)<.203f&&Mathf.Abs(p.z+.01f)<.088f)
                    shinRim[p.x<0?0:1].Add(i);
            }
            formation=new Vector3[720];
            using(var reader=DesktopAssets.Reader("ShieldGuard"))
                for(int i=0;i<formation.Length;i++)
                    formation[i]=new Vector3(reader.ReadInt16(),reader.ReadInt16(),reader.ReadInt16())*.0001f;
            BuildBronze();BuildPortrait();BuildFittings();CreateGrasps();
            anatomyView=DesktopAssets.Part(suitRoot,anatomy.name,anatomy,fleshMaterial).GetComponent<MeshRenderer>();
        }
        // Match the original glove and shoulder while moving the pole toward
        // the ribs. Travel around the shoulder-wrist axis preserves both spans.
        static float GuardRadius(float s){
            return Mathf.Lerp(.058f,.032f,s)+.004f+.004f*Bell((s-.48f)/.21f)-.0040f*Ramp(.64f,.96f,s);
        }
        void FitSpartanArm(int side){
            bool fitted=HeroOn;
            int start=side==0?12:6;
            var a=side==0?rightArm:leftArm;var h=side==0?rightHand:leftHand;
            var el=cuffStart[side];
            var basePoint=el-upperLine[side]*Mathf.Abs(bindPoints[start].x-bindPoints[start+1].x);
            var end=el+cuffAxis[side]*foreLength[side];
            Vector3 p=engaged?a.MultiplyPoint3x4(basePoint):dynamicPose?upper.MultiplyPoint3x4(basePoint):basePoint;
            Vector3 e=engaged?a.MultiplyPoint3x4(el)+(side==0?rBend:lBend):dynamicPose?upper.MultiplyPoint3x4(el):el;
            var w=engaged?h.MultiplyPoint3x4(end):dynamicPose?upper.MultiplyPoint3x4(end):end;
            Vector3 palm=pose[bones+1-side].GetColumn(3);
            w=Vector3.Lerp(w,palm,.89f);
            var d=(w-p).normalized;
            var old=Vector3.ProjectOnPlane(e-p,d);
            var toward=Vector3.ProjectOnPlane(new Vector3(-.33f,-.91f,side==0?-.56f:.43f),d);
            float reach=(w-p).magnitude;
            float mix=Ramp(.06f,.15f,reach)*Ramp(.015f,.055f,old.magnitude);
            var pole=Vector3.Lerp(old.normalized,toward.normalized,side==0?.82f:.67f).normalized;
            var last=Vector3.ProjectOnPlane(armPole[side],d);
            if(last.sqrMagnitude>.01f&&skinDelta<.1f)
                pole=Vector3.RotateTowards(last.normalized,pole,skinDelta*Mathf.Lerp(18f,4f,Ramp(.23f,.86f,guardBlend)),0);
            armPole[side]=pole;
            float amount=(.20f+.80f*guardBlend)*(1-aim)*mix;
            var bend=e+(pole*old.magnitude-old)*amount;
            if(guardBlend>0&&skinDelta>0&&skinDelta<.10f){
                // Dampen the elbow in guard without dragging it behind the
                // torso or influencing extension during an attack.
                var carried=filteredElbow[side]+(p-armRoots[side])*.42f;
                var delta=carried-bend;
                float weight=Mathf.Exp(-skinDelta*29)*Ramp(.31f,.89f,guardBlend);
                if(delta.sqrMagnitude<.01f)bend+=delta*(weight/Mathf.Sqrt(1+delta.sqrMagnitude/.000196f));
            }
            if(fitted) bend=SetElbowPlane(side,p,bend,palm);
            var targetElbow=bend;
            // Retain the bend velocity through a pole change, including the
            // transition out of a shield bash. Damping in the torso frame
            // avoids pulling the elbow behind a moving shoulder.
            if(last.sqrMagnitude>.01f&&skinDelta>0&&skinDelta<.10f){
                var movement=p-armRoots[side];
                var next=bend-filteredElbow[side]-movement*.46f;
                if(next.sqrMagnitude<.084f){
                    var v=next/skinDelta;
                    var ease=Mathf.Exp(-skinDelta*Mathf.Lerp(34,27,guardBlend));
                    var error=(v-armVelocity[side])*skinDelta*ease;
                    float give=Mathf.Lerp(.062f,.009f,guardBlend);
                    next-=error/Mathf.Sqrt(1+error.sqrMagnitude/(give*give));
                    var velocityNow=next/skinDelta;
                    float rate=velocityNow.magnitude;
                    if(rate>4.65f)velocityNow*=(4.65f+1.77f*(1-Mathf.Exp((4.65f-rate)/1.77f)))/rate;
                    armVelocity[side]=velocityNow;
                    bend=filteredElbow[side]+movement*.46f+armVelocity[side]*skinDelta;
                }else armVelocity[side]=Vector3.zero;
            }else if(skinDelta>0)armVelocity[side]=Vector3.zero;
            if(fitted)bend=CarryElbow(side,p,palm,targetElbow,bend);
            armRoots[side]=p;filteredElbow[side]=bend;
            w=SeatGrasp(side,ref bend,palm);
            elbows[side]=bend;
            // Fit the bracer to the resolved forearm, keeping its wrist end
            // aligned with the grip and avoiding a double rotation at the hinge.
            var tangent=(w-bend).normalized;
            var up=Vector3.ProjectOnPlane(cuffPoints[side*Bands*Facets]-(cuffPoints[side*Bands*Facets]+cuffPoints[side*Bands*Facets+Facets/2])*.5f,tangent);
            if(up.sqrMagnitude<.00001f)up=Vector3.ProjectOnPlane(Vector3.up,tangent);
            up.Normalize();var across=Vector3.Cross(tangent,up);
            for(int r=0;r<Bands;r++){
                int row=side*Bands+r;
                float s=Mathf.Lerp(fitted?.458f:.44f,fitted?.863f:.932f,r/(Bands-1f));
                Vector3 mid=Vector3.Lerp(bend,w,s);
                float radius=Mathf.Lerp(.058f,.032f,s)+.004f+.004f*Bell((s-.48f)/.21f);
                if(fitted)radius=GuardRadius(s);
                float rim=r==0||r==Bands-1?-.003f:r==2||r==Bands-3?.0025f:0;
                if(fitted){
                    int edge=Mathf.Min(r,Bands-1-r);
                    // Both returned lips seat inside the skin, even seen down the cuff.
                    rim=edge==0?-.018f:edge==1?.0016f:edge==2?.0021f:edge==3?-.0004f:0;
                }
                for(int c=0;c<Facets;c++){
                    float theta=c*2*Mathf.PI/Facets;
                    float binding=fitted?.0018f*(Bell((r-7-.91f*Mathf.Sin(theta))/.95f)+Bell((r-17+.83f*Mathf.Sin(theta))/.95f)):0;
                    cuffPoints[row*Facets+c]=mid+(radius+rim+binding)*(Mathf.Cos(theta)*up+.94f*Mathf.Sin(theta)*across);
                }
            }
        }
        void FitSpartan(){
            if(!anatomy)return;
            anatomyView.enabled=clothing.enabled&&ShowCuffs;
            bronzeView.enabled=anatomyView.enabled;
            if(!anatomyView.enabled)return;
            PosePortrait();
            for(int side=0;side<2;side++){
                FitSpartanArm(side);
                var k=DressedKnee(side);
                var h=Joint(side==0?15:9)+Pelvis(side);
                legRoots[side]=h;knees[side]=k;
                Vector3 greave=Vector3.zero;
                foreach(int i in shinRim[side])greave+=points[i];
                greave/=Mathf.Max(1,shinRim[side].Count);
                PoseSandals(side,k);
                PoseBronze(side,articulatedAnkle[side],k,greave);
            }
            bronzeMesh.SetVertices(bronzePoints);bronzeMesh.RecalculateNormals();
            SkinAthlete();
            fleshMaterial.SetFloat("_Hit",Mathf.Clamp01(skinFlash*.22f));
            fleshMaterial.SetFloat("_Stain",blood);
        }
        // Measure the solved mesh joints, including the wrap from the last
        // sample of the guard back to the first, after one second of warm-up.
        internal bool CheckSpartanRig(){
            BeginRound();
            const float dt=1f/60;
            float contact=0,peak=0,change=0,hem=0,hand=0,deflection=0,slip=0,axial=0;
            var previous=new Vector3[2];var step=new Vector3[2];var grip=new Vector3[2];
            for(int i=-60;i<300;i++){
                Drive(standby,0,dt);
                Animate(0,Mathf.Repeat(i/(float)Ticks(0),1),dt,0);
#if UNITY_EDITOR
                AuditHoplite(0,i);
#endif
                if(!anatomyView.enabled||!bronzeView.enabled)return false;
                for(int side=0;side<2;side++){
                    var delta=elbows[side]-previous[side];
                    if(i>=0){
                        if(!hands[side]||!hands[side].gameObject.activeInHierarchy||!fleshMaterial.shader.isSupported)return false;
                        var center=sockets[1-side].localPosition;
                        var palm=hands[side];
                        var hinge=wristCenter[side];
                        contact=Mathf.Max(contact,contactError[side]);
                        deflection=Mathf.Max(deflection,Vector3.Angle(hinge-elbows[side],palmAxis[side]));
                        slip=Mathf.Max(slip,Vector3.Distance(palm.localPosition,center));
                        axial=Mathf.Max(axial,Vector3.Angle(palm.localRotation*Vector3.up,GraspAxis(side)));
                        peak=Mathf.Max(peak,delta.magnitude);
                        change=Mathf.Max(change,(delta-step[side]).magnitude);
                        hem=Mathf.Max(hem,HemLag);
                        hand=Mathf.Max(hand,(solvedGrip[side]-grip[side]).magnitude);
                    }
                    previous[side]=elbows[side];step[side]=delta;grip[side]=solvedGrip[side];
                }
                if(i%6==0&&(!DressedOK()||!PortraitReady()))return false;
            }
            Debug.Log($"SPARTAN_HANDS guard_bend_deg={deflection:F2} center_mm={slip*1000:F2} axis_deg={axial:F2} worst_digit_gap_mm={contact*1000:F2}");
            if(!(contact<.006f&&deflection<9&&slip<.0008f&&axial<.2f))return false;
            Debug.Log($"SPARTAN_RIG elbow_mm={peak*1000:F2} change_mm={change*1000:F2} hem_mm={hem*1000:F2} hand_mm={hand*1000:F2}");
            BeginRound();
            return peak>.00001f&&peak<.020f&&change<.013f&&hem<.6f&&hand<.024f;
        }
        void ReleaseSpartan(){
            if(!anatomy)return;
            ReleaseGrasps();ReleasePortrait();ReleaseFittings();Object.Destroy(bronzeMesh);Object.Destroy(anatomy);Object.Destroy(fleshMaterial);
        }
    }
}
