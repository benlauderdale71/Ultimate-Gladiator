#if UNITY_STANDALONE_WIN || UNITY_EDITOR
using UnityEngine;
using System.Collections;
using System;
using Timer=System.Diagnostics.Stopwatch;
namespace Gladiators {
    public sealed partial class BattleArena {
        // Native, rendered frames. Use a fixed input tape and one combat tick
        // per presentation for repeatable GPU and CPU workloads on every run.
        // Standalone tests include offscreen draw, resolve and queue stalls,
        // with the operating system's display wait and menu excluded.
        internal static bool timing;
        long lateSample,nextUpdate;
        void LateUpdate(){
            if(timing)lateSample=Now();
        }
        float referenceFrameFit;
        int fullShots,priorTight,nowTight;
        // Reconstruct the previous framing from the same camera and pose.
        // Measure both fighters against the 5.3% matte plus a 4% safety strip.
        void RecordFraming(Vector3 camera,Quaternion view,float legacyFit,float current,bool cut,float dt){
            float req=Mathf.Min(87,2*Mathf.Atan(legacyFit)*Mathf.Rad2Deg);
            referenceFrameFit=cut?req:Mathf.Max(req,referenceFrameFit-3.2f*dt);
            float previous=Mathf.Tan(.5f*referenceFrameFit*Mathf.Deg2Rad);
            float worst=0;
            for(int k=0;k<4;k++){
                var p=view*((k<2?left:right).Sole(k%2)-camera);
                worst=Mathf.Max(worst,-p.y/Mathf.Max(.001f,p.z));
            }
            fullShots++;
            if(worst>previous*.814f)priorTight++;
            if(worst>current*.814f)nowTight++;
        }
        internal static long startSample,modelTime,contactTime;
        static long Now()=>Timer.GetTimestamp();
        static double Ms(long n)=>n*1000d/Timer.Frequency;
        IEnumerator FrameTest(){
#if UNITY_EDITOR
            var was=(player,cpu,grade,Application.runInBackground,fx.muted,Application.targetFrameRate,QualitySettings.vSyncCount,clock,fighterClock);
#endif
            var rng=UnityEngine.Random.state;
            bool passed=true;
            bool eyeWasEnabled=eye.enabled;
            RenderTexture stage=null,resolve=null;
            var prevTarget=eye.targetTexture;
            var prevActive=RenderTexture.active;
            float prevAspect=eye.aspect;
            var args=Environment.GetCommandLineArgs();
            int samples=240;
            bool showTape=Array.IndexOf(args,"-exchangeTape")>=0;
            Texture2D tape=null;
            RenderTexture frameCopy=null;
            string folder=null;
            // Optional continuous UHD run. Use real elapsed time, including the
            // cost of loading successive duels. Never pad a trace with a
            // motionless victory pose. The normal comparison tape is unchanged.
            int seconds=0,soakIndex=Array.IndexOf(args,"-uhdSeconds");
            if(!Application.isEditor&&soakIndex>=0&&soakIndex+1<args.Length&&
                int.TryParse(args[soakIndex+1],out int requested))seconds=Mathf.Clamp(requested,10,1800);
            bool soak=seconds>0;
            bool testMotion=Array.IndexOf(args,"-motionUhd")>=0;
            bool arcadeUhd=Array.IndexOf(args,"-arcadeUhd")>=0&&!soak&&!Application.isEditor;
            // Additional first-exchange test. Use each slot exactly once, load
            // full maps, and retain a reduced proof outside the measured interval.
            bool rosterRun=Array.IndexOf(args,"-roster4k")>=0&&arcadeUhd&&!soak;
            bool rosterFilm=rosterRun&&Array.IndexOf(args,"-rosterFilm")>=0;
            int rangeFlag=Array.IndexOf(args,"-rosterFrom"),rangeStart=0;
            if(rosterRun&&rangeFlag>=0&&rangeFlag+1<args.Length&&int.TryParse(args[rangeFlag+1],out int from))
                rangeStart=Mathf.Clamp(from,0,56);
            int lastIndex=Array.IndexOf(args,"-rosterLast"),rangeEnd=56;
            if(rosterRun&&lastIndex>=0&&(lastIndex+1>=args.Length||
               !int.TryParse(args[lastIndex+1],out rangeEnd)||rangeEnd<rangeStart||rangeEnd>56))
                throw new ArgumentException("Invalid last roster pair");
            bool savedMotion=motionUhd;
            // An occluded or hidden Windows swap chain may skip the entire
            // camera. For a standalone test demand a real off-screen draw and
            // resolve every sample. Export a proof outside each timed range.
            bool offscreen=!Application.isEditor && Array.IndexOf(args,"-cpuOnly")<0;
            void Render(){
                if(!offscreen)return;
                var saved=RenderTexture.active;
                eye.Render();
                Graphics.Blit(eye.targetTexture,resolve);
                RenderTexture.active=saved;
            }
            bool ReadProof(int pass){
                var old=RenderTexture.active;
                var thumbnail=rosterRun?RenderTexture.GetTemporary(640,360,0,RenderTextureFormat.ARGB32):null;
                var proof=thumbnail?thumbnail:resolve;
                var picture=new Texture2D(proof.width,proof.height,TextureFormat.RGB24,false);
                try{
                    if(thumbnail)Graphics.Blit(resolve,thumbnail);
                    RenderTexture.active=proof;
                    picture.ReadPixels(new Rect(0,0,proof.width,proof.height),0,0,false);
                    var rgb=picture.GetRawTextureData<byte>();
                    int light=0;
                    for(int k=0;k<rgb.Length;k+=261)if(rgb[k]>80)light++;
                    var log=Application.consoleLogPath;
                    if(!string.IsNullOrEmpty(log))
                        System.IO.File.WriteAllBytes(System.IO.Path.ChangeExtension(log,rosterRun?"pair-"+left.fighter.number+".png":pass==0?"arcade.png":pass==1?"simulation.png":"native.png"),picture.EncodeToPNG());
                    return light>100;
                }finally{RenderTexture.active=old;Destroy(picture);if(thumbnail)RenderTexture.ReleaseTemporary(thumbnail);}
            }
            int flag=Array.IndexOf(args,"-frameCountTest");
            if(flag>=0&&flag+1<args.Length&&int.TryParse(args[flag+1],out int frames))samples=Mathf.Clamp(frames,90,1800);
            int first=Array.IndexOf(args,"-testMonk")>=0?49:13,second=17;
            if(Array.IndexOf(args,"-testSpartan")>=0){first=1;second=2;}
            if(Array.IndexOf(args,"-testSumo")>=0){first=51;second=49;}
            if(Array.IndexOf(args,"-testSeal")>=0){first=71;second=74;}
            if(soak)samples=seconds*500;
            if(showTape){
                if(soak||rosterRun||!arcadeUhd||!offscreen)throw new InvalidOperationException("Use the Arcade UHD capture path");
                folder=System.IO.Path.ChangeExtension(Application.consoleLogPath,"frames");
                System.IO.Directory.CreateDirectory(folder);
                tape=new Texture2D(1280,720,TextureFormat.RGB24,false);
                frameCopy=RenderTexture.GetTemporary(1280,720,0,RenderTextureFormat.ARGB32);
                if(Array.IndexOf(args,"-testThai")>=0){first=50;second=52;}
            }
            var values=new double[samples];
            try{
                verifying=true;fx.muted=true;Application.runInBackground=true;
                for(int pair=rangeStart;pair<(rosterRun?rangeEnd+1:1);pair++){
                    if(rosterRun){
                        if(pair>rangeStart&&(pair-rangeStart)%3==0)yield return Resources.UnloadUnusedAssets();
                        first=pair*2+1;second=first+1;
                        Debug.Log($"ROSTER_PAIR index={pair} first={first} second={second}");
                    }
                    player=book.slots[first-1];cpu=book.slots[second-1];
                    if(rosterRun){
                        motionUhd=testMotion;grade=3;filmAtDisplay=false;
                        Choose();ApplyQuality(true);
                        if(left.fighter.number!=first||right.fighter.number!=second)
                            throw new InvalidOperationException("Unexpected roster pair");
                        yield return null;
                    }else{grade=0;Choose();ApplyQuality();}
                    Debug.Log($"FRAME_BEGIN {SystemInfo.graphicsDeviceName} {SystemInfo.processorType} {left.fighter.title}/{right.fighter.title} screen={Screen.width}x{Screen.height}");
                    int tests=showTape?1:offscreen&&Screen.width<3840?3:2;
                    for(int i=soak||rosterFilm?1:0;i<(rosterRun?(rosterFilm?2:1):soak?2:tests);i++){
                        bool film=i>0;
                        bool native=i==2;
                        bool fixedUhd=!native&&(film||arcadeUhd);
                        motionUhd=testMotion&&fixedUhd;
                        const int seed=7139;
                        UnityEngine.Random.InitState(seed);
                        if(offscreen)eye.targetTexture=uhd;
                        if(!film&&arcadeUhd){filmAtDisplay=false;grade=3;ApplyQuality(true);}
                        StartMatch(false,true,false,film,seed);
                        if(offscreen){
                            eye.enabled=false;
                            if(native){
                                // Take the live F12 path, including the quality
                                // and shadow settings used with Auto + F5.
                                filmAtDisplay=true;grade=3;ApplyQuality(true);
                                if(!FullDisplay||uhd)passed=false;
                            }
                            if(!fixedUhd){
                                if(stage)RenderTexture.ReleaseTemporary(stage);
                                stage=RenderTexture.GetTemporary(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
                                eye.targetTexture=stage;
                            }else if(output)output.GetComponent<Camera>().enabled=false;
                            if(resolve)RenderTexture.ReleaseTemporary(resolve);
                            resolve=RenderTexture.GetTemporary(eye.targetTexture.width,eye.targetTexture.height,0,RenderTextureFormat.ARGB32);
                            eye.aspect=(float)resolve.width/resolve.height;
                        }
                        // Keep full textures, shadow map, all geometry and full-screen passes.
                        // Remove only the display wait, so the test can show headroom.
                        QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;
                        for(int wait=0;wait<600;wait++){
                            LightRig();Present(Tick);Render();yield return null;
                            if(wait>30&&left.MapsReady&&right.MapsReady)break;
                        }
                        if(!left.FullMaps||!right.FullMaps||reduced||!high||fixedUhd&&(!uhd||uhd!=eye.targetTexture||uhd.width!=3840||uhd.height!=2160))passed=false;
                        intro=0;clock=fighterClock=0;
                        long totalCPU=0,last=0,draw=0,started=0;int contacts=0,restarts=0;
                        int nextMarker=60;
                        var gpu=new double[samples];
                        var times=new FrameTiming[1];
                        ulong previousStamp=0;
                        int measured=0;
                        bool gpuEnabled=!showTape&&FrameTimingManager.IsFeatureEnabled();
                        double longest=0,updateAtPeak=0,submitAtPeak=0,presentAtPeak=0;
                        int peakFrame=0,peakShot=0,stalls=0;
                        modelTime=contactTime=0;
                        timing=true;referenceFrameFit=0;
                        duel.OnContact+=hit=>{
                            contacts++;
                            if(showTape)Debug.Log($"EXCHANGE_CONTACT {hit.source.fighter.number} move={hit.move} blocked={hit.blocked} damage={hit.damage} response={FighterView.ReactionWindow(hit,false)}");
                        };
                        // Capture the first cut window without formatting or logging on timed frames.
                        var window=soak?new (int shot,int hits,int collections,double total,double update,double submit,double wait,double model,double contact)[15]:null;
                        var waits=soak?new (double late,double present,double resume)[window.Length]:null;
                        int chain=-1,route=0;
                        for(int frame=-24;frame<samples;frame++){
                            if(frame==0){left.ResetCosts();right.ResetCosts();fullShots=priorTight=nowTight=0;modelTime=contactTime=0;started=last=Now();}
                            long begin=Now(),modelsBefore=modelTime,contactsBefore=contactTime;
                            if(soak&&duel.finished){
                                int nextSeed=seed+(++restarts);
                                UnityEngine.Random.InitState(nextSeed);
                                StartMatch(false,true,false,true,nextSeed);
                                duel.OnContact+=hit=>contacts++;
                                intro=0;eye.enabled=false;
                                if(output)output.GetComponent<Camera>().enabled=false;
                                QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;
                            }
                            if(soak&&(!uhd||eye.targetTexture!=uhd||uhd.antiAliasing!=UhdSamples||!high||reduced||
                               !left.FullMaps||!right.FullMaps))passed=false;
                            if(!film){
                                var p=duel.left;
                                bool advance=duel.right.x-p.x>1.31f;
                                int n=(frame+24)%102;
                                input=new InputFrame{right=advance,a=!advance&&n==25,d=!advance&&n==61,s=!advance&&n==94};
                                if(showTape){
                                    input=default;
                                    if(!stopped){
                                        if(chain<0){
                                            input.right=advance;
                                            if(!advance&&p.stun==0&&p.attack==null)chain=0;
                                        }
                                        if(chain>=0){
                                            int beat=chain++;
                                            if(beat==0||beat==9||beat==18){
                                                string keys=route%4==0?"asd":route%4==1?"saf":route%4==2?"daf":"asf";
                                                input.AddPress("asdf".IndexOf(keys[beat/9]),0);
                                            }
                                            if(beat>=30&&beat<40)input.guard=true;
                                            if(beat>=42){route++;chain=-1;}
                                        }
                                    }
                                }
                            }
                            TickDuel();accumulator=Tick;clock+=Tick;
                            LightRig();Present(Tick);
                            long drawBegin=Now();
                            if(frame>=0)totalCPU+=drawBegin-begin;
                            Render();
                            long submitted=Now();
                            if(frame>=0)draw+=submitted-drawBegin;
                            if(gpuEnabled)FrameTimingManager.CaptureFrameTimings();
                            if(showTape&&frame>=0){
                                var active=RenderTexture.active;
                                if(first==51)Debug.Log($"EXCHANGE_FIT frame={frame} {left.FitReport()}");
                                Graphics.Blit(resolve,frameCopy);
                                RenderTexture.active=frameCopy;
                                tape.ReadPixels(new Rect(0,0,1280,720),0,0,false);
                                RenderTexture.active=active;
                                System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder,frame.ToString("D4")+".jpg"),tape.EncodeToJPG(96));
                            }
                            yield return null;
                            if(frame<0)continue;
                            var end=Now();values[frame]=Ms(end-last);last=end;
                            if(soak&&frame>=80&&frame<95)
                                window[frame-80]=(take,contacts,GC.CollectionCount(0),values[frame],Ms(drawBegin-begin),
                                    Ms(submitted-drawBegin),Ms(end-submitted),Ms(modelTime-modelsBefore),Ms(contactTime-contactsBefore));
                            // Split the coroutine wait without forcing a GPU fence.
                            // The middle interval includes engine work and scheduling.
                            if(soak&&frame>=80&&frame<95&&submitted<=lateSample&&lateSample<=nextUpdate&&nextUpdate<=end)
                                waits[frame-80]=(Ms(lateSample-submitted),Ms(nextUpdate-lateSample),Ms(end-nextUpdate));
                            if(gpuEnabled&&frame>=4&&FrameTimingManager.GetLatestTimings(1,times)>0&&
                               (times[0].frameStartTimestamp==0||times[0].frameStartTimestamp!=previousStamp)&&times[0].gpuFrameTime>0){
                                previousStamp=times[0].frameStartTimestamp;gpu[measured++]=times[0].gpuFrameTime;
                            }
                            if(values[frame]>100)stalls++;
                            if(values[frame]>longest){
                                longest=values[frame];peakFrame=frame;peakShot=take;
                                updateAtPeak=Ms(drawBegin-begin);submitAtPeak=Ms(submitted-drawBegin);
                                presentAtPeak=Ms(end-submitted);
                            }
                            if(soak){
                                double elapsed=Ms(end-started)*.001;
                                if(elapsed>=nextMarker){
                                    Debug.Log($"UHD_MINUTE seconds={nextMarker} frames={frame+1} hits={contacts} restarts={restarts}");
                                    nextMarker+=60;
                                }
                                if(elapsed>=seconds){samples=frame+1;break;}
                            }
                        }
                        timing=false;
                        if(soak)for(int j=0;j<window.Length&&j+80<samples;j++){
                            var w=window[j];
                            var phase=waits[j];
                            Debug.Log(FormattableString.Invariant($"FRAME_WAIT frame={j+80} to_late={phase.late:F3} between={phase.present:F3} resume={phase.resume:F3}"));
                            Debug.Log(FormattableString.Invariant($"FRAME_WINDOW frame={j+80} shot={w.shot} hits={w.hits} gc={w.collections} ms={w.total:F3} update={w.update:F3} submit={w.submit:F3} yield={w.wait:F3} model={w.model:F3} contact={w.contact:F3}"));
                        }
                        if(film)Debug.Log($"FRAMING shots={fullShots} before={priorTight} now={nowTight}");
                        if(!showTape){
                            Debug.Log(FormattableString.Invariant($"FRAME_PEAK frame={peakFrame} shot={peakShot} ms={longest:F3} update={updateAtPeak:F3} submit={submitAtPeak:F3} yield={presentAtPeak:F3} over100={stalls}"));
                            left.ReportCosts(samples);right.ReportCosts(samples);
                            Array.Sort(gpu,0,measured);
                            Debug.Log(FormattableString.Invariant($"GPU_TIMING enabled={gpuEnabled} samples={measured} median_ms={gpu[measured/2]:F3} p95_ms={gpu[Math.Max(0,measured-1)*95/100]:F3}"));
                        }
                        int renderSamples=eye.targetTexture?eye.targetTexture.antiAliasing:Mathf.Max(1,QualitySettings.antiAliasing);
                        if(offscreen&&(renderSamples!=UhdSamples||!ReadProof(i)))passed=false;
                        if(soak){
                            double elapsed=Ms(last-started)*.001;
                            if(elapsed<seconds||contacts==0||(seconds>=600&&restarts==0))passed=false;
                            Debug.Log(FormattableString.Invariant($"UHD_DURATION seconds={elapsed:F3} restarts={restarts}"));
                            Array.Resize(ref values,samples);
                        }
                        // Readback and JPEG time invalidate a timing sample.
                        if(showTape){Debug.Log($"EXCHANGE_CAPTURE frames={samples} contacts={contacts}");continue;}
                        Array.Sort(values);double total=0;int late=0;
                        foreach(double t in values){total+=t;if(t>1000d/60)late++;}
                        double average=samples*1000d/total;
                        Debug.Log(FormattableString.Invariant($"FRAME_RESULT forced_draw={offscreen} mode={(native?"SimDisplay":film?"Simulation":"Arcade")} size={Resolution} samples={samples} fps={average:F2} median_ms={values[samples/2]:F2} p95_ms={values[(samples-1)*95/100]:F2} p99_ms={values[(samples-1)*99/100]:F2} worst_ms={values[samples-1]:F2} over_16ms={late} update_ms={Ms(totalCPU)/samples:F2} model_ms={Ms(modelTime)/samples:F2} contact_ms={Ms(contactTime)/samples:F2} draw_submit_ms={Ms(draw)/samples:F2} hits={contacts} full_maps={left.FullMaps&&right.FullMaps} reduced={reduced} msaa={renderSamples} requested_msaa={QualitySettings.antiAliasing}"));
                    }
                }
            }finally{
                if(frameCopy)RenderTexture.ReleaseTemporary(frameCopy);
                if(tape)Destroy(tape);
                timing=false;motionUhd=savedMotion;
                RenderTexture.active=prevActive;
                eye.enabled=eyeWasEnabled;eye.targetTexture=prevTarget;eye.aspect=prevAspect;
                if(stage)RenderTexture.ReleaseTemporary(stage);
                if(resolve)RenderTexture.ReleaseTemporary(resolve);
#if UNITY_EDITOR
                (player,cpu,grade,Application.runInBackground,fx.muted,Application.targetFrameRate,QualitySettings.vSyncCount,clock,fighterClock)=was;
                Choose();ApplyQuality();verifying=false;Present(0);
#endif
                UnityEngine.Random.state=rng;
                Debug.Log("FRAME_END full_quality="+passed);
#if !UNITY_EDITOR
                Application.Quit(passed?0:1);
#endif
            }
        }
    }
}
#endif
