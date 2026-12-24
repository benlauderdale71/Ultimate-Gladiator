#if JADE_HDRP
using UnityEngine;

namespace Gladiators
{
    public sealed partial class Equipment
    {
        // The prop's local Y is length and its cutting edge is -Z. Sampling
        // the final socket here includes the V() reflection and costume fit.
        internal Matrix4x4 JadeGrip=>grip.localToWorldMatrix;
        internal Matrix4x4 JadeBoard=>shield.localToWorldMatrix;
    }

    internal sealed partial class FighterView
    {
        Attack jadeBindAttack;
        int jadeBindAge;
        FilmSurface.Touch jadeBind;
        internal void RememberBind(Attack a,FilmSurface.Touch touch){
            if(a==null||!BladeAttack(a)||a.age<a.hit-4||a.age>a.hit+2)return;
            jadeBindAge=a.age;jadeBindAttack=a;jadeBind=touch;
        }
        internal bool JadeIntercept(Attack a,out FilmSurface.Touch touch){
            touch=jadeBind;
            return a!=null&&jadeBindAttack==a&&a.age>=jadeBindAge&&a.age-jadeBindAge<=3;
        }

        // Same carry correction as ClearDressedGuard, applied once after
        // solving the entire pair. A pole and its two hands stay rigid.
        internal void FitSteel(Quaternion rotation,Vector3 delta){
            var q=(Quaternion.Inverse(root.rotation)*rotation*root.rotation).normalized;
            var adjust=Around(root.InverseTransformPoint(surface.hilt),q,root.InverseTransformVector(delta));
            if(fieldBody!=null)fieldBody.RefitGuard(this,adjust,q);
            else{
                MoveHilt(adjust,gear.DoubleGrip);
                for(int k=0;k<2;k++)solvedGrip[k]=pose[bones+k].GetColumn(3);
                float previous=skinDelta;
                try{skinDelta=0;SkinFrame(false);}finally{skinDelta=previous;}
            }
            surface.Read(this);
        }
    }

    // All positions are in the common, pre-StagePair frame in metres.
    // Commit only after the other constraints have finished. In particular
    // never fetch previous transforms from the camera-rotated stage.
    internal sealed class JadeSteel
    {
        internal float SteelGap {get;private set;}=1;
        internal float ShieldGap {get;private set;}=1;
        internal float SteelResidual {get;private set;}
        internal float ShieldResidual {get;private set;}
        internal int Corrections {get;private set;}
        internal float OwnGap {get;private set;}=1;
        internal float OwnResidual {get;private set;}
        const float Margin=.002f;
        struct Bar {
            internal Vector3 a,b;
            internal float r;
            internal Bar(Vector3 a,Vector3 b,float radius){this.a=a;this.b=b;r=radius;}
            internal Vector3 At(float u)=>a+(b-a)*u;
            internal Bar Between(Bar end,float t)=>new Bar(
                Vector3.LerpUnclamped(a,end.a,t),Vector3.LerpUnclamped(b,end.b,t),r);
            internal float Travel(Bar other)=>Mathf.Max((other.a-a).magnitude,(other.b-b).magnitude);
        }
        sealed class Tool {
            internal readonly Bar[] bars=new Bar[14];
            internal int count;
            internal Vector3 origin,grip;
            internal Quaternion turn;
            internal Quaternion Frame=>model.rotation;
            Matrix4x4 model;
            float scale;
            internal void Read(FighterView v,bool axe){
                count=0;turn=Quaternion.identity;grip=origin=v.surface.hilt;
                if(!v.surface.weapon)return;
                model=v.Gear.JadeGrip;scale=model.MultiplyVector(Vector3.up).magnitude;
                if(axe){
                    // Full exposed haft, poll, then overlapping strips following
                    // the forged cheek from the beard to the high corner. The
                    // central Tip property alone misses 19 cm of cutting edge.
                    Line(-.16f,0,.569f,0,.024f);
                    Line(.526f,-.056f,.526f,.014f,.036f);
                    for(int k=0;k<=10;k++){
                        float t=k*.1f;
                        float h=.526f+.093f*t-.049f;
                        float edge=.335f+.282f*t;
                        float z=.181f-.046f*(2*t-1)*(2*t-1);
                        Line(h,0,edge,z,.0195f);
                    }
                }else{
                    Line(-.18f,0,.081f,0,.021f);
                    for(int k=0;k<6;k++){
                        float u=k/6f,t=(k+1)/6f;
                        Line(.081f+.759f*u,-.063f*u*u,.081f+.759f*t,-.063f*t*t,.017f-.004f*u);
                    }
                }
            }
            void Line(float y,float z,float h,float f,float radius){
                bars[count++]=new Bar(model.MultiplyPoint3x4(new Vector3(0,y,-z)),
                    model.MultiplyPoint3x4(new Vector3(0,h,-f)),radius*scale);
            }
            // Avoid a one-tick weapon flip when the fitted guard changes sides.
            // Limit the change in the rigid handle frame, preserving the reach
            // of a fast tip and retaining both grips.
            internal bool Follow(Tool previous){
                if(count==0 || count!=previous.count)return false;
                var from=previous.model.rotation;
                var to=model.rotation;
                float jump=Quaternion.Angle(from,to);
                if(jump<=19)return false;
                turn=(Quaternion.RotateTowards(from,to,Mathf.Max(19,jump-52))*Quaternion.Inverse(to)).normalized;
                for(int i=0;i<count;i++){
                    var item=bars[i];
                    bars[i]=new Bar(grip+turn*(item.a-grip),grip+turn*(item.b-grip),item.r);
                }
                return true;
            }
            internal bool Shift(Vector3 point,Vector3 push){
                // Rotate around the actual grasp first. Translate only the
                // unsatisfied component, bounded across all solver iterations.
                Vector3 arm=point-grip;
                Quaternion q=Quaternion.identity;
                if(arm.sqrMagnitude>.0049f){
                    Vector3 tangent=Vector3.ProjectOnPlane(push,arm);
                    var want=Quaternion.FromToRotation(arm,arm+tangent);
                    var total=Quaternion.RotateTowards(Quaternion.identity,want*turn,Mathf.Max(40f,Quaternion.Angle(Quaternion.identity,turn)));
                    q=(total*Quaternion.Inverse(turn)).normalized;
                }
                Vector3 remainder=push-(q*arm-arm);
                var move=Vector3.ClampMagnitude(grip-origin+Vector3.ClampMagnitude(remainder,.025f),.068f)-(grip-origin);
                if((q*arm-arm+move).sqrMagnitude<.00000001f)return false;
                for(int i=0;i<count;i++){
                    var item=bars[i];
                    bars[i]=new Bar(grip+move+q*(item.a-grip),grip+move+q*(item.b-grip),item.r);
                }
                grip+=move;turn=(q*turn).normalized;
                return true;
            }
            // A contact normal can alternate between the beard and the haft
            // when both straddle the plank. Only after the swept solve has
            // stalled, seek a common separating plane for the entire prop.
            // A rim plane permits the tool to stay beside the shield.
            internal bool FreeBoard(Board board,bool searchRim=false){
                if(!board.valid || count==0)return false;
                Vector3 center=board.center, offset=grip-center;
                Vector3 face=board.rotation*Vector3.forward;
                float axial=Vector3.Dot(offset,face);
                Vector3 radial=offset-face*axial;
                if(axial<0)face=-face;
                Vector3 rim=radial.sqrMagnitude>.000001f?radial.normalized:board.rotation*Vector3.right;
                float best=float.PositiveInfinity;
                Quaternion rotation=Quaternion.identity;
                Vector3 move=Vector3.zero;
                // An oblique poll can be much closer to one side of the rim
                // than its grip. Search both ways around that rim in a jam.
                Vector3 tangent=Vector3.Cross(face,rim);
                int retries=searchRim?9:1;
                for(int j=0;j<retries;j++){
                float yaw=(j%2==0?1:-1)*((j+1)/2)*Mathf.PI/12;
                var outside=rim*Mathf.Cos(yaw)+tangent*Mathf.Sin(yaw);
                for(int n=j==0?0:1;n<=(searchRim?12:6);n++){
                    float angle=n*Mathf.PI/12;
                    float side=Mathf.Sin(angle);
                    var normal=face*Mathf.Cos(angle)+outside*side;
                    float limit=board.thickness+Margin+board.radius*side-Vector3.Dot(offset,normal);
                    Vector3 worst=Vector3.zero;
                    float low=float.PositiveInfinity;
                    for(int i=0;i<count;i++){
                        var line=bars[i];
                        var p=Vector3.Dot(line.a-line.b,normal)<0?line.a:line.b;
                        float gap=Vector3.Dot(p-grip,normal)-line.r;
                        if(gap<low){low=gap;worst=p-grip;}
                    }
                    var hinge=Vector3.Cross(worst,normal).normalized;
                    for(int step=0;step<=(searchRim?10:8);step++){
                        // Charge 6 mm of wrist travel for each four degrees.
                        float cost=step*.006f;
                        if(cost*cost>=best||step>0&&hinge.sqrMagnitude<.5f)break;
                        float half=step*2*Mathf.Deg2Rad;
                        var axis=hinge*Mathf.Sin(half);
                        var q=new Quaternion(axis.x,axis.y,axis.z,Mathf.Cos(half));
                        var inverse=new Quaternion(-q.x,-q.y,-q.z,q.w);
                        var direction=inverse*normal;
                        float shift=0;
                        for(int i=0;i<count;i++){
                            var line=bars[i];
                            float nearest=Mathf.Min(Vector3.Dot(line.a-grip,direction),Vector3.Dot(line.b-grip,direction));
                            shift=Mathf.Max(shift,limit+line.r-nearest);
                        }
                        float score=cost*cost+shift*shift;
                        if(shift>(searchRim?.118f:.068f)||score>=best)continue;
                        best=score;rotation=q;move=normal*shift;
                    }
                }
                }
                if(!float.IsFinite(best)||best<1e-10f)return false;
                for(int i=0;i<count;i++){
                    var line=bars[i];
                    bars[i]=new Bar(grip+move+rotation*(line.a-grip),grip+move+rotation*(line.b-grip),line.r);
                }
                grip+=move;turn=(rotation*turn).normalized;
                return true;
            }
            internal void Apply(FighterView v){
                if((grip-origin).sqrMagnitude>1e-10f||turn.x*turn.x+turn.y*turn.y+turn.z*turn.z>1e-10f)
                    v.FitSteel(turn,grip-origin);
            }
        }
        struct Board {
            internal bool valid;
            internal Vector3 center;
            internal Quaternion rotation;
            internal float radius,thickness,scale;
            internal void Read(FighterView view){
                valid=view.surface.shield;
                if(!valid)return;
                var m=view.Gear.JadeBoard;
                // Centre of the 25 mm plank, plus the front crown, rim and stitching.
                center=m.MultiplyPoint3x4(new Vector3(0,0,.009f));
                rotation=Quaternion.LookRotation(m.MultiplyVector(Vector3.back),m.MultiplyVector(Vector3.up));
                scale=Mathf.Max(m.MultiplyVector(Vector3.right).magnitude,m.MultiplyVector(Vector3.up).magnitude);
                radius=.39f*scale;thickness=.021f*scale;
            }
            internal Bar Local(Bar line){
                var inverse=Quaternion.Inverse(rotation);
                return new Bar(inverse*(line.a-center),inverse*(line.b-center),line.r);
            }
            internal Vector3 World(Vector3 p)=>center+rotation*p;
            internal Vector3 Disc(Vector3 p){
                p.z=0;return Vector3.ClampMagnitude(p,radius);
            }
        }
        sealed class Sample {
            internal readonly Tool left=new Tool(),right=new Tool();
            internal Board board;
            internal void Read(FighterView l,FighterView r){
                left.Read(l,true);right.Read(r,false);board.Read(l);
            }
        }
        struct Constraint {
            public bool shield;
            public Vector3 leftPoint,rightPoint,normal;
            public float depth,time;
            public int l,r;
        }
        readonly Sample old=new Sample(),now=new Sample();
        Duel previous;
        int previousTick=-1;
        bool sweep;

        // Closest pair on two finite segments. Handles parallel axes and
        // degenerate caps including the shield boss.
        static void Pair(Bar a,Bar b,out float s,out float t){
            Vector3 u=a.b-a.a,v=b.b-b.a,w=a.a-b.a;
            float aa=Vector3.Dot(u,u),ab=Vector3.Dot(u,v),bb=Vector3.Dot(v,v);
            float aw=Vector3.Dot(u,w),bw=Vector3.Dot(v,w),den=aa*bb-ab*ab;
            s=den>1e-11f?Mathf.Clamp01((ab*bw-bb*aw)/den):0;
            t=bb>1e-10f?Mathf.Clamp01((bw+ab*s)/bb):0;
            s=aa>1e-10f?Mathf.Clamp01((ab*t-aw)/aa):0;
        }
        // Projection onto a closed disc is convex. Bisect its derivative
        // along the blade to include oblique rim hits and parallel grazes.
        static float ToDisc(Bar line,Board board){
            var v=line.b-line.a;
            // An exact plane intersection avoids a nearly zero residual
            // picking an arbitrary face at the end of the bisection.
            if(Mathf.Abs(v.z)>1e-7f){
                float t=-line.a.z/v.z;
                if(t>=0 && t<=1 && line.At(t).sqrMagnitude<=board.radius*board.radius)return t;
            }
            if(Vector3.Dot(line.a-board.Disc(line.a),v)>=0)return 0;
            if(Vector3.Dot(line.b-board.Disc(line.b),v)<=0)return 1;
            float lo=0,hi=1;
            for(int k=0;k<12;k++){
                float t=(lo+hi)*.5f;
                var p=line.At(t);
                if(Vector3.Dot(p-board.Disc(p),v)>0)hi=t;else lo=t;
            }
            return (lo+hi)*.5f;
        }
        // Sweep the same two material points through the remainder of the
        // step after first contact. Cancelling relative inward velocity, not
        // absolute velocity, permits both actors to keep moving during a bind.
        // For a moving board both samples are in the board's own frame.
        void Trace(Bar a0,Bar a1,Bar b0,Bar b1,int i,int j,bool face,ref Constraint best){
            bool shield=i<0;
            float near=a1.r+b1.r;
            float travel=sweep?a0.Travel(a1)+b0.Travel(b1):0;
            var board=now.board;
            float distance=Gap(a1,b1,out float endS,out float endT,out Vector3 end);
            if(shield)ShieldGap=Mathf.Min(ShieldGap,distance);
            else SteelGap=Mathf.Min(SteelGap,distance);
            if(distance>travel+Margin)return;
            if(travel>.0001f){
                float t=0;
                // Conservative advancement by the free gap; in contact bound
                // the increment to a quarter of combined thickness. Stop at the
                // first closing side, never resolve out through the back face.
                for(int step=0;step<144&&t<1;step++){
                    Bar a=a0.Between(a1,t),b=b0.Between(b1,t);
                    float g=Gap(a,b,out float u,out float v,out Vector3 delta);
                    if(g<=Margin&&delta.sqrMagnitude>1e-10f){
                        Vector3 normal=delta.normalized;
                        Vector3 point=face?board.Disc(b.At(v)):a1.At(u);
                        float penetration=near+Margin-Vector3.Dot(point-b1.At(v),normal);
                        if(penetration>.0001f&&penetration>Margin-g+.00005f){
                            Offer(ref best,point,b1.At(v),normal,penetration,t,i,j);
                            return;
                        }
                    }
                    t+=Mathf.Max(g-Margin,near*.25f)/travel;
                }
            }
            if(distance>=Margin)return;
            var lp=face?board.Disc(b1.At(endT)):a1.At(endS);
            var rp=b1.At(endT);
            Vector3 direction=end.normalized;
            float depth=Margin-distance;
            if(direction.sqrMagnitude<.5f){
                if(face){
                    // Already spanning the plank on the very first sample.
                    // Withdraw towards the hand side, never through the board.
                    var hand=i==-3?now.left.grip:now.right.grip;
                    float side=Vector3.Dot(hand-board.center,board.rotation*Vector3.forward)>=0?1:-1;
                    direction=-side*Vector3.forward;
                    rp=side*b1.a.z<side*b1.b.z?b1.a:b1.b;
                    depth=near+Margin-side*rp.z;
                }else{
                    direction=Vector3.Cross(a1.b-a1.a,b1.b-b1.a).normalized;
                    if(direction.sqrMagnitude<.5f)direction=Vector3.left;
                    if(Vector3.Dot(direction,a0.At(endS)-b0.At(endT))<0)direction=-direction;
                }
            }
            Offer(ref best,lp,rp,direction,depth,1,i,j);

            float Gap(Bar a,Bar b,out float s,out float u,out Vector3 diff){
                if(face){
                    s=0;u=ToDisc(b,board);
                    Vector3 p=b.At(u);diff=board.Disc(p)-p;
                }else{
                    Pair(a,b,out s,out u);diff=a.At(s)-b.At(u);
                }
                return diff.magnitude-near;
            }
        }
        void Offer(ref Constraint best,Vector3 lp,Vector3 rp,Vector3 n,float depth,float time,int i,int j){
            if(i<0)ShieldResidual=Mathf.Max(ShieldResidual,depth-Margin);
            else SteelResidual=Mathf.Max(SteelResidual,depth-Margin);
            if(depth<=best.depth)return;
            if(i<0){
                lp=now.board.World(lp);rp=now.board.World(rp);
                n=now.board.rotation*n;
            }
            best=new Constraint{leftPoint=lp,rightPoint=rp,normal=n,depth=depth,time=time,shield=i<0,l=i,r=j};
        }

        // Against his own shield, only the axe arm yields. A player's own
        // rim must never be registered as an opponent's successful parry.
        void OwnShield(ref Constraint best){
            OwnGap=1;OwnResidual=0;
            var board=now.board;
            if(!board.valid)return;
            float shield=ShieldGap,residual=ShieldResidual;
            ShieldGap=1;ShieldResidual=0;
            var disc=new Bar(Vector3.zero,Vector3.zero,board.thickness);
            for(int i=0;i<now.left.count;i++){
                var line=board.Local(now.left.bars[i]);
                var start=sweep && old.board.valid && old.left.count==now.left.count?
                    old.board.Local(old.left.bars[i]):line;
                Trace(disc,disc,start,line,-3,i,true,ref best);
            }
            OwnGap=ShieldGap;OwnResidual=ShieldResidual;
            ShieldGap=shield;ShieldResidual=residual;
        }
        Constraint Probe(bool self=true){
            SteelGap=ShieldGap=1;SteelResidual=ShieldResidual=0;
            Constraint best=default;
            for(int j=0;j<now.right.count;j++){
                var b=now.right.bars[j];
                var prior=sweep&&old.right.count==now.right.count?old.right.bars[j]:b;
                for(int i=0;i<now.left.count;i++){
                    var a=now.left.bars[i];
                    var priorA=sweep&&old.left.count==now.left.count?old.left.bars[i]:a;
                    Trace(priorA,a,prior,b,i,j,false,ref best);
                }
                var board=now.board;
                if(!board.valid)continue;
                var end=board.Local(b);
                var begin=sweep&&old.board.valid?old.board.Local(prior):end;
                var disc=new Bar(Vector3.zero,Vector3.zero,board.thickness);
                Trace(disc,disc,begin,end,-1,j,true,ref best);
                // Raised steel boss. Keep the back of the plank flat.
                if(Mathf.Max(begin.a.z,begin.b.z,end.a.z,end.b.z)>0){
                    var boss=Vector3.forward*(.007f*board.scale);
                    var cap=new Bar(boss,boss,.087f*board.scale);
                    Trace(cap,cap,begin,end,-2,j,false,ref best);
                }
            }
            if(self)OwnShield(ref best);
            return best;
        }
        // In a jam the wrists can run out of travel. Test the remaining
        // motion by translating the right actor relative to the left. The
        // previous instant stays fixed, so this also tests the swept path.
        internal void Sync(FighterView l,FighterView r)=>now.Read(l,r);
        internal int Parts(bool viking)=>(viking?now.left:now.right).count;
        internal void Part(bool viking,int index,out Vector3 a,out Vector3 b,out float radius){
            var line=(viking?now.left:now.right).bars[index];
            a=line.a;b=line.b;radius=line.r;
        }
        internal float PairGap(Vector3 shift){
            for(int i=0;i<now.right.count;i++){
                var line=now.right.bars[i];
                now.right.bars[i]=new Bar(line.a-shift,line.b-shift,line.r);
            }
            var grip=now.right.grip;
            now.right.grip=grip-shift;
            Probe(false);
            now.right.grip=grip;
            for(int i=0;i<now.right.count;i++){
                var line=now.right.bars[i];
                now.right.bars[i]=new Bar(line.a+shift,line.b+shift,line.r);
            }
            return Mathf.Min(SteelGap,ShieldGap,.003f-Mathf.Max(SteelResidual,ShieldResidual));
        }
        internal bool InContact(Duel d,FighterView l,FighterView r){
            if(!Start(d,l,r))return false;
            Probe();
            return Mathf.Min(SteelGap,ShieldGap,OwnGap)<-.001f || Mathf.Max(SteelResidual,ShieldResidual)>.003f;
        }
        static void Bind(Constraint hit,Duel duel,FighterView left,FighterView right){
            var contact=new FilmSurface.Touch{
                part=hit.shield?20:21,kind=hit.shield?FilmSurface.Kind.Shield:FilmSurface.Kind.Steel,
                point=(hit.leftPoint+hit.rightPoint)*.5f,gap=0
            };
            // Only a delivery at the edge can be caught. A crossed pommel
            // or a shaft skimming a sleeve cannot award a guarded hit.
            if(!hit.shield&&hit.l>=1){
                contact.edge=hit.leftPoint;contact.normal=hit.normal;
                left.RememberBind(duel.left.attack,contact);
            }
            if(hit.r>=1){
                contact.edge=hit.rightPoint;contact.normal=-hit.normal;
                right.RememberBind(duel.right.attack,contact);
            }
        }
        bool Start(Duel d,FighterView l,FighterView r){
            if(d.left.fighter.id!=3||d.right.fighter.id!=1||!l.surface.valid||!r.surface.valid)return false;
            sweep=previous==d&&d.FilmFrame>=previousTick&&d.FilmFrame-previousTick<=6;
            now.Read(l,r);return true;
        }
        internal void Resolve(Duel duel,FighterView left,FighterView right,bool follow=true){
            Corrections=0;
            if(!Start(duel,left,right))return;
            if(sweep && follow){
                if(now.left.Follow(old.left))Corrections++;
                if(now.right.Follow(old.right))Corrections++;
            }
            for(int pass=0;pass<16;pass++){
                var hit=Probe();
                if(hit.depth<.00035f)break;
                if(hit.l==-3){
                    if(!now.left.Shift(hit.rightPoint,-hit.normal*hit.depth))break;
                    Corrections++;continue;
                }
                Bind(hit,duel,left,right);
                float share=hit.shield?0:duel.left.blocking?.22f:duel.right.blocking?.79f:.46f;
                var push=hit.normal*hit.depth;
                bool a=share>0&&now.left.Shift(hit.leftPoint,push*share);
                bool b=now.right.Shift(hit.rightPoint,-push*(a?1-share:1));
                if(!a&&!b)break;
                Corrections++;
            }
            if(Corrections>0){
                now.left.Apply(left);now.right.Apply(right);
                now.Read(left,right);Probe();
            }
        }
        internal void FreeBoard(Duel duel,FighterView left,FighterView right,bool wide=false){
            if(!Start(duel,left,right)||!now.board.valid)return;
            Probe();
            // A shorter wrist motion can still carry the axe through a
            // crossing sword. Reject that trial before changing the rig.
            float limit=Mathf.Max(.002f,SteelResidual,ShieldResidual);
            if(OwnGap<-.001f && now.left.FreeBoard(now.board,wide)){
                Probe(false);
                if(SteelResidual<=limit){now.left.Apply(left);Corrections++;}
                now.Read(left,right);
                Probe(false);
            }
            if(ShieldGap<-.001f && now.right.FreeBoard(now.board)){
                Probe(false);
                if(SteelResidual<=limit && ShieldResidual<=limit){now.right.Apply(right);Corrections++;}
            }
        }
        // The haft and its poll can straddle the plank while a blade blocks
        // the closest escape. Test small wrist pivots before clearing the
        // entire tool. A parry must still respect the preceding swept edge.
        internal void UnpinAxe(Duel duel,FighterView left,FighterView right){
            if(!Start(duel,left,right)||!now.board.valid||now.left.count==0)return;
            Probe();
            if(OwnGap>=-.001f)return;
            var board=now.board;
            float cost=float.PositiveInfinity;
            float limit=Mathf.Max(.002f,SteelResidual);
            Quaternion turn=Quaternion.identity;
            Vector3 move=Vector3.zero;
            for(int k=0;k<=36;k++){
                now.left.Read(left,true);
                var tool=now.left;
                if(k>0){
                    float phase=(k-1)*Mathf.PI/6;
                    var axis=board.rotation*new Vector3(Mathf.Cos(phase),Mathf.Sin(phase),0);
                    tool.turn=Quaternion.AngleAxis(9+((k-1)/12)*10,axis);
                    for(int j=0;j<tool.count;j++){
                        var bar=tool.bars[j];
                        tool.bars[j]=new Bar(tool.grip+tool.turn*(bar.a-tool.grip),tool.grip+tool.turn*(bar.b-tool.grip),bar.r);
                    }
                }
                tool.FreeBoard(board,true);
                var delta=tool.grip-tool.origin;
                float angle=Quaternion.Angle(Quaternion.identity,tool.turn);
                float score=delta.sqrMagnitude+angle*angle*4e-6f;
                if(score>=cost||angle>55)continue;
                Probe();
                if(OwnGap<-.0005f||SteelResidual>limit||SteelGap<-.001f)continue;
                cost=score;turn=tool.turn;move=delta;
            }
            if(float.IsFinite(cost)){
                left.FitSteel(turn,move);
                Corrections++;
            }
            now.Read(left,right);Probe();
        }
        // For a blocked swing the authored finish can be on the far side
        // of the guard even though both sampled endpoints are clear. Turn
        // the sword about its hilt toward the incoming side, then test the
        // whole swept blade. This avoids solving a parry by moving the feet.
        internal void HoldParry(Duel duel,FighterView left,FighterView right){
            if(!Start(duel,left,right)||!sweep||now.right.count<2)return;
            var contact=Probe(false);
            if(contact.depth<=.004f)return;
            var tool=now.right;
            var direction=(tool.bars[tool.count-1].b-tool.grip).normalized;
            var axis=Vector3.Cross(direction,-contact.normal);
            if(axis.sqrMagnitude<.00001f)axis=Vector3.Cross(direction,Vector3.up);
            axis.Normalize();
            float best=contact.depth;
            Quaternion fitted=Quaternion.identity;
            Vector3 delta=Vector3.zero;
            for(int i=0;i<8;i++){
                var pivot=Quaternion.AngleAxis(45*i,direction)*axis;
                for(int j=1;j<=8;j++){
                    tool.Read(right,false);
                    var q=Quaternion.AngleAxis(j*6,pivot);
                    var move=-contact.normal*Mathf.Min(.056f,j*.009f);
                    for(int k=0;k<tool.count;k++){
                        var bar=tool.bars[k];
                        tool.bars[k]=new Bar(tool.grip+move+q*(bar.a-tool.grip),
                            tool.grip+move+q*(bar.b-tool.grip),bar.r);
                    }
                    tool.grip+=move;
                    float score=Probe(false).depth+j*.00028f;
                    if(score>=best)continue;
                    best=score;fitted=q;delta=move;
                    if(best<=.0015f)break;
                }
                if(best<=.0015f)break;
            }
            if(delta.sqrMagnitude>0){
                right.FitSteel(fitted,delta);
                Corrections++;
            }
            now.Read(left,right);Probe();
        }
        internal void TrialPoints(bool viking,ref Vector3 hilt,ref Vector3 mid,ref Vector3 tip){
            var prop=viking?now.left:now.right;
            mid=prop.grip+prop.turn*(mid-prop.origin);
            tip=prop.grip+prop.turn*(tip-prop.origin);
            hilt=prop.grip;
        }
        // When both sampled poses are clear, the path can still cut through
        // the guard. Search back along the rigid arc rather than pushing the
        // wrist farther through the contact. A moving shield supplies its own
        // frame of reference. Keep the entire prop rigid about its socket.
        internal bool KeepSide(Duel duel,FighterView left,FighterView right,BattleArena arena){
            if(!Start(duel,left,right)||!sweep)return false;
            var hit=Probe();
            float initial=arena.TrialBodies(true);
            bool pinned=OwnGap<-.001f;
            // A tangent past the rounded rim can violate the first
            // separating plane even when the haft ends completely clear.
            // Do not pull it back through the rim on that signal alone.
            if(!pinned && Mathf.Max(SteelResidual,ShieldResidual)<.003f && initial>=-.003f)return false;
            bool own=hit.l==-3 && initial>=-.003f;
            float pairLimit=Mathf.Max(.002f,SteelResidual,ShieldResidual);
            float bodyLimit=Mathf.Min(-.001f,initial);
            float best=Mathf.Max(hit.depth,-initial);
            Quaternion fixL=Quaternion.identity,fixR=Quaternion.identity;
            Vector3 moveL=Vector3.zero,moveR=Vector3.zero;
            bool improved=false;
            // The wrist may follow the incoming line or remain on its
            // current mark while the edge rolls back. Reject poses that
            // would trade tunnelling for a new endpoint intersection.
            for(int mode=0;mode<4;mode++){
                bool boardSpace=mode%2==0 && old.board.valid && now.board.valid;
                var carry=boardSpace?now.board.rotation*Quaternion.Inverse(old.board.rotation):Quaternion.identity;
                for(int step=1;step<=10;step++){
                    float t=step*.1f;
                    now.Read(left,right);
                    if(own || (initial<-.003f || hit.l>=0) && mode!=3)Rewind(now.left,old.left,t,carry,boardSpace,own&&mode>=2);
                    if(!own && mode!=1)Rewind(now.right,old.right,t,carry,boardSpace,false);
                    var trial=Probe();
                    if(OwnGap<-.001f || SteelGap<-.001f || ShieldGap<-.001f)continue;
                    if(own&&Mathf.Max(SteelResidual,ShieldResidual)>pairLimit)continue;
                    var dl=now.left.grip-now.left.origin;
                    var dr=now.right.grip-now.right.origin;
                    float clearance=arena.TrialBodies();
                    if(clearance<bodyLimit)continue;
                    float cost=Mathf.Max(trial.depth,-clearance)+.001f*t+.008f*(dl.magnitude+dr.magnitude);
                    if(cost>=best)continue;
                    best=cost;improved=true;
                    fixL=now.left.turn;moveL=dl;
                    fixR=now.right.turn;moveR=dr;
                    if(trial.depth<.001f && clearance>=-.001f)break;
                }
            }
            // When the defending elbow has moved into the old blade path,
            // search short wrist rolls and draws about the current grip.
            // Both contact and the entire dressed edge must clear together.
            if(!own && best>.004f){
                for(int side=0;side<2;side++){
                    for(int ring=1;ring<=6;ring++){
                        for(int i=0;i<12;i++){
                            now.Read(left,right);
                            var tool=side==0?now.left:now.right;
                            if(tool.count<2)continue;
                            var dir=(tool.bars[tool.count-1].b-tool.grip).normalized;
                            var axis=Vector3.Cross(dir,Mathf.Abs(dir.y)>.9f?Vector3.right:Vector3.up).normalized;
                            axis=Quaternion.AngleAxis(30*i,dir)*axis;
                            var q=Quaternion.AngleAxis(ring*5,axis);
                            var away=(side==0?left.surface.origin-right.surface.origin:right.surface.origin-left.surface.origin).normalized;
                            var d=(away+Vector3.Cross(axis,dir)*.65f)*(.012f*ring);
                            for(int k=0;k<tool.count;k++){
                                var bar=tool.bars[k];
                                tool.bars[k]=new Bar(tool.grip+d+q*(bar.a-tool.grip),tool.grip+d+q*(bar.b-tool.grip),bar.r);
                            }
                            tool.turn=q;tool.grip+=d;
                            var clearance=arena.TrialBodies();
                            if(clearance<bodyLimit || -clearance>=best)continue;
                            var trial=Probe();
                            if(OwnGap<-.001f || SteelGap<-.001f || ShieldGap<-.001f)continue;
                            float cost=Mathf.Max(trial.depth,-clearance)+.00025f*ring;
                            if(cost>=best)continue;
                            best=cost;improved=true;
                            fixL=now.left.turn;moveL=now.left.grip-now.left.origin;
                            fixR=now.right.turn;moveR=now.right.grip-now.right.origin;
                        }
                        if(best<=.002f)break;
                    }
                }
            }
            if(improved){
                if(fixL!=Quaternion.identity||moveL.sqrMagnitude>1e-10f)left.FitSteel(fixL,moveL);
                if(fixR!=Quaternion.identity||moveR.sqrMagnitude>1e-10f)right.FitSteel(fixR,moveR);
                Corrections++;
            }
            now.Read(left,right);Probe();
            return improved;

            void Rewind(Tool tool,Tool prior,float t,Quaternion carry,bool riding,bool skirt){
                if(tool.count==0||tool.count!=prior.count)return;
                var target=riding?now.board.center+carry*(prior.grip-old.board.center):prior.grip;
                // Let a trapped haft slide along the face and out around
                // the nearest rim, rather than waiting for the board to move.
                if(skirt){
                    var n=now.board.rotation*Vector3.forward;
                    var radial=Vector3.ProjectOnPlane(target-now.board.center,n);
                    target+=.064f*radial.normalized;
                }
                float budget=Mathf.Clamp(Vector3.Distance(tool.grip,prior.grip)+.018f,.104f,.225f);
                var move=Vector3.ClampMagnitude((target-tool.grip)*t,budget);
                var aim=carry*prior.Frame*Quaternion.Inverse(tool.Frame);
                tool.turn=Quaternion.Slerp(Quaternion.identity,aim,t);
                for(int j=0;j<tool.count;j++){
                    var bar=tool.bars[j];
                    tool.bars[j]=new Bar(tool.grip+move+tool.turn*(bar.a-tool.grip),
                        tool.grip+move+tool.turn*(bar.b-tool.grip),bar.r);
                }
                tool.grip+=move;
            }
        }
        internal void Commit(Duel duel,FighterView left,FighterView right){
            if(!Start(duel,left,right)){previous=null;return;}
            var final=Probe();
#if UNITY_EDITOR
            if(final.depth>.012f){
                float axe=old.left.count>0&&now.left.count>0?old.left.bars[0].Travel(now.left.bars[0]):0;
                float blade=old.right.count>1&&now.right.count>1?old.right.bars[1].Travel(now.right.bars[1]):0;
                Debug.Log($"Jade sweep tick={duel.FilmFrame} after={duel.finished} d={1000*final.depth:F1}mm side={final.l}/{final.r} at={final.time:F3} axe={axe:F3} blade={blade:F3} axeGrip={Vector3.Distance(old.left.grip,now.left.grip):F3} swordGrip={Vector3.Distance(old.right.grip,now.right.grip):F3} steel={SteelGap:F3} face={ShieldGap:F3} old={previousTick}");
            }
#endif
            old.Read(left,right);previous=duel;previousTick=duel.FilmFrame;
        }
    }
}
#endif
