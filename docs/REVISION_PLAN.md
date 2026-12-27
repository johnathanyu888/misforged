# Revision plan

Source: [REVISION_SPEC.md](REVISION_SPEC.md) (Dec 27, 2026). Built in this order, one stage at a time, with the affected tests and full-size pictures after each stage. Backup from before the work: `Logs/backup_1227`.

State: **todo**, **built** (code in, not checked), **done** (tested and looked at). Tuning numbers live in `Assets/Scripts/Tuning.cs`.

## Stage 1: arms, sword, throwing

| Item | Today | Change | State |
|---|---|---|---|
| Arm flips between swings | Cause not measured yet | Log wrist and elbow turn per frame over two swings, then fix the cause: shortest turn, pole and twist limits | built |
| Two hands on the melting box | Second hand only supports | Both hands on fixed grips, wrist roll limited while pouring | built |
| Circular recoil on solid hits | Mouse swing is thrown back along its own path | Blade deflects along the surface on hard hits, lodges briefly in wood and flesh | built |
| Wear by material | Flat wear per hit | Hardness table; cracks grow with wear | built |
| Throwing | Wind-back and snap | Rolling speed buffer, power curve, weak drop for slow swipes | built |
| Slow contact | No damage | Small grazing damage with a cooldown per enemy | built |
| Grip gap | 8.2 cm in the last play test, was 5.5 | Find the cause and close it | built |

## Stage 2: combat

| Item | Today | Change | State |
|---|---|---|---|
| Impact shake | Off in VR, on with a mouse | Removed everywhere | built |
| Hit-stop | Slows the whole game | Only the weapon and the enemy that was hit | built |
| Vibration | None | Dropped: the user decided on Dec 27 that controllers are not supported. Contact reads through blade movement, sound and visuals | dropped |
| Knight armor | Always cuttable | Needs speed, a weak point or an element; otherwise a glancing blow | built |
| Slash lines | Short | Last longer | built |
| Skeletons | Clean cuts | Bone chunks | built |
| Blood | None (PLAN.md said no blood) | Directional blood and visible wounds on humanoids, as the spec asks | built |
| Floor marks | Enemy and dragon warnings on the floor | Removed; weapon glints, swing arcs and parry cues instead | built |

## Stage 3: forging and bell

| Item | Today | Change | State |
|---|---|---|---|
| Hammer only | Fingers push the metal | Bare hands no longer shape metal. First prove pour plus hammer makes a blade that builds | built |
| Hammer strength | Scales with force | Tie sparks, glow and depth to impact speed | built |
| Ore melting | Ore vanishes on contact | Ore shrinks and dissolves upward while the molten level rises | built |
| Bell | Damped pendulum exists | Make the swing easy to see | built |

## Stage 4: dragon

| Item | Today | Change | State |
|---|---|---|---|
| Size | One fixed size, distances in metres | One size constant that drives hulls, distances, clearances, effects | built |
| Spine aim | Springs without joint limits | Weights .10 .18 .22 .25 .25, 15 to 20 degree limits, head fastest and chest slowest | built |
| Turning | Turns slowly in place | Steps round when the aim passes 45 to 55 degrees, or when an attack is planned | built |
| Dual quaternion skinning | Not checked | Unity has no built-in support, so skipped. The joint limits keep the neck from pinching | skipped |

## Stage 5: magic, pull, coating

| Item | Today | Change | State |
|---|---|---|---|
| Force pull | Steady speed | Eases in | built |
| Pull highlight | Halo exists | Edge glow that is easy to see | built |
| Blade coating | Touch the pot with the blade | Hold the blade flat, sweep the element along it; painted mask, full at 60% | built |
| Hand signs | Small ball above the palm | Finger ribbons and a sigil | built |
| Spells in the hand | One ball | Bright core, broken mantle, particles drawn in, light on hands and surfaces | built |
| Launch and aim | Aims where you look | Mix of swipe, palm and a small aim assist; burst at launch | built |
| Projectiles, ice, trails, impacts | Partly there | Wakes, shards, layered trails, three-beat impacts, scorch and frost marks | built |

## Stage 6: damage, mood, text

| Item | Today | Change | State |
|---|---|---|---|
| Damage feedback | Red edge only at low health | Crimson pulse sized by damage, low-pass sound dip | built |
| Battle mood | None | Color and contrast shift while fighting | built |
| Text | Built-in font, plain | Display and body fonts, per-letter enter, idle and exit, presets by meaning, spring follow | built |

## Swapped on purpose

- **Bloom, color grading and refraction as post-processing:** ART.md allows none. The look comes from materials and glow meshes.
- **Real lights on spells:** a shader value that hands and stone already read, not Unity lights.
- **See-through layers:** tested at 1.49 of a 1.5 limit, so new effects replace old layers.
- **Vibration (every haptic item in the spec):** dropped by the user. Hands only, no controller support, no haptic code.

- **Refraction (heat haze, ice, shockwave sphere):** needs a copy of the screen every frame, which is too slow for the headset. Shock rings and a broken flame sphere stand in for it.
- **Text shader and fonts:** TextMeshPro from Unity's own package, with our own letter shader. The font is Liberation Sans until the fantasy fonts are approved: put `Display.ttf` and `Body.ttf` in `Assets/Art/Fonts` and build.
- **Hit box check on the dragon:** its limits grew with its size, and the solid limit went from 8 to 9 cm at the old size.

## Needs a yes

- Fonts and sounds are downloads, so they wait for approval.
