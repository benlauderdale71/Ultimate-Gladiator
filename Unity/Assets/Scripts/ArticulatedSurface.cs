using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gladiators
{
    internal sealed partial class FighterView
    {
        // The Windows skeleton, hair guides and hit landmarks index the original
        // control cage. Keep those indices stable, then refine the bent surface.
        struct Split {
            internal int a,b,source;
            internal float bulge;
            internal bool smoothSource;
        }
        struct Feature {
            internal int vertex;
            internal Vector3 offset,normalDelta,blink;
        }
        internal bool reduceGeometry;
        bool FullSurface=>high&&!reduceGeometry;
        Mesh refined;
        MeshFilter bodyFilter;
        Split[] splits;
        int[] linkedSplits;
        Feature[] features;
        (int vertex,Vector3 offset)[] headAdjustments;
        int[] wrists;
        Vector3[] surfacePoints,surfaceNormals;
        float eyelids;
        internal int AddedVertices=>splits.Length;
        internal int DrawFaces {get;private set;}
        internal int OriginalFaces {get;private set;}
        internal int Contours=>features.Length;
        internal bool Refined=>bodyFilter.sharedMesh==refined;
        bool deferDonorSurface,deferredSurface;
        // Scars and inspection may sample the invisible control body. Keep
        // its current subdivision on demand, once per pose, even with many
        // marks on the same fighter. Visible meshes are always resolved.
        void EnsureDonorSurface(){
            if(!deferredSurface)return;
            ResolveSurface();
            deferredSurface=false;
        }
        internal Vector3 DrawPoint(int i){
            EnsureDonorSurface();
            return Refined?surfacePoints[i]:points[i];
        }

        // All coordinates below are millimetres at 64 mm pupil spacing.
        // Avoid changing helmet ridges, covered mouths and the jaguar mask.
        static float BellCurve(float x,float y)=>Mathf.Exp(-x*x-y*y);
        float Profile(float x,float y){
            int id=fighter.Rig;
            float w=Mathf.Abs(x),q=w-32;
            bool covered=id==0||id==1||id==3||id==6||id==12;
            float age=id==3||id==5||id==9||id==13?1.13f:id==17||id==18?.63f:.86f;
            float socket=BellCurve(q/18,(y-1)/11);
            float globe=BellCurve(q/11.6f,(y+.5f)/6.1f);
            float brow=BellCurve(q/22,(y-13+.009f*q*q)/6.2f);
            float lid=BellCurve(q/12,(y-5+.015f*q*q)/1.9f);
            float rim=BellCurve(q/15,(y+6-.013f*q*q)/2.8f);
            float h=-2.35f*socket+2.08f*globe+brow*(1.1f+age)+.92f*lid+.67f*rim;
            if(covered)return h*Ramp(12,22,w)*Ramp(-22,-10,y)*Ramp(24,13,y);
            float cheek=BellCurve((q-12)/14,(y+22)/13);
            float hollow=BellCurve((q-17)/15,(y+47)/16);
            float wing=BellCurve((w-10)/5.2f,(y+35)/4.1f);
            float nostril=BellCurve((w-7)/3.6f,(y+39)/2.2f);
            float nose=BellCurve(x/9,(y+30)/11);
            float bridge=BellCurve(x/7.9f,(y+11)/16);
            float philtrum=BellCurve((w-3)/2.5f,(y+47)/5.3f);
            float crease=BellCurve((w-17+.43f*(y+39))/3.3f,(y+52)/14);
            float mouth=-60+(id==18?2:id==13?-4:0);
            float upper=BellCurve(x/19,(y-mouth-3.2f+.010f*w*w-.95f*BellCurve((w-5)/3,0))/3.6f);
            float lower=BellCurve(x/17,(y-mouth+4.2f-.006f*w*w)/4);
            float chin=BellCurve(x/21,(y+87)/12);
            float jaw=BellCurve((w-48)/15,(y+74)/14);
            float lipMask=id==4||id==5||id==7||id==8||id==9||id==13||id==14||id==16?.18f:1;
            h+=2.26f*cheek-1.97f*hollow*age+1.23f*wing-1.36f*nostril+1.33f*nose+.98f*bridge;
            h+=lipMask*(.76f*philtrum+1.13f*upper+1.48f*lower+1.97f*chin+1.25f*jaw)-.92f*age*crease;
            return h;
        }
        static short[] facialDepth,portraitDepth;
        // Use a common region selector for the surface and its normal atlas.
        static readonly int[] portrait={0,1,0,0,1,0,0,1,1,0,0,1,0,0,1,0,0,1,2,3};
        static void EnsurePortraitDepth(){
            if(facialDepth==null){
                using(var r=Read("Desktop/FacialDepth")){
                    using(var p=Read("Desktop/PortraitDepth")){
                        portraitDepth=new short[4*161*193];
                        for(int i=0;i<portraitDepth.Length;i++)portraitDepth[i]=p.ReadInt16();
                    }
                    facialDepth=new short[161*193];
                    for(int i=0;i<facialDepth.Length;i++)facialDepth[i]=r.ReadInt16();
                }
            }
        }
        float Scan(float x,float y){
            EnsurePortraitDepth();
            x=Mathf.Clamp(x+80,0,159.99f);y=Mathf.Clamp(y+120,0,191.99f);
            int u=(int)x,v=(int)y,k=v*161+u;
            float Depth(short[] a,int i)=>.01f*Mathf.Lerp(Mathf.Lerp(a[i],a[i+1],x-u),Mathf.Lerp(a[i+161],a[i+162],x-u),y-v);
            float fitted=Depth(portraitDepth,k+portrait[fighter.Rig]*161*193);
            return Mathf.Lerp(Depth(facialDepth,k),fitted,fighter.Rig>=18?.88f:.74f);
        }
        // Refit the front shell only. The eye openings, corners of the
        // mouth and beard boundaries stay anchored to the original UVs.
        static readonly float[] noseWidth={1,.96f,1,1.03f,1,1,.94f,1.18f,1,1,1,1.12f,.96f,1,.98f,.97f,1,1.12f,.91f,1.14f};
        float CapturedDepth(float x,float y){
            float wing=BellCurve(x/24,(y+31)/26);
            float u=x*Mathf.Lerp(1,1/noseWidth[fighter.Rig],wing);
            float v=y+(fighter.Rig==18?-2:fighter.Rig==13?4:0)*BellCurve(x/28,(y+60)/21);
            return .86f*Scan(u,v)+.14f*Scan(-u,v);
        }
        // Brow, malar prominence, nasal projection, jaw width, chin,
        // asymmetry and crease depth in millimetres at 64 mm eye spacing.
        static readonly float[,] likeness={
            {2.7f,1.8f,1.9f,2.8f,2f,0.7f,1.2f},
            {1.5f,1.1f,0.8f,0.8f,0.4f,-0.5f,0.3f},
            {2.5f,1.4f,2.6f,4.2f,2.8f,-1.2f,1.4f},
            {3.1f,2.4f,1.2f,4f,2.3f,0.9f,1.8f},
            {1.7f,3.6f,-1.8f,2.7f,0.6f,-0.6f,0.6f},
            {2.9f,-0.9f,3.3f,1.8f,2.5f,1.1f,2.2f},
            {1.6f,2.2f,2.9f,3.5f,1.6f,-0.8f,0.5f},
            {2.3f,3.1f,-0.8f,3.2f,2.4f,1.3f,1f},
            {2f,2.8f,3.7f,-1.7f,1.9f,-1.1f,1.2f},
            {3.3f,2.1f,3.1f,2.2f,2f,0.9f,1.6f},
            {1.8f,1.3f,0f,0f,0f,-0.4f,0.6f},
            {3.6f,2.3f,0.5f,4.4f,2.1f,-1.4f,1.7f},
            {2.5f,1.1f,2f,2.4f,2.2f,0.7f,1.1f},
            {2.9f,-0.4f,2.5f,3.2f,3.5f,1.4f,2.1f},
            {1.1f,3.2f,1.7f,-1.1f,0.9f,-1.2f,1.5f},
            {1.7f,1.7f,3.7f,3.2f,1.3f,1.4f,1.8f},
            {1.6f,2.4f,3.2f,-2f,2f,-1.1f,1.4f},
            {1.8f,3.4f,-0.5f,-1.6f,0.5f,0.9f,0.6f},
            {0.4f,2.6f,-1.5f,-3.7f,-0.8f,-0.6f,0.4f},
            {1f,3.8f,-0.9f,1.3f,1.4f,0.8f,0.9f},
        };
        Vector3 SculptLikeness(float x,float y){
            int id=fighter.Rig;
            float w=Mathf.Abs(x),s=x/Mathf.Sqrt(x*x+36);
            float bias=likeness[id,5],q=w-32;
            float brow=BellCurve(q/21,(y-13+.009f*q*q-s*bias)/7.8f);
            float orbital=BellCurve(q/17,(y+1)/10);
            float malar=BellCurve((w-42)/18,(y+23+s*bias)/17);
            float nose=BellCurve((x-bias)/10,(y+25)/21);
            float jaw=BellCurve((w-49)/19,(y+69)/23);
            float chin=BellCurve(x/24,(y+86)/14);
            float crease=BellCurve((w-19+.43f*(y+41))/4,(y+49)/14);
            float hollow=BellCurve((w-45)/16,(y+48)/14);
            float depth=likeness[id,0]*(brow-.61f*orbital)+likeness[id,1]*malar+
                likeness[id,2]*nose+likeness[id,4]*chin-likeness[id,6]*(crease+.83f*hollow);
            float width=s*(likeness[id,3]*jaw+.59f*likeness[id,1]*malar)+bias*nose;
            float height=bias*s*(brow-.72f*malar)-.45f*likeness[id,4]*chin;
            float mask=Ramp(71,53,w)*Ramp(31,18,y)*Ramp(-108,-87,y);
            if(id==1||id==10)mask*=Ramp(-18,-8,y)*Ramp(21,11,y)*Ramp(11,24,w);
            if(id==0||id==3||id==6||id==12)mask*=Ramp(60,44,w)*Ramp(-64,-26,y)*Ramp(14,23,w);
            if(id==5||id==9||id==13)mask*=Ramp(-75,-44,y);
            mask*=1-.91f*BellCurve(q/14,y/5.2f);
            return mask*new Vector3(width,height,-depth);
        }
        void BindFace(List<Feature> list,int i,Vector3 p){
            float scale=(eyes.y-eyes.x)/64000;
            var mm=(p-eyePoint)/scale;
            float x=mm.x,y=mm.y,w=Mathf.Abs(x);
            if(w>75||y>32||y< -108||mm.z>36||mm.z< -41)return;
            float mask=Ramp(75,55,w)*Ramp(32,19,y)*Ramp(-108,-84,y)*Ramp(36,11,mm.z)*Ramp(-41,-31,mm.z);
            if(fighter.Rig==10){
                // Only the inset orbital recess is exposed through the jaguar.
                if(Mathf.Abs(w-32)>16||Mathf.Abs(y)>11||Mathf.Abs(mm.z)>14)return;
                var orbit=SculptLikeness(x,y)*scale*.46f;
                list.Add(new Feature{vertex=i,offset=orbit,normalDelta=Vector3.zero,blink=Vector3.zero});
                return;
            }
            float h=Profile(x,y)*mask;
            float sx=(Profile(x+1,y)-Profile(x-1,y))*.5f*mask;
            float sy=(Profile(x,y+1)-Profile(x,y-1))*.5f*mask;
            float allow=Ramp(63,43,w)*Ramp(-97,-77,y)*Ramp(30,19,y);
            allow*=Ramp(3,11,Mathf.Sqrt((w-32)*(w-32)*.29f+y*y));
            allow*=1-.94f*BellCurve(x/23,(y+60)/5);
            if(fighter.Rig==1)allow*=Ramp(-17,-8,y);
            if(fighter.Rig==3||fighter.Rig==4||fighter.Rig==5||fighter.Rig==7||fighter.Rig==8||
               fighter.Rig==9||fighter.Rig==12||fighter.Rig==13||fighter.Rig==16)allow*=Ramp(-49,-31,y);
            if(fighter.Rig==3)allow*=Ramp(9,19,w);
            float depth=CapturedDepth(x,y);
            float fit=.90f*mask*allow*Ramp(32,13,Mathf.Abs(mm.z+depth));
            h+=fit*Mathf.Clamp(depth+mm.z-h,-10,10);
            // Reorient the normal toward the tangent plane of the scan.
            float dx=(CapturedDepth(x+2,y)-CapturedDepth(x-2,y))*.25f;
            float dy=(CapturedDepth(x,y+2)-CapturedDepth(x,y-2))*.25f;
            Vector3 scanned=new Vector3(dx,dy,-1).normalized;
            float lid=BellCurve((w-32)/13,(y-5)/4.5f)*mask;
            if(Mathf.Abs(h)+Mathf.Abs(sx)+Mathf.Abs(sy)+lid<.016f)return;
            float surface=Ramp(37,14,Mathf.Abs(mm.z));
            var shape=SculptLikeness(x,y)*surface;
            float nx=(SculptLikeness(x-1,y).z-SculptLikeness(x+1,y).z)*.5f;
            float ny=(SculptLikeness(x,y-1).z-SculptLikeness(x,y+1).z)*.5f;
            list.Add(new Feature{vertex=i,offset=(Vector3.back*h+shape)*scale,
                normalDelta=new Vector3(nx,ny,0)*surface*.81f+new Vector3(-sx,-sy,0)*Mathf.Max(.07f,.85f-fit)+(scanned-surfaceNormals[i])*fit,blink=new Vector3(0,-2.4f,-.73f)*(lid*scale)});
        }
        static long Pair(int a,int b)=>((long)Math.Min(a,b)<<32)|(uint)Math.Max(a,b);
        internal int PatchedLoops {get;private set;}
        // Only close isolated pinholes. Preserve intended openings at the
        // eyes, mouth, visor and collar, and never bridge distant UV islands.
        int[] PatchSkin(int[] index,int[] welded,Vector2[] uv){
            if(fighter.Rig==10)return index;
            var edges=new Dictionary<long,int>();
            for(int j=0;j<index.Length;j++){
                int a=welded[index[j]],b=welded[index[j%3==2?j-2:j+1]];
                if(a==b||Mathf.Abs(rest[a].y-eyePoint.y)>.15f||Mathf.Abs(rest[a].x)>.12f)continue;
                var key=Pair(a,b);
                edges[key]=edges.ContainsKey(key)?-1:j;
            }
            var next=new Dictionary<int,int>();
            var invalid=new HashSet<int>();
            var ends=new HashSet<int>();
            foreach(int j in edges.Values){
                if(j<0)continue;
                int a=welded[index[j]],b=welded[index[j%3==2?j-2:j+1]];
                if(next.ContainsKey(a))invalid.Add(a);
                if(!ends.Add(b))invalid.Add(b);
                next[a]=j;
            }
            var result=new List<int>(index);
            var loop=new int[5];
            foreach(int start in next.Keys){
                int a=start,n=0;
                do{
                    if(a<start||invalid.Contains(a)||n==5||!next.TryGetValue(a,out int j))break;
                    int v=index[j];
                    var p=(rest[v]-eyePoint)*1000;
                    float x=Mathf.Abs(p.x);
                    if(x>67||p.y>22||p.y< -99||p.z>32||p.z< -24||
                        (Mathf.Abs(p.y)<10&&Mathf.Abs(x-32)<18)||
                        (x<27&&p.y< -30&&p.y> -69))break;
                    if((rest[v]-rest[start]).sqrMagnitude>.000196f||
                        n>0&&(uv[v]-uv[loop[0]]).sqrMagnitude>.0004f)break;
                    loop[n++]=v;
                    a=welded[index[j%3==2?j-2:j+1]];
                }while(a!=start);
                if(a!=start||n<3)continue;
                for(int k=2;k<n;k++){
                    result.Add(loop[0]);result.Add(loop[k]);result.Add(loop[k-1]);
                }
                PatchedLoops++;
            }
            return result.ToArray();
        }
        // Subdivide from the validated source buffers. The base Unity mesh
        // keeps its own copies, so refinement can expand these arrays in place.
        void RefineMesh(int[] index,Vector2[] uv,Color32[] colors,Vector4[] field){
            int n=rest.Length;
            var welded=new int[n];
            for(int i=0;i<n;i++)welded[i]=i;
            if(index.Length%3!=0||uv.Length!=n||normal.Length!=n||field.Length!=n||colors.Length!=n)
                throw new System.IO.InvalidDataException("Incomplete surface buffers for "+fighter.title);
            foreach(int vertex in index)
                if((uint)vertex>=(uint)n)throw new System.IO.InvalidDataException("Invalid triangle for "+fighter.title+" at "+vertex);
            foreach(var pair in seams){
                if((uint)pair.x>=(uint)n||(uint)pair.y>=(uint)n)throw new System.IO.InvalidDataException("Invalid seam for "+fighter.title);
                welded[pair.x]=pair.y;
            }
            var edges=new Dictionary<long,int>();
            var physical=new Dictionary<long,int>();
            var extra=new List<Split>();
            var fit=new List<int>();
            var contours=new List<Feature>();
            OriginalFaces=index.Length/3;
            index=PatchSkin(index,welded,uv);
            var faces=new List<int>(index.Length*4);
            int SplitEdge(int a,int b){
                long key=Pair(a,b);
                if(edges.TryGetValue(key,out int entry))return entry;
                int u=welded[a],v=welded[b];
                Vector3 center=(rest[u]+rest[v])*.5f;
                float y=center.y,x=Mathf.Abs(center.x);
                bool head=y>eyePoint.y-.177f&&x<.18f;
                bool arm=x>.225f&&y>1.13f&&y<1.53f;
                var d=rest[v]-rest[u];
                long shape=Pair(u,v);
                // Texture seams need two UVs but one physical position. A
                // shared edge also uses the same split on both adjacent faces.
                int next=n+extra.Count;
                float agreement=Vector3.Dot(normal[u],normal[v]);
                float sag=.125f*Vector3.Dot(d,normal[v]-normal[u])*Ramp(.23f,.83f,agreement);
                // Limit sculpting by the shortest local dimension. Restrict
                // concave folds and allow the rounded shoulder, cheek and
                // footwear edges to recover more of their curvature.
                float span=d.magnitude;
                float relief=Mathf.Clamp01(1-agreement);
                float foot=1-Ramp(.13f,.34f,y);
                float limit=Mathf.Min(span*.117f,head?.0021f:arm?.00375f:.00485f);
                // Short convex spans define the knuckles, jaw and boot welt.
                // Restore their arc without inflating long flat panel edges.
                float shortArc=1-Ramp(.024f,.067f,span);
                float bend=Ramp(.008f,.24f,relief);
                if(sag>0)sag*=1+(head?.30f:arm?.46f:.32f+.21f*foot)*bend+
                    shortArc*bend*(head?.12f:.26f);
                else sag*=.76f+.12f*(1-shortArc);
                bool smoothSource=false;
                if(!physical.TryGetValue(shape,out int source)){
                    source=next;
                    physical.Add(shape,next);
                    if(a!=u||b!=v||d.sqrMagnitude>.014f)sag=0;
                }else if(u!=v){
                    // Match physical endpoints even when the UV island has
                    // reversed edge order. A crease must remain a crease.
                    var first=extra[source-n];
                    bool forward=welded[first.a]==u;
                    int matchA=forward?first.a:first.b,matchB=forward?first.b:first.a;
                    smoothSource=Vector3.Dot(normal[a],normal[matchA])>.995f&&
                        Vector3.Dot(normal[b],normal[matchB])>.995f;
                }
                extra.Add(new Split{a=a,b=b,source=source,bulge=Mathf.Clamp(sag,-limit,limit),smoothSource=smoothSource});
                edges.Add(key,next);
                return next;
            }
            void Tri(int a,int b,int c){faces.Add(a);faces.Add(b);faces.Add(c);}
            for(int j=0;j<index.Length;j+=3){
                int a=index[j],b=index[j+1],c=index[j+2];
                int ab=SplitEdge(a,b),bc=SplitEdge(b,c),ca=SplitEdge(c,a);
                Tri(a,ab,ca);Tri(ab,b,bc);Tri(ca,bc,c);Tri(ab,bc,ca);
            }
            DrawFaces=faces.Count/3;
            splits=extra.ToArray();
            var links=new List<int>();
            for(int j=0;j<splits.Length;j++)if(splits[j].source!=n+j)links.Add(j);
            linkedSplits=links.ToArray();
            int count=n+splits.Length;
            surfacePoints=new Vector3[count];surfaceNormals=new Vector3[count];
            Array.Resize(ref field,count);
            Array.Resize(ref uv,count);Array.Resize(ref colors,count);
            Array.Copy(rest,surfacePoints,n);Array.Copy(normal,surfaceNormals,n);
            for(int i=n;i<count;i++){
                var e=splits[i-n];int a=e.a,b=e.b;
                uv[i]=(uv[a]+uv[b])*.5f;
                field[i]=(field[a]+field[b])*.5f;
                var c=Color32.Lerp(colors[a],colors[b],.5f);
                c.b=Math.Min(colors[a].b,colors[b].b);
                colors[i]=c;
                surfacePoints[i]=(rest[a]+rest[b])*.5f;
                surfaceNormals[i]=(normal[a]+normal[b]).normalized;
            }
            var headFit=new List<(int vertex,Vector3 offset)>();
            float unit=(eyes.y-eyes.x)/64000f;
            for(int i=0;i<count;i++){
                var p=surfacePoints[i];
                if(i<n&&Mathf.Abs(p.x)>.48f&&p.y>1.104f&&p.y<1.54f)fit.Add(i);
                if(p.y>eyePoint.y-.17f)BindFace(contours,i,p);
                if(fighter.id<20&&p.y>=eyePoint.y-.273f&&Mathf.Abs(p.x)<.381f){
                    var local=(p-eyePoint)/unit;
                    local.z=-local.z;
                    var delta=RegaliaFit.Offset(fighter.Rig,local);
                    if(delta.sqrMagnitude>.0004f){
                        delta.z=-delta.z;
                        headFit.Add((i,delta*unit));
                    }
                }
            }
            headAdjustments=headFit.ToArray();
            RegisterShell();
            features=contours.ToArray();wrists=fit.ToArray();
            GuardProjection(faces,welded);
            refined=new Mesh{name=fighter.title+" articulated surface"};
            if(count>65535)refined.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            refined.MarkDynamic();
            var attributes=new SurfaceBind[count];
            for(int i=0;i<count;i++)attributes[i]=new SurfaceBind{
                color=colors[i],uv=uv[i],position=surfacePoints[i],normal=surfaceNormals[i],field=field[i]};
            refined.SetVertexBufferParams(count,SurfaceLayout);
            refined.SetVertexBufferData(surfacePoints,0,0,count,0);
            refined.SetVertexBufferData(surfaceNormals,0,0,count,1);
            refined.SetVertexBufferData(attributes,0,0,count,2);
            refined.SetTriangles(faces,0,false);
            refined.bounds=new Bounds(Vector3.up,new Vector3(5,4,4));
        }
        // A collapsed captured frame cannot define a stable cuff-space
        // inverse. Only skip the optional tuck, not the underlying skin.
        static bool CuffFrameUsable(Matrix4x4 frame){
            for(int row=0;row<4;row++)for(int col=0;col<4;col++){
                float v=frame[row,col];
                if(float.IsNaN(v)||float.IsInfinity(v))return false;
            }
            var x=frame.MultiplyVector(Vector3.right);
            var y=frame.MultiplyVector(Vector3.up);
            var z=frame.MultiplyVector(Vector3.forward);
            float a=x.magnitude,b=y.magnitude,c=z.magnitude;
            if(a<.0001f||b<.0001f||c<.0001f||a>100f||b>100f||c>100f)return false;
            float volume=Mathf.Abs(Vector3.Dot(Vector3.Cross(x/a,y/b),z/c));
            return volume>.001f;
        }
        // In the wide 4K view a millimetre is less than one screen pixel.
        // Keep the captured head, fingers, strongly curved edges and every
        // garment cut. Both UV copies of a physical edge share one decision.
        int[] distanceFaces,distanceSource,distanceWork;
        bool[] distanceKeep;
        bool distanceActive,distanceBound;
        internal int DistanceFaces=>distanceActive?distanceFaces.Length/3:0;
        internal int DistanceSplits=>distanceActive?distanceWork.Length:0;
        void PrepareDistance(){
            distanceActive=(wideSurface||wideShot)&&FullSurface&&fieldBody==null&&!sourcePose&&
                !classic&&!illustrated&&!gearHidden&&!HeroOn;
            if(!distanceActive)return;
            var src=ShowCuffs?sleevedDetail:detailCut;
            if(distanceSource==src)return;
            int n=rest.Length;
            var keep=new bool[splits.Length];
            // detailCut and sleevedDetail are ordered subsets of detailIndex.
            // A partially covered parent must retain its exact cut triangles.
            var masks=new byte[detailIndex.Length/12];
            int cursor=0;
            for(int j=0;j<detailIndex.Length;j+=3){
                if(cursor>=src.Length||src[cursor]!=detailIndex[j]||
                    src[cursor+1]!=detailIndex[j+1]||src[cursor+2]!=detailIndex[j+2])continue;
                masks[j/12]|=(byte)(1<<((j/3)%4));cursor+=3;
            }
            if(cursor!=src.Length)throw new InvalidOperationException("Garment topology order");
            void Protect(int index){if(index>=n)keep[splits[index-n].source-n]=true;}
            foreach(var f in features)Protect(f.vertex);
            foreach(var item in headAdjustments)Protect(item.vertex);
            for(int j=0;j<splits.Length;j++){
                var e=splits[j];
                var p=(rest[e.a]+rest[e.b])*.5f;
                float contourLimit=(p.y<.24f||Mathf.Abs(p.x)>.29f)?.00105f:.00162f;
                if(p.y>eyePoint.y-.174f||Mathf.Abs(p.x)>.54f||Mathf.Abs(e.bulge)>contourLimit||
                   (rest[e.a]-rest[e.b]).sqrMagnitude>.005625f)Protect(j+n);
            }
            for(int k=0;k<masks.Length;k++)if(masks[k]!=0&&masks[k]!=15){
                for(int j=9;j<12;j++)Protect(detailIndex[12*k+j]);
            }
            var result=new List<int>(src.Length);
            void Tri(int a,int b,int c){result.Add(a);result.Add(b);result.Add(c);}
            bool Keep(int i)=>keep[splits[i-n].source-n];
            // Rotate so the retained edge is AB (one split) or the two
            // retained edges meet at B. Do not introduce T-junctions.
            void One(int a,int b,int c,int ab){Tri(a,ab,c);Tri(ab,b,c);}
            void Two(int a,int b,int c,int ab,int bc){Tri(ab,b,bc);Tri(a,ab,bc);Tri(a,bc,c);}
            for(int k=0;k<masks.Length;k++){
                if(masks[k]==0)continue;
                int j=k*12;
                int a=detailIndex[j],b=detailIndex[j+4],c=detailIndex[j+8];
                int x=detailIndex[j+9],y=detailIndex[j+10],z=detailIndex[j+11];
                int mask=(Keep(x)?1:0)|(Keep(y)?2:0)|(Keep(z)?4:0);
                switch(mask){
                    case 0:Tri(a,b,c);break;
                    case 1:One(a,b,c,x);break;
                    case 2:One(b,c,a,y);break;
                    case 4:One(c,a,b,z);break;
                    case 3:Two(a,b,c,x,y);break;
                    case 6:Two(b,c,a,y,z);break;
                    case 5:Two(c,a,b,z,x);break;
                    default:
                        for(int i=0;i<4;i++)if((masks[k]&(1<<i))!=0){
                            int p=j+3*i;Tri(detailIndex[p],detailIndex[p+1],detailIndex[p+2]);
                        }
                        break;
                }
            }
            var work=new List<int>();
            for(int j=0;j<splits.Length;j++)if(Keep(n+j))work.Add(j);
            distanceKeep=keep;
            distanceWork=work.ToArray();distanceFaces=result.ToArray();distanceSource=src;
        }
        void ResolveSurface(){
            int n=points.Length;
            Array.Copy(points,surfacePoints,n);Array.Copy(normals,surfaceNormals,n);
            // Tuck the open end of the sleeve inside the fitted bracer.
            // Work in the actual hand frame, including pronation on a cut.
            Matrix4x4 left=pose[bones],right=pose[bones+1];
            bool leftUsable=CuffFrameUsable(left),rightUsable=CuffFrameUsable(right);
            var invLeft=leftUsable?left.inverse:Matrix4x4.identity;
            var invRight=rightUsable?right.inverse:Matrix4x4.identity;
            // An unusable inverse cannot be applied to any wrist vertex.
            leftUsable=leftUsable&&CuffFrameUsable(invLeft);
            rightUsable=rightUsable&&CuffFrameUsable(invRight);
            var leftToNormal=left.transpose;var rightToNormal=right.transpose;
            var leftFromNormal=invLeft.transpose;var rightFromNormal=invRight.transpose;
            foreach(int i in wrists){
                if(gear.RifleActive)continue;
                bool l=rest[i].x>0;
                if(l?!leftUsable:!rightUsable)continue;
                Vector3 p=(l?invLeft:invRight).MultiplyPoint3x4(points[i]);
                float radial=Mathf.Sqrt(p.x*p.x+p.y*p.y);
                float fit=Ramp(.116f,.077f,p.z)*Ramp(-.026f,.018f,p.z)*Ramp(.093f,.061f,radial);
                if(fit<=0)continue;
                float radius=Mathf.Lerp(.022f,.039f,Ramp(.028f,.062f,p.z));
                float scale=Mathf.Lerp(1,Mathf.Min(1,radius/Mathf.Max(.0001f,radial)),fit);
                p.x*=scale;p.y*=scale;
                var delta=(l?left:right).MultiplyPoint3x4(p)-points[i];
                var applied=Vector3.ClampMagnitude(delta,.007f);
                surfacePoints[i]+=applied;
                // Follow the final cuff tuck in lighting as well as position.
                // Use the actual, capped displacement to estimate local radial
                // compression, and transform only the displayed normal.
                if(radial>.0001f&&applied.sqrMagnitude>1e-10f){
                    var fitted=(l?invLeft:invRight).MultiplyPoint3x4(surfacePoints[i]);
                    float actual=Mathf.Clamp(Mathf.Sqrt(fitted.x*fitted.x+fitted.y*fitted.y)/radial,.2f,1);
                    var before=surfaceNormals[i];
                    var local=(l?leftToNormal:rightToNormal).MultiplyVector(before);
                    local.x/=actual;local.y/=actual;
                    surfaceNormals[i]=PoseNormal((l?leftFromNormal:rightFromNormal).MultiplyVector(local),before);
                }
            }
            surfaceWorkers=splits.Length>=20000?meshWorkers:1;
            if(surfaceWorkers==1)ResolveRange(0);
            else meshTeam.For(surfaceWorkers,surfaceTask??(surfaceTask=ResolveRange));
            // Each split interpolates two original vertices. The sole cross-range
            // dependency is the shared position of a duplicated UV edge.
            foreach(int j in linkedSplits){
                var e=splits[j];int i=n+j;
                surfacePoints[i]=surfacePoints[e.source];
            }
            PoseShell();
            var head=pose[headIndex];
            if(dynamicPose)head=skull*head;
            // The reference decoder uses the original bind shape, just as
            // SkinGroups selects rest rather than dressed for that path.
            // A rigid helmet or hair refit is a change in silhouette, not
            // an animation delta. Apply it to all displayed poses.
            if(!sourcePose){
                foreach(var item in headAdjustments)
                    surfacePoints[item.vertex]+=head.MultiplyVector(item.offset);
            }
            foreach(var f in features){
                surfacePoints[f.vertex]+=head.MultiplyVector(f.offset+f.blink*eyelids);
                var before=surfaceNormals[f.vertex];
                surfaceNormals[f.vertex]=PoseNormal(before+head.MultiplyVector(f.normalDelta),before);
            }
            foreach(var pair in seams)surfacePoints[pair.x]=surfacePoints[pair.y];
            foreach(int i in linkedSplits){
                var e=splits[i];
                surfacePoints[n+i]=surfacePoints[e.source];
                // Shell and facial feature corrections happen after the split
                // interpolation. Share the final shading only on smooth seams.
                if(e.smoothSource)surfaceNormals[n+i]=surfaceNormals[e.source];
            }
        }
        int surfaceWorkers;
        System.Action<int> surfaceTask;
        void ResolveRange(int batch){
            int n=points.Length,count=distanceActive?distanceWork.Length:splits.Length;
            int stop=(batch+1)*count/surfaceWorkers;
            for(int index=batch*count/surfaceWorkers;index<stop;index++){
                int j=distanceActive?distanceWork[index]:index;
                ref readonly var e=ref splits[j];int i=n+j;
                // The cuff correction can rotate the shading normal. Use the
                // original axis only where it differs from the shading axis.
                ref readonly var a=ref normals[e.a];
                ref readonly var b=ref normals[e.b];
                float x=a.x+b.x,y=a.y+b.y,z=a.z+b.z;
                float length=x*x+y*y+z*z;
                float invLength=length>1e-10f?1f/Mathf.Sqrt(length):0;
                var axis=new Vector3(x*invLength,y*invLength,z*invLength);
                ref readonly var sa=ref surfaceNormals[e.a];
                ref readonly var sb=ref surfaceNormals[e.b];
                bool same=length>1e-10f&&sa.x==a.x&&sa.y==a.y&&sa.z==a.z&&sb.x==b.x&&sb.y==b.y&&sb.z==b.z;
                surfaceNormals[i]=same?axis:PoseNormal(sa+sb,sa);
                if(e.source!=i)continue;
                ref readonly var p=ref surfacePoints[e.a];
                ref readonly var q=ref surfacePoints[e.b];
                ref var target=ref surfacePoints[i];
                target.x=(p.x+q.x)*.5f+axis.x*e.bulge;
                target.y=(p.y+q.y)*.5f+axis.y*e.bulge;
                target.z=(p.z+q.z)*.5f+axis.z*e.bulge;
            }
        }
    }
}
