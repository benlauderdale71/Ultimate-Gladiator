using UnityEngine;
namespace Gladiators
{
    // Render the actual fighting scene at UHD even in a smaller window.
    // The menu is composed at the display size after the scene is resolved.
    [RequireComponent(typeof(Camera))]
    public sealed class UhdPresenter:MonoBehaviour
    {
        internal RenderTexture frame;
        void OnRenderImage(RenderTexture source,RenderTexture destination){
            Graphics.Blit(frame?frame:source,destination);
        }
    }
    public sealed partial class BattleArena
    {
        RenderTexture uhd;
        bool motionUhd;
        int UhdSamples=>motionUhd?2:4;
        UhdPresenter output;
        internal string Resolution=>uhd?uhd.width+" x "+uhd.height:Screen.width+" x "+Screen.height;
        void CloseUhd(){
            if(output){output.GetComponent<Camera>().enabled=false;Destroy(output.gameObject);output=null;}
            if(uhd){
                if(eye&&eye.targetTexture==uhd){eye.targetTexture=null;eye.ResetAspect();}
                uhd.Release();Destroy(uhd);uhd=null;
            }
        }
        bool OpenUhd(){
            if(uhd&&uhd.antiAliasing==UhdSamples&&uhd.IsCreated())return true;
            if(uhd)CloseUhd();
            if(SystemInfo.maxTextureSize<3840)return false;
            var spec=new RenderTextureDescriptor(3840,2160,RenderTextureFormat.ARGB32,24){
                sRGB=QualitySettings.activeColorSpace==ColorSpace.Linear,msaaSamples=UhdSamples
            };
            spec.msaaSamples=Mathf.Max(1,SystemInfo.GetRenderTextureSupportedMSAASampleCount(spec));
            uhd=new RenderTexture(spec){name="UHD arena",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            if(!uhd.Create()){CloseUhd();return false;}
            eye.targetTexture=uhd;
            eye.aspect=(float)Screen.width/Mathf.Max(1,Screen.height);
            var display=Make("UHD resolve").gameObject.AddComponent<Camera>();
            display.depth=eye.depth+1;
            display.clearFlags=CameraClearFlags.Nothing;
            display.cullingMask=0;
            display.allowMSAA=false;
            display.allowHDR=false;
            output=display.gameObject.AddComponent<UhdPresenter>();
            output.frame=uhd;
            return true;
        }
    }
}
