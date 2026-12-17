using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

static class IconArt {
    static byte[] Frame(int pixels) {
        using (var b = new Bitmap(pixels,pixels))
        using (var g = Graphics.FromImage(b))
        using (var m = new MemoryStream())
        using (var gold = new LinearGradientBrush(new Point(30,20),new Point(182,220),Color.FromArgb(255,230,159),Color.FromArgb(165,98,29)))
        using (var gleam = new SolidBrush(Color.FromArgb(255,241,191)))
        using (var dark = new SolidBrush(Color.FromArgb(18,13,17)))
        using (var crest = new LinearGradientBrush(new Point(35,30),new Point(192,175),Color.FromArgb(177,32,29),Color.FromArgb(62,4,14)))
        using (var steel = new LinearGradientBrush(new Point(96,126),new Point(156,126),Color.FromArgb(255,252,224),Color.FromArgb(134,145,157)))
        using (var ruby = new SolidBrush(Color.FromArgb(235,55,36)))
        using (var outline = new GraphicsPath()) {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.ScaleTransform(pixels/256f,pixels/256f);
            // Pointed heraldic shield and a single blade, legible at taskbar size.
            outline.AddBezier(128,6,165,26,203,28,236,28);
            outline.AddBezier(236,28,236,142,215,195,128,251);
            outline.AddBezier(128,251,41,195,20,142,20,28);
            outline.AddBezier(20,28,53,28,91,26,128,6);
            outline.CloseFigure();
            g.FillPath(gold,outline);
            using (var inset = new Matrix(.89f,0,0,.90f,14.08f,11f)) {
                outline.Transform(inset);
                g.FillPath(dark,outline);
                outline.Transform(inset);
                g.FillPath(crest,outline);
            }
            g.FillPolygon(dark,new[]{new Point(60,88),new Point(196,88),new Point(168,155),new Point(128,221),new Point(88,155)});
            g.FillRectangle(gold,118,44,20,47);
            g.FillPolygon(gleam,new[]{new Point(128,26),new Point(147,45),new Point(128,61),new Point(109,45)});
            g.FillPolygon(steel,new[]{new Point(101,89),new Point(155,89),new Point(151,159),new Point(128,213),new Point(105,159)});
            g.FillPolygon(gleam,new[]{new Point(101,89),new Point(128,89),new Point(128,213),new Point(105,159)});
            g.FillPolygon(gold,new[]{new Point(52,70),new Point(92,81),new Point(164,81),new Point(204,70),new Point(192,97),new Point(128,106),new Point(64,97)});
            g.FillPolygon(gleam,new[]{new Point(128,65),new Point(156,91),new Point(128,116),new Point(100,91)});
            g.FillPolygon(ruby,new[]{new Point(128,76),new Point(143,91),new Point(128,105),new Point(113,91)});
            if (pixels>=32) {
                g.FillPolygon(crest,new[]{new Point(124,116),new Point(132,116),new Point(128,187)});
                for (int y=60;y<80;y+=8) g.FillRectangle(dark,118,y,20,3);
            }
            b.Save(m,ImageFormat.Png);
            return m.ToArray();
        }
    }
    public static void Main() {
        int[] sizes = {16,24,32,48,64,128,256};
        var images = Array.ConvertAll(sizes, Frame);
        using (var w = new BinaryWriter(File.Create("GladiatorsBloodlinesOfWar.ico"))) {
            w.Write((short)0); w.Write((short)1); w.Write((short)sizes.Length);
            int offset = 6 + 16*sizes.Length;
            for(int i=0;i<sizes.Length;i++) {
                w.Write((byte)sizes[i]); w.Write((byte)sizes[i]); w.Write((short)0);
                w.Write((short)1); w.Write((short)32); w.Write(images[i].Length); w.Write(offset);
                offset += images[i].Length;
            }
            foreach(var image in images) w.Write(image);
        }
    }
}
