# Misforged

**Pour it. Hammer it. Fight with it.** Any sword you can forge is a sword you can fight with.

First-person sword fighting for PICO, made in Unity. Forge a sword of any shape, fight a medieval army, discover your own spells, and bring a dark world back to life. Updated Dec 27, 2026.
Submissions close **Feb 1, 2027, 3:00pm EST**.

---

## 1. Fix these first

**Apply for a loaner PICO Space Pro on Dec 29, with a clip of the first working test.** The last day is Dec 30, so apply even if the clip isn't ready. Form: https://xrbootcamp.typeform.com/to/fUzpTv6K. One option is "a loaned headset sent to me". PICO decides who gets one, and they contact people by Jan 15. It would open the headset prizes, which need a public GitHub repo and count as a separate submission. Keep every asset free to share publicly. Draft answers:
- **New or port:** a new project
- **Name:** Misforged
- **What it does and why it needs a headset:** "You pour glowing metal, hold it down and hammer it into a sword of any shape, and fight a medieval army with it. You also cast elements with one-hand signs, stack them in the air to discover new spells, then throw them, sweep them into a wave, or wipe them onto your sword. It depends on precise finger and two-hand tracking at real scale, so a webcam in the emulator can't tell us whether shaping metal or swinging the sword feels right."
- **Built with:** Unity
- **Progress:** early prototype, with a link to the clip
- **Return shipping:** "Maybe, depending on the price"

**Memory is tight.** This PC has 16 GB, which is the emulator's minimum. PICO suggests 12 GB free, and only 1.8 GB was free when checked. So: build, close Unity, Rider, Discord and browsers, then run the emulator. A 32 GB upgrade would help, but isn't required.

**Bare hands only, no controllers. Your Quest 3 is for testing, not for submitting.** The headset prizes need a PICO Space Pro, so unless a loaner arrives, you enter the emulator prizes and the final game must run in PICO's emulator. The Quest lets us tune forging and slicing with real hands.

**Virtualization may be off.** Windows reported no hypervisor. The emulator's own check (`pico-cli emulator doctor`) will confirm. Fixing it may need a restart or a BIOS setting, which has to be done at the PC.

---

## 2. The game

Single player comes first. Multiplayer gets decided once it works.

### The loop
1. **Gather** metal and wood.
2. **Forge** a sword.
3. **Leave the smithy** when you're ready. The raid starts 5 seconds later.
4. **Collect** what enemies drop, and watch part of the world light up.
5. **Forge something better.**

If you die, your sword breaks but you get its materials back. Then you retry the round.

### Gathering
- **Starting area:** bronze ore and pine lie around on the ground. Hold your open palm toward a piece and it floats to you, like magic. Close your hand to take it, or turn your palm away to let it fall. Whatever would come gets a glowing outline first, so you always know what you're about to pull. Closing your fist at a piece also works, and it jumps straight to your hand. Carry it to the forge, one piece in each hand.
- **After a round:** pull drops to your hand the same way. They then land in a pile beside the forge, so you don't make ten trips (suggested, not decided).

### Starting a round (changed Dec 27, 2026: no bell to ring)
Take as long as you want in the smithy. Nothing can reach you there.
- **Step outside** and the raid starts 5 seconds later. Step back in before that and it stops. A glowing line on the ground marks the edge.
- **Afterwards**, a rift opens near you. Cut it and you are home, or walk back along the lights. If you fall, you wake up in the smithy.
- Forging is when you rest from jogging.

### Forging the blade
You can make **any shape**: a katana, a giant slab, a hook, a fish.

1. **Melt:** drop metal into the forging box.
2. **Pour** it onto the slab, wherever you want.
3. **Hammer** it into shape. Hold the metal down with your other hand or the tongs, and hit it: hard blows spread it, blows on the edge narrow it. Bare hands do not shape metal (changed Dec 27, 2026).
4. **Hammer** it flat. Hold the piece still with the tongs in one hand and strike with the other: metal nobody holds jumps away and takes little of the blow. The hammer has weight, bounces off, and kicks your arm back. Thin metal cuts and thick lumps bash. Edges thin enough to cut glow brighter.
5. **Dip it in water.** It hisses, steams and goes hard. Every thin edge comes out sharp, and the shape is final.

### Always sharp
There is no sharpening step, and swords never go dull. They do wear out (changed Dec 26, 2026):
- **Toughness:** every hammer blow makes the blade tougher, and every time you heat it, hammer it and dip it again adds more. Blows count for less after 40 in one heating.
- **Wear:** hitting stone, shields and steel wears it most, clean cuts hardly at all. Cracks show when it is close to breaking. Hammering a hot blade mends it.
- **Bond:** holding the parts still while they join makes the whole sword last twice as long as a bad join.
- **Too hot to hold:** a bare hand closed on a glowing blade springs open and jumps back. Carry it with the tongs, or by its handle once it has one.
- **Breaking:** a worn-out sword breaks and its materials go back to the forge.
- **Too thin:** a blade with a thin or narrow spot bends when it is blocked or bounces off something hard, and snaps there on the third such hit. You keep fighting with the stump.

- **A first sword always works.** Any blade that's been hammered flat takes a grunt's limb off in one good hit.
- **The angle is forgiving.** A hit within about 60 degrees of the edge counts as a cut, because new players often hit with the flat side.
- **Better swords cut deeper.** Thinner edges, better metal and more weight get through armor.
- **Blunt only happens on purpose.** Leave the metal as a thick lump and you get a club. It can't cut, but it sends skeletons flying.

### Swords are permanent
- No undo, no reset button, and no taking a finished sword apart.
- **Reheat to change it:** hold the sword by its handle and put the blade in the fire. It glows and goes soft, and you keep hammering from the shape it has now. Dip it again to set it.
- **Old swords** hang on a rack at the forge, and you take one into each round (suggested, not decided).
- **Upgrade it:** pour new metal onto the hot blade. It gets better and heavier (suggested, not decided).

### Forging the handle
1. **Clamp:** put a piece of wood on the slab and it locks in place.
2. **Grab a tool** by closing your fist around it. No controllers.
   - **Hammer:** each hit knocks off a chunk. Fast and rough.
   - **Carving knife:** slide it along the wood to shave off curls. Slow and smooth, for curves and grips.
3. **Turn it:** swipe the wood with your free hand to reach the other side.
4. **Bond a crossguard to it.** The handle comes off the table bare. Hold it in one hand and one of three crossguards in the other until the bar is full (changed after the first Quest test)

You can use either tool or both. Wood only gets smaller, never bigger, and it can't get thin enough to snap. What you carve off is gone. To start over, use a new piece.

### Joining them (changed Dec 27, 2026)
1. Hold the blade in one hand and the handle, with its crossguard on, in the other.
2. **Hold them close together.** A bar fills in about two and a half seconds. Move apart and it pauses.
3. Holding still makes a stronger join. Shaking still gives you a working sword. Either hand can hold either part.

Hands stay a little apart, one on the blade and one on the handle, because headsets lose track of hands that cover each other.

### Materials: everything counts
- **Metal** sets how hard it hits: bronze, iron, steel, skysteel.
- **Wood** sets how firmly you control the sword and how fast magic charges: pine, oak, yew, moonwood.
- **Mana crystals** set how strong its element is: cloudy, clear, bright.
- **More metal makes a bigger, heavier sword.** Each metal has its own weight: bronze is a little heavier than steel, and skysteel is light and strong.
- Mixed metals average out, so one piece of steel still helps a bronze sword.

Every round also drops enough older metal and wood for one whole new sword. Bronze and pine never run out in the starting area, so nobody gets stuck with a sword they ruined.

### Real sword physics
Every sword's weight, balance point and swing come from the exact shape you forged, the way a real one's would. The grip always stays in your hand. The blade is what lags and sags.

- **Heavy:** slow to start and slow to stop. Miss, and it carries past your target and leaves you open. Hit, and it cuts deep and knocks enemies back.
- **Long:** the balance point moves away from your hand, so the tip sags. Tilt your hand up more to keep it level. You get reach, but you're slow up close.
- **Twice as long** with the same width and thickness has 4 times the pull on your wrist and is 8 times harder to swing.
- **Tip-heavy** (axe or hammer shapes): sags and swings slowly, but hits hardest.
- **Short and light:** follows your hand almost instantly, but cuts shallow and has little reach.
- **Balance fixes:** taper the blade toward the tip, or use a heavier guard or handle, to bring the balance point back to your hand.
- **Two hands** (suggested, not decided): on a long handle, a second hand gives you much more control. The catch is that you can't cast with it. That makes handle length a real choice.
- **Bodies obey balance:** a blow turns and bends the body the way it was going. The dying go limp, and topple only if their center of balance ends up past their feet, counting the push and any missing limbs. Otherwise they sink to their knees. Bones, empty armor and frozen bodies come apart.
- **Near misses cut cloth:** a blade that misses the body still slices any cape, skirt or tabard it passes through, and the piece falls to the floor.
- **Edges:** curved edges slice, points stab, and thick parts bash.
- **Waving faster doesn't help.** Hits use how the sword itself moves, and a heavy sword can't move faster than its weight allows.
- **Any sword can be used.** A ridiculous one can drag its tip on the ground, and you can still heave it around.

A small glowing dot shows the balance point while you shape the blade, so you can see the problem before you dip it.

**Throwing it:** draw your arm back, snap it forward and open your hand, and the sword flies off as fast as your arm moved. Without a real wind-up nothing is thrown. It goes spinning, cutting whatever it goes through. A shield or a wall stops it. It stays where it lands. Point your open palm at it and it flies back from any distance, cutting on the way; close your hand to catch it. With a mouse, hold T to draw back, let go to throw, and press T again to call it.

### Magic: one hand casts, the other holds the sword
(Changed Dec 27, 2026.) Every step flows into the next, and a spinning magic circle above your fingertips shows it is listening.

1. **Sign, across your view.** Count with your fingers, palm toward you or away. The circle draws itself in the air above your fingertips, the world dims, a shaft of golden light opens from above, and the element is born in it. It stays right there, crowned with a halo.
   - **Fire:** one finger up, like a candle
   - **Wind:** two fingers up
   - **Water:** three fingers up
   - **Stone:** four fingers up, thumb folded in
   - An open or relaxed hand is never a sign (changed after the first Quest test)
2. **Move over and sign again**, if you want: the first on the left, the next a bit further right, and so on. They form an arch joined by a golden thread. Moving on to the next sign never pushes the last one.
3. **Swipe.** Sweep your open hand across them from left to right. Your hand catches the first and pushes it into the next, and so on, and they come together in the place of the last one. Moving back from right to left does nothing. Stop halfway and the rest stay for another swipe. When only one is left, everything goes still, then six wings of light open and reveal the new element.
4. **Open your hand.** The element sinks into a lotus of light at your palm, whichever way it faces. One element alone comes without a swipe. While you hold it, it swings after your hand and leaves a trail of itself.

**Throw without merging:** with elements in the air, face your palm forward and push your hand out, fast. They all fly, one after another. The same push throws what your hand holds.

**Close your hand at any step** and the magic disperses: while a circle forms, in the air, mid-swipe, during the merge, on its way down, in your hand, or while you draw a wave.

It should feel divine, never like a game effect. There is no vibration, so light and sound carry every beat: each one flashes, throws out rings and rays, and lights up the yard. From the last swipe to your hand takes about a second and a half. **No magic circle ever touches a hand:** it opens above your fingertips, floats around what you hold, and fades before a hand reaches it. Elements move out of the way of your sword and sword hand.

**To cancel:** close your hand, wait, or press the cancel key. It fades by itself. Cancelling is free, because magic is only spent when you use the spell.

Signs only count with fingers up, in view and not over the slab, and a fist is never a sign, so fists while jogging or grabbing never cast by accident.

### What you can make
**Two elements**
- Fire + wind = **lightning**, jumps between enemies
- Water + wind = **ice**, freezes them so they shatter
- Fire + stone = **lava**, leaves burning ground
- Fire + water = **steam**, blinds them
- Wind + stone = **sand**, slows them
- Water + stone = **vines**, hold them in place

**Three elements (suggested, not decided)**
- Fire + water + wind = **storm**, a cloud that strikes everyone under it
- Fire + water + stone = **obsidian**, razor-sharp shards
- Fire + wind + stone = **meteor**, one huge hit from the sky
- Water + wind + stone = **avalanche**, sweeps a whole group away

**All four (suggested, not decided)** = **a small star**, the strongest spell in the game.

The order doesn't matter. The same element twice makes it bigger. The game never tells you the mixes. You find them.

### Using it: three ways
1. **Throw it**, the way you throw your sword. Where it lands it keeps burning, freezing or crackling for a moment, and hurts everyone inside the circle.
2. **Wipe it onto your sword.** Every swing trails that element, and it wears off after about 30 seconds. Whoever you hit suffers from it for about 4.5 seconds: fire, lava and meteor burn, water soaks and slows, ice and avalanche freeze and then slow, lightning, storm and star shock, wind knocks them off balance, stone slows, steam and sand blind, vines root, obsidian bleeds. A shield blocks it.
3. **Sweep it.** Hold your open palm out with the element in front of it and move slowly sideways. It spreads into a ribbon behind your hand, then rises into a wall of the element and rushes forward. It takes longer, but it reaches much wider. It also stops enemy spells and dragon fire.

You no longer hit your own spell with the sword. You can still cut a wizard's spell out of the air.

Fifteen elements and three uses make 45 spells. Each discovery gets a page in your **spellbook**. Cutting enemies charges your magic, and using a spell spends it.

**For good:** while the metal is still glowing, push a **mana crystal** into the blade. That locks the magic in. A better crystal makes it stronger. A sword holds one locked element, and a new crystal replaces it. You can pull a locked element straight off the blade with no signs.

### Enemies
- **Grunts, most of every round:** skeletons, bandits, goblins and haunted armor. One new kind joins at a time.
- **Knights:** tougher, and they block.
- **Wizards:** they keep their distance and cast at you. A raised arm means cut downward, and an arm out to the side means cut sideways. Cut it right and the spell joins the elements in your air.
- Living enemies bleed and show wounds; skeletons break into bone chips; armor throws sparks (changed Dec 27, 2026, was no blood). Bandits drop their gear and fade.
- Never more than four at once, and only two attack together.
- They can come from different sides. You hear anyone behind you before they attack.

### Eight rounds, then endless
Every round brings something new to forge with. The starting area only has **bronze and pine**.

1. Skeletons. New: **iron**
2. Goblins join, one knight. New: **oak**
3. First wizard. New: **cloudy crystal**
4. Haunted armor joins, one knight, one wizard. New: **steel**
5. Bandits join, two knights, one wizard. New: **yew**
6. Two knights, two wizards. New: **clear crystal**
7. Mostly knights and wizards. New: **skysteel and moonwood**, just in time for the dragon
8. **The dragon.** New: its heart, a **bright crystal** to use in endless rounds

Beating it unlocks endless rounds. Aim for 20 to 25 minutes.

**The dragon (suggested, not decided):** it circles and breathes fire that you cut in half. Then it lands to bite, and you cut its horns, claws and neck.

**Difficulty (suggested, not decided):** easy start, hard end.

### The world wakes up
One map for the whole game: a forge in the courtyard of a ruined castle, above a medieval village. The world's fire has gone out. It starts dark, and each round you beat sends a wave of light out from the courtyard and wakes something. Magic returns with it: veins of light spread over the stones, ribbons drift past, the grass glows and the northern lights grow.

1. The forge chimney glows
2. Torches along the castle walls
3. Village windows
4. The bell tower
5. Watch fires on the hills
6. The castle's stained glass
7. The river catches the light and color returns
8. The sun finally rises

### Tutorial: spread through the first three rounds
Nothing moves on until you've done it, and you can't fail.

1. **Your room:** a flat stone and a ready handle lie by the forge. Chip the stone sharp and join them into a stone sword.
2. **First slice:** cut your room open into the dark world.
3. **Run:** a see-through person shows the real-life move, jogging on the spot. Copy it.
4. **One goblin:** cut it down. The ore it drops lights up: enemies carry the metal you forge with.
5. **First real sword:** bring the ore back, melt, pour, hammer, dip, and join it to a piece of wood. The game says how it beats the stone one.
6. **Round 1:** leave the smithy. One skeleton comes alone, then more.
7. **Before round 2:** carve a handle. Hold up one finger, open your hand so the fire comes to it, and throw it.
8. **Before round 3:** "What happens if you add another one?" Then it lets you find out.
9. **After the first wizard:** smear an element on your sword, then lock it in with the crystal.

It guides and never takes control: the marker and the line follow what you have done, in any order (changed Dec 27, 2026).

### Between rounds
A sign by the forge shows what you brought back and lets you choose: a new sword, a better sword, a crystal, or the fight. The next thing to use is marked, with one short line. While you work, it compares the new blade with your old one.

- A see-through person or pair of hands shows the real-life move for each step. Words stay under one short line.
- If you're stuck for 8 seconds, the hands show it again.
- You can skip it and jump to any round, so judges can see everything.

### Settings
- **Key binds:** change every keyboard and mouse control
- Left or right sword hand
- Height, for sitting or standing
- Movement: jogging or low-energy mode, and how easily jogging starts
- Music, effects and voice volume
- Subtitles

### Sound
- **Sound effects are always CC0, and never made by us.** Good places: Kenney, Freesound with the CC0 filter, and OpenGameArt with the CC0 filter.
- Write down the link and license of every sound in one file as you add it.
- **Music (suggested, not decided):** also CC0. Quiet drums at the forge, then something bigger each round.
- **An old blacksmith's voice** is only an idea. Someone would have to record it.

### Extras if there's time
Your own rune drawn on the blade, and glow colors. Built: point a finger at the blade in the smithy and draw. The glow color is in the settings.

### Movement: jog on the spot
No joystick, no teleport, no dash.

- **Jog on the spot and you run** the way you're looking. Jog faster to run faster. Stop, and you stop within half a second.
- **Real steps still count** for small moves: lean, duck, sidestep, step in, step back.
- **To back off,** take a real step back, or turn around and run. A strong cut or block also pushes enemies away. There is no backwards jogging: in a 2018 study it made 2 of 9 people dizzy.
- **Your arms don't matter.** Only the headset's bounce counts. Keep your arms still, swing them, slash or cast, and you run just the same.

**What running adds to the game**
- **Charge:** a cut at the end of a run hits harder.
- **Weight matters:** a giant sword makes you run slower, and a light one makes you quick.
- **Fighters come to you. Wizards don't.** They stay back and cast, so run at them and slice their spells on the way, or launch one of your own.
- **The dragon:** run out of its fire, then run in when it lands.
- **Rest:** a round lasts about 60 to 90 seconds, then forging lets you catch your breath.

**Safety and comfort**
- People drift forward when they jog with their eyes covered. A soft ring on the floor shows your real spot and lights up when you leave it.
- The edges of your view darken a little while you run, with a setting to turn it off.
- **Low-energy mode:** you stay in place, enemies come to you, and wizards stand close enough to hit with a thrown spell. For small rooms, sitting down, or anyone who can't jog.

**In PICO's emulator** nobody is wearing a headset, so W A S D moves you. With a laptop's webcam (`Tools/webcam`), jogging on the spot or pumping a fist runs, looking aside turns, and tilting your head looks up or down. Stepping back does nothing: sitting a little further away kept walking the player backwards. Judges may use a real headset, the emulator or only the video.

Jogging on the spot already exists in other apps. What's new is using it in a bare-hand sword fight, so describe it that way.

### Multiplayer: decide later
- **Fight friends' swords:** a knight shows up using a sword your friend made. Works even when you're alone.
- **Live duels:** both forge, then fight. The hardest to build, and a judge playing alone may never see it.
- **After the hackathon.**

If swords ever go online, players need a way to report and hide rude shapes.

### Not in this version
Exploring a map, saving clips, more maps, a shield.

---

## 3. What makes it original

PICO's own demo already shows a sword and shield appearing when you close your fists. So **holding a sword is not our idea to sell.** These are:

1. **Any sword you can shape, you can fight with.** You pour it and hammer it out, and its real edges do the cutting.
2. **You discover magic by making it.** Sign elements across your view with one hand, then sweep them into each other.
3. **Winning brings the world back to life** around you.
4. **You cut your room open.** You make your first sword in your real room, and its first slice lets the other world in.

**What already exists (searched Dec 25)**
- *Draw Your Blade*, a 2016 Vive prototype: draw a weapon with controllers and hit floating balls.
- *Chalk Warfare*: draw weapons in a shooter. Not VR, not released.
- *VR Blacksmithing*: realistic smithing with controllers. Not released.
- *VClover*, in Meta's contest: one hand casts while the other holds a sword.

So don't claim "the first game where you make your own weapon". Nothing we found joins free shaping by hand with cutting enemies, or has you slice your own spells. Mixing elements into new ones is common in games. Doing it with your hands is our version.

To stay clear of PICO's demo: no shield, and no "make a fist and a sword appears".

---

## 4. Look and characters

**Everything is new and made for this game:** models, world, effects, code and interface. The exceptions are CC0 sounds and, if needed, CC0 animations.

### World
- The courtyard is about 20 meters across, with pillars and broken walls to run around. It is real 3D on every side, because you can turn and run anywhere.
- The castle, village, hills and sky are one Blender scene, baked into two background pictures, one dark and one bright. Each win fades one area from dark to bright.

### Characters: an army made of what you collect (suggested, not decided)
Every enemy is built from the material it drops. You can see what you'll get before you swing.

- **Skeletons:** rusty iron bones. Drop iron.
- **Goblins:** carved from oak. In round 7, from glowing moonwood.
- **Haunted armor:** empty steel suits with firelight inside. Drop steel.
- **Bandits:** stolen linen and wool, a hood, a scarf over the face and a yew club. No armor. Drop yew.
- **Knights:** wear the best metal of that round: iron, then steel, then skysteel. They drop what they wear.
- **Wizards:** a hood and robes over bodies of ice crystal. No armor. Drop mana crystals: cloudy, then clear.
- **The dragon:** forged from skysteel, with a bright crystal heart burning in its chest.

**How they think:** they see your blade, thrown sword and spells coming, but only after a human-like delay. At most two attack at once, and the rest spread around you.
- **Skeletons** are slow and simple. **Goblins** hop out of reach, flank, and lose their nerve when a friend falls. **Bandits** feint. **Knights** block, strike back and follow up. **Haunted armor** never dodges, it just keeps coming. **Wizards** keep their distance and wait for a clear shot.
- They swing at the side your sword isn't on, and press harder when you look away or miss.

When you cut them, the edges glow like hot metal for a moment. Living enemies also bleed dark red (changed Dec 27, 2026).

### How we make them
- Build every model in Blender, from separate solid pieces, so limbs come off cleanly and one method works for all of them.
- The human-sized ones share one skeleton and one set of moves, so each new kind is mostly a new body. The dragon needs its own.
- Moves can start from free CC0 animations, or be keyed by hand.
- Keep every source file. A public GitHub repo for the headset prizes can then include everything.

### Other new art
The forging box and slab, a water barrel, a sword rack, ore, four metals, four woods, three crystals, three guards, a hammer, a carving knife, your gauntlets (steel and gold, with a joint in every finger so they follow your tracked hands), a training dummy, and simple looks for fifteen elements.

---

## 5. Tech stack

| Part | Use |
|---|---|
| Track | Unity |
| Engine | Unity 6000.3.25f1 with Android Build Support, SDK, NDK and OpenJDK |
| Starting project | PICO's official `PICOXR` template |
| PICO SDK | `com.bytedance.pico.xr` (6.3.2 seen), pinned to one commit |
| Hands | Unity XR Hands, 26 joints per hand |
| Graphics | URP |
| Tools | `@picoxr/pico-cli` (1.0.1 seen), Unity CLI |
| Testing | PICO Emulator 6.3 or newer, PICO OS 6 |
| AI agent | Claude Code with PICO's Unity tools |
| Output | Android APK |

- The contest rules require PICO's platform and Unity or another engine that builds for it. The exact 6000.6 version comes from the official setup guide.
- The Unity 6000.7 already on this PC won't work here. The guide says not to use 6.7, and that copy has no Android support.
- The template was made in 6000.3.25f1, and that's what we use. We tried 6000.6.12f1: PICO's packages didn't compile in it.
- Not needed: Android Studio, or the old PICO Integration SDK.

### Starting point
- A new project from PICO's template, in its own folder and its own GitHub repo.
- No code or art from other projects.
- No other company's logos or names. The rules ban third-party branding.

### How the hard parts work
- **Blade hits:** check the whole path between two frames, so fast swings can't skip through.
- **Your body:** nothing is drawn but your gauntlets. `PlayerBody` works out a head, chest and belly from the headset alone, so leaning, ducking and sidestepping really dodge. Every enemy blade and spell calls `PlayerBody.Hit`.
- **Cuts:** split the piece that was hit along the blade's path and cap it with a glowing surface. Limit loose pieces and reuse them.
- **Hand shapes:** both PICO and Quest track 26 points per hand. Unity turns them into a 0 to 1 curl for each finger, with a tolerance. Signs need the fingers pointing up in view and a 0.3 second hold, with separate on and off limits so they don't flicker.
- **Jogging:** the same app has both jogging and W A S D, so it works on a real headset and in the emulator. Watch only the headset's height and never the hands, so arms can't start, stop or slow a run. Two even bounces in a row start a run, slow or quick, and it carries through one missed bounce. One dip is a duck and a sideways move is a dodge, so neither counts. The direction follows your view slowly, so a quick glance doesn't steer you.
- **The pot:** one floating object that holds a list of elements. It hovers at chest height on your casting side and follows you smoothly. Opening the hand and moving it up about 10 cm adds the element.
- **Shaping spells:** within about 20 cm of the pot, average the curl of the four fingers into three bands: tight, half, loose. Further away, the same hand makes signs instead.
- **Cancelling:** an open palm moving down about 10 cm at the pot clears it. Sideways merges the row, or makes a wall while you hold an element, down cancels and forward throws, so check which direction is strongest and ignore unclear ones.
- **Throwing:** a quick forward hand move at the pot launches it, with a little aim help. No need to detect letting go, which headsets do badly.
- **Small movements:** hands must stay 20 to 60 cm from the webcam, so short wrist cuts have to make full sword arcs.
- **Lost tracking:** keep the last motion briefly, and never count a hit on the frame a hand reappears.
- **The slab:** tilted toward you at chest height, so the cameras can see your fingers.
- **Metal:** a grid on the slab that stores how thick the metal is in each small square. Hammer blows push it by their real speed and place; hands only hold it down. The amount never changes, so size always comes from the metal you put in. Save this grid with each sword, so reheating brings back its exact shape.
- **Turning it into a sword:** trace the outline of the metal, give it thickness, and use that same outline for hits. Small loose bits are removed.
- **Two-hand moves:** joining and smearing trigger while the hands are still about 15 to 20 cm apart.
- **Sharp edges:** read the metal's thickness along the outline. Under the limit it cuts, over it bashes. Set the limit high, so only a real lump counts as blunt.
- **Sword physics:** use Unity's own physics, not a custom system.
  - Add up the grid squares and the handle rings to get weight, balance point and swing resistance (mass, center of mass, inertia tensor). Do it again after each reheat.
  - Lock the grip to the hand, and turn the blade toward the hand's angle with a joint that has limited strength. Gravity then makes the sag, and weight makes the lag, with no special cases.
  - Wood raises the joint's strength, and so does a second hand.
  - Raise Unity's spin limit (7 radians a second by default), or fast swords will feel slow too.
  - Starting densities in g/cm3: bronze 8.8, iron 7.9, steel 7.85, skysteel 5 (made up), pine 0.5, oak 0.75, yew 0.67.
  - Self-check: a plain bar must match the textbook answer, one third of mass times length squared.
  - In mouse mode the game holds the angle for you, so only the slow swing remains.
- **Carving:** store the wood as a stack of rings. Lower the ring where the knife or hammer touches, never below a minimum, and drop a curl or chunk there. The wood stays clamped, so the two hands don't need to overlap.
- **Materials:** one list of numbers for each metal, wood and crystal. A sword is the average of what went into it.
- **Spells:** 24 parts that combine, not 300 separate spells.
- **Casting:** one spell object for both sides. Stolen spells go in your pot as the same object.
- **Groups:** never more than four enemies, and a simple turn system decides who attacks.
- **Rune:** save the line your finger draws and place it on the blade.
- **Quest build:** the game only talks to Unity's shared hand system, so the same project can also be built for Quest.
- **Mouse mode:** drag to carve wood, click to hammer and join, drag to slash, number keys for signs, C to merge them and turn your palm up, G to throw, V to sweep a wave, R to wipe it on the sword, and one key to cancel. Every key can be changed. Judges without a webcam must be able to forge and finish a run. It also lets us work without the emulator running.

---

## 6. Test these first

These are the risky parts, so try them before building everything around them. The smallest useful test is two tracked hands, a slab of metal, one sword and one dummy arm.

| Test | Pass | If it fails |
|---|---|---|
| Emulator runs on this PC | Opens and stays up for 10 minutes | Fix virtualization, free memory, or use another PC |
| Unity app reads both hands from the webcam | Both hands follow yours | Mouse mode becomes the main way to play in the emulator |
| Slow and medium cuts register | 9 out of 10 | Slower fights that reward timing |
| Four one-hand signs are told apart, on webcam and Quest | 9 out of 10, and 2 minutes of jogging with fists never casts | Change the two that get mixed up |
| Three finger curls are told apart | 9 out of 10, with the hand next to the pot | Use two: tight and loose |
| A swipe merges the row, and moving to the next sign never does | 9 out of 10 | A second swipe finishes it |
| Cast with one hand, hit the pot with the sword | 9 out of 10 with both hands in view | Make the pot bigger and slower to fade |
| Up, down, sideways and forward hand moves are told apart | 9 out of 10, and sword swings never cancel a spell | Hold the palm down for half a second to cancel |
| Throwing by hand, on Quest | Goes at the enemy you meant 8 out of 10 | More aim help |
| The same project runs on your Quest | Both hands work | Tune with the webcam only |
| Jogging on the spot, on Quest | Starts and stops within half a second. 20 ducks, dodges and swings never start a run. Running works the same with arms still, swinging or casting | Low-energy mode becomes the main way to play |
| Jogging for 5 minutes | You feel fine and stay in your spot | Shorter rounds, slower speed |
| Holding a tool in a closed fist, on webcam and Quest | The knife shaves where you aim and never drops by itself, 9 out of 10 | The tool sticks to your hand until you open it wide |
| Hammer blows push metal into a shape | You can make a star in under a minute | Draw the outline with one finger, then hammer |
| Normal, long and heavy swords feel different, on Quest | A friend can tell which is which without being told, and nobody finds it annoying after 5 minutes | Keep the slow swing and reduce the sag |
| First swords cut (once hammering works) | Five people's first swords all take the dummy's arm off in one good hit | Raise the thickness limit |
| Cutting the arm feels great | You keep doing it for fun | Fix this before anything else |

---

## 7. Prizes to enter

- Unity track (new project)
- Best Use of Agentic Workflow
- University Cup, if the whole team are students
- Most Viral on Social is optional. Post the room-cutting clip with #PICOSpaceProgram.

One entrant can win at most two.

---

## 8. Demo video

**Style:** a big AAA fantasy trailer, like The Witcher's, with a VR twist. Copy the feeling only, never their music, names or footage.

**What the contest needs**
- Public on YouTube and under 3 minutes
- Real captured gameplay, no AI-made footage
- Some of it shows the game running on PICO or its emulator
- For the agent prize, it explains how the AI agent was used
- No other company's logos, no copyrighted music, and nobody recognizable who isn't on the team

**Ideas saved, to choose from later**
- **It was you all along:** a serious legend about a great smith, then the camera pulls back to someone in their living room shaping metal.
- **The silly sword:** slow music, an army, a hero reaching for a legendary weapon, and it's a giant fish.
- **All through your eyes:** the whole trailer in first person.
- **The film gets cut open:** it plays like a normal movie, then a sword slices the screen and you step inside.

They can fit together: legend, then the living room, then the screen is cut open, then the fish sword wins.

**Rough shape:** 75 seconds of trailer, 45 of gameplay, 45 on how the AI agent built it, and one last shot. That's about 2:50.

**Shots worth getting**
- Glowing metal pouring and following your fingers
- The blade going into the water, with steam everywhere
- The first slice cutting your room open
- Leaving the smithy with a ridiculous sword
- Four elements stacked into a small star, then batted at the dragon
- Someone jogging in real life next to what they see in the game
- The sun rising over the castle at the end

**How to film it**
- Put cinematic cameras inside the game for the big shots.
- Label any headset footage honestly, hide the Quest logo, and never show it as PICO. Ask on their Discord first if footage from another headset is allowed.
- Record short clips and save AI prompts as you build, so the last part of the video is easy.

---

## 9. Submission checklist

**Only you can do these**
- [ ] **Dec 29 (last day Dec 30):** apply for the loaner headset
- [ ] Create a PICO developer account
- [ ] Join the PICO Space Program Discord
- [ ] Register on app.picospaceprogram.com by Feb 1 (needed for the finale)
- [ ] Confirm you're 18 or older and in an eligible country
- [ ] Name your university at registration

**We make these**
- [ ] APK with a download link that stays up and unchanged until winners are announced
- [ ] Testing instructions, including mouse mode
- [ ] Demo video (section 8)
- [ ] Description, AI tools and models used, track and categories
- [ ] Credits: the link and license of every CC0 sound and animation
- [ ] Clips posted with #PICOSpaceProgram for Most Viral, if you enter it
- [ ] Prompt logs saved from day one

---

## 10. Not proven yet

- Webcam hands in a **Unity** app. PICO's sword demo used their Kotlin SDK.
- Passthrough from our own Unity app inside the emulator. If it fails, you start on a small dark island and cut that open instead.
- Shaping metal with the webcam. Fingers are the hardest thing for it to follow.
- Hand shapes on a PICO Space Pro. PICO's page covers its older headsets, and the emulator gives the same 26 points.
- One Unity project building for both PICO and Quest.
- Which keys the emulator lets the game use.
- Jogging while swinging a sword with bare hands. The VR StrideS app does it in Blade & Sorcery, but it also uses the controllers.
- Whether jogging makes people less sick. The evidence is mixed, so test it on several people.
- Whether weight feels real with bare hands. Nothing pushes back or vibrates, so it all comes from how the blade moves and sounds.
- How fast we can make good-looking models. Seven enemy types and a castle from scratch is the biggest art job, so test one skeleton early.
- How fast the metal and the traced swords run on a headset.
- Whether the APK also runs on a Mac emulator, which some judges may use.
- How it runs on a real headset. PICO says emulator performance isn't accurate.
- Whether the name Misforged is taken.

## Sources
- Contest: https://pico-space-program.devpost.com/ and its Rules page
- Setup: https://picospaceprogram.com/setup/unity.md
- Emulator hands: https://developer.picoxr.com/document/spatial-toolkit/emulator-handtracking/
- Emulator controls: https://developer.picoxr.com/document/spatial-toolkit/pico-emulator-ui/
- PICO's sword demo: https://developer.picoxr.com/blog/pico-emu-handtrack/
- PICO hand tracking: https://developer.picoxr.com/document/unity/hand-tracking/
- Unity hand shapes: https://docs.unity3d.com/Packages/com.unity.xr.hands@1.7/manual/gestures/hand-shapes.html
- Quest hand tracking limits: https://developers.meta.com/horizon/design/hands-limitations-mitigations/
- Jogging with only a headset: https://www.mdpi.com/1424-8220/18/9/2832
- Jogging app for Quest 3: https://vr.org/articles/vr-strides-jog-in-place-locomotion-teleport-player-12-99-2026
