#if UNITY_EDITOR && !JADE_HDRP
using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Gladiators {
    public sealed partial class BattleArena {
        // Read exactly the taps printed in the guide. The ordinary command
        // parser and hit checks determine which follow-ups actually play.
        static InputFrame SumoTap(string[] keys,int tick){
            int t=tick-18;
            if(t<0||t>10||t%5!=0)return default;
            switch(keys[t/5].Trim()){
                case "A":return new InputFrame{a=true};
                case "S":return new InputFrame{s=true};
                case "D":return new InputFrame{d=true};
                case "F":return new InputFrame{f=true};
                default:throw new InvalidOperationException("Unknown combination key");
            }
        }

        // Editor only. Request "sumocombos" from the roster with Game view
        // visible. One numbered file per 60 Hz arcade tick including hit-stop.
        IEnumerator ReviewSumoCombos(bool study=false){
            if(duel!=null||armory||verifying){
                Debug.LogWarning("Sumo combo review needs the fighter roster.");
                yield break;
            }
            string folder="Logs/SumoCombos-"+DateTime.Now.ToString("yyyyMMdd-HHmmss");
            var settings=(player,cpu,arena,clock,fighterClock,wins,losses,round);
            var flags=(fx.muted,Application.runInBackground,capture,illustrated,high,reduced);
            var control=(paused,practice,dummyGuard,slow,input,accumulator,stopped,distant);
            var selection=(guideOpen,showCombinations,seriesIndex,history,click);
            var previousRandom=UnityEngine.Random.state;
            int sumo=book.slots[50],monk=book.slots[48];
            var original=(classic[sumo],classic[monk]);
            int frame=0,successes=0;
            var endOfFrame=new WaitForEndOfFrame();
            Texture2D image=null;
            // Render the arena camera directly to avoid editor chrome, pause
            // overlays or a hidden game tab affecting the recorded frames.
            RenderTexture stage=null,flat=null;
            float oldAspect=eye.aspect;
            void Allocate(int width,int height){
                if(image)Destroy(image);
                if(stage)RenderTexture.ReleaseTemporary(stage);
                if(flat)RenderTexture.ReleaseTemporary(flat);
                image=new Texture2D(width,height,TextureFormat.RGB24,false);
                stage=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
                flat=RenderTexture.GetTemporary(width,height,0,RenderTextureFormat.ARGB32);
            }
            void Shoot(string name,Vector3 center,float lens,float yaw){
                var target=eye.targetTexture;
                var active=RenderTexture.active;
                var pos=eye.transform.position;
                var rot=eye.transform.rotation;
                float size=eye.orthographicSize;
                try{
                    eye.targetTexture=stage;eye.aspect=16f/9;
                    eye.orthographicSize=lens;
                    eye.transform.rotation=Quaternion.Euler(0,yaw,0);
                    eye.transform.position=center-eye.transform.forward*7;
                    // Project the contact line through the actual capture lens.
                    // Otherwise the wide camera's rain rings land on the arms.
                    if(floorPass.enabled)floorPass.Follow(eye,left.root,right.root);
                    eye.Render();
                    Graphics.Blit(stage,flat);
                    RenderTexture.active=flat;
                    image.ReadPixels(new Rect(0,0,image.width,image.height),0,0,false);
                    File.WriteAllBytes(Path.Combine(folder,name),image.EncodeToJPG(97));
                }finally{
                    RenderTexture.active=active;eye.targetTexture=target;
                    eye.transform.SetPositionAndRotation(pos,rot);
                    eye.orthographicSize=size;eye.aspect=oldAspect;
                    if(floorPass.enabled)floorPass.Follow(eye,left.root,right.root);
                }
            }
            void Photograph(string name,bool guide=false){
                if(Screen.width!=image.width||Screen.height!=image.height)
                    throw new InvalidOperationException("Game view resized during combo capture");
                var active=RenderTexture.active;
                try{
                    RenderTexture.active=null;
                    image.ReadPixels(new Rect(0,0,image.width,image.height),0,0,false);
                }finally{RenderTexture.active=active;}
                File.WriteAllBytes(Path.Combine(folder,name),guide?image.EncodeToPNG():image.EncodeToJPG(96));
            }
            reviewing=verifying=true;
            try{
                Directory.CreateDirectory(folder);
                Application.runInBackground=true;
                fx.muted=true;capture=high=true;illustrated=reduced=false;
                classic[sumo]=classic[monk]=false;
                UnityEngine.Random.InitState(51049);
                clock=fighterClock=0;
                player=sumo;cpu=monk;
                if(arena!=1){arena=1;LoadArena();}
                Choose();history=-1;click=KeyCode.None;
                guideOpen=showCombinations=true;seriesIndex=0;
                LightRig();Present(Tick);
                yield return null;
                if(study){
                    Allocate(1920,1080);
                }else{
                    yield return endOfFrame;
                    image=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
                    Photograph("Combinations.png",true);
                }
                guideOpen=showCombinations=false;
                Debug.Log($"SUMO_START {folder} 51/49 Jade Gate {image.width}x{image.height} 60 Hz");
                using(var csv=new StreamWriter(Path.Combine(folder,"routes.csv"))){
                    csv.WriteLine("Route,Command,Opening,FollowUp,StartFrame,EndFrame,Hit1,Hit2,Hit3,Hits,Success");
                    for(int index=0;index<3;index++){
                        StartMatch(false,true,false,false,51049+index);
                        intro=0;paused=false;
                        duel.left.x=-.5f;duel.right.x=.5f;
                        priorL.Reset(duel.left);priorR.Reset(duel.right);
                        var line=CombatBook.Combination(duel.left.fighter,index);
                        var keys=line.input.Split('>');
                        int start=frame,hits=0,settled=0;
                        int[] contacts={-1,-1,-1};
                        duel.OnContact+=h=>{
                            if(h.source!=duel.left||h.blocked||h.armored||h.damage<=0)return;
                            if(hits<3&&h.linkBeat==hits&&h.technique==line.At(hits)){
                                contacts[hits]=frame;
                                hits++;
                            }
                        };
                        for(int tick=0;tick<210;tick++){
                            priorL.Save(duel.left);priorR.Save(duel.right);
                            stopped=duel.freeze>0;
                            duel.Step(SumoTap(keys,tick),default);
                            AdvancePresentation();
                            clock+=Tick;accumulator=Tick;
                            LightRig();Present(Tick);
                            if(study){
                                if(frame==6){
                                    var joints=new Vector3[18];
                                    left.FilmJoints(joints,false);
                                    Allocate(3840,2160);
                                    Shoot("Guard.jpg",joints[5]+new Vector3(.023f,-.074f,0),.342f,-44);
                                    Shoot("Profile.jpg",joints[5]+new Vector3(.041f,-.064f,0),.361f,-19);
                                    Allocate(1920,1080);
                                }
                                Shoot(frame.ToString("D4")+".jpg",new Vector3(0,1.01f,0),1.135f,0);
                                if(frame%12==11)yield return null;
                            }else{
                                yield return endOfFrame;
                                Photograph(frame.ToString("D4")+".jpg");
                            }
                            frame++;
                            bool rest=tick>28&&duel.left.attack==null&&duel.left.buttons.Count==0&&
                                duel.right.stun==0&&duel.freeze==0&&duel.right.recoilAge>=duel.right.recoilTicks;
                            settled=rest?settled+1:0;
                            if(tick>=119&&settled>=18)break;
                        }
                        if(hits==3)successes++;
                        csv.WriteLine($"{line.last.name},{line.input},{line.first.name},{line.second.name},{start},{frame-1},{contacts[0]},{contacts[1]},{contacts[2]},{hits},{hits==3}");
                        csv.Flush();
                        Debug.Log($"SUMO_ROUTE {line.input} {line.last.name} frames={start}-{frame-1} hits={hits}/3");
                    }
                }
                Debug.Log($"SUMO_END {folder} frames={frame} completed={successes}/3");
            }finally{
                if(stage)RenderTexture.ReleaseTemporary(stage);
                if(flat)RenderTexture.ReleaseTemporary(flat);
                if(image)Destroy(image);
                int current=arena;
                (player,cpu,arena,clock,fighterClock,wins,losses,round)=settings;
                (classic[sumo],classic[monk])=original;
                (fx.muted,Application.runInBackground,capture,illustrated,high,reduced)=flags;
                (guideOpen,showCombinations,seriesIndex,history,click)=selection;
                try{
                    if(current!=arena)LoadArena();
                    Choose();
                    (paused,practice,dummyGuard,slow,input,accumulator,stopped,distant)=control;
                }finally{
                    reviewing=verifying=false;
                    UnityEngine.Random.state=previousRandom;
                }
                LightRig();Present(0);
            }
        }
    }
}
#endif
