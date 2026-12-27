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
            // Hold these reproductions outside the sampled pool. A censored
            // first tick or a knockout before either windup fails the run.
            var cases=new (int a,int b,int range,int seed)[]{
                (56,54,2,244675),(52,59,0,1045233),(54,56,1,1106861),
                (54,56,2,1106861),(58,54,0,3292038),(58,54,1,3292038),
                (79,109,2,5161295),(30,6,2,9376470),(31,30,0,9420348),(114,110,0,9619693),
                (30,5,0,15495234)
            };
            foreach(var test in cases){
                var x=roster.fighters[book.slots[test.a-1]];
                var y=roster.fighters[book.slots[test.b-1]];
                var film=new Duel(x,y,test.seed){simulation=true};
                film.SetFilmDistance(test.range);
                bool left=false,right=false;
                for(int t=0;t<36000&&!film.finished;t++){
                    film.Watch();
                    left|=film.left.attack!=null;
                    right|=film.right.attack!=null;
                }
                if(!film.finished||!left||!right)throw new Exception($"Opening regression {test}");
            }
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
