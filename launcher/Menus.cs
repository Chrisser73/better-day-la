using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

/// <summary>
/// Menus, texts and faces in twice the size. The HD pack brings them in a folder of their own, because the game takes all places in these
/// pictures from their size in pixels: for one session they take the place of the originals, and the game is told half their size.
/// </summary>
public static class Menus
{
    public const string Folder = "int8x6", HdFolder = "int8x6-hd";
    /// <summary>Is the pack in the game folder?</summary>
    public static bool Installed(string dir) { string hd = Path.Combine(dir, HdFolder); return Directory.Exists(hd) && Directory.GetFiles(hd, "*.dds").Length > 0; }

    /// <summary>The larger picture if there is one, or the one of the game.</summary>
    public static byte[] Read(string dir, string file)
    {
        string hd = Path.Combine(dir, HdFolder, Path.GetFileName(file));
        return File.ReadAllBytes(File.Exists(hd) && Fits(hd, Path.Combine(dir, file)) ? hd : Path.Combine(dir, file));
    }

    /// <summary>Exactly twice as wide and high as the original?</summary>
    static bool Fits(string hd, string old) { int w, h, w2, h2; return File.Exists(old) && Measure(hd, out w2, out h2) && Measure(old, out w, out h) && w2 == 2 * w && h2 == 2 * h; }
    static bool Measure(string file, out int w, out int h)
    {
        var b = new byte[20]; w = h = 0;
        using (var s = File.OpenRead(file)) if (s.Read(b, 0, 20) < 20 || BitConverter.ToInt32(b, 0) != 0x20534444) return false;
        h = BitConverter.ToInt32(b, 12); w = BitConverter.ToInt32(b, 16); return true;
    }

    static IEnumerable<string> Files(string dir)
    {
        string hd = Path.Combine(dir, HdFolder); if (!Directory.Exists(hd)) yield break;
        foreach (string f in Directory.GetFiles(hd, "*.dds")) if (Fits(f, Path.Combine(dir, Folder, Path.GetFileName(f)))) yield return Path.GetFileName(f);
    }

    public static void Add(string dir, IDictionary<string, byte[]> files)
    {
        foreach (string f in Files(dir)) { string to = Folder + "\\" + f; if (!files.ContainsKey(to)) files[to] = File.ReadAllBytes(Path.Combine(dir, HdFolder, f)); }
    }

    /// <summary>Names without ending, and how wide the larger pictures are.</summary>
    public static Dictionary<string, int> Widths(string dir)
    {
        var d = new Dictionary<string, int>(); int w, h;
        foreach (string f in Files(dir)) if (Measure(Path.Combine(dir, HdFolder, f), out w, out h)) d[Path.GetFileNameWithoutExtension(f).ToLowerInvariant()] = w;
        return d;
    }

    /// <summary>A texture (esi) gets its size: "mov [esi+0x3C], dx; mov edx, [ebp+0x18]". dx is the width, ax the height, the name is at esi+0x18.</summary>
    public const int SizeAt = 0x59645D, Size = 0x1000;
    public static readonly byte[] SizeBytes = { 0x66, 0x89, 0x56, 0x3C, 0x8B, 0x55, 0x18 };
    const int List = 0x200, Entry = 32, Width = 30;
    public static byte[] SizeHook(int block) { var b = new byte[] { 0xE8, 0, 0, 0, 0, 0x90, 0x90 }; BitConverter.GetBytes(block - (SizeAt + 5)).CopyTo(b, 1); return b; }

    public static byte[] Block(int at, IDictionary<string, int> widths)
    {
        var b = new byte[Size]; int n = 0;
        foreach (var w in widths)
        {
            if (w.Key.Length >= Width || List + (n + 2) * Entry > Size) continue;
            var name = Encoding.ASCII.GetBytes(w.Key); for (int i = 0; i < name.Length; i++) b[List + n * Entry + i] = (byte)(name[i] | 0x20);
            BitConverter.GetBytes((short)w.Value).CopyTo(b, List + n++ * Entry + Width);
        }
        var c = new QuickLoad.Code(at);
        c.B(0x60, 0x8D, 0x5E, 0x18, 0x8B, 0xFB);                                // ebx = name without folders
        c.Label("scan"); c.B(0x8A, 0x0F, 0x47, 0x80, 0xF9, 0x5C).Jump(0x85, "plain").B(0x8B, 0xDF); c.Label("plain"); c.B(0x84, 0xC9).Jump(0x85, "scan");
        c.B(0xBF).I(at + List);
        c.Label("entry"); c.B(0x80, 0x3F, 0x00).Jump(0x84, "out").B(0x33, 0xD2);
        c.Label("letter"); c.B(0x8A, 0x0C, 0x13, 0x84, 0xC9).Jump(0x84, "end").B(0x80, 0xF9, 0x2E).Jump(0x84, "end");
        c.B(0x80, 0xC9, 0x20, 0x3A, 0x0C, 0x17).Jump(0x85, "next").B(0x42).Jump(0, "letter");
        c.Label("end"); c.B(0x80, 0x3C, 0x17, 0x00).Jump(0x85, "next");
        c.B(0x66, 0x8B, 0x4C, 0x24, 0x14, 0x66, 0x3B, 0x4F, Width).Jump(0x85, "out").B(0x66, 0xD1, 0x6C, 0x24, 0x14, 0x66, 0xD1, 0x6C, 0x24, 0x1C).Jump(0, "out");
        c.Label("next"); c.B(0x83, 0xC7, Entry).Jump(0, "entry");
        c.Label("out"); c.B(0x61).B(SizeBytes).B(0xC3);
        c.Finish(List).CopyTo(b, 0); return b;
    }
}

/// <summary>
/// The pages of the game's menus open with the first item as the current one, but do not show that when the mouse pointer is off.
/// The first press of a key then went on to the second item. With this it only highlights the first one.
/// </summary>
public static class FirstItem
{
    public const int Size = 0x800, Stride = 0x34A; const int Room = 0xC0;
    /// <summary>A 1 here lets the open page switch to keys once, which takes the mouse pointer away. Only the game itself can do that.</summary>
    public const int ToKeys = 0x7F0; const int KeysNow = 0x5410C0, Input = 0x7A9090;

    /// <summary>Not 0: the pages do not notice the mouse. A window that is moved counts as a movement for the game, and the item under the invisible pointer would be marked.</summary>
    public const int Quiet = 0x7F4, WayX = 0x7A90BC, WayY = 0x7A90C0; const int ReadX = 0x700, ReadY = 0x730, TestX = 0x760;
    /// <summary>Where the pages ask how far the mouse has moved: "mov ecx, [x]" and "mov ecx, [y]". The list of the saved games has "cmp [x], edi" for the first one.</summary>
    public static readonly int[] AskX = { 0x5C6100, 0x5C8100, 0x5C9422, 0x5CCB11, 0x5CBDAB, 0x5CDC76, 0x5D5A7C }, AskY = { 0x5C610D, 0x5C810D, 0x5C942E, 0x5CCB1E, 0x5CBDB5, 0x5CDC80, 0x5D5A86, 0x5C395C };
    public const int AskList = 0x5C3954;
    public static readonly byte[] AskXBytes = { 0x8B, 0x0D, 0xBC, 0x90, 0x7A, 0 }, AskYBytes = { 0x8B, 0x0D, 0xC0, 0x90, 0x7A, 0 }, AskListBytes = { 0x39, 0x3D, 0xBC, 0x90, 0x7A, 0 };
    public static byte[] AskHook(int block, int from) { return Ask(from, block + (from == AskList ? TestX : Array.IndexOf(AskX, from) >= 0 ? ReadX : ReadY)); }
    static byte[] Ask(int from, int to) { var b = new byte[] { 0xE8, 0, 0, 0, 0, 0x90 }; BitConverter.GetBytes(to - (from + 5)).CopyTo(b, 1); return b; }
    static byte[] Way(int at, int quiet, byte[] ask, params byte[] none)
    {
        var c = new QuickLoad.Code(at); c.B(0x83, 0x3D).I(quiet).B(0).Jump(0x85, "quiet").B(ask).B(0xC3); c.Label("quiet"); c.B(none).B(0xC3); return c.Finish(0x30);
    }

    /// <summary>At: where a page asks for its keys. Bytes: what is there. The number of the current item and the mark of item 0 are given from Base.</summary>
    public class Page { public string Name; public int At, Index, Mark, First, End, Skip; public byte Base; public bool Word, LocalKey; public byte[] Bytes; }
    const byte Ebx = 3, Esi = 6;
    public static readonly Page[] Pages =
    {
        new Page { Name = "in the game", At = 0x5C6147, Base = Esi, Index = 0x316F, Mark = 0x738, First = 1, Word = true, Skip = 0x5C61A3, End = 0x5C6222, Bytes = new byte[] { 0x84, 0xC0, 0x74, 0x58, 0x66, 0x8B, 0x86, 0x6F, 0x31, 0, 0 } },
        new Page { Name = "second", At = 0x5C8147, Base = Esi, Index = 0x13D9, Mark = 0xA8, Word = true, Skip = 0x5C81A2, End = 0x5C8221, Bytes = new byte[] { 0x84, 0xC0, 0x74, 0x57, 0x66, 0x8B, 0x86, 0xD9, 0x13, 0, 0 } },
        new Page { Name = "options", At = 0x5C9464, Base = Esi, Index = 0x2447, Mark = 0xA4, Word = true, Skip = 0x5C94BF, End = 0x5C9538, Bytes = new byte[] { 0x84, 0xC0, 0x74, 0x57, 0x66, 0x8B, 0x86, 0x47, 0x24, 0, 0 } },
        new Page { Name = "six items", At = 0x5CCB5D, Base = Ebx, Index = 0x0B, Mark = 0xAB, Word = true, LocalKey = true, Skip = 0x5CCBAF, End = 0x5CCC21, Bytes = new byte[] { 0x84, 0xC0, 0x74, 0x4E, 0x66, 0x8B, 0x43, 0x0B } },
        new Page { Name = "five items", At = 0x5CDCB5, Base = Esi, Index = 0x107F, Mark = 0x98, Skip = 0x5CDCBB, End = 0x5CDDC1, Bytes = new byte[] { 0x84, 0xC0, 0x75, 0x08, 0x84, 0xDB } },
        new Page { Name = "three side by side", At = 0x5CBDEF, Base = Ebx, Index = 0x9EB, Mark = 0x98, LocalKey = true, Skip = 0x5CBE46, End = 0x5CBEC1, Bytes = new byte[] { 0x84, 0xC0, 0x74, 0x53, 0x8B, 0x83, 0xEB, 0x09, 0, 0 } },
        new Page { Name = "two side by side", At = 0x5D5ABB, Base = Esi, Index = 0x6B1, Mark = 0xA8, Word = true, Skip = 0x5D5B16, End = 0x5D5B95, Bytes = new byte[] { 0x84, 0xC0, 0x74, 0x57, 0x66, 0x8B, 0x86, 0xB1, 0x06, 0, 0 } },
    };
    /// <summary>The saved games are a list of their own: [ebx+0x15] has the places of the entries, [ebx+0xA64] the number of the current one from 1.</summary>
    public const int ListAt = 0x5C39B9; const int ListSkip = 0x5C3B5C, ListEnd = 0x5C3AD3;
    public static readonly byte[] ListBytes = { 0x84, 0xD2, 0x0F, 0x84, 0x9B, 0x01, 0, 0 };

    /// <summary>Jump into the block, for page number i. After the last page comes the list.</summary>
    public static byte[] Hook(int block, int i)
    {
        int from = i < Pages.Length ? Pages[i].At : ListAt; var b = new byte[] { 0xE9, 0, 0, 0, 0 };
        BitConverter.GetBytes(block + i * Room - (from + 5)).CopyTo(b, 1); return b;
    }

    public static byte[] Block(int at)
    {
        var b = new byte[Size];
        for (int i = 0; i < Pages.Length; i++) Part(Pages[i], at + i * Room, at + ToKeys).CopyTo(b, i * Room);
        List(at + Pages.Length * Room, at + ToKeys).CopyTo(b, Pages.Length * Room);
        Way(at + ReadX, at + Quiet, AskXBytes, 0x33, 0xC9).CopyTo(b, ReadX); Way(at + ReadY, at + Quiet, AskYBytes, 0x33, 0xC9).CopyTo(b, ReadY); Way(at + TestX, at + Quiet, AskListBytes, 0x3B, 0xC0).CopyTo(b, TestX); return b;
    }

    static void Go(QuickLoad.Code c, int at, int target) { c.B(0xE9).I(target - (at + c.Length + 4)); }

    static void Switch(QuickLoad.Code c, int request)
    {
        c.B(0x83, 0x3D).I(request).B(0).Jump(0x84, "keys").B(0xC7, 0x05).I(request).I(0);
        c.B(0x60, 0xB9).I(Input).Call(KeysNow).B(0x61); c.Label("keys");
    }

    static byte[] Part(Page p, int at, int request)
    {
        var c = new QuickLoad.Code(at); byte r = p.Base; Switch(c, request);
        c.B(0x84, 0xC0).Jump(0x85, "key");                                      // up or left
        if (p.LocalKey) c.B(0x80, 0x7D, 0xFF, 0x00); else c.B(0x84, 0xDB);      // down or right
        c.Jump(0x84, "old");
        c.Label("key");
        if (p.Word) c.B(0x0F, 0xBF, (byte)(0x88 | r)).I(p.Index); else c.B(0x8B, (byte)(0x88 | r)).I(p.Index);
        c.B(0x69, 0xC9).I(Stride);                                              // ecx = current item * Stride
        c.B(0x80, 0xBC, (byte)(0x08 | r)).I(p.Mark).B(0).Jump(0x85, "old");
        if (p.Word) c.B(0x66, 0xC7, (byte)(0x80 | r)).I(p.Index).B((byte)p.First, 0); else c.B(0xC7, (byte)(0x80 | r)).I(p.Index).I(p.First);
        c.B(0xC6, (byte)(0x80 | r)).I(p.Mark + p.First * Stride).B(1); Go(c, at, p.End);
        c.Label("old"); c.B(0x84, 0xC0);
        if (p.Bytes[2] == 0x75) { c.Jump(0x85, "on").B(0x84, 0xDB); Go(c, at, p.Skip); c.Label("on"); Go(c, at, p.At + 12); }     // both keys share the rest, the jump after "test bl, bl" is still there
        else
        {
            c.Jump(0x85, "on"); Go(c, at, p.Skip); c.Label("on");
            for (int i = 4; i < p.Bytes.Length; i++) c.B(p.Bytes[i]);
            Go(c, at, p.At + p.Bytes.Length);
        }
        return c.Finish(Room);
    }

    static byte[] List(int at, int request)
    {
        var c = new QuickLoad.Code(at); Switch(c, request);
        c.B(0x84, 0xD2).Jump(0x85, "key").B(0x80, 0x7D, 0xF3, 0x00).Jump(0x84, "old");
        c.Label("key"); c.B(0x50, 0x51, 0x8B, 0x83).I(0xA64).B(0x8B, 0x4B, 0x15);
        c.B(0x83, 0xF8, 0x01).Jump(0x8C, "none").B(0x3B, 0x41, 0x0C).Jump(0x8F, "none");
        c.B(0x48, 0x0F, 0xAF, 0x41, 0x10, 0x03, 0x41, 0x1C, 0x8B, 0x00);        // eax = the entry
        c.B(0x80, 0xB8).I(0x8B).B(0).Jump(0x85, "none").B(0x80, 0xB8).I(0x3D5).B(0).Jump(0x85, "none");     // its name and its second button
        c.B(0xC6, 0x80).I(0x8B).B(1).B(0xC7, 0x83).I(0xA68).I(1).B(0x59, 0x58); Go(c, at, ListEnd);
        c.Label("none"); c.B(0x59, 0x58);
        c.Label("old"); c.B(0x84, 0xD2).Jump(0x85, "on"); Go(c, at, ListSkip); c.Label("on"); Go(c, at, ListAt + ListBytes.Length);
        return c.Finish(Room);
    }
}
