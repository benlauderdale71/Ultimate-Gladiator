#if UNITY_EDITOR && !JADE_HDRP
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEditor;

namespace Gladiators {
    public sealed partial class BattleArena {
        // Publication numbers (one based), displayed frames, deterministic seed.
        // A request is consumed only while the normal selector is idle.
        [InitializeOnLoadMethod]
        static void CinemaReviewStart(){EditorApplication.update+=CinemaReviewPoll;}
        static double nextCinemaReview;
        static void CinemaReviewPoll(){
            if(reviewing||EditorApplication.timeSinceStartup<nextCinemaReview)return;
            nextCinemaReview=EditorApplication.timeSinceStartup+.5;
            if(!Application.isPlaying||!EditorApplication.isPlayingOrWillChangePlaymode||
                EditorApplication.isCompiling||EditorApplication.isUpdating)return;
            const string path="Logs/UhdReview.once";
            if(!File.Exists(path))return;
            var game=FindAnyObjectByType<BattleArena>();
            if(!game||!game.enabled||game.fx==null||game.roster==null||game.duel!=null||
                game.armory||game.verifying||game.history>=0)return;
            string[] args;
            try{
                args=File.ReadAllText(path).Trim().Split(',');
                File.Delete(path);
            }catch(IOException){return;}
            if(args.Length!=4||!int.TryParse(args[0],out var a)||!int.TryParse(args[1],out var b)||
                !int.TryParse(args[2],out var frames)||!int.TryParse(args[3],out var seed)||
                a<1||a>game.book.slots.Length||b<1||b>game.book.slots.Length||frames<1||frames>9999){
                Debug.LogWarning("UHD_REVIEW invalid request. Expected left,right,frames,seed.");
                return;
            }
            game.StartCoroutine(game.CinemaReview(a,b,frames,seed));
        }

        IEnumerator CinemaReview(int a,int b,int frames,int seed){
            const int width=3840,height=2160;
            var settings=(player,cpu,clock,fighterClock,wins,losses,round);
            var control=(paused,practice,dummyGuard,slow,input,accumulator,stopped,distant);
            var state=(watched,Readout,priorL,priorR,click,history,demoAge,intro,result);
            var bg=Application.runInBackground;
            var mute=fx.muted;
            var wasEnabled=eye.enabled;
            var target=eye.targetTexture;
            float aspect=eye.aspect;
            var previousRandom=Random.state;
            string folder="Logs/UHD-"+System.DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");
            Texture2D image=null;
            RenderTexture resolve=null;
            int count=0;
            reviewing=verifying=true;
            try{
                Directory.CreateDirectory(folder);
                Application.runInBackground=true;
                fx.muted=true;eye.enabled=false;
                Random.InitState(seed);
                clock=fighterClock=0;
                player=book.slots[a-1];cpu=book.slots[b-1];
                Choose();StartMatch(false,true,false,true,seed);intro=8;
                // EnterFilm owns the grade-three multisample UHD target.
                // Never upscale a smaller display buffer into this take.
                if(grade!=3||!uhd||uhd.width!=width||uhd.height!=height||eye.targetTexture!=uhd)
                    throw new System.InvalidOperationException("UHD camera target unavailable");
                resolve=RenderTexture.GetTemporary(width,height,0,RenderTextureFormat.ARGB32);
                image=new Texture2D(width,height,TextureFormat.RGB24,false);
                Debug.Log($"UHD_START {folder} {a}/{b} seed={seed} frames={frames} 3840x2160 30fps");
                for(int i=0;i<frames;i++){
                    int span=0;
                    for(int step=0;step<2;step++){
                        TickDuel();span++;
                        // A strike that lands on tick one needs both dressed
                        // poses adjudicated before tick two advances the duel.
                        if(step==0&&!duel.PendingFilmHit)continue;
                        accumulator=Tick*.999f;
                        clock+=Tick*span;
                        Present(Tick*span);span=0;
                    }
                    var active=RenderTexture.active;
                    try{
                        eye.aspect=(float)width/height;
                        eye.Render();
                        Graphics.Blit(uhd,resolve);
                        RenderTexture.active=resolve;
                        image.ReadPixels(new Rect(0,0,width,height),0,0,false);
                    }finally{RenderTexture.active=active;}
                    File.WriteAllBytes(Path.Combine(folder,i.ToString("D4")+".jpg"),image.EncodeToJPG(94));
                    count++;
                    if(count%30==0)Debug.Log($"UHD_FRAME {folder} {count}/{frames}");
                    if(count%3==0)yield return null;
                }
            }finally{
                if(resolve)RenderTexture.ReleaseTemporary(resolve);
                if(image)Destroy(image);
                (player,cpu,clock,fighterClock,wins,losses,round)=settings;
                Application.runInBackground=bg;
                eye.enabled=wasEnabled;
                verifying=reviewing=false;
                try{
                    Choose();
                    eye.targetTexture=target;eye.aspect=aspect;
                    (paused,practice,dummyGuard,slow,input,accumulator,stopped,distant)=control;
                    (watched,Readout,priorL,priorR,click,history,demoAge,intro,result)=state;
                    Present(0);
                }finally{
                    fx.muted=mute;Random.state=previousRandom;
                    Debug.Log($"UHD_END {folder} {count}/{frames}");
                }
            }
        }
    }
}
#endif
