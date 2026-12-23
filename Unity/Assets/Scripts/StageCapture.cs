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
        const string StrikeKey="Gladiators.StrikeStudy";
        [MenuItem("Gladiators/Retake strikes")]
        static void RetakeStrikes(){
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            SessionState.SetBool(StrikeKey,true);
            RecordStages();
        }
        IEnumerator StageStudy(){
            bool strikesOnly=SessionState.GetBool(StrikeKey,false);
            SessionState.EraseBool(StrikeKey);
            for(int id=0;!strikesOnly&&id<20;id++){
                var copy=new FighterView(roster.fighters[id],transform);
                try{copy.ExportClothes();}finally{copy.Dispose();}
                if((id&3)==3)yield return Resources.UnloadUnusedAssets();
                else yield return null;
            }
            if(!strikesOnly)Debug.Log("EXPORTED_WARDROBE 20");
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
                // A stopped Play session can leave the old encoder holding its
                // handle. Only publish a finished recording in the log.
                string movieFile="StageStudy-"+System.DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+".mp4";
                var guardTrack=track;guardTrack.frameRate=new MediaRational(30);
                using(var guards=strikesOnly?null:new MediaEncoder(Path.Combine(logs,"Guards-"+movieFile),guardTrack))
                using(var steps=strikesOnly?null:new MediaEncoder(Path.Combine(logs,"Footwork-"+movieFile),track))
                using(var movie=new MediaEncoder(Path.Combine(logs,movieFile),track)){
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
                        if(strikesOnly){
                            Debug.Log($"STAGE {i} fighters={player},{cpu} venue={arena}");
                            continue;
                        }
                        StartMatch(true);intro=0;
                        duel.left.x=-2.18f;duel.right.x=2.18f;
                        priorL.Reset(duel.left);priorR.Reset(duel.right);
                        fighterClock=clock=0;stopped=false;
                        for(int t=-12;t<96;t++){
                            bool advance=t>=7&&t<20,retreat=t>=68&&t<82;
                            priorL.Save(duel.left);priorR.Save(duel.right);
                            duel.Step(new InputFrame{right=advance,jump=t==28,left=retreat},
                                      new InputFrame{left=advance,jump=t==32,right=retreat});
                            AdvancePresentation();clock+=Tick;LightRig();Present(Tick);
                            if(t<0)continue;
                            eye.targetTexture=full;eye.Render();eye.targetTexture=null;
                            Graphics.Blit(full,flat);RenderTexture.active=flat;
                            shot.ReadPixels(new Rect(0,0,w,h),0,0,false);shot.Apply(false);
                            if(t==16||t==46||t==72)
                                File.WriteAllBytes(Path.Combine(logs,$"Step-{i}-{(t==16?0:t==46?1:2)}.jpg"),shot.EncodeToJPG(97));
                            RenderTexture.active=previous;
                            if(!steps.AddFrame(shot))throw new InvalidDataException("Footwork frame "+t);
                            if(t%12==0)yield return null;
                        }
                        // Exercise the same Standby driver and staggered clip phase
                        // as the selection screen, with no AI or contact reactions.
                        Choose();left.BeginRound();right.BeginRound();
                        fighterClock=clock=0;stopped=false;
                        for(int t=-12;t<150;t++){
                            clock+=2*Tick;LightRig();Present(2*Tick);
                            if(t<0)continue;
                            eye.targetTexture=full;eye.Render();eye.targetTexture=null;
                            Graphics.Blit(full,flat);RenderTexture.active=flat;
                            shot.ReadPixels(new Rect(0,0,w,h),0,0,false);shot.Apply(false);
                            if(t==30||t==96)
                                File.WriteAllBytes(Path.Combine(logs,$"Guard-{i}-{t}.jpg"),shot.EncodeToJPG(97));
                            RenderTexture.active=previous;
                            if(!guards.AddFrame(shot))throw new InvalidDataException("Guard frame "+t);
                            if(t%10==0)yield return null;
                        }
                        Debug.Log($"STAGE {i} fighters={player},{cpu} venue={arena}");
                    }
                }
                if(!strikesOnly)Debug.Log("GUARDS_COMPLETE Guards-"+movieFile);
                if(!strikesOnly)Debug.Log("FOOTWORK_COMPLETE Footwork-"+movieFile);
                Debug.Log("STAGE_STUDY_COMPLETE "+movieFile);
            }finally{
                eye.targetTexture=null;eye.ResetAspect();RenderTexture.active=previous;
                RenderTexture.ReleaseTemporary(full);RenderTexture.ReleaseTemporary(flat);Destroy(shot);
                EditorApplication.ExitPlaymode();
            }
        }
    }
}
#endif
