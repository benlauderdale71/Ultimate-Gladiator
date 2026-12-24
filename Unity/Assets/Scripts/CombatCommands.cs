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
        internal void Clear(){first=last=prior='\0';continuation=null;}
        void Tap(char key){
            continuation=null;
            first=last;firstTick=lastTick;last=key;lastTick=time;
        }
        void Press(Combatant p,int button){
            if(continuation!=null&&time-middleTick<=18&&button==continuation.last.slot%4){
                Duel.QueueClosing(p,continuation);
                Clear();return;
            }
            int prefix=0;
            if(time-lastTick<=14&&lastTick-firstTick<=15&&first!=0)
                for(int i=1;i<=9;i++)if(Motions[i][0]==first&&Motions[i][1]==last){prefix=i;break;}
            if(prefix==0&&prior!=0&&time-priorTick<=18)prefix=10+Buttons.IndexOf(prior);
            var card=CombatBook.Get(p.fighter,prefix*4+button);
            Duel.QueueCommand(p,card);
            Clear();
            if(prefix==0){prior=Buttons[button];priorTick=time;}
            if(!p.disarmed&&prefix>=10&&prefix<=12){
                var line=CombatBook.Combination(p.fighter,prefix-10);
                if(line.second==card){continuation=line;middleTick=time;}
            }
        }
        internal void Read(Combatant p,InputFrame input){
            time++;
            int now=(input.left?1:0)|(input.right?2:0)|(input.guard?4:0);
            int edges=(now&~held)|(input.leftPress?1:0)|(input.rightPress?2:0)|(input.downPress?4:0);
            held=now;
            if(input.jump||input.dash||input.e||input.q)Clear();
            if((edges&4)!=0)Tap('D');
            if((edges&3)==1)Tap(p.direction==1?'L':'R');
            if((edges&3)==2)Tap(p.direction==1?'R':'L');
            if(input.a)Press(p,0);
            if(input.s)Press(p,1);
            if(input.d)Press(p,2);
            if(input.f)Press(p,3);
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
            a.linkBeat=beat;
            if(beat>0)a.priorClip=p.attack.key;
            if(!linked)p.hits=p.hitTimer=0;
            p.streak=p.LastMove==m.slot?p.streak+1:1;
            p.LastMove=m.slot;p.entry=key;p.attack=a;
            p.counterTime=p.answerTime=p.driveTime=p.withdrawTime=0;
            p.blocking=p.armored=false;p.vx=0;ResetRoute(p);
            p.Show(beat==2?closing.input+"   "+m.name:m.name,Math.Max(32,a.total));
        }
        // Match decisions follow the same three live commands as a player.
        // Only a confirmed blow preserves a route. A new threat, dropped
        // weapon or lost measure returns the fighter to the ordinary book.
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
                if(i<3&&c.exchanges>0&&!follow&&!distance&&!p.disarmed){
                    var line=CombatBook.Combination(p.fighter,i);
                    if(LegalLink(p,o,line.second)){
                        bool answer=counter&&(m.defense==GuardKind.Shield||m.defense==GuardKind.Parry||m.defense==GuardKind.Check);
                        bool setup=gap<=m.range+5&&(i==1&&c.grappler||i==0&&c.shield||i==2&&o.mobilityLoss>.1f);
                        value*=answer||setup?3.1f:1.65f;
                    }
                }
                float cover=m.line==1?o.fighter.stats.head:m.line==3?o.fighter.stats.legs:o.fighter.stats.torso;
                value*=1.16f-.003f*cover;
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
                if(m.weapon&&o.fighter.unarmed)value*=1.75f;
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
            var key=ClipKey(m);
            bool grab=m.impact==ImpactKind.Lock||m.impact==ImpactKind.Throw||m.impact==ImpactKind.Disarm;
            bool drive=m.step>0||entry||c.speed>gait*.64f;
            var intent=shoot?Passage.None:grab?Passage.Clinch:counter?Passage.StopHit:
                m.defense==GuardKind.Shield?Passage.ShieldPress:entry?Passage.Rush:
                follow?Passage.Combination:m.impact==ImpactKind.Thrust?Passage.LongPoint:
                m.impact==ImpactKind.Cut?Passage.DrawCut:drive?Passage.Rush:Passage.Combination;
            if(!follow){
                c.ResetRoute();
                if(m.slot<3&&!shoot&&!p.disarmed&&c.fatigue<.68f&&gap<m.range+10&&
                    LegalLink(p,o,CombatBook.Combination(p.fighter,m.slot).second)){
                    c.series=CombatBook.Combination(p.fighter,m.slot);
                    c.route=c.series.clips;c.sequence=intent;
                }
                else if(!shoot&&c.fatigue<.73f&&(open||random.NextDouble()<(c.quick?.61:.42))){
                    c.route=counter?c.reply:c.preferred;c.sequence=intent;
                }
            }
            int beat=c.series==null?0:c.comboIndex;
            if(c.comboIndex<c.route.Length)c.comboIndex++;
            int hit=Math.Max(5,m.hit+Round(4*c.fatigue+3*(m.lower?p.mobilityLoss:p.armLoss))-(counter||follow?1:0));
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
            if(deferContact&&a.technique.weapon&&!a.ranged&&a.technique.pose==6)return false;
            // Only narrow lines can pass beside a completed sidestep.
            if(!a.ranged&&a.line!=2&&a.technique.impact!=ImpactKind.Lock&&a.technique.impact!=ImpactKind.Disarm)return false;
            float offset=o.responseWeight*(1-.42f*o.mobilityLoss-.28f*defender.fatigue);
            if(offset<(a.ranged?.85f:.71f))return false;
            defender.counter=18;defender.wait=0;defender.retreat=0;o.escape=0;
            return true;
        }
        void ProgressInjuries(Combatant p){
            if(p.clinch>0)p.clinch--;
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

        int Injury(Contact hit,Strike impact,int normal,out bool wound,out bool disarm){
            var p=hit.attacker;var o=hit.target;var m=hit.attack.technique;
            var def=Side(o);var src=Side(p);var s=o.fighter.stats;
            bool head=impact.zone=="HEAD",low=impact.zone=="LEGS";
            bool sharp=m.impact==ImpactKind.Cut||m.impact==ImpactKind.Thrust||m.impact==ImpactKind.Shot;
            float cover=(head?s.head:low?s.legs:s.torso)*.01f;
            float barrier=cover*s.armor*.01f*o.armor*.01f;
            float gap=Math.Abs(p.x-o.x)*Units;
            bool clinched=p.clinch>0;
            wound=disarm=false;
            int damage=normal;
            if(sharp){
                bool bullet=m.impact==ImpactKind.Shot;
                float resistance=barrier*(bullet?(o.fighter.number>=71&&o.fighter.number<=100?.88f:.32f):
                    m.impact==ImpactKind.Thrust?.89f:1.16f);
                float quality=Clamp((float)random.NextDouble()*.43f+.61f-.24f*src.fatigue
                    +.003f*(p.fighter.stats.skill-75)+(hit.attack.riposte?.09f:0),.25f,1.19f);
                bool stopped=random.NextDouble()<resistance&&o.armor>8;
                wound=!stopped;
                if(stopped)damage=Math.Max(1,Round(normal*.31f));
                else{
                    float load=quality*(1-.63f*resistance);
                    float severity=(bullet?77:35)+impact.raw*(bullet?1.85f:2.56f);
                    damage=Math.Max(normal,Round(severity*load*(head?1.38f:low?.59f:1f)));
                    // Gameplay lethality is probabilistic. Exposure is determined
                    // by the struck region and armor, never class labels alone.
                    float decisive=(bullet?.81f:m.impact==ImpactKind.Thrust?.70f:.55f);
                    if(!low&&random.NextDouble()<(decisive+(head?.17f:0))*load*Clamp(impact.raw/13f,.35f,1.2f))damage=100;
                    o.bloodLoss=Math.Min(7,o.bloodLoss+Math.Max(.55f,damage*.041f));
                    o.lastInjury=filmTick;
                }
            }else if(m.impact==ImpactKind.Disarm){
                float chance=Clamp(.38f+.008f*(p.fighter.stats.skill-o.fighter.stats.skill)
                    +(hit.attack.riposte?.24f:0)+(o.attack!=null&&o.attack.age>o.attack.hit?.17f:0)
                    +.27f*def.fatigue+.24f*o.armLoss+(clinched?.21f:0),.12f,.94f);
                if(!o.fighter.unarmed&&!o.disarmed&&gap<154&&random.NextDouble()<chance){
                    o.disarmed=true;o.lostAt=filmTick;disarm=true;o.attack=null;
                    def.gun=def.point=false;def.reach=151;def.measure=119;
                    def.ResetRoute();def.defend=def.counter=0;o.initialStun=o.stun=22;
                    p.clinch=75;src.counter=60;o.armLoss=Math.Min(1,o.armLoss+.27f);
                }
                damage=Math.Max(2,normal/2);
            }else if(m.impact==ImpactKind.Throw||m.impact==ImpactKind.Lock){
                damage=Round(normal*(clinched?1.75:1.14));p.clinch=68;
                if(m.finish&&clinched&&gap<148&&random.NextDouble()<.68+.2*def.fatigue)damage=100;
                def.hurtLeg=Math.Min(1,def.hurtLeg+.18f);
            }else if(m.impact==ImpactKind.Sweep){
                def.hurtLeg=Math.Min(1,def.hurtLeg+.26f);
                def.slide=p.direction*.04f;
            }
            if(wound||damage>=16||m.impact==ImpactKind.Sweep){
                o.injuries++;
                if(low)o.mobilityLoss=Math.Min(1,o.mobilityLoss+.015f*damage);
                else o.armLoss=Math.Min(1,o.armLoss+.0042f*damage);
            }
            return Math.Min(100,damage);
        }
    }
}
