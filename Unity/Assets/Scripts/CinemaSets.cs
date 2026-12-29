using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gladiators {
    public sealed partial class BattleArena {
        int dressedVenue = -1;
        Mesh scenery;
        Transform sceneryRoot;
        Material scenerySurface;
        Texture2D setFloor;

        void DressCinemaSet() {
            if (sceneryRoot && dressedVenue == arena) return;
            DisposeCinemaSet();
            var builder=new CinemaSetBuilder(arena);
            scenery=builder.Build();
            setFloor=builder.FloorMap();
            ground.SetTexture("_SetFloor",setFloor);
            scenerySurface = new Material(Resources.Load<Shader>("CinemaScenery"));
            scenerySurface.SetVector("_Inlay", CinemaSetBuilder.InlayFor(arena));
            sceneryRoot = DesktopAssets.Part(location, scenery.name, scenery, scenerySurface);
            sceneryRoot.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
            dressedVenue = arena;
        }

        void DisposeCinemaSet() {
            // Destroy is deferred. Don't render the previous venue on a same-frame switch.
            if (sceneryRoot) {
                sceneryRoot.gameObject.SetActive(false);
                Destroy(sceneryRoot.gameObject);
            }
            if (scenery) Destroy(scenery);
            if (scenerySurface) Destroy(scenerySurface);
            if (setFloor) {
                if(ground)ground.SetTexture("_SetFloor",null);
                Destroy(setFloor);
                setFloor=null;
            }
            dressedVenue = -1;
        }
    }

    // One static draw per venue. All measurements in metres, +Z points outward
    // from the fight. The outer photo dome contributes the distant skyline.
    internal sealed class CinemaSetBuilder {
        // Count each modeled fitting once, independent of tessellation.
        int details;
        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        void Detail(){details++;}
#if UNITY_EDITOR
        internal void Inspect(int previous){
            var mesh=Build();
            try{
                int invalid=0;
                for(int i=0;i<indices.Count;i+=3){
                    var a=points[indices[i]];
                    var b=points[indices[i+1]];
                    var c=points[indices[i+2]];
                    var area=Vector3.Cross(b-a,c-a).sqrMagnitude;
                    if(!(area>=1e-15f&&float.IsFinite(area)))invalid++;
                }
                Debug.Log($"Set review venue={venue} before={previous} details={details} triangles={indices.Count/3} invalid={invalid} draws={mesh.subMeshCount}");
                if(invalid!=0||details<previous*1.7f||mesh.subMeshCount!=1)
                    throw new InvalidOperationException("Set review failed in "+venue);
            }finally{UnityEngine.Object.Destroy(mesh);}
        }
#endif
        readonly int venue;
        readonly System.Random rng;
        readonly List<Vector3> points = new List<Vector3>(48000);
        readonly List<Color32> tint = new List<Color32>(48000);
        readonly List<Vector4> data = new List<Vector4>(48000);
        readonly List<int> indices = new List<int>(72000);
        readonly List<Vector3> practicals = new List<Vector3>(20);
        Quaternion bearing;
        static readonly Vector3 X = Vector3.right, Y = Vector3.up, Z = Vector3.forward;
        const float Circle = 2 * Mathf.PI;
        // Surface identifiers are also used in CinemaScenery.shader.
        const int Stone=0, Timber=1, Metal=2, Silk=3, Reed=4, Fire=5, Lamp=6, Glass=7;
        const int Bronze=0xb47d40, Gold=0xe0b45c, Iron=0x4b4542, Oak=0x70462e, Cedar=0x9a6544;
        const int Marble=0xd7c5a8, Slate=0x56585d, Ash=0x383335, Granite=0x87837c;
        const int Vermilion=0x9b3023, Lapis=0x284775, Jade=0x33796b, Sand=0xc79e63;

        // Finish of each set's carved mouldings, in Stages order. Wild terrain
        // keeps its own plants, stone and wood without architectural gilding.
        enum Carving { Score, Key, Braid, Ovolo, Lozenge, Star, Step }
        static readonly (int dye,Carving pattern)[] finishes={
            (0x9f7053,Carving.Score),    // Valley of Ash
            (0xc69247,Carving.Key),      // Jade Gate
            (0x97734e,Carving.Braid),    // Raven Fjord
            (0xc68649,Carving.Ovolo),    // Red Amphitheatre
            (0xd4ac69,Carving.Ovolo),    // Colosseum
            (0xae7849,Carving.Key),      // Thermopylae
            (0xb59258,Carving.Lozenge),  // Samurai Castle
            (0xc18e53,Carving.Braid),    // Viking Longhouse
            (0x268c91,Carving.Lozenge),  // Egyptian Temple
            (0xa36139,Carving.Braid),    // Mongolian Steppe
            (0x437d72,Carving.Step),     // Aztec Pyramid
            (0x978577,Carving.Lozenge),  // Medieval Castle
            (0x7a8283,Carving.Score),    // Great Wall
            (0xa06c40,Carving.Score),    // African Savannah
            (0x837763,Carving.Score),    // Scottish Highlands
            (0xe2ae62,Carving.Star),     // Persian Palace
            (0xa67d42,Carving.Key),      // Shaolin Temple
            (0xddac63,Carving.Star),     // Arena of Time
        };
        internal static Vector4 InlayFor(int index){
            var finish=finishes[index];
            var c=((Color)Paint(finish.dye,1)).linear;
            return new Vector4(c.r,c.g,c.b,(float)finish.pattern);
        }

        public CinemaSetBuilder(int arena) {
            venue = arena;
            rng = new System.Random(9029 + venue * 157);
        }

        float R(float min, float max) => Mathf.Lerp(min,max,(float)rng.NextDouble());
        static Vector3 V(float x,float y,float z) => new Vector3(x,y,z);
        static Vector3 Radial(float a) => V(Mathf.Cos(a),0,Mathf.Sin(a));
        static Color32 Paint(int rgb,float value) =>
            new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,(byte)Mathf.Clamp(value*200,0,255));

        void Vertex(Vector3 p, Color32 c, int surface, float u=0,float v=0,float weight=0) {
            points.Add(bearing*p);
            tint.Add(c);
            data.Add(new Vector4(surface,u,v,weight));
        }

        void QuadIndex(int a,int b,int c,int d) {
            indices.Add(a); indices.Add(b); indices.Add(c);
            indices.Add(a); indices.Add(c); indices.Add(d);
        }

        void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color32 col,int surface,int repeats=0) {
            int j = points.Count;
            if(repeats>0){
                Vertex(a,col,surface,0,0,1); Vertex(b,col,surface,0,1,1);
                Vertex(c,col,surface,repeats,1,1); Vertex(d,col,surface,repeats,0,1);
            } else {
                Vertex(a,col,surface); Vertex(b,col,surface);
                Vertex(c,col,surface); Vertex(d,col,surface);
            }
            QuadIndex(j,j+1,j+2,j+3);
        }

        // Boards, lintels, tapering retaining walls and pitched eaves.
        void Block(Vector3 p,Vector3 x,Vector3 y,Vector3 z,int colour,int surface=Stone,float taper=1) {
            Detail();
            var col = Paint(colour,R(.84f,1.10f));
            // Only the two broad faces of a narrow lintel or railing carry
            // inlay. Terminate on a whole repeat at both ends, even on tapers.
            float height=y.magnitude,width=x.magnitude;
            int count=surface<=Metal && height>=.064f && height<=.39f && width>3.35f*height
                ? Mathf.Clamp(Mathf.RoundToInt(width/(1.12f*height)),3,28) : 0;
            x*=.5f; y*=.5f; z*=.5f;
            Vector3 a=p-y-x-z,b=p-y+x-z,c=p-y+x+z,d=p-y-x+z;
            Vector3 e=p+y-(x+z)*taper,f=p+y+(x-z)*taper,g=p+y+(x+z)*taper,h=p+y+(z-x)*taper;
            Face(a,e,f,b,col,surface,count); Face(b,f,g,c,col,surface);
            Face(c,g,h,d,col,surface,count); Face(d,h,e,a,col,surface);
            Face(e,h,g,f,col,surface); Face(a,b,c,d,col,surface);
        }

        void Box(float x,float y,float z,float width,float height,float depth,int rgb,int surface=Stone,float taper=1) =>
            Block(V(x,y,z),X*width,Y*height,Z*depth,rgb,surface,taper);

        void Beam(Vector3 a,Vector3 b,float width,float depth,int rgb,int surface=Timber) {
            Vector3 across = Vector3.Cross(b-a,Z).normalized;
            Block((a+b)*.5f,across*width,b-a,Z*depth,rgb,surface);
        }

        // A turned profile, including horizontal cap faces. Split at each
        // change in radius to retain sharp mouldings without split seams.
        void Tube(Vector3 a,Vector3 b,float r,float s,int rgb,int surface=Stone,int sides=12,bool caps=true) {
            Detail();
            Vector3 axis=(b-a).normalized;
            Vector3 u=Vector3.Cross(axis,Mathf.Abs(axis.z)>.98f ? X : Z).normalized;
            Vector3 v=Vector3.Cross(u,axis);
            Color32 col=Paint(rgb,R(.91f,1.08f));
            int k=points.Count;
            // A turned shaft only needs the distance from each collar. No
            // angular coordinate to smear at the join around the back.
            float shaft=axis.y>.998f && surface<=Metal && venue!=0 && venue!=13 &&
                Mathf.Min(r,s)>.084f && Mathf.Max(r,s)<.76f && b.y-a.y>.68f ? b.y-a.y : 0;
            for (int i=0;i<sides;i++) {
                float angle=Circle*i/sides;
                Vector3 n=u*Mathf.Cos(angle)+v*Mathf.Sin(angle);
                Vertex(a+n*r,col,surface,shaft,0,shaft>0?-1:0);
                Vertex(b+n*s,col,surface,shaft,shaft,shaft>0?-1:surface==Fire?1:0);
                int l=k+2*i,m=k+2*((i+1)%sides);
                QuadIndex(l,l+1,m+1,m);
            }
            // Caps have separate normals. Avoid zero-area fans at tips.
            if(!caps) return;
            for (int end=0;end<2;end++) {
                if ((end==0 ? r : s)<.003f) continue;
                int root=points.Count;
                for (int i=0;i<sides;i++) {
                    points.Add(points[k+2*i+end]);tint.Add(col);data.Add(data[k+2*i+end]);
                    if(i<2)continue;
                    indices.Add(root);indices.Add(root+i-1+end);indices.Add(root+i-end);
                }
            }
        }

        void Turn(Vector3 p,float height,float baseRadius,float crown,int rgb,int surface=Stone,int sides=12) =>
            Tube(p,p+Y*height,baseRadius,crown,rgb,surface,sides);

        // A low four-facet setting catches light across the ridge. Its back
        // lies in the host surface and is never visible. Keep all details in
        // the single venue mesh and avoid consuming the layout random stream.
        void Inlay(Vector3 p,Vector3 across,Vector3 rise,Vector3 relief,int dye,int kind=Metal) {
            Detail();
            int j=points.Count;
            var rim=Paint(dye,.83f);
            Vertex(p-across,rim,kind,0,.5f);
            Vertex(p+rise,rim,kind,.5f,1);
            Vertex(p+across,rim,kind,1,.5f);
            Vertex(p-rise,rim,kind,.5f,0);
            Vertex(p+relief,Paint(dye,1.12f),kind,.5f,.5f);
            for(int k=0;k<4;k++){
                indices.Add(j+k);indices.Add(j+(k+1)%4);indices.Add(j+4);
            }
        }

        // Petals, carved leaves and stamped roundels share a measured centre.
        void Rosette(Vector3 p,float r,int count,int colour,int stud,int kind=Metal) {
            for(int k=0;k<count;k++){
                float a=Circle*k/count;
                Vector3 stem=X*Mathf.Cos(a)+Y*Mathf.Sin(a);
                Vector3 width=Y*Mathf.Cos(a)-X*Mathf.Sin(a);
                Inlay(p+stem*(.55f*r),width*(1.27f*r/count),stem*(.45f*r),-Z*(.102f*r),colour,kind);
            }
            Inlay(p,X*(.205f*r),Y*(.205f*r),-Z*(.18f*r),stud,kind);
        }

        void Foliage(Vector3 foot,Vector3 shoot,Vector3 spread,int dye) {
            Detail();
            int k=points.Count;
            Vector3 knee=foot+shoot*.46f+Y*(spread.magnitude*.53f);
            Vertex(foot,Paint(dye,.61f),Reed,.5f,0,0);
            Vertex(knee-spread,Paint(dye,.95f),Reed,0,.46f,.37f);
            Vertex(foot+shoot,Paint(dye,1.18f),Reed,.5f,1,1);
            Vertex(knee+spread,Paint(dye,.89f),Reed,1,.46f,.37f);
            Vertex(knee+Y*(spread.magnitude*.41f),Paint(dye,1.14f),Reed,.5f,.46f,.37f);
            for(int j=0;j<4;j++){
                indices.Add(k+j);indices.Add(k+(j+1)%4);indices.Add(k+4);
            }
        }

        // Two offset rings give each outcrop its own contour, strata and crest.
        void Crag(Vector3 p,float r,float h,int rgb,int surface=Stone) {
            Detail();
            Vector3 top=p+Y*h+X*R(-.27f,.27f)*r;
            Vector3 a=Vector3.zero,b=Vector3.zero,firstA=Vector3.zero,firstB=Vector3.zero;
            for(int i=0;i<=7;i++) {
                Vector3 ray=Radial(Circle*i/7);
                Vector3 c=p+ray*R(.8f,1.15f)*r,d=top+ray*R(.32f,.92f)*r-Y*h*R(.11f,.46f);
                if(i==0){firstA=c; firstB=d;}
                else {
                    if(i==7){c=firstA;d=firstB;}
                    Color32 col=Paint(rgb,R(.78f,1.08f));
                    Face(a,b,d,c,col,surface);
                    int j=points.Count;
                    Vertex(b,col,surface);Vertex(top,col,surface);Vertex(d,col,surface);
                    indices.Add(j);indices.Add(j+1);indices.Add(j+2);
                    if (p.y>.08f) {
                        // The underside is visible on overhead tree crowns.
                        j=points.Count;
                        Vertex(c,col,surface);Vertex(p-Y*h*.29f,col,surface);Vertex(a,col,surface);
                        indices.Add(j);indices.Add(j+1);indices.Add(j+2);
                    }
                }
                a=c;b=d;
            }
        }

        void Grass(Vector3 p,float h,int rgb) {
            Detail();
            // Separate the bamboo spray, prairie seed heads, heather tips
            // and dry steppe leaves by profile, colour and arc of the stem.
            int sprays=venue==16?8:venue==14?4:3;
            int dye=venue==16?0x8c9f46:venue==14?(rgb==0x925478?0xbd7597:0x7c8848):
                venue==13?0xe3b968:0xa29c59;
            for(int j=0;j<sprays;j++){
                float a=Circle*j/sprays+p.x*11+p.z*7;
                var direction=Radial(a);
                float reach=venue==16?.96f:venue==14?.29f:.48f;
                var axis=direction*reach+Y*((venue==16?.15f:.86f)+.21f*Mathf.Cos(3*a));
                float width=venue==16?.021f:venue==14?.024f:.013f;
                Foliage(p,axis*(h*(.77f+.19f*Mathf.Sin(5*a))),Vector3.Cross(Y,direction)*width,dye);
            }
            for(int i=0;i<26;i++) {
                Vector3 ray=Radial(R(0,Circle)),baseAt=p+ray*R(0,p.y>.1f ? .031f : .4f);
                Vector3 span=Vector3.Cross(Y,ray)*R(.017f,.045f);
                Vector3 tip=baseAt+(Y+ray*R(.04f,.78f))*R(.41f,1.14f)*h;
                Vector3 bend=Vector3.Lerp(baseAt,tip,.54f)+Y*h*.1f;
                int j=points.Count;
                Color32 col=Paint(rgb,R(.69f,1.23f));
                Vertex(baseAt-span,col,Reed);Vertex(baseAt+span,col,Reed);
                Vertex(bend+span*.51f,col,Reed,0,0,.35f);
                Vertex(bend-span*.51f,col,Reed,0,0,.35f);
                Vertex(tip,col,Reed,0,0,1);
                QuadIndex(j,j+1,j+2,j+3);
                indices.Add(j+3);indices.Add(j+2);indices.Add(j+4);
            }
        }

        void Standard(Vector3 p,float h,float w,int fabric,int pole=Oak) {
            Detail();
            var crest=p+Y*h;
            Turn(p,h+.12f,.058f,.035f,pole,Timber,8);
            Turn(crest+Y*.1f,.21f,.083f,.002f,Gold,Metal,8);
            Tube(crest-X*w*.62f,crest+X*w*.62f,.034f,.034f,Bronze,Metal,8);
            // Fasten the fabric to the crossbar with folded tabs. The free
            // lower edge is entirely in the shader's moving silk surface.
            for(int x=-3;x<=3;x++){
                Vector3 pin=crest+X*(w*x/6f);
                float depth=.09f+.038f*Mathf.Sin(19*(.5f+x/6f));
                Inlay(pin-Z*.027f,X*.023f,Y*.036f,-Z*.015f,Gold);
                Face(pin-X*.019f+Y*.025f-Z*.02f,pin+X*.019f+Y*.025f-Z*.02f,
                    pin+X*.019f-Y*.016f-Z*(depth+.005f),pin-X*.019f-Y*.016f-Z*(depth+.005f),Paint(fabric,.95f),Timber);
            }
            Color32 col=Paint(fabric,1);
            int start=points.Count;
            for (int j=0;j<=7;j++) for (int i=0;i<=10;i++) {
                float u=i*.1f,v=j/7f;
                float hem=venue==3?.13f*Mathf.Cos(6*Mathf.PI*u):
                          venue==4?.34f*(1-Mathf.Abs(2*u-1)):
                          venue==6?.054f*Mathf.Cos(10*Mathf.PI*u):
                          venue==9?.115f*Mathf.Cos(4*Mathf.PI*u):
                          venue==15?.12f*Mathf.Sin(Mathf.PI*u):.22f*Mathf.Abs(2*u-1);
                float length=w*(1.47f+hem);
                Vector3 drape=crest+X*(u-.5f)*w-Y*length*v-Z*(.09f+.038f*Mathf.Sin(19*u+.67f*v));
                Vertex(drape,col,Silk,u,v,v*v);
                int k=start+j*11+i;
                if(i>0 && j>0)QuadIndex(k-12,k-1,k,k-11);
            }
        }

        void Shield(Vector3 p,float r,int rgb) {
            Tube(p+Z*.065f,p-Z*.024f,r,r,Bronze,Metal,18);
            Tube(p-Z*.024f,p-Z*.079f,r*.90f,r*.84f,rgb,Timber,18);
            for(int i=0;i<4;i++) {
                Vector3 ray=Quaternion.AngleAxis(i*45,Z)*X;
                Tube(p-Z*.076f-ray*r*.85f,p-Z*.076f+ray*r*.85f,.013f,.013f,Bronze,Metal,5);
            }
            Tube(p-Z*.071f,p-Z*.158f,r*.31f,r*.17f,Gold,Metal,12);
            for(int j=0;j<12;j++){
                float a=Circle*(j+.5f)/12;
                Vector3 ray=X*Mathf.Cos(a)+Y*Mathf.Sin(a);
                var rim=p+ray*(r*.929f)-Z*.026f;
                Inlay(rim,Vector3.Cross(Z,ray)*(.053f*r),ray*(.061f*r),-Z*.012f,j%3==0?Iron:Gold);
            }
            Rosette(p-Z*.159f,r*.155f,venue==5?6:8,Bronze,Gold);
        }

        void Brazier(Vector3 p) {
            practicals.Add(bearing*(p+Y*1.31f));
            Turn(p,.14f,.32f,.25f,Iron,Metal);
            Turn(p+Y*.14f,.74f,.20f,.12f,Bronze,Metal);
            Turn(p+Y*.84f,.24f,.14f,.41f,Iron,Metal);
            Turn(p+Y*1.08f,.055f,.43f,.43f,Bronze,Metal);
            Turn(p+Y*1.135f,.024f,.37f,.31f,0xe66612,Fire);
            // Hammered leaves follow the flare of the bowl. Give their
            // outward faces a raised ridge so the local flame can pick it up.
            for(int k=0;k<12;k++){
                var ray=Radial(Circle*k/12);
                Inlay(p+Y*.965f+ray*.281f,Vector3.Cross(Y,ray)*.052f,Y*.108f+ray*.1215f,ray*.027f,Bronze);
                Inlay(p+Y*1.108f+ray*.429f,Vector3.Cross(Y,ray)*.022f,Y*.026f,ray*.016f,Gold);
            }
            for(int i=0;i<8;i++) {
                Vector3 a=p+Y*1.15f+Radial(i*Circle/8)*R(.035f,.26f);
                Tube(a,a+Y*R(.18f,.47f)+X*R(-.04f,.09f),.088f,.002f,0xff982f,Fire,5);
            }
        }

        void Wall(float z,float width,int rows,int rgb,float height=.27f) {
            // Recessed mortar bed, broken bond and coping stones.
            Box(0,rows*height*.49f-.02f,z+.1f,width+.03f,rows*height,.51f,Ash);
            for(int j=0;j<rows;j++) {
                float x=-width*.5f;
                for (int i=0;i<4;i++) {
                    float w=i==3 ? width*.5f-x : width*(i==0 && j%2==1 ? .127f : R(.20f,.27f));
                    Box(x+w*.5f,(j+.5f)*height-.017f,z+R(-.03f,.03f),w-.019f,height-.014f,.55f,rgb);
                    x+=w;
                }
            }
            Box(0,rows*height+.046f,z,width-.012f,.128f,.67f,rgb);
            // Carve the front of the coping, leaving the mortar and the
            // upper walking surface clear. Wet stone and glazed brick differ.
            int dye=venue==6?Slate:venue==8?Jade:venue==15?Lapis:venue==12?0x546669:0x78634f;
            for(int k=-10;k<=10;k++){
                float step=width/21;
                float y=rows*height+.046f;
                Vector3 p=V(k*step,y,z-.336f);
                Inlay(p,X*(.466f*step),Y*.052f,-Z*.017f,dye,Stone);
                Inlay(p-Z*.017f,X*(.165f*step),Y*.018f,-Z*.008f,
                    venue==8||venue==15?Gold:rgb,venue==8||venue==15?Metal:Stone);
            }
        }

        void Gate(float z,float width,int wood,int tiles) {
            for(int side=-1;side<=1;side+=2) {
                float x=side*width*.36f;
                Turn(V(x,0,z),.39f,.29f,.22f,Granite,Stone,8);
                Turn(V(x,.36f,z),2.9f,.168f,.13f,wood,Timber);
                for(int j=0;j<3;j++) {
                    Turn(V(x,.38f+j*1.27f,z),.104f,.176f,.17f,Bronze,Metal);
                    Box(x,2.98f+.13f*j,z,.36f+.23f*j,.13f,.48f+.24f*j,wood,Timber);
                }
                // Suspended rice paper lanterns, rimmed top and bottom.
                var lamp=V(x-side*.33f,2.18f,z-.37f);
                practicals.Add(bearing*(lamp+Y*.22f));
                Turn(lamp+Y*.42f,.89f,.014f,.014f,Iron,Metal,6);
                Turn(lamp,.05f,.106f,.11f,Iron,Metal);
                Turn(lamp+Y*.05f,.11f,.105f,.182f,0xe56b33,Lamp);
                Turn(lamp+Y*.16f,.19f,.182f,.18f,0xf9763a,Lamp);
                Turn(lamp+Y*.35f,.09f,.18f,.104f,0xe56b33,Lamp);
                Turn(lamp+Y*.44f,.05f,.107f,.107f,Iron,Metal);
                for(int k=0;k<12;k++){
                    Vector3 ray=Radial(k*Circle/12);
                    Inlay(lamp+Y*.253f+ray*.181f,Vector3.Cross(Y,ray)*.007f,Y*.101f,ray*.006f,Oak,Timber);
                    // Carry the basket ribs over the shoulders to both
                    // ferrules. These share the existing material and draw.
                    var across=Vector3.Cross(Y,ray)*.0052f;
                    Inlay(lamp+Y*.104f+ray*.145f,across,Y*.056f+ray*.038f,ray*.005f,Oak,Timber);
                    Inlay(lamp+Y*.395f+ray*.143f,across,Y*.046f-ray*.038f,ray*.005f,Oak,Timber);
                }
            }
            Box(0,2.86f,z,width,.165f,.26f,wood,Timber);
            Box(0,3.29f,z,width,.23f,.4f,wood,Timber);
            Box(0,3.09f,z-.22f,.41f,.52f,.087f,Gold,Metal);
            Box(0,3.09f,z-.28f,.34f,.45f,.054f,Lapis);
            Rosette(V(0,3.09f,z-.309f),.146f,venue==1?8:venue==6?5:6,Gold,Bronze);
            // Curve each eave upward and run round roof tiles along the slope.
            for(int i=-10;i<=10;i++) {
                float t=i/10f,x=width*.54f*t,y=3.46f+.23f*t*t*t*t;
                Box(x,y,z,width*.056f,.21f,1.57f,tiles,Stone,.81f);
                for(int d=-1;d<=1;d+=2)
                    Tube(V(x,y,z+d*.78f),V(x,y+.43f,z),.09f,.082f,tiles,Stone,6);
                Box(x,y+.25f,z,width*.056f,.39f,1.31f,tiles,Stone,.24f);
                Box(x,y+.49f,z,width*.056f,.12f,.23f,tiles);
                Rosette(V(x,y,z-.797f),.078f,6,venue==1?0x588c7c:Granite,venue==1?Gold:Slate,Stone);
            }
        }

        void Lantern(Vector3 p) {
            practicals.Add(bearing*(p+Y*1.21f));
            Turn(p,.18f,.31f,.21f,Granite,Stone,6);
            Turn(p+Y*.18f,.77f,.114f,.084f,Granite,Stone,8);
            Turn(p+Y*.94f,.135f,.12f,.26f,Granite,Stone,6);
            Turn(p+Y*1.075f,.29f,.147f,.147f,0xffbd6d,Lamp,6);
            for(int i=0;i<6;i++)
                Turn(p+Y*1.06f+Radial(Circle*i/6)*.17f,.32f,.032f,.032f,Slate,Stone,4);
            Turn(p+Y*1.36f,.061f,.34f,.34f,Slate,Stone,6);
            Turn(p+Y*1.42f,.179f,.34f,.092f,Granite,Stone,6);
            Turn(p+Y*1.598f,.124f,.085f,.016f,Bronze,Metal,6);
        }

        void Dock(int i,float w,bool hall) {
            float h=hall ? 2.86f : R(1.13f,1.47f);
            Turn(V(0,-.03f,8.76f),h,.169f,.14f,Oak,Timber,10);
            Turn(V(0,h-.18f,8.76f),.096f,.16f,.157f,Iron,Metal,10);
            for(int j=0;j<10;j++){
                Vector3 ray=Radial(Circle*j/10);
                Inlay(V(0,h-.131f,8.76f)+ray*.159f,Vector3.Cross(Y,ray)*.021f,Y*.025f,ray*.012f,Bronze);
            }
            if (hall) {
                for(int j=0;j<6;j++)
                    Box(0,.08f+j*.184f,9.08f,w+.164f,.175f,.18f,j%2==0?Oak:Cedar,Timber);
                for(int side=-1;side<=1;side+=2)
                    Beam(V(0,1.49f,8.73f),V(side*1.1f,2.64f,8.73f),.15f,.166f,Cedar);
                Box(0,2.7f,8.76f,w,.24f,.32f,Oak,Timber);
                Box(0,2.87f,8.72f,w,.12f,.45f,Cedar,Timber);
                // Paired carved strands cross in alternating relief.
                for(int k=0;k<24;k++){
                    float phase=Circle*(k+.5f)/8;
                    for(int side=-1;side<=1;side+=2){
                        var p=V(((k+.5f)/24-.5f)*w,2.698f+side*.054f*Mathf.Sin(phase),8.599f);
                        var step=V(w/47,.022f*side*Mathf.Cos(phase),0);
                        Inlay(p,step,Y*.028f,-Z*(.02f+side*.009f*Mathf.Cos(phase)),side<0?Cedar:0xba8554,Timber);
                    }
                }
                Box(0,2.988f,8.71f,w,.133f,.48f,0xc7d1d9,Stone,.87f);
                Shield(V(-.77f,.73f,8.928f),.33f,0x315762);
                Shield(V(.77f,.73f,8.928f),.33f,Vermilion);
                if (i%3==0) Brazier(V(0,0,8.06f));
            } else {
                // Sagging hemp hawsers between the piles.
                for(int row=0;row<2;row++) {
                    Vector3 previous=Vector3.zero;
                    for(int j=0;j<=8;j++) {
                        float t=j/8f;
                        Vector3 q=Quaternion.AngleAxis(18*t,Y)*V(0,.56f+row*.44f-.235f*Mathf.Sin(Mathf.PI*t),8.74f);
                        if(j>0) Tube(previous,q,.033f,.033f,0xb29868,Timber,5);
                        previous=q;
                    }
                }
                for(int j=0;j<3;j++) Turn(V(0,.946f+.059f*j,8.76f),.054f,.19f,.19f,0xb29868,Timber,9);
                if(i%3==1) Brazier(V(.77f,0,8.23f));
                else Shield(V(0,.59f,8.57f),.37f,i%2==0 ? 0x6c211d : 0x2e5165);
                Crag(V(-.89f,-.085f,9.59f),R(.52f,.96f),R(.46f,1.16f),Slate);
            }
        }

        void Classical(int i) {
            if(venue==3 || venue==4) {
                // Front piers line up with the existing 18-degree vaulted bays.
                var pier=V(1.26f,0,7.99f);
                if(venue==3) {
                    if(i%2==0) Standard(pier,3.34f,.79f,0x9b231a);
                    else Brazier(pier-Z*.16f);
                } else {
                    Turn(pier,.27f,.241f,.189f,Marble);
                    Turn(pier+Y*.27f,1.49f,.165f,.138f,Marble);
                    Turn(pier+Y*1.76f,.18f,.143f,.25f,Marble);
                    Box(1.26f,2.006f,7.99f,.53f,.13f,.5f,Marble);
                    if(i%4==1) Standard(pier+Y*2.057f,1.68f,.84f,0x63253f);
                    else Shield(pier+Y*1.53f-Z*.173f,.26f,0x9e5428);
                }
                return;
            }
            if (venue==5) {
                Crag(V(-.27f,-.081f,9.36f),1.21f,R(.51f,1.57f),Granite);
                Crag(V(.63f,-.04f,8.54f),.63f,R(.34f,.79f),Slate);
                if(i%3==0) {
                    var p=V(-.71f,0,8.022f);
                    float h=R(.36f,2.82f);
                    Turn(p,.19f,.51f,.42f,Marble);
                    Turn(p+Y*.19f,h,.351f,.285f,Marble,Stone,16);
                    for(int k=0;k<14;k++) {
                        Vector3 ray=Radial(k*Circle/14);
                        Tube(p+ray*.343f+Y*.187f,p+ray*.28f+Y*(h+.2f),.041f,.033f,Marble,Stone,6);
                    }
                } else {
                    for (int j=0;j<3;j++) {
                        Vector3 baseAt=V(j*.121f-.41f,0,8.18f);
                        Vector3 point=baseAt+V((j-1)*.52f,R(1.55f,2.21f),.04f);
                        Tube(baseAt,point,.028f,.023f,Oak,Timber,6);
                        Turn(point,.23f,.064f,.002f,Bronze,Metal,5);
                    }
                    Shield(V(-.32f,.414f,7.986f),.42f,0x7c2f1d);
                }
                return;
            }

            // Lotus capitals in Egypt, slender blue-and-gilt columns in Persia.
            bool nile=venue==8;
            int rock=nile ? Sand : Marble;
            Wall(9.48f,3.01f,2,rock);
            var basePt=V(0,-.014f,8.87f);
            float r=nile ? .489f : .294f;
            Box(0,.097f,8.87f,r*2.76f,.25f,r*2.76f,rock);
            Turn(basePt+Y*.214f,.21f,r*1.28f,r,rock,Stone,16);
            Turn(basePt+Y*.42f,2.72f,r,r*.812f,rock,Stone,20);
            for(int j=0;j<5;j++) {
                int band=j%2==0 ? Gold : (nile ? Jade : Lapis);
                Turn(basePt+Y*(.431f+.067f*j),.065f,r*1.04f,r*1.04f,band,Metal,20);
                Turn(basePt+Y*(2.82f+.067f*j),.065f,r*.86f,r*.86f,band,Metal,20);
            }
            Turn(basePt+Y*3.145f,.51f,r*.85f,r*1.51f,nile ? Jade : Lapis,Stone,16);
            for(int j=0;j<14;j++) {
                Vector3 spoke=Radial(j*Circle/14);
                Tube(basePt+Y*3.163f+spoke*r*.843f,basePt+Y*3.66f+spoke*r*1.49f,.021f,.043f,Gold,Metal,6);
            }
            Turn(basePt+Y*3.645f,.105f,r*1.58f,r*1.58f,Gold,Metal,16);
            for(int k=0;k<20;k++){
                var ray=Radial(k*Circle/20);
                var width=Vector3.Cross(Y,ray)*(.136f*r);
                Inlay(basePt+Y*.921f+ray*(.969f*r),width,Y*.154f-ray*(.011f*r),ray*.024f,
                    k%2==0?Gold:nile?Jade:Lapis);
                Inlay(basePt+Y*2.635f+ray*(.851f*r),width*.79f,Y*.166f-ray*(.0115f*r),ray*.023f,
                    k%2==0?(nile?Jade:Lapis):Gold);
            }
            Box(0,3.806f,8.87f,r*3.35f,.158f,r*3.35f,rock);
            if(nile) {
                if(i%2==1) Brazier(V(1.29f,0,8.58f));
            } else {
                Box(0,4.04f,8.87f,2.81f,.32f,.61f,Lapis);
                Box(0,4.22f,8.87f,2.81f,.075f,.66f,Gold,Metal);
                if(i%2==0) Standard(V(1.219f,0,8.68f),3.23f,1.126f,0x73243e,Bronze);
            }
        }

        void Eastern(int i,float w) {
            if (venue==1) {
                for(int j=0;j<3;j++) {
                    float y=.21f+j*.29f;
                    Box(0,y,8.69f,w,.081f,.134f,Vermilion,Timber);
                    for(int k=-2;k<=2;k++)
                        Box(k*.48f,y-.133f,8.69f,.07f,.257f,.064f,Vermilion,Timber);
                }
                Box(0,.433f,8.59f,.171f,.955f,.17f,Vermilion,Timber);
                Turn(V(0,.91f,8.59f),.14f,.134f,.066f,Gold,Metal,8);
                for(int j=0;j<3;j++)for(int k=-2;k<=2;k++){
                    float depth=k==0?8.502f:8.621f;
                    Rosette(V(.48f*k,.21f+j*.29f,depth),.036f,4,Bronze,Gold);
                }
                if (i%4==0) Gate(9.82f,4.61f,Vermilion,Jade);
                if (i%2==1) Lantern(V(0,0,7.95f));
            } else if(venue==6) {
                Wall(8.94f,w,3,Granite);
                Box(0,.96f,8.94f,w,.228f,.49f,Marble);
                Box(0,1.116f,8.94f,w,.099f,.78f,Slate);
                for(int j=-6;j<=6;j++) {
                    float x=j*w/13;
                    Tube(V(x,1.12f,8.52f),V(x,1.26f,9.32f),.098f,.098f,Slate,Stone,8);
                    Rosette(V(x,1.12f,8.5f),.082f,5,Granite,Marble,Stone);
                }
                if(i%4==0) Gate(9.92f,4.65f,Oak,Slate);
                else Standard(V(0,0,8.49f),R(2.41f,2.99f),.651f,i%2==0?Vermilion:0x232d47);
            } else {
                if(i%5==0) Gate(9.39f,4.71f,Vermilion,Slate);
                else for(int j=0;j<6;j++) {
                    Vector3 p=V(R(-1.17f,1.17f),-.04f,R(8.72f,10.276f));
                    Vector3 rise=V(R(-.076f,.076f),R(.27f,.46f),0);
                    for(int k=0;k<10;k++) {
                        Tube(p,p+rise,.045f,.043f,0x748245,Timber,6,k==9);
                        Tube(p,p+Y*.036f,.057f,.052f,0x475130,Timber,6,false);
                        if(k>=5 && k%2==1) Grass(p,.35f,0x63723b);
                        p+=rise;
                    }
                }
                Crag(V(-.54f,-.06f,8.313f),.67f,R(.33f,.67f),Granite);
                if(i%2==0) Lantern(V(.47f,0,7.914f));
            }
        }

        void Fortification(int i,float w) {
            if (venue==10) {
                // Three courses of receding terraces, stair flights and shrines.
                for(int j=0;j<3;j++) {
                    Box(0,.152f+j*.38f,9.37f+j*.21f,w+.12f,.395f,2.29f-j*.42f,Granite,Stone,.972f);
                    Box(0,.312f+j*.38f,9.36f+j*.21f,w+.12f,.068f,2.33f-j*.42f,Jade);
                    for(int k=-4;k<=4;k++){
                        float y=.131f+j*.38f,depth=8.20f+j*.42f;
                        Inlay(V(k*w/9,y,depth),X*(w*.049f),Y*(k%2==0?.117f:.067f),-Z*.037f,
                            k%2==0?Sand:0x406a5c,Stone);
                    }
                }
                if(i%3==0) {
                    for(int j=0;j<7;j++)
                        Box(0,.055f+j*.157f,7.75f+j*.243f,1.32f,.16f,.376f,Sand);
                    for(int side=-1;side<=1;side+=2) {
                        float x=side*.81f;
                        Box(x,1.68f,9.59f,.43f,1.249f,.56f,Granite);
                        Box(x,1.67f,9.28f,.322f,.85f,.081f,Jade);
                    }
                    Box(0,2.361f,9.59f,2.39f,.369f,1.21f,Sand,Stone,.89f);
                    Box(0,2.538f,9.59f,2.342f,.138f,1.19f,Jade);
                } else if(i%3==1) Brazier(V(0,1.113f,9.82f));
                return;
            }
            bool north=venue==12;
            int colour=north ? 0x787c7d : 0x948474;
            Wall(8.82f,w,north?3:4,colour);
            float top=north ? .905f : 1.18f;
            for(int j=-1;j<=1;j++) {
                float x=j*w/3;
                Box(x,top+.22f,8.82f,.512f,.45f,.435f,colour);
                Box(x,top+.46f,8.82f,.54f,.091f,.467f,colour);
            }
            if(north && i%5==1) {
                Box(0,1.01f,10.17f,2.68f,2.1f,1.3f,Granite,Stone,.917f);
                for(int j=-2;j<=2;j++)
                    Box(j*.48f,1.69f,9.533f,.222f,.485f,.10f,Ash);
                Gate(10.04f,3.129f,Cedar,Slate);
            } else if(!north && i%4==0) {
                Turn(V(0,0,9.85f),2.46f,1.181f,.984f,colour,Stone,14);
                Turn(V(0,2.39f,9.85f),.231f,.99f,1.136f,colour,Stone,14);
                for(int j=0;j<12;j++) {
                    Vector3 n=Radial(j*Circle/12);
                    Block(V(0,2.81f,9.85f)+n*.939f,Vector3.Cross(Y,n)*.267f,Y*.41f,n*.32f,colour);
                }
                Standard(V(0,0,8.366f),2.59f,.954f,i%8==0?0x5c2e45:Lapis);
            } else if(i%3==1) Brazier(V(.46f,0,8.037f));
        }

        void Wilds(int i) {
            if (venue==0) {
                for(int j=0;j<7;j++) {
                    Vector3 p=V(R(-1.17f,1.17f),-.088f,R(8.44f,10.02f));
                    Turn(p,R(.457f,1.891f),.49f,.393f,Ash,Stone,6);
                }
                Crag(V(-.583f,-.09f,8.08f),.61f,R(.49f,.97f),Slate);
                if(i%3==0) Standard(V(-.64f,0,8.76f),3.07f,.81f,0x7b2215);
                if(i%2==0) Brazier(V(.58f,0,7.951f));
                return;
            }

            bool grassland=venue==13, heath=venue==14;
            int herbs=grassland ? 0xd5a553 : heath ? 0x73703e : 0x979253;
            for(int j=0;j<12;j++)
                Grass(V(R(-1.338f,1.338f),-.021f,R(8.056f,9.34f)),R(.28f,grassland ? .961f : .516f),herbs);
            for(int j=0;j<4;j++)
                Crag(V(R(-1.11f,1.11f),-.078f,R(8.01f,9.43f)),R(.22f,.794f),R(.26f,.741f),heath?Granite:0xa27650);

            if(heath) {
                float top=R(.31f,.673f);
                Crag(V(.31f,-.083f,8.87f),.84f,top+.128f,Slate);
                for(int j=0;j<6;j++) {
                    Crag(V(.31f,top-.177f,8.87f),.643f-j*.078f,.391f-j*.027f,Granite);
                    top+=.214f-j*.023f;
                }
                for(int j=0;j<4;j++) Grass(V(-.52f,-.023f,7.932f+j*.146f),R(.38f,.61f),0x925478);
            } else if(grassland && i%5==1) {
                // Broad, wind-shaped umbrella thorn silhouettes.
                var fork=V(.29f,1.99f,9.451f);
                Tube(V(-.11f,-.023f,9.781f),fork,.234f,.133f,Oak,Timber,8);
                for(int b=0;b<8;b++) {
                    Vector3 branch=Radial(Circle*b/8);
                    branch.z*=.41f;
                    Vector3 elbow=fork+branch*.829f+Y*R(.21f,.72f);
                    Vector3 crown=elbow+branch*.91f+Y*R(.34f,.96f);
                    Tube(fork,elbow,.092f,.061f,Oak,Timber,6);
                    Tube(elbow,crown,.061f,.028f,Oak,Timber,6);
                    Crag(crown-Y*.063f,R(.79f,1.35f),R(.362f,.731f),0x666b32);
                }
            } else if(venue==9) {
                if(i%4==1) {
                    var p=V(0,-.016f,9.92f);
                    Turn(p,1.461f,1.76f,1.744f,0xd3c4a6,Stone,24);
                    Turn(p+Y*1.441f,.748f,1.82f,.48f,0xc7b792,Stone,24);
                    Turn(p+Y*2.18f,.103f,.501f,.479f,Vermilion,Timber);
                    for(int j=0;j<3;j++) Turn(p+Y*(.142f+.593f*j),.083f,1.772f,1.772f,Lapis,Timber,24);
                    Box(0,.694f,8.141f,.876f,1.45f,.168f,Vermilion,Timber);
                    Box(0,.638f,8.043f,.712f,1.314f,.09f,Ash,Timber);
                } else if (i%4==2) Standard(V(.17f,0,8.71f),2.749f,.751f,0x385c76);
            }
        }

        void Observatory(int i) {
            var p=V(0,0,8.86f);
            Turn(p,.333f,.67f,.511f,Slate,Stone,8);
            Turn(p+Y*.333f,.139f,.54f,.52f,Bronze,Metal,8);
            if(i%2==0) {
                Turn(p+Y*.461f,1.897f,.42f,.242f,0x32405a,Stone,6);
                Turn(p+Y*2.35f,.679f,.247f,.008f,Gold,Metal,6);
                Turn(p+Y*2.294f,.072f,.296f,.297f,0x63e1df,Glass,6);
                return;
            }
            var centre=p+Y*1.444f;
            Turn(p+Y*.461f,.411f,.24f,.071f,Bronze,Metal,8);
            Tube(centre-Y*.68f,centre+Y*.68f,.029f,.029f,Bronze,Metal,8);
            for(int j=0;j<3;j++) {
                Quaternion q=Quaternion.Euler(j*26,i*23+j*41,0);
                float r=.968f-.169f*j;
                for(int k=0;k<32;k++) {
                    Vector3 n=q*Quaternion.AngleAxis(k*11.25f,Z)*Y;
                    Vector3 t=q*Quaternion.AngleAxis(k*11.25f,Z)*X;
                    Block(centre+n*r,t*(r*.207f),n*.052f,q*Z*.084f,j==1?Bronze:Gold,Metal);
                    Inlay(centre+n*r+q*Z*.0425f,t*(r*.071f),n*.022f,q*Z*.011f,
                        k%4==0?0x438b90:0x493e35,k%4==0?Glass:Metal);
                    if(j==0 && k%2==0) Block(centre+n*(r-.081f),t*.028f,n*.143f,q*Z*.041f,Gold,Metal);
                }
            }
            Turn(centre-Y*.488f,.488f,.003f,.192f,0x4499a3,Glass,6);
            Turn(centre,.488f,.192f,.003f,0x78dbc9,Glass,6);
        }

        // Match the 26 m plane. Rasterize low structural edges once after
        // placement, including vertical posts crossing the floor. Skip
        // flags, foliage and flames so their motion cannot leave a stain.
        const int floorSize=384;
        const float floorScale=floorSize/26f;
        internal Color32[] FloorSamples(){
            const int n=floorSize;
            var distance=new float[n*n];
            Array.Fill(distance,100f);
            void Trace(Vector3 a,Vector3 b){
                if(a.y>b.y)(a,b)=(b,a);
                if(a.y>.105f||b.y<-.13f)return;
                float dy=b.y-a.y;
                if(dy>.00001f){
                    var ray=(b-a)/dy;
                    if(b.y>.105f)b-=ray*(b.y-.105f);
                    if(a.y<-.13f)a+=ray*(-.13f-a.y);
                }
                float x=(a.x+13)*floorScale,z=(a.z+13)*floorScale;
                float dx=(b.x-a.x)*floorScale,dz=(b.z-a.z)*floorScale;
                int steps=Mathf.Max(1,Mathf.CeilToInt(Mathf.Max(Mathf.Abs(dx),Mathf.Abs(dz))));
                float gap=Mathf.Max(0,a.y+.012f)*floorScale*1.48f;
                for(int i=0;i<=steps;i++){
                    int u=Mathf.FloorToInt(x+dx*i/steps),v=Mathf.FloorToInt(z+dz*i/steps);
                    if((uint)u>=n||(uint)v>=n)continue;
                    int slot=u+n*v;
                    distance[slot]=Mathf.Min(distance[slot],gap);
                }
            }
            for(int k=0;k<indices.Count;k+=3){
                int a=indices[k],b=indices[k+1],c=indices[k+2];
                if(data[a].x>Metal)continue;
                Trace(points[a],points[b]);Trace(points[b],points[c]);Trace(points[c],points[a]);
            }
            // Two sweeps of a chamfer distance transform give a tight
            // contact shadow and a wider penumbra at a fixed cost.
            for(int pass=0;pass<2;pass++){
                int step=pass==0?1:-1;
                for(int y=1;y<n-1;y++)for(int x=1;x<n-1;x++){
                    int slot=pass==0?y*n+x:n*n-1-y*n-x;
                    int previous=slot-step*n;
                    float axis=1+Mathf.Min(distance[slot-step],distance[previous]);
                    float diag=1.414214f+Mathf.Min(distance[previous-1],distance[previous+1]);
                    distance[slot]=Mathf.Min(distance[slot],Mathf.Min(axis,diag));
                }
            }
            var pixels=new Color32[n*n];
            for(int i=0;i<pixels.Length;i++){
                float d=distance[i]/floorScale;
                if(d>.83f)continue;
                float tight=Mathf.Max(0,1-d/.215f),wide=Mathf.Max(0,1-d/.83f);
                pixels[i].r=(byte)(255*(.60f*tight*tight+.40f*wide*wide));
            }
            // Bake irradiance and the nearest lamp's phase into G, B, A.
            // Store phase multiplied by intensity for stable mip filtering.
            foreach(var lamp in practicals){
                float h=lamp.y+.012f;
                if(h<=0)continue;
                float phase=21*lamp.x;
                float a=.5f+.5f*Mathf.Cos(phase),b=.5f+.5f*Mathf.Sin(phase);
                float sx=(lamp.x+13)*floorScale-.5f,sz=(lamp.z+13)*floorScale-.5f;
                int minX=Mathf.Max(0,Mathf.FloorToInt(sx-3*floorScale));
                int maxX=Mathf.Min(n-1,Mathf.CeilToInt(sx+3*floorScale));
                int minZ=Mathf.Max(0,Mathf.FloorToInt(sz-3*floorScale));
                int maxZ=Mathf.Min(n-1,Mathf.CeilToInt(sz+3*floorScale));
                for(int z=minZ;z<=maxZ;z++)for(int x=minX;x<=maxX;x++){
                    float u=(x-sx)/floorScale,v=(z-sz)/floorScale,r2=u*u+v*v;
                    if(r2>=9)continue;
                    float d2=h*h+r2,fade=1-r2/9;
                    float light=1.75f*h*fade*fade/((.15f+d2)*Mathf.Sqrt(d2));
                    byte value=(byte)(255*Mathf.Clamp01(light));
                    ref var sample=ref pixels[x+z*n];
                    if(value<=sample.g)continue;
                    sample.g=value;sample.b=(byte)(value*a);sample.a=(byte)(value*b);
                }
            }
            return pixels;
        }
        internal Texture2D FloorMap(){
            var map=new Texture2D(floorSize,floorSize,TextureFormat.RGBA32,true,true){
                name="Set contacts and lanterns",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear
            };
            map.SetPixels32(FloorSamples());
            map.Apply(true,true);
            return map;
        }

        // A second pass keeps the primary architecture's seeded sequence
        // intact. Put physical relief in front of the existing stage wall.
        void Forecourt(int bay){
            float x=(bay%2==0?1:-1)*.86f;
            int trim=finishes[venue].dye;
            if(venue==0||venue==9||venue==13||venue==14){
                int herb=venue==0?0x605144:venue==14?0x59704b:0x98814a;
                for(int k=0;k<4;k++){
                    var foot=V(x+R(-.31f,.31f),-.024f,R(7.31f,7.81f));
                    Crag(foot,R(.074f,.18f),R(.08f,.24f),venue==0?Ash:Slate);
                    for(int j=0;j<5;j++){
                        var ray=Radial(Circle*j/5);
                        Foliage(foot+ray*.091f,Y*R(.12f,.39f)+ray*.17f,Vector3.Cross(Y,ray)*.032f,herb);
                    }
                }
            }else if(venue==2||venue==7){
                var post=V(x,0,7.95f);
                Turn(post,.61f,.112f,.096f,Oak,Timber,10);
                for(int j=0;j<3;j++)Turn(post+Y*(.37f+j*.048f),.042f,.118f,.117f,Sand,Reed,10);
                Turn(post+Y*.60f,.039f,.105f,.095f,Iron,Metal,10);
            }else{
                bool wood=venue==1||venue==6||venue==16;
                int dye=wood?Vermilion:venue==10?Granite:venue==17?Slate:Marble;
                int kind=wood?Timber:Stone;
                Box(x,.08f,7.82f,.78f,.19f,.48f,dye,kind,.91f);
                Box(x,.226f,7.82f,.64f,.15f,.39f,dye,kind);
                Box(x,.323f,7.82f,.71f,.052f,.44f,trim,Metal);
                Rosette(V(x,.222f,7.618f),.065f,venue==15?8:6,trim,Bronze);
                if((bay&3)==0){
                    Turn(V(x,.35f,7.82f),.31f,.112f,.155f,dye,kind,8);
                    Turn(V(x,.66f,7.82f),.052f,.17f,.13f,trim,Metal,8);
                }
            }
        }
        // A second depth plane beyond the play boundary gives parallax
        // on a pan. Build it last to preserve all seeded foreground details.
        void Horizon(int bay){
            float z=R(11.5f,12.45f);
            int trim=finishes[venue].dye;
            if(venue==0||venue==14||venue==13||venue==9){
                int rock=venue==0?Ash:venue==14?Granite:0xa27851;
                for(int n=-1;n<=1;n++){
                    float h=R(.65f,venue==0?3.9f:1.84f);
                    var baseRock=V(n*1.24f,-.12f,z+R(-.38f,.38f));
                    Crag(baseRock,R(.82f,1.55f),h,rock);
                    if(venue==0||venue==14)
                        Crag(baseRock+Y*(h*.55f)+X*.17f,.57f,h*.78f,Slate);
                    else for(int j=0;j<3;j++)Grass(baseRock+V(j*.25f,0,-.98f),R(.52f,1.11f),trim);
                }
                return;
            }
            if(venue==2||venue==7){
                if(venue==7){
                    // A timber roof truss, viewed through the inner supports.
                    for(int sign=-1;sign<=1;sign+=2)
                        Beam(V(sign*2,2.56f,z),V(0,4.31f,z),.19f,.23f,Oak);
                    Box(0,2.63f,z,4.1f,.18f,.24f,Cedar,Timber);
                    Box(0,3.45f,z,.14f,1.69f,.18f,Oak,Timber);
                }else if(bay%3==1){
                    float h=R(3.67f,5.2f);
                    Turn(V(0,-.11f,z),h,.088f,.044f,Oak,Timber,8);
                    Box(0,h-.46f,z,3.42f,.093f,.104f,Oak,Timber);
                    for(int j=-1;j<=1;j+=2)
                        Tube(V(0,h-.28f,z),V(1.93f*j,0,z-.48f),.019f,.021f,Sand,Reed,5);
                    for(int j=0;j<9;j++){
                        float x=(j-4)*.341f;
                        Box(x,h-1.55f,z-.134f+.047f*x*x,.344f,2.09f,.051f,j%2==0?0x742f2b:0xbca37a,Silk);
                    }
                }
                return;
            }
            if(venue==1||venue==6||venue==16){
                if(bay%4!=2)return;
                int roof=venue==6?0x202c36:venue==1?0x1b3542:0x4c3d36;
                // The gap below each eave carries brackets and a screened
                // gallery. Keep the high corner tips distinct from the rail.
                for(int tier=0;tier<3;tier++){
                    float y=1.56f*tier,w=3.21f-tier*.53f;
                    int frame=venue==6?0x302724:0x5b271d;
                    Box(0,y+.59f,z,w,1.23f,1.99f,venue==6?Marble:0x492823,Timber);
                    Box(0,y+.23f,z-1.05f,w+.25f,.125f,.31f,frame,Timber);
                    Box(0,y+1.06f,z-1.02f,w+.28f,.125f,.26f,trim,Metal);
                    for(int j=-2;j<=2;j++){
                        float x=j*w*.18f;
                        bool lit=(j+2*tier+bay)%3!=0;
                        Box(x,y+.68f,z-1.01f,w*.139f,.61f,.071f,lit?0xffb45f:0x18202e,lit?Lamp:Timber);
                        Box(x,y+.68f,z-1.06f,.032f,.65f,.045f,frame,Timber);
                        Box(x,y+.74f,z-1.06f,w*.15f,.036f,.044f,frame,Timber);
                        Box(x,y+1.15f,z-1.12f,.137f,.22f,.45f,frame,Timber);
                    }
                    for(int j=-3;j<=3;j++){
                        float x=j*w*.165f;
                        Box(x,y+.64f,z-1.23f,.049f,.91f,.052f,frame,Timber);
                    }
                    Box(0,y+.51f,z-1.23f,w+.13f,.058f,.078f,frame,Timber);
                    Box(0,y+1.39f,z,w+1.27f,.38f,3.06f,roof,Stone,.60f);
                    for(int j=-11;j<=11;j++){
                        float u=j/11f,x=u*(w*.5f+.69f);
                        float lift=.245f*u*u*u*u;
                        var tip=V(x,y+1.19f+lift,z-1.59f);
                        Tube(tip,V(.60f*x,y+1.61f,z-.91f),.045f,.038f,j%3==0?0x475765:roof,Stone,5);
                        if(j>-11){
                            float v=(j-1)/11f;
                            var eave=V(v*(w*.5f+.69f),y+1.19f+.245f*v*v*v*v,z-1.59f);
                            Beam(eave,tip,.088f,.13f,roof,Stone);
                            Beam(eave-Y*.054f,tip-Y*.054f,.026f,.125f,trim,Metal);
                        }
                    }
                }
                Turn(V(0,4.68f,z),.91f,.112f,.014f,trim,Metal,8);
                return;
            }
            if(venue==10||venue==11||venue==12){
                if(bay%4!=0)return;
                int stone=venue==10?0x866149:Granite;
                int levels=venue==10?6:2;
                for(int i=0;i<levels;i++){
                    float size=venue==10?6.2f-i*.74f:2.75f-i*.22f;
                    float rise=4.2f/levels;
                    Box(0,(i+.5f)*rise,z,size,rise,2.53f,stone,Stone,.93f);
                }
                Box(0,4.29f,z,2.98f,.24f,2.81f,trim);
                for(int n=-2;n<=2;n++)Box(n*.61f,4.6f,z-1.18f,.37f,.44f,.41f,stone);
                return;
            }
            int dye=venue==17?0x26334e:venue==8?Sand:venue==15?0x92644d:Marble;
            float height=venue==5?2.75f:venue==8?4.7f:3.91f;
            for(int sign=-1;sign<=1;sign+=2){
                var foot=V(sign*1.29f,0,12.04f);
                Turn(foot,height,.218f,.161f,dye,Stone,10);
                Turn(foot+Y*(height-.31f),.23f,.178f,.324f,trim,Metal,10);
            }
            Box(0,height,12.04f,3.91f,.28f,.68f,dye);
            if(venue==3||venue==4||venue==17){
                for(int j=0;j<12;j++){
                    float angle=(j+.5f)*Mathf.PI/12;
                    var n=V(Mathf.Cos(angle),Mathf.Sin(angle),0);
                    Block(V(0,height+.14f,12.04f)+n*1.45f,Vector3.Cross(Z,n)*.36f,n*.28f,Z*.53f,j==6?trim:dye);
                }
            }else if(bay%2==0){
                for(int sign=-1;sign<=1;sign+=2)
                    Beam(V(sign*1.91f,height+.14f,12.04f),V(0,height+.95f,12.04f),.212f,.49f,trim,Stone);
            }
        }
        // Complete the ring after the seeded skyline. All fittings share
        // the existing atlas, light lookup and draw submission.
        void FinishBay(int bay){
            float x=(bay%2==0?1:-1)*.86f;
            int metal=finishes[venue].dye;
            if(venue==0||venue==9||venue==13||venue==14){
                // Low, windswept seed heads on the open boundary.
                int stem=venue==0?Ash:venue==14?0x627445:0x947239;
                for(int j=0;j<5;j++){
                    var root=V(-x+R(-.16f,.16f),-.012f,R(7.33f,7.72f));
                    var tip=root+V(R(.06f,.20f),R(.18f,.51f),R(-.12f,.12f));
                    Tube(root,tip,.009f,.004f,stem,Reed,4,false);
                    Tube(tip,tip+V(.046f,.087f,0),.021f,.005f,metal,Reed,5);
                    Foliage(root,V(-.09f,.17f,.035f),Z*.038f,stem);
                }
            }else if(venue==2||venue==7){
                // A sagging mooring line connects the two actual post centres.
                var start=V(x,.44f,7.95f);
                var end=Quaternion.AngleAxis(18,Y)*V(-x,.44f,7.95f);
                var prev=start;
                for(int j=1;j<=9;j++){
                    float f=j/9f;
                    var point=Vector3.Lerp(start,end,f)-Y*(f*(1-f)*.67f);
                    Tube(prev,point,.022f,.022f,0xa57c50,Reed,6,false);
                    prev=point;
                }
            }else if((bay&3)==0){
                var basePoint=V(x,.685f,7.82f);
                if(venue==1||venue==6||venue==16){
                    // Framed votive lantern, vented cap and finial.
                    Turn(basePoint,.074f,.156f,.109f,Iron,Metal,8);
                    Box(x,.887f,7.82f,.173f,.255f,.173f,0xd49a53,Reed);
                    for(int a=-1;a<=1;a+=2)for(int b=-1;b<=1;b+=2)
                        Turn(basePoint+V(.091f*a,.062f,.091f*b),.28f,.014f,.014f,Oak,Timber,4);
                    Turn(basePoint+Y*.327f,.105f,.209f,.057f,Slate,Stone,8);
                    Turn(basePoint+Y*.432f,.088f,.045f,.009f,metal,Metal,8);
                }else{
                    // Turned urn with distinct foot, shoulder, mouth and lip.
                    Turn(basePoint,.079f,.108f,.064f,metal,Metal,10);
                    Turn(basePoint+Y*.079f,.17f,.064f,.157f,Granite,Stone,12);
                    Turn(basePoint+Y*.249f,.084f,.157f,.089f,Granite,Stone,12);
                    Turn(basePoint+Y*.333f,.032f,.091f,.113f,metal,Metal,12);
                    Turn(basePoint+Y*.365f,.004f,.089f,.089f,Ash,Stone,12);
                }
            }
        }
        public Mesh Build() {
            const int count=20;
            for(int i=0;i<count;i++) {
                bearing=Quaternion.AngleAxis(i*360f/count,Y);
                float span=2*8.85f*Mathf.Tan(Mathf.PI/count);
                switch(venue) {
                    case 0: case 9: case 13: case 14: Wilds(i); break;
                    case 1: case 6: case 16: Eastern(i,span); break;
                    case 2: case 7: Dock(i,span,venue==7); break;
                    case 3: case 4: case 5: case 8: case 15: Classical(i); break;
                    case 10: case 11: case 12: Fortification(i,span); break;
                    case 17: Observatory(i); break;
                    default: throw new ArgumentOutOfRangeException(nameof(venue));
                }
            }
            int original=indices.Count;
            for(int i=0;i<count;i++){
                bearing=Quaternion.AngleAxis(i*360f/count,Y);
                Forecourt(i);
            }
            int inner=indices.Count;
            for(int i=0;i<count;i++){
                bearing=Quaternion.AngleAxis((i+.5f)*360f/count,Y);
                Horizon(i);
            }
            if(indices.Count<=inner)throw new InvalidOperationException("Missing skyline");
            int skyline=indices.Count;
            for(int i=0;i<count;i++){
                bearing=Quaternion.AngleAxis(i*360f/count,Y);
                FinishBay(i);
            }
            Debug.Log("SET_FITTINGS venue="+venue+" triangles="+((indices.Count-skyline)/3));
            Debug.Log("SET_RELIEF venue="+venue+" skyline_triangles="+((skyline-inner)/3)+" extra_triangles="+((indices.Count-original)/3));
            var mesh=new Mesh {
                name="Physical set - "+ArenaHud.Stages[venue],
                indexFormat=points.Count>65535 ? IndexFormat.UInt32 : IndexFormat.UInt16
            };
            mesh.SetVertices(points);
            mesh.SetUVs(0,data);
            mesh.SetColors(tint);
            mesh.SetTriangles(indices,0);
            mesh.RecalculateNormals();
            // Static geometry makes light selection a one-off operation. Keep
            // the vector to the nearest flame for animated per-pixel falloff.
            var sources=new List<Vector3>(points.Count);
            foreach(var point in points) {
                float best=1000;
                Vector3 selected=Vector3.down*64f;
                foreach(var source in practicals) {
                    float distance=(source-point).sqrMagnitude;
                    if(distance<best){best=distance;selected=source;}
                }
                sources.Add(selected);
            }
            mesh.SetUVs(1,sources);
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
