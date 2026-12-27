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
                var picture=new Texture2D(resolve.width,resolve.height,TextureFormat.RGB24,false);
                try{
                    RenderTexture.active=resolve;
                    picture.ReadPixels(new Rect(0,0,resolve.width,resolve.height),0,0,false);
                    var rgb=picture.GetRawTextureData<byte>();
                    int light=0;
                    for(int k=0;k<rgb.Length;k+=261)if(rgb[k]>80)light++;
                    var log=Application.consoleLogPath;
                    if(!string.IsNullOrEmpty(log))
                        System.IO.File.WriteAllBytes(System.IO.Path.ChangeExtension(log,pass==0?"arcade.png":pass==1?"simulation.png":"native.png"),picture.EncodeToPNG());
                    return light>100;
                }finally{RenderTexture.active=old;Destroy(picture);}
            }
            int flag=Array.IndexOf(args,"-frameCountTest");
            if(flag>=0&&flag+1<args.Length&&int.TryParse(args[flag+1],out int frames))samples=Mathf.Clamp(frames,90,1800);
            int first=Array.IndexOf(args,"-testMonk")>=0?49:13,second=17;
            if(Array.IndexOf(args,"-testSumo")>=0){first=51;second=49;}
            if(Array.IndexOf(args,"-testSeal")>=0){first=71;second=74;}
            var values=new double[samples];
            try{
                verifying=true;fx.muted=true;Application.runInBackground=true;
                player=book.slots[first-1];cpu=book.slots[second-1];
                grade=0;Choose();ApplyQuality();
                Debug.Log($"FRAME_BEGIN {SystemInfo.graphicsDeviceName} {SystemInfo.processorType} {left.fighter.title}/{right.fighter.title} screen={Screen.width}x{Screen.height}");
                int tests=offscreen&&Screen.width<3840?3:2;
                for(int i=0;i<tests;i++){
                    bool film=i>0;
                    bool native=i==2;
                    const int seed=7139;
                    UnityEngine.Random.InitState(seed);
                    if(offscreen)eye.targetTexture=null;
                    StartMatch(false,true,false,film,seed);
                    if(offscreen){
                        eye.enabled=false;
                        if(native){
                            // Take the live F12 path, including the quality
                            // and shadow settings used with Auto + F5.
                            filmAtDisplay=true;grade=3;ApplyQuality(true);
                            if(!FullDisplay||uhd)passed=false;
                        }
                        if(!film||native){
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
                        if(wait>30&&left.FullMaps&&right.FullMaps)break;
                    }
                    if(!left.FullMaps||!right.FullMaps||reduced||!high||film&&!native&&!uhd)passed=false;
                    intro=0;clock=fighterClock=0;
                    long totalCPU=0,last=0,draw=0;int contacts=0;
                    modelTime=contactTime=0;
                    timing=true;referenceFrameFit=0;
                    duel.OnContact+=hit=>contacts++;
                    for(int frame=-24;frame<samples;frame++){
                        if(frame==0){fullShots=priorTight=nowTight=0;modelTime=contactTime=0;last=Now();}
                        long begin=Now();
                        if(!film){
                            var p=duel.left;
                            bool advance=duel.right.x-p.x>1.31f;
                            int n=(frame+24)%102;
                            input=new InputFrame{right=advance,a=!advance&&n==25,d=!advance&&n==61,s=!advance&&n==94};
                        }
                        TickDuel();accumulator=Tick;clock+=Tick;
                        LightRig();Present(Tick);
                        long drawBegin=Now();
                        if(frame>=0)totalCPU+=drawBegin-begin;
                        Render();
                        if(frame>=0)draw+=Now()-drawBegin;
                        yield return null;
                        if(frame<0)continue;
                        var end=Now();values[frame]=Ms(end-last);last=end;
                    }
                    timing=false;
                    if(film)Debug.Log($"FRAMING shots={fullShots} before={priorTight} now={nowTight}");
                    int renderSamples=eye.targetTexture?eye.targetTexture.antiAliasing:Mathf.Max(1,QualitySettings.antiAliasing);
                    if(offscreen&&(renderSamples!=4||!ReadProof(i)))passed=false;
                    Array.Sort(values);double total=0;int late=0;
                    foreach(double t in values){total+=t;if(t>1000d/60)late++;}
                    double average=samples*1000d/total;
                    Debug.Log(FormattableString.Invariant($"FRAME_RESULT forced_draw={offscreen} mode={(native?"SimDisplay":film?"Simulation":"Arcade")} size={Resolution} samples={samples} fps={average:F2} median_ms={values[samples/2]:F2} p95_ms={values[(samples-1)*95/100]:F2} p99_ms={values[(samples-1)*99/100]:F2} worst_ms={values[samples-1]:F2} over_16ms={late} update_ms={Ms(totalCPU)/samples:F2} model_ms={Ms(modelTime)/samples:F2} contact_ms={Ms(contactTime)/samples:F2} draw_submit_ms={Ms(draw)/samples:F2} hits={contacts} full_maps={left.FullMaps&&right.FullMaps} reduced={reduced} msaa={renderSamples} requested_msaa={QualitySettings.antiAliasing}"));
                }
            }finally{
                timing=false;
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
