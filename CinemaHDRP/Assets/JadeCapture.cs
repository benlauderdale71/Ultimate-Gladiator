using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Media;
#endif
namespace Gladiators
{
    public sealed partial class JadePlayer
    {
        const int FrameRate=60, Width=3840, Height=2160;
        bool recording,awaitingRead,still;
        int stillWarmup;
        int frames;
        RenderTexture master;
        Camera display;
        // HDRP directs the principal camera to the UHD texture. Keep a display
        // camera registered for Game view while OnGUI presents the aspect-fit master.
        Texture2D pixels;
        string take;
#if UNITY_EDITOR
        int reviewFrames;
        MediaEncoder movie;
        JadeSound sound;
        [MenuItem("Gladiators/Record Jade Gate in UHD")]
        static void Film()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            SessionState.SetBool("Jade.Record",true);
            EditorApplication.isPlaying=true;
        }
#endif
        static bool RecordRequested()
        {
#if UNITY_EDITOR
            bool request=SessionState.GetBool("Jade.Record",false);
            SessionState.EraseBool("Jade.Record");
            return request;
#else
            return false;
#endif
        }
        void SetCameraTarget()
        {
            if(master)return;
            Directory.CreateDirectory(Output);
            master=new RenderTexture(Width,Height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB)
                {name="Jade Gate UHD",filterMode=FilterMode.Bilinear,antiAliasing=1,useDynamicScale=false};
            if(!master.Create())throw new InvalidOperationException("Cannot allocate native 4K target");
            lens.targetTexture=master;
            display=new GameObject("Viewfinder").AddComponent<Camera>();
            display.cullingMask=0;display.depth=lens.depth+1;
            var data=display.GetComponent<HDAdditionalCameraData>()??display.gameObject.AddComponent<HDAdditionalCameraData>();
            // Leave the overlay pass on the normal HDRP path so the editor
            // can present IMGUI after the offscreen camera has completed.
            data.clearColorMode=HDAdditionalCameraData.ClearColorMode.Color;
            data.backgroundColorHDR=Color.black;
            data.volumeLayerMask=0;
            data.antialiasing=HDAdditionalCameraData.AntialiasingMode.None;
            display.allowHDR=false;
            lens.aspect=16f/9;
            HDCamera.GetOrCreate(lens).Reset();
            pixels=new Texture2D(Width,Height,TextureFormat.RGBA32,false,false);
        }
        void Record()
        {
#if UNITY_EDITOR
            SetCameraTarget();
            take=Path.Combine(Output,"Jade-Gate-"+DateTime.Now.ToString("yyyyMMdd-HHmmss"));
            var track=new VideoTrackAttributes{width=Width,height=Height,frameRate=new MediaRational(FrameRate),bitRateMode=VideoBitrateMode.High};
            // Optional picture-only review for scrutinizing movement at
            // different playback speeds. Regular recordings keep their mix.
            if(File.Exists("Logs/SilentReview.once")){
                File.Delete("Logs/SilentReview.once");
                movie=new MediaEncoder(take+".mp4",track);
            }else{
                movie=new MediaEncoder(take+".mp4",track,JadeSound.Track);
                sound=new JadeSound(actors.Match,seed,FrameRate);
            }
            frames=0;
            recording=true;
            Debug.Log($"Jade: cast {castA}/{castB} | {actors.Billing(castA)} | {actors.Billing(castB)}");
            Debug.Log("Jade: recording 3840 x 2160 at "+FrameRate+" fps to "+take);
#endif
        }
        void Still()
        {
            if(still)return;
            SetCameraTarget();still=true;
            // Settle the new UHD target on a single pose. During a film
            // the master is already live and the encoder must keep moving.
            if(!recording){stillWarmup=7;WriteFrame();}
        }
        void WriteFrame()
        {
            awaitingRead=true;
        }
        // Read the previous completed SRP frame before changing the pose or camera.
        // No synchronous Camera.Render calls, including when Game view is smaller.
        void ReadFrame()
        {
            awaitingRead=false;
            var old=RenderTexture.active;
            try{
                RenderTexture.active=master;
                pixels.ReadPixels(new Rect(0,0,Width,Height),0,0,false);
                // Unity's media API reads the CPU texture. Keep its uploaded copy in sync.
                pixels.Apply(false,false);
            }finally{RenderTexture.active=old;}
            if(still){
                File.WriteAllBytes(Path.Combine(Output,"Jade-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".jpg"),pixels.EncodeToJPG(97));
                still=false;if(!recording){EndTake();return;}
            }
#if UNITY_EDITOR
            if(!recording)return;
            if(!movie.AddFrame(pixels)){
                EndTake();throw new IOException("Unity failed to write the next UHD frame.");
            }
            if(sound!=null&&!sound.Write(movie,after)){
                EndTake();throw new IOException("Audio encoding failed.");
            }
            if(frames==0 || frames==192 || frames%(3*FrameRate)==0 || finishFrames==1 || finishFrames==160){
                File.WriteAllBytes(take+"-"+frames.ToString("D4")+".jpg",pixels.EncodeToJPG(96));
                Debug.Log($"Jade: frame {frames} / {time:F1}s, health {actors.Match.left.hp} vs {actors.Match.right.hp}");
            }
            ++frames;
            if(after>=3.15f || time>MaxTakeSeconds || (reviewFrames>0 && frames>=reviewFrames)){
                EndTake();
                Debug.Log($"Jade: closed {frames} frames at {take}.mp4");
                Begin(seed,false);
            }
#endif
        }
        void EndTake()
        {
            recording=awaitingRead=still=false;
            stillWarmup=0;
#if UNITY_EDITOR
            reviewFrames=0;
            sound?.Dispose();sound=null;
            movie?.Dispose();movie=null;
#endif
            if(display){display.enabled=false;Destroy(display.gameObject);display=null;}
            if(lens && master){
                lens.targetTexture=null;lens.ResetAspect();
                if(running)HDCamera.GetOrCreate(lens).Reset();
            }
            if(master){master.Release();Destroy(master);master=null;}
            if(pixels){Destroy(pixels);pixels=null;}
        }
        void OnGUI()
        {
            if(casting){DrawCasting();return;}
            if(!master)return;
            var rect=new Rect(0,0,Screen.width,Screen.height);
            GUI.DrawTexture(rect,Texture2D.blackTexture);
            GUI.DrawTexture(rect,master,ScaleMode.ScaleToFit,false,16f/9);
        }
    }
}
