#if (UNITY_EDITOR || UNITY_STANDALONE_WIN) && !JADE_HDRP
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Stopwatch=System.Diagnostics.Stopwatch;
namespace Gladiators {
    public sealed partial class BattleArena {
        // Hold one dressed pose. Drain the GPU before and after each group of
        // draws. Isolated layer times are diagnostic and are not frame rates.
        IEnumerator RenderStudy(){
            if(duel!=null||armory||verifying)yield break;
            var was=(player,cpu,grade,Application.runInBackground,fx.muted,clock,fighterClock);
            verifying=true;
#if UNITY_EDITOR
            reviewing=true;
#endif
            var pixel=new Texture2D(1,1,TextureFormat.RGBA32,false);
            var archive=new List<(Renderer,bool)>();
            var names=new Dictionary<string,long>();
            bool cinema=Array.IndexOf(Environment.GetCommandLineArgs(),"-studyUhd")>=0;
            bool arcade=Array.IndexOf(Environment.GetCommandLineArgs(),"-studyArcade")>=0;
            bool plains=Array.IndexOf(Environment.GetCommandLineArgs(),"-studyPlains")>=0;
            int width=cinema||arcade?3840:1920,height=cinema||arcade?2160:1080;
            var shape=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,arcade?2:4);
            var thin=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32);
            var flat=RenderTexture.GetTemporary(width,height,0,RenderTextureFormat.ARGB32);
            var old=eye.targetTexture;var prevActive=RenderTexture.active;
            var ms=QualitySettings.antiAliasing;var lights=QualitySettings.pixelLightCount;
            var cascades=QualitySettings.shadowCascades;
            void Hide(string keep){
                foreach(var item in archive){
                    bool on=keep=="all"||(keep!=""&&item.Item1.sharedMaterial.shader.name.IndexOf(keep,StringComparison.OrdinalIgnoreCase)>=0);
                    item.Item1.forceRenderingOff=item.Item2||!on;
                }
            }
            void Drain(){
                var prev=RenderTexture.active;
                Graphics.Blit(eye.targetTexture,flat);
                RenderTexture.active=flat;
                pixel.ReadPixels(new Rect(0,0,1,1),0,0,false);
                RenderTexture.active=prev;
            }
            void Probe(string label){
                eye.Render();Drain();
                var sw=Stopwatch.StartNew();
                for(int i=0;i<8;i++){eye.Render();Graphics.Blit(eye.targetTexture,flat);}
                Drain();sw.Stop();
                Debug.Log($"STAGE_GPU {label} {sw.Elapsed.TotalMilliseconds/8:F2}ms");
            }
            try{
                Application.runInBackground=true;fx.muted=true;
                player=book.slots[12];cpu=book.slots[16];grade=0;Choose();ApplyQuality();
                if(arcade){
                    player=book.slots[plains?100:12];cpu=book.slots[plains?101:13];
                    grade=3;motionUhd=true;filmAtDisplay=false;Choose();ApplyQuality(true);
                    UnityEngine.Random.InitState(7139);
                    StartMatch(false,true,false,false,7139);
                    if(output)output.GetComponent<Camera>().enabled=false;
                }else if(cinema){
                    UnityEngine.Random.InitState(7139);
                    StartMatch(false,true,false,true,7139);
                    if(output)output.GetComponent<Camera>().enabled=false;
                }else StartMatch(false);
                intro=0;eye.enabled=false;
                for(int i=0;i<180;i++){
                    Present(Tick);yield return null;
                    if(i>5&&left.FullMaps&&right.FullMaps)break;
                }
                for(int frame=0;frame<96;frame++){
                    if(!cinema)input=new InputFrame{right=duel.right.x-duel.left.x>1.31f,a=frame==25,d=frame==61,s=frame==94};
                    TickDuel();accumulator=Tick;clock+=Tick;LightRig();Present(Tick);
                    if(frame%10==0)yield return null;
                }
                eye.targetTexture=shape;eye.aspect=16f/9;
                foreach(var actor in new[]{left,right})foreach(var r in actor.root.GetComponentsInChildren<Renderer>()){
                    if(!r.enabled||!r.sharedMaterial||r.forceRenderingOff)continue;
                    var name=r.sharedMaterial.shader.name;
                    var mf=r.GetComponent<MeshFilter>();
                    names.TryGetValue(name,out long verts);
                    names[name]=verts+(mf&&mf.sharedMesh?mf.sharedMesh.vertexCount:0);
                    archive.Add((r,false));
                }
                Debug.Log("STAGE_GPU geometry "+string.Join(" ",names));
                Probe("warm");yield return null;
                Probe("full");yield return null;
                if(arcade){
                    Debug.Log($"STAGE_PAIR {left.fighter.number}/{right.fighter.number} size={width}x{height} msaa={shape.antiAliasing} maps={left.FullMaps&&right.FullMaps}");
                    var shadowMode=lamps[0].shadows;
                    lamps[0].shadows=LightShadows.None;Probe("only shadows off");
                    lamps[0].shadows=shadowMode;
                    eye.targetTexture=thin;eye.allowMSAA=false;Probe("only MSAA off");
                    eye.targetTexture=shape;eye.allowMSAA=true;Probe("full repeat");yield return null;
                }
                var lens=eye.GetComponent<FilmLens>();
                if(lens&&lens.enabled){
                    lens.enabled=false;Probe("without lens");lens.enabled=true;yield return null;
                }
                foreach(var item in archive){
                    if(item.Item1.sharedMaterial.shader.name=="Gladiators/Sculpt")item.Item1.forceRenderingOff=true;
                }
                Probe("without sculpt");Hide("all");yield return null;
                Shader.SetGlobalFloat("_ContactQuality",0);
                Probe("without contact detail");
                Shader.SetGlobalFloat("_ContactQuality",1);yield return null;
                foreach(var actor in new[]{left,right}){
                    actor.root.gameObject.SetActive(false);
                    Probe(actor==left?"right only":"left only");
                    actor.root.gameObject.SetActive(true);yield return null;
                }
                Hide("");Probe("background");yield return null;
                Hide("all");QualitySettings.shadowCascades=0;Probe("single shadow");yield return null;
                lamps[0].shadows=LightShadows.None;Probe("unshadowed");yield return null;
                QualitySettings.pixelLightCount=1;Probe("one light");yield return null;
                eye.targetTexture=thin;eye.allowMSAA=false;Probe("no AA");yield return null;
                eye.targetTexture=shape;eye.allowMSAA=true;QualitySettings.pixelLightCount=lights;
                foreach(var name in names.Keys){Hide(name);Probe(name);yield return null;}
            }finally{
                Hide("all");eye.targetTexture=old;eye.enabled=true;eye.ResetAspect();
                RenderTexture.active=prevActive;
                RenderTexture.ReleaseTemporary(shape);RenderTexture.ReleaseTemporary(thin);
                RenderTexture.ReleaseTemporary(flat);Destroy(pixel);
                (player,cpu,grade,Application.runInBackground,fx.muted,clock,fighterClock)=was;
                QualitySettings.shadowCascades=cascades;
                QualitySettings.pixelLightCount=lights;QualitySettings.antiAliasing=ms;
#if UNITY_EDITOR
                Choose();ApplyQuality();verifying=reviewing=false;Present(0);
#else
                // Process the quit request even in a hidden diagnostic player.
                Application.runInBackground=true;
                Application.Quit(0);
#endif
                Debug.Log("STAGE_GPU end");
            }
        }
    }
}
#endif
