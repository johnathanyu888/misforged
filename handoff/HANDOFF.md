# Misforged: handoff

Written Dec 26, 2026. Start here, then read [PLAN.md](../PLAN.md) (the game), [docs/ART.md](../docs/ART.md) (the look) and [docs/HACKATHON.md](../docs/HACKATHON.md) (the rules).

## Paste this into the new session

> We're building Misforged, a bare-hands VR sword-forging and fighting game in Unity for the PICO Space Program. The project is C:\SpaceProgram\projects\misforged. Read handoff/HANDOFF.md first, then PLAN.md and docs/ART.md. Load the `router` skill before any game-development task. The world and models are done enough to start the real game. Start with "First things to build" in the handoff, and show me each part working before moving on.

## The game in one breath
Pour glowing metal, shape it into a sword of any shape with your bare hands, and fight a medieval army with it. Cast elements with one-hand signs, stack them in the air to find new spells, and bat them at enemies with the sword. Eight rounds, then endless. Each win lights up part of a dark world. No controllers. Unity track.

**Deadline: Feb 1, 2027, 3:00 pm EST.**
**Apply for the loaner headset on Dec 29. The last day is Dec 30:** https://xrbootcamp.typeform.com/to/fUzpTv6K (draft answers are in PLAN.md, section 1).

## Where things stand

| Part | State |
|---|---|
| World: courtyard, forge, enemy street, valley, city, sky | Done, and the user likes it. **Don't restyle it.** 298,727 triangles, 36 draw calls |
| Knight | Approved by the user ("the knight is fine") |
| Haunted armor, bandit, wizard | Rebuilt Dec 26 after feedback. **Waiting for the user's opinion** |
| Goblin, skeleton | In the new style. No complaints so far |
| Dragon | Works, but still has the older look. Restyle it to match |
| Player gauntlets | Model done, with a joint in every finger. Not connected to hand tracking or placed in the scene |
| Ores, bars, woods, crystals, guards, pickaxe, hammer, knife, starter sword | Models done. Nothing can be picked up or used yet |
| Cutting cloth on a near miss | Works and tested (`Garment.cs`, `Scrap.cs`). Not connected to a player's sword yet |
| Player hitboxes | Work and tested (`PlayerBody.cs`). Already on the scene's XR Origin |
| World waking up | One number per area on `World.cs`. Nothing changes it yet |
| Enemy movement, AI, animation | Not started. `Assets/Editor/Stance.cs` has a ready pose for each enemy to begin from |
| Cutting limbs, forging, magic, rounds, sound, menus, tutorial | Not started |
| Running on a headset or in the emulator | **Never tried.** Frame rate is unknown |
| Git | Branch `setup/unity-project`. **Nothing is committed since the first commit.** Ask the user before committing or pushing |

Pictures of everything are in this folder: `enemies.jpg`, `heads.jpg`, `materials_and_tools.jpg`, `courtyard.jpg`, `gauntlets.jpg`.

## What the user wants it to look like

This took many rounds to learn. Please don't make them say it again.

### The world: realistic and beautiful
- "I want it to be so beautiful, you wouldn't think it's game art." Beauty comes from nature, terrain, light and **small details on every surface**: grass, trees, stone, dirt, water, buildings.
- Mystical and highly fantasy, but also warm, with wind and life in it. Luminous twilight, never flat black or grey.
- One connected real place. Not a floating arena or islands.
- **Medieval.** Not tribal, and not biblical or church-like.
- Enemies need a believable place to come from: the Lower Ward, a forge street past the iron gate. Not a "camp".
- Keep the walkable part small, because the player jogs in place.
- Real scanned CC0 textures. No jagged edges.

### Models: game-like to a degree, inspired by Until You Fall
On Dec 26 the user changed direction: **characters, weapons, tools and ores should not be hyper-realistic.** The map stays as it is.
- Take from Until You Fall: bold clean shapes, layered plates with raised engraved edges, two or three strong colors each, and magic glowing through gaps in armor.
- **Don't copy it.** Don't take its heavy red and green world colors either.
- Reference picture, chosen by the user: `reference/until-you-fall-rune-knight-by-bjorn-kleve.jpg`, the Rune Knight by Bjorn Kleve. It's someone else's work, so it stays out of git and out of the game.
- Our own mark is three claw cuts. Violet is for magic only.

### Dress follows the role
- **Only knights and haunted armor wear plate.**
- **Bandits wear no armor.** Stolen linen and wool, a hood, a scarf over the face, a wooden club.
- **Wizards wear no armor.** A hood and robes, a body of ice, a staff.

### What they rejected, and why

| They said | The cause | Do this instead |
|---|---|---|
| "Helmets are too long" | Egg-shaped, twice as tall as wide | About 1.3 to 1.5 times as tall as wide |
| "Your knights are built comical" | Balloon shoulders, puffed chest, ball head, flared skirt, short legs, gold toes, spotless steel | Plates hug the body in thin steps, long legs, small head, narrow waist, split skirt, worn steel |
| "Angry face", "super cartoony" (haunted armor) | Slanted glowing eyes, teeth-like vents, bull horns, spikes, bright orange trim | One level sight, plain old helmet, little glow, dark aged metal |
| "Fighting stances look like shit" | Stiff body, arms out, every weapon held straight up | Bent knees, twisted and leaning body, a different pose for each character |
| "He's holding his axe backwards" | The blade faced the holder | The sharp side faces away from the holder |
| "The tree looks like origami", "the leaves look like paper" | Big folded flat sheets | Many small round blossom clusters on a scanned trunk |
| "The stone knight looks like a pimp" | Bad pose and shape | It's now a carving of the game's knight |
| Ore rocks look bad | Round, smooth stone | Angular broken rock, jagged metal sticking out, natural |
| "Why do we need a gauntlet?", then "bring it back" | It was only decoration | Gauntlets are the player's own hands |

### Always
- Everything optimized. Never raise a limit in `docs/ART.md` without asking.
- **Look at every model in the game, from the front and the side and up close, before showing it.** Ask: would this look silly to someone who's never seen it?
- Show labelled pictures often. The user follows from another device, so send them as files.
- The user likes work to continue without stopping to ask, and short plain answers.

### References
- **Until You Fall:** models, weapons, magic glowing through armor. Not its world.
- **Throne and Liberty:** huge layered views, light through mist, green growth over ruins.
- **Blade & Sorcery:** believable stone, wood and iron up close, and how sword fighting feels.

## First things to build
PLAN.md section 6 lists the risky parts, with a pass mark for each. Try those before building around them.

1. **Get it running** in the PICO emulator, with both hands tracked. Finish `/pico-unity-init` (see below). Take a clip for the loaner application by Dec 29.
2. **Hands:** put the gauntlets on the tracked hands. Match each Unity XR Hands joint to its bone, and mirror the left one.
3. **One sword and one dummy:** the sword follows the hand with believable weight, and cuts an arm off. Connect the same swing to `Garment.Sweep` and `EndSweep`. The plan says to fix this before anything else if it isn't fun.
4. **Forging:** pour, push metal with fingers, trace the outline into a sword.
5. **One enemy that walks, attacks and dies.** Its blade calls `PlayerBody.Hit`. Then add the other kinds.
6. **Magic:** four signs, the pot, launching with the sword.
7. **Rounds, the world waking up, sound, tutorial, video.**

Also waiting: restyle the dragon, place the pickaxe and ore rocks, and mouse mode for judges without a webcam (required).

## How to use what's there

**Player hitboxes.** There's no visible body. `PlayerBody` works out a head, chest and belly from the headset alone, so leaning, ducking and stepping aside really dodge. It checks the whole path between two frames, so fast swings and slow frames can't pass through.
```csharp
// every frame an enemy's attack is active: where its blade was, and where it is now
if (player.Hit(lastHilt, lastTip, hilt, tip, .01f, out var part, out var point)) { /* Head, Chest or Belly */ }
// a spell or arrow: the same point for hilt and tip, and its size as the radius
```
- Hit each player once per swing. That's up to the caller.
- Call `player.Moved()` after a teleport or respawn.
- Hands, arms and legs can't be hit, on purpose.
- Blocking with the sword isn't there yet. Check the sword first, then the body.
- Turn on Gizmos in the editor to see the shapes.

**Cutting clothes.** Use the prefabs in `Assets/Art/Enemies`. Call `garment.Sweep(hilt, tip)` each frame of a swing, then `garment.EndSweep()`, which returns the pieces that fell. The knight's two side skirt panels can't be cut yet, because `EnemyBuilder` counts them as too curved to be cloth.

**World light.** Set `courtyard`, `valley` and `sky` on `World` from 0 (night) to 1 (sunrise), and `fire` for the forge.

**Enemy skeleton.** The six human-sized enemies share the same bone names: Hips, Spine, Chest, Neck, Head, and Left and Right UpperArm, LowerArm, Hand, UpperLeg, LowerLeg, Foot. The knight also has Shield. The goblin's proportions differ. Side skirts follow the thigh, so legs don't poke through.

**Model shader** (`Hero.shader`). Moon and sun, firelight and glints from the forge and both fire bowls, colored rim light, cloth fuzz and light through cloth, dark insides on hoods and capes, and magic that pulses up through the cracks. It reads two pictures per pixel. If the headset struggles, remove the fire bowl loop first.

## Commands
Close the project in Unity before running these. Use Git Bash for the `.sh` files.

| Do this | Command |
|---|---|
| Build the world, check the limits, take pictures | `powershell -File Tools/unity.ps1 WorldBuilder.Shots` |
| Pictures of every enemy and prop | `powershell -File Tools/unity.ps1 WorldBuilder.Lineup` |
| Test player hitboxes | `powershell -File Tools/unity.ps1 PlayerBodyTest.Run` |
| Test cutting | `powershell -File Tools/unity.ps1 EnemyBuilder.Test` |
| Build the app | `powershell -File Tools/unity.ps1 WorldBuilder.Apk` |
| Look at an enemy before baking | `BODY=1 Tools/preview.sh Knight` |
| Bake enemies into the game | `Tools/bake.sh Knight Wizard` |
| Bake gauntlets, dragon or props | `Tools/bake.sh gauntlet` |

Pictures and logs go to `Logs/`. The app goes to `Builds/Misforged.apk`.

**Where models come from.** `ArtSource/characters.py` describes each enemy. `armor.py` has the shared pieces, `sculpt.py` the surfaces and baking, and `faces.py` the faces. All models are made by code in Blender 5.3.1, then baked onto light versions.

**Source downloads** are in `ArtSource/downloads` (1.3 GB, not in git). Everything there is CC0 or public domain. Keep a backup: enemies and ores can't be rebaked without it.

## Good to know
- Unity **6000.3.25f1** only. PICO's packages didn't compile in 6000.6.
- This PC has 2 cores and 9.8 GB of memory. Two heavy jobs at once is fine. Unity, Blender and the emulator together is not.
- `.pico-cli/config.json` hasn't been written, so `/pico-unity-init` still counts as unfinished. The project already has PICO's packages. Use mode `picoxr`, device `PICO Space Pro`, not enterprise.
- Unity can't redraw a changed character after its first picture when run without a window. Pose it before the first picture, or photograph a frozen copy, as `EnemyBuilder.Test` does.
- `git lfs install` before committing. Pictures and models go through LFS.
- Blender's preview of an enemy can show a second copy of what it's holding. The baked model is fine.

## Not checked
- Anything on a real headset or in the emulator, including frame rate, hand tracking and comfort.
- The hitbox sizes on a real person. The tests use made-up headset positions.
- How the enemies look while moving.

## Rules for working with this user
- Load the `router` skill first for any game-development task.
- Commit or push only when asked. They do their own sign-ins and accept terms themselves.
- Everything must be original or free to share. No other company's logos, no copyrighted music. Update `docs/CREDITS.md` with anything new.
- Keep prompt logs. The contest can ask for them.
- Ask before downloading anything new.
