// Pure gameplay checks. The Unity-only blade trace and rendering need a live
// playthrough. This measures decision timing before geometry can veto a hit.
using System;
using System.IO;
using System.Text.Json;
using System.Collections.Generic;
using Gladiators;

static class JadeTest {
    static readonly HashSet<string> titles=new HashSet<string>();
    static readonly HashSet<Response> reads=new HashSet<Response>();
    static readonly HashSet<int> marks=new HashSet<int>();
    static int requireSeed;
    static void Check(bool ok,string message){
        if(!ok)throw new InvalidOperationException($"Seed {requireSeed}: {message}");
    }
    static void ReadActor(Combatant p){
        Check(p.hp>=0&&p.guard>=0&&p.guard<=100,"invalid health or guard");
        if(p.responseWeight>0)reads.Add(p.response);
        var a=p.attack;
        if(a!=null){
            Check(a.jadeStroke>0&&a.jadeStroke<=36,"attack lacks its authored mark");
            Check(a.age>=0&&a.age<a.total&&a.hit<a.total,"invalid wound-up, contact or release frame");
            marks.Add(a.jadeStroke);
        }
    }
    static void Main(string[] args){
        var roster=JsonSerializer.Deserialize<Roster>(File.ReadAllText(args[0]),
            new JsonSerializerOptions{IncludeFields=true}).fighters;
        var times=new float[400];
        int viking=0,blocked=0,landed=0,exchanges=0,late=0,early=0;
        for(int seed=0;seed<times.Length;seed++){
            requireSeed=seed;
            // This fixture verifies the archived twelve-score rehearsal.
            Duel Pair()=>new Duel(roster[3],roster[1],seed){simulation=true,rehearsal=true};
            var d=Pair();
            var replay=seed<8?Pair():null;
            int previous=0,seen=0;
            d.OnContact+=h=>{
                Check(h.source.attack!=null,"strike from absent attack");
                var a=h.source.attack;
                Check(a.age>=a.hit&&a.age<=a.hit+2,"outside hit window");
                Check(!h.blocked||h.damage==0,"damage through a held defense");
                if(h.blocked)blocked++;else landed++;
            };
            while(!d.finished&&d.JadeTicks<4800){
                d.Watch();
                Check(d.JadeNumber>=1&&d.JadeNumber<=12,"invalid score");
                Check(d.JadePhase>=0&&d.JadePhase<=1&&d.JadeAccent>=0&&d.JadeAccent<=1,"invalid director cues");
                Check(d.right.x-d.left.x>=.9799f&&Math.Abs(d.Axis)<=40,"lost spacing or reverse crossing");
                if(d.JadeExchange!=previous){
                    Check(d.JadeExchange==previous+1,"skipped exchange");
                    if(previous%12==0)seen=0;
                    int bit=1<<(d.JadeNumber-1);
                    Check((seen&bit)==0,"repeated score before all twelve played");
                    seen|=bit;previous=d.JadeExchange;
                    titles.Add(d.JadeBeat);
                }
                ReadActor(d.left);ReadActor(d.right);
                if(replay!=null){
                    replay.Watch();
                    Check(replay.JadeNumber==d.JadeNumber&&replay.JadeAttacker==d.JadeAttacker&&
                        replay.left.x==d.left.x&&replay.right.x==d.right.x&&
                        replay.left.hp==d.left.hp&&replay.right.hp==d.right.hp&&replay.finished==d.finished,
                        "fixed seed changed during replay");
                }
            }
            Check(d.finished&&d.winner!=0,"no decisive finish");
            times[seed]=d.JadeTicks/60f;
            if(times[seed]<30)early++;
            if(times[seed]>60)late++;
            if(d.winner==1)viking++;
            exchanges+=d.JadeExchange;
        }
        Array.Sort(times);
        Console.WriteLine($"Logic only, {times.Length} seeds. Duration min/median/max {times[0]:F1}/{times[times.Length/2]:F1}/{times[times.Length-1]:F1}s. Under 30s {early}, over 60s {late}.");
        Console.WriteLine($"Viking wins {viking}, Samurai wins {times.Length-viking}. Mean exchanges {(float)exchanges/times.Length:F1}. Defended {blocked}, landed {landed}.");
        Console.WriteLine($"{titles.Count} distinct exchanges, {marks.Count} strike marks, {reads.Count} response types. Eight exact replays.");
        Check(viking>0&&viking<times.Length&&landed>0&&blocked>0,"one-sided outcomes");
        Check(titles.Count==12&&marks.Count==33&&reads.Count==5,"repertoire coverage incomplete");
        Check(early+late==0,"outside 30-60s design window");
        var other=new Duel(roster[1],roster[3],923){simulation=true,rehearsal=true};
        for(int i=0;i<300&&!other.finished;i++)other.Watch();
        Check(other.JadeNumber==0&&other.JadeExchange==0,"pilot leaked to another matchup");
        var live=new Duel(roster[3],roster[1],923){simulation=true};
        bool chose=false;
        for(int i=0;i<1500&&!live.finished;i++){
            live.Watch();
            chose|=live.left.attack?.technique!=null||live.right.attack?.technique!=null;
            Check(live.JadeNumber==0&&live.JadeExchange==0,"authored score leaked into live simulation");
        }
        Check(chose,"live duel never selected a technique");
    }
}
