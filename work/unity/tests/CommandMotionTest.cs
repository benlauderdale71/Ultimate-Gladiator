using System;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using UnityEngine;

namespace Gladiators {
    static class CommandMotionTest {
        static void Main(string[] args) {
            AssemblyLoadContext.Default.Resolving+=(context,name)=>
                name.Name.StartsWith("UnityEngine.") ? context.LoadFromAssemblyPath(Path.Combine(args[0],name.Name+".dll")) : null;
            Run(args[1],bool.Parse(args[2]));
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        static void Run(string output,bool baseline){
            FighterView.CheckCommandMotion(output,baseline);
            FighterView.CheckGestures(baseline);
            FighterView.CheckPhrasing();
#if DELIVERY
            FighterView.CheckTransferSources();
            FighterView.CheckWideCuts();
            FighterView.CheckRecordedPhases();
#endif
        }
    }
    // Isolate the command-driven control points before live IK and cloth.
    // Same fighter, same donor clip, same repetition index. Time-normalising
    // both halves stops duration alone from counting as a new trajectory.
    internal sealed partial class FighterView {
#if DELIVERY
        // Exercise the production weight curves and both equipped and lost
        // weapon variants. The files are the shipped motion samples, not a
        // substitute implementation of their interpolation.
        // Feed all eight possible shared-edge masks to the actual wide
        // camera builder. A garment may keep any subset of four subfaces.
        internal static void CheckRecordedPhases(){
            var profiles=new System.Collections.Generic.HashSet<(float,float)>();
            float max=0;
            for(int id=1;id<=114;id++){
                float last=-1;
                for(int k=0;k<=240;k++){
                    float t=k/120f,phase=RecordedPhase(id,t);
                    if(!(phase>last&&phase<=2)||k%120==0&&phase!=t)throw new Exception("Recording seam "+id);
                    last=phase;max=Mathf.Max(max,Mathf.Abs(phase-t));
                }
                profiles.Add((RecordedPhase(id,.5f),RecordedPhase(id,1.5f)));
            }
            var indices=DistanceGroom(30000);
            if(indices.Length!=270000)throw new Exception("Hair strip count");
            int[] pattern={0,1,2,1,3,2,2,3,4};
            for(int i=0;i<indices.Length;i++){
                int root=i/9;
                int packed=PackedStrandVertex(indices[i],root*5,false);
                if(!WideCorner(false,i%9)||WideCorner(true,i%9)!=(i%9==0||i%9==1||i%9==8))
                    throw new Exception("Wide hair winding");
                if(packed!=root*5+pattern[i%9])throw new Exception("Wide vertex remap");
                if(indices[i]/7!=root||i%9==8&&indices[i]!=root*7+6)throw new Exception("Lost follicle");
            }
            Console.WriteLine("30000 strip roots and tips preserved, 150000 -> 30000 to 90000 wide triangles by flexibility.");
            var weights=new float[30000];
            for(int i=0;i<weights.Length;i++)weights[i]=i%3==1?.3f:0;
            var starts=WideOffsets(weights);
            int written=0;
            for(int i=0;i<indices.Length;i++){
                int root=i/9;
                bool stiff=weights[root]==0;
                if(!WideCorner(stiff,i%9))continue;
                int v=PackedStrandVertex(indices[i],starts[root],stiff);
                int expected=starts[root]+(stiff?(i%9==8?2:i%9):pattern[i%9]);
                if(v!=expected||v>=starts[root+1])throw new Exception("Packed groom crosses a root");
                written++;
            }
            if(starts[30000]!=110000||written!=150000)throw new Exception("Mixed groom coverage");
            if(StrandDirection(Vector3.zero,Vector3.up)!=Vector3.up)
                throw new Exception("Missing collapsed strand fallback");
            for(int i=1;i<=1024;i++){
                var tangent=new Vector3(.01f*i,-.2f,.3f-i*.003f);
                // Simulate a non-uniform world transform and shader normalization.
                var scale=new Vector3(.7f,1.3f,.9f);
                var old=Vector3.Scale(tangent.normalized,scale).normalized;
                var current=Vector3.Scale(StrandDirection(tangent,Vector3.right),scale).normalized;
                if((old-current).sqrMagnitude>1e-10f)throw new Exception("Strand lighting drift");
            }
            var covers=new System.Collections.Generic.HashSet<(Vector3,Vector3,Vector3,Vector3)>();
            for(int id=1;id<=114;id++)foreach(bool check in new[]{false,true}){
                var a1=CoverPath(id,check,.36f,out var a2);
                var b1=CoverPath(id,check,1.26f,out var b2);
                covers.Add((a1,a2,b1,b2));
                for(int k=0;k<=240;k++){
                    var pos=CoverPath(id,check,k/120f,out var hand);
                    if(!(pos.magnitude<=.043f&&hand.magnitude<=.042f)||((k==0||k==240)&&(pos!=Vector3.zero||hand!=Vector3.zero)))
                        throw new Exception("Guard displacement");
                }
            }
            Console.WriteLine($"Guard trajectories {covers.Count}/228, 54948 bounded samples");
            if(covers.Count<200)throw new Exception("Guard repetition");
            var paths=new System.Collections.Generic.HashSet<(Vector3,Vector3,float,float)>();
            for(int id=1;id<=114;id++)for(int slot=0;slot<3;slot++){
                var first=LoadPath(id,slot,.42f,out float a);
                var last=LoadPath(id,slot,1.55f,out float b);
                paths.Add((first,last,a,b));
                for(int k=0;k<=240;k++){
                    var d=LoadPath(id,slot,k/120f,out float yaw);
                    if(!(d.magnitude<=.02101f&&Mathf.Abs(yaw)<=4.001f)||
                        ((k==0||k==240||Mathf.Abs(k-120)<=12)&&(d.sqrMagnitude>1e-10f||Mathf.Abs(yaw)>.0001f)))
                        throw new Exception("Unsafe transfer");
                }
            }
            if(paths.Count<300)throw new Exception("Repeated transfers");
            Console.WriteLine($"Transfer paths {paths.Count}/342, 82422 bounded samples");
            if(TexturePressure(4096,3000UL*1048576)||!TexturePressure(4096,3328UL*1048576)||TexturePressure(0,0))
                throw new Exception("Texture budget");
            if(profiles.Count<100||max>.1151f)throw new Exception("Timing variety or bounds");
            const ulong mb=1048576;
            if(!RecoveryRoom(2048*mb,3072*mb,4096,3071*mb)||RecoveryRoom(2047*mb,4096*mb,4096,0)||
                RecoveryRoom(4096*mb,3071*mb,4096,0)||RecoveryRoom(4096*mb,4096*mb,4096,3072*mb))
                throw new Exception("Texture recovery thresholds");
            if(LowHeadroom(1536*mb,2048*mb)||!LowHeadroom(1535*mb,9000*mb)||!LowHeadroom(3000*mb,2047*mb))
                throw new Exception("Memory policy");
            Console.WriteLine($"Recorded timing profiles {profiles.Count}/114. 27474 monotone samples, maximum shift {max:F4}, exact endpoints and impact. Memory thresholds passed.");
        }
        internal static void CheckWideCuts(){
            var cage=new[]{new Vector3(0,-1,0),new Vector3(.04f,-1,0),new Vector3(0,-.96f,0)};
            var v=(FighterView)RuntimeHelpers.GetUninitializedObject(typeof(FighterView));
            typeof(FighterView).GetField("rest",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(v,cage);
            v.high=v.wideSurface=true;
            v.features=Array.Empty<Feature>();v.headAdjustments=Array.Empty<(int,Vector3)>();
            v.detailIndex=new[]{0,3,5,3,1,4,5,4,2,3,4,5};
            var plane=new[]{new Vector2(0,0),new Vector2(2,0),new Vector2(0,2),
                new Vector2(1,0),new Vector2(1,1),new Vector2(0,1)};
            for(int mask=0;mask<8;mask++)for(int keep=0;keep<=15;keep++){
                v.splits=new Split[3];
                for(int i=0;i<3;i++)v.splits[i]=new Split{a=i,b=(i+1)%3,source=3+i,
                    bulge=(mask&(1<<i))==0?0:.002f};
                var allowed=new System.Collections.Generic.List<int>();
                for(int j=0;j<12;j++)if((keep&(1<<(j/3)))!=0)allowed.Add(v.detailIndex[j]);
                v.detailCut=allowed.ToArray();v.distanceSource=null;
                v.PrepareDistance();
                int total=0,used=0;
                for(int j=0;j<v.distanceFaces.Length;j+=3){
                    var a=plane[v.distanceFaces[j]];
                    var b=plane[v.distanceFaces[j+1]]-a;
                    var c=plane[v.distanceFaces[j+2]]-a;
                    int area=(int)(b.x*c.y-b.y*c.x);
                    if(area<=0)throw new Exception("Wide mesh winding");
                    total+=area;
                }
                foreach(int i in v.distanceFaces)if(i>=3)used|=1<<(i-3);
                if(total!=v.detailCut.Length/3||keep==15&&mask!=used)
                    throw new Exception($"Wide mesh coverage {mask}/{keep}");
                if(keep!=15&&!System.Linq.Enumerable.SequenceEqual(v.detailCut,v.distanceFaces))
                    throw new Exception("Changed garment cut");
                foreach(var i in v.distanceFaces)if(i>=3&&Array.IndexOf(v.distanceWork,i-3)<0)
                    throw new Exception("Unresolved wide surface vertex");
            }
            v.wideSurface=false;v.PrepareDistance();
            if(v.distanceActive)throw new Exception("Wide detail leaked into close-up");
            v.wideShot=true;v.PrepareDistance();
            if(!v.distanceActive)throw new Exception("Distant film ignored its geometry budget");
            v.wideShot=false;v.PrepareDistance();
            if(v.distanceActive)throw new Exception("Film cut left the wide mesh bound");
            Console.WriteLine("128 subdivision and garment masks passed with consistent winding and area.");
        }
        internal static void CheckTransferSources(){
            var view=(FighterView)RuntimeHelpers.GetUninitializedObject(typeof(FighterView));
            var f=new Fighter();
            typeof(FighterView).GetField("fighter").SetValue(view,f);
            var actor=new Combatant(f,1);
            byte[] src=File.ReadAllBytes("Unity/Assets/Resources/Desktop/CinemaTakes.bytes");
            cinemaSamples=new short[114*4*33*BodyChannels];
            if(src.Length!=cinemaSamples.Length*2)throw new Exception("Incomplete cast take bank");
            Buffer.BlockCopy(src,0,cinemaSamples,0,src.Length);
            var extra=File.ReadAllBytes("Unity/Assets/Resources/Desktop/StrikeStudies.bytes");
            strikeSamples=new short[StudyCount*33*BodyChannels];
            if(extra.Length!=strikeSamples.Length*2)throw new Exception("Strike bank length");
            Buffer.BlockCopy(extra,0,strikeSamples,0,extra.Length);
            for(int row=0;row<StudyCount;row++){
                BodyTake peakPose=default;
                RecordedLine(ref peakPose,row,.60f,1);
                if(peakPose.chest.sqrMagnitude==0)throw new Exception("No recorded trunk motion");
                foreach(float phase in new[]{.95f,1f,1.05f}){
                    BodyTake strike=default;
                    RecordedLine(ref strike,row,phase,1);
                    if(strike.root!=Vector3.zero||strike.elbow!=Vector3.zero||strike.weapon!=Vector3.zero)
                        throw new Exception("Contact override");
                }
            }
            var manifest=File.ReadAllLines("work/unity/CinemaTakes.csv");
            var slots=new string[114][];
            for(int i=0;i<114;i++)slots[i]=manifest[i*4+2].Split(',');
            bool Foot(int i)=>slots[i][5]=="leg"&&(slots[i][8]=="F"||slots[i][8]=="G");
            int lower=0,repaired=0,foot=0,authored=0,disarmed=0,branches=0;
            var paths=new System.Collections.Generic.HashSet<LegPath>();
            var studies=new int[StudyCount];
            var silentBank=new short[strikeSamples.Length];
            int measurable=0,projectiles=0;
            float weakest=1,strongest=0;
            bool showStudies=Environment.GetEnvironmentVariable("GLADIATORS_TRACE_STUDIES")=="1";
            int hands=0,kicks=0,actors=0;
            var pilots=new System.Collections.Generic.List<Vector3>();
            view.spin=new Vector3[13];
            view.engaged=view.hasRotationHistory=true;
            float peak=0,peakDrift=0;
            for(int i=0;i<114;i++){
                f.id=i; f.number=int.Parse(slots[i][1]);f.moves=new[]{"",slots[i][4],""};
                view.balance=WarriorPosture.For(f.number);
                if(HasLegTake(f)!=Foot(i))throw new Exception($"Capture manifest mismatch {f.number}");
                bool covered=false;
                bool pilot=Array.IndexOf(new[]{13,17,49,51,71,74},f.number)>=0;
                for(int pass=0;pass<=1;pass++)for(int k=0;k<CombatBook.Count;k++){
                    var m=pass==0?CombatBook.Get(f,k):CombatBook.Disarmed(f,k);
                    int capture=m.lower?LegStudy(m):StrikeStudy(m);
                    if(pass==0&&m.ranged)projectiles++;
                    if(pass==0&&(m.ranged!=(capture<0)))throw new Exception($"Missing or ranged assignment {f.number}/{k}");
                    if(pass==0&&capture>=0){
                        // Verify the actual pose residual, not just a routing ID.
                        // Hold the solver and the pre-existing personal clips fixed.
                        float response=0;
                        var bank=strikeSamples;
                        for(int tick=1;tick<20;tick++){
                            float phase=tick*.10f;
                            float strength=Ramp(0,.4f,phase)*Ramp(2,1.6f,phase);
                            BodyTake Sample(short[] samples){
                                strikeSamples=samples;
                                if(m.lower)return view.LegTransfer(m,phase,strength);
                                BodyTake probe=default;
                                RecordedLine(ref probe,capture,RecordedPhase(f.number,phase),strength);
                                return probe;
                            }
                            BodyTake actual,control;
                            try{actual=Sample(bank);control=Sample(silentBank);}
                            finally{strikeSamples=bank;}
                            float residual=(actual.chest-control.chest).magnitude;
                            if(float.IsNaN(residual)||residual>.09f)throw new Exception($"Unbounded motion residual {f.number}/{k}");
                            response=Math.Max(response,residual);
                            if(capture>=26&&!m.lower&&(actual.weapon!=control.weapon||actual.guard!=control.guard))
                                throw new Exception("A constrained study moved a wrist");
                            if(actual.front!=control.front||actual.rear!=control.rear)
                                throw new Exception("Recorded transfer moved an ankle");
                        }
                        if(response<.000001f)throw new Exception($"Inert recording {f.number}/{k}");
                        weakest=Math.Min(weakest,response); strongest=Math.Max(strongest,response);
                        measurable++;
                        studies[capture]++;
                        if(showStudies)Console.WriteLine($"STUDY {f.number} {k} {capture} {m.hit} {m.recovery}");
                        if(m.lower)kicks++;else hands++;
                        if(!covered)actors++;
                        covered=true;
                    }
                    var a=actor.attack=new Attack{technique=m,hit=m.hit,total=m.hit+m.recovery,path=""};
                    view.SetCommand(actor,0);
                    view.spin[6]=Vector3.zero;
                    float rest=view.TransitionTime(m.pose,.084f);
                    view.spin[6]=Vector3.right*12;
                    float moving=view.TransitionTime(m.pose,.084f);
                    if(!(0<rest&&rest<=moving&&moving<(float)m.hit/60))
                        throw new Exception($"Transition overshoot {f.number}/{k}");
                    if(pilot&&!m.lower&&!m.ranged){
                        BodyTake entry=default;
                        view.FinishExchange(ref entry,a,.39f,1);
                        if(entry.root.magnitude<.005f||pilots.Exists(x=>(x-entry.root).magnitude<.005f))
                            throw new Exception($"Indistinct entry weight for pilot {f.number}");
                        pilot=false;
                        pilots.Add(entry.root);
                    }
                    if(!m.ranged){
                        BodyTake clean=default,check=default,miss=default;
                        view.FinishExchange(ref miss,a,1.47f,1);
                        a.struck=0;view.FinishExchange(ref check,a,1.47f,1);
                        a.connected=true;view.FinishExchange(ref clean,a,1.47f,1);
                        if((miss.chest-check.chest).sqrMagnitude<1e-6f||
                           (clean.chest-check.chest).sqrMagnitude<1e-6f||
                           (clean.chest-miss.chest).sqrMagnitude<1e-6f)
                            throw new Exception($"Missing recovery variant {f.number}/{k}");
                        branches++;
                    }
                    if(!m.lower)continue;
                    paths.Add(m.legPath);
                    int row=LegSource(m);
                    if(row>=0&&!Foot(row))throw new Exception($"Hand sample on {f.number}/{k}");
                    if(pass==0){
                        lower++;if(!Foot(i))repaired++;
                        if(row>=0)foot++;else authored++;
                    }else disarmed++;
                    for(int j=0;j<=40;j++){
                        float t=j*.05f;
                        var pose=view.LegTransfer(m,t,Ramp(0,.4f,t)*Ramp(2,1.6f,t));
                        if(!(pose.root.magnitude<.081f&&pose.chest.magnitude<.045f&&
                             Math.Abs(pose.hip)<21&&Math.Abs(pose.shoulder)<20))
                            throw new Exception($"Leg transfer limit {f.number}/{k}/{j}");
                        if((j==0||j==40)&&pose.root.sqrMagnitude>0)
                            throw new Exception("Transfer does not settle");
                        if(j==20&&pose.root.z*(m.leg==1?1:-1)<=.010f)
                            throw new Exception("Support leg loaded on wrong side");
                        peak=Math.Max(peak,pose.root.magnitude);
                    }
                    // Controlled planted interval, 50 mm total motion across
                    // the arena lane, plus lateral excursion from the hips.
                    view.SetCommand(actor,0);
                    Vector3 start=default;
                    for(int j=0;j<=20;j++){
                        view.SetCommand(actor,m.hit*.5f+j*(m.hit*.5f+m.recovery*.25f)/20);
                        view.floorX=.0025f*j;
                        var ankle=new Vector3(-.08f,.09f,.11f+j*.00093f);
                        Vector3 hinge=default;
                        view.BraceFoot(ref ankle,ref hinge);
                        ankle.x+=view.floorX;
                        if(j==0)start=ankle;
                        peakDrift=Math.Max(peakDrift,(ankle-start).magnitude);
                    }
                    view.SetCommand(null,0);
                    if(view.braceSet)throw new Exception("Lingering support after cancel");
                }
            }
            Console.WriteLine($"Strike studies on {actors} fighters, {hands} upper and {kicks} lower command slots. Tracks {string.Join(",",studies)}");
            if(actors!=114||hands!=3288||kicks!=2688||measurable!=5976||projectiles!=408)
                throw new Exception("Strike study coverage");
            Console.WriteLine($"Recorded vs silent bank, {measurable} measurable torso transfers, {projectiles} excluded projectiles. Peak residual range {1000*weakest:F3} to {1000*strongest:F3} mm.");
            if(pilots.Count!=6||paths.Count!=13||lower!=2688||repaired!=553||peakDrift>.00001f)
                throw new Exception($"Leg motion coverage {paths.Count} / {lower} / {repaired} / {peakDrift}");
            Console.WriteLine($"{paths.Count} leg paths, {lower} equipped ({foot} foot windows, {authored} authored ground actions), {disarmed} disarmed. {repaired} formerly hand-based. Peak commanded transfer {peak*1000:F1} mm. Synthetic support drift {peakDrift*1000:F4} mm. {branches} hit/check/miss triples.");
        }
#endif
        internal static void CheckCommandMotion(string output,bool baseline){
            const int N=40;
            var view=(FighterView)RuntimeHelpers.GetUninitializedObject(typeof(FighterView));
            var fighter=new Fighter();
            typeof(FighterView).GetField("fighter").SetValue(view,fighter);
            var actor=new Combatant(fighter,1);
            var curves=new BodyTake[CombatBook.Count,N+1];
            int pairs=0,near=0,legs=0,protectedCount=0,total=0,maxNear=0;
            double jerk=0,jumps=0,peakJerk=0,maxHand=0,weighted=0,peakWeighted=0;
            using var csv=new StreamWriter(output);
            for(int n=1;n<=114;n++){
                int matched=0;
                fighter.number=n;
                view.balance=WarriorPosture.For(n);
                for(int i=0;i<CombatBook.Count;i++){
                    var move=CombatBook.Get(n,i);
                    char key=move.ranged?'e':move.lower?'s':move.pose==6?'d':'a';
                    int lane=key=='s'?1:key=='d'?2:0;
                    var a=actor.attack=new Attack{key=key,technique=move,path="",hit=move.hit,
                        ranged=move.ranged,step=move.step,line=move.line,total=move.hit+move.recovery};
                    total++;
                    for(int j=0;j<=N;j++){
                        float t=j*(2f/N),gain=Ramp(0,.4f,t)*Ramp(2,1.6f,t);
                        var p=new BodyTake();
                        view.IndividualStrike(ref p,a,lane,0,t,gain);
                        curves[i,j]=p;
                        float hand=Math.Max(p.weapon.magnitude,p.guard.magnitude);
                        if(!(hand<.20f))throw new Exception($"Hand limit {n}/{i}: {hand}");
                        maxHand=Math.Max(maxHand,hand);
                        if(j==0||j==N||(j>=18&&j<=21)){
                            if(p.hip!=0||p.shoulder!=0||hand!=0||p.root.sqrMagnitude!=0||p.chest.sqrMagnitude!=0||
                               p.elbow.sqrMagnitude!=0||p.offElbow.sqrMagnitude!=0||p.front.sqrMagnitude!=0||
                               p.rear.sqrMagnitude!=0||p.knee.sqrMagnitude!=0||p.backKnee.sqrMagnitude!=0||p.gaze.sqrMagnitude!=0)
                               throw new Exception($"Protected window changed {n}/{i}/{t}");
                            protectedCount++;
                        }
                    }
                    for(int k=0;k<i;k++){
                        var prior=CombatBook.Get(n,k);
                        if(prior.ranged!=move.ranged||prior.pose!=move.pose)continue;
                        bool same=true;
                        for(int j=1;j<N&&same;j++){
                            var u=curves[k,j];var v=curves[i,j];
                            same=(u.weapon-v.weapon).sqrMagnitude<.000025f&&(u.guard-v.guard).sqrMagnitude<.000025f;
                        }
                        if(same){near++;matched++;}
                        pairs++;
                    }
                    if(!move.lower)continue;
                    legs++;
                    // Third differences in the striker's local ankle target,
                    // sampled in actual 60 Hz steps and normalised to leg length.
                    Vector3 previous=default,velocity=default,acceleration=default;
                    // Also sample the full blend from one fixed planted
                    // reference, isolating ankle control from torso motion.
                    Vector3 planted=new Vector3(-.072f,-.90f,.053f*(move.leg*2-3));
                    Vector3 priorFoot=default,priorV=default,priorA=default;
                    double worst=0,speed=0,worstWeighted=0;
                    for(int tick=0;tick<=a.total;tick++){
                        view.SetCommand(actor,tick);
                        view.StrikeLeg(Vector3.zero,move.leg*2-3,1,out var knee,out var tip,out var toe);
                        if(!(tip.magnitude<=.961f&&tip.magnitude>.19f&&knee.x>.3f&&Math.Abs(toe.magnitude-1)<.00001f))
                            throw new Exception($"Foot limit {n}/{i}/{tick}");
                        if(tick==a.hit)
                            csv.WriteLine(FormattableString.Invariant($"{n},{i},{tip.x:R},{tip.y:R},{tip.z:R},{knee.x:R},{knee.y:R},{knee.z:R},{toe.x:R},{toe.y:R},{toe.z:R}"));
                        var v=tip-previous;var b=v-velocity;
                        if(tick>=1)speed=Math.Max(speed,v.magnitude);
                        if(tick>=3)worst=Math.Max(worst,(b-acceleration).magnitude);
                        previous=tip;velocity=v;acceleration=b;
                        var foot=Vector3.Lerp(planted,tip,view.moveLoad);
                        var footV=foot-priorFoot;var footA=footV-priorV;
                        if(tick>=3)worstWeighted=Math.Max(worstWeighted,(footA-priorA).magnitude);
                        priorFoot=foot;priorV=footV;priorA=footA;
                    }
                    jerk+=worst;peakJerk=Math.Max(peakJerk,worst);jumps+=speed;
                    weighted+=worstWeighted;peakWeighted=Math.Max(peakWeighted,worstWeighted);
                }
                maxNear=Math.Max(matched,maxNear);
            }
            Console.WriteLine($"{total} commands, {pairs} same-clip hand curve pairs, {near} within 5 mm, worst performer {maxNear} pairs. Max authored hand offset {maxHand*1000:F2} mm. {protectedCount} protected samples.");
            Console.WriteLine($"{legs} lower strikes, mean peak ankle step {jumps/legs:F7}, mean peak third difference {jerk/legs:F7}, worst {peakJerk:F7} (per leg length per tick).");
            Console.WriteLine($"With reference plant, mean peak third difference {weighted/legs:F7}, worst {peakWeighted:F7}.");
            if(!baseline&&(total!=6384||legs==0||near>pairs*.01||maxNear>12||jerk/legs>.009||weighted/legs>.017))
                throw new Exception("Command path coverage regressed");
        }
    }
}
