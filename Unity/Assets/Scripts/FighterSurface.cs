using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using Object=UnityEngine.Object;
namespace Gladiators
{
    internal sealed partial class FighterView
    {
        public bool capture=true, classic, illustrated, high, ultra, gearHidden;
        internal bool motionSurface,wideSurface,wideShot;
        bool wideBound,filteredMotion;
        // Only toggle the material for the temporary loading draw. Keep
        // pose, LOD selection and the cached binding for the real frame.
        internal bool PrimeOtherDistance(bool alternate){
            if(!motionShader||skin.shader!=motionShader)return false;
            if(wideBound!=alternate)skin.EnableKeyword("ARCADE_DISTANCE");
            else skin.DisableKeyword("ARCADE_DISTANCE");
            return true;
        }
        int filteredCount;
        void FilterMotionMaps(){
            // At full-body distance the texture footprint is already
            // mip-filtered. Limit grazing-angle work on the motion preset.
            if(filteredCount==streamed&&filteredMotion==wideSurface)return;
            for(int i=0;i<streamed;i++)large[i].anisoLevel=wideSurface?4:12;
            filteredMotion=wideSurface;filteredCount=streamed;
        }
        public int cel;
        public float blood,weaponBlood,integrity=1,velocity;
        void LightFittedBody(){
            if(bindPoints==null||!visual.enabled)return;
            Vector3 Mark(int i)=>PoseAnchor(Joint(i),landmarks[i],bindPoints[i]);
            TorsoShelter(Mark(0),Mark(3),FaceCenter,.99f);
            for(int side=0;side<2;side++){
                int i=6+side*6;
                LimbShelter(side,Mark(i),Mark(i+1),Mark(i+2),Mark(i+3),Mark(i+4),1);
            }
            skin.SetVectorArray(BodyShelterName,shelterVolumes);
        }
        public Vector3 FaceCenter => PoseAnchor(pose[headIndex].MultiplyPoint3x4(eyePoint),headIndex,eyePoint);
        public Vector3 Tip => fighter.unarmed?sockets[1].position:gear.Tip;
        public bool FullMaps => fieldBody!=null?fieldBody.MapsReady:streamed==3;
        MeshRenderer visual;
        ClassicView old;
        IllustratedView drawn;
        int headIndex,streamed;
        float otherEye,flow,lastSpeed,time,effort;
        Spring clothSway;
        Vector4 eyes;
        Vector3 eyePoint;
        readonly List<Influence> motion=new List<Influence>();
        Edge[] straps;
        readonly List<int> shoulderDetail=new List<int>();
        readonly List<(int vertex,float weight)> beardBlend=new List<(int,float)>();
        Vector3[] braidFrame;
        readonly List<(int a,int b,Vector3 axis)> braidEdges=new List<(int,int,Vector3)>();
        public float CrownHeight {get; private set;}
        readonly List<Vector2Int> seams=new List<Vector2Int>();
        struct Influence {public int i; public float jaw,brow,breath,hem,beard,side;}
        struct Edge {public int i,j;public float limit,weight;}
        readonly Texture2D[] large=new Texture2D[3];
        Task<byte[][]> loading;
        byte[][] pending;
        bool missing;
        static readonly string[] mapsTo={"_MainTex","_Detail","_Metal"};
        static float Ramp(float a,float b,float x)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x));
        void PrepareSurface(int[] index)
        {
            using(var r=DesktopAssets.Reader("Face"+fighter.Rig)){
                headIndex=(int)r.ReadSingle();
                var skull=Point(r);
                eyes=new Vector4(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                otherEye=r.ReadSingle();
                eyePoint=new Vector3((eyes.x+eyes.y)*.0005f,eyes.z*.001f,-(eyes.w+otherEye)*.0005f);
                int id=fighter.Rig;
                bool beard=id==3||id==5||id==9||id==12||id==13;
                float top=0;
                var remap=new int[rest.Length];var verts=new Dictionary<Vector3Int,int>();
                for(int i=0;i<rest.Length;i++){
                    top=Mathf.Max(top,rest[i].y);
                    Vector3 p=rest[i];float x=Mathf.Abs(p.x),y=p.y,z=-p.z,eye=eyePoint.y,depth=-eyePoint.z;
                    // Keep the rear fittings near their shoulder mount
                    // without binding the entire piece to a turning head.
                    if(id==7&&p.x<-.075f&&z<-.109f&&y>1.49f)shoulderDetail.Add(i);
                    // The Agojie's shoulder ornament pivots at the clavicle.
                    // Keep the whole raised piece clear of the neck cutoff.
                    bool shoulder=id==19&&p.x<-.152f&&y>1.459f;
                    // Thicken the narrow stem where the ornament emerges
                    // from the sash. Keep its flared end and the sleeve intact.
                    if(id==19&&y>1.357f&&y<1.516f){
                        float stemX=-.124f-.425f*(y-1.367f);
                        float stemZ=.104f-.63f*(y-1.367f)-.33f*Mathf.Max(0,y-1.435f);
                        if(Mathf.Abs(p.x-stemX)<.014f&&Mathf.Abs(z-stemZ)<.017f)
                            rest[i]+=.004f*normal[i]*Ramp(1.357f,1.375f,y)*Ramp(1.516f,1.49f,y);
                    }
                    // Feather the same three anatomical regions as the rigid
                    // head binding below. The old single chest-to-chin ramp
                    // left the outer beard roots attached to the turning ribs.
                    // Keep only a small fraction of that pull at the loose tip.
                    if(id==3&&y<skull.y+.047f&&y>1.15f&&x<.194f){
                        float braid=Ramp(skull.y-.215f,skull.y-.145f,y)*Ramp(depth-.058f,depth+.012f,z)*Ramp(.162f,.092f,x);
                        float chin=Ramp(skull.y-.083f,skull.y-.013f,y)*Ramp(.021f,.091f,z)*Ramp(.143f,.073f,x);
                        float collar=Ramp(skull.y-.024f,skull.y+.046f,y)*Ramp(.194f,.124f,x);
                        float tip=.16f*Ramp(1.165f,skull.y-.045f,y)*Ramp(.076f,.143f,z)*Ramp(.157f,.077f,x);
                        float w=Mathf.Max(Mathf.Max(braid,tip),Mathf.Max(chin,collar));
                        // Blend the long visible ropes into the same head
                        // frame as the roots. The old abrupt loss of braid
                        // weight stretched the outer locks across the chest.
                        // The lower tip remains loose against the collar.
                        float fall=Ramp(1.204f,1.374f,y)*Ramp(1.508f,1.421f,y);
                        float outer=Ramp(.143f,.209f,z)*Ramp(.135f,.083f,x);
                        w+=.36f*fall*outer*(1-w);
                        if(w>0)beardBlend.Add((i,w));
                    }
                    else if(shoulder||(y>skull.y+.011f&&x<.159f)||(y>Mathf.Max(skull.y+.085f,1.57f)&&x<.225f)||
                        (y>skull.y-.048f&&x<.108f&&z>.056f)||(beard&&z>depth-.023f&&y>skull.y-.18f&&x<.117f)){
                        joints[4*i]=(byte)(shoulder?20:headIndex);weights[4*i]=255;
                        weights[4*i+1]=weights[4*i+2]=weights[4*i+3]=0;
                    }
                    // Recess the old flared rim under the head-bound shikoro.
                    // Keep the face opening, crest, shoulders and collar fixed.
                    if(id==1&&z<.012f&&y>1.427f&&y<1.599f){
                        float rimRadius=Mathf.Sqrt(x*x+z*z);
                        float tuck=Ramp(.012f,-.06f,z)*Ramp(1.427f,1.473f,y)*Ramp(1.599f,1.531f,y)
                            *Ramp(.106f,.15f,rimRadius)*Ramp(.231f,.198f,rimRadius);
                        rest[i]-=new Vector3(p.x,0,p.z).normalized*(.017f*tuck);
                    }
                    if(fighter.number==17 && y>eye-.003f && y<eye+.065f){
                        float height=(y-eye)*1000,reach=(z-depth)*1000;
                        // Recess the scan under the new cap. Both tessellation
                        // and the posed control cage must clear the gilded lip.
                        float tuck=Ramp(23,42,reach)*Ramp(0,12,height)*Ramp(48,35,height)*Ramp(83,72,x*1000);
                        var visor=new Vector3(0,.001f*KabutoLift(x*1000,height,reach)-.003f*tuck,.0055f*tuck);
                        rest[i]+=visor;dressed[i]+=visor;
                    }else if(id==1 && fighter.number!=17)
                        rest[i].y+=.02f*Ramp(.105f,.133f,z)*Ramp(1.54f,1.57f,y)*Ramp(1.702f,1.609f,y)*Ramp(.126f,.071f,x);
                    if(fighter.number==17 && y>eye-.125f && y<eye){
                        var lining=UnderMenpo(p-eyePoint);
                        rest[i]+=lining;dressed[i]+=lining;
                    }
                    Vector3Int k=Vector3Int.RoundToInt(p*50000);
                    if(verts.TryGetValue(k,out int copy)){seams.Add(new Vector2Int(i,copy));remap[i]=copy;continue;}
                    remap[i]=verts[k]=i;
                    var m=new Influence{i=i,side=Mathf.Sign(p.x),
                        jaw=(id==1||id==10?0:beard||id==8||id==14?.63f:1)*Ramp(.09f,.039f,x)*Ramp(.035f,.07f,eye-y)*Ramp(.184f,.116f,eye-y)*Ramp(depth-.044f,depth-.003f,z),
                        brow=(id<=1||id==10?0:1)*Ramp(.005f,.014f,y-eye)*Ramp(.052f,.026f,y-eye)*Ramp(.094f,.043f,x)*Ramp(depth-.036f,depth,z),
                        breath=Ramp(.18f,.104f,x)*Ramp(.09f,.225f,y-.91f)*Ramp(.49f,.364f,y-.91f)*Ramp(.043f,.117f,z),
                        hem=Ramp(.35f,.51f,y)*Ramp(.932f,.684f,y)*Ramp(.117f,.198f,Mathf.Sqrt(x*x+z*z))*Ramp(.049f,.123f,Mathf.Abs(z)),
                        beard=beard||id==8?Ramp(.065f,.145f,eye-y)*Ramp(.379f,.235f,eye-y)*Ramp(.13f,.069f,x)*Ramp(depth-.025f,depth+.026f,z):0};
                    if(m.jaw+m.brow+m.breath+m.hem+m.beard>.001f)motion.Add(m);
                }
                RefineContours(index,remap);
                CrownHeight=(top-eyePoint.y)*fighter.stature;
                var edges=new List<Edge>(index.Length/2);
                var pairs=new HashSet<long>();
                for(int j=0;j<index.Length;j++){
                    int a=remap[index[j]],b=remap[index[j%3==2?j-2:j+1]];
                    if(a==b||rest[a].y<.142f||rest[a].y>eyePoint.y+.024f||!pairs.Add(((long)Math.Min(a,b)<<32)+(uint)Math.Max(a,b)))continue;
                    float d=(rest[a]-rest[b]).magnitude;
                    if(d<.00012f)continue;
                    float limit=Mathf.Abs(rest[a].x)>.30f&&rest[a].y>1.08f?1.74f:rest[a].y<.92f?1.5f:1.36f;
                    if(id==3){
                        var mid=(rest[a]+rest[b])*.5f;
                        if(mid.y>1.23f&&mid.y<1.515f&&mid.z<-.169f&&Mathf.Abs(mid.x)<.113f&&d<.053f)
                            braidEdges.Add((a,b,rest[b]-rest[a]));
                    }
                    float ca=Compliance(rest[a]),cb=Compliance(rest[b]);
                    edges.Add(new Edge{i=a,j=b,limit=d*limit+.0024f,weight=ca/(ca+cb)});
                }
                straps=edges.ToArray();
            }
        }
        // Share the local tangent plane across UV islands. Keep geometric
        // creases, mask rims and jewellery sharp. Restrict depth relaxation
        // to bare cheeks, brow and the two damaged nasal fans.
        void RefineContours(int[] triangles,int[] remap){
            float mm=64000/Mathf.Max(1,eyes.y-eyes.x);
            var axis=new Vector3[rest.Length];
            var center=new Vector3[rest.Length];
            var count=new int[rest.Length];
            for(int j=0;j<triangles.Length;j++){
                int a=remap[triangles[j]],b=remap[triangles[j%3==2?j-2:j+1]];
                if(Mathf.Abs(rest[a].y-eyePoint.y)>.147f||Mathf.Abs(rest[a].x)>.13f||
                   (rest[a]-rest[b]).sqrMagnitude>.0005f)continue;
                axis[a]+=normal[b];axis[b]+=normal[a];
                center[a]+=rest[b];center[b]+=rest[a];count[a]++;count[b]++;
            }
            for(int i=0;i<rest.Length;i++){
                int a=remap[i];
                if(i!=a||count[i]==0)continue;
                var p=(rest[i]-eyePoint)*mm;
                float x=Mathf.Abs(p.x);
                bool exposed=fighter.Rig!=1&&fighter.Rig!=10;
                bool repair=fighter.Rig==18||fighter.Rig==19;
                float nose=repair?Ramp(20,9,x)*Ramp(-14,-26,p.y)*Ramp(-55,-44,p.y)*Ramp(2,-6,p.z):0;
                float cheek=Ramp(17,33,x)*Ramp(68,54,x)*Ramp(-8,-18,p.y)*Ramp(-63,-40,p.y);
                float brow=Ramp(14,22,p.y)*Ramp(53,31,p.y)*Ramp(60,40,x);
                float jaw=repair?Ramp(-72,-84,p.y)*Ramp(-111,-95,p.y)*Ramp(54,34,x):0;
                float planar=exposed?Mathf.Max(Mathf.Max(cheek,brow),jaw)*Ramp(39,17,p.z)*
                    Ramp(-35,-23,p.z)*Ramp(.36f,.86f,Vector3.Dot(normal[i],axis[i].normalized)):0;
                float fit=Mathf.Max(nose,.62f*planar);
                if(fit<=0)continue;
                rest[i].z+=fit*Mathf.Clamp((center[i].z/count[i]-rest[i].z)*.62f,-.0025f,.0025f);
                normal[i]=Vector3.Lerp(normal[i],axis[i].normalized,.84f*fit).normalized;
            }
            foreach(var pair in seams){
                int a=pair.y,b=pair.x;
                var p=(rest[a]-eyePoint)*mm;
                if(Mathf.Abs(p.x)>80||p.y>67||p.y< -118||p.z>52||p.z< -45)continue;
                rest[b]=rest[a];
                float limit=fighter.Rig==1||fighter.Rig==10?.86f:.59f;
                if(Vector3.Dot(normal[a],normal[b])>limit){
                    normal[a]=normal[b]=(normal[a]+normal[b]).normalized;
                }
            }
        }
        float Compliance(Vector3 p)=>p.y<.135f||p.y>eyePoint.y+.047f?.015f:.4f+.48f*Ramp(.105f,.365f,Mathf.Abs(p.x))+.11f*Ramp(1.18f,.96f,p.y);
        // Keep a playable low-cost model on screen while reading the original maps.
        bool showingLarge;
        internal bool BaseMapsActive=>baseMapsActive&&!showingLarge&&maps[0]&&maps[1]&&maps[2];
        bool baseMapsActive;
        void KeepBaseMaps(){
            for(int i=0;i<3;i++){
                skin.SetTexture(mapsTo[i],maps[i]);
                if(large[i])Object.Destroy(large[i]);
                large[i]=null;
            }
            pending=null;loading=null;streamed=0;boundMapCount=0;
            showingLarge=false;missing=true;baseMapsActive=true;restoringMaps=false;
            Debug.Log("BASE_MAPS fighter="+fighter.number);
        }
        int boundMapCount;
        void Stream(){
            if(!high||missing){
                if(showingLarge)for(int i=0;i<3;i++)skin.SetTexture(mapsTo[i],maps[i]);
                showingLarge=false;boundMapCount=0;
                return;
            }
            if(streamed<3){
                #if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
                // Check before reading the GLB and before each native decode.
                if(loading==null&&FieldBody.RequestReserve()){KeepBaseMaps();return;}
#endif
                if(loading==null&&pending==null){
                    string path=DesktopAssets.ModelPath(fighter.Rig);
                    if(!File.Exists(path)){missing=true;return;}
                    loading=Task.Run(()=>DesktopAssets.Maps(path));
                }
                if(loading!=null){
                    if(!loading.IsCompleted)return;
                    if(loading.IsFaulted){Debug.LogWarning(loading.Exception.GetBaseException().Message);KeepBaseMaps();return;}
                    pending=loading.Result;loading=null;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
                    if(FieldBody.RequestReserve()){KeepBaseMaps();return;}
#endif
                }
                try{if(!restoringMaps)FieldBody.CheckUpload(streamed,fighter.number);large[streamed]=DesktopAssets.ImageMap(pending[streamed],streamed!=0);}
                catch(OutOfMemoryException){KeepBaseMaps();return;}
                catch(InvalidDataException error){Debug.LogWarning(error.Message);KeepBaseMaps();return;}
                pending[streamed++]=null;
                if(streamed==3)pending=null;
            }
            // Do not show a mix of full and fallback maps during promotion.
            if(restoringMaps&&streamed<3)return;
            if(!showingLarge||boundMapCount!=streamed){
                for(int i=0;i<streamed;i++)skin.SetTexture(mapsTo[i],large[i]);
                showingLarge=true;boundMapCount=streamed;
                if(restoringMaps){
                    restoringMaps=false;baseMapsActive=false;
                    Debug.Log("MAP_RESTORED fighter="+fighter.number);
                }
            }
        }
        Shader trimShader;
        bool BeginPose(float phase,float dt,int flash){
            time+=dt;
            gear.SetVisible(!gearHidden&&!fighter.unarmed);
            if(fighter.Rig==0)gear.UseFittedGrasps(HeroOn);
            gear.Stain(weaponBlood);
            effort=Mathf.MoveTowards(effort,clip>=4&&clip!=14?1:clip==2?.36f:clip==1?.19f:0,dt*8);
            visual.enabled=!classic&&!illustrated;
            if(fieldBody!=null)fieldBody.SetBodyVisible(visual.enabled);
            if(heroHead&&heroHead.gameObject.activeSelf!=HeroOn)heroHead.gameObject.SetActive(HeroOn);
            if(neckGuard)neckGuard.enabled=visual.enabled;
            if(menpo!=null)menpo.renderer.enabled=visual.enabled;
            if(plates!=null)foreach(var guard in plates)guard.renderer.enabled=visual.enabled;
            if(hair)hair.enabled=visual.enabled&&high&&!HeroOn;
            if(bootRenderer)bootRenderer.enabled=visual.enabled;
            if(suitRoot&&suitRoot.gameObject.activeSelf!=HeroOn)suitRoot.gameObject.SetActive(HeroOn);
            if(HeroOn){
                visual.enabled=false;
                if(neckGuard)neckGuard.enabled=false;
                if(plates!=null)foreach(var plate in plates)plate.renderer.enabled=false;
            }
            foreach(var socket in sockets)if(socket.gameObject.activeSelf==illustrated)socket.gameObject.SetActive(!illustrated);
            if(old!=null)old.root.gameObject.SetActive(classic&&!illustrated);
            if(illustrated){
                if(drawn==null)drawn=new IllustratedView(root,fighter.Rig);
                drawn.Pose(Mathf.Clamp(cel,0,15),flash*.18f);return false;
            }
            drawn?.Hide();
            if(classic){
                if(old==null)old=new ClassicView(root,fighter.Rig);
                old.Pose(frame,classicOffset,blood,effort);return false;
            }
            var selected=ultra&&detailShader?
                (motionSurface&&motionShader?motionShader:detailShader):basicShader;
            bool changedSurface=skin.shader!=selected;
            if(changedSurface){skin.shader=selected;BindSurface();boundMapCount=-1;}
            if(selected==motionShader&&(changedSurface||wideBound!=wideSurface)){
                if(wideSurface)skin.EnableKeyword("ARCADE_DISTANCE");
                else skin.DisableKeyword("ARCADE_DISTANCE");
                wideBound=wideSurface;
            }
            if(trimShader!=selected){
                CostumeFinish.Bind(skin,fighter.number);
                trimShader=selected;
            }
            if(fieldBody==null){Stream();FilterMotionMaps();}
            UpdateExpression(dt);
            // A short close and a slower release. The two intervals differ so
            // actors sharing a motion rig do not blink at the same time.
            int identity=fighter.number;
            int gap=155+(identity*47)%118, second=128+(identity*29)%121;
            float blink=Mathf.Repeat(time*60+73*identity+53,gap+second);
            if(blink>=gap)blink-=gap;
            float close=3.15f+.14f*(identity%8);
            float spontaneous=Ramp(0,close,blink)*(1-Ramp(close+.65f,close+6.8f,blink));
            eyelids=Mathf.Max(lidResponse,Mathf.Max(Mathf.Clamp01(flash*.12f),spontaneous*(1-.84f*focusLoad)));
            skin.SetFloat("_Blink",eyelids);
            skin.SetFloat("_Blood",blood);skin.SetFloat("_Integrity",integrity);
            skin.SetFloat("_Effort",effort);
            return true;
        }
        // A pinned lattice with diagonal shear and second-neighbour bending.
        // Store only the offset from the skinned cloth, so a teleport, facing
        // change or scene cut cannot leave a trail of world-space particles.
        const int Columns=13,Rows=16,Sheet=Columns*Rows;
        readonly Vector3[] drape=new Vector3[2*Sheet],drift=new Vector3[2*Sheet];
        struct ThreadPoint {public int vertex,cell;public float u,v,weight,back,influence,slack,phase;}
        readonly List<ThreadPoint> fabric=new List<ThreadPoint>();
        float priorTurn,turnLag,priorFloor;
        Vector3 dampedImpulse;
        Vector3 oldPin,pinRate;
        bool clothPrimed;
        // Effective inertia from light wraps through mail-backed surcoats.
        static readonly float[] weightByKit={1.13f,1.18f,.96f,1.32f,.86f,1.24f,.92f,.66f,.81f,1.06f,
            .77f,.88f,.99f,1.15f,1.19f,.87f,.82f,.65f,1.09f,.62f};
        readonly List<int> beltChain=new List<int>();
        int beltHook=-1;
        void HangChain(){
            // The centre strap and the bronze ring form one pendant.
            // They were pulled across the sagittal plane by two opposing
            // knees on every step. Hang both from a single belt loop.
            if(beltHook<0||sourcePose)return;
            var pivot=points[beltHook];
            var hip=pose[0].rotation;
            var front=Vector3.ProjectOnPlane(hip*Vector3.back,Vector3.up).normalized;
            var side=Vector3.Cross(front,Vector3.up);
            float lift=0;
            if(engaged)for(int k=0;k<2;k++){
                var d=DressedKnee(k)-pivot;
                float clearance=Ramp(.197f,.061f,Mathf.Abs(Vector3.Dot(d,side)));
                lift=Mathf.Max(lift,(.137f+Vector3.Dot(d,front))*clearance);
            }
            // Keep a little swing from the cloth solver. A rising knee
            // lifts the ring as a unit without twisting the buckle flat.
            var hang=Vector3.down+front*(.09f+Mathf.Min(1.48f,lift*6.5f));
            hang+=Vector3.ClampMagnitude(drape[Columns*(Rows-1)+Columns/2]*4f,.19f);
            var q=Quaternion.FromToRotation(hip*Vector3.down,hang)*hip;
            foreach(int i in beltChain){
                float weight=Ramp(.741f,.697f,rest[i].y);
                points[i]=Vector3.Lerp(points[i],pivot+q*(rest[i]-rest[beltHook]),weight);
                normals[i]=PoseNormal(Vector3.Lerp(normals[i],q*normal[i],weight),normals[i]);
            }
        }
        void BindFabric(){
            int id=fighter.Rig;
            bool mantle=id==0||id==5||id==6||id==12||id==18;
            var mask=new float[rest.Length];
            var cape=new float[rest.Length];
            foreach(var l in legs){mask[l.i]=l.cloth;cape[l.i]=l.cape;}
            foreach(var m in motion)mask[m.i]=Mathf.Max(mask[m.i],m.hem*.45f);
            var loose=new float[rest.Length];
            for(int i=0;i<rest.Length;i++){
                var p=rest[i];
                if(id==3&&p.y>.432f&&p.y<.745f&&p.z<-.201f&&Mathf.Abs(p.x)<.106f){
                    beltChain.Add(i);
                    var hook=new Vector3(-.048f,.741f,-.219f);
                    if(beltHook<0||(p-hook).sqrMagnitude<(rest[beltHook]-hook).sqrMagnitude)beltHook=i;
                }
                float back=mantle?Mathf.Max(cape[i],Ramp(.142f,.221f,p.z)*Ramp(.43f,.30f,Mathf.Abs(p.x))*Ramp(1.36f,1.14f,p.y)*Ramp(.16f,.38f,p.y)):0;
                float skirt=mask[i]*Ramp(.98f,.68f,p.y)*Ramp(.16f,.31f,p.y);
                float weight=Mathf.Max(back,skirt);
                if(weight<.002f)continue;
                loose[i]=weight;
                // Rear drapery and the front skirt travel independently. Blend
                // around the side seams so an attached hem stays continuous.
                back=Mathf.Max(back,.91f*Ramp(-.066f,.128f,p.z));
                float x=Mathf.Clamp01(.5f+p.x*1.32f)*(Columns-1);
                float y=Mathf.Lerp(Ramp(.97f,.28f,p.y),Ramp(1.36f,.29f,p.y),back)*(Rows-1);
                int c=Mathf.Min(Columns-2,(int)x),r=Mathf.Min(Rows-2,(int)y);
                // The gathered portion of a wrap is fixed in the bind pose.
                float bridge=(id==11||id==19||id==17||id==5)&&p.y<.92f?
                    Ramp(.91f,.51f,p.y)*Ramp(.185f,.042f,Mathf.Abs(p.x)):0;
                fabric.Add(new ThreadPoint{vertex=i,cell=c+r*Columns,u=x-c,v=y-r,
                    weight=weight,back=back,influence=weight*(.51f+.49f*back),
                    slack=weight*bridge,phase=p.x*82+p.y*5});
            }
            // Only tighten actual garment edges. Preserve the compliance
            // of the shoulders, boots and underlying actor's skin.
            var linked=new List<Edge>();
            foreach(var edge in straps){
                float a=loose[edge.i],b=loose[edge.j];
                if(id==3){
                    // Follow the folds through the knee into the upper edge
                    // of the windings, including the back of each trouser.
                    a=Mathf.Max(a,Ramp(.236f,.37f,rest[edge.i].y)*Ramp(.79f,.637f,rest[edge.i].y));
                    b=Mathf.Max(b,Ramp(.236f,.37f,rest[edge.j].y)*Ramp(.79f,.637f,rest[edge.j].y));
                }
                if(a+b<.14f)continue;
                float distance=(rest[edge.j]-rest[edge.i]).magnitude;
                if(distance<.001f||distance>.095f)continue;
                linked.Add(new Edge{i=edge.i,j=edge.j,weight=a/(a+b),
                    limit=distance*(1.094f+.033f*weightByKit[id])+.00035f});
            }
            garmentEdges=linked.ToArray();
        }
        Edge[] garmentEdges=Array.Empty<Edge>();
        void RestrainPanels(){
            // Project only the stretched directions. Compressive folds,
            // overlapping layers and the release of a split skirt stay free.
            for(int p=0;p<4;p++){
                bool changed=false;
                for(int j=0;j<garmentEdges.Length;j++){
                    ref readonly var edge=ref garmentEdges[(p&1)==0?j:garmentEdges.Length-1-j];
                    ref var a=ref points[edge.i];ref var b=ref points[edge.j];
                    var d=b-a;
                    float l2=d.sqrMagnitude;
                    if(l2<=edge.limit*edge.limit)continue;
                    float length=Mathf.Sqrt(l2);
                    d*=Mathf.Min(.006f,(length-edge.limit)*.93f)/length;
                    a+=d*edge.weight;b-=d*(1-edge.weight);
                    changed=true;
                }
                if(!changed)break;
            }
        }
        // Ease only the final millimeters of a downward cloth offset into
        // contact rather than snapping its velocity at the floor limit.
        static float FabricFloor(float offset,float pointHeight){
            if(offset>=0)return offset;
            float available=Mathf.Max(0,pointHeight-.019f);
            if(available<=0)return 0;
            float margin=Mathf.Min(.006f,available);
            float start=available-margin;
            float request=-offset;
            if(request<=start)return offset;
            float t=Mathf.Clamp01((request-start)/(2*margin));
            return -(start+margin*(2*t-t*t));
        }
        void RelaxFabric(float dt){
            if(dt>.12f||dt<0){
                Array.Clear(drape,0,drape.Length);Array.Clear(drift,0,drift.Length);
                priorTurn=turn;priorFloor=floorY;turnLag=0;dampedImpulse=Vector3.zero;
                clothPrimed=false;pinRate=Vector3.zero;
                return;
            }
            if(fabric.Count==0)return;
            var pinNow=pose[0].MultiplyPoint3x4(pivot);
            if(dynamicPose)pinNow=upper.MultiplyPoint3x4(pinNow);
            float mass=weightByKit[fighter.Rig];
            pinNow.y+=floorY;
            if(filmOpponent!=null)pinNow+=clothPath;
            Vector3 impulse=Vector3.zero;
            if(dt>0){
                var rate=clothPrimed?Vector3.ClampMagnitude((pinNow-oldPin)/dt,3.8f):Vector3.zero;
                // Filter pin acceleration in seconds, including jump and landing.
                // The first sample seeds history without injecting a kick.
                var inertial=clothPrimed?(pinRate-rate)/dt:Vector3.zero;
                var drive=Vector3.ClampMagnitude(inertial*(.00085f*mass),.064f);
                dampedImpulse=Vector3.Lerp(dampedImpulse,drive,1-Mathf.Exp(-dt*24));
                oldPin=pinNow;pinRate=rate;clothPrimed=true;
            }
            float vertical=Mathf.Clamp((floorY-priorFloor)/Mathf.Max(.002f,dt),-3.4f,3.4f);
            if(dt>0){
                turnLag=Mathf.Lerp(turnLag,Mathf.Clamp((turn-priorTurn)*.003f/dt,-1,1),1-Mathf.Exp(-dt*31));
                priorTurn=turn;priorFloor=floorY;
            }
            float spin=turnLag;
            impulse=dampedImpulse-Vector3.ClampMagnitude(clothRate*.013f,.031f);
            for(int layer=0;layer<2;layer++){
            int startCell=layer*Sheet;
            float face=layer==1?1:-1;
            float freedom=style.cloth*(layer==1?1:.74f);
            float stiffness=Mathf.Lerp(1.44f,.79f,Mathf.InverseLerp(.38f,1.48f,style.cloth));
            int ticks=Mathf.Max(1,Mathf.CeilToInt(dt*120));
            float h=dt/ticks;
            for(int sub=0;sub<ticks&&h>0;sub++){
                for(int r=1;r<Rows;r++)for(int c=0;c<Columns;c++){
                    int i=startCell+r*Columns+c;
                    float depth=r/(Rows-1f),side=2f*c/(Columns-1)-1;
                    float wave=Mathf.Sin(time*3.7f+fighter.Rig-depth*4+side*2.7f+face*.83f);
                    float stride=Mathf.Sin(stridePhase*6.283185f-side*1.42f-1.21f*depth);
                    float thigh=moveWeight*stride*(1-depth*.34f);
                    float eddySide=side*side*spin*face;
                    float eddy=wave*(.006f+.009f*Mathf.Abs(flow));
                    float lag=-flow*.094f-.041f*velocity+.029f*spin;
                    var target=new Vector3(lag+eddy,.27f*Mathf.Abs(lag)+eddy*.32f,
                        .027f*Mathf.Abs(velocity)+.036f*spin*side+eddy+side*.013f*flow);
                    target=target*freedom+impulse+new Vector3(.026f*thigh+.017f*eddySide,
                        -.006f*mass-.009f*vertical+.017f*landingPulse+.009f*Mathf.Abs(thigh),
                        face*(.023f*Mathf.Abs(thigh)+.029f*flight+.009f*wave)+.032f*spin*side);
                    target.z*=layer==1?1:.67f;
                    var pull=target*depth*depth-drape[i];
                    var across=drape[c>0?i-1:i]+drape[c<Columns-1?i+1:i]-2*drape[i];
                    int above=i-Columns;
                    var diagonal=(drape[c>0?above-1:above]+drape[c<Columns-1?above+1:above])*.5f-drape[i];
                    var bend=r>1?2*drape[above]-drape[above-Columns]-drape[i]:Vector3.zero;
                    var below=drape[r<Rows-1?i+Columns:i]-drape[i];
                    var load=pull*147+stiffness*((drape[above]-drape[i])*194+below*71+across*136+diagonal*62+bend*52);
                    drift[i]+=h*(load/mass-drift[i]*(13.5f+mass*2));
                }
                for(int i=startCell+Columns;i<startCell+Sheet;i++){
                    var pin=drape[i-Columns];
                    var trial=drape[i]+h*drift[i];
                    if(i%Columns!=0)trial=Vector3.Lerp(trial,drape[i-1]+Vector3.ClampMagnitude(trial-drape[i-1],.026f),.65f);
                    var relative=trial-pin;
                    const float limit=.031f;
                    drape[i]=pin+Vector3.ClampMagnitude(relative,limit);
                    // A constrained fabric panel cannot store outward stretch
                    // velocity. Remove it relative to its moving anchor while
                    // keeping lateral sway and inward release intact.
                    if(relative.sqrMagnitude>limit*limit){
                        var outward=relative.normalized;
                        float escape=Vector3.Dot(drift[i]-drift[i-Columns],outward);
                        if(escape>0)drift[i]-=outward*escape;
                    }
                }
            }
            }
            // Each fabric vertex is bound once. Integrate the coupled grid above
            // before interpolating its immutable cells into disjoint ranges.
            fabricWorkers=fabric.Count>=3200?meshWorkers:1;
            nextFabric=0;
            if(fabricWorkers==1)DrapeRange(0);
            else meshTeam.For(fabricWorkers,fabricTask??(fabricTask=DrapeRange));
        }
        int fabricWorkers,nextFabric;
        Action<int> fabricTask;
        void DrapeRange(int batch){
            // The two contact capsules are invariant for this cloth step.
            var knee0=engaged?DressedKnee(0):Vector3.zero;
            var knee1=engaged?DressedKnee(1):Vector3.zero;
            var ankle0=engaged?DressedAnkle(0):Vector3.zero;
            var ankle1=engaged?DressedAnkle(1):Vector3.zero;
            var hip0=engaged?Joint(15)+Pelvis(0):Vector3.zero;
            var hip1=engaged?Joint(9)+Pelvis(1):Vector3.zero;
            const int block=256;
            // Expensive leg contacts concentrate at the hem. Claim disjoint
            // blocks so a late worker cannot strand the other lanes.
            for(;;){
                int first=fabricWorkers==1?0:System.Threading.Interlocked.Add(ref nextFabric,block)-block;
                if(first>=fabric.Count)break;
                int end=fabricWorkers==1?fabric.Count:Mathf.Min(first+block,fabric.Count);
                DrapeBlock(first,end,knee0,knee1,ankle0,ankle1,hip0,hip1);
                if(fabricWorkers==1)break;
            }
        }
        void DrapeBlock(int first,int stop,Vector3 knee0,Vector3 knee1,Vector3 ankle0,Vector3 ankle1,Vector3 hip0,Vector3 hip1){
            var shin0=ankle0-knee0;var shin1=ankle1-knee1;
            var upper0=hip0-knee0;var upper1=hip1-knee1;
            var inv0=new Vector2(1/Mathf.Max(.001f,shin0.sqrMagnitude),1/Mathf.Max(.001f,upper0.sqrMagnitude));
            var inv1=new Vector2(1/Mathf.Max(.001f,shin1.sqrMagnitude),1/Mathf.Max(.001f,upper1.sqrMagnitude));
            for(int index=first;index<stop;index++){
                var m=fabric[index];
                int k=m.cell,j=m.vertex;
                // The front and rear panels normally use a single sheet.
                Vector3 p00,p01,p10,p11;
                if(m.back==0||m.back==1){
                    if(m.back==1)k+=Sheet;
                    p00=drape[k];p01=drape[k+1];
                    p10=drape[k+Columns];p11=drape[k+Columns+1];
                }else{
                    p00=Vector3.LerpUnclamped(drape[k],drape[k+Sheet],m.back);
                    p01=Vector3.LerpUnclamped(drape[k+1],drape[k+Sheet+1],m.back);
                    p10=Vector3.LerpUnclamped(drape[k+Columns],drape[k+Columns+Sheet],m.back);
                    p11=Vector3.LerpUnclamped(drape[k+Columns+1],drape[k+Columns+Sheet+1],m.back);
                }
                var a=Vector3.LerpUnclamped(p00,p01,m.u);
                var b=Vector3.LerpUnclamped(p10,p11,m.u);
                float scale=m.influence;
                var d=Vector3.LerpUnclamped(a,b,m.v)*scale;
                // Broad wraps need slack between the legs instead of a taut
                // diagonal across the knees. Dissipate folds as the stride opens.
                if(m.slack>0){
                    float wave=m.phase+1.8f*turnLag+flow;
                    float fold=Mathf.Sin(wave)+.34f*Mathf.Sin(2*wave+.7f);
                    float slack=m.slack*(1-.53f*moveWeight);
                    d.y-=slack*(.052f+.012f*fold);
                    d.z+=(2*m.back-1)*slack*(.016f+.012f*fold);
                    normals[j].x-=slack*.42f*Mathf.Cos(wave);
                }
                d.y=FabricFloor(d.y,points[j].y);
                d.z=Mathf.Clamp(d.z,-.054f+.04f*m.back,.018f+.062f*m.back);
                // Lose inward travel near a passing knee or shin. Preserve
                // the silhouette of any panel already closer than the radius.
                if(engaged&&m.weight>.06f&&rest[j].y<.84f){
                    for(int side=0;side<2;side++){
                        var start=side==0?knee0:knee1;
                        bool shin=rest[j].y<.48f;
                        var line=shin?(side==0?shin0:shin1):(side==0?upper0:upper1);
                        var inv=side==0?inv0:inv1;
                        float u=Mathf.Clamp01(Vector3.Dot(points[j]-start,line)*(shin?inv.x:inv.y));
                        var delta=points[j]-start-line*u;
                        float radius=rest[j].y<.48f?.081f:.109f;
                        if(delta.sqrMagnitude>radius*radius*2.25f)continue;
                        float distance=delta.magnitude;
                        var normalOut=delta/Mathf.Max(.001f,distance);
                        float lost=Mathf.Min(0,Vector3.Dot(normalOut,d)+Mathf.Max(0,distance-radius));
                        d-=normalOut*lost;
                    }
                }
                points[j]+=d;
                var n=normals[j];
                var dx=Vector3.LerpUnclamped(p01-p00,p11-p10,m.v);
                n.x-=scale*15.84f*Vector3.Dot(dx,n);
                n.y+=scale*15*Vector3.Dot(b-a,n);
                normals[j]=n.normalized;
            }
        }
        void Deform(float dt,int flash){
            foreach(int i in shoulderDetail){
                // Bone 32 is the right clavicle on this rig. The binding
                // flexes during a forward thrust, with up to 37 mm of play.
                var delta=PoseAnchor(pose[32].MultiplyPoint3x4(rest[i]),32,rest[i])-points[i];
                float w=.037f/Mathf.Sqrt(.037f*.037f+delta.sqrMagnitude);
                points[i]+=w*delta;
                normals[i]=Vector3.LerpUnclamped(normals[i],pose[32].MultiplyVector(normal[i]),w).normalized;
            }
            foreach(var strand in beardBlend){
                int i=strand.vertex;
                // Limit the pull during an axe swing so the tip stays on the chest.
                var delta=PoseAnchor(pose[headIndex].MultiplyPoint3x4(rest[i]),headIndex,rest[i])-points[i];
                float loose=1-strand.weight;
                const float length=.16f;
                float weight=strand.weight*length/Mathf.Sqrt(length*length+loose*loose*delta.sqrMagnitude);
                points[i]+=delta*weight;
                normals[i]=Vector3.LerpUnclamped(normals[i],pose[headIndex].MultiplyVector(normal[i]),weight).normalized;
            }
            if(braidEdges.Count>0){
                // A folded braid can have correct edge lengths but reversed
                // edges. Preserve its local direction as the head turns, with
                // stronger corrections wherever neighbouring edges fold back.
                var head=pose[headIndex];
                if(dynamicPose)head=skull*head;
                if(braidFrame==null||braidFrame.Length!=braidEdges.Count)braidFrame=new Vector3[braidEdges.Count];
                for(int i=0;i<braidFrame.Length;i++)braidFrame[i]=head.MultiplyVector(braidEdges[i].axis);
                for(int pass=0;pass<4;pass++)for(int i=0;i<braidFrame.Length;i++){
                    var e=braidEdges[i];
                    ref var a=ref points[e.a];ref var b=ref points[e.b];
                    var axis=braidFrame[i];
                    var delta=b-a;
                    float strength=Vector3.Dot(axis,delta)<.5f*axis.sqrMagnitude?.31f:.13f;
                    var stepAlong=Vector3.ClampMagnitude(axis-delta,.021f)*strength;
                    a-=stepAlong;b+=stepAlong;
                }
            }
            if(blood<=0&&flash==0)wear=Vector3.zero;
            if(dt>0){
                float speed=Mathf.Clamp(velocity,-1,1);
                if(dt>.12f){clothSway=default;lastSpeed=speed;}
                clothSway.Push((speed-lastSpeed)*19f);
                lastSpeed=speed;
                clothSway.Step(engaged?.011f*turn-.09f*driveState:0,19,11,dt);
                flow=Mathf.Clamp(clothSway.value,-1.35f,1.35f);
            }
            float breath=(.0035f+.001f*effort)*inhale;
            float throb=.15f+.85f*effort;
            var jaw=pose[headIndex].MultiplyVector(new Vector3(0,-.0041f,-.001f))*Mathf.Clamp01(flash*.14f+throb*.39f+.13f*inhale+.30f*exhale);
            var brow=pose[headIndex].MultiplyVector(new Vector3(0,-.0025f*throb-.0014f*focusLoad+.0016f*Mathf.Clamp01(flash*.2f),-.001f));
            foreach(var m in motion){
                float pull=flow*(.015f*m.hem+.009f*m.beard);
                points[m.i]+=jaw*m.jaw+brow*m.brow+new Vector3(-pull,Mathf.Abs(pull)*.32f+breath*m.breath*.54f,-breath*m.breath-pull*m.side*.32f);
            }
            if(!sourcePose)RelaxFabric(dt);
            if(beltHook>=0)HangChain();
            for(int pass=0;pass<(ultra?2:1);pass++)foreach(var e in straps){
                ref var a=ref points[e.i];ref var b=ref points[e.j];
                float x=b.x-a.x,y=b.y-a.y,z=b.z-a.z,d=x*x+y*y+z*z;
                if(d<=e.limit*e.limit)continue;
                float correction=(1-e.limit/Mathf.Sqrt(d))*(pass==0?.87f:.75f);
                float wa=correction*e.weight,wb=correction-wa;
                a.x+=x*wa;a.y+=y*wa;a.z+=z*wa;b.x-=x*wb;b.y-=y*wb;b.z-=z*wb;
            }
            if(!sourcePose&&fieldBody==null)RestrainPanels();
            foreach(var pair in seams){
                int duplicate=pair.x,canonical=pair.y;
                points[duplicate]=points[canonical];
                // UV islands that shared a smooth bind normal must keep the
                // same shading direction after cloth/strap deformation.
                // Do not weld intentionally hard edges or armor creases.
                if(Vector3.Dot(normal[duplicate],normal[canonical])>.995f){
                    var shared=PoseNormal(normals[canonical],normal[canonical]);
                    normals[canonical]=normals[duplicate]=shared;
                }
            }
        }
        void ReleaseViews(){
            menpo?.Release();
            old?.Dispose();drawn?.Dispose();foreach(var t in large)if(t)Object.Destroy(t);
        }
    }
}
