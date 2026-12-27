# Misforged

**Pour it. Hammer it. Fight with it.** Any sword you can forge is a sword you can fight with.

First-person, bare-hands sword fighting for PICO, made in Unity. See [PLAN.md](PLAN.md) for the full design.

## Play it on a Meta Quest 3

Download `Misforged-Quest3.apk` from [Releases](https://github.com/johnathanyu888/misforged/releases). How to install it, every hand sign and what to test: [docs/CONTROLS.md](docs/CONTROLS.md).

To build it, close Unity and run `powershell -File Tools/unity.ps1 QuestBuilder.Apk`. The PICO version is `WorldBuilder.Apk`.

## Play it in the PICO Emulator

1. Close Unity: the PC needs the memory.
2. `pico-cli emulator start --avd Misforged --location $HOME\.pico`
3. `& "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe" install -r Builds\Misforged.apk`, then open Misforged.
4. `pico-cli emulator input mode eye_hand` (hands, never a controller), and `adb shell setprop persist.emulator.vsync_adjust.enable false`, or the emulator drops to 1 frame a second when its window is left alone
5. Real hands: open the emulator's settings, Experimental, and turn on Hand Tracking. It uses this PC's webcam. Keep your hands 20 to 60 cm from it. The gloves follow your hands and the button bar goes away.

**No webcam?** The mouse still works, and the bar comes back whenever no hand is seen:

| Do this | How |
|---|---|
| Pick up, put down | Click it, or Space |
| Slash | Hold the left button and drag |
| Pour, hammer, dip, join | Point and hold, or click |
| Turn, look, walk | Buttons on the bar, or the emulator's own view controls |
| Face an enemy | The view turns to the nearest one by itself |
| Everything else | Buttons on the bar at the bottom. Each shows its key |

### Play with a laptop's webcam (paused)

Real hands were too shaky this way. Testing moved to the Quest 3 on Dec 27, 2026.

The laptop finds your hands and head and sends only their positions to the PC. The video never leaves the laptop.

1. On the PC, with the game open: `node Tools\webcam\relay.mjs`
2. On the laptop, on the same Wi-Fi or Tailscale, open the address it prints. A page downloads.
3. Open that file in Chrome or Edge, press Start and allow the webcam. Look at the screen and press Center.

| To do this | Do this |
|---|---|
| Run | Jog on the spot, or pump your free hand in a fist |
| Turn | Look to one side until the view has turned enough, then look back |
| Look down or up | Tilt your head, and the view tilts with it |
| Back away | Turn around and run |

The page loads MediaPipe (Apache 2.0) from the internet the first time. The room view needs a headset.

## Setup

- Unity 6000.3.25f1 with Android Build Support, SDK, NDK and OpenJDK
- PICO CLI (`@picoxr/pico-cli`) and PICO Emulator 6.3
- Git LFS: run `git lfs install` before cloning
