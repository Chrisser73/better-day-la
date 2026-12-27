using System;
using System.Collections.Generic;

/// <summary>
/// A stand-in for a DirectInput controller inside the game. The game keeps its own code for controllers: it asks this
/// device for its state, and the launcher writes that state from SDL3 into the block. The block has to be executable.
/// </summary>
public static class Bridge
{
    public const int Size = 0x500, Code = 0, Buffer = 0x300, BufferSize = 0x110;
    /// <summary>Behind the buffer: the extra buttons as the launcher writes them, then as of the last and the previous poll.</summary>
    const int Extra = Buffer + BufferSize, Extras = 8, Now = Extra + 8, Before = Extra + 16;
    public const int LiveSize = BufferSize + Extras;
    const int Button = 0x40, GetState = 0xB0, Ret4 = 0x80, Ret8 = 0x90, Ret12 = 0xA0, Table = 0x100, Device = 0x200, Descriptor = 0x210, DescriptorSize = 0xCA;

    /// <summary>In the game: the call that looks for DirectInput controllers (16 bytes).</summary>
    public const int EnumAt = 0x540F0C;
    public static readonly byte[] EnumCode = { 0x6A, 0x01, 0x56, 0x68, 0x10, 0x3E, 0x54, 0x00, 0x8B, 0x08, 0x6A, 0x04, 0x50, 0xFF, 0x51, 0x10 };

    /// <summary>Replaces the search: with a controller by a call that fills in ours, with the keyboard by nothing.</summary>
    public static byte[] EnumPatch(int block)
    {
        var p = new byte[16];
        for (int i = 0; i < 16; i++) p[i] = 0x90;
        if (block != 0) { p[0] = 0xE8; BitConverter.GetBytes(block + Code - (EnumAt + 5)).CopyTo(p, 1); }
        return p;
    }

    /// <summary>
    /// In the game: "is button n down" (ecx: state of the controller, the current or the previous one). Its table ends at 18,
    /// numbers from 0x41 on are answered from our block. The routine gets the number minus 1.
    /// </summary>
    public const int ButtonAt = 0x544090, PreviousState = 0x7A92D2;
    public static readonly byte[] ButtonCode = { 0x55, 0x8B, 0xEC, 0x8B, 0x11 };
    public static byte[] ButtonHook(int block)
    {
        var p = new byte[5]; p[0] = 0xE9; Int(p, 1, block + Button - (ButtonAt + 5));
        return p;
    }

    public static byte[] Block(int at)
    {
        var m = new byte[Size];
        // ebx points to the game's first controller entry: copy the prepared one there
        Put(m, Code, 0x60, 0x8B, 0xFB, 0xBE, at + Descriptor, 0xB9, DescriptorSize, 0xFC, 0xF3, 0xA4, 0x61, 0xC3);
        // GetDeviceState(this, size, target)
        Put(m, GetState, 0x56, 0x57, 0x8B, 0x7C, 0x24, 0x14, 0xBE, at + Buffer, 0xB9, BufferSize / 4, 0xFC, 0xF3, 0xA5,
            0xA1, at + Now, 0xA3, at + Before, 0xA1, at + Now + 4, 0xA3, at + Before + 4, 0xA1, at + Extra, 0xA3, at + Now, 0xA1, at + Extra + 4, 0xA3, at + Now + 4,
            0x33, 0xC0, 0x5F, 0x5E, 0xC2, 0x0C, 0x00);
        // eax = number - 0x41; below 8: ours, else on with the original
        new byte[] { 0x8B, 0x44, 0x24, 0x04, 0x83, 0xE8, 0x40, 0x83, 0xF8, Extras, 0x73, 0x19, 0x81, 0xF9, 0, 0, 0, 0, 0x72, 0x08,
            0x8A, 0x80, 0, 0, 0, 0, 0xEB, 0x06, 0x8A, 0x80, 0, 0, 0, 0, 0xC2, 0x04, 0x00, 0x55, 0x8B, 0xEC, 0x8B, 0x11, 0xE9 }.CopyTo(m, Button);
        Int(m, Button + 14, PreviousState); Int(m, Button + 22, at + Before); Int(m, Button + 30, at + Now); Int(m, Button + 43, ButtonAt + 5 - (at + Button + 47));
        Put(m, Ret4, 0x33, 0xC0, 0xC2, 0x04, 0x00); Put(m, Ret8, 0x33, 0xC0, 0xC2, 0x08, 0x00); Put(m, Ret12, 0x33, 0xC0, 0xC2, 0x0C, 0x00);
        for (int i = 0; i < 32; i++) Int(m, Table + i * 4, at + Ret4);      // AddRef, Release, Acquire, Unacquire, Poll
        Int(m, Table + 0x18, at + Ret12); Int(m, Table + 0x24, at + GetState); Int(m, Table + 0x2C, at + Ret8); Int(m, Table + 0x34, at + Ret12);
        Int(m, Device, at + Table);

        int d = Descriptor;
        Int(m, d, at + Device); m[d + 8] = 10; m[d + 9] = 12;
        for (int i = 0; i < 10; i++) { Int(m, d + 0x0A + i * 4, i * 4); Int(m, d + 0x62 + i * 4, i < 4 ? -32768 : 0); Int(m, d + 0x8A + i * 4, i < 4 ? 32767 : i < 6 ? 65535 : 1000); }      // the camera divides by these limits: never 0 for a stick
        for (int i = 0; i < 12; i++) Int(m, d + 0x32 + i * 4, 0x30 + i);
        for (int i = 0; i < 6; i++) m[d + 0xB2 + i] = (byte)Math.Min(i + 1, 5);                     // sticks, then the D-pad twice (X, Y)
        for (int i = 0; i < 12; i++) m[d + 0xB8 + Pads.GameNumber[i] - 1] = (byte)-(i + 1);         // negative: button
        for (int i = 0; i < 4; i++) m[d + 0xB8 + Pads.GameNumber[12 + i] - 1] = (byte)(7 + i);      // positive: axis
        State(new PadState(), false).CopyTo(m, Buffer);
        return m;
    }

    public static byte[] State(PadState s, bool swapSticks)
    {
        var b = new byte[LiveSize];
        for (int i = 16; i < Pads.Buttons; i++) b[BufferSize + i - 16] = (byte)(s.Down[i] ? 1 : 0);
        int[] axes = swapSticks ? new[] { s.RX, s.RY, s.LX, s.LY } : new[] { s.LX, s.LY, s.RX, s.RY };
        for (int i = 0; i < 4; i++) Int(b, i * 4, axes[i] - 32768);
        int x = (s.Down[(int)Btn.Right] ? 1 : 0) - (s.Down[(int)Btn.Left] ? 1 : 0), y = (s.Down[(int)Btn.Down] ? 1 : 0) - (s.Down[(int)Btn.Up] ? 1 : 0);
        int[] pov = { 31500, 0, 4500, 27000, -1, 9000, 22500, 18000, 13500 };
        Int(b, 16, pov[(y + 1) * 3 + x + 1]);
        for (int i = 0; i < 4; i++) Int(b, 24 + i * 4, s.Down[12 + i] ? 1000 : 0);
        for (int i = 0; i < 12; i++) b[0x30 + i] = (byte)(s.Down[i] ? 0x80 : 0);
        return b;
    }

    /// <summary>Small values are bytes, operands that follow 0xBE, 0xB9, 0xA1 and 0xA3 are 32 bits wide.</summary>
    static void Put(byte[] m, int at, params int[] code)
    {
        bool wide = false;
        foreach (int c in code)
        {
            if (wide) { Int(m, at, c); at += 4; wide = false; continue; }
            m[at++] = (byte)c; wide = c == 0xBE || c == 0xB9 || c == 0xA1 || c == 0xA3;
        }
    }

    static void Int(byte[] m, int at, int v) { BitConverter.GetBytes(v).CopyTo(m, at); }
}
