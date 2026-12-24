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
        internal float stature=1;
        internal bool unarmed,InHand=true,SecondaryActive,dropped,LiveShield,IsHammer,DoubleGrip;
        internal Vector3 FilmGrip,mid,Tip,ShieldCenter,h,v,position;
        internal Vector3 FilmPoint(float fraction)=>mid;
        internal Vector3 ControlPalm(int side)=>joints[8+6*side];
        internal void ShieldAxes(out Vector3 across,out Vector3 vertical){across=h;vertical=v;}
        internal void FilmJoints(Vector3[] dst,bool pre){joints.CopyTo(dst,0);}
        internal void Read(){baseline.Read(this);surface.Read(this);}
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
        public static void Main(){
            GripCases();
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
                    tests++;
                }
            }
            Console.WriteLine($"{tests} full cases, 6 comparisons per case, 5 grip cases. All equivalent.");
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
