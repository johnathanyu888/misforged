# Asset sources

Shaders, effects and models are made for Misforged, with these starting points:

- The human-sized enemies are sculpted over Blender's [Human Base Meshes](https://www.blender.org/download/demo-files/) (v1.4.1, CC0).
- The courtyard tree is a scan, simplified in `ArtSource/tree.py`.
- The boulders are scans, simplified in `ArtSource/rocks.py`.
- The leaves, grass and flowers are pictures taken of scanned plants in `ArtSource/plants.py`.

Everything below is CC0 or public domain, so credit isn't required. We give it anyway.

| Our file | Source | License |
|---|---|---|
| Masonry | [Stone Brick Wall 001](https://polyhaven.com/a/stone_brick_wall_001), Poly Haven | CC0 |
| Floor | [Monastery Stone Floor](https://polyhaven.com/a/monastery_stone_floor), Poly Haven | CC0 |
| Stone | [Mossy Rock](https://polyhaven.com/a/mossy_rock), Poly Haven | CC0 |
| Rock | [Rock Face 03](https://polyhaven.com/a/rock_face_03), Poly Haven | CC0 |
| Wood | [Weathered Brown Planks](https://polyhaven.com/a/weathered_brown_planks), Poly Haven | CC0 |
| Dirt | [Forest Ground 04](https://polyhaven.com/a/forest_ground_04), Poly Haven | CC0 |
| Bark | [Sakura Bark](https://polyhaven.com/a/sakura_bark), Poly Haven | CC0 |
| Tree, Bough | [Island Tree 02](https://polyhaven.com/a/island_tree_02), Poly Haven | CC0 |
| Moss | [Moss 01](https://polyhaven.com/a/moss_01), Poly Haven | CC0 |
| Ore rock (in PropsRaw) | [Boulder 01](https://polyhaven.com/a/boulder_01) and [Namaqualand Boulder 05](https://polyhaven.com/a/namaqualand_boulder_05), Poly Haven | CC0 |
| Cloth | [Rough Linen](https://polyhaven.com/a/rough_linen), Poly Haven | CC0 |
| Leather (in Gear) | [Leather037](https://ambientcg.com/a/Leather037), ambientCG | CC0 |
| Metal | [Metal046B](https://ambientcg.com/a/Metal046B), ambientCG | CC0 |
| Gear | Small copies of Metal, Stone, Wood, Bark, Cloth and Leather in one stack | CC0 |
| Grass | [Grass Medium 01](https://polyhaven.com/a/grass_medium_01) and [Grass Bermuda 01](https://polyhaven.com/a/grass_bermuda_01), Poly Haven, seen from above | CC0 |
| Leaf | [Grass Medium 01](https://polyhaven.com/a/grass_medium_01), [Grass Bermuda 01](https://polyhaven.com/a/grass_bermuda_01), [Celandine 01](https://polyhaven.com/a/celandine_01), [Dandelion 01](https://polyhaven.com/a/dandelion_01), [Flower Heliophila](https://polyhaven.com/a/flower_heliophila), [Fern 02](https://polyhaven.com/a/fern_02), [Nettle Plant](https://polyhaven.com/a/nettle_plant), [Periwinkle Plant](https://polyhaven.com/a/periwinkle_plant), [Moss 01](https://polyhaven.com/a/moss_01), [Dry Branches Medium 01](https://polyhaven.com/a/dry_branches_medium_01), [Fir Sapling Medium](https://polyhaven.com/a/fir_sapling_medium), [Fir Tree 01](https://polyhaven.com/a/fir_tree_01), Poly Haven; [LeafSet009](https://ambientcg.com/a/LeafSet009), ambientCG | CC0 |
| Scan (boulders) | [Rock Moss Set 01](https://polyhaven.com/a/rock_moss_set_01) and [Rock Moss Set 02](https://polyhaven.com/a/rock_moss_set_02), Poly Haven | CC0 |
| Sky | [Kloppenheim 07](https://polyhaven.com/a/kloppenheim_07_puresky) and [Belfast Sunset](https://polyhaven.com/a/belfast_sunset_puresky) (pure sky), Poly Haven | CC0 |
| Moon | [CGI Moon Kit](https://svs.gsfc.nasa.gov/4720), NASA's Scientific Visualization Studio | Public domain |
| Enemy, dragon and prop pictures | Made by `ArtSource/sculpt.py` | Ours |
| Light, Noise, Waves, Relief, Mirror | Made by our scripts in `ArtSource/` and `WorldBuilder.cs` | Ours |

We changed color, size and channel layout. The scripts show exactly how.

## Sound

All CC0. The first six rows are from [150 Combat Sound Effects](https://opengameart.org/node/195932). `ArtSource/sounds.py` lists which recording each sound uses. It trims them, evens out the level, changes the speed of some, layers others and adds the same courtyard echo to all of them.

| Thing | Source | License |
|---|---|---|
| Fire, water, ice, lightning | [Basic Spell Impacts](https://lentikula.itch.io/freecc0-basic-spell-impacts-sfx), lentikula | CC0 |
| Wind, earth, plant, rush | [Druid Spell Impacts](https://lentikula.itch.io/druid-spell-impacts), lentikula | CC0 |
| Grace, reveal, rise | [Healing Spell Impacts](https://lentikula.itch.io/healing-spell-impacts), lentikula | CC0 |
| Boom | [Sci-fi Sounds](https://kenney.nl/assets/sci-fi-sounds), Kenney | CC0 |
| Thump, bash, punch | [Impact Sounds](https://kenney.nl/assets/impact-sounds), Kenney | CC0 |
| Cut, stab | [RPG Audio](https://kenney.nl/assets/rpg-audio), Kenney | CC0 |
| Forge tools, wood, metal, footsteps, armor, skeleton rattle | [100 CC0 metal and wood SFX](https://opengameart.org/content/100-cc0-metal-and-wood-sfx) and [100 CC0 SFX](https://opengameart.org/content/100-cc0-sfx) | CC0 |
| Sword on sword, drawing and sheathing | [20 Sword Sound Effects](https://opengameart.org/content/20-sword-sound-effects-attacks-and-clashes), StarNinjas | CC0 |
| Pouring, quenching, waterfall, wet cuts | [40 CC0 water / splash / slime SFX](https://opengameart.org/content/40-cc0-water-splash-slime-sfx) | CC0 |
| Stone, pages, gems, fire, chains, dragon voice | [80 CC0 RPG SFX](https://opengameart.org/content/80-cc0-rpg-sfx) | CC0 |
| All enemy voices except the dragon | [Male Grunt/Yelling sounds](https://opengameart.org/content/male-gruntyelling-sounds), HaelDB. Offered as CC0 or OGA-BY 3.0; we use it as CC0 | CC0 |
| Part of the dragon voice | [80 CC0 creature SFX](https://opengameart.org/content/80-cc0-creature-sfx) | CC0 |
| Sword slashes and hits (`ink*`), charged swing (`void*`), magic shockwave (`shock*`), toss, catch, steering (`bend`, `unbend`), shield (`shield*`, `unshield`), flying cut (`cleavewave*`), jump (`leap`, `land`); recipes in `ArtSource/earshot_sounds.json` | Made with [earshot](https://github.com/Leonxlnx/earshot) from its public domain recordings | Public domain |
| Swings | [Swishes Sound Pack](https://opengameart.org/content/swishes-sound-pack) | CC0 |
| Footsteps | [Different steps on wood, stone, leaves, gravel and mud](https://opengameart.org/content/different-steps-on-wood-stone-leaves-gravel-and-mud) | CC0 |
| Night in the courtyard | [Forest Ambience](https://opengameart.org/content/forest-ambience) and [Crickets Ambient Noise](https://opengameart.org/content/crickets-ambient-noise-loopable) | CC0 |
| Forge fire | [Fire Crackling](https://opengameart.org/content/fire-crackling) | CC0 |
| Music at the forge | [Medieval: Exploration](https://opengameart.org/content/medieval-exploration) | CC0 |
| Music in a fight | [Medieval: Battle](https://opengameart.org/content/medieval-battle) | CC0 |
| Music for the dragon | [War Theme](https://opengameart.org/content/war-theme) | CC0 |
| Music when you fall | [Medieval: Defeat Theme](https://opengameart.org/content/medieval-defeat-theme) | CC0 |

## Text

| Thing | Source | License |
|---|---|---|
| Headings | [Cinzel](https://fonts.google.com/specimen/Cinzel), The Cinzel Project Authors. License text: `Assets/Art/Fonts/Display-OFL.txt` | SIL Open Font License |
| Everything else | [Alegreya Sans Medium](https://fonts.google.com/specimen/Alegreya+Sans), The Alegreya Sans Project Authors. License text: `Assets/Art/Fonts/Body-OFL.txt` | SIL Open Font License |

## Webcam play

| Thing | Source | License |
|---|---|---|
| Hand and face tracking on the webcam page | MediaPipe Tasks Vision 0.10.35 and its hand and face models, by Google. Loaded from the internet, not stored here | Apache License 2.0 |
