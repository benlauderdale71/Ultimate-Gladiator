using UnityEngine;

namespace Gladiators
{
    /// <summary>Read-only presentation. The scene controller owns input and the fixed simulation clock.</summary>
    public static partial class ArenaHud
    {
        static readonly Color Ink = RGB(17, 15, 16), Black = RGB(6, 7, 9, 239);
        static readonly Color Parchment = RGB(255, 244, 214), Sand = RGB(217, 200, 168);
        static readonly Color Gold = RGB(246, 198, 111), Bronze = RGB(139, 104, 59);
        static readonly Color Steel = RGB(158, 213, 244), Crimson = RGB(145, 40, 34);
        static readonly Color Haze = RGB(5, 6, 9, 153), Glint = RGB(255, 249, 217, 63);
        internal static readonly string[] Stages = { "VALLEY OF ASH", "JADE GATE", "RAVEN FJORD", "RED AMPHITHEATRE",
            "THE COLOSSEUM",
            "THERMOPYLAE",
            "SAMURAI CASTLE",
            "VIKING LONGHOUSE",
            "EGYPTIAN TEMPLE",
            "MONGOLIAN STEPPE",
            "AZTEC PYRAMID",
            "MEDIEVAL CASTLE",
            "GREAT WALL OF CHINA",
            "AFRICAN SAVANNAH",
            "SCOTTISH HIGHLANDS",
            "PERSIAN PALACE",
            "SHAOLIN TEMPLE",
            "THE ARENA OF TIME" };
        static readonly string[] Keys = { "A", "S", "D", "F", "E", "Q" };
        static readonly GUIContent Content = new GUIContent();
        static readonly string[] Counts = MakeCounts();
        static GUIStyle serif, body, bold;
        static Texture2D metal, shade, diamond;
        static float width, height, scale;
        static GUIStyle reading;
        static string readLabel,priorLabel;
        static Rect readBox,priorBox;
        static float readSince;
        static bool readAllowed;
        // Record an index instead of caching GUI text after a page change.
        static int readerIndex,readerLabels,readerFound;
        static bool readingKeys;
        internal static int FocusIndex(int current,int move,int count){
            if(count<=0)return 0;
            return ((current+move)%count+count)%count;
        }
        internal static void InspectText(int direction){
            readerIndex=FocusIndex(readerIndex,direction,readerLabels);
        }
        static void FocusOutline(Rect r){
            GUI.color=Gold;
            var t=Texture2D.whiteTexture;
            GUI.DrawTexture(new Rect(r.x-2,r.y-2,r.width+4,2),t);
            GUI.DrawTexture(new Rect(r.x-2,r.yMax,r.width+4,2),t);
            GUI.DrawTexture(new Rect(r.x-2,r.y,2,r.height),t);
            GUI.DrawTexture(new Rect(r.xMax,r.y,2,r.height),t);
        }
        // Keep dense labels available at a legible size without changing
        // pointer targets. Only show the callout after a deliberate hover.
        static void ReadHover(){
            if(readingKeys){
                readerLabels=readerFound;
                if(readerIndex>=readerLabels)readerIndex=0;
            }else readerIndex=0;
            if(string.IsNullOrEmpty(readLabel)){priorLabel=null;return;}
            if(!readingKeys&&(readLabel!=priorLabel||readBox!=priorBox)){
                priorLabel=readLabel;priorBox=readBox;readSince=Time.unscaledTime;return;
            }
            if(readingKeys){
                FocusOutline(readBox);
                priorLabel=null;
            }else if(Time.unscaledTime-readSince<.35f)return;
            if(reading==null)reading=new GUIStyle(body){wordWrap=true,alignment=TextAnchor.MiddleLeft};
            reading.fontSize=Mathf.Max(18,Mathf.RoundToInt(23*scale));
            reading.normal.textColor=Parchment;
            Content.text=readingKeys?(readerIndex+1)+" / "+readerLabels+"    "+readLabel:readLabel;
            float sw=width*scale,sh=height*scale,pad=Mathf.Max(9,12*scale);
            float w=Mathf.Min(sw-12,Mathf.Min(Mathf.Max(370,610*scale),reading.CalcSize(Content).x+2*pad+2));
            if(w<=pad*2)return;
            float h=Mathf.Min(sh-12,reading.CalcHeight(Content,w-2*pad)+2*pad);
            float x=Mathf.Clamp(readBox.center.x-w*.5f,6,sw-w-6),y=readBox.yMax+8;
            if(y+h>sh-6)y=Mathf.Max(6,readBox.yMin-h-8);
            GUI.color=Gold;GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);
            GUI.color=Ink;GUI.DrawTexture(new Rect(x+2,y+2,w-4,h-4),Texture2D.whiteTexture);
            GUI.color=Color.white;
            GUI.Label(new Rect(x+pad,y+pad,w-pad*2,h-pad*2),Content,reading);
        }

        static Color RGB(byte r, byte g, byte b, byte a = 255) => new Color32(r, g, b, a);
        static string[] MakeCounts()
        {
            var counts = new string[101];
            for (int i = 0; i < counts.Length; i++) counts[i] = i.ToString();
            return counts;
        }

        static Texture2D Texture(int w, int h, System.Func<int, int, Color> sample)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.hideFlags = HideFlags.HideAndDontSave;
            tex.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    pixels[x + y * w] = sample(x, y);
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return tex;
        }

        static GUIStyle Face(Font font, FontStyle style)
        {
            return new GUIStyle
            {
                font = font, fontStyle = style, alignment = TextAnchor.MiddleCenter,
                clipping = TextClipping.Clip, richText = false, wordWrap = false
            };
        }

        static void Prepare()
        {
            if (metal && shade && diamond && serif != null) return;
            var fallback = GUI.skin.label.font ? GUI.skin.label.font : GUI.skin.font;
            var roman = Resources.Load<Font>("MarcellusSC-Regular");
            serif = Face(roman ? roman : fallback, FontStyle.Bold);
            body = Face(fallback, FontStyle.Normal);
            bold = Face(fallback, FontStyle.Bold);
            var grain = new System.Random(311);
            // A single neutral brushed texture tints the bronze, cloth and steel surfaces.
            metal = Texture(192, 72, (x, y) =>
            {
                float l = .70f + .235f * y / 71 + .025f * Mathf.Sin(y * 2.45f)
                    + .050f * (float)grain.NextDouble();
                return new Color(l, l, l, 1f);
            });
            shade = Texture(1, 64, (x, y) => new Color(1, 1, 1, Mathf.SmoothStep(0, 1, y / 63f)));
            diamond = Texture(48, 48, (x, y) => new Color(1, 1, 1,
                Mathf.Clamp01(24f - Mathf.Abs(x - 23.5f) - Mathf.Abs(y - 23.5f))));
        }

        // All coordinates are in a 1600 x 900 minimum field. Round only at the
        // last step so borders and adjacent bar fills share the same pixel edges.
        static Rect Box(float x, float y, float w, float h)
        {
            float l = Mathf.Round(x * scale), t = Mathf.Round(y * scale);
            return new Rect(l, t, Mathf.Max(1, Mathf.Round((x + w) * scale) - l),
                Mathf.Max(1, Mathf.Round((y + h) * scale) - t));
        }

        static void Paint(float x, float y, float w, float h, Color color, Texture2D texture = null)
        {
            if (w <= 0 || h <= 0) return;
            GUI.color = color;
            GUI.DrawTexture(Box(x, y, w, h), texture ? texture : Texture2D.whiteTexture);
        }

        static void Type(string text, float x, float y, float w, float h, float size, Color color,
                         GUIStyle style = null, TextAnchor anchor = TextAnchor.MiddleCenter, bool shadow = false)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (style == null) style = bold;
            GUI.color = Color.white;
            Content.text = text;
            style.alignment = anchor;
            var bounds = Box(x, y, w, h);
            int px = Mathf.Max(ctx!=null&&ctx.largeType?10:8, Mathf.RoundToInt(size * scale * (ctx!=null&&ctx.largeType&&size<=25?1.24f:1f)));
            style.fontSize = px;
            var measured = style.wordWrap ? new Vector2(bounds.width,style.CalcHeight(Content,bounds.width)) : style.CalcSize(Content);
            float fit = Mathf.Min(bounds.width / Mathf.Max(1, measured.x), bounds.height / Mathf.Max(1, measured.y));
            if (fit < 1) style.fontSize = Mathf.Max(ctx!=null&&ctx.largeType?Mathf.Min(px,10):6, Mathf.FloorToInt(px * fit));
            if(readAllowed&&text.Length>1){
                if(readingKeys){
                    if(readerFound++==readerIndex){readLabel=text;readBox=bounds;}
                }else if(style.fontSize<Mathf.Max(18,Mathf.RoundToInt(22*scale))&&
                         bounds.Contains(Event.current.mousePosition)){readLabel=text;readBox=bounds;}
            }
            if (shadow)
            {
                style.normal.textColor = Color.black;
                GUI.Label(Box(x + 1, y + 2, w, h), Content, style);
            }
            style.normal.textColor = color;
            GUI.Label(bounds, Content, style);
        }

        static void Stud(float x, float y, float d, Color c)
        {
            Paint(x - d * .5f, y - d * .5f, d, d, c, diamond);
        }

        static void Plate(float x, float y, float w, float h, Color color, Color rim)
        {
            Paint(x - 2, y - 2, w + 4, h + 6, Haze);
            Paint(x, y, w, h, rim, metal);
            Paint(x + 1.5f, y + 1.5f, w - 3, h - 3, Ink);
            Paint(x + 3, y + 3, w - 6, h - 6, color, metal);
            Paint(x + 3, y + 3, w - 6, 1, Glint);
        }

        static void Key(string name, float x, float y, float w, Color tint)
        {
            Paint(x, y + 2, w, 27, Black);
            Paint(x, y, w, 26, tint, metal);
            Paint(x + 1, y + 1, w - 2, 24, RGB(47, 43, 40), metal);
            Type(name, x + 3, y, w - 6, 25, 15, Parchment);
        }

        static void Hint(string key, string action, float x, float y, float keyWidth, float w)
        {
            Key(key, x, y, keyWidth, Bronze);
            Type(action, x + keyWidth + 10, y, w - keyWidth - 10, 26, 18, Parchment, bold, TextAnchor.MiddleLeft);
        }

        public static void Draw(BattleArena game, Roster roster, int player, int cpu, Duel match, int arena, bool paused, bool practice)
        {
            if (Event.current.type==EventType.MouseDown&&Event.current.button<=1){
                var e=Event.current;
                for(int i=zones.Count-1;i>=0;i--){
                    var item=zones[i];
                    if(!item.bounds.Contains(e.mousePosition))continue;
                    if(game.TrialRunning&&item.key!=KeyCode.Escape)break;
                    if(item.fighter<=-100)game.SelectTechnique(-100-item.fighter);
                    else if(item.fighter<=-2)game.ReadPage(-2-item.fighter);
                    else if(item.fighter>=0)game.PickPortrait(item.fighter,e.button);
                    else game.Action(item.key);
                    e.Use();break;
                }
            }
            if (Event.current.type != EventType.Repaint || roster == null || roster.fighters == null) return;
            zones.Clear();ctx=game;readLabel=null;
            readingKeys=game.InspectingText;readerFound=0;
            readAllowed=readingKeys||game.largeType&&(match==null||paused||game.guideOpen||game.Ended);
            int sw=Screen.width,sh=Screen.height;
#if UNITY_EDITOR && !JADE_HDRP
            var oldMatrix=GUI.matrix;
            if(game.reviewSize.x>0){
                sw=game.reviewSize.x;sh=game.reviewSize.y;
                GUIUtility.ScaleAroundPivot(Vector2.one*Mathf.Min(Screen.width/(float)sw,Screen.height/(float)sh),Vector2.zero);
            }
#endif
            scale = Mathf.Min(sw / 1600f, sh / 900f);
            if (scale <= 0) return;
            width = sw / scale;
            height = sh / scale;
            var previous = GUI.color;
            var contentColor = GUI.contentColor;
            try
            {
                Prepare();
                GUI.contentColor = Color.white;
                if(game.helpOpen){QuickStart();return;}
                if(game.guideOpen){MoveGuide(roster.fighters[player],match==null,practice);return;}
                if(game.history>=0){Chronicle();return;}
                if (game.armory) Armory(roster.fighters[player]);
                else if (match == null) { Selection(roster,player,cpu,arena);return; }
                else
                {
                    if(!match.simulation){
                        Fight(roster, player, cpu, match, practice);
                        RoundStatus(match);
                    }else if(game.intro>0){
                        float fade=Mathf.Clamp01(Mathf.Min((178-game.intro)/22f,game.intro/26f));
                        Color ink=new Color(1,.89f,.68f,fade);
                        Type(game.cinematicSeries?"FIRST TO TWO     /     ROUND "+game.round+"     /     "+game.wins+"  -  "+game.losses:Stages[arena],width*.5f-410,height*.72f,820,42,23,ink,serif,TextAnchor.MiddleCenter,true);
                        Type(roster.fighters[player].title+"    /    "+roster.fighters[cpu].title,width*.5f-745,height*.72f+38,1490,64,39,ink,serif,TextAnchor.MiddleCenter,true);
                    }
                    if(game.PlayingRecord&&!paused&&!(game.Ended&&game.result==0)){
                        Type("REPLAY    /    "+game.round,24,18,158,34,17,Gold,bold,TextAnchor.MiddleLeft,true);
                    }
                    if(match.simulation&&game.cinematicSeries&&game.result>0&&!game.Ended){
                        string review=match.winner==0?"DRAW":"ROUND "+game.round+"    /    "+roster.fighters[match.winner>0?player:cpu].title;
                        Type(review+"      "+game.wins+"  -  "+game.losses,width*.5f-580,height*.76f,1160,52,30,Gold,serif,TextAnchor.MiddleCenter,true);
                    }
                    if (!game.StepView && (paused || game.Ended && game.result==0)) Overlay(roster, player, cpu, match, practice);
                }
                if(match==null||!match.simulation||paused||game.stats)Tools(match==null||paused);
                if(match==null)Chip(width-358,66,336,"P     "+(player>=20?"FIGHTER PROFILE":roster.fighters[player].title+" PROFILE"),KeyCode.P,true);
            }
            finally
            {
                ReadHover();
                GUI.color = previous;
                GUI.contentColor = contentColor;
#if UNITY_EDITOR && !JADE_HDRP
                GUI.matrix=oldMatrix;
#endif
            }
        }

        static void Gauge(float x, float y, float w, float h, float value, bool reverse, Color color)
        {
            float fill = Mathf.Clamp01(value * .01f) * (w - 4);
            Paint(x, y, w, h, Bronze, metal);
            Paint(x + 1, y + 1, w - 2, h - 2, Ink);
            float start = x + 2 + (reverse ? w - 4 - fill : 0);
            Paint(start, y + 2, fill, h - 4, color, metal);
            Paint(start, y + 2, fill, 2, Glint);
            if (fill >= 2) Paint(start + (reverse ? 0 : fill - 2), y + 2, 2, h - 4, Parchment);
        }

        static void FighterStatus(string name, Combatant f, bool right, float w, bool practice)
        {
            float x = width / 2 + (right ? 90 : -90 - w);
            var align = right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
            Color accent = right ? Steel : Gold;
            Type(right ? "CPU" : ctx.watched!=null?"CPU":"YOU", x + (right ? w - 52 : 0), 12, 52, 30, 20, accent, bold, align, true);
            Type(name, x + 62, 9, w - 124, 35, 24, Parchment, serif, align, true);
            Type(Counts[Mathf.Clamp(Mathf.CeilToInt(f.hp), 0, 100)], x + (right ? 0 : w - 55), 11, 55, 33,
                23, Parchment, bold, right ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight, true);
            Color life = f.hitFlash > 0 ? Parchment : f.hp < 25 ? RGB(249, 83, 53) : RGB(205, 53, 43);
            Gauge(x, 46, w, 24, f.hp, right, life);
            float span = w * .47f;
            float armorX = x + (right ? w - span : 0);
            float specialX = x + (right ? 0 : w - span);
            bool ready = f.energy >= 100 && f.projectile == null;
            Type("ARMOR", armorX + (right ? span - 73 : 0), 74, 73, 24, 15, Steel, bold, align, true);
            Gauge(armorX + (right ? 0 : 77), 80, span - 77, 13, f.armor, right, Steel);
            Type(ready ? (right||ctx.watched!=null?"READY":ctx.Button(5)+"  READY") : "SPECIAL", specialX + (right ? span - 85 : 0), 74, 85, 24, 15, Gold, bold, align, true);
            Gauge(specialX + (right ? 0 : 88), 80, span - 88, 13, f.energy, right, ready ? Parchment : Gold);
            {
                Type(f.guardLock>0?"BROKEN":f.blocking?"BLOCK":"GUARD", armorX + (right ? span - 73 : 0), 99, 73, 24, 15, Sand, bold, align, true);
                Gauge(armorX + (right ? 0 : 77), 106, span - 77, 10, f.guard, right, f.guardLock>0?Crimson:f.blocking?Gold:Sand);
            }
            if (f.messageTicks > 0 || f.hits > 1)
            {
                string message = f.messageTicks > 0 ? f.message : "";
                if (f.hits > 1) message = f.hits + " HITS    " + message;
                Type(message.Trim(), x, 127, w, 38, 22, accent, bold, align, true);
            }
            if (practice && !right)
                Type(f.rangeCooldown > 0 ? ctx.Button(4)+"   " + (f.rangeCooldown / 60f).ToString("0.0") + "s"
                    : ctx.Button(4)+(f.projectile == null ? "   READY" : "   IN FLIGHT"),
                    specialX, 99, span, 24, 15, Sand, bold, align, true);
        }

        static void Fight(Roster roster, int player, int cpu, Duel duel, bool practice)
        {
            float cx = width * .5f, span = Mathf.Min(860, cx - 148);
            Paint(0, 0, width, 182, Black, shade);
            FighterStatus(roster.fighters[player].title, duel.left, false, span, practice);
            FighterStatus(roster.fighters[cpu].title, duel.right, true, span, practice);
            Stud(cx, 58, 143, Haze);
            Stud(cx, 58, 135, Bronze);
            Stud(cx, 58, 129, Ink);
            Stud(cx, 58, 115, RGB(42, 32, 28));
            int t = Mathf.Clamp((duel.ticksRemaining + 59) / 60, 0, 100);
            Type(practice?"\u221e":Counts[t], cx - 45, 30, 90, 54, 44, t <= 10 ? RGB(255, 135, 105) : Parchment, practice?body:serif);
            if (practice)
            {
                Plate(cx - 65, 99, 130, 30, RGB(54, 34, 27), Bronze);
                Type("PRACTICE", cx - 61, 99, 122, 30, 15, Gold);
            }
            Guide(duel.left);
        }

        static void Overlay(Roster roster, int player, int cpu, Duel duel, bool practice)
        {
            bool done = duel.finished;
            float cx = width * .5f, h = done ? (duel.simulation?401:270) : 398, y = (height - h) / 2;
            Paint(0, 0, width, height, Haze);
            Plate(cx - 345, y, 690, h, RGB(31, 27, 26), Bronze);
            Stud(cx, y, 22, Gold);
            Stud(cx, y, 14, Crimson);
            string title = done ? duel.winner == 0 ? "DRAW" : duel.winner > 0 ? "VICTORY" : "DEFEAT" : "PAUSED";
            if(done && duel.simulation)title=duel.winner==0?"BOTH FALL":"LAST STANDING";
            Type(title, cx - 285, y + 18, 570, 69, 48, duel.winner < 0 && done ? RGB(255, 151, 121) : Gold, serif);
            if (done)
            {
                string result = duel.winner == 0 ? "The duel ends in a draw" :
                    roster.fighters[duel.winner > 0 ? player : cpu].title + "   WINS";
                if(duel.simulation){
                    Type(ctx.FightSummary,cx-320,y+171,640,33,19,Parchment);
                    Type(string.IsNullOrEmpty(ctx.lastExchange)?"":("Last hit    "+ctx.lastExchange),cx-320,y+207,640,35,18,Sand);
                    if(ctx.CanReplay)Chip(cx-316,y+259,302,"F7   WATCH REPLAY",KeyCode.F7,true);
                    Chip(ctx.CanReplay?cx+8:cx-153,y+259,306,"F8   RESTART SEED",KeyCode.F8);
                }
                if(duel.simulation)Type(ctx.cinematicSeries?"END OF SERIES     /     "+ctx.wins+"  -  "+ctx.losses:"END OF DUEL",cx-320,y+138,640,30,15,Sand);
                Type(duel.simulation?(duel.winner==0?"Mutual defeat":result):result+"     "+ctx.wins+"  -  "+ctx.losses, cx - 310, y + 94, 620, 42, 24, Parchment, serif);
            }
            else
            {
                if(duel.simulation){
                    Type(ctx.PlayingRecord?"REPLAY    /    Round "+ctx.round:ctx.cinematicSeries?"SIMULATION    /    First to two":"SIMULATION    /    One life each",cx-300,y+93,600,36,23,Gold);
                    Type("Range   "+ctx.FilmRange+"     /     F10   Request 4K",cx-300,y+131,600,33,18,Sand);
                    Type(ctx.FightSummary,cx-315,y+163,630,34,19,Parchment);
                    Chip(cx-309,y+213,296,ctx.steadyView?"F9    STEADY VIEW":"F9    DIRECTED VIEW",KeyCode.F9);
                    Chip(cx+14,y+213,296,"F8    RESTART SEED",KeyCode.F8);
                }else{
                var f = roster.fighters[player];
                string keys=ctx.motionKeys;
                Type(keys.Length==5?keys[0]+" / "+keys[1]+"   Move      "+keys[3]+"   Dash      "+keys[2]+"   Guard      "+keys[4]+"   Jump":
                    "LEFT / RIGHT   Move      UP   Dash      DOWN   Guard      SPACE   Jump",
                    cx - 313, y + 94, 626, 35, 18, Sand);
                Type(ctx.Button(0)+"   " + CombatBook.Get(f,0).name + "       "+ctx.Button(1)+"   " + CombatBook.Get(f,1).name,
                    cx - 313, y + 139, 626, 31, 21, Parchment);
                Type(ctx.Button(2)+"   " + CombatBook.Get(f,2).name + "       "+ctx.Button(3)+"   " + CombatBook.Get(f,3).name,
                    cx - 313, y + 178, 626, 31, 20, Gold);
                Type(ctx.Button(4)+"   " + f.distance.name + "       "+ctx.Button(5)+"   " + f.specialName,
                    cx - 313, y + 207, 626, 26, 17, Parchment, body);
                Type(practice ? "B  Dummy block     -  Speed     .  Step     J  Arena" : "Fill the special meter before pressing "+ctx.Button(5),
                    cx - 313, y + 237, 626, 30, 18, Sand, body);
                }
                if(practice){
                    Chip(cx-296,y+272,286,"F1    ALL 56 TECHNIQUES",KeyCode.F1);
                    Chip(cx+10,y+272,286,".     STEP ONE TICK",KeyCode.Period,true);
                }else Chip(cx-146,y+272,292,"F1    ALL 56 TECHNIQUES",KeyCode.F1);
            }
            Paint(cx - 298, y + h - 83, 596, 1, Bronze);
            if (!done) Hint("P", "Resume", cx - 260, y + h - 55, 34, 145);
            Hint("R", done ? "Rematch" : "Restart", cx - (done ? 163 : 81), y + h - 55, 34, 143);
            Hint("ESC", "Roster", cx + (done ? 38 : 100), y + h - 55, 56, 142);
            if(!done)Zone(cx-260,y+h-59,145,42,KeyCode.P);
            Zone(cx-(done?163:81),y+h-59,143,42,KeyCode.R);
            Zone(cx+(done?38:100),y+h-59,142,42,KeyCode.Escape);
        }
    }
}
