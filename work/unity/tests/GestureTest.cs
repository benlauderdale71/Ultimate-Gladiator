using System;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace Gladiators {
    internal sealed partial class FighterView {
        sealed partial class FieldBody {
            internal Vector3 Gesture(FighterView v,int side,Vector3 start){
                CommandHand(v,side,new Vector3(0,1.35f,side==0?-.185f:.185f),.615f,ref start);
                return start;
            }
        }

        // Measure the production command target before wrist filtering, arm
        // IK, garment fitting and contact correction. Equal stance inputs
        // isolate the contribution of the two arms from the donor clip.
        internal static void CheckGestures(bool baseline){
            var view=(FighterView)RuntimeHelpers.GetUninitializedObject(typeof(FighterView));
            var rig=(FieldBody)RuntimeHelpers.GetUninitializedObject(typeof(FieldBody));
            var fighter=new Fighter{unarmed=true};
            typeof(FighterView).GetField("fighter").SetValue(view,fighter);
            var actor=new Combatant(fighter,1);
            const int frames=41;
            int moves=0,pairs=0,same=0,sumoSame=0,sumoPairs=0;
            float maxStep=0,maxReach=0;
            double jerk=0;
            var path=new Vector3[CombatBook.Count,2,frames];
            var stance=new[]{new Vector3(.171f,.060f,.054f),new Vector3(.237f,.091f,-.054f)};
            for(int n=49;n<=60;n++){
                fighter.number=n;
                view.balance=WarriorPosture.For(n);
                for(int i=0;i<CombatBook.Count;i++){
                    var m=CombatBook.Get(n,i);
                    var a=actor.attack=new Attack{technique=m,hit=m.hit,total=m.hit+m.recovery,path=""};
                    moves++;
                    for(int arm=0;arm<2;arm++){
                        for(int j=0;j<frames;j++){
                            float t=j*.05f;
                            view.SetCommand(actor,t<=1?t*a.hit:a.hit+(t-1)*m.recovery);
                            var p=path[i,arm,j]=rig.Gesture(view,arm,stance[arm]);
                            maxReach=Mathf.Max(maxReach,p.magnitude);
                            if(!(p.magnitude<=.61501f) || (j==0||j==frames-1)&&(p-stance[arm]).magnitude>.0001f)
                                throw new Exception($"Invalid arm reach or reset {n}/{i}/{arm}/{j}");
                        }
                        Vector3 prev=default,v=default,acc=default;float peak=0;
                        for(int tick=0;tick<=a.total;tick++){
                            view.SetCommand(actor,tick);
                            var p=rig.Gesture(view,arm,stance[arm]);
                            var delta=p-prev;
                            var change=delta-v;
                            if(tick>0)maxStep=Mathf.Max(maxStep,delta.magnitude);
                            if(tick>=3)peak=Mathf.Max(peak,(change-acc).magnitude);
                            prev=p;v=delta;acc=change;
                        }
                        jerk+=peak;
                    }
                    if(m.lower)continue;
                    for(int k=0;k<i;k++){
                        if(CombatBook.Get(n,k).lower)continue;
                        bool close=true;
                        for(int j=0;j<frames&&close;j++)for(int arm=0;arm<2&&close;arm++)
                            close=(path[k,arm,j]-path[i,arm,j]).magnitude<.015f;
                        pairs++;if(close)same++;
                        if(n==51){sumoPairs++;if(close)sumoSame++;}
                    }
                }
                if(n!=51||baseline)continue;
                // Sumo A A S must actually change hands before the double push.
                if(path[0,1,20].x<.50f || path[0,0,20].x>.38f ||
                   path[40,0,20].x<.50f || path[40,1,20].x>.38f ||
                   path[29,0,20].x<.49f || path[29,1,20].x<.49f ||
                   path[44,0,20].y<path[44,1,20].y+.1f ||
                   path[12,0,20].y>path[12,1,20].y-.06f)
                    throw new Exception("Missing Sumo palm switch, two-arm drive or high/low belt grip.");
            }
            Console.WriteLine($"{moves} unarmed actions. Upper-body pairs within 15 mm throughout {same}/{pairs}, Sumo {sumoSame}/{sumoPairs}.");
            Console.WriteLine($"Shoulder-relative targets: max reach {maxReach:F4} m, max step {maxStep:F4} m, mean peak third difference {jerk/(2*moves):F6} m/tick^3.");
            if(!baseline&&(pairs!=4536||sumoPairs!=378||same>0||maxStep>.16f||jerk/(2*moves)>.014))
                throw new Exception("Gesture regression");
#if DELIVERY
            CheckLinks(view,actor,fighter);
#endif
        }
#if DELIVERY
        static void CheckLinks(FighterView view,Combatant actor,Fighter fighter){
            int carried=0,locked=0,ankles=0;
            for(int n=1;n<=114;n++){
                fighter.number=n;
                fighter.unarmed=n>=49&&n<=60;
                view.balance=WarriorPosture.For(n);
                for(int row=0;row<3;row++)for(int beat=1;beat<=2;beat++){
                    var m=CombatBook.Combination(fighter,row).At(beat);
                    var a=actor.attack=new Attack{technique=m,hit=m.hit,total=m.hit+m.recovery,path=""};
                    int lane=m.lower?1:m.pose==6?2:0;
                    BodyTake single=default,linked=default,contact=default;
                    view.IndividualStrike(ref single,a,lane,0,.35f,1);
                    a.linkBeat=beat;
                    view.IndividualStrike(ref linked,a,lane,0,.35f,1);
                    view.IndividualStrike(ref contact,a,lane,0,1,1);
                    if(contact.root.sqrMagnitude!=0||contact.weapon.sqrMagnitude!=0||contact.guard.sqrMagnitude!=0)
                        throw new Exception($"Linked strike moved protected target {n}/{row}/{beat}");
                    float change=(linked.root-single.root).magnitude+(linked.weapon-single.weapon).magnitude;
                    if(m.stroke=="strip"){
                        if(change!=0)throw new Exception($"Disarm target changed {n}/{row}/{beat}");
                        locked++;
                    }else{
                        if(!(change>.001f))throw new Exception($"Missing linked transfer {n}/{row}/{beat}");
                        carried++;
                    }
                }
            }
            fighter.number=51;fighter.unarmed=true;
            view.balance=WarriorPosture.For(51);
            var hip=new Vector3(0,.82f,0);
            for(int i=0;i<CombatBook.Count;i++){
                var m=CombatBook.Get(51,i);
                var a=actor.attack=new Attack{technique=m,hit=m.hit,total=m.hit+m.recovery,path="",connected=true};
                view.SetCommand(actor,a.hit);
                if(i==29&&(view.PressHand(m,true)<.98f||view.PressHand(m,false)<.98f))
                    throw new Exception("Double palm never opens");
                if(i==44){
                    view.SetCommand(actor,a.hit+.41f*m.recovery);
                    if(view.TieHand(m,false)<.97f||view.TieHand(m,true)<.97f)
                        throw new Exception("Overarm grip released before pull");
                    a.connected=false;
                    view.SetCommand(actor,a.hit+.41f*m.recovery);
                    if(view.TieHand(m,false)>.59f||view.TieHand(m,true)>.59f)
                        throw new Exception("Grip on missed overarm");
                }
                if(!m.lower)continue;
                const float leg=.89f,heel=.074f;
                float sign=m.leg*2-3;
                for(int tick=0;tick<=a.total;tick++){
                    view.SetCommand(actor,tick);
                    view.StrikeLeg(hip,sign,leg,out var knee,out var foot,out var toe);
                    view.WrestlingStep(hip,sign,leg,heel,ref knee,ref foot,ref toe);
                    if(!(foot.y>=heel&&foot.y<heel+.23f&&(foot-hip).magnitude<=.9771f*leg&&
                        knee.x>.30f&&Math.Abs(toe.magnitude-1)<.00001f))
                        throw new Exception($"Sumo foot clearance/reach {i}/{tick}");
                    ankles++;
                }
            }
            Console.WriteLine($"Linked actions {carried} with weight transfer, {locked} with protected disarms. Sumo foot samples {ankles}.");
        }
#endif
    }
}
