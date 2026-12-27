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
    public bool jogs = true; public float bounce = 1; public bool Running => jog > 0; public float Pace => speed.magnitude / walk;
    public Vector2 Aim => want; public bool Vr { get; private set; } public Vector3 Head => cam ? cam.position : transform.position + Vector3.up * Eyes;

    const float Yard = 9.2f, Eyes = 1.65f;
    static readonly Vector2 Ready = new(.3f, .55f);

    Transform cam; TrackedPoseDriver driver; CharacterController feet; XRHandSubsystem hands; readonly List<XRHandSubsystem> found = new(); float yaw, pitch; Vector2 want = Ready, aim = Ready, flow, sway; Vector3 edge, speed; float stride; bool seen, looking, working, grip, drawn = true; Hand busy; float grabbed, lift, jog, tall, dip, low, high, beatAt; int beats; bool under; Vector3 heading, spot;

    void Start()
    {
        cam = Camera.main.transform; floor = cam.parent.localPosition.y; driver = cam.GetComponent<TrackedPoseDriver>(); yaw = transform.eulerAngles.y; edge = Vector3.down;
        feet = gameObject.AddComponent<CharacterController>(); feet.radius = .32f; feet.height = 1.7f; feet.center = new(0, .95f, 0); feet.stepOffset = 0; feet.slopeLimit = 0; feet.minMoveDistance = 0;
        sword.Jarred += v => { Arm.Jolt(v); if (sword.Both) Off.Jolt(v * .6f); }; sword.Struck += (hit, _, _) => { if (hit == Hit.Cut || !sword.Held || sword.Slack < .15f) return; if (hit != Hit.Clang) { flow *= .1f; want = Vector2.Lerp(want, aim, .5f); return; } Vector2 n = cam.InverseTransformDirection(sword.Against); n = n.sqrMagnitude > .01f ? n.normalized : -flow.normalized; float into = Mathf.Min(0, Vector2.Dot(flow, n)); flow = (flow - n * into) * Tuning.SlideKeep - n * (into * Tuning.Rebound); var ahead = want - aim; want = aim + (ahead - n * Mathf.Min(0, Vector2.Dot(ahead, n))) * .6f; };
    }

    [System.NonSerialized] public bool scripted;
    [System.NonSerialized] public bool paused; [System.NonSerialized] public float higher; float floor;
    public void Put(Hand h, Vector3 at, Vector3 forward, bool down, float higher) { spot = at + Vector3.up * higher; working = true; barrel = false; Work(h, down, Time.deltaTime, forward); h.Settle(Time.deltaTime); }
    public void Dunk(Hand h, Vector3 forward) { spot = new(8.4f, .85f, 2.9f); working = barrel = true; Work(h, true, Time.deltaTime, forward); h.Settle(Time.deltaTime); }

    void Update()
    {
        if (scripted) { if (!drawn) { var (at, angle) = Hip; sword.Sheathe(at, angle); } return; } float dt = Time.deltaTime; var mouse = Mouse.current; bool vr = InputSystem.GetDevice<XRHMD>() != null; Vr = vr; if (driver) driver.enabled = vr;
        if (hands is not { running: true }) { SubsystemManager.GetSubsystems(found); hands = found.Find(h => h.running); }
        bool tracked = hands != null && (lefty ? hands.leftHand : hands.rightHand).isTracked, button = !paused && !tracked && mouse != null && mouse.leftButton.isPressed; var drag = mouse != null ? mouse.delta.ReadValue() : Vector2.zero; working = !tracked && Bench(out spot); bool slash = button && !working && (sword.Held || Arm.held && Arm.held == forge?.pick), brace = !paused && !tracked && mouse != null && mouse.rightButton.isPressed; bool main = !drawn && Works(Arm.held);
        if (vr) { cam.parent.localPosition = new(cam.parent.localPosition.x, floor + higher, cam.parent.localPosition.z); Jog(dt); }

        if (!vr)
        {
            if (mouse != null && mouse.leftButton.wasPressedThisFrame) { looking = true; Cursor.lockState = CursorLockMode.Locked; }
            if (!slash && looking) { yaw += drag.x * look; pitch = Mathf.Clamp(pitch - drag.y * look, -80, 80); }
            float pace = speed.magnitude / walk; stride += speed.magnitude * dt * 3.3f; float step = Mathf.Cos(stride * 2) * .5f - .5f, lean = Vector3.Dot(speed, cam.right) / walk;
            cam.SetPositionAndRotation(transform.position + Vector3.up * (Eyes + higher + step * .055f * pace) + Quaternion.Euler(0, yaw, 0) * Vector3.right * (Mathf.Sin(stride) * .028f * pace), Quaternion.Euler(pitch - step * .5f * pace, yaw, Mathf.Sin(stride) * -.5f * pace - lean * 1.2f)); sway = Vector2.Lerp(sway, slash ? Vector2.zero : Vector2.ClampMagnitude(drag * -.0016f, .05f), 1 - Mathf.Exp(-dt * 9));
        }
        if (!paused) Walk(dt);

        if (hands != null && Off.Track(Off.left ? hands.leftHand : hands.rightHand, cam.parent)) { } else if (!tracked && Off.call) Off.Place(Reach(Loose(new(Off.left ? -.13f : .13f, -.12f, .5f), Mathf.PI)), Quaternion.LookRotation(cam.up - cam.forward * .15f, -cam.forward), .06f); else if (!tracked && Casts) Cast(); else if (!tracked && main) Brace(brace && working && !barrel, dt); else if (!tracked && (working || Off.held)) Work(Off, button, dt); else Off.Place(Reach(Loose(new(-.25f - .05f * aim.x, -.24f - .03f * aim.y, .43f), Mathf.PI)), cam.rotation * Quaternion.Euler(-38, Off.left ? 22 : -22, Off.left ? 38 : -38), .55f);
        if (tracked) { hipFor = 0; putting = then = false; pull = 1; } else if (!paused) { if (hipFor > 0 && (hipFor -= dt) <= 0) { drawn = true; pull = 0; } if (!drawn) putting = false; pull = Mathf.MoveTowards(pull, putting ? 0 : 1, dt / .32f); if (putting && pull <= 0) { putting = false; drawn = false; pull = 1; if (then) { then = false; busy = Arm; Arm.grab = true; grabbed = Time.time; } } }
        if (!tracked && !paused) Keys(mouse); sword.live = tracked || slash;
        if (hands != null && Arm.Track(Arm.left ? hands.leftHand : hands.rightHand, cam.parent)) { if (drawn) { sword.Hold(Arm.palm, Gauntlet.ToSword(Arm.turn, Arm.left)); if (!seen) sword.Moved(); } seen = true; }
        else if (hipFor > 0 && !drawn) { var (at, angle) = Hip; Arm.Place(at, Gauntlet.ForSword(angle, Arm.left), hipFor > .06f ? .2f : 1); seen = false; }
        else if (main) { Work(Arm, button, dt); seen = false; } else if (!drawn && Off.held && Off.held == forge?.box) { Support(); seen = false; }
        else if (drawn || Arm.held) { MouseHand(drag * swing, slash, dt); if (seen) sword.Moved(); seen = false; }
        else if (sword.Coming) { Arm.Place(Reach(Loose(new(Arm.left ? -.2f : .2f, -.12f, .5f), 0)), Quaternion.LookRotation(cam.up - cam.forward * .15f, -cam.forward), .08f); seen = false; }
        else { Arm.Place(Reach(Loose(new((Arm.left ? -1 : 1) * .25f, -.24f, .43f), 0)), cam.rotation * Quaternion.Euler(-38, Arm.left ? 22 : -22, Arm.left ? 38 : -38), .55f); seen = false; }
        foreach (var h in new[] { left, right }) if (h.goal) Fetch(h); Arm.armed = drawn; left.Settle(dt); right.Settle(dt); if (!paused) { Force(Off, dt); Hurl(dt); if (!drawn && !sword.Thrown) Force(Arm, dt); Hold(Arm); Hold(Off); } Mark(slash); if (!drawn) { var (at, angle) = Hip; sword.Sheathe(at, angle); } sword.Both = drawn && sword.Data is { length: > .27f } && Off.Fist && !Off.held && (Off.palm - Arm.palm).magnitude < .30f;
    }

    float coating; public bool Coats => coating > 0; float CoatK => Mathf.SmoothStep(0, 1, Mathf.Min(coating / .22f, (1.7f - coating) / .22f));
    bool Casts => magic && !Off.held && !Off.call && !working && (magic.Posing > 0 || magic.Pushing > 0 || magic.Full || coating > 0);
    public void Coat() { if (coating > 0) return; if (magic.Full && drawn && !working) coating = .001f; else if (!magic.Smear()) magic.Pull(); }
    void Cast()
    {
        float s = Off.left ? -1 : 1; if (coating > 0) { float u = Mathf.SmoothStep(.06f, 1, Mathf.InverseLerp(.42f, 1.45f, coating)); var on = sword.Body.position + sword.Body.rotation * Vector3.Lerp(sword.hilt, sword.tip, u); Off.Place(Reach(cam.InverseTransformPoint(on + Vector3.up * .055f)), Quaternion.LookRotation(cam.forward + cam.right * (-.5f * s), Vector3.up), .18f); return; }
        if (magic.Posing > 0) Off.Place(Reach(Loose(new(.17f * s, -.10f, .46f), Mathf.PI)), Quaternion.LookRotation(cam.up + cam.right * (.18f * s), cam.forward), magic.Pose); else if (magic.Pushing > 0) Off.Place(Reach(new(.11f * s, -.10f, .62f)), Quaternion.LookRotation(cam.up, -cam.forward), .06f); else Off.Place(Reach(Loose(new(.20f * s, -.29f, .52f), Mathf.PI)), Quaternion.LookRotation(cam.forward + cam.right * (-.3f * s), -cam.up), .30f);
    }

    void LateUpdate()
    {
        var a = Arm;
        foreach (var h in new[] { left, right }) { h.Ease(Time.deltaTime); if (h.held && h.held.shaft && !h.Hurting) h.glove.Wrap(h.held.thick, h.held.slant); if (!(h == Arm && drawn)) h.glove.transform.position += h.kick; }
        Off.Recoil(Time.deltaTime); if (!drawn) Arm.Recoil(Time.deltaTime); if (drawn) { a.elbow = Hand.Bend(cam, a.glove.transform.position, a.left); sword.kick = a.kick; a.glove.Grip(a.palm + a.kick, sword.transform.rotation, a.elbow, sword.Thick); }
        foreach (var h in new[] { left, right }) { h.elbow = Hand.Bend(cam, h.glove.transform.position, h.left, h.glove.transform.rotation); h.glove.Forearm(h.elbow); h.glove.Upper(Hand.Shoulder(cam, h.left, h.glove.transform.position)); }
    }

    Vector3 Loose(Vector3 at, float half) { float p = speed.magnitude / walk; return at + new Vector3(sway.x + Mathf.Sin(stride + half) * .018f * p, sway.y + Mathf.Cos(stride * 2 + .7f) * .013f * p, 0); }

    Vector3 Reach(Vector3 at) { Vector3 eye = cam.position, way = cam.TransformPoint(at) - eye; return Physics.Raycast(eye, way, out var hit, way.magnitude + .1f, 1 << Sword.Stops) ? eye + way.normalized * Mathf.Max(hit.distance - .1f, .15f) : eye + way; }

    (Vector3, Quaternion) Hip { get { var f = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized; var s = Vector3.Cross(Vector3.up, f) * (lefty ? 1 : -1); return (cam.position + Vector3.down * (Eyes * .42f) + s * .24f, Quaternion.LookRotation(s, Vector3.Slerp(-f, Vector3.down, .45f))); } }

    public void Wield(SwordData d) { if (Arm.held) { Arm.held.Drop(default); Arm.held = null; } if (d != null) sword.Wear(d, Game.Now); else Game.Now.Plain(); drawn = true; Arm.armed = true; grip = false; if (!seen) sword.Hold(Arm.palm, sword.transform.rotation); }
    public bool Crossed
    {
        get
        {
            Vector2 Flat(Vector3 v) { v = cam.InverseTransformDirection(v - cam.position); var f = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized; var w = cam.TransformDirection(v); return new(Vector3.Dot(w, Vector3.Cross(Vector3.up, f)), Vector3.Dot(w, f)); }
            float Turn(Vector2 a, Vector2 b, Vector2 c) => (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
            Vector2 a = Flat(left.elbow), b = Flat(left.glove.transform.position), c = Flat(right.elbow), d = Flat(right.glove.transform.position); return Turn(a, b, c) * Turn(a, b, d) < 0 && Turn(c, d, a) * Turn(c, d, b) < 0;
        }
    }
    public void Unhand() { sword.Land(); drawn = false; Arm.armed = false; }
    public bool Armed => drawn;

    void Hurl(float dt)
    {
        var a = Arm; sword.Home(sword.Thrown && !a.tracked ? cam.TransformPoint(a.left ? -.2f : .2f, -.12f, .5f) : a.palm + a.Facing * .1f);
        if (sword.Thrown) { if (sword.Here && !a.tracked) { drawn = true; } bool aims = !sword.Coming && (a.tracked ? !a.Fist && a.Curl4 < .3f && Vector3.Dot(a.Facing, cam.forward) > .5f && Vector3.Angle(a.Facing, sword.Middle - a.palm) < 25 : Vector3.Angle(cam.forward, sword.Middle - cam.position) < 14); if (aims != glows) { glows = aims; sword.Light(aims ? Game.Now.haloMat : null); } calling = aims ? calling + dt : 0; if (a.tracked && calling > .4f) sword.Back(); return; }
        calling = 0; if (glows) { glows = false; sword.Light(null); } if (!drawn || !a.tracked) { open = fast = 0; backFor = 9; return; } var face = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized; float z = Vector3.Dot(a.palm - cam.position, face), ahead = Vector3.Dot(a.speed, cam.forward); backFor += dt; if (backFor > .7f || z < backMost) { backMost = z; backFor = 0; }
        var swipe = a.Swipe; float toward = Vector3.Dot(swipe, cam.forward); if (toward > Tuning.ThrowLeast && toward > swipe.magnitude * .6f && (fast <= 0 || swipe.sqrMagnitude > snap.sqrMagnitude)) { snap = swipe; fast = .18f; wound = z - backMost > .22f && backMost < .24f && ahead > 0; } else fast -= dt; open = a.Curl4 < .3f ? open + dt : 0; if (fast > 0 && open > .04f) Throw(snap, wound);
    }
    float extend = .5f, rolled, wind, snapping, armed; Vector3 from; bool called;
    bool wound; float calling, open, fast, backMost, backFor = 9; Vector3 snap; bool glows;
    public void Throw(Vector3 way, bool full = true)
    {
        float quick = Mathf.Lerp(Tuning.ThrowWeak, Tuning.ThrowMost, Mathf.Pow(Mathf.InverseLerp(Tuning.ThrowLeast, Tuning.ThrowFull, way.magnitude), Tuning.ThrowCurve)); if (!full) quick = Mathf.Min(quick, Tuning.LooseMost); bool weak = quick < 5; way.Normalize(); float best = 9; var aim = way; float far = Physics.SphereCast(sword.Middle, .3f, way, out var wall, 14, 1 << Sword.Stops, QueryTriggerInteraction.Ignore) ? wall.distance + .3f : 8; if (way.y < -.05f) far = Mathf.Min(far, sword.Middle.y / -way.y); if (!weak) foreach (var e in Game.Now.rounds.Alive) if (e && e.Alive) { var to = e.Chest - sword.Middle; float off = Vector3.Angle(way, to); if (off < best && to.magnitude < 12) { best = off; aim = to.normalized; far = to.magnitude; } } sword.Throw(aim * quick + Vector3.up * (weak ? 0 : Mathf.Min(.3f + 4.9f * far / quick, 4)), far); if (!sword.Thrown) return; drawn = false; Arm.armed = false; open = fast = 0; Sounds.Now?.Play("throw", sword.Middle); Game.Now.tutor.Hear("throw", 1);
    }

    void Mark(bool slash)
    {
        var i = Off.call ? Off.call : Arm.call ? Arm.call : wanted; if (!i && !Off.tracked && !slash && !paused && !Off.held && !Arm.held && Pointed() is { } far && (far.transform.position - cam.position).magnitude > 1.3f && Callable(far)) i = far; if (i == lit) return; if (lit) lit.Light(null); lit = i; if (lit) lit.Light(Game.Now.haloMat);
    }
    Item lit;

    public void Force(Hand h, float dt)
    {
        if (h.call) { var to = h.call.transform.position - h.palm; bool keep = !h.Hurting && !h.held && (!h.tracked || h.Fist || h.Curl4 < .5f && (to.magnitude < .3f || Vector3.Angle(h.Facing, to) < 50)); if (!keep) h.call.Uncall(); else if (!h.tracked && to.magnitude < .2f) { busy = h; h.grab = true; grabbed = Time.time; } return; }
        bool out_ = h.tracked && !h.Fist && !h.held && !h.armed && !h.Hurting && h.Curl4 < .28f && Vector3.Dot(h.Facing, cam.forward) > .5f && Vector3.Dot((h.palm - cam.position).normalized, cam.forward) > .6f && h.speed.magnitude < .6f && !(magic && (magic.Count > 0 || magic.Formed > 0)) && !(forge && (forge.top.position - h.palm).sqrMagnitude < .5f);
        var i = out_ ? Item.Reach(h.palm, h.Facing, 9, 18) : null; if (!i || !Callable(i) || i != wanted) { wanted = i && Callable(i) ? i : null; aiming = 0; return; } if ((aiming += dt) < .4f) return; aiming = 0; wanted = null; Pull(i, h);
    }
    Item wanted; float aiming; bool Callable(Item i) => i.called == null && !i.on && Time.time > i.free + 1.2f && !(forge && i == forge.blank && forge.heat > 0);
    void Pull(Item i, Hand h) { i.Call(h); Sounds.Now?.Play("pull", i.transform.position); Effects.Now?.Burst(i.transform.position, new(1.1f, .7f, 2.6f), 10, .7f, .004f, 0); }

    void Hold(Hand h)
    {
        if (h.Opened) { if (h.held) { var i = h.held; h.held = null; i.Drop(h.speed * 1.3f); if (h == Arm && resume && !h.tracked) { hipFor = .22f; resume = false; } } else if (h == Arm && drawn && h.tracked) drawn = false; return; } if (h == Arm && sword.Thrown) { if (h.Shut && sword.Here) drawn = true; return; }
        if (!h.Shut || h.held || h.Hurting || h == Arm && drawn) return; if (h.call) { var c = h.call; if (c.Refuse != null && c.Refuse(h)) { c.Uncall(); return; } if (c.kind == "Sword") { c.Uncall(); forge.Equip(c); } else c.Take(h); return; } if (h == Arm && h.tracked && (h.palm - Hip.Item1).magnitude < .24f) { drawn = true; return; }
        if (magic && magic.Pull(h) || forge && !(h == Arm && !h.tracked && Works(Pointed())) && forge.Grab(h, !h.tracked)) return; var way = h.tracked ? Vector3.Slerp((h.palm - cam.position).normalized, h.Fingers, .35f) : cam.forward; var got = h.tracked ? Item.Reach(h.palm, way, 9) : Item.Reach(cam.position, way, 10, 12); if (!got || got.Refuse != null && got.Refuse(h)) return; if (h.tracked) Get(h, got); else { h.goal = got; h.goalAt = Time.time; }
    }
    void Get(Hand h, Item got) { if (got.kind == "Sword") forge.Equip(got); else got.Take(h); }
    void Fetch(Hand h)
    {
        var i = h.goal; i.Near(h); float t = (Time.time - h.goalAt) / .30f; if (h.tracked || i.by != null || paused) { h.goal = null; return; } var s = Hand.Shoulder(cam, h.left); var at = s + Vector3.ClampMagnitude(i.transform.TransformPoint(i.grip) - s, .80f); var way = (at - s).normalized;
        h.Place(at, i.shaft ? Quaternion.LookRotation(Vector3.ProjectOnPlane(way, Vector3.up) + Vector3.down * .2f) : Quaternion.LookRotation(way), t < .7f ? .12f : .85f); if (t >= 1) { h.goal = null; Get(h, i); }
    }

    bool Works(Item i) => i && forge && (i == forge.hammer || i == forge.knife || i == forge.pick); bool resume, putting, then; float braced, pull = 1, hipFor;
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
        var k = Keyboard.current; if (k == null) return; if (sword.Thrown) { if (Binds.Down(Act.Hurl) || glows && Binds.Down(Act.Grab)) { sword.Back(); called = true; return; } } else if (Binds.Down(Act.Sheathe) && !Arm.held) { if (drawn) putting = !putting; else { hipFor = .22f; } } 
        if (Binds.Down(Act.Grab) && Off.call) Off.call.Uncall(); else if (Binds.Down(Act.Grab) && !Off.held && !Arm.held && Pointed() is { } far && (far.transform.position - cam.position).magnitude > 1.3f && Callable(far)) Pull(far, Off);
        else if (Binds.Down(Act.Grab)) { bool takes = !Arm.held && !Off.held && Works(Pointed()); if (takes) { resume = drawn; if (drawn) { putting = then = true; return; } } busy = takes || Works(Arm.held) || Arm.held && Pointed() == null ? Arm : Off.held && !Arm.held && forge && forge.blank && System.Array.IndexOf(Stuff.WoodNames, Pointed()?.kind) >= 0 ? Arm : Off; if (busy == Arm) drawn = false; busy.grab = !busy.grab; grabbed = Time.time; }
        if (magic) { if (Binds.Down(Act.Fire)) magic.Add(Elements.Fire, Off.palm + Vector3.up * .15f); if (Binds.Down(Act.Wind)) magic.Add(Elements.Wind, Off.palm + Vector3.up * .15f); if (Binds.Down(Act.Water)) magic.Add(Elements.Water, Off.palm + Vector3.up * .15f); if (Binds.Down(Act.Stone)) magic.Add(Elements.Stone, Off.palm + Vector3.up * .15f); if (Binds.Down(Act.Cancel)) magic.Cancel(); if (Binds.Down(Act.Throw)) magic.Launch(4, Aiming); if (Binds.Down(Act.Smear)) Coat(); float roll = mouse != null && !working ? mouse.scroll.ReadValue().y : 0; if (roll != 0 && magic.Full) magic.Squeeze(magic.Shape + (roll > 0 ? 1 : -1)); }
        foreach (var h in new[] { left, right }) if (h.grab && !h.held && !h.goal && Time.time > grabbed + .15f) h.grab = false;
        if (mouse != null) forge?.Press(working && mouse.leftButton.isPressed, mouse.leftButton.wasPressedThisFrame); if (mouse != null && working && forge.Clamped) forge.Turn(mouse.scroll.ReadValue().y * 12);
    }
    Item Pointed() => Item.Reach(cam.position, cam.forward, 10, 12);

    bool barrel; bool Bench(out Vector3 at) { at = default; barrel = false; return forge && !sword.live && forge.Aim(new Ray(cam.position, cam.forward), out at, out barrel) || forge && (Off.held || !drawn || (forge.top.position - cam.position).magnitude < 1.9f) && forge.Aim(new Ray(cam.position, cam.forward), out at, out barrel); }

    void Work(Hand h, bool down, float dt, Vector3 forward = default)
    {
        if (working) { var gap = Vector3.ProjectOnPlane(spot - Hand.Shoulder(cam, h.left), Vector3.up); float reach = barrel ? .48f : .66f; if (gap.magnitude > reach) Step(gap.normalized * Mathf.Min(dt * 1.8f, gap.magnitude - reach)); }
        var f = forward != default ? forward : Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized; var i = h.held; lift = Mathf.MoveTowards(lift, down ? 0 : 1, dt * (i == forge.hammer ? down ? 14 : 5 : i == forge.box ? 2.6f : 7)); if (i == forge.box) { i.set = Quaternion.LookRotation(f) * Quaternion.Euler(working && !barrel ? Mathf.SmoothStep(Tuning.PourTilt, 0, lift) : 0, 0, 0); if (!working) { h.Place(cam.position + f * .46f + Vector3.down * .42f + i.set.Value * i.grip * i.transform.localScale.x, Carry(h, i.set.Value), .9f); return; } } if (!working) { h.Place(Reach(Loose(new(h.left ? -.24f : .24f, -.20f, .46f), Mathf.PI)), i && i.shaft ? Gauntlet.ForSword(Quaternion.LookRotation(Vector3.Cross(Vector3.down, cam.forward + Vector3.up * .8f), cam.forward + Vector3.up * .8f), h.left) : cam.rotation * Quaternion.Euler(-10, 0, 0), i ? .85f : .55f); return; }
        if (barrel) { h.Place(spot + Vector3.up * (i == forge.tongs ? .52f : .42f) - f * .05f, Gauntlet.ForSword(Quaternion.LookRotation(f, Vector3.down), h.left), .9f); return; }
        if (i == forge.hammer)
        {
            var g = Quaternion.AngleAxis(h.left ? 28 : -28, Vector3.up) * f; float up = Mathf.SmoothStep(0, 1, lift); var up2 = Quaternion.AngleAxis(-78 * up, Vector3.Cross(Vector3.up, g)); var shaft = up2 * g; var hold = Quaternion.LookRotation(Vector3.Cross(up2 * Vector3.down, shaft), shaft); h.Place(spot + Vector3.up * (.080f + .17f * up) - g * (.265f - .03f * up), Gauntlet.ForSword(hold, h.left, i.slant), 1); return;
        }
        if (i && i.shaft) { var edge = Vector3.down; var hold = Quaternion.LookRotation(Vector3.Cross(edge, f), f); float reach = i == forge.knife ? .1f : i == forge.tongs ? .31f : -.05f, up = i == forge.knife ? -.004f + .07f * lift : .03f + .2f * lift; h.Place(spot + Vector3.up * up - f * reach, Gauntlet.ForSword(hold, h.left, i.slant), .95f); return; }
        if (i == forge.box) { var q = i.set.Value; h.Place(spot + Vector3.up * (.075f + .10f * lift) + q * (i.grip - new Vector3(0, .315f, .33f)) * i.transform.localScale.x, Carry(h, q), .9f); return; }
        if (i) { h.Place(spot + Vector3.up * (.04f + .12f * lift), Quaternion.LookRotation(f), .8f); return; }
        var turn = Quaternion.LookRotation(f) * Quaternion.Euler(28, 0, 0); h.Place(spot + turn * (Quaternion.Inverse(h.turn) * (h.palm - h.points[10])) + Vector3.up * (.004f + .07f * lift), turn, .12f);
    }

    void Jog(float dt)
    {
        float y = cam.localPosition.y; tall = tall == 0 ? y : Mathf.Lerp(tall, y, 1 - Mathf.Exp(-dt * 1.2f)); float off = y - tall, need = .016f / bounce; if (!under && off < -need) { under = true; low = off; } if (under) low = Mathf.Min(low, off);
        if (under && off > need * .4f) { under = false; float gap = Time.time - beatAt; beatAt = Time.time; bool even = gap > .2f && gap < .62f && low > -.16f; beats = even ? beats + 1 : 0; if (beats >= 2) jog = .62f; } jog -= dt; if (jog <= 0 && Time.time > beatAt + .65f) beats = 0;
        var face = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized; if (jog <= 0 || heading == Vector3.zero) heading = face; else heading = Vector3.Slerp(heading, face, 1 - Mathf.Exp(-dt * 2)); var go = jogs && jog > 0 ? heading * walk : Vector3.zero; speed = Vector3.Lerp(speed, go, 1 - Mathf.Exp(-dt * 7)); if (speed.sqrMagnitude > .0001f) Step(speed * dt);
    }

    void Walk(float dt)
    {
        var k = Keyboard.current; if (k == null || Vr && !Binds.Held(Act.Forward) && !Binds.Held(Act.Back) && !Binds.Held(Act.Left) && !Binds.Held(Act.Right)) return; float On(Act a) => Binds.Held(a) ? 1 : 0; Vector3 f = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized, r = Vector3.Cross(Vector3.up, f);
        float ahead = On(Act.Forward) - On(Act.Back); var go = Vector3.ClampMagnitude(f * ahead + r * (On(Act.Right) - On(Act.Left)), 1); go = f * (Vector3.Dot(go, f) * (ahead < 0 ? .6f : 1)) + r * (Vector3.Dot(go, r) * .8f);
        speed = Vector3.MoveTowards(speed, go * walk, dt * (go == Vector3.zero || Vector3.Dot(go, speed) < 0 ? 14 : 11)); if (speed.sqrMagnitude > .0001f) Step(speed * dt);
        if (k.escapeKey.wasPressedThisFrame) { looking = false; Cursor.lockState = CursorLockMode.None; }
    }

    public void Step(Vector3 by)
    {
        var from = transform.position; if (Vr) { var h = transform.InverseTransformPoint(cam.position); feet.center = new(h.x, .95f, h.z); }
        var to = Vector2.ClampMagnitude(new(from.x + by.x, from.z + by.z), Yard); feet.Move(new(to.x - from.x, 0, to.y - from.z));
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
        if (snapping > 0) snapping = Mathf.Min(1, snapping + dt / .10f); if (wind > 0) { float w = Mathf.SmoothStep(0, 1, wind), s = snapping * snapping; var was2 = from; palm = Vector3.Lerp(Vector3.Lerp(palm, cam.TransformPoint(lefty ? -.30f : .30f, .06f, -.02f), w), Reach(new Vector3(lefty ? -.08f : .08f, .0f, .68f)), s); from = palm; blade = cam.rotation * Quaternion.Euler(Mathf.Lerp(Mathf.Lerp(-aim.y * 55 - 20, -128, w), 5, s), 0, 0) * Vector3.forward; edge = Vector3.ProjectOnPlane(Vector3.Slerp(edge, cam.rotation * Quaternion.Euler(Mathf.Lerp(-38, 95, s), 0, 0) * Vector3.forward, w), blade).normalized; if (snapping > 0) armed = Mathf.Max(armed, (palm - was2).magnitude / Mathf.Max(dt, .001f)); if (snapping >= 1) { float speed = armed; snapping = wind = armed = 0; Throw(cam.forward * speed); if (!drawn) return; } }
        if (coating > 0) { coating += Time.deltaTime; float c = Mathf.Clamp01(CoatK), s = lefty ? -1 : 1; palm = Vector3.Lerp(palm, Reach(new(.30f * s, -.20f, .44f)), c); blade = Vector3.Slerp(blade, (cam.right * -s + cam.forward * .22f + Vector3.up * .05f).normalized, c); edge = Vector3.ProjectOnPlane(Vector3.Slerp(edge, cam.forward, c), blade).normalized; if (coating > 1.7f) { coating = 0; magic.Smear(); } }
        var hold = Quaternion.LookRotation(Vector3.Cross(edge, blade), blade); if (pull < 1 && drawn) { var (at, angle) = Hip; float u = Mathf.SmoothStep(0, 1, pull); palm = Vector3.Lerp(at, palm, u) + (cam.right * (lefty ? -.10f : .10f) + cam.forward * .12f) * Mathf.Sin(u * Mathf.PI); hold = Quaternion.Slerp(angle, hold, u); } if (!drawn) { a.Place(palm, Gauntlet.ForSword(hold, a.left), .9f); return; } a.palm = palm; a.turn = Gauntlet.ForSword(hold, a.left); for (int i = 0; i < 5; i++) a.curl[i] = 1; sword.Hold(a.palm, hold);
    }

}
