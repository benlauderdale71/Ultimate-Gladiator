using System;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using UnityEngine;

namespace Gladiators {
    public sealed partial class Equipment {
        // Supply the real equipment choice and dimensions without creating
        // renderers. The low edge meets the same controlled point as the
        // other strike surfaces. This is a contact test, not a filmed pose.
        internal static void FitProbeShield(Fighter f,FilmSurface s,Vector3 at){
            const BindingFlags fields=BindingFlags.Instance|BindingFlags.NonPublic;
            var item=(Equipment)RuntimeHelpers.GetUninitializedObject(typeof(Equipment));
            typeof(Equipment).GetField("id",fields).SetValue(item,f.Rig);
            typeof(Equipment).GetField("number",fields).SetValue(item,f.number);
            if(!item.ShieldKit)return;
            var h=Vector3.forward*item.BoardWidth;
            var v=Vector3.up*item.BoardHeight;
            s.shield=true;s.boss=at+v;
            typeof(FilmSurface).GetField("horizontal",fields).SetValue(s,h);
            typeof(FilmSurface).GetField("vertical",fields).SetValue(s,v);
            typeof(FilmSurface).GetMethod("BoundDisc",fields).Invoke(s,null);
            var rim=(Vector3[])typeof(FilmSurface).GetField("rims",fields).GetValue(s);
            for(int i=0;i<rim.Length;i++){
                float a=i*Mathf.PI/4;
                rim[i]=h*Mathf.Cos(a)+v*Mathf.Sin(a);
            }
        }
    }
    static class DeliveryContactTest {
        static void Main(string[] args){
            AssemblyLoadContext.Default.Resolving+=(context,name)=>
                name.Name.StartsWith("UnityEngine.")?context.LoadFromAssemblyPath(Path.Combine(args[0],name.Name+".dll")):null;
            Run();
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        static void Run(){
            FighterView.VerifyDelivery(false);
            FighterView.VerifyDelivery(true);
        }
    }
    internal sealed partial class FighterView {
        // Isolate only the posed skeleton and tools. The move catalogue, side
        // selection, capsule lengths and adjudication are production code.
        internal static void VerifyDelivery(bool fitted){
            FighterView Pose(){
                var view=(FighterView)RuntimeHelpers.GetUninitializedObject(typeof(FighterView));
                typeof(FighterView).GetField("fighter").SetValue(view,new Fighter{stature=1});
                const BindingFlags fields=BindingFlags.Instance|BindingFlags.NonPublic;
                var profile=new FilmSurface{valid=true};
                typeof(FighterView).GetField("surface",fields).SetValue(view,profile);
                typeof(FilmSurface).GetField("size",fields).SetValue(profile,1f);
                profile.PrepareLinks();
                if(fitted)view.fieldBody=(FieldBody)RuntimeHelpers.GetUninitializedObject(typeof(FieldBody));
                return view;
            }
            var src=Pose();var dst=Pose();var a=src.surface;
            var opponent=new Combatant(dst.fighter,-1);
            var far=Vector3.left;var near=Vector3.left*.1f;
            void Position(Vector3 at){
                Array.Fill(a.joint,at);Array.Fill(a.palms,at);Array.Fill(a.toes,at);
                a.shield=a.weapon=true;a.boss=a.hilt=a.mid=a.tip=at;
            }
            int hands=0,feet=0,weapons=0,boards=0;
            for(int n=1;n<=114;n++){
                src.fighter.number=n;
                for(int pass=0;pass<2;pass++)for(int k=0;k<CombatBook.Count;k++){
                    var m=pass==0?CombatBook.Get(n,k):CombatBook.Disarmed(n,k);
                    if(m.ranged||m.impact==ImpactKind.Disarm)continue;
                    string label=$"{n}/{k} {m.name} disarmed={pass} fitted={fitted}";
                    // Neither endpoint touches. Film must see a first contact
                    // before the centreline, Arcade must discard stale history.
                    src.filmOpponent=opponent;
                    Position(far);a.BeginSweep();Position(-far);
                    var first=src.MeleeTouch(m,dst,false);
                    if(!(first.gap<=0&&first.gap>-.001f&&first.time>.33f&&first.time<.43f))
                        throw new Exception($"Bad swept contact for {label} t={first.time} gap={first.gap}");
                    src.filmOpponent=null;
                    void Check(bool expect){
                        var touch=src.MeleeTouch(m,dst,false);
                        if(expect?touch.gap>0:!(touch.gap>.048f))
                            throw new Exception($"Wrong contact for {label}, expected hit={expect}, gap={touch.gap}");
                    }
                    Check(false);Position(far);Check(false);
                    if(m.weapon){
                        bool board=m.stroke=="board"||m.stroke=="rim";
                        if(board){a.tip=near;boards++;}else{a.boss=near;weapons++;}
                        Check(false);
                        a.boss=a.tip=near;Check(true);
                        a.shield=a.weapon=false;Check(false);
                    }else if(m.lower){
                        int side=m.leg-1;
                        int ankle=(fitted?side==0:side==1)?11:17;
                        int support=28-ankle;
                        a.joint[support]=a.joint[support-1]=a.toes[1-side]=near;
                        Check(false);
                        if(m.legPath==LegPath.Knee)a.joint[ankle-1]=near;
                        else a.joint[ankle]=a.toes[side]=near;
                        Check(true);feet++;
                    }else{
                        int side=src.LeadingHand(m)?1:0;
                        int wrist=(fitted?side==0:side==1)?8:14;
                        a.joint[11]=a.joint[17]=a.toes[0]=a.toes[1]=near;
                        Check(false);
                        if(m.stroke=="elbow")a.joint[wrist-1]=near;
                        else a.joint[wrist]=a.palms[side]=near;
                        Check(true);hands++;
                    }
                }
            }
            if(Math.Min(Math.Min(hands,feet),Math.Min(weapons,boards))==0)throw new Exception("Missing attack family");
            Console.WriteLine($"Fitted={fitted} {hands} hand and upper limb, {feet} leg, {weapons} weapon, {boards} shield cases passed.");
            if(fitted)VerifyMissRecovery(Pose);
        }
        // Force a cold opening whose poses never connect, then allow actual
        // intersections again. Keep the real range, AI, guard and hit windows.
        // These are controlled geometry cases, not simulated match statistics.
        static void VerifyMissRecovery(Func<FighterView> pose){
            var options=new System.Text.Json.JsonSerializerOptions{IncludeFields=true};
            T Read<T>(string name)=>System.Text.Json.JsonSerializer.Deserialize<T>(
                File.ReadAllText("Unity/Assets/Resources/"+name+".json"),options);
            var baseCast=Read<Roster>("Roster").fighters;
            foreach(var row in Read<Bloodlines>("Bloodlines").entries)
                if(string.IsNullOrEmpty(row.label))baseCast[row.rig].number=row.number;
            FighterView Make(Fighter fighter,Combatant other,Vector3 at,bool restoreBoard=false){
                var view=pose();
                typeof(FighterView).GetField("fighter").SetValue(view,fighter);
                view.filmOpponent=other;
                var s=view.surface;
                Array.Fill(s.joint,at);Array.Fill(s.palms,at);Array.Fill(s.toes,at);
                s.weapon=true;s.hilt=s.mid=s.tip=at;
                if(restoreBoard)Equipment.FitProbeShield(fighter,s,at);
                s.PrepareLinks();
                return view;
            }
            // Keep the reference openings separate from a much wider seed
            // sweep so a good average cannot hide slow reacquisition.
            void Sweep(int start, int blocks, int maximum, int lateBudget,bool restoreBoard=false){
                int attempts=0,slowest=0,late=0,latestImpact=0,blockedFirst=0,impactOver60=0;
                for(int block=0;block<blocks;block++)
                for(int k=0;k<baseCast.Length;k++){
                    var first=baseCast[k];var second=baseCast[(k+7)%baseCast.Length];
                    int seed=start+100*block+k;
                    var duel=new Duel(first,second,seed){simulation=true,deferContact=true};
                    duel.left.rangeCooldown=duel.right.rangeCooldown=2000;
                    var a=Make(first,duel.right,Vector3.left);
                    var b=Make(second,duel.left,Vector3.right);
                    int contacts=0,landed=0,missed=0;
                    duel.OnContact+=h=>{contacts++;if(!h.blocked)landed++;};
                    for(int t=0;t<360;t++){
                        duel.Watch();
                        if(duel.PendingFilmHit){missed++;duel.SettleFilmHits(a,b);}
                    }
                    if(missed==0||contacts!=0||duel.finished)
                        throw new Exception($"Invalid miss-only opening {k}, active={missed} contacts={contacts}");
                    attempts+=missed;
                    a=Make(first,duel.right,Vector3.left*.039f,restoreBoard);
                    b=Make(second,duel.left,Vector3.right*.039f,restoreBoard);
                    int recovery=0,contactTick=0;
                    while(landed==0&&recovery<600&&!duel.finished){
                        duel.Watch();
                        if(duel.PendingFilmHit)duel.SettleFilmHits(a,b);
                        recovery++;
                        if(contacts>0&&contactTick==0){contactTick=recovery;if(landed==0)blockedFirst++;}
                    }
                    if(landed==0)throw new Exception($"No recovery after misses {first.title}/{second.title}");
                    latestImpact=Math.Max(latestImpact,recovery);
                    if(recovery>60)impactOver60++;
                    // The additional equipped test measures the first exchange,
                    // including a real shield stop. Keep the no-shield damage
                    // deadlines intact and report damage separately for both.
                    int elapsed=restoreBoard?contactTick:recovery;
                    if(elapsed>maximum)throw new Exception($"Slow return after miss {first.title}/{second.title} seed {seed} took {elapsed} ticks");
                    if(elapsed>60)late++;
                    if(elapsed>60||seed==21400||seed==41113||seed==41219||seed==44119||seed==44317||seed==44403)
                        Console.WriteLine($"Recovery seed {seed} {first.title}/{second.title} contact {contactTick} landed {recovery} ticks restoredBoard={restoreBoard}");
                    slowest=Math.Max(slowest,elapsed);
                }
                Console.WriteLine($"Initial guard stops {blockedFirst}, slowest unblocked hit {latestImpact} ticks, {impactOver60} hits over 60.");
                if(late>lateBudget)throw new Exception($"Seed group {start} had {late} returns over 60 ticks (budget {lateBudget}).");
                Console.WriteLine($"{baseCast.Length*blocks} miss-recovery trials from {start}, {attempts} empty contact ticks, slowest reacquisition {slowest} ticks, {late} over 60.");
            }
            Sweep(1300,1,38,0);
            Sweep(21000,20,107,3);
            Sweep(41000,40,161,6);
            // Keep the original no-shield stress cases. Repeat the same
            // seeded openings with the board available after tick 360.
            // Disarm targets stay absent in both groups.
            Console.WriteLine("Matched recovery with fitted shields, counting first contact (blocked or landed):");
            Sweep(1300,1,38,0,true);
            Sweep(21000,20,60,0,true);
            Sweep(41000,40,60,0,true);
        }
    }
}
