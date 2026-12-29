using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;
using Object=UnityEngine.Object;

namespace Gladiators
{
    internal sealed partial class ArenaEffects
    {
        readonly Transform stage;
        readonly Camera listener;
        internal Matrix4x4 StageMatrix=>stage.localToWorldMatrix;
        readonly Material scenery,statue,sparks;
        readonly Mesh[] props=new Mesh[4];
        readonly List<Object> owned=new List<Object>();
        readonly Transform[] lions=new Transform[2];
        readonly MeshFilter prop;
        readonly Mesh batch;
        // One persistent mesh for weather and impacts. Upload just the live
        // quad vertices. The index pattern only changes on a capacity increase.
        struct ParticleVertex {
            public Vector3 position;
            public Color color;
            public Vector3 uv;
            public ParticleVertex(Vector3 p,Color c,float x,float y,float softness){
                position=p;color=c;uv=new Vector3(x,y,softness);
            }
        }
        const int InitialQuads=1024;
        readonly List<ParticleVertex> particles=new List<ParticleVertex>(4*InitialQuads);
        int quadCapacity;
        Bounds particleBounds;
        void AllocateQuads(int quads){
            quadCapacity=Mathf.NextPowerOfTwo(quads);
            batch.SetVertexBufferParams(4*quadCapacity,
                new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3),
                new VertexAttributeDescriptor(VertexAttribute.Color,VertexAttributeFormat.Float32,4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,3));
            var triangles=new int[6*quadCapacity];
            for(int i=0,k=0;i<triangles.Length;i+=6,k+=4){
                triangles[i]=k;triangles[i+1]=k+1;triangles[i+2]=k+2;
                triangles[i+3]=k;triangles[i+4]=k+2;triangles[i+5]=k+3;
            }
            batch.SetIndexBufferParams(triangles.Length,IndexFormat.UInt32);
            batch.SetIndexBufferData(triangles,0,0,triangles.Length);
            batch.subMeshCount=1;
        }
        readonly AudioSource sound;
        readonly Dictionary<int,AudioClip> clips=new Dictionary<int,AudioClip>();
        int venue;
        public bool muted;
        struct Drop {public Vector3 p,v;public float life,radius;public bool red,stain,dust;public Color color;}
        readonly List<Drop> spray=new List<Drop>(96);
        readonly System.Random random=new System.Random(827);
        // Short world-space histories follow the striking foot, shield or blade.
        struct Trace { public Vector3 point; public float at; }
        readonly Trace[][] traces={new Trace[22],new Trace[22]};
        readonly int[] count=new int[2];
        readonly Attack[] traced=new Attack[2];
        float traceClock;
        float Rand()=>(float)random.NextDouble();
        T Keep<T>(T obj) where T:Object{owned.Add(obj);return obj;}
        Texture2D Texture(string name,bool linear=true)=>Keep(DesktopAssets.ImageMap(DesktopAssets.Bytes(name),linear));
        public ArenaEffects(Transform parent,Camera eye){
            listener=eye;
            ReadProfiles(parent);eye.gameObject.AddComponent<AudioListener>();
            sound=eye.gameObject.AddComponent<AudioSource>();sound.playOnAwake=false; sound.spatialBlend=0;
            foreach(var finish in new[]{"Dermis","Forging","Twill","Hide"}){
                var map=Texture(finish);
                map.wrapMode=TextureWrapMode.Repeat;
                Shader.SetGlobalTexture("_"+finish,map);
            }
            Shader.SetGlobalTexture("_WeaveMap",Texture("weave"));
            Shader.SetGlobalTexture("_ReliefMap",Texture("reliefAtlas"));
            Shader.SetGlobalTexture("_SkinMap",Texture("skinAtlas"));
            var imprint=Keep(new Texture2D(384,384,TextureFormat.RGBA32,true,true));
            imprint.SetPixelData(DesktopAssets.Bytes("FacialRelief"),0);
            imprint.wrapMode=TextureWrapMode.Clamp;imprint.Apply(true,true);
            Shader.SetGlobalTexture("_ScanRelief",imprint);
            var portraits=Keep(new Texture2D(768,768,TextureFormat.RGBA32,true,true));
            portraits.SetPixelData(DesktopAssets.Bytes("PortraitDetail"),0);
            portraits.wrapMode=TextureWrapMode.Clamp;portraits.Apply(true,true);
            Shader.SetGlobalTexture("_PortraitMap",portraits);
            var dermis=Keep(new Texture2D(512,512,TextureFormat.RGBA32,true,true));
            dermis.SetPixelData(DesktopAssets.Bytes("BodyDetail"),0);
            dermis.wrapMode=TextureWrapMode.Clamp;dermis.Apply(true,true);
            Shader.SetGlobalTexture("_BodyMap",dermis);
            scenery=Keep(new Material(Resources.Load<Shader>("Pigment")));scenery.SetFloat("_Stage",1);
            stage=new GameObject("Venue").transform;stage.SetParent(parent,false);
            prop=DesktopAssets.Part(stage,"Scenery",null,scenery).GetComponent<MeshFilter>();
            statue=Keep(new Material(Resources.Load<Shader>("Guardian")));
            statue.mainTexture=Texture("bronze",false);statue.SetTexture("_Rough",Texture("rough"));statue.SetTexture("_Bump",Texture("bump"));
            var guardian=Keep(Lion());
            for(int i=0;i<2;i++){
                var t=lions[i]=DesktopAssets.Part(stage,"Guardian",guardian,statue);
                int side=2*i-1;
                t.localPosition=new Vector3(side*3.17f,-1.135f,5.74f);
                t.localRotation=Quaternion.Euler(0,side*.83f*Mathf.Rad2Deg,0);
                t.localScale=new Vector3(side,1,1)*1.48f;
            }
            sparks=Keep(new Material(Resources.Load<Shader>("Sparks")));
            batch=Keep(new Mesh{name="Weather, sparks and blood"});batch.MarkDynamic();
            AllocateQuads(InitialQuads);
            DesktopAssets.Part(parent,"Atmosphere",batch,sparks);
        }
        static Mesh Lion(){
            const int n=12848;
            using(var r=DesktopAssets.Reader("lion")){
                var p=new Vector3[n];var v=new Vector3[n];var u=new Vector2[n];var c=new Color32[n];
                byte[] casts=DesktopAssets.Bytes("casts");
                for(int i=0;i<n;i++)p[i]=new Vector3(r.ReadSingle(),r.ReadSingle(),-r.ReadSingle());
                for(int i=0;i<n;i++)v[i]=new Vector3(r.ReadSingle(),r.ReadSingle(),-r.ReadSingle());
                for(int i=0;i<n;i++){u[i]=new Vector2(r.ReadSingle(),1-r.ReadSingle());c[i]=new Color32(casts[i],0,0,255);}
                int[] tris=new int[(r.BaseStream.Length-r.BaseStream.Position)/2];
                for(int i=0;i<tris.Length;i+=3){tris[i]=r.ReadUInt16();tris[i+2]=r.ReadUInt16();tris[i+1]=r.ReadUInt16();}
                var mesh=new Mesh{vertices=p,normals=v,uv=u,colors32=c,triangles=tris};
                mesh.RecalculateTangents();mesh.UploadMeshData(true);return mesh;
            }
        }
        public void Venue(int n,Texture2D background){
            Shader.SetGlobalTexture("_ArenaMap",background);Shader.SetGlobalFloat("_Venue",n);
            venue=n;
            if(n==1&&props[n]==null)using(var r=DesktopAssets.Reader("Prop"+n))props[n]=Keep(DesktopAssets.Geometry(r,true));
            prop.sharedMesh=n==1?props[n]:null;
            // The other sets have integrated architecture and braziers.
            prop.gameObject.SetActive(n==1);
            foreach(var t in lions)t.gameObject.SetActive(n==1);
        }
        public void Tone(int hz,float duration=.095f){
            if(muted)return;
            const int rate=24000;
            int key=hz*1000+Mathf.RoundToInt(duration*1000);
            if(!clips.TryGetValue(key,out var clip)){
                bool hit=hz<215||duration>.22f;
                var data=new float[(int)(duration*rate)];
                float phase=0,noise=0,baseHz=hit?1.5f*hz:hz,end=Mathf.Max(36,hz*(hit?.32f:.82f));
                for(int i=0;i<data.Length;i++){
                    float t=i/(float)rate,part=t/duration;
                    phase=Mathf.Repeat(phase+baseHz*Mathf.Pow(end/baseHz,part)/rate,1);
                    float wave=hit?1-4*Mathf.Abs(.5f-phase):Mathf.Sin(phase*Mathf.PI*2);
                    float gain=hit?.19f:.042f;
                    float envelope=t<.006f?t/.006f:Mathf.Pow(.0001f/gain,(t-.006f)/(duration-.006f));
                    noise=Mathf.Lerp(noise,Rand()*2-1,.33f);
                    data[i]=gain*envelope*(wave+(hit?noise*2.3f*Mathf.Max(0,1-part/.62f):0));
                }
                clip=Keep(AudioClip.Create("Cue "+hz,data.Length,1,rate,false));clip.SetData(data,0);clips.Add(key,clip);
            }
            sound.PlayOneShot(clip);
        }
        public void Reset(){depth=lastHeight[0]=lastHeight[1]=0;spray.Clear();count[0]=count[1]=0;nextStep[0]=nextStep[1]=0;}
        public void ClearBlood(){spray.RemoveAll(d=>d.red);}
        public void Impact(Duel.ContactReport hit,int gore,Vector3 point){
            ContactSound(hit,gore,point.x);
            if(!film)Tone(hit.blocked?370:hit.finisher?80:150+hit.beat*24,hit.finisher?.30f:.13f);
            if(!film)point.z=-.54f;
            bool bleed=hit.wound&&!hit.blocked&&gore!=0&&hit.damage>0;
            string hitSurface=hit.target.fighter.stats.material.ToLowerInvariant();
            bool hard=hit.parried||hit.absorbed>0||hitSurface.Contains("steel")||hitSurface.Contains("bronze");
            var kit=MovementStyle.Load(hit.source.fighter.Rig);
            int flecks=hard?Mathf.RoundToInt(5+kit.land*.20f):4;
            if(film){
                // A strike on fabric kicks up lint. Reserve sparks for a hard parry.
                hard=hard&&(hit.parried||hit.absorbed>0)&&!hit.source.fighter.unarmed;
                flecks=hard?5:2;
            }
            for(int j=0;j<(bleed?gore*12+8:flecks);j++){
                bool red=bleed&&j>4;
                var style=profiles[hit.source.fighter.Rig];
                float a=(Rand()-.5f)*(2.2f+style.arc*4+kit.swing*.04f)-style.angle,s=.65f+Rand()*2.7f;
                if(!red&&!hard)s*=.51f;
                var velocity=new Vector3((Mathf.Cos(a)+.4f)*hit.source.direction,Mathf.Sin(a)+.66f,0)*s;
                if(film){
                    velocity.z=(Rand()-.5f)*s*1.06f;
                    velocity=Quaternion.Euler(0,filmAxis,0)*velocity*(red?.73f:.65f);
                }
                spray.Add(new Drop{p=point,v=velocity,
                    color=red?new Color(.115f+Rand()*.17f,.003f,.002f):!hard?new Color(.38f,.27f,.167f):hit.parried?new Color(.85f,.94f,1):new Color(1.47f,.92f,.42f),
                    radius=(red?.0028f+Rand()*(gore==2?.011f:.005f):.0036f)*(film?.65f:1),red=red,life=red?1.45f:.14f+Rand()*.22f});
            }
        }
        void Dot(Vector3 p,Vector2 axis,float radius,Color c,float softness=0,bool flat=false){
            Vector3 a=axis,b=new Vector3(-axis.y,axis.x,0).normalized*radius;
            if(film){
                if(flat)b=Vector3.forward*radius;
                else{
                    var q=listener.transform.rotation;
                    a=q*a;b=q*b;
                }
            }
            Quad(p,a,b,c,softness);
        }
        // Keep the axis in the plane of the real trajectory. Turning the
        // camera can foreshorten the streak but must never rotate it twice.
        void Stroke(Vector3 p,Vector3 axis,float radius,Color c,float softness=0){
            if(!film){Dot(p,axis,radius,c,softness);return;}
            var view=listener.transform;
            var across=Vector3.Cross(view.forward,axis);
            if(across.sqrMagnitude<.0000001f){
                Dot(p,Vector2.right*radius,radius,c,softness);
                return;
            }
            Quad(p,axis,across.normalized*radius,c,softness);
        }
        void Quad(Vector3 p,Vector3 a,Vector3 b,Color c,float softness){
            var corner=p-a-b;
            if(particles.Count==0)particleBounds=new Bounds(corner,Vector3.zero);
            else particleBounds.Encapsulate(corner);
            particleBounds.Encapsulate(p-a+b);
            particleBounds.Encapsulate(p+a+b);
            particleBounds.Encapsulate(p+a-b);
            particles.Add(new ParticleVertex(corner,c,-1,-1,softness));
            particles.Add(new ParticleVertex(p-a+b,c,-1,1,softness));
            particles.Add(new ParticleVertex(p+a+b,c,1,1,softness));
            particles.Add(new ParticleVertex(p+a-b,c,1,-1,softness));
        }
        void Line(Vector3 a,Vector3 b,float r,Color c,float softness=0)=>Stroke((a+b)*.5f,(b-a)*.5f,r,c,softness);
        static float Frac(float n)=>n-Mathf.Floor(n);
        void Weather(float time,bool low){
            int count=venue==11?530:venue==7||venue==8?300:venue==6||venue==17?123:64;
            if(low)count=(count+1)/2;
            // Far particles first. Soften the near layer when it crosses a face.
            for(int layer=0;layer<2;layer++)
            for(int j=1;j<=count;j++){
                if((j%6==0)!=(layer==1))continue;
                float pace=.68f+.75f*Frac(.7491f*j);
                float depth=j%6==0?-.56f:1.78f;
                float seed=Frac(j*.618034f);
                float gust=Mathf.Sin(time*.79f+seed*12);
                float speed=venue==11?-.987f:venue==7?-.126f:venue==6?-.086f:venue==16?-.47f:.044f;
                float wind=venue==8?.25f:venue==7?.087f:venue==11?.078f:.023f;
                float tx=Frac(seed+time*wind*pace),ty=Frac(j*.353f+time*speed*pace);
                float x=9*(tx-.5f)+.093f*gust;
                float y=4*ty-.49f;
                // Bright motes in the shrine follow closed paths. Neither
                // these nor waterfall spray uses the horizontally wrapped x.
                float fade=venue==17?1:WeatherEdge(ty,.065f)*(venue==16?1:WeatherEdge(tx,.045f));
                if(layer==1)fade*=.61f;
                var p=new Vector3(x,y,film?7.8f*(Frac(j*.714187f)-.34f):depth);
                if(venue==11)Dot(p,new Vector2(-.015f,.078f)*pace,.0012f,new Color(.60f,.8f,1,.36f*fade),.66f);
                else if(venue==6){
                    p.y+=.06f*gust;
                    float spin=time*pace*2.33f+seed*14;
                    float face=.5f+.5f*Mathf.Cos(spin);
                    p.x+=.069f*Mathf.Sin(spin*.84f);
                    Dot(p,new Vector2(.014f*Mathf.Cos(spin),.009f*gust)*pace,(.002f+.005f*face)*pace,
                        new Color(1,.44f+.23f*face,.57f+.18f*face,.82f*fade),.41f);
                }else if(venue==7)Dot(p,new Vector2(.005f,-.007f)*pace,.004f*pace,new Color(.85f,.90f,1,.77f*fade),.68f);
                else if(venue==8){
                    p.y=.05f+Mathf.Abs(y)*.58f;
                    Dot(p,new Vector2(.048f,.003f*gust)*pace,.003f,new Color(1,.57f,.18f,.22f*fade),.84f);
                }else if(venue==17){
                    float a=j*4+time*pace*.19f;
                    p.x=2.7f*Mathf.Cos(a)*pace;p.y=1.38f+Mathf.Sin(a)*pace;
                    Dot(p,new Vector2(-Mathf.Sin(a),.5f*Mathf.Cos(a))*.022f,.0029f,new Color(1.4f,.72f,.25f,.57f*fade),.63f);
                }else{
                    if(venue==16)p.x=1.9f+seed*.68f;
                    bool cool=venue==5||venue==12||venue==14||venue==16;
                    var c=cool?new Color(.64f,.86f,1,.27f):new Color(1,.69f,.31f,.4f);
                    c.a*=fade;
                    Dot(p,new Vector2(.005f,.002f)*pace,.0029f*pace,c,.7f);
                }
            }
        }
        // Both sides of each wrapped coordinate must reach zero opacity before teleporting.
        static float WeatherEdge(float t,float width){
            float u=Mathf.Clamp01(Mathf.Min(t,1-t)/width);
            return u*u*(3-2*u);
        }
        internal bool film;internal float filmAxis;
        public void Begin(float clock,float dt,float motionClock,bool preview,bool low){
            traceClock=motionClock;
            Shader.SetGlobalFloat("_ArenaTime",clock);
            stage.gameObject.SetActive(!preview&&!film);
            float scale=venue==1?.678f:.42f;
            stage.localScale=Vector3.one*scale;
            stage.localPosition=new Vector3(0,1.135f*scale+.15f,2.26f-5.7f*scale);
            particles.Clear();
            if(preview)return;
            if(!film&&(venue==0||venue==2)){
                for(int side=-1;side<=1;side+=2){
                    Vector3 fire=new Vector3(side*(venue==0?2.52f:2.19f),.74f,1.35f);
                    if(venue==2&&side>0)fire.x=2.30f;
                    // Independent, low-amplitude flicker keeps the brazier glow alive without strobing.
                    float phase=clock*4.13f+side*1.67f;
                    float flicker=.9f+.065f*Mathf.Sin(phase)+.035f*Mathf.Sin(phase*2.37f+.82f);
                    Dot(fire+Vector3.up*scale*.14f,Vector2.right*scale*.46f,.44f*scale,
                        new Color(1.4f,.26f,.013f,.57f*flicker),1);
                    for(int k=0;k<24;k++){
                        float seed=Frac(k*.317f+side*.137f);
                        float tick=Frac(clock*(1.47f+Frac(k*.716f)*.85f)+k*.247f+side*.193f);
                        float rise=.22f+.216f*seed;
                        float offset=.109f*Mathf.Sin(k*4.93f+side)+tick*.061f*Mathf.Sin(k*.45f+clock*4.7f+side);
                        var seat=fire+scale*new Vector3(offset,.081f+tick*rise-.05f*Mathf.Abs(offset)*5,0);
                        // At respawn the old sprite jumped from zero to .94 alpha.
                        // Ease in at the source and taper out at the tip, hiding this wrap.
                        float ignite=Mathf.SmoothStep(0,1,Mathf.Clamp01(tick/.09f));
                        float decay=1-Mathf.SmoothStep(0,1,Mathf.Clamp01((tick-.18f)/.82f));
                        Color flame=Color.Lerp(new Color(1.95f,1.42f,.41f,.94f),new Color(1.5f,.081f,.005f,.94f),tick);
                        flame.a*=ignite*decay*(.83f+.17f*seed)*flicker;
                        if(flame.a>0)Dot(seat,new Vector2(.024f*Mathf.Sin(k+clock*5.7f+side),.167f)*scale*(1-.38f*tick),
                            scale*(.087f-.058f*tick),flame,1);
                    }
                }
            }
            if(venue>=4)Weather(clock,low);
            else
            // Stable seed per particle: depth, size and colour vary independently of frame rate.
            // Preserve the original particle budget and keep weather behind the fighters by default.
            // The atmosphere material blends without rewriting depth. Emit the
            // far layer first and the near one last so distant weather cannot
            // blend over a nearer petal/flake just because its seed is later.
            // Two stable passes keep the same particles and require no sort allocation.
            for(int layer=0;layer<2;layer++)
            for(int j=1;j<=(low?90:venue==1?440:220);j++){
                bool foreground=j%5==0;
                if(foreground!=(layer==1))continue;
                float seed=Frac(j*.417019f),speed=.55f+Frac(j*.733f),r=.004f*speed;
                float x=Frac(j*.618034f+clock*.009f+Mathf.Sin(j+clock*.923f)*.011f);
                float y=Frac(j*.347f+clock*speed*(venue==1?-1.08f:venue==2?-.089f:.074f));
                float fade=WeatherEdge(x,.065f)*WeatherEdge(y,.085f);
                float visibility=foreground?.68f:1f;
                var p=new Vector3(16*(x-.5f),1.6f+5.8f*(y-.5f),foreground?-.82f:1.32f);
                if(film)p.z=foreground?-1.65f*Frac(j*.3471f):4.4f*Frac(j*.5712f);
                if(venue==1&&foreground){
                    // Drifting petals turn as they fall, with a muted, natural colour range.
                    float spin=j+clock*speed*2.8f;
                    float petalX=Frac(j*.618f+clock*.04f);
                    float petalY=Frac(j*.347f-clock*.115f*speed);
                    p.x=7.6f*(petalX-.5f)+.19f*Mathf.Cos(spin*.55f);
                    p.y=3.5f*petalY-.55f+.06f*Mathf.Sin(spin);
                    float petalFade=WeatherEdge(petalX,.065f)*WeatherEdge(petalY,.10f);
                    var tint=Color.Lerp(new Color(.58f,.24f,.30f,.46f),new Color(.91f,.66f,.67f,.66f),seed);
                    tint.a*=petalFade*visibility;
                    float turn=.36f+.64f*Mathf.Abs(Mathf.Cos(spin));
                    if(tint.a>0)Dot(p,new Vector2(.013f*Mathf.Cos(spin),.009f*Mathf.Sin(spin))*speed,.006f*speed*turn,tint,.48f);
                }
                else if(venue==1){
                    // Narrow, variably elongated fine rain instead of identical bright streaks.
                    float length=.044f+.026f*seed;
                    var tint=new Color(.65f+.13f*seed,.76f+.13f*seed,.84f+.10f*seed,(.14f+.17f*seed)*fade*visibility);
                    if(tint.a>0)Dot(p,new Vector2(-.013f,length)*speed,r*.39f,tint,.67f);
                }
                else{
                    // Snow, embers and dust use their own palette without uniform neon flecks.
                    Color tint=venue==2?new Color(.82f,.91f,.99f,.42f+.26f*seed):
                        venue==0?new Color(1.15f+.22f*seed,.31f+.21f*seed,.055f,.42f+.28f*seed):
                        new Color(.88f,.76f,.58f,.24f+.22f*seed);
                    tint.a*=fade*visibility;
                    float size=r*(1.25f+.55f*seed);
                    if(tint.a>0)Dot(p,Vector2.right*size,size,tint,.78f);
                }
            }
            for(int i=spray.Count-1;i>=0;i--){
                var d=spray[i];d.life-=dt;
                if(d.life<=0){spray.RemoveAt(i);continue;}
                if(!d.stain){
                    d.p+=d.v*dt;d.v.y-=9.8f*dt;
                    if(!d.red&&d.p.y<0){spray.RemoveAt(i);continue;}
                    if(d.p.y<=0&&d.red){if(Rand()>.31f){spray.RemoveAt(i);continue;}
                        d.stain=true;d.life=7;d.v=Vector3.zero;
                        if(film)d.p.y=-.008f;
                        else{d.p.y=.018f-.14f*Rand();d.p.z=.86f;}}
                }
                spray[i]=d;var color=d.color;color.a=d.stain?.68f*Mathf.Min(1,d.life*.6f):Mathf.Min(1,d.life*6);
                var velocity=film?listener.transform.InverseTransformDirection(d.v):d.v;
                Dot(d.p,d.stain?Vector2.right*d.radius*1.57f:(Vector2)velocity*(d.red?.009f:d.dust?.008f:film?.009f:.022f),d.radius*(d.stain?(film?1:.44f):1),color,d.stain?.69f:d.red?.33f:.48f,d.stain);
            }
        }
        public void Trail(Combatant p,FighterView model,int i,System.Func<float,float> project,float subframe){
            var a=p.attack;
            var style=profiles[p.fighter.Rig];
            var tint=style.hot;tint.a=.56f;
            if(a!=traced[i]){traced[i]=a;count[i]=0;}
            if(!film&&a!=null&&!a.ranged&&!p.fighter.unarmed){
                bool heavy=a.finisher!=null||a.special!=null;
                int beat=0;
                while(beat+1<a.Count&&a.age>(a.Beat(beat)+a.Beat(beat+1))/2)beat++;
                float pulse=1-Mathf.SmoothStep(0,1,Mathf.Abs(a.age-a.Beat(beat))/6f);
                var tip=model.Tip;
                string second=p.fighter.moves[1];
                bool kick=a.key=='s'&&a.finisher==null&&(second=="Kick"||second=="Knee"||second=="Boot");
                if(kick){
                    int j=second=="Knee"?10:11;
                    var l=model.Bone(style.joint[j],style.anchor[j]);
                    var r=model.Bone(style.joint[j+6],style.anchor[j+6]);
                    tip=(l.x-r.x)*p.direction>0?l:r;
                }else if(a.finisher==null&&((a.key=='a'&&p.fighter.moves[0]!="Feint")||(a.key=='s'&&second=="Bash"))&&model.Gear.HasShield)
                    tip=model.Gear.ShieldCenter;
                if(model.illustrated)tip=model.root.position+new Vector3(p.direction*.74f,1.12f,0);
                tip.z=-.47f;
                var history=traces[i];int n=count[i];
                float weight=Mathf.InverseLerp(12,46,model.style.land);
                float life=(heavy?.058f:.028f)+.024f*weight;
                while(n>0&&traceClock-history[n-1].at>life)n--;
                if(n>0&&(history[0].point-tip).sqrMagnitude>1.4f)n=0;
                if(n==0||traceClock>history[0].at+.003f&&(history[0].point-tip).sqrMagnitude>.00009f){
                    n=Mathf.Min(history.Length,n+1);
                    for(int j=n-1;j>0;j--)history[j]=history[j-1];
                    history[0]=new Trace{point=tip,at=traceClock};
                }
                count[i]=n;
                for(int j=1;j<n;j++){
                    float fade=Mathf.Clamp01(1-(traceClock-history[j].at)/life);
                    Vector3 u=history[j-1].point,v=history[j].point;
                    float speed=(u-v).magnitude/Mathf.Max(.001f,history[j-1].at-history[j].at);
                    float strength=fade*fade*pulse*Mathf.SmoothStep(0,1,(speed-1.2f)*.23f);
                    if(strength<.012f)continue;
                    var glow=style.cold;glow.a=strength*(heavy?.28f:.16f);
                    var core=style.hot;core.a=strength*.41f;
                    // Join motion samples with a quadratic arc through each tip.
                    var start=j==1?u:(history[j-2].point+u)*.5f;
                    var end=j==n-1?v:(u+v)*.5f;
                    var mid=.25f*(start+2*u+end);
                    float size=(heavy?.031f:.014f)*fade*(.76f+.51f*weight);
                    Line(start,mid,size,glow,1);Line(mid,end,size*.88f,glow,1);
                    Line(start,mid,size*.36f,core,.52f);Line(mid,end,size*.31f,core,.52f);
                }
                if(heavy&&pulse>0){
                    var shine=style.hot;shine.a=.21f*pulse;
                    Dot(tip,Vector2.right*.132f,.092f,shine,1);
                }
            }
            foreach(var z in p.projectiles){
                if(film&&z.filmTravel==0)continue;
                float shotX=project(z.x+z.direction*z.speed*subframe/110f);
                float shotY=(z.y*110f+33+Mathf.Sin(z.angle)*subframe*z.speed)/197f;
                Projectile(z,tint,shotX,shotY,subframe);
                if(z.age<4&&z.kind=="bullet"){
                    if(film){
                        // The live grip may already be stowed or recoiling. Draw
                        // the short flare at the world release used for this shot.
                        var origin=new Vector3(z.launchX,z.launchY,z.launchZ);
                        var direction=new Vector3(z.filmDX,z.filmDY,z.filmDZ).normalized;
                        float age=z.age+subframe;
                        float pulse=Mathf.Clamp01(1-age*.28f);
                        var flare=direction*(.058f+.073f*pulse);
                        Dot(origin+flare*.55f,Vector2.right*.153f,.132f,new Color(1.9f,.81f,.22f,.57f*pulse),1);
                        Stroke(origin+flare,flare,.038f*pulse,new Color(2,1.64f,.88f,pulse),1);
                    }else{
                        var origin=new Vector3(model.Tip.x,model.Tip.y,-.65f);
                        Dot(origin,Vector2.right*.34f,.23f,new Color(1.9f,1.1f,.35f,.88f),1);
                        Dot(origin,Vector2.right*.09f,.29f,Color.white,1);
                    }
                }
            }
        }
        void Projectile(Projectile shot,Color tint,float x,float y,float subframe){
            string k=shot.kind;var p=new Vector3(x,y,-.53f);
            float angle=shot.angle+(k=="axe"?(shot.age+subframe)*.51f*shot.direction:0);
            var u=new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),0);
            var v=new Vector3(-u.y,u.x,0);
            if(film){
                // Draw the verified point in world space. Re-projecting its
                // logical X against a moving camera used to bend the flight.
                p=new Vector3(shot.filmX,shot.filmY,shot.filmZ);
                u=new Vector3(shot.filmDX,shot.filmDY,shot.filmDZ);
                float span=Mathf.Max(1,shot.aimDistance-72);
                u.y+=shot.arc*(1-2*(shot.filmTravel-72)/span)/(197f*span);
                u.Normalize();
                var side=Vector3.Cross(u,Vector3.up).normalized;
                if(k=="axe")u=Quaternion.AngleAxis((shot.age+subframe)*29.22f,side)*u;
                v=Vector3.Cross(side,u);
                // The collision point is the leading edge, not the midpoint.
                if(k!="stone"&&k!="bullet")p-=u*(k=="spear"?.72f:k=="arrow"?.41f:k=="axe"?.18f:k=="knife"?.264f:.20f);
            }
            var steel=new Color(.87f,.89f,.94f);var wood=new Color(.53f,.32f,.16f);
            tint.a=.6f;
            if(!film)Dot(p-Vector3.right*.17f*shot.direction,Vector2.right*.34f,.045f,tint,1);
            if(k=="stone"){Dot(p,Vector2.right*.054f,.046f,Color.gray);return;}
            if(k=="bullet"){Stroke(film?p-u*.087f:p,u*.087f,.013f,new Color(1.8f,1.2f,.6f));return;}
            float len=k=="spear"?.67f:k=="arrow"?.36f:k=="axe"?.25f:.146f;
            Stroke(p,u*len,k=="axe"?.023f:.014f,wood);
            if(k=="axe"){
                Stroke(p+u*.18f,v*.136f,.057f,steel);
                Stroke(p+u*.18f+v*.113f,u*.094f,.054f,steel);
            }else{
                float blade=k=="knife"?.142f:.061f;
                for(int i=0;i<5;i++)Stroke(p+u*(len+blade*(i*.36f-1)),u*blade*.39f,.039f-i*.007f,steel);
                if(k=="arrow"||k=="dart")for(int i=-1;i<=1;i+=2)Line(p-u*(len-.08f),p-u*len+v*i*.034f,.014f,tint);
            }
        }
        // Keep the initial dust pipeline out of the first contact. If the
        // stage already supplied weather its draw primes the same layout.
        internal bool PrimeContactParticles(Camera camera){
            if(particles.Count!=0)return false;
            var pose=camera.transform;
            Quad(pose.position+pose.forward*(camera.nearClipPlane+.18f),
                 pose.right*.006f,pose.up*.006f,Color.white,0);
            End();
            return true;
        }
        internal void ClearContactPrimer(){
            particles.Clear();
            End();
        }
        public void End(){
            int n=particles.Count;
            if(n>4*quadCapacity)AllocateQuads(n/4);
            const MeshUpdateFlags flags=MeshUpdateFlags.DontRecalculateBounds;
            if(n>0)batch.SetVertexBufferData(particles,0,0,n,0,flags);
            var bounds=n>0?particleBounds:new Bounds(Vector3.zero,Vector3.zero);
            batch.SetSubMesh(0,new SubMeshDescriptor(0,6*(n/4)){
                firstVertex=0,vertexCount=n,bounds=bounds
            },flags);
            batch.bounds=bounds;
        }
        public void Dispose(){foreach(var o in owned)if(o)Object.Destroy(o);}
    }
}
