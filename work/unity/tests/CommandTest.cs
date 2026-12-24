using System;
using UnityEngine;
namespace Gladiators
{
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
        public static int Main()
        {
            BattleArena.CheckGuides();
            var roster=JsonUtility.FromJson<Roster>(Resources.Load<TextAsset>("Roster").text);
            var slots=Bloodlines.Load(roster).slots;
            Require(slots.Length==114&&Prefix.Length*4==CombatBook.Count,"Roster or controls changed");
            for(int i=0;i<slots.Length;i++){
                var actor=roster.fighters[slots[i]];
                var other=roster.fighters[slots[(i+1)%slots.Length]];
                for(int side=0;side<2;side++){
                    for(int slot=0;slot<CombatBook.Count;slot++){
                        Run(actor,other,slot,side==0,true);
                        Run(actor,other,slot,side==0,false);
                    }
                    Boundaries(actor,other,side==0);
                }
            }
            Console.WriteLine($"{executed} command executions across both sides and two distances. {links} button chains, {releases} projectile launches at distance, {whiffs} melee whiffs checked.");
            Console.WriteLine($"{checks} checks, {errors} errors.");
            return errors==0?0:1;
        }
    }
}
