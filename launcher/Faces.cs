using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

/// <summary>A texture of the menus as 32 bit pixels, in the size of the game or twice as large (HD menus).</summary>
public class Sheet
{
    public int Width, Height; public byte[] Dds;                                // header of 128 bytes, then blue, green, red, alpha
    /// <summary>Null if the format is not one the menus use.</summary>
    public static Sheet Load(byte[] d)
    {
        if (d.Length < 128 || BitConverter.ToInt32(d, 0) != 0x20534444) return null;
        int h = BitConverter.ToInt32(d, 12), w = BitConverter.ToInt32(d, 16), bits = BitConverter.ToInt32(d, 88), four = BitConverter.ToInt32(d, 84); byte[] o = null;
        if (four != 0) o = Pictures.Plain(d, 1);
        else if (bits == 32 && BitConverter.ToInt32(d, 92) == 0xFF0000 && d.Length >= 128 + w * h * 4) o = (byte[])d.Clone();
        else if (bits == 16 && BitConverter.ToUInt32(d, 104) == 0xF000 && d.Length >= 128 + w * h * 2)
        {
            o = new byte[128 + w * h * 4]; Array.Copy(d, o, 128); Pictures.PlainHeader(o, w, 1);
            for (int i = 0; i < w * h * 2; i++) { o[128 + i * 2] = (byte)((d[128 + i] & 15) * 17); o[129 + i * 2] = (byte)((d[128 + i] >> 4) * 17); }
        }
        return o == null ? null : new Sheet { Width = w, Height = h, Dds = o };
    }

    public Bitmap Cut(Rectangle r)
    {
        var b = new Bitmap(r.Width, r.Height, PixelFormat.Format32bppArgb); var l = b.LockBits(new Rectangle(0, 0, r.Width, r.Height), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        for (int y = 0; y < r.Height; y++) System.Runtime.InteropServices.Marshal.Copy(Dds, 128 + ((r.Y + y) * Width + r.X) * 4, IntPtr.Add(l.Scan0, y * l.Stride), r.Width * 4);
        b.UnlockBits(l); return b;
    }

    public void Paste(Bitmap b, int x, int y)
    {
        var l = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        for (int n = 0; n < b.Height; n++) System.Runtime.InteropServices.Marshal.Copy(IntPtr.Add(l.Scan0, n * l.Stride), Dds, 128 + ((y + n) * Width + x) * 4, b.Width * 4);
        b.UnlockBits(l);
    }
}

/// <summary>The player's face next to his health, for the skeleton and the zombie. One picture for each state, like the ones of Anthony.</summary>
public static class Faces
{
    public const string File = @"int8x6\maingame.dds"; const int Cell = 128;

    class State
    {
        public int X, Y, Hurt; public Color Rim; public string Mood; public bool Label;
        public State(int x, int y, int hurt, Color rim, string mood = "", bool label = false) { X = x; Y = y; Hurt = hurt; Rim = rim; Mood = mood; Label = label; }
    }
    static readonly Color White = Color.FromArgb(200, 214, 232, 246), Purple = Color.FromArgb(255, 150, 40, 170), Cyan = Color.FromArgb(255, 0, 255, 255);
    // places according to Resource\INTERFAC.SET: hp_100 to hp_25, dogpoo1 to 3, elec1, Sdamage1 to 4, zombie1 to 3
    static readonly State[] States = {
        new State(128, 128, 0, White), new State(896, 128, 1, White), new State(768, 128, 2, White), new State(256, 128, 3, White),
        new State(784, 0, 0, Color.FromArgb(255, 96, 64, 20), "dirt", true), new State(384, 80, 0, Color.FromArgb(255, 96, 64, 20), "dirt", true), new State(512, 80, 0, Color.FromArgb(150, 90, 100, 100), "dirt", true),
        new State(640, 80, 0, Cyan, "shock"), new State(512, 288, 0, Purple, "wide"), new State(0, 336, 0, Purple, "wink"), new State(128, 336, 0, Purple, "glow"), new State(256, 336, 0, Purple, "open"),
        new State(384, 416, 0, Color.FromArgb(255, 190, 230, 50), "drool", true), new State(512, 416, 0, Color.FromArgb(255, 160, 205, 90), "drool", true), new State(640, 416, 0, Color.FromArgb(255, 110, 160, 140), "drool", true) };

    /// <summary>Null if the texture is not the one we know.</summary>
    public static byte[] Change(byte[] dds, bool skeleton)
    {
        var s = Sheet.Load(dds); if (s == null || s.Width != s.Height || s.Width != 1024 && s.Width != 2048) return null;
        int k = s.Width / 1024, n = Cell * k;
        foreach (var state in States)
        {
            var at = new Rectangle(state.X * k, state.Y * k, n, n);
            using (var old = s.Cut(at)) using (var now = skeleton ? Skull(old, state, k) : Dead(old, state, k)) s.Paste(now, at.X, at.Y);
        }
        return s.Dds;
    }

    static Bitmap Dead(Bitmap old, State state, int k)
    {
        int n = old.Width; var b = new Bitmap(old);
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
        {
            var c = b.GetPixel(x, y); if (c.A == 0 || state.Label && y > 110 * k) continue;
            b.SetPixel(x, y, Pictures.DeadFace(c, (x / (double)n + state.X / 128.0) * .5, (y / (double)n + state.Y / 128.0) * .5, state.Hurt));
        }
        if (state.Mood == "" || state.Mood == "dirt") using (var g = Graphics.FromImage(b))
        {
            Art.Quality(g); g.ScaleTransform(k, k);
            Eye(g, 61, 62, 4.6f, 3.6f, Color.FromArgb(235, 232, 200)); if (state.Hurt < 3) Eye(g, 84, 66, 3.6f, 3.2f, Color.FromArgb(235, 232, 200));
        }
        return b;
    }

    static void Eye(Graphics g, float x, float y, float w, float h, Color c)
    {
        using (var f = new SolidBrush(c)) g.FillEllipse(f, x - w, y - h, 2 * w, 2 * h);
        using (var p = new Pen(Color.FromArgb(30, 24, 20), 1.2f)) g.DrawEllipse(p, x - w, y - h, 2 * w, 2 * h);
        g.FillEllipse(Brushes.Black, x - .9f, y - .9f, 1.8f, 1.8f);
    }

    // ---------- skull ----------
    static readonly PointF[] Outline = Points(31, 44, 27, 56, 28, 68, 33, 77, 40, 82, 42, 91, 50, 102, 60, 110, 70, 111, 79, 105, 84, 96, 87, 87, 88, 80, 93, 74, 94, 66, 92, 58, 94, 50, 70, 40, 45, 38);
    static readonly PointF[] CapEdge = Points(0, 0, 128, 0, 128, 60, 105, 60, 98, 57, 82, 53.5f, 62, 49.5f, 44, 47, 33, 49, 27, 52, 0, 52);
    static PointF[] Points(params float[] v) { var p = new PointF[v.Length / 2]; for (int i = 0; i < p.Length; i++) p[i] = new PointF(v[2 * i], v[2 * i + 1]); return p; }

    static Bitmap Skull(Bitmap old, State s, int k)
    {
        var b = new Bitmap(old.Width, old.Height, PixelFormat.Format32bppArgb); bool open = s.Mood == "open" || s.Mood == "shock" || s.Mood == "drool";
        Color bone = Color.FromArgb(238, 230, 207), shade = Color.FromArgb(201, 187, 156), dark = Color.FromArgb(34, 29, 27);
        using (var g = Graphics.FromImage(b)) using (var shape = new GraphicsPath()) using (var ink = new Pen(dark, 2) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round }) using (var hole = new SolidBrush(dark))
        {
            Art.Quality(g); g.ScaleTransform(k, k);
            shape.AddClosedCurve(Outline, .35f);
            using (var rim = new Pen(s.Rim, s.Label ? 9 : 5.5f) { LineJoin = LineJoin.Round }) g.DrawPath(rim, shape);
            if (s.Mood == "shock") using (var bolt = new Pen(Cyan, 1.6f)) foreach (var l in new[] { Points(24, 60, 18, 63, 20, 67, 13, 70), Points(36, 88, 30, 91, 32, 95, 25, 99), Points(97, 72, 102, 74, 100, 79, 107, 81), Points(86, 100, 91, 102, 90, 107, 96, 109), Points(52, 109, 48, 113, 50, 116, 45, 120) }) g.DrawLines(bolt, l);
            using (var f = new SolidBrush(bone)) g.FillPath(f, shape);
            var before = g.Save(); g.SetClip(shape, CombineMode.Intersect);
            using (var f = new SolidBrush(shade))
            {
                g.FillClosedCurve(f, Points(24, 50, 34, 56, 36, 70, 44, 80, 46, 92, 58, 106, 72, 112, 40, 112, 20, 80));              // away from the light
                g.FillClosedCurve(f, Points(30, 48, 95, 58, 96, 62, 70, 56, 45, 54, 30, 56));                                           // below the cap
                g.FillClosedCurve(f, Points(62, 79, 72, 82, 66, 86, 56, 82));                                                           // below the cheekbone
            }
            if (s.Mood == "dirt") using (var f = new SolidBrush(Color.FromArgb(200, 121, 78, 24))) { g.FillClosedCurve(f, Points(38, 74, 50, 77, 58, 76, 52, 81, 40, 79)); g.FillClosedCurve(f, Points(66, 100, 76, 98, 74, 104, 66, 105)); g.FillEllipse(f, 40, 60, 5, 4); }
            g.Restore(before);
            g.DrawPath(ink, shape);
            // eyes, nose, cheekbone
            g.FillClosedCurve(hole, Points(48, 62, 55, 57.5f, 65, 60, 67, 68, 61, 75, 51, 73)); g.FillClosedCurve(hole, Points(78, 62, 84, 60, 90, 64, 90, 71, 84, 75, 78, 71));
            g.FillClosedCurve(hole, Points(74, 74, 77, 79, 79, 82, 75, 81, 71, 82, 71, 79)); ink.Width = 1.5f;
            g.DrawCurve(ink, Points(36, 70, 41, 76, 48, 78, 54, 82)); g.DrawCurve(ink, Points(43, 82, 47, 88, 48, 93));
            // teeth
            float drop = open ? 6 : 0; var upper = Points(54, 85, 64, 87, 76, 87, 85, 84.5f, 84, 90.5f, 76, 93, 64, 93, 55, 91); var lower = Points(56, 92, 64, 94, 76, 94, 83, 91.5f, 81, 97, 75, 99.5f, 65, 99.5f, 58, 97);
            for (int i = 0; i < lower.Length; i++) lower[i].Y += drop;
            if (open) g.FillClosedCurve(hole, Points(55, 88, 70, 90, 84, 87, 82, 99, 70, 104, 58, 101), FillMode.Winding, .3f);
            foreach (var row in new[] { upper, lower }) { g.FillPolygon(Brushes.White, row); ink.Width = 1.4f; g.DrawPolygon(ink, row); }
            ink.Width = 1.1f;
            for (int i = 0; i < 6; i++) { float x = 59 + 4.4f * i; g.DrawLine(ink, x, 85.5f, x, 92.5f); if (i < 5) g.DrawLine(ink, x + 1.5f, 93 + drop, x + 1.5f, 99 + drop); }
            // what the state adds
            ink.Width = 1.5f;
            if (s.Hurt > 0) g.DrawLines(ink, Points(41, 53, 44, 58, 41, 62, 45, 66));
            if (s.Hurt > 1) { g.DrawLines(ink, Points(71, 54, 73, 59, 70, 62, 73, 67)); g.DrawLines(ink, Points(41, 62, 37, 64)); Gap(g, hole, 68, 87, 4.2f, 5.6f); g.DrawLines(ink, Points(62, 108, 64, 104, 61, 101)); }
            if (s.Hurt > 2)
            {
                Gap(g, hole, 59.4f, 86.4f, 4, 5.4f); Gap(g, hole, 74, 94, 4, 5); g.FillPolygon(hole, Points(33, 57, 39, 59, 38, 65, 34, 64, 32, 61));
                g.DrawLines(ink, Points(34, 64, 36, 69, 33, 73)); g.DrawLines(ink, Points(66, 75, 69, 78, 67, 83)); g.DrawLines(ink, Points(90, 74, 87, 78, 88, 82));
                using (var p = new Pen(Color.FromArgb(238, 214, 178), 5.5f)) g.DrawLine(p, 47, 99, 60, 92.5f); using (var p = new Pen(Color.FromArgb(238, 214, 178), 5.5f)) g.DrawLine(p, 50, 91, 57, 101);      // plaster
                ink.Width = .8f; g.DrawLines(ink, Points(46, 97, 59, 90)); g.DrawLines(ink, Points(48, 102, 61, 95));
            }
            Color light = s.Mood == "shock" ? Cyan : s.Mood == "glow" ? Color.Magenta : Color.White;
            if (s.Mood == "shock" || s.Mood == "glow" || s.Mood == "wide" || s.Mood == "wink")
                using (var f = new SolidBrush(light))
                {
                    float r = s.Mood == "wide" ? 5 : 2.6f;
                    if (s.Mood != "wink") g.FillEllipse(f, 58 - r, 66.5f - r, 2 * r, 2 * r); g.FillEllipse(f, 84.5f - r * .85f, 67.5f - r, 1.7f * r, 2 * r);
                    if (s.Mood == "wide") { g.FillEllipse(hole, 56.8f, 65.3f, 2.4f, 2.4f); g.FillEllipse(hole, 83.3f, 66.3f, 2.4f, 2.4f); }
                }
            if (s.Mood == "drool") using (var p = new Pen(Color.FromArgb(170, 210, 40), 2.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) { g.DrawLine(p, 63, 98, 62, 106); g.DrawLine(p, 70, 99, 70, 109); g.DrawLine(p, 76, 98, 77, 104); }
            // cap and writing are Anthony's own
            using (var cap = new GraphicsPath()) { cap.AddPolygon(CapEdge); if (s.Label) cap.AddRectangle(new RectangleF(0, 111, 128, 17)); g.SetClip(cap); g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half; g.DrawImage(old, 0, 0, 128, 128); }
        }
        return b;
    }
    static void Gap(Graphics g, Brush hole, float x, float y, float w, float h) { g.FillRectangle(hole, x, y, w, h); }
}
