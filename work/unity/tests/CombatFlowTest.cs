using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gladiators {
    // Identical 60 Hz inputs on both sides. Count executed actions (not definitions).
    static class CombatFlowTest {
        static int slips,breaks,lowPulls,risks;
        static int errors,starts,choices,shapes,deflects,feints,backsteps,landed,follow,delay,active,escaped;
        static void Check(bool ok,string message) {
            if(!ok && ++errors<12)Console.WriteLine(message);
        }
        static InputFrame Press(int facing,int direction,int key=-1) {
            return new InputFrame {left=direction*facing==-1,right=direction*facing==1,
                downPress=direction==2,guard=direction==2,a=key==0,s=key==1,d=key==2,f=key==3};
        }
        static void Test(Fighter f,Fighter other,int side) {
            Duel duel=null;
            Combatant actor=null,foe=null;
            void Reset(){
                duel=side==1?new Duel(f,other,431):new Duel(other,f,431);
                actor=side==1?duel.left:duel.right;
                foe=side==1?duel.right:duel.left;
                actor.x=-.49f*side;foe.x=-actor.x;
            }
            void Tick(InputFrame mine=default,InputFrame rival=default){
                if(side>0)duel.Step(mine,rival);else duel.Step(rival,mine);
            }
            var slots=new HashSet<int>();var strokes=new HashSet<string>();
            for(int row=-1;row<=2;row++)for(int button=0;button<4;button++){
                Reset();
                Tick(Press(side,row,button));
                var m=actor.attack?.technique;
                if(m!=null){slots.Add(m.slot);strokes.Add(m.stroke);starts++;}
                for(int i=0;i<70;i++)Tick();
                Check(actor.attack==null&&actor.buttons.Count==0,"stranded action "+f.number);
            }
            // Release each direction, including a double tap. The HUD must still
            // preview the combination that pressing the button will actually queue.
            for(int motion=1;motion<=9;motion++)for(int button=0;button<4;button++){
                Reset();
                foreach(char dir in StrokeBuffer.Motions[motion]){
                    Tick(Press(side,dir=='D'?2:dir=='R'?1:-1));
                    Tick();
                }
                var hint=actor.strokes.Preview(actor,button);
                Check(hint.slot==motion*4+button,"motion hint "+f.number+" "+motion);
                Tick(Press(side,0,button));
                Check(actor.attack?.technique==hint,"motion action "+f.number+" "+motion);
            }
            choices+=slots.Count;shapes+=strokes.Count;
            Check(slots.Count==16,"immediate moves "+f.number+" count "+slots.Count);
            Reset();
            var away=Press(side,-1);away.dash=true;
            float start=actor.x;Tick(away);
            for(int i=0;i<6;i++)Tick();
            if((actor.x-start)*side<-.08f)backsteps++;
            Check((actor.x-start)*side<-.08f,"backstep "+f.number);
            Reset();
            Tick(Press(side,0,1)); Tick();Tick(Press(side,2));
            if(actor.attack==null&&actor.blocking&&actor.guard<100)feints++;
            for(int i=0;i<28;i++)Tick();
            Check(foe.hp==100,"feint damage "+f.number);
            Reset();
            Tick(default,Press(-side,0,0));
            for(int i=0;i<32&&foe.attack!=null&&foe.attack.age<foe.attack.hit-1;i++)Tick();
            Tick(Press(side,2));
            if(actor.counterTime>0&&actor.hp==100)deflects++;
            // A delayed response after seeing a hit, instead of pre-typing the whole string.
            for(int opener=0;opener<4;opener++)for(int key=0;key<4;key++){
                Reset();Tick(Press(side,0,opener));
                var attack=actor.attack;
                for(int i=0;i<40&&!attack.connected&&actor.attack!=null;i++)Tick();
                if(!attack.connected)continue;
                landed++;
                for(int i=0;i<5;i++)Tick();
                int wait=0;
                Tick(Press(side,1,key));
                while(actor.attack==attack&&wait<45){Tick();wait++;}
                if(actor.attack!=null&&actor.attack!=attack){
                    active++;delay+=wait;
                    if(actor.attack.PreviousClip!=0)follow++;
                }
            }
            // Generate only real contact opportunities. Try the same attack
            // with the right read, wrong read, low counter and late read.
            for(int which=0;which<3;which++){
                CombatMove move=null;
                for(int k=0;k<CombatBook.Count;k++){
                    var m=CombatBook.Get(other,k);
                    if(m.ranged||m.hit<5||m.impact==ImpactKind.Disarm)continue;
                    bool grapple=m.impact==ImpactKind.Throw||m.impact==ImpactKind.Lock;
                    bool low=!grapple&&(m.line==3||m.impact==ImpactKind.Sweep);
                    if(which!=(grapple?1:low?2:0))continue;
                    move=m;break;
                }
                if(move==null)continue;
                for(int sample=0;sample<5;sample++){
                    Reset();
                    Duel.BeginCommand(foe,move);
                    var attack=foe.attack;
                    if(attack==null){Check(false,"missing attack");continue;}
                    var guardOnly=new InputFrame{guard=true};
                    int at=attack.hit-(sample==3?1:sample==2?4:3);
                    for(int i=0;i<at;i++)Tick(guardOnly);
                    int read=sample==1?(which+1)%3:sample==4?(which+2)%3:which;
                    int direction=read==0?0:read==1?side:-side;
                    var evade=new InputFrame{guard=true,dash=true,left=direction<0,right=direction>0};
                    Tick(evade);
                    Check(actor.guard<=80&&!actor.blocking&&actor.dash==0,"escape input "+f.number);
                    for(int i=0;i<5&&attack.age<attack.hit&&actor.stun==0;i++)Tick();
                    bool success=sample==0||sample==2;
                    if(success){
                        Check(actor.hp==100&&actor.counterTime>0&&!attack.connected,"escape timing "+f.number+" "+which);
                        if(which==0)slips++;else if(which==1)breaks++;else lowPulls++;
                        for(int i=0;i<4;i++)Tick();
                        Tick(Press(side,0,0));
                        Check(actor.attack?.riposte==true,"lost punish "+f.number);
                    }else{
                        Check(actor.hp<100&&actor.counterTime==0,"unsafe read protected "+f.number+" "+which+" "+sample);
                        risks++;
                    }
                }
            }
            Reset();actor.guard=8;
            Tick(new InputFrame{guard=true});Tick(new InputFrame{guard=true,dash=true});
            Check(actor.evadeTicks==0&&actor.blocking&&actor.guard>=0,"guard exhaustion");
            // A held block after a missed strike cannot skip its recovery.
            Reset();actor.x=-3*side;foe.x=3*side;Tick(Press(side,0,0));
            var a=actor.attack;
            for(int i=0;i<a.hit+1;i++)Tick();
            Tick(Press(side,2));
            if(actor.attack==a&&foe.hp==100)escaped++;
        }
        static int routes,closes,lost,interrupted;
        static void Strings(Fighter f,Fighter other,int facing){
            var inputSet=new HashSet<string>();
            for(int open=0;open<3;open++)for(int page=0;page<16;page++){
                var line=CombatBook.Page(f,open,page);
                Check(inputSet.Add(line.input),"duplicate input "+line.input);
                for(int situation=0;situation<3;situation++){
                    var duel=facing==1?new Duel(f,other,77):new Duel(other,f,77);
                    var actor=facing==1?duel.left:duel.right;
                    var foe=facing==1?duel.right:duel.left;
                    actor.x=(situation==2?-3f:-.49f)*facing;foe.x=-actor.x;
                    int hits=0;
                    duel.OnContact+=h=>{
                        if(!h.blocked&&h.source==actor){
                            Check(hits<3&&line.At(hits)==h.technique,"out of order "+f.number+" "+line.input);
                            hits++;
                        }
                    };
                    bool close=false;
                    for(int tick=0;tick<150;tick++){
                        var move=tick<=6&&tick%3==0?Press(facing,0,line.At(tick/3).slot%4):default;
                        var guard=new InputFrame{guard=situation==1};
                        if(facing>0)duel.Step(move,guard);else duel.Step(guard,move);
                        if(actor.attack?.linkBeat==2)close=true;
                        if(tick>6&&actor.attack==null&&actor.buttons.Count==0)break;
                    }
                    if(situation==0){
                        routes++;if(close)closes++;
                        if(hits!=3){
                            if(lost++<6||hits<2)Console.WriteLine($"short {f.number} {line.input} {hits} ({line.first.push}/{line.second.range}/{line.second.push}/{line.last.range})");
                        }
                    }else{
                        Check(!close&&hits==0,"unearned finish "+f.number);
                        if(!close&&hits==0)interrupted++;
                    }
                }
            }
        }
        // Hold each fighter and opponent constant across tempos. Count only
        // the requested contacts, in order. A reached target can still move
        // out of range, so count finisher starts and successful hits separately.
        static void Cadence(Fighter[] cast,int[] slots){
            foreach(int spacing in new[]{3,6,9,12,15,18,21})foreach(float gap in new[]{.98f,1.32f}){
                int attempts=0,firstHit=0,paired=0,startedLast=0,all=0;
                for(int i=0;i<slots.Length;i++)foreach(int side in new[]{-1,1}){
                    Fighter f=cast[slots[i]],other=cast[slots[(i+1)%slots.Length]];
                    for(int opener=0;opener<3;opener++)for(int page=0;page<16;page++){
                        var line=CombatBook.Page(f,opener,page);
                        var duel=side==1?new Duel(f,other,77):new Duel(other,f,77);
                        var actor=side==1?duel.left:duel.right;
                        var foe=side==1?duel.right:duel.left;
                        actor.x=-.5f*gap*side;foe.x=-actor.x;
                        int hits=0;bool start=false;
                        duel.OnContact+=h=>{
                            if(!h.blocked&&h.source==actor&&hits<3&&line.At(hits)==h.technique)hits++;
                        };
                        for(int tick=0;tick<160;tick++){
                            var move=tick<=2*spacing&&tick%spacing==0?Press(side,0,line.At(tick/spacing).slot%4):default;
                            if(side>0)duel.Step(move,default);else duel.Step(default,move);
                            if(actor.attack?.linkBeat==2)start=true;
                            if(tick>2*spacing&&actor.attack==null&&actor.buttons.Count==0)break;
                        }
                        attempts++;if(hits>0)firstHit++;if(hits>1)paired++;
                        if(start)startedLast++;if(hits==3)all++;
                    }
                }
                if(spacing<=18&&gap<1){
                    Check(attempts==10944&&firstHit==attempts,"close opening coverage");
                    Check(all>=attempts*.99,"close hit rate at "+spacing);
                }
                Console.WriteLine($"CADENCE {spacing} {gap:F2} {attempts} {firstHit} {paired} {startedLast} {all}");
            }
        }
        public static int Main(string[] args) {
            var roster=JsonUtility.FromJson<Roster>(Resources.Load<TextAsset>("Roster").text);
            var slots=Bloodlines.Load(roster).slots;
            if(Array.IndexOf(args,"--cadence")>=0)Cadence(roster.fighters,slots);
            foreach(int side in new[]{1,-1})
                for(int i=0;i<slots.Length;i++)Test(roster.fighters[slots[i]],roster.fighters[slots[(i+1)%slots.Length]],side);
            foreach(int side in new[]{1,-1})for(int i=0;i<slots.Length;i++)
                Strings(roster.fighters[slots[i]],roster.fighters[slots[(i+1)%slots.Length]],side);
            Console.WriteLine($"Close-range routes {routes}, third strikes {closes}, full contacts {routes-lost}, blocked or out-of-range interruptions {interrupted}.");
            Check(routes==10944&&lost==0&&interrupted==21888,"route coverage");
            Console.WriteLine($"Immediate starts {starts}/3648, distinct slots {choices}, distinct stroke families summed {shapes}.");
            Console.WriteLine($"Retreats {backsteps}, feints {feints}, timed guards {deflects}, punishable misses {escaped} of 228 each.");
            Console.WriteLine($"Delayed inputs after {landed} hits, started {active}, continuous links {follow}, sum wait {delay} ticks over {active} starts.");
            Check(feints==228&&backsteps==228&&deflects==228&&escaped==228,"defense coverage");
            Check(active==landed && follow==active,"link coverage");
            Console.WriteLine($"Slip windows {slips}, grip breaks {breaks}, low pulls {lowPulls}, punished predictions {risks}");
            Check(slips==456&&breaks>0&&lowPulls>0&&2*risks==3*(slips+breaks+lowPulls),"escape coverage");
            Console.WriteLine($"Flow failures {errors}");
            return errors==0?0:1;
        }
    }
}
