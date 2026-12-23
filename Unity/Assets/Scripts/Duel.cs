using System;
using System.Collections.Generic;

namespace Gladiators
{
    // These fields mirror the data exported from work/v10spec.js. JsonUtility
    // serializes fields, so keep the original names and array shapes.
    [Serializable] public class Roster { public Fighter[] fighters; }

    [Serializable] public class Fighter
    {
        public int id, dash, stride, cooldown;
        [NonSerialized] public int number, model;
        [NonSerialized] public string cloth, sash;
        [NonSerialized] public bool unarmed, bespoke;
        [NonSerialized] public float build;
        [NonSerialized] public float[] guardPose;
        public int Rig { get { return id < 20 ? id : model; } }
        public float approach, speed, dashSpeed, jump, stature, accel, back, endurance;
        public bool ranged;
        public string title, prop, style, tip, color, trait, fx, styleTip, specialName;
        public string[] moves;
        public Normals normals;
        public DistanceMove distance;
        public Combo[] combos;
        public Special special;
        public Cpu cpu;
        public Stats stats;
    }

    [Serializable] public class Normals
    {
        public Move a, s, d;
        public Move Get(char key) { return key == 'a' ? a : key == 's' ? s : d; }
    }

    [Serializable] public class Move
    {
        public int pose, hit, recovery, range, damage, stun, push;
        public string type;
    }

    [Serializable] public class DistanceMove : Move
    {
        public int speed, cooldown, arc;
        public string name, kind;
    }

    [Serializable] public class Combo
    {
        public string keys, name;
        public int pose, damage, push, lift, bonus;
    }

    [Serializable] public class Special
    {
        public int[] beats, poses, damage;
        public int close, knock, lift, recovery, reach;
    }

    [Serializable] public class Stats
    {
        public int strength, agility, armor, skill, head, torso, legs;
        public string material;
    }

    [Serializable] public class Cpu
    {
        public int delay, space;
        public float guard, attack, rush;
    }

    // Pass movement and guard as held values. Other inputs are rising edges.
    public struct InputFrame
    {
        public bool left, right, dash, jump, guard, a, s, d, e, f;
        // Direction at key-down, separate from held movement for buffered attacks.
        public int attackAxis;
    }

    public sealed class Projectile
    {
        public float x, y, angle;
        public string kind;
        public int direction;
        internal int age, speed, distance, arc, beat;
        internal float startY;
        internal Attack attack;
    }

    internal sealed class Attack
    {
        public char key;
        public int age, hit, total, range, struck = -1;
        public int step; // -1 pull counter, +1 driving check
        public Move move;
        public Special special;
        public Combo finisher;
        public string path;
        public float origin, advance;
        public bool ranged, connected, riposte, answer, running, dashed, withdrawing;

        public int Chain { get { return Math.Max(1, path.Length); } }
        public int Count { get { return special == null ? 1 : special.beats.Length; } }
        public int Beat(int i) { return special == null ? hit : special.beats[i]; }
        public int LastBeat { get { return Beat(Count - 1); } }
    }

    internal struct Button
    {
        public char key;
        public int life, step;
    }

    public sealed class Combatant
    {
        public Fighter fighter;
        public float x, y, hp = 100, armor = 100, energy = 30, guard = 100;
        public int direction, clip, hits, hitFlash, messageTicks, rangeCooldown;
        public float phase;
        public bool blocking;
        public string message = "";
        public Projectile projectile { get { return shots.Count == 0 ? null : shots[0]; } }
        public IReadOnlyList<Projectile> projectiles { get { return shots; } }

        internal readonly List<Projectile> shots = new List<Projectile>(4);
        internal readonly List<Button> buttons = new List<Button>(4);
        internal Attack attack;
        internal float vx, vy, jumpSpeed, stridePhase, initialX;
        internal int guardAge, guardLock, guardRest, parryCooldown, counterTime, answerTime;
        internal int dash, dashCooldown, driveTime, withdrawTime, retreat, mobility, hitTimer;
        internal int stun, initialStun, streak, window;
        internal char entry;
        internal string path = "";
        internal bool jumpBuffered, armored, guarded;

        internal Combatant(Fighter fighter, int direction)
        {
            this.fighter = fighter;
            this.direction = direction;
            x = -direction;
        }

        internal void Show(string text, int duration)
        {
            message = text;
            messageTicks = duration;
        }
    }

    /// <summary>One round at 60 Hz. World coordinates are metres, Y points up.
    /// The roster's distances, speeds and timings use 110 units/m and 60 ticks/s.</summary>
    public sealed class Duel
    {
        const float Units = 110f, Gravity = .87f;
        const int RoundTicks = 3600;
        public Combatant left, right;
        public bool finished;
        public int ticksRemaining = RoundTicks, winner, freeze;
        public bool training;
        public bool simulation;
        // A continuous bout. Each fighter commits to movement, a strike or a
        // recovery window. No button buffer, round clock, hit stop or super meter.
        int filmTick;
        public int FilmFrame => filmTick;
        public float Axis { get; private set; }
        public int LastContact { get; private set; } = -100;
        public bool LeftStruck { get; private set; }
        sealed class Corner {
            public float fatigue, hurtLeg, breath, slide;
            public int wait, defend, counter, retreat, start, comboIndex, exchanges;
            public string route="";
            public Attack read;
            public float stance;
            public int circle;
        }
        readonly Corner first = new Corner(), second = new Corner();
        public float Stance(Combatant p) => p==left?first.stance:second.stance;
        public float Fatigue(Combatant p) => p==left?first.fatigue:second.fatigue;

        public void Watch(){
            if(!simulation||training)throw new InvalidOperationException();
            if(finished)return;
            if(filmTick==0){
                first.wait=12+random.Next(20);second.wait=12+random.Next(20);
                first.circle=random.Next(2)==0?1:-1;second.circle=-first.circle;
            }
            filmTick++;
            left.initialX=left.x;right.initialX=right.x;
            float distance=right.x-left.x;
            // Alternate initiative on ties. Contact detection precedes both injury responses.
            if((filmTick&1)==0){Perform(left,right,first,distance);Perform(right,left,second,distance);}
            else{Perform(right,left,second,distance);Perform(left,right,first,distance);}
            float center=Clamp((left.x+right.x)*.5f,-2.2f,2.2f);
            float spread=Clamp((right.x-left.x)*.5f,.49f,3.0f);
            left.x=center-spread;right.x=center+spread;
            if(left.attack==null&&right.attack==null&&left.stun==0&&right.stun==0){
                float pivot=first.circle*.14f-second.circle*.10f;
                Axis=Clamp(Axis+pivot,-33,33);
                if(Math.Abs(Axis)>=33||random.Next(260)==0){first.circle*=-1;second.circle*=-1;}
            }
            contacts.Clear();Collect(left,right);Collect(right,left);
            foreach(var h in contacts)ResolveExchange(h);
            if(left.hp<=0||right.hp<=0){
                finished=true;winner=Math.Sign(left.hp-right.hp);
                left.blocking=right.blocking=false;
                left.vx=right.vx=0;
            }
            Animate(left);Animate(right);
        }
        internal void RecoverAfterDuel(){
            if(!simulation||!finished)return;
            filmTick++;
            Combatant p=winner>0?left:right;
            if(p.hp<=0)return;
            p.stun=0;
            if(p.attack!=null&&++p.attack.age>=p.attack.total)p.attack=null;
            Animate(p);
        }
        void Perform(Combatant p,Combatant o,Corner c,float distance){
            Fighter f=p.fighter;
            float gap=distance*Units,skill=f.stats.skill*.01f;
            int reach=Math.Max(f.normals.a.range,Math.Max(f.normals.s.range,f.normals.d.range));
            bool heavy=f.stats.armor>66, longWeapon=reach>=205&&!f.unarmed;
            bool firearm=f.distance.kind=="bullet"||f.distance.type=="shot";
            if(p.hitFlash>0)p.hitFlash--;
            if(p.rangeCooldown>0)p.rangeCooldown--;
            if(c.counter>0)c.counter--;
            p.vx=0;
            p.x+=c.slide;c.slide*=.83f;
            c.fatigue=Clamp(c.fatigue-(p.attack==null?.0028f:.00025f)*f.endurance,0,1);
            p.guard=Math.Min(100,p.guard+(p.blocking?.035f:.34f)*f.endurance);
            c.stance+=((p.stun>0?-.15f:p.attack!=null?0:p.blocking?1:gap<reach+22?.69f:.28f)-c.stance)*.14f;
            if(p.stun>0){p.stun--;p.blocking=false;return;}
            if(p.attack!=null){
                var a=p.attack;
                a.age++;
                if(!a.ranged&&a.age<=a.hit){
                    float step=(float)Math.Sin(Math.PI*a.age/a.hit);
                    float target=a.range*(f.unarmed?.74f:longWeapon?.84f:.78f);
                    p.x+=p.direction*step*Clamp(gap-target,0,f.speed*(a.key=='d'?1.0f:.64f))/Units;
                }
                if(a.age<a.total)return;
                p.attack=null;
                bool follow=a.connected&&c.comboIndex<c.route.Length&&gap<=reach+16&&c.fatigue<.85f;
                if(follow){c.wait=1;return;}
                c.route="";c.comboIndex=0;
                c.wait=6+random.Next(13)+Round(18*c.fatigue);
                if(!a.connected||c.fatigue>.53f)c.retreat=8+random.Next(15);
                return;
            }
            var incoming=o.attack;
            if(incoming!=null&&incoming!=c.read&&incoming.age>=Math.Max(2,Round(f.cpu.delay*.42-3*skill))){
                c.read=incoming;
                if(!incoming.ranged&&gap<=incoming.range+25&&incoming.age<=incoming.hit&&p.guard>16){
                    double chance=Math.Min(.78,.09+skill*.35+f.cpu.guard*.56+(heavy?.09:0)-c.fatigue*.22);
                    if(random.NextDouble()<chance){
                        if(!heavy&&gap>incoming.range-15&&random.NextDouble()<.42)c.retreat=12;
                        else c.defend=incoming.hit-incoming.age+4;
                    }
                }
            }
            if(c.defend>0){
                c.defend--;p.blocking=true;p.guardAge++;return;
            }
            p.blocking=false;p.guardAge=0;
            if(c.wait>0)c.wait--;
            float gait=f.speed*(.51f+.08f*f.cpu.rush)*(1-.31f*c.fatigue-.32f*c.hurtLeg);
            if(c.retreat>0&&gap<reach+36&&filmTick<2700){
                c.retreat--;p.vx=-p.direction*gait*.71f;p.x+=p.vx/Units;return;
            }
            c.retreat=0;
            bool shoot=!f.unarmed&&gap>reach+25&&gap<f.distance.range&&p.rangeCooldown==0&&p.shots.Count==0
                &&(firearm||c.exchanges==0&&random.NextDouble()<.016);
            bool open=o.stun>0||o.guard<22||c.counter>0||incoming!=null&&incoming.age>incoming.hit;
            if(!shoot&&gap>reach-(longWeapon?11:23)){
                if(filmTick>12){
                    p.vx=p.direction*gait*(gap>reach+58?1.12f:.72f);
                    p.x+=p.vx/Units;
                }
                return;
            }
            if(c.wait>0&&!open)return;
            if(c.exchanges==0&&filmTick<24)return;
            if(!open&&!shoot&&filmTick<2400&&random.NextDouble()<.115){
                c.defend=7+random.Next(10);c.wait=12;return;
            }
            char key=shoot?'e':'a';
            if(!shoot){
                if(c.comboIndex>=c.route.Length){
                    c.comboIndex=0;c.route="";
                    if(c.fatigue<.6f&&random.NextDouble()<skill*.52+(open?.24:.08)){
                        var chain=f.combos[random.Next(f.combos.Length)].keys;
                        if(gap<=f.normals.Get(chain[0]).range+16)c.route=chain;
                    }
                }
                if(c.route.Length>0&&gap<=f.normals.Get(c.route[c.comboIndex]).range+18)key=c.route[c.comboIndex++];
                else{
                    c.route="";c.comboIndex=0;double best=double.NegativeInfinity;
                    foreach(char k in "asd"){
                        var m=f.normals.Get(k);
                        double value=(gap<=m.range+10?0:-40)+m.damage*(open?1.12:.49)
                            -m.hit*(c.fatigue+.21+(incoming!=null&&!open?.54:0))+random.NextDouble()*8
                            +(m.type=="blunt"?o.armor*o.fighter.stats.armor*.00036:0)
                            +(k=='s'&&LowSecondary(f.Rig)&&o.fighter.stats.legs<55?2:0)
                            +(k=='d'&&longWeapon&&gap>170?3:0);
                        if(value>best){best=value;key=k;}
                    }
                }
            }
            Move move=shoot?f.distance:f.normals.Get(key);
            bool end=c.route.Length>0&&c.comboIndex==c.route.Length;
            Combo link=end?Array.Find(f.combos,v=>v.keys==c.route):null;
            p.attack=new Attack{move=move,key=key,range=move.range,hit=move.hit,total=move.hit+move.recovery,
                path=c.route.Length>0?c.route.Substring(0,c.comboIndex):key.ToString(),origin=p.x,
                finisher=link,ranged=shoot,riposte=c.counter>0,advance=gap>move.range-10?.7f:.25f};
            c.counter=0;c.exchanges++;c.wait=0;
            c.fatigue=Clamp(c.fatigue+(key=='d'?.177f:.104f)/Math.Max(.55f,f.endurance),0,1);
        }
        void ResolveExchange(Contact hit){
            var p=hit.attacker;var o=hit.target;var a=hit.attack;
            Corner src=p==left?first:second,def=p==left?second:first;
            bool guard=o.blocking&&!a.ranged;
            bool parry=guard&&o.guardAge<=6&&o.fighter.stats.skill>=72;
            var impact=Evaluate(hit,a.ranged,parry);
            int damage=guard?0:Math.Max(1,Round(impact.damage*(1.22-.32*src.fatigue)*(a.ranged?1.35:1)*(a.riposte?1.14:1)));
            a.connected=!guard;o.hp=Math.Max(0,o.hp-damage);
            o.armor=Math.Max(0,o.armor-impact.wear);
            if(guard){
                o.guard=Math.Max(0,o.guard-impact.raw*(parry?.42f:1.22f));
                def.counter=20;def.wait=0;def.retreat=0;
                src.wait=parry?18:6;
            }else{
                if(impact.zone=="LEGS")def.hurtLeg=Clamp(def.hurtLeg+damage*.018f,0,1);
                o.hitFlash=2;def.fatigue=Clamp(def.fatigue+damage*.005f,0,1);
                if(o.attack==null||o.attack.age>o.attack.hit||damage>=12){
                    o.attack=null;def.route="";def.comboIndex=0;
                    o.initialStun=o.stun=Math.Min(24,6+damage);def.defend=0;
                }
                def.retreat=damage>11?10:0;p.hits++;
            }
            def.slide=p.direction*(guard?.007f:Math.Min(.043f,damage*.0022f));
            LastContact=filmTick;LeftStruck=p==left;
            OnContact?.Invoke(new ContactReport{source=p,target=o,damage=damage,absorbed=impact.prevented,
                wear=impact.wear,key=a.key,pose=a.move.pose,chain=a.Chain,ranged=a.ranged,zone=impact.zone,
                blocked=guard,parried=parry,finisher=o.hp<=0,move=a.ranged?p.fighter.distance.name:
                a.finisher!=null?a.finisher.name:p.fighter.moves["asd".IndexOf(a.key)]});
        }

        int regenerate,trainingTime;
        public struct ContactReport
        {
            public Combatant source, target;
            public int damage, absorbed, wear, beat, pose, chain;
            public bool ranged, armored;
            public char key;
            public string zone, move;
            public bool blocked, parried, finisher, special;
        }
        public event Action<ContactReport> OnContact;

        struct Contact
        {
            public Combatant attacker, target;
            public Attack attack;
            public Projectile shot;
            public int beat;
        }

        readonly List<Contact> contacts = new List<Contact>(6);
        readonly Random random;
        sealed class Controller {
            internal InputFrame held;
            internal int read;
            internal bool counter;
            internal char learned;
        }
        readonly Controller away=new Controller(),home=new Controller();
        bool watching;

        public Duel(Fighter left, Fighter right) : this(left, right, Environment.TickCount) { }

        public Duel(Fighter left, Fighter right, int seed)
        {
            if (left == null || right == null) throw new ArgumentNullException(left == null ? "left" : "right");
            this.left = new Combatant(left, 1);
            this.right = new Combatant(right, -1);
            random = new Random(seed);
        }

        public void Step(InputFrame input) { Tick(input, default(InputFrame), true); }

        // Local versus, training and tests share the exact same combat rules.
        public void Step(InputFrame input, InputFrame opponent) { Tick(input, opponent, false); }

        // Both controllers see the same pre-contact state, with independent
        // guard memory. Human play continues to request only the away controller.
        public void Spectate(){
            watching=true;
            try{Tick(default(InputFrame),default(InputFrame),true);}
            finally{watching=false;}
        }

        void Tick(InputFrame input, InputFrame opponent, bool cpu)
        {
            if (finished) return;
            Buffer(left, input);
            if (!cpu) Buffer(right, opponent);
            if (freeze > 0) { freeze--; return; }
            if (cpu)
            {
                if(watching){
                    input=Computer(left,right,home);
                    Buffer(left,input);
                }
                opponent = Computer(right,left,away);
                Buffer(right, opponent);
            }
            left.initialX = left.x;
            right.initialX = right.x;
            Advance(left, right, input);
            Advance(right, left, opponent);
            Bounds();
            // Collect both sides before any interruption. Simultaneous attacks
            // can trade and neither fighter has a movement or turn advantage.
            contacts.Clear();
            Collect(left, right);
            Collect(right, left);
            foreach (Contact hit in contacts) Impact(hit, cpu);
            Bounds();
            if (training)
            {
                trainingTime++;
                if (left.clip != 8 && left.shots.Count == 0) left.energy = 100;
                if (regenerate > 0 && --regenerate == 0)
                {
                    right.hp = right.armor = 100;
                    right.x = Math.Min(5f,left.x + 128 / Units);
                    right.y = right.vy = 0;
                    Bounds();
                }
                float gap = (right.x-left.x)*Units;
                if (regenerate==0 && !opponent.guard && gap>146 && (!left.fighter.ranged || gap<175))
                    right.x -= Math.Min(3.5f,gap-128)/Units;
                Animate(left); Animate(right);
                return;
            }
            if (!simulation) ticksRemaining--;
            if (ticksRemaining == 0 || left.hp <= 0 || right.hp <= 0)
            {
                finished = true;
                winner = Math.Sign(left.hp - right.hp);
                freeze = 0;
                EndRound(left);
                EndRound(right);
            }
            Animate(left);
            Animate(right);
        }

        static void EndRound(Combatant p)
        {
            p.shots.Clear();
            p.attack = null;
            p.blocking = false;
            p.stun = p.dash = 0;
            p.y = p.vy = p.vx = 0;
        }

        static float Clamp(float n, float lo, float hi) { return Math.Max(lo, Math.Min(hi, n)); }
        static int Round(double value) { return (int)Math.Floor(value + .5); }
        static double Smooth(double lo, double hi, double value)
        {
            double t = Math.Max(0, Math.Min(1, (value - lo) / (hi - lo)));
            return t * t * (3 - 2 * t);
        }

        void Bounds()
        {
            left.x = Clamp(left.x, -551 / Units, 445 / Units);
            right.x = Clamp(right.x, -445 / Units, 551 / Units);
            if ((right.x - left.x) * Units < 106)
            {
                left.x = Clamp((left.x + right.x) * .5f - 53 / Units, -551 / Units, 445 / Units);
                right.x = left.x + 106 / Units;
            }
        }

        static Combo Route(Fighter fighter, string prefix)
        {
            foreach (Combo route in fighter.combos)
                if (route.keys.StartsWith(prefix, StringComparison.Ordinal)) return route;
            return null;
        }

        internal static void Buffer(Combatant p, InputFrame input)
        {
            if (input.jump || input.dash)
            {
                p.jumpBuffered = input.jump;
                p.mobility = 7;
            }
            int axis = input.attackAxis * p.direction;
            if (input.a) Queue(p, 'a', axis > 0 ? 1 : 0);
            if (input.s) Queue(p, 's', axis < 0 ? -1 : 0);
            if (input.d) Queue(p, 'd');
            if (input.e) Queue(p, 'e');
            if (input.f) Queue(p, 'f');
        }

        static void Queue(Combatant p, char key, int step = 0)
        {
            if (key == 'e')
            {
                bool active = p.shots.Count > 0 || (p.attack != null && p.attack.key == 'e');
                foreach (Button b in p.buttons) if (b.key == 'e') active = true;
                if (active || p.rangeCooldown > 0)
                {
                    if (p.messageTicks == 0) p.Show(p.rangeCooldown > 0 ? "REARMING" : "SHOT ACTIVE", 20);
                    return;
                }
            }
            if (key == 'f' && (p.energy < 100 || p.shots.Count > 0 || (p.attack != null && p.attack.key == 'f')))
            {
                p.Show(p.energy < 100 ? "BUILD METER WITH HITS" : "SPECIAL ACTIVE", 32);
                return;
            }
            if (p.buttons.Count >= 4) return;
            string prefix = p.attack != null ? p.attack.path : p.path;
            foreach (Button b in p.buttons) prefix += b.key;
            bool combo = (p.attack == null || p.attack.path.Length > 0) && Route(p.fighter, prefix + key) != null;
            p.buttons.Add(new Button { key = key, step = step, life = combo ? 35 + 14 * p.buttons.Count : 12 });
        }

        static void ResetRoute(Combatant p)
        {
            p.window = 0;
            p.path = "";
        }

        static void StartAttack(Combatant p, Combo link)
        {
            char key = p.buttons[0].key;
            int step = p.buttons[0].step;
            p.buttons.RemoveAt(0);
            if (key == 'e' && (p.rangeCooldown > 0 || p.shots.Count != 0)) return;
            if (key == 'f' && (p.energy < 100 || p.shots.Count != 0)) return;
            Fighter f = p.fighter;
            Attack a = new Attack();
            a.key = key;
            a.path = link != null ? p.path + key : Route(f, key.ToString()) != null ? key.ToString() : "";
            a.finisher = link != null && link.keys == a.path ? link : null;
            a.move = key == 'e' ? f.distance : f.normals.Get(key);
            a.special = key == 'f' ? f.special : null;
            a.hit = key == 'f' ? f.special.beats[0] : link == null ? a.move.hit :
                Math.Min(a.move.hit, a.finisher == null ? 6 : 8);
            // Only on a grounded opener. A buffered combo always keeps its route.
            if (link == null && p.y == 0 && p.vy == 0 && step != 0 && p.guard >= 12 && p.guardLock == 0)
            {
                a.step = step;
                a.hit += step > 0 ? 3 : 6;
                p.guard -= 12;
                p.guardRest = Math.Max(p.guardRest, 24);
            }
            a.total = (a.step == 0 ? 0 : 4) + a.LastBeat + (key == 'f' ? f.special.recovery : a.move.recovery);
            a.range = key == 'f' ? f.special.reach : a.move.range + (link == null ? 0 : 23);
            a.ranged = (key == 'e' && !f.unarmed) || (f.ranged && (key == 'f' || key == 'd'));
            if(key=='e' && f.unarmed) p.rangeCooldown=f.distance.cooldown;
            a.origin = p.x;
            a.dashed = p.driveTime > 0;
            a.running = a.dashed || (link != null ? p.attack != null && p.attack.running : p.vx * p.direction > .58 * f.speed);
            a.advance = Clamp(p.vx * p.direction / f.speed, 0, 1);
            a.riposte = p.counterTime > 0;
            a.answer = p.answerTime > 0;
            a.withdrawing = p.withdrawTime > 0 || p.vx * p.direction < -.36 * f.speed;
            p.counterTime = p.answerTime = p.driveTime = p.withdrawTime = 0;
            p.streak = p.entry == key && link == null ? p.streak + 1 : 1;
            p.entry = key;
            if (link == null) p.hits = p.hitTimer = p.messageTicks = 0;
            ResetRoute(p);
            if (a.step != 0) p.Show(a.step > 0 ? "DRIVING CHECK" : "PULL COUNTER", a.total);
            p.attack = a;
            p.vx = 0;
            p.blocking = false;
            if (key == 'f')
            {
                p.energy = 0;
                p.buttons.Clear();
                p.armored = f.trait == "wall" || f.trait == "brace";
                p.Show(f.specialName, 70);
            }
        }

        static void Dec(ref int timer) { if (timer > 0) timer--; }

        static void Advance(Combatant p, Combatant other, InputFrame input)
        {
            Fighter f = p.fighter;
            Dec(ref p.hitFlash);
            Dec(ref p.messageTicks);
            Dec(ref p.hitTimer);
            Dec(ref p.dashCooldown);
            Dec(ref p.rangeCooldown);
            Dec(ref p.parryCooldown);
            Dec(ref p.guardRest);
            Dec(ref p.counterTime);
            Dec(ref p.answerTime);
            Dec(ref p.driveTime);
            Dec(ref p.withdrawTime);
            Dec(ref p.mobility);
            if (p.hitTimer == 0) p.hits = 0;
            if (p.messageTicks == 0) p.message = "";
            if (p.guardLock > 0)
            {
                if (--p.guardLock == 0) { p.guard = 45; p.guardRest = 18; }
            }
            else if (!p.blocking && p.stun == 0 && p.guardRest == 0)
                p.guard = Math.Min(100, p.guard + .34f + .005f * f.stats.agility);
            if (p.window > 0 && --p.window == 0) ResetRoute(p);
            for (int i = p.buttons.Count - 1; i >= 0; i--)
            {
                Button b = p.buttons[i];
                if (--b.life <= 0) p.buttons.RemoveAt(i);
                else p.buttons[i] = b;
            }
            p.y = Math.Max(0, p.y + p.vy / Units);
            p.vy = p.y == 0 ? 0 : p.vy - Gravity;
            if (p.retreat > 0)
            {
                p.retreat--;
                p.x -= p.direction * f.speed * .93f / Units;
            }
            if (p.stun > 0)
            {
                p.stun--;
                p.blocking = p.guardLock == 0 && p.guarded && input.guard;
                p.guardAge = p.blocking ? p.guardAge + 1 : 0;
                return;
            }
            p.blocking = p.guarded = false;
            if (p.attack != null && AdvanceAttack(p, other.initialX)) return;
            bool grounded = p.y == 0 && p.vy == 0;
            bool guard = input.guard && grounded && p.guardLock == 0;
            if (guard && p.dash <= 3) p.dash = 0;
            if (p.dash > 0)
            {
                double t = (f.dash - p.dash + .5) / f.dash;
                p.x += p.direction * f.dashSpeed * (float)(.46 + .84 * Math.Sin(Math.PI * t)) / Units;
                p.dash--;
                p.driveTime = 13;
                p.vx = 0;
                return;
            }
            if (guard)
            {
                p.vx = p.mobility = 0;
                p.blocking = true;
                p.guardAge++;
                p.buttons.Clear();
                ResetRoute(p);
                return;
            }
            p.guardAge = 0;
            if (p.mobility > 0 && grounded)
            {
                if (p.jumpBuffered) { p.mobility = 0; p.vy = p.jumpSpeed = f.jump; }
                else if (p.dashCooldown == 0)
                {
                    p.mobility = 0;
                    p.dash = f.dash;
                    p.dashCooldown = f.cooldown;
                    p.vx = 0;
                    return;
                }
            }
            int axis = (input.right ? 1 : 0) - (input.left ? 1 : 0);
            float wanted = axis * f.speed * (axis == -p.direction ? f.back : 1);
            float gain = (p.y > 0 ? .35f : 1) * f.accel * (axis == 0 ? 1.3f : 1) * (.77f + f.stats.agility * .003f);
            p.vx += Clamp(wanted - p.vx, -gain, gain);
            p.x += p.vx / Units;
            if (p.buttons.Count > 0) StartAttack(p, NextLink(p));
        }

        static Combo NextLink(Combatant p)
        {
            return p.window == 0 || p.buttons.Count == 0 ? null : Route(p.fighter, p.path + p.buttons[0].key);
        }

        static void CloseGap(Combatant p, float enemyX, int stop, float speed)
        {
            float distance = Math.Abs(enemyX - p.x) * Units;
            p.x += p.direction * Clamp(distance - stop, 0, speed) / Units;
        }

        static bool AdvanceAttack(Combatant p, float enemyX)
        {
            Attack a = p.attack;
            Fighter f = p.fighter;
            a.age++;
            // A whiff cannot replay the remaining combo inputs in neutral.
            if (!a.connected && !a.ranged && a.age == a.LastBeat + 3) p.buttons.Clear();
            if (a.ranged && a.path.Length > 0 && a.age == a.hit + 8 && p.window == 0) p.buttons.Clear();
            if (a.special != null && !f.ranged)
            {
                float speed = a.age > a.hit ? 6 : a.special.close * (float)(.48 + .7 * Math.Sin(Math.PI * a.age / a.hit));
                if (f.trait == "leap" && a.age == 4 && p.y == 0) p.vy = p.jumpSpeed = 7;
                if (a.age <= a.LastBeat) CloseGap(p, enemyX, f.trait == "reach" ? 164 : 133, speed);
                if (a.age > a.hit) p.armored = false;
            }
            // Displace the actual fighter. The pull can be caught at the wall
            // and the check can be interrupted during its longer startup.
            if (a.step != 0 && a.age <= a.hit)
            {
                if (a.step < 0 && a.age <= 5)
                    p.x -= p.direction * (float)(32 * (Smooth(0, 5, a.age) - Smooth(0, 5, a.age - 1))) / Units;
                else
                {
                    int start = a.step > 0 ? 0 : 5;
                    float distance = a.step > 0 ? 51 : 38;
                    float speed = distance * (float)(Smooth(start, a.hit, a.age) - Smooth(start, a.hit, a.age - 1));
                    CloseGap(p, enemyX, a.step > 0 ? 120 : 130, speed);
                }
            }
            if (a.Chain > 1 && a.age <= a.hit) CloseGap(p, enemyX, 128, f.trait == "flow" ? 17 : 14);
            if (a.key == 'e' && f.unarmed && a.age <= a.hit)
                CloseGap(p, enemyX, 117, 9f * (float)Math.Sin(Math.PI * a.age / a.hit));
            if (a.key == 'd' && a.age < a.hit && !f.ranged) CloseGap(p, enemyX, 136, f.approach);
            Combo link = NextLink(p);
            if (link != null && a.connected && a.age >= a.hit + 3)
            {
                StartAttack(p, link);
                return true;
            }
            bool footwork = p.mobility > 0 && a.connected && a.finisher == null && a.special == null &&
                a.age >= a.total - 3 && p.y == 0 && p.vy == 0 && (p.jumpBuffered || p.dashCooldown == 0);
            if (a.age < a.total && !footwork) return true;
            p.attack = null;
            p.armored = false;
            return false;
        }

        // Shot height is measured from a 550-unit ground line in the authored
        // hit profiles. World-space height is always positive above the ground.
        static void Launch(Combatant p, Attack a, int beat)
        {
            Fighter f = p.fighter;
            bool secondary = a.key == 'e';
            string kind = secondary ? f.distance.kind : f.id == 2 ? "bullet" : "arrow";
            int height = !secondary ? 393 : kind == "bullet" ? 354 : kind == "arrow" ? 344 : 323;
            float y = p.y + (550 - height) / Units;
            p.shots.Add(new Projectile {
                attack = a, beat = beat, kind = kind, direction = p.direction,
                x = p.x + p.direction * 72 / Units, distance = 72, y = y, startY = y,
                angle = p.direction == 1 ? 0 : (float)Math.PI,
                speed = secondary ? f.distance.speed : f.id == 2 ? 39 : f.id == 4 ? 29 : 33,
                arc = secondary ? f.distance.arc : 0
            });
            if (secondary) p.rangeCooldown = f.distance.cooldown;
        }

        static float Height(Projectile z, int travel)
        {
            if (z.arc == 0) return z.startY;
            float t = Clamp((travel - 72f) / (z.attack.range - 72), 0, 1);
            return z.startY - t * ((z.kind == "bullet" ? 11 : 49) + z.arc * (t - .56f)) / Units;
        }

        static bool Intersects(Projectile z, float shotY, float targetY)
        {
            float h = 550 - (shotY - targetY) * Units;
            if (z.arc == 0) return Math.Abs(h - 393) < 104;
            return h >= 267 && h <= 488 - 63 * Smooth(10, 93, targetY * Units);
        }

        void Collect(Combatant p, Combatant o)
        {
            Attack a = p.attack;
            if (a != null)
            {
                for (int i = a.struck + 1; i < a.Count; i++)
                {
                    int age = a.age - a.Beat(i);
                    if (age < 0) break;
                    if (a.ranged)
                    {
                        if (age == 0) { Launch(p, a, i); a.struck = i; }
                    }
                    else if (age <= (a.key == 'a' ? 1 : 2) && Math.Abs(o.x - p.x) * Units <= a.range + .0001f &&
                        Math.Abs(o.y - p.y) * Units < 102)
                    {
                        a.struck = i;
                        contacts.Add(new Contact { attacker = p, target = o, attack = a, beat = i });
                    }
                }
            }
            // Projectiles keep the original attack and velocity after the firing
            // animation ends, even when the attacker gets interrupted.
            for (int i = 0; i < p.shots.Count; i++)
            {
                Projectile z = p.shots[i];
                z.age++;
                float dx = z.direction * Math.Min(z.speed, z.attack.range - z.distance) / Units;
                z.distance = Math.Min(z.attack.range, z.distance + z.speed);
                z.x += dx;
                float y = Height(z, z.distance);
                if (z.arc != 0) z.angle = (float)Math.Atan2(y - z.y, dx);
                z.y = y;
                bool hit = Math.Abs(o.x - z.x) * Units < 42 && Intersects(z, z.y, o.y);
                if (hit)
                    contacts.Add(new Contact { attacker = p, target = o, attack = z.attack, beat = z.beat, shot = z });
                if (hit || z.age >= 46 || z.distance >= z.attack.range || Math.Abs(z.x) * Units > 640)
                    p.shots.RemoveAt(i--);
            }
        }

        struct Strike
        {
            public int raw, damage, wear, prevented;
            public string zone;
        }

        internal static bool LowSecondary(int id) { return
            id == 0 || id == 1 || id == 3 || id == 4 || id == 7 || id == 15 || id == 18 || id == 19; }

        // Compute region, kinetic bonuses, armor coverage and wear at contact.
        // The same formulas apply to both players; AI never changes these rolls.
        static Strike Evaluate(Contact hit, bool far, bool parry)
        {
            Combatant p = hit.attacker, o = hit.target;
            Fighter f = p.fighter;
            Stats att = f.stats, def = o.fighter.stats;
            Attack a = hit.attack;
            int id = f.id, target = o.fighter.id, beat = hit.beat;
            char key = a.key;
            bool special = a.special != null, finish = a.finisher != null;
            int pose = special ? a.special.poses[beat] : finish ? a.finisher.pose : a.move.pose;
            string type = finish && !a.ranged ? f.normals.d.type : a.move.type;
            if (special && !a.ranged && (pose == 4 || pose == 5)) type = "blunt";
            bool cut = type == "cut", blunt = type == "blunt", shot = type == "shot";
            bool high = (pose == 10 && (special || finish)) || (key == 'd' && (id == 3 || id == 5 || id == 13));
            bool low = (key == 's' && LowSecondary(f.Rig))
                || (special && pose == 9);
            float y = hit.shot != null ? 550 - (hit.shot.y - o.y) * Units :
                (high ? 299 : low ? 447 : key == 'a' ? 359 : 376) - (p.y - o.y) * Units;
            bool head = y < 328, legs = y > 420;
            int power = special ? a.special.damage[beat] : finish ? a.finisher.damage : a.move.damage;
            double gap = Math.Abs(o.x - a.origin) * Units;
            double falloff = key == 'e' && a.ranged ? .72 + .28 * Smooth(110, 290, gap) - .12 * Smooth(.72 * a.range, a.range, gap) :
                far && !special ? (shot ? .68 : .76) : 1;
            double form = shot ? att.skill : blunt ? .64 * att.strength + .36 * att.agility :
                cut ? .58 * att.strength + .42 * att.skill : .27 * att.strength + .73 * att.skill;
            double factor = 1.09 + (form - 80) * .007 + (head ? .095 : 0);
            if (a.step < 0 && o.attack != null && o.attack.age > o.attack.LastBeat) factor += .28;
            if (a.riposte && beat == 0)
            {
                factor += .165;
                if ((id == 1 && key == 'd') || (id == 8 && key == 's') || (id == 14 && key == 'a')) factor += .155;
            }
            if (f.id>=20 && beat==0) {
                if (f.trait=="wall" && a.answer && key=='a') factor+=.18;
                if (f.trait=="rush" && a.dashed) factor+=.14;
                if (f.trait=="parry" && a.riposte) factor+=.12;
                if (f.trait=="exit" && a.withdrawing) factor+=.11;
                if (f.trait=="flow" && a.Chain>1) factor+=.06;
            }
            if (a.answer && id == 0 && key == 'a') factor += .29;
            if (a.dashed && ((id == 7 && key == 's') || ((id == 4 || id == 15) && key == 'd'))) factor += .18;
            if (a.withdrawing && id == 12 && key == 'e') factor += .14;
            if (id == 10 && key == 'd' && p.y > 0 && p.vy < 0) factor += .17;
            if (id == 19 && finish && a.running) factor += .19;
            if (key == 'd' && !a.ranged)
            {
                double ratio = Math.Abs(o.x - p.x) * Units / a.range;
                if (f.trait == "reach" || id == 0 || id == 16) factor += .19 * Smooth(.66, .91, ratio) - .055;
                if (id == 3 || id == 5 || id == 10 || id == 13) factor += .095 * Smooth(.62, .82, ratio);
            }
            bool fast = f.trait == "rush" || f.trait == "flow";
            if (!a.ranged) factor += a.advance * (fast ? .13 : .045);
            if (a.Chain > 1 && id != 11 && fast) factor += .05;
            int rhythm = id == 11 && a.Chain > 1 ? 1 : 0;
            int raw = Math.Max(1, Round(power * factor * falloff) + rhythm);
            double coverage = (head ? def.head : legs ? def.legs : def.torso) * .01;
            double stop = cut ? .465 : blunt ? .255 : shot ? .159 : .358;
            if (target == 2 && !head && !legs && shot) stop = .54;
            if (target == 2 && !shot) stop *= .69;
            if (target == 3 || target == 5 || target == 8) stop += cut ? .064 : blunt ? -.067 : -.036;
            if ((target == 10 || target == 12 || target == 15) && blunt) stop += .08;
            if (id == 6 && key == 'e') stop *= .55;
            double aim = (att.skill - 80) * (blunt ? .0007 : .0022);
            double absorption = Math.Max(.08, Math.Min(.54, stop - aim)) * def.armor * .01 * coverage * o.armor * .01;
            int prevented = Round(raw * absorption);
            int chip = o.fighter.trait == "wall" || parry ? 0 : Math.Min(Math.Max(0, (int)o.hp - 1), (int)Math.Ceiling(raw * .1));
            double stress = blunt ? 1.64 : shot ? 1.51 : cut ? 1.17 : 1.01;
            return new Strike {
                raw = raw, prevented = prevented, zone = head ? "HEAD" : legs ? "LEGS" : "TORSO",
                damage = o.blocking ? chip : Math.Max(1, Round((raw - prevented) * (o.armored ? .4 : 1))),
                wear = o.blocking ? 0 : Math.Min((int)o.armor, Round((power * stress + 1) * coverage * (1.19 - def.armor * .0036)))
            };
        }

        static void Halt(Combatant p, int stun)
        {
            p.stun = p.initialStun = stun;
            p.retreat = p.dash = p.mobility = 0;
            p.vx = 0;
            p.attack = null;
            p.armored = p.guarded = p.blocking = false;
            p.buttons.Clear();
            p.hits = p.hitTimer = p.streak = p.messageTicks = p.counterTime = p.answerTime = p.driveTime = p.withdrawTime = 0;
            ResetRoute(p);
        }

        void Impact(Contact hit, bool cpu)
        {
            Combatant p = hit.attacker, o = hit.target;
            Attack a = hit.attack;
            int beat = hit.beat;
            bool special = a.special != null;
            bool end = a.finisher != null || (special && beat == a.Count - 1);
            bool guard = o.blocking;
            bool parry = guard && o.fighter.trait == "parry" && o.guardAge <= (o.fighter.id == 1 ? 6 : 4) && o.parryCooldown == 0;
            bool far = a.ranged && Math.Abs(o.x - a.origin) * Units > 300;
            Strike result = Evaluate(hit, far, parry);
            o.armor -= result.wear;
            bool armored = o.armored;
            a.connected = !guard && !armored;
            if (a.connected)
            {
                p.hits++;
                p.hitTimer = 54;
                if (a.path.Length > 0 && p.attack == a && !far)
                {
                    p.path = a.path;
                    if (a.finisher != null)
                    {
                        p.window = 0;
                        if (cpu && (watching||p==left)) (p==left?away:home).learned = a.path[0];
                        p.Show(a.finisher.name, 64);
                    }
                    else p.window = 24;
                }
                if (special) p.Show(p.fighter.specialName, 52);
                Halt(o, end ? 17 : special ? Math.Max(13, a.Beat(beat + 1) - a.Beat(beat)) : far ? 10 : a.move.stun);
                o.hitFlash = 6;
                if (result.wear > 0 && o.armor == 0) o.Show("ARMOR BROKEN", 37);
                int push = end ? (special ? a.special.knock : a.finisher.push) : special ? 7 : a.move.push + (a.step > 0 ? 13 : 0);
                o.x += p.direction * (far && !special ? Round(push * .48) : push) / Units;
                if (end) o.vy = o.jumpSpeed = special ? a.special.lift : a.finisher.lift;
                if (end && special && p.fighter.trait == "exit")
                {
                    p.retreat = 12;
                    p.withdrawTime = a.special.recovery + 21;
                }
            }
            else
            {
                p.hits = p.hitTimer = 0;
                ResetRoute(p);
                if (p.attack == a) p.buttons.Clear();
                if (guard) Block(p, o, a, result.raw, parry, far, cpu);
                else { o.armored = false; o.Show("ARMORED", 23); }
            }
            o.hp = Math.Max(0, o.hp - result.damage);
            if(training && o==right)regenerate=80;
            if(OnContact!=null)OnContact(new ContactReport {
                source=p, target=o, damage=result.damage, absorbed=result.prevented, wear=result.wear,
                key=a.key, pose=special?a.special.poses[beat]:a.finisher!=null?a.finisher.pose:a.move.pose,
                chain=a.Chain, ranged=a.ranged, armored=armored,
                zone=result.zone, blocked=guard, parried=parry, beat=beat, special=special, finisher=end,
                move=a.step>0?"DRIVING CHECK":a.step<0?"PULL COUNTER":special?p.fighter.specialName:a.finisher!=null?a.finisher.name:a.key=='e'?p.fighter.distance.name:
                    p.fighter.moves[a.key=='a'?0:a.key=='s'?1:2]
            });
            if (!special)
            {
                int bonus = a.connected && a.finisher != null ? a.finisher.bonus : 0;
                p.energy = Math.Min(100, p.energy + (guard ? 2 : far ? 8 : 15 - a.Chain) + bonus);
            }
            o.energy = Math.Min(100, o.energy + (int)Math.Ceiling(result.damage * .83) + (parry ? 12 : 0));
            freeze = Math.Max(freeze, guard ? 1 : end ? 5 : special || a.key == 'a' ? 2 : 3);
        }

        void Block(Combatant p, Combatant o, Attack a, int raw, bool parry, bool far, bool cpu)
        {
            o.guarded = true;
            o.stun = o.initialStun = parry ? 2 : a.key == 'a' ? 5 : 7;
            o.x += p.direction * (far ? 2 : 7) / Units;
            o.answerTime = 23;
            o.Show(parry ? "PARRY" : "GUARD", 22);
            if (parry)
            {
                o.parryCooldown = 70;
                o.guard = Math.Min(100, o.guard + 15);
                o.counterTime = 20;
                if (!far) Halt(p, 20);
                if (cpu && (watching||o==right)) { var brain=o==right?away:home; brain.read=0;brain.counter=true; }
                return;
            }
            int id = p.fighter.id;
            double load = a.key == 'f' ? raw * 1.8 : a.key == 'e' ? (id == 6 ? 62 : raw * 2.7) :
                a.key == 'd' ? (id == 3 ? 42 : 34) : a.key == 's' ? 23 : 15;
            double pressure = .56 + p.fighter.stats.strength * .0055;
            o.guard = Math.Max(0, o.guard - Round(load * pressure * (far ? (a.key == 'e' ? .74 : .44) : 1) / o.fighter.endurance));
            o.guardRest = 26;
            if (o.guard == 0)
            {
                Halt(o, 26);
                o.guardLock = 26;
                o.guardAge = 0;
                o.Show("GUARD BREAK", 35);
            }
        }

        static void Plan(Combatant p, string sequence)
        {
            p.buttons.Clear();
            for (int i = 0; i < sequence.Length; i++)
                p.buttons.Add(new Button { key = sequence[i], life = 27 + 23 * i });
        }

        static bool ClearsShot(Projectile shot, Combatant target)
        {
            Fighter f = target.fighter;
            float vy = f.jump, y = 0, x = target.x, vx = target.vx;
            for (int i = 1; i <= 46 - shot.age; i++)
            {
                if (i > 1) { y = Math.Max(0, y + vy / Units); vy -= Gravity; }
                float gain = f.accel * (y > 0 ? .35f : 1) * (.77f + f.stats.agility * .003f);
                vx += Clamp(target.direction*f.speed - vx, -gain, gain);
                x += vx / Units;
                int distance = Math.Min(shot.distance + i * shot.speed, shot.attack.range);
                float dx = (x - shot.x) * Units - shot.direction * (distance - shot.distance);
                if (Math.Abs(dx) < 42 && Intersects(shot, Height(shot, distance), y)) return false;
                if (dx*shot.direction < -42 || distance >= shot.attack.range) break;
            }
            return true;
        }

        InputFrame Computer(Combatant p,Combatant rival,Controller brain)
        {

            Fighter f = p.fighter;
            Cpu cpu = f.cpu;
            float gap = (right.x - left.x) * Units;
            int elapsed = RoundTicks - ticksRemaining;
            bool dash = false, jump = false;
            bool idle = p.attack == null && p.stun == 0 && p.buttons.Count == 0 && p.dash == 0;
            if (elapsed % cpu.delay == 0 && brain.read == 0)
            {
                brain.held = new InputFrame();
                double roll = random.NextDouble();
                double limit = f.ranged ? 990 : f.special.reach + f.special.close * f.special.beats[0] * .8;
                if (idle && p.energy == 100 && p.shots.Count == 0 && elapsed >= 110 && gap <= limit && roll < cpu.rush * .81)
                    Plan(p, "f");
                else if (idle && f.unarmed && p.rangeCooldown == 0 && gap>151 && gap<213 && roll<cpu.rush)
                    Plan(p, "e");
                else if (idle && !f.unarmed && p.rangeCooldown == 0 && p.shots.Count == 0 && gap > Math.Max(282, f.normals.s.range + 105) &&
                    gap < f.distance.range && roll < (f.ranged ? .35 : f.trait == "rush" ? .27 : f.trait == "reach" ? .39 : .45))
                    Plan(p, "e");
                else if (idle && f.ranged && gap > 205 && p.entry == 'd' && p.streak >= 2 && roll < .71)
                {
                    if (roll < .18 && p.guard > 24) brain.held.guard = true;
                    else if (roll < .34 && -p.direction*p.x < 480 / Units) brain.held.right = true;
                    else { brain.held.left = true; dash = gap > 290; }
                }
                else if (idle && f.ranged && gap > 220 && p.shots.Count == 0 && roll < .54) Plan(p, "d");
                else if (gap > cpu.space)
                {
                    brain.held.left = true;
                    dash = idle && gap > 278 && roll < cpu.rush * .52;
                }
                else if (idle)
                {
                    if (roll < cpu.guard && p.guard > 24) brain.held.guard = true;
                    else if (roll < cpu.attack)
                    {
                        string keys = f.combos[random.NextDouble() < .55 ? 0 : 1].keys;
                        char first = gap > f.normals.Get(keys[0]).range ? 'd' : keys[0];
                        Plan(p, first == keys[0] && random.NextDouble() < .38 ? keys : first.ToString());
                    }
                    else brain.held.right = true;
                }
            }
            // React to visible telegraphs and travelling shots, never future input.
            if (idle && brain.read == 0 && p.buttons.Count == 0 && p.guard > 20)
            {
                Attack a = rival.attack;
                if (a != null && a.age == 8 && gap < 230 && a.Chain == 1 && a.key != 'f')
                {
                    if (a.key == brain.learned || rival.streak >= 3)
                    {
                        if (random.NextDouble() < .51) brain.read = 13;
                    }
                    else brain.learned = '\0';
                }
                if (a != null && a.key == 'f' && a.age == 9 && elapsed > 105 && gap < 346 && random.NextDouble() < cpu.guard + .07)
                    brain.read = 17;
                foreach (Projectile z in rival.shots)
                {
                    float distance = Math.Abs(z.x - p.x) * Units;
                    if (z.age != 4 || distance >= Math.Min(z.speed * 27, 800)) continue;
                    double roll = random.NextDouble();
                    float flight = distance / z.speed;
                    if (roll < .30 && flight > 10 && p.y == 0 && ClearsShot(z, p))
                    {
                        jump = true;
                        brain.held = new InputFrame { left = true };
                    }
                    else if (roll < .72) brain.read = 3 + (int)Math.Ceiling(flight);
                    break;
                }
            }
            if (brain.read > 0) { brain.read--; return new InputFrame { guard = true }; }
            if (brain.counter && p.stun == 0)
            {
                brain.counter = false;
                Plan(p, gap <= 145 ? f.combos[0].keys : "d");
                return new InputFrame();
            }
            InputFrame input = brain.held;
            input.dash = dash;
            input.jump = jump;
            if(p==left){
                bool previous=input.left;input.left=input.right;input.right=previous;
            }
            return input;
        }

        void Animate(Combatant p)
        {
            // 0 idle, 1 walk, 2 guard, 3 jump, 4..8 attacks, 9 hit/KO.
            if (p.hp <= 0) { p.clip = 9; p.phase = 1; return; }
            if (p.blocking)
            {
                p.clip = 2;
                p.phase = Math.Min(1, p.guardAge / 7f);
            }
            else if (p.stun > 0 && !p.guarded)
            {
                p.clip = 9;
                p.phase = 1 - (float)p.stun / p.initialStun;
            }
            else if (p.attack != null)
            {
                Attack a = p.attack;
                p.clip = 4 + "asdef".IndexOf(a.key);
                p.phase = (float)a.age / a.total;
            }
            else if (p.y > 0 || p.vy > 0)
            {
                p.clip = 3;
                p.phase = Clamp((p.jumpSpeed - p.vy) / Math.Max(1, 2 * p.jumpSpeed), 0, 1);
            }
            else if (!finished && (p.dash > 0 || Math.Abs(p.vx) > .1f || p.retreat > 0) && Math.Abs(p.x - p.initialX) * Units > .05f)
            {
                p.clip = 1;
                p.stridePhase += (p.x - p.initialX) * p.direction * Units / (p.fighter.stride * p.fighter.speed);
                p.stridePhase -= (float)Math.Floor(p.stridePhase);
                p.phase = p.stridePhase;
            }
            else
            {
                p.clip = 0;
                p.phase = ((training ? trainingTime : simulation ? filmTick : RoundTicks - ticksRemaining) % 120) / 120f;
            }
        }
    }
}
