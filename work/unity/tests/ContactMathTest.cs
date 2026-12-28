using UnityEngine;
using System;
using System.Diagnostics;
namespace Gladiators {
    // Substitute only the finished pose. Every actual query runs in both
    // production solvers using the Vector3 methods supplied with the Editor.
    sealed class FighterView {
        internal readonly FilmSurface surface=new FilmSurface();
        internal readonly ReferenceSurface baseline=new ReferenceSurface();
        internal readonly Vector3[] joints=new Vector3[18];
        internal FighterView root=>this;
        internal FighterView fighter=>this;
        internal FighterView Gear=>this;
        internal float stature=1,build=1;
        internal int number;
        internal bool unarmed,InHand=true,SecondaryActive,dropped,LiveShield,IsHammer,DoubleGrip;
        internal Vector3 FilmGrip,mid,Tip,ShieldCenter,h,v,position;
        internal Vector3 FilmPoint(float fraction)=>mid;
        internal Vector3 ControlPalm(int side)=>joints[8+6*side];
        internal Vector3 StrikeToe(int side)=>joints[11+6*side];
        internal void ShieldAxes(out Vector3 across,out Vector3 vertical){across=h;vertical=v;}
        internal void FilmJoints(Vector3[] dst,bool pre){joints.CopyTo(dst,0);}
        internal void Read(){baseline.Read(this);surface.Read(this);}
    }
    // The standalone Mono runner lacks Unity's native AngleAxis call.
    // Supply only the unit Y rotation used by the final escape fan.
    // Keep the quaternion/vector multiplication in Unity's managed code.
    static class Quaternion {
        internal static UnityEngine.Quaternion AngleAxis(float degrees,Vector3 axis){
            if(!axis.Equals(Vector3.up))throw new ArgumentException("Expected floor rotation");
            double half=degrees*Math.PI/360;
            return new UnityEngine.Quaternion(0,(float)Math.Sin(half),0,(float)Math.Cos(half));
        }
    }
    static class Queries {
        static System.Random rng=new System.Random(87688);
        static float R(float n)=>(float)(2*rng.NextDouble()-1)*n;
        static Vector3 Point(float n)=>new Vector3(R(n),R(n),R(n));
        static void Require(bool ok,string name){if(!ok)throw new Exception(name);}
        static void Pose(FighterView view,Vector3 at,int i){
            view.position=at;
            view.LiveShield=i%3!=0;view.IsHammer=i%4==0;view.unarmed=i%7==0;
            view.stature=1+R(.14f);
            view.h=Point(1).normalized*(.3f+R(.17f));
            view.v=Vector3.Cross(view.h,Point(1)).normalized*(.38f+R(.19f));
            view.ShieldCenter=at+Point(.37f);
            view.FilmGrip=at+Point(.39f);
            view.Tip=view.FilmGrip+Point(1).normalized*(.92f+R(.69f));
            view.mid=Vector3.Lerp(view.FilmGrip,view.Tip,.77f)+Point(.06f);
            for(int k=0;k<18;k++)view.joints[k]=at+Point(.37f);
            if(i%6==0)view.joints[5]=view.joints[4];
            view.Read();
        }
        static void Verify(ReferenceSurface.Touch a,FilmSurface.Touch b){
            if(!(a.gap.Equals(b.gap)&&a.part==b.part&&(int)a.kind==(int)b.kind&&
                a.normal.Equals(b.normal)&&a.edge.Equals(b.edge)&&a.point.Equals(b.point)))
                throw new Exception($"Contact mismatch gap {a.gap:R} vs {b.gap:R}, part {a.part} vs {b.part}, edge {(a.edge-b.edge).magnitude:R} normal {(a.normal-b.normal).magnitude:R} point {(a.point-b.point).magnitude:R}");
        }
        static void GripCases(){
            var src=new FighterView{unarmed=true};
            var dst=new FighterView{FilmGrip=Vector3.zero,mid=Vector3.right,Tip=Vector3.right*1.3f};
            for(int k=0;k<18;k++)src.joints[k]=Vector3.right*.87f;
            src.Read();dst.Read();
            Require(dst.surface.GripContact(src,false).gap>.025f,"Distal blade counted as grip");
            src.joints[8]=Vector3.right*.103f;src.Read();
            Require(dst.surface.GripContact(src,false).gap<.025f,"Missed hand");
            dst.LiveShield=true;dst.ShieldCenter=Vector3.right*.051f;dst.h=Vector3.forward*.3f;dst.v=Vector3.up*.4f;dst.Read();
            Require(dst.surface.GripContact(src,false).gap>.025f,"Grip through shield");
            dst.LiveShield=false;dst.dropped=true;dst.Read();
            Require(dst.surface.GripContact(src,false).gap>.025f,"Ghost disarm");
            dst.dropped=false;dst.Read();src.unarmed=false;
            src.FilmGrip=Vector3.left*.7f;src.mid=Vector3.left*.32f;src.Tip=Vector3.right*.018f;src.Read();
            Require(dst.surface.GripContact(src,true).gap<.025f,"Missed lever");
        }
        static void SweepCases(){
            var defender=new FighterView{unarmed=true};
            var s=defender.surface;
            var a=Vector3.left;var b=Vector3.right;
            FilmSurface.Touch Path(Vector3 from,Vector3 to,float width=.007f,bool steel=false){
                var hit=FilmSurface.Miss;
                s.Sweep(ref hit,from,from,to,to,width,steel);
                return hit;
            }
            defender.Read();
            var hit=Path(a,b);
            Require(hit.kind==FilmSurface.Kind.Body&&hit.gap<=0,"Fast shot passed through body");
            Require(Math.Abs(hit.time-.4115f)<.0005f,"First contact time");
            Require((hit.point-Vector3.left*.17f).magnitude<.0001f,"First point drifted into torso");
            Require(Path(a+Vector3.up*.18f,b+Vector3.up*.18f).gap>0,"Near miss was scored");
            Require(Path(a,a).gap>.8f,"Stationary miss");
            defender.LiveShield=true;
            defender.ShieldCenter=a*.41f;defender.h=Vector3.forward*.32f;defender.v=Vector3.up*.43f;
            defender.Read();
            hit=Path(a,b);
            Require(hit.kind==FilmSurface.Kind.Shield&&Math.Abs(hit.time-.2685f)<.0005f,"Shield skipped before torso");
            Require(Path(b,a).kind==FilmSurface.Kind.Body,"Shield behind victim stole first touch");
            var blade=new FighterView{FilmGrip=a,mid=a*.86f,Tip=a*.72f};
            blade.Read();blade.surface.BeginSweep();
            blade.FilmGrip=b;blade.mid=b*1.14f;blade.Tip=b*1.28f;blade.Read();
            hit=s.BladeContact(blade.surface,true);
            Require(hit.kind==FilmSurface.Kind.Shield&&hit.time<.17f,"Weapon tunneled through board");
            blade.dropped=true;blade.Read();
            Require(s.BladeContact(blade.surface,true).gap>1,"Dropped blade still inflicted damage");
            s.BeginSweep();
            defender.ShieldCenter=a*.85f;defender.Read();
            hit=Path(a*.62f,a*.62f);
            Require(hit.kind==FilmSurface.Kind.Shield&&hit.time>0&&hit.time<1,"Moving shield ignored");
            s.valid=false;s.BeginSweep();defender.Read();
            Require(Path(a*.62f,a*.62f).gap>0,"Last fight's shield was still active");
            defender.LiveShield=false;defender.unarmed=false;
            defender.FilmGrip=a*.61f;defender.mid=a*.51f;defender.Tip=a*.36f;defender.Read();
            Require(Path(a,b,.02f,true).kind==FilmSurface.Kind.Steel,"Held parry passed through steel");
            Require(Path(a,b,.02f,false).kind==FilmSurface.Kind.Body,"Idle blade auto-parried");
            defender.unarmed=true;
            for(int i=0;i<18;i++)defender.joints[i]=a*.45f;
            defender.Read();s.BeginSweep();
            for(int i=0;i<18;i++)defender.joints[i]=b*.45f;
            defender.Read();
            hit=Path(Vector3.zero,Vector3.zero,.05f);
            Require(hit.gap<=0&&Math.Abs(hit.time-.25556f)<.001f,"Moving body missed a stationary fist");
            s.ResetSweep();
            Require(Path(Vector3.zero,Vector3.zero,.05f).gap>0,"Arcade retained a film history");
            var board=new FighterView{LiveShield=true,h=Vector3.forward*.31f,v=Vector3.up*.47f};
            board.ShieldCenter=a;board.Read();board.surface.BeginSweep();
            board.ShieldCenter=b;board.Read();
            Require(s.BoardContact(board.surface,false,false).gap<=0,"Passing board did not strike");
            Require(s.BoardContact(board.surface,true,false).gap>0,"Empty shield centre counted on a rim strike");
            board.LiveShield=false;board.Read();
            Require(s.BoardContact(board.surface,false,false).gap>1,"Stowed shield still struck");
            Console.WriteLine("17 directed sweep tests passed.");
        }
        static void BladeExitCases(){
            int checkedCases=0;
            var blade=new FighterView();
            var defender=new FighterView{unarmed=true};
            foreach(float depth in new[]{.007743f,.012206f,.021f,.041f}){
                for(int i=0;i<24;i++){
                    Vector3 axis=Quaternion.AngleAxis(15*i,Vector3.up)*Vector3.right;
                    blade.position=-axis*.8f;defender.position=Vector3.zero;
                    for(int k=0;k<18;k++){blade.joints[k]=blade.position;defender.joints[k]=defender.position;}
                    defender.Read();
                    blade.FilmGrip=blade.position;
                    blade.Tip=-axis*.25f;
                    blade.mid=Vector3.Lerp(blade.FilmGrip,blade.Tip,.77f);blade.Read();
                    var l=blade.surface;var r=defender.surface;
                    var start=l.FittedTouch(r);
                    Require(start.kind==FilmSurface.Kind.Body&&start.gap>0,"Body fixture");
                    Require(!l.TryBladeExit(r,out _),"Moved clear weapon");
                    blade.Tip+=axis*(start.gap+depth);
                    blade.mid=Vector3.Lerp(blade.FilmGrip,blade.Tip,.77f);blade.Read();
                    Require(Math.Abs(l.FittedTouch(r).gap+depth)<.000002f,"Depth mismatch");
                    bool success=l.TryBladeExit(r,out var step);
                    Require(success==(depth<.036f),"Exit reach");
                    if(success){
                        Require(step.y==0&&step.magnitude<=.01801f,"Foot moved outside cap");
                        Require(l.FittedGap(r,step*2,0)>=0,"Blade remained inside");
                        Require(r.TryBladeExit(l,out var other)&&r.FittedGap(l,other*2,0)>=0,"Reverse exit failed");
                    }
                    checkedCases++;
                }
            }
            Console.WriteLine($"{checkedCases} final blade constraints including 7.743 and 12.206 mm passed.");
        }
        static void FineGuardCases(){
            var blade=new FighterView();
            var board=new FighterView{LiveShield=true,unarmed=true};
            int count=0;
            foreach(float depth in new[]{.00001f,.00019f,.000245f,.00049f,.00095f}){
                foreach(float tilt in new[]{0f,.4f,-.4f,1.25f}){
                    for(int i=0;i<24;i++){
                        float x=Mathf.Cos(i*Mathf.PI/12),z=Mathf.Sin(i*Mathf.PI/12);
                        var dir=new Vector3(x,tilt,z).normalized;
                        board.h=new Vector3(z,0,-x)*.32f;
                        board.v=Vector3.Cross(dir,board.h).normalized*.38f;
                        blade.position=-dir*.74f;board.position=dir*.74f;
                        for(int k=0;k<18;k++){blade.joints[k]=blade.position;board.joints[k]=board.position;}
                        blade.FilmGrip=blade.position;
                        // The edge and shield have 26 and 46 mm thickness.
                        // 0.245 mm is the measured Q9c sample at tick 1988.
                        blade.Tip=-dir*(.072f-depth);
                        blade.mid=Vector3.Lerp(blade.FilmGrip,blade.Tip,.77f);
                        board.Read();blade.Read();
                        var l=blade.surface;var r=board.surface;
                        var a=l.FittedTouch(r);var b=r.FittedTouch(l);
                        Require(a.kind==FilmSurface.Kind.Shield&&Math.Abs(a.gap+depth)<.000001f,"Guard fixture");
                        Require(l.TryFineStep(r,a,b,out var step),"Missed shallow overlap");
                        Require(step.y==0&&step.magnitude<=.002f,"Foot displacement");
                        Require(r.TryFineStep(l,b,a,out var mirror)&&step.Equals(-mirror),"Orientation bias");
                        var delta=step*2;
                        float gap=l.FittedGap(r,delta,float.NegativeInfinity);
                        Require(gap>=0&&gap<.0003f,"Guard floated or overlapped after correction");
                        blade.FilmGrip+=delta;blade.mid+=delta;blade.Tip+=delta;
                        blade.Read();
                        Require(!l.TryFineStep(r,l.FittedTouch(r),b,out _),"Repeated clear correction");
                        count++;
                    }
                }
            }
            // Avoid a spurious foot slide on a blocked or steep correction.
            blade.position=Vector3.left*.65f;board.position=Vector3.right*.65f;
            board.h=Vector3.forward*.32f;board.v=Vector3.up*.38f;
            blade.FilmGrip=blade.position;blade.mid=Vector3.left*.21f;
            blade.Tip=Vector3.left*.071755f;
            for(int k=0;k<18;k++){blade.joints[k]=Vector3.up*.6f+Vector3.left*.08f;board.joints[k]=Vector3.up*.6f+Vector3.right*.08f;}
            board.Read();blade.Read();
            var p=blade.surface;var q=board.surface;
            var catchPoint=p.FittedTouch(q);
            Require(catchPoint.kind==FilmSurface.Kind.Shield&&Math.Abs(catchPoint.gap+.000245f)<.000001f,"Conflicting torso fixture");
            Require(!p.TryFineStep(q,catchPoint,q.FittedTouch(p),out _),"Missed opposing body");
            var upright=new FilmSurface.Touch{gap=-.000245f,normal=Vector3.up};
            Require(!p.TryFineStep(q,upright,FilmSurface.Miss,out _),"Vertical normal moved feet");
            var deep=new FilmSurface.Touch{gap=-.025f,normal=Vector3.right};
            Require(!p.TryFineStep(q,deep,FilmSurface.Miss,out _),"Deep penetration bypassed full solver");
            Console.WriteLine($"{count} shallow guard cases in both orientations, including 0.245 mm, and 3 fallback cases passed.");
        }
        public static void Main(){
            var rikishi=new FighterView{number=51,build=1.21f};
            rikishi.surface.Read(rikishi);
            Require(Math.Abs(rikishi.surface.BodyRadius(2)-.17f*1.34f)<.00001f,"Rikishi waist");
            Require(rikishi.surface.BodyRadius(0)==.135f,"Face unaffected by body width");
            rikishi.surface.BeginSweep();
            Require(rikishi.surface.Previous.BodyRadius(2)==rikishi.surface.BodyRadius(2),"Swept waist");
            GripCases();SweepCases();FineGuardCases();BladeExitCases();
            var l=new FighterView();var r=new FighterView();
            int tests=0;
            for(int i=0;i<160;i++){
                Pose(l,Vector3.left*.46f,i);Pose(r,Vector3.right*.46f,i+1);
                for(int j=0;j<240;j++){
                    var q=Point(.38f);
                    Vector3 a=l.FilmGrip+q,b=l.mid+q,c=l.Tip+q;
                    if(j%3==0){a=Point(.7f);b=Point(.75f);c=Point(.93f);}
                    if(j%7==0)c=b;
                    if(j%11==0)b=a;
                    bool steel=j%2==0,body=j%5==0;
                    var old=r.baseline.Trace(a,b,c,l.IsHammer,steel,body);
                    Verify(old,r.surface.Trace(a,b,c,l.IsHammer,steel,body));
                    Verify(r.baseline.Nearest(a,c,.023f,steel,body),r.surface.Nearest(a,c,.023f,steel,body));
                    float gap=R(.18f),stop=R(.015f);
                    float min=Mathf.Min(gap,r.baseline.Trace(a,b,c,l.IsHammer,true).gap);
                    float now=r.surface.WeaponGap(a,b,c,l.IsHammer,gap,float.NegativeInfinity);
                    Require(min.Equals(now),"Weapon clearance");
                    float before=l.baseline.CoreGap(r.baseline,q,gap);
                    Require(before.Equals(l.surface.CoreGap(r.surface,q,gap)),"Core clearance");
                    Require((before<stop)==(l.surface.CoreGap(r.surface,q,gap,stop)<stop),"Core cutoff");
                    Require((min<stop)==(r.surface.WeaponGap(a,b,c,l.IsHammer,gap,stop)<stop),"Weapon cutoff");
                    float fitted=1;
                    if(l.surface.weapon)fitted=r.baseline.Trace(l.FilmGrip+q,l.mid+q,l.Tip+q,l.IsHammer,true).gap;
                    if(r.surface.weapon)fitted=Mathf.Min(fitted,l.baseline.Trace(r.FilmGrip-q,r.mid-q,r.Tip-q,r.IsHammer,true).gap);
                    fitted=l.baseline.CoreGap(r.baseline,q,fitted);
                    fitted=r.baseline.CoreGap(l.baseline,-q,fitted);
                    Require(fitted.Equals(l.surface.FittedGap(r.surface,q,float.NegativeInfinity)),"Paired clearance");
                    Require((fitted<stop)==(l.surface.FittedGap(r.surface,q,stop)<stop),"Paired cutoff");
                    tests++;
                }
            }
            Console.WriteLine($"{tests} full cases, 8 comparisons per case, 5 grip cases. All equivalent.");
            float sum=0;
            double Measure(bool optimized){
                rng=new System.Random(984);
                var timer=Stopwatch.StartNew();
                for(int i=0;i<48;i++){
                    Pose(l,Vector3.left*.48f,i);Pose(r,Vector3.right*.48f,i+1);
                    for(int j=0;j<1400;j++){
                        var q=new Vector3((j%30-15)*.01f,0,(j/30-22)*.007f);
                        var a=l.FilmGrip+q;var b=l.mid+q;var c=l.Tip+q;
                        if(optimized){
                            var gap=r.surface.WeaponGap(a,b,c,l.IsHammer,100,float.NegativeInfinity);
                            sum+=l.surface.CoreGap(r.surface,q,gap);
                        }else{
                            var gap=r.baseline.Trace(a,b,c,l.IsHammer,true).gap;
                            sum+=l.baseline.CoreGap(r.baseline,q,gap);
                        }
                    }
                }
                return timer.Elapsed.TotalMilliseconds;
            }
            sum=0;double original=Measure(false);float saved=sum;
            sum=0;double result=Measure(true);
            Require(saved.Equals(sum),"Benchmark clearance mismatch");
            Console.WriteLine($"Mono 67200 weapon and core queries: {original:F2} ms reference, {result:F2} ms current. Sums {saved:F2} {sum:F2}");
        }
    }
}
