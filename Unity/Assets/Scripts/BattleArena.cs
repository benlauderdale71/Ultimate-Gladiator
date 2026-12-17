using System.Collections.Generic;
using UnityEngine;

namespace Gladiators
{
    [DisallowMultipleComponent]
    public sealed class BattleArena : MonoBehaviour
    {
        Roster roster;
        Duel duel;
        FighterView left, right;
        Camera eye;
        Transform plate, shadowL, shadowR;
        Texture2D photo;
        Material backdrop, shade, trail;
        readonly List<Transform> shots = new List<Transform>();
        int player=3, cpu=1, arena=1;
        bool paused, practice, dummyGuard;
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
            QualitySettings.vSyncCount=1;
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
            trail=new Material(shader){renderQueue=2995};
            trail.SetColor("_Tint",new Color(1.8f,1.21f,.47f));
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
        }
        void Choose()
        {
            duel=null; paused=practice=dummyGuard=false;
            input=default(InputFrame); accumulator=0;
            if(left==null || left.fighter.id!=player) {
                left?.Dispose(); left=new FighterView(roster.fighters[player],transform);
            }
            if(right==null || right.fighter.id!=cpu) {
                right?.Dispose(); right=new FighterView(roster.fighters[cpu],transform);
            }
            backdrop.SetColor("_Tint",new Color(.43f,.43f,.46f));
        }
        void StartMatch(bool drill)
        {
            practice=drill;
            duel=new Duel(roster.fighters[player],roster.fighters[cpu]);
            if(practice)duel.left.energy=100;
            input=default(InputFrame); accumulator=0; paused=false; dummyGuard=false;
            backdrop.SetColor("_Tint",new Color(.75f,.77f,.81f));
        }
        static bool Press(KeyCode key){ return Input.GetKeyDown(key); }
        void Update()
        {
            float dt=Mathf.Min(.1f,Time.deltaTime);
            if(duel==null) {
                int change=(Press(KeyCode.RightArrow)?1:0)-(Press(KeyCode.LeftArrow)?1:0);
                if(Press(KeyCode.UpArrow)||Press(KeyCode.DownArrow)) change+=10;
                if(change!=0){player=(player+change+20)%20;Choose();}
                if(Press(KeyCode.Q)){cpu=(cpu+1)%20;Choose();}
                if(Press(KeyCode.J)){arena=(arena+1)%4;LoadArena();}
                if(Press(KeyCode.Return)||Press(KeyCode.KeypadEnter))StartMatch(false);
                else if(Press(KeyCode.T))StartMatch(true);
            } else if(Press(KeyCode.Escape))Choose();
            else if(Press(KeyCode.R))StartMatch(practice);
            else if(!duel.finished) {
                if(Press(KeyCode.P)){paused=!paused;input=default(InputFrame);}
                if(!paused){
                    if(practice&&Press(KeyCode.B))dummyGuard=!dummyGuard;
                    input.a|=Press(KeyCode.A); input.s|=Press(KeyCode.S);
                    input.d|=Press(KeyCode.D); input.e|=Press(KeyCode.E); input.f|=Press(KeyCode.F);
                    input.dash|=Press(KeyCode.UpArrow); input.jump|=Press(KeyCode.Space);
                    accumulator+=dt;
                    while(accumulator>=Tick && !duel.finished) {
                        accumulator-=Tick;
                        input.left=Input.GetKey(KeyCode.LeftArrow);
                        input.right=Input.GetKey(KeyCode.RightArrow);
                        input.guard=Input.GetKey(KeyCode.DownArrow);
                        if(practice) {
                            duel.ticksRemaining=3600;
                            duel.left.energy=100;
                            duel.Step(input,new InputFrame{guard=dummyGuard});
                        } else duel.Step(input);
                        input=default(InputFrame);
                    }
                }
            }
            if(!paused) {clock+=dt; Present(dt);}
        }
        void OnApplicationFocus(bool focused)
        {
            if(!focused && duel!=null && !duel.finished){paused=true;input=default(InputFrame);}
        }
        void Present(float dt)
        {
            bool rosterMode=duel==null;
            float aspect=eye.aspect;
            float spread=rosterMode?0:duel.right.x-duel.left.x;
            float x=rosterMode?0:(duel.left.x+duel.right.x)*.5f;
            float jump=rosterMode?0:Mathf.Max(duel.left.y,duel.right.y);
            float halfH=rosterMode?Mathf.Max(1.78f,2.65f/aspect):Mathf.Max(1.56f+jump*.56f,(spread*.5f+1.15f)/aspect);
            float y=rosterMode?.90f:.96f+jump*.4f;
            eye.orthographicSize=halfH;
            eye.transform.position=new Vector3(x,y,-7);
            float h=2.01f*halfH, w=h*aspect;
            plate.localScale=new Vector3(w,h,1);
            plate.localPosition=new Vector3(x,y,4);
            float offset=w*.203f;
            Show(left,shadowL,1,rosterMode?null:duel.left,-offset,dt);
            Show(right,shadowR,-1,rosterMode?null:duel.right,offset,dt);
            int active=0;
            if(!rosterMode){ShowShots(duel.left,ref active);ShowShots(duel.right,ref active);}
            for(int i=active;i<shots.Count;++i)shots[i].gameObject.SetActive(false);
        }
        void Show(FighterView view,Transform shadow,int side,Combatant actor,float x,float dt)
        {
            float height=actor==null?0:actor.y;
            if(actor!=null)x=actor.x;
            view.root.localPosition=new Vector3(x,height,0);
            float scale=view.fighter.stature;
            view.root.localScale=new Vector3(side*scale,scale,scale);
            view.root.localRotation=Quaternion.Euler(0,actor==null?side*19:side*2,0);
            view.Animate(actor==null?0:actor.clip,actor==null?Mathf.Repeat(clock*.47f+(side<0?.31f:0),1):actor.phase,dt,actor==null?0:actor.hitFlash);
            shadow.localPosition=new Vector3(x,.013f,1.5f);
            shadow.localScale=new Vector3(1.76f,.195f,1)/(1+.33f*height);
        }
        void ShowShots(Combatant actor,ref int i)
        {
            foreach(Projectile shot in actor.projectiles) {
                if(i==shots.Count)shots.Add(Primitive(PrimitiveType.Sphere,transform,trail,"Projectile"));
                var t=shots[i++];
                t.gameObject.SetActive(true);
                t.localPosition=new Vector3(shot.x,shot.y,-.24f);
                t.localRotation=Quaternion.Euler(0,0,shot.angle*Mathf.Rad2Deg);
                t.localScale=shot.kind=="stone"?Vector3.one*.09f:new Vector3(shot.kind=="bullet"?.155f:.42f,.033f,.033f);
            }
        }
        void OnGUI() { if(roster!=null)ArenaHud.Draw(roster,player,cpu,duel,arena,paused,practice); }
        void OnDestroy()
        {
            left?.Dispose();right?.Dispose();
            Destroy(photo);Destroy(backdrop);Destroy(shade);Destroy(trail);
        }
    }
}
