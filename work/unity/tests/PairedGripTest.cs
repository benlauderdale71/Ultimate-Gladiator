using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using UnityEngine;

namespace Gladiators {
    internal sealed partial class FighterView {
        // Compare the old first-order blend and live mass transfer on identical
        // transitions through the three capture families for every fighter.
        internal static void CheckResponseCoverage(){
            var seen=new int[16];
            int contacts=0;
            var view=(FighterView)RuntimeHelpers.GetUninitializedObject(typeof(FighterView));
            var key=typeof(FighterView).GetField("fighter");
            for(int n=1;n<=114;n++){
                var a=new Combatant(new Fighter{number=n},1){x=-.48f,hp=100};
                var b=new Combatant(new Fighter{number=n%114+1},-1){x=.48f,hp=100};
                for(int j=0;j<56;j++){
                    var move=CombatBook.Get(n,j);
                    for(int mode=0;mode<5;mode++){
                        var h=new Duel.ContactReport{source=a,target=b,technique=move,ranged=move.ranged,
                            damage=mode==0?9:0,blocked=mode==1,armored=mode==2,parried=mode==3,
                            disarmed=mode==4,zone=move.line==3?"LEGS":"TORSO"};
                        int window=ReactionWindow(h,false);
                        if(ReactionWindow(h,true)!=ResistanceTake(h))throw new Exception("Changed armed cinematic response");
                        if(window<0)continue;
                        if(move.ranged||window%4!=ResistanceTake(h))throw new Exception("Wrong response family");
                        seen[window]++;contacts++;
                        foreach(bool receiver in new[]{false,true}){
                            var actor=receiver?b:a;
                            key.SetValue(view,actor.fighter);
                            view.BeginResistance(h,receiver,1);
                            if(view.resistanceTake!=window)throw new Exception("Different contact clocks");
                            float travel=0;
                            for(int i=0;i<45;i++){
                                Motion reply=default;
                                view.PlayResistance(actor,1f/60,ref reply);
                                travel+=Math.Abs(reply.x)+Math.Abs(reply.y)+Math.Abs(reply.z);
                            }
                            if(!(travel>0&&travel<400)||view.resistanceGain!=0)throw new Exception("Bad reaction or release");
                        }
                    }
                }
            }
            Console.WriteLine("Contact variants "+contacts+" across 114 actors, responses "+string.Join(",",seen));
            if(Array.Exists(seen,count=>count==0))throw new Exception("Unreachable reaction window");
        }
        internal static void CheckCounterEntries(){
            foreach(bool entering in new[]{false,true}){
                float separation=0;
                for(int i=0;i<=120;i++){
                    float u=i/120f;
                    BodyTake narrow=default,wide=default;
                    CounterEntry(ref narrow,77,u,1,1,entering);
                    CounterEntry(ref wide,97,u,1,1,entering);
                    foreach(var pose in new[]{narrow,wide}){
                        if(pose.weapon!=Vector3.zero||pose.front!=Vector3.zero||pose.rear!=Vector3.zero)
                            throw new Exception("Counter changed weapon timing or foot plants");
                        if((i==0||i==120)&&(pose.elbow!=Vector3.zero||pose.shoulder!=0||pose.guard!=Vector3.zero))
                            throw new Exception("Counter changed contact endpoints");
                    }
                    separation=Mathf.Max(separation,(wide.elbow-narrow.elbow).magnitude);
                }
                if(separation<.025f)throw new Exception("Counter guards converge");
                Console.WriteLine($"SAS / SOG {(entering?"entry":"exit")} elbow guide peak separation {1000*separation:F2} mm.");
            }
        }
        internal static void CheckMassTransfer(){
            var data=File.ReadAllBytes("Unity/Assets/Resources/Desktop/CinemaTakes.bytes");
            var samples=new short[data.Length/2];
            Buffer.BlockCopy(data,0,samples,0,data.Length);
            if(samples.Length!=114*4*33*BodyChannels)throw new Exception("Wrong sample count");
            var view=(FighterView)RuntimeHelpers.GetUninitializedObject(typeof(FighterView));
            var f=new Fighter{stats=new Stats{agility=61}};
            typeof(FighterView).GetField("fighter").SetValue(view,f);
            foreach(int fps in new[]{24,30,60,120}){
                double prior=0,current=0,err=0,refErr=0;
                float dt=1f/fps;
                var strike=new Attack{hit=12,total=30};
                for(int id=0;id<114;id++)for(int slot=0;slot<3;slot++){
                    var start=ReadTake(id*4+3,.75f,1,samples);
                    view.take=start;view.carryRate=default;
                    BodyTake old=start;
                    Vector3 delta=default,rate=default,prev=default,velocity=default;
                    double oldPeak=0,peak=0;
                    for(int i=0;i<fps;i++){
                        float time=i*dt;
                        bool active=time<.7f;
                        float age=(time<.35f?time:time-.35f)*60;
                        int track=id*4+(active?(time<.35f?slot:(slot+1)%3):3);
                        var target=ReadTake(track,active?age/12:time,1,samples);
                        var oldPoint=old.chest;
                        var point=view.take.chest;
                        old.Blend(target,1-Mathf.Exp(-dt*(active?30:37)));
                        view.TransferMass(target,active?strike:null,age,dt);
                        var a=old.chest-oldPoint;
                        var b=view.take.chest-point;
                        oldPeak=Math.Max(oldPeak,(a-delta-prev).magnitude);
                        peak=Math.Max(peak,(b-rate-velocity).magnitude);
                        prev=a-delta;velocity=b-rate;delta=a;rate=b;
                        if(Mathf.Abs(age-12)<dt*30&&active){
                            refErr+=(target.chest-old.chest).magnitude;
                            err+=(target.chest-view.take.chest).magnitude;
                        }
                        if((view.take.weapon-old.weapon).magnitude>.00001f)throw new Exception("Weapon clock changed");
                    }
                    prior+=oldPeak;current+=peak;
                }
                Console.WriteLine($"{fps}Hz, 342 interrupted clips, mean peak chest third difference {1000*prior/342:F3} -> {1000*current/342:F3} mm/sample^3. Contact tracking error ratio {err/refErr:F3}.");
                if(!double.IsFinite(current)||current>=prior||err>refErr*1.25)throw new Exception("Mass transfer regression");
            }
        }
    }
    static class PairedGripTest {
        static void Main(string[] args){
            AssemblyLoadContext.Default.Resolving+=(context,name)=>
                name.Name.StartsWith("UnityEngine.")?context.LoadFromAssemblyPath(Path.Combine(args[0],name.Name+".dll")):null;
            Run();
        }
        static void Check(bool valid,string note){
            if(!valid)throw new Exception(note);
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        static void Run(){
            FighterView.CheckMassTransfer();
            FighterView.CheckCounterEntries();
            FighterView.CheckResponseCoverage();
            bool argsDetail=Environment.GetEnvironmentVariable("GRIP_DETAIL")=="1";
            // Both performers must move, ease to rest, and retain distinct motion.
            for(int take=0;take<16;take++){
                float delta=0;
                foreach(bool receiver in new[]{false,true}){
                    float travel=0;
                    Vector3 prev=default;
                    for(int i=0;i<=128;i++){
                        float u=i/128f;
                        var shift=FighterView.ResponseSample(take,receiver,u,out var turn,out float elbow);
                        var peer=FighterView.ResponseSample(take,!receiver,u,out _,out _);
                        Check(shift.magnitude<=6.7f&&turn.magnitude<=13.6f&&Math.Abs(elbow)<=6.01f,"Capture bounds");
                        Check((shift-prev).magnitude<1.1f,"Discontinuous response");
                        if(i==0||i==128)Check(shift.magnitude+turn.magnitude+Math.Abs(elbow)<.0001f,"Response seam");
                        delta+=(shift-peer).magnitude;
                        travel+=(shift-prev).magnitude;
                        prev=shift;
                    }
                    Check(travel>.2f,"Stationary response");
                }
                Check(delta>2,"Duplicated roles");
            }
            var report=new Duel.ContactReport{source=new Combatant(new Fighter(),1){x=-.42f},target=new Combatant(new Fighter(),-1){x=.42f},damage=5};
            Check(FighterView.ResistanceTake(report)==0,"Missing recovery");
            report.blocked=true;
            Check(FighterView.ResistanceTake(report)==1,"Missing brace");
            report.parried=true;
            Check(FighterView.ResistanceTake(report)==3,"Missing parry release");
            report.ranged=true;
            Check(FighterView.ResistanceTake(report)==-1,"Transferred distant impulse");
            Console.WriteLine("Sixteen synchronized contact windows and both roles passed.");
            // Enter through the live pair clock as well as direct playback.
            int selected=0;
            foreach(int number in new[]{49,50,51,52})
            foreach(string entryStroke in new[]{"drag","grip"})
            foreach(var kind in new[]{ImpactKind.Throw,ImpactKind.Lock,ImpactKind.Sweep}){
                var source=new Combatant(new Fighter{number=number},1){x=-.35f,hp=100};
                var target=new Combatant(new Fighter{number=52},-1){x=.35f,hp=100};
                var move=new CombatMove(4,"grapple",kind,GuardKind.Clinch,0,0,12,116,12,20,0,22,
                    7,-9,0,0,0,0,0,false,false,false,stroke:entryStroke);
                var entry=source.attack=new Attack{technique=move,hit=12,total=32};
                Check(PairWork.At(source,target,12).load==0,"Transferred weight on miss");
                entry.connected=true;
                float lastPhase=0;
                for(int i=0;i<=80;i++){
                    var work=PairWork.At(source,target,12+i*.25f);
                    Check(work.pullTime>=lastPhase&&work.pullTime<=1,"Contact clock reversed");
                    selected|=1<<work.pullTake;
                    lastPhase=work.pullTime;
                }
                Check(PairWork.At(source,target,16).load>.7f&&!PairWork.At(source,target,31).Active,"Invalid release");
                source.stun=1;
                Check(!PairWork.At(source,target,16).Active,"Grip after interruption");
            }
            Check(selected==4095,"Unreachable paired source");
            var a=(FighterView)RuntimeHelpers.GetUninitializedObject(typeof(FighterView));
            var b=(FighterView)RuntimeHelpers.GetUninitializedObject(typeof(FighterView));
            var actor=typeof(FighterView).GetField(nameof(FighterView.fighter));
            actor.SetValue(a,new Fighter{stature=1.69f,stats=new Stats{strength=62}});
            actor.SetValue(b,new Fighter{stature=1.92f,stats=new Stats{strength=89}});
            string[] families={"drag","turn","drop","pin","bind","neck","hold","grip","trip"};
            int profiles=0;
            foreach(bool controls in new[]{true,false})
            for(int take=0;take<12;take++){
                var signatures=new System.Collections.Generic.HashSet<(Vector3,Vector3,float)>();
                foreach(string stroke in families){
                    Vector3 prior=default;
                    for(int k=0;k<=64;k++){
                        var work=new PairWork{stroke=stroke,pullTake=take,pullTime=k/64f,load=1,
                            trip=stroke=="trip",hold=stroke=="hold"||stroke=="bind"||stroke=="neck"||stroke=="grip"};
                        a.Pair(b,work,controls);var hip=a.pairHip;var spine=a.pairSpine;float height=a.pairElbow;
                        if(k>0)Check((hip-prior).magnitude<.010f,"Entry mass discontinuity");
                        Check(Math.Abs(height)<.055f,"Paired elbow lift");
                        if(k==32)signatures.Add((hip,spine,height));
                        work.pullReverse=true;a.Pair(b,work,controls);
                        Check(hip.x==a.pairHip.x&&hip.y==a.pairHip.y&&hip.z==-a.pairHip.z&&height==a.pairElbow,"Mirrored role mismatch");
                        prior=hip;
                    }
                    profiles++;
                }
                Check(signatures.Count==families.Length,"Duplicate paired family response");
            }
            Console.WriteLine($"Nine authored families, both roles across twelve takes, {profiles} mirrored motion passes.");
            for(int take=0;take<12;take++){
                double priorVelocityJump=0,newVelocityJump=0;
                for(int ch=0;ch<14;ch++)for(int key=0;key<16;key++){
                    int row=17*take+key;
                    float Sample(float u)=>FighterView.PullChannel(row,key,ch,u);
                    var from=Sample(0);var to=Sample(1);
                    for(int k=1;k<16;k++){
                        float point=Sample(k/16f);
                        Check(point>=Math.Min(from,to)-.001f&&point<=Math.Max(from,to)+.001f,"Paired motion overshoot");
                    }
                    if(key==0)continue;
                    float Previous(float u)=>FighterView.PullChannel(row-1,key-1,ch,u);
                    Check(Math.Abs(Previous(1)-from)<.001f,"Discontinuous pull key");
                    priorVelocityJump+=Math.Abs((to-from)-(from-Previous(0)));
                    newVelocityJump+=Math.Abs((Sample(.01f)-from)-(from-Previous(.99f)))*100;
                }
                Console.WriteLine($"Take {take} key slope change sum {priorVelocityJump:F2} to {newVelocityJump:F2}");
                Check(newVelocityJump<=.2*priorVelocityJump,"Paired key velocity regression");
                Vector3 lastA=Vector3.zero,lastB=Vector3.zero;
                float distanceA=0,distanceB=0;
                for(int i=0;i<=64;i++){
                    var work=new PairWork{pullTake=take,pullTime=i/64f,load=1,turn=1};
                    a.Pair(b,work,true);b.Pair(a,work,false);
                    Check(Math.Abs(a.pairElbow)<.055f&&Math.Abs(b.pairElbow)<.055f,"Elbow offset exceeded 55 mm");
                    float liftA=a.pairElbow,liftB=b.pairElbow;
                    float moveA=(a.pairHip-lastA).magnitude,moveB=(b.pairHip-lastB).magnitude;
                    Check(moveA<.01f&&moveB<.01f,"Pelvis discontinuity");
                    distanceA+=moveA;distanceB+=moveB;
                    lastA=a.pairHip;lastB=b.pairHip;
                    work.pullReverse=true;
                    a.Pair(b,work,true);b.Pair(a,work,false);
                    Check(a.pairElbow==liftA&&b.pairElbow==liftB,"Mirroring changed elbow height");
                    Check(a.pairHip.x==lastA.x&&a.pairHip.z==-lastA.z&&b.pairHip.x==lastB.x&&b.pairHip.z==-lastB.z,"Reversed throw");
                }
                Check(distanceA>.005f&&distanceB>.005f,"Missing paired motion");
                b.Pair(a,new PairWork{reach=1,pullTime=1,pullTake=take},false);
                Check(b.pairHip==Vector3.zero&&b.pairSpine==Vector3.zero&&b.pairElbow==0,"Load after release");
            }
            float oldStop=0,newStop=0;
            foreach(bool thrown in new[]{false,true})
            foreach(bool mirror in new[]{false,true})
            for(int take=0;take<12;take++){
                var start=new PairWork{pullTake=take,pullTime=.26f,pullDuration=thrown?19:9,pullReverse=mirror,load=.52f};
                int ticks=thrown?25:19;
                var prev=Vector3.zero;
                for(int i=0;i<=ticks;i++){
                    float t=(float)i/ticks;
                    var shift=FighterView.ReleaseTravel(t,thrown,false,start,out var spin,out float arm);
                    Check((shift-prev).magnitude<.04f,"Discontinuous release");
                    if(i==0||i==ticks)Check(shift.sqrMagnitude<1e-9f&&spin.sqrMagnitude<1e-9f&&Mathf.Abs(arm)<1e-6f,"Release endpoint");
                    var rising=FighterView.ReleaseTravel(t,thrown,true,start,out _,out _);
                    Check(rising==Vector3.zero,"Mirrored launch on recovery");
                    if(i==ticks){
                        float previous=(i-1f)/ticks;
                        oldStop+=4*previous*(1-previous)*(thrown?new Vector3(.111f,0,.156f):new Vector3(-.069f,0,-.086f)).magnitude;
                        newStop+=prev.magnitude;
                    }
                    prev=shift;
                }
            }
            Console.WriteLine($"Mean final-tick travel of release offset {1000*oldStop/16:F2} -> {1000*newStop/16:F2} mm.");
            Check(newStop<.2f*oldStop,"Unsettled release");
            // Same synthetic skeletons for both target solvers, measured against
            // capsule axes. This tests the desired palm centre before arm reach limits.
            var p=new Vector3[18];
            int tested=0,beforeHits=0,afterHits=0,detached=0;
            double before=0,after=0,cappedBefore=0,cappedAfter=0,lowerBefore=0,lowerAfter=0;
            int tight=0,limited=0,excessBefore=0,excessAfter=0;
            int elbowInside=0,midInside=0,shoulders=0,seated=0;
            float maxTravel=0;
            bool extended=Environment.GetEnvironmentVariable("GRIP_EXTENDED")=="1";
            bool continuity=Environment.GetEnvironmentVariable("GRIP_CONTINUITY")=="1";
            string step=Environment.GetEnvironmentVariable("GRIP_DEGREES");
            float degrees=step==null?.5f:float.Parse(step,System.Globalization.CultureInfo.InvariantCulture);
            Check(degrees>=-8&&degrees<=8&&degrees!=0,"Invalid grip step");
            bool rolling=Environment.GetEnvironmentVariable("GRIP_ROLLING")=="1";
            Check(!rolling||continuity&&!extended&&degrees==(int)degrees,"Use the compact continuity fixture for sustained turns");
            Vector3 priorAnchor=default,priorElbow=default,priorWrist=default,priorPad=default;
            bool priorSeated=false;
            int transitions=0,elbowJumps=0,wristJumps=0,jumpFrames=0,freshJumps=0;
            float maxElbow=0,maxWrist=0;
            double lowerOriginal=0; int missed=0,liveOverlap=0,liveGap=0,released=0,heldGap=0,beyondReach=0,distantBeyond=0;
            foreach(bool massive in new[]{false,true})
            foreach(float scale in extended?new[]{.83f,.89f,.95f,1f,1.05f,1.11f,1.16f}:new[]{.83f,1f,1.16f})
            foreach(int mirror in new[]{-1,1})
            foreach(int side in new[]{0,1})
            for(int lean=-2;lean<=2;lean++)
            for(int yaw=rolling?0:-3;yaw<=(rolling?0:3);yaw++)
            for(int elevation=-5;elevation<=2;elevation++)
            for(int flex=0;flex<=4;flex++)
            for(int phase=0;phase<=(rolling?36:continuity?1:0);phase++){
                // One full cycle through both turns and both reversals.
                // Scaling by sin(10 degrees) bounds the largest increment.
                float stepIndex=rolling?Mathf.Sin(phase*Mathf.PI/18)/Mathf.Sin(Mathf.PI/18):phase;
                float theta=.15f*yaw+stepIndex*Mathf.Deg2Rad*degrees;
                float c=Mathf.Cos(theta),s=Mathf.Sin(theta);
                Vector3 Turn(float x,float y,float z)=>scale*new Vector3(c*x+s*z,y,c*z-s*x);
                p[0]=new Vector3(.7f,.98f,0);
                p[4]=p[0]+Turn(-.068f*lean,.51f,0);
                p[3]=Vector3.Lerp(p[0],p[4],.72f);
                p[5]=p[4]+Turn(-.05f-.033f*lean,.14f,0);
                for(int k=6;k<=12;k+=6){
                    float sign=(k==6?-1:1)*mirror;
                    float angle=elevation*.25f;
                    p[k]=p[4]+Turn(.015f,-.061f,(massive?.26f:.186f)*sign);
                    p[k+1]=p[k]+Turn(-.288f*Mathf.Cos(angle),.288f*Mathf.Sin(angle),sign*.06f);
                    angle+=.45f*flex;
                    p[k+2]=p[k+1]+Turn(-.253f*Mathf.Cos(angle),.253f*Mathf.Sin(angle),-sign*.05f);
                }
                int arm=(p[6].z<p[12].z)==(side==0)?6:12;
                var old=Vector3.Lerp(p[arm],p[arm+1],side==1?.44f:.19f)+
                    new Vector3(massive?-.113f:-.079f,side==1?-.023f:.036f,side==1?.019f:-.019f);
                var fit=new FighterView.SleeveFit(p,side,scale,massive);
                var fitted=fit.anchor;
                float Gap(Vector3 point,int start,int end,float radius){
                    var axis=p[end]-p[start];
                    float u=Mathf.Clamp01(Vector3.Dot(point-p[start],axis)/axis.sqrMagnitude);
                    return (point-Vector3.Lerp(p[start],p[end],u)).magnitude-radius*scale-.043f;
                }
                float Sleeve(Vector3 point)=>Gap(point,arm,arm+1,massive?.113f:.085f);
                float Inside(Vector3 point,float pad=.043f)=>Mathf.Max(0,pad-.043f-Mathf.Min(Sleeve(point),
                    Gap(point,arm+1,arm+2,massive?.098f:.078f),Gap(point,0,3,massive?.246f:.17f),
                    Gap(point,3,4,massive?.246f:.165f),Gap(point,6,12,.104f),Gap(point,4,5,.135f)));
                float a0=Inside(old),a1=Inside(fitted);
                if(a0>.002f)beforeHits++;
                if(a1>.002f)afterHits++;
                if(Sleeve(fitted)>.025f)detached++;
                before+=a0;after+=a1;tested++;
                // Compare the two wrist loops with the same incoming guard,
                // an offset palm aligned along the forearm, and a hard reach cap.
                // The actual game also rolls the palm around the forearm.
                float lateral=side==0?-1:1;
                var baseShoulder=new Vector3(.045f*(flex-2),1.43f,lateral*.19f);
                var shoulder=baseShoulder;
                float upper=.304f,lower=.265f,reach=upper+lower-.005f;
                var free=shoulder+new Vector3(.34f,.086f,.015f*lateral);
                float Solve(bool prior,int passes=4){
                    shoulder=baseShoulder;
                    Vector3 wrist=free,offset=Vector3.right*.082f,toElbow=Vector3.zero;
                    var at=prior?old:fitted;
                    float beyond=(at-shoulder).magnitude-(upper+lower+.082f);
                    float weight=1-Mathf.SmoothStep(0,1,(beyond-.035f)/.145f);
                    var travel=passes==6&&!prior?fit.ShoulderTravel(shoulder,upper+lower+.082f,weight):Vector3.zero;
                    Check(travel.magnitude<=.03301f,"Shoulder travel");
                    wrist+=travel;shoulder+=travel;
                    for(int pass=0;pass<passes;pass++){
                        if(pass>0)wrist=prior?shoulder+Vector3.ClampMagnitude(Vector3.Lerp(free,old-offset,weight)-shoulder,reach):
                            fit.Reach(shoulder,free+travel,offset,reach,weight,toElbow);
                        var delta=wrist-shoulder;
                        var dir=delta.normalized;float d=delta.magnitude;
                        // The extended yaw cycle can fold the synthetic arm inside
                        // the two-link minimum. Seat on its inner reach sphere.
                        if(rolling&&d<upper-lower+.0001f){
                            if(dir.sqrMagnitude<.99f)dir=Vector3.right;
                            d=upper-lower+.0001f;wrist=shoulder+dir*d;
                        }
                        Check(d<=reach+.00001f,"Stretched arm");
                        float along=(upper*upper-lower*lower+d*d)/(2*d);
                        float bend=Mathf.Sqrt(Mathf.Max(0,upper*upper-along*along));
                        var pivot=shoulder+dir*along;
                        var pole=Vector3.ProjectOnPlane(new Vector3(-.31f,-1,.54f*lateral),dir).normalized;
                        var unsteered=pivot+pole*bend;
                        if(!prior&&pass>0&&weight>0)pole=fit.Swivel(pole,dir,pivot,bend,wrist,weight);
                        var elbow=pivot+pole*bend;
                        Check(Mathf.Abs((elbow-shoulder).magnitude-upper)<.0001f&&Mathf.Abs((elbow-wrist).magnitude-lower)<.0001f,"Bone length");
                        toElbow=elbow-wrist;
                        offset=(wrist-elbow).normalized*.082f;
                        if(pass==3&&prior)lowerOriginal+=Inside(Vector3.Lerp(elbow,wrist,.57f),.064f);
                        if(pass==3&&!prior&&passes==4){
                            if(weight>.99f&&Sleeve(wrist+offset)>.025f)missed++;
                            if(d>reach-.0001f)limited++;
                            if(weight>.99f)tight++;
                            float Lower(Vector3 e)=>Inside(Vector3.Lerp(e,wrist,.57f),.064f);
                            lowerBefore+=Lower(unsteered);lowerAfter+=Lower(elbow);
                        }
                    }
                    if(passes==6){
                        var anchorTrial=wrist+offset; float postElbow=0,postMid=0,cosine=0;
                        {
                            var joint=wrist+toElbow;
                            offset=fit.Seat(shoulder,ref joint,ref wrist,offset)*offset;
                            var palmTurn=fit.FollowSleeve(shoulder,ref joint,ref wrist,offset,weight,out var forearmTurn);
                            bool carried=false;
#if !REFERENCE_VIEW
                            if(phase>0&&priorSeated&&weight>=.999f)
                                carried=fit.CarryPurchase(ref shoulder,baseShoulder,priorAnchor,priorWrist,priorElbow,priorPad,offset,
                                    ref joint,ref wrist,ref forearmTurn,ref palmTurn);
#endif
                            Check((shoulder-baseShoulder).magnitude<=.03301f,"Post-seat shoulder travel");
                            var u=(palmTurn*offset).normalized;
                            var v=(forearmTurn*offset).normalized;
                            Check(Vector3.Dot(u,v)>=Mathf.Cos(.841f),"Wrist exceeded flex limit");
                            offset=palmTurn*offset;
                            if(phase>0&&priorSeated&&weight>=.999f){
                                transitions++;
                                float de=(priorElbow-joint).magnitude,dw=(priorWrist-wrist).magnitude;
                                maxElbow=Mathf.Max(maxElbow,de);maxWrist=Mathf.Max(maxWrist,dw);
                                if(de>.05f||dw>.05f){
                                    jumpFrames++;
                                    if(!carried)freshJumps++;
                                }
                                if(argsDetail&&(de>.05f||dw>.05f))Console.WriteLine($"JUMP {(massive?1:0)} {scale} {mirror} {side} {lean} {yaw} {elevation} {flex} {de*1000:F2} {dw*1000:F2} phase={phase} carried={carried} drift={(fit.anchor-priorAnchor).magnitude*1000:F2} E={Inside(priorElbow,.074f)*1000:F1} M={Inside(Vector3.Lerp(priorElbow,priorWrist,.57f),.064f)*1000:F1} W={Inside(priorWrist,.051f)*1000:F1} P={Inside(priorWrist+priorPad)*1000:F1} D={Sleeve(priorWrist+priorPad)*1000:F1}");
                                if(de>.05f)elbowJumps++;
                                if(dw>.05f)wristJumps++;
                            }
                            priorPad=offset;priorAnchor=fit.anchor;priorElbow=joint;priorWrist=wrist;
                            priorSeated=weight>=.999f&&fit.Purchase(wrist+offset)>=.5f;
                            postElbow=Inside(joint,.074f);
                            postMid=Inside(Vector3.Lerp(joint,wrist,.57f),.064f);cosine=Vector3.Dot(u,v);
                            Check(Mathf.Abs((joint-shoulder).magnitude-upper)<.0001f&&Mathf.Abs((joint-wrist).magnitude-lower)<.0001f,"Post-seat lengths");
                        }
                        if(weight>.99f){
                            seated++;
                            if(argsDetail&&(postElbow>.002f||postMid>.002f))
                                Console.WriteLine($"ARM {massive} {scale} {side} lean={lean} yaw={yaw} elev={elevation} flex={flex} elbow={postElbow*1000:F2} mid={postMid*1000:F2} cos={cosine:F3}");
                            if(postElbow>.002f)elbowInside++;
                            if(postMid>.002f)midInside++;
                            if(travel.sqrMagnitude>1e-8f)shoulders++;
                            maxTravel=Mathf.Max(maxTravel,travel.magnitude);
                        }
                        bool escaped=fit.Purchase(wrist+offset)<.5f;
                        if(Inside(wrist+offset)>.002f)liveOverlap++;
                        if(weight>.99f&&escaped){
                            released++;
                            if(Sleeve(shoulder)>upper+lower+.082f+.018f){
                                beyondReach++;if(Sleeve(wrist+offset)>.025f)distantBeyond++;
                            }
                            if(argsDetail)Console.WriteLine($"MISS {massive} {scale} {side} lean={lean} yaw={yaw} elev={elevation} flex={flex} gap={Sleeve(wrist+offset)*1000:F1} least={1000*(Sleeve(shoulder)-upper-lower-.082f):F1} diff={(wrist+offset-anchorTrial).magnitude*1000:F2} wrist={Inside(wrist,.051f)*1000:F2} free={(wrist-shoulder).magnitude:F3} elbow={postElbow*1000:F1} mid={postMid*1000:F1} cos={cosine:F2}");
                        }
                        if(weight>.99f&&Sleeve(wrist+offset)>.025f){liveGap++;if(!escaped)heldGap++;}
                    }
                    return Inside(wrist+offset);
                }
                float b0=Solve(true),b1=Solve(false);Solve(false,6);
                cappedBefore+=b0;cappedAfter+=b1;
                if(b0>.002f)excessBefore++;
                if(b1>.002f)excessAfter++;
            }
            if(continuity)Console.WriteLine($"Transitions with any jump {jumpFrames}, fresh pose {freshJumps}, carried {jumpFrames-freshJumps}.");
            if(continuity)Console.WriteLine((degrees==.5f?"Half-degree":degrees+" degree")+$" grip changes {transitions}, elbow jumps above 50 mm {elbowJumps}, wrist jumps {wristJumps}, peak mm {1000*maxElbow:F1}/{1000*maxWrist:F1}.");
            Console.WriteLine($"12 paired tracks passed. {tested} synthetic grip targets, overlaps >2mm {beforeHits} -> {afterHits}.");
            Console.WriteLine($"Mean depth {1000*before/tested:F3} -> {1000*after/tested:F3} mm. Sleeve gap >25mm in {detached} cases.");
            Console.WriteLine($"{tight} full purchases, {limited} capped wrists, post-cap overlaps >2mm {excessBefore} -> {excessAfter}.");
            Console.WriteLine($"Mean post-cap depth {1000*cappedBefore/tested:F3} -> {1000*cappedAfter/tested:F3} mm. Lower arm {1000*lowerBefore/tested:F3} -> {1000*lowerAfter/tested:F3} mm.");
            Console.WriteLine($"Original forearm {1000*lowerOriginal/tested:F3} mm. Full purchase targets >25mm away after solve {missed}.");
            Console.WriteLine($"Six iterations and joint seating: {liveOverlap} overlaps >2mm, {liveGap} targets >25mm away, {released} released, {heldGap} distant holds.");
            Console.WriteLine($"Shoulder assists {shoulders}, peak {1000*maxTravel:F2} mm. Elbow proxy inside {elbowInside}, mid forearm {midInside}.");
            Console.WriteLine($"Fully weighted targets at seating: {seated}.");
            // Bound known residuals separately. A clear palm must not hide a worse elbow.
            Check(maxTravel<=.03301f,"Shoulder travel regression");
            if(!rolling)Check(seated>tested*.64f,"Grip coverage regression");
            Check(elbowInside*1000<=6*seated&&midInside*1000<=6*seated,"Arm clearance regression");
            #if !REFERENCE_VIEW
            if(rolling){
                int index=(int)Mathf.Abs(degrees)-1;
                int full=new[]{124380,123408,122042,119674,117152,114026,111164,108414}[index];
                // A released grip can remove a transition from the next frame.
                // Pin both counts so fewer measured poses cannot hide a snap.
                int expected=new[]{117056,115480,113500,110632,107712,104464,101420,98844}[index];
                Check(tested==177600&&seated==full&&transitions==expected,"Sustained turn coverage changed");
                Check(liveGap==0&&liveOverlap==0&&released==0,"Sustained grip seating regression");
                Check(elbowInside==0&&midInside==0&&elbowJumps==0&&wristJumps==0&&released==0,
                    "Sustained turn continuity regression");
            }
            if(extended&&continuity){
                // Fast turns leave the reachable volume more often. Pin each sample set.
                int baseline=degrees==4?49614:degrees==-4?49470:degrees==2?50774:degrees==-2?50754:
                    degrees==1?51280:degrees==-1?51302:degrees==.5f?51530:degrees==-.5f?51562:
                    degrees==6?48512:degrees==-6?48480:degrees==8?47526:degrees==-8?47596:0;
                Check((baseline==0?transitions>51000:transitions==baseline)&&elbowInside==0&&midInside==0&&elbowJumps==0&&wristJumps==0,"Grip continuity regression");
            }
            if(extended&&!continuity){
                Check(tested==78400&&seated==52886,"Grip test coverage changed");
                Check(elbowInside==0&&midInside==0&&liveGap==0&&released==0,"Seated grip regression");
            }
#endif
            Check(heldGap==0&&liveOverlap==0,"Grip release or capped penetration regression");
            Check(cappedAfter<.2*cappedBefore&&excessAfter<.2*excessBefore,"Insufficient post-cap reduction");
            Check(lowerAfter<lowerBefore&&lowerAfter<lowerOriginal,"Swivel increased forearm intersections");
            Check(after<.2*before&&afterHits<.2*beforeHits,"Insufficient overlap reduction");
            Check(detached<tested*.05,"Too many detached grips");
            // Rotate the sleeve past the former projection singularity, in
            // half-degree increments on both sides. Measure the actual anchor.
            float maxStep=0;
            foreach(int side in new[]{0,1})
            foreach(int spread in new[]{-1,0,1,2,3,4}){
                Vector3 previous=Vector3.zero;
                p[0]=Vector3.zero;p[3]=Vector3.up*.42f;p[4]=Vector3.up*.51f;p[5]=Vector3.up*.65f;
                p[6]=p[3]-new Vector3(0,0,.185f);p[12]=p[3]+new Vector3(0,0,.185f);
                int arm=side==0?6:12;
                for(int i=-180;i<=100;i++){
                    float angle=i*Mathf.Deg2Rad*.5f;
                    var aim=new Vector3(-Mathf.Cos(angle),Mathf.Sin(angle),spread*(side==1?.17f:-.17f));
                    p[arm+1]=p[arm]+aim.normalized*.29f;
                    p[arm+2]=p[arm+1]+Vector3.up*.26f;
                    var fit=new FighterView.SleeveFit(p,side,1,false);
                    if(i>-180)maxStep=Mathf.Max(maxStep,(fit.anchor-previous).magnitude);
                    previous=fit.anchor;
                }
            }
            Console.WriteLine($"Largest half-degree sleeve shift {1000*maxStep:F3} mm.");
            Console.WriteLine($"Straight-arm lower bound above 18 mm in {beyondReach} releases, {distantBeyond} of {liveGap} distant cases.");
            Check(distantBeyond==liveGap&&liveGap==0&&released==0,"Paired grip reach regressed");
            Check(maxStep<.01f,"Sleeve anchor discontinuity");
        }
    }
}
