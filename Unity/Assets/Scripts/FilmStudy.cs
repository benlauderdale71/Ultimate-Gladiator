#if UNITY_EDITOR || UNITY_STANDALONE_WIN
using System.Collections;
using System.IO;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Gladiators {
    public sealed partial class BattleArena {
#if UNITY_EDITOR
        const string FilmStudyKey="Gladiators.FilmStudy";
        [MenuItem("Gladiators/Review simulated contacts %&F10")]
        static void ReviewSimulatedContacts(){
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            SessionState.SetBool(FilmStudyKey,true);
            EditorApplication.EnterPlaymode();
        }
        [MenuItem("Gladiators/Review cast and simulated contacts")]
        static void ReviewCast(){
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            SessionState.SetBool(FilmStudyKey+".cast",true);
            ReviewSimulatedContacts();
        }
#if !JADE_HDRP
        // Run the same cast verification from the roster without first
        // recording eight fights. Always restore the selected pair and camera.
        IEnumerator CheckAllPortraits(){
            if(duel!=null||verifying||armory)yield break;
            var state=(player,cpu,clock,fighterClock,wins,losses,round,filmDistance);
            var flags=(eye.enabled,eye.fieldOfView,fx.muted,Application.runInBackground);
            var target=eye.targetTexture;
            var bg=Random.state;
            var folder="Logs/CastCheck-"+System.DateTime.Now.ToString("yyyyMMdd-HHmmss");
            Directory.CreateDirectory(folder);
            verifying=reviewing=true;
            try{
                Application.runInBackground=true;fx.muted=true;eye.enabled=false;
                Debug.Log("CAST_START "+folder);
                yield return StudyCast(folder,true);
            }finally{
                (player,cpu,clock,fighterClock,wins,losses,round,filmDistance)=state;
                verifying=reviewing=false;
                Choose();eye.targetTexture=target;
                (eye.enabled,eye.fieldOfView,fx.muted,Application.runInBackground)=flags;
                Random.state=bg;Present(0);
                Debug.Log("CAST_END "+folder);
            }
        }

#endif
        // Render every production mesh side by side under the same set light.
        // Use publication order rather than save slots so a reported model
        // number also identifies a tile. Skip GUI and pre-painted thumbnails.
        IEnumerator StudyCast(string folder,bool all){
            int[] focus={13,16,18,20,23,44,50,51,53,55,56,90};
            int total=all?book.slots.Length:focus.Length;
            int Number(int i)=>all?i+1:focus[i];
            const int w=256,h=320,cols=6,rows=4,tiles=cols*rows;
            var page=new Texture2D(w*cols,h*rows,TextureFormat.RGB24,false);
            var target=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32);
            var prev=eye.targetTexture;
            float aspect=eye.aspect;
            int bad=0,count=0;
            try{
                for(int k=0;k<total;k+=2){
                    player=book.slots[Number(k)-1];cpu=book.slots[Number((k+1)%total)-1];
                    Choose();StartMatch(false,true,false,true,4321+k);intro=8;
                    Present(Tick);yield return null;
                    Present(Tick);
                    for(int s=0;s<2&&k+s<total;s++){
                        var f=s==0?left:right;
                        var heading=Quaternion.Euler(0,axisAngle,0);
                        Vector3 neck=heading*f.surface.joint[4];
                        var aimAt=neck-Vector3.up*.233f;
                        var cameraPoint=aimAt+heading*new Vector3(s==0?1.29f:-1.29f,.28f,-1.65f);
                        eye.targetTexture=target;eye.aspect=w/(float)h;eye.fieldOfView=32;
                        eye.transform.SetPositionAndRotation(cameraPoint,Quaternion.LookRotation(aimAt-cameraPoint));
                        film.SetVector("_Lens",new Vector4(2.08f,.62f,9,0));
                        film.SetVector("_Grade",new Vector4(1,1,0,0));
                        eye.Render();
                        var active=RenderTexture.active;
                        RenderTexture.active=target;
                        int tile=count%tiles;
                        page.ReadPixels(new Rect(0,0,w,h),w*(tile%cols),h*(rows-1-tile/cols),false);
                        RenderTexture.active=active;eye.targetTexture=prev;eye.aspect=aspect;
                        int purple=0,valid=0;
                        for(int y=16;y<h;y+=12)for(int x=28;x<w-28;x+=12){
                            var color=page.GetPixel(w*(tile%cols)+x,h*(rows-1-tile/cols)+y);
                            if(color.maxColorComponent>.085f)valid++;
                            if(color.r>.8f&&color.g<.1f&&color.b>.8f)purple++;
                        }
                        if(purple>15||valid<45||f.fighter.number!=Number(count)){
                            bad++;Debug.LogError($"CAST_INVALID {f.fighter.number} {f.fighter.title} purple={purple} lit={valid}");
                        }
                        if(++count%tiles==0||count==total){
                            if(count%tiles!=0){
                                int extra=tiles-count%tiles;
                                for(int blank=tiles-extra;blank<tiles;blank++)
                                    page.SetPixels(w*(blank%cols),h*(rows-1-blank/cols),w,h,new Color[w*h]);
                            }
                            page.Apply(false);
                            File.WriteAllBytes(Path.Combine(folder,(all?"Cast":"Close")+((count-1)/tiles)+".jpg"),page.EncodeToJPG(95));
                            Debug.Log($"CAST_REVIEW {count}/{total} bad={bad}");
                        }
                    }
                    if(count%tiles==0)yield return Resources.UnloadUnusedAssets();
                }
            }finally{
                eye.targetTexture=prev;eye.aspect=aspect;
                Destroy(page);RenderTexture.ReleaseTemporary(target);
            }
        }
        // Record actual meshes with the same camera, clock and contact gate
        // used by F5. Keep the small contact sheets out of the player.
#if !JADE_HDRP
        [InitializeOnLoadMethod]
        static void ContactStudyStart(){EditorApplication.update+=ContactStudyPoll;}
        static double nextContactStudy;
        static void ContactStudyPoll(){
            if(reviewing||EditorApplication.timeSinceStartup<nextContactStudy)return;
            nextContactStudy=EditorApplication.timeSinceStartup+.75;
            if(!Application.isPlaying||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
            const string request="Logs/Contact.once";
            if(!File.Exists(request))return;
            var game=FindAnyObjectByType<BattleArena>();
            if(!game||!game.enabled||game.fx==null||game.roster==null||game.duel!=null||game.verifying)return;
            string mode=File.ReadAllText(request).Trim();
            File.Delete(request);
            game.StartCoroutine(game.ReviewContacts(mode));
        }
        IEnumerator ReviewContacts(string mode){
            var background=Application.runInBackground;
            var muted=fx.muted;
            var old=(player,cpu,clock,fighterClock,wins,losses,round);
            verifying=reviewing=true;fx.muted=true;Application.runInBackground=true;
            try{
                // Editor-only diagnostics. An empty request keeps the five
                // short replays. A single-pair trace is never a full run.
                int focus=mode.StartsWith("pair ")&&int.TryParse(mode.Substring(5),out int n)&&n>=0&&n<5?n:-1;
                yield return StudyFights(true,mode=="full"||focus>=0,focus);
            }finally{
                (player,cpu,clock,fighterClock,wins,losses,round)=old;
                Application.runInBackground=background;
                verifying=reviewing=false;
                fx.muted=muted;
                Choose();Present(0);
            }
        }

        // Logs/Review.once = seriescheck. Exercise the actual selector commands,
        // then restart with reproducible seeds. Leave HP, contact, damage and
        // round transitions entirely under the live simulation's control.
        IEnumerator ReviewFilmSeries(){
            if(duel!=null||armory||verifying){
                Debug.LogWarning("SERIES_END skipped, return to the fighter roster first.");
                yield break;
            }
            var selection=(player,cpu,clock,fighterClock,wins,losses,round,seriesSeed,filmDistance);
            var flags=(fx.muted,Application.runInBackground,guideOpen,showCombinations,history,click,query);
            var control=(paused,practice,dummyGuard,slow,input,accumulator,stopped,distant);
            var state=(watched,Readout,priorL,priorR,demoAge,intro,result,eye.enabled,eye.aspect);
            var prevRandom=Random.state;
            var art=(bool[])classic.Clone();
            int priorFaults=faults;
            bool complete=false;
            void Require(bool ok,string reason){
                if(!ok)throw new System.InvalidOperationException("SERIES_CHECK "+reason);
            }
            bool Fresh(Combatant p)=>p.hp==100&&p.guard==100&&p.attack==null&&!p.disarmed&&
                p.shots.Count==0&&p.clinch==0&&p.purchase==0&&p.bloodLoss==0&&p.stun==0;
            reviewing=verifying=true;
            Application.logMessageReceived+=Fault;
            try{
                fx.muted=true;Application.runInBackground=true;eye.enabled=false;
                guideOpen=showCombinations=false;history=-1;query=null;
                for(int run=0;run<2;run++){
                    bool series=run==0;
                    string mode=series?"K":"F5";
                    int seed=series?23341:51049;
                    Random.InitState(seed);
                    player=book.slots[series?12:50];cpu=book.slots[series?16:48];
                    classic[player]=classic[cpu]=false;
                    clock=fighterClock=0;
                    Choose();
                    filmDistance=0;
                    for(int j=1;j<=3;j++){
                        click=KeyCode.B;Controls(Tick);click=KeyCode.None;
                        Require(filmDistance==j%3,"range selection");
                    }
                    click=series?KeyCode.K:KeyCode.F5;
                    Controls(Tick);click=KeyCode.None;
                    Require(duel!=null&&duel.simulation&&duel.deferContact&&inFilm&&cinematicSeries==series,
                        mode+" did not open the expected film mode");
                    StartMatch(false,true,false,true,seed,series);
                    Debug.Log($"SERIES_START mode={mode} fighters={left.fighter.number}/{right.fighter.number} seed={seed}");
                    int w=0,l=0,index=0;
                    while(true){
                        index++;
                        var current=duel;
                        Require(index<=(series?4:1)&&round==index&&wins==w&&losses==l&&!Ended&&
                            current.simulation&&current.deferContact&&!current.finished&&current.FilmFrame==0&&
                            cinematicSeries==series&&inFilm&&watched==null&&result==0,mode+" invalid round "+index);
                        Require(Fresh(current.left)&&Fresh(current.right)&&!current.PendingFilmHit&&
                            pendingContacts.Count==0&&scars.Count==0&&lostArms.Count==0&&
                            left.weaponBlood==0&&right.weaponBlood==0&&!left.surface.valid&&!right.surface.valid,
                            mode+" retained damage or contact state in round "+index);
                        int landed=0,blocks=0,unmeasured=0,ticks=0;
                        float largestGap=0;
                        void Count(Duel.ContactReport hit){
                            var f=hit.source==current.left?left:right;
                            if(!f.hasStrikePoint||!(f.contactGap<=.005f))unmeasured++;
                            else largestGap=Mathf.Max(largestGap,f.contactGap);
                            if(hit.blocked)blocks++;else landed++;
                        }
                        current.OnContact+=Count;
                        try{
                            // Accelerate the intro and skip only empty ticks.
                            // Every pending contact receives a fitted pair.
                            intro=8;
                            yield return null;
                            while(!current.finished&&ticks<5400){
                                double deadline=Time.realtimeSinceStartupAsDouble+.024;
                                for(int view=0;view<5&&!current.finished;view++){
                                    int skip=0;
                                    do{TickDuel();skip++;ticks++;}
                                    while(skip<2&&!current.PendingFilmHit&&!current.finished);
                                    accumulator=Tick*.999f;clock+=Tick*skip;Present(Tick*skip);
                                    if(Time.realtimeSinceStartupAsDouble>=deadline)break;
                                }
                                yield return null;
                            }
                        }finally{current.OnContact-=Count;}
                        if(current.winner>0)w++;else if(current.winner<0)l++;
                        bool decided=!series||w>=2||l>=2;
                        Debug.Log($"SERIES_ROUND mode={mode} round={index} score={wins}/{losses} finished={current.finished} ended={Ended} ticks={ticks} landed={landed} blocked={blocks} unmeasured={unmeasured} maxGap={largestGap:F4}");
                        Require(current.finished&&landed>0&&unmeasured==0&&result>0&&wins==w&&losses==l&&
                            Ended==decided&&!current.PendingFilmHit,mode+" result or contact failure in round "+index);
                        Require(decided?Mathf.Min(current.left.hp,current.right.hp)<=0:
                            current.left.hp>0&&current.right.hp>0,mode+" incorrect stoppage");
                        // Use the live countdown. The next duel must be created
                        // by StepDuel, never by the review loop.
                        int hold=result;
                        for(int i=0;i<hold;i++){
                            TickDuel();
                            if((i+1)%32==0)yield return null;
                        }
                        Require(wins==w&&losses==l&&result==0,mode+" score changed during recovery");
                        if(decided){
                            TickDuel();
                            Require(duel==current&&round==index&&Ended&&wins==w&&losses==l&&
                                (!series||index>=2),mode+" continued after the decision");
                            break;
                        }
                        Require(duel!=current&&round==index+1,mode+" failed to advance");
                    }
                }
                complete=true;
            }finally{
                bool restored=false;
                try{
                    (player,cpu,clock,fighterClock,wins,losses,round,seriesSeed,filmDistance)=selection;
                    art.CopyTo(classic,0);
                    (fx.muted,Application.runInBackground,guideOpen,showCombinations,history,click,query)=flags;
                    eye.enabled=state.enabled;
                    Choose();
                    (paused,practice,dummyGuard,slow,input,accumulator,stopped,distant)=control;
                    (watched,Readout,priorL,priorR,demoAge,intro,result,eye.enabled,eye.aspect)=state;
                    Require(duel==null&&!cinematicSeries&&!inFilm&&pendingContacts.Count==0,"selector not restored");
                    verifying=false;
                    LightRig();Present(0);
                    restored=true;
                }finally{
                    Application.logMessageReceived-=Fault;
                    reviewing=verifying=false;Random.state=prevRandom;
                    Debug.Log($"SERIES_END complete={complete&&restored} errors={faults-priorFaults+(complete&&restored?0:1)}");
                    faults=priorFaults;
                }
            }
        }
#endif
#endif
        IEnumerator StudyFights(bool quick=false,bool complete=false,int focus=-1,bool pilot=false){
            int[,] pairs={{3,1},{1,3},{26,32},{48,53},{17,18},{0,5},{book.slots[89],book.slots[76]},{book.slots[49],book.slots[55]}};
            if(pilot){
                // Publication IDs rather than storage indices. Keep the original
                // five benchmark fights separate for unchanged comparisons.
                int[,] rosterPairs={{13,17},{17,13},{51,49},{49,51},{71,74},{74,71},{49,17},{17,49}};
                pairs=new int[rosterPairs.GetLength(0),2];
                for(int i=0;i<pairs.GetLength(0);i++)for(int j=0;j<2;j++)pairs[i,j]=book.slots[rosterPairs[i,j]-1];
            }
            const int w=480,h=270;
            string folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../Logs"));
            if(quick){
                // Standalone verification should leave the installed player
                // identical before and after recording contact evidence.
                if(!Application.isEditor&&!string.IsNullOrEmpty(Application.consoleLogPath)){
                    string output=Path.GetDirectoryName(Application.consoleLogPath);
                    if(!string.IsNullOrEmpty(output))folder=output;
                }
                folder=Path.Combine(folder,"Contacts-"+System.DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
                Directory.CreateDirectory(folder);
                Debug.Log("FILM_START "+folder);
            }
            using var sample=quick?new StreamWriter(Path.Combine(folder,"clearance.csv")):null;
            using var endings=quick?new StreamWriter(Path.Combine(folder,"clearance.csv.ends")):null;
            endings?.WriteLine("pair,tick,finished,samples,landed");
            sample?.WriteLine("pair,tick,number,bodyMm,guardMm,steelMm,crossed");
            var sheet=new Texture2D(w*3,h*3,TextureFormat.RGB24,false);
            var frame=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32);
            var oldTarget=eye.targetTexture;
            var aspect=eye.aspect;
            int errors=0;
            Application.logMessageReceived+=Fault;
            try{
                for(int pair=0;pair<(quick&&!pilot?5:pairs.GetLength(0));pair++){
                    if(focus>=0&&pair!=focus)continue;
                    player=pairs[pair,0];cpu=pairs[pair,1];Choose();
                    StartMatch(false,true,false,true,pilot?7139:23341+pair);
                    intro=pilot?0:8;
                    int swings=0,landed=0,blocks=0,deep=0,pierced=0,samples=0,stills=0,tick=0,other=0;
                    float worst=0,largestGap=0;
                    void Count(Duel.ContactReport hit){
                        var f=hit.source==duel.left?left:right;
                        if(!f.hasStrikePoint){other++;return;}
                        largestGap=Mathf.Max(largestGap,f.contactGap);
                        if(hit.blocked)blocks++;else landed++;
                    }
                    duel.OnContact+=Count;
                    void Measure(FighterView f,FighterView enemy){
                        var a=f.surface;
                        if(!a.weapon)return;
                        var t=enemy.surface.Trace(a.hilt,a.mid,a.tip,a.axe,false,true);
                        samples++;worst=Mathf.Min(worst,t.gap);
                        if(quick){
                            var b=enemy.surface;
                            var guard=b.Trace(a.hilt,a.mid,a.tip,a.axe,false);
                            var steel=b.Trace(a.hilt,a.mid,a.tip,a.axe,true);
                            float gap=Mathf.Min(t.gap,Mathf.Min(steel.gap,guard.gap));
                            if(!(gap>=-.005f)){
                                deep++;
                                if(deep<=3)Debug.Log($"FILM_OVERLAP pair={pair} tick={tick} source={f.fighter.title} gap={gap:F6}");
                            }
                            sample.WriteLine(System.FormattableString.Invariant($"{pair},{tick},{f.fighter.number},{t.gap*1000:F3},{(guard.kind==FilmSurface.Kind.Shield?guard.gap*1000:0):F3},{(steel.kind==FilmSurface.Kind.Steel?steel.gap*1000:0):F3},{(b.AcrossGuard(a.hilt,a.mid,a.tip)?1:0)}"));
                        }
                        if(!quick&&t.gap<-.055f)deep++;
                        if(enemy.surface.AcrossGuard(a.hilt,a.mid,a.tip)){
                            pierced++;
                            if(pierced<=3)Debug.Log($"FILM_BOARD pair={pair} tick={tick} source={f.fighter.title} gap={enemy.surface.Trace(a.hilt,a.mid,a.tip,a.axe,false).gap:F3}");
                        }
                    }
                    void Still(){
                        eye.targetTexture=frame;eye.aspect=w/(float)h;
                        eye.Render();
                        var prev=RenderTexture.active;
                        RenderTexture.active=frame;
                        sheet.ReadPixels(new Rect(0,0,w,h),w*(stills%3),h*(2-stills/3),false);
                        RenderTexture.active=prev;eye.targetTexture=oldTarget;eye.aspect=aspect;
                        stills++;
                    }
                    for(int pre=0;pre<12;pre++){Present(Tick);yield return null;}
                    int views=0;
                    // Reproduce the opening clash at several weapon lengths, and
                    // run the default pairing to the last contact.
                    bool full=complete||(pair==0&&!quick);
                    while(!duel.finished&&tick<(full?5400:pilot?420:quick?300:440)){
                        int skip=0;
                        do{
                            TickDuel();skip++;tick++;
                            if(duel.left.attack?.age==1&&left.BladeAttack(duel.left.attack))swings++;
                            if(duel.right.attack?.age==1&&right.BladeAttack(duel.right.attack))swings++;
                        }while(!pilot&&skip<2&&!duel.PendingFilmHit&&!duel.finished);
                        accumulator=Tick*.999f;
                        clock+=Tick*skip;Present(Tick*skip);
                        Measure(left,right);Measure(right,left);
                        if(pilot){
                            // Include empty hands and unarmed bodies. A zero weapon count is
                            // expected for two unarmed participants. Check both sides each tick.
                            for(int j=0;j<2;j++){
                                var v=j==0?left:right;
                                if(!(v.Sole(0).sqrMagnitude<144&&v.Sole(1).sqrMagnitude<144&&
                                     v.root.TransformPoint(v.FaceCenter).sqrMagnitude<144))
                                    throw new System.InvalidOperationException("Invalid pilot pose "+pair+"/"+tick);
                            }
                        }
                        var a=duel.left.attack??duel.right.attack;
                        if(stills<9&&a!=null&&(a.age==a.hit||a.age==a.hit-5||a.age==a.hit+5||
                            left.hasStrikePoint||right.hasStrikePoint))Still();
                        if(++views%10==0)yield return null;
                    }
                    if(stills>0){
                        while(stills<9)Still();
                        sheet.Apply(false);
                        File.WriteAllBytes(Path.Combine(folder,"Exchange"+pair+".jpg"),sheet.EncodeToJPG(93));
                    }
                    if((full&&(!duel.finished||landed==0))||other!=0||!(largestGap<=.005f)||(quick?deep>0||pierced>0:deep>samples*.02f))errors++;
                    if(pilot){
                        if(tick<420&&!duel.finished||landed+blocks==0)errors++;
                        Debug.Log($"PILOT pair={pair} poses={tick*2} strikePoints={landed+blocks} weaponSamples={samples}");
                    }
                    sample?.Flush();
                    endings?.WriteLine($"{pair},{tick},{(duel.finished?1:0)},{samples},{landed}");
                    endings?.Flush();
                    Debug.Log($"FILM_TEST {pair} {left.fighter.title}/{right.fighter.title} ticks={tick} finished={duel.finished} swings={swings} landed={landed} blocked={blocks} other={other} samples={samples} deep={deep} throughShield={pierced} worst={worst:F3} maxContactGap={largestGap:F3}");
                    yield return null;
                }
                if(quick)yield break;
#if UNITY_EDITOR
                bool all=SessionState.GetBool(FilmStudyKey+".cast",false);
                SessionState.EraseBool(FilmStudyKey+".cast");
                yield return StudyCast(folder,all);
#endif
            }finally{
                Application.logMessageReceived-=Fault;
                eye.targetTexture=oldTarget;eye.aspect=aspect;
                Destroy(sheet);RenderTexture.ReleaseTemporary(frame);
                Debug.Log($"FILM_END errors={errors+faults}");
#if UNITY_EDITOR
                if(!quick)EditorApplication.ExitPlaymode();
#else
                Application.Quit(errors+faults==0?0:1);
#endif
            }
        }
    }
}
#endif
