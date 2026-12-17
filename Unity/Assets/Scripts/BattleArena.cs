using UnityEngine;

namespace Gladiators
{
    [DisallowMultipleComponent]
    public sealed partial class BattleArena : MonoBehaviour
    {
        Roster roster;
        Duel duel;
        FighterView left, right;
        Camera eye;
        Transform plate, shadowL, shadowR;
        Texture2D photo;
        Material backdrop, shade;
        ArenaEffects fx;
        WetFloor floorPass;
        readonly Light[] lamps=new Light[3];int lampCount;
        int player=3, cpu=1, arena=1;
        internal bool paused, practice, dummyGuard;
        InputFrame input;
        float accumulator, clock;
        const float Tick=1f/60;

        Transform Make(string label)
        {
            var t=new GameObject(label).transform;
            t.SetParent(transform,false);
            return t;
        }
        static Transform Primitive(PrimitiveType kind, Transform parent, Material material, string label)
        {
            var obj=GameObject.CreatePrimitive(kind);
            obj.name=label;
            obj.transform.SetParent(parent,false);
            var collider=obj.GetComponent<Collider>();
            if(collider!=null) Destroy(collider);
            obj.GetComponent<MeshRenderer>().sharedMaterial=material;
            return obj.transform;
        }
        void Sun(string label,Vector3 angles,Color color,float power)
        {
            var lamp=Make(label).gameObject.AddComponent<Light>();
            lamps[lampCount++]=lamp;
            lamp.type=LightType.Directional;
            lamp.transform.rotation=Quaternion.Euler(angles);
            lamp.color=color;
            lamp.intensity=power;
        }
        void Awake()
        {
            roster=JsonUtility.FromJson<Roster>(Resources.Load<TextAsset>("Roster").text);
            if (roster.fighters.Length!=20) throw new System.IO.InvalidDataException("Expected twenty fighters");
            eye=Make("Ring camera").gameObject.AddComponent<Camera>();
            eye.tag="MainCamera";
            eye.orthographic=true;
            eye.clearFlags=CameraClearFlags.SolidColor;
            eye.backgroundColor=new Color(.033f,.026f,.019f);
            eye.farClipPlane=24;
            floorPass=eye.gameObject.AddComponent<WetFloor>();
            fx=new ArenaEffects(transform,eye);
            ApplyQuality();
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=new Color(.52f,.54f,.59f);
            RenderSettings.ambientEquatorColor=new Color(.31f,.30f,.32f);
            RenderSettings.ambientGroundColor=new Color(.24f,.18f,.12f);
            Sun("Warm key",new Vector3(38,31,0),new Color(1,.83f,.68f),1.55f);
            Sun("Cold fill",new Vector3(23,-53,0),new Color(.62f,.80f,1),.76f);
            Sun("Copper rim",new Vector3(27,161,0),new Color(1,.67f,.41f),2.1f);
            var shader=Resources.Load<Shader>("ArenaPlate");
            backdrop=new Material(shader){renderQueue=2900};
            shade=new Material(shader){renderQueue=2910};
            shade.SetColor("_Tint",new Color(.018f,.012f,.01f,.88f));
            shade.SetFloat("_Contact",1);
            plate=Primitive(PrimitiveType.Quad,transform,backdrop,"Arena artwork");
            shadowL=Primitive(PrimitiveType.Quad,transform,shade,"Left contact");
            shadowR=Primitive(PrimitiveType.Quad,transform,shade,"Right contact");
            LoadArena();
            Choose();
            Present(0);
        }
        void LoadArena()
        {
            if(photo!=null)Destroy(photo);
            photo=new Texture2D(2,2,TextureFormat.RGB24,true);
            photo.LoadImage(Resources.Load<TextAsset>("Arenas/"+arena).bytes,true);
            photo.wrapMode=TextureWrapMode.Clamp;
            backdrop.mainTexture=photo;
            fx.Venue(arena,photo);
        }
        void Choose()
        {
            duel=null; paused=practice=dummyGuard=slow=false;
            fx.Reset();demoAge=-1;intro=result=0;Readout="";
            input=default(InputFrame); accumulator=0;
            if(left==null || left.fighter.id!=player) {
                left?.Dispose(); left=new FighterView(roster.fighters[player],transform);
            }
            if(right==null || right.fighter.id!=cpu) {
                right?.Dispose(); right=new FighterView(roster.fighters[cpu],transform);
            }
            left.weaponBlood=right.weaponBlood=0;
        }
        void StartMatch(bool drill,bool first=true)
        {
            if(first){round=1;wins=losses=0;dummyGuard=slow=false;Readout="";}
            armory=false;practice=drill;fx.Reset();
            duel=new Duel(roster.fighters[player],roster.fighters[cpu]){training=drill};
            duel.left.x=(drill?-140:-255)/110f;
            duel.right.x=(drill?-12:255)/110f;
            if(drill)duel.left.energy=100;
            duel.OnContact+=Impact;
            left.weaponBlood=right.weaponBlood=0;
            intro=drill?28:66;result=0;
            input=default;accumulator=0;paused=false;
        }
        void Impact(Duel.ContactReport h){
            fx.Impact(h,gore);
            if(!h.blocked&&gore>0){
                var attacker=h.source==duel.left?left:right;
                attacker.weaponBlood=Mathf.Clamp01(attacker.weaponBlood+h.damage*.032f);
            }
            Readout=h.move+"    /    "+(h.parried?"PARRY":h.blocked?"GUARD":h.zone)+"    /    "+h.damage+" HP    /    "+h.absorbed+" absorbed    /    "+h.wear+" wear";
        }
        void TickDuel(){
            if(duel.finished){
                if(result>0&&--result==0&&!Ended){round++;StartMatch(false,false);}
                return;
            }
            if(intro>0){if(--intro==0)fx.Tone(470);return;}
            input.left=Input.GetKey(KeyCode.LeftArrow);
            input.right=Input.GetKey(KeyCode.RightArrow);
            input.guard=Input.GetKey(KeyCode.DownArrow);
            if(practice)duel.Step(input,new InputFrame{guard=dummyGuard});
            else duel.Step(input);
            input=default;
            Sound(duel.left);Sound(duel.right);
            if(duel.finished){
                if(duel.winner>0)wins++;else if(duel.winner<0)losses++;
                result=105;fx.Tone(225,.6f);
            }
        }
        void Sound(Combatant p){
            if(duel.freeze>0)return;
            if(p.vy>0&&p.y>0&&Mathf.Abs(p.y*110-p.jumpSpeed)<.001f)fx.Tone(275,.09f);
            if(p.dash==p.fighter.dash-1&&p.dash>0)fx.Tone(165,.10f);
            var a=p.attack;
            if(a!=null&&a.age==1)fx.Tone(a.special!=null?145+(p.fighter.id*89+80)%266:99+a.hit*5+p.fighter.id*2,a.special!=null?.32f:.062f);
        }
        void OnApplicationFocus(bool focused)
        {
            if(!focused && duel!=null && !duel.finished){paused=true;input=default;}
        }
        void Present(float dt)
        {
            bool menu=duel==null;
            float aspect=eye.aspect;
            float spread=menu?0:duel.right.x-duel.left.x;
            float x=menu?0:(duel.left.x+duel.right.x)*.5f;
            float jump=menu?0:Mathf.Max(duel.left.y,duel.right.y);
            float halfH=menu?Mathf.Max(1.78f,2.65f/aspect):Mathf.Max(1.56f+jump*.56f,(spread*.5f+1.15f)/aspect);
            float y=menu?.90f:.96f+jump*.4f;
            float offset=halfH*aspect*.421f;
            right.root.gameObject.SetActive(!armory);
            shadowR.gameObject.SetActive(!armory);
            Show(left,shadowL,1,menu?null:duel.left,armory?0:-offset,dt);
            if(!armory)Show(right,shadowR,-1,menu?null:duel.right,offset,dt);
            if(armory){
                Vector3 face=left.root.TransformPoint(left.FaceCenter);
                halfH=zoom==0?1.43f:zoom==1?.81f:.385f;
                halfH*=Mathf.Max(1,1.45f/aspect);
                x=zoom==0?0:face.x*(zoom==1?.6f:1);
                y=zoom==0?1f:face.y-(zoom==1?.39f:.058f);
            }
            eye.orthographicSize=halfH;
            eye.transform.position=new Vector3(x+Mathf.Sin(clock*131)*fx.shake,y+Mathf.Cos(clock*146)*fx.shake,-7);
            float h=2.075f*halfH,w=h*aspect;
            plate.localScale=new Vector3(w,h,1);
            plate.localPosition=new Vector3(x,y,4);
            backdrop.SetColor("_Tint",armory?new Color(.145f,.135f,.12f):menu?new Color(.43f,.43f,.46f):new Color(.78f,.78f,.83f));
            fx.Begin(clock,dt,x,y,w,h,armory,grade==2);
            if(!menu){fx.Trail(duel.left,left,0);fx.Trail(duel.right,right,1);}
            fx.End();
            lamps[0].shadows=grade==2||illustrated?LightShadows.None:LightShadows.Soft;
            lamps[0].shadowBias=.017f;lamps[0].shadowNormalBias=.12f;lamps[0].shadowStrength=.63f;
            floorPass.enabled=!armory&&grade!=2;
            if(floorPass.enabled)floorPass.Follow(eye,left.root,right.root);
        }
        static int Cel(Combatant a){
            if(a==null)return 0;
            if(a.hp<=0)return 11;
            if(a.stun>0&&!a.guarded)return 7;
            if(a.blocking)return 2;
            if(a.attack!=null){
                var m=a.attack;
                if(m.special!=null){
                    int beat=0;
                    while(beat+1<m.Count&&m.age>(m.Beat(beat)+m.Beat(beat+1))/2)beat++;
                    return m.special.poses[Mathf.Min(beat,m.special.poses.Length-1)];
                }
                if(m.key=='e')return m.age<m.hit-2?14:m.age>m.hit+3?15:m.move.pose;
                return m.finisher!=null?m.finisher.pose:m.move.pose;
            }
            if(a.y>0)return 3;
            if(a.dash>0)return 13;
            if(a.clip==1)return a.phase<.25f?1:a.phase<.5f?12:a.phase<.75f?13:0;
            return 0;
        }
        void Show(FighterView view,Transform shadow,int side,Combatant actor,float x,float dt)
        {
            float height=actor==null?0:actor.y;
            if(actor!=null)x=actor.x;
            float scale=view.fighter.stature;
            view.capture=capture;view.classic=classic[view.fighter.id];view.illustrated=illustrated&&!armory;
            view.high=high;view.ultra=grade==1;view.cel=Cel(actor);
            view.integrity=actor==null?1:actor.armor*.01f;
            view.blood=actor==null||gore==0?0:(1-actor.hp*.01f)*(gore==1?.62f:1);
            view.velocity=actor==null?0:actor.vx*side/view.fighter.speed;
            float fall=actor!=null&&actor.hp<=0&&!practice&&!view.illustrated?Mathf.SmoothStep(0,1,(105-result)/27f):0;
            view.root.localPosition=new Vector3(x,height+fall*.26f,0);
            view.root.localScale=new Vector3(side*scale,scale,scale);
            view.root.localRotation=Quaternion.Euler(0,armory?angle:view.illustrated?0:actor==null?side*19:side*2,side*fall*85);
            int clip=actor==null?0:actor.clip;
            float phase=actor==null||clip==0?Mathf.Repeat(clock*.47f+(side<0?.31f:0),1):actor.phase;
            if(armory){
                clip=demoAge>=0?demoClip:pose;
                phase=demoAge>=0?demoAge/demoTotal:pose==2?1:Mathf.Repeat(clock*(pose==1?.86f:.47f),1);
            }
            view.Animate(clip,phase,dt,actor==null?0:actor.hitFlash);
            shadow.localPosition=new Vector3(x-side*fall*.65f,.013f,1.5f);
            shadow.localScale=new Vector3(1.76f+fall,.195f,1)/(1+.33f*height);
        }
        void OnGUI(){if(roster!=null)ArenaHud.Draw(this,roster,player,cpu,duel,arena,paused,practice);}
        void OnDestroy()
        {
            left?.Dispose();right?.Dispose();fx?.Dispose();ArenaHud.Release();
            Destroy(photo);Destroy(backdrop);Destroy(shade);
        }
    }
}
