using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(72)]
public class Ward : MonoBehaviour
{
    public const float Wide = .43f, Ahead = .36f, Raise = .14f; class Side { public Hand h; public float raise, off = 9, held, sway, turns, show, hit, hum; public bool on; public int mix; public Vector3 at, face, stay, went; public Vector2 spot; public Sheet body; }
    Game game; Player player; readonly Side[] both = { new(), new() }; int taught; static readonly Color Core = new(.86f, .80f, 1), Edge = new(.42f, .30f, 1.0f); public event System.Action<int, Enemy> Blocked;
    public static Ward Make(Game g)
    {
        var w = new GameObject("Ward").AddComponent<Ward>(); w.transform.SetParent(g.transform); w.game = g; w.player = g.player; w.both[0].h = g.player.left; w.both[1].h = g.player.right; foreach (var s in w.both) s.body = new Sheet("Shield", w.transform, g.clearMat); g.rounds.Wounded += _ => { if (w.taught < 2 && !w.Up && g.player.Hands) { w.taught++; Hint.Say("Hold a closed fist up in front of you to make a shield", 4); } }; return w;
    }
    void OnDestroy() { foreach (var s in both) s.body?.Free(); }
    public bool Up => both[0].on || both[1].on; public bool On(Hand h) => both[h.left ? 0 : 1].on; public int Mix => both[0].on ? both[0].mix : both[1].mix;

    bool Poses(Hand h, bool was)
    {
        if (!h.tracked || h.Unseen || h.Full || h.call || h.Hurting || !h.Fist || h.Fingers_ != 0 || !was && player.Rested(h) < .5f || h == player.Arm && (player.Armed || player.sword.Bent) || player.paused) return false; var flat = Vector3.ProjectOnPlane(player.Aiming, Vector3.up).normalized; var to = h.palm - player.Head; float slack = was ? .25f : 0;
        return Vector3.Dot(h.Fingers, Vector3.up) > .60f - slack && Vector3.Dot(h.Facing, flat) < .25f + slack && Vector3.Dot(to, flat) > .20f - slack * .3f && to.y > -.55f - slack * .3f && (h.speed - player.Drift).magnitude < (was ? 2.6f : 1.1f);
    }
    int Element(Hand h) { int own = game.fists.On(h).mix; return own > 0 ? own : game.magic.OnBlade; }

    void LateUpdate()
    {
        float dt = Time.deltaTime; if (dt <= 0) return; var magic = game.magic;
        foreach (var s in both)
        {
            var h = s.h; var go = h.speed - player.Drift; s.turns = Mathf.Max(0, s.turns - dt * 1.2f); if (go.magnitude > .3f) { if (Vector3.Dot(go, s.went) < 0) s.turns++; s.went = go; } bool poses = Poses(h, s.on) && s.turns < 2; s.raise = poses ? s.raise + dt : 0; s.off = poses ? 0 : s.off + dt;
            var where = h.palm - player.Head; if (!poses || (where - s.stay).magnitude > .06f) { s.stay = where; s.held = 0; } else s.held += dt; var o = h.left ? player.right : player.left; s.sway = Mathf.Max(s.sway - dt * 1.2f, o.tracked ? Mathf.Min((o.speed - player.Drift).magnitude, 1) : 0); bool sways = player.Running || s.sway > .35f; if (!s.on && s.raise > Raise && s.held > (sways ? .45f : .10f)) { if (magic.Endless || magic.charge > .05f) { s.on = true; s.mix = Element(h); s.hit = 0; Sounds.Now?.Play("shield", h.palm, .9f); if (s.mix > 0) game.magic.Say("sign", h.palm, .7f, s.mix); } else if (s.raise < Raise + dt * 1.5f) Sounds.Now?.Play("empty", h.palm); }
            if (s.on) { if (!magic.Endless) magic.charge = Mathf.Max(0, magic.charge - dt * Tuning.WardCost); int now = Element(h); if (now > 0) s.mix = now; if (s.off > .16f || !magic.Endless && magic.charge <= 0) { s.on = false; Sounds.Now?.Play("unshield", s.at, .7f); } }
            s.show = Mathf.MoveTowards(s.show, s.on ? 1 : 0, dt / (s.on ? .22f : .26f)); s.hit = Mathf.MoveTowards(s.hit, 0, dt * 3.2f); s.body.Clear(); if (s.show > 0) { Place(s, dt); if (s.on) Works(s, dt); Shape(s); } (s.body.core, s.body.edge) = s.mix > 0 ? ((Color?)null, (Color?)null) : (Core, Edge); s.body.Draw(s.mix > 0 ? s.mix : 2, new(0, 0, 0, 1));
        }
    }
    void Place(Side s, float dt)
    {
        var flat = Vector3.ProjectOnPlane(player.Aiming, Vector3.up).normalized; var out_ = Vector3.ProjectOnPlane(s.h.palm - player.Head, Vector3.up).normalized; var face = (flat * .65f + out_ * .5f + Vector3.up * .05f).normalized; var at = s.h.palm + face * Ahead + Vector3.up * .02f; bool fresh = s.face == Vector3.zero || (s.at - at).magnitude > 1; float k = fresh ? 1 : 1 - Mathf.Exp(-dt * 20); s.face = fresh ? face : Vector3.Slerp(s.face, face, k).normalized; s.at = fresh ? at : Vector3.Lerp(s.at, at, k);
    }
    void Shape(Side s)
    {
        const int Round = 33, Rings = 6; var x = Vector3.Cross(Vector3.up, s.face).normalized; var y = Vector3.Cross(s.face, x); float big = Wide * Mathf.Lerp(.72f, 1, Mathf.SmoothStep(0, 1, s.show)) * (s.mix is 8 or 13 or 9 ? 1.12f : 1); var c = new Color(Mathf.SmoothStep(0, 1, s.show), s.hit, 0, 1);
        for (int i = 0; i < Round; i++) { float a = i * Mathf.PI * 2 / (Round - 1); for (int j = 0; j < Rings; j++) { float r = j / (Rings - 1f); float u = Mathf.Cos(a) * r, v = Mathf.Sin(a) * r; s.body.Add(s.at + (x * u + y * v) * big - s.face * (r * r * .13f), new(u, v, s.spot.x, s.spot.y), c); } } s.body.Weave(0, Round, Rings);
    }

    bool Covers(Side s, Vector3 at, Vector3 way)
    {
        var from = Vector3.ProjectOnPlane(-way, Vector3.up); var to = Vector3.ProjectOnPlane(at - player.Head, Vector3.up); var f = Vector3.ProjectOnPlane(s.face, Vector3.up); return s.on && s.show > .35f && (from.sqrMagnitude > .01f && Vector3.Angle(from, f) < 62 || to.sqrMagnitude > .01f && Vector3.Angle(to, f) < 48 && Vector3.Dot(from, f) > -.3f * from.magnitude);
    }
    public bool Blocks(Vector3 at, Vector3 way)
    {
        foreach (var s in both) if (s.on && s.show > .35f) { Enemy who = null; float near = 3.4f; foreach (var e in game.rounds.Alive) if (e && e.Alive) { float d = (e.Chest - s.at).magnitude + (e.Now == Enemy.State.Striking ? 0 : 1); if (d < near) { near = d; who = e; } } bool faced = who && who.Now == Enemy.State.Striking && Vector3.Angle(Vector3.ProjectOnPlane(who.Chest - player.Head, Vector3.up), Vector3.ProjectOnPlane(s.face, Vector3.up)) < 68; if (!faced && !Covers(s, at, way)) continue; Struck(s, at, who); return true; } return false;
    }
    void Struck(Side s, Vector3 at, Enemy who)
    {
        var x = Vector3.Cross(Vector3.up, s.face).normalized; var y = Vector3.Cross(s.face, x); s.spot = Vector2.ClampMagnitude(new Vector2(Vector3.Dot(at - s.at, x), Vector3.Dot(at - s.at, y)) / Wide, .8f); s.hit = 1; var on = s.at + (x * s.spot.x + y * s.spot.y) * Wide; bool stone = (s.mix & Elements.Stone) != 0; if (!game.magic.Endless && !stone) game.magic.charge = Mathf.Max(0, game.magic.charge - Tuning.WardHit); s.h.Jolt(-s.face * 1.2f); Sounds.Now?.Play("shieldhit", on, 1, stone ? .8f : 1); var c = s.mix > 0 ? Elements.All[s.mix] : null; Glint.Flash(on, c != null ? Color.Lerp(c.core, c.edge, .5f) : Edge, 4, .3f); Effects.Now?.Burst(on, c != null ? c.core * 2 : new(1.6f, 1.3f, 3), 16, 1.8f, .004f, .2f);
        if ((s.mix & Elements.Water) != 0) { game.rounds.health = Mathf.Min(Rounds.Full, game.rounds.health + Tuning.WardHeal); for (int i = 0; i < 14; i++) Effects.Now?.Wisp(4, s.at + Random.insideUnitSphere * .3f, (player.Head + Vector3.down * .4f - s.at) * 2, .06f); }
        if (who) { var back = Vector3.ProjectOnPlane(who.Chest - player.Head, Vector3.up).normalized; if (s.mix > 0) { Spell.Work(s.mix, who, .30f, back); who.Afflict(s.mix, Tuning.AilFor * .8f); if (Elements.All[s.mix].jumps > 0) Spell.Bolt(on, who.Chest, s.mix); } if (who.Alive) who.Stagger(back * ((s.mix & Elements.Wind) != 0 ? 2.0f : stone ? 1.7f : .8f)); } Blocked?.Invoke(s.mix, who);
    }
    public bool Meets(Spell bolt, Vector3 a, Vector3 b)
    {
        foreach (var s in both)
        {
            if (!s.on || s.show < .35f) continue; float da = Vector3.Dot(a - s.at, s.face), db = Vector3.Dot(b - s.at, s.face); if (da < -.05f || db > .12f || Vector3.ProjectOnPlane(Vector3.Lerp(a, b, da / Mathf.Max(da - db, .001f)) - s.at, s.face).magnitude > Wide * 1.35f) continue; Struck(s, b, null);
            if ((s.mix & Elements.Wind) != 0) { bolt.foe = false; bolt.speed = Vector3.Reflect(bolt.speed, s.face).normalized * Mathf.Max(bolt.speed.magnitude, 9); return false; } return true;
        } return false;
    }
    void Works(Side s, float dt)
    {
        int m = s.mix; Spell.Shine(m > 0 ? m : 7, s.at, .55f + s.hit); var fx = Effects.Now; if (m > 0 && Random.value < dt * 26) { var o = Random.insideUnitCircle.normalized * (Wide * .96f); var x = Vector3.Cross(Vector3.up, s.face).normalized; fx?.Wisp(m, s.at + x * o.x + Vector3.up * o.y, s.face * .4f + Random.insideUnitSphere * .2f, .05f); }
        bool wind = (m & Elements.Wind) != 0, fire = (m & Elements.Fire) != 0, cold = m is 6 or 14; if (wind) for (s.hum += dt * 34; s.hum > 1; s.hum--) fx?.Wisp(2, s.at + Random.insideUnitSphere * .3f, s.face * Random.Range(3f, 6) + Random.insideUnitSphere * .7f, .10f); if (!wind && !fire && !cold) return;
        foreach (var e in game.rounds.Alive) { if (!e || !e.Alive) continue; var to = Vector3.ProjectOnPlane(e.Chest - player.Head, Vector3.up); float far = to.magnitude; if (far > 3.6f || Vector3.Angle(to, Vector3.ProjectOnPlane(s.face, Vector3.up)) > 48) continue; if (wind) e.Drive(to / far * (Tuning.WardGust * Mathf.InverseLerp(3.9f, 1.2f, far) * dt)); if (fire && far < 1.5f) e.burning = Mathf.Max(e.burning, 1); if (cold && far < 2) e.slowed = Mathf.Max(e.slowed, .6f); }
    }
}
