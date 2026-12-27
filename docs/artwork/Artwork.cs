using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

/// <summary>Draws the logo and the pictures of the README in the style of the game. Not part of the launcher: compile it together with the launcher sources and /main:Artwork.</summary>
public static class Artwork
{
    static readonly Color Red = Color.FromArgb(255, 0, 0), Side = Color.FromArgb(44, 44, 50), Glow = Color.FromArgb(176, 232, 222);
    static Bitmap faces;

    /// <summary>Arguments: output folder, enlarged faces.png, folder with textures before (o_*.png) and after (n_*.png).</summary>
    static void Main(string[] a)
    {
        string dir = a[0]; faces = new Bitmap(a[1]); Directory.CreateDirectory(dir);
        using (var logo = Logo(1500))
        {
            logo.Save(Path.Combine(dir, "logo.png"));
            
            Save(dir, "banner", 1760, 800, 1, g => Banner(g, logo));
        }
        Heading(dir, "features", "Key Features", Art.SignStar); Heading(dir, "screenshots", "Take a Look", Art.SignCurve);
        Heading(dir, "install", "Installation", Art.SignUpDown); Heading(dir, "controllers", "Controllers", Art.SignTurn);
        Heading(dir, "launcher", "Launcher", Art.SignStar); Heading(dir, "build", "Build It Yourself", Art.SignUpDown);
        Heading(dir, "credits", "Credits", Art.SignCurve); Heading(dir, "license", "License", Art.SignEnd);
        Face(dir, "f-textures", 648, 288, 64, 74, 1); Face(dir, "f-save", 16, 8, 96, 94, 1); Face(dir, "f-cheats", 650, 84, 102, 112, 1); Face(dir, "f-safe", 272, 12, 80, 82, 1);
        Save(dir, "f-screen", 224, 224, 1, g => Art.Sprite(g, Art.Menu, Art.SignUpDown, 16, 16, 192, 192));
        Save(dir, "f-pads", 224, 224, 1, g =>
        {
            Icons.Draw(g, PadKind.Xbox, Btn.Y, new RectangleF(76, 6, 72, 72)); Icons.Draw(g, PadKind.Xbox, Btn.X, new RectangleF(8, 76, 72, 72));
            Icons.Draw(g, PadKind.Xbox, Btn.B, new RectangleF(144, 76, 72, 72)); Icons.Draw(g, PadKind.Xbox, Btn.A, new RectangleF(76, 146, 72, 72));
        });
        Compare(dir, a[2]);
    }

    static Rectangle Four(int x, int y, int w, int h) { return new Rectangle(x * 4, y * 4, w * 4, h * 4); }

    static void Save(string dir, string name, int w, int h, float scale, Action<Graphics> draw)
    {
        using (var b = new Bitmap(w, h, PixelFormat.Format32bppArgb))
        {
            using (var g = Graphics.FromImage(b)) { Art.Quality(g); g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.ScaleTransform(scale, scale); draw(g); }
            b.Save(Path.Combine(dir, name + ".png"));
        }
    }

    static void Face(string dir, string name, int x, int y, int w, int h, float alpha)
    {
        Save(dir, name, 224, 224, 1, g => Art.Fit(g, faces, Four(x, y, w, h), new RectangleF(8, 8, 208, 208), alpha));
    }

    static void Heading(string dir, string name, string text, Rectangle sign)
    {
        float w = Art.TextWidth(text, 34) + 104;
        Save(dir, "h-" + name, (int)(w * 2), 136, 2, g => { Art.Panel(g, new RectangleF(3, 3, w - 10, 58)); Art.Sprite(g, Art.Menu, sign, 14, 10, 44, 44); Art.Text(g, text, 70, 15, 34, Art.White); });
    }

    static void Banner(Graphics g, Bitmap logo)
    {
        using (var clip = Art.Round(new RectangleF(0, 0, 1760, 800), 48)) g.SetClip(clip);
        Art.Sprite(g, Art.Sky, new Rectangle(200, 60, 1760, 800), 0, 0, 1760, 800);
        foreach (float x in new[] { 520f, 1210f }) Art.Sprite(g, Art.Menu, Art.Pole, x, 600, 34, 260);
        var s = g.Save(); g.ScaleTransform(2, 2); Art.Panel(g, new RectangleF(190, 22, 500, 318)); g.Restore(s);
        float w = 920, h = w * logo.Height / logo.Width; if (h > 510) { w *= 510 / h; h = 510; }
        g.DrawImage(logo, 880 - w / 2, 82, w, h);
        Art.Text(g, "HD Textures   Launcher   Controllers", 880, 606, 46, Art.Yellow, StringAlignment.Center);
        Art.Fit(g, faces, Four(150, 142, 86, 98), new RectangleF(40, 430, 320, 370));
        Art.Fit(g, faces, Four(894, 356, 100, 82), new RectangleF(1400, 540, 330, 270));
        Art.Sprite(g, Art.Menu, Art.SignStar, 60, 70, 190, 190); Art.Sprite(g, Art.Menu, Art.SignTurn, 1510, 70, 190, 190);
    }

    static void Compare(string dir, string src)
    {
        // name, crop of the original
        var parts = new[] { new object[] { "C_roadsign", new Rectangle(28, 134, 120, 62) }, new object[] { "beverly_head", new Rectangle(0, 130, 178, 92) }, new object[] { "L6_shop02", new Rectangle(138, 86, 118, 61) } };
        Save(dir, "compare", 1760, 1480, 1, g =>
        {
            for (int row = 0; row < parts.Length; row++) for (int side = 0; side < 2; side++)
                using (var b = new Bitmap(Path.Combine(src, (side == 0 ? "o_" : "n_") + parts[row][0] + ".png")))
                {
                    var c = (Rectangle)parts[row][1]; int k = b.Width / 256; float x = 20 + side * 870, y = 100 + row * 460;
                    var box = new RectangleF(x, y, 850, 440);
                    var st = g.Save(); using (var clip = Art.Round(box, 30)) g.SetClip(clip, CombineMode.Intersect);
                    float cut = c.Width * 440f / 850;
                    g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
                    g.DrawImage(b, box, new RectangleF(c.X * k, c.Y * k, c.Width * k, cut * k), GraphicsUnit.Pixel);
                    g.Restore(st);
                    using (var p = new Pen(side == 0 ? Color.Gray : Art.Yellow, 6)) using (var o = Art.Round(box, 30)) g.DrawPath(p, o);
                }
            Sticker(g, "Original", 445, 14, 58, Color.White); Sticker(g, "Better Day LA", 1315, 14, 58, Art.Yellow);
        });
    }

    /// <summary>Game font with a thick black edge, readable on any background.</summary>
    static void Sticker(Graphics g, string t, float x, float y, float size, Color c)
    {
        for (int i = 0; i < 24; i++) Art.Text(g, t, x + (float)Math.Cos(i * Math.PI / 12) * size * .13f, y + (float)Math.Sin(i * Math.PI / 12) * size * .13f, size, Color.Black, StringAlignment.Center);
        Art.Text(g, t, x, y, size, c, StringAlignment.Center);
    }

    /// <summary>Red and white block letters like the title of the game, drawn from scratch.</summary>
    static Bitmap Logo(int width)
    {
        var b = new Bitmap(width, width * 80 / 100, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(b)) using (var all = new GraphicsPath()) using (var red = new GraphicsPath()) using (var white = new GraphicsPath())
        {
            Art.Quality(g); g.ScaleTransform(width / 1000f, width / 1000f);
            Row(red, "BETTER", 0, 0, 560, 176, new[] { 0f, 6, -4, 4, -2, 5 }); Row(red, "DAY", 14, 192, 545, 216, new[] { 0f, -8, 4 });
            Row(white, "LA", 576, -34, 300, 430, new[] { 0f, 14 });
            using (var m = new Matrix()) { m.Translate(92, 92); m.Rotate(6.5f); m.Shear(.1f, 0); red.Transform(m); white.Transform(m); }
            all.FillMode = FillMode.Winding; all.AddPath(red, false); all.AddPath(white, false);
            const int depth = 34;
            Action<Graphics, Pen, Brush> body = (c, p, f) =>
            {
                for (int i = depth; i >= 0; i--) { var st = c.Save(); c.TranslateTransform(-i * .75f, i); if (p != null) c.DrawPath(p, all); if (f != null) c.FillPath(f, all); c.Restore(st); }
            };
            using (var p = new Pen(Glow, 34) { LineJoin = LineJoin.Round }) body(g, p, null);
            using (var p = new Pen(Color.Black, 15) { LineJoin = LineJoin.Round }) body(g, p, null);
            using (var f = new SolidBrush(Side)) body(g, null, f);
            using (var p = new Pen(Color.Black, 9) { LineJoin = LineJoin.Round }) g.DrawPath(p, all);
            using (var f = new SolidBrush(Red)) g.FillPath(f, red);
            g.FillPath(Brushes.White, white);
        }
        // cut to the drawing
        int x1 = b.Width, y1 = b.Height, x2 = 0, y2 = 0;
        for (int y = 0; y < b.Height; y += 2) for (int x = 0; x < b.Width; x += 2) if (b.GetPixel(x, y).A > 0) { x1 = Math.Min(x1, x); x2 = Math.Max(x2, x); y1 = Math.Min(y1, y); y2 = Math.Max(y2, y); }
        var cut = Rectangle.Intersect(Rectangle.FromLTRB(x1 - 3, y1 - 3, x2 + 4, y2 + 4), new Rectangle(0, 0, b.Width, b.Height));
        using (b) return b.Clone(cut, b.PixelFormat);
    }

    /// <summary>Letters of a word, each stretched into its share of the box and shifted a little up or down.</summary>
    static void Row(GraphicsPath to, string word, float x, float y, float w, float h, float[] shift)
    {
        using (var font = new FontFamily("Impact"))
        {
            float sum = 0; var letters = new GraphicsPath[word.Length];
            for (int i = 0; i < word.Length; i++) { letters[i] = new GraphicsPath(); letters[i].AddString(word[i].ToString(), font, 0, 100, PointF.Empty, StringFormat.GenericTypographic); letters[i].Flatten(); sum += letters[i].GetBounds().Width; }
            const float gap = 11; float k = (w - gap * (word.Length - 1)) / sum;
            for (int i = 0; i < word.Length; i++)
            {
                var r = letters[i].GetBounds(); float lh = h + Math.Abs(shift[i]);
                using (var m = new Matrix())
                {
                    m.Translate(x, y + shift[i]); m.RotateAt((i % 2 == 0 ? -1 : 1) * 1.3f, new PointF(r.Width * k / 2, lh / 2)); m.Scale(k, lh / r.Height); m.Translate(-r.X, -r.Y);
                    letters[i].Transform(m);
                }
                to.AddPath(letters[i], false); x += r.Width * k + gap; letters[i].Dispose();
            }
        }
    }
}
