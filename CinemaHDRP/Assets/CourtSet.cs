using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using Object = UnityEngine.Object;

namespace Gladiators {
    // A free standing set. The orbit, the windows of the upper gallery and
    // the mountain skyline are geometry, including in reflection captures.
    internal static class CourtSet {
        internal static GameObject Create() => new Court().Build();
        static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
        const float Tau=2*Mathf.PI;
        static Vector3 Ring(float angle)=>X*Mathf.Cos(angle)+Z*Mathf.Sin(angle);

        // Bake by finish and by elevation so the camera can cull the wall
        // behind it. Hard edges and dimensions in metres keep the parquet,
        // red lacquer and stone textures continuous along each beam.
        sealed class Batch {
            readonly List<Vector3> points=new List<Vector3>();
            readonly List<Vector2> tex=new List<Vector2>();
            readonly List<int> indices=new List<int>();
            public void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float scale){
                int n=points.Count;
                points.Add(a);points.Add(b);points.Add(c);
                float u=(b-a).magnitude*scale,v=(d-a).magnitude*scale;
                tex.Add(Vector2.zero);tex.Add(new Vector2(u,0));
                indices.Add(n);indices.Add(n+1);indices.Add(n+2);
                // End caps, gables and crown tips converge to one vertex.
                // Use an actual triangle with a nonsingular UV frame.
                if(d==a||d==c){
                    tex.Add(new Vector2(u*.5f,(c-a).magnitude*scale));
                    return;
                }
                points.Add(d);tex.Add(new Vector2(u,v));tex.Add(new Vector2(0,v));
                indices.Add(n);indices.Add(n+2);indices.Add(n+3);
            }
            public void Submit(Material mat,Transform parent){
                var mesh=new Mesh{name=mat.name};
                if(points.Count>65534)mesh.indexFormat=IndexFormat.UInt32;
                mesh.SetVertices(points);mesh.SetUVs(0,tex);mesh.SetTriangles(indices,0);
                mesh.RecalculateNormals();mesh.RecalculateTangents();
                var obj=new GameObject(mat.name);
                obj.transform.SetParent(parent,false);
                obj.AddComponent<MeshFilter>().sharedMesh=mesh;
                var render=obj.AddComponent<MeshRenderer>();
                render.sharedMaterial=mat;
                if(mat.GetColor("_EmissiveColor").maxColorComponent>0)render.shadowCastingMode=ShadowCastingMode.Off;
                mesh.UploadMeshData(true);
            }
        }

        sealed class Court {
            readonly GameObject root=new GameObject("Jade Gate | Hall of the eastern watch");
            readonly Dictionary<Material,Batch> groups=new Dictionary<Material,Batch>();
            readonly System.Random rand=new System.Random(361);
            readonly Shader lit=Shader.Find("HDRP/Lit");
            Transform section;
            Material paving,stone,red,wood,bronze,gold,jade,tile,ridge,lacquer,ivory,silk,fire,window,enamel,cord;
            Material[] leaves,crags;
            float Noise(float min,float max)=>Mathf.Lerp(min,max,(float)rand.NextDouble());
            Texture2D Read(string key,bool linear=false,bool keep=false){
                var raw=Resources.Load<TextAsset>("Stages/"+key);
                if(!raw)return null;
                var tex=new Texture2D(2,2,TextureFormat.RGB24,true,linear){
                    name=key,wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear,anisoLevel=8
                };
                if(!tex.LoadImage(raw.bytes,!keep))throw new InvalidOperationException(key);
                Resources.UnloadAsset(raw);
                return tex;
            }
            Material Finish(string name,string hex,float smooth,float metal=0,Texture map=null,float nits=0){
                if(!lit)throw new InvalidOperationException("The Jade Gate set requires HDRP/Lit");
                ColorUtility.TryParseHtmlString("#"+hex,out var dye);
                var m=new Material(lit){name=name};
                m.SetColor("_BaseColor",dye);m.SetFloat("_Metallic",metal);m.SetFloat("_Smoothness",smooth);
                if(map)m.SetTexture("_BaseColorMap",map);
                if(nits>0){
                    m.SetColor("_EmissiveColor",dye.linear*nits);
                    m.SetFloat("_EmissiveExposureWeight",1);
                    m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.RealtimeEmissive;
                }
                HDMaterial.ValidateMaterial(m);
                return m;
            }
            // Reuse the tangent XY already supplied with the scans. The
            // nearest beams and plinths are several metres outside the ring.
            // Keep one shared 1K normal map per scan, with filtered mips.
            void Relief(string key,params (Material surface,float scale)[] coats){
                var source=Read(key+"_n",true,true);
                if(!source)return;
                int mip=source.mipmapCount>1?1:0;
                var normal=new Texture2D(Math.Max(1,source.width>>mip),Math.Max(1,source.height>>mip),
                    TextureFormat.RGBA32,true,true) {
                    name=key+" relief",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear,anisoLevel=8
                };
                normal.SetPixels32(source.GetPixels32(mip));
                normal.Apply(true,true);
                Object.Destroy(source);
                foreach(var coat in coats){
                    coat.surface.SetTexture("_NormalMap",normal);
                    coat.surface.SetFloat("_NormalScale",coat.scale);
                    HDMaterial.ValidateMaterial(coat.surface);
                }
            }
            void Finishes(){
                var plank=Read("weathered_planks");var granite=Read("stone_floor");
                paving=Finish("Rain on basalt","919CAC",.64f,0,Read("grassy_cobblestone"));
                var nr=Read("grassy_cobblestone_n",true,true);
                if(nr){
                    // The source contains OpenGL tangent XY and roughness in B.
                    // HDRP's mask uses A for smoothness, R for metallic, G for AO.
                    var values=nr.GetPixels32(1);
                    int w=nr.width/2,h=nr.height/2;
                    var mask=new Texture2D(w,h,TextureFormat.RGBA32,true,true){
                        name="Wet mortar and dry crowns",filterMode=FilterMode.Trilinear,anisoLevel=8
                    };
                    for(int i=0;i<values.Length;i++){
                        var p=values[i];
                        int slope=Math.Abs(p.r-128)+Math.Abs(p.g-128);
                        byte smooth=(byte)Mathf.Clamp(218-(p.b*4/10)-slope/3,88,194);
                        values[i]=new Color32(0,255,255,smooth);
                    }
                    mask.SetPixels32(values);mask.Apply(true,true);nr.Apply(false,true);
                    paving.SetTexture("_NormalMap",nr);paving.SetFloat("_NormalScale",.53f);
                    paving.SetTexture("_MaskMap",mask);
                    HDMaterial.ValidateMaterial(paving);
                }
                stone=Finish("Cut limestone","B0B6B8",.37f,0,granite);
                wood=Finish("Smoked cedar","6F4530",.44f,0,plank);
                red=Finish("Cinnabar painted cedar","D6482A",.55f,0,plank);
                lacquer=Finish("Lacquer panels","5E1717",.53f);
                bronze=Finish("Oxidized bronze","665340",.46f,.64f);
                gold=Finish("Worn gilding","D99C4D",.44f,.76f);
                tile=Finish("Celadon clay","17373E",.62f,.09f);
                ridge=Finish("Glazed half round","295958",.54f,.10f);
                jade=Finish("Carved jade","1F6B5F",.57f,.12f);
                ivory=Finish("Plaster","C3B397",.24f,0,granite);
                silk=Finish("Saffron ribbed silk","FF6027",.42f,0,null,258);
                fire=Finish("Lantern paper","FFAE59",.48f,0,null,525);
                enamel=Finish("Kingfisher inlay","15616A",.73f,.23f);
                cord=Finish("Knotted silk","9C181B",.39f,0,plank);
                window=Finish("Paper screens","FFAE66",.22f,0,null,74);
                Relief("weathered_planks",(wood,.38f),(red,.175f),(lacquer,.071f));
                Relief("stone_floor",(stone,.47f),(ivory,.149f));
                leaves=new[]{
                    Finish("Deep pine","132B20",.28f),Finish("Winter needles","355334",.35f),Finish("Bright tips","74813E",.31f),
                    Finish("Dark maple","772116",.29f),Finish("Autumn maple","CE441C",.34f),Finish("Red gold","ED8026",.33f)
                };
                foreach(var m in leaves){
                    m.SetFloat("_DoubleSidedEnable",1);
                    m.SetFloat("_DoubleSidedNormalMode",1);
                    HDMaterial.ValidateMaterial(m);
                }
                crags=new[]{Finish("Foothills","263847",.19f),Finish("Distant ridge","42566B",.16f),Finish("High peaks","637A8E",.22f)};
            }
            void Begin(string name,Vector3 at,float turn=0){
                if(section)foreach(var pair in groups)pair.Value.Submit(pair.Key,section);
                groups.Clear();
                if(name==null)return;
                section=new GameObject(name).transform;
                section.SetParent(root.transform,false);
                section.SetLocalPositionAndRotation(at,Quaternion.Euler(0,turn,0));
            }
            void Quad(Material m,Vector3 a,Vector3 b,Vector3 c,Vector3 d,float density=.64f){
                if(!groups.TryGetValue(m,out var batch))groups[m]=batch=new Batch();
                batch.Face(a,b,c,d,density);
            }
            void Block(Material m,Vector3 p,Vector3 x,Vector3 y,Vector3 z){
                void Face(Vector3 n,Vector3 u,Vector3 v){
                    Quad(m,p+n-u-v,p+n+u-v,p+n+u+v,p+n-u+v);
                    Quad(m,p-n+u-v,p-n-u-v,p-n-u+v,p-n+u+v);
                }
                Face(x,y,z);Face(y,z,x);Face(z,x,y);
            }
            void Box(Material m,Vector3 p,float width,float h,float depth)=>Block(m,p,.5f*width*X,.5f*h*Y,.5f*depth*Z);
            void Rod(Material mat,Vector3 a,Vector3 b,float r,float end,int steps=8){
                var along=(b-a).normalized;
                var u=Vector3.Cross(along,Mathf.Abs(along.y)>.98f?X:Y).normalized;
                var v=Vector3.Cross(along,u);
                var prev=u;
                for(int i=1;i<=steps;i++){
                    float t=Tau*i/steps;
                    var next=u*Mathf.Cos(t)+v*Mathf.Sin(t);
                    Quad(mat,a+prev*r,a+next*r,b+next*end,b+prev*end);
                    if(steps>=7&&end>.0005f)Quad(mat,b,b+prev*end,b+next*end,b);
                    prev=next;
                }
            }
            void Band(Material m,Vector3 p,float r,float h,int n=12)=>Rod(m,p-Y*(h*.5f),p+Y*(h*.5f),r,r,n);
            void Warm(Vector3 p){
                var lamp=new GameObject("Amber spill");
                lamp.transform.SetParent(section,false);lamp.transform.localPosition=p;
                var l=lamp.AddComponent<Light>();
                l.type=LightType.Point;
                if(!lamp.TryGetComponent<HDAdditionalLightData>(out _))lamp.AddComponent<HDAdditionalLightData>();
                l.color=new Color(1,.56f,.24f);l.range=5.8f;l.shadows=LightShadows.None;
                l.lightUnit=LightUnit.Candela;l.intensity=168;
            }
            // The raised inlay is fine enough to catch a travelling highlight
            // on a dolly shot. All pieces batch into the existing section.
            void Lotus(Vector3 p,float r,int count){
                Vector3 Petal(float a)=>X*Mathf.Cos(a)+Y*Mathf.Sin(a);
                Rod(bronze,p,p-.08f*r*Z,r,r*.975f,20);
                Rod(enamel,p-.08f*r*Z,p-.115f*r*Z,r*.91f,r*.88f,20);
                var centre=p-.13f*r*Z;
                for(int i=0;i<count;i++){
                    float a=Tau*i/count;
                    Vector3 dir=Petal(a),across=Petal(a+Tau/4);
                    var top=centre+dir*(.84f*r);
                    var foot=centre+dir*(.20f*r);
                    var mid=centre+dir*(.48f*r)-Z*(.095f*r);
                    var dx=across*(r*.19f);
                    Quad(gold,foot,mid+dx,top,mid-dx);
                    Rod(bronze,foot,mid,.022f*r,.021f*r,4);
                }
                Rod(gold,centre,centre-Z*.23f*r,r*.23f,r*.135f,10);
            }
            void Hanging(Vector3 top,float s,bool light){
                var p=top-.51f*s*Y;
                Rod(wood,top,p+Y*(.22f*s),.018f,.018f,5);
                Band(bronze,p+.275f*s*Y,.119f*s,.07f*s);
                Band(gold,p+.245f*s*Y,.141f*s,.022f*s);
                float rr=.128f;
                for(int k=-3;k<3;k++){
                    float next=.128f+.096f*(1-(k+1)*(k+1)/9f);
                    var lo=p+Y*(k*.081f*s);var hi=lo+Y*(.081f*s);
                    Rod(k==-1||k==0?fire:silk,lo,hi,rr*s,next*s,16);
                    Band(lacquer,lo,rr*s+.002f,.006f*s,16);
                    rr=next;
                }
                Band(gold,p-.255f*s*Y,.146f*s,.023f*s);
                Band(bronze,p-.29f*s*Y,.111f*s,.052f*s);
                for(int i=0;i<12;i++){
                    Vector3 radial=Ring(i*Tau/12);
                    var a=p+(radial*.129f-.242f*Y)*s;
                    for(int k=-2;k<=3;k++){
                        var b=p+(radial*(.13f+.096f*(1-k*k/9f))+Y*(.081f*k))*s;
                        Rod(i%3==0?gold:cord,a,b,.004f*s,.004f*s,4);a=b;
                    }
                }
                var knot=p-Y*(.39f*s);
                Rod(cord,p-Y*(.31f*s),knot,.013f*s,.014f*s);
                Band(gold,knot,.029f*s,.025f*s);
                for(int j=0;j<9;j++){
                    Vector3 d=Ring(j*Tau/9);
                    var end=knot+s*(.056f*d-Y*(.173f+.031f*Mathf.Sin(j*2.3f))+.019f*X);
                    Rod(j%4==0?red:cord,knot+.015f*d*s,end,.007f*s,.012f*s,5);
                }
                if(light)Warm(p-.12f*Z);
            }
            void Beacon(Vector3 p){
                Box(stone,p+.077f*Y,.59f,.154f,.59f);
                Box(stone,p+.195f*Y,.48f,.082f,.48f);
                Rod(stone,p+.21f*Y,p+.77f*Y,.191f,.126f);
                Band(bronze,p+.7f*Y,.148f,.052f);
                Box(stone,p+.82f*Y,.49f,.124f,.49f);
                Box(gold,p+.896f*Y,.45f,.024f,.45f);
                Box(fire,p+1.12f*Y,.337f,.428f,.337f);
                for(int a=-1;a<=1;a+=2)for(int b=-1;b<=1;b+=2)
                    Box(wood,p+1.12f*Y+new Vector3(.17f*a,0,.17f*b),.037f,.45f,.037f);
                for(int i=0;i<3;i++)Box(bronze,p+(1.005f+.108f*i)*Y,.352f,.014f,.352f);
                Box(tile,p+1.372f*Y,.535f,.088f,.535f);
                Box(gold,p+1.417f*Y,.488f,.014f,.488f);
                Rod(tile,p+1.43f*Y,p+1.637f*Y,.362f,.087f,8);
                Band(gold,p+1.67f*Y,.045f,.09f);
                Warm(p+.99f*Y-.18f*Z);
            }
            // Two swept roof sheets meet at a ridge. Each ceramic rib
            // follows the same curved profile all the way to its end cap.
            void Roof(Vector3 p,float width,float depth,float rise,int ribs,bool close){
                int rows=close?6:3;
                for(int sign=-1;sign<=1;sign+=2){
                    Vector3 At(float u,float t){
                        float rim=u*u*u*u;
                        float f=1-t;
                        return p+new Vector3(u*width*(1-.253f*t),
                            rise*(.36f*t+.64f*t*t+.25f*rim*(1+f*f)),depth*f*sign);
                    }
                    for(int i=0;i<ribs;i++){
                        float u=2f*i/ribs-1,v=2f*(i+1)/ribs-1;
                        var e=At(u,0);var h=At(v,0);
                        Quad(wood,e,h,h-.145f*Y,e-.145f*Y);
                        Quad(wood,h,e,e-.145f*Y,h-.145f*Y);
                        Rod(gold,e-.114f*Y,h-.114f*Y,.016f,.016f,5);
                        if(close)Rod(gold,e,e+.073f*sign*Z,.052f,.052f,10);
                        for(int j=0;j<rows;j++){
                            float t=(float)j/rows,t2=(j+1f)/rows;
                            var a=At(u,t);var b=At(u,t2);var c=At(v,t2);var d=At(v,t);
                            Quad(tile,a,b,c,d);Quad(tile,d,c,b,a);
                            if(close||i%2==0){
                                Rod(ridge,a,b,.046f,.043f,5);
                                if(close&&j!=0)Rod(tile,a+Y*.016f,d+Y*.016f,.013f,.013f,4);
                            }
                        }
                    }
                    for(int side=-1;side<=1;side+=2){
                        for(int j=0;j<rows;j++){
                            var a=At(side,(float)j/rows);var b=At(side,(j+1f)/rows);
                            Rod(jade,a,b,.093f,.09f);Rod(gold,a+Y*.08f,b+Y*.08f,.024f,.024f,5);
                            var m=p+side*X*width*.742f;
                            Quad(wood,a,b,m,m);Quad(wood,b,a,m,m);
                        }
                        var corner=At(side,0);
                        var claw=corner+X*side*.177f+Y*.18f+Z*sign*.202f;
                        Rod(jade,corner,claw,.113f,.069f);
                        Rod(gold,claw,claw+Y*.268f,.078f,.004f);
                        if(close){
                            var tail=corner-.51f*Y;
                            Rod(bronze,corner,tail,.014f,.014f,5);
                            Rod(bronze,tail,tail-.16f*Y,.054f,.106f);
                            Band(gold,tail-.167f*Y,.113f,.024f);
                        }
                    }
                }
                for(int i=-12;i<12;i++){
                    Vector3 Peak(float u)=>p+new Vector3(u*width*.747f,rise*(1+.25f*u*u*u*u),0);
                    var a=Peak(i/12f);var b=Peak((i+1)/12f);
                    Rod(jade,a,b,.136f,.136f);Rod(gold,a+Y*.115f,b+Y*.115f,.041f,.041f);
                    if(i==-12||i==11){
                        var end=i<0?a:b;
                        Rod(bronze,end,end+Y*.33f,.167f,.112f);
                        Rod(gold,end+Y*.33f,end+Y*.76f+Mathf.Sign(i)*X*.24f,.123f,.003f);
                    }
                }
            }
            void Screen(Vector3 p,float w,float h,bool lit){
                Box(lit?window:ivory,p,w,h,.067f);
                for(int k=-4;k<=4;k++)Box(wood,p+X*(w*k/8f)-.045f*Z,.028f,h,.034f);
                for(int k=-2;k<=2;k++)Box(wood,p+Y*(k*h/4)-.05f*Z,w,.037f,.043f);
                for(int sign=-1;sign<=1;sign+=2){
                    Box(lacquer,p+sign*X*.5f*w-.058f*Z,.114f,h+.12f,.105f);
                    Box(red,p+sign*Y*.5f*h-.065f*Z,w+.21f,.084f,.14f);
                    // Paired narrow muntins and a continuous lozenge lattice
                    // catch fine highlights at the top and foot of each screen.
                    var border=p+sign*Y*.387f*h-.089f*Z;
                    Box(wood,border,w,.021f,.031f);
                    Box(gold,border+sign*Y*.019f-.012f*Z,w,.008f,.014f);
                    if(w>1.6f){
                        for(int n=0;n<8;n++){
                            var centre=border+(n-3.5f)*X*w*.125f+sign*Y*.046f*h;
                            var dx=X*w*.044f;var dy=Y*h*.045f;
                            Rod(wood,centre-dx,centre+dy,.011f,.011f,4);
                            Rod(wood,centre+dy,centre+dx,.011f,.011f,4);
                            Rod(wood,centre+dx,centre-dy,.011f,.011f,4);
                            Rod(wood,centre-dy,centre-dx,.011f,.011f,4);
                        }
                    }
                }
            }
            void Pillar(Vector3 p,float h,float r){
                Box(stone,p+.107f*Y,r*3.02f,.214f,r*3.02f);
                Band(stone,p+.279f*Y,r*1.37f,.146f);
                Rod(red,p+.35f*Y,p+h*Y,r,r*.89f,16);
                foreach(float t in new[]{.377f,.54f,h-.42f,h-.26f}){
                    Band(bronze,p+t*Y,r*1.068f,.119f,16);
                    Band(gold,p+t*Y,r*1.083f,.021f,16);
                }
                var top=p+h*Y;
                for(int k=0;k<4;k++){
                    var mat=k%2==0?jade:red;
                    float reach=r*(2.54f+k*1.73f);
                    Box(mat,top+k*.108f*Y,reach,.112f,r*1.77f);
                    Box(mat,top+(k+.46f)*.108f*Y,r*1.35f,.116f,reach*.88f);
                    for(int side=-1;side<=1;side+=2)
                        Box(gold,top+k*.108f*Y+side*X*reach*.42f,.046f,.116f,r*1.84f);
                }
            }
            void Medallion(Vector3 p,float r){
                Rod(bronze,p,p-Z*.03f,r,r,24);
                Rod(gold,p-Z*.03f,p-Z*.06f,r*.83f,r*.79f,24);
                // The heavy ring is captive in a bronze staple, with a
                // porcelain button below and a petalled border on the boss.
                var eye=p+.33f*r*Y;
                foreach(int sign in new[]{-1,1}){
                    var foot=eye+sign*.19f*r*Y;
                    Rod(bronze,foot-.049f*Z,foot-.712f*r*Z,.073f*r,.077f*r,8);
                }
                Rod(bronze,eye+(.19f*Y-.712f*Z)*r,eye-(.19f*Y+.712f*Z)*r,.078f*r,.078f*r,8);
                var hub=p-.128f*r*Y;
                Rod(bronze,hub-.056f*Z,hub-.071f*Z,.229f*r,.213f*r,12);
                Rod(enamel,hub-.071f*Z,hub-.081f*Z,.181f*r,.126f*r,12);
                for(int j=0;j<12;j++){
                    float a=(j+.5f)*Tau/12;
                    var spoke=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0)*r;
                    var side=Vector3.Cross(spoke,Z);
                    var centre=p+.597f*spoke-.0609f*Z;
                    Quad(j%2==0?enamel:bronze,centre-.144f*spoke,centre-.087f*side,
                        centre+.144f*spoke,centre+.087f*side);
                }
                for(int i=0;i<16;i++){
                    Vector3 On(float a)=>p+new Vector3(Mathf.Cos(a),Mathf.Sin(a)-.67f,-.53f)*r;
                    Rod(gold,On(Tau*i/16),On(Tau*(i+1)/16),.122f*r,.122f*r,6);
                }
            }
            // A raised, right-to-left seal over the two door leaves: 玉門.
            void Inscription(Vector3 p){
                Box(gold,p,2.47f,.96f,.137f);Box(jade,p-.084f*Z,2.37f,.868f,.053f);
                void Line(float x,float y,float u,float v){
                    Vector3 Dot(float a,float b)=>p+new Vector3(a,b,-.144f);
                    Rod(gold,Dot(x,y),Dot(u,v),.037f,.027f,7);
                }
                Line(.22f,.271f,.9f,.271f);Line(.27f,.018f,.85f,.018f);Line(.17f,-.26f,.95f,-.26f);
                Line(.56f,.27f,.56f,-.26f);Line(.72f,-.05f,.84f,-.17f);
                for(int s=-1;s<=1;s+=2){
                    float a=-.56f+s*.338f,b=-.56f+s*.083f;
                    Line(a,.292f,a,-.32f);Line(b,.288f,b,-.018f);
                    for(int i=0;i<3;i++)Line(a,.28f-.14f*i,b,.28f-.14f*i);
                }
                Line(-.224f,-.32f,-.345f,-.272f);
            }
            void Hall(Vector3 p,bool main,bool tower){
                // Stone podium and vermilion steps. The opening between the
                // central columns is deep enough for a tracking shot inside.
                int bays=main?3:2;
                float w=bays*2.48f;
                for(int h=0;h<4;h++){
                    float step=h*.149f;
                    Box(stone,p+new Vector3(0,step+.064f,1.02f),w*2+.55f-step,.154f,5.76f-step*3);
                    Box(bronze,p+new Vector3(0,step+.079f,-1.859f+step*1.5f),w*2+.55f-step,.028f,.037f);
                }
                var zero=p+.574f*Y;
                Box(lacquer,zero+new Vector3(0,1.62f,2.13f),w*2,3.24f,2.75f);
                Box(wood,zero+new Vector3(0,3.14f,.75f),w*2+.92f,.21f,4.65f);
                for(int i=-bays;i<=bays;i++){
                    if(i==0)continue;
                    float x=(i-.5f*Mathf.Sign(i))*2.48f;
                    var pillar=zero+x*X;
                    Pillar(pillar,2.69f,.184f);
                    Pillar(pillar+3.17f*Z,2.69f,.158f);
                    if(Mathf.Abs(i)>1){
                        float wx=x-1.24f*Mathf.Sign(i);
                        Screen(zero+new Vector3(wx,1.58f,.735f),2.03f,1.69f,Mathf.Abs(i)%2==0);
                    }
                    Hanging(pillar+new Vector3(0,2.77f,-.692f),Mathf.Abs(i)==1?1.06f:.8f,main&&Mathf.Abs(i)==1);
                }
                for(int i=-1;i<=1;i++){
                    Box(i==0?red:jade,zero+new Vector3(0,2.828f+.174f*i,-.15f),2*w+.17f,.17f,.386f);
                    Box(gold,zero+new Vector3(0,2.891f+.174f*i,-.358f),2*w+.19f,.037f,.041f);
                }
                // Recessed lacquer frieze, gilded flanking scrolls and
                // alternating flower bosses beneath the tiled eaves.
                for(int j=1-bays;j<bays;j++){
                    if(main && j==0)continue;
                    var at=zero+new Vector3(2.48f*j,2.826f,-.375f);
                    Box(enamel,at,2.28f,.222f,.049f);
                    Lotus(at-.038f*Z,.173f,8);
                    for(int side=-1;side<=1;side+=2){
                        Vector3 OnScroll(float t)=>at+side*X*(.18f+t*.895f)+Y*(.073f*Mathf.Sin(2*Tau*t))-.036f*Z;
                        for(int n=0;n<28;n++){
                            var a=OnScroll(n/28f);var b=OnScroll((n+1)/28f);
                            Rod(gold,a,b,.011f,.011f,4);
                            if(n%7==0)Rod(jade,a,a+side*.089f*X-.047f*Y,.028f,.003f,5);
                        }
                    }
                }
                for(int side=-1;side<=1;side+=2){
                    var panel=zero+new Vector3(side*.546f,1.316f,.698f);
                    Box(red,panel,1.073f,2.645f,.172f);
                    for(int j=0;j<5;j++)for(int k=0;k<6;k++){
                        Vector3 stud=panel+new Vector3((j-2)*.191f,(k-2.5f)*.408f,-.103f);
                        Rod(gold,stud,stud-.044f*Z,.035f,.022f);
                    }
                    Medallion(panel-.278f*side*X-.127f*Z,.163f);
                    for(int y=-1;y<=1;y+=2){
                        var c=panel+.965f*y*Y-.16f*Z;
                        Lotus(c,.127f,7);
                        for(int u=-1;u<=1;u+=2)for(int v=-1;v<=1;v+=2){
                            var tip=c+.456f*u*X;
                            var mid=c+.262f*u*X+.167f*v*Y;
                            Rod(bronze,tip,mid,.022f,.022f,6);
                            Rod(gold,mid,c+.126f*v*Y,.013f,.013f,6);
                        }
                    }
                    for(int j=0;j<3;j++)Box(wood,zero+new Vector3(side*(w+.03f),1.56f,.52f+j*1.32f),.165f,3.14f,1.361f);
                }
                if(main)Inscription(zero+new Vector3(0,2.972f,-.537f));
                Roof(zero+new Vector3(0,3.25f,1.29f),w+.84f,2.918f,1.44f,main?92:53,main);
                if(tower){
                    var floor=zero+new Vector3(0,4.2f,1.36f);
                    Box(red,floor+.944f*Y,6.55f,1.888f,2.63f);
                    for(int i=-2;i<3;i++)Screen(floor+new Vector3(i*1.258f,1.027f,-1.343f),1.077f,1.08f,i%2==0);
                    Box(wood,floor+.367f*Y,7.46f,.134f,3.583f);
                    Box(jade,floor+1.757f*Y,6.87f,.27f,3.18f);
                    Roof(floor+1.972f*Y,4.41f,2.217f,1.39f,48,main);
                }
            }
            void Parapet(float start,float end,float z){
                int count=Mathf.CeilToInt((end-start)/1.49f);
                float w=end-start,center=(start+end)/2;
                Box(stone,new Vector3(center,.064f,z),w,.148f,.356f);
                for(int i=0;i<=count;i++){
                    var p=new Vector3(start+i*w/count,0,z);
                    Box(stone,p+.148f*Y,.272f,.248f,.272f);
                    Box(red,p+.553f*Y,.168f,.776f,.168f);
                    Box(wood,p+.901f*Y,.227f,.063f,.227f);
                    Band(gold,p+.938f*Y,.099f,.036f);
                    Rod(bronze,p+.943f*Y,p+1.086f*Y,.114f,.018f);
                    if(i<count){
                        var centre=p+new Vector3(.5f*w/count,.507f,-.083f);
                        Lotus(centre,.147f,8);
                        for(int side=-1;side<=1;side+=2){
                            var point=centre+X*(side*.42f*w/count);
                            for(int y=-1;y<=1;y+=2){
                                var wrist=centre+.158f*y*Y+X*(side*.217f*w/count);
                                Rod(jade,point,wrist,.027f,.026f);
                                Rod(gold,wrist,centre,.013f,.014f);
                            }
                        }
                        for(int j=1;j<=5;j++){
                            float d=w/(6*count);
                            Box(red,p+new Vector3(d*j,.498f,0),.057f,.449f,.068f);
                        }
                    }
                }
                Box(lacquer,new Vector3(center,.27f,z),w,.121f,.113f);
                Box(red,new Vector3(center,.75f,z),w,.102f,.142f);
                Box(gold,new Vector3(center,.703f,z),w,.019f,.153f);
            }
            void CourtFloor(){
                // UVs from the actual metre scale of the source scan.
                Quad(paving,new Vector3(-14,0,-14),new Vector3(-14,0,14),new Vector3(14,0,14),new Vector3(14,0,-14),1/2.84f);
                Box(stone,-.092f*Y,50,.159f,50);
                // Flush metal inlays with a narrow dark stone reveal and eight
                // paired fret patterns. Leave the centre as wet, unmarked stone.
                void Arc(Material m,float r,float width,float a,float b){
                    var o=.0015f*Y;
                    Quad(m,o+Ring(a)*r,o+Ring(b)*r,o+Ring(b)*(r+width),o+Ring(a)*(r+width));
                }
                for(int i=0;i<192;i++){
                    float a=i*Tau/192,b=(i+1)*Tau/192;
                    Arc(bronze,3.423f,.022f,a,b);Arc(bronze,3.61f,.027f,a,b);
                    if(i%24<3||i%24>20){
                        Arc(gold,3.478f,.009f,a,b);Arc(gold,3.568f,.009f,a,b);
                        if(i%2==0)Arc(bronze,3.491f,.073f,a,b);
                    }
                }
                // The eight compass medallions are flush stone mosaics.
                // Wind gathers individual folded leaves along the kerb.
                for(int k=0;k<8;k++){
                    float a=(k+.5f)*Tau/8;
                    var c=3.52f*Ring(a)+.0027f*Y;
                    for(int n=0;n<12;n++){
                        var ray=Ring(Tau*n/12+a);
                        var cross=Vector3.Cross(Y,ray)*.017f;
                        Quad(n%2==0?gold:jade,c,c+ray*.037f-cross,c+ray*.079f,c+ray*.037f+cross);
                    }
                }
                var scatter=new System.Random(391);
                float Draw()=>(float)scatter.NextDouble();
                for(int i=0;i<345;i++){
                    float a=Tau*Draw(),r=2.87f+Draw()*3.53f+.48f*Mathf.Sin(6*a);
                    Vector3 p=Ring(a)*r+Y*(.004f+.006f*Draw());
                    var dir=Ring(Tau*Draw());float size=.029f+.049f*Draw();
                    var material=leaves[3+i%3];
                    for(int k=-2;k<=2;k++){
                        var outwards=Quaternion.AngleAxis(31*k,Y)*dir;
                        var off=Vector3.Cross(outwards,Y)*size*.207f;
                        var edge=p+outwards*(size*(1-.099f*Mathf.Abs(k)))+Y*(.003f+.009f*Draw());
                        var rib=Vector3.Lerp(p,edge,.48f)+Y*.006f;
                        Quad(material,p,rib-off,edge,rib+off);
                    }
                    if(i%4==0)Rod(wood,p,p-dir*size*.74f,.0016f,.0011f,4);
                }
            }
            // Each spray is an irregular fan of leaves, on both sides of a secondary
            // branch. Tilt and fold expose slivers of the lit underside in silhouette.
            void Spray(Vector3 p,Vector3 outwards,float size,bool autumn){
                int count=autumn?16:18;
                int palette=autumn?3:0;
                for(int k=0;k<count;k++){
                    float angle=k*2.399963f+Noise(-.37f,.37f);
                    Vector3 radial=Ring(angle);
                    float dist=Mathf.Sqrt((k+.5f)/count);
                    var stem=p+size*(radial*dist*.79f+Y*(.32f-.46f*dist*dist+Noise(-.18f,.16f)));
                    var axis=(radial+.74f*outwards+Y*Noise(-.92f,.82f)).normalized;
                    var across=Vector3.Cross(axis,Y).normalized;
                    float length=size*Noise(.44f,.85f);
                    var width=length*(autumn?.372f:.195f)*(across+Y*Noise(-.8f,.8f));
                    var mid=stem+.46f*axis*length;
                    var end=stem+axis*length-.155f*length*Y;
                    // Warmer, less saturated pigments on exposed young growth.
                    int hue=Mathf.Clamp(Mathf.FloorToInt(Noise(.1f,2.25f)+axis.y*.56f-dist*.29f),0,2);
                    var m=leaves[palette+hue];
                    Quad(m,stem,mid+width,end,mid-width);
                    if(autumn&&k%2==0){
                        var vein=mid+axis*length*.2f;
                        Quad(m,stem,vein+1.42f*width,mid,vein-1.42f*width);
                    }
                }
            }
            void Tree(Vector3 p,float h,bool autumn){
                Vector3 trunk=p;
                float yaw=Noise(0,Tau);
                for(int i=0;i<9;i++){
                    var next=trunk+h*(.113f*Y+Noise(.017f,.055f)*Ring(yaw+.94f*i));
                    float r=(.035f-.0035f*i)*h;
                    Rod(wood,trunk,next,r*1.06f,r-.003f*h,9);
                    trunk=next;
                    if(i<2)continue;
                    // Offset the forks and shorten higher boughs, with an
                    // upswept maple crown and flatter, drooping pine sprays.
                    for(int j=0;j<(i==8?2:3);j++){
                        float a=yaw+i*1.17f+j*Tau/3+Noise(-.4f,.4f);
                        var branch=Ring(a);
                        float span=h*(.369f-.029f*i)*Noise(.74f,1.18f);
                        var elbow=trunk+(.55f*branch+Y*Noise(-.16f,.19f))*span;
                        var tip=elbow+(.56f*Ring(a+Noise(-.51f,.51f))+Y*Noise(.06f,.31f))*span;
                        Rod(wood,trunk,elbow,.042f*span,.028f*span,6);
                        Rod(wood,elbow,tip,.03f*span,.012f*span,5);
                        for(int f=0;f<6;f++){
                            float bend=(f%2==0?-1:1)*(1.41f-.225f*f);
                            Vector3 fork=Ring(a+bend);
                            var join=Vector3.Lerp(elbow,tip,(f+.5f)/6);
                            var spread=h*Noise(.071f,.132f);
                            var end=join+spread*(fork+Y*Noise(.12f,autumn?.87f:.42f));
                            Rod(wood,join,end,.026f*spread,.009f*spread,4);
                            for(int twig=0;twig<4;twig++){
                                var root=Vector3.Lerp(join,end,.37f+.21f*twig);
                                var dir=Ring(a+bend+Noise(.7f,1.5f)*(twig%2==0?1:-1));
                                var spray=root+spread*(.41f*dir+Y*Noise(-.17f,.29f));
                                Rod(wood,root,spray,.012f*spread,.005f*spread,3);
                                Spray(spray,dir,h*Noise(.034f,.058f),autumn);
                            }
                            Spray(end,fork,h*Noise(.043f,.059f),autumn);
                        }
                    }
                }
                // Low, irregular planting behind the rail breaks up the hard
                // edge between the terrace and the raised courtyard paving.
                for(int i=0;i<28;i++){
                    var dir=Ring(i*2.399963f);
                    var at=p+dir*Noise(.32f,1.1f)+Y*Noise(.08f,.34f);
                    Spray(at,dir,Noise(.22f,.45f),false);
                    Spray(at-.14f*Y,dir,.37f,false);
                }
            }

            void Peaks(int tier,float distance){
                int n=240;
                var top=new Vector3[n];var cliff=new Vector3[n];var foot=new Vector3[n];
                for(int i=0;i<n;i++){
                    float t=Tau*i/n;
                    float a=t*(6+tier)+tier;
                    float h=distance*(.214f+.065f*tier+.081f*Mathf.Sin(a)+.029f*Mathf.Sin(4*a)+Noise(-.018f,.027f));
                    top[i]=Ring(t)*distance+h*Y;
                    cliff[i]=Ring(t)*distance*Noise(.84f,.923f)+h*Y*Noise(.42f,.82f);
                    foot[i]=Ring(t)*distance*.747f-Y*2;
                }
                for(int i=0;i<n;i++){
                    int j=(i+1)%n;
                    Quad(crags[tier],foot[i],foot[j],cliff[j],cliff[i]);
                    Quad(crags[tier],cliff[i],cliff[j],top[j],top[i]);
                }
            }
            public GameObject Build(){
                Finishes();
                Begin("Rain polished court",Vector3.zero);CourtFloor();
                for(int i=0;i<4;i++){
                    bool hero=i==0;
                    Begin(hero?"Jade Gate":"Gallery "+i,Vector3.zero,90*i);
                    Hall(Z*(hero?8.18f:9.27f),hero,i%2==0);
                    for(int side=-1;side<=1;side+=2){
                        Parapet(side>0?2.43f:-6.28f,side>0?6.28f:-2.43f,6.26f);
                        if(i%2==0)Beacon(new Vector3(side*3.067f,0,5.852f));
                        if(!hero)Tree(new Vector3(side*Noise(5.87f,6.37f),0,7.89f),Noise(3.5f,5.94f),side==1);
                    }
                    Begin("Outside garden "+i,Vector3.zero,45+90*i);
                    Parapet(-1.928f,1.928f,8.84f);
                    Tree(new Vector3(.51f,0,10.79f),Noise(4.8f,7.27f),i%2==0);
                    Hall(new Vector3(1.38f,.547f,18.734f),false,true);
                }
                Begin("Eastern ranges",Vector3.zero);
                Peaks(0,32);Peaks(1,55);Peaks(2,82);
                Begin(null,Vector3.zero);
                return root;
            }
        }
    }
}
