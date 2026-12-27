"""Compiles BetterDayLA-Launcher.exe with the C# compiler that ships with Windows. Usage: python build.py"""
import glob, os, struct, subprocess, sys
HERE = os.path.dirname(os.path.abspath(__file__))
os.chdir(HERE)


def icon():
    """The game's face of Anthony as a 128 px icon."""
    sys.path.insert(0, os.path.dirname(os.path.dirname(HERE)))
    import upscale as U                     # only needed when launcher.ico is missing
    tmp = os.path.join(HERE, "_tmp"); os.makedirs(tmp, exist_ok=True)
    U.run_tool([U.TEXCONV, "-nologo", "-y", "-m", "1", "-ft", "dds", "-f", "R8G8B8A8_UNORM", "--ignore-srgb", "-o", tmp, "--", "assets/faces.png"])
    w, h, px = U.read_raw(os.path.join(tmp, "faces.dds"))
    n, x0, y0 = 128, 128, 128
    U.write_png(os.path.join(tmp, "i.png"), n, n, b"".join(px[((y0 + y) * w + x0) * 4:((y0 + y) * w + x0 + n) * 4] for y in range(n)))
    d = open(os.path.join(tmp, "i.png"), "rb").read()
    open("launcher.ico", "wb").write(struct.pack("<3H4B2H2I", 0, 1, 1, n, n, 0, 0, 1, 32, len(d), 22) + d)
    for f in os.listdir(tmp):
        os.remove(os.path.join(tmp, f))
    os.rmdir(tmp)


if not os.path.exists("launcher.ico"):
    icon()
csc = os.path.join(os.environ["WINDIR"], "Microsoft.NET", "Framework64", "v4.0.30319", "csc.exe")
res = [f"/resource:{f},{os.path.basename(f)}" for f in glob.glob("assets/*")]
sdl = ["/resource:lib/SDL3.dll,SDL3.dll", "/resource:lib/SDL3-LICENSE.txt,SDL3-LICENSE.txt"]


def compile_(out, files, extra):
    r = subprocess.run([csc, "/nologo", "/target:winexe", "/platform:x86", "/optimize+", "/codepage:65001", "/win32icon:launcher.ico",
                        "/out:" + out, "/r:System.Windows.Forms.dll", "/r:System.Drawing.dll"] + sdl + extra + files,
                       capture_output=True, text=True, errors="replace")
    print(out, r.stdout or "built", r.stderr)
    return r.returncode


sys.exit(compile_("BetterDayLA-Launcher.exe", ["Core.cs", "Bridge.cs", "QuickLoad.cs", "Mods.cs", "MenuPad.cs", "Ingame.cs", "Extras.cs", "Flight.cs", "Swimming.cs", "Pictures.cs", "Faces.cs", "Menus.cs", "Eyes.cs", "Strikes.cs", "Aim.cs", "Bones.cs", "Tools.cs", "Hints.cs", "Pads.cs", "Switch2Usb.cs", "Mapping.cs", "Ui.cs", "SelfTest.cs"], res)
         or compile_("BetterDayLA-Input.exe", ["Pads.cs", "Switch2Usb.cs", "Mapping.cs"], ["/define:INPUT_TOOL"]))
