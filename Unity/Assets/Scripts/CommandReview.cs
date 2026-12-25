#if UNITY_EDITOR && !JADE_HDRP
using System;
using System.Collections;
using System.IO;
using UnityEngine;
namespace Gladiators {
    public sealed partial class BattleArena {
        // Find a naturally occurring opening disarm, then replay every tick
        // through both dressed fighters. Nothing here injects a move or a result.
        IEnumerator ReviewDisarms(string request){
            if(duel!=null||armory||verifying)yield break;
            string[] fields=request.Split(':');
            int a=49,b=17,seed=1;
            if(fields.Length>1&&(fields.Length!=4||!int.TryParse(fields[1],out a)||
                !int.TryParse(fields[2],out b)||!int.TryParse(fields[3],out seed)||
                a==b||a<1||a>book.slots.Length||b<1||b>book.slots.Length||seed<=0||seed>int.MaxValue-20000)){
                Debug.LogWarning("Expected disarm or disarm:attacker:defender:initialSeed");yield break;
            }
            var old=(player,cpu,clock,fighterClock,wins,losses,round);
            var flags=(fx.muted,Application.runInBackground);
            int attempts=0,success=0,confirmed=0;
            reviewing=verifying=true;
            try{
                Application.runInBackground=true;fx.muted=true;
                player=book.slots[a-1];cpu=book.slots[b-1];Choose();
                var f=left.fighter;var g=right.fighter;
                Debug.Log($"DISARM_START pair={a}/{b} initial={seed} hz=60");
                for(int i=0;i<20000&&attempts<12&&confirmed==0;i++){
                    if(i%160==0)yield return null;
                    int trial=seed+i;
                    var sim=new Duel(f,g,trial){simulation=true};
                    sim.left.x=-255/110f;sim.right.x=255/110f;
                    bool first=false,opening=false;
                    sim.OnContact+=h=>{
                        if(!first)opening=h.disarmed&&h.source==sim.left;
                        first=true;
                    };
                    while(sim.FilmFrame<250&&!first&&!sim.finished)sim.Watch();
                    if(!opening)continue;
                    attempts++;
                    int actual=-1;
                    for(int repeat=0;repeat<2;repeat++){
                        clock=fighterClock=0;
                        StartMatch(false,true,false,true,trial);intro=129;accumulator=Tick;
                        bool lost=false;int release=-1,unarmed=0;
                        duel.OnContact+=h=>{
                            if(h.disarmed&&h.source==duel.left){lost=true;release=duel.FilmFrame;}
                        };
                        for(int t=0;t<129+sim.FilmFrame+100&&!duel.finished;t++){
                            TickDuel();clock+=Tick;Present(Tick);
                            if(t%14==0)yield return null;
                            if(!lost&&duel.FilmFrame>sim.FilmFrame+3)break;
                            if(!lost||duel.FilmFrame<=release)continue;
                            if(right.Gear.InHand||right.surface.weapon||lostArms.Count==0||
                                !lostArms[0].prop||!lostArms[0].prop.gameObject.activeInHierarchy||
                                duel.right.attack?.technique?.weapon==true)
                                throw new InvalidOperationException("Lost weapon still active or missing");
                            unarmed++;
                            if(unarmed==80)break;
                        }
                        Debug.Log($"DISARM_TRIAL seed={trial} repeat={repeat} headless={sim.FilmFrame} release={release} emptyTicks={unarmed}");
                        if(!lost||unarmed<36)break;
                        if(repeat==0){success=trial;actual=release;}
                        else if(release==actual)confirmed=trial;
                    }
                }
            }finally{
                (player,cpu,clock,fighterClock,wins,losses,round)=old;
                fx.muted=flags.Item1;Application.runInBackground=flags.Item2;
                Choose();reviewing=verifying=false;Present(0);
                Debug.Log($"DISARM_END pair={a}/{b} attempts={attempts} successful={success} replayed={confirmed}");
            }
        }
        // Replay ordinary controls, shader changes and real contact resolution
        // together. No direct pose, health or winner overrides in this review.
        IEnumerator ReviewCommands(){
            if(duel!=null||armory||verifying){Debug.LogWarning("Command review requires the roster");yield break;}
            reviewing=verifying=true;
            string folder="Logs/Exchanges-"+DateTime.Now.ToString("yyyyMMdd-HHmmss");
            Directory.CreateDirectory(folder);
            var oldPlayer=player;var oldCpu=cpu;var oldArena=arena;
            bool muted=fx.muted;bool background=Application.runInBackground;
            int detail=gore;
            IEnumerator Photo(string label){
                yield return new WaitForEndOfFrame();
                var image=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
                var prev=RenderTexture.active;
                try{
                    RenderTexture.active=null;
                    image.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0,false);
                    File.WriteAllBytes(Path.Combine(folder,label+".png"),image.EncodeToPNG());
                }finally{RenderTexture.active=prev;Destroy(image);}
            }
            try{
                fx.muted=true;Application.runInBackground=true;gore=2;
                player=book.slots[48];cpu=book.slots[16];
                if(arena!=1){arena=1;LoadArena();}
                Choose();guideOpen=false;LightRig();Present(Tick);
                showCombinations=false;guideOpen=true;guideSlot=5;yield return Photo("Moves");guideSlot=50;yield return Photo("Links");guideSlot=0;
                showCombinations=true;yield return Photo("Combinations");showCombinations=false;guideOpen=false;
                for(int roundIndex=0;roundIndex<2;roundIndex++){
                    StartMatch(false,roundIndex==0);
                    intro=0;duel.left.x=-.56f;duel.right.x=.56f;
                    priorL.Reset(duel.left);priorR.Reset(duel.right);
                    for(int i=0;i<1500&&!duel.finished;i++){
                        bool strike=duel.right.attack==null&&duel.right.stun==0&&duel.freeze==0;
                        bool advance=duel.right.x-duel.left.x>1.21f;
                        var a=new InputFrame{downPress=i==1,rightPress=i==4,f=i==6&&roundIndex==0};
                        var b=new InputFrame{left=advance,s=strike&&!advance&&(roundIndex==1||i>51)};
                        priorL.Save(duel.left);priorR.Save(duel.right);stopped=duel.freeze>0;
                        duel.Step(a,b);AdvancePresentation();clock+=Tick;accumulator=Tick;
                        if(i%2==0||duel.finished||pendingContacts.Count!=0){
                            Present(Tick*2);
                            if(roundIndex==0&&(i==20||i==36||i==68||i==124||i==190))yield return Photo("Arcade-"+i);
                        }
                        if(i%32==0)yield return null;
                    }
                    if(duel.finished){
                        if(duel.winner>0)wins++;else if(duel.winner<0)losses++;
                        result=105;
                        for(int i=0;i<=105;i++){
                            result=105-i;clock+=Tick;Present(Tick);
                            if(roundIndex==1&&(i==22||i==43||i==82||i==105))yield return Photo("Fall-"+i);
                            if(i%24==0)yield return null;
                        }
                    }
                }
                Debug.Log($"Command review arcade {wins} / {losses}");
                for(int trial=0;trial<2;trial++){
                    StartMatch(false,true,false,true,trial==0?42:7139);
                    intro=0;int last=0;
                    for(int i=0;i<1800&&!duel.finished;i++){
                        TickDuel();accumulator=Tick;clock+=Tick;
                        if(i%2==0||duel.PendingFilmHit||duel.finished){
                            Present(2*Tick);
                            if(last!=scars.Count||i==112||duel.finished){
                                last=scars.Count;
                                yield return Photo("Film-"+trial+"-"+i+"-"+last);
                            }
                        }
                        if(i%24==0)yield return null;
                    }
                    Debug.Log($"Command review seed {trial}, time {duel.FilmFrame}, winner {duel.winner}, scars {scars.Count}, dropped {lostArms.Count}");
                    for(int i=0;i<85;i++){TickDuel();Present(Tick);if(i%15==0)yield return null;}
                    yield return Photo("After-"+trial);
                }
                StartMatch(false);
                if(scars.Count!=0||lostArms.Count!=0)throw new InvalidOperationException("Marks survived a rematch");
            }finally{
                fx.muted=muted;Application.runInBackground=background;gore=detail;
                player=oldPlayer;cpu=oldCpu;
                if(arena!=oldArena){arena=oldArena;LoadArena();}
                guideOpen=showCombinations=false;Choose();reviewing=verifying=false;
            }
            Debug.Log("Posture complete command review folder="+folder);
        }
    }
}
#endif
