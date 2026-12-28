using System.Collections.Generic;
using UnityEngine;
namespace Gladiators {
    internal sealed partial class FighterView {
        // The section coordinate matches the sleeve solve. Radius is sampled
        // from the scan, never from the distance between elbow and palm.
        const int Bands=25, Facets=32;
        readonly struct ArmDress {
            internal readonly float start,end;
            internal readonly int type;
            internal readonly string dye;
            internal ArmDress(int begin,int stop,int material,string color){
                start=.01f*begin;end=.01f*stop;type=material;dye=color;
            }
        }
        static readonly ArmDress[] armDress={
            new ArmDress(49,91,2,"633a25"),new ArmDress(38,92,3,"354255"),
            new ArmDress(68,92,1,"354038"),new ArmDress(15,90,2,"553729"),
            new ArmDress(44,89,2,"573529"),new ArmDress(48,93,3,"646769"),
            new ArmDress(56,90,2,"673728"),new ArmDress(67,88,0,"977452"),
            new ArmDress(45,92,3,"755f47"),new ArmDress(50,91,2,"6b402a"),
            new ArmDress(65,90,0,"aa834f"),new ArmDress(72,90,0,"907047"),
            new ArmDress(44,92,3,"4c5658"),new ArmDress(54,90,2,"533526"),
            new ArmDress(47,92,3,"414547"),new ArmDress(50,92,1,"804037"),
            new ArmDress(63,91,0,"c2ae8e"),new ArmDress(47,90,2,"653e29"),
            new ArmDress(38,92,3,"563431"),new ArmDress(62,91,0,"78352a")
        };
        readonly float[] foreLength=new float[2],foreSize=new float[2*Bands];
        readonly Vector3[] cuffPoints=new Vector3[2*Bands*Facets];
        Mesh bracers;MeshRenderer armFinish;
        float CuffAt(int side,int row){
            var d=armDress[fighter.Rig];
            float first=d.start;
            return Mathf.Lerp(first,d.end,(float)row/(Bands-1))*foreLength[side];
        }
        // Keep each forearm ring round as the palm rolls. Transport the
        // elbow and wrist frames onto one line, then rotate both the cloth
        // and the fitted bracer with the same continuous twist profile.
        struct SleeveSpan {
            internal Vector3 origin,shaft;
            internal Quaternion near,far;
            internal bool live;
            // Cache a single shortest arc per forearm. Adjacent orientations
            // differ by at most 2.82 degrees, even at 180 degrees of twist.
            Quaternion[] turns;
            internal void Prepare(){
                if(turns==null)turns=new Quaternion[65];
                for(int i=0;i<=64;i++)turns[i]=Quaternion.Slerp(near,far,i/64f);
            }
            internal Quaternion Rotation(float t){
                float u=Ramp(.04f,.97f,t)*64;
                int i=Mathf.Min(63,(int)u);
                return Quaternion.LerpUnclamped(turns[i],turns[i+1],u-i);
            }
        }
        readonly SleeveSpan[] posedSpan=new SleeveSpan[2];
        Vector2[] sleeveChart;
        void AlignSleeves(){
            for(int s=0;s<2;s++){
                ref var frame=ref posedSpan[s];
                frame.live=false;
                if(!engaged||sourcePose||foreLength[s]<.11f||sleeveChart==null)continue;
                var arm=s==0?rightArm:leftArm;
                var glove=s==0?rightHand:leftHand;
                var raw=cuffAxis[s]*foreLength[s];
                frame.origin=arm.MultiplyPoint3x4(cuffStart[s])+(s==0?rBend:lBend);
                frame.shaft=glove.MultiplyPoint3x4(cuffStart[s]+raw)-frame.origin;
                float len=frame.shaft.magnitude,restLength=raw.magnitude;
                if(restLength<.08f||len<.54f*restLength||len>1.58f*restLength)continue;
                frame.near=Quaternion.FromToRotation(arm.MultiplyVector(raw),frame.shaft)*arm.rotation;
                frame.far=Quaternion.FromToRotation(glove.MultiplyVector(raw),frame.shaft)*glove.rotation;
                frame.Prepare();frame.live=true;
            }
        }
        Vector3 CarryRing(int side,float s,Vector3 p,Quaternion rotation){
            ref var segment=ref posedSpan[side];
            var center=cuffStart[side]+cuffAxis[side]*s;
            return segment.origin+segment.shaft*(s/foreLength[side])+rotation*(p-center);
        }
        void CutCuffs(){
            sleeveChart=new Vector2[rest.Length];
            var d=armDress[fighter.Rig];
            var tri=new List<int>();
            var color=new List<Color>();var uv=new List<Vector2>();var panel=new List<Vector4>();
            Color dye=Pattern.Dye(d.dye);
            for(int side=0;side<2;side++){
                foreach(var a in sleeves[side]){
                    sleeveChart[a.i]=new Vector2(a.s,Ramp(.47f,.9f,a.weight)*Ramp(-.007f,.060f,a.s));
                    if(a.weight>.80f)foreLength[side]=Mathf.Max(foreLength[side],a.s);
                }
                var radius=new List<float>();
                for(int r=0;r<Bands;r++){
                    int row=side*Bands+r;
                    float s=CuffAt(side,r);
                    radius.Clear();
                    foreach(var a in sleeves[side])
                        if(a.weight>.67f&&Mathf.Abs(a.s-s)<.023f)radius.Add(a.radial.magnitude);
                    radius.Sort();
                    float fit=radius.Count<4?.052f:radius[(int)(.83f*radius.Count)];
                    foreSize[row]=Mathf.Clamp(fit,.038f,fighter.Rig==3?.095f:.084f)+.004f;
                    if(fighter.Rig==3){
                        float taper=Mathf.SmoothStep(.084f,.049f,(float)r/(Bands-1));
                        foreSize[row]=Mathf.Min(foreSize[row],taper);
                    }
                    for(int c=0;c<Facets;c++){
                        float u=(float)c/Facets;
                        color.Add(dye);
                        uv.Add(new Vector2(.36f*u,s));
                        panel.Add(new Vector4(u,(float)r/(Bands-1),d.type,13));
                        if(r==0)continue;
                        int a=row*Facets+c,b=row*Facets+(c+1)%Facets;
                        tri.Add(a-Facets);tri.Add(b-Facets);tri.Add(a);
                        tri.Add(a);tri.Add(b-Facets);tri.Add(b);
                    }
                }
                for(int pass=0;pass<4;pass++)for(int r=1;r<Bands-1;r++){
                    int i=side*Bands+r;
                    foreSize[i]=.5f*foreSize[i]+.25f*(foreSize[i-1]+foreSize[i+1]);
                }
            }
            bracers=new Mesh{name="Fitted cuffs"};bracers.MarkDynamic();bracers.vertices=cuffPoints;
            bracers.SetColors(color);bracers.SetUVs(0,uv);bracers.SetUVs(1,panel);
            bracers.SetTriangles(tri,0,false);bracers.bounds=new Bounds(Vector3.up,Vector3.one*5);
            armFinish=DesktopAssets.Part(root,bracers.name,bracers,finish).GetComponent<MeshRenderer>();
        }
        readonly Vector3[] cuffAxis=new Vector3[2],cuffStart=new Vector3[2],cuffFace=new Vector3[2];
        readonly Vector3[] cuffRadial=new Vector3[2];
        void FitCuffs(){
            if(bindPoints==null||sourcePose)return;
            int id=fighter.Rig;
            for(int side=0;side<2;side++){
                Vector3 axis=cuffAxis[side].normalized;
                // At full wrist roll the sampled hand normal can point down
                // the sleeve. Transport the preceding radial through that
                // singularity instead of collapsing every ring onto its axis.
                if(axis.sqrMagnitude<.5f)axis=side==0?Vector3.left:Vector3.right;
                var radial=Vector3.ProjectOnPlane(cuffFace[side],axis);
                var previous=Vector3.ProjectOnPlane(cuffRadial[side],axis);
                if(radial.sqrMagnitude<.0025f){
                    radial=previous;
                    if(radial.sqrMagnitude<.0001f)
                        radial=Vector3.ProjectOnPlane(Mathf.Abs(axis.y)<.85f?Vector3.up:Vector3.forward,axis);
                }
                if(Vector3.Dot(radial,previous)<0)radial=-radial;
                Vector3 up=cuffRadial[side]=radial.normalized;
                Vector3 forward=Vector3.Cross(axis,up);
                var dress=armDress[id];
                float center=(dress.start+dress.end)*.5f;
                float rigid=dress.type==3?1:dress.type==2?.73f:0;
                var span=posedSpan[side];
                float bend=1-Mathf.Clamp01(Mathf.Abs(Vector3.Dot(axis,upperLine[side].normalized)));
                float loose=1-rigid;
                for(int r=0;r<Bands;r++){
                    int row=side*Bands+r;
                    float s=CuffAt(side,r),q=s/Mathf.Max(.00001f,foreLength[side]);
                    float blend=Ramp(.02f,1,q);
                    bool carry=engaged&&span.live;
                    // A fitted guard rolls as a unit. A woven cuff accepts
                    // the wrist twist and gathers on the inside of the bend.
                    var rotation=carry?span.Rotation(Mathf.Lerp(q,center,rigid)):Quaternion.identity;
                    Vector3 p=cuffStart[side]+s*cuffAxis[side];
                    var slide=Vector3.zero;
                    if(carry&&rigid>0){
                        float difference=foreLength[side]-span.shaft.magnitude;
                        slide=span.shaft.normalized*Mathf.Clamp((q-center)*difference,-.009f,.009f)*rigid;
                    }
                    float slack=Mathf.Sin(r*Mathf.PI/(Bands-1))*loose*bend;
                    float depth=r==0||r==Bands-1?-.004f:r==2||r==Bands-3?.0028f:0;
                    for(int c=0;c<Facets;c++){
                        float a=c*2*Mathf.PI/Facets;
                        float fold=dress.type<2?.0018f*Mathf.Sin(r*1.18f+Mathf.Sin(a*2)):
                            dress.type==3&&c%4==0?-.0016f:0;
                        fold+=slack*.0029f*Mathf.Sin(.84f*r+Mathf.Cos(a)+bend*1.9f);
                        var v=p+(foreSize[row]+depth+fold)*(Mathf.Cos(a)*up+Mathf.Sin(a)*forward*.93f);
                        if(carry)v=CarryRing(side,s,v,rotation)+slide;
                        else if(engaged){
                            var upperFrame=side==0?rightArm:leftArm;
                            var handFrame=side==0?rightHand:leftHand;
                            v=Vector3.LerpUnclamped(upperFrame.MultiplyPoint3x4(v)+(side==0?rBend:lBend),
                                handFrame.MultiplyPoint3x4(v),blend);
                        }else if(dynamicPose)v=upper.MultiplyPoint3x4(v);
                        cuffPoints[row*Facets+c]=v;
                    }
                }
            }
        }
        bool ShowCuffs=>!sourcePose&&bindPoints!=null&&!(fighter.Rig==2&&clip==7);
        struct Underlap {internal int vertex,band;internal float fraction,strength;}
        Underlap[] underlap;
        readonly Vector3[] centres=new Vector3[Bands*2];
        // Cut only triangles completely covered in the garment's bind chart.
        // Keep a return under both rims and use the uncut arm for the rifle.
        void CutUnderlayers(){
            int n=rest.Length;
            var blocked=new bool[n+splits.Length];
            int[] Exclude(int[] src){
                var result=new List<int>(src.Length);
                for(int j=0;j<src.Length;j+=3){
                    int a=src[j],b=src[j+1],c=src[j+2];
                    if(blocked[a]&&blocked[b]&&blocked[c])continue;
                    result.Add(a);result.Add(b);result.Add(c);
                }
                return result.ToArray();
            }
            if(shoeCut>0){
                for(int i=0;i<n;i++)blocked[i]=rest[i].y<shoeCut-.001f;
                for(int i=0;i<splits.Length;i++)
                    blocked[n+i]=(rest[splits[i].a].y+rest[splits[i].b].y)*.5f<shoeCut-.001f;
                int old=detailCut.Length;
                cutIndex=Exclude(cutIndex);detailCut=Exclude(detailCut);
                insideBoot=(old-detailCut.Length)/3;
            }
            System.Array.Clear(blocked,0,blocked.Length);
            var pins=new List<Underlap>();
            for(int side=0;side<2;side++){
                float lo=CuffAt(side,0),hi=CuffAt(side,Bands-1);
                if(hi-lo<.025f)continue;
                foreach(var a in sleeves[side]){
                    if(a.weight<.68f||a.s<lo-.024f||a.s>hi+.018f)continue;
                    float coord=Mathf.InverseLerp(lo,hi,a.s)*(Bands-1);
                    int row=Mathf.Min(Bands-2,(int)coord);
                    float overlap=Mathf.Min(a.s-lo,hi-a.s);
                    blocked[a.i]=overlap>.012f&&a.weight>.86f;
                    pins.Add(new Underlap{vertex=a.i,band=side*Bands+row,fraction=coord-row,
                        strength=Ramp(-.022f,.004f,overlap)*Ramp(.68f,.90f,a.weight)});
                }
            }
            underlap=pins.ToArray();
            if(fighter.Rig==0){
                for(int i=0;i<n;i++){
                    var p=rest[i];
                    if(p.y>1.376f||p.y>.279f&&p.y<1.041f)blocked[i]=true;
                    // Some tassels were bound to the left shin, well below
                    // the hem. Preserve the greave inside its own envelope.
                    if(p.y>.246f&&p.y<1.16f&&(p.x>.204f||Mathf.Abs(p.z+.015f)>.110f||Mathf.Abs(p.x)<.059f))blocked[i]=true;
                    if(p.y>1.14f&&p.y<1.47f&&Mathf.Abs(p.x)>.161f)blocked[i]=true;
                }
                foreach(var sleeve in sleeves)foreach(var a in sleeve)
                    if(a.weight>.72f&&a.s<.167f&&a.s>-.15f)blocked[a.i]=true;
            }
            for(int i=0;i<splits.Length;i++)blocked[n+i]=blocked[splits[i].a]&&blocked[splits[i].b];
            sleevedBase=Exclude(cutIndex);sleevedDetail=Exclude(detailCut);
            insideCuff=(detailCut.Length-sleevedDetail.Length)/3;
        }
        // Align the remaining sleeve edges to the deformed ellipse, including
        // weapon roll. Only displace radially, so the glove can't slip axially.
        void FitUnderlay(){
            if(!ShowCuffs||gearHidden||classic||illustrated||underlap==null)return;
            var surface=points;
            for(int i=0;i<centres.Length;i++){
                int k=i*Facets;
                centres[i]=(cuffPoints[k]+cuffPoints[k+Facets/2])*.5f;
            }
            foreach(var p in underlap){
                int a=p.band,b=a+1;
                var c=Vector3.LerpUnclamped(centres[a],centres[b],p.fraction);
                var axis=(centres[b]-centres[a]).normalized;
                var radial=Vector3.ProjectOnPlane(surface[p.vertex]-c,axis);
                float span=radial.magnitude;
                float limit=.87f*Mathf.LerpUnclamped(foreSize[a],foreSize[b],p.fraction)-.004f;
                if(span>limit)surface[p.vertex]-=radial*(Mathf.Min(span-limit,fighter.Rig==3?.049f:.028f)*p.strength/span);
            }
            foreach(var seam in seams)surface[seam.x]=surface[seam.y];
        }
        Vector3 SleeveAxis(int side){
            int i=(Bands*side+3)*Facets;
            var hand=sockets[1-side];
            return Quaternion.Inverse(hand.localRotation)*((cuffPoints[i]+cuffPoints[i+Facets/2])*.5f-hand.localPosition);
        }
        void FitHands(){
            if(fighter.Rig==0)return;
            // Final guard correction uses the actual dressed sleeve. The
            // source elbow can be offset from this line by several cm.
            // Turn the one-handed prop and socket about the same point.
            int id=fighter.Rig;
            bool single=id==4||id==17||id==2||id==3||id==6||id==7||id==8||id==9||id==10||id==12||id==14||id==15||id==16||id==19;
            if(ShowCuffs&&single&&(clip==0||guardBlend>.001f)){
                var rail=SleeveAxis(0).normalized;
                var axis=Vector3.Cross(Vector3.up,rail);
                var hand=sockets[1];var prop=sockets[2];
                float angle=Mathf.Asin(Mathf.Clamp(rail.y,-1,1))*Mathf.Rad2Deg;
                float room=id==16?20:14;
                float adjust=Mathf.Clamp(Mathf.Abs(angle)-room,0,32)*(clip==0?1:Ramp(.08f,.70f,guardBlend));
                if(axis.sqrMagnitude>.01f&&adjust>.01f){
                    var q=Quaternion.AngleAxis(-Mathf.Sign(angle)*adjust,hand.localRotation*axis);
                    prop.localPosition=hand.localPosition+q*(prop.localPosition-hand.localPosition);
                    prop.localRotation=q*prop.localRotation;
                    hand.localRotation=q*hand.localRotation;
                }
            }
            for(int s=0;s<2;s++){
                if(ShowCuffs){
                    var grasp=sockets[1-s];
                    Vector3 fore=grasp.localRotation*SleeveAxis(s);
                    if(fore.sqrMagnitude>.000001f){
                        var axis=grasp.localRotation*Vector3.up;
                        // A two-hand grip must use one axis, including after
                        // a late guard or weapon correction. A released hand
                        // can rotate independently with its own forearm.
                        var handle=gear.Contact(s,grasp.localPosition);
                        if(handle.active&&!gear.RifleActive){
                            axis=handle.axis;
                            if(id!=1&&Vector3.Dot(axis,grasp.localRotation*Vector3.up)<0)axis=-axis;
                        }
                        bool free=s==1&&single&&!gear.HasShield;
                        if(free)axis=Quaternion.FromToRotation(Vector3.right,-fore.normalized)*Vector3.up;
                        var outward=Vector3.ProjectOnPlane(fore,axis);
                        if(handle.active&&!gear.RifleActive&&outward.sqrMagnitude<=.000001f){
                            // A nearly end-on grip cannot determine wrist roll
                            // from the elbow alone. Carry the preceding frame.
                            gear.HoldGrip(s);
                            continue;
                        }
                        if(outward.sqrMagnitude>.000001f){
                            // The back of the glove follows its own elbow. A
                            // signed quadrant matters here, especially on the
                            // far side of the katana. Only the glove rotates.
                            var frame=Quaternion.LookRotation(outward,axis);
                            gear.SeatHand(s,SleeveAxis(s),skinDelta,Quaternion.Inverse(grasp.localRotation)*frame);
                            continue;
                        }
                    }
                }
                gear.SeatHand(s,Vector3.zero,skinDelta,Quaternion.identity);
            }
        }
        void UploadCuffs(){
            FitHands();
            armFinish.enabled=clothing.enabled&&ShowCuffs;
            if(!armFinish.enabled)return;
            if(!gearHidden&&!classic&&!illustrated){
                for(int s=0;s<2;s++){
                    var hand=sockets[1-s].localPosition;
                    var h=gear.Contact(s,hand);
                    var other=gear.OtherHandle(s);
                    if(!h.active&&!other.active)continue;
                    int a=s*Bands*Facets;
                    var elbow=(cuffPoints[a]+cuffPoints[a+Facets/2])*.5f;
                    int end=a+(Bands-1)*Facets;
                    var wrist=(cuffPoints[end]+cuffPoints[end+Facets/2])*.5f;
                    Vector3 Clear(Vector3 p)=>h.ClearArm(other.ClearArm(p,wrist,elbow),wrist,elbow);
                    for(int i=a;i<end+Facets;i++)cuffPoints[i]=Clear(cuffPoints[i]);
                    if(fighter.Rig==0)continue;
                    foreach(var sample in sleeves[s]){
                        if(sample.weight<.51f||sample.s<-.03f)continue;
                        int j=sample.i;
                        points[j]=Clear(points[j]);
                        if(FullSurface)surfacePoints[j]=Clear(surfacePoints[j]);
                    }
                }
            }
            bracers.SetVertices(cuffPoints);bracers.RecalculateNormals();
        }
    }
}
