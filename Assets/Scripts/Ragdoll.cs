using System.Collections.Generic;
using UnityEngine;

public class Ragdoll : MonoBehaviour
{
    public const int Layer = 9, Most = 3;
    static int busy; public static bool Free => busy < Most;
    class Part { public Transform t; public Rigidbody b; public ConfigurableJoint j; public float force; public bool low; }
    readonly List<Part> parts = new(); readonly List<Collider> solids = new(); readonly List<Transform> props = new(); readonly float[] fast = new float[2]; Part hips, chest, core; GameObject floor; float age, tone, set, still, ground, high, k, thump; bool kneels;
    public bool Settled { get; private set; }

    void OnEnable() => busy++;
    void OnDisable() => busy--;
    void OnDestroy() { if (floor) Destroy(floor); }

    public void Drop(Stance r, System.Func<Transform, bool> gone, float mass, float blade, float ground, Vector3 kick, float lever, bool kneels)
    {
        for (int i = 0; i < 32; i++) Physics.IgnoreLayerCollision(Layer, i, i != Layer && i != Sword.Stops);
        foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
        this.ground = ground; this.kneels = kneels; k = r.size / .963f; high = r.size * transform.lossyScale.y; float m = mass / 75;
        floor = new GameObject("Ground") { layer = Layer }; floor.transform.position = new(transform.position.x, ground - .5f, transform.position.z); floor.AddComponent<BoxCollider>().size = new(8, 1, 8);

        Part Body(Transform t, float kg, bool low = false)
        {
            if (!t || gone(t)) return null; t.gameObject.layer = Layer; var b = t.gameObject.AddComponent<Rigidbody>(); b.mass = kg * m; b.isKinematic = kneels && low; b.interpolation = RigidbodyInterpolation.Interpolate; b.linearDamping = .05f; b.angularDamping = .4f; b.maxAngularVelocity = 20; b.maxDepenetrationVelocity = 1.5f; b.solverIterations = 14; b.solverVelocityIterations = 4; b.sleepThreshold = .02f;
            var p = new Part { t = t, b = b, low = low }; parts.Add(p); return p;
        }
        void Solid(Collider c) => solids.Add(c);
        void Box(Transform t, Vector3 size, Vector3 at) { var c = t.gameObject.AddComponent<BoxCollider>(); c.size = size * k; c.center = at * k; Solid(c); }
        void Long(Transform t, float len, float wide) { var c = t.gameObject.AddComponent<CapsuleCollider>(); c.direction = 1; c.radius = wide * k; c.height = len + wide * k; c.center = Vector3.up * (len / 2); Solid(c); }
        void Tie(Part p, Part to, Vector3 axis, Vector3 up, Vector3 from, float min, float max, float y, float z, float force)
        {
            var j = p.j = p.t.gameObject.AddComponent<ConfigurableJoint>(); p.force = force * m; j.axis = p.t.InverseTransformDirection(axis); j.secondaryAxis = p.t.InverseTransformDirection(up); j.anchor = Vector3.zero; j.connectedBody = to.b; j.enablePreprocessing = false;
            j.xMotion = j.yMotion = j.zMotion = ConfigurableJointMotion.Locked; j.angularXMotion = ConfigurableJointMotion.Limited; j.angularYMotion = y > 0 ? ConfigurableJointMotion.Limited : ConfigurableJointMotion.Locked; j.angularZMotion = z > 0 ? ConfigurableJointMotion.Limited : ConfigurableJointMotion.Locked;
            float now = Vector3.SignedAngle(Vector3.ProjectOnPlane(from, axis), Vector3.ProjectOnPlane(p.t.up, axis), axis); j.lowAngularXLimit = new SoftJointLimit { limit = Mathf.Clamp(now - max, -175, -2) }; j.highAngularXLimit = new SoftJointLimit { limit = Mathf.Clamp(now - min, 2, 175) }; j.angularYLimit = new SoftJointLimit { limit = y }; j.angularZLimit = new SoftJointLimit { limit = z };
            j.projectionMode = JointProjectionMode.PositionAndRotation; j.projectionDistance = .03f; j.projectionAngle = 15;
        }
        void Hinge(Part p, Part to, float side, float y, float force) { Vector3 a = to.t.up, b = p.t.up, axis = Vector3.Angle(a, b) < 8 ? p.t.right * side : Vector3.Cross(a, b).normalized; Tie(p, to, axis, b, a, 0, 150, y, 0, force); }

        hips = Body(r.hips, 8.4f, true); Box(r.hips, new(.30f, .18f, .20f), Vector3.zero); core = hips;
        var spine = Body(r.spine, 12.2f); if (spine != null) { core = spine; Box(r.spine, new(.26f, .15f, .18f), new(0, .06f, 0)); Tie(spine, hips, r.hips.right, r.hips.up, r.hips.up, -20, 40, 15, 15, 160); }
        chest = Body(r.chest, 12); if (chest != null)
        {
            core = chest; Box(r.chest, new(.32f, .25f, .20f), new(0, .11f, 0)); Tie(chest, spine, r.spine.right, r.spine.up, r.spine.up, -20, 35, 20, 15, 140);
            var head = Body(r.neck, 5.2f); if (head != null) { var c = r.neck.gameObject.AddComponent<SphereCollider>(); c.radius = .10f * k; c.center = r.head.localPosition + r.head.localRotation * Vector3.up * (.09f * k); Solid(c); Tie(head, chest, r.chest.right, r.chest.up, r.chest.up, -45, 55, 50, 30, 18); }
            Reach(r.armR, r.foreR, r.handR, true); Reach(r.armL, r.foreL, r.handL, false);
        }
        Stand(r.legR, r.shinR, r.footR); Stand(r.legL, r.shinL, r.footL);

        void Reach(Transform a, Transform b, Transform c, bool right)
        {
            var arm = Body(a, 2.05f); if (arm == null) return; Long(a, b.localPosition.magnitude, .045f); Tie(arm, chest, -r.chest.right, r.chest.up, -r.chest.up, -50, 175, 60, 75, 35);
            bool guard = !right && r.shield; var fore = Body(b, right ? 1.2f : guard ? 5 : 1.65f); if (fore == null) return; Long(b, c.localPosition.magnitude + (right ? 0 : .08f * k), .038f); Hinge(fore, arm, -1, 30, 25); if (guard) { r.shield.gameObject.layer = Layer; Box(r.shield, new(.05f, .42f, .34f), Vector3.zero); }
            if (!right) return; var hand = Body(c, 1.9f); if (hand == null) return; var w = new GameObject("Weapon") { layer = Layer }; w.transform.SetParent(c, false); w.transform.localRotation = Quaternion.FromToRotation(Vector3.up, c.InverseTransformDirection(r.Weapon)); Long(w.transform, blade, .022f); Tie(hand, fore, b.right, b.up, b.up, -70, 70, 25, 40, 6);
        }
        void Stand(Transform a, Transform b, Transform c)
        {
            var leg = Body(a, 10.6f, true); if (leg == null) return; Long(a, b.localPosition.magnitude, .07f); Tie(leg, hips, -r.hips.right, r.hips.up, -r.hips.up, -20, 120, 30, 35, 150);
            var shin = Body(b, 3.25f, true); if (shin == null) return; props.Add(b); Long(b, c.localPosition.magnitude, .05f); Hinge(shin, leg, 1, 0, 140);
            var foot = Body(c, 1, true); if (foot == null) return; props.Add(c); var s = new GameObject("Sole") { layer = Layer }; s.transform.SetParent(c, false); s.transform.localRotation = r.Sole(c); Box(s.transform, new(.08f, .06f, .23f), new(0, -r.ankle * .963f + .035f, .05f)); Tie(foot, shin, -b.right, b.up, b.up, 16, 100, 15, 15, 60);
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
        Part best = null; float far = 1e9f; foreach (var p in parts) { float d = PlayerBody.Closest(at, at, p.t.position, p.t.position + p.t.up * (.2f * high), out _); if (d < far) { far = d; best = p; } }
        var take = Vector3.ClampMagnitude(push, best.b.mass * 4); best.b.AddForceAtPosition(take, at, ForceMode.Impulse); core.b.AddForce(Vector3.ClampMagnitude(push - take, core.b.mass * 4), ForceMode.Impulse);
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
        if (age > .12f) tone = Mathf.Lerp(tone, kneels ? .25f : 0, 1 - Mathf.Exp(-dt / .28f)); if (Mathf.Abs(tone - set) > .01f) Firm();
        Land(hips, 0); Land(chest, 1); bool rests = true; foreach (var p in parts) if (!p.b.isKinematic && (p.b.linearVelocity.sqrMagnitude > .02f || p.b.angularVelocity.sqrMagnitude > 1)) { rests = false; break; }
        still = rests ? still + dt : 0; if (still > .35f && age > .5f || age > 4 || hips.t.position.y < ground - 1) { Settled = true; foreach (var p in parts) if (!p.b.isKinematic) p.b.Sleep(); }
    }

    void Land(Part p, int i)
    {
        if (p == null || p.b.isKinematic) return; float v = p.b.linearVelocity.y; fast[i] = Mathf.Min(fast[i], v); if (v < fast[i] * .35f) return;
        if (fast[i] < -1.1f && p.t.position.y < ground + .45f * high) thump = Mathf.Max(thump, Mathf.Lerp(.35f, .9f, Mathf.InverseLerp(1.1f, 4, -fast[i]))); fast[i] = 0;
    }
    public float Thump() { float t = thump; thump = 0; return t; }
}
