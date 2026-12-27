using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;

/// <summary>
/// Paints the two textures of the skeleton Anthony in the ink style of the game, with nothing taken from it. The layout and the shape of the
/// skull come from Bones.cs. Not part of the launcher: "Skeleton.exe folder" writes aw_body.png and aw_head.png, texconv turns them into DDS.
/// </summary>
static class Skeleton
{
    const int N = 1024;
    static readonly Color Bone = Color.FromArgb(238, 228, 198), Shade = Color.FromArgb(198, 180, 138), Deep = Color.FromArgb(150, 130, 96), Ink = Color.FromArgb(24, 21, 20);
    static readonly Random R = new Random(7);
    static Graphics g;

    static void Main(string[] a) { Paint(Path.Combine(a[0], "aw_body.png"), Body); Paint(Path.Combine(a[0], "aw_head.png"), Head); }

    static void Paint(string file, Action<Bitmap> draw)
    {
        using (var b = new Bitmap(N, N, PixelFormat.Format24bppRgb))
        {
            using (g = Graphics.FromImage(b)) { g.SmoothingMode = SmoothingMode.AntiAlias; g.Clear(Bone); draw(b); }
            b.Save(file, ImageFormat.Png);
        }
    }

    // ---------- tools ----------
    static PointF P(double x, double y) { return new PointF((float)x, (float)y); }
    static float J(double v) { return (float)(v * (R.NextDouble() * 2 - 1)); }

    /// <summary>Line that wavers a little and changes its width, like drawn with a pen.</summary>
    static void Line(float w, params PointF[] p)
    {
        var path = new GraphicsPath(); path.AddCurve(p, 0.5f); path.Flatten(new Matrix(), 0.4f);
        var q = path.PathPoints;
        for (int i = 1; i < q.Length; i++)
            using (var pen = new Pen(Ink, w * (0.8f + 0.4f * (float)R.NextDouble())) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawLine(pen, q[i - 1], q[i]);
    }

    static RectangleF Rect(Bones.Area a) { return new RectangleF((float)a.X * N, (float)a.Y * N, (float)a.W * N, (float)a.H * N); }

    /// <summary>Surface of a bone: across the picture is around the bone, down is along it. One side is in the shade, with hatching where it begins.</summary>
    static void Surface(Bones.Area area, int cracks, bool ends)
    {
        var r = Rect(area); var state = g.Save(); g.SetClip(RectangleF.Inflate(r, 8, 8));
        var side = new List<PointF>(); for (int i = 0; i <= 14; i++) side.Add(P(r.X + r.Width * (.56 + J(.035)), r.Y - 8 + (r.Height + 16) * i / 14));
        for (int i = 14; i >= 0; i--) side.Add(P(r.X + r.Width * (.93 + J(.03)), r.Y - 8 + (r.Height + 16) * i / 14));
        using (var b = new SolidBrush(Shade)) g.FillClosedCurve(b, side.ToArray(), FillMode.Winding, .4f);
        for (int i = 0; i < 16; i++) { double y = r.Y + r.Height * (i + .5 + J(.4)) / 16, x = r.X + r.Width * .57; Line(2.5f, P(x, y), P(x + r.Width * (.10 + J(.05)), y + 4 + J(3)), P(x + r.Width * (.2 + J(.06)), y + 5)); }
        for (int i = 0; i < cracks; i++)
        {
            double x = r.X + r.Width * (.08 + .4 * R.NextDouble()), y = r.Y + r.Height * (.12 + .76 * R.NextDouble()), l = r.Height * (.05 + .07 * R.NextDouble());
            Line(3.5f, P(x, y), P(x + 5 + J(6), y + l * .4), P(x + J(8), y + l * .7), P(x + 4 + J(8), y + l));
            if (i % 2 == 0) Line(2.5f, P(x + 4, y + l * .4), P(x + 16, y + l * .55));
        }
        if (ends) foreach (double e in new[] { .11, .89 }) for (int i = 0; i < 5; i++) { double x = r.X + r.Width * (i + .3 + J(.2)) / 5, y = r.Y + r.Height * e; Line(3, P(x, y + J(5)), P(x + r.Width * .06, y + 5), P(x + r.Width * .13, y + J(5))); }
        g.Restore(state);
    }

    static void Body(Bitmap b)
    {
        Surface(Bones.Shaft, 7, true); Surface(Bones.Flat, 5, false); Surface(Bones.Knob, 2, false); Surface(Bones.Tooth, 0, false);
        using (var k = new SolidBrush(Ink)) g.FillRectangle(k, RectangleF.Inflate(Rect(Bones.Black), 20, 20));
        Cap();
    }

    /// <summary>He keeps his cap: own camouflage in the colours of the game.</summary>
    static void Cap()
    {
        var area = new GraphicsPath(FillMode.Winding);
        area.AddPolygon(new[] { P(560, 0), P(640, 0), P(745, 62), P(860, 102), P(1002, 92), P(1002, 124), P(850, 172), P(918, 180), P(930, 236), P(918, 302), P(664, 302), P(655, 236), P(668, 178), P(716, 166), P(560, 112) });
        area.AddPolygon(new[] { P(928, 140), P(1016, 178), P(1018, 262), P(928, 308) });
        var state = g.Save(); g.SetClip(area);
        g.Clear(Color.FromArgb(112, 150, 122));
        foreach (var c in new[] { Color.FromArgb(108, 108, 80), Color.FromArgb(52, 76, 72), Color.FromArgb(136, 172, 142) })
            for (int i = 0; i < 45; i++)
            {
                float x = 560 + R.Next(460), y = R.Next(310), s = 14 + R.Next(16);
                using (var b = new SolidBrush(c)) g.FillClosedCurve(b, Enumerable.Range(0, 7).Select(k => P(x + Math.Cos(k * .9) * s * (1.1 + J(.45)), y + Math.Sin(k * .9) * s * (.75 + J(.3)))).ToArray(), FillMode.Winding, .7f);
            }
        Line(8, P(566, 46), P(650, 62), P(740, 118), P(860, 138), P(1000, 112));
        g.Restore(state);
        using (var pen = new Pen(Ink, 6) { LineJoin = LineJoin.Round }) g.DrawPath(pen, area);
    }

    // ---------- skull ----------
    static Color Mix(Color a, Color b, double t) { t = Math.Max(0, Math.Min(1, t)); return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t)); }
    static double Step(double from, double to, double x) { x = Math.Max(0, Math.Min(1, (x - from) / (to - from))); return x * x * (3 - 2 * x); }

    static void Head(Bitmap b)
    {
        Surface(Bones.JawArea, 5, false); Surface(Bones.Cheek, 1, false);
        // lower teeth: along the picture down
        var t = Rect(Bones.JawTeeth);
        for (int i = 0; i <= 13; i++) { double y = t.Y + t.Height * (.06 + .88 * i / 13); Line(4.5f, P(t.X - 6, y + J(2)), P(t.X + t.Width * .5, y + J(3)), P(t.Right + 6, y + J(2))); }
        using (var k = new SolidBrush(Ink)) g.FillRectangle(k, RectangleF.Inflate(Rect(Bones.HeadBlack), 20, 20));

        // the skull is painted point by point, from the same shape that the model has
        g.Flush(); var r = Rect(Bones.SkullArea);
        for (int py = 0; py < (int)r.Bottom + 6; py++) for (int px = 0; px < N; px++)
        {
            double u = Math.Max(0, Math.Min(1, (px + .5 - r.X) / r.Width)), v = Math.Max(0, Math.Min(1, (py + .5 - r.Y) / r.Height)), a = (u * 2 - 1) * Math.PI;
            var p = Bones.Skull(Bones.RingHeight(v * (Bones.Rings + 2)), a); bool front = Math.Abs(a) < 1.45;
            double wave = .06 * Math.Sin(px * .11) + .05 * Math.Sin(py * .17 + px * .05), hole = front ? Bones.Hole(p.X, p.Z) : 0;
            var c = Bone;
            c = Mix(c, Shade, .9 * Step(.45, .55, wave + Math.Exp(-Math.Pow((Math.Abs(a) - 1.6) / .36, 2)) * (1 - Step(4.4, 5.6, p.X))));              // temples
            c = Mix(c, Shade, .9 * (1 - Step(2.1, 2.35, p.X + wave * 2)) * Step(.55, .75, Math.Abs(a)));                                                          // below the cheekbones
            c = Mix(c, Shade, Step(.03, .1, hole)); c = Mix(c, Deep, Step(.14, .2, hole)); c = Mix(c, Ink, Step(.24, .32, hole + wave * .3));
            if (Math.Abs(a) < 1.15 && p.X < 1.75)
            {
                // teeth: a line between two of them and an arch above each
                double n = a / 1.15 * 6.5 + 100.5, f = Math.Abs(n - Math.Round(n)), arch = 1.62 + .12 * Math.Cos((n - Math.Floor(n) - .5) * Math.PI);
                if (p.X < arch) c = Mix(Color.FromArgb(246, 240, 218), Ink, Math.Max(1 - Step(.05, .1, f), 1 - Step(.03, .07, arch - p.X)));
                else c = Mix(c, Shade, .5);
            }
            b.SetPixel(px, py, c);
        }
        Func<double, double, PointF> at = (angle, v) => P(r.X + r.Width * (angle / Math.PI + 1) / 2, r.Y + r.Height * v);
        Line(4, at(.62, .50), at(.68, .53), at(.60, .57), at(.72, .62), at(.66, .67)); Line(3, at(.68, .53), at(.78, .55));                                   // a crack in the forehead
        foreach (int s in new[] { 1, -1 })
        {
            Line(4, at(s * 1.75, .36), at(s * 1.95, .47), at(s * 2.35, .5), at(s * 2.7, .42)); for (int i = 0; i < 4; i++) Line(2.5f, at(s * (.95 + .05 * i), .17), at(s * (1.0 + .05 * i), .21));
            Line(3, at(s * .22, .235), at(s * .26, .215), at(s * .3, .19));
        }
    }
}
