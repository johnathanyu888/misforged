# VR Game Polish & Refactor Specification: Physics, Combat Feel, Forging, Hand-Cast Magic VFX, Dragon Rigging & Dynamic UI

## Context & Execution Directive
This is a **VR action/forging game** using 6DOF tracked hands/controllers. We are upgrading core combat, weapon physics, forging, hand-cast magic, elemental VFX, boss rigging, UI/atmosphere, and onscreen typography from prototype tweens and placeholder assets to **physics-driven VR game feel ("juice")**, organic procedural animation, and high-impact semi-realistic VFX.

**How to approach this:**
1. First, audit the codebase to locate all relevant player hand/IK rigs, weapon/combat scripts, forging systems, gesture/magic and projectile controllers, VFX/shaders, UI/text/post-processing components, and the dragon boss rig/AI.
2. Produce a prioritized, dependency-ordered implementation plan (starting with foundational physics/IK and moving up to VFX, UI, and typography) and execute systematically.
3. Expose all tuning values (velocity thresholds, bone weights, angle clamps, easing curves, haptic intensities, durability tables, aim-assist cones, VFX intensity/HDR multipliers, text animation presets) as serialized inspector fields or clean config constants.
4. **VR Comfort, Stereo Depth & Performance Rules:**
   - **Never apply HMD camera shake** (causes severe VR motion sickness). Translate impact weight into **controller haptic waveforms**, **weapon/target-space micro-hitstop**, **spatial/sub-bass audio**, and **world-space VFX**.
   - **Stereo-Safe 3D VFX:** Avoid flat, camera-facing 2D billboard sprites for primary magic/slash effects (they break stereoscopic depth in VR, especially inches from the player's hands). Build core effects with **multi-layered 3D assemblies, 3D ribbon/crescent meshes, procedural shard geometry, volumetric smoke layers, and GPU instanced particles**, keeping overdraw budgeted for smooth VR frame rates.
   - Prefer **diegetic/world-space UI** and **stereo-safe post-processing** (never glue flat 2D text or HUD clutter rigidly to the player's eyes; use world-space anchors or spring-damped lazy-follow canvases).
   - Keep hand/weapon interactions grounded in 6DOF velocity sampling, physics joints, and proper quaternion math.

---

## 1. VR Physics, Rigging & Weapon Handling
- **Fix Arm Combo Flip (Quaternion & IK Constraints):** Eliminate unnatural 360° arm spinning between consecutive swings by enforcing quaternion shortest-path SLERP, smooth upper-body pose blending, and anatomical shoulder/elbow IK pole and twist-DOF limits (prevent Euler wrap-around).
- **Molten Bucket Pouring IK:** Anchor both VR hands to dedicated handle attach sockets on the molten bucket with clamped wrist-roll DOF so tilting to pour never twists or distorts the wrists.
- **Physics-Based Solid Impact Response (Remove Circular Recoil):** Replace the hardcoded circular reset/recoil tween on solid hits with material-aware physics:
  - *Hard surfaces & Shields:* Impulse deflection along the surface normal (**Surface Restitution** bounce) + metallic haptic kick.
  - *Soft solid surfaces (wood, flesh, etc.):* Temporary **blade lodgment / penetration friction** so the sword sticks naturally instead of bouncing or rewinding.
- **Blade Material Durability Matrix & Cracking:** Implement a material hardness table. Striking shields or high-hardness armor degrades blade integrity based on forged material tier and progressively blends procedural crack decals/damage states onto the blade mesh.
- **Non-Linear VR Throw Velocity Calibration:** Replace raw instantaneous release velocity with a **rolling frame-window velocity buffer** passed through a non-linear power curve with low-speed damping. Slow hand swipes must result in weak, short drops rather than high-speed throws.
- **Passive Contact (Grazing) Damage:** When an enemy contacts a stationary or slow-moving blade below the active swing-velocity threshold, apply negligible chip damage via continuous trigger/collision checks (`OnTriggerStay` / contact events), throttled by a per-enemy cooldown tick.

## 2. Combat Game Feel, Armor, Gore & VR Telegraphing
- **Sharp Directional Slice Feel (Remove Impact Screen Shake):** Remove the misaligned impact screen-shake animation that makes cuts feel like blunt hits. Replace it with velocity-aligned slice feedback: a crisp directional haptic pulse along the cut, brief weapon-space micro-hitstop, and a clean blade-plane slash trail smear.
- **Armor Penetration Gating (Knights):** Prevent knight armor from being sliced easily. Gate penetration/severing behind a minimum swing velocity, exposed weak points, or active elemental enchantment; substandard hits trigger a **glancing blow** (physics deflection + metallic spark burst + dull clang).
- **Persistent Slash Lines & Archetype-Specific Gore:**
  - Increase the persistence and fade-out duration of slash trails/cut lines so strikes remain visually legible.
  - Upgrade sliced-body visuals with archetype-specific detail: spawn rigidbody **bone fragmentation/shattering** chunks for skeletons, and render **visible wound/cross-section decals plus directional blood particle bursts** for humanoids.
- **Replace Floor Attack Triangles with Spatial VR Telegraphs:** Remove ground-plane attack warning triangles (unusable since VR players cannot dodge like flatscreen MMO movement). Replace them with spatial parry/block-friendly telegraphs such as enemy weapon glints, directional incoming swing arcs, or audio-visual parry window cues.

## 3. Dragon Boss: Scale, Procedural Aim IK & Spine Rigging
- **Boss Scale & VR Presence:** Significantly increase the dragon's overall world scale to establish intimidating stereoscopic scale (megalophobia framing). Update hitboxes, navigation/collision bounds, root motion scaling, and reinforce weight with low-frequency sub-bass wingbeat/stomp audio and subtle ground-proximity controller haptics (no HMD camera shake).
- **Weighted Multi-Bone Aim IK (Spine Cascade):** Replace rigid, single-pivot head/neck Look-At tracking with a distributed additive rotation chain spanning the **mid-spine, thoracic chest, lower neck, upper neck, and head**. Apply tapered weights down the hierarchy (e.g., Mid-Spine `0.10`, Chest `0.18`, Lower Neck `0.22`, Upper Neck `0.25`, Head `0.25`) so the upper torso visibly curves and twists into the gaze rather than staying frozen at the neck seam.
- **Per-Vertebra Angular Cone Clamping & Anti-Pinch Skinning:**
  - Enforce strict local-space yaw, pitch, and roll DOF clamps on every spine/neck bone (e.g., ±15°–20° per vertebra) to completely prevent 90° garden-hose kinks and mesh pinching at the neck-to-chest junction.
  - Enable **Dual Quaternion Skinning (DQS)** on the dragon's skinned mesh renderer (if supported by the engine) to preserve joint volume under twist/bend.
- **Heavy Boss Inertia & Staggered Follow-Through:** Replace aggressive/instant head locking with a **critically damped spring** or angular-velocity-capped SLERP. Stagger stiffness down the chain (head leads slightly faster, neck follows, chest trails slowest) for natural S-curve momentum and weighty boss movement.
- **Threshold-Triggered Turn-in-Place:** Monitor the horizontal yaw delta between the dragon's root forward vector and the player. When the player strafes past the safe viewing cone (e.g., > 45°–55°), smoothly rotate the dragon's root body (blending in a turn-in-place animation or procedural weight-shift step) so the torso re-centers and the neck unwinds back to neutral.

## 4. Forging & World Interactivity
- **Tool-Gated Forging (Hammer Only):** Restrict hot-blade deformation strictly to the `Hammer` collider via collider layer/tag filtering; disable bare-hand blade shaping entirely.
- **Velocity-Scaled Hammer Deformation:** Drive blade mesh morph targets / vertex displacement proportionally from hammer `impactVelocity.magnitude`. Make every strike unmistakably legible with scaled deformation deltas, directional forge spark bursts, localized emissive heat glow, and punchy hammer haptics.
- **Ore Smelting Transition:** Add a smelting state machine when ore is collected/deposited—animate solid ore shrinking/melting via a vertical **heat-dissolve shader** while smoothly raising the liquid molten metal level inside the crucible.
- **Bell Physics:** Attach a hinge joint or damped harmonic pendulum solver to the bell so impacts cause it to physically swing and settle naturally.

## 5. Telekinesis, Hand Signs & Bimanual Elemental Coating
- **Force Pull Easing & Target Highlighting:**
  - Replace linear `Lerp` on open-hand telekinetic item pulls with an accelerating **Cubic/Exponential Ease-In curve** (or progressive spring) so items lift slowly at first and accelerate smoothly into the hand as power builds.
  - Activate a **Fresnel rim-light / emissive outline shader** on the targeted interactable while locked onto by the force pull cone.
- **Bimanual Elemental Blade Coating ("Jam-on-Toast" Mechanic):**
  - Detect when the player holds the weapon blade **flat horizontally** (facing either left or right via blade-axis dot product check).
  - While the offhand holds a summoned element, track its proximity sweep along the blade's local longitudinal axis.
  - Paint a real-time progressive **longitudinal UV-mask / emissive coating VFX** wherever the offhand spreads across the blade, with subtle continuous haptic feedback.
  - Trigger full elemental blade imbue once painted coverage reaches **>= 60%** of the blade length.
- **Diegetic Hand Sign Telegraphing:** Add unmistakable diegetic hand-sign indicators (fingertip ribbon trails, floating arcane sigils, or subtle glowing gesture silhouettes) so hand signs read clearly both in-headset and in recorded gameplay video.

## 6. Semi-Realistic Anime-Inspired Magic, Hand-Cast Spells & Elemental VFX (Stylized PBR)
Overhaul all hand-cast spells (fireballs, ice blasts, directional bursts), element entrance animations, and elemental blade swings to deliver **high-impact anime spectacle grounded in semi-realistic 3D PBR lighting** (high-contrast cores, sweeping 3D silhouettes, physical debris, and real-time environmental illumination—avoiding flat 2D cartoon outlines and weak generic particle puffs):

- **Hand-Cast Charging & Palm Staging (Close-Up VR Fidelity):**
  - Build hand-held spells as **multi-layered 3D assemblies** anchored slightly off the palm socket rather than simple spheres: a pulsing, noise-displaced HDR inner core wrapped by a rotating, alpha-eroded outer energy mantle.
  - Drive **inward-pulling radial convergence particles** (embers, frost mist, crackling arcs) that spiral into the hand while charging, synced with rising pitch audio and progressive controller haptic vibration.
  - Attach a **self-illuminating dynamic point light** to the casting hand so the spell visibly casts vibrant fire/ice specular light onto the player's own hands, gauntlets, and nearby forge/arena surfaces.
- **Cast Release, Muzzle Recoil & VR Aim Calibration:**
  - On spell launch/blast, fire a **cast-plane muzzle burst**: a brief expanding refraction/shockwave ring (or subtle arcane flash), directional forward sparks/mist, and a crisp recoil haptic kick in the casting controller.
  - Calibrate hand-cast trajectories by blending **6DOF hand swipe velocity** with **palm-forward normal vector** plus subtle **cone-based soft aim-assist** so thrown fireballs and aimed blasts feel accurate and empowering in VR.
- **Anime-Style Projectile & Blast Anatomy (In-Flight Silhouette):**
  - *Projectiles (e.g., Fireballs, Energy Orbs):* Drive a blinding HDR core + Voronoi/Perlin noise-eroded flame shell trailing **helical (corkscrewing) 3D ribbon wakes**, velocity-stretched GPU ember streaks with **3D curl-noise turbulence**, heat-haze refraction, and a pooled real-time point light illuminating everything the projectile flies past.
  - *Directional Blasts (e.g., Ice Blasts, Cone Spells):* Combine a fast-expanding **UV-scrolling volumetric blast cone** (cold vapor / pressurized air distortion) with **procedural 3D crystalline shard meshes** launching along the blast axis, paired with high-specular refractive ice shaders and swirling frost particulates.
  - *Imbued Blade Swings:* Drive overlapping **3D spline/ribbon trail meshes** along the sword's swing arc (blinding core ribbon + whipping outer flame/energy strands) using noise-dissolve shaders that taper into sharp anime-style tendrils.
- **HDR Blackbody Contrast & Volumetric Smoke Fringes (Realistic Ink Substitute):**
  - Preserve dramatic anime readability in PBR by pairing **overdriven HDR emissive cores** (white-hot center -> saturated mid-tone -> deep hue edge feeding **Selective Bloom**) against **dark alpha-eroded soot/smoke fringes or deep shadow rims**, creating crisp silhouettes without cartoon ink lines.
- **3-Beat Impact Detonations & Environmental Persistence:**
  - Structure spell impacts into three distinct beats: (1) a 1–2 frame peak HDR impact flash + localized shockwave refraction sphere, (2) violent directional burst debris (flying velocity-stretched sparks for fire; shattering rigidbody ice shards for frost), and (3) lingering decay with rising volumetric smoke/steam wisps and **persistent surface decals** (charred scorch marks for fire, frosted/crystallized patches for ice) on hit geometry.
- **Distinct Elemental Identity Presets:** Ensure every element has bespoke mesh, shader, and debris profiles (e.g., *Fire*: blackbody molten core, dark smoke edges, heat distortion, scorch decals; *Ice*: sharp translucent crystal meshes, harsh specular glints, cold ground mist, shatter physics, frost decals; *Lightning*: jagged procedural branching arc meshes, cyan-white flash spikes, crackling spark showers).

## 7. VR Combat Atmosphere & Damage Feedback
- **VR-Safe Damage Vignette:** Add a stereo-safe screen-space **crimson peripheral damage vignette** that pulses on incoming player damage (scaled by hit severity), paired with a brief low-pass audio dip and subtle haptic jolt.
- **Combat-State Ambience & Diegetic UI:** Implement an active combat-state transition that shifts atmosphere into "fighting mode"—adjust post-processing color grading/LUT toward higher tension, subtly tighten ambient lighting contrast/vignette, trigger combat audio/music stingers, and transition diegetic UI elements into an active combat-ready state.

## 8. Dynamic VR Typography & Kinetic UI
- **Thematic SDF Typography & Styled Font Materials:** Replace all generic/default system fonts (e.g., Arial) with a fantasy/medieval-appropriate **Signed Distance Field (SDF) font** (chiseled serif/runic display face for headers, paired with a clean thematic secondary font for readouts) so text stays razor-sharp in VR. Apply styled SDF materials with crisp dark outlines, subtle metallic bevels, and soft drop-shadow/glow underlays.
- **Per-Character Kinetic Text Animation:** Build a reusable kinetic text animator component driving per-character vertex/transform motion:
  - *Entrances:* Staggered fade + rise, elastic scale-overshoot pop, or cinematic horizontal tracking/kerning expansion.
  - *Idle:* Subtle organic float, emissive pulse, or micro-shimmer.
  - *Exits:* Smooth dissolve-out (upward ember drift or soft fade) instead of abrupt deactivation.
- **Semantic / Contextual Text Presets:** Route callouts and floating world text through a centralized preset system that adapts gradients, shaders, and motion to meaning (*Combat/Crits*: spring-overshoot pop + gold/crimson flash & jitter; *Forging/Heat*: molten orange-to-white gradient + heat-wave shimmer; *Elemental Imbues*: auto-matched to active element; *Boss/State Banners*: slow tracking expansion + weathered gold styling; *Prompts*: clean diegetic cards).
- **VR-Safe Text Placement:** Render floating callouts in **world space** anchored near their source with smooth billboarding and depth-aware scaling; use a comfortable **spring-damped lazy-follow anchor** at natural focal distance for player-facing notifications.