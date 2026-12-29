using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR.Hands;

public class Player : MonoBehaviour
{
    public float walk = 3, look = .09f, swing = .0032f;
    public Sword sword; public Hand right, left; public bool lefty; public Forge forge; public Magic magic; public Vector3 Aiming => cam ? cam.forward : transform.forward;
    public Hand Arm => lefty ? left : right; public Hand Off => lefty ? right : left;
    public bool jogs = true, leans; public float bounce = 1.5f; public bool Running => jog > 0; public Vector3 Drift => speed; public float Pace => speed.magnitude / walk;
    public Vector2 Aim => want; public bool Vr { get; private set; } public bool Hands => left.tracked || right.tracked || Vr && !Desk || acted; [System.NonSerialized] public bool acted; public bool Desk { get; private set; } public Vector3 Head => cam ? cam.position : transform.position + Vector3.up * Eyes;

    const float Yard = 9.2f, Eyes = 1.65f;
    static readonly Vector2 Ready = new(.3f, .55f);

    Transform cam; TrackedPoseDriver driver; CharacterController feet; XRHandSubsystem hands; readonly List<XRHandSubsystem> found = new(); float yaw, pitch; Vector2 want = Ready, aim = Ready, flow, sway; Vector3 edge, speed; float stride; bool seen, looking, working, grip, drawn = true; Hand busy; float grabbed, lift, jog, dip, high; int beats; Vector3 heading, spot;

    void Start() => Ready_();
    public void Ready_()
    {
        if (feet) return; Hand.Eye = cam = Camera.main.transform; driver = cam.GetComponent<TrackedPoseDriver>(); yaw = transform.eulerAngles.y; edge = Vector3.down;
        feet = gameObject.AddComponent<CharacterController>(); feet.radius = .32f; feet.height = 1.7f; feet.center = new(0, .95f, 0); feet.stepOffset = 0; feet.slopeLimit = 0; feet.minMoveDistance = 0; feet.excludeLayers = ~(1 << Sword.Stops);
        sword.Jarred += v => { Arm.Jolt(v); if (sword.Both) Off.Jolt(v * .6f); }; sword.Struck += (hit, _, _) => { if (hit is Hit.Cut or Hit.Stab || !sword.Held || sword.Slack < .15f) return; if (hit != Hit.Clang) { flow *= .1f; want = Vector2.Lerp(want, aim, .5f); return; } Vector2 n = cam.InverseTransformDirection(sword.Against); n = n.sqrMagnitude > .01f ? n.normalized : -flow.normalized; float into = Mathf.Min(0, Vector2.Dot(flow, n)); flow = (flow - n * into) * Tuning.SlideKeep - n * (into * Tuning.Rebound); var ahead = want - aim; want = aim + (ahead - n * Mathf.Min(0, Vector2.Dot(ahead, n))) * .6f; };
    }

    [System.NonSerialized] public bool scripted;
    [System.NonSerialized] public bool paused; [System.NonSerialized] public float higher; public readonly Stature stature = new();
    public void Put(Hand h, Vector3 at, Vector3 forward, bool down, float higher) { spot = at + Vector3.up * higher; working = true; barrel = false; Work(h, down, Time.deltaTime, forward); h.Settle(Time.deltaTime); }
    public void Dunk(Hand h, Vector3 forward) { spot = new(8.4f, .85f, 2.9f); working = barrel = true; Work(h, true, Time.deltaTime, forward); h.Settle(Time.deltaTime); }

    void Update()
    {
        if (scripted) { if (!drawn) { var (at, angle) = Hip; sword.Sheathe(at, angle); } return; } float dt = Time.deltaTime; bool vr = InputSystem.GetDevice<XRHMD>() != null; Vr = vr; if (driver) driver.enabled = vr;
        if (vr && Pad.Emulator) Webcam.Listen("10.0.2.2"); if (Webcam.Live && Webcam.Hands != null) hands = Webcam.Hands; else if (hands is not { running: true } || hands == Webcam.Hands) { SubsystemManager.GetSubsystems(found); hands = found.Find(h => h.running && h != Webcam.Hands); }
        bool tracked = hands != null && (Real(lefty ? hands.leftHand : hands.rightHand) || Arm.Lingers); Desk = vr && Pad.Emulator && !tracked; var mouse = Desk ? null : Mouse.current; if (vr && Pad.Emulator) { Follow(dt); if (!paused) { Roam(dt); if (!Turned) Face(dt); } } clicks = Desk ? Pad.Click && !Pad.Over : mouse != null && mouse.leftButton.wasPressedThisFrame; Raw = Desk && Pad.Turn is { } aimed ? cam.parent.rotation * aimed * Vector3.forward : cam.forward; Settled(dt); bool button = !paused && !tracked && (Desk ? Pad.Left : mouse != null && mouse.leftButton.isPressed); var drag = Desk ? Chase() : mouse != null ? mouse.delta.ReadValue() : Vector2.zero; working = !tracked && !(rune && rune.On) && !(Desk && Game.Now.tutor && Game.Now.tutor.Wants == "slice") && Bench(out spot); if (Desk && dipping && !paused && forge.blank && forge.heat > 0 && (Vector3.Angle(Raw, pinnedBy) < .15f || Vector3.Angle(Point, dipAt - From) < 24)) { working = barrel = true; spot = dipAt; } else if (dipping = Desk && working && barrel) { dipAt = spot; pinnedBy = Raw; pinned = Vector3.zero; } else if (Desk && (working || letting > 0) && !barrel) { if (letting > 0 || pinned != Vector3.zero && Vector3.Angle(Raw, pinnedBy) < .15f) { spot = pinned; working = true; } else { pinned = spot; pinnedBy = Raw; } } else pinned = Vector3.zero; bool slash = button && !working && !(rune && rune.On) && sword.Held, brace = !paused && !tracked && (mouse != null && mouse.rightButton.isPressed || Desk && Arm.held && Arm.held == forge?.hammer); bool main = !drawn && Works(Arm.held);
        if (vr && !Pad.Emulator) { cam.parent.localPosition = new(cam.parent.localPosition.x, stature.Step(cam.localPosition, dt) + higher, cam.parent.localPosition.z); if (dt > 0) Leap(dt); Jog(dt); }

        if (!vr)
        {
            if (mouse != null && mouse.leftButton.wasPressedThisFrame) { looking = true; Cursor.lockState = CursorLockMode.Locked; }
            if (!slash && looking && !(rune && rune.On)) { yaw += drag.x * look; pitch = Mathf.Clamp(pitch - drag.y * look, -80, 80); }
            float pace = speed.magnitude / walk; stride += speed.magnitude * dt * 3.3f; float step = Mathf.Cos(stride * 2) * .5f - .5f, lean = Vector3.Dot(speed, cam.right) / walk;
            cam.SetPositionAndRotation(transform.position + Vector3.up * (Eyes + higher + step * .055f * pace) + Quaternion.Euler(0, yaw, 0) * Vector3.right * (Mathf.Sin(stride) * .028f * pace), Quaternion.Euler(pitch - step * .5f * pace, yaw, Mathf.Sin(stride) * -.5f * pace - lean * 1.2f)); sway = Vector2.Lerp(sway, slash ? Vector2.zero : Vector2.ClampMagnitude(drag * -.0016f, .05f), 1 - Mathf.Exp(-dt * 9));
        }
        if (!paused) Walk(dt);

        bool etch = !tracked && rune && rune.On, bond = etch || !tracked && forge && forge.Bonding; if (etch) Etch(button, drag); else if (bond) Tie(); if (bond) { } else if (hands != null && !Desk && Off.Track(Off.left ? hands.leftHand : hands.rightHand, cam.parent)) { } else if (!tracked && Off.call) Off.Place(Reach(Loose(new(Off.left ? -.13f : .13f, -.12f, .5f), Mathf.PI)), Quaternion.LookRotation(cam.up - cam.forward * .15f, -cam.forward), .06f); else if (!tracked && Casts) Cast(); else if (!tracked && main) Brace(brace && working && !barrel, dt); else if (!tracked && (working || Off.held)) Work(Off, button, dt); else Off.Place(Reach(Loose(new(-.25f - .05f * aim.x, -.24f - .03f * aim.y, .43f), Mathf.PI)), cam.rotation * Quaternion.Euler(-38, Off.left ? 22 : -22, Off.left ? 38 : -38), .55f);
        if (tracked) { hipFor = 0; putting = then = false; pull = 1; } else if (!paused) { if (Bare) hipFor = 0; if (hipFor > 0 && (hipFor -= dt) <= 0) { drawn = true; pull = 0; } if (!drawn) putting = false; pull = Mathf.MoveTowards(pull, putting ? 0 : 1, dt / .32f); if (putting && pull <= 0) { putting = false; drawn = false; pull = 1; if (then) { then = false; busy = Arm; Arm.grab = true; grabbed = Time.time; } } }
        brace_ = !vr && mouse != null && mouse.rightButton.wasPressedThisFrame && !working; if (!tracked && !paused) Keys(mouse); sword.live = tracked || slash || lunge is > .3f and < .75f; sword.Direct = tracked; sword.Allow = tracked || scripted ? null : natural ??= q => Gauntlet.ToSword(Arm.Within(cam, Arm.palm, Gauntlet.ForSword(q, Arm.left)), Arm.left);
        if (bond) seen = false; else if (hands != null && !Desk && Arm.Track(Arm.left ? hands.leftHand : hands.rightHand, cam.parent)) { if (drawn) { sword.Hold(Arm.palm, Gauntlet.ToSword(Arm.turn, Arm.left)); if (!seen) sword.Moved(); } seen = true; }
        else if (hipFor > 0 && !drawn) { var (at, angle) = Hip; Arm.Place(at, Gauntlet.ForSword(angle, Arm.left), hipFor > .06f ? .2f : 1); seen = false; }
        else if (main) { Work(Arm, button, dt); seen = false; } else if (!drawn && Off.held && Off.held == forge?.box) { Support(); seen = false; }
        else if (drawn || Arm.held) { MouseHand(drag * swing, slash, dt); if (seen) sword.Moved(); seen = false; }
        else if (sword.Coming) { Arm.Place(Reach(Loose(new(Arm.left ? -.2f : .2f, -.12f, .5f), 0)), Quaternion.LookRotation(cam.up - cam.forward * .15f, -cam.forward), .08f); seen = false; }
        else { Arm.Place(Reach(Loose(new((Arm.left ? -1 : 1) * .25f, -.24f, .43f), 0)), cam.rotation * Quaternion.Euler(-38, Arm.left ? 22 : -22, Arm.left ? 38 : -38), .55f); seen = false; }
        foreach (var h in new[] { left, right }) if (h.goal) Fetch(h); Arm.armed = drawn; left.Settle(dt); right.Settle(dt); Seek(Off, dt); Seek(Arm, dt); if (!paused) { Force(Off, dt); Hurl(dt); if (!drawn && !sword.Thrown) Force(Arm, dt); Hold(Arm); Hold(Off); } Mark(slash); if (!drawn) { var (at, angle) = Hip; sword.Sheathe(at, angle); } sword.Both = drawn && sword.Data is { length: > .27f } && Off.Fist && !Off.Full && (Off.palm - Arm.palm).magnitude < .30f;
    }

    float coating; public bool Coats => coating > 0; float CoatK => Mathf.SmoothStep(0, 1, Mathf.Min(coating / .22f, (1.7f - coating) / .22f));
    bool Casts => magic && !Off.held && !Off.call && !working && (magic.Acting || magic.Busy || coating > 0);
    public void Coat() { if (coating > 0) return; if (!magic.Busy && !magic.Acting) { magic.Pull(); return; } magic.Combine(() => { if (drawn && !working) coating = .001f; else magic.Smear(); }); }
    void Cast()
    {
        float s = Off.left ? -1 : 1; if (coating > 0) { float u = Mathf.SmoothStep(.06f, 1, Mathf.InverseLerp(.42f, 1.45f, coating)); var on = sword.Body.position + sword.Body.rotation * Vector3.Lerp(sword.hilt, sword.tip, u); Off.Place(Reach(cam.InverseTransformPoint(on + Vector3.up * .055f)), Quaternion.LookRotation(cam.forward + cam.right * (-.5f * s), Vector3.up), .18f); return; }
        magic.Perform(Time.deltaTime, out var at, out var fingers, out var facing, out var curl); Off.Place(Reach(Loose(at, Mathf.PI)), Quaternion.LookRotation(cam.TransformDirection(fingers), -cam.TransformDirection(facing)), curl);
    }

    void LateUpdate()
    {
        var a = Arm;
        foreach (var h in new[] { left, right }) { h.Ease(Time.deltaTime); if (h.held && h.held.shaft && !h.Hurting) h.glove.Wrap(h.held.thick, h.held.slant); if (!(h == Arm && drawn)) h.glove.transform.position += h.kick + h.snap; }
        Off.Recoil(Time.deltaTime); if (!drawn) Arm.Recoil(Time.deltaTime); if (drawn && !sword.Thrown) { sword.kick = a.kick; a.glove.Grip(a.palm + a.kick, sword.Drawn.Item2, sword.Thick); }
        foreach (var h in new[] { left, right }) { h.elbow = h.Elbow(cam); h.force = Mathf.MoveTowards(h.force, h.call || h == Arm && sword.Bent ? 1 : h.lifts > 0 ? h.lifts : h == forcing && aiming > .3f ? aiming : 0, Time.deltaTime * 5); if (h.force > .02f) { bool steers = h == Arm && sword.Bent; Effects.Now?.Glyph(0, h.palm + h.Facing * (steers ? .13f : h.foe != null ? .17f : .075f), h.Facing, Mathf.Clamp01(h.force), (steers ? .055f : .15f) * Mathf.SmoothStep(.4f, 1, h.force)); } h.glove.Forearm(h.elbow); h.glove.Upper(Hand.Shoulder(cam, h.left, h.glove.transform.position)); }
    }

    Vector3 Loose(Vector3 at, float half) { float p = speed.magnitude / walk; return at + new Vector3(sway.x + Mathf.Sin(stride + half) * .018f * p, sway.y + Mathf.Cos(stride * 2 + .7f) * .013f * p, 0); }

    Vector3 Reach(Vector3 at) { Vector3 eye = cam.position, way = cam.TransformPoint(at) - eye; return Physics.Raycast(eye, way, out var hit, way.magnitude + .1f, 1 << Sword.Stops) ? eye + way.normalized * Mathf.Max(hit.distance - .1f, .15f) : eye + way; }

    (Vector3, Quaternion) Hip { get { var f = Hand.Body(cam, false).face; var s = Vector3.Cross(Vector3.up, f) * (lefty ? 1 : -1); var bend = Vr && leans ? Vector3.ClampMagnitude(cam.parent.TransformVector(lean.Off), .5f) : Vector3.zero; float back = Eyes * .42f, down = Mathf.Sqrt(back * back - bend.sqrMagnitude), up = Mathf.SmoothStep(0, 1, offered); return (cam.position - bend + Vector3.down * Mathf.Min(Mathf.Lerp(down, .46f, up), Mathf.Max(.1f, cam.position.y - transform.position.y - .2f)) + s * Mathf.Lerp(.24f, -.38f, up) + f * (.30f * up), Quaternion.LookRotation(s, Vector3.Slerp(-f, Vector3.down, .45f))); } }

    public void Wield(SwordData d) { if (Arm.held) { Arm.held.Drop(default); Arm.held = null; } if (d != null) sword.Wear(d, Game.Now); else Game.Now.Plain(); Bare = false; drawn = true; Arm.armed = true; grip = false; if (!seen) sword.Hold(Arm.palm, sword.transform.rotation); }
    public bool Crossed
    {
        get
        {
            Vector2 Flat(Vector3 v) { v = cam.InverseTransformDirection(v - cam.position); var f = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized; var w = cam.TransformDirection(v); return new(Vector3.Dot(w, Vector3.Cross(Vector3.up, f)), Vector3.Dot(w, f)); }
            float Turn(Vector2 a, Vector2 b, Vector2 c) => (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
            Vector2 a = Flat(left.elbow), b = Flat(left.glove.transform.position), c = Flat(right.elbow), d = Flat(right.glove.transform.position); return Turn(a, b, c) * Turn(a, b, d) < 0 && Turn(c, d, a) * Turn(c, d, b) < 0;
        }
    }
    float offered, lying; bool homing;
    public bool NearHip => !Bare && (Arm.palm - Hip.Item1).magnitude < .42f;
    public void Unhand() { sword.Land(); drawn = false; Arm.armed = false; }
    public bool Bare { get => sword.Hidden; set => sword.Hidden = value; }
    public bool Armed => drawn;

    void Hurl(float dt)
    {
        var a = Arm; offered = Mathf.MoveTowards(offered, Vr && !drawn && !sword.Thrown && Game.Now.rounds.Fighting ? 1 : 0, dt * 2.5f); lying = sword.Thrown && !sword.Flying && !sword.Tossed ? lying + dt * (a.tracked && sword.Near(a.palm) < .8f ? .3f : 1) : 0; if (lying > (Game.Now.rounds.Fighting ? 3 : 1.2f)) { lying = 0; homing = true; sword.Back(); } if (!sword.Thrown) homing = false; if (homing) { sword.Home(Hip.Item1); if (sword.Here && !drawn) { homing = false; sword.Land(); Sounds.Now?.Play("sheathe", Hip.Item1); } return; }
        sword.Home(sword.Thrown && !a.tracked ? cam.TransformPoint(a.left ? -.2f : .2f, -.12f, .5f) : a.palm + a.Facing * .1f);
        if (sword.Thrown && a.tracked && Bends(a, dt)) { calling = 0; if (glows) { glows = false; sword.Light(null); } return; }
        if (sword.Thrown) { if (sword.Here && !a.tracked) { drawn = true; } bool aims = !sword.Coming && !sword.Tossed && (a.tracked ? !a.Fist && !a.held && !On(a).near && (Game.Now.rounds.Fighting ? !a.Unseen && a.Curl4 < .4f && a.speed.magnitude < 1 && (a.palm - Hand.Shoulder(cam, a.left)).magnitude > .38f && Vector3.Angle(a.Facing, sword.Middle - a.palm) < 50 && Vector3.Angle(cam.forward, sword.Middle - cam.position) < 45 : Means(a, sword.Middle, 30) && Vector3.Angle(a.Facing, sword.Middle - a.palm) < 42 && Vector3.Angle(cam.forward, sword.Middle - cam.position) < 30) : Vector3.Angle(Point, sword.Middle - cam.position) < 14); if (aims != glows) { glows = aims; sword.Light(aims ? Game.Now.haloMat : null); } if (aims) aimedAt = Time.time; calling = aims ? calling + dt : 0; if (a.tracked && calling > (Game.Now.rounds.Fighting ? .35f : .7f)) sword.Back(); return; }
        calling = 0; if (glows) { glows = false; sword.Light(null); } if (!drawn || !a.tracked) { open = fast = 0; backFor = 9; return; } var face = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized; float z = Vector3.Dot(a.palm - cam.position, face), ahead = Vector3.Dot(a.speed, cam.forward); backFor += dt; if (backFor > .7f || z < backMost) { backMost = z; backFor = 0; }
        var swipe = a.Swipe; float toward = Vector3.Dot(swipe, cam.forward); if (toward > Tuning.ThrowLeast && toward > swipe.magnitude * .6f && (fast <= 0 || swipe.sqrMagnitude > snap.sqrMagnitude)) { snap = swipe; fast = .18f; wound = z - backMost > .22f && backMost < .24f && ahead > 0; } else fast -= dt; open = a.Curl4 < .3f ? open + dt : 0; if (open <= .04f) return;
        var v = a.Flick - Drift; float ahead_ = Vector3.Dot(v, face); if (Game.Now.crescent.Try(a)) { sword.Float(Drift); if (!sword.Thrown) return; drawn = false; Arm.armed = false; open = fast = 0; return; } if (v.y > .9f && v.y > ahead_ * 1.1f) { Toss(Vector3.ClampMagnitude(v, 4.2f) + Drift, a.Twist, false); return; }
        if (fast > 0) { Throw(snap, wound); return; } if (!NearHip && v.magnitude < 1.7f && Vector3.ProjectOnPlane(a.Twist, sword.Body.rotation * Vector3.up).magnitude > 4.5f) Toss(Drift, a.Twist, true);
    }
    void Toss(Vector3 v, Vector3 twist, bool around) { sword.Toss(v, twist, around); if (!sword.Thrown) return; drawn = false; Arm.armed = false; open = fast = 0; Sounds.Now?.Play("toss", sword.Middle, around ? .8f : .6f); Game.Now.tutor.Hear("toss", 1); }
    float aimedAt = -9, thrownAt = -9, bendFar, bendReach; int taughtBend;
    bool Bends(Hand a, float dt)
    {
        var from = Hand.Shoulder(cam, a.left); var way = a.palm - from; float reach = way.magnitude; way /= Mathf.Max(reach, .01f); var mage = Game.Now.magic;
        if (!sword.Bent)
        {
            if (sword.Flying && !sword.Coming && taughtBend < 2 && Time.time < thrownAt + .1f && !Game.Now.tutor.Running) { taughtBend++; thrownAt = Time.time - .11f; Hint.Say("Close your fist to steer the flying sword", 3); }
            float far = (sword.Middle - a.palm).magnitude; if (!a.Shut || sword.Tossed || a.Full || a.Hurting || far < .5f || reach < .30f || a.speed.magnitude > 2.6f || !(sword.Coming || Time.time < thrownAt + 1.4f || Time.time < aimedAt + .35f)) return false; if (!mage.Endless && mage.charge < .06f) { Sounds.Now?.Play("empty", a.palm); return false; }
            bendFar = Mathf.Clamp((sword.Middle - from).magnitude, 1.5f, 8); bendReach = Mathf.Max(reach, .3f); sword.Bend(); a.Used(); Sounds.Now?.Play("bend", sword.Middle); Effects.Now?.Burst(sword.Middle, new(2.6f, 1.9f, 1.0f), 14, 1.2f, .004f, .2f); Game.Now.tutor.Hear("bend", 1);
        }
        if (!mage.Endless) mage.charge = Mathf.Max(0, mage.charge - dt * Tuning.BendCost); if (!a.Fist || a.Hurting || paused || a.Unseen || Game.Now.rounds.health <= 0 || !mage.Endless && mage.charge <= 0) { sword.Back(); Sounds.Now?.Play("unbend", sword.Middle, .7f); return true; }
        float k = Mathf.Clamp(reach / bendReach, .55f, 1.4f), want = Mathf.Clamp(bendFar * k * k, 1.2f, 8.5f), best = 18; way = (way + (a.palm - cam.position).normalized).normalized; var level = Vector3.zero;
        foreach (var e in Game.Now.rounds.Alive) if (e && e.Alive) { var to = e.Chest - from; float off = Vector3.Angle(Vector3.ProjectOnPlane(to, Vector3.up), Vector3.ProjectOnPlane(way, Vector3.up)); if (off < best && Mathf.Abs(to.magnitude - want) < 2.6f && Vector3.Angle(to, way) < 30) { best = off; want = to.magnitude; level = to.normalized; } }
        if (level != Vector3.zero) { way.y = Mathf.Lerp(way.y, level.y, .75f * Mathf.InverseLerp(18, 9, best)); way.Normalize(); }
        bendNow = bendNow <= 0 ? want : Mathf.MoveTowards(bendNow, want, dt * 16); var at = from + way * bendNow + Vector3.ClampMagnitude((a.speed - Drift) * (.10f * bendNow / bendReach), 1.6f); at.y = Mathf.Clamp(at.y, .45f, 4); sword.Lead(at, from); return true;
    }
    float bendNow;
    float extend = .5f, rolled, wind, snapping, armed; Vector3 from; bool called;
    System.Func<Quaternion, Quaternion> natural; bool wound; float calling, open, fast, backMost, backFor = 9; Vector3 snap; bool glows;
    public void Throw(Vector3 way, bool full = true)
    {
        float quick = Mathf.Lerp(Tuning.ThrowWeak, Tuning.ThrowMost, Mathf.Pow(Mathf.InverseLerp(Tuning.ThrowLeast, Tuning.ThrowFull, way.magnitude), Tuning.ThrowCurve)); if (!full) quick = Mathf.Min(quick, Tuning.LooseMost); bool weak = quick < 5; way.Normalize(); float best = 9; var aim = way; float far = Physics.SphereCast(sword.Middle, .3f, way, out var wall, 14, 1 << Sword.Stops, QueryTriggerInteraction.Ignore) ? wall.distance + .3f : 8; if (way.y < -.05f) far = Mathf.Min(far, sword.Middle.y / -way.y); if (!weak) foreach (var e in Game.Now.rounds.Alive) if (e && e.Alive) { var to = e.Chest - sword.Middle; float off = Vector3.Angle(way, to); if (off < best && to.magnitude < 12) { best = off; aim = to.normalized; far = to.magnitude; } } sword.Throw(aim * quick + Vector3.up * (weak ? 0 : Mathf.Min(.3f + 4.9f * far / quick, 4)), far); if (!sword.Thrown) return; drawn = false; Arm.armed = false; open = fast = bendNow = 0; thrownAt = Time.time; Sounds.Now?.Play("throw", sword.Middle); Game.Now.tutor.Hear("throw", 1);
    }

    class Pick { public Item item; public bool near, table; public float age, off; public bool Any => item || table; public bool Shown => Any && age > (near ? 0 : item && (item.tool || item.kind == "Sword") && !item.guided ? .35f : .1f); }
    readonly Pick[] picks = { new(), new() }; Pick On(Hand h) => picks[h.left ? 0 : 1]; Magic Mage(Hand h) => magic && magic.other && h == Arm ? magic.other : magic; public Item Aimed(Hand h) => On(h).Shown ? On(h).item : null; public bool AtTable(Hand h) => On(h).table;
    bool Reaches(Hand h) => h.call || On(h).near;

    public void Seek(Hand h, float dt)
    {
        var k = On(h); bool free = h.tracked && !h.Full && !h.call && !h.Hurting && !(h == Arm && (drawn || sword.Thrown && !homing && (sword.Bent || sword.Tossed || sword.Near(h.palm) < .32f))) && !paused && !(rune && rune.On) && !(Mage(h) is { } mage && mage.Rested < .5f);
        if (!free) { k.item = null; k.near = k.table = h.eager = false; k.age = 0; return; } if (h.Unseen || h.Fist && h.Grips && !Item.All.Exists(i => i.Aloft)) return; Item best = null; bool table = false, near = false; float least = 999; var at = h.palm + h.Facing * .03f;
        foreach (var i in Item.All)
        {
            if (i.by != null || i.on || i.called != null || (i.transform.position - at).sqrMagnitude > 1) continue; bool aloft = i.Aloft; float d = i.Gap(at); if (aloft) d = Mathf.Min(d, i.Gap(at - i.Going * .035f)); if (d > (aloft ? .27f : i.guided ? .30f : i.tool ? .14f : .22f)) continue; if (!aloft && Behind(h, i)) continue;
            float s = d - (i.guided || aloft ? .15f : 0) + (i.tool ? .04f : 0) - (i == k.item ? .02f : 0); if (s < least) { least = s; best = i; near = true; }
        }
        if (forge && forge.FarFrom(h.palm) is var gap && gap < forge.Room && Vector3.Dot(h.Facing, forge.top.up) < .35f && gap - (forge.Done ? .13f : 0) < least) { best = null; table = near = true; }
        if (!near && !Running && !Game.Now.rounds.Fighting && h.speed.magnitude < 1.2f && (h.palm - cam.position).magnitude > .33f) foreach (var i in Item.All) if (i.by == null && Callable(i) && Miss(h, i) is var m && m - (i == k.item ? 2 : 0) is var s && m < 90 && s < least) { least = s; best = i; }
        k.age = best == k.item && table == k.table && (best || table) ? k.age + dt : 0; k.item = best; k.table = table; k.near = near; h.eager = k.Shown || Game.Now.grapple.Within(h);
    }
    static bool Behind(Hand h, Item i) { var to = i.Nearest(h.palm) - h.palm; if (to.magnitude < .014f) to = i.Middle - h.palm; return to.magnitude > .01f && Vector3.Dot(to.normalized, h.Facing) < -.12f; }
    float Miss(Hand h, Item i)
    {
        var to = i.Middle - h.palm; float far = to.magnitude; if (far < .15f || far > 6) return 999; var v = cam.InverseTransformDirection((i.Middle - cam.position).normalized); if (v.z < .1f) return 999; float side = Mathf.Abs(Mathf.Asin(v.x)) * Mathf.Rad2Deg, up = Mathf.Asin(v.y) * Mathf.Rad2Deg; if (side > 20 || up > 26 || up < -52) return 999;
        float eye = Vector3.Angle(h.palm - cam.position, i.Middle - cam.position), face = 5 + Vector3.Angle(h.Facing, to), arm = 5 + Vector3.Angle(h.palm - Hand.Shoulder(cam, h.left), to), ray = Mathf.Min(eye, face, 5 + Vector3.Angle(h.Fingers, to), arm); return ray > 20 ? 999 : ray * .1f + Mathf.Min(arm, 40) * .45f + Mathf.Min(eye, 40) * .05f + Mathf.Min(face, 40) * .08f + .35f * (side + .45f * Mathf.Abs(up)) + far * 1.5f - (i.guided ? 14 : 0);
    }

    void Mark(bool slash)
    {
        var i = Off.call ? Off.call : Arm.call ? Arm.call : null; if (!i && !paused) foreach (var h in new[] { Off, Arm }) if (!i && h.tracked && Aimed(h) is { } near && (On(h).near || Means(h, near))) i = near; if (!i && !Off.tracked && !slash && !paused && !Off.held && !Arm.held && Pointed() is { } far && (far.transform.position - cam.position).magnitude > 1.3f && Callable(far)) i = far; if (forge) forge.Light(On(left).table && left.tracked || On(right).table && right.tracked); if (i == lit) return; if (lit) lit.Light(null); lit = i; if (lit) lit.Light(Game.Now.haloMat);
    }
    Item lit;

    public void Force(Hand h, float dt)
    {
        if (h.call) { var c = h.call; var to = c.transform.position - h.palm; bool keep = !h.Hurting && !h.held && (!h.tracked || h.Fist || h.Unseen || to.magnitude < .3f || Vector3.Angle(h.Facing, to) < 100); if (!keep) c.Uncall(); else if (h.tracked && h.Fist && to.magnitude < .32f) Catch(h); else if (!h.tracked && to.magnitude < .2f) { busy = h; h.grab = true; grabbed = Time.time; } return; }
        var k = On(h); bool means = k.item && h.foe == null && !k.near && !h.Fist && !h.armed && Means(h, k.item), mine = forcing == h && wanted; if (!means && !h.Unseen) h.pulled = false;
        if (!means || h.pulled) { if (mine && (lapse += dt) > .25f) { wanted = null; aiming = 0; } return; } lapse = 0; if (k.item != wanted || forcing != h) { wanted = k.item; forcing = h; aiming = 0; } if ((aiming += dt) < .9f) return; aiming = 0; wanted = null; h.pulled = true; Pull(k.item, h);
    }
    public float Rested(Hand h) => Mage(h) is { } mage ? mage.Rested : 9; public Transform Eye => cam;
    bool Means(Hand h, Item i) => Means(h, i.Middle, 20); public bool Means(Hand h, Vector3 at, float wide) => !h.Unseen && h.Curl4 < .27f && h.speed.magnitude < .3f && (h.palm - Hand.Shoulder(cam, h.left)).magnitude > .46f && Vector3.Dot(h.Facing, (at - h.palm).normalized) > .45f && Mathf.Min(Toward(h, at), 4 + Vector3.Angle(h.palm - Hand.Shoulder(cam, h.left), at - h.palm)) < wide;
    public float Toward(Hand h, Vector3 at) => Mathf.Min(Vector3.Angle(h.Facing, at - h.palm), Vector3.Angle(h.palm - cam.position, at - cam.position));
    Item wanted; Hand forcing; float aiming, lapse; bool Callable(Item i) => i.called == null && !i.on && Time.time > i.free + .6f && !(forge && i == forge.blank && forge.heat > 0);
    void Pull(Item i, Hand h) { i.Call(h); h.Used(); Sounds.Now?.Play("pull", i.transform.position); Effects.Now?.Burst(i.transform.position, new(1.1f, .7f, 2.6f), 10, .7f, .004f, 0); }
    void Catch(Hand h) { var c = h.call; if (c.Refuse != null && c.Refuse(h)) c.Uncall(); else if (c.kind == "Sword") { c.Uncall(); forge.Equip(c); } else c.Take(h); h.Used(); }

    void Hold(Hand h)
    {
        if (h == Arm && drawn && h.tracked && !h.Fist && !h.Opened) { if ((loosened += Time.deltaTime) > .3f) { loosened = 0; drawn = false; } return; } if (h == Arm) loosened = 0;
        if (h.Opened) { if (h.held) { var i = h.held; h.held = null; i.Drop(h.speed * 1.3f); if (h == Arm && resume && !h.tracked) { hipFor = .22f; resume = false; } } else if (h == Arm && drawn && h.tracked) drawn = false; return; } if (h == Arm && sword.Bent) return; if (h == Arm && sword.Thrown && !h.held && (h.Shut || h.Grips && h.tracked && (sword.Coming || sword.Tossed)) && !homing && (sword.Here || sword.Tossed && h.tracked && sword.Caught(h.palm) || h.tracked && !sword.Flying && !sword.Tossed && sword.Near(h.palm) < .32f && !sword.Behind(h))) { if (sword.Tossed || sword.Coming) { Sounds.Now?.Play("catch", h.palm, .9f); h.Used(); } drawn = true; return; }
        if (!h.Grips || h.Full || h.goal || h.Hurting || h == Arm && drawn) return; if (h.call) { Catch(h); return; }
        if (h.tracked)
        {
            if (Game.Now.grapple.Grab(h)) { h.Used(); return; } var k = On(h); if (k.near && k.table && forge.Grab(h, false)) { h.Used(); return; } if (k.near && k.item) { var i = k.item; if (i.by != null || i.Refuse != null && i.Refuse(h)) return; h.Used(); Get(h, i); return; }
            if (k.Shown && k.item && k.item.by == null && !Running && !(Mage(h) is { } busy_ && busy_.Rested < .7f)) { var i = k.item; k.item = null; Pull(i, h); return; } if (h == Arm && !Bare && !sword.Thrown && (h.palm - Hip.Item1).magnitude < .30f) { drawn = true; h.Used(); return; } if (Mage(h) is { } mage && mage.Rested < .7f) return; if (magic && magic.Pull(h)) { h.Used(); return; } return;
        }
        if (magic && magic.Pull(h) || forge && !Aimed_() && !(h == Arm && Works(Pointed())) && forge.Grab(h, true)) return; var got = Pointed(); if (!got || got.Refuse != null && got.Refuse(h)) return; h.goal = got; h.goalAt = Time.time;
    }
    void Get(Hand h, Item got) { if (got.kind == "Sword") forge.Equip(got); else got.Take(h); }
    void Fetch(Hand h)
    {
        var i = h.goal; i.Near(h); float t = (Time.time - h.goalAt) / .30f; if (h.tracked || i.by != null || paused) { h.goal = null; return; } var s = Hand.Shoulder(cam, h.left); var at = s + Vector3.ClampMagnitude(i.transform.TransformPoint(i.grip) - s, .80f); var way = (at - s).normalized;
        h.Place(at, i.shaft ? Quaternion.LookRotation(Vector3.ProjectOnPlane(way, Vector3.up) + Vector3.down * .2f) : Quaternion.LookRotation(way), t < .7f ? .12f : .85f); if (t >= 1) { h.goal = null; Get(h, i); }
    }

    bool Works(Item i) => i && forge && (i == forge.hammer || i == forge.knife); bool resume, putting, then; float braced, pull = 1, hipFor;
    public void Brace(bool on, float dt, Vector3 forward = default)
    {
        var h = Off; bool can = forge.Rest(forge.top.position + Side * (h.left ? -1 : 1) - forge.top.position, out var at, out bool tong); on &= can; var f = forward != default ? forward : Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized; var side = Vector3.Cross(Vector3.up, f) * (h.left ? -1 : 1);
        if (on && tong && !h.held && forge.tongs.by == null) forge.tongs.Take(h); else if ((!on || !tong) && h.held == forge.tongs) forge.tongs.Drop(default); braced = Mathf.MoveTowards(braced, on ? 1 : 0, dt * 6); float k = Mathf.SmoothStep(0, 1, braced);
        var rest = Reach(Loose(new(h.left ? -.25f : .25f, -.24f, .43f), Mathf.PI)); var calm = cam.rotation * Quaternion.Euler(-38, h.left ? 22 : -22, h.left ? 38 : -38); if (!can) { h.Place(rest, calm, .55f); return; }
        Vector3 to; Quaternion turn; float curl; if (tong) { var hand = at + side * .16f - f * .20f + Vector3.up * .13f; var shaft = (at + Vector3.up * .01f - hand).normalized; to = at + Vector3.up * .01f - shaft * .29f; turn = Gauntlet.ForSword(Quaternion.LookRotation(Vector3.Cross(Vector3.down, shaft).normalized, shaft), h.left, forge.tongs.slant); curl = .9f; }
        else { to = at + Vector3.up * .036f; turn = Quaternion.LookRotation(Vector3.Slerp(f, -side, .45f)); curl = .42f; }
        h.Place(Vector3.Lerp(rest, to, k), Quaternion.Slerp(calm, turn, k), Mathf.Lerp(.55f, curl, k));
    }
    Vector3 Side => Vector3.Cross(Vector3.up, Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized);
    Quaternion Carry(Hand h, Quaternion q)
    {
        var level = Quaternion.LookRotation(Vector3.ProjectOnPlane(q * Vector3.right, Vector3.up).normalized) * Quaternion.Euler(0, -90, 0); float tip = Mathf.Min(Quaternion.Angle(level, q), Tuning.PourWrist); var way = level * Quaternion.Euler(tip, 0, 0) * Vector3.forward; return Gauntlet.ForSword(Quaternion.LookRotation(Vector3.Cross(level * Quaternion.Euler(tip, 0, 0) * Vector3.down, way), way), h.left);
    }
    public void Support()
    {
        var h = Arm; var b = forge.box; if (b.by == null || b.set is not { } q) return; h.Place(b.by.palm - q * new Vector3(2 * b.grip.x, 0, 0) * b.transform.localScale.x, Carry(h, q), .9f);
    }

    void Keys(Mouse mouse)
    {
        if (Keyboard.current == null && !Desk) return; if (Choose()) return; bool stuff = Off.held && !Arm.held && !Off.held.tool && Off.held != forge?.box && Off.held != forge?.blank && Off.held != forge?.handle, grabs = Binds.Down(Act.Grab) || Desk && clicks && !(forge && forge.Bonding) && (stuff && working || !drawn && !Off.held && !Arm.held && !Off.call && !Off.goal && !Arm.goal && !Off.grab && !Arm.grab && !putting && hipFor <= 0 && (Pointed() || working)); if (letting > 0) { grabs = (letting -= Time.deltaTime) <= 0 && Off.held; } else if (grabs && Desk && stuff && working) { grabs = false; letting = .32f; } if (sword.Thrown) { if (Binds.Down(Act.Hurl) || glows && grabs) { sword.Back(); called = true; return; } } else if (Binds.Down(Act.Sheathe) && !Arm.held) { if (drawn) putting = !putting; else { hipFor = .22f; } } 
        if (grabs && Off.call) Off.call.Uncall(); else if (grabs && !Off.held && !Arm.held && Pointed() is { } far && (far.transform.position - cam.position).magnitude > 1.3f && Callable(far)) Pull(far, Off);
        else if (grabs) { bool takes = !Arm.held && !Off.held && Works(Pointed()); if (takes) { resume = drawn; if (drawn) { putting = then = true; return; } } busy = takes || Works(Arm.held) || Arm.held && Pointed() == null ? Arm : Off.held && !Arm.held && forge && Pairs(Off.held, Pointed()) ? Arm : Off; if (busy == Arm) drawn = false; if (Desk && busy.held && busy.held.tool && busy.held != forge?.handle && busy.held != forge?.blank) { var tool = busy.held; tool.Drop(default); busy.held = null; busy.grab = false; tool.Home(); if (busy == Arm && resume) { hipFor = .22f; resume = false; } return; } if (busy.held && !busy.grab) { busy.held.Drop(default); busy.held = null; return; } busy.grab = !busy.grab; grabbed = Time.time; }
        if (magic) { if (Binds.Down(Act.Fire)) magic.Ask(Elements.Fire); if (Binds.Down(Act.Wind)) magic.Ask(Elements.Wind); if (Binds.Down(Act.Water)) magic.Ask(Elements.Water); if (Binds.Down(Act.Stone)) magic.Ask(Elements.Stone); if (rune && Binds.Down(Act.Rune)) rune.Toggle(); if (Binds.Down(Act.Cancel)) { if (rune && rune.On) rune.Wipe(); else magic.Fold(); } if (Binds.Down(Act.Throw)) magic.Throw(); if (Binds.Down(Act.Combine)) magic.Combine(); if (Binds.Down(Act.Wave)) magic.Sweep(); if (Binds.Down(Act.Smear)) Coat(); }
        foreach (var h in new[] { left, right }) if (h.grab && !h.held && !h.goal && Time.time > grabbed + .15f) h.grab = false;
        if (mouse != null && working && forge.Clamped) forge.Turn(mouse.scroll.ReadValue().y * 12);
    }
    bool Pairs(Item a, Item b) => a && b && a != b && (a == forge.handle && (b == forge.blank || b.kind.StartsWith("Guard")) || b == forge.handle && (a == forge.blank || a.kind.StartsWith("Guard")));
    bool Choose()
    {
        if (!Desk || !clicks || !forge || forge.Bonding || letting > 0 || Off.goal || Arm.goal || Off.call || Arm.held || drawn && (!working || Game.Now.rounds.Fighting)) return false; bool wood = forge.Clamped && working && forge.OnWood(forge.top.InverseTransformPoint(spot)); var t = wood ? null : Aimed_(); Hand h = Off; if (Off.held) { if (wood ? Off.held != forge.blank : !Pairs(Off.held, t)) return false; h = Arm; } else if (t && Works(t)) h = Arm;
        if (t && t == forge.blank && t.Refuse != null && t.Refuse(h)) return true; if (t) { h.goal = t; h.goalAt = Time.time; } else if (wood) forge.TakeHandle(h); else return false; h.grab = true; grabbed = Time.time; if (h == Arm) { resume = drawn; drawn = false; } return true;
    }
    Item Aimed_() { if (!Desk || !forge) return null; Item best = null; float near = 3; foreach (var i in new[] { forge.hammer, forge.knife, forge.tongs, forge.box, forge.blank, forge.handle, forge.guards[0], forge.guards[1], forge.guards[2] }) if (i && i.by == null && (!i.on || i == forge.blank) && i.GetComponentInChildren<Renderer>() is { } r) { var m = r.transform; float size = m.lossyScale.x; var b = r.localBounds; b.Expand(.03f / size); if (b.IntersectRay(new Ray(m.InverseTransformPoint(From), m.InverseTransformDirection(Point)), out float d) && d * size < near) { near = d * size; best = i; } } return best; }
    Item Pointed() => Aimed_() is { } tool ? tool : Item.Reach(From, Point, 10, Desk ? 7 : 12);

    bool barrel; bool Bench(out Vector3 at) { at = default; barrel = false; return forge && !sword.live && forge.Aim(new Ray(From, Point), out at, out barrel) || forge && (Off.held || !drawn || (forge.top.position - cam.position).magnitude < 1.9f) && forge.Aim(new Ray(From, Point), out at, out barrel); }

    [System.NonSerialized] public Rune rune;
    void Etch(bool down, Vector2 drag)
    {
        var f = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized; var r = Vector3.Cross(Vector3.up, f); float s = Arm.left ? 1 : -1; var axis = (r * s + Vector3.up * .22f).normalized; var face = (f * .9f - Vector3.up * .35f).normalized; var hold = Quaternion.LookRotation(Vector3.ProjectOnPlane(face, axis), axis); var at = cam.position + f * .50f - r * (s * Mathf.Clamp(sword.tip.y * .5f, .2f, .42f)) + Vector3.down * .24f;
        Arm.Place(at, Gauntlet.ForSword(hold, Arm.left), 1); sword.Hold(Arm.palm, hold); if (Desk) rune.Aim(new Ray(From, Point), down); else rune.Move(rune.At + new Vector2(0, drag.x * s * .0009f) + new Vector2(drag.y * -s * .0009f, 0), down);
        var on = rune.World(rune.At); var toward = -face; Off.Place(on + toward * .11f - Vector3.up * .05f, Quaternion.LookRotation((on - (on + toward * .11f - Vector3.up * .05f)).normalized, toward), new[] { .5f, .05f, .9f, .9f, .9f });
    }
    public void Tie()
    {
        Hand a = forge.Blade, b = forge.Shaft; var f = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized; var r = Vector3.Cross(Vector3.up, f) * (a.left ? -1 : 1); var axis = (Vector3.up * .55f + r * .85f + f * .12f).normalized; var low = cam.position + f * .46f + Vector3.down * .33f - r * .14f; var hold = Quaternion.LookRotation(Vector3.Cross(r, axis), axis); forge.Lean(axis); b.Place(low, Gauntlet.ForSword(hold, b.left), .95f); a.Place(low + axis * (.085f + .07f + forge.Gap), Gauntlet.ForSword(hold, a.left), .85f);
    }
    float dunk, lunge; bool brace_;
    void Aimed(Hand h, Vector3 at, Quaternion hold, float slant, float reach, float curl)
    {
        var turn = Gauntlet.ForSword(hold, h.left, slant); var to = at; for (int k = 0; k < 4; k++) to = at - (Gauntlet.ToSword(h.Within(cam, to, turn), h.left, slant) * Vector3.up - hold * Vector3.up) * reach; h.Place(to, turn, curl);
    }
    void Work(Hand h, bool down, float dt, Vector3 forward = default)
    {
        if (!working || !barrel) dunk = 0;
        if (working) { var gap = Vector3.ProjectOnPlane(spot - Hand.Shoulder(cam, h.left), Vector3.up); strides = gap.magnitude > 1.5f || strides && gap.magnitude > .68f; float reach = barrel ? .48f : Desk && !strides ? 9 : .66f; if (gap.magnitude > reach) Step(gap.normalized * Mathf.Min(dt * 1.8f, gap.magnitude - reach)); }
        var f = forward != default ? forward : Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized; var i = h.held; lift = Mathf.MoveTowards(lift, down ? 0 : 1, dt * (i == forge.hammer ? down ? 14 : 5 : i == forge.box ? 2.6f : 7)); if (i == forge.box) { i.set = Quaternion.LookRotation(f) * Quaternion.Euler(working && !barrel ? Mathf.SmoothStep(Tuning.PourTilt, 0, lift) : 0, 0, 0); if (!working) { h.Place(cam.position + f * .46f + Vector3.down * .42f + i.set.Value * i.grip * i.transform.localScale.x, Carry(h, i.set.Value), .9f); return; } } if (!working) { h.Place(Reach(Loose(new(h.left ? -.24f : .24f, -.20f, .46f), Mathf.PI)), i && i.shaft ? Gauntlet.ForSword(Quaternion.LookRotation(Vector3.Cross(Vector3.down, cam.forward + Vector3.up * .8f), cam.forward + Vector3.up * .8f), h.left) : cam.rotation * Quaternion.Euler(-10, 0, 0), i ? .85f : .55f); return; }
        if (barrel) { dunk = Mathf.MoveTowards(dunk, 1, dt * 1.5f); float lifts = 1 - Mathf.SmoothStep(0, 1, dunk); h.Place(spot + Vector3.up * (forge.Deep(i) + lifts * Mathf.Min(forge.Long + .08f, .62f)) - f * .03f, Gauntlet.ForSword(Quaternion.LookRotation(f, Vector3.down), h.left), .9f); return; }
        if (i == forge.hammer)
        {
            var g = Quaternion.AngleAxis(h.left ? 28 : -28, Vector3.up) * f; float up = Mathf.SmoothStep(0, 1, lift); var up2 = Quaternion.AngleAxis(-78 * up, Vector3.Cross(Vector3.up, g)); var shaft = up2 * g; var hold = Quaternion.LookRotation(Vector3.Cross(up2 * Vector3.down, shaft), shaft); Aimed(h, spot + Vector3.up * (.080f + .17f * up) - g * (.265f - .03f * up), hold, i.slant, .265f * (1 - up), 1); return;
        }
        if (i && i.shaft) { var edge = Vector3.down; var hold = Quaternion.LookRotation(Vector3.Cross(edge, f), f); float reach = i == forge.knife ? .1f : i == forge.tongs ? .31f : -.05f, up = i == forge.knife ? -.004f + .07f * lift : .03f + .2f * lift; Aimed(h, spot + Vector3.up * up - f * reach, hold, i.slant, reach, .95f); return; }
        if (i == forge.box) { var q = i.set.Value; h.Place(spot + Vector3.up * (.075f + .10f * lift) + q * (i.grip - new Vector3(0, .315f, .33f)) * i.transform.localScale.x, Carry(h, q), .9f); return; }
        if (i) { h.Place(spot + Vector3.up * (.04f + .12f * lift), Quaternion.LookRotation(f), .8f); return; }
        var turn = Quaternion.LookRotation(f) * Quaternion.Euler(28, 0, 0); h.Place(spot + turn * (Quaternion.Inverse(h.turn) * (h.palm - h.points[10])) + Vector3.up * (.004f + .07f * lift), turn, .12f);
    }

    bool clicks, strides; float letting; Vector3 pinned, pinnedBy, dipAt; bool dipping; Vector3 headWas; public bool Clicks => clicks; public Vector3 From => Desk ? cam.position - cam.right * .032f : cam.position;
    public void Tilt(float down) => pitch = down;
    public void Turn(float across, float up) { var eye = cam.position; cam.parent.RotateAround(eye, Vector3.up, across); float now = Mathf.Asin(Mathf.Clamp(cam.forward.y, -1, 1)) * Mathf.Rad2Deg; up = Mathf.Clamp(now + up, -75, 60) - now; cam.parent.RotateAround(eye, cam.right, -up); }
    public Vector3 Point { get; private set; } = Vector3.forward; public Vector3 Raw { get; private set; } = Vector3.forward; Vector3 rest = Vector3.forward, rawWas = Vector3.forward; float calm;
    void Settled(float dt) { if (!Desk) { Point = rest = Raw; return; } calm = Vector3.Angle(Raw, rawWas) < 50 * dt ? calm + dt : 0; rawWas = Raw; if (!paused && Bar.Over(this)) { Point = rest; return; } Point = Raw; if (calm > .12f || Pad.Left && calm > .03f) rest = Raw; }
    static bool Real(XRHand h) => h.isTracked && h.GetJoint(XRHandJointID.Palm).TryGetPose(out _) && h.GetJoint(XRHandJointID.IndexTip).TryGetPose(out _);
    Vector2 Chase() { var p = cam.InverseTransformDirection(Point); return (new Vector2(Mathf.Clamp(Mathf.Atan2(p.x, p.z) / .62f, -1, 1), Mathf.Clamp(Mathf.Asin(Mathf.Clamp(p.y, -1, 1)) / .48f + .1f, -1, 1)) - want) / swing; }
    bool facing;
    void Face(float dt)
    {
        Enemy foe = null; float best = 16; var ahead = Vector3.ProjectOnPlane(cam.forward, Vector3.up); if (Game.Now.rounds.Fighting) foreach (var e in Game.Now.rounds.Alive) if (e && e.Alive) { float d = Vector3.ProjectOnPlane(e.transform.position - cam.position, Vector3.up).sqrMagnitude; if (d < best) { best = d; foe = e; } }
        float off = foe ? Vector3.SignedAngle(ahead, Vector3.ProjectOnPlane(foe.transform.position - cam.position, Vector3.up), Vector3.up) : 0; facing = Mathf.Abs(off) > (facing ? 8 : 32); if (facing) Turn(Mathf.Clamp(off, -200 * dt, 200 * dt), 0);
    }
    void Follow(float dt)
    {
        var head = cam.localPosition; var moved = cam.parent.TransformVector(head - headWas); moved.y = 0; headWas = head; cam.parent.localPosition = Vector3.up * (Eyes + higher) - cam.parent.localRotation * head; if (paused || dt <= 0) return; bool goes = moved.magnitude > .04f * dt && moved.magnitude < .5f; if (!goes && (Binds.Held(Act.Forward) || Binds.Held(Act.Back) || Binds.Held(Act.Left) || Binds.Held(Act.Right))) return; speed = Vector3.MoveTowards(speed, goes ? moved.normalized * walk : Vector3.zero, dt * 13); if (speed.sqrMagnitude > .0001f) Step(speed * dt);
    }
    readonly Stride stride_ = new(), fist = new(); readonly Steer steer = new(); public bool Turned => Webcam.Live && steer.Turn != 0;
    void Roam(float dt)
    {
        bool pumps = Off.tracked && Off.Fist && !Off.held && !Off.call && !(magic && magic.Busy), run = false; if (pumps) run = fist.Step(cam.InverseTransformPoint(Off.palm).y, .045f, .30f, dt, .75f, 3); else fist.Reset();
        if (Webcam.Live) { steer.Step(Webcam.Now, bounce, dt); run |= steer.Runs && !pumps; Turn(steer.Turn * dt, steer.Tilt - Mathf.Asin(Mathf.Clamp(cam.forward.y, -1, 1)) * Mathf.Rad2Deg); } if (run && jogs) Binds.Press(Act.Forward, .1f);
    }
    public float Light => drawn && sword.Held ? Mathf.Clamp(1.14f - .14f * sword.Burden, .68f, 1.05f) : 1;
    readonly Gait gait = new(); readonly Lean lean = new(); float loosened;
    float worked = 9; bool Working(float dt) { bool acts = false; foreach (var h in new[] { left, right }) acts |= h.tracked && !h.Unseen && (h.speed - Drift).magnitude > (h == Arm && drawn ? 1.3f : 2); worked = acts ? 0 : worked + dt; return worked < .40f; }
    public Vector3 Neutral => cam.parent.TransformPoint(lean.Home); void Jog(float dt)
    {
        if (hover > 0 && !paused) { speed = Vector3.Lerp(speed, leapGo, 1 - Mathf.Exp(-dt * 9)); if (speed.sqrMagnitude > .0001f) Step(speed * dt); return; }
        if (leans)
        {
            var way = cam.parent.TransformDirection(lean.Step(Lean.Axis(cam.localPosition, cam.localRotation), cam.localEulerAngles.y, dt, Working(dt))); jog = 0; if (paused || rune && rune.On || Reaches(left) || Reaches(right) || forge && forge.Bonding) way = Vector3.zero;
            if (forge && way != Vector3.zero) { var to = Vector3.ProjectOnPlane(forge.top.position - cam.position, Vector3.up); float far = to.magnitude; if (far < 1.05f) { to /= far; var off = cam.parent.TransformDirection(lean.Off); if ((off - to * Mathf.Max(0, Vector3.Dot(off, to))).magnitude < .15f) way = Vector3.zero; else way -= to * Mathf.Max(0, Vector3.Dot(way, to)); } if (far < 1.5f) way = Vector3.ClampMagnitude(way, .22f); }
            if (Game.Now.smithy && Game.Now.smithy.Inside) way = Vector3.ClampMagnitude(way, .5f); heading = way.normalized; speed = Vector3.Lerp(speed, way * (walk * Light), 1 - Mathf.Exp(-dt * 14)); if (speed.sqrMagnitude > .0009f) Step(speed * dt); return;
        }
        gait.Strict = drawn && Arm.tracked && (Arm.speed - Drift).magnitude > 2.6f && (Off.speed - Drift).magnitude < 1.2f; gait.Arms(cam.InverseTransformPoint(left.palm).y - cam.InverseTransformPoint(right.palm).y, left.tracked && right.tracked && !left.Unseen && !right.Unseen && !drawn); jog = gait.Step(cam.localPosition - cam.localRotation * new Vector3(0, .075f, .08f), Mathf.DeltaAngle(0, cam.localEulerAngles.x), .012f / bounce, dt) ? 1 : 0;
        var face = Vector3.ProjectOnPlane(cam.forward, Vector3.up); if (face.sqrMagnitude > .01f) heading = face.normalized; bool acts = Working(dt), stays = paused || rune && rune.On || forge && forge.Bonding || gait.Streak < (Benched(acts) ? 1.1f : .5f) && (Reaches(left) || Reaches(right) || Benched(acts)); if (stays) jog = 0; var go = jogs && jog > 0 ? heading * (walk * gait.Quick * Light * (Game.Now.smithy && Game.Now.smithy.Inside ? .6f : 1)) : Vector3.zero; speed = Vector3.Lerp(speed, go, 1 - Mathf.Exp(-dt * (go == Vector3.zero ? 11 : 16))); if (speed.sqrMagnitude > .0001f) Step(speed * dt);
    }

    bool Benched(bool acts) => forge && Vector3.ProjectOnPlane(forge.top.position - cam.position, Vector3.up).magnitude < 1.5f && (acts || left.held || right.held || forge.Clamped || forge.Over(left.palm) || forge.Over(right.palm));

    void Walk(float dt)
    {
        var k = Keyboard.current; if (k == null && !Desk || Vr && !Binds.Held(Act.Forward) && !Binds.Held(Act.Back) && !Binds.Held(Act.Left) && !Binds.Held(Act.Right)) return; float On(Act a) => Binds.Held(a) ? 1 : 0; Vector3 f = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized, r = Vector3.Cross(Vector3.up, f);
        float ahead = On(Act.Forward) - On(Act.Back); var go = Vector3.ClampMagnitude(f * ahead + r * (On(Act.Right) - On(Act.Left)), 1); go = f * (Vector3.Dot(go, f) * (ahead < 0 ? .6f : 1)) + r * (Vector3.Dot(go, r) * .8f);
        speed = Vector3.MoveTowards(speed, go * (walk * Light), dt * (go == Vector3.zero || Vector3.Dot(go, speed) < 0 ? 14 : 11)); if (speed.sqrMagnitude > .0001f) Step(speed * dt);
        if (k != null && k.escapeKey.wasPressedThisFrame) { looking = false; Cursor.lockState = CursorLockMode.None; }
    }

    public void Travel(Vector3 to, Vector3 face)
    {
        Comfort.Blink(); feet.enabled = false; float turn = Vector3.SignedAngle(Vector3.ProjectOnPlane(cam.forward, Vector3.up), Vector3.ProjectOnPlane(face - to, Vector3.up), Vector3.up); if (Vr) transform.RotateAround(cam.position, Vector3.up, turn); else yaw += turn; var gap = to - cam.position; if (!Vr) gap = to - transform.position; gap.y = 0; transform.position += gap; speed = Vector3.zero; if (sword.Thrown) sword.Land(); feet.enabled = true; Physics.SyncTransforms(); left.Jumped(); right.Jumped(); if (drawn) sword.Moved();
    }
    public const float Room = .62f;
    Vector3 Solid(Vector3 by)
    {
        if (!Game.Now || !Game.Now.rounds || hover > .45f) return by; foreach (var e in Game.Now.rounds.Alive) if (e && e.Alive && e.Now is not (Enemy.State.Down or Enemy.State.Stumbling)) { var to = Vector3.ProjectOnPlane(e.Spot - cam.position, Vector3.up); float far = to.magnitude; if (far < .02f) continue; to /= far; float into = Vector3.Dot(by, to), free = Mathf.Max(0, far - Room); if (into > free) by -= to * (into - free); } return by;
    }
    float upFor, hover, leap, rising, tallest, highWas, topped; Vector3 leapGo; public float Lift => hover; public int Leaps { get; private set; }
    void Leap(float dt)
    {
        float y = cam.localPosition.y, v = dt > 0 ? (y - highWas) / dt : 0; highWas = y; if (Mathf.Abs(v) > 7 || y == 0) { rising = 0; tallest = Mathf.Max(tallest, y); return; } rising = Mathf.Lerp(rising, v, 1 - Mathf.Exp(-dt * 32)); tallest = y > tallest ? Mathf.Lerp(tallest, y, 1 - Mathf.Exp(-dt * 1.1f)) : Mathf.Max(y, tallest - dt * .003f);
        if (hover <= 0 && leap == 0) { if (paused || leans && lean.On || rising < 1.15f || y < tallest + .04f || rune && rune.On || forge && forge.Bonding) return; leap = Mathf.Clamp(rising * 2.3f - 1.0f, 2.2f, 4.2f); leapGo = speed.magnitude > .5f ? speed.normalized * Mathf.Max(speed.magnitude * 1.25f, walk) : Vector3.zero; Leaps++; topped = upFor = 0; Sounds.Now?.Play("leap", transform.position, .7f); Dusty(.5f); }
        if (upFor < .12f) { upFor += dt; leap = Mathf.Max(leap, Mathf.Clamp(rising * 2.3f - 1.0f, 2.2f, 4.2f) - 9.03f * upFor); } leap -= 9.81f * .92f * dt; float was = hover; hover = Mathf.Max(0, hover + leap * dt); topped = Mathf.Max(topped, hover); transform.position += Vector3.up * (hover - was); if (hover > 0) return; float hard = Mathf.InverseLerp(1.8f, 4, -leap); leap = 0; Sounds.Now?.Play("land", transform.position, .5f + .5f * hard); Dusty(1 + hard); if (topped < .22f) return;
        foreach (var e in Game.Now.rounds.Alive) if (e && e.Alive) { var to = Vector3.ProjectOnPlane(e.Spot - cam.position, Vector3.up); if (to.magnitude < 1.7f) e.Stagger(to.normalized * (1.1f + .8f * hard)); }
    }
    void Dusty(float much) { for (int i = 0; i < 12; i++) { float a = i * .5236f; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); Effects.Now?.Dust(new Vector3(cam.position.x, .05f, cam.position.z) + d * .25f, d * (1.3f * much) + Vector3.up * .25f, new(.30f, .28f, .27f, .20f), .7f, .12f * much); } }
    public void Step(Vector3 by)
    {
        by = Solid(by); var from = transform.position; if (Vr) { var h = transform.InverseTransformPoint(cam.position); feet.center = new(h.x, .95f, h.z); }
        var to = Vector2.ClampMagnitude(new(from.x + by.x, from.z + by.z), Yard); if (Game.Now && Game.Now.tutor && Game.Now.tutor.Fence is { } wall) { var mid = new Vector2(wall.x, wall.z); float was = (new Vector2(from.x, from.z) - mid).magnitude; if ((to - mid).magnitude > Mathf.Max(was, Tutor.Bound)) { to = mid + (to - mid).normalized * Mathf.Max(was, Tutor.Bound); Game.Now.tutor.Bump(); } } feet.Move(new(to.x - from.x, 0, to.y - from.z));
        if (transform.position.y != from.y) { transform.position = new(transform.position.x, from.y, transform.position.z); Physics.SyncTransforms(); }
    }

    void MouseHand(Vector2 move, bool slash, float dt)
    {
        if (slash) want += Vector2.ClampMagnitude(move, 13 * dt); else want = Vector2.Lerp(want, Ready, 1 - Mathf.Exp(-dt * 5));
        want = new(Mathf.Clamp(want.x, -1, 1), Mathf.Clamp(want.y, -1, 1)); if (sword.Lodged) dt *= Tuning.LodgeSpeed; float stiff = 27 * Mathf.Pow(Mathf.Clamp(sword.Burden, .6f, 3.5f), -.4f); for (int i = 0; i < 4; i++) { flow += ((want - aim) * (stiff * stiff) - flow * (1.35f * stiff)) * (dt / 4); aim += flow * (dt / 4); } aim = Vector2.ClampMagnitude(aim, 1.5f);
        var wrist = cam.rotation * Quaternion.Euler(-aim.y * 55 - 20, aim.x * 65 - 6, 0); var blade = wrist * Vector3.forward;
        var rest = wrist * Quaternion.Euler(0, 0, -14) * Vector3.down; Vector2 coming = -aim.normalized, going = flow.normalized; if (Vector2.Dot(coming, going) < 0) going = -going; var way = Vector3.ProjectOnPlane(cam.TransformDirection(Vector2.Lerp(coming, going, Mathf.InverseLerp(4, 9, flow.magnitude))), blade); float roll = 0;
        if (slash && way.sqrMagnitude > .01f) { roll = Vector3.SignedAngle(rest, way, blade); if (roll > 90) roll -= 180; else if (roll < -90) roll += 180; if (Mathf.Abs(roll) > Tuning.RollMost) roll = rolled < 0 ? -Tuning.RollMost : Tuning.RollMost; } rolled = Mathf.MoveTowards(rolled, roll, dt * Tuning.RollRate);
        edge = Quaternion.AngleAxis(rolled, blade) * rest;
        var a = Arm; a.tracked = false; extend = Mathf.Lerp(extend, slash ? Mathf.Lerp(.42f, .60f, Mathf.InverseLerp(1.5f, 7, flow.magnitude)) : .5f, 1 - Mathf.Exp(-dt * 16)); var palm = Reach(Loose(cam.InverseTransformPoint(Hand.Shoulder(cam, a.left)) + Quaternion.Euler(-8 - 22 * aim.y, 27 * aim.x - (a.left ? -4 : 4), 0) * Vector3.forward * (extend + .07f), 0));
        bool draws = drawn && !paused && Binds.Held(Act.Hurl) && !sword.Thrown && !called; called &= Binds.Held(Act.Hurl); if (draws) wind = Mathf.MoveTowards(wind, 1, dt * 2.2f); else if (wind > .35f && snapping == 0) { snapping = .0001f; from = palm; } else if (snapping == 0) wind = Mathf.MoveTowards(wind, 0, dt * 4);
        if (snapping > 0) snapping = Mathf.Min(1, snapping + dt / .10f); if (wind > 0) { float w = Mathf.SmoothStep(0, 1, wind), s = snapping * snapping; var was2 = from; palm = Vector3.Lerp(Vector3.Lerp(palm, cam.TransformPoint(lefty ? -.30f : .30f, .06f, -.02f), w), Reach(new Vector3(lefty ? -.08f : .08f, .0f, .68f)), s); from = palm; blade = cam.rotation * Quaternion.Euler(Mathf.Lerp(Mathf.Lerp(-aim.y * 55 - 20, -128, w), 5, s), 0, 0) * Vector3.forward; edge = Vector3.ProjectOnPlane(Vector3.Slerp(edge, cam.rotation * Quaternion.Euler(Mathf.Lerp(-38, 95, s), 0, 0) * Vector3.forward, w), blade).normalized; if (snapping > 0) armed = Mathf.Max(armed, (palm - was2).magnitude / Mathf.Max(dt, .001f)); if (snapping >= 1) { float speed = armed; snapping = wind = armed = 0; Throw(Point * speed); if (!drawn) return; } }
        if (lunge <= 0 && drawn && !paused && !working && coating <= 0 && wind <= 0 && (Binds.Down(Act.Stab) || brace_)) { lunge = .001f; } if (lunge > 0)
        {
            lunge += Time.deltaTime / .52f; float back = Mathf.SmoothStep(0, 1, lunge / .30f), out_ = 1 - Mathf.Pow(1 - Mathf.Clamp01((lunge - .30f) / .22f), 2), home = Mathf.SmoothStep(0, 1, (lunge - .62f) / .38f), s = lefty ? -1 : 1; Vector3 to = cam.position + Point * 2.2f; float best = 26; foreach (var e in Game.Now.rounds.Alive) if (e && e.Alive) { var way2 = e.Chest - cam.position; float off = Vector3.Angle(Vector3.ProjectOnPlane(Point, Vector3.up), Vector3.ProjectOnPlane(way2, Vector3.up)); if (off < best && way2.magnitude < 3) { best = off; to = e.Chest; } }
            var near = Vector3.ProjectOnPlane(to - cam.position, Vector3.up); if (best < 26 && lunge is > .24f and < .54f && near.magnitude > .95f) Step(near.normalized * Mathf.Min(near.magnitude - .95f, Time.deltaTime * 4.2f));
            Vector3 root = Hand.Shoulder(cam, lefty), arm = (to + Vector3.down * ((to - root).magnitude * .24f) - root).normalized, reached = Reach(cam.InverseTransformPoint(root + arm * .55f)), aimAt = (to - reached).normalized, cocked = reached - Vector3.Slerp(aimAt, arm, .5f) * .40f; float hold2 = back * (1 - home), turned = Mathf.SmoothStep(0, 1, lunge / .22f) * (1 - home); palm = Vector3.Lerp(palm, Vector3.Lerp(cocked, reached, out_), hold2); blade = Vector3.Slerp(blade, aimAt, turned); edge = Vector3.ProjectOnPlane(Vector3.Slerp(edge, Vector3.down, turned), blade).normalized; if (lunge >= 1) lunge = 0;
        }
        if (coating > 0) { coating += Time.deltaTime; float c = Mathf.Clamp01(CoatK), s = lefty ? -1 : 1; palm = Vector3.Lerp(palm, Reach(new(.30f * s, -.20f, .44f)), c); blade = Vector3.Slerp(blade, (cam.right * -s + cam.forward * .22f + Vector3.up * .05f).normalized, c); edge = Vector3.ProjectOnPlane(Vector3.Slerp(edge, cam.forward, c), blade).normalized; if (coating > 1.7f) { coating = 0; magic.Smear(); } }
        var hold = Quaternion.LookRotation(Vector3.Cross(edge, blade), blade); if (pull < 1 && drawn) { var (at, angle) = Hip; float u = Mathf.SmoothStep(0, 1, pull); palm = Vector3.Lerp(at, palm, u) + (cam.right * (lefty ? -.10f : .10f) + cam.forward * .12f) * Mathf.Sin(u * Mathf.PI); hold = Quaternion.Slerp(angle, hold, u); } if (!drawn) { a.Place(palm, Gauntlet.ForSword(hold, a.left), .9f); return; } a.palm = palm; a.turn = a.Fit(cam, palm, Gauntlet.ForSword(hold, a.left)); hold = Gauntlet.ToSword(a.turn, a.left); for (int i = 0; i < 5; i++) a.curl[i] = 1; sword.Hold(a.palm, hold);
    }

}
