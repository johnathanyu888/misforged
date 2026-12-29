using System.Collections.Generic;
using UnityEngine;

public class Ragdoll : MonoBehaviour
{
    public const int Layer = 9, Most = 3;
    static int busy; public static bool Free => busy < Most; public static bool Crowded => busy >= Most - 1; static readonly List<Ragdoll> all = new();
    public static void Room() { if (Free) return; Ragdoll old = null; foreach (var d in all) if (!d.alive && !d.kept && !d.Settled && d.age > 1.2f && (!old || d.age > old.age)) old = d; if (old) old.Settled = true; }
    public bool alive, kept; public bool Calm => still > .3f; public Vector3 Speed => core != null && core.b ? core.b.linearVelocity : Vector3.zero;
    class Part { public Transform t; public Rigidbody b; public ConfigurableJoint j; public float force, now; public bool low; }
    readonly List<Part> parts = new(); readonly List<Collider> solids = new(); readonly List<Transform> props = new(); readonly float[] fast = new float[2]; Part hips, chest, core; GameObject floor; float age, tone, set, still, ground, high, k, thump; bool kneels;
    public bool Settled { get; private set; }

    void OnEnable() { busy++; all.Add(this); }
    void OnDisable() { busy--; all.Remove(this); }
    void OnDestroy() { if (floor) Destroy(floor); }

    public void Drop(Stance r, System.Func<Transform, bool> gone, float mass, float blade, float ground, Vector3 kick, float lever, bool kneels, SkinnedMeshRenderer skin, string who)
    {
        for (int i = 0; i < 32; i++) Physics.IgnoreLayerCollision(Layer, i, i != Layer && i != Sword.Stops);
        foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
        this.ground = ground; this.kneels = kneels; k = r.size / .963f; high = r.size * transform.lossyScale.y; float m = mass / 75;
        floor = new GameObject("Ground") { layer = Layer }; floor.transform.position = new(transform.position.x, ground - .5f, transform.position.z); floor.AddComponent<BoxCollider>().size = new(8, 1, 8);

        backward = Vector3.Dot(Vector3.ProjectOnPlane(kick, Vector3.up), r.Front) <= 0; if (!shapes.TryGetValue(who, out var shape)) shapes[who] = shape = Measure(r, skin);

        Part Body(Transform t, float kg, bool low = false)
        {
            if (!t || gone(t)) return null; Lay(t.gameObject); var b = t.gameObject.AddComponent<Rigidbody>(); b.mass = kg * m; b.isKinematic = kneels && low; b.interpolation = RigidbodyInterpolation.Interpolate; b.linearDamping = .05f; b.angularDamping = .4f; b.maxAngularVelocity = 20; b.maxDepenetrationVelocity = 1.5f; b.solverIterations = 14; b.solverVelocityIterations = 4; b.sleepThreshold = .02f;
            var p = new Part { t = t, b = b, low = low }; parts.Add(p); return p;
        }
        void Solid(Collider c) => solids.Add(c);
        void Box(Transform t, Vector3 size, Vector3 at) { var c = t.gameObject.AddComponent<BoxCollider>(); c.size = size * k; c.center = at * k; if (shape.TryGetValue(t.name, out var s)) { var big = Quaternion.Inverse(s.turn) * s.size; for (int i = 0; i < 3; i++) if (i != 1) { float w = c.size[i]; var z = c.size; z[i] = Mathf.Clamp(Mathf.Abs(big[i]), w, w * (r.robe ? 2.1f : 1.7f)); c.size = z; var o = c.center; o[i] = Mathf.Clamp(s.mid[i], -.05f * k, .05f * k); c.center = o; } } Solid(c); }
        void Long(Transform t, float len, float wide) { var c = t.gameObject.AddComponent<CapsuleCollider>(); c.direction = 1; c.radius = wide * k; c.height = len + wide * k; c.center = Vector3.up * (len / 2); if (shape.TryGetValue(t.name, out var s)) { float was = c.radius; c.radius = Mathf.Clamp(s.round, was, was * 2); c.height = len + c.radius; c.center += Vector3.ClampMagnitude(new(s.mid.x, 0, s.mid.z), was); } Solid(c); }
        void Tie(Part p, Part to, Vector3 axis, Vector3 up, Vector3 from, float min, float max, float y, float z, float force)
        {
            var j = p.j = p.t.gameObject.AddComponent<ConfigurableJoint>(); p.force = force * m; j.axis = p.t.InverseTransformDirection(axis); j.secondaryAxis = p.t.InverseTransformDirection(up); j.anchor = Vector3.zero; j.connectedBody = to.b; j.enablePreprocessing = false;
            j.xMotion = j.yMotion = j.zMotion = ConfigurableJointMotion.Locked; j.angularXMotion = ConfigurableJointMotion.Limited; j.angularYMotion = y > 0 ? ConfigurableJointMotion.Limited : ConfigurableJointMotion.Locked; j.angularZMotion = z > 0 ? ConfigurableJointMotion.Limited : ConfigurableJointMotion.Locked;
            float now = p.now = Vector3.SignedAngle(Vector3.ProjectOnPlane(from, axis), Vector3.ProjectOnPlane(p.t.up, axis), axis); j.lowAngularXLimit = new SoftJointLimit { limit = Mathf.Clamp(now - max, -175, -2) }; j.highAngularXLimit = new SoftJointLimit { limit = Mathf.Clamp(now - min, 2, 175) }; j.angularYLimit = new SoftJointLimit { limit = y }; j.angularZLimit = new SoftJointLimit { limit = z };
            j.projectionMode = JointProjectionMode.PositionAndRotation; j.projectionDistance = .03f; j.projectionAngle = 15;
        }
        void Hinge(Part p, Part to, float side, float y, float force) { Vector3 a = to.t.up, b = p.t.up, axis = Vector3.Angle(a, b) < 8 ? p.t.right * side : Vector3.Cross(a, b).normalized; Tie(p, to, axis, b, a, 0, 150, y, 0, force); }

        hips = Body(r.hips, 8.4f, true); Box(r.hips, new(.30f, .18f, .20f), Vector3.zero); core = hips;
        var spine = Body(r.spine, 12.2f); if (spine != null) { back = spine; core = spine; Box(r.spine, new(.26f, .15f, .18f), new(0, .06f, 0)); Tie(spine, hips, r.hips.right, r.hips.up, r.hips.up, -20, 40, 15, 15, 160); }
        chest = Body(r.chest, 12); if (chest != null)
        {
            core = chest; Box(r.chest, new(.32f, .25f, .20f), new(0, .11f, 0)); Tie(chest, spine, r.spine.right, r.spine.up, r.spine.up, -20, 35, 20, 15, 140);
            var head = Body(r.neck, 5.2f); if (head != null) { neck = head; var c = r.neck.gameObject.AddComponent<SphereCollider>(); c.radius = .10f * k; c.center = r.head.localPosition + r.head.localRotation * Vector3.up * (.09f * k); if (shape.TryGetValue(r.neck.name, out var skull)) { c.radius = Mathf.Clamp(skull.round, c.radius, c.radius * 1.7f); c.center = Vector3.Lerp(c.center, skull.mid, .7f); } Solid(c); Tie(head, chest, r.chest.right, r.chest.up, r.chest.up, -45, 55, 50, 30, 18); }
            Reach(r.armR, r.foreR, r.handR, true); Reach(r.armL, r.foreL, r.handL, false);
        }
        Stand(r.legR, r.shinR, r.footR); Stand(r.legL, r.shinL, r.footL);

        void Reach(Transform a, Transform b, Transform c, bool right)
        {
            var arm = Body(a, 2.05f); if (arm == null) return; arms[right ? 0 : 1] = arm; Long(a, b.localPosition.magnitude, .045f); Tie(arm, chest, -r.chest.right, r.chest.up, -r.chest.up, -50, 175, 60, 75, 35);
            bool guard = !right && r.shield; var fore = Body(b, right ? 1.2f : guard ? 5 : 1.65f); if (fore == null) return; fores[right ? 0 : 1] = fore; Long(b, c.localPosition.magnitude + (right ? 0 : .08f * k), .038f); Hinge(fore, arm, -1, 30, 25); if (guard) { Lay(r.shield.gameObject); Box(r.shield, new(.05f, .42f, .34f), Vector3.zero); }
            if (!right) return; var hand = Body(c, 1.9f); if (hand == null) return; var w = new GameObject("Weapon") { layer = Layer }; extra.Add(w); w.transform.SetParent(c, false); w.transform.localRotation = Quaternion.FromToRotation(Vector3.up, c.InverseTransformDirection(r.Weapon)); Long(w.transform, blade, .022f); Tie(hand, fore, b.right, b.up, b.up, -70, 70, 25, 40, 6);
        }
        void Stand(Transform a, Transform b, Transform c)
        {
            var leg = Body(a, 10.6f, true); if (leg == null) return; int side = a == r.legR ? 0 : 1; legs[side] = leg; Long(a, b.localPosition.magnitude, .07f); Tie(leg, hips, -r.hips.right, r.hips.up, -r.hips.up, -20, 120, 30, 35, 150);
            var shin = Body(b, 3.25f, true); if (shin == null) return; shins[side] = shin; props.Add(b); Long(b, c.localPosition.magnitude, .05f); Hinge(shin, leg, 1, 0, 140);
            var foot = Body(c, 1, true); if (foot == null) return; props.Add(c); var s = new GameObject("Sole") { layer = Layer }; extra.Add(s); s.transform.SetParent(c, false); s.transform.localRotation = r.Sole(c); var box = s.AddComponent<BoxCollider>(); if (shape.TryGetValue(c.name, out var f)) { box.size = f.size; box.center = f.center; } else { box.size = new Vector3(.08f, .06f, .23f) * k; box.center = new Vector3(0, -r.ankle * .963f + .035f, .05f) * k; } Solid(box); Tie(foot, shin, -b.right, b.up, b.up, 16, 100, 15, 15, 60);
        }

        for (int i = 0; i < solids.Count; i++) for (int j = i + 1; j < solids.Count; j++) { Collider a = solids[i], b = solids[j]; if (a.attachedRigidbody != b.attachedRigidbody && Physics.ComputePenetration(a, a.transform.position, a.transform.rotation, b, b.transform.position, b.transform.rotation, out _, out _)) Physics.IgnoreCollision(a, b); }
        foreach (var p in parts)
        {
            if (p.b.isKinematic) continue; var v = r.Speed(p.t, out var spin); var mid = p.b.worldCenterOfMass; v += Vector3.Cross(spin, mid - p.t.position);
            if (kneels) v = Vector3.ProjectOnPlane(v, Vector3.up) + kick; else { v += kick * Mathf.Clamp((mid.y - ground) / lever, 0, 2); spin += Vector3.Cross(Vector3.up, kick) / lever; }
            p.b.linearVelocity = v; p.b.angularVelocity = spin;
        }
        tone = kneels ? .6f : .8f; Firm();
    }

    public void Blow(Vector3 at, Vector3 push)
    {
        var best = Near(at); if (best == null) return; var take = Vector3.ClampMagnitude(push, best.b.mass * 4); best.b.AddForceAtPosition(take, at, ForceMode.Impulse); core.b.AddForce(Vector3.ClampMagnitude(push - take, core.b.mass * 4), ForceMode.Impulse);
    }

    Part Near(Vector3 at) { Part best = null; float far = 1e9f; foreach (var p in parts) { float d = PlayerBody.Closest(at, at, p.t.position, p.t.position + p.t.up * (.2f * high), out _); if (d < far) { far = d; best = p; } } return best; }
    public Rigidbody Nearest(Vector3 at) => Near(at)?.b;
    readonly List<(GameObject g, int layer)> laid = new(); readonly List<GameObject> extra = new(); float crash, writhe; Vector3 wasGoing; bool eased = true;
    void Lay(GameObject o) { laid.Add((o, o.layer)); o.layer = Layer; }
    public void Heave(Vector3 v, float share) { foreach (var p in parts) if (!p.b.isKinematic) { p.b.linearVelocity = Vector3.Lerp(p.b.linearVelocity, v, share); p.b.WakeUp(); } still = 0; eased = true; }
    public void Push(Vector3 v) { foreach (var p in parts) if (!p.b.isKinematic) p.b.linearVelocity += v; still = 0; eased = true; }
    public void Slump() { alive = false; age = still = 0; }
    public float Crash() { float c = crash; crash = 0; return c; }

    public void Loose(Transform root)
    {
        for (int i = parts.Count - 1; i >= 0; i--)
        {
            var p = parts[i]; if (!p.t.IsChildOf(root)) continue; foreach (var j in p.t.GetComponents<Joint>()) DestroyImmediate(j); foreach (var c in p.t.GetComponentsInChildren<Collider>()) if (solids.Remove(c)) DestroyImmediate(c); DestroyImmediate(p.b); parts.RemoveAt(i); props.Remove(p.t); if (p == chest) chest = null; if (p == neck) neck = null; if (p == back) back = null; for (int n = 0; n < 2; n++) { if (arms[n] == p) arms[n] = null; if (fores[n] == p) fores[n] = null; } if (p == core) core = hips;
        }
    }
    public void Lift()
    {
        foreach (var p in parts) foreach (var j in p.t.GetComponents<Joint>()) DestroyImmediate(j); foreach (var c in solids) if (c) DestroyImmediate(c); foreach (var p in parts) if (p.b) DestroyImmediate(p.b); foreach (var o in extra) if (o) DestroyImmediate(o); foreach (var (o, layer) in laid) if (o) o.layer = layer; if (floor) DestroyImmediate(floor); parts.Clear(); DestroyImmediate(this);
    }

    class Shape { public Vector3 size, center, mid; public float round; public Quaternion turn = Quaternion.identity; }
    static readonly Dictionary<string, Dictionary<string, Shape>> shapes = new();
    static Dictionary<string, Shape> Measure(Stance r, SkinnedMeshRenderer skin)
    {
        var all = new Dictionary<string, Shape>(); var own = new[] { r.hips, r.spine, r.chest, r.armR, r.armL, r.foreR, r.foreL, r.legR, r.legL, r.shinR, r.shinL, r.footR, r.footL, r.neck }; var mesh = skin.sharedMesh; var v = mesh.vertices; var w = mesh.boneWeights; var bind = mesh.bindposes; var bones = skin.bones; var to = new int[bones.Length]; var at = new Matrix4x4[bones.Length];
        for (int i = 0; i < bones.Length; i++) { to[i] = -1; int up = 0; for (var t = bones[i]; t && up < 3; t = t.parent, up++) { int n = System.Array.IndexOf(own, t); if (n < 0) continue; if (up > 0 && n < 11 || up > 1) break; to[i] = n; at[i] = t.worldToLocalMatrix * bones[i].localToWorldMatrix * bind[i]; break; } }
        var points = new List<Vector3>[own.Length]; for (int i = 0; i < own.Length; i++) points[i] = new(); for (int i = 0; i < v.Length; i++) if (w[i].weight0 > .6f && to[w[i].boneIndex0] is var n && n >= 0) points[n].Add(at[w[i].boneIndex0].MultiplyPoint3x4(v[i]));
        for (int n = 0; n < own.Length; n++)
        {
            var p = points[n]; if (p.Count < 24) continue; var s = new Shape(); bool foot = n is 11 or 12, body = n < 3; s.turn = foot ? Quaternion.Inverse(r.Sole(own[n])) : Quaternion.identity; Vector3 low = default, high = default; for (int a = 0; a < 3; a++) { var line = new List<float>(p.Count); foreach (var q in p) line.Add((s.turn * q)[a]); line.Sort(); float cut = foot ? .01f : .06f; low[a] = line[(int)(cut * (line.Count - 1))]; high[a] = line[(int)((1 - cut) * (line.Count - 1))]; }
            s.size = high - low; s.center = s.mid = (low + high) / 2; if (!foot && !body) { var far = new List<float>(p.Count); foreach (var q in p) far.Add(n == 13 ? (q - s.mid).magnitude : new Vector2(q.x - s.mid.x, q.z - s.mid.z).magnitude); far.Sort(); s.round = far[(int)(.88f * (far.Count - 1))]; } all[own[n].name] = s;
        }
        return all;
    }

    readonly Part[] arms = new Part[2], fores = new Part[2], legs = new Part[2], shins = new Part[2]; Part neck, back; bool backward, thrown; float landed = -1, beat; public float Rested => landed;
    public void Thrown() { thrown = true; landed = -1; }
    static void Bend(Part p, float to) { if (p != null && p.j) p.j.targetRotation = Quaternion.Euler(p.now - to, 0, 0); }
    float Mood(float dt)
    {
        beat += dt; float s = Mathf.Sin(beat * 9), c = Mathf.Cos(beat * 7.3f); bool low = chest != null && chest.t.position.y < ground + .42f * high && hips.t.position.y < ground + .42f * high; if (kept) landed = -1; else if (low && Speed.magnitude < 1.6f) landed = Mathf.Max(0, landed) + dt; else if (!low) landed = -1;
        if (kept) { Bend(legs[0], 22 + 24 * s); Bend(legs[1], 22 - 24 * s); Bend(shins[0], 42 + 26 * c); Bend(shins[1], 42 - 26 * c); Bend(arms[0], 62 + 14 * c); Bend(arms[1], 74 - 14 * s); Bend(fores[0], 70 + 18 * s); Bend(fores[1], 96); Bend(neck, 14 + 10 * c); Bend(back, 8); return .55f; }
        if (landed >= 0) { Bend(legs[0], 14); Bend(legs[1], 34 + 6 * c); Bend(shins[0], 18); Bend(shins[1], 58); Bend(arms[0], 22); Bend(arms[1], 34 + 8 * s); Bend(fores[0], 30); Bend(fores[1], 74); Bend(neck, 16); Bend(back, 10); return .26f; }
        if (thrown) { Bend(legs[0], 38 + 34 * s); Bend(legs[1], 38 - 34 * s); Bend(shins[0], 52 + 22 * c); Bend(shins[1], 52 - 22 * c); Bend(arms[0], 85 + 60 * c); Bend(arms[1], 85 - 60 * c); Bend(fores[0], 42); Bend(fores[1], 48); Bend(neck, 26); Bend(back, 16); return .60f; }
        if (backward) { Bend(legs[0], 58); Bend(legs[1], 46); Bend(shins[0], 82); Bend(shins[1], 64); Bend(arms[0], -30); Bend(arms[1], -38); Bend(fores[0], 26); Bend(fores[1], 22); Bend(neck, 42); Bend(back, 26); return .80f; }
        Bend(legs[0], 20); Bend(legs[1], 44); Bend(shins[0], 62); Bend(shins[1], 74); Bend(arms[0], 92); Bend(arms[1], 104); Bend(fores[0], 48); Bend(fores[1], 40); Bend(neck, -22); Bend(back, 8); return .80f;
    }

    void Live(float dt)
    {
        var at = hips.t.position; if (Vector3.ProjectOnPlane(at - floor.transform.position, Vector3.up).magnitude > 2) floor.transform.position = new(at.x, ground - .5f, at.z);
        var going = Speed; float jar = (going - wasGoing).magnitude; if (!eased && !kept) crash = Mathf.Max(crash, jar); eased = false; wasGoing = going; if (!alive) return;
        float mass = 0; foreach (var p in parts) mass += p.b.mass; if (kept) { float low = Mathf.Clamp01((.92f * high - (at.y - ground)) / (.25f * high)); hips.b.AddForce(Vector3.up * (mass * 9.81f * .8f * low)); if (chest != null) chest.b.AddTorque(Vector3.Cross(chest.t.up, Vector3.up) * (mass * 1.6f) - chest.b.angularVelocity * (mass * .12f)); }
        if (kept && (writhe -= dt) < 0) { writhe = Random.Range(.12f, .30f); foreach (var p in parts) if (p != hips && p != chest && p.j) p.b.AddTorque(Random.insideUnitSphere * (p.b.mass * .3f), ForceMode.Impulse); }
    }

    void Firm()
    {
        set = tone; foreach (var p in parts) if (p.j) { var d = new JointDrive { positionSpring = p.force * tone * 2.5f, positionDamper = p.force * (.025f + .2f * tone), maximumForce = p.force * (tone + .06f) }; p.j.angularXDrive = d; p.j.angularYZDrive = d; }
    }

    bool Steady()
    {
        if (props.Count == 0) return false; Vector3 mid = Vector3.zero, speed = Vector3.zero, under = Vector3.zero; float mass = 0; foreach (var p in parts) { mass += p.b.mass; mid += p.b.mass * p.b.worldCenterOfMass; if (!p.b.isKinematic) speed += p.b.mass * p.b.linearVelocity; } mid /= mass; speed /= mass;
        foreach (var t in props) under += t.position / props.Count; var off = Vector3.ProjectOnPlane(mid - under, Vector3.up); var way = off.normalized; float foot = 0; foreach (var t in props) foot = Mathf.Max(foot, Vector3.Dot(t.position - under, way)); return Enemy.Balanced(off.magnitude, Vector3.Dot(speed, way), mid.y - ground, foot + .07f * high);
    }

    void FixedUpdate()
    {
        if (Settled) return; float dt = Time.fixedDeltaTime; age += dt;
        if (kneels && age > .1f && !Steady()) { kneels = false; foreach (var p in parts) if (p.low) p.b.isKinematic = false; }
        Live(dt); if (alive) tone = Mathf.Lerp(tone, Mood(dt), 1 - Mathf.Exp(-dt / .09f)); else if (age > .12f) tone = Mathf.Lerp(tone, kneels ? .25f : 0, 1 - Mathf.Exp(-dt / .28f)); if (Mathf.Abs(tone - set) > .01f) Firm();
        Land(hips, 0); Land(chest, 1); bool rests = true; foreach (var p in parts) if (!p.b.isKinematic && (p.b.linearVelocity.sqrMagnitude > .02f || p.b.angularVelocity.sqrMagnitude > 1)) { rests = false; break; }
        still = rests ? still + dt : 0; if (!alive && !kept) if (still > .35f && age > .5f || age > 4 || hips.t.position.y < ground - 1) { Settled = true; foreach (var p in parts) if (!p.b.isKinematic) p.b.Sleep(); }
    }

    void Land(Part p, int i)
    {
        if (p == null || p.b.isKinematic) return; float v = p.b.linearVelocity.y; fast[i] = Mathf.Min(fast[i], v); if (v < fast[i] * .35f) return;
        if (fast[i] < -1.1f && p.t.position.y < ground + .45f * high) thump = Mathf.Max(thump, Mathf.Lerp(.35f, .9f, Mathf.InverseLerp(1.1f, 4, -fast[i]))); fast[i] = 0;
    }
    public float Thump() { float t = thump; thump = 0; return t; }
}
