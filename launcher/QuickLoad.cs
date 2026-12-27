using System;
using System.Collections.Generic;

/// <summary>
/// Quick load. The game has a quick save but no way back. This code runs once per frame inside the game, right before the
/// routine that carries out a requested load, and requests the newest saved game with the same routine as "Load Game".
/// </summary>
public static class QuickLoad
{
    public const int Size = 0x400, Flag = 0x280;                // the launcher sets the flag (1 now or never, 2 as soon as possible), the code clears it
    const int Loading = 0x284, SaveCode = 0x200, MenuCode = 0x2B0;
    public const int PadSaveCode = 0x300;
    /// <summary>Turning speed of the camera with the stick, a float that replaces the constant of the game.</summary>
    public const int LookSpeed = 0x2A4, LookConstant = 0x70C1D0;
    /// <summary>Operands of "fmul [0x70C1D0]": looking around, mounted guns.</summary>
    public static readonly int[] LookAt = { 0x4239F9, 0x4235CB };
    public static byte[] LookValue(int percent) { return BitConverter.GetBytes(4.5e-6f * percent / 100); }
    /// <summary>Speed of the mouse look: "fmul [0x70C0E4]" (0.3) at this place gets a value of ours.</summary>
    public const int MouseSpeed = 0x2AC, MouseAt = 0x4222CB, MouseConstant = 0x70C0E4;
    public static byte[] MouseValue(int percent) { return BitConverter.GetBytes(.3f * percent / 100); }
    /// <summary>Goes up as long as a menu with buttons is on the screen.</summary>
    public const int MenuCount = 0x2A0;
    /// <summary>Four counters for the launcher: saved, save failed, loaded, nothing to load.</summary>
    public const int Results = 0x290;

    /// <summary>
    /// Control mode for the chosen device: 0 keyboard and mouse, 1 controller. A saved game brings the mode it was saved with.
    /// Loaded with the keyboard, a save made with a controller made the game divide by the range of a stick that is not there:
    /// the camera angle became infinite and the game hung in the loop at 0x418700. So the mode is set right after loading.
    /// </summary>
    public const int Mode = 0x2A8;
    const int ControlMode = 0x7C7AC4;

    /// <summary>In the game's main loop: "call 0x416690" with ecx = 0x7A7E90.</summary>
    public const int HookAt = 0x4E49F7, Original = 0x416690;
    public static readonly byte[] HookCode = { 0xE8, 0x94, 0x1C, 0xF3, 0xFF };

    /// <summary>Where the quick save key calls "0x416B10" (slot, name).</summary>
    public const int SaveAt = 0x41FFB4, SaveOriginal = 0x416B10;
    public static readonly byte[] SaveHookCode = { 0xE8, 0x57, 0x6B, 0xFF, 0xFF };

    /// <summary>In the routine for menu buttons, after the check that the button is visible and enabled: "mov eax, [0x7A91E6]".</summary>
    public const int MenuAt = 0x5511AB;
    public static readonly byte[] MenuHookCode = { 0xA1, 0xE6, 0x91, 0x7A, 0x00 };
    public static byte[] MenuHook(int block) { return CallTo(MenuAt, block + MenuCode); }

    /// <summary>
    /// In the controls for controllers: "call 0x499120", its result is not used. The game asks for the quick save action
    /// only in the controls for the keyboard, so our code does the same here.
    /// </summary>
    public const int PadSaveAt = 0x423036, PadSaveOriginal = 0x499120;
    public static readonly byte[] PadSaveHookCode = { 0xE8, 0xE5, 0x60, 0x07, 0x00 };
    public static byte[] PadSaveHook(int block) { return CallTo(PadSaveAt, block + PadSaveCode); }

    const int Game = 0x7A7E90, Request = 0x416AC0, Pending = Game + 0x326, Files = 0x791AD0, Exists = 0x53FDE0;
    const int Count = 0x7AB3F4, Stride = 0x7AB3F8, List = 0x7AB404, High = 0x18E, Low = 0x18A;
    const int State = 0x7A0152, GameMenu = 0x7C65F0, MainMenu = 0x791BA9, Pause = 0x793D54;

    public static byte[] Hook(int block) { return CallTo(HookAt, block); }
    public static byte[] SaveHook(int block) { return CallTo(SaveAt, block + SaveCode); }
    static byte[] CallTo(int from, int to)
    {
        var p = new byte[5]; p[0] = 0xE8;
        BitConverter.GetBytes(to - (from + 5)).CopyTo(p, 1);
        return p;
    }

    public static byte[] Block(int at)
    {
        var b = new byte[Size];
        LoadPart(at).CopyTo(b, 0); SavePart(at, at + SaveCode).CopyTo(b, SaveCode); MenuPart(at, at + MenuCode).CopyTo(b, MenuCode); PadSavePart(at, at + PadSaveCode).CopyTo(b, PadSaveCode);
        LookValue(100).CopyTo(b, LookSpeed);
        return b;
    }

    /// <summary>Saves with the original routine, then checks that the new file is there.</summary>
    static byte[] SavePart(int block, int at)
    {
        var c = new Code(at);
        c.B(0xFF, 0x74, 0x24, 0x08, 0xFF, 0x74, 0x24, 0x08).Call(SaveOriginal);     // both arguments again
        c.B(0x85, 0xC0).Jump(0x84, "failed");
        c.B(0xA1).I(Count).B(0x48, 0x0F, 0xAF, 0x05).I(Stride).B(0x03, 0x05).I(List).B(0x8B, 0x00);     // a new save is the last entry
        c.B(0x83, 0xC0, 0x03, 0x50, 0xB9).I(Files).Call(Exists);
        c.B(0x85, 0xC0).Jump(0x84, "failed");
        c.B(0xFF, 0x05).I(block + Results).B(0xC2, 0x08, 0x00);
        c.Label("failed");
        c.B(0xFF, 0x05).I(block + Results + 4).B(0xC2, 0x08, 0x00);
        return c.Finish(Flag - SaveCode);
    }

    static byte[] PadSavePart(int block, int at)
    {
        var c = new Code(at);
        c.B(0x60, 0x6A, 27, 0x6A, 0x01, 0xB9).I(0x793B48).Call(0x4991E0);       // action 27 just pressed, controller mode?
        c.B(0x84, 0xC0).Jump(0x84, "out");
        c.B(0x6A, 0x00, 0x6A, 0x00, 0xB9).I(Game).Call(block + SaveCode);
        c.Label("out");
        c.B(0x61, 0xE9).I(PadSaveOriginal - (at + c.Length + 4));
        return c.Finish(Size - PadSaveCode);
    }

    static byte[] MenuPart(int block, int at)
    {
        var c = new Code(at);
        // the message box at 0x5BC000 to 0x5BE000 also has a button, but the level goes on behind it
        c.B(0x8B, 0x45, 0x04, 0x2D).I(0x5BC000).B(0x3D).I(0x2000).Jump(0x82, "skip");
        c.B(0xFF, 0x05).I(block + MenuCount);
        c.Label("skip");
        c.B(0xA1).I(0x7A91E6).B(0xC3);
        return c.Finish(PadSaveCode - MenuCode);
    }

    static byte[] LoadPart(int at)
    {
        var c = new Code(at);
        c.B(0x60);                                                              // pushad
        // a load is carried out at once by the original routine, so one frame later it is done
        c.B(0x83, 0x3D).I(at + Loading).B(0).Jump(0x84, "idle");
        c.B(0xC7, 0x05).I(at + Loading).I(0).B(0xFF, 0x05).I(at + Results + 8);
        c.Label("idle");
        c.B(0x83, 0x3D).I(at + Flag).B(0).Jump(0x84, "out");                    // flag not set
        c.B(0x83, 0x3D).I(at + Flag).B(2).Jump(0x84, "keep");                   // 2: Continue, stays until the game is ready
        c.B(0xC7, 0x05).I(at + Flag).I(0);
        c.Label("keep");
        // the same conditions under which the game lets the player open its menu
        c.B(0x80, 0x3D).I(GameMenu).B(0).Jump(0x85, "out");
        c.B(0x80, 0x3D).I(MainMenu).B(0).Jump(0x85, "out");
        c.B(0x83, 0x3D).I(Pause).B(2).Jump(0x84, "out");
        c.B(0xF6, 0x05).I(Pending).B(0x3F).Jump(0x85, "out");                   // a level is being loaded already
        c.B(0xA0).I(State);                                                     // 5, 12, 18: in a level
        c.B(0x3C, 0x0C).Jump(0x84, "level").B(0x3C, 0x05).Jump(0x84, "level").B(0x3C, 0x12).Jump(0x85, "out");
        c.Label("level");
        c.B(0x33, 0xFF, 0x33, 0xDB, 0x33, 0xED);                                // edi = best slot, ebx:ebp = its time
        c.B(0x8B, 0x35).I(Count);
        c.Label("loop");
        c.B(0x85, 0xF6).Jump(0x8E, "done");
        c.B(0x8D, 0x46, 0xFF, 0x0F, 0xAF, 0x05).I(Stride).B(0x03, 0x05).I(List).B(0x8B, 0x00);   // eax = entry
        c.B(0x85, 0xC0).Jump(0x84, "next");
        c.B(0x39, 0x98).I(High).Jump(0x82, "next").Jump(0x87, "newer");
        c.B(0x39, 0xA8).I(Low).Jump(0x86, "next");
        c.Label("newer");
        c.B(0x50, 0x8D, 0x48, 0x03, 0x51, 0xB9).I(Files).Call(Exists);          // skip entries whose file is gone
        c.B(0x8B, 0xC8, 0x58, 0x85, 0xC9).Jump(0x84, "next");
        c.B(0x8B, 0x98).I(High).B(0x8B, 0xA8).I(Low).B(0x8B, 0xFE);
        c.Label("next");
        c.B(0x4E).Jump(0, "loop");
        c.Label("done");
        c.B(0xC7, 0x05).I(at + Flag).I(0);
        c.B(0x85, 0xFF).Jump(0x85, "found");
        c.B(0xFF, 0x05).I(at + Results + 12).Jump(0, "out");
        c.Label("found");
        c.B(0x57, 0xB9).I(Game).Call(Request).B(0xA3).I(at + Loading);          // 1: accepted
        c.Label("out");
        c.B(0x61).Call(Original);                                               // popad, then the original routine
        c.B(0xA1).I(at + Mode).B(0xA3).I(ControlMode).B(0xC3);
        return c.Finish(SaveCode);
    }

    /// <summary>Just enough of an assembler for the code above.</summary>
    public class Code
    {
        readonly int at; readonly List<byte> m = new List<byte>();
        readonly Dictionary<string, int> labels = new Dictionary<string, int>(); readonly List<KeyValuePair<int, string>> open = new List<KeyValuePair<int, string>>();
        public Code(int at) { this.at = at; }
        public int Length { get { return m.Count; } }
        public Code B(params byte[] b) { m.AddRange(b); return this; }
        public Code I(int v) { m.AddRange(BitConverter.GetBytes(v)); return this; }
        public Code Call(int target) { m.Add(0xE8); return I(target - (at + m.Count + 4)); }
        public void Label(string n) { labels.Add(n, m.Count); }
        /// <summary>Condition: second byte of the long jump, 0 for always.</summary>
        public Code Jump(byte condition, string n)
        {
            if (condition == 0) m.Add(0xE9); else { m.Add(0x0F); m.Add(condition); }
            open.Add(new KeyValuePair<int, string>(m.Count, n));
            return I(0);
        }
        public byte[] Finish(int size)
        {
            if (m.Count > size) throw new InvalidOperationException("Quick load code is too long.");
            var b = new byte[size]; m.CopyTo(b);
            foreach (var o in open) BitConverter.GetBytes(labels[o.Value] - (o.Key + 4)).CopyTo(b, o.Key);
            return b;
        }
    }
}
