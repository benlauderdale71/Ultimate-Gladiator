using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Gladiators
{
    // The v10 rig stores affine skin matrices in model space. Preserve the small
    // non-uniform limb stretches instead of decomposing them into bone rotations.
    internal sealed partial class FighterView : IDisposable
    {
        public readonly Transform root;
        public readonly Fighter fighter;
        readonly Mesh mesh;
        readonly Material skin;
        readonly Shader basicShader,detailShader;
        readonly Vector4 complexion;
        internal bool SurfaceReady {get;private set;}
        internal bool Curved => skin.shader==detailShader;
        void ReadAnatomy(out Color32[] colors,out Vector4[] field){
            using(var r=DesktopAssets.Reader("Anatomy"+fighter.Rig)){
                int n=rest.Length;
                if(r.ReadInt32()!=0x31424f41||r.ReadInt32()!=n||r.BaseStream.Length!=8+2*n)
                    throw new InvalidDataException("Surface data for "+fighter.title);
                colors=new Color32[n];
                byte[] edges;
                using(var artist=DesktopAssets.Reader("Ridges")){
                    if(artist.ReadInt32()!=0x31524757)throw new InvalidDataException("Ridge format");
                    artist.BaseStream.Position=4+fighter.Rig*4;
                    int start=artist.ReadInt32(),end=artist.ReadInt32();
                    if(end-start!=n)throw new InvalidDataException("Ridge count for "+fighter.title);
                    artist.BaseStream.Position=start;
                    edges=artist.ReadBytes(n);
                    if(edges.Length!=n)throw new EndOfStreamException("Ridge data");
                }
                int recessed=0,thin=0;
                for(int i=0;i<n;i++){
                    byte cavity=r.ReadByte(),transmission=r.ReadByte();
                    if(cavity>38)recessed++;
                    if(transmission>18)thin++;
                    colors[i]=new Color32(cavity,transmission,255,edges[i]);
                }
                // UV island boundaries can have incompatible normals. Both
                // copies must contribute exactly zero to the curved edge.
                foreach(var seam in seams){
                    var c=colors[seam.y];
                    c.b=0;
                    colors[seam.x]=colors[seam.y]=c;
                }
                mesh.colors32=colors;
                // Unpack the octahedral directions before interpolation. Interpolating
                // the packed values would produce discontinuities at the lower pole.
                using(var input=DesktopAssets.Reader("Visibility")){
                    if(input.ReadInt32()!=0x31534956)throw new InvalidDataException("Visibility format");
                    input.BaseStream.Position=4+fighter.Rig*4;
                    int start=input.ReadInt32(),end=input.ReadInt32();
                    if(end-start!=4*n||end>input.BaseStream.Length)throw new InvalidDataException("Visibility count "+fighter.title);
                    input.BaseStream.Position=start;
                    field=new Vector4[n];
                    for(int i=0;i<n;i++){
                        float x=input.ReadByte()*(2f/255)-1,y=input.ReadByte()*(2f/255)-1;
                        float z=1-Mathf.Abs(x)-Mathf.Abs(y);
                        float fold=Mathf.Max(0,-z);
                        var axis=new Vector3(x-Mathf.Sign(x)*fold,y-Mathf.Sign(y)*fold,z);
                        float occlusion=input.ReadByte()/255f;
                        axis*=occlusion*occlusion/Mathf.Max(.001f,axis.magnitude);
                        field[i]=new Vector4(axis.x,axis.y,axis.z,(input.ReadByte()-128)/127f);
                    }
                    foreach(var seam in seams)field[seam.x]=field[seam.y];
                    mesh.SetUVs(3,field);
                }
                SurfaceReady=recessed>100&&thin>50;
            }
        }
        readonly Texture2D[] maps = new Texture2D[3];
        readonly Transform[] sockets = new Transform[4];
        readonly Matrix4x4[] pose;
        readonly Vector3[] rest, normal, points, normals;
        readonly byte[] joints, weights;
        readonly int bones;
        readonly Equipment gear;
        int clip = -1;
        Task pendingSkin;
        readonly Action skinJob;
        float skinDelta;
        int skinFlash;
        float progress;

        static BinaryReader Read(string key)
        {
            var bytes = Resources.Load<TextAsset>(key);
            if (bytes == null) throw new InvalidDataException("Missing resource " + key);
            return new BinaryReader(new MemoryStream(bytes.bytes, false));
        }

        static Vector3 Point(BinaryReader r)
        {
            return new Vector3(r.ReadSingle(), r.ReadSingle(), -r.ReadSingle());
        }

        // Apply before building normals, surface constraints, hair guides
        // and both render LODs. The registered surface uses the game's
        // original UV topology, so no per-frame scan pass is needed.
        internal int FittedVertices {get;private set;}
        Vector3[] scanDelta;
        void FitScan(){
            scanDelta=new Vector3[rest.Length];
            using(var r=DesktopAssets.Reader("ScanFit")){
                if(r.ReadInt32()!=0x31544946)throw new InvalidDataException("Scan fit format");
                r.BaseStream.Position=4+fighter.Rig*4;
                int start=r.ReadInt32(),end=r.ReadInt32();
                if(start<88||end-start!=6*rest.Length||end>r.BaseStream.Length)
                    throw new InvalidDataException("Scan fit "+fighter.title);
                r.BaseStream.Position=start;
                for(int i=0;i<rest.Length;i++){
                    var d=new Vector3(r.ReadSByte(),r.ReadSByte(),-r.ReadSByte());
                    var n=new Vector3(r.ReadSByte(),r.ReadSByte(),-r.ReadSByte());
                    if(d.sqrMagnitude>0)FittedVertices++;
                    scanDelta[i]=d*(1f/8000);
                    rest[i]+=scanDelta[i];
                    if(n.sqrMagnitude>0)normal[i]=(normal[i]+n*(1f/192)).normalized;
                }
            }
        }

        public FighterView(Fighter data, Transform parent)
        {
            fighter = data;
            balance=WarriorPosture.For(data.number);
            carriage=FitCarriage();
            cut=Pattern.Load(data.Rig).ForFighter(data);style=MovementStyle.Load(data.Rig);standby=new Combatant(data,1);
            skinJob=SolveMesh;
            root = new GameObject(data.title).transform;
            root.SetParent(parent, false);
            mesh = new Mesh { name=data.title };
            mesh.MarkDynamic();
            int[] triangles;Vector2[] uv;Color32[] colors;Vector4[] visibility;
            using (var r = Read("Models/" + data.Rig)) {
                if (r.ReadUInt32()!=0x31574247) throw new InvalidDataException("Mesh format");
                int count = r.ReadInt32();
                bones = r.ReadInt32();
                int indexCount = (r.ReadInt32()-count*40)/2;
                rest = new Vector3[count]; normal = new Vector3[count];
                points = new Vector3[count]; normals = new Vector3[count];
                uv = new Vector2[count];
                for (int i=0; i<count; ++i) rest[i]=Point(r);
                for (int i=0; i<count; ++i) normal[i]=Point(r);
                for (int i=0; i<count; ++i) uv[i]=new Vector2(r.ReadSingle(),1-r.ReadSingle());
                joints = r.ReadBytes(4*count);
                weights = r.ReadBytes(4*count);
                triangles = new int[indexCount];
                for (int i=0; i<indexCount; i+=3) {
                    triangles[i]=r.ReadUInt16();
                    triangles[i+2]=r.ReadUInt16();
                    triangles[i+1]=r.ReadUInt16();
                }
                FitScan();
                FitPhysique();
                // The Musketeer's right boot crosses the scan midpoint by
                // 18 mm. Keep its tip on the same side as its ankle before
                // charting the leg rings, contact patches and skin weights.
                if(data.number==40)for(int i=0;i<count;i++){
                    var p=rest[i];
                    if(p.y<.32f && p.x<.045f)
                        rest[i].x-=.027f*Ramp(.32f,.23f,p.y)*Ramp(-.091f,-.003f,p.x);
                }
                PrepareSurface(triangles);
                mesh.vertices=rest;
                mesh.normals=normal;
                mesh.uv=uv;
                mesh.SetUVs(1,rest);
                mesh.triangles=triangles;
                mesh.SetUVs(2,normal);
                ReadAnatomy(out colors,out visibility);
                for (int i=0; i<3; ++i) {
                    var tex=maps[i]=new Texture2D(2,2,TextureFormat.RGB24,true,i!=0);
                    if (!tex.LoadImage(r.ReadBytes(r.ReadInt32()),true)) throw new InvalidDataException(data.title);
                    tex.anisoLevel=4;
                    tex.filterMode=FilterMode.Trilinear;
                    tex.wrapMode=TextureWrapMode.Clamp;
                }
            }
            RefineMesh(triangles,uv,colors,visibility);BindPlates();
            bodyFilter=root.gameObject.AddComponent<MeshFilter>();
            bodyFilter.sharedMesh=mesh;
            basicShader=Resources.Load<Shader>("Forge");
            if(SystemInfo.supportsTessellationShaders){
                var detail=Resources.Load<Shader>("Sculpt");
                if(detail&&detail.isSupported)detailShader=detail;
            }
            skin=new Material(basicShader);
            skin.mainTexture=maps[0]; skin.SetTexture("_Detail",maps[1]); skin.SetTexture("_Metal",maps[2]);
            visual=root.gameObject.AddComponent<MeshRenderer>();
            visual.sharedMaterial=skin;

            int[] atlas={0,6,1,3,6,0,0,2,7,0,7,2,0,1,6,0,1,2,5,4};
            float[] relief={.97f,.73f,.8f,1.22f,1,1.12f,.86f,.71f,.91f,1.17f,.84f,1.02f,.91f,1.14f,.89f,.98f,.82f,.59f,.53f,.68f};
            complexion=new Vector4(atlas[data.Rig]%4,atlas[data.Rig]/4,relief[data.Rig],0);
            MakeShoes();
            BindSurface();
            pose=new Matrix4x4[bones+4];
            LoadPerformance();
            // Scale one complete left/right cycle in the fighter's local
            // metres. A clipped running cadence made the weight transfer
            // abrupt even at an ordinary 1.2 m/s approach. Preserve short
            // advances for the shuffling and point-led guards.
            float strideReach=2*balance.step/balance.cadence;
            float advance=carriage.advance;
            float cycle=1.17f+.38f*(strideReach-.728f)-.115f*advance;
            WalkMetres=Mathf.Clamp(cycle,1.09f-.10f*advance,1.215f);
            scanDelta=null;
            MapBody();
            Sample(0,0,1);
            string[] names={"Left hand","Right hand","Weapon","Shield"};
            for(int k=0;k<4;++k) {
                sockets[k]=new GameObject(names[k]).transform;
                sockets[k].SetParent(root,false);
            }
            Tailor();Dress();CutCuffs();BuildAnatomy();CutUnderlayers();
            gear=new Equipment(data.Rig,sockets[0],sockets[1],data.number,data.cloth);
            gear.Bind(pose[bones+2].GetColumn(3).y>.01f?sockets[2]:null,
                      pose[bones+3].GetColumn(3).y>.01f?sockets[3]:null);
            if(data.bespoke)
                fieldBody=new FieldBody(this);
            Animate(0,0,1,0);
        }

        public void Animate(int next, float phase, float dt, int flash,bool overlap=false)
        {
            Sample(next,phase,dt);
            PositionBody(dt);
            SeatCarbine();
            SeatKnife();
            for(int k=0;k<4;++k) {
                var m=pose[bones+k];
                sockets[k].localPosition=m.GetColumn(3);
                Vector3 forward=m.GetColumn(2), up=m.GetColumn(1);
                if(forward.sqrMagnitude>.0001f && Vector3.Cross(up,forward).sqrMagnitude>.0001f)
                    sockets[k].localRotation=Quaternion.LookRotation(forward,up);
            }
            int action=clip;
            if(clip==12||clip==13){
                var keys=fighter.combos[clip-12].keys;
                action=4+"asdef".IndexOf(keys[keys.Length-1]);
            }
            gear.dropped=lostWeapon;
            gear.Pose(action,phase);
            if(fighter.Rig==2){
                var head=pose[headIndex];var chest=pose[3];
                if(dynamicPose){head=skull*head;chest=upper*chest;}
                gear.FitKit(head,chest,dynamicPose?upper*pose[0]:pose[0],!illustrated&&!classic,dt);
            }
            if(!BeginPose(phase,dt,flash))return;
            skinDelta=dt;skinFlash=flash;
            if(waitForPair)return;
            SkinFrame(overlap);
        }
        internal bool waitForPair;
        internal void SkinFrame(bool overlap){
            if(overlap){pendingSkin=Task.Run(skinJob);return;}
            SolveMesh();
            Upload();
        }

        // Only the two independent arrays of fighter vertices run concurrently.
        // Finish the worker before reading its surface or beginning another pose.
        internal void FinishPose(){
            var job=pendingSkin;
            if(job==null)return;
            pendingSkin=null;
            job.GetAwaiter().GetResult();
            Upload();
        }
        // Blended bone matrices are generally not orthogonal. Transform
        // shading directions with their inverse transpose (cofactor form)
        // rather than the position matrix; keep a finite fallback at singular poses.
        static Vector3 SkinNormal(Matrix4x4 m,Vector3 n){
            Vector3 a=m.GetColumn(0),b=m.GetColumn(1),c=m.GetColumn(2);
            var x=Vector3.Cross(b,c);var y=Vector3.Cross(c,a);var z=Vector3.Cross(a,b);
            float determinant=Vector3.Dot(a,x);
            if(Mathf.Abs(determinant)<1e-6f)return PoseNormal(m.MultiplyVector(n),n);
            var transformed=x*n.x+y*n.y+z*n.z;
            if(determinant<0)transformed=-transformed;
            return PoseNormal(transformed,n);
        }
        void SolveMesh(){
            var shape=sourcePose?rest:dressed;
            for(int i=0;i<rest.Length;i++){
                // Sum influences once, then transform the entire local frame.
                int start=i*4;
                Matrix4x4 m=default;
                bool rigid=false;
                for(int j=start;j<start+4;j++){
                    if(weights[j]==0)continue;
                    ref readonly var a=ref pose[joints[j]];
                    if(weights[j]==255){m=a;rigid=true;break;}
                    float w=weights[j]*(1f/255f);
                    m.m00+=a.m00*w;m.m01+=a.m01*w;m.m02+=a.m02*w;m.m03+=a.m03*w;
                    m.m10+=a.m10*w;m.m11+=a.m11*w;m.m12+=a.m12*w;m.m13+=a.m13*w;
                    m.m20+=a.m20*w;m.m21+=a.m21*w;m.m22+=a.m22*w;m.m23+=a.m23*w;
                }
                points[i]=m.MultiplyPoint3x4(shape[i]);
                // Single-bone rigid vertices keep their cheaper authored path.
                normals[i]=rigid?PoseNormal(m.MultiplyVector(normal[i]),normal[i]):SkinNormal(m,normal[i]);
            }
            ShapeLimbs();
            if(engaged){
                MeasureFeet();
                Plant(0,skinDelta);Plant(1,skinDelta);
            }
            ApplyBody();FitCuffs();
            Deform(skinDelta,skinFlash);
            // Resolve both sleeves against the barrel in the final gun frame,
            // before the renderer chooses a surface or welds duplicate UVs.
            if(gear.RifleActive&&!sourcePose){
                var gun=pose[bones+2];var local=gun.inverse;
                foreach(int i in wrists){
                    var q=local.MultiplyPoint3x4(points[i]);
                    if(q.z>-.166f||q.z<-.459f)continue;
                    float depth=Ramp(-.166f,-.21f,q.z)*Ramp(-.459f,-.387f,q.z);
                    var away=new Vector2(q.x,q.y-.084f);
                    float distance=away.magnitude;
                    if(distance<.048f){
                        var outward=distance>.00001f?away/distance:Vector2.down;
                        var delta=outward*(.048f-distance)*depth;
                        points[i]+=gun.MultiplyVector(new Vector3(delta.x,delta.y,0));
                    }
                }
            }
            if(bindPoints!=null&&!sourcePose&&!classic&&clip!=11){
                ClearGround(0);ClearGround(1);
            }
            FitUnderlay();
            if(FullSurface&&!(waitForPair&&fieldBody!=null))ResolveSurface();
            MeasureFeet();
            PoseShoes();
        }
        // Linear dye target with strength, then reflection tint for the metal.
        static readonly Vector4[] pigments={
            new Vector4(.64f,.053f,.022f,.48f),new Vector4(.68f,.039f,.035f,.48f),
            new Vector4(.246f,.283f,.135f,.41f),new Vector4(.041f,.15f,.33f,.49f),
            new Vector4(.48f,.045f,.057f,.39f),new Vector4(.113f,.171f,.24f,.28f),
            new Vector4(.72f,.029f,.018f,.52f),new Vector4(.67f,.26f,.034f,.36f),
            new Vector4(.86f,.27f,.012f,.39f),new Vector4(.039f,.38f,.39f,.46f),
            new Vector4(.88f,.40f,.018f,.41f),new Vector4(.112f,.192f,.24f,.26f),
            new Vector4(.036f,.25f,.36f,.45f),new Vector4(.045f,.24f,.13f,.52f),
            new Vector4(.57f,.034f,.024f,.51f),new Vector4(.63f,.049f,.031f,.48f),
            new Vector4(.034f,.129f,.39f,.48f),new Vector4(.63f,.371f,.076f,.34f),
            new Vector4(.57f,.031f,.047f,.48f),new Vector4(.077f,.147f,.346f,.49f)
        };
        void BindSurface(){
            int id=fighter.Rig;
            bool bronze=id==0||id==6||id==8||id==9||id==10;
            skin.SetVector("_Pigment",pigments[id]);
            skin.SetFloat("_ShoeCut",shoeCut);
            if(bindPoints!=null){
                SetSoleFrame();
            }
            skin.SetVector("_Alloy",bronze?new Vector4(1.4f,.99f,.59f,.7f):
                id==2?new Vector4(.72f,.84f,.96f,.82f):new Vector4(.83f,.99f,1.22f,.58f));
            skin.SetVector("_Eyes",eyes);
            skin.SetFloat("_OtherEye",otherEye);
            skin.SetFloat("_Fighter",fighter.Rig);BindLoom(skin);
            int tile=portrait[id];
            skin.SetVector("_PortraitTile",new Vector4((tile%2)*.5f,(tile/2)*.5f,0,0));
            skin.SetVector("_Complexion",complexion);
        }
        // Use the rendered boot endpoints for original costumes. The Spartan
        // hides the generic glove under a separately articulated palm.
        internal bool GuardInRange(){
            if(fieldBody!=null)return fieldBody.Supported();
            for(int s=0;s<2;s++){
                float heading=SoleAngle(s);
                if(!(heading>-37&&heading<43))return false;
                float angle=HeroOn?Vector3.Angle(wristCenter[s]-elbows[s],palmAxis[s]):
                    Vector3.Angle(-SleeveAxis(s),gear.PalmBack(s));
                if(!(angle<57))return false;
            }
            return true;
        }
        internal string FitReport(){
            string report=fighter.number+" "+fighter.title;
            if(fieldBody!=null)return report+fieldBody.Measurements();
            for(int side=0;side<2;side++){
                if(HeroOn){
                    report+=$" | yaw={SoleAngle(side):F0} bend={Vector3.Angle(wristCenter[side]-elbows[side],palmAxis[side]):F0}";
                    continue;
                }
                var grip=sockets[1-side];
                var back=gear.PalmBack(side);
                var axis=grip.localRotation*Vector3.up;
                var rail=SleeveAxis(side);
                var hip=Joint(side==0?15:9);
                var heel=hingeAnkle[side]+support[side].ankle;
                report+=$" | {hip:F2}/{hingeKnee[side]:F2}/{heel:F2} yaw={SoleAngle(side):F0} hand={grip.localPosition:F2} up={axis:F2} rail={rail.normalized:F2} bend={Vector3.Angle(-rail,back):F0}";
            }
            return report;
        }
        void Upload(){
            if(fieldBody!=null){if(bindPoints!=null)fieldBody.Update(this);return;}
            UploadShoes();
            UpdateClothes();DrapeMantle();UploadCuffs();
            // Preserve the refined body for instant gear and source-pose
            // changes even while the equipped Spartan hides its renderer.
            Comb(skinFlash);
            if(shikoro)FitNeckGuard();
            if(plates!=null)foreach(var guard in plates)guard.Fit(FullSurface?surfacePoints:points);
            Mesh target=FullSurface?refined:mesh;
            if(bodyFilter.sharedMesh!=target)bodyFilter.sharedMesh=target;
            target.SetVertices(FullSurface?surfacePoints:points);target.SetNormals(FullSurface?surfaceNormals:normals);
            target.bounds=new Bounds(Vector3.up,new Vector3(5,4,4));
            skin.SetFloat("_Impact",Mathf.Clamp01(skinFlash*.22f));
        }
        public void Dispose()
        {
            fieldBody?.Release();
            ReleaseViews();
            ReleaseShoes();
            ReleaseSpartan();ReleaseMantle();ReleaseClothes();Object.Destroy(bracers);
            ReleaseFibres();
            gear.Dispose();
            Object.Destroy(root.gameObject);
            Object.Destroy(skin);
            if(plates!=null)foreach(var guard in plates)Object.Destroy(guard.mesh);
            if(shikoro)Object.Destroy(shikoro);
            if(enamel)Object.Destroy(enamel);
            Object.Destroy(refined);
            Object.Destroy(mesh);
            foreach(var tex in maps) Object.Destroy(tex);
        }
    }
}
