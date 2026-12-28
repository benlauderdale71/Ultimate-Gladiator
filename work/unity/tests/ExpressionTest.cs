using System;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace Gladiators {
    internal sealed partial class FighterView {
        // Compare command offsets at an equal phase, before filtering, IK,
        // player translation or other capture layers. Only compare two
        // melee actions that share the same underlying rig clip.
        internal static void CheckPhrasing(){
            var v=(FighterView)RuntimeHelpers.GetUninitializedObject(typeof(FighterView));
            var f=new Fighter();
            typeof(FighterView).GetField("fighter").SetValue(v,f);
            var actor=new Combatant(f,1);
            var samples=new Motion[CombatBook.Count,41];
            int near=0,pairs=0,checkedClocks=0,contact=0,relays=0;
            for(int n=1;n<=114;n++){
                f.number=n;f.unarmed=n>=49&&n<=60;
                v.balance=WarriorPosture.For(n); v.carriage=v.FitCarriage();
                for(int i=0;i<CombatBook.Count;i++){
                    var m=CombatBook.Get(n,i);
                    if(m.ranged)continue;
                    var a=actor.attack=new Attack{hit=m.hit,technique=m,total=m.hit+m.recovery,path=""};
                    for(int j=0;j<=40;j++){
                        float u=j*.05f;
                        v.SetCommand(actor,u<=1?u*m.hit:m.hit+(u-1)*m.recovery);
                        var p=new Motion();
                        v.CommandMotion(ref p);
                        samples[i,j]=p;
                        if(!(Math.Abs(p.x)<25&&Math.Abs(p.y)<25&&Math.Abs(p.z)<25&&Math.Abs(p.yaw)<60))
                            throw new Exception($"Motion envelope {n}/{i}/{j}");
#if DELIVERY
                        // The new layer must be silent through the protected
                        // contact interval, including on linked follow-ups.
                        if(j==0||j==40||j>=19&&j<=21){
                            var extra=new Motion();
                            v.ExpressStroke(ref extra,m);
                            v.RelayStroke(ref extra,m,CombatBook.Get(n,0));
                            if(extra.x!=0||extra.y!=0||extra.z!=0||extra.yaw!=0||extra.lift!=0||
                               extra.guard!=0||extra.roll!=0||extra.edge!=0||extra.tilt!=0)
                                throw new Exception($"End or contact moved {n}/{i}/{j}");
                            contact++;
                        }
#endif
                    }
#if DELIVERY
                    if(!m.lower&&m.impact!=ImpactKind.Disarm){
                        for(int link=0;link<2;link++){
                            float prior=-1;
                            for(int tick=0;tick<=4*a.total;tick++){
                                float raw=tick*.25f;
                                float t=v.CommandCursor(raw,m.hit,a.total,link!=0);
                                if(!(t>prior)||((raw==0||raw==m.hit||raw==a.total)&&t!=raw))
                                    throw new Exception($"Clock regression {n}/{i}/{tick}");
                                prior=t;checkedClocks++;
                            }
                        }
                    }
                    if(!m.lower&&m.impact!=ImpactKind.Disarm){
                        a.transfer=m;
                        v.SetCommand(actor,m.hit*.25f);
                        var repeat=new Motion();
                        v.CommandMotion(ref repeat);
                        if(Math.Abs(repeat.lift-samples[i,5].lift)<.5f)
                            throw new Exception($"Missing hand carry {n}/{i}");
                        relays++;
                    }
#endif
                    for(int k=0;k<i;k++){
                        var other=CombatBook.Get(n,k);
                        if(other.ranged||other.pose!=m.pose)continue;
                        pairs++;
                        bool similar=true;
                        for(int j=0;j<=40&&similar;j++){
                            var x=samples[i,j];var y=samples[k,j];
                            // Centimetres and degrees. This measures the
                            // torso contribution only, independent of arms.
                            var p=new Vector3(x.x-y.x,x.y-y.y,x.z-y.z);
                            similar=p.sqrMagnitude<9&&Math.Abs(x.yaw-y.yaw)<8&&Math.Abs(x.tilt-y.tilt)<6;
                        }
                        if(similar)near++;
                    }
                }
            }
            Console.WriteLine($"Command-only torso paths under 3 cm / 8 degrees yaw / 6 degrees tilt throughout {near}/{pairs}. Protected samples {contact}. Clock samples {checkedClocks}. Repeat carries {relays}.");
#if DELIVERY
            if(near>pairs*.012f||checkedClocks<400000||relays<1500||contact<27000)
                throw new Exception("Command differentiation or clock coverage regressed");
#endif
        }
    }
}
