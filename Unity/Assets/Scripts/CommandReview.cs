#if UNITY_EDITOR && !JADE_HDRP
using System;
using System.Collections;
using System.IO;
using UnityEngine;
namespace Gladiators {
    public sealed partial class BattleArena {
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
                guideOpen=true;guideSlot=5;yield return Photo("Moves");guideSlot=50;yield return Photo("Links");guideSlot=0;guideOpen=false;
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
                guideOpen=false;Choose();reviewing=verifying=false;
            }
            Debug.Log("Posture complete command review folder="+folder);
        }
    }
}
#endif
