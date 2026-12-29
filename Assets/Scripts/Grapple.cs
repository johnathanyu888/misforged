using UnityEngine;

[DefaultExecutionOrder(40)]
public class Grapple : MonoBehaviour
{
    public class Hold { public Hand h; public Enemy e; public Rigidbody grip, part; public ConfigurableJoint j; public float far, reach, strain, age; public Vector3 to; public bool Force => far > 0; }
    class Aim { public Enemy e; public float age, ready, shoved, push, hard; public Vector3 v, on; public Enemy hit; }
    readonly Aim[] aims = { new(), new() }; Aim On(Hand h) => aims[h.left ? 0 : 1]; Game game; Player player; public event System.Action<string, Enemy> Did;
    public static Grapple Make(Game g) { var c = new GameObject("Grapple").AddComponent<Grapple>(); c.transform.SetParent(g.transform); c.game = g; c.player = g.player; return c; }

    bool Able(Hand h) => h.tracked && !h.Unseen && !h.Full && !h.call && !h.Hurting && !(h == player.Arm && player.Armed) && !player.paused && player.Rested(h) > .5f;
    Enemy Near(Hand h, float within, out Vector3 on)
    {
        Enemy best = null; on = default; var at = h.palm + h.Facing * .035f + h.Fingers * .02f; foreach (var e in game.rounds.Alive) { if (!e || !e.Alive || (e.Chest - at).sqrMagnitude > 4) continue; float d = e.Gap(at, out var p); if (d < within && Vector3.Dot(p - h.palm, h.Facing) > -.012f) { within = d; best = e; on = p; } } return best;
    }
    public bool Within(Hand h) => Able(h) && Near(h, Tuning.GrabNear + .02f, out _);

    public bool Grab(Hand h)
    {
        if (!Able(h)) return false; if ((h.speed - player.Drift).magnitude < Tuning.GrabCalm && Near(h, Tuning.GrabNear, out var on) is { } e) { Take(h, e, on, 0); return true; }
        var a = On(h); if (a.ready <= 0 || !a.e || !a.e.Alive) return false; if (!game.magic.Endless && game.magic.charge < .1f) { Sounds.Now?.Play("empty", h.palm); a.ready = 0; return false; } Take(h, a.e, a.e.Chest, (a.e.Chest - Shoulder(h)).magnitude); a.ready = 0; return true;
    }
    Vector3 Shoulder(Hand h) => Hand.Shoulder(player.Eye, h.left);

    void Take(Hand h, Enemy e, Vector3 on, float far)
    {
        e.Topple(Vector3.zero); if (!e.Doll) return; var part = e.Doll.Nearest(on); if (!part) return; if (part.isKinematic) part.isKinematic = false;
        var g = new GameObject("Grip").AddComponent<Rigidbody>(); g.transform.SetParent(transform); g.isKinematic = true; g.position = g.transform.position = on; var j = part.gameObject.AddComponent<ConfigurableJoint>(); j.autoConfigureConnectedAnchor = false; j.connectedBody = g; j.anchor = part.transform.InverseTransformPoint(on); j.connectedAnchor = Vector3.zero; j.enablePreprocessing = false;
        float m = Mathf.Clamp(e.kind.mass, 30, 120); var d = new JointDrive { positionSpring = m * (far > 0 ? 40 : 130), positionDamper = m * (far > 0 ? 11 : 17), maximumForce = Mathf.Min(m * 42, 3200) }; j.xDrive = j.yDrive = j.zDrive = d; j.rotationDriveMode = RotationDriveMode.Slerp; j.slerpDrive = new JointDrive { positionDamper = m * .10f, maximumForce = 400 };
        h.foe = new Hold { h = h, e = e, grip = g, part = part, j = j, far = far, reach = Mathf.Max((h.palm - Shoulder(h)).magnitude, .2f), to = on }; e.Doll.kept = true; e.Cry("held"); Sounds.Now?.Play(far > 0 ? "pull" : "grab", on, 1); if (far > 0) Effects.Now?.Burst(on, new(1.1f, .7f, 2.6f), 22, 1.4f, .006f, .3f); Did?.Invoke(far > 0 ? "force" : "grab", e);
    }

    public void Free(Hand h, bool throws)
    {
        var o = h.foe; if (o == null) return; h.foe = null; if (o.j) Destroy(o.j); if (o.grip) Destroy(o.grip.gameObject); var other = h.left ? player.right : player.left; if (!o.e || !o.e.Doll || other.foe is { } two && two.e == o.e) return; o.e.Doll.kept = false;
        var v = h.Swipe - player.Drift; float quick = v.magnitude; if (!throws || quick < 1) { o.e.Fling(o.e.Doll.Speed); return; } float most = Tuning.HeaveMost * (o.Force ? 1.15f : 1), light = Mathf.Clamp(Mathf.Sqrt(75 / o.e.kind.mass), .7f, 1.3f);
        var way = v.normalized; float near = 16; Vector3? hit = null; foreach (var x in game.rounds.Alive) if (x && x != o.e && x.Alive) { var to = x.Chest - o.e.Chest; float a = Vector3.Angle(Vector3.ProjectOnPlane(to, Vector3.up), Vector3.ProjectOnPlane(v, Vector3.up)); if (to.magnitude < 6 && a < near) { near = a; hit = to; } }
        float go = Mathf.Min(quick * (o.Force ? 2.2f : 1.55f) * light, most); if (hit is { } at) { var flat = Vector3.ProjectOnPlane(at, Vector3.up); go = Mathf.Max(go, 3.5f); float t = flat.magnitude / go; o.e.Fling(flat.normalized * go + Vector3.up * Mathf.Clamp(at.y / t + 4.9f * t, -3, 4)); } else o.e.Fling(way * go + Vector3.up * Mathf.Min(quick * .3f, 1.4f)); Sounds.Now?.Play("throw", h.palm, .8f); h.Used(); Did?.Invoke("throw", o.e);
    }

    void Update()
    {
        float dt = Time.deltaTime; if (dt <= 0) return; foreach (var h in new[] { player.left, player.right }) { Keep(h, dt); Point(h, dt); Shove(h, dt); }
    }
    void Keep(Hand h, float dt)
    {
        var o = h.foe; if (o == null) return; if (!o.part || !o.e || !o.e.Doll || !o.j) { h.foe = null; if (o.grip) Destroy(o.grip.gameObject); if (o.e && o.e.Doll) o.e.Doll.kept = false; return; }
        if (!h.tracked || !h.Fist || h.Hurting || player.paused || game.rounds.health <= 0) { Free(h, h.tracked && !h.Hurting && !player.paused); return; } o.age += dt;
        if (o.Force)
        {
            var from = Shoulder(h); var way = h.palm - from; float k = Mathf.Clamp(way.magnitude / o.reach, .5f, 1.35f); o.to = from + way.normalized * Mathf.Clamp(o.far * k * k, 1.1f, 7) + Vector3.up * .08f; o.to.y = Mathf.Clamp(o.to.y, .9f, 2.3f); if (!game.magic.Endless && (game.magic.charge -= dt * Tuning.ForceGrip) <= 0) { game.magic.charge = 0; Free(h, false); return; }
            var c = o.e.Chest; if (Random.value < dt * 45) Effects.Now?.Spark(c + Random.insideUnitSphere * .35f, Random.insideUnitSphere * .5f + Vector3.up * .3f, new(1.1f, .7f, 2.6f), .5f, .005f);
        }
        else { o.to = h.palm + h.Facing * .035f + h.Fingers * .02f; h.Jolt((o.part.worldCenterOfMass - o.to) * (dt * 3)); }
        float off = (o.part.transform.TransformPoint(o.j.anchor) - o.to).magnitude; o.strain = off > (o.Force ? 3.2f : .42f) && o.age > .4f ? o.strain + dt : 0; if (o.strain > .25f) Free(h, false);
    }
    void FixedUpdate() { foreach (var h in new[] { player.left, player.right }) if (h.foe is { } o && o.grip) o.grip.MovePosition(Vector3.MoveTowards(o.grip.position, o.to, Time.fixedDeltaTime * 14)); }

    void Point(Hand h, float dt)
    {
        var a = On(h); a.ready -= dt; if (h.foe != null) { h.lifts = h.foe.Force ? 1 : 0; a.age = 0; return; } Enemy best = null; float least = 99;
        if (Able(h) && game.rounds.Alive.Count > 0) foreach (var e in game.rounds.Alive) { if (!e || !e.Alive) continue; float far = (e.Chest - h.palm).magnitude; if (far < 1.1f || far > 8 || !player.Means(h, e.Chest, 14) || Physics.Linecast(player.Head, e.Chest, out var wall, 1 << Sword.Stops) && !wall.collider.GetComponentInParent<Enemy>()) continue; float s = player.Toward(h, e.Chest) - (e == a.e ? 4 : 0); if (s < least) { least = s; best = e; } }
        if (best) { a.age = best == a.e ? a.age + dt : 0; a.e = best; if (a.age > .45f) a.ready = .45f; } else a.age = Mathf.Max(0, a.age - dt * 3); h.lifts = a.ready > 0 && a.e ? 1 : Mathf.Clamp01(a.age / .45f) * .6f;
        if (a.ready > 0 && a.e && a.e.Alive) { var c = a.e.Chest; Effects.Now?.Glyph(0, c - player.Aiming * .28f, -player.Aiming, .7f, .34f); if (Random.value < dt * 26) Effects.Now?.Spark(c + Random.insideUnitSphere * .3f, Vector3.up * .5f, new(1.1f, .7f, 2.6f), .4f, .004f); }
    }

    void Shove(Hand h, float dt)
    {
        var a = On(h); a.shoved -= dt; var v = h.speed - player.Drift; float hard = Vector3.Dot(v, h.Facing);
        if (a.push > 0) { if (hard > a.hard) { a.hard = hard; a.v = v; } if ((a.push -= dt) > 0) return; a.shoved = .6f; if (a.hit && a.hit.Alive) Pushed(h, a.hit, a.on, a.v, a.hard); return; }
        if (a.shoved > 0 || !Able(h) || h.Curl4 > .36f || hard < Tuning.ShoveFrom || hard < v.magnitude * .6f || Near(h, .06f + Mathf.Clamp(hard * .02f, 0, .07f), out var on) is not { } e) return; a.push = .05f; a.hard = hard; a.v = v; a.hit = e; a.on = on;
    }
    void Pushed(Hand h, Enemy e, Vector3 on, Vector3 v, float hard)
    {
        h.Used(); h.Jolt(-v * .3f); Sounds.Now?.Play("punch", on, .7f, .8f); Effects.Now?.Punch(on, v, .25f, false); var push = Vector3.ProjectOnPlane(v, Vector3.up).normalized * (hard * Mathf.Clamp(Mathf.Sqrt(75 / e.kind.mass), .6f, 1.4f)); if (hard > Tuning.ShoveFells || e.Now == Enemy.State.Reeling) e.Topple(push * .85f); else e.Stagger(push * .55f); Did?.Invoke("shove", e);
    }
    void OnDisable() { foreach (var h in new[] { player.left, player.right }) if (h != null) h.foe = null; }
}
