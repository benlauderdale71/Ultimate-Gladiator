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
        static readonly string[] Stages = { "VALLEY OF ASH", "JADE GATE", "RAVEN FJORD", "RED AMPHITHEATRE" };
        static readonly string[] Keys = { "A", "S", "D", "E", "F" };
        static readonly GUIContent Content = new GUIContent();
        static readonly string[] Counts = MakeCounts();
        static GUIStyle serif, body, bold;
        static Texture2D metal, shade, diamond;
        static float width, height, scale;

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
            int px = Mathf.Max(8, Mathf.RoundToInt(size * scale));
            style.fontSize = px;
            var measured = style.wordWrap ? new Vector2(bounds.width,style.CalcHeight(Content,bounds.width)) : style.CalcSize(Content);
            float fit = Mathf.Min(bounds.width / Mathf.Max(1, measured.x), bounds.height / Mathf.Max(1, measured.y));
            if (fit < 1) style.fontSize = Mathf.Max(6, Mathf.FloorToInt(px * fit));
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
            if (Event.current.type==EventType.MouseDown){
                var e=Event.current;
                for(int i=zones.Count-1;i>=0;i--){
                    var item=zones[i];
                    if(!item.bounds.Contains(e.mousePosition))continue;
                    if(item.fighter>=0)game.Select(item.fighter,e.button==1);
                    else game.Action(item.key);
                    e.Use();break;
                }
            }
            if (Event.current.type != EventType.Repaint || roster == null || roster.fighters == null) return;
            zones.Clear();ctx=game;
            scale = Mathf.Min(Screen.width / 1600f, Screen.height / 900f);
            if (scale <= 0) return;
            width = Screen.width / scale;
            height = Screen.height / scale;
            var previous = GUI.color;
            var contentColor = GUI.contentColor;
            try
            {
                Prepare();
                GUI.contentColor = Color.white;
                if (game.armory) Armory(roster.fighters[player]);
                else if (match == null) Selection(roster, player, cpu, arena);
                else
                {
                    if(!match.simulation){
                        Fight(roster, player, cpu, match, practice);
                        RoundStatus(match);
                    }else if(game.intro>0){
                        Type("SIMULATION    /    TO THE DEATH",width*.5f-340,72,680,48,27,Gold,serif,TextAnchor.MiddleCenter,true);
                    }
                    if (paused || game.Ended && game.result==0) Overlay(roster, player, cpu, match, practice);
                }
                Tools(match==null||paused);
            }
            finally
            {
                GUI.color = previous;
                GUI.contentColor = contentColor;
            }
        }

        static void Selection(Roster roster, int player, int cpu, int arena)
        {
            float cx = width * .5f;
            Paint(0, 0, width, 207, Black, shade);
            Paint(0, 0, width, 3, Bronze, metal);
            Type("GLADIATORS", cx - 285, 11, 570, 81, 68, Parchment, serif, TextAnchor.MiddleCenter, true);
            Paint(cx - 238, 92, 476, 1, Bronze);
            Plate(cx - 211, 85, 422, 39, RGB(105, 26, 23), Bronze);
            Type("B L O O D L I N E S   O F   W A R", cx - 205, 85, 410, 39, 20, Parchment, serif);
            foreach (int side in Sides)
            {
                float edge = cx + side * 265;
                Paint(side > 0 ? edge : edge - 33, 52, 33, 1, Bronze);
                Stud(edge, 52, 16, Gold);
                Stud(edge, 52, 9, Crimson);
                Stud(edge + side * 32, 52, 7, Bronze);
                Stud(cx + side * 224, 92, 10, Gold);
            }

            Dossier(roster, player, false);
            Dossier(roster, cpu, true);
            float seal = height * .446f;
            Stud(cx, seal, 119, Haze);
            Stud(cx, seal, 109, Bronze);
            Stud(cx, seal, 104, Ink);
            Stud(cx, seal, 94, Crimson);
            Stud(cx, seal, 90, RGB(51, 24, 21));
            Type("VS", cx - 42, seal - 24, 84, 48, 31, Gold, serif);
            float stageY = height * .667f;
            Plate(cx - 136, stageY - 25, 272, 64, RGB(27, 26, 27), Bronze);
            Type(Stages[Mathf.Clamp(arena, 0, 3)], cx - 123, stageY - 18, 246, 30, 19, Parchment, serif);
            for (int i = 0; i < 4; i++)
                Stud(cx + (i - 1.5f) * 18, stageY + 23, i == arena ? 12 : 8, i == arena ? Gold : Bronze);

            // Leave the two model columns and their feet completely unobstructed.
            float shelf = height - 202;
            Paint(0, shelf, width, 202, RGB(18, 17, 19), metal);
            Paint(0, shelf, width, 2, Bronze);
            Paint(0, shelf + 4, width, 1, Glint);
            float step = Mathf.Min(181, (width - 60) / 10);
            for (int i = 0; i < 20; i++)
            {
                float x = cx + (i % 10 - 5) * step + 3, y = shelf + 15 + (i / 10) * 56;
                float w = step - 6;
                bool p = i == player, c = i == cpu;
                Color accent = p ? Gold : c ? Steel : RGB(87, 78, 65);
                Paint(x, y, w, 51, accent);
                Paint(x + 1, y + 1, w - 2, 49, p ? Gold : c ? RGB(36, 67, 88) : RGB(42, 40, 38), metal);
                string label = roster.fighters[i].title;
                if (label.Length > 10) label = label.Replace(' ', '\n');
                if(!faces[i]) faces[i]=DesktopAssets.ImageMap(DesktopAssets.Bytes("Portrait"+i));
                Paint(x+2,y+2,45,47,Color.white,faces[i]);
                Type(label, x + 49, y + 3, w - 53, 45, 17, p ? Ink : c ? Parchment : Sand);
                Zone(x,y,w,51,KeyCode.None,i);
                if (p || c)
                {
                    if (p && c) Paint(x, y + 47, w, 4, Steel);
                    Stud(x + w / 2, y, 13, Ink);
                    Stud(x + w / 2, y, 9, c ? Steel : Gold);
                }
            }
            float keyY = height - 49;
            Paint(cx - 5 * step, keyY - 15, step * 10, 1, RGB(91, 73, 47));
            Hint("LEFT / RIGHT", "Your fighter", cx - 585, keyY, 128, 250);
            Hint("Q", "Opponent", cx - 295, keyY, 31, 150);
            Hint("J", "Arena", cx - 103, keyY, 31, 120);
            Hint("T", "Practice", cx + 60, keyY, 31, 134);
            Plate(cx + 248, keyY - 12, 243, 50, Gold, Bronze);
            Key("ENTER", cx + 271, keyY, 76, Ink);
            Type("ARCADE", cx + 350, keyY - 8, 132, 42, 22, Ink, serif);
            Zone(cx-295,keyY-8,150,42,KeyCode.Q);Zone(cx-103,keyY-8,120,42,KeyCode.J);
            Zone(cx-136,stageY-25,272,64,KeyCode.J);Zone(cx+60,keyY-8,134,42,KeyCode.T);
            Zone(cx+248,keyY-12,243,50,KeyCode.Return);
            Plate(cx+505,keyY-12,246,50,Crimson,Gold);
            Type("F5   SIMULATION",cx+505,keyY-9,246,44,21,Parchment,serif);
            Zone(cx+505,keyY-12,246,50,KeyCode.F5);
            Chip(cx-106,161,212,"V    ARMORY",KeyCode.V);
            Chip(cx-106,204,212,ctx.compare?"X    MOVE LIST":"X    COMPARE",KeyCode.X);
        }

        static readonly int[] Sides = { -1, 1 };
        static void Dossier(Roster roster, int id, bool cpu)
        {
            var f = roster.fighters[id];
            float w = Mathf.Min(300, width * .171f), x = (cpu ? .895f : .105f) * width - w * .5f;
            float y = height * .46f - 187;
            Color accent = cpu ? Steel : Gold;
            Plate(x, y, w, 374, RGB(26, 24, 25), Bronze);
            Paint(x + 4, y + 4, w - 8, 36, cpu ? RGB(39, 66, 82) : RGB(96, 38, 26), metal);
            Type(cpu ? "CPU   /   OPPONENT" : "P1   /   YOUR FIGHTER", x + 14, y + 4, w - 28, 36, 16, accent);
            Type(f.title, x + 12, y + 52, w - 24, 35, 27, Parchment, serif);
            Type(f.style + "   /   " + f.prop, x + 11, y + 86, w - 22, 27, 18, Sand, body);
            Paint(x + 17, y + 125, w - 34, 1, Bronze);
            Stud(x + w * .5f, y + 125, 9, accent);
            if(ctx.compare){Attributes(f,x,y+138,w,accent);return;}
            for (int i = 0; i < 5; i++)
            {
                float row = y + 139 + 34 * i;
                Key(Keys[i], x + 19, row, 31, i == 4 ? accent : Bronze);
                var move = i < 3 ? f.moves[i] : i == 3 ? f.distance.name : f.specialName;
                Type(move, x + 63, row, w - 80, 26, i == 4 ? 16 : 18,
                    i == 4 ? accent : Parchment, bold, TextAnchor.MiddleLeft);
            }
            Paint(x + 17, y + 314, w - 34, 1, Bronze);
            Type("COMBOS", x + 18, y + 326, 72, 32, 15, Sand, bold, TextAnchor.MiddleLeft);
            Type(f.combos[0].keys.ToUpperInvariant() + "   /   " + f.combos[1].keys.ToUpperInvariant(),
                x + 94, y + 326, w - 112, 32, 18, accent, bold, TextAnchor.MiddleRight);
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
            Type(right ? "CPU" : "P1", x + (right ? w - 52 : 0), 12, 52, 30, 20, accent, bold, align, true);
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
            Type(ready ? "F  READY" : "SPECIAL", specialX + (right ? span - 85 : 0), 74, 85, 24, 15, Gold, bold, align, true);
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
                Type(f.rangeCooldown > 0 ? "E   " + (f.rangeCooldown / 60f).ToString("0.0") + "s"
                    : f.projectile == null ? "E   READY" : "E   IN FLIGHT",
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
            float cx = width * .5f, h = done ? 270 : 398, y = (height - h) / 2;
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
                if(duel.simulation)Type(ctx.Readout,cx-320,y+138,640,30,15,Sand);
                Type(duel.simulation?(duel.winner==0?"Mutual defeat":result):result+"     "+ctx.wins+"  -  "+ctx.losses, cx - 310, y + 94, 620, 42, 24, Parchment, serif);
            }
            else
            {
                if(duel.simulation){
                    Type("SIMULATION    /    One life each",cx-300,y+120,600,46,25,Gold);
                    Type("F10   Request 4K on desktop",cx-300,y+180,600,42,19,Sand);
                }else{
                var f = roster.fighters[player];
                Type("LEFT / RIGHT   Move      UP   Dash      DOWN   Guard      SPACE   Jump",
                    cx - 313, y + 94, 626, 35, 18, Sand);
                Type("A   " + f.moves[0] + "       S   " + f.moves[1] + "       D   " + f.moves[2],
                    cx - 313, y + 139, 626, 31, 21, Parchment);
                Type("E   " + f.distance.name + "       F   " + f.specialName,
                    cx - 313, y + 178, 626, 31, 20, Gold);
                Type("RIGHT + A   Driving check         LEFT + S   Pull counter",
                    cx - 313, y + 207, 626, 26, 17, Parchment, body);
                Type("Chain hits with " + f.combos[0].keys.ToUpperInvariant() + " or " + f.combos[1].keys.ToUpperInvariant(),
                    cx - 313, y + 232, 626, 26, 16, Parchment, body);
                Type(practice ? "B   CPU guard        L   Half speed        J   Arena" : "Fill the special meter before pressing F",
                    cx - 313, y + 257, 626, 30, 18, Sand, body);
                }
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
