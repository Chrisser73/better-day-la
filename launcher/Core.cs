using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

// Settings, game files with backup, and everything that touches the game process.

public class Settings
{
    public int Width = 1920, Height = 1200;
    public bool Windowed, LockMouse = true, HighDpi = true, Stretch, VSync = true, SkipIntro, InvertLook, Cheats, God, Ammo, Weapons, Levels, HideText,
        OneHit, SuperPunch, SuperJump, FastRun, Freeze, BigHeads, Giants, Tiny, Moon, Fly, Shockwave, AimAssist = true, HotelFix, FirstPerson, Swimming;
    public int AntiAlias = 2, Filter = 3, Fps = 0, Fov = 0;     // indexes into the option lists
    public int Cross = 0;                                       // crosshair, index into the option list
    public string CrossColor = "FFFFFF";                        // red, green, blue
    public string Input = "keyboard";                           // one of Pads.Codes
    public int LookSpeed = 100;                                 // turning with the stick, percent
    public int MouseSpeed = 100;                                // looking around with the mouse, percent
    public int ZoomSpeed = 100;                                 // looking around while zoomed in, percent of the usual
    public string Setup = "";                                   // result of the last setup check: "", "ok" or "missing"
    public string PlayAs = "anthony";                           // one of Extras.Looks
    public int DeadZone = 0;                                    // index into the option list
    public int Section = 0;                                     // section that is unfolded in the launcher

    public static readonly string[] AntiAliasNames = { "Off", "2x", "4x", "8x" };
    public static readonly string[] AntiAliasValues = { "off", "2x", "4x", "8x" };
    public static readonly string[] FilterNames = { "Default", "Trilinear", "8x", "16x" };
    public static readonly string[] FilterValues = { "appdriven", "trilinear", "8", "16" };
    public static readonly string[] FpsNames = { "Off", "60", "120" };
    public static readonly string[] FpsValues = { "0", "60", "120" };
    public static readonly string[] FovNames = { "Normal", "+10 %", "+20 %", "+30 %" };
    public static readonly string[] FovValues = { "1.0", "1.1", "1.2", "1.3" };

    public static readonly string[] CrossNames = { "Thin", "Bold", "Extra Bold" };
    public static readonly string[] CrossColors = { "FFFFFF", "FFD200", "00FF40", "00E5FF", "FF40FF", "FF3020" }, CrossColorNames = { "White", "Yellow", "Green", "Cyan", "Pink", "Red" };
    public Color CrossTint { get { int v; return Color.FromArgb(255, int.TryParse(CrossColor, NumberStyles.HexNumber, null, out v) ? Color.FromArgb(v & 0xFFFFFF) : Color.White); } set { CrossColor = (value.ToArgb() & 0xFFFFFF).ToString("X6"); } }

    /// <summary>The crosshair as rectangles against the middle of the picture: left, top, right, bottom, color. The bold ones have a dark edge, so that they stand out from everything.</summary>
    public static int[][] Crosshair(int size, Color color)
    {
        int near = new[] { 3, 5, 7 }[size], far = new[] { 11, 17, 25 }[size], half = new[] { 0, 1, 3 }[size], edge = size == 0 ? 0 : 1; var l = new List<int[]>();
        for (int e = edge; e >= 0; e--)
        {
            int c = e > 0 ? unchecked((int)0xD0000000) : color.ToArgb();
            foreach (int s in new[] { -1, 1 })
            {
                int a = s < 0 ? 1 - far : near, b = s < 0 ? 1 - near : far;
                l.Add(new[] { a - e, -half - e, b + e, half + 1 + e, c }); l.Add(new[] { -half - e, a - e, half + 1 + e, b + e, c });
            }
        }
        return l.ToArray();
    }

    /// <summary>The same crosshair with each of its lines moved outwards.</summary>
    public static int[][] Opened(int[][] parts, int by)
    {
        var l = new int[parts.Length][];
        for (int i = 0; i < l.Length; i++) { var r = (int[])parts[i].Clone(); int x = r[0] + r[2] - 1, y = r[1] + r[3] - 1, k = Math.Abs(x) > Math.Abs(y) ? 0 : 1, d = (k == 0 ? x : y) < 0 ? -by : by; r[k] += d; r[k + 2] += d; l[i] = r; }
        return l;
    }

    public static readonly string[] DeadZoneNames = { "Game Default", "5 %", "10 %", "15 %", "20 %", "25 %" };

    /// <summary>The player's stick settings: an extra dead zone around the centre, and looking up and down reversed.</summary>
    public void AdjustSticks(PadState p, bool swapped)
    {
        Zone(ref p.LX, ref p.LY); Zone(ref p.RX, ref p.RY);
        if (!InvertLook) return;
        if (swapped) p.LY = 65535 - p.LY; else p.RY = 65535 - p.RY;
    }

    /// <summary>Nothing inside the zone, outside of it the way starts at 0, so that slow movements stay possible.</summary>
    void Zone(ref int x, ref int y)
    {
        if (DeadZone == 0) return;
        double dx = x - 32768, dy = y - 32768, r = Math.Sqrt(dx * dx + dy * dy), zone = DeadZone * .05 * 32768;
        double k = r <= zone ? 0 : (r - zone) / (32768 - zone) * 32768 / r;
        x = Math.Max(0, Math.Min(65535, (int)Math.Round(32768 + dx * k))); y = Math.Max(0, Math.Min(65535, (int)Math.Round(32768 + dy * k)));
    }

    public static Settings Load(string path)
    {
        var s = new Settings();
        if (!File.Exists(path)) return s;
        foreach (string line in File.ReadAllLines(path))
        {
            int p = line.IndexOf('=');
            if (p < 1) continue;
            var f = typeof(Settings).GetField(line.Substring(0, p));
            string v = line.Substring(p + 1);
            int n; bool b;
            if (f == null || f.IsStatic) continue;
            if (f.FieldType == typeof(int) && int.TryParse(v, out n)) f.SetValue(s, n);
            else if (f.FieldType == typeof(bool) && bool.TryParse(v, out b)) f.SetValue(s, b);
            else if (f.FieldType == typeof(string)) f.SetValue(s, v);
        }
        s.AntiAlias = Clamp(s.AntiAlias, AntiAliasNames); s.Filter = Clamp(s.Filter, FilterNames);
        s.Fps = Clamp(s.Fps, FpsNames); s.Fov = Clamp(s.Fov, FovNames); s.DeadZone = Clamp(s.DeadZone, DeadZoneNames); s.Cross = Clamp(s.Cross, CrossNames);
        s.LookSpeed = Math.Max(LookMin, Math.Min(LookMax, s.LookSpeed)); s.MouseSpeed = Math.Max(MouseMin, Math.Min(LookMax, s.MouseSpeed)); s.SetZoomSpeed(s.ZoomSpeed);
        return s;
    }
    public const int LookMin = 50, LookMax = 300, MouseMin = 20, ZoomMax = 500;

    /// <summary>The speed that belongs to the device: mouse or stick. Always inside its limits.</summary>
    public int SpeedFor(bool pad) { return pad ? LookSpeed : MouseSpeed; }
    public void SetSpeed(bool pad, int v) { v = Math.Max(SpeedMin(pad), Math.Min(LookMax, v)); if (pad) LookSpeed = v; else MouseSpeed = v; }
    public void SetZoomSpeed(int v) { ZoomSpeed = Math.Max(LookMin, Math.Min(ZoomMax, v)); }
    public static int SpeedMin(bool pad) { return pad ? LookMin : MouseMin; }

    /// <summary>For the panel in the game: cheats start with none selected, not with what was ticked in the launcher but switched off.</summary>
    public static void ClearCheats(Settings s) { s.God = s.Ammo = s.Weapons = s.Levels = s.OneHit = s.SuperJump = s.FastRun = s.Freeze = s.BigHeads = s.Fly = s.Shockwave = s.SuperPunch = s.Giants = s.Tiny = s.Moon = false; }

    static int Clamp(int v, string[] list) { return v < 0 || v >= list.Length ? 0 : v; }

    public void Save(string path)
    {
        var sb = new StringBuilder();
        foreach (var f in typeof(Settings).GetFields())
            if (!f.IsStatic) sb.AppendLine(f.Name + "=" + f.GetValue(this));
        File.WriteAllText(path, sb.ToString());
    }

    public Settings Clone() { return (Settings)MemberwiseClone(); }

    static readonly int[][] All = {
        new[]{1280,800}, new[]{1440,900}, new[]{1680,1050}, new[]{1920,1200}, new[]{2560,1600}, new[]{3840,2400},
        new[]{1280,720}, new[]{1600,900}, new[]{1920,1080}, new[]{2560,1440}, new[]{3840,2160},
        new[]{1024,768}, new[]{1280,960}, new[]{1440,1080}, new[]{1600,1200}, new[]{1920,1440}, new[]{2880,2160} };

    /// <summary>Format index: 0 = 16:10, 1 = 16:9, 2 = 4:3.</summary>
    public static int FormatOf(int w, int h)
    {
        double r = (double)w / h;
        return r < 1.45 ? 2 : r < 1.7 ? 0 : 1;
    }

    /// <summary>Resolutions of one format that fit the screen, largest first, at most four.</summary>
    public static List<Size> Resolutions(int format, Size screen)
    {
        var list = new List<Size>();
        foreach (var r in All)
            if (FormatOf(r[0], r[1]) == format && r[0] <= screen.Width && r[1] <= screen.Height) list.Add(new Size(r[0], r[1]));
        list.Sort((a, b) => b.Width.CompareTo(a.Width));
        if (list.Count > 4) list.RemoveRange(4, list.Count - 4);
        return list;
    }
}

/// <summary>Changes the wrapper files for one play session and puts them back afterwards.</summary>
public class GameFiles
{
    public const string Conf = "dgVoodoo.conf", Fov = "AmericanMcGeePresentsBadDayLAFOVFix.ini", Cfg = "CONFIG.DAT";
    static readonly Encoding Raw = Encoding.GetEncoding(28591);     // keeps every byte
    readonly string dir;

    public GameFiles(string dir) { this.dir = dir; }
    public string BackupDir { get { return Path.Combine(dir, "launcher_backup"); } }
    string Marker { get { return Path.Combine(BackupDir, "aktiv.txt"); } }
    string P(string f) { return Path.Combine(dir, f); }
    string B(string f) { return Path.Combine(BackupDir, f); }

    /// <summary>The HD menus of this session. Measured before they replace the originals, because it takes both to tell.</summary>
    public Dictionary<string, int> HdMenus = new Dictionary<string, int>();

    /// <summary>True when a session never got as far as restoring the files.</summary>
    public bool NeedsRestore { get { return File.Exists(Marker); } }

    /// <summary>Width the game itself uses: height stays 768 so that menus keep their size.</summary>
    public static int InnerWidth(Settings s) { return (int)Math.Round(768.0 * s.Width / s.Height / 2) * 2; }

    public void Apply(Settings s) { Apply(s, new PadConfig(PadKind.Keyboard)); }

    public void Apply(Settings s, PadConfig pad)
    {
        if (NeedsRestore) Restore();
        HdMenus = Menus.Widths(dir);
        var hints = Hints.Build(dir, pad);
        Extras.Add(dir, s, hints);
        string conf = File.ReadAllText(P(Conf), Raw), fov = File.ReadAllText(P(Fov), Raw);
        conf = Set(conf, "General", "ScalingMode", s.Stretch ? "stretched" : "stretched_ar");
        conf = Set(conf, "General", "FullScreenMode", s.Windowed ? "false" : "true");
        conf = Set(conf, "General", "CaptureMouse", s.Windowed ? "false" : "true");
        conf = Set(conf, "GeneralExt", "FreeMouse", s.Windowed ? "true" : "false");         // the game does its own mouse in a window
        conf = Set(conf, "GeneralExt", "FullscreenAttributes", "fake");
        conf = Set(conf, "GeneralExt", "DeframerSize", "0");        // otherwise dgVoodoo draws a black frame around the picture
        conf = Set(conf, "GeneralExt", "FPSLimit", Settings.FpsValues[s.Fps]);
        conf = Set(conf, "DirectX", "Resolution", "h:" + s.Width + ", v:" + s.Height);
        conf = Set(conf, "DirectX", "Antialiasing", Settings.AntiAliasValues[s.AntiAlias]);
        conf = Set(conf, "DirectX", "Filtering", Settings.FilterValues[s.Filter]);
        conf = Set(conf, "DirectX", "ForceVerticalSync", s.VSync ? "true" : "false");
        conf = Set(conf, "DirectXExt", "ExtraEnumeratedResolutions", InnerWidth(s) + "x768@60");
        fov = Set(fov, "FOVFix", "Enabled", "true");
        fov = Set(fov, "Settings", "Width", s.Width.ToString());
        fov = Set(fov, "Settings", "Height", s.Height.ToString());
        fov = Set(fov, "Settings", "FOVFactor", Settings.FovValues[s.Fov]);

        // Everything parsed: back up, mark, and only then write.
        Directory.CreateDirectory(BackupDir);
        foreach (string f in new[] { Conf, Fov, Cfg }) if (File.Exists(P(f))) File.Copy(P(f), B(f), true);
        var note = new StringBuilder("The game was started by the launcher. The original files are in this folder.\r\n");
        foreach (string f in hints.Keys) { File.Copy(P(f), B(Flat(f)), true); note.Append("file=" + f + "\r\n"); }
        File.WriteAllText(Marker, note.ToString());
        File.WriteAllText(P(Conf), conf, Raw);
        File.WriteAllText(P(Fov), fov, Raw);
        foreach (var f in hints) File.WriteAllBytes(P(f.Key), f.Value);
    }

    static string Flat(string f) { return f.Replace('\\', '_'); }

    /// <summary>CONFIG.DAT is only a safety copy: the game stores the player's own options there.</summary>
    public void Restore()
    {
        if (!NeedsRestore) return;
        foreach (string f in new[] { Conf, Fov }) File.Copy(B(f), P(f), true);
        foreach (string line in File.ReadAllLines(Marker))
            if (line.StartsWith("file=")) File.Copy(B(Flat(line.Substring(5))), P(line.Substring(5)), true);
        File.Delete(Marker);
    }

    public static string Set(string text, string section, string key, string value)
    {
        var sec = Regex.Match(text, @"(?m)^\[" + Regex.Escape(section) + @"\][^\r\n]*");
        if (!sec.Success) throw new InvalidDataException("Section [" + section + "] is missing.");
        int start = sec.Index + sec.Length;
        var next = new Regex(@"(?m)^\[").Match(text, start);
        int end = next.Success ? next.Index : text.Length;
        var line = new Regex(@"(?m)^(" + Regex.Escape(key) + @"[ \t]*=[ \t]*)[^\r\n]*").Match(text, start, end - start);
        if (!line.Success) throw new InvalidDataException("Entry " + key + " is missing in [" + section + "].");
        return text.Substring(0, line.Index) + line.Groups[1].Value + value + text.Substring(line.Index + line.Length);
    }
}

/// <summary>Starts BadDayLA.exe 1.1.0 and patches it in memory. The file on disk is never changed.</summary>
public class GameProcess
{
    // Addresses in BadDayLA.exe 1.1.0 (no ASLR)
    const int ModeWidth = 0x58C76A, ModeHeight = 0x58C777;                                  // the only display mode it accepts
    static readonly int[] ViewWidth = { 0x754574, 0x7545A8 }, ViewRight = { 0x754588, 0x7545A0 };
    const int CheatFlags = 0x79E758, PlayerIndex = 0x7C7AC0;
    public const int Enabled = 1, God = 2, Ammo = 4, Levels = 16;

    // The 2D routine at 0x55CC60 puts texture coordinates on the outer pixel edges. That is fine at 1:1, but once the picture
    // is scaled up the filter blends in the neighbours from the sprite sheet: thin lines around signs and figures.
    // Each entry: "fild [ebp+x]; mov [ebp+x], reg" is replaced by a call that also moves the edge inwards:
    // half a pixel for the filter, the rest because anti-aliasing samples slightly outside the edge.
    const float EdgeInset = 0.85f; const int InsetValue = 0x70A0C0;
    static readonly int[] EdgeAt = { 0x55CD34, 0x55CD5D, 0x55CD87, 0x55CDB1 };            // left, top, right, bottom
    static readonly byte[][] EdgeCode = {
        new byte[] { 0xDB, 0x45, 0x0C, 0x89, 0x55, 0x0C }, new byte[] { 0xDB, 0x45, 0x08, 0x89, 0x4D, 0x08 },
        new byte[] { 0xDB, 0x45, 0x10, 0x89, 0x45, 0x10 }, new byte[] { 0xDB, 0x45, 0x14, 0x89, 0x55, 0x14 } };
    const int FreeCode = 0x70A080;                                                          // unused end of the code section
    const int CheatText = 0x4E253A;                                                         // "je": skips the cheat list on screen

    /// <summary>"push 5": in a level the game takes the mouse for itself (DirectInput, exclusive). 6 shares it with Windows.</summary>
    public static readonly int[] MouseExclusive = { 0x540DD9, 0x542FD8 };
    const int WindowSwitch = 0x58C95C;                                                      // "je": skips the game's own windowed mode

    /// <summary>
    /// Start of the loop that plays the films before the main menu. [esi] counts them: 1 and 2 logos, 3 publisher, 4 intro.
    /// The replacement does what the game does when none of the films can be played: remember the time, count to 5, leave the loop.
    /// </summary>
    public const int IntroAt = 0x5C3371;
    public static readonly byte[] IntroCode = { 0x8A, 0x06, 0x3C, 0x01, 0x75, 0x29, 0xA1, 0x80, 0x7F, 0x7C, 0x00, 0x85, 0xC0, 0x0F, 0x85, 0xE3 },
        IntroSkip = { 0xA1, 0x30, 0x01, 0x7A, 0x00, 0x89, 0x46, 0x03, 0xC6, 0x06, 0x05, 0xE9, 0xE6, 0x00, 0x00, 0x00 };

    IntPtr handle;
    public int Id;

    public static bool IsRunning { get { return Process.GetProcessesByName("BadDayLA").Length > 0; } }

    const string LayerName = "__COMPAT_LAYER";

    /// <summary>
    /// The compatibility layers for the game's process. HIGHDPIAWARE stops Windows from enlarging a smaller picture when the display scaling is above 100 %.
    /// What is already set for the launcher stays.
    /// </summary>
    public static string Layers(string now, bool highDpi)
    {
        if (!highDpi || (now ?? "").ToUpperInvariant().Contains("HIGHDPIAWARE")) return now;
        return string.IsNullOrEmpty(now) ? "HIGHDPIAWARE" : now + " HIGHDPIAWARE";
    }

    public void Start(string dir, int innerWidth, bool hideCheatText, bool windowed, bool lockMouse, PadConfig pad, int lookSpeed, bool skipIntro, int mouseSpeed, IDictionary<string, int> hdMenus, bool highDpi)
    {
        var si = new STARTUPINFO(); si.cb = Marshal.SizeOf(si);
        PROCESS_INFORMATION pi;
        string layers = Environment.GetEnvironmentVariable(LayerName);
        Environment.SetEnvironmentVariable(LayerName, Layers(layers, highDpi));     // the game inherits it, nothing is written to the registry
        try
        {
            if (!CreateProcess(Path.Combine(dir, "BadDayLA.exe"), null, IntPtr.Zero, IntPtr.Zero, false, 4, IntPtr.Zero, dir, ref si, out pi))
                throw new System.ComponentModel.Win32Exception();
        }
        finally { Environment.SetEnvironmentVariable(LayerName, layers); }
        handle = pi.hProcess; Id = pi.dwProcessId;
        try
        {
            Expect(ModeWidth, 1024); Expect(ModeHeight, 768);
            foreach (int a in ViewWidth) Expect(a, 1024);
            foreach (int a in ViewRight) Expect(a, 1023);
            Write(ModeWidth, innerWidth);
            foreach (int a in ViewWidth) Write(a, innerWidth);
            foreach (int a in ViewRight) Write(a, innerWidth - 1);
            Expect(InsetValue, new byte[4]);
            WriteBytes(InsetValue, BitConverter.GetBytes(EdgeInset));
            for (int i = 0; i < 4; i++) PatchEdge(i);
            AddPad(pad);
            AddQuickLoad();
            Expect(QuickLoad.MouseAt, QuickLoad.MouseConstant); SetMouseSpeed(mouseSpeed); Write(QuickLoad.MouseAt, quick + QuickLoad.MouseSpeed);
            AddMods();
            if (pad.Kind != PadKind.Keyboard) AddPadControls(lookSpeed);
            Expect(Menus.SizeAt, Menus.SizeBytes); Expect(KeysAt, KeysCode); Expect(MouseAt, MouseCode);
            first = (int)VirtualAllocEx(handle, IntPtr.Zero, (IntPtr)FirstItem.Size, 0x3000, 0x40); if (first == 0) throw new System.ComponentModel.Win32Exception();
            WriteBytes(first, FirstItem.Block(first));
            for (int i = 0; i < FirstItem.Pages.Length; i++) { Expect(FirstItem.Pages[i].At, FirstItem.Pages[i].Bytes); WriteBytes(FirstItem.Pages[i].At, FirstItem.Hook(first, i)); }
            Expect(FirstItem.ListAt, FirstItem.ListBytes); WriteBytes(FirstItem.ListAt, FirstItem.Hook(first, FirstItem.Pages.Length));
            foreach (int a in FirstItem.AskX) { Expect(a, FirstItem.AskXBytes); WriteBytes(a, FirstItem.AskHook(first, a)); }
            foreach (int a in FirstItem.AskY) { Expect(a, FirstItem.AskYBytes); WriteBytes(a, FirstItem.AskHook(first, a)); }
            Expect(FirstItem.AskList, FirstItem.AskListBytes); WriteBytes(FirstItem.AskList, FirstItem.AskHook(first, FirstItem.AskList));
            if (pad.Kind != PadKind.Keyboard) Write(first + FirstItem.Quiet, 1);
            if (hdMenus.Count > 0)
            {
                int menus = (int)VirtualAllocEx(handle, IntPtr.Zero, (IntPtr)Menus.Size, 0x3000, 0x40); if (menus == 0) throw new System.ComponentModel.Win32Exception();
                WriteBytes(menus, Menus.Block(menus, hdMenus)); WriteBytes(Menus.SizeAt, Menus.SizeHook(menus));
            }
            if (windowed) { Expect(WindowSwitch, new byte[] { 0x74, 0x05 }); WriteBytes(WindowSwitch, new byte[] { 0x90, 0x90 }); }
            foreach (int a in MouseExclusive)
            {
                Expect(a, new byte[] { 0x6A, 0x05 });
                if (windowed && !lockMouse) WriteBytes(a, new byte[] { 0x6A, 0x06 });
            }
            Expect(IntroAt, IntroCode);
            if (skipIntro) WriteBytes(IntroAt, IntroSkip);
            if (hideCheatText)
            {
                Expect(CheatText, new byte[] { 0x0F, 0x84 });
                WriteBytes(CheatText, new byte[] { 0x90, 0xE9 });       // same target, but always taken
            }
        }
        catch { Kill(); throw; }
        finally { if (handle != IntPtr.Zero) ResumeThread(pi.hThread); CloseHandle(pi.hThread); }
    }

    // ---------- controller ----------
    /// <summary>1: the menus are used with keys, no pointer, a page opens with its first item highlighted. 0: with the mouse, the pointer is drawn (0x543B46).</summary>
    const int KeyMode = 0x793932, KeysAt = 0x5410C0, MouseAt = 0x541100;
    static readonly byte[] KeysCode = { 0xC6, 0x05, 0x32, 0x39, 0x79, 0x00, 0x01 }, MouseCode = { 0xC6, 0x05, 0x32, 0x39, 0x79, 0x00, 0x00 };
    bool pointerHidden; int first;
    /// <summary>With a controller in use the pointer must not appear at all: the game's way back to the mouse then stays with the keys.</summary>
    public void HidePointer(bool on)
    {
        int v;
        if (on != pointerHidden) { WriteBytes(MouseAt + 6, new[] { on ? (byte)1 : MouseCode[6] }); pointerHidden = on; Write(first + FirstItem.ToKeys, on ? 1 : 0); Write(first + FirstItem.Quiet, on ? 1 : 0); if (!on && InMenu) WriteBytes(KeyMode, new byte[] { 0 }); }
        if (on && Read(KeyMode, out v) && (v & 255) != 1) WriteBytes(KeyMode, new byte[] { 1 });
    }

    const int ControlMode = 0x7C7AC4, ActivePad = 0x7A91E6, ActionTable = 0x793B50, ActionCount = 0x793B58, RowSize = 48;
    PadConfig pad; int block;

    /// <summary>The game either gets our controller or none at all, so that a connected one does not interfere with the keyboard.</summary>
    void AddPad(PadConfig p)
    {
        Expect(Bridge.EnumAt, Bridge.EnumCode);
        if (p.Kind != PadKind.Keyboard)
        {
            block = (int)VirtualAllocEx(handle, IntPtr.Zero, (IntPtr)Bridge.Size, 0x3000, 0x40);
            if (block == 0) throw new System.ComponentModel.Win32Exception();
            WriteBytes(block, Bridge.Block(block));
            Expect(Bridge.ButtonAt, Bridge.ButtonCode); WriteBytes(Bridge.ButtonAt, Bridge.ButtonHook(block));
            pad = p;
        }
        WriteBytes(Bridge.EnumAt, Bridge.EnumPatch(block));
    }

    int quick;
    void AddQuickLoad()
    {
        Expect(QuickLoad.HookAt, QuickLoad.HookCode);
        quick = (int)VirtualAllocEx(handle, IntPtr.Zero, (IntPtr)QuickLoad.Size, 0x3000, 0x40);
        if (quick == 0) throw new System.ComponentModel.Win32Exception();
        WriteBytes(quick, QuickLoad.Block(quick));
        Write(quick + QuickLoad.Mode, block == 0 ? 0 : 1);
        WriteBytes(QuickLoad.HookAt, QuickLoad.Hook(quick));
        Expect(QuickLoad.SaveAt, QuickLoad.SaveHookCode);
        WriteBytes(QuickLoad.SaveAt, QuickLoad.SaveHook(quick));
        Expect(QuickLoad.MenuAt, QuickLoad.MenuHookCode);
        WriteBytes(QuickLoad.MenuAt, QuickLoad.MenuHook(quick));
    }

    int mods;
    void AddMods()
    {
        mods = (int)VirtualAllocEx(handle, IntPtr.Zero, (IntPtr)Mods.Size, 0x3000, 0x40);
        if (mods == 0) throw new System.ComponentModel.Win32Exception();
        WriteBytes(mods, Mods.Block(mods));
        Expect(Mods.FrameAt, Mods.FrameBytes); WriteBytes(Mods.FrameAt, Mods.FrameHook(mods));
        Expect(Mods.DamageAt, Mods.DamageBytes); WriteBytes(Mods.DamageAt, Mods.DamageHook(mods));
        Expect(Mods.UpdateAt, Mods.UpdateBytes); WriteBytes(Mods.UpdateAt, Mods.UpdateHook(mods));
        Expect(Mods.CameraAt, Mods.CameraBytes); WriteBytes(Mods.CameraAt, Mods.CameraHook(mods));
        Expect(Mods.SkinAt, Mods.SkinBytes); WriteBytes(Mods.SkinAt, Mods.SkinHook(mods));
        Expect(Mods.CardStart, Mods.CardStartBytes); WriteBytes(Mods.CardStart, Mods.CardStartHook(mods)); Expect(Mods.CardEnd, Mods.CardEndBytes); WriteBytes(Mods.CardEnd, Mods.CardEndHook(mods));
        Expect(Mods.DrawStart, Mods.DrawStartBytes); WriteBytes(Mods.DrawStart, Mods.DrawStartHook(mods)); Expect(Mods.DrawEnd, Mods.DrawEndBytes); WriteBytes(Mods.DrawEnd, Mods.DrawEndHook(mods));
        Expect(Mods.SceneEnd, Mods.SceneEndBytes); WriteBytes(Mods.SceneEnd, Mods.SceneEndHook(mods)); Expect(Mods.ShadowAt, Mods.ShadowBytes); WriteBytes(Mods.ShadowAt, Mods.ShadowHook(mods));
        Expect(Mods.PunchAt, Mods.PunchBytes); WriteBytes(Mods.PunchAt, Mods.PunchHook(mods));
        Expect(Mods.CrossAt, Mods.CrossBytes); WriteBytes(Mods.CrossAt, Mods.CrossHook(mods));
        Expect(Mods.MoveAt, Mods.MoveBytes); WriteBytes(Mods.MoveAt, Mods.MoveHook(mods));
        Expect(Mods.LookAt, Mods.LookBytes); WriteBytes(Mods.LookAt, Mods.LookFree);
        Expect(Mods.BoneAt, Mods.BoneBytes); WriteBytes(Mods.BoneAt, Mods.BoneHook(mods));
        for (int i = 0; i < Mods.DisplayAt.Length; i++) Expect(Mods.DisplayAt[i], Mods.DisplayBytes[i]);
    }

    /// <summary>Address of the switches, for tests.</summary>
    public int ModsAt { get { return mods; } }

    const int AutoAim = 0x7AFEC4, UnitTable = 0x793DD0, UnitSize = 149, NormalRun = 250;
    static readonly int[] RunSpeeds = { 0x28, 0x30, 0x34, 0x38 };               // ahead, left, right, back
    float runFactor = 1; bool? aim;

    /// <summary>
    /// Brings the game in line with the settings. Repeated, because the game reads its tables again with every level.
    /// The game's own options menu may still change the aim assist, so that is only written when the setting changes.
    /// </summary>
    public void ApplyMods(Settings s)
    {
        if (mods == 0) return;
        bool c = s.Cheats; int v;
        SetInt(mods + Mods.OneHit, c && s.OneHit ? 1 : 0);
        SetInt(mods + Mods.Freeze, c && s.Freeze ? 1 : 0);
        SetInt(mods + Mods.Jump, BitConverter.ToInt32(BitConverter.GetBytes(c && s.SuperJump ? 1.8f : 1f), 0));
        SetInt(mods + Mods.Head, Bits(c && s.BigHeads ? 1.9f : 1f));
        SetInt(mods + Mods.SuperPunch, c && s.SuperPunch ? 1 : 0);
        SetInt(mods + Mods.Others, Bits(!c ? 1f : s.Giants ? 1.7f : s.Tiny ? .5f : 1f));
        SetInt(mods + Mods.Zombie, Extras.IsZombie(s) ? 1 : 0);
        string look = s.Cross + s.CrossColor; if (look != cross) { SetCrosshair(s); cross = look; }
        if (boneNames.Count == 0) ReadBoneNames();
        foreach (var name in boneNames) if (name.Value == "bip01") SetInt(mods + Mods.RootName, name.Key);
        SetGravity(c && s.Moon ? .3f : 1f);
        float run = (c && s.FastRun ? 2 : 1) * (Extras.IsZombie(s) ? .6f : 1f);
        int table, list, stride, player, unit;
        if (!Read(UnitTable, out table) || table == 0 || !Read(Mods.Player, out player) || player < 1 || !Read(Mods.List, out list) || !Read(Mods.Stride, out stride)
            || !Read(list + (player - 1) * stride, out unit) || unit == 0 || !Read(unit + 0x30, out v)) return;
        int row = table + ((v & 0xFFFF) - 1) * UnitSize;
        // only values that are the normal speed or our own, whatever else is there stays as it is
        foreach (int o in RunSpeeds)
            if (Read(row + o, out v) && (v == Bits(NormalRun) || v == Bits(NormalRun * runFactor))) SetInt(row + o, Bits(NormalRun * run));
        runFactor = run;
        // in a level the game has read its own options, so ours counts from here on
        if (aim != s.AimAssist) { AimAssist = s.AimAssist; aim = s.AimAssist; }
    }

    string cross;
    /// <summary>The game keeps red where Windows has blue.</summary>
    static int Swapped(int c) { return c & unchecked((int)0xFF00FF00) | (c & 255) << 16 | c >> 16 & 255; }
    int[][] crossParts = new int[0][]; int crossOpen, crossReach;
    void SetCrosshair(Settings s) { crossParts = Settings.Crosshair(s.Cross, s.CrossTint); crossReach = 10 + 4 * s.Cross; crossOpen = 0; WriteCrosshair(); }
    /// <summary>share: 0 as chosen, 1 wide open.</summary>
    void OpenCrosshair(double share) { int o = (int)Math.Round(share * crossReach); if (o == crossOpen || crossParts.Length == 0) return; crossOpen = o; WriteCrosshair(); }
    void WriteCrosshair()
    {
        var list = Settings.Opened(crossParts, crossOpen); var b = new byte[4 + 20 * list.Length]; BitConverter.GetBytes(list.Length).CopyTo(b, 0);
        for (int i = 0; i < list.Length; i++) for (int k = 0; k < 5; k++) BitConverter.GetBytes(k == 4 ? Swapped(list[i][k]) : list[i][k]).CopyTo(b, 4 + 20 * i + 4 * k);
        WriteBytes(mods + Mods.CrossTable, b);
    }

    int world; float gravity;
    /// <summary>The world of the physics (ODE) of a level. Its gravity goes for everyone and everything.</summary>
    void SetGravity(float share)
    {
        int unit = PlayerUnit, scene, physics, at, v;
        if (unit == 0 || !Read(unit + 0x190, out scene) || scene == 0 || !Read(scene + 0x8E, out physics) || physics == 0 || !Read(physics, out at) || at == 0 || !Read(at + 0x18, out v)) return;
        float now = BitConverter.ToSingle(BitConverter.GetBytes(v), 0);
        if (at != world) { if (!(now < -1 && now > -100000)) return; world = at; gravity = now; }
        SetInt(at + 0x18, Bits(gravity * share)); SetInt(physics + 0xF5, Bits(gravity * share));
    }

    /// <summary>The hard landing in hero mode: enemies around the player are knocked out and fly away, everyone else only jumps with fright.</summary>
    public void KnockOver(float radius)
    {
        int me = PlayerUnit, list, stride, count, unit, v; if (me == 0 || !Read(Mods.List, out list) || !Read(Mods.Stride, out stride) || !Read(Mods.Count, out count)) return;
        var at = Floats(me + 0x10, 3); int clock; if (at == null || !Read(Mods.Clock, out clock)) return;
        for (int i = 0, n = 0; i < count && n < Mods.ThrownCount; i++)
        {
            if (!Read(list + i * stride, out unit) || unit == 0 || unit == me || !Read(unit + 0x78, out v) || (short)v <= 0) continue;
            var p = Floats(unit + 0x10, 3); if (p == null) continue;
            double dx = p[0] - at[0], dy = p[1] - at[1];
            double far = Math.Max(1, Math.Sqrt(dx * dx + dy * dy)); if (far > radius || Math.Abs(p[2] - at[2]) > 150) continue;
            bool enemy = IsEnemy(unit); int slot = mods + Mods.Thrown + Mods.ThrownSize * n++; double power = 1 - .5 * far / radius, speed = power * (enemy ? 800 : 240), up = power * (enemy ? 520 : 140);
            SetInt(slot + 4, clock + (enemy ? 230 : 120)); SetInt(slot + 8, Bits((float)(dx / far * speed))); SetInt(slot + 12, Bits((float)(dy / far * speed))); SetInt(slot + 16, Bits((float)up)); SetInt(slot + 20, enemy ? 1 : 0);
            SetInt(slot, unit);                                                 // last: with this the game's thread begins
        }
    }

    /// <summary>The same rule as in Mods.DamagePart: infected or of a hostile kind.</summary>
    bool IsEnemy(int unit)
    {
        int virus, most, kind, kinds, row;
        return Read(unit + 0x302, out virus) && Read(unit + 0x306, out most) && Read(unit + 0x30, out kind) && (short)kind > 0 && Read(Mods.Kinds, out kinds)
            && Read(kinds + ((short)kind - 1) * Mods.KindSize + 1, out row) && Mods.IsEnemy(virus, most, row);
    }

    // ---------- aim assist for controllers ----------
    const int CameraList = 0x793D28 + 4, CameraIndex = 0x793D28 + 0x2C, CameraSize = 720, CameraTilt = 0x3C, UnitTurn = 0x20, Zoomed = 0x793D54;
    readonly List<int> foes = new List<int>(); long foesDue, sightDue; int seen, asked; bool clear;
    /// <summary>Draws the crosshair to an enemy near it. Call this often, dt: seconds, wanted: the player is aiming, push: how far the stick for looking is pushed (0 to 1). Returns what is left of the turning speed.</summary>
    public double AimAt(double dt, long now, bool wanted, double push)
    {
        int me = PlayerUnit, held, v, zoom, list, at; if (me == 0 || !wanted || !Read(me + 0x80, out held) || !Read(Mods.Scene, out v) || v != 0) return 1;
        held &= 0xFFFF; if (held == 0 || held == Eyes.TireIron || held == Eyes.Bandage) return 1;
        if (now > foesDue) { foesDue = now + 250; FindFoes(me); }
        var cam = Camera; if (cam == null || !Read(Zoomed, out zoom)) return 1;
        double best = 0, yaw = 0, pitch = 0; int unit = 0;
        foreach (int u in foes)
        {
            double y, p; var feet = Floats(u + 0x10, 3); if (feet == null) continue; double near = Aim.Near(cam, feet, zoom == 1, out y, out p);
            if (near > best && Read(u + 0x78, out v) && (short)v > 0) { best = near; yaw = y; pitch = p; unit = u; }
        }
        // the game itself tells whether there is a wall in between, a few times per second
        if (Read(mods + Mods.Sight, out v) && v == 2) { seen = asked; clear = !Blocked(); SetInt(mods + Mods.Sight, 0); v = 0; }
        if (unit != 0 && v == 0 && now > sightDue)
        {
            sightDue = now + 80; asked = unit; var to = Floats(unit + 0x10, 3); if (to == null) return 1; to[2] += 50;
            for (int i = 0; i < 3; i++) { Write(mods + Mods.SightRay + 4 * i, Bits(cam[i])); Write(mods + Mods.SightRay + 12 + 4 * i, Bits(to[i])); }
            Write(mods + Mods.Sight, 1);
        }
        if (unit == 0 || seen != unit || !clear) return 1;
        double loose = 1 - .75 * Math.Min(1, push);                              // who turns away on purpose gets away
        float[] turn = Floats(me + UnitTurn, 1), tilt; if (turn == null) return 1;
        double step = Aim.Step(yaw, best, dt * loose); if (Math.Abs(step) > 1e-5) SetInt(me + UnitTurn, Bits((float)((turn[0] + step * 180 / Math.PI + 360) % 360)));
        if (Read(CameraList, out list) && list != 0 && Read(CameraIndex, out at) && at >= 0 && at < 8 && (tilt = Floats(list + at * CameraSize + CameraTilt, 1)) != null && Math.Abs(tilt[0]) < 1.6)
        { step = Aim.Step(pitch, best, dt * loose); if (Math.Abs(step) > 1e-5) SetInt(list + at * CameraSize + CameraTilt, Bits((float)(tilt[0] + step))); }
        return Aim.Slow(best);
    }

    /// <summary>Does the line of sight go through something that stands there for good? People, things that can be pushed and the invisible zones of the levels do not count.</summary>
    bool Blocked()
    {
        const int Kind = 0x3E, Flags = 0x25B; int n, thing, v;
        if (!Read(mods + Mods.SightHits, out n)) return true;
        for (int i = 0; i < Math.Min(n, Mods.SightMax); i++)
            if (Read(mods + Mods.SightHits + 4 + 8 * i, out thing) && thing != 0 && Read(thing + Kind, out v) && (v & 255) == 0 && Read(thing + Flags, out v) && (v & 2) == 0) return true;
        return false;
    }

    void FindFoes(int me)
    {
        int list, stride, count, unit, v; foes.Clear(); var at = Floats(me + 0x10, 3); if (at == null || !Read(Mods.List, out list) || !Read(Mods.Stride, out stride) || !Read(Mods.Count, out count)) return;
        for (int i = 0; i < Math.Min(count, 2000); i++)
        {
            if (!Read(list + i * stride, out unit) || unit == 0 || unit == me || !Read(unit + 0x78, out v) || (short)v <= 0) continue;
            var p = Floats(unit + 0x10, 3); if (p != null && Math.Abs(p[0] - at[0]) < Aim.Reach && Math.Abs(p[1] - at[1]) < Aim.Reach && IsEnemy(unit)) foes.Add(unit);
        }
    }

    /// <summary>The turning speed of the sticks, less of it near an enemy.</summary>
    public void SetLookSpeed(int percent, double share)
    {
        double speed = percent * share * ZoomShare; if (Math.Abs(speed - looking) < 1.5 && (share < 1 || speed == looking)) return; looking = speed; SetLookSpeed((int)Math.Round(speed));
    }
    /// <summary>The same for the mouse. Call it regularly, the player may zoom in at any time.</summary>
    public void SetMouseLook(int percent) { double speed = percent * ZoomShare; if (speed == mousing) return; mousing = speed; SetMouseSpeed((int)Math.Round(speed)); }
    double looking = -1, mousing = -1;
    /// <summary>Speed of looking around through a telescopic sight, percent of the usual. The game slows it down there, this comes on top.</summary>
    public int ZoomSpeed = 100;
    double ZoomShare { get { int zoom; return ZoomSpeed != 100 && Read(Zoomed, out zoom) && zoom == 1 ? ZoomFactor(ZoomSpeed) : 1; } }
    /// <summary>The game slows down eleven times and more, so plain percents could not be felt. Every step above 100 counts four times: 130 % is 2.2 times as fast, 200 % 5 times.</summary>
    public static double ZoomFactor(int percent) { return percent <= 100 ? percent / 100.0 : 1 + 4 * (percent - 100) / 100.0; }

    float[] Floats(int address, int count)
    {
        var b = new byte[count * 4]; var f = new float[count]; IntPtr n;
        if (!ReadProcessMemory(handle, (IntPtr)address, b, b.Length, out n) || (int)n != b.Length) return null;
        Buffer.BlockCopy(b, 0, f, 0, b.Length); return f;
    }

    // ---------- swimming ----------
    const int Waters = 0x7AA498;                                                // list of the water surfaces of a level: count at +12, size of an entry at +16, list at +28
    /// <summary>Height of the water above or below the player, NaN without any.</summary>
    public float WaterAt(float x, float y)
    {
        int count, size, list, water;
        if (!Read(Waters + 12, out count) || !Read(Waters + 16, out size) || !Read(Waters + 28, out list) || size < 4 || size > 64) return float.NaN;
        for (int i = 0; i < Math.Min(count, 100); i++)
        {
            if (!Read(list + i * size, out water) || water == 0) continue;
            var w = Floats(water + 4, 6);                                       // the two corners
            if (w != null && x >= w[0] && y >= w[1] && x <= w[3] && y <= w[4]) return w[5];
        }
        return float.NaN;
    }

    public float[] PlayerPlace { get { int unit = PlayerUnit; return unit == 0 ? null : Floats(unit + 0x10, 3); } }

    /// <summary>The two movements between a jump and the landing.</summary>
    public bool PlayerFalls { get { int v; return PlayerUnit != 0 && Read(PlayerUnit + 0x7C, out v) && ((v & 0xFFFF) == 5 || (v & 0xFFFF) == 6); } }

    bool swimPose;
    /// <summary>velocity null: the game moves the player again. pose: instead of the animation of the game.</summary>
    public void SetSwimming(double[] velocity, bool active, bool moving, Dictionary<string, double[]> pose = null)
    {
        if (pose != null)
        {
            if (boneNames.Count == 0) ReadBoneNames();
            WriteBytes(mods + Mods.Poses, PoseTable(pose)); SetInt(mods + Mods.HipShare, Bits(1f)); SetInt(mods + Mods.HipHeight, 0);
        }
        if (pose != null || swimPose) SetInt(mods + Mods.Fly, pose != null ? 1 : 0); swimPose = pose != null;
        if (velocity != null) for (int i = 0; i < 3; i++) SetInt(mods + Mods.FlySpeed + 4 * i, Bits((float)velocity[i]));
        SetInt(mods + Mods.Swim, active ? moving ? Mods.SwimAhead : Mods.SwimIdle : 0);
        SetInt(mods + Mods.Push, velocity != null ? 1 : 0);
    }

    /// <summary>First person view only while the player is in control: no menu, no cutscene.</summary>
    public void SetFirstPerson(bool on)
    {
        SetInt(mods + Mods.FirstPerson, on && PlayerUnit != 0 && !InMainMenu ? 1 : 0); LookDown(on);
    }

    /// <summary>How far down the player may look, degrees. The game stops at 50, from there nobody sees his own legs: the hips are in the way. Only its own value or ours is replaced.</summary>
    const int DownLimit = 0x78B2F4; public const float Down = 50, DownToFeet = 80;
    void LookDown(bool on)
    {
        var now = Floats(DownLimit, 1); float want = on ? DownToFeet : Down; if (now != null && now[0] != want && (now[0] == Down || now[0] == DownToFeet)) SetFloat(DownLimit, want);
    }

    readonly Eyes eyes = new Eyes(); float[] eyesAt; double eyesPace; string[] bodyNames = new string[0]; double[][] bodyOffsets; int bodyOf, bodyDue;
    const int Talking = 74; int lastBegun, eyesClock, eyesTurn;
    /// <summary>What the player is busy with (+0x86): an attack, or one with one hand in the air. A hit and a change of the weapon have other numbers. The time at +0xD8 is the beginning of each attack, the one at +0x1E0 runs on while the key is held.</summary>
    const int Attacking = 58, AttackInAir = 55;
    static bool Attacks(int busy) { return (short)busy == Attacking || (short)busy == AttackInAir; }
    /// <summary>Jumping or falling, for as long as the game sees it that way.</summary>
    bool OffGround(int unit) { int v; return Read(unit + Mods.PostureAt, out v) && (v & 255) == 1; }
    /// <summary>First person view: arms and what is left of the body. Call this often.</summary>
    public void UpdateEyes(bool posing)
    {
        // one step for each picture of the game, as long as the picture took
        int now = GameClock, passed = now - eyesClock; if (passed == 0) return; eyesClock = now; if (passed < 0 || passed > 100) passed = 16; double dt = passed / 1000.0;
        int unit = PlayerUnit, model, v, bones, move, held; IntPtr n;
        if (unit == 0 || dt <= 0 || !Read(unit + 0x178, out model) || model == 0 || !Read(unit + 0x7C, out move) || !Read(unit + 0x80, out held)) return;
        var at = PlayerPlace; if (at == null) return;
        if (eyesAt != null) { double x = at[0] - eyesAt[0], y = at[1] - eyesAt[1], pace = Math.Sqrt(x * x + y * y) / dt; if (pace < 2000) eyesPace += (pace - eyesPace) * (1 - Math.Exp(-7 * dt)); }
        eyesAt = at;
        if (--bodyDue <= 0)
        {
            bodyDue = 30; int body = 0, count = 0;
            foreach (int o in Mods.SkeletonAt) if (body == 0 && Read(model + o, out v) && v != 0 && Read(v + 6, out count) && (count & 255) > 16 && (count & 255) <= Mods.MaxBones) body = v;
            if (body == 0 || !Read(body, out bones)) { SetInt(mods + Mods.BodySkeleton, 0); bodyOf = 0; return; }
            if (body != bodyOf) { WriteBytes(mods + Mods.Names, new byte[Mods.MaxBones]); WriteBytes(mods + Mods.EyeTable, new byte[Mods.MaxBones * Mods.EyeEntry]); SetInt(mods + Mods.BodySkeleton, body); DropEyes(); bodyOf = body; bodyNames = new string[0]; return; }
            if (boneNames.Count == 0 || bodyNames.Length == 0) ReadBoneNames();
            var id = new byte[count & 255]; if (!ReadProcessMemory(handle, (IntPtr)(mods + Mods.Names), id, id.Length, out n)) return;
            var names = new string[id.Length]; bodyOffsets = new double[id.Length][];
            for (int i = 0; i < id.Length; i++) { names[i] = boneNames.ContainsKey(id[i]) ? boneNames[id[i]] : ""; var f = Floats(bones + i * 0xA0 + 0x30, 3) ?? new float[3]; bodyOffsets[i] = new double[] { f[0], f[1], f[2] }; }
            bodyNames = names;
        }
        if (bodyNames.Length == 0) return;
        move &= 0xFFFF; held = (short)held; eyes.Update(posing || OffGround(unit) ? 0 : eyesPace, held != 0, dt);     // no steps in the air
        int busy, begun, variant; Read(unit + 0x86, out busy); Read(unit + 0xD8, out begun); Read(unit + 0x82, out variant); bool attacks = Attacks(busy); eyes.Quick = (short)busy == AttackInAir;
        eyes.Attack(held, attacks, attacks && begun != lastBegun && lastBegun != 0, dt, (short)variant); lastBegun = begun; OpenCrosshair(eyes.Spread);
        // the arms of the game only where it moves them for a reason of its own: flying with empty hands, swimming, talking, the zombie's attacks. A hit takes them out of the picture.
        bool carry = move == Talking || posing && held == 0 && !eyes.Striking || move == 0 || move == 0x1B || move == 0x1C || move >= 0x37 && move <= 0x3A;
        carry = eyes.Blend(carry, dt);
        // looking down the camera leans ahead of the head (9 is straight ahead), the arms go with it
        var off = Floats(mods + Mods.Off, 2); var side = Floats(mods + Mods.View + 24, 2); double back = off == null || side == null ? 0 : Math.Max(-45, Math.Min(12, off[0] * side[1] - off[1] * side[0] - 9));
        int zoom; var tilt = Floats(mods + Mods.View + 20, 1); eyes.Look(tilt == null ? 0 : Math.Asin(Math.Max(-1, Math.Min(1, -tilt[0]))) * 180 / Math.PI, Read(Zoomed, out zoom) && zoom == 1, dt);
        SetFloat(mods + Mods.Above, eyes.Above); SetFloat(mods + Mods.Back, eyes.Back);
        var table = eyes.Table(bodyNames, bodyOffsets, carry); var b = new byte[20 + Mods.MaxBones * Mods.EyeEntry];
        for (int i = 0; i < 3; i++) BitConverter.GetBytes((float)(posing ? 0 : Eyes.Fists[i] + (i == 1 ? back : 0))).CopyTo(b, 4 + 4 * i); BitConverter.GetBytes(carry && !eyes.Bodily ? 1 : 0).CopyTo(b, 16);
        for (int i = 0; i < table.Length; i++)
        {
            int o = 20 + i * Mods.EyeEntry; b[o] = (byte)table[i].Kind; if (table[i].Kind == Eyes.Camera) BitConverter.GetBytes((float)table[i].Weight).CopyTo(b, o + 4); else BitConverter.GetBytes(table[i].At).CopyTo(b, o + 4);
            for (int k = 0; k < 12; k++) BitConverter.GetBytes((float)table[i].Place[k]).CopyTo(b, o + 8 + 4 * k);
        }
        int slot = mods + Mods.EyeSlots + (eyesTurn ^= 1) * Mods.EyeSlot; SetInt(slot, 0); WriteBytes(slot, b); SetInt(slot, now);      // the clock last: only then it counts
    }
    /// <summary>What was made for other bones or another view must not come up again.</summary>
    void DropEyes() { for (int i = 0; i < 2; i++) SetInt(mods + Mods.EyeSlots + i * Mods.EyeSlot, 0); }

    /// <summary>The view is the usual one again. Nothing of ours may stay with the arms.</summary>
    public void CloseEyes()
    {
        LookDown(false); DropEyes(); SetInt(mods + Mods.FirstPerson, 0); SetInt(mods + Mods.Carry, 0); SetInt(mods + Mods.BodySkeleton, 0); bodyOf = 0; bodyDue = 0; eyesAt = null; OpenCrosshair(0);
        for (int i = 0; i < 3; i++) SetInt(mods + Mods.Shift + 4 * i, 0);
    }

    public bool InScene { get { int v; return Read(Mods.Scene, out v) && v != 0; } }

    /// <summary>The name of the level, "menu" for the main menu.</summary>
    public bool InMainMenu { get { int v; return Read(0x7A8021, out v) && v == 0x756E656D; } }
    /// <summary>The page with the logo: no load game, options or credits on top.</summary>
    public bool OnFirstPage { get { int v; return InMainMenu && Read(0x7A979F, out v) && (v & 255) == 0; } }
    public int InnerWidth { get { int v; return Read(ModeWidth, out v) ? v : 1024; } }

    // ---------- fly mode ----------
    const int BoneNames = 0x7AB7D8;
    readonly Dictionary<int, string> boneNames = new Dictionary<int, string>(); int flyer;

    int PlayerUnit
    {
        get
        {
            int player, list, stride, unit;
            return Read(Mods.Player, out player) && player > 0 && Read(Mods.List, out list) && Read(Mods.Stride, out stride) && Read(list + (player - 1) * stride, out unit) ? unit : 0;
        }
    }

    /// <summary>Key of an action in the keyboard layout of the player, as a scan code. Mouse buttons are 0.</summary>
    public int KeyOf(int row)
    {
        int table, key;
        return Read(ActionTable, out table) && table != 0 && Read(table + (row - 1) * RowSize + 0x2C, out key) && key > 0 && key < 256 ? key : 0;
    }

    public bool UsesKey(int scanCode)
    {
        for (int row = 1; row <= GameAction.GameRows; row++) if (KeyOf(row) == scanCode) return true;
        return false;
    }

    /// <summary>Height of the player, NaN without one or when it is no longer the one who took off.</summary>
    public float PlayerHeight(bool flying)
    {
        int unit = PlayerUnit, z;
        if (unit == 0 || flying && unit != flyer || !Read(unit + 0x18, out z)) return float.NaN;
        flyer = unit;
        return BitConverter.ToSingle(BitConverter.GetBytes(z), 0);
    }

    /// <summary>The clock of the game in milliseconds. It stands still with the game.</summary>
    public int GameClock { get { int v; return Read(Mods.Clock, out v) ? v : 0; } }

    /// <summary>What the player does with his hands: an attack, and is it a weapon for both hands?</summary>
    public void Hands(out bool attacks, out bool heavy)
    {
        int unit = PlayerUnit, busy, held; attacks = unit != 0 && Read(unit + 0x86, out busy) && Attacks(busy); heavy = unit != 0 && Read(unit + 0x80, out held) && Array.IndexOf(Heavy, (short)held) >= 0;
    }
    /// <summary>How the game has turned these bones of the player against their parents. null if one of them is missing.</summary>
    public Dictionary<string, double[]> Turns(string[] names)
    {
        var turns = new Dictionary<string, double[]>(); int at;
        foreach (var bone in boneNames)
        {
            if (bone.Key >= Mods.PoseCount || Array.IndexOf(names, bone.Value) < 0 || !Read(mods + Mods.PoseBones + 4 * bone.Key, out at) || at == 0) continue;
            var m = Floats(at, 11); if (m == null) return null; turns[bone.Value] = new double[] { m[0], m[1], m[2], m[4], m[5], m[6], m[8], m[9], m[10] };
        }
        return turns.Count > 0 && Attacks(BusyWith) ? turns : null;            // it may have ended meanwhile
    }
    int BusyWith { get { int unit = PlayerUnit, busy; return unit != 0 && Read(unit + 0x86, out busy) ? busy : -1; } }
    static readonly short[] Heavy = { 6, 8, 9, 13, 14 };

    bool clipper; double gripShare; long gripLast;
    /// <summary>On the ground the flamethrower is held lower than the game does it, or the flame goes up. free: nobody flies, swims or looks through his own eyes.</summary>
    public void SetGrip(bool free, long now)
    {
        double dt = Math.Min(.1, (now - gripLast) / 1000.0); gripLast = now; int unit = PlayerUnit, held; bool on = free && unit != 0 && Attacks(BusyWith) && Read(unit + 0x80, out held) && (short)held == Eyes.Sprayer;
        if (!on && gripShare == 0) return;
        double before = gripShare; gripShare = !free ? 0 : Math.Max(0, Math.Min(1, gripShare + (on ? dt : -dt) / .15));
        if (gripShare == before && gripShare == 1) return;
        if (gripShare == 0) { SetInt(mods + Mods.Grip, 0); return; }
        if (boneNames.Count == 0 || before == 0) ReadBoneNames();
        var hand = new double[10]; Array.Copy(Flight.Level, hand, 9); hand[9] = gripShare;
        WriteBytes(mods + Mods.Poses, PoseTable(new Dictionary<string, double[]> { { Flight.Can, hand } })); SetInt(mods + Mods.HipShare, Bits(1f)); SetInt(mods + Mods.HipHeight, 0); SetInt(mods + Mods.Grip, 1);
    }
    /// <summary>What the player holds.</summary>
    public int Holding { get { int unit = PlayerUnit, held; return unit != 0 && Read(unit + 0x80, out held) ? (short)held : 0; } }

    public void SetFlight(Flight f)
    {
        bool up = f != null && f.Active; if (up != clipper) { clipper = up; var was = up ? Mods.ClipperBytes : Mods.ClipperFree; var b = new byte[6]; IntPtr n; if (ReadProcessMemory(handle, (IntPtr)Mods.ClipperAt, b, 6, out n) && b[0] == was[0] && b[1] == was[1]) WriteBytes(Mods.ClipperAt, up ? Mods.ClipperFree : Mods.ClipperBytes); }
        if (f == null || !f.Posing) { SetInt(mods + Mods.Fly, 0); return; }
        if (PlayerUnit == 0) return;
        if (f.Fresh) ReadBoneNames();
        WriteBytes(mods + Mods.Poses, PoseTable(f.Bones())); double knee = f.Knee; 
        // in the air the hips keep their height, the jump that the game plays would make them bob
        SetInt(mods + Mods.HipShare, Bits((float)(f.Kneeling ? 1 - knee : 0))); SetInt(mods + Mods.HipHeight, Bits((float)(f.Kneeling ? Flight.KneeHeight * knee : Flight.HoverHeight)));
        for (int i = 0; i < 3; i++) SetInt(mods + Mods.FlySpeed + 4 * i, Bits((float)f.Velocity[i]));
        SetInt(mods + Mods.Fly, f.Active ? Mods.Airborne : 1);
    }
    byte[] PoseTable(Dictionary<string, double[]> pose)
    {
        var b = new byte[Mods.PoseCount * Mods.PoseSize];
        foreach (var name in boneNames)
        {
            double[] r;
            if (!pose.TryGetValue(name.Value, out r)) continue;
            int at = name.Key * Mods.PoseSize; BitConverter.GetBytes((float)(r.Length > 9 ? r[9] : 1)).CopyTo(b, at);
            for (int i = 0; i < 9; i++) BitConverter.GetBytes((float)r[i]).CopyTo(b, at + 4 + i * 4);
        }
        return b;
    }

    readonly Dictionary<int, long> hurled = new Dictionary<int, long>(); bool limp;
    const int LimpTime = 1500;
    /// <summary>Arms and legs of the dead flap about while they fly. Call this often, now: milliseconds.</summary>
    public void UpdateHurled(long now)
    {
        var t = new byte[Mods.ThrownCount * Mods.ThrownSize]; IntPtr n; int model, v; long last = -LimpTime;
        if (!ReadProcessMemory(handle, (IntPtr)(mods + Mods.Thrown), t, t.Length, out n)) return;
        for (int i = 0; i < Mods.ThrownCount; i++)
        {
            int unit = BitConverter.ToInt32(t, i * Mods.ThrownSize);
            if (unit != 0 && !hurled.ContainsKey(unit) && Read(unit + 0x78, out v) && (short)v <= 0) hurled[unit] = now;
        }
        foreach (int unit in new List<int>(hurled.Keys)) if (now - hurled[unit] > LimpTime) hurled.Remove(unit);
        if (hurled.Count == 0 && !limp) return;
        var list = new byte[Mods.LimpCount * 4]; int k = 0;
        foreach (var h in hurled)
        {
            last = Math.Max(last, h.Value);
            if (Read(h.Key + 0x178, out model) && model != 0) foreach (int at in Mods.SkeletonAt) if (k < Mods.LimpCount && Read(model + at, out v) && v != 0) BitConverter.GetBytes(v).CopyTo(list, 4 * k++);
        }
        if (k > 0) { if (boneNames.Count == 0) ReadBoneNames(); WriteBytes(mods + Mods.Limbs, PoseTable(Flight.Limp((now - last) / 1000.0))); }
        WriteBytes(mods + Mods.Limp, list); limp = k > 0;
    }

    /// <summary>The game numbers bone names in the order in which it meets them: count at +12, size of an entry at +16, list at +28.</summary>
    void ReadBoneNames()
    {
        int count, size, list; IntPtr n;
        if (!Read(BoneNames + 12, out count) || !Read(BoneNames + 16, out size) || !Read(BoneNames + 28, out list) || size != 56 || count < 1) return;
        var b = new byte[Math.Min(count, Mods.PoseCount - 1) * size];
        if (!ReadProcessMemory(handle, (IntPtr)list, b, b.Length, out n)) return;
        for (int i = 0; i < b.Length / size; i++) boneNames[i + 1] = Encoding.ASCII.GetString(b, i * size + 4, 50).Split('\0')[0].ToLowerInvariant();
    }

    // ---------- pause and photo mode ----------
    const int Running = 0x7A0159, TimeFactor = 0x7A0160, CameraObject = 0x793D34, CameraNow = 0x7C;

    /// <summary>Stops the clock of the game the way its own menu does. False if there is nothing to pause or it is paused already.</summary>
    /// <summary>The main menu or the menu of the game is up. Not while loading or during a film.</summary>
    public bool MenuOpen { get { int v; return Drawing && !(Read(Film, out v) && v != 0) && (InMainMenu || Read(GameMenu, out v) && (v & 255) != 0); } }

    public bool Pause(bool on)
    {
        int run, factor;
        if (!Read(Running, out run) || !Read(TimeFactor, out factor)) return false;
        if (on && (InMenu || Player <= 0 || (run & 255) != 1 || factor != Bits(1))) return false;
        WriteBytes(Running, new[] { (byte)(on ? 0 : 1) });
        Write(TimeFactor, on ? 0 : Bits(1));
        return true;
    }

    /// <summary>Position, heading, pitch and roll of the camera, or null.</summary>
    public float[] Camera
    {
        get
        {
            int at; var b = new byte[24]; var c = new float[6]; IntPtr n;
            if (!Read(CameraObject, out at) || at == 0 || !ReadProcessMemory(handle, (IntPtr)(at + CameraNow), b, 24, out n) || (int)n != 24) return null;
            Buffer.BlockCopy(b, 0, c, 0, 24);
            return Array.Exists(c, f => float.IsNaN(f) || float.IsInfinity(f)) ? null : c;
        }
    }

    /// <summary>Own camera from now on, null: the game's again.</summary>
    public void SetPhoto(float[] camera)
    {
        if (camera != null) { var b = new byte[24]; IntPtr n; Buffer.BlockCopy(camera, 0, b, 0, 24); WriteProcessMemory(handle, (IntPtr)(mods + Mods.Camera), b, 24, out n); }
        SetInt(mods + Mods.Photo, camera == null ? 0 : 1);
    }

    public void ShowDisplays(bool on) { for (int i = 0; i < Mods.DisplayAt.Length; i++) WriteBytes(Mods.DisplayAt[i], on ? Mods.DisplayBytes[i] : Mods.DisplayOff[i]); }

    /// <summary>Turning speed with the stick, percent.</summary>
    public void SetLookSpeed(int percent) { if (quick != 0) WriteBytes(quick + QuickLoad.LookSpeed, QuickLoad.LookValue(percent)); }

    public void SetMouseSpeed(int percent) { if (quick != 0) WriteBytes(quick + QuickLoad.MouseSpeed, QuickLoad.MouseValue(percent)); }

    /// <summary>
    /// Ends a cutscene that the game is playing. The game does the same for Escape (0x434AB4), and like there some scenes cannot be skipped.
    /// </summary>
    public void SkipScene()
    {
        const int Scene = 0x7B05A0; int playing, locked;
        if (Read(Scene + 0x1C, out playing) && playing != 0 && Read(Scene + 0x54, out locked) && locked == 0) Write(Scene + 0x24, 1);
    }

    /// <summary>Invincibility and ammunition on or off, the rest of the game's own cheats stays.</summary>
    public void SetFlags(int want) { int v; if (Read(CheatFlags, out v)) { int n = v & ~(God | Ammo) | want; if (n != v) Write(CheatFlags, n); } }

    static int Bits(float f) { return BitConverter.ToInt32(BitConverter.GetBytes(f), 0); }
    void SetFloat(int address, double value) { SetInt(address, BitConverter.ToInt32(BitConverter.GetBytes((float)value), 0)); }
    void SetInt(int address, int value) { int v; if (Read(address, out v) && v != value) Write(address, value); }

    public bool AimAssist
    {
        get { int v; return Read(AutoAim, out v) && (v & 255) != 0; }
        set { WriteBytes(AutoAim, new[] { (byte)(value ? 1 : 0) }); }
    }

    /// <summary>What the game's controls for controllers lack: quick save and a choice of turning speed.</summary>
    void AddPadControls(int lookSpeed)
    {
        Expect(QuickLoad.PadSaveAt, QuickLoad.PadSaveHookCode);
        WriteBytes(QuickLoad.PadSaveAt, QuickLoad.PadSaveHook(quick));
        WriteBytes(quick + QuickLoad.LookSpeed, QuickLoad.LookValue(lookSpeed));
        foreach (int a in QuickLoad.LookAt) { Expect(a, QuickLoad.LookConstant); Write(a, quick + QuickLoad.LookSpeed); }
    }

    int menuCount; DateTime menuSeen = DateTime.MinValue;
    /// <summary>True while a menu, a film or a waiting screen is shown, so everything that is not the level itself.</summary>
    public bool InMenu
    {
        get
        {
            int v;
            if (Read(quick + QuickLoad.MenuCount, out v) && v != menuCount) { menuCount = v; menuSeen = DateTime.UtcNow; }
            if ((DateTime.UtcNow - menuSeen).TotalMilliseconds < 200) return true;
            if (Read(Film, out v) && v != 0 || Read(GameMenu, out v) && (v & 255) != 0 || Read(MainMenu, out v) && (v & 255) != 0) return true;
            return Read(GameState, out v) && (v & 255) != 5 && (v & 255) != 12 && (v & 255) != 18;
        }
    }
    const int Film = 0x7C7F80, GameMenu = 0x7C65F0, MainMenu = 0x791BA9, GameState = 0x7A0152;

    /// <summary>Presses or releases a key in the game. The arrow keys need the mark for extended keys.</summary>
    public void MenuKey(byte vk, bool down)
    {
        if (down && !InForeground) return;
        keybd_event(vk, (byte)MapVirtualKey(vk, 0), (down ? 0u : 2u) | (vk >= 0x25 && vk <= 0x28 ? 1u : 0u), IntPtr.Zero);
    }

    static readonly string[] QuickNotes = { "Game saved", "Saving failed", "Game loaded", "No saved game" };
    readonly byte[] quickSeen = new byte[16];

    /// <summary>What quick save or quick load has done since the last call, or null.</summary>
    public string QuickNote()
    {
        var b = new byte[16]; IntPtr n; string note = null;
        if (!ReadProcessMemory(handle, (IntPtr)(quick + QuickLoad.Results), b, 16, out n) || (int)n != 16) return null;
        for (int i = 0; i < 4; i++) if (BitConverter.ToInt32(b, i * 4) != BitConverter.ToInt32(quickSeen, i * 4)) note = QuickNotes[i];
        b.CopyTo(quickSeen, 0);
        return note;
    }

    /// <summary>The picture of the game on the screen, without the window frame.</summary>
    public Rectangle Picture
    {
        get
        {
            IntPtr h = Window; RECT c; var p = new Point();
            if (h == IntPtr.Zero || IsIconic(h) || !GetClientRect(h, out c) || !ClientToScreen(h, ref p)) return Rectangle.Empty;
            return new Rectangle(p.X, p.Y, c.r, c.b);
        }
    }
    bool held;
    /// <summary>Keeps the mouse pointer inside the picture while the game is in front. Windows forgets that now and then, so this is repeated.</summary>
    public void HoldMouse(bool on)
    {
        var p = on && InForeground ? Picture : Rectangle.Empty;
        if (p.Width > 0 && p.Height > 0) { var r = new RECT { l = p.Left, t = p.Top, r = p.Right, b = p.Bottom }; held |= ClipCursor(ref r); }
        else if (held) { ClipCursor(IntPtr.Zero); held = false; }
    }
    /// <summary>The game has no pointer above its picture, but in a window the arrow of Windows may lie beside it. It goes into the corner of the picture.</summary>
    public void ParkPointer()
    {
        var p = Picture; if (p.Width > 0 && p.Height > 0 && !p.Contains(System.Windows.Forms.Cursor.Position)) System.Windows.Forms.Cursor.Position = new Point(p.Right - 3, p.Bottom - 3);
    }
    [DllImport("user32")] static extern bool ClipCursor(ref RECT r);
    [DllImport("user32")] static extern bool ClipCursor(IntPtr none);
    [DllImport("user32")] static extern bool ClientToScreen(IntPtr h, ref Point p);

    /// <summary>The main menu is up: a while after the start, the game counts its pictures.</summary>
    public bool Drawing { get { int n; return Read(0x7A0128, out n) && n > 150; } }

    /// <summary>Asks the game to load the newest saved game, or withdraws that if the game did not get to it.</summary>
    public void RequestQuickLoad(bool on) { RequestLoad(on ? 1 : 0); }
    /// <summary>For Continue: the request stays until the game is ready for it.</summary>
    public void RequestContinue() { RequestLoad(2); }
    void RequestLoad(int how)
    {
        IntPtr n;
        WriteProcessMemory(handle, (IntPtr)(quick + QuickLoad.Flag), new byte[] { (byte)how, 0, 0, 0 }, 4, out n);
    }

    /// <summary>Hands the controller state to the game. Null: nothing pressed.</summary>
    public void Feed(PadState s)
    {
        if (block == 0) return;
        IntPtr n; var b = Bridge.State(s ?? new PadState(), pad.SwapSticks);
        WriteProcessMemory(handle, (IntPtr)(block + Bridge.Buffer), b, b.Length, out n);
        int v;
        if (Read(ActivePad, out v) && v == -1) Write(ActivePad, 0);
        // The PC version always starts with 0 (keyboard and mouse), 1 is the controller mode of the Xbox version.
        if (Read(ControlMode, out v) && v == 0) Write(ControlMode, 1);
    }

    /// <summary>Puts the button layout into the game's action table. The game reloads that table, so this is repeated.</summary>
    public void MapButtons()
    {
        int table, count;
        if (block == 0 || !Read(ActionTable, out table) || table == 0 || !Read(ActionCount, out count) || count != GameAction.GameRows) return;
        var row = new byte[RowSize]; IntPtr n;
        foreach (var a in GameAction.All)
        {
            if (a.Row > GameAction.GameRows) continue;              // our own action, not in the table
            int at = table + (a.Row - 1) * RowSize;
            if (!ReadProcessMemory(handle, (IntPtr)at, row, RowSize, out n) || (int)n != RowSize) return;
            var b = pad.Map[a.Id]; byte want = b == Btn.None ? (byte)0xFF : Pads.GameNumber[(int)b];
            if (row[0x22] != want) WriteProcessMemory(handle, (IntPtr)(at + 0x22), new[] { want }, 1, out n);
            // second key in controller mode: keeps the keyboard working next to the controller
            int key = BitConverter.ToInt32(row, 0x2C);
            if (BitConverter.ToInt32(row, 0x28) != key) WriteProcessMemory(handle, (IntPtr)(at + 0x28), BitConverter.GetBytes(key), 4, out n);
        }
    }

    /// <summary>Puts changed keys into the same table: the mouse button at +0x23, the key at +0x2C.</summary>
    public void MapKeys(KeyConfig keys)
    {
        int table, count;
        if (keys.IsDefault || !Read(ActionTable, out table) || table == 0 || !Read(ActionCount, out count) || count != GameAction.GameRows) return;
        foreach (var a in KeyConfig.Actions)
        {
            int want = keys.Map[a.Id], at = table + (a.Row - 1) * RowSize; IntPtr n; var mouse = new byte[1];
            if (want == KeyConfig.DefaultFor(a) || !ReadProcessMemory(handle, (IntPtr)(at + 0x23), mouse, 1, out n)) continue;
            if (mouse[0] != want >> 8) WriteProcessMemory(handle, (IntPtr)(at + 0x23), new[] { (byte)(want >> 8) }, 1, out n);
            SetInt(at + 0x2C, want & 255);
        }
    }

    void PatchEdge(int i)
    {
        int cave = FreeCode + i * 16;
        Expect(EdgeAt[i], EdgeCode[i]);
        Expect(cave, new byte[16]);
        var c = new List<byte>(EdgeCode[i]);
        c.InsertRange(3, new byte[] { 0xD8, (byte)(i < 2 ? 0x05 : 0x25), 0xC0, 0xA0, 0x70, 0x00 });     // fadd / fsub [InsetValue]
        c.Add(0xC3);
        WriteBytes(cave, c.ToArray());
        var call = new List<byte> { 0xE8 };
        call.AddRange(BitConverter.GetBytes(cave - (EdgeAt[i] + 5)));
        call.Add(0x90);
        WriteBytes(EdgeAt[i], call.ToArray());
    }

    void Expect(int address, int value) { Expect(address, BitConverter.GetBytes(value)); }

    void Expect(int address, byte[] value)
    {
        var b = new byte[value.Length]; IntPtr n;
        if (!ReadProcessMemory(handle, (IntPtr)address, b, b.Length, out n) || Convert.ToBase64String(b) != Convert.ToBase64String(value))
            throw new InvalidOperationException("Unsupported game version, 1.1.0 is required.");
    }

    public bool Exited { get { uint c; return !GetExitCodeProcess(handle, out c) || c != 259; } }
    public void Kill() { TerminateProcess(handle, 1); WaitForSingleObject(handle, 5000); }

    bool Read(int address, out int value)
    {
        var b = new byte[4]; IntPtr n;
        bool ok = ReadProcessMemory(handle, (IntPtr)address, b, 4, out n) && (int)n == 4;
        value = BitConverter.ToInt32(b, 0);
        return ok;
    }

    void Write(int address, int value) { WriteBytes(address, BitConverter.GetBytes(value)); }

    void WriteBytes(int address, byte[] value)
    {
        uint old; IntPtr n;
        if (!VirtualProtectEx(handle, (IntPtr)address, (IntPtr)value.Length, 0x40, out old)
            || !WriteProcessMemory(handle, (IntPtr)address, value, value.Length, out n))
            throw new System.ComponentModel.Win32Exception();
        VirtualProtectEx(handle, (IntPtr)address, (IntPtr)value.Length, old, out old);
    }

    public static int FlagsFor(Settings s)
    {
        if (!s.Cheats) return 0;
        return Enabled | (s.God ? God : 0) | (s.Ammo ? Ammo : 0) | (s.Levels ? Levels : 0);
    }

    public int Flags { get { int v; return Read(CheatFlags, out v) ? v : 0; } }
    /// <summary>0 while loading. The main menu has a player figure too, so only a change means a new scene.</summary>
    public int Player { get { int v; return Read(PlayerIndex, out v) ? v : 0; } }

    public void EnsureFlags(int want)
    {
        int v;
        if (Read(CheatFlags, out v) && (v & want) != want) Write(CheatFlags, v | want);
    }

    public IntPtr Window
    {
        get
        {
            IntPtr found = IntPtr.Zero;
            EnumWindows((h, l) => { int pid; GetWindowThreadProcessId(h, out pid); if (pid == Id && IsWindowVisible(h)) { found = h; return false; } return true; }, IntPtr.Zero);
            return found;
        }
    }

    /// <summary>Largest size with this shape that fits into the free part of the desktop.</summary>
    public static Size FitWindow(Size want, Size room)
    {
        double k = Math.Min(1, Math.Min((double)room.Width / want.Width, (double)room.Height / want.Height));
        return new Size((int)(want.Width * k), (int)(want.Height * k));
    }

    /// <summary>Gives the game a normal, centred window. True when it already has the right size.</summary>
    public bool PlaceWindow(Size want, Rectangle desktop)
    {
        IntPtr h = Window; RECT c, o;
        if (h == IntPtr.Zero || IsIconic(h) || !GetClientRect(h, out c)) return false;
        const int Style = -16, Caption = 0xCA0000;                      // title, system menu, minimize
        int style = GetWindowLong(h, Style);
        if ((style & Caption) != Caption) SetWindowLong(h, Style, style & 0x7FFFFFFF | Caption);
        o = new RECT { r = 100, b = 100 };
        AdjustWindowRect(ref o, Caption, false);
        int bw = o.r - o.l - 100, bh = o.b - o.t - 100;
        var size = FitWindow(want, new Size(desktop.Width - bw, desktop.Height - bh));
        if ((style & Caption) == Caption && Math.Abs(c.r - size.Width) < 2 && Math.Abs(c.b - size.Height) < 2) return true;
        int w = size.Width + bw, t = size.Height + bh;
        SetWindowPos(h, IntPtr.Zero, desktop.X + (desktop.Width - w) / 2, desktop.Y + (desktop.Height - t) / 2, w, t, 0x34);     // no z-order, no activation, new frame
        return false;
    }

    struct RECT { public int l, t, r, b; }
    [DllImport("user32")] static extern bool GetClientRect(IntPtr h, out RECT r);
    [DllImport("user32")] static extern bool AdjustWindowRect(ref RECT r, int style, bool menu);
    [DllImport("user32")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32")] static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("user32")] static extern int SetWindowLong(IntPtr h, int i, int v);
    [DllImport("user32")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int t, uint flags);

    public bool InForeground { get { int pid; GetWindowThreadProcessId(GetForegroundWindow(), out pid); return pid == Id; } }

    /// <summary>Types Ctrl+WMD. True once the game's own key buffer shows that the code arrived.</summary>
    public bool SendWeapons()
    {
        if (!InForeground) return false;
        Key(0x11, false);
        try { foreach (byte k in new byte[] { 0x57, 0x4D, 0x44 }) { Key(k, false); Key(k, true); } }
        finally { Key(0x11, true); }
        return LastKeys(3) == "wmd";
    }

    static void Key(byte vk, bool up)
    {
        keybd_event(vk, (byte)MapVirtualKey(vk, 0), up ? 2u : 0u, IntPtr.Zero);
        System.Threading.Thread.Sleep(45);
    }

    /// <summary>The cheat object keeps the last ten keys in a ring at +4 and the write position at +0x18.</summary>
    string LastKeys(int count)
    {
        int pos; var b = new byte[10]; IntPtr n;
        if (!Read(CheatFlags + 0x18, out pos) || pos < 0 || pos > 9 || !ReadProcessMemory(handle, (IntPtr)(CheatFlags + 4), b, 10, out n)) return "";
        var sb = new StringBuilder();
        for (int i = count; i > 0; i--) sb.Append((char)b[(pos - i + 20) % 10]);
        return sb.ToString().ToLowerInvariant();
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct STARTUPINFO { public int cb; public string a, b, c; public int x, y, w, h, cx, cy, fill, flags; public short show, r2; public IntPtr r3, i, o, e; }
    [StructLayout(LayoutKind.Sequential)]
    struct PROCESS_INFORMATION { public IntPtr hProcess, hThread; public int dwProcessId, dwThreadId; }
    delegate bool EnumProc(IntPtr h, IntPtr l);
    [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool CreateProcess(string app, string cmd, IntPtr pa, IntPtr ta, bool inherit, uint flags, IntPtr env, string dir, ref STARTUPINFO si, out PROCESS_INFORMATION pi);
    [DllImport("kernel32")] static extern uint ResumeThread(IntPtr h);
    [DllImport("kernel32")] static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32")] static extern bool TerminateProcess(IntPtr h, uint code);
    [DllImport("kernel32")] static extern uint WaitForSingleObject(IntPtr h, uint ms);
    [DllImport("kernel32")] static extern bool GetExitCodeProcess(IntPtr h, out uint code);
    [DllImport("kernel32", SetLastError = true)] static extern bool ReadProcessMemory(IntPtr h, IntPtr a, byte[] b, int n, out IntPtr done);
    [DllImport("kernel32", SetLastError = true)] static extern bool WriteProcessMemory(IntPtr h, IntPtr a, byte[] b, int n, out IntPtr done);
    [DllImport("kernel32", SetLastError = true)] static extern bool VirtualProtectEx(IntPtr h, IntPtr a, IntPtr n, uint p, out uint old);
    [DllImport("kernel32", SetLastError = true)] static extern IntPtr VirtualAllocEx(IntPtr h, IntPtr a, IntPtr n, uint type, uint protect);
    [DllImport("user32")] static extern bool EnumWindows(EnumProc p, IntPtr l);
    [DllImport("user32")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32")] static extern int GetWindowThreadProcessId(IntPtr h, out int pid);
    [DllImport("user32")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32")] static extern uint MapVirtualKey(uint c, uint t);
    [DllImport("user32")] static extern void keybd_event(byte vk, byte scan, uint flags, IntPtr extra);
}
