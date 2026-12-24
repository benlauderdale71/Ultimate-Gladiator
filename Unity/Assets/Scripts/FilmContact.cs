using UnityEngine;

namespace Gladiators {
    public sealed partial class Equipment {
        internal Vector3 FilmEdge(float fraction)=>PrimaryEdge(fraction);
        internal Vector3 FilmGrip=>grip.position;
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
            internal float gap;
            internal Vector3 point,normal,edge;
            internal Kind kind;
            internal int part;
        }
        internal readonly Vector3[] joint=new Vector3[18];
        internal Vector3 origin,hilt,mid,tip,boss;
        Vector3 horizontal,vertical,normal;
        internal bool valid,weapon,shield,axe,held;
        float size;
        // Neck/head, chest, abdomen, pelvis, upper/lower arms and legs.
        static readonly int[] from={4, 3, 0,9, 6, 7,12,13, 9,10,15,16,6};
        static readonly int[] to=  {5, 4, 3,15,7, 8,13,14,10,11,16,17,12};
        static readonly float[] radius={.135f,.165f,.17f,.125f,.085f,.078f,.085f,.078f,.105f,.081f,.105f,.081f,.104f};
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
                SetLink(ref body[i],joint[from[i]],joint[to[i]],radius[i]*size);
            if(weapon){
                SetLink(ref shaft,hilt,mid,.024f*size);
                SetLink(ref edge,mid,tip,(axe?.072f:.028f)*size);
            }
        }
        internal void Read(FighterView view,bool beforeSkin=false){
            origin=view.root.position;size=view.fighter.stature;
            view.FilmJoints(joint,beforeSkin);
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
                normal=Vector3.Cross(horizontal,vertical).normalized;
                horizontalSq=Mathf.Max(.001f,horizontal.sqrMagnitude);
                verticalSq=Mathf.Max(.001f,vertical.sqrMagnitude);
                // Support of a unit circle mapped onto the rotated ellipse.
                var half=new Vector3(Mathf.Sqrt(horizontal.x*horizontal.x+vertical.x*vertical.x),
                    Mathf.Sqrt(horizontal.y*horizontal.y+vertical.y*vertical.y),
                    Mathf.Sqrt(horizontal.z*horizontal.z+vertical.z*vertical.z));
                board.lo=boss-half;board.hi=boss+half;board.r=.046f*size;
                for(int i=0;i<rims.Length;i++){
                    float angle=i*(Mathf.PI/4);
                    rims[i]=horizontal*Mathf.Cos(angle)+vertical*Mathf.Sin(angle);
                }
            }
            valid=true;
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
