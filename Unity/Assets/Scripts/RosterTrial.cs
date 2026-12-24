#if UNITY_EDITOR || UNITY_STANDALONE_WIN
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
namespace Gladiators
{
    public sealed partial class BattleArena
    {
#if UNITY_EDITOR
        [UnityEditor.MenuItem("Gladiators/Test expanded roster")]
        static void QueueRosterTrial()=>QueueVerification(-4);
        [UnityEditor.MenuItem("Gladiators/Check anatomy %&F8")]
        static void QueueAnatomy()=>QueueVerification(-14);
        [UnityEditor.MenuItem("Gladiators/Test replacement models")]
        static void QueueReplacementTrial()=>QueueVerification(-5);
        [UnityEditor.MenuItem("Gladiators/Test Traditional fighters")]
        static void QueueTraditionalTrial()=>QueueVerification(-8);
        [UnityEditor.MenuItem("Gladiators/Test Early Modern fighters")]
        static void QueueEarlyTrial()=>QueueVerification(-9);
        [UnityEditor.MenuItem("Gladiators/Test World Wars fighters")]
        static void QueueCampaignTrial()=>QueueVerification(-11);
        [UnityEditor.MenuItem("Gladiators/Test modern fighters I")]
        static void QueueModernTrial()=>QueueVerification(-12);
        [UnityEditor.MenuItem("Gladiators/Test modern fighters II")]
        static void QueueModernTrial2()=>QueueVerification(-13);
#endif
        IEnumerator RosterTrial(){
            var iterator=RunRosterTrial();
            while(true){
                bool next;
                try{next=iterator.MoveNext();}
                catch(Exception e){Debug.LogException(e);break;}
                if(!next)break;
                yield return iterator.Current;
            }
            Application.logMessageReceived-=Fault;
            Debug.Log("EXPANSION_COMPLETE errors="+faults);
#if UNITY_EDITOR
            if(Application.isBatchMode)UnityEditor.EditorApplication.Exit(faults==0?0:1);
            else UnityEditor.EditorApplication.ExitPlaymode();
#else
            Application.Quit(faults==0?0:1);
#endif
        }
        void SaveRosterFrame(string path){
#if UNITY_EDITOR
            int w=Screen.width,h=Screen.height;
#else
            const int w=1440,h=810;
            var saved=eye.targetTexture;var active=RenderTexture.active;
            var buffer=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32);
#endif
            var frame=new Texture2D(w,h,TextureFormat.RGB24,false);
            try{
#if !UNITY_EDITOR
                eye.targetTexture=buffer;
                eye.Render();
                RenderTexture.active=buffer;
#endif
                frame.ReadPixels(new Rect(0,0,w,h),0,0,false);
                frame.Apply(false);
                float lo=1f,hi=0;
                for(int y=h/10;y<h;y+=h/20)for(int x=w/10;x<w;x+=w/20){
                    float v=frame.GetPixel(x,y).grayscale;
                    lo=Mathf.Min(lo,v);hi=Mathf.Max(hi,v);
                }
                Check(hi-lo>.06f,"Empty camera "+path);
                File.WriteAllBytes(path,frame.EncodeToJPG(95));
            }finally{
#if !UNITY_EDITOR
                eye.targetTexture=saved;RenderTexture.active=active;
                RenderTexture.ReleaseTemporary(buffer);
#endif
                Destroy(frame);
            }
        }
        IEnumerator RunRosterTrial(){
            var all=roster.fighters;
            bool study=verifyFighter==-15;
            bool anatomy=verifyFighter==-14;
            bool uhdSamples=study||Array.IndexOf(Environment.GetCommandLineArgs(),"-uhdStills")>=0;
            var focus=new HashSet<int>{1,13,17,22,23,24,26,32,34,36,40,43,70,71,74,103,107};
            var probe=new List<string>{"number,grips,vertices,hand_mm,hand_clip,arm_mm,arm_clip,nearest_gap_mm"};
            bool replacementsOnly=!study&&!anatomy&&verifyFighter<=-5;
            int group=anatomy||study?-1:-verifyFighter-6;
            var sampleSet=new HashSet<int>{17,24,36,43,56,58,51,60,68,70,99,1,31,32,33,103,104,105,106,107,108,109,110,111,112,113,114};
            bool garmentStudy=study&&Array.IndexOf(Environment.GetCommandLineArgs(),"-wardrobeStudy")>=0;
            if(garmentStudy)focus=new HashSet<int>{51,56};
            if(study)sampleSet=focus;
            var readings=new List<string>();
            var keys=new HashSet<string>();var names=new HashSet<string>();
            int poseChecks=0,originalBodies=0,declaredBodies=0,unarmed=0,chapters=0,loaded=0,pairs=0,rounds=0,actions=0;
            string folder=Path.GetFullPath(Path.Combine(Application.dataPath,Application.isEditor?"../Logs/Expansion":"../Checks"));
            if(study)folder=Path.Combine(folder,garmentStudy?"Wardrobe":"GripStudy");
            Directory.CreateDirectory(folder);
            Check(all.Length==114,"112 fighters plus two bonus slots");
            for(int order=0;order<all.Length;order++){
                var fighter=all[book.slots[order]];
                int id=fighter.id;
                Check(fighter.number==order+1&&Relative(Relative(id,1),-1)==id&&Bloodlines.Publication(Bloodlines.Position(order+1))==order+1,"Order "+order);
                Check(GridSlot(Bloodlines.Position(fighter.number))==id&&Relative(Relative(id,ArenaHud.CourtColumns),-ArenaHud.CourtColumns)==id,"Portrait grid "+id);
                Check(names.Add(fighter.title)&&keys.Add(fighter.specialName),"Identity "+order);
                Check(fighter.normals.d.range<=250&&!fighter.ranged&&fighter.prop!="Bow","Melee "+id);
                Check(fighter.combos.Length==2&&fighter.combos[0].keys!=fighter.combos[1].keys,"Routes "+id);
                Check(fighter.unarmed==(order>=48&&order<60),"Unarmed group "+id);
                if(fighter.unarmed)unarmed++;
                if((!(anatomy||study)||sampleSet.Contains(fighter.number))&&fighter.bespoke&&(group<0||Bloodlines.Page(fighter.number)==group))declaredBodies++;
                OpenProfile(id);
                Check(account.id==id&&account.title==fighter.title&&account.chapters.Length==(id<20?24:order>=102||order>=30&&order<33?18:10),"Profile "+id);
                for(int j=0;j<account.chapters.Length;j++){
                    ReadPage(j);var c=account.chapters[j];
                    Check(history==j&&c.body.Length>=(id<20?195:70)&&c.notes.Length>10&&c.title.Length>=3,"Page "+id+" / "+j);
                    chapters++;
                }
                Action(KeyCode.RightBracket);Browse();Check(account.id==Relative(id,1),"Next "+id);
                Action(KeyCode.LeftBracket);Browse();Check(account.id==id,"Previous "+id);
                click=KeyCode.None;history=-1;
                foreach(char key in "asdfeq"){
                    var game=new Duel(fighter,all[Relative(id,1)],42);
                    game.left.x=-53/110f;game.right.x=53/110f;game.left.energy=100;
                    var press=new InputFrame{a=key=='a',s=key=='s',d=key=='d',e=key=='e',f=key=='f',q=key=='q'};
                    bool shot=false;float damage=0;
                    for(int j=0;j<100;j++){
                        game.Step(j==0?press:default,default);
                        if(game.left.projectile!=null)shot=true;
                        damage=Math.Max(damage,100-game.right.hp);
                    }
                    Check(damage>0,"No contact "+fighter.title+" / "+key);
                    Check(!fighter.unarmed||!shot,"Unarmed shot "+id);actions++;
                }
            }
            Debug.Log($"EXPANSION_INDEX count={names.Count} unarmed={unarmed} pages={chapters} inputs={actions}");
            for(int i=0;!anatomy&&!study&&i<all.Length;i++){
                for(int j=0;j<i;j++){
                    var game=new Duel(all[i],all[j],i*103+j);
                    for(int step=0;!game.finished&&step<6500;step++){
                        var p=game.left;
                        float gap=(game.right.x-p.x)*110;
                        bool act=p.attack==null&&p.stun==0;
                        var input=new InputFrame{right=gap>142,d=act&&gap<=p.fighter.normals.d.range,
                            a=act&&gap<143&&step%4==0,dash=gap>320&&step%39==0};
                        game.Step(input);
                    }
                    Check(game.finished&&game.left.hp>=0&&game.right.hp>=0,"Match "+i+"/"+j);
                    pairs++;
                    if(game.finished)rounds++;
                }
                if(i%4==0)yield return null;
            }
            Debug.Log($"EXPANSION_PAIRS all={pairs} finished={rounds}");
            high=false;grade=2;capture=true;illustrated=false;compare=false;
            if(!anatomy&&!study&&!replacementsOnly){
                int initial=arena;
                for(int i=0;i<ArenaHud.Stages.Length;i++){
                    CycleVenue(1);
                    Check(venueReady(),"Scene asset "+arena);
                    LightRig();Present(Tick);yield return null;
#if UNITY_EDITOR
                    yield return new WaitForEndOfFrame();
#endif
                    SaveRosterFrame(Path.Combine(folder,"Arena-"+arena+".jpg"));
                }
                Check(arena==initial,"Arena wrap");
                CycleVenue(-1);CycleVenue(1);
                Check(arena==initial,"Reverse arena wrap");
                Debug.Log("EXPANSION_ARENAS "+ArenaHud.Stages.Length);
            }
            bool venueReady()=>photo!=null&&photo.width>=900&&photo.height>=500&&backdrop.mainTexture==photo;
            for(int page=0;page<Bloodlines.Pages.Length;page++){
                int p=(page+Bloodlines.Pages.Length-1)%Bloodlines.Pages.Length;
                if(group>=0&&p!=group)continue;
                sheet=p;
                for(int tile=0;tile<PageSize;tile++){
                    int id=At(tile);var f=all[id];
                    if((anatomy||study)&&!sampleSet.Contains(f.number)||replacementsOnly&&!f.bespoke)continue;
                    Select(id,false);Check(player==id&&player!=cpu&&sheet==p&&left.fighter==f,"Select "+id);
                    if(left.FieldModel)originalBodies++;
                    Check(left.FieldModel==f.bespoke,"Model mismatch "+f.title);
                    armory=false;history=-1;Present(Tick);yield return null;
                    if(!replacementsOnly||sampleSet.Contains(f.number)){
                        // Capture the settled guard, including the hand follow and cloth.
                        for(int i=0;i<(sampleSet.Contains(f.number)?34:16);i++){clock+=Tick;fighterClock+=Tick;Present(Tick);}
                    }
                    if(f.number==49||anatomy&&f.number==51){
                        // Ensure shaders have been imported before recording the first draw.
                        for(int warm=0;warm<18;warm++){Present(Tick);yield return null;}
                    }
                    {
#if UNITY_EDITOR
                        yield return new WaitForEndOfFrame();
#endif
                        Check(left.root.localToWorldMatrix.determinant>0&&right.root.localToWorldMatrix.determinant>0,"Reflected rig "+f.title);
                        Check(left.root.right.x>0&&right.root.right.x<0,"Incorrect facing "+f.title);
                        left.CheckGrips();
                        string report=left.FitReport();
                        Check(left.GuardInRange()&&report.IndexOf("NaN",StringComparison.Ordinal)<0,"Invalid guard "+report);
                        if(left.FieldModel)Check(left.ValidFieldPose(),"Invalid guard "+report);
                        readings.Add(report);
                        File.WriteAllLines(Path.Combine(folder,"Fit.log"),readings);
                        SaveRosterFrame(Path.Combine(folder,"Menu-"+f.number+".jpg"));
                    }
#if UNITY_EDITOR
                    if(f.number==49||f.number==91){
                        OpenProfile(id);yield return null;
                        yield return new WaitForEndOfFrame();
                        SaveRosterFrame(Path.Combine(folder,"Profile-"+f.number+".jpg"));history=-1;
                    }
#endif
                    if(anatomy){loaded++;Debug.Log("ANATOMY_MODEL "+f.number);continue;}
                    if(uhdSamples&&(focus.Contains(f.number)||f.number==51||f.number==56)){
                        grade=3;ApplyQuality();LightRig();
                        for(int wait=0;wait<120;wait++){
                            Present(Tick);yield return null;
                            if(wait>=3&&left.MapsReady)break;
                        }
                        CaptureUhd(Path.Combine(folder,"UHD"),f.number);
                        grade=2;ApplyQuality();LightRig();
                    }
                    armory=true;
                    foreach(int clip in new[]{4,5,6,7,8,12,13}){
                        Demo(clip);
                        if(!replacementsOnly||left.FieldModel){
                            for(int sample=0;sample<10;sample++){
                                demoAge=demoTotal*(.041f*(sample+1));
                                Present(Tick);left.CheckGrips();
                                if(left.FieldModel){
                                    poseChecks++;
                                    if(!left.ValidFieldPose())Check(false,$"Invalid strike {f.number} clip {clip} sample {sample} {left.FitReport()}");
                                }
                            }
                        }else {demoAge=demoTotal*.41f;Present(Tick);}
                        if(focus.Contains(f.number)&&(clip==6||clip==7||clip==8)||replacementsOnly&&clip==4||f.number==51||f.number==56||f.number==49||f.number==24||f.number==1||f.unarmed&&clip==5||left.FieldModel&&!f.unarmed&&(clip==6||clip==7)){
                            yield return null;
#if UNITY_EDITOR
                            yield return new WaitForEndOfFrame();
#endif
                            SaveRosterFrame(Path.Combine(folder,"Motion-"+f.number+"-"+clip+".jpg"));
                        }
                        if(!replacementsOnly||left.FieldModel){
                            // Exercise the return through the end of the clip, including
                            // release and regrip after a ranged action.
                            for(int i=1;i<=14;i++){
                                demoAge=demoTotal*(.41f+.041f*i);
                                Present(Tick);left.CheckGrips();
                                if(left.FieldModel)poseChecks++;
                                if(!left.ValidFieldPose())Check(false,$"Invalid recovery {f.number} clip {clip} sample {i} {left.FitReport()}");
                                if(i==7&&group>=0&&(clip==6||clip==7)){
                                    yield return null;
#if UNITY_EDITOR
                                    yield return new WaitForEndOfFrame();
#endif
                                    SaveRosterFrame(Path.Combine(folder,"Motion-"+f.number+"-"+clip+"-recovery.jpg"));
                                }
                            }
                        }
                    }
                    probe.Add(left.GripLog());File.WriteAllLines(Path.Combine(folder,"Contact.csv"),probe);
                    armory=false;demoAge=-1;
                    StartMatch(true);intro=0;duel.Step(new InputFrame{e=true},default);
                    priorL.Reset(duel.left);priorR.Reset(duel.right);
                    for(int t=0;t<f.distance.hit;t++)duel.Step(default,default);
                    Present(Tick);yield return null;
                    Choose();loaded++;Debug.Log("EXPANSION_MODEL "+f.number+" "+f.title);
                    if(loaded%10==0){yield return Resources.UnloadUnusedAssets();GC.Collect();}
                }
            }
            if(!anatomy&&!study&&!replacementsOnly)Check(loaded==all.Length&&readings.Count==all.Length,"Complete page traversal");
            Check(originalBodies==declaredBodies&&declaredBodies>0,"Replacement body count "+originalBodies);
            Check(anatomy||poseChecks==originalBodies*7*24,"Motion sample count "+poseChecks);
            Debug.Log($"EXPANSION_POSES samples={poseChecks}");
            Debug.Log($"EXPANSION_VIEWS models={loaded} replacements={originalBodies} clips={(anatomy?0:loaded*7)}");
        }
    }
}
#endif
