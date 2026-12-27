using System;
using System.Collections.Generic;
using System.IO;

/// <summary>
/// The skeleton Anthony: a model made of real bones with nothing in between, hung on the bones that the game moves anyway.
/// It is built from the player's own anthony.AM1 and anthony_h.AM1, of which only the cap stays. Nothing of the game is in here.
/// The layout of the texture belongs to it, docs/artwork/Skeleton.cs paints the matching pictures.
/// </summary>
public static class Bones
{
    public struct V
    {
        public double X, Y, Z; public V(double x, double y, double z) { X = x; Y = y; Z = z; }
        public static V operator +(V a, V b) { return new V(a.X + b.X, a.Y + b.Y, a.Z + b.Z); }
        public static V operator -(V a, V b) { return new V(a.X - b.X, a.Y - b.Y, a.Z - b.Z); }
        public static V operator *(V a, double k) { return new V(a.X * k, a.Y * k, a.Z * k); }
        public double Dot(V b) { return X * b.X + Y * b.Y + Z * b.Z; }
        public V Cross(V b) { return new V(Y * b.Z - Z * b.Y, Z * b.X - X * b.Z, X * b.Y - Y * b.X); }
        public double Length { get { return Math.Sqrt(Dot(this)); } }
        public V Unit { get { double l = Length; return l < 1e-9 ? new V(1, 0, 0) : this * (1 / l); } }
    }

    public struct Weight { public int Bone; public float Share; public V At, Normal; }
    public class Point { public float U, W; public Weight[] Weights; }

    /// <summary>Points and triangles that share one texture. In the file the triangles are one long strip.</summary>
    public class Mesh
    {
        public float[] Colors = new float[12], Sphere = new float[4]; public int Texture;
        public List<Point> Points = new List<Point>(); public List<int> Triangles = new List<int>();
    }

    public class Model
    {
        public int[] Head = new int[5]; public float[] Sphere = new float[4]; public List<Mesh> Meshes = new List<Mesh>(); public byte[] Tail;

        public static Model Read(byte[] file)
        {
            var m = new Model(); var r = new BinaryReader(new MemoryStream(file));
            for (int i = 0; i < 5; i++) m.Head[i] = r.ReadInt32();
            if (m.Head[0] != 500 || m.Head[2] < 1 || m.Head[2] > 16) throw new InvalidDataException("The model of Anthony looks different than expected.");
            for (int i = 0; i < 4; i++) m.Sphere[i] = r.ReadSingle();
            for (int k = 0; k < m.Head[2]; k++)
            {
                var g = new Mesh(); int strip = r.ReadInt32(), points = r.ReadInt32();
                for (int i = 0; i < 12; i++) g.Colors[i] = r.ReadSingle();
                for (int i = 0; i < 4; i++) g.Sphere[i] = r.ReadSingle();
                g.Texture = r.ReadInt32();
                var s = new int[strip + 2]; for (int i = 0; i < s.Length; i++) s[i] = r.ReadUInt16();
                for (int i = 0; i < strip; i++)
                    if (s[i] != s[i + 1] && s[i] != s[i + 2] && s[i + 1] != s[i + 2]) g.Triangles.AddRange(i % 2 == 0 ? new[] { s[i], s[i + 1], s[i + 2] } : new[] { s[i + 1], s[i], s[i + 2] });
                for (int i = 0; i < points; i++)
                {
                    var p = new Point { U = r.ReadSingle(), W = r.ReadSingle() };
                    int skip = r.ReadInt32(); p.Weights = new Weight[r.ReadInt32()]; r.BaseStream.Seek(skip * 4, SeekOrigin.Current);
                    for (int j = 0; j < p.Weights.Length; j++) p.Weights[j] = new Weight { Bone = r.ReadInt32(), Share = r.ReadSingle(), At = Vector(r), Normal = Vector(r) };
                    g.Points.Add(p);
                }
                m.Meshes.Add(g);
            }
            m.Tail = r.ReadBytes((int)(r.BaseStream.Length - r.BaseStream.Position));
            return m;
        }
        static V Vector(BinaryReader r) { return new V(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); }

        public byte[] Write()
        {
            var o = new MemoryStream(); var w = new BinaryWriter(o);
            foreach (int i in Head) w.Write(i);
            foreach (float f in Sphere) w.Write(f);
            foreach (var g in Meshes)
            {
                var s = Strip(g.Triangles);
                w.Write(s.Count - 2); w.Write(g.Points.Count);
                foreach (float f in g.Colors) w.Write(f);
                foreach (float f in g.Sphere) w.Write(f);
                w.Write(g.Texture);
                foreach (int i in s) w.Write((ushort)i);
                foreach (var p in g.Points)
                {
                    w.Write(p.U); w.Write(p.W); w.Write(0); w.Write(p.Weights.Length);
                    foreach (var x in p.Weights) { w.Write(x.Bone); w.Write(x.Share); foreach (var v in new[] { x.At, x.Normal }) { w.Write((float)v.X); w.Write((float)v.Y); w.Write((float)v.Z); } }
                }
            }
            w.Write(Tail);
            return o.ToArray();
        }

        /// <summary>Joins the triangles to one strip. Repeated points make empty triangles, every second triangle of a strip is turned.</summary>
        static List<int> Strip(List<int> t)
        {
            var s = new List<int>();
            for (int i = 0; i < t.Count; i += 3)
            {
                int a = t[i], b = t[i + 1], c = t[i + 2], n = s.Count;
                if (n > 2)
                {
                    // the last edge is shared: go on with one more point
                    int p = s[n - 2], q = s[n - 1]; bool odd = n % 2 == 1; int next = -1;
                    for (int k = 0; k < 3; k++) { int x = t[i + k], y = t[i + (k + 1) % 3], z = t[i + (k + 2) % 3]; if (odd ? x == q && y == p : x == p && y == q) next = z; }
                    if (next >= 0) { s.Add(next); continue; }
                    s.Add(q); s.Add(a);
                    if (s.Count % 2 == 1) s.Add(a);
                }
                s.Add(a); s.Add(b); s.Add(c);
            }
            return s;
        }
    }

    // ---------- tools: all shapes are given in the axes of the bone they hang on ----------
    /// <summary>Part of the texture, 0 to 1 from the top left.</summary>
    public struct Area { public double X, Y, W, H; public Area(double x, double y, double w, double h) { X = x; Y = y; W = w; H = h; } }
    public static readonly Area Shaft = new Area(.01, .52, .23, .46), Flat = new Area(.26, .52, .23, .46), Knob = new Area(.51, .52, .23, .22), Tooth = new Area(.51, .76, .23, .22), Black = new Area(.80, .80, .1, .1),
        SkullArea = new Area(.01, .01, .98, .60), JawArea = new Area(.01, .64, .28, .35), JawTeeth = new Area(.32, .64, .28, .35), Cheek = new Area(.63, .64, .14, .35), HeadBlack = new Area(.80, .85, .1, .1);
    const double Ink = .11;                                     // thickness of the outline

    class Build
    {
        public Mesh M; public int Bone; public Func<V, V> Place = v => v, Turn = v => v; public Area Dark = Black;

        /// <summary>Closed grid: rings of points, the last one of each ring repeats the first. A second, larger, black copy that is seen only from inside is the outline.</summary>
        public void Grid(V[,] p, Area a, bool outline = true)
        {
            int n = p.GetLength(0), m = p.GetLength(1); var normal = new V[n, m];
            for (int i = 0; i < n - 1; i++) for (int j = 0; j < m - 1; j++)
            {
                V f = (p[i + 1, j + 1] - p[i, j]).Cross(p[i, j + 1] - p[i + 1, j]);
                foreach (int k in new[] { 0, 1 }) foreach (int l in new[] { 0, 1 }) normal[i + k, j + l] += f;
            }
            for (int i = 0; i < n; i++) { normal[i, 0] = normal[i, m - 1] = normal[i, 0] + normal[i, m - 1]; }
            // which way is outside?
            double sum = 0; V mid = new V(); foreach (V v in p) mid += v; mid *= 1.0 / p.Length;
            for (int i = 0; i < n; i++) { V c = new V(); for (int j = 0; j < m - 1; j++) c += p[i, j]; c *= 1.0 / (m - 1); for (int j = 0; j < m; j++) sum += normal[i, j].Dot(p[i, j] - c); }
            double sign = sum < 0 ? -1 : 1; bool flip = sum < 0;
            foreach (bool dark in outline ? new[] { false, true } : new[] { false })
            {
                int start = M.Points.Count;
                for (int i = 0; i < n; i++) for (int j = 0; j < m; j++)
                {
                    V o = (normal[i, j] * sign).Unit; if (normal[i, j].Length < 1e-9) o = (p[i, j] - mid).Unit;
                    V at = dark ? p[i, j] + o * Ink : p[i, j]; Area t = dark ? Dark : a;
                    M.Points.Add(new Point { U = (float)(t.X + t.W * j / (m - 1)), W = (float)(t.Y + t.H * i / (n - 1) - 1), Weights = new[] { new Weight { Bone = Bone, Share = 1, At = Place(at), Normal = Turn(o) } } });
                }
                for (int i = 0; i < n - 1; i++) for (int j = 0; j < m - 1; j++)
                {
                    int q = start + i * m + j; bool turned = flip == dark;
                    foreach (var t in new[] { new[] { q, q + m, q + 1 }, new[] { q + 1, q + m, q + m + 1 } })
                    {
                        V x = M.Points[t[0]].Weights[0].At, y = M.Points[t[1]].Weights[0].At, z = M.Points[t[2]].Weights[0].At;
                        if ((y - x).Cross(z - x).Length < 1e-7) continue;           // at the tips
                        M.Triangles.AddRange(turned ? new[] { t[0], t[1], t[2] } : new[] { t[1], t[0], t[2] });
                    }
                }
            }
        }

        /// <summary>
        /// Tube along a curve through the points. size: half the thickness along "up" and across, at each point. smooth: steps between two points.
        /// </summary>
        public void Tube(V[] path, V up, double[][] size, Area a, int sides = 7, int smooth = 3)
        {
            var c = new List<V>(); var s = new List<double[]>(); int last = path.Length - 1;
            for (int i = 0; i < last; i++) for (int k = 0; k < smooth; k++)
            {
                double t = (double)k / smooth; V p0 = path[Math.Max(0, i - 1)], p1 = path[i], p2 = path[i + 1], p3 = path[Math.Min(last, i + 2)];
                c.Add((p1 * 2 + (p2 - p0) * t + (p0 * 2 - p1 * 5 + p2 * 4 - p3) * (t * t) + (p1 * 3 - p0 - p2 * 3 + p3) * (t * t * t)) * .5);
                double u = t * t * (3 - 2 * t); s.Add(new[] { size[i][0] + (size[i + 1][0] - size[i][0]) * u, size[i][1] + (size[i + 1][1] - size[i][1]) * u });
            }
            c.Add(path[last]); s.Add(size[last]);
            int n = c.Count; var g = new V[n + 4, sides + 1];
            for (int i = 0; i < n + 4; i++)
            {
                // two more rings at each end make it round
                int k = Math.Max(0, Math.Min(n - 1, i - 2)); V along = (c[Math.Min(n - 1, k + 1)] - c[Math.Max(0, k - 1)]).Unit;
                V side = along.Cross(up).Unit, top = side.Cross(along).Unit; double r = Math.Min(s[k][0], s[k][1]);
                double shrink = i == 0 || i == n + 3 ? 0 : i == 1 || i == n + 2 ? .72 : 1, push = i == 0 ? -r * .7 : i == 1 ? -r * .5 : i == n + 3 ? r * .7 : i == n + 2 ? r * .5 : 0;
                for (int j = 0; j <= sides; j++) { double w = 2 * Math.PI * (j % sides) / sides; g[i, j] = c[k] + along * push + top * (Math.Cos(w) * s[k][0] * shrink) + side * (Math.Sin(w) * s[k][1] * shrink); }
            }
            Grid(g, a);
        }

        public void Ball(V c, V r, Area a, int rings = 6, int sides = 8)
        {
            var g = new V[rings + 1, sides + 1];
            for (int i = 0; i <= rings; i++) for (int j = 0; j <= sides; j++)
            {
                double u = Math.PI * i / rings, w = 2 * Math.PI * (j % sides) / sides;
                g[i, j] = c + new V(-Math.Cos(u) * r.X, Math.Sin(u) * Math.Cos(w) * r.Y, Math.Sin(u) * Math.Sin(w) * r.Z);
            }
            Grid(g, a);
        }

        /// <summary>Bone of an arm or leg: thin in the middle, thick at the ends.</summary>
        public void Long(V a, V b, double shaft, double first, double second, V up)
        {
            V d = b - a; V bow = up * (shaft * .35);
            Tube(new[] { a, a + d * .06, a + d * .2 + bow * .6, a + d * .5 + bow, a + d * .8 + bow * .6, a + d * .94, b }, up,
                new[] { S(first * .8), S(first), S(shaft * 1.1), S(shaft * .9), S(shaft * 1.1), S(second), S(second * .8) }, Shaft, 8, 2);
        }
    }
    static double[] S(double a) { return new[] { a, a }; }
    static double[] S(double a, double b) { return new[] { a, b }; }
    static V P(double x, double y, double z) { return new V(x, y, z); }

    // ---------- body ----------
    const int Pelvis = 1, Spine = 2, Chest = 3, Neck = 4, Cap = 6;

    public static byte[] Body(byte[] original)
    {
        var m = Model.Read(original);
        if (m.Head[1] != 31 || m.Meshes.Count < 3) throw new InvalidDataException("The model of Anthony looks different than expected.");
        var cap = new Mesh(); var map = new Dictionary<int, int>(); var old = m.Meshes[0];
        for (int i = 0; i < old.Triangles.Count; i += 3)
        {
            var t = old.Triangles.GetRange(i, 3);
            if (!t.TrueForAll(k => Array.TrueForAll(old.Points[k].Weights, w => w.Bone == Cap))) continue;
            foreach (int k in t) { if (!map.ContainsKey(k)) { map[k] = cap.Points.Count; cap.Points.Add(old.Points[k]); } cap.Triangles.Add(map[k]); }
        }
        foreach (var g in m.Meshes) { g.Points = new List<Point>(); g.Triangles = new List<int>(); }
        // the second mesh, the coat, is drawn from both sides: an outline would cover everything there
        m.Meshes[1].Points = cap.Points; m.Meshes[1].Triangles = cap.Triangles;
        Trunk(old);
        foreach (int side in new[] { 1, -1 }) { Leg(m.Meshes[0], side); Arm(m.Meshes[2], side); }
        return m.Write();
    }

    static V Up = new V(1, 0, 0), Front = new V(0, 1, 0), Left = new V(0, 0, 1);

    /// <summary>One vertebra with the thorn at the back and the two at the sides.</summary>
    static void Vertebra(Build b, double x, double y, double r, double thorn)
    {
        b.Tube(new[] { P(x - r * .55, y, 0), P(x, y, 0), P(x + r * .55, y, 0) }, Front, new[] { S(r, r * 1.1), S(r * .8, r * .9), S(r, r * 1.1) }, Knob, 7, 1);
        b.Tube(new[] { P(x, y - r * .7, 0), P(x - thorn * .35, y - r * .7 - thorn, 0) }, Up, new[] { S(r * .5, r * .28), S(r * .3, r * .2) }, Knob, 5, 1);
        b.Tube(new[] { P(x, y - r * .5, -r * 1.9), P(x, y - r * .4, 0), P(x, y - r * .5, r * 1.9) }, Up, new[] { S(r * .25), S(r * .4), S(r * .25) }, Knob, 5, 1);
    }

    static void Trunk(Mesh mesh)
    {
        var b = new Build { M = mesh, Bone = Pelvis };
        // sacrum, then on both sides the wing, the ring in front and the seat bone. The hip joints are at z = +-4.7.
        b.Tube(new[] { P(3.6, -2, 0), P(1, -2.7, 0), P(-1.6, -2.4, 0), P(-2.8, -1.5, 0) }, Left, new[] { S(1.5, .9), S(1.2, .7), S(.7, .5), S(.3, .3) }, Flat, 7, 2);
        foreach (int s in new[] { 1, -1 })
        {
            b.Tube(new[] { P(1.8, -2.2, 1 * s), P(2.7, -1.5, 3 * s), P(2.5, .4, 4.7 * s), P(1.9, 2, 4.6 * s) }, Up, new[] { S(1.3, .5), S(2.5, .4), S(2.3, .4), S(1, .4) }, Flat, 8, 3);
            b.Ball(P(-.1, 0, 3.9 * s), P(1.5, 1.4, 1.1), Knob);
            b.Tube(new[] { P(-.3, .7, 3.7 * s), P(-1.5, 2, 2 * s), P(-2, 2.2, .35 * s) }, Up, new[] { S(.7), S(.5), S(.8, .5) }, Knob, 6, 2);
            b.Tube(new[] { P(-.6, -.6, 3.8 * s), P(-3, -1.1, 3.1 * s), P(-3.8, -.3, 2.5 * s), P(-3, 1.3, 1.3 * s), P(-2.1, 2, .6 * s) }, Left, new[] { S(.75), S(.7), S(.75), S(.45), S(.4) }, Knob, 6, 2);
        }
        b.Bone = Spine;
        for (int i = 0; i < 5; i++) Vertebra(b, .9 + i * 1.95, -1.7 + .25 * Math.Sin(i * .8), 1.15 - .03 * i, 1.1);

        b.Bone = Chest;
        for (int i = 0; i < 6; i++) Vertebra(b, .9 + i * 1.6, -2.1 - .5 * Math.Sin((i + .5) / 6 * Math.PI), .95 - .03 * i, 1.0);
        const int Ribs = 8;
        for (int i = 0; i < Ribs; i++) foreach (int s in new[] { 1, -1 })
        {
            double k = (double)i / (Ribs - 1), x = 9.6 - 10.2 * k;                          // from the top to the bottom
            double wide = 3.6 + 2.6 * Math.Sin(Math.Min(1, k * 1.5 + .12) * Math.PI / 2), deep = 2.7 + 1.7 * Math.Sin(Math.Min(1, k * 1.5 + .1) * Math.PI / 2);
            double end = i < 6 ? 158 : i == 6 ? 120 : 92, drop = 1.2 + 1.9 * k; var p = new V[8]; var z = new double[8][];
            for (int j = 0; j < 8; j++)
            {
                double t = j / 7.0, a = (14 + (end - 14) * t) * Math.PI / 180;              // 0 = back, 180 = front
                double back = i < 6 && t > .75 ? (t - .75) * 4 * 1.6 * k : 0;               // the front part climbs to the breastbone
                p[j] = P(x - drop * t * 1.3 + back * 1.6, .6 - Math.Cos(a) * deep, Math.Sin(a) * wide * s); z[j] = S(.52 - .1 * t, .27);
            }
            b.Tube(p, Up, z, Shaft, 6, 2);
        }
        b.Tube(new[] { P(9.2, 3.4, 0), P(7.6, 4.1, 0), P(4.6, 4.9, 0), P(1.6, 5.1, 0), P(.3, 4.9, 0) }, Left, new[] { S(1.2, .4), S(.85, .4), S(1, .4), S(.8, .35), S(.2, .2) }, Flat, 7, 2);
        b.Bone = Neck;
        for (int i = 0; i < 4; i++) Vertebra(b, -.2 + i * 1.35, -1.5 + i * .35, .8, .6);
    }

    /// <summary>side: 1 left, -1 right. The bones of the right side are turned, so only z changes its sign.</summary>
    static void Arm(Mesh mesh, int side)
    {
        int clavicle = side > 0 ? 7 : 13;
        // clavicle: x outwards, y back, z up on the left and down on the right side
        var b = new Build { M = mesh, Bone = clavicle };
        b.Tube(new[] { P(-.9, -3.2, -.5 * side), P(1.6, -3.3, .1 * side), P(4, -1.8, .7 * side), P(6, -.5, .8 * side) }, Left, new[] { S(.6), S(.42), S(.42), S(.55, .7) }, Shaft, 6, 3);
        b.Tube(new[] { P(3.4, 2.4, .6 * side), P(3.2, 3.2, -1.2 * side), P(2.5, 3.7, -3.6 * side), P(2, 3.7, -6.2 * side) }, Up, new[] { S(1.7, .3), S(2.1, .28), S(1.4, .28), S(.35, .25) }, Flat, 8, 3);
        b.Tube(new[] { P(1.6, 4, -1.4 * side), P(3.8, 3.4, -.3 * side), P(6.2, .7, .8 * side) }, Left, new[] { S(.25), S(.4), S(.6, .75) }, Knob, 6, 2);

        b.Bone = clavicle + 1;                                  // upper arm: x down, y back
        b.Ball(P(.2, 0, -.2 * side), P(1.25, 1.2, 1.2), Knob); b.Long(P(.6, 0, 0), P(10.9, 0, 0), .62, 1.05, 1.0, Left);
        b.Ball(P(10.9, 0, 0), P(.75, .75, 1.35), Knob);
        b.Bone = clavicle + 2;                                  // forearm
        b.Ball(P(.1, .7, 0), P(1.1, .7, .75), Knob, 5, 7);
        b.Long(P(.5, .15, -.62), P(10.4, 0, -.75), .42, .72, .66, P(0, 0, -1)); b.Long(P(.3, .3, .62), P(10.5, 0, .72), .38, .78, .52, Left);
        b.Bone = clavicle + 3;                                  // hand: x to the fingers, y to the palm, index finger at z = -2 on the left
        for (int i = 0; i < 5; i++) b.Ball(P(.1 + .75 * (i % 2), .1, (-1.2 + .6 * i) * side), P(.55, .55, .5), Knob, 4, 6);
        for (int i = 0; i < 4; i++) Finger(b, P(1.1, 0, (-1.35 + .85 * i) * side), P(3.9, 0, (-2 + 1.25 * i) * side), .3);
        Finger(b, P(.7, .4, -1.5 * side), P(1.9, 1.6, -2.4 * side), .33); Finger(b, P(2, 1.7, -2.45 * side), P(3.1, 2.7, -2.4 * side), .28); Finger(b, P(3.2, 2.8, -2.4 * side), P(3.9, 3.4, -2.1 * side), .22);
        b.Bone = clavicle + 4; Digit(b, 0);
        b.Bone = clavicle + 5; for (int i = -1; i < 2; i++) Digit(b, 1.2 * i);
    }
    static void Finger(Build b, V from, V to, double r) { V d = to - from; b.Tube(new[] { from, from + d * .5, to }, Left, new[] { S(r * 1.35), S(r * .85), S(r * 1.3) }, Shaft, 6, 2); }
    /// <summary>Three links, bent to the palm: he holds things most of the time.</summary>
    static void Digit(Build b, double z) { Finger(b, P(.15, 0, z), P(1.75, .1, z), .29); Finger(b, P(1.95, .3, z), P(2.75, 1.3, z), .26); Finger(b, P(2.75, 1.6, z), P(2.2, 2.4, z), .21); }

    static void Leg(Mesh mesh, int side)
    {
        int thigh = side > 0 ? 23 : 27; double o = -side;       // x down, y ahead, z right
        var b = new Build { M = mesh, Bone = thigh };
        b.Ball(P(0, 0, -.2 * o), P(1.15, 1.15, 1.15), Knob);
        b.Tube(new[] { P(.1, 0, 0), P(.9, 0, 1.5 * o), P(2.4, 0, 2 * o), P(6, .35, 1.5 * o), P(11, .4, .8 * o), P(15.5, .2, .2 * o), P(17.6, 0, 0), P(18.4, 0, 0) }, Front,
            new[] { S(.7), S(.9, 1), S(1, 1.1), S(.78), S(.7), S(.95, 1.05), S(1.35, 1.75), S(1.1, 1.6) }, Shaft, 8, 2);
        b.Bone = thigh + 1;
        b.Ball(P(-.3, 1.65, 0), P(1.05, .6, .95), Knob);          // kneecap
        b.Tube(new[] { P(.5, .1, 0), P(1.4, .1, 0), P(4, .3, -.15 * o), P(9, .25, -.2 * o), P(14, 0, -.2 * o), P(15.7, 0, -.2 * o) }, Front, new[] { S(1.2, 1.7), S(1.15, 1.5), S(.85, .8), S(.62), S(.65), S(.95, 1.05) }, Shaft, 8, 2);
        b.Long(P(1.7, -.7, 1.45 * o), P(16.1, -.3, 1.25 * o), .32, .55, .58, P(0, 0, o));
        b.Bone = thigh + 2;                                     // foot: x down to the sole at 7.1, y ahead
        b.Ball(P(1, .1, 0), P(1.3, 1.5, 1.15), Knob);
        b.Tube(new[] { P(5.7, -2.7, 0), P(4.6, -1.5, 0), P(3.2, .2, 0), P(3, 1.4, 0) }, Left, new[] { S(1.05, 1.2), S(1, 1.25), S(1.3, 1.3), S(1.2, .9) }, Knob, 7, 2);
        for (int i = 0; i < 4; i++) b.Ball(P(3.9 + .15 * i, 1.6 + .2 * (i % 2), (-1.35 + .9 * i) * -o), P(.75, .95, .6), Knob, 4, 6);
        for (int i = 0; i < 5; i++) Finger(b, P(4.4 + .12 * i, 2.5, (-1.4 + .7 * i) * -o), P(6.5, 7.1 - .35 * i, (-1.9 + .95 * i) * -o), i == 0 ? .48 : .34);
        b.Bone = thigh + 3;                                     // toes: x ahead, y up
        for (int i = 0; i < 5; i++)
        {
            double z = (-1.95 + .98 * i) * -o, r = i == 0 ? .42 : .3, l = 1 - .1 * i;
            Finger(b, P(.1 - .35 * i, .6, z), P(1.5 * l, .7, z), r); Finger(b, P(1.75 * l, .7, z), P(2.9 * l, .4, z), r * .85);
        }
    }

    // ---------- head ----------
    const double SkullBottom = .75, SkullTop = 8.25;
    static double Bump(double d) { d = Math.Min(1, Math.Abs(d)); d = 1 - d * d; return d * d; }
    static double Mix(double a, double b, double from, double to, double x) { double t = Math.Max(0, Math.Min(1, (x - from) / (to - from))); return a + (b - a) * t * t * (3 - 2 * t); }

    /// <summary>How deep a point on the front of the skull lies in an eye socket or the nose, 0 to 1. x: height, z: to the left. Also used to paint it.</summary>
    public static double Hole(double x, double z)
    {
        double a = Math.Abs(z), eye = Bump(Math.Sqrt(Math.Pow((x - 3.85 - .12 * (a - 1.55)) / 1.25, 2) + Math.Pow((a - 1.6) / 1.2, 2)));
        double nose = x > 3.2 || x < 1.75 ? 0 : Bump(a / (.25 + (3.2 - x) * .5)) * Bump((x - 2.35) / .9);
        return Math.Max(eye, nose);
    }

    /// <summary>Point on the skull. h: 0 bottom to 1 top, angle: 0 in front, going to the left.</summary>
    public static V Skull(double h, double angle)
    {
        double x = SkullBottom + (SkullTop - SkullBottom) * h, c = Math.Cos(angle), s = Math.Sin(angle);
        double dome = Math.Sqrt(Math.Max(0, 1 - Math.Pow(Math.Max(0, x - 4.9) / (SkullTop - 4.9), 2)));
        double front = x < 4.9 ? Mix(4.45, 4.15, 1.6, 3.6, x) + .3 * Bump((x - 5.1) / .8) : -.1 + 4.45 * dome;
        double back = x < 4.9 ? Mix(-.6, -3.75, .9, 3.9, x) : -.1 - 3.65 * dome;
        double wide = x < 4.9 ? Mix(1.95, 3.35, 1.2, 4.6, x) : 3.35 * dome;
        double e = c > 0 ? Mix(.72, .9, 2, 5.5, x) : 1, y = (front + back) / 2 + (front - back) / 2 * Math.Sign(c) * Math.Pow(Math.Abs(c), e), z = wide * Math.Sign(s) * Math.Pow(Math.Abs(s), .9);
        double cheek = Bump((x - 2.6) / .9) * Bump((Math.Abs(angle) - 1.0) / .55);
        z += Math.Sign(z) * .75 * cheek; y += .35 * cheek;
        z -= Math.Sign(z) * .45 * Bump((x - 4.5) / 1.1) * Bump((Math.Abs(angle) - 1.35) / .4);       // temples
        if (c > 0) { y -= 1.5 * Hole(x, z) * Math.Min(1, c * 2); y += .3 * Bump((x - 5.15) / .55) * Bump((Math.Abs(z) - 1.6) / 1.7); }
        if (x < 1.05) { double k = Mix(.86, 1, SkullBottom, 1.05, x); y = 1.9 + (y - 1.9) * k; z *= k; }
        return P(x, y, z);
    }

    public const int Rings = 30, Sides = 44;
    /// <summary>Height of a ring for Skull(), rings 1 to Rings + 1. They get closer to each other at the top.</summary>
    public static double RingHeight(double i) { double h = Math.Max(0, Math.Min(1, (i - 1) / Rings)); return Math.Sin(h * Math.PI / 2 * .999) * .35 + h * .65; }

    public static byte[] Head(byte[] original)
    {
        var m = Model.Read(original);
        if (m.Head[1] != 16) throw new InvalidDataException("The head of Anthony looks different than expected.");
        var g = m.Meshes[0]; g.Points.Clear(); g.Triangles.Clear(); if (m.Meshes.Count > 1) throw new InvalidDataException("The head of Anthony looks different than expected.");
        var b = new Build { M = g, Bone = 0, Dark = HeadBlack };
        var p = new V[Rings + 3, Sides + 1];
        for (int i = 0; i < Rings + 3; i++) for (int j = 0; j <= Sides; j++)
        {
            double a = 2 * Math.PI * (j % Sides) / Sides - Math.PI; if (j % Sides == 0) a = -Math.PI;
            p[i, j] = i == 0 ? P(SkullBottom + .5, 1.4, 0) : i > Rings ? P(SkullTop, -.1, 0) : Skull(RingHeight(i), a);
        }
        b.Grid(p, SkullArea);
        foreach (int s in new[] { 1, -1 }) b.Tube(new[] { P(2.7, 2.7, 2.9 * s), P(2.85, 1.2, 3.6 * s), P(3.1, -.6, 3.25 * s) }, Up, new[] { S(.45, .3), S(.3, .2), S(.35, .25) }, Cheek, 6, 3);     // cheekbone to ear

        // the jaw hangs on the bone that the game moves for speaking. Given like the skull, then converted to that bone.
        V px = P(0, 0, 1), py = P(-.12, -.9928, 0).Unit, pz = P(.9928, -.12, 0).Unit, at = P(4.08, -1.07, -.03) + px * .03 + py * -2.22 + pz * -3.35;
        b.Bone = 12; b.Turn = v => P(v.Dot(px), v.Dot(py), v.Dot(pz)); b.Place = v => b.Turn(v - at);
        b.Tube(new[] { P(3, -.5, 3.05), P(1.7, -.35, 3), P(.2, .1, 2.75), P(-.55, 1.9, 2.25), P(-.85, 3.6, 1.4), P(-.95, 4.3, 0), P(-.85, 3.6, -1.4), P(-.55, 1.9, -2.25), P(.2, .1, -2.75), P(1.7, -.35, -3), P(3, -.5, -3.05) }, P(1, .35, 0).Unit,
            new[] { S(.4), S(.55, .35), S(.75, .4), S(.7, .42), S(.7, .45), S(.85, .5), S(.7, .45), S(.7, .42), S(.75, .4), S(.55, .35), S(.4) }, JawArea, 7, 3);
        b.Tube(new[] { P(.2, 1.7, 1.85), P(.1, 3.3, 1.3), P(.05, 4.05, 0), P(.1, 3.3, -1.3), P(.2, 1.7, -1.85) }, Up, new[] { S(.42, .25), S(.45, .26), S(.45, .27), S(.45, .26), S(.42, .25) }, JawTeeth, 6, 4);
        return m.Write();
    }
}
