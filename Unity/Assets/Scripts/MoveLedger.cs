using UnityEngine;

namespace Gladiators
{
    public sealed partial class BattleArena
    {
        internal bool guideOpen,altKeys;
        internal string personalKeys="";
        internal const string Bindable="ASDFEQJKL;UIYZNTVXW0123456789";
        internal static bool ValidLayout(string keys){
            if(keys==null||keys.Length!=6)return false;
            for(int i=0;i<6;i++)if(Bindable.IndexOf(keys[i])<0||keys.IndexOf(keys[i])!=i)return false;
            return true;
        }
        internal string ActiveKeys=>altKeys?(personalKeys.Length==6?personalKeys:"JKL;UI"):"ASDFEQ";
        internal string Button(int slot)=>ActiveKeys[slot].ToString();
        internal string InputLabel(int slot){
            switch(slot/4){
                case 2:return "Back + "+Button(slot%4);
                case 7:return "Forward + "+Button(slot%4);
                case 9:return GuardKey+" + "+Button(slot%4);
                default:return TranslateKeys(StrokeBuffer.Label(slot));
            }
        }
        internal string Code(int slot)=>TranslateKeys(StrokeBuffer.Code(slot));
        // Translate isolated control tokens in arena instructions only. Keep
        // historical chapters, proper nouns and the article "A" intact.
        internal string Instructions(string value){
            if(!altKeys||string.IsNullOrEmpty(value))return value;
            return System.Text.RegularExpressions.Regex.Replace(value,@"(?<!['’])\b([SDFEQ]|A(?=  | and S|,| \+| to | for | uses | opens | is ))\b",
                m=>Button("ASDFEQ".IndexOf(m.Value[0])));
        }
        internal string TranslateKeys(string value){
            if(!altKeys)return value;
            var text=value.ToCharArray();
            for(int i=0;i<text.Length;i++){
                int index="ASDF".IndexOf(text[i]);
                if(index>=0&&(i+1==text.Length||!char.IsLower(text[i+1])))text[i]=ActiveKeys[index];
            }
            return new string(text);
        }
        internal int guideSlot, demoSlot=-1;
        bool pausedBeforeGuide;
        internal bool showCombinations;
        internal bool GuideDisarmed=>duel!=null&&duel.left.disarmed;
        internal int seriesIndex,seriesPage;
        internal CombatBook.Series demoSeries;
        void PreviewSeries(CombatBook.Series series,int beat,float carry=0){
            if(beat==0){
                if(still<=0&&zoom==0)angle=ReviewAngle;
                demonstrator=new Combatant(left.fighter,1);
            }
            else demonstrator.attack.connected=true; // solo preview assumes successful contacts
            demoSeries=series;demoStep=beat;demoAge=carry;
            var move=series.At(beat);
            Duel.BeginCommand(demonstrator,move,beat==2?series:null);
            demoSlot=move.slot;
            demonstrator.clip=demoClip=move.pose;
            demoTotal=move.hit+(beat==2?move.recovery:System.Math.Max(3,move.recovery/3));
        }
        internal void SelectTechnique(int slot){
            if(!guideOpen)return;
            if(showCombinations){
                if((uint)(slot-CombatBook.Count)<3)seriesIndex=slot-CombatBook.Count;
            }else if((uint)slot<CombatBook.Count)guideSlot=slot;
        }
        void PreviewCommand(int slot){
            demoSeries=null;
            if(still<=0&&zoom==0)angle=ReviewAngle;
            var f=left.fighter;
            var move=CombatBook.Get(f,slot);
            demonstrator=new Combatant(f,1);
            Duel.BeginCommand(demonstrator,move);
            demonstrator.clip=demoClip=move.ranged?7:move.pose;
            demoAge=0;demoStep=0;demoSlot=slot;
            demoTotal=demonstrator.attack.total;
        }
        void ReplayMove(){
            if(demoSeries!=null)PreviewSeries(demoSeries,0);
            else if(demoSlot>=0)PreviewCommand(demoSlot);
            else Demo(demoClip);
        }
        bool GuideControls(){
            if(history>=0)return false;
            bool list=duel==null&&!armory;
            bool toggle=list?Press(KeyCode.L)&&(query==null||click==KeyCode.L):Press(KeyCode.F1);
            if(!guideOpen){
                if(!toggle)return false;
                query=null;rotating=false;showCombinations=false;seriesPage=0;
                guideOpen=true;pausedBeforeGuide=paused;
                if(duel!=null){paused=true;input=default;}
                return true;
            }
            if(Press(KeyCode.Tab)&&!GuideDisarmed){showCombinations=!showCombinations;return true;}
            bool play=(duel==null||practice)&&(Press(KeyCode.Return)||Press(KeyCode.KeypadEnter));
            if(toggle||Press(KeyCode.Escape)||play){
                guideOpen=false;paused=pausedBeforeGuide;
                if(play&&duel==null){
                    if(!armory){
                        armory=true;illustrated=false;zoom=pose=0;
                        angle=ReviewAngle;still=1.6f;hideGear=repeat=false;
                    }
                    if(showCombinations)PreviewSeries(CombatBook.Page(left.fighter,seriesIndex,seriesPage),0);
                    else PreviewCommand(guideSlot);
                }else if(play){
                    var actor=duel.left;
                    actor.buttons.Clear();
                    if(showCombinations)Duel.QueueSeries(actor,CombatBook.Page(actor.fighter,seriesIndex,seriesPage));
                    else Duel.QueueCommand(actor,GuideDisarmed?CombatBook.Disarmed(actor.fighter,guideSlot):CombatBook.Get(actor.fighter,guideSlot));
                    paused=false;
                }
                return true;
            }
            if(showCombinations){
                if(Press(KeyCode.PageUp))seriesPage=(seriesPage+15)%16;
                if(Press(KeyCode.PageDown))seriesPage=(seriesPage+1)%16;
                if(Press(KeyCode.UpArrow)||Press(KeyCode.LeftArrow))seriesIndex=(seriesIndex+2)%3;
                if(Press(KeyCode.DownArrow)||Press(KeyCode.RightArrow))seriesIndex=(seriesIndex+1)%3;
                if(Press(KeyCode.Home))seriesIndex=0;
                if(Press(KeyCode.End))seriesIndex=2;
                return true;
            }
            if(Press(KeyCode.PageUp))guideSlot=(guideSlot+42)%56;
            if(Press(KeyCode.PageDown))guideSlot=(guideSlot+14)%56;
            if(Press(KeyCode.UpArrow))guideSlot=(guideSlot+55)%56;
            if(Press(KeyCode.DownArrow))guideSlot=(guideSlot+1)%56;
            if(Press(KeyCode.LeftArrow))guideSlot=(guideSlot+49)%56;
            if(Press(KeyCode.RightArrow))guideSlot=(guideSlot+7)%56;
            if(Press(KeyCode.Home))guideSlot=0;
            if(Press(KeyCode.End))guideSlot=55;
            return true;
        }
    }

    public static partial class ArenaHud
    {
        static void SeriesGuide(Fighter f,float x,float y,bool roster,bool practice){
            Type("CHAINS   "+(ctx.seriesPage+1)+" / 16",x+503,y+7,259,64,23,Gold,serif);
            Chip(x+744,y+23,64,"<",KeyCode.PageUp);
            Chip(x+814,y+23,64,">",KeyCode.PageDown);
            Chip(x+901,y+23,323,"TAB    SINGLE TECHNIQUES",KeyCode.Tab);
            Chip(x+1250,y+23,258,"ESC    RETURN",KeyCode.Escape);
            Type("48 combinations    /    PgUp and PgDn change pages. Choose a row with the arrows. Land both opening hits to earn the finish.",
                x+33,y+88,1475,43,20,Parchment,body,TextAnchor.MiddleLeft);
            string[] titles={"OPENING","FOLLOW-UP","FINISH"};
            for(int beat=0;beat<3;beat++)
                Type(titles[beat],x+319+beat*398,y+146,379,37,17,Gold,bold,TextAnchor.MiddleLeft);
            for(int i=0;i<3;i++){
                var row=CombatBook.Page(f,i,ctx.seriesPage);
                float top=y+191+i*166;
                bool active=ctx.seriesIndex==i;
                bool hover=Hot(x+21,top,1498,152);
                Paint(x+21,top,1498,152,active?RGB(95,50,25):hover?RGB(63,49,36):RGB(38,34,30));
                if(active)Paint(x+21,top,4,152,Gold);
                Zone(x+21,top,1498,152,KeyCode.None,-100-CombatBook.Count-i);
                Type(ctx.TranslateKeys(row.input),x+46,top+19,251,60,31,Gold,serif,TextAnchor.MiddleLeft);
                Type(row.Intent.ToUpperInvariant(),x+46,top+81,250,44,17,Sand,bold,TextAnchor.MiddleLeft);
                for(int beat=0;beat<3;beat++){
                    var m=row.At(beat);
                    float l=x+319+beat*398;
                    Paint(l-18,top+20,1,111,Bronze);
                    // Preserve the strike name when the footwork cue is long.
                    int split=m.name.LastIndexOf(" / ",System.StringComparison.Ordinal);
                    if(split>0&&m.name.Length>24){
                        Type(m.name.Substring(0,split),l,top+6,362,25,17,Sand,body,TextAnchor.MiddleLeft);
                        Type(m.name.Substring(split+3),l,top+31,362,30,21,Parchment,bold,TextAnchor.MiddleLeft);
                    }else Type(m.name,l,top+9,362,52,21,Parchment,bold,TextAnchor.MiddleLeft);
                    string target=m.line==1?"Head":m.line==3?"Legs":"Body";
                    Type(m.impact+"    /    "+target,l,top+60,356,37,18,Sand,body,TextAnchor.MiddleLeft);
                    Type(m.damage+" base damage     /     "+m.hit+"f to contact",l,top+95,367,40,16,Steel,body,TextAnchor.MiddleLeft);
                }
            }
            Paint(x+23,y+701,1494,1,Bronze);
            Type("Release directions and Shift. Land each hit to continue. A block or miss stops the chain. Use Enter in practice to try it.",
                x+33,y+720,1482,46,20,Gold,serif,TextAnchor.MiddleLeft);
            Type(roster?"The armory shows the complete motion. In a fight, each strike must reach its target.":
                practice?"Start within striking distance of your practice opponent.":"Reactions, spacing and fatigue affect the outcome.",
                x+33,y+791,1090,46,17,Sand,body,TextAnchor.MiddleLeft);
            if(roster||practice)Chip(x+1148,y+797,359,roster?"ENTER    PREVIEW COMBO":"ENTER    TRY IN PRACTICE",KeyCode.Return,true);
            else Type("F1    RETURN TO MATCH",x+1148,y+797,359,34,17,Gold);
        }
        static void MoveGuide(Fighter fighter,bool roster,bool practice){
            int current=ctx.guideSlot,page=current/14;
            float x=(width-1540)*.5f,y=(height-858)*.5f;
            Paint(0,0,width,height,RGB(5,7,10,232));
            Plate(x,y,1540,858,RGB(24,22,21),Bronze);
            Paint(x+3,y+3,1534,75,RGB(73,24,22));
            Type(fighter.title,x+25,y+5,490,68,36,Parchment,serif,TextAnchor.MiddleLeft);
            if(ctx.showCombinations){SeriesGuide(fighter,x,y,roster,practice);return;}
            Type("MOVES   "+(page+1)+" / 4",x+506,y+8,188,62,22,Gold,serif);
            if(!ctx.GuideDisarmed)Chip(x+698,y+23,217,"TAB    LINKED ATTACKS",KeyCode.Tab);
            else Type("DISARMED",x+698,y+8,217,62,20,Gold);
            Chip(x+928,y+23,182,"PGUP    PREVIOUS",KeyCode.PageUp);
            Chip(x+1120,y+23,182,"PGDN    NEXT",KeyCode.PageDown);
            Chip(x+1312,y+23,202,"ESC    RETURN",KeyCode.Escape);
            Type(ctx.GuideDisarmed?"Empty-hand alternatives     /     Weapon unavailable":
                "Hold forward, back or "+ctx.GuardKey+" with "+ctx.Button(0)+" "+ctx.Button(1)+" "+ctx.Button(2)+" "+ctx.Button(3)+" for 12 more attacks.    "+ctx.Button(4)+"    "+fighter.distance.name+"       "+ctx.Button(5)+"    "+fighter.specialName+"   (full meter)",
                x+32,y+83,1476,36,19,Parchment);
            Paint(x+770,y+133,1,558,Bronze);
            for(int side=0;side<2;side++){
                float l=x+21+side*759;
                void Cell(string label,float dx,float w,float top,Color tint,bool left=false,float size=18){
                    Type(label,l+dx,y+top,w,37,size,tint,bold,left?TextAnchor.MiddleLeft:TextAnchor.MiddleCenter);
                }
                Cell("INPUT",10,152,120,Sand,true,15);
                Cell("CODE",166,63,120,Gold,true,15);
                Cell("SHIFT + CODE TO START",240,219,120,Gold,true,15);
                Cell("IMPACT",467,90,120,Sand,false,15);
                Cell("DMG",562,53,120,Sand,false,15);
                Cell("AUTO COVER",623,102,120,Sand,false,15);
                Paint(l,y+156,738,1,Bronze);
                for(int row=0;row<7;row++){
                    int slot=page*14+side*7+row;
                    CombatMove m=ctx.GuideDisarmed?CombatBook.Disarmed(fighter,slot):CombatBook.Get(fighter,slot);
                    float top=159+row*76;
                    bool active=current==slot,hover=Hot(l,y+top,738,73);
                    if(active||hover||row%2==0)Paint(l,y+top,738,73,active?RGB(103,53,26):hover?RGB(64,50,37):RGB(36,33,31));
                    if(active)Paint(l,y+top,4,73,Gold);
                    Zone(l,y+top,738,73,KeyCode.None,-100-slot);
                    Cell(ctx.InputLabel(slot),10,152,top,Gold,true,18);
                    Cell(ctx.Code(slot),166,65,top,Gold,true,19);
                    Cell(m.impact.ToString(),467,90,top,Sand,false,17);
                    Cell(m.damage.ToString(),562,53,top,Parchment);
                    Cell(m.defense==GuardKind.None?"None":m.defense.ToString(),623,102,top,Steel,false,17);
                    Cell(m.name,10,708,top+33,Parchment,true,21);
                }
            }
            Paint(x+23,y+701,1494,1,Bronze);
            var selected=ctx.GuideDisarmed?CombatBook.Disarmed(fighter,current):CombatBook.Get(fighter,current);
            string target=selected.line==1?"Head":selected.line==3?"Legs":"Body";
            Type("SHIFT + "+ctx.Code(current)+"     "+selected.name,x+32,y+709,625,45,22,Gold,serif,TextAnchor.MiddleLeft);
            Type(target+"     /     Reach  "+selected.range+"     /     Impact  "+selected.hit+"f     /     Recovery  "+selected.recovery+"f",
                x+666,y+709,838,45,20,Parchment,bold,TextAnchor.MiddleRight);
            Type("Hold Shift and type "+ctx.Code(current)+" within 0.45 s per key. Release Shift for chains. Ctrl + arrows zooms a label.",
                x+32,y+755,1476,36,20,Parchment,body,TextAnchor.MiddleLeft);
            Type("Press "+ctx.GuardKey+" just before impact and hold through the hit to parry. Press early in your attack to feint.",
                x+32,y+796,1110,37,17,Steel,body,TextAnchor.MiddleLeft);
            if(roster||practice)Chip(x+1148,y+797,359,roster?"ENTER    PREVIEW IN ARMORY":"ENTER    TRY IN PRACTICE",KeyCode.Return,true);
            else Type("F1    RETURN TO MATCH",x+1148,y+797,359,34,17,Gold);
        }
    }
}
