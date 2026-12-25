using System;
#if !JADE_LOGIC
using UnityEngine;
#endif

namespace Gladiators
{
    public sealed partial class Duel
    {
        // Timing in 60 Hz ticks. Each cue is an attempt, never a baked hit.
        // Sign is the performer (+ Viking, - Samurai). 1..4 are weapon
        // lines, 5 is a shield/check, 6 a boot/kick. The defender reads
        // the approaching strike before deciding whether to take this offer.
        readonly struct Cue
        {
            internal readonly int strike, wind, delay;
            internal readonly Passage path;
            internal readonly Response defense;
            internal Cue(int strike,int wind,int delay,Passage path,Response defense){
                this.strike=strike;this.wind=wind;this.delay=delay;
                this.path=path;this.defense=defense;
            }
        }
        sealed class Score
        {
            internal readonly string name;
            internal readonly int side, gather, exit, bait;
            internal readonly Cue[] cues;
            internal Score(string name,int side,int gather,int exit,int bait,params Cue[] cues){
                this.name=name;this.side=side;this.gather=gather;this.exit=exit;
                this.bait=bait;this.cues=cues;
            }
        }
        static readonly Score[] scores={
            new Score("Rim press / inside return",1,29,34,1,
                new Cue(5,10,0,Passage.ShieldPress,Response.Jam),
                new Cue(2,19,6,Passage.Rush,Response.Beat),
                new Cue(-3,13,1,Passage.StopHit,Response.Catch)),
            new Score("Shoulder feint / low sweep",-1,43,34,1,
                new Cue(4,19,0,Passage.DrawCut,Response.Slip),
                new Cue(-2,17,4,Passage.Rush,Response.Catch)),
            new Score("Axe across / elbow check",1,24,40,0,
                new Cue(1,16,0,Passage.Rush,Response.Beat),
                new Cue(-5,9,1,Passage.Clinch,Response.Catch),
                new Cue(-4,15,6,Passage.DrawCut,Response.Pull)),
            new Score("Boot / descending axe",-1,28,29,-1,
                new Cue(6,13,0,Passage.Clinch,Response.Pull),
                new Cue(2,21,7,Passage.Rush,Response.Slip),
                new Cue(-1,14,2,Passage.StopHit,Response.Catch)),
            new Score("Backhand / cut on withdrawal",-1,45,47,0,
                new Cue(3,19,0,Passage.DrawCut,Response.Beat),
                new Cue(-1,16,2,Passage.DrawCut,Response.Pull)),
            new Score("Overhand / bind / shield drive",1,37,31,-1,
                new Cue(2,24,0,Passage.Rush,Response.Beat),
                new Cue(5,9,1,Passage.ShieldPress,Response.Slip),
                new Cue(-3,14,4,Passage.StopHit,Response.Jam)),
            new Score("Wrist cut / shield answer",-1,36,39,1,
                new Cue(-1,13,0,Passage.StopHit,Response.Catch),
                new Cue(5,11,3,Passage.ShieldPress,Response.Pull),
                new Cue(3,16,5,Passage.Combination,Response.Beat)),
            new Score("High guard / passing cut",1,49,46,0,
                new Cue(-2,20,0,Passage.Rush,Response.Catch),
                new Cue(4,17,2,Passage.DrawCut,Response.Slip)),
            new Score("Check / reverse point",-1,26,38,-1,
                new Cue(-5,9,0,Passage.Clinch,Response.Jam),
                new Cue(-3,15,3,Passage.LongPoint,Response.Catch),
                new Cue(1,19,2,Passage.Rush,Response.Pull)),
            new Score("Leg cut / rising return",1,30,32,1,
                new Cue(-4,16,0,Passage.DrawCut,Response.Pull),
                new Cue(-2,16,5,Passage.Combination,Response.Catch),
                new Cue(6,13,4,Passage.StopHit,Response.Slip)),
            new Score("Kick / pursuit / crosscut",1,33,44,0,
                new Cue(-6,12,0,Passage.Clinch,Response.Catch),
                new Cue(3,19,8,Passage.Rush,Response.Slip),
                new Cue(-1,13,1,Passage.DrawCut,Response.Jam)),
            new Score("Point invitation / broken rhythm",-1,46,37,-1,
                new Cue(-3,15,0,Passage.LongPoint,Response.Catch),
                new Cue(2,20,4,Passage.Rush,Response.Beat),
                new Cue(-4,14,3,Passage.StopHit,Response.Pull))
        };
        int used,sequenceAge,stroke,nextCue,duration,retire,orbit,respondAt;
        Attack live;
        Score score;
        Combatant lead;
        internal bool IsJade=>rehearsal&&left.fighter.id==3&&right.fighter.id==1;
        public string JadeBeat=>score?.name??"Measure";
        public int JadeTicks=>filmTick;
        public int JadeNumber{get;private set;}
        public int JadeExchange{get;private set;}
        public int JadeAttacker{get;private set;}=1;
        public float JadePhase=>Clamp(sequenceAge/(float)Math.Max(1,duration),0,1);
        public float JadeAccent=>live==null?0:Clamp(1-Math.Abs(live.age-live.hit)/9f,0,1);
        void ChooseJade(float gap){
            if(used==(1<<scores.Length)-1)used=0;
            int best=0;
            double value=double.NegativeInfinity;
            for(int i=0;i<scores.Length;i++){
                if((used&(1<<i))!=0||i+1==JadeNumber)continue;
                int entry=scores[i].cues[0].strike;
                bool viking=entry>0;
                var src=viking?first:second;
                var def=viking?second:first;
                var p=viking?left:right;
                double bid=random.NextDouble()+.39*(def.fatigue-src.fatigue)
                    +(p.hits<(viking?right:left).hits?.09:0)+(p.hp<34?.10:0)
                    +(p.direction!=JadeAttacker?.19:0)
                    +((gap<164)==(Math.Abs(entry)>4)?.17:0)
                    -(src.lastLine==Math.Abs(entry)-1?.31:0);
                if(bid>value){value=bid;best=i;}
            }
            score=scores[best];used|=1<<best;
            JadeNumber=best+1;JadeExchange++;
            sequenceAge=stroke=retire=0;live=null;
            nextCue=score.gather+random.Next(9);
            duration=nextCue+score.exit;
            foreach(var cue in score.cues)duration+=cue.wind+cue.delay+18;
            orbit=Math.Abs(Axis)>25?-Math.Sign(Axis):score.side;
            first.circle=orbit;second.circle=-orbit;first.drift=second.drift=duration;
            JadeAttacker=Math.Sign(score.cues[0].strike);
            left.jadeScore=right.jadeScore=JadeNumber;
            left.jadeSide=orbit;right.jadeSide=-orbit;
        }
        void CueJade(float gap){
            exchangeLength=0;
            if(score==null||retire>0&&sequenceAge>=duration)ChooseJade(gap);
            sequenceAge++;
            left.jadeExit=right.jadeExit=left.jadeLoad=right.jadeLoad=0;
            if(retire>0){
                float arc=(float)Math.Sin(Math.PI*(sequenceAge-retire)/score.exit);
                left.jadeExit=arc*(JadeAttacker<0?1:.43f);
                right.jadeExit=arc*(JadeAttacker>0?1:.43f);
                return;
            }
            var cue=score.cues[stroke];
            if(live!=null){
                var defender=lead==left?right:left;
                var c=Side(defender);
                if(live.age==respondAt&&defender.stun==0&&defender.guard>8){
                    double read=.65+.005*(defender.fighter.stats.skill-80)-.29*c.fatigue
                        +(stroke==0?.10:0)-Math.Max(0,filmTick-2450)*.00046;
                    if(random.NextDouble()<read){
                        int hold=live.hit-live.age+5;
                        Respond(defender,c,cue.defense,defender.jadeSide,hold);
                        if(cue.defense==Response.Pull||cue.defense==Response.Slip)c.retreat=hold;
                        else c.defend=hold;
                    }
                }
                if(lead.attack==live)return;
                live=null;
                if(++stroke>=score.cues.Length||Side(defender).fatigue>.90f&&random.NextDouble()<.22){
                    retire=sequenceAge;duration=retire+score.exit;
                    first.circle=-orbit;second.circle=orbit;
                    first.drift=second.drift=score.exit;
                    return;
                }
                cue=score.cues[stroke];
                nextCue=sequenceAge+cue.delay+random.Next(4);
            }
            JadeAttacker=Math.Sign(cue.strike);
            lead=JadeAttacker>0?left:right;
            int kind=Math.Abs(cue.strike);
            var src=Side(lead);
            if(sequenceAge<nextCue){
                float prep=Clamp(1-(nextCue-sequenceAge)/23f,0,1);
                lead.jadeLoad=(float)Math.Sin(prep*Math.PI);
                if(stroke==0&&score.bait!=0)src.feint=lead.jadeLoad*score.bait;
                return;
            }
            char key=kind==5?'a':kind==6?'s':'d';
            var m=lead.fighter.normals.Get(key);
            if(lead.stun>0||gap>m.range+11){duration++;return;}
            int wind=cue.wind+Round(src.fatigue*4);
            bool answer=stroke>0&&Math.Sign(score.cues[stroke-1].strike)!=JadeAttacker;
            bool drive=cue.path==Passage.Rush||cue.path==Passage.ShieldPress;
            live=lead.attack=new Attack{
                age=-1,jadeStroke=JadeNumber+12*stroke,key=key,move=m,path=key.ToString(),line=kind<=4?kind-1:-1,
                origin=lead.x,advance=drive?.85f:.36f,riposte=answer,answer=answer,
                dashed=drive,running=drive,withdrawing=cue.path==Passage.DrawCut,
                passage=cue.path,hit=wind,total=wind+m.recovery,range=m.range
            };
            lead.blocking=false;lead.guardAge=0;
            src.exchanges++;src.speed=src.feint=0;
            src.counter=src.defend=src.retreat=0;
            src.fatigue=Clamp(src.fatigue+(drive?.167f:key=='d'?.13f:.104f)/lead.fighter.endurance,0,1);
            respondAt=Math.Max(2,wind-(cue.defense==Response.Pull?10:cue.defense==Response.Slip?8:5+random.Next(4)));
        }
        void JadeStep(Combatant p,Corner c,float gap,float gait){
            if(c.defend>0){
                c.defend--;p.blocking=true;p.guardAge++;
                Footwork(p,c,p.response==Response.Jam&&gap>132?gait*.63f:c.shield?0:-gait*.18f);
                return;
            }
            p.blocking=false;p.guardAge=0;
            if(c.retreat>0){
                c.retreat--;Footwork(p,c,-gait*(p.response==Response.Pull?1.46f:.81f));return;
            }
            // Keep short binds in measure. A broken rhythm and a passing
            // cut disengage much farther, opening a new line on re-entry.
            float leave=JadeNumber==8||JadeNumber==12?324:
                JadeNumber==1||JadeNumber==6?187:score.bait!=0?274:238;
            float goal=retire>0?leave:live!=null?155:Math.Abs(score.cues[stroke].strike)>4?139:176;
            float drive=Clamp((gap-goal)*.053f,-1,1);
            if(retire>0)drive*=p.direction==JadeAttacker?(leave>260?.78f:.28f):1.37f;
            else if(live!=null)drive*=.21f;
            else drive*=p.direction==JadeAttacker?1.33f:.59f;
            Footwork(p,c,gait*drive);
        }
        int JadeDamage(int raw){
            float finish=Clamp((filmTick-1800)/1200f,0,1);
            // Late exhaustion increases the cost of exposing a clean target.
            // A missed or intercepted weapon still inflicts zero damage.
            float precision=lead.fighter.stats.skill*.014f-.24f;
            return Math.Max(1,Round((raw+1)*precision*(.64f+1.98f*finish)));
        }
    }

#if !JADE_LOGIC
    internal sealed partial class FighterView
    {
        // Hand offset in centimetres, wrist pitch and yaw, pelvis dip,
        // shoulder turn and lateral step. Each row describes a complete
        // exchange. The second and third marks are for the actual performer
        // of each answer, not a mirrored copy of their partner's first pose.
        readonly struct Mark
        {
            public readonly Vector3 hand;
            public readonly float pitch,yaw,dip,turn,step;
            public Mark(float x,float y,float z,float pitch,float yaw,float dip,float turn,float step){
                hand=.01f*new Vector3(x,y,z);this.pitch=pitch;this.yaw=yaw;
                this.dip=dip;this.turn=turn;this.step=.01f*step;
            }
        }
        static readonly Mark[,] marks={
            {new Mark(4,-2,-3,-3,8,-4,10,5),new Mark(-3,5,-3,11,-9,-2,-9,-3),new Mark(4,1,4,3,9,-3,7,4)},
            {new Mark(-4,4,-5,14,-11,-5,-9,-6),new Mark(0,6,2,-7,4,-2,5,6),default},
            {new Mark(-4,-2,-7,-7,14,-2,-12,-5),new Mark(4,3,3,0,-6,-5,11,3),new Mark(1,-5,4,-6,-8,-6,7,5)},
            {new Mark(0,0,0,0,0,-2,9,2),new Mark(3,7,0,9,0,-5,-6,6),new Mark(-2,-3,-5,12,10,-3,-8,-4)},
            {new Mark(2,3,5,5,-12,-3,12,7),new Mark(-5,6,-2,-6,8,-1,-7,-4),default},
            {new Mark(-5,2,5,8,-15,-6,7,4),new Mark(0,5,-4,0,8,-4,-12,-6),new Mark(4,-4,2,6,3,-2,4,2)},
            {new Mark(3,4,-2,4,-3,-2,-6,5),new Mark(-3,-5,4,5,3,-5,8,-5),new Mark(0,-6,3,10,-8,-2,11,6)},
            {new Mark(-3,8,3,-11,-8,-3,6,6),new Mark(-4,-2,-5,-7,15,-6,-11,-5),default},
            {new Mark(-4,2,-3,3,-10,-3,9,-3),new Mark(3,-2,2,4,6,-4,-5,5),new Mark(-2,6,-4,8,-5,-5,-12,-6)},
            {new Mark(2,-5,-5,13,6,-6,-11,-6),new Mark(5,-2,4,-9,-4,-1,8,3),new Mark(0,0,0,0,0,-3,11,-3)},
            {new Mark(0,0,0,0,0,-2,-8,3),new Mark(-5,3,6,-8,-11,-4,10,4),new Mark(4,1,-2,3,5,-2,-5,-3)},
            {new Mark(-4,6,2,-4,5,-1,4,-4),new Mark(-2,4,-5,13,8,-4,-8,7),new Mark(-1,3,-3,7,-7,-5,-6,-4)}
        };
        static Mark JadeMark(int index)=>marks[(index-1)%12,(index-1)/12];
        static BladePose JadeChamber(BladePose load,int index){
            var mark=JadeMark(index);
            var angle=Quaternion.AngleAxis(mark.yaw,Vector3.up)*Quaternion.AngleAxis(mark.pitch,Vector3.forward);
            return new BladePose(load.grip+mark.hand,angle*load.line);
        }
        static void JadePartner(Combatant actor,float age,ref PartnerMotion next){
            if(actor.stun>0||actor.hp<=0||actor.y>0)return;
            bool shield=actor.direction>0;
            int side=actor.jadeSide;
            var a=actor.attack;
            if(a==null){
                var entry=JadeMark(actor.jadeScore);
                float load=actor.jadeLoad,leave=actor.jadeExit;
                next.body.Add(load,-2,entry.dip*.52f,side*2,shield?-3:2,entry.turn*.7f,shield?3:6,4);
                next.body.Add(leave,-3,shield?-3:-1,side*3,3,-side*8,2,6,0,side*3);
                next.rear+=new Vector3(-.06f,0,.05f*side)*leave;
                if(shield)next.shield+=new Vector3(.058f,.033f,-.027f)*(load+leave);
                return;
            }
            if(a.jadeStroke==0)return;
            var m=JadeMark(a.jadeStroke);
            // Differential travel of the foot and hip keeps the lead
            // planted through the force transfer. Fade out wrist and torso
            // variations at impact so the paired contact solver owns reach.
            float wind=Ramp(0,a.hit*.38f,age)*Ramp(a.hit-1,a.hit*.43f,age);
            float drop=Ramp(0,a.hit*.42f,age)*Ramp(a.hit+2,a.hit*.75f,age);
            float brace=Ramp(0,a.hit*.63f,age)*Ramp(a.total,a.hit+4,age);
            float outflow=Ramp(a.hit+1,a.hit+6,age)*Ramp(a.total,a.hit+7,age);
            float give=a.struck>=0&&!a.connected?-.56f:a.connected?.63f:1;
            next.body.Add(wind,-3,0,100*m.step*.39f,shield?-3:2,m.turn,m.pitch*.41f,3,0,-m.turn*.38f);
            next.body.Add(drop,0,m.dip,0,0,0,0);
            next.body.Add(outflow,2*give,-2,-m.step*31*give,-3*give,-m.turn*give,3,4);
            if(a.key!='s'){
                next.lead.z+=m.step*brace;
                next.rear.z-=m.step*.45f*wind;
            }
            if(shield&&a.key!='a')next.shield+=new Vector3(.047f,.036f,-.036f)*(wind+.58f*outflow);
        }
    }
#endif
}
