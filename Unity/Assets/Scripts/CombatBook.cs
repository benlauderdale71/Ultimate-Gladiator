using System;

namespace Gladiators
{
    public enum ImpactKind { Blunt, Cut, Thrust, Shot, Sweep, Throw, Lock, Disarm }
    public enum GuardKind { None, Block, Parry, Slip, Retreat, Check, Clinch, Shield }
    public enum LegPath { None, FootCheck, LowRound, Knee, FrontKick, HeelPush, Crescent,
        HighRound, Sweep, Reap, Trip, Hook, ShinBlock, Pivot }

    // Distances use Duel's 110 units/metre, times are 60 Hz ticks. Signed
    // shoulder angles are in degrees and the off-line shift in millimetres.
    public sealed class CombatMove
    {
        public readonly string name,stroke,shortName;
        public readonly int slot, line, step, damage, range, hit, recovery, push, stun, pose;
        public readonly int yaw, pitch, lean, side, weight, leg;
        public readonly bool lower, weapon, ranged, finish;
        public readonly ImpactKind impact;
        public readonly GuardKind defense;
        public readonly LegPath legPath;

        internal CombatMove(int slot, string name, ImpactKind impact, GuardKind defense,
            int line, int step, int damage, int range, int hit, int recovery, int push, int stun,
            int pose, int yaw, int pitch, int lean, int side, int weight, int leg,
            bool weapon, bool ranged, bool finish,LegPath legPath=LegPath.None,string stroke="release")
        {
            int split=name.LastIndexOf(" / ",StringComparison.Ordinal);
            shortName=split<0?name:name.Substring(split+3);
            this.slot=slot; this.name=name; this.stroke=stroke; this.impact=impact; this.defense=defense;
            this.line=line; this.step=step; this.damage=damage; this.range=range;
            this.hit=hit; this.recovery=recovery; this.push=push; this.stun=stun;
            this.pose=pose; this.yaw=yaw; this.pitch=pitch; this.lean=lean;
            this.side=side; this.weight=weight; this.leg=leg; this.lower=leg!=0;
            this.weapon=weapon; this.ranged=ranged; this.finish=finish; this.legPath=legPath;
        }
    }

    public static class CombatBook
    {
        public const int Count=56;
        static readonly int[] legacy={1,17,71,13,19,14,3,36,21,5,27,34,20,23,25,26,40,101,102,38};
        static int Number(Fighter f)
        {
            if(f==null)throw new ArgumentNullException(nameof(f));
            return f.number>0 ? f.number : (uint)f.id<legacy.Length ? legacy[f.id] : throw new ArgumentOutOfRangeException(nameof(f));
        }
        internal static bool Comparable(Fighter a,Fighter b)=>styles[Number(a)-1].kit==styles[Number(b)-1].kit&&
            (a.unarmed&&b.unarmed||a.distance.kind==b.distance.kind);
        // For a unique loadout, find the closest available weapon and range.
        // Never mix a bare-handed fighter with an armed one in the suggested pool.
        internal static int KitDistance(Fighter a,Fighter b){
            if(Comparable(a,b))return 0;
            if(a.unarmed!=b.unarmed)return int.MaxValue;
            var x=styles[Number(a)-1];var y=styles[Number(b)-1];
            return 1+(x.kit==y.kit?0:120)+(a.distance.kind==b.distance.kind?0:180)
                +(x.cover.Length==0 ^ y.cover.Length==0?50:0)
                +Math.Abs(x.length-y.length)+Math.Abs(x.reach-y.reach)/12;
        }
        public static CombatMove Get(Fighter f,int slot)=>Get(Number(f),slot);
        public static CombatMove Get(int number,int slot)=>Read(number,slot,false);
        public static CombatMove Disarmed(Fighter f,int slot)=>Read(Number(f),slot,true);
        public static CombatMove Disarmed(int number,int slot)=>Read(number,slot,true);
        static CombatMove Read(int number,int slot,bool disarmed)
        {
            if((uint)(number-1)>=114)throw new ArgumentOutOfRangeException(nameof(number));
            if((uint)slot>=Count)throw new ArgumentOutOfRangeException(nameof(slot));
            return Library.cards[number-1][slot+(disarmed?Count:0)];
        }
        // A route is an actual opener, its two-button continuation and a
        // closing stroke. The last button matches the final command's limb.
        // The three columns of pairs start with A, S or D respectively.
        // Always resolve by publication number, independent of the donor rig.
        public sealed class Series {
            public readonly CombatMove first,second,last;
            public readonly string input;
            internal readonly string clips;
            public CombatMove At(int beat)=>beat==0?first:beat==1?second:beat==2?last:throw new ArgumentOutOfRangeException(nameof(beat));
            internal Series(int n,int start,int middle,int finish){
                first=Get(n,start);second=Get(n,middle);last=Get(n,finish);
                if(middle/4!=start+10 || second.ranged || last.ranged || finish==middle)
                    throw new InvalidOperationException("Incompatible continuation for fighter "+n);
                input=Key(first)+" > "+Key(second)+" > "+Key(last);
                clips=new string(new[]{Clip(first),Clip(second),Clip(last)});
            }
            static char Key(CombatMove m)=>"ASDF"[m.slot%4];
            static char Clip(CombatMove m)=>m.lower?'s':m.pose==6?'d':'a';
            public string Intent=>last.impact==ImpactKind.Throw||last.impact==ImpactKind.Lock?"Control":
                last.impact==ImpactKind.Sweep?"Unbalance":last.impact==ImpactKind.Disarm?"Disarm":
                last.step<0?"Withdraw":last.impact==ImpactKind.Thrust?"Extend":
                last.impact==ImpactKind.Cut?"Cut through":last.lower?"Turn":"Drive";
        }
        public static Series Combination(Fighter f,int index){
            if((uint)index>=3)throw new ArgumentOutOfRangeException(nameof(index));
            return Sequences.set[(Number(f)-1)*3+index];
        }
        // Every ground opening pair can end on any attack button. Compose
        // continuations from real non-projectile strokes, using the fighter's
        // training, the last striking side and the opponent's likely distance.
        // Retain the established three showcase strings on the first page.
        static readonly Series[][] strings=new Series[114][];
        internal static Series Branch(Fighter f,int starter,int middle,int last){
            if((uint)starter>=3||(uint)middle>=4||(uint)last>=4)throw new ArgumentOutOfRangeException();
            int n=Number(f)-1;
            if(strings[n]==null){
                lock(strings){
                    if(strings[n]==null){
                        var lines=new Series[48];
                        for(int k=0;k<48;k++){
                            int first=k/16,second=40+k/4,button=k%4;
                            var preset=Combination(f,first);
                            if(preset.second.slot==second&&preset.last.slot%4==button){
                                lines[k]=preset;
                                continue;
                            }
                            var a=Get(f,first);var b=Get(f,second);
                            bool clinch=b.stroke=="grip"||b.impact==ImpactKind.Lock;
                            float gap=clinch?113:Math.Min(165,110+b.push);
                            float best=-1;int finish=-1;
                            for(int s=4+button;s<40;s+=4){
                                var m=Get(f,s);
                                if(m.ranged)continue;
                                float rank=Training(f,m,gap,false,false,clinch,false);
                                // A drives or checks, S uses the primary weapon,
                                // D changes level and F commits to a heavy finish.
                                if(button==0)rank*=m.hit<=11?1.8f:1;
                                if(button==1)rank*=m.weapon?2:m.line==1?1.55f:1;
                                if(button==2)rank*=m.line==3?2.6f:m.lower?1.7f:1;
                                if(button==3)rank*=m.impact==ImpactKind.Throw||m.impact==ImpactKind.Lock?2.3f:m.damage*.12f;
                                if(m.stroke==b.stroke||m.stroke==a.stroke)rank*=.22f;
                                if(m.line!=b.line)rank*=1.28f;
                                if(m.yaw*b.yaw<0)rank*=1.24f;
                                if(clinch&&(m.impact==ImpactKind.Throw||m.impact==ImpactKind.Lock))rank*=4;
                                if(!clinch&&m.range+35<gap)rank*=.42f;
                                if(m.impact==ImpactKind.Disarm)rank*=.55f;
                                if(rank>best){best=rank;finish=s;}
                            }
                            lines[k]=new Series(n+1,first,second,finish);
                        }
                        strings[n]=lines;
                    }
                }
            }
            return strings[n][starter*16+middle*4+last];
        }
        internal static Series Page(Fighter f,int starter,int page){
            var first=Combination(f,starter);
            if(page==0)return first;
            int featured=4*(first.second.slot%4)+first.last.slot%4;
            int alt=page>featured?page:page-1;
            return Branch(f,starter,alt/4,alt%4);
        }
        static class Sequences {
            static readonly int[,] slots={
                {40,29,44, 5,48,21}, // 1 Spartan
                {41,21,44,29,50, 5}, // 2 Athenian Hoplite
                {40, 5,44,21,48,29}, // 3 Roman Legionary
                {43,21,44, 5,49,29}, // 4 Roman Gladiator
                {41,29,44,21,50, 5}, // 5 Persian Immortal
                {40, 5,44,29,51,21}, // 6 Egyptian Medjay
                {42, 5,44,29,49,21}, // 7 Macedonian Phalangite
                {40,29,44,21,51, 5}, // 8 Carthaginian Warrior
                {40, 5,44,29,49,21}, // 9 Celtic Warrior
                {42,21,44,29,50, 5}, // 10 Assyrian Warrior
                {41,21,44, 5,51,29}, // 11 Scythian Warrior
                {40,29,44, 5,51,21}, // 12 Thracian Warrior
                {40, 5,44,29,48,21}, // 13 Viking Berserker
                {41,29,44, 5,50,21}, // 14 Crusader Knight
                {42,21,44, 5,49,29}, // 15 Knights Templar
                {41, 5,44,21,51,29}, // 16 Teutonic Knight
                {41,21,44, 5,48,29}, // 17 Samurai
                {43, 5,44,21,49,29}, // 18 Ninja
                {40,29,44, 5,49,21}, // 19 Mongol Warrior
                {41,21,44,29,51, 5}, // 20 Mamluk Warrior
                {40,21,44, 5,49,29}, // 21 Rajput Warrior
                {40,29,44,21,48, 5}, // 22 Varangian Guard
                {42,29,44, 5,51,21}, // 23 Scottish Highlander
                {41, 5,44,21,50,29}, // 24 English Billman
                {41,21,44,29,48, 5}, // 25 Chinese Imperial Guard
                {42,29,44,21,49, 5}, // 26 Ottoman Janissary
                {42, 5,44,21,51,29}, // 27 Aztec Jaguar Warrior
                {40,29,44,21,49, 5}, // 28 Aztec Eagle Warrior
                {42, 5,44,29,48,21}, // 29 Inca Warrior
                {40,21,44, 5,51,29}, // 30 Maya Warrior
                {41, 5,44,21,48,29}, // 31 Apache Warrior
                {40, 5,44,29,50,21}, // 32 Comanche Warrior
                {41,21,44, 5,49,29}, // 33 Lakota Warrior
                {40, 5,44,21,51,29}, // 34 Maori Warrior
                {41,29,44,21,50, 5}, // 35 Hawaiian Koa Warrior
                {40,29,44, 5,50,21}, // 36 Zulu Warrior
                {40, 5,44,21,49,29}, // 37 Maasai Warrior
                {43, 5,44,29,50,21}, // 38 Dahomey Agojie
                {42,29,44, 5,49,21}, // 39 Spanish Conquistador
                {41,21,44,29,50, 5}, // 40 French Musketeer
                {40, 5,44,29,51,21}, // 41 Polish Winged Hussar
                {42,21,44,29,48, 5}, // 42 Swiss Guard
                {43, 5,44,21,48,29}, // 43 Caribbean Pirate
                {41, 5,44,29,51,21}, // 44 Cossack
                {42,29,44,21,48, 5}, // 45 American Gunslinger
                {43,21,44,29,50, 5}, // 46 American Revolutionary Soldier
                {42, 5,44,21,50,29}, // 47 British Redcoat
                {41,29,44, 5,51,21}, // 48 Napoleonic Imperial Guard
                {40, 5,46,29,48,38}, // 49 Shaolin Monk
                {41,30,47,37,49, 5}, // 50 Muay Thai Fighter
                {40,29,44,45,48,39}, // 51 Sumo Wrestler
                {40, 5,44,23,48,31}, // 52 Judo Master
                {40,21,44,15,49,25}, // 53 Karate Master
                {41,25,44,45,48,13}, // 54 Brazilian Jiu-Jitsu Fighter
                {42,23,44,31,49,38}, // 55 Capoeira Fighter
                {42, 7,46,23,50,51}, // 56 Taekwondo Master
                {40, 7,47,13,48,37}, // 57 Pankration Fighter
                {41,13,44,21,49, 5}, // 58 Bare-Knuckle Boxer
                {40, 6,44,29,48,13}, // 59 Catch Wrestler
                {41,30,47,25,50,39}, // 60 Lethwei Fighter
                {41,29,44, 5,48,21}, // 61 WWI Doughboy
                {42,21,44,29,49, 5}, // 62 British Tommy
                {40, 5,44,29,49,21}, // 63 WWII Army Ranger
                {41,29,44,21,51, 5}, // 64 WWII Marine Raider
                {43,21,44, 5,50,29}, // 65 British Commando
                {40,21,44,29,49, 5}, // 66 Soviet Red Army Soldier
                {42, 5,44,21,48,29}, // 67 German Fallschirmj�ger
                {40,29,44,21,50, 5}, // 68 Japanese Imperial Soldier
                {43, 5,44,29,51,21}, // 69 French Resistance Fighter
                {41, 5,44,29,48,21}, // 70 Gurkha
                {40,29,44, 5,51,21}, // 71 Navy SEAL
                {43,21,44,29,49, 5}, // 72 Delta Force
                {40, 5,44,21,50,29}, // 73 Green Beret
                {42,29,44, 5,48,21}, // 74 Army Ranger
                {41, 5,44,29,49,21}, // 75 Marine Raider
                {42,21,44, 5,50,29}, // 76 Air Force Pararescue
                {41,21,44, 5,51,29}, // 77 SAS
                {43,21,44, 5,49,29}, // 78 SBS
                {40,29,44,21,48, 5}, // 79 Spetsnaz
                {42,21,44, 5,51,29}, // 80 GIGN
                {42,29,44,21,50, 5}, // 81 GSG 9
                {41, 5,44,21,49,29}, // 82 JTF 2
                {43, 5,44,29,48,21}, // 83 SASR
                {40, 5,44,21,48,29}, // 84 Sayeret Matkal
                {40,29,44, 5,49,21}, // 85 GROM
                {41,29,44,21,49, 5}, // 86 KSK
                {43, 5,44,21,50,29}, // 87 MARCOS
                {42, 5,44,29,51,21}, // 88 Para SF
                {42,21,44, 5,48,29}, // 89 BOPE
                {41, 5,44,29,50,21}, // 90 UDT/SEAL
                {43,21,44, 5,51,29}, // 91 Special Forces Group
                {43,29,44, 5,49,21}, // 92 NZSAS
                {40,29,44, 5,50,21}, // 93 Kopassus
                {41,29,44, 5,48,21}, // 94 COMSUBIN
                {42, 5,44,21,49,29}, // 95 J�gerkorpset
                {42,21,44,29,51, 5}, // 96 FSK
                {41,21,44, 5,48,29}, // 97 SOG
                {42,29,44,21,49, 5}, // 98 Special Forces Brigade
                {40, 5,44,29,51,21}, // 99 Snow Leopard Commando Unit
                {40,29,44,21,49, 5}, // 100 Special Service Group
                {40, 5,44,21,50,29}, // 101 Nubian Spearman
                {41, 5,44,29,51,21}, // 102 Onna-bugeisha
                {40,21,44,29,48, 5}, // 103 Cheyenne Warrior
                {40,29,44, 5,49,21}, // 104 Kiowa Warrior
                {43, 5,44,21,50,29}, // 105 Shawnee Warrior
                {41,21,44,29,48, 5}, // 106 Mohawk Warrior
                {40, 5,44,21,49,29}, // 107 Cherokee Warrior
                {42,29,44, 5,51,21}, // 108 Chickasaw Warrior
                {43,21,44, 5,48,29}, // 109 Seminole Warrior
                {40,21,44, 5,49,29}, // 110 Blackfeet Warrior
                {40,29,44, 5,51,21}, // 111 Crow Warrior
                {41,21,44,29,50, 5}, // 112 Pawnee Warrior
                {42, 5,44,29,48,21}, // 113 Osage Warrior
                {40,21,44, 5,50,29}, // 114 Nez Perce Warrior
            };
            internal static readonly Series[] set=Make();
            static Series[] Make(){
                var result=new Series[slots.GetLength(0)*3];
                for(int n=0;n<slots.GetLength(0);n++)
                    for(int i=0;i<3;i++)result[n*3+i]=new Series(n+1,i,slots[n,i*2],slots[n,i*2+1]);
                return result;
            }
        }
        static class Library
        {
            internal static readonly CombatMove[][] cards=Make();
            static CombatMove[][] Make()
            {
                var rows=new CombatMove[114][];
                for(int i=0;i<rows.Length;i++)rows[i]=Build(i+1);
                return rows;
            }
        }
        // These are gameplay interpretations of the current equipment, not
        // claims that any community or modern unit taught a fixed syllabus.
        // A command combines an entry (how the measure changes) and a stroke
        // (which limb leads, its path, contact and exit). Names never determine
        // the hit result. Simulation still resolves distance, guard and armour.
        enum Habit { Press, Point, Hold, Brace, Counter, Flow, Exit, Spring }
        enum Kit { Bare, Spear, Pike, Lance, ShortSpear, Gladius, Sword, Axe, Longsword,
            Katana, Saber, Hook, Staff, Polearm, Club, Obsidian, Rapier, Knife, Dagger, Chopper }
        readonly struct Style
        {
            public readonly Kit kit;
            public readonly Habit habit;
            public readonly int strength, agility, skill, length, shift, roll;
            public readonly string projectile, cover, rising, counter, drive, close;
            public readonly int reach, wind, delay, force;
            public readonly ImpactKind impact;
            public Style(Kit kit,Habit habit,int strength,int agility,int skill,int length,
                int shift,int roll,string cover,string rising,string counter,string drive,string close,
                string projectile,ImpactKind impact,int reach,int wind,int delay,int force)
            {
                this.kit=kit; this.habit=habit; this.strength=strength; this.agility=agility;
                this.skill=skill; this.length=length; this.shift=shift; this.roll=roll;
                this.cover=cover; this.rising=rising; this.counter=counter; this.drive=drive; this.close=close;
                this.projectile=projectile; this.impact=impact; this.reach=reach;
                this.wind=wind; this.delay=delay; this.force=force;
            }
        }
        readonly struct Stroke
        {
            public readonly int line, leg, yaw, pitch, lean, offset, power, reach, wind, delay, impulse;
            public readonly ImpactKind kind;
            public readonly GuardKind guard;
            public readonly LegPath legPath;
            public readonly bool weapon, finish;
            public Stroke(ImpactKind kind,GuardKind guard,int line,int leg,int yaw,int pitch,int lean,int offset,
                int power,int reach,int wind,int delay,int impulse,bool weapon=false,bool finish=false,LegPath legPath=LegPath.None)
            {
                this.kind=kind; this.guard=guard; this.legPath=legPath; this.line=line; this.leg=leg;
                this.yaw=yaw; this.pitch=pitch; this.lean=lean; this.offset=offset;
                this.power=power; this.reach=reach; this.wind=wind; this.delay=delay; this.impulse=impulse;
                this.weapon=weapon; this.finish=finish;
            }
        }

        // Reach is absolute on a body technique; an equipped stroke carries a
        // signed adjustment relative to that particular weapon's fitted reach.
        static Stroke Motion(string key)
        {
            switch(key){
                //                                                     line leg yaw pitch lean flank dmg reach hit recovery push
                case "jab":    return new Stroke(ImpactKind.Blunt,GuardKind.None,   1,0,  5,  3, 2,  4,  5,134, 6,13, 9);
                case "palm":   return new Stroke(ImpactKind.Blunt,GuardKind.Check,  0,0,  3, -2, 4,  7,  6,131, 7,15,17);
                case "cross":  return new Stroke(ImpactKind.Blunt,GuardKind.None,   2,0, -8,  3, 5, -6, 10,143,10,18,22);
                case "hook":   return new Stroke(ImpactKind.Blunt,GuardKind.None,   1,0, 12,  7, 4, 10, 10,127,10,17,23);
                case "body":   return new Stroke(ImpactKind.Blunt,GuardKind.Slip,   0,0,-10, -8, 6,-10,  8,128, 9,16,15);
                case "lift":   return new Stroke(ImpactKind.Blunt,GuardKind.None,   1,0, -6, 13, 2, -4, 11,121,11,19,26);
                case "elbow":  return new Stroke(ImpactKind.Blunt,GuardKind.Block,  1,0,-13,  4, 4, -7, 11,116,10,17,21);
                case "check":  return new Stroke(ImpactKind.Blunt,GuardKind.Check,  0,0,  6,  1, 3,  3,  5,125, 6,12,16);
                case "beat":   return new Stroke(ImpactKind.Blunt,GuardKind.Parry,  2,0, -7,  6, 2,-12,  6,132, 8,14,12);
                case "ram":    return new Stroke(ImpactKind.Blunt,GuardKind.Block,  0,0,  7, -4, 8,  9, 10,119,11,18,41);
                case "frame":  return new Stroke(ImpactKind.Blunt,GuardKind.Block,  0,0,  4, -1, 2,  8,  5,130, 8,15,24);
                case "grip":   return new Stroke(ImpactKind.Blunt,GuardKind.Clinch, 0,0, -4, -3, 4, -3,  6,123, 7,14, 8);
                case "drag":   return new Stroke(ImpactKind.Throw,GuardKind.Clinch, 2,0,-11, -8, 5,-15, 10,121,11,20,21);
                case "turn":   return new Stroke(ImpactKind.Throw,GuardKind.Clinch, 0,0, 15, -6, 7, 17, 13,116,14,22,38);
                case "drop":   return new Stroke(ImpactKind.Throw,GuardKind.None,   3,0, -9,-13, 9,-11, 15,114,17,25,43);
                case "bind":   return new Stroke(ImpactKind.Lock,GuardKind.Clinch,  2,0,  8,  4, 5,  5, 10,119,12,20,10);
                case "hold":   return new Stroke(ImpactKind.Lock,GuardKind.Clinch,  0,0,-13, -4, 7,-11, 14,113,17,26,10,false,true);
                case "neck":   return new Stroke(ImpactKind.Lock,GuardKind.Clinch, 1,0, -8,  6, 4, 11, 14,115,18,28,10,false,true);
                case "pin":    return new Stroke(ImpactKind.Throw,GuardKind.Clinch, 3,0, 13,-11, 8, 13, 16,114,18,27,36,false,true);
                case "strip":  return new Stroke(ImpactKind.Disarm,GuardKind.Parry, 2,0,-12,  2, 3,-12,  4,121,13,23,11);
                case "tap":    return new Stroke(ImpactKind.Blunt,GuardKind.Check,  3,1,  4, -6,-1,  5,  5,139, 7,13, 9,legPath:LegPath.FootCheck);
                case "boot":   return new Stroke(ImpactKind.Blunt,GuardKind.None,   3,2, -9, -9, 3, -8,  9,149,11,17,19,legPath:LegPath.LowRound);
                case "knee":   return new Stroke(ImpactKind.Blunt,GuardKind.Check,  0,1,  6,  5,-2,  7,  8,120, 9,16,16,legPath:LegPath.Knee);
                case "drive":  return new Stroke(ImpactKind.Blunt,GuardKind.None,   0,2, -7,  7, 2, -8, 11,126,12,18,25,legPath:LegPath.Knee);
                case "toe":    return new Stroke(ImpactKind.Blunt,GuardKind.None,   0,1,  2,  3,-3,  6,  8,157, 9,16,22,legPath:LegPath.FrontKick);
                case "heel":   return new Stroke(ImpactKind.Blunt,GuardKind.None,   0,2, -6,  5,-5, -7, 12,163,13,20,36,legPath:LegPath.HeelPush);
                case "arc":    return new Stroke(ImpactKind.Blunt,GuardKind.None,   1,1, 11, 10,-6, 13, 10,159,13,21,18,legPath:LegPath.Crescent);
                case "wheel":  return new Stroke(ImpactKind.Blunt,GuardKind.None,   1,2,-15, 12,-7,-15, 14,167,17,24,32,legPath:LegPath.HighRound);
                case "sweep":  return new Stroke(ImpactKind.Sweep,GuardKind.None,   3,1, 12, -8, 4,  8,  7,140,10,18,18,legPath:LegPath.Sweep);
                case "reap":   return new Stroke(ImpactKind.Sweep,GuardKind.None,   3,2,-13,-10, 6, -9, 10,145,13,21,27,legPath:LegPath.Reap);
                case "trip":   return new Stroke(ImpactKind.Sweep,GuardKind.Clinch, 3,1,  7, -5, 6, 11,  8,121,11,19,26,legPath:LegPath.Trip);
                case "hookleg":return new Stroke(ImpactKind.Sweep,GuardKind.Clinch, 3,2,-10, -7, 7,-14, 11,119,14,20,32,legPath:LegPath.Hook);
                case "brace":  return new Stroke(ImpactKind.Blunt,GuardKind.Block,  3,1,  4, -2,-2,  7,  4,124, 7,13,12,legPath:LegPath.ShinBlock);
                case "pivot":  return new Stroke(ImpactKind.Blunt,GuardKind.Slip,   3,2, -7, -3, 1,-16,  5,123, 9,15,15,legPath:LegPath.Pivot);
                case "point":  return new Stroke(ImpactKind.Thrust,GuardKind.None,  2,0, -4,  0, 5, -3, 10,  0,11,18,22,true);
                case "rise":   return new Stroke(ImpactKind.Thrust,GuardKind.None,  1,0, -6,  9, 4, -7, 11, -7,12,19,21,true);
                case "low":    return new Stroke(ImpactKind.Thrust,GuardKind.None,  3,0, -3,-10, 8, -2,  9,-11,12,18,17,true);
                case "stop":   return new Stroke(ImpactKind.Thrust,GuardKind.Check, 0,0,  3,  1, 1,  6,  8, -9, 9,16,22,true);
                case "lunge":  return new Stroke(ImpactKind.Thrust,GuardKind.None,  2,0, -8,  2, 9, -6, 13,  9,14,22,29,true);
                case "cut":    return new Stroke(ImpactKind.Cut,GuardKind.None,     0,0,-11, -4, 4,-10, 10, -4,11,18,23,true);
                case "chop":   return new Stroke(ImpactKind.Cut,GuardKind.None,     1,0, -6, 13, 7, -3, 15,  0,16,24,35,true);
                case "draw":   return new Stroke(ImpactKind.Cut,GuardKind.Retreat,  2,0, 10,  4, 1, 11,  9,-12,10,16,15,true);
                case "rake":   return new Stroke(ImpactKind.Cut,GuardKind.None,     3,0,-12,-11, 6,-11, 10, -9,13,21,21,true);
                case "back":   return new Stroke(ImpactKind.Cut,GuardKind.Parry,    2,0, 12,  6, 3, 14, 11, -7,12,20,22,true);
                case "carve":  return new Stroke(ImpactKind.Cut,GuardKind.None,     1,0,  9, 11, 2,  8, 12, -5,13,21,25,true);
                case "haft":   return new Stroke(ImpactKind.Blunt,GuardKind.Block,  0,0, -7, -3, 4, -5,  7,-47, 8,15,21,true);
                case "butt":   return new Stroke(ImpactKind.Blunt,GuardKind.Parry,  2,0, 10,  4, 3,  9,  8,-53,10,18,27,true);
                case "swing":  return new Stroke(ImpactKind.Blunt,GuardKind.None,   0,0,-12, -3, 6,-10, 12, -2,13,21,34,true);
                case "pound":  return new Stroke(ImpactKind.Blunt,GuardKind.None,   1,0, -7, 12, 8, -6, 16,  0,17,25,42,true);
                case "lowbar": return new Stroke(ImpactKind.Blunt,GuardKind.None,   3,0, 13,-11, 7, 14, 10, -9,13,20,27,true);
                case "lever":  return new Stroke(ImpactKind.Disarm,GuardKind.Parry, 2,0, 14,  3, 4, 15,  5,-23,13,23,15,true);
                case "rim":    return new Stroke(ImpactKind.Blunt,GuardKind.Shield, 1,0,  9,  7, 3, 13,  7,-55, 9,17,20,true);
                case "board":  return new Stroke(ImpactKind.Blunt,GuardKind.Shield, 0,0,  5, -2, 7,  8,  9,-57,11,19,39,true);
                default: throw new InvalidOperationException("Unknown contact "+key);
            }
        }
        // In, out and down are relative to the current facing. Entries are in
        // StrokeBuffer order. Preparation and recovery are independent so a
        // short retreat into a counter differs from a long disengagement.
        readonly struct Approach
        {
            public readonly int step, shift, turn, pitch, lean, wind, delay, power, reach;
            public readonly GuardKind guard;
            public Approach(int step,int shift,int turn,int pitch,int lean,int wind,int delay,int power,int reach,GuardKind guard)
            {
                this.step=step; this.shift=shift; this.turn=turn; this.pitch=pitch;
                this.lean=lean; this.wind=wind; this.delay=delay; this.power=power;
                this.reach=reach; this.guard=guard;
            }
        }
        static readonly Approach[] approaches={
            new Approach( 0,  0, 0, 0, 0, 0, 0, 0, 0,GuardKind.None),
            new Approach( 1,  5,-2, 4, 1, 2, 1, 1, 2,GuardKind.None),     // down, in
            new Approach(-1,-11,-3, 2,-2, 2, 0, 0,-2,GuardKind.Slip),     // down, out
            new Approach( 1, -4, 1,-4, 2, 1, 1, 1, 1,GuardKind.Check),    // in, down
            new Approach(-1, 13, 4,-3,-1, 3, 0, 0,-2,GuardKind.Block),    // out, down
            new Approach( 1,  9, 2, 1, 2, 3, 1, 2, 3,GuardKind.Parry),   // out, in
            new Approach(-1, -8,-2,-1,-2, 1,-1, 0,-1,GuardKind.Retreat), // in, out
            new Approach( 1, -6,-4, 2, 3, 4, 3, 3, 5,GuardKind.None),     // in twice
            new Approach(-1,  4, 1, 0,-3, 3,-2,-1,-4,GuardKind.Retreat), // out twice
            new Approach( 0,  7, 3,-4, 3, 2, 2, 1, 0,GuardKind.Slip),    // down twice
            new Approach( 0, -3,-1, 2, 1,-1, 0, 0, 1,GuardKind.None),     // light upper link
            new Approach( 0,  6, 3, 0, 2, 1, 2, 2,-2,GuardKind.None),     // heavy upper link
            new Approach( 0, -7,-3,-2, 0, 1, 1, 1, 2,GuardKind.Check),    // light lower link
            new Approach( 1, 10, 2, 1, 1, 2, 2, 1, 3,GuardKind.None)      // heavy lower link
        };
        static int Limit(int n,int lo,int hi)=>Math.Max(lo,Math.Min(n,hi));

        // Evaluate a technique against the fighter's own school and the
        // present opening. Publication ID matters even when two rigs match.
        internal static float Training(Fighter f,CombatMove m,float gap,bool reply,bool pressed,bool grip,bool hurt){
            var n=Number(f);var s=styles[n-1];
            bool close=gap<137;
            bool tie=m.impact==ImpactKind.Lock||m.impact==ImpactKind.Throw;
            bool quick=m.hit<=12;
            bool off=m.defense==GuardKind.Slip||m.step<0;
            bool check=m.defense==GuardKind.Parry||m.defense==GuardKind.Check;
            bool low=m.line==3;
            float rank=1;
            switch(s.habit){
                case Habit.Hold:rank=m.defense==GuardKind.Shield||quick&&pressed?2.15f:m.step>0?.72f:1;break;
                case Habit.Point:rank=m.impact==ImpactKind.Thrust&&!close?2.3f:close&&quick?1.58f:1;break;
                case Habit.Brace:rank=pressed&&m.push>26?2:!quick&&!pressed?1.38f:1;break;
                case Habit.Counter:rank=reply&&check?2.37f:off||check?1.48f:1;break;
                case Habit.Flow:rank=quick||m.side*s.shift>0?1.48f:1;break;
                case Habit.Exit:rank=off||!close&&m.ranged?2.04f:1;break;
                case Habit.Spring:rank=m.step>0&&!close||m.lower?1.73f:1;break;
                case Habit.Press:rank=m.step>0||m.push>28?1.67f:off?.74f:1;break;
            }
            bool strength=s.strength>s.agility+6;
            if(strength&&m.push>26||!strength&&quick)rank*=1.19f;
            // The four signature actions in Equipped have tactical uses.
            if(m.slot==5&&pressed||m.slot==21&&reply||m.slot==29&&!close&&!pressed||
               m.slot==44&&close)rank*=1.65f+s.skill*.01f;
            if(m.weapon&&s.length>=190&&close)rank*=m.range>167?.35f:1.55f;
            if(hurt&&!quick&&!off)rank*=.65f;
            switch(n){
                case 49: return rank*(m.stroke=="palm"||check||m.legPath==LegPath.Crescent?2.3f:1);
                case 50: return rank*(close&&m.legPath==LegPath.Knee||!close&&low?3.6f:1);
                case 51: return rank*(tie&&grip?5:m.stroke=="palm"||m.stroke=="ram"||m.stroke=="grip"?3.4f:off?.28f:1);
                case 52: return rank*(grip&&tie?6:!grip&&m.stroke=="grip"?5:reply&&m.impact==ImpactKind.Sweep?3:1);
                case 53: return rank*(reply&&quick||!close&&m.legPath==LegPath.FrontKick?2.75f:1);
                case 54: return rank*(grip&&m.impact==ImpactKind.Lock?6:m.stroke=="drag"||m.stroke=="grip"?3.9f:1);
                case 55: return rank*(m.legPath==LegPath.Crescent||m.impact==ImpactKind.Sweep||off?2.85f:1);
                case 56: return rank*(m.lower&&!close?3.9f:close&&off?2.5f:1);
                case 57: return rank*(close&&tie||!close&&low?2.45f:1);
                case 58: return rank*(m.stroke=="jab"||m.stroke=="cross"||m.stroke=="hook"||off?3:1);
                case 59: return rank*(tie||m.stroke=="grip"||m.legPath==LegPath.Reap?3.25f:1);
                case 60: return rank*(close&&!m.lower&&m.impact==ImpactKind.Blunt||low?2.15f:1);
                default: return rank;
            }
        }
        static CombatMove[] Build(int number)
        {
            var style=styles[number-1];
            var moves=new CombatMove[Count*2];
            bool hands=style.kit==Kit.Bare;
            var phrases=Bare(hands?number:0).Split('|');
            if(!hands)AdaptToStance(style,phrases);
            var entry=Entry(style.habit).Split('|');
            var blade=hands?null:Primary(style.kit).Split('|');
            for(int slot=0;slot<Count;slot++){
                int path=slot/4;
                var opening=path==0||hands?"":entry[path-1]+" / ";
                var free=Compose(number,style,slot,opening,phrases[slot]);
                moves[Count+slot]=free;
                if(hands){moves[slot]=free;continue;}
                if(path==13){moves[slot]=Release(style,slot);continue;}
                string replace=Equipped(style,slot,blade);
                moves[slot]=replace==null?free:Compose(number,style,slot,opening,replace);
                if(!moves[slot].weapon)moves[Count+slot]=moves[slot];
            }
            return moves;
        }

        // A sidearm leaves a checking hand free. A long weapon changes the
        // guard and how far a foot can travel before the base is compromised.
        // Stance-specific secondary actions also stay available after a disarm.
        static void AdaptToStance(Style s,string[] p)
        {
            bool longGrip=s.kit==Kit.Pike||s.kit==Kit.Longsword||s.kit==Kit.Staff||
                s.kit==Kit.Hook||s.kit==Kit.Polearm||s.kit==Kit.Katana;
            bool shield=s.cover.Length>0;
            switch(s.habit){
                case Habit.Hold:
                    p[0]="frame Forearm brace"; p[2]="brace Shin block"; p[3]="heel Breakaway heel";
                    p[6]="knee Braced knee"; p[11]="pivot Receding stop"; p[14]="trip Blocking step";
                    p[19]="boot Low stop"; p[22]="toe Repelling kick"; p[30]="trip Foot block";
                    p[36]="frame Guard brace"; p[43]="reap Crossing reap"; p[46]="brace Posted shin";
                    break;
                case Habit.Point:
                    p[0]="palm Hand post"; p[2]="toe Lead push kick"; p[3]="heel Long heel";
                    p[6]="tap Stop step"; p[10]="sweep Retreating sweep"; p[14]="knee Knee shield";
                    p[16]="beat Hand deflection"; p[22]="tap Light stop"; p[26]="toe Push off";
                    p[30]="toe Extended kick"; p[38]="sweep Reach sweep"; p[46]="trip Inside step";
                    break;
                case Habit.Press:
                    p[0]="check Lead check"; p[2]="knee Short knee"; p[3]="boot Low kick";
                    p[4]="ram Driving shoulder"; p[10]="tap Ankle stop"; p[14]="knee Driving knee";
                    p[19]="reap Rear reap"; p[22]="trip Inside catch"; p[30]="sweep Rushing sweep";
                    p[36]="elbow Shoulder line"; p[43]="heel Heel drive"; p[50]="knee Advancing knee";
                    break;
                case Habit.Brace:
                    p[0]="frame High brace"; p[2]="tap Foot check"; p[3]="boot Rear shin kick";
                    p[6]="knee Planted knee"; p[11]="boot Low round"; p[14]="brace Dropped shin";
                    p[18]="trip Foot stop"; p[22]="sweep Fixed sweep"; p[30]="toe Body kick";
                    p[36]="ram Shoulder drive"; p[42]="trip Leg bar"; p[50]="brace Leg guard";
                    break;
                case Habit.Counter:
                    p[0]="beat Hand parry"; p[2]="tap Instep check"; p[3]="reap Rear reap";
                    p[4]="hook Angled hook"; p[10]="knee Drawn knee"; p[14]="sweep Inside sweep";
                    p[19]="reap Late reap"; p[22]="knee Meeting knee"; p[26]="trip Delayed trip";
                    p[30]="toe Intercepting foot"; p[38]="brace Leg shield"; p[43]="pivot Angled exit";
                    break;
                case Habit.Flow:
                    p[0]="jab Short jab"; p[2]="sweep Foot sweep"; p[3]="drive Rear knee";
                    p[6]="knee Rising knee"; p[11]="boot Turning kick"; p[14]="toe Quick extension";
                    p[18]="sweep Half sweep"; p[22]="trip Turning trip"; p[30]="sweep Scything step";
                    p[36]="drag Inside drag"; p[42]="knee Folding knee"; p[50]="sweep Switch sweep";
                    break;
                case Habit.Exit:
                    p[0]="check Hand stop"; p[2]="toe Short push"; p[3]="boot Low round";
                    p[4]="palm Hand wedge"; p[10]="tap Fading check"; p[14]="sweep Crossing foot";
                    p[19]="heel Push off"; p[22]="knee Knee check"; p[26]="tap Low interruption";
                    p[30]="toe Stopping foot"; p[43]="reap Breakaway reap"; p[50]="brace Folded shin";
                    break;
                case Habit.Spring:
                    p[0]="jab High jab"; p[2]="knee Lead knee"; p[3]="heel Skipping kick";
                    p[4]="lift Short lift"; p[10]="toe Spring kick"; p[14]="sweep Landing sweep";
                    p[18]="knee Raised knee"; p[22]="tap Light step"; p[30]="knee Rushing knee";
                    p[36]="ram Low shoulder"; p[42]="toe Push kick"; p[50]="trip Step behind";
                    break;
            }
            if(longGrip){
                p[0]="frame Close guard"; p[2]="tap Low stop";
                p[3]=s.habit==Habit.Point?"boot Long low kick":"drive Short rear knee";
                p[4]="check Upper check"; p[12]="ram Short shoulder"; p[40]="frame Forearm block";
            }
            if(shield){
                p[4]="frame Upper guard"; p[8]="elbow Close elbow"; p[36]="ram Short shoulder";
                p[48]="frame Crooked arm"; p[2]=s.habit==Habit.Press?"knee Shield-side knee":"tap Low check";
                if(s.habit==Habit.Hold)p[3]="drive Rear knee";
            }
        }

        static string Equipped(Style style,int slot,string[] blade)
        {
            // Four hand-authored actions distinguish even fighters bearing
            // the same weapon and entering with the same footwork.
            switch(slot){
                case 5:return style.rising;
                case 21:return style.counter;
                case 29:return style.drive;
                case 44:return style.close;
            }
            // Carry the fighter's own entry, engagement and exit through
            // different footwork. The stroke selects the actual motion, guard,
            // damage type and contact line as well as the displayed name.
            switch(slot){
                case 9:return style.counter;
                case 13: case 37:return style.rising;
                case 25:return style.drive;
                case 33:return style.counter;
            }
            if(slot%4==1)return blade[slot/4];
            if(style.cover.Length!=0){
                switch(slot){
                    case 0:return "board "+style.cover+" check";
                    case 4:return "rim Rising rim";
                    case 12:return "board Low shield press";
                    case 16:return "rim Shield edge";
                    case 20:return "board Returning shield";
                    case 28:return "board Shield rush";
                    case 32:return "rim Shield recovery";
                    case 40:return "rim Upper rim";
                }
            }
            switch(style.kit){
                case Kit.Pike:case Kit.Lance:case Kit.Spear:case Kit.ShortSpear:
                    if(slot==7)return "point Low carry thrust";
                    if(slot==15)return "haft Closing shaft";
                    if(slot==31)return "lunge Running point";
                    if(slot==39)return "lowbar Shaft sweep";
                    if(slot==47)return "stop Shortened point";
                    break;
                case Kit.Katana:case Kit.Longsword:case Kit.Sword:case Kit.Saber:case Kit.Gladius:case Kit.Rapier:
                    if(slot==7)return "carve Short rising edge";
                    if(slot==15)return "cut Belt line cut";
                    if(slot==23)return "lunge Passing point";
                    if(slot==39)return "butt Short pommel";
                    if(slot==47)return "back Returning edge";
                    break;
                case Kit.Hook:case Kit.Polearm:case Kit.Axe:case Kit.Chopper:case Kit.Obsidian:
                    if(slot==7)return "swing Flat blow";
                    if(slot==15)return "haft Haft check";
                    if(slot==23)return "lever Wrist lever";
                    if(slot==31)return "chop Full-weight chop";
                    if(slot==47)return "draw Short return";
                    break;
                case Kit.Club:case Kit.Staff:
                    if(slot==7)return "swing Turning blow";
                    if(slot==15)return "haft Midshaft stop";
                    if(slot==23)return "butt End strike";
                    if(slot==31)return "pound Falling strike";
                    if(slot==47)return "lever Handle turn";
                    break;
            }
            return null;
        }

        static CombatMove Compose(int n,Style s,int slot,string opening,string stroke)
        {
            int path=slot/4,split=stroke.IndexOf(' ');
            string label=opening+stroke.Substring(split+1);
            var m=Motion(stroke.Substring(0,split));
            var a=approaches[path];
            bool board=m.guard==GuardKind.Shield;
            bool grapple=m.kind==ImpactKind.Lock||m.kind==ImpactKind.Throw;
            bool signature=slot==5||slot==21||slot==29||slot==44;
            var guard=m.guard!=GuardKind.None?m.guard:a.guard;
            int tempo=(s.agility-75)/10;
            int control=(s.skill-82)/7;
            int mass=(s.strength-75)/8;
            int skill=signature?1:0;
            int reach=board?133+(s.strength-79)/4:m.weapon?Math.Max(123,s.length+m.reach):m.reach;
            // Preserve the lead and weight transfer of the fighter on
            // directional entries, including lower-body actions. A compact
            // stance commits less distance and can return to guard sooner.
            bool angled=path>=1&&path<=9&&s.kit!=Kit.Bare&&slot%4!=1;
            bool outside=(s.shift<0)^(a.shift<0);
            int stride=Limit((s.agility-78)/5+Math.Abs(s.shift)/6,0,5);
            if(angled){
                int angle=Math.Abs(s.roll);
                string entry=angle>=8?(outside?"Arc out":"Arc in"):
                    stride>=3?(outside?"Long outside":"Long inside"):
                    outside?"Short outside":"Short inside";
                if(path==1||path==2||path==5||path==6){
                    label=entry+" / "+stroke.Substring(split+1);
                }
                int rotation=Limit(s.roll/3,-3,3);
                if(path==3||path==4||path==7||path==8){
                    string pressure=s.strength>=86?"Drive":s.skill>=94?"Probe":"Step";
                    label=pressure+(rotation<0?" left / ":rotation>0?" right / ":" straight / ")+label;
                }
                reach+=stride-(outside?2:0)+(outside?-rotation:rotation);
            }
            int yaw=m.yaw+a.turn+s.roll/3;
            int pitch=m.pitch+a.pitch;
            int lean=m.lean+a.lean;
            int side=m.offset+a.shift+s.shift;
            int weight=slot<4?5:4+skill*2;
            int wind=m.wind+a.wind-tempo;
            int delay=m.delay+a.delay-control;
            int power=m.power+a.power+(m.power>=8?mass:mass/2)+skill;
            int impulse=m.impulse+mass+(a.step>0?a.power*3:0);
            if(m.weapon&&slot%4==3){
                // The F variant transfers through the rear hip. Its long arc
                // arrives later and costs more recovery than a direct S entry.
                power+=2; wind+=2; delay+=2; yaw+=3*Math.Sign(m.yaw);
                side+=6*Math.Sign(m.offset); lean++; impulse+=6;
            }
            switch(s.habit){
                case Habit.Hold:
                    if(board||guard==GuardKind.Block)weight+=3;
                    else if(a.step==0)weight++;
                    if(a.step<0)weight--;
                    impulse+=3;lean--;break;
                case Habit.Point:
                    if(reach>=155)weight+=3;
                    reach+=3;lean++;yaw-=Math.Sign(yaw);break;
                case Habit.Press:
                    if(a.step>0){weight+=3;wind--;impulse+=3;}
                    if(a.step<0)weight-=2;
                    lean++;break;
                case Habit.Brace:
                    if(m.power>=10){weight+=2;power++;wind++;delay++;}
                    if(guard==GuardKind.Block)weight+=2;
                    lean--;impulse+=4;break;
                case Habit.Counter:
                    if(guard==GuardKind.Check||guard==GuardKind.Parry||path==5){weight+=3;wind--;}
                    if(path==7)weight-=2;
                    delay--;break;
                case Habit.Flow:
                    if(path>=10||m.line==2)weight+=2;
                    side+=4*Math.Sign(a.shift);yaw+=Math.Sign(m.yaw);delay--;break;
                case Habit.Exit:
                    if(a.step<0||guard==GuardKind.Slip){weight+=3;delay-=2;}
                    side+=4*Math.Sign(m.offset);lean--;break;
                case Habit.Spring:
                    if(path==1||path==7||m.leg!=0){weight+=2;wind--;}
                    pitch+=2;lean++;delay++;break;
            }
            if(angled){
                int lead=outside?-1:1;
                side+=lead*(3+stride)+s.shift/3;
                yaw+=lead*(1+Math.Abs(s.roll)/4);
                lean+=stride>=3?1:-1;
                delay+=stride>=3?1:-1;
                if(outside&&stride>=2)wind++;
            }
            if(m.weapon&&slot%4==1&&path>=2&&path<=9){
                // Off-hand side and loaded shoulder determine the short path.
                // A cut across the guard takes more commitment than the return.
                int turn=Math.Sign(s.roll)*Math.Sign(yaw);
                int extension=Limit(s.shift/5,-3,3);
                bool entry=a.step>0;
                wind+=turn;
                delay+=entry?turn:-turn;
                reach+=entry?extension:-extension;
                lean+=turn; pitch+=extension;
                yaw+=s.roll/4;
                impulse+=entry?2*turn:-turn;
            }
            // On a short blade the lead shoulder and the rear step govern
            // how far the point travels. Crossing the lead costs time on
            // entry. A loaded return recovers that time on the way out.
            if((s.kit==Kit.Knife||s.kit==Kit.Dagger)&&slot>=4){
                // A short blade gives up reach in return for a shorter
                // recovery path. A light-footed fighter can change line sooner.
                if(s.length<156&&s.agility>=90){delay-=3;wind--;}
                if(s.habit==Habit.Spring&&a.step>0)wind--;
                int hand=(slot&1)==0?1:-1;
                int cross=hand*Math.Sign(s.shift);
                int roll=Limit(s.roll*hand,-9,9);
                int load=Limit((s.strength-s.agility)/6,-2,2);
                int travel=Limit((s.shift*hand+roll)/3,-5,5);
                int reachBias=a.step<0?-travel:travel;
                reach+=reachBias;side+=hand*load;lean+=reachBias/2;
                pitch+=roll/3;yaw+=cross+roll/4;
                if(cross<0&&a.step>=0)wind++;
                if(a.step!=0)delay+=Limit((roll+load*2)/5,-2,2);
                if(m.leg==0&&a.step>0)impulse+=load+reachBias/2;
                if(path==3||path==7){
                    int separator=label.IndexOf(" / ",StringComparison.Ordinal);
                    if(separator>=0)label=(cross<0?"Cross step":roll>=5?"Turn in":"Lead step")+label.Substring(separator);
                }
            }
            if((path==2||path==6)&&!grapple){
                // Wide stances pivot over the planted foot. A narrow base
                // can turn the trunk first, followed by the near shoulder.
                bool wide=Math.Abs(s.shift)>=6;
                bool deep=Math.Abs(s.roll)>=6;
                int direction=(path==2?1:-1)*Math.Sign(s.roll);
                int extra=wide?2:1;
                yaw+=direction*(deep?4:2);side+=direction*extra;
                lean+=deep?1:-1;reach+=(wide?1:-1)*extra;
                if(deep)delay++;else if(!wide)wind--;
                string pivot=wide?(deep?"Long pivot":"Plant and turn"):(deep?"Hip turn":"Short pivot");
                label=pivot+(path==2?" in / ":" out / ")+stroke.Substring(split+1);
            }
            if(m.weapon&&!board)weight+=2;
            if(m.finish)weight-=2;
            if(n==51||n==52||n==54||n==59){
                if(grapple||m.guard==GuardKind.Clinch)weight+=3;
                if(n==51&&m.leg==0&&!grapple){impulse+=18;weight+=2;}
            }
            if((n==50||n==55||n==56||n==60)&&m.leg!=0)weight+=2;
            // Describe and animate the foot placement of side entries. Preserve
            // the name of the actual strike and its damage and active window.
            if(path>0&&path<13&&s.kit!=Kit.Bare&&!grapple){
                int lateral=Limit((s.shift*2+a.shift+s.roll)/5,-6,6);
                side+=lateral;
                yaw+=Limit(lateral/2,-3,3);
                lean+=Math.Abs(lateral)>=4?1:0;
                // The leading side and turn depth qualify the original footwork
                // cue, including the deliberate reverse on a withdrawal.
                int separator=label.LastIndexOf(" / ",StringComparison.Ordinal);
                if(separator>0){
                    // Alternate between a shoulder-led turn and a step led by
                    // the hips. The direction follows the side actually loaded.
                    bool shoulder=(slot&1)==0;
                    int turn=shoulder?s.roll:s.shift;
                    int angle=Limit(turn/3,-4,4);
                    yaw+=angle;
                    pitch+=shoulder?Math.Abs(angle):-Math.Abs(angle);
                    string lead=Math.Abs(turn)<3?"Square":Math.Abs(turn)<7?
                        (turn<0?"Left":"Right"):(turn<0?"Wide left":"Wide right");
                    string cue=label.Substring(0,separator);
                    // Retain the prior entry and pivot distinctions. Compact
                    // direction cues prevent long descriptions hiding the strike.
                    if(cue.Contains(" left")||cue.Contains(" right"))
                        lead=shoulder?"Shoulder":"Hip";
                    label=lead+" "+cue.ToLowerInvariant()+label.Substring(separator);
                }
            }
            if(n==58&&m.leg!=0){weight-=3;power=Math.Min(4,power);}
            // Distinct weight transfers on the two closest pairs of kits.
            // Keep the basic attack timings and authored combination inputs.
            if(slot>=4&&s.kit!=Kit.Bare&&n==97){
                // Committed diagonal entry. The return takes another beat
                // after a long step, while a withdrawal gives up reach.
                int sign=a.step<0?-1:1;
                side+=sign*6;yaw+=sign*3;lean+=sign*2;
                reach+=sign*3;delay+=sign;wind+=a.step>0?1:0;
            }
            if(slot>=4&&s.kit==Kit.Bare&&n==60&&!grapple){
                // Short close-range entries, with more rotation on the
                // planted side and a longer reset after a knee or kick.
                if(m.leg==0){reach-=3;lean+=2;wind--;yaw+=Math.Sign(yaw)*2;}
                else {side+=5;pitch+=2;delay+=2;lean--;}
            }
            if(n>=61&&n<=100&&guard==GuardKind.Check)weight++;
            int pose=m.leg!=0?5:board?4:m.weapon||(!grapple&&m.kind==ImpactKind.Blunt&&m.power>=10)?6:4;
            int damage=Limit(power,3,22);
            return new CombatMove(slot,label,m.kind,guard,m.line,a.step,damage,Limit(reach+a.reach,108,260),
                Limit(wind,5,24),Limit(delay,11,31),Limit(impulse,6,68),
                Limit(9+damage/2+(grapple?6:m.kind==ImpactKind.Sweep?4:m.kind==ImpactKind.Disarm?7:0),10,27),pose,
                Limit(yaw,-19,19),Limit(pitch,-16,16),Limit(lean,-9,12),Limit(side,-40,40),Limit(weight,1,10),
                m.leg,m.weapon,false,m.finish,m.legPath,stroke.Substring(0,split));
        }

        // The ranged follow-ups alter release, recovery, aim and commitment.
        // Their projectile type remains the one the equipped fighter carries.
        static CombatMove Release(Style s,int slot)
        {
            int i=slot-52;
            bool firearm=s.impact==ImpactKind.Shot;
            // A sidearm can clear the guard sooner than a shouldered long arm.
            // Leave reload cooldowns, range and projectile damage unchanged.
            bool compact=firearm&&s.projectile.IndexOf("pistol",StringComparison.OrdinalIgnoreCase)>=0;
            bool heavy=i==1;
            int step=i==2?-1:i==3?1:0;
            int wind=i==0?-3:i==1?5:i==2?1:3;
            int force=i==0?-2:i==1?3:i==2?-1:1;
            int line=i==0?0:i==1?1:i==2?3:2;
            string intent=i==0?"Quick":i==1?"Set high":i==2?"Falling back":"Advancing";
            return new CombatMove(slot,intent+" / "+s.projectile,s.impact,i==2?GuardKind.Retreat:GuardKind.None,
                line,step,Math.Max(4,s.force+force),s.reach*(i==0?78:i==1?100:i==2?82:91)/100,
                Math.Max(8,s.wind+wind-(compact?7:0)),s.delay+(heavy?4:i==2?2:0)-(compact?5:0),18+s.force+force,13+(heavy?4:0),6,
                s.roll/2+(i==1?-5:i==2?6:i==3?-3:1),i==1?7:i==2?-6:firearm?0:4,
                step*3+(heavy?1:0),s.shift+step*8,Limit(4+(s.habit==Habit.Exit&&i==2?3:0)+
                (s.habit==Habit.Press&&i==3?3:0)+(s.habit==Habit.Brace&&heavy?3:0),1,10),
                0,true,true,false);
        }
        static string Bare(int n)
        {
            switch(n){
                case 0: return
                    "jab Lead hand|cross Rear straight|tap Lead foot stop|heel Rear push kick|" +
                    "lift Short uppercut|cross Driving cross|toe Step kick|drive Rear knee|" +
                    "beat Hand beat|hook Check hook|brace Shin check|reap Outside reap|" +
                    "palm Body palm|ram Shoulder bump|trip Inside trip|boot Low kick|" +
                    "frame Hand frame|body Body counter|tap Foot check|pivot Rear pivot|" +
                    "beat Short parry|cross Return cross|toe Stop kick|heel Thrust kick|" +
                    "strip Grip break|hook Return hook|sweep Reaping step|boot Low return|" +
                    "ram Shoulder check|elbow Bent-arm drive|knee Step knee|heel Long push|" +
                    "jab Chasing hand|palm Space finder|brace Lifted shin|pivot Turning check|" +
                    "grip Short hold|drag Arm drag|trip Leg block|hookleg Outside trip|" +
                    "palm Quick palm|hook Second hook|sweep Low sweep|drive Rising knee|" +
                    "frame High frame|lift Return uppercut|knee Knee check|reap Rear sweep|" +
                    "check Short check|turn Shoulder turn|tap Foot tap|boot Low round|" +
                    "beat Forearm beat|cross Straight hand|toe Push off|hookleg Hooking trip";
                case 49: return
                    "palm Lead palm|cross Straight fist|tap Low foot check|heel Heel push|" +
                    "lift Rising palm|cross Bow stance punch|toe Front snap|drive Crossing knee|" +
                    "beat Returning hand|hook Turning fist|brace Raised shin|reap Outer circle|" +
                    "check Bridge hand|ram Shoulder bump|trip Low stance trip|boot Low instep|" +
                    "frame Crossed guard|body Sink and strike|tap Closing step|pivot Leg withdrawal|" +
                    "palm Returning palm|lift Rising fist|toe Yield and push|heel Side thrust|" +
                    "strip Empty-hand release|hook Passing knuckle|sweep Half-circle sweep|boot Turnback kick|" +
                    "ram Advancing shoulder|elbow Closing elbow|arc Leaping crescent|wheel Jumping round|" +
                    "jab Light backfist|beat Opening brush|brace Lifted guard|pivot Angled step|" +
                    "grip Low bridge|turn Waist turn|sweep Crouching sweep|hookleg Rear leg hook|" +
                    "palm Butterfly palm|body Short body punch|knee Palm and knee|heel Palm and push|" +
                    "elbow Folding elbow|hook Whip fist|arc Inside crescent|reap Fist and reap|" +
                    "check Returning bridge|cross Horse stance punch|toe Double snap|wheel Spinning heel|" +
                    "frame Landing guard|drag Sleeve turn|trip Falling step|drive Temple knee";
                case 50: return
                    "jab Lead jab|cross Rear straight|tap Inside low kick|boot Outside low kick|" +
                    "lift Rising elbow|elbow Step elbow|toe Lead teep|drive Long knee|" +
                    "beat Glove parry|hook Pull hook|brace Shin block|reap Counter sweep|" +
                    "grip Short collar tie|ram Clinch shove|knee Curving knee|drive Rear skip knee|" +
                    "frame Long guard|body Low hook|tap Teep check|pivot Angled check|" +
                    "check Glove frame|cross Counter straight|toe Stop teep|heel Rear teep|" +
                    "strip Catch and release|elbow Return elbow|sweep Foot catch sweep|boot Low return kick|" +
                    "palm Long push|elbow Jumping elbow|knee Step knee|drive Flying knee|" +
                    "jab Retreating jab|hook Check hook|brace High check|pivot Switch out|" +
                    "grip Inside tie|turn Clinch dump|trip Clinch trip|hookleg Knee block sweep|" +
                    "hook Short hook|cross Cross off jab|arc Switch round|wheel Rear round|" +
                    "beat Glove beat|lift Rising uppercut|toe Stabbing teep|drive Diagonal knee|" +
                    "frame Step frame|body Inside hook|knee Switch knee|wheel High round|" +
                    "elbow Spinning elbow|drag Collar pull|sweep Return sweep|heel Rear push";
                case 51: return
                    "palm Open-hand thrust|ram Shoulder drive|brace Lead foot block|pivot Rear pivot|" +
                    "palm Rising shove|lift High thrust|trip Inside foot stop|hookleg Outside heel hook|" +
                    "beat Slap down|drag Pull down|sweep Light foot sweep|pivot Turning retreat|" +
                    "grip Inside belt grip|ram Low charge|trip Knee block|hookleg Rear trip|" +
                    "frame Stiff-arm post|drag Sidestep pull|brace Lifted block|pivot Outside pivot|" +
                    "check Chest check|turn Inside belt throw|trip Foot prop|reap Leg trip|" +
                    "strip Hand peel|turn Outside belt throw|sweep Lateral sweep|hookleg Hook and turn|" +
                    "ram Opening charge|palm Double thrust|brace Driving step|pivot Rear foot drive|" +
                    "frame Extended frame|drag Hand pull|sweep Yielding sweep|reap Rear retreat hook|" +
                    "grip Low belt grip|drop Belt lift|trip Inner trip|hookleg Outside leg trip|" +
                    "palm Alternating thrust|hook Open hand slap|brace Short brace|pivot Rear foot turn|" +
                    "grip Overarm grip|turn Overarm throw|sweep Stepping sweep|reap Outer reap|" +
                    "check Forearm post|turn Underarm throw|trip Heel pick|pivot Corner turn|" +
                    "palm Edge push|drop Lift and drive|brace Ring-edge stand|hookleg Twisting trip";
                case 52: return
                    "grip Sleeve grip|drag Lapel pull|brace Foot prop|reap Outer reap|" +
                    "grip Deep lapel grip|turn Seoi nage|sweep De ashi barai|hookleg O uchi gari|" +
                    "beat Sleeve beat|turn Sumi otoshi|trip Sasae|pivot Pivot out|" +
                    "frame Collar frame|drop Tai otoshi|trip Hiza guruma|hookleg Ko soto gake|" +
                    "check Lapel check|drag Uki otoshi|brace Knee shield|reap Ko soto gari|" +
                    "palm Sleeve post|turn O goshi|trip Ko uchi gari|hookleg O soto gari|" +
                    "strip Grip peel|turn Harai goshi|sweep Okuri ashi barai|reap Counter reap|" +
                    "grip High grip|drop Drop seoi|sweep Hopping sweep|hookleg Uchi mata|" +
                    "frame Retreating post|drag Pull and circle|brace Stop step|pivot Rear foot pivot|" +
                    "grip Belt grip|drop Kata guruma|trip Foot wheel|hookleg Leg wheel|" +
                    "check Sleeve stop|turn Koshi guruma|sweep Advancing sweep|reap Sweeping hip|" +
                    "bind Overhook|hold Standing arm lock|trip Blocking foot|pivot Reverse pivot|" +
                    "frame Cross grip|turn Uki goshi|brace Staggered brace|hookleg O soto otoshi|" +
                    "neck Collar neck control|drop Sumi gaeshi|trip Inner heel block|reap Outer wheel";
                case 53: return
                    "jab Lead punch|cross Reverse punch|toe Front kick|heel Side kick|" +
                    "palm Forward palm|lift Rising punch|arc Front crescent|drive Forward knee|" +
                    "beat Inside block|hook Ridge hand|brace Shin guard|reap Turning sweep|" +
                    "check Downward block|body Low punch|tap Low side check|boot Low round|" +
                    "frame Outside block|elbow Rear elbow|trip Leg catch|pivot Body shift|" +
                    "jab Stepping fist|cross Lunging punch|toe Stop kick|heel Thrusting side|" +
                    "strip Wrist release|hook Reverse backfist|sweep Foot sweep|boot Return low kick|" +
                    "palm Long palm|cross Leaping straight|arc Jump front kick|wheel Jump round|" +
                    "beat High block|jab Retreating backfist|brace Knee lift|pivot Retreat pivot|" +
                    "grip Sleeve catch|turn Hip turn|sweep Low circular sweep|hookleg Rear hook|" +
                    "jab Double jab|elbow Horizontal elbow|toe Lead snap|wheel High round|" +
                    "check Knife hand block|lift Short uppercut|knee Rising knee|heel Back kick|" +
                    "frame Turn and guard|body Reverse body punch|arc Hook kick|wheel Spinning hook|" +
                    "palm Heel palm|hook Spinning backfist|trip Step through trip|reap Rear leg sweep";
                case 54: return
                    "frame Forearm frame|drag Arm drag|brace Lead knee shield|pivot Hip switch|" +
                    "grip Inside tie|turn Underhook turn|trip Ankle block|hookleg Outside hook|" +
                    "beat Grip deflection|bind Two-on-one|sweep Foot tap sweep|pivot Hip retreat|" +
                    "grip Collar tie|drop Double leg|trip Knee tap|hookleg Single leg|" +
                    "frame Collar frame|drag Snap down|brace Cross knee frame|pivot Angle escape|" +
                    "check Shoulder post|turn Body lock turn|trip Inside trip|reap Outside reap|" +
                    "strip Grip strip|bind Figure four|sweep Caught foot sweep|hookleg Leg entanglement|" +
                    "ram Shoulder entry|drop Running double|brace Step in block|pivot Hip pass|" +
                    "frame Elbow frame|drag Collar drag|sweep Retreating sweep|reap Rear foot pull|" +
                    "grip Belt control|turn Hip toss|trip Heel block|hookleg Ankle pick|" +
                    "check Wrist post|bind Arm wrap|brace Knee frame|pivot Turning pass|" +
                    "grip Overhook|hold Shoulder lock|sweep Reversal sweep|hookleg Outside trip|" +
                    "frame Inside frame|hold Arm extension|trip Corner trip|reap Hook sweep|" +
                    "neck Standing neck control|pin Clinch to pin|brace Low knee shield|pivot Hip turn";
                case 55: return
                    "palm Open palm|hook Turning hand|toe Bênção|heel Chapa|" +
                    "lift Rising hand|palm Ginga palm|arc Meia lua de frente|wheel Queixada|" +
                    "beat Hand brush|hook Counter swing|brace Shin lift|reap Rasteira|" +
                    "check Low hand guard|body Body turn|sweep Low foot sweep|boot Low round|" +
                    "frame Esquiva frame|elbow Turnback elbow|tap Foot feint check|pivot Negativa turn|" +
                    "palm Rebound palm|ram Shoulder pass|toe Push kick|wheel Armada|" +
                    "strip Wrist escape|beat Turning parry|arc Hooking crescent|heel Returning chapa|" +
                    "ram Shoulder rush|hook Springing hand|arc Air crescent|wheel Spinning crescent|" +
                    "frame Swaying frame|jab Long hand touch|brace Knee guard|pivot Ginga switch|" +
                    "grip Short clinch|turn Hip roll|sweep Half-turn trip|hookleg Crooked hook|" +
                    "palm Palm change|elbow Ginga elbow|toe Low push|wheel Martelo|" +
                    "check Hand screen|lift Rising forearm|knee Short knee|heel Backward thrust|" +
                    "beat Outside brush|body Low palm|arc Snap crescent|wheel Meia lua de compasso|" +
                    "frame Open guard|hook Spinning hand|trip Vingativa|reap Turning rasteira";
                case 56: return
                    "jab Lead fist|cross Body straight|toe Front snap|heel Side thrust|" +
                    "lift Rising block|cross Skipping punch|arc Inside crescent|wheel High roundhouse|" +
                    "beat Outward block|hook Pull backfist|brace Shin lift|reap Counter foot sweep|" +
                    "palm Short push|body Low reverse|tap Cut kick|boot Low turning kick|" +
                    "frame Double guard|elbow Back elbow|sweep Lead sweep|pivot Angled retreat|" +
                    "check Long frame|cross Lunging fist|toe Intercept kick|heel Back thrust|" +
                    "strip Wrist peel|hook Turning backfist|arc Hook kick|wheel Reverse turning kick|" +
                    "palm Leaping palm|ram Rushing shoulder|arc Jump front|wheel Flying roundhouse|" +
                    "jab Retreat jab|beat Inward block|brace Raised knee block|pivot Switch stance|" +
                    "check Down block|turn Shoulder turn|trip Ankle block|hookleg Leg hook|" +
                    "palm Palm block|lift Short uppercut|toe Skipping front|wheel Axe kick|" +
                    "frame Cross block|body Body punch|arc Outside crescent|heel Jump side|" +
                    "beat Step parry|hook Hammer fist|arc Double round|wheel Spinning hook|" +
                    "elbow Landing elbow|cross Returning straight|toe Slide kick|heel Jump back kick";
                case 57: return
                    "palm Open lead|cross Straight hand|tap Lead shin check|heel Rear thrust|" +
                    "lift Rising fist|ram Body charge|knee Short knee|drive Driving knee|" +
                    "beat Palm beat|hook Counter hook|brace Knee check|reap Standing reap|" +
                    "grip Overhook|drop Shoulder throw|trip Knee block|hookleg Heel hook trip|" +
                    "frame Bent-arm guard|body Body hook|tap Low check|pivot Leg pivot|" +
                    "check Hand stop|turn Hip throw|toe Front push|heel Return thrust|" +
                    "strip Hand strip|elbow Turn elbow|sweep Crossing sweep|boot Low round|" +
                    "ram Forward shoulder|hook Long hook|knee Step knee|drive Rising knee|" +
                    "jab Long jab|drag Yielding pull|brace Raised brace|pivot Step out|" +
                    "grip Waist control|drop Body lift|trip Shin trip|hookleg Outside hook|" +
                    "check Collar post|neck Clinch neck control|toe Forward push|reap Leg reap|" +
                    "palm Palm shove|lift Uppercut|sweep Low sweep|drive Clinch knee|" +
                    "grip Inside grip|hold Arm lock|trip Inside trip|pivot Hip switch|" +
                    "elbow Clinch elbow|pin Shoulder pin|brace Leg brace|hookleg Outside trip";
                case 58: return
                    "jab Lead jab|cross Rear cross|brace Lead step check|pivot Rear pivot|" +
                    "lift Lead uppercut|cross Stepping cross|brace Stagger step|pivot Step through|" +
                    "beat Outside parry|hook Check hook|brace Retreating block|pivot Pivot away|" +
                    "check Shoulder stop|body Lead shovel hook|trip Foot stop|pivot Quarter turn|" +
                    "frame High cover|body Rear body hook|brace Slip step|pivot Low weave|" +
                    "jab Counter jab|cross Pull counter|brace Stop step|pivot Rear transfer|" +
                    "strip Grip escape|hook Lead cross-counter|sweep Ring sweep|pivot Roll out|" +
                    "ram Shoulder check|hook Leaping hook|brace Stepping brace|pivot Shift through|" +
                    "jab Fading jab|palm Long post|brace Foot brace|pivot Circle away|" +
                    "grip Clinch tie|drag Short clinch pull|trip Heel stop|pivot Clinch turn|" +
                    "jab Double jab|cross One two|brace Lead weight check|pivot Step and turn|" +
                    "beat Glove parry|lift Rear uppercut|brace Duck step|pivot Switch feet|" +
                    "frame Forearm stop|hook Shifting hook|trip Inside foot block|pivot Bob and weave|" +
                    "check Shoulder roll|body Liver hook|brace Planted check|pivot Outside turn";
                case 59: return
                    "frame Hand post|drag Arm pull|brace Lead leg block|pivot Rear leg switch|" +
                    "grip Inside grip|turn Inside lift|trip Knee pick|hookleg Single leg trip|" +
                    "beat Wrist brush|bind Two-hand tie|sweep Ankle sweep|pivot Hip escape|" +
                    "ram Shoulder drive|drop Double leg tackle|trip Low trip|hookleg Heel pick|" +
                    "frame Forearm shield|drag Snap down|brace Leg check|pivot Leg sprawl|" +
                    "check Shoulder block|turn Hip toss|trip Foot prop|reap Outside reap|" +
                    "strip Wrist strip|bind Wrist ride|sweep Hooking sweep|hookleg Reverse trip|" +
                    "grip Body lock|drop Waist lift|brace Step through block|pivot Drive around|" +
                    "frame Collar post|drag Arm drag|trip Foot trap|reap Rear hook|" +
                    "grip Low waist grip|turn Fireman carry|sweep Ankle tap|hookleg High single|" +
                    "check Hand fight|bind Hammerlock|brace Lower brace|pivot Passing turn|" +
                    "grip Overhook|hold Shoulder hold|trip Inside foot trip|reap Cross reap|" +
                    "frame Underhook frame|hold Arm bar|sweep Leg lace sweep|pivot Chain switch|" +
                    "neck Front neck control|pin Body lock pin|brace Hip block|hookleg Trip to cover";
                case 60: return
                    "check Lead hand check|hook Rear hook|tap Inside kick|boot Low round|" +
                    "lift Short uppercut|elbow Diagonal elbow|toe Front push|drive Rising knee|" +
                    "beat Palm parry|cross Pull straight|brace Shin block|reap Counter sweep|" +
                    "grip Collar tie|ram Clinch bump|knee Inside knee|drive Rear knee|" +
                    "frame Close cover|body Body hook|tap Low check|pivot Pivot away|" +
                    "palm Palm stop|cross Return cross|toe Front teep|heel Push kick|" +
                    "strip Hand release|elbow Reverse elbow|sweep Low sweep|boot Outer kick|" +
                    "ram Rushing shoulder|elbow Jump elbow|knee Short skip knee|drive Leaping knee|" +
                    "jab Step out jab|hook Retreating hook|brace Lifted shield|pivot Outside switch|" +
                    "grip Overarm tie|turn Body turn|trip Knee block|hookleg Clinch trip|" +
                    "jab Quick straight|hook Long hook|arc High switch kick|wheel Turning kick|" +
                    "beat Glove brush|lift Rising elbow|toe Short push|drive Curving knee|" +
                    "frame Bent arm post|body Overhand body|knee Step knee|wheel High rear kick|" +
                    "elbow Clinch elbow|drag Collar pull|sweep Foot catch|heel Back thrust";
                default: throw new ArgumentOutOfRangeException(nameof(n));
            }
        }
        static string Primary(Kit n)
        {
            switch(n){
                case Kit.Spear: return
                    "point Spear thrust|rise High point|stop Short shaft stop|low Dipped point|butt Butt check|lunge Full extension|lever Shaft release|point Overarm thrust|stop Braced point|low Low spear|rise Upward jab|haft Haft blow|lunge Long thrust";
                case Kit.Pike: return
                    "point Pike thrust|rise High extension|stop Short stop|low Low line|haft Shaft brace|lunge Full extension|lever Shaft bind|point Two-hand thrust|stop Planted point|low Dipped point|rise Lifted point|butt Reverse blow|lunge Pike reach";
                case Kit.Lance: return
                    "point Lance thrust|rise High lance|stop Short lance|low Dipped lance|butt Butt check|lunge Long lance|lever Lance bind|point Direct point|stop Framed stop|low Low extension|rise Underarm thrust|haft Close haft|lunge Full extension";
                case Kit.ShortSpear: return
                    "point Short thrust|rise High thrust|stop Short check|low Low point|haft Shaft beat|lunge High drive|lever Spear bind|point Forward jab|stop Spear stop|low Low spear|rise Rising dart|butt Butt strike|lunge Long jab";
                case Kit.Gladius: return
                    "point Gladius thrust|rise Raised point|draw Pull cut|low Low thrust|back Guarded return|point Short point|lever Blade bind|lunge Short lunge|stop Sword check|rake Low cut|cut Quick edge|butt Pommel jab|chop High cut";
                case Kit.Sword: return
                    "cut Sword cut|rise Rising thrust|draw Draw cut|rake Low cut|back Reversal|point Quick point|lever Hilt turn|lunge Long thrust|stop Point stop|low Low thrust|carve Rising edge|butt Pommel strike|chop Down cut";
                case Kit.Axe: return
                    "cut Axe stroke|carve Rising edge|draw Beard pull|rake Low chop|back Reverse edge|lever Axe hook|draw Hooked withdrawal|chop Overhead axe|haft Handle stop|lowbar Low haft|cut Short chop|butt Butt check|chop Falling edge";
                case Kit.Longsword: return
                    "cut Long edge|carve Rising cut|draw Retreating cut|low Low point|back Reverse cut|point Half-sword thrust|lever Cross bind|lunge Long point|stop High guard stop|rake Low edge|cut Middle cut|butt Pommel blow|chop High stroke";
                case Kit.Katana: return
                    "cut Diagonal cut|carve Upward cut|draw Short draw|rake Low horizontal|back Reversing arc|point Straight thrust|lever Hilt bind|chop High descent|stop Center point|low Dipping point|cut Level cut|butt Hilt strike|carve Returning edge";
                case Kit.Saber: return
                    "cut Curved cut|carve Rising edge|draw Pull cut|rake Low arc|back Reverse sweep|cut Oblique cut|lever Hilt turn|chop Falling arc|draw Retreating edge|rake Shallow rake|cut Short edge|butt Hilt blow|carve Returning cut";
                case Kit.Hook: return
                    "cut Hooked cut|rise Lifted point|lever Hook pull|low Low point|butt Butt block|point Shaft thrust|lever Reverse hook|chop Overhead blade|stop Planted tip|rake Low draw|haft Head check|swing Cross shaft|carve Upward edge";
                case Kit.Staff: return
                    "swing Staff swing|swing Upper arc|butt Butt end|lowbar Low staff|haft High brace|swing Long arc|lever Staff bind|pound Overhead blow|butt Butt counter|lowbar Low return|swing Short arc|haft Midshaft|pound High staff";
                case Kit.Polearm: return
                    "cut Long blade|carve Rising blade|draw Passing cut|rake Low arc|butt Rear shaft|point Direct thrust|lever Shaft turn|chop High fall|stop Braced edge|lowbar Low shaft|cut Level edge|haft Shaft grip|carve Long return";
                case Kit.Club: return
                    "swing Club swing|swing Rising club|butt Handle return|lowbar Low club|haft Short brace|swing Weighted head|lever Lever turn|pound Overhead club|butt Handle check|lowbar Low sweep|swing Short swing|haft Haft check|pound Falling blow";
                case Kit.Obsidian: return
                    "cut Obsidian cut|carve Rising edge|draw Pulling edge|rake Low edge|back Reverse edge|swing Flat strike|draw Shallow pull|chop Full descent|haft Short guard|lowbar Low flat|cut Cross cut|butt Grip strike|chop Steep fall";
                case Kit.Rapier: return
                    "point Direct point|rise High thrust|draw Short withdrawal|low Low extension|back Turned blade|stop Stop thrust|lever Guard bind|lunge Deep lunge|stop Late point|low Low lunge|point Quick thrust|butt Pommel check|rise High return";
                case Kit.Knife: return
                    "cut Short cut|rise High point|draw Pull cut|rake Low blade|back Reverse hand|point Short thrust|lever Grip turn|lunge Step thrust|stop Short stop|low Low point|cut Across guard|butt Hilt tap|carve Rising edge";
                case Kit.Dagger: return
                    "point Dagger point|rise High jab|draw Draw back|low Low extension|back Return edge|stop Short thrust|lever Hilt turn|lunge Step point|stop Blade stop|low Low point|point Straight jab|butt Hilt press|rise Lifted thrust";
                case Kit.Chopper: return
                    "cut Broad blade|carve Rising edge|draw Draw cut|rake Low stroke|back Returning edge|cut Pulling cut|lever Grip bind|chop Overhead blow|haft Handle block|rake Low sweep|cut Short arc|butt Handle tap|chop Downward chop";
                default: throw new ArgumentOutOfRangeException(nameof(n));
            }
        }
        static string Entry(Habit n)
        {
            switch(n){
                case Habit.Press: return
                    "Drive in|Slide out|Rush low|Check back|Re-enter|Draw out|Run in|Give ground|Dip|Hand lead|Power lead|Leg lead|Break away";
                case Habit.Point: return
                    "Lift in|Recoil|Long step|Fold back|Extend|Pull away|Cover ground|Reset|Sink|Lead touch|Reach|Low touch|Open range";
                case Habit.Hold: return
                    "Cover in|Yield|Plant|Set back|Stand firm|Ease out|Step through|Withdraw|Set low|Brace|Post|Block low|Find room";
                case Habit.Brace: return
                    "Rise up|Sit back|Drop low|Turn down|Rebound|Rock back|Stride|Step clear|Settle|Frame|Wind up|Stamp|Break off";
                case Habit.Counter: return
                    "Slip in|Slip out|Level change|Sink back|Reply|Draw back|Pass in|Fall away|Duck|Hand beat|Return|Foot check|Clear";
                case Habit.Flow: return
                    "Roll in|Roll out|Fold in|Drop away|Change sides|Show and pull|Cross step|Change lead|Dip low|Touch|Turn|Switch|Release";
                case Habit.Exit: return
                    "Lean in|Peel away|Step low|Fade|Return|Break off|Skip in|Slide away|Coil|Hand check|Short lead|Low lead|Escape";
                case Habit.Spring: return
                    "Spring in|Spring out|Land low|Coil back|Bounce in|Step off|Bound in|Bounce out|Crouch|Lead hand|Switch lead|Lift|Skip away";
                default: throw new ArgumentOutOfRangeException(nameof(n));
            }
        }
        // Publication order. Weapon, approach, physical ratings, fitted reach,
        // signed guard shift and turn, shield, four signature transitions,
        // secondary implement and its timing from the current roster.
        static readonly Style[] styles={
            // 1 Spartan
            new Style(Kit.Spear,Habit.Hold,84,64,85,211,12,7,"Aspis","rise Rising dory","stop Rim-line stop","lunge Shield-wall extension","board Aspis surge","Javelin",ImpactKind.Thrust,905,20,20,13),
            // 2 Athenian Hoplite
            new Style(Kit.Spear,Habit.Point,79,73,87,219,2,4,"Aspis","point Long probe","rise Over-rim answer","lunge Open-rank thrust","rim Slanted aspis beat","Javelin",ImpactKind.Thrust,905,20,20,13),
            // 3 Roman Legionary
            new Style(Kit.Gladius,Habit.Hold,81,67,86,171,7,5,"Scutum","point Short gladius","low Low line return","lunge Close order drive","board Scutum crush","Pilum",ImpactKind.Thrust,832,21,23,15),
            // 4 Roman Gladiator
            new Style(Kit.Gladius,Habit.Counter,90,74,90,171,8,8,"Scutum","rise Rising gladius","draw Sand circle draw","cut Arena crossing","rim High scutum hook","Arena javelin",ImpactKind.Thrust,832,21,23,15),
            // 5 Persian Immortal
            new Style(Kit.Spear,Habit.Point,81,69,88,235,-6,-4,"","point Palace spear","stop Guard line arrest","lunge Long ceremonial step","haft Shaft check","Cast spear",ImpactKind.Thrust,970,18,19,13),
            // 6 Egyptian Medjay
            new Style(Kit.Spear,Habit.Flow,75,92,85,211,10,-6,"Hide board","rise Patrol lift","stop Escort stop","point Two-pace thrust","rim Arched shield turn","Throwing spear",ImpactKind.Thrust,897,21,22,13),
            // 7 Macedonian Phalangite
            new Style(Kit.Pike,Habit.Point,88,55,84,243,2,-4,"","rise Rising pike","stop Rank stop","lunge Phalanx extension","butt Short butt check","Cast spear",ImpactKind.Thrust,970,18,19,13),
            // 8 Carthaginian Warrior
            new Style(Kit.Spear,Habit.Hold,86,68,83,211,-8,-6,"Aspis","stop Harbor guard","low Wall release","rise Bronze rim drive","board Gate pressure","Javelin",ImpactKind.Thrust,905,20,20,13),
            // 9 Celtic Warrior
            new Style(Kit.Axe,Habit.Press,94,79,79,198,8,9,"Oval shield","carve Upturning axe","back Edge recovery","chop Oak fall","rim Oval rim shove","Throwing axe",ImpactKind.Cut,766,22,23,16),
            // 10 Assyrian Warrior
            new Style(Kit.Pike,Habit.Brace,89,62,81,235,4,6,"","point Gate point","low Grounded counter","lunge Planted spear","swing Heavy shaft turn","Cast spear",ImpactKind.Thrust,970,18,19,13),
            // 11 Scythian Warrior
            new Style(Kit.Sword,Habit.Exit,71,95,90,169,12,-9,"Round shield","rise Akinakes lift","draw Retreating edge","point Short blade entry","rim Small shield turn","Javelin",ImpactKind.Thrust,765,15,14,9),
            // 12 Thracian Warrior
            new Style(Kit.Sword,Habit.Spring,84,86,84,171,14,7,"Pelte","cut Pelte crossing","back Ridge return","lunge Short sword leap","board Pelte shove","Javelin",ImpactKind.Thrust,861,18,18,12),
            // 13 Viking Berserker
            new Style(Kit.Axe,Habit.Brace,96,57,77,201,14,9,"Round shield","carve Rising beard","lever Axe hook release","chop North Sea fall","board Boss drive","Throwing axe",ImpactKind.Cut,766,22,23,16),
            // 14 Crusader Knight
            new Style(Kit.Longsword,Habit.Brace,94,49,81,221,-8,10,"","carve Rising long edge","point Crossguard return","chop Falling banner","butt Pommel check","War javelin",ImpactKind.Thrust,887,23,22,14),
            // 15 Knights Templar
            new Style(Kit.Longsword,Habit.Hold,85,58,91,221,-8,4,"","point Mantle point","back High ward return","lunge Measured extension","haft Crossguard brace","War javelin",ImpactKind.Thrust,887,23,22,14),
            // 16 Teutonic Knight
            new Style(Kit.Longsword,Habit.Brace,96,51,85,221,-3,-6,"","carve Armored ascent","lever Binding cross","chop Iron descent","butt Gauntlet turn","War javelin",ImpactKind.Thrust,887,23,22,14),
            // 17 Samurai
            new Style(Kit.Katana,Habit.Counter,74,82,97,199,-4,-3,"","carve Rising katana","back Reversing cut","chop Two-hand descent","haft Hilt press","Iron dart",ImpactKind.Thrust,716,13,14,8),
            // 18 Ninja
            new Style(Kit.Katana,Habit.Exit,64,98,96,199,-14,-11,"","cut Shallow edge","draw Fading draw","point Short crossing","beat Open-hand check","Iron dart",ImpactKind.Thrust,716,13,14,8),
            // 19 Mongol Warrior
            new Style(Kit.Saber,Habit.Press,66,91,93,189,16,-7,"Round shield","carve Rising saber","draw Passing return","cut Riding arc","rim Mounted guard turn","Light javelin",ImpactKind.Thrust,765,15,14,9),
            // 20 Mamluk Warrior
            new Style(Kit.Saber,Habit.Exit,75,88,89,197,-14,7,"","cut Short saber arc","back Desert return","carve Rising passage","palm Guard hand press","Light javelin",ImpactKind.Thrust,893,17,17,11),
            // 21 Rajput Warrior
            new Style(Kit.Saber,Habit.Counter,76,81,91,196,11,10,"Dhal","carve Rising talwar","back Dhal return","chop Curving descent","rim Dhal deflection","Light lance",ImpactKind.Thrust,861,18,18,12),
            // 22 Varangian Guard
            new Style(Kit.Axe,Habit.Hold,96,57,86,201,-10,-7,"Round shield","cut Guard axe crossing","lever Palace hook","chop Planted axe fall","board Watchman's press","Throwing axe",ImpactKind.Cut,766,22,23,16),
            // 23 Scottish Highlander
            new Style(Kit.Longsword,Habit.Brace,99,54,80,232,-11,7,"","carve Claymore rise","swing Half-grip sweep","chop Highland fall","butt Cross-hilt knock","Hand axe",ImpactKind.Cut,729,21,24,15),
            // 24 English Billman
            new Style(Kit.Hook,Habit.Point,87,68,81,229,6,-9,"","rise Bill point","lever Crook bind","chop Downward bill","haft Braced haft","Javelin",ImpactKind.Thrust,887,23,22,14),
            // 25 Chinese Imperial Guard
            new Style(Kit.Saber,Habit.Counter,77,73,94,191,3,-8,"","carve Dao ascent","back Banner return","chop Dao descent","beat Off-hand ward","Flying dart",ImpactKind.Thrust,799,15,16,10),
            // 26 Ottoman Janissary
            new Style(Kit.Saber,Habit.Press,74,86,83,174,-10,-6,"","cut Curved pull","draw Short yataghan draw","carve Close pursuit","elbow Forearm wedge","Flint pistol",ImpactKind.Shot,1002,23,24,16),
            // 27 Aztec Jaguar Warrior
            new Style(Kit.Obsidian,Habit.Spring,91,85,74,185,15,6,"","carve Obsidian rise","draw Short edge pull","chop Jaguar descent","grip Capture check","Atlatl dart",ImpactKind.Thrust,1050,20,20,14),
            // 28 Aztec Eagle Warrior
            new Style(Kit.Obsidian,Habit.Press,83,94,86,182,-8,11,"","cut Wide obsidian arc","back Wing turn","carve Rising step","ram Shoulder surge","Atlatl dart",ImpactKind.Thrust,1050,20,20,14),
            // 29 Inca Warrior
            new Style(Kit.Club,Habit.Brace,92,75,82,185,-2,8,"","swing Side mace","butt Haft return","pound Mountain fall","haft Guarded handle","Atlatl dart",ImpactKind.Thrust,1050,20,20,14),
            // 30 Maya Warrior
            new Style(Kit.Spear,Habit.Flow,74,93,88,211,10,-3,"Round shield","stop Ceiba stop","lever Shaft release","rise Short spear lift","board Closing capture","Throwing spear",ImpactKind.Thrust,897,21,22,13),
            // 31 Apache Warrior
            new Style(Kit.Spear,Habit.Exit,77,96,89,211,-7,-12,"Hide shield","point Measured cast line","stop Canyon stop","lunge Broken cadence thrust","rim Hide shield turn","Throwing spear",ImpactKind.Thrust,897,21,22,13),
            // 32 Comanche Warrior
            new Style(Kit.ShortSpear,Habit.Press,80,97,84,187,4,5,"Hide shield","rise Short point ascent","low Skipping return","lunge Fast spear entry","board Running guard","Spear",ImpactKind.Thrust,939,16,16,12),
            // 33 Lakota Warrior
            new Style(Kit.Spear,Habit.Counter,81,90,90,211,9,10,"Hide shield","rise Off-line lift","point Waited thrust","low Prairie crossing","rim Hide shield beat","Throwing spear",ImpactKind.Thrust,897,21,22,13),
            // 34 Māori Warrior
            new Style(Kit.Staff,Habit.Flow,89,86,84,218,18,-9,"","swing Taiaha blade","butt Taiaha reversal","point Tongue thrust","haft Short shaft turn","River stone",ImpactKind.Blunt,743,14,15,9),
            // 35 Hawaiian Koa Warrior
            new Style(Kit.Staff,Habit.Flow,87,84,90,218,14,6,"","swing Staff crossing","lowbar Reef sweep","pound Two-hand staff fall","butt Reverse staff check","River stone",ImpactKind.Blunt,743,14,15,9),
            // 36 Zulu Warrior
            new Style(Kit.ShortSpear,Habit.Press,86,96,82,190,14,-8,"Tall shield","rise Short spear rise","stop Shielded stop","point Bounding thrust","board Tall shield drive","Isijula",ImpactKind.Thrust,939,16,16,12),
            // 37 Maasai Warrior
            new Style(Kit.ShortSpear,Habit.Point,80,94,87,198,8,4,"Oval shield","point Long spear probe","stop Measured check","lunge Full spear entry","rim Framed shield turn","Spear",ImpactKind.Thrust,939,16,16,12),
            // 38 Dahomey Agojie
            new Style(Kit.Chopper,Habit.Flow,77,99,88,177,-9,12,"","carve Machete rise","draw Drawing return","cut Running arc","ram Shoulder pressure","Hunting spear",ImpactKind.Thrust,914,17,17,12),
            // 39 Spanish Conquistador
            new Style(Kit.Sword,Habit.Brace,83,68,88,201,-8,-7,"","rise Side sword lift","point Planted extension","cut Sunlit cross","butt Hilt beat","Pistol",ImpactKind.Shot,1066,22,21,15),
            // 40 French Musketeer
            new Style(Kit.Rapier,Habit.Counter,59,95,98,217,-7,4,"","point Direct extension","stop Time thrust","lunge Passing lunge","beat Off-hand parry","Pistol",ImpactKind.Shot,1066,22,21,15),
            // 41 Polish Winged Hussar
            new Style(Kit.Saber,Habit.Press,90,78,89,193,13,10,"Kalkan","carve Hussar rise","back Kalkan return","chop Committed saber","rim Kalkan turn","Light lance",ImpactKind.Thrust,861,18,18,12),
            // 42 Swiss Guard
            new Style(Kit.Hook,Habit.Hold,87,61,93,221,-5,-4,"","rise Halberd lift","lever Hooked ward","chop Halberd fall","haft Shaft brace","Javelin",ImpactKind.Thrust,887,23,22,14),
            // 43 Caribbean Pirate
            new Style(Kit.Sword,Habit.Flow,79,87,85,176,13,-10,"","cut Short cutlass","back Cutlass return","carve Rising rush","elbow Shoulder-line elbow","Flint pistol",ImpactKind.Shot,1002,23,24,16),
            // 44 Cossack
            new Style(Kit.Saber,Habit.Exit,82,91,89,197,10,9,"","carve Saber lift","draw River draw","cut Crossing saber","check Retreating check","Light javelin",ImpactKind.Thrust,893,17,17,11),
            // 45 American Gunslinger
            new Style(Kit.Knife,Habit.Counter,67,94,94,158,-12,-12,"","rise Bowie lift","draw Bowie return","cut Close draw cut","elbow Bent-arm answer","Revolver",ImpactKind.Shot,1002,23,24,16),
            // 46 American Revolutionary Soldier
            new Style(Kit.Sword,Habit.Exit,75,82,84,184,7,3,"","rise Hanger lift","draw Short hanger draw","lunge Open step hanger","beat Off-hand beat","Flint pistol",ImpactKind.Shot,1066,22,21,15),
            // 47 British Redcoat
            new Style(Kit.Sword,Habit.Hold,84,69,86,187,-6,4,"","point Hanger point","stop Line check","cut Hanger crossing","frame Folded guard","Flint pistol",ImpactKind.Shot,1066,22,21,15),
            // 48 Napoleonic Imperial Guard
            new Style(Kit.Sword,Habit.Brace,91,64,92,182,-3,3,"","carve Briquet rise","back Guard return","chop Briquet fall","butt Short hilt press","Flint pistol",ImpactKind.Shot,1066,22,21,15),
            // 49 Shaolin Monk
            new Style(Kit.Bare,Habit.Flow,76,94,96,0,15,7,"","","","","","",ImpactKind.Blunt,0,0,0,0),
            // 50 Muay Thai Fighter
            new Style(Kit.Bare,Habit.Press,89,88,93,0,-3,9,"","","","","","",ImpactKind.Blunt,0,0,0,0),
            // 51 Sumo Wrestler
            new Style(Kit.Bare,Habit.Hold,99,48,87,0,2,-9,"","","","","","",ImpactKind.Blunt,0,0,0,0),
            // 52 Judo Master
            new Style(Kit.Bare,Habit.Counter,82,83,97,0,11,4,"","","","","","",ImpactKind.Blunt,0,0,0,0),
            // 53 Karate Master
            new Style(Kit.Bare,Habit.Point,80,92,95,0,-11,5,"","","","","","",ImpactKind.Blunt,0,0,0,0),
            // 54 Brazilian Jiu-Jitsu Fighter
            new Style(Kit.Bare,Habit.Counter,79,86,96,0,6,-6,"","","","","","",ImpactKind.Blunt,0,0,0,0),
            // 55 Capoeira Fighter
            new Style(Kit.Bare,Habit.Spring,74,99,92,0,17,9,"","","","","","",ImpactKind.Blunt,0,0,0,0),
            // 56 Taekwondo Master
            new Style(Kit.Bare,Habit.Exit,76,97,94,0,-15,4,"","","","","","",ImpactKind.Blunt,0,0,0,0),
            // 57 Pankration Fighter
            new Style(Kit.Bare,Habit.Brace,93,76,89,0,9,12,"","","","","","",ImpactKind.Blunt,0,0,0,0),
            // 58 Bare-Knuckle Boxer
            new Style(Kit.Bare,Habit.Flow,88,81,94,0,13,5,"","","","","","",ImpactKind.Blunt,0,0,0,0),
            // 59 Catch Wrestler
            new Style(Kit.Bare,Habit.Press,95,72,89,0,2,-10,"","","","","","",ImpactKind.Blunt,0,0,0,0),
            // 60 Lethwei Fighter
            new Style(Kit.Bare,Habit.Brace,91,83,90,0,6,11,"","","","","","",ImpactKind.Blunt,0,0,0,0),
            // 61 WWI Doughboy
            new Style(Kit.Knife,Habit.Brace,85,69,82,163,9,3,"","point Trench point","stop Braced knife stop","cut Heavy step arc","ram Low shoulder drive","Rifle",ImpactKind.Shot,1200,21,20,11),
            // 62 British Tommy
            new Style(Kit.Knife,Habit.Hold,80,75,86,163,6,1,"","rise Covered point","back Held return","point Forward brace","frame High forearm wall","Rifle",ImpactKind.Shot,1200,21,20,11),
            // 63 WWII Army Ranger
            new Style(Kit.Knife,Habit.Press,84,87,89,160,8,6,"","cut Quick crossing","rise Late point","lunge Ranger burst","elbow Short driving elbow","Rifle",ImpactKind.Shot,1200,21,20,11),
            // 64 WWII Marine Raider
            new Style(Kit.Knife,Habit.Flow,86,84,87,163,4,7,"","carve Knife ascent","back Opposite hand return","cut Island arc","palm Changing lead","Rifle",ImpactKind.Shot,1200,21,20,11),
            // 65 British Commando
            new Style(Kit.Dagger,Habit.Exit,78,92,93,161,-6,-7,"","rise Dagger lift","draw Short retreat","point Straight dagger","strip Passing strip","Rifle",ImpactKind.Shot,1200,21,20,11),
            // 66 Soviet Red Army Soldier
            new Style(Kit.Knife,Habit.Hold,87,71,83,163,-3,4,"","stop Planted knife","point Winter return","lunge Strong line","frame Coat guard","Rifle",ImpactKind.Shot,1200,21,20,11),
            // 67 German Fallschirmjäger
            new Style(Kit.Knife,Habit.Spring,78,89,86,163,11,-3,"","cut Mobile edge","draw Landing draw","rise Spring point","hook Close hook","Rifle",ImpactKind.Shot,1200,21,20,11),
            // 68 Japanese Imperial Soldier
            new Style(Kit.Knife,Habit.Press,76,88,88,160,10,5,"","point Brief extension","low Waiting return","cut Dawn passage","check Stepping check","Rifle",ImpactKind.Shot,1200,21,20,11),
            // 69 French Resistance Fighter
            new Style(Kit.Knife,Habit.Exit,69,93,87,153,-8,-6,"","rise Utility lift","draw Corner retreat","cut Street crossing","beat Fading parry","Service pistol",ImpactKind.Shot,1002,23,24,16),
            // 70 Gurkha
            new Style(Kit.Chopper,Habit.Counter,86,89,95,169,12,9,"","carve Kukri ascent","back Kukri return","chop Mountain edge","butt Hilt stop","Rifle",ImpactKind.Shot,1200,21,20,11),
            // 71 Navy SEAL
            new Style(Kit.Knife,Habit.Press,70,87,90,163,-4,-8,"","point Waterline point","back Tidal return","cut Short assault","elbow Compact cover","Assault rifle",ImpactKind.Shot,1200,21,20,11),
            // 72 Delta Force
            new Style(Kit.Knife,Habit.Counter,82,88,97,163,8,3,"","rise Short point","stop Quiet check","point Counter extension","strip Guard reversal","Assault rifle",ImpactKind.Shot,1200,21,20,11),
            // 73 Green Beret
            new Style(Kit.Knife,Habit.Flow,81,87,93,163,-4,5,"","cut Alternating edge","draw Mobile return","carve Changing arc","turn Rolling clinch","Assault rifle",ImpactKind.Shot,1200,21,20,11),
            // 74 Army Ranger
            new Style(Kit.Knife,Habit.Press,88,90,88,160,6,6,"","carve Running rise","point Rushing reply","lunge First light","ram Quick shoulder drive","Assault rifle",ImpactKind.Shot,1200,21,20,11),
            // 75 Marine Raider
            new Style(Kit.Knife,Habit.Brace,90,82,91,163,3,4,"","stop Braced lead","back Breakwater return","chop Steady descent","frame Heavy cover","Assault rifle",ImpactKind.Shot,1200,21,20,11),
            // 76 Air Force Pararescue
            new Style(Kit.Knife,Habit.Hold,85,86,92,163,-3,4,"","rise Covered ascent","stop Recovery line","cut Short advance","drag Shoulder pull","Assault rifle",ImpactKind.Shot,1200,21,20,11),
            // 77 SAS
            new Style(Kit.Dagger,Habit.Counter,79,92,98,163,9,6,"","point Delayed point","back Clock return","lunge Timed extension","strip Second beat strip","Assault rifle",ImpactKind.Shot,1200,21,20,11),
            // 78 SBS
            new Style(Kit.Knife,Habit.Exit,78,95,94,163,7,-7,"","carve Waterline rise","draw Dark water","point Fading thrust","beat Turning ward","Assault rifle",ImpactKind.Shot,1200,21,20,11),
            // 79 Spetsnaz
            new Style(Kit.Knife,Habit.Press,93,82,89,160,-6,6,"","cut Pressing edge","rise Winter counter","chop Driving descent","turn Pressure throw","Assault rifle",ImpactKind.Shot,1200,21,20,11),
            // 80 GIGN
            new Style(Kit.Knife,Habit.Hold,84,78,96,163,-9,1,"","stop Guard wall","point Rampart point","cut Protected advance","bind Standing bind","Assault rifle",ImpactKind.Shot,1200,21,20,11),
            // 81 GSG 9
            new Style(Kit.Knife,Habit.Brace,86,81,94,163,5,-4,"","rise Slow ascent","back Iron return","point Braced passage","ram Body wedge","Assault rifle",ImpactKind.Shot,1200,21,20,11),
            // 82 JTF 2
            new Style(Kit.Knife,Habit.Counter,81,91,95,163,12,7,"","point Watchful probe","draw Northern return","rise Counter lift","beat Short intercept","Assault rifle",ImpactKind.Shot,1200,21,20,11),
            // 83 SASR
            new Style(Kit.Knife,Habit.Exit,80,94,92,163,6,-5,"","cut Fading edge","stop Outer check","lunge Long re-entry","palm Retreating palm","Assault rifle",ImpactKind.Shot,1200,21,20,11),
            // 84 Sayeret Matkal
            new Style(Kit.Knife,Habit.Flow,79,91,96,163,-7,4,"","rise Tempo lift","back Shifting return","cut Sand crossing","drag Angled pull","Assault rifle",ImpactKind.Shot,1200,21,20,11),
            // 85 GROM
            new Style(Kit.Knife,Habit.Press,87,89,92,160,-4,6,"","carve Storm rise","low Early counter","point Fast extension","elbow Storm elbow","Assault rifle",ImpactKind.Shot,1200,21,20,11),
            // 86 KSK
            new Style(Kit.Knife,Habit.Brace,91,79,93,163,9,-3,"","stop Set point","back Forest turn","chop Weighted crossing","frame Planted wedge","Assault rifle",ImpactKind.Shot,1200,21,20,11),
            // 87 MARCOS
            new Style(Kit.Knife,Habit.Exit,82,94,90,163,-8,-6,"","rise Undercurrent","draw Falling tide","cut Channel crossing","turn Off-line throw","Assault rifle",ImpactKind.Shot,1200,21,20,11),
            // 88 Para SF
            new Style(Kit.Knife,Habit.Spring,83,95,91,163,7,5,"","cut Leaping edge","back Landing check","rise Spring extension","hook Guard-side hook","Assault rifle",ImpactKind.Shot,1200,21,20,11),
            // 89 BOPE
            new Style(Kit.Knife,Habit.Hold,90,75,92,163,2,4,"","point Stone point","stop Footing check","chop Set descent","bind Fixed guard bind","Assault rifle",ImpactKind.Shot,1200,21,20,11),
            // 90 UDT/SEAL
            new Style(Kit.Knife,Habit.Flow,83,92,93,163,-8,3,"","carve Tidal lift","draw Rolling answer","point Close wave","check Lead exchange","Assault rifle",ImpactKind.Shot,1200,21,20,11),
            // 91 Special Forces Group
            new Style(Kit.Knife,Habit.Counter,77,94,97,163,-7,6,"","stop Still hand","rise Waiting lift","lunge Fast recovery","strip Brief hand strip","Assault rifle",ImpactKind.Shot,1200,21,20,11),
            // 92 NZSAS
            new Style(Kit.Knife,Habit.Exit,81,93,94,163,4,-3,"","cut Passing edge","draw Southern return","point Breakaway entry","beat Late brush","Assault rifle",ImpactKind.Shot,1200,21,20,11),
            // 93 Kopassus
            new Style(Kit.Knife,Habit.Press,84,94,89,160,8,5,"","carve Rain lift","point Dash answer","cut Fast crossing","ram Running shoulder","Assault rifle",ImpactKind.Shot,1200,21,20,11),
            // 94 COMSUBIN
            new Style(Kit.Knife,Habit.Flow,80,93,95,163,12,-4,"","rise Current lift","back Gathering return","chop Accelerating fall","drag Flowing pull","Assault rifle",ImpactKind.Shot,1200,21,20,11),
            // 95 Jægerkorpset
            new Style(Kit.Knife,Habit.Point,85,87,94,171,9,-6,"","point Outer probe","stop Distance check","lunge Full line","palm Long hand check","Assault rifle",ImpactKind.Shot,1200,21,20,11),
            // 96 FSK
            new Style(Kit.Knife,Habit.Hold,89,80,93,163,-8,3,"","stop Fixed point","back Fjord return","cut Wall crossing","frame Settled cover","Assault rifle",ImpactKind.Shot,1200,21,20,11),
            // 97 SOG
            new Style(Kit.Knife,Habit.Counter,80,92,96,163,9,8,"","cut Testing arc","rise Pine return","point Reading step","beat Late glove beat","Assault rifle",ImpactKind.Shot,1200,21,20,11),
            // 98 Special Forces Brigade
            new Style(Kit.Knife,Habit.Brace,89,84,91,163,-8,4,"","rise High ground","low Planted reply","chop Heavy descent","turn Grounded throw","Assault rifle",ImpactKind.Shot,1200,21,20,11),
            // 99 Snow Leopard Commando Unit
            new Style(Kit.Knife,Habit.Spring,82,93,92,163,10,6,"","carve Low approach","draw Snow return","rise Springing point","elbow Rising elbow","Assault rifle",ImpactKind.Shot,1200,21,20,11),
            // 100 Special Service Group
            new Style(Kit.Knife,Habit.Press,87,90,93,160,-6,7,"","point Summit entry","back Short return","cut Charging arc","ram Committed shoulder","Assault rifle",ImpactKind.Shot,1200,21,20,11),
            // 101 Nubian Spearman
            new Style(Kit.Spear,Habit.Point,78,76,95,211,8,-5,"Hide board","rise Long spear lift","stop River stop","lunge Kushite advance","board Hide board drive","Throwing spear",ImpactKind.Thrust,897,21,22,13),
            // 102 Onna-bugeisha
            new Style(Kit.Polearm,Habit.Point,72,83,96,238,-8,-12,"","carve Naginata rise","back Crescent return","rake Long sweeping edge","butt Rear shaft beat","Thrown blade",ImpactKind.Thrust,762,14,14,11),
            // 103 Cheyenne Warrior
            new Style(Kit.Lance,Habit.Hold,85,84,90,202,8,11,"Hide shield","point Guarded lance","stop Crossing check","lunge Set lance","board Shield line","Spear",ImpactKind.Thrust,897,21,22,13),
            // 104 Kiowa Warrior
            new Style(Kit.Lance,Habit.Press,81,95,87,171,3,-7,"Hide shield","rise Short lance ascent","low Inside return","point Running lance","rim Short rim beat","Spear",ImpactKind.Thrust,939,16,16,12),
            // 105 Shawnee Warrior
            new Style(Kit.Axe,Habit.Exit,78,94,90,165,-6,12,"","carve Tomahawk rise","draw Receding edge","chop Bent arc","beat Guard check","Hatchet",ImpactKind.Cut,914,17,17,12),
            // 106 Mohawk Warrior
            new Style(Kit.Club,Habit.Counter,84,87,92,179,7,4,"","swing Ball club crossing","butt Valley return","pound Weighted fall","grip Close grip","Hatchet",ImpactKind.Cut,914,17,17,12),
            // 107 Cherokee Warrior
            new Style(Kit.Axe,Habit.Flow,79,90,90,169,-7,7,"","cut Trade axe passing","back Tempo turn","carve Rising arc","check Brief hand check","Flint pistol",ImpactKind.Shot,1002,23,24,16),
            // 108 Chickasaw Warrior
            new Style(Kit.Club,Habit.Brace,88,83,91,183,5,-3,"","swing Braced club","lowbar Low return","pound Planted fall","ram Shoulder brace","Hatchet",ImpactKind.Cut,914,17,17,12),
            // 109 Seminole Warrior
            new Style(Kit.Knife,Habit.Exit,76,96,88,150,-3,9,"","point Belt knife probe","draw Fading edge","cut Short pursuit","palm Open hand stop","Flint pistol",ImpactKind.Shot,1002,23,24,16),
            // 110 Blackfeet Warrior
            new Style(Kit.Lance,Habit.Hold,86,85,89,180,4,-8,"Hide shield","stop Short lance check","point Guarded answer","rise Interrupted ascent","board Turning cover","Spear",ImpactKind.Thrust,939,16,16,12),
            // 111 Crow Warrior
            new Style(Kit.Axe,Habit.Flow,81,93,89,171,-8,6,"Hide shield","carve Light axe rise","lever Passing axe hook","cut Shield crossing","rim Breaking rhythm","Hatchet",ImpactKind.Cut,766,22,23,16),
            // 112 Pawnee Warrior
            new Style(Kit.Knife,Habit.Counter,79,91,93,154,12,-11,"","rise Close knife","stop Measured return","cut Belt knife arc","strip Hand release","Revolver",ImpactKind.Shot,1002,23,24,16),
            // 113 Osage Warrior
            new Style(Kit.Club,Habit.Brace,89,85,86,192,-5,8,"","swing Long club arc","butt Bluff return","pound High club fall","haft Short club brace","Hatchet",ImpactKind.Cut,914,17,17,12),
            // 114 Nez Perce Warrior
            new Style(Kit.Lance,Habit.Point,80,90,92,217,9,-4,"Hide shield","point Outer lance","low Ground line","lunge Extended lance","rim High rim turn","Spear",ImpactKind.Thrust,897,21,22,13),
        };
    }
}
