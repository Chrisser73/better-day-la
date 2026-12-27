using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

/// <summary>Changes textures of the player's own game for one session: the logo in the main menu and the skin of the zombie.</summary>
public static class Pictures
{
    public const string Menu = @"int8x6\gamemenu.dds", Link = "github.com/Chrisser73", Url = "https://github.com/Chrisser73";
    /// <summary>Where the logo is in the texture, according to Resource\INTERFAC.SET, and the part of it that shows the link.</summary>
    public static readonly Rectangle Logo = new Rectangle(96, 48, 298, 192), LinkPart = new Rectangle(20, 156, 258, 36);

    /// <summary>Our logo in place of the game's. Null if the texture is not the one we know. The result is not compressed, so that the thin lines stay clean.</summary>
    public static byte[] MenuLogo(byte[] dds)
    {
        var s = Sheet.Load(dds); if (s == null || s.Width != s.Height || s.Width != 512 && s.Width != 1024) return null;
        int k = s.Width / 512; using (var b = Draw(k)) s.Paste(b, Logo.X * k, Logo.Y * k);
        return s.Dds;
    }

    static Bitmap Draw(int k)
    {
        var b = new Bitmap(Logo.Width * k, Logo.Height * k, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(b)) using (var logo = new Bitmap(typeof(Pictures).Assembly.GetManifestResourceStream("logo.png")))
        {
            Art.Quality(g); g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.ScaleTransform(k, k);
            float h = 154, w = h * logo.Width / logo.Height; g.DrawImage(logo, (Logo.Width - w) / 2, 1, w, h);
            float x = Logo.Width / 2f, y = LinkPart.Y + 6;
            for (int i = 0; i < 16; i++) Art.Text(g, Link, x + 2.2f * (float)Math.Cos(i * Math.PI / 8), y + 2.2f * (float)Math.Sin(i * Math.PI / 8), 22, Color.Black, StringAlignment.Center);
            Art.Text(g, Link, x, y, 22, Art.Yellow, StringAlignment.Center);
        }
        return b;
    }

    /// <summary>Position of the logo in the main menu (0x5CD7B6), in the game's own pixels.</summary>
    public static Rectangle LinkOnScreen(int width) { return new Rectangle((int)(width * .95) - 349 + LinkPart.X, (int)(768 * .95) - 650 + LinkPart.Y, LinkPart.Width, LinkPart.Height); }

    /// <summary>Dead skin: pale, blotchy, with veins and sores. The clothes stay.</summary>
    public static byte[] Zombie(byte[] dds)
    {
        string kind = Text(dds, 84); if (kind != "DXT1" && kind != "DXT5" && kind != "DXT3") return dds;
        int levels = Math.Max(1, BitConverter.ToInt32(dds, 28)), h = BitConverter.ToInt32(dds, 12), w = BitConverter.ToInt32(dds, 16), at = 128;
        var o = Plain(dds, levels);
        for (int n = 0; n < levels; n++, w = Math.Max(1, w / 2), h = Math.Max(1, h / 2))
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++, at += 4) Dead(o, at, (x + .5) / w, (y + .5) / h);
        return o;
    }

    /// <summary>The picture without compression, 32 bits per pixel, with as many of its sizes as asked for.</summary>
    public static byte[] Plain(byte[] dds, int levels)
    {
        string kind = Text(dds, 84); int size = kind == "DXT1" ? 8 : 16, h = BitConverter.ToInt32(dds, 12), w = BitConverter.ToInt32(dds, 16), total = 128, from = 128, to = 128;
        for (int n = 0, x = w, y = h; n < levels; n++, x = Math.Max(1, x / 2), y = Math.Max(1, y / 2)) total += x * y * 4;
        var o = new byte[total]; Array.Copy(dds, o, 128);
        PlainHeader(o, w, levels);
        var c = new int[4][]; var alpha = new int[16];
        for (int n = 0; n < levels; n++, w = Math.Max(1, w / 2), h = Math.Max(1, h / 2))
        {
            for (int by = 0; by < h; by += 4) for (int bx = 0; bx < w; bx += 4, from += size)
            {
                if (from + size > dds.Length) return o;
                int at = from + size - 8, a = BitConverter.ToUInt16(dds, at), b = BitConverter.ToUInt16(dds, at + 2); uint bits = BitConverter.ToUInt32(dds, at + 4); bool four = a > b || size == 16;
                c[0] = Rgb(a); c[1] = Rgb(b); c[2] = four ? Mix(c[0], c[1]) : new[] { (c[0][0] + c[1][0]) / 2, (c[0][1] + c[1][1]) / 2, (c[0][2] + c[1][2]) / 2 }; c[3] = four ? Mix(c[1], c[0]) : new int[3];
                Alpha(dds, from, kind, alpha);
                for (int i = 0; i < 16; i++)
                {
                    int x = bx + i % 4, y = by + i / 4, k = (int)(bits >> i * 2 & 3); if (x >= w || y >= h) continue;
                    int q = to + (y * w + x) * 4; var p = c[k];
                    o[q] = (byte)p[2]; o[q + 1] = (byte)p[1]; o[q + 2] = (byte)p[0]; o[q + 3] = (byte)(!four && k == 3 ? 0 : alpha[i]);
                }
            }
            to += w * h * 4;
        }
        return o;
    }

    /// <summary>Turns the header at the start of o into one for 32 bits per pixel.</summary>
    public static void PlainHeader(byte[] o, int w, int levels)
    {
        bool mips = levels > 1;
        foreach (var v in new[] { new[] { 8, mips ? 0x2100F : 0x100F }, new[] { 20, w * 4 }, new[] { 28, mips ? levels : 0 }, new[] { 76, 32 }, new[] { 80, 0x41 }, new[] { 84, 0 }, new[] { 88, 32 }, new[] { 92, 0xFF0000 }, new[] { 96, 0xFF00 }, new[] { 100, 0xFF }, new[] { 104, unchecked((int)0xFF000000) }, new[] { 108, mips ? 0x401008 : 0x1000 } })
            BitConverter.GetBytes(v[1]).CopyTo(o, v[0]);
    }

    static void Alpha(byte[] dds, int at, string kind, int[] to)
    {
        if (kind == "DXT1") { for (int i = 0; i < 16; i++) to[i] = 255; return; }
        if (kind == "DXT3") { for (int i = 0; i < 16; i++) to[i] = (dds[at + i / 2] >> i % 2 * 4 & 15) * 17; return; }
        int a = dds[at], b = dds[at + 1]; ulong bits = BitConverter.ToUInt64(dds, at) >> 16;
        for (int i = 0; i < 16; i++)
        {
            int k = (int)(bits >> 3 * i & 7);
            to[i] = k == 0 ? a : k == 1 ? b : a > b ? ((8 - k) * a + (k - 1) * b) / 7 : k == 6 ? 0 : k == 7 ? 255 : ((6 - k) * a + (k - 1) * b) / 5;
        }
    }

    /// <summary>Skin is clearly more red than green and blue, but not pure red like the mouth.</summary>
    /// <summary>A pixel of Anthony's drawn face, dead. Lighter than on the body, the picture is small.</summary>
    public static Color DeadFace(Color c, double u, double v, int hurt)
    {
        double r = c.R, g = c.G, b = c.B, share = Clamp((r / Math.Max(1, g) - 1.2) / .12) * Clamp((r - b - 16) / 16); if (r > 2.4 * g || share == 0) return c;
        double l = (.3 * r + .6 * g + .1 * b) * (1.42 + .3 * (Noise(u, v, 60) - .5)), dark = Clamp((Noise(u + 9, v + 5, 11) - .55 + .04 * hurt) * 6) * .6, raw = Clamp((Noise(u + 1, v + 8, 19) - .8 + .05 * hurt) * 14) * .85;
        double[] to = { l * .97, l * 1.08, l * .78 }, bruise = { l * .72, l * .62, l * .66 }, sore = { l * .75, l * .22, l * .18 }, old = { r, g, b };
        for (int i = 0; i < 3; i++) { to[i] += (bruise[i] - to[i]) * dark; to[i] += (sore[i] - to[i]) * raw; to[i] = Math.Max(0, Math.Min(255, old[i] + (to[i] - old[i]) * share)); }
        return Color.FromArgb(c.A, (int)to[0], (int)to[1], (int)to[2]);
    }

    static void Dead(byte[] o, int at, double u, double v)
    {
        double r = o[at + 2], g = o[at + 1], b = o[at], share = Clamp((r / Math.Max(1, g) - 1.24) / .1) * Clamp((r - b - 18) / 20);
        if (r > 2.6 * g || share == 0) return;
        double l = .3 * r + .6 * g + .1 * b, blotch = Noise(u, v, 7) * .55 + Noise(u, v, 19) * .3 + Noise(u, v, 47) * .15, rough = Noise(u + 3, v, 80) * .5 + Noise(u, v + 4, 170) * .5;
        l *= .62 + .36 * blotch + .42 * rough;
        double[] to = { l * 1.04, l * 1.1, l * .8 }, bruise = { l * .7, l * .58, l * .58 }, sore = { l * .62, l * .2, l * .16 };
        double dark = Clamp((Noise(u + 9, v + 5, 9) * .85 + rough * .15 - .54) * 6) * .8, raw = Clamp((Noise(u + 1, v + 8, 17) * .72 + Noise(u + 2, v, 45) * .28 - .69) * 16) * .9, edge = Clamp((Noise(u + 1, v + 8, 17) * .72 + Noise(u + 2, v, 45) * .28 - .63) * 14) * .5;
        double vein = Clamp(1 - Math.Abs(Noise(u + 6, v + 2, 9) * .8 + Noise(u, v + 7, 30) * .2 - .5) * 34) * .5;
        for (int i = 0; i < 3; i++) to[i] += (bruise[i] - to[i]) * Math.Max(dark, edge);
        to[0] -= to[0] * .5 * vein; to[1] -= to[1] * .3 * vein; to[2] -= to[2] * .2 * vein;
        for (int i = 0; i < 3; i++) to[i] += (sore[i] - to[i]) * raw;
        o[at + 2] = (byte)Math.Min(255, r + (to[0] - r) * share); o[at + 1] = (byte)Math.Min(255, g + (to[1] - g) * share); o[at] = (byte)Math.Min(255, b + (to[2] - b) * share);
    }

    static double Clamp(double x) { return Math.Max(0, Math.Min(1, x)); }
    static double Hash(int x, int y) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263); h = (h ^ h >> 13) * 1274126177; return ((h ^ h >> 16) & 0xFFFFFF) / 16777215.0; } }
    /// <summary>Smooth random values from 0 to 1, count: how many cells there are across the picture.</summary>
    static double Noise(double u, double v, int count)
    {
        double x = u * count, y = v * count; int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y); x -= ix; y -= iy; x = x * x * (3 - 2 * x); y = y * y * (3 - 2 * y);
        double a = Hash(ix, iy) * (1 - x) + Hash(ix + 1, iy) * x, b = Hash(ix, iy + 1) * (1 - x) + Hash(ix + 1, iy + 1) * x; return a * (1 - y) + b * y;
    }

    static string Text(byte[] b, int at) { return b.Length < 128 ? "" : System.Text.Encoding.ASCII.GetString(b, at, 4); }
    static int[] Rgb(int c) { return new[] { (c >> 11) * 255 / 31, (c >> 5 & 63) * 255 / 63, (c & 31) * 255 / 31 }; }
    static int[] Mix(int[] a, int[] b) { return new[] { (2 * a[0] + b[0]) / 3, (2 * a[1] + b[1]) / 3, (2 * a[2] + b[2]) / 3 }; }
}
