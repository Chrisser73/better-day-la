# How the launcher works

All addresses belong to `BadDayLA.exe` 1.1.0 (US), image base `0x400000`.

## Files

| File | Content |
|---|---|
| `Ui.cs` | launcher window, game session |
| `Core.cs` | settings, saving and restoring files, starting and adapting the game |
| `Pads.cs` | controllers through SDL3, layouts (`*-conf.ini`), button icons |
| `Switch2Usb.cs` | Switch 2 Pro over USB, without SDL3 |
| `Mapping.cs` | button layout window, also built as `BetterDayLA-Input.exe` |
| `Bridge.cs` | DirectInput device that is rebuilt inside the game |
| `QuickLoad.cs` | quick load and Continue, quick save on the controller |
| `Mods.cs` | cheats that the game does not have |
| `Flight.cs` | hero mode: speed and poses, limp arms and legs of people who are hurled away |
| `Swimming.cs` | swimming: when it begins and ends, speed |
| `Pictures.cs` | logo in the main menu, skin of the zombie |
| `Faces.cs` | faces next to the health for the skeleton and the zombie |
| `Aim.cs` | aim assist, watching the mouse |
| `Menus.cs` | HD menus and texts from `int8x6-hd` |
| `Eyes.cs` | first person view: arms, hidden bones |
| `Strikes.cs` | first person view: recorded hand movements of the game's own attacks |
| `Ingame.cs` | panel with cheats and options, photo mode |
| `Extras.cs` | Play As, Open Hotel |
| `Bones.cs` | builds the skeleton from the player's own model files |
| `Tools.cs` | setup check, backups of saved games |
| `MenuPad.cs` | controller in menus |
| `Hints.cs` | button icons in the font, hint texts |
| `SelfTest.cs`, `tests/BridgeTest.cs` | tests |

## Session

1. The originals of all files that change (`dgVoodoo.conf`, FOV fix INI, `CONFIG.DAT`, font, hint texts, logo of the main menu, with Play As and Open Hotel also models, `unit.res` and `lv7_hotel.pla`) go to `launcher_backup`. `aktiv.txt` marks the running session.
2. The launcher writes its settings to these files.
3. The game starts suspended, is adapted in memory and then runs.
4. After the game ends, all files are restored. After a crash the next start of the launcher does that.

Settings are in `launcher.ini` in the game folder.

## Picture

- The game only accepts 1024x768 (`0x58C76A` width, `0x58C777` height). The height stays 768 inside the game and only the width grows (16:10 = 1228), otherwise menus would be tiny. dgVoodoo renders at the chosen resolution.
- Area of the 3D scene: `0x754574`, `0x7545A8`, `0x754588`, `0x7545A0`.
- 2D routine `0x55CC60`: texture edges move inwards by 0.85 pixels, otherwise the filter shows thin lines around signs.
- Windowed mode: the jump at `0x58C95C` is removed, which turns on the game's own window mode.
- High DPI (on by default): the game is started with the environment variable `__COMPAT_LAYER=HIGHDPIAWARE`. Without it Windows enlarges a smaller picture when the display scaling is above 100 %, which looks blurry. Nothing is written to the registry. Turning it off has no effect if the same option is set in the Windows properties of `BadDayLA.exe`.
- Lock Mouse uses `ClipCursor`. Without it the exclusive mouse mode is off (`0x540DD9`, `0x542FD8`).
- Hide Cheat Text: the jump at `0x4E253A` is always taken. Cheat flags are at `0x79E758`.

## Controllers

- SDL3 reads the controller about every 5 ms while the game is in the foreground. It is unpacked to `%TEMP%\BetterDayLA-Launcher`.
- The search for controllers (`0x540F0C`) is replaced. The game gets a rebuilt DirectInput device and polls it with its own code.
- The game's controller mode of the Xbox version is switched on (`0x7C7AC4` = 1).
- Action table at `[0x793B50]`: 29 actions of 48 bytes, `+0x22` controller button, `+0x28` extra key in controller mode, `+0x2C` key.
- The game knows 18 controller buttons. Our code at `0x544090` answers for the numbers from `0x41` on: Guide, touchpad, Share/Mute/Capture, C and the back buttons.
- Sticks go to the game as -32768 to 32767. The camera (`0x423930`) divides by the limit of each side, so 0 as a limit freezes the game.
- A game saved with a controller also stores the controller mode. Loaded with keyboard and mouse it froze the game, so our code sets the mode again in every frame.
- Mouse Speed replaces the constant `0x70C0E4` (0.3) at `0x4222CB`.
- Changed keys are written to the scan code in the action table (`+0x2C`), mouse buttons to `+0x23`. The launcher keeps them in `keyboard-conf.ini`. The hints in the game still name the original keys.
- Look Speed replaces the constant `0x70C1D0` at `0x4239F9` and `0x4235CB`.
- The menus of the PC version only know keyboard and mouse. While one is open (`0x5511AB`), the controller presses keys.
- Switch 2 Pro: start commands go through WinUSB (interface 1), buttons come from HID (interface 0). Nothing is written to the memory of the controller.
- Xbox Elite: SDL's HID driver rejects Xbox controllers on Windows and XInput has no back buttons.

## Quick save and quick load

- Quick save is part of the game (action 27, `0x416B10`), but only in keyboard mode. The call at `0x423036` adds it to controller mode.
- Quick load is new. The call at `0x4E49F7` in the main loop runs our code, which finds the newest saved game and loads it with `0x416AC0`, the routine of "Load Game".
- Continue sets the same request as soon as the game draws. It stays until the main menu is ready. The intro videos are skipped then.
- Backups go to `SaveBackups`. Before a backup is restored, the current saved games are backed up too.

## Cutscenes

The game skips cutscenes and videos with Escape on its own (`0x434AB4`, cutscene object at `0x7B05A0`). The button for it does the same.

## Cheats and panel

`Mods.cs` puts one block of code into the memory of the game. The launcher switches the cheats on and off through values in it.

| Address | Used for |
|---|---|
| `0x4E4A36` | once per frame: high jumps, speed while flying |
| `0x507DF0` | new health of a character: one hit kills (enemies only), super punch |
| `0x502160`, `0x51E240` | the game's own questions: is a character infected, on which side is a kind of character (2 = hostile)? |
| `0x5052A0` | a punch hits: super punch |
| `0x500D00` | next movement of a character: walk of the zombie, swimming |
| `0x4F9890` | movement of a character: Freeze All |
| `0x567D8A` | bones after an animation: big heads, giants, tiny people, poses of hero mode |
| `0x52DBE0` | camera of the frame: photo mode, first person |
| `0x572660`, `0x572686` | start and end of drawing a character in a level: first person |
| `0x58B508`, `0x58B557`, `0x58B579` | the same in the menu |
| `0x52DE21` | the scene is drawn: the real bones are back in place |
| `0x59FDC3` | shadows are drawn: with the real bones, so the shadow has a head in first person |
| `0x78B2F4` | how far the camera can look down: 80 instead of 50 degrees in first person |
| `0x50E840` | the game forbids the nail clippers in the air: allowed while flying |
| `0x793D54` | 1 while looking through a telescopic sight: Zoom Speed |
| `0x7A8021`, `0x7A979F` | name of the level (`menu` in the main menu), a page on top of the main menu |
| `0x7AFEC4` | the game's own switch for Aim Assist |
| `0x5D32E3` | draws the crosshair: our rectangles instead of the picture |
| `0x5A7210` | line through the physics of the level: is there a wall between player and enemy? |

- Hurled away: the game has no ragdoll with joints. Our code gives the body a speed and a spin through the physics engine (ODE), and arms and legs get a flailing pose for 1.5 seconds.
- First person: the camera moves to the head within 0.45 seconds and back for cutscenes. Right before the player is drawn, our code copies his bones. In the copy the neck and the head are gone and the arms hang on the camera, the game itself keeps the real ones. A head position that is not a number, or too far away, is ignored: OpenAL never finishes its calculation with such a place and the game hangs. Looking down, the camera also steps back a little, otherwise the legs would be out of view. Things for one hand are held by these arms. For things the game holds with both hands, and for punches, the arms of the game are used, turned and shifted along with the view.
- Enemies are the characters the game rewards for: infected (`+0x302` between `+0x304` and `+0x306`) or of a hostile kind, some animals included. One hit kills, aim assist and the shockwave share this rule. `+0x5E` is a state of movement and says nothing about it.
- Aim assist: within 7.5 degrees of an enemy in sight the sticks turn more slowly and the view is drawn to the body, by writing the heading of the player (`+0x20`, degrees) and the tilt of the camera control (`+0x3C`). The game's own aim assist only bends the shots.
- Hero mode: in the air the player is kept in the movement of a jump. When a cutscene begins, the flight ends and the player goes down at once.
- Superhero landing: a quick drop that ends on the ground. The hips go down to a fixed height above the ground and the pose blends to one knee.
- Moon Gravity changes the gravity of the physics engine.
- Swimming and the zombie use animations in `ant.am2` that the game never plays. They only exist for empty hands and for standing, so our code tells the game both.
- The water areas are in a list at `0x7AA498`.

The panel is a window of the launcher above the game. It never takes the focus, and the game is paused while it is open.

## Play As and Open Hotel

- Play As changes the name of the model in the player's entry of `unit.res`. The length stays the same, so all positions in the file remain valid. The animations stay those of Anthony.
- The skeleton is a model of its own, built at the start from `anthony.AM1` and `anthony_h.AM1`. Only the cap stays. `docs/artwork/Skeleton.cs` paints its textures.
- Open Hotel moves the point `hotel_out` in `lv7_hotel.pla`, where the mission script puts the player, into the hotel and removes four level borders.

## HD menus

The game takes all places in its menu pictures from their size in pixels. The larger pictures are therefore in a folder of their own, `int8x6-hd`. For one session the launcher puts them in place of the originals, and code at `0x59645D` tells the game half their size. Only pictures that are exactly twice as large as the original are used.

The game draws its mouse pointer in menus while `0x793932` is 0 and sets it to 1 when keys are used. With a controller the launcher keeps it at 1. Moving the mouse brings the pointer back until the mouse has rested for two seconds.

## Main menu

The logo is replaced in a copy of the player's own `int8x6/gamemenu.dds` when the game starts. The original comes back after the game. A click on the line below it opens the browser.

## Tests

- `BetterDayLA-Launcher.exe --selftest <folder>` checks changing and restoring files on copies. `--render <folder>` draws the windows as PNG. Both need copies of `script/scenario/level1*` and `level8*`, `Resource/t_interf*.txr`, `int8x6/font_small.dds` and `font/font_small.fin` in that folder, `--selftest` also the originals in `<folder>/orig`.
- `tests/BridgeTest.cs` calls the game's own controller routines without starting the game:

      csc -unsafe -platform:x86 -baseaddress:0x20000000 tests\BridgeTest.cs Bridge.cs QuickLoad.cs Pads.cs Switch2Usb.cs Mods.cs Menus.cs Eyes.cs Strikes.cs Aim.cs Flight.cs -r:System.Drawing.dll -r:System.Windows.Forms.dll
      BridgeTest.exe <path to BadDayLA.exe>
