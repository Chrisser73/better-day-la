using System;

/// <summary>
/// Aim assist for controllers: near an enemy the crosshair turns more slowly and is drawn towards the body. On the body itself it is free.
/// Works out angles only, no access to the game in here.
/// </summary>
public static class Aim
{
    /// <summary>Units: half the width of a body, where on the body the crosshair may stay (above the feet), how far away an enemy may be.</summary>
    public const double Half = 9, Low = 30, High = 58, Reach = 2600;
    const double Cone = 7.5, ZoomCone = 2.2, Pull = 5.5, Fastest = 50, Brake = .5;     // degrees, share per second, degrees per second, share

    /// <summary>
    /// camera: x, y, z, heading, pitch (down is positive), in radians. feet: place of the enemy. yaw, pitch: way from the crosshair to the body,
    /// 0 on it. Returns how near it is: 1 on the body, 0 outside of the circle.
    /// </summary>
    public static double Near(float[] camera, float[] feet, bool zoom, out double yaw, out double pitch)
    {
        double dx = feet[0] - camera[0], dy = feet[1] - camera[1], flat = Math.Sqrt(dx * dx + dy * dy); yaw = pitch = 0;
        if (flat < 40 || flat > Reach) return 0;
        yaw = Wrap(Math.Atan2(dy, dx) - camera[3]); if (Math.Abs(yaw) > 1) return 0;
        double half = Math.Atan(Half / flat); yaw = Math.Sign(yaw) * Math.Max(0, Math.Abs(yaw) - half);
        double top = -Math.Atan((feet[2] + High - camera[2]) / flat), bottom = -Math.Atan((feet[2] + Low - camera[2]) / flat);
        pitch = camera[4] < top ? top - camera[4] : camera[4] > bottom ? bottom - camera[4] : 0;
        double away = Math.Sqrt(yaw * yaw + pitch * pitch) * 180 / Math.PI, cone = zoom ? ZoomCone : Cone;
        return Math.Max(0, 1 - away / cone);
    }

    /// <summary>Part of the way for this moment. dt: seconds.</summary>
    public static double Step(double way, double near, double dt)
    {
        double most = Fastest * Math.PI / 180 * dt, step = way * (1 - Math.Exp(-Pull * Math.Sqrt(near) * dt)); return Math.Max(-most, Math.Min(most, step));
    }

    /// <summary>What is left of the turning speed.</summary>
    public static double Slow(double near) { return 1 - Brake * Math.Sqrt(near); }

    static double Wrap(double a) { while (a > Math.PI) a -= 2 * Math.PI; while (a < -Math.PI) a += 2 * Math.PI; return a; }
}

/// <summary>When the mouse was last moved by hand. The game sets the pointer back all the time, so its place on the screen says nothing.</summary>
public class MouseWatch : System.Windows.Forms.NativeWindow, IDisposable
{
    readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew(); long moved = -100000, first; int wentX, wentY;
    public const long Rest = 2000;                                              // milliseconds
    public bool Active { get { return clock.ElapsedMilliseconds - moved < Rest; } }

    public MouseWatch()
    {
        CreateHandle(new System.Windows.Forms.CreateParams { Parent = (IntPtr)(-3) });
        var d = new[] { new Device { Page = 1, Usage = 2, Flags = 0x100, Target = Handle } }; RegisterRawInputDevices(d, 1, 12);
    }
    public void Dispose() { DestroyHandle(); }

    protected override void WndProc(ref System.Windows.Forms.Message m)
    {
        if (m.Msg == 0xFF)
        {
            uint size = 64; var b = new byte[64]; uint n = GetRawInputData(m.LParam, 0x10000003, b, ref size, 16);
            if (n != 0xFFFFFFFF && n >= 40 && (b[16] & 1) == 0) Moved(BitConverter.ToInt32(b, 28), BitConverter.ToInt32(b, 32));
        }
        base.WndProc(ref m);
    }

    int wayX, wayY;
    /// <summary>How far the mouse has moved since the last call, in its own steps.</summary>
    public System.Drawing.Point Take() { var p = new System.Drawing.Point(wayX, wayY); wayX = wayY = 0; return p; }

    /// <summary>A bump against the table and the trembling of a controller beside the mouse do not count: that goes back and forth.</summary>
    public void Moved(int x, int y)
    {
        wayX += x; wayY += y;
        long now = clock.ElapsedMilliseconds; if (now - first > 300) { first = now; wentX = wentY = 0; }
        wentX += x; wentY += y; if (Math.Abs(wentX) + Math.Abs(wentY) > 12) moved = now;
    }

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)] struct Device { public ushort Page, Usage; public uint Flags; public IntPtr Target; }
    [System.Runtime.InteropServices.DllImport("user32")] static extern bool RegisterRawInputDevices(Device[] d, uint count, uint size);
    [System.Runtime.InteropServices.DllImport("user32")] static extern uint GetRawInputData(IntPtr input, uint command, byte[] data, ref uint size, uint header);
}
