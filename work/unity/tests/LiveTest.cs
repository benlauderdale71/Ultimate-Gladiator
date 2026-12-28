using System;
using System.Collections.Generic;
using UnityEngine;
namespace Gladiators {
    static class LiveTest {
        static void Check(bool value,string msg){if(!value)throw new Exception(msg);}
        public static void Main(string[] args){
            var roster=JsonUtility.FromJson<Roster>(Resources.Load<TextAsset>("Roster").text);
            var book=Bloodlines.Load(roster);
            if(args.Length==1&&args[0]=="--guide"){
                var entries=new List<object>();
                foreach(int id in book.slots){
                    var f=roster.fighters[id];var moves=new List<object>();
                    for(int i=0;i<CombatBook.Count;i++){
                        var m=CombatBook.Get(f,i);
                        moves.Add(new {input=StrokeBuffer.Label(i),code=StrokeBuffer.Code(i),m.name,m.damage,m.hit,m.recovery,m.range,
                            defense=m.defense.ToString(),kind=m.impact.ToString(),target=m.line==1?"Head":m.line==3?"Legs":"Body",
                            m.lower,m.weapon,m.finish,m.ranged});
                    }
                    var combinations=new List<object>();
                    for(int i=0;i<3;i++){
                        var row=CombatBook.Combination(f,i);
                        combinations.Add(new {row.input,intent=row.Intent,slots=new[]{row.first.slot,row.second.slot,row.last.slot}});
                    }
                    var routes=new List<object>();
                    for(int page=0;page<16;page++)for(int row=0;row<3;row++){
                        var line=CombatBook.Page(f,row,page);
                        routes.Add(new {line.input,intent=line.Intent,slots=new[]{line.first.slot,line.second.slot,line.last.slot}});
                    }
                    entries.Add(new {f.title,f.number,book.entries[f.number-1].origin,f.style,f.specialName,routes,
                        equipment=f.unarmed?"Unarmed":f.prop,distance=f.distance.name,moves,combinations});
                }
                System.IO.File.WriteAllText("Unity/Logs/MoveGuide.json",System.Text.Json.JsonSerializer.Serialize(entries));return;
            }
            var seen=new HashSet<int>();var slots=new HashSet<int>();var guards=new HashSet<GuardKind>();
            int bouts=0,replays=0,single=0,disarms=0,wounds=0,blocks=0,finish=0,stops=0,shots=0,exhausted=0;
            int allHits=0,bleed=0,failed=0,firstDrop=0,firstContact=0;
            int melee=0,firearm=0,unarmed=0,oneMelee=0,oneFirearm=0,oneUnarmed=0;
            var durations=new List<int>();
            int linked=0,closing=0,confirmed=0;
            var comboFighters=new HashSet<int>();
            int lateral=0,quarter=0;float peak=0;
            int preset=Array.IndexOf(args,"--close")>=0?2:Array.IndexOf(args,"--mid")>=0?1:0;
            // --audit uses the fixed release sample. Default and ad hoc
            // runs keep the original seed schedule and produce no report.
            bool audit=Array.IndexOf(args,"--audit")>=0;
            using var evidence=audit?new System.IO.StreamWriter($"Unity/Logs/DuelAudit-{preset}.csv"):null;
            evidence?.WriteLine("First,Second,Seed,Winner,DamageEvents,Ticks,LeftMask,RightMask,LeftStarts,RightStarts,FirstContact,FirstDrop");
            int Run(int a,int b,int seed,bool count,bool report=false){
                var f=roster.fighters[book.slots[a-1]];var g=roster.fighters[book.slots[b-1]];
                var film=new Duel(f,g,seed){simulation=true};
                film.SetFilmDistance(preset);
                Check(Math.Abs((film.right.x-film.left.x)*110-(preset==1?264:preset==2?146:510))<.01,"Wrong start");
                ulong leftMask=0,rightMask=0;
                int leftStarts=0,rightStarts=0;
                int hits=0,history=0,last=-1,loss=0;
                float low=0,high=0,depth=0;
                firstDrop=firstContact=0;
                film.OnContact+=h=>{
                    Check(h.technique!=null,"Old attack in live film");
                    if(firstContact==0)firstContact=film.FilmFrame;
                    Check(!h.blocked||!h.wound,"Bleeding through guard");
                    Check(h.damage>=0&&h.damage<=100,"Damage out of bounds");
                    if(h.disarmed)Check(h.target.disarmed&&!h.target.fighter.unarmed,"Invalid disarm");
                    if(h.disarmed&&firstDrop==0)firstDrop=film.FilmFrame;
                    if(h.wound)Check(!h.blocked&&h.damage>0,"Invalid wound");
                    if(h.damage>0)hits++;
                    last=film.FilmFrame;loss+=h.damage;
                    history=unchecked(history*157+last*71+h.damage*31+h.technique.slot);
                    if(report)Console.WriteLine($"{last} {h.source.fighter.title} {h.move} {h.damage} {h.zone} blocked {h.blocked} wound {h.wound} lost {h.disarmed}");
                    if(!count)return;
                    Check(h.linkBeat==0,"Arcade series bonus in cinema");
                    if(!h.blocked&&h.chain>=3)confirmed++;
                    if(h.blocked)blocks++;
                    if(h.disarmed)disarms++;
                    if(h.wound)wounds++;
                    if(h.technique.finish&&h.finisher)finish++;
                    if(h.ranged)shots++;
                };
                for(int i=0;i<36000&&!film.finished;i++){
                    float hp=film.left.hp+film.right.hp;
                    loss=0;film.Watch();
                    var l=film.footL;var r=film.footR;
                    Check(l.Length<=3.521f&&r.Length<=3.521f&&film.freeze==0,"Outside set or hit stop in film");
                    float expected=(84f+.925f*110*(film.right.x-film.left.x))/197;
                    Check(Math.Abs((r-l).Length-expected)<.001f,"Physical gap diverged from attack range");
                    low=Math.Min(low,film.Axis);high=Math.Max(high,film.Axis);
                    depth=Math.Max(depth,Math.Max(Math.Abs(l.z),Math.Abs(r.z)));
                    history=unchecked(history*31+(int)(l.x*1000)*7+(int)(r.x*1000)*3+(int)(l.z*1000)*5+(int)(r.z*1000));
                    if(hp-film.left.hp-film.right.hp>loss){
                        Check(film.left.bloodLoss>0||film.right.bloodLoss>0,"Unexplained health loss");
                        if(count)bleed++;
                    }
                    void Observe(Combatant p){
                        var m=p.attack?.technique;
                        if(m!=null){
                            Check(!p.disarmed||!m.weapon&&!m.ranged,"Armed after disarm");
                            if(count&&p.attack.age==0){
                                Check(p.attack.linkBeat==0,"Scripted arcade route in cinema");
                                if(p.attack.Chain==2)linked++;
                                if(p.attack.Chain>=3){closing++;comboFighters.Add(p.fighter.number);}
                                if(p==film.left){leftMask|=1UL<<m.slot;leftStarts++;}
                                else{rightMask|=1UL<<m.slot;rightStarts++;}
                                seen.Add(p.fighter.number*100+m.slot);slots.Add(m.slot);}
                        }
                        if(count&&p.LastDefense!=GuardKind.None)guards.Add(p.LastDefense);
                        Check(p.hp>=0&&p.hp<=100&&float.IsFinite(p.x)&&p.buttons.Count==0,"Invalid state");
                    }
                    Observe(film.left);Observe(film.right);
                }
                if(!film.finished){
                    if(failed++<8)Console.WriteLine($"STALLED {a}/{b} seed {seed} hp {film.left.hp} {film.right.hp} gap {(film.right.x-film.left.x)*110}");
                }
                if(count){
                    if(depth>.25f)lateral++;
                    if(high-low>=90)quarter++;
                    peak=Math.Max(peak,high-low);
                    evidence?.WriteLine($"{a},{b},{seed},{film.winner},{hits},{film.FilmFrame},{leftMask},{rightMask},{leftStarts},{rightStarts},{firstContact},{firstDrop}");
                    bouts++;allHits+=hits;durations.Add(film.FilmFrame);
                    if(hits==1)single++;
                    if(f.unarmed&&g.unarmed){unarmed++;if(hits==1)oneUnarmed++;}
                    else if(f.distance.kind=="bullet"||g.distance.kind=="bullet"){firearm++;if(hits==1)oneFirearm++;}
                    else{melee++;if(hits==1)oneMelee++;}
                    if(last!=film.FilmFrame)exhausted++;
                    if(film.winner==0)stops++;
                }
                if(report)Console.WriteLine($"End {film.FilmFrame} winner {film.winner}");
                return unchecked(history*1537+film.winner*2+film.FilmFrame*3);
            }
            if(!audit&&args.Length==3){
                int x=int.Parse(args[0]),y=int.Parse(args[1]),request=int.Parse(args[2]);
                if(request>=0){Run(x,y,request,false,true);return;}
                for(int t=1;t<=-request;t++){
                    Run(x,y,t,false);
                    if(firstDrop>0&&firstDrop==firstContact){Console.WriteLine($"Seed {t}");Run(x,y,t,false,true);return;}
                }
                return;
            }
            bool mirrored=Array.IndexOf(args,"--mirrored")>=0;
            for(int a=2;a<=114;a++)for(int b=1;b<a;b++){
                int seed=audit?936091+119*a+b:111*a+b;
                int digest=Run(a,b,seed,true);
                if(mirrored){
                    int reverse=Run(b,a,seed,true);
                    if(b==1){Check(reverse==Run(b,a,seed,false),"Reverse replay diverged");replays++;}
                }
                if(b==1){Check(digest==Run(a,b,seed,false),"Replay diverged");replays++;}
            }
            durations.Sort();
            Console.WriteLine($"{lateral} bouts moved at least 25 cm off line, {quarter} turned through at least 90 degrees, maximum arc {peak:F1} degrees.");
            Console.WriteLine($"{linked} second actions, {closing} third or later actions by {comboFighters.Count} fighters and {confirmed} third or later hits.");
            Check(linked>0&&closing>0&&confirmed>0,"No adaptive follow-through in simulation");
            Console.WriteLine($"{bouts} pairs, {replays} matched replays, {failed} stalls, {stops} draws, {single} one-damage-event, {allHits} damaging contacts. Median {durations[bouts/2]} ticks, max {durations[bouts-1]}");
            Console.WriteLine($"{seen.Count} distinct fighter actions started, {slots.Count} command slots, {guards.Count} defenses, {blocks} blocks, {shots} ranged contacts, {wounds} wounds, {bleed} loss ticks, {exhausted} later stops, {disarms} disarms, {finish} finishing holds.");
            Console.WriteLine($"Single damaging contact by equipment: unarmed {oneUnarmed}/{unarmed}, firearms {oneFirearm}/{firearm}, remaining {oneMelee}/{melee}.");
            Check(failed==0&&slots.Count==56&&disarms>0&&wounds>0&&guards.Count==7&&bleed>0&&single*500<=bouts,"Simulation coverage incomplete");
            Run(49,17,42,false,true);
        }
    }
}
