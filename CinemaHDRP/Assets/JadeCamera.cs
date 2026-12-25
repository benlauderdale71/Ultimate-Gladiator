using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Gladiators
{
    public sealed partial class JadePlayer
    {
        int shot, lastExchange;
        int castExchange;
        int CurrentExchange => actors.Match.IsJade ? actors.Match.JadeExchange : castExchange;
        object eventA,eventB;
        float cutTime, pan, zoom;
        Vector3 follow;
        // Keep eyelines on the same side of the action. Cut at the gather before
        // a phrase, never in the middle of a bind. Save the reverse for the end.
        readonly int[] coverage={1,2,4,3,5,2,1,6,4,1,3,5,6,2,4,3,1};
        void Frame(float dt)
        {
            var duel=actors.Match;
            var first=duel.left.attack;var second=duel.right.attack;
            if((first!=null && first!=eventA)||(second!=null && second!=eventB))castExchange++;
            eventA=first;eventB=second;
            int exchange=CurrentExchange;
            bool impact=duel.IsJade?duel.JadeAccent>=.24f:
                (first!=null&&Mathf.Abs(first.age-first.hit)<=7)||
                (second!=null&&Mathf.Abs(second.age-second.hit)<=7);
            var a=actors.Face(0);var b=actors.Face(1);
            var low=actors.Principal(0).root.position;var high=actors.Principal(1).root.position;
            var centre=(low+high)*.5f;
            float gap=Vector3.Distance(low,high);
            int next=shot;
            if(shot<0)next=0;
            else if(duel.finished && after>.82f)next=7;
            else if(!duel.finished && exchange>0 && lastExchange!=exchange &&
                time-cutTime>1.72f && !impact && actors.LooseWeaponCue==0){
                next=coverage[(exchange-1)%coverage.Length];
                if(next==shot)next=1+(next%6);
                lastExchange=exchange;
            }
            bool edit=shot!=next;
            if(edit){
                cutTime=time;shot=next;
                HDCamera.GetOrCreate(lens).Reset();
                Debug.Log($"Jade: t={time:F2} shot={shot} exchange={exchange} {duel.JadeBeat} gap={gap:F2}");
            }
            float since=time-cutTime,ease=1-Mathf.Exp(-.55f*since);
            float yaw=0,height=1.1f,rad=3.45f,fov=37,aim=1.05f,bias=0;
            switch(shot){
                case 0: // crane down from the ridge
                    yaw=-21+18*ease;height=2.32f-1.6f*ease;rad=5.35f-1.26f*ease;aim=1.14f-.05f*ease;fov=43;break;
                case 1: yaw=-24+18*ease;height=.68f+.26f*ease;rad=3.83f-.38f*ease;fov=40;break;
                case 2: yaw=46-17*ease;height=1.49f+.19f*ease;rad=3.54f;fov=32;aim=1.32f;bias=.11f;break;
                case 3: yaw=-48+9*ease;height=1.64f-.18f*ease;rad=3.5f;fov=32;aim=1.32f;bias=-.12f;break;
                case 4: yaw=18-29*ease;height=3.48f-.67f*ease;rad=3.03f;aim=.91f;fov=40;break;
                case 5: yaw=8+20*ease;height=.44f+.48f*ease;rad=3.28f+.43f*ease;aim=1.03f;fov=43;break;
                case 6: yaw=-12+21*ease;height=1.32f;rad=3.28f-.25f*ease;aim=1.31f;fov=32;break;
                case 7: yaw=duel.winner>0?12+18*ease:-12-18*ease;height=.73f+.43f*ease;rad=4.45f-.89f*ease;aim=.96f+.13f*ease;fov=38;bias=duel.winner>0?-.26f:.26f;break;
            }
            Vector3 mid=Vector3.Lerp(centre,(a+b)*.5f,.41f)+(high-low)*bias;
            mid.y=aim+(shot==2||shot==3||shot==6?Mathf.Clamp(((a.y+b.y)*.5f-1.63f)*.58f,-.29f,.18f):0);
            // Widen just long enough to retain the loose weapon through
            // touchdown. The move itself continues at the normal tick rate.
            float release=actors.LooseWeaponCue;
            mid.y=Mathf.Lerp(mid.y,.91f,release);
            rad=Mathf.Lerp(rad,Mathf.Max(rad,4.19f),release);
            fov=Mathf.Lerp(fov,Mathf.Max(fov,39),release);
            float span=1-Mathf.Exp(-dt*6.5f);
            float width=Mathf.Max(1.96f,gap+1.12f);
            float distance=Mathf.Max(rad,width/(2*1.77778f*Mathf.Tan(fov*.5f*Mathf.Deg2Rad)));
            if(edit){follow=mid;pan=actors.RingAngle;zoom=distance;}
            follow=Vector3.Lerp(follow,mid,span);
            pan=Mathf.LerpAngle(pan,actors.RingAngle,1-Mathf.Exp(-dt*4));
            zoom=Mathf.Lerp(zoom,distance,span);
            Vector3 pos=follow+Quaternion.Euler(0,pan+yaw,0)*Vector3.back*zoom;
            pos.y=height;
            lens.transform.SetPositionAndRotation(pos,Quaternion.LookRotation(follow-pos,Vector3.up));
            lens.fieldOfView=fov;
            float depth=Vector3.Distance(pos,follow);
            focus.nearFocusStart.Override(.12f);
            focus.nearFocusEnd.Override(Mathf.Max(.25f,depth-gap*.55f-.68f));
            focus.farFocusStart.Override(depth+gap*.56f+1.13f);
            focus.farFocusEnd.Override(depth+(shot==0?48f:shot==4?34f:23f));
        }

        static Light Sun(string title,Vector3 angles,Color color,float lux,bool shadow)
        {
            var lamp=new GameObject(title).AddComponent<Light>();
            lamp.type=LightType.Directional;
            var hd=lamp.GetComponent<HDAdditionalLightData>()??lamp.gameObject.AddComponent<HDAdditionalLightData>();
            lamp.transform.rotation=Quaternion.Euler(angles);
            lamp.color=color;lamp.lightUnit=LightUnit.Lux;lamp.intensity=lux;
            lamp.shadows=shadow?LightShadows.Soft:LightShadows.None;
            hd.useContactShadow.useOverride=true;hd.useContactShadow.@override=shadow;
            if(shadow){hd.angularDiameter=1.7f;hd.SetShadowResolutionOverride(true);hd.SetShadowResolution(4096);}
            return lamp;
        }
        void LightCourt()
        {
            lens=new GameObject("Jade Gate | unit camera").AddComponent<Camera>();
            lens.tag="MainCamera";lens.allowHDR=true; lens.allowMSAA=false;
            lens.nearClipPlane=.055f;lens.farClipPlane=230; lens.allowDynamicResolution=false;
            var data=lens.GetComponent<HDAdditionalCameraData>()??lens.gameObject.AddComponent<HDAdditionalCameraData>();
            data.clearColorMode=HDAdditionalCameraData.ClearColorMode.Sky;
            data.volumeLayerMask=1;
            data.antialiasing=HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing;
            // CPU skinned fighters and location changes lack a rigid motion
            // vector. Reduce the contribution of obsolete silhouettes.
            data.taaHistorySharpening=.22f;
            data.taaSharpenStrength=.45f;
            volume=new GameObject("Dusk | camera negative").AddComponent<Volume>();
            volume.isGlobal=true;volume.priority=90;
            var p=volume.profile;
            // Rapid reframing and CPU-skinned silhouettes do not share a
            // reliable velocity buffer. Disable the template's full-frame blur.
            p.Add<MotionBlur>().intensity.Override(0f);
            p.Add<VisualEnvironment>().skyType.Override((int)SkyType.Gradient);
            var sky=p.Add<GradientSky>();
            sky.top.Override(new Color(.055f,.13f,.29f));
            sky.middle.Override(new Color(.81f,.53f,.39f));
            sky.bottom.Override(new Color(.24f,.28f,.38f));
            sky.exposure.Override(6.4f);
            var exposure=p.Add<Exposure>();exposure.mode.Override(ExposureMode.Fixed);
            exposure.fixedExposure.Override(7.43f);
            p.Add<Tonemapping>().mode.Override(TonemappingMode.ACES);
            var fog=p.Add<Fog>();fog.enabled.Override(true);
            fog.meanFreePath.Override(58);fog.baseHeight.Override(.65f);fog.maximumHeight.Override(18);
            fog.tint.Override(new Color(.61f,.74f,.96f));
            var grade=p.Add<ColorAdjustments>();
            grade.saturation.Override(-4);grade.contrast.Override(5);
            var vignette=p.Add<Vignette>();vignette.intensity.Override(.21f);vignette.smoothness.Override(.52f);
            var glow=p.Add<Bloom>();glow.intensity.Override(.118f);glow.threshold.Override(1.05f);
            var close=p.Add<ContactShadows>();close.enable.Override(true);close.length.Override(.18f);close.opacity.Override(.82f);
            var contact=p.Add<ScreenSpaceAmbientOcclusion>();contact.intensity.Override(1.13f);contact.radius.Override(.34f);
            focus=p.Add<DepthOfField>();focus.focusMode.Override(DepthOfFieldMode.Manual);
            RenderSettings.sun=Sun("Cool skylight",new Vector3(42,37,0),new Color(.83f,.91f,1),1360,true);
            Sun("Last light on lacquer",new Vector3(26,145,0),new Color(1,.71f,.48f),1000,false);
            Sun("Silk bounce",new Vector3(16,-62,0),new Color(.76f,.85f,1),525,false);
        }
    }
}
