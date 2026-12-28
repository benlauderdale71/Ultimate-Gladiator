using System;
namespace Gladiators {
    // Read changes in direction, never repeated key-down events from holding a key.
    // Horizontal directions face the opponent. A second attack is a follow-up,
    // so the first strike starts immediately even without a prefix.
    internal sealed class StrokeBuffer {
        internal static readonly string[] Motions={"","DR","DL","RD","LD","LR","RL","RR","LL","DD","a","s","d","f"};
        internal static readonly string[] Labels={"","Down > In","Down > Out","In > Down","Out > Down","Out > In","In > Out","In > In","Out > Out","Down > Down","A","S","D","F"};
        internal const string Buttons="asdf";
        char first,last,prior;
        CombatBook.Series continuation;
        int middleTick;
        int firstTick,lastTick,priorTick,time,held;
        internal static string Label(int slot)=> (slot<4?"":Labels[slot/4]+"  +  ")+char.ToUpperInvariant(Buttons[slot%4]);
        const string Upper="ASDF";
        int digits,code,until;
        static readonly string[] codes=MakeCodes();
        static string[] MakeCodes(){
            var result=new string[CombatBook.Count];
            for(int i=0;i<result.Length;i++)
                result[i]=new string(new[]{Upper[i/16],Upper[(i/4)%4],Upper[i%4]});
            return result;
        }
        internal static string Code(int slot)=>codes[slot];
        internal void Clear(){first=last=prior='\0';continuation=null;digits=code=0;}
        // Modifier contacts are read as one technique. Do not commit the
        // first two hits, charge stamina or consume an attack window.
        void Direct(Combatant p,int key){
            if(digits==0)Clear();
            code=code*4+key;digits++;until=time+27;
            if(digits<3){
                p.Show("SHIFT   "+(digits==1?Upper[key]+" _ _":Upper[code/4]+" "+Upper[key]+" _"),27);
                return;
            }
            if(code<CombatBook.Count)Duel.QueueCommand(p,CombatBook.Get(p.fighter,code));
            else p.Show("NO TECHNIQUE",18);
            Clear();
        }
        void Tap(char key){
            continuation=null;
            first=last;firstTick=lastTick;last=key;lastTick=time;
        }
        // One held direction selects a row immediately. A deliberate two-edge
        // motion still takes priority. In/out always follow the current facing.
        internal static int Row(int axis,bool low)=>low?36:axis>0?28:axis<0?8:0;
        internal int heldRow {get;private set;}
        internal void Release(){Clear();held=heldRow=0;}
        // Use exactly the same direction history, timing and hit confirmation for
        // the live key strip and the actual button. Preview never consumes input.
        bool CanClose(Combatant p,int row){
            var active=p.attack;
            return row==0&&continuation!=null&&(time-middleTick<=18||
                active!=null&&active.connected&&p.buttons.Count==0&&active.linkBeat==1&&active.technique==continuation.second);
        }
        int MotionPrefix(){
            if(time-lastTick<=14&&lastTick-firstTick<=15&&first!=0)
                for(int i=1;i<=9;i++)if(Motions[i][0]==first&&Motions[i][1]==last)return i;
            return 0;
        }
        internal int DirectionRow {
            get{int motion=MotionPrefix();return motion!=0?motion*4:heldRow;}
        }
        int Prefix(Combatant p,int row){
            int motion=MotionPrefix();
            if(motion!=0)return motion;
            if(row!=0)return row/4;
            var active=p.attack;
            if(active!=null&&active.connected&&active.technique!=null&&p.buttons.Count==0&&active.technique.slot<4)
                return 10+active.technique.slot;
            return prior!=0&&time-priorTick<=18?10+Buttons.IndexOf(prior):0;
        }
        internal CombatMove Preview(Combatant p,int key){
            if(!p.disarmed&&CanClose(p,heldRow))
                return CombatBook.Branch(p.fighter,continuation.first.slot,continuation.second.slot%4,key).last;
            int slot=Prefix(p,heldRow)*4+key;
            return p.disarmed?CombatBook.Disarmed(p.fighter,slot):CombatBook.Get(p.fighter,slot);
        }
        void Press(Combatant p,int button,int row){
            if(CanClose(p,row)){
                Duel.QueueClosing(p,CombatBook.Branch(p.fighter,continuation.first.slot,continuation.second.slot%4,button));
                Clear();return;
            }
            int prefix=Prefix(p,row);
            var card=CombatBook.Get(p.fighter,prefix*4+button);
            Duel.QueueCommand(p,card);
            Clear();
            if(prefix==0){prior=Buttons[button];priorTick=time;}
            if(!p.disarmed&&prefix>=10&&prefix<=12){
                continuation=CombatBook.Branch(p.fighter,prefix-10,button,0);
                middleTick=time;
            }
        }
        internal void Read(Combatant p,InputFrame input){
            time++;
            if(digits!=0&&time>until)Clear();
            int now=(input.left?1:0)|(input.right?2:0)|(input.guard?4:0);
            int edges=(now&~held)|(input.leftPress?1:0)|(input.rightPress?2:0)|(input.downPress?4:0);
            held=now;
            heldRow=Row(((input.right?1:0)-(input.left?1:0))*p.direction,input.guard);
            if(input.jump||input.dash||input.pressCount==0&&(input.e||input.q))Clear();
            if((edges&4)!=0)Tap('D');
            if((edges&3)==1)Tap(p.direction==1?'L':'R');
            if((edges&3)==2)Tap(p.direction==1?'R':'L');
            if(input.pressCount>0){
                for(int i=0;i<input.pressCount;i++){
                    int button=(input.ordered>>(3*i))&7;
                    if(button<4&&(input.modified&(1<<i))!=0){Direct(p,button);continue;}
                    if(digits!=0)Clear();
                    if(button<4){
                        int sample=(input.directions>>(3*i))&7;
                        int row=sample==0?heldRow:Row((sample&3)-2,(sample&4)!=0);
                        Press(p,button,row);
                    }
                    else{
                        Clear();
                        if(!p.disarmed)Duel.Queue(p,button==4?'e':'f');
                    }
                }
                return;
            }
            if(input.a)Press(p,0,heldRow);
            if(input.s)Press(p,1,heldRow);
            if(input.d)Press(p,2,heldRow);
            if(input.f)Press(p,3,heldRow);
        }
    }

    // An established grip belongs to the pair. Solve a reach during entry,
    // transfer weight only after confirmed contact, then release on the fall.
    internal struct PairWork {
        internal float reach,load,turn,release;
        internal bool trip,hold;
        internal float pullTime,pullDuration;
        internal bool pullReverse;
        internal int pullTake;
        internal string stroke;
        internal bool Active=>reach>.001f||load>.001f;
        static float Ease(float v){
            v=Math.Max(0,Math.Min(1,v));return v*v*(3-2*v);
        }
        internal static PairWork At(Combatant source,Combatant other,float age){
            var a=source.attack;var m=a?.technique;
            if(m==null||a.ranged||source.stun>0||source.hp<=0||source.Down||source.y>.05f||
               other.y>.05f||Math.Abs(source.x-other.x)*110>m.range+22)return default;
            bool projection=m.impact==ImpactKind.Throw;
            bool tie=m.impact==ImpactKind.Lock||m.stroke=="grip";
            bool trip=m.impact==ImpactKind.Sweep&&(m.defense==GuardKind.Clinch||a.linkBeat==2);
            if(!(tie||projection||trip))return default;
            bool chained=a.linkBeat==2&&source.purchase>0;
            float left=age-a.hit;
            float touch=chained?1:Ease((age/a.hit-.17f)/.77f);
            float release=Ease((left-(a.connected?(projection?5:trip?2:7):0))/(a.connected?(tie?9f:projection?10f:7f):4f));
            // On a block, interrupted approach or miss there is no force on the partner.
            float load=(chained?Ease(age/a.hit):a.connected?Ease((left+1)/5f):0)*(1-release);
            float facing=m.yaw<0?-1:1;
            // Sample both partners from the same tick, including any fractional display tick.
            float duration=chained?a.hit+12:projection?15f:trip?9f:16f;
            // Both roles select the same source for the entire exchange.
            // Blend only the weight change from each paired recording.
            int variant=(source.fighter.number+other.fighter.number+m.slot)&3;
            int take;
            if(trip)take=variant<2?4:7;
            else if(projection)take=variant<2?2+variant:variant+3;
            else {
                bool elbow=m.stroke=="grip"||m.stroke=="neck";
                // Separate the first purchase from movement against a set grip.
                // Selection depends on the command, never on fractional playback.
                bool second=(variant&2)!=0;
                take=(second?8:0)+(elbow?2:0)+(variant&1);
            }
            return new PairWork{pullTime=Math.Max(0,Math.Min(1,(chained?age:left)/duration)),
                pullDuration=duration,pullReverse=facing<0,
                pullTake=take,stroke=m.stroke,
                reach=touch*(1-release),load=load,turn=facing*load*(trip?.46f:projection?1:.36f),
                trip=trip,hold=tie,release=release};
        }
    }

    public sealed partial class Duel {
        internal static void QueueCommand(Combatant p,CombatMove m){
            if(p.buttons.Count>=4)return;
            if(p.disarmed)m=CombatBook.Disarmed(p.fighter,m.slot);
            if(m.ranged&&(p.rangeCooldown>0||p.shots.Count!=0)){p.Show("REARMING",18);return;}
            int lifetime=m.slot>=4?Math.Max(42,(p.attack?.total??0)-(p.attack?.age??0)+8):15;
            p.buttons.Add(new Button{command=m,key=StrokeBuffer.Buttons[m.slot%4],life=lifetime+14*p.buttons.Count});
        }
        internal static void QueueClosing(Combatant p,CombatBook.Series line){
            if(p.buttons.Count>=4||p.disarmed)return;
            var m=line.last;
            // Budget the two real start-up and continuation windows. The
            // final stroke is discarded unless both contacts are confirmed.
            int life=line.first.hit+line.second.hit+line.first.recovery+line.second.recovery+8;
            p.buttons.Add(new Button{command=m,key=StrokeBuffer.Buttons[m.slot%4],life=life,closing=line});
        }
        internal static void QueueSeries(Combatant p,CombatBook.Series line){
            if(p.disarmed||p.buttons.Count!=0)return;
            p.strokes.Clear();
            QueueCommand(p,line.first);
            QueueCommand(p,line.second);
            QueueClosing(p,line);
        }
        static char ClipKey(CombatMove m)=>m.ranged?'e':m.lower?'s':m.pose==6?'d':'a';
        internal static Move Parameters(CombatMove m){
            return new Move{pose=m.pose,range=m.range,hit=m.hit,recovery=m.recovery,
                push=m.push,damage=m.damage,stun=m.stun,type=m.impact==ImpactKind.Cut?"cut":
                m.impact==ImpactKind.Thrust?"pierce":m.impact==ImpactKind.Shot?"shot":"blunt"};
        }
        internal static void BeginCommand(Combatant p,CombatMove m,CombatBook.Series closing=null){
            if(p.disarmed)m=CombatBook.Disarmed(p.fighter,m.slot);
            if(m.ranged&&(p.rangeCooldown>0||p.shots.Count>0)){p.Show("REARMING",18);return;}
            bool linked=p.attack!=null&&p.attack.connected;
            if(closing!=null&&(!linked||p.attack.technique!=closing.second||p.attack.linkBeat!=1||p.disarmed))return;
            int beat=closing!=null?2:linked&&m.slot>=40&&m.slot<52&&p.attack.technique?.slot==m.slot/4-10?1:0;
            char key=ClipKey(m);
            var a=new Attack{technique=m,move=Parameters(m),key=key,line=m.line,hit=m.hit,
                range=m.range,total=m.hit+m.recovery,ranged=m.ranged,origin=p.x,
                path="",step=m.step,riposte=p.counterTime>0,answer=p.answerTime>0,
                running=p.vx*p.direction>p.fighter.speed*.58f,dashed=p.driveTime>0,
                withdrawing=m.step<0||p.withdrawTime>0,advance=Clamp(p.vx*p.direction/p.fighter.speed,0,1)};
            a.linkBeat=beat;a.closingRoute=closing;
            if(linked&&!p.attack.ranged&&!m.ranged&&p.attack.technique!=null){
                a.priorClip=p.attack.key;
                a.sequence=Math.Min(4,p.attack.sequence+1);
                // Preserve visual momentum for free strings, without awarding
                // named route finishers or granting extra reach on every hit.
                a.transfer=p.attack.technique;
            }
            if(!linked)p.hits=p.hitTimer=0;
            p.streak=p.LastMove==m.slot?p.streak+1:1;
            for(int i=0;i<p.recent.Length;i++)if(p.recent[i]>0)p.recent[i]--;
            p.recent[m.slot]=4;
            p.LastMove=m.slot;p.entry=key;p.attack=a;
            p.counterTime=p.answerTime=p.driveTime=p.withdrawTime=0;
            p.blocking=p.armored=false;p.vx=0;ResetRoute(p);
            p.Show(beat==2?closing.input+"   "+m.name:m.name,Math.Max(32,a.total));
        }
        // A prescribed arcade route can continue only while the move remains legal.
        // On the open floor the next action is selected again from the full book.
        static bool LegalLink(Combatant p,Combatant o,CombatMove m){
            if(p.disarmed||m.ranged)return false;
            if(m.impact==ImpactKind.Disarm&&(o.fighter.unarmed||o.disarmed))return false;
            return !m.finish||p.clinch>0||o.stun>0||o.hp<=28;
        }
        CombatMove SelectTechnique(Combatant p,Combatant o,float gap,bool counter,bool distance,bool follow){
            CombatMove best=null;
            float score=-1;
            var c=Side(p);
            for(int i=0;i<CombatBook.Count;i++){
                var m=p.disarmed?CombatBook.Disarmed(p.fighter,i):CombatBook.Get(p.fighter,i);
                if(m.ranged!=distance || m.ranged&&(p.rangeCooldown>0||p.shots.Count>0))continue;
                if(gap>m.range+(m.ranged?0:m.step==1?46:20))continue;
                if(m.impact==ImpactKind.Disarm&&(o.fighter.unarmed||o.disarmed||gap>152))continue;
                if(m.finish&&p.clinch<=0&&o.stun<=0&&o.hp>28)continue;
                if(!c.Available(ClipKey(m)) || !distance && m.line==c.lastLine && !m.finish)continue;
                float value=m.weight+2;
                if(!FreeFloor){
                    // Arcade opponents previously ignored their own training.
                    // Read the visible opening. Don't guess a future input.
                    float intent=CombatBook.Training(p.fighter,m,gap,counter,o.attack!=null,
                        p.purchase>0||p.clinch>0,p.hp<26);
                    value*=Clamp(.34f+.66f*intent,.38f,3.2f);
                    if(p.recent[i]>0)value*=.72f;
                    if(o.blocking&&m.push>=25)value*=1.55f;
                    if(o.attack!=null&&o.attack.age>o.attack.LastBeat&&m.hit<o.attack.total-o.attack.age+3)value*=1.65f;
                }
                if(FreeFloor){
                    var opponent=Side(o);
                    value*=CombatBook.Training(p.fighter,m,gap,counter,o.attack!=null,
                        p.purchase>0||p.clinch>0,c.fatigue>.65f||p.hp<26);
                    if(opponent.seenLine==m.line&&opponent.readCount>=2)value*=.54f;
                    // Catch a fighter mid-turn or cut off the side exit.
                    if(Math.Abs(opponent.turnLag)>5)value*=m.hit<=12?1.66f:.88f;
                    if(Math.Abs(opponent.crossSpeed)>.48f){
                        bool intercept=m.side*opponent.crossSpeed*p.direction>0;
                        if(m.impact==ImpactKind.Cut||m.impact==ImpactKind.Sweep)value*=intercept?1.68f:.93f;
                        if(m.impact==ImpactKind.Thrust&&!counter)value*=.76f;
                    }
                    if(o.attack!=null&&o.attack.age>o.attack.hit&&m.hit<o.attack.total-o.attack.age+5)value*=1.48f;
                }
                if(!FreeFloor&&i<3&&c.exchanges>0&&!follow&&!distance&&!p.disarmed){
                    var line=CombatBook.Combination(p.fighter,i);
                    if(LegalLink(p,o,line.second)){
                        bool answer=counter&&(m.defense==GuardKind.Shield||m.defense==GuardKind.Parry||m.defense==GuardKind.Check);
                        bool setup=gap<=m.range+5&&(i==1&&c.grappler||i==0&&c.shield||i==2&&o.mobilityLoss>.1f);
                        value*=answer||setup?3.1f:1.65f;
                    }
                }
                float cover=m.line==1?o.fighter.stats.head:m.line==3?o.fighter.stats.legs:o.fighter.stats.torso;
                // Weigh exposed areas after a panel gives way. The fighter
                // can see damage to equipment but cannot know its exact HP.
                float integrity=o.Condition(m.line==1?"HEAD":m.line==3?"LEGS":"TORSO");
                if(FreeFloor&&o.fighter.stats.armor>68&&m.impact==ImpactKind.Cut&&cover>67&&integrity>=50&&!counter)value*=.67f;
                float exposed=integrity<=0?1:integrity<50?.5f:0;
                value*=(1.16f-.003f*cover*(1-exposed))*(1+.38f*exposed);
                if(c.grappler&&p.purchase>0&&gap<=m.range&&
                    (m.impact==ImpactKind.Throw||m.impact==ImpactKind.Lock))value*=1.55f;
                if(p.LastMove==i)value*=.075f;
                if(p.recent[i]>0)value*=.32f;
                if(counter&&m.defense!=GuardKind.None)value*=1.85f;
                if(m.impact==ImpactKind.Disarm)value*=counter?5f:1.1f;
                if(m.impact==ImpactKind.Lock||m.impact==ImpactKind.Throw)value*=p.clinch>0?3.4f:c.grappler?1.7f:.71f;
                if(m.finish&&p.clinch>0)value*=4.5f;
                if(c.invitation>0&&m.line==c.answerLine)value*=2.1f;
                if(c.comboIndex<c.route.Length&&ClipKey(m)==c.route[c.comboIndex])value*=1.38f;
                if(m.defense==GuardKind.Shield&&o.attack!=null)value*=1.35f;
                if(m.line==3&&o.mobilityLoss>.18f)value*=1.35f;
                if(m.weapon&&o.fighter.unarmed)value*=FreeFloor?1.45f:1.75f;
                if(FreeFloor&&(p.fighter.unarmed||p.disarmed)&&!o.fighter.unarmed&&!o.disarmed){
                    if(m.impact==ImpactKind.Disarm||m.impact==ImpactKind.Lock)value*=2.4f;
                    if(p.fighter.unarmed){
                        // Distinguish a real opportunity to contest the weapon
                        // from an out-of-range attempt while it is still moving.
                        bool opening=o.stun>=6||p.purchase>0||counter&&o.attack!=null&&o.attack.age>o.attack.LastBeat+2;
                        if(m.impact==ImpactKind.Disarm&&gap<=m.range+6)value*=opening?5f:.58f;
                        if(gap>136&&m.range>=gap-2&&m.step>=0)value*=m.hit<=12?3.1f:1.7f;
                        if(!opening&&gap>m.range+6&&m.step<=0)value*=.32f;
                        if(!opening&&gap<139&&m.hit<=9)value*=1.85f;
                    }
                    if(counter&&o.attack!=null&&o.attack.age>o.attack.LastBeat+2){
                        // Prefer a short punish that can arrive before the
                        // visible recovery ends, then maintain hand purchase.
                        int left=o.attack.total-o.attack.age;
                        bool canLand=m.hit<=left+2&&gap<=m.range+(m.step>0?10:3);
                        value*=canLand?2.6f:.64f;
                        if(canLand&&(m.stroke=="grip"||m.impact==ImpactKind.Disarm))value*=1.8f;
                    }
                }
                if(m.lower)value*=1-.6f*p.mobilityLoss;else value*=1-.62f*p.armLoss;
                if(follow||counter||c.fatigue>.51f)value*=Clamp(15f/m.hit,.46f,1.6f);
                if(o.guard<22||o.stun>0)value*=1+m.damage*.035f;
                if(m.step<0&&gap>m.range-5)value*=.41f;
                if(gap>m.range)value*=.37f;
                // Weighted reservoir sampling gives every legal move a chance,
                // including lower-probability counters, without rebuilding lists.
                float rank=(float)Math.Pow(Math.Max(1e-10,random.NextDouble()),1.0/Math.Max(.03,value));
                if(rank>score){best=m;score=rank;}
            }
            return best;
        }

        void ExchangeFromBook(Combatant p,Combatant o,Corner c,float gap,float gait,
            bool shoot,bool entry,bool open,bool counter,bool follow){
            var m=follow&&c.series!=null?c.series.At(c.comboIndex):null;
            if(m!=null&&(counter||!LegalLink(p,o,m)||gap>m.range+12||c.fatigue>.82f)){
                c.ResetRoute();follow=false;m=null;
            }
            // A chosen checking hand, arm post or clinch must actually
            // deliver that specific technique while its window remains open.
            var check=c.intercept;c.intercept=null;
            if(check!=null&&o.attack==c.read&&c.read!=null&&c.read.age<=c.read.hit&&
                counter&&!shoot&&!follow&&gap<=check.range+6&&
                (!p.disarmed||!check.weapon)&&check.hit<=c.read.hit-c.read.age+1)
                m=check;
            if(m==null)m=SelectTechnique(p,o,gap,counter,shoot,follow);
            if(m==null){
                c.closeNext=true;c.ResetRoute();
                Footwork(p,c,gap>119?gait*.87f:0);
                if(gap<=119){c.lastLine=-1;c.repeats=0;}
                return;
            }
            // The first contact buys initiative, never a fixed arcade string.
            // Re-select the next technique from the opponent's actual reaction.
            var key=ClipKey(m);
            bool grab=m.impact==ImpactKind.Lock||m.impact==ImpactKind.Throw||m.impact==ImpactKind.Disarm;
            bool drive=m.step>0||entry||c.speed>gait*.64f;
            var intent=shoot?Passage.None:grab?Passage.Clinch:counter?Passage.StopHit:
                m.defense==GuardKind.Shield?Passage.ShieldPress:entry?Passage.Rush:
                follow?Passage.Combination:m.impact==ImpactKind.Thrust?Passage.LongPoint:
                m.impact==ImpactKind.Cut?Passage.DrawCut:drive?Passage.Rush:Passage.Combination;
            if(!follow){
                c.ResetRoute();
                if(FreeFloor){
                    // The count is an upper bound. Losing the opening cancels it.
                    float capacity=(1-c.fatigue)*p.fighter.endurance;
                    if(!shoot&&capacity>.32f&&(counter||open||grab||c.push||c.quick))
                        c.initiative=capacity>.8f&&(c.quick||c.push)&&open?3:capacity>.58f?2:1;
                }
                else if(m.slot<3&&!shoot&&!p.disarmed&&c.fatigue<.68f&&gap<m.range+10&&
                    LegalLink(p,o,CombatBook.Combination(p.fighter,m.slot).second)){
                    c.series=CombatBook.Combination(p.fighter,m.slot);
                    c.route=c.series.clips;c.sequence=intent;
                }
                else if(!shoot&&c.fatigue<.73f&&(open||grab||random.NextDouble()<(c.quick?.61:.42))){
                    c.route=counter?c.reply:c.preferred;c.sequence=intent;
                }
            }
            int beat=c.series==null?0:c.comboIndex;
            if(FreeFloor){
                if(follow)c.initiative=Math.Max(0,c.initiative-1);
                c.route+=key; // record what happened for pose blending only
            }
            if(c.comboIndex<c.route.Length)c.comboIndex++;
            int load=FreeFloor&&!follow&&!counter?Round((1-c.intent)*(m.ranged?2:1)):0;
            int hit=Math.Max(5,m.hit+load+Round(-3*c.readiness+4*c.fatigue+3*(m.lower?p.mobilityLoss:p.armLoss))-(counter||follow?1:0));
            p.attack=new Attack{move=Parameters(m),technique=m,key=key,passage=intent,line=m.line,linkBeat=beat,
                step=m.step,range=m.range,hit=hit,total=hit+m.recovery+Round(c.fatigue*5),
                path=c.comboIndex==0?"":c.route.Substring(0,c.comboIndex),origin=p.x,
                ranged=m.ranged,riposte=counter,advance=drive?.81f:m.step<0?0:.31f,
                dashed=drive,answer=c.counter>0,withdrawing=m.step<0,running=drive};
            for(int i=0;i<p.recent.Length;i++)if(p.recent[i]>0)p.recent[i]--;
            p.LastMove=m.slot;p.recent[m.slot]=7;
            if(entry)p.rangeCooldown=p.fighter.distance.cooldown;
            c.closeNext=m.weapon&&random.NextDouble()<(c.point?.27:c.push?.74:.48);
            c.counter=c.backStep=c.invitation=0;c.exchanges++;c.wait=0;c.speed=0;
            c.returnFrom=Response.None;
            c.fatigue=Clamp(c.fatigue+(.032f+.0048f*m.damage+(m.lower?.021f:0))/Math.Max(.55f,p.fighter.endurance),0,1);
        }

        bool AnswerThreat(Combatant p,Combatant o,Corner c,float gap,int remaining,int side,bool danger){
            var threat=o.attack;
            if(threat.technique==null)return false;
            float best=0;
            CombatMove reply=null;
            for(int i=0;i<CombatBook.Count;i++){
                var m=p.disarmed?CombatBook.Disarmed(p.fighter,i):CombatBook.Get(p.fighter,i);
                var g=m.defense;
                if(g==GuardKind.None||g==GuardKind.Shield&&!c.shield)continue;
                bool evade=g==GuardKind.Retreat||g==GuardKind.Slip;
                if(threat.ranged&&!evade&&(g!=GuardKind.Shield||threat.technique.impact==ImpactKind.Shot))continue;
                if(danger&&!c.shield&&!evade&&g!=GuardKind.Check&&g!=GuardKind.Clinch)continue;
                if((g==GuardKind.Check||g==GuardKind.Clinch)&&(m.ranged||gap>m.range+6||remaining+1<m.hit||
                    m.finish&&p.clinch==0&&o.stun==0))continue;
                float weight=m.weight*(g==GuardKind.Shield&&threat.line!=3?2.5f:
                    g==GuardKind.Clinch&&c.grappler?2.4f:
                    g==GuardKind.Slip&&threat.line==2?2.1f:
                    g==GuardKind.Retreat&&threat.line==3?2f:
                    g==GuardKind.Parry&&c.fade?1.9f:1);
                // Retreat cannot outrun a projectile still well inside its
                // range. Prefer a lateral step while the attacker is aiming.
                if(FreeFloor&&threat.ranged&&gap<threat.range-45&&evade)
                    weight*=g==GuardKind.Slip?3.4f:.31f;
                float score=(float)Math.Pow(random.NextDouble(),1/Math.Max(.1f,weight));
                if(score>best){best=score;reply=m;}
            }
            if(reply==null)return false;
            p.LastDefense=reply.defense;
            p.guard=Math.Max(0,p.guard-(reply.defense==GuardKind.Retreat?3:5));
            c.circle=side;
            int span=remaining+5;
            if(threat.ranged)span+=Math.Min(21,Round(gap/Math.Max(1,o.fighter.distance.speed)));
            switch(reply.defense){
                case GuardKind.Slip:case GuardKind.Retreat:
                    bool slip=reply.defense==GuardKind.Slip;
                    c.retreat=Math.Max(8,span);c.backStep=span+15;c.wait=span;
                    p.escape=span;
                    Respond(p,c,slip?Response.Slip:Response.Pull,side,span);break;
                case GuardKind.Check:case GuardKind.Clinch:
                    c.intercept=reply;
                    Respond(p,c,Response.Jam,side,remaining+3);
                    c.counter=remaining+6;c.wait=c.retreat=c.defend=0;c.closeNext=true;break;
                default:
                    c.defend=span;c.retreat=0;
                    Respond(p,c,reply.defense==GuardKind.Parry?Response.Beat:Response.Catch,side,span+1);break;
            }
            return true;
        }

        bool Evaded(Contact hit,Corner defender){
            var o=hit.target;var a=hit.attack;
            if(o.escape<=0||o.stun!=0||o.responseWeight<.55f||hit.caught||o.attack!=null)return false;
            if(o.LastDefense!=GuardKind.Slip)return false; // retreats must clear actual range
            if(deferContact&&hit.contactZone!=0)return false;
            // Only narrow lines can pass beside a completed sidestep.
            if(!a.ranged&&a.line!=2&&a.technique.impact!=ImpactKind.Lock&&a.technique.impact!=ImpactKind.Disarm)return false;
            float offset=o.responseWeight*(1-.42f*o.mobilityLoss-.28f*defender.fatigue);
            if(offset<(a.ranged?.85f:.71f))return false;
            return true;
        }
        void ProgressInjuries(Combatant p){
            if(p.clinch>0)p.clinch--;
            if(p.purchase>0)p.purchase--;
            if(p.escape>0)p.escape--;
            if(p.bloodLoss<=0||p.hp<=0)return;
            var c=Side(p);
            c.fatigue=Math.Min(1,c.fatigue+p.bloodLoss*.00058f);
            // Loss of reserve persists after the first exchange. Periodic
            // injury damage is distinct from a new strike or blood effect.
            if((filmTick-p.lastInjury)%60==0){
                int amount=Math.Max(1,Round(p.bloodLoss));
                p.hp=Math.Max(0,p.hp-amount);
                if(p.hp==0){LastContact=filmTick;LeftStruck=p==right;}
            }
        }

        // Decide the whole exchange against the same pre-hit state. A blade
        // already in flight is not weakened by the other simultaneous wound.
        int Injury(Contact hit,Strike impact,int normal,out bool wound,out bool disarm){
            var p=hit.attacker;var o=hit.target;var m=hit.attack.technique;
            var def=Side(o);var src=Side(p);var s=o.fighter.stats;
            bool head=impact.zone=="HEAD",low=impact.zone=="LEGS",arm=impact.zone=="ARMS";
            bool sharp=m.impact==ImpactKind.Cut||m.impact==ImpactKind.Thrust||m.impact==ImpactKind.Shot;
            float cover=(head?s.head:low?s.legs:arm?Math.Min(s.torso,s.legs):s.torso)*.01f;
            float condition=o.Condition(impact.zone);
            float barrier=cover*s.armor*.01f*condition*.01f;
            float gap=Math.Abs(p.x-o.x)*Units;
            bool clinched=p.clinch>0;
            wound=disarm=false;
            int damage=normal;
            if(sharp){
                bool bullet=m.impact==ImpactKind.Shot;
                bool protectedPanel=!head&&!low&&!arm&&string.Equals(s.material,"Plate carrier",StringComparison.OrdinalIgnoreCase);
                float resistance=barrier*(bullet?(protectedPanel?.88f:.32f):
                    m.impact==ImpactKind.Thrust?.89f:1.16f);
                float quality=Clamp((float)random.NextDouble()*.43f+.61f-.24f*src.fatigue
                    +.003f*(p.fighter.stats.skill-75)+(hit.attack.riposte?.09f:0),.25f,1.19f);
                bool stopped=random.NextDouble()<resistance&&condition>8;
                wound=!stopped;
                if(stopped)damage=Math.Max(1,Round(normal*.31f));
                else{
                    float load=quality*(1-.63f*resistance);
                    // Score one wound once. A glancing hit on a moving target
                    // used to get both full penetration and a second lethal roll.
                    float alignment=Clamp(1-Math.Abs(src.turnLag)*.021f-
                        Math.Abs(def.crossSpeed)*.18f-(o.response==Response.Slip?.18f:0),.52f,1);
                    float extension=hit.attack.ranged?1:Clamp(1-.44f*Clamp(
                        (gap-m.range+19)/24,0,1),.62f,1);
                    float commitment=hit.attack.riposte||clinched||o.stun>0?1.13f:1;
                    // A fresh defender can turn away from the first contact. A
                    // committed counter or a controlled hold still gets full force.
                    // An unanswered graze does not commit the defender to
                    // the next thrust. A counter, tie or heavy wound still can.
                    bool guarded=FreeFloor&&def.exchanges==0&&o.hp>=65&&!clinched&&o.attack==null;
                    bool fresh=guarded||o.hp>=99&&o.injuries==0&&o.stun==0&&!clinched;
                    bool sizingUp=o.hp>=99&&o.injuries==0&&p.hp>=99&&p.injuries==0&&!clinched;
                    float turn=fresh&&!hit.attack.riposte?(o.attack==null?.68f:.84f):1;
                    float force=load*alignment*extension*commitment*turn;
                    float severity=(bullet?35:11)+impact.raw*(bullet?1.18f:1.48f);
                    float region=head?1.46f:low?.54f:arm?.58f:1;
                    damage=Math.Max(normal,Round(severity*force*region));
                    if(!low&&!arm){
                        float vital=bullet?.18f:m.impact==ImpactKind.Thrust?.118f:.075f;
                        float opening=Clamp((force-.48f)*1.7f,0,1);
                        if(random.NextDouble()<vital*(sizingUp?.003f:fresh?.12f:1)*(head?1.95f:1)*opening*opening*
                            Clamp(impact.raw/22f,.32f,1.07f))damage=100;
                    }
                    // When neither fighter has been hurt, an alert target can
                    // roll with a heavy blow. Apply the same continuous loss
                    // of force above and below 100. A fully committed strike
                    // can still finish, as can a controlled hold.
                    if(sizingUp){
                        float over=Math.Max(0,damage-70);
                        damage=Math.Max(normal,Round(.91f*damage-.67f*over));
                    }
                }
            }else if(m.impact==ImpactKind.Disarm){
                float chance=Clamp(.38f+.008f*(p.fighter.stats.skill-o.fighter.stats.skill)
                    +(hit.attack.riposte?.24f:0)+(o.attack!=null&&o.attack.age>o.attack.hit?.17f:0)
                    +.27f*def.fatigue+.24f*o.armLoss+(clinched?.21f:0),.12f,.94f);
                if(!o.fighter.unarmed&&!o.disarmed&&gap<154&&random.NextDouble()<chance){
                    disarm=true;
                }
                damage=Math.Max(2,normal/2);
            }else if(m.impact==ImpactKind.Throw||m.impact==ImpactKind.Lock){
                damage=Round(normal*(clinched?1.75:1.14));
                // A fresh opponent can contest the first transition from a
                // tie. Keep the throw damage and let an established hold finish.
                bool established=!FreeFloor||def.exchanges>0||o.hp<65;
                if(m.finish&&clinched&&established&&gap<148&&random.NextDouble()<.68+.2*def.fatigue)damage=100;
            }
            return Math.Min(100,damage);
        }
        void ApplyInjury(Contact hit,Strike impact,int damage,bool wound,bool disarm){
            var p=hit.attacker;var o=hit.target;var m=hit.attack.technique;
            var def=Side(o);var src=Side(p);
            bool low=impact.zone=="LEGS",arm=impact.zone=="ARMS";
            if(wound){
                o.bloodLoss=Math.Min(7,o.bloodLoss+Math.Max(.55f,damage*.041f));
                o.lastInjury=filmTick;
            }else if(disarm){
                o.disarmed=true;o.lostAt=filmTick;o.attack=null;
                def.gun=def.point=false;def.reach=151;def.measure=119;
                def.ResetRoute();def.defend=def.counter=0;o.initialStun=o.stun=22;
                p.clinch=75;src.counter=60;o.armLoss=Math.Min(1,o.armLoss+.27f);
            }else if(m.impact==ImpactKind.Throw||m.impact==ImpactKind.Lock){
                p.clinch=68;def.hurtLeg=Math.Min(1,def.hurtLeg+.18f);
            }else if(m.impact==ImpactKind.Sweep){
                def.hurtLeg=Math.Min(1,def.hurtLeg+.26f);
                def.slide=p.direction*.04f;
            }
            if(wound||damage>=16||m.impact==ImpactKind.Sweep){
                o.injuries++;
                if(low)o.mobilityLoss=Math.Min(1,o.mobilityLoss+.015f*damage);
                else if(arm)o.armLoss=Math.Min(1,o.armLoss+.0042f*damage);
            }
        }
    }
}
