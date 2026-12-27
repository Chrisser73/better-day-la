using System.Linq;
using System;
using System.IO;
using System.Runtime.InteropServices;

/// <summary>
/// Loads a copy of BadDayLA.exe into its own memory without starting it, installs the controller there and calls the
/// game's real routines. Usage: BridgeTest.exe path\to\BadDayLA.exe
/// </summary>
static unsafe class BridgeTest
{
    const int Input = 0x7A9090, State = Input + 0x15E, Base = 0x400000;
    [DllImport("kernel32")] static extern IntPtr VirtualAlloc(IntPtr a, IntPtr n, int t, int p);
    [DllImport("kernel32")] static extern IntPtr GetModuleHandle(string n);
    [DllImport("kernel32")] static extern IntPtr GetProcAddress(IntPtr h, string n);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int F();
    static byte* stub; static int failed;
    static void Check(string t, bool ok) { Console.WriteLine((ok ? "ok     " : "FAILED ") + t); if (!ok) failed++; }

    /// <summary>thiscall: arguments from right to left, this in ecx.</summary>
    static int Call(int fn, int self, params int[] args)
    {
        byte* p = stub;
        *p++ = 0x53; *p++ = 0x56; *p++ = 0x57;
        for (int i = args.Length - 1; i >= 0; i--) { *p++ = 0x68; *(int*)p = args[i]; p += 4; }
        *p++ = 0xB9; *(int*)p = self; p += 4; *p++ = 0xBE; *(int*)p = self; p += 4; *p++ = 0xBB; *(int*)p = self + 0x326; p += 4;
        *p++ = 0xB8; *(int*)p = fn; p += 4; *p++ = 0xFF; *p++ = 0xD0; *p++ = 0x5F; *p++ = 0x5E; *p++ = 0x5B; *p++ = 0xC3;
        return ((F)Marshal.GetDelegateForFunctionPointer((IntPtr)stub, typeof(F)))();
    }

    /// <summary>Real game code: request routine, file check. Only what needs graphics or sound is cut off.</summary>
    static int quickBlock;
    static void QuickLoadTest()
    {
        var old = new byte[5]; Marshal.Copy((IntPtr)QuickLoad.HookAt, old, 0, 5);
        Check("Quick load: place in the game is right", Convert.ToBase64String(old) == Convert.ToBase64String(QuickLoad.HookCode));
        int block = quickBlock = (int)VirtualAlloc(IntPtr.Zero, (IntPtr)QuickLoad.Size, 0x3000, 0x40);
        Marshal.Copy(QuickLoad.Block(block), 0, (IntPtr)block, QuickLoad.Size);
        Marshal.Copy(QuickLoad.Hook(block), 0, (IntPtr)QuickLoad.HookAt, 5);
        *(byte*)(QuickLoad.HookAt + 5) = 0xC3;
        // the original routine only leaves a mark: mov [mark], ecx; ret
        int mark = block + 0x2F8; *(byte*)0x416690 = 0x89; *(byte*)0x416691 = 0x0D; *(int*)0x416692 = mark; *(byte*)0x416696 = 0xC3;
        *(byte*)0x5D65D0 = 0xC3; *(byte*)0x5CFA30 = 0xC3; *(byte*)0x4E5D40 = 0xC2; *(byte*)0x4E5D41 = 4; *(byte*)0x4E5D42 = 0;
        IntPtr k = GetModuleHandle("kernel32");
        *(int*)0x70B0BC = (int)GetProcAddress(k, "FindFirstFileA"); *(int*)0x70B0B4 = (int)GetProcAddress(k, "FindClose");

        string file = Path.GetTempFileName();
        int list = (int)VirtualAlloc(IntPtr.Zero, (IntPtr)4096, 0x3000, 4);
        // time high, time low, file exists: slot 3 is the newest one that can be loaded
        uint[][] saves = { new uint[] { 5, 9, 1 }, new uint[] { 7, 1, 1 }, new uint[] { 7, 0xF0000000, 1 }, new uint[] { 6, 0xFFFFFFFF, 1 }, new uint[] { 9, 0, 0 } };
        for (int i = 0; i < 5; i++)
        {
            int e = list + 0x200 + i * 0x200; *(int*)(list + i * 4) = e;
            byte[] name = System.Text.Encoding.Default.GetBytes((saves[i][2] == 1 ? file : file + ".weg") + "\0"); Marshal.Copy(name, 0, (IntPtr)(e + 3), name.Length);
            *(uint*)(e + 0x18E) = saves[i][0]; *(uint*)(e + 0x18A) = saves[i][1];
        }
        *(int*)0x7AB3F8 = 4; *(int*)0x7AB404 = list;
        Func<int, int, bool> run = (flag, count) =>
        {
            *(int*)0x7AB3F4 = count; *(int*)(block + QuickLoad.Flag) = flag; *(int*)mark = 0; *(int*)0x7A81B2 = 0; *(byte*)0x7A81B6 &= 0xC0;
            Call(QuickLoad.HookAt, 0x7A7E90);
            Check("  then the original goes on, request cleared", *(int*)mark == 0x7A7E90 && *(int*)(block + QuickLoad.Flag) == 0);
            return *(int*)0x7A81B2 != 0 && (*(byte*)0x7A81B6 & 4) != 0;
        };
        *(byte*)0x7A0152 = 12; *(byte*)0x7C65F0 = 0; *(byte*)0x791BA9 = 0; *(int*)0x793D54 = 0;
        Check("Nothing happens without a key", !run(0, 5));
        Check("Newest existing saved game is requested", run(1, 5) && *(int*)0x7A81B2 == list + 0x200 + 2 * 0x200);
        Check("Nothing happens without a saved game", !run(1, 0));
        *(byte*)0x7C65F0 = 1; Check("Not in the game menu", !run(1, 5)); *(byte*)0x7C65F0 = 0;
        *(byte*)0x791BA9 = 1; Check("Not in the main menu", !run(1, 5)); *(byte*)0x791BA9 = 0;
        *(byte*)0x7A0152 = 11; Check("Not while loading", !run(1, 5));
        *(byte*)0x7A0152 = 5; Check("State 5 works too", run(1, 5));
        Func<int, int> result = i => *(int*)(block + QuickLoad.Results + i * 4);
        int loaded = result(2); run(0, 5);
        Check("Loading is reported one frame later, once", loaded == 1 && result(2) == 2 && result(3) == 1);
        run(0, 5); Check("No second report", result(2) == 2);

        Marshal.Copy((IntPtr)QuickLoad.MenuAt, old, 0, 5);
        Check("Menu button: place in the game is right", Convert.ToBase64String(old) == Convert.ToBase64String(QuickLoad.MenuHookCode));
        Marshal.Copy(QuickLoad.MenuHook(block), 0, (IntPtr)QuickLoad.MenuAt, 5);
        int button = list + 0x2000 - 0x1000 - 0x400; Func<int> menus = () => *(int*)(block + QuickLoad.MenuCount);
        for (int i = 0; i < 0x400; i++) *(byte*)(button + i) = 0;
        *(byte*)(QuickLoad.MenuAt + 5) = 0xE9; *(int*)(QuickLoad.MenuAt + 6) = 0x55155C - (QuickLoad.MenuAt + 10);     // straight to the end of the routine
        Call(0x551160, button, 0, 0, -1, 0, 0, 0); bool none = menus() == 0;
        foreach (int i in new[] { 0x74, 8, 7, 0x8C }) *(byte*)(button + i) = 1;
        Call(0x551160, button, 0, 0, -1, 0, 0, 0);
        Check("Only visible menu buttons count", none && menus() == 1);
        Check("Window mode: place in the game is right", *(byte*)0x58C95C == 0x74 && *(byte*)0x58C95D == 5);

        Marshal.Copy((IntPtr)QuickLoad.SaveAt, old, 0, 5);
        Check("Quick save: place in the game is right", Convert.ToBase64String(old) == Convert.ToBase64String(QuickLoad.SaveHookCode));
        Marshal.Copy(QuickLoad.SaveHook(block), 0, (IntPtr)QuickLoad.SaveAt, 5);
        *(byte*)0x41FFB9 = 0xC3;
        // stand-in for the save routine: returns its first argument + 1 and removes both arguments
        byte[] fake = { 0x8B, 0x44, 0x24, 0x04, 0x40, 0xC2, 0x08, 0x00 }; Marshal.Copy(fake, 0, (IntPtr)QuickLoad.SaveOriginal, 8);
        *(int*)0x7AB3F4 = 4; Call(0x41FFAB, 0);
        Check("Saving is reported", result(0) == 1 && result(1) == 0);
        *(int*)0x7AB3F4 = 5; Call(0x41FFAB, 0);
        Check("File missing: error is reported", result(0) == 1 && result(1) == 1);
        *(byte*)(QuickLoad.SaveOriginal + 4) = 0x90; *(int*)0x7AB3F4 = 4; Call(0x41FFAB, 0);
        Check("Saving fails: error is reported", result(0) == 1 && result(1) == 2);
        File.Delete(file);
    }

    /// <summary>First person view: camera, arms and hidden bones. HD menus: half the size for the pictures in the list, nothing else.</summary>
    static void EyesTest()
    {
        var old = new byte[8]; Marshal.Copy((IntPtr)Mods.SkinAt, old, 0, 8); Check("Bones: place in the game is right", BitConverter.ToString(old) == BitConverter.ToString(Mods.SkinBytes));
        old = new byte[7]; Marshal.Copy((IntPtr)Menus.SizeAt, old, 0, 7); Check("Size of a texture: place in the game is right", BitConverter.ToString(old) == BitConverter.ToString(Menus.SizeBytes));
        int m = (int)VirtualAlloc(IntPtr.Zero, (IntPtr)Mods.Size, 0x3000, 0x40), d = (int)VirtualAlloc(IntPtr.Zero, (IntPtr)0x8000, 0x3000, 0x40); Marshal.Copy(Mods.Block(m), 0, (IntPtr)m, Mods.Size);
        int skin = Mods.SkinAt + 5 + BitConverter.ToInt32(Mods.SkinHook(m), 1), cam = Mods.CameraAt + 5 + BitConverter.ToInt32(Mods.CameraHook(m), 1);
        int frame = d + 0x400, skel = d + 0x500, bones = d + 0x1000, eye = bones + 4 * 0xA0, result = d + 0x700, code = d + 0x800;
        *(int*)skel = bones; *(byte*)(skel + 6) = 5;
        for (int i = 0; i < 5; i++) { float* w = (float*)(bones + i * 0xA0 + 0x58); w[0] = w[5] = w[10] = w[15] = 1; w[12] = 100 + i; w[13] = 200 + i; w[14] = 50 + 10 * i; }
        float[] row = { -1, 0, 0, 0, -1, 0, 0, 0, 1, -10, 20, 5 }; int t1 = m + Mods.EyeTable + Mods.EyeEntry, t2 = t1 + Mods.EyeEntry;
        *(int*)t1 = Eyes.Point; *(int*)(t1 + 4) = 0; *(int*)t2 = Eyes.Camera; *(float*)(t2 + 4) = 1; for (int i = 0; i < 12; i++) *(float*)(t2 + 8 + 4 * i) = row[i];
        *(int*)(m + Mods.FirstPerson) = 1; *(int*)(m + 0x68) = eye; *(int*)(m + Mods.BodySkeleton) = skel; *(int*)Mods.Scene = 0; *(int*)Mods.Clock = 1000;
        Action<int> run = fn => { byte* p = (byte*)code; *p++ = 0x60; *p++ = 0xBD; *(int*)p = frame; p += 4; *p++ = 0xBE; *(int*)p = skel; p += 4; *p++ = 0xE8; *(int*)p = fn - ((int)p + 4); p += 4; *p++ = 0x89; *p++ = 0x15; *(int*)p = result; p += 4; *p++ = 0x61; *p++ = 0xC3; ((F)Marshal.GetDelegateForFunctionPointer((IntPtr)code, typeof(F)))(); };
        float* f = (float*)frame; Action<float, float> look = (heading, pitch) => { f[-34] = 1000; f[-33] = 2000; f[-32] = 300; f[-31] = heading; f[-30] = pitch; if (f[-28] == 0) f[-28] = 150; };
        int unit = d + 0xA00, model = d + 0x2000; *(int*)Mods.Player = 1; *(int*)Mods.Stride = 4; *(int*)Mods.List = d + 0x9F0; *(int*)(d + 0x9F0) = unit; *(int*)(unit + 0x178) = model; *(int*)(model + 0xF0) = skel;
        run(skin); Check("Normal view: the game's own bones", *(int*)result == bones + 0x58);
        float before = 1000, first = 0; bool steady = true;
        for (int i = 0; i < 40; i++) { *(int*)Mods.Clock += 16; look(0, 0); run(cam); if (i == 0) first = f[-34]; steady &= f[-34] <= before && before - f[-34] < 60; before = f[-34]; }
        Check("Change of the view is smooth", first > 990 && steady); Check("Then the camera is in front of the head", Math.Abs(f[-34] - 113) < .01 && Math.Abs(f[-33] - 204) < .01 && Math.Abs(f[-32] - 96) < .01 && Math.Abs(f[-28] - 1) < .01);
        run(skin); float* c = (float*)*(int*)result; Func<int, int, float, bool> at = (bone, i, v) => Math.Abs(c[bone * 40 + i] - v) < .01;
        Check("Bones are drawn from a copy", (int)c != bones + 0x58 && at(0, 12, 100) && at(0, 0, 1) && at(3, 13, 203) && *(float*)(bones + 0xA0 + 0x58) == 1);
        Check("The chest is a point at the hips", at(1, 0, 0) && at(1, 5, 0) && at(1, 12, 100) && at(1, 14, 50));
        Check("The arm is in front of the camera", at(2, 12, 133) && at(2, 13, 209) && at(2, 14, 86) && at(2, 2, -1) && at(2, 4, -1) && at(2, 9, 1));
        look((float)Math.PI / 2, (float)Math.PI / 2); *(int*)Mods.Clock += 16; run(cam); run(skin); c = (float*)*(int*)result;        // to the left and straight down: ahead is down, up is where the player looks
        Check("The arm follows the view", at(2, 12, 104 - 5) && at(2, 13, 204 + 12 - 10) && at(2, 14, 96 - 20));
        // arms of the launcher: only those made for an earlier picture, the latest of them, and also after the clock went back
        int s1 = m + Mods.EyeSlots, s2 = s1 + Mods.EyeSlot, spot = m + Mods.EyeTable + 60 * Mods.EyeEntry; Action<int, int, int> slot = (s, clock, value) => { *(int*)s = clock; *(int*)(s + 16) = value; *(int*)(s + 20 + 60 * Mods.EyeEntry) = value; for (int i = 0; i < 5 * Mods.EyeEntry; i++) *(byte*)(s + 20 + i) = *(byte*)(m + Mods.EyeTable + i); };
        int start = *(int*)Mods.Clock; Func<int, int> took = clock => { *(int*)Mods.Clock = clock; look(0, 0); run(cam); return *(int*)(m + Mods.Carry) == *(int*)spot ? *(int*)spot : -1; };
        slot(s1, start + 100, 11); bool early = took(start + 100) == 0, next = took(start + 116) == 11; slot(s2, start + 116, 12); next &= took(start + 116) == 11 && took(start + 132) == 12; slot(s1, 0, 13); next &= took(start + 148) == 12;
        slot(s1, 500, 14); *(int*)s2 = 0; bool backwards = took(516) == 14; *(int*)s1 = 0; *(int*)spot = 0; *(int*)(m + Mods.Carry) = 0; *(int*)Mods.Clock = start; look(0, 0); run(cam);
        Check("Arms: one step for each picture, never in the middle of one", early && next && backwards);
        // carried: the matrix of bone 3 goes with the view. Looking ahead only the shift counts, looking down what was ahead of the eye is below it.
        int t3 = t2 + Mods.EyeEntry; *(int*)t3 = Eyes.Carried; *(float*)(m + Mods.Shift) = 4; *(float*)(m + Mods.Shift + 4) = 6; look(0, 0); *(int*)Mods.Clock += 16; run(cam); run(skin); c = (float*)*(int*)result;
        Check("Carried arms: shifted ahead and up", at(3, 12, 103 + 6) && at(3, 13, 203) && at(3, 14, 80 + 4) && at(3, 0, 1) && at(3, 5, 1) && at(3, 10, 1));
        look(0, (float)Math.PI / 2); *(int*)Mods.Clock += 16; run(cam); run(skin); c = (float*)*(int*)result;        // eye at 116, 204, 96. Bone: 13 behind, 1 right, 16 below
        Check("Carried arms: turned with the view", at(3, 12, 116 - 16 + 4) && at(3, 13, 203) && at(3, 14, 96 + 13 - 6) && at(3, 2, -1) && at(3, 8, 1));
        var keep = new byte[Mods.EyeEntry]; Marshal.Copy((IntPtr)t2, keep, 0, keep.Length);
        *(int*)t2 = Eyes.Reach; *(int*)(t2 + 4) = 3; float[] socket = { -10, 5, 3, .1f }; for (int i = 0; i < 4; i++) *(float*)(t2 + 8 + 4 * i) = socket[i];
        look(.4f, .3f); *(int*)Mods.Clock += 16; run(cam); run(skin); c = (float*)*(int*)result; bool joined = true, square = true;
        for (int k = 0; k < 3; k++) joined &= Math.Abs(c[80 + 12 + k] + 10 * c[80 + k] - c[120 + 12 + k]) < .02;
        for (int r = 1; r < 3; r++) { float l = 0, x = 0; for (int k = 0; k < 3; k++) { l += c[80 + 4 * r + k] * c[80 + 4 * r + k]; x += c[80 + 4 * r + k] * c[80 + k]; } square &= Math.Abs(l - 1) < .001 && Math.Abs(x) < .01; }
        float along = 0; for (int k = 0; k < 3; k++) along += c[80 + k] * c[80 + k]; Check("Upper arm: not stretched", Math.Abs(along - 1) < .001);
        Check("Upper arm: from the shoulder to the elbow", joined && square); Marshal.Copy(keep, 0, (IntPtr)t2, keep.Length);
        old = new byte[5]; Marshal.Copy((IntPtr)Mods.CrossAt, old, 0, 5); Check("Crosshair: place in the game is right", BitConverter.ToString(old) == BitConverter.ToString(Mods.CrossBytes));
        // the usual way, through the graphics card: the game's own routine with both hooks. The skeleton points to the copy until the scene is drawn.
        Action<int, byte[], byte[]> hook = (place, own, ours) => { var o = new byte[own.Length]; Marshal.Copy((IntPtr)place, o, 0, o.Length); Check("Graphics card: place " + place.ToString("X") + " is right", BitConverter.ToString(o) == BitConverter.ToString(own)); Marshal.Copy(ours, 0, (IntPtr)place, ours.Length); };
        hook(Mods.CardStart, Mods.CardStartBytes, Mods.CardStartHook(m)); hook(Mods.CardEnd, Mods.CardEndBytes, Mods.CardEndHook(m)); hook(Mods.SceneEnd, Mods.SceneEndBytes, Mods.SceneEndHook(m));
        *(byte*)(skel + 4) = 7; int cardCode = d + 0x900, sceneEnd = Mods.SceneEnd + 5 + BitConverter.ToInt32(Mods.SceneEndHook(m), 1);
        Action card = () => { byte* p = (byte*)cardCode; *p++ = 0x60; *p++ = 0x68; *(int*)p = skel; p += 4; *p++ = 0xE8; *(int*)p = 0x58B470 - ((int)p + 4); p += 4; *p++ = 0x61; *p++ = 0xC3; ((F)Marshal.GetDelegateForFunctionPointer((IntPtr)cardCode, typeof(F)))(); };
        look(0, 0); *(int*)Mods.Clock += 16; run(cam); card(); int mine = *(int*)skel; c = (float*)(mine + 0x58);
        Check("Graphics card: the skeleton points to the copy", mine != bones && at(2, 12, 133) && at(1, 0, 0) && at(3, 12, 103 + 6));
        card(); Check("Graphics card: a second pass starts from the real bones", *(int*)skel == mine && at(3, 12, 103 + 6));
        hook(Mods.ShadowAt, Mods.ShadowBytes, Mods.ShadowHook(m)); var shade = new System.Collections.Generic.List<byte>(); Action<byte, int> word = (op, value) => { shade.Add(op); shade.AddRange(BitConverter.GetBytes(value)); };
        word(0xA1, skel); word(0xA3, result); word(0xA1, m + 0x1CC); word(0xA3, result + 4); word(0xA1, m + 0x44D0); word(0xA3, result + 8); shade.Add(0xC3); var lights = new byte[shade.Count]; Marshal.Copy((IntPtr)Mods.ShadowOriginal, lights, 0, lights.Length); Marshal.Copy(shade.ToArray(), 0, (IntPtr)Mods.ShadowOriginal, shade.Count);
        int seer = *(int*)(m + Mods.Eye), hid = *(int*)(m + 0x44D0); *(int*)(m + Mods.Eye) = 0; *(int*)(result + 8) = 7; card(); run(Mods.ShadowAt + 5 + BitConverter.ToInt32(Mods.ShadowHook(m), 1)); Marshal.Copy(lights, 0, (IntPtr)Mods.ShadowOriginal, lights.Length); bool real = *(int*)(result + 4) == 0 && *(int*)(result + 8) == 0 && hid == 1 && *(int*)(m + 0x44D0) == 1 && *(int*)(m + 0x1CC) == 1 && *(int*)skel == bones; *(int*)(m + Mods.Eye) = seer; card();
        Check("Shadows: thrown by the real bones, the picture after them has the copy again", real && *(int*)skel == mine);
        // in a level: another routine of the game (skeleton in ecx). Its way out for "nothing more to do" is taken, byte 0x0B.
        hook(Mods.DrawStart, Mods.DrawStartBytes, Mods.DrawStartHook(m)); hook(Mods.DrawEnd, Mods.DrawEndBytes, Mods.DrawEndHook(m)); *(byte*)(skel + 0x0B) = 1; int drawCode = d + 0x980, part = d + 0xB00; *(int*)part = bones; *(byte*)(part + 6) = 5; *(byte*)(part + 0x0B) = 1;      // what is drawn is not the skeleton itself, it only shares the bones
        Action draw = () => { byte* p = (byte*)drawCode; *p++ = 0x60; *p++ = 0xB9; *(int*)p = part; p += 4; *p++ = 0xE8; *(int*)p = 0x572650 - ((int)p + 4); p += 4; *p++ = 0x61; *p++ = 0xC3; ((F)Marshal.GetDelegateForFunctionPointer((IntPtr)drawCode, typeof(F)))(); };
        run(sceneEnd); draw(); Check("Level: own bones outside the scene", *(int*)part == bones); run(cam); draw(); Check("Level: what is drawn points to the copy", *(int*)skel == bones && *(int*)part == mine && at(2, 12, 133) && at(3, 12, 103 + 6)); draw(); Check("Level: a second pass starts from the real bones", *(int*)part == mine && at(3, 12, 103 + 6)); card(); Check("Level: only one thing at a time", *(int*)part == bones && *(int*)skel == mine);
        run(sceneEnd); Check("Graphics card: own bones after the scene", *(int*)skel == bones && *(int*)part == bones); card(); Check("Graphics card: nothing changes outside the scene", *(int*)skel == bones);
        *(int*)Mods.Scene = 1; for (int i = 0; i < 40; i++) { *(int*)Mods.Clock += 16; look(0, 0); run(cam); } Check("Cutscene: back to the normal view", f[-34] == 1000 && f[-28] == 150); run(skin); Check("Cutscene: whole player", *(int*)result == bones + 0x58);
        *(int*)Mods.Scene = 0;
        for (int i = 0; i < 40; i++) { *(int*)Mods.Clock += 16; look(0, 0); run(cam); }
        Check("Head: used again after the cutscene", Math.Abs(f[-34] - 113) < .01);
        foreach (float bad in new[] { float.NaN, float.PositiveInfinity, 90000f, -90000f }) for (int i = 0; i < 3; i++)
        {
            float* head = (float*)(eye + 0x88); float good = head[i]; head[i] = bad; look(0, 0); run(cam); head[i] = good;
            Check("Head at " + bad + " (" + i + "): the game's own camera", f[-34] == 1000 && f[-33] == 2000 && f[-32] == 300);
        }
        *(int*)(m + 0x68) = d + 0x7000; look(0, 0); run(cam); Check("Head of another level is forgotten", *(int*)(m + 0x68) == 0 && f[-34] == 1000);

        var list = new System.Collections.Generic.Dictionary<string, int> { { "gamemenu", 1024 }, { "font_large_smoke", 512 }, { "iweapon", 2048 } }; int h = (int)VirtualAlloc(IntPtr.Zero, (IntPtr)Menus.Size, 0x3000, 0x40);
        Marshal.Copy(Menus.Block(h, list), 0, (IntPtr)h, Menus.Size); int tex = d + 0x3000, surface = d + 0x3100, table = d + 0x3200; Marshal.Copy(Menus.SizeHook(h), 0, (IntPtr)Menus.SizeAt, 7);
        *(int*)surface = table; *(int*)(table + 4) = d + 0x3300; *(byte*)(d + 0x3300) = 0xC2; *(byte*)(d + 0x3301) = 4; *(byte*)(d + 0x3302) = 0;        // AddRef
        Func<string, int, int, string> size = (name, w, hh) => { var b = System.Text.Encoding.ASCII.GetBytes(name + "\0"); Marshal.Copy(b, 0, (IntPtr)(tex + 0x18), b.Length); Call(0x596440, tex, surface, w, hh, 1, 77); return *(short*)(tex + 0x3C) + "x" + *(short*)(tex + 0x3E) + "," + *(int*)(tex + 8); };
        Check("HD menus: larger picture gets the old size", size("gamemenu", 1024, 1024) == "512x512,77" && size("INT8X6\\Font_Large_Smoke.dds", 512, 512) == "256x256,77");
        Check("HD menus: all others keep theirs", size("gamemenu", 512, 512) == "512x512,77" && size("gamemenu2", 1024, 1024) == "1024x1024,77" && size("game", 1024, 1024) == "1024x1024,77" && size("iweapon", 1024, 512) == "1024x512,77");
        *(byte*)0x793932 = 0;
        TestFirstItem(d);
    }

    /// <summary>One hit kills. Who is an enemy is asked of the game's own code, for every class and type of character there can be.</summary>
    static void EnemyTest()
    {
        var old = new byte[14]; Marshal.Copy((IntPtr)Mods.DamageAt, old, 0, 14); Check("Damage: place in the game is right", BitConverter.ToString(old, 0, 6) == BitConverter.ToString(Mods.DamageBytes));
        int m = (int)VirtualAlloc(IntPtr.Zero, (IntPtr)Mods.Size, 0x3000, 0x40), unit = (int)VirtualAlloc(IntPtr.Zero, (IntPtr)4096, 0x3000, 4), rows = unit + 0x800; Marshal.Copy(Mods.Block(m), 0, (IntPtr)m, Mods.Size);
        Marshal.Copy(Mods.DamageHook(m), 0, (IntPtr)Mods.DamageAt, 6); Marshal.Copy(new byte[] { 0x8B, 0x45, 0x08, 0x5E, 0x5D, 0xC2, 0x04, 0x00 }, 0, (IntPtr)(Mods.DamageAt + 6), 8);     // answers with the new health
        *(int*)Mods.Kinds = rows; *(int*)Mods.Player = 7; *(int*)(unit + 4) = 8; *(short*)(unit + 0x30) = 3; *(short*)(unit + 0x78) = 90; *(short*)(unit + 0x304) = 100; *(short*)(unit + 0x306) = 200; *(int*)(m + Mods.OneHit) = 1;
        byte* row = (byte*)rows + 2 * Mods.KindSize; Func<int, int> hit = health => Call(Mods.DamageAt, unit, health);
        Func<bool> aimed = () => Mods.IsEnemy(*(int*)(unit + 0x302), *(int*)(unit + 0x306), *(int*)(row + 1));
        *(byte*)(unit + 0x5E) = 9; Check("One hit kills: a bystander who walks or flees takes normal damage", hit(80) == 80 && !aimed());
        *(short*)(unit + 0x302) = 200; Check("One hit kills: an infected one goes down", hit(80) == 0 && aimed()); *(byte*)(unit + 0x5E) = 0; Check("  also while standing still", hit(80) == 0 && aimed());
        Check("One hit kills: healing stays healing", hit(100) == 100); *(int*)(m + Mods.OneHit) = 0; Check("One hit kills: off, normal damage", hit(80) == 80); *(int*)(m + Mods.OneHit) = 1;
        *(int*)(unit + 4) = 7; Check("One hit kills: not for the player", hit(80) == 80); *(int*)(unit + 4) = 8; *(short*)(unit + 0x302) = 0;
        bool same = true; int foes = 0; for (int cl = 0; cl < 16; cl++) for (int type = 0; type < 0x30; type++) for (int size = 0; size < 6; size++)
        {
            row[2] = (byte)size; row[3] = (byte)cl; row[4] = (byte)type; bool foe = Call(0x51E240, 0, (int)row) == 2; if (foe) foes++;
            same &= hit(80) == (foe ? 0 : 80) && aimed() == foe;
        }
        Check("One hit kills and aim assist: the same enemies as in the game (" + foes + ")", same && foes > 0);
        same = true; row[3] = 0; row[4] = 0; for (int v = 0; v < 260; v += 10) { *(short*)(unit + 0x302) = (short)v; bool ill = (Call(0x502160, unit) & 255) != 0; same &= ill == (v >= 100 && v <= 200) && aimed() == ill && hit(80) == (ill ? 0 : 80); }
        Check("Infected: the same limits as in the game", same);
        Marshal.Copy(old, 0, (IntPtr)Mods.DamageAt, 14); *(int*)Mods.Kinds = 0;
    }

    /// <summary>High up the player neither walks nor lands. Jumping exists for one of the two postures only, with the other one the game crashed.</summary>
    static void MoveTest()
    {
        var old = new byte[5]; Marshal.Copy((IntPtr)Mods.MoveAt, old, 0, 5); Check("Movements: place in the game is right", BitConverter.ToString(old) == BitConverter.ToString(Mods.MoveBytes));
        int m = (int)VirtualAlloc(IntPtr.Zero, (IntPtr)Mods.Size, 0x3000, 0x40), unit = (int)VirtualAlloc(IntPtr.Zero, (IntPtr)4096, 0x3000, 4); Marshal.Copy(Mods.Block(m), 0, (IntPtr)m, Mods.Size);
        Marshal.Copy(Mods.MoveHook(m), 0, (IntPtr)Mods.MoveAt, 5);
        Marshal.Copy(new byte[] { 0x8B, 0x45, 0x08, 0x5B, 0xC9, 0xC2, 0x0C, 0x00 }, 0, (IntPtr)(Mods.MoveAt + 5), 8);     // answers with the movement it was asked for
        Func<int, int, int, int, int> ask = (fly, nr, posture, move) => { *(int*)(m + Mods.Fly) = fly; *(int*)Mods.Player = 7; *(int*)(unit + 4) = nr; *(byte*)(unit + 0x6E) = (byte)posture; return Call(Mods.MoveAt, unit, move, 0, 1); };
        Check("Movements: on the ground nothing changes", ask(0, 7, 0, 2) == 2 && *(byte*)(unit + 0x6E) == 0);
        Check("Movements: high up a gesture becomes standing, the posture is left to the game", ask(Mods.Airborne, 7, 0, 2) == Mods.Stand && *(byte*)(unit + 0x6E) == 0);
        Check("Movements: the posture of the jump stays", ask(Mods.Airborne, 7, 1, 3) == Mods.Jumping && *(byte*)(unit + 0x6E) == 1);
        old = new byte[3]; Marshal.Copy((IntPtr)Mods.LookAt, old, 0, 3); Check("Looking around while swimming: place in the game is right", BitConverter.ToString(old) == BitConverter.ToString(Mods.LookBytes));
        *(int*)(unit + 0xF4) = 0; *(short*)(unit + 0x7C) = Mods.SwimAhead; bool shut = (Call(0x500AC0, unit) & 255) == 0; Marshal.Copy(Mods.LookFree, 0, (IntPtr)Mods.LookAt, 3);
        bool open = true; foreach (int mv in new[] { Mods.SwimIdle, Mods.SwimAhead }) { *(short*)(unit + 0x7C) = (short)mv; open &= (Call(0x500AC0, unit) & 255) == 1; } Check("Looking around while swimming: only with our change", shut && open);
        Check("Movements: other characters stay as they are", ask(Mods.Airborne, 8, 0, 2) == 2 && *(byte*)(unit + 0x6E) == 0);
    }

    /// <summary>Runs the key part of every menu page from the hook to its end, on a page made up here. The end is replaced by a way back.</summary>
    static unsafe void TestFirstItem(int d)
    {
        int block = (int)VirtualAlloc(IntPtr.Zero, (IntPtr)FirstItem.Size, 0x3000, 0x40), page = (int)VirtualAlloc(IntPtr.Zero, (IntPtr)0x8000, 0x3000, 0x40), code = d + 0x2000, saved = d + 0x2100, frame = d + 0x2400;
        Marshal.Copy(FirstItem.Block(block), 0, (IntPtr)block, FirstItem.Size);
        foreach (int ask in FirstItem.AskX.Concat(FirstItem.AskY).Concat(new[] { FirstItem.AskList }))
        {
            var want = ask == FirstItem.AskList ? FirstItem.AskListBytes : Array.IndexOf(FirstItem.AskX, ask) >= 0 ? FirstItem.AskXBytes : FirstItem.AskYBytes; var there = new byte[6]; Marshal.Copy((IntPtr)ask, there, 0, 6); bool right = BitConverter.ToString(there) == BitConverter.ToString(want);
            Marshal.Copy(FirstItem.AskHook(block, ask), 0, (IntPtr)ask, 6); var got = new int[2];
            for (int quiet = 0; quiet < 2; quiet++)
            {
                *(int*)(block + FirstItem.Quiet) = quiet; *(int*)FirstItem.WayX = 5; *(int*)FirstItem.WayY = 7; byte* q = (byte*)code; *q++ = 0x60; *q++ = 0xB9; *(int*)q = 99; q += 4; *q++ = 0x33; *q++ = 0xFF;      // pushad, ecx = 99, edi = 0
                *q++ = 0xE8; *(int*)q = *(int*)(ask + 1) + ask + 5 - ((int)q + 4); q += 4; if (ask == FirstItem.AskList) { *q++ = 0x0F; *q++ = 0x95; *q++ = 0xC1; *q++ = 0x0F; *q++ = 0xB6; *q++ = 0xC9; }      // ecx = not equal
                *q++ = 0x89; *q++ = 0x0D; *(int*)q = saved; q += 4; *q++ = 0x61; *q++ = 0xC3; ((F)Marshal.GetDelegateForFunctionPointer((IntPtr)code, typeof(F)))(); got[quiet] = *(int*)saved;
            }
            Check("Menu mouse, " + ask.ToString("X") + ": way of the mouse, nothing while the pointer is hidden", right && got[0] == (ask == FirstItem.AskList ? 1 : want == FirstItem.AskXBytes ? 5 : 7) && got[1] == 0);
        }
        for (int n = 0; n <= FirstItem.Pages.Length; n++)
        {
            bool list = n == FirstItem.Pages.Length; var p = list ? null : FirstItem.Pages[n]; int at = list ? FirstItem.ListAt : p.At, end = list ? 0x5C3AD3 : p.End, idle = end + 10; string name = "Menu keys, " + (list ? "saved games" : p.Name) + ": ";
            var own = list ? FirstItem.ListBytes : p.Bytes; var there = new byte[own.Length]; Marshal.Copy((IntPtr)at, there, 0, own.Length); Check(name + "place in the game is right", BitConverter.ToString(there) == BitConverter.ToString(own));
            Marshal.Copy(FirstItem.Hook(block, n), 0, (IntPtr)at, 5);
            // both ways out lead back here: "after a key" and "no key"
            foreach (int way in list ? new[] { end, 0x5C3C52 } : new[] { end, idle }) { *(byte*)way = 0xE9; *(int*)(way + 1) = code + 0x80 - (way + 5); }
            Action<bool, bool> press = (up, down) =>
            {
                byte* q = (byte*)code; *q++ = 0x60; *q++ = 0x89; *q++ = 0x25; *(int*)q = saved; q += 4;                                     // pushad, keep esp
                *q++ = 0xBD; *(int*)q = frame; q += 4; *q++ = 0xBB; *(int*)q = page; q += 4; *q++ = 0xBE; *(int*)q = page; q += 4;          // ebp, ebx, esi
                *q++ = 0x33; *q++ = 0xFF; *q++ = 0xB8; *(int*)q = up ? 1 : 0; q += 4;
                if (list) { *q++ = 0xBA; *(int*)q = up ? 1 : 0; q += 4; *q++ = 0xB8; *(int*)q = 0; q += 4; *q++ = 0x33; *q++ = 0xC9; *q++ = 0xBE; *(int*)q = 3; q += 4; *(byte*)(frame - 0x0D) = (byte)(down ? 1 : 0); *(short*)(frame - 0x20) = 3; }
                else if (p.LocalKey) *(byte*)(frame - 1) = (byte)(down ? 1 : 0); else { *q++ = 0xB3; *q++ = (byte)(down ? 1 : 0); }
                *q++ = 0xE9; *(int*)q = at - ((int)q + 4);
                q = (byte*)code + 0x80; *q++ = 0x8B; *q++ = 0x25; *(int*)q = saved; q += 4; *q++ = 0x61; *q++ = 0xC3;
                ((F)Marshal.GetDelegateForFunctionPointer((IntPtr)code, typeof(F)))();
            };
            int mark = list ? 0 : page + p.Mark, first = list ? 1 : p.First, table = page + 0x1000, places = page + 0x1100;
            if (list) { *(int*)(page + 0x15) = table; *(int*)(table + 0x0C) = 3; *(int*)(table + 0x10) = 4; *(int*)(table + 0x1C) = places; for (int i = 0; i < 3; i++) *(int*)(places + 4 * i) = page + 0x2000 + 0x1000 * i; }
            Func<int, IntPtr> flag = i => (IntPtr)(list ? *(int*)(places + 4 * (i - 1)) + 0x8B : mark + i * FirstItem.Stride);
            Func<int> current = () => list ? *(int*)(page + 0xA64) : p.Word ? *(short*)(page + p.Index) : *(int*)(page + p.Index);
            Action<int> set = i => { if (list) *(int*)(page + 0xA64) = i; else if (p.Word) *(short*)(page + p.Index) = (short)i; else *(int*)(page + p.Index) = i; };
            Func<int, bool> only = i => { bool ok = current() == i; for (int k = first; k < first + (list ? 3 : 2); k++) ok &= Marshal.ReadByte(flag(k)) == (k == i ? 1 : 0); return ok; };
            *(byte*)0x5410C0 = 0xFF; *(byte*)0x5410C1 = 0x05; *(int*)0x5410C2 = saved + 8; *(byte*)0x5410C6 = 0xC3; *(int*)(saved + 8) = 0; *(int*)(block + FirstItem.ToKeys) = 1;
            set(first); press(false, false); press(false, false); Check(name + "takes the pointer away once when asked", *(int*)(saved + 8) == 1 && *(int*)(block + FirstItem.ToKeys) == 0);
            set(first); press(false, false); Check(name + "without a key nothing happens", only(-1) || current() == first && Marshal.ReadByte(flag(first)) == 0);
            press(false, true); Check(name + "first press down highlights the first item", only(first));
            press(false, true); Check(name + "second press goes on", only(first + 1));
            press(true, false); Check(name + "and back up", only(first));
            Marshal.WriteByte(flag(first), 0); press(true, false); Check(name + "first press up highlights the first item too", only(first));
            for (int i = 0; i < 0x1000; i++) *(byte*)(page + i) = 0; for (int i = 0x1000; i < 0x8000; i++) *(byte*)(page + i) = 0;
        }
    }

    static int Main(string[] a)
    {
        byte[] exe = File.ReadAllBytes(a[0]);
        if ((int)VirtualAlloc((IntPtr)Base, (IntPtr)0x500000, 0x3000, 0x40) != Base) { Console.WriteLine("Address 0x400000 is in use, please try again"); return 2; }
        Marshal.Copy(exe, 0, (IntPtr)Base, exe.Length);
        stub = (byte*)VirtualAlloc(IntPtr.Zero, (IntPtr)4096, 0x3000, 0x40);
        int block = (int)VirtualAlloc(IntPtr.Zero, (IntPtr)Bridge.Size, 0x3000, 0x40);
        *(int*)0x70B3F8 = (int)GetProcAddress(GetModuleHandle("kernel32"), "GetTickCount");

        var old = new byte[16]; Marshal.Copy((IntPtr)Bridge.EnumAt, old, 0, 16);
        Check("Place in the game is right", Convert.ToBase64String(old) == Convert.ToBase64String(Bridge.EnumCode));
        Marshal.Copy(Bridge.Block(block), 0, (IntPtr)block, Bridge.Size);
        Marshal.Copy(Bridge.EnumPatch(block), 0, (IntPtr)Bridge.EnumAt, 16);
        var head = new byte[5]; Marshal.Copy((IntPtr)Bridge.ButtonAt, head, 0, 5);
        Check("Extra buttons: place in the game is right", Convert.ToBase64String(head) == Convert.ToBase64String(Bridge.ButtonCode));
        Marshal.Copy(Bridge.ButtonHook(block), 0, (IntPtr)Bridge.ButtonAt, 5);
        for (int i = Input; i < Input + 0xE00; i++) *(byte*)i = 0;
        *(int*)(Input + 0xD7D) = 0;
        *(byte*)0x540F45 = 0xC3;                                       // stop after the game has linked devices and states
        Call(Bridge.EnumAt, Input);
        Check("Controller registered, the other three empty", *(int*)(Input + 0x326) == block + 0x200 && *(int*)(Input + 0x326 + 0xCA) == 0 && *(int*)State == Input + 0x326);

        Action<PadState, bool> poll = (s, swap) => { Marshal.Copy(Bridge.State(s, swap), 0, (IntPtr)(block + Bridge.Buffer), Bridge.LiveSize); Call(0x544600, Input, -1); };
        poll(new PadState(), false);
        bool idle = true; for (int i = 0; i < 18; i++) idle &= (byte)Call(0x544090, State, i) == 0; for (int i = 0; i < 6; i++) idle &= Call(0x5440E0, State, i) == 0;
        Check("Nothing is pressed at rest", idle);
        for (int b = 0; b < 16; b++)
        {
            var s = new PadState(); s.Down[b] = true;
            int events = *(int*)(Input + 0xD79); poll(s, false);
            string hit = ""; for (int i = 0; i < 18; i++) if ((byte)Call(0x544090, State, i) != 0) hit += (i + 1) + " ";
            Check((Btn)b + " -> game button " + hit + ", event", hit == Pads.GameNumber[b] + " " && *(int*)(Input + 0xD79) != events);
            poll(new PadState(), false);
        }
        for (int b = 16; b < Pads.Buttons; b++)
        {
            var s = new PadState(); s.Down[b] = true; poll(s, false);
            string hit = ""; for (int i = 0; i < 18; i++) if ((byte)Call(0x544090, State, i) != 0) hit += (i + 1) + " ";
            for (int i = 0x40; i < 0x48; i++) if ((byte)Call(0x544090, State, i) != 0) hit += "+" + (i + 1);
            Check("Extra button " + (Btn)b + " -> " + hit, hit == "+" + Pads.GameNumber[b]);
            poll(new PadState(), false); Check("  released", (byte)Call(0x544090, State, Pads.GameNumber[b] - 1) == 0);
        }
        var both = new PadState(); both.Down[(int)Btn.LT] = both.Down[(int)Btn.RT] = true; poll(both, false);
        Check("LT and RT together", (byte)Call(0x544090, State, 8) != 0 && (byte)Call(0x544090, State, 9) != 0);

        // looking around (0x423930) divides the stick by the limit on its side: 0 there made the camera angle infinite and froze the game
        int limits = (int)VirtualAlloc(IntPtr.Zero, (IntPtr)4096, 0x3000, 4); bool full = true, centre = true; string seen = "";
        for (int axis = 0; axis < 4; axis++)
            foreach (int v in new[] { 0, 32768, 65535 })
            {
                poll(new PadState { LX = axis == 0 ? v : 32768, LY = axis == 1 ? v : 32768, RX = axis == 2 ? v : 32768, RY = axis == 3 ? v : 32768 }, false);
                Call(0x423900, 0, 0, axis, limits, limits + 4); int low = *(int*)limits, high = *(int*)(limits + 4), at = Call(0x4238A0, 0, 0, axis);
                if (v == 32768) centre &= at == 0 && low < 0 && high > 0;
                else { double part = (double)at / (at > 0 ? high : low); full &= Math.Abs(part - 1) < 0.01; seen += part.ToString("0.00") + " "; }
            }
        Check("Look: full push gives 1 in every direction (" + seen.Trim() + ")", full);
        Check("Look: middle is 0, limits on both sides", centre);

        string[] names = { "links X", "links Y", "rechts X", "rechts Y" };
        for (int swap = 0; swap < 2; swap++) for (int i = 0; i < 4; i++) for (int dir = -1; dir < 2; dir += 2)
        {
            var s = new PadState(); int v = dir < 0 ? 0 : 65535;
            if (i == 0) s.LX = v; else if (i == 1) s.LY = v; else if (i == 2) s.RX = v; else s.RY = v;
            poll(s, swap == 1);
            bool ok = true; for (int k = 0; k < 4; k++) ok &= Call(0x5440E0, State, k) == (k == (swap == 1 ? (i + 2) % 4 : i) ? dir : 0);
            Check(names[i] + " " + dir + (swap == 1 ? " swapped" : ""), ok);
        }
        for (int y = -1; y < 2; y++) for (int x = -1; x < 2; x++)
        {
            var s = new PadState(); s.Down[12] = y < 0; s.Down[13] = y > 0; s.Down[14] = x < 0; s.Down[15] = x > 0; poll(s, false);
            Check("D-pad " + x + "," + y, Call(0x5440E0, State, 4) == x && Call(0x5440E0, State, 5) == y);
        }
        Check("Lock Mouse: places in the game are right", *(short*)0x540DD9 == 0x056A && *(short*)0x542FD8 == 0x056A);
        QuickLoadTest(); EyesTest(); EnemyTest(); MoveTest();

        var five = new byte[5]; Marshal.Copy((IntPtr)QuickLoad.PadSaveAt, five, 0, 5);
        Check("Quick save on the controller: place in the game is right", Convert.ToBase64String(five) == Convert.ToBase64String(QuickLoad.PadSaveHookCode));
        int padSave = QuickLoad.PadSaveAt + 5 + BitConverter.ToInt32(QuickLoad.PadSaveHook(quickBlock), 1);
        Check("Quick save on the controller: jump target", padSave == quickBlock + QuickLoad.PadSaveCode);
        int rows = (int)VirtualAlloc(IntPtr.Zero, (IntPtr)4096, 0x3000, 4);
        for (int i = 0; i < 29; i++) *(byte*)(rows + i * 48 + 0x22) = 0xFF;
        *(int*)0x793B50 = rows; *(int*)0x7A91E6 = 0;
        Func<int> saves = () => *(int*)(quickBlock + QuickLoad.Results) + *(int*)(quickBlock + QuickLoad.Results + 4);
        foreach (Btn b in new[] { Btn.LT, Btn.X, Btn.Guide, Btn.Touch, Btn.GL })
        {
            *(byte*)(rows + 26 * 48 + 0x22) = Pads.GameNumber[(int)b];
            var s = new PadState(); s.Down[(int)b] = true; string got = ""; int from = saves();
            foreach (var step in new[] { new PadState(), s, s, new PadState(), s })
            { for (int i = 0; i < 0xE4; i++) *(byte*)(State + 0xE4 + i) = *(byte*)(State + i);      // the game does this once per frame
              poll(step, false); Call(padSave, 0x793B48, 1, 1); got += saves() - from; }
            Check("Quick save with " + b + ": once per press (" + got + ")", got == "01112");
        }
        *(byte*)(rows + 26 * 48 + 0x22) = 0xFF; int none = saves(); poll(new PadState(), false); Call(padSave, 0x793B48, 1, 1);
        Check("Quick save without a button: nothing", saves() == none);
        bool look = true; foreach (int at in QuickLoad.LookAt) look &= *(int*)at == QuickLoad.LookConstant && *(byte*)(at - 2) == 0xD8 && *(byte*)(at - 1) == 0x0D;
        Check("Look Speed: places and value are right", look && *(float*)QuickLoad.LookConstant == BitConverter.ToSingle(QuickLoad.LookValue(100), 0) && *(float*)(quickBlock + QuickLoad.LookSpeed) == *(float*)QuickLoad.LookConstant);
        Console.WriteLine(failed == 0 ? "ALL OK" : failed + " FAILED");
        return failed;
    }
}
