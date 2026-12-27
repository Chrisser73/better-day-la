using System;
using System.Collections.Generic;

/// <summary>
/// Hero mode: pressing jump twice takes off, holding it climbs, a second button sinks, pressing jump twice
/// in the air drops quickly (any jump stops that), touching the ground lands.
/// Works out speed and pose, the code in Mods puts both on the player in every frame. No access to the game in here.
/// </summary>
public class Flight
{
    public struct Input { public bool Jump, Sink; public double Ahead, Side; public long Clock; }       // -1 to 1, side: right. Clock: milliseconds of the game, 0 without one

    const double Speed = 620, Climb = 330, Drop = 950, Response = 3.5, PoseResponse = 5;         // units per second, share per second
    const long DoublePress = 380, Settle = 600, Still = 200, HardStill = 45, HardSettle = 250;      // milliseconds
    public bool Active { get; private set; }
    public bool Dropping { get; private set; }
    /// <summary>Just taken off.</summary>
    public bool Fresh { get { return Active && time - since < 200; } }
    /// <summary>Landed from a quick drop. Stays until it is read.</summary>
    public bool Impact { get { bool was = impact; impact = false; return was; } }
    bool impact;
    /// <summary>On one knee for a moment after the quick drop.</summary>
    public bool Kneeling { get { return landed >= 0; } }
    /// <summary>The player has a pose of ours.</summary>
    public bool Posing { get { return Active || Kneeling; } }
    /// <summary>Share of the kneeling pose, 0 to 1: down at once, up slowly.</summary>
    public double Knee { get { double t = time - landed, w = Kneeling ? Math.Max(0, Math.Min(1, t < KneelTime - 300 ? t / 50.0 : (KneelTime - t) / 300.0)) : 0; return w * w * (3 - 2 * w); } }
    /// <summary>Height of the hips above the ground on one knee. Standing it is 36.</summary>
    public const double KneeHeight = 19, HoverHeight = 40;
    const long KneelTime = 560, KneelMove = 220; long landed = -1;
    public readonly double[] Velocity = new double[3];
    long firstPress = -10000, since, lastMoved, dropSince, time; bool held; double lastZ, ahead, side, rise, turn, lastHeading, attack, carry, spray; bool flame;

    /// <summary>now: milliseconds, z: height of the player, heading: of the camera. True when a flight has begun or ended.</summary>
    public bool Update(Input i, long now, double dt, double z, double heading)
    {
        bool pressed = i.Jump && !held; held = i.Jump; time = now; long clock = i.Clock != 0 ? i.Clock : now;
        if (Kneeling)
        {
            Velocity[0] = Velocity[1] = 0; Velocity[2] = -40; long t = now - landed;
            if (t < KneelTime && !(t > KneelMove && (pressed || Math.Abs(i.Ahead) + Math.Abs(i.Side) > .3))) return false;
            Stop(); held = i.Jump; return true;
        }
        if (!Active)
        {
            if (!pressed) return false;
            if (now - firstPress > DoublePress) { firstPress = now; return false; }
            Active = true; Dropping = false; since = now; lastMoved = clock; lastZ = z; lastHeading = heading; ahead = side = rise = turn = attack = 0; attacking = false; caught = null; firstPress = -10000;
            Velocity[0] = Velocity[1] = 0; Velocity[2] = Climb;
            return true;
        }
        if (pressed)
        {
            if (Dropping) { Dropping = false; firstPress = -10000; }
            else if (now - firstPress <= DoublePress) { Dropping = true; dropSince = now; lastMoved = clock; firstPress = -10000; }
            else firstPress = now;
        }
        if (Math.Abs(z - lastZ) > 1) { lastZ = z; lastMoved = clock; }
        if (!i.Sink && !Dropping) lastMoved = clock;
        // a quick drop is so fast that two or three frames without a change are the ground. The clock of the game does not run on while a frame hangs.
        if (Dropping ? now - dropSince > HardSettle && clock - lastMoved >= HardStill : now - since > Settle && clock - lastMoved > Still) { bool hard = impact = Dropping; Stop(); if (hard) { landed = now; Velocity[0] = Velocity[1] = Velocity[2] = 0; } return true; }

        double l = Math.Max(1, Math.Sqrt(i.Ahead * i.Ahead + i.Side * i.Side)), a = i.Ahead / l, s = i.Side / l, up = Dropping ? -1 : (i.Jump ? 1 : 0) - (i.Sink ? 1 : 0);
        double c = Math.Cos(heading), n = Math.Sin(heading), k = 1 - Math.Exp(-Response * dt), p = 1 - Math.Exp(-PoseResponse * dt);
        Velocity[0] += ((c * a + n * s) * Speed - Velocity[0]) * k;
        Velocity[1] += ((n * a - c * s) * Speed - Velocity[1]) * k;
        Velocity[2] += (up * (Dropping ? Drop : Climb) - Velocity[2]) * Math.Min(1, 2 * k);
        Steer(a, s, p); rise += (up - rise) * p;
        double d = heading - lastHeading; d -= 2 * Math.PI * Math.Round(d / (2 * Math.PI)); lastHeading = heading;         // the heading grows to the left
        if (dt > 0) turn += (Math.Max(-1, Math.Min(1, -d / dt / 2.5)) - turn) * p;
        return false;
    }

    /// <summary>
    /// From one side to the other the body swings round to the front, or it would stand up in between. Between a side and backwards it swings round, too.
    /// Only into about the opposite direction it stands up.
    /// </summary>
    void Steer(double a, double s, double p)
    {
        double pace = Math.Sqrt(ahead * ahead + side * side), goal = Math.Sqrt(a * a + s * s);
        double way = Math.Atan2(side, ahead), swing = Math.Atan2(s, a) - way; bool back = ahead < -.3 || a < -.3;
        if (back) swing -= 2 * Math.PI * Math.Round(swing / (2 * Math.PI));
        if (back && Math.Abs(swing) > 2 || pace < .1 || goal < .1) { ahead += (a - ahead) * p; side += (s - side) * p; return; }
        way += swing * p; pace += (goal - pace) * p; ahead = pace * Math.Cos(way); side = pace * Math.Sin(way);
    }

    /// <summary>What the hands do. attacks: the game shoots, hits or sprays. heavy: a weapon for both hands. game: how the game turns the bones at the moment, or null.</summary>
    public void Hands(bool attacks, bool heavy, double dt, Dictionary<string, double[]> game = null, bool sprays = false, bool burns = false)
    {
        if (attacks) { spray = !sprays ? 0 : burns ? 1 : .5; flame = burns; }
        if (attacks && attack >= 1) { whole += dt; if (whole > .05 && game != null) caught = game; } else whole = 0;
        attacking = attacks; attack = Near(attack, attacks ? 1 : 0, (attacks ? 30 : 11) * dt); carry = Near(carry, heavy ? 1 : 0, 8 * dt); if (!attacks && attack == 0) caught = null;
    }
    static readonly Dictionary<string, double[]> none = new Dictionary<string, double[]>();
    bool attacking; double whole; Dictionary<string, double[]> caught;
    /// <summary>The bones that an attack moves.</summary>
    public static readonly string[] Attackers = { "bip01", "bip01 pelvis", "bip01 spine", "bip01 spine1", "bip01 neck", "bip01 neck1", "bip01 head", "bip01 l clavicle", "bip01 l upperarm", "bip01 l forearm", "bip01 r clavicle", "bip01 r upperarm", "bip01 r forearm" };
    /// <summary>The game ends an attack from one picture to the next. The body goes on from the last pose of it.</summary>
    Dictionary<string, double[]> After(Dictionary<string, double[]> b)
    {
        if (attack == 0 || attacking && (attack < 1 || caught == null)) return b;
        for (int i = carry > .5 ? 2 : 0; i < Attackers.Length; i++)
        {
            string n = Attackers[i]; if (n == "bip01" && spray > 0) continue; double[] r, last; if (!b.TryGetValue(n, out r)) continue; bool has = (caught ?? none).TryGetValue(n, out last);
            b[n] = attacking ? has ? Part(last, -1) : r : Part(has ? Mix(r, last, Smooth(attack)) : r, 1);
        }
        return b;
    }
    static double[] Mix(double[] a, double[] b, double w)
    {
        var m = new double[9]; for (int i = 0; i < 9; i++) m[i] = a[i] + (b[i] - a[i]) * w;
        double l = Math.Sqrt(m[0] * m[0] + m[1] * m[1] + m[2] * m[2]); if (l < 1e-3) return b; for (int i = 0; i < 3; i++) m[i] /= l;
        double d = m[0] * m[3] + m[1] * m[4] + m[2] * m[5]; for (int i = 0; i < 3; i++) m[3 + i] -= d * m[i];
        l = Math.Sqrt(m[3] * m[3] + m[4] * m[4] + m[5] * m[5]); if (l < 1e-3) return b; for (int i = 3; i < 6; i++) m[i] /= l;
        m[6] = m[1] * m[5] - m[2] * m[4]; m[7] = m[2] * m[3] - m[0] * m[5]; m[8] = m[0] * m[4] - m[1] * m[3]; return m;
    }
    static double Near(double v, double to, double t) { v += (to - v) * (1 - Math.Exp(-t)); return Math.Abs(to - v) < .02 ? to : v; }

    public void Stop() { landed = -1; Active = Dropping = false; held = true; firstPress = -10000; }

    // ---------- pose ----------
    /// <summary>
    /// All angles in degrees. Forward is positive for Tilt, Head, arms and legs, Knee and Elbow bend the natural way.
    /// </summary>
    class Pose
    {
        public double Tilt, Head, ArmL, ArmR, OutL, OutR, ElbowL, ElbowR, LegL, LegR, KneeL, KneeR, Toes;
        public double[] All { get { return new[] { Tilt, Head, ArmL, ArmR, OutL, OutR, ElbowL, ElbowR, LegL, LegR, KneeL, KneeR, Toes }; } }
    }
    static readonly double[]
        Hover = new Pose { Tilt = 4, Head = 4, ArmL = 8, ArmR = 8, OutL = 28, OutR = 28, ElbowL = 25, ElbowR = 25, LegL = 4, LegR = 22, KneeL = 10, KneeR = 48, Toes = 55 }.All,
        Forward = new Pose { Tilt = 74, Head = -52, LegL = -4, LegR = 4, KneeL = 6, KneeR = 16, Toes = 70 }.All,
        Backward = new Pose { Tilt = -24, Head = 20, ArmL = 46, ArmR = 40, OutL = 34, OutR = 38, ElbowL = 34, ElbowR = 42, LegL = 36, LegR = 20, KneeL = 24, KneeR = 44, Toes = 50 }.All,
        // to the right: the legs trail behind. To the left it is mirrored.
        Sideways = new Pose { Tilt = 52, Head = -34, LegL = -8, LegR = 6, KneeL = 14, KneeR = 38, Toes = 65 }.All,
        // both arms back along the body and a bit away from it, in every direction but straight backwards. No hand goes ahead.
        Trailing = new Pose { ArmL = -16, ArmR = -16, OutL = 26, OutR = 26, ElbowL = 14, ElbowR = 14 }.All,
        Rising = new Pose { Tilt = 0, Head = -16, ArmL = 2, ArmR = 2, OutL = 7, OutR = 7, ElbowL = 8, ElbowR = 8, LegL = 0, LegR = 8, KneeL = 5, KneeR = 22, Toes = 65 }.All,
        Fighting = new Pose { Tilt = 6, Head = 0, ArmL = 8, ArmR = 8, OutL = 28, OutR = 28, ElbowL = 25, ElbowR = 25, LegL = -6, LegR = 12, KneeL = 24, KneeR = 52, Toes = 55 }.All,
        Sinking = new Pose { Tilt = -4, Head = 32, ArmL = 168, ArmR = 168, OutL = 16, OutR = 16, ElbowL = 14, ElbowR = 14, LegL = 4, LegR = 34, KneeL = 8, KneeR = 62, Toes = 50 }.All,
        Upright = new Pose { Tilt = 2, ArmL = 5, ArmR = 5, OutL = 14, OutR = 14, ElbowL = 15, ElbowR = 15, LegL = 4, LegR = 0, KneeL = 6, KneeR = 6, Toes = 10 }.All,
        Kneel = new Pose { Tilt = 68, Head = -46, ArmL = -42, ArmR = 70, OutL = 40, OutR = 6, ElbowL = 12, ElbowR = 6, LegL = 148, LegR = 68, KneeL = 80, KneeR = 90, Toes = 10 }.All;

    /// <summary>Rotation of each bone against its parent, 9 values, rows are the axes. A tenth value is the share of it, the rest is the animation of the game.</summary>
    public Dictionary<string, double[]> Bones() { return Kneeling ? Bones(Between(Upright, Kneel, Knee), 0, 0, 0, 0, 0, time / 1000.0) : After(Bones(ahead, side, rise, time / 1000.0, turn, attack, carry, spray, flame)); }
    static double[] Between(double[] a, double[] b, double w) { var v = new double[a.Length]; for (int i = 0; i < v.Length; i++) v[i] = a[i] + (b[i] - a[i]) * w; return v; }

    /// <summary>turn: how fast the view turns, right is positive. attack: share of an attack, the game moves the upper body then. carry: share of a weapon for both hands, both hands hold it unless he races along.</summary>
    public static Dictionary<string, double[]> Bones(double ahead, double side, double rise, double seconds, double turn = 0, double attack = 0, double carry = 0, double spray = 0, bool flame = false)
    {
        double all = Math.Min(1, Math.Sqrt(ahead * ahead + side * side)), w = Smooth(all), sum = Math.Abs(ahead) + Math.Abs(side), across = sum < 1e-6 ? 0 : Smooth(Math.Abs(side) / sum);
        var to = ahead >= 0 ? Forward : Backward; var aside = side >= 0 ? Sideways : Mirrored(Sideways);
        var v = new double[to.Length]; double trail = ahead >= 0 ? 1 : Smooth(Clip(across / .5));
        for (int i = 0; i < v.Length; i++)
        {
            bool arm = i >= 2 && i <= 7; double goal = arm ? to[i] + (Trailing[i] - to[i]) * trail : to[i] + (aside[i] - to[i]) * across;
            v[i] = Hover[i] + (goal - Hover[i]) * w;
        }
        // breathing and a slow kick of the legs on the spot. Only the pose moves, the hips stay where they are.
        double calm = 1 - w, breath = Math.Sin(seconds * 1.9), late = Math.Sin(seconds * 1.9 - .6), kick = Math.Sin(seconds * 1.25);
        v[0] += 1.3 * breath * calm; v[1] -= 1.2 * late * calm;
        v[4] += 3.5 * late * calm; v[5] += 3.5 * late * calm; v[6] += 4 * breath * calm; v[7] += 4 * breath * calm;
        v[8] += 4 * kick * calm; v[9] -= 4 * kick * calm; v[10] += 5 * Math.Sin(seconds * 1.25 + 1) * calm; v[11] += 6 * Math.Sin(seconds * 1.25 - 1) * calm;
        double down = Math.Max(0, Math.Min(1, -rise)) * (1 - .7 * w), up = Math.Max(0, Math.Min(1, rise)) * (1 - w);  // both arms up on the way down and close to the body on the way up, less so at full speed
        for (int i = 0; i < v.Length; i++) { v[i] += (Sinking[i] - v[i]) * down; v[i] += (Rising[i] - v[i]) * up; }
        v[0] -= 14 * rise * Math.Max(0, ahead);                       // nose up while climbing
        for (int i = 0; i < v.Length; i++) v[i] += (Fighting[i] - v[i]) * attack;
        double both = carry * (1 - w) * (1 - down) * (1 - up);         // up and down the arms have their own pose, with a weapon, too
        for (int i = 2; i < 8; i++) v[i] += (Ready[i - 2] - v[i]) * both;
        double yaw = side * w * (ahead >= 0 ? 14 + 40 * across : 54 * across) * (1 - attack), bank = ((ahead >= 0 ? 24 - 10 * across : 16 - 2 * across) * side + 26 * turn * Math.Max(0, ahead)) * (1 - .8 * attack);
        var b = Bones(v, ahead, bank, yaw, rise, down, seconds); b["bip01 spine1"] = Flex(1.6 * breath * calm);
        double arms = 1 - attack;
        // The game turns the hips and the chest against each other to aim. With a weapon for both hands it only plays the chest in the air, so the hips
        // need the turn that they have on the ground, or the weapon points to the left. An attack with one hand moves the whole body.
        // What sprays would go to the right in the air, so the body turns back to the left.
        double angle = (AimTurn * carry - SprayTurn * spray * (1 - carry)) * attack * Math.PI / 180, own = 1 - attack * (1 - carry); b["bip01"] = Part(new[] { Math.Cos(angle), -Math.Sin(angle), 0, Math.Sin(angle), Math.Cos(angle), 0, 0, 0, 1 }, spray > 0 ? 1 : own);
        if (flame && attack > 0) b[Can] = Part(Level, attack); b["bip01 pelvis"] = Part(b["bip01 pelvis"], own);
        foreach (string n in Upper) b[n] = Part(b[n], 1 - attack);
        foreach (string s in new[] { "bip01 l ", "bip01 r " }) foreach (string n in new[] { "clavicle", "upperarm", "forearm" }) b[s + n] = Part(b[s + n], arms);
        return b;
    }
    const double SprayTurn = 10;
    /// <summary>The hand with the flamethrower as the game holds it, 9 degrees lower: the flame would go up into the sky.</summary>
    public static readonly double[] Level = Lower(new[] { .977, .161, -.140, .211, -.620, .756, .035, -.768, -.640 }, 9);
    public const string Can = "bip01 r hand";
    static double[] Lower(double[] hand, double degrees) { double a = degrees * Math.PI / 180; return Times(new[] { Math.Cos(a), 0, -Math.Sin(a), 0, 1, 0, Math.Sin(a), 0, Math.Cos(a) }, hand); }
    const double AimTurn = 27;                                                  // degrees to the right, measured on the ground
    /// <summary>Arms with a weapon for both hands: ArmL, ArmR, OutL, OutR, ElbowL, ElbowR.</summary>
    public static double[] Ready = { 42, -12, -16, 16, 58, 88 };
    static readonly string[] Upper = { "bip01 spine", "bip01 spine1", "bip01 neck", "bip01 neck1", "bip01 head" };
    static double Clip(double w) { return Math.Max(0, Math.Min(1, w)); }
    static double Smooth(double w) { return w * w * (3 - 2 * w); }
    static double[] Mirrored(double[] p) { var m = (double[])p.Clone(); for (int i = 2; i < 12; i += 2) { m[i] = p[i + 1]; m[i + 1] = p[i]; } return m; }
    static double[] Part(double[] turn, double share) { var r = new double[10]; Array.Copy(turn, r, 9); r[9] = share; return r; }

    /// <summary>Swimming backwards: both arms push the water ahead, close together, and come back wide. The legs paddle. The rest is the game's own treading of water.</summary>
    public static Dictionary<string, double[]> Row(double seconds, double share)
    {
        double t = seconds * 4.6, push = Math.Sin(t), wide = -Math.Cos(t); double[] limb = { -1, 0, 0, 0, -1, 0, 0, 0, 1 }, thigh = { -1, 0, 0, 0, 1, 0, 0, 0, -1 };
        var b = new Dictionary<string, double[]>(); b["bip01 head"] = Part(Flex(4 - 3 * push), share);
        for (int i = 0; i < 2; i++)
        {
            string s = i == 0 ? "bip01 l " : "bip01 r "; int o = i == 0 ? 1 : -1; double kick = Math.Sin(t * 1.5) * o; double[] clavicle = i == 0 ? new double[] { 0, 0, 1, 0, -1, 0, 1, 0, 0 } : new double[] { 0, 0, -1, 0, -1, 0, -1, 0, 0 };
            b[s + "clavicle"] = Part(clavicle, share);
            b[s + "upperarm"] = Part(Times(Times(limb, Times(Side(o * (34 + 24 * wide)), Flex(-(52 + 24 * push)))), Turned(clavicle)), share);
            b[s + "forearm"] = Part(Flex(-(52 - 40 * push)), share);
            b[s + "thigh"] = Part(Times(thigh, Times(Side(o * 7), Flex(-(34 + 16 * kick)))), share); b[s + "calf"] = Part(Flex(-(36 - 18 * kick)), share); b[s + "foot"] = Part(Flex(-45), share);
        }
        return b;
    }

    static Dictionary<string, double[]> Bones(double[] v, double ahead, double bank, double yaw, double rise, double down, double seconds)
    {
        // the body: x up, y ahead, z left. Everything is given against that and then converted to the parent bone.
        double[] one = { 1, 0, 0, 0, 1, 0, 0, 0, 1 }, limb = { -1, 0, 0, 0, -1, 0, 0, 0, 1 }, thigh = { -1, 0, 0, 0, 1, 0, 0, 0, -1 };
        double[] clavicleL = { 0, 0, 1, 0, -1, 0, 1, 0, 0 }, clavicleR = { 0, 0, -1, 0, -1, 0, -1, 0, 0 }, inModel = { 0, 0, 1, 1, 0, 0, 0, 1, 0 };
        var b = new Dictionary<string, double[]>();
        b["bip01"] = one;
        b["bip01 pelvis"] = Times(Times(Times(Flex(v[0]), Side(bank)), Aside(yaw)), inModel);        // leans ahead, then to the side, then turns
        foreach (string n in new[] { "bip01 spine", "bip01 spine1", "bip01 neck", "bip01 neck1" }) b[n] = one;
        b["bip01 head"] = Flex(v[1]);
        b["bip01 l clavicle"] = clavicleL; b["bip01 r clavicle"] = clavicleR;
        for (int i = 0; i < 2; i++)
        {
            string s = i == 0 ? "bip01 l " : "bip01 r "; int o = i == 0 ? 1 : -1;
            var upper = Times(limb, Times(Side(o * v[4 + i]), Flex(-v[2 + i])));
            b[s + "upperarm"] = Times(upper, Turned(i == 0 ? clavicleL : clavicleR));
            b[s + "forearm"] = Flex(-v[6 + i]);
            b[s + "thigh"] = Times(thigh, Times(Side(o * 3), Flex(-v[8 + i])));
            b[s + "calf"] = Flex(-v[10 + i]);
            b[s + "foot"] = Flex(-v[12]);
        }
        // the two tails of the coat, each with two bones. They hang down along the body and flutter, more so at speed.
        double wind = 3 + 5 * Math.Abs(ahead);
        for (int i = 0; i < 2; i++)
        {
            double t = seconds * (5 + 6 * Math.Abs(ahead)) + i * 1.3;
            b[i == 0 ? "box11" : "box14"] = Flex(-78 + 20 * Math.Max(0, ahead) + 4 * Math.Max(0, rise) + 22 * down + wind * Math.Sin(t));
            b[i == 0 ? "box12" : "box13"] = Flex(1.4 * wind * Math.Sin(t - 1.2));
        }
        return b;
    }

    /// <summary>Arms and legs of someone who is hurled through the air, seconds after the hit. The rest of the body keeps the animation of the game.</summary>
    public static Dictionary<string, double[]> Limp(double seconds)
    {
        double w = Math.Exp(-seconds * 1.1), t = seconds * 11; var v = new double[Hover.Length];
        double[] mid = { 0, 0, 70, 50, 60, 70, 45, 35, 25, 10, 50, 40, 40 }, swing = { 0, 0, 75, 85, 30, 25, 40, 35, 45, 50, 45, 40, 15 }, phase = { 0, 0, 0, 1.9, .7, 2.6, 1.2, 3.3, 1, 4, 2.1, 5.2, 0 };
        for (int i = 2; i < v.Length; i++) v[i] = mid[i] + swing[i] * w * Math.Sin(t * (1 + .07 * i) + phase[i]);
        double[] limb = { -1, 0, 0, 0, -1, 0, 0, 0, 1 }, thigh = { -1, 0, 0, 0, 1, 0, 0, 0, -1 };
        var b = new Dictionary<string, double[]>(); b["bip01 head"] = Flex(-35 + 25 * w * Math.Sin(t));
        for (int i = 0; i < 2; i++)
        {
            string s = i == 0 ? "bip01 l " : "bip01 r "; int o = i == 0 ? 1 : -1; double[] clavicle = i == 0 ? new double[] { 0, 0, 1, 0, -1, 0, 1, 0, 0 } : new double[] { 0, 0, -1, 0, -1, 0, -1, 0, 0 };
            b[s + "clavicle"] = clavicle;
            b[s + "upperarm"] = Times(Times(limb, Times(Side(o * v[4 + i]), Flex(-v[2 + i]))), Turned(clavicle));
            b[s + "forearm"] = Flex(-v[6 + i]); b[s + "thigh"] = Times(thigh, Times(Side(o * 12), Flex(-v[8 + i]))); b[s + "calf"] = Flex(-v[10 + i]); b[s + "foot"] = Flex(-v[12]);
        }
        return b;
    }

    /// <summary>Rotation in the plane of up and ahead: positive leans forward.</summary>
    public static double[] Flex(double degrees) { double a = degrees * Math.PI / 180, c = Math.Cos(a), s = Math.Sin(a); return new[] { c, s, 0, -s, c, 0, 0, 0, 1 }; }
    /// <summary>Rotation around the axis ahead: positive moves what hangs down to the left.</summary>
    public static double[] Side(double degrees) { double a = degrees * Math.PI / 180, c = Math.Cos(a), s = Math.Sin(a); return new[] { c, 0, -s, 0, 1, 0, s, 0, c }; }
    /// <summary>Rotation around the axis up: positive turns to the right.</summary>
    public static double[] Aside(double degrees) { double a = degrees * Math.PI / 180, c = Math.Cos(a), s = Math.Sin(a); return new[] { 1, 0, 0, 0, c, -s, 0, s, c }; }
    public static double[] Times(double[] a, double[] b)
    {
        var r = new double[9];
        for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) for (int k = 0; k < 3; k++) r[i * 3 + j] += a[i * 3 + k] * b[k * 3 + j];
        return r;
    }
    static double[] Turned(double[] a) { return new[] { a[0], a[3], a[6], a[1], a[4], a[7], a[2], a[5], a[8] }; }
}
