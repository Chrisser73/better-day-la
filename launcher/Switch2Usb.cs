using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;

/// <summary>
/// Switch 2 Pro controller over USB. SDL 3.4.22 for Windows cannot read it, so this talks to it directly:
/// commands go to interface 1 (WinUSB), button reports come from interface 0 (HID) once the start command was sent.
/// Only commands that the controller forgets when it is unplugged are used, nothing is written to its memory.
/// Protocol: SDL_hidapi_switch2.c and github.com/ndeadly/switch2_controller_research.
/// </summary>
public static class Switch2Usb
{
    const string Id = "vid_057e&pid_2069";
    static Guid winUsb = new Guid("dee824ef-729b-4a0e-9c14-b7117d33a817"), hid = new Guid("4d1e55b2-f16f-11cf-88cb-001111000030");
    static Thread thread; static volatile bool stop, alive; static volatile byte[] report; static int retryAt;
    /// <summary>Neutral, up and down travel for LX, LY, RX, RY. Usual values until the controller's own have been read.</summary>
    static volatile int[] calibration = Usual();
    /// <summary>Last problem, for diagnosis.</summary>
    public static volatile string Error;

    public static int[] Usual() { return new[] { 2048, 1500, 1500, 2048, 1500, 1500, 2048, 1500, 1500, 2048, 1500, 1500 }; }
    public static bool Present { get { return Find(ref hid, "&mi_00") != null; } }

    /// <summary>Current state, neutral until the first report has arrived. Null if the controller is gone.</summary>
    public static PadState Read()
    {
        if (!alive)
        {
            if (thread != null && Environment.TickCount - retryAt < 0) return null;
            if (!Present) return null;
            Close();
            retryAt = Environment.TickCount + 1500; stop = false; report = null; alive = true;
            thread = new Thread(Run) { IsBackground = true, Name = "Switch 2 Pro" }; thread.Start();
        }
        var r = report;
        return r == null ? new PadState() : Parse(r, calibration);
    }

    public static void Close()
    {
        stop = true;
        if (thread != null) thread.Join(3000);
        thread = null; alive = false; report = null;
    }

    /// <summary>Report 9: number, counter, battery, three bytes of buttons, two sticks with 12 bits per axis.</summary>
    public static PadState Parse(byte[] r, int[] cal)
    {
        var s = new PadState();
        // bits 0 to 7 of byte 3, 4 and 5
        var map = new[] { Btn.B, Btn.A, Btn.Y, Btn.X, Btn.RB, Btn.RT, Btn.Start, Btn.R3, Btn.Down, Btn.Right, Btn.Left, Btn.Up, Btn.LB, Btn.LT, Btn.Back, Btn.L3, Btn.Guide, Btn.Misc, Btn.GR, Btn.GL, Btn.C };
        for (int i = 0; i < map.Length; i++) s.Down[(int)map[i]] = (r[3 + i / 8] >> i % 8 & 1) != 0;
        s.LX = Axis(Low(r, 6), cal, 0, 1); s.LY = Axis(High(r, 6), cal, 3, -1);
        s.RX = Axis(Low(r, 9), cal, 6, 1); s.RY = Axis(High(r, 9), cal, 9, -1);
        return s;
    }

    static int Low(byte[] d, int i) { return d[i] | (d[i + 1] & 15) << 8; }
    static int High(byte[] d, int i) { return d[i + 1] >> 4 | d[i + 2] << 4; }
    static int Axis(int raw, int[] c, int i, int sign)
    {
        int v = raw - c[i]; double f = (double)v / (v < 0 ? c[i + 2] : c[i + 1]);
        return Math.Max(0, Math.Min(65535, 32768 + (int)(sign * f * 32767)));
    }

    /// <summary>Nine bytes from the controller: neutral, travel up, travel down, each for X and Y. False if they are empty or make no sense.</summary>
    public static bool Calibrate(byte[] d, int at, int[] cal, int first)
    {
        var v = new[] { Low(d, at), Low(d, at + 3), Low(d, at + 6), High(d, at), High(d, at + 3), High(d, at + 6) };
        for (int i = 0; i < 6; i++) if (i % 3 == 0 ? v[i] < 1000 || v[i] > 3100 : v[i] < 500 || v[i] > 2500) return false;
        Array.Copy(v, 0, cal, first, 6);
        return true;
    }

    // ---------- device ----------
    static void Run()
    {
        try
        {
            string h = Find(ref hid, "&mi_00"), u = Find(ref winUsb, "&mi_01");
            if (h == null) return;
            // If another program holds the command interface, reports may already be running.
            if (u == null) Error = "USB command interface not found"; else Start(u);
            Listen(h);
        }
        catch (Exception e) { Error = e.Message; }
        finally { alive = false; }
    }

    static void Start(string path)
    {
        IntPtr f = CreateFile(path, 0xC0000000, 3, IntPtr.Zero, 3, 0x40000080, IntPtr.Zero), usb = IntPtr.Zero;
        if (f == Invalid) { Error = "USB: " + Reason(); return; }
        try
        {
            if (!WinUsb_Initialize(f, out usb)) { Error = "WinUSB: " + Reason(); return; }
            byte read = 0, write = 0; Pipe p;
            for (byte i = 0; WinUsb_QueryPipe(usb, 0, i, out p); i++) if (p.Type == 2) { if ((p.Id & 0x80) != 0) { if (read == 0) read = p.Id; } else if (write == 0) write = p.Id; }
            if (read == 0 || write == 0) { Error = "USB endpoints not found"; return; }
            int wait = 200; WinUsb_SetPipePolicy(usb, read, 3, 4, ref wait); WinUsb_SetPipePolicy(usb, write, 3, 4, ref wait);

            var cal = Usual(); byte[] own;
            for (int side = 0; side < 2; side++)
            {
                bool done = (own = Block(usb, read, write, 0x1FC040 + side * 0x40)) != null && own[16] == 0xB2 && own[17] == 0xA1 && Calibrate(own, 18, cal, side * 6);    // set by the player
                if (!done && (own = Block(usb, read, write, 0x13080 + side * 0x40)) != null) Calibrate(own, 16 + 0x28, cal, side * 6);                                       // from the factory
            }
            calibration = cal;
            Send(usb, read, write, 0x07, 0x01);
            Send(usb, read, write, 0x0C, 0x02, 0x23, 0, 0, 0);                              // buttons and sticks, no motion sensor
            Send(usb, read, write, 0x0C, 0x04, 0x23, 0, 0, 0);
            Send(usb, read, write, 0x03, 0x0A, 9, 0, 0, 0);                                 // report 9
            Send(usb, read, write, 0x09, 0x07, 1, 0, 0, 0, 0, 0, 0, 0);                     // first light
            if (Send(usb, read, write, 0x03, 0x0D, 1, 0, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF) == null) Error = "No answer to the start command"; else Error = null;
        }
        finally { if (usb != IntPtr.Zero) WinUsb_Free(usb); CloseHandle(f); }
    }

    /// <summary>Reads 64 bytes of the controller's memory. They start at byte 16 of the answer.</summary>
    static byte[] Block(IntPtr usb, byte read, byte write, int address)
    {
        var a = Send(usb, read, write, 0x02, 0x01, 0, 0, 0, 0, (byte)address, (byte)(address >> 8), (byte)(address >> 16), 0);
        return a != null && a.Length >= 80 && a[0] == 2 && BitConverter.ToInt32(a, 12) == address ? a : null;
    }

    static byte[] Send(IntPtr usb, byte read, byte write, byte command, byte sub, params byte[] data)
    {
        var m = new byte[8 + data.Length]; m[0] = command; m[1] = 0x91; m[3] = sub; m[5] = (byte)data.Length; data.CopyTo(m, 8);
        int n; if (stop || !WinUsb_WritePipe(usb, write, m, m.Length, out n, IntPtr.Zero)) return null;
        var answer = new List<byte>(); var part = new byte[64];
        while (answer.Count < 256 && WinUsb_ReadPipe(usb, read, part, 64, out n, IntPtr.Zero))
        {
            for (int i = 0; i < n; i++) answer.Add(part[i]);
            if (n < 64) break;
        }
        return answer.Count == 0 ? null : answer.ToArray();
    }

    static void Listen(string path)
    {
        IntPtr f = CreateFile(path, 0x80000000, 3, IntPtr.Zero, 3, 0x40000080, IntPtr.Zero);
        if (f == Invalid) { Error = "HID: " + Reason(); return; }
        IntPtr ready = CreateEvent(IntPtr.Zero, true, false, null), buffer = Marshal.AllocHGlobal(256), over = Marshal.AllocHGlobal(32);
        bool pending = false;
        try
        {
            while (!stop)
            {
                if (!pending)
                {
                    for (int i = 0; i < 32; i += 4) Marshal.WriteInt32(over, i, 0);
                    Marshal.WriteIntPtr(over, 2 * IntPtr.Size + 8, ready); ResetEvent(ready);
                    if (!ReadFile(f, buffer, 256, IntPtr.Zero, over) && Marshal.GetLastWin32Error() != 997) { Error = "HID: " + Reason(); return; }
                    pending = true;
                }
                if (WaitForSingleObject(ready, 100) != 0) continue;
                int n; pending = false;
                if (!GetOverlappedResult(f, over, out n, false)) { Error = "HID: " + Reason(); return; }
                if (n < 12 || Marshal.ReadByte(buffer) != 9) continue;
                var r = new byte[n]; Marshal.Copy(buffer, r, 0, n); report = r;
            }
        }
        finally
        {
            int n; if (pending) { CancelIo(f); GetOverlappedResult(f, over, out n, true); }      // Windows must not write into freed memory
            CloseHandle(f); CloseHandle(ready); Marshal.FreeHGlobal(buffer); Marshal.FreeHGlobal(over);
        }
    }

    static string Find(ref Guid kind, string part)
    {
        int size; if (CM_Get_Device_Interface_List_Size(out size, ref kind, null, 0) != 0 || size < 2) return null;
        var c = new char[size]; if (CM_Get_Device_Interface_List(ref kind, null, c, size, 0) != 0) return null;
        return Array.Find(new string(c).Split('\0'), s => s.IndexOf(Id + part, StringComparison.OrdinalIgnoreCase) >= 0);
    }

    static string Reason() { return new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error()).Message; }

    static readonly IntPtr Invalid = new IntPtr(-1);
    [StructLayout(LayoutKind.Sequential)] struct Pipe { public int Type; public byte Id; public ushort Size; public byte Interval; }
    [DllImport("cfgmgr32", CharSet = CharSet.Unicode, EntryPoint = "CM_Get_Device_Interface_List_SizeW")] static extern int CM_Get_Device_Interface_List_Size(out int size, ref Guid kind, string device, int flags);
    [DllImport("cfgmgr32", CharSet = CharSet.Unicode, EntryPoint = "CM_Get_Device_Interface_ListW")] static extern int CM_Get_Device_Interface_List(ref Guid kind, string device, [Out] char[] list, int size, int flags);
    [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr CreateFile(string name, uint access, int share, IntPtr security, int mode, int flags, IntPtr template);
    [DllImport("kernel32", SetLastError = true)] static extern bool ReadFile(IntPtr f, IntPtr buffer, int size, IntPtr read, IntPtr over);
    [DllImport("kernel32", SetLastError = true)] static extern bool GetOverlappedResult(IntPtr f, IntPtr over, out int read, bool wait);
    [DllImport("kernel32")] static extern bool CancelIo(IntPtr f);
    [DllImport("kernel32")] static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32", CharSet = CharSet.Unicode)] static extern IntPtr CreateEvent(IntPtr security, bool manual, bool set, string name);
    [DllImport("kernel32")] static extern bool ResetEvent(IntPtr h);
    [DllImport("kernel32")] static extern int WaitForSingleObject(IntPtr h, int ms);
    [DllImport("winusb", SetLastError = true)] static extern bool WinUsb_Initialize(IntPtr f, out IntPtr usb);
    [DllImport("winusb")] static extern bool WinUsb_Free(IntPtr usb);
    [DllImport("winusb", SetLastError = true)] static extern bool WinUsb_QueryPipe(IntPtr usb, byte setting, byte index, out Pipe p);
    [DllImport("winusb")] static extern bool WinUsb_SetPipePolicy(IntPtr usb, byte pipe, int policy, int size, ref int value);
    [DllImport("winusb", SetLastError = true)] static extern bool WinUsb_WritePipe(IntPtr usb, byte pipe, byte[] data, int size, out int done, IntPtr over);
    [DllImport("winusb", SetLastError = true)] static extern bool WinUsb_ReadPipe(IntPtr usb, byte pipe, byte[] data, int size, out int done, IntPtr over);
}
