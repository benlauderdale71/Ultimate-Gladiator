using UnityEngine;
namespace Gladiators
{
    public sealed partial class BattleArena
    {
        internal int grade,gore=2,round=1,wins,losses,intro,result,zoom,pose,studio,demoClip=6;
        internal bool armory,compare,illustrated,slow,capture=true,repeat,stats,high;
        internal string Readout="";
        internal bool Ended=>duel!=null&&duel.simulation?duel.finished:wins==2||losses==2;
        internal bool Muted=>fx.muted;
        internal int Venue=>arena;
        internal bool Original=>classic[player];
        internal bool Previewing=>demoAge>=0;
        internal bool hideGear;
        internal int demoStep;
        internal float demoSpeed=.58f;
        internal bool ComboPreview=>Previewing&&demoClip>=12;
        internal string SpeedLabel=>demoSpeed==1?"FULL":demoSpeed<.4f?"1/4":"SLOW";
        internal float fps;
        internal string Textures=>illustrated?"Illustrated":Original?"Classic":high&&left.FullMaps?"Full maps":high?"Streaming / optimized":"Optimized";
        readonly bool[] classic=new bool[20];
        // Negated source yaw angles convert the original camera convention to Unity.
        static readonly float[,] angles={
            {.53f,.51f,.97f,.76f,.53f,.53f,.95f,-.32f,-.11f,.53f,.53f,.53f,.23f,.29f,.18f,.53f,.53f,.53f,.53f,.07f},
            {.76f,.76f,1.14f,1.04f,.76f,.76f,.95f,-.31f,1.06f,.76f,.76f,.76f,.23f,.29f,.18f,.67f,.76f,.76f,.76f,1.11f},
            {.84f,1,1.28f,1.19f,1.1f,.89f,1.11f,1.47f,1.1f,.95f,1.11f,1.11f,1.17f,1.51f,1.17f,1.33f,1.11f,1.11f,1.11f,1.17f}
        };
        float ReviewAngle=>angles[zoom,player]*Mathf.Rad2Deg;
        float angle=31,demoAge=-1,demoTotal=1,wait,still,drag;
        bool rotating;
        KeyCode click;
        internal void Action(KeyCode key)=>click=key;
        internal void Select(int id,bool opponent){
            if(duel!=null)return;
            if(opponent){cpu=id;if(player==cpu)player=(player+1)%20;}
            else{player=(id+20)%20;if(player==cpu)cpu=(cpu+1)%20;}
            Choose();demoStep=0;angle=ReviewAngle;still=1.6f;fx.Tone(318+player*11);
        }
        bool Press(KeyCode k)=>Input.GetKeyDown(k)||click==k;
        float sampleTime;
        int samples,lowSamples,fastSamples;
        bool reduced;
        void AutoQuality(){
            if(grade!=0||duel==null||paused||duel.finished||intro>0)return;
            sampleTime+=Time.unscaledDeltaTime;samples++;
            if(sampleTime<.75f)return;
            float measured=samples/sampleTime;
            lowSamples=measured<38?lowSamples+1:0;
            fastSamples=measured>55?fastSamples+1:0;
            sampleTime=0;samples=0;
            if(!reduced&&lowSamples>=2)reduced=true;
            else if(reduced&&fastSamples>=7)reduced=false;
            else return;
            eye.allowMSAA=!reduced;
            QualitySettings.pixelLightCount=reduced?2:4;
        }
        void ApplyQuality(){
            reduced=false;sampleTime=0;samples=lowSamples=fastSamples=0;
            high=grade==1||grade==0&&SystemInfo.graphicsMemorySize>=3500;
            eye.allowMSAA=grade!=2;
            QualitySettings.antiAliasing=grade==1?8:grade==2?0:4;
            QualitySettings.vSyncCount=1;
            QualitySettings.pixelLightCount=grade==2?2:4;
#if UNITY_STANDALONE && !UNITY_EDITOR
            if(grade!=0||Time.frameCount>1){
                int w=grade==2?1280:grade==1?2560:1920;
                if(!Screen.fullScreen)w=Mathf.Min(w,Mathf.Max(960,(int)(Mathf.Min(Display.main.systemWidth,Display.main.systemHeight*16f/9)*.9f)));
                Screen.SetResolution(w,w*9/16,Screen.fullScreenMode);
            }
#endif
        }
        void LightRig(){
            bool fire=armory&&studio==2||!armory&&arena==0;
            bool day=armory&&studio==1||!armory&&arena==2;
            lamps[0].color=fire?new Color(1,.54f,.31f):day?new Color(.93f,.96f,1):new Color(1,.83f,.68f);
            lamps[0].intensity=fire?1.43f+.12f*Mathf.Sin(clock*8):1.38f;
            lamps[1].intensity=fire?.54f:day?1.18f:.76f;
            lamps[2].intensity=fire?1.58f:day?1.04f:1.19f;
            lamps[2].color=day?new Color(.65f,.81f,1):new Color(1,.67f,.41f);
        }
        // Preview the same cancel windows and accelerated links used in Duel.
        static float LinkedTime(float age,int hit,int originalHit){
            if(hit<=0||age>=hit)return age-hit+originalHit;
            // Enter at normal speed, accelerate between contacts and meet
            // recovery at unit speed. Both clip endpoints remain exact.
            float t=Mathf.Clamp01(age/hit);
            return age+(originalHit-hit)*t*t*(3-2*t);
        }
        void PreviewPose(out int clip,out float phase){
            clip=demoClip;
            phase=demoAge/demoTotal;
            if(clip<12)return;
            var keys=left.fighter.combos[clip-12].keys;
            if(demoStep==keys.Length-1)return;
            char key=keys[demoStep];
            clip=4+"asd".IndexOf(key);
            int original=left.fighter.normals.Get(key).hit;
            int hit=demoStep==0?original:Mathf.Min(6,original);
            phase=LinkedTime(demoAge,hit,original)/left.Ticks(clip);
        }
        Combatant demonstrator;
        void StartPreviewMotion(){
            PreviewPose(out int track,out _);
            Fighter f=left.fighter;
            if(demonstrator==null||demonstrator.fighter!=f)demonstrator=new Combatant(f,1);
            Combo end=track>=12?f.combos[track-12]:null;
            char key=end!=null?end.keys[end.keys.Length-1]:"asdef"[track-4];
            var move=key=='e'?f.distance:f.normals.Get(key);
            var a=new Attack{key=key,move=move,finisher=end,special=key=='f'?f.special:null,
                ranged=key=='e'||f.ranged&&(key=='f'||key=='d'),path=demoClip>=12?f.combos[demoClip-12].keys.Substring(0,demoStep+1):key.ToString()};
            a.hit=a.special!=null?f.special.beats[0]:end!=null?Mathf.Min(move.hit,8):
                demoStep==0?move.hit:Mathf.Min(move.hit,6);
            a.total=a.LastBeat+(a.special!=null?a.special.recovery:move.recovery);
            demonstrator.clip=track;
            demonstrator.attack=a;
        }
        void Demo(int clip,int step=0,float carry=0){
            if(step==0&&still<=0&&zoom==0)angle=ReviewAngle;
            demoClip=clip;demoStep=step;demoAge=carry;
            demoTotal=left.Ticks(clip);
            if(clip>=12){
                var keys=left.fighter.combos[clip-12].keys;
                if(step<keys.Length-1){
                    int hit=left.fighter.normals.Get(keys[step]).hit;
                    demoTotal=(step==0?hit:Mathf.Min(hit,6))+3;
                }
            }
            StartPreviewMotion();
            fx.Tone(clip==8?159:235,clip==8?.32f:.09f);
        }
        void AdvanceDemo(float dt){
            if(demoAge<0){if(repeat&&(wait-=dt)<=0)Demo(demoClip);return;}
            demoAge+=dt*60*demoSpeed;
            if(demoAge<demoTotal)return;
            if(ComboPreview&&demoStep+1<left.fighter.combos[demoClip-12].keys.Length)
                Demo(demoClip,demoStep+1,demoAge-demoTotal);
            else{demoAge=-1;wait=.6f;}
        }
        void Preview(float dt){
            if(Press(KeyCode.W))hideGear=!hideGear;
            if(Press(KeyCode.L))demoSpeed=demoSpeed==1?.58f:demoSpeed<.4f?1:.25f;
            if(Press(KeyCode.Y))Demo(12);
            if(Press(KeyCode.B))Demo(13);
            if(Press(KeyCode.U))classic[player]=!classic[player];
            if(Press(KeyCode.K)){pose=(pose+1)%3;repeat=false;demoAge=-1;}
            if(Press(KeyCode.N))studio=(studio+1)%3;
            if(Press(KeyCode.Z)||Input.mouseScrollDelta.y!=0){
                zoom=(zoom+(Input.mouseScrollDelta.y<0?2:1))%3;
                angle=ReviewAngle;still=2.84f;
            }
            if(Press(KeyCode.R)){repeat=!repeat;if(repeat&&demoAge<0)Demo(demoClip);}
            if(Press(KeyCode.A))Demo(4);if(Press(KeyCode.S))Demo(5);if(Press(KeyCode.D))Demo(6);
            if(Press(KeyCode.E))Demo(7);if(Press(KeyCode.F))Demo(8);
            AdvanceDemo(dt);
            if(Input.GetMouseButtonDown(0)&&click==KeyCode.None){rotating=true;drag=Input.mousePosition.x;}
            if(!Input.GetMouseButton(0))rotating=false;
            if(rotating){angle+=(Input.mousePosition.x-drag)*360/Screen.width;drag=Input.mousePosition.x;still=3;}
            else if(!Previewing&&!repeat&&(still-=dt)<0&&zoom==0)angle+=dt*18;
        }
        void Controls(float dt){
            if(Press(KeyCode.M)){fx.muted=!fx.muted;if(!fx.muted)fx.Tone(410);}
            #if UNITY_STANDALONE && !UNITY_EDITOR
            if(Press(KeyCode.F10)){
                grade=1;ApplyQuality();
                Screen.SetResolution(3840,2160,FullScreenMode.FullScreenWindow);
            }
#endif
            if(Press(KeyCode.F11))Screen.fullScreen=!Screen.fullScreen;
            if(Press(KeyCode.I))stats=!stats;
            if(Press(KeyCode.H)){
                gore=(gore+2)%3;
                if(gore==0){left.weaponBlood=right.weaponBlood=0;fx.ClearBlood();}
            }
            if(Press(KeyCode.O)){grade=(grade+1)%3;ApplyQuality();}
            if(Press(KeyCode.C)&&!paused)capture=!capture;
            if(Press(KeyCode.G)){armory=false;illustrated=!illustrated;}
            if(Press(KeyCode.J)&&(duel==null||practice||paused)){arena=(arena+1)%4;LoadArena();}
            if(Press(KeyCode.Escape)){armory=compare=false;Choose();return;}
            if(duel==null){
                if(Press(KeyCode.V)){
                    armory=!armory;illustrated=false;zoom=pose=0;angle=ReviewAngle;still=1.6f;
                    hideGear=repeat=rotating=false;demoAge=-1;
                }
                if(Press(KeyCode.X)&&!armory)compare=!compare;
                int change=(Press(KeyCode.RightArrow)?1:0)-(Press(KeyCode.LeftArrow)?1:0);
                if(Press(KeyCode.DownArrow))change+=5;
                if(Press(KeyCode.UpArrow))change-=5;
                if(Press(KeyCode.PageUp)||Press(KeyCode.PageDown))change+=10;
                if(change!=0)Select(player+change,false);
                for(int i=0;i<10;i++)if(Press((KeyCode)((int)KeyCode.Alpha0+(i+1)%10)))Select(i,false);
                if(Press(KeyCode.Q))Select((cpu+1+(player==(cpu+1)%20?1:0))%20,true);
                if(armory)Preview(dt);
                if(!armory&&Press(KeyCode.F5))StartMatch(false,true,true);
                else if(Press(KeyCode.Return)||Press(KeyCode.KeypadEnter))StartMatch(false);
                else if(Press(KeyCode.T))StartMatch(true);
                return;
            }
            if(Press(KeyCode.R)||Ended&&result==0&&(Press(KeyCode.Return)||Press(KeyCode.KeypadEnter))){
                string last=Readout;bool block=dummyGuard,half=slow;
                StartMatch(practice,true,duel.simulation);
                if(practice){intro=0;Readout=last;dummyGuard=block;slow=half;}
                return;
            }
            if(Press(KeyCode.P)&&!duel.finished){paused=!paused;input=default;}
            if(paused||duel.finished||duel.simulation)return;
            if(practice&&Press(KeyCode.B))dummyGuard=!dummyGuard;
            if(practice&&Press(KeyCode.L))slow=!slow;
            // Preserve quick presses that begin and end between simulation ticks.
            input.left|=Press(KeyCode.LeftArrow);
            input.right|=Press(KeyCode.RightArrow);
            input.guard|=Press(KeyCode.DownArrow);
            bool check=Press(KeyCode.A),counter=Press(KeyCode.S);
            if(check||counter){
                bool forward=input.right||Input.GetKey(KeyCode.RightArrow);
                bool back=input.left||Input.GetKey(KeyCode.LeftArrow);
                input.attackAxis=(forward?1:0)-(back?1:0);
            }
            input.a|=check;input.s|=counter;
            input.d|=Press(KeyCode.D);input.e|=Press(KeyCode.E);input.f|=Press(KeyCode.F);
            input.dash|=Press(KeyCode.UpArrow);input.jump|=Press(KeyCode.Space);
        }
        void Update(){
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
            if(verifying)return;
#endif
            float dt=Mathf.Min(.1f,Time.deltaTime);
            fps=Mathf.Lerp(fps,1/Mathf.Max(.001f,Time.unscaledDeltaTime),.08f);
            Controls(dt);click=KeyCode.None;
            if(intro>0) {
                Duel.Buffer(duel.left,input);
                input=default;
            }
            if(paused)dt=0;
            if(slow)dt*=.5f;
            if(duel!=null&&duel.simulation){
                if(duel.finished&&result>76)dt*=.38f;
                else if(!duel.finished&&Mathf.Min(duel.left.hp,duel.right.hp)<=14 &&
                    (duel.left.attack!=null||duel.right.attack!=null))dt*=.72f;
            }
            if(duel!=null){
                accumulator+=dt;
                while(accumulator>=Tick){accumulator-=Tick;TickDuel();}
            }
            clock+=dt;
            AutoQuality();LightRig();Present(dt);
        }
    }
}
