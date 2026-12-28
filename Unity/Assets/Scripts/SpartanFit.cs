using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;
namespace Gladiators {
    internal sealed partial class FighterView {
        // The UV layout never changes. Resolve each triangle's texture
        // orientation once. Rebuild tangent directions from current edges,
        // using the dominant orientation at shared mirrored UV boundaries.
        sealed class FittedTangents {
            struct Face {
                internal int a,b,c;
                internal float first,second,sign;
            }
            readonly Face[] faces;
            readonly float[] orientation;
            readonly Vector3[] sum;
            readonly Vector4[] tangent;
            readonly List<Vector3> buffer;
            internal FittedTangents(IList<Vector2> uv,IList<int> index){
                int count=uv.Count;
                faces=new Face[index.Count/3];
                orientation=new float[count];sum=new Vector3[count];tangent=new Vector4[count];
                buffer=new List<Vector3>(count);
                for(int i=0;i<faces.Length;i++){
                    int a=index[3*i],b=index[3*i+1],c=index[3*i+2];
                    var u=uv[b]-uv[a];var v=uv[c]-uv[a];
                    float det=u.x*v.y-u.y*v.x;
                    if(Mathf.Abs(det)<1e-12f)continue;
                    float sign=det<0?-1f:1f;
                    faces[i]=new Face{a=a,b=b,c=c,first=sign*v.y,second=-sign*u.y,sign=sign};
                    orientation[a]+=det;orientation[b]+=det;orientation[c]+=det;
                }
                for(int i=0;i<count;i++)orientation[i]=orientation[i]<0?-1:1;
            }
            internal void Update(Mesh mesh,Vector3[] points,Vector3[] normals=null){
                if(normals==null)mesh.GetNormals(buffer);
                Solve(points,normals);
                Publish(mesh);
            }
            internal void Publish(Mesh mesh)=>mesh.SetTangents(tangent);
            internal void Solve(Vector3[] points,Vector3[] normals){
                System.Array.Clear(sum,0,sum.Length);
                for(int i=0;i<faces.Length;i++){
                    ref var face=ref faces[i];
                    if(face.sign==0)continue;
                    var a=points[face.a];
                    // The UV determinant cancels the area weight.
                    var d=(points[face.b]-a)*face.first+(points[face.c]-a)*face.second;
                    if(orientation[face.a]==face.sign)sum[face.a]+=d;
                    if(orientation[face.b]==face.sign)sum[face.b]+=d;
                    if(orientation[face.c]==face.sign)sum[face.c]+=d;
                }
                for(int i=0;i<sum.Length;i++){
                    var n=normals==null?buffer[i]:normals[i];
                    if(n.sqrMagnitude<1e-9f)n=Vector3.up;
                    var t=sum[i]-n*Vector3.Dot(n,sum[i]);
                    if(t.sqrMagnitude<1e-20f)t=Vector3.Cross(Mathf.Abs(n.y)<.9f?Vector3.up:Vector3.right,n);
                    t*=1/Mathf.Sqrt(t.sqrMagnitude);
                    tangent[i]=new Vector4(t.x,t.y,t.z,orientation[i]);
                }
            }
        }
        // The visible foot conforms to the last at the heel, ball and toe.
        // Drives the ankle and greave from the same contact coordinates.
        sealed class FittedPart {
            internal readonly List<Vector3> rest=new List<Vector3>();
            internal readonly List<Vector2> chart=new List<Vector2>();
            internal readonly List<Color32> dye=new List<Color32>();
            internal readonly List<int> tri=new List<int>();
            internal Vector3[] position;
            internal Mesh surface;
            FittedTangents frame;
            internal void Patch(int n,int m,int type,System.Func<float,float,Vector3> point,bool reverse=false){
                for(int y=0;y<=m;y++)for(int x=0;x<=n;x++){
                    float u=x/(float)n,v=y/(float)m;
                    int k=rest.Count;rest.Add(point(u,v));chart.Add(new Vector2(u,v));
                    dye.Add(new Color32((byte)type,120,0,255));
                    if(y==0||x==0)continue;
                    int a=k-n-2,b=k-n-1,c=k-1;
                    if(reverse){tri.Add(a);tri.Add(k);tri.Add(b);tri.Add(a);tri.Add(c);tri.Add(k);}
                    else{tri.Add(a);tri.Add(b);tri.Add(k);tri.Add(a);tri.Add(k);tri.Add(c);}
                }
            }
            internal void Make(Transform root,string title,Material mat){
                surface=new Mesh{name=title};surface.MarkDynamic();
                position=rest.ToArray();
                surface.vertices=position;surface.SetUVs(0,chart);surface.SetColors(dye);
                surface.SetTriangles(tri,0,false);
                frame=new FittedTangents(chart,tri);
                surface.bounds=new Bounds(Vector3.up,Vector3.one*5);
                DesktopAssets.Part(root,title,surface,mat);
            }
            internal void Present(){
                surface.SetVertices(position);surface.RecalculateNormals();frame.Update(surface,position);
            }
        }
        readonly FittedPart[] sandals=new FittedPart[2];
        FittedPart mantleYoke;
        int collarIndex;
        readonly Vector3[] collarSeam=new Vector3[97];
        Transform suitRoot;
        Material soleSkin;
        Vector2[] solePattern;
        static float Angular(float turns)=>turns*2*Mathf.PI;
        void BuildFittings(){
            solePattern=shoes.uv;
            suitRoot=new GameObject("Spartan fitted parts").transform;
            suitRoot.SetParent(root,false);
            soleSkin=new Material(Resources.Load<Shader>("Hoplite"));
            soleSkin.SetTexture("_Chasing",DetailRoll());soleSkin.SetFloat("_Layer",5);
            for(int side=0;side<2;side++){
                var foot=sandals[side]=new FittedPart();
                float sign=side==0?-1:1;
                // Local coordinates use metres laterally and vertically, with a
                // longitudinal parameter from heel (0) to the tip of the sole (1).
                Vector3 Upper(float a,float t,float padding){
                    // Cross sections taken in the sculpt's sole frame.
                    float mid=Ramp(.39f,.62f,t);
                    float width=.034f+.011f*mid-.009f*Ramp(.37f,.18f,t);
                    float top=.048f+.058f*Ramp(.68f,.396f,t)+.008f*Ramp(.52f,.36f,t);
                    float x=Mathf.Sin(a),h=Mathf.Cos(a);
                    float y=Mathf.Lerp(.008f,top,(1+h)*.5f);
                    float offset=sign*(.0062f*Ramp(.23f,.48f,t)-.0014f);
                    return new Vector3(offset+x*(width+padding),y+h*padding,t);
                }
                // Paired thong over the forefoot, crossed instep straps and a
                // backstay. The cut edge of each band rolls back into the foot.
                foreach(int location in new[]{0,1,2,3}){
                    foot.Patch(36,9,1,(u,v)=>{
                        float a=Mathf.Lerp(-2.58f,2.58f,u);
                        float t=location==0?.705f:location==1?.523f+.114f*Mathf.Sin(a):
                            location==2?.551f-.109f*Mathf.Sin(a):.164f;
                        float z=t+(v-.5f)*(location==0?.103f:.065f);
                        return Upper(a,z,.0034f+(location==2?.0035f:0)+.0015f*Mathf.Sin(v*Mathf.PI));
                    },true);
                }
                for(int r=0;r<3;r++){
                    foot.Patch(44,8,5,(u,v)=>new Vector3(Mathf.Cos(Angular(u)),Mathf.Sin(Angular(u)),.129f+.119f*r+.084f*v+.021f*Mathf.Sin(Angular(u)+r)));
                }
                foot.Make(suitRoot,"Leather instep and ankle bindings",soleSkin);
            }
            mantleYoke=new FittedPart();
            // Separate neck and folded red wool shoulder yoke.
            mantleYoke.Patch(64,26,6,(u,v)=>new Vector3(Mathf.Sin(Angular(u)),Mathf.Cos(Angular(u)),v));
            mantleYoke.Patch(96,58,7,(u,v)=>new Vector3(Mathf.Sin(Angular(u)),Mathf.Cos(Angular(u)),v));
            // Fluted bronze pin with a central boss and turned wire rim.
            mantleYoke.Patch(80,23,8,(u,v)=>{
                float a=Angular(u),r=(1-v)*.0295f;
                float dome=.0023f+.0036f*Bell((v-.102f)/.061f)+.0025f*Bell((v-.65f)/.052f)
                    +.008f*Bell((v-1)/.265f)+.0016f*Mathf.Cos(16*a)*Bell((v-.389f)/.22f);
                return new Vector3(Mathf.Sin(a)*r,Mathf.Cos(a)*r,dome);
            });
            mantleYoke.Patch(64,5,8,(u,v)=>new Vector3(.0286f*Mathf.Sin(Angular(u)),.0286f*Mathf.Cos(Angular(u)),.003f-.039f*v));
            mantleYoke.Make(suitRoot,"Neck and draped chlamys",soleSkin);
        }
        struct FootFrame {
            public Vector3 heel,right,up,forward;
            public float length;
        }
        readonly FootFrame[] sandalFrame=new FootFrame[2];
        readonly float[] dorsum=new float[41];
        // Measure the moving instep after skinning. A strip may span several
        // cross sections while a toe flexes, so blend the two nearest profiles.
        void FitLeather(int side){
            var f=sandalFrame[side];var part=sandals[side];
            System.Array.Clear(dorsum,0,dorsum.Length);
            for(int i=0;i<sites.Length;i++){
                if(sites[i].a.id<20)continue;
                var d=muscle[side*sites.Length+i]-f.heel;
                float z=Vector3.Dot(d,f.forward)/f.length;
                float y=Vector3.Dot(d,f.up);
                if(z<.343f||z>.85f||y>.126f)continue;
                int j=Mathf.RoundToInt(z*40);
                dorsum[j]=Mathf.Max(dorsum[j],y);
            }
            float Top(int j){
                return (.5f*dorsum[j]+.25f*(dorsum[j-1]+dorsum[j+1]));
            }
            for(int i=0;i<part.position.Length;i++){
                var r=part.rest[i];
                if(part.dye[i].r!=1||r.z<.39f)continue;
                int j=Mathf.FloorToInt(r.z*40);
                float h=Mathf.Lerp(Top(j),Top(j+1),r.z*40-j);
                if(h<.018f)continue;
                float slope=Mathf.Max(0,Mathf.Cos((part.chart[i].x-.5f)*5.16f));
                float peak=.048f+.058f*Ramp(.68f,.396f,r.z)+.008f*Ramp(.52f,.36f,r.z);
                float adjust=Mathf.Clamp(h-peak,-.022f,.016f);
                part.position[i]+=f.up*(slope*adjust);
            }
            part.Present();
        }
        void PoseSandals(int side,Vector3 knee){
            Vector3 heel=Vector3.zero,ball=Vector3.zero,edge=Vector3.zero;
            int n=0,m=0;
            for(int j=0;j<shoePose.Length;j++){
                if(shoeSides[j]!=side)continue;
                float t=solePattern[j].y;
                if(t<.135f){heel+=shoePose[j];n++;}
                if(t>.854f){ball+=shoePose[j];m++;}
            }
            heel/=Mathf.Max(1,n);ball/=Mathf.Max(1,m);
            var forward=(ball-heel).normalized;
            // Cancel translation before fitting the lateral axis.
            for(int j=0;j<shoePose.Length;j++)
                if(shoeSides[j]==side)edge+=(shoePose[j]-heel)*solePattern[j].x;
            var right=Vector3.ProjectOnPlane(edge,forward).normalized;
            if(right.sqrMagnitude<.1f)right=Vector3.Cross(forward,Vector3.up).normalized;
            var up=Vector3.Cross(right,forward).normalized;
            if(up.y<0&&!support[side].sweeping){up=-up;right=-right;}
            float length=Mathf.Clamp(Vector3.Distance(heel,ball)/.844f,.212f,.31f);
            var basePoint=heel-forward*(length*.063f)-up*.011f;
            // Follow the actual raised toe bed, including the sole flex in
            // the swing phase. Use the leather crown in the ball region.
            float bed=-.04f;
            for(int j=0;j<shoePose.Length;j++){
                if(shoeSides[j]!=side||solePattern[j].y<.795f||solePattern[j].y>.93f)continue;
                bed=Mathf.Max(bed,Vector3.Dot(shoePose[j]-basePoint,up));
            }
            float seat=Mathf.Clamp(bed-.015f,-.009f,.006f);
            SeatFoot(side,basePoint,forward,up,length,seat);
            var ankle=articulatedAnkle[side];
            var shin=Vector3.Lerp(ankle,knee,.395f);
            var axis=(shin-ankle).normalized;
            var across=Vector3.ProjectOnPlane(right,axis).normalized;
            var face=Vector3.Cross(axis,across);
            var foot=sandals[side];
            for(int i=0;i<foot.position.Length;i++){
                var p=foot.rest[i];byte region=foot.dye[i].r;
                if(region<4){
                    var pt=basePoint+forward*(length*p.z)+right*p.x+up*(p.y+seat*Ramp(.56f,.82f,p.z));
                    pt.y=Mathf.Max(soleCenters[side].y+.003f,pt.y);
                    foot.position[i]=pt;
                }else{
                    float r=.030f+.005f*Bell((p.z-.165f)/.139f)+.015f*Ramp(.46f,1,p.z);
                    float bone=Bell((p.z-.265f+.068f*p.x)/.085f)*Mathf.Abs(p.x);
                    r+=.0047f*bone+.0021f*Bell((p.x+.19f)/.19f)*Mathf.Max(0,p.y)-.0024f*Bell((p.z-.48f)/.18f);
                    var offset=face*(.0042f*Bell((p.z-.22f)/.26f)-.0045f*Ramp(.57f,1,p.z));
                    if(region==5)r+=.0031f+.0012f*Mathf.Sin(foot.chart[i].y*Mathf.PI);
                    foot.position[i]=Vector3.Lerp(ankle,shin,p.z)+offset+r*(across*p.x+face*p.y*1.06f);
                }
            }
            sandalFrame[side]=new FootFrame{heel=basePoint,right=right,up=up,forward=forward,length=length};
        }
        struct Gather { internal float start,end,reach,k,up,outward; internal bool clasp; }
        Gather[] collarPattern;
        readonly Vector3[] collarDirections=new Vector3[97];
        void PoseCollar(){
            var center=(armRoots[0]+armRoots[1])*.5f;
            var top=heroHead.localPosition+heroHead.localRotation*new Vector3(0,-.057f,.014f);
            var across=(armRoots[1]-armRoots[0]).normalized;
            var vertical=(top-center).normalized;
            if(vertical.sqrMagnitude<.15f||vertical.y<.12f)vertical=Vector3.up;
            vertical=Vector3.ProjectOnPlane(Vector3.Lerp(vertical,Vector3.up,.51f),across).normalized;
            var front=Vector3.Cross(vertical,across).normalized;
            var pivot=Vector3.Lerp(center,top,.62f);
            // Sew the drape onto the final animated neckline, including
            // the twist of the breastplate relative to the head.
            var neckCenter=Vector3.zero;
            for(int j=0;j<96;j++){
                var edge=clothVertices[collarIndex+j];
                collarSeam[j]=edge;
                neckCenter+=edge;
            }
            neckCenter/=96;
            collarSeam[96]=collarSeam[0];
            // The selector's brooch sits on the inner fold, just to the
            // wearer's right of the sternum. Keep gathers and pin coincident.
            const int pin=91;
            var pinOut=Vector3.ProjectOnPlane(collarSeam[pin]-neckCenter,vertical).normalized;
            var pinSide=Vector3.ProjectOnPlane(collarSeam[pin+2]-collarSeam[pin-2],vertical).normalized;
            var outAxis=Vector3.Cross(pinSide,vertical).normalized;
            if(Vector3.Dot(outAxis,pinOut)<0)outAxis=-outAxis;
            var pinAt=collarSeam[pin]+pinOut*.034f-vertical*.006f;
            var yoke=mantleYoke;
            bool cutPattern=collarPattern==null;
            if(cutPattern)collarPattern=new Gather[yoke.position.Length];
            for(int j=0;j<97;j++)collarDirections[j]=Vector3.ProjectOnPlane(collarSeam[j]-neckCenter,vertical).normalized;
            for(int i=0;i<yoke.position.Length;i++){
                var p=yoke.rest[i];float t=p.z;
                if(yoke.dye[i].r==6){
                    float tendon=Bell((Mathf.Abs(p.x)-(.32f+.48f*t))/.159f);
                    float r=.059f+.036f*Bell((t-.31f)/.32f)+.004f*tendon+.005f*Bell((t-.54f)/.095f)*Bell(p.x/.24f);
                    yoke.position[i]=Vector3.Lerp(center-vertical*.052f,top,t)+r*(p.x*across+p.y*front);
                }else if(yoke.dye[i].r==7){
                    int j=Mathf.RoundToInt(yoke.chart[i].x*96);
                    var edge=collarSeam[j];var radial=collarDirections[j];
                    // Cloth coordinates are fixed, while the actual shoulder,
                    // seam, pin and moving fold axes are evaluated every pose.
                    ref var pattern=ref collarPattern[i];
                    if(cutPattern){
                        float a=yoke.chart[i].x*2*Mathf.PI;
                        float lateral=Mathf.Sin(a);
                        float separation=Mathf.DeltaAngle(360f*pin/96,360f*j/96);
                        float clasp=Bell(separation/19f);
                        float frontFall=Bell(Mathf.DeltaAngle(0,360f*j/96f)/49f);
                        float rise=Mathf.Sin(Mathf.PI*t);
                        float reach=Mathf.Pow(lateral,6);
                        float draw=1f-.42f*clasp;
                        float phase=2*Mathf.PI*(3.25f*t+.17f*Mathf.Sin(3*a+t)+.096f*Mathf.Sin(6*a-2*t)+.33f*clasp);
                        float ripple=Mathf.Sin(phase)+.37f*Mathf.Sin(2*phase+.74f)+.13f*Mathf.Sin(4*phase-.63f);
                        float lip=Bell((t-.947f)/.035f);
                        pattern=new Gather{
                            start=.024f+.008f*Mathf.Sin(2*a),
                            end=.009f+.032f*frontFall+.022f*reach,
                            reach=.015f+.044f*reach+.009f*clasp+.017f*frontFall,
                            k=t*(1.68f-.68f*t),clasp=Mathf.Abs(separation)<37,
                            up=rise*(.043f+.0124f*draw*ripple-.032f*frontFall+.011f*reach)+.006f*lip,
                            outward=rise*(.019f+.012f*draw*ripple+.021f*reach+.015f*frontFall)+.006f*lip
                        };
                    }
                    var start=pivot+radial*.054f+vertical*pattern.start;
                    var end=edge-vertical*pattern.end+radial*pattern.reach;
                    yoke.position[i]=Vector3.Lerp(start,end,pattern.k)+vertical*pattern.up+radial*pattern.outward;
                    // Compress all layers under the brooch face. The cloth
                    // can slide past its rim as the shoulder tilts.
                    if(pattern.clasp){
                        var offset=yoke.position[i]-pinAt;
                        float x=Vector3.Dot(offset,pinSide),y=Vector3.Dot(offset,vertical);
                        float caught=Ramp(.054f,.035f,Mathf.Sqrt(x*x+y*y));
                        float depth=Vector3.Dot(offset,outAxis);
                        yoke.position[i]-=outAxis*(caught*Mathf.Max(0,depth+.003f));
                    }
                }else{
                    yoke.position[i]=pinAt+(pinSide*p.x+vertical*p.y)*1.13f+outAxis*p.z;
                }
            }
            yoke.Present();
        }
        void ReleaseFittings(){
            foreach(var f in sandals)if(f!=null)Object.Destroy(f.surface);
            if(mantleYoke!=null)Object.Destroy(mantleYoke.surface);
            if(soleSkin)Object.Destroy(soleSkin);
        }
    }
}
