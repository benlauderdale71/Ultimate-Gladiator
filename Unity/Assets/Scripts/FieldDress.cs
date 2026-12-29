using System;
using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;
namespace Gladiators {
    [Serializable] internal sealed class Pattern {
        public string name,cloth,plate,sash;
        public int fiber,cut,waist,top,panels,radius,cross,main,off,turn,lean,look,salute;
        public float period;
        [Serializable] sealed class Catalog {public Pattern[] kits;}
        static Pattern[] book;
        public static Pattern Load(int id){
            if(book==null)book=JsonUtility.FromJson<Catalog>(Resources.Load<TextAsset>("Patterns").text).kits;
            if(book.Length!=20||book[id].panels<1||book[id].period<=0)throw new System.IO.InvalidDataException("Cut "+id);
            return book[id];
        }
        public Pattern ForFighter(Fighter f){
            if(f.id<20)return this;
            var kit=(Pattern)MemberwiseClone();
            kit.cloth=f.cloth;kit.sash=f.sash;
            if(f.unarmed){
                kit.main=-3;kit.off=7;kit.lean=4;kit.cut=9;kit.fiber=0;kit.top=1340;
                if(f.number==51||f.number==57||f.number==50||f.number==58||f.number==60){
                    kit.cut=8;kit.top=1020;kit.panels=9;
                }
            }
            if(f.number>=61&&f.number<=70){kit.cut=6;kit.fiber=1;kit.top=1360;}
            kit.period=f.guardPose[0];
            kit.lean+=f.trait=="rush"?3:f.trait=="exit"?-2:0;
            kit.main+=f.trait=="parry"?4:f.trait=="brace"?-3:0;
            kit.off+=f.trait=="wall"?5:0;
            return kit;
        }
        public static Color Dye(string hex){
            if(!ColorUtility.TryParseHtmlString("#"+hex,out Color c))throw new FormatException(hex);
            return c.linear;
        }
    }
    internal sealed partial class FighterView {
        static Texture2DArray bolt,detailRoll;
        // Reuse a single mip chain for the chiton, cape, shield and spear.
        internal static Texture2DArray DetailRoll(){
            if(detailRoll)return detailRoll;
            var pack=Resources.Load<TextAsset>("Chasing");
            var data=pack.bytes;
            const int pitch=2048*2048*4;
            if(data.Length!=pitch*4)throw new System.IO.InvalidDataException("Detail maps");
            detailRoll=new Texture2DArray(2048,2048,4,TextureFormat.RGBA32,true,true);
            detailRoll.wrapMode=TextureWrapMode.Repeat;detailRoll.anisoLevel=8;
            detailRoll.filterMode=FilterMode.Trilinear;
            for(int i=0;i<4;i++)detailRoll.SetPixelData(data,0,i,i*pitch);
            detailRoll.Apply(true,true);Resources.UnloadAsset(pack);
            return detailRoll;
        }
        void BindLoom(Material material){
            if(!bolt){
                var pack=Resources.Load<TextAsset>("Loom");
                byte[] data=pack.bytes;
                int size=1024*1024*4;
                if(data.Length!=size*6)throw new System.IO.InvalidDataException("Loom layers");
                bolt=new Texture2DArray(1024,1024,6,TextureFormat.RGBA32,true,true);
                bolt.filterMode=FilterMode.Trilinear;bolt.wrapMode=TextureWrapMode.Repeat;bolt.anisoLevel=4;
                for(int l=0;l<6;l++)bolt.SetPixelData(data,0,l,l*size);
                bolt.Apply(true,true);Resources.UnloadAsset(pack);
            }
            material.SetTexture("_Loom",bolt);
            if(material.HasProperty("_Chasing"))material.SetTexture("_Chasing",DetailRoll());
            if(material==skin)material.SetFloat("_RosterNumber",fighter.number);
            material.SetVector("_Yarn",Pattern.Dye(cut.cloth));
            material.SetVector("_Facing",Pattern.Dye(cut.sash));
            material.SetFloat("_ClothKind",cut.fiber);
        }
        // A closed chart from the hips to the clavicles. The fit is computed
        // once on the dressed bind mesh. All seams share the same moving chart.
        const int AroundBody=48,Levels=17,Cells=AroundBody*Levels;
        const float Lower=.726f,Interval=.044f;
        struct SkinPin {public int index;public float weight;}
        struct PatternPoint {public int i,j;public float u,v,height,loose;}
        struct PanelEdge {
            internal int a,b;
            internal float length,pull,minimum,maximum;
        }
        PanelEdge[] panelEdges;
        void SeatLayers(){
            // Plates stay close to their cut length in both compression and
            // tension. Hanging tabs can buckle but may not elongate. The
            // lining and collar have their own meshes and remain untouched.
            if(panelEdges==null||panelEdges.Length==0)return;
            for(int pass=0;pass<4;pass++){
                bool moved=false;
                for(int i=0;i<panelEdges.Length;i++){
                    ref readonly var edge=ref panelEdges[(pass&1)==0?i:panelEdges.Length-1-i];
                    ref var a=ref clothVertices[edge.a];ref var b=ref clothVertices[edge.b];
                    var d=b-a;
                    float q=d.sqrMagnitude;
                    if(q<1e-10f||q>=edge.minimum&&q<=edge.maximum)continue;
                    float length=Mathf.Sqrt(q);
                    d*=Mathf.Clamp((length-edge.length)*.64f,-.002f,.002f)/length;
                    a+=d*edge.pull;b-=d*(1-edge.pull);
                    moved=true;
                }
                if(!moved)break;
            }
        }
        SkinPin[] clothPins;
        Vector3[] grid,smoothed,outward,clothVertices;
        PatternPoint[] pieces;
        Mesh suit;
        Material finish;
        MeshRenderer clothing;
        internal int TailoredCount=>pieces?.Length??0;
        static int NextPin(int index)=>index%AroundBody==AroundBody-1?index-AroundBody+1:index+1;
        static int PrevPin(int index)=>index%AroundBody==0?index+AroundBody-1:index-1;
        void FitPatternGrid(){
            clothPins=new SkinPin[Cells*6];
            grid=new Vector3[Cells];smoothed=new Vector3[Cells];outward=new Vector3[Cells];
            float radius=cut.radius*.001f;
            var candidates=new List<int>();
            float[] best=new float[6];
            for(int level=0;level<Levels;level++){
                float y=Lower+level*Interval;
                candidates.Clear();
                float rx=radius*(1+Mathf.Clamp01((1-y)*4)*.20f+.07f*Ramp(1.13f,1.31f,y));
                float rz=rx*(fighter.Rig==3?.97f:.84f);
                for(int i=0;i<rest.Length;i++){
                    var p=dressed[i];
                    if(Mathf.Abs(p.y-y)>.082f||Mathf.Abs(p.x)>rx+.037f||Mathf.Abs(p.z)>rz+.076f)continue;
                    candidates.Add(i);
                }
                if(candidates.Count<6)throw new System.IO.InvalidDataException("Missing tailoring pins "+fighter.Rig);
                for(int a=0;a<AroundBody;a++){
                    float theta=2*Mathf.PI*a/AroundBody;
                    var target=new Vector3(Mathf.Sin(theta)*rx,y,-Mathf.Cos(theta)*rz);
                    int baseIndex=(level*AroundBody+a)*6;
                    for(int k=0;k<6;k++)best[k]=float.MaxValue;
                    foreach(int i in candidates){
                        var d=dressed[i]-target;
                        float penalty=d.sqrMagnitude+1.7f*d.y*d.y;
                        if(penalty>=best[5])continue;
                        int slot=5;
                        while(slot>0&&best[slot-1]>penalty){
                            best[slot]=best[slot-1];clothPins[baseIndex+slot]=clothPins[baseIndex+slot-1];slot--;
                        }
                        best[slot]=penalty;clothPins[baseIndex+slot].index=i;
                    }
                    float sum=0;
                    for(int k=0;k<6;k++)sum+=clothPins[baseIndex+k].weight=1/(.00038f+best[k]);
                    for(int k=0;k<6;k++)clothPins[baseIndex+k].weight/=sum;
                }
            }
        }
        // Keep the scan as a deformation cage. Only render the outer garment
        // over covered areas. Leave the shoulders, side gussets and openings
        // intact, even when a triangle straddles the edge of the lining.
        int[] baseIndex,detailIndex,cutIndex,detailCut;
        bool cutApplied,armCutApplied;
        int[] sleevedBase,sleevedDetail;
        int insideBoot,insideCuff;
        internal int BootFaces=>insideBoot;
        internal int SleeveFaces=>insideCuff;
        internal int CoveredFaces=>(detailIndex.Length-(armCutApplied?sleevedDetail:detailCut).Length)/3;
        internal int DrawnBodyFaces=>cutApplied?DrawFaces-CoveredFaces:DrawFaces;
        void CutLining(float belt,float height){
            var inside=new bool[rest.Length+splits.Length];
            for(int i=0;i<rest.Length;i++){
                var p=dressed[i];
                float radius=cut.radius*.001f;
                float angle=Mathf.Atan2(p.x,-p.z);
                float fromBelt=p.y-belt-.012f*cut.cross*Mathf.Sin(angle);
                bool band=Mathf.Abs(fromBelt)<.019f;
                // Under the belt, a contiguous folded skirt now backs the
                // gaps between hanging plates. Preserve the outside silhouette.
                bool skirt=DropLength>0&&p.y>belt-DropLength+.030f&&p.y<belt+.008f&&
                    Mathf.Abs(p.x)<radius+.012f&&Mathf.Abs(p.z)<radius+.011f;
                bool chest=height>0&&p.y>belt+.011f&&p.y<height-.032f;
                inside[i]=(chest||band||skirt)&&Mathf.Abs(p.x)<radius+.027f&&
                    Mathf.Abs(p.z)<radius+.045f;
            }
            for(int i=0;i<splits.Length;i++)
                inside[rest.Length+i]=inside[splits[i].a]&&inside[splits[i].b];
            int[] Keep(int[] indices){
                var outer=new List<int>(indices.Length);
                for(int j=0;j<indices.Length;j+=3){
                    int a=indices[j],b=indices[j+1],c=indices[j+2];
                    if(inside[a]&&inside[b]&&inside[c])continue;
                    outer.Add(a);outer.Add(b);outer.Add(c);
                }
                return outer.ToArray();
            }
            baseIndex=mesh.triangles;detailIndex=refined.triangles;
            if(sashVertices!=null){
                bool IsTrim(int i)=>i<sashVertices.Length?sashVertices[i]:sashVertices[splits[i-sashVertices.Length].a];
                int[] Bare(int[] faces){
                    var kept=new System.Collections.Generic.List<int>(faces.Length);
                    for(int i=0;i<faces.Length;i+=3){
                        if(IsTrim(faces[i])&&IsTrim(faces[i+1])&&IsTrim(faces[i+2]))continue;
                        kept.Add(faces[i]);kept.Add(faces[i+1]);kept.Add(faces[i+2]);
                    }
                    return kept.ToArray();
                }
                hiddenBase=Bare(baseIndex);hiddenDetail=Bare(detailIndex);
                sashVertices=null;
            }
            cutIndex=Keep(baseIndex);detailCut=Keep(detailIndex);
        }
        // Keep the shorts/leggings behind the split, flaring hem. The top
        // section wraps completely even when the tassets swing outward.
        float DropLength{
            get{
                switch(cut.cut){
                    case 1:return .315f;
                    case 2: case 7: case 10: case 14:return .135f;
                    case 5: case 6: case 9: case 13: case 15: case 17:return .159f;
                    case 8: case 11: case 12: case 16:return .103f;
                    default:return 0;
                }
            }
        }
        void Dress(){
            FitPatternGrid();
            var layout=new List<PatternPoint>();
            var joints=new List<PanelEdge>();
            // The cut is always taken from the dressed bind pose, even
            // when the first frame seen by a camera is a lunge.
            for(int i=0;i<Cells;i++){
                Vector3 p=Vector3.zero;
                for(int j=0;j<6;j++){var pin=clothPins[6*i+j];p+=dressed[pin.index]*pin.weight;}
                grid[i]=p;
            }
            EaseChart();
            Vector3 SamplePattern(int n){
                var p=layout[n];
                return Vector3.LerpUnclamped(Vector3.LerpUnclamped(grid[p.i],grid[p.j],p.u),
                    Vector3.LerpUnclamped(grid[p.i+AroundBody],grid[p.j+AroundBody],p.u),p.v);
            }
            void Stitch(int a,int b,bool rigid){
                float wa=rigid?1:layout[a].loose,wb=rigid?1:layout[b].loose;
                if(wa+wb<.01f)return;
                float height=layout[a].height-layout[b].height;
                float sq=(SamplePattern(a)-SamplePattern(b)).sqrMagnitude+height*height;
                if(sq<.000009f||sq>.0064f)return;
                joints.Add(new PanelEdge{a=a,b=b,pull=wa/(wa+wb),length=Mathf.Sqrt(sq),
                    minimum=rigid?sq*.88f:0,maximum=rigid?sq*1.14f:sq*1.21f});
            }
            var stitch=new List<int>();var uv=new List<Vector2>();var panel=new List<Vector4>();
            var dyes=new List<Color>();
            float belt=cut.waist*.001f,top=cut.top*.001f;
            int design=cut.cut,count=cut.panels;
            // Chart angle is measured in revolutions from the sternum.
            // Each piece has its own perimeter, turned edges and material.
            void Panel(int nx,int ny,string shade,int kind,int construction,Func<float,float,Vector4> place){
                Color dye=Pattern.Dye(shade);
                int first=layout.Count;
                for(int j=0;j<=ny;j++)for(int i=0;i<=nx;i++){
                    float u=(float)i/nx,v=(float)j/ny;
                    var p=place(u,v);
                    float xf=Mathf.Repeat(p.x,1)*AroundBody,yf=Mathf.Clamp((p.y-Lower)/Interval,0,Levels-1.001f);
                    int cell=(int)yf*AroundBody+((int)xf%AroundBody);
                    layout.Add(new PatternPoint{i=cell,j=NextPin(cell),u=xf-Mathf.Floor(xf),v=yf-(int)yf,height=p.z,loose=p.w});
                    if(design!=1&&(construction==1||construction==2)){
                        int edge=layout.Count-1;
                        if(i>0)Stitch(edge,edge-1,construction==1);
                        if(j>0)Stitch(edge,edge-nx-1,construction==1);
                        if(i>0&&j>0&&construction==1)Stitch(edge,edge-nx-2,true);
                    }
                    uv.Add(new Vector2(p.x*1.18f,p.y));
                    panel.Add(new Vector4(u,v,kind,construction));
                    dyes.Add(dye);
                    if(j==ny||i==nx)continue;
                    int s=first+j*(nx+1)+i;
                    stitch.Add(s);stitch.Add(s+nx+1);stitch.Add(s+1);
                    stitch.Add(s+1);stitch.Add(s+nx+1);stitch.Add(s+nx+2);
                }
            }
            void Wrap(float y,float height,float depth,string tint,int kind,int construction,float slope=0){
                Panel(72,6,tint,kind,construction,(u,v)=>{
                    float edge=Mathf.Sin(v*Mathf.PI);
                    float t=u-.5f;
                    float fall=slope*Mathf.Sin(t*6.283f)+.008f*Mathf.Cos(12.566f*t+.19f*design);
                    return new Vector4(t,y+height*(v-.5f)+fall,depth+.0045f*edge+.002f*Mathf.Sin(t*58+v*4),0);
                });
            }
            bool plate=design==1||design==2||design==7||design==10||design==14;
            bool coat=design==5||design==9||design==15||design==17;
            bool closed=plate||coat||design==4||design==6;
            float yoke=top-(design==1?.043f:0);
            // The originals wear this second garment over an already dressed
            // scan. Turn the opening back into the scan at the neck, and keep
            // the binding, lames and facing on a single curve through motion.
            bool tailored=fighter.id<20&&design!=1;
            float Neck(float angle){
                float c=Mathf.Cos(angle);
                if(!tailored)return yoke+.018f*Mathf.Cos(2*angle)-.021f*c;
                float centre=Mathf.Max(0,c);
                float fall=coat?.028f:.016f;
                return yoke+.009f-.017f*c-fall*centre*centre+.005f*Mathf.Sin(2*angle);
            }
            // Keep all of the original body below a V-shaped front until it
            // overlaps the folded edge. This also covers the shoulder turns.
            float overlap=tailored?(coat?.030f:.017f):0;
            CutLining(belt,closed?yoke-overlap:0);
            if(closed){
                // Continuous dark backing closes the spaces between overlapping
                // lames. At the neck, a rolled binding follows the yoke.
                Panel(72,10,plate?"382a23":cut.cloth,plate?2:cut.fiber,11,(u,v)=>{
                    float a=u*2*Mathf.PI;
                    float neck=Neck(a);
                    return new Vector4(u,Mathf.Lerp(belt-.015f,neck-.009f,v),-.004f,0);
                });
                if(design==1)collarIndex=layout.Count+6*97;
                string binding=tailored&&coat?cut.cloth:plate?"65432b":cut.sash;
                Panel(96,6,binding,plate?2:cut.fiber,12,(u,v)=>{
                    float a=u*2*Mathf.PI;
                    float neck=Neck(a);
                    if(tailored){
                        float turn=Ramp(.43f,.99f,v);
                        float edge=(plate?.016f:.010f)+.003f*Mathf.Sin(Mathf.PI*v);
                        return new Vector4(u,neck-.013f+.021f*v-.005f*turn,Mathf.Lerp(edge,-.008f,turn),0);
                    }
                    return new Vector4(u,neck-.012f+.013f*v,(design==1?.023f:.014f)+.005f*Mathf.Sin(v*Mathf.PI),0);
                });
                int rows=design==2?5:design==7?6:design==10?7:1;
                int n=design==2?5:design==10?12:design==14?6:design==7?2:design==1?2:design==4?1:2;
                int surface=design==14?2:plate?3:design==4?3:design==15?2:cut.fiber;
                string tint=plate||design==4||design==15?cut.plate:cut.cloth;
                // The Musketeer's baldric crosses a blue wool doublet.
                if(fighter.id==16){surface=cut.fiber;tint=cut.cloth;}
                if(fighter.id==18)tint="4f2429";
                if(fighter.id==1)tint="252635";
                for(int row=0;row<rows;row++)for(int part=0;part<n;part++){
                    float start=(float)part/n-(plate?.5f/n:0);
                    Panel(design==1?144:Mathf.Max(5,72/n),design==1?86:rows==1?18:5,tint,surface,design==4?6:design==6?7:plate?1:0,(u,v)=>{
                        float t=start+(.003f+u*.994f)/n;
                        float a=t*6.283185f;
                        float h=(row+v)/rows;
                        float slope=coat?.043f*cut.cross*Mathf.Sin(a):0;
                        float y=Mathf.Lerp(belt-.008f,Neck(a),h)+slope*(1-h);
                        float ridge=Mathf.Sin(u*Mathf.PI);
                        float roll=rows==1?.003f*Mathf.Sin(6.28f*h):.012f*(1-v);
                        float fold=0;
                        if(coat||design==6||design==4){
                            float pinch=Mathf.Sin(13*a+1.84f*Mathf.Sin(h*4+.75f)+3*h);
                            float crease=Mathf.Sin(27*a-4*h+.61f*Mathf.Cos(8*a+4*h));
                            fold=(.009f*pinch+.004f*crease)*Mathf.Sin(h*Mathf.PI);
                        }else if(design==1){
                            fold=Repousse(a,h);
                        }
                        float depth=(plate?.014f:.0095f)+ridge*.003f+roll+fold;
                        if(tailored)depth-=Ramp(.84f,1,h)*(plate?.0065f:.005f);
                        return new Vector4(t,y,depth,0);
                    });
                }
            }
            if(design==1||design==2||design==7||design==8||design==10||design==11||design==12||design==14||design==16||design==17){
                if(design==1)tabStart=layout.Count;
                float hem=design==1?.284f:design==8?.173f:design==16?.177f:design==14?.206f:design==7?.223f:design==2?.218f:.189f;
                for(int k=0;k<(design==1?count*2:count);k++){
                    bool upperRow=k>=count;
                    Panel(design==1?10:Mathf.Max(5,68/count),design==1?19:10,upperRow?"623721":design==2||design==14?cut.plate:design==16?cut.cloth:cut.sash,
                        design==2?3:design==16||design==12?0:2,design==12?4:2,(u,v)=>{
                        float t=(k%count+(upperRow?.5f:0)+(u-.5f)*(.92f+.055f*v))/count;
                        float rounded=.036f*(1-v)*(1-v)*Mathf.Pow(2*u-1,4);
                        float drop=hem*(.94f+.058f*Mathf.Cos(k*4.2f));
                        float edge=(1-v)*(1-v);
                        if(design==1)drop+=.017f*Mathf.Cos(12.566f*t)+.009f*Mathf.Sin(31.416f*t);
                        if(upperRow){drop=drop*.73f-.008f;rounded*=.65f;}
                        float flute=Mathf.Sin(Mathf.PI*u);
                        float lift=upperRow?.006f+.018f*(1-v):0;
                        return new Vector4(t,belt-(1-v)*drop+rounded,lift+(design==8||design==12?.008f:.016f)+edge*.012f+.007f*flute,edge);
                    });
                }
            }
            if(design==1){
                // Return the free edges around the leather's thickness.
                int surfaceCount=layout.Count-tabStart;
                for(int i=tabStart;i<tabStart+surfaceCount;i++){
                    layout.Add(layout[i]);uv.Add(uv[i]);panel.Add(panel[i]);dyes.Add(dyes[i]*.51f);
                }
                void Turn(int a,int b){
                    stitch.Add(a);stitch.Add(b);stitch.Add(b+surfaceCount);
                    stitch.Add(b+surfaceCount);stitch.Add(a+surfaceCount);stitch.Add(a);
                }
                for(int k=0;k<count*2;k++){
                    int start=tabStart+TabColumns*(TabRows+1)*k;
                    for(int col=0;col<TabColumns-1;col++)Turn(start+col+1,start+col);
                    for(int row=0;row<TabRows;row++){
                        int a=start+row*TabColumns,b=a+TabColumns-1;
                        Turn(a,a+TabColumns);Turn(b+TabColumns,b);
                    }
                }
            }
            if(DropLength>0){
                int ribs=design==13?24:design==6?11:design==12?32:design==2?19:15;
                Panel(120,design==1?28:12,cut.cloth,cut.fiber,14,(u,v)=>{
                    float a=u*2*Mathf.PI;
                    float phase=ribs*a+.76f*Mathf.Sin(3*a+design)+.58f*v;
                    float fold=.005f*Mathf.Sin(phase)+.002f*Mathf.Sin(phase*2+.65f);
                    if(design==1){
                        fold+=.005f*Mathf.Sin(phase*.67f+v*2)+.0037f*Mathf.Cos(phase*1.84f-.67f);
                        fold-=.002f;
                    }
                    float edge=1-v;
                    float ripple=.006f*Mathf.Sin(a*4+design)+.003f*Mathf.Cos(phase);
                    float y=belt+.009f*v-edge*(DropLength+ripple);
                    float roll=.003f*Mathf.Exp(-v*v*150);
                    return new Vector4(u,y,.004f+fold*(.48f+.52f*edge)+roll,edge*edge*.47f);
                });
            }
            if(cut.cross!=0){
                float wide=design==13?.164f:design==5?.078f:design==16?.039f:.056f;
                Panel(8,56,design==13?cut.cloth:cut.sash,design==13?1:design==5?5:2,design==13?5:3,(u,v)=>{
                    float t=(v-.5f)*.48f;
                    return new Vector4(t,1.185f+cut.cross*.175f*Mathf.Sin(6.283f*t)+wide*(u-.5f),(plate?.033f:design==11||design==16?.009f:.024f)+.004f*Mathf.Sin(u*3.14f),0);
                });
            }
            bool fabric=design==5||design==9||design==12||design==16||design==17;
            float fall=.012f*cut.cross;
            float rimHeight=plate?.032f:coat?.024f:design==3?.012f:.018f;
            Wrap(belt,fabric?.076f:.061f,rimHeight,cut.sash,fabric?cut.fiber:2,design==12?4:3,fall);
            if(plate){
                if(tailored){
                    Panel(96,6,design==2?"75442f":"847049",design==2?2:3,9,(u,v)=>
                        new Vector4(u,Neck(u*2*Mathf.PI)-.033f+.017f*v,.0185f+.002f*Mathf.Sin(v*Mathf.PI),0));
                }else if(design!=1)Wrap(top-.028f,.019f,.032f,design==2?"935036":"927650",design==2?2:3,9);
                if(design==7||design==14){
                    for(int side=-1;side<=1;side+=2){
                        Panel(5,18,"513622",2,3,(u,v)=>{
                            float t=side*(.064f+.086f*v+.04f*(u-.5f));
                            float join=tailored?Neck(t*2*Mathf.PI)-.024f:top-.014f;
                            return new Vector4(t,Mathf.Lerp(belt+.046f,join,v),
                                .031f+.004f*Mathf.Sin(u*3.14f)-(tailored?.016f*Ramp(.74f,1,v):0),0);
                        });
                    }
                }
            }
            if(design==1){
                for(int side=-1;side<=1;side+=2){
                    Panel(14,32,"513221",2,10,(u,v)=>{
                        float t=side*(.134f+.010f*v+.044f*(u-.5f));
                        float y=1.243f+.071f*v+.006f*(1-v)*Mathf.Pow(2*u-1,4);
                        float h=(y-1.042f)/(.305f+.018f*Mathf.Cos(12.566f*t)-.021f*Mathf.Cos(6.283f*t));
                        float depth=.023f+Repousse(t*6.283f,h)+.003f*Mathf.Sin(6.28f*h);
                        return new Vector4(t,y,depth+.004f*Mathf.Sin(3.14f*u),0);
                    });
                }
            }
            if(design==3||design==7||design==2||design==4||design==15||design==14){
                // Raised keepers, pierced by a pair of rounded rivets.
                for(int loop=0;loop<11;loop++){
                    Panel(4,6,design==3?"363728":"493424",2,10,(u,v)=>{
                        float t=(loop+.5f)/11+.021f*(u-.5f);
                        float y=belt+.077f*(v-.5f)+fall*Mathf.Sin(6.28f*t);
                        return new Vector4(t,y,rimHeight+.012f+.006f*Mathf.Sin(v*3.14f),0);
                    });
                }
            }
            // Stitch the belt down on both edges. Let the lower welt roll
            // outwards so the belt has thickness at oblique angles.
            for(int edge=-1;edge<=1;edge+=2){
                float offset=edge*(fabric?.033f:.025f);
                Panel(96,4,fabric?cut.sash:"533925",fabric?cut.fiber:2,12,(u,v)=>{
                    float t=u-.5f;
                    float y=belt+offset+fall*Mathf.Sin(t*6.283f)+.008f*Mathf.Cos(12.566f*t+.19f*design);
                    return new Vector4(t,y+.005f*(v-.5f),rimHeight+.004f+.003f*Mathf.Sin(v*Mathf.PI),0);
                });
            }
            if(fabric)Wrap(belt-.012f,.019f,rimHeight+.009f,cut.cloth,cut.fiber,0,-fall);
            else if(design!=3){
                Panel(design==1?48:12,design==1?36:7,design==8||design==11?"8e7040":"a68a5a",3,8,(u,v)=>{
                    float t=(u-.5f)*.078f;
                    float raised=0;
                    if(design==1){
                        float x=(u-.5f)*1.24f,y=v-.5f;
                        float rad=Mathf.Sqrt(x*x+y*y);
                        float petals=.5f+.5f*Mathf.Cos(12*Mathf.Atan2(y,x));
                        raised=.005f*Bell(rad/.078f)+.0037f*Bell((rad-.325f)/.024f)+.0039f*petals*Bell((rad-.201f)/.081f);
                    }
                    return new Vector4(t,belt+.007f+.065f*(v-.5f),rimHeight+raised+.01f+.007f*Mathf.Sin(3.14f*u)*Mathf.Sin(3.14f*v),0);
                });
            }
            panelEdges=joints.ToArray();
            pieces=layout.ToArray();clothVertices=new Vector3[pieces.Length];
            garmentNormals=new PoseNormals(pieces.Length,stitch,meshWorkers);
            suit=new Mesh{name=cut.name};suit.MarkDynamic();suit.vertices=clothVertices;
            suit.SetUVs(0,uv);suit.SetUVs(1,panel);suit.SetColors(dyes);suit.SetTriangles(stitch,0,false);
            finish=new Material(Resources.Load<Shader>("Wardrobe"));
            BindLoom(finish);finish.SetFloat("_Style",design);
            clothing=DesktopAssets.Part(root,cut.name,suit,finish).GetComponent<MeshRenderer>();
        }
        void EaseChart(){
            // Smooth the support, never the edges of separate lames.
            for(int pass=0;pass<3;pass++){
                for(int i=0;i<Cells;i++){
                    int a=Mathf.Max(0,i-AroundBody),b=Mathf.Min(Cells-1,i+AroundBody);
                    var value=.46f*grid[i]+.19f*(grid[NextPin(i)]+grid[PrevPin(i)]);
                    smoothed[i]=value+.08f*((i<AroundBody?grid[i]:grid[a])+(i>=Cells-AroundBody?grid[i]:grid[b]));
                }
                var swap=grid;grid=smoothed;smoothed=swap;
            }
        }
        // Non-Spartan cloth depends only on this actor's solved skin and
        // spring state. The main thread owns renderer switches and uploads.
        bool overlapDress;
        void UpdateClothes(){
            clothing.enabled=!classic&&!illustrated&&!gearHidden;
            bool cuffs=clothing.enabled&&ShowCuffs;
            if(distanceBound!=distanceActive||clothing.enabled!=cutApplied||armCutApplied!=cuffs||concealedOrnament!=gearHidden){
                concealedOrnament=gearHidden;
                armCutApplied=cuffs;
                cutApplied=clothing.enabled;
                mesh.SetTriangles(cuffs?sleevedBase:cutApplied?cutIndex:gearHidden&&hiddenBase!=null?hiddenBase:baseIndex,0,false);
                distanceBound=distanceActive;
                refined.SetTriangles(distanceActive?distanceFaces:cuffs?sleevedDetail:cutApplied?detailCut:gearHidden&&hiddenDetail!=null?hiddenDetail:detailIndex,0,false);
            }
            MarkCost(1);FitSpartan();MarkCost(2);
            if(!clothing.enabled||overlapDress)return;
            FitPanels(HeroOn,anatomy&&ShowCuffs);
        }
        void FitPanels(bool hoplite,bool skirt){
            if(hoplite)SeatBronze();
            else{
                for(int a=0;a<Cells;a++){
                    Vector3 c=Vector3.zero;
                    for(int k=0;k<6;k++){var p=clothPins[a*6+k];c+=points[p.index]*p.weight;}
                    grid[a]=c;
                }
                EaseChart();
            }
            if(skirt)FitSkirt();
            MoveTabs();
            for(int row=0;row<Levels;row++){
                var center=Vector3.zero;
                for(int a=0;a<AroundBody;a++)center+=grid[row*AroundBody+a];
                center/=AroundBody;
                for(int a=0;a<AroundBody;a++){
                    int i=row*AroundBody+a;
                    var radial=grid[i]-center;
                    var up=grid[row==Levels-1?i:i+AroundBody]-grid[row==0||(hoplite&&row==6)?i:i-AroundBody];
                    var normal=Vector3.Cross(up,grid[NextPin(i)]-grid[PrevPin(i)]).normalized;
                    if(Vector3.Dot(normal,radial)<0)normal=-normal;
                    outward[i]=Vector3.Lerp(radial.normalized,normal,.22f).normalized;
                }
            }
            // The support grid and lag ring are frozen for the entire chart.
            // Only after all disjoint ranges finish may panels push each other.
            MarkCost(3);clothWorkers=pieces.Length>=12000?meshWorkers:1;
            if(clothWorkers==1)SampleClothes(0);
            else meshTeam.For(clothWorkers,clothJob??(clothJob=SampleClothes));
            MarkCost(4);if(hoplite){SwingStrips();PoseCollar();}else {stripsLive=false;SeatLayers();}
            MarkCost(5);
        }
        void PublishClothes(){
            const UnityEngine.Rendering.MeshUpdateFlags flags=UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds;
            if(!overlapDress)garmentNormals.Solve(clothVertices,meshTeam);
            suit.SetVertices(clothVertices,0,clothVertices.Length,flags);
            suit.SetNormals(garmentNormals.result,0,clothVertices.Length,flags);
            suit.bounds=new Bounds(Vector3.up,Vector3.one*5);
            finish.SetFloat("_Wear",1-integrity);
        }
        int clothWorkers;
        Action<int> clothJob;
        static Vector3 SampleGrid(Vector3[] g,int i,int j,float u,float v)=>
            Vector3.LerpUnclamped(Vector3.LerpUnclamped(g[i],g[j],u),
                Vector3.LerpUnclamped(g[i+AroundBody],g[j+AroundBody],u),v);
        void SampleClothes(int laneIndex){
            int end=(laneIndex+1)*pieces.Length/clothWorkers;
            var motion=new Vector3(flow,0,turnLag);
            for(int k=laneIndex*pieces.Length/clothWorkers;k<end;k++){
                ref readonly var p=ref pieces[k];int i=p.i,j=p.j;
                var n=SampleGrid(outward,i,j,p.u,p.v);
                float baseMotion=Vector3.Dot(n,motion);
                float extension=p.loose*Mathf.Clamp(-.02f*baseMotion+.012f*flight+.009f*landingPulse,-.01f,.039f);
                var v=SampleGrid(grid,i,j,p.u,p.v)+n*(p.height+extension);
                if(p.loose>0){
                    int lane=i%AroundBody;
                    var shear=Vector3.Lerp(tabLag[lane],tabLag[(lane+1)%AroundBody],p.u);
                    float spring=Vector3.Dot(shear,n);
                    v+=p.loose*(shear-n*Mathf.Min(spring+.004f,0));
                }
                clothVertices[k]=v;
            }
        }
        internal bool DressedOK(){
            if(!suit||!finish||!finish.shader.isSupported||pieces.Length<450)return false;
            foreach(var p in clothVertices)if(!(p.sqrMagnitude<16))return false;
            if(anatomy&&anatomyView.enabled){
                foreach(var p in muscle)if(!(p.sqrMagnitude<16))return false;
                foreach(var p in bronzePoints)if(!(p.sqrMagnitude<16))return false;
                foreach(var n in skinNormals)if(!(n.sqrMagnitude>.98f))return false;
            }
            if(armFinish.enabled)foreach(var p in cuffPoints)if(!(p.sqrMagnitude<16))return false;
            return true;
        }
#if UNITY_EDITOR
        internal void ExportClothes(){
            string dir=System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath,"../../work/wardrobe10"));
            System.IO.Directory.CreateDirectory(dir);
            using(var file=new System.IO.BinaryWriter(System.IO.File.Create(System.IO.Path.Combine(dir,fighter.Rig+".bin")))){
                var indices=suit.triangles;
                var dyes=suit.colors;
                var uv=suit.uv;
                var panel=new List<Vector4>();suit.GetUVs(1,panel);
                file.Write(pieces.Length);file.Write(indices.Length);file.Write(points.Length);
                foreach(var p in clothPins){
                    file.Write((ushort)p.index);file.Write((ushort)Mathf.RoundToInt(p.weight*65535));
                }
                for(int k=0;k<pieces.Length;k++){
                    var p=pieces[k];file.Write((ushort)p.i);
                    file.Write((byte)Mathf.RoundToInt(p.u*255));file.Write((byte)Mathf.RoundToInt(p.v*255));
                    file.Write((short)Mathf.RoundToInt(p.height*10000));file.Write((byte)Mathf.RoundToInt(p.loose*255));
                    var color=(Color32)dyes[k].gamma;
                    file.Write(color.r);file.Write(color.g);file.Write(color.b);
                    file.Write((short)Mathf.RoundToInt(uv[k].x*10000));file.Write((short)Mathf.RoundToInt(uv[k].y*10000));
                    file.Write((byte)Mathf.RoundToInt(panel[k].x*255));file.Write((byte)Mathf.RoundToInt(panel[k].y*255));
                    file.Write((byte)panel[k].z);file.Write((byte)panel[k].w);
                }
                for(int k=0;k<indices.Length;k+=3){
                    file.Write((ushort)indices[k]);file.Write((ushort)indices[k+2]);file.Write((ushort)indices[k+1]);
                }
                file.Write(cutIndex.Length);
                for(int k=0;k<cutIndex.Length;k+=3){
                    file.Write((ushort)cutIndex[k]);file.Write((ushort)cutIndex[k+2]);file.Write((ushort)cutIndex[k+1]);
                }
            }
        }
#endif
        void ReleaseClothes(){if(suit)Object.Destroy(suit);if(finish)Object.Destroy(finish);}
    }
}
