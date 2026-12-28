using UnityEngine;

namespace Gladiators {
    public sealed partial class Equipment {
        internal Vector3 FilmEdge(float fraction)=>PrimaryEdge(fraction);
        internal Vector3 FilmGrip=>grip.position;
        bool rimSeat;
        internal void ReleaseRim(){
            if(!rimSeat)return;
            grip.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
            rimSeat=false;
        }
        // The rigid prop is parented to its animated socket. Keep the handle
        // anchored wherever possible and allow at most 1 mm of seating in
        // the palm for a nearly axial rim contact. Validate the real prop,
        // both edges and the counter-weapon before keeping the adjustment.
        internal void SeatRim(FighterView actor,FighterView other,FilmSurface.Touch hit){
            if(rimSeat||hit.kind!=FilmSurface.Kind.Shield||hit.gap>=0||hit.gap<-.001f)return;
            var a=actor.surface;var b=other.surface;
            var arm=hit.edge-a.hilt;
            var push=hit.normal*(.00012f-hit.gap);
            var turn=arm.sqrMagnitude>.0025f?Quaternion.RotateTowards(Quaternion.identity,
                Quaternion.FromToRotation(arm,arm+push),.2f):Quaternion.identity;
            var rotation=grip.rotation;
            var anchor=grip.position;
            float counter=b.FittedTouch(a).gap;
            for(int pass=0;pass<4;pass++){
                var q=pass==2?Quaternion.identity:turn;
                var move=pass==0?Vector3.zero:Vector3.ClampMagnitude((pass==3?1.5f:1f)*(push-(q*arm-arm)),.001f);
                grip.SetPositionAndRotation(anchor+move,q*rotation);
                a.Read(actor);
                var corrected=a.FittedTouch(b);
                if(corrected.gap>=.00001f&&corrected.gap<=.001f&&b.FittedTouch(a).gap>=Mathf.Min(0,counter)){
                    rimSeat=true;return;
                }
            }
            grip.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
            a.Read(actor);
        }
        internal Vector3 ReleasePoint(bool bullet){
            if(!bullet)return grip.position;
            bool shortGun=number==45||number==69||number==112;
            float length=!Pistol?.603f:shortGun?(number==69?.141f:.244f):id==15?.318f:.363f;
            return grip.TransformPoint(V(0,shortGun?.088f:Pistol?.078f:.084f,length));
        }
        internal Vector3 FilmPoint(float fraction)=>grip.TransformPoint(EdgeAt(fraction));
        internal bool LiveShield=>HasShield&&shield.gameObject.activeInHierarchy;
        internal void ShieldAxes(out Vector3 across,out Vector3 up){
            across=shield.TransformVector(Vector3.right*BoardWidth);
            up=shield.TransformVector(Vector3.up*BoardHeight);
        }
    }

    internal sealed partial class FighterView {
        // The replacement mesh has its own proportions. Sample the same joint
        // transforms used to skin that mesh, including its final arm solve.
        sealed partial class FieldBody {
            internal Vector3 Palm(int side){
                int wrist=arm[side]+2;
                return transform[wrist].MultiplyPoint3x4(bind[wrist]+holdPoint[side]);
            }
            internal Vector3 ToeCenter(int side){
                int foot=leg[side]+2;
                // Use the final boot rotation, including the kick and the fitted
                // stance. The donor's grounded sole can still be on the floor.
                float length=Mathf.Clamp(Vector3.Dot(bind[foot+1]-bind[foot],toeLine[side]),.108f,.19f);
                var p=bind[foot]+toeLine[side]*length-Vector3.up*(.47f*bind[foot].y);
                return transform[foot].MultiplyPoint3x4(p);
            }
            internal void Landmarks(Vector3[] b,Transform root){
                Vector3 Point(int joint)=>root.TransformPoint(transform[joint].MultiplyPoint3x4(bind[joint]));
                b[0]=Point(hips);b[1]=Point(spine);b[2]=Point(spine1);
                b[3]=Point(chest);b[4]=Point(neck);b[5]=Point(head)+Vector3.up*.07f;
                for(int s=0;s<2;s++)for(int i=0;i<3;i++){
                    b[6+s*6+i]=Point(arm[s]+i);
                    b[9+s*6+i]=Point(leg[s]+i);
                }
            }
        }
        // Read only after both arm and garment solves have finished. The field
        // skeleton is indexed right to left, unlike the two original sockets.
        internal Vector3 ControlPalm(int side)=>fieldBody!=null
            ?root.TransformPoint(fieldBody.Palm(side)):sockets[1-side].position;
        // The field skeleton stores the rear chain first. The legacy rigs put
        // the lead chain first. Resolve semantic sides once, for hands and feet.
        int ContactChain(int side)=>FieldModel==(side==0)?6:12;
        internal Vector3 StrikeToe(int side){
            if(fieldBody!=null)return root.TransformPoint(fieldBody.ToeCenter(side));
            var ankle=surface.joint[ContactChain(side)+5];
            return ankle+Vector3.ClampMagnitude((Sole(side)-ankle)*1.53f,.183f*fighter.stature);
        }
        internal FilmSurface.Touch MeleeTouch(CombatMove m,FighterView target,bool guarding){
            if(filmOpponent==null){surface.ResetSweep();target.surface.ResetSweep();}
            var other=target.surface;var a=surface;var old=a.Previous;
            if(m==null||!other.valid||!a.valid)return FilmSurface.Miss;
            if(m.impact==ImpactKind.Disarm)return other.GripContact(this,m.weapon);
            if(m.weapon){
                if(m.stroke=="rim"||m.stroke=="board")return other.BoardContact(a,m.stroke=="rim",guarding);
                return other.BladeContact(a,guarding);
            }
            var first=FilmSurface.Miss;
            float scale=fighter.stature;
            if(m.lower){
                int side=m.leg-1,knee=ContactChain(side)+4,ankle=knee+1;
                if(m.legPath==LegPath.Knee){
                    other.Sweep(ref first,old.joint[knee],old.joint[knee],a.joint[knee],a.joint[knee],.103f*scale,guarding);
                    return first;
                }
                // Include the distal shin for low checks, sweeps and round kicks.
                // A retracted supporting leg must never score the other foot's hit.
                bool shin=m.legPath==LegPath.LowRound||m.legPath==LegPath.HighRound||
                    m.legPath==LegPath.ShinBlock||m.impact==ImpactKind.Sweep;
                if(shin)other.Sweep(ref first,Vector3.Lerp(old.joint[knee],old.joint[ankle],.23f),old.joint[ankle],
                    Vector3.Lerp(a.joint[knee],a.joint[ankle],.23f),a.joint[ankle],.080f*scale,guarding);
                other.Sweep(ref first,old.joint[ankle],old.toes[side],
                    a.joint[ankle],a.toes[side],.074f*scale,guarding);
                return first;
            }
            bool both=HandTie(m)||BeltFight&&(ShoulderPost(m)||m.slot==29||m.slot==52)
                ||fighter.number==49&&m.slot==40;
            for(int side=0;side<2;side++){
                if(!both&&LeadingHand(m)!=(side==1))continue;
                int shoulder=ContactChain(side),elbow=shoulder+1,wrist=elbow+1;
                if(m.stroke=="ram"){
                    other.Sweep(ref first,old.joint[shoulder],old.joint[elbow],
                        a.joint[shoulder],a.joint[elbow],.11f*scale,guarding);
                }
                if(m.stroke=="elbow"||ShoulderPost(m)||m.stroke=="check"||HandTie(m)){
                    float end=m.stroke=="elbow"?.27f:1;
                    other.Sweep(ref first,old.joint[elbow],Vector3.Lerp(old.joint[elbow],old.joint[wrist],end),
                        a.joint[elbow],Vector3.Lerp(a.joint[elbow],a.joint[wrist],end),.080f*scale,guarding);
                    if(m.stroke=="elbow")continue;
                }
                // The tool grip can be outside the hand on an imported rig.
                // Limit the fist capsule to measured hand length from the wrist.
                Vector3 Knuckle(FilmSurface s)=>s.joint[wrist]+Vector3.ClampMagnitude(
                    (s.palms[side]-s.joint[wrist])*(PalmDrive(m)?1.38f:1.16f),.135f*scale);
                other.Sweep(ref first,old.joint[wrist],Knuckle(old),a.joint[wrist],Knuckle(a),
                    (BeltFight?.080f:.063f)*scale,guarding);
            }
            return first;
        }
        internal void FilmJoints(Vector3[] b,bool beforeSkin){
            if(fieldBody!=null&&!beforeSkin)fieldBody.Landmarks(b,root);
            else{
                for(int i=0;i<18;i++)b[i]=root.TransformPoint(PoseAnchor(Joint(i),landmarks[i],bindPoints[i]));
                b[5]=root.TransformPoint(FaceCenter);
            }
        }
    }

    // Coordinates are metres before the common arena turn. Both fighters
    // plan against the previous completed pose, then adjudicate against the
    // two NEW poses. No skinned meshes or transforms are read on a worker.
    internal sealed class FilmSurface {
        internal enum Kind { Body, Shield, Steel }
        internal struct Touch {
            internal float gap,time;
            internal Vector3 point,normal,edge;
            internal Kind kind;
            internal int part;
        }
        internal readonly Vector3[] joint=new Vector3[18];
        internal readonly Vector3[] palms=new Vector3[2],toes=new Vector3[2];
        // Persist only completed poses. RelieveOverlap and ClearDressedGuard can
        // read back several provisional versions of a pose in the same frame.
        FilmSurface previous,sample;
        internal FilmSurface Previous=>previous!=null&&previous.valid?previous:this;
        internal static Touch Miss=>new Touch{gap=100,time=1};
        internal Vector3 origin,hilt,mid,tip,boss;
        Vector3 horizontal,vertical,normal;
        internal bool valid,weapon,shield,axe,held;
        float size;
        // Neck/head, chest, abdomen, pelvis, upper/lower arms and legs.
        static readonly int[] from={4, 3, 0,9, 6, 7,12,13, 9,10,15,16,6};
        static readonly int[] to=  {5, 4, 3,15,7, 8,13,14,10,11,16,17,12};
        static readonly float[] radius={.135f,.165f,.17f,.125f,.085f,.078f,.085f,.078f,.105f,.081f,.105f,.081f,.104f};
        // Widen soft-tissue contact independently of height. Keep the face,
        // weapon and shield unchanged. Calibrate the abdomen separately for
        // the rikishi, whose wrap protrudes beyond the ordinary pelvis.
        internal float buildScale=1,waistScale=1;
        internal float BodyRadius(int i){
            float scale=i==0?1:i==2?waistScale:i<4||i==12?buildScale:1+(buildScale-1)*.48f;
            return radius[i]*size*scale;
        }
        // A fitted pose is queried hundreds of times during a crowded bind.
        // Cache its unmodified centre lines and conservative bounds once.
        struct Link {
            internal Vector3 a,v,lo,hi;
            internal float vv,r;
        }
        readonly Link[] body=new Link[from.Length];
        Link board,shaft,edge;
        readonly Vector3[] rims=new Vector3[8];
        float horizontalSq,verticalSq;
        static void SetLink(ref Link link,Vector3 a,Vector3 b,float r){
            link.a=a;link.v=b-a;link.vv=Vector3.Dot(link.v,link.v);
            link.r=r;link.lo=Vector3.Min(a,b);link.hi=Vector3.Max(a,b);
        }
        internal void PrepareLinks(){
            for(int i=0;i<from.Length;i++)
                SetLink(ref body[i],joint[from[i]],joint[to[i]],BodyRadius(i));
            if(weapon){
                SetLink(ref shaft,hilt,mid,.024f*size);
                SetLink(ref edge,mid,tip,(axe?.072f:.028f)*size);
            }
        }
        internal void BeginSweep(){
            if(!valid){if(previous!=null)previous.valid=false;return;}
            if(previous==null)previous=new FilmSurface();
            previous.valid=true;previous.size=size;previous.origin=origin;
            previous.buildScale=buildScale;previous.waistScale=waistScale;
            previous.weapon=weapon;previous.shield=shield;previous.axe=axe;
            previous.hilt=hilt;previous.mid=mid;previous.tip=tip;
            previous.boss=boss;previous.horizontal=horizontal;previous.vertical=vertical;
            joint.CopyTo(previous.joint,0);palms.CopyTo(previous.palms,0);
            toes.CopyTo(previous.toes,0);rims.CopyTo(previous.rims,0);
        }
        internal void ResetSweep(){if(previous!=null)previous.valid=false;}
        internal void Read(FighterView view,bool beforeSkin=false){
            origin=view.root.position;size=view.fighter.stature;
            buildScale=view.fighter.build>0?Mathf.Clamp(view.fighter.build,.93f,1.21f):1;
            waistScale=view.fighter.number==51?1.34f:buildScale;
            view.FilmJoints(joint,beforeSkin);
            if(!beforeSkin)for(int side=0;side<2;side++){
                palms[side]=view.ControlPalm(side);
                toes[side]=view.StrikeToe(side);
            }
            var gear=view.Gear;
            held=!view.fighter.unarmed&&!gear.dropped&&gear.InHand;
            weapon=held&&!gear.SecondaryActive;
            shield=gear.LiveShield;
            axe=gear.IsHammer;
            if(held)hilt=gear.FilmGrip;
            if(weapon){mid=gear.FilmPoint(.77f);tip=gear.Tip;}
            PrepareLinks();
            if(shield){
                boss=gear.ShieldCenter;
                gear.ShieldAxes(out horizontal,out vertical);
                BoundDisc();
                for(int i=0;i<rims.Length;i++){
                    float angle=i*(Mathf.PI/4);
                    rims[i]=horizontal*Mathf.Cos(angle)+vertical*Mathf.Sin(angle);
                }
            }
            valid=true;
        }
        void BoundDisc(){
            normal=Vector3.Cross(horizontal,vertical).normalized;
            horizontalSq=Mathf.Max(.001f,horizontal.sqrMagnitude);
            verticalSq=Mathf.Max(.001f,vertical.sqrMagnitude);
            var half=new Vector3(Mathf.Sqrt(horizontal.x*horizontal.x+vertical.x*vertical.x),
                Mathf.Sqrt(horizontal.y*horizontal.y+vertical.y*vertical.y),
                Mathf.Sqrt(horizontal.z*horizontal.z+vertical.z*vertical.z));
            board.lo=boss-half;board.hi=boss+half;board.r=.046f*size;
        }
        // Closest points on finite line segments, including two points,
        // parallel axes and either end clamping against the other segment.
        static void Pair(Vector3 a,Vector3 b,Vector3 c,Vector3 d,out Vector3 p,out Vector3 q){
            Vector3 u=b-a,v=d-c,r=a-c;
            float aa=Vector3.Dot(u,u),bb=Vector3.Dot(u,v),cc=Vector3.Dot(v,v);
            float dd=Vector3.Dot(u,r),ee=Vector3.Dot(v,r);
            float denom=aa*cc-bb*bb;
            float s=denom>1e-9f?Mathf.Clamp01((bb*ee-cc*dd)/denom):0;
            float t=cc>1e-8f?Mathf.Clamp01((ee+bb*s)/cc):0;
            s=aa>1e-8f?Mathf.Clamp01((bb*t-dd)/aa):0;
            p=a+u*s;q=c+v*t;
        }
        static void Test(ref Touch best,Vector3 p,Vector3 q,float r,float thickness,Kind kind,int part){
            Vector3 d=p-q;float gap=d.magnitude-r-thickness;
            if(gap>=best.gap)return;
            var n=d.normalized;
            best=new Touch{gap=gap,normal=n,edge=p,point=q+n*r,kind=kind,part=part};
        }
        internal Vector3 Disc(Vector3 p){
            Vector3 d=p-boss;
            float x=Vector3.Dot(horizontal,d)/horizontalSq;
            float y=Vector3.Dot(vertical,d)/verticalSq;
            return boss+(horizontal*x+vertical*y)/Mathf.Max(1,Mathf.Sqrt(x*x+y*y));
        }
        // Only the final winning segment needs a unit normal and contact point.
        // Gap-only queries in the foot search need neither.
        struct Closest {
            internal float gap,radius;
            Vector3 edge,axis;
            Kind kind;
            int part;
            internal Touch Finish(){
                var n=(edge-axis).normalized;
                return new Touch{gap=gap,normal=n,point=axis+n*radius,edge=edge,kind=kind,part=part};
            }
            [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
            internal void Try(Vector3 p,Vector3 q,float r,float thickness,Kind type,int index){
                float dx=p.x-q.x,dy=p.y-q.y,dz=p.z-q.z;
                float d2=dx*dx+dy*dy+dz*dz;
                float limit=gap+r+thickness+.000004f;
                if(limit<0||d2>limit*limit)return;
                float candidate=(p-q).magnitude-r-thickness;
                if(candidate>=gap)return;
                gap=candidate;edge=p;axis=q;radius=r;kind=type;part=index;
            }
        }
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        static bool Outside(ref Link link,ref Vector3 lo,ref Vector3 hi,float d){
            // Round out by four micrometres so even tied faces are evaluated
            // in the original order, including after a near-parallel clamp.
            float pad=d+link.r+.000004f;
            return pad<0||link.lo.x-hi.x>pad||lo.x-link.hi.x>pad||
                link.lo.y-hi.y>pad||lo.y-link.hi.y>pad||link.lo.z-hi.z>pad||lo.z-link.hi.z>pad;
        }
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        static void SearchLink(ref Closest best,ref Link link,ref Vector3 a,ref Vector3 e,
            float aa,float thickness,Kind kind,int index){
            // Same closest-segment solve as Pair. Precompute the squared
            // lengths once and skip all work on separated projections.
            Vector3 c=link.a,v=link.v;
            var offset=a-c;
            float bb=Vector3.Dot(e,v),cc=link.vv;
            float dd=Vector3.Dot(e,offset),ee=Vector3.Dot(v,offset);
            float denom=aa*cc-bb*bb;
            float k=denom>1e-9f?Mathf.Clamp01((bb*ee-cc*dd)/denom):0;
            float l=cc>1e-8f?Mathf.Clamp01((ee+bb*k)/cc):0;
            k=aa>1e-8f?Mathf.Clamp01((bb*l-dd)/aa):0;
            best.Try(a+e*k,c+v*l,link.r,thickness,kind,index);
        }
        void Search(ref Closest best,Vector3 a,Vector3 b,float thickness,bool steel,bool bodyOnly,bool coreOnly,float stop){
            var e=b-a;
            float aa=Vector3.Dot(e,e);
            var lo=Vector3.Min(a,b);var hi=Vector3.Max(a,b);
            int count=coreOnly?4:body.Length;
            for(int i=0;i<count;i++){
                ref Link link=ref body[i];
                if(Outside(ref link,ref lo,ref hi,best.gap+thickness))continue;
                SearchLink(ref best,ref link,ref a,ref e,aa,thickness,Kind.Body,i);
                if(best.gap<stop)return;
            }
            if(bodyOnly)return;
            if(shield&&!Outside(ref board,ref lo,ref hi,best.gap+thickness)){
                float rel=Vector3.Dot(e,normal);
                float t=Mathf.Abs(rel)>.0001f?Mathf.Clamp01(Vector3.Dot(boss-a,normal)/rel):.5f;
                var p=a+t*e;
                // Project back to the segment to handle a grazing rim strike.
                for(int i=0;i<3;i++){
                    var q=Disc(p);
                    best.Try(p,q,board.r,thickness,Kind.Shield,20);
                    if(best.gap<stop)return;
                    if(i<2)p=a+e*Mathf.Clamp01(Vector3.Dot(q-a,e)/Mathf.Max(.00001f,aa));
                }
            }
            if(steel&&weapon){
                if(!Outside(ref shaft,ref lo,ref hi,best.gap+thickness))
                    SearchLink(ref best,ref shaft,ref a,ref e,aa,thickness,Kind.Steel,21);
                if(!Outside(ref edge,ref lo,ref hi,best.gap+thickness))
                    SearchLink(ref best,ref edge,ref a,ref e,aa,thickness,Kind.Steel,22);
            }
        }
        internal Touch Nearest(Vector3 a,Vector3 b,float thickness,bool steel,bool bodyOnly=false,bool coreOnly=false){
            var best=new Closest{gap=100};
            Search(ref best,a,b,thickness,steel,bodyOnly,coreOnly,float.NegativeInfinity);
            return best.Finish();
        }
        // A settling query runs only inside an active hit window. Interpolate
        // both actors in the same pre-camera coordinate frame. The end of a
        // moving limb or a rim can cross a stationary weapon between samples.
        FilmSurface At(float t){
            var old=Previous;
            if(old==this||t>=1)return this;
            if(sample==null)sample=new FilmSurface();
            var s=sample;s.size=size;s.buildScale=buildScale;s.waistScale=waistScale;
            for(int i=0;i<joint.Length;i++)s.joint[i]=Vector3.Lerp(old.joint[i],joint[i],t);
            s.shield=old.shield&&shield;
            if(s.shield){
                s.boss=Vector3.Lerp(old.boss,boss,t);
                s.horizontal=Vector3.Lerp(old.horizontal,horizontal,t);
                s.vertical=Vector3.Lerp(old.vertical,vertical,t);
                s.BoundDisc();
            }
            s.weapon=old.weapon&&weapon;s.axe=axe;
            if(s.weapon){
                s.hilt=Vector3.Lerp(old.hilt,hilt,t);s.mid=Vector3.Lerp(old.mid,mid,t);
                s.tip=Vector3.Lerp(old.tip,tip,t);
            }
            s.PrepareLinks();
            return s;
        }
        float Travel(bool steel){
            var old=Previous;
            if(old==this)return 0;
            float d2=0;
            for(int i=0;i<joint.Length;i++)d2=Mathf.Max(d2,(old.joint[i]-joint[i]).sqrMagnitude);
            if(steel&&weapon&&old.weapon){
                d2=Mathf.Max(d2,(hilt-old.hilt).sqrMagnitude);
                d2=Mathf.Max(d2,(mid-old.mid).sqrMagnitude);
                d2=Mathf.Max(d2,(tip-old.tip).sqrMagnitude);
            }
            float d=Mathf.Sqrt(d2);
            if(shield&&old.shield)d=Mathf.Max(d,(boss-old.boss).magnitude+
                (horizontal-old.horizontal).magnitude+(vertical-old.vertical).magnitude);
            return d;
        }
        Touch Sample(float t,Vector3 startA,Vector3 startB,Vector3 endA,Vector3 endB,float width,bool steel){
            var other=At(t);
            var a=Vector3.Lerp(startA,endA,t);var b=Vector3.Lerp(startB,endB,t);
            if(other.Crosses(a,b,out var crossing)){
                var n=Vector3.Dot(a-other.boss,other.normal)>=0?other.normal:-other.normal;
                return new Touch{time=t,kind=Kind.Shield,part=20,edge=crossing,normal=n,
                    point=crossing+n*other.board.r,gap=-other.board.r-width};
            }
            var hit=other.Nearest(a,b,width,steel);
            hit.time=t;
            return hit;
        }
        // First actual touch wins, never the deepest endpoint overlap. If
        // nothing crosses, return the final clearance for the contact tolerance.
        internal void Sweep(ref Touch first,Vector3 startA,Vector3 startB,
            Vector3 endA,Vector3 endB,float width,bool steel){
            float span=Mathf.Max((startA-endA).magnitude,(startB-endB).magnitude)+Travel(steel);
            int steps=Mathf.Clamp(Mathf.CeilToInt(span/.025f),1,96);
            Touch hit=Miss;
            for(int i=0;i<=steps;i++){
                float t=(float)i/steps;
                if(i>0&&(i-1f)/steps>first.time)return;
                hit=Sample(t,startA,startB,endA,endB,width,steel);
                if(hit.gap>0)continue;
                if(i>0){
                    float low=(i-1f)/steps;
                    for(int n=0;n<5;n++){
                        float u=(low+hit.time)*.5f;
                        var h=Sample(u,startA,startB,endA,endB,width,steel);
                        if(h.gap<=0)hit=h;else low=u;
                    }
                }
                break;
            }
            bool simultaneous=hit.gap<=0&&first.gap<=0&&hit.time==first.time;
            bool priority=simultaneous&&(hit.kind==Kind.Shield)!=(first.kind==Kind.Shield);
            if(hit.time<first.time||hit.time==first.time&&
                (priority?hit.kind==Kind.Shield:hit.gap<first.gap))first=hit;
        }
        internal Touch BladeContact(FilmSurface attacker,bool steel){
            if(!attacker.weapon)return Miss;
            var start=attacker.Previous;
            if(!start.weapon)start=attacker;
            var first=Miss;
            Sweep(ref first,start.mid,start.tip,attacker.mid,attacker.tip,attacker.axe?.065f:.026f,steel);
            Sweep(ref first,start.hilt,start.mid,attacker.hilt,attacker.mid,.023f,steel);
            return first;
        }
        internal Touch BoardContact(FilmSurface attacker,bool rim,bool steel){
            if(!attacker.shield)return Miss;
            var start=attacker.Previous;
            if(!start.shield)start=attacker;
            var first=Miss;
            for(int i=0;i<8;i++){
                int k=(i+1)%8;
                Sweep(ref first,start.boss+start.rims[i],start.boss+start.rims[k],
                    attacker.boss+attacker.rims[i],attacker.boss+attacker.rims[k],
                    .034f*attacker.size,steel);
                if(!rim&&i<4)
                    Sweep(ref first,start.boss-start.rims[i],start.boss+start.rims[i],
                        attacker.boss-attacker.rims[i],attacker.boss+attacker.rims[i],
                        .046f*attacker.size,steel);
            }
            return first;
        }
        // An edge that already spans the board has *zero* nearest-point
        // separation. Its normal is undefined. Use the nearer escape route
        // instead: withdraw through the entry face, or slide past a rim.
        internal bool Crosses(Vector3 a,Vector3 b,out Vector3 at){
            at=default;
            if(!shield)return false;
            float da=Vector3.Dot(a-boss,normal),db=Vector3.Dot(b-boss,normal);
            if(da*db>0||Mathf.Abs(da-db)<.00001f)return false;
            at=Vector3.Lerp(a,b,da/(da-db));
            return (at-Disc(at)).sqrMagnitude<.000001f;
        }
        internal bool AcrossGuard(Vector3 a,Vector3 b,Vector3 c)=>
            Crosses(a,b,out _)||Crosses(b,c,out _);
        // Stop an advancing torso or helmet from entering a board even
        // when neither weapon is in contact. Leave the attacking hands and
        // feet free to reach their impact marks. Each actor tests its own
        // head, trunk and pelvis against the same opposing core and shield.
        internal float CoreGap(FilmSurface target,Vector3 delta,float gap,float stop=float.NegativeInfinity){
            if((origin+delta-target.origin).sqrMagnitude>3.24f)return gap;
            var best=new Closest{gap=gap};
            for(int i=0;i<4;i++){
                var a=joint[from[i]]+delta;
                var b=joint[to[i]]+delta;
                target.Search(ref best,a,b,body[i].r,false,false,true,stop);
                if(best.gap<stop)return best.gap;
            }
            gap=best.gap;
            if(target.shield){
                // Gloves can reach behind a board even with the blade
                // clear. Constrain the wrist near the face or around the
                // actual rim without treating the entire plane as solid.
                var front=Vector3.Dot(origin+delta-target.boss,target.normal)>=0
                    ?target.normal:-target.normal;
                for(int k=8;k<=14;k+=6){
                    var hand=joint[k]+delta;
                    var separation=hand-target.Disc(hand);
                    float forward=Vector3.Dot(separation,front);
                    float distance=forward>=0?separation.magnitude:
                        (separation-forward*front).magnitude;
                    // Inside the outline and behind the face, planar
                    // separation is identically zero. Give the wrist a
                    // signed path to the nearer face or edge of the board.
                    if(forward<0&&distance<.00001f){
                        var d=hand-target.boss;
                        float u=Vector3.Dot(d,target.horizontal)/Mathf.Max(.001f,target.horizontal.sqrMagnitude);
                        float v=Vector3.Dot(d,target.vertical)/Mathf.Max(.001f,target.vertical.sqrMagnitude);
                        float rim=(Mathf.Sqrt(u*u+v*v)-1)*Mathf.Min(target.horizontal.magnitude,target.vertical.magnitude);
                        distance=Mathf.Max(forward,Mathf.Min(0,rim));
                    }
                    gap=Mathf.Min(gap,distance-.045f*size-.046f*target.size);
                }
            }
            return gap;
        }
        Touch ClearBoard(Vector3 a,Vector3 b,Vector3 c,Vector3 at,float thickness){
            var n=Vector3.Dot(a-boss,normal)>=0?normal:-normal;
            var end=Vector3.Dot(c-b,n)<0?c:b;
            float padding=.046f*size+thickness;
            float retract=padding-Vector3.Dot(end-boss,n);
            var hit=new Touch{kind=Kind.Shield,part=20,point=at+n*.046f*size,
                gap=-retract,normal=n,edge=end};
            Vector3 shaft=(c-a).normalized;
            // A line tangent to the rim must be perpendicular to the shaft.
            // Use the support function of the oriented elliptical board.
            Vector3 outward=at-boss;
            if(outward.sqrMagnitude<.0004f)outward=vertical;
            // A descending spear can enter under the lower rim. Test the
            // full support ellipse, including the lower and diagonal exits.
            for(int i=0;i<9;i++){
                var radial=i==0?outward:rims[i-1];
                var axis=Vector3.ProjectOnPlane(radial,shaft);
                if(axis.sqrMagnitude<.00001f)continue;
                axis.Normalize();
                float u=Vector3.Dot(axis,horizontal),v=Vector3.Dot(axis,vertical);
                float extent=Mathf.Sqrt(u*u+v*v);
                float nearest=Mathf.Min(Vector3.Dot(axis,a-boss),Vector3.Dot(axis,b-boss));
                float depth=extent+padding-Mathf.Min(nearest,Vector3.Dot(axis,c-boss));
                if(depth>=-hit.gap||depth<=0)continue;
                hit.gap=-depth;hit.normal=axis;hit.edge=at;
            }
            return hit;
        }
        internal Touch Trace(Vector3 a,Vector3 b,Vector3 c,bool broad,bool steel,bool bodyOnly=false){
            if(!bodyOnly&&shield&&(Crosses(a,b,out var strike)||Crosses(b,c,out strike)))
                return ClearBoard(a,b,c,strike,broad?.065f:.026f);
            // The edge wins an exact tie with the shaft. Search it first.
            var best=new Closest{gap=100};
            Search(ref best,b,c,broad?.065f:.026f,steel,bodyOnly,false,float.NegativeInfinity);
            Search(ref best,a,b,.023f,steel,bodyOnly,false,float.NegativeInfinity);
            return best.Finish();
        }
        internal float WeaponGap(Vector3 a,Vector3 b,Vector3 c,bool broad,float gap,float stop){
            if(shield&&(Crosses(a,b,out var strike)||Crosses(b,c,out strike)))
                return Mathf.Min(gap,ClearBoard(a,b,c,strike,broad?.065f:.026f).gap);
            var best=new Closest{gap=gap};
            Search(ref best,b,c,broad?.065f:.026f,true,false,false,stop);
            if(best.gap>=stop)Search(ref best,a,b,.023f,true,false,false,stop);
            return best.gap;
        }
        // Move the left pose by delta relative to the right. Every candidate
        // must clear both tools and both cores, including the fitted shields.
        internal float FittedGap(FilmSurface other,Vector3 delta,float stop){
            float gap=1;
            if(weapon)gap=other.WeaponGap(hilt+delta,mid+delta,tip+delta,axe,100,stop);
            if(gap<stop)return gap;
            if(other.weapon)gap=WeaponGap(other.hilt-delta,other.mid-delta,other.tip-delta,other.axe,gap,stop);
            if(gap<stop)return gap;
            gap=CoreGap(other,delta,gap,stop);
            return gap<stop?gap:other.CoreGap(this,-delta,gap,stop);
        }
        internal Touch FittedTouch(FilmSurface other)=>weapon?other.Trace(hilt,mid,tip,axe,true):Miss;

        // A torso/board conflict can exhaust the persistent foot offset.
        // Resolve the remaining blade penetration locally, rechecking both
        // weapons and refusing to deepen a core contact. Leave the next
        // plant unchanged and cap each actor's displacement at 18 mm.
        internal bool TryBladeExit(FilmSurface other,out Vector3 step){
            step=Vector3.zero;
            var a=FittedTouch(other);
            var b=other.FittedTouch(this);
            if(Mathf.Min(a.gap,b.gap)>=-.001f)return false;
            var dir=a.gap<b.gap?a.normal:-b.normal;
            dir.y=0;
            dir=dir.sqrMagnitude>.0001f?dir.normalized:Vector3.left;
            float core=Mathf.Min(0,CoreGap(other,Vector3.zero,1));
            float back=Mathf.Min(0,other.CoreGap(this,Vector3.zero,1));
            bool Clear(Vector3 d){
                const float margin=.0001f;
                if(weapon&&other.WeaponGap(hilt+d,mid+d,tip+d,axe,1,margin)<margin)return false;
                if(other.weapon&&WeaponGap(other.hilt-d,other.mid-d,other.tip-d,other.axe,1,margin)<margin)return false;
                return CoreGap(other,d,1,core)>=core&&other.CoreGap(this,-d,1,back)>=back;
            }
            float bound=.036f;
            for(int i=0;i<16;i++){
                var axis=Quaternion.AngleAxis((i%2==0?1:-1)*((i+1)/2)*22.5f,Vector3.up)*dir;
                float lo=0;
                for(int j=1;j<=4;j++){
                    float hi=bound*(j*.25f);
                    if(!Clear(axis*hi)){lo=hi;continue;}
                    for(int k=0;k<7;k++){
                        float m=(lo+hi)*.5f;
                        if(Clear(axis*m))hi=m;else lo=m;
                    }
                    bound=hi;step=axis*(.5f*hi);
                    break;
                }
            }
            return step.sqrMagnitude>0;
        }
        // An almost tangent blade can be caught a fraction of a millimetre
        // inside the rim after the other wrist has settled. Project the actual
        // contact normal onto the floor, sharing a tiny shift between feet.
        // If the other weapon or a torso blocks the shift, let the full
        // constrained solver search for a safe direction instead.
        internal bool TryFineStep(FilmSurface other,Touch first,Touch second,out Vector3 step){
            step=Vector3.zero;
            float gap=Mathf.Min(first.gap,second.gap);
            if(gap>=0||gap<-.001f)return false;
            var axis=first.gap<=second.gap?first.normal:-second.normal;
            axis.y=0;
            float norm=axis.sqrMagnitude;
            if(norm<.0001f)return false;
            var delta=axis*((.00015f-gap)/norm);
            if(delta.sqrMagnitude<=.004f*.004f && FittedGap(other,delta,.000025f)>=.000025f){
                step=delta*.5f;return true;
            }
            // The glove can already be resting on the board when a blade
            // clips its rim. Check both tools independently and never deepen
            // either existing body contact. Search no farther than 2 mm each.
            float core=CoreGap(other,Vector3.zero,1);
            float back=other.CoreGap(this,Vector3.zero,1);
            if(core<-.005f||back<-.005f)return false;
            float best=.004001f;
            var along=axis/Mathf.Sqrt(norm);
            var tangent=new Vector3(-along.z,0,along.x);
            for(int i=0;i<=14;i++){
                float t=(i%2==0?-1:1)*((i+1)/2)*.25f;
                var ray=along+tangent*t;
                float length=ray.magnitude;
                float min=(.00008f-gap)*length/Mathf.Sqrt(norm);
                if(min>best)continue;
                for(float d=min;d<best;d+=.00025f){
                    var candidate=ray*(d/length);
                    if(weapon&&other.WeaponGap(hilt+candidate,mid+candidate,tip+candidate,axe,1,.000025f)<.000025f)continue;
                    if(other.weapon&&WeaponGap(other.hilt-candidate,other.mid-candidate,other.tip-candidate,other.axe,1,.000025f)<.000025f)continue;
                    if(CoreGap(other,candidate,1)<Mathf.Min(core,0)||other.CoreGap(this,-candidate,1)<Mathf.Min(back,0))continue;
                    best=d;step=candidate*.5f;break;
                }
            }
            return best<=.004f;
        }

        // A disarm requires the actual glove or handle, never an arbitrary
        // chest contact or the far end of a long weapon. Check for an
        // intervening shield on each candidate before accepting the closest.
        internal Touch GripContact(FighterView source,bool lever){
            var best=new Touch{gap=100};
            if(!held)return best;
            var attacker=source.surface;
            int wrist=(joint[8]-hilt).sqrMagnitude<(joint[14]-hilt).sqrMagnitude?8:14;
            var hand=hilt+Vector3.ClampMagnitude(joint[wrist]-hilt,.112f*size);
            void Section(Vector3 a,Vector3 b,float thickness){
                Pair(a,b,hand,hilt,out var p,out var q);
                if(shield&&(Crosses(a,p,out _)||Crosses(p,q,out _)))return;
                Test(ref best,p,q,.056f*size,thickness,Kind.Body,wrist==8?5:7);
            }
            if(lever){
                if(!attacker.weapon)return best;
                Section(attacker.hilt,attacker.mid,.023f);
                Section(attacker.mid,attacker.tip,attacker.axe?.065f:.026f);
            }else{
                for(int side=0;side<2;side++){
                    if(side==0&&attacker.held||side==1&&(attacker.shield||source.Gear.DoubleGrip&&attacker.held))continue;
                    var palm=source.ControlPalm(side);
                    int index=(attacker.joint[8]-palm).sqrMagnitude<(attacker.joint[14]-palm).sqrMagnitude?8:14;
                    var start=palm+Vector3.ClampMagnitude(attacker.joint[index]-palm,.095f*attacker.size);
                    if(shield&&Crosses(attacker.joint[index-1],start,out _))continue;
                    Section(start,palm,.052f*attacker.size);
                }
            }
            return best;
        }
        internal Vector3 Mark(Attack attack,int facing,bool guarding,int rig){
            bool high=attack.line==1,low=attack.line==3||attack.line<0&&attack.key=='s'&&Duel.LowSecondary(rig);
            var front=Vector3.right*facing;
            if(guarding&&shield)return Disc(boss+Vector3.up*(high?.18f:low?-.20f:0))+front*.055f;
            if(attack.technique?.impact==ImpactKind.Disarm&&held)return hilt;
            if(guarding&&weapon)return Vector3.Lerp(hilt,mid,.58f)+front*.04f;
            if(attack.technique!=null){
                var move=attack.technique;
                if(move.impact==ImpactKind.Lock){
                    if(move.line==1)return joint[4]+front*.102f*size;
                    int hand=(joint[8].x-joint[14].x)*facing>0?8:14;
                    return Vector3.Lerp(joint[hand-1],joint[hand],.46f);
                }
                if(move.impact==ImpactKind.Throw)return Vector3.Lerp(joint[0],joint[3],low?.12f:.77f)+front*.15f;
            }
            if(high)return joint[5]+front*.142f*size;
            if(low){
                int leg=(joint[10].x-joint[16].x)*facing>0?10:16;
                return Vector3.Lerp(joint[leg],joint[leg-1],.33f)+front*.112f*size;
            }
            return Vector3.Lerp(joint[0],joint[4],guarding?.84f:.61f)+front*.17f*size;
        }
    }
}
