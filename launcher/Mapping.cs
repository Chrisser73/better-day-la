using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

/// <summary>Plain window that assigns the game's actions to controller buttons, or to keys and mouse buttons. Opened by the launcher or as BetterDayLA-Input.exe.</summary>
public class MappingForm : Form
{
    const int Seconds = 5; const string Title = "Better Day LA - Buttons";
    readonly string dir;
    readonly ComboBox device = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
    readonly ActionList list = new ActionList();
    readonly CheckBox swap = new CheckBox { Text = "Swap left and right stick", AutoSize = true };
    readonly Label state = new Label { AutoSize = false };
    readonly Button save = new Button { Text = "Save" }, reset = new Button { Text = "Defaults" }, close = new Button { Text = "Close" };
    readonly Timer timer = new Timer { Interval = 15 };
    readonly List<PadKind> kinds = new List<PadKind>();
    PadConfig config; KeyConfig keys;           // keys: only while the keyboard is selected
    bool dirty, filling, released; int tick;
    DateTime until;
    /// <summary>Controller that was selected last, for the launcher.</summary>
    public PadKind Kind { get { return config == null ? PadKind.Keyboard : config.Kind; } }

    public MappingForm(string dir, PadKind start)
    {
        this.dir = dir;
        Text = Title;
        Font = SystemFonts.MessageBoxFont;
        AutoScaleMode = AutoScaleMode.None;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = SystemColors.Window;
        float k; using (var g = CreateGraphics()) k = g.DpiX / 96f;
        Func<int, int> px = v => (int)(v * k);
        ClientSize = new Size(px(560), px(620)); MinimumSize = new Size(px(480), px(400));
        MaximizeBox = false; KeyPreview = true;
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (ArgumentException) { }

        var top = new Label { Text = "Device", AutoSize = true, Location = new Point(px(16), px(18)) };
        device.SetBounds(px(100), px(14), px(260), px(26));
        state.SetBounds(px(16), px(48), px(528), px(22)); state.ForeColor = SystemColors.GrayText;
        state.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        list.SetBounds(px(16), px(76), px(528), px(466)); list.K = k;
        list.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        swap.Location = new Point(px(16), px(552)); swap.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        
        foreach (var b in new[] { reset, save, close })
        {
            b.SetBounds(px(b == reset ? 16 : b == save ? 344 : 448), px(580), px(96), px(28));
            b.Anchor = AnchorStyles.Bottom | (b == reset ? AnchorStyles.Left : AnchorStyles.Right);
        }
        Controls.AddRange(new Control[] { top, device, state, list, swap, reset, save, close });

        device.SelectedIndexChanged += (s, e) => { if (!filling && CanLeave()) Show(kinds[device.SelectedIndex]); else if (!filling) Fill(config.Kind); };
        swap.CheckedChanged += (s, e) => { if (!filling) { config.SwapSticks = swap.Checked; Changed(); } };
        reset.Click += (s, e) => { StopCapture(); config.Reset(); if (keys != null) keys.Reset(); Fill(config.Kind); Changed(); };
        save.Click += (s, e) => Store();
        close.Click += (s, e) => Close();
        list.NameClicked += StartCapture;
        list.ButtonClicked += PickFromMenu;
        timer.Tick += (s, e) => Tick();
        Pads.Refresh();
        Show(start);
        timer.Start();
    }

    // ---------- device ----------
    void Show(PadKind k) { StopCapture(); config = PadConfig.Load(dir, k); keys = k == PadKind.Keyboard ? KeyConfig.Load(dir) : null; dirty = false; Fill(k); Changed(false); }

    /// <summary>Only connected controllers, plus the selected one if it has been unplugged.</summary>
    void Fill(PadKind selected)
    {
        filling = true;
        kinds.Clear(); kinds.Add(PadKind.Keyboard); kinds.AddRange(Pads.Found);
        if (!kinds.Contains(selected)) kinds.Add(selected);
        device.Items.Clear();
        foreach (var k in kinds) device.Items.Add(k == PadKind.Keyboard ? "Keyboard + Mouse" : Pads.Names[(int)k] + (Pads.Found.Contains(k) ? "" : "  (not connected)"));
        device.SelectedIndex = kinds.IndexOf(selected);
        swap.Checked = config.SwapSticks; swap.Visible = keys == null;
        filling = false;
        if (keys == null) Pads.Read(selected);      // opens it, only then it is known whether it has Share
        list.Config = config; list.Keys = keys; list.PerformLayout(); list.Invalidate();
        Note();
    }

    void Note()
    {
        state.Text = keys != null ? "Click an action, then press a key. Click the right side for the mouse buttons." : Pads.Error != null ? "Controllers cannot be read: " + Pads.Error
            : Pads.Found.Contains(config.Kind) ? "Click an action, then press a button. Or click the button on the right to pick one."
            : "Not connected. Click the button on the right to pick one from the list.";
    }

    void Changed(bool now = true)
    {
        dirty = now; save.Enabled = now; list.Invalidate();
        Text = Title + (now ? " *" : "");
    }

    bool Store()
    {
        try { if (keys != null) keys.Save(dir); else config.Save(dir); Changed(false); return true; }
        catch (Exception e)
        {
            if (!(e is IOException) && !(e is UnauthorizedAccessException)) throw;
            MessageBox.Show(this, e.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error); return false;
        }
    }

    /// <summary>False: stay here.</summary>
    bool CanLeave()
    {
        StopCapture();
        if (!dirty) return true;
        var r = MessageBox.Show(this, "Save the changes for " + Pads.Names[(int)config.Kind] + "?", Title, MessageBoxButtons.YesNoCancel);
        return r == DialogResult.No || r == DialogResult.Yes && Store();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!CanLeave()) e.Cancel = true; else { timer.Stop(); Pads.Close(); }
        base.OnFormClosing(e);
    }

    // ---------- assigning ----------
    void StartCapture(GameAction a)
    {
        if (list.Capturing == a) { StopCapture(); return; }
        if (keys == null && !Pads.Found.Contains(config.Kind)) { PickFromMenu(a); return; }
        list.Capturing = a; until = DateTime.Now.AddSeconds(Seconds); released = false; list.Invalidate();
    }

    void StopCapture() { if (list.Capturing == null) return; list.Capturing = null; list.Invalidate(); }

    void Tick()
    {
        if (++tick % 40 == 0 && Pads.Refresh() && !device.DroppedDown) { if (keys == null && !Pads.Found.Contains(config.Kind)) StopCapture(); Fill(config.Kind); }
        var a = list.Capturing;
        if (a == null) return;
        double left = (until - DateTime.Now).TotalSeconds;
        if (left <= 0) { StopCapture(); return; }
        list.SetLeft(left);
        if (keys != null) return;                   // ProcessCmdKey
        var s = Pads.Read(config.Kind);
        if (s == null) return;
        int i = Array.IndexOf(s.Down, true);
        if (i < 0) released = true;                 // a button that was still held does not count
        else if (released) { StopCapture(); Assign(a, (Btn)i); }
    }

    protected override bool ProcessCmdKey(ref Message m, Keys k)
    {
        if (k == Keys.Escape) { if (list.Capturing != null) StopCapture(); else Close(); return true; }
        if (keys != null && list.Capturing != null && (m.Msg == 0x100 || m.Msg == 0x104))
        {
            long l = m.LParam.ToInt64(); var a = list.Capturing; StopCapture(); Assign(a, (int)(l >> 16 & 127 | (l >> 24 & 1) << 7)); return true;
        }
        return base.ProcessCmdKey(ref m, k);
    }

    void PickFromMenu(GameAction a)
    {
        StopCapture();
        var menu = new ContextMenuStrip { ImageScalingSize = new Size((int)(24 * list.K), (int)(24 * list.K)), Font = Font };
        if (keys != null)
        {
            for (int i = 1; i < 4; i++) { int code = i << 8; menu.Items.Add(KeyConfig.Name(code), null, (s, e) => Assign(a, code)); }
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Default: " + KeyConfig.Name(KeyConfig.DefaultFor(a)), null, (s, e) => Assign(a, KeyConfig.DefaultFor(a)));
            menu.Items.Add("Not assigned", null, (s, e) => Assign(a, 0));
            menu.Show(Cursor.Position); return;
        }
        for (var b = Btn.A; (int)b < Pads.Buttons; b++)
        {
            if (!Pads.Has(config.Kind, b)) continue;
            var btn = b; var bmp = new Bitmap(menu.ImageScalingSize.Width, menu.ImageScalingSize.Height);
            using (var g = Graphics.FromImage(bmp)) Icons.Draw(g, config.Kind, b, new RectangleF(0, 0, bmp.Width, bmp.Height));
            menu.Items.Add(new ToolStripMenuItem(Pads.Label(config.Kind, b), bmp, (s, e) => Assign(a, btn)));
        }
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem("Not assigned", null, (s, e) => Assign(a, Btn.None)));
        menu.Show(Cursor.Position);
    }

    void Assign(GameAction a, int code)
    {
        int old = keys.Map[a.Id]; if (old == code) return;
        if (code != KeyConfig.DefaultFor(a) && Array.IndexOf(KeyConfig.Taken, code) >= 0) { MessageBox.Show(this, KeyConfig.Name(code) + " belongs to the launcher.", Title); return; }
        var other = code == 0 || code == KeyConfig.DefaultFor(a) ? null : Array.Find(KeyConfig.Actions, o => o != a && keys.Map[o.Id] == code);
        if (other != null)
        {
            var r = Ask(KeyConfig.Name(code), other); if (r == DialogResult.Cancel) return;
            if (r == DialogResult.Yes) keys.Map[other.Id] = old;
        }
        keys.Map[a.Id] = code; Changed();
    }

    DialogResult Ask(string used, GameAction other)
    {
        return MessageBox.Show(this, used + " is already used for \"" + other.Name + "\".\n\nYes: swap the two\nNo: use it for both", Title, MessageBoxButtons.YesNoCancel);
    }

    void Assign(GameAction a, Btn b)
    {
        var old = config.Map[a.Id];
        if (old == b) return;
        var other = b == Btn.None ? null : Array.Find(GameAction.All, o => o != a && config.Map[o.Id] == b);
        if (other != null)
        {
            var r = Ask(Pads.Label(config.Kind, b), other);
            if (r == DialogResult.Cancel) return;
            if (r == DialogResult.Yes) config.Map[other.Id] = old;
        }
        config.Map[a.Id] = b; Changed();
    }

    /// <summary>For --render.</summary>
    public void Preview(string file, GameAction capturing)
    {
        StartPosition = FormStartPosition.Manual; ShowInTaskbar = false; Location = new Point(-5000, -5000);
        Show(); timer.Stop(); Application.DoEvents();
        list.Capturing = capturing; list.SetLeft(3.2); list.Refresh();
        using (var b = new Bitmap(Width, Height)) { DrawToBitmap(b, new Rectangle(0, 0, Width, Height)); b.Save(file); }
        timer.Stop(); dirty = false;
    }
}

/// <summary>Scrolling list: action on the left, its button on the right, countdown below the action.</summary>
class ActionList : ScrollableControl
{
    public PadConfig Config; public KeyConfig Keys; public GameAction Capturing;
    GameAction[] All { get { return Keys != null ? KeyConfig.Actions : GameAction.All; } }
    public float K = 1;
    public event Action<GameAction> NameClicked, ButtonClicked;
    double left; int hover = -1; bool hoverButton;
    int Row { get { return (int)(40 * K); } }
    int Split { get { return ClientSize.Width - (int)((Keys != null ? 230 : 170) * K); } }

    public ActionList() { DoubleBuffered = true; ResizeRedraw = true; AutoScroll = true; BackColor = SystemColors.Window; }
    public void SetLeft(double v) { bool redraw = (int)(v * 10) != (int)(left * 10); left = v; if (redraw) Invalidate(); }

    protected override void OnLayout(LayoutEventArgs e) { AutoScrollMinSize = new Size(0, All.Length * Row + 1); VerticalScroll.SmallChange = Row; base.OnLayout(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; if (Config == null) return;
        for (int i = 0; i < All.Length; i++)
        {
            var a = All[i]; int y = i * Row + AutoScrollPosition.Y;
            if (y > ClientSize.Height || y + Row < 0) continue;
            bool cap = a == Capturing;
            if (cap) g.FillRectangle(SystemBrushes.Info, 0, y, Split, Row);
            else if (hover == i) g.FillRectangle(SystemBrushes.ControlLight, hoverButton ? Split : 0, y, hoverButton ? ClientSize.Width - Split : Split, Row);
            var name = new Rectangle((int)(8 * K), y, Split - (int)(8 * K), cap ? Row / 2 + 2 : Row);
            TextRenderer.DrawText(g, a.Name, Font, name, ForeColor, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            if (cap)
            {
                TextRenderer.DrawText(g, (Keys != null ? "Press a key... " : "Press a button... ") + Math.Ceiling(left) + " s", Font, new Rectangle(name.X, y + Row / 2 - 1, name.Width, Row / 2 - 2), SystemColors.HotTrack, TextFormatFlags.VerticalCenter);
                g.FillRectangle(SystemBrushes.HotTrack, 0, y + Row - (int)(3 * K), (float)(Split * left / 5), 3 * K);
            }
            g.DrawLine(SystemPens.ControlLight, 0, y + Row - 1, ClientSize.Width, y + Row - 1);
            if (Keys != null)
            {
                int code = Keys.Map[a.Id];
                TextRenderer.DrawText(g, KeyConfig.Name(code), Font, new Rectangle(Split + (int)(8 * K), y, ClientSize.Width - Split - (int)(8 * K), Row), code == 0 ? SystemColors.GrayText : ForeColor, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                continue;
            }
            var b = Config.Map[a.Id];
            Icons.Draw(g, Config.Kind, b, new RectangleF(Split + 8 * K, y + 6 * K, 28 * K, 28 * K));
            TextRenderer.DrawText(g, Pads.Label(Config.Kind, b), Font, new Rectangle(Split + (int)(44 * K), y, ClientSize.Width - Split - (int)(44 * K), Row), b == Btn.None ? SystemColors.GrayText : ForeColor, TextFormatFlags.VerticalCenter);
            g.DrawLine(SystemPens.ControlLight, 0, y + Row - 1, ClientSize.Width, y + Row - 1);
        }
    }

    int At(Point p) { int i = (p.Y - AutoScrollPosition.Y) / Row; return i >= 0 && i < All.Length ? i : -1; }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        int i = At(e.Location); bool b = e.X >= Split;
        if (i != hover || b != hoverButton) { hover = i; hoverButton = b; Invalidate(); }
        Cursor = i < 0 ? Cursors.Default : Cursors.Hand; base.OnMouseMove(e);
    }
    protected override void OnMouseLeave(EventArgs e) { hover = -1; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        Focus(); base.OnMouseDown(e);
        int i = At(e.Location); if (i < 0 || e.Button != MouseButtons.Left) return;
        var h = e.X >= Split ? ButtonClicked : NameClicked;
        if (h != null) h(All[i]);
    }
}

#if INPUT_TOOL
static class Program
{
    [System.Runtime.InteropServices.DllImport("user32")] static extern bool SetProcessDPIAware();
    [STAThread]
    static void Main()
    {
        SetProcessDPIAware();
        Application.EnableVisualStyles();
        string dir = AppDomain.CurrentDomain.BaseDirectory;
        if (!File.Exists(Path.Combine(dir, "BadDayLA.exe"))) { MessageBox.Show("Put this tool into the game folder, next to BadDayLA.exe.", "Better Day LA"); return; }
        Pads.Refresh();
        Application.Run(new MappingForm(dir, Pads.Found.Count > 0 ? Pads.Found[0] : PadKind.Keyboard));
    }
}
#endif
