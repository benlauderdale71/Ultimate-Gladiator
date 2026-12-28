// On-screen text and key adapters for testing MoveLedger without the editor.
// This runs the real page selection, preview, controls, archive and Duel code.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine
{
    enum KeyCode { None, Tab, L, F1, Return, KeypadEnter, Escape, PageUp, PageDown, UpArrow, DownArrow,
        LeftArrow, RightArrow, Home, End }
    struct Color {}
    enum TextAnchor { MiddleLeft, MiddleCenter, MiddleRight }
}
namespace Gladiators
{
    public static partial class ArenaHud
    {
        const int width=1600,height=900;
        static readonly Color Gold,Parchment,Sand,Steel,Bronze;
        static readonly object bold=null,serif=null,body=null;
        static BattleArena ctx;
        static readonly List<string> text=new List<string>();
        static readonly HashSet<int> rows=new HashSet<int>();
        static Color RGB(params int[] rgba)=>default;
        static bool Hot(params float[] rect)=>false;
        static void Paint(params object[] values){}
        static void Plate(params object[] values){}
        static void Chip(params object[] values){}
        static void Type(string label,params object[] format)=>text.Add(label);
        static void Zone(float x,float y,float w,float h,KeyCode key,int id){
            if(x<0||x+w>width||y<0||y+h>height||!rows.Add(-100-id))throw new Exception("Invalid row region");
        }
        internal static void CheckSeries(BattleArena menu,Fighter f){
            text.Clear();rows.Clear();ctx=menu;
            MoveGuide(f,true,false);
            if(rows.Count!=3)throw new Exception("Missing combination rows");
            for(int i=0;i<3;i++){
                var line=CombatBook.Combination(f,i);
                if(!rows.Contains(CombatBook.Count+i)||!text.Contains(line.input))throw new Exception("Missing series input");
                int cursor=text.IndexOf(line.input)+1;
                for(int j=0;j<3;j++){
                    string name=line.At(j).name;
                    int divider=name.LastIndexOf(" / ",StringComparison.Ordinal);
                    int start=text.IndexOf(name,cursor);
                    if(divider>0&&name.Length>24){
                        start=text.IndexOf(name.Substring(0,divider),cursor);
                        if(start<0||start+1>=text.Count||text[start+1]!=name.Substring(divider+3))
                            throw new Exception("Missing or reordered split stroke "+name);
                        cursor=start+2;
                    }else{
                        if(start<0)throw new Exception("Missing series stroke "+name);
                        cursor=start+1;
                    }
                }
            }
        }
        internal static void CheckPage(BattleArena menu,Fighter f,int page){
            text.Clear();rows.Clear();ctx=menu;
            MoveGuide(f,true,false);
            if(rows.Count!=14)throw new Exception("Incorrect number of rows");
            for(int slot=14*page;slot<14*(page+1);slot++){
                var m=CombatBook.Get(f,slot);
                string key="ASDF"[slot%4].ToString();
                string entry=slot/4==2?"Back + "+key:slot/4==7?"Forward + "+key:
                    slot/4==9?"DOWN + "+key:StrokeBuffer.Label(slot);
                if(!rows.Contains(slot)||!text.Contains(entry)||!text.Contains(m.name))
                    throw new Exception("Missing command "+f.number+"/"+slot);
            }
        }
    }
    public sealed partial class BattleArena
    {
        internal string GuardKey=>"DOWN";
        sealed class Preview { public Fighter fighter; }
        readonly Preview left=new Preview();
        Duel duel;
        Combatant demonstrator;
        KeyCode click,press;
        string query;
        InputFrame input;
        int history=-1,zoom,pose,demoClip,demoStep;
        float angle,still,demoAge,demoTotal;
        bool rotating,repeat,armory,illustrated,hideGear,paused,practice;
        float ReviewAngle=>42;
        bool Press(KeyCode key)=>press==key||click==key;
        void Demo(int clip)=>throw new Exception("Lost preview slot");
        void Tap(KeyCode key){
            press=key;
            Require(GuideControls(),"Guide failed to consume "+key);
            press=KeyCode.None;
        }
        internal static void CheckGuides(){
            var arena=new BattleArena();
            arena.roster=JsonUtility.FromJson<Roster>(Resources.Load<TextAsset>("Roster").text);
            arena.book=Bloodlines.Load(arena.roster);
            foreach(var f in arena.roster.fighters){
                arena.CheckFighter(f);
                var drill=new Duel(f,arena.roster.fighters[(f.id+1)%114],993+f.id){training=true};
                drill.left.disarmed=true;
                Duel.QueueCommand(drill.left,CombatBook.Get(f,0));
                drill.Step(default,default);
                Require(drill.left.attack?.technique==CombatBook.Disarmed(f,0)&&!drill.left.attack.ranged,"Disarm "+f.number);
            }
            arena.altKeys=true;
            var mapped=new HashSet<string>();
            for(int n=0;n<56;n++)Require(mapped.Add(arena.Code(n))&&arena.Code(n).Trim('J','K','L',';')=="","Alternate mapping");
            Require(arena.TranslateKeys("Down > In  +  A")=="Down > In  +  J","Direction letters");
            Require(!ValidLayout("ASDFEA")&&!ValidLayout("ASDFE")&&!ValidLayout("ASD!EQ")&&ValidLayout("ZYX123"),"Custom key validation");
            arena.personalKeys="ZYX123";
            Require(arena.Instructions("Use A and S. D and F. E uses Q. A warrior.")==
                "Use Z and Y. X and 1. 2 uses 3. A warrior.","Profile remapping");
            Require(arena.Instructions("Down > In  +  A     Strike")=="Down > In  +  Z     Strike","Profile command");
            mapped.Clear();
            for(int n=0;n<56;n++)Require(mapped.Add(arena.Code(n))&&arena.Code(n).Trim('Z','Y','X','1')=="","Custom move mapping");
            Require(arena.Button(4)=="2"&&arena.Button(5)=="3","Custom specials");
            Require(arena.InputLabel(8)=="Back + Z"&&arena.InputLabel(29)=="Forward + Y"&&
                arena.InputLabel(39)=="DOWN + 1","Custom held attack hints");
            Console.WriteLine("All 114 disarm substitutions and 56 alternate and custom codes passed.");
            Console.WriteLine("456 pages, 6,384 Armory commands, 6,384 practice commands, 114 profiles and live pause/restore checks passed.");
        }
        void CheckFighter(Fighter f){
            left.fighter=f;duel=null;armory=practice=paused=false;guideSlot=0;
            rotating=repeat=illustrated=true;pose=1;
            query="leg";press=KeyCode.L;Require(!GuideControls(),"L interrupted roster search");
            press=KeyCode.None;query=null;
            Tap(KeyCode.L);Require(guideOpen,"Roster L");
            ArenaHud.CheckPage(this,f,0);
            for(int page=1;page<=3;page++){
                Tap(KeyCode.PageDown);Require(guideSlot==page*14,"Page down");
                ArenaHud.CheckPage(this,f,page);
            }
            Tap(KeyCode.PageDown);Require(guideSlot==0,"Page wrap");
            Tap(KeyCode.PageDown);
            Tap(KeyCode.PageUp);Tap(KeyCode.UpArrow);Require(guideSlot==55,"Wrap up");
            Tap(KeyCode.DownArrow);Tap(KeyCode.RightArrow);Require(guideSlot==7,"Second column");
            Tap(KeyCode.LeftArrow);Require(guideSlot==0,"First column");
            var story=ReadAccount(f.id);
            var controls=story.chapters[f.id<20?story.chapters.Length-1:story.chapters.Length-2];
            for(int i=0;i<4;i++)Require(controls.body.Contains(CombatBook.Get(f,i).name),"Archive basics "+f.number);
            Require(controls.body.Contains(f.specialName)&&controls.body.Contains("Q "),"Archive special "+f.number);
            for(int s=0;s<56;s++){
                if(s>0)Tap(KeyCode.F1);
                SelectTechnique(s);Tap(KeyCode.Return);
                var m=CombatBook.Get(f,s);
                Require(!rotating&&!repeat&&!illustrated&&pose==0,"Armory view");
                Require(!guideOpen&&armory&&demoAge==0&&demoStep==0&&demoTotal==m.hit+m.recovery&&
                    demoSlot==s&&demoClip==(m.ranged?7:m.pose)&&demonstrator.attack.technique==m,"Armory "+f.number+"/"+s);
                ReplayMove();Require(demonstrator.attack.technique==m,"Repeat");
            }
            armory=false;
            var rival=roster.fighters[Relative(f.id,1)];
            duel=new Duel(f,rival,1);
            foreach(bool initial in new[]{true,false}){
                paused=initial;input.f=true;
                Tap(KeyCode.F1);Require(guideOpen&&paused&&!input.f,"Open while fighting");
                Tap(KeyCode.Return);Require(guideOpen&&paused&&duel.left.buttons.Count==0&&duel.left.attack==null,"Live fight injection");
                Tap(KeyCode.Escape);Require(!guideOpen&&paused==initial,"Restore pause");
            }
            practice=true;
            for(int s=0;s<56;s++){
                duel=new Duel(f,rival,1){training=true};
                Tap(KeyCode.F1);SelectTechnique(s);Tap(KeyCode.KeypadEnter);
                duel.Step(default,default);
                Require(!paused&&!guideOpen&&duel.left.attack?.technique==CombatBook.Get(f,s),"Practice "+f.number+"/"+s);
            }
            for(int i=0;i<3;i++){
                var series=CombatBook.Combination(f,i);
                armory=practice=false;duel=null;
                Tap(KeyCode.L);Tap(KeyCode.Tab);
                Require(showCombinations,"Tab view");
                ArenaHud.CheckSeries(this,f);
                SelectTechnique(CombatBook.Count+i);Tap(KeyCode.Return);
                Require(armory&&demoSeries==series&&demoSlot==series.first.slot,"Combo preview start");
                for(int j=1;j<3;j++){
                    PreviewSeries(series,j,.3f);
                    var clip=demonstrator.attack;
                    Require(clip.PreviousClip==series.clips[j-1]&&clip.BlendStartup==clip.hit,"Solo linked blend");
                    Require(demoAge==.3f&&demonstrator.attack.technique==series.At(j)&&demonstrator.attack.linkBeat==j,"Combo clip");
                }
                ReplayMove();Require(demoSeries==series&&demoSlot==series.first.slot&&demoStep==0,"Combo repeat");
                Require(demonstrator.attack.BlendStartup==0,"Preview repeated with a stale link");
                armory=false;practice=true;
                duel=new Duel(f,rival,1){training=true};
                duel.left.x=-.5f;duel.right.x=.5f;
                Tap(KeyCode.F1);Tap(KeyCode.Tab);SelectTechnique(CombatBook.Count+i);Tap(KeyCode.KeypadEnter);
                for(int j=0;j<150;j++)duel.Step(default,default);
                Require(duel.left.LastMove==series.last.slot&&duel.left.buttons.Count==0,"Combo practice "+f.number+" "+series.input);
            }
        }
    }
}
