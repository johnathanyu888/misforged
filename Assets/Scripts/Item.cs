using System.Collections.Generic;
using UnityEngine;

public class Item : MonoBehaviour
{
    public static readonly List<Item> All = new();
    public string kind; public Hand by; public Vector3 grip; public Quaternion rest = Quaternion.identity; public Vector3 home; public Quaternion homeTurn; public bool tool;
    public bool shaft, keep, guided, jaws, roams; public float rich = 1; public float thick = .015f, slant = Gauntlet.Sword; public System.Func<Item, bool> Put;
    public Rigidbody body; float flying;
    public Hand called; public float free = -9;

    Rigidbody own; Collider[] shell; string voice; bool firm, spared; Vector3 was, vel, spin; Quaternion wasTurn; float knocked, snag, lost;

    void OnEnable() => All.Add(this);
    void OnDisable() { All.Remove(this); if (by != null && by.held == this) by.held = null; by = null; if (called != null) { called.call = null; called = null; } }
    void Start() => Solid();

    void Solid()
    {
        if (own) return; own = gameObject.AddComponent<Rigidbody>(); own.isKinematic = true; voice = Stuff.Solid(gameObject, own, kind); shell = GetComponents<Collider>(); foreach (var c in shell) c.enabled = false; own.maxAngularVelocity = 40; own.maxDepenetrationVelocity = 1.5f; own.angularDamping = .2f;
    }
    void Firm(bool on, bool loose = false)
    {
        firm = on; spared = false; foreach (var c in shell) c.enabled = on; own.useGravity = true;
        if (loose) { own.isKinematic = false; own.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; own.interpolation = RigidbodyInterpolation.Interpolate; } else { own.interpolation = RigidbodyInterpolation.None; own.collisionDetectionMode = CollisionDetectionMode.Discrete; own.isKinematic = true; }
    }
    void Spare() { var feet = Game.Now.player.GetComponent<CharacterController>(); if (!feet) return; spared = true; foreach (var c in shell) Physics.IgnoreCollision(c, feet); }
    public void Loosen(Vector3 speed, Vector3 turn) { Solid(); body = own; Firm(true, true); Spare(); own.linearVelocity = speed; own.angularVelocity = turn; }
    public void Home()
    {
        if (called != null) { called.call = null; called = null; } lost = 0; if (tool) { if (own) Firm(true); body = null; transform.SetPositionAndRotation(home, homeTurn); return; }
        var flat = Vector3.ClampMagnitude(new(home.x, 0, home.z), 8); transform.position = home = new(flat.x, Mathf.Max(home.y, .3f), flat.z); Loosen(Vector3.zero, Vector3.zero);
    }

    public void Take(Hand h) { if (called != null) { called.call = null; called = null; } by = h; h.held = this; set = null; Sounds.Now?.Play("grab", h.palm, .5f); Sounds.Now?.Play("grab-" + Sounds.Of(this), h.palm, .7f); Near(h); flying = .16f; vel = spin = Vector3.zero; if (keep) rest = Quaternion.Inverse(h.turn) * transform.rotation; if (own) Firm(false); }
    public void Light(Material halo) { foreach (var r in GetComponentsInChildren<MeshRenderer>()) { var m = new List<Material>(r.sharedMaterials); m.RemoveAll(x => x == Game.Now.haloMat); if (guided) halo = Game.Now.haloMat; if (halo) m.Add(halo); r.sharedMaterials = m.ToArray(); } }
    public void Call(Hand h) { called = h; h.call = this; snag = 0; since = Time.time; Loosen(Vector3.zero, Vector3.zero); own.useGravity = false; }
    float since; public void Uncall() { if (called != null) called.call = null; called = null; free = Time.time; if (!own) return; own.useGravity = true; own.linearVelocity = Vector3.ClampMagnitude(own.linearVelocity, 3); }
    void FixedUpdate()
    {
        if (called == null || !own) return; float t = Time.time, dt = Time.fixedDeltaTime, a = Mathf.Clamp(45 / own.mass, 5, 22); var at = own.position; var way = called.palm + called.Facing * .13f + Vector3.up * (Mathf.Sin(t * 3) * .012f) - at; float d = way.magnitude; var now = own.GetPointVelocity(at); float build = Mathf.Clamp01((t - since) / Tuning.PullBuild), rise = build * build * build;
        if (build >= 1 && d > .35f && (now.sqrMagnitude < .04f || Physics.Raycast(at, way, d - .3f, 1 << Sword.Stops))) snag = .3f; else snag -= dt;
        var go = way.normalized * Mathf.Min(Mathf.Sqrt(a * d), d * 8, Mathf.Lerp(.12f, Tuning.PullTop, rise)) + Vector3.up * Mathf.Lerp(.22f, Mathf.Min(d * .35f, 1), rise) + Vector3.Cross(Vector3.up, way.normalized) * (Mathf.Sin(t * 4.3f) * .25f * Mathf.Clamp01(d)); if (snag > 0) go = Physics.Raycast(at, Vector3.up, .35f, 1 << Sword.Stops) ? Vector3.ProjectOnPlane(way, Vector3.up).normalized * 1.2f : Vector3.up * 1.5f + go * .2f;
        var turn = Vector3.MoveTowards(own.angularVelocity, new(.36f + .3f * Mathf.Sin(t * 2.1f), 1.2f, .24f), 5 * dt); own.angularVelocity = turn; own.linearVelocity = Vector3.MoveTowards(now, go, a * dt) - Vector3.Cross(turn, at - own.worldCenterOfMass);
    }
    void Glow() { if (Random.value < Time.deltaTime * 40) Effects.Now?.Spark(transform.position + Random.insideUnitSphere * .07f, (called.palm - transform.position).normalized * (.5f + (called.palm - transform.position).magnitude) + Random.insideUnitSphere * .25f, new(1.1f, .7f, 2.6f), .45f, .004f); }
    public void Drop(Vector3 push)
    {
        free = Time.time; bool let = push != default || by != null && by.Opened;
        if (by != null && by.held == this) by.held = null; var hand = by; by = null; if (hand != null && hand.tracked && hand.Opened | push != default) { spin = Vector3.ClampMagnitude(hand.Twist, 14); vel = hand.Flick + Vector3.Cross(spin, Middle - hand.palm) * .5f; } if (Put != null && vel.y < 1 && Put(this)) return; if (tool && !let && !roams) { Home(); return; }
        var eye = Game.Now.player.Head; var mid = Middle; if (Physics.Linecast(eye, mid, out var hit, 1 << Sword.Stops)) transform.position += hit.point + hit.normal * .08f - mid;
        Loosen(Vector3.ClampMagnitude(vel, 12), Vector3.ClampMagnitude(spin, 25));
    }
    public bool Aloft => own && !own.isKinematic && called == null && Time.time < free + 2.5f && own.linearVelocity.sqrMagnitude > .5f; public Vector3 Going => own ? own.linearVelocity : Vector3.zero;
    public Vector3 Middle => own ? transform.position + transform.rotation * own.centerOfMass : transform.position;
    void Feel(float dt)
    {
        if (!own || by == null || dt <= 0) return; var c = Middle; var turn = transform.rotation;
        if (flying <= 0) { (turn * Quaternion.Inverse(wasTurn)).ToAngleAxis(out float a, out var axis); if (a > 180) a -= 360; float k = 1 - Mathf.Exp(-dt * 30); vel = Vector3.Lerp(vel, (c - was) / dt, k); spin = Vector3.Lerp(spin, axis * (a * Mathf.Deg2Rad / dt), k); } was = c; wasTurn = turn;
        if (head <= 0) { float heft = own.mass / (own.mass + 4); by.Jolt((Physics.gravity - Vector3.ClampMagnitude(vel, 3) * 10) * (heft * dt)); }
        if (by.tracked && by.Curl4 < .22f && vel.sqrMagnitude > 2.25f) Drop(vel);
    }
    void OnCollisionEnter(Collision c)
    {
        if (Time.time < knocked || c.contactCount == 0) return; var p = c.GetContact(0); float v = Mathf.Abs(Vector3.Dot(c.relativeVelocity, p.normal)); if (v < .5f) return; knocked = Time.time + .12f; Sounds.Now?.Play("drop-" + Sounds.Of(this), p.point, Mathf.Clamp(Mathf.Sqrt(.5f * own.mass * v * v) * .22f, .05f, 1));
    }

    public Vector3 Nearest(Vector3 at)
    {
        var best = transform.TransformPoint(grip); float d = (best - at).sqrMagnitude; if (pair > 0) { var o = transform.TransformPoint(new(-grip.x, grip.y, grip.z)); if ((o - at).sqrMagnitude < d) { best = o; d = (o - at).sqrMagnitude; } } if (shell != null) foreach (var c in shell) if (c && c.enabled) { var p = c is MeshCollider { convex: false } ? c.bounds.ClosestPoint(at) : c.ClosestPoint(at); if ((p - at).sqrMagnitude < d) { best = p; d = (p - at).sqrMagnitude; } } return best;
    }
    public float Gap(Vector3 at)
    {
        float d = (transform.TransformPoint(grip) - at).magnitude; if (pair > 0) d = Mathf.Min(d, (transform.TransformPoint(new(-grip.x, grip.y, grip.z)) - at).magnitude); if (shell != null) foreach (var c in shell) if (c && c.enabled) d = Mathf.Min(d, ((c is MeshCollider { convex: false } ? c.bounds.ClosestPoint(at) : c.ClosestPoint(at)) - at).magnitude); return d;
    }
    public static Item Touch(Hand h, float room = .10f) { Item best = null; var at = h.palm + h.Facing * .03f; foreach (var i in All) { if (i.by != null || i.on || i.called != null || (i.transform.position - at).sqrMagnitude > 1) continue; float d = i.Gap(at); if (d < room) { room = d; best = i; } } return best; }
    public static Item Reach(Vector3 from, Vector3 way, float far, float wide = 24)
    {
        Item best = null; float score = 1e9f; foreach (var i in All) { if (i.by != null) continue; var to = i.transform.position - from; float d = to.magnitude; if (d > far) continue; float off = d < .18f ? 0 : Vector3.Angle(way, to); if (off > wide) continue; float s = off + d * 6; if (s < score) { score = s; best = i; } } return best;
    }

    [System.NonSerialized] public float pair; [System.NonSerialized] public Quaternion? set;
    public void Near(Hand h) { if (pair > 0) grip.x = (h.tracked ? transform.InverseTransformPoint(h.palm).x < 0 : h.left) ? -pair : pair; }
    Quaternion Span(Quaternion q)
    {
        if (pair <= 0 || !by.tracked) return q; var o = by == Game.Now.player.right ? Game.Now.player.left : Game.Now.player.right; if (!o.tracked || !o.Fist || o.held) return q; var far = q * Vector3.right * (-2 * grip.x * transform.localScale.x); var to = o.palm - by.palm; return (to - far).magnitude > .16f ? q : Quaternion.FromToRotation(far, to) * q;
    }
    public Item on; public float onAt; [System.NonSerialized] public System.Func<(Vector3, Quaternion)> pin; public System.Func<Hand, bool> Refuse;
    (Vector3 p, Quaternion q) Pose() { if (pin != null) return pin(); if (on) { var (a, b) = on.Pose(); return (a + b * Vector3.up * onAt, b); } var q = set is { } fixedTurn && !by.tracked ? fixedTurn : Span((shaft ? Gauntlet.ToSword(by.turn, by.left, slant) : by.turn) * rest); return (by.palm + by.kick - q * Vector3.Scale(grip, transform.localScale), q); }
    public void Clasp(Item tool, float at) { on = tool; onAt = at; flying = .16f; }


    [System.NonSerialized] public float head; public System.Func<Vector3, float> Ground;
    public System.Func<Vector3, float, float> Landed; Vector3 at, going, aimWas, gripWas; bool swings;
    Quaternion Swing(Vector3 p, Quaternion q, float dt)
    {
        var g = p + q * Vector3.Scale(grip, transform.localScale); var way = q * Vector3.up; var aim = g + way * head; if (!swings || (aim - aimWas).magnitude > .8f) { swings = true; at = aim; going = Vector3.zero; aimWas = aim; gripWas = g; }
        int n = Mathf.Clamp(Mathf.CeilToInt(dt / .003f), 1, 14); float h = dt / n; if (h <= 0) return Quaternion.FromToRotation(way, at - g) * q; var pull = (aim - aimWas) / dt; const float w = 40, soft = .6f;
        for (int i = 1; i <= n && by != null; i++)
        {
            float k = (float)i / n; Vector3 to = Vector3.Lerp(aimWas, aim, k), hand = Vector3.Lerp(gripWas, g, k); going += ((to - at) * (w * w) + (pull - going) * (2 * soft * w) + Physics.gravity) * h; at += going * h; float floor = Ground?.Invoke(at) ?? -99;
            if (at.y < floor) { at.y = floor; if (going.y < -.6f) { float hit = -going.y, back = Landed?.Invoke(at, hit) ?? .3f; going = new(going.x * .6f, hit * back, going.z * .6f); by?.Jolt(Vector3.up * hit * (.12f + .4f * back) - Vector3.ProjectOnPlane(way, Vector3.up) * hit * .10f); } else going.y = Mathf.Max(going.y, 0); }
            at = hand + (at - hand).normalized * head;
        }
        aimWas = aim; gripWas = g; return Quaternion.FromToRotation(way, at - g) * q;
    }

    void LateUpdate()
    {
        if (called != null) { Glow(); return; } if (by == null && (!on || on.by == null)) { swings = false; Idle(); return; } if (firm) Firm(false); var (p, q) = Pose();
        if (flying > 0) { flying -= Time.deltaTime; float k = 1 - Mathf.Clamp01(flying / .16f); transform.SetPositionAndRotation(Vector3.Lerp(transform.position, p, k), Quaternion.Slerp(transform.rotation, q, k)); } else if (head > 0 && by != null) { var g = by.palm + by.kick; q = Swing(p, q, Time.deltaTime); if (by != null) transform.SetPositionAndRotation(g - q * Vector3.Scale(grip, transform.localScale), q); } else transform.SetPositionAndRotation(p, q);
        Feel(Time.deltaTime);
    }
    float astray;
    void Idle()
    {
        if (!own) return; if (!firm) Firm(true); if (!spared) Spare(); if (own.isKinematic) return; var p = transform.position; astray = tool && !roams && p.y < .5f ? astray + Time.deltaTime : 0; if (astray > 2.5f) { astray = 0; Home(); return; } lost = p.x * p.x + p.z * p.z > 110 ? lost + Time.deltaTime : 0; if (p.y < -1 || lost > 2) Home();
    }
}
