using UnityEngine;
using System.Collections.Generic;

namespace Gladiators
{
    public static partial class ArenaHud
    {
        struct Target {public Rect bounds;public KeyCode key;public int fighter;}
        static readonly List<Target> zones=new List<Target>();
        static readonly Texture2D[] faces=new Texture2D[20];
        static BattleArena ctx;
        static readonly string[] levels={"AUTO","ULTRA","PERFORMANCE"},blood={"CLEAN","BLOOD","GORE"},
            lighting={"STUDIO","DAYLIGHT","FIRELIGHT"},poses={"STANCE","WALK","GUARD"},focus={"FULL FIGURE","ARMOR","FACE"};
        static readonly KeyCode[] attacks={KeyCode.A,KeyCode.S,KeyCode.D,KeyCode.E,KeyCode.F};
        internal static void Release(){
            foreach(var t in faces)if(t)Object.Destroy(t);
            if(metal)Object.Destroy(metal);if(shade)Object.Destroy(shade);if(diamond)Object.Destroy(diamond);
            ctx=null;serif=body=bold=null;zones.Clear();
        }
        static void Zone(float x,float y,float w,float h,KeyCode k,int index=-1){
            zones.Add(new Target{bounds=Box(x,y,w,h),key=k,fighter=index});
        }
        static void Chip(float x,float y,float w,string name,KeyCode k,bool active=false){
            bool hover=Box(x,y,w,34).Contains(Event.current.mousePosition);
            Plate(x,y,w,34,hover?RGB(95,63,38):active?RGB(69,44,33):RGB(30,28,29),hover||active?Gold:Bronze);
            Type(name,x+8,y+2,w-16,30,16,active?Gold:Parchment);
            Zone(x,y,w,34,k);
        }
        static void Tools(bool show){
            if(show&& !ctx.paused){
                Chip(22,17,166,"O    "+levels[ctx.grade],KeyCode.O);
                Chip(196,17,134,"H    "+blood[ctx.gore],KeyCode.H);
                Chip(338,17,154,ctx.Muted?"M    MUTED":"M    SOUND",KeyCode.M);
                Chip(width-490,17,162,ctx.illustrated?"G    ARTWORK":"G    3D",KeyCode.G);
                if(!ctx.paused)Chip(width-320,17,170,ctx.capture?"C    MOCAP":"C    AUTHORED",KeyCode.C);
                Chip(width-142,17,120,"I    INFO",KeyCode.I,ctx.stats);
            }
            if(ctx.stats){
                float y=show?61:176;
                Paint(18,y,356,56,Black);
                Type(Mathf.RoundToInt(ctx.fps)+" FPS     /     "+Screen.width+" × "+Screen.height+"     /     "+levels[ctx.grade],24,y,344,28,16,Gold);
                Type(ctx.Textures+"    /    "+(ctx.capture?"Capture blend":"Authored")+"    /    F11  Fullscreen",24,y+26,344,25,15,Sand);
            }
        }
        static void Attributes(Fighter f,float x,float y,float w,Color accent){
            var s=f.stats;
            void Row(int i,string label,int value){
                float top=y+26*i;
                Type(label,x+17,top,w-71,25,16,Sand,bold,TextAnchor.MiddleLeft);
                Type(value.ToString(),x+w-60,top,43,25,17,accent,bold,TextAnchor.MiddleRight);
            }
            Row(0,"STRENGTH",s.strength);Row(1,"AGILITY",s.agility);Row(2,"ARMOR",s.armor);Row(3,"SKILL",s.skill);
            Paint(x+18,y+112,w-36,1,Bronze);
            Type(s.material,x+16,y+115,w-32,27,17,Parchment,serif);
            Type("Head "+s.head+"   /   Body "+s.torso+"   /   Legs "+s.legs,x+12,y+146,w-24,25,16,Sand);
            body.wordWrap=true;
            Type(ctx.armory?f.styleTip:f.distance.name+"   /   "+f.distance.range+" reach   /   "+f.distance.damage+" power",x+15,y+173,w-30,54,16,accent,body);
            body.wordWrap=false;
        }
        static void Armory(Fighter f){
            float cx=width*.5f,top=height*.5f-251,right=width-364;
            Paint(0,0,width,130,Black,shade);
            Type("THE ARMORY",cx-265,12,530,62,44,Gold,serif);
            Type(f.title,cx-272,73,544,44,29,Parchment,serif);
            Plate(40,top,320,499,RGB(26,24,25),Bronze);
            Type(f.style,56,top+12,288,38,23,Gold,serif);
            Type(f.prop,56,top+51,288,30,20,Parchment);
            Attributes(f,40,top+93,320,Gold);
            Paint(58,top+339,284,1,Bronze);
            for(int i=0;i<2;i++){
                var c=f.combos[i];
                Type(c.keys.ToUpperInvariant()+"     /     "+c.name,54,top+354+i*32,292,30,17,Parchment);
            }
            body.wordWrap=true;Type(f.tip,64,top+420,272,66,17,Sand,body);body.wordWrap=false;
            Plate(right,top,324,499,RGB(26,24,25),Bronze);
            Type("MOVE PREVIEW",right+13,top+13,298,39,23,Gold,serif);
            for(int i=0;i<5;i++){
                string move=i<3?f.moves[i]:i==3?f.distance.name:f.specialName;
                Chip(right+19,top+69+i*46,286,Keys[i]+"     "+move,attacks[i],ctx.Previewing&&ctx.demoClip==i+4);
            }
            Chip(right+19,top+316,286,"R    REPEAT   "+(ctx.repeat?"ON":"OFF"),KeyCode.R,ctx.repeat);
            Chip(right+19,top+358,286,"K    "+poses[ctx.pose],KeyCode.K);
            Chip(right+19,top+400,286,"N    "+lighting[ctx.studio],KeyCode.N);
            Chip(right+19,top+442,286,ctx.Original?"U    CLASSIC":"U    DETAILED",KeyCode.U);
            Paint(0,height-91,width,91,Black);
            Chip(cx-712,height-62,200,"ESC    ROSTER",KeyCode.Escape);
            Chip(cx-494,height-62,117,"<    PREV",KeyCode.LeftArrow);
            Chip(cx-369,height-62,117,"NEXT    >",KeyCode.RightArrow);
            Type("Drag to rotate",cx-245,height-62,208,34,18,Sand);
            Chip(cx-20,height-62,188,"Z    "+focus[ctx.zoom],KeyCode.Z);
            Chip(cx+194,height-62,216,"T    PRACTICE",KeyCode.T);
            Chip(cx+433,height-62,279,"ENTER    FIGHT",KeyCode.Return,true);
        }
        static void RoundStatus(Duel d){
            float cx=width*.5f;
            if(!ctx.practice){
                for(int j=0;j<2;j++){
                    Stud(cx-108-j*24,113,16,j<ctx.wins?Gold:Bronze);
                    Stud(cx+108+j*24,113,16,j<ctx.losses?Steel:Bronze);
                }
                Type("ROUND "+ctx.round,cx-85,138,170,27,17,Sand,bold,TextAnchor.MiddleCenter,true);
            }
            if(ctx.intro>0||ctx.result>0){
                string label=ctx.result>0?(d.winner==0?"DRAW":(d.winner>0?d.left:d.right).fighter.title+" WINS"):
                    ctx.intro<20?"FIGHT":ctx.practice?"PRACTICE":"ROUND "+ctx.round;
                Type(label,cx-410,height*.31f,820,82,57,Gold,serif,TextAnchor.MiddleCenter,true);
            }
            if(ctx.practice){
                Paint(cx-549,height-91,1098,40,Haze);
                Type(ctx.Readout,cx-531,height-89,680,36,18,Parchment);
                Chip(cx+163,height-88,175,ctx.slow?"L    HALF SPEED":"L    FULL SPEED",KeyCode.L,ctx.slow);
                Chip(cx+349,height-88,191,ctx.dummyGuard?"B    GUARD ON":"B    GUARD OFF",KeyCode.B,ctx.dummyGuard);
                Zone(cx-243,height-43,151,40,KeyCode.B);Zone(cx-30,height-43,121,40,KeyCode.R);
                Zone(cx+160,height-43,210,40,KeyCode.P);Zone(cx+440,height-43,141,40,KeyCode.Escape);
            }
            var p=d.left;
            string path=p.attack!=null?p.attack.path:p.path;
            if(!string.IsNullOrEmpty(path)){
                Type(path.ToUpperInvariant(),cx-118,height-150,236,45,25,Gold,bold,TextAnchor.MiddleCenter,true);
            }
        }
    }
}
