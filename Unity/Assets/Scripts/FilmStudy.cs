#if UNITY_EDITOR
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEditor;

namespace Gladiators {
    public sealed partial class BattleArena {
        const string FilmStudyKey="Gladiators.FilmStudy";
        [MenuItem("Gladiators/Review simulated contacts %&F10")]
        static void ReviewSimulatedContacts(){
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            SessionState.SetBool(FilmStudyKey,true);
            EditorApplication.EnterPlaymode();
        }
        // Record actual meshes with the same camera, clock and contact gate
        // used by F5. Keep the small contact sheets out of the player.
        IEnumerator StudyFights(){
            int[,] pairs={{3,1},{1,3},{26,32},{48,53},{17,18},{0,5}};
            const int w=480,h=270;
            string folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../Logs"));
            var sheet=new Texture2D(w*3,h*3,TextureFormat.RGB24,false);
            var frame=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32);
            var oldTarget=eye.targetTexture;
            var aspect=eye.aspect;
            int errors=0;
            Application.logMessageReceived+=Fault;
            try{
                for(int pair=0;pair<pairs.GetLength(0);pair++){
                    player=pairs[pair,0];cpu=pairs[pair,1];Choose();
                    StartMatch(false,true,false,true,23341+pair);
                    intro=8;
                    int swings=0,landed=0,blocks=0,deep=0,pierced=0,samples=0,stills=0,tick=0,other=0;
                    float worst=0,largestGap=0;
                    void Count(Duel.ContactReport hit){
                        if(hit.ranged)return;
                        var f=hit.source==duel.left?left:right;
                        if(!f.hasStrikePoint){other++;return;}
                        if(hit.blocked)blocks++;else landed++;
                    }
                    duel.OnContact+=Count;
                    void Measure(FighterView f,FighterView enemy){
                        var a=f.surface;
                        if(!a.weapon)return;
                        var t=enemy.surface.Trace(a.hilt,a.mid,a.tip,a.axe,false,true);
                        samples++;worst=Mathf.Min(worst,t.gap);
                        if(t.gap<-.055f)deep++;
                        if(enemy.surface.AcrossGuard(a.hilt,a.mid,a.tip))pierced++;
                        if(f.hasStrikePoint){
                            var strike=enemy.surface.Trace(a.hilt,a.mid,a.tip,a.axe,true);
                            largestGap=Mathf.Max(largestGap,strike.gap);
                        }
                    }
                    void Still(){
                        eye.targetTexture=frame;eye.aspect=w/(float)h;
                        eye.Render();
                        var prev=RenderTexture.active;
                        RenderTexture.active=frame;
                        sheet.ReadPixels(new Rect(0,0,w,h),w*(stills%3),h*(2-stills/3),false);
                        RenderTexture.active=prev;eye.targetTexture=oldTarget;eye.aspect=aspect;
                        stills++;
                    }
                    for(int pre=0;pre<12;pre++){Present(Tick);yield return null;}
                    int views=0;
                    // Reproduce the opening clash at several weapon lengths, and
                    // run the default pairing to the last contact.
                    bool full=pair==0;
                    while(!duel.finished&&tick<(full?5400:440)){
                        int skip=0;
                        do{
                            TickDuel();skip++;tick++;
                            if(duel.left.attack?.age==1&&left.BladeAttack(duel.left.attack))swings++;
                            if(duel.right.attack?.age==1&&right.BladeAttack(duel.right.attack))swings++;
                        }while(skip<2&&!duel.PendingFilmHit&&!duel.finished);
                        accumulator=Tick*.999f;
                        clock+=Tick*skip;Present(Tick*skip);
                        Measure(left,right);Measure(right,left);
                        var a=duel.left.attack??duel.right.attack;
                        if(stills<9&&a!=null&&(a.age==a.hit||a.age==a.hit-5||a.age==a.hit+5||
                            left.hasStrikePoint||right.hasStrikePoint))Still();
                        if(++views%10==0)yield return null;
                    }
                    if(stills>0){
                        while(stills<9)Still();
                        sheet.Apply(false);
                        File.WriteAllBytes(Path.Combine(folder,"Exchange"+pair+".jpg"),sheet.EncodeToJPG(93));
                    }
                    if((full&&(!duel.finished||landed==0))||largestGap>.049f||deep>samples*.02f)errors++;
                    Debug.Log($"FILM_TEST {pair} {left.fighter.title}/{right.fighter.title} ticks={tick} finished={duel.finished} swings={swings} landed={landed} blocked={blocks} other={other} samples={samples} deep={deep} throughShield={pierced} worst={worst:F3} maxContactGap={largestGap:F3}");
                    yield return null;
                }
            }finally{
                Application.logMessageReceived-=Fault;
                eye.targetTexture=oldTarget;eye.aspect=aspect;
                Destroy(sheet);RenderTexture.ReleaseTemporary(frame);
                Debug.Log($"FILM_END errors={errors+faults}");
                EditorApplication.ExitPlaymode();
            }
        }
    }
}
#endif
