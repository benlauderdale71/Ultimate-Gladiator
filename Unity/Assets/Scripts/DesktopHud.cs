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
        static readonly string[] levels={"AUTO 60","ULTRA","PERFORMANCE","4K UHD"},blood={"CLEAN","BLOOD","GORE"},
            lighting={"STUDIO","DAYLIGHT","FIRELIGHT"},poses={"STANCE","WALK","GUARD"},focus={"FULL FIGURE","ARMOR","FACE"};
        static readonly KeyCode[] attacks={KeyCode.A,KeyCode.S,KeyCode.D,KeyCode.F,KeyCode.E,KeyCode.Q};
        internal static void Release(){
            if(icons)Object.Destroy(icons);if(laurels)Object.Destroy(laurels);if(challenge)Object.Destroy(challenge);
            if(dusk)Object.Destroy(dusk);if(halo)Object.Destroy(halo);
            foreach(var t in faces)if(t)Object.Destroy(t);
            if(metal)Object.Destroy(metal);if(shade)Object.Destroy(shade);if(diamond)Object.Destroy(diamond);
            ctx=null;serif=body=bold=reading=null;readLabel=priorLabel=null;zones.Clear();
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
                Chip(22,17,166,"O    "+(ctx.QualityLabel??levels[ctx.grade]),KeyCode.O);
                Chip(196,17,134,"H    "+blood[ctx.gore],KeyCode.H);
                Chip(338,17,154,ctx.Muted?"M    MUTED":"M    SOUND",KeyCode.M);
                Chip(width-490,17,162,ctx.illustrated?"G    ARTWORK":"G    3D",KeyCode.G);
                if(!ctx.paused)Chip(width-320,17,170,ctx.capture?"C    MOCAP":"C    AUTHORED",KeyCode.C);
                Chip(width-142,17,120,"I    INFO",KeyCode.I,ctx.stats);
            }
            if(ctx.stats){
                float y=show?61:176;
                Paint(18,y,356,85,Black);
                Type(ctx.PaceLabel,24,y+52,344,25,15,Sand);
                Type(Mathf.RoundToInt(ctx.fps)+" FPS     /     "+ctx.Resolution+"     /     "+(ctx.QualityLabel??levels[ctx.grade]),24,y,344,28,16,Gold);
                Type(ctx.Textures+"    /    "+(ctx.capture?"Capture blend":"Authored")+"    /    F12   4K",24,y+26,344,25,15,Sand);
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
            Type(ctx.Button(4)+"    "+f.distance.name+"   /   "+f.distance.range+" reach   /   "+f.distance.damage+" power",x+15,y+173,w-30,54,16,accent,body);
            body.wordWrap=false;
        }
        static void QuickStart(){
            float x=(width-1300)/2,y=(height-804)/2;
            Paint(0,0,width,height,Black);
            Plate(x,y,1300,804,RGB(24,22,21),Bronze);
            Type(ctx.helpKeys?"CONTROLS":"YOUR FIRST DUEL",x+54,y+19,610,69,42,Gold,serif,TextAnchor.MiddleLeft);
            Chip(x+670,y+37,315,ctx.helpKeys?"TAB    FIRST DUEL":"TAB    ALL CONTROLS",KeyCode.Tab);
            if(!ctx.helpKeys){
                Chip(x+1004,y+37,246,"SPACE    BACK",KeyCode.Space);
                var fighter=ctx.HelpFighter;
                var first=CombatBook.Get(fighter,29);
                var link=CombatBook.Combination(fighter,0);
                void Step(int index,string name,string action,string detail){
                    float top=y+112+index*142;
                    Paint(x+38,top,1224,131,RGB(43,36,31));
                    Type((index+1).ToString("00"),x+55,top+9,96,108,44,Gold,serif);
                    Type(name,x+170,top+9,410,51,26,Gold,bold,TextAnchor.MiddleLeft);
                    Type(action,x+596,top+8,630,53,28,Parchment,bold,TextAnchor.MiddleLeft);
                    Type(detail,x+170,top+61,1040,56,24,Parchment,body,TextAnchor.MiddleLeft);
                }
                Step(0,"PICK YOUR SIDE",fighter.title,"Left click picks for the active side. Tab switches sides. Press / to search by name.");
                Step(1,"MOVE AND GUARD",ctx.MoveKey(0)+" / "+ctx.MoveKey(1)+"    HOLD "+ctx.GuardKey+" TO BLOCK",
                    "Tap guard to parry. Hold guard + "+ctx.DashKey+" to slip. Add Back to evade lows or Forward to break grabs.");
                Step(2,"16 IMMEDIATE ATTACKS","Forward + "+ctx.Button(1)+"     "+first.shortName,
                    "Use "+ctx.Button(0)+" "+ctx.Button(1)+" "+ctx.Button(2)+" "+ctx.Button(3)+" alone or hold forward, back or "+ctx.GuardKey+". Watch the four names change below the fighters.");
                Step(3,"48 THREE-HIT CHAINS",ctx.TranslateKeys(link.input),"Start with "+ctx.Button(0)+", "+ctx.Button(1)+" or "+ctx.Button(2)+". Choose the next two strikes. Both opening hits must land for the finish.");
                Chip(x+55,y+709,344,"T     TRY IN PRACTICE",KeyCode.T,true);
                Chip(x+420,y+709,322,"L     SEE ALL MOVES",KeyCode.L);
                Type("P pauses a fight. Esc returns to selection.",x+765,y+697,464,56,21,Sand);
                return;
            }
            Chip(x+1004,y+37,246,"SPACE     BACK",KeyCode.Space);
            void Line(int n,string key,string desc){
                float top=y+99+56*n;
                if(n%2==0)Paint(x+32,top,1236,56,RGB(42,36,32));
                Type(key,x+56,top,310,56,21,Gold,bold,TextAnchor.MiddleLeft);
                Type(desc,x+377,top,870,56,21,Parchment,body,TextAnchor.MiddleLeft);
            }
            Line(0,"LEFT / RIGHT CLICK","Left click picks for the active side. Right click picks for the other.");
            Line(1,"TAB     /     ARROWS","Tab switches sides for arrows and clicks. Use / to search and Enter to assign.");
            Line(2,"Y     /     N","Y suggests a close trial. W runs 64 matches. N compares gear.");
            Line(3,"T     /     ENTER","Practice or Arcade. P pauses. In practice use Minus for half speed or Period to step while paused.");
            Line(4,ctx.MoveKey(0)+"   "+ctx.MoveKey(1)+"   "+ctx.GuardKey,"Hold guard, tap "+ctx.DashKey+" to slip. Back for lows, Forward for grabs. B sets dummy guard.");
            Line(5,ctx.Layout,"First four strike. Hold a direction to change attacks. Last two use range and full meter.");
            Line(6,"L     /     F1","Open moves with L or F1 in play. Tab shows 48 chains. Shift + a three-key code starts one move.");
            Line(7,"F5     /     K     /     W","Watch a duel, series or trial. F7 replays a finished simulation. F8 restarts its seed. F9 steadies the view.");
            Line(8,"B     /     SHIFT + F5","B changes film range. Shift + F5 opens Martial Arts.");
            Line(9,"HOME / INS / END","Attacks / movement / gamepad. Delete resets. Enter saves.");
            Line(10,"=    /    CTRL + ARROWS","= enlarges text. Hold Ctrl and use arrows to inspect labels. Backslash swaps attack layouts.");
            Line(11,"GAMEPAD","Hold Down + Combo, tap Jump to evade. Add Back for lows or Forward for grabs.");
        }
        static void Chronicle(){
            var pages=ctx.account.chapters;
            int i=ctx.history;
            var page=pages[i];
            float x=(width-1510)*.5f, y=(height-840)*.5f;
            Paint(0,0,width,height,new Color(.026f,.019f,.016f,.90f));
            Plate(x,y,1510,840,RGB(24,22,21),Bronze);
            Paint(x+3,y+3,1504,82,RGB(73,24,22));
            Type(ctx.account.title,x+30,y+10,365,66,Mathf.Min(41,560/Mathf.Max(1,ctx.account.title.Length)),Parchment,serif,TextAnchor.MiddleLeft);
            Type(ctx.account.period,x+416,y+12,486,62,20,Gold,bold,TextAnchor.MiddleLeft);
            Chip(x+914,y+26,179,"[  PREV FIGHTER",KeyCode.LeftBracket);
            Chip(x+1101,y+26,180,"NEXT FIGHTER  ]",KeyCode.RightBracket);
            Chip(x+1290,y+26,188,"ESC   RETURN",KeyCode.Escape);
            Paint(x+398,y+110,1,691,Bronze);
            float step=700f/pages.Length;
            for(int j=0;j<pages.Length;j++){
                float t=y+110+step*j;
                var r=Box(x+21,t,356,step-1);
                if(i==j||r.Contains(Event.current.mousePosition))
                    Paint(x+21,t,356,step-1,i==j?RGB(92,49,29):RGB(61,51,41));
                Type((j+1).ToString("00"),x+32,t,34,step,18,Gold);
                Type(pages[j].title,x+81,t,288,step,20,i==j?Parchment:Sand,body,TextAnchor.MiddleLeft);
                Zone(x+21,t,356,step-1,KeyCode.None,-2-j);
            }
            x+=442;
            string scope=BattleArena.ChapterRole(page.title,page.notes);
            Type(scope+"     /     "+page.section.ToUpperInvariant(),x,y+110,986,34,19,Gold,bold,TextAnchor.MiddleLeft);
            Type(page.title,x,y+144,986,68,51,Parchment,serif,TextAnchor.MiddleLeft);
            Paint(x,y+219,1018,1,Bronze);
            body.wordWrap=true;
            bool historySource=i<pages.Length-5&&!string.IsNullOrEmpty(ctx.account.reference);
            bool tips=page.title=="Decisions under pressure"||page.title=="Moves and timing"||page.title=="Fighting style"||i==pages.Length-1;
            // Keep the type size fixed. For a long chapter expose an actual
            // reading viewport instead of shrinking the whole page to fit.
            var window=Box(x,y+236,1016,historySource?395:458);
            float wrap=window.width-18;
            var prose=tips?ctx.Instructions(page.body):page.body;
            var notes=tips?ctx.Instructions(page.notes):page.notes;
            int bodySize=Mathf.Max(ctx.largeType?20:15,Mathf.RoundToInt((ctx.largeType?31:25)*scale));
            int noteSize=Mathf.Max(ctx.largeType?17:13,Mathf.RoundToInt((ctx.largeType?23:18)*scale));
            Content.text=prose;body.fontSize=bodySize;
            float mainHeight=Mathf.Ceil(body.CalcHeight(Content,wrap))+4;
            Content.text=notes;body.fontSize=noteSize;
            float noteHeight=Mathf.Ceil(body.CalcHeight(Content,wrap))+4;
            float total=mainHeight+noteHeight+14;
            ctx.readerEnd=Mathf.Max(0,total-window.height);
            ctx.readerY=Mathf.Clamp(ctx.readerY,0,ctx.readerEnd);
            // Paint leaves the separator tint active. Raw wrapped labels
            // need the same neutral multiplier as Type() or text turns brown.
            GUI.color=Color.white;
            GUI.BeginGroup(window);
            body.alignment=TextAnchor.UpperLeft;
            body.fontSize=bodySize;body.normal.textColor=Parchment;
            GUI.Label(new Rect(0,-ctx.readerY,wrap,mainHeight),prose,body);
            body.fontSize=noteSize;body.normal.textColor=Sand;
            GUI.Label(new Rect(0,mainHeight+14-ctx.readerY,wrap,noteHeight),notes,body);
            GUI.EndGroup();
            if(ctx.readerEnd>0){
                float rail=window.height/scale,thumb=rail*window.height/total;
                Paint(x+1004,y+236,6,rail,Bronze);
                Paint(x+1004,y+236+(rail-thumb)*ctx.readerY/ctx.readerEnd,6,thumb,Gold);
                Chip(x,y+704,138,"UP",KeyCode.UpArrow);
                Chip(x+147,y+704,138,"DOWN",KeyCode.DownArrow);
            }
            Chip(x+302,y+704,342,ctx.largeType?"=    STANDARD TYPE":"=    LARGER TYPE",KeyCode.Equals);
            if(historySource){
                Chip(x+765,y+697,241,"O    READ SOURCE",KeyCode.O);
                if(!string.IsNullOrEmpty(ctx.account.additional))Chip(x+765,y+645,241,"B    SECOND SOURCE",KeyCode.B);
            }
            body.wordWrap=false;
            Paint(x,y+761,1018,1,Bronze);
            if(i>0)Chip(x,y+781,205,"<    PREVIOUS",KeyCode.PageUp);
            if(i+1<pages.Length)Chip(x+813,y+781,205,"NEXT    >",KeyCode.PageDown);
            Type("CHAPTER    "+(i+1)+"    /    "+pages.Length,x+220,y+779,578,39,18,Gold);
        }
        internal static Rect ArmoryNameRect(float fieldWidth,float fieldHeight)=>
            new Rect(40,fieldHeight*.5f-300,320,46);
        static void Armory(Fighter f){
            float cx=width*.5f,top=height*.5f-251,right=width-364;
            Paint(0,0,width,130,Black,shade);
            // The centre stays clear at every zoom and yaw. Keep the name
            // inside the left equipment column, below the FPS readout.
            var title=ArmoryNameRect(width,height);
            if(!ctx.stats){
                Paint(title.x,title.y-38,title.width,38,Black);
                Type("THE ARMORY",title.x,title.y-38,title.width,38,20,Sand,bold);
            }
            Paint(title.x,title.y,title.width,title.height,Black);
            Type(f.title,title.x+6,title.y,title.width-12,title.height,27,Gold,serif);
            Plate(40,top,320,499,RGB(26,24,25),Bronze);
            Type(f.style,56,top+12,288,38,23,Gold,serif);
            Type(f.prop,56,top+51,288,30,20,Parchment);
            Attributes(f,40,top+93,320,Gold);
            Paint(58,top+339,284,1,Bronze);
            for(int i=0;i<2;i++){
                var c=CombatBook.Get(f,i==0?5:21);
                Chip(55,top+346+i*38,290,(i==0?"Y    ":"B    ")+c.name,
                        i==0?KeyCode.Y:KeyCode.B,ctx.Previewing&&ctx.demoSlot==c.slot);
            }
            Chip(55,top+437,290,"F1    ALL 56 TECHNIQUES",KeyCode.F1,true);
            Plate(right,top,324,499,RGB(26,24,25),Bronze);
            Type("MOVE PREVIEW",right+13,top+13,298,39,23,Gold,serif);
            for(int i=0;i<6;i++){
                string move=i<4?CombatBook.Get(f,i).name:i==4?f.distance.name:f.specialName;
                bool active=i<4?ctx.demoSlot==i:ctx.demoSlot<0&&ctx.demoClip==i+3;
                Chip(right+19,top+59+i*41,286,Keys[i]+"     "+move,attacks[i],ctx.Previewing&&active);
            }
            Chip(right+19,top+316,286,"R    REPEAT   "+(ctx.repeat?"ON":"OFF"),KeyCode.R,ctx.repeat);
            Chip(right+19,top+358,286,"K    "+poses[ctx.pose],KeyCode.K);
            Chip(right+19,top+400,286,"N    "+lighting[ctx.studio],KeyCode.N);
            Chip(right+19,top+442,286,ctx.Original?"U    CLASSIC":"U    DETAILED",KeyCode.U);
            Paint(0,height-91,width,91,Black);
            Chip(cx-712,height-62,200,"ESC    ROSTER",KeyCode.Escape);
            Chip(cx-494,height-62,117,"<    PREV",KeyCode.LeftArrow);
            Chip(cx-369,height-62,117,"NEXT    >",KeyCode.RightArrow);
            Chip(cx-245,height-62,207,"L    SPEED   "+ctx.SpeedLabel,KeyCode.L);
            Chip(right+19,top+507,286,ctx.GearConcealed?"W    SHOW WEAPONS":"W    HIDE WEAPONS",KeyCode.W,ctx.GearConcealed);
            if(ctx.demoSlot>=0&&ctx.Previewing){
                Paint(cx-342,height-139,684,42,Black);
                string label=ctx.demoSeries==null?StrokeBuffer.Label(ctx.demoSlot):
                    ctx.demoSeries.input+"     "+(ctx.demoStep+1)+"/3";
                Type(label+"     /     "+CombatBook.Get(f,ctx.demoSlot).name,cx-330,height-139,660,42,21,Gold);
            }else if(ctx.ComboPreview){
                string keys=f.combos[ctx.demoClip-12].keys.ToUpperInvariant();
                for(int i=0;i<keys.Length;i++){
                    float keyX=cx+(i-keys.Length*.5f)*53;
                    Plate(keyX,height-140,46,41,i==ctx.demoStep?RGB(111,68,29):Black,i==ctx.demoStep?Gold:Bronze);
                    Type(keys.Substring(i,1),keyX,height-138,46,37,21,i==ctx.demoStep?Gold:Parchment);
                }
            }else if(ctx.zoom==0)Type("Drag to rotate",cx-150,height-134,300,35,17,Sand);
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
                if(ctx.watched!=null){
                    var sim=ctx.watched;
                    Type("64 ARCADE MATCHES     "+sim.wins+"  /  "+sim.losses+(sim.draws>0?"     "+sim.draws+" TIED":""),cx-228,168,456,27,17,Gold,bold,TextAnchor.MiddleCenter,true);
                    Type("MEDIAN REPLAY     /     SEED "+sim.replaySeed,cx-205,195,410,24,15,Sand,bold,TextAnchor.MiddleCenter,true);
                }
                Type("ROUND "+ctx.round,cx-85,138,170,27,17,Sand,bold,TextAnchor.MiddleCenter,true);
            }
            if(!ctx.StepView&&(ctx.intro>0||ctx.result>0)){
                string label=ctx.result>0?(d.winner==0?"DRAW":(d.winner>0?d.left:d.right).fighter.title+" WINS"):
                    ctx.intro<20?"FIGHT":ctx.practice?"PRACTICE":"ROUND "+ctx.round;
                Type(label,cx-410,height*.31f,820,82,57,Gold,serif,TextAnchor.MiddleCenter,true);
            }
            if(ctx.practice){
                Chip(cx-286,141,156,ctx.slow?"-   HALF SPEED":"-   FULL SPEED",KeyCode.Minus,ctx.slow);
                Chip(cx-123,141,245,ctx.dummyGuard?"B    DUMMY BLOCK ON":"B    DUMMY BLOCK OFF",KeyCode.B,ctx.dummyGuard);
                if(ctx.paused)Type("HOLD "+ctx.GuardKey+"    BLOCK",cx+130,141,156,34,16,Parchment);
                else Chip(cx+130,141,156,ctx.capture?"C   MOCAP":"C   AUTHORED",KeyCode.C,ctx.capture);
                if(ctx.StepView){
                    Chip(cx-235,181,224,"PAUSED     /     .    STEP",KeyCode.Period,true);
                    Chip(cx+11,181,224,"P    RESUME",KeyCode.P);
                    return;
                }
                Type("J    "+Stages[ctx.Venue]+"     /     GAP  "+Mathf.RoundToInt((d.right.x-d.left.x)*110),cx-252,179,504,32,16,Parchment,bold,TextAnchor.MiddleCenter,true);
                Zone(cx-252,179,504,32,KeyCode.J);
            }
        }
        static readonly string[] movement={"L / R","UP","DOWN","SPACE"};
        static readonly string[] meaning={"Move","Dash","Guard","Jump"};
        static void Guide(Combatant p){
            float x=width*.5f-780,y=height-105;
            if(ctx.compact){
                var pinned=ctx.GuideDisarmed?CombatBook.Disarmed(p.fighter,ctx.guideSlot):CombatBook.Get(p.fighter,ctx.guideSlot);
                Paint(x,height-54,1560,54,RGB(10,10,13,234));
                Type(ctx.Layout+"    /    F1   MOVES    /    P   "+(ctx.paused?"RESUME":"PAUSE"),x+10,height-52,510,48,19,Parchment);
                var live=p.attack?.technique??pinned;
                string hint=ctx.practice?"SHIFT + "+ctx.Code(ctx.guideSlot)+"    "+pinned.name:live.name;
                Type(hint,x+533,height-52,505,48,21,Gold);
                Type(ctx.practice&&!string.IsNullOrEmpty(ctx.Readout)?ctx.Readout:
                    (live.defense==GuardKind.None?"NO AUTO GUARD":"COVER   "+live.defense)+"    /    "+live.damage+" DMG    /    `   MORE",x+1055,height-52,492,48,18,Steel);
                return;
            }
            Paint(0,y,width,105,RGB(10,10,13,233));
            Paint(0,y,width,2,Bronze);Paint(x,y+52,1560,1,Bronze);
            for(int i=0;i<4;i++){
                bool active=i==0?p.clip==1:i==1?p.dash>0:i==2?p.blocking:p.y>0;
                var aliases=ctx.motionKeys;
                string key=aliases.Length!=5?movement[i]:i==0?aliases[0]+" / "+aliases[1]:
                    aliases[i==1?3:i==2?2:4].ToString();
                Key(key,x+129*i,y+13,65,active?Gold:Bronze);
                Type(meaning[i],x+129*i+68,y+11,58,31,16,active?Gold:Parchment);
            }
            for(int i=0;i<6;i++){
                float k=x+523+i*146;
                bool active=i<4?p.attack?.technique?.slot%4==i:i==4?p.clip==7:p.clip==8||p.energy==100;
                Key(ctx.Button(i),k,y+13,31,active?Gold:Bronze);
                Type(i<4?p.strokes.Preview(p,i).shortName:i==4?p.fighter.distance.name:"Special",k+37,y+8,103,35,17,active?Gold:Parchment,bold,TextAnchor.MiddleLeft);
                if(i==4)Gauge(k+37,y+39,103,8,100*(1-p.rangeCooldown/(float)Mathf.Max(1,p.fighter.distance.cooldown)),false,Steel);
            }
            Hint("P",ctx.paused?"Resume":"Pause",x+1410,y+13,32,145);
            Zone(x+1410,y+5,145,43,KeyCode.P);
            Chip(x,y+61,195,"F1    56 MOVES",KeyCode.F1,true);
            var current=p.attack?.technique??(ctx.GuideDisarmed?CombatBook.Disarmed(p.fighter,ctx.guideSlot):CombatBook.Get(p.fighter,ctx.guideSlot));
            string prompt=ctx.InputLabel(current.slot);
            int directionRow=p.strokes.DirectionRow;
            if(p.attack?.closingRoute!=null)prompt=ctx.TranslateKeys(p.attack.closingRoute.input);
            else if(p.attack==null&&directionRow!=0)
                prompt=directionRow==28?"ADVANCE":directionRow==8?"COUNTER":
                    directionRow==36?"LOW STANCE":StrokeBuffer.Labels[directionRow/4];
            Type(p.attack==null&&directionRow!=0?prompt+"    /    CHOOSE AN ATTACK":prompt+"    "+current.shortName,x+211,y+61,400,34,17,p.attack?.technique!=null?Gold:Sand,bold,TextAnchor.MiddleLeft);
            if(ctx.practice)Type(ctx.Readout,x+635,y+61,576,34,17,Steel);
            else{
                Chip(x+654,y+61,164,"H    "+blood[ctx.gore],KeyCode.H);
                Chip(x+829,y+61,161,ctx.Muted?"M    MUTED":"M    SOUND",KeyCode.M);
                Chip(x+1001,y+61,161,ctx.illustrated?"G    ARTWORK":"G    3D",KeyCode.G);
            }
            Hint("R","Restart",x+1255,y+65,32,142);Zone(x+1255,y+58,142,42,KeyCode.R);
            Hint("ESC","Roster",x+1410,y+65,54,143);Zone(x+1410,y+58,143,42,KeyCode.Escape);
        }
    }
}
