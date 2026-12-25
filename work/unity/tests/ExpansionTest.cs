// Headless roster test. Compile with the actual game logic. The adapters below
// only supply JSON, resource reads and scalar math. No Unity rendering is tested.
using System;
using System.IO;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace UnityEngine {
    internal static class Mathf {
        public static int Clamp(int x,int lo,int hi)=>Math.Clamp(x,lo,hi);
        public static float Clamp(float x,float lo,float hi)=>Math.Clamp(x,lo,hi);
        public static int RoundToInt(float x)=>(int)Math.Round(x);
    }
    internal class TextAsset { public string text; public static implicit operator bool(TextAsset a)=>a!=null; }
    internal static class Resources {
        public static T Load<T>(string path) where T:TextAsset,new()=>new T{text=File.ReadAllText("Unity/Assets/Resources/"+path+".json")};
    }
    internal static class JsonUtility {
        static readonly JsonSerializerOptions options=new JsonSerializerOptions{ IncludeFields=true,IgnoreReadOnlyProperties=false,DefaultIgnoreCondition=JsonIgnoreCondition.WhenWritingNull };
        public static T FromJson<T>(string json)=>JsonSerializer.Deserialize<T>(json,options);
        public static string ToJson<T>(T x)=>JsonSerializer.Serialize(x,options);
    }
}
namespace Gladiators {
    using UnityEngine;
    public sealed partial class BattleArena {
        class Chronicle {
            public int id=-1;
            public string title="",period="",reference="",additional="";
            public Chapter[] chapters;
        }
        class Chapter {public string title="",section="",body="",notes="";}
        Roster roster;
        static void Require(bool result,string reason){if(!result)throw new Exception(reason);}
        public static void Main(){new BattleArena().Run();}
        sealed class Motion {
            public char last;
            public int streak,lastLine=-1;
            public Response response;
            public Passage passage;
            public int openingFrame=-1,responded=-1000;
            public Attack read;
        }
        void Run(){
            roster=JsonUtility.FromJson<Roster>(Resources.Load<TextAsset>("Roster").text);
            book=Bloodlines.Load(roster);
            var profiles=new List<object>();
            var all=roster.fighters;
            var names=new HashSet<string>();
            var visited=new HashSet<int>();
            for(sheet=0;sheet<Bloodlines.Pages.Length;sheet++)for(int tile=0;tile<PageSize;tile++){
                var slot=At(tile);var pub=all[slot].number;
                Require(visited.Add(slot)&&Bloodlines.Page(pub)==sheet,"Menu index "+pub);
                Require((sheet==9)==(pub>=103||pub>=31&&pub<=33),"Nations "+pub);
                Require(Relative(slot,1)==book.slots[Bloodlines.Publication(visited.Count%all.Length)-1],"Order "+pub);
            }
            Require(visited.Count==all.Length,"Coverage");
            // Preserve the original choreography and key bindings as a regression fixture. See LiveTest and CommandTest for current play.
            int pages=0,inputs=0,pairs=0;
            int feints=0,slips=0,guards=0,returns=0,links=0,ranged=0,entries=0,shots=0;
            int armed=0,weapon=0,kicks=0,events=0;
            var durations=new List<int>();
            int verifiedReplays=0;
            int repeated=0,attacks=0,longest=0,sameLine=0,travelBouts=0,still=0,moving=0,observed=0;
            var lines=new int[4];
            var phrases=new int[Enum.GetNames(typeof(Passage)).Length];
            var replies=new int[Enum.GetNames(typeof(Response)).Length];
            var repertoire=new HashSet<Passage>[all.Length];
            for(int i=0;i<repertoire.Length;i++)repertoire[i]=new HashSet<Passage>();
            int answered=0,fooled=0,returnsFromDefense=0,linkedPlans=0,checks=0;
            int close=0,shifting=0,duringStrike=0,stepping=0;
            double travel=0;
            void Count(Combatant p,Combatant o,Motion history,int frame,float offer){
                Require(p.responseWeight>=0&&p.responseWeight<=1,"Invalid reaction envelope");
                if(p.response!=Response.None){
                    Require(p.responseSide==1||p.responseSide==-1,"Missing response side");
                    if(p.response!=history.response){
                        replies[(int)p.response]++;
                        history.responded=frame;history.read=null;
                        if(o.attack!=null&&o.attack.age>0&&!o.attack.ranged){
                            answered++;history.read=o.attack;
                        }else if(o.attack==null&&Math.Abs(offer)>.2f)fooled++;
                    }
                }else Require(p.responseWeight==0,"Reaction without movement cue");
                history.response=p.response;
                if(p.attack==null||p.attack.age!=0)return;
                var a=p.attack;
                if(p.response==Response.Jam&&a.riposte&&p.responseWeight>0)checks++;
                Require((a.passage==Passage.None)==a.ranged,"Missing melee choreography");
                if(!a.ranged){
                    repertoire[p.fighter.id].Add(a.passage);
                    phrases[(int)a.passage]++;
                    if(a.Chain>1){
                        Require(history.passage==a.passage&&frame>history.openingFrame,"Lost choreography between linked strikes");
                        linkedPlans++;
                    }else history.openingFrame=frame;
                    history.passage=a.passage;
                    if(a.riposte&&frame-history.responded<42&&history.read!=null)
                        returnsFromDefense++;
                }
                attacks++;
                if(a.key==history.last){
                    repeated++;
                    history.streak++;
                }else history.streak=1;
                if(a.line>=0){
                    Require(a.key=='d'&&!p.fighter.unarmed&&!a.ranged&&a.line<4,"Invalid weapon line");
                    if(a.line==history.lastLine)sameLine++;
                    history.lastLine=a.line;
                    lines[a.line]++;
                }
                longest=Math.Max(longest,history.streak);
                history.last=a.key;
                if(a.riposte)returns++;
                if(a.ranged)shots++;
                if(a.key=='e'&&p.fighter.unarmed)entries++;
                if(!p.fighter.unarmed&&!a.ranged){
                    armed++;
                    if(a.key=='d')weapon++;
                    if(a.key=='s'&&(p.fighter.moves[1]=="Kick"||p.fighter.moves[1]=="Boot"))kicks++;
                }
            }
            Require(all.Length==114,"Index");
            for(int i=0;i<all.Length;i++){
                var f=all[book.slots[i]];
                Require(f.number==i+1&&Relative(Relative(f.id,-1),1)==f.id&&!f.ranged&&f.prop!="Bow","Slot "+i);
                var story=ReadAccount(f.id);
                Require(story.id==f.id&&story.title==f.title&&names.Add(f.title)&&story.chapters.Length==(f.id<20?24:i>=102||i>=30&&i<33?18:10),f.title);
                foreach(var ch in story.chapters){
                    Require(ch.title.Length>=3&&ch.section.Length>4&&ch.body.Length>=(f.id<20?195:70)&&ch.notes.Length>12,f.title+" "+ch.title);
                    pages++;
                }
                profiles.Add(new {story,group=Bloodlines.Pages[Bloodlines.Page(f.number)],origin=book.entries[i].origin,
                    stats=f.stats,style=f.style,weapon=f.prop,trait=f.trait,skill=f.specialName});
                foreach(char key in "asdef"){
                    var game=new Duel(f,all[Relative(f.id,1)],42);
                    game.left.x=-.55f;game.right.x=.55f;game.left.energy=100;
                    var press=new InputFrame{authoredReplay=true,a=key=='a',s=key=='s',d=key=='d',e=key=='e',f=key=='f'};
                    float damage=0;
                    for(int j=0;j<100;j++){
                        game.Step(j==0?press:default,default);
                        Require(game.left.response==Response.None&&game.right.response==Response.None&&
                            (game.left.attack==null||game.left.attack.passage==Passage.None),"Film state leaked into Arcade");
                        damage=Math.Max(damage,100-game.right.hp);
                        Require(!f.unarmed||game.left.projectile==null,f.title+" projectile");
                    }
                    Require(damage>0,"No contact "+f.title+" "+key);inputs++;
                }
                for(int j=0;j<i;j++){
                    var film=new Duel(f,all[book.slots[j]],i*103+j){simulation=true,rehearsal=true};
                    film.left.x=-255/110f;film.right.x=255/110f;
                    var leftMoves=new Motion();var rightMoves=new Motion();
                    bool sawFake=false,sawSlip=false;
                    int pause=0,leftLoss=0,rightLoss=0;
                    float minGap=6,maxGap=0;
                    film.OnContact+=h=>{
                        events++;
                        if(h.target==film.left)leftLoss+=h.damage;else rightLoss+=h.damage;
                        // A simultaneous hit can cancel the attack whose contact was already queued.
                        var hit=h.source.attack;
                        if(!h.ranged&&hit!=null){
                            Require(hit.struck==0&&hit.age>=hit.hit&&hit.age<=hit.hit+2,"Outside contact beat");
                            Require((film.right.x-film.left.x)*110<=hit.range+.001f,"Outside live reach");
                            if(hit.line>=0)Require(h.zone==(hit.line==1?"HEAD":hit.line==3?"LEGS":"TORSO"),"Weapon target mismatch");
                        }
                        if(h.chain>1)links++;
                        if(h.blocked)guards++;
                        if(h.ranged)ranged++;
                        Require(!h.ranged||!h.source.fighter.unarmed,"Unarmed projectile "+h.source.fighter.title);
                        Require(h.damage>=0&&h.target.hp>=0&&h.target.hp<=100,"Health invariant");
                    };
                    // Replay one pairing for each fighter with its original seed.
                    var replay=j==0?new Duel(f,all[book.slots[j]],i*103+j){simulation=true,rehearsal=true}:null;
                    if(replay!=null){replay.left.x=film.left.x;replay.right.x=film.right.x;}
                    for(int frame=0;frame<36000&&!film.finished;frame++){
                        float leftHp=film.left.hp,rightHp=film.right.hp;
                        leftLoss=rightLoss=0;
                        film.Watch();
                        var l=film.left;var r=film.right;
                        Require(l.hp==Math.Max(0,leftHp-leftLoss)&&r.hp==Math.Max(0,rightHp-rightLoss),"Damage outside contact");
                        Require(l.y==0&&r.y==0&&r.x-l.x>=.979f&&r.x-l.x<=6.01f,"Footing invariant");
                        Require(film.freeze==0&&l.buttons.Count==0&&r.buttons.Count==0,"Arcade state leaked into movie");
                        Require(Math.Abs(film.Axis)<=40&&Math.Abs(film.Pivot(l))<=1&&Math.Abs(film.Pivot(r))<=1,"Pivot limits");
                        sawFake|=Math.Abs(film.Feint(l))>.5f||Math.Abs(film.Feint(r))>.5f;
                        sawSlip|=film.Slip(l)>.5f||film.Slip(r)>.5f;
                        Count(l,r,leftMoves,frame,film.Feint(r));Count(r,l,rightMoves,frame,film.Feint(l));
                        // Exclude walk-in. Track actual position changes, independent of camera or animation.
                        if(film.LastContact>=0){
                            observed++;
                            float dx=Math.Abs(l.x-l.initialX)+Math.Abs(r.x-r.initialX);
                            travel+=dx;
                            if(r.x-l.x<1.9f){
                                close++;
                                if(dx>.009f)shifting++;
                            }
                            if(l.attack!=null&&!l.attack.ranged){
                                duringStrike++;
                                if(Math.Abs(l.x-l.initialX)>.006f)stepping++;
                            }
                            if(r.attack!=null&&!r.attack.ranged){
                                duringStrike++;
                                if(Math.Abs(r.x-r.initialX)>.006f)stepping++;
                            }
                            if(dx>.003f){moving++;pause=0;}
                            else still=Math.Max(still,++pause);
                            minGap=Math.Min(minGap,r.x-l.x);maxGap=Math.Max(maxGap,r.x-l.x);
                        }
                        if(replay!=null){
                            replay.Watch();
                            Require(replay.left.hp==l.hp&&replay.right.hp==r.hp&&replay.left.x==l.x&&replay.right.x==r.x&&
                                replay.left.attack?.key==l.attack?.key&&replay.right.attack?.key==r.attack?.key&&
                                replay.left.attack?.line==l.attack?.line&&replay.right.attack?.line==r.attack?.line&&
                                replay.left.attack?.passage==l.attack?.passage&&replay.right.attack?.passage==r.attack?.passage&&
                                replay.left.response==l.response&&replay.right.response==r.response&&
                                replay.left.responseWeight==l.responseWeight&&replay.right.responseWeight==r.responseWeight&&
                                replay.Axis==film.Axis&&replay.winner==film.winner&&replay.finished==film.finished,"Replay diverged");
                        }
                    }
                    if(replay!=null)verifiedReplays++;
                    if(sawFake)feints++;
                    if(sawSlip)slips++;
                    if(maxGap-minGap>.8f)travelBouts++;
                    durations.Add(film.FilmFrame);
                    Require(film.finished&&film.LastContact==film.FilmFrame&&(film.left.hp==0||film.right.hp==0),"Simulation "+i+"/"+j);
                    var game=new Duel(f,all[book.slots[j]],i*103+j);
                    for(int tick=0;tick<6500&&!game.finished;tick++){
                        var p=game.left;
                        float gap=(game.right.x-p.x)*110;
                        bool act=p.attack==null&&p.stun==0;
                        game.Step(new InputFrame{right=gap>142,d=act&&gap<=p.fighter.normals.d.range,
                            a=act&&gap<143&&tick%4==0,dash=gap>320&&tick%39==0});
                    }
                    Require(game.finished&&game.left.hp>=0&&game.right.hp>=0,"Round "+i+"/"+j);pairs++;
                }
            }
            durations.Sort();
            Console.WriteLine("Simulation replays {0}, median {1:F1}s, p95 {2:F1}s, maximum {3:F1}s",verifiedReplays,
                durations[pairs/2]/60f,durations[pairs*95/100]/60f,durations[pairs-1]/60f);
            Console.WriteLine("Bouts with feints {0}, evasions {1}. Contacts {2}, guards {3}, chained {4}, ranged {5}/{6}",
                feints,slips,events,guards,links,ranged,shots);
            Console.WriteLine("Counters {0}, unarmed entries {1}, armed melee {2}, weapon strikes {3}, kicks {4}",
                returns,entries,armed,weapon,kicks);
            Console.WriteLine("Consecutive repeats {0}/{1} ({2:P1}), longest run {3}, same weapon line {4}, line counts {5}",
                repeated,attacks,repeated/(double)attacks,longest,sameLine,string.Join("/",lines));
            Console.WriteLine("After first contact, moving {0:P1}, longest pause {1} ticks, combined travel {2:F2} units/bout, range change >0.8 in {3}/{4}",
                moving/(double)observed,still,travel/pairs,travelBouts,pairs);
            Console.WriteLine("Movement within 1.9 units {0:P1}, individual melee attack frames with steps {1:P1}",
                shifting/(double)close,stepping/(double)duringStrike);
            Console.WriteLine("Entry plans {0}. Paired reactions {1}. Reads {2}, false openings {3}, counters following defense {4}, linked plans {5}, covered checks {6}",
                string.Join("/",phrases),string.Join("/",replies),answered,fooled,returnsFromDefense,linkedPlans,checks);
            for(int i=1;i<phrases.Length;i++)Require(phrases[i]>0,"Missing entry "+(Passage)i);
            for(int i=1;i<replies.Length;i++)Require(replies[i]>0,"Missing defense "+(Response)i);
            Require(checks>0&&answered>pairs&&fooled>0&&returnsFromDefense>pairs&&linkedPlans>pairs,"Missing paired exchanges");
            for(int i=0;i<repertoire.Length;i++)Require(repertoire[i].Count>=2,"Single tactic for "+all[i].title);
            Require(longest<=2&&repeated*5<attacks&&sameLine==0,"Repetitive exchange");
            Require(Array.TrueForAll(lines,n=>n>weapon/10)&&lines[0]+lines[1]+lines[2]+lines[3]==weapon,"Missing weapon line");
            Require(shifting*4>close*3&&stepping*2>duringStrike&&travelBouts*100>pairs*95,"Stationary exchanges");
            Require(feints>0&&slips>0&&guards>0&&links>0&&ranged>0&&returns>0&&entries>0,"Missing action class");
            Require(weapon>kicks,"Generic kicks displace primary weapons");
            File.WriteAllText("Unity/Logs/RosterGuide.json",JsonUtility.ToJson(profiles));
            Console.WriteLine("Roster {0}, chapters {1}, attack contacts {2}, rounds completed {3}",names.Count,pages,inputs,pairs);
            // Check replay selection independently of the majority winner.
            foreach(int[] pair in new[]{new[]{51,49},new[]{13,17},new[]{71,74}}){
                var a=all[book.slots[pair[0]-1]];var b=all[book.slots[pair[1]-1]];
                var study=new MatchTrials(a,b);
                var trialTime=new int[MatchTrials.Samples/2];
                Require(study.wins+study.losses+study.draws==MatchTrials.Samples,"Trial total");
                for(int t=0;t<trialTime.Length;t++){
                    int outcome=MatchTrials.Play(a,b,MatchTrials.Seed(a.number,b.number,t),out trialTime[t],out _);
                    Require(study.results[2*t]==(outcome>0?'a':outcome<0?'b':'d'),"Trial replay");
                }
                Array.Sort(trialTime);
                MatchTrials.Play(a,b,study.replaySeed,out int length,out _);
                Require(length==trialTime[trialTime.Length/2],"Replay duration is not the median");
            }
            Console.WriteLine("Three paired Arcade samples and 96 oriented replay outcomes verified.");
            if(Environment.GetEnvironmentVariable("FIELD_TRIALS")!="1")return;
            const int repeats=MatchTrials.Samples; int rounds=0;
            var trials=new string[pairs];
            System.Threading.Tasks.Parallel.For(1,all.Length,new System.Threading.Tasks.ParallelOptions{MaxDegreeOfParallelism=4},i=>{
                for(int j=0;j<i;j++){
                    int index=i*(i-1)/2+j;
                    var first=all[book.slots[i]];var second=all[book.slots[j]];
                    var study=new MatchTrials(first,second);
                    trials[index]=study.results;
                    System.Threading.Interlocked.Add(ref rounds,study.rounds);
                    int replay=MatchTrials.Play(first,second,study.replaySeed,out int time,out int count);
                    int seedIndex=(study.replaySeed-MatchTrials.Seed(first.number,second.number,0))/16;
                    Require(study.results[seedIndex*2]==(replay==1?'a':replay==-1?'b':'d'),"Replay outcome "+index);
                    if(j==0){
                        var reversed=new MatchTrials(second,first);
                        Require(reversed.wins==study.losses&&reversed.losses==study.wins,"Reverse mismatch "+index);
                    }
                }
            });
            File.WriteAllText("Unity/Logs/FieldTrials.json",JsonUtility.ToJson(trials));
            Console.WriteLine("Computer trials completed {0}, {1} rounds, matched seeds and reversed sides",pairs*repeats,rounds);
        }
    }
}


