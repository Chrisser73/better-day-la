using System;
using System.Drawing;
using System.IO;
using System.Text;

/// <summary>--selftest works on copies of the game's settings files, --render draws the windows into PNG files.</summary>
static class SelfTest
{
    static int failed;
    static StreamWriter log;
    static void Check(string what, bool ok) { log.WriteLine((ok ? "ok     " : "FAILED ") + what); if (!ok) failed++; }
    static bool Same(string a, string b) { return Convert.ToBase64String(File.ReadAllBytes(a)) == Convert.ToBase64String(File.ReadAllBytes(b)); }

    /// <summary>dir holds dgVoodoo.conf, the FOV ini and CONFIG.DAT; orig\ holds untouched copies of them.</summary>
    public static int Run(string dir)
    {
        using (log = new StreamWriter(Path.Combine(dir, "selftest.txt")))
        {
            try { Tests(dir); } catch (Exception e) { Check(e.ToString(), false); }
            log.WriteLine(failed == 0 ? "ALL OK" : failed + " FAILED");
        }
        return failed;
    }

    /// <summary>Fly mode, copies of the saved games, and the changed game files (those only with the originals in the test folder).</summary>
    static void NewTests(string dir)
    {
        var f = new Flight(); long t = 0; Func<bool, bool, double, double, bool> step = (jump, sink, ahead, z) => { t += 20; return f.Update(new Flight.Input { Jump = jump, Sink = sink, Ahead = ahead }, t, .02, z, 0); };
        step(true, false, 0, 0); step(false, false, 0, 0); t += 1000; step(true, false, 0, 0); step(false, false, 0, 0);
        Check("Flight: two slow jumps do not take off", !f.Active);
        t += 1000; step(true, false, 0, 0); step(false, false, 0, 0); bool began = step(true, false, 0, 0);
        Check("Flight: double jump takes off", began && f.Active && f.Velocity[2] > 0);
        double h = 0; for (int i = 0; i < 100; i++) step(false, false, 1, h += 1.1);
        Check("Flight: ahead, height stays", f.Active && f.Velocity[0] > 500 && Math.Abs(f.Velocity[1]) < 1 && Math.Abs(f.Velocity[2]) < 5);
        for (int i = 0; i < 40; i++) step(false, true, 0, h -= 5);
        Check("Flight: sinks", f.Active && f.Velocity[2] < -200);
        bool ended = false; for (int i = 0; i < 40; i++) ended |= step(false, true, 0, h);
        Check("Flight: lands on the ground", ended && !f.Active);
        t += 1000; step(true, false, 0, 0); step(false, false, 0, 0); step(true, false, 0, 0); step(false, false, 0, 0); h = 0; for (int i = 0; i < 60; i++) step(true, false, 0, h += 6);
        step(false, false, 0, h); for (int i = 0; i < 30; i++) step(false, false, 0, h);
        step(true, false, 0, h); step(false, false, 0, h); step(true, false, 0, h); for (int i = 0; i < 40; i++) step(false, false, 0, h -= 9);
        Check("Flight: double jump in the air drops quickly", f.Active && f.Dropping && f.Velocity[2] < -800);
        step(true, false, 0, h); for (int i = 0; i < 60; i++) step(false, false, 0, h);
        Check("Flight: another jump stops the drop", f.Active && !f.Dropping && Math.Abs(f.Velocity[2]) < 30);
        t += 1000; step(true, false, 0, h); step(false, false, 0, h); step(true, false, 0, h); ended = false; for (int i = 0; i < 20; i++) ended |= step(false, false, 0, h);
        Check("Flight: the drop ends on the ground", ended && !f.Active && !f.Dropping);
        Check("Flight: the hard landing is reported once", f.Impact && !f.Impact);
        step(false, false, 0, 0); step(false, false, 0, 0); step(false, false, 0, 0); step(false, false, 0, 0); step(false, false, 0, 0); bool knee = f.Kneeling && f.Knee > .9; for (int i = 0; i < 60; i++) step(false, false, 0, 0);
        Check("Flight: on one knee after it, then up again", knee && !f.Posing && f.Knee == 0);
        bool straight = true;
        foreach (double a in new[] { -1.0, -.4, 0, .5, 1 }) foreach (double r in new[] { -1.0, 1 }) foreach (var b in Flight.Bones(a, .7, r, 2).Values)
        {
            var q = Flight.Times(b, new[] { b[0], b[3], b[6], b[1], b[4], b[7], b[2], b[5], b[8] });
            double det = b[0] * (b[4] * b[8] - b[5] * b[7]) - b[1] * (b[3] * b[8] - b[5] * b[6]) + b[2] * (b[3] * b[7] - b[4] * b[6]);
            for (int i = 0; i < 9; i++) straight &= Math.Abs(q[i] - (i % 4 == 0 ? 1 : 0)) < 1e-9; straight &= Math.Abs(det - 1) < 1e-9;
        }
        foreach (double a in new[] { 0, .1, .4, 1.4 }) foreach (var b in Flight.Limp(a).Values)
        {
            var q = Flight.Times(b, new[] { b[0], b[3], b[6], b[1], b[4], b[7], b[2], b[5], b[8] });
            for (int i = 0; i < 9; i++) straight &= Math.Abs(q[i] - (i % 4 == 0 ? 1 : 0)) < 1e-6;
        }
        Check("Flight: poses are pure rotations", straight);
        // rows of the hips: 0 is up along the body, 1 ahead, 2 left. As parts of up, ahead, left in the world (the model has them in another order).
        Func<double, double, double, double[]> hips = (a, sd, tn) => Flight.Times(Flight.Bones(a, sd, 0, 2, tn)["bip01 pelvis"], new double[] { 0, 1, 0, 0, 0, 1, 1, 0, 0 });
        Check("Flight: leans to where he flies", hips(0, 1, 0)[2] < -.05 && hips(0, -1, 0)[2] > .05);
        Check("Flight: banks into the curve", hips(1, .4, 0)[8] > hips(1, 0, 0)[8] - 1 && hips(1, .4, 0)[6] > .05 && hips(1, -.4, 0)[6] < -.05 && hips(1, 0, 1)[6] > .05);
        double low = 9, high = -9; for (double q = 0; q < 8; q += .1) { var hb = Flight.Bones(0, 0, 0, q)["bip01 l upperarm"]; low = Math.Min(low, hb[2]); high = Math.Max(high, hb[2]); } Check("Flight: breathes while hovering", high - low > .05 && high - low < .3);
        var hit = Flight.Bones(1, 0, 0, 2, 0, 1); Check("Flight: an attack moves the arms like the game", hit["bip01 r upperarm"][9] == 0 && hit["bip01 spine"][9] == 0 && Flight.Bones(1, 0, 0, 2)["bip01 r upperarm"][9] == 1);
        Check("Flight: weapons for both hands are held on the spot", Flight.Bones(0, 0, 0, 2, 0, 0, 1)["bip01 r forearm"][0] < .3 && Flight.Bones(1, 0, 0, 2, 0, 0, 1)["bip01 r forearm"][0] > .9);
        var bend = new Flight(); long bt = 0; Action<bool, double> bendTo = (jump, sd) => { bt += 20; bend.Update(new Flight.Input { Jump = jump, Side = sd }, bt, .02, bt, 0); }; bendTo(true, 0); bendTo(false, 0); bendTo(true, 0); for (int i = 0; i < 80; i++) bendTo(false, 1);
        double upright = 0, jerk = 0; double[] bentBefore = null; for (int i = 0; i < 80; i++) { bendTo(false, -1); var hip = Flight.Times(bend.Bones()["bip01 pelvis"], new double[] { 0, 1, 0, 0, 0, 1, 1, 0, 0 }); upright = Math.Max(upright, hip[0]); if (bentBefore != null) for (int k = 0; k < 9; k++) jerk = Math.Max(jerk, Math.Abs(hip[k] - bentBefore[k])); bentBefore = hip; }
        Check("Flight: from right to left without standing up (" + upright.ToString("0.00") + ", " + jerk.ToString("0.00") + ")", upright < .8 && jerk < .3);
        // round the whole circle in small steps: no bone jumps, and no hand is raised
        double most = 0; string where = ""; System.Collections.Generic.Dictionary<string, double[]> earlier = null;
        for (int deg = 0; deg <= 720; deg++) { double an = deg * Math.PI / 360; var now = Flight.Bones(Math.Cos(an), Math.Sin(an), 0, 2); if (earlier != null) foreach (var one in now) for (int k = 0; k < 9; k++) { double by = Math.Abs(one.Value[k] - earlier[one.Key][k]); if (by > most) { most = by; where = one.Key + " at " + deg / 2; } } earlier = now; }
        Check("Flight: no jump between any two directions (" + most.ToString("0.000") + ", " + where + ")", most < .1);
        bool low2 = true; for (int deg = 0; deg < 360; deg += 5) if (Math.Abs(deg - 180) > 25) foreach (string arm in new[] { "bip01 l ", "bip01 r " }) foreach (int two in new[] { 0, 1 }) { double an = deg * Math.PI / 180; var bb = Flight.Bones(Math.Cos(an), Math.Sin(an), 0, 2, 0, 0, two); var cl = bb[arm + "clavicle"]; var ua = Flight.Times(bb[arm + "upperarm"], cl); if (ua[0] > -.7) low2 = false; }
        Check("Flight: in every direction both arms stay at the body, also with a weapon", low2);
        var fires = new Flight(); long ft = 0; Action<bool> fly = jump => { ft += 20; fires.Update(new Flight.Input { Jump = jump }, ft, .02, ft, 0); }; fly(true); fly(false); fly(true); fly(false);
        var aimed = new System.Collections.Generic.Dictionary<string, double[]> { { "bip01 r upperarm", new double[] { 0, 1, 0, -1, 0, 0, 0, 0, 1 } } }; for (int i = 0; i < 30; i++) { fly(false); fires.Hands(true, true, .02, aimed); } double[] during = fires.Bones()["bip01 r upperarm"];
        fires.Hands(false, true, .001); fly(false); double[] after = fires.Bones()["bip01 r upperarm"]; for (int i = 0; i < 60; i++) { fly(false); fires.Hands(false, true, .02); } double[] later = fires.Bones()["bip01 r upperarm"];
        Check("Flight: after a shot the arms go on from where they were", during[9] == -1 && after[9] == 1 && Math.Abs(after[1] - 1) < .05 && Math.Abs(later[1] - 1) > .2);
        var pool = new Swimming(); long clockNow = 0; Func<bool, double, double, double, bool, bool> swim = (jump, ahead, z, water, falling) => { clockNow += 20; return pool.Update(new Flight.Input { Jump = jump, Ahead = ahead }, clockNow, .02, z, water, 0, falling); };
        Check("Swimming: not without water, not in puddles, not in a cellar", !swim(false, 0, 0, double.NaN, true) && !swim(false, 0, 0, 40, false) && !swim(false, 0, 0, 2000, false));
        Check("Swimming: begins in deep water and where there is no ground", swim(false, 0, 0, 120, false) && pool.Active && !new Swimming().Update(new Flight.Input(), 0, .02, 0, 50, 0, false) && new Swimming().Update(new Flight.Input(), 0, .02, 0, 50, 0, true));
        for (int i = 0; i < 60; i++) swim(false, 1, 0, 120, false);
        Check("Swimming: ahead and up to the surface", pool.Moving && pool.Velocity[0] > 150 && pool.Velocity[2] > 100);
        for (int i = 0; i < 90; i++) swim(false, -1, 73, 120, false); Check("Swimming: backwards is a pose of its own, and slower", !pool.Moving && pool.Backwards > .95 && pool.Velocity[0] < -150 && pool.Velocity[0] > -300);
        for (int i = 0; i < 60; i++) swim(false, 1, 73, 120, false); Check("Swimming: ahead again", pool.Moving && pool.Backwards == 0);
        Check("Swimming: jump leaves the water", swim(true, 0, 70, 120, false) && !pool.Active && pool.Velocity[2] > 200);
        for (int i = 0; i < 30; i++) swim(false, 0, 110, 120, false);
        Check("Swimming: over on the shore", !swim(false, 0, 110, 120, false) && !pool.Active);
        pool.Dive(); Check("Swimming: goes on from a flight", swim(false, 0, 0, 50, false) && pool.Active);
        string kd = Path.Combine(dir, "keys"); Directory.CreateDirectory(kd); var kc = new KeyConfig(); kc.Map["Jump"] = 0x9D; kc.Map["Action"] = 0x300; kc.Map["Npc1"] = 0; kc.Save(kd);
        var kl = KeyConfig.Load(kd); bool kept = !kl.IsDefault; foreach (var a in KeyConfig.Actions) kept &= kl.Map[a.Id] == kc.Map[a.Id];
        kl.Reset(); kl.Save(kd); Check("Keys: save, load, defaults delete the file", kept && KeyConfig.Actions.Length == 29 && Directory.GetFiles(kd).Length == 0);
        Check("Keys: names", KeyConfig.Name(0x200) == "Right mouse button" && KeyConfig.Name(0x19D).StartsWith("Left mouse button, ") && KeyConfig.Name(0) == "not assigned" && KeyConfig.Name(0x11) == "W");
        var sp = new Settings(); sp.SetSpeed(false, 5); sp.SetSpeed(true, 999); Check("Mouse slider: own limits", sp.MouseSpeed == 20 && sp.LookSpeed == 300);
        Check("Code for the cheats fits into the block", Mods.Block(0x10000000).Length == Mods.Size);
        var arms = new Eyes(); for (int i = 0; i < 100; i++) { arms.Update(0, true, .01); arms.Attack(Eyes.TireIron, false, false, .01); }
        var bn = new[] { "bip01", "bip01 pelvis", "bip01 spine", "bip01 r clavicle", "bip01 r upperarm", "bip01 r forearm", "bip01 r hand", "bip01 r finger0", "bip01 r finger1", "bip01 r thigh" }; var bo = new double[bn.Length][];
        for (int i = 0; i < bo.Length; i++) bo[i] = new double[] { 11.3, 0, 0 };
        var et = arms.Table(bn, bo, false); bool rigid = true; Func<int, double[]> spot = i => new[] { et[i].Place[9], et[i].Place[10], et[i].Place[11] };
        foreach (int i in new[] { 5, 6 }) { var p = spot(i - 1); var q = spot(i); rigid &= Math.Abs(Math.Sqrt(Math.Pow(p[0] - q[0], 2) + Math.Pow(p[1] - q[1], 2) + Math.Pow(p[2] - q[2], 2)) - 11.3) < 1e-6; }
        Check("Eyes: chest and legs stay, arms whole and in front, on the right", et[2].Kind == Eyes.Keep && et[1].Kind == Eyes.Keep && et[9].Kind == Eyes.Keep && et[3].At == 4 && rigid && et[6].Kind == Eyes.Camera && et[6].Weight > .99 && et[6].Place[10] > 8 && et[6].Place[11] < 0);
        var torso = new[] { "bip01", "bip01 pelvis", "bip01 spine", "bip01 spine1", "bip01 neck", "bip01 head", "box11" }; var torsoAt = new double[torso.Length][]; for (int i = 0; i < torsoAt.Length; i++) torsoAt[i] = new double[] { 5, 0, 0 };
        foreach (bool game in new[] { false, true }) { var whole2 = arms.Table(torso, torsoAt, game); Check("Eyes: looking down the whole body is there, only neck and head are gone", whole2[1].Kind == Eyes.Keep && whole2[2].Kind == Eyes.Keep && whole2[3].Kind == Eyes.Keep && whole2[6].Kind == Eyes.Keep && whole2[4].Kind == Eyes.Point && whole2[4].At == 4 && whole2[5].Kind == Eyes.Point && whole2[5].At == 4); }
        Check("Zoom Speed: 100 % as before, 130 % can be felt", GameProcess.ZoomFactor(100) == 1 && GameProcess.ZoomFactor(50) == .5 && Math.Abs(GameProcess.ZoomFactor(130) - 2.2) < 1e-9 && GameProcess.ZoomFactor(200) == 5);
        var self = new Eyes(); Action<double, bool> gaze = (pitch, hits) => { for (int i = 0; i < 100; i++) { self.Attack(Eyes.TireIron, hits, false, .01); self.Look(pitch, false, .01); } };
        gaze(50, false); bool ahead0 = self.Below == 0 && self.Table(bn, bo, false)[6].Kind == Eyes.Camera; gaze(80, false); var own0s = self.Table(bn, bo, false); bool itself = self.Bodily && own0s[4].Kind == Eyes.Keep && own0s[6].Kind == Eyes.Keep && own0s[3].Kind == Eyes.Keep && self.Above > 6;
        gaze(80, true); bool hits0 = self.Below == 0 && self.Above == 6; gaze(20, false); Check("Eyes: looking down at himself, a weapon comes back for an attack", ahead0 && itself && hits0 && self.Below == 0);
        // weapons for both hands: arms keep their length and end at the hands, the weapon stays in both hands, nothing jumps
        var gn = new System.Collections.Generic.List<string>(); var go = new System.Collections.Generic.List<double[]>(); foreach (string gs in new[] { "l", "r" }) foreach (string gp in new[] { "clavicle", "upperarm", "forearm", "hand", "finger0", "finger1" }) { gn.Add("bip01 " + gs + " " + gp); go.Add(new double[] { gp == "clavicle" ? .3 : gp == "upperarm" ? 6.1 : gp[0] == 'f' && gp != "forearm" ? 4 : 11.27, 0, 0 }); }
        gn.Add("bip01 pelvis"); go.Add(new double[] { 0, 0, 0 }); Func<double[], double[], double> gap = (p, q) => Math.Sqrt(Math.Pow(p[9] - q[9], 2) + Math.Pow(p[10] - q[10], 2) + Math.Pow(p[11] - q[11], 2)); Func<double[], int, int, double> rows = (p, r1, r2) => p[r1 * 3] * p[r2 * 3] + p[r1 * 3 + 1] * p[r2 * 3 + 1] + p[r1 * 3 + 2] * p[r2 * 3 + 2];
        foreach (int gun in new[] { 6, 8, 14, Eyes.Extinguisher })
        {
            var both = new Eyes(); bool whole = true, joined = true, square = true; double leap = 0, twist = 0; Eyes.Bone[] before = null;
            for (int i = 0; i < 700; i++)
            {
                both.Update(i > 100 && i < 500 ? 340 : 0, true, .01); both.Attack(gun, i > 300 && i < 360 || i > 550 && i < 600, i == 330, .01); var gt = both.Table(gn.ToArray(), go.ToArray(), false);
                for (int s = 0; s < 12; s += 6)
                {
                    whole &= Math.Abs(gap(gt[s + 1].Place, gt[s + 2].Place) - 11.27) < 1e-6; joined &= Math.Abs(gap(gt[s + 2].Place, gt[s + 3].Place) - 11.27) < 1e-6;
                    for (int b = 1; b < 4; b++) for (int r = 0; r < 3; r++) square &= Math.Abs(rows(gt[s + b].Place, r, r) - 1) < .02 && Math.Abs(rows(gt[s + b].Place, r, (r + 1) % 3)) < .02;
                    for (int r = 0; r < 3; r++) joined &= Math.Abs(gt[s + 2].Place[r] * 11.27 + gt[s + 2].Place[9 + r] - gt[s + 3].Place[9 + r]) < 1e-6;
                    if (before != null && i > 30) for (int b = 1; b < 4; b++) { leap = Math.Max(leap, gap(gt[s + b].Place, before[s + b].Place)); twist = Math.Max(twist, 1 - rows(new[] { gt[s + b].Place[3], gt[s + b].Place[4], gt[s + b].Place[5], before[s + b].Place[3], before[s + b].Place[4], before[s + b].Place[5] }, 0, 1)); }
                }
                before = gt; joined &= Math.Abs(gap(gt[3].Place, gt[9].Place) - (gun == Eyes.Extinguisher ? 25.5 : 18.6)) < .2;
            }
            Check("Eyes: both hands on weapon " + gun + ", arms whole, nothing jumps (" + leap.ToString("0.0") + ", " + twist.ToString("0.00") + ")", whole && joined && square && leap < 4 && twist < .15);
        }
        var idle = new Eyes(); for (int i = 0; i < 60; i++) { idle.Update(0, true, .01); idle.Attack(Eyes.TireIron, false, false, .01); } var it = idle.Table(gn.ToArray(), go.ToArray(), false); Check("Eyes: the empty hand hangs out of the picture", it[3].Place[9] < -.9 * it[3].Place[10] && it[9].Place[9] > -.72 * it[9].Place[10]);
        Func<int, bool, double[]> blow = (variant, held) => { var e = new Eyes(); var way = new double[100]; for (int i = 0; i < 40; i++) e.Attack(Eyes.TireIron, false, false, .01); for (int i = 0; i < 100; i++) { e.Attack(Eyes.TireIron, held || i < 85, i == 0, .01, variant); way[i] = e.Table(gn.ToArray(), go.ToArray(), false)[9].Place[9]; } return way; };
        double[] blow1 = blow(8, false), blow2 = blow(9, false), blow3 = blow(10, false), pressed = blow(8, true); double unlike = 0, unlike3 = 0, stays = 0; for (int i = 0; i < 100; i++) { unlike = Math.Max(unlike, Math.Abs(blow1[i] - blow2[i])); unlike3 = Math.Max(unlike3, Math.Abs(blow1[i] - blow3[i])); if (i < 85) stays = Math.Max(stays, Math.Abs(blow1[i] - pressed[i])); }
        Check("Eyes: three different blows, a held key does not begin one again", unlike > 3 && unlike3 > 3 && stays < 1e-9);
        var shots = new Eyes(); double widest = 0; for (int i = 0; i < 100; i++) { shots.Attack(8, i > 10 && i < 40, false, .01); widest = Math.Max(widest, shots.Spread); } Check("Eyes: a shot opens the crosshair, then it closes", widest > .7 && shots.Spread < .05);
        var opened = Settings.Opened(Settings.Crosshair(0, System.Drawing.Color.Red), 6); Check("Crosshair: opens to all four sides", Array.Exists(opened, r => r[2] == -8) && Array.Exists(opened, r => r[0] == 9) && Array.Exists(opened, r => r[3] == -8) && Array.Exists(opened, r => r[1] == 9));
        foreach (int tool in new[] { Eyes.Fist, Eyes.TireIron, Eyes.Clipper, Eyes.Bandage })
        {
            var one = new Eyes(); double leap = 0; Eyes.Bone[] before = null;
            for (int i = 0; i < 300; i++) { one.Update(0, tool != 0, .01); one.Attack(tool, i > 100 && i < 200, i == 101, .01); var gt = one.Table(gn.ToArray(), go.ToArray(), false); if (before != null && i > 40) foreach (int b in new[] { 3, 9 }) leap = Math.Max(leap, gap(gt[b].Place, before[b].Place)); before = gt; }
            Check("Eyes: attack " + tool + " flows (" + leap.ToString("0.0") + ")", leap > .3 && leap < 4);
        }
        foreach (int tool in new[] { Eyes.Fist, Eyes.TireIron, Eyes.Clipper, Eyes.Bandage, Eyes.Molotov, Eyes.Sprayer })
            for (int variant = 8; variant <= (tool == Eyes.TireIron ? 10 : 8); variant++)
            {
                var one = new Eyes(); double knick = 0; int worst = 0; bool apart = true; double yank = 0; double[] was = null;
                for (int i = 0; i < 460; i++)
                {
                    one.Update(0, tool != 0, .01); one.Attack(tool, i > 100 && i < 420, i == 101, .01, variant); var gt = one.Table(gn.ToArray(), go.ToArray(), false); if (i < 60) continue;
                    double dot = 0; for (int r = 0; r < 3; r++) { dot += gt[8].Place[r] * gt[9].Place[r]; apart &= Math.Abs(gt[8].Place[r] * 11.27 + gt[8].Place[9 + r] - gt[9].Place[9 + r]) < .6; }
                    if (was != null) { double same = (gt[9].Place[0] * was[0] + gt[9].Place[1] * was[1] + gt[9].Place[2] * was[2]); yank = Math.Max(yank, Math.Acos(Math.Max(-1, Math.Min(1, same))) * 180 / Math.PI); } was = gt[9].Place;
                    double by = Math.Acos(Math.Max(-1, Math.Min(1, dot))) * 180 / Math.PI; if (by > knick) { knick = by; worst = i; }
                }
                Check("Eyes: the wrist stays straight with " + tool + ", " + variant + " (" + knick.ToString("0") + " degrees at " + worst + ", turns " + yank.ToString("0") + ")", knick < 28 && apart && yank < 50);
            }
        et = arms.Table(bn, bo, true); Check("Eyes: a punch uses the arms of the game", et[4].Kind == Eyes.Reach && et[4].At == 5 && et[5].Kind == Eyes.Carried && et[6].Kind == Eyes.Keep && et[2].Kind == Eyes.Keep);
        var mix = new Eyes(); bool own0 = !mix.Blend(true, .02) , part = mix.Table(bn, bo, false)[6].Weight < 1; for (int i = 0; i < 10; i++) mix.Blend(true, .02); bool game0 = mix.Blend(true, .02); mix.Blend(false, .02); Check("Eyes: a blow begins and ends softly", own0 && part && game0 && mix.Table(bn, bo, false)[6].Weight < .2);
        var fist = new Eyes(); for (int i = 0; i < 100; i++) { fist.Update(0, true, .01); fist.Attack(Eyes.Molotov, false, false, .01); } Func<double> reach = () => fist.Table(bn, bo, false)[6].Place[10], raised = () => fist.Table(bn, bo, false)[6].Place[9]; double r0 = reach(), h0 = raised(), hiHand = h0, far = r0, jolt = 0, lastR = r0;
        for (int i = 0; i < 160; i++) { fist.Attack(Eyes.Molotov, i < 134, i == 0, .01); hiHand = Math.Max(hiHand, raised()); far = Math.Max(far, reach()); jolt = Math.Max(jolt, Math.Abs(reach() - lastR)); lastR = reach(); }
        Check("Eyes: a throw goes over the shoulder and far ahead, then back to rest (" + (hiHand - h0).ToString("0.0") + ", " + (far - r0).ToString("0.0") + ", " + jolt.ToString("0.0") + ", " + (reach() - r0).ToString("0.0") + ")", hiHand > h0 + 8 && far > r0 + 2 && jolt < 6 && Math.Abs(reach() - r0) < .8 && Math.Abs(raised() - h0) < .8);
        double ny, np; var cam5 = new float[] { 0, 0, 60, 0, 0, 0 }; double n1 = Aim.Near(cam5, new float[] { 500, 0, 15 }, false, out ny, out np); Check("Aim: on the body nothing pulls", n1 == 1 && ny == 0 && np == 0);
        n1 = Aim.Near(cam5, new float[] { 500, 45, 15 }, false, out ny, out np); Check("Aim: near the body it pulls to the left edge", n1 > 0 && n1 < 1 && ny > 0 && ny < 45 / 500.0); Check("Aim: far beside or too far away nothing", Aim.Near(cam5, new float[] { 500, 200, 15 }, false, out ny, out np) == 0 && Aim.Near(cam5, new float[] { 5000, 0, 15 }, false, out ny, out np) == 0);
        Check("Aim: a step is a part of the way and has a limit", Aim.Step(.1, 1, .01) > 0 && Aim.Step(.1, 1, .01) < .1 && Aim.Step(1, 1, .01) <= .01 && Aim.Slow(0) == 1 && Aim.Slow(1) < 1);
        var cr = Settings.Crosshair(1, System.Drawing.Color.Red); Check("Crosshair: bold ones have an edge", cr.Length == 8 && cr.Length <= Mods.CrossMax && Settings.Crosshair(0, System.Drawing.Color.Red).Length == 4 && new Settings { CrossColor = "00FF40" }.CrossTint.G == 255 && new Settings { CrossColor = "x" }.CrossTint.R == 255);
        var hd = new System.Collections.Generic.Dictionary<string, int> { { "font_small", 1024 }, { "gamemenu", 1024 } }; var mb = Menus.Block(0x10000000, hd); Check("HD menus: list of names", mb.Length == Menus.Size && mb[0x200] == ('f' | 32) && BitConverter.ToInt16(mb, 0x200 + 30) == 1024 && mb[0x240] == 0);
        Settings sw = new Settings { Shockwave = true, God = true }; Settings.ClearCheats(sw); Check("Settings: shockwave is off by default and cleared", !new Settings().Shockwave && !sw.Shockwave);

        string g = Path.Combine(dir, "saves"); if (Directory.Exists(g)) Directory.Delete(g, true);
        string d = Path.Combine(g, "Save\\Default"); Directory.CreateDirectory(d); File.WriteAllText(Path.Combine(d, "a.SAV"), "1"); File.WriteAllText(Path.Combine(d, "a.BMP"), "b");
        var c = new SaveCopies(g); c.Make(); File.WriteAllText(Path.Combine(d, "a.SAV"), "2"); File.WriteAllText(Path.Combine(d, "b.SAV"), "3");
        var all = c.All(); Check("Saved games: copy made", all.Count == 1 && all[0].Games == 1 && c.Current == 2);
        c.GoBack(all[0]); all = c.All();
        Check("Saved games: restored", c.Current == 1 && File.ReadAllText(Path.Combine(d, "a.SAV")) == "1" && File.Exists(Path.Combine(d, "a.BMP")) && Directory.GetDirectories(g).Length == 2);
        Check("Saved games: previous state backed up", all.Count == 2 && all.Exists(x => x.Games == 2 && x.Name != "" && File.ReadAllText(Path.Combine(x.Path, "Default\\a.SAV")) == "2"));
        Directory.Delete(g, true);

        string res = Path.Combine(dir, "unit\\unit.res"), body = Path.Combine(dir, "unit\\anthony.AM1"), hotel = Path.Combine(dir, "map\\lv7_hotelw\\lv7_hotel.pla");
        if (File.Exists(res))
        {
            var old = File.ReadAllBytes(res); bool ok = true;
            foreach (var l in Extras.Looks) if (l.Body != null) { var n = Extras.PlayAs(old, l); int diff = 0; for (int i = 0; i < n.Length; i++) if (n[i] != old[i]) diff++; ok &= n.Length == old.Length && diff > 0 && diff < 4000; }
            Check("Play As: all characters, length stays", ok);
        }
        if (File.Exists(body))
        {
            var m = Bones.Model.Read(File.ReadAllBytes(body)); var again = Bones.Model.Read(m.Write()); bool same = again.Tail.Length == m.Tail.Length;
            for (int i = 0; i < m.Meshes.Count; i++) { same &= m.Meshes[i].Points.Count == again.Meshes[i].Points.Count && Turned(m.Meshes[i]).SetEquals(Turned(again.Meshes[i])); }
            Check("Model: reading and writing changes no triangle", same);
            var bones = Bones.Model.Read(Bones.Body(File.ReadAllBytes(body))); bool good = bones.Meshes.Count == 3;
            foreach (var x in bones.Meshes) foreach (var p in x.Points) foreach (var w in p.Weights) good &= w.Bone < 31 && w.At.Length < 40 && Math.Abs(w.Normal.Length - 1) < .01;
            Check("Skeleton: valid points", good && Bones.Head(File.ReadAllBytes(Path.Combine(dir, "unit\\anthony_h.AM1"))).Length > 1000);
        }
        string menu = Path.Combine(dir, Pictures.Menu), skin = Path.Combine(dir, "texture\\unit\\aw_head.dds");
        if (File.Exists(menu)) { var o = File.ReadAllBytes(menu); var n = Pictures.MenuLogo(o); Check("Menu: logo", n != null && n.Length == 128 + 512 * 512 * 4); }
        string hud = Path.Combine(dir, Faces.File);
        if (File.Exists(hud)) { var o = File.ReadAllBytes(hud); foreach (bool bone in new[] { true, false }) { var n = Faces.Change(o, bone); var x = n == null ? null : Sheet.Load(n); var y = Sheet.Load(o); bool rest = x != null; if (rest) for (int i = 0; i < 80 * 4; i++) rest &= x.Dds[128 + (40 * 1024 + 384) * 4 + i] == y.Dds[128 + (40 * 1024 + 384) * 4 + i]; Check("Faces: " + (bone ? "skeleton" : "zombie") + ", other pictures stay", rest); } }
        Check("Menu: link inside the picture", new Rectangle(0, 0, 1228, 768).Contains(Pictures.LinkOnScreen(1228)) && new Rectangle(0, 0, 1024, 768).Contains(Pictures.LinkOnScreen(1024)));
        if (File.Exists(skin)) { var o = File.ReadAllBytes(skin); var n = Pictures.Zombie(o); Check("Zombie: skin", n.Length > 128 + BitConverter.ToInt32(o, 12) * BitConverter.ToInt32(o, 16) * 4 && BitConverter.ToInt32(n, 88) == 32); }
        if (File.Exists(hotel)) { string o = File.ReadAllText(hotel, Encoding.GetEncoding(28591)), n = Extras.OpenHotel(o); Check("Hotel: exit moved, borders gone", n.Contains("26900.00") && !n.Contains("m1_hotel_border") && n.Length < o.Length); }
    }

    /// <summary>With the arrow keys or a controller every button of the launcher can be reached, in every section.</summary>
    /// <summary>Every open list has to stay inside the window.</summary>
    static void ListTests(string dir)
    {
        const System.Reflection.BindingFlags Inside = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance; var bad = new System.Collections.Generic.List<string>(); int lists = 0;
        using (var form = new LauncherForm(dir, new Size(1920, 1200), 1))
            foreach (string id in new[] { "0format", "0res", "1aa", "1af", "1fps", "1fov", "2input", "2zone", "4as" })
            {
                form.S = new Settings { Section = id[0] - '0', Input = "xbox" }; form.Unfold(id.Substring(1)); form.Render().Dispose(); int rows = 0;
                foreach (object h in (System.Collections.IEnumerable)typeof(LauncherForm).GetField("hots", Inside).GetValue(form))
                    if (((string)h.GetType().GetField("Id").GetValue(h)).Contains("#")) { rows++; var r = (RectangleF)h.GetType().GetField("R").GetValue(h); if (r.Top < 8 || r.Bottom > 582 || r.Height < 20) bad.Add(id); }
                if (rows > 0) lists++;
            }
        Check("Lists stay inside the window, " + lists + " open" + (bad.Count > 0 ? ": not " + string.Join(", ", bad.ToArray()) : ""), bad.Count == 0 && lists == 9);
    }

    static void SteerTests(string dir)
    {
        const System.Reflection.BindingFlags Inside = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance; var type = typeof(LauncherForm);
        using (var form = new LauncherForm(dir, new Size(1920, 1200), 1))
            for (int n = 0; n < 5; n++) foreach (string input in new[] { "keyboard", "xbox" })
            {
                form.S = new Settings { Section = n, Cheats = true, Windowed = true, Input = input }; form.Render().Dispose();
                var all = new System.Collections.Generic.List<string>(); foreach (object h in (System.Collections.IEnumerable)type.GetField("hots", Inside).GetValue(form)) all.Add((string)h.GetType().GetField("Id").GetValue(h));
                var hover = type.GetField("hover", Inside); var steer = type.GetMethod("Steer", Inside); var seen = new System.Collections.Generic.HashSet<string> { "start" }; var open = new System.Collections.Generic.Queue<string>(seen);
                while (open.Count > 0) { string from = open.Dequeue(); foreach (byte k in new[] { MenuPad.Left, MenuPad.Up, MenuPad.Right, MenuPad.Down }) { hover.SetValue(form, from); steer.Invoke(form, new object[] { k }); string to = (string)hover.GetValue(form); if (seen.Add(to)) open.Enqueue(to); } }
                all.RemoveAll(seen.Contains);
                Check("Everything within reach without a mouse, section " + n + " " + input + (all.Count > 0 ? ": not " + string.Join(", ", all.ToArray()) : ""), all.Count == 0);
            }
    }

    /// <summary>All triangles, each beginning with its smallest number, so that the direction counts but not the start.</summary>
    static System.Collections.Generic.HashSet<string> Turned(Bones.Mesh m)
    {
        var l = new System.Collections.Generic.HashSet<string>();
        for (int i = 0; i < m.Triangles.Count; i += 3) { int a = m.Triangles[i], b = m.Triangles[i + 1], c = m.Triangles[i + 2]; while (a > b || a > c) { int x = a; a = b; b = c; c = x; } l.Add(a + "," + b + "," + c); }
        return l;
    }

    static void Tests(string dir)
    {
        NewTests(dir); ListTests(dir); SteerTests(dir);
        var f = new GameFiles(dir);
        string conf = Path.Combine(dir, GameFiles.Conf), fov = Path.Combine(dir, GameFiles.Fov), o = Path.Combine(dir, "orig");
        var s = new Settings { Width = 1600, Height = 900, Stretch = false, AntiAlias = 3, Filter = 3, Fps = 1, Fov = 2, VSync = true };
        string hdFont = Path.Combine(dir, Menus.HdFolder, "font_small.dds"), font = Path.Combine(dir, Menus.Folder, "font_small.dds"); byte[] smallFont = File.ReadAllBytes(font);
        f.Apply(s);
        if (File.Exists(hdFont)) Check("HD menus: sizes known although the files are replaced", f.HdMenus.ContainsKey("font_small") && f.HdMenus["font_small"] == 1024 && new FileInfo(font).Length > smallFont.Length);
        string t = File.ReadAllText(conf), i = File.ReadAllText(fov);
        string dx = t.Substring(t.IndexOf("[DirectX]")), glide = t.Substring(t.IndexOf("[Glide]"), t.IndexOf("[DirectX]") - t.IndexOf("[Glide]"));
        Check("Resolution only in the DirectX part", dx.Contains("= h:1600, v:900") && !glide.Contains("h:1600, v:900") && glide.Contains("= unforced"));
        Check("Anti-aliasing, filter, VSync", dx.Contains("= 8x") && dx.Contains("Filtering                           = 16") && dx.Contains("ForceVerticalSync                   = true"));
        Check("Full screen without mode switch, bars, frame rate", t.Contains("= fake") && t.Replace("\r", "").Contains("= stretched_ar\n") && System.Text.RegularExpressions.Regex.IsMatch(t, @"(?m)^FPSLimit +=\s60\r?$"));
        Check("No black frame", System.Text.RegularExpressions.Regex.IsMatch(t, @"(?m)^DeframerSize +=\s0\r?$"));
        Check("Mode registered", t.Contains("= 1366x768@60"));
        Check("FOV-Fix", i.Contains("Width=1600") && i.Contains("Height=900") && i.Contains("FOVFactor=1.2"));
        Check("Number of lines unchanged", t.Split('\n').Length == File.ReadAllText(Path.Combine(o, GameFiles.Conf)).Split('\n').Length);
        Check("Backup is the original", Same(Path.Combine(f.BackupDir, GameFiles.Conf), Path.Combine(o, GameFiles.Conf)));
        Check("Crash is noticed", new GameFiles(dir).NeedsRestore);
        Func<string, string, string> val = (text, key) => System.Text.RegularExpressions.Regex.Match(text, @"(?m)^" + key + @"[ \t]*=[ \t]*([^\r\n]*)").Groups[1].Value;
        Check("Full screen stays full screen", val(t, "FullScreenMode") == "true" && val(t, "AppControlledScreenMode") == "true");
        f.Restore(); f.Apply(new Settings { Windowed = true }); string wt = File.ReadAllText(conf);
        Check("Fenstermodus", val(wt, "FullScreenMode") == "false" && val(wt, "CaptureMouse") == "false" && val(wt, "FreeMouse") == "true" && val(t, "CaptureMouse") == "true" && val(t, "FreeMouse") == "false");
        Check("Window fits on the desktop", GameProcess.FitWindow(new Size(1920, 1200), new Size(1904, 1100)) == new Size(1760, 1100) && GameProcess.FitWindow(new Size(1280, 800), new Size(1904, 1100)) == new Size(1280, 800));
        f.Apply(new Settings { Width = 1024, Height = 768, Stretch = true });      // second start after a crash
        Check("Backup not overwritten after a crash", Same(Path.Combine(f.BackupDir, GameFiles.Conf), Path.Combine(o, GameFiles.Conf)));
        f.Restore();
        Check("Back to the original", Same(conf, Path.Combine(o, GameFiles.Conf)) && Same(fov, Path.Combine(o, GameFiles.Fov)) && !f.NeedsRestore);
        Check("CONFIG.DAT untouched", Same(Path.Combine(dir, GameFiles.Cfg), Path.Combine(o, GameFiles.Cfg)));
        File.WriteAllText(conf, "[General]\r\nkaputt = 1\r\n");
        bool threw = false; try { f.Apply(s); } catch (InvalidDataException) { threw = true; }
        Check("Unknown file stays untouched", threw && !f.NeedsRestore && File.ReadAllText(conf) == "[General]\r\nkaputt = 1\r\n");
        File.Copy(Path.Combine(o, GameFiles.Conf), conf, true);

        PadTests(dir);
        var st = new Settings { DeadZone = 4 }; var ps = new PadState { LX = 32768 + 6000, RX = 65535, RY = 0 }; st.AdjustSticks(ps, false);
        Check("Dead zone: small movement is gone, full diagonal stays", ps.LX == 32768 && ps.LY == 32768 && ps.RX > 65000 && ps.RY < 500);
        ps = new PadState { LX = 65535, LY = 32768 + 8000 }; new Settings { DeadZone = 1 }.AdjustSticks(ps, false); var plain = new PadState { LX = 33000, RY = 100 }; new Settings().AdjustSticks(plain, false);
        Check("Dead zone: full push reaches the edge, unchanged without a zone", ps.LX > 64500 && ps.LY > 32768 && plain.LX == 33000 && plain.RY == 100);
        var up = new PadState { LY = 0, RY = 0 }; new Settings { InvertLook = true }.AdjustSticks(up, false); var sw = new PadState { LY = 0, RY = 0 }; new Settings { InvertLook = true }.AdjustSticks(sw, true);
        Check("Inverted look, also with swapped sticks", up.LY == 0 && up.RY == 65535 && sw.LY == 65535 && sw.RY == 0);
        Check("Intro: jump lands behind the loop", GameProcess.IntroCode.Length == 16 && GameProcess.IntroSkip.Length == 16 && GameProcess.IntroAt + 16 + BitConverter.ToInt32(GameProcess.IntroSkip, 12) == 0x5C3467);
        string opt = Path.Combine(dir, "opt.ini"); new Settings { SkipIntro = true, InvertLook = true, DeadZone = 3 }.Save(opt); var op = Settings.Load(opt); File.Delete(opt);
        Check("Save new options", op.SkipIntro && op.InvertLook && op.DeadZone == 3);
        Check("Internal width", GameFiles.InnerWidth(new Settings { Width = 1920, Height = 1200 }) == 1228 && GameFiles.InnerWidth(new Settings { Width = 1024, Height = 768 }) == 1024);
        var scr = new Size(1920, 1200);
        for (int k = 0; k < 3; k++) foreach (var r in Settings.Resolutions(k, scr)) Check("fits: " + r.Width + "x" + r.Height, r.Width <= 1920 && r.Height <= 1200 && Settings.FormatOf(r.Width, r.Height) == k);
        string ini = Path.Combine(dir, "launcher.ini");
        s.Cheats = s.God = s.Levels = true; s.Save(ini);
        var l = Settings.Load(ini);
        Check("Save and load settings", l.Width == 1600 && l.Height == 900 && !l.Stretch && l.AntiAlias == 3 && l.Filter == 3 && l.Cheats && l.God && !l.Ammo && l.Fps == 1 && l.Fov == 2);
        string look = Path.Combine(dir, "look.ini"); new Settings { LookSpeed = 170 }.Save(look); int kept = Settings.Load(look).LookSpeed;
        File.WriteAllText(look, "LookSpeed=9999"); int high = Settings.Load(look).LookSpeed; File.WriteAllText(look, "LookSpeed=-5"); int low = Settings.Load(look).LookSpeed; File.Delete(look);
        using (var form = new LauncherForm(dir, new Size(1920, 1200), 1f))
        {
            form.S = new Settings { Section = 2, Input = "xbox" }; form.Render().Dispose();
            Action<string, int, int> mouse = (m, x, my) => typeof(LauncherForm).GetMethod(m, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(form, new object[] { new System.Windows.Forms.MouseEventArgs(System.Windows.Forms.MouseButtons.Left, 1, x, my, 0) });
            int line = 34 + 2 * 50 + 53 + 67;                                   // two folded sections, head, slider
            mouse("OnMouseMove", 700, line); int hoverOnly = form.S.LookSpeed;
            mouse("OnMouseDown", 646, line); int middle = form.S.LookSpeed;
            mouse("OnMouseMove", 2000, line + 200); int end = form.S.LookSpeed; mouse("OnMouseUp", 2000, line);
            mouse("OnMouseMove", 600, line); int let = form.S.LookSpeed;
            form.Render().Dispose(); mouse("OnMouseDown", 830, line);
            form.S = new Settings(); form.Render().Dispose();
            int row = 36 + 58 + 85 + 16; mouse("OnMouseDown", 700, row); bool off = form.S.LockMouse && !form.S.Windowed;      // full screen: no effect
            mouse("OnMouseDown", 480, row); form.Render().Dispose(); mouse("OnMouseDown", 700, row);
            Check("Lock Mouse: only available in a window", off && form.S.Windowed && !form.S.LockMouse);
            bool dpi = form.S.HighDpi; mouse("OnMouseDown", 700, 36 + 58 + 236 + 16);
            Check("High DPI: on by default, a click turns it off", dpi && !form.S.HighDpi);
            Check("High DPI: layers", GameProcess.Layers(null, false) == null && GameProcess.Layers(null, true) == "HIGHDPIAWARE" && GameProcess.Layers("RunAsInvoker", true) == "RunAsInvoker HIGHDPIAWARE"
                && GameProcess.Layers("~ HighDpiAware", true) == "~ HighDpiAware" && GameProcess.Layers("RunAsInvoker", false) == "RunAsInvoker");
            form.S = new Settings { Section = 2, Input = "xbox" }; form.S.LookSpeed = let;
            form.Render().Dispose(); mouse("OnMouseDown", 830, line);
            Check("Look Speed: drag, release, reset (" + middle + ", " + end + ")", hoverOnly == 100 && middle == 180 && end == 300 && let == 300 && form.S.LookSpeed == 100);
        }
        string zs = Path.Combine(dir, "zoom.ini"); new Settings { ZoomSpeed = 220 }.Save(zs); int zk = Settings.Load(zs).ZoomSpeed; File.WriteAllText(zs, "ZoomSpeed=9999"); int zh = Settings.Load(zs).ZoomSpeed; File.Delete(zs);
        using (var form = new LauncherForm(dir, new Size(1920, 1200), 1f))
        {
            form.S = new Settings { Section = 2, Input = "xbox" }; form.Render().Dispose(); int zl = 34 + 2 * 50 + 53 + 67 + 34;
            Action<string, int> mouse = (m, x) => typeof(LauncherForm).GetMethod(m, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(form, new object[] { new System.Windows.Forms.MouseEventArgs(System.Windows.Forms.MouseButtons.Left, 1, x, zl, 0) });
            mouse("OnMouseMove", 700); mouse("OnMouseDown", 646); int mid = form.S.ZoomSpeed; mouse("OnMouseMove", 2000); int far = form.S.ZoomSpeed; mouse("OnMouseUp", 2000); form.Render().Dispose(); mouse("OnMouseDown", 830);
            Check("Version: the file has the one the window shows", System.Diagnostics.FileVersionInfo.GetVersionInfo(typeof(LauncherForm).Assembly.Location).FileVersion == Release.Version);
            Check("Zoom Speed: saved, limited, drag, reset", zk == 220 && zh == 500 && mid == 280 && far == 500 && form.S.ZoomSpeed == 100 && form.S.LookSpeed == 100);
        }
        Check("Look Speed: saved and limited", kept == 170 && high == 300 && low == 50 && new Settings().LookSpeed == 100);
        Check("Cheat-Schalter", GameProcess.FlagsFor(l) == 19 && GameProcess.FlagsFor(new Settings { God = true }) == 0);
        File.WriteAllText(ini, "AntiAlias=99\r\nWidth=abc\r\nUnsinn\r\n");
        l = Settings.Load(ini);
        Check("Broken launcher.ini", l.AntiAlias == 0 && l.Width == 1920);
        File.Delete(ini);
    }

    static void PadTests(string dir)
    {
        Check("Recognize the controller", Pads.KindOf(0x57E, 0x2069, 0) == PadKind.Switch2Pro && Pads.KindOf(0x57E, 0x2009, 7) == PadKind.SwitchPro && Pads.KindOf(0x54C, 0x9CC, 5) == PadKind.DS4
            && Pads.KindOf(0x54C, 0xCE6, 6) == PadKind.DualSense && Pads.KindOf(0x45E, 0xB12, 3) == PadKind.Xbox && Pads.KindOf(1, 2, 1) == PadKind.Xbox);
        Check("Recognize more controllers", Pads.KindOf(0x54C, 0xDF2, 6) == PadKind.DualSense && Pads.KindOf(0x28DE, 0x1302, 12) == PadKind.Steam && Pads.KindOf(0x28DE, 0x1304, 12) == PadKind.Steam && Pads.KindOf(0x28DE, 0x1102, 12) == PadKind.Steam
            && Pads.KindOf(0x28DE, 0x11FF, 12) == PadKind.Xbox && Pads.KindOf(0x2DC8, 0x6009, 1) == PadKind.EightBitDo && Pads.KindOf(0x2DC8, 0x6012, 1) == PadKind.Xbox && Pads.KindOf(0x37D7, 0x2401, 1) == PadKind.Xbox && Pads.KindOf(0x45E, 0xB00, 3) == PadKind.Xbox);
        Check("Names and short names for every controller", Pads.Names.Length == Enum.GetValues(typeof(PadKind)).Length && Pads.Codes.Length == Pads.Names.Length);
        Check("Offer back buttons only when the controller reports them", !Pads.Has(PadKind.Xbox, Btn.GR) && !Pads.Has(PadKind.DualSense, Btn.GR2) && !Pads.Has(PadKind.Steam, Btn.GL) && Pads.Has(PadKind.Switch2Pro, Btn.GR) && Pads.Has(PadKind.DS4, Btn.Touch));
        Check("SDL3 starts", Pads.Init());
        Check("winmm.dll comes from Windows", !Array.Exists(ModuleFiles(), m => m.EndsWith("winmm.dll", StringComparison.OrdinalIgnoreCase) && m.IndexOf(@"\Windows\", StringComparison.OrdinalIgnoreCase) < 0));
        foreach (PadKind k in Enum.GetValues(typeof(PadKind)))
        {
            if (k == PadKind.Keyboard) continue;
            string f = PadConfig.FileFor(dir, k);
            var c = new PadConfig(k); c.Save(dir);
            Check(k + ": defaults without a file", !File.Exists(f) && PadConfig.Load(dir, k).IsDefault);
            int i = 0; foreach (var a in GameAction.All) c.Map[a.Id] = (Btn)(i++ % 17 - 1);
            c.SwapSticks = true; c.Save(dir);
            var l = PadConfig.Load(dir, k); bool same = l.SwapSticks;
            foreach (var a in GameAction.All) same &= l.Map[a.Id] == c.Map[a.Id];
            Check(k + ": save and load the layout", same);
            l.Reset(); l.Save(dir);
            Check(k + ": defaults delete the file", !File.Exists(f));
        }
        var rows = new System.Collections.Generic.HashSet<int>(); foreach (var a in GameAction.All) rows.Add(a.Row);
        Check("29 actions of the game and 4 of our own, each once", rows.Count == 33 && GameAction.All.Length == 33 && rows.Contains(1) && rows.Contains(33));

        foreach (PadKind k in Enum.GetValues(typeof(PadKind)))
        {
            if (k == PadKind.Keyboard) continue;
            var c = new PadConfig(k); int n = 0; string extras = "";
            for (int b = 16; b < Pads.Buttons; b++) if (Pads.Labels(k)[b] != null) { c.Map[GameAction.All[n++].Id] = (Btn)b; extras += " " + Pads.Labels(k)[b]; }
            c.Save(dir); var loaded = PadConfig.Load(dir, k); bool same = true; foreach (var a in GameAction.All) same &= loaded.Map[a.Id] == c.Map[a.Id];
            File.Delete(PadConfig.FileFor(dir, k));
            Check(k + ": extra buttons saved and loaded:" + extras, same && n > 0 && Pads.Labels(k).Length == Pads.Buttons && Pads.GameNumber.Length == Pads.Buttons);
        }
        foreach (PadKind k in Enum.GetValues(typeof(PadKind)))
        {
            if (k == PadKind.Keyboard) continue;
            var c = new PadConfig(k); bool sw = Pads.NintendoLayout(k);
            Check(k + ": default attack " + Pads.Label(k, c.Map["Attack"]) + ", weapon select " + Pads.Label(k, c.Map["WeaponSelect"]),
                c.IsDefault && c.Map["Attack"] == (sw ? Btn.Y : Btn.X) && c.Map["WeaponSelect"] == (sw ? Btn.X : Btn.Y) && c.Map["Action"] == Btn.A && c.Map["Jump"] == Btn.B);
        }
        {
            var order = new[] { Btn.B, Btn.A, Btn.Y, Btn.X, Btn.RB, Btn.RT, Btn.Start, Btn.R3, Btn.Down, Btn.Right, Btn.Left, Btn.Up, Btn.LB, Btn.LT, Btn.Back, Btn.L3, Btn.Guide, Btn.Misc, Btn.GR, Btn.GL, Btn.C };
            bool single = true; var middle = new byte[] { 9, 0, 0, 0, 0, 0, 0x00, 0x08, 0x80, 0x00, 0x08, 0x80 };
            for (int i = 0; i < order.Length; i++)
            {
                var r = (byte[])middle.Clone(); r[3 + i / 8] = (byte)(1 << i % 8); var p = Switch2Usb.Parse(r, Switch2Usb.Usual());
                single &= p.Down[(int)order[i]] && Array.FindAll(p.Down, d => d).Length == 1;
            }
            Check("Switch 2 Pro: every button recognized", single);
            var m = Switch2Usb.Parse(middle, Switch2Usb.Usual());
            var e1 = Switch2Usb.Parse(new byte[] { 9, 0, 0, 0, 0, 0, 0xFF, 0xFF, 0xFF, 0, 0, 0 }, Switch2Usb.Usual());
            Check("Switch 2 Pro: sticks in the middle and at the edge, up is 0", m.LX == 32768 && m.LY == 32768 && m.RX == 32768 && m.RY == 32768 && e1.LX == 65535 && e1.LY <= 1 && e1.RX <= 1 && e1.RY == 65535);
            var cal = Switch2Usb.Usual(); var blank = new byte[9]; for (int i = 0; i < 9; i++) blank[i] = 0xFF;
            Check("Switch 2 Pro: empty calibration is rejected", !Switch2Usb.Calibrate(blank, 0, cal, 0) && !Switch2Usb.Calibrate(new byte[9], 0, cal, 6) && cal[0] == 2048 && cal[6] == 2048);
        }
        Check("Menu button: closes the panel again", Ingame.Closes(Btn.Back) && Ingame.KeyFor(Btn.Back, Btn.Back) == 0 && Ingame.KeyFor(Btn.B, Btn.Back) == 0x1B && Ingame.KeyFor(Btn.Back, Btn.Y) == 0x1B);
        using (var pf = new PanelForm(new System.Collections.Generic.List<Ingame.Row>(new Ingame.Row[8]), new Rectangle(0, 0, 1280, 800)))
            Check("Panel: the row under the pointer", pf.RowAt(pf.Middle(0)) == 0 && pf.RowAt(pf.Middle(7)) == 7 && pf.RowAt(new PointF(50, 5)) == -1 && pf.RowAt(new PointF(50, pf.Height - 5)) == -1 && pf.Inside(new PointF(-500, 9999)).X > 0 && pf.Inside(new PointF(-500, 9999)).Y < pf.Height);
        var ways = new MouseWatch(); ways.Moved(3, -2); ways.Moved(4, -2); Check("Mouse: way since the last look", ways.Take() == new Point(7, -4) && ways.Take() == Point.Empty && !ways.Active); ways.Moved(9, 0); ways.Moved(9, 0); Check("Mouse: in use after a real movement", ways.Active); ways.Dispose(); var shaken = new MouseWatch(); for (int i = 0; i < 40; i++) shaken.Moved(i % 2 == 0 ? 3 : -3, 0); Check("Mouse: trembling is no movement", !shaken.Active); shaken.Dispose();
        Check("Menu button: A still selects", !Ingame.Closes(Btn.A) && Ingame.KeyFor(Btn.A, Btn.A) == 0x0D && !Ingame.Closes(Btn.None));
        string log = ""; var mp = new MenuPad((k, on) => log += (on ? "+" : "-") + k.ToString("X2") + " ");
        Func<PadState, bool, long, PadState> step = (s, m, ms) => { log = ""; return mp.Update(s, m, ms); };
        Func<Btn, PadState> with = b => { var s = new PadState(); s.Down[(int)b] = true; return s; };
        var idle = new PadState();
        step(idle, true, 0); step(with(Btn.Down), true, 10); string down = log; step(with(Btn.Down), true, 70); string up = log;
        step(with(Btn.Down), true, 300); string quiet = log; step(with(Btn.Down), true, 420); string again = log; step(idle, true, 430);
        Check("Menu: D-pad presses an arrow key, holding repeats it", down == "+28 " && up == "-28 " && quiet == "" && again == "+28 " && log == "-28 ");
        step(new PadState { LY = 0 }, true, 500); string stick = log; step(idle, true, 600); step(new PadState { LX = 65535 }, true, 700);
        Check("Menu: left stick", stick == "+26 " && log == "+27 "); step(idle, true, 800);
        bool hidden = step(with(Btn.A), true, 900) == null; string enter = log; step(idle, true, 950); string enterUp = log; step(with(Btn.B), true, 1000);
        Check("Menu: A is Enter, B is Escape, the game does not see the controller", hidden && enter == "+0D " && enterUp == "-0D " && log == "+1B ");
        var after = step(with(Btn.B), false, 1100); string released = log; step(idle, false, 1200); var free = step(with(Btn.B), false, 1300);
        Check("After the menu a button counts only after its release", released == "-1B " && !after.Down[(int)Btn.B] && free.Down[(int)Btn.B] && log == "");
        step(with(Btn.Start), true, 1400); string opened = log; step(null, true, 1500);
        Check("The button that opens the menu does not close it at once", opened == "" && log == "");

        string src = "Pull left trigger or press | to JUMP.\r\n~\r\n109|RECRUIT|1|Press White button to give BANDAGES to others.\r\nANTHONY: Move with left and right thumbstick.\r\n";
        var ds = new PadConfig(PadKind.DualSense);
        Check("Hint PlayStation", Hints.Translate(src, ds, false).StartsWith("Press Circle or L2 to JUMP.\r\n~\r\n109|RECRUIT|1|Press L1 to give BANDAGES to others.\r\nANTHONY: Move with left"));
        Check("Hint with icons", Hints.Translate(src, ds, true).StartsWith("Press | or \xB1 to JUMP."));
        ds.Map["JumpAlt"] = Btn.None; Check("Hint with one button", Hints.Translate(src, ds, false).StartsWith("Press Circle to JUMP."));
        Check("Hint keyboard", Hints.Translate(src, new PadConfig(PadKind.Keyboard), false).StartsWith("Press SPACE to JUMP."));

        if (!File.Exists(Path.Combine(dir, Hints.Font))) { Check("Game files for the hints are missing in the test folder", false); return; }
        var names = new System.Collections.Generic.List<string>(Directory.GetFiles(Path.Combine(dir, "script"), "*.dl?", SearchOption.AllDirectories));
        names.AddRange(Directory.GetFiles(Path.Combine(dir, "Resource"))); names.Add(Path.Combine(dir, Hints.Font)); names.Add(Path.Combine(dir, Hints.FontTable));
        var before = new System.Collections.Generic.Dictionary<string, byte[]>(); foreach (string n in names) before[n] = File.ReadAllBytes(n);
        var files = new GameFiles(dir);
        foreach (PadKind k in Enum.GetValues(typeof(PadKind)))
        {
            files.Apply(new Settings(), new PadConfig(k));
            int changed = 0, left = 0;
            foreach (string n in names)
            {
                if (Convert.ToBase64String(File.ReadAllBytes(n)) != Convert.ToBase64String(before[n])) changed++;
                if (n.IndexOf("level1.dl") > 0) foreach (string bad in new[] { "trigger", "X BUTTON" }) if (File.ReadAllText(n, System.Text.Encoding.GetEncoding(28591)).Contains(bad)) left++;
            }
            new GameFiles(dir).Restore();
            int wrong = 0; foreach (string n in names) if (Convert.ToBase64String(File.ReadAllBytes(n)) != Convert.ToBase64String(before[n])) wrong++;
            Check(k + ": " + changed + " files changed, afterwards all as before", changed >= 6 && left == 0 && wrong == 0);
        }
    }

    static string[] ModuleFiles()
    {
        var l = new System.Collections.Generic.List<string>();
        foreach (System.Diagnostics.ProcessModule m in System.Diagnostics.Process.GetCurrentProcess().Modules) l.Add(m.FileName);
        return l.ToArray();
    }

    /// <summary>The game's font with our pictures, on grey.</summary>
    static void RenderFont(string dir, PadKind k)
    {
        string f = Path.Combine(dir, Hints.Font); if (!File.Exists(f)) return;
        var d = Hints.DrawFont(File.ReadAllBytes(f), File.ReadAllBytes(Path.Combine(dir, Hints.FontTable)), new PadConfig(k));
        using (var b = new Bitmap(512, 60)) 
        {
            for (int y = 0; y < 60; y++) for (int x = 0; x < 512; x++)
            {
                int q = 128 + ((y + 72) * 512 + x) * 4, a = d[q + 3];
                Func<int, int> mix = c => (c * a + 90 * (255 - a)) / 255;
                b.SetPixel(x, y, Color.FromArgb(mix(d[q + 2]), mix(d[q + 1]), mix(d[q])));
            }
            b.Save(Path.Combine(dir, "font_" + Pads.Code(k) + ".png"));
        }
    }

    public static void Render(string dir, Size screen)
    {
        using (var f = new LauncherForm(dir, screen, 1.25f))
        {
            f.S = new Settings();
            File.WriteAllText(Path.Combine(dir, "speed.txt"), f.Measure());
            using (var b = f.Render()) b.Save(Path.Combine(dir, "ui1.png"));
        }
        foreach (var k in new[] { PadKind.Xbox, PadKind.DualSense, PadKind.SwitchPro }) RenderFont(dir, k);
        for (int i = 1; i < 5; i++)
            using (var f = new LauncherForm(dir, screen, 1.25f))
            {
                f.S = new Settings { Section = i, Input = i == 2 ? "ds4" : "keyboard", LookSpeed = i == 2 ? 170 : 100, Cheats = i == 3, God = true, Ammo = true };
                using (var b = f.Render()) b.Save(Path.Combine(dir, "section" + i + ".png"));
            }
        using (var f = new LauncherForm(dir, screen, 1.25f))
        {
            f.S = new Settings { Windowed = true, Width = 1280, Height = 800 };
            using (var b = f.Render()) b.Save(Path.Combine(dir, "window.png"));
            f.S = new Settings(); f.Render().Dispose(); f.Unfold("res");
            using (var b = f.Render()) b.Save(Path.Combine(dir, "drop.png"));
            f.S = new Settings { Section = 4 }; f.Unfold("as");
            using (var b = f.Render()) b.Save(Path.Combine(dir, "drop_as.png"));
        }
        using (var f = new MappingForm(dir, PadKind.DualSense)) f.Preview(Path.Combine(dir, "map.png"), GameAction.All[3]);
        using (var f = new MappingForm(dir, PadKind.Keyboard)) f.Preview(Path.Combine(dir, "mapkeys.png"), GameAction.All[5]);
        using (var f = new SetupForm(Path.Combine(dir, ".."))) f.Preview(Path.Combine(dir, "setup.png"));
        using (var f = new SavesForm(dir)) f.Preview(Path.Combine(dir, "saves.png"));
        using (var b = new Bitmap(8 * 80, 7 * 80)) using (var g = Graphics.FromImage(b))
        {
            g.Clear(Color.FromArgb(60, 100, 90));
            for (int k = 1; k < Pads.Names.Length; k++) for (int i = 16; i < Pads.Buttons; i++)
                if (Pads.Labels((PadKind)k)[i] != null) { Icons.Draw(g, (PadKind)k, (Btn)i, new RectangleF((i - 16) * 80 + 4, (k - 1) * 80 + 4, 48, 48)); Icons.Draw(g, (PadKind)k, (Btn)i, new RectangleF((i - 16) * 80 + 54, (k - 1) * 80 + 30, 22, 22)); }
            b.Save(Path.Combine(dir, "extra.png"));
        }
        File.WriteAllText(Path.Combine(dir, "launcher.ini"), "Width=1600\r\nHeight=1200\r\nCheats=True\r\nGod=True\r\nAmmo=True\r\nWeapons=True\r\nLevels=True\r\nHideText=True\r\n");
        using (var f = new LauncherForm(dir, screen, 1.25f))
        {
            f.Message("Game files restored after a crash.");
            using (var b = f.Render()) b.Save(Path.Combine(dir, "ui2.png"));
        }
        File.Delete(Path.Combine(dir, "launcher.ini"));
        foreach (var t in new[] { "Game saved", "Game loaded" })
            using (var c = new NoteForm(t, new Rectangle(0, 0, 1920, 1200)))
            using (var b = new Bitmap(c.Width, c.Height)) { using (var g = Graphics.FromImage(b)) c.Draw(g); b.Save(Path.Combine(dir, "note_" + t.Substring(5) + ".png")); }
        using (var c = new OverlayForm("In-Game Options", "Example switch"))
        {
            using (var b = new Bitmap(c.Width, c.Height)) { using (var g = Graphics.FromImage(b)) c.Draw(g); b.Save(Path.Combine(dir, "ui3.png")); }
        }
    }
}
