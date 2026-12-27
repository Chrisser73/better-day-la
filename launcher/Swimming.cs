using System;

/// <summary>
/// Swimming, which the PC version has animations for but never uses: in deep water the player stays at the surface,
/// jump climbs out. Works out the speed, the code in Mods puts it on the player. No access to the game in here.
/// </summary>
public class Swimming
{
    const double Deep = 105, NoGround = 32, Shallow = 28, Below = 47, Speed = 360, Back = .6, Leap = 330, Response = 4, Under = 600;      // units: how far the feet are under the surface. Far below there may be a cellar, not water
    const long LeapTime = 380;
    public bool Active { get; private set; }
    public bool Moving { get; private set; }
    public readonly double[] Velocity = new double[3];
    /// <summary>For whoever runs faster, too.</summary>
    public double Factor = 1;
    /// <summary>Share of the pose for swimming backwards.</summary>
    public double Backwards { get; private set; }
    long leapUntil = -1, diveUntil = -1; bool held, dive;
    /// <summary>Comes from a flight: swims at once, however low the water is.</summary>
    public void Dive() { dive = true; held = true; }

    /// <summary>surface: height of the water above the player, NaN without water. falling: the game finds nothing to stand on, so even low water is the sea with its invisible floor. True while the player has to be moved by us.</summary>
    public bool Update(Flight.Input i, long now, double dt, double z, double surface, double heading, bool falling)
    {
        if (dive) { diveUntil = now + 300; dive = false; }
        bool pressed = i.Jump && !held; held = i.Jump; double depth = double.IsNaN(surface) ? -1 : surface - z;
        double c = Math.Cos(heading), n = Math.Sin(heading), l = Math.Max(1, Math.Sqrt(i.Ahead * i.Ahead + i.Side * i.Side)), a = i.Ahead / l, s = i.Side / l, k = 1 - Math.Exp(-Response * dt), pace = Speed * Factor * (a < 0 ? 1 + (1 - Back) * a : 1);
        if (leapUntil > now) { Active = false; Velocity[0] = (c * a + n * s) * pace; Velocity[1] = (n * a - c * s) * pace; Velocity[2] = Leap; return true; }
        if (Active ? depth < Shallow : depth < (falling || now < diveUntil ? NoGround : Deep) || depth > Under) { Active = Moving = false; return false; }
        if (!Active) { Active = true; Velocity[0] = Velocity[1] = Backwards = 0; Velocity[2] = -60; }
        if (pressed && depth < Deep + 25) { leapUntil = now + LeapTime; Active = Moving = false; Velocity[2] = Leap; return true; }
        bool back = a < -.1 && -a >= Math.Abs(s) * .8; Moving = Math.Abs(a) + Math.Abs(s) > .1 && !back;       // the game only has an animation for swimming ahead
        Backwards += ((back ? 1 : 0) - Backwards) * (1 - Math.Exp(-7 * dt)); if (!back && Backwards < .02) Backwards = 0;
        Velocity[0] += ((c * a + n * s) * pace - Velocity[0]) * k; Velocity[1] += ((n * a - c * s) * pace - Velocity[1]) * k;
        double want = surface - Below + 3 * Math.Sin(now / 420.0) - z;                              // bobs a little
        Velocity[2] += (Math.Max(-120, Math.Min(260, want * 5)) - Velocity[2]) * Math.Min(1, 2 * k);
        return true;
    }
}
