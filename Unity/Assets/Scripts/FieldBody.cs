using System;
using System.IO;
using UnityEngine;
using Object=UnityEngine.Object;
namespace Gladiators {
    internal sealed partial class FighterView {
        internal static bool LowHeadroom(ulong physical,ulong commit)=>
            physical<1536UL*1024*1024||commit<2048UL*1024*1024;
        // Unity reports its own texture footprint, not available GPU memory.
        // Keep room for the render targets, shadow atlas and upload staging.
        internal static bool TexturePressure(int videoMiB,ulong textures){
            const ulong mb=1048576;
            return videoMiB>0 && textures+768UL*mb>=(ulong)videoMiB*mb;
        }
        // Leave space for both the bound reserve and the replacement set.
        // Restoring has a higher threshold so the same fighter cannot thrash.
        internal static bool RecoveryRoom(ulong physical,ulong commit,int videoMiB,ulong textures)=>
            physical>=2048UL*1048576&&commit>=3072UL*1048576&&
            !TexturePressure(videoMiB,textures+256UL*1048576);
        bool restoringMaps;
        internal bool RestoreFullMaps(ulong commitLimit=ulong.MaxValue){
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if(FullMaps||!VerifiedReserve()||!FieldBody.CanRestore(commitLimit))return false;
            if(fieldBody!=null)return fieldBody.RestoreMaps();
            // Stream the original performer's maps through the existing
            // asynchronous reader. Leave the base set visible until ready.
            if(!missing||restoringMaps)return false;
            missing=false;restoringMaps=true;
            return true;
#else
            return false;
#endif
        }
        internal bool RestoreRoom(){
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            return FieldBody.CanRestore();
#else
            return false;
#endif
        }
        FieldBody fieldBody;
        internal bool FieldModel=>fieldBody!=null;
        internal bool VerifiedReserve(){
            if(fieldBody!=null)return fieldBody.CompactBound();
            if(!BaseMapsActive)return false;
            for(int i=0;i<3;i++)
                if(large[i]||skin.GetTexture(mapsTo[i])!=maps[i])return false;
            return true;
        }
        internal bool ValidFieldPose()=>fieldBody==null||fieldBody.ValidPose();

        // The down clock runs backward on recovery. Preserve the release
        // direction while falling but do not replay the launch on getting up.
        internal static Vector3 ReleaseTravel(float time,bool thrown,bool rising,PairWork start,
            out Vector3 spine,out float elbow){
            spine=Vector3.zero;elbow=0;
            if(rising)return Vector3.zero;
            float arc=4*time*(1-time),sign=start.pullReverse?-1:1;
            var shift=(thrown?new Vector3(.111f,0,.156f*sign):new Vector3(-.069f,0,-.086f*sign))*(arc*arc);
            if(start.pullDuration<=0)return shift;
            // Departure already includes the last fitted hold. Sample the
            // recipient through separation even when the attacker steps away.
            var move=start;
            float ticks=time*(thrown?25:19);
            move.pullTime=Mathf.Clamp01(start.pullTime+ticks/start.pullDuration);
            move.load=Mathf.SmoothStep(start.load,1,ticks/5);
            ReadPull(start,false,out var hip0,out var spine0,out float elbow0);
            ReadPull(move,false,out var hip,out var lean,out float lift);
            float carry=1-Mathf.SmoothStep(0,1,(time-.22f)/.45f);
            spine=(lean-spine0)*carry;
            elbow=(lift-elbow0)*carry;
            return shift+(hip-hip0)*carry;
        }

        // Keep the established ground contacts and action clock. Each replacement
        // carries its own topology, skin weights, bone lengths and material maps.
        internal float PortraitHeadroom(float eyeY){
            var pose=root.localToWorldMatrix;
            if(fieldBody!=null)return fieldBody.PortraitTop(pose)-eyeY;
            float top=eyeY;
            for(int i=0;i<points.Length;i++){
                if(rest[i].y<eyePoint.y-.08f)continue;
                top=Mathf.Max(top,pose.MultiplyPoint3x4(points[i]).y);
            }
            return Mathf.Max(top-eyeY,CrownHeight);
        }
        sealed partial class FieldBody {
            readonly Vector3[] bind,source,normal,world,direction;
            readonly Matrix4x4[] transform;
            readonly byte[] joints,weights;
            readonly Mesh mesh;
            readonly Material material;
            internal readonly MeshRenderer surface;
            readonly Texture2D[] maps=new Texture2D[3];
            readonly string[] names;
            int hips,chest,neck,head,spine,spine1,collarL,collarR;
            readonly int[] arm=new int[2],leg=new int[2];
            readonly float[] hems;
            readonly float[] sleeves;
            readonly Vector3[] trailing=new Vector3[3],speed=new Vector3[3],previous=new Vector3[3],filtered=new Vector3[3];
            readonly Vector3[] wrist=new Vector3[2];
            struct HeldSleeve {
                internal FighterView partner;
                internal Vector3 anchor,elbow,wrist,pad;
            }
            readonly HeldSleeve[] heldSleeves=new HeldSleeve[2];
            readonly float[] handRoll=new float[2],closure=new float[2];
            readonly Vector3[] holdPoint=new Vector3[2], knuckleLine=new Vector3[2], toeLine=new Vector3[2];
            readonly float[] wristBend=new float[2], gripMiss=new float[2], kneeAngle=new float[2], footYaw=new float[2], armReach=new float[2], legReach=new float[2];
            readonly Quaternion[] handFrame=new Quaternion[2];
            readonly int[] fingerEnd=new int[2];
            bool warm;
            float driveLeg,driveHeight;
            readonly int identity;
            readonly float[] legLength=new float[2],shinLength=new float[2];
            readonly bool tunic;
            Matrix4x4 carriedRifle;
            float sightWeight;
            // The old shoulder belongs to the donor skeleton. Fit the stock and
            // forward hand to this actual chest and arm span as the rifle rises.
            void FitRifle(FighterView v,float dt){
                if(!v.gear.RifleActive){sightWeight=0;return;}
                var gun=v.pose[v.bones+2];
                var barrel=gun.MultiplyVector(Vector3.back).normalized;
                float aligned=Ramp(.57f,.91f,barrel.x)*Ramp(-.62f,-.105f,barrel.y);
                sightWeight=(!warm||dt>.28f)?aligned:Mathf.Lerp(sightWeight,aligned,1-Mathf.Exp(-dt*29));
                var shoulder=transform[chest].MultiplyPoint3x4(bind[arm[0]]);
                var top=transform[head].MultiplyPoint3x4(bind[head]);
                var offset=Footwork(identity);
                float stock=identity<=70?.334f:.25f;
                var pocket=shoulder+new Vector3(.066f+offset.x*.37f,.006f,.018f+offset.y*.48f);
                pocket.y=Mathf.Clamp(top.y-.111f,shoulder.y-.032f,shoulder.y+.044f);
                var goal=pocket-gun.MultiplyVector(new Vector3(0,identity<=70?.027f:.046f,stock));
                Vector3 origin=gun.GetColumn(3);
                origin+=Vector3.ClampMagnitude(goal-origin,.177f)*sightWeight;
                carriedRifle=Matrix4x4.TRS(origin,gun.rotation,Vector3.one);
                v.sockets[2].SetLocalPositionAndRotation(origin,gun.rotation);
            }
            float supportGrip;
            Matrix4x4 heldPole;
            float readyWeight;
            Matrix4x4 readyMain,readyOff;
            // Vary the guard and the path back to guard. At contact the captured
            // socket and weapon edge stay exactly where the duel expects them.
            void ReadyWeapon(FighterView v,Vector3 pelvis,float dt){
                readyOff=v.pose[v.bones];
                readyMain=v.pose[v.bones+1];
                int n=identity;
                bool fieldShield=(n>=31&&n<=33||n>=103)&&v.gear.HasShield;
                if(!fieldShield&&n!=39&&n!=43&&n!=44&&n!=45&&n!=46&&n!=47&&n!=48&&n<61)return;
                bool strike=v.clip>=4&&v.clip<=8||v.clip==12||v.clip==13;
                float limit=0;
                if(strike){
                    int beat=v.clip==7?v.fighter.distance.hit:v.clip<=6?v.fighter.normals.Get("asd"[v.clip-4]).hit:0;
                    float hit=beat>0?Mathf.Clamp((float)beat/v.Ticks(v.clip),.19f,.73f):.43f;
                    limit=1-Ramp(.0f,hit*.74f,v.lastPhase)+Ramp(Mathf.Min(.86f,hit+.11f),.99f,v.lastPhase);
                }else if(v.clip<2)limit=1;
                readyWeight=!warm||dt>.28f?limit:Mathf.Lerp(readyWeight,limit,1-Mathf.Exp(-dt*24));
                float blend=(strike?Mathf.Min(readyWeight,limit):readyWeight)*(1-v.filmWeaponMix);
                if(blend<=.00001f||v.gear.RifleActive)return;
                float swing,level,extend;
                switch(n){
                    case 31:swing=-25;level=-.047f;extend=.056f;break;
                    case 32:swing=9;level=.028f;extend=.031f;break;
                    case 33:swing=11;level=-.026f;extend=-.021f;break;
                    case 103:swing=-36;level=-.069f;extend=.049f;break;
                    case 104:swing=26;level=.016f;extend=.063f;break;
                    case 110:swing=-8;level=.054f;extend=.034f;break;
                    case 111:swing=-27;level=-.024f;extend=.047f;break;
                    case 114:swing=-23;level=-.023f;extend=.019f;break;
                    case 105:swing=16;level=.041f;extend=-.014f;break;
                    case 106:swing=-17;level=-.038f;extend=.055f;break;
                    case 107:swing=-12;level=-.044f;extend=.046f;break;
                    case 108:swing=22;level=.053f;extend=-.034f;break;
                    case 109:swing=-29;level=-.054f;extend=.018f;break;
                    case 112:swing=12;level=.039f;extend=.051f;break;
                    case 113:swing=-6;level=.014f;extend=.025f;break;
                    case 39: swing=16;level=.058f;extend=-.028f;break;
                    case 43: swing=-23;level=-.061f;extend=.034f;break;
                    case 44: swing=24;level=.035f;extend=-.036f;break;
                    case 45: swing=-38;level=-.076f;extend=-.028f;break;
                    case 46: swing=-24;level=-.075f;extend=.052f;break;
                    case 47: swing=19;level=.056f;extend=-.036f;break;
                    case 48: swing=-8;level=-.015f;extend=.005f;break;
                    default:
                        var g=Footwork(n);
                        swing=4+g.x*352;level=g.y*.82f-.014f;extend=(g.z-38)*.002f;break;
                }
                // Knife guards vary in height, reach and presentation. Keep
                // these offsets out of the rifle and throw animations.
                Vector3 guard=new Vector3(.18f,.43f,.14f);
                if(n>=61&&n<=100&&n!=69){
                    switch(n){
                        case 61:case 66:case 73:case 79:case 88:case 98:
                            swing+=31;level+=.081f;extend-=.033f;
                            guard=new Vector3(.25f,.32f,.122f);break;
                        case 62:case 67:case 74:case 80:case 89:case 99:
                            swing-=26;level-=.092f;extend+=.042f;
                            guard=new Vector3(.321f,.477f,.086f);break;
                        case 63:case 68:case 75:case 84:case 86:case 93:case 100:
                            swing+=13;level+=.018f;extend+=.083f;
                            guard=new Vector3(.122f,.464f,.054f);break;
                        case 64:case 70:case 78:case 87:case 90:case 94:
                            swing-=40;level-=.126f;extend-=.018f;
                            guard=new Vector3(.292f,.366f,.135f);break;
                        case 65:case 72:case 77:case 81:case 85:case 91:case 97:
                            swing+=7;level+=.043f;extend-=.047f;
                            guard=new Vector3(.273f,.49f,.035f);break;
                        default:
                            swing-=12;level-=.045f;extend+=.01f;
                            guard=new Vector3(.13f,.387f,.165f);break;
                    }
                }
                float cycle=v.stanceTime*(1.8f+Mathf.Abs(swing)*.022f);
                float shift=.009f*Mathf.Sin(cycle);
                Vector3 wrist=v.pose[v.bones+1].GetColumn(3);
                var turn=Quaternion.AngleAxis((swing+2*Mathf.Sin(cycle*.76f))*blend,Vector3.forward);
                var change=Place(wrist,wrist+new Vector3(extend,level+shift,0)*blend,turn);
                for(int i=1;i<=2;i++){
                    if(i==2&&v.pose[v.bones+2].m13<=.01f)continue;
                    var m=change*v.pose[v.bones+i];
                    if(i==1)readyMain=m;
                    v.sockets[i].SetLocalPositionAndRotation(m.GetColumn(3),m.rotation);
                }
                if(fieldShield){
                    // Move the hand and both sides of the shield together.
                    var cover=new Vector3(-extend*.27f,shift-level*.67f,0)*blend;
                    readyOff=Matrix4x4.Translate(cover)*readyOff;
                    v.sockets[0].localPosition+=cover;
                    v.sockets[3].localPosition+=cover;
                    return;
                }
                Vector3 off=v.pose[v.bones].GetColumn(3);
                var reserve=pelvis+guard;
                if(n==46)reserve=pelvis+new Vector3(.089f,.348f,.158f);
                if(n==47)reserve=pelvis+new Vector3(.141f,.228f,.13f);
                if(n==48)reserve=pelvis+new Vector3(.20f,.508f,.107f);
                if(n==43||n==45)reserve=pelvis+new Vector3(.222f,.265f,.17f);
                if(n>=61&&n<=100)reserve+=new Vector3(.022f*Mathf.Sin(cycle*.8f)+extend*.38f,level*.24f,-.015f);
                readyOff.SetColumn(3,new Vector4(off.x+(reserve.x-off.x)*blend,off.y+(reserve.y+shift-off.y)*blend,off.z+(reserve.z-off.z)*blend,1));
            }
            void FitCarry(FighterView v,float rise){
                if(v.fighter.unarmed||v.gear.RifleActive||identity==7||identity==10)return;
                var shoulder=transform[chest].MultiplyPoint3x4(bind[arm[0]]);
                Vector3 main=readyMain.GetColumn(3);
                float armSpan=Vector3.Distance(bind[arm[0]],bind[arm[0]+1])+Vector3.Distance(bind[arm[0]+1],bind[arm[0]+2]);
                float active=(v.clip<2?1:Mathf.Clamp01(v.guardBlend))*(1-v.filmWeaponMix);
                Vector3 d=Vector3.up*(rise*.71f*active);
                if(identity>=61&&identity<=100&&identity!=69){
                    Vector3 gap=main+d-shoulder;
                    gap.z=Mathf.Clamp(gap.z,-.085f,.176f);
                    gap.x=Mathf.Clamp(gap.x,.293f,.458f);
                    gap.y=Mathf.Clamp(gap.y,-.245f,-.032f);
                    // Keep a raised knife clear of the face and the checking
                    // hand. Apply one rigid change about the actual grip.
                    var blade=readyMain.MultiplyVector(Vector3.up).normalized;
                    float slope=Mathf.Clamp(blade.x,.22f+Footwork(identity).x,.70f);
                    var clear=new Vector3(slope,Mathf.Sqrt(1-slope*slope),Mathf.Clamp(blade.z,-.09f,.23f)).normalized;
                    var swing=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(blade,clear),active*.91f);
                    readyMain=Place(main,main,swing)*readyMain;
                    for(int i=1;i<=2;i++){
                        if(i==2&&v.pose[v.bones+2].m13<.01f)continue;
                        var item=v.sockets[i];
                        item.SetLocalPositionAndRotation(main+swing*(item.localPosition-main),swing*item.localRotation);
                    }
                    d=Vector3.Lerp(d,shoulder+gap-main,active);
                }
                d+=Vector3.ClampMagnitude(main+d-shoulder,armSpan+.048f)-(main+d-shoulder);
                var shift=Matrix4x4.Translate(d);
                readyMain=shift*readyMain;
                bool joined=identity==24||identity==42||v.fighter.Rig==1||v.fighter.Rig==5||v.fighter.Rig==11||v.fighter.Rig==13;
                if(joined)readyOff=shift*readyOff;
                else if(v.gear.HasShield){
                    var left=transform[chest].MultiplyPoint3x4(bind[arm[1]]);
                    Vector3 grip=readyOff.GetColumn(3);
                    float radius=Vector3.Distance(bind[arm[1]],bind[arm[1]+1])+Vector3.Distance(bind[arm[1]+1],bind[arm[1]+2]);
                    var delta=Vector3.ClampMagnitude(grip-left,radius)-(grip-left);
                    readyOff=Matrix4x4.Translate(delta)*readyOff;
                    v.sockets[0].localPosition+=delta;
                    v.sockets[3].localPosition+=delta;
                }
                if(identity>=61&&identity<=100&&identity!=69){
                    var reserve=transform[chest].MultiplyPoint3x4(bind[arm[1]]);
                    Vector3 pos=readyOff.GetColumn(3);
                    var gap=pos-reserve;
                    gap.x=Mathf.Clamp(gap.x,.243f,.39f);
                    gap.y=Mathf.Clamp(gap.y,-.104f,.098f);
                    gap.z=Mathf.Clamp(gap.z,-.083f,.064f);
                    readyOff=Matrix4x4.Translate((reserve+gap-pos)*active)*readyOff;
                }
                v.sockets[1].localPosition+=d;
                if(v.pose[v.bones+2].m13>.01f)v.sockets[2].localPosition+=d;
                if(joined)v.sockets[0].localPosition+=d;
            }
            // A one-handed cast has a separate animation. For a two-handed
            // spear, move the haft and both grip targets as one rigid frame.
            void SetSpear(FighterView v,Vector3 pelvis,float drop,float dt){
                if(identity!=7&&identity!=10)return;
                int index=v.pose[v.bones+2].m13>.01f?2:1;
                var original=v.pose[v.bones+index];
                Vector3 start=original.GetColumn(3);
                bool macedon=identity==7;
                float t=v.lastPhase;
                bool attack=v.clip>=4&&v.clip<=6||v.clip==8||v.clip>=12;
                int beat=attack&&v.clip<=6?v.fighter.normals.Get("asd"[v.clip-4]).hit:0;
                float contact=beat>0?Mathf.Clamp((float)beat/v.Ticks(v.clip),.19f,.73f):.43f;
                float pulse=attack?Ramp(.015f,contact,t)*Ramp(Mathf.Min(1,contact+.48f),contact+.054f,t):0;
                float drive=pulse*(v.clip==5?.18f:v.clip==4?.52f:1);
                float pitch=macedon?.18f:.42f;
                if(v.clip==2)pitch=1.24f;
                float wave=Mathf.Sin(v.stanceTime*(macedon?1.66f:1.98f));
                var axis=new Vector3(1,Mathf.Lerp(pitch+.014f*wave,.018f,drive),.31f-.18f*drive).normalized;
                var at=pelvis+new Vector3(.089f+.202f*drive,(macedon?.236f:.183f)+.121f*drive+.011f*wave,-.148f+.068f*drive);
                // The cinematic grip already contains the measured contact
                // line. Preserve the two-handed guard on either side of it.
                float originalBlend=v.clip==7||v.clip==3?1:Mathf.Max(drop,v.filmWeaponMix);
                float follow=!warm||dt>.28f?1:1-Mathf.Exp(-dt*42);
                follow=Mathf.Lerp(follow,1,v.filmWeaponMix);
                var orientation=Quaternion.FromToRotation(original.MultiplyVector(Vector3.up),axis)*original.rotation;
                at=Vector3.Lerp(at,start,originalBlend);
                orientation=Quaternion.Slerp(orientation,original.rotation,originalBlend);
                if(warm&&dt<=.28f){
                    at=Vector3.Lerp(heldPole.GetColumn(3),at,follow);
                    orientation=Quaternion.Slerp(heldPole.rotation,orientation,follow);
                }
                heldPole=Matrix4x4.TRS(at,orientation,Vector3.one);
                v.sockets[index].SetLocalPositionAndRotation(at,orientation);
            }
            // Use the shaft frame for both hands. Sliding the supporting hand
            // toward the rear hand prevents overextension during the thrust.
            Vector3 PoleGrip(FighterView v,bool lead,Vector3 shoulder,float reach,float dt,ref Matrix4x4 socket,Vector3 center){
                bool pole=identity==24||identity==42;
                if(identity!=7&&identity!=10&&!pole||v.clip==7&&(lead||pole))return center;
                socket=pole?readyMain:heldPole;
                Vector3 at=socket.GetColumn(3);
                Vector3 shaft=socket.MultiplyVector(Vector3.up).normalized;
                if(!lead)return at;
                float grip=pole?-.235f:identity==7?.395f:.314f;
                // Intersect a reach sphere at the shoulder with the haft.
                float proj=Vector3.Dot(shoulder-at,shaft);
                float radius=Mathf.Sqrt(Mathf.Max(0,reach*reach-(shoulder-at-shaft*proj).sqrMagnitude));
                grip=Mathf.Clamp(proj+Mathf.Clamp(grip-proj,-radius,radius),pole?-.36f:.261f,pole?-.122f:.447f);
                supportGrip=!warm||dt>.28f||supportGrip==0?grip:Mathf.Lerp(supportGrip,grip,1-Mathf.Exp(-dt*28));
                return at+shaft*supportGrip;
            }
            static Vector3 Guard(int id,bool lead,float phase){
                float bob=Mathf.Sin(phase),sway=Mathf.Cos(phase*.74f);
                switch(id){
                    case 49:return lead?new Vector3(.334f,.006f+.023f*bob,-.046f):new Vector3(.216f,-.164f+.023f*sway,-.009f);
                    case 50:return lead?new Vector3(.253f,.107f+.026f*bob,-.049f):new Vector3(.194f,.114f,.012f);
                    case 51:return lead?new Vector3(.362f,-.111f+.024f*bob,-.079f):new Vector3(.331f,-.123f-.018f*bob,.068f);
                    case 52:return lead?new Vector3(.345f,-.052f,-.04f):new Vector3(.263f,-.099f+.04f*bob,.043f);
                    case 53:return lead?new Vector3(.312f,.015f+.011f*bob,-.031f):new Vector3(.119f,-.235f,.021f);
                    case 54:return lead?new Vector3(.34f,-.135f+.04f*bob,-.04f):new Vector3(.265f,-.16f+.026f*sway,.029f);
                    case 55:return lead?new Vector3(.262f+.064f*bob,-.042f+.061f*sway,-.072f):new Vector3(.18f-.055f*bob,-.12f-.12f*sway,.054f);
                    case 56:return lead?new Vector3(.302f,-.124f+.045f*bob,-.007f):new Vector3(.198f,-.012f+.014f*sway,-.02f);
                    case 57:return lead?new Vector3(.381f,-.075f+.043f*sway,-.092f):new Vector3(.218f,-.122f+.017f*bob,-.022f);
                    case 58:return lead?new Vector3(.325f,.035f+.024f*bob,-.038f):new Vector3(.241f,.012f,.027f);
                    case 59:return lead?new Vector3(.315f,-.149f+.048f*bob,.023f):new Vector3(.242f,-.123f,-.035f);
                    case 60:return lead?new Vector3(.315f,.061f+.022f*bob,-.041f):new Vector3(.24f,.053f,.017f);
                    default:return lead?new Vector3(.28f,.02f,-.05f):new Vector3(.194f,.046f,.03f);
                }
            }
            static Vector3 V(BinaryReader r)=>new Vector3(r.ReadSingle(),r.ReadSingle(),-r.ReadSingle());
            // The original UDT/SEAL export put both humeri
            // on the left shoulder and included the chest in the right arm.
            // Only repair scans with that signature, leaving replacements free.
            void RepairShoulder(){
                if(identity!=90||collarR<0||collarL<0||
                   (bind[arm[0]]-bind[arm[1]]).sqrMagnitude>.000001f||
                   bind[arm[0]].x<=0||bind[arm[0]+1].x>=0)return;
                bind[arm[0]].x=-bind[arm[1]].x;
                bind[collarR].x=-Mathf.Abs(bind[collarR].x);
                bind[collarL].x=Mathf.Abs(bind[collarL].x);
                for(int i=0;i<source.Length;i++){
                    var p=source[i];
                    int side=p.x<0?0:1;
                    int collar=side==0?collarR:collarL;
                    float lift=Ramp(.122f,.234f,Mathf.Abs(p.x))*Ramp(1.224f,1.361f,p.y);
                    int total=0,first=-1,free=-1;
                    for(int k=4*i;k<4*i+4;k++){
                        int joint=joints[k];
                        if(weights[k]==0){free=k;continue;}
                        if(joint!=arm[0]&&joint!=arm[1]&&joint!=collarR&&joint!=collarL)continue;
                        total+=weights[k];weights[k]=0;
                        if(first<0)first=k;else free=k;
                    }
                    if(first<0)continue;
                    int share=free<0?(lift>.5f?total:0):Mathf.RoundToInt(total*lift);
                    joints[first]=(byte)(share==0?collar:arm[side]);
                    weights[first]=(byte)(share==0?total:share);
                    if(share>0&&share<total){
                        joints[free]=(byte)collar;weights[free]=(byte)(total-share);
                    }
                }
            }
            int Required(string key){
                int j=Array.IndexOf(names,key);
                if(j<0)throw new InvalidDataException("Missing joint "+key);
                return j;
            }
            // Keep large images out of the shared Resources archive. Read only
            // this fighter's data, and discard each encoded map after upload.
            static BinaryReader ReadModel(int id){
                var name="Expansion/"+id+".bytes";
#if UNITY_ANDROID && !UNITY_EDITOR
                // Installed Android players keep their streaming data in the APK.
                using(var apk=System.IO.Compression.ZipFile.OpenRead(Application.dataPath)){
                    var entry=apk.GetEntry("assets/"+name);
                    if(entry==null)throw new InvalidDataException("Missing "+name);
                    var memory=new MemoryStream(checked((int)entry.Length));
                    using(var data=entry.Open())data.CopyTo(memory);
                    memory.Position=0;
                    return new BinaryReader(memory);
                }
#else
                var path=Path.Combine(Application.streamingAssetsPath,name);
                return new BinaryReader(new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read,65536,FileOptions.SequentialScan));
#endif
            }
            // Check commit headroom before decoding. A failed native texture
            // allocation may terminate the process before C# can catch it.
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
            struct MemoryState {
                public uint length,load;
                public ulong totalPhysical,availablePhysical,totalCommit,availableCommit,
                             totalVirtual,availableVirtual,extended;
            }
            [System.Runtime.InteropServices.DllImport("kernel32.dll")]
            static extern bool GlobalMemoryStatusEx(ref MemoryState status);
            static readonly bool forceReserve=Array.IndexOf(Environment.GetCommandLineArgs(),"-reserveMaps")>=0;
            static readonly bool restoreTest=Array.IndexOf(Environment.GetCommandLineArgs(),"-verifyMapRestore")>=0;
            internal static bool CanRestore(ulong commitLimit=ulong.MaxValue){
                if(forceReserve||(failSecondMap&&!restoreTest))return false;
                var m=new MemoryState{length=(uint)System.Runtime.InteropServices.Marshal.SizeOf(typeof(MemoryState))};
                return GlobalMemoryStatusEx(ref m)&&RecoveryRoom(m.availablePhysical,System.Math.Min(m.availableCommit,commitLimit),
                    SystemInfo.graphicsMemorySize,Texture.currentTextureMemory);
            }
            internal static bool RequestReserve(){
                if(forceReserve||TexturePressure(SystemInfo.graphicsMemorySize,Texture.currentTextureMemory))return true;
                var m=new MemoryState{length=(uint)System.Runtime.InteropServices.Marshal.SizeOf(typeof(MemoryState))};
                return GlobalMemoryStatusEx(ref m)&&LowHeadroom(m.availablePhysical,m.availableCommit);
            }
#endif
            // Verification exercises real cleanup after one successful upload.
            static readonly bool failSecondMap=Array.IndexOf(Environment.GetCommandLineArgs(),"-verifyTextureRetry")>=0&&
                Array.IndexOf(Environment.GetCommandLineArgs(),"-gladiatorsVerify")>=0&&
                Array.IndexOf(Environment.GetCommandLineArgs(),"-verifyCast")>=0;
            internal static void CheckUpload(int index,int fighter){
                if(index!=1||!failSecondMap)return;
                Debug.Log("MAP_FAULT fighter="+fighter);
                throw new OutOfMemoryException("Verification upload interruption");
            }
            void ReleasePartialMaps(){
                for(int i=0;i<maps.Length;i++){
                    if(maps[i])Object.Destroy(maps[i]);
                    maps[i]=null;
                }
            }
            bool ReadSet(BinaryReader reader,bool compact,Texture2D[] target,bool restoring=false){
                for(int i=0;i<3;i++){
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
                    if(!compact){
                        if(RequestReserve())return false;
                        if(!restoring)CheckUpload(i,identity);
                    }
#endif
                    int length=reader.ReadInt32();
                    if(length<=0||length>reader.BaseStream.Length-reader.BaseStream.Position)
                        throw new InvalidDataException("Invalid portrait map length");
                    var tex=target[i]=new Texture2D(2,2,TextureFormat.RGB24,true,i!=0);
                    if(!tex.LoadImage(reader.ReadBytes(length),true))return false;
                    int size=(i==2?2048:4096)/(compact?2:1);
                    if(tex.width!=size||tex.height!=size)throw new InvalidDataException("Portrait dimensions");
                    tex.anisoLevel=16;tex.mipMapBias=i==0?-.52f:i==1?-.23f:0;tex.filterMode=FilterMode.Trilinear;tex.wrapMode=TextureWrapMode.Clamp;
                }
                return true;
            }
            long fullMapPosition;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            internal bool RestoreMaps(){
                var staged=new Texture2D[3];
                try{
                    using(var reader=ReadModel(identity)){
                        if(reader.ReadUInt32()!=0x31505247||reader.ReadInt32()!=identity)return false;
                        reader.BaseStream.Position=fullMapPosition;
                        if(!ReadSet(reader,false,staged,true))return false;
                    }
                    for(int i=0;i<3;i++)material.SetTexture(mapsTo[i],staged[i]);
                    for(int i=0;i<3;i++){
                        var old=maps[i];maps[i]=staged[i];staged[i]=null;
                        Object.Destroy(old);
                    }
                    Debug.Log("MAP_RESTORED fighter="+identity);
                    return true;
                }catch(Exception ex) when(ex is IOException||ex is InvalidDataException||ex is OutOfMemoryException){
                    Debug.LogWarning("Keeping reserve maps for "+identity+" after "+ex.GetType().Name);
                    return false;
                }finally{
                    foreach(var tex in staged)if(tex)Object.Destroy(tex);
                }
            }
#endif
            void LoadPortraitMaps(BinaryReader model){
                fullMapPosition=model.BaseStream.Position;
                try{
                    try{if(ReadSet(model,false,maps))return;}
                    catch(OutOfMemoryException){ /* One retry from the start of the independent reserve pack. */ }
                    ReleasePartialMaps();
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
                    using(var backup=new BinaryReader(File.OpenRead(Path.Combine(Application.streamingAssetsPath,"Reserve",identity+".bytes")))){
                        if(backup.ReadUInt32()!=0x31505247||backup.ReadInt32()!=identity)
                            throw new InvalidDataException("Wrong reserve map set");
                        if(ReadSet(backup,true,maps)){
                            Debug.Log("RESERVE_MAPS fighter="+identity);
                            return;
                        }
                    }
#endif
                    throw new InvalidDataException("Texture decode failed for "+identity);
                }catch{
                    ReleasePartialMaps();
                    Object.Destroy(mesh);Object.Destroy(material);
                    throw;
                }
            }
            internal bool CompactBound(){
                for(int i=0;i<3;i++){
                    int expected=i==2?1024:2048;
                    if(!maps[i]||maps[i].width!=expected||maps[i].height!=expected||
                        material.GetTexture(mapsTo[i])!=maps[i])return false;
                }
                return true;
            }
            internal bool MapsReady=>maps[0]&&maps[1]&&maps[2]&&maps[0].width==4096&&maps[0].height==4096&&
                maps[1].width==4096&&maps[1].height==4096&&maps[2].width==2048&&maps[2].height==2048;
            internal FieldBody(FighterView view){
                identity=view.fighter.number;
                tunic=identity>=103||identity>=6&&identity<=8||identity>=10&&identity<=12||identity==15||identity==16||
                      identity==18||identity==22||identity==24||identity==29||identity==30||identity==32||identity==33||
                      identity==35||identity==37||identity==65||identity==67||identity==69||identity==79||identity==95||identity==96||identity>=41&&identity<=44||identity>=46&&identity<=48||identity==49||identity==52||identity==53||identity==54||identity==56||identity==57;
                material=new Material(Resources.Load<Shader>("FieldPortrait")){renderQueue=2001};
                using(var r=ReadModel(view.fighter.number)){
                    if(r.ReadUInt32()!=0x31505247||r.ReadInt32()!=view.fighter.number)
                        throw new InvalidDataException("Roster asset mismatch");
                    int count=r.ReadInt32(),size=r.ReadInt32(),bones=r.ReadInt32();
                    if(count<=0||count>65535||size%3!=0||bones>255)throw new InvalidDataException("Mesh limits");
                    names=new string[bones];bind=new Vector3[bones];transform=new Matrix4x4[bones];
                    for(int i=0;i<bones;i++){names[i]=r.ReadString();bind[i]=V(r);}
                    hips=Required("Hips");chest=Required("Spine2");neck=Required("Neck");head=Required("Head");
                    spine=Array.IndexOf(names,"Spine");spine1=Array.IndexOf(names,"Spine1");
                    collarL=Array.IndexOf(names,"LeftShoulder");collarR=Array.IndexOf(names,"RightShoulder");
                    for(int side=0;side<2;side++){
                        var prefix=side==0?"Right":"Left";
                        arm[side]=Required(prefix+"Arm");leg[side]=Required(prefix+"UpLeg");
                        int end=Required(prefix+"Hand")+1;
                        while(end<bones&&names[end].StartsWith(prefix+"Hand",StringComparison.Ordinal))end++;
                        fingerEnd[side]=end;
                        int palm=Required(prefix+"Hand");
                        if(identity==48)GuardHandPivots(side,prefix,palm);
                        var knuckle=bind[Required(prefix+"HandMiddle1")]-bind[palm];
                        // Center the shaft under the middle metacarpal, allowing for
                        // the thickness of the glove. The two wrists are asymmetric.
                        // Recover the actual finger hinge from the digit bases. Some
                        // scans have the knuckles swept thirty degrees from the arm.
                        int outside=Array.IndexOf(names,prefix+"HandPinky1"),inside=Array.IndexOf(names,prefix+"HandIndex1");
                        // The closed Muay Thai gloves have a thumb and a single finger chain.
                        var line=outside>=0&&inside>=0?bind[outside]-bind[inside]:Vector3.forward;
                        line.y=0;
                        line=Vector3.RotateTowards(Vector3.forward,line.normalized,.68f,0);
                        knuckleLine[side]=line;
                        var local=Quaternion.LookRotation(line,Vector3.up);
                        handFrame[side]=Quaternion.Inverse(local);
                        var finger=handFrame[side]*knuckle;
                        float depth=Mathf.Clamp(Mathf.Abs(finger.x)-.017f,.054f,.12f);
                        holdPoint[side]=local*new Vector3((side==0?-1:1)*depth,finger.y-(identity==77?.043f:.034f),finger.z*.74f);
                        if(arm[side]+1!=Required(prefix+"ForeArm")||arm[side]+2!=Required(prefix+"Hand")||
                           leg[side]+1!=Required(prefix+"Leg")||leg[side]+2!=Required(prefix+"Foot")||
                           leg[side]+3!=Required(prefix+"ToeBase"))throw new InvalidDataException("Bone sequence");
                        legLength[side]=(bind[leg[side]]-bind[leg[side]+1]).magnitude;
                        shinLength[side]=(bind[leg[side]+1]-bind[leg[side]+2]).magnitude;
                    }
                    source=new Vector3[count];normal=new Vector3[count];world=new Vector3[count];direction=new Vector3[count];
                    fieldTeam=view.meshTeam;
                    skinWorkers=count>=10000?view.meshWorkers:1;
                    var uv=new Vector2[count];hems=new float[count];sleeves=new float[count];
                    for(int i=0;i<count;i++)source[i]=V(r);
                    for(int i=0;i<count;i++)normal[i]=V(r);
                    for(int i=0;i<count;i++)uv[i]=new Vector2(r.ReadSingle(),1-r.ReadSingle());
                    joints=r.ReadBytes(4*count);weights=r.ReadBytes(4*count);
                    RepairShoulder();
                    if(identity==48)GuardHandWeights();
                    IndexHands();
                    if(identity==56)for(int i=0;i<count;i++){
                        ref var point=ref source[i];
                        if(point.y<.56f||point.y>.91f)continue;
                        float coat=Ramp(.563f,.735f,point.y)*Ramp(.92f,.75f,point.y)*Ramp(.092f,.165f,Mathf.Abs(point.z));
                        // Lay the side opening of the jacket against the pants.
                        point.y-=coat*.033f;
                        point.z*=1-.11f*coat;
                    }
                    var triangles=new int[size];
                    for(int i=0;i<size;i+=3){
                        triangles[i]=r.ReadUInt16();triangles[i+2]=r.ReadUInt16();triangles[i+1]=r.ReadUInt16();
                    }
                    if(identity==51||identity==56)triangles=CleanShells(triangles);
                    triangles=FitHeadPieces(identity,triangles,source,normal,bind[head]);
                    int[] crown=null;
                    if(identity==113)
                        triangles=RestoreCrown(triangles,source,normal,bind[head],uv,joints,weights,head,out crown);
                    if(identity==51){FitRikishi(triangles);FitWrap();}
                    if(identity==56)ShapeCuffs();
                    for(int i=0;i<count;i++){
                        var p=source[i];float x=Mathf.Abs(p.x);
                        // The vent opens below the belt. Keep calf bindings and skin rigid.
                        if(identity==56&&p.y<.81f)continue;
                        if(tunic){
                            float edge=identity>=103?(identity==109?.53f:identity==107?.61f:.73f):identity==6||identity==24?.27f:identity==29||identity==35||identity==37?.51f:identity>=30&&identity<=33?.61f:identity==7||identity==11||identity==18?.57f:.39f;
                            float depth=Mathf.Abs(p.z-bind[hips].z);
                            float mass=identity==6?1.1f:identity==24||identity==8?.62f:identity<49?.77f:1f;
                            hems[i]=mass*Ramp(edge-.092f,edge+.022f,p.y)*Ramp(1.01f,edge+.103f,p.y)*Ramp(.08f,.157f,depth);
                        }
                        if(tunic&&(identity>=49||identity==12||identity==18||identity==42||identity==43||identity==44||identity==61||identity==62||identity==65||identity==67||identity==69||identity==79||identity==95||identity==96))sleeves[i]=Ramp(.26f,.54f,x)*Ramp(.69f,.61f,x)*Ramp(1.42f,1.29f,p.y);
                    }
                    // Principal axis of the actual sole, independent of the toe joint.
                    // Keep its hemisphere consistent with the anatomy of the scan.
                    for(int s=0;s<2;s++){
                        int boot=leg[s]+2;
                        Vector3 toe=Vector3.ProjectOnPlane(bind[boot+1]-bind[boot],Vector3.up).normalized;
                        float xx=0,zz=0,xz=0,x=0,z=0,n=0;
                        foreach(var p in source){
                            if(p.y>.073f||(p.x<0)!=(s==0)||(p-bind[boot]).sqrMagnitude>.16f)continue;
                            n++;x+=p.x;z+=p.z;xx+=p.x*p.x;zz+=p.z*p.z;xz+=p.x*p.z;
                        }
                        if(n>25){
                            float a=.5f*Mathf.Atan2(2*(xz-x*z/n),zz-xx+(x*x-z*z)/n);
                            var sole=new Vector3(-Mathf.Sin(a),0,-Mathf.Cos(a));
                            toe=Vector3.RotateTowards(toe,sole,.29f,0);
                        }
                        toeLine[s]=toe;
                    }
                    Tailor(triangles);
                    mesh=new Mesh{name="Field body "+view.fighter.title};mesh.MarkDynamic();
                    mesh.vertices=source;mesh.normals=normal;mesh.SetUVs(1,source);mesh.uv=uv;mesh.triangles=triangles;
                    // Attribute follows the same vertices and never slides across a moving limb.
                    var light=Resources.Load<TextAsset>("FieldLight/"+identity);
                    if(!light)throw new InvalidDataException("Missing garment illumination "+identity);
                    byte[] field=light.bytes;
                    if(field.Length!=count*4+12||BitConverter.ToInt32(field,0)!=0x31444c46||
                       BitConverter.ToInt32(field,4)!=identity||BitConverter.ToInt32(field,8)!=count)
                        throw new InvalidDataException("Mismatched surface "+identity);
                    var localShade=new Color32[count];
                    for(int i=0,j=12;i<count;i++,j+=4)localShade[i]=new Color32(field[j],field[j+1],field[j+2],255);
                    if(crown!=null)foreach(int i in crown)localShade[i]=new Color32(241,233,128,255);
                    // The monk's apron and trousers overlap in bind space.
                    // Locate the cloth by connected shell, even at a UV split.
                    if(underRobe!=null)for(int i=0;i<count;i++)if(underRobe[i])localShade[i].a=0;
                    mesh.colors32=localShade;
                    FitMaterials();
                    if(identity!=51){
                        EnsurePortraitDepth();
                        Vector3 l=material.GetVector("_FieldL"),right=material.GetVector("_FieldR");
                        var eyes=bind[head]+Vector3.Scale(l+right,new Vector3(.0005f,.0005f,-.0005f));
                        FitFieldSurface(identity,triangles,source,normal,world,eyes,
                            Mathf.Clamp((right.x-l.x)/64f,.81f,1.48f),(bind[arm[0]]+bind[arm[1]])*.5f,
                            facialDepth,portraitDepth);
                    }
                    RefineHead(triangles,uv,localShade);
                    mesh.bounds=new Bounds(Vector3.up,new Vector3(5,5,5));
                    LoadPortraitMaps(r);
                }
                    material.SetFloat("_Uniform",identity);
                material.SetFloat("_Dress",identity==50||identity==58||identity==35||identity==37?1:identity==55||identity==59||identity==57||identity==60?2:0);
                material.mainTexture=maps[0];material.SetTexture("_Detail",maps[1]);material.SetTexture("_Metal",maps[2]);
                foreach(var old in view.root.GetComponentsInChildren<Renderer>(true))
                    old.forceRenderingOff=true;
                if(!view.fighter.unarmed)view.gear.DisplayWeaponsOnly();
                var model=new GameObject("Field portrait");
                model.transform.SetParent(view.root,false);
                model.AddComponent<MeshFilter>().sharedMesh=mesh;
                surface=model.AddComponent<MeshRenderer>();
                surface.sharedMaterial=material;
                if(identity==51)BindCrown();
                if(identity==80)BindGignShield();
                if(identity==4)AttachVisor(view);
            }
            // Called only by the roster verifier. Validate current joint
            // frames and deformed vertices independently of camera exposure.
            internal bool Supported(){
                for(int s=0;s<2;s++){
                    if(!(footYaw[s]>=-30&&footYaw[s]<=34&&kneeAngle[s]<102&&legReach[s]<1.09f&&armReach[s]<1.10f))return false;
                    var thigh=leg[s];
                    var knee=transform[thigh+1].MultiplyPoint3x4(bind[thigh+1]);
                    var upper=transform[thigh].MultiplyPoint3x4(bind[thigh]);
                    var ankle=transform[thigh+2].MultiplyPoint3x4(bind[thigh+2]);
                    if(knee.y<ankle.y||knee.y>upper.y||knee.x<Mathf.Lerp(ankle.x,upper.x,.5f)-.045f)return false;
                }
                return true;
            }
            internal string Measurements(){
                string line="";
                for(int s=0;s<2;s++)
                    line+=$" | leg={legReach[s]:F2} yaw={footYaw[s]:F0} knee={kneeAngle[s]:F0} arm={armReach[s]:F2} roll={handRoll[s]:F0} bend={wristBend[s]:F0} miss={gripMiss[s]*1000:F1}";
                return line;
            }
            internal bool ValidPose(){
                if(!warm||!surface.enabled||surface.forceRenderingOff)return false;
                for(int s=0;s<2;s++){
                    if(!(wristBend[s]<10&&gripMiss[s]<.008f&&Mathf.Abs(handRoll[s])<=96))return false;
                }
                foreach(var m in transform){
                    var p=m.MultiplyPoint3x4(Vector3.zero);
                    if(!(p.sqrMagnitude<144))return false;
                }
                foreach(var p in world)if(!(p.sqrMagnitude<64))return false;
                return true;
            }
            public void Release(){
                ReleaseGignShield();
                ReleaseCrown();
                Object.Destroy(mesh);Object.Destroy(material);
                foreach(var map in maps)Object.Destroy(map);
            }
            static Matrix4x4 Place(Vector3 origin,Vector3 destination,Quaternion q){
                var m=Matrix4x4.Rotate(q);
                var delta=destination-m.MultiplyVector(origin);
                m.m03=delta.x;m.m13=delta.y;m.m23=delta.z;
                return m;
            }
            // Scale only the bone axis. A small stride correction must not inflate a calf.
            Matrix4x4 Link(int i,Vector3 start,Vector3 end,Quaternion baseQ){
                var a=bind[i+1]-bind[i];var b=end-start;
                var q=Quaternion.FromToRotation(baseQ*a,b)*baseQ;
                var m=Matrix4x4.Rotate(q);
                var correction=(b-q*a)/Mathf.Max(.0001f,a.sqrMagnitude);
                for(int row=0;row<3;row++)for(int col=0;col<3;col++)m[row,col]+=correction[row]*a[col];
                var d=start-m.MultiplyVector(bind[i]);m.m03=d.x;m.m13=d.y;m.m23=d.z;
                return m;
            }
            void Drape(int panel,Vector3 point,float dt){
                var displacement=point-previous[panel];
                previous[panel]=point;
                if(!warm||dt>.28f||displacement.sqrMagnitude>.22f){
                    trailing[panel]=speed[panel]=filtered[panel]=Vector3.zero;return;
                }
                if(dt<=.00001f)return;
                var velocity=Vector3.Lerp(filtered[panel],Vector3.ClampMagnitude(displacement/dt,4),1-Mathf.Exp(-dt*27));
                speed[panel]-=(velocity-filtered[panel])*(panel==0?.38f:.23f);
                filtered[panel]=velocity;
                int ticks=Mathf.CeilToInt(dt*120);float h=dt/ticks;
                for(int i=0;i<ticks;i++){
                    speed[panel]=(speed[panel]-trailing[panel]*h*(panel==0?(identity==6?99:identity==24?160:129):182))*Mathf.Exp(-h*(panel==0?10f:9.5f));
                    trailing[panel]=Vector3.ClampMagnitude(trailing[panel]+speed[panel]*h,panel==0?.052f:.031f);
                }
            }
            // The captured step provides the ground contact and timing. Vary the
            // stride length, track width and rear-foot opening without moving
            // a planted foot back and forth during the breathing loop.
            static Vector3 Footwork(int id){
                switch(id){
                    case 6:return new Vector3(-.033f,.015f,29);
                    case 7:return new Vector3(.058f,-.021f,49);
                    case 8:return new Vector3(-.022f,.023f,35);
                    case 9:return new Vector3(.026f,.019f,43);
                    case 10:return new Vector3(.008f,.043f,31);
                    case 11:return new Vector3(.039f,-.013f,52);
                    case 12:return new Vector3(.042f,.012f,36);
                    case 15:return new Vector3(-.037f,.012f,41);
                    case 16:return new Vector3(.021f,.032f,34);
                    case 18:return new Vector3(.052f,-.008f,55);
                    case 22:return new Vector3(-.017f,.05f,31);
                    case 24:return new Vector3(.046f,.027f,47);
                    case 28:return new Vector3(.033f,.024f,41);
                    case 29:return new Vector3(-.046f,.042f,37);
                    case 30:return new Vector3(.03f,-.014f,48);
                    case 31:return new Vector3(-.026f,-.02f,31);
                    case 32:return new Vector3(.047f,.016f,52);
                    case 33:return new Vector3(.01f,.02f,34);
                    case 35:return new Vector3(.024f,.047f,43);
                    case 37:return new Vector3(.06f,-.014f,29);
                    case 39:return new Vector3(.016f,.017f,44);
                    case 41:return new Vector3(.038f,.028f,32);
                    case 42:return new Vector3(.06f,.012f,48);
                    case 43:return new Vector3(-.032f,.047f,36);
                    case 44:return new Vector3(.028f,-.007f,47);
                    case 45:return new Vector3(-.067f,.041f,32);
                    case 46:return new Vector3(.036f,.009f,31);
                    case 47:return new Vector3(-.024f,.004f,42);
                    case 48:return new Vector3(.026f,.028f,38);
                    case 49:return new Vector3(.043f,.012f,51);
                    case 50:return new Vector3(-.063f,-.008f,24);
                    case 51:return new Vector3(-.12f,.128f,42);
                    case 52:return new Vector3(-.079f,.055f,28);
                    case 53:return new Vector3(.055f,-.015f,47);
                    case 54:return new Vector3(-.027f,.078f,26);
                    case 55:return new Vector3(.011f,.057f,46);
                    case 56:return new Vector3(.021f,-.029f,61);
                    case 57:return new Vector3(-.038f,.04f,34);
                    case 58:return new Vector3(-.018f,-.027f,39);
                    case 59:return new Vector3(.015f,.057f,27);
                    case 60:return new Vector3(-.047f,.021f,32);
                    case 61:return new Vector3(-.024f,.031f,31);
                    case 62:return new Vector3(.018f,.016f,36);
                    case 63:return new Vector3(.033f,.039f,27);
                    case 64:return new Vector3(-.036f,.043f,36);
                    case 65:return new Vector3(.053f,.012f,44);
                    case 66:return new Vector3(-.027f,.055f,41);
                    case 67:return new Vector3(-.042f,.006f,31);
                    case 68:return new Vector3(.041f,.024f,37);
                    case 69:return new Vector3(-.032f,-.008f,43);
                    case 70:return new Vector3(.027f,.048f,46);
                    case 72:return new Vector3(-0.03f,0.019f,27);
                    case 73:return new Vector3(0.012f,0.014f,43);
                    case 74:return new Vector3(0.005f,0.042f,32);
                    case 75:return new Vector3(0.038f,0.015f,36);
                    case 76:return new Vector3(-0.058f,0.012f,27);
                    case 78:return new Vector3(-0.023f,0.031f,24);
                    case 79:return new Vector3(0.027f,0.026f,45);
                    case 80:return new Vector3(-0.05f,0.056f,25);
                    case 81:return new Vector3(-0.019f,0.023f,31);
                    case 82:return new Vector3(0.026f,0.014f,31);
                    case 83:return new Vector3(0.045f,0.006f,39);
                    case 84:return new Vector3(-0.016f,0.008f,27);
                    case 85:return new Vector3(0.009f,0.016f,29);
                    case 86:return new Vector3(-0.032f,0.035f,30);
                    case 87:return new Vector3(-0.008f,0.014f,34);
                    case 88:return new Vector3(0.028f,0.018f,43);
                    case 89:return new Vector3(-0.053f,0.039f,28);
                    case 90:return new Vector3(-0.029f,0.014f,26);
                    case 91:return new Vector3(-0.018f,0.031f,34);
                    case 92:return new Vector3(0.037f,0.008f,46);
                    case 93:return new Vector3(0.022f,0.01f,37);
                    case 94:return new Vector3(-0.035f,0.044f,27);
                    case 95:return new Vector3(0.031f,0.021f,33);
                    case 96:return new Vector3(-0.015f,0.062f,38);
                    case 97:return new Vector3(0.027f,0.036f,32);
                    case 98:return new Vector3(0.052f,0.014f,48);
                    case 99:return new Vector3(-0.036f,0.022f,24);
                    case 103:return new Vector3(0.025f,0.027f,42);
                    case 104:return new Vector3(-0.011f,0.009f,29);
                    case 105:return new Vector3(-0.036f,0.016f,34);
                    case 106:return new Vector3(0.006f,0.032f,47);
                    case 107:return new Vector3(0.023f,-0.006f,32);
                    case 108:return new Vector3(0.046f,0.022f,50);
                    case 109:return new Vector3(-0.025f,0.005f,27);
                    case 110:return new Vector3(0.022f,0.038f,51);
                    case 111:return new Vector3(-0.008f,0.019f,39);
                    case 112:return new Vector3(0.013f,0.029f,37);
                    case 113:return new Vector3(0.032f,0.024f,55);
                    case 114:return new Vector3(0.041f,0.013f,30);
                    case 100:return new Vector3(0.014f,0.043f,35);
                    case 77:return new Vector3(-.043f,.018f,25);
                    default:return new Vector3(0,0,39);
                }
            }
            // Each target is relative to the striking shoulder. The other arm
            // can check, pull, frame or cover instead of copying the strike.
            Vector3 Strike(int action,bool lead,float phase,float contact,float extension,Vector3 guard){
                float sign=lead?1:-1;
                float drive=Ramp(.015f,contact,phase);
                float sweep=Mathf.Sin(Mathf.PI*drive);
                var cover=new Vector3(.184f,.074f,-sign*.032f);
                var hit=new Vector3(.48f,action==5?-.14f:action==6?.114f:.009f,-.104f*sign);
                switch(identity){
                    case 49:
                        cover=new Vector3(.145f,-.164f,-sign*.02f);
                        hit=action==5?new Vector3(.308f,-.06f,sign*(.162f-.26f*drive)):new Vector3(.52f,.033f,-sign*.108f);
                        break;
                    case 50:
                        cover=new Vector3(.176f,.133f,-sign*.052f);
                        hit=new Vector3(.511f,.098f,-sign*(lead?.061f:.154f));break;
                    case 51:
                        if(action!=6)return new Vector3(lead?.5f:.466f,action==7?-.184f:-.078f,-sign*.035f);
                        hit=new Vector3(.28f,.034f,.173f-.21f*sweep);
                        cover=new Vector3(.362f,-.111f,.069f);break;
                    case 52:
                        if(action==5)return new Vector3(.46f-.278f*drive,lead?-.093f:-.166f,sign*(.033f+.067f*drive));
                        if(action==7)return new Vector3(lead?.242f:.394f,lead?-.205f:-.116f,-.17f);
                        hit=new Vector3(.45f,lead?-.087f:.002f,-sign*.052f);cover=guard;break;
                    case 53:
                        hit=new Vector3(.52f,action==6?-.061f:.028f,-sign*.09f);
                        cover=new Vector3(.064f,-.241f,.021f*sign);break;
                    case 54:
                        if(action==7)return new Vector3(.356f,-.321f,.058f*sign);
                        if(action==6)return new Vector3(.408f,lead?-.068f:-.131f,sign*.018f);
                        if(action==5)return new Vector3(.443f-.205f*drive,-.113f-.132f*drive,sign*.057f);
                        hit=new Vector3(.43f,-.094f,-.035f*sign);cover=guard;break;
                    case 55:
                        hit=new Vector3(action==4?.346f:.49f,.11f-.14f*sweep,-sign*.126f+sign*.225f*sweep);
                        cover=new Vector3(-.035f,-.232f,.146f*sign);break;
                    case 56:
                        hit=new Vector3(.508f,lead?.049f:-.077f,-sign*.101f);
                        cover=new Vector3(.135f,-.105f,.027f*sign);break;
                    case 57:
                        if(action==5||action==7)return new Vector3(.358f,action==5?.052f:-.184f,sign*.027f);
                        hit=new Vector3(.477f,.087f,-sign*.148f);cover=guard;break;
                    case 58:
                        hit=action==5?new Vector3(.361f+.057f*sweep,.034f,.166f-.305f*sweep):
                            new Vector3(action==7?.538f:.51f,.066f,lead?-.064f:.175f);
                        cover=new Vector3(.174f,.103f,-sign*.077f);break;
                    case 59:
                        if(action==7)return new Vector3(.39f,-.266f,sign*.039f);
                        if(action==5)return new Vector3(.428f-.213f*drive,-.019f-.183f*drive,.085f*sign);
                        hit=new Vector3(.47f,-.115f,-sign*.083f);cover=guard;break;
                    case 60:
                        hit=action==6?new Vector3(.324f,.112f,.162f-.281f*sweep):
                            new Vector3(action==4?.382f:.494f,.08f,-sign*.084f);
                        cover=new Vector3(.195f,.116f,-sign*.053f);break;
                }
                return Vector3.Lerp(cover,hit,extension);
            }
            partial void CommandLeg(FighterView owner,int side,Vector3 origin,float sign,ref Vector3 hinge,
                ref Vector3 target,ref Quaternion facingFoot);
            partial void CommandHand(FighterView owner,int side,Vector3 shoulder,float reachLimit,ref Vector3 reach);
            void PlaceLeg(FighterView owner,int side,Vector3 pelvis,Quaternion facing,float drop){
                int thigh=leg[side],boot=thigh+2;
                float sign=side==0?-1:1;
                var center=owner.soleCenters[side];
                var hinge=owner.hingeKnee[side]+owner.support[side].knee;
                var ankle=owner.hingeAnkle[side]+owner.support[side].ankle;
                if(owner.support[side].sweeping){
                    var swing=owner.support[side].sweep;
                    hinge=swing.MultiplyPoint3x4(hinge);ankle=swing.MultiplyPoint3x4(ankle);
                }
                var origin=pelvis+facing*(bind[thigh]-bind[hips]);
                var up=Vector3.up;
                // An advancing rear foot turns in through the passing position.
                var step=Footwork(identity);
                float advance=Ramp(-.142f,.137f,center.x-pelvis.x);
                float toes=sign*Mathf.Lerp(Mathf.Clamp(step.z*.53f,14,30),identity==51?21:identity==56?9:5,advance);
                var offset=new Vector3((2*advance-1)*step.x,0,sign*step.y)*(1-drop)*(1-Ramp(.033f,.273f,center.y+owner.floorY));
                ankle+=offset;hinge+=offset*.59f;center+=offset;
                var axis=Quaternion.AngleAxis(-toes,up)*Vector3.right;
                var facingFoot=Quaternion.FromToRotation(toeLine[side],axis);
                float lift=Ramp(.025f,.19f,center.y+owner.floorY);
                float pitch=Mathf.Clamp((center.x-ankle.x-.048f)*170,-28,21)*lift;
                facingFoot=Quaternion.AngleAxis(pitch,Vector3.forward)*facingFoot;
                var target=new Vector3(ankle.x,center.y+bind[boot].y,ankle.z);
                target=Vector3.Lerp(target,ankle,Mathf.Max(lift,drop));
                // A shorter model cannot take a borrowed one-metre split.
                // Narrow the footprint around the original centre without making
                // the feet follow the breathing motion of the pelvis.
                float planted=(1-lift)*(1-drop);
                float chain=legLength[side]+shinLength[side];
                float span=Mathf.Clamp(chain*.364f+step.x*.46f,.222f,.37f);
                float track=identity==51?.257f:Mathf.Clamp(Mathf.Abs(bind[thigh].x)*.59f+.079f+step.y*.59f,.119f,.204f);
                float width=Ramp(.09f,.31f,Mathf.Abs(target.x))*planted;
                target.x=Mathf.Lerp(target.x,Mathf.Sign(target.x)*span,width*.77f);
                target.z=Mathf.Lerp(target.z,sign*track,planted*.73f);
                target.y=Mathf.Lerp(target.y,bind[boot].y,planted*Ramp(.055f,0,Mathf.Abs(center.y)));
                // The arena step planner has already set the track and span.
                // Recentring a planted boot around a moving pelvis here would
                // erase most of the step and slide both feet along the floor.
                float lockFoot=owner.support[side].planted*(1-drop);
                if(lockFoot>0){
                    var plan=owner.steps.Foot(side);
                    var anchor=plan.target+up*bind[boot].y;
                    target=Vector3.Lerp(target,anchor,lockFoot);
                    float turnout=side==0?Mathf.Clamp(step.z*.53f,14,30):identity==51?16:6;
                    var toe=Quaternion.AngleAxis(-sign*turnout,up)*Vector3.right;
                    // Laced boots roll through the toe on lift. Do not flex a planted sole.
                    float toeBend=identity>=61&&identity<=100?Ramp(.004f,.056f,plan.target.y)*3.6f:0;
                    var flat=Quaternion.AngleAxis(plan.roll-toeBend,Vector3.Cross(toe,up))*Quaternion.FromToRotation(toeLine[side],toe);
                    facingFoot=Quaternion.Slerp(facingFoot,flat,lockFoot);
                }
                // The imported kick may lift the opposite leg from our authored
                // strike. Pivot on the support foot, never add a second kick.
                float plant=Ramp(.002f,.34f,driveLeg)*(1-drop);
                bool commanded=owner.currentMove!=null&&owner.clip!=11;
                bool striking=commanded?owner.currentMove.leg==side+1:side==0;
                if(!striking&&plant>0){
                    var anchor=new Vector3(pelvis.x-.082f,bind[boot].y,pelvis.z+sign*.097f);
                    if(owner.steps.weight>0)anchor=Vector3.Lerp(anchor,owner.steps.Foot(side).target+up*bind[boot].y,owner.steps.weight);
                    target=Vector3.Lerp(target,anchor,plant);
                    hinge=Vector3.Lerp(hinge,(origin+anchor)*.5f+new Vector3(.155f,0,sign*.048f),plant);
                    var flat=Quaternion.FromToRotation(toeLine[side],Quaternion.AngleAxis(-23*sign,up)*Vector3.right);
                    facingFoot=Quaternion.Slerp(facingFoot,flat,plant);
                }
                // Legs remain connected in crouches, during a step and on the ground.
                hinge=Vector3.Lerp(hinge,(origin+target)*.5f,.14f);
                if(!commanded&&side==0&&driveLeg>0){
                    var knee=origin+new Vector3(.331f,driveHeight,-.014f);
                    var foot=knee+(identity==50||identity==60?new Vector3(-.22f,-.35f,0):new Vector3(.401f,.101f,0));
                    if(owner.filmOpponent!=null&&owner.filmStrike!=null){
                        bool folded=identity==50||identity==60;
                        // Chamber before extending. Withdraw the heel first
                        // on the return instead of reversing the entire kick.
                        var a=owner.filmStrike;
                        float open=Ramp(a.hit*.58f,a.hit-.36f,owner.linkAge)*
                            Ramp(a.hit+Mathf.Min(10,(a.total-a.hit)*.73f),a.hit+1,owner.linkAge);
                        knee+=new Vector3(.024f,.037f,-.073f)*(1-open);
                        if(folded){
                            knee+=Vector3.ClampMagnitude(owner.insideMark-knee-Vector3.right*.078f,.109f)*owner.insideWeight;
                            foot=knee+new Vector3(-.237f,-.302f,0);
                        }else{
                            var destination=Vector3.Lerp(foot,owner.insideMark-Vector3.right*.13f,owner.insideWeight);
                            var extension=Vector3.ClampMagnitude(destination-origin,.98f*chain);
                            foot=Vector3.Lerp(knee+new Vector3(-.157f,-.328f,-.041f),origin+extension,open);
                        }
                    }
                    hinge=Vector3.Lerp(hinge,knee,driveLeg);
                    target=Vector3.Lerp(target,foot,driveLeg);
                    facingFoot=Quaternion.Slerp(facingFoot,Quaternion.AngleAxis(identity==50||identity==60?-54:9,Vector3.forward)*Quaternion.Euler(0,-90,0),driveLeg);
                }
                float natural=owner.clip==3||owner.clip==11?0:owner.standing*(1-driveLeg)*(1-drop);
                if(natural>0){
                    var walk=owner.FootMark(side,bind[boot].y,out float roll);
                    target=Vector3.Lerp(target,walk,natural);
                    float turnout=sign*Mathf.Lerp(side==0?10+owner.balance.blade*.41f:6,5,owner.travelling);
                    var toe=Quaternion.AngleAxis(-turnout,Vector3.up)*Vector3.right;
                    var flat=Quaternion.AngleAxis(roll,Vector3.Cross(toe,up))*Quaternion.FromToRotation(toeLine[side],toe);
                    facingFoot=Quaternion.Slerp(facingFoot,flat,natural);
                    axis=Vector3.Slerp(axis,toe,natural);
                    planted=Mathf.Lerp(planted,1-Ramp(.006f,.076f,walk.y-bind[boot].y),natural);
                }
                if(commanded)CommandLeg(owner,side,origin,sign,ref hinge,ref target,ref facingFoot);
                if(side==1&&owner.pullingLeg&&owner.defensiveLean>.001f&&!commanded&&owner.clip!=11){
                    float pull=owner.defensiveLean*(1-drop);
                    var raised=new Vector3(origin.x+.036f,bind[boot].y+.187f,origin.z+sign*.042f);
                    target=Vector3.Lerp(target,raised,pull);
                    hinge+=Vector3.right*(.108f*pull);
                    facingFoot=Quaternion.AngleAxis(-18*pull,Vector3.forward)*facingFoot;
                    planted*=1-pull;natural*=1-pull;
                }
                // A rear foot under a driving wrestler rolls over its ball.
                // Rotate around that floor point before solving the knee.
                if(identity==51&&owner.clip!=11){
                    // One pivot for both the deep guard and a palm drive.
                    // Account for existing step roll before lifting the heel.
                    float compression=Ramp(.95f,.71f,(origin-target).magnitude/chain);
                    float press=commanded&&!owner.currentMove.lower?owner.moveLoad:0;
                    float heightError=Mathf.Abs(target.y-bind[boot].y);
                    if(owner.filmOpponent==null){
                        // A loaded foot may already be above its bind height
                        // from the toe pivot. Measure distance to the arena
                        // floor and include the knee's forward travel.
                        heightError=Mathf.Min(heightError,Mathf.Abs(target.y+owner.floorY-bind[boot].y));
                        float shinTilt=Vector3.Dot(hinge-target,(facingFoot*toeLine[side]));
                        compression=Mathf.Max(compression,Ramp(.105f,.285f,shinTilt));
                    }
                    float support=planted*(1-driveLeg)*Ramp(.064f,.009f,heightError);
                    RollRikishiFoot(side,origin,toeLine[side],bind[boot].y,
                        support,compression,press,ref target,ref facingFoot);
                }
                // Resolve each model's femur and tibia about the planted ankle.
                // The captured knee is a pole hint, not a replacement leg length.
                var line=target-origin;
                float length=line.magnitude;
                // A donor's boot can outrun this model's reach by 13 cm.
                // Ease into maximum extension while airborne, retaining the
                // direction of the kick and the stance foot's ground anchor.
                float free=length-chain*.937f;
                if(free>0&&chain>.01f){
                    float swing=Ramp(.047f,.168f,target.y-bind[boot].y)*(1-natural)*(1-drop);
                    float limit=chain*(.995f-.058f*Mathf.Exp(-free/(.058f*chain)));
                    var shortened=line*(Mathf.Lerp(length,limit,swing)/length);
                    target=origin+shortened;
                    line=shortened;
                    length=line.magnitude;
                }
                if(length>.08f){
                    var axisLeg=line/length;
                    float femur=legLength[side],shin=shinLength[side];
                    float share=femur/(femur+shin);
                    float a=Mathf.Clamp((length*length+femur*femur-shin*shin)/(2*length),.12f*length,.88f*length);
                    float reach=Ramp(.94f,1.035f,length/(femur+shin));
                    a=Mathf.Lerp(a,share*length,reach);
                    float height=Mathf.Lerp(Mathf.Sqrt(Mathf.Max(0,femur*femur-a*a)),.032f,reach);
                    var pole=Vector3.ProjectOnPlane(hinge-origin,axisLeg);
                    if(identity==51){
                        // Open the knees over the feet in a deep two-foot
                        // stance. Keep both plantar contact points fixed.
                        float loaded=Ramp(.92f,.72f,length/chain)*planted*(1-driveLeg);
                        axis=Vector3.Slerp(axis,new Vector3(.767f,0,sign*.642f),loaded);
                    }
                    var axisHint=Vector3.ProjectOnPlane(axis,axisLeg);
                    // The patella tracks the second toe on a loaded leg.
                    var bend=Vector3.Lerp((pole+axisHint*.079f).normalized,axisHint.normalized,
                        planted*.88f*(striking?1-driveLeg:1)).normalized;
                    float strength=(1-drop)*(striking&&!commanded?.981f-.701f*driveLeg:.981f);
                    if(natural>0){
                        float d=Mathf.Clamp(owner.WalkingReach(length,chain),Mathf.Abs(femur-shin)+.002f,chain-.001f);
                        float project=(d*d+femur*femur-shin*shin)/(2*d);
                        a=Mathf.Lerp(a,project+share*(length-d)*owner.travelling,natural);
                        height=Mathf.Lerp(height,Mathf.Sqrt(Mathf.Max(.0001f,femur*femur-project*project)),natural);
                        bend=Vector3.Slerp(bend,axisHint.normalized,natural);
                        strength=Mathf.Lerp(strength,1,natural);
                    }
                    if(bend.sqrMagnitude>.1f)
                        hinge=Vector3.Lerp(hinge,origin+axisLeg*a+bend*height,strength);
                }
                var sole=Quaternion.Slerp(facingFoot,facing,drop);
                var tracking=Quaternion.LookRotation(-axis,Vector3.up);
                // Distribute the rotation through the thigh. Carrying the full
                // chest turn into the ankle corkscrewed loose trousers.
                transform[thigh]=Link(thigh,origin,hinge,Quaternion.Slerp(facing,tracking,.48f*planted));
                // On a loaded Sumo stance reduce the shin/foot twist differential
                // as the knee folds, without changing the sole transform.
                float shinTurn=.79f*planted;
                if(identity==51)shinTurn+=.165f*planted*Ramp(.90f,.49f,length/chain);
                transform[thigh+1]=Link(thigh+1,hinge,target,Quaternion.Slerp(facing,sole,shinTurn));
                transform[boot]=transform[boot+1]=Place(bind[boot],target,sole);
                kneeAngle[side]=Vector3.Angle(hinge-origin,target-hinge);
                footYaw[side]=Vector3.SignedAngle(Vector3.right,Vector3.ProjectOnPlane(sole*toeLine[side],up),up);
                legReach[side]=length/chain;
            }
            void PlaceArm(FighterView v,int side,Quaternion q,float drop,float dt){
                int top=arm[side],hand=top+2;
                float sign=side==0?-1:1;
                var shoulder=transform[chest].MultiplyPoint3x4(bind[top]);
                float upper=(bind[top+1]-bind[top]).magnitude,lower=(bind[hand]-bind[top+1]).magnitude;
                bool lead=side==1;
                // Losing a weapon releases both hands on a two-handed grip.
                // Keep the shield's straps and socket on the off arm.
                // In a resting inspection there is no longer a handle to
                // constrain the wrist. Lower both hands before the elbow solve.
                // Leave move previews and live combat on their authored arcs.
                bool atRest=v.gearHidden&&(v.clip==0||v.clip==14)&&v.currentMove==null;
                bool bare=atRest||v.fighter.unarmed||v.lostWeapon&&!(lead&&v.gear.HasShield);
                var reach=Guard(identity,lead,v.stanceTime*(identity==55?3.65f:1.62f+.07f*(identity-49))+.73f*side);
                // A command already owns both hands, including the checking
                // arm. A second generic extension in the donor's timing can
                // make that arm punch on the way to a grip or a foot check.
                bool routed=bare&&v.currentMove!=null&&v.currentMove.impact!=ImpactKind.Disarm&&v.clip!=11;
                if(!routed&&(v.clip>=4&&v.clip<=8||v.clip==12||v.clip==13)){
                    int hit=v.clip==7?v.fighter.distance.hit:v.clip>=4&&v.clip<=6?v.fighter.normals.Get("asd"[v.clip-4]).hit:0;
                    float contact=hit>0?Mathf.Clamp((float)hit/v.Ticks(v.clip),.19f,.73f):.42f;
                    float t=v.lastPhase;
                    float pulse=Ramp(.04f,contact,t)*Ramp(Mathf.Min(.97f,contact+.45f),contact+.03f,t);
                    bool active=v.clip==4||v.clip==7?lead:!lead;
                    float extension=active?1:0;
                    if(v.clip==8||v.clip>=12){
                        float pass=Ramp(.38f,.59f,t);
                        extension=lead?1-pass:pass;
                        pulse=Mathf.Max(pulse,.87f*Ramp(.44f,.65f,t)*Ramp(.94f,.685f,t));
                    }
                    if(bare)reach=Vector3.Lerp(reach,Strike(v.clip,lead,t,contact,extension,reach),pulse);
                }else if(!routed&&v.clip==2)reach=new Vector3(.18f,.172f,-.105f*sign);
                if(driveLeg>.001f){
                    bool knee=identity==50||identity==60;
                    // Balance against the kick, or keep both gloves protecting the head.
                    var cover=knee?new Vector3(lead?.212f:.173f,.129f,-sign*.041f):
                        new Vector3(lead?.189f:-.068f,lead?.027f:-.222f,sign*.079f);
                    reach=Vector3.Lerp(reach,cover,driveLeg);
                }
                if(v.dynamicPose&&bare){
                    // Empty hands have no prop socket. Feed the same capture into
                    // their IK target, keeping the authored fist at full extension.
                    var residual=lead?v.take.guard:v.take.weapon;
                    float spare=Ramp(.52f,.25f,reach.magnitude);
                    reach+=Vector3.ClampMagnitude(residual,.056f)*spare;
                    reach+=new Vector3(lead?.087f:-.018f,.049f*Mathf.Sign(v.filmFeint),.016f*sign)*Mathf.Abs(v.filmFeint)*spare;
                    if(v.filmOpponent!=null&&(!routed||v.filmStrike==null))
                        reach=Vector3.Lerp(v.EmptyHand(reach,shoulder,lead),reach,driveLeg);
                    if(identity==55){
                        float sideBeat=(lead?1:-1)*Mathf.Sin(v.GuardClock);
                        reach+=v.standing*new Vector3(.036f*sideBeat,.088f*sideBeat,.025f*Mathf.Cos(v.GuardClock));
                    }
                }
                if(v.currentMove!=null&&bare&&v.clip!=11)CommandHand(v,side,shoulder,upper+lower-.005f,ref reach);
                if(bare&&v.defensiveLean>.001f&&!routed){
                    var post=v.checkingHands?new Vector3(lead?.36f:.301f,-.071f,-sign*.052f):
                        new Vector3(lead?.189f:.124f,.115f,-sign*.086f);
                    reach=Vector3.Lerp(reach,post,v.defensiveLean);
                }
                if(atRest)reach=new Vector3(.152f,-.79f*(upper+lower),.105f*sign);
                reach=Vector3.Lerp(reach,q*new Vector3(.143f*sign,-.365f,-.14f),drop);
                if(!warm||dt>.28f)wrist[side]=reach;
                else wrist[side]=Vector3.Lerp(wrist[side],reach,1-Mathf.Exp(-dt*46));
                var span=wrist[side];
                float length=Mathf.Clamp(span.magnitude,Mathf.Abs(upper-lower)+.005f,upper+lower-.005f);
                bool armed=!bare;
                var socket=lead?readyOff:readyMain;
                Vector3 center=socket.GetColumn(3);
                if(armed&&!v.lostWeapon)center=PoleGrip(v,lead,shoulder,upper+lower+.033f,dt,ref socket,center);
                if(armed&&!v.lostWeapon&&v.gear.RifleActive){
                    var step=Footwork(identity);
                    float forward=Mathf.Clamp(.259f+step.x*.97f+step.y*.54f,.21f,.332f);
                    center=carriedRifle.MultiplyPoint3x4(lead?
                        new Vector3(.009f,identity<=70?.055f:identity==86?.076f:.066f,-forward):new Vector3(-.006f,.003f,.006f));
                }
                var handle=contacts[side]=armed?v.gear.Contact(side,center):default;
                bool shaft=handle.active;
                var pivotOffset=holdPoint[side];
                if(shaft){
                    center=handle.center;
                    // Open the channel in the palm for a thicker grip. Preserve
                    // the asymmetry measured from this actual scan.
                    pivotOffset+=Quaternion.Inverse(handFrame[side])*new Vector3(-sign*(handle.radius-.018f)*.52f,-(handle.radius-.018f)*.82f,0);
                }
                if(armed&&!shaft&&lead){
                    // A non-gripping hand follows its own elbow instead of folding
                    // back into a chest when the donor brings a shield in close.
                    var relative=center-shoulder;
                    float min=Mathf.Clamp(.49f*(upper+lower),.222f,.318f);
                    relative.x=Mathf.Max(relative.x,min*.83f);
                    center=shoulder+relative.normalized*Mathf.Clamp(relative.magnitude,min,upper+lower+.022f);
                    center=v.gear.ReserveHand(center,shoulder);
                }
                Vector3 target=shoulder+span.normalized*length;
                if(armed)target=center-(center-shoulder).normalized*pivotOffset.magnitude;
                float crowded=0;
                if(!armed&&drop<.99f){
                    // Apply after the wrist's motion filter. Otherwise a fast
                    // entry can carry last frame's extension past the torso.
                    crowded=v.CheckPalm(ref target,shoulder,sign,drop);
                    // A chambered wrist is expressed relative to its shoulder.
                    // Turning the chest can put that shoulder behind the ribs.
                    // Route the wrist around the dressed rib cage, before
                    // solving the elbow. Keep outstretched blows untouched.
                    var basePoint=transform[hips].MultiplyPoint3x4(bind[hips]);
                    var collar=transform[chest].MultiplyPoint3x4(bind[neck]);
                    var trunk=collar-basePoint;
                    float level=Mathf.Clamp01(Vector3.Dot(target-basePoint,trunk)/Mathf.Max(.01f,trunk.sqrMagnitude));
                    var middle=basePoint+trunk*level;
                    float depth=identity==51?.305f:.214f;
                    float width=Mathf.Clamp(Vector3.Distance(bind[arm[0]],bind[arm[1]])*.52f+.056f,.222f,.357f);
                    float lateral=(target.z-middle.z)/width;
                    float lift=Mathf.Max(0,target.y-collar.y)/.155f;
                    float front=depth*Mathf.Sqrt(Mathf.Max(0,1-lateral*lateral-lift*lift));
                    float coverage=Ramp(.004f,.052f,front)*Ramp(-.16f,.035f,target.y-basePoint.y);
                    target.x+=Mathf.Max(0,middle.x+front-target.x)*coverage*(1-drop);
                    target=shoulder+Vector3.ClampMagnitude(target-shoulder,upper+lower-.005f);
                }
                var elbow=shoulder;
                var bendAxis=knuckleLine[side];
                var palmAlign=handFrame[side];
                var lowerQ=q;var palm=q;
                float roll=handRoll[side];
                float press=bare?v.PressHand(v.currentMove,lead)*(1-drop):0;
                float grip=bare?v.TieHand(v.currentMove,lead)*(1-drop):0;
                float purchase=bare&&v.grasping?v.pair.reach*(1-drop):0;
                if(v.pair.trip&&!lead)purchase=0;
                var restShoulder=shoulder;
                SleeveFit fit=default;
                bool sleeveContact=purchase>0;
                if(sleeveContact){
                    fit=v.SleeveAnchor(side);
                    // Fade an impossible reach into a missed entry. The arm
                    // length bound still holds if the partner steps away.
                    float reachLimit=upper+lower+pivotOffset.magnitude;
                    purchase*=1-Ramp(reachLimit+.035f,reachLimit+.18f,(fit.anchor-shoulder).magnitude);
                    var travel=fit.ShoulderTravel(shoulder,reachLimit,purchase);
                    shoulder+=travel;
                    target+=travel;
                    grip=Mathf.Max(grip,purchase);
                }
                Vector3 freeTarget=target;
                // Solve wrist and elbow together. Rolling the palm around a shaft
                // also translates the wrist. Iterate that offset in the current pose.
                for(int iteration=0;iteration<(armed?10:purchase>0?6:1);iteration++){
                    if(iteration>0&&armed)target=Vector3.Lerp(target,center-palm*pivotOffset,.78f);
                    if(iteration>0&&purchase>0){
                        target=fit.Reach(shoulder,freeTarget,palm*pivotOffset,upper+lower-.005f,purchase,elbow-target);
                    }
                    span=target-shoulder;
                    length=Mathf.Max(.018f,span.magnitude);
                    var dir=span.normalized;
                    float along=Mathf.Clamp((upper*upper-lower*lower+length*length)/(2*length),-.7f*upper,upper);
                    float bend=Mathf.Sqrt(Mathf.Max(0,upper*upper-along*along));
                    if(armed){
                        float extend=Ramp(.908f,1.004f,length/(upper+lower));
                        along=Mathf.Lerp(along,length*upper/(upper+lower),extend);
                        bend=Mathf.Lerp(bend,.029f,extend);
                    }
                    float outside=(identity==51?1.15f:.54f)+.44f*crowded;
                    var pole=Vector3.ProjectOnPlane(new Vector3(-.31f-.35f*crowded,-1,outside*sign),dir).normalized;
                    if((v.filmOpponent!=null||bare&&v.currentMove!=null)&&v.dynamicPose&&(bare||!v.gear.RifleActive)&&pole.sqrMagnitude>.1f)
                        pole=BendDirection(pole,dir,(lead?v.take.offElbow:v.take.elbow)*(.71f*(1-drop)));
                    if(identity==51&&bare&&v.currentMove!=null&&bend>.006f){
                        // Roll the elbow out on a committed drive. Keep both
                        // bone lengths fixed and the wrist on its contact.
                        var flank=Vector3.ProjectOnPlane(new Vector3(-.18f,-.27f,sign),dir);
                        if(flank.sqrMagnitude>.03f)
                            pole=Vector3.Slerp(pole,flank.normalized,.8f*v.moveLoad*(1-drop));
                    }
                    if(v.pair.Active&&bare&&bend>.005f){
                        var rise=Vector3.ProjectOnPlane(Vector3.up*v.pairElbow,dir);
                        pole=(pole+rise/Mathf.Max(.09f,bend)).normalized;
                        if(purchase>0&&iteration>0)pole=fit.Swivel(pole,dir,shoulder+dir*along,bend,target,purchase);
                    }
                    if(shaft&&bend>.005f){
                        // Swivel around the shoulder-wrist axis, preserving bone
                        // lengths. Move out of the butt's path before flexing the wrist.
                        pole=ElbowClearance(pole,dir,bend,shoulder+dir*along,handle);
                    }
                    elbow=shoulder+dir*along+pole*bend;
                    var fore=(target-elbow).normalized;
                    // Carry the neutral fist from a horizontal arm to this forearm,
                    // then add pronation. Shortest-arc bone rotation alone lets the
                    // pinky replace the thumb whenever a sleeve points behind us.
                    var carry=Quaternion.FromToRotation(Vector3.right,fore);
                    var thumb=carry*Vector3.up;
                    var natural=Quaternion.LookRotation(-thumb,Vector3.Cross(-thumb,sign*fore));
                    float pronation=identity==51?22:identity==58||identity==60||identity==56?47:lead?29:24;
                    pronation=Mathf.Lerp(pronation,73,press);
                    pronation=Mathf.Lerp(pronation,lead?8:33,grip);
                    float angle=-sign*pronation;
                    if(shaft){
                        var handAxis=handle.axis;
                        var axis=Vector3.ProjectOnPlane(handAxis,fore);
                        if(axis.sqrMagnitude>.001f){
                            float turn=Vector3.SignedAngle(thumb,axis,fore);
                            // Swords and knives always leave at the index finger.
                            // Long staves and rifle fore-ends also allow an underhand grip.
                            bool either=lead&&v.gear.RifleActive||identity==32||identity==104||identity==110||identity==7||identity==10||identity==24||identity==42||
                                lead&&v.gear.HasShield||v.fighter.Rig==11;
                            float prev=warm&&dt<.28f?handRoll[side]:angle;
                            float desired=either?prev+Mathf.Repeat(turn-prev+90,180)-90:prev+Mathf.DeltaAngle(prev,turn);
                            desired=-sign*Mathf.Clamp(-sign*desired,-68,95);
                            angle=Mathf.Lerp(angle,desired,Ramp(.08f,.48f,axis.magnitude));
                        }
                    }
                    roll=!warm||dt>.28f?angle:Mathf.MoveTowards(handRoll[side],angle,dt*560);
                    lowerQ=Quaternion.AngleAxis(roll,fore)*natural;
                    palm=lowerQ*palmAlign;
                    if(press>0){
                        // Extend the heel of the palm without breaking the
                        // forearm-to-wrist angle or rotating a weapon socket.
                        palm=Quaternion.AngleAxis(8*press,Vector3.Cross(fore,thumb))*palm;
                    }
                    if(shaft){
                        var knuckles=palm*bendAxis;
                        var axis=Vector3.Dot(knuckles,handle.axis)<0?-handle.axis:handle.axis;
                        var trim=Quaternion.RotateTowards(Quaternion.identity,Quaternion.FromToRotation(knuckles,axis),8.2f);
                        palm=trim*palm;
                    }
                }
                // Release the fingers instead of closing on empty air when the partner escapes.
                ref var last=ref heldSleeves[side];
                if(!sleeveContact||shaft||purchase<.999f||!warm||dt>.06f)last=default;
                if(sleeveContact&&!shaft){
                    var correction=fit.Seat(shoulder,ref elbow,ref target,palm*pivotOffset);
                    var handTurn=fit.FollowSleeve(shoulder,ref elbow,ref target,correction*(palm*pivotOffset),purchase,out var armTurn);
                    if(last.partner!=null&&last.partner==v.pairedTarget&&dt>=0)
                        fit.CarryPurchase(ref shoulder,restShoulder,last.anchor,last.wrist,last.elbow,last.pad,correction*(palm*pivotOffset),
                            ref elbow,ref target,ref armTurn,ref handTurn);
                    lowerQ=armTurn*correction*lowerQ;
                    palm=handTurn*correction*palm;
                    float held=fit.Purchase(target+palm*pivotOffset);
                    if(purchase>0)grip*=held;
                    last=purchase>=.999f&&held>=.5f?new HeldSleeve{
                        partner=v.pairedTarget,anchor=fit.anchor,elbow=elbow,wrist=target,pad=palm*pivotOffset}:default;
                }
                // Keep the gripping hand and the rigid prop coincident, even
                // through the short interval when the shaft aligns with the arm.
                if(shaft){
                    // On a fast cut the grip can move by several centimetres
                    // during the last iteration. Carry the elbow with the
                    // shifted wrist, then spend any remaining reach error along
                    // the forearm rather than shearing the wrist off the hilt.
                    Vector3 seated=center-palm*pivotOffset;
                    var along=(target-elbow).normalized;
                    var rail=seated-shoulder;
                    float projection=Vector3.Dot(rail,along);
                    var sideGap=rail-along*projection;
                    float apex=Mathf.Sqrt(Mathf.Max(0,upper*upper-sideGap.sqrMagnitude));
                    float before=Vector3.Distance(target,elbow);
                    float desired=projection+(before<projection?-apex:apex);
                    float correction=Mathf.Clamp(desired-before,-.013f,.013f)*Ramp(.03f,0,(seated-target).magnitude);
                    elbow=seated-along*(before+correction);
                    target=seated;
                }
                if(lead&&shaft&&v.gear.BracedBoard){
                    v.gear.FitBand(center,target,elbow);
                    handle=contacts[side]=v.gear.BoardContact();
                }
                var measured=(target-elbow).normalized;
                wristBend[side]=Vector3.Angle(measured,palm*(Quaternion.Inverse(palmAlign)*(sign*Vector3.right)));
                gripMiss[side]=shaft?Vector3.Distance(target+palm*pivotOffset,center):0;
                armReach[side]=(target-shoulder).magnitude/(upper+lower);
                handRoll[side]=roll;
                transform[top]=Link(top,shoulder,elbow,q);
                transform[top+1]=Link(top+1,elbow,target,lowerQ);
                transform[hand]=Place(bind[hand],target,palm);
                if(shaft)SetPalmFrame(side,handle,palm,target);
                bool fist=armed||identity==53||identity==50||identity==58||identity==60||identity==56||identity==49&&!lead&&v.clip==6;
                float closing=fist?1:0;
                if(armed&&lead&&identity>=61&&identity<=100&&!v.gear.RifleActive)closing=identity==70||identity==65?.34f:.64f;
                if(!armed&&((identity==52||identity==54||identity==59)&&(v.clip==4||v.clip==5||v.clip==7)))
                    closing=Ramp(.04f,.31f,v.lastPhase)*Ramp(.96f,.57f,v.lastPhase)*.76f;
                if(!armed&&v.clip==6&&identity==57&&!lead)
                    closing=Ramp(.02f,.25f,v.lastPhase)*Ramp(.9f,.6f,v.lastPhase);
                if(armed&&!lead)closing*=1-v.gear.OpenGrip;
                if(bare&&v.lostWeapon)closing=v.currentMove!=null&&!v.currentMove.lower?
                    Ramp(.015f,.28f,v.lastPhase)*Ramp(.96f,.61f,v.lastPhase):.16f;
                if(bare&&v.currentMove?.impact==ImpactKind.Disarm)
                    closing=.08f+.71f*Ramp(lead?.7f:.8f,1.04f,v.moveTime)*Ramp(1.5f,1.17f,v.moveTime);
                if(bare&&identity!=50){
                    if(press>0)closing*=1-press;
                    if(v.currentMove!=null&&v.HandTie(v.currentMove))
                        closing=Mathf.Lerp(closing,.055f+.73f*grip,v.moveLoad);
                }
                if(atRest)closing=.14f;
                closure[side]=!warm||dt>.28f?closing:Mathf.Lerp(closure[side],closing,1-Mathf.Exp(-dt*36));
                for(int finger=hand+1;finger+2<fingerEnd[side];finger+=3){
                    var parent=transform[hand];
                    for(int k=0;k<3;k++){
                        int j=finger+k;
                        var pivot=parent.MultiplyPoint3x4(bind[j]);
                        bool thumbJoint=names[j].Contains("Thumb");
                        int digit=(finger-hand-1)/3;
                        float curl=Mathf.Lerp((lead?9:14)+4*k+digit, (k==0?(shaft?64:76):k==1?88:56)+digit*1.3f,closure[side]);
                        if(thumbJoint)curl=Mathf.Lerp(5,k==0?36:k==1?25:22,closure[side]);
                        if(press>0&&identity!=50){
                            // The fingers open before the heel makes contact.
                            // Keep a small individual curl in the distal joints.
                            float open=thumbJoint?7:k==0?-13+digit*2:k==1?3+digit:6;
                            curl=Mathf.Lerp(curl,open,press);
                        }
                        if(shaft&&!thumbJoint){
                            // Short digits turn earlier. The axis of each actual
                            // phalanx, including splayed digits, sets the contact.
                            float thickness=handle.radius-.018f;
                            curl-=closure[side]*thickness*(k==0?730:k==1?920:360);
                            if(k<2)curl=FitDigit(handle,j,parent,pivot,sign,curl,k,side);
                        }
                        // The padded glove is sculpted in a fist already.
                        if(identity==50)curl*=.09f;
                        if(armed&&v.gear.RifleActive&&!lead&&names[j].Contains("Index"))curl*=.36f;
                        var rotation=Quaternion.AngleAxis(-sign*curl,parent.MultiplyVector(bendAxis));
                        if(thumbJoint){
                            var pinch=Quaternion.Inverse(palmAlign);
                            var axis=pinch*(k==0?Vector3.left:Vector3.down*sign);
                            rotation=Quaternion.AngleAxis(curl,parent.MultiplyVector(axis));
                            if(k==0)rotation*=Quaternion.AngleAxis(-sign*closure[side]*29,parent.MultiplyVector(bendAxis));
                        }
                        transform[j]=parent=Place(pivot,pivot,rotation)*parent;
                    }
                }
                Drape(side+1,elbow,dt);
            }
            Quaternion lastChest;
            Matrix4x4 lastBody;
            float lastDrop;
            Matrix4x4[] departure;
            bool falling,rising;
            float fallSeconds,lastDescent;
            PairWork releaseTake;
            // Preserve the last actual guard or strike as the initial condition.
            // A borrowed armed defeat clip has a different hip span, limb lengths
            // and hand sockets. Replaying its coordinates tore the monk's cuffs
            // and pulled one ankle high into his tunic on the final frame.
            void SettleFall(FighterView view,float dt,bool overlap){
                if(!falling){
                    if(departure==null)departure=new Matrix4x4[transform.Length];
                    Array.Copy(transform,departure,transform.Length);
                    fallSeconds=0;falling=true;rising=false;lastDescent=0;
                    releaseTake=view.grasping?default:view.pair;
                }
                // The borrowed clip can finish in forty simulation ticks.
                // Let the shoulder roll and the cloth settle into the hold.
                float seconds=view.Ticks(11)/60f;
                if(view.lastPhase<1)fallSeconds=seconds*view.lastPhase;
                else fallSeconds=Mathf.Max(seconds,fallSeconds+Mathf.Max(0,dt));
                float time=Mathf.Clamp01(fallSeconds/Mathf.Max(.95f,seconds));
                bool thrown=view.fallKind==ImpactKind.Throw;
                bool tripped=view.fallKind==ImpactKind.Sweep;
                // Temporary takedowns are already normalized to their landing.
                // Begin rotation while the defender is still over the support foot.
                if(thrown||tripped)time=Mathf.Clamp01(view.lastPhase/(thrown?.985f:.883f));
                float sit=thrown?Ramp(.13f,.89f,time):tripped?Ramp(.05f,.78f,time):Ramp(.02f,.61f,time);
                float back=thrown?Ramp(.13f,.96f,time):tripped?Ramp(.23f,.94f,time):Ramp(.33f,.86f,time);
                if((thrown||tripped)&&lastDescent>.90f&&time<lastDescent-.001f)rising=true;
                lastDescent=time;
                float rebound=rising?0:.014f*Ramp(.60f,.653f,time)*Ramp(.77f,.653f,time);
                float finish=Ramp(.72f,1,time);
                float depth=identity==51?.289f:identity==52?.187f:identity==56?.176f:.143f;
                float spread=identity==51?.146f:.097f;
                Vector3 Before(int j)=>departure[j].MultiplyPoint3x4(bind[j]);
                Vector3 At(int j)=>transform[j].MultiplyPoint3x4(bind[j]);
                var first=Before(hips);
                var center=Vector3.Lerp(first,new Vector3(-.378f,depth,.02f),sit);
                center.x-=.073f*back;center.y+=rebound;
                var turnIn=Vector3.zero;
                float elbowLift=0;
                if(thrown||tripped)
                    center+=ReleaseTravel(time,thrown,rising,releaseTake,out turnIn,out elbowLift);
                var sideOn=Quaternion.AngleAxis(-90,Vector3.up);
                var recline=Quaternion.AngleAxis(93f*back+9f*Ramp(.12f,.59f,time)*(1-back),Vector3.forward);
                var belt=Quaternion.AngleAxis(46f*sit+41f*back,Vector3.forward);
                var hipFrame=Quaternion.Slerp(departure[hips].rotation,belt*sideOn,Ramp(0,.39f,time));
                var upper=Quaternion.Euler(turnIn.y,turnIn.z,-turnIn.x)*recline*sideOn;
                var baseFrame=Place(bind[hips],center,hipFrame);
                for(int j=0;j<transform.Length;j++)transform[j]=baseFrame;
                var parent=baseFrame;
                void Segment(int j,Quaternion target){
                    if(j<0)return;
                    var frame=Quaternion.Slerp(departure[j].rotation,target,Ramp(0,.35f,time));
                    parent=transform[j]=Place(bind[j],parent.MultiplyPoint3x4(bind[j]),frame);
                }
                Segment(spine,Quaternion.Slerp(belt*sideOn,upper,.52f));
                Segment(spine1,Quaternion.Slerp(belt*sideOn,upper,.81f));
                Segment(chest,upper);
                var torso=parent;
                if(collarL>=0)transform[collarL]=torso;
                if(collarR>=0)transform[collarR]=torso;
                float tuck=18f*Ramp(.13f,.39f,time)*(1-Ramp(.72f,.98f,time));
                Segment(neck,Quaternion.AngleAxis(-tuck,Vector3.forward)*upper);
                Segment(head,Quaternion.AngleAxis(-tuck-7*finish,Vector3.forward)*upper*
                             Quaternion.AngleAxis(11f*finish,Vector3.up));
                for(int s=0;s<2;s++){
                    float sign=s==0?-1:1;
                    int hip=leg[s],foot=hip+2;
                    var start=At(hip);
                    float a=legLength[s],b=shinLength[s];
                    var settle=Ramp(.13f+.065f*s,.88f+.09f*s,time);
                    var flat=Quaternion.AngleAxis((s==0?68:57)*settle,Vector3.forward)*
                            Quaternion.AngleAxis(-sign*(9+17*settle),Vector3.up)*sideOn;
                    var low=Mathf.Lerp(bind[foot].y,.073f,settle);
                    var heel=Before(foot);
                    heel.y=Mathf.Lerp(heel.y,low,Ramp(.01f,.39f,time));
                    heel.z=Mathf.Lerp(heel.z,start.z+sign*spread,settle);
                    // On a lift the trailing foot leaves first and the free
                    // knee folds. On a trip only the hooked ankle is swept.
                    if(thrown&&!rising){
                        float flight=Ramp(.07f+.11f*s,.46f+.09f*s,time)*(1-Ramp(.57f,.95f,time));
                        heel.y+=flight*(s==0?.193f:.094f);heel.z+=sign*.076f*flight;
                    }else if(tripped&&s==0&&!rising){
                        float sweep=Ramp(.02f,.32f,time)*(1-Ramp(.46f,.86f,time));
                        heel.x+=.139f*sweep;heel.y+=.048f*sweep;
                    }
                    float available=Mathf.Sqrt(Mathf.Max(.01f,(a+b)*(a+b)-(start.y-low)*(start.y-low)));
                    float distance=available*(s==0?.97f:.895f);
                    heel.x=Mathf.Lerp(heel.x,start.x+distance,settle);
                    var delta=heel-start;
                    var axis=delta.normalized;
                    var d=Mathf.Clamp(delta.magnitude,.484f*(a+b),.994f*(a+b));
                    heel=start+axis*d;
                    float along=(a*a-b*b+d*d)/(2*d);
                    float height=Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
                    var basis=new Vector3(-axis.y,axis.x,sign*(.12f+settle*(s==0?.28f:.71f)));
                    var early=Vector3.ProjectOnPlane(Before(hip+1)-Before(hip),axis);
                    var bend=Vector3.ProjectOnPlane(basis,axis).normalized;
                    if(early.sqrMagnitude>.00001f)
                        bend=Vector3.Slerp(early.normalized,bend,Ramp(0,.26f,time)).normalized;
                    var knee=start+axis*along+bend*height;
                    var align=Quaternion.Slerp(departure[hip].rotation,hipFrame,Ramp(0,.31f,time));
                    transform[hip]=Link(hip,start,knee,align);
                    transform[hip+1]=Link(hip+1,knee,heel,Quaternion.Slerp(departure[hip+1].rotation,flat,Ramp(0,.33f,time)));
                    transform[foot]=transform[foot+1]=Place(bind[foot],heel,Quaternion.Slerp(departure[foot].rotation,flat,Ramp(0,.43f,time)));
                    legReach[s]=d/(a+b);
                    kneeAngle[s]=Vector3.Angle(knee-start,heel-knee);

                    // Let the hands release the guard at different times. Keep
                    // the elbows lateral, then put the forearms beside the ribs.
                    int top=arm[s],hand=top+2;
                    var shoulder=torso.MultiplyPoint3x4(bind[top]);
                    float release=Ramp(.045f+.051f*s,.76f+.07f*s,time);
                    var humerus=(bind[top+1]-bind[top]).magnitude;
                    var fore=(bind[hand]-bind[top+1]).magnitude;
                    var air=torso.MultiplyVector(new Vector3(sign*.61f,-.78f,-.18f));
                    var outArm=new Vector3(.76f,Mathf.Clamp((.108f-shoulder.y)/humerus,-.46f,.08f),sign*.51f);
                    var armAim=Vector3.Slerp(air.normalized,outArm.normalized,back);
                    var length=Vector3.Slerp((Before(top+1)-Before(top)).normalized,armAim,release);
                    if(elbowLift!=0)length=(length+Vector3.up*(elbowLift/humerus)).normalized;
                    var elbow=shoulder+length*humerus;
                    var open=torso.MultiplyVector(new Vector3(sign*.36f,-.43f,-.79f));
                    var rest=new Vector3(s==0?.83f:.19f,Mathf.Clamp((.077f-elbow.y)/fore,-.4f,.07f),sign*.84f);
                    var foreAim=Vector3.Slerp(open.normalized,rest.normalized,Ramp(.45f,.92f,time));
                    var direction=Vector3.Slerp((Before(hand)-Before(top+1)).normalized,foreAim,release);
                    var wristPoint=elbow+direction*fore;
                    transform[top]=Link(top,shoulder,elbow,departure[top].rotation);
                    transform[top+1]=Link(top+1,elbow,wristPoint,departure[top+1].rotation);
                    var turn=transform[top+1].rotation*Quaternion.Inverse(departure[top+1].rotation);
                    var palm=turn*departure[hand].rotation;
                    transform[hand]=Place(bind[hand],wristPoint,palm);
                    for(int j=hand+1;j<fingerEnd[s];j++){
                        var pivot=transform[hand].MultiplyPoint3x4(bind[j]);
                        var folded=wristPoint+turn*(Before(j)-Before(hand));
                        transform[j]=Place(bind[j],Vector3.Lerp(folded,pivot,release*.68f),
                            Quaternion.Slerp(turn*departure[j].rotation,palm,release*.68f));
                    }
                    wrist[s]=wristPoint-shoulder;
                    armReach[s]=wrist[s].magnitude/(humerus+fore);
                    Drape(s+1,elbow,dt);
                }
                Drape(0,center,dt);StepDrape(view,dt);
                lastChest=torso.rotation;lastBody=baseFrame;lastDrop=back;
                DressMesh(view,baseFrame,overlap);
            }
            public void Update(FighterView v,bool overlap=false){
                float dt=v.skinDelta;
                bool empty=v.fighter.unarmed||v.lostWeapon&&!v.gear.HasShield;
                if(v.clip==11&&empty&&warm){
                    SettleFall(v,dt,overlap);return;
                }
                falling=false;
                float drop=v.clip==11?Ramp(.14f,.65f,v.lastPhase):0;
                var shoulders=(v.Joint(6)+v.Joint(12))*.5f;
                var center=(v.Joint(9)+v.Joint(15))*.5f;
                if(v.dynamicPose){
                    shoulders=v.upper.MultiplyPoint3x4(shoulders);
                    center+=(v.Pelvis(0)+v.Pelvis(1))*.5f;
                }
                var up=Vector3.Slerp(Vector3.up,(shoulders-center).normalized,.37f+.63f*drop).normalized;
                var across=Vector3.ProjectOnPlane((v.Joint(6)-v.Joint(12)).normalized,up);
                var reference=Vector3.ProjectOnPlane(new Vector3(.53f,0,.85f),up).normalized;
                var lateral=Vector3.Slerp(reference,across,.27f+.73f*drop);
                float rotate=identity==51?-21:identity==59||identity==52?18:identity==53||identity==56?-13:identity==55?Mathf.Sin(v.stanceTime*3.65f)*17:0;
                var q=Quaternion.AngleAxis(rotate*(1-drop),up)*Quaternion.LookRotation(Vector3.Cross(lateral,up).normalized,up);
                bool highKick=identity==53||identity==55||identity==56;
                bool kneeStrike=identity==50||identity==60;
                bool lift=(v.clip==5&&(highKick||kneeStrike))||v.clip==7&&(identity==56||identity==50);
                float liftWeight=0;
                if(lift){
                    int hit=v.clip==7?v.fighter.distance.hit:v.fighter.normals.s.hit;
                    float contact=Mathf.Clamp((float)hit/v.Ticks(v.clip),.18f,.7f);
                    liftWeight=Ramp(0,contact*.84f,v.lastPhase)*Ramp(Mathf.Min(.99f,contact+.44f),contact+.03f,v.lastPhase);
                }
                if(v.currentMove!=null)liftWeight=v.currentMove.lower&&v.clip!=11?Mathf.Clamp01(v.moveLoad):0;
                driveLeg=Mathf.Lerp(driveLeg,liftWeight,1-Mathf.Exp(-dt*49));
                driveHeight=identity==56?.314f:identity==55?.154f:identity==53?.124f:.237f;
                float weight=identity==51?.188f:identity==54||identity==59?.151f:identity==49?.104f:
                             identity==50||identity==60?.057f:identity==52?.079f:identity==56?.063f:identity==53?.13f:.096f;
                float sourceHeight=.5f*(v.bindPoints[9].y+v.bindPoints[15].y);
                float modelHeight=.5f*(bind[leg[0]].y+bind[leg[1]].y);
                float correction=Mathf.Clamp(modelHeight-sourceHeight,-.28f,.115f);
                var pelvis=center+up*Mathf.Lerp(correction+.097f-weight,-.045f,drop);
                if(driveLeg>.001f){
                    // Transfer weight onto the ball of the planted foot. Jump
                    // height is already carried by the fighter root.
                    pelvis.y=Mathf.Lerp(pelvis.y,bind[hips].y-.045f,Ramp(.003f,.52f,driveLeg));
                }
                if(empty&&v.clip>=4&&v.clip<=7&&(identity!=51||v.currentMove==null)){
                    int beat=v.clip==7?v.fighter.distance.hit:v.fighter.normals.Get("asd"[v.clip-4]).hit;
                    float contact=Mathf.Clamp((float)beat/v.Ticks(v.clip),.19f,.73f);
                    float hit=Ramp(.04f,contact,v.lastPhase)*Ramp(Mathf.Min(.97f,contact+.45f),contact+.03f,v.lastPhase);
                    float turn=identity==52&&v.clip==7?32:identity==58&&v.clip==5?24:identity==60&&v.clip==6?19:
                               identity==51?3:identity==53?17:v.clip==4?-7:12;
                    q=Quaternion.AngleAxis(turn*hit,up)*q;
                    float lower=identity==54&&v.clip==7?.149f:identity==59&&v.clip==7?.09f:identity==51?.047f:0;
                    pelvis+=new Vector3(identity==51?.076f:.037f,-lower,0)*hit*(1-driveLeg);
                }
                if(!v.lostWeapon&&identity>=61&&identity<=100){
                    var step=Footwork(identity);
                    float ready=v.gear.RifleActive?Ramp(.04f,.32f,v.lastPhase)*Ramp(.965f,.69f,v.lastPhase):0;
                    float settle=.023f+step.y*.56f;
                    float lean=.031f+step.x*.58f;
                    pelvis+=new Vector3(lean*ready,(.014f-step.y*.42f-settle*ready),0)*(1-drop);
                    q=Quaternion.AngleAxis((step.z-36)*(.49f+.41f*ready)*(1-drop),up)*q;
                    q=Quaternion.AngleAxis(-ready*(3+step.y*60),Vector3.forward)*q;
                }
                if(identity==41||identity==48)pelvis+=up*(.036f*(1-drop));
                if(identity==35)pelvis-=up*(.026f*(1-drop));
                if(identity==37)pelvis+=up*(.019f*(1-drop));
                if(identity==55)pelvis+=Vector3.right*(.058f*Mathf.Sin(v.stanceTime*3.65f)*(1-drop));
                if(identity==56||identity==50)pelvis+=up*(.014f*Mathf.Sin(v.stanceTime*6.48f)*(1-drop));
                if(!empty&&across.sqrMagnitude>.0001f)q=Quaternion.Slerp(q,Quaternion.LookRotation(Vector3.Cross(across,up),up),.44f);
                float stand=1-drop;
                if(v.clip==3||v.clip==11)stand=0;
                float natural=bind[hips].y-.082f-.33f*(weight-.092f)-Footwork(identity).x*.3f;
                // Retain vertical beats while bringing the donor stance into this
                // character's range. Keep swings, knockdowns and high kicks free.
                float stanceAmount=(1-driveLeg)*stand;
                float rise=Mathf.Clamp((natural-pelvis.y)*.71f,-.058f,.147f)*stanceAmount;
                pelvis.y+=rise;
                if(v.clip==0||v.clip==14||v.clip==2){
                    // Keep an independent centre of pressure within the planted
                    // stance. Heavy guards sink before driving, kickers stay tall.
                    var g=v.fighter.guardPose;
                    float breath=v.stanceTime*6.283185f/g[0];
                    float motion=(1-drop)*v.progress*v.progress;
                    float shift=Mathf.Sin(breath+.31f*g[3]),coil=Mathf.Sin(2*breath+.14f*g[4]);
                    float roll=identity==51?2.7f:highKick?1.35f:1.92f;
                    q=Quaternion.AngleAxis(motion*roll*(.72f*shift+.28f*coil),up)*q;
                    pelvis+=new Vector3((.005f+.00016f*Mathf.Abs(g[1]))*shift,
                        (identity==51?.011f:.0046f)*coil,.004f*shift)*motion;
                }
                float rest=v.standing*(1-driveLeg)*stand;
                if(rest>0){
                    float wave=Mathf.Sin(v.strideAngle*2*Mathf.PI)*v.travelling;
                    float blade=Mathf.Lerp(v.balance.blade,4+v.carriage.advance*v.balance.blade,v.travelling)+wave*v.carriage.turn*.64f;
                    var neutral=Quaternion.AngleAxis(-.42f*v.balance.lean,Vector3.forward)*
                        Quaternion.AngleAxis(-90+blade,Vector3.up);
                    q=Quaternion.Slerp(q,neutral,Mathf.Lerp(.91f,.982f,v.travelling)*rest);
                    pelvis.x=Mathf.Lerp(pelvis.x,.012f+.0017f*v.balance.lean+.008f*wave,rest*Mathf.Lerp(.86f,.975f,v.travelling));
                    float lateralBeat=v.carriage.sway*wave;
                    if(identity==55)lateralBeat-=.066f*Mathf.Sin(v.GuardClock)*(1-v.travelling);
                    pelvis.z=Mathf.Lerp(pelvis.z,lateralBeat,rest*Mathf.Lerp(.92f,.98f,v.travelling));
                    float y=float.MaxValue;
                    for(int side=0;side<2;side++){
                        int thigh=leg[side];
                        var fromHip=q*(bind[thigh]-bind[hips]);
                        y=v.ContactPair(side,pelvis+fromHip,bind[thigh+2].y,legLength[side],shinLength[side],fromHip.y);
                    }
                    float fitted=Mathf.Lerp(pelvis.y,y,rest);
                    pelvis.y=fitted;
                    rise*=1-rest;
                }
                if(identity==51&&v.currentMove!=null&&v.clip!=11)
                    v.WrestlingPosture(v.currentMove,ref pelvis,ref q,up);
                if(v.pair.Active&&v.clip!=11){
                    float loadAmount=v.pair.load;
                    pelvis+=v.pairHip;
                    if(v.grasping){
                        v.ReadSleeves();
                        pelvis+=new Vector3(.038f*loadAmount,-(v.pair.trip?.022f:.045f)*loadAmount,.044f*v.pair.turn);
                        q=Quaternion.AngleAxis(13*v.pair.turn,up)*q;
                    }else{
                        // The recipient pitches toward the grip before release.
                        pelvis+=new Vector3(.054f*loadAmount,-.025f*loadAmount,-.047f*v.pair.turn);
                        q=Quaternion.AngleAxis(-9*v.pair.turn,up)*q;
                    }
                }
                // A low imported crouch, the wrestler's extra dip and the
                // paired pull can all land on one tick. Absorb their excess
                // with a hip hinge instead of folding the shin onto the foot.
                if(v.defensiveLean>.001f&&v.clip!=11){
                    float read=v.defensiveLean;
                    pelvis+=read*(v.pullingLeg?new Vector3(-.069f,.008f,-.044f):v.checkingHands?new Vector3(.021f,-.045f,0):new Vector3(-.042f,-.065f,.061f));
                    q=Quaternion.AngleAxis((v.pullingLeg?-11:v.checkingHands?-7:12)*read,Vector3.up)*q;
                }
                float hipHinge=0;
                if(identity==51&&v.clip!=11){
                    float minHeight=0;
                    for(int side=0;side<2;side++){
                        int thigh=leg[side];
                        float reach=legLength[side]+shinLength[side];
                        float jointOffset=(q*(bind[thigh]-bind[hips])).y;
                        minHeight=Mathf.Max(minHeight,bind[thigh+2].y+.726f*reach-jointOffset);
                    }
                    // Smooth maximum over the last 7 cm of the descent.
                    float gap=minHeight-pelvis.y;
                    float blend=Mathf.Max(0,.07f-Mathf.Abs(gap));
                    float absorb=(Mathf.Max(0,gap)+blend*blend/.28f)*(1-driveLeg);
                    pelvis.y+=absorb;
                    pelvis.x-=Mathf.Min(.062f,absorb*.39f);
                    hipHinge=Mathf.Min(11,absorb*63);
                }
                var body=Place(bind[hips],pelvis,q);
                for(int i=0;i<transform.Length;i++)transform[i]=body;
                // The expansion models used a rigid chest-to-hip transform,
                // dropping most shoulder and elbow phrasing from the actor.
                // Turn each spine link around its own rest joint. The hips and
                // both foot targets keep their original world-space anchors.
                var chestQ=q;
                if(v.dynamicPose&&v.clip!=11){
                    float motion=(1-drop)*(!v.lostWeapon&&v.gear.RifleActive?.22f:1);
                    float yaw=Mathf.Clamp(.57f*v.turn-.25f*v.take.hip,-18,18)*motion;
                    float pitch=Mathf.Clamp(.42f*v.waist-44*v.take.chest.x,-8,8)*motion;
                    float roll=Mathf.Clamp(-65*v.take.chest.z+1.8f*v.filmPivot,-6,6)*motion;
                    pitch=Mathf.Lerp(pitch,-.58f*v.balance.lean+.15f*v.waist,rest);
                    yaw=Mathf.Lerp(yaw,.28f*v.turn-v.carriage.turn*v.travelling*Mathf.Sin(v.strideAngle*2*Mathf.PI),rest);
                    if(v.pair.Active){
                        pitch-=v.pairSpine.x;roll+=v.pairSpine.y;
                        yaw+=(v.grasping?12:-11)*v.pair.turn+v.pairSpine.z;
                        pitch-=(v.grasping?4:12)*v.pair.load;
                        roll+=(v.grasping?-4:10)*v.pair.turn;
                    }
                    chestQ=Quaternion.AngleAxis(yaw,up)*Quaternion.Euler(roll,0,pitch-hipHinge)*q;
                    var parent=body;
                    if(spine>=0)parent=transform[spine]=Place(bind[spine],parent.MultiplyPoint3x4(bind[spine]),Quaternion.Slerp(q,chestQ,.24f));
                    if(spine1>=0)parent=transform[spine1]=Place(bind[spine1],parent.MultiplyPoint3x4(bind[spine1]),Quaternion.Slerp(q,chestQ,.62f));
                    transform[chest]=Place(bind[chest],parent.MultiplyPoint3x4(bind[chest]),chestQ);
                    if(collarL>=0)transform[collarL]=transform[chest];
                    if(collarR>=0)transform[collarR]=transform[chest];
                }
                var pivot=transform[chest].MultiplyPoint3x4(bind[neck]);
                var face=Quaternion.LookRotation(-Vector3.right,Vector3.up);
                var glance=Quaternion.Slerp(chestQ,face,.78f*(1-drop));
                if(v.dynamicPose&&v.clip!=11)
                    glance=Quaternion.Euler(-85*v.take.gaze.z,0,Mathf.Clamp(.31f*v.look-92*v.take.gaze.x,-6,6))*glance;
                transform[neck]=Place(bind[neck],pivot,Quaternion.Slerp(chestQ,glance,.48f));
                transform[head]=Place(bind[head],transform[neck].MultiplyPoint3x4(bind[head]),glance);
                if(!v.lostWeapon)FitRifle(v,dt);
                if(!empty){
                    ReadyWeapon(v,pelvis,dt);
                    FitCarry(v,rise);
                    if(!v.lostWeapon){
                        SetSpear(v,pelvis,drop,dt);
                        CheckCarry(v);
                    }
                }
                Drape(0,pelvis,dt);
                for(int s=0;s<2;s++){
                    PlaceLeg(v,s,pelvis,q,drop);
                    PlaceArm(v,s,chestQ,drop,dt);
                }
                StepDrape(v,dt);
                warm=true;
                lastChest=chestQ;lastBody=body;lastDrop=drop;
                DressMesh(v,body,overlap);
            }
            // Disjoint output ranges only. Bones, cloth impulses and source
            // vertices are frozen until all workers join on the main thread.
            readonly MeshTeam fieldTeam;
            readonly int skinWorkers;
            System.Action<int> skinTask;
            float skinFloor;
            Matrix4x4 skinBody;
            void SkinBody(Matrix4x4 body,float floor){
                skinBody=body;skinFloor=.001f-floor;
                if(skinWorkers<=1)SkinRange(0);
                else fieldTeam.For(skinWorkers,skinTask??(skinTask=SkinRange));
            }
            void SkinRange(int batch){
                int workers=Math.Max(1,skinWorkers);
                int stop=(batch+1)*source.Length/workers;
                bool backPanel=identity==49||identity==29||identity==35||identity==37;
                for(int i=batch*source.Length/workers;i<stop;i++){
                    var local=source[i];var restNormal=normal[i];
                    int start=i*4;
                    Vector3 p,n;
                    if(weights[start]==255&&weights[start+1]==0&&weights[start+2]==0&&weights[start+3]==0){
                        ref readonly var rigid=ref transform[joints[start]];
                        p=rigid.MultiplyPoint3x4(local);
                        n=rigid.MultiplyVector(restNormal);
                    }else{
                        p=Vector3.zero;n=Vector3.zero;
                        for(int j=start;j<start+4;j++){
                            if(weights[j]==0)continue;
                            float w=weights[j]/255f;
                            ref readonly var t=ref transform[joints[j]];
                            p+=t.MultiplyPoint3x4(local)*w;
                            n+=t.MultiplyVector(restNormal)*w;
                        }
                    }
                    if(backPanel&&hems[i]>0){
                        // Let the back panel hang from the belt across the moving thighs.
                        float fold=Ramp(.124f,.023f,Mathf.Abs(local.x))*Ramp(.041f,.111f,local.z)*hems[i];
                        p=Vector3.Lerp(p,skinBody.MultiplyPoint3x4(local)+Vector3.up*.05f,fold*.74f);
                    }
                    if(hems[i]!=0||sleeves[i]!=0)
                        p+=hems[i]*trailing[0]+sleeves[i]*trailing[local.x<0?1:2];
                    if(!falling&&local.y<.15f)p.y=Mathf.Max(skinFloor,p.y);
                    world[i]=p;direction[i]=n.normalized;
                }
            }
            // Preserve tissue thickness on landing. Lift the surface at the
            // contact, then taper out smoothly into the body above it. The
            // derivative stays >= 0.4 even for a deeply compressed pose.
            static void SupportLanding(Vector3[] vertices,Vector3[] normals,float level){
                float low=level;
                for(int i=0;i<vertices.Length;i++)low=Mathf.Min(low,vertices[i].y);
                float rise=level-low;
                if(rise<=0)return;
                float depth=Mathf.Max(.115f,2.5f*rise);
                for(int i=0;i<vertices.Length;i++){
                    float h=vertices[i].y-low;
                    if(h>=depth)continue;
                    float u=h/depth;
                    vertices[i].y=level+h-rise*u*u*(3-2*u);
                    // Inverse transpose of the vertical compression.
                    var n=normals[i];
                    n.y/=1-6*u*(1-u)*rise/depth;
                    normals[i]=PoseNormal(n,normals[i]);
                }
            }
            internal float PortraitTop(Matrix4x4 pose){
                float top=float.NegativeInfinity;
                for(int i=0;i<world.Length;i++){
                    // Ignore raised fists. Only the upper head and its
                    // attached helmet, crest or hair should drive the crop.
                    if(source[i].y<bind[head].y-.06f)continue;
                    top=Mathf.Max(top,pose.MultiplyPoint3x4(world[i]).y);
                }
                return top;
            }
            System.Action<int> dressTask;
            float dressFloor;
            Matrix4x4 dressBody;
            void DressMesh(FighterView v,Matrix4x4 body,bool overlap=false){
                if(identity==4)SeatVisor();
                if(identity==51)knotMotion.Step(transform[head].MultiplyPoint3x4(new Vector3(0,1.71f,-.067f)),v.skinDelta);
                dressBody=body;dressFloor=v.floorY;
                if(overlap){
                    (v.poseLane??(v.poseLane=new MeshLane(0))).Begin(dressTask??(dressTask=SolveField));
                    v.pendingField=v.pendingSkin=true;
                    return;
                }
                SolveField(0);
                PresentField(v);
            }
            // Own-array operations only. No Transform, renderer, equipment,
            // material or mesh calls from this phase or its child lanes.
            void SolveField(int unused){
                SkinBody(dressBody,dressFloor);
                RestoreHinges();
                SettleFolds(dressBody);
                if(falling)SupportLanding(world,direction,.004f-dressFloor);
            }
            internal void PresentField(FighterView v){
                if(!v.fighter.unarmed&&(!v.lostWeapon||v.gear.HasShield))ConformHands(v.gear);
                UploadPortrait(v);
                if(identity==80)PoseGignShield(transform[head],v.gearHidden);
                material.SetFloat("_Impact",Mathf.Clamp01(v.skinFlash*.22f));
                FitExpression(v);
            }
        }
    }
}
