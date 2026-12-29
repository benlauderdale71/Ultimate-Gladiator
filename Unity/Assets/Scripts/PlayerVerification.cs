#if UNITY_STANDALONE_WIN || UNITY_EDITOR
using UnityEngine;
using System.Collections;
using System.IO;

namespace Gladiators
{
    internal sealed partial class FighterView
    {
        // Compare solved vertex positions against samples made by the Windows
        // renderer itself, independently of Unity's joint and matrix decoder.
        internal float CheckReference(string file){
            // Check the original decoder before the new carbine, boot and fabric passes.
            // The armory now plays a live guard. The binary fixture stores
            // the unlayered clip, so release its springs and sole anchors first.
            BeginRound();
            sourcePose=true;
            try{return CheckSource(file);}finally{sourcePose=false;}
        }
        // Visit the actual pre-fight loop and its wrap at 60 Hz. Probe the
        // sleeve center used by ShapeLimbs, not only the much steadier handle.
        internal bool IndependentAttack=>lastTrack==clip+Tracks;
#if UNITY_EDITOR
        internal void ProbeHands(int track,float phase,float dt){
            Sample(track,phase,dt);PositionBody(dt);time+=dt;
        }
#endif
        internal bool CheckReadyArms(){
            float bakedPeak=0,cleanPeak=0,peak=0,wrist=0,bounce=0;
            const float dt=1f/60;
            var last=new Vector3[4];var velocity=new Vector3[2];
            foreach(int track in new[]{0,14}){
                BeginRound();
                int span=Ticks(track),index=track+(capture?0:Tracks);
                var clean=RestingTrack(index);
                var original=tracks[index];
                int elbow=sectionOffset+66*12+5+9*12;
                float Step(short[] data,int offset){
                    int prev=offset-frame.Length;
                    return new Vector3(data[offset]-data[prev],data[offset+1]-data[prev+1],data[offset+2]-data[prev+2]).magnitude/8192;
                }
                for(int t=1;t<=span;t++)for(int side=0;side<2;side++){
                    int indexOfPoint=t*frame.Length+elbow+120*side;
                    bakedPeak=Mathf.Max(bakedPeak,Step(original,indexOfPoint));
                    cleanPeak=Mathf.Max(cleanPeak,Step(clean,indexOfPoint));
                }
                for(int tick=-66;tick<Mathf.Max(span+2,Mathf.CeilToInt(cut.period/dt));tick++){
                    Drive(standby,0,dt);
                    Sample(track,Mathf.Repeat((float)tick/span,1),dt);
                    PositionBody(dt);SeatKnife();
                    for(int side=0;side<2;side++){
                        var center=V(elbow+120*side);
                        // The sleeve exporter lists right, then left.
                        var point=side==0?rightArm.MultiplyPoint3x4(center)+rBend:leftArm.MultiplyPoint3x4(center)+lBend;
                        Vector3 grip=pose[bones+1-side].GetColumn(3);
                        var step=point-last[side];
                        if(tick>=0){
                            peak=Mathf.Max(peak,step.magnitude);
                            bounce=Mathf.Max(bounce,(step-velocity[side]).magnitude);
                            wrist=Mathf.Max(wrist,(grip-last[2+side]).magnitude);
                        }
                        velocity[side]=step;last[side]=point;last[2+side]=grip;
                    }
                }
            }
            Debug.Log($"READY {fighter.id} source={1000*bakedPeak:F2} loop={1000*cleanPeak:F2} elbow={1000*peak:F2} change={1000*bounce:F2} hand={1000*wrist:F2}");
            BeginRound();
            return cleanPeak<.008f&&peak<.02f&&bounce<.013f&&wrist<.024f;
        }
        internal bool CheckGarment(){
            if(fabric.Count==0)return false;
            for(int j=0;j<Columns;j++)if(drape[j]!=Vector3.zero||drape[j+Sheet]!=Vector3.zero)return false;
            for(int j=Columns;j<drape.Length;j++)
                if(j/Columns!=Rows&&!((drape[j]-drape[j-Columns]).sqrMagnitude<.0311f*.0311f))return false;
            return true;
        }
#if UNITY_EDITOR
        // Store the actual high detail bind surface for the interactive
        // inspector. Isolate the final projection from animation and cloth.
        internal void ExportShell(){
            var p=new Vector3[surfacePoints.Length];
            var n=new Vector3[p.Length];
            var delta=new Vector3[p.Length];
            var tilt=new Vector3[p.Length];
            System.Array.Copy(dressed,p,dressed.Length);System.Array.Copy(normal,n,normal.Length);
            for(int j=0;j<splits.Length;j++){
                var e=splits[j];int i=j+rest.Length;
                n[i]=(normal[e.a]+normal[e.b]).normalized;
                p[i]=e.source==i?(p[e.a]+p[e.b])*.5f+n[i]*e.bulge:p[e.source];
            }
            foreach(var region in shell)foreach(var sample in region.samples){
                delta[sample.vertex]=sample.position;
                tilt[sample.vertex]=sample.normal;
            }
            foreach(var f in features){
                delta[f.vertex]+=f.offset;
                tilt[f.vertex]+=f.normalDelta;
            }
            foreach(var pair in seams)delta[pair.x]=p[pair.y]+delta[pair.y]-p[pair.x];
            for(int j=0;j<splits.Length;j++)delta[rest.Length+j]=delta[splits[j].source];
            using(var writer=new BinaryWriter(File.Create(Path.Combine(Application.dataPath,"../Logs/Shell-"+fighter.id+".bin")))){
                writer.Write(p.Length);
                for(int i=0;i<p.Length;i++)for(int k=0;k<3;k++)
                    writer.Write((short)Mathf.RoundToInt(p[i][k]*(k==2?-10000:10000)));
                void Pack(Vector3[] values,float scale){
                    foreach(var v in values)for(int k=0;k<3;k++)
                        writer.Write((sbyte)Mathf.Clamp(Mathf.RoundToInt(v[k]*(k==2?-scale:scale)),-127,127));
                }
                Pack(n,127);Pack(delta,8000);Pack(tilt,128);
                foreach(int index in detailIndex)writer.Write(index);
            }
        }
#endif
        internal void TestStride(){
            var demo=new Duel(fighter,fighter,71).left;
            BeginRound();
            float before=velocity;
            float excursion=0;
            bool stable=true;
            for(int frame=0;frame<=36;frame++){
                velocity=frame<16?1:frame<24?-.76f:0;
                demo.vx=velocity*fighter.speed;
                Drive(demo,0,1f/60f);
                Animate(1,(frame%18)/18f,1f/60f,0);
                stable&=CheckGarment()&&ValidPose();
                excursion=Mathf.Max(excursion,drape[drape.Length-3].magnitude);
            }
            Debug.Log($"FABRIC {fighter.id} bound={fabric.Count} travel={excursion*1000:F1} mm stable={stable}");
            if(!stable||excursion<.001f)Debug.LogError("Garment test "+fighter.title);
            velocity=before;ResetDynamics();
            demo.vx=0;demo.blocking=true;
            float travel=0;
            for(int i=0;i<80;i++){
                Drive(demo,0,1f/60f);
                travel+=take.root.magnitude+take.guard.magnitude+take.weapon.magnitude;
                if(i%8==0){Animate(2,i/80f,1f/60f,0);stable&=ValidPose();}
            }
            if(!stable||travel<.015f)Debug.LogError("Defensive motion "+fighter.title);
            Debug.Log($"GUARD {fighter.id} motion={travel:F4}");
            ResetDynamics();
            RelaxFabric(1);clothSway=default;lastSpeed=flow=0;
        }
        internal Vector3 GripCenter=>pose[bones+2].MultiplyPoint3x4(new Vector3(0,.04f,-.15f));
        internal bool RifleDrawn => gear.RifleActive;
        internal int RailIntersections(){
            int count=0;
            var inv=pose[bones+2].inverse;
            foreach(int i in wrists){
                var p=inv.MultiplyPoint3x4(DrawPoint(i));
                if(p.z<-.223f&&p.z>-.37f&&Mathf.Abs(p.x)<.026f&&Mathf.Abs(p.y-.084f)<.026f)count++;
            }
            return count;
        }
        float CheckSource(string file){
            capture=high=ultra=true;
            classic=illustrated=false;
            float worst=0;
            int worstClip=-1;
            using(var r=new BinaryReader(File.OpenRead(file))){
                int n=r.ReadInt32(),stride=r.ReadInt32();
                if(n!=points.Length||stride!=13)throw new InvalidDataException("Vertex order "+fighter.id);
                foreach(int expected in new[]{0,1,2,3,4,5,6,8,10,12,13}){
                    int id=r.ReadInt32(),tick=r.ReadInt32(),span=r.ReadInt32();
                    if(id!=expected||span!=Ticks(id)||tick<0||tick>span)throw new InvalidDataException("Reference track "+id);
                    Animate(id,(float)tick/span,1,0);
                    double total=0;
                    int samples=0;
                    for(int j=0;j<n;j+=stride){
                        var p=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                        total+=(DrawPoint(j)-p).sqrMagnitude;
                        samples++;
                    }
                    float rms=1000*Mathf.Sqrt((float)(total/samples));
                    if(float.IsNaN(rms)||float.IsInfinity(rms))throw new InvalidDataException("Non-finite reference delta");
                    if(rms>worst){worst=rms;worstClip=id;}
                }
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Unexpected poses");
            }
            Debug.Log($"Windows reference {fighter.id} worst RMS {worst:F3} mm clip {worstClip}");
            return worst;
        }
    }
    // Optional smoke run in the actual packaged player, including GPU resource upload.
    public sealed partial class BattleArena
    {
        int faults;
        bool verifying;
#if UNITY_EDITOR
        const string VerifyKey="Gladiators.VerifyNextPlay";
        [UnityEditor.MenuItem("Gladiators/Verify arena and fighters")]
        static void VerifyInEditor()=>QueueVerification(-1);
        [UnityEditor.MenuItem("Gladiators/Verify SEAL loadout")]
        static void VerifySeal()=>QueueVerification(2);
        [UnityEditor.MenuItem("Gladiators/Review HD roster")]
        static void ReviewHD()=>QueueVerification(-2);
        [UnityEditor.MenuItem("Gladiators/Check two-handed weapons")]
        static void CheckHilts()=>QueueVerification(-3);
        static void QueueVerification(int only){
            if(UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode)return;
            UnityEditor.SessionState.SetInt(VerifyKey+".fighter",only);
            UnityEditor.SessionState.SetBool(VerifyKey,true);
            UnityEditor.EditorApplication.EnterPlaymode();
        }
#endif
        // A hidden Windows swap chain can read back black. In the study
        // harness only, composite the same UHD frame and the real menu into
        // an offscreen target during Repaint, then read it at end of frame.
        RenderTexture courtProof;
        int courtLayers;
        System.Collections.IEnumerator PortraitProof(){
            Application.runInBackground=true;fx.muted=true;
            bool study=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-courtStudy")>=0;
            grade=3;ApplyQuality(study);
            bool narrow=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-studyNarrow")>=0;
            if(study)Screen.SetResolution(narrow?1024:1280,narrow?768:720,false);
            if(study&&uhd){
                for(int i=0;i<8;i++)yield return null;
                courtProof=new RenderTexture(Screen.width,Screen.height,24);
                courtProof.Create();
            }
            for(int i=0;i<38;i++)yield return null;
            yield return new WaitForEndOfFrame();
            var texture=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
            void ReadFrame(){
                var previous=RenderTexture.active;
                try{
                    if(courtProof)RenderTexture.active=courtProof;
                    texture.ReadPixels(new Rect(0,0,texture.width,texture.height),0,0);texture.Apply();
                }finally{RenderTexture.active=previous;}
            }
            ReadFrame();
            int bright=0;
            for(int y=10;y<texture.height;y+=19)for(int x=10;x<texture.width;x+=19)
                if(texture.GetPixel(x,y).maxColorComponent>.33f)bright++;
            if(bright<30){Debug.Log("COURT_DIAGNOSTIC size="+Screen.width+"x"+Screen.height+" composited="+(courtProof!=null)+" layers="+courtLayers);Debug.LogError("Menu proof requires a windowed player with a readable back buffer.");Destroy(texture);Application.Quit(2);yield break;}
            var folder=System.IO.Path.Combine(Application.dataPath,"..","Checks");
            if(study)folder=System.IO.Path.Combine(folder,narrow?"Narrow":"Study");
            System.IO.Directory.CreateDirectory(folder);
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder,"FighterSelect.png"),texture.EncodeToPNG());
            Debug.Log("COURT "+texture.width+"x"+texture.height);
            if(study){
                void Save(string file){
                    ReadFrame();
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder,file+".png"),texture.EncodeToPNG());
                    Debug.Log("COURT_STUDY "+file+" "+Screen.width+"x"+Screen.height);
                }
                string[] pages={"Help","AllKeys","Swap","NoMatches","Punctuation","Controls","Comparison","Techniques","LargeMoves","Links","ProfileKeys","ProfileEnd","Armory","Guard","Compact"};
                foreach(string page in pages){
                    switch(page){
                        case "Help":helpOpen=true;break;
                        case "Punctuation":
                            query="?!.";RefreshFind();
                            if(MatchId>=0)throw new System.Exception("Unexpected punctuation result");
                            break;
                        case "AllKeys":helpKeys=true;break;
                        case "ProfileEnd":readerY=readerEnd;break;
                        case "Swap":helpKeys=helpOpen=false;query=roster.fighters[cpu].title;RefreshFind();break;
                        case "NoMatches":query="zzzzz";RefreshFind();break;
                        case "Controls":query=null;bindingDraft="ZX";break;
                        case "Comparison":bindingDraft=null;compare=true;break;
                        case "Techniques":compare=false;guideOpen=true;break;
                        case "LargeMoves":largeType=true;guideSlot=55;break;
                        case "Links":largeType=false;showCombinations=true;break;
                        case "ProfileKeys":
                            guideOpen=showCombinations=false;largeType=altKeys=true;
                            personalKeys="ZYX123";OpenProfile(73);
                            ReadPage(account.chapters.Length-2);break;
                        case "Armory":history=-1;largeType=altKeys=false;guideOpen=showCombinations=false;armory=true;zoom=2;headGearVisible=false;angle=ReviewAngle;break;
                        case "Guard":zoom=0;angle=ReviewAngle;break;
                        case "Compact":compact=largeType=true;StartMatch(true);intro=0;guideSlot=5;break;
                    }
                    for(int i=0;i<8;i++)yield return null;
                    yield return new WaitForEndOfFrame();
                    Save(page);
                }
            }
            if(courtProof){courtProof.Release();Destroy(courtProof);courtProof=null;}
            Destroy(texture);Application.Quit(0);
        }
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        // Exercise the actual menu dispatcher without a visible swap chain.
        System.Collections.IEnumerator AuditControls(){
            yield return null;
            void Tap(KeyCode key){click=key;try{Controls(0);}finally{click=KeyCode.None;}}
            void Assert(bool ok,string label){if(!ok){Debug.LogError("CONTROL_FAILED "+label);faults++;}}
            foreach(int sign in new[]{1,-1}){
                Assert(StickAxis(sign*.55f,0)==0&&StickAxis(sign*.57f,0)==sign,"stick threshold");
                Assert(StickAxis(sign*.36f,sign)==sign&&StickAxis(sign*.34f,sign)==0,"stick release");
                Assert(StickAxis(-sign*.46f,sign)==0,"stick reversal");
            }
            Assert(ConnectedPads(new[]{"",null,"Pad A","   ","Pad B"})==2,"ignore empty pad entries");
            foreach(int x in new[]{-1,0,1}){
                InputFrame sample=default;
                Assert(!PadEvade(ref sample,x,-1,false,true)&&!PadEvade(ref sample,x,0,true,true)&&
                    !PadEvade(ref sample,x,-1,true,false)&&!sample.dash,"ordinary buttons retained");
                Assert(PadEvade(ref sample,x,-1,true,true)&&sample.dash&&sample.guard&&!sample.jump&&
                    sample.left==(x<0)&&sample.right==(x>0),"single stick evade");
            }
            PollStick();
            var previousKeys=personalKeys;bool useKeys=altKeys;
            altKeys=true;personalKeys="ZYX123";
            Assert(Instructions("S   KHAN'S EDGE")=="Y   KHAN'S EDGE","preserve possessive");
            Assert(Instructions("Use A and S")=="Use Z and Y","control text");
            personalKeys=previousKeys;altKeys=useKeys;
            string oldPad=padLayout;
            Tap(KeyCode.End);
            Assert(editPad&&bindingDraft=="","pad setup");
            if(editPad){
                AddPadButton(19);AddPadButton(19);Assert(bindingDraft=="J"&&bindNotice!=null,"duplicate pad");
                for(int i=18;i>=10;i--)AddPadButton(i);
                Assert(ValidPad(bindingDraft)&&!ValidPad("0012345678")&&!ValidPad("012345678K"),"pad validation");
                padLayout=bindingDraft;
                for(int k=0;k<10;k++)Assert((int)PadButton(k)==(int)KeyCode.JoystickButton0+19-k,"pad "+k);
                padLayout=oldPad;Tap(KeyCode.Escape);
                Assert(bindingDraft==null&&!editPad&&padLayout==oldPad,"pad cancel");
            }
            Tap(KeyCode.Space);Assert(helpOpen&&!helpKeys,"open help");
            Tap(KeyCode.Tab);Assert(helpOpen&&helpKeys,"control list");
            Tap(KeyCode.Tab);Assert(helpOpen&&!helpKeys,"first duel");
            Tap(KeyCode.Escape);Assert(!helpOpen,"close help");
            Tap(KeyCode.Insert);Assert(editMotion&&bindingDraft=="","movement editor");
            Tap(KeyCode.Escape);
            Tap(KeyCode.Home);Assert(!editMotion&&bindingDraft=="","attack editor");
            Tap(KeyCode.Escape);
            Assert(ValidMotion("10429")&&ValidMotion("WZNYT")&&!ValidMotion("WP123")&&!ValidMotion("11111")&&!ValidMotion("A9362"),"movement validation");
            Tap(KeyCode.Slash);query="?!";RefreshFind();Assert(MatchId==-1,"punctuation");
            int savedP=player,savedC=cpu;
            Tap(KeyCode.Return);Assert(query!=null&&player==savedP&&cpu==savedC&&duel==null,"empty result cannot assign");
            Assert(SearchKey("Łódź")==SearchKey("Lodz")&&SearchKey("Œ")==SearchKey("OE"),"accent search");
            Assert(SearchKey("A\uD800B")=="AB","partial character");
            query="";RefreshFind();
            var listed=new System.Collections.Generic.HashSet<int>();
            do{
                for(int row=0;row<MatchPageSize;row++){
                    int ix=MatchAt(row);
                    if(ix>=0)Assert(listed.Add(ix),"repeated result "+ix);
                }
                int page=MatchPage;
                Tap(KeyCode.PageDown);
                Assert(query!=null,"paging closed search");
                if(page>=roster.fighters.Length/MatchPageSize)break;
            }while(MatchPage!=0);
            Assert(listed.Count==roster.fighters.Length&&MatchPage==0,"entire search list");
            Tap(KeyCode.PageUp);Assert(MatchPage==14&&MatchAt(2)==-1,"last page");
            Tap(KeyCode.PageDown);Assert(MatchPage==0,"wrap");
            int choice=MatchAt(0);
            Tap(KeyCode.Return);Assert(query==null&&(opponentCursor?cpu:player)==choice&&duel==null,"empty query assigns highlight");
            if(savedP!=player)Select(savedP,false);
            if(savedC!=cpu)Select(savedC,true);
            query="seal navy";RefreshFind();
            Assert(MatchId>=0&&roster.fighters[MatchId].number==71,"reordered fighter name");
            Tap(KeyCode.Escape);
            for(int i=0;i<roster.fighters.Length;i++){
                var f=roster.fighters[i];
                query=f.title;RefreshFind();Assert(MatchId==i,"title "+f.number);query=null;
                int ix=(f.number-1)*2;
                var peer=System.Array.Find(roster.fighters,r=>r.number==trialPeers[ix]);
                Assert(peer!=null&&peer!=f&&peer.unarmed==f.unarmed,"trial "+f.number);
            }
            Tap(KeyCode.Y);
            Assert(roster.fighters[cpu].number==trialPeers[(roster.fighters[player].number-1)*2],"opponent shortcut");
            Tap(KeyCode.L);Assert(guideOpen,"guide");
            guideSlot=0;
            for(int i=1;i<=4;i++){Tap(KeyCode.PageDown);Assert(guideSlot==i*14%56,"page "+i);}
            Tap(KeyCode.Escape);
            // Use the same pointer and keyboard entry points as the roster.
            // Re-selecting an occupied slot swaps the pair once. An invalid
            // row from a stale GUI repaint must never bypass a filter.
            int assignments=0;
            foreach(bool side in new[]{false,true}){
                if(opponentCursor!=side)Tap(KeyCode.Tab);
                int own=side?cpu:player,other=side?player:cpu;
                void Pair(int first,int second,string note){
                    Assert((side?cpu:player)==first&&(side?player:cpu)==second&&
                        player!=cpu&&query==null&&duel==null&&opponentCursor==side&&
                        left.fighter.id==player&&right.fighter.id==cpu,note);
                    assignments++;
                }
                PickPortrait(own,0);Pair(own,other,"same slot click");
                PickPortrait(other,1);Pair(own,other,"opposite slot click");
                PickPortrait(other,0);Pair(other,own,"left swap");
                PickPortrait(other,1);Pair(own,other,"right swap");
                query=roster.fighters[other].title;RefreshFind();
                PickPortrait(own,0);Assert(query!=null&&MatchId==other,"reject stale search row");
                Tap(KeyCode.Return);Pair(other,own,"search swap");
                query=roster.fighters[other].title;RefreshFind();
                PickPortrait(other,1);Pair(own,other,"search opposite click");
                query=roster.fighters[own].title;RefreshFind();
                Tap(KeyCode.Return);Pair(own,other,"search same selection");
                Tap(KeyCode.Slash);Tap(KeyCode.Tab);
                Assert(query!=null&&opponentCursor!=side,"filter survives side change");
                Tap(KeyCode.Escape);Tap(KeyCode.Tab);Pair(own,other,"cancel filter");
            }
            Assert(ArenaHud.FocusIndex(0,-1,154)==153&&ArenaHud.FocusIndex(153,1,154)==0&&
                   ArenaHud.FocusIndex(77,1,0)==0,"keyboard reader wrap");
            Assert(MenuShortcut(1)==KeyCode.T&&MenuShortcut(2)==KeyCode.L&&
                   MenuShortcut(3)==KeyCode.V&&MenuShortcut(5)==KeyCode.Space,"pad menu actions");
            string savedMotion=motionKeys;
            motionKeys="WZNYT";
            Assert(GuardKey=="N"&&JumpKey=="T"&&DashKey=="Y","mapped defense prompts");
            motionKeys="";
            Assert(GuardKey=="DOWN"&&DashKey=="UP"&&JumpKey=="SPACE","default defense prompts");
            motionKeys=savedMotion;
            Tap(MenuShortcut(1));
            Assert(practice&&duel!=null&&MenuShortcut(1)==KeyCode.None,"practice and live pad isolation");
            input.guard=true;input.jump=true;input.left=true;
            HandleFocus(false);
            Assert(paused&&!input.guard&&!input.jump&&!input.left,"focus loss clears held inputs");
            HandleFocus(true);Assert(paused,"focus return stays paused");
            ReadStick(.91f,-.82f);Assert(padX==0&&padY==0&&moveY==0,"stick held on focus return");
            ReadStick(.1f,-.11f);ReadStick(.66f,0);
            Assert(padX==1&&moveX==1,"stick rearms after neutral");
            paused=false;padInUse=true;input.guard=true;previousPads=2;
            Assert(!CheckPads(1)&&!paused,"second pad remains");
            Assert(CheckPads(0)&&paused&&!input.guard&&padX==0,"active pad disconnect");
            Assert(!CheckPads(1)&&paused,"no automatic resume after reconnect");
            ReadStick(0,0);previousPads=-1;peerUntil=0;
            int beforeStep=intro;
            bool priorDummy=dummyGuard,priorSpeed=slow;
            Tap(MenuShortcut(1));Tap(MenuShortcut(2));Tap(MenuShortcut(0));
            Assert(paused&&StepView&&dummyGuard!=priorDummy&&slow!=priorSpeed&&intro==beforeStep-1,"pad practice guard speed step");
            Tap(MenuShortcut(3));Assert(guideOpen,"pad practice guide");
            Tap(KeyCode.Escape);Tap(KeyCode.Escape);
            Assert(duel==null&&!practice&&!guideOpen,"exit to selection");
            // Project the helmet envelope against the real armory label
            // through rotation. Use the actual eye and crown, expanding
            // the head by 22 cm on either side for the cheek guards.
            Select(book.slots[12],false);
            Assert(left.fighter.number==13,"Viking armory selection");
            armory=true;illustrated=false;
            float priorAspect=eye.aspect;
            int views=0;
            foreach(float ratio in new[]{4f/3,16f/10,16f/9,21f/9}){
                eye.aspect=ratio;
                float w=Mathf.Max(1600,900*ratio),h=w/ratio;
                var title=ArenaHud.ArmoryNameRect(w,h);
                Assert(title.xMin>=0&&title.xMax<=w&&title.yMin>=146&&title.yMax<h*.5f-251,"armory label bounds");
                for(int mode=0;mode<4;mode++){
                    zoom=Mathf.Min(mode,2);headGearVisible=mode==3;
                    for(int i=0;i<8;i++){
                        angle=45*i;Present(Tick);
                        var center=left.root.TransformPoint(left.FaceCenter);
                        float hh=eye.orthographicSize;
                        float x=w*(.5f+(center.x-eye.transform.position.x)/(2*hh*ratio));
                        float y=h*(.5f-(center.y-eye.transform.position.y)/(2*hh));
                        float dx=.22f*w/(2*hh*ratio);
                        float top=left.PortraitHeadroom(center.y)*h/(2*hh);
                        var helmet=new Rect(x-dx,y-top,dx*2,top+.18f*h/(2*hh));
                        Assert(!title.Overlaps(helmet),"Viking label overlaps helmet "+ratio+"/"+mode+"/"+i);
                        views++;
                    }
                    yield return null;
                }
            }
            eye.aspect=priorAspect;
            Debug.Log("CONTROL_DETAIL assignments="+assignments+" armoryViews="+views+" focus=1 guard=1 padLogic=1 readerWrap=1");
            Debug.Log("CONTROL_END roster="+roster.fighters.Length+" errors="+faults);
            Application.Quit(faults==0?0:1);
        }
#endif
        int verifyFighter=-1;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        // Exercise the real rendered solver and the recorded path. Change the
        // pose cadence on playback while preserving the 60 Hz combat clock.
        System.Collections.IEnumerator CheckRecording(){
            var replay=VerifyRecording();
            while(true){
                bool next;
                try{next=replay.MoveNext();}
                catch(System.Exception ex){ Debug.LogException(ex);Application.Quit(1);next=false; }
                if(!next)yield break;
                yield return replay.Current;
            }
        }
        System.Collections.IEnumerator VerifyRecording(){
            yield return null;
            for(int test=0;test<3;test++){
                int a=test==0?13:test==1?71:51, b=test==0?17:test==1?74:49;
                player=book.slots[a-1];cpu=book.slots[b-1];Choose();
                bool series=test==1;
                StartMatch(false,true,false,true,7139,series);
                var events=new System.Text.StringBuilder(4096);
                string original=null;
                int count=0,hits=0,frames=0;
                for(int pass=0;pass<2;pass++){
                    if(pass!=0){
                        click=KeyCode.F7;
                        try{Controls(0);}finally{click=KeyCode.None;}
                        if(!PlayingRecord||duel.finished)throw new System.Exception("Replay did not start");
                    }
                    events.Clear();hits=frames=0;
                    while(true){
                        var fight=duel;
                        if(round>12)throw new System.Exception("Replay series runaway");
                        intro=8;
                        void Mark(Duel.ContactReport h){
                            hits++;
                            events.Append(fight.FilmFrame).Append('/').Append(h.source==fight.left?'L':'R')
                                .Append('/').Append(h.move).Append('/').Append(h.zone).Append('/').Append(h.damage)
                                .Append('/').Append(h.blocked).Append('/').Append(h.parried).Append('/').Append(h.disarmed).Append('|');
                        }
                        fight.OnContact+=Mark;
                        try{
                            while(!fight.finished&&fight.FilmFrame<6000){
                                for(int j=0;j<6&&!fight.finished;j++){
                                    int n=0;
                                    do{TickDuel();n++;frames++;}while(pass==0&&n<2&&!fight.PendingFilmHit&&!fight.finished);
                                    accumulator=Tick*(pass==0?.999f:.40f);clock+=Tick*n;Present(Tick*n);
                                    if(filmRecord.failed)throw new System.Exception("Playback mismatch "+a+" tick "+fight.FilmFrame);
                                }
                                yield return null;
                            }
                        }finally{fight.OnContact-=Mark;}
                        if(!fight.finished||result<=0)throw new System.Exception("Round did not finish");
                        events.Append("end/").Append(round).Append('/').Append(fight.FilmFrame).Append('/').Append(fight.winner)
                            .Append('/').Append(wins).Append('/').Append(losses).Append('|');
                        bool final=Ended;
                        int hold=result;
                        for(int k=0;k<hold;k++)TickDuel();
                        if(final)break;
                    }
                    if(!CanReplay||hits==0||filmRecord.Count==0)throw new System.Exception("Incomplete recording");
                    if(pass==0){original=events.ToString();count=filmRecord.Count;}
                    else if(original!=events.ToString()||filmRecord.Count!=count)throw new System.Exception("Replayed exchanges differ");
                }
                Debug.Log($"REPLAY_OK pair={a}/{b} series={series} rounds={round} ticks={frames} contacts={hits} measured={count}");
                int prior=ReplaySeed;
                click=KeyCode.F8;try{Controls(0);}finally{click=KeyCode.None;}
                if(PlayingRecord||filmRecord.Count!=0||ReplaySeed!=prior||duel.finished)
                    throw new System.Exception("Restart failed to clear recording");
            }
            Debug.Log("RECORDING_COMPLETE pairs=3 errors="+faults);
            Application.Quit(faults==0?0:1);
        }
        void VerifySession(){
            verifying=true;fx.muted=true;Application.runInBackground=true;
            try {
                void Tap(KeyCode key){
                    advancePose=false;click=key;try{Controls(0);}finally{click=KeyCode.None;}
                }
                StartMatch(true);
                int countdown=intro;
                input.Capture("a",1,0,false,"ASDFEQ");click=KeyCode.R;
                Duel.QueueCommand(duel.left,CombatBook.Get(duel.left.fighter,1));
                duel.left.mobility=6;
                padX=moveY=1;SuspendFight();RecoverDisplay();AdvanceFightClock(1);
                if(duel.left.buttons.Count!=0||duel.left.mobility!=0)
                    throw new System.Exception("Suspended command or dash survived");
                if(!paused||input.pressCount!=0||padX!=0||moveY!=0||click!=KeyCode.None||intro!=countdown)
                    throw new System.Exception("Stale input after suspension");
                Tap(KeyCode.P);
                Debug.Log("RECOVERY_OK stale_input=0 pause=1 resume=1");
                Tap(KeyCode.P);
                if(!paused||StepView)throw new System.Exception("Practice pause failed");
                bool block=dummyGuard,half=slow;
                Tap(KeyCode.B);Tap(KeyCode.Minus);
                if(dummyGuard==block||slow==half)throw new System.Exception("Paused options failed");
                for(int i=1;i<=2;i++){
                    Tap(KeyCode.Period);AdvanceFightClock(.1f);
                    if(intro!=countdown-i||!StepView||!advancePose||Alpha!=1)throw new System.Exception("Practice step failed");
                }
                Tap(KeyCode.B);Tap(KeyCode.Minus);Tap(KeyCode.P);
                if(paused||StepView||advancePose||dummyGuard!=block||slow!=half)throw new System.Exception("Practice resume failed");
                AdvanceFightClock(Tick);
                if(practiceStepped||intro!=countdown-3)throw new System.Exception("Double or lost tick");
                Debug.Log("PRACTICE_OK pause=1 guard=1 speed=1 steps=2 resume=1");
                Tap(KeyCode.F1);Tap(KeyCode.Tab);
                for(int page=0;page<16;page++){
                    if(!guideOpen||!showCombinations||seriesPage!=page)
                        throw new System.Exception("Missing combo page "+page);
                    Tap(KeyCode.PageDown);
                }
                Tap(KeyCode.PageUp);Tap(KeyCode.Home);
                var expected=CombatBook.Page(duel.left.fighter,0,15);
                Tap(KeyCode.Return);
                if(guideOpen||duel.left.buttons.Count!=3||duel.left.buttons[2].closing!=expected)
                    throw new System.Exception("Practice queue did not match combo page");
                int quick=0;
                foreach(var f in roster.fighters){
                    for(int axis=-1;axis<=2;axis++)for(int key=0;key<4;key++){
                        var battle=new Duel(f,duel.right.fighter,135);
                        var cmd=new InputFrame();
                        cmd.AddPress(key,0);
                        cmd.directions=axis==2?6:axis+2;
                        battle.Step(cmd,default);
                        int slot=(axis<0?8:axis==0?0:axis==1?28:36)+key;
                        if(battle.left.attack?.technique?.slot!=slot)throw new System.Exception("Key-down direction lost");
                        quick++;
                    }
                }
                Debug.Log("FLOW_OK quick="+quick+" pages=16 queue=1");
                foreach(int hz in new[]{30,60,120,144}){
                    StartMatch(false);
                    for(int frame=0;frame<hz;frame++){
                        if(frame==0)input.Capture("k",2,0,true,"JKL;UI");
                        if(frame==hz/3)input.Capture("j",1,1.0/3,true,"JKL;UI");
                        if(frame==2*hz/3)input.Capture("l",4,2.0/3,true,"JKL;UI");
                        if(frame==hz/2){
                            paused=true;int held=intro;
                            for(int i=0;i<hz;i++)AdvanceFightClock(1f/hz);
                            if(intro!=held)throw new System.Exception("Countdown changed on pause");
                            paused=false;
                        }
                        AdvanceFightClock(1f/hz);
                    }
                    if(intro!=6||duel.left.buttons.Count!=1||duel.left.buttons[0].command?.slot!=18)
                        throw new System.Exception("Wrong countdown command at "+hz+" Hz, intro="+intro);
                }
                var chord=new InputFrame();
                chord.Capture("ljk",7,0,false,"JKL;UI");
                if(chord.pressCount!=3||chord.ordered!=(2|(1<<6)))throw new System.Exception("Reordered mapped inputs");
                Choose();WatchMatch();ContinueStudy();
                if(TrialProgress<=0||TrialProgress>4)throw new System.Exception("Invalid trial slice");
                CancelStudy();if(TrialRunning||duel!=null)throw new System.Exception("Trial failed to cancel");
                WatchMatch();
                int steps=0;
                while(TrialRunning&&steps++<64)ContinueStudy();
                if(TrialRunning||watched==null||duel==null)throw new System.Exception("Trial did not start");
                var check=new MatchTrials(roster.fighters[player],roster.fighters[cpu]);
                if(check.results!=watched.results||check.replaySeed!=watched.replaySeed)throw new System.Exception("Trial changed");
                Choose();WatchMatch();
                if(TrialRunning||duel==null||watched!=lastTrial)throw new System.Exception("Trial cache failed");
                Debug.Log("SESSION_OK countdown=30/60/120/144 pause=4 remap=1 trial=64 cancel=1 cache=1");
                Application.Quit(0);
            }catch(System.Exception ex){Debug.LogException(ex);Application.Quit(1);}
        }
#endif
        void Start(){
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-verifySession")>=0){VerifySession();return;}
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-verifyRecording")>=0){
                verifying=true;Application.runInBackground=true;fx.muted=true;
                StartCoroutine(CheckRecording());return;
            }
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-verifyPilots")>=0){
                verifying=true;Application.runInBackground=true;fx.muted=true;
                StartCoroutine(StudyFights(true,false,-1,true));return;
            }
            bool controls=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-auditControls")>=0;
            bool complete=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-completeContacts")>=0;
            if(controls||complete||System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-contactProof")>=0){
                verifying=true;Application.runInBackground=true;fx.muted=true;
                StartCoroutine(controls?AuditControls():StudyFights(true,complete));return;
            }
#endif
#if UNITY_EDITOR
            if(UnityEditor.SessionState.GetBool(FilmStudyKey,false)){
                UnityEditor.SessionState.EraseBool(FilmStudyKey);
                verifying=true;Application.runInBackground=true;fx.muted=true;
                StartCoroutine(StudyFights());return;
            }
            if(UnityEditor.SessionState.GetBool(PhotographKey,false)){
                UnityEditor.SessionState.EraseBool(PhotographKey);
                verifying=true;Application.runInBackground=true;
                StartCoroutine(Photograph());return;
            }
            if(UnityEditor.SessionState.GetBool(ReplayKey,false)){
                UnityEditor.SessionState.EraseBool(ReplayKey);
                verifying=true;Application.runInBackground=true;
                StartCoroutine(UnityEditor.SessionState.GetBool(SpartanKey,false)?SpartanStudy():RecordReplay());return;
            }
            if(!UnityEditor.SessionState.GetBool(VerifyKey,false))return;
            UnityEditor.SessionState.EraseBool(VerifyKey);
            verifyFighter=UnityEditor.SessionState.GetInt(VerifyKey+".fighter",-1);
            UnityEditor.SessionState.EraseInt(VerifyKey+".fighter");
#else
            #if !JADE_HDRP
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-renderStudy")>=0){StartCoroutine(RenderStudy());return;}
#endif
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-frameTest")>=0){StartCoroutine(FrameTest());return;}
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-courtStill")>=0){StartCoroutine(PortraitProof());return;}
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-wardrobeStudy")>=0)verifyFighter=-15;
            else if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-testRoster")>=0)verifyFighter=-4;
            else if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-gripStudy")>=0)verifyFighter=-15;
            else if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkAnatomy")>=0)verifyFighter=-14;
            else if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-gladiatorsVerify")<0)return;
#endif
            verifying=true;
            Application.runInBackground=true;
            Application.logMessageReceived+=Fault;
            fx.muted=true;
            if(verifyFighter>=-15&&verifyFighter<=-4){StartCoroutine(RosterTrial());return;}
#if UNITY_EDITOR
            if(verifyFighter==-3){StartCoroutine(VerifyHilts());return;}
#endif
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-verifyCast")>=0){
                StartCoroutine(VerifyCast());return;
            }
            StartCoroutine(Verify());
        }
        void Fault(string message,string trace,LogType type){
            if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)faults++;
        }
        void Check(bool ok,string reason){if(!ok)Debug.LogError("Gladiators verification failed: "+reason);}
#if UNITY_EDITOR
        // Capture the in-engine models without the HUD, in roster order.
        const int Tile=384;
        Texture2D actionSheet;
        Texture2D proof;
        void CaptureAttack(int id){
            const int w=448,h=252;
            if(!actionSheet)actionSheet=new Texture2D(4*w,5*h,TextureFormat.RGB24,false);
            var before=RenderTexture.active;
            var full=RenderTexture.GetTemporary(2*w,2*h,24,RenderTextureFormat.ARGB32);
            var tile=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGB32);
            var oldAspect=eye.aspect;
            try{
                eye.targetTexture=full;eye.aspect=w/(float)h;
                eye.Render();
                Graphics.Blit(full,tile);
                RenderTexture.active=tile;
                actionSheet.ReadPixels(new Rect(0,0,w,h),id%4*w,(4-id/4)*h,false);
                if(id==19){
                    actionSheet.Apply(false);
                    File.WriteAllBytes(Path.Combine(Application.dataPath,"../Logs/Strikes.jpg"),actionSheet.EncodeToJPG(91));
                    Destroy(actionSheet);
                }
            }finally{
                eye.targetTexture=null;eye.aspect=oldAspect;eye.ResetAspect();
                RenderTexture.active=before;
                RenderTexture.ReleaseTemporary(tile);RenderTexture.ReleaseTemporary(full);
            }
        }
        void CaptureWarrior(int id){
            string captureDir=Path.GetFullPath(Path.Combine(Application.dataPath,verifyFighter==-2?"../Logs/HD":"../Logs"));
            Directory.CreateDirectory(captureDir);
            if(!proof)proof=new Texture2D(5*Tile,4*Tile,TextureFormat.RGB24,false);
            var old=RenderTexture.active;
            var full=RenderTexture.GetTemporary(2*Tile,2*Tile,24,RenderTextureFormat.ARGB32);
            var tile=RenderTexture.GetTemporary(Tile,Tile,0,RenderTextureFormat.ARGB32);
            try{
                hideGear=true;zoom=2;angle=ReviewAngle;studio=1;
                LightRig();Present(Tick);
                eye.targetTexture=full;
                eye.aspect=1;
                eye.orthographicSize=.337f+Mathf.Max(0,left.CrownHeight-.19f)*.56f;
                eye.Render();
                Graphics.Blit(full,tile);
                RenderTexture.active=tile;
                // Capture a full-resolution image for every fighter.
                {
                    RenderTexture.active=full;
                    var portrait=new Texture2D(2*Tile,2*Tile,TextureFormat.RGB24,false);
                    portrait.ReadPixels(new Rect(0,0,2*Tile,2*Tile),0,0,false);
                    File.WriteAllBytes(Path.Combine(captureDir,"Portrait-"+id+".jpg"),portrait.EncodeToJPG(97));
                    // Check the silhouette with side light on both sides.
                    for(int side=-1;side<=1;side+=2){
                        angle=side*61;studio=side<0?0:2;
                        LightRig();Present(0);
                        eye.orthographicSize=.337f+Mathf.Max(0,left.CrownHeight-.19f)*.56f;
                        eye.Render();
                        RenderTexture.active=full;
                        portrait.ReadPixels(new Rect(0,0,2*Tile,2*Tile),0,0,false);
                        File.WriteAllBytes(Path.Combine(captureDir,$"Profile-{id}-{side}.jpg"),portrait.EncodeToJPG(93));
                    }
                    hideGear=false;
                    for(int warm=0;warm<22;warm++)Present(Tick);
                    foreach(int view in new[]{-1,1}){
                        angle=view*43;zoom=0;Present(Tick);
                        eye.targetTexture=full;eye.aspect=1;eye.orthographicSize=1.155f;
                        eye.Render();RenderTexture.active=full;
                        portrait.ReadPixels(new Rect(0,0,2*Tile,2*Tile),0,0,false);
                        File.WriteAllBytes(Path.Combine(captureDir,$"Kit-{id}-{view}.jpg"),portrait.EncodeToJPG(96));
                    }
                    if(id==2){
                        for(int pose=0;pose<3;pose++){
                            angle=pose==2?-16:38;
                            zoom=1;Present(Tick);
                            left.Animate(pose==0?6:7,pose==0?10f/26:21f/41,1,0);
                            var aim=left.root.TransformPoint((Vector3)left.GripCenter);
                            var cameraPosition=eye.transform.position;
                            eye.transform.position=new Vector3(aim.x,aim.y,cameraPosition.z);
                            eye.orthographicSize=.44f;
                            eye.Render();RenderTexture.active=full;
                            portrait.ReadPixels(new Rect(0,0,2*Tile,2*Tile),0,0,false);
                            File.WriteAllBytes(Path.Combine(captureDir,$"Carbine-{pose}.jpg"),portrait.EncodeToJPG(98));
                            eye.transform.position=cameraPosition;
                        }
                    }
                    hideGear=true;
                    Destroy(portrait);
                    RenderTexture.active=tile;
                }
                proof.ReadPixels(new Rect(0,0,Tile,Tile),id%5*Tile,(3-id/5)*Tile,false);
                if(id==19){
                    proof.Apply(false);
                    var dir=Path.GetFullPath(Path.Combine(Application.dataPath,"../Logs"));
                    Directory.CreateDirectory(dir);
                    File.WriteAllBytes(Path.Combine(captureDir,"Warriors.jpg"),proof.EncodeToJPG(94));
                    Destroy(proof);
                }
            }finally{
                eye.targetTexture=null;eye.ResetAspect();
                RenderTexture.active=old;
                RenderTexture.ReleaseTemporary(tile);RenderTexture.ReleaseTemporary(full);
                hideGear=false;zoom=studio=0;angle=ReviewAngle;LightRig();Present(Tick);
            }
        }
#endif
        bool ValidAttackTiming(FighterView model,int clip){
            var f=model.fighter;
            int span=model.Ticks(clip);
            if(clip==8){
                foreach(int strike in f.special.beats){
                    if(strike>span||StrikeAge(f,clip,strike,span)!=strike)return false;
                }
            }else{
                Move move;
                if(clip>=12){
                    var route=f.combos[clip-12].keys;
                    move=f.normals.Get(route[route.Length-1]);
                }else move=clip==7?f.distance:f.normals.Get("asd"[clip-4]);
                int hit=clip>=12?Mathf.Min(8,move.hit):move.hit;
                if(hit<=0||hit>span||StrikeAge(f,clip,hit,span)!=hit)return false;
            }
            float prior=0;bool varied=false;
            for(int j=1;j<=span*8;j++){
                float age=j*.125f;
                float current=StrikeAge(f,clip,age,span);
                if(!(current>prior&&current<=span))return false;
                varied|=Mathf.Abs(age-current)>.01f;
                prior=current;
            }
            return varied&&prior==span;
        }
        void VerifyTechnique(int id){
            float accelerationSum=0,slide=0,path=0,wristSum=0,peakWrist=0,originalSum=0;
            int samples=0,plants=0;
            foreach(int track in new[]{4,5,6,7,8,12,13}){
                left.BeginRound();
                Demo(track,track<12?0:left.fighter.combos[track-12].keys.Length-1);
                var action=demonstrator.attack;
                int span=left.Ticks(track);
                Check(action.LastBeat<=span,"Release timing "+id+"/"+track);
                Vector3 previous=Vector3.zero,firstTip=Vector3.zero;
                float travel=0;
                Vector3 priorDelta=Vector3.zero,tip=Vector3.zero;
                Vector3[] feet=new Vector3[2],wrists=new Vector3[2],vel=new Vector3[2],oldWrist=new Vector3[2],oldVel=new Vector3[2];
                for(int tick=0;tick<=span;tick++){
                    float phase=StrikeAge(left.fighter,track,tick,span)/span;
                    left.Drive(demonstrator,tick,Tick);
                    left.Animate(track,phase,Tick,0);
#if UNITY_EDITOR
                    if(id==0)left.AuditHoplite(track,tick);
#endif
                    if(tick==0)Check(left.IndependentAttack,"Independent attack "+id+"/"+track);
                    if(id==2)Check(left.RifleDrawn==(track==7),"SEAL loadout "+track+"/"+tick);
                    if(id==2&&track==7){
                        Check(left.WristError<.0002f,"Carbine wrist "+track+"/"+tick);
                        Check(left.RailIntersections()==0,"Sleeve in handguard "+track+"/"+tick);
                    }
                    var position=left.FaceCenter;
                    if(tick==0)firstTip=left.Tip;
                    travel=Mathf.Max(travel,Vector3.Distance(firstTip,left.Tip));
                    Check(Mathf.Abs(position.x)<10&&Mathf.Abs(left.Tip.y)<10&&
                        (tick==0||Vector3.Distance(previous,position)<.65f),"Technique continuity "+id+"/"+track+"/"+tick);
                    // Finite differences at 60 Hz. Measure discontinuities, not just
                    // the distance between endpoints of the authored strike.
                    var delta=position-previous;
                    if(tick>1){
                        accelerationSum+=(delta-priorDelta).sqrMagnitude;
                        path+=Vector3.Distance(tip,left.Tip);
                        samples++;
                    }
                    for(int foot=0;foot<2;foot++){
                        var grip=left.solvedGrip[foot];
                        var raw=left.rawGrip[foot];
                        var rawStep=raw-oldWrist[foot];
                        if(tick>1)originalSum+=(rawStep-oldVel[foot]).sqrMagnitude;
                        oldWrist[foot]=raw;oldVel[foot]=rawStep;
                        var step=grip-wrists[foot];
                        if(tick>1){wristSum+=(step-vel[foot]).sqrMagnitude;peakWrist=Mathf.Max(peakWrist,step.magnitude);}
                        wrists[foot]=grip;vel[foot]=step;
                        var now=left.Sole(foot);
                        if(tick>0&&now.y<.022f&&feet[foot].y<.022f){
                            slide+=Mathf.Abs(now.x-feet[foot].x);plants++;
                        }
                        feet[foot]=now;
                    }
                    priorDelta=delta;tip=left.Tip;previous=position;
                    if(track==6&&tick==span){
                        Check(left.StudyMotion>.001f,"Weapon study "+id);
                        Debug.Log($"STUDY {id} motion={left.StudyMotion:F4}");
                    }
                }
                if(track==6||track==8)Check(travel>.015f,"Stationary weapon "+id+"/"+track);
                Check(left.ValidPose(),"Technique reach "+id+"/"+track);
            }
            Check(samples>0&&plants>0&&path>.1f&&!float.IsNaN(accelerationSum+slide+path)&&!float.IsInfinity(accelerationSum+slide+path),"Motion samples "+id);
            // These are regression limits for this 60 Hz sample sequence,
            // not a measure of historical accuracy or frame rate.
            Check(Mathf.Sqrt(accelerationSum/samples)<.035f,"Head continuity "+id);
            Check(slide/plants<.0045f,"Low foot travel "+id);
            Check(peakWrist<.30f&&Mathf.Sqrt(wristSum/(2*samples))<.036f,"Wrist continuity "+id);
            Debug.Log($"GRIP {id} source={1000*Mathf.Sqrt(originalSum/(2*samples)):F2} delta={1000*Mathf.Sqrt(wristSum/(2*samples)):F2} peak={1000*peakWrist:F2}");
            Debug.Log($"MOTION {id} headDelta={1000*Mathf.Sqrt(accelerationSum/samples):F3} slide={1000*slide/plants:F3} travel={path:F3} planted={plants}");
            demoAge=-1;
            left.BeginRound();
        }
        void VerifyReactions(int id){
            var victim=new Combatant(left.fighter,1);
            var h=new Duel.ContactReport{target=victim,damage=12,zone="HEAD"};
            left.BeginRound();left.Respond(h,true);left.Drive(victim,0,.05f);
            Check(left.HeadPitch>1&&left.Wear.x>0&&left.Wear.y==0,"Head recoil "+id);
            float neck=left.HeadPitch;
            left.Drive(victim,0,0);
            Check(neck==left.HeadPitch,"Stopped reaction "+id);
            left.BeginRound();h.zone="TORSO";
            left.Respond(h,true);left.Drive(victim,0,.05f);
            Check(left.BodyPitch<0&&left.Wear.y>0,"Body recoil "+id);
            float drop=left.Brace;
            left.BeginRound();h.zone="LEGS";
            left.Respond(h,true);left.Drive(victim,0,.05f);
            Check(left.Brace>drop&&left.Wear.z>0,"Leg recoil "+id);
            float low=left.Brace;
            left.BeginRound();left.Respond(h,true);
            for(int i=0;i<6;i++)left.Drive(victim,0,1f/120);
            Check(Mathf.Abs(low-left.Brace)<.001f,"Frame rate dependence "+id);
            left.BeginRound();h.blocked=true;
            left.Respond(h,true);left.Drive(victim,0,.05f);
            Check(left.BodyPitch>0&&left.Wear==Vector3.zero&&left.GuardCompression>0,"Guard "+id);
            left.Respond(h,false);left.Drive(victim,0,.03f);
            float caught=left.GripRecoil;
            left.BeginRound();h.parried=true;
            left.Respond(h,false);left.Drive(victim,0,.03f);
            Check(caught>0&&left.GripRecoil>caught,"Parry redirects blade "+id);
            left.BeginRound();h.ranged=true;
            left.Respond(h,false);left.Drive(victim,0,.03f);
            Check(left.GripRecoil==0,"Remote parry "+id);
            left.BeginRound();h=new Duel.ContactReport{zone="TORSO",key='d',damage=12,
                source=new Combatant(roster.fighters[3],-1)};
            left.Respond(h,true);left.Drive(victim,0,.05f);
            float first=left.BodyTurn,solid=left.Brace;
            left.BeginRound();h.armored=true;left.Respond(h,true);left.Drive(victim,0,.05f);
            Check(left.Brace<solid*.5f,"Armored stability "+id);
            left.BeginRound();h.armored=false;h.source=new Combatant(roster.fighters[5],-1);
            left.Respond(h,true);left.Drive(victim,0,.05f);
            Check(first*left.BodyTurn<0,"Opposite cuts "+id);
            left.BeginRound();h.blocked=true;left.Respond(h,true);left.Drive(victim,0,.05f);
            for(int i=0;i<60;i++)left.Drive(victim,0,Tick);
            Check(Mathf.Abs(left.BodyPitch)<.001f&&Mathf.Abs(left.Brace)<.001f&&Mathf.Abs(left.GuardCompression)<.001f,"Settle "+id);
            left.BeginRound();
        }
        static InputFrame RouteKey(string keys,int index){
            char key=index>=0&&index<keys.Length?keys[index]:' ';
            return new InputFrame{authoredReplay=true,a=key=='a',s=key=='s',d=key=='d'};
        }
        void VerifyRoute(int id,int route){
            var f=left.fighter;
            string keys=f.combos[route].keys;
            var bout=new Duel(f,roster.fighters[(id+7)%20],42){training=true};
            bout.left.x=-.55f;bout.right.x=.55f;
            int hits=0,finish=0;
            bout.OnContact+=h=>{
                hits++;
                Check(h.chain==hits&&hits<=keys.Length&&h.key==keys[hits-1],"Contact order "+id+"/"+keys);
                if(h.finisher)finish++;
            };
            for(int t=0;t<100;t++)bout.Step(RouteKey(keys,t-6),default);
            Check(hits==keys.Length&&finish==1,"Buffered route "+id+"/"+keys);
            left.BeginRound();
            Demo(12+route);
            int seen=0;
            Vector3 prev=Vector3.zero;
            float peak=0;
            for(int j=0;j<300&&Previewing;j++){
                PreviewPose(out int clip,out float phase);
                var a=demonstrator.attack;
                Check(a.Chain==demoStep+1&&phase>=0&&phase<=1,"Preview chain "+id);
                int span=left.Ticks(clip);
                left.Drive(demonstrator,demoAge,Tick);
                left.Animate(clip,StrikeAge(f,clip,phase*span,span)/span,Tick,0);
                var now=left.FaceCenter;
                if(j>0)peak=Mathf.Max(peak,Vector3.Distance(prev,now));
                prev=now;
                if(left.ValidPose())seen|=1<<demoStep;
                AdvanceDemo(Tick);
            }
            Check(!Previewing&&seen==(1<<keys.Length)-1&&peak<.65f,"Combo preview "+id+"/"+route);
            if((id==9&&keys=="dad")||(id==12&&keys=="ddas")||(id==19&&keys=="daa")){
                float prior=id==9?.08166f:id==12?.057f:.05695f;
                Check(peak<prior,"Recovery regression "+id+"/"+keys);
            }
            Debug.Log($"ROUTE {id} {keys} hits={hits} finish={finish} peak={peak*1000:F2}");
            left.BeginRound();
        }
        void VerifyFootwork(int id){
            for(int side=-1;side<=1;side+=2){
                for(int step=-1;step<=1;step+=2){
                    var bout=new Duel(roster.fighters[id],roster.fighters[id],71);
                    var unit=side>0?bout.left:bout.right;
                    var rival=side>0?bout.right:bout.left;
                    unit.x=-side*1.08f;rival.x=side*1.08f;
                    var opener=new InputFrame{authoredReplay=true,a=step>0,s=step<0,attackAxis=step*side};
                    bout.Step(side>0?opener:default,side<0?opener:default);
                    var move=unit.attack;
                    Check(move!=null&&move.step==step&&unit.guard==88,"Directional startup "+id);
                    if(move==null)continue;
                    float start=unit.x;
                    for(int j=1;j<=move.hit;j++){
                        bout.Step(default,default);
                        if(j==5)Check((unit.x-start)*side*step>0,"Step direction "+id);
                    }
                    Check(unit.x*side>start*side,"Return step "+id);
                    Check(bout.left.x<bout.right.x,"Crossed feet "+id);
                }
            }
            var tired=new Duel(roster.fighters[id],roster.fighters[id],73);
            tired.left.guard=2;
            tired.Step(new InputFrame{authoredReplay=true,a=true,attackAxis=1},default);
            Check(tired.left.attack?.step==0,"Low guard fallback "+id);
        }
#if UNITY_EDITOR
        // Fast movement regression using the same seven attacks and final
        // grip transforms as the Windows suite. Skip the per-frame skinning work.
        IEnumerator VerifyHilts(){
            foreach(int id in new[]{1,5,11,13,18}){
                armory=true;Select(id,false);
                float sum=0,peak=0;int samples=0;
                foreach(int track in new[]{4,5,6,7,8,12,13}){
                    left.BeginRound();
                    Demo(track,track<12?0:left.fighter.combos[track-12].keys.Length-1);
                    int span=left.Ticks(track);
                    var p=new Vector3[2];var v=new Vector3[2];
                    for(int tick=0;tick<=span;tick++){
                        left.Drive(demonstrator,tick,Tick);
                        left.ProbeHands(track,StrikeAge(left.fighter,track,tick,span)/span,Tick);
                        for(int j=0;j<2;j++){
                            var now=left.solvedGrip[j];
                            var step=now-p[j];
                            if(tick>1){
                                sum+=(step-v[j]).sqrMagnitude;
                                peak=Mathf.Max(peak,step.magnitude);samples++;
                            }
                            p[j]=now;v[j]=step;
                        }
                    }
                }
                float rms=Mathf.Sqrt(sum/samples);
                Check(rms<.036f&&peak<.30f,"Two-handed motion "+id);
                Debug.Log($"HILT {id} delta={1000*rms:F2} peak={1000*peak:F2}");
                yield return null;
            }
            Application.logMessageReceived-=Fault;
            Debug.Log("GLADIATORS_HILT_COMPLETE errors="+faults);
            if(Application.isBatchMode)UnityEditor.EditorApplication.Exit(faults==0?0:1);
            else UnityEditor.EditorApplication.ExitPlaymode();
        }
#endif
        IEnumerator VerifyCast(){
            var seen=new System.Collections.Generic.HashSet<int>();
            var folder=Path.Combine(Path.GetDirectoryName(Application.consoleLogPath),"CastProof");
            Directory.CreateDirectory(folder);
            var faces=Directory.CreateDirectory(Path.Combine(Path.GetDirectoryName(folder),"FaceProof")).FullName;
            var image=new Texture2D(480,270,TextureFormat.RGB24,false);
            var target=RenderTexture.GetTemporary(480,270,24);
            bool detailProof=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-verifyDetailProof")>=0;
            var detailImage=detailProof?new Texture2D(1920,1080,TextureFormat.RGB24,false):null;
            var detailTarget=detailProof?RenderTexture.GetTemporary(1920,1080,24):null;
            void DetailFrame(string directory,string file){
                if(!detailProof)return;
                string dest=Directory.CreateDirectory(directory+"HD").FullName;
                eye.targetTexture=detailTarget;
                eye.Render();RenderTexture.active=detailTarget;
                detailImage.ReadPixels(new Rect(0,0,1920,1080),0,0,false);
                detailImage.Apply(false);
                File.WriteAllBytes(Path.Combine(dest,file),detailImage.EncodeToJPG(97));
                RenderTexture.active=target;eye.targetTexture=target;
            }
            high=true;
            for(int i=0;i<roster.fighters.Length;i++){
                var f=roster.fighters[i];
                Debug.Log("CAST_BEGIN "+f.number+" "+f.title);
                if(f.number==95){
                    foreach(string typed in new[]{"Jaegerkorpset","Jagerkorpset","J\u00e6gerkorpset"}){
                        query=typed;RefreshFind();Check(MatchId==i,"Search alternate spelling "+typed);
                    }
                }
                if(f.number==90){
                    foreach(string typed in new[]{"UDT/SEAL","UDT SEAL","UDT"}){
                        query=typed;RefreshFind();Check(MatchId==i,"Slash input "+typed);
                    }
                }
                Check(seen.Add(f.number)&&f.number>=1&&f.number<=114,"Publication "+i);
                query=f.title;RefreshFind();Check(MatchId==i,"Exact search "+f.title);
                foreach(bool opponent in new[]{false,true}){
                    int first=(i+1)%roster.fighters.Length,second=(i+2)%roster.fighters.Length;
                    Check(PointerSide(opponent,0)==opponent&&PointerSide(opponent,1)!=opponent,"Mouse side "+f.title);
                    int kept=opponent?first:second;
                    AssignSide(ref first,ref second,MatchId,opponent);
                    Check((opponent?second:first)==i&&(opponent?first:second)==kept,"Cursor "+f.title);
                    AssignSide(ref first,ref second,kept,opponent);
                    Check((opponent?second:first)==kept&&(opponent?first:second)==i,"Swap "+f.title);
                }
                query=null;
                armory=true;Select(i,false);zoom=0;angle=ReviewAngle;studio=1;
                // Destroy is deferred until the frame ends. Never photograph
                // a replacement alongside the retiring model.
                yield return null;
                LightRig();
                for(int j=0;j<9;j++)Present(Tick);
                float deadline=Time.realtimeSinceStartup+45;
                while(!left.MapsReady&&Time.realtimeSinceStartup<deadline){Present(Tick);yield return null;}
                Check(left.root.gameObject.activeInHierarchy&&!right.root.gameObject.activeSelf,"Armory visibility "+f.number);
                var mapArgs=System.Environment.GetCommandLineArgs();
                bool compact=System.Array.IndexOf(mapArgs,"-reserveMaps")>=0||System.Array.IndexOf(mapArgs,"-verifyTextureRetry")>=0;
                bool validMaps=compact?!left.FullMaps&&left.VerifiedReserve():left.FullMaps;
                Check(validMaps&&left.fighter==f&&left.ValidFieldPose(),"Model "+i);
                if(compact&&System.Array.IndexOf(mapArgs,"-verifyMapRestore")>=0){
                    // This cap can only lower the real available commit. Exercise
                    // the same guard used at a round boundary, without exhausting
                    // the host or raising the measured memory headroom.
                    bool refused=!left.RestoreFullMaps(2048UL*1048576);
                    Present(Tick);
                    bool safe=refused&&!left.FullMaps&&left.VerifiedReserve()&&left.ValidFieldPose();
                    Check(safe,"Reserve lost under memory pressure "+f.number);
                    if(safe)Debug.Log("PRESSURE_HELD fighter="+f.number);
                    // The game can wait until another round. Give this single
                    // verification scene a bounded window to see memory return.
                    deadline=Time.realtimeSinceStartup+15;
                    while(!left.RestoreRoom()&&Time.realtimeSinceStartup<deadline){
                        yield return new WaitForSecondsRealtime(.2f);
                    }
                    Check(left.RestoreFullMaps(),"Unable to start texture restore "+f.number);
                    deadline=Time.realtimeSinceStartup+45;
                    while(!left.MapsReady&&Time.realtimeSinceStartup<deadline){Present(Tick);yield return null;}
                    Present(Tick);
                    Check(left.FullMaps&&left.ValidFieldPose(),"Incomplete texture restore "+f.number);
                }
                int renderers=0;
                foreach(var mesh in left.root.GetComponentsInChildren<Renderer>()){
                    if(!mesh.enabled||mesh.forceRenderingOff)continue;
                    renderers++;
                    foreach(var mat in mesh.sharedMaterials)Check(mat&&mat.shader&&mat.shader.isSupported&&mat.shader.name!="Hidden/InternalErrorShader","Material "+i);
                }
                Check(renderers>0,"No renderer "+i);
                var previous=eye.targetTexture;var active=RenderTexture.active;
                try{
                    eye.targetTexture=target;eye.Render();RenderTexture.active=target;
                    image.ReadPixels(new Rect(0,0,480,270),0,0,false);
                    image.Apply(false);
                    string file=f.number.ToString("D3")+".jpg";
                    File.WriteAllBytes(Path.Combine(folder,file),image.EncodeToJPG(95));
                    DetailFrame(folder,file);
                    bool gear=headGearVisible;
                    try{
                        zoom=2;headGearVisible=false;angle=ReviewAngle;
                        Present(Tick);eye.targetTexture=target;eye.Render();RenderTexture.active=target;
                        image.ReadPixels(new Rect(0,0,480,270),0,0,false);
                        image.Apply(false);
                        File.WriteAllBytes(Path.Combine(faces,file),image.EncodeToJPG(95));
                        DetailFrame(faces,file);
                    }finally{zoom=0;headGearVisible=gear;Present(Tick);}
                }finally{RenderTexture.active=active;eye.targetTexture=previous;}
                var bout=MatchTrials.Open(f,roster.fighters[(i+1)%roster.fighters.Length],551+i);
                int hits=0;
                bout.OnContact+=h=>hits++;
                for(int t=0;t<6500&&!bout.finished;t++)bout.Spectate();
                Check(bout.finished&&hits>0,"Combat "+i);
                left.BeginRound();
                foreach(int clip in new[]{4,6,11}){
                    left.Animate(clip,clip==11?.84f:.41f,Tick,0);
                    // Bespoke fighters never upload their donor's hidden plates.
                    // Check the displayed surface plus its hands and rig bounds.
                    bool valid=left.FieldModel?left.ValidFieldPose():left.ValidPose();
                    Check(valid&&left.FaceCenter.sqrMagnitude<10&&left.Tip.sqrMagnitude<25,
                        "Pose "+f.number+"/"+clip+" "+left.FitReport());
                }
                var drill=new Duel(f,bout.right.fighter,993+i){training=true};
                drill.left.disarmed=true;
                Duel.QueueCommand(drill.left,CombatBook.Get(f,0));
                drill.Step(default,default);
                Check(drill.left.attack?.technique==CombatBook.Disarmed(f,0)&&!drill.left.attack.ranged,"Disarm "+i);
                Debug.Log("CAST_OK "+f.number+" hits="+hits+" winner="+bout.winner);
                yield return null;
                if(i%6==5)yield return Resources.UnloadUnusedAssets();
            }
            if(detailProof){RenderTexture.ReleaseTemporary(detailTarget);Destroy(detailImage);}
            RenderTexture.ReleaseTemporary(target);Destroy(image);
            Check(seen.Count==114,"Roster size");
            Debug.Log("CAST_COMPLETE count="+seen.Count+" errors="+faults);
            Application.Quit(faults==0?0:1);
        }
        IEnumerator Verify(){
            high=true;
            var references=Path.GetFullPath(Path.Combine(Application.dataPath,
                Application.isEditor?"../Logs/WindowsReference":"../../../Logs/WindowsReference"));
            bool comparePoses=Directory.Exists(references);
            Debug.Log("GLADIATORS_VERIFY_START reference="+comparePoses);
            var profileNames=new System.Collections.Generic.HashSet<string>();
            for(int i=0;i<roster.fighters.Length;i++){
                int selected=player;
                player=i;
                Action(KeyCode.P);
                Check(Browse()&&history==0&&account.id==i&&account.title==roster.fighters[i].title,"Profile opening "+i);
                Check(profileNames.Add(account.title)&&account.period.Length>4&&account.chapters.Length==(i<20?24:Bloodlines.Page(roster.fighters[i].number)==9?18:10),"Distinct profile "+i);
                for(int page=0;page<account.chapters.Length;page++){
                    ReadPage(page);
                    var c=account.chapters[page];
                    Check(history==page&&c.title.Length>2&&c.section.Length>4&&c.body.Length>=(i<20?195:70)&&c.notes.Length>12,
                        "Incomplete fighter profile "+i+" chapter "+(page+1));
                }
                Debug.Log("PROFILE_OK "+i+" "+account.title+" chapters="+account.chapters.Length);
                Action(KeyCode.RightBracket);
                Check(Browse()&&history==0&&account.id==Relative(i,1),"Next profile "+i);
                Action(KeyCode.LeftBracket);
                Check(Browse()&&history==0&&account.id==i&&player==i,"Return to profile "+i);
                Action(KeyCode.Escape);
                Check(Browse()&&history==-1,"Close profile "+i);
                click=KeyCode.None;
                player=selected;
            }
            Debug.Log("PROFILES_COMPLETE fighters="+profileNames.Count);


            foreach(var name in new[]{"Hoplite","AthleteSkin","Dermis","Wardrobe","BootLeather","Forge","Sculpt","Lamellar","Menpo","Fibres","Armaments","Pigment","Mantle","Guardian","WetFloor","ArenaPlate","Sparks"}){
                if(name=="Sculpt"&&!SystemInfo.supportsTessellationShaders)continue;
                var shader=Resources.Load<Shader>(name);
                Check(shader&&shader.isSupported,name);
#if UNITY_EDITOR
                if(shader)Check(!UnityEditor.ShaderUtil.ShaderHasError(shader),"Shader compilation "+name);
#endif
            }
            for(int i=0;i<20;i++){
                if(verifyFighter>=0&&i!=verifyFighter)continue;
                armory=true;Select(i,false);
                if(i<4){arena=i;LoadArena();}
                float deadline=Time.realtimeSinceStartup+35;
                while(!left.FullMaps&&Time.realtimeSinceStartup<deadline){Present(Tick);yield return null;}
                Check(left.FullMaps,"Full maps for "+i);
                if(i==4||i==17){
                    var kit=roster.fighters[i];
                    Check(!kit.ranged&&kit.normals.d.range<250&&kit.special.reach<260&&kit.cpu.space<200&&kit.distance.kind=="spear"&&left.Gear.HasShield,"Melee loadout "+i);
                    Debug.Log("MELEE_OK "+kit.title+" / "+kit.prop+" / "+kit.specialName);
                }
#if UNITY_EDITOR
                left.ExportShell();
                if(verifyFighter==-2)left.ExportClothes();
                CaptureWarrior(i);
#endif
                Check(left.Refined&&left.AddedVertices>0&&left.DrawFaces>=4*left.OriginalFaces&&left.Projected>100,"Topology "+i);
                Check(left.FoldRemainder==0,"Folded projection "+i);
                Debug.Log($"PROJECTION {i} risks={left.FoldRepairs} remaining={left.FoldRemainder}");
                Debug.Log($"SHELL {i} projected={left.Projected} core={left.ScanCore}");
                Debug.Log($"SURFACE {i} extra={left.AddedVertices} source={left.OriginalFaces} drawn={left.DrawnBodyFaces} culled={left.CoveredFaces} facial={left.Contours} closed={left.PatchedLoops}");
                Check(left.DressedOK(),"Tailoring "+i);
                float rearYaw=left.SoleAngle(0),frontYaw=left.SoleAngle(1);
                Debug.Log($"SOLE {i} rear={rearYaw:F2} front={frontYaw:F2}");
                Check(Mathf.Abs(rearYaw)<50&&Mathf.Abs(frontYaw)<28,"Sole direction "+i);
                Check(left.SleeveFaces>0&&(i==7?left.BootFaces==0:left.BootFaces>0),"Covered regions "+i);
                if(i==0)Check(left.CheckSpartanRig(),"Spartan final joint continuity");
                Check(left.CheckReadyArms(),"Pre-fight arm continuity "+i);
                Debug.Log($"DRESS {i} vertices={left.TailoredCount} boot={left.BootFaces} cuff={left.SleeveFaces}");
                Check(left.SurfaceReady,"Surface channels "+i);
                if(SystemInfo.supportsTessellationShaders)Check(left.Curved,"Curved surface "+i);
                if(verifyFighter==-2){
                    left.TestStride();
                    left.BeginRound();
                    var driver=new Duel(left.fighter,left.fighter,71).left;
                    float worst=0,small=10,big=0,shoeMin=0;
                    Check(i==7?left.ShoeVertices==0:left.ShoeVertices>=800,"Footwear geometry "+i);
                    foreach(int motion in new[]{0,1,2,5,6,8}){
                        int count=motion==1?12:5;
                        for(int t=0;t<=count;t++){
                            driver.clip=motion;driver.blocking=motion==2;
                            left.stridePhase=motion==1?(float)t/count:0;
                            driver.vx=motion==1?left.fighter.speed:0;
                            left.Drive(driver,0,Tick);
                            left.Animate(motion,(float)t/count,Tick,0);
                            Check(left.ValidPose(),"HD pose "+i+"/"+motion);
                            shoeMin=Mathf.Min(shoeMin,left.ShoeLow);
                            if(i==2)Check(left.KnifeAngle>=52&&left.KnifeAngle<=108,"Knife wrist "+motion);
                            for(int foot=0;foot<2;foot++){
                                float contact=left.ContactWidth(foot);
                                small=Mathf.Min(small,contact);big=Mathf.Max(big,contact);
                                worst=Mathf.Min(worst,left.Sole(foot).y);
                            }
                        }
                    }
                    left.BeginRound();
                    var probe=new Duel(left.fighter,left.fighter,71);
                    float peakY=0;
                    for(int t=0;t<74;t++){
                        probe.Step(new InputFrame{right=t<12,jump=t==17},default);
                        var p=probe.left;
                        peakY=Mathf.Max(peakY,p.y);
                        left.floorY=p.y*DrawScale;
                        left.stridePhase=p.clip==1?p.phase:0;
                        left.jumpPhase=p.clip==3?p.phase:0;
                        left.Drive(p,0,Tick);
                        left.Animate(p.clip,p.phase,Tick,0);
                        Check(left.ValidPose()&&left.CheckGarment()&&left.DressedOK()&&left.MantleReady(),"Flight rig "+i+"/"+t);
                    }
                    Check(peakY>.2f&&probe.left.y==0,"Flight and landing "+i);
                    Debug.Log($"FLIGHT {i} height={peakY:F3}");
                    left.floorY=left.jumpPhase=0;left.BeginRound();
                    Debug.Log($"FITTING {i} vertices={left.ShoeVertices} sole={shoeMin*1000:F1}mm");
                    Check(shoeMin>-.005f,"Replacement shoe below ground "+i);
                    Debug.Log($"HD_ROSTER {i} ground={worst*1000:F1}mm projected={small:F3}..{big:F3}");
                    Check(worst>-.005f,"Ground penetration "+i);
                    Check(small>.10f&&big<.40f,"Foot projection "+i);
                    yield return null;
                    armory=false;
                    Choose();
                    if(i%4==3)yield return Resources.UnloadUnusedAssets();
                    continue;
                }
                if(comparePoses){
                    Check(left.CheckReference(Path.Combine(references,i+".bin"))<10,"Windows pose drift "+i);
                }
                VerifyTechnique(i);
                left.TestStride();
                VerifyReactions(i);
                VerifyFootwork(i);
                Check(left.MantleReady(),"Mantle geometry "+i);
                Check(left.MaxFitOffset>.003f&&left.MaxFitOffset<.0391f,"Build displacement "+i);
                Check(left.FittedVertices>1000,"Registered scan "+i);
                Debug.Log($"REGISTERED {i} vertices={left.FittedVertices}");
                Check(left.ValidLoops(),"Motion loop endpoints "+i);
                for(int route=0;route<2;route++)VerifyRoute(i,route);
                for(int mode=0;mode<4;mode++){
                    capture=mode%2==0;classic[i]=mode>=2;
                    left.capture=capture;left.classic=classic[i];left.illustrated=false;
                    if(mode<2){
                        foreach(int attack in new[]{4,5,6,7,8,12,13}){
                            Check(ValidAttackTiming(left,attack),"Attack timing "+i+"/"+mode+"/"+attack);
                            left.Animate(attack,.06f,Tick*.5f,0);
                            Check(left.ValidPose(),"Moving transition "+i+"/"+attack);
                        }
                    }
                    for(int clip=0;clip<15;clip++){
                        left.Animate(clip,.5f,1,0);
                        Check(left.ValidPose(),"Rig "+i+" clip "+clip+" mode "+mode);
                    }
                    Check(left.FaceCenter.sqrMagnitude<10,"Face coordinates "+i);
                    yield return null;
                }
                armory=false;illustrated=true;
                for(int k=0;k<16;k++){left.illustrated=true;left.cel=k;left.Animate(0,0,1,0);}
                yield return null;
                illustrated=false;capture=true;classic[i]=false;
                StartMatch(true);
                intro=0;
                Present(Tick);
                var frame=eye.projectionMatrix*eye.worldToCameraMatrix;
                var anchor=fx.StageMatrix;
                var background=plate.localToWorldMatrix;
                bool captured=false;
                for(int t=0;t<106;t++){
                    input.q=t==0;TickDuel();
                    Present(Tick);
                    Check(left.ValidPose()&&right.ValidPose(),"Special animation "+i+" tick "+t);
                    if(!captured&&!string.IsNullOrEmpty(Readout)){
                        captured=true;
                        Check(left.ValidPose()&&right.ValidPose(),"Contact pose "+i);
                        Check(pendingContacts.Count==0,"Unresolved impact "+i);
                        Check(left.Sole(0).sqrMagnitude<50&&left.Sole(1).sqrMagnitude<50,"Boot positions "+i);
#if UNITY_EDITOR
                        CaptureAttack(i);
#endif
                    }
                    Check(frame==eye.projectionMatrix*eye.worldToCameraMatrix,"Camera during strike "+i);
                }
                Check(fx.StageMatrix==anchor&&plate.localToWorldMatrix==background,"Arena drift "+i);
                Check(!string.IsNullOrEmpty(Readout),"Special contact "+i);
                Debug.Log("Gladiators verified fighter "+i+" "+left.fighter.title);
                yield return null;
                Choose();
                if(i%4==3)yield return Resources.UnloadUnusedAssets();
            }
            StartMatch(true);intro=0;
            Present(Tick);
            var fixedFrame=eye.projectionMatrix*eye.worldToCameraMatrix;
            float peak=0;
            var ground=fx.StageMatrix;
            for(int j=0;j<60;j++){
                input.jump=j==1;
                TickDuel();Present(Tick);
                peak=Mathf.Max(peak,left.root.position.y);
                Check(Mathf.Abs(left.root.position.y-priorL.y*110/197)<.0001f,"Jump projection");
                Check(fixedFrame==eye.projectionMatrix*eye.worldToCameraMatrix,"Camera during jump");
                Check(fx.StageMatrix==ground,"Venue during jump");
            }
            Check(peak>.2f,"Jump input");
            duel.left.x=-5;duel.right.x=5;TickDuel();Present(Tick);
            TickDuel();Present(Tick);
            Check(fixedFrame==eye.projectionMatrix*eye.worldToCameraMatrix,"Camera at full separation");
            Check(ground==fx.StageMatrix,"Arena scale at full separation");
            StartMatch(true);intro=0;
            float steps=0;
            for(int i=0;i<30;i++){
                input.left=true;
                TickDuel();
                steps+=priorL.travel;
            }
            float x0=ScreenX(-140f/110,-140f/110,-12f/110,false);
            Check(steps<0&&Mathf.Abs(steps*left.WorldCycle-(ScreenX(priorL.shown,priorL.shown,priorR.shown,false)-x0))<.002f,"Walk cadence");
            StartMatch(false);
            for(int i=0;i<2;i++){
                intro=0;duel.right.hp=0;TickDuel();
                for(int j=0;j<105;j++)TickDuel();
            }
            Check(Ended&&wins==2&&round==2,"First to two");
            yield return null;
            Debug.Log((verifyFighter==-2?"GLADIATORS_HD_COMPLETE":verifyFighter<0?"GLADIATORS_VERIFY_COMPLETE":"GLADIATORS_LOADOUT_COMPLETE "+verifyFighter)+" errors="+faults);
            Application.logMessageReceived-=Fault;
#if UNITY_EDITOR
            if(Application.isBatchMode)UnityEditor.EditorApplication.Exit(faults==0?0:1);
            else UnityEditor.EditorApplication.ExitPlaymode();
#else
            Application.Quit(faults==0?0:1);
#endif
        }
    }
}
#endif
