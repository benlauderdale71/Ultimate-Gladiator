using System;
using UnityEngine;
namespace Gladiators
{
    // Compile the harness into Duel's partial class to exercise the actual
    // collector and adjudicator, without adding a production debug switch.
    public sealed partial class Duel {
        internal static void VerifyTrades(Fighter a,Fighter b,Action<bool,string> require){
            CombatMove Find(Fighter f,ImpactKind kind){
                for(int slot=0;slot<CombatBook.Count;slot++){
                    var m=CombatBook.Get(f,slot);
                    if(m.impact==kind&&!m.ranged)return m;
                }
                throw new Exception("Missing test technique "+kind+" / "+f.title);
            }
            var blade=Find(a,ImpactKind.Cut);
            var reply=Find(b,ImpactKind.Cut);
            int trades=0,mutual=0;
            for(int mode=0;mode<2;mode++)for(int seed=0;seed<256;seed++){
                bool film=mode==1;
                float health=seed%3==0?1:100;
                string reference=null;
                for(int mirror=0;mirror<2;mirror++)for(int reverse=0;reverse<2;reverse++){
                    Duel d=mirror==0?new Duel(a,b,seed):new Duel(b,a,seed);
                    d.simulation=film;
                    d.left.x=-.51f;d.right.x=.51f;
                    var x=mirror==0?d.left:d.right;
                    var y=mirror==0?d.right:d.left;
                    x.hp=y.hp=health;
                    BeginCommand(x,blade);BeginCommand(y,reply);
                    x.attack.age=x.attack.hit;y.attack.age=y.attack.hit;
                    d.Collect(x,y);d.Collect(y,x);
                    require(d.contacts.Count==2,"Trade contact collection");
                    if(reverse==1)d.contacts.Reverse();
                    int events=0;string read="";
                    d.OnContact+=h=>{
                        require(x.hp<health&&y.hp<health,"Event escaped before trade committed");
                        events++;read+=h.source.fighter.number+"/"+h.damage+"/"+h.zone+"/"+h.wound+" ";
                    };
                    d.ResolveContacts(2,film,false);
                    require(events==2,"Dropped trade");
                    read+=$"{x.hp},{y.hp},{x.stun},{y.stun},{x.armor},{y.armor},{x.bloodLoss},{y.bloodLoss},{x.hits},{y.hits}";
                    if(reference==null)reference=read;
                    require(read==reference,"Enumeration or side changed trade "+seed);
                    if(health==1){
                        require(x.hp==0&&y.hp==0,"Lost simultaneous knockout");mutual++;
                    }
                    trades++;
                }
            }
            var shotDuel=new Duel(a,b,47);
            var p=shotDuel.left;var o=shotDuel.right;
            p.x=p.initialX=-1;o.x=o.initialX=0;
            p.shots.Add(new Projectile{attack=new Attack{ranged=true,range=400},
                x=-.6f,y=1.45f,startY=1.45f,direction=1,speed=140,kind="bullet"});
            shotDuel.Collect(p,o);
            require(shotDuel.contacts.Count==1&&p.shots.Count==0,"Fast projectile crossed both edges");
            Console.WriteLine($"{trades} simultaneous trade variants, {mutual} mutual knockouts, both modes and reversed side/order.");
        }
    }
    // Replays device-independent key edges through Duel.Step. Expected commands
    // are written independently from StrokeBuffer so a changed mapping fails.
    static class CommandTest
    {
        static readonly string[] Prefix={"","DI","DO","ID","OD","OI","IO","II","OO","DD","a","s","d","f"};
        const string Buttons="asdf";
        static int checks,errors,executed,releases,links,whiffs;
        static void Require(bool good,string why)
        {
            checks++;
            if(!good&&errors++<24)Console.WriteLine(why);
        }
        static InputFrame Input(char key,bool leftSide,bool edge=true)
        {
            var frame=new InputFrame();
            if(key=='D'){frame.guard=true;frame.downPress=edge;}
            if(key=='I'||key=='O'){
                frame.right=(key=='I')==leftSide;frame.left=!frame.right;
                frame.leftPress=frame.left&&edge;frame.rightPress=frame.right&&edge;
            }
            frame.a=key=='a';frame.s=key=='s';frame.d=key=='d';frame.f=key=='f';
            frame.e=key=='e';frame.q=key=='q';
            return frame;
        }
        static void Frame(Duel duel,bool leftSide,InputFrame input)
        {
            if(leftSide)duel.Step(input,default);
            else duel.Step(default,input);
        }
        static Duel Pair(Fighter actor,Fighter other,bool leftSide,bool close)
        {
            var battle=leftSide?new Duel(actor,other,29):new Duel(other,actor,29);
            battle.left.x=close?-.50f:-2.3f;
            battle.right.x=-battle.left.x;
            return battle;
        }
        static void Run(Fighter f,Fighter foe,int slot,bool leftSide,bool close)
        {
            var duel=Pair(f,foe,leftSide,close);
            var p=leftSide?duel.left:duel.right;
            var wanted=CombatBook.Get(f,slot);
            string tag=f.number+" / "+slot+" "+(leftSide?"left ":"right ")+(close?"close ":"far ");
            string sequence=Prefix[slot/4];
            for(int k=0;k<sequence.Length;k++){
                char key=sequence[k];
                Frame(duel,leftSide,Input(key,leftSide,close));
                if(sequence.Length==1)
                    Require(p.attack?.technique==CombatBook.Get(f,Buttons.IndexOf(key)),tag+"first button");
                if(!close||k==0)Frame(duel,leftSide,default);
            }
            InputFrame attack=Input(Buttons[slot%4],leftSide);
            // Exercise both release into attack and holding the last arrow.
            if(close&&sequence.EndsWith("D"))attack.guard=true;
            if(close&&sequence.EndsWith("I")){attack.left=!leftSide;attack.right=leftSide;}
            if(close&&sequence.EndsWith("O")){attack.right=!leftSide;attack.left=leftSide;}
            Frame(duel,leftSide,attack);
            bool started=false,hitFrame=false,launched=false;
            for(int i=0;i<150&&!duel.finished;i++){
                var a=p.attack;
                if(a?.technique==wanted){
                    if(!started){
                        executed++;
                        if(sequence.Length==1)links++;
                        started=true;
                        Require(a.move.damage==wanted.damage&&a.range==wanted.range&&a.hit==wanted.hit&&
                            a.total==wanted.hit+wanted.recovery&&a.line==wanted.line&&a.ranged==wanted.ranged,
                            tag+"bad physics parameters");
                    }
                    if(a.age==a.hit)hitFrame=true;
                }
                if(p.projectile!=null&&p.projectile.attack.technique==wanted)launched=true;
                if(started&&p.attack==null&&p.buttons.Count==0&&p.shots.Count==0)break;
                Frame(duel,leftSide,default);
            }
            Require(started&&hitFrame,tag+"move failed to reach contact tick. Last slot "+p.LastMove);
            Require(!duel.finished&&p.attack==null&&p.buttons.Count==0&&p.shots.Count==0,tag+"stuck in recovery");
            Require(p.LastMove==slot,tag+"unexpected follow-up "+p.LastMove);
            if(wanted.ranged&&!close){
                Require(launched,tag+"projectile missing");
                releases++;
            }
            if(!wanted.ranged&&!close){
                Require(duel.left.hp==100&&duel.right.hp==100,tag+"out of range damage");
                whiffs++;
            }
        }
        static int linkedSeries,brokenSeries,landedSeries;
        static void RunSeries(Fighter f,Fighter foe,int index,bool leftSide,int situation)
        {
            var line=CombatBook.Combination(f,index);
            var duel=Pair(f,foe,leftSide,situation!=1);
            var actor=leftSide?duel.left:duel.right;
            var target=leftSide?duel.right:duel.left;
            int mask=0,hits=0;float fallPeak=0;
            var tag=f.number+" "+line.input+" "+situation+" "+leftSide;
            duel.OnContact+=h=>{
                if(h.source!=actor||h.blocked)return;
                Require(h.technique==line.At(hits),tag+" contact order");
                Require(h.chain==hits+1,tag+" contact count");
                if(hits==2)Require(h.finisher,tag+" missing finisher event");
                hits++;
            };
            for(int tick=0;tick<170&&!duel.finished;tick++){
                var input=tick<=6&&tick%3==0?Input(Buttons[line.At(tick/3).slot%4],leftSide):default;
                var block=new InputFrame{guard=situation==2};
                if(leftSide)duel.Step(input,block);else duel.Step(block,input);
                if(target.Down){
                    Require(target.clip==11&&target.phase>=0&&target.phase<=1,tag+" invalid fall pose");
                    fallPeak=Math.Max(fallPeak,target.phase);
                }
                if(actor.attack!=null&&actor.attack.age==0){
                    int beat=actor.attack.linkBeat;
                    if(situation==0){
                        var a=actor.attack;
                        Require(a.technique==line.At(beat),tag+" wrong beat "+beat);
                        Require(a.Chain==1&&a.path=="",tag+" triggered legacy route");
                        Require(a.BlendStartup==(beat>0?a.hit:0),tag+" blend duration");
                        Require(a.PreviousClip==(beat>0?line.clips[beat-1]:'\0'),tag+" wrong outgoing clip");
                    }
                    mask|=1<<beat;
                }
            }
            Require(actor.buttons.Count==0&&actor.attack==null,tag+" stranded input");
            if(situation==0){
                Require(mask==7,tag+" missing continuation "+mask+" hits="+hits);
                Require(hits==3,tag+" did not reach stationary opponent, hits="+hits);
                if(mask==7)linkedSeries++;
                if(hits==3)landedSeries++;
                bool down=line.last.impact==ImpactKind.Throw||line.last.impact==ImpactKind.Sweep;
                if(down){
                    Require(fallPeak>.85f&&!target.Down&&target.clip!=11&&target.stun==0,tag+" fall and recovery");
                    Frame(duel,!leftSide,Input('a',!leftSide));
                    Require(target.attack?.technique==CombatBook.Get(foe,0),tag+" could not act on recovery");
                }else Require(fallPeak==0,tag+" false takedown");
            }
            else {
                Require((mask&4)==0,tag+" closing stroke after miss or block");
                Require(hits==0&&fallPeak==0,tag+" unexpected hit or takedown");
                brokenSeries++;
            }
        }
        static void Fallbacks(Fighter f,Fighter other){
            for(int slot=0;slot<CombatBook.Count;slot++){
                var duel=Pair(f,other,true,true);
                var p=duel.left;
                p.disarmed=true;
                var wanted=CombatBook.Disarmed(f,slot);
                Duel.QueueCommand(p,CombatBook.Get(f,slot));
                duel.Step(default,default);
                Require(p.attack?.technique==wanted&&!wanted.weapon&&!wanted.ranged,f.number+" disarmed command "+slot);
            }
            var match=Pair(f,other,true,true);
            match.left.disarmed=true;
            match.left.energy=100;
            match.Step(new InputFrame{e=true,q=true},default);
            Require(match.left.attack==null&&match.left.energy==100,"Disarmed fighter kept equipment");
        }
        static int cpuFollow,cpuFinish,cpuCloseHit;
        static void ArcadePair(Fighter actor,Fighter other)
        {
            var duel=Pair(actor,other,true,true);
            duel.OnContact+=h=>{
                if(h.linkBeat==1)cpuFollow++;
                if(h.linkBeat==2){
                    cpuFinish++;
                    if(!h.blocked&&!h.armored)cpuCloseHit++;
                    Require(h.chain==3&&h.finisher,"Missing arcade closing stroke event");
                }
            };
            for(int tick=0;tick<1800&&!duel.finished;tick++)duel.Spectate();
        }
        static void Boundaries(Fighter f,Fighter other,bool leftSide)
        {
            var duel=Pair(f,other,leftSide,false);
            var actor=leftSide?duel.left:duel.right;
            Frame(duel,leftSide,Input('I',leftSide));
            for(int i=0;i<6;i++)Frame(duel,leftSide,Input('I',leftSide,false));
            Frame(duel,leftSide,Input('s',leftSide));
            Require(actor.LastMove==1,"A held direction was interpreted as two taps.");
            duel=Pair(f,other,leftSide,false);actor=leftSide?duel.left:duel.right;
            Frame(duel,leftSide,Input('D',leftSide));
            Frame(duel,leftSide,Input('I',leftSide));
            for(int i=0;i<16;i++)Frame(duel,leftSide,default);
            Frame(duel,leftSide,Input('a',leftSide));
            Require(actor.LastMove==0,"Expired direction prefix");
            duel=Pair(f,other,leftSide,false);actor=leftSide?duel.left:duel.right;
            actor.energy=100;
            Frame(duel,leftSide,Input('f',leftSide));
            Require(actor.energy==100&&actor.attack?.technique==CombatBook.Get(f,3),"F spent the special meter");
            duel=Pair(f,other,leftSide,false);actor=leftSide?duel.left:duel.right;
            actor.energy=100;
            Frame(duel,leftSide,Input('q',leftSide));
            Require(actor.energy==0&&actor.attack?.special==f.special,"Q did not start a special");
            duel=Pair(f,other,leftSide,false);actor=leftSide?duel.left:duel.right;
            Frame(duel,leftSide,Input('e',leftSide));
            Require(actor.attack?.move==f.distance&&actor.attack.ranged==!f.unarmed,"E fallback");
        }
        static void InputAndWear(Fighter f,Fighter other){
            foreach(string route in new[]{"sas","aas","daf"}){
                int mask=0;
                foreach(char c in route)mask|=1<<Buttons.IndexOf(c);
                foreach(bool singleFrame in new[]{true,false}){
                    var d=Pair(f,other,true,true);
                    var frame=new InputFrame();
                    if(singleFrame)frame.Capture(route.ToUpperInvariant(),mask,1);
                    else foreach(char c in route)frame.Capture(c.ToString(),1<<Buttons.IndexOf(c),1+.001*frame.pressCount);
                    frame.Capture("f",0,1.01);
                    Require(frame.pressCount==3&&frame.firstPressTime==1,"Missing ordered edges "+route);
                    Duel.Buffer(d.left,frame);
                    Require(d.left.buttons.Count==3&&d.left.buttons[2].closing!=null&&
                        d.left.buttons[2].closing.input.Replace(" ","").Replace(">","").ToLowerInvariant()==route,
                        "Incorrect sequence "+route);
                }
            }
            var keys=new InputFrame();
            keys.Capture("aebd",1|4|16,1);
            var game=Pair(f,other,true,true);
            var p=game.left;
            Duel.Buffer(p,keys);
            Require(p.buttons.Count==3&&p.buttons[1].key=='e'&&p.buttons[2].command.slot==2,"Range interrupts prefix");
            keys.Capture("as",3,2);
            Require(keys.pressCount==4,"Command buffer overflow");
            p.Wear("HEAD",85,true);p.Wear("ARMS",8,true);
            Require(p.Condition("HEAD")==15&&p.Condition("ARMS")==92&&p.Condition("LEGS")==100&&p.Condition("TORSO")==100,"Armor integrity leaked across panels");
            p.Mend();Require(p.Condition("HEAD")==100&&p.armor==100,"Armor did not reset");
            game=Pair(f,other,true,true);
            game.OnContact+=h=>Require(!h.wound&&h.target.bloodMark==0,"Shove created an open wound");
            for(int i=0;i<36;i++)Frame(game,true,new InputFrame{a=i==0});
            Require(game.right.hp<100,"Palm strike missed");
            game=Pair(f,other,true,true);
            game.finished=true;game.simulation=true;game.winner=1;game.right.hp=0;game.right.bloodLoss=1;
            game.Stoppage();
            for(int i=0;i<40;i++)game.RecoverAfterDuel();
            Require(game.right.Down&&game.right.hp==1&&game.right.bloodLoss==0&&game.right.FallPhase>.8f,"Stoppage failed");
        }
        static int direct,minPaths=CombatBook.Count,complete,broad,samples,ticks,chains;
        static float maxTurn,maxAngle,maxDepth;
        static void FreeFight(Fighter f,Fighter other,int seed){
            var d=new Duel(f,other,seed){simulation=true};
            d.SetFilmDistance(0);
            float lo=0,hi=0,depth=0;
            int n=0;
            for(;n<10800&&!d.finished;n++){
                d.Watch();
                float gap=(d.footR-d.footL).Length;
                float reach=(.925f*110*(d.right.x-d.left.x)+84)/197;
                float turn=Math.Abs(d.Axis-d.wasAxis);
                if(!(d.footR.Length<=3.521f&&d.footL.Length<=3.521f&&turn<6&&
                    Math.Abs(gap-reach)<.001f&&d.freeze==0)){
                    Require(false,$"Floor error {f.title} {other.title} tick {n}: {gap} vs {reach}, turn {turn}, freeze {d.freeze}");return;
                }
                maxTurn=Math.Max(maxTurn,turn);
                lo=Math.Min(lo,d.Axis);hi=Math.Max(hi,d.Axis);
                depth=Math.Max(depth,Math.Max(Math.Abs(d.footR.z),Math.Abs(d.footL.z)));
                if(d.left.attack?.age==1&&d.left.attack.Chain>=2)chains++;
                if(d.right.attack?.age==1&&d.right.attack.Chain>=2)chains++;
            }
            ticks+=n;samples++;
            maxAngle=Math.Max(maxAngle,hi-lo);maxDepth=Math.Max(maxDepth,depth);
            if(hi-lo>=45)broad++;
            if(d.finished)complete++;
            Require(depth>.01f&&d.finished,$"Incomplete film {seed} {f.title}/{other.title} depth {depth} HP {d.left.hp}/{d.right.hp}");
        }
        static readonly System.Collections.Generic.HashSet<string> schools=new System.Collections.Generic.HashSet<string>();
        static void TrainingTest(Fighter f){
            // Does the profile change relative choices, not just scale every move?
            var signature=new System.Text.StringBuilder();
            bool adapted=false;
            float first=0;
            for(int slot=0;slot<CombatBook.Count;slot++){
                var m=CombatBook.Get(f,slot);
                float far=CombatBook.Training(f,m,214,false,false,false,false);
                float close=CombatBook.Training(f,m,115,true,true,true,true);
                Require(far>0&&close>0&&float.IsFinite(far+close),"Invalid choice weight "+f.number);
                if(slot==0)first=close/far;
                else adapted|=Math.Abs(close/far-first)>.01;
                signature.Append(far.ToString("R")).Append('/').Append(close.ToString("R")).Append('|');
            }
            schools.Add(signature.ToString());
            Require(adapted,"No response to changing conditions "+f.number);
        }
        static void DirectCodes(Fighter f,Fighter other){
            var shapes=new System.Collections.Generic.HashSet<string>();
            var codes=new System.Collections.Generic.HashSet<string>();
            for(int slot=0;slot<CombatBook.Count;slot++){
                string code=StrokeBuffer.Code(slot);
                var m=CombatBook.Get(f,slot);
                // Compare motion and delivery only, without names, damage or times.
                shapes.Add(string.Join("/",m.pose,m.line,m.step,m.legPath,m.leg,m.yaw,m.pitch,m.lean,m.side,m.weapon,m.ranged));
                Require(code.Length==3&&codes.Add(code),"Conflict "+f.number+" "+code);
                foreach(bool left in new[]{false,true}){
                    var d=Pair(f,other,left,false);
                    var p=left?d.left:d.right;
                    var frame=new InputFrame();
                    for(int i=0;i<3;i++){
                        int key="ASDF".IndexOf(code[i]);
                        frame.Capture(code[i].ToString(),1<<key,1+i*.08,true);
                        if(!left||i==2){
                            Frame(d,left,frame);frame=default;
                            if(i<2)Require(p.attack==null&&p.buttons.Count==0,"Premature action");
                        }
                    }
                    Require(p.attack?.technique==m,"Wrong direct command "+f.number+" "+code);
                    direct++;
                }
            }
            minPaths=Math.Min(minPaths,shapes.Count);
            Require(shapes.Count>=50,"Only "+shapes.Count+" distinct motion paths on "+f.number);
            var test=Pair(f,other,true,true);
            var held=new InputFrame();held.Capture("SA",3,1,true);Frame(test,true,held);
            for(int i=0;i<29;i++)Frame(test,true,default);
            held=default;held.Capture("F",8,2,true);Frame(test,true,held);
            Require(test.left.attack==null,"Expired command executed");
            Frame(test,true,new InputFrame{a=true});
            Require(test.left.attack?.technique==CombatBook.Get(f,0),"Normal input after partial code");
        }
        public static int Main()
        {
            BattleArena.CheckGuides();
            var legacy=new Attack{path="ads",hit=9};
            Require(legacy.BlendStartup==9&&legacy.PreviousClip=='d'&&legacy.Chain==3,"Legacy blend changed");
            var roster=JsonUtility.FromJson<Roster>(Resources.Load<TextAsset>("Roster").text);
            var slots=Bloodlines.Load(roster).slots;
            Duel.VerifyTrades(roster.fighters[slots[12]],roster.fighters[slots[16]],Require);
            var remap=new InputFrame();remap.Capture("lif",7,1,true,"FLIKJH");
            Require(remap.pressCount==3&&remap.ordered==(1|(2<<3))&&remap.modified==7,"Alternate layout order");
            InputAndWear(roster.fighters[slots[50]],roster.fighters[slots[48]]);
            Require(slots.Length==114&&Prefix.Length*4==CombatBook.Count,"Roster or controls changed");
            for(int i=0;i<slots.Length;i++){
                var actor=roster.fighters[slots[i]];
                var other=roster.fighters[slots[(i+1)%slots.Length]];
                TrainingTest(actor);
                DirectCodes(actor,other);
                FreeFight(actor,other,4021+i);
                FreeFight(roster.fighters[slots[(i+37)%slots.Length]],actor,7824+i);
                ArcadePair(actor,other);
                Fallbacks(actor,other);
                for(int side=0;side<2;side++){
                    for(int slot=0;slot<CombatBook.Count;slot++){
                        Run(actor,other,slot,side==0,true);
                        Run(actor,other,slot,side==0,false);
                    }
                    Boundaries(actor,other,side==0);
                    for(int chain=0;chain<3;chain++)for(int state=0;state<3;state++)
                        RunSeries(actor,other,chain,side==0,state);
                }
            }
            Console.WriteLine($"{schools.Count} distinct training weight patterns across two situations.");
            Console.WriteLine($"Free floor {complete}/{samples} in {ticks} ticks. {broad} turned 45+ degrees. Maximum {maxAngle:F1} degrees, {maxTurn:F2} degrees/tick, depth {maxDepth:F2}m, {chains} follow-ups.");
            Require(complete==228&&broad>0&&chains>0,"Free movement and continuation coverage");
            Console.WriteLine($"Minimum distinct motion parameter sets {minPaths}");
            Console.WriteLine($"{direct} modifier combinations checked on both sides.");
            Console.WriteLine($"114 arcade pairings, {cpuFollow} second contacts, {cpuFinish} closing contacts, {cpuCloseHit} landed.");
            Require(cpuFollow>=cpuFinish&&cpuCloseHit>0,"Arcade AI failed to complete combinations");
            Console.WriteLine($"{linkedSeries} three-button routes executed, {landedSeries} complete contacts and {brokenSeries} whiffs or blocked chains.");
            Console.WriteLine($"{executed} command executions across both sides and two distances. {links} button chains, {releases} projectile launches at distance, {whiffs} melee whiffs checked.");
            Console.WriteLine($"{checks} checks, {errors} errors.");
            return errors==0?0:1;
        }
    }
}
