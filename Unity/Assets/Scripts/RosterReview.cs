#if UNITY_EDITOR && !JADE_HDRP
using System;
using System.IO;
using System.Collections;
using UnityEngine;
using UnityEditor;

namespace Gladiators {
    internal sealed partial class FighterView {
        internal Material ReviewSurface=>fieldBody?.surface.sharedMaterial;
        internal void OpenReviewEyes(){
            if(ReviewSurface)ReviewSurface.SetFloat("_Blink",0);
            if(skin)skin.SetFloat("_Blink",0);
        }
        internal void ReviewEquipment(bool visible)=>gear.SetVisible(visible&&!fighter.unarmed);
    }

    public sealed partial class BattleArena {
        static bool reviewing;
        [InitializeOnLoadMethod]
        static void ReviewStart(){EditorApplication.update+=ReviewPoll;}
        static double nextReview;
        static void ReviewPoll(){
            if(reviewing){EditorApplication.QueuePlayerLoopUpdate();return;}
            if(EditorApplication.timeSinceStartup<nextReview)return;
            nextReview=EditorApplication.timeSinceStartup+.75;
            if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;
            if(File.Exists("Logs/ReviewRefresh.once")){
                File.Delete("Logs/ReviewRefresh.once");
                AssetDatabase.Refresh();
                if(Application.isPlaying)ArenaHud.InvalidateCourtPortraits();
                return;
            }
            if(!Application.isPlaying||!EditorApplication.isPlayingOrWillChangePlaymode)return;
            const string file="Logs/Review.once";
            const string menu="Logs/CourtReview.once";
            const string menus="Logs/ReviewScreens.once";
            if(!File.Exists(file)&&!File.Exists(menu)&&!File.Exists(menus))return;
            var game=FindAnyObjectByType<BattleArena>();
            if(!game||game.fx==null||!game.enabled||game.roster==null)return;
            if(File.Exists(menus)&&!game.verifying&&game.duel==null){
                File.Delete(menus);
                game.StartCoroutine(game.ReviewScreens());
                return;
            }
            if(File.Exists(menu)){
                File.Delete(menu);
                // Primitive call counts in CinemaSets.cs at ce8df14, using
                // the same per-block, tube, fabric, crag and clump counter.
                int[] baseline={318,1215,622,170,205,321,1325,631,930,380,302,635,1037,420,540,880,2906,1230};
                for(int i=0;i<baseline.Length;i++)new CinemaSetBuilder(i).Inspect(baseline[i]);
                game.StartCoroutine(game.ReviewCourt());
                return;
            }
            string requested=File.ReadAllText(file).Trim();
            File.Delete(file);
            game.StartCoroutine(game.ReviewRoster(requested));
        }
        // Editor-only screen study. Use in a disposable Play session.
        // Read the interactive Game view at its actual resolution.
        internal Vector2Int reviewSize;
        IEnumerator ReviewScreens(){
            string folder=Path.Combine("Logs","Menus-"+DateTime.Now.ToString("yyyyMMdd-HHmmss"));
            Directory.CreateDirectory(folder);
            var before=Application.runInBackground;
            Application.runInBackground=true;
            var selection=(player,cpu,headGearVisible,account,query,guideOpen,helpOpen);
            var reading=(readerY,readerEnd,helpKeys);
            var prior=(fx.muted,largeType,altKeys,personalKeys,guideSlot,history,armory,zoom,angle,compare);
            reviewing=verifying=true;fx.muted=true;
            Debug.Log("MENU_BEGIN "+folder);
            try{
                foreach(string page in new[]{"Selection","Help","AllKeys","Match","Punctuation","Guide","Last","Profile","End","Narrow","NarrowEnd","Helmet","Viking","VikingTurn","VikingWide","VikingNarrow","Hidden","Shown"}){
                    switch(page){
                        case "Help":reviewSize=new Vector2Int(1280,720);helpKeys=false;helpOpen=true;break;
                        case "AllKeys":helpKeys=true;break;
                        case "End":case "NarrowEnd":readerY=readerEnd;break;
                        case "Narrow":reviewSize=new Vector2Int(1024,768);readerY=0;break;
                        case "Match":helpOpen=false;query="Samurai";RefreshFind();break;
                        case "Punctuation":query="?!";RefreshFind();break;
                        case "Guide":query=null;guideOpen=true;guideSlot=0;break;
                        case "Last":largeType=true;guideSlot=55;break;
                        case "Profile":
                            guideOpen=false;altKeys=true;personalKeys="ZYX123";
                            OpenProfile(73);ReadPage(account.chapters.Length-2);break;
                        case "Helmet":reviewSize=Vector2Int.zero;
                            history=-1;largeType=altKeys=false;armory=true;zoom=2;headGearVisible=false;
                            angle=ReviewAngle;LightRig();break;
                        case "Viking":
                            player=Array.FindIndex(roster.fighters,f=>f.number==13);
                            Choose();headGearVisible=true;zoom=2;angle=ReviewAngle;break;
                        case "VikingTurn":angle+=42f;break;
                        case "VikingWide":reviewSize=new Vector2Int(1280,720);angle=ReviewAngle;break;
                        case "VikingNarrow":reviewSize=new Vector2Int(1024,768);angle+=42f;break;
                        case "Hidden":
                            reviewSize=Vector2Int.zero;headGearVisible=false;
                            player=Array.FindIndex(roster.fighters,f=>f.number==38);
                            Choose();angle=ReviewAngle;break;
                        case "Shown":headGearVisible=true;break;
                    }
                    for(int j=0;j<5;j++){Present(Tick);yield return null;}
                    yield return new WaitForEndOfFrame();
                    var image=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
                    var previous=RenderTexture.active;
                    try{
                        RenderTexture.active=null;
                        image.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0,false);
                        File.WriteAllBytes(Path.Combine(folder,page+".png"),image.EncodeToPNG());
                        Debug.Log("MENU_STUDY "+page+" "+Screen.width+"x"+Screen.height+" canvas="+reviewSize+" scroll="+readerY+"/"+readerEnd);
                    }finally{RenderTexture.active=previous;Destroy(image);}
                }
            }finally{
                Application.runInBackground=before;
                (fx.muted,largeType,altKeys,personalKeys,guideSlot,history,armory,zoom,angle,compare)=prior;
                (player,cpu,headGearVisible,account,query,guideOpen,helpOpen)=selection;
                reviewSize=Vector2Int.zero;(readerY,readerEnd,helpKeys)=reading;
                reviewing=verifying=false;
                Choose();LightRig();
                Debug.Log("MENU_END "+folder);
            }
        }
        IEnumerator ReviewCourt(){
            yield return new WaitForEndOfFrame();
            var image=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
            var previous=RenderTexture.active;
            try{
                RenderTexture.active=null;
                image.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0,false);
                File.WriteAllBytes("Logs/CourtReview.png",image.EncodeToPNG());
            }finally{
                RenderTexture.active=previous;
                Destroy(image);
            }
        }
        [MenuItem("Gladiators/Review standing and walking",true)]
        static bool CanReview()=>Application.isPlaying&&!reviewing;
        [MenuItem("Gladiators/Review standing and walking")]
        static void ReviewNow(){
            var game=FindAnyObjectByType<BattleArena>();
            if(game&&game.enabled&&game.fx!=null)game.StartCoroutine(game.ReviewRoster("all"));
        }
        IEnumerator ReviewRoster(string request){
            if(request=="disarm"||request.StartsWith("disarm:",StringComparison.Ordinal)){
                yield return ReviewDisarms(request);yield break;
            }
            if(request=="gpu"){yield return RenderStudy();yield break;}
            if(request=="frames"){reviewing=true;try{yield return FrameTest();}finally{reviewing=false;}yield break;}
            if(request=="castall"){yield return CheckAllPortraits();yield break;}
            if(request=="commands"){yield return ReviewCommands();yield break;}
            if(request=="seriescheck"){yield return ReviewFilmSeries();yield break;}
            if(request=="sumocombos"){yield return ReviewSumoCombos();yield break;}
            if(request=="sumostudy"){yield return ReviewSumoCombos(true);yield break;}
            reviewing=true;
            string folder="Logs/Posture-"+DateTime.Now.ToString("yyyyMMdd-HHmmss");
            Directory.CreateDirectory(folder);
            Debug.Log("Posture review "+folder+" roster="+roster.fighters.Length);
            var stage=new GameObject("Fitting stage");
            stage.transform.position=Vector3.up*40;
            var camera=stage.AddComponent<Camera>();
            camera.enabled=false;
            camera.orthographic=true;camera.orthographicSize=1.18f;
            camera.nearClipPlane=.02f;camera.farClipPlane=12;
            camera.backgroundColor=new Color(.16f,.18f,.21f);
            camera.clearFlags=CameraClearFlags.SolidColor;
            camera.allowHDR=true;
            var buffer=RenderTexture.GetTemporary(760,980,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,2);
            var photo=new Texture2D(buffer.width,buffer.height,TextureFormat.RGB24,false);
            var joints=new Vector3[18];
            var ids=new System.Collections.Generic.HashSet<int>();
            bool strikes=request.StartsWith("fight:",StringComparison.Ordinal);
            bool kicks=request.StartsWith("kick:",StringComparison.Ordinal);
            bool fall=request.StartsWith("fall:",StringComparison.Ordinal);
            bool metrics=request.StartsWith("test:",StringComparison.Ordinal);
            bool layers=request.StartsWith("layers:",StringComparison.Ordinal);
            bool proof=request.StartsWith("proof:",StringComparison.Ordinal);
            bool faces=proof||layers||request.StartsWith("face:",StringComparison.Ordinal);
            bool movie=strikes||kicks||fall||metrics||request.StartsWith("walk:",StringComparison.Ordinal);
            if(fall)camera.orthographicSize=1.59f;
            if(faces){camera.orthographicSize=.35f;request=request.Substring(layers?7:proof?6:5);}
            if(strikes||kicks)camera.orthographicSize=1.285f;
            if(movie)request=request.Substring(strikes?6:5);
            bool quick=request=="quick"||request.StartsWith("quick:",StringComparison.Ordinal);
            if(quick && request.Length>5)request=request.Substring(6);
            foreach(string key in request.Split(','))if(int.TryParse(key,out var id))ids.Add(id);
            int done=0;
            bool previousBackground=Application.runInBackground;
            try{
                Application.runInBackground=true;
                FighterView.inspectFabric=strikes||fall||kicks;
                using(var stretch=FighterView.inspectFabric?new StreamWriter(Path.Combine(folder,"fabric.csv")):null)
                using(var strikesLog=kicks?new StreamWriter(Path.Combine(folder,"kicks.csv")):null)
                using(var body=fall?new StreamWriter(Path.Combine(folder,"fall.csv")):null)
                using(var boards=new StreamWriter(Path.Combine(folder,"shields.csv")))
                using(var file=new StreamWriter(Path.Combine(folder,"posture.csv"))){
                    strikesLog?.WriteLine("Number,Field,Sample,Slot,Leg,Line,Time,StrikeX,StrikeY,StrikeZ,KneeX,KneeY,SupportY,Valid");
                    body?.WriteLine("Number,Sample,Phase,Side,Upper,Forearm,Thigh,Shin,ElbowBend,KneeBend,HeadY,HipY");
                    boards.WriteLine("Number,Clip,Sample,Grip,WidthM,HeightM,PalmOffsetMm,BandOffsetMm,WristToElbow");
                    stretch?.WriteLine("Number,Clip,Sample,Edges,PriorPeak,FinalPeak,PriorExcess,FinalExcess");
                    file.WriteLine("Number,Slot,Field,Clip,Sample,Side,HipX,HipY,HipZ,KneeX,KneeY,KneeZ,AnkleX,AnkleY,AnkleZ,Flexion,Forward,Length,Valid");
                    foreach(int slot in book.slots){
                        var f=roster.fighters[slot];
                        int n=f.number;
                        if(ids.Count>0&&!ids.Contains(n))continue;
                        var v=new FighterView(f,transform);
                        try{
                            fx.BindMotion(v);v.BeginRound();v.high=v.ultra=true;v.integrity=1;
                            v.capture=capture;
                            var actor=v.Standby;
                            CombatMove[] kicksByLeg=null;
                            if(kicks){
                                kicksByLeg=new CombatMove[2];
                                for(int j=0;j<CombatBook.Count;j++){
                                    var move=CombatBook.Get(f,j);
                                    if(move.lower&&kicksByLeg[move.leg-1]==null)kicksByLeg[move.leg-1]=move;
                                }
                            }
                            v.root.position=Vector3.up*40;
                            v.root.rotation=Quaternion.identity;
                            bool snap=proof||ids.Count>0||Array.IndexOf(new[]{1,2,4,13,17,22,33,40,51,55,60,68,70,91,104,114},n)>=0;
                            for(int i=-7;i<(faces?0:strikes?120:kicks?64:fall?55:movie?90:16);i++){
                                if(quick && i!= -7 && i!= -4 && i!= -1 && i!=0 && i!=3 && i!=5 && i!=10 && i!=15)continue;
                                int clip=actor.clip=i<0?0:1;
                                float distance=movie?i*1.2f/30:v.WalkMetres*i/16f;
                                float phase=i<0?(i+7)*.04f:Mathf.Repeat(distance/v.WalkMetres,1);
                                v.stridePhase=i<0?0:phase;
                                v.floorX=i<0?0:distance;
                                actor.vx=i<0?0:f.speed*.66f;
                                float dt=quick?.1f:i<0?1f/20:movie?1f/30:1f/28;
                                float age=0;
                                if(strikes){
                                    actor.vx=v.floorX=v.stridePhase=0;
                                    actor.attack=null;
                                    clip=actor.clip=0;
                                    phase=Mathf.Repeat((i+7)*2f/v.Ticks(0),1);
                                    // Record three complete move envelopes. Keep their
                                    // actual hit-to-recovery ratio and authored clip time.
                                    int block=i/40,local=i%40-6;
                                    if(local>=0&&local<31){
                                        char key="asd"[block];
                                        var m=f.normals.Get(key);
                                        int total=m.hit+m.recovery;
                                        age=total*local/31f;
                                        actor.attack=new Attack{key=key,path=key.ToString(),hit=m.hit,
                                            age=(int)age,total=total,move=m,range=m.range,ranged=f.ranged&&key=='d'};
                                        clip=actor.clip=4+block;
                                        int span=v.Ticks(clip);
                                        phase=StrikeAge(f,clip,age*span/total,span)/span;
                                        dt=total/(31f*60);
                                    }
                                }
                                if(fall&&i>=0){
                                    actor.vx=actor.hp=v.floorX=v.stridePhase=0;
                                    actor.attack=null;clip=actor.clip=11;
                                    phase=Mathf.Clamp01(2f*i/v.Ticks(11));
                                }
                                if(kicks&&i>=0){
                                    actor.vx=v.floorX=v.stridePhase=0;
                                    int local=i%32;
                                    var move=kicksByLeg[i/32];
                                    if(move==null)throw new InvalidOperationException("No strike for leg "+(i/32+1)+" on "+n);
                                    if(local==0)Duel.BeginCommand(actor,move);
                                    if(local>24){
                                        actor.attack=null;clip=actor.clip=0;
                                        phase=(local-25)*.042f;
                                        v.SetCommand(actor,0);
                                    }else{
                                        age=local<=12?move.hit*local/12f:move.hit+move.recovery*(local-12)/12f;
                                        actor.attack.age=(int)age;
                                        v.SetCommand(actor,age);
                                        clip=actor.clip=move.pose;
                                        int span=v.Ticks(clip);
                                        float beat=(float)f.normals.s.hit/span;
                                        float cycle=v.moveTime<1?v.moveTime*beat:Mathf.Lerp(beat,1,v.moveTime-1);
                                        phase=StrikeAge(f,clip,cycle*span,span)/span;
                                        dt=(local<=12?move.hit:move.recovery)/(12f*60);
                                    }
                                }
                                actor.phase=phase;
                                v.Drive(actor,age,dt);
                                v.Animate(clip,phase,dt,0);
                                if(i< -1)continue;
                                v.FilmJoints(joints,false);
                                v.ReviewBoard(boards,i,joints);
                                if(stretch!=null){
                                    v.MeasureFabric(out int edges,out float before,out float after,out float prior,out float final);
                                    if(edges>0)stretch.WriteLine(FormattableString.Invariant($"{n},{clip},{i},{edges},{before:F5},{after:F5},{prior:F6},{final:F6}"));
                                }
                                bool valid=v.ValidFieldPose();
                                for(int j=0;j<joints.Length;j++)
                                    if(!((joints[j]-v.root.position).sqrMagnitude<64))valid=false;
                                if(kicks&&v.currentMove!=null){
                                    var move=v.currentMove;
                                    // Field landmarks start with the rear leg, legacy landmarks with the lead.
                                    int leg=(v.FieldModel?move.leg==1:move.leg==2)?9:15;
                                    var foot=joints[leg+2]-v.root.position;
                                    var knee=joints[leg+1]-v.root.position;
                                    float support=joints[26-leg].y-v.root.position.y;
                                    strikesLog.WriteLine(FormattableString.Invariant($"{n},{v.FieldModel},{i},{move.slot},{move.leg},{move.line},{v.moveTime:F5},{foot.x:F5},{foot.y:F5},{foot.z:F5},{knee.x:F5},{knee.y:F5},{support:F5},{valid}"));
                                }
                                for(int s=0;s<2;s++){
                                    int start=9+s*6;
                                    var hip=joints[start]-v.root.position;
                                    var knee=joints[start+1]-v.root.position;
                                    var ankle=joints[start+2]-v.root.position;
                                    var angle=Vector3.Angle(knee-hip,ankle-knee);
                                    float forward=Vector3.ProjectOnPlane(knee-hip,ankle-hip).x;
                                    float len=(knee-hip).magnitude+(ankle-knee).magnitude;
                                    if(fall){
                                        var a=joints[start-3]-joints[start-2];var b=joints[start-1]-joints[start-2];
                                        body.WriteLine(FormattableString.Invariant($"{n},{i},{phase:F5},{s},{a.magnitude:F5},{b.magnitude:F5},{(hip-knee).magnitude:F5},{(ankle-knee).magnitude:F5},{180-Vector3.Angle(a,b):F2},{180-angle:F2},{joints[5].y-v.root.position.y:F5},{hip.y:F5}"));
                                    }
                                    file.WriteLine(FormattableString.Invariant($"{n},{slot},{v.FieldModel},{clip},{i},{s},{hip.x:F4},{hip.y:F4},{hip.z:F4},{knee.x:F4},{knee.y:F4},{knee.z:F4},{ankle.x:F4},{ankle.y:F4},{ankle.z:F4},{angle:F2},{forward:F4},{len:F4},{valid}"));
                                }
                                if(snap && !metrics && (movie||i==-1||i==5||i==10) && (!fall||i==-1||i%3==0) && (!kicks||i==-1||i%4==0)){
                                    var aim=v.root.position+Vector3.up*.99f;
                                    if(strikes||kicks)aim+=Vector3.right*.235f;
                                    camera.transform.rotation=Quaternion.Euler(1.5f,i==-1?-44f:strikes?-31f:movie?-22f:-9f,0);
                                    if(fall){
                                        aim+=new Vector3(-.19f,-.17f,0);
                                        camera.transform.rotation=Quaternion.Euler(7,-9,0);
                                    }
                                    if(faces){
                                        aim=joints[5]-Vector3.up*.026f;
                                        // Inspect from the weapon side when the front corner
                                        // of a tall guard obscures the eyes. The hussar's head
                                        // pivot is above the visor in the winged crest.
                                        if(n==41)aim-=Vector3.up*.191f;
                                        float angle=(n==4||n==3||n==37)?-35f:n==16?-47f:n==106||n==113?-82f:-62f;
                                        camera.transform.rotation=Quaternion.Euler(1.5f,angle,0);
                                    }
                                    camera.transform.position=aim-camera.transform.forward*4;
                                    var old=RenderTexture.active;
                                    try{
                                        camera.targetTexture=buffer;
                                        void Photograph(string suffix){
                                            camera.Render();
                                            RenderTexture.active=buffer;
                                            photo.ReadPixels(new Rect(0,0,buffer.width,buffer.height),0,0);
                                            photo.Apply();
                                            File.WriteAllBytes(Path.Combine(folder,$"{n:D3}-{suffix}.jpg"),photo.EncodeToJPG(94));
                                        }
                                        // A high shield or swinging club can fill the entire
                                        // close-up. Restore it for the full in-guard capture.
                                        bool obscured=proof&&(v.Gear.HasShield||n==4||n==5||n==106||n==113);
                                        if(proof)v.OpenReviewEyes();
                                        if(obscured)v.ReviewEquipment(false);
                                        try{Photograph((i+1).ToString("D2"));}
                                        finally{if(obscured)v.ReviewEquipment(true);}
                                        if(proof){
                                            camera.orthographicSize=1.18f;
                                            camera.transform.rotation=Quaternion.Euler(1.5f,-44f,0);
                                            camera.transform.position=v.root.position+Vector3.up*.99f-camera.transform.forward*4;
                                            Photograph("Full");
                                            if(n==51){
                                                camera.orthographicSize=.50f;
                                                foreach(int yaw in new[]{-92,-18,49,-143}){
                                                    camera.transform.rotation=Quaternion.Euler(1.5f,yaw,0);
                                                    camera.transform.position=aim-camera.transform.forward*4;
                                                    Photograph("View"+yaw);
                                                }
                                            }
                                            camera.orthographicSize=.35f;
                                        }
                                        // The inspection stage owns this copy of the material.
                                        // Keep the exact pose for each pass at full resolution.
                                        if(layers&&v.ReviewSurface!=null){
                                            var surface=v.ReviewSurface;
                                            int layer=0;
                                            surface.EnableKeyword("GLADIATORS_REVIEW");
                                            try{
                                                foreach(string name in new[]{"Base","Tint","Masks","Normal","Shade","Surface","Roughness"}){
                                                    surface.SetFloat("_ReviewLayer",++layer);
                                                    Photograph(name);
                                                }
                                            }finally{surface.DisableKeyword("GLADIATORS_REVIEW");}
                                        }
                                    }finally{camera.targetTexture=null;RenderTexture.active=old;}
                                    if(movie && i%8==7)yield return null;
                                }
                            }
                            boards.Flush();strikesLog?.Flush();file.Flush();done++;
                        }finally{
                            stretch?.Flush();
                            // Destroy runs at end of frame. Hide this actor before the next camera render.
                            v.root.gameObject.SetActive(false);
                            v.Dispose();
                        }
                        if(done%10==0)Debug.Log($"Posture reviewed {done}");
                        if(!proof||done%5==0)yield return null;
                    }
                }
            }finally{
                Application.runInBackground=previousBackground;
                reviewing=false;
                FighterView.inspectFabric=false;
                Destroy(photo); RenderTexture.ReleaseTemporary(buffer);Destroy(stage);
            }
            Debug.Log($"Posture complete count={done} folder={folder}");
        }
    }
}
#endif
