using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gladiators
{
    internal sealed partial class FighterView
    {
        // The Windows skeleton, hair guides and hit landmarks index the original
        // control cage. Keep those indices stable, then refine the bent surface.
        struct Split {
            internal int a,b,source;
            internal float bulge;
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
        Feature[] features;
        int[] wrists;
        Vector3[] surfacePoints,surfaceNormals;
        float eyelids;
        internal int AddedVertices=>splits.Length;
        internal int DrawFaces {get;private set;}
        internal int OriginalFaces {get;private set;}
        internal int Contours=>features.Length;
        internal bool Refined=>bodyFilter.sharedMesh==refined;
        internal Vector3 DrawPoint(int i)=>Refined?surfacePoints[i]:points[i];

        // All coordinates below are millimetres at 64 mm pupil spacing.
        // Avoid changing helmet ridges, covered mouths and the jaguar mask.
        static float BellCurve(float x,float y)=>Mathf.Exp(-x*x-y*y);
        float Profile(float x,float y){
            int id=fighter.id;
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
        float Scan(float x,float y){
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
            x=Mathf.Clamp(x+80,0,159.99f);y=Mathf.Clamp(y+120,0,191.99f);
            int u=(int)x,v=(int)y,k=v*161+u;
            float Depth(short[] a,int i)=>.01f*Mathf.Lerp(Mathf.Lerp(a[i],a[i+1],x-u),Mathf.Lerp(a[i+161],a[i+162],x-u),y-v);
            float fitted=Depth(portraitDepth,k+portrait[fighter.id]*161*193);
            return Mathf.Lerp(Depth(facialDepth,k),fitted,fighter.id>=18?.88f:.74f);
        }
        // Refit the front shell only. The eye openings, corners of the
        // mouth and beard boundaries stay anchored to the original UVs.
        static readonly float[] noseWidth={1,.96f,1,1.03f,1,1,.94f,1.18f,1,1,1,1.12f,.96f,1,.98f,.97f,1,1.12f,.91f,1.14f};
        float CapturedDepth(float x,float y){
            float wing=BellCurve(x/24,(y+31)/26);
            float u=x*Mathf.Lerp(1,1/noseWidth[fighter.id],wing);
            float v=y+(fighter.id==18?-2:fighter.id==13?4:0)*BellCurve(x/28,(y+60)/21);
            return .72f*Scan(u,v)+.28f*Scan(-u,v);
        }
        void BindFace(List<Feature> list,int i,Vector3 p){
            if(fighter.id==10)return;
            float scale=(eyes.y-eyes.x)/64000;
            var mm=(p-eyePoint)/scale;
            float x=mm.x,y=mm.y,w=Mathf.Abs(x);
            if(w>75||y>32||y< -108||mm.z>36||mm.z< -41)return;
            float mask=Ramp(75,55,w)*Ramp(32,19,y)*Ramp(-108,-84,y)*Ramp(36,11,mm.z)*Ramp(-41,-31,mm.z);
            float h=Profile(x,y)*mask;
            float sx=(Profile(x+1,y)-Profile(x-1,y))*.5f*mask;
            float sy=(Profile(x,y+1)-Profile(x,y-1))*.5f*mask;
            float allow=Ramp(63,43,w)*Ramp(-97,-77,y)*Ramp(30,19,y);
            allow*=Ramp(3,11,Mathf.Sqrt((w-32)*(w-32)*.29f+y*y));
            allow*=1-.94f*BellCurve(x/23,(y+60)/5);
            if(fighter.id==1)allow*=Ramp(-17,-8,y);
            if(fighter.id==3||fighter.id==4||fighter.id==5||fighter.id==7||fighter.id==8||
               fighter.id==9||fighter.id==12||fighter.id==13||fighter.id==16)allow*=Ramp(-49,-31,y);
            if(fighter.id==3)allow*=Ramp(9,19,w);
            float depth=CapturedDepth(x,y);
            float fit=.72f*mask*allow*Ramp(32,13,Mathf.Abs(mm.z+depth));
            h+=fit*Mathf.Clamp(depth+mm.z-h,-10,10);
            // Reorient the normal toward the tangent plane of the scan.
            float dx=(CapturedDepth(x+2,y)-CapturedDepth(x-2,y))*.25f;
            float dy=(CapturedDepth(x,y+2)-CapturedDepth(x,y-2))*.25f;
            Vector3 scanned=new Vector3(dx,dy,-1).normalized;
            float lid=BellCurve((w-32)/13,(y-5)/4.5f)*mask;
            if(Mathf.Abs(h)+Mathf.Abs(sx)+Mathf.Abs(sy)+lid<.016f)return;
            list.Add(new Feature{vertex=i,offset=Vector3.back*(h*scale),
                normalDelta=new Vector3(-sx,-sy,0)*(.79f-fit)+(scanned-surfaceNormals[i])*fit,blink=new Vector3(0,-2.4f,-.73f)*(lid*scale)});
        }
        static long Pair(int a,int b)=>((long)Math.Min(a,b)<<32)|(uint)Math.Max(a,b);
        internal int PatchedLoops {get;private set;}
        // Only close isolated pinholes. Preserve intended openings at the
        // eyes, mouth, visor and collar, and never bridge distant UV islands.
        int[] PatchSkin(int[] index,int[] welded,Vector2[] uv){
            if(fighter.id==10)return index;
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
        void RefineMesh(){
            int n=rest.Length;
            var welded=new int[n];
            for(int i=0;i<n;i++)welded[i]=i;
            foreach(var pair in seams)welded[pair.x]=pair.y;
            var edges=new Dictionary<long,int>();
            var physical=new Dictionary<long,int>();
            var extra=new List<Split>();
            var fit=new List<int>();
            var contours=new List<Feature>();
            var uv=mesh.uv;
            var index=mesh.triangles;
            OriginalFaces=index.Length/3;
            index=PatchSkin(index,welded,uv);
            var faces=new List<int>(index.Length*2);
            int SplitEdge(int a,int b){
                long key=Pair(a,b);
                if(edges.TryGetValue(key,out int entry))return entry;
                int u=welded[a],v=welded[b];
                Vector3 center=(rest[u]+rest[v])*.5f;
                float y=center.y,x=Mathf.Abs(center.x);
                bool head=y>eyePoint.y-.177f&&x<.18f;
                bool arm=x>.225f&&y>1.13f&&y<1.53f;
                bool hinge=y>.326f&&y<.621f&&x<.26f;
                bool chest=x<.32f&&y>1.03f&&y<1.5f;
                if(!(head||arm||hinge||chest))return -1;
                var d=rest[v]-rest[u];
                float len=d.magnitude;
                if(len<(head?.0026f:arm?.009f:hinge?.017f:.021f)||len>.119f)return -1;
                long shape=Pair(u,v);
                // Texture seams need two UVs but one physical position. A
                // shared edge also uses the same split on both adjacent faces.
                int next=n+extra.Count;
                float agreement=Vector3.Dot(normal[u],normal[v]);
                float sag=.125f*Vector3.Dot(d,normal[v]-normal[u])*Ramp(.23f,.83f,agreement);
                float limit=head?.00185f:arm?.0031f:.0044f;
                if(!physical.TryGetValue(shape,out int source)){
                    source=next;
                    physical.Add(shape,next);
                    if(a!=u||b!=v)sag=0;
                }
                extra.Add(new Split{a=a,b=b,source=source,bulge=Mathf.Clamp(sag,-limit,limit)});
                edges.Add(key,next);
                return next;
            }
            void Tri(int a,int b,int c){faces.Add(a);faces.Add(b);faces.Add(c);}
            void Two(int a,int b,int c,int ab,int bc){
                Tri(ab,b,bc);
                if((rest[a]-(rest[b]+rest[c])*.5f).sqrMagnitude<(rest[c]-(rest[a]+rest[b])*.5f).sqrMagnitude){
                    Tri(a,ab,bc);Tri(a,bc,c);
                }else{Tri(a,ab,c);Tri(ab,bc,c);}
            }
            for(int j=0;j<index.Length;j+=3){
                int a=index[j],b=index[j+1],c=index[j+2];
                int ab=SplitEdge(a,b),bc=SplitEdge(b,c),ca=SplitEdge(c,a);
                if(ab>=0&&bc>=0&&ca>=0){Tri(a,ab,ca);Tri(ab,b,bc);Tri(ca,bc,c);Tri(ab,bc,ca);}
                else if(ab>=0&&bc>=0)Two(a,b,c,ab,bc);
                else if(bc>=0&&ca>=0)Two(b,c,a,bc,ca);
                else if(ca>=0&&ab>=0)Two(c,a,b,ca,ab);
                else if(ab>=0){Tri(a,ab,c);Tri(ab,b,c);}
                else if(bc>=0){Tri(b,bc,a);Tri(bc,c,a);}
                else if(ca>=0){Tri(c,ca,b);Tri(ca,a,b);}
                else Tri(a,b,c);
            }
            DrawFaces=faces.Count/3;
            splits=extra.ToArray();
            int count=n+splits.Length;
            surfacePoints=new Vector3[count];surfaceNormals=new Vector3[count];
            var colors=mesh.colors32;var field=new List<Vector4>(count);mesh.GetUVs(3,field);
            Array.Resize(ref uv,count);Array.Resize(ref colors,count);
            Array.Copy(rest,surfacePoints,n);Array.Copy(normal,surfaceNormals,n);
            for(int i=n;i<count;i++){
                var e=splits[i-n];int a=e.a,b=e.b;
                uv[i]=(uv[a]+uv[b])*.5f;
                field.Add((field[a]+field[b])*.5f);
                var c=Color32.Lerp(colors[a],colors[b],.5f);
                c.b=Math.Min(colors[a].b,colors[b].b);
                colors[i]=c;
                surfacePoints[i]=(rest[a]+rest[b])*.5f;
                surfaceNormals[i]=(normal[a]+normal[b]).normalized;
            }
            for(int i=0;i<count;i++){
                var p=surfacePoints[i];
                if(i<n&&Mathf.Abs(p.x)>.48f&&p.y>1.104f&&p.y<1.54f)fit.Add(i);
                if(p.y>eyePoint.y-.17f)BindFace(contours,i,p);
            }
            features=contours.ToArray();wrists=fit.ToArray();
            refined=new Mesh{name=fighter.title+" articulated surface"};
            if(count>65535)refined.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            refined.MarkDynamic();
            refined.vertices=surfacePoints;refined.normals=surfaceNormals;
            refined.uv=uv;refined.colors32=colors;
            refined.SetUVs(1,surfacePoints);refined.SetUVs(2,surfaceNormals);refined.SetUVs(3,field);
            refined.SetTriangles(faces,0,false);
            refined.bounds=new Bounds(Vector3.up,new Vector3(5,4,4));
        }
        void ResolveSurface(){
            int n=points.Length;
            Array.Copy(points,surfacePoints,n);Array.Copy(normals,surfaceNormals,n);
            // Tuck the open end of the sleeve inside the fitted bracer.
            // Work in the actual hand frame, including pronation on a cut.
            Matrix4x4 left=pose[bones],right=pose[bones+1];
            var invLeft=left.inverse;var invRight=right.inverse;
            foreach(int i in wrists){
                if(fighter.id==2)continue;
                bool l=rest[i].x>0;
                Vector3 p=(l?invLeft:invRight).MultiplyPoint3x4(points[i]);
                float radial=Mathf.Sqrt(p.x*p.x+p.y*p.y);
                float fit=Ramp(.116f,.077f,p.z)*Ramp(-.026f,.018f,p.z)*Ramp(.093f,.061f,radial);
                if(fit<=0)continue;
                float radius=Mathf.Lerp(.022f,.039f,Ramp(.028f,.062f,p.z));
                float scale=Mathf.Lerp(1,Mathf.Min(1,radius/Mathf.Max(.0001f,radial)),fit);
                p.x*=scale;p.y*=scale;
                var delta=(l?left:right).MultiplyPoint3x4(p)-points[i];
                surfacePoints[i]+=Vector3.ClampMagnitude(delta,.007f);
            }
            for(int j=0;j<splits.Length;j++){
                var e=splits[j];int i=n+j;
                var axis=(normals[e.a]+normals[e.b]).normalized;
                surfaceNormals[i]=axis.sqrMagnitude>.01f?axis:normals[e.a];
                surfacePoints[i]=e.source==i?(surfacePoints[e.a]+surfacePoints[e.b])*.5f+axis*e.bulge:surfacePoints[e.source];
            }
            var head=pose[headIndex];
            if(dynamicPose)head=skull*head;
            foreach(var f in features){
                surfacePoints[f.vertex]+=head.MultiplyVector(f.offset+f.blink*eyelids);
                surfaceNormals[f.vertex]=(surfaceNormals[f.vertex]+head.MultiplyVector(f.normalDelta)).normalized;
            }
            foreach(var pair in seams)surfacePoints[pair.x]=surfacePoints[pair.y];
            for(int i=0;i<splits.Length;i++)if(splits[i].source!=n+i)surfacePoints[n+i]=surfacePoints[splits[i].source];
        }
    }
}
