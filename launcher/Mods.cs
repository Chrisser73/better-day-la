using System;

/// <summary>
/// Cheats the game itself does not have. A few hooks in the game's code, switched on and off through values that the
/// launcher writes while the game is running.
/// </summary>
public static class Mods
{
    public const int Size = 0xD100;
    /// <summary>Switches in the block: one hit kills, frozen characters (0 or 1), jump factor (float).</summary>
    public const int OneHit = 0x00, Freeze = 0x04, Jump = 0x08;
    /// <summary>Own camera: switch, then x, y, z, heading, pitch, roll as floats.</summary>
    public const int Photo = 0x10, Camera = 0x14;
    /// <summary>Size of all heads (float).</summary>
    public const int Head = 0x2C;
    /// <summary>Fly mode: switch, speed (three floats), the player's skeletons, and a table with one rotation for each bone name: 1 for used, 9 floats.</summary>
    public const int Fly = 0x30, FlySpeed = 0x34, Skeletons = 0x40, SkeletonCount = 4, Poses = 0x700, PoseSize = 40, PoseCount = 128;
    /// <summary>
    /// Where the player's bones are, by the number of their name: the game notes it while it moves them. A share of -1 in Poses leaves a bone to the attack of the game
    /// and takes ours in the very picture in which the attack ends. The jump that the game plays in the air would throw the arms up otherwise.
    /// </summary>
    public const int PoseBones = 0xCE00; const int ShareCode = 0xD000;
    /// <summary>Super punch, zombie (0 or 1), movement while swimming (number of the game, 0: not swimming), first person view, size of everyone but the player (float).</summary>
    public const int SuperPunch = 0x50, Zombie = 0x54, Swim = 0x58, FirstPerson = 0x5C, Others = 0x60;
    /// <summary>Number of the name of the bone that carries the whole body.</summary>
    public const int RootName = 0x64;
    /// <summary>Characters that are being hurled away: character, end, three floats for the speed, 1: health goes to 0. The clock of the game.</summary>
    public const int Thrown = 0x1B00, ThrownCount = 10, ThrownSize = 24, Clock = 0x7A0138;
    /// <summary>The speed counts although the player does not fly.</summary>
    public const int Push = 0x124;
    /// <summary>Skeletons of characters that are hurled away, and the pose of their arms and legs (like Poses).</summary>
    public const int Limp = 0x130, LimpCount = 16, Limbs = 0x3000;
    /// <summary>Height of the hips with the pose in Poses: height of the animation * HipShare + HipHeight (floats).</summary>
    public const int HipShare = 0x174, HipHeight = 0x178;
    /// <summary>1: the table in Poses counts on the ground as well, while nobody flies or swims.</summary>
    public const int Grip = 0x17C;
    /// <summary>The clipper refuses to work in the air: "jne" behind the question whether its owner is up there.</summary>
    public const int ClipperAt = 0x50E840; public static readonly byte[] ClipperBytes = { 0x0F, 0x85, 0x4D, 0x04, 0x00, 0x00 }, ClipperFree = { 0x90, 0x90, 0x90, 0x90, 0x90, 0x90 };
    /// <summary>First person view: number of the name of each bone of the skeleton in BodySkeleton, what to do with each (Eyes), share of the view from 0 to 1.</summary>
    public const int Names = 0x4400, BodySkeleton = 0x44CC, EyeTable = 0x4E00, EyeEntry = 56, Share = 0x44C0; public const byte MaxBones = 64;
    public const int View = 0x4480, Off = 0x44B4; const int EyeAt = 0x44A8, Smooth = 0x44C4, Wrote = 0x44C8, Hide = 0x44D0, Step = 0x44D4, Three = 0x44D8, CamClock = 0x44DC, Temp = 0x44E0, Temp2 = 0x44E4, SkinCode = 0x4800, NameCode = 0x4D00, Copy = 0x5C00;
    /// <summary>First person view with something in the hand or while punching: 1, and where to the arms of the game move (up, ahead, left).</summary>
    public const int Carry = 0x1BC, Shift = 0x1B0;
    /// <summary>
    /// The launcher writes shift, Carry and table here, by turns into two places: the clock of the picture it has seen, the 16 bytes from Shift on, the table.
    /// The game takes them over once, before it draws the next picture. So every picture gets exactly one step, and nothing changes while it is drawn. Without that the arms trembled.
    /// </summary>
    public const int EyeSlots = 0xAF00, EyeSlot = 0xE20; const int EyeTaken = 0xCB50, TakeCode = 0xCC00;
    const int Rot = 0x180, Moved = 0x1A4, HandBone = 0x1C0, ApplyCode = 0x8580;
    const int Real = 0x1C4, Swapped = 0x1C8, InScene = 0x1CC, Far = 0x1D4, RestoreCode = 0x8980, CardStartCode = 0x89C0, CardEndCode = 0x8A00, SceneEndCode = 0x8A80, AgainCode = 0x8A90, ShadowCode = 0x8ACC, CheckCode = 0x8B00, DrawStartCode = 0x8E00, DrawEndCode = 0x8E40, HandCode = 0x8F00, PlaceCode = 0x9000, TurnCode = 0x9800, CameraCode = 0xA000;
    /// <summary>
    /// What is between two places? The launcher writes both and then a 1, the game answers with a 2 and what the line goes through:
    /// how many, then for each the object of the physics and how far along the line (0 to 1).
    /// </summary>
    public const int Sight = 0x1D8, SightRay = 0x1DC, SightHits = 0xAE00, SightMax = 24;
    /// <summary>Our own crosshair: number of rectangles, then for each its corners against the middle of the picture (x, y, x, y) and its color. 0: the one of the game.</summary>
    public const int CrossTable = 0xAA00, CrossMax = 8;
    const int ReachTemp = 0xAAC0, ReachCode = 0xAB00;
    const int CrossCode = 0xA800, SightCode = 0xA900;
    /// <summary>Where the game draws its crosshair, a picture of 21 pixels.</summary>
    public const int CrossAt = 0x5D32E3; const int CrossOriginal = 0x55D280, FillArea = 0x55CC60, Painter = 0x791C28, ScreenWidth = 0x793BCC, ScreenHeight = 0x793BD0;
    public static readonly byte[] CrossBytes = { 0xE8, 0x98, 0x9F, 0xF8, 0xFF };
    public static byte[] CrossHook(int block) { return Branch(0xE8, CrossAt, block + CrossCode); }
    /// <summary>Not 0 while a cutscene runs.</summary>
    public const int Scene = 0x7B05BC;
    const int Spin = 0x170, Ahead = 0x98; public const int Eye = 0x68, Above = 0x9C, Back = 0x1D0; const int Punched = 0x6C, LastClock = 0x90, ThrownNext = 0x94, Hidden = 0x118, PunchSpeed = 0x11C, PunchLift = 0x120, Distance = 0x128, HeldBefore = 0x12C;
    const int PunchCode = 0x2000, ThrowCode = 0x2080, MoveCode = 0x2180, BodyCode = 0x2280, ExtraCode = 0x2400;
    const int LastJump = 0x0C, FrameCode = 0x1C00, DamageCode = 0x2800, UpdateCode = 0x200, FindHeadCode = 0x400, ScaleHeadCode = 0x600;

    /// <summary>In the main loop of a level: "call 0x427B30".</summary>
    public const int FrameAt = 0x4E4A36, FrameOriginal = 0x427B30;
    public static readonly byte[] FrameBytes = { 0xE8, 0xF5, 0x30, 0xF4, 0xFF };
    public static byte[] FrameHook(int block) { return Branch(0xE8, FrameAt, block + FrameCode); }

    /// <summary>Start of the routine that gives a character (ecx) a new number of health points.</summary>
    public const int DamageAt = 0x507DF0;
    public static readonly byte[] DamageBytes = { 0x55, 0x8B, 0xEC, 0x56, 0x8B, 0xF1 };
    public static byte[] DamageHook(int block) { return Branch(0xE9, DamageAt, block + DamageCode, 6); }

    /// <summary>Start of the routine that moves one character (ecx) on by one frame.</summary>
    public const int UpdateAt = 0x4F9890;
    public static readonly byte[] UpdateBytes = { 0x55, 0x8B, 0xEC, 0x81, 0xEC, 0xB0, 0x01, 0x00, 0x00 };
    public static byte[] UpdateHook(int block) { return Branch(0xE9, UpdateAt, block + UpdateCode, 9); }

    /// <summary>"lea ecx, [ebp-0x88]": the camera for this frame has just been copied to there.</summary>
    public const int CameraAt = 0x52DBE0;
    public static readonly byte[] CameraBytes = { 0x8D, 0x8D, 0x78, 0xFF, 0xFF, 0xFF };
    public static byte[] CameraHook(int block) { return Branch(0xE8, CameraAt, block + CameraCode, 6); }

    /// <summary>An animation has just set one bone (esi): "mov ecx, esi; call 0x59C0F0".</summary>
    public const int BoneAt = 0x567D8A;
    public static readonly byte[] BoneBytes = { 0x8B, 0xCE, 0xE8, 0x5F, 0x43, 0x03, 0x00 };
    public static byte[] BoneHook(int block) { return Branch(0xE8, BoneAt, block + FindHeadCode, 7); }
    const int BoneChanged = 0x59C0F0, BoneMatrix = 0x59C1A0, BoneCallback = 0x570510, AfterMatrix = 0x59C16F;
    const byte HandName = 1, HeadName = 4;                                                    // number of "bip01 Head" in the fixed part of the game's list of bone names

    /// <summary>All bones of a character (esi) are worked out, the mesh is about to follow them: "mov edx, [esi]; mov eax, [ebp-8]; add edx, 0x58".</summary>
    public const int SkinAt = 0x58B508;
    public static readonly byte[] SkinBytes = { 0x8B, 0x16, 0x8B, 0x45, 0xF8, 0x83, 0xC2, 0x58 };
    /// <summary>The usual way: the graphics card moves the skin and reads the bones only while drawing. For that long the skeleton (esi) points to our copy.</summary>
    public const int CardStart = 0x58B557, CardEnd = 0x58B579, SceneEnd = 0x52DE21;
    public static readonly byte[] CardStartBytes = { 0x8A, 0x46, 0x06, 0x33, 0xFF }, CardEndBytes = { 0x5F, 0x5E, 0x8B, 0xE5, 0x5D }, SceneEndBytes = { 0x39, 0x3D, 0x3C, 0x88, 0x7C, 0x00 };
    /// <summary>The same in the routine that every drawing in a level begins with (skeleton in ebx).</summary>
    public const int DrawStart = 0x572660, DrawEnd = 0x572686;
    public static readonly byte[] DrawStartBytes = { 0x8A, 0x43, 0x06, 0x33, 0xF6 }, DrawEndBytes = { 0x8A, 0x43, 0x0B, 0x84, 0xC0 };
    public static byte[] DrawStartHook(int block) { return Branch(0xE8, DrawStart, block + DrawStartCode); }
    public static byte[] DrawEndHook(int block) { return Branch(0xE8, DrawEnd, block + DrawEndCode); }
    public static byte[] CardStartHook(int block) { return Branch(0xE8, CardStart, block + CardStartCode); }
    public static byte[] CardEndHook(int block) { return Branch(0xE9, CardEnd, block + CardEndCode); }
    /// <summary>"call 0x5A3BF0" (ecx): the shadows of all lights, before the picture itself. They are thrown by the real body, or the player would have none of his head.</summary>
    public const int ShadowAt = 0x59FDC3, ShadowOriginal = 0x5A3BF0; public static readonly byte[] ShadowBytes = { 0xE8, 0x28, 0x3E, 0x00, 0x00 };
    public static byte[] ShadowHook(int block) { return Branch(0xE8, ShadowAt, block + ShadowCode); }
    public static byte[] SceneEndHook(int block) { return Branch(0xE8, SceneEnd, block + SceneEndCode, 6); }
    public static byte[] SkinHook(int block) { return Branch(0xE8, SkinAt, block + SkinCode, 8); }

    /// <summary>Start of the routine for a hit with a fist or something held in the hand. ecx: who is hit, first argument: number of the attacker.</summary>
    public const int PunchAt = 0x5052A0;
    public static readonly byte[] PunchBytes = { 0x55, 0x8B, 0xEC, 0x81, 0xEC, 0x4C, 0x02, 0x00, 0x00 };
    public static byte[] PunchHook(int block) { return Branch(0xE9, PunchAt, block + PunchCode, 9); }
    const int PunchDamage = 0x505B6C;                                           // where that routine goes on after taking health

    /// <summary>Start of the routine that begins a movement (first argument) of a character (ecx).</summary>
    public const int MoveAt = 0x500D00;
    public static readonly byte[] MoveBytes = { 0x55, 0x8B, 0xEC, 0x51, 0x53 };
    public static byte[] MoveHook(int block) { return Branch(0xE9, MoveAt, block + MoveCode); }
    /// <summary>Movements of the game: standing, the last one of walking, running and jumping, swimming on the spot and ahead.</summary>
    public const int Stand = 0x01, LastWalk = 0x19, SwimIdle = 0x57, SwimAhead = 0x59, Jumping = 5;
    /// <summary>Value of Fly while the player is off the ground, 1 for the pose of the landing.</summary>
    public const byte Airborne = 2;
    const int Move = 0x7C, Posture = 0x6E, Held = 0x80, Mood = 0x82;
    /// <summary>In which movements the player may look around, one byte each. The three of swimming are not among them in the game.</summary>
    public const int LookAt = 0x500B84;
    public static readonly byte[] LookBytes = { 2, 2, 2 }, LookFree = { 0, 0, 0 };
    /// <summary>0 on the ground, 1 in the air, one byte.</summary>
    public const int PostureAt = Posture;
    const byte ZombieMood = 3;

    /// <summary>Everything flat on the screen goes through these three: pictures, bars, texts. "ret n" at the start hides it.</summary>
    public static readonly int[] DisplayAt = { 0x55CC60, 0x55D170, 0x553320 };
    public static readonly byte[][] DisplayBytes = { new byte[] { 0x55, 0x8B, 0xEC }, new byte[] { 0x55, 0x8B, 0xEC }, new byte[] { 0x55, 0x8B, 0xEC } },
        DisplayOff = { new byte[] { 0xC2, 0x40, 0x00 }, new byte[] { 0xC2, 0x3C, 0x00 }, new byte[] { 0xC2, 0x40, 0x00 } };

    /// <summary>Number of the player's character, list of characters, routines for the speed of a body.</summary>
    public const int Player = 0x792D28, Count = 0x792D04, Stride = 0x792D08, List = 0x792D14;
    const int GetSpeed = 0x5B50E0, SetSpeed = 0x5B5100, TakeOff = 130;     // milliseconds

    static byte[] Branch(byte op, int from, int to, int length = 5)
    {
        var p = new byte[length]; p[0] = op;
        BitConverter.GetBytes(to - (from + 5)).CopyTo(p, 1);
        for (int i = 5; i < length; i++) p[i] = 0x90;
        return p;
    }

    public static byte[] Block(int at)
    {
        var b = new byte[Size];
        BitConverter.GetBytes(1f).CopyTo(b, Jump); BitConverter.GetBytes(1f).CopyTo(b, Head); BitConverter.GetBytes(1f).CopyTo(b, Others);
        BitConverter.GetBytes(.001f).CopyTo(b, Hidden); BitConverter.GetBytes(1150f).CopyTo(b, PunchSpeed); BitConverter.GetBytes(520f).CopyTo(b, PunchLift);
        BitConverter.GetBytes(.0075f).CopyTo(b, Spin); BitConverter.GetBytes(9f).CopyTo(b, Ahead); BitConverter.GetBytes(6f).CopyTo(b, Above); BitConverter.GetBytes(-12f).CopyTo(b, Back); BitConverter.GetBytes(3000f).CopyTo(b, Far); BitConverter.GetBytes(-1).CopyTo(b, RootName); BitConverter.GetBytes(1 / 450f).CopyTo(b, Step); BitConverter.GetBytes(3f).CopyTo(b, Three); BitConverter.GetBytes(150f).CopyTo(b, Distance);
        SkinPart(at, at + SkinCode).CopyTo(b, SkinCode); TurnPart(at, at + TurnCode).CopyTo(b, TurnCode); ApplyPart(at, at + ApplyCode).CopyTo(b, ApplyCode); HandPart(at, at + HandCode).CopyTo(b, HandCode); PlacePart(at, at + PlaceCode).CopyTo(b, PlaceCode);
        AgainPart(at, at + AgainCode).CopyTo(b, AgainCode); ShadowPart(at, at + ShadowCode).CopyTo(b, ShadowCode); RestorePart(at, at + RestoreCode).CopyTo(b, RestoreCode); CardStartPart(at, at + CardStartCode).CopyTo(b, CardStartCode); CardEndPart(at, at + CardEndCode).CopyTo(b, CardEndCode); SceneEndPart(at, at + SceneEndCode).CopyTo(b, SceneEndCode); CheckPart(at, at + CheckCode).CopyTo(b, CheckCode); DrawStartPart(at, at + DrawStartCode).CopyTo(b, DrawStartCode); DrawEndPart(at, at + DrawEndCode).CopyTo(b, DrawEndCode);
        NamePart(at, at + NameCode).CopyTo(b, NameCode); CrossPart(at, at + CrossCode).CopyTo(b, CrossCode); ReachPart(at, at + ReachCode).CopyTo(b, ReachCode); SightPart(at, at + SightCode).CopyTo(b, SightCode);
        PunchPart(at, at + PunchCode).CopyTo(b, PunchCode); ThrowPart(at, at + ThrowCode).CopyTo(b, ThrowCode); MovePart(at, at + MoveCode).CopyTo(b, MoveCode);
        BodyPart(at, at + BodyCode).CopyTo(b, BodyCode); ExtraPart(at, at + ExtraCode).CopyTo(b, ExtraCode);
        FramePart(at, at + FrameCode).CopyTo(b, FrameCode); DamagePart(at, at + DamageCode).CopyTo(b, DamageCode); UpdatePart(at, at + UpdateCode).CopyTo(b, UpdateCode); CameraPart(at, at + CameraCode).CopyTo(b, CameraCode); TakePart(at, at + TakeCode).CopyTo(b, TakeCode);
        FindHeadPart(at, at + FindHeadCode).CopyTo(b, FindHeadCode); SharePart(at, at + ShareCode).CopyTo(b, ShareCode); ScaleHeadPart(at, at + ScaleHeadCode).CopyTo(b, ScaleHeadCode);
        return b;
    }

    /// <summary>Takes over the latest arms that were made for an earlier picture than this one.</summary>
    static byte[] TakePart(int block, int at)
    {
        var c = new QuickLoad.Code(at);
        c.B(0x60, 0xFC, 0x33, 0xDB, 0x8B, 0x15).I(block + EyeTaken).B(0x8B, 0x0D).I(Clock).B(0x3B, 0xD1).Jump(0x8E, "past").B(0x33, 0xD2); c.Label("past");     // edx = clock of the last ones, 0 after the clock went back
        for (int i = 0; i < 2; i++)
        {
            int slot = block + EyeSlots + i * EyeSlot;
            c.B(0xA1).I(slot).B(0x3B, 0xC1).Jump(0x8D, "no" + i).B(0x3B, 0xC2).Jump(0x8E, "no" + i).B(0x8B, 0xD0, 0xBB).I(slot); c.Label("no" + i);
        }
        c.B(0x85, 0xDB).Jump(0x84, "out").B(0x89, 0x15).I(block + EyeTaken).B(0x8D, 0x73, 0x04, 0xBF).I(block + Shift).B(0xB9).I(4).B(0xF3, 0xA5);
        c.B(0xBF).I(block + EyeTable).B(0xB9).I(MaxBones * EyeEntry / 4).B(0xF3, 0xA5);
        c.Label("out"); c.B(0x61, 0xC3);
        return c.Finish(PoseBones - TakeCode);
    }

    /// <summary>Higher jumps: when the push of a jump is over, the upward speed is multiplied once.</summary>
    static byte[] FramePart(int block, int at)
    {
        var c = new QuickLoad.Code(at);
        c.B(0x60).Call(block + RestoreCode);                                    // pushad
        c.B(0xA1).I(Player).B(0x85, 0xC0).Jump(0x8E, "out");
        c.B(0x48, 0x0F, 0xAF, 0x05).I(Stride).B(0x03, 0x05).I(List).B(0x8B, 0x30);      // esi = player
        c.B(0x85, 0xF6).Jump(0x84, "out");
        c.Call(block + ExtraCode).Call(block + SightCode);
        c.B(0x83, 0x3D).I(block + Fly).B(0).Jump(0x85, "driven").B(0x83, 0x3D).I(block + Push).B(0).Jump(0x84, "walking");
        c.Label("driven");
        Body(c, "out");
        for (int i = 2; i >= 0; i--) c.B(0xFF, 0x35).I(block + FlySpeed + 4 * i);
        c.B(0x8B, 0xCF).Call(SetSpeed).Jump(0, "out");
        c.Label("walking");
        c.B(0x8B, 0x86).I(0x158).B(0x3B, 0x05).I(block + LastJump).Jump(0x84, "out");   // time of the last take-off
        c.B(0x85, 0xC0).Jump(0x84, "out");
        c.B(0x8B, 0x15).I(Clock).B(0x2B, 0xD0, 0x81, 0xFA).I(TakeOff).Jump(0x82, "out");    // the game still accelerates
        c.B(0xA3).I(block + LastJump);
        c.B(0x81, 0x3D).I(block + Jump).I(0x3F800000).Jump(0x84, "out");
        Body(c, "out");
        c.B(0x8B, 0xCF).Call(GetSpeed);
        c.B(0x83, 0x78, 0x08, 0x00).Jump(0x8E, "out");                                  // falling, not jumping
        c.B(0xD9, 0x40, 0x08, 0xD8, 0x0D).I(block + Jump);
        c.B(0x51, 0xD9, 0x1C, 0x24, 0xFF, 0x70, 0x04, 0xFF, 0x30, 0x8B, 0xCF).Call(SetSpeed);
        c.Label("out");
        c.B(0x61, 0xE9).I(FrameOriginal - (at + c.Length + 4));                 // popad, on to the original routine
        return c.Finish(PunchCode - FrameCode);
    }

    /// <summary>edi = body of the character in esi.</summary>
    static void Body(QuickLoad.Code c, string none)
    {
        c.B(0x8B, 0x86).I(0x178).B(0x85, 0xC0).Jump(0x84, none).B(0x8B, 0x48, 0x70);   // ecx = number of the body
        c.B(0x85, 0xC9).Jump(0x8E, none);
        c.B(0x8B, 0x86).I(0x190).B(0x85, 0xC0).Jump(0x84, none);
        c.B(0x8B, 0x80).I(0x8E).B(0x85, 0xC0).Jump(0x84, none).B(0x83, 0xC0, 0x25);    // eax = list of bodies
        c.B(0x3B, 0x48, 0x0C).Jump(0x8F, none);
        c.B(0x49, 0x0F, 0xAF, 0x48, 0x10, 0x8B, 0x50, 0x1C, 0x8B, 0x3C, 0x11);          // edi = body
        c.B(0x85, 0xFF).Jump(0x84, none);
    }

    /// <summary>Table of the kinds of characters. Byte 3 is the UnitClass of unit.res: 0 civilians, 1 uniforms, 2 to 10 terrorists, gangs, robbers and A.S.S., then animals.</summary>
    public const int Kinds = 0x793DD0, KindSize = 149;
    /// <summary>The game's own questions when it hands out good and bad faces: is this character infected (this = character), and on which side is this kind (argument = its row in the table).</summary>
    const int InfectedAt = 0x502160, SideAt = 0x51E240; const byte Hostile = 2;
    /// <summary>The same two questions from outside. virus: the 4 bytes at +0x302 of the character (value, lowest), most: those at +0x306 (highest), kind: the 4 bytes at +1 of its kind.</summary>
    public static bool IsEnemy(int virus, int most, int kind)
    {
        short value = (short)virus; if (value >= (short)(virus >> 16) && value <= (short)most) return true;
        int size = kind >> 8 & 255, side = kind >> 16 & 255, type = kind >> 24 & 255;
        return side >= 2 && side <= 10 || side == 11 && (type == 0x20 && size == 4 || type == 0x21 || type == 0x22 || type == 0x24);     // 11: animals, some of them attack
    }

    /// <summary>One hit kills: an enemy who loses health loses all of it. Civilians and companions take normal damage.</summary>
    static byte[] DamagePart(int block, int at)
    {
        var c = new QuickLoad.Code(at);
        c.B(0x39, 0x0D).I(block + Punched).Jump(0x85, "normal").B(0x81, 0x3C, 0x24).I(PunchDamage).Jump(0x85, "normal");
        c.Call(block + ThrowCode).Jump(0, "enemy");
        c.Label("normal");
        c.B(0x83, 0x3D).I(block + OneHit).B(0).Jump(0x84, "out");
        c.B(0x8B, 0x41, 0x04, 0x3B, 0x05).I(Player).Jump(0x84, "out");
        c.B(0x0F, 0xBF, 0x41, 0x78, 0x3B, 0x44, 0x24, 0x04).Jump(0x8E, "out");  // not less than before
        c.Call(InfectedAt).B(0x85, 0xC0).Jump(0x85, "enemy");                   // leaves ecx alone
        c.B(0x0F, 0xBF, 0x41, 0x30, 0x85, 0xC0).Jump(0x8E, "out");              // eax = kind of character
        c.B(0x69, 0xC0).I(KindSize).B(0x03, 0x05).I(Kinds).B(0x2D).I(KindSize);
        c.B(0x51, 0x50).Call(SideAt).B(0x59, 0x83, 0xF8, Hostile).Jump(0x85, "out");
        c.Label("enemy");
        c.B(0xC7, 0x44, 0x24, 0x04).I(0);
        c.Label("out");
        c.B(DamageBytes).B(0xE9).I(DamageAt + 6 - (at + c.Length + 4));
        return c.Finish(Limbs - DamageCode);
    }

    /// <summary>First person view. The step from one view to the other runs with the clock of the game, cutscenes always have the normal one.</summary>
    static byte[] CameraPart(int block, int at)
    {
        var c = new QuickLoad.Code(at);
        c.Call(block + RestoreCode).Call(block + CheckCode).Call(block + TakeCode).B(0xC7, 0x05).I(block + InScene).I(1);      // drawing starts right after this
        c.B(0x83, 0x3D).I(block + Photo).B(0).Jump(0x84, "eyes");
        c.B(0x60, 0xFC, 0xBE).I(block + Camera).B(0x8D, 0xBD).I(-0x88).B(0xB9).I(6).B(0xF3, 0xA5, 0x61).Jump(0, "out");     // copies the six values
        c.Label("eyes"); c.B(0x50, 0x51, 0x33, 0xC9);                           // ecx = 1: first person wanted
        c.B(0x83, 0x3D).I(block + FirstPerson).B(0).Jump(0x84, "goal").B(0x83, 0x3D).I(Scene).B(0).Jump(0x85, "goal").B(0x83, 0x3D).I(block + Eye).B(0).Jump(0x84, "goal").B(0x41); c.Label("goal");
        c.B(0xA1).I(Clock).B(0x50, 0x2B, 0x05).I(block + CamClock).B(0x8F, 0x05).I(block + CamClock).B(0x3D).I(100).Jump(0x86, "time").B(0xB8).I(16); c.Label("time");
        c.B(0xA3).I(block + Temp).B(0xDB, 0x05).I(block + Temp).B(0xD8, 0x0D).I(block + Step).B(0x85, 0xC9).Jump(0x85, "nearer").B(0xD9, 0xE0); c.Label("nearer");
        c.B(0xD8, 0x05).I(block + Share).B(0xD9, 0x1D).I(block + Share).B(0xA1).I(block + Share);       // positive floats compare like integers
        c.B(0x85, 0xC0).Jump(0x89, "above").B(0x33, 0xC0); c.Label("above");
        c.B(0x3D).I(0x3F800000).Jump(0x8E, "below").B(0xB8).I(0x3F800000); c.Label("below");
        c.B(0xA3).I(block + Share).B(0x33, 0xC9, 0x3D).I(0x3F4CCCCD).Jump(0x8C, "seen").B(0x41); c.Label("seen"); c.B(0x89, 0x0D).I(block + Hide);
        c.B(0x85, 0xC0).Jump(0x85, "inside");
        c.B(0xA1).I(block + Wrote).B(0x85, 0xC0).Jump(0x84, "none").B(0x39, 0x85).I(-0x70).Jump(0x85, "back").B(0xA1).I(block + Distance).B(0x89, 0x85).I(-0x70);
        c.Label("back"); c.B(0x83, 0x25).I(block + Wrote).B(0).Jump(0, "none");
        c.Label("inside");
        c.B(0xD9, 0x05).I(block + Share).B(0xD9, 0xC0, 0xD8, 0xC0, 0xD8, 0x2D).I(block + Three).B(0xD8, 0xC9, 0xDE, 0xC9, 0xD9, 0x1D).I(block + Smooth);     // w * w * (3 - 2 * w)
        c.B(0x8B, 0x85).I(-0x70).B(0x3B, 0x05).I(block + Wrote).Jump(0x84, "same").B(0xA3).I(block + Distance); c.Label("same");      // the game keeps the distance to the point it looks at
        c.B(0xD9, 0xE8, 0xD8, 0x25).I(block + Distance).B(0xD8, 0x0D).I(block + Smooth).B(0xD8, 0x05).I(block + Distance).B(0xD9, 0x95).I(-0x70).B(0xD9, 0x1D).I(block + Wrote);
        // axes of the view, up, ahead, left: from the heading (cosine ch, sine sh) and the pitch (cp, sp), down is positive
        int v = block + View, ch = v + 28, sh = block + Temp, cp = v + 8, sp = block + Temp2;
        c.B(0xD9, 0x85).I(-0x7C).B(0xD9, 0xFB, 0xD9, 0x1D).I(ch).B(0xD9, 0x15).I(sh).B(0xD9, 0xE0, 0xD9, 0x1D).I(v + 24).B(0xD9, 0xEE, 0xD9, 0x1D).I(v + 32);
        c.B(0xD9, 0x85).I(-0x78).B(0xD9, 0xFB, 0xD9, 0x1D).I(cp).B(0xD9, 0x15).I(sp).B(0xD9, 0xE0, 0xD9, 0x1D).I(v + 20);
        foreach (var p in new[] { new[] { sp, ch, v }, new[] { sp, sh, v + 4 }, new[] { cp, ch, v + 12 }, new[] { cp, sh, v + 16 } }) c.B(0xD9, 0x05).I(p[0]).B(0xD8, 0x0D).I(p[1]).B(0xD9, 0x1D).I(p[2]);
        // the head's position plus a bit in the direction of view. Looking down it leans over the feet: from there the legs are seen from the front, and the hips, where the body ends, stay behind the lower edge of the picture
        c.B(0xD9, 0x05).I(v + 12).B(0xD8, 0x0D).I(block + Ahead).B(0xD9, 0x1D).I(block + Off).B(0xD9, 0x05).I(v + 16).B(0xD8, 0x0D).I(block + Ahead).B(0xD9, 0x1D).I(block + Off + 4);
        c.B(0xF6, 0x05).I(sp + 3).B(0x80).Jump(0x85, "up");
        for (int k = 0; k < 2; k++) c.B(0xD9, 0x05).I(block + Off + 4 * k).B(0xD9, 0x05).I(v + 4 * k).B(0xD8, 0x0D).I(block + Back).B(0xDE, 0xE9, 0xD9, 0x1D).I(block + Off + 4 * k);
        c.Label("up");
        c.Call(block + TurnCode).B(0xA1).I(block + Above).B(0xA3).I(block + Off + 8).B(0xA1).I(block + Eye).B(0x85, 0xC0).Jump(0x84, "none");
        c.B(0x60, 0x8B, 0xC8).Call(BoneMatrix).B(0x61);                         // the game only works out bones it can see, and without this place it would never see them
        // A head that is no number or far away from the camera of the game is not used: with such a place the sound (OpenAL) never stops calculating and the game hangs.
        for (int i = 0; i < 3; i++) c.B(0xD9, 0x80).I(0x88 + 4 * i).B(0xD8, 0xA5).I(-0x88 + 4 * i).B(0xD9, 0xE1, 0xD9, 0x05).I(block + Far).B(0xDF, 0xF1, 0xDD, 0xD8).Jump(0x86, "none");
        for (int i = 0; i < 3; i++) c.B(0xD9, 0x80).I(0x88 + 4 * i).B(0xD8, 0x05).I(block + Off + 4 * i).B(0xD8, 0xA5).I(-0x88 + 4 * i).B(0xD8, 0x0D).I(block + Smooth).B(0xD8, 0x85).I(-0x88 + 4 * i).B(0xD9, 0x9D).I(-0x88 + 4 * i);
        // The arms belong to this camera, not to the head: the player still moves before the picture is drawn, and the weapon would jump up and down.
        for (int i = 0; i < 3; i++) c.B(0x8B, 0x85).I(-0x88 + 4 * i).B(0xA3).I(block + EyeAt + 4 * i);
        c.Label("none"); c.B(0x59, 0x58);
        c.Label("out");
        c.B(CameraBytes).B(0xC3);
        return c.Finish(CrossCode - CameraCode);
    }

    /// <summary>
    /// Upper arm (matrix at edi, entry of the table at edx): begins at a place against the camera and ends where the forearm (entry: At) begins.
    /// Its length is stretched to fit, it is turned like the forearm.
    /// </summary>
    static byte[] ReachPart(int block, int at)
    {
        var c = new QuickLoad.Code(at); int d = block + ReachTemp, y = d + 12, z = d + 24;
        c.B(0x50, 0x69, 0x42, 0x04).I(0xA0).B(0x05).I(block + Copy + 0x58);        // eax = matrix of the forearm
        for (int k = 0; k < 3; k++)
        {
            for (int j = 0; j < 3; j++) { c.B(0xD9, 0x42, (byte)(8 + 4 * j), 0xD8, 0x0D).I(block + View + 12 * j + 4 * k); if (j > 0) c.B(0xDE, 0xC1); }
            c.B(0xD8, 0x05).I(block + EyeAt + 4 * k).B(0xD9, 0x57, (byte)(0x30 + 4 * k), 0xD8, 0x68, (byte)(0x30 + 4 * k), 0xD9, 0x1D).I(d + 4 * k);      // way to the elbow
        }
        for (int pass = 0; pass < 2; pass++)
        {
            int to = pass == 0 ? y : z;                                         // y = z of the forearm x way, z = way x y
            for (int k = 0; k < 3; k++)
            {
                int a = (k + 1) % 3 * 4, b = (k + 2) % 3 * 4;
                if (pass == 0) c.B(0xD9, 0x40, (byte)(32 + a), 0xD8, 0x0D).I(d + b).B(0xD9, 0x40, (byte)(32 + b), 0xD8, 0x0D).I(d + a);
                else c.B(0xD9, 0x05).I(d + a).B(0xD8, 0x0D).I(y + b).B(0xD9, 0x05).I(d + b).B(0xD8, 0x0D).I(y + a);
                c.B(0xDE, 0xE9, 0xD9, 0x1D).I(to + 4 * k);
            }
            for (int k = 0; k < 3; k++) { c.B(0xD9, 0x05).I(to + 4 * k).B(0xD8, 0xC8); if (k > 0) c.B(0xDE, 0xC1); }
            c.B(0xD9, 0xFA);                                                    // length
            for (int k = 0; k < 3; k++) c.B(0xD9, 0x05).I(to + 4 * k).B(0xD8, 0xF1, 0xD9, 0x15).I(to + 4 * k).B(0xD9, 0x5F, (byte)(16 + 16 * pass + 4 * k));
            c.B(0xDD, 0xD8);
        }
        // always as long as an arm is: the shoulder, which nobody sees, moves instead. A stretched arm looked broken at the elbow.
        for (int k = 0; k < 3; k++) { c.B(0xD9, 0x05).I(d + 4 * k).B(0xD8, 0xC8); if (k > 0) c.B(0xDE, 0xC1); }
        c.B(0xD9, 0xFA);
        for (int k = 0; k < 3; k++) c.B(0xD9, 0x05).I(d + 4 * k).B(0xD8, 0xF1, 0xD9, 0x57, (byte)(4 * k), 0xD8, 0x72, 0x14, 0xD8, 0x68, (byte)(0x30 + 4 * k), 0xD9, 0x5F, (byte)(0x30 + 4 * k));
        c.B(0xDD, 0xD8);
        c.B(0x58, 0xC3);
        return c.Finish(SightHits - ReachCode);
    }

    /// <summary>Takes the place of the routine that draws a picture (17 arguments): plain rectangles around the middle of the screen.</summary>
    static byte[] CrossPart(int block, int at)
    {
        var c = new QuickLoad.Code(at);
        c.B(0x60, 0xBE).I(block + CrossTable).B(0x8B, 0x1E, 0x83, 0xC6, 0x04, 0x85, 0xDB).Jump(0x84, "game");      // ebx = how many, esi = the first one
        c.Label("next");
        c.B(0x6A, 0x00); for (int i = 0; i < 4; i++) c.B(0x6A, 0xFF); for (int i = 0; i < 3; i++) c.B(0x6A, 0x00);
        c.B(0x6A, 0x04, 0x6A, 0x00, 0xFF, 0x76, 0x10, 0x6A, 0x07);
        for (int i = 3; i >= 0; i--) c.B(0xA1).I(i % 2 == 0 ? ScreenWidth : ScreenHeight).B(0xD1, 0xF8, 0x03, 0x46, (byte)(4 * i), 0x50);
        c.B(0xB9).I(Painter).Call(FillArea).B(0x83, 0xC6, 20, 0x4B).Jump(0x85, "next");
        c.B(0x61, 0xC2, 0x44, 0x00);
        c.Label("game"); c.B(0x61, 0xE9).I(CrossOriginal - (at + c.Length + 4));
        return c.Finish(SightCode - CrossCode);
    }

    /// <summary>Once per frame, esi = player: answers the question in Sight the way the game keeps its camera out of walls (0x4190FD).</summary>
    static byte[] SightPart(int block, int at)
    {
        const int Begin = 0x5A7E30, Cast = 0x5A7210, End = 0x5A7E50, Walls = 0x10000; var c = new QuickLoad.Code(at);
        c.B(0x83, 0x3D).I(block + Sight).B(1).Jump(0x85, "out").B(0x60);
        c.B(0x8B, 0x86).I(0x190).B(0x85, 0xC0).Jump(0x84, "none").B(0x8B, 0xB8).I(0x8E).B(0x85, 0xFF).Jump(0x84, "none");      // edi = physics of the level
        c.B(0x83, 0xEC, 0x60, 0x8B, 0xDC, 0x8B, 0xCB).Call(Begin);                                                                   // ebx = list of hits
        c.B(0x6A, 0x01, 0x68).I(Walls).B(0x6A, 0x00, 0x6A, 0x00, 0xFF, 0xB6).I(0xDC).B(0x53);
        for (int i = 5; i >= 0; i--) c.B(0xFF, 0x35).I(block + SightRay + 4 * i);
        c.B(0x8D, 0x4F, 0x04).Call(Cast);
        c.B(0x8B, 0x73, 0x0C, 0x83, 0xFE, SightMax).Jump(0x8E, "fits").B(0xBE).I(SightMax); c.Label("fits");                            // esi = how many
        c.B(0x89, 0x35).I(block + SightHits).B(0x33, 0xD2);
        c.Label("hit"); c.B(0x3B, 0xD6).Jump(0x8D, "all").B(0x8B, 0xC2, 0x0F, 0xAF, 0x43, 0x10, 0x03, 0x43, 0x1C);                      // eax = the hit
        c.B(0x8B, 0x48, 0x20, 0x89, 0x0C, 0xD5).I(block + SightHits + 8).B(0x8B, 0x48, 0x18, 0x33, 0xC0);
        c.B(0x83, 0xF9, 0x01).Jump(0x8C, "no").B(0x3B, 0x4F, 0x31).Jump(0x8F, "no");
        c.B(0x49, 0x0F, 0xAF, 0x4F, 0x35, 0x03, 0x4F, 0x41, 0x8B, 0x01); c.Label("no");
        c.B(0x89, 0x04, 0xD5).I(block + SightHits + 4).B(0x42).Jump(0, "hit");
        c.Label("all"); c.B(0xC7, 0x05).I(block + Sight).I(2);
        c.B(0x8B, 0xCB).Call(End).B(0x83, 0xC4, 0x60); c.Label("none"); c.B(0x61);
        c.Label("out"); c.B(0xC3);
        return c.Finish(CrossTable - SightCode);
    }

    /// <summary>
    /// First person view, right before the player is drawn: edx = matrices of all bones. They are copied, and in the copy the table of
    /// Eyes takes chest and head away and puts the arms in front of the camera. The game goes on with the bones it has.
    /// </summary>
    static byte[] SkinPart(int block, int at)
    {
        var c = new QuickLoad.Code(at);
        c.B(SkinBytes).B(0x83, 0x3D).I(block + Hide).B(0).Jump(0x84, "out").B(0x8B, 0x0D).I(block + BodySkeleton).B(0x85, 0xC9).Jump(0x84, "out").B(0x8B, 0x09, 0x3B, 0x0E).Jump(0x85, "out");      // what is drawn has the same bones as the player
        c.B(0x80, 0x7E, 0x06, MaxBones).Jump(0x87, "out").B(0x83, 0x3D).I(block + Eye).B(0).Jump(0x84, "out");
        c.B(0x60, 0x0F, 0xB6, 0x5E, 0x06, 0x6B, 0xCB, 0x28, 0x8B, 0x36, 0xBF).I(block + Copy).B(0xFC, 0xF3, 0xA5);        // ebx = number of bones
        c.B(0x53, 0xBA).I(block + EyeTable).B(0xBF).I(block + Copy + 0x58);
        c.Label("arms");
        c.B(0x83, 0x3A, Eyes.Carried).Jump(0x85, "own").Call(block + ApplyCode).Jump(0, "next"); c.Label("own");
        c.B(0x83, 0x3A, Eyes.Camera).Jump(0x85, "next");
        c.Call(block + PlaceCode);
        c.Label("next");
        c.B(0x83, 0xC2, EyeEntry, 0x81, 0xC7).I(0xA0).B(0x4B).Jump(0x85, "arms");
        c.B(0x8B, 0x1C, 0x24, 0xBA).I(block + EyeTable).B(0xBF).I(block + Copy + 0x58);      // upper arms go from our shoulder to the elbow, wherever that is now
        c.Label("reach"); c.B(0x83, 0x3A, Eyes.Reach).Jump(0x85, "short").Call(block + ReachCode); c.Label("short");
        c.B(0x83, 0xC2, EyeEntry, 0x81, 0xC7).I(0xA0).B(0x4B).Jump(0x85, "reach");
        c.B(0x5B, 0xBA).I(block + EyeTable).B(0xBF).I(block + Copy + 0x58);
        c.Label("points");
        c.B(0x83, 0x3A, Eyes.Point).Jump(0x85, "more");
        for (int r = 0; r < 3; r++) for (int k = 0; k < 3; k++) { byte to = (byte)(r * 16 + k * 4); c.B(0xD9, 0x47, to, 0xD8, 0x0D).I(block + Hidden).B(0xD9, 0x5F, to); }
        c.B(0x69, 0x4A, 0x04).I(0xA0).B(0x81, 0xC1).I(block + Copy + 0x88);
        for (int k = 0; k < 3; k++) c.B(0x8B, 0x41, (byte)(4 * k), 0x89, 0x47, (byte)(0x30 + 4 * k));
        c.Label("more");
        c.B(0x83, 0xC2, EyeEntry, 0x81, 0xC7).I(0xA0).B(0x4B).Jump(0x85, "points");
        c.B(0x61, 0xBA).I(block + Copy + 0x58);
        c.Label("out"); c.B(0xC3);
        return c.Finish(NameCode - SkinCode);
    }

    /// <summary>Once per frame: the rotation from the game's arms, which only follow the heading, to the view, and the shift. The hand has to be worked out again.</summary>
    static byte[] TurnPart(int block, int at)
    {
        var c = new QuickLoad.Code(at); int v = block + View, ch = v + 28, less = v + 24, sh = block + Temp;
        c.B(0x50);
        for (int k = 0; k < 3; k++)
        {
            c.B(0xD9, 0x05).I(ch).B(0xD8, 0x0D).I(v + 12 + 4 * k).B(0xD9, 0x05).I(less).B(0xD8, 0x0D).I(v + 24 + 4 * k).B(0xDE, 0xC1, 0xD9, 0x1D).I(block + Rot + 4 * k);
            c.B(0xD9, 0x05).I(sh).B(0xD8, 0x0D).I(v + 12 + 4 * k).B(0xD9, 0x05).I(ch).B(0xD8, 0x0D).I(v + 24 + 4 * k).B(0xDE, 0xC1, 0xD9, 0x1D).I(block + Rot + 12 + 4 * k);
            c.B(0xA1).I(v + 4 * k).B(0xA3).I(block + Rot + 24 + 4 * k);
            for (int j = 0; j < 3; j++) { c.B(0xD9, 0x05).I(block + Shift + 4 * j).B(0xD8, 0x0D).I(v + 12 * j + 4 * k); if (j > 0) c.B(0xDE, 0xC1); }
            c.B(0xD9, 0x1D).I(block + Moved + 4 * k);
        }
        c.B(0xA1).I(block + Eye).B(0x85, 0xC0).Jump(0x84, "out");
        for (int i = 0; i < 3; i++) c.B(0xD9, 0x80).I(0x88 + 4 * i).B(0xD8, 0x05).I(block + Off + 4 * i).B(0xD9, 0x1D).I(block + EyeAt + 4 * i);
        c.B(0xA1).I(block + HandBone).B(0x85, 0xC0).Jump(0x84, "out").B(0xC7, 0x40, 0x54).I(1); c.Label("out"); c.B(0x58, 0xC3);
        return c.Finish(CameraCode - TurnCode);
    }

    /// <summary>Moves the matrix at edi with the view: turned around the eye, then shifted.</summary>
    static byte[] ApplyPart(int block, int at)
    {
        var c = new QuickLoad.Code(at); c.B(0x50, 0xA1).I(block + Eye).B(0x85, 0xC0).Jump(0x84, "out");
        for (int k = 0; k < 3; k++) c.B(0xD9, 0x47, (byte)(0x30 + 4 * k), 0xD8, 0xA0).I(0x88 + 4 * k).B(0xD8, 0x25).I(block + Off + 4 * k).B(0xD9, 0x5F, (byte)(0x30 + 4 * k));
        for (int r = 0; r < 4; r++)
        {
            for (int k = 0; k < 3; k++)
            {
                for (int j = 0; j < 3; j++) { c.B(0xD9, 0x47, (byte)(16 * r + 4 * j), 0xD8, 0x0D).I(block + Rot + 12 * j + 4 * k); if (j > 0) c.B(0xDE, 0xC1); }
                if (r == 3) c.B(0xD8, 0x05).I(block + EyeAt + 4 * k).B(0xD8, 0x05).I(block + Moved + 4 * k);
            }
            for (int k = 2; k >= 0; k--) c.B(0xD9, 0x5F, (byte)(16 * r + 4 * k));
        }
        c.Label("out"); c.B(0x58, 0xC3);
        return c.Finish(RestoreCode - ApplyCode);
    }

    /// <summary>Puts the matrix at edi where the entry of the table at edx wants it, against the camera.</summary>
    static byte[] PlacePart(int block, int at)
    {
        var c = new QuickLoad.Code(at);
        c.B(0x81, 0x7A, 0x04).I(0x3F800000).Jump(0x84, "whole").Call(block + ApplyCode); c.Label("whole");       // on the way between the arms of the game and ours
        for (int r = 0; r < 4; r++) for (int k = 0; k < 3; k++)
        {
            byte to = (byte)(r * 16 + k * 4);
            for (int j = 0; j < 3; j++) { c.B(0xD9, 0x42, (byte)(8 + r * 12 + j * 4), 0xD8, 0x0D).I(block + View + j * 12 + k * 4); if (j > 0) c.B(0xDE, 0xC1); }
            if (r == 3) c.B(0xD8, 0x05).I(block + EyeAt + 4 * k);
            c.B(0xD8, 0x67, to, 0xD8, 0x4A, 0x04, 0xD8, 0x47, to, 0xD9, 0x5F, to);
        }
        c.B(0xC3);
        return c.Finish(TurnCode - PlaceCode);
    }

    /// <summary>Callback of the right hand (ebx). What it holds hangs on it and moves along.</summary>
    static byte[] HandPart(int block, int at)
    {
        var c = new QuickLoad.Code(at);
        c.B(0x81, 0x3C, 0x24).I(AfterMatrix).Jump(0x85, "out").B(0x83, 0x3D).I(block + Hide).B(0).Jump(0x84, "out").B(0x83, 0x3D).I(block + Carry).B(0).Jump(0x84, "own");
        c.B(0x57, 0x8D, 0x7B, 0x58).Call(block + ApplyCode).B(0x5F).Jump(0, "out");
        c.Label("own"); c.B(0x60, 0x8B, 0x0D).I(block + BodySkeleton).B(0x85, 0xC9).Jump(0x84, "no").B(0x8B, 0xC3, 0x2B, 0x01, 0x33, 0xD2, 0xB9).I(0xA0).B(0xF7, 0xF1, 0x83, 0xF8, MaxBones).Jump(0x83, "no");      // eax = place of the bone in the table
        c.B(0x6B, 0xC0, EyeEntry, 0x8D, 0x90).I(block + EyeTable).B(0x83, 0x3A, Eyes.Camera).Jump(0x85, "no").B(0x8D, 0x7B, 0x58).Call(block + PlaceCode);
        c.Label("no"); c.B(0x61);
        c.Label("out"); c.B(0xE9).I(BoneCallback - (at + c.Length + 4));
        return c.Finish(PlaceCode - HandCode);
    }

    /// <summary>Gives the skeleton its own bones back.</summary>
    static byte[] RestorePart(int block, int at)
    {
        var c = new QuickLoad.Code(at);
        c.B(0x50, 0x51, 0xA1).I(block + Swapped).B(0x85, 0xC0).Jump(0x84, "none").B(0x8B, 0x0D).I(block + Real).B(0x89, 0x08);
        c.Label("none"); c.B(0x33, 0xC0, 0xA3).I(block + Swapped).B(0xA3).I(block + InScene).B(0x59, 0x58, 0xC3);
        return c.Finish(CardStartCode - RestoreCode);
    }

    /// <summary>The game works out the bones of a skeleton (esi) again: it needs the real ones for that.</summary>
    static byte[] CardStartPart(int block, int at)
    {
        var c = new QuickLoad.Code(at);
        c.B(0x81, 0x3E).I(block + Copy).Jump(0x85, "own").B(0xA1).I(block + Real).B(0x89, 0x06, 0xC7, 0x05).I(block + Swapped).I(0);
        c.Label("own"); c.B(CardStartBytes).B(0xC3);
        return c.Finish(CardEndCode - CardStartCode);
    }

    /// <summary>All bones are done, drawing comes next.</summary>
    static byte[] CardEndPart(int block, int at)
    {
        var c = new QuickLoad.Code(at);
        c.B(0x83, 0x3D).I(block + InScene).B(0).Jump(0x84, "out"); GiveBack(c, block); c.Call(block + SkinCode).B(0x81, 0xFA).I(block + Copy + 0x58).Jump(0x85, "out");
        c.B(0x8B, 0x06, 0xA3).I(block + Real).B(0x89, 0x35).I(block + Swapped).B(0xC7, 0x06).I(block + Copy);
        c.Label("out"); c.B(CardEndBytes).B(0xC2, 0x04, 0x00);
        return c.Finish(SceneEndCode - CardEndCode);
    }

    /// <summary>One thing at a time: what was drawn before gets its bones back.</summary>
    static void GiveBack(QuickLoad.Code c, int block)
    {
        c.B(0xA1).I(block + Swapped).B(0x85, 0xC0).Jump(0x84, "free").B(0x8B, 0x15).I(block + Real).B(0x89, 0x10, 0x33, 0xC0, 0xA3).I(block + Swapped); c.Label("free");
    }

    static byte[] DrawStartPart(int block, int at)
    {
        var c = new QuickLoad.Code(at);
        c.B(0x81, 0x3B).I(block + Copy).Jump(0x85, "own").B(0xA1).I(block + Real).B(0x89, 0x03, 0xC7, 0x05).I(block + Swapped).I(0);
        c.Label("own"); c.B(DrawStartBytes).B(0xC3);
        return c.Finish(DrawEndCode - DrawStartCode);
    }

    static byte[] DrawEndPart(int block, int at)
    {
        var c = new QuickLoad.Code(at);
        c.B(0x83, 0x3D).I(block + InScene).B(0).Jump(0x84, "out").B(0x83, 0x3B, 0x00).Jump(0x84, "out"); GiveBack(c, block); c.B(0x56, 0x8B, 0xF3).Call(block + SkinCode).B(0x81, 0xFA).I(block + Copy + 0x58).Jump(0x85, "same");
        c.B(0x8B, 0x06, 0xA3).I(block + Real).B(0x89, 0x35).I(block + Swapped).B(0xC7, 0x06).I(block + Copy);
        c.Label("same"); c.B(0x5E); c.Label("out"); c.B(DrawEndBytes).B(0xC3);
        return c.Finish(HandCode - DrawEndCode);
    }

    static byte[] SceneEndPart(int block, int at) { var c = new QuickLoad.Code(at); c.Call(block + RestoreCode).B(SceneEndBytes).B(0xC3); return c.Finish(AgainCode - SceneEndCode); }

    /// <summary>Head and right hand are worked out once more, with what hangs on them: both look different while Hide is set.</summary>
    static byte[] AgainPart(int block, int at)
    {
        var c = new QuickLoad.Code(at); c.B(0x60);
        foreach (int one in new[] { Eye, HandBone }) { c.B(0xA1).I(block + one).B(0x85, 0xC0).Jump(0x84, "no" + one).B(0x89, 0x40, 0x54, 0x8B, 0xC8).Call(BoneMatrix); c.Label("no" + one); }      // any number but 0 at +0x54 means: changed
        c.B(0x61, 0xC3); return c.Finish(ShadowCode - AgainCode);
    }

    /// <summary>For the shadows the copy of the bones is out of use, the head has its size and the hand its place. Afterwards everything is as before.</summary>
    static byte[] ShadowPart(int block, int at)
    {
        var c = new QuickLoad.Code(at); c.B(0xFF, 0x35).I(block + InScene).B(0xFF, 0x35).I(block + Hide).Call(block + RestoreCode).B(0x83, 0x25).I(block + Hide).B(0).Call(block + AgainCode).Call(ShadowOriginal).B(0x8F, 0x05).I(block + Hide).B(0x8F, 0x05).I(block + InScene).B(0xE9).I(block + AgainCode - (at + c.Length + 4)); return c.Finish(CheckCode - ShadowCode);
    }

    /// <summary>Forgets head, hand and skeleton if they do not belong to the player of this moment. The bones of the last level are gone after loading.</summary>
    static byte[] CheckPart(int block, int at)
    {
        var c = new QuickLoad.Code(at);
        c.B(0x60, 0x33, 0xF6, 0xA1).I(Player).B(0x85, 0xC0).Jump(0x8E, "test").B(0x83, 0x3D).I(List).B(0).Jump(0x84, "test");      // esi: model of the player, nothing at first
        c.B(0x48, 0x0F, 0xAF, 0x05).I(Stride).B(0x03, 0x05).I(List).B(0x8B, 0x00, 0x85, 0xC0).Jump(0x84, "test").B(0x8B, 0xB0).I(0x178);
        c.Label("test");
        foreach (int one in new[] { Eye, HandBone })
        {
            c.B(0xA1).I(block + one).B(0x85, 0xF6).Jump(0x84, "none" + one);
            foreach (int o in SkeletonAt)
            {
                string next = "next" + one + "," + o;
                c.B(0x8B, 0x96).I(o).B(0x85, 0xD2).Jump(0x84, next).B(0x0F, 0xB6, 0x4A, 0x06, 0x8B, 0x12, 0x69, 0xC9).I(0xA0).B(0x03, 0xCA);      // edx to ecx: its bones
                c.B(0x3B, 0xC2).Jump(0x82, next).B(0x3B, 0xC1).Jump(0x82, "good" + one); c.Label(next);
            }
            c.Label("none" + one); c.B(0xC7, 0x05).I(block + one).I(0); c.Label("good" + one);
        }
        c.B(0xA1).I(block + BodySkeleton).B(0x85, 0xF6).Jump(0x84, "nobody");
        foreach (int o in SkeletonAt) c.B(0x3B, 0x86).I(o).Jump(0x84, "body");
        c.Label("nobody"); c.B(0xC7, 0x05).I(block + BodySkeleton).I(0); c.Label("body");
        c.B(0x61, 0xC3);
        return c.Finish(DrawStartCode - CheckCode);
    }

    /// <summary>Notes which place in the player's skeleton a name belongs to. esi = bone, edi = number of the name, [ebp+8] = skeleton.</summary>
    static byte[] NamePart(int block, int at)
    {
        var c = new QuickLoad.Code(at);
        c.B(0x50, 0x51, 0x52, 0x8B, 0x45, 0x08, 0x3B, 0x05).I(block + BodySkeleton).Jump(0x85, "out");
        c.B(0x8B, 0xCE, 0x2B, 0x08, 0x8B, 0xC1, 0x33, 0xD2, 0xB9).I(0xA0).B(0xF7, 0xF1, 0x83, 0xF8, MaxBones - 1).Jump(0x87, "out");
        c.B(0x8B, 0xD7, 0x88, 0x90).I(block + Names);
        c.B(0x83, 0xFF, HandName).Jump(0x85, "out").B(0x89, 0x35).I(block + HandBone).B(0x81, 0xBE).I(0x98).I(BoneCallback).Jump(0x85, "out").B(0xC7, 0x86).I(0x98).I(block + HandCode);
        c.Label("out"); c.B(0x5A, 0x59, 0x58, 0xC3);
        return c.Finish(EyeTable - NameCode);
    }

    /// <summary>Gives the head our own callback and, in fly mode, the player his pose. Every bone of an animation (ebx) has the number of its name.</summary>
    static byte[] FindHeadPart(int block, int at)
    {
        var c = new QuickLoad.Code(at);
        c.B(0x60, 0x8B, 0x45, 0xFC, 0x8B, 0x80).I(0x84).B(0x85, 0xC0).Jump(0x84, "out");         // eax = bones of the animation
        c.B(0x3B, 0x18).Jump(0x8D, "out");
        c.B(0x8B, 0x40, 0x08, 0x6B, 0xD3, 0x1C, 0x8B, 0x7C, 0x10, 0x04).Call(block + NameCode);  // edi = number of the name
        c.B(0x3B, 0x3D).I(block + RootName).Jump(0x85, "head").B(0xBA).I(block + BodyCode).B(0x8B, 0x45, 0x08);    // everyone but the player may change in size
        for (int i = 0; i < SkeletonCount; i++) c.B(0x3B, 0x05).I(block + Skeletons + 4 * i).Jump(0x84, "own");
        c.B(0x81, 0xBE).I(0x98).I(BoneCallback).Jump(0x85, "pose").B(0x89, 0x96).I(0x98).Jump(0, "pose");
        c.Label("own");
        c.B(0x39, 0x96).I(0x98).Jump(0x85, "pose").B(0xC7, 0x86).I(0x98).I(BoneCallback).Jump(0, "pose");
        c.Label("head");
        c.B(0x83, 0xFF, HeadName).Jump(0x85, "pose");
        c.B(0x8B, 0x45, 0x08);
        for (int i = 0; i < SkeletonCount; i++) c.B(0x3B, 0x05).I(block + Skeletons + 4 * i).Jump(0x84, "eye");
        c.Jump(0, "other").Label("eye"); c.B(0x89, 0x35).I(block + Eye);
        c.Label("other");
        c.B(0x81, 0xBE).I(0x98).I(BoneCallback).Jump(0x85, "pose");
        c.B(0xC7, 0x86).I(0x98).I(block + ScaleHeadCode);
        c.Label("pose");
        c.B(0x8B, 0x45, 0x08, 0xBA).I(block + Poses).B(0x8B, 0x0D).I(block + Fly).B(0x0B, 0x0D).I(block + Grip).Jump(0x84, "others");     // eax = skeleton that is being animated
        for (int i = 0; i < SkeletonCount; i++) c.B(0x3B, 0x05).I(block + Skeletons + 4 * i).Jump(0x84, "player");
        c.Label("others");
        c.B(0xBA).I(block + Limbs).B(0xB9).I(LimpCount); c.Label("limp");
        c.B(0x3B, 0x04, 0x8D).I(block + Limp - 4).Jump(0x84, "player").B(0x49).Jump(0x85, "limp").Jump(0, "out");
        c.Label("player");
        c.B(0x83, 0xFF, PoseCount - 1).Jump(0x87, "out");
        c.B(0x81, 0xFA).I(block + Poses).Jump(0x85, "turn").B(0x3B, 0x3D).I(block + RootName).Jump(0x85, "turn");
        c.B(0xD9, 0x46, 0x38, 0xD8, 0x0D).I(block + HipShare).B(0xD8, 0x05).I(block + HipHeight).B(0xD9, 0x5E, 0x38);                 // height of the root
        c.Label("turn");
        c.Call(block + ShareCode).Jump(0x82, "out");
        c.B(0x8D, 0x5F, 0x04, 0xB9).I(3); c.Label("row");                         // three rows of three, the matrix has four in a row. The first value is the share of our pose.
        for (byte i = 0; i < 12; i += 4) c.B(0xD9, 0x43, i, 0xD8, 0x66, i, 0xD8, 0xC9, 0xD8, 0x46, i, 0xD9, 0x5E, i);
        c.B(0x83, 0xC3, 0x0C, 0x83, 0xC6, 0x10, 0x49).Jump(0x85, "row").B(0xDD, 0xD8);
        c.Label("out");
        c.B(0x61, 0x8B, 0xCE, 0xE9).I(BoneChanged - (at + c.Length + 4));
        return c.Finish(ScaleHeadCode - FindHeadCode);
    }

    /// <summary>edi: number of the bone's name, edx: table of the pose, esi: matrix of the bone. After it edi is the entry and st0 the share of our pose, or the carry flag is set: nothing to do.</summary>
    static byte[] SharePart(int block, int at)
    {
        var c = new QuickLoad.Code(at);
        c.B(0x81, 0xFA).I(block + Poses).Jump(0x85, "noted").B(0x89, 0x34, 0xBD).I(block + PoseBones); c.Label("noted");
        c.B(0x6B, 0xFF, PoseSize, 0x03, 0xFA, 0x81, 0x3F).I(unchecked((int)0xBF800000)).Jump(0x85, "usual");
        c.B(0xA1).I(Player).B(0x85, 0xC0).Jump(0x8E, "none").B(0x48, 0x0F, 0xAF, 0x05).I(Stride).B(0x03, 0x05).I(List).B(0x8B, 0x00, 0x66, 0x83, 0xB8).I(0x86).B(0x00).Jump(0x8D, "none").B(0xD9, 0xE8).Jump(0, "turns");
        c.Label("usual"); c.B(0x83, 0x3F, 0x00).Jump(0x84, "none").B(0xD9, 0x07);
        c.Label("turns"); c.B(0xF8, 0xC3);
        c.Label("none"); c.B(0xF9, 0xC3);
        return c.Finish(Size - ShareCode);
    }

    /// <summary>
    /// Runs after the game has worked out the position of the head bone (ebx) in the world, and enlarges that matrix. Hats and faces hang on it
    /// and grow along. The bone's own matrix is left alone, because the game blends one animation into the next with it.
    /// </summary>
    static byte[] ScaleHeadPart(int block, int at)
    {
        var c = new QuickLoad.Code(at);
        c.B(0x81, 0x3C, 0x24).I(AfterMatrix).Jump(0x85, "out");                 // the same callback also reports changes
        c.B(0x83, 0x3D).I(block + Hide).B(0).Jump(0x84, "size").B(0x3B, 0x1D).I(block + Eye).Jump(0x85, "size");
        c.B(0xD9, 0x05).I(block + Hidden).Jump(0, "scale");                     // or the player would look at his own head from inside
        c.Label("size");
        c.B(0x81, 0x3D).I(block + Head).I(0x3F800000).Jump(0x84, "out");
        c.B(0xD9, 0x05).I(block + Head);
        c.Label("scale");
        foreach (int o in new[] { 0x58, 0x5C, 0x60, 0x68, 0x6C, 0x70, 0x78, 0x7C, 0x80 }) c.B(0xD9, 0xC0, 0xD8, 0x8B).I(o).B(0xD9, 0x9B).I(o);
        c.B(0xDD, 0xD8);
        c.Label("out");
        c.B(0xE9).I(BoneCallback - (at + c.Length + 4));
        return c.Finish(Poses - ScaleHeadCode);
    }

    /// <summary>Remembers whom the player hits with his fist or a weapon in his hand.</summary>
    static byte[] PunchPart(int block, int at)
    {
        var c = new QuickLoad.Code(at);
        c.B(0xC7, 0x05).I(block + Punched).I(0);
        c.B(0x83, 0x3D).I(block + SuperPunch).B(0).Jump(0x84, "out");
        c.B(0x8B, 0x44, 0x24, 0x04, 0x3B, 0x05).I(Player).Jump(0x85, "out").B(0x89, 0x0D).I(block + Punched);
        c.Label("out");
        c.B(PunchBytes).B(0xE9).I(PunchAt + 9 - (at + c.Length + 4));
        return c.Finish(ThrowCode - PunchCode);
    }

    /// <summary>Notes that the character in ecx flies away from the player for the next moment: character, end, three floats for the speed.</summary>
    static byte[] ThrowPart(int block, int at)
    {
        var c = new QuickLoad.Code(at);
        c.B(0x60, 0x8B, 0xF1, 0xA1).I(Player).B(0x85, 0xC0).Jump(0x8E, "out").B(0x48, 0x0F, 0xAF, 0x05).I(Stride).B(0x03, 0x05).I(List).B(0x8B, 0x10);  // edx = player
        c.B(0xA1).I(block + ThrownNext).B(0x6B, 0xF8, ThrownSize, 0x81, 0xC7).I(block + Thrown);
        c.B(0x40, 0x83, 0xF8, ThrownCount).Jump(0x82, "next").B(0x33, 0xC0); c.Label("next"); c.B(0xA3).I(block + ThrownNext);
        c.B(0x89, 0x37, 0xA1).I(Clock).B(0x05).I(FlyTime).B(0x89, 0x47, 0x04);
        c.B(0xD9, 0x46, 0x10, 0xD8, 0x62, 0x10, 0xD9, 0x46, 0x14, 0xD8, 0x62, 0x14);                // x and y away from the player
        c.B(0xD9, 0xC1, 0xD8, 0xC8, 0xD9, 0xC1, 0xD8, 0xC8, 0xDE, 0xC1, 0xD9, 0xE8, 0xDE, 0xC1, 0xD9, 0xFA);     // length, never 0
        c.B(0xD8, 0x3D).I(block + PunchSpeed).B(0xDC, 0xC9, 0xDE, 0xCA, 0xD9, 0x5F, 0x0C, 0xD9, 0x5F, 0x08);
        c.B(0xA1).I(block + PunchLift).B(0x89, 0x47, 0x10, 0x83, 0x67, 0x14, 0x00);
        c.Label("out");
        c.B(0x61, 0xC3);
        return c.Finish(MoveCode - ThrowCode);
    }
    const int FlyTime = 260;                                                    // milliseconds

    /// <summary>While the player swims, standing, walking and jumping turn into swimming.</summary>
    static byte[] MovePart(int block, int at)
    {
        var c = new QuickLoad.Code(at);
        c.B(0x8B, 0x41, 0x04, 0x3B, 0x05).I(Player).Jump(0x85, "out");
        c.B(0x0F, 0xB7, 0x44, 0x24, 0x04, 0x48, 0x83, 0xF8, LastWalk - 1).Jump(0x87, "out");
        // high up nobody stands, walks or lands, even if the game thinks so when the flight goes from down to level
        c.B(0x83, 0x3D).I(block + Fly).B(Airborne).Jump(0x85, "ground");
        // Jumping only exists for the posture off the ground, with the other one the game crashes. It changes the posture itself, or it would not notice the landing.
        c.B(0x80, 0x79, Posture, 0).Jump(0x85, "high").B(0xC7, 0x44, 0x24, 0x04).I(Stand).Jump(0, "out"); c.Label("high");
        c.B(0xC7, 0x44, 0x24, 0x04).I(Jumping).Jump(0, "out"); c.Label("ground");
        c.B(0x83, 0x3D).I(block + Zombie).B(0).Jump(0x84, "alive").B(0x66, 0xC7, 0x81).I(Held).B(0, 0); c.Label("alive");      // the zombie's walk exists for empty hands only
        c.B(0x83, 0x3D).I(block + Swim).B(0).Jump(0x84, "out");
        c.B(0xA1).I(block + Swim).B(0x89, 0x44, 0x24, 0x04, 0x66, 0xC7, 0x81).I(Held).B(0, 0, 0xC6, 0x41, Posture, 0);
        c.Label("out");
        c.B(MoveBytes).B(0xE9).I(MoveAt + 5 - (at + c.Length + 4));
        return c.Finish(BodyCode - MoveCode);
    }

    /// <summary>Like ScaleHeadPart, but for the bone that carries all others: its distance from the ground changes along, so that the feet stay there.</summary>
    static byte[] BodyPart(int block, int at)
    {
        var c = new QuickLoad.Code(at);
        c.B(0x81, 0x3C, 0x24).I(AfterMatrix).Jump(0x85, "out");
        c.B(0x81, 0x3D).I(block + Others).I(0x3F800000).Jump(0x84, "out");
        c.B(0x8B, 0x4B, 0x40, 0x85, 0xC9).Jump(0x84, "out").B(0xD9, 0x05).I(block + Others);
        foreach (int o in new[] { 0x58, 0x5C, 0x60, 0x68, 0x6C, 0x70, 0x78, 0x7C, 0x80 }) c.B(0xD9, 0xC0, 0xD8, 0x8B).I(o).B(0xD9, 0x9B).I(o);
        foreach (int o in new[] { 0x88, 0x8C, 0x90 }) c.B(0xD9, 0x83).I(o).B(0xD8, 0xA1).I(o).B(0xD8, 0xC9, 0xD8, 0x81).I(o).B(0xD9, 0x9B).I(o);
        c.B(0xDD, 0xD8);
        c.Label("out");
        c.B(0xE9).I(BoneCallback - (at + c.Length + 4));
        return c.Finish(ExtraCode - BodyCode);
    }

    /// <summary>Once per frame, esi = player: the player's skeletons, zombie, swimming, characters that fly away.</summary>
    static byte[] ExtraPart(int block, int at)
    {
        var c = new QuickLoad.Code(at);
        c.B(0x56, 0x8B, 0x86).I(0x178).B(0x85, 0xC0).Jump(0x84, "out");         // eax = model
        for (int i = 0; i < SkeletonCount; i++)
        {
            c.B(0x8B, 0x88).I(SkeletonAt[i]).B(0x85, 0xC9).Jump(0x85, "has" + i).B(0x49); c.Label("has" + i);
            c.B(0x89, 0x0D).I(block + Skeletons + 4 * i);
        }
        c.B(0x8B, 0x0D).I(Clock).B(0x8B, 0xD1, 0x2B, 0x15).I(block + LastClock).B(0x89, 0x0D).I(block + LastClock);     // edx = time since the last frame
        c.B(0x83, 0x3D).I(block + Zombie).B(0).Jump(0x84, "human");
        c.B(0x66, 0x83, 0xBE).I(Mood).B(0).Jump(0x85, "moody").B(0x66, 0xC7, 0x86).I(Mood).B(ZombieMood, 0); c.Label("moody");
        c.B(0x81, 0xFA).I(200).Jump(0x87, "human");
        c.B(0x0F, 0xB7, 0x4E, Move, 0x83, 0xE9, 0x1B, 0x83, 0xF9, 0x01).Jump(0x86, "attack").B(0x83, 0xE9, 0x1C, 0x83, 0xF9, 0x03).Jump(0x87, "human");
        c.Label("attack");                                                      // an attack started a bit later than it did: it plays more slowly
        c.B(0x6B, 0xD2, 0x03, 0xC1, 0xEA, 0x03, 0x01, 0x50, 0x50);
        c.Label("human");
        // swimming
        c.B(0x0F, 0xB7, 0x46, Move, 0x8B, 0x0D).I(block + Swim).B(0x85, 0xC9).Jump(0x85, "swims");
        // out of the water: the weapon comes back at once, whatever the player does by then (a jump, a flight, walking ashore), but not after another game was loaded
        c.B(0x83, 0x3D).I(block + HeldBefore).B(0).Jump(0x84, "kept").B(0x81, 0xFA).I(200).Jump(0x87, "forget").B(0x66, 0x83, 0xBE).I(Held).B(0).Jump(0x85, "forget");
        c.B(0x8B, 0x0D).I(block + HeldBefore).B(0x66, 0x89, 0x8E).I(Held); c.Label("forget"); c.B(0x83, 0x25).I(block + HeldBefore).B(0); c.Label("kept");
        c.B(0x83, 0xE8, SwimIdle, 0x83, 0xF8, SwimAhead - SwimIdle).Jump(0x87, "dry").B(0xB9).I(Stand).Jump(0, "move");
        c.Label("swims");
        c.B(0x0F, 0xB7, 0x96).I(Held).B(0x85, 0xD2).Jump(0x84, "empty").B(0x89, 0x15).I(block + HeldBefore); c.Label("empty");      // swimming exists for empty hands and for standing only, but without ground the game thinks of a jump
        c.B(0x66, 0xC7, 0x86).I(Held).B(0, 0, 0xC6, 0x46, Posture, 0);
        c.B(0x3B, 0xC1).Jump(0x84, "dry").B(0x8D, 0x50, 0xFF, 0x83, 0xFA, LastWalk - 1).Jump(0x86, "move");
        c.B(0x83, 0xE8, SwimIdle, 0x83, 0xF8, SwimAhead - SwimIdle).Jump(0x87, "dry");
        c.Label("move");
        c.B(0x6A, 0x01, 0x6A, 0x00, 0x51, 0x8B, 0xCE).Call(MoveAt);
        c.Label("dry");
        // hurled away by a super punch or a hard landing
        c.B(0xBB).I(block + Thrown);
        c.Label("thrown");
        c.B(0x8B, 0x33, 0x85, 0xF6).Jump(0x84, "nobody");
        c.B(0xA1).I(Clock).B(0x3B, 0x43, 0x04).Jump(0x86, "flies").B(0x83, 0x23, 0x00).Jump(0, "nobody");
        c.Label("flies");
        c.B(0x83, 0x7B, 0x14, 0x00).Jump(0x84, "lives").B(0x83, 0x63, 0x14, 0x00, 0x6A, 0x00, 0x8B, 0xCE).Call(DamageAt); c.Label("lives");
        Body(c, "nobody");
        c.B(0xFF, 0x73, 0x10, 0xFF, 0x73, 0x0C, 0xFF, 0x73, 0x08, 0x8B, 0xCF).Call(SetSpeed);
        c.B(0x66, 0x83, 0x7E, 0x78, 0x00).Jump(0x8F, "nobody").B(0x8B, 0x87).I(0x10C).B(0x85, 0xC0).Jump(0x84, "nobody");       // the dead turn over backwards: eax = body of ODE, speed of the rotation at 0xF8
        c.B(0xD9, 0x43, 0x0C, 0xD9, 0xE0, 0xD8, 0x0D).I(block + Spin).B(0xD9, 0x98).I(0xF8).B(0xD9, 0x43, 0x08, 0xD8, 0x0D).I(block + Spin).B(0xD9, 0x98).I(0xFC);
        c.Label("nobody");
        c.B(0x83, 0xC3, ThrownSize, 0x81, 0xFB).I(block + Thrown + ThrownCount * ThrownSize).Jump(0x82, "thrown");
        c.Label("out");
        c.B(0x5E, 0xC3);
        return c.Finish(DamageCode - ExtraCode);
    }
    public static readonly int[] SkeletonAt = { 0xA0, 0xF0, 0xF4, 0x120 };

    /// <summary>Frozen characters: nobody but the player is moved on.</summary>
    static byte[] UpdatePart(int block, int at)
    {
        var c = new QuickLoad.Code(at);
        c.B(0x83, 0x3D).I(block + Freeze).B(0).Jump(0x84, "out");
        c.B(0x8B, 0x41, 0x04, 0x3B, 0x05).I(Player).Jump(0x84, "out");
        c.B(0xC2, 0x04, 0x00);
        c.Label("out");
        c.B(UpdateBytes).B(0xE9).I(UpdateAt + 9 - (at + c.Length + 4));
        return c.Finish(FindHeadCode - UpdateCode);
    }
}
