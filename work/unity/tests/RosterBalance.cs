using System;
using System.IO;
using UnityEngine;

namespace Gladiators {
    // Test the actual simulation. Eighty percent includes exactly 144 wins
    // in 180 starts. Draws stay in the denominator and no pairing is weighted.
    static class RosterBalance {
        static void Main(string[] args){
            var roster=JsonUtility.FromJson<Roster>(Resources.Load<TextAsset>("Roster").text);
            var book=Bloodlines.Load(roster);
            if(book.slots.Length!=114)throw new Exception("Incomplete roster");
            var dir=Directory.CreateDirectory(args[0]).FullName;
            int seedBase=int.Parse(args[1]);
            using var log=new StreamWriter(Path.Combine(dir,"matches.csv"));
            using var trials=new StreamWriter(Path.Combine(dir,"trials.csv"));
            log.WriteLine("First,Second,FirstWins,SecondWins,Draws,SingleDamage,MissingStart");
            trials.WriteLine("Fighter,Rival,Wins,Losses,Draws,Rounds,ReplaySeed,Winner");
            int pairs=0,dominant=0,extreme=0,total=0,one=0,blank=0;
            for(int a=1;a<=114;a++){
                var x=roster.fighters[book.slots[a-1]];
                var rival=roster.fighters[book.slots[a%114]];
                var r=new MatchTrials(x,rival);
                int win=MatchTrials.Play(x,rival,r.replaySeed,out _,out _);
                int index=(r.replaySeed-MatchTrials.Seed(a,rival.number,0))/16;
                if(x.number!=a||r.wins+r.losses+r.draws!=64||index<0||index>=64||
                   r.results[2*index]!=(win>0?'a':win<0?'b':'d'))
                    throw new Exception("Trial or replay mismatch for fighter "+a);
                trials.WriteLine($"{a},{rival.number},{r.wins},{r.losses},{r.draws},{r.rounds},{r.replaySeed},{win}");
                for(int b=a+1;b<=114;b++){
                    var y=roster.fighters[book.slots[b-1]];
                    if(!CombatBook.Comparable(x,y))continue;
                    int w=0,l=0,d=0,single=0,missing=0;
                    for(int k=0;k<30;k++)for(int range=0;range<3;range++)for(int side=0;side<2;side++){
                        int seed=seedBase+1000*a+b+19877*k;
                        var film=new Duel(side==0?x:y,side==0?y:x,seed){simulation=true};
                        film.SetFilmDistance(range);
                        bool first=false,other=false;
                        int hits=0;
                        film.OnContact+=h=>{if(h.damage>0)hits++;};
                        for(int t=0;t<36000&&!film.finished;t++){
                            film.Watch();
                            first|=film.left.attack!=null;
                            other|=film.right.attack!=null;
                        }
                        if(!film.finished)throw new Exception($"Stall {a}/{b} seed {seed} range {range} side {side}");
                        if(hits==1)single++;
                        if(!first||!other)missing++;
                        int result=side==0?film.winner:-film.winner;
                        if(result==1)w++;else if(result==-1)l++;else d++;
                    }
                    log.WriteLine($"{a},{b},{w},{l},{d},{single},{missing}");
                    pairs++;total+=w+l+d;one+=single;blank+=missing;
                    if(Math.Max(w,l)>=144)dominant++;
                    if(Math.Max(w,l)>=162)extreme++;
                }
            }
            Console.WriteLine($"{pairs} comparable pairs, {total} duels, >=80% {dominant}, >=90% {extreme}, single damage {one}, missing attack {blank}.");
            if(pairs!=935||total!=168300)throw new Exception("Comparable pool changed. Review the comparison baseline.");
            if((seedBase==111111||seedBase==575757)&&(dominant>20||extreme>0||one>5||blank>20))
                throw new Exception("Balance regression on reference seeds");
        }
    }
}
