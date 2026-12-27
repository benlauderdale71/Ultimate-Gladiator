using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Gladiators
{
    // Use the same JSON adapters as ExpansionTest, with the production
    // Bloodlines loader, Duel and command buffer. No Unity scene is loaded.
    static class CombatBookTest
    {
        static int issues;
        static void Require(bool ok,string message)
        {
            if(ok)return;
            if(issues++<35)Console.WriteLine(message);
        }
        static string Mechanism(CombatMove m)=>string.Join(",",m.line,m.step,m.damage,m.range,
            m.hit,m.recovery,m.push,m.stun,m.pose,m.yaw,m.pitch,m.lean,m.side,m.leg,m.weapon,
            m.ranged,m.finish,m.impact,m.defense);
        // Match the published guide. A different name, input or incidental
        // pose parameter alone should not count as a mechanical distinction.
        static int SameGuideSlots(int a,int b){
            int count=0;
            for(int i=0;i<CombatBook.Count;i++){
                var x=CombatBook.Get(a,i);var y=CombatBook.Get(b,i);
                if(x.damage==y.damage&&x.hit==y.hit&&x.recovery==y.recovery&&x.range==y.range&&
                   x.defense==y.defense&&x.impact==y.impact&&x.lower==y.lower&&x.weapon==y.weapon&&
                   x.finish==y.finish&&x.ranged==y.ranged&&(x.line==1)==(y.line==1)&&(x.line==3)==(y.line==3))count++;
            }
            return count;
        }
        public static int Main()
        {
            var roster=JsonUtility.FromJson<Roster>(Resources.Load<TextAsset>("Roster").text);
            var originals=roster.fighters;
            var book=Bloodlines.Load(roster);
            var slots=book.slots;
            var sets=new HashSet<string>();
            var shieldUsers=new HashSet<int>{1,2,3,4,6,8,9,11,12,13,19,21,22,30,31,32,33,36,37,41,101,103,104,110,111,114};
            int cards=0,defenses=0,legCount=0,grapples=0,releases=0,decisive=0;
            var labels=new HashSet<string>();
            for(int i=0;i<CombatBook.Count;i++)Require(labels.Add(StrokeBuffer.Label(i)),"Duplicate input "+i);
            Require(CombatBook.Count>=54,"Expected four basics and at least fifty commands");
            for(int n=1;n<=114;n++){
                var f=roster.fighters[slots[n-1]];
                if(f.id>=20){
                    var fit=book.entries[n-1];
                    Require(f.stature==fit.heightScale&&f.build==fit.buildScale,"Dimensions changed for "+n);
                }
                Require(f.number==n,"Mismatched number "+n);
                if(f.id<20)Require(CombatBook.Get(new Fighter{id=f.id},0)==CombatBook.Get(n,0),"Legacy slot "+n);
                var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var fallback=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var body=new HashSet<string>();
                var choices=new HashSet<GuardKind>();
                var damage=new HashSet<int>();
                var usable=new HashSet<ImpactKind>();
                var style=new List<string>();
                for(int i=0;i<CombatBook.Count;i++){
                    string location=n+" / "+i+" ";
                    var m=CombatBook.Get(f,i);
                    var d=CombatBook.Disarmed(f,i);
                    Require(m.slot==i&&d.slot==i&&m==CombatBook.Get(n,i)&&d==CombatBook.Disarmed(n,i),location+"index");
                    Require(!string.IsNullOrWhiteSpace(m.name)&&names.Add(m.name),location+"duplicate "+m.name);
                    Require(fallback.Add(d.name),location+"duplicate fallback "+d.name);
                    Require(!d.weapon&&!d.ranged&&d.defense!=GuardKind.Shield,location+"weapon after loss");
                    Require(m.weapon||d==m,location+"lost a natural move");
                    Require(m.leg>=0&&m.leg<=2&&m.lower==(m.leg!=0),location+"leg");
                    Require(m.lower==(m.legPath!=LegPath.None),location+"leg motion");
                    if(m.name.Contains("neck control"))Require((n==52||n==54||n==57||n==59)&&m.impact==ImpactKind.Lock&&m.line==1&&m.finish,location+"grapple fit");
                    Require(m.pose>=4&&m.pose<=6&&m.lower==(m.pose==5),location+"pose");
                    Require(m.hit>=5&&m.recovery>=10&&m.damage>0&&m.push>0&&m.stun>0,location+"timings");
                    Require(m.range>=108&&m.range<=(m.ranged?f.distance.range:260),location+"reach");
                    Require(m.impact!=ImpactKind.Shot||m.ranged,location+"gun contact without projectile");
                    Require(!m.lower||!m.weapon,location+"kick using weapon");
                    Require(!m.finish||m.impact==ImpactKind.Throw||m.impact==ImpactKind.Lock,location+"finish");
                    Require(m.weight>=1&&m.weight<=10&&Math.Abs(m.step)<=1&&m.line>=0&&m.line<4,location+"intent");
                    Require(!f.unarmed||!m.weapon,location+"unarmed fighter has equipment");
                    Require(m.ranged==(!f.unarmed&&i>=52),location+"release");
                    if(m.ranged){
                        var kind=f.distance.type=="cut"?ImpactKind.Cut:f.distance.type=="pierce"?ImpactKind.Thrust:
                            f.distance.type=="shot"?ImpactKind.Shot:ImpactKind.Blunt;
                        Require(m.impact==kind,location+"projectile impact "+m.impact+" vs "+kind);
                        releases++;
                    }
                    if(i<4){
                        Require(m.lower==(i>=2),location+"basic limb");
                        if(i==1)Require(m.weapon!=f.unarmed,location+"basic heavy hand");
                    }
                    if(m.defense!=GuardKind.None){choices.Add(m.defense);defenses++;}
                    if(m.lower)legCount++;
                    if(m.impact==ImpactKind.Throw||m.impact==ImpactKind.Lock)grapples++;
                    if(m.finish)decisive++;
                    damage.Add(m.damage);usable.Add(m.impact);
                    string signature=Mechanism(m);
                    Require(body.Add(signature),location+"identical mechanical attack "+m.name);
                    style.Add(signature);
                    cards++;
                }
                Require(choices.Count>=5,n+" defense diversity "+string.Join(",",choices));
                Require(choices.Contains(GuardKind.Shield)==shieldUsers.Contains(n),n+" shield fit");
                Require(damage.Count>=6,n+" damage distribution");
                Require(usable.Contains(ImpactKind.Disarm),n+" missing disarm");
                Require(sets.Add(string.Join("|",style)),n+" reused roster");
            }
            int peak=0;
            for(int a=1;a<=114;a++)for(int b=1;b<a;b++)peak=Math.Max(peak,SameGuideSlots(a,b));
            Require(peak<CombatBook.Count/2,"Half of the guide overlaps another fighter");
            Console.WriteLine($"Same guide slots out of {CombatBook.Count}: SAS/SOG {SameGuideSlots(77,97)}, Pankration/Lethwei {SameGuideSlots(57,60)}, peak {peak}.");
            Console.WriteLine($"{sets.Count} rosters, {cards} actions ({cards-456} commands), {legCount} leg actions, {releases} releases");
            Console.WriteLine($"{defenses} defense options, {grapples} grapples, {decisive} decisive holds or throws. {issues} errors.");
            return issues==0?0:1;
        }
    }
}
