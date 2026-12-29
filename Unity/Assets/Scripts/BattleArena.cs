using UnityEngine;

namespace Gladiators
{
    [DisallowMultipleComponent]
    public sealed partial class BattleArena : MonoBehaviour
    {
        Roster roster;
        Duel duel;
        FighterView left, right;
        Camera eye;
        Transform plate, shadowL, shadowR;
        readonly Transform[] soleShadows=new Transform[4];
        readonly System.Collections.Generic.List<Duel.ContactReport> pendingContacts=new System.Collections.Generic.List<Duel.ContactReport>(6);
        Texture2D photo;
        Material backdrop, shade;
        MaterialPropertyBlock shadowTint;
        ArenaEffects fx;
        WetFloor floorPass;
        readonly Light[] lamps=new Light[3];int lampCount;
        int player=3, cpu=1, arena=1;
        internal bool paused, practice, dummyGuard;
        InputFrame input;
        float accumulator, clock;
        bool overlapFighters;
        const float Tick=1f/60;
        // Keep damage, AI and collisions in the original simulation units.
        // The Windows stage used 197 drawing units/metre and a separate
        // presentation coordinate for the rebound from a heavy hit.
        const float DrawScale=110f/197f;
        float fighterClock;
        System.Func<float,float> projection;
        bool stopped;
        static float ScreenX(float at,float a,float b,bool flat){
            float mid=(a+b)*.5f;
            float gap=Mathf.Max(96,(b-a)*110);
            float extra=flat?Mathf.Clamp(117-gap*.092f,0,112):Mathf.Clamp(84-gap*.075f,0,84);
            return (.72f*mid+(at-mid)*(1+extra/gap))*DrawScale;
        }
        struct LastPose {
            public float x,y,phase,stride,shown,oldShown,travel;
            public void Reset(Combatant p){shown=oldShown=p.x;Save(p);}
            public int clip,dash;
            public Attack attack;
            public void Save(Combatant p){
                oldShown=shown;x=p.x;y=p.y;phase=p.phase;clip=p.clip;dash=p.dash;attack=p.attack;
            }
            public void Advance(Combatant p){
                // Ease out the remaining knockback even when stun ends.
                // New walking and dash input still takes effect immediately.
                if(p.stun>0||p.hitFlash>0)shown+=(p.x-shown)*.21f;
                else shown+=p.x-x+(x-shown)*.36f;
                if(Mathf.Abs(shown-p.x)<.3f/110)shown=p.x;
            }
            public void Walk(Combatant p,float metres,float cycle){
                travel=p.clip==1&&p.dash==0&&dash==0?metres*p.direction/cycle:0;
                stride=Mathf.Repeat(stride+travel,1);
            }
        }
        LastPose priorL,priorR;
        bool distant;
        bool practiceStepped, advancePose;
        internal bool StepView=>paused&&practice&&practiceStepped;
        float Alpha=>practiceStepped||duel!=null&&duel.PendingFilmHit?1:Mathf.Clamp01(accumulator/Tick);
        float VisualX(LastPose p)=>Mathf.Lerp(p.oldShown,p.shown,Alpha);
        float PositionX(float x)=>ScreenX(x,VisualX(priorL),VisualX(priorR),illustrated);

        Transform Make(string label)
        {
            var t=new GameObject(label).transform;
            t.SetParent(transform,false);
            return t;
        }
        static Transform Primitive(PrimitiveType kind, Transform parent, Material material, string label)
        {
            var obj=GameObject.CreatePrimitive(kind);
            obj.name=label;
            obj.transform.SetParent(parent,false);
            var collider=obj.GetComponent<Collider>();
            if(collider!=null) Destroy(collider);
            obj.GetComponent<MeshRenderer>().sharedMaterial=material;
            return obj.transform;
        }
        void Sun(string label,Vector3 angles,Color color,float power)
        {
            var lamp=Make(label).gameObject.AddComponent<Light>();
            lamps[lampCount++]=lamp;
            lamp.type=LightType.Directional;
            lamp.transform.rotation=Quaternion.Euler(angles);
            lamp.color=color;
            lamp.intensity=power;
        }
#if UNITY_EDITOR && !JADE_HDRP
        // A domain reload keeps the scene hierarchy and serialized fields,
        // but loses the managed fighter views, effects, delegates and readonly
        // lamp array. Awake is not called a second time on the surviving object.
        static (int player,int cpu,int venue)? restoreSelection;
        void OnEnable()
        {
            if(!Application.isPlaying || !eye || (fx!=null && lamps[1]))return;
            var scene=gameObject.scene;
            if(scene.path!="Assets/Scenes/Gladiators.unity" || scene.buildIndex<0 ||
                UnityEngine.SceneManagement.SceneManager.sceneCount!=1)return;
            enabled=false;
            UnityEditor.EditorApplication.delayCall+=()=>{
                if(!this || !Application.isPlaying || !UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode ||
                    !scene.isLoaded || scene!=UnityEngine.SceneManagement.SceneManager.GetActiveScene() ||
                    UnityEngine.SceneManagement.SceneManager.sceneCount!=1)return;
                restoreSelection=(player,cpu,arena);
                Debug.Log("Gladiators reloading the runtime selector after script recompilation.");
                UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(scene.buildIndex);
            };
        }
#endif
        // One volume per scene, shared by both bodies and their equipment.
        // Keep the signed coordinates around zero from the original shader.
        // Repeat is seamless because each fractional address is interpolated
        // across the last and first cell by the texture unit.
        Texture3D materialGrain;
        void BindMaterialGrain(){
            const int size=128;
            var lattice=new byte[size*size*size];
            var cell=new float[size];
            for(int i=0;i<size;i++){
                float v=(i-size/2)*.1031f;
                cell[i]=v-Mathf.Floor(v);
            }
            int index=0;
            for(int z=0;z<size;z++)
            for(int y=0;y<size;y++)
            for(int x=0;x<size;x++){
                float a=cell[x],b=cell[y],c=cell[z];
                float d=a*(c+31.32f)+b*(b+31.32f)+c*(a+31.32f);
                float noise=((a+d)+(b+d))*(c+d);
                lattice[index++]=(byte)((noise-Mathf.Floor(noise))*255+.5f);
            }
            materialGrain=new Texture3D(size,size,size,TextureFormat.R8,false){
                name="Warrior material lattice",wrapMode=TextureWrapMode.Repeat,
                filterMode=FilterMode.Bilinear,anisoLevel=0};
            materialGrain.SetPixelData(lattice,0);
            materialGrain.Apply(false,true);
            Shader.SetGlobalTexture("_GladiatorsGrain",materialGrain);
        }
        void Awake()
        {
            BindMaterialGrain();
            projection=PositionX;
            overlapFighters=SystemInfo.processorCount>=4;
            roster=JsonUtility.FromJson<Roster>(Resources.Load<TextAsset>("Roster").text);
            book=Bloodlines.Load(roster);
#if UNITY_EDITOR && !JADE_HDRP
            if(restoreSelection.HasValue){
                var saved=restoreSelection.Value;
                restoreSelection=null;
                player=Mathf.Clamp(saved.player,0,roster.fighters.Length-1);
                cpu=Mathf.Clamp(saved.cpu,0,roster.fighters.Length-1);
                arena=Mathf.Clamp(saved.venue,0,ArenaHud.Stages.Length-1);
                Debug.Log($"Gladiators restored the selector with {roster.fighters.Length} fighters.");
            }
#endif
            classic=new bool[roster.fighters.Length];
            sheet=Bloodlines.Page(roster.fighters[player].number);
            eye=Make("Ring camera").gameObject.AddComponent<Camera>();
            eye.tag="MainCamera";
            eye.orthographic=true;
            eye.clearFlags=CameraClearFlags.SolidColor;
            eye.backgroundColor=new Color(.033f,.026f,.019f);
            eye.farClipPlane=24;
            eye.depthTextureMode=DepthTextureMode.Depth;
            floorPass=eye.gameObject.AddComponent<WetFloor>();
            StudioArt.Bind();
            fx=new ArenaEffects(transform,eye);
            AudioSettings.OnAudioConfigurationChanged+=RestoreSound;
            ReadLayout();
            ApplyQuality();
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=new Color(.52f,.54f,.59f);
            RenderSettings.ambientEquatorColor=new Color(.31f,.30f,.32f);
            RenderSettings.ambientGroundColor=new Color(.24f,.18f,.12f);
            Sun("Warm key",new Vector3(38,31,0),new Color(1,.83f,.68f),1.55f);
            // ForwardBase must use the shadow caster, even with a brighter rim.
            RenderSettings.sun=lamps[0];
            Sun("Cold fill",new Vector3(23,-53,0),new Color(.62f,.80f,1),.76f);
            Sun("Copper rim",new Vector3(27,161,0),new Color(1,.67f,.41f),2.1f);
            var shader=Resources.Load<Shader>("ArenaPlate");
            backdrop=new Material(shader){renderQueue=2900};
            shade=new Material(shader){renderQueue=2910};
            shade.SetColor("_Tint",new Color(.018f,.012f,.01f,.88f));
            shade.SetFloat("_Contact",1);
            shadowTint=new MaterialPropertyBlock();
            plate=Primitive(PrimitiveType.Quad,transform,backdrop,"Arena artwork");
            shadowL=Primitive(PrimitiveType.Quad,transform,shade,"Left contact");
            shadowR=Primitive(PrimitiveType.Quad,transform,shade,"Right contact");
            for(int i=0;i<4;i++)soleShadows[i]=Primitive(PrimitiveType.Quad,transform,shade,"Sole "+i);
            LoadArena();
            Choose();
            Present(0);
        }
        // RGB is the light falling on the fighter. Alpha is relative intensity.
        static readonly Color[] VenueLight={
            new Color(1,.91f,.78f,1.06f),new Color(1,.92f,.84f,1.04f),
            new Color(1,.74f,.61f,1),new Color(.78f,.87f,1,.96f),
            new Color(1,.79f,.52f,1.10f),new Color(1,.98f,.91f,1.06f),
            new Color(.80f,.94f,1,.91f),new Color(.69f,.83f,1,.89f),
            new Color(.92f,.94f,1,1),new Color(1,.68f,.39f,1.02f),
            new Color(.88f,.96f,1,.98f),new Color(1,.80f,.62f,.97f),
            new Color(.86f,.99f,.96f,1),new Color(1,.84f,.63f,1.08f)
        };
        void CycleVenue(int step){
            int count=ArenaHud.Stages.Length;
            arena=(arena+step+count)%count;
            LoadArena();
        }
        void LoadArena()
        {
            var source=Resources.Load<TextAsset>("Arenas/"+arena);
            if(!source)throw new System.IO.InvalidDataException("Missing venue "+ArenaHud.Stages[arena]);
            var plateMap=new Texture2D(2,2,TextureFormat.RGB24,true);
            if(!plateMap.LoadImage(source.bytes,true))throw new System.IO.InvalidDataException("Stage photo "+arena);
            Resources.UnloadAsset(source);
            if(photo!=null)Destroy(photo);
            photo=plateMap;
            photo.anisoLevel=12;
            photo.filterMode=FilterMode.Trilinear;
            photo.wrapMode=TextureWrapMode.Clamp;
            backdrop.mainTexture=photo;
            fx.Venue(arena,photo);
        }
        void Choose()
        {
            ClearInjuries();
            practiceStepped=false;CancelStudy();
            ExitFilm();
            if(reduced)ApplyQuality(true);watched=null;cinematicSeries=false;duel=null; paused=practice=dummyGuard=slow=false;
            fx.Reset();demoAge=-1;intro=result=0;Readout="";
            input=default(InputFrame); accumulator=0;
            // Changing sides on the roster should not decode and upload two
            // complete characters. BeginRound below resets the combat state.
            if(left!=null&&right!=null&&left.fighter.id==cpu&&right.fighter.id==player){
                var swap=left;left=right;right=swap;
                // The Armory hides the opponent. When that same view becomes
                // the featured fighter it can still be inactive from the last frame.
                left.root.gameObject.SetActive(true);
            }
            if(left==null || left.fighter.id!=player) {
                left?.Dispose(); left=new FighterView(roster.fighters[player],transform);
            }
            if(right==null || right.fighter.id!=cpu) {
                right?.Dispose(); right=new FighterView(roster.fighters[cpu],transform);
            }
            fx.BindMotion(left);fx.BindMotion(right);
            pendingContacts.Clear();
            left.BeginRound();right.BeginRound();
            left.weaponBlood=right.weaponBlood=0;
        }

        internal MatchTrials watched;
        MatchTrials.Batch trialBatch;
        MatchTrials lastTrial;
        int trialA=-1,trialB=-1;
        internal bool TrialRunning=>trialBatch!=null;
        internal int TrialProgress=>trialBatch?.done??0;
        void CancelStudy(){trialBatch=null;}
        internal void WatchMatch(){
            if(lastTrial!=null&&trialA==player&&trialB==cpu){
                watched=lastTrial;
                StartMatch(false,true,true);
                return;
            }
            trialBatch=new MatchTrials.Batch(roster.fighters[player],roster.fighters[cpu]);
        }
        void ContinueStudy(){
            if(Press(KeyCode.Escape)||trialBatch.first!=roster.fighters[player]||
                trialBatch.second!=roster.fighters[cpu]){CancelStudy();return;}
            // At most four complete matches or approximately two ms of work per display frame.
            long end=System.Diagnostics.Stopwatch.GetTimestamp()+System.Diagnostics.Stopwatch.Frequency/500;
            for(int n=0;n<4;n++){
                if(trialBatch.Advance()){
                    trialA=player;trialB=cpu;
                    lastTrial=watched=new MatchTrials(trialBatch);
                    CancelStudy();StartMatch(false,true,true);return;
                }
                if(System.Diagnostics.Stopwatch.GetTimestamp()>=end)break;
            }
        }
        internal int filmDistance;
        internal string FilmRange=>filmDistance==1?"MID":filmDistance==2?"CLOSE":"OPEN";
        internal bool cinematicSeries;
        int seriesSeed;
        internal int ReplaySeed=>seriesSeed;
        readonly Duel.FilmRecord filmRecord=new Duel.FilmRecord();
        internal bool PlayingRecord=>inFilm&&filmRecord.playing;
        internal bool CanReplay=>inFilm&&duel!=null&&duel.finished&&Ended&&result==0&&filmRecord.complete&&!filmRecord.failed;
        internal string lastExchange="";
        void ReplayFight(){
            if(CanReplay)StartMatch(false,true,false,true,seriesSeed,cinematicSeries,true);
        }
        int landedL,landedR,blocks;
        internal string FightSummary=>"Hits  "+landedL+"  /  "+landedR+"     Guards  "+blocks+"     Seed  "+ReplaySeed;
        bool primeFilmSurfaces;
        void StartMatch(bool drill,bool first=true,bool watch=false,bool simulate=false,int? filmSeed=null,bool series=false,bool playRecord=false)
        {
            ClearInjuries();
            if(first){
                round=1;wins=losses=0;dummyGuard=slow=false;Readout="";
                cinematicSeries=simulate&&series;
                if(simulate)filmRecord.Begin(playRecord);
                seriesSeed=filmSeed??System.Environment.TickCount;
            }
            practiceStepped=false;landedL=landedR=blocks=0;
            if(simulate)filmSeed=unchecked(seriesSeed+round-1);
            armory=false;practice=drill;fx.Reset();
            if(first&&!watch)watched=null;
            duel=watched!=null?MatchTrials.Open(roster.fighters[player],roster.fighters[cpu],watched.replaySeed+round-1):
                new Duel(roster.fighters[player],roster.fighters[cpu],filmSeed??System.Environment.TickCount){training=drill,simulation=simulate};
            duel.left.x=(drill?-140:-255)/110f;
            duel.right.x=(drill?-12:255)/110f;
            lastExchange="";
            if(simulate){duel.SetFilmDistance(filmDistance);duel.recording=filmRecord;}
            priorL=priorR=default;distant=false;
            priorL.Reset(duel.left);priorR.Reset(duel.right);
            stopped=false;
            if(drill)duel.left.energy=100;
            duel.OnContact+=Impact;
            // A pair may survive several rematches. Only promote at a round
            // boundary, before the input and pacing clocks restart.
            if(!verifying){left.RestoreFullMaps();right.RestoreFullMaps();}
            pendingContacts.Clear();
            left.BeginRound();right.BeginRound();
            left.weaponBlood=right.weaponBlood=0;
            intro=drill?28:66;result=0;
            primeFilmSurfaces=first&&simulate;
            if(simulate){duel.deferContact=true;EnterFilm();}else ExitFilm();
            input=default;accumulator=0;paused=false;ResetPacing();
        }
        void Impact(Duel.ContactReport h){
            if(inFilm){
                var source=h.source==duel.left?left:right;
                if(source.hasStrikePoint){
                    Vector3 point=source.strikePoint;
                    h.measured=true;h.pointX=point.x;h.pointY=point.y;h.pointZ=point.z;
                }
            }
            pendingContacts.Add(h);
            if(h.blocked||h.parried)blocks++;
            else if(h.source==duel.left)landedL++;else landedR++;
            if(inFilm){
                RegisterBeat(h);
                if(!h.blocked&&!h.parried&&h.damage>0)
                    lastExchange=h.source.fighter.title+"   /   "+h.move+"   /   "+h.zone+"   -"+h.damage+" HP";
            }
            (h.target==duel.left?left:right).Respond(h,true);
            (h.source==duel.left?left:right).Respond(h,false);
            if(h.wound&&!h.blocked&&gore>0&&!h.ranged){
                var attacker=h.source==duel.left?left:right;
                attacker.weaponBlood=Mathf.Clamp01(attacker.weaponBlood+h.damage*.032f);
            }
            Readout=h.move+"    /    "+(h.parried?"PARRY":h.blocked?"GUARD":h.zone)+"    /    "+h.damage+" HP    /    "+h.absorbed+" absorbed    /    "+h.wear+" wear";
        }
        void TickDuel(){
            practiceStepped=false;
            priorL.Save(duel.left);priorR.Save(duel.right);
            stopped=duel.freeze>0&&!duel.finished;
            StepDuel();
            AdvancePresentation();
        }
        void AdvancePresentation(){
            distant=duel.right.x-duel.left.x>(distant?2.42f:2.68f);
            if(!stopped){
                priorL.Advance(duel.left);priorR.Advance(duel.right);
                // Project the endpoints before stepping the gait. The spacing
                // correction changes with distance between the two fighters.
                float a=priorL.oldShown,b=priorR.oldShown,c=priorL.shown,d=priorR.shown;
                float l=ScreenX(c,c,d,illustrated)-ScreenX(a,a,b,illustrated);
                float r=ScreenX(d,c,d,illustrated)-ScreenX(b,a,b,illustrated);
                priorL.Walk(duel.left,l,left.WorldCycle);
                priorR.Walk(duel.right,r,right.WorldCycle);
                if(intro==0&&!duel.finished){Sound(duel.left,l);Sound(duel.right,r);}
            }else priorL.travel=priorR.travel=0;
        }
        void StepDuel(){
            if(duel.finished){
                if(inFilm&&result>0)duel.RecoverAfterDuel();
                if(result>0&&--result==0&&!Ended){round++;StartMatch(false,false,false,cinematicSeries);}
                return;
            }
            if(intro>0){
                // Advance the command window on this 60 Hz clock, including empty ticks.
                if(!duel.simulation&&watched==null)Duel.Buffer(duel.left,input);
                input=default;
                if(--intro==0&&!inFilm)fx.Tone(470);
                return;
            }
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
            if(!verifying)
#endif
            {
                input.left|=padX<0||DirectionHeld(KeyCode.LeftArrow);
                input.right|=padX>0||DirectionHeld(KeyCode.RightArrow);
                input.guard|=padY<0||DirectionHeld(KeyCode.DownArrow);
            }
            if(practice)duel.Step(input,new InputFrame{guard=dummyGuard});
            else if(watched!=null)duel.Spectate();
            else if(duel.simulation)duel.Watch();
            else duel.Step(input);
            input=default;
            if(duel.finished)FinishRound();
        }
        void FinishRound(){
            if(result!=0)return;
            if(duel.winner>0)wins++;else if(duel.winner<0)losses++;
            if(inFilm)filmRecord.CloseRound(duel,Ended);
            if(cinematicSeries&&!Ended)duel.Stoppage();
            result=105;if(!inFilm)fx.Tone(225,.6f);
        }
        void Sound(Combatant p,float distance){
            if(duel.freeze>0)return;
            var model=p==duel.left?left:right;
            fx.ActionSound(p,p==duel.left?0:1,model.WorldCycle,model.root.position.x,distance,model);
            if(!inFilm&&p.dash==p.fighter.dash-1&&p.dash>0)fx.Tone(165,.10f);
        }
        void RestoreSound(bool changed){
            if(fx!=null)fx.RestoreCues();
        }
        void SuspendFight(){
            CancelBrowse();click=KeyCode.None;
            padX=padY=moveX=moveY=0;waitForNeutral=true;
            input=default;advancePose=false;
            if(duel!=null&&!duel.finished){
                paused=true;
                // Do not fire a partial command or resume a stored dash on
                // return from another window. Leave replay decisions intact.
                if(!duel.simulation&&watched==null){
                    var p=duel.left;
                    p.strokes.Release();p.buttons.Clear();p.mobility=p.evadeRequest=p.deflectTime=0;
                }
            }
            ResetPacing();
        }
        void RecoverDisplay(){
            // Sleep, a driver reset or a monitor change can invalidate a
            // previously allocated surface while its Unity handle survives.
            if(uhd&&!uhd.IsCreated())ApplyQuality(true);
        }
        void OnApplicationPause(bool sleeping){
            if(verifying)return;
            if(sleeping)SuspendFight();else RecoverDisplay();
        }
        void OnApplicationFocus(bool focused){
            if(!verifying)HandleFocus(focused);
        }
        void HandleFocus(bool focused){
            if(!focused)SuspendFight();else RecoverDisplay();
        }
        // During a tie the receiver is skinned first. The gripping actor can
        // then solve against this frame's dressed arm instead of a stale pose.
        FighterView grasper;
        void PrepareTie(){
            grasper=null;left.Pair(null,default,false);right.Pair(null,default,false);
            if(duel==null||armory||illustrated||duel.finished)return;
            void TryTie(Combatant p,Combatant other,FighterView v,FighterView opponent,LastPose last){
                if(p.attack==null||!v.fighter.unarmed||(!inFilm&&(classic[v.fighter.id]||classic[opponent.fighter.id])))return;
                float sub=duel.freeze>0||p.attack!=last.attack?1:Alpha;
                var work=PairWork.At(p,other,Mathf.Lerp(last.phase*p.attack.total,p.attack.age,sub));
                if(!work.Active||grasper!=null&&grasper.pair.load>=work.load)return;
                grasper=v;v.Pair(opponent,work,true);opponent.Pair(v,work,false);
            }
            TryTie(duel.left,duel.right,left,right,priorL);
            TryTie(duel.right,duel.left,right,left,priorR);
        }
        void DressPair(){
            var first=grasper??left;var other=first==left?right:left;
            if(grasper!=null&&!overlapFighters){
                other.SkinFrame(false);first.SkinFrame(false);return;
            }
            first.SkinFrame(overlapFighters);
            try{other.SkinFrame(false);}finally{first.FinishPose();}
        }
        void Present(float dt)
        {
            bool menu=duel==null;
            if(uhd)eye.aspect=(float)Screen.width/Mathf.Max(1,Screen.height);
            float aspect=eye.aspect;
            float x=0,y=.86f,halfH=Mathf.Max(1.69f,2.65f/aspect);
            if(!menu){
                // No translation, shake or zoom follows either player. Fit the
                // whole playable lane, including the tallest jump and HUD.
                halfH=Mathf.Max(1.59f,2.79f/aspect);
                y=halfH*.695f;
            }
            // The gallery camera composes two live half-length portraits above the ranks.
            // Armory, combat and the diagnostic body camera remain full length.
            bool gallery=menu&&!armory&&!verifying;
            if(gallery){halfH=.99f*Mathf.Max(1,1.77778f/aspect); y=2.105f-halfH;}
            float offset=halfH*aspect*(gallery?.473f:.421f);
            right.root.gameObject.SetActive(!armory);
            shadowR.gameObject.SetActive(!armory);
            bool hitStop=!menu&&!duel.finished&&stopped;
            float poseDt=hitStop?0:dt;
            fighterClock+=poseDt;
            PrepareTie();
            left.waitForPair=right.waitForPair=inFilm||grasper!=null;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
            if(timing)startSample=Now();
#endif
            if(inFilm)PlanPair(poseDt);
            Show(left,shadowL,1,menu?null:duel.left,armory?0:-offset,poseDt);
            if(!armory){
                try{Show(right,shadowR,-1,menu?null:duel.right,offset,poseDt);}
                finally{left.FinishPose();}
            }
            if(armory){
                Vector3 face=left.root.TransformPoint(left.FaceCenter);
                // A weapon toggle does not remove the helmet. Frame the
                // displayed mesh, not the underlying animation donor.
                float crest=zoom==2&&!left.ShowPortrait?
                    Mathf.Clamp(left.PortraitHeadroom(face.y)-.216f,0,.64f):0;
                halfH=zoom==0?1.43f:zoom==1?.81f:(GearConcealed?.317f:.385f)+crest*.55f;
                if(left.ShowPortrait){
                    face=left.PortraitCenter;
                    halfH=zoom==0?1.235f:zoom==1?.61f:.263f;
                }
                halfH*=Mathf.Max(1,1.45f/aspect);
                x=zoom==0?0:face.x*(zoom==1?.6f:1);
                y=zoom==0?1f:face.y-(zoom==1?.39f:(GearConcealed?.039f:.058f)-crest*.50f);
                if(left.ShowPortrait&&zoom!=0)y=face.y+(zoom==2?.014f:-.287f);
            }
            fx.film=inFilm;
            // Solve collisions in the fight plane before rotating both actors and
            // their depth separation into the world. Never rotate twice on pause.
            if(!menu&&!inFilm){
                if(grasper!=null&&!hitStop)DressPair();
                fx.Clearance(left,right,poseDt);
            }
            if(inFilm){
                // Fit both grip frames before launching either skinning job.
                left.surface.Read(left,true);right.surface.Read(right,true);
                left.FinalGuard(right);right.FinalGuard(left);
#if !JADE_HDRP
                // The original rigs expose the same joint transforms before
                // skinning. Clear their steel now so the normal paired jobs
                // can apply both corrections. ResolvePair still checks the
                // dressed surfaces, including pinned wrists and rim contact.
                if(!duel.finished&&grasper==null&&!left.FieldModel&&!right.FieldModel){
                    left.ClearDressedGuard(right,true,beforeDress:true);
                    right.ClearDressedGuard(left,true,beforeDress:true);
                }
#endif
                DressPair();
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
                if(timing){long t=Now();modelTime+=t-startSample;startSample=t;}
#endif
                ResolvePair();StagePair(dt);fx.filmAxis=axisAngle;
            }
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
            if(timing){if(inFilm)contactTime+=Now()-startSample;else modelTime+=Now()-startSample;}
#endif
            eye.orthographicSize=halfH;
            eye.transform.position=new Vector3(x,y,-7);
            // The floor line and scenery share one permanent arena coordinate system.
            plate.localScale=new Vector3(48,24,1);
            plate.localPosition=new Vector3(0,0,4);
            // Keep the horizon pinned to the lane, including in portrait windows.
            float unit=armory?3.13f:gallery?2.89f:2*halfH;
            backdrop.SetVector("_StageSize",new Vector4(unit*Mathf.Clamp(aspect,1.65f,1.92f),unit,gallery?.149f:menu&&!armory?.22f:.1525f,0));
            backdrop.SetColor("_Tint",armory?new Color(.145f,.135f,.12f):menu?new Color(.54f,.54f,.57f):new Color(.90f,.90f,.94f));
            Shader.SetGlobalFloat("_ContactQuality",grade==2||reduced?0:1);
            Shader.SetGlobalFloat("_MotionSurface",!menu&&!armory&&grade==3&&motionUhd?1:0);
            Shader.SetGlobalFloat("_Preview",armory?1:0);
            Shader.SetGlobalFloat("_StudioLight",armory?studio:0);
            if(!menu){
                bool measured=!inFilm&&pendingContacts.Count>0&&!illustrated&&!classic[player]&&!classic[cpu];
                if(measured){left.surface.Read(left);right.surface.Read(right);}
                foreach(var contact in pendingContacts){
                    var target=contact.target==duel.left?left:right;
                    var source=contact.source==duel.left?left:right;
                    Vector3 point=contact.measured?
                        Quaternion.Euler(0,axisAngle,0)*new Vector3(contact.pointX,contact.pointY,contact.pointZ):fx.ContactPoint(contact,target,source);
                    if(measured&&!contact.ranged&&contact.technique!=null){
                        var touch=source.MeleeTouch(contact.technique,target,contact.blocked);
                        if(touch.gap<.085f)point=touch.point;
                    }
                    fx.Impact(contact,gore,point);
                    if(inFilm)FilmDamage(target,point,contact);
                }
                pendingContacts.Clear();
                if(inFilm){
                    foreach(var mark in scars)mark.Fit(gore>0);
                    foreach(var arm in lostArms)arm.Step(dt);
                }
            }
            FootShadows(left,0,!inFilm);
            FootShadows(right,2,!armory&&!inFilm);
            fx.Begin(clock,dt,fighterClock,armory,grade==2||reduced);
            if(!menu){
                fx.Trail(duel.left,left,0,projection,hitStop?0:Alpha);
                fx.Trail(duel.right,right,1,projection,hitStop?0:Alpha);}
            fx.End();
            Vector3 key=armory?(studio==2?new Vector3(-.83f,.26f,-.35f):studio==1?new Vector3(-.73f,.54f,-.53f):new Vector3(.76f,.56f,-.58f)):
                arena==1?new Vector3(-.48f,.81f,-.44f):arena==2?new Vector3(.74f,.69f,-.35f):
                arena==3?new Vector3(-.74f,.84f,-.38f):new Vector3(.45f,.83f,-.43f);
            if(!armory&&arena>=4){
                bool west=arena==5||arena==6||arena==9||arena==10||arena==13||arena==14||arena==16;
                float elevation=arena==6||arena==13?.39f:arena==4||arena==8?.87f:.69f;
                key=new Vector3(west?.71f:-.71f,elevation,-.48f);
                var sun=VenueLight[arena-4];
                float flash=arena==11?Mathf.Pow(Mathf.Max(0,Mathf.Cos(clock*.79f)),180)*.31f:0;
                Shader.SetGlobalVector("_FieldSun",new Vector4(sun.r,sun.g,sun.b,sun.a+flash));
            }
            Shader.SetGlobalVector("_FieldKey",new Vector4(key.x,key.y,-key.z,0));
            lamps[0].transform.rotation=Quaternion.LookRotation(-key);
            // Keep the fill across the key, including west-facing stages.
            // The warm bounce from lanterns stays below the cool sky rim.
            if(!armory){
                float azimuth=key.x>=0?-1:1;
                lamps[1].transform.rotation=Quaternion.LookRotation(new Vector3(-.78f*azimuth,-.30f,.68f));
                lamps[1].color=arena==0||arena==7?new Color(.77f,.85f,1):new Color(.86f,.92f,1);
                lamps[2].transform.rotation=Quaternion.LookRotation(new Vector3(-.34f*azimuth,-.58f,-.82f));
            }
            lamps[0].shadows=grade==2||reduced||illustrated?LightShadows.None:LightShadows.Soft;
            // Keep 4K output and full material maps. Shift+F10 uses the Ultra shadow atlas.
            int mapSize=grade==3?(uhd&&motionUhd?3072:4096):grade==1?3072:-1;
            if(lamps[0].shadowCustomResolution!=mapSize)lamps[0].shadowCustomResolution=mapSize;
            // Bias the sample along the normal on grazing surfaces. A near-zero
            // separation let the brow and cheek shadow their own texels in
            // close-ups. Keep the contact pass independent for hands and feet.
            lamps[0].shadowBias=grade==3?.042f:.055f;
            lamps[0].shadowNormalBias=.43f;
            lamps[0].shadowStrength=.82f;
#if !JADE_HDRP
            if(inFilm)Direct(dt);
#endif
            floorPass.enabled=!inFilm&&!armory&&!reduced&&grade!=2;
            if(floorPass.enabled)floorPass.Follow(eye,left.root,right.root);
#if !JADE_HDRP && (UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN)
            // Warm the second distance using the actual PSO, lights, vertex
            // formats and MSAA target. A material-only warmup omits these.
            // Draw offscreen once at the start, before the normal presentation.
            if(primeFilmSurfaces&&inFilm&&motionUhd&&eye.targetTexture){
                primeFilmSurfaces=false;
                var previous=RenderTexture.active;
                try{
                    bool changedLeft=left.PrimeOtherDistance(true);
                    bool changedRight=right.PrimeOtherDistance(true);
                    bool dust=fx.PrimeContactParticles(eye);
                    try{PrimeImpactPass(dust||changedLeft||changedRight);}
                    finally{if(dust)fx.ClearContactPrimer();}
                }finally{
                    left.PrimeOtherDistance(false);
                    right.PrimeOtherDistance(false);
                    RenderTexture.active=previous;
                }
            }
#endif
        }
        // A shared material stays resident, while each shadow receives its own opacity.
        // SetPropertyBlock copies the values, so one reusable block is sufficient.
        void ShadowOpacity(Transform shadow,float opacity){
            shadowTint.SetColor("_Tint",new Color(.018f,.012f,.01f,Mathf.Clamp01(opacity)));
            shadow.GetComponent<MeshRenderer>().SetPropertyBlock(shadowTint);
        }
        void FootShadows(FighterView view,int first,bool visible){
            for(int i=0;i<2;i++){
                var shadow=soleShadows[first+i];
                var foot=view.Sole(i);
                bool active=visible&&!view.illustrated&&!view.classic&&foot.y<.21f;
                if(active!=shadow.gameObject.activeSelf)shadow.gameObject.SetActive(active);
                if(!active)continue;
                float weight=1-Mathf.SmoothStep(0,1,Mathf.Max(0,foot.y)/.21f);
                shadow.localPosition=new Vector3(foot.x,-.004f,1.35f);
                float span=view.ContactWidth(i);
                // A lifting foot softens and fades; it must not condense into a black dot.
                shadow.localScale=new Vector3((span>0?span*1.58f:.49f)*view.fighter.stature*(1+.25f*(1-weight)),.058f*(1+.40f*(1-weight)),1);
                ShadowOpacity(shadow,.72f*weight);
            }
        }
        static int Cel(Combatant a){
            if(a==null)return 0;
            if(a.hp<=0)return 11;
            if(a.stun>0&&!a.guarded)return 7;
            if(a.blocking)return 2;
            if(a.attack!=null){
                var m=a.attack;
                if(m.special!=null){
                    int beat=0;
                    while(beat+1<m.Count&&m.age>(m.Beat(beat)+m.Beat(beat+1))/2)beat++;
                    return m.special.poses[Mathf.Min(beat,m.special.poses.Length-1)];
                }
                if(m.key=='e')return m.age<m.hit-2?14:m.age>m.hit+3?15:m.move.pose;
                return m.finisher!=null?m.finisher.pose:m.move.pose;
            }
            if(a.y>0)return 3;
            if(a.dash>0)return 13;
            if(a.clip==1)return a.phase<.25f?1:a.phase<.5f?12:a.phase<.75f?13:0;
            return 0;
        }
        // Remap only the time between contacts. A swing gathers speed into
        // impact, then follows through. Every authored beat remains fixed.
        static float StrikeAge(Fighter fighter,int clip,float age,float span){
            if(clip<4||clip>8&&clip!=12&&clip!=13)return age;
            bool combo=clip==12||clip==13;
            float start=0,end=span;
            if(clip==8){
                foreach(int beat in fighter.special.beats){
                    if(age<=beat){end=beat;break;}
                    start=beat;
                }
            }else{
                int hit;
                if(combo){
                    string route=fighter.combos[clip-12].keys;
                    hit=Mathf.Min(8,fighter.normals.Get(route[route.Length-1]).hit);
                }else hit=clip==7?fighter.distance.hit:fighter.normals.Get("asd"[clip-4]).hit;
                if(age<=hit)end=hit;else start=hit;
            }
            if(age<=start||age>=end)return age;
            float t=(age-start)/(end-start);
            float weight=clip==7?.12f:clip==4?.18f:clip==5?.26f:combo?.38f:clip==8?.32f:.42f;
            // The captured hand paths already have pronounced acceleration.
            // Leave a small individual tempo accent without skipping the release.
            weight*=(combo||clip==7?.18f:.36f)*(.5f+1.42f*FighterView.rhythm[fighter.Rig].pause);
            float slope=(start>0?1-t:0)-(end<span?t:0);
            return age+weight*(end-start)*t*(1-t)*slope;
        }
        void Show(FighterView view,Transform shadow,int side,Combatant actor,float x,float dt)
        {
            // A hit-stop frame has zero elapsed pose time. Re-solving against
            // the raw capture here bypasses the grip follower and moves the
            // hand while the rest of the character is still frozen.
            if(actor!=null&&dt==0&&stopped&&view.ShowPortrait)return;
            var last=side==1?priorL:priorR;
            float height=actor==null?0:Mathf.Lerp(last.y,actor.y,Alpha)*DrawScale;
            if(actor!=null)x=inFilm?(side==1?markL.x:markR.x):PositionX(VisualX(last));
            float scale=view.fighter.stature;
            view.filmOpponent=inFilm?(side==1?duel.right:duel.left):null;
            view.filmFeint=inFilm?duel.Feint(actor):0;
            view.filmSlip=inFilm?duel.Slip(actor):0;
            view.filmPivot=inFilm?duel.Pivot(actor):0;
            view.filmGuard=inFilm?duel.Stance(actor):0;view.filmWear=inFilm?duel.Fatigue(actor):0;
            view.capture=inFilm||capture;view.classic=!inFilm&&classic[view.fighter.id];view.illustrated=!inFilm&&illustrated&&!armory&&view.fighter.id<20&&view.fighter.id!=4&&view.fighter.id!=17;
            view.high=high||armory&&grade!=2;view.ultra=grade==1||high&&!reduced;
            // Keep the warmed pipeline for the entire fight. Switching the
            // material at a camera cut also invalidates its texture bindings.
            view.motionSurface=actor!=null&&!armory&&grade==3&&motionUhd;
            // Use the full-body material at long range. Keep the original
            // portrait, pores and triplanar finish on close cameras.
            view.wideShot=view.motionSurface&&inFilm&&(take==0||take==3||take==4||take==6||take==7);
            view.wideSurface=view.motionSurface&&(!inFilm||view.wideShot);
            view.reduceGeometry=reduced&&!armory;view.cel=Cel(actor);
            view.gearHidden=armory&&GearConcealed;
            view.integrity=actor==null?1:actor.armor*.01f;
            view.blood=actor==null||gore==0?0:actor.bloodMark*(gore==1?.62f:1);
            view.velocity=actor==null?0:actor.vx*side*.16f;
            float fall=actor!=null&&actor.hp<=0&&!practice&&!view.illustrated?Mathf.SmoothStep(0,1,(105-result)/27f):0;
            bool down=actor!=null&&actor.Down&&!view.illustrated;
            float descent=down?Mathf.Lerp(last.clip==11?last.phase:0,actor.phase,Alpha):0;
            if(down)fall=descent;
            view.root.localPosition=inFilm?(side==1?markL:markR):new Vector3(x,height,0);
            float girth=view.WidthScale;
            // A reflection swaps the sword arm and shield arm, reverses thumb
            // chirality and changes the winding of every triangle. Only flat
            // illustrated sprites should ever be reflected. Turn a 3D body
            // around its vertical axis, including its dressed grip sockets.
            bool turn=side<0&&!view.illustrated;
            view.root.localScale=new Vector3((view.illustrated?side:1)*scale*girth,scale,scale*girth);
            float yaw=armory?angle:view.illustrated?0:actor==null?side*Mathf.Clamp(angles[0,view.fighter.Rig]*Mathf.Rad2Deg,14,44):side*1.89f;
            if(actor==null&&!verifying&&!armory&&!view.illustrated){
                view.root.localPosition+=Vector3.up*(1.691f-EyeLine(view));
                yaw=side*PortraitYaw(view);
            }
            if(turn)yaw+=180;
            if(down){
                bool toss=actor.knockdown==ImpactKind.Throw;
                float elapsed=actor.initialStun-actor.stun;
                // Lift is confined to the release. The sweep takes a foot
                // away at floor level instead of launching the defender.
                float release=toss?Mathf.Clamp01(elapsed/19f):0;
                view.root.localPosition+=Vector3.up*(.52f*release*(1-release));
                float rollThrough=4*descent*(1-descent);
                yaw+=side*((toss?32f:-15f)*descent+(toss?22f:-8f)*rollThrough);
            }
            if(inFilm)yaw+=pairFacing+duel.FacingError(actor)+side*(view.filmGuard*(view.fighter.unarmed?10f:4f)+view.filmPivot*3.4f);
            view.root.localRotation=Quaternion.Euler(armory&&zoom==2?5.1f:actor!=null?-1.32f:0,yaw,0);
            int clip=actor==null?0:actor.clip;
            if(actor!=null){
                if(down||actor.hp<=0&&!practice)clip=11;
                else if(actor.Down)clip=9;
                else if(clip==9&&view.FoldOnHit&&!view.classic&&!view.illustrated)clip=0;
                else if(actor.dash>0&&actor.attack==null&&actor.stun==0)clip=10;
                else if(actor.attack?.finisher!=null)clip=actor.attack.finisher==actor.fighter.combos[0]?12:13;
                else if(clip==0&&distant&&(!inFilm||actor.fighter.distance.kind=="bullet"))clip=14;
            }
            if(armory)clip=demoAge>=0?demoClip:pose;
            float phase=Mathf.Repeat(fighterClock*60/view.Ticks(clip)+(side<0?.31f:0),1);
            if(armory&&demoAge>=0)PreviewPose(out clip,out phase);
            if(actor!=null){
                float t=duel.freeze>0||last.clip!=actor.clip||actor.attack!=last.attack?1:Alpha;
                if(clip==2)phase=Mathf.Lerp(last.clip==2?last.phase:0,actor.phase,t);
                else if(clip==1){
                    float travel=last.travel;
                    view.travelPhase=Mathf.Repeat(last.stride-travel*(1-t),1);
                    phase=view.StepTime(view.travelPhase);
                }else if(clip==10){
                    phase=(actor.fighter.dash-Mathf.Lerp(last.dash>0?last.dash:actor.dash,actor.dash,t)+1)/view.Ticks(10);
                }else if(clip==11)phase=down?descent:Mathf.Clamp01((105-result+Alpha)/view.Ticks(11));
                else if(clip>=3&&clip!=14){
                    phase=Mathf.Lerp(last.phase,actor.phase,t);
                    var a=actor.attack;
                    if(a!=null&&a.special==null&&a.finisher==null&&a.hit!=a.move.hit){
                        float age=phase*a.total;
                        if(a.step!=0){
                            float current=Mathf.Max(0,age-(a.step<0?4:0));
                            float beat=a.hit-(a.step<0?4:0);
                            phase=current<=beat?current*a.move.hit/(beat*view.Ticks(clip)):
                                Mathf.Lerp((float)a.move.hit/view.Ticks(clip),1,(age-a.hit)/(a.total-a.hit));
                        }else phase=LinkedTime(age,a.hit,a.move.hit)/view.Ticks(clip);
                    }
                }
            }
            float actionAge=0;
            if(actor?.attack!=null){
                var a=actor.attack;
                float sub=duel.freeze>0||a!=last.attack?1:Alpha;
                actionAge=Mathf.Lerp(last.phase*a.total,a.age,sub);
            }
            view.lookHeight=actor==null?0:((side==1?duel.right:duel.left).y-actor.y)*.87f;
            view.floorX=x*side/(scale*girth);view.floorY=(down?view.root.localPosition.y:height)/scale;
            view.fallKind=down?actor.knockdown:ImpactKind.Blunt;
            bool preview=armory&&Previewing&&view==left&&demonstrator?.fighter==view.fighter;
            float motionDt=preview?dt*demoSpeed:dt;
            // Use the displayed, distance-driven stride for the pelvis as well
            // as the soles. Actor phase runs on a different simulation clock.
            view.stridePhase=clip==1?phase:0;
            view.jumpPhase=clip==3?phase:0;
            var driver=preview?demonstrator:actor;
            if(driver==null&&clip==0)driver=view.Standby;
            if(inFilm){
                view.filmAxis=axisAngle;
                view.SetMeasure(actor,actionAge,side==1?right:left,side==1?markR:markL);
            }
            // Express the opposing guard in actor space, including the
            // displayed body width. Cinema has its own measured contacts.
            view.SetPalmDistance(actor==null||duel==null||inFilm?0:
                Mathf.Abs(PositionX(VisualX(side==1?priorR:priorL))-x)/(scale*girth),
                actor==null||duel==null?0:(side==1?duel.right:duel.left).fighter.number);
            view.SetCommand(driver,preview?demoAge:actionAge);
            if(view.currentMove!=null&&clip>=4&&clip<=7){
                float beat=clip==7?view.fighter.distance.hit:view.fighter.normals.Get("asd"[clip-4]).hit;
                beat=Mathf.Clamp01(beat/view.Ticks(clip));
                float u=view.moveTime;
                phase=u<1?u*beat:Mathf.Lerp(beat,1,u-1);
            }
            view.Drive(driver,preview?demoAge:actionAge,motionDt);
            if((actor?.attack!=null||armory&&Previewing)&&!view.illustrated){
                int span=view.Ticks(clip);
                phase=StrikeAge(view.fighter,clip,phase*span,span)/span;
            }
            view.Animate(clip,phase,motionDt,actor==null?0:actor.hitFlash,overlapFighters&&!armory&&side==1);
            shadow.localPosition=new Vector3(x-side*fall*.65f,.013f,1.5f);
            // A raised fighter's cast shadow becomes broader and less opaque.
            // Clamp height to keep landing/death/preview poses stable.
            float lift=Mathf.Clamp01(Mathf.Max(0,height)/1.15f);
            float spread=Mathf.SmoothStep(0,1,lift);
            shadow.localScale=new Vector3((1.76f+fall)*scale*(1+.60f*spread),.195f*(1+.80f*spread),1);
            ShadowOpacity(shadow,Mathf.Lerp(.76f,.14f,spread));
        }
        void OnGUI(){
            if(roster==null)return;
            if(courtProof&&uhd&&Event.current.type==EventType.Repaint){
                var old=RenderTexture.active;
                try{
                    courtLayers++;Graphics.Blit(uhd,courtProof);RenderTexture.active=courtProof;
                    ArenaHud.Draw(this,roster,player,cpu,duel,arena,paused,practice);
                }finally{RenderTexture.active=old;}
                return;
            }
            ArenaHud.Draw(this,roster,player,cpu,duel,arena,paused,practice);
        }
        void OnDestroy()
        {
            AudioSettings.OnAudioConfigurationChanged-=RestoreSound;
            ClearInjuries();
            CloseUhd();
            left?.Dispose();right?.Dispose();fx?.Dispose();ArenaHud.Release();StudioArt.Release();ReleaseCinema();
            if(materialGrain)Destroy(materialGrain);
            Destroy(photo);Destroy(backdrop);Destroy(shade);
        }
    }
}
