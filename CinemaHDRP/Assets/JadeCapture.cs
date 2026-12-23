using System;
using System.IO;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Media;
#endif
namespace Gladiators
{
    public sealed partial class JadePlayer
    {
        const int FrameRate=30, Width=3840, Height=2160;
        bool recording,awaitingRead,still;
        int frames;
        RenderTexture master;
        Texture2D pixels;
        string take;
#if UNITY_EDITOR
        MediaEncoder movie;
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
            lens.aspect=16f/9;
            pixels=new Texture2D(Width,Height,TextureFormat.RGBA32,false,false);
        }
        void Record()
        {
#if UNITY_EDITOR
            SetCameraTarget();
            take=Path.Combine(Output,"Jade-Gate-"+DateTime.Now.ToString("yyyyMMdd-HHmmss"));
            var track=new VideoTrackAttributes{width=Width,height=Height,frameRate=new MediaRational(FrameRate),bitRateMode=VideoBitrateMode.High};
            movie=new MediaEncoder(take+".mp4",track);
            frames=0;
            recording=true;
            Debug.Log("Jade: recording 3840 x 2160 at 30 fps to "+take);
#endif
        }
        void Still()
        {
            SetCameraTarget();still=true;
            if(!recording)WriteFrame();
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
            if(frames==0 || frames==96 || frames%150==0 || finishFrames==1){
                File.WriteAllBytes(take+"-"+frames.ToString("D4")+".jpg",pixels.EncodeToJPG(96));
                Debug.Log($"Jade: frame {frames} / {time:F1}s");
            }
            ++frames;
            if(after>=3.15f || time>100){
                EndTake();
                Debug.Log($"Jade: closed {frames} frames at {take}.mp4");
                Begin(seed,false);
            }
#endif
        }
        void EndTake()
        {
            recording=awaitingRead=still=false;
#if UNITY_EDITOR
            movie?.Dispose();movie=null;
#endif
            if(lens){lens.targetTexture=null;lens.ResetAspect();}
            if(master){master.Release();Destroy(master);master=null;}
            if(pixels){Destroy(pixels);pixels=null;}
        }
        void OnGUI()
        {
            if(!master)return;
            var rect=new Rect(0,0,Screen.width,Screen.height);
            GUI.DrawTexture(rect,Texture2D.blackTexture);
            GUI.DrawTexture(rect,master,ScaleMode.ScaleToFit,false,16f/9);
        }
    }
}
