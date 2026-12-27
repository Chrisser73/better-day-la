using System;
using System.Collections.Generic;

/// <summary>
/// First person view: which bones of the player are drawn, and arms that hang on the camera instead of the shoulders.
/// Works out a table, the code in Mods applies it to a copy of the skeleton right before it is drawn. No access to the game in here.
/// </summary>
public class Eyes
{
    /// <summary>What happens to a bone: nothing, shrunk to a point at another bone, placed against the camera, moved along with it, stretched from a place against the camera to another bone.</summary>
    public const int Keep = 0, Point = 1, Camera = 2, Carried = 3, Reach = 4;
    /// <summary>Where the upper arms begin while the game moves the arms (up, ahead, to the side).</summary>
    public static double[] Socket = { -15, -4, 10 };
    public class Bone { public int Kind, At; public double Weight; public double[] Place = new double[12]; }

    /// <summary>Shoulder against the camera (up, ahead, to the side), lengths of upper arm and forearm. The arms are drawn a bit larger than they are.</summary>
    public static double[] Shoulder = { -8, 0, 8 };
    /// <summary>Degrees: upper arm forward and out, elbow, forearm inwards, turn of the hand, bend of the fingers.</summary>
    public static double[] Arm = { 60, 8, 50, 14, 0, 22 };
    /// <summary>
    /// A weapon for both hands: how the game turns the right and the left hand while the weapon points straight ahead (rows: axes of the hand; up, ahead, left),
    /// the way from the right hand to the left one, and the fingers (thumb and others of the right hand, then of the left one) against their hand. Measured in the game.
    /// </summary>
    public class Hold { public double[] Right, Left, Way; public double[][] Fingers; }
    static readonly double[][] Around = {
        new[] { .996, .009, .087, -.009, 1, .001, -.087, -.002, .996 }, new[] { .566, .824, .001, -.796, .547, .259, .213, -.147, .966 },
        new[] { .957, .256, .138, -.260, .966, .013, -.130, -.048, .990 }, new[] { .488, .862, .138, -.870, .492, 0, -.069, -.120, .990 } };
    public static readonly Hold Rifle = new Hold { Right = new[] { -.770, .636, -.040, -.095, -.053, .994, .630, .770, .102 }, Left = new[] { .007, .445, -.895, 1, -.030, -.007, -.030, -.895, -.445 }, Way = new[] { -3.74, 17.63, 4.50 }, Fingers = Around };
    public static readonly Hold Can = new Hold { Right = new[] { -.663, .709, -.241, -.192, .150, .970, .724, .689, .037 }, Left = new[] { .080, .138, -.987, .995, .045, .087, .057, -.989, -.134 }, Way = new[] { -.89, 25.32, 2.66 },
        Fingers = new[] { new[] { .811, .581, .072, -.579, .814, -.049, -.087, -.002, .996 }, new[] { -.010, .988, .153, -.977, -.042, .209, .213, -.147, .966 }, Around[2], Around[3] } };
    public static Hold HoldOf(int weapon) { return weapon == Extinguisher ? Can : Array.IndexOf(Rifles, weapon) >= 0 ? Rifle : null; }

    /// <summary>Where the right hand is (up, ahead, left) and how the weapon is turned (degrees: down, to the left, tilted): standing, walking, shooting.</summary>
    public static double[] Ready = { -8.8, 13, -8.5, 1, 9, 0 }, Run = { -7.4, 13.5, -7.5, 10, 30, 8 }, Aimed = { -8, 13, -6.5, 0, 4, 0 };
    /// <summary>Directions (up, ahead, outwards) from the hand to the elbow and on to the shoulder. The left arm comes from below, with a clear bend in the elbow.</summary>
    public static double[] LeftElbow = { -.8, -.5, .25 }, LeftShoulder = { -.1, -1, .3 }, RightElbow = { -.5, -.8, .25 }, RightShoulder = { .3, -1, -.1 };
    /// <summary>How far the crosshair opens, 0 to 1: quickly with every shot, then it closes again.</summary>
    public double Spread; double shot, burst;
    double aim, aimLeft, kick, draw; int weapon;

    /// <summary>Both arms with a weapon for two hands: the weapon first, then the hands on it, then the arms to the hands.</summary>
    void Both(Bone[] t, Func<string, int> find, double[][] offset, Hold hold)
    {
        double walk = speed * (1 - aim), ease = aim * aim * (3 - 2 * aim), s = Math.Sin(phase) * walk, twice = Math.Cos(2 * phase) * walk, idle = Math.Sin(breath * 1.7) * (1 - speed); var v = new double[6];
        for (int i = 0; i < 6; i++) { double calm = Ready[i] + (Run[i] - Ready[i]) * speed; v[i] = calm + (Aimed[i] - calm) * ease; }
        v[0] += .25 * idle + .35 * twice - 16 * draw * draw - .15 * kick - (weapon == Sniper ? 1.6 : 0); v[1] += .6 * s - 2.2 * kick; v[2] += 1.0 * s; v[3] += .7 * twice + 30 * draw * draw - 3 * kick; v[4] += 2.5 * s; v[5] += 2 * s;
        var turn = Flight.Times(Flight.Side(v[5]), Flight.Times(Flight.Flex(v[3]), Flight.Aside(-v[4])));
        var right = new[] { v[0], v[1], v[2] }; var left = Along(right, hold.Way, turn);
        for (int side = 0; side < 2; side++)
        {
            string n = side == 0 ? "bip01 l " : "bip01 r "; int o = side == 0 ? 1 : -1, collar = find(n + "clavicle"), upper = find(n + "upperarm"), fore = find(n + "forearm"), hand = find(n + "hand");
            if (upper < 0 || fore < 0 || hand < 0) continue;
            if (collar >= 0) { t[collar].Kind = Point; t[collar].At = upper; }
            var h = Flight.Times(side == 0 ? hold.Left : hold.Right, turn); var at = side == 0 ? left : right;
            double[] e = side == 0 ? LeftElbow : RightElbow, b = side == 0 ? LeftShoulder : RightShoulder;
            Limb(t[upper], t[fore], Length(offset[fore]), Length(offset[hand]), at, new[] { e[0], e[1], o * e[2] }, new[] { b[0], b[1], o * b[2] }, h, -o);
            Put(t[hand], h, at);
            for (int k = 0; k < 2; k++) { int i = find(n + "finger" + k); if (i >= 0) Put(t[i], Flight.Times(hold.Fingers[(side == 0 ? 2 : 0) + k], h), Along(at, offset[i], h)); }
        }
    }

    /// <summary>
    /// Forearm and upper arm, from the hand back to the elbow and to the shoulder, which nobody sees: an arm always keeps its length.
    /// The turn of the hand is shared by the whole arm, or the sleeve would be wrung at the wrist.
    /// </summary>
    public static void Limb(Bone upper, Bone fore, double a, double b, double[] hand, double[] toElbow, double[] toShoulder, double[] turn, int outward)
    {
        double[] e = Unit(toElbow), s = Unit(toShoulder), elbow = new double[3], from = new double[3], xa = new double[3], xb = new double[3];
        for (int i = 0; i < 3; i++) { elbow[i] = hand[i] + b * e[i]; from[i] = elbow[i] + a * s[i]; xb[i] = -e[i]; xa[i] = -s[i]; }
        var way = Unit(new[] { hand[0] - from[0], hand[1] - from[1], hand[2] - from[2] }); var bend = Unit(Less(xa, way));
        var hinge = Unit(Cross(way, bend)); double[] ya = Cross(hinge, xa), yb = Cross(hinge, xb);     // y is the back of the elbow
        var hy = new[] { turn[3], turn[4], turn[5] }; double wrist = Math.Atan2(Dot(hy, hinge), Dot(hy, yb)) * 180 / Math.PI; if (outward > 0 && wrist < -90) wrist += 360; if (outward < 0 && wrist > 90) wrist -= 360;       // a palm turns up this way only
        Put(upper, Flight.Times(Turn(.35 * wrist), new[] { xa[0], xa[1], xa[2], ya[0], ya[1], ya[2], hinge[0], hinge[1], hinge[2] }), from);
        Put(fore, Flight.Times(Turn(.75 * wrist), new[] { xb[0], xb[1], xb[2], yb[0], yb[1], yb[2], hinge[0], hinge[1], hinge[2] }), elbow);
    }
    static double Dot(double[] a, double[] b) { return a[0] * b[0] + a[1] * b[1] + a[2] * b[2]; }
    static double Length(double[] a) { return Math.Sqrt(Dot(a, a)); }
    static double[] Unit(double[] a) { double l = Math.Max(1e-9, Length(a)); return new[] { a[0] / l, a[1] / l, a[2] / l }; }
    static double[] Cross(double[] a, double[] b) { return new[] { a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0] }; }
    /// <summary>What of a is left across from the direction b.</summary>
    static double[] Less(double[] a, double[] b) { double d = Dot(a, b); return new[] { a[0] - d * b[0], a[1] - d * b[1], a[2] - d * b[2] }; }

    /// <summary>How far the arms of the game move (up, ahead, left) so that the hands can be seen, where the game still moves them.</summary>
    public static double[] Fists = { 3, 8, 0 };
    /// <summary>What shrinks to a point at the neck: the camera is there. The rest of the body stays as the game moves it, so looking down shows chest, belly, legs and feet, and the back bends along.</summary>
    static readonly string[] Body = { "bip01 neck", "bip01 neck1", "bip01 head", "bip01 ponytail1" };

    /// <summary>Numbers of the game for what is in the hand.</summary>
    public const int Fist = 0, TireIron = 4, Automatic = 6, Sniper = 14, Extinguisher = 11, Sprayer = 10, Molotov = 16, Clipper = 17, Bandage = 20;
    static readonly int[] Rifles = { 6, 8, 9, 13, 14 };

    public static double Grip = 90;
    double phase, speed, breath, grip;

    // ---------- attacks with one hand: the ones of the game are made for a camera behind the player ----------
    /// <summary>The right arm: the six values of Arm, hand up and to the side, how far the shoulder comes ahead, turn of the grip in degrees.</summary>
    const int Values = 10;
    /// <summary>An empty hand hangs down, out of the picture. Only while running it swings into it a little.</summary>
    public static double[] Loose = { 10, 6, 20, 6, 0, 22, 0, 0, 0, 0 };
    double[] Rest { get { return weapon == Fist ? (double[])Loose.Clone() : new[] { Arm[0], Arm[1], Arm[2], Arm[3], Arm[4], Arm[5], weapon == TireIron ? 24 : 0, 0, 0, Grip }; } }
    /// <summary>Seconds, then the values. In between it is smooth.</summary>
    public static double[][] Punch = {
        new double[] { .13, 48, 14, 100, 6, 0, 60, 0, 0, -3, 90 },              // draws back
        new double[] { .25, 84, -2, 10, 22, 0, 80, 0, 0, 9, 90 },               // straight ahead
        new double[] { .32, 80, -4, 16, 24, 0, 80, 0, 0, 7, 90 },
        new double[] { .66, 60, 8, 50, 14, 0, 22, 0, 0, 0, 90 } };
    /// <summary>
    /// Attacks with something in one hand run as the game plays them behind the player (Strikes), with the same times and every variant. The way of the hand
    /// is made smaller so that it stays in the picture: ahead, to the side, up.
    /// </summary>
    class Act { public short[] Right, Left; public double Length, Wide = .38, High = .33, Near = 13, Deep = .3; public int Steps { get { return Right.Length / 9; } } }
    static readonly Act[] Swings = { new Act { Right = Strikes.Swing1, Length = 1.072 }, new Act { Right = Strikes.Swing2, Length = 1.071 }, new Act { Right = Strikes.Swing3, Length = 1.075 } };
    static readonly Act Bottle = new Act { Right = Strikes.Bottle, Length = 1.342, Wide = .45, High = .42, Near = 11, Deep = .36 }, Help = new Act { Right = Strikes.Help, Length = .903 }, Magic = new Act { Right = Strikes.Magic, Left = Strikes.MagicLeft, Length = 3.337, Wide = .36, High = .4 };
    /// <summary>variant: number of the attack in the game, 8 to 10 for the tire iron.</summary>
    static Act ActOf(int weapon, int variant) { return weapon == Molotov ? Bottle : weapon == Clipper ? Magic : weapon == Bandage ? Help : weapon == TireIron ? Swings[variant >= 8 && variant <= 10 ? variant - 8 : 0] : null; }
    static double[][] StrikeOf(int weapon) { return weapon == Fist ? Punch : null; }
    Act act; double actTime, share;
    /// <summary>In the air the attacks of the game are shorter: .75 seconds instead of 1.07.</summary>
    public bool Quick;
    /// <summary>Where the shoulder is while a hand follows an attack of the game (up, ahead, to the side).</summary>
    public static double[] Joint = { -10, -3, 9 };

    /// <summary>Place of a hand in an attack: its axes and the point, against the camera (up, ahead, left).</summary>
    static double[] HandIn(Act a, short[] rows, double time)
    {
        double p = Math.Max(0, Math.Min(a.Steps - 1, time / a.Length * (a.Steps - 1))); int n = Math.Min(a.Steps - 2, (int)p); double x = p - n; var v = new double[9];
        for (int i = 0; i < 9; i++)
        {
            Func<int, double> at = k => rows[Math.Max(0, Math.Min(a.Steps - 1, k)) * 9 + i]; double b = at(n), c = at(n + 1), s = (c - at(n - 1)) / 2, e = (at(n + 2) - b) / 2;
            v[i] = b + x * (s + x * (3 * (c - b) - 2 * s - e + x * (2 * (b - c) + s + e)));
        }
        double[] hand = Unit(new[] { v[5], v[3], v[4] }), side = Unit(Less(new[] { v[8], v[6], v[7] }, hand)), back = Cross(side, hand);
        return new[] { hand[0], hand[1], hand[2], back[0], back[1], back[2], side[0], side[1], side[2], a.High * v[2] / 10 - .5, a.Near + a.Deep * (v[0] / 10 + 10), a.Wide * v[1] / 10 };
    }
    /// <summary>One arm after the hand of an attack, mixed with the arm that is there already.</summary>
    void Follow(Bone[] t, Func<string, int> find, double[][] offset, int side, double[] place)
    {
        string s = side == 0 ? "bip01 l " : "bip01 r "; int o = side == 0 ? 1 : -1, upper = find(s + "upperarm"), fore = find(s + "forearm"), hand = find(s + "hand"); if (upper < 0 || fore < 0 || hand < 0) return;
        double[] h = new double[9], at = { place[9], place[10], place[11] }; Array.Copy(place, h, 9); double a = Length(offset[fore]), b = Length(offset[hand]);
        double[] way = { Joint[0] - at[0], Joint[1] - at[1], o * Joint[2] - at[2] }; double far = Math.Max(.35 * (a + b), Math.Min(.96 * (a + b), Length(way))); way = Unit(way);      // the shoulder comes along if the hand is too far away
        double along = (far * far + b * b - a * a) / (2 * far), off = Math.Sqrt(Math.Max(0, b * b - along * along)); var bend = Unit(Less(new[] { -1, -.2, o * .6 }, way));      // the elbow goes down and outwards
        double[] elbow = new double[3], up = new double[3]; for (int i = 0; i < 3; i++) elbow[i] = way[i] * along + bend[i] * off;
        // the arm of the game comes from somewhere else, so the wrist would be bent. The forearm meets the hand halfway, the hand does the rest.
        double[] point = { h[0], h[1], h[2] }, back = Unit(new[] { -elbow[0], -elbow[1], -elbow[2] }); double knick = Angle(back, point);
        double edge = Math.Min(1, (180 - knick) / 60);                          // past the opposite direction the side changes, there must be nothing left to change
        if (knick > Wrist)
        {
            back = Turned(back, back, point, Math.Min(45, .5 * (knick - Wrist)) * edge); for (int i = 0; i < 3; i++) elbow[i] = -b * back[i];
            double left = Angle(back, point) - Wrist * edge; if (left > 0) for (int r = 0; r < 9; r += 3) Turned(new[] { h[r], h[r + 1], h[r + 2] }, point, back, left).CopyTo(h, r);
            place = (double[])place.Clone(); Array.Copy(h, place, 9);
        }
        for (int i = 0; i < 3; i++) up[i] = way[i] * far - elbow[i];
        Bone u = new Bone(), f = new Bone(); Limb(u, f, a, b, at, elbow, up, h, -o); double w = share * share * (3 - 2 * share);
        Mix(t[upper], u.Place, w); Mix(t[fore], f.Place, w); Mix(t[hand], place, w);
        Behind(t[fore], offset[hand], t[hand].Place); Behind(t[upper], offset[fore], t[fore].Place);        // mixed one by one they would come apart
        for (int k = 0; k < 2; k++) { int i = find(s + "finger" + k); if (i < 0) continue; var turn = new double[9]; Array.Copy(t[hand].Place, turn, 9); Put(t[i], Flight.Times(Flight.Flex((k == 0 ? .5 : 1) * (weapon == TireIron ? 34 : 22)), turn), Along(new[] { t[hand].Place[9], t[hand].Place[10], t[hand].Place[11] }, offset[i], turn)); }
    }
    /// <summary>So far the hand is bent against the forearm at most, degrees.</summary>
    const double Wrist = 22;
    static double Angle(double[] a, double[] b) { return Math.Acos(Math.Max(-1, Math.Min(1, Dot(Unit(a), Unit(b))))) * 180 / Math.PI; }
    /// <summary>v turned the way that leads from one direction to another.</summary>
    static double[] Turned(double[] v, double[] from, double[] to, double degrees)
    {
        return Rotated(v, Cross(from, to), degrees * Math.PI / 180);
    }
    static double[] Rotated(double[] v, double[] axis, double a)
    {
        if (Length(axis) < 1e-6) return (double[])v.Clone(); axis = Unit(axis); double c = Math.Cos(a), s = Math.Sin(a), d = Dot(axis, v) * (1 - c); var x = Cross(axis, v);
        return new[] { v[0] * c + x[0] * s + axis[0] * d, v[1] * c + x[1] * s + axis[1] * d, v[2] * c + x[2] * s + axis[2] * d };
    }
    /// <summary>Moves a bone so that the next one sits on its end.</summary>
    static void Behind(Bone b, double[] way, double[] next) { var end = Along(new double[3], way, b.Place); for (int i = 0; i < 3; i++) b.Place[9 + i] = next[9 + i] - end[i]; }
    /// <summary>A part of the way to another place, turning the short way round.</summary>
    static void Mix(Bone b, double[] to, double w)
    {
        var p = new double[12]; for (int i = 9; i < 12; i++) p[i] = b.Place[i] + (to[i] - b.Place[i]) * w;
        var q = new double[9]; for (int r = 0; r < 3; r++) for (int c = 0; c < 3; c++) for (int k = 0; k < 3; k++) q[r * 3 + c] += to[k * 3 + r] * b.Place[k * 3 + c];       // the turn from here to there
        double angle = Math.Acos(Math.Max(-1, Math.Min(1, (q[0] + q[4] + q[8] - 1) / 2))); double[] axis = { q[7] - q[5], q[2] - q[6], q[3] - q[1] };
        if (Length(axis) < 1e-4 && angle > 1) { int m = q[0] > q[4] && q[0] > q[8] ? 0 : q[4] > q[8] ? 1 : 2; axis = new[] { q[m], q[3 + m], q[6 + m] }; axis[m] += 1; }
        for (int r = 0; r < 9; r += 3) Rotated(new[] { b.Place[r], b.Place[r + 1], b.Place[r + 2] }, axis, angle * w).CopyTo(p, r);
        b.Place = p;
    }
    bool leftHand;                                                              // punches take turns
    /// <summary>The can points ahead as long as it sprays.</summary>
    public static double[] Spray = { 66, 2, 30, 20, 0, 26, 14, -16, 3, 90 };
    double[] arm; double[][] strike; double[] from; double strikeTime = -1, spray; bool attacked;

    /// <summary>attacking: the game is busy with an attack. again: it began a new one. variant: which one.</summary>
    public void Attack(int held, bool attacking, bool again, double dt, int variant = 0)
    {
        dt = Math.Max(0, Math.Min(.1, dt)); if (arm == null) arm = Rest;
        if (held != weapon) { weapon = held; draw = 1; strike = null; act = null; share = 0; leftHand = false; aim = aimLeft = kick = 0; }        // a new weapon comes up from below
        draw = Math.Max(0, draw - dt / .28); bool begins = attacking && !attacked || again; attacked = attacking;
        aimLeft = attacking ? .7 : aimLeft - dt; aim = Math.Max(0, Math.Min(1, aim + (aimLeft > 0 ? dt / .12 : -dt / .35)));
        kick *= Math.Exp(-11 * dt); if (begins && HoldOf(held) == Rifle) { kick = 1; shot = .05; burst = 0; }
        if (held == Automatic && attacking && (burst += dt) > .11) { burst = 0; kick = Math.Max(kick, .6); shot = .05; }
        bool sprays = attacking && (held == Extinguisher || held == Sprayer); shot -= dt;
        Spread = shot > 0 ? Math.Min(1, Spread + dt / .05) : sprays ? Spread + (.45 - Spread) * (1 - Math.Exp(-12 * dt)) : Spread < .01 ? 0 : Spread * Math.Exp(-8 * dt);
        if (begins && ActOf(held, variant) != null) { act = ActOf(held, variant); actTime = 0; }
        if (act != null) { actTime += dt * (Quick ? 1.43 : 1); bool on = attacking && actTime < act.Length - .2; share = Math.Max(0, Math.Min(1, share + (on ? dt / .12 : -dt / .2))); if (share <= 0) act = null; }
        var way = StrikeOf(held); if (begins && way != null && (strike == null || strikeTime > .35)) {          // the game reports the beginning of one blow twice
            leftHand = held == Fist && !leftHand; strike = way; strikeTime = 0; from = leftHand == lastHand ? (double[])arm.Clone() : Rest; lastHand = leftHand; }
        spray += ((held == Sprayer && attacking ? 1 : 0) - spray) * (1 - Math.Exp(-16 * dt));
        var rest = Rest; for (int i = 0; i < Values; i++) arm[i] = rest[i] + (Spray[i] - rest[i]) * spray;
        if (strike == null) return;
        strikeTime += dt; int n = 0; while (n < strike.Length && strikeTime >= strike[n][0]) n++;
        if (n == strike.Length) { strike = null; return; }
        for (int i = 0; i < Values; i++) arm[i] = Smooth(n, i, strikeTime);
    }
    /// <summary>Our own arms are busy with an attack.</summary>
    public bool Striking { get { return strike != null || act != null || spray > .05; } }
    bool lastHand;
    double KeyTime(int n) { return n < 0 ? 0 : strike[n][0]; }
    double KeyValue(int n, int i) { return n < 0 ? from[i] : n == strike.Length - 1 ? Rest[i] : strike[n][i + 1]; }
    /// <summary>Through the values without stopping at each of them. Only the first and the last one stand still, and what turns back there.</summary>
    double Smooth(int n, int i, double now)
    {
        double t0 = KeyTime(n - 1), t1 = KeyTime(n), a = KeyValue(n - 1, i), b = KeyValue(n, i), l = t1 - t0, x = (now - t0) / l, x2 = x * x, x3 = x2 * x;
        return a * (2 * x3 - 3 * x2 + 1) + b * (3 * x2 - 2 * x3) + Slope(n - 1, i) * l * (x3 - 2 * x2 + x) + Slope(n, i) * l * (x3 - x2);
    }
    double Slope(int n, int i)
    {
        if (n < 0 || n >= strike.Length - 1) return 0; double before = (KeyValue(n, i) - KeyValue(n - 1, i)) / (KeyTime(n) - KeyTime(n - 1)), after = (KeyValue(n + 1, i) - KeyValue(n, i)) / (KeyTime(n + 1) - KeyTime(n));
        return before * after <= 0 ? 0 : 2 * before * after / (before + after);
    }
    /// <summary>
    /// 0: our arms in front of the camera. 1: he looks down at himself, then the arms are those of the body. The camera stays so far ahead that the end of the neck is below the picture.
    /// Up to 50 degrees, where the game itself stops, nothing changes. Whoever attacks gets his weapon back into the picture at once.
    /// </summary>
    public double Below;
    /// <summary>Camera above the head and how far it steps back when he looks down, for our arms and for the whole body.</summary>
    public static double[] Near = { 6, -12 }, Whole = { 11, -6 };
    public double Above { get { return Near[0] + (Whole[0] - Near[0]) * Ease; } }
    public double Back { get { return Near[1] + (Whole[1] - Near[1]) * Ease; } }
    double Ease { get { return Below * Below * (3 - 2 * Below); } }
    /// <summary>The arms of the body are drawn.</summary>
    public bool Bodily { get { return Below > .5; } }
    /// <summary>pitch: degrees, down is positive.</summary>
    public void Look(double pitch, bool never, double dt)
    {
        bool down = !never && aimLeft <= 0 && !Striking && pitch > (looksDown ? 54 : 60); looksDown = down; dt = Math.Max(0, Math.Min(.1, dt)); Below = Math.Max(0, Math.Min(1, Below + (down ? dt / .35 : -dt / .15)));
    }
    bool looksDown;

    /// <summary>held: the right hand holds something and turns the thumb up.</summary>
    public void Update(double pace, bool held, double dt)
    {
        dt = Math.Max(0, Math.Min(.1, dt)); grip += ((held ? 1 : 0) - grip) * (1 - Math.Exp(-10 * dt));
        speed += (Math.Min(1, pace / 250) - speed) * (1 - Math.Exp(-7 * dt)); breath += dt;
        phase += dt * 2 * Math.PI * (.75 + .45 * Math.Min(1, pace / 250)) * (speed > .05 ? 1 : 0);
    }

    /// <summary>From our arms to those of the game and back takes a moment, or every blow would begin and end with a jerk. True: only those of the game.</summary>
    public bool Blend(bool carry, double dt) { own = Math.Max(0, Math.Min(1, own + (carry ? -1 : 1) * Math.Max(0, Math.Min(.1, dt)) / .11)); return own <= 0; }
    double own = 1;

    /// <summary>names: lower case, by the place of the bone in the skeleton. offset: place against the parent bone. carry: the arms as the game moves them, for a punch or something in the hand.</summary>
    public Bone[] Table(string[] names, double[][] offset, bool carry)
    {
        var t = new Bone[names.Length]; for (int i = 0; i < t.Length; i++) t[i] = new Bone();
        Func<string, int> find = n => Array.IndexOf(names, n); if (find("bip01 pelvis") < 0) return t;
        int neck = find("bip01 neck"); if (neck >= 0) foreach (string n in Body) { int i = find(n); if (i >= 0) { t[i].Kind = Point; t[i].At = neck; } }
        if (Bodily) return t;
        var hold = HoldOf(weapon); if (hold != null && !carry) Both(t, find, offset, hold);
        else for (int side = 0; side < 2; side++)
        {
            string s = side == 0 ? "bip01 l " : "bip01 r "; int o = side == 0 ? 1 : -1, collar = find(s + "clavicle"), upper = find(s + "upperarm"), fore = find(s + "forearm"), hand = find(s + "hand");
            if (upper < 0 || fore < 0 || hand < 0) continue;
            if (collar >= 0) { t[collar].Kind = Point; t[collar].At = upper; }
            if (carry)
            {
                // the shoulders of the game would be in front of the camera, so the upper arms begin at ours. The right hand is moved by the game's own way of working out the bones, so that a weapon comes along.
                t[fore].Kind = Carried; double length = Math.Sqrt(offset[fore][0] * offset[fore][0] + offset[fore][1] * offset[fore][1] + offset[fore][2] * offset[fore][2]);
                t[upper].Kind = Reach; t[upper].At = fore; t[upper].Place = new[] { Socket[0], Socket[1], o * Socket[2], length > .1 ? 1 / length : 0, 0, 0, 0, 0, 0, 0, 0, 0 };
                if (side == 0) foreach (string part in new[] { "hand", "finger0", "finger1" }) { int i = find(s + part); if (i >= 0) t[i].Kind = Carried; }
                continue;
            }
            double calm = side == 1 != leftHand && strike != null ? .2 : 1, swing = Math.Sin(phase) * o * speed * calm, low = speed * calm, step = (.5 + .5 * Math.Cos(2 * phase)) * speed, idle = Math.Sin(breath * 1.7) * (1 - speed);
            // the body: up, ahead, left. The arm hangs down first, then it is raised.
            double[] limb = { -1, 0, 0, 0, -1, 0, 0, 0, 1 }, p = side == 1 != leftHand && arm != null ? arm : side == 0 ? Loose : Rest; double empty = side == 0 || weapon == Fist ? 1 : 0;
            var a = Flight.Times(limb, Flight.Times(Flight.Side(o * p[1]), Flight.Flex(-(p[0] - 4 * low * (1 - empty) + (6 + 21 * empty) * swing))));
            double roll = side == 1 ? p[9] * grip / 2 : 0;                      // shared by wrist and forearm
            var f = Flight.Times(Flight.Times(Turn(roll), Flight.Times(Flight.Side(o * p[3]), Flight.Flex(-(p[2] + (4 + 56 * empty) * low + (3 + 3 * empty) * swing)))), a);
            var h = Flight.Times(Flight.Times(Turn(o * p[4] + roll), Flight.Flex(-4)), f);
            h = Flight.Times(Flight.Times(h, Turn(p[7])), Flight.Flex(p[6] + (side == 1 && weapon == TireIron && strike == null ? 24 * low : 0)));     // against the picture
            var at = new[] { Shoulder[0] + .35 * idle - 1.1 * step - (side == 1 ? 14 * draw * draw : 0), Shoulder[1] + p[8] + 1.5 * swing, o * Shoulder[2] };
            Put(t[upper], a, at); at = Along(at, offset[fore], a); Put(t[fore], f, at); at = Along(at, offset[hand], f); Put(t[hand], h, at);
            for (int k = 0; k < 2; k++) { int i = find(s + "finger" + k); if (i >= 0) Put(t[i], Flight.Times(Flight.Flex((k == 0 ? .5 : 1) * p[5]), h), Along(at, offset[i], h)); }
        }
        if (act != null && hold == null && !carry) { Follow(t, find, offset, 1, HandIn(act, act.Right, actTime)); if (act.Left != null) Follow(t, find, offset, 0, HandIn(act, act.Left, actTime)); }
        if (own < 1) foreach (var b in t) if (b.Kind == Camera) b.Weight = own * own * (3 - 2 * own);
        if (Below > 0) foreach (var b in t) if (b.Kind == Camera) b.Place[9] -= 88 * Below * Below;      // out of the picture before they change
        return t;
    }

    static void Put(Bone b, double[] turn, double[] at) { b.Kind = Camera; b.Weight = 1; turn.CopyTo(b.Place, 0); at.CopyTo(b.Place, 9); }
    static double[] Along(double[] at, double[] way, double[] turn) { var r = new double[3]; for (int c = 0; c < 3; c++) r[c] = at[c] + way[0] * turn[c] + way[1] * turn[3 + c] + way[2] * turn[6 + c]; return r; }
    /// <summary>Rotation around the bone itself.</summary>
    static double[] Turn(double degrees) { double a = degrees * Math.PI / 180, c = Math.Cos(a), s = Math.Sin(a); return new[] { 1, 0, 0, 0, c, s, 0, -s, c }; }
}
