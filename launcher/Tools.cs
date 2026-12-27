using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Windows.Forms;

/// <summary>Looks whether everything the launcher needs is in the game folder. Only reads.</summary>
public static class SetupCheck
{
    public const string Releases = "https://github.com/Chrisser73/better-day-la/releases";
    public class Item { public string Name, Found, Url; public bool Ok, Needed; }

    public static List<Item> Run(string dir)
    {
        var l = new List<Item>(); Func<string, string> at = f => Path.Combine(dir, f);
        Action<string, bool, bool, string, string, string> add = (name, needed, ok, good, bad, url) => l.Add(new Item { Name = name, Needed = needed, Ok = ok, Found = ok ? good : bad, Url = ok ? null : url });
        add("Game, PC version 1.1.0", true, IsVersion(at("BadDayLA.exe")), "found", File.Exists(at("BadDayLA.exe")) ? "BadDayLA.exe is another version" : "BadDayLA.exe is missing", null);
        add("dgVoodoo 2", true, Product(at("D3D9.dll")).IndexOf("dgVoodoo", StringComparison.OrdinalIgnoreCase) >= 0 && File.Exists(at(GameFiles.Conf)), "version " + Version(at("D3D9.dll")),
            File.Exists(at("D3D9.dll")) ? "dgVoodoo.conf is missing" : "D3D9.dll is missing", "https://github.com/dege-diosg/dgVoodoo2/releases");
        add("FOV fix", true, File.Exists(at(Path.ChangeExtension(GameFiles.Fov, ".asi"))) && File.Exists(at(GameFiles.Fov)), "found", "not found", "https://github.com/alphayellow1/AlphaYellowWidescreenFixes");
        add("ASI loader", true, File.Exists(at("winmm.dll")) || File.Exists(at("dinput8.dll")) || File.Exists(at("version.dll")), "found", "winmm.dll is missing", "https://github.com/ThirteenAG/Ultimate-ASI-Loader/releases");
        add("Game folder can be written to", true, CanWrite(dir), "yes", "no, move the game out of Program Files", null);
        int size = TextureSize(at("texture\\unit\\aw_body.dds"));
        add("2x textures", false, size >= 1024, "installed", "original textures", Releases);
        add("HD menus and text", false, Menus.Installed(dir), "installed", "original menus", Releases);
        return l;
    }

    public static bool Complete(List<Item> l) { return l.TrueForAll(i => i.Ok || !i.Needed); }

    /// <summary>The bytes that the launcher replaces in memory have to be where it expects them.</summary>
    static bool IsVersion(string exe)
    {
        const int Base = 0x400000;
        try
        {
            using (var f = File.Open(exe, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                var b = new byte[QuickLoad.HookCode.Length]; f.Position = QuickLoad.HookAt - Base;
                if (f.Read(b, 0, b.Length) != b.Length) return false;
                for (int i = 0; i < b.Length; i++) if (b[i] != QuickLoad.HookCode[i]) return false;
                return true;
            }
        }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
    }

    static string Product(string f) { return File.Exists(f) ? FileVersionInfo.GetVersionInfo(f).ProductName + " " + FileVersionInfo.GetVersionInfo(f).FileDescription : ""; }
    static string Version(string f) { if (!File.Exists(f)) return ""; var v = FileVersionInfo.GetVersionInfo(f); return v.FileMajorPart + "." + v.FileMinorPart + "." + v.FileBuildPart; }

    static bool CanWrite(string dir)
    {
        string f = Path.Combine(dir, "launcher_test.tmp");
        try { File.WriteAllText(f, ""); File.Delete(f); return true; }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
    }

    static int TextureSize(string dds)
    {
        try { using (var r = new BinaryReader(File.OpenRead(dds))) { r.BaseStream.Position = 12; return r.ReadInt32(); } }
        catch (IOException) { return 0; }
    }
}

/// <summary>Copies of the folder with the saved games. Nothing is ever deleted: before going back to a copy the current state is copied too.</summary>
public class SaveCopies
{
    const string Stamp = "yyyy-MM-dd_HH-mm-ss";
    readonly string saves, copies;
    public SaveCopies(string dir) { saves = Path.Combine(dir, "Save"); copies = Path.Combine(dir, "SaveBackups"); }

    public class Copy { public string Path, Name; public DateTime When; public int Games; }

    /// <summary>Newest saved game, or null.</summary>
    public static DateTime? Newest(string dir)
    {
        DateTime? best = null; string d = Path.Combine(dir, "Save");
        if (Directory.Exists(d)) foreach (string f in Directory.GetFiles(d, "*.SAV", SearchOption.AllDirectories)) { var t = File.GetLastWriteTime(f); if (best == null || t > best) best = t; }
        return best;
    }

    public class Game { public string Name; public DateTime When; }
    /// <summary>The saved games the player has now, newest first.</summary>
    public List<Game> Games()
    {
        var l = new List<Game>();
        if (Directory.Exists(saves)) foreach (string f in Directory.GetFiles(saves, "*.SAV", SearchOption.AllDirectories)) l.Add(new Game { Name = System.IO.Path.GetFileNameWithoutExtension(f), When = File.GetLastWriteTime(f) });
        l.Sort((a, b) => b.When.CompareTo(a.When));
        return l;
    }

    public static int Count(string d) { return Directory.Exists(d) ? Directory.GetFiles(d, "*.SAV", SearchOption.AllDirectories).Length : 0; }
    public int Current { get { return Count(saves); } }

    public List<Copy> All()
    {
        var l = new List<Copy>();
        if (!Directory.Exists(copies)) return l;
        foreach (string d in Directory.GetDirectories(copies))
        {
            string n = System.IO.Path.GetFileName(d); DateTime t;
            if (n.Length < Stamp.Length || !DateTime.TryParseExact(n.Substring(0, Stamp.Length), Stamp, CultureInfo.InvariantCulture, DateTimeStyles.None, out t)) continue;
            l.Add(new Copy { Path = d, When = t, Games = Count(d), Name = n.Length > Stamp.Length ? "before going back" : "" });
        }
        l.Sort((a, b) => b.When.CompareTo(a.When));
        return l;
    }

    public void Make(bool automatic = false) { Make(DateTime.Now, automatic); }
    void Make(DateTime now, bool automatic)
    {
        if (Current == 0) throw new IOException("There are no saved games.");
        string to;
        do { to = Path.Combine(copies, now.ToString(Stamp, CultureInfo.InvariantCulture) + (automatic ? "_before" : "")); now = now.AddSeconds(1); } while (Directory.Exists(to));
        CopyFolder(saves, to + ".part"); Directory.Move(to + ".part", to);          // an interrupted copy never looks like a finished one
    }

    public void GoBack(Copy c)
    {
        if (Current > 0) Make(true);
        string fresh = saves + ".new", old = saves + ".old";
        if (Directory.Exists(fresh)) Directory.Delete(fresh, true);
        CopyFolder(c.Path, fresh);
        if (Directory.Exists(saves)) { if (Directory.Exists(old)) Directory.Delete(old, true); Directory.Move(saves, old); }
        Directory.Move(fresh, saves);
        if (Directory.Exists(old)) Directory.Delete(old, true);                     // it is in the copy that was just made
    }

    static void CopyFolder(string from, string to)
    {
        Directory.CreateDirectory(to);
        foreach (string f in Directory.GetFiles(from)) File.Copy(f, Path.Combine(to, Path.GetFileName(f)), true);       // keeps the time, the game shows it
        foreach (string d in Directory.GetDirectories(from)) CopyFolder(d, Path.Combine(to, Path.GetFileName(d)));
    }
}

/// <summary>Plain window with a list and a few buttons.</summary>
public class ListForm : Form
{
    protected readonly ListView List = new ListView { View = View.Details, FullRowSelect = true, HideSelection = false, MultiSelect = false, HeaderStyle = ColumnHeaderStyle.Nonclickable, ShowItemToolTips = true };
    protected readonly Label Note = new Label { AutoSize = false };
    readonly List<Button> buttons = new List<Button>(); readonly float k;

    protected ListForm(string title, params object[] columns)
    {
        Text = "Better Day LA - " + title; Font = SystemFonts.MessageBoxFont; AutoScaleMode = AutoScaleMode.None; BackColor = SystemColors.Window;
        FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false; ShowInTaskbar = false; StartPosition = FormStartPosition.CenterParent;
        using (var g = CreateGraphics()) k = g.DpiX / 96f;
        ClientSize = new Size(Px(560), Px(330));
        List.SetBounds(Px(16), Px(16), Px(528), Px(220)); Note.SetBounds(Px(16), Px(244), Px(528), Px(38)); Note.ForeColor = SystemColors.GrayText;
        for (int i = 0; i < columns.Length; i += 2) List.Columns.Add((string)columns[i], Px((int)columns[i + 1]));
        Controls.Add(List); Controls.Add(Note);
    }
    int Px(int v) { return (int)(v * k); }

    protected Button Add(string text, int width, Action click)
    {
        int x = 16; foreach (var o in buttons) x += (int)Math.Round(o.Width / k) + 8;
        var b = new Button { Text = text }; b.SetBounds(Px(x), Px(290), Px(width), Px(28)); b.Click += (s, e) => Try(click);
        buttons.Add(b); Controls.Add(b); return b;
    }
    void Try(Action a)
    {
        try { a(); }
        catch (Exception e) { if (!(e is IOException) && !(e is UnauthorizedAccessException)) throw; MessageBox.Show(this, e.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }
    protected override bool ProcessCmdKey(ref Message m, Keys key) { if (key == Keys.Escape) { Close(); return true; } return base.ProcessCmdKey(ref m, key); }

    /// <summary>For --render.</summary>
    public void Preview(string file)
    {
        StartPosition = FormStartPosition.Manual; Location = new Point(-4000, -4000); Show(); Application.DoEvents();
        using (var b = new Bitmap(Width, Height)) { DrawToBitmap(b, new Rectangle(0, 0, Width, Height)); b.Save(file); }
        Close();
    }
}

public class SetupForm : ListForm
{
    readonly string dir; List<SetupCheck.Item> items;
    public SetupForm(string dir) : base("Setup", "", 40, "Part", 220, "Result", 250)
    {
        this.dir = dir;
        Add("Check Again", 120, Check); Add("Open Download Page", 170, () => Process.Start(Url ?? SetupCheck.Releases)); Add("Close", 96, Close);
        Check();
    }
    /// <summary>The page for the selected line, null: the one of this project.</summary>
    string Url { get { return List.SelectedIndices.Count == 0 ? null : items[List.SelectedIndices[0]].Url; } }

    void Check()
    {
        items = SetupCheck.Run(dir); List.Items.Clear();
        foreach (var i in items)
        {
            var row = new ListViewItem(new[] { i.Ok ? "\u2714" : i.Needed ? "\u2718" : "\u2013", i.Name + (i.Needed ? "" : " (optional)"), i.Found }) { UseItemStyleForSubItems = false };
            row.SubItems[0].ForeColor = i.Ok ? Color.ForestGreen : i.Needed ? Color.Firebrick : Color.Gray; List.Items.Add(row);
        }
        Note.Text = (SetupCheck.Complete(items) ? "Everything that is needed is there." : "Something is missing.") + " Open Download Page shows the page for the selected line, or the page of Better Day LA.";
    }
}

public class SavesForm : ListForm
{
    readonly SaveCopies copies; readonly string dir; readonly Button back; List<SaveCopies.Copy> all;
    public SavesForm(string dir) : base("Saved Games", "Date", 170, "Content", 150, "", 180)
    {
        this.dir = dir; copies = new SaveCopies(dir);
        Add("Back Up Now", 120, () => { copies.Make(); Fill(); });
        back = Add("Restore", 96, Restore); Add("Open Folder", 110, () => Process.Start(Directory.Exists(Path.Combine(dir, "SaveBackups")) ? Path.Combine(dir, "SaveBackups") : dir)); Add("Close", 96, Close);
        List.SelectedIndexChanged += (s, e) => back.Enabled = Selected != null;
        Fill();
    }

    /// <summary>The selected backup. The current saved games are in the list only to look at.</summary>
    SaveCopies.Copy Selected { get { return List.SelectedItems.Count == 0 ? null : List.SelectedItems[0].Tag as SaveCopies.Copy; } }

    void Fill()
    {
        List.Groups.Clear(); var now = List.Groups.Add("now", "Saved games"); var old = List.Groups.Add("old", "Backups");
        all = copies.All(); List.Items.Clear();
        foreach (var m in copies.Games()) List.Items.Add(new ListViewItem(new[] { m.When.ToString("g"), m.Name, List.Items.Count == 0 ? "newest, used by Continue" : "" }, now));
        foreach (var c in all) List.Items.Add(new ListViewItem(new[] { c.When.ToString("g"), c.Games + (c.Games == 1 ? " saved game" : " saved games"), c.Name }, old) { Tag = c });
        if (all.Count == 0) List.Items.Add(new ListViewItem(new[] { "none yet", "", "" }, old) { ForeColor = SystemColors.GrayText });
        back.Enabled = false;
        Note.Text = "Back Up Now copies all saved games to the folder SaveBackups. To go back, select a backup and click Restore.";
    }

    void Restore()
    {
        var c = Selected; if (c == null) return;
        if (GameProcess.IsRunning) throw new IOException("Close the game first.");
        if (MessageBox.Show(this, "Go back to the saved games from " + c.When.ToString("g") + "? The current ones are backed up first.", Text, MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return;
        copies.GoBack(c); Fill();
    }
}
