using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Gladiators
{
    public sealed partial class BattleArena
    {
        internal Duel Match => duel;
        internal bool PilotPair => left.fighter.id==3 && right.fighter.id==1 && !duel.left.disarmed && !duel.right.disarmed;
        internal int CastCount => book.slots.Length;
        internal string Billing(int number) => roster.fighters[book.slots[number-1]].title;
        internal void Cast(int a,int b)
        {
            if(a==b || a<1 || b<1 || a>CastCount || b>CastCount)
                throw new ArgumentOutOfRangeException(nameof(a));
            player=book.slots[a-1]; cpu=book.slots[b-1];
            if(arena!=1){arena=1;LoadArena();}
            Choose();
        }
        internal int traces, crossings, deepestSample;
        internal float deepest;
        void MeasureContact(FighterView source,FighterView target)
        {
            var weapon=source.surface;
            if(!weapon.weapon)return;
            var body=target.surface;
            // Same dressed-body distance estimate as FilmStudy. Independent
            // shield tests catch a blade traversing the board near its rim.
            float depth=-body.Trace(weapon.hilt,weapon.mid,weapon.tip,weapon.axe,false,true).gap;
            traces++;
            if(depth>deepest){deepest=depth;deepestSample=duel.JadeTicks;}
            if(body.AcrossGuard(weapon.hilt,weapon.mid,weapon.tip))crossings++;
        }
        internal FighterView Principal(int i) => i==0 ? left : right;
        internal Vector3 Face(int i) => Quaternion.Euler(0,axisAngle,0)*Principal(i).surface.joint[5];
        internal float RingAngle => axisAngle; // World-space orbit reference
        internal void ScreenTest(int seed,bool mute)
        {
            enabled=false;
            high=true; reduced=false;
            // The shared combat model keeps its native 60 Hz contact and root solve.
            // No projected arena, overlay or arcade lighting reaches the HDRP camera.
            StartMatch(false,true,false,true,seed);
            ResetContacts();
            clock=fighterClock=0;traces=crossings=deepestSample=0;deepest=0;
            eye.enabled=false;eye.tag="Untagged";floorPass.enabled=false;
            foreach(var light in lamps)light.enabled=false;
            foreach(var renderer in GetComponentsInChildren<Renderer>(true))
                if(!renderer.transform.IsChildOf(left.root) && !renderer.transform.IsChildOf(right.root))
                    renderer.forceRenderingOff=true;
            fx.muted=mute;
            intro=129;
        }

        internal void ShootFrame(int ticks)
        {
            // A pending strike must be evaluated against the two dressed surfaces
            // at its own instant even if several fixed ticks share a video frame.
            int since=0;
            accumulator=Tick;
            for(int i=0;i<ticks;i++){
                TickDuel();since++;
                if(!jadeReference || duel.PendingFilmHit || i+1==ticks){
                    clock+=since*Tick;
                    Present(since*Tick);
                    if(intro==0 && !duel.finished){
                        MeasureContact(left,right);MeasureContact(right,left);
                    }
                    since=0;
                }
            }
            if(ticks==0)Present(0);
        }
    }

    [DefaultExecutionOrder(100)]
    public sealed partial class JadePlayer : MonoBehaviour
    {
        const int BaseSeed=7139;
        int seed=BaseSeed, warm, finishFrames;
        float tickBalance, time, after;
        bool paused, running;
#if UNITY_EDITOR
        bool compare,replayCheck;
        int probeTicks,fallen;
#endif
        BattleArena actors;
        PrincipalLook viking, samurai;
        Camera lens;
        DepthOfField focus;
        Volume volume;
        internal static string Output => Path.GetFullPath(Path.Combine(Application.dataPath,"../Recordings"));
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Premiere()
        {
            if(!(GraphicsSettings.currentRenderPipeline is HDRenderPipelineAsset)){
                Debug.LogError("Jade: No HDRP asset bound. Check the prepared High Fidelity quality profile.");return;
            }
            var arena=FindAnyObjectByType<BattleArena>();
            if(!arena)arena=new GameObject("Jade Gate | principals").AddComponent<BattleArena>();
            arena.gameObject.AddComponent<JadePlayer>().Run(arena);
        }

        void Run(BattleArena arena)
        {
            actors=arena;
#if UNITY_EDITOR
            string request=Path.Combine(Application.dataPath,"../Logs/Compare.once");
            compare=File.Exists(request);
            if(compare){File.Delete(request);actors.jadeReference=true;}
            string test=Path.Combine(Application.dataPath,"../Logs/Test.once");
            if(File.Exists(test)){File.Delete(test);compare=true;actors.jadeReference=false;}
            // A regular seeded fight has different movement from the fixed
            // contact rehearsal. Exercise both using their real tick paths.
            string replay=Path.Combine(Application.dataPath,"../Logs/ReplayTest.once");
            if(File.Exists(replay)){File.Delete(replay);compare=replayCheck=true;actors.jadeReference=false;}
#endif
            ReadCasting();
            actors.Cast(castA,castB);
            actors.ScreenTest(seed,false);
            Application.runInBackground=true;
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=60;
            QualitySettings.anisotropicFiltering=AnisotropicFiltering.ForceEnable;
            QualitySettings.globalTextureMipmapLimit=0;
            CourtSet.Create();
            LightCourt();TrackSoles();
            actors.ShootFrame(0);
            viking=new PrincipalLook(actors.Principal(0));
            samurai=new PrincipalLook(actors.Principal(1));
            viking.Apply();samurai.Apply();
            Begin(seed,RecordRequested());
            running=true;
            Debug.Log($"Jade: HDRP active, {SystemInfo.graphicsDeviceName}, {SystemInfo.graphicsMemorySize} MB. F2 select fighters, F5 replay, R new seed, Space hold, F8 still, F9 record in editor.");
        }
        void Begin(int next,bool record)
        {
            EndTake();
            seed=next;time=after=tickBalance=0;
            finishFrames=0;warm=18;paused=false;
            actors.ScreenTest(seed,record);
#if UNITY_EDITOR
            actors.Match.rehearsal=compare&&!replayCheck;
#endif
            actors.ShootFrame(0);
            shot=-1;lastExchange=-1;castExchange=0;eventA=eventB=null;
            if(record)Record();
            Ground();SyncProjectiles();Frame(0);
        }
        // Deflections can prolong a close fight beyond the old 100 s cut.
        // Keep editor checks, captures and live replay on the same clock.
        const int MaxTakeSeconds=150;
        void Update()
        {
            if(!running)return;
            if(HandleCasting())return;
            if(Input.GetKeyDown(KeyCode.F5)){Begin(seed,false);return;}
            if(Input.GetKeyDown(KeyCode.R)){Begin(Environment.TickCount,false);return;}
            if(Input.GetKeyDown(KeyCode.Space))paused=!paused;
#if UNITY_EDITOR
            if(Input.GetKeyDown(KeyCode.F9)){Begin(seed,!recording);return;}
#else
            if(Input.GetKeyDown(KeyCode.Escape))Application.Quit();
#endif
            if(Input.GetKeyDown(KeyCode.F8))Still();
            if(stillWarmup>0){stillWarmup--;return;}
            if(warm>0){
                actors.ShootFrame(0);viking.Apply();samurai.Apply();
                warm--;
                return;
            }
#if UNITY_EDITOR
            if(compare){
                for(int k=0;k<10;k++){
                    int count=replayCheck?1:2;
                    actors.ShootFrame(count);probeTicks+=count;
                    if(actors.Match.finished)fallen+=count;
                    if(probeTicks%300==0)Debug.Log($"Jade test {probeTicks} HP {actors.Match.left.hp}/{actors.Match.right.hp} "+actors.ContactSummary());
                    if(fallen<190 && probeTicks<MaxTakeSeconds*60)continue;
                    Debug.Log($"Jade result {probeTicks} winner {actors.Match.winner} traces {actors.traces} shield crossings {actors.crossings} "+actors.ContactSummary());
                    bool baseline=actors.jadeReference;
                    actors.jadeReference=false;probeTicks=fallen=0;compare=baseline;replayCheck=false;
                    Begin(seed,false);
                    break;
                }
                viking.Apply();samurai.Apply();Frame(1f/30);
                return;
            }
#endif
            if(awaitingRead)ReadFrame(); if(paused || warm>0)return;
            float dt=recording?1f/FrameRate:Mathf.Min(1f/15,Time.unscaledDeltaTime);
            // Express the recording clock in ticks so frame pacing cannot affect the take.
            tickBalance+=dt*60;
            int ticks=Mathf.FloorToInt(tickBalance+.00001f);
            if(ticks==0)return;
            tickBalance-=ticks;
            actors.ShootFrame(ticks);
            time+=ticks/60f;
            viking.Apply();samurai.Apply();
            if(actors.Match.finished){
                after+=ticks/60f;
                if(++finishFrames==188 && actors.PilotPair)Debug.Log("Jade contact "+actors.ContactSummary());
                if(finishFrames==1)Debug.Log($"Jade: winner {actors.Match.winner}, {time:F2}s, {CurrentExchange} exchanges, seed {seed}. Traces {actors.traces}, max overlap {actors.deepest*1000:F1} mm at tick {actors.deepestSample}, shield crossings {actors.crossings}");
            }
            Ground();SyncProjectiles();Frame(ticks/60f);
            if(recording)WriteFrame();
            else if(after>3.5f || time>MaxTakeSeconds)Begin(seed,false);
        }
        void OnDestroy()
        {
            running=false;
            EndTake();ReleaseContacts();ReleaseProjectiles();
            viking?.Dispose();samurai?.Dispose();
            if(volume && volume.HasInstantiatedProfile())Destroy(volume.profile);
        }
    }
}
