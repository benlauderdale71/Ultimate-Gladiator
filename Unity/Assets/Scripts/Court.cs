using UnityEngine;

namespace Gladiators
{
    public static partial class ArenaHud
    {
        internal const int CourtColumns=19;
        static Texture2D icons,laurels,challenge,dusk,halo;
        static readonly Color Night=RGB(9,12,16),Amber=RGB(255,192,86),Azure=RGB(113,213,255);
        static Texture2D Art(string name){
            var file=Resources.Load<TextAsset>(name);
            var tex=new Texture2D(2,2,TextureFormat.RGBA32,true);
            if(!file||!ImageConversion.LoadImage(tex,file.bytes,true))throw new System.IO.InvalidDataException(name);
            tex.hideFlags=HideFlags.HideAndDontSave;
            tex.filterMode=FilterMode.Trilinear;
            tex.wrapMode=TextureWrapMode.Clamp;
            Resources.UnloadAsset(file);
            return tex;
        }
        // The material and selector use a single atlas and mip chain.
        internal static Texture2D LikenessSource {
            get { if(!icons)icons=Art("CourtPortraits");return icons; }
        }
        static void CourtArt(){
            if(!icons)icons=Art("CourtPortraits");
            if(!laurels)laurels=Art("Laurels");
            if(!challenge)challenge=Art("Challenge");
            if(!dusk)dusk=Texture(1,128,(x,y)=>new Color(1,1,1,Mathf.SmoothStep(1,0,y/127f)));
            if(!halo)halo=Texture(128,128,(x,y)=>{
                float u=(x-63.5f)/64f,v=(y-63.5f)/64f;
                return new Color(1,1,1,Mathf.Pow(Mathf.Clamp01(1-u*u-v*v),2));
            });
        }
#if UNITY_EDITOR
        // A resource-only reimport does not reload this static texture.
        // Drop it before capturing the next court so new art is visible.
        internal static void InvalidateCourtPortraits(){
            if(icons)Object.Destroy(icons);
            icons=null;
        }
#endif
        // Key by publication number. Grid order differs from the permanent
        // asset order for the three warriors grouped with the Plains entries.
        internal static Rect PortraitUV(int number){
            int i=number-1;
            const float inset=.008f;
            return new Rect((i%CourtColumns+inset)/CourtColumns,1-(i/CourtColumns+1-inset)/6,
                (1-2*inset)/CourtColumns,(1-2*inset)/6);
        }
        static bool Hot(float x,float y,float w,float h)=>Box(x,y,w,h).Contains(Event.current.mousePosition);
        static void Hairline(float center,float y,float w,Color color){
            Paint(center-w/2,y,w,1,color);
            Stud(center-w/2,y,5,color);Stud(center+w/2,y,5,color);
        }
        static void Command(float x,float y,float w,string key,string label,KeyCode action,bool active=false){
            bool over=Hot(x,y,w,38);
            if(over||active)Paint(x,y-9,w,58,RGB(177,104,38,154),halo);
            float keyWidth=key.Length>2?74:32;
            Type(key,x+1,y,keyWidth,38,17,Gold,serif);
            Paint(x+keyWidth+1,y+12,1,14,Bronze);
            Type(label,x+keyWidth+11,y,w-keyWidth-14,38,16,over||active?Gold:Parchment,bold,TextAnchor.MiddleLeft,true);
            if(over)Paint(x+7,y+36,w-14,1,Gold);
            Zone(x,y,w,38,action);
        }
        static void Standard(Fighter f,float x,float seam,bool enemy){
            Color tone=enemy?Azure:Amber;
            float w=Mathf.Min(width*.45f,710);
            Paint(x-w*.5f,seam-149,w,181,enemy?RGB(19,67,100,153):RGB(107,46,14,155),halo);
            Type(enemy?"O P P O N E N T":"Y O U R   F I G H T E R",x-160,seam-105,320,22,15,tone,bold,TextAnchor.MiddleCenter,true);
            Hairline(x-164,seam-94,100,tone);Hairline(x+164,seam-94,100,tone);
            Type(f.title,x-w*.5f,seam-87,w,55,44,Parchment,serif,TextAnchor.MiddleCenter,true);
            Type(ctx.Homeland(f)+"     /     "+f.prop,x-w*.5f,seam-33,w,27,18,Sand,body,TextAnchor.MiddleCenter,true);
            if(!ctx.compare){
                // Leave the animated model and its loadout visible in the
                // middle. The outer cards show the same art as the grid.
                float size=Mathf.Min(246,seam-206);
                if(size>=132){
                    float px=enemy?width-size-24:24,py=seam-116-size;
                    Paint(px-4,py-4,size+8,size+8,Ink);
                    Paint(px-2,py-2,size+4,size+4,tone);
                    GUI.color=Color.white;
                    GUI.DrawTextureWithTexCoords(Box(px,py,size,size),icons,PortraitUV(f.number));
                }
                return;
            }
            float fx=enemy?width-303:20,top=seam-344;
            Plate(fx,top,283,233,Night,Bronze);
            Attributes(f,fx,top+3,283,tone);
        }
        static void Medal(Fighter f,float x,float y,float w,float h,bool first,bool second,bool over){
            Color color=first?Amber:second?Azure:over?Parchment:RGB(117,92,66);
            float rim=first||second?3:over?2:1;
            Paint(x,y,w,h,color);
            GUI.color=(over||first||second)?Color.white:RGB(224,221,216);
            GUI.DrawTextureWithTexCoords(Box(x+rim,y+rim,w-2*rim,h-2*rim),icons,PortraitUV(f.number));
            if(first||second){
                Paint(x,y+h-17,first?25:36,17,color);
                Type(first?"P1":"CPU",x,y+h-17,first?25:36,17,13,Ink);
                Stud(x+w-4,y+4,9,Parchment);
            }
        }
        // Wide screens have room beside the grid for a readable, clickable
        // list. Keep the same order as the keyboard and never cover a medal.
        static void ResultList(Roster roster,float gutter,float top,float h,int count){
            if(gutter<224||h<270||count==0)return;
            float w=Mathf.Min(305,gutter-24),x=width-gutter+10;
            int size=BattleArena.MatchPageSize,pages=(count+size-1)/size;
            float rh=(h-42)/size;
            Type("RESULTS    "+(ctx.MatchPage+1)+" / "+pages,x+43,top,w-86,38,18,Sand);
            if(pages>1){
                for(int k=0;k<2;k++){
                    float a=k==0?x:x+w-41;
                    Plate(a,top,41,37,Hot(a,top,41,37)?Bronze:Ink,Gold);
                    Type(k==0?"<":">",a,top,41,37,23,Parchment);
                    Zone(a,top,41,37,k==0?KeyCode.PageUp:KeyCode.PageDown);
                }
            }
            for(int i=0;i<size;i++){
                int id=ctx.MatchAt(i);if(id<0)break;
                float y=top+42+i*rh;
                bool focus=id==ctx.MatchId,hot=Hot(x,y,w,rh);
                var accent=ctx.opponentCursor?Azure:Amber;
                Paint(x,y,w,rh-2,hot?RGB(65,53,41):focus?RGB(45,41,37):RGB(23,25,31));
                if(focus)Paint(x,y,5,rh-2,accent);
                Type(roster.fighters[id].title,x+11,y,w-18,rh-2,19,focus?accent:Parchment,bold,TextAnchor.MiddleLeft);
                Zone(x,y,w,rh,KeyCode.None,id);
            }
        }
        static void Selection(Roster roster,int player,int cpu,int arena){
            CourtArt();
            float cx=width*.5f,t=Time.unscaledTime;
            int count=roster.fighters.Length,rows=(count+CourtColumns-1)/CourtColumns;
            float step=Mathf.Min((width-52)/CourtColumns,(height*.407f)/rows),row=step;
            // Reserve two header rows even above the taller comparison panels.
            if(ctx.compare)row=step=Mathf.Min(step,(height-580f)/rows);
            // Keep an eight-name result column on standard 16:9 and 4:3
            // displays too. Preserve the entire grid for pointing and touch.
            if(ctx.query!=null)row=step=Mathf.Min(step,(width-464)/CourtColumns);
            float start=cx-step*CourtColumns*.5f,baseY=height-91,top=baseY-rows*row,seam=top-53;
            Paint(0,0,width,166,RGB(3,5,9,235),shade);
            Paint(0,0,width,2,Bronze,metal);
            Paint(cx-390,-220,780,670,RGB(1,3,8,209),halo);
            Paint(0,seam-175,width,176,Night,dusk);
            Paint(0,seam,width,height-seam,Night);
            Command(19,9,184,"O",levels[ctx.grade],KeyCode.O);
            Command(194,9,143,"H",blood[ctx.gore],KeyCode.H);
            Command(335,9,132,"M",ctx.Muted?"MUTED":"SOUND",KeyCode.M);
            Command(width-551,9,108,"/",ctx.query==null?"FIND":"CLOSE",KeyCode.Slash,ctx.query!=null);
            Command(width-438,9,113,"G",ctx.illustrated?"ARTWORK":"3D",KeyCode.G);
            Command(width-322,9,182,"C",ctx.capture?"MOCAP":"AUTHORED",KeyCode.C);
            Command(width-136,9,120,"I","INFO",KeyCode.I,ctx.stats);
            Command(width-272,51,248,"B","FILM RANGE    "+ctx.FilmRange,KeyCode.B,ctx.filmDistance!=0);
            // Portrait frames start at y=86. Keep all text inside the header.
            Command(391,51,155,"SPACE","HELP",KeyCode.Space,ctx.helpOpen);
            if(!ctx.stats)Type(ctx.largeType?"= LARGE   CTRL + ARROWS TO ZOOM":"= TEXT    CTRL + ARROWS TO ZOOM",24,51,362,31,16,Parchment,bold,TextAnchor.MiddleLeft,true);
            Type(ctx.stats&&ctx.buildTime.Length>0?ctx.buildTime:ctx.buildStamp,width-553,51,270,31,16,Sand,bold,TextAnchor.MiddleCenter,true);
            if(ctx.stats){
                Paint(24,55,346,31,Black);
                Type(Mathf.RoundToInt(ctx.fps)+" FPS     /     "+ctx.Resolution+"     /     F12   4K",26,55,342,31,16,Gold);
            }
            Type("GLADIATORS",cx-235,8,470,71,58,Parchment,serif,TextAnchor.MiddleCenter,true);
            Type("B L O O D L I N E S   O F   W A R",cx-180,76,360,26,17,Gold,serif,TextAnchor.MiddleCenter,true);
            Hairline(cx-192,89,70,Bronze);Hairline(cx+192,89,70,Bronze);
            float sy=seam*.523f;
            Paint(cx-161,sy-155,322,310,RGB(174,70,22,(byte)(121+20*Mathf.Sin(t*1.8f))),halo);
            Paint(cx-78,sy-71,156,142,Color.white,laurels);
            Type("VS",cx-37,sy-26,74,52,34,Parchment,serif,TextAnchor.MiddleCenter,true);
            Standard(roster.fighters[player],width*.25f,seam,false);
            Standard(roster.fighters[cpu],width*.75f,seam,true);
            float vy=seam-82;
            Paint(cx-156,vy,312,62,RGB(9,10,13,215));
            Hairline(cx,vy,308,Bronze);Hairline(cx,vy+62,308,Bronze);
            Type("A R E N A",cx-90,vy+4,180,21,13,Gold);
            Type(Stages[arena],cx-113,vy+21,226,34,21,Parchment,serif);
            Type("<",cx-155,vy,43,62,29,Hot(cx-156,vy,47,62)?Parchment:Gold,body);
            Type(">",cx+112,vy,43,62,29,Hot(cx+109,vy,47,62)?Parchment:Gold,body);
            Zone(cx-156,vy,47,62,KeyCode.Comma);Zone(cx-109,vy,265,62,KeyCode.J);
            Hairline(cx,seam,width-36,Bronze);
            float margin=cx-770;
            Paint(margin,seam+1,1540,46,RGB(24,24,26),metal);
            Type(ctx.opponentCursor?"RIGHT CLICK    /    PLAYER":"LEFT CLICK    /    PLAYER",margin+16,seam+1,245,46,16,Amber,bold,TextAnchor.MiddleLeft);
            Type(ctx.opponentCursor?"OPPONENT    /    LEFT CLICK":"OPPONENT    /    RIGHT CLICK",width-margin-261,seam+1,245,46,16,Azure,bold,TextAnchor.MiddleRight);
            // Left click follows the same cursor as search and arrows.
            string side=ctx.opponentCursor?"CPU":"P1";
            Color mark=ctx.opponentCursor?Azure:Amber;
            float tag=ctx.opponentCursor?width-margin-360:margin+278;
            Paint(tag-5,seam+14,1,20,Bronze);
            Paint(tag+82,seam+14,1,20,Bronze);
            Type("TAB   "+side,tag,seam+1,77,46,14,mark,bold);
            Zone(tag,seam+1,77,46,KeyCode.Tab);
            int hover=-1,found=0;
            for(int slot=0;slot<count;slot++){
                int index=ctx.GridSlot(slot);
                float x=start+slot%CourtColumns*step,y=top+slot/CourtColumns*row;
                bool hot=Hot(x,y,step,row);
                if(hot&&ctx.query==null)hover=index;
                Medal(roster.fighters[index],x+2,y+2,step-4,row-4,index==player,index==cpu,(hot&&ctx.query==null)||index==ctx.MatchId);
                if(ctx.query!=null){
                    if(ctx.Matches(roster.fighters[index]))found++;
                    else Paint(x+2,y+2,step-4,row-4,RGB(6,8,14,182));
                }
                if(ctx.bindingDraft==null&&(ctx.query==null||ctx.Matches(roster.fighters[index])))
                    Zone(x,y,step,row,KeyCode.None,index);
                if(ctx.query!=null&&index==ctx.MatchId||index==ctx.browseSlot){
                    Paint(x,y,step,5,Gold);Paint(x,y+row-5,step,5,Gold);
                    Paint(x,y,5,row,Gold);Paint(x+step-5,y,5,row,Gold);
                }
            }
            string label=hover<0?(ctx.opponentCursor?"CHOOSE OPPONENT     /     ":"CHOOSE YOUR FIGHTER     /     ")+count+" WARRIORS":roster.fighters[hover].title+"     /     "+ctx.Homeland(roster.fighters[hover]);
            float bar=baseY+25;
            bool occupied=hover==player||hover==cpu;
            if(occupied)label=(hover==player)!=ctx.opponentCursor?
                "RIGHT CLICK SWAPS    /    P1   "+roster.fighters[cpu].title+"    CPU   "+roster.fighters[player].title:
                "LEFT CLICK SWAPS    /    P1   "+roster.fighters[cpu].title+"    CPU   "+roster.fighters[player].title;
            if(hover>=0&&!occupied)label=roster.fighters[hover].title+(ctx.opponentCursor?"     /     LEFT CPU     RIGHT P1     TAB TO SWITCH":"     /     LEFT P1     RIGHT CPU     TAB TO SWITCH");
            if(hover<0)label="Y   CLOSE TRIAL    /    N   KIT    /    "+(roster.fighters[player].unarmed!=roster.fighters[cpu].unarmed?"WEAPON ADVANTAGE    /    B   FILM RANGE":"TAB   SWITCH SIDE    /    SPACE   HELP");
            if(hover<0&&Time.unscaledTime<ctx.peerUntil)label=ctx.peerMessage;
            if(Hot(cx-344,bar,137,38))label="SERIES    /    FIRST TO TWO CINEMATIC WINS    /    B   RANGE";
            if(Hot(cx+350,bar,138,38))label="TRIAL    /    64 ARCADE MATCHES AND ONE REPLAY    /    FIXED START";
            if(Hot(cx+493,bar,156,38))label="SIMULATE    /    ONE CINEMATIC DUEL    /    B   RANGE";
            if(ctx.stats&&hover<0)label="ARROWS OR NUMPAD 4 / 6 MOVE     2 GUARD     8 DASH     0 JUMP";
            if(ctx.bindingDraft!=null)label=ctx.BindingPrompt;
            if(ctx.browseSlot>=0)label=side+"    /    "+roster.fighters[ctx.browseSlot].title+"    /    RELEASE TO PICK     ESC CANCEL";
            if(ctx.TrialRunning)label="ARCADE TRIAL     "+ctx.TrialProgress+" / 64     /     ESC   CANCEL";
            if(ctx.query!=null){
                ResultList(roster,start,top,baseY-top,found);
                int id=ctx.MatchId;
                string typed=ctx.query.Length>22?"…"+ctx.query.Substring(ctx.query.Length-21):ctx.query;
                bool swap=id==(ctx.opponentCursor?player:cpu);
                string result=id<0?"NO MATCH    /    TRY LETTERS OR NUMBERS":ctx.MatchNumber+" / "+found+"    "+roster.fighters[id].title;
                Type(typed.Length==0?"TYPE NAME OR REGION":typed,cx-376,seam+1,248,44,17,Sand);
                Type(result,cx-122,seam+1,493,23,18,Gold);
                string action=swap?"ENTER SWAPS    P1  "+roster.fighters[cpu].title+"    CPU "+roster.fighters[player].title:"ENTER   "+side+"    /    TAB   SIDE    /    PGUP   PGDN    /    ESC";
                Type(id<0?"ESC   CLOSE":action,cx-122,seam+23,493,22,16,Parchment);
            }else Type(label,cx-380,seam+1,760,46,18,ctx.query!=null||hover>=0?Gold:Parchment,bold,TextAnchor.MiddleCenter,true);
            Stud(cx-393,seam+24,9,Bronze);Stud(cx+393,seam+24,9,Bronze);
            Hairline(cx,baseY+8,width-48,Bronze);
            Command(cx-778,bar,138,"P","PROFILE",KeyCode.P);
            Command(cx-634,bar,136,"V","ARMORY",KeyCode.V);
            Command(cx-492,bar,143,"X","COMPARE",KeyCode.X,ctx.compare);
            Command(cx-344,bar,137,"K","SERIES",KeyCode.K);
            Command(cx+207,bar,136,"T","PRACTICE",KeyCode.T);
            Command(cx+350,bar,138,"W","TRIAL",KeyCode.W);
            Command(cx+493,bar,156,"F5","SIMULATE",KeyCode.F5);
            Command(cx+656,bar,123,"L","MOVES",KeyCode.L);
            // Keep the result type visible without a mouse hover.
            Type("FIRST TO TWO",cx-342,bar+37,132,20,16,Parchment);
            Type("64 MATCHES",cx+350,bar+37,138,20,16,Parchment);
            Type("ONE DUEL",cx+493,bar+37,156,20,16,Parchment);
            if(ctx.TrialRunning){
                Zone(cx-190,bar-16,380,70,KeyCode.Escape);
                Paint(cx-190,bar-16,380,70,Black);
                Type("CANCEL TRIAL",cx-180,bar-10,360,45,24,Gold,serif);
                Paint(cx-178,bar+38,356,5,Bronze);
                Paint(cx-178,bar+38,356*ctx.TrialProgress/64f,5,Gold);
                return;
            }
            bool fight=Hot(cx-190,bar-16,380,70);
            Paint(cx-241,bar-33,482,107,RGB(230,131,39,(byte)(fight?182:82)),halo);
            Paint(cx-190,bar-16,380,70,fight?Color.white:RGB(239,223,203),challenge);
            bool search=ctx.query!=null;
            if(search&&ctx.MatchId<0){
                Type("NO MATCH",cx-130,bar-6,260,47,23,Ink,serif);
                return;
            }
            Type(search?(ctx.MatchId==(ctx.opponentCursor?player:cpu)?"SWAP":"PICK "+side):"FIGHT",cx-107,bar-6,128,47,search?23:32,Ink,serif);
            Paint(cx+27,bar+5,1,29,RGB(95,52,24));
            Type("ENTER",cx+32,bar-3,81,43,17,Ink);
            Zone(cx-190,bar-16,380,70,KeyCode.Return);
        }
    }
}
