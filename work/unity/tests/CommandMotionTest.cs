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
        }
    }
    // Isolate the command-driven control points before live IK and cloth.
    // Same fighter, same donor clip, same repetition index. Time-normalising
    // both halves stops duration alone from counting as a new trajectory.
    internal sealed partial class FighterView {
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
            if(!baseline&&(total!=6384||legs==0||near>pairs*.01||maxNear>12||jerk/legs>.025||weighted/legs>.03))
                throw new Exception("Command path coverage regressed");
        }
    }
}
