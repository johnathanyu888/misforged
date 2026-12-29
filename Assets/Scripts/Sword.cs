using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[DefaultExecutionOrder(10)]
public class Sword : MonoBehaviour
{
    public static readonly Vector3 Grip = new(0, -.085f, 0);
    public const int Stops = 8;
    public Vector3 hilt = new(0, .03f, 0), tip = new(0, .77f, 0);
    [System.NonSerialized] public bool live = true, ghost; [System.NonSerialized] public float might = 1;
    public Vector3 TipWay => Body.GetPointVelocity(Body.position + Body.rotation * tip); public float Tip => TipWay.magnitude;
    public Rigidbody Body { get; private set; }
    public SwordData Data { get; private set; }
    public event System.Action<Hit, Vector3, Vector3> Struck; public event System.Action<Enemy, Vector3> Cutting; public event System.Action Broke; public event System.Action<Vector3> Snapped; public event System.Action<Vector3> Jarred; [System.NonSerialized] public Vector3 kick;
    public (Vector3, Quaternion) Drawn => Thrown ? (transform.position, transform.rotation) : (palm + kick - Turned * Grip, Turned); Quaternion Turned => Allow != null && !Away && !Thrown ? Allow(transform.rotation) : transform.rotation;

    public bool Sharp(float f)
    {
        if (Data == null) return true; if (part >= 0) return Data.lines[part].sharp; float y = Mathf.Lerp(hilt.y, tip.y, f), best = 9; bool sharp = true; foreach (var (a, b, thin) in Data.lines) { float d = Mathf.Max(a.y - y, y - b.y, 0); if (d < best) { best = d; sharp = thin; } } return sharp;
    }
    public bool Dull { get; private set; }
    public bool Extra => part >= 0;
    public float Bite => Data == null ? might : might * Mathf.Clamp(Data.Average(m => m.hard) * Mathf.Lerp(.8f, 1.2f, Data.thinness) * Mathf.Pow(Heft, .25f) * (Game.Now && Game.Now.flow ? Game.Now.flow.Power : 1), .6f, 3.2f);
    public float Heft => Body ? Body.mass / 1.24f : 1;
    public bool Held => placed && isActiveAndEnabled && !Away && !Thrown;
    public float Thick { get; private set; } = .015f; public float Half { get; private set; } = .004f; public float Wide { get; private set; } = .025f;
    public bool Away { get; private set; } public bool Hidden { get => !look.gameObject.activeSelf; set => look.gameObject.SetActive(!value); }
    public bool Both { get => both; set { if (both != value) { both = value; Firm(); } } }
    public float Slack => slack; public float Burden { get { if (!Body) return 1; float far = .6f + (Body.centerOfMass - Grip).magnitude; return (.35f + Body.mass * far * far + Mathf.Max(Body.inertiaTensor.x, Body.inertiaTensor.z)) / 1.32f; } }
    public void Knock(float much, Vector3 at = default, Vector3 blow = default)
    {
        if (!Held || Body.isKinematic) return; var by = Body.GetPointVelocity(At(Grip)); Body.angularVelocity *= -much; Body.linearVelocity = by + Vector3.Cross(Body.angularVelocity, Middle - At(Grip)); Shiver(1, 2); if (blow != default) Push(at, blow.normalized, blow.magnitude);
    }
    public Vector3 Against { get; private set; } public bool Lodged => lodged > 0; float lodged; public void Lodge(float t) => lodged = Mathf.Max(lodged, t);
    public void Touched(Enemy who, Vector3 at) => Cutting?.Invoke(who, at);

    Rigidbody hand; ConfigurableJoint joint; Transform look; GameObject shape; public GameObject Shape => shape; Vector3 palm, lastHilt, lastTip, sideAt; Quaternion turn = Quaternion.identity, sideTurn; int skip = 2, part = -1; float stopped = -1; bool inside, pierced, placed, both; readonly List<Collider> solid = new(); Vector3[] lastA, lastB; int[] rims = new int[0]; BoxCollider guard, haft; float slack, ring, rang = -9; Vector3 away, hadSpeed, hadSpin; static PhysicsMaterial steel; static readonly RaycastHit[] near = new RaycastHit[8];

    public static Sword Make(Mesh mesh, Material mat)
    {
        var s = new GameObject("Sword").AddComponent<Sword>(); s.look = new GameObject("Look").transform; s.look.SetParent(s.transform, false); s.shape = Show(s.look, mesh, mat);
        s.Body = s.gameObject.AddComponent<Rigidbody>(); s.Body.interpolation = RigidbodyInterpolation.Interpolate; s.Body.maxAngularVelocity = 60; s.Body.solverIterations = 16; s.Body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative; s.Body.maxDepenetrationVelocity = 3; if (!steel) steel = new PhysicsMaterial("Steel") { bounciness = .4f, dynamicFriction = .5f, staticFriction = .6f, bounceCombine = PhysicsMaterialCombine.Maximum };
        BoxCollider Box(string name) { var c = new GameObject(name).AddComponent<BoxCollider>(); c.transform.SetParent(s.transform, false); c.sharedMaterial = steel; c.excludeLayers = ~(1 << Stops | 1); c.enabled = false; return c; }
        s.guard = Box("Guard"); s.guard.center = new(0, -.008f, 0); s.guard.size = new(.22f, .02f, .03f); s.haft = Box("Haft"); s.Shaft(.18f); s.Solid(new(0, .02f, 0), new(0, .76f, 0));
        Weigh(s.Body, new[] { (new Vector3(0, .13f, 0), new Vector3(.053f, .24f, .008f), .30f), (new Vector3(0, .37f, 0), new Vector3(.050f, .24f, .007f), .26f), (new Vector3(0, .62f, 0), new Vector3(.036f, .26f, .006f), .18f), (Vector3.zero, new Vector3(.21f, .02f, .03f), .16f), (Grip, new Vector3(.03f, .15f, .036f), .14f), (new Vector3(0, -.187f, 0), new Vector3(.048f, .04f, .04f), .20f) });
        s.hand = new GameObject("Grip").AddComponent<Rigidbody>(); s.hand.isKinematic = true; s.hand.transform.position = s.transform.TransformPoint(Grip);
        var j = s.joint = s.gameObject.AddComponent<ConfigurableJoint>(); j.connectedBody = s.hand; j.autoConfigureConnectedAnchor = false; j.anchor = Grip; j.connectedAnchor = Vector3.zero; j.xMotion = j.yMotion = j.zMotion = ConfigurableJointMotion.Locked; j.rotationDriveMode = RotationDriveMode.Slerp; s.Firm(); return s;
    }
    static GameObject Show(Transform on, Mesh mesh, Material mat) { var g = new GameObject(mesh.name); g.transform.SetParent(on, false); g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return g; }
    void Solid(Vector3 a, Vector3 b)
    {
        var g = new GameObject("Solid"); g.transform.SetParent(transform, false); g.transform.SetLocalPositionAndRotation((a + b) / 2, Quaternion.FromToRotation(Vector3.up, b - a)); var c = g.AddComponent<BoxCollider>(); c.size = new(Wide * 2, (b - a).magnitude + .01f, Mathf.Max(Half * 2, .014f)); c.sharedMaterial = steel; c.excludeLayers = ~(1 << Stops); solid.Add(c);
    }

    void Shaft(float length) { haft.center = new(0, -.02f - length / 2, 0); haft.size = new(.034f, length, .034f); }
    void Shell(bool loose)
    {
        foreach (var c in solid) { c.enabled = true; c.excludeLayers = loose ? ~(1 << Stops | 1) : ~(1 << Stops); } guard.enabled = haft.enabled = loose; joint.xMotion = joint.yMotion = joint.zMotion = loose ? ConfigurableJointMotion.Free : ConfigurableJointMotion.Locked; Body.linearDamping = loose ? .2f : 0; Body.angularDamping = loose ? .8f : .05f; slack = 0; Firm();
    }
    void Quiet() { foreach (var c in solid) c.enabled = false; guard.enabled = haft.enabled = false; Body.isKinematic = true; }

    void Firm()
    {
        if (stage == Stage.Loose) { joint.slerpDrive = default; return; }
        float k = (Data == null ? 1 : Stuff.Woods[Data.wood].control * Mathf.Lerp(.9f, 1.1f, Data.join)) * (both ? 2.2f : 1) * (1 - .8f * slack); if (direct) { float far = (Body.centerOfMass - Grip).magnitude, turns = Body.mass * far * far + Mathf.Max(Body.inertiaTensor.x, Body.inertiaTensor.z); joint.slerpDrive = new JointDrive { positionSpring = 240 * k, positionDamper = 2.3f * Mathf.Sqrt(240 * k * turns), maximumForce = 90 * k }; return; } joint.slerpDrive = new JointDrive { positionSpring = 60 * k, positionDamper = 4.5f * Mathf.Sqrt(k), maximumForce = 40 * k };
    }

    public void Wear(SwordData d, Game game)
    {
        if (d.blade == null && !d.Build()) return; Data = d; bends = 0; frail = d.Frail; Destroy(shape); shape = d.Model(game, out blades); shape.transform.SetParent(look, false);
        foreach (var c in solid) Destroy(c.gameObject); solid.Clear(); var mid = d.lines.Where((l, i) => d.Middle(i)).ToList(); var steels = d.lumps.Where(l => l.at.y > .03f).ToList(); if (steels.Count > 0) { Wide = Mathf.Clamp(steels.Average(l => l.size.x) / 2, .008f, .06f); Half = Mathf.Clamp(steels.Average(l => l.size.z) / 2, .002f, .02f); } foreach (var (a, b, _) in mid) Solid(a, b); hilt = new(0, .03f, 0); tip = mid[^1].b;
        rims = Enumerable.Range(0, d.lines.Count).Where(i => Mathf.Max(Off(d.lines[i].a), Off(d.lines[i].b)) > .03f).ToArray(); lastA = new Vector3[rims.Length]; lastB = new Vector3[rims.Length]; Weigh(Body, d.lumps); Thick = d.Thick; Shaft(d.length); if (Away || Thrown) Quiet(); Firm(); if (placed && !Thrown) Moved();
        float Off(Vector3 p) => PlayerBody.Closest(p, p + Vector3.forward * .0001f, hilt, tip, out _);
    }
    Material blades; public Material BladeLook => blades;

    public static void Weigh(Rigidbody b, IEnumerable<(Vector3 at, Vector3 size, float kg)> lumps)
    {
        float m = 0; var com = Vector3.zero; foreach (var (at, _, kg) in lumps) { m += kg; com += at * kg; } com /= m; var I = Vector3.zero; float xy = 0;
        foreach (var (at, s, kg) in lumps) { var d = at - com; I += kg * new Vector3((s.y * s.y + s.z * s.z) / 12 + d.y * d.y + d.z * d.z, (s.x * s.x + s.z * s.z) / 12 + d.x * d.x + d.z * d.z, (s.x * s.x + s.y * s.y) / 12 + d.x * d.x + d.y * d.y); xy -= kg * d.x * d.y; }
        float a = .5f * Mathf.Atan2(2 * xy, I.x - I.y), c = Mathf.Cos(a), q = Mathf.Sin(a); var main = new Vector3(c * c * I.x + 2 * c * q * xy + q * q * I.y, q * q * I.x - 2 * c * q * xy + c * c * I.y, I.z);
        b.mass = m; b.centerOfMass = com; b.inertiaTensorRotation = Quaternion.Euler(0, 0, a * Mathf.Rad2Deg); b.inertiaTensor = Vector3.Max(main, Vector3.one * .001f);
    }

    public void Hold(Vector3 at, Quaternion angle)
    {
        palm = at; turn = angle; if (Away || Thrown || Body.isKinematic) { if (Coming || Tossed) Jarred?.Invoke(flight * Mathf.Min(Body.mass * .12f, .3f)); if (Thrown) { var q = angle; seatP = look.position - (at - q * Grip); seatQ = look.rotation * Quaternion.Inverse(q); seat = 1; } tossed = twirls = false; stage = Stage.Hand; Away = placed = false; Shell(false); Body.isKinematic = false; } if (!placed) Moved();
    }
    public void Sheathe(Vector3 at, Quaternion angle) { sideAt = at; sideTurn = angle; if (Away || Thrown) return; Away = true; inside = false; Quiet(); }

    enum Stage { Hand, Out, Loose, Stuck, Back, Bend } Stage stage; Vector3 flight, whirl; float spun, aloft, spin, still; Quaternion lay;
    public bool Thrown => stage != Stage.Hand; public bool Flying => stage is Stage.Out or Stage.Back or Stage.Bend; public bool Bent => stage == Stage.Bend; public bool Tossed => stage == Stage.Loose && tossed; bool tossed, twirls; Vector3 leadAt, leadFrom, twirl, seatP; Quaternion seatQ = Quaternion.identity; float seat; public bool Stuck => stage == Stage.Stuck; public bool Coming => stage == Stage.Back;
    public Vector3 Speed => Thrown ? flight : TipWay; public bool Here => Coming && aloft > .15f && (Middle - home).magnitude < .4f; public Vector3 Middle => Body.position + Body.rotation * Body.centerOfMass; Vector3 home;
    public void Throw(Vector3 speed, float far = 8)
    {
        if (!Held) return; var mid = Middle; stage = Stage.Out; flight = speed; aloft = 0; inside = false; skip = 1; Quiet();
        var way = speed.normalized; var side = Vector3.Cross(Vector3.up, way); side = side.sqrMagnitude > .01f ? side.normalized : transform.right; var q = Quaternion.LookRotation(Vector3.Slerp(Vector3.Cross(way, side), side, .2f), way); float time = Mathf.Max(far - .35f, .2f) / speed.magnitude; spin = Mathf.Clamp(2 * Mathf.PI * Mathf.Max(1, Mathf.Round(time * 3)) / time, Mathf.Min(10, speed.magnitude * 1.1f), 34); Lie(mid - q * Body.centerOfMass, q);
    }
    public void Toss(Vector3 speed, Vector3 turning, bool around)
    {
        if (!Held) return; var blade = Body.rotation * Vector3.up; turning = Vector3.ProjectOnPlane(turning, blade); float time = around ? .46f : 2 * speed.y / -Physics.gravity.y, turns = around ? 1 : Mathf.Min(3, Mathf.Round(turning.magnitude * time / (2 * Mathf.PI) + .15f));
        stage = Stage.Loose; tossed = true; floats = false; twirls = around; aloft = still = 0; inside = false; Shell(true); Body.linearDamping = Body.angularDamping = 0; twirl = turning.normalized * (turns * 2 * Mathf.PI / time); Body.linearVelocity = hadSpeed = flight = speed; Body.angularVelocity = hadSpin = whirl = twirl; if (Game.Now && Game.Now.player.GetComponent<CharacterController>() is { } feet) foreach (var c in GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(c, feet);
    }
    void Juggle(float dt)
    {
        var grip = At(Grip); var to = home - grip; Body.angularVelocity = twirl;
        if (twirls) { if (aloft > (floats ? Crescent.Floats : .92f) || to.magnitude > .7f) twirls = floats = false; else { float beat = Mathf.Repeat(aloft / .46f, 1); var go = to + Vector3.up * (floats ? .03f + .02f * Mathf.Sin(aloft * 7) : .09f * Mathf.Sin(Mathf.PI * beat)); Body.linearVelocity = Vector3.ClampMagnitude(go * 22, floats ? 9 : 5) + Vector3.Cross(twirl, Middle - grip); return; } }
        var v = Body.linearVelocity; if (v.y < 0 && to.y < .1f && new Vector2(to.x, to.z).magnitude < .5f) { float left = Mathf.Max(.06f, (-v.y - Mathf.Sqrt(Mathf.Max(0, v.y * v.y + 2 * 9.81f * -to.y))) / -9.81f); var flat = Vector3.MoveTowards(new(v.x, 0, v.z), new Vector3(to.x, 0, to.z) / Mathf.Max(left, .06f), 14 * dt); Body.linearVelocity = new(flat.x, v.y, flat.z); }
    }
    public bool Caught(Vector3 at) => (At(Grip) - at).magnitude < .30f || Near(at) < .15f;
    public void Float(Vector3 drift) { Toss(drift, Vector3.zero, true); if (!Tossed) return; floats = true; twirl = whirl = Vector3.zero; Body.angularVelocity *= 0; } bool floats;
    public void Bend() { if (stage is Stage.Hand or Stage.Bend) return; stage = Stage.Bend; Quiet(); aloft = 0; skip = 1; lay = Body.rotation; leadAt = Middle; edgeWay = lay * Vector3.right; }
    public void Lead(Vector3 at, Vector3 from) => (leadAt, leadFrom) = (at, from);
    public void Back() { if (stage is Stage.Hand or Stage.Back) return; bool rests = stage == Stage.Stuck, warm = stage == Stage.Bend; stage = Stage.Back; Quiet(); aloft = warm ? .22f : 0; spun = 0; skip = 1; lay = Body.rotation; flight = rests ? Vector3.up * .5f : flight; }

    public void Light(Material halo) { foreach (var r in GetComponentsInChildren<MeshRenderer>()) { var m = new List<Material>(r.sharedMaterials); m.RemoveAll(x => x == Game.Now.haloMat); if (halo) m.Add(halo); r.sharedMaterials = m.ToArray(); } }
    public bool Behind(Hand h) { Vector3 a = Body.position + Body.rotation * hilt, b = Body.position + Body.rotation * tip, to = a + Vector3.Project(h.palm - a, b - a) - h.palm; return to.magnitude > .03f && Vector3.Dot(to.normalized, h.Facing) < -.12f; }
    public float Near(Vector3 at) { Vector3 a = Body.position + Body.rotation * Grip, b = Body.position + Body.rotation * tip; return Mathf.Min((a - at).magnitude, PlayerBody.Closest(a, b, at, at + Vector3.up * .001f, out _)); }
    public void Home(Vector3 at) => home = at;
    public void Land() { if (!Thrown) return; Quiet(); stage = Stage.Hand; placed = false; Away = false; }
    void Lie(Vector3 at, Quaternion angle) { Body.position = transform.position = at; Body.rotation = transform.rotation = angle; }

    void Travel(float dt)
    {
        aloft += dt; if (stage == Stage.Stuck) return;
        if (stage == Stage.Loose)
        {
            if (tossed) Juggle(dt); flight = hadSpeed = Body.linearVelocity; whirl = hadSpin = Body.angularVelocity; still = !twirls && flight.sqrMagnitude < .03f && whirl.sqrMagnitude < .3f ? still + dt : 0;
            if (still > .2f || aloft > 3 && flight.sqrMagnitude < 1 || aloft > 6 || Middle.y < -1) Settle(); return;
        }
        var mid = Middle; Quaternion q;
        if (stage == Stage.Bend) q = Steer(mid, dt);
        else if (stage == Stage.Out) { flight += (Physics.gravity - flight * (flight.magnitude * .0216f * tip.y / Body.mass)) * dt; q = Body.rotation * Quaternion.Euler(0, 0, -spin * Mathf.Rad2Deg * dt); whirl = q * Vector3.back * spin; }
        else
        {
            var to = home - mid; float far = to.magnitude; flight = Vector3.MoveTowards(flight, to.normalized * Mathf.Min(17, Mathf.Sqrt(2 * 24 * far) + .8f), Mathf.Lerp(6, 48, aloft / .5f) * dt);
            var flat = Vector3.ProjectOnPlane(to, Vector3.up).normalized; if (flat == Vector3.zero) flat = Vector3.forward; float near = Mathf.Clamp01(far / 1.5f); spun += dt * 1080 * near * Mathf.Clamp01(aloft / .5f); q = Quaternion.LookRotation(Vector3.Slerp(Vector3.up, Vector3.Cross(Vector3.up, flat), .2f), flat) * Quaternion.Euler(0, 0, -spun); if (aloft < .4f) q = Quaternion.Slerp(lay, q, Mathf.SmoothStep(0, 1, aloft / .4f)); if (near < 1) q = Quaternion.Slerp(turn, q, near);
        }
        var p = mid + flight * dt - q * Body.centerOfMass; Vector3 h = p + q * hilt, t = p + q * tip; var now = stage; if (skip > 0) skip--; else { edgeWay = q * Vector3.right; Sweep(h, t); } if (stage != now || stage == Stage.Out && Meets(mid, p, q)) return;
        Body.MovePosition(p); Body.MoveRotation(q); lastHilt = h; lastTip = t; for (int i = 0; i < rims.Length; i++) { lastA[i] = p + q * Data.lines[rims[i]].a; lastB[i] = p + q * Data.lines[rims[i]].b; }
    }
    Vector3 edgeWay;
    Quaternion Steer(Vector3 mid, float dt)
    {
        var want = Vector3.ClampMagnitude((leadAt - mid) * 11, 19); flight = Vector3.MoveTowards(flight, want, 130 * dt); float step = flight.magnitude * dt; if (step > .001f && Physics.SphereCast(mid, .06f, flight, out var wall, step + .25f, 1 << Stops, QueryTriggerInteraction.Ignore) && !wall.collider.GetComponentInParent<Hittable>()) flight = Vector3.ProjectOnPlane(flight, wall.normal); if (mid.y < .3f && flight.y < 0) flight.y = 0;
        var outward = (mid - leadFrom).normalized; var across = Vector3.ProjectOnPlane(flight, outward); float fast = Mathf.InverseLerp(.8f, 3.5f, across.magnitude); var axis = Vector3.Slerp(outward + Vector3.up * .55f, outward - across.normalized * .35f, fast).normalized; var was = Body.rotation * Vector3.right; var edge = Vector3.ProjectOnPlane(fast > .05f ? across * Mathf.Sign(Vector3.Dot(across, was) + .001f) : was, axis); if (edge.sqrMagnitude < 1e-4f) edge = Vector3.Cross(axis, Vector3.up); edge.Normalize(); return Quaternion.Slerp(Body.rotation, Quaternion.LookRotation(Vector3.Cross(edge, axis), axis), 1 - Mathf.Exp(-dt * Mathf.Lerp(9, 26, fast)));
    }

    bool Meets(Vector3 mid, Vector3 p, Quaternion q)
    {
        var butt = new Vector3(0, haft.center.y - haft.size.y / 2, 0); Vector3 t = p + q * tip, b = p + q * butt; return Touch(At(tip), t) || Touch(mid, p + q * Body.centerOfMass) || Touch(At(butt), b) || Touch(b, t);
        bool Touch(Vector3 from, Vector3 to)
        {
            var way = to - from; float len = way.magnitude, best = 2; if (len < .0001f) return false; Vector3 at = default, n = Vector3.up; if (to.y < .01f && from.y > to.y) { best = Mathf.Clamp01((from.y - .01f) / (from.y - to.y)); at = from + way * best; }
            int many = Physics.RaycastNonAlloc(from, way / len, near, len, 1 << Stops, QueryTriggerInteraction.Ignore); for (int i = 0; i < many; i++) if (near[i].distance / len < best && !near[i].collider.GetComponentInParent<Hittable>()) { best = near[i].distance / len; at = near[i].point; n = near[i].normal; }
            if (best > 1) return false; Impact(at, n, p, q); return true;
        }
    }

    void Impact(Vector3 at, Vector3 n, Vector3 p, Quaternion q)
    {
        var v = flight + Vector3.Cross(whirl, at - Middle); float into = -Vector3.Dot(v, n), hard = -Vector3.Dot(flight, n), along = Mathf.Min((Quaternion.Inverse(q) * (at - p)).y, tip.y); var axis = q * Vector3.up; bool end = along > tip.y - .1f;
        bool point = end && Vector3.Dot(axis, -n) > .75f && hard > 4, edge = !end && along > .12f && Mathf.Abs(Vector3.Dot(q * Vector3.right, n)) > .88f && into > 9 && Sharp(Mathf.InverseLerp(hilt.y, tip.y, along));
        if (point || edge) { stage = Stage.Stuck; aloft = 0; flight = Vector3.zero; Lie(point ? at + axis * .07f - q * tip : at + n * .01f - q * new Vector3(0, along, 0), q); Shiver(0, 3); } else { Loosen(); Shiver(0, 1.5f); }
        rang = Time.time; Struck?.Invoke(Hit.Clang, at, v); Wear(1); Strain();
    }
    void Loosen() { tossed = twirls = false; stage = Stage.Loose; aloft = still = 0; Shell(true); Body.isKinematic = false; Body.linearVelocity = hadSpeed = flight; Body.angularVelocity = hadSpin = whirl; }
    void Settle() { Quiet(); stage = Stage.Stuck; aloft = 0; flight = Vector3.zero; if (Middle.y < 0) Lie(Body.position + Vector3.up * (.03f - Middle.y), Body.rotation); }

    Vector3 Pivot => Thrown ? Middle : At(Grip);
    float Yield(Vector3 at, Vector3 n, out Vector3 turned)
    {
        float free = Thrown ? 1 / Body.mass : 0; var r = at - Pivot; var k = Vector3.Cross(r, n); float arm = k.magnitude; turned = Vector3.zero; if (arm < .02f) return Mathf.Max(free, .05f); k /= arm; var l = Quaternion.Inverse(Body.rotation * Body.inertiaTensorRotation) * k; var i = Body.inertiaTensor; float heavy = i.x * l.x * l.x + i.y * l.y * l.y + i.z * l.z * l.z; if (!Thrown) heavy += Body.mass * Vector3.Cross(k, Middle - Pivot).sqrMagnitude; turned = k * (arm / heavy); return arm * arm / heavy + free;
    }
    void Push(Vector3 at, Vector3 n, float much) { Yield(at, n, out var turned); Body.AddForceAtPosition(n * much, at, ForceMode.Impulse); if (!Thrown) Feel(n, much, turned); }
    void Feel(Vector3 n, float much, Vector3 turned) => Jarred?.Invoke((n * much - Vector3.Cross(turned * much, Middle - Pivot) * Body.mass) * .35f + n * (much * .12f));
    void Shiver(float loosens, float rings) { slack = Mathf.Max(slack, loosens * (both ? .6f : 1)); ring = Mathf.Max(ring, rings); }

    void Meet(Hit hit, Hittable what, bool dull)
    {
        var at = what.Where; float fast = what.Way.magnitude, work = 130 * what.Girth / Bite; if (fast < .01f) return; var n = what.Way / -fast; if (stage is Stage.Back or Stage.Bend) { flight *= hit == Hit.Cut ? .9f : .6f; return; }
        if (hit == Hit.Stab) { Against = what.Facet; Lodge(Tuning.LodgeStab); Feel(n, Mathf.Min(fast, 6) * Body.mass * .5f, Vector3.zero); Shiver(.15f, .3f); return; } Against = what.Facet; if (!Thrown && what is not Spell) Lodge(hit switch { Hit.Cut => Tuning.LodgeCut, Hit.Clang => 0, _ => dull ? 0 : what.Hard <= Tuning.Flesh ? Tuning.LodgeFlesh : what.Hard <= Tuning.Wood ? Tuning.LodgeWood : Tuning.LodgeHard }); if (hit == Hit.Clang) n = Vector3.Slerp(n, what.Facet, .8f).normalized; if (Thrown) { if (hit == Hit.Cut) { float keeps = Mathf.Sqrt(Mathf.Clamp(1 - 2 * work / (Body.mass * flight.sqrMagnitude), .5f, 1)); flight *= keeps; spin *= keeps; return; } if (what is Spell) return; Loosen(); }
        float ease = Yield(at, n, out _), v = Mathf.Max(0, -Vector3.Dot(Body.GetPointVelocity(at), n)); if (hit == Hit.Cut) { Push(at, n, (v - Mathf.Sqrt(Mathf.Max(v * v - 2 * work * ease, v * v * .15f))) / ease); Shiver(.35f, 0); return; }
        float back = dull ? 0 : hit switch { Hit.Clang => Tuning.Rebound, Hit.Bash => .08f, _ => 0 }, much = (1 + back) * v / (ease + 1 / (what is Spell ? .2f : 30f)); Push(at, n, much); float hard = Mathf.Clamp01(v / 7); if (!dull && what is not Spell) Shiver(hard * (hit == Hit.Clang ? 1 : .5f), hit == Hit.Clang ? 2.2f * hard : 0);
        if (Thrown) { float still = Vector3.Dot(flight, n) + much / Body.mass; if (still < 0) Body.AddForce(n * (still * -1.2f), ForceMode.VelocityChange); }
    }

    public void Moved()
    {
        placed = true; skip = 2; inside = false; hand.position = hand.transform.position = palm; hand.rotation = hand.transform.rotation = turn;
        var p = palm - turn * Grip; Body.position = transform.position = p; Body.rotation = transform.rotation = turn; if (!Body.isKinematic) Body.linearVelocity = Body.angularVelocity = Vector3.zero;
    }

    void FixedUpdate()
    {
        if (!placed || Away) return; if (Thrown) { Travel(Time.fixedDeltaTime); return; } hand.MovePosition(palm); hand.MoveRotation(turn); Vector3 h = At(hilt), t = At(tip); if (slack > 0) { slack = Mathf.Max(0, slack - Time.fixedDeltaTime / .18f); Firm(); } if (lodged > 0) { lodged -= Time.fixedDeltaTime; Body.angularVelocity *= .3f; } Stop(); hadSpeed = Body.linearVelocity; hadSpin = Body.angularVelocity;
        if (skip > 0) skip--; else { if (live && !ghost) Sweep(h, t); if (t.y < 0 && Held && !ghost) Scrape(t); }
        lastHilt = h; lastTip = t; for (int i = 0; i < rims.Length; i++) { lastA[i] = At(Data.lines[rims[i]].a); lastB[i] = At(Data.lines[rims[i]].b); }
    }
    public System.Func<Quaternion, Quaternion> Allow;
    bool direct; public bool Direct { get => direct; set { if (direct != value) { direct = value; Firm(); } } } float leash = Loosest, touching; public const float Tightest = 6, Loosest = 70;
    void Leash(float dt)
    {
        touching -= dt; leash = slack > 0 || lodged > 0 || touching > 0 ? Loosest : Mathf.MoveTowards(leash, Tightest, dt * 420); (Body.rotation * Quaternion.Inverse(turn)).ToAngleAxis(out float a, out var axis); if (a > 180) { a = 360 - a; axis = -axis; } if (a <= leash) return;
        var at = At(Grip); var q = Quaternion.RotateTowards(turn, Body.rotation, leash); float over = Vector3.Dot(Body.angularVelocity - hand.angularVelocity, axis); if (over > 0) Body.angularVelocity -= axis * over; Body.rotation = q; Body.position = at - q * Grip;
    }
    void OnCollisionStay(Collision c) => touching = .1f;
    void Stop()
    {
        if (direct) { Leash(Time.fixedDeltaTime); return; }
        if (Allow == null) return; var q = Allow(Body.rotation); (q * Quaternion.Inverse(Body.rotation)).ToAngleAxis(out float a, out var axis); if (a > 180) { a = 360 - a; axis = -axis; } if (a < 1) return; var at = At(Grip); float into = Vector3.Dot(Body.angularVelocity, axis); if (into < 0) Body.angularVelocity -= axis * into; Body.rotation = q; Body.position = at - q * Grip;
    }
    void Scrape(Vector3 t)
    {
        float v = -TipWay.y; if (v < -.5f) return; bool hard = live && v > Hittable.MinSpeed && Time.time > rang + .15f; Push(t, Vector3.up, Mathf.Max(0, v * (hard ? 1.4f : 1) + Mathf.Min(-t.y * 10, .5f)) / Mathf.Max(Yield(t, Vector3.up, out _), .3f)); if (!hard) return; rang = Time.time; Shiver(.6f, 1.5f); Struck?.Invoke(Hit.Clang, t, Vector3.down * v); Wear(1.5f);
    }
    Vector3 At(Vector3 p) => Body.position + Body.rotation * p;

    public void Wear(float much)
    {
        if (Data == null) return; float was = Data.Left; Data.worn += much; blades.SetFloat(Worn, 1 - Data.Left); if (was > .25f && Data.Left <= .25f) Hint.Say("Your sword is cracking. Heat it and hammer it to mend it."); if (Data.Left <= 0) Broke?.Invoke();
    }
    int bends; bool frail; float strained = -9; public bool Frail => frail; public int Bends => bends;
    public void Strain()
    {
        if (!frail || Data == null || Time.time < strained + .3f) return; strained = Time.time; int row = Data.Weakest().row; float y = (row - Data.Low) * SwordData.Cell; var (p, q) = Drawn; var at = p + q * new Vector3(0, y, 0); bends++;
        if (bends < Tuning.FrailHits) { blades.SetFloat(Worn, Mathf.Max(1 - Data.Left, .35f + .4f * bends / Tuning.FrailHits)); Shiver(1, 4); Effects.Now?.Burst(at, new(3, 1.9f, .8f), 14, 1.6f, .004f, .12f); Hint.Say(bends == 1 ? "This blade is too thin. It bent!" : "One more hard block and it will snap!", 2.4f, Style.Crit); return; }
        var way = TipWay; var top = Data.Split(row); if (top.Build()) { var g = top.Model(Game.Now, out var m, false); m.SetFloat(Worn, .8f); Cuttable.Loose(top.blade, at, q, Vector3.one, new[] { m, m }, Vector3.ClampMagnitude(way * .5f, 4) + Vector3.up * 1.8f, Random.insideUnitSphere * 14, 4000); Destroy(g); } Effects.Now?.Burst(at, new(3, 2.2f, 1.2f), 46, 3, .006f, .35f); Shiver(1, 4);
        if (row - Data.Low < 10 || !Data.Build()) { Broke?.Invoke(); return; } Wear(Data, Game.Now); Snapped?.Invoke(at);
    }
    static readonly int Worn = Shader.PropertyToID("_Worn");

    void OnCollisionEnter(Collision c)
    {
        if (!placed || c.collider.GetComponentInParent<Hittable>()) return; var touch = c.GetContact(0); var at = touch.point; var v = hadSpeed + Vector3.Cross(hadSpin, at - Middle); float into = Mathf.Abs(Vector3.Dot(v, touch.normal)); if (Time.time < rang + .1f) return;
        if (stage == Stage.Loose) { if (tossed && !(floats && twirls)) { tossed = twirls = false; Body.linearDamping = .2f; Body.angularDamping = .8f; } if (into < .8f) return; rang = Time.time; Sounds.Now?.Play("clang", at, Mathf.Clamp(into / 9, .08f, .6f)); Shiver(0, Mathf.Min(1.5f, into * .3f)); for (int i = 0; i < Mathf.Min(into * 1.5f, 8); i++) Effects.Now?.Spark(at, touch.normal * Random.Range(.4f, 1.6f) + Random.insideUnitSphere * into * .3f, new(3, 1.7f, .6f), .35f, .005f, true); return; }
        if (!live || skip > 0 || Thrown || into < Hittable.MinSpeed) return; rang = Time.time; var n = Vector3.Dot(v, touch.normal) > 0 ? -touch.normal : touch.normal; away = Against = n; float hard = Mathf.Clamp01(into / 7); Yield(at, n, out var turned); Feel(n, c.impulse.magnitude, turned); Shiver(hard, 2.2f * hard); Struck?.Invoke(Hit.Clang, at, v); Wear(Tuning.WearClang * Tuning.Stone); Strain();
    }

    Vector3 stoppedWay;
    void Sweep(Vector3 h, Vector3 t)
    {
        var hit = Hit.None; Hittable what = null; var edge = Thrown ? edgeWay : Body.rotation * Vector3.right; part = -1; var go = (h + t - lastHilt - lastTip).normalized; var lead = edge * (Vector3.Dot(go, edge) * Wide); hit = Try(lastHilt + lead, lastTip + lead * .5f, h + lead, t + lead * .5f);
        for (int i = 0; i < rims.Length && hit == Hit.None && !Thrown; i++) { part = rims[i]; hit = Try(lastA[i], lastB[i], At(Data.lines[part].a), At(Data.lines[part].b)); } part = -1;
        Hit Try(Vector3 h0, Vector3 t0, Vector3 h1, Vector3 t1) { for (int i = Hittable.All.Count - 1; i >= 0; i--) { what = Hittable.All[i]; var got = what.Strike(h0, t0, h1, t1, edge, Time.fixedDeltaTime, this); if (got != Hit.None) return got; } return Hit.None; }
        if (Thrown && hit == Hit.Bash && what.Way.magnitude < Hittable.MinSpeed) return; if (hit == Hit.Clang && !Thrown && Time.time < rang + .15f) { if (Vector3.Dot(what.Way, away) < 0) Meet(hit, what, true); return; }
        bool stuck = hit is Hit.Bash or Hit.Gash or Hit.Stab, pierces = hit == Hit.Stab, turned = hit is Hit.Bash or Hit.Gash && Time.time > stopped + .10f && Vector3.Dot(what.Way.normalized, stoppedWay) < .2f, fresh = hit != Hit.None && (!(inside && stuck) || pierces && !pierced || turned); inside = stuck; pierced = pierces; if (fresh && stuck && !pierces) { var now = what.Way.normalized; fresh = Time.time > stopped + .3f || turned; if (fresh) { stopped = Time.time; stoppedWay = now; } }
        if (!fresh) return; if (hit == Hit.Clang) { rang = Time.time; away = what.Way.normalized * -1; } Meet(hit, what, false); Dull = what is Enemy { Carved: true }; Struck?.Invoke(hit, what.Where, what.Way); if (Dull) return; Wear(what.Hard * hit switch { Hit.Clang => Tuning.WearClang, Hit.Gash or Hit.Stab => Tuning.WearGash, Hit.Bash => Tuning.WearBash, _ => Tuning.WearCut }); if (what is not Spell && (hit == Hit.Clang || hit == Hit.Bash && what.Hard >= Tuning.Bone || hit == Hit.Gash && what.Hard >= Tuning.Plate)) Strain();
    }

    void LateUpdate()
    {
        if (Away) { look.SetPositionAndRotation(sideAt, sideTurn); return; } if (!placed) return; var (p, q) = Drawn;
        if (seat > 0) { seat = Mathf.Max(0, seat - Time.deltaTime / .13f); float k = Mathf.SmoothStep(0, 1, seat); p += seatP * k; q = Quaternion.Slerp(Quaternion.identity, seatQ, k) * q; }
        if (ring > .03f) { ring *= Mathf.Exp(-Time.deltaTime * 12); var fixedAt = Stuck ? tip : Thrown ? Body.centerOfMass : Grip; var bent = q * Quaternion.Euler(ring * Mathf.Sin(Time.time * 150), 0, 0); p += q * fixedAt - bent * fixedAt; q = bent; } look.SetPositionAndRotation(p, q);
    }
    void OnDestroy() { if (hand) Destroy(hand.gameObject); }
}
