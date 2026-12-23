using System;
namespace Gladiators {
    // A trial uses the same two-win rule and starting distance as the Windows
    // game. Matched seeds reverse sides. Trial counts describe the game only.
    public sealed class MatchTrials {
        public const int Samples=64;
        public readonly string results;
        public readonly int wins,losses,draws,replaySeed,rounds;
        public static int Seed(int a,int b,int pair){
            int hi=Math.Max(a,b)-1,lo=Math.Min(a,b)-1;
            return 73+((hi*(hi-1)/2+lo)*Samples+pair)*16;
        }
        public static Duel Open(Fighter a,Fighter b,int seed){
            var game=new Duel(a,b,seed);
            game.left.x=-255/110f;game.right.x=255/110f;
            return game;
        }
        public static int Play(Fighter a,Fighter b,int seed,out int time,out int rounds){
            int left=0,right=0;
            time=rounds=0;
            while(left<2&&right<2&&rounds<16){
                var game=Open(a,b,seed+rounds++);
                int ticks=0;
                while(!game.finished&&ticks++<6500)game.Spectate();
                if(!game.finished)throw new InvalidOperationException("Trial exceeded round length");
                time+=ticks;
                if(game.winner>0)left++;
                if(game.winner<0)right++;
            }
            return left==2?1:right==2?-1:0;
        }
        public MatchTrials(Fighter first,Fighter second){
            const int half=Samples/2;
            var sequence=new char[Samples];
            var duration=new int[half];var outcome=new int[half];
            for(int i=0;i<half;i++){
                int seed=Seed(first.number,second.number,i);
                for(int side=0;side<2;side++){
                    int elapsed,count;
                    int win=side==0?Play(first,second,seed,out elapsed,out count):-Play(second,first,seed,out elapsed,out count);
                    rounds+=count;
                    if(side==0){duration[i]=elapsed;outcome[i]=win;}
                    sequence[i*2+side]=win==1?'a':win==-1?'b':'d';
                    if(win==1)wins++;else if(win==-1)losses++;else draws++;
                }
            }
            results=new string(sequence);
            // Choose a full match near the median duration for the leading side.
            // Tied trials retain the median across both winners.
            int leader=Math.Sign(wins-losses);
            var sorted=(int[])duration.Clone();Array.Sort(sorted);
            int delta=int.MaxValue,choice=0;
            for(int i=0;i<half;i++){
                int distance=Math.Abs(duration[i]-sorted[half/2]);
                if(leader!=0&&outcome[i]!=leader)distance+=1000000;
                if(distance<delta){delta=distance;choice=i;}
            }
            replaySeed=Seed(first.number,second.number,choice);
        }
    }
}
