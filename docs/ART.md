# Misforged art direction

**One line:** a ruined warrior fortress and its forge above a moonlit valley, where a sword the size of a mountain lies broken, and every win relights the world.

## The image people remember
A colossal shattered sword stands in the valley, taller than the mountains, with dying fire in its cracks. It is the first misforged blade. The player sees it framed by a broken fortress gate the moment the game starts. No other game has it, and it says what the game is about.

## References, as mood only
Nothing is copied: no models, names, creatures, layouts or textures.
- **Throne and Liberty:** huge layered vistas, light through mist, lush growth over grand ruins.
- **Blade & Sorcery:** believable stone, wood and iron at arm's length, weathered medieval construction, magic as the brightest thing in a grounded place.

## Rules
- **Beautiful from the first second.** The "dark" world is a luminous twilight, never black or grey.
- **Two lights tell the story.** Cool moon and mist is the sleeping world. Molten gold is the world waking up. Violet belongs to magic only.
- **Depth in four layers:** courtyard, ruins, valley, sky. Each is paler and bluer than the one in front.
- **The world is realistic, the models are bold.** The map keeps its scanned look. Enemies, gear and ores are more game-like, with *Until You Fall* as inspiration (nothing copied): big smooth plates in stepped layers, raised engraved gold edges, two or three strong colors each, light burning through the gaps of the armored ones, and a headpiece you can recognize from across the courtyard. Dress follows the role: only knights and haunted armor wear plate. Bandits wear stolen cloth, wizards wear robes. Our mark is always the three claw cuts.
- **Realistic surfaces in the world.** Real CC0 scans for stone, wood, iron, bark, leaves, grass, sky and moon (see [CREDITS.md](CREDITS.md)). The magic comes from light, scale and mist.
- **A warrior's fortress, never a church.** Round arches, drum towers, battlements, iron gates, stone knights with swords. No rose windows, pointed cathedral arches, steeples, monks, crosses or altars.
- **One real place.** A connected valley with a road, forest, lake and city. No floating islands or empty arena.
- **Medieval, not tribal.** Enemies wear plate, mail, leather and cloth. No skull totems, bones as decoration, war drums or thatch.
- **Enemies come from somewhere.** The Lower Ward, a forge street outside the iron gate, is where they are made. Others come down the road from the city.
- **A short walk.** The player jogs in place, so the gate to the street's furnace is about 20 m. The rest is a view.
- **Silhouettes first:** broken walls, towers, helmets, hanging leaves.
- **Bright spots are few:** the moon, the great sword, the forge, the tree.

## Palette
| Role | Hex |
|---|---|
| Night deep | `#0B1230` |
| Mist | `#5C7FB8` |
| Moon ivory | `#DCE8FF` |
| Stone | `#7D8598` |
| Moss | `#4F7A5A` |
| Leaf glow | `#7FE3D4` |
| Molten gold | `#FFB04A` |
| Ember | `#FF5A1F` |
| Magic violet | `#9A6BFF` |

## Budgets
PICO hasn't given us device limits we can test, so these are deliberately low for a standalone headset. Measure on real hardware when we can.
| Thing | Limit |
|---|---|
| Whole world, in view or not | 300,000 triangles, 40 draw calls. The build check fails above this. |
| One enemy | 14,000 triangles, 1 material. The dragon gets 17,000. |
| One hand prop | 1,500 triangles |
| Textures | 2048 for walls, floor, lightmap and each enemy, 4096 for leaves, 1024 or less for the rest, all ASTC |
| Texture reads per pixel | 3 at most on world surfaces |
| See-through layers | Small and few. Leaves and grass are cutouts, not see-through. |
| Post-processing | None. Glow, fog and color live in the materials. |

## How it is lit
Light is baked in Blender into one texture, with a channel for each source: moon and sky, fire, and sunrise. The shader colors and mixes them live. Fires can light up with real bounce light and no real-time lights, and each round's change is one number.

## What we have (Dec 28, 2026)

| Thing | Triangles | Draw calls |
|---|---|---|
| Whole world: courtyard, Lower Ward, valley, city, sky, forge set, waterfalls and glowing plants | 298,799 | 40, the limit |
| Skeleton | 11,210 | 1 |
| Goblin | 10,030 | 1 |
| Haunted armor | 10,374 | 1 |
| Bandit | 10,456 | 1 |
| Knight | 10,920 | 1 |
| Wizard | 7,586 | 1 |
| Dragon | 11,320 | 1 |
| One player gauntlet (drawn twice, the left is mirrored) | 3,258 | 1 |
| All props together | not recounted since the new ores | 1 each |

`Assets/Editor/WonderBuilder.cs` grows the ivy, wisteria, mushrooms, flowers, golden trees and waterfalls in Unity. To make room, about 10,000 triangles too small to see were taken off the far mountains. There is no room left for more: something has to go before anything is added.

These numbers have not been tested for frame rate on a headset yet. If it struggles, cut the Lower Ward and the enemies first.

The six human-sized enemies share one 17-bone skeleton. The knight has one more joint, for his shield. The dragon has its own, with 33 bones. Each enemy is modelled in high detail, then its color, wear and relief are baked onto a light model with its own two pictures (`Name_c`, `Name_n`) and the `Hero` shader. Armor pieces follow a single bone, so they can break off cleanly. Clothing and bare bodies bend across joints.

Armor comes from `armor.py`. Each plate is a grid that follows the body, with its edges, engraving, cuts and colors drawn straight onto it, then baked onto a light copy. `suit`, `helm` (two styles), `hood`, `horn`, `cape` and `skirts` are shared, so a new enemy is mostly a new set of colors and pieces. `heroic` then gives longer legs, a leaner waist and a smaller head. Side skirts follow the leg beside them, so a step never pokes through.

Keep armor lean. Plates hug the body and step outward in thin layers. Balloon shoulders, puffed chests, flared skirts, ball-shaped heads and gold toes look comical. Slanted glowing eyes, teeth-like vents, bull horns and shoulder spikes look like a cartoon villain.

The player's gauntlets come from `gauntlet.py`.

Ores, ingots, woods and crystals come from `raw.py`, called by `props.py`. Set `MF_SCANS` to a folder holding the Poly Haven boulders listed in CREDITS.md first.

The goblin, bandit, wizard and skull faces come from `faces.py`: the full-detail base head is reshaped, wrinkled and painted, given real eyes and separate hairs, then baked like the rest. A face gets three to five times the texture detail of the body, because players look there first.

## Rebuild
Scripts are in `ArtSource/`. The first line of each one shows how to run it. Order matters:
1. `land.py`, then `textures.py`, `rocks.py`, `plants.py` and `sky.py`. Only needed when the terrain or source scans change.
2. `camp.py` (the Lower Ward), `tree.py` (the courtyard tree, cut down from a scan) and `environment.py`, then `bake.py`.
3. `characters.py`, `dragon.py` and `props.py`, in any order.
4. Misforged > Build World in Unity.

`Tools/bake.sh`, `Tools/preview.sh` and `Tools/unity.ps1` run steps 3 and 4 without opening either program. Source scans live in `ArtSource/downloads`, which isn't in git.
