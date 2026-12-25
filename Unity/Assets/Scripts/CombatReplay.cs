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
        const string RosterKey="Gladiators.TechniqueStudy";
        [MenuItem("Gladiators/Record all 20 techniques")]
        static void RecordRoster(){
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            SessionState.SetBool(RosterKey,true);
            RecordMotion();
        }
        const string ComboKey="Gladiators.ComboStudy";
        [MenuItem("Gladiators/Record combo sequences")]
        static void RecordCombos(){
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            SessionState.SetBool(ComboKey,true);
            RecordMotion();
        }
        // Repeatable gameplay input. One frame per tick, no HUD or slow-down.
        IEnumerator RecordReplay(){
            if(SessionState.GetBool(StageKey,false)){
                SessionState.EraseBool(StageKey);
                yield return StageStudy();yield break;
            }
            bool combos=SessionState.GetBool(ComboKey,false);
            SessionState.EraseBool(ComboKey);
            bool all=SessionState.GetBool(RosterKey,false);
            SessionState.EraseBool(RosterKey);
            const int w=1280,h=720;
            string logs=Path.GetFullPath(Path.Combine(Application.dataPath,"../Logs"));
            Directory.CreateDirectory(logs);
            string file=Path.Combine(logs,(combos?"Combos-":all?"Techniques-":"Combat-")+System.DateTime.Now.ToString("yyyyMMdd-HHmmss")+".mp4");
            var full=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
            var flat=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGB32);
            var shot=new Texture2D(w,h,TextureFormat.RGBA32,false);
            var track=new VideoTrackAttributes{width=w,height=h,frameRate=new MediaRational(60),bitRateMode=VideoBitrateMode.High};
            var prev=RenderTexture.active;
            high=true;fx.muted=true;
            bool complete=false;
            MediaEncoder chapter=null;
            try{
                using(var movie=new MediaEncoder(file,track)){
                    for(int take=0;take<(combos?40:all?20:2);take++){
                        player=take==0?3:1;cpu=take==0?1:3;
                        if(all){
                            player=take;cpu=(take+7)%20;
                            if(take%4==0){
                                chapter?.Dispose();
                                string part=Path.Combine(logs,$"Roster-{take/4+1}.mp4");
                                chapter=new MediaEncoder(part,track);
                            }
                        }
                        if(combos){
                            player=take/2;cpu=(player+7)%20;
                            if(take%4==0){
                                chapter?.Dispose();
                                chapter=new MediaEncoder(Path.Combine(logs,$"Routes-{take/4+1}.mp4"),track);
                            }
                        }
                        Choose();
                        float limit=Time.realtimeSinceStartup+30;
                        while(!(left.FullMaps&&right.FullMaps)&&Time.realtimeSinceStartup<limit){
                            Present(Tick);yield return null;
                        }
                        if(!left.FullMaps||!right.FullMaps)throw new InvalidDataException("Missing full maps");
                        StartMatch(true);intro=0;
                        string keys=null;
                        int hits=0,finish=0;
                        if(combos){
                            keys=left.fighter.combos[take%2].keys;
                            duel.left.x=-.55f;duel.right.x=.55f;
                            priorL.Reset(duel.left);priorR.Reset(duel.right);
                            duel.OnContact+=h=>{hits++;if(h.finisher)finish++;};
                        }
                        if(all){
                            duel.left.x=left.fighter.ranged?-1.55f:-.63f;
                            duel.right.x=-duel.left.x;
                            priorL.Reset(duel.left);priorR.Reset(duel.right);
                        }
                        fighterClock=clock=0;
                        eye.aspect=16f/9;
                        bool primary=false,signature=false;
                        for(int t=-15;t<(combos?96:all?132:300);t++){
                            input.left=t>=18&&t<32;
                            input.right=t>=33&&t<49;
                            input.d=t==51;
                            input.s=t==98;
                            input.a=t==152;
                            input.attackAxis=t==98?-1:t==152?1:0;
                            input.f=t==201;
                            input.authoredReplay=true;
                            if(all)input=new InputFrame{authoredReplay=true,d=t==12,f=t==61};
                            if(combos)input=RouteKey(keys,t-6);
                            TickDuel();clock+=Tick;LightRig();Present(Tick);
                            if(t<0)continue;
                            primary|=duel.left.attack?.key=='d';
                            signature|=duel.left.attack?.key=='f';
                            // Fixed close framing for the short-range route reel.
                            if(combos)eye.orthographicSize=1.274f;
                            eye.targetTexture=full;eye.Render();eye.targetTexture=null;
                            Graphics.Blit(full,flat);
                            RenderTexture.active=flat;
                            shot.ReadPixels(new Rect(0,0,w,h),0,0,false);
                            shot.Apply(false);
                            if(all&&(t==19||t==12+left.fighter.normals.d.hit||t==34||t==61+left.fighter.special.beats[0]))
                                File.WriteAllBytes(Path.Combine(logs,$"Study-{take}-{t}.jpg"),shot.EncodeToJPG(93));
                            if(combos&&(t==9||t==23||t==37||t==53||t==70))
                                File.WriteAllBytes(Path.Combine(logs,$"Chain-{take}-{t}.jpg"),shot.EncodeToJPG(94));
                            if(!all&&!combos&&(t==0||t==57||t==64||t==67||t==104||t==112||t==160||t==214))
                                File.WriteAllBytes(Path.Combine(logs,$"Motion-{take}-{t}.jpg"),shot.EncodeToJPG(96));
                            RenderTexture.active=prev;
                            if(!movie.AddFrame(shot))throw new InvalidDataException("Frame "+t);
                            if(chapter!=null&&!chapter.AddFrame(shot))throw new InvalidDataException("Chapter frame "+t);
                            if(t%10==0)yield return null;
                        }
                        if(combos){
                            Debug.Log($"Combo {player} {keys} hits={hits} finish={finish}");
                            if(hits!=keys.Length||finish!=1)throw new InvalidDataException("Incomplete route "+keys);
                        }
                        if(all)Debug.Log($"Technique {take} primary={primary} signature={signature}");
                    }
                }
                chapter?.Dispose();chapter=null;
                complete=true;
                Debug.Log("GLADIATORS_REPLAY_COMPLETE "+file);
            }finally{
                chapter?.Dispose();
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
