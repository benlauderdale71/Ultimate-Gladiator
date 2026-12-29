using UnityEngine;
namespace Gladiators
{
    public sealed partial class BattleArena
    {
        internal int grade,gore=2,round=1,wins,losses,intro,result,zoom,pose,studio,demoClip=6;
        internal bool armory,compare,illustrated,slow,capture=true,repeat,stats,high;
        internal string Readout="";
        internal bool Ended=>duel!=null&&duel.simulation&&!cinematicSeries?duel.finished:wins>=2||losses>=2;
        internal bool Muted=>fx.muted;
        internal int Venue=>arena;
        internal bool Original=>classic[player];
        internal bool Previewing=>demoAge>=0;
        internal bool hideGear,headGearVisible;
        internal bool GearConcealed=>zoom==2?!headGearVisible:hideGear;
        internal int demoStep;
        internal float demoSpeed=.58f;
        internal bool ComboPreview=>Previewing&&demoClip>=12;
        internal string SpeedLabel=>demoSpeed==1?"FULL":demoSpeed<.4f?"1/4":"SLOW";
        internal float fps;
        // A full-detail camera can draw directly into the current window.
        // Keep the selected shadow, shader and multisampling settings intact.
        bool filmAtDisplay;
        internal bool FullDisplay=>grade==3&&filmAtDisplay;
        internal string Textures=>illustrated?"Illustrated":Original?"Classic":high&&left.FullMaps?"Full maps":high?"Streaming / optimized":"Optimized";
        bool[] classic;
        // Negated source yaw angles convert the original camera convention to Unity.
        static readonly float[,] angles={
            {.53f,.51f,.97f,.76f,.53f,.53f,.95f,-.32f,-.11f,.53f,.53f,.53f,.23f,.29f,.18f,.53f,.53f,.53f,.53f,.07f},
            {.76f,.76f,1.14f,1.04f,.76f,.76f,.95f,-.31f,1.06f,.76f,.76f,.76f,.23f,.29f,.18f,.67f,.76f,.76f,.76f,1.11f},
            {.84f,1,1.28f,1.19f,1.1f,.89f,1.11f,1.47f,1.1f,.95f,1.11f,1.11f,1.17f,1.51f,1.17f,1.33f,1.11f,1.11f,1.11f,1.17f}
        };
        float ReviewAngle=>roster.fighters[player].Rig==0?(zoom==0?42:zoom==1?9:54):angles[zoom,roster.fighters[player].Rig]*Mathf.Rad2Deg;
        float angle=31,demoAge=-1,demoTotal=1,wait,still,drag;
        bool rotating;
        KeyCode click;
        internal void Action(KeyCode key)=>click=key;
        static void AssignSide(ref int first,ref int second,int id,bool opponent){
            if(opponent){
                if(first==id)first=second;
                second=id;
            }else{
                if(second==id)second=first;
                first=id;
            }
        }
        // Move a lightweight highlight over the grid. Load the selected pair
        // only when the player settles, or commits to a menu action.
        internal int browseSlot=-1;
        int browseDirection;
        bool browseOpponent;
        float browseAfter,repeatAfter;
        void CancelBrowse(){browseSlot=-1;browseDirection=0;}
        void CommitBrowse(){
            if(browseSlot<0)return;
            int id=browseSlot;bool side=browseOpponent;
            CancelBrowse();
            if(id!=(side?cpu:player))Select(id,side);
        }
        bool PreviewRoster(){
            if(verifying||armory||duel!=null||history>=0||guideOpen||query!=null||
                bindingDraft!=null||helpOpen||TrialRunning){CancelBrowse();return false;}
            int cols=ArenaHud.CourtColumns;
            int edge=(Press(KeyCode.RightArrow)?1:0)-(Press(KeyCode.LeftArrow)?1:0)+
                cols*((Press(KeyCode.DownArrow)?1:0)-(Press(KeyCode.UpArrow)?1:0));
            if(browseSlot>=0&&Press(KeyCode.Escape)){CancelBrowse();return true;}
            bool command=click!=KeyCode.None||Input.anyKeyDown&&edge==0;
            if(command){CommitBrowse();return false;}
            int dir=(Input.GetKey(KeyCode.RightArrow)||Input.GetKey(KeyCode.Keypad6)||padX>0?1:0)
                   -(Input.GetKey(KeyCode.LeftArrow)||Input.GetKey(KeyCode.Keypad4)||padX<0?1:0)
                   +cols*((Input.GetKey(KeyCode.DownArrow)||Input.GetKey(KeyCode.Keypad2)||padY<0?1:0)
                   -(Input.GetKey(KeyCode.UpArrow)||Input.GetKey(KeyCode.Keypad8)||padY>0?1:0));
            if(edge!=0){
                browseOpponent=opponentCursor;browseDirection=edge;
                int from=browseSlot>=0?browseSlot:browseOpponent?cpu:player;
                browseSlot=Relative(from,edge);
                browseAfter=Time.unscaledTime+.13f;repeatAfter=Time.unscaledTime+.34f;
                return true;
            }
            if(browseSlot<0)return false;
            if(dir!=0&&dir==browseDirection){
                if(Time.unscaledTime>=repeatAfter){
                    browseSlot=Relative(browseSlot,dir);repeatAfter=Time.unscaledTime+.105f;
                    browseAfter=Time.unscaledTime+.13f;
                }
                return true;
            }
            if(Time.unscaledTime>=browseAfter)CommitBrowse();
            return true;
        }
        internal void PickPortrait(int id,int button){
            if(button!=0&&button!=1)return;
            if(query!=null&&!results.Contains(id))return;
            Select(id,PointerSide(!armory&&opponentCursor,button));
        }
        internal void Select(int id,bool opponent){
            CancelBrowse();
            if(bindingDraft!=null||TrialRunning)return;
            if(duel!=null||(uint)id>=(uint)roster.fighters.Length)return;
            query=null;
            // Re-selecting the same slot need not reload either performer.
            if(id==(opponent?cpu:player)&&!armory)return;
            AssignSide(ref player,ref cpu,id,opponent);
            sheet=Bloodlines.Page(roster.fighters[armory||!opponentCursor?player:cpu].number);
            Choose();demoStep=0;angle=ReviewAngle;still=1.6f;
            fx.Tone(318+roster.fighters[player].Rig*11);
        }
        internal string buildStamp="Unity editor",buildTime="";
        internal bool compact;
        bool loadedPrefs;
        void ReadLayout(){
            if(loadedPrefs)return;
            var file=System.IO.Path.Combine(Application.dataPath,"../build.txt");
            try{
                buildStamp=System.IO.File.Exists(file)?System.IO.File.ReadAllText(file).Trim():
                    Application.isEditor?"Editor / "+Application.version:"Preview / "+Application.version+" / "+Application.buildGUID.Substring(0,8);
                // WindowsContent separates the UTC timestamp from the build ID with two spaces.
                int stampEnd=buildStamp.IndexOf("  ",System.StringComparison.Ordinal);
                if(stampEnd>0){
                    buildTime=buildStamp.Substring(stampEnd).Trim();
                    buildStamp=buildStamp.Substring(0,stampEnd);
                }
            }catch(System.Exception){buildStamp=Application.version;}
            string pad=PlayerPrefs.GetString("padLayout",PadDefault);
            padLayout=ValidPad(pad)?pad:PadDefault;
            compact=PlayerPrefs.GetInt("compactGuide",0)!=0;
            largeType=PlayerPrefs.GetInt("largeType",0)!=0;
            altKeys=PlayerPrefs.GetInt("altKeys",0)!=0;
            string saved=PlayerPrefs.GetString("personalKeys","");
            personalKeys=ValidLayout(saved)?saved:"";
            string savedMotion=PlayerPrefs.GetString("motionKeys","");
            motionKeys=ValidMotion(savedMotion)&&savedMotion.IndexOfAny(personalKeys.ToCharArray())<0?savedMotion:"";
            fx.muted=PlayerPrefs.GetInt("muted",0)!=0;
            gore=Mathf.Clamp(PlayerPrefs.GetInt("goreLevel",2),0,2);
            steadyView=PlayerPrefs.GetInt("steadyView",0)!=0;
            grade=Mathf.Clamp(PlayerPrefs.GetInt("liveGrade",0),0,3);
            loadedPrefs=true;
        }
        internal bool largeType,steadyView;
        internal string QualityLabel=>uhd&&motionUhd?"4K / "+uhd.antiAliasing+"x":reduced?"AUTO 60 / LIGHT":FullDisplay?(autoFilm?"AUTO 60":"NATIVE"):null;
        internal int worstFrame,lateFrames;
        internal bool autoFilm;
        internal string PaceLabel=>worstFrame==0?"Measuring frames":"Peak "+worstFrame+" ms    /    "+lateFrames+" late in last second";
        // Alternate layout is shared with MoveLedger.
        internal string Layout=>string.Join(" ",Button(0),Button(1),Button(2),Button(3),Button(4),Button(5));
        static readonly KeyCode[] standard={KeyCode.A,KeyCode.S,KeyCode.D,KeyCode.F,KeyCode.E,KeyCode.Q};
        internal string bindingDraft,bindNotice;
        static readonly string[] bindingLabels={"LIGHT UPPER","HEAVY UPPER","LIGHT LOWER","HEAVY LOWER","DISTANCE","SPECIAL"};
        internal bool helpOpen,helpKeys;
        internal Fighter HelpFighter=>roster.fighters[player];
        internal string motionKeys="";
        bool editMotion,editPad;
        const string PadDefault="0123456789",PadCodes="0123456789ABCDEFGHIJ";
        static readonly string[] padLabels={"LIGHT UPPER / CONFIRM","HEAVY UPPER","LIGHT LOWER","HEAVY LOWER","DISTANCE / SWAP","SPECIAL","BACK","PAUSE","COMBO","JUMP"};
        string padLayout=PadDefault;
        static bool ValidPad(string keys){
            if(keys==null||keys.Length!=padLabels.Length)return false;
            for(int i=0;i<keys.Length;i++)if(PadCodes.IndexOf(keys[i])<0||keys.IndexOf(keys[i])!=i)return false;
            return true;
        }
        KeyCode PadButton(int n)=>(KeyCode)((int)KeyCode.JoystickButton0+PadCodes.IndexOf(padLayout[n]));
        void AddPadButton(int n){
            if(n<0||n>=PadCodes.Length||bindingDraft.Length>=padLabels.Length)return;
            char code=PadCodes[n];
            if(bindingDraft.IndexOf(code)>=0){bindNotice="ALREADY USED";return;}
            bindingDraft+=code;bindNotice=null;
        }
        bool ReadPadDraft(){
            // Never interpret the button being assigned as back or confirm.
            if(click==KeyCode.Escape||Input.GetKeyDown(KeyCode.Escape)){bindingDraft=null;editPad=false;return true;}
            if(Input.GetKeyDown(KeyCode.Backspace)){
                if(bindingDraft.Length>0)bindingDraft=bindingDraft.Substring(0,bindingDraft.Length-1);
                bindNotice=null;return true;
            }
            bool reset=Input.GetKeyDown(KeyCode.Delete);
            if(reset||Input.GetKeyDown(KeyCode.Return)&&ValidPad(bindingDraft)){
                padLayout=reset?PadDefault:bindingDraft;
                PlayerPrefs.SetString("padLayout",padLayout);PlayerPrefs.Save();
                bindingDraft=null;editPad=false;return true;
            }
            if(Input.anyKeyDown)for(int i=0;i<PadCodes.Length;i++){
                if(!Input.GetKeyDown((KeyCode)((int)KeyCode.JoystickButton0+i)))continue;
                AddPadButton(i);break;
            }
            return true;
        }
        int BindingCount=>editPad?padLabels.Length:editMotion?5:6;
        static readonly string[] directions={"LEFT","RIGHT","GUARD","DASH","JUMP"};
        static readonly KeyCode[] travel={KeyCode.LeftArrow,KeyCode.RightArrow,KeyCode.DownArrow,KeyCode.UpArrow,KeyCode.Space};
        // These aliases are unused by the default and alternate attack
        // layouts and by in-fight commands (including practice).
        const string MotionOptions="WXYZNTV0123456789";
        static bool ValidMotion(string keys){
            if(keys==null||keys.Length!=5)return false;
            for(int i=0;i<5;i++)if(MotionOptions.IndexOf(keys[i])<0||keys.IndexOf(keys[i])!=i)return false;
            return true;
        }
        bool MotionKey(KeyCode key,bool held){
            if(motionKeys.Length!=5||duel==null||paused||guideOpen||duel.simulation||watched!=null)return false;
            int index=System.Array.IndexOf(travel,key);
            if(index<0)return false;
            var alias=BindingKey(motionKeys[index]);
            return held?Input.GetKey(alias):Input.GetKeyDown(alias);
        }
        internal string BindingPrompt=>bindingDraft==null?"":bindingDraft.Length==BindingCount?
            "ENTER   SAVE   /   "+bindingDraft+"   /   BACKSPACE   EDIT   /   ESC   CANCEL":
            (bindingDraft.Length+1)+"/"+BindingCount+"   "+(editPad?padLabels:editMotion?directions:bindingLabels)[bindingDraft.Length]+"     "+bindingDraft+"    /    "+(bindNotice??(editPad?"PRESS PAD BUTTON    ESC CANCEL":editMotion?"USE WXYZNTV OR 0-9    ESC CANCEL":"TYPE A KEY    ESC CANCEL"));
        static KeyCode BindingKey(char c)=>c==';'?KeyCode.Semicolon:(KeyCode)char.ToLowerInvariant(c);
        bool BindControls(){
            if(bindingDraft==null){
                if(duel!=null||armory||guideOpen||history>=0||query!=null||(!Press(KeyCode.Home)&&!Press(KeyCode.Insert)&&!Press(KeyCode.End)))return false;
                editPad=Press(KeyCode.End);editMotion=!editPad&&Press(KeyCode.Insert);
                bindingDraft="";bindNotice=null;return true;
            }
            if(editPad)return ReadPadDraft();
            if(Press(KeyCode.Escape)){bindingDraft=null;return true;}
            if(Press(KeyCode.Backspace)){
                if(bindingDraft.Length>0)bindingDraft=bindingDraft.Substring(0,bindingDraft.Length-1);
                bindNotice=null;return true;
            }
            if(Press(KeyCode.Delete)){
                if(editMotion){motionKeys="";PlayerPrefs.DeleteKey("motionKeys");bindingDraft=null;PlayerPrefs.Save();return true;}
                personalKeys="";altKeys=false;PlayerPrefs.DeleteKey("personalKeys");
                PlayerPrefs.SetInt("altKeys",0);PlayerPrefs.Save();bindingDraft=null;return true;
            }
            if(Press(KeyCode.Return)&&editMotion&&ValidMotion(bindingDraft)){
                motionKeys=bindingDraft;bindingDraft=null;
                PlayerPrefs.SetString("motionKeys",motionKeys);PlayerPrefs.Save();return true;
            }
            if(Press(KeyCode.Return)&&!editMotion&&ValidLayout(bindingDraft)){
                personalKeys=bindingDraft;altKeys=true;bindingDraft=null;
                PlayerPrefs.SetString("personalKeys",personalKeys);PlayerPrefs.SetInt("altKeys",1);PlayerPrefs.Save();
                return true;
            }
            if(bindingDraft.Length<BindingCount&&Input.anyKeyDown){
                bindNotice=editMotion?"USE WXYZNTV OR 0-9":"USE "+Bindable;
                foreach(char c in Bindable)if(Input.GetKeyDown(BindingKey(c))){
                    if(editMotion&&MotionOptions.IndexOf(c)<0){bindNotice="RESERVED    USE WXYZNTV OR 0-9";break;}
                    if((editMotion?personalKeys:motionKeys).IndexOf(c)>=0)bindNotice="USED BY OTHER LAYOUT";
                    else if(bindingDraft.IndexOf(c)>=0)bindNotice="ALREADY USED";
                    else {bindingDraft+=c;bindNotice=null;}
                    break;
                }
            }
            return true;
        }
        int padX,padY,moveX,moveY;
        bool waitForNeutral,padInUse;
        int previousPads=-1;
        float nextPadCheck;
        static int ConnectedPads(string[] devices){
            int live=0;
            if(devices!=null)foreach(string id in devices)if(!string.IsNullOrWhiteSpace(id))live++;
            return live;
        }
        bool CheckPads(int live){
            bool lost=padInUse&&live==0&&previousPads>0;
            previousPads=live;
            if(!lost)return false;
            padInUse=false;
            if(duel==null||duel.finished||duel.simulation||watched!=null)return false;
            SuspendFight();
            peerMessage="CONTROLLER DISCONNECTED     /     RECONNECT OR USE KEYBOARD     /     P   RESUME";
            peerUntil=Time.unscaledTime+6;
            return true;
        }
        bool PadLost(){
            if(duel==null||duel.finished||duel.simulation||watched!=null){padInUse=false;return false;}
            if(!padInUse&&(padX!=0||padY!=0||PadPressed())){
                padInUse=true;nextPadCheck=0;
            }
            if(!padInUse||Time.unscaledTime<nextPadCheck)return false;
            nextPadCheck=Time.unscaledTime+.5f;
            return CheckPads(ConnectedPads(Input.GetJoystickNames()));
        }
        bool PadPressed(){
            if(!Input.anyKeyDown)return false;
            for(int i=0;i<padLayout.Length;i++)if(Input.GetKeyDown(PadButton(i)))return true;
            return false;
        }
        // Down and up cannot be held together on one stick. While guarding,
        // the combo modifier plus jump requests the same evade as Dash.
        // Capture the horizontal intent before the next simulation tick.
        static bool PadEvade(ref InputFrame frame,int x,int y,bool combo,bool jumped){
            if(y>=0||!combo||!jumped)return false;
            frame.dash=true;frame.guard=true;
            frame.left=x<0;frame.right=x>0;
            return true;
        }
        static int StickAxis(float value,int previous){
            int sign=value>0?1:-1;
            return Mathf.Abs(value)>(previous==sign?.35f:.56f)?sign:0;
        }
        void PollStick(){
            float x=Input.GetAxisRaw("StickHorizontal"),y=Input.GetAxisRaw("StickVertical");
            ReadStick(x,y);
        }
        void ReadStick(float x,float y){
            if(waitForNeutral){
                padX=padY=moveX=moveY=0;
                waitForNeutral=Mathf.Abs(x)>.35f||Mathf.Abs(y)>.35f;
                return;
            }
            int hx=StickAxis(x,padX),hy=StickAxis(y,padY);
            moveX=hx!=padX?hx:0;moveY=hy!=padY?hy:0;padX=hx;padY=hy;
        }
        // Keep the number pad available alongside the arrow keys. While
        // searching, leave its digits available for text entry.
        bool DirectionHeld(KeyCode k)=>MotionKey(k,true)||Input.GetKey(k)||Input.GetKey(
            k==KeyCode.LeftArrow?KeyCode.Keypad4:k==KeyCode.RightArrow?KeyCode.Keypad6:KeyCode.Keypad2);
        bool Press(KeyCode k){
            if(query==null&&bindingDraft==null&&(
                k==KeyCode.LeftArrow&&Input.GetKeyDown(KeyCode.Keypad4)||
                k==KeyCode.RightArrow&&Input.GetKeyDown(KeyCode.Keypad6)||
                k==KeyCode.UpArrow&&Input.GetKeyDown(KeyCode.Keypad8)||
                k==KeyCode.DownArrow&&Input.GetKeyDown(KeyCode.Keypad2)||
                k==KeyCode.Space&&Input.GetKeyDown(KeyCode.Keypad0)))return true;
            if(click==k||MotionKey(k,false))return true;
            if(k==KeyCode.RightArrow&&moveX>0||k==KeyCode.LeftArrow&&moveX<0||
               k==KeyCode.DownArrow&&moveY<0||k==KeyCode.UpArrow&&moveY>0)return true;
            if(k==KeyCode.Escape&&Input.GetKeyDown(PadButton(6)))return true;
            if(k==KeyCode.Return&&(duel==null||Ended||guideOpen)&&Input.GetKeyDown(PadButton(0)))return true;
            if(k==KeyCode.Tab&&(duel==null||guideOpen)&&Input.GetKeyDown(PadButton(4)))return true;
            if(k==KeyCode.P&&duel!=null&&Input.GetKeyDown(PadButton(7)))return true;
            if(duel!=null&&!paused&&!guideOpen&&!duel.simulation&&watched==null){
                int n=System.Array.IndexOf(standard,k);
                if(n>=0)return Input.GetKeyDown(BindingKey(ActiveKeys[n]))||
                    Input.GetKeyDown(PadButton(n));
                if(altKeys&&(k==KeyCode.J||k==KeyCode.I||k==KeyCode.L)&&ActiveKeys.IndexOf(char.ToUpperInvariant((char)k))>=0)return false;
                if(k==KeyCode.Space&&Input.GetKeyDown(PadButton(9)))return true;
            }
            return Input.GetKeyDown(k);
        }
        float sampleTime,rateWindow;
        int rateSamples;
        int samples,lowSamples,fastSamples,late,peak;
        bool reduced;
        void ResetPacing(){
            sampleTime=0;samples=late=peak=lowSamples=fastSamples=worstFrame=lateFrames=0;
        }
        void AutoQuality(){
            if(duel==null||paused||duel.finished||intro>0||verifying)return;
            float dt=Time.unscaledDeltaTime;
            sampleTime+=dt;samples++;
            peak=Mathf.Max(peak,Mathf.RoundToInt(dt*1000));
            if(dt>Tick)late++;
            if(sampleTime<1f)return;
            worstFrame=peak;lateFrames=late;
            // Ignore isolated spikes and sub-millisecond display jitter.
            float measured=samples/sampleTime;
            lowSamples=measured<58?lowSamples+1:0;
            fastSamples=measured>=59.5f&&peak<24?fastSamples+1:0;
            sampleTime=0;samples=peak=late=0;
#if !JADE_HDRP
            if(grade!=0&&!(autoFilm&&FullDisplay))return;
            if(!reduced&&lowSamples>=2)reduced=true;
            else if(reduced&&fastSamples>=12)reduced=false;
            else return;
            lowSamples=fastSamples=0;
            // Preserve full character maps, game ticks, resolution and world-space contacts.
            eye.allowMSAA=!reduced;
            QualitySettings.pixelLightCount=reduced?2:4;
            QualitySettings.shadowResolution=reduced?ShadowResolution.Medium:high?ShadowResolution.VeryHigh:ShadowResolution.Medium;
#endif
        }
        void ApplyQuality(bool keepWindow=false){
#if JADE_HDRP
            high=true; reduced=false;
            Shader.SetGlobalFloat("_DetailUHD",1);
#else
            reduced=false;ResetPacing();
            if(grade==3&&!FullDisplay&&!OpenUhd()){Debug.LogWarning("UHD target unavailable. Using Ultra.");grade=1;}
            if(grade!=3||FullDisplay)CloseUhd();
            high=grade==3||grade==1||grade==0&&SystemInfo.graphicsMemorySize>=3500;
            Shader.SetGlobalFloat("_DetailUHD",grade==3?1:grade==1?.78f:high?.53f:0);
            QualitySettings.anisotropicFiltering=high&&!(grade==3&&motionUhd)?AnisotropicFiltering.ForceEnable:AnisotropicFiltering.Enable;
            QualitySettings.shadowResolution=high?ShadowResolution.VeryHigh:ShadowResolution.Medium;
            // Both fighters share a narrow lane. One full-resolution shadow
            // map over the camera's entire visible set gives the lane more
            // texels than a four-way atlas spanning the default 150 metres.
            QualitySettings.shadowCascades=0;
            QualitySettings.shadowDistance=grade==3?24:20;
            eye.allowMSAA=grade!=2;
            QualitySettings.antiAliasing=grade==1?8:grade==2?0:uhd?uhd.antiAliasing:4;
            // Use the display cadence on normal and high-refresh panels.
            // A display running below 59 Hz must not throttle input and poses.
            double hz=Screen.currentResolution.refreshRateRatio.value;
            QualitySettings.vSyncCount=hz>=59?1:0;
            Application.targetFrameRate=hz>=59?-1:60;
            QualitySettings.pixelLightCount=grade==2?2:4;
#if UNITY_STANDALONE && !UNITY_EDITOR
            if(!verifying&&!keepWindow&&!FullDisplay&&(grade!=0||Time.frameCount>1)){
                // Let Ultra use a 4K display while retaining window and aspect limits.
                int native=Mathf.Min(Display.main.systemWidth,Display.main.systemHeight*16/9);
                int w=grade==2?1280:grade==3?Mathf.Min(native,3840):grade==1?Mathf.Clamp(native,2560,3840):Mathf.Clamp(native,1280,1920);
                if(!Screen.fullScreen)w=Mathf.Min(w,Mathf.Max(960,(int)(Mathf.Min(Display.main.systemWidth,Display.main.systemHeight*16f/9)*.9f)));
                Screen.SetResolution(w,w*9/16,Screen.fullScreenMode);
            }
#endif
#endif
        }
        void LightRig(){
            bool fire=armory&&studio==2||!armory&&(arena==0||arena==7);
            bool day=armory&&studio==1||!armory&&arena==2;
            // Separate fill from key on the hoplite. Two lights from
            // the shield side used to flatten the upper arm and hand.
            bool hoplite=armory&&player==0&&studio==0;
            if(armory){
                lamps[1].color=new Color(.62f,.80f,1);
                lamps[2].transform.rotation=Quaternion.Euler(27,161,0);
            }
            lamps[1].transform.rotation=hoplite?Quaternion.Euler(16,46,0):Quaternion.Euler(23,-53,0);
            lamps[0].color=fire?new Color(1,.80f,.61f):day?new Color(.93f,.96f,1):new Color(1,.83f,.68f);
            lamps[0].intensity=fire?1.18f+.08f*Mathf.Sin(clock*8):1.38f;
            lamps[1].intensity=fire?.54f:day?1.18f:hoplite?.43f:.76f;
            lamps[2].intensity=fire?1.03f:day?.81f:hoplite?1.02f:.93f;
            if(!armory&&arena>=4){
                var sun=VenueLight[arena-4];
                lamps[0].color=new Color(sun.r,sun.g,sun.b);
                lamps[1].intensity=arena==11?.49f:.69f;
                lamps[0].intensity*=sun.a;
            }
            lamps[2].color=hoplite?new Color(.87f,.895f,1):day?new Color(.65f,.81f,1):new Color(1,.81f,.64f);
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
                ranged=key=='e'&&!f.unarmed||f.ranged&&(key=='f'||key=='d'),path=demoClip>=12?f.combos[demoClip-12].keys.Substring(0,demoStep+1):key.ToString()};
            a.hit=a.special!=null?f.special.beats[0]:end!=null?Mathf.Min(move.hit,8):
                demoStep==0?move.hit:Mathf.Min(move.hit,6);
            a.total=a.LastBeat+(a.special!=null?a.special.recovery:move.recovery);
            demonstrator.clip=track;
            demonstrator.attack=a;
        }
        void Demo(int clip,int step=0,float carry=0){
            demoSeries=null;demoSlot=-1;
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
            if(demoAge<0){if(repeat&&(wait-=dt)<=0)ReplayMove();return;}
            demoAge+=dt*60*demoSpeed;
            if(demoAge<demoTotal)return;
            if(demoSeries!=null&&demoStep<2)PreviewSeries(demoSeries,demoStep+1,demoAge-demoTotal);
            else if(ComboPreview&&demoStep+1<left.fighter.combos[demoClip-12].keys.Length)
                Demo(demoClip,demoStep+1,demoAge-demoTotal);
            else{demoAge=-1;wait=.6f;}
        }
        void Preview(float dt){
            if(Press(KeyCode.W)){
                if(zoom==2)headGearVisible=!headGearVisible;
                else hideGear=!hideGear;
            }
            if(Press(KeyCode.L))demoSpeed=demoSpeed==1?.58f:demoSpeed<.4f?1:.25f;
            if(Press(KeyCode.Y))PreviewCommand(5);
            if(Press(KeyCode.B))PreviewCommand(21);
            if(Press(KeyCode.U))classic[player]=!classic[player];
            if(Press(KeyCode.K)){pose=(pose+1)%3;repeat=false;demoAge=-1;}
            if(Press(KeyCode.N))studio=(studio+1)%3;
            if(Press(KeyCode.Z)||Input.mouseScrollDelta.y!=0){
                headGearVisible=false;
                zoom=(zoom+(Input.mouseScrollDelta.y<0?2:1))%3;
                angle=ReviewAngle;still=2.84f;
            }
            if(Press(KeyCode.R)){repeat=!repeat;if(repeat&&demoAge<0)ReplayMove();}
            if(Press(KeyCode.A))PreviewCommand(0);if(Press(KeyCode.S))PreviewCommand(1);
            if(Press(KeyCode.D))PreviewCommand(2);if(Press(KeyCode.F))PreviewCommand(3);
            if(Press(KeyCode.E))Demo(7);if(Press(KeyCode.Q))Demo(8);
            AdvanceDemo(dt);
            if(Input.GetMouseButtonDown(0)&&click==KeyCode.None){rotating=true;drag=Input.mousePosition.x;}
            if(!Input.GetMouseButton(0))rotating=false;
            if(rotating){angle+=(Input.mousePosition.x-drag)*360/Screen.width;drag=Input.mousePosition.x;still=3;}
            else if(!Previewing&&!repeat&&(still-=dt)<0&&zoom==0)angle+=dt*18;
        }
        // Each page is shared with the offline illustrated history.
        [System.Serializable] internal class Chronicle {
            public int id=-1;
            public string title="",period="",reference="",additional="";
            public Chapter[] chapters=null;
        }
        [System.Serializable] internal class Chapter {
            public string title="",section="",body="",notes="";
        }
        internal int history=-1;
        internal Chronicle account;
        Chronicle[] archive;
        internal void OpenProfile(int index){
            if(duel!=null)return;
            int count=roster.fighters.Length;
            int id=(index+count)%count;
            if(archive==null)archive=new Chronicle[count];
            if(archive[id]==null){
                var item=ReadAccount(id);
                if(item.id!=id||item.title!=roster.fighters[id].title||item.chapters==null||item.chapters.Length==0)
                    throw new System.InvalidOperationException("Incorrect fighter profile "+id);
                archive[id]=item;
            }
            account=archive[id];readerY=readerEnd=0;
            history=0;
        }
        internal float readerY,readerEnd;
        internal static string ChapterRole(string title,string notes){
            switch(title){
                case "Simulation assumptions":case "From history to the arena":
                case "Fighting style":case "Decisions under pressure":case "Effort and recovery":
                case "Moves and timing":case "Combat ratings":return "GAME RULES";
                case "Awareness and experience":case "Judgment under pressure":case "Experience and stamina":
                case "Awareness and timing":case "Success and setbacks":return "INTERPRETATION";
            }
            if(notes!=null&&(notes.StartsWith("Reconstruction")||notes.StartsWith("Assessment ")||
                notes.StartsWith("Historical interpretation")||notes.StartsWith("An inference")))return "INTERPRETATION";
            return "HISTORICAL CONTEXT";
        }
        internal void ReadPage(int index){
            if(history<0||account==null)return;
            readerY=readerEnd=0;history=Mathf.Clamp(index,0,account.chapters.Length-1);
        }
        bool Browse(){
            if(duel!=null){history=-1;return false;}
            if(Press(KeyCode.P)){
                if(history>=0)history=-1;else OpenProfile(player);
                return true;
            }
            if(history<0)return false;
            if(Press(KeyCode.Equals)){
                largeType=!largeType;readerY=readerEnd=0;
                PlayerPrefs.SetInt("largeType",largeType?1:0);PlayerPrefs.Save();return true;
            }
            if(readerEnd>0){
                float step=Press(KeyCode.DownArrow)?1:Press(KeyCode.UpArrow)?-1:-Input.mouseScrollDelta.y;
                if(step!=0){readerY=Mathf.Clamp(readerY+step*75,0,readerEnd);return true;}
            }
            if(Press(KeyCode.Escape))history=-1;
            else if(history<account.chapters.Length-5&&Press(KeyCode.O)&&!string.IsNullOrEmpty(account.reference))Application.OpenURL(account.reference);
            else if(history<account.chapters.Length-5&&Press(KeyCode.B)&&!string.IsNullOrEmpty(account.additional))Application.OpenURL(account.additional);
            else if(Press(KeyCode.LeftBracket))OpenProfile(Relative(account.id,-1));
            else if(Press(KeyCode.RightBracket))OpenProfile(Relative(account.id,1));
            else if(Press(KeyCode.PageDown)||Press(KeyCode.RightArrow)||Press(KeyCode.DownArrow))ReadPage(history+1);
            else if(Press(KeyCode.PageUp)||Press(KeyCode.LeftArrow)||Press(KeyCode.UpArrow))ReadPage(history-1);
            else if(Press(KeyCode.Home))ReadPage(0);
            else if(Press(KeyCode.End))ReadPage(account.chapters.Length-1);
            return true;
        }
        internal string query;
        internal bool opponentCursor;
        internal static bool PointerSide(bool cursor,int button)=>cursor^(button==1);
        readonly System.Collections.Generic.List<int> results=new System.Collections.Generic.List<int>();
        int matchCursor;
        internal int MatchId=>query==null||results.Count==0?-1:results[matchCursor];
        internal int MatchNumber=>matchCursor+1;
        internal const int MatchPageSize=8;
        internal int MatchPage=>matchCursor/MatchPageSize;
        internal int MatchAt(int row){
            int i=MatchPage*MatchPageSize+row;
            return (uint)row<MatchPageSize&&i<results.Count?results[i]:-1;
        }
        internal bool Matches(Fighter f)=>results.Contains(f.id);
        static string SearchKey(string value){
            var b=new System.Text.StringBuilder();
            // The Windows input queue can split a supplementary character
            // across frames. Normalize only complete, searchable text.
            value=value??"";
            if(System.Array.Exists(value.ToCharArray(),char.IsSurrogate))
                value=System.Text.RegularExpressions.Regex.Replace(value,@"[\uD800-\uDFFF]","");
            foreach(char ch in value.Normalize(System.Text.NormalizationForm.FormD))
                if(char.IsLetterOrDigit(ch))b.Append(char.ToUpperInvariant(ch));
            return b.ToString().Replace("\u00C6","AE").Replace("\u00D8","O").Replace("JAGER","JAEGER").Replace("Ł","L").Replace("ß","SS").Replace("Œ","OE");
        }
        void RefreshFind(){
            results.Clear();matchCursor=0;
            string key=SearchKey(query);
            if(query.Length>0&&key.Length==0)return;
            // Exact names retain priority, then partial names, reordered
            // words and finally the fighter's region.
            var words=(query??"").Split(new[]{' ','-','/'},System.StringSplitOptions.RemoveEmptyEntries);
            var tokens=System.Array.ConvertAll(words,SearchKey);
            var buckets=new System.Collections.Generic.List<int>[5];
            for(int k=0;k<buckets.Length;k++)buckets[k]=new System.Collections.Generic.List<int>();
            for(int i=0;i<roster.fighters.Length;i++){
                int id=GridSlot(i);var f=roster.fighters[id];string name=SearchKey(f.title);
                int rank=name==key?0:name.StartsWith(key,System.StringComparison.Ordinal)?1:
                    name.Contains(key)?2:
                    tokens.Length>1&&System.Array.TrueForAll(tokens,t=>t.Length>0&&name.Contains(t))?3:
                    SearchKey(Homeland(f)).Contains(key)?4:-1;
                if(rank>=0)buckets[rank].Add(id);
            }
            foreach(var row in buckets)results.AddRange(row);
        }
        bool FindFighter(){
            if(duel!=null||history>=0||armory){query=null;return false;}
            if(Press(KeyCode.Tab)){opponentCursor=!opponentCursor;sheet=Bloodlines.Page(roster.fighters[opponentCursor?cpu:player].number);return true;}
            if(query==null){if(!Press(KeyCode.Slash))return false;query="";RefreshFind();return true;}
            if(click==KeyCode.Slash||Press(KeyCode.Escape)){query=null;return true;}
            if(click!=KeyCode.None&&click!=KeyCode.Return&&click!=KeyCode.KeypadEnter&&click!=KeyCode.PageUp&&click!=KeyCode.PageDown){query=null;return false;}
            string before=query;
            foreach(char ch in Input.inputString){
                if(ch=='\b'){if(query.Length>0)query=query.Substring(0,query.Length-1);}
                else if(query.Length<48&&!char.IsControl(ch))query+=ch;
            }
            if(query!=before)RefreshFind();
            if(results.Count>0){
                int step=Press(KeyCode.UpArrow)||Press(KeyCode.LeftArrow)?-1:Press(KeyCode.DownArrow)||Press(KeyCode.RightArrow)?1:0;
                int turn=Press(KeyCode.PageDown)?1:Press(KeyCode.PageUp)?-1:0;
                if(turn!=0){
                    int pages=(results.Count+MatchPageSize-1)/MatchPageSize;
                    int next=(MatchPage+turn+pages)%pages;
                    matchCursor=Mathf.Min(results.Count-1,next*MatchPageSize+matchCursor%MatchPageSize);
                }else matchCursor=(matchCursor+step+results.Count)%results.Count;
                // An empty field is the whole roster. Invalid queries have no results.
                if(Press(KeyCode.Return)||Press(KeyCode.KeypadEnter))Select(MatchId,opponentCursor);
            }
            return true;
        }
        internal string peerMessage;
        internal float peerUntil;
        int Peer(int from){
            var a=roster.fighters[player];
            int best=int.MaxValue,choice=from;
            for(int step=1;step<=roster.fighters.Length;step++){
                int i=Relative(from,step);
                if(i==player)continue;
                int score=CombatBook.KitDistance(a,roster.fighters[i]);
                if(score<best){choice=i;best=score;}
                if(best==0)break;
            }
            return choice;
        }
        // Generated by RivalTable. Index by publication number, independent of roster order.
        internal static readonly byte[] trialPeers={
            33,34,114,29,4,31,3,33,10,29,32,33,10,30,30,36,13,33,7,34,
            19,37,41,30,9,31,16,28,8,27,14,36,15,27,25,29,20,28,44,33,
            41,32,103,37,105,36,5,36,18,35,107,27,28,35,27,29,27,36,31,35,
            30,29,37,31,1,30,18,34,16,30,110,27,32,33,44,34,40,30,39,34,
            21,32,8,33,47,28,20,31,109,31,26,30,48,37,43,37,52,35,58,31,
            60,27,53,37,49,33,57,33,57,31,51,33,59,36,56,28,50,28,54,27,
            68,34,63,33,62,31,66,31,74,29,67,37,93,29,61,30,83,30,91,30,
            87,37,82,31,90,27,92,29,98,28,97,36,84,36,71,29,75,36,86,33,
            85,32,72,33,73,29,94,35,99,29,96,30,81,31,95,29,100,36,78,33,
            88,36,89,32,69,29,79,35,80,36,112,30,76,28,64,34,45,28,73,30,
            21,29,23,34,110,34,41,28,23,28,113,32,26,37,38,32,69,31,103,30,
            23,31,78,37,106,32,2,35
        };
        internal bool InspectingText=>bindingDraft==null&&!TrialRunning&&
            (duel==null||paused||guideOpen||Ended)&&(Input.GetKey(KeyCode.LeftControl)||Input.GetKey(KeyCode.RightControl));
        internal string MoveKey(int index)=>motionKeys.Length==5?motionKeys[index].ToString():directions[index];
        internal string GuardKey=>motionKeys.Length==5?MoveKey(2):"DOWN";
        internal string DashKey=>motionKeys.Length==5?MoveKey(3):"UP";
        internal string JumpKey=>motionKeys.Length==5?MoveKey(4):"SPACE";
        // Use logical slots, including after remapping. Never route a combat
        // strike to menu navigation during live play.
        KeyCode MenuShortcut(int slot){
            if(bindingDraft!=null||TrialRunning||query!=null||history>=0||helpOpen||guideOpen)return KeyCode.None;
            if(duel!=null){
                if(paused&&practice){
                    if(slot==0)return KeyCode.Period;
                    if(slot==1)return KeyCode.B;
                    if(slot==2)return KeyCode.Minus;
                    if(slot==3)return KeyCode.F1;
                }
                return KeyCode.None;
            }
            if(slot==1)return KeyCode.T;
            if(slot==2)return armory?KeyCode.F1:KeyCode.L;
            if(slot==3)return KeyCode.V;
            if(slot==5&&!armory)return KeyCode.Space;
            return KeyCode.None;
        }
        void Controls(float dt){
            ReadLayout();PollStick();
            if(!verifying&&PadLost())return;
            if(TrialRunning){ContinueStudy();return;}
            if(InspectingText){
                int direction=(Press(KeyCode.DownArrow)||Press(KeyCode.RightArrow)?1:0)-
                              (Press(KeyCode.UpArrow)||Press(KeyCode.LeftArrow)?1:0);
                if(direction!=0){ArenaHud.InspectText(direction);return;}
            }
            if(click==KeyCode.None&&Input.anyKeyDown&&(duel==null||paused)&&bindingDraft==null){
                for(int slot=0;slot<6;slot++)if(Input.GetKeyDown(PadButton(slot))){
                    click=MenuShortcut(slot);break;
                }
            }
            if(PreviewRoster())return;
            if(helpOpen){
                if(Press(KeyCode.Tab))helpKeys=!helpKeys;
                else if(Press(KeyCode.Escape)||Press(KeyCode.Space)||Press(KeyCode.Return))helpOpen=false;
                else if(Press(KeyCode.T)){helpOpen=false;guideSlot=0;StartMatch(true);}
                else if(Press(KeyCode.L)){helpOpen=false;GuideControls();}
                return;
            }
            if(duel==null&&!armory&&query==null&&history<0&&!guideOpen&&bindingDraft==null&&Press(KeyCode.Space)){
                helpKeys=false;helpOpen=true;return;
            }
            if(BindControls())return;
            if(GuideControls()||FindFighter()||Browse())return;
            if(Press(KeyCode.BackQuote)){compact=!compact;PlayerPrefs.SetInt("compactGuide",compact?1:0);}
            if(Press(KeyCode.Equals)){largeType=!largeType;PlayerPrefs.SetInt("largeType",largeType?1:0);}
            if(Press(KeyCode.Backslash)){altKeys=!altKeys;PlayerPrefs.SetInt("altKeys",altKeys?1:0);input=default;return;}
            if(Press(KeyCode.M)){fx.muted=!fx.muted;PlayerPrefs.SetInt("muted",fx.muted?1:0);if(!fx.muted)fx.Tone(410);}
            if(inFilm&&Press(KeyCode.F9)){
                steadyView=!steadyView;PlayerPrefs.SetInt("steadyView",steadyView?1:0);
            }
            #if UNITY_STANDALONE && !UNITY_EDITOR
            if(duel!=null&&Press(KeyCode.F10)){
                motionUhd=Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift);
                autoFilm=false;filmAtDisplay=false;grade=3;ApplyQuality(true);
                Screen.SetResolution(3840,2160,FullScreenMode.FullScreenWindow);
            }
#endif
            if(Press(KeyCode.F11))Screen.fullScreen=!Screen.fullScreen;
            if(Press(KeyCode.I))stats=!stats;
            if(Press(KeyCode.H)){
                gore=(gore+2)%3;PlayerPrefs.SetInt("goreLevel",gore);
                if(gore==0){left.weaponBlood=right.weaponBlood=0;fx.ClearBlood();}
            }
            if(Press(KeyCode.O)){
                motionUhd=false;filmAtDisplay=false;
                grade=grade==1?3:grade==3?2:grade==2?0:1;
                autoFilm=false;
                ApplyQuality();if(!inFilm)PlayerPrefs.SetInt("liveGrade",grade);
            }
            if(Press(KeyCode.F12)){
                motionUhd=false;
                if(inFilm){filmAtDisplay=grade==3&&!filmAtDisplay;grade=3;}
                else grade=grade==3?0:3;
                autoFilm=false;ApplyQuality(inFilm);if(!inFilm)PlayerPrefs.SetInt("liveGrade",grade);
            }
            if(!inFilm&&Press(KeyCode.C)&&!paused)capture=!capture;
            if(!inFilm&&Press(KeyCode.G)){armory=false;illustrated=!illustrated;}
            if(duel==null||practice||paused){
                bool previous=Press(KeyCode.Comma);
                if(previous||Press(KeyCode.J))CycleVenue(previous?-1:1);
            }
            if(Press(KeyCode.Escape)){armory=compare=opponentCursor=false;Choose();return;}
            if(duel==null){
                if(Press(KeyCode.V)){
                    armory=!armory;illustrated=false;zoom=pose=0;angle=ReviewAngle;still=1.6f;
                    hideGear=repeat=rotating=false;demoAge=-1;
                }
                if(Press(KeyCode.X)&&!armory)compare=!compare;
                int change=(Press(KeyCode.RightArrow)?1:0)-(Press(KeyCode.LeftArrow)?1:0);
                int columns=armory?(PageSize+1)/2:ArenaHud.CourtColumns;
                if(Press(KeyCode.DownArrow))change+=columns;
                if(Press(KeyCode.UpArrow))change-=columns;
                // F5 starts the simulation without changing the selected fighters.
                bool groupShortcut=click!=KeyCode.F5&&(Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift));
                bool choosePage=false;
                if(Press(KeyCode.PageUp)){Turn(-1);choosePage=true;}
                if(Press(KeyCode.PageDown)){Turn(1);choosePage=true;}
                if(!armory)for(int i=0;i<Bloodlines.Pages.Length;i++)
                    if((i!=4||groupShortcut)&&Press((KeyCode)((int)KeyCode.F1+i))){sheet=i;choosePage=true;}
                if(choosePage)Select(At(0),!armory&&opponentCursor);
                if(change!=0){
                    bool opponent=!armory&&opponentCursor;
                    Select(Relative(opponent?cpu:player,change),opponent);
                }
                for(int i=0;i<Mathf.Min(10,PageSize);i++)
                    if(Press((KeyCode)((int)KeyCode.Alpha0+(i+1)%10)))Select(At(i),!armory&&opponentCursor);
                if(!armory&&Press(KeyCode.Y)){
                    int ix=(roster.fighters[player].number-1)*2;
                    int rival=System.Array.FindIndex(roster.fighters,f=>f.number==trialPeers[ix]);
                    if(rival>=0){
                        if(rival!=cpu)Select(rival,true);
                        peerMessage="ARCADE     /     P1 WON "+trialPeers[ix+1]+" OF 64     /     W   RUN TRIAL";
                        peerUntil=Time.unscaledTime+4;
                    }
                }
                if(!armory&&Press(KeyCode.N)){
                    int peer=Peer(cpu);
                    if(peer!=cpu)Select(peer,true);
                    peerMessage=CombatBook.Comparable(roster.fighters[player],roster.fighters[cpu])?
                        "MATCHED EQUIPMENT    /    Q   ANY OPPONENT":"NEAREST KIT    /    EQUIPMENT DIFFERS    /    Q   ANY";
                    peerUntil=Time.unscaledTime+2.6f;
                }
                if(!armory&&Press(KeyCode.B))filmDistance=(filmDistance+1)%3;
                if(!armory&&Press(KeyCode.Q)){
                    int other=Relative(cpu,1);
                    if(other==player)other=Relative(other,1);
                    Select(other,true);
                }
                if(armory)Preview(dt);
                if(!armory&&!groupShortcut&&Press(KeyCode.F5))StartMatch(false,true,false,true);
                else if(Press(KeyCode.Return)||Press(KeyCode.KeypadEnter))StartMatch(false);
                else if(Press(KeyCode.T))StartMatch(true);
                else if(!armory&&Press(KeyCode.W))WatchMatch();
                else if(!armory&&Press(KeyCode.K))StartMatch(false,true,false,true,null,true);
                return;
            }
            if(CanReplay&&Press(KeyCode.F7)){ReplayFight();return;}
            if(duel.simulation&&Press(KeyCode.F8)){
                StartMatch(false,true,false,true,seriesSeed,cinematicSeries);
                return;
            }
            if(Press(KeyCode.R)||Ended&&result==0&&(Press(KeyCode.Return)||Press(KeyCode.KeypadEnter))){
                string last=Readout;bool block=dummyGuard,half=slow;
                StartMatch(practice,true,watched!=null,duel.simulation,null,cinematicSeries);
                if(practice){intro=0;Readout=last;dummyGuard=block;slow=half;}
                return;
            }
            if(Press(KeyCode.P)&&!duel.finished){paused=!paused;input=default;return;}
            if(practice&&!duel.finished){
                if(Press(KeyCode.B))dummyGuard=!dummyGuard;
                if(Press(KeyCode.L)||Press(KeyCode.Minus))slow=!slow;
            }
            if(paused&&practice&&Press(KeyCode.Period)){
                // One technique-animation step with the simulation still paused.
                TickDuel();accumulator=0;practiceStepped=advancePose=true;
            }
            if(paused||duel.finished||watched!=null||duel.simulation)return;
            // Preserve quick presses that begin and end between simulation ticks.
            input.left|=Press(KeyCode.LeftArrow);
            input.right|=Press(KeyCode.RightArrow);
            input.guard|=Press(KeyCode.DownArrow);
            input.leftPress|=Press(KeyCode.LeftArrow);
            input.rightPress|=Press(KeyCode.RightArrow);
            input.downPress|=Press(KeyCode.DownArrow);
            bool check=Press(KeyCode.A),counter=Press(KeyCode.S);
            int mask=(check?1:0)|(counter?2:0)|(Press(KeyCode.D)?4:0)|(Press(KeyCode.F)?8:0)|
                (Press(KeyCode.E)?16:0)|(Press(KeyCode.Q)?32:0);
            if(mask!=0){
                bool shift=Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift)||Input.GetKey(PadButton(8));
                string typed=Input.inputString;
                // US shifted digit bindings. Other layouts still use physical key edges as fallback.
                if(altKeys&&shift&&!string.IsNullOrEmpty(typed)){
                    const string upper=")!@#$%^&*(:",plain="0123456789;";
                    for(int i=0;i<typed.Length;i++){
                        int at=upper.IndexOf(typed[i]);
                        if(at>=0)typed=typed.Replace(upper[at],plain[at]);
                    }
                }
                int before=input.pressCount;
                input.Capture(typed,mask,Time.realtimeSinceStartupAsDouble,shift,ActiveKeys);
                // Store the direction beside each key edge. A second render
                // frame before the next tick may have a different held axis.
                bool forward=padX>0||DirectionHeld(KeyCode.RightArrow)||Press(KeyCode.RightArrow);
                bool back=padX<0||DirectionHeld(KeyCode.LeftArrow)||Press(KeyCode.LeftArrow);
                bool low=padY<0||DirectionHeld(KeyCode.DownArrow)||Press(KeyCode.DownArrow);
                input.attackAxis=(forward?1:0)-(back?1:0);
                int sample=2+input.attackAxis*duel.left.direction+(low?4:0);
                for(int i=before;i<input.pressCount;i++)input.directions|=sample<<(3*i);
            }
            input.dash|=Press(KeyCode.UpArrow);
            if(!PadEvade(ref input,padX,padY,Input.GetKey(PadButton(8)),Input.GetKeyDown(PadButton(9))))
                input.jump|=Press(KeyCode.Space);
        }
        void AdvanceFightClock(float dt){
            if(duel==null||paused)return;
            // Preserve the unspent portion of a slow frame while contact is resolved.
            // The bounded debt cannot run away after a long suspension.
            accumulator=Mathf.Min(accumulator+dt,6*Tick);
            while(accumulator+1e-7f>=Tick){
                accumulator=Mathf.Max(0,accumulator-Tick);
                TickDuel();
                if(duel.PendingFilmHit)break;
            }
        }
        void Update(){
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
            if(timing)nextUpdate=Now();
            if(verifying)return;
#endif
            float dt=Mathf.Min(.1f,Time.deltaTime);
            rateWindow+=Time.unscaledDeltaTime;
            rateSamples++;
            if(rateWindow>=.5f){
                // Count actual presentations per elapsed second, including
                // long frames. Averaging reciprocal delta times overstates FPS.
                fps=rateSamples/rateWindow;rateWindow=0;rateSamples=0;
            }
            if(PlayingRecord&&filmRecord.failed){
                Choose();peerMessage="REPLAY STOPPED    /    ROUND OR CONTACT MISMATCH";
                peerUntil=Time.unscaledTime+6;return;
            }
            if(input.pressCount>0&&Time.realtimeSinceStartupAsDouble-input.firstPressTime>.22)input=default;
            advancePose=false;Controls(dt);click=KeyCode.None;
            if(history>=0||guideOpen)return;
            if(paused)dt=0;
            if(slow)dt*=.5f;
            if(duel!=null&&duel.simulation){
                // Ease into the final blow, then let the body settle in real time.
                float tempo=duel.finished?Mathf.Lerp(.54f,1f,Mathf.SmoothStep(0,1,(105-result)/40f)):
                    1f;
                if(inFilm&&duel.FreeFloor&&!duel.finished&&intro==0){
                    // Stretch only presentation time. Keep deterministic combat ticks.
                    // Follow the earliest threat, including a counter from
                    // the right. Stay in the opening until combat time advances.
                    var opening=duel.left.attack;
                    var other=duel.right.attack;
                    if(other!=null&&(opening==null||Mathf.Abs(other.hit-other.age)<Mathf.Abs(opening.hit-opening.age)))opening=other;
                    float early=1-Mathf.SmoothStep(0,1,(duel.FilmFrame-42f)/58f);
                    tempo=1-.24f*early;
                    if(opening!=null){
                        float beat=1-Mathf.SmoothStep(0,1,Mathf.Abs(opening.hit-opening.age)/15f);
                        tempo=Mathf.Lerp(tempo,.81f-.47f*early,beat);
                    }
                    float settle=Mathf.SmoothStep(0,1,(elapsed-impactTime)/.24f);
                    tempo=Mathf.Min(tempo,Mathf.Lerp(.68f-.16f*impactWeight,1,settle));
                }
                else if(inFilm&&duel.FreeFloor&&duel.finished&&duel.FilmFrame<100){
                    tempo=Mathf.Min(tempo,Mathf.Lerp(.38f,1f,Mathf.SmoothStep(0,1,(elapsed-impactTime)/.64f)));
                }
                else if(!duel.FreeFloor&&!duel.finished&&inFilm)tempo*=BeatTempo();
                if(!duel.FreeFloor&&!duel.finished&&Mathf.Min(duel.left.hp,duel.right.hp)<19){
                    var strike=duel.left.attack??duel.right.attack;
                    if(strike!=null)tempo-=.23f*Mathf.Clamp01(1-Mathf.Abs(strike.hit-strike.age)/8f);
                }
                // Cap a hitch at three ticks so windup and recovery remain visible.
                dt=Mathf.Min(dt*tempo,.05f);
            }
            AdvanceFightClock(dt);
            // A manual tick has already moved combat. Advance only its presentation.
            if(advancePose)dt=Tick;
            clock+=dt;
            AutoQuality();LightRig();Present(dt);
        }
    }
}
