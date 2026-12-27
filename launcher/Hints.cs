using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Text;

/// <summary>Button pictures and hint texts in the game. Works on the player's own files, nothing is shipped with the launcher.</summary>
public static class Hints
{
    public const string Font = @"int8x6\font_small.dds", FontTable = @"font\font_small.fin";
    static readonly string[] Texts = {
        @"script\scenario\level1.dlg", @"script\scenario\level1.dlx", @"script\scenario\level1_de.dlg", @"script\scenario\level1_de.dlx",
        @"script\scenario\level8.dlg", @"script\scenario\level8.dlx", @"script\scenario\level8_de.dlg", @"script\scenario\level8_de.dlx",
        @"Resource\t_interf.txr", @"Resource\t_interfX.txr" };

    // The font has eight button pictures. Each one belongs to an action and shows the button assigned to it.
    static readonly string[] Role = { "Action", "Jump", "Attack", "AttackAlt", "JumpAlt", "Attack2", "Action2", "Action3" };
    static readonly char[] Sign = { '{', '|', '}', '\xAB', '\xB1', '\xB2', '\xB3', '\xBB' };

    // Keyboard and mouse as set in the game's table DEFAULTK.
    static readonly Dictionary<string, string> Keys = new Dictionary<string, string> {
        { "Action", "RIGHT MOUSE BUTTON" }, { "Jump", "SPACE" }, { "Attack", "LEFT MOUSE BUTTON" }, { "Attack2", "RIGHT MOUSE BUTTON" }, { "Action2", "E" }, { "Action3", "F" } };

    // original line, line with a controller, line with the keyboard
    static readonly string[][] Lines = {
        new[] { "Move with left and right thumbstick.", null, "Move with W, A, S, D. Look with the MOUSE." },
        new[] { "Pull right trigger or press } to ATTACK.", "Press <Attack> to ATTACK.", null },
        new[] { "Pull left trigger or press | to JUMP.", "Press <Jump> to JUMP.", null },
        new[] { "Press X BUTTON to SPEAK to characters with TALK ICON.", "Press <Action> to SPEAK to characters with TALK ICON.", null },
        new[] { "Press { to SPEAK to characters with TALK ICON.", "Press <Action> to SPEAK to characters with TALK ICON.", null },
        new[] { "Pull right trigger or press } to extinguish burning man.", "Press <Attack> to extinguish burning man.", null },
        new[] { "Pull right trigger or press } to heal injured woman.", "Press <Attack> to heal injured woman.", null },
        new[] { "Use { to ask others for DIRECTIONS.", "Use <Action> to ask others for DIRECTIONS.", null },
        new[] { "On fire? Use the fire extinguisher on yourself by clicking the right thumbstick.", "On fire? Use the fire extinguisher on yourself with <Attack2>.", null },
        new[] { "Use right thumbstick to move the tank turret", null, "Use the MOUSE to move the tank turret" },
        new[] { "Press RIGHT MOUSE BUTTON to SPEAK to characters with TALK ICON.", "Press <Action> to SPEAK to characters with TALK ICON.", null },
        new[] { "On fire? Use the fire extinguisher on yourself with RIGHT mouse button.", "On fire? Use the fire extinguisher on yourself with <Attack2>.", null },
        new[] { "Press White button to give BANDAGES to others.", "Press <Action2> to give BANDAGES to others.", null },
        new[] { "Press Black button to give TIRE IRON to others.", "Press <Action3> to give TIRE IRON to others.", null },
        new[] { "RIGHT CLICK for sniper zoom", "<Attack2> for sniper zoom", "RIGHT CLICK for sniper zoom" } };

    /// <summary>All files that have to change for this input, with their new content. Files that are missing or different are left out.</summary>
    public static Dictionary<string, byte[]> Build(string dir, PadConfig pad)
    {
        var d = new Dictionary<string, byte[]>();
        var raw = Encoding.GetEncoding(28591);
        bool signs = false;
        if (pad.Kind != PadKind.Keyboard && File.Exists(Path.Combine(dir, Font)) && File.Exists(Path.Combine(dir, FontTable)))
        {
            var font = DrawFont(Menus.Read(dir, Font), File.ReadAllBytes(Path.Combine(dir, FontTable)), pad);
            if (font != null) { d[Font] = font; signs = true; }
        }
        foreach (string f in Texts)
        {
            string p = Path.Combine(dir, f);
            if (!File.Exists(p)) continue;
            string old = raw.GetString(File.ReadAllBytes(p)), t = Translate(old, pad, signs);
            if (t != old) d[f] = raw.GetBytes(t);
        }
        return d;
    }

    public static string Translate(string text, PadConfig pad, bool signs)
    {
        var rows = text.Split('\n');
        for (int i = 0; i < rows.Length; i++)
        {
            string row = rows[i].TrimEnd('\r'), end = rows[i].Substring(row.Length);
            foreach (var l in Lines)
            {
                // dialogue files hold the bare line, the interface file has "109|RECRUIT|1|" in front
                if (row != l[0] && !(row.EndsWith("|" + l[0]) && row.Length > 0 && char.IsDigit(row[0]))) continue;
                string now = pad.Kind == PadKind.Keyboard ? l[2] ?? l[1] : l[1] ?? l[0];
                rows[i] = row.Substring(0, row.Length - l[0].Length) + Fill(now, pad, signs) + end;
                break;
            }
        }
        return string.Join("\n", rows);
    }

    static string Fill(string t, PadConfig pad, bool signs)
    {
        foreach (string id in new[] { "Attack2", "Attack", "Jump", "Action2", "Action3", "Action" })
        {
            if (t.IndexOf("<" + id + ">") < 0) continue;
            string v;
            if (pad.Kind == PadKind.Keyboard) v = Keys[id];
            else
            {
                v = One(id, pad, signs);
                string second = id == "Attack" || id == "Jump" ? One(id + "Alt", pad, signs) : "";
                v = v == "" ? second : second == "" ? v : v + " or " + second;
                if (v == "") v = "(not assigned)";
            }
            t = t.Replace("<" + id + ">", v);
        }
        return t;
    }

    static string One(string id, PadConfig pad, bool signs)
    {
        var b = pad.Map[id];
        return b == Btn.None ? "" : signs ? Sign[Array.IndexOf(Role, id)].ToString() : Pads.Label(pad.Kind, b);
    }

    /// <summary>DDS with 16 bits per pixel (ARGB 4444). Null if the font is not the one we know.</summary>
    public static byte[] DrawFont(byte[] dds, byte[] fin, PadConfig pad)
    {
        var sheet = Sheet.Load(dds); if (sheet == null || fin.Length < 48 || sheet.Width != 512 && sheet.Width != 1024) return null;
        int k = sheet.Width / 512, h = sheet.Height, w = sheet.Width;
        int first = BitConverter.ToInt16(fin, 32), count = BitConverter.ToInt16(fin, 44);
        for (int i = 0; i < Sign.Length; i++)
        {
            int at = 48 + (Sign[i] - first) * 14;
            if (Sign[i] - first >= count || at + 14 > fin.Length) return null;
            int x = BitConverter.ToInt16(fin, at + 2), y = BitConverter.ToInt16(fin, at + 4), cw = BitConverter.ToInt16(fin, at + 10), ch = BitConverter.ToInt16(fin, at + 12);
            x *= k; y *= k; cw *= k; ch *= k;
            if (cw < 20 || ch < 20 || x < 0 || y < 0 || x + cw > w || y + ch > h) return null;
            using (var b = new Bitmap(cw, ch, PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(b)) Icons.Draw(g, pad.Kind, pad.Map[Role[i]], new RectangleF(0, 0, cw, ch));
                sheet.Paste(b, x, y);
            }
        }
        return sheet.Dds;
    }
}
