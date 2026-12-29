using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gladiators
{
    /// <summary>Hand and prop geometry in metres. A pose only changes sockets, visibility and bow tension.</summary>
    public sealed partial class Equipment : IDisposable
    {
        readonly int id,number,clothTint;
        // Bloodlines uses the first twenty IDs for donors. Use the publication
        // number for finish and ornament and the donor only for socket geometry.
        readonly bool dressed;
        bool Detailed=>number>0&&!Bare;
        bool Service=>number>=71&&number<=100;
        bool Campaign=>number>=61&&number<=70;
        bool Bare=>number>=49&&number<=60;
        Transform leftGlove,rightGlove,rifleGloves,helmet,carrier,battleBelt,whip,utilityL,utilityR;
        Vector3 previousPoint,previousSpeed,gearBend,bendSpeed;
        bool followingKit;
        // Mesh jobs can read this snapshot without accessing Unity transforms.
        internal bool RifleActive { get; private set; }
        readonly Transform left, right, grip, main, spare, shield;
        readonly List<Mesh> built = new List<Mesh>();
        readonly List<GameObject> roots = new List<GameObject>();
        readonly Dictionary<int, Material> finishes = new Dictionary<int, Material>();
        readonly Shader shader;
        Texture2D leatherGrain, metalGrain;
        bool disposed;
        internal bool dropped;

        const int Iron = 0x414956, Steel = 0x94a4ae, Edge = 0xe2eaf0, Brass = 0xe4b869,
            Bronze = 0xa36a39, Wood = 0x80492c, Ash = 0xba8654, Ink = 0x222831,
            Hide = 0x492d21, Red = 0x922d25, Blue = 0x204458, Ivory = 0xd8c49d,
            Jade = 0x347d75, Obsidian = 0x18292d, Russet = 0x622b1d, Olive = 0x444a3d;
        const float Tau = 2f * Mathf.PI;
        static readonly float[] Reach = { .91f,.84f,.289f,.62f,.84f,1,.62f,.72f,.85f,1.12f,
                                         .72f,1.09f,.87f,1.12f,.86f,.72f,.97f,1.04f,1.30f,.60f };
        static readonly int[] Fire = {20,13,21,22,15,23,21,16,18,18,20,14,17,21,15,23,22,21,14,17};
        static readonly int[] Rest = {20,14,20,23,14,22,23,16,18,19,20,15,17,24,16,24,21,22,14,17};
        // Match the tracing point to the rendered edge, including blade curvature.
        Vector3 EdgeAt(float t)=>RifleActive?V(0,.078f,.603f*t):PrimaryEdge(t);
        Vector3 PrimaryEdge(float t){
            if(PlainsKit)return FieldEdge(t);
            if(PeriodLength>0)return PeriodEdge(t);
            if(id==3)return V(0,.526f*t,.181f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.81f,1,t)));
            float h=Reach[id]*t;
            float k=Mathf.Clamp01((h-.081f)/(Reach[id]-.081f));
            float curve=id==4?.102f:id==8?.156f:id==12?.209f:id==1?.063f:id==14?.122f:
                id==19?.053f:id==15?.035f:0;
            float z=-curve*k*k+(id==15?.066f*S(k*Mathf.PI):0);
            if(id==18)z=-.181f*Mathf.Pow(Mathf.InverseLerp(.82f,1.3f,h),2.5f);
            return V(0,h,z);
        }
        public Vector3 Tip => grip.TransformPoint(EdgeAt(1));
        // The arm solve runs before Pose switches away from a ranged prop.
        // Measure the actual blade, even on that first frame of melee.
        internal Vector3 MainTip => PrimaryEdge(1);
        internal bool IsSpear => id==0||id==7||id==9||id==17;
        internal bool ForwardHand => number==7||number==10;
        internal bool IsHammer => id==3||id==10||TradeAxe||Hardwood;
        internal bool IsStaff => id==11||id==18||number==24||number==42;
        internal bool IsThrustingSword => id==6||number==39||number==40;
        internal bool HasShield => !Bare&&shield!=null;
        internal Vector3 ShieldCenter => shield.position;
        bool Pistol => id == 15 || id == 16;

        // Source props point up the grip (+Y) with the cutting edge or muzzle along +Z.
        // Reflect each point exactly once, before computing normals in Unity space.
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, -z);
        static Vector3 Y(float y) => new Vector3(0,y,0);
        static float C(float a) => Mathf.Cos(a);
        static float S(float a) => Mathf.Sin(a);

        public Equipment(int fighterId, Transform leftHand, Transform rightHand,int publication=0,string dye=null)
        {
            if ((uint)fighterId >= Reach.Length) throw new ArgumentOutOfRangeException(nameof(fighterId));
            if (!leftHand || !rightHand) throw new ArgumentNullException(!leftHand ? nameof(leftHand) : nameof(rightHand));
            id = fighterId;number=publication;clothTint=string.IsNullOrEmpty(dye)?0x38444a:Convert.ToInt32(dye,16);
            dressed=publication>0 && !string.IsNullOrEmpty(dye) && !Bare;
            left = leftHand;
            right = rightHand;
            shader = Resources.Load<Shader>("Armaments") ?? Shader.Find("Standard") ?? Shader.Find("Legacy Shaders/Diffuse");
            if (!shader) throw new InvalidOperationException("Include the built-in Standard shader in the player.");
            try
            {
                leatherGrain = Grain(false);
                metalGrain = Grain(true);
                Fist(left, 1); Fist(right, -1);
                grip = Node("Weapon socket", right, true);
                if(PlainsKit)FieldWeapon();
                else if(PeriodLength>0)PeriodBlade();
                else if(number==24||number==42)Spear();
                else switch (id)
                {
                    case 0: case 7: case 9: case 17: Spear(); break;
                    case 2: CombatKnife(); break;
                    case 3: Axe(false); break;
                    case 10: Club(); break;
                    case 11: Taiaha(); break;
                    case 18: Naginata(); break;
                    default: Sword(); break;
                }
                main = Bake("Main arm", grip);
                if (id == 2)
                {
                    RifleGloves(); Gun(false);
                    spare = Bake("Assault rifle", grip);
                    if(Campaign)FieldKit(right.parent);else NavalKit(right.parent);
                }
                else
                {
                    Secondary();
                    spare = Bake("Distance weapon", grip);
                }
                if (ShieldKit)
                {
                    Shield();
                    shield = Bake("Shield", left, true);
                }
                Bind(null, null);
                Pose(0, 0);
            }
            catch { Dispose(); throw; }
        }

        // The captured weapon and shield rotations have their own roll, independent of the wrist.
        public void Bind(Transform weapon, Transform shieldSocket)
        {
            if (disposed) return;
            grip.SetParent(weapon ? weapon : (right), false);
            grip.localPosition = Vector3.zero;
            grip.localRotation = Quaternion.identity;
            if (!shield) return;
            shield.SetParent(shieldSocket ? shieldSocket : left, false);
            shield.localRotation = Quaternion.identity;
            shield.localPosition = (shieldSocket ? V(0,0,-.119f) : Vector3.zero)-BoardHand;
        }

        static void Show(Transform node, bool show)
        {
            if (node && node.gameObject.activeSelf != show) node.gameObject.SetActive(show);
        }

        // Hide only the props in a close-up. Keep both hands and their animated sockets.
        internal void UseFittedGrasps(bool on){
            if(id!=0)return;
            Show(rightGlove,!on);
            Show(leftGlove,!on);
        }
        internal void DisplayWeaponsOnly(){
            // Keep independent props and their action visibility. The replacement
            // body supplies the skin, gloves, boots and clothing.
            foreach(var node in new[]{main,spare,shield}){
                if(!node)continue;
                foreach(var renderer in node.GetComponentsInChildren<Renderer>(true))
                    renderer.forceRenderingOff=false;
            }
        }
        public void SetVisible(bool visible)
        {
            Show(grip,visible);
            Show(shield,visible);
        }

        internal void Samples(List<Vector4> points)
        {
            void Add(Transform space,Vector3 local,float r){
                var p=space.TransformPoint(local);
                points.Add(new Vector4(p.x,p.y,p.z,r));
            }
            if(main.gameObject.activeSelf||spare&&spare.gameObject.activeSelf){
                float span=main.gameObject.activeSelf?Reach[id]:.53f;
                for(int i=0;i<=10;i++){
                    Vector3 pt=main.gameObject.activeSelf||RifleActive?EdgeAt(.1f*i):Y(span*i*.1f);
                    Add(grip,pt,id==3&&i>=8?.11f:RifleActive?.072f:.045f);
                }
            }
            if(!shield)return;
            float radius=BoardWidth,h=BoardHeight;
            for(int j=-3;j<=3;j++){
                float width=radius*(id==6&&!PlainsKit?1:Mathf.Sqrt(1-j*j/9f));
                int count=Mathf.CeilToInt(width/.143f);
                for(int k=-count;k<=count;k++)Add(shield,V(k*width/Mathf.Max(1,count),j*h/3,.022f),.102f);
            }
        }
        float previousStain=-1;
        public void Stain(float amount)
        {
            if(Mathf.Abs(previousStain-amount)<.001f)return;
            previousStain=amount;
            foreach(var entry in finishes){
                int k=entry.Key;
                if(k!=Steel && k!=Edge && k!=Iron && k!=Obsidian)continue;
                if(entry.Value.HasProperty("_Blood")){entry.Value.SetFloat("_Blood",amount);continue;}
                Color clean=new Color32((byte)(k>>16),(byte)(k>>8),(byte)k,255);
                entry.Value.color=Color.Lerp(clean,new Color(.38f,.032f,.018f),amount*.76f);
            }
        }

        internal float OpenGrip { get; private set; }
        public void Pose(int clip, float phase)
        {
            Pose(clip, phase, Fire[id] / (float)(Fire[id] + Rest[id]));
        }

        public void Pose(int clip, float phase, float releasePhase)
        {
            if (disposed) return;
            phase = Mathf.Clamp01(phase);
            if(shield&&BracedBoard){
                // Start with the captured roll. The solved elbow supplies
                // the second attachment when the arm is dressed.
                shield.localRotation=Quaternion.identity;
                shield.position=left.position-shield.TransformVector(BoardHand);
            }
            bool cast = !dropped && clip == 7 && spare;
            {
                float u=Mathf.InverseLerp(releasePhase,1,phase);
                OpenGrip=cast && id!=2 && !Pistol ? Mathf.SmoothStep(0,1,u/.21f)*(1-Mathf.SmoothStep(0,1,(u-.46f)/.51f)) : 0;
            }
            Show(main, !cast&&!dropped);
            Show(spare, cast && (id==2 || Pistol || phase < releasePhase));
            if(id==2){
                RifleActive=cast;
                Show(leftGlove,!cast); Show(rightGlove,!cast);
                Show(rifleGloves,cast);
            }
        }

        static void Release(UnityEngine.Object item)
        {
            if (!item) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(item);
            else UnityEngine.Object.DestroyImmediate(item);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            foreach (var root in roots) Release(root);
            foreach (var mesh in built) Release(mesh);
            foreach (var material in finishes.Values) Release(material);
            Release(metalGrain);
            Release(leatherGrain);
            roots.Clear(); built.Clear(); finishes.Clear();
        }

        Transform Node(string name, Transform parent, bool root = false)
        {
            var go = new GameObject(name);
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            if (root) roots.Add(go);
            return go.transform;
        }

        // One mesh per rigid attachment, grouped by finish. Construct geometry
        // directly so the props never introduce physics colliders or rigidbodies.
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector2> uv = new List<Vector2>();
        // Local coordinates across the bevel and along the cutting edge.
        // Only meshes with a blade receive this stream.
        readonly List<Color32> honing = new List<Color32>();
        readonly Dictionary<int,List<int>> surfaces = new Dictionary<int,List<int>>();
        List<int> Face(int material)
        {
            if (!surfaces.TryGetValue(material, out var indices))
            {
                indices = new List<int>();
                surfaces.Add(material, indices);
            }
            return indices;
        }

        static Texture2D Grain(bool metal)
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var pixels = new Color32[size*size];
            var rng = new System.Random(metal ? 7301 : 8113);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float marks = metal ? 4*S(.49f*x+S(.098f*y)) : 11*S(.7854f*x+1.1f*C(.19635f*y));
                byte value = (byte)Mathf.Clamp(238 + marks + rng.Next(-12,13), 0,255);
                pixels[y*size+x] = new Color32(value,value,value,255);
            }
            tex.name = metal ? "Hammered satin" : "Hide grain";
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.anisoLevel = 4;
            tex.SetPixels32(pixels);
            tex.Apply(true, true);
            return tex;
        }

        // The current rig determines prop sockets. Materials follow the
        // individual kit instead, including hardware on shared rifle rigs.
        void Workshop(Material m,int tint,int surface)
        {
            if(!Detailed || !m.HasProperty("_Workshop"))return;
            bool modern=Service;
            bool campaign=Campaign && id==2;
            int finish=tint==Edge?1:tint==Steel?2:tint==Brass||tint==Bronze?3:
                tint==Iron?modern?4:5:tint==Obsidian?6:
                tint==Jade && modern?7:
                modern && (tint==Ink||tint==clothTint||tint==Olive)?8:
                surface==1||tint==0x7c4b2b||tint==0x996339||tint==0x64331d||
                tint==0x894f2b||tint==0x4f2816||campaign&&tint==Russet?9:
                surface==5||surface==9||id==7&&tint==Ivory?10:
                surface==2||tint==Red||id==8&&tint==Ink?11:0;
            if(finish==0)return;
            float age=modern?.27f:campaign?.59f:PlainsKit?.53f:.41f;
            float seed=Mathf.Repeat(number*.61803399f,.999f);
            m.SetVector("_Workshop",new Vector4(finish,seed,age+.19f*seed,modern?1:0));
            float metallic=finish<=3?.79f:finish==4?.34f:finish==5?.68f:finish==6?.19f:0;
            float sheen=finish==1?.79f:finish==2?.61f:finish==3?.56f:finish==4?.43f:
                finish==5?.46f:finish==6||finish==7?.78f:finish==8?.29f:finish==11?.39f:.31f;
            m.SetFloat("_Metallic",metallic);
            m.SetFloat("_Glossiness",sheen);
        }
        Material Finish(int tint)
        {
            if (finishes.TryGetValue(tint,out var existing)) return existing;
            bool alloy = tint == Iron || tint == Steel || tint == Bronze || tint == Brass || tint == Edge;
            var m = new Material(shader);
            m.name = "Equipment " + tint.ToString("X6");
            m.color = new Color32((byte)(tint>>16),(byte)(tint>>8),(byte)tint,255);
            // Dark anodized prop finish with cool highlights. Leave the glove
            // tones independent of the bodywork.
            if(id==2&&tint==Iron)m.color=new Color32(52,62,66,255);
            m.mainTexture = alloy ? metalGrain : leatherGrain;
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic",alloy ? .68f : tint == Obsidian ? .34f : .045f);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness",tint == Edge || tint == Obsidian ? .83f : alloy ? .57f : .29f);
            if(m.HasProperty("_Surface")){
                bool paint=id==3&&(tint==Blue||tint==0x762f27);
                bool glove=id==1||id==2||id==3||id==5||id==12;
                bool bare=tint==Tone[id]&&!glove;
                bool fingernail=!glove&&tint==ColorNail(Tone[id]);
                int surface=id==2&&(tint==Iron||tint==Ink||tint==Olive)?7:paint?2:tint==Wood||tint==Ash?1:alloy?3:bare?4:fingernail?8:
                    tint==Hide||tint==Russet||tint==Tone[id]?5:tint==Obsidian?6:0;
                if(PlainsKit){
                    switch(tint){
                        case 0x997053:case 0x7b5436:case 0x654334:case 0x9d7854:
                        case 0x87613f:case 0x775438:case 0x62452e:surface=9;break;
                        case 0xa46e41:case 0x67371c:case 0x79492a:surface=1;break;
                    }
                }
                m.SetFloat("_Surface",surface);
                if(m.HasProperty("_Chasing"))m.SetTexture("_Chasing",FighterView.DetailRoll());
                if(id==0){
                    m.SetFloat("_Aspis",tint==Bronze?1:tint==Red?2:tint==Brass?3:0);
                    if(tint==Bronze)m.color=new Color32(148,88,41,255);
                    if(tint==Brass)m.color=new Color32(185,137,67,255);
                    if(tint==Ash)m.color=new Color32(143,92,52,255);
                }
                if(m.HasProperty("_Fighter"))m.SetFloat("_Fighter",id);
                Workshop(m,tint,surface);
            }
            finishes.Add(tint,m);
            return m;
        }

        Transform Bake(string name, Transform parent, bool root = false)
        {
            var node = Node(name, parent, root);
            var mesh = new Mesh { name = name };
            built.Add(mesh);
            if(vertices.Count>65534)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetUVs(0,uv);
            if(honing.Count!=0){
                while(honing.Count<vertices.Count)honing.Add(default);
                mesh.SetColors(honing);honing.Clear();
            }
            mesh.subMeshCount = surfaces.Count;
            var materials = new Material[surfaces.Count];
            int k = 0;
            foreach (var face in surfaces)
            {
                mesh.SetTriangles(face.Value,k,false);
                materials[k++] = Finish(face.Key);
            }
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            node.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer=node.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterials=materials;
            if(name=="Main arm"||name=="Distance weapon"||name=="Left grasp"||name=="Right grasp"||
                name=="Shield"||name=="Assault rifle"){
                var block=new MaterialPropertyBlock();
                bool glove=name=="Left grasp"||name=="Right grasp";
                bool board=name=="Shield";
                block.SetVector("_GripShade",new Vector4(glove||board?0:1,glove?gloveBore[name=="Left grasp"?1:0]:0,id==3?.058f:.045f,0));
                if(!glove&&Detailed&&shader.FindPropertyIndex("_Craft")>=0){
                    // Material instances are shared by all parts of a fighter.
                    // Restrict ornament to the weapon or board it was made for.
                    float radius=board&&!PlainsKit&&!ShapedBoard&&id!=6&&id!=7?
                        (id==0?.41f:id==3?.39f:id==4?.265f:id==17?.31f:.242f):0;
                    int style=Service?0:Campaign||number==45||PlainsKit||id==7||id==11||id==10||id==17?1:
                        id==1||id==18?2:id==3?3:id==0||id==6||id==9?4:
                        id==4||id==8||id==12||id==14||id==15?5:6;
                    block.SetVector("_Craft",new Vector4(board?2:name=="Main arm"?1:3,style,radius,number));
                }
                renderer.SetPropertyBlock(block);
            }
            vertices.Clear(); uv.Clear(); surfaces.Clear();
            return node;
        }

        int Vertex(Vector3 p)
        {
            vertices.Add(p);
            uv.Add(new Vector2(p.x*6.1f + p.z*4.3f, p.y*3.8f + p.z*2.1f));
            return vertices.Count - 1;
        }

        static void Tri(List<int> t, int a, int b, int c) { t.Add(a); t.Add(b); t.Add(c); }
        void Panel(int mat, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int n = Vertex(a); Vertex(b); Vertex(c); Vertex(d);
            var t = Face(mat);
            Tri(t,n,n+1,n+2); Tri(t,n,n+2,n+3);
        }
        static void Bridge(List<int> t, int first, int sides)
        {
            for (int i=0; i<sides; i++)
            {
                int a=first+i, b=first+(i+1)%sides;
                Tri(t,a,a+sides,b+sides); Tri(t,a,b+sides,b);
            }
        }

        void Rod(int mat, Vector3 a, Vector3 b, float r, float end = -1, int sides = 12)
        {
            if ((b-a).sqrMagnitude < 1e-10f) return;
            if (end < 0) end = r;
            Quaternion turn = Quaternion.FromToRotation(Vector3.up,b-a);
            int start = vertices.Count;
            for (int j=0; j<2; j++)
            for (int i=0; i<sides; i++)
            {
                float t=Tau*i/sides;
                Vertex((j==0?a:b) + turn * new Vector3(C(t),0,S(t)) * (j==0?r:end));
            }
            var idx=Face(mat);
            Bridge(idx,start,sides);
            // Split the cap normals from the lathed wall on large ferrules
            // and hafts. A shared ring used to splay the specular highlight.
            if(Detailed && Mathf.Max(r,end)>=.009f){
                int wall=start;
                start=vertices.Count;
                for(int i=0;i<2*sides;i++)Vertex(vertices[wall+i]);
            }
            int ca=Vertex(a), cb=Vertex(b);
            for (int i=0; i<sides; i++)
            {
                int next=(i+1)%sides;
                Tri(idx,ca,start+i,start+next);
                Tri(idx,cb,start+sides+next,start+sides+i);
            }
        }

        void Orb(int mat, Vector3 p, float x, float y, float z)
        {
            int first = vertices.Count;
            bool boss=Detailed&&Mathf.Max(x,Mathf.Max(y,z))>.028f;
            int n=boss?32:12;
            int steps=boss?20:8;
            var idx = Face(mat);
            for (int j=0; j<=steps; j++)
            {
                float a = boss?(j-10)*.15706f:(j-4)*.3926f;
                for (int i=0; i<n; i++)
                {
                    float b=Tau*i/n;
                    Vertex(p + new Vector3(x*C(a)*C(b),y*S(a),z*C(a)*S(b)));
                }
                if (j>0) Bridge(idx,first+(j-1)*n,n);
            }
        }

        // Chamfer both the perimeter and the end caps of machined components.
        void Block(int mat, Vector3 p, float width, float height, float depth, float tilt=0)
        {
            Vector3 half = new Vector3(width,height,depth)*.5f;
            float bevel = Mathf.Min(half.x,Mathf.Min(half.y,half.z))*.28f;
            Quaternion q=Quaternion.Euler(-tilt,0,0);
            Vector3 Corner(int i,int j)
            {
                float inset=(j==0 || j==3) ? bevel*.57f : 0;
                float x=half.x-inset, z=half.z-inset;
                float y=(j<2?-1:1)*(half.y-(j==1||j==2?bevel:0));
                float h=bevel*.68f;
                float u=(i==0||i==7?x:i==1||i==6?x-h:i==2||i==5?-x+h:-x);
                float v=(i==0||i==3?z-h:i==1||i==2?z:i==4||i==7?-z+h:-z);
                return p+q*new Vector3(u,y,v);
            }
            for (int i=0;i<8;i++)
            {
                int k=(i+1)%8;
                for (int j=0;j<3;j++) Panel(mat,Corner(i,j),Corner(i,j+1),Corner(k,j+1),Corner(k,j));
                var t=Face(mat);
                Tri(t,Vertex(p+q*Y(-half.y)),Vertex(Corner(i,0)),Vertex(Corner(k,0)));
                Tri(t,Vertex(p+q*Y(half.y)),Vertex(Corner(k,3)),Vertex(Corner(i,3)));
            }
        }

        void Band(float y, float radius, float height, int mat=Brass)
            {
            float half=height*.5f;
            if(!Detailed || radius<.009f || height<.003f){
                Rod(mat,Y(y-half),Y(y+half),radius,-1,20);
                return;
            }
            // Turn the edges inside the contact envelope. Separate the
            // planar caps so their normals cannot smear the bevel highlight.
            const int n=24;
            float bevel=Mathf.Min(.0012f,height*.22f);
            var idx=Face(mat);
            int start=vertices.Count;
            for(int j=0;j<4;j++){
                float r=j==0||j==3?radius-bevel:radius;
                float dy=j==0?-half:j==1?-half+bevel:j==2?half-bevel:half;
                for(int i=0;i<n;i++){
                    float t=Tau*i/n;
                    Vertex(new Vector3(C(t)*r,y+dy,S(t)*r));
                }
                if(j>0)Bridge(idx,start+(j-1)*n,n);
            }
            for(int side=0;side<2;side++){
                int center=Vertex(Y(y+(side==0?-half:half)));
                int ring=vertices.Count;
                for(int i=0;i<n;i++)Vertex(vertices[start+side*3*n+i]);
                for(int i=0;i<n;i++){
                    int a=ring+i,b=ring+(i+1)%n;
                    if(side==0)Tri(idx,center,a,b);else Tri(idx,center,b,a);
                }
            }
        }

        // Turn both ferrule lips and cut a recessed centre course, all within
        // the earlier 9 mm collar. The outer grip radius stays unchanged.
        void GripFacing(float y,float r)
        {
            bool leather=PlainsKit||id==7||id==10||id==11||id==17;
            int lip=leather?Hide:id==1||id==18||Campaign?Iron:id==3?Steel:Brass;
            int middle=leather?Russet:id==3?Iron:Bronze;
            Rod(middle,Y(y-.0044f),Y(y+.0044f),r-.002f,-1,24);
            const int sides=64;
            void Ring(float height,float radius,int mat,bool first=false){
                int index=vertices.Count;
                for(int i=0;i<sides;i++){
                    float a=Tau*i/sides;
                    // Opposed chevrons meet in the centre of the collar.
                    // The cuts stay entirely within the original grip radius.
                    float tooth=leather||Mathf.Abs(height)>.0018f?0:
                        .00052f*(.5f+.5f*C(8*a+Mathf.Abs(height)*2450));
                    Vertex(new Vector3((radius-tooth)*C(a),y+height,(radius-tooth)*S(a)));
                }
                if(!first)Bridge(Face(mat),index-sides,sides);
            }
            Ring(-.0045f,r-.0038f,lip,true);
            Ring(-.0045f,r-.0009f,lip);
            Ring(-.0036f,r,lip);
            Ring(-.0026f,r,lip);
            Ring(-.0019f,r-.00094f,middle);
            Ring(-.00135f,r-.00056f,middle);
            Ring(-.00052f,r-.00034f,lip);
            Ring(0,r-.00039f,middle);
            Ring(.00052f,r-.00034f,lip);
            Ring(.00135f,r-.00056f,middle);
            Ring(.0019f,r-.00094f,middle);
            Ring(.0026f,r,lip);
            Ring(.0036f,r,lip);
            Ring(.0045f,r-.0009f,lip);
            Ring(.0045f,r-.0038f,lip);
        }

        // Recessed metal seats and bright wire follow the face of an existing
        // round fitting. A continuous section keeps tight highlights coherent.
        void WireRing(Vector3 center,Vector3 normal,float radius,float wire,int mat,int count=48,int lobes=0)
        {
            const int facets=6;
            var rotate=Quaternion.FromToRotation(Vector3.forward,normal);
            int first=vertices.Count;
            var tris=Face(mat);
            for(int i=0;i<count;i++){
                float a=Tau*i/count;
                float shape=radius*(1+(lobes>0?.128f*C(lobes*a):0));
                for(int j=0;j<facets;j++){
                    float b=Tau*j/facets;
                    float d=shape+wire*C(b);
                    Vertex(center+rotate*new Vector3(d*C(a),d*S(a),wire*S(b)));
                }
            }
            for(int i=0;i<count;i++)for(int j=0;j<facets;j++){
                int a=first+i*facets,b=first+(i+1)%count*facets,k=(j+1)%facets;
                Tri(tris,a+j,b+j,b+k);Tri(tris,a+j,b+k,a+k);
            }
        }

        void Wrap(float a,float b,int mat=Hide,float radius=.017f)
        {
            Rod(mat,Y(a),Y(b),radius);
            bool braid=id==1||id==18||id==14;
            float pitch=braid?.034f:id==4||id==17?.015f:id==11?.025f:.021f;
            int turns=Mathf.Max(3,Mathf.RoundToInt((b-a)/pitch));
            // Continuous overlapping leather wrap and the tucked under-edge.
            int count=turns*12;
            Vector3 Cord(int k,float bias){
                float t=(float)k/count,q=Tau*t*turns;
                return V((radius+.0005f)*C(q),Mathf.Lerp(a+.002f,b-.002f,t)+bias,(radius+.0005f)*S(q));
            }
            for(int j=0;j<count;j++){
                Rod(mat==Ink?Hide:Ink,Cord(j,0),Cord(j+1,0),.0013f,-1,5);
                Rod(mat,Cord(j,.0018f),Cord(j+1,.0018f),.0012f,-1,5);
                if(braid){
                    Vector3 Under(int k){
                        var p=Cord(k,.0012f);
                        p.z=-p.z;
                        return p*(1+.032f*C(Tau*k/6f))+Vector3.up*(p.y*(-.032f*C(Tau*k/6f)));
                    }
                    Rod(id==14?Russet:Ink,Under(j),Under(j+1),.0024f,-1,6);
                }
            }
            if(Detailed){
                GripFacing(a,radius+.003f);GripFacing(b,radius+.003f);
            }else{
                Band(a,radius+.003f,.009f); Band(b,radius+.003f,.009f);
            }
        }

        // The visible skin at the cut wrist comes from the corresponding body texture.
        static readonly int[] Tone = { 0xb57c5d,0x221f23,0x222325,0x573224,0xa67052,0x513222,0xc58965,
            0x754029,0xad7050,0x955f40,0x854d37,0x955f47,0x583729,0xc78c70,0xce9474,0xb67553,
            0xd8947c,0x78452c,0xd59a7e,0x996142 };
        static readonly int[] GripMillimetres = {19,18,21,19,19,17,17,19,17,19,17,18,17,17,18,17,15,19,17,17};
        static readonly Vector4[] Palm = {
            new Vector4(-.069f,.003f,.008f,.004f),new Vector4(-.060f,.023f,.027f,.004f),
            new Vector4(-.047f,.030f,.036f,.004f),new Vector4(-.039f,.031f,.040f,.006f),
            new Vector4(-.030f,.028f,.043f,.010f),new Vector4(-.021f,.021f,.044f,.017f),
            new Vector4(-.014f,.016f,.045f,.022f),new Vector4(-.007f,.014f,.045f,.025f),
            new Vector4(.001f,.013f,.045f,.026f),new Vector4(.008f,.012f,.044f,.026f),
            new Vector4(.014f,.010f,.039f,.025f),new Vector4(.018f,.004f,.024f,.024f)
        };
        static float Bell(float x) => Mathf.Exp(-x*x);

        // Sweep individual, tapered phalanges through the contact points. Transport
        // the cross-section as it turns under the rail instead of twisting a fist.
        void Digit(float radius, params Vector3[] path){
            const int ring=16, steps=8;
            var face=Face(Tone[2]);
            Vector3 axis=(path[1]-path[0]).normalized;
            Vector3 across=Vector3.Cross(axis,Mathf.Abs(axis.z)<.85f?Vector3.forward:Vector3.up).normalized;
            int count=(path.Length-1)*steps;
            for(int j=0;j<=count;j++){
                int k=Mathf.Min(j/steps,path.Length-2);
                float t=j/(float)steps-k,f=j/(float)count;
                var a=path[Mathf.Max(0,k-1)];var b=path[k];var c=path[k+1];var d=path[Mathf.Min(path.Length-1,k+2)];
                var h=.5f*(c-a);var g=.5f*(d-b);
                var e=3*(c-b)-2*h-g;var l=2*(b-c)+h+g;
                var center=b+t*(h+t*(e+t*l));
                var tangent=(h+t*(2*e+3*t*l)).normalized;
                across=Quaternion.FromToRotation(axis,tangent)*across;
                axis=tangent;
                var up=Vector3.Cross(across,tangent);
                float end=Mathf.Clamp01((f-.87f)/.13f);
                float r=radius*(1-.19f*f+.072f*Bell((f-.42f)*14)-.088f*Bell((f-.49f)*37)-.067f*Bell((f-.73f)*42))
                    *Mathf.Sqrt(Mathf.Max(.0001f,1-end*end));
                for(int i=0;i<ring;i++){
                    float q=Tau*i/ring;
                    Vertex(center+r*(across*C(q)+up*S(q)));
                }
                if(j>0)Bridge(face,vertices.Count-2*ring,ring);
            }
        }

        // All measurements here are in the same frame as the carbine. The
        // support palm cups the underside, with the thumb along the near rail.
        int rifleSplit;
        void RifleGloves(){
            const int knuckle=0x394037, thread=0x82785f;
            int leather=Tone[2];
            Orb(leather,V(.044f,.048f,.285f),.016f,.033f,.056f);
            Orb(leather,V(.058f,.036f,.259f),.023f,.032f,.038f);
            Orb(leather,V(.016f,.041f,.291f),.036f,.015f,.046f);
            Rod(Olive,V(.056f,.026f,.265f),V(.079f,.004f,.236f),.029f,.041f,32);
            Rod(Ink,V(.07f,.012f,.247f),V(.077f,.005f,.238f),.039f,.041f,32);
            for(int j=0;j<4;j++){
                float z=.322f-.0207f*j,r=.0106f-.00046f*j;
                Digit(r,V(.032f,.038f,z),V(.002f,.047f,z),V(-.024f,.047f,z),
                    V(-.037f,.060f,z),V(-.037f,.085f-j*.002f,z),V(-.034f,.102f-j*.003f,z+.002f));
                Orb(knuckle,V(-.044f,.066f,z),.004f,.010f,r*.68f);
                Rod(thread,V(.020f,.028f,z),V(.003f,.030f,z),.0008f,-1,6);
            }
            Digit(.014f,V(.053f,.052f,.253f),V(.043f,.080f,.263f),V(.041f,.104f,.28f),
                  V(.039f,.114f,.307f),V(.035f,.115f,.327f));
            rifleSplit=vertices.Count;
            // Trigger hand. Three curled fingers track the raked grip, index
            // extended along the receiver, clear of the trigger guard.
            Orb(leather,V(-.040f,-.010f,-.014f),.016f,.046f,.034f);
            Orb(leather,V(-.026f,-.016f,-.050f),.027f,.037f,.017f);
            Rod(Olive,V(-.025f,-.019f,-.047f),V(-.024f,-.045f,-.08f),.026f,.038f,32);
            Rod(Ink,V(-.024f,-.033f,-.066f),V(-.024f,-.04f,-.075f),.035f,.038f,32);
            for(int j=0;j<3;j++){
                float y=.006f-.0206f*j,z=.23f*y;
                Digit(.0107f-.0005f*j,V(-.04f,y,z-.014f),V(-.035f,y,z+.020f),V(-.028f,y,z+.034f),
                      V(.008f,y,z+.036f),V(.032f,y,z+.026f),V(.032f,y,z+.004f+j*.005f));
                Orb(knuckle,V(-.046f,y,z+.011f),.006f,.009f,.013f);
                Rod(thread,V(-.055f,y,z-.011f),V(-.051f,y,z+.005f),.0008f,-1,6);
            }
            Digit(.0108f,V(-.039f,.019f,-.007f),V(-.037f,.028f,.018f),V(-.035f,.032f,.047f),
                  V(-.033f,.034f,.078f),V(-.029f,.032f,.093f));
            Digit(.013f,V(-.022f,.003f,-.049f),V(.013f,.017f,-.039f),V(.033f,.025f,-.021f),
                  V(.036f,.031f,.003f),V(.034f,.034f,.026f));
            // Fit the palm pads to conservative boxes around the swept
            // handguard and canted pistol grip, with a half millimetre margin.
            void Clear(Vector3 center,Vector3 extent,float rake){
                var q=Quaternion.Euler(-rake,0,0);
                var inv=Quaternion.Inverse(q);
                for(int i=0;i<vertices.Count;i++){
                    var p=inv*(vertices[i]-center);
                    var depth=extent-new Vector3(Mathf.Abs(p.x),Mathf.Abs(p.y),Mathf.Abs(p.z));
                    if(depth.x<=0||depth.y<=0||depth.z<=0)continue;
                    int axis=depth.x<depth.y?(depth.x<depth.z?0:2):(depth.y<depth.z?1:2);
                    p[axis]=Mathf.Sign(p[axis])*extent[axis];
                    vertices[i]=center+q*p;
                }
            }
            Clear(V(0,.084f,.336f),new Vector3(.0275f,.0265f,.1395f),0);
            Clear(V(0,-.011f,-.003f),new Vector3(.0225f,.069f,.0275f),13);
            Clear(V(0,.084f,.081f),new Vector3(.030f,.0395f,.127f),0);
            rifleGloves=Bake("Rifle gloves",grip);
        }

        // Rotate a closed grasp around the handle. A free fist also flexes
        // through the second axis. The sleeve follows the forearm separately.
        readonly Transform[] closures=new Transform[2];
        readonly bool[] seated=new bool[2];
        internal Vector3 PalmBack(int side)=>(side==0?rightGlove:leftGlove).localRotation*Vector3.back;
        internal void HoldGrip(int side){
            if(id==0)return;
            Transform palm=side==0?rightGlove:leftGlove;
            var target=seated[side]?palm.localRotation:Quaternion.identity;
            LockGlove(side,palm,ref target);
            palm.localRotation=target;
            SeatBinding(side,palm,closures[side],Quaternion.identity);
            seated[side]=true;
        }
        internal void SeatHand(int side,Vector3 rail,float dt,Quaternion roll){
            if(id==0)return; // Spartan uses individually skinned phalanges.
            Transform palm=side==0?rightGlove:leftGlove;
            Transform cuff=closures[side];
            if(rail.sqrMagnitude<.001f){
                var reset=seated[side]?palm.localRotation:Quaternion.identity;
                LockGlove(side,palm,ref reset);
                palm.localRotation=reset;
                SeatBinding(side,palm,cuff,Quaternion.identity);
                seated[side]=false;return;
            }
            rail.Normalize();
            bool free=side==1&&!HasShield&&id!=1&&id!=5&&id!=11&&id!=13&&id!=18;
            // Limit side bend at a physical handle and allow the free
            // fist to follow the forearm all the way to its natural frame.
            var aim=Quaternion.FromToRotation(roll*Vector3.forward,rail)*roll;
            var target=free?aim:Quaternion.RotateTowards(roll,aim,side==1&&HasShield?9f:7f);
            if(seated[side]&&dt>=0&&dt<.11f){
                float ease=1-Mathf.Exp(-dt*57);
                target=Quaternion.Slerp(palm.localRotation,target,ease);
                // Preserve continuous roll when the blade and forearm line
                // pass through parallel. LockGlove seats the bore afterward.
                if(!free&&!RifleActive){
                    float trust=Mathf.Clamp01(Vector3.Cross(roll*Vector3.up,rail).sqrMagnitude*7);
                    target=Quaternion.RotateTowards(palm.localRotation,target,dt*Mathf.Lerp(110,1080,trust));
                }
                var old=palm.localRotation*cuff.localRotation;
                aim=Quaternion.RotateTowards(aim,Quaternion.Slerp(old,aim,ease),11);
            }
            LockGlove(side,palm,ref target);
            seated[side]=true;
            palm.localRotation=target;
            SeatBinding(side,palm,cuff,Quaternion.Inverse(target)*aim);
        }
        void Fist(Transform socket, int side)
        {
            bool glove=id==1 || id==2 || id==3 || id==5 || id==12;
            bool plate=id==1 || id==5 || id==6 || id==8 || id==9 || id==12 || id==14 || id==18;
            bool shieldHand=side>0 && ShieldKit;
            int leather=id==2 ? Olive : id==1 || id==16 || id==18 ? Ink : Hide;
            int trim=id==2 ? Ink : plate ? Steel : Hide;
            int skin=Tone[id], nail=glove ? Ink : ColorNail(skin);
            int firstPad=vertices.Count;
            float x=shieldHand ? .016f : .001f*GripMillimetres[id];
            float z=id==2 ? .023f : id==11 || id==3 ? .020f : x;

            // Separate the palm from the handle with a concave surface between the
            // metacarpals. Mirrored sections also reverse their angular direction.
            var triangles=Face(skin);
            int slices=glove?24:52;
            for(int j=0;j<Palm.Length;j++)
            {
                var row=StudioArt.Sculpt(Palm[j],j,glove);
                for(int i=0;i<slices;i++)
                {
                    float a=side*Tau*i/slices, y=row.z*S(a);
                    // The extensor tendons fan from the wrist to the four
                    // metacarpal heads. Keep a softer pad on the thumb side.
                    float back=Mathf.Max(0,C(a));
                    float across=y/Mathf.Max(.63f,row.z/.045f);
                    float tendon=0;
                    for(int f=0;f<4;f++){
                        float spread=glove?1:Mathf.Lerp(.66f,1,Mathf.SmoothStep(0,1,(j-2)/6f));
                        float line=(.031f-.0205f*f)*spread;
                        float ridge=Bell((across-line)/.0054f);
                        tendon+=ridge*(.0017f*Bell((j-6)*.34f)+.0034f*Bell((j-8)*.8f));
                        if(!glove){
                            float head=Bell((j-8.5f+.27f*f)*.80f);
                            tendon+=.0023f*ridge*head-.0016f*head*Bell((across-line+.01025f)/.0043f);
                        }
                    }
                    tendon=back*back*tendon+.0038f*Bell((y-.022f)/.016f)*Bell((j-5)*.46f);
                    float offset=row.w+(x-.017f)*Mathf.Clamp01(j/6f);
                    Vertex(V(side*(offset+(row.y+tendon)*C(a)),y,row.x*Mathf.Max(.87f,(z+.027f)/.046f)));
                }
                if(j>0) Bridge(triangles,vertices.Count-2*slices,slices);
            }

            // Smooth rings carry the full finger around the hilt. The raised
            // knuckles and flexion creases share vertices with the fingertip.
            int ring=glove?18:24;
            for(int f=0;f<4;f++)
            {
                float y=.031f-.0205f*f, r=f==1 ? .0112f : .0108f-f*.0004f;
                float reach=f==3?.86f:f==2?.965f:f==1?1.035f:1;
                y+=f==3?.0017f:f==0?-.00065f:0;
                Vector3 pad=Vector3.zero;
                for(int j=0;j<=36;j++)
                {
                    float v=j/36f;
                    // Straighter phalanges separated by two localized bends.
                    float flex=.66f*v+.215f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.28f,.49f,v))
                        +.125f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.62f,.82f,v));
                    float theta=-.235f+flex*(3.66f-.084f*f);
                    float bend=Bell((v-.395f)/.103f)+.71f*Bell((v-.715f)/.075f);
                    float fold=Bell((v-.414f)/.025f)+.77f*Bell((v-.719f)/.026f);
                    float end=Mathf.Clamp01((v-.879f)/.121f);
                    float rad=r*(1-.159f*v+.093f*bend-.083f*fold)*Mathf.Sqrt(Mathf.Max(.001f,1-end*end));
                    for(int i=0;i<ring;i++)
                    {
                        float a=side*Tau*i/ring;
                        float crease=Bell((v-.363f)/.021f)+.74f*Bell((v-.67f)/.024f);
                        float d=.86f*r+rad*C(a)+.0023f*bend-.0011f*crease*Mathf.Max(0,C(a));
                        // The outer two fingers sweep obliquely toward the palm.
                        float cup=S(theta)*S(theta);
                        float tuck=(.0037f*f-.0036f)*v+.0015f*cup;
                        float padWidth=rad*S(a)*(1-.09f*fold);
                        float across=side*C(theta)*(x+d-.0011f*f*cup);
                        float depth=S(theta)*(z+d)*reach;
                        Vector3 p=V(across,y+padWidth+tuck,depth);
                        Vertex(p);
                        if(j==31 && i==0) pad=p;
                    }
                    if(j>0) Bridge(triangles,vertices.Count-2*ring,ring);
                }
                Orb(skin,V(side*(x+.009f),y,.004f-.001f*f),r,r,r*1.44f);
                if(glove)
                    Orb(trim,V(side*(x+.018f),y,.003f),.004f,.009f,.0124f);
                else Orb(nail,pad,.0014f,.006f,.0057f);
            }

            Vector3[] path={
                V(side*.019f,.001f,-z-.019f),V(side*.007f,.017f,-z-.016f),
                V(-side*.008f,.027f,-z-.012f),V(-side*(x+.011f),.03f,-z-.005f),
                V(-side*(x+.021f),.024f,-.004f),V(-side*(x+.024f),.014f,.010f),
                V(-side*(x+.021f),.006f,.016f)
            };
            Vector3 normal=Vector3.forward;
            for(int j=0;j<path.Length;j++)
            {
                Vector3 tangent=(path[Mathf.Min(j+1,path.Length-1)]-path[Mathf.Max(0,j-1)]).normalized;
                normal=Vector3.ProjectOnPlane(normal,tangent).normalized;
                Vector3 up=Vector3.Cross(normal,tangent);
                for(int i=0;i<ring;i++)
                {
                    float a=Tau*i/ring;
                    Vertex(path[j]+(normal*C(a)+up*S(a))*(.019f-j*.0012f));
                }
                if(j>0) Bridge(triangles,vertices.Count-2*ring,ring);
            }
            Orb(skin,path[6],.0118f,.0118f,.0118f);
            Orb(nail,path[5]+V(-side*.012f,0,0),.0018f,.0067f,.0075f);
            if(id==2){
                const int pad=0x353e3a;
                for(int j=0;j<4;j++){
                    float y=.031f-.0205f*j;
                    float h=.011f-.0013f*j*j;
                    // Short articulated pads leave space over the flexion folds.
                    Orb(pad,V((.039f-.001f*j)*side,y,h),.0069f,.0084f,.0145f-.0013f*j);
                    for(int line=-1;line<=1;line++)
                        Rod(Ink,V(.045f*side,y-.005f,h+line*.004f),V(.045f*side,y+.005f,h+line*.004f),.0009f,-1,6);
                    Rod(0x414940,V(.035f*side,y,-.028f),V(.039f*side,y,h-.012f),.0021f,-1,7);
                }
            }
            if(plate && glove) Orb(Iron,V(side*.037f,0,-.026f),.008f,.037f,.029f);
            // Paired thenar and hypothenar pads leave the hilt channel open.
            Orb(skin,V(.004f*side,.012f,-.039f),.026f,.025f,.0195f);
            Orb(skin,V(.008f*side,-.018f,-.038f),.023f,.019f,.019f);
            if(id==3){
                // Separate the four reinforced knuckles from the wrist leather.
                for(int i=0;i<4;i++){
                    float row=.030f-.0205f*i;
                    Orb(0x633d27,V(side*.037f,row,.0055f),.0062f,.009f,.013f);
                    for(int j=0;j<4;j++){
                        float y=row-.007f+j*.0036f;
                        Rod(0xa47950,V(.0425f*side,y,.008f),V(.0425f*side,y+.0019f,.006f),.00068f,-1,6);
                    }
                }
            }
            int hand=side>0?1:0;
            gloveBore[hand]=currentBore[hand]=shieldHand?.016f:HandleRadius;
            FormPads(side,firstPad,gloveBore[hand]);
            var fist=Bake(side>0?"Left grasp":"Right grasp",socket,true);
            if(side>0)leftGlove=fist;else rightGlove=fist;
            if(id==0)return;

                // Gather the cuff under the heel of the hand. The separate
                // raised lip keeps the sleeve hidden when the wrist bends.
                Rod(leather,V(0,0,-.022f),V(0,0,-.052f),.030f,.040f,28);
                Rod(leather,V(0,0,-.037f),V(0,0,-.046f),.038f,.042f,28);
                Rod(plate?Bronze:trim,V(0,0,-.043f),V(0,0,-.047f),.042f,.043f,28);
                Rod(leather,V(0,0,-.052f),V(0,0,-.094f),.042f,.045f,20);
                Rod(trim,V(0,0,-.075f),V(0,0,-.085f),.045f,.046f,20);
                Rod(plate ? Brass : trim,V(0,0,-.088f),V(0,0,-.091f),.046f,-1,20);
                // A turned cuff covers the join between the skinned sleeve and
                // the separate hand. The seam follows the actual wrist axis.
                {
                    Rod(leather,V(0,0,-.048f),V(0,0,-.065f),.046f,.048f,24);
                    for(int k=0;k<18;k++){
                        float t=Tau*k/18,u=t+.18f;
                        Rod(plate?Bronze:Russet,V(.047f*C(t),.047f*S(t),-.054f),
                            V(.048f*C(u),.048f*S(u),-.060f),.00125f,-1,5);
                    }
                }
            if(id==2){
                const int pad=0x353e3a,stitch=0x716c55;
                // Curved wrist closure with a narrow pull tab and hook-and-loop strip.
                Rod(pad,V(0,0,-.063f),V(0,0,-.078f),.046f,.043f,32);
                Block(Ink,V(side*.043f,0,-.063f),.011f,.046f,.026f);
                for(int j=-3;j<=3;j++)Block(pad,V(side*.049f,.005f*j,-.063f),.002f,.002f,.018f);
                for(int edge=-1;edge<=1;edge+=2)
                    Rod(stitch,V(.049f*side,-.019f,-.063f+.011f*edge),V(.049f*side,.019f,-.063f+.011f*edge),.00065f,-1,6);
            }
            if(plate) for(int j=0;j<8;j++)
                Orb(Brass,V(.045f*C(Tau*j/8),.045f*S(Tau*j/8),-.08f),.0027f,.0027f,.0027f);
            if(id==3){
                for(int j=0;j<vertices.Count;j++){
                    var p=vertices[j];
                    float taper=1.04f+.115f*Mathf.InverseLerp(.102f,.041f,p.z);
                    vertices[j]=new Vector3(p.x*taper,p.y*taper,p.z+.005f);
                }
            }
            closures[side>0?1:0]=Bake("Wrist binding",fist);
        }

        static int ColorNail(int skin)
        {
            int result=0;
            for(int channel=0;channel<=16;channel+=8)
                result|=Mathf.RoundToInt(Mathf.Lerp((skin>>channel)&255,(0xefb798>>channel)&255,.28f))<<channel;
            return result;
        }

        // A cross section gives height, spine, edge and half-thickness. The
        // bevel and the dark central groove stay on the profile through a curve.
        static Vector4 Row(float y,float back,float edge,float thick)
            => new Vector4(y,back,edge,thick);

        void Blade(bool twin, params Vector4[] rows)
        {
            float[] profile={0,.42f,.95f,.74f,.95f,.45f,0,-.45f,-.95f,-.74f,-.95f,-.42f};
            float[] width={1,.90f,.58f,.50f,.42f,.10f,0,.10f,.42f,.50f,.58f,.90f};
            Vector3 At(Vector4 row,int j) => V(row.w*profile[j],row.x,Mathf.Lerp(row.y,row.z,width[j]));
            // Retain the sharp junctions across a bevel. Share vertices up
            // its length so highlights follow the curve without stepping
            // at every longitudinal sample.
            int Rail(Vector4 row){
                int first=vertices.Count;
                while(honing.Count<first)honing.Add(default);
                byte along=(byte)Mathf.RoundToInt(255*Mathf.InverseLerp(rows[0].x,rows[rows.Length-1].x,row.x));
                for(int j=0;j<12;j++)for(int k=0;k<2;k++){
                    int side=(j+k)%12;
                    Vertex(At(row,side));
                    honing.Add(new Color32((byte)Mathf.RoundToInt(255*width[side]),along,128,255));
                }
                return first;
            }
            int previous=Rail(rows[0]);
            for(int i=1;i<rows.Length;i++)
            {
                // Interpolate the spine and edge independently, limiting the
                // slopes at a change in curvature. Preserve each authored tip.
                Vector4 Slice(float t){
                    Vector4 b0=rows[i-1],b1=rows[i],p=rows[Mathf.Max(0,i-2)],q=rows[Mathf.Min(rows.Length-1,i+1)];
                    Vector4 result=Vector4.LerpUnclamped(b0,b1,t);
                    for(int k=1;k<3;k++){
                        float rise=b1[k]-b0[k],span=b1.x-b0.x;
                        float u=(b0[k]-p[k])*span/Mathf.Max(.00001f,b0.x-p.x);
                        float v=(q[k]-b1[k])*span/Mathf.Max(.00001f,q.x-b1.x);
                        float m=i==1?rise:u*rise<=0?0:2*u*rise/(u+rise);
                        float n=i==rows.Length-1?rise:v*rise<=0?0:2*v*rise/(v+rise);
                        result[k]=b0[k]+t*(m+t*(3*rise-2*m-n+t*(m+n-2*rise)));
                    }
                    return result;
                }
                // Split the rail where its silhouette curves, leaving a
                // straight blade face at its authored sampling density.
                int cuts=Mathf.Clamp(Mathf.CeilToInt((rows[i].x-rows[i-1].x)*40),2,10);
                for(int refine=0;refine<2;refine++){
                    float maxError=0;
                    for(int q=0;q<cuts;q++){
                        var mid=Slice((q+.5f)/cuts);
                        var chord=.5f*(Slice(q/(float)cuts)+Slice((q+1f)/cuts));
                        maxError=Mathf.Max(maxError,Mathf.Max(Mathf.Abs(chord.y-mid.y),Mathf.Abs(chord.z-mid.z)));
                    }
                    if(maxError<=.000064f)break;
                    cuts*=2;
                }
                for(int s=0;s<cuts;s++){
                Vector4 a=Slice(s/(float)cuts),b=Slice((s+1f)/cuts);
                int next=Rail(b);
                for(int j=0;j<12;j++)
                {
                    bool cutting=j==0 || j==11 || twin && (j==5 || j==6);
                    bool groove=j==2 || j==3 || j==8 || j==9;
                    int mat=cutting?Edge:groove?Iron:Steel;
                    int u=previous+2*j,v=next+2*j;
                    var face=Face(mat);
                    Tri(face,u,v,v+1);Tri(face,u,v+1,u+1);
                }
                previous=next;
                }
            }
        }

        void Point(float start,float tip,float w)
        {
            Blade(true,Row(start,-.009f,.009f,.007f),Row(Mathf.Lerp(start,tip,.24f),-w,w,.007f),
                Row(Mathf.Lerp(start,tip,.54f),-w*.78f,w*.78f,.005f),Row(tip,-.0005f,.0005f,.00045f));
        }

        void Spear()
        {
            float start=id==5?-.49f:id==9?-.82f:id==7?-.286f:id==17?-.53f:-.767f;
            float neck=Reach[id]-(id==7? .32f:.29f);
            Rod(id==0?Ash:Wood,Y(start),Y(neck),.016f,.014f);
            Wrap(-.107f,.107f);
            Band(start,.018f,.045f,Iron);
            if (id==9) Orb(Brass,Y(start-.029f),.03f,.037f,.03f);
            else if(id==0){
                Rod(Bronze,Y(start-.056f),Y(start+.036f),.014f,.018f,16);
                Band(start+.028f,.019f,.008f,Brass);
                Rod(Bronze,Y(start-.18f),Y(start-.055f),.0009f,.014f,4);
            }
            else Rod(Iron,Y(start-.07f),Y(start),.001f,.017f);
            Rod(id==9?Bronze:Iron,Y(neck-.11f),Y(neck+.006f),.019f,.012f);
            for(int i=0;i<3;i++) Band(neck-.105f+i*.012f,.019f,.004f,id==7?Hide:Brass);
            if(dressed && id!=0){
                // Rolled collars and the peened through-pin sit on the socket,
                // clear of the working hand and the edge of the spearhead.
                int trim=id==7||number==24?Iron:Bronze;
                Band(neck-.035f,.01555f,.005f,trim);
                Band(neck-.045f,.01625f,.003f,trim);
                for(int side=-1;side<=1;side+=2){
                    Orb(trim,V(side*.0159f,neck-.061f,0),.0028f,.0043f,.0043f);
                    Rod(Iron,V(side*.014f,neck-.123f,0),V(side*.013f,neck-.193f,0),.004f,.002f,10);
                }
            }
            if(number==24||number==42){
                // Offset cheeks and rear hook, with the true spike at the authored tip.
                bool bill=number==24;
                float w=bill?.085f:.118f;
                Band(neck-.01f,.021f,.036f,Iron);
                Blade(true,Row(neck,-.014f,.015f,.007f),
                    Row(neck+.052f,-.03f,w*.81f,.006f),
                    Row(neck+.124f,-.026f,w,.005f),
                    Row(neck+.165f,-.017f,bill?.048f:w*.91f,.005f),
                    Row(neck+.18f,-.011f,.017f,.004f),
                    Row(Reach[id],-.001f,.001f,.001f));
                Blade(true,Row(neck+.031f,-.094f,-.091f,.001f),
                    Row(neck+.079f,-.078f,-.058f,.004f),
                    Row(neck+.11f,-.061f,.005f,.006f),
                    Row(neck+.134f,-.016f,.004f,.005f));
            }else if(id==7){
                // Broad blade at close quarters, slimmer point on the thrown shaft.
                Blade(true,Row(neck,-.008f,.008f,.008f),Row(neck+.062f,-.036f,.036f,.007f),
                      Row(neck+.17f,-.032f,.032f,.006f),Row(Reach[id],-.0005f,.0005f,.0005f));
            }else if(id==0){
                Blade(true,Row(neck,-.009f,.009f,.008f),Row(neck+.023f,-.015f,.015f,.009f),
                    Row(neck+.067f,-.027f,.027f,.008f),Row(neck+.099f,-.028f,.028f,.007f),
                    Row(neck+.166f,-.021f,.021f,.0055f),Row(neck+.243f,-.009f,.009f,.003f),
                    Row(Reach[id],-.00055f,.00055f,.0004f));
                for(int sign=-1;sign<=1;sign+=2){
                    Rod(Steel,V(0,neck,sign*.007f),V(0,neck+.221f,sign*.003f),.0038f,.00042f,8);
                    Orb(Brass,V(sign*.015f,neck-.056f,0),.003f,.004f,.004f);
                }
                for(int j=0;j<7;j++)Band(neck-.139f+.0047f*j,.0165f,.0025f,Hide);
            }else Point(neck,Reach[id],.032f);
        }

        void Sword()
        {
            bool longHilt=id==1 || id==5 || id==13;
            bool eastern=id==1 || id==14;
            bool twin=id==5 || id==6 || id==13 || id==16;
            float start=longHilt?-.205f:-.075f;
            Wrap(start,.071f,eastern?id==1?Ink:Red:id==15||id==19?Ivory:Hide);
            if(eastern)
            {
                int steps=longHilt?10:5;
                for(int sign=-1;sign<=1;sign+=2)
                for(int i=0;i<steps;i++)
                {
                    float f=(i+.5f)/steps;
                    Orb(Ivory,V(sign*.017f,Mathf.Lerp(start,.071f,f),0),.002f,.009f,.005f);
                }
                // Guard diameter for the katana follows Met 36.120.199 and
                // 36.120.210. Keep the capture's hand seat and blade length.
                float guardRadius=id==1?.0415f:.049f;
                float gauge=id==1?.0046f:.0065f;
                Rod(Iron,Y(.074f-gauge*.5f),Y(.074f+gauge*.5f),guardRadius,-1,64);
                Band(.069f,.022f,.0055f,Brass);
                Band(.078f,.022f,.0037f,Brass);
                Band(.087f,.018f,.016f,Bronze);
                var face=Y(.074f+gauge*.5f);
                WireRing(face,Vector3.up,guardRadius-.00125f,.00095f,Iron,80);
                WireRing(face,Vector3.up,guardRadius*.756f,.0008f,id==14?Bronze:Iron,96,
                    number==17?5:number==18?4:8);
                WireRing(face,Vector3.up,.024f,.00069f,Bronze);
                for(int j=0;j<6;j++){
                    float angle=Tau*j/6+.29f,rad=guardRadius*.865f;
                    Vector3 seat=face+V(C(angle)*rad,0,S(angle)*rad);
                    WireRing(seat,Vector3.up,.00245f,.00046f,Brass,18);
                    Orb(Bronze,seat,.0011f,.00072f,.0011f);
                }
                if(id==14) for(int i=-1;i<=1;i++)
                    Rod(Red,Y(start),V(-.097f,start-.064f+i*.014f,.033f+i*.018f),.005f,.012f);
            }
            else if(id==6)
            {
                Orb(Ash,Y(.071f),.031f,.023f,.056f);
                Orb(Bronze,Y(.086f),.033f,.009f,.054f);
                Orb(Ash,Y(start-.027f),.033f,.031f,.036f);
                Band(start-.03f,.037f,.005f,Bronze);
            }
            else if(id==15 || id==19)
            {
                if(id==15){
                    // The yatagan grip flares into two ears.
                    for(int s=-1;s<=1;s+=2){
                        Rod(Ivory,V(s*.008f,start+.036f,0),V(s*.025f,start,-.017f),.013f,.019f);
                        Orb(Ivory,V(.026f*s,start,-.019f),.019f,.023f,.029f);
                        Orb(Brass,V(.044f*s,start,-.018f),.002f,.006f,.006f);
                    }
                }else Orb(Ivory,V(0,start,-.012f),.025f,.022f,.032f);
                Band(.066f,.024f,.018f,Bronze);
            }
            else
            {
                float span=id==13? .197f:id==16? .155f:id==5? .132f:.089f;
                for(int sign=-1;sign<=1;sign+=2)
                {
                    Vector3 end=V(0,id==13? .164f:id==16? .103f:.071f,sign*span);
                    Rod(id==5||id==16?Steel:Bronze,Y(.076f),end,id==16? .008f:.016f,id==16? .005f:.011f);
                    Orb(Brass,end,.012f,.012f,.012f);
                    if(id==5||id==13||id==16){
                        var axis=(end-Y(.076f)).normalized;
                        float r=id==16?.0055f:.0118f;
                        WireRing(end-axis*.015f,axis,r,.0015f,Brass,20);
                        WireRing(end-axis*.020f,axis,r+.00022f,.0011f,Iron,20);
                    }
                    if(id==13)
                        for(int k=0;k<3;k++)
                            Orb(Steel,end+V(0,.014f*C(k*Tau/3),.014f*S(k*Tau/3)),.009f,.013f,.013f);
                }
                if(id==8) Band(start-.015f,.044f,.015f,Bronze);
                if(id==16 || id==8)
                {
                    Vector3 last=Y(start-.011f);
                    for(int j=1;j<=12;j++)
                    {
                        float a=j*Mathf.PI/12;
                        Vector3 next=V(-.018f*S(a),.003f-.09f*C(a),.104f*S(a));
                        Rod(Brass,last,next,.006f);
                        last=next;
                    }
                    if(id==16)
                    {
                        for(int k=0;k<6;k++)
                        {
                            Vector3 prev=Y(.052f);
                            for(int i=1;i<=7;i++)
                            {
                                float t=i/7f,a=k*Tau/6+t*1.65f;
                                Vector3 next=V(.077f*S(t*Mathf.PI)*C(a),.056f+.088f*t,.077f*S(t*Mathf.PI)*S(a));
                                Rod(Steel,prev,next,.0043f);
                                prev=next;
                            }
                        }
                    }
                }
                Orb(id==12?Brass:Steel,V(0,start-.027f,id==12? .022f:0),.027f,.031f,.03f);
            }

            float L=Reach[id];
            if(twin)
            {
                // Compare the Pompeii gladius (Naples 5757, 49 mm wide).
                // Keep its parallel sides and short taper distinct from the
                // longer, more triangular European cut-and-thrust blades.
                float w=id==16?.009f:id==6?.0245f:id==13?.031f:number==15?.0275f:.026f;
                float waist=id==6?.973f:id==16?.65f:.8f;
                float shoulder=id==6?.946f:id==16?.37f:id==13?.62f:.53f;
                float half=id==16?.0041f:id==6?.0039f:id==13?.0048f:.0043f;
                Blade(true,Row(.071f,-w,w,half),Row(.168f,-w*.975f,w*.975f,half*.94f),
                    Row(L*.64f,-w*waist,w*waist,half*.69f),Row(L*.83f,-w*shoulder,w*shoulder,half*.49f),
                    Row(L,-.0006f,.0006f,.0005f));
            }
            else
            {
                float curve=id==4?.102f:id==8? .156f:id==12? .209f:id==1? .063f:id==14? .122f:id==19? .053f:.035f;
                float width=id==1? .033f:id==19? .074f:id==14? .055f:.043f;
                var rows=new Vector4[17];
                for(int j=0;j<=16;j++)
                {
                    float t=j/16f, c=-curve*t*t+(id==15? .066f*S(t*Mathf.PI):0);
                    float w=width*(id==1?1-.24f*t:.86f+.33f*t)*Mathf.Clamp01((1.001f-t)*7.2f);
                    float rootGauge=id==1?.00365f:id==19?.0049f:.00405f;
                    rows[j]=Row(Mathf.Lerp(.081f,L,t),c-w*.5f,c+w*.5f,rootGauge*(1-.51f*t)*(1-.82f*Mathf.Pow(t,18)));
                }
                Blade(false,rows);
            }
        }

        void Axe(bool light)
        {
            float h=light? .317f:.526f, k=light? .65f:1;
            Rod(Wood,Y(light?-.106f:-.184f),Y(h+.055f),.019f,.024f);
            // The haft flares through the palm. Carry a raised binding above
            // the wood and keep the stitching inside the grasp allowance.
            Wrap(-.099f,.096f,Hide,.0204f);
            Band(h,.034f,.094f,Iron);
            Band(h+.052f,.029f,.012f);
            Band(h-.052f,.03f,.008f,Bronze);
            Block(Iron,V(0,h,-.047f),.046f,.071f,.07f);
            // Peened poll washers and narrow binding at the axe eye.
            // Keep the working edge and the socket clear.
            if(Detailed&&!light){
                for(int sign=-1;sign<=1;sign+=2){
                    var seat=V(.0234f*sign,h,-.055f);
                    var n=Vector3.right*sign;
                    WireRing(seat,n,.013f,.0017f,number==22?Brass:Steel,40);
                    WireRing(seat,n,.008f,.0013f,Bronze,48,number==9?3:4);
                    Orb(Steel,seat,.0027f,.0052f,.0052f);
                }
                for(int j=0;j<5;j++){
                    float t=h-.065f-.0053f*j;
                    Band(t,.0249f,.0038f,j==0||j==4?Bronze:Hide);
                }
            }
            // Folded cheeks sweep down into the beard. The ground edge follows the same curve.
            for(int side=-1;side<=1;side+=2)
            {
                Vector3 FacePoint(float t, float f)
                {
                    float y=Mathf.Lerp(-.191f,.091f,t);
                    float z=.181f-.046f*(2*t-1)*(2*t-1);
                    return V(side*k*Mathf.Lerp(.024f,.0007f,f),h+k*Mathf.Lerp(.093f*t-.049f,y,f),k*z*f);
                }
                for(int j=0;j<16;j++)
                {
                    float a=(side>0?j:j+1)/16f,b=(side>0?j+1:j)/16f;
                    Panel(Steel,FacePoint(a,0),FacePoint(a,.84f),FacePoint(b,.84f),FacePoint(b,0));
                    Panel(Edge,FacePoint(a,.84f),FacePoint(a,1),FacePoint(b,1),FacePoint(b,.84f));
                }
                for(int j=0;j<3;j++)
                    Orb(Brass,V(side*.020f*k,h+(.018f*j-.023f)*k,.042f*k),.004f,.005f,.005f);
                // Inset paired strands on each axe cheek. Sample the changing
                // cheek width instead of projecting the pattern onto the air.
                for(int strand=-1;strand<=1;strand+=2){
                    Vector3 Strand(float f){
                        float phase=(f-.33f)*Tau*3.3f;
                        float t=.53f+.119f*strand*S(phase);
                        var p=FacePoint(t,f);
                        p.x+=side*k*(.00076f+.00063f*strand*C(phase));
                        return p;
                    }
                    for(int j=0;j<26;j++){
                        float a=.33f+j*.017f;
                        Rod(strand<0?Iron:number==22?Bronze:Brass,Strand(a),Strand(a+.017f),.00165f*k,-1,5);
                    }
                }
            }
            for (int j=0;j<=1;j++)
            {
                float y=h+k*(j==0?-.191f:.091f), w=j==0 ? -k : k;
                Panel(Iron,V(-.024f*w,h+k*(j*.093f-.049f),0),V(.024f*w,h+k*(j*.093f-.049f),0),
                    V(.0007f*w,y,.135f*k),V(-.0007f*w,y,.135f*k));
            }
        }

        void Club()
        {
            if(number==29){
                float head=Reach[id]-.072f;
                Rod(Wood,Y(-.12f),Y(head),.019f,.016f);
                Wrap(-.094f,.096f,Hide);
                Orb(Bronze,Y(head),.067f,.062f,.067f);
                for(int i=0;i<6;i++){
                    float angle=i*Mathf.PI/3;
                    Rod(Bronze,Y(head),V(.101f*Mathf.Cos(angle),head,.101f*Mathf.Sin(angle)),.034f,.009f,8);
                }
                Band(head-.065f,.022f,.025f,Brass);return;
            }
            Wrap(-.135f,.094f);
            Orb(Wood,Y(-.152f),.034f,.027f,.034f);
            Block(Wood,Y(.406f),.047f,.621f,.112f);
            for(int s=-1;s<=1;s+=2)
            {
                Block(Hide,V(.023f*s,.408f,0),.008f,.606f,.069f);
                Block(Wood,V(.027f*s,.409f,0),.004f,.59f,.008f);
                for(int i=0;i<9;i++)
                {
                    float y=.143f+i*.064f;
                    // Individual stone flakes bedded into the wooden spine.
                    float edge=.083f+.003f*S(i*13.7f+s);
                    for(int face=-1;face<=1;face+=2){
                        Vector3 a=V(.009f*face,y-.03f,s*.048f),b=V(.009f*face,y+.03f,s*.048f);
                        Vector3 c=V(.001f*face,y+.026f,s*edge),d=V(.001f*face,y-.022f,s*(edge-.004f));
                        if(face*s==1)Panel(Obsidian,d,c,b,a);else Panel(Obsidian,a,b,c,d);
                        Vector3 Opposite(Vector3 v)=>new Vector3(-v.x,v.y,v.z);
                        if(face*s==1){
                            Panel(Obsidian,c,d,Opposite(d),Opposite(c));
                            Panel(Obsidian,b,c,Opposite(c),Opposite(b));
                            Panel(Obsidian,d,a,Opposite(a),Opposite(d));
                        }
                    }
                    Rod(Russet,V(s*.028f,y-.025f,-.019f),V(s*.028f,y+.012f,.019f),.002f);
                }
            }
        }

        void Taiaha()
        {
            if(number==35){
                Rod(Wood,Y(-.59f),Y(Reach[id]),.021f,.015f,18);
                Wrap(-.32f,-.12f,Hide);Wrap(.022f,.21f,Hide);return;
            }
            // Lead with the broad rau. The carved head and arero occupy the
            // shorter end behind the grip. Keep the two existing hand stations.
            const int sides=16;
            var blade=Face(Russet);
            for(int j=0;j<=12;j++){
                float t=j/12f;
                float width=.018f+.029f*Mathf.Sin(t*2.03f);
                float depth=.018f-.009f*t;
                for(int i=0;i<sides;i++){
                    float angle=Tau*i/sides;
                    Vertex(new Vector3(depth*C(angle),.53f+.56f*t,width*S(angle)));
                }
                if(j>0)Bridge(blade,vertices.Count-2*sides,sides);
            }
            Orb(Wood,Y(1.088f),.009f,.004f,.044f);
            Rod(Russet,Y(-.207f),Y(.536f),.018f);
            Wrap(-.08f,.098f);Wrap(.30f,.423f);
            Orb(Wood,Y(-.24f),.034f,.078f,.047f);
            Rod(Russet,Y(-.285f),Y(-.46f),.031f,.003f);
            for(int s=-1;s<=1;s+=2){
                Orb(Ivory,V(.034f*s,-.242f,0),.006f,.014f,.016f);
                Orb(Obsidian,V(.039f*s,-.242f,0),.004f,.008f,.008f);
                for(int k=0;k<7;k++)
                    Rod(k%3==1?Hide:Red,Y(-.17f),V(.01f*k-.025f,-.052f+.014f*k,s*(.068f+.006f*k)),.004f,.01f);
            }
            for(int i=0;i<4;i++)Band(-.188f+i*.016f,.024f,.01f,i%2==0?Ivory:Hide);
        }

        void Naginata()
        {
            Rod(Russet,Y(-.46f),Y(.824f),.017f);
            Wrap(-.1f,.113f); Wrap(.283f,.428f); Wrap(.687f,.78f,Ink);
            Band(-.455f,.023f,.048f,Bronze);
            Band(.82f,.036f,.018f);
            for(int j=-1;j<=1;j++) Rod(Red,Y(.691f),V(.02f*j,.52f,.109f+.021f*j),.006f,.013f);
            Blade(false,Row(.82f,-.019f,.022f,.006f),Row(.99f,-.034f,.027f,.006f),
                Row(1.10f,-.053f,.012f,.005f),Row(1.174f,-.082f,-.022f,.004f),
                Row(1.245f,-.127f,-.086f,.003f),Row(1.30f,-.182f,-.181f,.0005f));
        }


        // A field knife keeps the same gameplay reach and palm centre.
        // Change the hilt, pommel, fuller and point without moving the socket.
        void CombatKnife(){
            if(Campaign){
                int scales=number==64?Russet:number==67?Hide:number==66?Ash:Wood;
                bool tapered=number==61||number==62||number==68;
                Rod(scales,Y(-.078f),Y(.068f),.019f,.016f,18);
                for(int j=-1;j<=1;j+=2){
                    Block(scales,V(j*.013f,-.004f,0),.009f,.131f,.025f);
                    for(int k=-1;k<=1;k+=2)Rod(Brass,V(j*.017f,k*.043f,0),V(j*.019f,k*.043f,0),.003f,-1,10);
                }
                if(number==64||number==63)for(int j=0;j<10;j++)Band(-.066f+j*.014f,.019f,.003f,Hide);
                Band(-.075f,.021f,.015f,Iron);Band(.065f,.018f,.009f,Iron);
                WireRing(Y(-.0825f),Vector3.down,.016f,.00115f,Steel,28);
                Block(Iron,Y(.075f),.025f,.011f,tapered?.103f:.075f);
                float width=tapered?.015f:.022f;
                Blade(false,Row(.08f,-width,width,.005f),Row(.187f,-width,width,.005f),
                    Row(.244f,-width*.5f,width*.85f,.003f),Row(.289f,.0038f,.0042f,.00015f));
                for(int side=-1;side<=1;side+=2)
                    Rod(Iron,V(.004f*side,.105f,.004f),V(.0036f*side,.215f,.004f),.0014f,-1,8);
                return;
            }
            int gripDye=number>71?clothTint:Olive;
            Rod(Ink,Y(-.08f),Y(.077f),.021f,.019f,24);
            for(int k=-1;k<=1;k+=2){
                Block(gripDye,V(.018f*k,-.001f,0),.008f,.132f,.027f);
                for(int j=-1;j<=1;j++)Rod(Iron,V(.022f*k,j*.052f,0),V(.024f*k,j*.052f,0),.004f,-1,10);
                for(int j=0;j<6;j++)Rod(Iron,V(.0058f*k,.103f+j*.005f,-.02f),V(.0058f*k,.104f+j*.005f,-.013f),.00095f,-1,6);
            }
            for(int i=-5;i<=5;i++)Band(.012f*i,.022f,.004f,Iron);
            Band(-.078f,.023f,.012f,Steel);
            Block(Iron,Y(.078f),.03f,.013f,.084f);
            // Knurled butt insert and blackened eyelet seats. Neither changes
            // the hand station, blade path or extents of the grip.
            WireRing(Y(-.084f),Vector3.down,.0165f,.0012f,Ink,32);
            Rod(Iron,Y(-.084f),Y(-.0846f),.012f,-1,24);
            for(int side=-1;side<=1;side+=2){
                var seat=V(.015f*side,.078f,-.033f);
                WireRing(seat,Vector3.right*side,.0044f,.00088f,Ink,16);
                Rod(Ink,seat,seat+Vector3.right*(.0004f*side),.0031f,-1,12);
            }
            if(dressed){
                // Keep both stations, guard and point at the original marks.
                // Change the spine, belly and swage on the individual meshes.
                bool narrow=number==72||number==77||number==80||number==81||number==85||number==89||number==96;
                bool swept=number==75||number==78||number==87||number==90||number==94;
                bool clipped=number==74||number==79||number==82||number==86||number==93||number==98||number==99;
                float w=narrow?.015f:swept?.019f:clipped?.022f:.020f;
                float back=narrow?-.012f:clipped?-.005f:swept?-.017f:-.011f;
                float rise=clipped?.207f:narrow?.164f:.191f;
                float shoulder=swept?.024f:clipped?.021f:narrow?.013f:.017f;
                Blade(narrow,Row(.084f,-w,w,.006f),Row(.109f,-w,w,.006f),
                    Row(rise,-w,shoulder,.0052f),Row(.247f,back,shoulder*.86f,.0041f),
                    Row(.274f,clipped?.001f:back*.43f,.010f,.0022f),Row(.289f,.0028f,.0032f,.00016f));
                // Recessed fasteners on the non-grasping sides of the grip.
                for(int side=-1;side<=1;side+=2)
                for(int j=-1;j<=1;j++){
                    Rod(Ink,V(.024f*side,.052f*j,0),V(.0243f*side,.052f*j,0),.0022f,-1,6);
                }
                return;
            }
            Blade(false,Row(.084f,-.021f,.022f,.006f),Row(.115f,-.021f,.022f,.006f),
                Row(.211f,-.021f,.021f,.005f),Row(.252f,-.008f,.016f,.004f),Row(.289f,.003f,.003f,0));
        }

        // Attach the kit in the scan's bind coordinates so it follows head turns
        // independently of breathing, torso lean and direction changes.
        // Plain shell with a rolled rim, two straps and front cartridge pouches.
        // Attach to the same head, chest and pelvic matrices as the field uniform.
        void FieldKit(Transform root){
            int wool=clothTint;
            bool broad=number==61||number==62||number==65;
            float radius=broad?.19f:.155f, depth=broad?.213f:.188f;
            Orb(wool,V(0,1.695f,.018f),.147f,.125f,.179f);
            for(int j=0;j<56;j++){
                Vector3 Rim(float t,float width)=>V(radius*width*C(t),1.703f-.029f*width-.016f*(broad?0:1-S(t)),.023f+depth*width*S(t));
                float a=j*Tau/56,b=(j+1)*Tau/56;
                Panel(wool,Rim(a,.68f),Rim(b,.68f),Rim(b,1),Rim(a,1));
                Rod(wool,Rim(a,1),Rim(b,1),.0038f,-1,8);
            }
            for(int s=-1;s<=1;s+=2)Rod(Hide,V(s*.121f,1.68f,.07f),V(s*.077f,1.552f,.108f),.008f);
            helmet=Bake("Steel field helmet",root,true);
            for(int s=-1;s<=1;s+=2){
                for(int j=-2;j<=2;j++){
                    float x=s*(.108f+j*.008f);
                    Rod(Hide,V(x,1.062f,.146f),V(x,1.385f,.16f),.007f);
                    Rod(Hide,V(x,1.385f,.16f),V(x,1.489f,.078f),.008f);
                    Rod(Hide,V(x,1.489f,.078f),V(x,1.473f,-.09f),.008f);
                    Rod(Hide,V(x,1.473f,-.09f),V(s*.061f,1.061f,-.163f),.008f);
                }
                Block(Brass,V(s*.107f,1.27f,.169f),.052f,.018f,.009f);
            }
            carrier=Bake("Leather braces",root,true);
            for(int i=0;i<40;i++){
                Vector3 At(float a)=>V(.175f*C(a),.99f,.147f*S(a));
                Rod(Hide,At(i*Tau/40),At((i+1)*Tau/40),.027f);
            }
            for(int s=-1;s<=1;s+=2)for(int j=0;j<2;j++){
                float x=s*(.057f+j*.063f);
                Block(Hide,V(x,1.022f,.154f),.06f,.104f,.05f);
                Block(wool,V(x,1.045f,.177f),.062f,.048f,.019f);
                Orb(Brass,V(x,1.024f,.189f),.005f,.005f,.003f);
            }
            battleBelt=Bake("Cartridge belt",root,true);
        }
        // Shared rings give stuffed webbing a continuous normal. The cap
        // shares the rolled edge, with no detached trim around the corners.
        void PaddedKit(int dye,Vector3 center,float width,float height,float depth,float lean=0){
            const int sides=24,levels=12;
            int start=vertices.Count;
            var tris=Face(dye);
            float Round(float x)=>Mathf.Sign(x)*Mathf.Pow(Mathf.Abs(x),.53f);
            for(int row=0;row<=levels;row++){
                float y=2f*row/levels-1;
                float end=Mathf.Abs(y);
                float taper=1-.055f*y*y-.17f*Mathf.Pow(end,12);
                for(int i=0;i<sides;i++){
                    float angle=Tau*i/sides;
                    float x=Round(C(angle)),z=Round(S(angle));
                    float pleat=.031f*S(13*y+3*x)+.024f*S(8*y-6*x);
                    float face=taper*(1+pleat*(1-x*x)+.048f*(1-y*y));
                    Vertex(center+V(.5f*width*x*taper,.5f*height*y,.5f*depth*z*face-lean*y));
                    if(row==0)continue;
                    int a=start+(row-1)*sides+i,b=start+(row-1)*sides+(i+1)%sides;
                    Tri(tris,a,a+sides,b);Tri(tris,b,a+sides,b+sides);
                }
            }
            int top=start+levels*sides;
            for(int i=1;i<sides-1;i++){
                Tri(tris,start,start+i,start+i+1);
                Tri(tris,top,top+i+1,top+i);
            }
        }
        void NavalKit(Transform root){
            int web=clothTint;
            const int rubber=0x171e24, tape=0x738080, lens=0x29525e;
            // A single mounting plate for lighter patrol kits, folded optics for the others.
            bool optics=number==71||number==72||number==77||number==78||number==80||
                number==82||number==85||number==87||number==90||number==94||number==96||number==99;
            if(optics){
            Block(rubber,V(0,1.738f,.159f),.067f,.063f,.034f);
            Block(web,V(0,1.764f,.179f),.038f,.081f,.024f,-12);
            Rod(Iron,V(-.068f,1.792f,.15f),V(.068f,1.792f,.15f),.011f);
            for(int s=-1;s<=1;s+=2){
                float x=.043f*s;
                Vector3 a=V(x,1.755f,.177f),b=V(x,1.833f,.122f);
                Vector3 p(float t)=>Vector3.LerpUnclamped(a,b,t);
                Rod(rubber,a,b,.024f,.027f,24);
                for(int i=0;i<4;i++)Rod(web,p(.15f+i*.18f),p(.20f+i*.18f),.027f,.027f,24);
                Rod(Iron,p(.83f),p(1.05f),.03f,.03f,24);
                Rod(lens,p(1.05f),p(1.06f),.024f,.024f,24);
                Rod(Obsidian,p(-.06f),a,.019f,.019f,24);
                // Recessed eyepiece, focus ring, retaining hinge and pivot cap.
                Rod(rubber,p(-.082f),p(-.064f),.021f,.022f,24);
                Rod(lens,p(-.087f),p(-.083f),.016f,.016f,24);
                Rod(Iron,p(.35f),p(.39f),.028f,.028f,24);
                Rod(rubber,p(.65f),p(.71f),.028f,.028f,24);
                Rod(web,V(.064f*s,1.792f,.15f),V(.078f*s,1.792f,.15f),.014f,.012f,16);
                Rod(Iron,V(.078f*s,1.792f,.15f),V(.08f*s,1.792f,.15f),.006f,.006f,8);
                Block(web,V(.109f*s,1.713f,.03f),.02f,.028f,.135f);
                for(int i=-2;i<=2;i++)Block(rubber,V(.119f*s,1.714f,.032f+i*.022f),.006f,.021f,.012f);
            }
            }else{
                Block(web,V(0,1.732f,.162f),.077f,.051f,.014f);
                for(int side=-1;side<=1;side+=2){
                    Orb(rubber,V(.111f*side,1.65f,.021f),.03f,.061f,.047f);
                    Rod(web,V(.125f*side,1.65f,.01f),V(.095f*side,1.736f,.023f),.009f);
                }
            }
            // Comms boom from the left ear cup.
            var mount=V(.107f,1.617f,.028f);var ear=V(.116f,1.606f,.071f);
            Orb(rubber,mount,.017f,.018f,.02f);
            Rod(rubber,mount,ear,.008f);
            var bend=V(.095f,1.567f,.139f);
            Rod(rubber,ear,bend,.005f);Rod(rubber,bend,V(.044f,1.576f,.158f),.005f);
            Orb(rubber,V(.042f,1.576f,.158f),.019f,.011f,.012f);
            helmet=Bake("Helmet optics and comms",root,true);

            // Three offset magazine shingles, woven retention and pull tabs.
            for(int i=-1;i<=1;i++){
                float x=.078f*i,z=.181f-.012f*i*i;
                Block(rubber,V(x,1.226f,z),.067f,.163f,.04f);
                Block(web,V(x,1.193f,z+.009f),.077f,.126f,.055f);
                for(int s=-1;s<=1;s+=2){
                    Rod(rubber,V(x+s*.036f,1.138f,z+.034f),V(x+s*.036f,1.25f,z+.034f),.003f);
                    for(int j=-1;j<=1;j++)Block(rubber,V(x+s*.038f,1.194f+j*.037f,z+.009f),.004f,.022f,.055f);
                }
                for(int j=-1;j<=1;j++){
                    Block(rubber,V(x,1.194f+j*.037f,z+.038f),.075f,.023f,.006f);
                    Block(web,V(x,1.194f+j*.037f,z+.042f),.043f,.025f,.004f);
                }
                for(int s=-1;s<=1;s+=2){
                    Rod(rubber,V(x+s*.029f,1.25f,z+.037f),V(x+s*.007f,1.31f,z+.017f),.003f);
                    Block(Iron,V(x+s*.023f,1.279f,z+.02f),.005f,.042f,.005f);
                }
                Block(tape,V(x,1.303f,z+.023f),.023f,.015f,.009f);
            }
            // Keep the original insignia on its own kit.
            if(number>=71&&number<=76){
            Block(rubber,V(0,1.353f,.165f),.112f,.066f,.015f);
            for(int j=-3;j<=3;j++)Block(tape,V(0,1.353f+.008f*j,.174f),.098f,.0037f,.002f);
            Block(web,V(.027f,1.365f,.176f),.046f,.032f,.003f);
            for(int j=0;j<5;j++)for(int k=0;k<3;k++)
                Block(tape,V(.01f+j*.008f,1.357f+.008f*k,.178f),.003f,.003f,.002f);
            }else{
                Block(web,V(0,1.353f,.165f),.112f,.054f,.013f);
                for(int j=-1;j<=1;j++)Block(rubber,V(.028f*j,1.353f,.175f),.024f,.032f,.008f);
            }
            // Split shoulder pads, lock bars, a radio with a routed lead and
            // a low-profile hydration pack. Keep the rifle pocket clear.
            const int field=0x505441,khaki=0x827956;
            PaddedKit(web,V(0,1.285f,-.173f),.254f,.357f,.145f,.011f);
            PaddedKit(field,V(0,1.285f,-.229f),.227f,.301f,.078f,.011f);
            // Compression bands follow the curved rear pocket and tuck
            // into the side panels, instead of floating on a flat box.
            for(int i=0;i<5;i++){
                float y=1.185f+i*.051f;
                for(int k=-5;k<5;k++){
                    Vector3 At(int j,float dh){
                        float u=j*.2f;
                        return V(u*.112f,y+dh-.004f*(1-u*u),-.276f+.038f*Mathf.Pow(u,4)+(y-1.285f)*.073f);
                    }
                    Panel(web,At(k,-.011f),At(k+1,-.011f),At(k+1,.011f),At(k,.011f));
                }
            }
            for(int s=-1;s<=1;s+=2){
                float x=.118f*s;
                PaddedKit(field,V(.126f*s,1.401f,.133f),.069f,.177f,.057f,-.026f);
                for(int j=-1;j<=1;j+=2)
                    Rod(web,V(x+j*.025f,1.329f,.174f),V(.134f*s+j*.025f,1.474f,.125f),.0034f,-1,8);
                Rod(field,V(.134f*s,1.48f,.106f),V(x,1.476f,-.145f),.033f);
                Block(rubber,V(x,1.389f,.153f),.064f,.063f,.031f,13);
                for(int k=-1;k<=1;k++)Block(k==0?khaki:web,V(x,1.39f+k*.022f,.17f-k*.005f),.051f,.009f,.007f,13);
                PaddedKit(field,V(.153f*s,1.198f,.127f),.073f,.148f,.08f);
                Block(web,V(.153f*s,1.225f,.168f),.074f,.063f,.021f);
                Block(rubber,V(.153f*s,1.19f,.177f),.029f,.034f,.014f);
            }
            Block(rubber,V(-.173f,1.342f,.102f),.071f,.15f,.058f);
            Rod(rubber,V(-.19f,1.393f,.1f),V(-.193f,1.42f,.093f),.009f,.006f);
            for(int i=0;i<5;i++)Block(web,V(-.172f,1.322f+.012f*i,.133f),.052f,.006f,.004f);
            for(int i=0;i<16;i++){
                Vector3 Lead(float t)=>V(-.176f+.087f*t,1.413f+.056f*t-.087f*S(t*3.14f),.135f+.042f*S(t*3.14f));
                Rod(Ink,Lead(i/16f),Lead((i+1)/16f),.004f);
            }
            carrier=Bake("Maritime carrier",root,true);
            Rod(rubber,Vector3.zero,V(-.034f,.17f,-.065f),.0046f,.0023f);
            Orb(web,V(-.034f,.17f,-.065f),.0037f,.0041f,.0037f);
            whip=Bake("Flexible aerial",carrier);
            for(int k=0;k<48;k++){
                float t=Tau*k/48,t1=Tau*(k+1)/48;
                Vector3 Belt(float a,float h)=>V(.175f*C(a),.991f+h,.138f*S(a));
                for(int j=-1;j<=1;j++)Rod(j==0?web:rubber,Belt(t,j*.019f),Belt(t1,j*.019f),.016f);
                if(k%3==0)Rod(web,Belt(t,-.029f),Belt(t,.029f),.019f);
            }
            Block(rubber,V(0,.991f,.153f),.111f,.064f,.021f);
            Block(khaki,V(0,.991f,.167f),.069f,.039f,.009f);
            battleBelt=Bake("Utility belt",root,true);
            for(int s=-1;s<=1;s+=2){
                Block(field,V(0,-.041f,0),.086f,.135f,.116f);
                Block(web,V(0,-.012f,.005f),.094f,.066f,.121f);
                Block(rubber,V(0,-.034f,.069f),.026f,.042f,.009f);
                Block(khaki,V(0,-.045f,.075f),.019f,.014f,.003f);
                for(int k=-1;k<=1;k++){
                    Block(web,V(s*.044f,-.061f+k*.018f,0),.005f,.012f,.103f);
                    Block(field,V(s*.048f,-.061f+k*.018f,0),.004f,.014f,.024f);
                }
                for(int j=-1;j<=1;j+=2){
                    Rod(0x32372f,V(s*.044f,-.102f,j*.05f),V(s*.044f,.014f,j*.05f),.0023f);
                    Rod(khaki,V(s*.048f,.013f,j*.052f),V(s*.048f,-.036f,j*.052f),.0008f);
                }
                // Folded lid binding, pull tab and box stitching. Bake these
                // into the moving pouch so its draw count stays unchanged.
                for(int edge=-1;edge<=1;edge+=2){
                    float x=.036f*edge;
                    Rod(khaki,V(x,.016f,.066f),V(x,-.039f,.066f),.0011f);
                    Rod(web,V(.011f*edge,-.05f,.071f),V(.009f*edge,-.075f,.077f),.0031f);
                    Rod(khaki,V(.012f*edge,-.01f,.067f),V(-.012f*edge,.011f,.067f),.0009f);
                }
                Rod(web,V(-.009f,-.075f,.077f),V(.009f,-.075f,.077f),.0031f);
                var pouch=Bake("Belt pouch",battleBelt);
                pouch.localPosition=V(.178f*s,1.008f,.041f);
                if(s<0)utilityL=pouch;else utilityR=pouch;
            }
        }
        internal void FitKit(Matrix4x4 head,Matrix4x4 chest,Matrix4x4 hips,bool visible,float dt){
            Show(battleBelt,visible);
            Show(helmet,visible);Show(carrier,visible);
            if(!visible)return;
            battleBelt.localPosition=hips.GetColumn(3);battleBelt.localRotation=hips.rotation;
            helmet.localPosition=head.GetColumn(3);helmet.localRotation=head.rotation;
            carrier.localPosition=chest.GetColumn(3);carrier.localRotation=chest.rotation;
            if(Campaign)return;
            var mount=V(-.193f,1.42f,.093f);
            whip.localPosition=mount;
            Vector3 point=chest.MultiplyPoint3x4(mount);
            if(!followingKit||dt>=.1f){
                gearBend=bendSpeed=previousSpeed=Vector3.zero;
                followingKit=true;
            }else if(dt>.0001f){
                Vector3 speed=Vector3.ClampMagnitude((point-previousPoint)/dt,4);
                Vector3 acceleration=Quaternion.Inverse(carrier.localRotation)*(speed-previousSpeed)/dt;
                previousSpeed=speed;
                var goal=Vector3.ClampMagnitude(new Vector3(-acceleration.z,0,acceleration.x)*.29f,14);
                int count=Mathf.Max(1,Mathf.CeilToInt(dt*120));
                float h=dt/count;
                for(int i=0;i<count;i++){
                    bendSpeed+=((goal-gearBend)*364-bendSpeed*21)*h;
                    gearBend+=bendSpeed*h;
                }
            }
            previousPoint=point;
            whip.localRotation=Quaternion.Euler(gearBend);
            utilityL.localRotation=Quaternion.Euler(-.54f*gearBend+Vector3.forward*-3);
            utilityR.localRotation=Quaternion.Euler(-.42f*gearBend+Vector3.forward*3);
        }

        void Gun(bool pistol)
        {
            if(pistol&&(number==45||number==69||number==112)){Handgun();return;}
            if(Campaign&&!pistol){
                // Wood furniture, iron sights and a single barrel on the shared rifle socket.
                int stock=number==61||number==63?Wood:number==68||number==66?Russet:Hide;
                bool longStock=number==61||number==62||number==68||number==70;
                Block(stock,V(0,.056f,longStock?.238f:.209f),.055f,.055f,longStock?.581f:.523f);
                if(number==62||number==70)Block(Iron,V(0,.003f,.118f),.04f,.087f,.064f,-8);
                if(number==63||number==64)Block(Iron,V(0,.037f,.12f),.048f,.036f,.089f);
                if(number==67)Block(Iron,V(0,-.002f,.122f),.041f,.124f,.062f,-6);
                if(longStock)Rod(Iron,V(0,.084f,.514f),V(0,.084f,.542f),.024f,-1,18);
                for(int k=0;k<3;k++)Block(Iron,V(0,.108f+.002f*k,.116f+k*.008f),.027f,.009f,.006f);
                Block(stock,V(0,-.012f,-.041f),.05f,.125f,.063f,-18);
                Block(stock,V(0,.02f,-.198f),.061f,.106f,.269f,-5);
                Block(Iron,V(0,.016f,-.336f),.064f,.116f,.011f);
                Rod(Iron,V(0,.084f,-.06f),V(0,.084f,.603f),.022f,.012f,24);
                for(float z=.19f;z<.51f;z+=.24f)Block(Iron,V(0,.064f,z),.058f,.076f,.014f);
                Block(Iron,V(0,.104f,.566f),.014f,.032f,.019f);
                Block(Iron,V(0,.103f,.032f),.022f,.02f,.036f);
                Rod(Iron,V(.01f,.09f,.019f),V(.052f,.068f,-.009f),.005f);
                Orb(Iron,V(.052f,.068f,-.009f),.012f,.012f,.012f);
                return;
            }
            if(pistol)
            {
                float tip=id==15 ? .318f : .363f;
                int metal=id==15 ? Bronze : Iron;
                Rod(Wood,V(0,-.073f,-.036f),V(0,.06f,.006f),.026f,.032f);
                Orb(Brass,V(0,-.073f,-.036f),.03f,.026f,.037f);
                Block(Wood,V(0,.052f,tip*.40f),.056f,.048f,tip+.03f);
                Rod(metal,V(0,.078f,-.021f),V(0,.078f,tip),.025f,.017f,16);
                Rod(Brass,V(0,.078f,tip-.021f),V(0,.078f,tip),.02f);
                Rod(Ink,V(0,.078f,tip),V(0,.078f,tip+.001f),.013f);
                for(int i=0;i<3;i++)
                {
                    float z=.018f+i*.088f;
                    Rod(Brass,V(0,.078f,z),V(0,.078f,z+.009f),.026f-.002f*i);
                }
                Rod(Brass,V(0,.041f,.035f),V(0,-.016f,.064f),.005f);
                Rod(Brass,V(0,-.016f,.064f),V(0,-.032f,-.005f),.005f);
                Orb(metal,V(.03f,.065f,.036f),.008f,.022f,.056f);
                Rod(Iron,V(.029f,.056f,.028f),V(.029f,.115f,-.008f),.009f);
                Block(Steel,V(.029f,.113f,.007f),.023f,.02f,.047f,23);
                for(int i=-1;i<=1;i+=2) Orb(Brass,V(.037f,.065f,.036f+i*.033f),.004f,.006f,.006f);
                return;
            }
            // The visible furniture is fighter-specific. Keep the original
            // muzzle, sight line, length and both grip locations fixed.
            int finish=number>71?clothTint:Olive;
            bool water=number==75||number==78||number==87||number==90||number==94;
            bool police=number==80||number==81||number==89||number==99;
            bool field=number==73||number==79||number==83||number==92||number==95||number==98;
            if(water||police){
                Rod(water?Iron:Ink,V(0,.084f,.459f),V(0,.084f,.61f),.024f,-1,28);
                for(int k=0;k<4;k++)Rod(Ink,V(0,.084f,.475f+k*.019f),V(0,.084f,.479f+k*.019f),.025f,-1,24);
            }
            if(field){
                Rod(Iron,V(0,.169f,-.064f),V(0,.169f,.015f),.023f,-1,24);
                Rod(Ink,V(0,.169f,-.066f),V(0,.169f,-.04f),.029f,-1,24);
                Rod(Jade,V(0,.169f,-.067f),V(0,.169f,-.066f),.019f,-1,24);
            }
            if(police||number==72||number==85||number==91){
                Rod(Iron,V(.038f,.081f,.369f),V(.038f,.081f,.471f),.015f,-1,20);
                Rod(Ivory,V(.038f,.081f,.471f),V(.038f,.081f,.473f),.011f,-1,20);
            }
            // Guard, safety, takedown pins, optic rims and barrel crown.
            Rod(Ink,V(0,.036f,.088f),V(0,.014f,.08f),.005f);
            Rod(Ink,V(0,.014f,.08f),V(0,.018f,.025f),.004f);
            Rod(Iron,V(0,.041f,.049f),V(0,.021f,.055f),.004f);
            for(int side=-1;side<=1;side+=2){
                for(int j=0;j<3;j++){
                    float z=.008f+.075f*j;
                    Rod(Ink,V(.029f*side,.072f,z),V(.032f*side,.072f,z),.0055f,-1,16);
                    Orb(Steel,V(.032f*side,.072f,z),.0008f,.0015f,.0015f);
                    WireRing(V(.032f*side,.072f,z),Vector3.right*side,.0041f,.00058f,Iron,16);
                }
                Block(Ink,V(.029f*side,.094f,.091f),.005f,.024f,.082f);
                Block(Iron,V(.032f*side,.097f,.091f),.003f,.017f,.074f);
            }
            for(int j=0;j<3;j++)Rod(Iron,V(0,.084f,.566f+j*.018f),V(0,.084f,.570f+j*.018f),.019f,-1,24);
            Rod(Obsidian,V(0,.084f,.611f),V(0,.084f,.612f),.010f,-1,24);
            Rod(Ink,V(0,.169f,.093f),V(0,.169f,.101f),.031f,-1,24);
            Rod(Ink,V(0,.081f,-.193f),V(0,.081f,-.034f),.024f,-1,24);
            Block(finish,V(0,.082f,-.183f),.058f,.051f,.123f,4);
            Block(Ink,V(0,.043f,-.243f),.060f,.132f,.025f,7);
            Block(Ink,V(0,-.011f,-.003f),.044f,.137f,.054f,13);
            Block(Iron,V(0,.084f,.081f),.059f,.078f,.253f);
            Block(finish,V(0,.084f,.336f),.051f,.052f,.278f);
            Block(Ink,V(0,-.039f,.134f),.042f,.194f,.068f,-10);
            Block(Ink,V(0,.127f,.195f),.041f,.013f,.454f);
            for(int j=0;j<16;j++) Block(Iron,V(0,.137f,.194f+j*.016f),.038f,.01f,.009f);
            for(int j=0;j<9;j++) Block(Ink,V(0,.083f,.227f+j*.027f),.054f,.021f,.016f);
            Block(Ink,V(0,.144f,.053f),.044f,.033f,.083f);
            Rod(Iron,V(0,.169f,.01f),V(0,.169f,.101f),.029f);
            Rod(Jade,V(0,.169f,.101f),V(0,.169f,.102f),.023f);
            Rod(Iron,V(0,.084f,.448f),V(0,.084f,.61f),.012f);
            Rod(Ink,V(0,.084f,.564f),V(0,.084f,.611f),.018f);
            Block(Ink,V(0,.113f,.45f),.018f,.074f,.029f);
            // Layered prop silhouette, raised ribs and contrasting recesses.
            // Keep the same pose sockets and the support hand section clear.
            Block(finish,V(0,.022f,-.231f),.053f,.066f,.036f,7);
            Rod(finish,V(0,.007f,-.216f),V(0,.066f,-.131f),.016f,.021f,20);
            Block(Ink,V(0,.112f,-.183f),.049f,.009f,.113f,4);
            Block(Ink,V(0,.006f,.125f),.052f,.052f,.088f,-10);
            Block(finish,V(0,-.131f,.151f),.048f,.017f,.076f,-10);
            Block(Iron,V(0,.046f,.122f),.062f,.019f,.118f);
            for(int side=-1;side<=1;side+=2){
                for(int j=-1;j<=1;j++)
                    Block(Olive,V(side*.021f,-.072f,.14f+.018f*j),.005f,.095f,.007f,-10);
                Block(Ink,V(.029f*side,.085f,-.185f),.005f,.016f,.074f,4);
                for(int j=0;j<4;j++){
                    float z=.355f+.029f*j;
                    Block(Iron,V(.025f*side,.083f,z),.005f,.032f,.021f);
                    Block(Obsidian,V(.028f*side,.083f,z),.002f,.022f,.011f);
                }
                for(int j=0;j<5;j++)
                    Block(Iron,V(.028f*side,.116f,.024f*j),.005f,.007f,.013f);
                Rod(Ink,V(side*.019f,.17f,.048f),V(side*.035f,.17f,.048f),.014f,-1,20);
                Rod(Olive,V(side*.035f,.17f,.048f),V(side*.037f,.17f,.048f),.011f,-1,20);
                WireRing(V(.037f*side,.17f,.048f),Vector3.right*side,.0088f,.0009f,Ink,24);
                for(int j=0;j<8;j++){
                    float a=Tau*j/8;
                    var d=V(0,.0136f*C(a),.0136f*S(a));
                    Rod(Ink,V(.027f*side,.17f,.048f)+d,V(.0345f*side,.17f,.048f)+d,.0011f,-1,5);
                }
            }
            for(int j=0;j<3;j++){
                float z=.009f+.038f*j;
                Rod(Ink,V(0,.169f,z),V(0,.169f,z+.009f),.033f,-1,32);
            }
            Rod(Obsidian,V(0,.169f,.008f),V(0,.169f,.006f),.025f,-1,32);
            Rod(Ink,V(0,.189f,.048f),V(0,.207f,.048f),.013f,-1,24);
            Rod(Iron,V(0,.084f,.47f),V(0,.084f,.494f),.019f,.016f,24);
            for(int j=0;j<4;j++){
                float z=.502f+.015f*j;
                Rod(Ink,V(0,.084f,z),V(0,.084f,z+.007f),.014f,-1,24);
            }
        }

        void Secondary()
        {
            if(PlainsKit&&(Hardwood||TradeAxe)&&!Pistol){Hatchet(.308f);return;}
            if(id==3 || id==13) { Axe(true); return; }
            if(Pistol) { Gun(true); return; }
            if(id==11) { Orb(0x756d62,V(0,.011f,.002f),.028f,.036f,.027f); return; }
            if(id==18) { Wrap(-.08f,.07f,Ink); Point(.07f,.349f,.024f); return; }
            float[] length={.79f,.194f,0,0,.71f,.823f,.92f,.702f,.756f,.837f,.653f,0,.712f,0,.256f,0,0,.82f,0,.727f};
            bool dart=id==1 || id==14;
            float tip=length[id], tail=dart ? -.085f : id==10 ? -.261f : id==6 ? -.579f : -.49f;
            float neck=dart ? .071f : tip-.145f;
            Rod(dart?Iron:Ash,Y(tail),Y(id==6 ? .43f : neck),dart ? .011f : .014f,.011f);
            if(id==6) Rod(number==4?Ash:Iron,Y(.425f),Y(neck),.013f,number==4?.011f:.007f);
            if(id==10)
                for(int i=0;i<3;i++)
                    Orb(Red,V(.013f*C(i*Tau/3),tail+.063f,.013f*S(i*Tau/3)),.007f,.057f,.007f);
            Wrap(-.061f,.06f,Hide,.014f);
            Band(neck-.014f,.015f,.025f,Iron);
            Band(tail,.015f,.012f,Bronze);
            Point(neck,tip,dart ? .016f : .022f);
        }

        void Shield()
        {
            if(PlainsKit){BuffaloHide();return;}
            BoardHardware();
            if(ShapedBoard){LongBoard();return;}
            if(id==0){
                // Bent wooden core, laced hide and inner reinforcing ribs.
                for(int i=0;i<96;i++){
                    float a=Tau*i/96,b=Tau*(i+1)/96;
                    Vector3 Back(float angle,float t)=>V(.41f*t*C(angle),.41f*t*S(angle),.059f*(1-t*t)-.029f);
                    Rod(Hide,Back(a,.914f),Back(b,.914f),.009f,-1,8);
                    Rod(Hide,Back(a,.674f),Back(b,.674f),.0055f,-1,8);
                    if(i%4==0){
                        Rod(Brass,Back(a,.886f),Back(a,.94f),.003f,-1,6);
                        Orb(Brass,Back(a,.674f),.006f,.006f,.006f);
                    }
                }
            }
            if(id==6) Scutum();
            else if(id==7) HideShield();
            else RoundShield();
        }

        void RoundShield()
        {
            float radius=BoardWidth;
            float crown=id==0 ? .059f : id==3 ? .008f : .043f;
            int rim=id==3 ? Steel : id==17||number==12||number==41 ? Hide : id==4 ? Bronze : Brass;
            Vector3 At(float t,float angle,float offset=0)
                => V(radius*t*C(angle),radius*t*S(angle),crown*(1-t*t)+offset);
            int n=id==0?96:48;
            if(Detailed && id!=0){
                // Separate continuous outer and inner faces, both following
                // the crown. Avoid the faceted radial lighting of a board
                // assembled from disjoint wedges.
                const int facets=160,rows=42;
                for(int face=0;face<2;face++){
                    bool front=face==0;
                    float depth=front?0:-.025f;
                    int center=Vertex(At(0,0,depth));
                    for(int row=1;row<=rows;row++){
                        float t=row/(float)rows;
                        float rolled=.0011f*Bell((t-.872f)/.029f)-.0016f*Bell((t-.923f)/.027f);
                        int ring=vertices.Count;
                        for(int j=0;j<facets;j++){
                            float a=j*Tau/facets;
                            float warp=t*(1-t)*.0025f*S(7*a+t*6)*C(5*a-8*t);
                            Vertex(At(t,a,depth+warp+(front?rolled:0)));
                        }
                        for(int j=0;j<facets;j++){
                        int material=!front?Hide:number==11?Bronze:number==12?0x83502d:id==17?0x7c4b2b:id==4?Hide:id==3?((j/(facets/8))%2==0?Blue:0x762f27):Ink;
                            var tris=Face(material);
                            int a=ring+j,b=ring+(j+1)%facets;
                            if(!front){int swap=a;a=b;b=swap;}
                            if(row==1)Tri(tris,center,b,a);
                            else{
                                Tri(tris,a-facets,b-facets,b);
                                Tri(tris,a-facets,b,a);
                            }
                        }
                    }
                }
                // Hide return, through-rivets, and small back washers are
                // visible in the reverse shot as the board rotates.
                for(int j=0;j<n;j++){
                    float a=j*Tau/n,b=(j+1)*Tau/n;
                    Rod(Russet,At(.953f,a,-.025f),At(.953f,b,-.025f),.0036f,-1,8);
                    if((j&1)==0){
                        Orb(rim,At(.945f,a,-.025f),.009f,.009f,.003f);
                        Orb(Iron,At(.945f,a,-.028f),.0039f,.0039f,.0017f);
                    }
                }
            }
            if(id==0){
                // Spin one continuous bronze facing. Shared normals prevent
                // the light breaking into flat wedges as the shield turns.
                const int sectors=192, steps=68;
                var front=Face(Bronze);
                int hub=Vertex(At(0,0));
                for(int k=1;k<=steps;k++){
                    float t=k/(float)steps;
                    float Groove(float r,float w){float d=(t-r)/w;return Mathf.Exp(-d*d);}
                    float bead=.0015f*Groove(.756f,.012f)-.0024f*Groove(.816f,.038f)
                        +.0023f*Groove(.903f,.014f)+.002f*Groove(.974f,.016f);
                    int current=vertices.Count;
                    for(int j=0;j<sectors;j++){
                        float a=Tau*j/sectors;
                        Vertex(At(t,a,bead+.00049f*S(17*a+12*t)*S(31*t-8*a)*t));
                    }
                    if(k==1){
                        for(int j=0;j<sectors;j++)Tri(front,hub,current+(j+1)%sectors,current+j);
                    }else{
                        // The parent socket reflects Z. Match the negative
                        // winding of the front fan and the painted device.
                        for(int j=0;j<sectors;j++){
                            int a=current+j,b=current+(j+1)%sectors;
                            Tri(front,a-sectors,b,a);Tri(front,a-sectors,b-sectors,b);
                        }
                    }
                }
            }
            for(int j=0;j<n;j++)
            {
                float a=Tau*j/n,b=Tau*(j+1)/n;
                int board=id==17 ? 0x7c4b2b : id==4 ? Hide : id==0 ? Bronze : id==3 ? (j/6)%2==0 ? Blue : 0x762f27 : Ink;
                var center=Face(board);
                if(id!=0&&!Detailed)Tri(center,Vertex(At(0,a)),Vertex(At(.2f,b)),Vertex(At(.2f,a)));
                if(id==0||!Detailed)Tri(Face(Hide),Vertex(At(0,a,-.025f)),Vertex(At(.2f,a,-.025f)),Vertex(At(.2f,b,-.025f)));
                for(int i=1;i<5&&(id==0||!Detailed);i++)
                {
                    float u=i*.2f,v=u+.2f;
                    if(id!=0)Panel(board,At(u,a),At(u,b),At(v,b),At(v,a));
                    Panel(Hide,At(u,a,-.025f),At(v,a,-.025f),At(v,b,-.025f),At(u,b,-.025f));
                }
                Panel(rim,At(1,a),At(1,b),At(1,b,-.025f),At(1,a,-.025f));
                Rod(rim,At(1,a,-.01f),At(1,b,-.01f),.016f);
                Rod(rim,At(.89f,a),At(.89f,b),.005f);
                if(number!=12&&number!=41&&j%(id==0?4:2)==0) Orb(Brass,At(.945f,a),.007f,.007f,.007f);
                if(id==8&&number!=12&&number!=41) Rod(Brass,At(.72f,a),At(.72f,b),.003f);
                if(id==0){
                    if((j&1)==1)continue;
                    b=Tau*(j+2)/n;
                    float p=Mathf.Lerp(a,b,.23f),q=Mathf.Lerp(a,b,.74f);
                    // Raised bronze meander between the chased inner fillets.
                    Rod(Bronze,At(.772f,a),At(.772f,b),.003f,-1,6);
                    Rod(Brass,At(.858f,a),At(.858f,b),.0027f,-1,6);
                    Rod(Brass,At(.797f,a),At(.837f,a),.0035f,-1,6);
                    Rod(Brass,At(.837f,a),At(.837f,q),.0035f,-1,6);
                    Rod(Brass,At(.837f,q),At(.811f,q),.0035f,-1,6);
                    Rod(Brass,At(.811f,q),At(.811f,p),.0035f,-1,6);
                    Rod(Brass,At(.797f,a),At(.797f,b),.0035f,-1,6);
                }else if(id==3){
                    float a2=Mathf.Lerp(a,b,.46f);
                    Rod(Hide,At(.971f,a,.003f),At(1,a2,.005f),.0038f,-1,6);
                    Rod(Hide,At(1,a2,.005f),At(1,b,-.026f),.004f,-1,6);
                }else if(id==4&&number!=11){
                    for(int k=1;k<=14;k++){
                        float t=.14f+.051f*k;
                        Rod((j+k)%3==0?Wood:0x996339,At(t,a),At(t,b),.0058f,-1,6);
                    }
                }else if(id==17){
                    Rod((j%4)<2?Ivory:Russet,At(.83f,a),At(.925f,(a+b)*.5f),.0043f,-1,6);
                    Rod((j%4)<2?Ivory:Russet,At(.925f,(a+b)*.5f),At(.83f,b),.0043f,-1,6);
                }else if(number==41){
                    for(int k=0;k<18;k++){
                        float t=.403f+.033f*k;
                        Rod(k%2==0?0x382820:0x44352b,At(t,a),At(t,b),.0044f,-1,7);
                        if(j%3==k%3)Rod(0x705644,At(t-.017f,a,.0042f),At(t+.017f,a+.024f,.0042f),.0011f,-1,5);
                    }
                }else if(number==12){
                    Rod(Russet,At(.942f,a,.002f),At(.985f,b,.004f),.003f,-1,7);
                    if(j%3==0)Rod(Ash,At(.938f,a,.001f),At(.966f,a,.003f),.002f,-1,6);
                }else if(id==8){
                    Rod(Brass,At(.744f,a),At(.819f,(a+b)*.5f),.0028f,-1,6);
                    Rod(Brass,At(.819f,(a+b)*.5f),At(.744f,b),.0028f,-1,6);
                }
            }
            if(id==3&&Detailed){
                // Close-set straps return behind the board. The metal
                // washers sit on the crown, below the lip of the boss.
                int stations=number==9?3:number==22?8:4;
                for(int j=0;j<stations;j++){
                    float angle=Tau*(j+.5f)/stations;
                    var centre=At(.498f,angle,.0009f);
                    var metal=number==9?Bronze:number==22?Brass:Iron;
                    WireRing(centre,Vector3.back,.0134f,.002f,metal,28);
                    Orb(metal,centre,.009f,.009f,.003f);
                    Orb(Steel,centre+V(0,0,.0024f),.0048f,.0048f,.0023f);
                    Orb(Hide,At(.498f,angle,-.0255f),.013f,.013f,.0036f);
                    Orb(Iron,At(.498f,angle,-.028f),.006f,.006f,.003f);
                }
            }
            if(id==0&&(number==2||number==8))ShieldInlay(radius,crown);
            else if(id==0)
            {
                for(int sign=-1;sign<=1;sign+=2)
                for(int j=0;j<12;j++)
                {
                    Vector3 Mark(float t,float edge)
                    {
                        float x=sign*(.18f*t+edge*(.96f+.22f*t)),y=.202f-.37f*t;
                        return V(x,y,.004f+crown*(1-(x*x+y*y)/(radius*radius)));
                    }
                    float a=(sign>0 ? j : j+1)/12f,b=(sign>0 ? j+1 : j)/12f;
                    Panel(Red,Mark(a,-.024f),Mark(a,.024f),Mark(b,.024f),Mark(b,-.024f));
                }
            }
            else if(id==17){
                Orb(Hide,V(0,0,crown),.075f,.075f,.014f);
                for(int k=0;k<8;k++) Orb(Russet,At(.204f,k*Tau/8,.007f),.009f,.009f,.006f);
            }
            else if(number==12){
                // Tie the hide hand loop and the armband to the face.
                for(int s=-1;s<=1;s+=2){
                    var p=BackPlate(BoardHand.x,.121f*s)+V(0,0,.027f);
                    var q=BackPlate(BandStation,.099f*s)+V(0,0,.027f);
                    Orb(Russet,p,.017f,.017f,.006f);
                    Orb(Russet,q,.017f,.017f,.006f);
                }
            }
            else if(id==3||id==4||number==41)
            {
                Rod(Iron,V(0,0,crown),V(0,0,crown+.011f),.112f,-1,32);
                Orb(Steel,V(0,0,crown),.088f,.088f,.076f);
                var foot=V(0,0,crown+.011f);
                WireRing(foot,Vector3.back,.090f,.0025f,id==3?Steel:Bronze,80);
                WireRing(foot,Vector3.back,.108f,.0017f,Steel,80);
                for(int i=0;i<8;i++){
                    float a=(i+.5f)*Tau/8;
                    var p=foot+V(.099f*C(a),.099f*S(a),0);
                    Orb(id==3?Iron:Bronze,p,.006f,.006f,.0024f);
                    Orb(Brass,p+V(0,0,.0019f),.0034f,.0034f,.0016f);
                }
                for(int i=0;i<8;i++) Orb(Brass,At(.256f,Tau*i/8,.012f),.006f,.006f,.006f);
            }
            else for(int i=0;i<4;i++)
            {
                Vector3 p=At(.414f,Tau*(i+.5f)/4);
                Orb(Bronze,p,.041f,.041f,.014f);
                Orb(Brass,p,.03f,.03f,.027f);
            }
        }

        void Scutum()
        {
            Vector3 At(float x,float y,float lift=0) => V(x,y,.035f-1.12f*x*x+lift);
            for(int j=0;j<24;j++)
            {
                float a=(j-12)*.02225f,b=a+.02225f;
                Panel(Red,At(a,-.473f),At(a,.473f),At(b,.473f),At(b,-.473f));
                Panel(Wood,At(a,-.473f,-.022f),At(b,-.473f,-.022f),At(b,.473f,-.022f),At(a,.473f,-.022f));
                for(int i=-1;i<=1;i+=2)
                {
                    Rod(Brass,At(a,.473f*i,-.011f),At(b,.473f*i,-.011f),.015f);
                    Rod(Bronze,At(a,.435f*i),At(b,.435f*i),.005f);
                }
            }
            for(int sign=-1;sign<=1;sign+=2)
            {
                Rod(Brass,At(.267f*sign,-.473f,-.011f),At(.267f*sign,.473f,-.011f),.015f);
                Rod(Bronze,At(.233f*sign,-.435f),At(.233f*sign,.435f),.005f);
                for(int j=0;j<13;j++) Orb(Brass,At(sign*.249f,-.42f+.07f*j),.006f,.006f,.006f);
                for(int side=-1;side<=1;side+=2)
                for(int j=0;j<5;j++)
                {
                    float q=.08f+j*.047f;
                    Rod(Brass,At(.016f*sign,q*side),At(.132f*sign,(q+.047f)*side,.004f),.013f,.016f);
                    Rod(Brass,At(.132f*sign,(q+.047f)*side,.004f),At(.201f*sign,(q+.112f)*side),.016f,.001f);
                }
            }
            for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2){
                Orb(Brass,At(.087f*i,.087f*j,.014f),.009f,.009f,.006f);
                Rod(Bronze,At(.014f*i,.132f*j),At(.014f*i,.39f*j),.005f,-1,8);
                Rod(Brass,At(.014f*i,.39f*j),At(.064f*i,.344f*j),.006f,.002f,8);
            }
            // The gladiator's paired raised palm branches follow the curved
            // face, distinguishing the arena kit from the legionary board.
            if(number==4){
                for(int s=-1;s<=1;s+=2)for(int t=-1;t<=1;t+=2){
                    for(int j=0;j<13;j++){
                        float y=.126f+.0215f*j;
                        float x=.216f-.046f*(j*j/169f);
                        Rod(Bronze,At(s*x,t*y,.003f),At(s*(x-.001f*(1+j*.5f)),t*(y+.022f),.003f),.0029f,-1,7);
                        if(j%2==0)Rod(Brass,At(s*x,t*y,.004f),At(s*(x-.026f),t*(y+.019f),.004f),.0041f,.001f,7);
                    }
                }
            }
            Block(Bronze,At(0,0),.221f,.219f,.017f);
            Orb(Steel,At(0,0),.092f,.092f,.082f);
            WireRing(At(0,0,.0085f),Vector3.back,.097f,.0027f,Brass,72);
            for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2){
                var p=At(0,0,.0085f)+V(x*.094f,y*.094f,0);
                WireRing(p,Vector3.back,.009f,.0017f,Iron,24);
                Orb(Brass,p,.005f,.005f,.0036f);
            }
        }

        void HideShield()
        {
            Vector3 At(float u,float v,float lift=0)
                => V(.221f*u*Mathf.Pow(Mathf.Max(.002f,1-v*v),.81f),.532f*v,.036f*(1-u*u)+lift);
            for(int j=0;j<32;j++)
            {
                float a=j/16f-1,b=a+.0625f;
                for(int i=0;i<10;i++)
                {
                    float u=i*.2f-1,v=u+.2f;
                    int tone=S(j*.46f+i*.32f)+C(j*.29f-i*.77f)>.55f ? Hide : Ivory;
                    Panel(tone,At(u,a),At(u,b),At(v,b),At(v,a));
                    Panel(Wood,At(u,a,-.01f),At(v,a,-.01f),At(v,b,-.01f),At(u,b,-.01f));
                }
                for(int sign=-1;sign<=1;sign+=2)
                {
                    Rod(Hide,At(sign,a,-.004f),At(sign,b,-.004f),.009f);
                    Rod(Russet,At(.95f*sign,a,.004f),At(sign,(a+b)*.5f,.005f),.003f,-1,6);
                }
            }
            // The reinforcing stave sits on the reverse of the hide.
            Rod(Wood,V(0,-.62f,.006f),V(0,.64f,.006f),.016f);
            for(int j=-6;j<=6;j++)
            for(int sign=-1;sign<=1;sign+=2)
            {
                Block(j%2==0 ? Ink : Ivory,V(.043f*sign,j*.047f,.039f),.051f,.022f,.013f);
                Rod(Hide,V(.021f*sign,j*.047f,.04f),V(0,j*.047f,-.013f),.007f);
            }
            for(int i=0;i<7;i++)
                Rod(Ink,V(0,.564f,.006f),V(.037f*C(i*Tau/7),.66f,.006f+.037f*S(i*Tau/7)),.006f,.012f);
        }
    }
}
