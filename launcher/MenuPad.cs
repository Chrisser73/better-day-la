using System;
using System.Collections.Generic;

/// <summary>
/// The menus of the PC version only know the keyboard and the mouse. While a menu is open the controller therefore
/// presses keys: D-pad and left stick the arrow keys, A Enter, B and Start Escape. No access to the game in here.
/// </summary>
public class MenuPad
{
    public const byte Enter = 0x0D, Escape = 0x1B, Left = 0x25, Up = 0x26, Right = 0x27, Down = 0x28;
    const int FirstRepeat = 400, Repeat = 130, Tap = 50;               // milliseconds
    readonly Action<byte, bool> key;                                    // key, true: pressed
    readonly HashSet<byte> held = new HashSet<byte>();
    bool menu, wait; byte arrow; long next, release;

    public MenuPad(Action<byte, bool> key) { this.key = key; }

    /// <summary>Returns what the game itself may see of the controller: nothing in menus, and no button that is still held from there.</summary>
    public PadState Update(PadState s, bool inMenu, long now)
    {
        if (s == null) { ReleaseAll(); wait = true; return null; }
        if (inMenu != menu) { ReleaseAll(); menu = inMenu; wait = true; arrow = 0; }
        if (wait && !Array.Exists(s.Down, d => d)) wait = false;
        if (!menu)
        {
            if (!wait) return s;
            return new PadState { LX = s.LX, LY = s.LY, RX = s.RX, RY = s.RY };
        }

        byte want = Direction(s);
        if (held.Contains(arrow) && now >= release) Set(arrow, false);
        if (want != arrow)
        {
            Set(arrow, false); arrow = want;
            if (want != 0 && !wait) { Set(want, true); release = now + Tap; next = now + FirstRepeat; }
        }
        else if (want != 0 && !wait && now >= next && !held.Contains(want)) { Set(want, true); release = now + Tap; next = now + Repeat; }
        Set(Enter, !wait && s.Down[(int)Btn.A]);
        Set(Escape, !wait && (s.Down[(int)Btn.B] || s.Down[(int)Btn.Start]));
        return null;
    }

    public void ReleaseAll() { foreach (byte k in new List<byte>(held)) Set(k, false); }

    void Set(byte k, bool on)
    {
        if (k == 0 || held.Contains(k) == on) return;
        if (on) held.Add(k); else held.Remove(k);
        key(k, on);
    }

    public static byte Direction(PadState s)
    {
        if (s.Down[(int)Btn.Up]) return Up; if (s.Down[(int)Btn.Down]) return Down;
        if (s.Down[(int)Btn.Left]) return Left; if (s.Down[(int)Btn.Right]) return Right;
        int x = s.LX - 32768, y = s.LY - 32768;
        if (Math.Max(Math.Abs(x), Math.Abs(y)) < 18000) return 0;
        return Math.Abs(y) >= Math.Abs(x) ? (y < 0 ? Up : Down) : (x < 0 ? Left : Right);
    }
}
