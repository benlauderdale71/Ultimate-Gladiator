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
        bool[] sashVertices;
        int[] hiddenBase,hiddenDetail;
        bool concealedOrnament;
        // Isolate the detached sash finial by connectivity in the bind pose.
        // Weld UV seams for the traversal only. Never cut the sleeve itself.
        void IndexOrnament(int[] triangles){
            var parents=new int[rest.Length];
            var map=new System.Collections.Generic.Dictionary<Vector3Int,int>();
            int Root(int i){
                while(parents[i]!=i){parents[i]=parents[parents[i]];i=parents[i];}
                return i;
            }
            int anchor=-1;
            for(int i=0;i<rest.Length;i++){
                var p=rest[i];var key=Vector3Int.RoundToInt(p*1000);
                if(!map.TryGetValue(key,out int first))map[key]=first=i;
                parents[i]=first;
                if(p.x<-.152f&&p.y>1.50f&&(anchor<0||p.y>rest[anchor].y))anchor=i;
            }
            if(anchor<0)return;
            for(int i=0;i<triangles.Length;i+=3){
                int root=Root(triangles[i]);
                parents[Root(triangles[i+1])]=root;
                parents[Root(triangles[i+2])]=root;
            }
            int part=Root(anchor),count=0;
            for(int i=0;i<rest.Length;i++)if(Root(i)==part){
                if(rest[i].y<1.31f||rest[i].x>-.09f)return;
                count++;
            }
            if(count<100||count>1200)return;
            sashVertices=new bool[rest.Length];
            for(int i=0;i<rest.Length;i++)sashVertices[i]=Root(i)==part;
        }
        readonly Material skin;
        readonly Shader basicShader,detailShader,motionShader;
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
        internal bool CarriesShield=>gear.HasShield;
        readonly Equipment gear;
        int clip = -1;
        bool pendingSkin;
        readonly Action<int> skinJob;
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
            skinJob=_=>SolveMesh();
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
                if(data.number==38)IndexOrnament(triangles);
                PrepareSurface(triangles);
                mesh.vertices=rest;
                mesh.normals=normal;
                mesh.uv=uv;
                mesh.SetUVs(1,rest);
                mesh.triangles=triangles;
                mesh.SetUVs(2,normal);
                ReadAnatomy(out colors,out visibility);
                // The field model brings its own maps. Its donor is permanently
                // hidden, but its bind geometry and motion are still required.
                if(!data.bespoke)for (int i=0; i<3; ++i) {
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
                var motion=Resources.Load<Shader>("MotionFighter");
                if(motion&&motion.isSupported)motionShader=motion;
            }
            skin=new Material(basicShader);
            if(!data.bespoke){
                skin.mainTexture=maps[0]; skin.SetTexture("_Detail",maps[1]); skin.SetTexture("_Metal",maps[2]);
            }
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
            GroupSkin();
            Animate(0,0,1,0);
        }

        public void Animate(int next, float phase, float dt, int flash,bool overlap=false)
        {
            gear.ReleaseRim();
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
                // Skinning can run on a worker after paired contact and planting.
                // Cache the uncorrected belt only as a fallback for source poses.
                beltFrame=dynamicPose?upper*pose[0]:pose[0];
                if(fieldBody!=null||illustrated||classic)
                    gear.FitKit(default,default,default,false,dt);
            }
            if(!BeginPose(phase,dt,flash))return;
            skinDelta=dt;skinFlash=flash;
            if(waitForPair)return;
            SkinFrame(overlap);
        }
        internal bool waitForPair;
        internal PairWork pair;
        internal bool grasping;
        internal ImpactKind fallKind;
        FighterView pairedTarget;
        readonly Vector3[] sleeveBones=new Vector3[18];
        // CMU 18/19 resisted pulls. See work/unity/BakePairedPull.cjs for
        // source windows and units. Both actors share one interpolation clock.
        static readonly short[,] pullKeys={
        // Begin paired capture
            {-2,-1,0,8,-18,7,1,1,0,0,4,-3,1,0},
            {-6,-4,1,31,-70,36,2,4,1,-1,17,-21,-2,-1},
            {-11,-8,2,58,-131,72,2,8,1,-1,35,-58,-12,-1},
            {-16,-12,2,69,-174,82,1,12,-1,-1,65,-94,-16,-1},
            {-20,-16,3,53,-199,67,-3,17,-3,0,117,-131,-9,1},
            {-23,-19,3,5,-209,35,-7,23,-7,2,166,-189,-5,4},
            {-25,-22,3,-66,-208,11,-13,31,-13,4,181,-242,-15,6},
            {-28,-24,2,-163,-193,33,-19,40,-19,5,165,-256,-39,6},
            {-32,-23,1,-279,-162,80,-24,42,-28,5,122,-240,-62,6},
            {-35,-20,-1,-387,-127,114,-29,42,-38,6,48,-236,-89,6},
            {-40,-15,-2,-470,-98,171,-34,42,-38,7,-4,-267,-104,7},
            {-42,-8,-2,-520,-76,271,-37,42,-38,9,-13,-316,-72,7},
            {-42,-1,-3,-545,-59,355,-37,42,-38,10,-11,-362,1,4},
            {-42,6,-3,-555,-50,405,-34,42,-38,10,-9,-390,95,0},
            {-42,12,-3,-551,-54,434,-28,42,-38,9,-11,-393,185,-3},
            {-42,15,-4,-531,-60,443,-21,42,-38,7,-26,-379,246,-4},
            {-42,16,-5,-509,-60,443,-16,42,-38,5,-46,-362,271,-4},
            {-1,1,1,-16,-18,-20,2,0,0,0,4,-6,4,0},
            {-3,4,2,-59,-68,-83,8,2,-2,-1,19,-19,9,0},
            {-5,5,4,-103,-128,-179,15,5,-5,-2,32,-24,-6,0},
            {-8,2,6,-126,-178,-277,19,8,-9,-2,23,-29,-42,-1},
            {-11,-2,7,-135,-224,-344,21,13,-12,-1,2,-51,-70,-1},
            {-15,-9,8,-136,-268,-370,21,17,-12,0,-17,-79,-79,-4},
            {-18,-17,9,-129,-310,-363,19,21,-11,0,-53,-98,-72,-8},
            {-22,-25,10,-103,-359,-342,18,25,-8,1,-89,-107,-79,-11},
            {-25,-30,11,-65,-410,-342,18,29,-7,2,-94,-113,-117,-14},
            {-28,-34,12,-30,-445,-359,19,34,-6,2,-92,-115,-140,-17},
            {-31,-36,13,0,-476,-369,20,38,-4,1,-113,-112,-140,-19},
            {-34,-38,13,22,-500,-364,22,42,-4,0,-150,-102,-133,-19},
            {-38,-38,13,35,-500,-345,25,42,-4,-1,-190,-91,-113,-19},
            {-42,-38,13,45,-500,-328,28,42,-3,-3,-224,-82,-96,-18},
            {-42,-38,12,41,-500,-307,32,42,-3,-5,-245,-74,-77,-16},
            {-42,-38,11,18,-500,-280,35,42,-4,-7,-251,-69,-36,-13},
            {-42,-38,10,-4,-500,-266,38,42,-5,-9,-250,-68,4,-11},
            {0,-1,1,8,-13,-6,-1,0,0,0,-5,0,32,0},
            {1,-1,2,34,-49,-24,-3,0,0,0,-21,-5,97,0},
            {0,0,4,67,-92,-36,-4,0,0,0,-45,-9,101,0},
            {-1,2,4,91,-132,-46,-4,0,0,1,-67,-2,93,0},
            {-4,4,4,99,-173,-73,-3,0,0,0,-85,10,140,0},
            {-6,5,3,81,-217,-111,-2,-1,0,0,-107,28,150,0},
            {-8,5,3,29,-269,-170,0,-1,0,0,-128,61,130,0},
            {-11,4,1,-44,-316,-268,2,-1,-1,0,-143,95,128,0},
            {-14,1,-1,-123,-358,-388,5,-1,0,0,-153,122,136,0},
            {-18,-1,-4,-221,-398,-519,9,0,-1,-1,-152,152,141,1},
            {-23,-4,-7,-325,-429,-662,14,0,-1,-1,-149,180,140,1},
            {-28,-5,-11,-416,-450,-799,20,1,-2,-1,-144,208,151,1},
            {-34,-5,-14,-496,-467,-800,25,3,-3,-2,-131,250,195,1},
            {-39,-4,-18,-559,-484,-800,28,5,-5,-3,-118,314,263,2},
            {-42,-3,-21,-600,-500,-800,30,7,-7,-4,-114,402,322,3},
            {-42,-1,-25,-600,-500,-800,30,10,-8,-5,-119,500,352,5},
            {-42,-1,-28,-600,-500,-800,31,12,-8,-6,-124,500,349,7},
            {-1,-1,0,-15,-6,-6,2,-1,0,0,25,-7,2,2},
            {-5,-3,-1,-53,-19,-28,7,-2,0,-1,99,-24,1,7},
            {-11,-7,-3,-92,-33,-40,13,-4,-1,-1,197,-44,-2,14},
            {-16,-10,-4,-114,-45,-17,18,-6,-2,-2,298,-63,21,18},
            {-23,-13,-5,-109,-65,38,22,-7,-3,-3,418,-92,70,21},
            {-30,-14,-5,-70,-92,106,24,-8,-5,-3,557,-130,117,23},
            {-38,-14,-6,-5,-114,164,23,-9,-6,-2,600,-169,166,23},
            {-42,-14,-5,58,-131,249,20,-8,-7,-2,600,-198,213,22},
            {-42,-15,-5,98,-147,362,15,-4,-8,-2,600,-211,226,20},
            {-42,-17,-4,120,-153,451,9,1,-8,-2,600,-215,197,16},
            {-42,-18,-4,133,-147,526,3,8,-9,-2,600,-226,148,11},
            {-42,-22,-4,134,-134,619,-2,16,-11,-1,600,-256,91,7},
            {-42,-27,-4,138,-109,726,-7,25,-14,0,600,-309,53,4},
            {-42,-32,-5,163,-71,800,-12,33,-13,2,600,-376,72,2},
            {-42,-36,-6,204,-25,800,-14,39,-10,3,600,-446,150,2},
            {-42,-38,-9,253,26,800,-14,42,-7,5,600,-500,237,4},
            {-42,-38,-11,295,66,800,-13,42,-5,6,600,-500,280,7},
            {0,-4,-3,15,-15,10,1,-1,-1,-2,5,-23,13,1},
            {0,-16,-13,56,-54,40,4,-3,-3,-10,27,-87,36,3},
            {1,-29,-28,103,-93,127,9,-4,-4,-21,60,-164,81,5},
            {4,-38,-33,143,-116,298,13,-4,-4,-32,97,-229,163,8},
            {9,-38,-33,195,-142,497,17,-2,-1,-33,141,-281,247,11},
            {15,-38,-33,272,-177,697,20,2,2,-33,185,-321,344,13},
            {21,-38,-33,376,-209,800,24,7,6,-33,221,-351,449,15},
            {27,-38,-33,506,-231,800,30,13,6,-33,262,-375,543,16},
            {34,-38,-33,600,-240,800,35,20,5,-33,326,-397,655,18},
            {42,-38,-33,600,-239,800,38,26,4,-33,397,-418,786,20},
            {42,-38,-33,600,-219,800,39,34,4,-33,468,-429,800,20},
            {42,-38,-33,600,-165,800,40,42,3,-33,547,-426,800,20},
            {42,-38,-33,600,-89,800,40,42,3,-33,600,-421,800,19},
            {42,-38,-33,600,-4,800,40,42,4,-33,600,-416,800,18},
            {42,-38,-33,600,85,800,40,42,5,-33,600,-403,800,18},
            {42,-38,-33,600,172,800,41,42,4,-33,600,-368,800,19},
            {42,-38,-33,600,228,800,42,42,1,-33,600,-327,800,23},
            {0,0,-1,15,11,29,0,1,1,-1,-17,8,25,0},
            {2,0,-4,58,45,120,-2,4,3,-2,-76,32,96,1},
            {4,0,-8,106,91,239,-4,9,6,-5,-172,71,186,2},
            {7,0,-11,135,131,359,-7,14,9,-9,-285,116,266,2},
            {10,1,-15,149,164,482,-9,20,13,-12,-410,157,319,3},
            {14,2,-18,156,202,600,-11,25,18,-16,-531,190,353,3},
            {17,2,-23,157,247,721,-12,30,23,-19,-600,216,390,1},
            {21,2,-28,154,294,800,-12,36,29,-22,-600,231,423,0},
            {24,2,-33,152,337,800,-13,42,36,-25,-600,241,438,-2},
            {28,3,-33,146,367,800,-13,42,38,-27,-600,250,435,-3},
            {32,3,-33,142,390,800,-13,42,38,-29,-600,252,426,-4},
            {35,4,-33,146,415,800,-13,42,38,-30,-600,247,418,-4},
            {38,4,-33,148,435,800,-12,42,38,-31,-600,235,405,-6},
            {42,5,-33,145,444,800,-12,42,38,-31,-600,218,396,-8},
            {42,5,-33,140,452,800,-11,42,38,-31,-600,200,402,-12},
            {42,5,-33,139,457,800,-10,42,38,-30,-600,184,414,-16},
            {42,5,-33,143,460,800,-9,42,38,-29,-600,172,421,-19},
            {-1,0,-1,-7,-2,12,0,1,1,0,33,-21,-8,1},
            {-4,0,-3,-29,-10,51,2,4,5,-2,132,-81,-23,6},
            {-8,-1,-6,-55,-17,96,4,9,12,-5,265,-154,-17,12},
            {-12,-1,-9,-71,-18,128,6,14,19,-8,391,-213,9,17},
            {-17,-2,-12,-82,-20,162,9,20,28,-12,493,-263,39,22},
            {-21,-4,-15,-94,-37,200,11,26,37,-16,558,-311,78,25},
            {-24,-7,-17,-111,-68,231,12,32,38,-20,591,-353,121,27},
            {-28,-9,-19,-128,-97,260,14,39,38,-25,600,-385,154,26},
            {-31,-10,-22,-148,-124,289,15,42,38,-29,591,-409,179,24},
            {-33,-10,-24,-178,-156,320,17,42,38,-33,560,-429,195,20},
            {-35,-10,-26,-216,-187,362,18,42,38,-33,509,-440,204,15},
            {-36,-11,-28,-251,-220,409,20,42,38,-33,438,-443,212,9},
            {-36,-12,-30,-279,-254,460,22,42,38,-33,345,-441,209,4},
            {-37,-11,-31,-302,-284,526,24,42,38,-33,235,-426,187,1},
            {-37,-11,-33,-315,-309,609,28,42,38,-33,118,-393,150,-1},
            {-37,-10,-33,-321,-329,706,31,42,38,-33,9,-340,96,-2},
            {-36,-10,-33,-326,-343,793,34,42,38,-33,-63,-290,41,-2},
            {-1,1,2,3,1,18,0,1,2,-2,2,8,11,0},
            {-5,3,7,7,-2,77,0,2,7,-7,10,29,42,0},
            {-10,6,14,4,-9,159,0,5,13,-14,23,54,82,0},
            {-14,7,22,3,-12,239,0,7,18,-20,37,80,121,1},
            {-18,8,29,7,-6,316,0,10,21,-26,50,107,154,2},
            {-21,9,33,12,17,362,1,12,25,-33,62,140,177,4},
            {-24,9,33,19,46,346,1,15,27,-33,66,178,192,5},
            {-27,9,33,30,71,302,1,19,28,-33,53,214,195,7},
            {-29,9,33,44,97,265,1,23,27,-33,30,249,187,7},
            {-30,10,33,61,128,232,1,27,25,-33,7,290,162,8},
            {-31,11,33,81,148,202,1,31,22,-33,-16,336,134,8},
            {-31,12,33,92,151,167,1,35,21,-33,-40,379,114,7},
            {-30,13,33,96,141,134,1,39,21,-33,-64,418,82,5},
            {-28,14,33,94,119,103,2,42,22,-33,-88,457,39,4},
            {-27,15,33,95,93,65,2,42,23,-33,-119,496,3,3},
            {-25,16,33,108,79,15,3,42,24,-33,-152,500,-25,2},
            {-24,16,33,123,74,-32,3,42,25,-33,-171,500,-48,0},
            {-2,2,0,2,2,4,0,1,1,0,23,3,31,1},
            {-7,9,1,7,-1,47,-1,3,2,0,93,11,113,2},
            {-11,18,3,2,-24,117,-2,6,4,-1,179,24,212,3},
            {-13,27,6,-25,-63,161,-5,9,5,-2,234,40,305,2},
            {-14,34,9,-65,-100,177,-9,14,6,-3,247,52,388,1},
            {-13,36,11,-95,-126,218,-12,20,5,-4,220,55,464,-1},
            {-12,34,13,-98,-145,231,-14,27,4,-5,157,54,553,-3},
            {-13,28,15,-66,-170,195,-15,35,0,-7,65,63,658,-7},
            {-15,21,18,-6,-213,251,-16,42,-7,-10,-40,95,788,-9},
            {-18,15,20,51,-261,304,-16,42,-14,-11,-125,131,800,-10},
            {-22,9,22,94,-311,285,-15,42,-19,-11,-172,160,800,-10},
            {-27,4,24,124,-358,274,-12,42,-23,-10,-195,205,800,-10},
            {-32,0,25,125,-391,255,-9,42,-26,-9,-208,255,800,-8},
            {-39,-3,26,97,-412,248,-5,42,-26,-7,-200,291,800,-4},
            {-42,-7,27,45,-422,263,-1,42,-26,-5,-151,327,800,1},
            {-42,-12,26,-20,-415,286,3,42,-27,-1,-56,364,800,6},
            {-42,-15,25,-69,-400,304,5,42,-27,3,25,388,800,8},
            {-1,3,0,-13,-10,-13,-1,2,0,0,0,4,-1,-1},
            {-4,12,-1,-62,-38,-51,-4,10,0,-1,-12,18,1,-2},
            {-7,20,-1,-146,-75,-114,-7,20,0,-2,-52,41,4,-2},
            {-9,22,-1,-254,-107,-162,-10,32,-1,-3,-113,72,-1,-2},
            {-11,17,-1,-373,-123,-125,-11,42,-2,-2,-172,86,4,-3},
            {-12,8,-2,-487,-122,-14,-13,42,-2,-1,-215,67,27,-5},
            {-15,-5,-4,-581,-109,106,-14,42,0,1,-243,32,43,-8},
            {-20,-14,-6,-600,-80,201,-13,42,5,3,-271,-2,45,-11},
            {-29,-18,-9,-600,-42,252,-12,42,11,4,-277,-28,33,-15},
            {-39,-15,-13,-600,-7,260,-11,42,16,5,-236,-36,5,-18},
            {-42,-9,-16,-600,25,243,-10,42,20,5,-178,-39,-10,-18},
            {-42,-1,-20,-600,57,220,-10,42,24,4,-132,-39,2,-16},
            {-42,6,-23,-600,91,211,-9,42,27,3,-109,-30,14,-14},
            {-42,9,-26,-600,129,215,-7,42,29,0,-115,-10,14,-12},
            {-42,8,-29,-600,171,221,-4,42,29,-2,-144,6,0,-10},
            {-42,3,-31,-600,212,225,0,42,29,-5,-179,9,-19,-8},
            {-42,-2,-32,-600,239,226,4,42,29,-7,-204,7,-26,-7},
            {-1,0,-1,-8,-8,-2,0,2,-1,2,-21,-6,-13,1},
            {-4,-1,-4,-26,-32,0,0,8,-3,7,-84,-19,-54,3},
            {-8,-1,-8,-39,-65,5,0,16,-5,13,-165,-13,-110,6},
            {-13,0,-13,-50,-99,5,3,24,-8,19,-228,22,-155,7},
            {-18,1,-17,-67,-127,18,7,31,-9,23,-260,50,-181,4},
            {-23,1,-22,-95,-141,45,10,38,-8,28,-279,57,-204,0},
            {-29,1,-27,-136,-139,60,15,42,-5,33,-300,63,-229,-3},
            {-35,-1,-33,-179,-122,81,19,42,-3,33,-319,70,-233,-6},
            {-42,-4,-33,-218,-89,128,24,42,-1,33,-326,71,-210,-8},
            {-42,-7,-33,-254,-46,192,27,42,0,33,-316,68,-169,-10},
            {-42,-8,-33,-281,-2,265,28,42,-1,33,-304,53,-111,-12},
            {-42,-5,-33,-309,31,365,27,42,-5,33,-295,21,-39,-14},
            {-42,1,-33,-352,51,497,25,42,-11,33,-276,-13,34,-14},
            {-42,9,-33,-410,67,612,22,42,-16,33,-265,-45,85,-13},
            {-42,16,-33,-470,78,697,19,42,-17,33,-284,-85,108,-12},
            {-42,24,-33,-518,76,773,17,42,-14,33,-313,-133,107,-11},
            {-42,30,-33,-546,66,800,17,42,-12,33,-329,-166,89,-10},
            {-3,0,-1,10,13,61,1,2,1,0,-7,-6,2,1},
            {-10,1,-4,34,46,232,4,8,3,-1,-28,-21,-3,5},
            {-20,2,-7,54,71,422,7,17,4,-3,-51,-41,-20,9},
            {-29,5,-9,76,79,571,8,26,5,-5,-78,-59,-41,13},
            {-39,10,-10,108,84,697,7,35,4,-7,-126,-73,-57,16},
            {-42,18,-9,150,81,783,5,42,3,-9,-180,-76,-53,18},
            {-42,29,-7,208,65,800,2,42,0,-13,-233,-60,-27,17},
            {-42,38,-4,281,42,784,-2,42,-4,-17,-309,-7,12,13},
            {-42,38,-1,352,22,721,-5,42,-9,-22,-389,72,52,7},
            {-42,38,2,414,18,648,-7,42,-13,-25,-436,134,63,0},
            {-42,38,4,477,36,597,-9,42,-15,-27,-463,180,51,-7},
            {-42,38,5,534,66,583,-13,42,-15,-29,-479,236,68,-13},
            {-42,38,4,571,95,583,-17,42,-16,-31,-494,290,105,-17},
            {-42,38,4,587,120,577,-22,42,-21,-32,-527,322,132,-21},
            {-42,38,4,579,123,571,-26,42,-26,-31,-550,331,147,-23},
            {-42,38,4,560,97,548,-28,42,-31,-31,-549,330,166,-24},
            {-42,38,5,545,67,508,-30,42,-34,-30,-556,331,206,-24},
        // End paired capture
        };
        internal Vector3 pairHip,pairSpine;
        internal float pairElbow;
        internal void Pair(FighterView partner,PairWork work,bool controls){
            pairedTarget=partner;pair=work;grasping=controls;
            if(work.load<=0){pairHip=pairSpine=Vector3.zero;pairElbow=0;return;}
            ReadPull(work,controls,out pairHip,out pairSpine,out pairElbow);
            // Both halves keep the same clock and grip. A taller receiver
            // bends into the pull, a heavier guard yields less at the waist.
            if(partner!=null){
                float reach=Mathf.Clamp((fighter.stature-partner.fighter.stature)*3,-1,1);
                float resistance=Mathf.Clamp((fighter.stats.strength-partner.fighter.stats.strength)*.01f,-.5f,.5f);
                float settle=work.load*Mathf.Sin(Mathf.PI*work.pullTime);
                pairHip.y-=settle*(.008f*Mathf.Max(0,reach)+(controls&&work.trip?.007f:0));
                pairSpine.x+=settle*(1.8f*reach-(controls?1:3)*resistance);
                pairSpine.z*=1-.18f*resistance;
                  // Phase-lock the two performers. A braced pull turns the
                  // trunk before loading, a trip settles through the hips.
                  float turn=(work.trip?-1f:1f)*(controls?1f:-1f)*(work.pullReverse?-1f:1f);
                  float ease=settle*(1-.4f*resistance);
                  float lead=Mathf.Cos(Mathf.PI*work.pullTime);
                  float roll=Mathf.Clamp((fighter.stats.agility-80)*.08f,-1.4f,1.4f);
                  pairSpine.y+=turn*ease*((controls?4.4f:3.1f)+roll+1.6f*lead);
                  pairSpine.z+=turn*ease*(work.trip?3.8f:1.7f)*(1-.32f*lead);
                  pairHip.y-=ease*(work.trip?.009f:.004f)*(1+.37f*lead);
                  // The elbow pole is in metres, unlike spine angles. Elevation
                  // stays the same when the entry is mirrored horizontally.
                  pairElbow+=ease*(controls?1:-1)*(.003f+.0013f*lead);
                  // Transfer the load along the direction of the grip. A lock
                  // draws inward, a throw drops then turns, a trip sweeps low.
                  float draw=controls?-1:1;
                  float sweep=work.trip?.012f:work.hold?.003f:.007f;
                  pairHip.z+=turn*ease*sweep*(1-.36f*lead);
                  pairHip.x+=ease*draw*(work.hold?.009f:work.trip?.004f:.012f*lead);
                  pairSpine.x+=ease*(work.hold?1.5f:work.trip?2.6f:4.1f*lead)*(controls?-1:1);
                  TransferPair(work,controls,resistance);
            }
        }
        // Authored correction over the synchronized source. Keep the two
        // hands on the same contact clock but let the receiver's centre
        // of mass lag the initiating elbow by a fraction of a beat.
        void TransferPair(PairWork work,bool controls,float resistance){
            float t=work.pullTime;
            float load=work.load*(1-.3f*resistance);
            float lead=WeightCurve(t,controls?.24f:.36f)*load;
            float drive=WeightCurve(t,controls?.51f:.61f)*load;
            float settle=WeightCurve(t,controls?.73f:.79f)*load;
            float side=(work.pullReverse?-1:1)*(controls?1:-1);
            float x=0,y=0,z=0,lift=0,pitch=0,yaw=0,roll=0;
            // Distances in mm and rotations in degrees. The anatomical
            // side is mirrored once, after blending both performers.
            if(work.trip){
                y=-8*lead-(controls?3:11)*settle;
                z=(controls?-6:10)*drive;lift=4*lead-2*settle;
                roll=(controls?-2:4)*drive;yaw=3*lead;
            }else switch(work.stroke){
                case "drag":
                    x=controls?-13*drive:11*drive;y=-5*lead;
                    lift=6*lead-5*drive;yaw=4*drive;pitch=controls?-2*lead:4*drive;break;
                case "turn":
                    y=controls?-10*lead+6*drive:7*drive-8*settle;
                    z=9*drive;lift=5*drive;yaw=5*drive-2*settle;roll=3*settle;break;
                case "drop":
                    x=controls?5*lead:6*drive;y=controls?-16*lead:-13*drive;
                    pitch=(controls?4:6)*drive;lift=-5*drive;roll=3*settle;break;
                case "pin":
                    x=controls?7*drive:-4*settle;y=-11*settle;
                    z=-6*drive;pitch=3*lead+2*settle;lift=-6*settle;break;
                case "bind":
                    x=controls?-4*drive:3*settle;lift=6*lead-3*drive;
                    yaw=-3*lead+4*drive;roll=-2*drive;break;
                case "neck":
                    y=controls?-4*drive:-8*drive;
                    pitch=controls?-2*lead:5*drive;lift=5*lead-4*settle;break;
                case "hold":
                    x=controls?-7*lead:6*drive;y=-6*drive;
                    z=4*drive;lift=-4*drive;yaw=2*settle;break;
                case "grip":
                    x=(controls?5:-2)*lead;y=-3*drive;lift=5*lead;yaw=2*lead-2*drive;break;
                default:return;
            }
            pairHip+=new Vector3(x,y,z*side)*.001f;
            pairSpine+=new Vector3(pitch,yaw*side,roll*side);
            pairElbow=Mathf.Clamp(pairElbow+.001f*lift,-.054f,.054f);
        }
        // Shared monotone tangents preserve the sample at every key. A
        // direction change settles before reversing. Neither actor reads
        // across the next take at its first or last frame.
        internal static float PullChannel(int row,int frame,int channel,float u){
            float a=pullKeys[row,channel], b=pullKeys[row+1,channel], step=b-a;
            if(step==0)return a;
            float Slope(float side)=>side*step<=0?0:2*side*step/(side+step);
            float start=frame==0?0:Slope(a-pullKeys[row-1,channel]);
            float end=frame==15?0:Slope(pullKeys[row+2,channel]-b);
            return a+u*(start+u*(3*step-2*start-end+u*(start+end-2*step)));
        }
        static void ReadPull(PairWork work,bool controls,out Vector3 hip,out Vector3 spine,out float elbow){
            float key=work.pullTime*16;
            int frame=Mathf.Min(15,(int)key),row=17*work.pullTake+frame;
            int actor=controls?0:7;
            float mirror=work.pullReverse?-1:1;
            float Sample(int channel)=>PullChannel(row,frame,actor+channel,key-frame)*work.load;
            hip=.001f*new Vector3(Sample(0),Sample(1),mirror*Sample(2));
            spine=.01f*new Vector3(Sample(3),mirror*Sample(4),mirror*Sample(5));
            elbow=.001f*Sample(6);
        }
        void ReadSleeves(){
            pairedTarget.FilmJoints(sleeveBones,false);
            var local=root.worldToLocalMatrix;
            for(int i=0;i<sleeveBones.Length;i++)sleeveBones[i]=local.MultiplyPoint3x4(sleeveBones[i]);
        }
        SleeveFit SleeveAnchor(int side){
            var size=pairedTarget.root.lossyScale.y/Mathf.Max(.1f,root.lossyScale.y);
            return new SleeveFit(sleeveBones,side,size,pairedTarget.fighter.number==51);
        }
        // One set of measured opponent capsules for the entire wrist/elbow solve.
        internal readonly struct SleeveFit {
            readonly Vector3[] joints;
            readonly Vector3 normal;
            readonly int arm;
            readonly float sleeve,forearm,torso,size;
            internal readonly Vector3 anchor;
            public SleeveFit(Vector3[] bones,int side,float scale,bool massive){
                joints=bones;size=scale;
                arm=(joints[6].z<joints[12].z)==(side==0)?6:12;
                sleeve=(massive?.113f:.085f)*size;
                forearm=(massive?.098f:.078f)*size;
                torso=(massive?.246f:.17f)*size;
                var axis=joints[arm+1]-joints[arm];
                var site=joints[arm]+axis*(side==1?.55f:.30f);
                // Transport the contact normal from a resting arm. Projecting
                // a fixed normal alone flips the palm on a forward-pointing arm.
                var down=axis.normalized;
                var pad=new Vector3(-1+.88f*down.x*down.x,0,side==1?.83f:-.83f);
                pad-=(Vector3.down+down)*(Vector3.Dot(down,pad)/Mathf.Max(.06f,1-down.y));
                normal=Vector3.ProjectOnPlane(pad-Vector3.right*.4f,axis).normalized;
                if(normal.sqrMagnitude<.01f)normal=Vector3.left;
                // When the guard folds back over the sleeve, follow its
                // outer flank, away from the path of the raised forearm.
                var lower=(joints[arm+2]-joints[arm+1]).normalized;
                float fold=Mathf.SmoothStep(0,1,(lower.y-.25f)/.64f);
                var outer=Vector3.ProjectOnPlane(new Vector3(.46f*down.y*down.y,0,side==1?1:-1),down);
                if(fold>0&&outer.sqrMagnitude>.01f)
                    normal=Vector3.Lerp(normal,outer.normalized,fold*Mathf.Min(1,outer.sqrMagnitude*2)).normalized;
                // When the forearm rises across a near-horizontal sleeve,
                // slide off the shoulder seam toward the middle of the arm.
                if(side==0)site+=axis*(.23f*fold*Ramp(.86f,.36f,Mathf.Abs(down.y)));
                anchor=site+normal*(sleeve+.043f);
                for(int pass=0;pass<3;pass++)if(!Resolve(ref anchor,.043f))break;
            }
            bool Resolve(ref Vector3 point,float radius){
                bool hit=Clear(ref point,joints[arm+1],joints[arm+2],forearm+radius,normal);
                hit|=Clear(ref point,joints[0],joints[3],torso+radius,normal);
                hit|=Clear(ref point,joints[3],joints[4],torso+radius,normal);
                hit|=Clear(ref point,joints[6],joints[12],.104f*size+radius,normal);
                hit|=Clear(ref point,joints[4],joints[5],.135f*size+radius,normal);
                hit|=Clear(ref point,joints[arm],joints[arm+1],sleeve+radius,normal);
                return hit;
            }
            internal Vector3 Reach(Vector3 shoulder,Vector3 free,Vector3 offset,float reach,float weight,Vector3 toElbow){
                var desired=Vector3.Lerp(free,anchor-offset,weight);
                var wrist=shoulder+Vector3.ClampMagnitude(desired-shoulder,reach);
                // Clamping to the shoulder sphere can put the pad back inside
                // the arm. Alternate the two projections, ending on reach.
                for(int step=0;step<7;step++){
                    var bone=wrist;
                    // Slide along the sleeve where the previous forearm line
                    // would intersect. Keep the hand on the grip surface.
                    var middle=bone+toElbow*.43f;
                    var clear=middle;
                    bool hit=Resolve(ref clear,.064f);
                    if(hit){
                        var slide=Vector3.ProjectOnPlane(clear-middle,normal);
                        bone+=Vector3.ClampMagnitude(slide*1.25f+.35f*(clear-middle),.024f);
                    }
                    // Roll around the upper arm instead of accumulating
                    // tangential steps that carry a closed hand off the cloth.
                    if(weight>.65f){
                        var upper=joints[arm+1]-joints[arm];
                        var padSite=bone+offset;
                        var onArm=joints[arm]+upper*Mathf.Clamp01(Vector3.Dot(padSite-joints[arm],upper)/
                            Mathf.Max(.00001f,upper.sqrMagnitude));
                        var contact=onArm+Vector3.ClampMagnitude(padSite-onArm,sleeve+.054f);
                        bone+=(contact-padSite)*Mathf.SmoothStep(0,1,(weight-.65f)/.35f);
                    }
                    hit|=Resolve(ref bone,.052f);
                    var pad=bone+offset;
                    // A bent wrist rolls the contact patch as the pole clears.
                    // Reserve a small amount for that last rotation.
                    hit|=Resolve(ref pad,.050f);
                    if(!hit)break;
                    float participation=Mathf.SmoothStep(0,1,Mathf.Min(1,weight*5f));
                    var next=Vector3.Lerp(wrist,pad-offset,participation);
                    wrist=shoulder+Vector3.ClampMagnitude(next-shoulder,reach);
                }
                // Near a folded guard the sleeve normal can run along the
                // reach constraint. Slide back on the approach ray to find
                // clearance without lengthening either arm segment.
                if(weight>0){
                    float blend=Mathf.SmoothStep(0,1,Mathf.Min(1,weight*5));
                    for(int j=0;j<4;j++){
                        var point=wrist+offset;
                        var projected=point;
                        if(!Resolve(ref projected,.052f))break;
                        var delta=projected-point;
                        var axis=(wrist-shoulder).normalized;
                        float inward=Mathf.Max(0,Vector3.Dot(delta,axis));
                        wrist=shoulder+Vector3.ClampMagnitude(wrist-shoulder+
                            (delta-axis*(1.12f*inward))*blend,reach);
                    }
                }
                // Project any remaining penetration back toward the shoulder.
                // Keep the wrist inside the reach sphere throughout.
                if(weight>.01f){
                    for(int pass=0;pass<6;pass++){
                        var pad=wrist+offset;
                        if(!Resolve(ref pad,.047f))break;
                        var delta=pad-(wrist+offset);
                        var radial=(wrist-shoulder).normalized;
                        wrist=shoulder+Vector3.ClampMagnitude(wrist-shoulder+delta-
                            radial*1.6f*Mathf.Max(0,Vector3.Dot(delta,radial)),reach);
                    }
                }
                // Recover a missed purchase by sliding toward the nearest point on the
                // upper sleeve. Reject any fallback that collides with the forearm.
                if(weight>.98f&&Cost(wrist+offset)>.014f){
                    var start=joints[arm];var axis=joints[arm+1]-start;
                    var pad=wrist+offset;
                    var center=start+axis*Mathf.Clamp01(Vector3.Dot(pad-start,axis)/Mathf.Max(.00001f,axis.sqrMagnitude));
                    var toward=center+(pad-center).normalized*(sleeve+.055f);
                    var trial=shoulder+Vector3.ClampMagnitude(toward-offset-shoulder,reach);
                    var soft=trial+offset;var elbowLine=trial+toElbow*.43f;
                    if((trial-wrist).sqrMagnitude<.0049f&&!Resolve(ref soft,.052f)&&
                       !Resolve(ref elbowLine,.063f)&&Cost(soft)<Cost(pad))wrist=trial;
                }
                return wrist;
            }
            // Recruit the shoulder girdle only near extension. Use the closest
            // point of the sleeve capsule, not the decorative seam. The
            // fingertip uncertainty is absorbed by scapular travel, never
            // by scaling the arm bones or relaxing the clearance tests.
            internal Vector3 ShoulderTravel(Vector3 shoulder,float reach,float weight){
                var limb=joints[arm+1]-joints[arm];
                float at=Mathf.Clamp01(Vector3.Dot(shoulder-joints[arm],limb)/Mathf.Max(.00001f,limb.sqrMagnitude));
                var delta=joints[arm]+limb*at-shoulder;
                float length=delta.magnitude;
                // Start the reach 16 mm earlier so a turning sleeve stays
                // within the palm pad before we reach the scapular limit.
                float need=length-reach-sleeve-.023f;
                if(weight<=.42f||length<.001f)return Vector3.zero;
                if(need<=0)return Vector3.zero;
                float available=Mathf.Min(.033f,reach*.052f);
                float amount=Mathf.Min(need,available)*Mathf.SmoothStep(0,1,need/.013f);
                return delta*(amount*Mathf.SmoothStep(0,1,(weight-.42f)/.56f)/length);
            }
            float Cost(Vector3 pad){
                var p=pad;
                Resolve(ref p,.046f);
                var line=joints[arm+1]-joints[arm];
                var close=joints[arm]+line*Mathf.Clamp01(Vector3.Dot(pad-joints[arm],line)/Mathf.Max(.00001f,line.sqrMagnitude));
                return 6*(p-pad).magnitude+Mathf.Max(0,(pad-close).magnitude-sleeve-.051f);
            }
            // The last forearm rotation moves the palm after the wrist solve.
            // Correct in angular space, so each segment retains its exact length.
            internal Quaternion Seat(Vector3 shoulder,ref Vector3 elbow,ref Vector3 wrist,Vector3 offset){
                Quaternion total=Quaternion.identity;
                for(int i=0;i<10;i++){
                    var pad=wrist+offset;
                    var goal=pad;
                    bool blocked=Resolve(ref goal,.0445f);
                    if(!blocked)break;
                    var delta=Vector3.ClampMagnitude(goal-pad,.032f);
                    // Split the displacement between both joints by the squared
                    // leverage available perpendicular to the escape normal.
                    var n=delta.normalized;
                    var a=Vector3.Cross(pad-shoulder,n);
                    var b=Vector3.Cross(pad-elbow,n);
                    float gain=Mathf.Min(.31f,delta.magnitude/Mathf.Max(.001f,a.sqrMagnitude+b.sqrMagnitude));
                    var spin=a*(.5f*gain);
                    var q=new Quaternion(spin.x,spin.y,spin.z,1).normalized;
                    spin=b*(.5f*gain);
                    var lower=new Quaternion(spin.x,spin.y,spin.z,1).normalized;
                    var fore=wrist-elbow;
                    elbow=shoulder+q*(elbow-shoulder);
                    var both=q*lower;
                    wrist=elbow+both*fore;
                    offset=both*offset;
                    total=both*total;
                }
                // Opposing capsule normals can trap a hand in a folded guard.
                // Sample a small circle around the shoulder, preferring the
                // smallest valid escape and preserving the elbow angle.
                var end=wrist+offset;
                var probe=end;
                if(Resolve(ref probe,.043f)){
                    var ray=end-shoulder;
                    var u=Vector3.Cross(ray,Vector3.up).normalized;
                    if(u.sqrMagnitude<.1f)u=Vector3.right;
                    var v=Vector3.Cross(ray,u).normalized;
                    for(int ring=1;ring<=12;ring++){
                        for(int k=0;k<12;k++){
                            float angle=k*Mathf.PI/6;
                            var axis=(u*Mathf.Cos(angle)+v*Mathf.Sin(angle))*(.016f*ring);
                            var q=new Quaternion(axis.x,axis.y,axis.z,1).normalized;
                            var trial=shoulder+q*ray;
                            if(Resolve(ref trial,.044f)){
                                // When the upper arm is already clear, unlock
                                // the forearm alone around the flexed elbow.
                                trial=elbow+q*(end-elbow);
                                if(Resolve(ref trial,.044f))continue;
                                wrist=elbow+q*(wrist-elbow);
                                return q*total;
                            }
                            elbow=shoulder+q*(elbow-shoulder);
                            wrist=shoulder+q*(wrist-shoulder);
                            return q*total;
                        }
                    }
                }
                return total;
            }
            // Close the final sleeve gap along the actual arm, without stretching
            // a bone or pulling an already clear forearm back through the guard.
            internal Quaternion FollowSleeve(Vector3 shoulder,ref Vector3 elbow,ref Vector3 wrist,Vector3 offset,float weight){
                return FollowSleeve(shoulder,ref elbow,ref wrist,offset,weight,out _);
            }
            internal Quaternion FollowSleeve(Vector3 shoulder,ref Vector3 elbow,ref Vector3 wrist,Vector3 offset,float weight,out Quaternion armTurn){
                var hand=FitHand(shoulder,ref elbow,ref wrist,offset,weight,out armTurn);
                if(weight>=.999f&&offset.sqrMagnitude>.0001f){
                    ApproachSleeve(shoulder,ref elbow,ref wrist,offset,ref armTurn,ref hand);
                    // First leave room for a continuing turn. If that puts an
                    // immediate step at risk, solve only the nearer horizon.
                    var e=elbow;var w=wrist;var a=armTurn;var t=hand;
                    ReserveTurn(shoulder,ref e,ref w,offset,ref a,ref t);
                    if(TurnSpace(e,.074f,.043f,false).sqrMagnitude>1e-10f||
                        TurnSpace(Vector3.Lerp(e,w,.57f),.064f,.043f,false).sqrMagnitude>1e-10f||
                        TurnSpace(w,.051f,.043f,false).sqrMagnitude>1e-10f||
                        TurnSpace(w+t*offset,.046f,.051f,false,true).sqrMagnitude>1e-10f)
                        ReserveTurn(shoulder,ref elbow,ref wrist,offset,ref armTurn,ref hand,shortOnly:true);
                    else{elbow=e;wrist=w;armTurn=a;hand=t;}
                }
                return hand;
            }

            // An elbow resting flush against a raised forearm can be trapped
            // before the next pose. Check both directions around the partner's
            // pelvis in capsule space, without mutating the partner's skeleton.
            Vector3 TurnSpace(Vector3 point,float radius,float allowance,bool held,bool palm=false){
                float c=held?.970296f:.98902f,s=held?.241922f:.14781f; // 14 or 8.5 degrees
                var v=point-joints[0];
                var correction=Vector3.zero;
                for(int sign=-1;sign<=1;sign+=2){
                    float t=sign*s;
                    var probe=joints[0]+new Vector3(c*v.x+t*v.z,v.y,c*v.z-t*v.x);
                    var free=probe;
                    Resolve(ref free,radius);
                    if(palm){
                        var axis=joints[arm+1]-joints[arm];
                        var site=joints[arm]+axis*Mathf.Clamp01(Vector3.Dot(probe-joints[arm],axis)/Mathf.Max(1e-6f,axis.sqrMagnitude));
                        free=site+Vector3.ClampMagnitude(free-site,sleeve+.057f);
                    }
                    var push=free-probe;
                    push-=Vector3.ClampMagnitude(push,allowance);
                    correction+=new Vector3(c*push.x-t*push.z,push.y,c*push.z+t*push.x);
                }
                return correction;
            }

            // A raised forearm can block the direct approach halfway
            // through a turn. Enter below the sleeve, or above it for a
            // straight descending guard. Preserve both bone lengths.
            bool ApproachSleeve(Vector3 shoulder,ref Vector3 elbow,ref Vector3 wrist,Vector3 offset,ref Quaternion armTurn,ref Quaternion hand){
                var centre=joints[arm];var line=joints[arm+1]-centre;
                var lowerGuard=joints[arm+2]-joints[arm+1];
                bool straight=line.y<-.02f*size&&Vector3.Dot(line.normalized,lowerGuard.normalized)>.89f;
                bool slim=sleeve<.095f&&!straight&&sleeve<.10f*size;
                var lean=joints[4]-joints[0];
                // When broad shoulders pitch forward and the forearm
                // lies flat, an underhand grip can get trapped at reversal.
                bool over=sleeve>.1f*size&&Mathf.Abs(lowerGuard.y)<.055f*size&&
                    lean.x*lean.x+lean.z*lean.z>.011f*size*size;
                if((!over&&!slim&&!straight&&lowerGuard.y<.025f*size)||line.y<-.26f*size)return false;
                float up=(elbow-shoulder).magnitude,lo=(wrist-elbow).magnitude,h=offset.magnitude;
                var fore=(wrist-elbow).normalized;
                var neutral=armTurn*offset/h;
                var lateral=(joints[arm]-joints[18-arm]).normalized;
                var approach=straight||over?Vector3.up:Vector3.down;
                float extension=lo+h;
                for(int j=0;j<32;j++){
                    float across=(j%4)*.35f;
                    var pole=approach+(slim?(j>=16?-.86f:.22f):(j>=16?.62f:-.32f))*lateral;
                    float alongSleeve=slim?.48f+(j/4%4)*.16f:.38f+(j/4%4)*.2f;
                    var flank=Vector3.ProjectOnPlane(approach+lateral*(across-(slim?1.05f:.56f)),line).normalized;
                    var point=centre+line*alongSleeve+flank*(sleeve+.05f);
                    Resolve(ref point,.047f);
                    var delta=point-shoulder;float dist=delta.magnitude;
                    if(dist>=up+extension-.001f||dist<=Mathf.Abs(up-extension)+.001f)continue;
                    var dir=delta/dist;
                    float along=(up*up-extension*extension+dist*dist)/(2*dist);
                    var joint=shoulder+dir*along+Vector3.ProjectOnPlane(pole,dir).normalized*Mathf.Sqrt(Mathf.Max(0,up*up-along*along));
                    var axis=(point-joint).normalized;var goal=joint+lo*axis;
                    if(Mathf.Abs((joint-shoulder).magnitude-up)>.00001f||Mathf.Abs((joint-goal).magnitude-lo)>.00001f)continue;
                    float dot=Vector3.Dot(fore,axis);
                    if(dot<-.9f)continue;
                    var spin=Vector3.Cross(fore,axis);
                    var turn=new Quaternion(spin.x,spin.y,spin.z,1+dot).normalized;
                    var ray=turn*neutral;
                    float cosine=Vector3.Dot(ray,axis);
                    if(cosine<.669f)continue;
                    var e=joint;var m=Vector3.Lerp(joint,goal,.57f);var w=goal;var p=point;
                    if(Resolve(ref e,.075f)||Resolve(ref m,.065f)||Resolve(ref w,.052f)||Resolve(ref p,.044f)||Cost(point)>.009f)continue;
                    var roll=Vector3.Cross(ray,axis);
                    armTurn=turn*armTurn;
                    hand=new Quaternion(roll.x,roll.y,roll.z,1+cosine).normalized*armTurn;
                    elbow=joint;wrist=goal;
                    return true;
                }
                return false;
            }
            void ReserveTurn(Vector3 shoulder,ref Vector3 elbow,ref Vector3 wrist,Vector3 offset,
                    ref Quaternion armTurn,ref Quaternion hand,bool held=false,Vector3 lastE=default,Vector3 lastW=default,bool shortOnly=false){
                var up=elbow-shoulder;var fore=wrist-elbow;var pad=hand*offset;
                float upper=up.magnitude,lower=fore.magnitude,h=pad.magnitude;
                if(upper<.01f||lower<.01f||h<.01f)return;
                var initial=fore/lower;var neutral=armTurn*offset/h;
                float best=float.MaxValue;
                var baseTurn=armTurn;
                var vu=Vector3.zero;var vf=Vector3.zero;var vp=Vector3.zero;
                var centre=joints[arm];var line=joints[arm+1]-centre;
                float inv=1/Mathf.Max(.00001f,line.sqrMagnitude);
                // Project the partner's forearm into the radius/height plane
                // about the pelvis. This approximates the volume swept during
                // a turn, including the space between the two sampled angles.
                // Treat it as a soft preference only. The actual frame still
                // has to satisfy every capsule, reach and joint constraint.
                var pivot=joints[0];
                var a0=joints[arm+1]-pivot;var b0=joints[arm+2]-pivot;
                float r0=Mathf.Sqrt(a0.x*a0.x+a0.z*a0.z);
                float r1=Mathf.Sqrt(b0.x*b0.x+b0.z*b0.z);
                var sweptAxis=new Vector3(r1-r0,b0.y-a0.y,0);
                float denom=Mathf.Max(.0001f,sweptAxis.sqrMagnitude);
                // A high, oversized guard leaves little slack. Prefer the
                // near solve there, and on entry from an oblique angle.
                float drop=(centre.y-joints[arm+1].y)/Mathf.Max(.1f,size);
                float room=Mathf.Max(Ramp(.20f,.24f,drop),Ramp(1.14f,1.02f,size));
                float square=held?1:Ramp(.29f,.16f,Mathf.Abs((joints[6]-joints[12]).normalized.x));
                // A shallow bend leaves some clearance even on a larger rig.
                // Fade before the elbow reaches the low guard region.
                float shallow=Ramp(.01f,.10f,drop)*Ramp(.21f,.17f,drop)*Ramp(1.02f,1.14f,size);
                // When a tall guard rises above the elbow line, prepare
                // clearance on the outer flank before the turn closes.
                float opening=Ramp(1.06f,1.15f,size)*Ramp(.21f,.174f,drop);
                // A thick sleeve already takes up the outside clearance when folded.
                float fold=Ramp(.78f,.49f,Vector3.Dot(line.normalized,(b0-a0).normalized));
                opening*=1-Mathf.Max(fold,Ramp(.067f,.02f,Mathf.Abs(drop)))*Ramp(.101f,.126f,sleeve);
                float guide=shortOnly?0:(Mathf.Lerp(.21f*room+.09f*shallow,.17f,opening))*square;
                Vector3 SweepGuard(Vector3 point,float radius){
                    var d=point-pivot;
                    var v=new Vector3(d.x,0,d.z);
                    var delta=new Vector3(v.magnitude-r0,d.y-a0.y,0);
                    var gap=delta-sweptAxis*Mathf.Clamp01(Vector3.Dot(sweptAxis,delta)/denom);
                    float length=gap.magnitude;
                    radius+=.003f*opening;
                    if(length>=radius)return Vector3.zero;
                    var radial=(v.normalized*gap.x+Vector3.up*gap.y)*((radius-length)/Mathf.Max(.0001f,length));
                    float blend=opening*Ramp(.825f,.815f,length/radius);
                    if(blend<=0)return radial;
                    var flank=(v.normalized+Vector3.up*Mathf.Clamp(-sweptAxis.y*90,-1,1)).normalized;
                    return Vector3.Lerp(radial,flank*(radius-length),blend);
                }
                for(int i=0;i<180;i++){
                    var e=shoulder+up;var w=e+fore;var m=Vector3.Lerp(e,w,.57f);var p=w+pad;
                    var de=TurnSpace(e,.074f,.014f,held);
                    var dm=TurnSpace(m,.064f,.014f,held);
                    var dw=TurnSpace(w,.051f,.028f,held);
                    var reach=TurnSpace(p,.046f,.032f,held,true);
                    // Do not let a distant turn dominate the current purchase.
                    if(!held&&!shortOnly){
                        de+=.45f*TurnSpace(e,.074f,.019f,true);
                        dm+=.45f*TurnSpace(m,.064f,.019f,true);
                        dw+=.45f*TurnSpace(w,.051f,.033f,true);
                        reach+=.45f*TurnSpace(p,.046f,.041f,true,true);
                    }
                    if(guide>0){
                        de+=guide*SweepGuard(e,forearm+.077f);
                        dm+=guide*SweepGuard(m,forearm+.066f);
                        dw+=guide*SweepGuard(w,forearm+.053f);
                    }
                    float loss=reach.sqrMagnitude+de.sqrMagnitude+dm.sqrMagnitude+dw.sqrMagnitude;
                    if(i==0&&loss<1e-9f)return;
                    var axis=fore/lower;
                    float dot=Vector3.Dot(initial,axis);
                    if(dot<.65f)return;
                    var cross=Vector3.Cross(initial,axis);
                    var turn=new Quaternion(cross.x,cross.y,cross.z,1+dot).normalized;
                    var ray=turn*neutral;var dir=pad/h;
                    float cosine=Vector3.Dot(ray,dir);
                    var a=e;var b=m;var d=w;var tip=p;
                    bool continuous=!held||((e-lastE).sqrMagnitude<=.0025f&&(w-lastW).sqrMagnitude<=.0025f);
                    if(continuous&&loss<best&&cosine>=.669f&&!Resolve(ref a,.074f)&&!Resolve(ref b,.064f)&&
                       !Resolve(ref d,.051f)&&Cost(p)<.0095f&&!Resolve(ref tip,.043f)){
                        best=loss;
                        if(i>0){
                            var roll=Vector3.Cross(ray,dir);
                            armTurn=turn*baseTurn;
                            hand=new Quaternion(roll.x,roll.y,roll.z,1+cosine).normalized*armTurn;
                            elbow=e;wrist=w;
                        }
                        if(loss<1e-8f)return;
                    }
                    a=e;b=m;d=w;tip=p;
                    Resolve(ref a,.075f);Resolve(ref b,.065f);Resolve(ref d,.052f);Resolve(ref tip,.0464f);
                    var site=centre+line*Mathf.Clamp01(Vector3.Dot(tip-centre,line)*inv);
                    tip=site+Vector3.ClampMagnitude(tip-site,sleeve+.059f);
                    float soft=i<85?.65f:i<140?.12f:.002f;
                    de=de*soft+(a-e);dm=dm*soft+(b-m);dw=dw*soft+(d-w);
                    var dp=tip-p+soft*reach;
                    if(held){
                        de+=lastE+Vector3.ClampMagnitude(e-lastE,.049f)-e;
                        dw+=lastW+Vector3.ClampMagnitude(w-lastW,.049f)-w;
                    }
                    float bend=.14f*Mathf.Max(0,.69f-cosine);
                    vu=.72f*vu+.39f*de+.25f*dm+.18f*dw+.19f*dp;
                    vf=.72f*vf+.2f*dm+.38f*dw+.36f*dp+dir*bend;
                    vp=.72f*vp+.63f*dp+ray*bend;
                    up=upper*(up+vu).normalized;fore=lower*(fore+vf).normalized;pad=h*(pad+vp).normalized;
                }
            }

            Quaternion FitHand(Vector3 shoulder,ref Vector3 elbow,ref Vector3 wrist,Vector3 offset,float weight,out Quaternion armTurn){

                armTurn=SeatArm(shoulder,ref elbow,ref wrist,offset,weight);
                // The wrist can flex independently of the forearm. Search a
                // cone about the current palm ray without moving either joint.
                if(weight<=.78f)return armTurn;
                var ray=armTurn*offset;
                float length=ray.magnitude;
                if(length<.01f)return armTurn;
                float best=Cost(wrist+ray);
                if(best<.004f)return ClearArm(shoulder,ref elbow,ref wrist,offset,.84f*Mathf.SmoothStep(0,1,(weight-.78f)/.22f),ref armTurn,armTurn);
                var axis=ray/length;
                var across=Vector3.Cross(axis,Vector3.up);
                if(across.sqrMagnitude<.01f)across=Vector3.Cross(axis,Vector3.forward);
                across=across.normalized;
                var around=Vector3.Cross(axis,across);
                var turn=Quaternion.identity;
                float limit=.84f*Mathf.SmoothStep(0,1,(weight-.78f)/.22f);
                for(int ring=1;ring<=9&&best>.001f;ring++){
                    float tilt=limit*ring/9;
                    float sin=Mathf.Sin(tilt),cos=Mathf.Cos(tilt);
                    for(int k=0;k<24;k++){
                        float angle=k*(Mathf.PI/12);
                        var dir=axis*cos+(across*Mathf.Cos(angle)+around*Mathf.Sin(angle))*sin;
                        var site=wrist+dir*length;
                        float cost=Cost(site)+.001f*tilt;
                        if(cost>=best||Resolve(ref site,.043f))continue;
                        var spin=Vector3.Cross(axis,dir);
                        turn=new Quaternion(spin.x,spin.y,spin.z,1+cos).normalized;
                        best=cost;
                    }
                }
                var palmTurn=turn*armTurn;
                if(weight>.98f&&Cost(wrist+palmTurn*offset)>.009f)
                    Regrasp(shoulder,ref elbow,ref wrist,offset,limit,ref armTurn,ref palmTurn);
                return ClearArm(shoulder,ref elbow,ref wrist,offset,limit,ref armTurn,palmTurn);
            }
            // Follow the last clean purchase through small guard movements.
            // Transport the wrist with the sleeve and project the elbow back
            // onto the two-link circle. Never interpolate through an obstruction.
            internal bool CarryPurchase(ref Vector3 shoulder,Vector3 restShoulder, Vector3 lastAnchor,Vector3 lastWrist,Vector3 lastElbow,Vector3 lastPad,
                    Vector3 offset,ref Vector3 elbow,ref Vector3 wrist,ref Quaternion armTurn,ref Quaternion palmTurn){
                var drift=anchor-lastAnchor;
                if(drift.sqrMagnitude>.0121f||offset.sqrMagnitude<.0001f)return false;
                float step=Mathf.Max((wrist-lastWrist).sqrMagnitude,(elbow-lastElbow).sqrMagnitude);
                if(step<.0004f)return false;
                float upper=(elbow-shoulder).magnitude,lower=(wrist-elbow).magnitude;
                float h=offset.magnitude;
                var oldFore=(wrist-elbow).normalized;
                var neutral=armTurn*offset;
                var centre=joints[arm];var line=joints[arm+1]-centre;
                float inv=1/Mathf.Max(.00001f,line.sqrMagnitude);
                if(lastPad.sqrMagnitude>1e-8f){
                    // Treat the shoulder, elbow and palm as a coupled chain.
                    // A wrist-only solve can flip the whole arm near extension.
                    var fore0=lastWrist-lastElbow;
                    for(int sample=0;sample<24;sample++){
                        int seed=sample<3?sample:sample<19?2:sample-16;
                        if(sample==3&&step<=.0025f)return false;
                        // A very fast turn can physically require more than 50 mm.
                        // After the bounded attempts, prefer a close valid
                        // grip to a jump across the entire reach circle.
                        // If the old side is trapped and the fallback would jump
                        // over 35 cm, approach from the new side. Reduce the
                        // worst joint displacement without relaxing grip,
                        // reach or the wrist cone. Still report jumps >50 mm.
                        if(seed>=4&&step<.35f*.35f)break;
                        float maxStep=seed<3?.05f:seed==3?.092f:Mathf.Sqrt(step)*(seed==4?0.71f:seed==5?0.81f:seed==6?.87f:.94f);
                        float keepNear=maxStep-.0001f;
                        var shift=seed==1?Vector3.zero:drift;
                        var pivot=shoulder;
                        var upperVec=lastElbow+shift*.45f-shoulder;
                        var lowerVec=fore0+shift*.55f;
                        var pad=lastPad;
                        // If the old palm is pinched between two capsules,
                        // try eight tangent directions from either elbow pole.
                        // All sixteen must respect the same 50 mm limit.
                        if(sample>=3&&sample<19){
                            int k=sample-3;
                            var spoke=Vector3.Cross(fore0,Vector3.up).normalized;
                            if(spoke.sqrMagnitude<.1f)spoke=Vector3.right;
                            float theta=k*(Mathf.PI*.25f);
                            var reach=spoke*Mathf.Cos(theta)+Vector3.Cross(fore0.normalized,spoke)*Mathf.Sin(theta);
                            pad=fore0.normalized*h+reach*(h*.94f);
                            upperVec+=reach*(k<8?.02f:-.03f);
                            lowerVec+=reach*.018f;
                        }
                        if(seed>=4){upperVec=elbow-shoulder;lowerVec=wrist-elbow;pad=palmTurn*offset;}
                        Vector3 vu=default,vf=default,vp=default,vs=default;
                        for(int pass=0;pass<(seed>=4?195:seed==3?100:seed==2?240:drift.sqrMagnitude>.0025f?96:460);pass++){
                            if(upperVec.sqrMagnitude<1e-8f||lowerVec.sqrMagnitude<1e-8f||pad.sqrMagnitude<1e-8f)break;
                            var upperDir=upperVec.normalized;
                            var fore=lowerVec.normalized;
                            var dir=pad.normalized;
                            upperVec=upperDir*upper;lowerVec=fore*lower;pad=dir*h;
                            var joint=pivot+upperVec;
                            var goal=joint+lowerVec;
                            var point=goal+pad;
                            var spin=Vector3.Cross(oldFore,fore);
                            float dot=Vector3.Dot(oldFore,fore);
                            if(dot<-.9999f)break;
                            var turn=new Quaternion(spin.x,spin.y,spin.z,1+dot).normalized;
                            var ray=turn*neutral/h;
                            float cosine=Vector3.Dot(dir,ray);
                            var mid=Vector3.Lerp(joint,goal,.57f);
                            var e=joint;var m=mid;var w=goal;var palm=point;
                            if(cosine>=.668f&&(joint-lastElbow).sqrMagnitude<=maxStep*maxStep&&(goal-lastWrist).sqrMagnitude<=maxStep*maxStep&&
                               !Resolve(ref e,.074f)&&!Resolve(ref m,.064f)&&!Resolve(ref w,.051f)&&
                               Cost(point)<.0098f&&!Resolve(ref palm,.043f)){
                                var roll=Vector3.Cross(ray,dir);
                                armTurn=turn*armTurn;
                                palmTurn=new Quaternion(roll.x,roll.y,roll.z,1+cosine).normalized*armTurn;
                                shoulder=pivot;elbow=joint;wrist=goal;
                                if(seed<3)ReserveTurn(shoulder,ref elbow,ref wrist,offset,ref armTurn,ref palmTurn,true,lastElbow,lastWrist);
                                return true;
                            }
                            e=joint;m=mid;w=goal;palm=point;
                            Resolve(ref e,.07412f);Resolve(ref m,.06412f);Resolve(ref w,.0514f);Resolve(ref palm,.04604f);
                            var site=centre+line*Mathf.Clamp01(Vector3.Dot(palm-centre,line)*inv);
                            palm=site+Vector3.ClampMagnitude(palm-site,sleeve+.060f);
                            var de=e-joint+(lastElbow+Vector3.ClampMagnitude(joint-lastElbow,keepNear)-joint);
                            var dm=m-mid;
                            var dw=w-goal+(lastWrist+Vector3.ClampMagnitude(goal-lastWrist,keepNear)-goal);
                            var dp=palm-point;
                            var bend=.15f*Mathf.Max(0,.681f-cosine);
                            var pull=.55f*de+.30f*dm+.22f*dw+.21f*dp;
                            // Momentum helps a tight grip slide around a folded guard.
                            if(seed==2){
                                vs=.81f*vs+pull;
                                vu=.81f*vu+pull;
                                vf=.81f*vf+.24f*dm+.44f*dw+.37f*dp+dir*bend;
                                vp=.81f*vp+.71f*dp+ray*bend;
                                pivot=restShoulder+Vector3.ClampMagnitude(pivot+vs-restShoulder,.033f);
                                upperVec+=vu;lowerVec+=vf;pad+=vp;
                                continue;
                            }
                            pivot=restShoulder+Vector3.ClampMagnitude(pivot+pull-restShoulder,.033f);
                            upperVec+=pull;
                            lowerVec+=.24f*dm+.44f*dw+.37f*dp+dir*bend;
                            pad+=.71f*dp+ray*bend;
                        }
                    }
                }
                // Search a small neighbourhood of the transported wrist when
                // the first three poses graze a moving guard. Each candidate
                // still has to clear every capsule and the wrist cone.
                // A crowded grip can also need a change in the elbow pole.
                // Try a second set around the last wrist only on large jumps.
                for(int k=0;k<(step>.0025f?579:99);k++){
                    var goal=lastWrist+drift;
                    Vector3 anchoredElbow=default;
                    if(k>=339){
                        // Near extension a small wrist movement can flip the
                        // elbow. Anchor the elbow first and project outward.
                        int i=k-339;
                        var shift=gripRing[i]*(i<48?.75f:i<96?.9f:i<144?.84f:i<192?.59f:.5f);
                        var eAxis=(lastElbow+drift*.45f+shift-shoulder).normalized;
                        if(eAxis.sqrMagnitude<.99f)continue;
                        var safe=anchoredElbow=shoulder+upper*eAxis;
                        if((goal-safe).sqrMagnitude<1e-9f)continue;
                        goal=safe+lower*(goal-safe).normalized;
                    }else if(k>=99){
                        int i=k-99;
                        goal=lastWrist+drift*.6f+gripRing[i]*(i<48?.85f:i<96?1.25f:i<144?1.05f:i<192?.66f:.54f);
                    }else if(k>=3)goal+=gripRing[k-3]*(k<51?1.65f:1.84f);
                    if(k==1)goal=lastWrist+.5f*drift;
                    if(k==2)goal=lastWrist;
                    var delta=goal-shoulder;
                    float d=delta.magnitude;
                    if(d>=upper+lower-.0001f||d<=Mathf.Abs(upper-lower)+.0001f)continue;
                    var axis=delta/d;
                    var pole=Vector3.ProjectOnPlane(lastElbow-shoulder,axis).normalized;
                    if(pole.sqrMagnitude<.99f)continue;
                    float t=(upper*upper-lower*lower+d*d)/(2*d);
                    var joint=shoulder+t*axis+Mathf.Sqrt(Mathf.Max(0,upper*upper-t*t))*pole;
                    if(k>=339)joint=anchoredElbow;
                    else if(k>=99){
                        float bend=Mathf.Sqrt(Mathf.Max(0,upper*upper-t*t));
                        var pivot=shoulder+t*axis;
                        joint=pivot+bend*Swivel(pole,axis,pivot,bend,goal,1);
                    }else if(k>=3){
                        var free=joint;
                        if(Resolve(ref free,.075f)){
                            var next=Vector3.ProjectOnPlane(free-shoulder,axis).normalized;
                            if(next.sqrMagnitude>.99f)joint=shoulder+t*axis+Mathf.Sqrt(Mathf.Max(0,upper*upper-t*t))*next;
                        }
                    }
                    float travel=Mathf.Max((joint-lastElbow).sqrMagnitude,(goal-lastWrist).sqrMagnitude);
                    if(travel>=step||travel>.0025f)continue;
                    var probe=joint;var mid=Vector3.Lerp(joint,goal,.57f);var distal=goal;
                    if(Resolve(ref probe,.074f)||Resolve(ref mid,.064f)||Resolve(ref distal,.051f))continue;
                    var fore=(goal-joint).normalized;
                    float dot=Vector3.Dot(oldFore,fore);
                    if(dot<-.9f)continue;
                    var spin=Vector3.Cross(oldFore,fore);
                    var turn=new Quaternion(spin.x,spin.y,spin.z,1+dot).normalized;
                    var ray=turn*neutral/h;
                    var point=goal+ray*h;
                    for(int attempt=0;attempt<4;attempt++){
                        var site=centre+line*Mathf.Clamp01(Vector3.Dot(point-centre,line)*inv);
                        var desired=site+(point-site).normalized*(sleeve+.047f);
                        Resolve(ref desired,.045f);
                        var dir=(desired-goal).normalized;
                        if(dir.sqrMagnitude<.99f)break;
                        if(Vector3.Dot(dir,ray)<Mathf.Cos(.839f)){
                            if(k<99)break;
                            var side=Vector3.ProjectOnPlane(dir,ray).normalized;
                            if(side.sqrMagnitude<.99f)break;
                            dir=ray*Mathf.Cos(.839f)+side*Mathf.Sin(.839f);
                        }
                        point=goal+dir*h;
                        var palm=point;
                        if(Cost(point)>(k>=99?.0098f:.006f)||Resolve(ref palm,.043f))continue;
                        var roll=Vector3.Cross(ray,dir);
                        armTurn=turn*armTurn;
                        palmTurn=new Quaternion(roll.x,roll.y,roll.z,1+Vector3.Dot(ray,dir)).normalized*armTurn;
                        elbow=joint;wrist=goal;
                        return true;
                    }
                }
                return false;
            }
            // With the wrist located, the elbow is free to travel on the
            // circle about the shoulder-to-wrist line. Rotate the arm and
            // compensate at the wrist. Preserve bone lengths, the contact
            // patch and the same wrist flex bound as FollowSleeve.
            Quaternion ClearArm(Vector3 shoulder,ref Vector3 elbow,ref Vector3 wrist,Vector3 offset,
                                float limit,ref Quaternion armTurn,Quaternion palmTurn){
                var mid=Vector3.Lerp(elbow,wrist,.57f);var e=elbow;
                if(!Resolve(ref e,.074f)&&!Resolve(ref mid,.064f))return palmTurn;
                var axis=(wrist-shoulder).normalized;
                if(axis.sqrMagnitude<.99f)return palmTurn;
                var centre=shoulder+axis*Vector3.Dot(elbow-shoulder,axis);
                var radius=elbow-centre;
                // A near-straight arm has no useful swivel circle. It can
                // still bend if the wrist slides along the sleeve.
                if(radius.sqrMagnitude<.000025f){
                    if(limit>.83f)Regrasp(shoulder,ref elbow,ref wrist,offset,limit,ref armTurn,ref palmTurn);
                    return palmTurn;
                }
                var tangent=Vector3.Cross(axis,radius);
                var palm=palmTurn*offset;
                var neutral=armTurn*offset;
                float cos=Mathf.Cos(limit),sin=Mathf.Sin(limit),length=offset.magnitude;
                float best=Cost(wrist+palm);
                float threshold=Mathf.Min(.0097f,best+.001f);
                for(int j=1;j<=48;j++){
                    float angle=(j%2==1?1:-1)*((j+1)/2)*(.0872664626f);
                    var test=centre+radius*Mathf.Cos(angle)+tangent*Mathf.Sin(angle);
                    if((test-elbow).sqrMagnitude>.0324f)continue;
                    var probe=test;mid=Vector3.Lerp(test,wrist,.57f);
                    if(Resolve(ref probe,.074f)||Resolve(ref mid,.064f))continue;
                    var spin=axis*Mathf.Sin(.5f*angle);
                    var q=new Quaternion(spin.x,spin.y,spin.z,Mathf.Cos(.5f*angle));
                    var ray=q*neutral;
                    if(Vector3.Dot(ray,palm)>=cos*length*length){
                        if(best>=.01f)continue;
                        armTurn=q*armTurn;elbow=test;
                        return palmTurn;
                    }
                    var lateral=Vector3.ProjectOnPlane(palm,ray).normalized;
                    if(lateral.sqrMagnitude<.99f)continue;
                    var dir=ray*(cos/length)+lateral*sin;
                    var point=wrist+dir*length;
                    if(Cost(point)>threshold||Resolve(ref point,.043f))continue;
                    armTurn=q*armTurn;elbow=test;
                    var roll=Vector3.Cross(ray/length,dir);
                    return new Quaternion(roll.x,roll.y,roll.z,1+cos).normalized*armTurn;
                }
                // A fixed wrist can leave every point of the elbow circle
                // inside a folded guard. Try the bounded two-link solve, which
                // also tests both forearm capsules before accepting a move.
                if(limit>.83f)
                    Regrasp(shoulder,ref elbow,ref wrist,offset,limit,ref armTurn,ref palmTurn);
                return palmTurn;
            }
            // The closest palm direction alone can run into the other forearm.
            // Test a small wrist translation with a matched two-link elbow bend
            // and wrist rotation. A failed search leaves the original release.
            // Reuse the wrist directions and elbow pivots across fighters.
            // Search the original rings first, then fill their largest gaps
            // only for a blocked arm that could not keep full purchase.
            static readonly Vector3[] gripRing=BuildGripRing();
            static readonly Vector2[] elbowRing=BuildElbowRing();
            static Vector3[] BuildGripRing(){
                var ring=new Vector3[576];
                for(int j=0;j<ring.Length;j++){
                    float level=1-(2*(j%48)+1)/48f,angle=j*2.39996323f;
                    float r=Mathf.Sqrt(1-level*level);
                    float reach=j<192?.008f*(1<<(j/48)):j<240?.088f:j<288?.112f:j<336?.101f:.112f;
                    // A second set fills holes at intermediate reach, without
                    // increasing the maximum slide or relaxing clearance.
                    if(j>=384)reach=.058f+.018f*((j-384)/48);
                    ring[j]=new Vector3(r*Mathf.Cos(angle),level,r*Mathf.Sin(angle))*reach;
                }
                return ring;
            }
            static Vector2[] BuildElbowRing(){
                var ring=new Vector2[24];
                for(int k=0;k<ring.Length;k++){
                    float phase=k<12?(k%2==0?1:-1)*((k+1)/2)*(Mathf.PI/6):((k-12)+.5f)*(Mathf.PI/6);
                    ring[k]=new Vector2(Mathf.Cos(phase),Mathf.Sin(phase));
                }
                return ring;
            }
            void Regrasp(Vector3 shoulder,ref Vector3 elbow,ref Vector3 wrist,Vector3 offset,
                         float limit,ref Quaternion armTurn,ref Quaternion palmTurn){
                var start=joints[arm];
                var axis=joints[arm+1]-start;
                var along=axis/Mathf.Max(.00001f,axis.sqrMagnitude);
                float u=(elbow-shoulder).magnitude,l=(wrist-elbow).magnitude,h=offset.magnitude;
                var closest=start+axis*Mathf.Clamp01(Vector3.Dot(shoulder-start,along));
                // Even a straight arm must reach the outside of the sleeve.
                if(l<.001f||u<.001f||(shoulder-closest).magnitude>u+l+h+sleeve+.060f)return;
                var upper=elbow-shoulder;
                var lower=(wrist-elbow)/l;
                var bound=Mathf.Cos(limit);var sine=Mathf.Sin(limit);
                var neutral=armTurn*offset;
                var original=palmTurn*offset;
                var basePoint=wrist+original;
                var e=elbow;var w=wrist;var a=armTurn;var p=palmTurn;
                float best=.009f;
                // Probe along the actual obstruction normal before the fallback
                // directions. Preserve the original two-link and wrist limits.
                var eFree=elbow;
                var middle=Vector3.Lerp(elbow,wrist,.57f);
                var mFree=middle;
                Resolve(ref eFree,.074f); Resolve(ref mFree,.064f);
                var escape=(mFree-middle+eFree-elbow).normalized;
                var lateral=Vector3.Cross(escape,axis).normalized;
                var axial=Vector3.Cross(lateral,escape);
                // If the local patch is completely occluded, slide farther along
                // the same upper arm. Search from the shoulder-facing surface.
                // In this cylindrical pass bound the correction to 280 mm at the
                // wrist and 420 mm at the elbow. Preserve lengths and flexion.
                int sweep=gripRing.Length+96;
                var outward=Vector3.ProjectOnPlane(shoulder-start,axis).normalized;
                var aroundArm=Vector3.Cross(axis.normalized,outward);
                // End caps can be the only exposed surface on a folded,
                // heavy arm. Approach those caps from the shoulder side.
                // Only if no cylinder solution exists, allow a different
                // side of the guard (400/500 mm from the rejected pose).
                // CarryPurchase limits motion relative to a previous hold.
                int caps=sweep+576;
                for(int j=0;j<caps+384;j++){
                    if(j==caps){if(best<.0185f)break;best=.027f;}
                    if(j==sweep&&best<.0185f)break;
                    if(j==gripRing.Length){if(best<.0135f)break;best=.0185f;}
                    if(j==288){if(best<.009f)break;best=.0135f;}
                    if(j==384&&best<.0135f)break;
                    if(j%48==0&&best<.008f)break;
                    // Try small slips first. With an obstructed elbow, allow the
                    // hand to slide up to 112 mm along the same upper arm. Keep
                    // the original bone lengths and wrist flexion limit.
                    Vector3 delta;
                    if(j>=caps){
                        int n=j-caps;
                        var end=start+axis;
                        var close=(shoulder-end).normalized;
                        var right=Vector3.Cross(close,Vector3.up).normalized;
                        var up=Vector3.Cross(right,close);
                        var circle=elbowRing[n%24];
                        float spread=.18f+.39f*((n/24)%4);
                        var aim=(close+spread*(right*circle.x+up*circle.y)).normalized;
                        delta=end+aim*(sleeve+.075f+.018f*(n/96))-wrist;
                        if(delta.sqrMagnitude>.16f)continue;
                    }else if(j>=sweep){
                        int i=j-sweep;
                        var radial=elbowRing[i%24];
                        var targetAxis=start+axis*((i/24)%6*.2f);
                        var near=outward*radial.x+aroundArm*radial.y;
                        delta=targetAxis+near*(sleeve+(i<144?.102f:i<288?.124f:i<432?.077f:.063f))-wrist;
                        if(delta.sqrMagnitude>.0784f)continue;
                    }else if(j<gripRing.Length)delta=gripRing[j];
                    else{
                        int n=j-gripRing.Length;
                        var line=elbowRing[n%24];
                        float width=n%24<12?.32f:.74f;
                        delta=(escape+width*(line.x*lateral+line.y*axial)).normalized*(.052f+.020f*(n/24));
                    }
                    var target=wrist+delta;
                    var direction=target-shoulder;
                    float d=direction.magnitude;
                    if(d>u+l-.001f||d<Mathf.Abs(u-l)+.001f||Resolve(ref target,.051f))continue;
                    direction/=d;
                    var pole=Vector3.ProjectOnPlane(upper,direction).normalized;
                    if(pole.sqrMagnitude<.95f){
                        pole=Vector3.ProjectOnPlane(escape,direction).normalized;
                        if(pole.sqrMagnitude<.95f)continue;
                    }
                    float t=(u*u-l*l+d*d)/(2*d);
                    var tangentPole=Vector3.Cross(direction,pole);
                    float bend=Mathf.Sqrt(Mathf.Max(0,u*u-t*t));
                    int count=j<288?12:24;
                    for(int kPole=0;kPole<count;kPole++){
                        var spinPair=elbowRing[kPole];
                        var joint=shoulder+direction*t+(pole*spinPair.x+tangentPole*spinPair.y)*bend;
                        // A deep fold can put the starting pole on the wrong side of
                        // the sleeve. Permit additional swivel on the rescue pass
                        // only, still enforcing bone lengths and the palm cone.
                        bool rescue=j>=288;
                        if((joint-elbow).sqrMagnitude>(j>=caps?.25f:j>=sweep?.1764f:rescue?.1024f:.06f))continue;
                        var mid=Vector3.Lerp(joint,target,.57f);var testElbow=joint;
                        if(Resolve(ref mid,.064f)||Resolve(ref testElbow,.074f))continue;
                        var fore=(target-joint)/l;
                        if(Vector3.Dot(lower,fore)<(j>=caps?-.62f:j>=sweep?-.18f:rescue?.32f:.58f))continue;
                        var spin=Vector3.Cross(lower,fore);
                        var q=new Quaternion(spin.x,spin.y,spin.z,1+Vector3.Dot(lower,fore)).normalized;
                        var ray=q*neutral;
                        var point=basePoint+delta;
                        for(int k=0;k<4;k++){
                            var center=start+axis*Mathf.Clamp01(Vector3.Dot(point-start,along));
                            var projected=center+(point-center).normalized*(sleeve+.047f);
                            Resolve(ref projected,.045f);
                            var dir=(projected-target).normalized;
                            if(Vector3.Dot(ray,dir)<h*bound){
                                var tangent=Vector3.ProjectOnPlane(dir,ray).normalized;
                                if(tangent.sqrMagnitude<.95f)break;
                                dir=ray*(bound/h)+tangent*sine;
                            }
                            point=target+dir*h;
                            float patch=Cost(point);
                            // A geometrically close palm can still lose purchase on
                            // an oblique sleeve. Keep searching in that case.
                            if(patch>=.0099f)continue;
                            float score=patch+.033f*delta.magnitude+.013f*(point-basePoint).magnitude+.012f*(joint-elbow).magnitude;
                            var site=point;
                            if(score>=best||Resolve(ref site,.043f))continue;
                            best=score;
                            e=joint;w=target;a=q*armTurn;
                            var roll=Vector3.Cross(ray,dir);
                            p=new Quaternion(roll.x,roll.y,roll.z,h+Vector3.Dot(ray,dir)).normalized*a;
                        }
                    }
                    if(best<.002f)break;
                }
                elbow=e;wrist=w;armTurn=a;palmTurn=p;
            }
            Quaternion SeatArm(Vector3 shoulder,ref Vector3 elbow,ref Vector3 wrist,Vector3 offset,float weight){
                Quaternion total=Quaternion.identity;
                if(weight<=.78f)return total;
                var start=joints[arm];
                var axis=joints[arm+1]-start;
                var along=axis/Mathf.Max(.00001f,axis.sqrMagnitude);
                float travel=.245f*Mathf.SmoothStep(0,1,(weight-.78f)/.22f);
                for(int k=0;k<7&&travel>.00025f;k++){
                    var pad=wrist+offset;
                    var radial=pad-start-axis*Mathf.Clamp01(Vector3.Dot(pad-start,along));
                    float gap=radial.magnitude-sleeve-.047f;
                    if(gap<=.0005f)break;
                    var goal=pad-radial.normalized*Mathf.Min(gap,travel);
                    Resolve(ref goal,.046f);
                    var best=Cost(pad);
                    var e=elbow;var w=wrist;var q=Quaternion.identity;
                    for(int pivot=0;pivot<2;pivot++){
                        Vector3 joint=pivot==0?elbow:shoulder;
                        var ray=pad-joint;
                        var change=Vector3.Cross(ray,goal-pad)*(.50f/Mathf.Max(.001f,ray.sqrMagnitude));
                        change=Vector3.ClampMagnitude(change,.052f);
                        for(int j=0;j<3;j++,change*=.5f){
                            var turn=new Quaternion(change.x,change.y,change.z,1).normalized;
                            var site=joint+turn*ray;
                            float cost=Cost(site);
                            if(cost>=best-.00001f||Resolve(ref site,.043f))continue;
                            var point=joint+turn*(wrist-joint);
                            var upper=joint+turn*(elbow-joint);
                            var mid=Vector3.Lerp(upper,point,.57f);var probe=point;
                            if(Resolve(ref mid,.064f)||Resolve(ref probe,.051f))continue;
                            e=upper;w=point;q=turn;best=cost;
                        }
                    }
                    var distance=(w+q*offset-pad).magnitude;
                    if(distance<.00005f)break;
                    travel-=distance;
                    elbow=e;wrist=w;offset=q*offset;total=q*total;
                }
                // Around a folded guard the normal may point directly along the
                // forearm. Solve the remaining bend on the elbow circle.
                Vector3 end=wrist+offset;
                float cost0=Cost(end);
                if(travel>.002f&&cost0>.005f){
                    var back=end-start;
                    float projection=Mathf.Clamp01(Vector3.Dot(back,along));
                    var radial=(back-axis*projection).normalized;
                    var outer=(elbow-shoulder).magnitude;
                    var inner=(end-elbow).magnitude;
                    float best=cost0;
                    Vector3 bestE=elbow,bestW=wrist;Quaternion bestQ=Quaternion.identity;
                    // Search both along and around the sleeve. A folded guard
                    // can obscure the nearest radial point while leaving a
                    // reachable site on the near side of the same segment.
                    var facing=Vector3.ProjectOnPlane(shoulder-start,axis).normalized;
                    // If the regular rays cannot reach the sleeve, sample the
                    // remaining surface around the bend and both hemispheres.
                    // Radial offsets preserve both bone lengths. Bound the
                    // elbow displacement and rotation. Skip this on a good fit.
                    var direction=axis.normalized;
                    var lateral=Vector3.Cross(direction,facing);
                    var lowerDirection=(end-elbow).normalized;
                    for(int j=0;j<121+224;j++){
                        if(j>=121&&best<=.0035f)break;
                        Vector3 site,outward;
                        if(j<121){
                            int lane=j%11, arc=j/11;
                            float shift=lane==0?0:(lane%2==1?1:-1)*((lane+1)/2)*.13f;
                            site=start+axis*(arc==9?0:arc==10?1:Mathf.Clamp01(projection+shift));
                            // At a sleeve end the nearest surface is the rounded cap.
                            outward=arc>=9?Vector3.Lerp((shoulder-site).normalized,radial,lane*.1f).normalized:
                                arc==0?radial:arc==1?facing:arc==2?(radial+facing).normalized:
                                arc<5?(radial+Vector3.Cross(axis.normalized,radial)*(arc==3?.56f:-.56f)).normalized:
                                (facing+Vector3.Cross(axis.normalized,facing)*((arc%2==1?1:-1)*(arc<7?.65f:1.3f))).normalized;
                        }else{
                            int k=j-121;
                            float angle=k*2.39996323f;
                            var normal=facing*Mathf.Cos(angle)+lateral*Mathf.Sin(angle);
                            float u=(k+.5f)/224;
                            float axial=Mathf.Clamp((u-.5f)*4,-1,1);
                            site=start+axis*(.5f+.5f*axial);
                            float cap=(u<.25f?4*u-1:u>.75f?4*u-3:0);
                            outward=normal*Mathf.Sqrt(1-cap*cap)+direction*cap;
                        }
                        var goal=site+outward*(sleeve+.047f);
                        for(int pass=0;pass<3;pass++)if(!Resolve(ref goal,.046f))break;
                        var ray=end+Vector3.ClampMagnitude(goal-end,travel)-shoulder;
                        float d=Mathf.Clamp(ray.magnitude,Mathf.Abs(outer-inner)+.001f,outer+inner-.001f);
                        var axisTo=ray.normalized;
                        float t=(outer*outer-inner*inner+d*d)/(2*d);
                        var circle=shoulder+axisTo*t;
                        var pole=Vector3.ProjectOnPlane(elbow-circle,axisTo).normalized;
                        if(pole.sqrMagnitude<.95f)continue;
                        var bend=Mathf.Sqrt(Mathf.Max(0,outer*outer-t*t));
                        var tangent=Vector3.Cross(axisTo,pole);
                        // Rotate the bend plane, without lengthening either bone.
                        for(int attempt=0;attempt<(j>=121?9:5);attempt++){
                            float slope=attempt==0?0:(attempt%2==1?1:-1)*(attempt<3?.24f:attempt<5?.52f:attempt<7?.82f:1.32f);
                            var e=circle+(pole+slope*tangent).normalized*bend;
                            if((e-elbow).sqrMagnitude>.0529f)continue;
                            var a=lowerDirection;
                            var b=(shoulder+d*axisTo-e).normalized;
                            float cosine=Vector3.Dot(a,b);
                            if(cosine<.58f)continue;
                            var cross=Vector3.Cross(a,b);
                            var q=new Quaternion(cross.x,cross.y,cross.z,1+cosine).normalized;
                            var w=e+q*(wrist-elbow);
                            var test=w+q*offset;
                            float score=Cost(test)+.017f*(w-wrist).magnitude+.012f*(e-elbow).magnitude;
                            var middle=Vector3.Lerp(e,w,.57f);var probe=w;
                            if(score>=best||Resolve(ref test,.043f)||Resolve(ref middle,.064f)||Resolve(ref probe,.051f))continue;
                            best=score;bestQ=q;bestE=e;bestW=w;
                            if(best<.0006f)break;
                        }
                        if(best<.0015f)break;
                    }
                    wrist=bestW;elbow=bestE;total=bestQ*total;
                }
                return total;
            }
            internal float Purchase(Vector3 pad)=>1-Mathf.SmoothStep(0,1,(Cost(pad)-.004f)/.012f);
            internal Vector3 Swivel(Vector3 pole,Vector3 axis,Vector3 pivot,float bend,Vector3 wrist,float weight){
                // Gradient along the elbow circle. The pole stays perpendicular
                // to the arm axis, so steering cannot stretch either bone.
                for(int step=0;step<8;step++){
                    var elbow=pivot+pole*bend;
                    var lower=Vector3.Lerp(elbow,wrist,.57f);
                    var e=elbow;var f=lower;
                    if(!(Resolve(ref e,.074f)|Resolve(ref f,.066f)))break;
                    var tangent=Vector3.Cross(axis,pole);
                    float delta=Vector3.Dot(tangent,(e-elbow)+3.6f*(f-lower))/Mathf.Max(.053f,bend);
                    float steer=Mathf.SmoothStep(0,1,Mathf.Min(1,weight*3f));
                    pole=(pole+tangent*(steer*Mathf.Clamp(delta,-.39f,.39f))).normalized;
                }
                return pole;
            }
        }
        static bool Clear(ref Vector3 palm,Vector3 a,Vector3 b,float radius,Vector3 fallback){
            var axis=b-a;
            var center=a+axis*Mathf.Clamp01(Vector3.Dot(palm-a,axis)/Mathf.Max(.000001f,axis.sqrMagnitude));
            var offset=palm-center;
            if(offset.sqrMagnitude>=radius*radius)return false;
            palm=center+radius*(offset.sqrMagnitude>.000001f?offset.normalized:fallback);
            return true;
        }
        // Immutable face lists for a dynamic, fixed-topology mesh. Give each
        // vertex one owner and retain index order, including faces across
        // partitions. No atomics, per-pose allocations or GPU readbacks.
        sealed class PoseNormals {
            readonly int[][] indices;
            readonly int count,lanes;
            readonly Action<int> fill;
            internal readonly Vector3[] result;
            Vector3[] points;
            internal PoseNormals(int n,System.Collections.Generic.IList<int> source,int workers){
                count=n;lanes=n>=12000?workers:1;
                result=new Vector3[n];indices=new int[lanes][];fill=Calculate;
                for(int lane=0;lane<lanes;lane++){
                    int first=count*lane/lanes,last=count*(lane+1)/lanes;
                    var local=new System.Collections.Generic.List<int>(source.Count/lanes);
                    for(int i=0;i<source.Count;i+=3){
                        int a=source[i],b=source[i+1],c=source[i+2];
                        if((a>=first&&a<last)||(b>=first&&b<last)||(c>=first&&c<last)){
                            local.Add(a);local.Add(b);local.Add(c);
                        }
                    }
                    indices[lane]=local.ToArray();
                }
            }
            internal void Solve(Vector3[] positions,MeshTeam team){
                points=positions;
                if(lanes==1)Calculate(0);else team.For(lanes,fill);
            }
            void Calculate(int lane){
                int start=count*lane/lanes,end=count*(lane+1)/lanes;
                var map=indices[lane];var v=points;var dst=result;
                Array.Clear(dst,start,end-start);
                for(int i=0;i<map.Length;i+=3){
                    int a=map[i],b=map[i+1],c=map[i+2];
                    var origin=v[a];
                    var n=Vector3.Cross(v[b]-origin,v[c]-origin);
                    if(a>=start&&a<end)dst[a]+=n;
                    if(b>=start&&b<end)dst[b]+=n;
                    if(c>=start&&c<end)dst[c]+=n;
                }
                for(int i=start;i<end;i++){
                    var n=dst[i];float d=n.sqrMagnitude;
                    dst[i]=d>1e-24f?n*(1/Mathf.Sqrt(d)):Vector3.up;
                }
            }
        }
        PoseNormals garmentNormals,limbNormals;
        // Pose and dress counters run only in the benchmark player. Accumulate
        // ticks without allocating or emitting logs during the measured loop.
        readonly long[] costs=new long[13];
        long stageClock;
        internal void ResetCosts()=>Array.Clear(costs,0,costs.Length);
        internal void ReportCosts(int count){
            Debug.Log(FormattableString.Invariant($"POSE_DETAIL number={fighter.number} wide_faces={DistanceFaces} wide_splits={DistanceSplits} original_splits={splits.Length} group_ms={Mean(9):F3} body_ms={Mean(10):F3} drape_ms={Mean(11):F3} surface_ms={Mean(12):F3}"));
            double Mean(int i)=>costs[i]*1000d/(count*(double)System.Diagnostics.Stopwatch.Frequency);
            Debug.Log(FormattableString.Invariant($"POSE_COST number={fighter.number} mesh={Mean(0):F3} prep={Mean(1):F3} anatomy={Mean(2):F3} pattern={Mean(3):F3} panels={Mean(4):F3} springs={Mean(5):F3} normals={Mean(6):F3} other={Mean(7):F3} finish={Mean(8):F3}"));
        }
        void MarkCost(int stage){
#if UNITY_STANDALONE_WIN || UNITY_EDITOR
            if(!BattleArena.timing)return;
            long tick=System.Diagnostics.Stopwatch.GetTimestamp();
            if(stage>=0)costs[stage]+=tick-stageClock;
            stageClock=tick;
#endif
        }
        internal void SkinFrame(bool overlap){
            PrepareDistance();
            solveHair=fieldBody==null&&hair&&hair.enabled;
            overlapDress=overlap&&fieldBody==null&&!classic&&!illustrated&&!gearHidden&&!anatomy&&!HeroOn;
            // ResolveSurface is optional only for the fully replaced donor.
            // Compute this on the main thread before starting any workers.
            deferDonorSurface=fieldBody==null&&!solveHair&&!sourcePose&&
                plates==null&&!shikoro&&HeroOn&&!visual.enabled;
            // Donor boots are cheap compared with the second actor's visible
            // skin and cloth. Freeze the field skeleton on the main thread and
            // overlap the visible solve instead. Paired grips still consume
            // this frame's fully dressed receiver, so keep their order intact.
            if(overlap&&fieldBody!=null&&bindPoints!=null&&!pair.Active){
                SolveMesh();
                fieldBody.Update(this,true);
                return;
            }
            if(overlap){
                (poseLane??(poseLane=new MeshLane(0))).Begin(skinJob);
                pendingSkin=true;return;
            }
            SolveMesh();
            Upload();
        }

        // Only the two independent arrays of fighter vertices run concurrently.
        // Finish the worker before reading its surface or beginning another pose.
        bool pendingField;
        internal void FinishPose(){
            if(!pendingSkin)return;
            pendingSkin=false;
            var error=poseLane.Wait();
            bool field=pendingField;pendingField=false;
            if(error!=null)throw new InvalidOperationException("Could not solve fighter mesh",error);
            if(field)fieldBody.PresentField(this);
            else Upload();
        }
        bool[] bootSamples,bootGroups;
        bool proxyPose;
        void SolveMesh(){
            MarkCost(-1);
            // A field actor uses the donor skeleton and boot patches in both modes.
            // The visible mesh rebuilds all other vertices from its own weights.
            bool proxy=fieldBody!=null&&!sourcePose&&bindPoints!=null;
            if(proxy&&bootSamples==null){
                bootSamples=new bool[rest.Length];
                for(int side=0;side<2;side++){
                    foreach(int i in soles[side])bootSamples[i]=true;
                    foreach(int i in footwear[side].heel)bootSamples[i]=true;
                    foreach(int i in footwear[side].ball)bootSamples[i]=true;
                }
                bootGroups=new bool[groupStart.Length-1];
                for(int g=0;g<bootGroups.Length;g++)
                    for(int k=groupStart[g];k<groupStart[g+1];k++)
                        if(bootSamples[groupVertices[k]]){bootGroups[g]=true;break;}
            }
            proxyPose=proxy;
            SkinGroups(sourcePose?rest:dressed,proxy?bootGroups:null);
            long stageStart=stageClock;MarkCost(9);
            ShapeLimbs();
            if(engaged){
                MeasureFeet();
                Plant(0,skinDelta);Plant(1,skinDelta);
            }
            // The field mesh is skinned in Upload from the solved skeleton.
            // Its donor is permanently hidden. During film, contact landmarks
            // and toes come from the field mesh, and side-view foot shadows
            // are disabled. Preserve the plant solve above, skip donor dressing.
            if(fieldBody!=null&&filmOpponent!=null&&!sourcePose)return;
            ApplyBody();
            if(proxy){
                // Retain live ankle alignment, gait offsets, heel/toe support and
                // ground clearance for Arcade shadows. The visible field actor
                // owns its own clothes, sleeves, footwear, hair and seam solve.
                if(!classic&&clip!=11){ClearGround(0);ClearGround(1);}
                MeasureFeet();
                return;
            }
            MarkCost(10);
            FitCuffs();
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
            MarkCost(11);
            deferredSurface=FullSurface&&deferDonorSurface;
            if(FullSurface&&fieldBody==null&&!deferredSurface)ResolveSurface();
            MarkCost(12);stageClock=stageStart;
            if(solveHair)Comb(skinFlash);
            MeasureFeet();
            PoseShoes();MarkCost(0);
            if(overlapDress){
                FitPanels(false,false);
                garmentNormals.Solve(clothVertices,meshTeam);
                MarkCost(6);
            }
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
            // Establish opaque armor and shield depth before the expensive
            // sculpt pass. Keep it ahead of scenery (2100).
            bool depthPass=skin.shader==detailShader||skin.shader==motionShader;
            skin.renderQueue=depthPass?2001:-1;
            if(depthPass){
                if(id==1)skin.EnableKeyword("SCULPT_MENPO");
                else if(id==2)skin.EnableKeyword("SCULPT_OPERATOR");
                else if(id==3)skin.EnableKeyword("SCULPT_NORSE");
            }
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
            MarkCost(-1);
            if(fieldBody!=null){if(bindPoints!=null)fieldBody.Update(this);return;}
            if(fighter.Rig==2){
                // The final belt frame is published by SolveMesh. Unity transforms
                // are touched here on the main thread only after the worker joins.
                var head=pose[headIndex];var chest=pose[3];
                if(dynamicPose){head=skull*head;chest=upper*chest;}
                gear.FitKit(head,chest,beltFrame,true,skinDelta);
            }
            UploadShoes();
            try{UpdateClothes();}finally{FinishAthlete();}
            // Collar and strips have settled. Overlap the cape with the
            // independent garment normals, then publish the same pose.
            bool mantleRunning=BeginMantle();MarkCost(7);
            try{
                if(clothing.enabled)PublishClothes();
                MarkCost(6);
                UploadSurfaces();
            }
            finally{if(mantleRunning)FinishMantle();}
            MarkCost(8);
        }
        void UploadSurfaces(){
            UploadCuffs();
            // All visible grooms and layered guards use a current surface.
            UploadGroom();
            if(shikoro)FitNeckGuard();
            if(plates!=null)foreach(var guard in plates)guard.Fit(FullSurface?surfacePoints:points);
            // The fully equipped Spartan uses the fitted body. CPU skinning
            // still drives scars, drape and attachments. The next visible
            // source pose uploads its own current geometry before rendering.
            Mesh target=FullSurface?refined:mesh;
            if(bodyFilter.sharedMesh!=target)bodyFilter.sharedMesh=target;
            // Keep the refined mesh selected even while the renderer is hidden.
            if(!visual.enabled&&HeroOn)return;
            const UnityEngine.Rendering.MeshUpdateFlags flags=UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds;
            if(target==refined){
                // Only positions and normals change during a pose. Upload
                // contiguous arrays and leave the static attributes on the GPU.
                refined.SetVertexBufferData(surfacePoints,0,0,surfacePoints.Length,0,flags);
                refined.SetVertexBufferData(surfaceNormals,0,0,surfaceNormals.Length,1,flags);
            }else{
                target.SetVertices(points,0,points.Length,flags);
                target.SetNormals(normals,0,normals.Length,flags);
                target.bounds=new Bounds(Vector3.up,new Vector3(5,4,4));
            }
            skin.SetFloat("_Impact",Mathf.Clamp01(skinFlash*.22f));
        }
        public void Dispose()
        {
            poseLane?.Dispose();poseLane=null;meshTeam.Dispose();
            root.gameObject.SetActive(false);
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
