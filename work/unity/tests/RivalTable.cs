using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
namespace Gladiators {
    // Generate recommendations from the same mirrored trials offered by W.
    // Compare similar equipment first, keep the best spread if no close match exists.
    static class RivalTable {
        public static void Main(string[] args){
            var roster=JsonUtility.FromJson<Roster>(Resources.Load<TextAsset>("Roster").text);
            var book=Bloodlines.Load(roster);
            var fighters=book.slots.Select(index=>roster.fighters[index]).ToArray();
            var trials=new Dictionary<(int,int),int>();
            int[] use=new int[fighters.Length+1];
            var rows=new string[fighters.Length];
            foreach(var f in fighters){
                int level=int.MaxValue,opponent=-1,wins=0;
                foreach(var b in fighters.Where(b=>b!=f&&b.unarmed==f.unarmed)
                    .OrderBy(b=>CombatBook.KitDistance(f,b)).ThenBy(b=>use[b.number])
                    .ThenBy(b=>Math.Abs(b.stats.skill-f.stats.skill)+Math.Abs(b.stats.armor-f.stats.armor))){
                    if(!trials.TryGetValue((f.number,b.number),out var w)){
                        var trial=new MatchTrials(f,b);
                        trials[(f.number,b.number)]=w=trial.wins;
                        trials[(b.number,f.number)]=trial.losses;
                    }
                    var score=Math.Abs(w-32);
                    if(score<level){level=score;opponent=b.number;wins=w;}
                    if(level<=5)break;
                }
                use[opponent]++;
                if(opponent<1||opponent==f.number||level>7)throw new InvalidDataException(f.title);
                rows[f.number-1]=$"{opponent},{wins}";
                Console.WriteLine($"{f.number} -> {opponent}   {wins}/64");
            }
            File.WriteAllLines(args[0],rows);
        }
    }
}
