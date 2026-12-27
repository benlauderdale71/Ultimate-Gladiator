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
        // Deterministic slices, using the exact same seed/order as the offline table.
        // One slice is a single match, cancellation just discards the partial set.
        internal sealed class Batch {
            internal readonly Fighter first,second;
            internal readonly char[] sequence=new char[Samples];
            internal readonly int[] duration=new int[Samples/2];
            internal int done,wins,losses,draws,rounds;
            internal Batch(Fighter a,Fighter b){first=a;second=b;}
            internal bool Advance(){
                if(done>=Samples)return true;
                int pair=done/2,seed=Seed(first.number,second.number,pair);
                bool reverse=(done&1)!=0;
                int win=Play(reverse?second:first,reverse?first:second,seed,out int elapsed,out int count);
                if(reverse)win=-win;else duration[pair]=elapsed;
                rounds+=count;
                sequence[done++]=win==1?'a':win==-1?'b':'d';
                if(win==1)wins++;else if(win==-1)losses++;else draws++;
                return done==Samples;
            }
            internal Batch Run(){while(!Advance()){}return this;}
        }
        public MatchTrials(Fighter first,Fighter second):this(new Batch(first,second).Run()){}
        internal MatchTrials(Batch batch){
            if(batch.done!=Samples)throw new InvalidOperationException("Incomplete trial");
            var first=batch.first;var second=batch.second;
            const int half=Samples/2;
            var duration=batch.duration;
            results=new string(batch.sequence);
            wins=batch.wins;losses=batch.losses;draws=batch.draws;rounds=batch.rounds;
            // Show one median-duration match in the selected orientation.
            // Replay selection must never depend on who won.
            var sorted=(int[])duration.Clone();Array.Sort(sorted);
            int delta=int.MaxValue,choice=0;
            for(int i=0;i<half;i++){
                int distance=Math.Abs(duration[i]-sorted[half/2]);
                if(distance<delta){delta=distance;choice=i;}
            }
            replaySeed=Seed(first.number,second.number,choice);
        }
    }
}
