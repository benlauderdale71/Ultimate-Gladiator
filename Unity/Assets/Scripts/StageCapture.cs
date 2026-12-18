#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Media;
using UnityEngine;
using System.Collections;
using System.IO;

namespace Gladiators {
    public sealed partial class BattleArena {
        const string StageKey="Gladiators.StageStudy";
        [MenuItem("Gladiators/Compare stage matchups")]
        static void RecordStages(){
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            SessionState.SetBool(StageKey,true);
            RecordMotion();
        }
        IEnumerator StageStudy(){
            int[] ids={0,6,1,18,3,4,19,5,2,13,9,7,10,11,12,8,17,16,15,14};
            const int w=1600,h=900;
            var logs=Path.GetFullPath(Path.Combine(Application.dataPath,"../Logs"));
            Directory.CreateDirectory(logs);
            var full=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
            var flat=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGB32);
            var shot=new Texture2D(w,h,TextureFormat.RGBA32,false);
            var track=new VideoTrackAttributes{width=w,height=h,frameRate=new MediaRational(60),bitRateMode=VideoBitrateMode.High};
            var previous=RenderTexture.active;
            grade=1;ApplyQuality();fx.muted=true;
            Random.InitState(317);
            try{
                using(var movie=new MediaEncoder(Path.Combine(logs,"StageStudy.mp4"),track)){
                    for(int i=0;i<10;i++){
                        player=ids[2*i];cpu=ids[2*i+1];arena=i%4;
                        LoadArena();Choose();
                        float limit=Time.realtimeSinceStartup+40;
                        while(!(left.FullMaps&&right.FullMaps)&&Time.realtimeSinceStartup<limit){
                            Present(Tick);yield return null;
                        }
                        if(!left.FullMaps||!right.FullMaps)throw new InvalidDataException("Missing stage maps");
                        StartMatch(true);intro=0;
                        duel.left.x=-1.02f;duel.right.x=1.02f;
                        priorL.Reset(duel.left);priorR.Reset(duel.right);
                        fighterClock=clock=0;eye.aspect=16f/9;
                        for(int t=-12;t<108;t++){
                            input=new InputFrame{right=t>=14&&t<25,d=t==28,left=t>=73&&t<83,guard=t>=88};
                            TickDuel();clock+=Tick;LightRig();Present(Tick);
                            if(t<0)continue;
                            eye.targetTexture=full;eye.Render();eye.targetTexture=null;
                            Graphics.Blit(full,flat);RenderTexture.active=flat;
                            shot.ReadPixels(new Rect(0,0,w,h),0,0,false);shot.Apply(false);
                            if(t==8||t==28+left.fighter.normals.d.hit||t==91)
                                File.WriteAllBytes(Path.Combine(logs,$"Stage-{i}-{(t==8?0:t==91?2:1)}.jpg"),shot.EncodeToJPG(97));
                            RenderTexture.active=previous;
                            if(!movie.AddFrame(shot))throw new InvalidDataException("Stage frame "+t);
                            if(t%12==0)yield return null;
                        }
                        Debug.Log($"STAGE {i} fighters={player},{cpu} venue={arena}");
                    }
                }
                Debug.Log("STAGE_STUDY_COMPLETE");
            }finally{
                eye.targetTexture=null;eye.ResetAspect();RenderTexture.active=previous;
                RenderTexture.ReleaseTemporary(full);RenderTexture.ReleaseTemporary(flat);Destroy(shot);
                EditorApplication.ExitPlaymode();
            }
        }
    }
}
#endif
