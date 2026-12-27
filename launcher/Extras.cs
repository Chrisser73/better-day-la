using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

/// <summary>
/// The "Experimental" section: other looks for the player and the open hotel. Returns changed game files for the length of one
/// session, GameFiles swaps them in and puts the originals back afterwards.
/// </summary>
public static class Extras
{
    const string Units = "unit\\unit.res", Hotel = "map\\lv7_hotelw\\lv7_hotel.pla", Player = "ANTHONY";
    static readonly Encoding Raw = Encoding.GetEncoding(28591);

    public class Look
    {
        public string Id, Name, Body, Head;
        public Look(string id, string name, string body, string head = null) { Id = id; Name = name; Body = body; Head = head; }
    }

    /// <summary>The first one is the game as it is. Without a head model the head is part of the body.</summary>
    public static readonly Look[] Looks = {
        new Look("anthony", "Anthony (default)", null), new Look("skeleton", "Skeleton (special)", null), new Look("zombie", "Zombie (special)", null),
        new Look("beverly", "Beverly", "BEVERLY.am1", "BEVERLY_H.am1"), new Look("juan", "Juan", "JUAN.am1", "JUAN_H.am1"),
        new Look("sergeant", "Sergeant", "SERGEANT.am1", "SERGEANT_H.am1"), new Look("robber", "Robber", "robberguard.am1"),
        new Look("fireman", "Fireman", "fireman.am1"), new Look("nurse", "Nurse", "nurse01_01.am1"),
        new Look("cosplayer", "Cosplayer", "cosplayer2_01.am1"), new Look("bodybuilder", "Bodybuilder", "bodybuilder01_01.am1"),
        new Look("wacman", "Wac Man", "wacman01_01.am1") };

    public static int IndexOf(string id) { return Math.Max(0, Array.FindIndex(Looks, l => l.Id == id)); }

    /// <summary>The zombie is Anthony with green skin. Walk and attacks come from the game, which has them for the infected player.</summary>
    public static bool IsZombie(Settings s) { return s.PlayAs == "zombie"; }

    public static void Add(string dir, Settings s, IDictionary<string, byte[]> files)
    {
        var look = Looks[IndexOf(s.PlayAs)];
        if (look.Id == "skeleton")
        {
            // the second body is the one of the cutscenes
            foreach (string f in new[] { "unit\\anthony.AM1", "unit\\anthonyc.AM1" }) files[f] = Bones.Body(File.ReadAllBytes(Path.Combine(dir, f)));
            files["unit\\anthony_h.AM1"] = Bones.Head(File.ReadAllBytes(Path.Combine(dir, "unit\\anthony_h.AM1")));
            files["texture\\unit\\aw_body.dds"] = Resource("skeleton_body.dds");
            files["texture\\unit\\aw_head.dds"] = Resource("skeleton_head.dds");
        }
        if (IsZombie(s))
            foreach (string f in new[] { "texture\\unit\\aw_body.dds", "texture\\unit\\aw_head.dds" }) files[f] = Pictures.Zombie(File.ReadAllBytes(Path.Combine(dir, f)));
        Menus.Add(dir, files);
        if (File.Exists(Path.Combine(dir, Pictures.Menu))) { var logo = Pictures.MenuLogo(Menus.Read(dir, Pictures.Menu)); if (logo != null) files[Pictures.Menu] = logo; }
        if ((look.Id == "skeleton" || IsZombie(s)) && File.Exists(Path.Combine(dir, Faces.File))) { var faces = Faces.Change(Menus.Read(dir, Faces.File), look.Id == "skeleton"); if (faces != null) files[Faces.File] = faces; }
        if (look.Body != null) files[Units] = PlayAs(File.ReadAllBytes(Path.Combine(dir, Units)), look);
        if (s.HotelFix) files[Hotel] = Raw.GetBytes(OpenHotel(Raw.GetString(File.ReadAllBytes(Path.Combine(dir, Hotel)))));
    }

    static byte[] Resource(string name)
    {
        using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name)) { var b = new byte[s.Length]; s.Read(b, 0, b.Length); return b; }
    }

    /// <summary>
    /// unit.res: number of characters, a table of names (34 bytes) and positions, then one text for each. Only the model in the player's
    /// text changes, the animations stay his. The length stays the same, so that all positions remain valid.
    /// </summary>
    public static byte[] PlayAs(byte[] res, Look look)
    {
        const int Entry = 38, NameSize = 34;
        int n = BitConverter.ToInt32(res, 0), start = -1, end = res.Length;
        for (int i = 0; i < n && 4 + (i + 1) * Entry <= res.Length; i++)
            if (Raw.GetString(res, 4 + i * Entry, NameSize).Split('\0')[0] == Player) start = BitConverter.ToInt32(res, 4 + i * Entry + NameSize);
        for (int i = 0; i < n && start >= 0; i++) { int o = BitConverter.ToInt32(res, 4 + i * Entry + NameSize); if (o > start && o < end) end = o; }
        if (start < 0) throw new InvalidDataException("The player is missing in unit.res.");
        string old = Raw.GetString(res, start, end - start), t = Regex.Replace(old, @"(?m)^(Model[ \t]*:[ \t]*)[^\r\n]*", "${1}" + look.Body);
        t = look.Head != null ? Regex.Replace(t, @"(?m)^(HEADMODEL[ \t]*:[ \t]*)[^\r\n]*", "${1}" + look.Head) : Regex.Replace(t, @"(?m)^HEADMODEL[^\n]*\n", "");
        t = Regex.Replace(t, @"(?m)^(\w+)[ \t]+:[ \t]+", "$1 : ");                      // makes room for longer names
        if (t.Length > old.Length || t.IndexOf(look.Body, StringComparison.Ordinal) < 0) throw new InvalidDataException("The player in unit.res looks different than expected.");
        var b = (byte[])res.Clone();
        Raw.GetBytes(t.PadRight(old.Length, '\n')).CopyTo(b, start);
        return b;
    }

    /// <summary>
    /// Level 7: opens the hotel, which the game leaves closed. Idea: mod 466539 by anthonywilliams on GameBanana, no file of it is used.
    /// The mission script puts the player at hotel_out. That point moves inside the hotel, and four level borders go away.
    /// </summary>
    public static string OpenHotel(string t)
    {
        t = Block(t, "hotel_out", b => Value(Value(Value(Value(b, "X", "26900.00"), "Y", "23160.00"), "Z", "0.00"), "HD", "180.00"));
        foreach (string n in new[] { "m1_hotel_border", "m2_hotel_border", "m4_hotel_border", "m3_office_border" }) t = Block(t, n, b => "");
        return t;
    }

    static string Block(string t, string place, Func<string, string> change)
    {
        var m = Regex.Match(t, @"CreatePlace\s*\{\s*PLACE_NAME:" + place + @";[^}]*\}(\r\n)?");
        if (!m.Success) throw new InvalidDataException(place + " is missing in lv7_hotel.pla.");
        return t.Substring(0, m.Index) + change(m.Value) + t.Substring(m.Index + m.Length);
    }

    static string Value(string b, string key, string v) { return Regex.Replace(b, @"(?m)^(\s*" + key + @":)[^;]*;", "${1}" + v + ";"); }
}
