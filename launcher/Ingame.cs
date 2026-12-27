using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

/// <summary>
/// What the launcher adds while a level is running: a panel with cheats and options, and the photo mode.
/// Both pause the game. Runs in the loop of the session, so nothing in here may wait for long.
/// </summary>
public class Ingame : IDisposable
{
    public const byte MenuKey = 0x77, PhotoKey = 0x7A;                  // F8, F11
    const int FirstRepeat = 400, Repeat = 120;
    const byte Enter = 0x0D, Shift = 0x10, Escape = 0x1B, Left = 0x25, Up = 0x26, Right = 0x27, Down = 0x28;

    readonly GameProcess game; readonly Settings s; readonly string dir; readonly bool pad; readonly Action weapons;
    readonly Keyboard keys = new Keyboard(); readonly List<Row> all = new List<Row>(); List<Row> rows;
    PanelForm panel; NoteForm note; long noteUntil; bool photo, paused; int current; float[] camera; long last;
    byte arrow; long next; bool[] before = new bool[Pads.Buttons]; bool wait;

    public class Row { public string Name; public Func<string> Value; public Action<int> Change; public bool Cheat, Level; }

    public Ingame(GameProcess game, Settings s, string dir, bool pad, Action weapons)
    {
        this.game = game; this.s = s; this.dir = dir; this.pad = pad; this.weapons = weapons;
        all.AddRange(Rows(s, pad, weapons, Close, OpenPhoto, pad ? (Action<int>)game.SetLookSpeed : game.SetMouseSpeed));
    }

    public static List<Row> Rows(Settings s, bool pad, Action weapons, Action close, Action photo, Action<int> look)
    {
        var l = new List<Row>();
        Action<string, Func<bool>, Action<bool>> cheat = (n, get, set) => l.Add(new Row { Name = n, Cheat = true,
            Value = () => s.Cheats && get() ? "On" : "Off",
            Change = d => { bool on = !(s.Cheats && get()); if (on && !s.Cheats) Settings.ClearCheats(s); if (on) s.Cheats = true; set(on); } });
        l.Add(new Row { Name = "Resume", Level = true, Change = d => close() });
        cheat("Invincibility", () => s.God, v => s.God = v);
        cheat("Unlimited Ammo", () => s.Ammo, v => s.Ammo = v);
        cheat("One Hit Kills", () => s.OneHit, v => s.OneHit = v);
        cheat("Super Punch", () => s.SuperPunch, v => s.SuperPunch = v);
        cheat("Super Jump", () => s.SuperJump, v => s.SuperJump = v);
        cheat("Hero Mode", () => s.Fly, v => s.Fly = v);
        cheat("  Shockwave", () => s.Fly && s.Shockwave, v => { s.Shockwave = v; if (v) s.Fly = true; });
        cheat("Run Faster", () => s.FastRun, v => s.FastRun = v);
        cheat("Freeze All", () => s.Freeze, v => s.Freeze = v);
        cheat("Big Heads", () => s.BigHeads, v => s.BigHeads = v);
        cheat("Moon Gravity", () => s.Moon, v => s.Moon = v);
        cheat("Giants", () => s.Giants, v => { s.Giants = v; if (v) s.Tiny = false; });
        cheat("Tiny People", () => s.Tiny, v => { s.Tiny = v; if (v) s.Giants = false; });
        l.Add(new Row { Name = "Get All Weapons", Level = true, Change = d => { close(); weapons(); } });
        l.Add(new Row { Name = "First Person", Value = () => s.FirstPerson ? "On" : "Off", Change = d => s.FirstPerson = !s.FirstPerson });
        l.Add(new Row { Name = "Crosshair", Value = () => Settings.CrossNames[s.Cross], Change = d => s.Cross = (s.Cross + d + Settings.CrossNames.Length) % Settings.CrossNames.Length });
        l.Add(new Row { Name = "Crosshair Color", Value = () => { int i = Array.IndexOf(Settings.CrossColors, s.CrossColor); return i < 0 ? "Custom" : Settings.CrossColorNames[i]; },
            Change = d => { int i = Array.IndexOf(Settings.CrossColors, s.CrossColor), n = Settings.CrossColors.Length; s.CrossColor = Settings.CrossColors[i < 0 ? 0 : (i + d + n) % n]; } });
        l.Add(new Row { Name = "Aim Assist", Value = () => s.AimAssist ? "On" : "Off", Change = d => s.AimAssist = !s.AimAssist });
        l.Add(new Row { Name = pad ? "Look Speed" : "Mouse Speed", Value = () => s.SpeedFor(pad) + " %", Change = d => { s.SetSpeed(pad, s.SpeedFor(pad) + 10 * d); look(s.SpeedFor(pad)); } });
        l.Add(new Row { Name = "Zoom Speed", Value = () => s.ZoomSpeed + " %", Change = d => s.SetZoomSpeed(s.ZoomSpeed + 10 * d) });
        if (pad)
        {
            l.Add(new Row { Name = "Invert Look", Value = () => s.InvertLook ? "On" : "Off", Change = d => s.InvertLook = !s.InvertLook });
        }
        l.Add(new Row { Name = "Photo Mode", Level = true, Change = d => photo() });
        return l;
    }

    /// <summary>True while the panel or the photo mode has the controls. The game must not see the controller then.</summary>
    public bool Busy { get { return panel != null || photo; } }

    // ---------- opening and closing ----------
    public void ToggleMenu() { if (photo) ClosePhoto(); else if (panel != null) Close(); else Open(); }
    public void TogglePhoto() { if (photo) ClosePhoto(); else OpenPhoto(); }

    void Open()
    {
        var picture = game.Picture;
        if (picture.IsEmpty || !game.InForeground) return;
        paused = game.Pause(true); if (!paused && !game.MenuOpen) return;       // behind a menu nothing is running anyway
        rows = paused ? all : all.FindAll(r => !r.Level); if (!paused) rows.Insert(0, new Row { Name = "Back", Change = d => Close() });      // there is no level to use some of them in
        current = 0; Listen();
        panel = new PanelForm(rows, picture, paused) { Current = 0 };
        panel.Show();
    }

    void Close() { DropPanel(); if (!photo) { keys.Stop(); Resume(); } }
    void Resume() { if (paused) game.Pause(false); paused = false; }
    void DropPanel() { if (panel != null) { panel.Dispose(); panel = null; } }

    void Listen() { keys.Start(() => game.InForeground && game.Picture.Contains(Cursor.Position)); if (Mouse != null) Mouse.Take(); at = PointF.Empty; arrow = 0; wait = true; }

    // ---------- mouse ----------
    public MouseWatch Mouse; PointF at;
    /// <summary>The mouse is being used in the panel.</summary>
    public bool Pointing { get { return panel != null && Mouse != null && Mouse.Active; } }
    /// <summary>The game holds the real pointer or hides it, so the panel has one of its own. It goes away when the mouse rests.</summary>
    void FollowMouse()
    {
        int clicks = keys.TakeClicks(); if (Mouse == null) return; var way = Mouse.Take();
        if (!Pointing) { panel.Pointer = PointF.Empty; return; }
        if (at.IsEmpty) at = panel.Middle(current);
        bool moved = way.X != 0 || way.Y != 0; at = panel.Inside(new PointF(at.X + way.X, at.Y + way.Y)); panel.Pointer = at;
        int row = panel.RowAt(at); if (row < 0) return;
        if (moved && row != current) { current = row; panel.Current = row; }
        if (clicks > 0) Change(1);
    }

    void OpenPhoto()
    {
        bool open = panel != null;
        if (open && !paused) { Close(); return; }                                // there is no level to look at
        if (!open && (!game.InForeground || !(paused = game.Pause(true)))) return;
        camera = game.Camera;
        if (camera == null) { DropPanel(); keys.Stop(); Resume(); return; }
        DropPanel(); photo = true; Listen(); last = -1;
        game.SetPhoto(camera); game.ShowDisplays(false);
        Say(pad ? "Sticks: Move, look   Triggers: Down, up   A: Save picture   B: Back" : "W A S D: Move   Q E: Down, up   Arrows: Look   Shift: Faster   Enter: Save picture   Esc: Back", 5000);
    }

    void ClosePhoto()
    {
        photo = false; keys.Stop(); Say(null, 0);
        game.SetPhoto(null); game.ShowDisplays(true); Resume();
    }

    void Say(string text, int ms)
    {
        if (note != null) { note.Dispose(); note = null; }
        var picture = game.Picture;
        if (text == null || picture.IsEmpty) return;
        note = new NoteForm(text, picture); note.Show(); noteUntil = ms + clock.ElapsedMilliseconds;
    }
    readonly Stopwatch clock = Stopwatch.StartNew();

    // ---------- controls ----------
    /// <summary>Called every few milliseconds while Busy. s: the controller, null without one.</summary>
    public void Update(PadState p)
    {
        long now = clock.ElapsedMilliseconds;
        if (note != null && now > noteUntil) Say(null, 0);
        var pressed = keys.Take();
        if (p != null)
        {
            if (wait && !Array.Exists(p.Down, d => d)) wait = false;            // the button that opened this
            if (!wait) for (int i = 0; i < before.Length; i++) if (p.Down[i] && !before[i]) pressed.Add(KeyFor((Btn)i, Button));
            p.Down.CopyTo(before, 0);
        }
        if (photo) { Photo(p, pressed, now); return; }
        foreach (byte k in pressed)
        {
            if (k == Escape) { Close(); return; }
            if (k == Enter) Change(1);
            if (!Busy || photo) return;
        }
        FollowMouse(); if (!Busy || photo) return;
        byte want = Direction(p);
        if (want != arrow) { arrow = want; next = now + FirstRepeat; if (want != 0) Move(want); }
        else if (want != 0 && now >= next) { next = now + Repeat; Move(want); }
    }

    /// <summary>The button that opens the panel. It closes it again, unless it is needed in there.</summary>
    public Btn Button = Btn.None;
    public static bool Closes(Btn b) { return b != Btn.None && b != Btn.A && b != Btn.Up && b != Btn.Down && b != Btn.Left && b != Btn.Right; }

    /// <summary>What a button does in the panel. The one that opened it does nothing here, the session closes the panel with it.</summary>
    public static byte KeyFor(Btn b, Btn open) { return b == open && Closes(b) ? (byte)0 : b == Btn.A ? Enter : b == Btn.B || b == Btn.Start || b == Btn.Back ? Escape : (byte)0; }

    byte Direction(PadState p)
    {
        foreach (byte k in new[] { Up, Down, Left, Right }) if (keys.IsDown(k)) return k;
        return p == null || wait ? (byte)0 : MenuPad.Direction(p);
    }

    void Move(byte k)
    {
        if (k == Up || k == Down) { current = (current + (k == Down ? 1 : rows.Count - 1)) % rows.Count; panel.Current = current; }
        else if (rows[current].Value != null) Change(k == Right ? 1 : -1);
    }

    void Change(int direction) { rows[current].Change(direction); if (panel != null) panel.Invalidate(); }

    // ---------- photo mode ----------
    void Photo(PadState p, List<byte> pressed, long now)
    {
        if (pressed.Contains(Escape)) { ClosePhoto(); return; }
        if (pressed.Contains(Enter)) { SavePicture(); last = -1; return; }
        float dt = last < 0 ? 0 : Math.Min(0.1f, (now - last) / 1000f); last = now;
        float ahead = Key(0x57) - Key(0x53), side = Key(0x44) - Key(0x41), up = Key(0x45) - Key(0x51), turn = Key(Right) - Key(Left), tilt = Key(Up) - Key(Down);
        if (p != null && !wait)
        {
            ahead -= Axis(p.LY); side += Axis(p.LX); turn += Axis(p.RX); tilt -= Axis(p.RY);
            up += (p.Down[(int)Btn.RT] ? 1 : 0) - (p.Down[(int)Btn.LT] ? 1 : 0);
        }
        Fly(camera, ahead, side, up, turn, tilt, dt * (keys.IsDown(Shift) || p != null && p.Down[(int)Btn.L3] ? 3 : 1), dt);
        game.SetPhoto(camera);
    }

    float Key(byte k) { return keys.IsDown(k) ? 1 : 0; }
    static float Axis(int v) { float a = (v - 32768) / 32768f; return Math.Abs(a) < 0.18f ? 0 : a; }

    /// <summary>camera: x, y, z, heading, pitch, roll. Looking down is a positive pitch. Moves in the direction of view, the pitch stops short of straight up and down.</summary>
    public static void Fly(float[] c, float ahead, float side, float up, float turn, float tilt, float way, float dt)
    {
        const float Speed = 250, Turn = 1.4f, MaxTilt = 1.45f;
        c[3] -= turn * Turn * dt; c[4] = Math.Max(-MaxTilt, Math.Min(MaxTilt, c[4] - tilt * Turn * dt));
        if (c[3] > Math.PI) c[3] -= (float)(2 * Math.PI); else if (c[3] < -Math.PI) c[3] += (float)(2 * Math.PI);
        double flat = Math.Cos(c[4]);
        c[0] += (float)(Math.Cos(c[3]) * flat * ahead + Math.Sin(c[3]) * side) * Speed * way;
        c[1] += (float)(Math.Sin(c[3]) * flat * ahead - Math.Cos(c[3]) * side) * Speed * way;
        c[2] += (float)(up - Math.Sin(c[4]) * ahead) * Speed * way;
    }

    void SavePicture()
    {
        Say(null, 0); Application.DoEvents(); System.Threading.Thread.Sleep(120);       // until the sign is off the screen
        var r = game.Picture;
        if (r.IsEmpty) return;
        string folder = Path.Combine(dir, "Photos"), name = "BetterDayLA_" + DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss") + ".png";
        try
        {
            Directory.CreateDirectory(folder);
            using (var b = new Bitmap(r.Width, r.Height, PixelFormat.Format24bppRgb))
            {
                using (var g = Graphics.FromImage(b)) g.CopyFromScreen(r.Location, Point.Empty, r.Size);
                b.Save(Path.Combine(folder, name), ImageFormat.Png);
            }
            Say("Saved: Photos\\" + name, 2000);
        }
        catch (Exception e)
        {
            if (!(e is IOException) && !(e is UnauthorizedAccessException) && !(e is ExternalException)) throw;
            Say("The picture could not be saved.", 3000);
        }
    }

    public void Dispose() { DropPanel(); keys.Stop(); Say(null, 0); }

    /// <summary>Reads the keyboard before Windows hands the keys to the game. Only while the panel or the photo mode is open.</summary>
    class Keyboard
    {
        readonly HashSet<byte> down = new HashSet<byte>(); List<byte> pressed = new List<byte>();
        IntPtr hook, mouse; HookProc proc, mouseProc; Func<bool> ours; int clicks; bool taken;
        public int TakeClicks() { int n = clicks; clicks = 0; return n; }

        public void Start(Func<bool> mine) { ours = mine; clicks = 0; taken = false; down.Clear(); pressed.Clear(); if (mouse == IntPtr.Zero) { mouseProc = MouseHook; mouse = SetWindowsHookEx(14, mouseProc, GetModuleHandle(null), 0); } if (hook != IntPtr.Zero) return; proc = Hook; hook = SetWindowsHookEx(13, proc, GetModuleHandle(null), 0); }
        public void Stop() { if (mouse != IntPtr.Zero) UnhookWindowsHookEx(mouse); mouse = IntPtr.Zero; if (hook != IntPtr.Zero) UnhookWindowsHookEx(hook); hook = IntPtr.Zero; down.Clear(); pressed.Clear(); }
        public bool IsDown(byte k) { return down.Contains(k); }
        public List<byte> Take() { var l = pressed; pressed = new List<byte>(); return l; }

        IntPtr Hook(int code, IntPtr message, IntPtr data)
        {
            if (code < 0) return CallNextHookEx(hook, code, message, data);
            int vk = Marshal.ReadInt32(data), flags = Marshal.ReadInt32(data, 8); byte k = (byte)(vk == 0xA0 || vk == 0xA1 ? Shift : vk);
            // everything with Alt or the Windows key belongs to Windows, and so do our own two keys
            if ((flags & 0x20) != 0 || vk == 0x5B || vk == 0x5C || vk == 0x12 || vk == 0xA4 || vk == 0xA5 || vk == MenuKey || vk == PhotoKey) return CallNextHookEx(hook, code, message, data);
            if ((flags & 0x80) == 0) { if (down.Add(k)) pressed.Add(k); } else if (!down.Remove(k)) return CallNextHookEx(hook, code, message, data);   // pressed before, the game waits for this
            return (IntPtr)1;
        }

        /// <summary>Clicks are for us, the menu of the game behind the panel must not see them.</summary>
        IntPtr MouseHook(int code, IntPtr message, IntPtr data)
        {
            int m = (int)message; if (code < 0 || m == 0x200) return CallNextHookEx(mouse, code, message, data);
            if (m == 0x201 && ours()) { clicks++; taken = true; return (IntPtr)1; }
            if (m == 0x202 && taken) { taken = false; return (IntPtr)1; }
            return CallNextHookEx(mouse, code, message, data);
        }

        delegate IntPtr HookProc(int code, IntPtr message, IntPtr data);
        [DllImport("user32", SetLastError = true)] static extern IntPtr SetWindowsHookEx(int id, HookProc p, IntPtr module, uint thread);
        [DllImport("user32")] static extern bool UnhookWindowsHookEx(IntPtr h);
        [DllImport("user32")] static extern IntPtr CallNextHookEx(IntPtr h, int code, IntPtr message, IntPtr data);
        [DllImport("kernel32", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string name);
    }
}

/// <summary>The panel over the picture of the game. It never gets the focus.</summary>
public class PanelForm : Form
{
    const float W = 470, Head = 78, RowHeight = 37, Foot = 50;
    readonly List<Ingame.Row> rows; readonly float scale; readonly bool paused; int current;
    public int Current { set { current = value; Invalidate(); } }
    PointF pointer;
    /// <summary>In pixels of the panel, empty: none.</summary>
    public PointF Pointer { set { if (pointer == value) return; pointer = value; Invalidate(); } }
    public PointF Middle(int row) { return new PointF(Width / 2f, (Head + (row + .35f) * RowHeight) * scale); }
    public PointF Inside(PointF p) { return new PointF(Math.Max(6, Math.Min(Width - 12, p.X)), Math.Max(6, Math.Min(Height - 12, p.Y))); }
    public int RowAt(PointF p) { int i = (int)Math.Floor((p.Y / scale - Head + 4) / RowHeight); return i < 0 || i >= rows.Count ? -1 : i; }

    public PanelForm(List<Ingame.Row> rows, Rectangle picture, bool paused = true)
    {
        this.rows = rows; this.paused = paused;
        float h = Head + rows.Count * RowHeight + Foot;
        scale = Math.Min(picture.Height / 800f, picture.Height * 0.94f / h);
        FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; AutoScaleMode = AutoScaleMode.None;
        StartPosition = FormStartPosition.Manual;
        Size = new Size((int)(W * scale), (int)(h * scale));
        Location = new Point(picture.X + (picture.Width - Width) / 2, picture.Y + (picture.Height - Height) / 2);
        using (var p = Art.Round(new RectangleF(0, 0, Width, Height), 18 * scale)) Region = new Region(p);
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }

    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams { get { var c = base.CreateParams; c.ExStyle |= 0x080000A8; return c; } }

    protected override void OnPaint(PaintEventArgs e) { Draw(e.Graphics); }
    public void Draw(Graphics g)
    {
        float h = Head + rows.Count * RowHeight + Foot;
        Art.Quality(g); g.Clear(Art.Green); g.ScaleTransform(scale, scale);
        using (var p = Art.Round(new RectangleF(5, 5, W - 10, h - 10), 14)) using (var pen = new Pen(Art.White, 2.5f)) g.DrawPath(pen, p);
        Art.Text(g, "Better Day LA", W / 2, 22, 36, Art.White, StringAlignment.Center);
        for (int i = 0; i < rows.Count; i++)
        {
            float y = Head + i * RowHeight; var c = i == current ? Art.Yellow : Art.White; string v = rows[i].Value == null ? null : rows[i].Value();
            if (i == current) using (var b = new SolidBrush(Color.FromArgb(70, 0, 0, 0))) g.FillRectangle(b, 18, y - 4, W - 36, RowHeight - 3);
            Art.Text(g, rows[i].Name, 36, y, 25, c);
            if (v != null) Art.Text(g, v, W - 36, y, 25, v == "Off" && i != current ? Art.Dim : c, StringAlignment.Far);
        }
        if (paused) Art.Text(g, "The game is paused.", W / 2, h - 38, 18, Art.Dim, StringAlignment.Center);
        if (pointer.IsEmpty) return;
        float x = pointer.X / scale, top = pointer.Y / scale; var arrow = new[] { 0f, 0, 0, 25, 6, 20, 10, 29, 15, 27, 11, 18, 19, 18 }; var way = new PointF[7];
        for (int i = 0; i < 7; i++) way[i] = new PointF(x + arrow[2 * i], top + arrow[2 * i + 1]);
        g.FillPolygon(Brushes.White, way); using (var pen = new Pen(Color.Black, 2) { LineJoin = LineJoin.Round }) g.DrawPolygon(pen, way);
    }
}
