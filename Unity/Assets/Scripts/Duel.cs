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
        public bool left, right, dash, jump, guard, a, s, d, e, f, q;
        public bool leftPress, rightPress, downPress;
        internal bool authoredReplay;
        // Up to four key-downs (the size of the command buffer), in the
        // order delivered by the OS. Old test tapes still supply bool edges.
        internal int ordered,pressCount,modified,directions;
        internal double firstPressTime;
        internal void AddPress(int button,double now){
            if(pressCount==4)return;
            if(pressCount==0)firstPressTime=now;
            ordered|=button<<(3*pressCount++);
        }
        internal void Capture(string characters,int mask,double now,bool shift=false,string keys="ASDFEQ"){
            int start=pressCount;
            if(mask==0)return;
            int used=0;
            // Holding a letter can generate text repeats without a key edge.
            // For layouts without letter text use a stable simultaneous chord order.
            if(characters!=null)foreach(char ch in characters){
                int key=keys.IndexOf(char.ToUpperInvariant(ch));
                if(key<0||(mask&(1<<key))==0)continue;
                AddPress(key,now);used|=1<<key;
            }
            for(int i=0;i<keys.Length;i++)if((mask&~used&(1<<i))!=0)AddPress(i,now);
            if(shift)modified|=(1<<pressCount)-(1<<start);
        }
        // Direction at key-down, separate from held movement for buffered attacks.
        public int attackAxis;
    }

    public sealed class Projectile
    {
        public float x, y, angle;
        public string kind;
        public int direction;
        internal int age, speed, distance, arc, beat;
        internal float startY,aimY,aimDistance;
        // F5 records the world-space flight on release. Store scalars here so
        // the deterministic combat assembly stays independent of Unity types.
        internal float filmX,filmY,filmZ,filmDX,filmDY,filmDZ,filmAxis;
        internal float launchX,launchY,launchZ;
        internal int filmTravel;
        internal Attack attack;
    }

    // Timing cues for the live F5 performance. Arcade moves keep the zero values.
    internal enum Passage { None, ShieldPress, DrawCut, LongPoint, Rush, Clinch, Combination, StopHit }
    internal enum Response { None, Catch, Beat, Slip, Pull, Jam }

    internal sealed class Attack
    {
        internal CombatMove technique;
        internal int linkBeat,sequence;
        internal CombatMove transfer;
        internal CombatBook.Series closingRoute;
        // Arcade commands and previews have no legacy path. Preserve the
        // outgoing clip separately, so motion can continue across a hit
        // without granting a second legacy cancel, rush or power bonus.
        internal char priorClip;
        internal char PreviousClip=>priorClip!=0?priorClip:
            path!=null&&path.Length>1?path[path.Length-2]:'\0';
        internal int BlendStartup=>PreviousClip!=0?hit:0;
#if JADE_HDRP
        internal int jadeStroke;
#endif
        public Passage passage;
        public char key;
        public int age, hit, total, range, struck = -1;
        public int line = -1; // Armed simulation: 0 body, 1 high, 2 reverse/thrust, 3 low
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
        public CombatMove command;
        internal CombatBook.Series closing;
        public int life, step;
    }

    public sealed class Combatant
    {
#if JADE_HDRP
        internal int jadeScore, jadeSide;
        internal float jadeLoad, jadeExit;
#endif
        public Fighter fighter;
        public float x, y, hp = 100, armor = 100, energy = 30, guard = 100;
        // Keep the old aggregate field for HUDs and legacy replay tracks. New
        // techniques sample the actual region, so worn boots cannot weaken a helm.
        readonly float[] panels={100,100,100,100};
        internal float bloodMark;
        internal static int Panel(string zone)=>zone=="HEAD"?0:zone=="LEGS"?2:zone=="ARMS"?3:1;
        internal float Condition(string zone)=>panels[Panel(zone)];
        internal void Wear(string zone,int amount,bool regional){
            if(amount<=0)return;
            if(!regional){
                armor=Math.Max(0,armor-amount);
                for(int i=0;i<4;i++)panels[i]=Math.Min(panels[i],armor);
                return;
            }
            int slot=Panel(zone);
            panels[slot]=Math.Max(0,panels[slot]-amount);
            armor=.2f*panels[0]+.4f*panels[1]+.23f*panels[2]+.17f*panels[3];
        }
        internal void Mend(){
            armor=100;bloodMark=0;
            for(int i=0;i<4;i++)panels[i]=100;
        }
        internal void MarkWound(int severity){
            bloodMark=Math.Min(1,bloodMark+.04f+severity*.009f);
        }
        public int direction, clip, hits, hitFlash, messageTicks, rangeCooldown;
        public float phase;
        public bool blocking;
        public string message = "";
        public Projectile projectile { get { return shots.Count == 0 ? null : shots[0]; } }
        public IReadOnlyList<Projectile> projectiles { get { return shots; } }

        internal readonly List<Projectile> shots = new List<Projectile>(4);
        internal readonly List<Button> buttons = new List<Button>(4);
        internal readonly StrokeBuffer strokes = new StrokeBuffer();
        public bool disarmed { get; internal set; }
        public int LastMove { get; internal set; } = -1;
        public GuardKind LastDefense { get; internal set; }
        public int injuries { get; internal set; }
        public float bloodLoss { get; internal set; }
        public float mobilityLoss { get; internal set; }
        public float armLoss { get; internal set; }
        internal int clinch, escape, lostAt, lastInjury,purchase;
        internal int recoilAge,recoilTicks;
        internal ImpactKind knockdown;
        internal bool Down=>hp>0&&stun>0&&(knockdown==ImpactKind.Throw||knockdown==ImpactKind.Sweep);
        // The first beat pulls the hips off line. The second lets the torso
        // settle. A slower recovery puts weight on the feet before control.
        internal float FallPhase {
            get {
                bool toss=knockdown==ImpactKind.Throw;
                float t=initialStun-stun,land=toss?25:19,rest=toss?30:22;
                float u=t<land?t/land:t<=rest?1:stun/(initialStun-rest);
                // The rig eases each segment. Front-loading the clock as
                // well made the victim reach the floor before release.
                return (toss?.985f:.883f)*u;
            }
        }
        internal float recoil;
        internal readonly int[] recent = new int[CombatBook.Count];
        internal Attack attack;
        internal Response response;
        internal float responseWeight;
        internal int responseSide;
        internal float vx, vy, jumpSpeed, stridePhase, initialX;
        internal int guardAge, guardLock, guardRest, parryCooldown, counterTime, answerTime;
        internal int dash, dashCooldown, driveTime, withdrawTime, retreat, mobility, hitTimer;
        internal int stun, initialStun, streak, window;
        internal char entry;
        internal string path = "";
        internal bool jumpBuffered, armored, guarded, dashBack, bufferedBack;
        internal int feintCooldown,deflectTime;
        // Committed Arcade defense. Store facing intent at the input edge,
        // including a dab of dash buffered during a frozen impact.
        internal int evadeRequest,evadeTicks;
        internal bool handFight,lowPull;
        internal float EvadeLoad {
            get {
                if(evadeTicks<=0)return 0;
                float x=Math.Min(1,Math.Min((16-evadeTicks)/4f,evadeTicks/9f));
                return x*x*(3-2*x);
            }
        }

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
    public sealed partial class Duel
    {
        const float Units = 110f, Gravity = .87f;
        const int RoundTicks = 3600;
        public Combatant left, right;
        public bool finished;
        public int ticksRemaining = RoundTicks, winner, freeze;
        internal void SetFilmDistance(int preset){
            if(!simulation||filmTick!=0)throw new InvalidOperationException("Set distance before starting a film.");
            float half=(preset==1?132:preset==2?73:255)/Units;
            left.x=-half;right.x=half;
            if(FreeFloor)OpenFloor();
        }
        public bool training;
        public bool simulation;
        // A repeatable rehearsal remains available for the contact benchmark.
        // A live performance always makes fresh decisions from the full book.
        internal bool rehearsal;
        // A continuous bout. Each fighter commits to movement, a strike or a
        // recovery window. No button buffer, round clock, hit stop or super meter.
        internal bool deferContact;
        int filmTick, exchangeLength, regroupAt;
        public int FilmFrame => filmTick;
        public float Axis { get; private set; }
        // Live simulation runs in floor metres. The legacy technique library
        // uses a radial reach in attack units, with a body allowance at zero.
        const float MetresPerStep=.925f*Units/197f, NeutralWidth=84f/197f;
        internal struct GroundPoint {
            internal float x,z;
            internal GroundPoint(float x,float z){this.x=x;this.z=z;}
            internal float Length=>(float)Math.Sqrt(x*x+z*z);
            public static GroundPoint operator +(GroundPoint a,GroundPoint b)=>new GroundPoint(a.x+b.x,a.z+b.z);
            public static GroundPoint operator -(GroundPoint a,GroundPoint b)=>new GroundPoint(a.x-b.x,a.z-b.z);
            public static GroundPoint operator *(GroundPoint a,float s)=>new GroundPoint(a.x*s,a.z*s);
            internal float Dot(GroundPoint b)=>x*b.x+z*b.z;
        }
        internal GroundPoint footL,footR,wasL,wasR;
        internal float wasAxis;
        internal bool FreeFloor {
            get {
#if JADE_HDRP
                if(IsJade)return false;
#endif
                return simulation&&!rehearsal;
            }
        }
        internal float FacingError(Combatant p)=>Side(p).turnLag;
        void OpenFloor(){
            var half=(NeutralWidth+(right.x-left.x)*MetresPerStep)*.5f;
            wasL=footL=new GroundPoint(-half,0);
            wasR=footR=new GroundPoint(half,0);
            wasAxis=Axis=0;
        }
        void Travel(){
            wasL=footL;wasR=footR;wasAxis=Axis;
            var line=footR-footL;
            var forward=line*(1/line.Length);
            var across=new GroundPoint(-forward.z,forward.x);
            const float ring=3.52f;
            GroundPoint Place(Combatant p,Corner c,GroundPoint site){
                float radius=site.Length;
                float edge=Clamp((radius-2.38f)/.94f,0,1);
                // Yield around the boundary. The fighter near the edge must
                // choose the open side instead of walking into an invisible wall.
                float exit=site.Dot(across);
                if(edge>.48f&&Math.Abs(exit)>.15f&&c.retreat>0){
                    c.circle=exit>0?-1:1;c.drift=Math.Max(c.drift,18);
                }
                var a=p.attack;
                bool fixedFoot=p.Down||p.stun>0||p.clinch>0||p.purchase>0;
                float carry=a==null?1:a.age<=a.hit?.12f:.56f;
                float speed=c.pivot*c.mobility*carry*(1-.48f*p.mobilityLoss)*(1-.30f*c.fatigue);
                if(!fixedFoot&&c.retreat>0)speed+=edge*c.circle*.51f;
                float accel=fixedFoot?.57f:a!=null?.28f:.16f;
                c.crossSpeed+=((fixedFoot?0:speed)-c.crossSpeed)*accel;
                var delta=forward*((p.x-p.initialX)*MetresPerStep)+across*(c.crossSpeed/60);
                if(edge>0){
                    var normal=site*(1/radius);
                    delta-=normal*(Math.Max(0,delta.Dot(normal))*edge);
                }
                var next=site+delta;
                return next.Length>ring?next*(ring/next.Length):next;
            }
            footL=Place(left,first,wasL);footR=Place(right,second,wasR);
            var mid=(footR+footL)*.5f;
            var chord=footR-footL;
            var direction=chord*(1/Math.Max(.001f,chord.Length));
            float distance=Clamp(chord.Length,NeutralWidth+.98f*MetresPerStep,NeutralWidth+6*MetresPerStep);
            var arm=direction*(distance*.5f);
            // Keep both roots within the circular set without dragging the
            // centre around when just one combatant takes a side step.
            float size=Math.Max((mid-arm).Length,(mid+arm).Length);
            if(size>ring)mid=mid*Math.Max(0,1-(size-ring)/Math.Max(.01f,size-arm.Length));
            footL=mid-arm;footR=mid+arm;
            float turn=(float)(Math.Atan2(-direction.Dot(across),direction.Dot(forward))*180/Math.PI);
            Axis+=turn;
            void Track(Combatant p,Corner c){
                var a=p.attack;
                bool committed=a!=null&&a.age>=a.hit*.53f&&a.age<a.hit+3;
                c.turnLag=Clamp((c.turnLag-turn)*(committed?.975f:.78f),-23,23);
                if(p.clinch>0||p.Down)c.turnLag*=.4f;
            }
            Track(left,first);Track(right,second);
            // Reconstruct radial travel for reach tests and stride phase.
            float centre=(left.initialX+right.initialX)*.5f+
                (mid-(wasL+wasR)*.5f).Dot(forward)/MetresPerStep;
            float span=(distance-NeutralWidth)*.5f/MetresPerStep;
            left.x=centre-span;right.x=centre+span;
        }
        public int LastContact { get; private set; } = -100;
        public bool LeftStruck { get; private set; }
        // Short combinations here describe the intended exchange, not a
        // queue of guaranteed attacks. Lose the line, miss, or get checked
        // and the fighter has to find another opening.
        sealed class Corner {
            public float crossSpeed,turnLag,mobility;
            public int seenLine=-1,readCount;
            public float fatigue, hurtLeg, slide, pace, stance, pivot, slip, feint, speed;
            public int wait, defend, counter, retreat, comboIndex, exchanges, drift, initiative;
            public int fakeAge, fakeTotal, fakeSide, fakeRest, backStep, circle;
            public string route="", preferred, reply;
            public CombatBook.Series series;
            public CombatMove intercept;
            public char previous;
            public int repeats, lastLine=-1, priorLine=-1;
            public bool closeNext;
            public int regather, missedTraces;
            // Readiness varies by bout and affects commitment and reaction time.
            public float intent,readiness;
            public float releaseStep;
            public Passage sequence;
            public int reactionTime, invitation, lastBait=-1;
            public int answerLine=-1;
            public Response returnFrom;
            public bool Available(char key)=>previous!=key||repeats<2;
            // Record only visible attacks. A fighter can be interrupted on the
            // same tick as the decision, before any pose has appeared.
            public void Remember(Attack a){
                if(a==null||a.age!=0)return;
                repeats=a.key==previous?repeats+1:1;
                previous=a.key;
                if(a.line>=0){priorLine=lastLine;lastLine=a.line;}
            }
            public Attack read;
            public bool holding, push, fade, quick, point, gun, shield, heavy, grappler;
            public int reach, measure;
            public void ResetRoute(){route="";comboIndex=initiative=0;sequence=Passage.None;series=null;intercept=null;}
            public void Prepare(Fighter f,Random rng,bool live){
                var m=f.normals;
                reach=Math.Max(m.a.range,Math.Max(m.s.range,m.d.range));
                holding=f.trait=="wall"||f.trait=="brace";
                push=f.trait=="rush"||f.trait=="leap";
                fade=f.trait=="exit"||f.trait=="parry";
                quick=f.trait=="flow"||f.trait=="burst";
                gun=f.distance.kind=="bullet"||f.distance.type=="shot";
                shield=!f.unarmed&&(f.moves[0]=="Shield"||f.moves[0]=="Bash");
                heavy=f.stats.armor>70||f.trait=="brace";
                point=!f.unarmed&&(m.d.range>=205||f.trait=="reach");
                grappler=f.number==51||f.number==52||f.number==54||f.number==57||f.number==59;
                // Intent comes from the actual loadout. Number is the stable
                // publication ID, independent of the body/animation donor.
                if(f.unarmed){
                    switch(f.number){
                        case 49: preferred="asd"; reply="da"; break; // palm, check, punch
                        case 50: preferred="ads"; reply="sd"; break; // jab, cross, knee
                        case 51: preferred="aas"; reply="ds"; break; // palm pressure
                        case 52: preferred="as"; reply="asd"; break; // establish grip before pulling
                        case 53: preferred="ad"; reply="sd"; break;
                        case 54: preferred="asd"; reply="ad"; break;
                        case 55: preferred="as"; reply="sd"; break;
                        case 56: preferred="ss"; reply="as"; break;
                        case 57: preferred="asd"; reply="sd"; break;
                        case 58: preferred="aad"; reply="ds"; break; // double jab, cross
                        case 59: preferred="asd"; reply="sa"; break;
                        default: preferred="as"; reply="ds"; break;
                    }
                }else if(gun){preferred=push?"ad":"da";reply=fade?"da":"ad";}
                else if(shield){preferred=point?"da":"ad";reply="ad";}
                else if(f.prop=="Katana"||f.prop=="Rapier"){preferred="ad";reply="da";}
                else if(point){preferred="da";reply="sd";}
                else if(f.trait=="brace"){preferred="ad";reply="da";}
                else {preferred=quick?"dad":"ad";reply=fade?"da":"ad";}
                measure=grappler?121:point?reach-13:push?Math.Min(143,reach-12):
                    f.unarmed?Math.Min(149,reach-9):Math.Min(reach-9,f.cpu.space+(holding?8:4));
                pace=Clamp(.95f+.0025f*(f.stats.agility-70)+.003f*(f.stats.skill-80)
                    -(holding?.075f:0)+(push?.08f:0),.74f,1.22f);
                mobility=Clamp(.87f+.009f*(f.stats.agility-74)-.003f*(f.stats.armor-40)
                    +(quick?.16f:0)-(heavy?.11f:0),.42f,1.32f);
                intent=live?(float)rng.NextDouble()*2-1:0;
                wait=!live?Round((f.cpu.delay+12+rng.Next(18))/pace):Round((f.cpu.delay+12+rng.Next(13)-intent*5)/pace);
                drift=32+rng.Next(64);
            }
        }
        readonly Corner first = new Corner(), second = new Corner();
        Corner Side(Combatant p)=>p==left?first:second;
        public float Stance(Combatant p) => Side(p).stance;
        public float Fatigue(Combatant p) => Side(p).fatigue;
        public float Feint(Combatant p) => Side(p).feint;
        public float Slip(Combatant p) => Side(p).slip;
        public float Pivot(Combatant p) => Side(p).pivot;

        public void Watch(){
            if(!simulation||training)throw new InvalidOperationException();
            if(finished)return;
            if(filmTick==0){
                regroupAt=2+random.Next(3);
                first.Prepare(left.fighter,random,FreeFloor);second.Prepare(right.fighter,random,FreeFloor);
                if(!rehearsal){
                    // Readiness varies independently of attributes. Against like
                    // equipment, vary recognition and execution together instead
                    // of compounding the same base skill at every decision.
                    if(FreeFloor&&CombatBook.Comparable(left.fighter,right.fighter)){
                        // Telegraphs are easier to read with familiar kit.
                        // A prepared fighter anticipates the angle sooner. A poor
                        // read leaves the same guard more exposed.
                        first.readiness=first.intent*4.1f;
                        second.readiness=second.intent*4.1f;
                        // With both weapons already aimed, or a large weight
                        // difference in the same weapon family, both opponents
                        // can read the first commitment. Keep individual timing
                        // around a common ready position and react to intent.
                        if((first.gun&&second.gun)||first.heavy!=second.heavy){
                            first.wait=Round((first.wait+105)/6f-10*first.intent);
                            second.wait=Round((second.wait+105)/6f-10*second.intent);
                        }
                    }
                    first.shield=CombatBook.Get(left.fighter,0).defense==GuardKind.Shield;
                    second.shield=CombatBook.Get(right.fighter,0).defense==GuardKind.Shield;
                }
                first.circle=random.Next(2)==0?1:-1;second.circle=-first.circle;
                if(FreeFloor){OpenFloor();first.drift+=25;second.drift+=9;}
            }
            filmTick++;
            ProgressInjuries(left);ProgressInjuries(right);
            if(left.hp<=0||right.hp<=0){
                contacts.Clear();finished=true;winner=Math.Sign(left.hp-right.hp);
                left.blocking=right.blocking=false;left.vx=right.vx=0;
                Animate(left);Animate(right);return;
            }
            first.Remember(left.attack);second.Remember(right.attack);
            left.initialX=left.x;right.initialX=right.x;
            float distance=right.x-left.x;
#if JADE_HDRP
            if(IsJade)CueJade(distance*Units);
            else
#endif
            {
                ReadInvitation(left,right,first,second,distance*Units);
                ReadInvitation(right,left,second,first,distance*Units);
            }
            // Both measure distance before either step, and both hits are
            // collected before resolving injuries, including simultaneous blows.
            if((filmTick&1)==0){Perform(left,right,first,distance);Perform(right,left,second,distance);}
            else{Perform(right,left,second,distance);Perform(left,right,first,distance);}
            if(FreeFloor){
                Circle(first,left);Circle(second,right);
                Travel();
            }else{
                float center=Clamp((left.x+right.x)*.5f,-2.2f,2.2f);
                float spread=Clamp((right.x-left.x)*.5f,.49f,3.0f);
                left.x=center-spread;right.x=center+spread;
            }
            // Keep animation velocity in legacy units/tick, including recoil and the arena limit.
            left.vx=(left.x-left.initialX)*Units;right.vx=(right.x-right.initialX)*Units;
            SetResponse(left,first);SetResponse(right,second);
            if(!FreeFloor){
                Circle(first,left);Circle(second,right);
                Axis=Clamp(Axis+(first.pivot-second.pivot)*.32f,-40,40);
                if(Math.Abs(Axis)>=39){first.circle=Axis>0?-1:1;second.circle=-first.circle;}
            }
            contacts.Clear();Collect(left,right);Collect(right,left);
            if(!deferContact)ResolveContacts(contacts.Count,true,false);
            // Break contact after a flurry, when both weapons are clear.
            // Give the fighter under pressure the longer exit. The other
            // fighter can take the next line first instead of mirroring it.
            if(exchangeLength>=regroupAt&&filmTick<3900&&left.attack==null&&right.attack==null&&
                left.stun==0&&right.stun==0&&first.comboIndex==0&&second.comboIndex==0&&
                left.shots.Count==0&&right.shots.Count==0&&left.hp>0&&right.hp>0){
                if(FreeFloor){
                    // The beaten fighter peels away. The other may stalk,
                    // cover or cut across the exit without a paired reset.
                    var pursuing=LeftStruck?first:second;
                    var yielding=LeftStruck?second:first;
                    Regroup(yielding,true);
                    if(pursuing.fatigue>.66f)Regroup(pursuing,false);
                    else {
                        pursuing.wait=Math.Min(pursuing.wait,pursuing.holding?19:8);
                        pursuing.circle=pursuing.point?-yielding.circle:yielding.circle;
                        pursuing.drift=22+random.Next(25);
                    }
                }else{Regroup(first,!LeftStruck);Regroup(second,LeftStruck);}
                exchangeLength=0;regroupAt=2+random.Next(3);
            }
            if(left.hp<=0||right.hp<=0){
                finished=true;winner=Math.Sign(left.hp-right.hp);
                left.blocking=right.blocking=false;
                left.vx=right.vx=0;
            }
            Animate(left);Animate(right);
        }
        void Regroup(Corner c,bool pressed){
            c.defend=c.counter=c.fakeTotal=c.backStep=0;
            c.reactionTime=c.invitation=0;c.returnFrom=Response.None;
            // The fighter who won the line may keep their ground and pursue.
            // A retreating fighter can turn out and return from a fresh angle.
            c.retreat=(pressed?39:c.push?0:10)+random.Next(15)+(c.fade?8:0);
            c.wait=c.retreat+(pressed?8:16)+random.Next(13);
            c.circle=-c.circle;c.drift=c.retreat+19;
        }
        void Circle(Corner c,Combatant p){
            bool planted=p.stun>0||p.attack!=null&&p.attack.age<=p.attack.hit+2;
            if(!planted&&--c.drift<=0){
                c.drift=38+random.Next(68);c.circle=-c.circle;
            }
            float orbit=planted?0:c.circle*(c.fade?.96f:c.holding?.52f:.80f)
                *(1-c.hurtLeg*.48f)*(p.blocking?.45f:Math.Abs(p.vx)>1?.76f:1);
            // Keep the shoulder outside the return line. A counter steps
            // through the new angle rather than undoing the evasive step.
            bool offLine=p.response==Response.Slip||p.response==Response.Beat;
            if(offLine)orbit+=(p.responseSide*(p.response==Response.Slip?1f:.72f)-orbit)*p.responseWeight;
            if(p.attack!=null&&p.attack.passage==Passage.StopHit)
                orbit=c.circle*.58f*(1-c.fatigue);
            c.pivot+=(orbit-c.pivot)*(offLine||planted?.26f:.082f);
        }
        // Between rounds the referee stops the bout. A fighter stays on
        // the mat until reset. Only the deciding round uses the lethal finish.
        internal void Stoppage(){
            if(!finished||!simulation)return;
            foreach(var p in new[]{left,right}){
                p.bloodLoss=0;p.purchase=p.clinch=0;
                if(p.hp>0)continue;
                p.hp=1;p.attack=null;p.blocking=false;
                p.knockdown=ImpactKind.Sweep;p.stun=p.initialStun=32;
                p.buttons.Clear();p.strokes.Clear();
                Animate(p);
            }
        }
        internal void RecoverAfterDuel(){
            if(!simulation||!finished)return;
            filmTick++;
            void Settle(Combatant down){
                if(!down.Down||down.stun<=12)return;
                down.stun--;Animate(down);
            }
            Settle(left);Settle(right);
            if(winner==0)return;
            Combatant p=winner>0?left:right;
            if(p.hp<=0)return;
            p.stun=0;
            if(p.attack!=null&&++p.attack.age>=p.attack.total)p.attack=null;
            var c=Side(p);
            c.pivot*=.82f;c.feint*=.76f;c.slip*=.82f;c.stance*=.97f;
            p.responseWeight*=.75f;
            Animate(p);
        }
        static void Footwork(Combatant p,Corner c,float speed){
            // Accelerate and brake on the ground. The view derives walk
            // phase from actual foot travel, including the change of lead.
            float gain=p.fighter.accel*(c.heavy?.37f:.51f)*(1-c.hurtLeg*.26f);
            c.speed+=Clamp(speed-c.speed,-gain,gain);
            p.vx=p.direction*c.speed;
            p.x+=p.vx/Units;
        }
        static void Respond(Combatant p,Corner c,Response response,int side,int ticks){
            if(p.response!=response)p.responseWeight*=.34f;
            p.response=response;p.responseSide=side;
            c.reactionTime=ticks;
            c.circle=side;c.drift=ticks+12;
            c.returnFrom=response;
        }
        static void SetResponse(Combatant p,Corner c){
            if(p.response==Response.None)return;
            // A checking blow starts inside the opponent's attack. Its cover
            // must survive the first few frames of that same windup.
            bool checking=p.response==Response.Jam&&p.attack!=null&&p.attack.age<Math.Min(4,p.attack.hit-1);
            if(p.stun>0||p.attack!=null&&!checking)c.reactionTime=0;
            if(c.reactionTime>0){
                c.reactionTime--;
                p.responseWeight=Math.Min(1,p.responseWeight+(c.heavy?.19f:.26f));
            }else{
                p.responseWeight=Math.Max(0,p.responseWeight-(p.stun>0?.29f:.113f));
                if(p.responseWeight==0)p.response=Response.None;
            }
        }
        // A feint has to be seen and believed. A wary defender may hold
        // position, reach early for a parry or step inside the false point.
        // Both decisions use the preceding frame, before either actor moves.
        void ReadInvitation(Combatant p,Combatant o,Corner c,Corner attacker,float gap){
            if(attacker.fakeTotal==0||c.lastBait==attacker.exchanges||p.stun>0||
                p.attack!=null||c.fakeTotal>0||c.defend>0||c.retreat>0||
                gap>attacker.reach+28||p.guard<14)return;
            int latency=Math.Max(4,Round(p.fighter.cpu.delay*.48+4*c.fatigue));
            if(attacker.fakeAge<latency||Math.Abs(attacker.feint)<.43f)return;
            c.lastBait=attacker.exchanges;
            float difference=o.fighter.stats.skill-p.fighter.stats.skill;
            if(random.NextDouble()>.49+difference*.009+c.fatigue*.19)return;
            int duration=attacker.fakeTotal-attacker.fakeAge+2;
            int side=attacker.fakeSide>0?-p.direction:p.direction;
            c.ResetRoute();
            if((c.grappler||c.push)&&gap<c.measure+12&&c.fatigue<.58f){
                Respond(p,c,Response.Jam,side,duration);
                c.wait=0;c.backStep=duration+5;c.closeNext=true;
            }else{
                bool pull=!c.shield&&(c.fade||gap>c.measure+7);
                Respond(p,c,pull?Response.Pull:c.shield?Response.Catch:Response.Beat,side,duration);
                if(pull)c.retreat=Math.Min(10,duration);
                else c.defend=duration;
                c.wait=Math.Max(c.wait,duration+5);
            }
            attacker.answerLine=attacker.fakeSide>0?3:1;
            attacker.invitation=duration+19;
        }

        void Observe(Combatant p,Combatant o,Corner c,float gap){
            var a=o.attack;
            if(a==null||c.read==a)return;
            var f=p.fighter;
            float skill=f.stats.skill*.01f;
            float readCost=FreeFloor?Math.Abs(c.turnLag)*.19f-((a.line==c.seenLine)?Math.Min(2,c.readCount):0):0;
            int latency=Math.Max(3,Round(f.cpu.delay*.54-2*skill+4*c.fatigue+readCost));
            // Read an aiming motion before release. This only affects the
            // decision to move. A projectile still intersects normally.
            bool alert=FreeFloor&&c.exchanges==0&&p.attack==null&&p.stun==0;
            if(FreeFloor)latency=Math.Max(3,latency-Round(c.intent*2+c.readiness*3)-(alert&&a.ranged?2:0));
            if(a.age<latency)return;
            bool familiar=c.read!=null&&c.read.key==a.key&&c.read.line==a.line;
            c.read=a;
            c.readCount=a.line==c.seenLine?Math.Min(4,c.readCount+1):1;
            c.seenLine=a.line;
            if(a.age>a.hit||gap>a.range+29||p.guard<12)return;
            bool danger=(p.fighter.unarmed||p.disarmed)&&a.technique?.weapon==true;
            // On the open floor a holding stance already affects retreat
            // and measure. Let the actual guard and timing decide the catch.
            double chance=.12+skill*.43+f.cpu.guard*.57+(c.holding&&!FreeFloor?.08:0)
                +(familiar?.08:0)-c.fatigue*.23;
            if(FreeFloor)chance=Clamp((float)chance+.27f*c.intent+.19f*c.readiness+.048f*(c.readCount-1)-.012f*Math.Abs(c.turnLag),.09f,.94f);
            if(FreeFloor&&danger&&a.hit-a.age>=4&&c.fatigue<.55f)chance=Math.Min(.95,chance+.22*skill);
            if(alert&&a.hit-a.age>=3)
                chance=Math.Min(.95,chance+(a.ranged?.19:danger?.16:.09)*skill);
            if(random.NextDouble()>chance)return;
            c.fakeTotal=0;c.invitation=0;c.ResetRoute();
            int side=a.line==2?-p.direction:a.line==3?p.direction:c.circle;
            int remaining=a.hit-a.age;
            if(AnswerThreat(p,o,c,gap,remaining,side,danger))return;
            if(a.ranged)return;
            bool inside=gap<Math.Min(f.normals.a.range+4,a.range-24);
            // Crowd a long windup with a short check. It must win on actual
            // timing or the incoming strike can still interrupt the entry.
            if(!danger&&inside&&a.key=='d'&&c.Available('a')&&c.fatigue<.63f&&
                remaining>=f.normals.a.hit-1&&random.NextDouble()<(c.grappler?.84:c.push?.53:.21)){
                Respond(p,c,Response.Jam,side,remaining+3);
                c.counter=remaining+5;c.wait=c.retreat=c.defend=0;c.closeNext=true;return;
            }
            // A fighter outside the arc can void it with a short pull.
            // No invulnerability window: the weapon still has to miss.
            float margin=(a.hit-a.age+2)*(c.fade?3.85f:2.85f);
            if((danger||c.fade||random.NextDouble()<(c.heavy?.23:.51))&&gap>a.range-margin){
                c.retreat=Math.Max(11,a.hit-a.age+7);
                c.backStep=c.retreat+12;
                c.wait=c.retreat;
                Respond(p,c,a.line==1||a.line==2&&!c.heavy?Response.Slip:Response.Pull,side,c.retreat);
            }else {
                c.defend=a.hit-a.age+4;
                Respond(p,c,c.shield||c.holding||p.fighter.unarmed?Response.Catch:Response.Beat,side,c.defend+2);
                c.drift=c.defend+1;
                c.retreat=0;
            }
        }
        void Perform(Combatant p,Combatant o,Corner c,float distance){
            var f=p.fighter;
            float gap=distance*Units;
            if(p.hitFlash>0)p.hitFlash--;
            if(p.rangeCooldown>0)p.rangeCooldown--;
            if(c.counter>0)c.counter--;
            if(c.backStep>0)c.backStep--;
            if(c.fakeRest>0)c.fakeRest--;
            if(c.invitation>0)c.invitation--;
            p.vx=0;
            p.x+=c.slide;c.slide*=.81f;
            c.fatigue=Clamp(c.fatigue-(p.attack==null?.0023f:.00028f)*f.endurance,0,1);
            p.guard=Math.Min(100,p.guard+(p.blocking?.035f:.27f)*f.endurance);
            float guard=p.stun>0?0:p.attack!=null?.05f:p.blocking?1:
                c.retreat>0?.88f:gap<c.reach+20?(c.holding?.82f:.66f):.34f;
            c.stance+=(guard-c.stance)*.14f;
            c.slip+=((c.retreat>0&&p.stun==0?1f:0f)-c.slip)*.25f;
            if(c.fakeTotal==0)c.feint*=.74f;
            if(p.stun>0){if(--p.stun==0)p.knockdown=ImpactKind.Blunt;p.blocking=false;c.speed=0;return;}
            if(p.attack!=null){
                AdvanceExchange(p,o,c,gap);return;
            }
            float gait=f.speed*(.46f+.14f*f.cpu.rush)*Math.Max(.38f,1-.25f*c.fatigue-.28f*c.hurtLeg-.25f*p.mobilityLoss);
#if JADE_HDRP
            if(IsJade){JadeStep(p,c,gap,gait);return;}
#endif
            if(o.Down&&o.stun>10){Footwork(p,c,0);return;}
            if(FreeFloor&&p.clinch==0&&p.purchase==0){
                float edge=(p==left?footL:footR).Length;
                if(edge>2.62f&&c.retreat>0){c.retreat=Math.Min(7,c.retreat);c.wait=Math.Min(c.wait,9);}
                if(edge>3.02f){c.retreat=0;c.closeNext=true;}
            }
            // Let a fighter who was caught during the initial read answer
            // when the attacker is recovering, instead of resetting the
            // spacing loop until a second attack arrives.
            bool answerOpening=FreeFloor&&p.hp<100&&c.exchanges==0&&p.stun==0&&
                (o.attack==null||o.attack.age>o.attack.hit+2);
            if(answerOpening){c.retreat=c.wait=c.fakeTotal=c.defend=c.backStep=0;c.counter=Math.Max(3,c.counter);}
            Observe(p,o,c,gap);
            // A recovering opponent has visibly passed the last active beat.
            // Stop backing away only when there is still time for an entry.
            // A new threat, a live projectile or exhaustion cancels this read.
            var spent=o.attack;
            bool outReached=FreeFloor&&f.unarmed&&!o.fighter.unarmed&&!o.disarmed;
            if(outReached&&
                spent!=null&&!spent.connected&&spent.age>spent.LastBeat+2&&
                !o.Down&&o.shots.Count==0&&c.fatigue<.64f&&p.guard>=15&&gap<211&&
                spent.total-spent.age>=Math.Max(5,(gap-141)/Math.Max(.5f,gait*1.4f))){
                c.retreat=c.wait=c.fakeTotal=c.defend=c.backStep=0;
                c.counter=Math.Max(c.counter,Math.Min(13,spent.total-spent.age));
                c.closeNext=gap<132;
            }
            if(outReached&&!o.Down&&o.stun>5&&o.shots.Count==0&&gap<165&&
                c.fatigue<.65f&&p.guard>15&&c.exchanges>0){
                // Stay in range after earning a stagger. Preserve the actual
                // recovery of our own last attack, never cancel it into a grab.
                c.retreat=c.fakeTotal=c.defend=c.backStep=0;
                c.wait=Math.Min(c.wait,2);
                c.closeNext=gap<=129;
            }
            if(c.defend>0){
                c.defend--;p.blocking=true;p.guardAge++;
                // Step into a shield catch, yield with a light parry. Never slide through the opponent.
                float receive=c.shield&&gap>141?.34f:c.holding?-.21f:-.64f;
                Footwork(p,c,p.guardAge<=6?gait*receive:0);
                return;
            }
            p.blocking=false;p.guardAge=0;
            if(c.wait>0)c.wait--;
            if(c.regather>0)c.regather--;
            // A short-range opening starts both fighters inside the threat
            // envelope. Finish the initial sizing-up before a full entry.
            if(FreeFloor&&c.exchanges==0&&gap<c.reach+16&&filmTick>=15&&c.backStep==0&&c.retreat==0)
                c.wait=Math.Min(c.wait,Math.Max(0,23-Round(c.intent*3)-filmTick));
            if(c.retreat>0&&gap<c.reach+137){
                c.retreat--;
                float leave=c.backStep>0?p.response==Response.Slip?1.09f:1.37f:f.back;
                Footwork(p,c,-gait*leave);
                return;
            }
            c.retreat=0;
            if(c.fakeTotal>0){
                float t=++c.fakeAge/(float)c.fakeTotal;
                c.feint=c.fakeSide*(float)Math.Sin(Math.PI*t);
                Footwork(p,c,gait*(t<.47f?.42f:-.34f));
                if(c.fakeAge>=c.fakeTotal){
                    c.fakeTotal=0;c.wait=c.invitation>0?1:2+random.Next(6);
                }
                return;
            }
            bool exposed=o.stun>0||o.guard<18||o.attack!=null&&o.attack.age>o.attack.hit+2;
            bool counter=c.counter>0||c.backStep>0&&exposed;
            bool follow=c.comboIndex>0;
            bool open=exposed||counter||c.invitation>0;
            // A fresh sightline takes priority for a firearm. Other thrown
            // weapons are an occasional opener or cover during a reset.
            // If hit before entering, answer across a long gap with an
            // available projectile instead of walking into a second swing.
            bool shoot=!p.disarmed&&!f.unarmed&&c.Available('e')&&gap>c.reach+(c.gun&&c.exchanges==0?25:51)&&gap<f.distance.range
                &&p.rangeCooldown==0&&p.shots.Count==0&&!follow&&
                (c.gun?c.wait<(FreeFloor?14:16):(answerOpening&&gap>c.reach+80)||c.exchanges==0&&random.NextDouble()<.015||c.fade&&random.NextDouble()<.006);
            int target=follow&&c.series!=null?Math.Min(c.reach,c.series.At(c.comboIndex).range-3):
                follow&&FreeFloor?Math.Min(c.reach-4,c.measure):
                follow?Math.Min(c.reach,f.normals.Get(c.route[c.comboIndex]).range+6):
                open?c.reach-5:c.measure;
            // To break a long-weapon exchange, step through to the check, bash
            // or secondary strike's real range. Never grant a short move extra reach.
            if(!c.Available('d')||!follow&&c.closeNext)
                target=Math.Min(target,Math.Max(f.normals.a.range,f.normals.s.range)-3);
            if(!c.Available('s'))target=Math.Min(target,Math.Max(f.normals.a.range,f.normals.d.range)-3);
            if(p.disarmed||p.clinch>0||c.closeNext)target=Math.Min(target,119);
            if(FreeFloor&&!follow&&!shoot&&!open&&!c.closeNext&&!p.disarmed&&p.clinch==0){
                var rival=Side(o);
                if(!c.point&&rival.point&&!o.disarmed)target=Math.Min(target,128);
                if(c.point&&!rival.point)target=Math.Min(c.reach-4,target+7);
                // A striker can start on the edge of their own kick or check,
                // rather than walking through an armed guard to grab range.
                if(outReached)target=Math.Min(c.grappler?121:Math.Min(151,c.reach-3),
                    Math.Max(target,c.grappler?121:c.reach-9));
                if(c.grappler&&gap<161)target=Math.Min(118,target);
            }
            // A grappler can initiate a reaching entry from the range of
            // their own lead move. The contact test still uses its true reach.
            if(FreeFloor&&c.exchanges==0&&f.unarmed&&p.hp<100&&p.rangeCooldown==0&&c.fatigue<.65f)
                target=Math.Max(target,Math.Min(c.reach,146));
            if(!shoot&&gap>target+3){
                if(filmTick>9){
                    float advance=gap>target+67?1.20f:gap>target+20?.92f:.53f;
                    // A fighter hit before committing should step into an opening
                    // as the opponent winds up instead of waiting for another hit.
                    if(FreeFloor&&c.exchanges==0&&p.hp<85&&c.fatigue<.60f)
                        advance=Math.Max(advance,gap>target+25?1.85f:1.28f);
                    if(c.holding&&c.wait>0)advance*=.55f;
                    if(answerOpening)advance=Math.Max(advance,gap>target+25?1.73f:1.12f);
                    // Re-enter once the other weapon has passed the strike window.
                    if(FreeFloor&&c.regather>0&&c.fatigue<.48f&&(o.attack==null||deferContact&&o.attack.age>o.attack.hit+2)&&gap>target+12)
                        advance=Math.Max(advance,gap>target+65?1.34f:1.04f);
                    // Step inside the weapon's reach while its owner recovers.
                    if(FreeFloor&&f.unarmed&&!o.fighter.unarmed&&(exposed||c.counter>0)&&!o.Down)
                        advance=Math.Max(advance,1.3f);
                    if(c.push||counter||follow)advance*=1.22f;
                    Footwork(p,c,gait*advance);
                }
                return;
            }
            // Let both fighters establish range before committing the opening strike.
            // Movement, defensive reads and replies stay live throughout.
            bool sizing=FreeFloor&&filmTick<22&&c.exchanges==0&&!counter;
            if(sizing||c.wait>0&&(!counter||follow)){
                // Manage distance while looking for an opening. A short weapon
                // crowds a long one, while a point fighter keeps room to extend.
                float adjust=shoot?0:Clamp((gap-target+(c.push||follow?19:3))*.033f,-.65f,.63f)*gait;
                Footwork(p,c,adjust);return;
            }
            if(!follow&&!shoot&&!open&&c.fakeRest==0&&c.regather==0&&(!FreeFloor||c.exchanges>0||p.hp>=100)){
                double deception=c.fade?.42:c.quick?.35:c.push?.14:.25;
                if(outReached&&gap<158)deception*=.3;
                if(random.NextDouble()<deception){
                    c.fakeTotal=Round((18+random.Next(12))/c.pace);
                    c.fakeAge=0;c.fakeSide=random.Next(2)==0?-1:1;
                    c.fakeRest=95+random.Next(120);c.drift=3;
                    return;
                }
            }
            bool entry=f.unarmed&&c.Available('e')&&!follow&&!counter&&p.rangeCooldown==0&&gap>126&&
                random.NextDouble()<(c.grappler||c.push?.44:.19);
            if(shoot||entry)c.ResetRoute();
            if(!rehearsal){
                ExchangeFromBook(p,o,c,gap,gait,shoot,entry,open,counter,follow);
                return;
            }
            char key=shoot||entry?'e':ChooseStrike(p,o,c,gap,open,counter);
            Move move=key=='e'?f.distance:f.normals.Get(key);
            bool end=c.route.Length>0&&c.comboIndex==c.route.Length;
            Combo link=end?Array.Find(f.combos,v=>v.keys==c.route):null;
            bool driving=c.speed>gait*.62f||entry||c.push&&gap>move.range-8;
            bool withdraw=c.backStep>0||c.speed<-.35f*gait;
            // Vary the preparation, preserving authored contact and release in
            // the view's retiming curve. Finish tracks have their own timing.
            int load=link!=null||key=='e'?0:counter||follow?-1:
                (c.heavy&&key=='d'?4:2)+Round(3*c.fatigue)+random.Next(3);
            int line=key=='d'&&!f.unarmed?WeaponLine(f,c,o,gap,counter):-1;
            if(line>=0&&link==null)load+=line==2?-2:line==1?2:line==3?1:0;
            Passage intent=shoot?Passage.None:entry?(c.grappler?Passage.Clinch:Passage.Rush):
                c.sequence!=Passage.None?c.sequence:Intent(p,c,key,counter);
            if(link==null&&key!='e'){
                if(intent==Passage.Rush||intent==Passage.Combination)load-=1;
                if(intent==Passage.DrawCut&&!follow)load+=2;
                if(intent==Passage.LongPoint&&line==2)driving=true;
            }
            int hit=Math.Max(4,move.hit+load);
            p.attack=new Attack{move=move,key=key,passage=intent,line=line,range=move.range,hit=hit,total=hit+move.recovery,
                path=c.route.Length>0?c.route.Substring(0,c.comboIndex):key.ToString(),origin=p.x,
                finisher=link,ranged=shoot,riposte=counter,advance=driving?.84f:gap>move.range-10?.59f:.23f,
                dashed=driving,answer=c.counter>0,withdrawing=withdraw,running=driving};
            if(entry)p.rangeCooldown=f.distance.cooldown;
            c.closeNext=key=='d'&&random.NextDouble()<(c.point?.31:c.push?.81:.57);
            c.counter=c.backStep=c.invitation=0;c.exchanges++;c.wait=0;c.speed=0;
            c.returnFrom=Response.None;
            float effort=key=='d'?.15f:key=='a'?.067f:.108f;
            c.fatigue=Clamp(c.fatigue+effort/Math.Max(.55f,f.endurance),0,1);
        }
        // Match the strike to the weapon, current measure and exposed armor.
        // Vary the return path after a check and don't mirror the last opposing attack.
        int WeaponLine(Fighter f,Corner c,Combatant o,float gap,bool counter){
            var m=f.normals.d;
            bool thrust=m.type=="pierce",heavy=m.type=="blunt"||c.heavy;
            int answer=Side(o).lastLine;
            int selected=0;double best=double.NegativeInfinity;
            for(int i=0;i<4;i++){
                if(i==c.lastLine)continue;
                double score=random.NextDouble()*4;
                if(i==c.priorLine)score-=1.45;
                if(i==answer)score-=1.2;
                if(c.invitation>0&&i==c.answerLine)score+=4;
                if(c.sequence==Passage.LongPoint&&i==2)score+=2.5;
                if(c.sequence==Passage.ShieldPress&&i==1)score+=1.7;
                if(c.sequence==Passage.DrawCut&&i==0)score+=2;
                switch(i){
                    case 0:score+=gap<158?.9:.2;break;
                    case 1:score+=(heavy?.9:0)+(o.fighter.stats.head<45?.55:0)-(counter?.6:0);break;
                    case 2:score+=(thrust?1.5:0)+(gap>m.range-17?.7:0)+(counter?.8:0);break;
                    case 3:score+=(o.fighter.stats.legs<48?.35:0)+(o.blocking?.6:0)-(thrust?.9:.35);break;
                }
                if(score>best){selected=i;best=score;}
            }
            return selected;
        }
        static Passage Intent(Combatant p,Corner c,char key,bool counter){
            if(counter)return Passage.StopHit;
            if(c.grappler)return Passage.Clinch;
            if(p.fighter.unarmed)return c.push?Passage.Rush:Passage.Combination;
            if(c.shield&&key=='a')return Passage.ShieldPress;
            if(key=='d'&&(p.fighter.normals.d.type=="pierce"||c.point&&!c.heavy))return Passage.LongPoint;
            if(key=='d'&&(c.heavy||c.fade||p.fighter.prop=="Katana"))return Passage.DrawCut;
            return c.push||c.closeNext?Passage.Rush:Passage.Combination;
        }
        // Every paired phrase names an opening and an intended return.
        // A blocked or interrupted entry never grants its follow-up.
        void PlanReply(Combatant p,Combatant o,Corner c,float gap,bool counter){
            var f=p.fighter;
            if(c.fatigue>.78f||gap>c.reach+9)return;
            int close=f.normals.a.range;
            bool crowded=gap<close+5;
            string plan=null;
            if(counter){
                switch(c.returnFrom){
                    case Response.Jam:
                        plan=c.grappler?"as":"ad";break;
                    case Response.Catch:
                        plan=c.shield&&crowded?"ad":f.unarmed?c.reply:"da";break;
                    case Response.Beat:
                        plan=c.quick&&crowded?"dad":"da";break;
                    case Response.Pull:
                    case Response.Slip:
                        plan=gap>f.normals.s.range||c.point?"da":c.reply;break;
                }
            }else if(c.invitation>0){
                plan=c.grappler?"asd":f.unarmed?c.preferred:crowded&&c.shield?"ad":"da";
            }else if(crowded&&c.shield&&o.guard>40&&c.previous!='a'&&random.NextDouble()<.45){
                plan="ad";
            }else if(c.point&&gap>close+18&&c.previous!='d'&&random.NextDouble()<.53){
                plan="da";
            }
            if(plan==null||!c.Available(plan[0])||gap>f.normals.Get(plan[0]).range+9)return;
            if(plan[0]==c.previous&&c.returnFrom!=Response.Jam&&c.invitation==0)return;
            c.route=plan;
        }
        char ChooseStrike(Combatant p,Combatant o,Corner c,float gap,bool open,bool counter){
            var f=p.fighter;
            if(c.comboIndex>=c.route.Length){
                c.ResetRoute();
                PlanReply(p,o,c,gap,counter);
                double chain=(c.quick?.62:c.heavy?.27:.43)+(open?.13:0)-c.fatigue*.37;
                if(c.route.Length==0&&random.NextDouble()<chain){
                    string route=counter?c.reply:c.preferred;
                    if(!counter&&random.NextDouble()<(f.unarmed?.17:.32))
                        route=f.combos[random.Next(f.combos.Length)].keys;
                    if(gap<=f.normals.Get(route[0]).range+13)c.route=route;
                }
            }
            if(c.route.Length>0){
                char planned=c.route[c.comboIndex];
                if(c.Available(planned)&&gap<=f.normals.Get(planned).range+11){
                    if(c.comboIndex==0)c.sequence=Intent(p,c,planned,counter);
                    c.comboIndex++;return planned;
                }
                c.ResetRoute();
            }
            double best=double.NegativeInfinity;
            char key='a';
            foreach(char k in "asd"){
                if(!c.Available(k))continue;
                var m=f.normals.Get(k);
                bool kick=k=='s'&&(f.moves[1]=="Kick"||f.moves[1]=="Boot");
                double value=(gap<=m.range+9?0:-36)+m.damage*(open?.78:.40)
                    -m.hit*(c.fatigue*.56+.16+(o.attack!=null&&!open?.39:0))
                    +random.NextDouble()*7+(m.type=="blunt"?o.armor*o.fighter.stats.armor*.00028:0);
                if(k==c.previous)value-=c.point&&gap>180?2:6.5;
                if(k==Side(o).previous&&gap<162)value-=2;
                if(k==(counter?c.reply:c.preferred)[0])value+=2.35;
                if(k=='d'&&!f.unarmed)value+=c.point&&gap>163?5:gap<132&&c.point?-5:2.5;
                if(k=='a'&&(c.shield||c.grappler)&&gap<154)value+=2;
                if(kick&&!f.unarmed)value-=gap<136&&o.fighter.stats.legs<55?1:3.5;
                if(value>best){best=value;key=k;}
            }
            return key;
        }
        void AdvanceExchange(Combatant p,Combatant o,Corner c,float gap){
            var a=p.attack;
            var f=p.fighter;
            a.age++;
            if(!a.ranged&&a.age<=a.hit){
                // Drive from the rear leg, then settle before contact. Short
                // checks close further than a long thrust. Yield if crowded.
                float step=(float)Math.Sin(Math.PI*a.age/a.hit);
                float target=Math.Max(112,a.range*(c.grappler?.74f:a.line>=0&&c.point?.85f:.78f));
                float drive=a.dashed||a.line==2?1.16f:a.key=='d'?.92f:.73f;
                float t=a.age/(float)a.hit;
                // Distinct approach curves. The hilt loads over the rear
                // foot on a draw. A point waits until the hand has left.
                switch(a.passage){
                    case Passage.LongPoint:
                        target=Math.Max(127,a.range*.86f);drive*=.55f+1.02f*t;break;
                    case Passage.DrawCut:
                        if(t<.29f&&a.Chain==1){
                            p.x-=p.direction*step*f.speed*.54f/Units;
                            step=0;
                        }
                        drive*=1.23f;break;
                    case Passage.ShieldPress:
                    case Passage.Clinch:
                        target=a.passage==Passage.Clinch?109:118;
                        drive*=1.52f-.57f*t;break;
                    case Passage.StopHit:
                        drive*=1.48f-.64f*t;break;
                    case Passage.Rush:
                        drive*=1.25f;target=Math.Max(112,target-8);break;
                }
                if(a.technique!=null){
                    target=Math.Min(target,Math.Max(107,a.range-5));
                    if(a.step<0&&t<.36f){
                        p.x-=p.direction*step*f.speed*.42f/Units;
                        step=0;
                    }
                    drive*=1-.34f*p.mobilityLoss;
                }
                p.x+=p.direction*step*Clamp(gap-target,-f.speed*.34f,f.speed*drive)/Units;
            }
            if(!a.ranged&&a.age>a.hit+2){
                // Recover over the supporting foot. A miss carries a little
                // forward, a caught blade recoils, a live combination follows.
                int tick=a.age-a.hit-2;
                if(tick==1){
                    bool press=a.connected&&(FreeFloor?c.initiative>0:c.comboIndex<c.route.Length);
                    c.releaseStep=f.speed*(a.struck<0?.29f:!a.connected?-.53f:press?.56f:
                        c.fade||c.point||gap<137?-.52f:c.push||a.dashed?.46f:-.33f);
                    if(a.connected&&!press){
                        if(a.passage==Passage.StopHit||a.passage==Passage.DrawCut){
                            c.releaseStep=-f.speed*.72f;
                            c.circle=-c.circle;c.drift=32;
                        }else if(a.passage==Passage.ShieldPress||a.passage==Passage.Clinch)
                            c.releaseStep=f.speed*.39f;
                    }
                }
                float arc=(float)Math.Sin(Math.PI*tick/(a.total-a.hit-2));
                float room=Clamp((gap-109)*.12f,0,1);
                p.x+=p.direction*arc*c.releaseStep*(c.releaseStep>0?room:1)/Units;
            }
            bool series=a.connected&&c.series!=null&&c.comboIndex<c.route.Length&&c.fatigue<.82f&&!p.disarmed;
            bool flow=FreeFloor&&a.connected&&!a.ranged&&c.initiative>0&&
                c.fatigue<.72f&&o.stun>0&&!o.Down&&gap<c.reach+10;
            int release=flow?Math.Max(5,Round(a.move.recovery*(c.quick?.52:.69))):Math.Max(4,a.move.recovery/2);
            if(a.age<a.total&&(!(series||flow)||a.age<a.hit+release))return;
            p.attack=null;
            bool follow=FreeFloor
                ? a.connected&&c.initiative>0&&!a.ranged&&!o.Down&&gap<=c.reach+13&&c.fatigue<.76f&&
                    (o.stun>0||p.purchase>0||o.guard<30||c.push||flow||Math.Abs(Side(o).turnLag)>4)
                : a.connected&&c.comboIndex<c.route.Length&&(series||c.Available(c.route[c.comboIndex]))&&gap<=c.reach+24&&c.fatigue<.89f;
            if(follow){
                c.wait=FreeFloor?0:c.quick?1:2+random.Next(4);
                return;
            }
            c.ResetRoute();
            int recovery=Round(((c.push?13:c.holding?23:18)+random.Next(19)+22*c.fatigue)/c.pace);
            if(FreeFloor&&a.connected&&!o.Down&&c.fatigue<.65f)
                recovery=Round(recovery*(c.quick?.54:c.push?.57:.65));
            c.wait=Math.Max(c.wait,recovery);
            if(FreeFloor&&deferContact&&!a.ranged)
                c.missedTraces=a.connected?0:Math.Min(3,c.missedTraces+1);
            bool breakAway=!a.connected||c.fatigue>.54f||c.fade&&random.NextDouble()<.63
                ||c.point&&gap<c.measure-17||a.finisher!=null;
            if(breakAway&&o.hp>0){
                c.retreat=(c.fade?22:13)+random.Next(12);
                // A failed physical trace already requested a closer line. Respect
                // that cue inside nominal reach too, but never rush a live attack.
                if(FreeFloor&&!a.connected&&c.fatigue<.54f&&!o.Down&&(o.attack==null||deferContact&&o.attack.age>o.attack.hit+2)&&
                   (gap>c.measure||deferContact&&c.closeNext)){
                    // A clean miss outside measure needs a fresh entry, not another long retreat.
                    c.regather=deferContact?40:30;
                    c.retreat=Math.Min(c.retreat,2);
                    c.wait=Math.Min(c.wait,deferContact?6:8);
                    c.closeNext=true;
                }
                // Three consecutive misses call for a measured re-entry.
                // Keep the guard, injury, stamina and contact rules intact.
                if(c.missedTraces>=3){
                    c.regather=50;
                    c.wait=Math.Min(6,c.wait);
                    c.retreat=Math.Min(2,c.retreat);
                }
                c.wait=Math.Max(c.wait,c.retreat+4);
                c.drift=4;
            }
        }
        // For simultaneous contacts the pose, armor, attack, guard, fatigue
        // and injury rolls must all be read before either fighter is changed.
        // The common zero/one-contact path has no sorting or heap allocations.
        struct Decision {
            internal Strike impact;
            internal bool guard,parry,evaded,activeEscape,disarm,wound,intercept,armored,far;
            internal GuardKind defense;
            internal int damage;
        }
        Decision[] decisions;
        ContactReport[] reports;
        int pendingReports;
        bool batching;
        static int ContactOrder(Contact a,Contact b){
            int n=a.attacker.fighter.number.CompareTo(b.attacker.fighter.number);
            if(n!=0)return n;
            n=a.attacker.direction.CompareTo(b.attacker.direction);
            if(n!=0)return n;
            // In one actor's volley keep the older projectile ahead of a
            // newer one. This order also fixes assignment of the seeded rolls.
            n=(b.shot?.age??-1).CompareTo(a.shot?.age??-1);
            if(n!=0)return n;
            n=a.attack.key.CompareTo(b.attack.key);
            return n!=0?n:a.beat.CompareTo(b.beat);
        }
        void ResolveContacts(int count,bool film,bool cpu){
            if(count==0)return;
            if(count==1){
                var h=contacts[0];
                if(film)ResolveExchange(h,DecideExchange(h));
                else Impact(h,cpu,DecideImpact(h));
                return;
            }
            if(decisions==null||decisions.Length<count){
                decisions=new Decision[Math.Max(4,count)];
                reports=new ContactReport[decisions.Length];
            }
            for(int i=1;i<count;i++){
                var h=contacts[i];int j=i;
                while(j>0&&ContactOrder(contacts[j-1],h)>0){contacts[j]=contacts[j-1];j--;}
                contacts[j]=h;
            }
            for(int i=0;i<count;i++)decisions[i]=film?DecideExchange(contacts[i]):DecideImpact(contacts[i]);
            pendingReports=0;batching=true;
            for(int i=0;i<count;i++){
                if(film)ResolveExchange(contacts[i],decisions[i]);
                else Impact(contacts[i],cpu,decisions[i]);
            }
            batching=false;
            // Losing a grip or falling during a trade cancels follow-ups,
            // regardless of which attack was committed first.
            if(left.stun>0)CancelFollowup(left,first,film);
            if(right.stun>0)CancelFollowup(right,second,film);
            for(int i=0;i<pendingReports;i++)OnContact?.Invoke(reports[i]);
            Array.Clear(reports,0,pendingReports);
        }
        static void CancelFollowup(Combatant p,Corner c,bool film){
            if(p.guarded)return;
            p.purchase=0;
            if(film){c.counter=0;c.ResetRoute();}
            else {p.hits=p.hitTimer=0;ResetRoute(p);}
        }
        void Publish(ContactReport report){
            if(batching)reports[pendingReports++]=report;
            else OnContact?.Invoke(report);
        }
        Decision DecideExchange(Contact hit){
            var p=hit.attacker;var o=hit.target;var a=hit.attack;
            Corner src=Side(p),def=Side(o);
            if(a.technique!=null&&Evaded(hit,def))return new Decision{evaded=true};
            bool clinch=a.technique!=null&&(a.technique.impact==ImpactKind.Throw||
                a.technique.impact==ImpactKind.Lock||a.technique.impact==ImpactKind.Disarm);
            bool guard=o.blocking&&!a.ranged&&(!deferContact||hit.contactZone==0||hit.contactZone==4||clinch);
            bool parry=guard&&o.guardAge<=6&&o.fighter.stats.skill>=72;
            if(a.technique!=null){
                if(hit.caught){guard=true;parry=false;}
                else if(clinch){
                    guard=guard&&o.LastDefense==GuardKind.Clinch;
                    parry=false;
                }else if(a.technique.weapon&&(o.fighter.unarmed||o.disarmed)&&!def.shield){
                    // A bare forearm cannot annul a committed blade strike.
                    guard=parry=false;
                }
            }
            // A guard on a melee line does not magically stop a projectile.
            bool held=o.blocking;
            o.blocking=guard;
            var impact=Evaluate(hit,a.ranged,parry);
            o.blocking=held;
            bool exposedHands=guard&&!hit.caught&&o.fighter.unarmed&&!p.fighter.unarmed&&a.key=='d'&&!parry;
            int damage=guard?(exposedHands?Math.Max(1,impact.raw/4):0):
                Math.Max(1,Round(impact.damage*(.86-.27*src.fatigue)*(a.ranged?1.30:1)));
#if JADE_HDRP
            if(IsJade&&!guard)damage=JadeDamage(damage);
#endif
            bool disarm=false, wound=false;
            if(!guard&&a.technique!=null)
                damage=Injury(hit,impact,damage,out wound,out disarm);
            return new Decision{impact=impact,damage=damage,guard=guard,parry=parry,wound=wound,disarm=disarm};
        }
        void ResolveExchange(Contact hit,Decision decision){
            var p=hit.attacker;var o=hit.target;var a=hit.attack;
            Corner src=Side(p),def=Side(o);
            if(decision.evaded){def.counter=18;def.wait=def.retreat=0;o.escape=0;return;}
            bool guard=decision.guard,parry=decision.parry,wound=decision.wound,disarm=decision.disarm;
            int damage=decision.damage;var impact=decision.impact;
            if(!guard&&a.technique!=null)ApplyInjury(hit,impact,damage,wound,disarm);
            src.missedTraces=def.missedTraces=0;
            a.connected=!guard;o.hp=Math.Max(0,o.hp-damage);
            o.Wear(impact.zone,impact.wear,true);
            if(wound)o.MarkWound(damage);
            if(guard){
                float cost=impact.raw*(parry?.45f:def.shield?.90f:1.27f);
                o.guard=Math.Max(0,o.guard-cost);
                if(o.guard<8){
                    o.blocking=false;def.defend=def.counter=0;
                    o.initialStun=o.stun=19;
                }else{
                    def.counter=parry?24:15;def.wait=0;def.retreat=0;
                }
                src.wait=parry?24:9;
            }else{
                o.purchase=0;
                if(impact.zone=="LEGS")def.hurtLeg=Clamp(def.hurtLeg+damage*.018f,0,1);
                o.hitFlash=2;def.fatigue=Clamp(def.fatigue+damage*.005f,0,1);
                def.fakeTotal=0;def.counter=0;def.backStep=0;
                def.invitation=def.reactionTime=0;def.returnFrom=Response.None;
                // Interrupt uncommitted windups. Blows already on their final
                // approach can still trade, and a simultaneous contact stands.
                if(o.attack==null||o.attack.age>o.attack.hit||o.attack.age<o.attack.hit-2||damage>=12){
                    // A windup cancelled on its first tick never reached the
                    // renderer. It cannot consume the opening reply.
                    if(FreeFloor&&o.attack!=null&&o.attack.age==0&&def.exchanges>0)def.exchanges--;
                    o.attack=null;def.ResetRoute();
                    int stun=Math.Min(25,6+damage);
                    if(a.technique!=null)stun=Math.Max(stun,disarm?22:
                        a.technique.impact==ImpactKind.Throw?29:Math.Min(19,a.technique.stun-3));
                    // A fresh opponent can roll out of an opening throw.
                    // KnockDown below still controls falls and stand-up time.
                    if(FreeFloor&&def.exchanges==0&&damage<48&&o.clinch==0)
                        stun=Math.Min(stun,7+damage/5);
                    o.initialStun=o.stun=stun;def.defend=0;
                }
                def.retreat=damage>11?16:damage>7&&!def.holding?9:0;p.hits++;
            }
            def.slide=p.direction*(guard?.008f:Math.Min(.042f,damage*.002f));
            if(!guard&&a.technique!=null){
                var move=a.technique;
                // A successful hand purchase limits separation and enables
                // the following belt throw while the fighters remain close.
                if(move.stroke=="grip"&&Math.Abs(p.x-o.x)*Units<=move.range+5){
                    p.purchase=32;p.clinch=50;src.closeNext=true;def.retreat=0;def.slide=0;
                }
                if(move.stroke=="palm"||move.stroke=="ram"||move.stroke=="board"){
                    float mass=Clamp((p.fighter.stats.strength-o.fighter.stats.strength)*.006f+1,.74f,1.20f);
                    def.slide=p.direction*Math.Min(.067f,.00092f*move.push*mass+(a.linkBeat==2?.012f:0));
                    if(move.push>=32)def.retreat=Math.Max(def.retreat,9);
                }
                switch(a.technique.impact){
                    case ImpactKind.Sweep:def.slide=p.direction*.04f;break;
                    case ImpactKind.Throw:
                    case ImpactKind.Lock:
                        def.slide=0;def.retreat=0;src.wait=0;
                        src.counter=Math.Max(src.counter,48);
                        src.closeNext=true;break;
                }
            }
            if(!guard&&KnockDown(o,a,damage)){
                def.ResetRoute();def.slide=0;def.defend=def.retreat=0;
                src.counter=0;src.wait=Math.Max(src.wait,o.stun-10);
            }
            exchangeLength++;
            LastContact=filmTick;LeftStruck=p==left;
            if(OnContact!=null)Publish(new ContactReport{source=p,target=o,damage=damage,absorbed=impact.prevented,
                wear=impact.wear,key=a.key,pose=a.move.pose,chain=a.Chain,ranged=a.ranged,zone=impact.zone,
                blocked=guard,parried=parry,finisher=o.hp<=0,disarmed=disarm,wound=wound,
                technique=a.technique,linkBeat=a.linkBeat,move=a.technique?.name??(a.key=='e'?p.fighter.distance.name:
                a.finisher!=null?a.finisher.name:p.fighter.moves["asd".IndexOf(a.key)])});
        }

        int regenerate,trainingTime;
        public struct ContactReport
        {
            public CombatMove technique;
            public bool wound,disarmed;
            internal bool measured;
            internal float pointX,pointY,pointZ;
            public Combatant source, target;
            public int damage, absorbed, wear, beat, pose, chain, linkBeat;
            public bool ranged, armored;
            public char key;
            public string zone, move;
            public bool blocked, parried, finisher, special;
        }
        public event Action<ContactReport> OnContact;

        struct Contact
        {
            public bool caught;
            public Combatant attacker, target;
            public Attack attack;
            public Projectile shot;
            public int beat,contactZone;
        }

        readonly List<Contact> contacts = new List<Contact>(6);
        readonly Random random;
        sealed class Controller {
            internal InputFrame held;
            internal int read;
            internal bool counter;
            internal char learned;
            internal int seen=-1,pattern;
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
            ResolveContacts(contacts.Count,false,cpu);
            Bounds();
            if (training)
            {
                trainingTime++;
                if (left.clip != 8 && left.shots.Count == 0) left.energy = 100;
                if (regenerate > 0 && --regenerate == 0)
                {
                    right.hp = 100;right.Mend();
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
                int facing=((input.right?1:0)-(input.left?1:0))*p.direction;
                p.evadeRequest=input.dash&&!input.jump&&input.guard&&!input.authoredReplay&&p.guardAge>0
                    ?(facing>0?2:facing<0?3:1):0;
                p.jumpBuffered = input.jump;
                p.bufferedBack = input.dash && !input.authoredReplay && (input.left!=input.right) &&
                    (p.direction==1?input.left:input.right);
                p.mobility = 7;
            }
            if(!input.authoredReplay){
                p.strokes.Read(p,input);
                if(p.disarmed)return; // Distance and meter actions require the original kit.
                if(input.pressCount==0){
                    if(input.e)Queue(p,'e');
                    if(input.q)Queue(p,'f');
                }
                return;
            }
            int axis = input.attackAxis * p.direction;
            if (input.a) Queue(p, 'a', axis > 0 ? 1 : 0);
            if (input.s) Queue(p, 's', axis < 0 ? -1 : 0);
            if (input.d) Queue(p, 'd');
            if (input.e) Queue(p, 'e');
            if (input.f) Queue(p, 'f');
        }

        internal static void Queue(Combatant p, char key, int step = 0)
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
            var command=p.buttons[0].command;
            var closing=p.buttons[0].closing;
            char key = p.buttons[0].key;
            int step = p.buttons[0].step;
            p.buttons.RemoveAt(0);
            if(command!=null){
                BeginCommand(p,command,closing);
                return;
            }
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
            Dec(ref p.feintCooldown);
            Dec(ref p.deflectTime);
            if(p.purchase>0)p.purchase--;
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
            if(p.recoilAge<p.recoilTicks){
                int t=++p.recoilAge;
                p.x+=p.recoil*(float)(Smooth(0,p.recoilTicks,t)-Smooth(0,p.recoilTicks,t-1));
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
                if(--p.stun==0)p.knockdown=ImpactKind.Blunt;
                p.blocking = p.guardLock == 0 && p.guarded && input.guard;
                p.guardAge = p.blocking ? p.guardAge + 1 : 0;
                return;
            }
            p.blocking = p.guarded = false;
            bool tapGuard=input.downPress&&input.guard&&!input.authoredReplay&&p.guardAge==0&&
                p.guardLock==0&&p.y==0&&p.vy==0&&p.buttons.Count==0&&p.dash==0;
            // A second input while guarding is a read. The slip loses to
            // low attacks and grabs. The hand check only answers a grab.
            // Back withdraws the lead leg against lows. None block in recovery.
            if(p.evadeRequest!=0&&p.mobility>0&&p.evadeTicks==0&&p.dash==0&&p.attack==null&&
               p.guardLock==0&&p.parryCooldown==0&&p.feintCooldown==0&&p.dashCooldown==0&&
               p.buttons.Count==0&&p.guard>=20&&p.y==0&&p.vy==0){
                p.handFight=p.evadeRequest==2;p.lowPull=p.evadeRequest==3;p.evadeTicks=15;
                p.guard-=20;p.guardRest=36;p.dashCooldown=38;
                p.counterTime=p.answerTime=p.deflectTime=0;
                p.strokes.Clear();ResetRoute(p);
                p.Show(p.handFight?"HAND CHECK":p.lowPull?"LEG PULL":"SLIP",15);
            }
            if(p.evadeRequest!=0)p.mobility=p.evadeRequest=0;
            if(p.evadeTicks>0){
                p.guardAge=0;p.vx=0;p.mobility=0;
                if(--p.evadeTicks>0)return;
            }
            // Commit beyond the first half of startup. A feint has a real
            // guard cost and cannot be recycled into a free perfect defense.
            if(tapGuard&&p.attack?.technique!=null&&!p.attack.ranged&&p.attack.linkBeat==0&&
                p.attack.age*2<p.attack.hit&&p.feintCooldown==0&&p.guard>=16){
                p.attack=null;p.strokes.Clear();p.guard-=16;p.guardRest=28;
                p.feintCooldown=30;p.deflectTime=0;p.Show("FEINT",16);
            }else if(tapGuard&&p.attack==null&&p.parryCooldown==0&&p.feintCooldown==0&&p.guard>=12)
                p.deflectTime=3;
            if (p.attack != null && AdvanceAttack(p, other.initialX)) return;
            bool grounded = p.y == 0 && p.vy == 0;
            bool guard = input.guard && grounded && p.guardLock == 0 &&
                !(p.buttons.Count>0&&p.buttons[0].command!=null&&p.buttons[0].command.slot>=4);
            if(!guard)p.deflectTime=0;
            // Let a player strike from the second half of a burst instead of
            // waiting for the dash animation to return to its standing pose.
            if(p.dash>0&&p.dash<=f.dash/2&&p.buttons.Count>0&&p.buttons[0].command!=null)
                p.dash=0;
            if (guard && p.dash <= 3) p.dash = 0;
            if (p.dash > 0)
            {
                double t = (f.dash - p.dash + .5) / f.dash;
                float stride=(float)(.46 + .84 * Math.Sin(Math.PI * t));
                p.x += (p.dashBack?-.76f:1f)*p.direction*f.dashSpeed*stride/Units;
                p.dash--;
                if(p.dashBack)p.withdrawTime=13;else p.driveTime=13;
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
                    p.dashBack=p.bufferedBack;
                    p.withdrawTime=p.driveTime=0;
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
            return p.window == 0 || p.buttons.Count == 0 || p.buttons[0].command!=null ? null : Route(p.fighter, p.path + p.buttons[0].key);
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
            if (!a.connected && !a.ranged && a.age == a.LastBeat + 3) p.buttons.RemoveAll(b=>b.command==null||b.closing!=null);
            if (a.ranged && a.path.Length > 0 && a.age == a.hit + 8 && p.window == 0) p.buttons.RemoveAll(b=>b.command==null||b.closing!=null);
            if(a.technique!=null&&a.connected&&a.sequence<3&&p.buttons.Count>0&&p.buttons[0].command!=null){
                var next=p.buttons[0].command;
                // Shorter transfer when changing limb or line. Heavy swings
                // have to settle. Misses, blocks and the fourth hit recover fully.
                int settle=a.move.recovery/3;
                if(!next.ranged&&!a.ranged&&(a.line!=next.line||a.technique.lower!=next.lower))
                    settle=Math.Min(settle,a.technique.damage>=14?4:2);
                if(a.age>=a.hit+Math.Max(2,settle)){StartAttack(p,null);return true;}
            }
            if (a.special != null && !f.ranged)
            {
                float speed = a.age > a.hit ? 6 : a.special.close * (float)(.48 + .7 * Math.Sin(Math.PI * a.age / a.hit));
                if (f.trait == "leap" && a.age == 4 && p.y == 0) p.vy = p.jumpSpeed = 7;
                if (a.age <= a.LastBeat) CloseGap(p, enemyX, f.trait == "reach" ? 164 : 133, speed);
                if (a.age > a.hit) p.armored = false;
            }
            // Displace the actual fighter. The pull can be caught at the wall
            // and the check can be interrupted during its longer startup.
            if (a.step != 0 && a.linkBeat==0 && a.age <= a.hit)
            {
                if (a.step < 0 && a.age <= 5)
                    p.x -= p.direction * (float)(32 * (Smooth(0, 5, a.age) - Smooth(0, 5, a.age - 1))) / Units;
                else
                {
                    int start = a.step > 0 ? 0 : 5;
                    float distance = a.step > 0 ? 51 : 38;
                    float speed = distance * (float)(Smooth(start, a.hit, a.age) - Smooth(start, a.hit, a.age - 1));
                    int end=a.step>0?120:130;
                    if(a.technique!=null&&!a.ranged)end=Math.Min(end,Math.Max(107,a.range-4));
                    CloseGap(p,enemyX,end,speed);
                }
            }
            if(a.linkBeat>0&&a.age<=a.hit){
                // Close with the opponent over the actual windup. The
                // follow-through never extends a weapon or a hit volume.
                float arc=(float)(Smooth(0,a.hit,a.age)-Smooth(0,a.hit,a.age-1));
                float stride=(a.linkBeat==1?62:54)+4*a.step;
                CloseGap(p,enemyX,Math.Max(107,a.range-5),Math.Min(9f,arc*stride));
            }
            if (a.Chain > 1 && a.age <= a.hit) CloseGap(p, enemyX, 128, f.trait == "flow" ? 17 : 14);
            if (a.key == 'e' && f.unarmed && a.age <= a.hit)
                CloseGap(p, enemyX, 117, 9f * (float)Math.Sin(Math.PI * a.age / a.hit));
            if (a.key == 'd' && a.linkBeat==0 && a.age < a.hit && !f.ranged) CloseGap(p, enemyX, 136, f.approach);
            if(a.technique!=null&&a.linkBeat==0&&a.step==0&&!a.ranged&&a.age<a.hit){
                // A planted foot accelerates then brakes, with the same total
                // travel as the original constant-speed approach.
                double fraction=Smooth(0,a.hit-1,a.age)-Smooth(0,a.hit-1,a.age-1);
                CloseGap(p,enemyX,Math.Max(107,a.range-11),f.approach*.65f*(a.hit-1)*(float)fraction);
            }
            Combo link = NextLink(p);
            if (link != null && a.connected && a.age >= a.hit + 3)
            {
                StartAttack(p, link);
                return true;
            }
            int exitFrame=a.technique!=null&&!a.ranged&&a.linkBeat<2?a.hit+Math.Max(4,a.move.recovery/3):a.total-3;
            bool footwork = p.mobility > 0 && a.connected && a.finisher == null && a.special == null &&
                a.age >= exitFrame && p.y == 0 && p.vy == 0 && (p.jumpBuffered || p.dashCooldown == 0);
            if (a.age < a.total && !footwork) return true;
            p.attack = null;
            p.armored = false;
            return false;
        }

        // Shot height is measured from a 550-unit ground line in the authored
        // hit profiles. World-space height is always positive above the ground.
        static void Launch(Combatant p, Attack a, int beat, Combatant target)
        {
            Fighter f = p.fighter;
            bool secondary = a.key == 'e';
            string kind = secondary ? f.distance.kind : f.id == 2 ? "bullet" : "arrow";
            int height = !secondary ? 393 : kind == "bullet" ? 354 : kind == "arrow" ? 344 : 323;
            float y = p.y + (550 - height) / Units;
            int aim=a.line==1?304:a.line==3?438:a.line==2?369:354;
            p.shots.Add(new Projectile {
                attack = a, beat = beat, kind = kind, direction = p.direction,
                x = p.x + p.direction * 72 / Units, distance = 72, y = y, startY = y,
                aimY=target.y+(550-aim)/Units,aimDistance=Math.Max(87,Math.Abs(p.x-target.x)*Units-22),
                angle = p.direction == 1 ? 0 : (float)Math.PI,
                speed = secondary ? f.distance.speed : f.id == 2 ? 39 : f.id == 4 ? 29 : 33,
                arc = secondary ? f.distance.arc : 0
            });
            if (secondary) p.rangeCooldown = f.distance.cooldown;
        }

        static float Height(Projectile z, int travel)
        {
            if(z.attack.technique!=null){
                float approach=Clamp((travel-72)/(z.aimDistance-72),0,1.17f);
                return z.startY+approach*(z.aimY-z.startY)+z.arc*approach*(1-approach)/Units;
            }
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

        static bool InReach(Combatant p,Combatant o,Attack a,int age,bool posed){
            // In film this is only a broad phase. A protruding forearm or
            // shield may enter the path before the roots do. The actual sweep
            // must still touch within 5 mm. Arcade keeps its authored reach.
            float reach=a.range+.0001f+(posed?21:0);
            float end=Math.Abs(o.x-p.x)*Units;
            if(end>reach&&(age==0||Math.Abs(o.initialX-p.initialX)*Units>reach))return false;
            return Math.Abs(o.y-p.y)*Units<(a.technique!=null&&a.line==3?43:102);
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
                        if (age == 0) { Launch(p, a, i, o); a.struck = i; }
                    }
                    else if (!o.Down&&age <= (a.key == 'a' ? 1 : 2) && InReach(p,o,a,age,deferContact&&a.technique!=null))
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
                float startX=z.x,startY=z.y;
                z.distance = Math.Min(z.attack.range, z.distance + z.speed);
                z.x += dx;
                float y = Height(z, z.distance);
                if (z.arc != 0) z.angle = (float)Math.Atan2(y - z.y, dx);
                z.y = y;
                // The live F5 pass sweeps every step, including the last one.
                // Let the dressed target leave the line or intercept early.
                bool hit = !deferContact&&!o.Down&&Math.Abs(o.x - z.x) * Units < 42 && Intersects(z, z.y, o.y);
                // Catch a high-speed pass through both edges of the target
                // between two ticks. Film performs its own full 3D sweep.
                if(!hit&&!deferContact&&!o.Down){
                    float from=(startX-o.initialX)*z.direction,to=(z.x-o.x)*z.direction;
                    if(from<=-42/Units&&to>=42/Units){
                        float t=-from/(to-from);
                        hit=Intersects(z,startY+(z.y-startY)*t,o.y);
                        if(hit){z.y=startY+(z.y-startY)*t;z.x=startX+dx*t;}
                    }
                }
                if (deferContact || hit)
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
            // Both modes use the command's intended target unless the contact solver resolves a closer part.
            if(a.line>=0){high=a.line==1;low=a.line==3;}
            if(hit.contactZone!=0){high=hit.contactZone==1;low=hit.contactZone==3;}
            float y = hit.shot != null ? 550 - (hit.shot.y - o.y) * Units :
                (high ? 299 : low ? 447 : key == 'a' ? 359 : 376) - (p.y - o.y) * Units;
            bool head=hit.contactZone==0?y<328:hit.contactZone==1;
            bool legs=hit.contactZone==0?y>420:hit.contactZone==3;
            bool arms=hit.contactZone==4;
            string region=head?"HEAD":legs?"LEGS":arms?"ARMS":"TORSO";
            float condition=a.technique==null?o.armor:o.Condition(region);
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
            if(a.sequence>=2&&a.linkBeat==0)factor*=a.sequence==2?.88:.73;
            if(a.linkBeat==2)factor+=a.technique.impact==ImpactKind.Throw?.13:a.technique.lower?.08:.06;
            int raw = Math.Max(1, Round(power * factor * falloff) + rhythm);
            double coverage = (head ? def.head : legs ? def.legs : arms ? Math.Min(def.torso,def.legs) : def.torso) * .01;
            double stop = cut ? .465 : blunt ? .255 : shot ? .159 : .358;
            if (target == 2 && !head && !legs && shot) stop = .54;
            if (target == 2 && !shot) stop *= .69;
            if (target == 3 || target == 5 || target == 8) stop += cut ? .064 : blunt ? -.067 : -.036;
            if ((target == 10 || target == 12 || target == 15) && blunt) stop += .08;
            if (id == 6 && key == 'e') stop *= .55;
            double aim = (att.skill - 80) * (blunt ? .0007 : .0022);
            double absorption = Math.Max(.08, Math.Min(.54, stop - aim)) * def.armor * .01 * coverage * condition * .01;
            int prevented = Round(raw * absorption);
            int chip = o.fighter.trait == "wall" || parry ? 0 : Math.Min(Math.Max(0, (int)o.hp - 1), (int)Math.Ceiling(raw * .1));
            double stress = blunt ? 1.64 : shot ? 1.51 : cut ? 1.17 : 1.01;
            return new Strike {
                raw = raw, prevented = prevented, zone = region,
                damage = o.blocking ? chip : Math.Max(1, Round((raw - prevented) * (o.armored ? .4 : 1))),
                wear = o.blocking ? 0 : Math.Min((int)condition, Round((power * stress + 1) * coverage * (1.19 - def.armor * .0036)))
            };
        }

        static bool KnockDown(Combatant p,Attack attack,int damage){
            if(attack.technique==null||damage<=0||p.hp<=0||p.y>0)return false;
            var m=attack.technique;
            var kind=m.impact;
            // A pull or drag can be an entry into a longer chain. A committed
            // standalone projection has its own landing even without a combo.
            bool projection=attack.linkBeat==0&&kind==ImpactKind.Throw&&m.slot>=4&&
                (m.slot<40||m.slot>=52)&&m.stroke!="drag";
            if(attack.linkBeat!=2&&!projection)return false;
            if(kind!=ImpactKind.Throw&&kind!=ImpactKind.Sweep)return false;
            Halt(p,kind==ImpactKind.Throw?58:48);
            p.knockdown=kind;
            return true;
        }

        static void Halt(Combatant p, int stun)
        {
            p.knockdown=ImpactKind.Blunt;p.purchase=0;
            p.stun = p.initialStun = stun;
            p.recoilTicks=p.recoilAge=0;
            p.evadeRequest=p.evadeTicks=0;
            p.retreat = p.dash = p.mobility = p.deflectTime = 0;
            p.vx = 0;
            p.attack = null;
            p.armored = p.guarded = p.blocking = false;
            p.strokes.Clear();
            p.buttons.Clear();
            p.hits = p.hitTimer = p.streak = p.messageTicks = p.counterTime = p.answerTime = p.driveTime = p.withdrawTime = 0;
            ResetRoute(p);
        }

        Decision DecideImpact(Contact hit)
        {
            Combatant p = hit.attacker, o = hit.target;
            Attack a = hit.attack;
            int beat = hit.beat;
            bool special = a.special != null;
            bool end = a.finisher != null || (special && beat == a.Count - 1);
            if(o.evadeTicks>=8&&o.evadeTicks<=13&&!special&&!end&&!a.ranged&&a.technique!=null){
                var type=a.technique.impact;
                bool grab=type==ImpactKind.Throw||type==ImpactKind.Lock;
                // Lower describes which limb animates, not the height of the
                // target. A kick to the head must still be slipped upstairs.
                bool low=a.line==3||type==ImpactKind.Sweep;
                if(o.handFight?grab:!grab&&type!=ImpactKind.Disarm&&(o.lowPull==low))
                    return new Decision{evaded=true,activeEscape=true};
            }
            var reply=o.attack?.technique;
            bool answer=reply!=null&&o.guard>=10&&o.stun==0&&o.attack.age>=2&&
                o.attack.age<=Math.Min(o.attack.hit-1,8)&&o.parryCooldown==0;
            var defense=answer?reply.defense:GuardKind.None;
            if(defense==GuardKind.Slip&&(a.line==2||a.ranged)&&!special){
                return new Decision{evaded=true};
            }
            bool intercept=answer&&(!a.ranged&&(defense==GuardKind.Parry||defense==GuardKind.Block||
                defense==GuardKind.Check&&a.line==3||defense==GuardKind.Clinch&&a.technique!=null&&!a.technique.weapon)
                ||defense==GuardKind.Shield&&a.move.type!="shot"&&a.line!=3);
            bool guard = o.blocking||intercept;
            bool parry = guard && o.fighter.trait == "parry" && o.guardAge <= (o.fighter.id == 1 ? 6 : 4) && o.parryCooldown == 0;
            bool far = a.ranged && Math.Abs(o.x - a.origin) * Units > 300;
            if(intercept)parry=defense==GuardKind.Parry;
            // A fresh block on contact beats a normal action. Holding guard
            // does not repeat it. Specials, projectiles and grabs stay dangerous.
            if(o.blocking&&o.deflectTime>0&&o.parryCooldown==0&&!a.ranged&&!special&&
                a.technique?.impact!=ImpactKind.Throw&&a.technique?.impact!=ImpactKind.Lock)
                parry=true;
            bool held=o.blocking;
            o.blocking=guard;
            Strike result = Evaluate(hit, far, parry);
            o.blocking=held;
            return new Decision{impact=result,far=far,guard=guard,intercept=intercept,parry=parry,
                defense=defense,armored=o.armored};
        }
        void Impact(Contact hit,bool cpu,Decision decision){
            Combatant p=hit.attacker,o=hit.target;
            if(decision.activeEscape){
                // The evaded attack must recover as a miss. Reward the
                // read with a short punish window, without free damage.
                if(o.stun==0&&o.evadeTicks>0){
                    o.evadeTicks=4;o.counterTime=17;o.answerTime=17;
                    o.parryCooldown=30;o.Show(o.handFight?"GRIP BREAK":o.lowPull?"LOW COUNTER":"SLIP COUNTER",19);
                }
                return;
            }
            if(decision.evaded){o.parryCooldown=38;o.Show("SIDESTEP",20);return;}
            Attack a=hit.attack;int beat=hit.beat;
            bool special=a.special!=null,end=a.finisher!=null||(special&&beat==a.Count-1);
            bool far=decision.far,guard=decision.guard,parry=decision.parry,intercept=decision.intercept;
            var result=decision.impact;var defense=decision.defense;
            o.Wear(result.zone,result.wear,a.technique!=null);
            bool armored=decision.armored;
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
                if(result.wear>0&&o.Condition(result.zone)==0)o.Show(result.zone+" ARMOR BROKEN",37);
                int push = end ? (special ? a.special.knock : a.finisher.push) : special ? 7 : a.move.push + (a.step > 0 ? 13 : 0);
                if(a.technique!=null&&!a.ranged&&o.hp>result.damage){
                    // Spread displacement over the reaction instead of moving
                    // the opponent up to half a metre on the hit frame.
                    var m=a.technique;
                    bool grip=m.stroke=="grip"||m.impact==ImpactKind.Lock;
                    float inertia=Clamp(1+(p.fighter.stats.strength-o.fighter.stats.strength)*.004f,.82f,1.14f);
                    // A short middle beat turns the target for the finish
                    // instead of launching the pair out of trapping range.
                    bool chaining=a.linkBeat==0&&m.slot<3&&p.attack==a&&p.buttons.Count>0&&
                        p.buttons[0].command?.slot/4==10+m.slot;
                    float carry=a.linkBeat==1?.66f:chaining?.76f:1;
                    o.recoil=p.direction*(grip?Math.Min(6,push):push*inertia*carry)/Units;
                    o.recoilAge=0;
                    o.recoilTicks=Math.Min(o.stun,grip?5:m.impact==ImpactKind.Throw?11:
                        m.impact==ImpactKind.Sweep?8:Math.Min(10,4+push/9));
                }else o.x += p.direction * (far && !special ? Round(push * .48) : push) / Units;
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
                if (p.attack == a) { p.buttons.Clear(); p.strokes.Clear(); }
                if(intercept){
                    o.parryCooldown=parry?70:32;
                    o.guard=Math.Max(0,o.guard-result.raw*.67f);
                    o.Show(defense.ToString().ToUpperInvariant(),22);
                    if(parry&&!a.ranged)Halt(p,12);
                }
                else if (guard) Block(p, o, a, result.raw, parry, far, cpu);
                else { o.armored = false; o.Show("ARMORED", 23); }
            }
            o.hp = Math.Max(0, o.hp - result.damage);
            if(a.connected){
                if(a.technique?.stroke=="grip")p.purchase=32;
                KnockDown(o,a,result.damage);
            }
            bool openWound=a.connected&&result.damage>result.prevented&&
                (a.technique!=null?(a.technique.impact==ImpactKind.Cut||a.technique.impact==ImpactKind.Thrust||a.technique.impact==ImpactKind.Shot):
                    a.move.type=="cut"||a.move.type=="pierce"||a.move.type=="shot");
            if(openWound)o.MarkWound(result.damage);
            if(training && o==right)regenerate=80;
            if(OnContact!=null)Publish(new ContactReport {
                technique=a.technique,linkBeat=a.linkBeat,
                source=p, target=o, damage=result.damage, absorbed=result.prevented, wear=result.wear,
                key=a.key, pose=special?a.special.poses[beat]:a.finisher!=null?a.finisher.pose:a.move.pose,
                chain=Math.Max(a.Chain,a.linkBeat+1), ranged=a.ranged, armored=armored,
                zone=result.zone, wound=openWound, blocked=guard, parried=parry, beat=beat, special=special, finisher=end||a.linkBeat==2,
                move=a.technique?.name??(a.step>0?"DRIVING CHECK":a.step<0?"PULL COUNTER":special?p.fighter.specialName:a.finisher!=null?a.finisher.name:a.key=='e'?p.fighter.distance.name:
                    p.fighter.moves[a.key=='a'?0:a.key=='s'?1:2])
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
            if(a.technique!=null&&!far){
                o.recoil=p.direction*(parry?2:7)/Units;
                o.recoilAge=0;o.recoilTicks=parry?2:5;
            }else o.x += p.direction * (far ? 2 : 7) / Units;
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
            if(rival.Down&&rival.stun>9)return default;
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
                        var choice=SelectTechnique(p,rival,gap,false,false,false);
                        if(choice!=null&&choice.slot<3&&gap<=choice.range&&!p.disarmed){
                            // Vary the exit, checking it against the opponent's actual equipment.
                            var route=CombatBook.Page(f,choice.slot,random.Next(16));
                            if(LegalLink(p,rival,route.second)&&LegalLink(p,rival,route.last))
                                QueueSeries(p,route);
                            else QueueCommand(p,choice);
                        }else if(choice!=null)QueueCommand(p,choice);
                        else brain.held.left=true;
                    }
                    else brain.held.right = true;
                }
            }
            // React to visible telegraphs and travelling shots, never future input.
            if (idle && brain.read == 0 && p.buttons.Count == 0 && p.guard > 20)
            {
                Attack a = rival.attack;
                // Only react after a readable start. A fast check can beat the
                // read. Repeating the same line makes a late guard more likely.
                if(a?.technique!=null&&!a.ranged&&a.age==Math.Max(6,12-f.stats.skill/18)&&
                    a.age<a.hit&&gap<a.range+(a.step>0?40:12)){
                    brain.pattern=brain.seen==a.line?Math.Min(3,brain.pattern+1):0;
                    brain.seen=a.line;
                    double chance=Math.Min(.8,.16+cpu.guard*.47+.15*brain.pattern);
                    if(random.NextDouble()<chance)brain.read=Math.Min(14,a.hit-a.age+3);
                }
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
            if (brain.read > 0) {
                brain.read--;
                if(brain.read==0&&p.answerTime>0&&p.guardLock==0)brain.counter=true;
                return new InputFrame { guard = true };
            }
            if (brain.counter && p.stun == 0)
            {
                brain.counter = false;
                var counter=SelectTechnique(p,rival,gap,true,false,false);
                if(counter!=null)QueueCommand(p,counter);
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
            if(p.Down){p.clip=11;p.phase=p.FallPhase;return;}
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
