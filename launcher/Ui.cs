using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("Better Day LA Launcher")]
[assembly: System.Reflection.AssemblyProduct("Better Day LA")]
[assembly: System.Reflection.AssemblyVersion(Release.Version)]
[assembly: System.Reflection.AssemblyFileVersion(Release.Version)]

/// <summary>The same number as the tag of the release on GitHub. Shown in the launcher and in the properties of the file.</summary>
static class Release { public const string Version = "1.0.0"; }

/// <summary>Draws with the game's own art: hand-drawn font, road signs, check boxes.</summary>
public static class Art
{
    public static readonly Color Green = Color.FromArgb(58, 97, 90);
    public static readonly Color White = Color.White, Yellow = Color.FromArgb(255, 210, 0), Dim = Color.FromArgb(150, 178, 170);
    public static readonly Bitmap Menu = Load("menu.png"), Weapons = Load("weapons.png"), Faces = Load("faces.png"),
        Threat = Load("threat.png"), Font = Load("font.png"), Sky = Load("sky.png"), Title = Load("logo.png");
    const int FontScale = 4;
    /// <summary>Area being repainted. Anything outside is skipped, so a hover change only costs one row.</summary>
    public static RectangleF Area = new RectangleF(-1e6f, -1e6f, 2e6f, 2e6f);
    static readonly Dictionary<char, short[]> glyphs = LoadGlyphs();

    static Stream Res(string n) { return Assembly.GetExecutingAssembly().GetManifestResourceStream(n); }

    static Bitmap Load(string n)
    {
        using (var s = Res(n)) using (var b = new Bitmap(s))
        {
            var c = new Bitmap(b.Width, b.Height, PixelFormat.Format32bppPArgb);
            using (var g = Graphics.FromImage(c)) g.DrawImage(b, new Rectangle(0, 0, b.Width, b.Height));
            return c;
        }
    }

    /// <summary>font.fin: name[32], first, last, 4 values, count, 0, then per glyph: y offset, x1, y1, x2, y2, width, height.</summary>
    static Dictionary<char, short[]> LoadGlyphs()
    {
        var d = new Dictionary<char, short[]>();
        using (var r = new BinaryReader(Res("font.fin")))
        {
            r.ReadBytes(32);
            int first = r.ReadInt16(); r.ReadBytes(10);
            int count = r.ReadInt16(); r.ReadInt16();
            for (int i = 0; i < count; i++)
            {
                var g = new short[7];
                for (int k = 0; k < 7; k++) g[k] = r.ReadInt16();
                d[(char)(first + i)] = g;
            }
        }
        return d;
    }

    static ImageAttributes Tint(Color c)
    {
        var a = new ImageAttributes();
        a.SetColorMatrix(new ColorMatrix { Matrix00 = c.R / 255f, Matrix11 = c.G / 255f, Matrix22 = c.B / 255f });
        a.SetWrapMode(WrapMode.TileFlipXY);
        return a;
    }

    static readonly Dictionary<string, Bitmap> cache = new Dictionary<string, Bitmap>();

    /// <summary>Scaling the art is slow, so every part is drawn once at its final size and then only copied.</summary>
    static void Cached(Graphics g, string key, float x, float y, float w, float h, Action<Graphics> draw)
    {
        float k = g.Transform.Elements[0];
        Bitmap b;
        key += "|" + w + "|" + h + "|" + k;
        if (!cache.TryGetValue(key, out b))
        {
            b = new Bitmap((int)Math.Ceiling(w * k) + 1, (int)Math.Ceiling(h * k) + 1, PixelFormat.Format32bppPArgb);
            using (var c = Graphics.FromImage(b)) { Quality(c); c.ScaleTransform(k, k); draw(c); }
            cache[key] = b;
        }
        var state = g.Save();
        g.ResetTransform();
        g.InterpolationMode = InterpolationMode.NearestNeighbor;
        g.DrawImage(b, new Rectangle((int)Math.Round(x * k), (int)Math.Round(y * k), b.Width, b.Height), 0, 0, b.Width, b.Height, GraphicsUnit.Pixel);
        g.Restore(state);
    }

    const float Space = 9, Gap = 1.5f, Line = 29;

    public static float TextWidth(string t, float size)
    {
        float x = 0; short[] g;
        foreach (char c in t) x += glyphs.TryGetValue(c, out g) ? g[5] + Gap : Space;
        return x * size / Line;
    }

    public static void Text(Graphics g, string t, float x, float y, float size, Color c, StringAlignment align = StringAlignment.Near)
    {
        if (align != StringAlignment.Near) x -= TextWidth(t, size) * (align == StringAlignment.Center ? .5f : 1);
        float w = TextWidth(t, size);
        if (!Area.IntersectsWith(new RectangleF(x - 2, y - 4, w + 4, size * 1.6f + 4))) return;
        Cached(g, "t" + t + "|" + size + "|" + c.ToArgb(), x - 2, y - 4, w + 4, size * 1.6f + 4, b => RawText(b, t, 2, 4, size, c));
    }

    static void RawText(Graphics g, string t, float x, float y, float size, Color c)
    {
        float k = size / Line; short[] m;
        using (var tint = Tint(c))
            foreach (char ch in t)
            {
                if (!glyphs.TryGetValue(ch, out m)) { x += Space * k; continue; }
                var dst = new[] { new PointF(x, y + m[0] * k), new PointF(x + m[5] * k, y + m[0] * k), new PointF(x, y + (m[0] + m[6]) * k) };
                g.DrawImage(Font, dst, new RectangleF(m[1] * FontScale, m[2] * FontScale, m[5] * FontScale, m[6] * FontScale), GraphicsUnit.Pixel, tint);
                x += (m[5] + Gap) * k;
            }
    }

    public static void Sprite(Graphics g, Bitmap b, Rectangle src, float x, float y, float w, float h, float alpha = 1)
    {
        if (!Area.IntersectsWith(new RectangleF(x, y, w, h))) return;
        if (w > 400) RawSprite(g, b, src, x, y, w, h, alpha);
        else Cached(g, "s" + b.GetHashCode() + src + alpha, x, y, w, h, c => RawSprite(c, b, src, 0, 0, w, h, alpha));
    }

    static void RawSprite(Graphics g, Bitmap b, Rectangle src, float x, float y, float w, float h, float alpha)
    {
        using (var a = new ImageAttributes())
        {
            a.SetColorMatrix(new ColorMatrix { Matrix33 = alpha });
            a.SetWrapMode(WrapMode.TileFlipXY);
            g.DrawImage(b, new[] { new PointF(x, y), new PointF(x + w, y), new PointF(x, y + h) }, src, GraphicsUnit.Pixel, a);
        }
    }

    /// <summary>Sprite scaled to fit a box, centred.</summary>
    public static void Fit(Graphics g, Bitmap b, Rectangle src, RectangleF box, float alpha = 1)
    {
        float k = Math.Min(box.Width / src.Width, box.Height / src.Height), w = src.Width * k, h = src.Height * k;
        Sprite(g, b, src, box.X + (box.Width - w) / 2, box.Y + (box.Height - h) / 2, w, h, alpha);
    }

    public static GraphicsPath Round(RectangleF r, float d)
    {
        var p = new GraphicsPath();
        p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    /// <summary>Road sign built from the game's own frame: corners as they are, edges stretched.</summary>
    public static void Panel(Graphics g, RectangleF r, bool yellow = false, bool shadow = true)
    {
        if (!Area.IntersectsWith(new RectangleF(r.X, r.Y, r.Width + 4, r.Height + 6))) return;
        if (r.Height > 60) RawPanel(g, r, yellow, shadow);
        else Cached(g, "p" + yellow + shadow, r.X, r.Y, r.Width + 4, r.Height + 6, c => RawPanel(c, new RectangleF(0, 0, r.Width, r.Height), yellow, shadow));
    }

    static void RawPanel(Graphics g, RectangleF r, bool yellow, bool shadow)
    {
        if (shadow)
            using (var p = Round(new RectangleF(r.X + 4, r.Y + 6, r.Width, r.Height), 26)) using (var b = new SolidBrush(Color.FromArgb(90, 0, 0, 0))) g.FillPath(b, p);
        using (var p = Round(r, 26))
        {
            using (var b = new SolidBrush(Green)) g.FillPath(b, p);
            var old = g.Clip.Clone();
            g.SetClip(p, CombineMode.Intersect);
            var f = yellow ? new Rectangle(2, 738, 362, 280) : new Rectangle(514, 626, 362, 280);
            const int C = 40; const float D = 20;
            int[] sx = { f.X, f.X + C, f.Right - C }, sw = { C, f.Width - 2 * C, C }, sy = { f.Y, f.Y + C, f.Bottom - C }, sh = { C, f.Height - 2 * C, C };
            float[] dx = { r.X, r.X + D, r.Right - D }, dw = { D, r.Width - 2 * D, D }, dy = { r.Y, r.Y + D, r.Bottom - D }, dh = { D, r.Height - 2 * D, D };
            for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++)
                if (i != 1 || j != 1) RawSprite(g, Menu, new Rectangle(sx[i], sy[j], sw[i], sh[j]), dx[i], dy[j], dw[i] + .4f, dh[j] + .4f, 1);
            g.Clip = old;
        }
    }

    public static void Quality(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBilinear;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
    }

    // positions in the game's images
    public static readonly Rectangle Logo = new Rectangle(290, 92, 410, 324);
    public static Rectangle Check(bool on, bool hot) { return new Rectangle((on ? 160 : 0) + (hot ? 80 : 0) + 2, 2, 74, 74); }
    public static readonly Rectangle SignStar = new Rectangle(577, 1, 94, 94), SignTurn = new Rectangle(865, 1, 94, 94), SignEnd = new Rectangle(769, 1, 94, 94),
        SignUpDown = new Rectangle(97, 81, 94, 94), SignCurve = new Rectangle(1, 81, 94, 94), Pole = new Rectangle(1, 210, 21, 188);
    public static readonly Rectangle FaceNormal = new Rectangle(144, 136, 96, 110), FaceGod = new Rectangle(648, 84, 104, 114);
    public static readonly Rectangle Ak = new Rectangle(708, 198, 203, 94), Shotgun = new Rectangle(198, 410, 206, 50);
    public static readonly Rectangle ThreatFrame = new Rectangle(0, 350, 312, 114);
    public static Rectangle ThreatLevel(int i) { return new Rectangle(1, 53 + i * 60, 278, 58); }
}

public class LauncherForm : Form
{
    const int W = 900, H = 640;
    class Hot { public RectangleF R; public Action Click; public string Id; }

    readonly string dir, ini;
    readonly GameFiles files;
    readonly Size screen;
    readonly List<Hot> hots = new List<Hot>();
    readonly float scale;
    public Settings S;
    Bitmap back;
    string hover = "", message = "", dropped = "";
    int format;
    Action<Graphics> popup;                                     // open drop-down list, drawn last
    readonly System.Windows.Forms.Timer look = new System.Windows.Forms.Timer { Interval = 700 };
    PadKind Input { get { return Pads.FromCode(S.Input); } }

    public LauncherForm(string dir, Size screen, float dpiScale)
    {
        this.dir = dir; this.screen = screen;
        ini = Path.Combine(dir, "launcher.ini");
        files = new GameFiles(dir);
        S = Settings.Load(ini);
        format = Settings.FormatOf(S.Width, S.Height);
        if (!Settings.Resolutions(format, screen).Contains(new Size(S.Width, S.Height))) SetFormat(Settings.FormatOf(screen.Width, screen.Height));
        scale = Math.Min(dpiScale, Math.Min(screen.Width * .92f / W, screen.Height * .88f / H));
        Text = "Better Day LA";
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        AutoScaleMode = AutoScaleMode.None;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size((int)(W * scale), (int)(H * scale));
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (ArgumentException) { }
        KeyPreview = true;
        newest = SaveCopies.Newest(dir); padTimer.Tick += (s, e) => ReadPad();
        look.Tick += (s, e) => { if (Pads.Refresh()) Invalidate(); };
    }

    protected override void OnShown(EventArgs e) { base.OnShown(e); Pads.Refresh(); Invalidate(); look.Start(); padTimer.Start(); CheckSetup(); }

    void SetFormat(int f)
    {
        var list = Settings.Resolutions(f, screen);
        if (list.Count == 0) return;
        format = f; S.Width = list[0].Width; S.Height = list[0].Height;
    }

    public void Message(string m) { message = m; Invalidate(); }

    // ---------- painting ----------
    protected override void OnPaint(PaintEventArgs e) { Draw(e.Graphics, e.ClipRectangle); }

    /// <summary>Milliseconds for a full repaint and for one hover change.</summary>
    public string Measure()
    {
        using (var b = new Bitmap(ClientSize.Width, ClientSize.Height, PixelFormat.Format32bppPArgb)) using (var g = Graphics.FromImage(b))
        {
            Draw(g, ClientRectangle);
            var w = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 10; i++) { g.ResetTransform(); Draw(g, ClientRectangle); }
            double full = w.Elapsed.TotalMilliseconds / 10;
            var row = Pixels(hots.Find(h => h.Id == "start").R);
            g.ResetTransform(); g.SetClip(row); w.Restart();
            for (int i = 0; i < 10; i++) { g.ResetTransform(); Draw(g, row); }
            return "full " + full.ToString("0.0") + " ms, hover " + (w.Elapsed.TotalMilliseconds / 10).ToString("0.0") + " ms";
        }
    }

    public Bitmap Render()
    {
        var b = new Bitmap(ClientSize.Width, ClientSize.Height);
        using (var g = Graphics.FromImage(b)) Draw(g, ClientRectangle);
        return b;
    }

    /// <summary>For --render.</summary>
    public void Unfold(string id) { dropped = id; }

    void DrawBack()
    {
        back = new Bitmap(ClientSize.Width, ClientSize.Height, PixelFormat.Format32bppPArgb);
        using (var g = Graphics.FromImage(back))
        {
            Art.Quality(g); g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.ScaleTransform(scale, scale);
            Art.Sprite(g, Art.Sky, new Rectangle(330, 0, 1600, 1003), 0, 0, W, H);
            foreach (float x in new[] { 86f, 296f }) Art.Sprite(g, Art.Menu, Art.Pole, x, 200, 14, 90);
            foreach (float x in new[] { 86f, 296f }) Art.Sprite(g, Art.Menu, Art.Pole, x, 540, 14, 110);
            foreach (float x in new[] { 470f, 790f }) Art.Sprite(g, Art.Menu, Art.Pole, x, 540, 14, 110);
            Art.Panel(g, new RectangleF(28, 24, 340, 216));
            Art.Fit(g, Art.Title, new Rectangle(0, 0, Art.Title.Width, Art.Title.Height), new RectangleF(40, 34, 316, 158));
            Art.Text(g, "Welcome to Los Angeles", 198, 198, 25, Art.White, StringAlignment.Center);
            Art.Panel(g, new RectangleF(28, 262, 340, 312));
            Art.Panel(g, new RectangleF(392, 24, 480, 550));
        }
    }

    void Add(string id, float x, float y, float w, float h, Action click)
    {
        hots.Add(new Hot { Id = id, R = new RectangleF(x, y, w, h), Click = click });
    }

    static readonly string[] SectionNames = { "Display", "Graphics", "Controls", "Cheats", "Experimental" };
    static readonly float[] SectionHeight = { 274, 248, 270, 276, 230 };

    /// <summary>Head of a section. Folded sections show their settings in short on the right.</summary>
    float Section(Graphics g, int i, Rectangle sign, float y, string summary)
    {
        string id = "sec" + i; bool on = S.Section == i, hot = hover == id;
        Art.Sprite(g, Art.Menu, sign, 414, y + 3, 40, 40);
        Art.Text(g, SectionNames[i], 466, y + 8, 32, on || hot ? Art.Yellow : Art.White);
        if (!on) Art.Text(g, summary, 852, y + 14, Math.Min(22, 22 * 230 / Math.Max(1, Art.TextWidth(summary, 22))), hot ? Art.Yellow : Art.Dim, StringAlignment.Far);
        Add(id, 404, y, 456, 48, () => S.Section = i);
        return y + 53;
    }

    void CheckRow(Graphics g, string id, string t, float x, float y, float w, bool on, bool enabled, Action click, float size = 26)
    {
        bool hot = hover == id && enabled;
        Art.Sprite(g, Art.Menu, Art.Check(on, hot), x, y, 32, 32, enabled ? 1 : .4f);
        Art.Text(g, t, x + 42, y + 3, size, !enabled ? Art.Dim : hot ? Art.Yellow : Art.White);
        if (enabled) Add(id, x, y, w, 34, click);
    }

    /// <summary>Label and current value. A click unfolds the list of values.</summary>
    void DropRow(Graphics g, string id, string t, float y, IList<string> names, int value, bool enabled, Action<int> set)
    {
        const float X = 610, BoxW = 238;
        bool open = dropped == id, hot = enabled && (open || hover == id);
        Art.Text(g, t, 420, y + 7, 24, enabled ? Art.White : Art.Dim);
        Art.Panel(g, new RectangleF(X, y, BoxW, 38), hot, false);
        string v = value >= 0 && value < names.Count ? names[value] : "";
        Art.Text(g, v, X + 14, y + 8, Math.Min(22, 22 * (BoxW - 50) / Math.Max(1, Art.TextWidth(v, 22))), !enabled ? Art.Dim : hot ? Art.Yellow : Art.White);
        using (var b = new SolidBrush(!enabled ? Art.Dim : hot ? Art.Yellow : Art.White))
            g.FillPolygon(b, new[] { new PointF(X + BoxW - 28, y + 15), new PointF(X + BoxW - 12, y + 15), new PointF(X + BoxW - 20, y + 25) });
        if (!enabled) return;
        Add(id, X, y, BoxW, 38, () => dropped = open ? "" : id);
        if (!open) return;
        popup = c =>
        {
            // a long list opens to the side with more room and gets smaller rows, so that it stays above the sign in the corner
            float below = 582 - (y + 42), above = y - 12, row = 36; bool up = names.Count * 36 + 16 > below && above > below;
            row = Math.Min(36, ((up ? above : below) - 16) / names.Count);
            float h = names.Count * row + 16, top = up ? y - 4 - h : y + 42, size = 22 * Math.Min(1, row / 30);
            Art.Panel(c, new RectangleF(X, top, BoxW, h), true);
            for (int i = 0; i < names.Count; i++)
            {
                int n = i; string item = id + "#" + i; float iy = top + 8 + i * row;
                Art.Text(c, names[i], X + 18, iy + (row - size) / 2, Math.Min(size, 22 * (BoxW - 36) / Math.Max(1, Art.TextWidth(names[i], 22))), hover == item || i == value ? Art.Yellow : Art.White);
                Add(item, X + 6, iy, BoxW - 12, row, () => set(n));
            }
        };
    }

    /// <summary>Small sign in the lower right corner, opens the Ko-fi page in the browser.</summary>
    void Support(Graphics g)
    {
        const float X = 684, Y = 588; bool hot = hover == "kofi";
        Art.Panel(g, new RectangleF(X, Y, 188, 42), hot);
        using (var p = new Pen(Color.White, 3)) g.DrawArc(p, X + 33, Y + 14, 11, 11, -90, 180);
        using (var cup = Art.Round(new RectangleF(X + 14, Y + 11, 24, 20), 8)) g.FillPath(Brushes.White, cup);
        using (var f = new SolidBrush(Color.FromArgb(255, 94, 91)))
        {
            g.FillEllipse(f, X + 19.5f, Y + 15.5f, 7, 7); g.FillEllipse(f, X + 25.5f, Y + 15.5f, 7, 7);
            g.FillPolygon(f, new[] { new PointF(X + 20.2f, Y + 21), new PointF(X + 31.8f, Y + 21), new PointF(X + 26, Y + 27.5f) });
        }
        Art.Text(g, "Buy me a Coffee", X + 52, Y + 11, 20 * 122 / Art.TextWidth("Buy me a Coffee", 20), hot ? Art.Yellow : Art.White);
        Add("kofi", X, Y, 188, 42, () =>
        {
            try { System.Diagnostics.Process.Start("https://ko-fi.com/crysercore"); }
            catch (System.ComponentModel.Win32Exception) { Message("ko-fi.com/crysercore"); }
        });
    }

    void MenuRow(Graphics g, string id, Rectangle sign, string t, float y, float size, Action click)
    {
        bool hot = hover == id && click != null;
        float s = size * 1.45f + (hot ? 4 : 0);
        Art.Sprite(g, Art.Menu, sign, 78 - s / 2, y + 23 - s / 2, s, s, click == null ? .4f : 1);
        Art.Text(g, t, 112, y + 23 - size * .5f, size, click == null ? Art.Dim : hot ? Art.Yellow : Art.White);
        if (click != null) Add(id, 44, y + 3, 308, 40, click);
    }

    void Draw(Graphics g, Rectangle clip)
    {
        if (back == null) DrawBack();
        Art.Area = new RectangleF(clip.X / scale - 1, clip.Y / scale - 1, clip.Width / scale + 2, clip.Height / scale + 2);
        try { DrawAll(g, clip); } finally { Art.Area = new RectangleF(-1e6f, -1e6f, 2e6f, 2e6f); }
    }

    void DrawAll(Graphics g, Rectangle clip)
    {
        hots.Clear();
        g.CompositingMode = CompositingMode.SourceCopy;
        g.DrawImage(back, clip, clip, GraphicsUnit.Pixel);
        g.CompositingMode = CompositingMode.SourceOver;
        Art.Quality(g);
        g.ScaleTransform(scale, scale);

        popup = null;
        bool saved = newest != null, missing = S.Setup == "missing";
        MenuRow(g, "start", Art.SignStar, "Start Game", 270, 31, () => StartGame(false));
        MenuRow(g, "resume", Art.SignUpDown, "Continue", 316, 25, saved ? (Action)(() => StartGame(true)) : null);
        if (saved) Art.Text(g, Short(newest.Value), 350, 331, 16, hover == "resume" ? Art.Yellow : Art.Dim, StringAlignment.Far);
        MenuRow(g, "saves", Art.SignCurve, "Saved Games", 357, 25, () => { using (var f = new SavesForm(dir)) f.ShowDialog(this); newest = SaveCopies.Newest(dir); });
        MenuRow(g, "pad", Art.SignTurn, "Buttons", 398, 25, OpenMapping);
        MenuRow(g, "setup", Art.SignUpDown, "Setup Check", 439, 25, () => { using (var f = new SetupForm(dir)) f.ShowDialog(this); CheckSetup(); });
        if (S.Setup != "") Art.Text(g, missing ? "!" : "ok", 350, 453, missing ? 24 : 16, missing ? Art.Yellow : Art.Dim, StringAlignment.Far);
        MenuRow(g, "std", Art.SignCurve, "Defaults", 480, 25, () => { S = new Settings { Section = S.Section, Setup = S.Setup }; SetFormat(Settings.FormatOf(screen.Width, screen.Height)); });
        MenuRow(g, "end", Art.SignEnd, "Quit", 521, 25, Close);
        Art.Text(g, "v" + Release.Version, 350, 535, 16, Art.Dim, StringAlignment.Far);

        string[] formats = { "16:10", "16:9", "4:3" };
        bool bars = format != Settings.FormatOf(screen.Width, screen.Height);
        int cheats = (S.God ? 1 : 0) + (S.Ammo ? 1 : 0) + (S.Weapons ? 1 : 0) + (S.Levels ? 1 : 0), all = cheats;
        foreach (bool b in new[] { S.SuperPunch, S.Moon, S.Giants, S.Tiny, S.OneHit, S.Freeze, S.SuperJump, S.FastRun, S.BigHeads, S.Fly }) if (b) all++;
        int extra = (Extras.IndexOf(S.PlayAs) > 0 ? 1 : 0) + (S.HotelFix ? 1 : 0) + (S.FirstPerson ? 1 : 0) + (S.Swimming ? 1 : 0);
        string[] summary = { S.Width + " x " + S.Height + ", " + formats[format] + (S.Windowed ? ", Window" : ""),
            "AA " + Settings.AntiAliasNames[S.AntiAlias] + ", Filter " + Settings.FilterNames[S.Filter] + (S.VSync ? ", VSync" : ""),
            Pads.Names[(int)Input], S.Cheats ? all + " active" : "Off",
            extra > 0 ? extra + " active" : "Off" };
        Rectangle[] signs = { Art.SignUpDown, Art.SignCurve, Art.SignTurn, Art.SignStar, Art.SignCurve };
        float y = 34;
        for (int i = 0; i < 5; i++)
        {
            float body = Section(g, i, signs[i], y, summary[i]);
            if (S.Section == i)
            {
                if (i == 0) DrawDisplay(g, body, formats, bars);
                else if (i == 1) DrawGraphics(g, body);
                else if (i == 2) DrawControls(g, body);
                else if (i == 3) DrawCheats(g, body, cheats);
                else DrawExperimental(g, body);
                y += SectionHeight[i];
            }
            y += 50;
        }
        if (popup != null) popup(g);

        if (message == "" || W / 2f + Art.TextWidth(message, 24) / 2 + 24 < 676) Support(g);
        if (message != "")
        {
            float w = Art.TextWidth(message, 24) + 48;
            Art.Panel(g, new RectangleF((W - w) / 2, 582, w, 50), true);
            Art.Text(g, message, W / 2f, 593, 24, Art.Yellow, StringAlignment.Center);
        }
    }

    void DrawDisplay(Graphics g, float y, string[] formats, bool bars)
    {
        DropRow(g, "format", "Aspect Ratio", y, formats, format, true, SetFormat);
        var sizes = Settings.Resolutions(format, screen);
        var names = sizes.ConvertAll(r => r.Width + " x " + r.Height + (r == screen ? " (Native)" : ""));
        DropRow(g, "res", "Resolution", y + 42, names, sizes.IndexOf(new Size(S.Width, S.Height)), true, i => { S.Width = sizes[i].Width; S.Height = sizes[i].Height; });
        CheckRow(g, "win", "Windowed", 418, y + 85, 184, S.Windowed, true, () => S.Windowed = !S.Windowed, 24);
        CheckRow(g, "lock", "Lock Mouse", 610, y + 85, 238, S.LockMouse, S.Windowed, () => S.LockMouse = !S.LockMouse, 24);
        // only matters when the picture has another shape than the screen
        bars &= !S.Windowed;
        DropRow(g, "scal", "Scaling", y + 124, new[] { "Keep Aspect Ratio", "Stretch to Fill" }, bars && S.Stretch ? 1 : 0, bars, i => S.Stretch = i == 1);
        DrawPreview(g, new RectangleF(420, y + 172, 332, 96));
        CheckRow(g, "dpi", "High DPI", 676, y + 236, 172, S.HighDpi, true, () => S.HighDpi = !S.HighDpi, 24);
    }

    void DrawGraphics(Graphics g, float y)
    {
        DropRow(g, "aa", "Anti-Aliasing", y, Settings.AntiAliasNames, S.AntiAlias, true, v => S.AntiAlias = v);
        DropRow(g, "af", "Texture Filter", y + 42, Settings.FilterNames, S.Filter, true, v => S.Filter = v);
        DropRow(g, "fps", "FPS Limit", y + 84, Settings.FpsNames, S.Fps, true, v => S.Fps = v);
        DropRow(g, "fov", "Field of View", y + 126, Settings.FovNames, S.Fov, true, v => S.Fov = v);
        CheckRow(g, "vs", "VSync", 418, y + 210, 180, S.VSync, true, () => S.VSync = !S.VSync, 24);
        CheckRow(g, "intro", "Skip Intro Videos", 594, y + 210, 258, S.SkipIntro, true, () => S.SkipIntro = !S.SkipIntro, 24);
        ColorBox(g, 562, y + 168);
        DropRow(g, "cross", "Crosshair", y + 168, Settings.CrossNames, S.Cross, true, v => S.Cross = v);
    }

    /// <summary>Shows the crosshair as it is going to look. A click opens the choice of color.</summary>
    void ColorBox(Graphics g, float x, float y)
    {
        Art.Panel(g, new RectangleF(x, y, 38, 38), hover == "tint", false);
        g.SmoothingMode = SmoothingMode.None;
        foreach (var r in Settings.Crosshair(S.Cross, S.CrossTint)) using (var b = new SolidBrush(Color.FromArgb(r[4]))) g.FillRectangle(b, x + 19 + r[0] * .8f, y + 19 + r[1] * .8f, (r[2] - r[0]) * .8f, (r[3] - r[1]) * .8f);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        Add("tint", x, y, 38, 38, () =>
        {
            using (var d = new ColorDialog { Color = S.CrossTint, FullOpen = true, CustomColors = Array.ConvertAll(Settings.CrossColors, c => { int v = Convert.ToInt32(c, 16); return (v & 255) << 16 | v & 0xFF00 | v >> 16; }) })
                if (d.ShowDialog(this) == DialogResult.OK) S.CrossTint = d.Color;
        });
    }

    void DrawControls(Graphics g, float y)
    {
        var kinds = new List<PadKind> { PadKind.Keyboard };
        kinds.AddRange(Pads.Found);
        if (!kinds.Contains(Input)) kinds.Add(Input);
        DropRow(g, "input", "Input", y, kinds.ConvertAll(k => k == PadKind.Keyboard ? "Keyboard + Mouse" : Pads.Names[(int)k] + (Pads.Found.Contains(k) ? "" : " (off)")), kinds.IndexOf(Input), true,
            i => S.Input = Pads.Code(kinds[i]));
        if (Input == PadKind.Keyboard)
        {
            DrawSpeeds(g, y, "Mouse Speed"); y += ZoomRow;
            CheckRow(g, "aim", "Aim Assist", 418, y + 92, 200, S.AimAssist, true, () => S.AimAssist = !S.AimAssist, 24);
            DrawMap(g, y + 138, "Change Keys", KeyConfig.Load(dir).IsDefault);
            Art.Text(g, Pads.Error != null ? "Controllers cannot be read." : Pads.Found.Count == 0 ? "No controller found." : "Controller found, choose it above.", 420, y + 192, 20, Art.Dim);
            return;
        }
        var c = PadConfig.Load(dir, Input);
        for (int i = 0; i < 4; i++) Icons.Draw(g, Input, new[] { Btn.A, Btn.B, Btn.X, Btn.Y }[i], new RectangleF(504 + i * 25, y + 8, 22, 22));

        DrawSpeeds(g, y, "Look Speed"); y += ZoomRow;

        DropRow(g, "zone", "Dead Zone", y + 90, Settings.DeadZoneNames, S.DeadZone, true, i => S.DeadZone = i);
        CheckRow(g, "aim", "Aim Assist", 650, y + 133, 200, S.AimAssist, true, () => S.AimAssist = !S.AimAssist, 24);
        CheckRow(g, "invert", "Invert Look", 418, y + 133, 210, S.InvertLook, true, () => S.InvertLook = !S.InvertLook, 24);
        DrawMap(g, y + 178, "Change Buttons", c.IsDefault);
    }

    void DrawMap(Graphics g, float y, string text, bool untouched)
    {
        bool hot = hover == "map";
        Art.Panel(g, new RectangleF(420, y, 428, 42), hot, false);
        Art.Text(g, text + (untouched ? "" : " (customized)"), 634, y + 10, 24, hot ? Art.Yellow : Art.White, StringAlignment.Center);
        Add("map", 420, y, 428, 42, OpenMapping);
    }

    bool OnPad { get { return Input != PadKind.Keyboard; } }

    void DrawSpeeds(Graphics g, float y, string name)
    {
        DrawSpeed(g, y, "look", name, S.SpeedFor(OnPad), Settings.SpeedMin(OnPad), Settings.LookMax);
        DrawSpeed(g, y + ZoomRow, "zoom", "Zoom Speed", S.ZoomSpeed, Settings.LookMin, Settings.ZoomMax);
    }

    void DrawSpeed(Graphics g, float y, string id, string name, int speed, int min, int max)
    {
        bool changed = speed != 100, hot = hover == id || sliding == id;
        float size = 24 * Math.Min(1, 134 / Art.TextWidth(name, 24)); Art.Text(g, name, 420, y + 67 - size / 2, size, Art.White);
        float knob = SlideX + SlideW * (speed - min) / (max - min);
        using (var p = new Pen(Art.Dim, 4) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawLine(p, SlideX, y + 67, SlideX + SlideW, y + 67);
        using (var p = new Pen(hot ? Art.Yellow : Art.White, 4) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawLine(p, SlideX, y + 67, knob, y + 67);
        using (var b = new SolidBrush(hot ? Art.Yellow : Art.White)) g.FillEllipse(b, knob - 9, y + 58, 18, 18);
        Art.Text(g, speed + " %", 794, y + 58, 19, Art.White, StringAlignment.Far);
        Art.Text(g, "Reset", 848, y + 60, 16, !changed ? Art.Dim : hover == id + "reset" ? Art.Yellow : Art.White, StringAlignment.Far);
        Add(id, SlideX - 12, y + 52, SlideW + 24, 30, () => { });
        if (changed) Add(id + "reset", 802, y + 52, 50, 30, () => SetSlider(id, 100));
    }

    const float SlideX = 566, SlideW = 160, ZoomRow = 34;
    string sliding;
    int Slider(string id) { return id == "zoom" ? S.ZoomSpeed : S.SpeedFor(OnPad); }
    void SetSlider(string id, int v) { if (id == "zoom") S.SetZoomSpeed(v); else S.SetSpeed(OnPad, v); }

    void Slide(int mouseX)
    {
        int min = sliding == "zoom" ? Settings.LookMin : Settings.SpeedMin(OnPad), max = sliding == "zoom" ? Settings.ZoomMax : Settings.LookMax, old = Slider(sliding);
        SetSlider(sliding, (int)Math.Round((min + (mouseX / scale - SlideX) / SlideW * (max - min)) / 10) * 10);
        if (Slider(sliding) != old) Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e) { if (sliding != null) { sliding = null; Invalidate(); } base.OnMouseUp(e); }

    void OpenMapping()
    {
        look.Stop(); padTimer.Stop();
        using (var f = new MappingForm(dir, Input)) f.ShowDialog(this);
        padWait = true; Pads.Refresh(); look.Start(); padTimer.Start();
    }

    void DrawCheats(Graphics g, float y, int level)
    {
        CheckRow(g, "ch", "Enable Cheats", 418, y, 190, S.Cheats, true, () => S.Cheats = !S.Cheats, 22);
        CheckRow(g, "god", "Invincibility", 440, y + 42, 200, S.God, S.Cheats, () => S.God = !S.God, 22);
        CheckRow(g, "ammo", "Unlimited Ammo", 630, y + 42, 222, S.Ammo, S.Cheats, () => S.Ammo = !S.Ammo, 22);
        CheckRow(g, "wmd", "All Weapons", 440, y + 70, 200, S.Weapons, S.Cheats, () => S.Weapons = !S.Weapons, 22);
        CheckRow(g, "bali", "All Levels", 630, y + 70, 222, S.Levels, S.Cheats, () => S.Levels = !S.Levels, 22);
        CheckRow(g, "onehit", "One Hit Kills", 440, y + 98, 200, S.OneHit, S.Cheats, () => S.OneHit = !S.OneHit, 22);
        CheckRow(g, "freeze", "Freeze All", 630, y + 98, 222, S.Freeze, S.Cheats, () => S.Freeze = !S.Freeze, 22);
        CheckRow(g, "jump", "Super Jump", 440, y + 126, 200, S.SuperJump, S.Cheats, () => S.SuperJump = !S.SuperJump, 22);
        CheckRow(g, "run", "Run Faster", 630, y + 126, 222, S.FastRun, S.Cheats, () => S.FastRun = !S.FastRun, 22);
        CheckRow(g, "fly", "Hero Mode", 440, y + 154, 186, S.Fly, S.Cheats, () => S.Fly = !S.Fly, 22);
        CheckRow(g, "text", "Hide Text in Game", 630, y, 222, S.HideText, S.Cheats, () => S.HideText = !S.HideText, 22 * Math.Min(1, 180 / Art.TextWidth("Hide Text in Game", 22)));
        CheckRow(g, "heads", "Big Heads", 630, y + 154, 222, S.BigHeads, S.Cheats, () => S.BigHeads = !S.BigHeads, 22);
        CheckRow(g, "shock", "Shockwave", 464, y + 182, 158, S.Shockwave, S.Cheats && S.Fly, () => S.Shockwave = !S.Shockwave, 19);
        CheckRow(g, "punch", "Super Punch", 440, y + 210, 186, S.SuperPunch, S.Cheats, () => S.SuperPunch = !S.SuperPunch, 22);
        CheckRow(g, "moon", "Moon Gravity", 440, y + 238, 186, S.Moon, S.Cheats, () => S.Moon = !S.Moon, 22);
        CheckRow(g, "giants", "Giants", 630, y + 182, 222, S.Giants, S.Cheats, () => { S.Giants = !S.Giants; S.Tiny = false; }, 22);
        CheckRow(g, "tiny", "Tiny People", 630, y + 210, 222, S.Tiny, S.Cheats, () => { S.Tiny = !S.Tiny; S.Giants = false; }, 22);
    }

    void DrawExperimental(Graphics g, float y)
    {
        DropRow(g, "as", "Play As", y, Array.ConvertAll(Extras.Looks, l => l.Name), Extras.IndexOf(S.PlayAs), true, i => S.PlayAs = Extras.Looks[i].Id);
        CheckRow(g, "hotel", "Open Hotel (Level 7)", 418, y + 48, 304, S.HotelFix, true, () => S.HotelFix = !S.HotelFix, 24);
        CheckRow(g, "eyes", "First Person", 418, y + 84, 304, S.FirstPerson, true, () => S.FirstPerson = !S.FirstPerson, 24);
        CheckRow(g, "swim", "Swimming", 418, y + 120, 304, S.Swimming, true, () => S.Swimming = !S.Swimming, 24);
        Art.Text(g, "Works for one session. The game files are", 420, y + 166, 20, Art.Dim);
        Art.Text(g, "put back when the game ends.", 420, y + 190, 20, Art.Dim);
    }

    /// <summary>Small monitor that shows how the picture will sit on the screen.</summary>
    void DrawPreview(Graphics g, RectangleF box)
    {
        float k = Math.Min(box.Width / screen.Width, box.Height / screen.Height);
        var mon = new RectangleF(box.X + 4, box.Y, screen.Width * k, screen.Height * k);
        using (var p = Art.Round(new RectangleF(mon.X - 4, mon.Y - 4, mon.Width + 8, mon.Height + 8), 10)) g.FillPath(Brushes.Black, p);
        var pic = mon;
        float aspect = (float)S.Width / S.Height;
        if (S.Windowed)
        {
            var room = Screen.PrimaryScreen.WorkingArea.Size;
            var win = GameProcess.FitWindow(new Size(S.Width, S.Height), new Size(room.Width - 16, room.Height - 40));
            float w = win.Width * k, h = win.Height * k;
            pic = new RectangleF(mon.X + (mon.Width - w) / 2, mon.Y + (mon.Height - h) / 2, w, h);
        }
        else if (!S.Stretch || format == Settings.FormatOf(screen.Width, screen.Height))
        {
            float w = Math.Min(mon.Width, mon.Height * aspect), h = w / aspect;
            pic = new RectangleF(mon.X + (mon.Width - w) / 2, mon.Y + (mon.Height - h) / 2, w, h);
        }
        float cut = Math.Min(1600, 1000 * aspect);
        Art.Sprite(g, Art.Sky, new Rectangle(330, 0, (int)cut, (int)(cut / aspect)), pic.X, pic.Y, pic.Width, pic.Height);
        float fh = mon.Height * .72f, fw = fh * 96 / 110 * (pic.Width / pic.Height) / aspect;
        Art.Sprite(g, Art.Faces, Art.FaceNormal, pic.X + (pic.Width - fw) / 2, pic.Bottom - fh, fw, fh);
        float tx = mon.Right + 18;
        Art.Text(g, "Preview", tx, box.Y + 6, 22, Art.White);
        Art.Text(g, S.Windowed ? "window" : pic.Width < mon.Width - 1 || pic.Height < mon.Height - 1 ? "black bars" : S.Stretch && format != Settings.FormatOf(screen.Width, screen.Height) ? "stretched" : "full screen", tx, box.Y + 36, 22, Art.Yellow);
    }

    // ---------- input ----------
    Hot At(Point p)
    {
        for (int i = hots.Count - 1; i >= 0; i--) if (hots[i].R.Contains(p.X / scale, p.Y / scale)) return hots[i];
        return null;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (sliding != null) { Slide(e.X); return; }
        var h = At(e.Location); string id = h == null ? "" : h.Id;
        if (id == hover) return;
        foreach (var o in hots) if (o.Id == hover || o.Id == id) Invalidate(Pixels(o.R));
        hover = id; Cursor = h == null ? Cursors.Default : Cursors.Hand; Update();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        foreach (var o in hots) if (o.Id == hover) Invalidate(Pixels(o.R));
        hover = "";
    }

    Rectangle Pixels(RectangleF r)
    {
        return Rectangle.Intersect(ClientRectangle, Rectangle.FromLTRB((int)((r.X - 8) * scale), (int)((r.Y - 8) * scale), (int)((r.Right + 8) * scale), (int)((r.Bottom + 8) * scale)));
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        var h = At(e.Location);
        string was = dropped;
        if (h == null) { if (was != "") { dropped = ""; Invalidate(); } return; }
        // with an open list, a click anywhere else only closes it
        if (was != "" && h.Id != was && !h.Id.StartsWith(was + "#")) { dropped = ""; Invalidate(); return; }
        message = "";
        h.Click();
        if (h.Id == "look" || h.Id == "zoom") { sliding = h.Id; Slide(e.X); }
        if (dropped == was) dropped = "";
        Invalidate();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) { if (steered && hover != "") Press(); else if (e.KeyCode == Keys.Enter) StartGame(false); }
        else if (e.KeyCode == Keys.Escape) { if (dropped != "") { dropped = ""; Invalidate(); } else Close(); }
        else if (e.KeyCode >= Keys.Left && e.KeyCode <= Keys.Down) { Steer((byte)e.KeyCode); e.Handled = true; }
    }
    protected override bool IsInputKey(Keys k) { return k >= Keys.Left && k <= Keys.Down || base.IsInputKey(k); }

    // ---------- without a mouse: arrow keys, or a controller ----------
    readonly System.Windows.Forms.Timer padTimer = new System.Windows.Forms.Timer { Interval = 30 };
    bool steered, padWait = true; byte padArrow; DateTime padNext;

    /// <summary>Moves the highlight to the nearest thing in that direction.</summary>
    void Steer(byte key)
    {
        steered = true;
        var from = hots.Find(h => h.Id == hover) ?? null;
        if (from == null) { hover = dropped != "" ? dropped + "#0" : "start"; Invalidate(); return; }
        int dx = key == MenuPad.Left ? -1 : key == MenuPad.Right ? 1 : 0, dy = key == MenuPad.Up ? -1 : key == MenuPad.Down ? 1 : 0;
        if ((hover == "look" || hover == "zoom") && dx != 0) { SetSlider(hover, Slider(hover) + 10 * dx); Invalidate(); return; }
        Hot best = null; float cost = float.MaxValue;
        foreach (var h in hots)
        {
            if (h == from || dropped != "" && !h.Id.StartsWith(dropped + "#")) continue;
            // from edge to edge along the way, sideways only what does not overlap
            float along = dx != 0 ? (dx > 0 ? h.R.X - from.R.Right : from.R.X - h.R.Right) : dy > 0 ? h.R.Y - from.R.Bottom : from.R.Y - h.R.Bottom;
            float side = dx != 0 ? Math.Max(0, Math.Max(h.R.Y - from.R.Bottom, from.R.Y - h.R.Bottom)) : Math.Max(0, Math.Max(h.R.X - from.R.Right, from.R.X - h.R.Right));
            float middle = dx != 0 ? Math.Abs(h.R.Y + h.R.Height / 2 - from.R.Y - from.R.Height / 2) : Math.Abs(h.R.X + h.R.Width / 2 - from.R.X - from.R.Width / 2);
            if (along < -12) continue;
            float c = along + 3 * side + .3f * middle;
            if (c < cost) { cost = c; best = h; }
        }
        if (best != null) { hover = best.Id; Invalidate(); }
    }

    void Press()
    {
        var h = hots.Find(x => x.Id == hover); if (h == null) return;
        string was = dropped; message = ""; h.Click();
        if (dropped == was) dropped = "";
        if (dropped != "" && was == "") hover = dropped + "#0"; else if (was != "" && dropped == "") hover = was;
        Invalidate();
    }

    void ReadPad()
    {
        if (!ContainsFocus || Pads.Found.Count == 0) { padWait = true; return; }
        var s = Pads.Read(Pads.Found.Contains(Input) ? Input : Pads.Found[0]);
        if (s == null) return;
        bool any = Array.Exists(s.Down, d => d); byte way = MenuPad.Direction(s);
        if (padWait) { padWait = any; padArrow = way; padNext = DateTime.MaxValue; return; }     // what was held when the window came up
        if (way != padArrow) { padArrow = way; padNext = DateTime.Now.AddMilliseconds(400); if (way != 0) Steer(way); }
        else if (way != 0 && DateTime.Now > padNext) { padNext = DateTime.Now.AddMilliseconds(130); Steer(way); }
        if (s.Down[(int)Btn.A]) { padWait = true; if (hover == "") Steer(MenuPad.Down); else { steered = true; Press(); } }
        else if (s.Down[(int)Btn.B] && dropped != "") { padWait = true; hover = dropped; dropped = ""; Invalidate(); }
        else if (s.Down[(int)Btn.Start]) { padWait = true; StartGame(false); }
    }

    // ---------- saved games and setup ----------
    DateTime? newest;
    static string Short(DateTime t) { return t.Date == DateTime.Today ? t.ToString("HH:mm") : t.ToString("MMM d", System.Globalization.CultureInfo.InvariantCulture); }
    void CheckSetup() { S.Setup = SetupCheck.Complete(SetupCheck.Run(dir)) ? "ok" : "missing"; Invalidate(); }

    /// <summary>Keep the settings when the launcher is closed without playing.</summary>
    protected override void OnFormClosing(FormClosingEventArgs e) { SaveSettings(); base.OnFormClosing(e); }
    void SaveSettings() { try { S.Save(ini); } catch (IOException) { } catch (UnauthorizedAccessException) { } }

    // ---------- playing ----------
    void StartGame(bool resume)
    {
        if (GameProcess.IsRunning) { Message("The game is already running."); return; }
        Pads.Refresh();
        if (Input != PadKind.Keyboard && !Pads.Found.Contains(Input)) { S.Section = 2; Message("Connect the " + Pads.Names[(int)Input] + " controller or choose Keyboard."); return; }
        SaveSettings();
        look.Stop(); padTimer.Stop(); Hide();
        string result;
        try { result = new Session(files, dir, S, resume).Run(); }
        catch (Exception ex) { result = ex.Message; }
        format = Settings.FormatOf(S.Width, S.Height);
        newest = SaveCopies.Newest(dir); padWait = true;
        Show(); Activate(); Pads.Refresh(); look.Start(); padTimer.Start();
        if (result == Session.Ok) Invalidate(); else Message(result);
    }
}

/// <summary>One play session: files, cheats, and clean-up.</summary>
public class Session
{
    public const string Ok = "ok";
    readonly GameFiles files; readonly string dir; readonly Settings s;
    readonly bool resume;
    public Session(GameFiles files, string dir, Settings s, bool resume = false) { this.files = files; this.dir = dir; this.s = s; this.resume = resume; }

    public string Run()
    {
        var game = new GameProcess();
        var pad = PadConfig.Load(dir, Pads.FromCode(s.Input));
        files.Apply(s, pad);
        try
        {
            game.Start(dir, GameFiles.InnerWidth(s), s.Cheats && s.HideText, s.Windowed, s.LockMouse, pad, s.LookSpeed, s.SkipIntro || resume, s.MouseSpeed, files.HdMenus, s.HighDpi);
            Watch(game, pad);
            return Ok;
        }
        finally
        {
            if (game.Id != 0 && !game.Exited) game.Kill();
            Retry(files.Restore);
        }
    }

    /// <summary>The game may hold a file for a moment after it ends.</summary>
    static void Retry(Action a)
    {
        for (int i = 0; ; i++)
            try { a(); return; }
            catch (IOException) { if (i == 10) throw; Thread.Sleep(200); }
    }

    /// <summary>Waits. In first person view the arms go on with every picture of the game meanwhile.</summary>
    void Rest(GameProcess game, bool eyes, int ms)
    {
        if (!eyes) { Thread.Sleep(ms); return; }
        var time = System.Diagnostics.Stopwatch.StartNew(); do { Thread.Sleep(1); game.UpdateEyes(flight.Posing || swims); } while (time.ElapsedMilliseconds < ms);
    }

    void Watch(GameProcess game, PadConfig config)
    {
        bool pad = config.Kind != PadKind.Keyboard;
        timeBeginPeriod(1);
        try { Loop(game, config, pad); } finally { game.HoldMouse(false); timeEndPeriod(1); if (pad) Pads.Close(); }
    }

    readonly Flight flight = new Flight(); readonly System.Diagnostics.Stopwatch flightClock = System.Diagnostics.Stopwatch.StartNew(); double flightLast;
    PadConfig config;

    /// <summary>Hero mode and swimming: keyboard and controller at the same time, with the player's own keys. state: null without a controller or while it is not for the game.</summary>
    void Fly(GameProcess game, PadState state, bool swapped, bool busy)
    {
        double now = flightClock.Elapsed.TotalMilliseconds, dt = Math.Min(.1, (now - flightLast) / 1000); flightLast = now;
        bool wanted = s.Cheats && s.Fly; game.SetGrip(!flight.Posing && !swims && !s.FirstPerson, (long)now);
        if (Landing(game, now)) return;
        if (!wanted && !flight.Posing && !s.Swimming && !swims) return;
        if ((wanted || s.Swimming) && (busy || !game.InForeground || game.InMenu)) return;            // the game stands still
        float z = game.PlayerHeight(flight.Active); var c = game.Camera;
        if (!wanted || float.IsNaN(z) || c == null) { if (flight.Posing) { flight.Stop(); game.SetFlight(null); } if (!s.Swimming || c == null) { Swim(game, null, 0, 0, 0); return; } }
        Func<int, bool> key = row => { int k = game.KeyOf(row); return k != 0 && (GetAsyncKeyState((int)MapVirtualKey((uint)(k < 128 ? k : 0xE000 | k & 127), 3)) & 0x8000) != 0; };
        var i = new Flight.Input { Jump = key(19) || key(20), Sink = (GetAsyncKeyState(SinkKey(game)) & 0x8000) != 0, Ahead = (key(1) ? 1 : 0) - (key(2) ? 1 : 0), Side = (key(4) ? 1 : 0) - (key(3) ? 1 : 0), Clock = game.GameClock };
        if (state != null)
        {
            Func<string, bool> button = a => config.Map[a] != Btn.None && state.Down[(int)config.Map[a]];
            Func<int, double> axis = v => Math.Abs(v - 32768) < 6000 ? 0 : (v - 32768) / 32768.0;
            i.Jump |= button("Jump") || button("JumpAlt"); i.Sink |= button("Action");
            i.Ahead -= axis(swapped ? state.RY : state.LY); i.Side += axis(swapped ? state.RX : state.LX);
        }
        if (flight.Active && s.Swimming && !i.Jump) { var p = game.PlayerPlace; if (p != null && game.WaterAt(p[0], p[1]) - p[2] > 36) { flight.Stop(); game.SetFlight(null); swimming.Dive(); } }
        if (!flight.Active && s.Swimming && Swim(game, i, (long)now, dt, c[3])) return;
        if (!wanted) return;
        if (flight.Active) { bool attacks, heavy; game.Hands(out attacks, out heavy); int held = game.Holding; flight.Hands(attacks, heavy, dt, attacks ? game.Turns(Flight.Attackers) : null, held == Eyes.Sprayer || held == Eyes.Extinguisher, held == Eyes.Sprayer); }
        bool changed = flight.Update(i, (long)now, dt, z, c[3]);
        if (changed || flight.Posing) game.SetFlight(flight);
        if (flight.Impact && s.Shockwave) game.KnockOver(420);
    }

    const long FallTime = 4000; long fallUntil = -1; double fallFrom;
    /// <summary>
    /// A cutscene begins in the air: the flight ends and the player goes down to the ground at once, because the scenes of the game are made for
    /// someone who stands there. If the scene puts the player somewhere itself, that counts. True while that lasts.
    /// </summary>
    bool Landing(GameProcess game, double now)
    {
        bool scene = game.InScene;
        if (scene && flight.Posing) { flight.Stop(); game.SetFlight(null); fallUntil = (long)now + FallTime; fallFrom = double.NaN; fallStill = 0; fallLast = now; }
        if (fallUntil < 0) return false;
        var p = game.PlayerPlace; double t = (now - fallLast) / 1000;
        if (p != null && !double.IsNaN(fallFrom) && t < .05) return true;       // measured over some frames
        bool moved = p == null || !double.IsNaN(fallFrom) && Math.Abs(p[2] - fallFrom) > 2 * FallSpeed * Math.Max(t, .1);
        if (p != null && !double.IsNaN(fallFrom)) fallStill = Math.Abs(p[2] - fallFrom) < 1 ? fallStill + 1 : 0;
        if (moved || fallStill >= 3 || now > fallUntil) { fallUntil = -1; game.SetSwimming(null, false, false); return false; }
        fallFrom = p[2]; fallLast = now; game.SetSwimming(new double[] { 0, 0, -FallSpeed }, false, false); return true;
    }
    const double FallSpeed = 1200; double fallLast; int fallStill;

    readonly Swimming swimming = new Swimming(); bool swims;
    /// <summary>True while the player is in the water. i null: over.</summary>
    bool Swim(GameProcess game, Flight.Input? i, long now, double dt, double heading)
    {
        var p = i == null ? null : game.PlayerPlace;
        swimming.Factor = s.Cheats && s.FastRun ? 1.6 : 1;
        bool on = p != null && swimming.Update(i.Value, now, dt, p[2], game.WaterAt(p[0], p[1]), heading, game.PlayerFalls);
        if (on || swims) game.SetSwimming(on ? swimming.Velocity : null, on && swimming.Active, swimming.Moving, on && swimming.Active && swimming.Backwards > 0 ? Flight.Row(now / 1000.0, swimming.Backwards) : null);
        return swims = on;
    }

    /// <summary>The line below the logo in the main menu opens the page of the project's author in the browser.</summary>
    void Link(GameProcess game, bool busy)
    {
        bool down = (GetAsyncKeyState(1) & 0x8000) != 0, click = down && !linkHeld; linkHeld = down;
        if (!click || busy || !game.InForeground || !game.OnFirstPage) return;
        var p = game.Picture; if (p.IsEmpty) return;
        int inner = game.InnerWidth; double k = Math.Min((double)p.Width / inner, p.Height / 768.0), kx = s.Stretch && !s.Windowed ? (double)p.Width / inner : k, ky = s.Stretch && !s.Windowed ? p.Height / 768.0 : k;
        var at = Cursor.Position; double x = (at.X - p.X - (p.Width - inner * kx) / 2) / kx, y = (at.Y - p.Y - (p.Height - 768 * ky) / 2) / ky;
        if (Pictures.LinkOnScreen(inner).Contains((int)x, (int)y)) try { System.Diagnostics.Process.Start(Pictures.Url); } catch (System.ComponentModel.Win32Exception) { }
    }
    bool linkHeld;

    static double Look(PadState p, bool swapped) { double x = (swapped ? p.LX : p.RX) - 32768, y = (swapped ? p.LY : p.RY) - 32768; return Math.Sqrt(x * x + y * y) / 32768; }
    static bool Pushed(PadState p) { foreach (int v in new[] { p.LX, p.LY, p.RX, p.RY }) if (Math.Abs(v - 32768) > 5000) return true; return false; }

    /// <summary>C, or the next letter that the player has not given to an action of the game.</summary>
    static int SinkKey(GameProcess game)
    {
        foreach (char k in "CXVNB") if (!game.UsesKey((int)MapVirtualKey(k, 0))) return k;
        return 'C';
    }

    void Loop(GameProcess game, PadConfig config, bool pad)
    {
        this.config = config;
        var kind = config.Kind; Btn loadButton = config.Map["QuickLoad"];
        bool loadHeld = false, padLoad = false; DateTime loadUntil = DateTime.MaxValue;
        var menuPad = new MenuPad(game.MenuKey); var clock = System.Diagnostics.Stopwatch.StartNew();
        var keys = KeyConfig.Load(dir); Btn skipButton = config.Map["SkipScene"]; bool padSkip = false;
        bool menuHeld = false, photoHeld = false; Btn menuButton = config.Map["Overlay"], photoButton = config.Map["PhotoMode"]; bool padMenu = false, padPhoto = false;
        NoteForm note = null; DateTime noteUntil = DateTime.MinValue, modsDue = DateTime.MinValue;
        double aimLast = 0; bool eyesOpen = false; long padUsed = -100000; var mouse = new MouseWatch(); int round = 0; bool placed = !s.Windowed;
        bool weaponsDue = false, f9 = false;
        int want = GameProcess.FlagsFor(s), lastPlayer = 0;
        bool resuming = resume;
        DateTime seen = DateTime.MinValue, ensureUntil = DateTime.MinValue, weaponsAt = DateTime.MaxValue;
        var ingame = new Ingame(game, s, dir, pad, () => { s.Cheats = true; weaponsDue = true; weaponsAt = DateTime.Now.AddMilliseconds(400); }) { Button = menuButton, Mouse = mouse };
        while (!game.Exited)
        {
            Application.DoEvents();
            Rest(game, s.FirstPerson, pad ? 4 : ingame.Busy || s.Swimming || s.FirstPerson || s.Cheats && (s.Fly || s.SuperPunch) ? 8 : 30);
            Link(game, ingame.Busy);
            if (eyesOpen && !s.FirstPerson) game.CloseEyes(); eyesOpen = s.FirstPerson;
            if (s.Cheats && (s.Fly || s.SuperPunch)) game.UpdateHurled(clock.ElapsedMilliseconds);
            if (!pad) { Fly(game, null, false, ingame.Busy); if (++round % 40 == 0) game.MapKeys(keys); }
            if (ingame.Busy && !pad) ingame.Update(null);
            if (pad)
            {
                if (round % 250 == 0) Pads.Refresh();                       // plugged in again
                if (game.Window != IntPtr.Zero)
                {
                    var state = game.InForeground ? Pads.Read(kind) : null; 
                    // whoever plays with the controller sees no pointer, whatever the mouse does
                    if (state != null && (Pushed(state) || Array.IndexOf(state.Down, true) >= 0)) padUsed = clock.ElapsedMilliseconds;
                    bool byPad = clock.ElapsedMilliseconds - padUsed < MouseWatch.Rest;
                    if (game.InForeground) { game.HidePointer(byPad || !mouse.Active); if (byPad && !mouse.Active) game.ParkPointer(); }
                    padMenu |= state != null && (!ingame.Busy || Ingame.Closes(menuButton)) && menuButton != Btn.None && state.Down[(int)menuButton];
                    padPhoto |= state != null && !ingame.Busy && photoButton != Btn.None && state.Down[(int)photoButton];
                    bool skip = state != null && !ingame.Busy && skipButton != Btn.None && state.Down[(int)skipButton];
                    if (skip && !padSkip) game.SkipScene(); padSkip = skip;
                    if (ingame.Busy) { ingame.Update(state); state = null; }
                    state = menuPad.Update(state, game.InMenu, clock.ElapsedMilliseconds);
                    if (state != null) s.AdjustSticks(state, config.SwapSticks);
                    Fly(game, state, config.SwapSticks, ingame.Busy);
                    // the button for sinking does nothing else in the air
                    if (state != null && flight.Active && config.Map["Action"] != Btn.None) state.Down[(int)config.Map["Action"]] = false;
                    // the game's own aim assist only bends the shots, this one moves the crosshair
                    double aimNow = clock.Elapsed.TotalSeconds; bool aims = state != null && s.AimAssist && (Pushed(state) || config.Map["Attack"] != Btn.None && state.Down[(int)config.Map["Attack"]]);
                    game.SetLookSpeed(s.LookSpeed, game.AimAt(Math.Min(.05, aimNow - aimLast), clock.ElapsedMilliseconds, aims, aims ? Look(state, config.SwapSticks) : 0)); aimLast = aimNow;
                    game.Feed(state);
                    padLoad |= state != null && loadButton != Btn.None && state.Down[(int)loadButton];
                }
                if (round % 100 == 0) { game.MapKeys(keys); game.MapButtons(); }
                if (++round % 8 != 0) continue;
            }
            game.ZoomSpeed = s.ZoomSpeed; game.SetMouseLook(s.MouseSpeed);
            game.HoldMouse(s.Windowed && (s.LockMouse || ingame.Pointing));
            var now = DateTime.Now;
            bool inMenu = game.InMenu;                      // has to be asked regularly
            bool menuKey = padMenu || (GetAsyncKeyState(Ingame.MenuKey) & 0x8000) != 0 && game.InForeground, photoKey = padPhoto || (GetAsyncKeyState(Ingame.PhotoKey) & 0x8000) != 0 && game.InForeground;
            padMenu = padPhoto = false;
            if (menuKey && !menuHeld) { ingame.ToggleMenu(); }
            if (photoKey && !photoHeld) ingame.TogglePhoto();
            menuHeld = menuKey; photoHeld = photoKey;
            int flags = GameProcess.FlagsFor(s);            // changed in the panel
            if (flags != want) { want = flags; game.EnsureFlags(flags & 1); game.SetFlags(flags & 6); }
            bool load = padLoad || (GetAsyncKeyState(0x76) & 0x8000) != 0 && game.InForeground;      // F7
            padLoad = false;
            if (resuming && game.Drawing) { game.RequestContinue(); resuming = false; }
            else if (load && !loadHeld) { game.RequestQuickLoad(true); loadUntil = now.AddMilliseconds(500); }
            else if (now > loadUntil) { game.RequestQuickLoad(false); loadUntil = DateTime.MaxValue; }
            loadHeld = load;
            string text = game.QuickNote();
            if (text != null || note != null && now > noteUntil)
            {
                if (note != null) { note.Dispose(); note = null; }
                var picture = game.Picture;
                if (text != null && game.InForeground && !picture.IsEmpty) { note = new NoteForm(text, picture); note.Show(); noteUntil = now.AddSeconds(2); }
            }
            if (seen == DateTime.MinValue)
            {
                if (game.Window == IntPtr.Zero) continue;
                seen = now; ensureUntil = now.AddSeconds(25);
            }
            // the game changes its window a few times while it starts, afterwards the player may move it
            if (!placed) { game.PlaceWindow(new Size(s.Width, s.Height), Screen.PrimaryScreen.WorkingArea); placed = now > seen.AddSeconds(15); }
            if (now > modsDue) { game.ApplyMods(s); game.SetFirstPerson(s.FirstPerson); modsDue = now.AddMilliseconds(250); }
            int player = game.Player;
            if (player > 0 && player != lastPlayer) { ensureUntil = now.AddSeconds(3); weaponsAt = now.AddSeconds(4); weaponsDue = s.Cheats && s.Weapons; }
            if (player == 0) weaponsDue = false;
            if ((player == 0 || text == "Game loaded") && flight.Posing) { flight.Stop(); game.SetFlight(null); }      // another player stands there now
            lastPlayer = player;
            // Only for a while, so that cheats can still be switched off by hand in the game.
            if (want != 0 && now < ensureUntil) game.EnsureFlags(want);
            bool key = (GetAsyncKeyState(0x78) & 0x8000) != 0;
            if (key && !f9 && player > 0 && s.Cheats && s.Weapons) { weaponsDue = true; weaponsAt = now; }
            f9 = key;
            // the main menu has a player too. In a menu the W of the code means up, so the code waits for the level
            if (weaponsDue && inMenu && weaponsAt < now.AddSeconds(1)) weaponsAt = now.AddSeconds(1);
            if (weaponsDue && now > weaponsAt)
            {
                if (game.SendWeapons()) weaponsDue = false;
                else weaponsAt = DateTime.Now.AddSeconds(2);        // a key of the player got in between
            }
        }
        menuPad.ReleaseAll(); ingame.Dispose(); mouse.Dispose();
        if (note != null) note.Dispose();
    }

    [DllImport("user32")] static extern short GetAsyncKeyState(int k);
    [DllImport("user32")] static extern uint MapVirtualKey(uint code, uint type);
    [DllImport("winmm")] static extern uint timeBeginPeriod(uint ms);
    [DllImport("winmm")] static extern uint timeEndPeriod(uint ms);
}

/// <summary>Small sign at the top of the game picture, for example after a quick save. Clicks go through, the focus stays.</summary>
public class NoteForm : Form
{
    const float H = 46, TextSize = 24;
    readonly string text; readonly float scale, w;

    public NoteForm(string text, Rectangle picture)
    {
        this.text = text;
        scale = Math.Max(0.7f, picture.Height / 1000f); w = Art.TextWidth(text, TextSize) + 52;
        FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; AutoScaleMode = AutoScaleMode.None;
        StartPosition = FormStartPosition.Manual; Opacity = 0.95;
        Size = new Size((int)(w * scale), (int)(H * scale));
        Location = new Point(picture.X + (picture.Width - Width) / 2, picture.Y + (int)(14 * scale));
        using (var p = Art.Round(new RectangleF(0, 0, Width, Height), 14 * scale)) Region = new Region(p);
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }

    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams { get { var c = base.CreateParams; c.ExStyle |= 0x080000A8; return c; } }

    protected override void OnPaint(PaintEventArgs e) { Draw(e.Graphics); }
    public void Draw(Graphics g)
    {
        Art.Quality(g); g.Clear(Art.Green); g.ScaleTransform(scale, scale);
        using (var p = Art.Round(new RectangleF(4, 4, w - 8, H - 8), 10)) using (var pen = new Pen(Art.White, 2)) g.DrawPath(pen, p);
        Art.Text(g, text, w / 2, 11, TextSize, Art.Yellow, StringAlignment.Center);
    }
}

/// <summary>Sign on top of the game for in-game switches. Never takes the focus away. Not shown anywhere yet.</summary>
public class OverlayForm : Form
{
    const int W = 560, Head = 74, Row = 34;
    readonly string title; readonly string[] lines; readonly float scale;

    public OverlayForm(string title, params string[] lines)
    {
        this.title = title; this.lines = lines;
        var scr = Screen.PrimaryScreen.Bounds;
        using (var g = CreateGraphics()) scale = g.DpiX / 96f;
        FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; AutoScaleMode = AutoScaleMode.None;
        StartPosition = FormStartPosition.Manual;
        Size = new Size((int)(W * scale), (int)((Head + lines.Length * Row + 16) * scale));
        Location = new Point(scr.X + (scr.Width - Width) / 2, scr.Y + (int)(24 * scale));
        using (var p = Art.Round(new RectangleF(0, 0, Width, Height), 26 * scale)) Region = new Region(p);
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }

    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams { get { var c = base.CreateParams; c.ExStyle |= 0x08000088; return c; } }

    protected override void OnPaint(PaintEventArgs e) { Draw(e.Graphics); }
    public void Draw(Graphics g)
    {
        Art.Quality(g); g.ScaleTransform(scale, scale);
        Art.Panel(g, new RectangleF(0, 0, W, Height / scale), false, false);
        Art.Text(g, title, W / 2f, 22, 34, Art.White, StringAlignment.Center);
        for (int i = 0; i < lines.Length; i++) Art.Text(g, lines[i], W / 2f, Head + i * Row, 24, Art.Yellow, StringAlignment.Center);
    }
}

static class Program
{
    [DllImport("user32")] static extern bool SetProcessDPIAware();

    [STAThread]
    static int Main(string[] args)
    {
        SetProcessDPIAware();
        Application.EnableVisualStyles();
        string dir = AppDomain.CurrentDomain.BaseDirectory;
        if (args.Length > 1 && args[0] == "--selftest") return SelfTest.Run(args[1]);
        var screen = Screen.PrimaryScreen.Bounds.Size;
        float dpi; using (var g = Graphics.FromHwnd(IntPtr.Zero)) dpi = g.DpiX / 96f;
        if (args.Length > 1 && args[0] == "--render") { SelfTest.Render(args[1], screen); return 0; }

        bool first;
        using (new Mutex(true, "BetterDayLA-Launcher", out first))
        {
            if (!first && Environment.GetEnvironmentVariable("BDLA_TEST") == null) return 0;
            if (!File.Exists(Path.Combine(dir, "BadDayLA.exe")) || !File.Exists(Path.Combine(dir, GameFiles.Conf)) || !File.Exists(Path.Combine(dir, GameFiles.Fov)))
            {
                MessageBox.Show("Put the launcher into the game folder, next to BadDayLA.exe. dgVoodoo.conf and the FOV fix are needed as well.", "Better Day LA");
                return 1;
            }
            var files = new GameFiles(dir);
            var form = new LauncherForm(dir, screen, dpi);
            if (files.NeedsRestore && !GameProcess.IsRunning)
            {
                files.Restore();
                form.Message("Game files restored after a crash.");
            }
            Application.Run(form);
        }
        return 0;
    }
}
