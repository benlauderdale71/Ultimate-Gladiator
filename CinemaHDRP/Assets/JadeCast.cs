using System;
using System.IO;
using UnityEngine;

namespace Gladiators
{
    public static partial class ArenaHud
    {
        internal static Texture2D CastFaces { get { CourtArt();return icons; } }
        internal static Texture2D CastWreath { get { CourtArt();return laurels; } }
    }

    public sealed partial class BattleArena
    {
        internal string CastOrigin(int n)=>book.entries[n-1].origin;
        internal string CastDetail(int n){
            var f=roster.fighters[book.slots[n-1]];
            return CastOrigin(n)+"    /    "+(f.unarmed?f.style:f.prop);
        }
    }

    public sealed partial class JadePlayer
    {
        int castA=13, castB=17, pickA, pickB;
        bool casting, pickingLeft;

        string query="";
        void ReadCasting()
        {
            var args=Environment.GetCommandLineArgs();
            int flag=Array.IndexOf(args,"-jadePair");
            if(flag>=0 && flag+1<args.Length)ParsePair(args[flag+1]);
#if UNITY_EDITOR
            if(File.Exists("Logs/Cast.once")){
                ParsePair(File.ReadAllText("Logs/Cast.once").Trim());
                File.Delete("Logs/Cast.once");
            }
#endif
        }
        bool ParsePair(string input)
        {
            var parts=input.Split(',');
            if(parts.Length!=2||!int.TryParse(parts[0],out int a)||!int.TryParse(parts[1],out int b)||
                a==b||a<1||b<1||a>actors.CastCount||b>actors.CastCount){
                Debug.LogWarning("Jade requires two distinct roster numbers, for example 13,17.");
                return false;
            }
            castA=a;castB=b;return true;
        }
        void Recast()
        {
            casting=paused=false;
            viking.Dispose();samurai.Dispose();
            actors.Cast(castA,castB);
            Begin(seed,false);
            viking=new PrincipalLook(actors.Principal(0));
            samurai=new PrincipalLook(actors.Principal(1));
            viking.Apply();samurai.Apply();
            Debug.Log($"Jade cast {castA}/{castB}   {actors.Billing(castA)} / {actors.Billing(castB)}");
        }
        bool HandleCasting()
        {
            if(recording||awaitingRead||still)return false;
#if UNITY_EDITOR
            if(warm==0 && File.Exists("Logs/Cast.once")){
                ReadCasting();Recast();return true;
            }
            if(warm==0 && File.Exists("Logs/Still.once")){
                File.Delete("Logs/Still.once");Still();return true;
            }
            if(warm==0 && File.Exists("Logs/Take.once")){
                int.TryParse(File.ReadAllText("Logs/Take.once").Trim(),out int length);
                File.Delete("Logs/Take.once");Begin(seed,true);
                reviewFrames=Mathf.Clamp(length,0,3000);return true;
            }
            if(warm==0 && File.Exists("Logs/SelectorReview.once")){
                File.Delete("Logs/SelectorReview.once");
                OpenCasting();
                StartCoroutine(ReviewSelector());
                return true;
            }
#endif
            if(Input.GetKeyDown(KeyCode.F2)){
                if(casting)casting=false;else OpenCasting();
                return true;
            }
            if(!casting)return false;
            if(Input.GetKeyDown(KeyCode.Escape))casting=false;
            return true;
        }

        static readonly Color Brass=new Color32(233,183,106,255);
        static readonly Color Glacier=new Color32(140,209,228,255);
        static readonly Color Ivory=new Color32(250,239,211,255);
        static readonly Color Stone=new Color32(186,178,162,255);
        static readonly Color Ink=new Color32(11,15,19,255);
        static readonly Color Edge=new Color32(97,81,61,255);
        GUIStyle small, caption, displayName, title, search;
        Texture2D faces, wreath;
        int[] matches;

#if UNITY_EDITOR
        // Capture the composited Game view, including the selector, on request.
        System.Collections.IEnumerator ReviewSelector(){
            yield return new WaitForEndOfFrame();
            var image=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
            var old=RenderTexture.active;
            try{
                RenderTexture.active=null;
                image.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0,false);
                File.WriteAllBytes("Logs/SelectorReview.png",image.EncodeToPNG());
            }finally{RenderTexture.active=old;Destroy(image);}
        }
#endif

        void OpenCasting()
        {
            casting=true;pickingLeft=true;pickA=castA;pickB=castB;query="";
        }

        void LoadMenu()
        {
            if(small!=null && matches!=null && faces && wreath)return;
            matches=new int[actors.CastCount];
            faces=ArenaHud.CastFaces;
            wreath=ArenaHud.CastWreath;
            var font=Resources.Load<Font>("MarcellusSC-Regular");
            GUIStyle Text(int size,bool heading=false){
                var style=new GUIStyle(GUI.skin.label){
                    fontSize=size,alignment=TextAnchor.MiddleCenter,
                    wordWrap=false,clipping=TextClipping.Clip,
                    padding=new RectOffset(),richText=false
                };
                if(heading && font)style.font=font;
                style.normal.textColor=Color.white;
                return style;
            }
            small=Text(17);caption=Text(21);displayName=Text(34,true);title=Text(39,true);
            search=new GUIStyle(GUI.skin.textField){
                fontSize=20,alignment=TextAnchor.MiddleLeft,
                padding=new RectOffset(13,34,0,0)
            };
        }
        static void Fill(Rect r,Color color){
            GUI.color=color;GUI.DrawTexture(r,Texture2D.whiteTexture);
        }
        static void Label(Rect r,string text,GUIStyle style,Color color,TextAnchor align=TextAnchor.MiddleCenter){
            GUI.color=color;style.alignment=align;
            int size=style.fontSize;
            float w=style.CalcSize(new GUIContent(text)).x;
            if(w>r.width)style.fontSize=Mathf.Max(13,Mathf.FloorToInt(size*r.width/w));
            GUI.Label(r,text,style);style.fontSize=size;
        }
        void Portrait(Rect r,int number,Color tone,float rim,bool active=true){
            Fill(r,tone);
            int id=number-1;
            GUI.color=active?Color.white:new Color(.8f,.8f,.8f);
            // Crop the atlas around each face instead of squeezing wide portraits.
            var frame=new Rect(r.x+rim,r.y+rim,r.width-2*rim,r.height-2*rim);
            float ratio=(frame.width/frame.height)/(304f/208f);
            float u=.965f*Mathf.Min(1,ratio),v=.965f*Mathf.Min(1,1/ratio);
            GUI.DrawTextureWithTexCoords(frame,faces,new Rect((id%19+.5f-u*.5f)/19f,
                1-(id/19+.5f+v*.5f)/6f,u/19f,v/6f));
        }
        void PrincipalCard(bool leftSide){
            int number=leftSide?pickA:pickB;
            bool selected=leftSide==pickingLeft;
            Color tone=leftSide?Brass:Glacier;
            Rect panel=new Rect(leftSide?40:890,98,670,140);
            bool hot=panel.Contains(Event.current.mousePosition);
            Fill(panel,selected?tone:hot?Ivory:Edge);
            Fill(new Rect(panel.x+2,100,666,136),leftSide?new Color32(39,29,24,255):new Color32(17,31,39,255));
            Portrait(new Rect(leftSide?50:1360,108,190,120),number,selected?tone:Edge,1);
            float x=leftSide?262:911;
            var align=leftSide?TextAnchor.MiddleLeft:TextAnchor.MiddleRight;
            string label=leftSide?"LEFT":"RIGHT";
            Label(new Rect(x,111,426,25),selected?label+"     /     SELECTING":label,small,tone,align);
            Label(new Rect(x,137,426,46),actors.Billing(number),displayName,Ivory,align);
            Label(new Rect(x,187,426,30),actors.CastDetail(number),caption,Stone,align);
            if(GUI.Button(panel,GUIContent.none,GUIStyle.none))pickingLeft=leftSide;
        }
        void Pick(int number,bool leftSide){
            if(leftSide)pickA=number;else pickB=number;
            pickingLeft=!leftSide;
            query="";GUI.FocusControl(null);
        }
        void DrawCasting()
        {
            LoadMenu();
            float scale=Mathf.Min(Screen.width/1600f,Screen.height/900f);
            var old=GUI.matrix;var tint=GUI.color;
            Fill(new Rect(0,0,Screen.width,Screen.height),new Color32(5,8,12,224));
            GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1600*scale)*.5f,(Screen.height-900*scale)*.5f,0),
                Quaternion.identity,new Vector3(scale,scale,1));
            try{
                Label(new Rect(40,22,408,48),"B L O O D L I N E S   O F   W A R",small,Brass,TextAnchor.MiddleLeft);
                Label(new Rect(490,15,620,60),"JADE GATE",title,Ivory);
                var close=new Rect(1370,21,190,47);
                Label(close,"RETURN    /    F2",small,close.Contains(Event.current.mousePosition)?Ivory:Stone,TextAnchor.MiddleRight);
                if(GUI.Button(close,GUIContent.none,GUIStyle.none)){casting=false;return;}
                Fill(new Rect(40,81,1520,1),Edge);
                PrincipalCard(true);PrincipalCard(false);
                GUI.color=Color.white;
                GUI.DrawTexture(new Rect(732,105,136,126),wreath,ScaleMode.ScaleToFit);
                Label(new Rect(742,138,116,58),"VS",displayName,Ivory);

                var ev=Event.current;
                bool enter=ev.type==EventType.KeyDown&&(ev.keyCode==KeyCode.Return||ev.keyCode==KeyCode.KeypadEnter);
                if(ev.type==EventType.KeyDown&&ev.keyCode==KeyCode.Tab){pickingLeft=!pickingLeft;ev.Use();}
                if(enter)ev.Use();
                GUI.color=Color.white;
                GUI.SetNextControlName("JadeFilter");
                query=GUI.TextField(new Rect(40,259,365,42),query,42,search);
                if(query.Length==0 && GUI.GetNameOfFocusedControl()!="JadeFilter")
                    Label(new Rect(55,260,328,40),"Search by name or region",small,Stone,TextAnchor.MiddleLeft);
                if(query.Length!=0){
                    var clear=new Rect(360,260,43,40);
                    Label(clear,"×",caption,Brass);
                    if(GUI.Button(clear,GUIContent.none,GUIStyle.none)){query="";GUI.FocusControl(null);}
                }
                int count=0;
                for(int i=0;i<actors.CastCount;i++){
                    int n=Bloodlines.Publication(i);
                    if(query.Length==0||actors.Billing(n).IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0||
                       actors.CastOrigin(n).IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0)
                        matches[count++]=n;
                }
                var accent=pickingLeft?Brass:Glacier;
                int hover=0;
                for(int i=0;i<count;i++){
                    int n=matches[i];
                    var r=new Rect(42+80*(i%19),322+74*(i/19),76,70);
                    bool hot=r.Contains(ev.mousePosition),a=n==pickA,b=n==pickB;
                    if(hot)hover=n;
                    Portrait(r,n,hot?Ivory:a?Brass:b?Glacier:Edge,hot||a||b?3:1,hot||a||b);
                    if(a||b){
                        var flag=new Rect(r.x,r.yMax-21,a&&b?39:23,21);
                        Fill(flag,a?Brass:Glacier);
                        Label(flag,a&&b?"L/R":a?"L":"R",small,Ink);
                    }
                    if(hot && ev.type==EventType.MouseDown&&(ev.button==0||ev.button==1)){
                        Pick(n,ev.button==0&&pickingLeft);ev.Use();
                    }
                }
                if(count==0)Label(new Rect(250,470,1100,68),"No matches. Try a different name or region.",caption,Stone);
                string hint=pickingLeft?"Choose the left fighter":"Choose the right fighter";
                if(hover!=0)hint=actors.Billing(hover)+"     /     "+actors.CastOrigin(hover);
                Label(new Rect(425,258,750,44),hint,caption,accent);
                Label(new Rect(1190,258,370,44),count+" FIGHTERS     /     TAB TO SWITCH",small,Stone,TextAnchor.MiddleRight);
                Fill(new Rect(40,782,1520,1),Edge);
                Label(new Rect(40,806,475,60),"RIGHT CLICK    /    SET RIGHT FIGHTER",small,Glacier,TextAnchor.MiddleLeft);
                Label(new Rect(1080,806,480,60),"F5   REPLAY       R   NEW FIGHT       F8   4K STILL",small,Stone,TextAnchor.MiddleRight);
                bool distinct=pickA!=pickB;
                var start=new Rect(565,801,470,68);
                Fill(start,!distinct?Edge:start.Contains(ev.mousePosition)?Ivory:Brass);
                Label(start,distinct?"Start cinematic fight":"Pick different fighters",displayName,Ink);
                if(enter && query.Length>0){if(count>0)Pick(matches[0],pickingLeft);return;}
                if(distinct&&(enter||GUI.Button(start,GUIContent.none,GUIStyle.none))){
                    castA=pickA;castB=pickB;Recast();
                }
            }finally{GUI.matrix=old;GUI.color=tint;}
        }
    }
}
