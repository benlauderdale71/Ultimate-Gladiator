#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Media;
using UnityEngine;
using System.Collections;
using System.IO;

namespace Gladiators {
    public sealed partial class BattleArena {
        const string ReplayKey="Gladiators.MotionStudy";
        [MenuItem("Gladiators/Record motion study")]
        static void RecordMotion(){
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            SessionState.SetBool(ReplayKey,true);
            EditorApplication.EnterPlaymode();
        }
        // Repeatable gameplay input. One frame per tick, no HUD or slow-down.
        IEnumerator RecordReplay(){
            const int w=1280,h=720;
            string logs=Path.GetFullPath(Path.Combine(Application.dataPath,"../Logs"));
            Directory.CreateDirectory(logs);
            string file=Path.Combine(logs,"Combat-"+System.DateTime.Now.ToString("yyyyMMdd-HHmmss")+".mp4");
            var full=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
            var flat=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGB32);
            var shot=new Texture2D(w,h,TextureFormat.RGBA32,false);
            var track=new VideoTrackAttributes{width=w,height=h,frameRate=new MediaRational(60),bitRateMode=VideoBitrateMode.High};
            var prev=RenderTexture.active;
            high=true;fx.muted=true;
            bool complete=false;
            try{
                using(var movie=new MediaEncoder(file,track)){
                    for(int take=0;take<2;take++){
                        player=take==0?3:1;cpu=take==0?1:3;
                        Choose();
                        float limit=Time.realtimeSinceStartup+30;
                        while(!(left.FullMaps&&right.FullMaps)&&Time.realtimeSinceStartup<limit){
                            Present(Tick);yield return null;
                        }
                        if(!left.FullMaps||!right.FullMaps)throw new InvalidDataException("Missing full maps");
                        StartMatch(true);intro=0;
                        fighterClock=clock=0;
                        eye.aspect=16f/9;
                        for(int t=-15;t<300;t++){
                            input.left=t>=18&&t<32;
                            input.right=t>=33&&t<49;
                            input.d=t==51;
                            input.s=t==98;
                            input.a=t==152;
                            input.attackAxis=t==98?-1:t==152?1:0;
                            input.f=t==201;
                            TickDuel();clock+=Tick;LightRig();Present(Tick);
                            if(t<0)continue;
                            eye.targetTexture=full;eye.Render();eye.targetTexture=null;
                            Graphics.Blit(full,flat);
                            RenderTexture.active=flat;
                            shot.ReadPixels(new Rect(0,0,w,h),0,0,false);
                            shot.Apply(false);
                            if(t==0||t==57||t==64||t==67||t==104||t==112||t==160||t==214)
                                File.WriteAllBytes(Path.Combine(logs,$"Motion-{take}-{t}.jpg"),shot.EncodeToJPG(96));
                            RenderTexture.active=prev;
                            if(!movie.AddFrame(shot))throw new InvalidDataException("Frame "+t);
                            if(t%10==0)yield return null;
                        }
                    }
                }
                complete=true;
                Debug.Log("GLADIATORS_REPLAY_COMPLETE "+file);
            }finally{
                eye.targetTexture=null;eye.ResetAspect();RenderTexture.active=prev;
                RenderTexture.ReleaseTemporary(full);RenderTexture.ReleaseTemporary(flat);
                Destroy(shot);
                if(Application.isBatchMode)EditorApplication.Exit(complete?0:1);
                else EditorApplication.ExitPlaymode();
            }
        }
    }
}
#endif
