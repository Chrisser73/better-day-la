using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;

// Controllers: detection and reading through SDL3, button layout per controller, button pictures.

public enum PadKind { Keyboard, Xbox, DS4, DualSense, SwitchPro, Switch2Pro, Steam, EightBitDo }

/// <summary>
/// Buttons by what the game calls them (first Xbox). Black and White are today's right and left shoulder buttons.
/// From Guide on the game does not know them: Xbox/PS/Home, touchpad click, Share/Mute/Capture, C and the buttons on the back.
/// GR and GL are the first pair on the back (right, left), GR2 and GL2 the second one.
/// </summary>
public enum Btn { None = -1, A, B, X, Y, RB, LB, Start, Back, LT, RT, L3, R3, Up, Down, Left, Right, Guide, Touch, Misc, C, GR, GL, GR2, GL2 }

public class PadState
{
    public bool[] Down = new bool[Pads.Buttons];
    public int LX = 32768, LY = 32768, RX = 32768, RY = 32768;      // 0 to 65535
}

public static class Pads
{
    public static readonly string[] Names = { "Keyboard", "Xbox", "DualShock 4 (PS4)", "DualSense (PS5)", "Switch Pro", "Switch 2 Pro", "Steam Controller", "8BitDo" };
    public static readonly string[] Codes = { "keyboard", "xbox", "ds4", "dualsense", "switchpro", "switch2pro", "steam", "8bitdo" };
    public const int Buttons = 24;
    /// <summary>Number of each button in the game's own table. From 0x41 on: ours, see Bridge.ButtonHook.</summary>
    public static readonly byte[] GameNumber = { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 13, 14, 15, 16, 17, 18, 0x41, 0x42, 0x43, 0x44, 0x45, 0x46, 0x47, 0x48 };

    static readonly string[] Xbox = { "A", "B", "X", "Y", "RB", "LB", "Menu", "View", "LT", "RT", "LS", "RS", "Up", "Down", "Left", "Right", "Xbox", null, "Share", null, "Paddle R", "Paddle L", "Paddle R2", "Paddle L2" };
    static readonly string[] Ps4 = { "Cross", "Circle", "Square", "Triangle", "R1", "L1", "Options", "Share", "L2", "R2", "L3", "R3", "Up", "Down", "Left", "Right", "PS", "Touchpad", null, null, null, null, null, null };
    static readonly string[] Ps5 = { "Cross", "Circle", "Square", "Triangle", "R1", "L1", "Options", "Create", "L2", "R2", "L3", "R3", "Up", "Down", "Left", "Right", "PS", "Touchpad", "Mute", null, "Paddle R", "Paddle L", "Fn R", "Fn L" };
    static readonly string[] Switch = { "A", "B", "X", "Y", "R", "L", "Plus", "Minus", "ZL", "ZR", "LS", "RS", "Up", "Down", "Left", "Right", "Home", null, "Capture", null, null, null, null, null };
    static readonly string[] Switch2 = { "A", "B", "X", "Y", "R", "L", "Plus", "Minus", "ZL", "ZR", "LS", "RS", "Up", "Down", "Left", "Right", "Home", null, "Capture", "C", "GR", "GL", null, null };
    static readonly string[] SteamPad = { "A", "B", "X", "Y", "R1", "L1", "Menu", "View", "L2", "R2", "L3", "R3", "Up", "Down", "Left", "Right", "Steam", "Left Pad", "Quick Access", "Right Pad", "R4", "L4", "R5", "L5" };
    static readonly string[] BitDo = { "A", "B", "X", "Y", "R1", "L1", "Start", "Select", "L2", "R2", "L3", "R3", "Up", "Down", "Left", "Right", "Home", null, null, null, "Paddle R", "Paddle L", "Paddle R2", "Paddle L2" };

    public static bool IsPlayStation(PadKind k) { return k == PadKind.DS4 || k == PadKind.DualSense; }
    public static bool IsSwitch(PadKind k) { return k == PadKind.SwitchPro || k == PadKind.Switch2Pro; }
    /// <summary>A on the right, B at the bottom, X at the top, Y on the left.</summary>
    public static bool NintendoLayout(PadKind k) { return IsSwitch(k) || k == PadKind.EightBitDo; }
    public static string[] Labels(PadKind k) { return k == PadKind.Steam ? SteamPad : k == PadKind.EightBitDo ? BitDo : k == PadKind.DS4 ? Ps4 : k == PadKind.DualSense ? Ps5 : k == PadKind.Switch2Pro ? Switch2 : IsSwitch(k) ? Switch : Xbox; }
    /// <summary>Buttons this controller has. Those that only some models have are offered once the connected one has reported them.</summary>
    public static bool Has(PadKind k, Btn b) { return b != Btn.None && Labels(k)[(int)b] != null && (!Optional(k, b) || reported.Contains((int)k * 100 + (int)b)); }
    static readonly HashSet<int> reported = new HashSet<int>();
    static bool Optional(PadKind k, Btn b)
    {
        return b >= Btn.GR && k != PadKind.Switch2Pro || b == Btn.Misc && k == PadKind.Xbox || b == Btn.Guide && k == PadKind.EightBitDo
            || k == PadKind.Steam && b >= Btn.Touch;                                        // the one from 2015 has fewer
    }
    public static string Label(PadKind k, Btn b) { return b == Btn.None ? "Not assigned" : Labels(k)[(int)b]; }
    public static PadKind FromCode(string code) { int i = Array.IndexOf(Codes, code); return i < 0 ? PadKind.Keyboard : (PadKind)i; }
    public static string Code(PadKind k) { return Codes[(int)k]; }

    // SDL_GamepadButton per Btn. The Switch layout follows the printed letters, there A is on the right.
    static readonly int[] Sdl = { 0, 1, 2, 3, 10, 9, 6, 4, -1, -1, 7, 8, 11, 12, 13, 14, 5, 20, 15, 21, 16, 17, 18, 19 }, SdlSwitch = { 1, 0, 3, 2, 10, 9, 6, 4, -1, -1, 7, 8, 11, 12, 13, 14, 5, 20, 15, 21, 16, 17, 18, 19 };

    /// <summary>Controllers that are connected right now, without duplicates.</summary>
    public static List<PadKind> Found = new List<PadKind>();
    static readonly Dictionary<PadKind, uint> ids = new Dictionary<PadKind, uint>();
    static bool ready; static IntPtr open; static uint openId;
    public static string Error;

    /// <summary>SDL3 is part of the EXE. Windows can only load it from a file, so it is unpacked into the temp folder.</summary>
    public static bool Init()
    {
        if (ready) return true;
        if (Error != null) return false;
        try
        {
            // The game folder has its own winmm.dll (ASI loader). SDL needs the one from Windows, so that one is loaded first.
            if (LoadLibrary(Path.Combine(Environment.SystemDirectory, "winmm.dll")) == IntPtr.Zero) throw new System.ComponentModel.Win32Exception();
            byte[] dll;
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("SDL3.dll")) { dll = new byte[s.Length]; int n = 0; while (n < dll.Length) n += s.Read(dll, n, dll.Length - n); }
            string dir = Path.Combine(Path.GetTempPath(), "BetterDayLA-Launcher"), file = Path.Combine(dir, "SDL3.dll");
            Directory.CreateDirectory(dir);
            if (!File.Exists(file) || !Same(File.ReadAllBytes(file), dll)) File.WriteAllBytes(file, dll);
            if (LoadLibrary(file) == IntPtr.Zero) throw new System.ComponentModel.Win32Exception();
            SDL_SetHint("SDL_JOYSTICK_ALLOW_BACKGROUND_EVENTS", "1");       // the game has the focus, not the launcher
            SDL_SetHint("SDL_JOYSTICK_THREAD", "1");
            if (!SDL_Init(0x2000)) throw new InvalidOperationException(Marshal.PtrToStringAnsi(SDL_GetError()));
            ready = true;
        }
        catch (Exception e) { Error = e.Message; }
        return ready;
    }

    static bool Same(byte[] a, byte[] b)
    {
        if (a.Length != b.Length) return false;
        for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
        return true;
    }

    /// <summary>Looks for controllers. True when the list has changed.</summary>
    public static bool Refresh()
    {
        if (!Init()) return false;
        SDL_PumpEvents(); SDL_UpdateGamepads();
        var now = new List<PadKind>(); ids.Clear();
        if (Switch2Usb.Present) { ids[PadKind.Switch2Pro] = Direct; now.Add(PadKind.Switch2Pro); }
        int count; IntPtr list = SDL_GetGamepads(out count);
        if (list != IntPtr.Zero)
        {
            for (int i = 0; i < count; i++)
            {
                uint id = (uint)Marshal.ReadInt32(list, i * 4);
                var k = KindOf(SDL_GetGamepadVendorForID(id), SDL_GetGamepadProductForID(id), SDL_GetRealGamepadTypeForID(id));
                if (!ids.ContainsKey(k)) { ids[k] = id; now.Add(k); }
            }
            SDL_free(list);
        }
        now.Sort();
        bool changed = now.Count != Found.Count;
        for (int i = 0; !changed && i < now.Count; i++) changed = now[i] != Found[i];
        Found = now;
        return changed;
    }

    /// <summary>Unknown gamepads are treated as Xbox: SDL gives all of them that layout.</summary>
    public static PadKind KindOf(int vendor, int product, int sdlType)
    {
        if (vendor == 0x57E && product == 0x2069) return PadKind.Switch2Pro;
        // Models with the Nintendo layout, as listed in SDL. The others (Ultimate 2 Wireless, 2C and so on) have the Xbox layout.
        if (vendor == 0x2DC8 && Array.IndexOf(new[] { 0x6000, 0x6100, 0x6001, 0x6101, 0x6003, 0x6006, 0x6009, 0x6011 }, product) >= 0) return PadKind.EightBitDo;
        if (sdlType == 12) return vendor == 0x28DE && product == 0x11FF ? PadKind.Xbox : PadKind.Steam;      // 11FF: Steam's imitation of an Xbox controller
        return sdlType == 5 ? PadKind.DS4 : sdlType == 6 ? PadKind.DualSense : sdlType == 7 || sdlType == 10 ? PadKind.SwitchPro : PadKind.Xbox;
    }

    /// <summary>Current state, or null while the controller is not connected.</summary>
    public static PadState Read(PadKind k)
    {
        if (!ready) return null;
        SDL_PumpEvents(); SDL_UpdateGamepads();
        uint id;
        if (ids.TryGetValue(k, out id) && id == Direct) { if (open != IntPtr.Zero) Close(); return Switch2Usb.Read(); }
        if (open != IntPtr.Zero && (!SDL_GamepadConnected(open) || !ids.TryGetValue(k, out id) || id != openId)) Close();
        if (open == IntPtr.Zero)
        {
            if (!ids.TryGetValue(k, out id)) return null;
            open = SDL_OpenGamepad(id); openId = id;
            if (open == IntPtr.Zero) return null;
            for (int i = (int)Btn.Guide; i < Buttons; i++)
                if (SDL_GamepadHasButton(open, Sdl[i])) reported.Add((int)k * 100 + i); else reported.Remove((int)k * 100 + i);
        }
        var s = new PadState(); var map = NintendoLayout(k) ? SdlSwitch : Sdl;
        for (int i = 0; i < Buttons; i++) s.Down[i] = map[i] >= 0 && Has(k, (Btn)i) && SDL_GetGamepadButton(open, map[i]);
        s.Down[(int)Btn.LT] = SDL_GetGamepadAxis(open, 4) > 9000;
        s.Down[(int)Btn.RT] = SDL_GetGamepadAxis(open, 5) > 9000;
        s.LX = SDL_GetGamepadAxis(open, 0) + 32768; s.LY = SDL_GetGamepadAxis(open, 1) + 32768;
        s.RX = SDL_GetGamepadAxis(open, 2) + 32768; s.RY = SDL_GetGamepadAxis(open, 3) + 32768;
        return s;
    }

    const uint Direct = uint.MaxValue;                  // not read by SDL
    public static void Close() { Switch2Usb.Close(); if (open != IntPtr.Zero) SDL_CloseGamepad(open); open = IntPtr.Zero; }

    const CallingConvention C = CallingConvention.Cdecl;
    [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr LoadLibrary(string f);
    [DllImport("SDL3.dll", CallingConvention = C)][return: MarshalAs(UnmanagedType.I1)] static extern bool SDL_Init(uint flags);
    [DllImport("SDL3.dll", CallingConvention = C)][return: MarshalAs(UnmanagedType.I1)] static extern bool SDL_SetHint(string name, string value);
    [DllImport("SDL3.dll", CallingConvention = C)] static extern IntPtr SDL_GetError();
    [DllImport("SDL3.dll", CallingConvention = C)] static extern void SDL_PumpEvents();
    [DllImport("SDL3.dll", CallingConvention = C)] static extern void SDL_UpdateGamepads();
    [DllImport("SDL3.dll", CallingConvention = C)] static extern IntPtr SDL_GetGamepads(out int count);
    [DllImport("SDL3.dll", CallingConvention = C)] static extern void SDL_free(IntPtr p);
    [DllImport("SDL3.dll", CallingConvention = C)] static extern ushort SDL_GetGamepadVendorForID(uint id);
    [DllImport("SDL3.dll", CallingConvention = C)] static extern ushort SDL_GetGamepadProductForID(uint id);
    [DllImport("SDL3.dll", CallingConvention = C)] static extern int SDL_GetRealGamepadTypeForID(uint id);
    [DllImport("SDL3.dll", CallingConvention = C)] static extern IntPtr SDL_OpenGamepad(uint id);
    [DllImport("SDL3.dll", CallingConvention = C)] static extern void SDL_CloseGamepad(IntPtr g);
    [DllImport("SDL3.dll", CallingConvention = C)][return: MarshalAs(UnmanagedType.I1)] static extern bool SDL_GamepadConnected(IntPtr g);
    [DllImport("SDL3.dll", CallingConvention = C)][return: MarshalAs(UnmanagedType.I1)] static extern bool SDL_GetGamepadButton(IntPtr g, int b);
    [DllImport("SDL3.dll", CallingConvention = C)][return: MarshalAs(UnmanagedType.I1)] static extern bool SDL_GamepadHasButton(IntPtr g, int b);
    [DllImport("SDL3.dll", CallingConvention = C)] static extern short SDL_GetGamepadAxis(IntPtr g, int a);
}

/// <summary>One entry of the game's action table. Row counts from 1.</summary>
public class GameAction
{
    public int Row; public string Id, Name; public Btn Default;
    GameAction(int row, string id, string name, Btn b) { Row = row; Id = id; Name = name; Default = b; }

    /// <summary>Controllers with the Nintendo layout have X and Y the other way round, so attack stays on the left button and weapon select on the upper one.</summary>
    public Btn DefaultFor(PadKind k) { return !Pads.NintendoLayout(k) ? Default : Default == Btn.X ? Btn.Y : Default == Btn.Y ? Btn.X : Default; }

    /// <summary>In the order of the mapping window. The defaults are those of the Xbox version (table X_DEF_K in STD.SET).</summary>
    public const int GameRows = 29;                     // actions of the game itself, higher rows are handled by the launcher
    public static readonly GameAction[] All = {
        new GameAction(21, "Attack", "Attack", Btn.X), new GameAction(22, "AttackAlt", "Attack (second button)", Btn.RT),
        new GameAction(23, "Attack2", "Attack 2 / Zoom / Use on yourself", Btn.R3),
        new GameAction(19, "Jump", "Jump", Btn.B), new GameAction(20, "JumpAlt", "Jump (second button)", Btn.LT),
        new GameAction(24, "Action", "Action / Speak", Btn.A),
        new GameAction(25, "Action2", "Action 2 / Give bandages", Btn.LB), new GameAction(26, "Action3", "Action 3 / Give tire iron", Btn.RB),
        new GameAction(28, "WeaponSelect", "Weapon select", Btn.Y),
        new GameAction(7, "PrevWeapon", "Previous weapon", Btn.Up), new GameAction(8, "NextWeapon", "Next weapon", Btn.Down),
        new GameAction(17, "PrevNpc", "Previous companion", Btn.Left), new GameAction(18, "NextNpc", "Next companion", Btn.Right),
        new GameAction(29, "Menu", "In-game menu (Escape)", Btn.Start), new GameAction(27, "QuickSave", "Quick save (F5)", Btn.None),
        new GameAction(30, "QuickLoad", "Quick load (F7)", Btn.None),
        new GameAction(31, "Overlay", "Cheats and options (F8)", Btn.Back), new GameAction(32, "PhotoMode", "Photo mode (F11)", Btn.None),
        new GameAction(33, "SkipScene", "Skip cutscene (Escape)", Btn.None),
        new GameAction(1, "Forward", "Move forward (extra button)", Btn.None), new GameAction(2, "Backward", "Move back (extra button)", Btn.None),
        new GameAction(3, "StrafeLeft", "Strafe left (extra button)", Btn.None), new GameAction(4, "StrafeRight", "Strafe right (extra button)", Btn.None),
        new GameAction(5, "TurnLeft", "Turn left (extra button)", Btn.None), new GameAction(6, "TurnRight", "Turn right (extra button)", Btn.None),
        new GameAction(9, "Npc1", "Companion 1", Btn.None), new GameAction(10, "Npc2", "Companion 2", Btn.None), new GameAction(11, "Npc3", "Companion 3", Btn.None),
        new GameAction(12, "Npc4", "Companion 4", Btn.None), new GameAction(13, "Npc5", "Companion 5", Btn.None), new GameAction(14, "Npc6", "Companion 6", Btn.None),
        new GameAction(15, "Npc7", "Companion 7", Btn.None), new GameAction(16, "Npc8", "Companion 8", Btn.None) };
}

/// <summary>
/// Keys and mouse buttons for the actions of the game. A code is the scan code (extended keys + 128, as in DirectInput) plus 256 times the
/// mouse button: 1 left, 2 right, 3 middle. Only changed actions are in the file.
/// </summary>
public class KeyConfig
{
    static readonly int[] Defaults = { 0x11, 0x1F, 0x1E, 0x20, 0x10, 0x12, 0x1A, 0x1B, 0x3B, 0x3C, 0x3D, 0x3E, 0, 0, 0, 0x42, 0x33, 0x34, 0x39, 0, 0x19D, 0, 0x200, 0x200, 0x12, 0x21, 0x3F, 0, 0x01 };
    /// <summary>F7, F8, F9 and F11 belong to the launcher.</summary>
    public static readonly int[] Taken = { 0x41, 0x42, 0x43, 0x57 };
    public static readonly GameAction[] Actions = Array.FindAll(GameAction.All, a => a.Row <= GameAction.GameRows);
    public readonly Dictionary<string, int> Map = new Dictionary<string, int>();

    public KeyConfig() { Reset(); }
    public void Reset() { foreach (var a in Actions) Map[a.Id] = DefaultFor(a); }
    public static int DefaultFor(GameAction a) { return Defaults[a.Row - 1]; }
    public bool IsDefault { get { return Array.TrueForAll(Actions, a => Map[a.Id] == DefaultFor(a)); } }

    public static KeyConfig Load(string dir)
    {
        var c = new KeyConfig(); string f = PadConfig.FileFor(dir, PadKind.Keyboard);
        if (!File.Exists(f)) return c;
        foreach (string line in File.ReadAllLines(f))
        {
            string l = line.Split(';')[0]; int p = l.IndexOf('='), v;
            if (p > 0 && c.Map.ContainsKey(l.Substring(0, p).Trim()) && int.TryParse(l.Substring(p + 1).Trim(), out v) && v >= 0 && v < 0x400) c.Map[l.Substring(0, p).Trim()] = v;
        }
        return c;
    }

    public void Save(string dir)
    {
        string f = PadConfig.FileFor(dir, PadKind.Keyboard);
        if (IsDefault) { if (File.Exists(f)) File.Delete(f); return; }
        var sb = new StringBuilder("; Changed keys. Number: scan code (extended keys + 128) + 256 x mouse button (1 left, 2 right, 3 middle), 0 = not assigned\r\n");
        foreach (var a in Actions) if (Map[a.Id] != DefaultFor(a)) sb.Append(a.Id + "=" + Map[a.Id] + " ; " + Name(Map[a.Id]) + "\r\n");
        File.WriteAllText(f, sb.ToString(), Encoding.UTF8);
    }

    public static string Name(int code)
    {
        if (code == 0) return "not assigned";
        string mouse = code >> 8 == 0 ? "" : new[] { "Left", "Right", "Middle" }[(code >> 8) - 1] + " mouse button";
        int k = code & 255; if (k == 0) return mouse;
        var b = new StringBuilder(64); GetKeyNameText((k & 127) << 16 | (k >> 7) << 24, b, b.Capacity);
        return (mouse == "" ? "" : mouse + ", ") + (b.Length > 0 ? b.ToString() : "Key " + k);
    }
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern int GetKeyNameText(int l, StringBuilder s, int size);
}

/// <summary>Button layout of one controller. Only a changed layout gets a file.</summary>
public class PadConfig
{
    public readonly PadKind Kind;
    public readonly Dictionary<string, Btn> Map = new Dictionary<string, Btn>();
    public bool SwapSticks;

    public PadConfig(PadKind kind) { Kind = kind; Reset(); }
    public void Reset() { SwapSticks = false; foreach (var a in GameAction.All) Map[a.Id] = a.DefaultFor(Kind); }
    public static string FileFor(string dir, PadKind k) { return Path.Combine(dir, Pads.Code(k) + "-conf.ini"); }

    public bool IsDefault
    {
        get { if (SwapSticks) return false; foreach (var a in GameAction.All) if (Map[a.Id] != a.DefaultFor(Kind)) return false; return true; }
    }

    public static PadConfig Load(string dir, PadKind k)
    {
        var c = new PadConfig(k); string f = FileFor(dir, k);
        if (k == PadKind.Keyboard || !File.Exists(f)) return c;
        foreach (string line in File.ReadAllLines(f))
        {
            int p = line.IndexOf('=');
            if (p < 1 || line[0] == ';') continue;
            string key = line.Substring(0, p).Trim(), v = line.Substring(p + 1).Trim();
            if (key == "SwapSticks") { c.SwapSticks = v == "1"; continue; }
            if (!c.Map.ContainsKey(key)) continue;
            int i = Array.FindIndex(Pads.Labels(k), n => n != null && n.Equals(v, StringComparison.OrdinalIgnoreCase));
            if (i >= 0) c.Map[key] = (Btn)i; else if (v == "") c.Map[key] = Btn.None;
        }
        return c;
    }

    public void Save(string dir)
    {
        string f = FileFor(dir, Kind);
        if (IsDefault) { if (File.Exists(f)) File.Delete(f); return; }
        var sb = new StringBuilder("; Button layout: " + Pads.Names[(int)Kind] + "\r\n; Buttons: " + string.Join(", ", Array.FindAll(Pads.Labels(Kind), n => n != null)) + ", empty = not assigned\r\n[Buttons]\r\n");
        foreach (var a in GameAction.All) sb.Append(a.Id + "=" + (Map[a.Id] == Btn.None ? "" : Pads.Label(Kind, Map[a.Id])) + "\r\n");
        sb.Append("[Sticks]\r\nSwapSticks=" + (SwapSticks ? 1 : 0) + "\r\n");
        File.WriteAllText(f, sb.ToString());
    }
}

/// <summary>Button pictures, drawn in code: Xbox, PlayStation and Switch.</summary>
public static class Icons
{
    static readonly Color[] XboxColors = { Color.FromArgb(96, 170, 40), Color.FromArgb(214, 40, 36), Color.FromArgb(30, 120, 215), Color.FromArgb(240, 180, 0) };
    static readonly Color[] PsColors = { Color.FromArgb(125, 170, 240), Color.FromArgb(245, 95, 95), Color.FromArgb(235, 135, 200), Color.FromArgb(70, 210, 165) };
    static readonly Color Dark = Color.FromArgb(48, 48, 54);

    public static void Draw(Graphics g, PadKind k, Btn b, RectangleF r)
    {
        if (b == Btn.None) return;
        var old = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        float s = Math.Min(r.Width, r.Height);
        r = new RectangleF(r.X + (r.Width - s) / 2 + s * .03f, r.Y + (r.Height - s) / 2 + s * .03f, s * .94f, s * .94f); s = r.Width;
        using (var edge = new Pen(Color.White, Math.Max(1, s * .06f))) using (var dark = new SolidBrush(Dark))
        {
            if (b <= Btn.Y)
            {
                bool ps = Pads.IsPlayStation(k);
                using (var f = new SolidBrush(ps || k != PadKind.Xbox ? Dark : XboxColors[(int)b])) g.FillEllipse(f, r);
                g.DrawEllipse(edge, Inset(r, s * .03f));
                if (ps) Shape(g, b, Inset(r, s * .27f), s);
                else Letter(g, Pads.Label(k, b), r, s * .62f);
            }
            else if (b >= Btn.Up && b <= Btn.Right) Cross(g, b, r);
            else if (b >= Btn.Guide && b <= Btn.C) Extra(g, k, b, r, s, edge, dark);
            else if (b == Btn.L3 || b == Btn.R3)
            {
                g.FillEllipse(dark, r); g.DrawEllipse(edge, Inset(r, s * .03f)); g.DrawEllipse(edge, Inset(r, s * .15f));
                Letter(g, b == Btn.L3 ? "L" : "R", r, s * .46f);
            }
            else if (b == Btn.Start || b == Btn.Back)
            {
                g.FillEllipse(dark, r); g.DrawEllipse(edge, Inset(r, s * .03f));
                float x = r.X + s * .28f, w = s * .44f, m = r.Y + s / 2;
                using (var p = new Pen(Color.White, Math.Max(1.4f, s * .1f)))
                    if (Pads.IsSwitch(k)) { g.DrawLine(p, x, m, x + w, m); if (b == Btn.Start) g.DrawLine(p, r.X + s / 2, m - w / 2, r.X + s / 2, m + w / 2); }
                    else if (b == Btn.Start) for (int i = -1; i < 2; i++) g.DrawLine(p, x, m + i * s * .16f, x + w, m + i * s * .16f);
                    else if (Pads.IsPlayStation(k)) { p.Width *= .8f; for (int i = 0; i < 3; i++) g.DrawLine(p, r.X + s * (.3f + i * .2f), m + s * .12f, r.X + s * (.24f + i * .26f), m - s * .18f); }
                    else { p.Width *= .7f; g.DrawRectangle(p, x, m - s * .2f, w * .66f, s * .26f); g.DrawRectangle(p, x + w * .34f, m - s * .04f, w * .66f, s * .26f); }
            }
            else
            {
                bool trigger = b == Btn.LT || b == Btn.RT;
                var box = trigger ? new RectangleF(r.X, r.Y + s * .06f, s, s * .88f) : new RectangleF(r.X, r.Y + s * .16f, s, s * .68f);
                using (var p = Rounded(box, trigger ? s * .5f : s * .3f, s * .16f)) { g.FillPath(dark, p); g.DrawPath(edge, p); }
                string t = Pads.Label(k, b).Replace("Paddle ", "P").Replace("Fn ", "F");
                Letter(g, t, box, s * (t.Length == 1 ? .6f : t.Length == 2 ? .5f : .4f));
            }
        }
        g.Restore(old);
    }

    static RectangleF Inset(RectangleF r, float d) { return new RectangleF(r.X + d, r.Y + d, r.Width - 2 * d, r.Height - 2 * d); }

    static GraphicsPath Rounded(RectangleF r, float top, float bottom)
    {
        var p = new GraphicsPath();
        p.AddArc(r.X, r.Y, top, top, 180, 90); p.AddArc(r.Right - top, r.Y, top, top, 270, 90);
        p.AddArc(r.Right - bottom, r.Bottom - bottom, bottom, bottom, 0, 90); p.AddArc(r.X, r.Bottom - bottom, bottom, bottom, 90, 90);
        p.CloseFigure();
        return p;
    }

    /// <summary>Text as an outline, centred by its real bounds. Looks the same at any size.</summary>
    static void Letter(Graphics g, string t, RectangleF r, float size)
    {
        using (var p = new GraphicsPath()) using (var f = new FontFamily("Arial"))
        {
            p.AddString(t, f, (int)FontStyle.Bold, size, PointF.Empty, StringFormat.GenericTypographic);
            var b = p.GetBounds();
            using (var m = new Matrix()) { m.Translate(r.X + (r.Width - b.Width) / 2 - b.X, r.Y + (r.Height - b.Height) / 2 - b.Y); p.Transform(m); }
            g.FillPath(Brushes.White, p);
        }
    }

    static void Extra(Graphics g, PadKind k, Btn b, RectangleF r, float s, Pen edge, Brush dark)
    {
        float x = r.X + s / 2, y = r.Y + s / 2;
        using (var p = new Pen(Color.White, Math.Max(1.3f, s * .08f)) { StartCap = LineCap.Round, EndCap = LineCap.Round })
        {
            if (b == Btn.Touch && k != PadKind.Steam)                                                 // the pad and a finger on it
            {
                var box = new RectangleF(r.X, r.Y + s * .16f, s, s * .68f);
                using (var path = Rounded(box, s * .2f, s * .36f)) { g.FillPath(dark, path); g.DrawPath(edge, path); }
                g.FillEllipse(Brushes.White, x - s * .11f, y - s * .11f, s * .22f, s * .22f); g.DrawEllipse(edge, x - s * .21f, y - s * .21f, s * .42f, s * .42f);
                return;
            }
            if (k == PadKind.Steam && (b == Btn.Touch || b == Btn.C))           // square trackpads, left and right
            {
                using (var path = Rounded(Inset(r, s * .06f), s * .3f, s * .3f)) { g.FillPath(dark, path); g.DrawPath(edge, path); }
                Letter(g, b == Btn.Touch ? "L" : "R", r, s * .46f); g.DrawLine(p, x - s * .2f, y + s * .3f, x + s * .2f, y + s * .3f);
                return;
            }
            if (b == Btn.C || b == Btn.Misc && Pads.IsSwitch(k))
            {
                using (var path = Rounded(Inset(r, s * .06f), s * .24f, s * .24f)) { g.FillPath(dark, path); g.DrawPath(edge, path); }
                if (b == Btn.C) Letter(g, "C", r, s * .6f); else g.DrawEllipse(p, Inset(r, s * .29f));
                return;
            }
            bool xbox = b == Btn.Guide && k == PadKind.Xbox;                    // light, so that it does not look like the X button
            g.FillEllipse(xbox ? Brushes.White : dark, r); g.DrawEllipse(edge, Inset(r, s * .03f));
            if (xbox)
                using (var d = new Pen(Dark, s * .13f)) { g.DrawLine(d, x - s * .3f, y - s * .3f, x + s * .3f, y + s * .3f); g.DrawLine(d, x + s * .3f, y - s * .3f, x - s * .3f, y + s * .3f); }
            else if (b == Btn.Guide && Pads.IsPlayStation(k)) Letter(g, "PS", r, s * .46f);
            else if (b == Btn.Guide && k == PadKind.Steam) Letter(g, "S", r, s * .6f);
            else if (b == Btn.Misc && k == PadKind.Steam) for (int i = -1; i < 2; i++) g.FillEllipse(Brushes.White, x + i * s * .22f - s * .07f, y - s * .07f, s * .14f, s * .14f);
            else if (b == Btn.Guide)                                            // house
            {
                g.FillPolygon(Brushes.White, new[] { new PointF(x, y - s * .3f), new PointF(x + s * .3f, y), new PointF(x - s * .3f, y) });
                g.FillRectangle(Brushes.White, x - s * .19f, y - s * .02f, s * .38f, s * .25f); g.FillRectangle(dark, x - s * .06f, y + s * .07f, s * .12f, s * .17f);
            }
            else if (k == PadKind.DualSense)                                    // microphone, crossed out
            {
                using (var m = Rounded(new RectangleF(x - s * .1f, y - s * .28f, s * .2f, s * .34f), s * .19f, s * .19f)) g.FillPath(Brushes.White, m);
                p.Width *= .75f; g.DrawArc(p, x - s * .18f, y - s * .16f, s * .36f, s * .32f, 0, 180); g.DrawLine(p, x, y + s * .16f, x, y + s * .28f); g.DrawLine(p, x - s * .26f, y + s * .24f, x + s * .26f, y - s * .24f);
            }
            else                                                                // Share: arrow out of a tray
            {
                g.DrawLine(p, x, y + s * .06f, x, y - s * .26f); g.DrawLines(p, new[] { new PointF(x - s * .12f, y - s * .15f), new PointF(x, y - s * .27f), new PointF(x + s * .12f, y - s * .15f) });
                g.DrawLines(p, new[] { new PointF(x - s * .22f, y), new PointF(x - s * .22f, y + s * .22f), new PointF(x + s * .22f, y + s * .22f), new PointF(x + s * .22f, y) });
            }
        }
    }

    static void Shape(Graphics g, Btn b, RectangleF r, float s)
    {
        using (var p = new Pen(PsColors[(int)b], Math.Max(1.6f, s * .1f)))
            if (b == Btn.A) { g.DrawLine(p, r.X, r.Y, r.Right, r.Bottom); g.DrawLine(p, r.Right, r.Y, r.X, r.Bottom); }
            else if (b == Btn.B) g.DrawEllipse(p, Inset(r, -s * .02f));
            else if (b == Btn.X) g.DrawRectangle(p, r.X, r.Y, r.Width, r.Height);
            else g.DrawPolygon(p, new[] { new PointF(r.X + r.Width / 2, r.Y - s * .05f), new PointF(r.Right + s * .03f, r.Bottom - s * .04f), new PointF(r.X - s * .03f, r.Bottom - s * .04f) });
    }

    static void Cross(Graphics g, Btn b, RectangleF r)
    {
        float t = r.Width / 3;
        using (var p = new GraphicsPath())
        {
            p.AddPolygon(new[] { new PointF(r.X + t, r.Y), new PointF(r.X + 2 * t, r.Y), new PointF(r.X + 2 * t, r.Y + t), new PointF(r.Right, r.Y + t), new PointF(r.Right, r.Y + 2 * t),
                new PointF(r.X + 2 * t, r.Y + 2 * t), new PointF(r.X + 2 * t, r.Bottom), new PointF(r.X + t, r.Bottom), new PointF(r.X + t, r.Y + 2 * t), new PointF(r.X, r.Y + 2 * t), new PointF(r.X, r.Y + t), new PointF(r.X + t, r.Y + t) });
            using (var f = new SolidBrush(Dark)) g.FillPath(f, p);
            using (var w = new Pen(Color.White, Math.Max(1, r.Width * .05f))) g.DrawPath(w, p);
        }
        var c = b == Btn.Up ? new RectangleF(r.X + t, r.Y, t, t) : b == Btn.Down ? new RectangleF(r.X + t, r.Y + 2 * t, t, t) : b == Btn.Left ? new RectangleF(r.X, r.Y + t, t, t) : new RectangleF(r.X + 2 * t, r.Y + t, t, t);
        using (var f = new SolidBrush(Color.FromArgb(255, 200, 0))) g.FillRectangle(f, Inset(c, t * .12f));
    }
}
