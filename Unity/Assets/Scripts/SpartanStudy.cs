#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.Media;
using System.Collections;
using System.IO;

namespace Gladiators {
    internal sealed partial class FighterView {
        internal System.IO.TextWriter fitLog;
        internal System.Action<int,int> actionCamera;
        internal Vector3 NearHand=>sockets[1].position;
        internal Vector3 OtherHand=>sockets[0].position;
        internal float PalmFlex(int side){
            if(HeroOn)return Vector3.Angle(wristCenter[side]-elbows[side],palmAxis[side]);
            var hand=sockets[1-side];
            Vector3 Ring(int r){
                int ix=(Bands*side+r)*Facets;
                return (cuffPoints[ix]+cuffPoints[ix+Facets/2])*.5f;
            }
            return Vector3.Angle(hand.localPosition-Ring(3),hand.localRotation*gear.PalmBack(side));
        }
        internal string ContactReport(int index,int tick){
            return System.FormattableString.Invariant($"{index},{tick},{PalmFlex(0):F2},{PalmFlex(1):F2},{SoleAngle(0):F2},{SoleAngle(1):F2},{ShoeLow:F5}");
        }
        internal Vector3 HandFocus(int i)=>root.TransformPoint(Vector3.Lerp(sockets[1-i].localPosition,elbows[i],.18f));
        // Compare the final render sockets, not the pre-solve animation pose.
        internal void AuditHoplite(int track,int tick){
            if(fitLog==null||!HeroOn)return;
            var writer=fitLog;
            writer.Write(track);writer.Write(',');writer.Write(tick);
            void Add(Vector3 p){
                for(int j=0;j<3;j++){writer.Write(',');writer.Write(Mathf.RoundToInt(10000*p[j]));}
            }
            Add(heroHead.localPosition);Add(armRoots[0]);Add(armRoots[1]);
            Add(legRoots[0]);Add(legRoots[1]);Add(knees[0]);Add(knees[1]);
            Add(elbows[0]);Add(elbows[1]);Add(sockets[1].localPosition);Add(sockets[0].localPosition);
            Add(root.InverseTransformPoint(gear.Tip));Add(root.InverseTransformPoint(gear.ShieldCenter));
            for(int level=7;level<16;level+=4)
                for(int side=0;side<4;side++)Add(grid[level*AroundBody+side*AroundBody/4]);
            Add(clothVertices[collarIndex]);Add(clothVertices[collarIndex+24]);Add(clothVertices[collarIndex+48]);Add(clothVertices[collarIndex+72]);
            Add(root.InverseTransformPoint(PortraitCenter));
            for(int side=0;side<2;side++){
                var handle=(side==0?sockets[2]:sockets[3]).localRotation*Vector3.up;
                Add(wristCenter[side]);
                Add(hands[side].localRotation*Vector3.up);
                Add(handle);
                Add(palmAxis[side]);
                if(side==0)Add(sockets[2].localPosition);
            }
            writer.WriteLine();
            actionCamera?.Invoke(track,tick);
        }
    }
    public sealed partial class BattleArena {
        const string SpartanKey="Gladiators.Spartan";
        [MenuItem("Gladiators/Film Spartan")]
        public static void StudySpartan()=>StartSpartanStudy(0);
        static void StartSpartanStudy(int mode){
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            if(Application.isBatchMode)UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Gladiators.unity");
            foreach(string shaderName in new[]{"AthleteSkin","Wardrobe","Armaments","Hoplite"}){
                var shader=Resources.Load<Shader>(shaderName);
                if(!shader||!shader.isSupported||ShaderUtil.ShaderHasError(shader)){
                    Debug.LogError("Spartan capture needs a working "+shaderName+" shader");
                    if(Application.isBatchMode)EditorApplication.Exit(1);
                    return;
                }
            }
            SessionState.SetInt(SpartanKey+".mode",mode);
            SessionState.SetBool(SpartanKey,true);
            RecordMotion();
        }
        [MenuItem("Gladiators/Check Spartan")]
        public static void CheckSpartan()=>StartSpartanStudy(1);
        [MenuItem("Gladiators/Check Hands And Feet")]
        public static void CheckContacts()=>StartSpartanStudy(4);
        [MenuItem("Gladiators/Inspect Spartan")]
        public static void InspectSpartan()=>StartSpartanStudy(3);
        [MenuItem("Gladiators/Measure Spartan")]
        public static void MeasureSpartan()=>StartSpartanStudy(2);
        IEnumerator SpartanStudy(){
            SessionState.EraseBool(SpartanKey);
            var args=System.Environment.GetCommandLineArgs();
            int mode=SessionState.GetInt(SpartanKey+".mode",0);
            SessionState.EraseInt(SpartanKey+".mode");
            bool measure=mode==2;
            bool shortRun=mode!=0||Application.isBatchMode&&System.Array.IndexOf(args,"-proof")>=0;
            Debug.Log("SPARTAN_STUDY_START "+(shortRun?(measure?"rig":"stills"):"film"));
            string folder=Path.GetFullPath(Path.Combine(Application.dataPath,mode==4?"../Logs/Contacts":mode==3?"../Logs/SpartanInspect":"../Logs/Spartan"));
            Directory.CreateDirectory(folder);
            const int w=1920,h=1080;
            var full=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
            var flat=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGB32);
            var shot=new Texture2D(w,h,TextureFormat.RGBA32,false);
            var track=new VideoTrackAttributes{width=w,height=h,frameRate=new MediaRational(60),bitRateMode=VideoBitrateMode.High};
            var previous=RenderTexture.active;
            grade=1;ApplyQuality();fx.muted=true;
            Random.InitState(317);
            bool success=false;
            using var measurements=new StreamWriter(Path.Combine(folder,"HopliteFit.csv"),false);
            string[] labels="track,tick,head,arm0,arm1,hip0,hip1,knee0,knee1,elbow0,elbow1,spearHand,shieldHand,tip,shield,waistFront,waistRight,waistBack,waistLeft,ribsFront,ribsRight,ribsBack,ribsLeft,chestFront,chestRight,chestBack,chestLeft,neckFront,neckRight,neckBack,neckLeft,eyes,wrist0,handAxis0,handle0,metacarpal0,spearOrigin,wrist1,handAxis1,handle1,metacarpal1".Split(',');
            if(mode!=4)measurements.WriteLine(string.Join(",",System.Array.ConvertAll(labels,l=>l=="track"||l=="tick"?l:l+"X,"+l+"Y,"+l+"Z")));
            try{
                player=0;cpu=6;arena=0;LoadArena();Choose();
                float limit=Time.realtimeSinceStartup+50;
                while(!(left.FullMaps&&right.FullMaps)&&Time.realtimeSinceStartup<limit){Present(Tick);yield return null;}
                if(!left.FullMaps||!right.FullMaps)throw new InvalidDataException("No full maps");
                eye.aspect=16f/9;
                left.fitLog=measurements;
                void Frame(string label,MediaEncoder video){
                    if(video==null&&label==null)return;
                    eye.targetTexture=full;eye.Render();eye.targetTexture=null;
                    Graphics.Blit(full,flat);RenderTexture.active=flat;
                    shot.ReadPixels(new Rect(0,0,w,h),0,0,false);shot.Apply(false);
                    if(label!=null)File.WriteAllBytes(Path.Combine(folder,label+".jpg"),shot.EncodeToJPG(98));
                    RenderTexture.active=previous;
                    if(video!=null&&!video.AddFrame(shot))throw new InvalidDataException("Video write");
                }
                if(mode==4){
                    armory=true;hideGear=false;zoom=0;studio=0;
                    measurements.WriteLine("id,tick,rightWrist,leftWrist,rear,lead,low");
                    for(int id=0;id<20;id++){
                        player=id;cpu=id==6?1:6;Choose();
                        float waitForMaps=Time.realtimeSinceStartup+38;
                        while(!left.FullMaps&&Time.realtimeSinceStartup<waitForMaps){Present(Tick);yield return null;}
                        left.BeginRound();clock=fighterClock=0;angle=id==0?47:33;
                        for(int j=-30;j<30;j++){
                            clock+=Tick;LightRig();Present(Tick);
                            if(j>=0)measurements.WriteLine(left.ContactReport(id,j));
                        }
                        void Detail(string suffix,Vector3 at,float size){
                            eye.transform.position=new Vector3(at.x,at.y,-7);
                            eye.orthographicSize=size;
                            Frame(id.ToString("D2")+suffix,null);
                        }
                        Detail("Guard",new Vector3(0,1.204f,0),.55f);
                        Detail("Hand",left.NearHand,.207f);
                        Detail("Off",left.OtherHand,.207f);
                        Detail("Feet",new Vector3(0,.245f,0),.45f);
                        if(left.Gear.HasShield){
                            left.Gear.SetVisible(false);
                            try{ Detail("Uncovered",left.OtherHand,.207f); }
                            finally{left.Gear.SetVisible(true);}
                        }
                        measurements.Flush();Debug.Log("CONTACT_VIEW "+id);
                        yield return null;
                    }
                    Debug.Log("CONTACT_COMPLETE");success=true;yield break;
                }
                string take=Path.Combine(folder,"Take-"+System.Guid.NewGuid().ToString("N")+".mp4");
                if(!measure)using(var film=shortRun?null:new MediaEncoder(take,track)){
                    armory=true;hideGear=false;zoom=0;studio=0;
                    left.BeginRound();fighterClock=clock=0;
                    for(int t=-60;t<300;t++){
                        float k=Mathf.SmoothStep(0,1,t/299f);
                        zoom=t==167?1:0;
                        angle=t==167?9:-45+92*k;
                        clock+=Tick;LightRig();Present(Tick);
                        if(t==167)Frame("Equipped",null);
                        eye.orthographicSize=1.115f;
                        eye.transform.position=new Vector3(0,1,-7);
                        left.AuditHoplite(-1,t);
                        if(t>=0)Frame(t==0?"Back":t==144?"Side":t==299?"Front":null,film);
                        if(t==137||t==262||t==61){
                            eye.orthographicSize=.148f;
                            var c=left.HandFocus(t==61?1:0);
                            eye.transform.position=new Vector3(c.x,c.y,-7);
                            Frame(t==61?"ShieldGrip":t==137?"ProfileGrip":"Grip",null);
                        }
                        if(t==223){
                            eye.orthographicSize=.385f;
                            eye.transform.position=new Vector3(0,1.207f,-7);
                            Frame("Armory",null);
                        }
                        if(t==180||t==288||t==273){
                            eye.orthographicSize=t==180?.417f:t==288?.30f:.42f;
                            eye.transform.position=new Vector3(0,t==180?.24f:t==288?.90f:1.196f,-7);
                            Frame(t==180?"Footwork":t==288?"Belt":"Bronze",null);
                        }
                        if(t==255||t==298){
                            eye.orthographicSize=.172f;
                            var c=left.PortraitCenter;
                            eye.transform.position=new Vector3(c.x,c.y,-7);
                            Frame(t==255?"Portrait":"Eyes",null);
                        }
                        if(t==145||t==223||t==299){
                            eye.orthographicSize=t==145?.521f:.36f;
                            eye.transform.position=new Vector3(0,t==223?1.51f:1.24f,-7);
                            Frame(t==145?"Arm":t==223?"Face":"Shield",null);
                        }
                        if(mode!=3&&t%24==0)yield return null;
                    }
                    if(mode==3){success=true;Debug.Log("SPARTAN_INSPECT_OK");yield break;}
                    armory=false;Choose();StartMatch(true);intro=0;
                    duel.left.x=-1.54f;duel.right.x=1.54f;
                    left.fitLog=measurements;
                    priorL.Reset(duel.left);priorR.Reset(duel.right);
                    fighterClock=clock=0;stopped=false;
                    for(int t=-15;t<300;t++){
                        input=new InputFrame{right=t>=10&&t<41||t>=199&&t<226,d=t==44||t==226,left=t>=93&&t<117||t>=262&&t<285,guard=t>=79&&t<90,jump=t==136,a=t==182};
                        TickDuel();clock+=Tick;LightRig();Present(Tick);
                        left.AuditHoplite(-2,t);
                        if(!left.DressedOK()||!left.MantleReady())throw new InvalidDataException("Spartan combat cloth at "+t);
                        if(t>=0)Frame(t==6?"Guard":t==44+left.fighter.normals.d.hit?"Strike":t==154?"Leap":t==190?"Block":null,film);
                        if(t==57||t==151||t==187){
                            eye.orthographicSize=.246f;
                            var c=left.HandFocus(0);
                            eye.transform.position=new Vector3(c.x,c.y,-7);
                            Frame(t==57?"Extension":t==151?"AirGrip":"RecoveryGrip",null);
                        }
                        if(t%24==0)yield return null;
                    }
                }
                if(!shortRun){
                    if(!File.Exists(take)||new FileInfo(take).Length<4096)throw new InvalidDataException("Missing Spartan take");
                    File.Copy(take,Path.Combine(folder,"Spartan.mp4"),true);
                    File.Delete(take);
                }
                left.fitLog=measurements;
                if(!left.CheckSpartanRig())throw new InvalidDataException("Spartan joint test failed");
                if(!left.CheckReadyArms())throw new InvalidDataException("Spartan ready arm test");
                string technique=Path.Combine(folder,"Hand-"+System.Guid.NewGuid().ToString("N")+".mp4");
                track.frameRate=new MediaRational(30);
                using(var close=shortRun?null:new MediaEncoder(technique,track)){
                    if(!measure)left.actionCamera=(move,index)=>{
                        bool examine=move==7&&(index==27||index==17||index==37)||move==12&&index==9||move==8&&index==30;
                        if(close==null&&!examine)return;
                        var center=left.HandFocus(0);
                        var prev=eye.transform.position;
                        float field=eye.orthographicSize;
                        // The opponent's raised shield occludes the far hand.
                        // Isolate the Spartan only in the technique reel.
                        bool shown=right.root.gameObject.activeSelf;
                        try{
                            right.root.gameObject.SetActive(false);
                            if(close!=null){
                                eye.orthographicSize=.716f;
                                var focus=left.root.TransformPoint(new Vector3(.225f,1.305f,0));
                                eye.transform.position=new Vector3(focus.x,focus.y,-7);
                                string label=move==12&&index==8?"Turn":move==6&&index==13?"Reach":null;
                                Frame(label,close);
                            }
                            if(examine){
                                eye.orthographicSize=.223f;
                                eye.transform.position=new Vector3(center.x,center.y,-7);
                                Frame(move==12?"SunBreak":move==8?"FullReach":index==17?"Cast":index==27?"Release":"Regrip",null);
                            }
                        } finally{
                            right.root.gameObject.SetActive(shown);
                            eye.orthographicSize=field;
                            eye.transform.position=prev;
                        }
                    };
                    VerifyTechnique(0);
                    left.actionCamera=null;
                }
                if(!shortRun){
                    File.Copy(technique,Path.Combine(folder,"Spartan-Hands.mp4"),true);
                    File.Delete(technique);
                }
                Debug.Log("SPARTAN_STUDY_OK");success=true;
            } finally{
                if(left!=null){left.fitLog=null;left.actionCamera=null;}
                eye.targetTexture=null;RenderTexture.active=previous;
                RenderTexture.ReleaseTemporary(full);RenderTexture.ReleaseTemporary(flat);Destroy(shot);
                if(Application.isBatchMode)EditorApplication.Exit(success?0:1);
                else EditorApplication.ExitPlaymode();
            }
        }
    }
}
#endif
