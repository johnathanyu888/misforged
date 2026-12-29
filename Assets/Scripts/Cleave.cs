using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(70)]
public class Cleave : MonoBehaviour
{
    public const float Grace = .25f, Full = 1.15f, Keeps = 1.1f, Might = 3.2f; Game game; Player player; Sword sword; Sheet aura; float held, still, keeps, shed, flare, took, ran; bool begun; Vector3 was; Rift rift; int mix; Sheet wake; struct Past { public Vector3 a, b; public float at, hot, run; } struct Mark { public Vector3 at, go; public float age, life, size; } readonly List<Past> past = new(); readonly List<Mark> marks = new(); Vector3 hiltWas, tipWas; float glow, spill; const float Lasts = .46f; public static readonly Color GoldCore = new(2.1f, 1.62f, .92f), GoldEdge = new(1.55f, .82f, .16f), RedCore = new(2.2f, 1.25f, 1.25f), RedEdge = new(1.75f, .07f, .16f); static readonly int Ink = Shader.PropertyToID("_MfInk"); public static float Blot; float litAt; public float Inked { get; private set; } Sheet border;
    public float Charge => Ready ? 1 : Mathf.Clamp01((held - Grace) / (Full - Grace)); public bool Ready { get; private set; } public bool Swinging => rift; public bool Cocked { get; private set; } public System.Action<Rift> Opened;
    public static Cleave Make(Game g) { var c = new GameObject("Cleave").AddComponent<Cleave>(); c.transform.SetParent(g.transform); c.game = g; c.player = g.player; c.sword = g.player.sword; c.aura = new Sheet("Edge of space", c.transform, g.voidMat); c.wake = new Sheet("Sword aura", c.transform, g.voidMat); c.border = new Sheet("Ink border", c.transform, g.voidMat); Blot = 0; c.sword.Struck += c.Struck; return c; }
    void OnDestroy() { aura?.Free(); wake?.Free(); border?.Free(); Shader.SetGlobalVector(Ink, default); if (sword) sword.Struck -= Struck; }
    void Struck(Hit hit, Vector3 at, Vector3 way)
    {
        if (hit is Hit.None or Hit.Bash || way.sqrMagnitude < 4 || marks.Count > 6) return; float hard = Mathf.InverseLerp(2.5f, 12, way.magnitude); Glint.Flash(at - way.normalized * .15f, hit == Hit.Clang ? new Color(1, .85f, .6f) : Tint, 2.2f + 2.4f * hard, .32f, .9f); marks.Add(new() { at = at, go = way.normalized, life = hit == Hit.Clang ? .24f : .42f, size = (hit switch { Hit.Cut => .85f, Hit.Clang => .42f, _ => .55f }) * (.7f + .5f * hard) }); glow = Mathf.Max(glow, .8f); if (hit != Hit.Clang) Sounds.Now?.Play("inkhit", at, .55f + .45f * hard);
        for (int i = 0; i < 16 + 26 * hard; i++) Effects.Now?.Spark(at + Random.insideUnitSphere * .05f, way.normalized * Random.Range(-1f, 5.5f) * (.4f + hard) + Random.insideUnitSphere * 1.6f, Tint, Random.Range(.25f, .6f), Random.Range(.002f, .005f));
    }
    Color Tint => mix == 0 ? GoldCore * 1.5f : Effects.Now ? Effects.Now.BladeGlow * 1.6f : Color.white;
    void Aura(bool on, Vector3 hilt, Vector3 tip, Vector3 blade, float fast, float dt)
    {
        wake.Clear(); float now = Time.time; past.RemoveAll(p => now - p.at > Lasts); float push = Mathf.InverseLerp(3.4f, 9.5f, fast), streak = game.flow ? Mathf.Clamp01((game.flow.Power - 1) * 2) : 0; glow = Mathf.MoveTowards(glow, on ? Mathf.Max(push * .85f, game.rounds.Alive.Count > 0 ? .16f + .3f * streak : streak * .3f) : 0, dt * (push > glow ? 7 : 1.7f)); if (push > .3f && now > litAt) { litAt = now + .05f; Glint.Flash(tip, Tint, 2.6f * push, .13f, 1.1f); }
        if (on)
        {
            if (hiltWas != Vector3.zero && push > .02f && (!game.magic || game.magic.OnBlade == 0) && (tip - tipWas).magnitude < 1.6f) { int n = Mathf.Clamp(Mathf.CeilToInt((tip - tipWas).magnitude / .06f), 1, 10); for (int i = 1; i <= n; i++) { float k = i / (float)n; Vector3 h = Vector3.Lerp(hiltWas, hilt, k), way = Vector3.Slerp((tipWas - hiltWas).normalized, blade, k); float len = (tip - hilt).magnitude; var b = h + way * (len + .05f + .10f * push); past.Add(new() { a = h + way * (len * .22f), b = b, at = now - dt * (1 - k), hot = push, run = past.Count > 0 ? past[^1].run + (b - past[^1].b).magnitude : Random.value * 9 }); } if (past.Count > 90) past.RemoveRange(0, past.Count - 90); } hiltWas = hilt; tipWas = tip;
            for (spill += dt * (push * 110 + glow * 26); spill > 1; spill--) { var at = Vector3.Lerp(hilt, tip, Mathf.Sqrt(Random.value)); Effects.Now?.Spark(at + Random.insideUnitSphere * .02f, (was - lastSeen) / Mathf.Max(dt, .001f) * Random.Range(.05f, .30f) + Vector3.up * Random.Range(.1f, .5f) + Random.insideUnitSphere * .35f, Tint, Random.Range(.3f, .7f), Random.Range(.0018f, .0040f)); }
            if (glow > .03f && took < .05f) Wreathe(wake, hilt, tip, blade, glow, 0);
        }
        if (!on || rift) { hiltWas = default; if (rift) past.Clear(); }
        int from = wake.Count; for (int i = 0; i < past.Count; i++) { var p = past[i]; float old = (now - p.at) / Lasts, end = Mathf.Clamp01((past.Count - 1 - i) / 2f + .4f); var up = Vector3.up * (.05f * old); var c = new Color(old, p.hot * end, 1, 1); wake.Add(p.a + up, new(p.run, 0, 0, 0), c); wake.Add(p.b + up + (p.b - p.a) * (.05f * old), new(p.run, 1, 0, 0), c); } if (past.Count > 1) wake.Weave(from, past.Count, 2);
        var eye = Camera.main.transform.position; for (int i = marks.Count - 1; i >= 0; i--) { var m = marks[i]; m.age += dt; marks[i] = m; if (m.age >= m.life) { marks.RemoveAt(i); continue; } var look = (eye - m.at).normalized; var x = Vector3.ProjectOnPlane(m.go, look); x = (x.sqrMagnitude > .01f ? x.normalized : Vector3.Cross(look, Vector3.up)) * m.size; var y = Vector3.Cross(look, x) * .75f; float seed = Mathf.Repeat(m.at.x * 7.3f + m.at.z * 3.1f, 1); var at = m.at + look * .08f; int q = wake.Count; var c = new Color(.12f + .88f * m.age / m.life, 0, .5f, Effects.Now && !Effects.Now.Flashes ? .35f : 1); wake.Add(at - x - y, new(-1, -1, seed, 0), c); wake.Add(at - x + y, new(-1, 1, seed, 0), c); wake.Add(at + x - y, new(1, -1, seed, 0), c); wake.Add(at + x + y, new(1, 1, seed, 0), c); wake.Weave(q, 2, 2); }
        if (Effects.Now is { } fx) { bool plain = (game.magic ? game.magic.OnBlade : 0) == 0; wake.core = plain ? GoldCore : fx.BladeGlow * .75f; wake.edge = plain ? GoldEdge : Color.Lerp(fx.BladeDeep, fx.BladeGlow, .45f); } wake.Draw(2, default); lastSeen = tip;
    }
    Vector3 lastSeen;
    bool Back(Vector3 blade)
    {
        var hand = player.Arm; var eye = Camera.main.transform; var aim = Vector3.ProjectOnPlane(player.Aiming, Vector3.up).normalized; float behind = Vector3.Dot(blade, aim), bent = Vector3.Angle(blade, hand.palm - Hand.Elbow(eye, hand.palm, hand.left)); float slip = Cocked ? .15f : 0; return behind < -.34f + slip || behind < .10f + slip && bent > 106 - slip * 60;
    }
    void LateUpdate()
    {
        float dt = Time.deltaTime; if (dt <= 0 || player.paused) return; Wash(dt); aura.Clear(); bool on = player.Armed && sword.Held && !player.Arm.Unseen; var (p, q) = sword.Drawn; Vector3 hilt = p + q * sword.hilt, tip = p + q * sword.tip, blade = (tip - hilt).normalized; if (!begun) { was = tip; begun = true; } var v = (tip - was) / dt - player.Drift; was = tip; float fast = v.magnitude; Aura(on || sword.Bent, hilt, tip, blade, rift ? 0 : fast, dt); if (!on) { held = 0; Ready = false; Cocked = false; End(); aura.Draw(2, default); return; }
        if (rift) { ran += dt; rift.Lay(hilt, tip, dt); if (ran > .06f && fast < 2.6f || ran > .45f) End(); }
        else
        {
            Cocked = Back(blade); still = Mathf.Lerp(still, fast, 1 - Mathf.Exp(-dt * 14)); float had = held; if (Cocked && still < 1.5f) held = Mathf.Min(Full, held + dt); else held = Mathf.Max(0, held - dt * 3); mix = game.magic ? game.magic.OnBlade : 0;
            if (had < Grace && held >= Grace) Sounds.Now?.Play("voidcharge", tip, .7f); if (!Ready && held >= Full) { Ready = true; flare = 1; Sounds.Now?.Play("voidready", tip, .9f); for (int i = 0; i < 10; i++) Effects.Now?.Wisp(mix > 0 ? mix : 7, Vector3.Lerp(hilt, tip, Random.value), Random.onUnitSphere * Random.Range(.6f, 2.2f), .05f); } keeps = Ready && !(Cocked && still < 1.5f) ? keeps - dt : Keeps; if (Ready && keeps <= 0) { Ready = false; held = 0; }
            if (Ready && fast > 5.5f) { Ready = false; held = 0; ran = 0; sword.ghost = true; rift = Rift.Open(game, sword, mix); rift.Lay(hilt, tip, dt); Sounds.Now?.Play("voidtear", tip, 1); Opened?.Invoke(rift); }
        }
        float full = rift ? 1 : Charge; flare = Mathf.MoveTowards(flare, 0, dt * 2.4f); took = Mathf.MoveTowards(took, full, dt * (full > took ? 6 : 2.5f)); if (took > .01f) Wreathe(aura, hilt, tip, blade, took, dt); (aura.core, aura.edge) = mix > 0 ? ((Color?)null, (Color?)null) : (RedCore, RedEdge); aura.Draw(mix > 0 ? mix : 2, default);
    }
    void Wash(float dt)
    {
        bool calm = Effects.Now && !Effects.Now.Flashes; float to = Rift.Live > 0 ? 1 : .32f * took * took; Inked = Mathf.MoveTowards(Inked, to, dt * (to > Inked ? 11 : 2.4f)); Blot -= dt; Shader.SetGlobalVector(Ink, new(Inked * .94f, Blot > 0 && !calm ? 1 : 0, 0, 0));
        border.Clear(); if (Inked > .02f) { var eye = Camera.main.transform; const int Round = 40; for (int i = 0; i < Round; i++) { float a = i * Mathf.PI * 2 / (Round - 1); var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); for (int j = 0; j < 4; j++) { float v = j / 3f, wide = Mathf.Tan(Mathf.Lerp(26, 62, v) * Mathf.Deg2Rad); border.Add(eye.position + eye.rotation * new Vector3(d.x * wide * 1.1f, d.y * wide, 1) * .30f, new(d.x * (1 + v), d.y * (1 + v), v, 0), new Color(Inked, 0, 1.25f, Inked)); } } border.Weave(0, Round, 4); } border.Draw(2, default);
    }
    void End() { if (!rift) return; sword.ghost = false; rift.Shut(); rift = null; }
    void Wreathe(Sheet aura, Vector3 hilt, Vector3 tip, Vector3 blade, float full, float dt)
    {
        var eye = Camera.main.transform.position; for (int k = 0; k < 2; k++)
        {
            int from = aura.Count; const int Rows = 9; float wide = (k == 0 ? .040f : .072f) * (.6f + .5f * full) * (1 + .5f * flare); for (int i = 0; i < Rows; i++) { float x = i / (Rows - 1f); var at = Vector3.LerpUnclamped(hilt, tip, x * 1.16f - .02f); var side = Vector3.Cross(blade, eye - at).normalized * wide; var c = new Color(full, 0, .25f, (k == 0 ? 1 : .7f) * Mathf.Clamp01(full * 3)); aura.Add(at - side, new(x, -1, k * .43f, 0), c); aura.Add(at + side, new(x, 1, k * .43f, 0), c); } aura.Weave(from, Rows, 2);
        }
        for (shed += dt * (16 + 90 * full); shed > 1; shed--) { var at = Vector3.Lerp(hilt, tip, Random.value); var off = Vector3.ProjectOnPlane(Random.onUnitSphere, blade).normalized; if (Random.value < .6f && !rift) { float far = Mathf.Lerp(.10f, .26f, Random.value); Spark(at + off * far, -off * (far * 3.2f) + Vector3.Cross(blade, off) * .9f, .30f); } else Spark(at + off * .02f, off * .35f + blade * Random.Range(.2f, 1.0f) + Vector3.up * .2f, .55f); }
    }
    void Spark(Vector3 at, Vector3 v, float life) { var c = mix > 0 ? Elements.All[mix].core * 2.2f : Random.value < .6f ? new Color(3.0f, .25f, .35f) : new Color(3.0f, 2.2f, 2.1f); Effects.Now?.Spark(at, v, c, life, Random.Range(.002f, .0045f)); }
}

public class Rift : MonoBehaviour
{
    public const float Holds = .16f, Closes = .17f, Snaps = .26f, Extra = 1.15f; const float Broad = .30f, Wide = .052f; const int Cols = 44; struct Bar { public Vector3 hilt, way; public float len, far, run; public Vector3 At => hilt + way * far; public Vector3 End => hilt + way * (len + Extra); }
    struct Bit { public Vector3 at, v; public float size, seed; } Game game; Sword sword; int mix; Sheet body; readonly List<Bar> bars = new(); readonly List<Bit> glass = new(); readonly List<Enemy> prey = new(); float age, shut = -1, snapAge = -1, shed, contact; Vector3 lastHilt, lastWay; float lastFar; bool first = true;
    public static int Live { get; private set; } void OnEnable() => Live++; void OnDisable() => Live--; public bool Snapped => snapAge >= 0; public Vector3 Contact => Place(contact); public Vector3 CutAt { get; private set; } public float Off { get; private set; } = 9;
    public static Rift Open(Game g, Sword s, int mix) { var r = new GameObject("Rift").AddComponent<Rift>(); r.game = g; r.sword = s; r.mix = mix; r.body = new Sheet("Torn space", r.transform, g.voidMat); return r; }
    void OnDestroy() => body?.Free();
    static float Miss(Enemy e, Vector3 a, Vector3 b, out Vector3 on) => PlayerBody.Closest(a, b, e.transform.position + Vector3.up * .3f, e.Chest + Vector3.up * .40f, out on);
    public void Lay(Vector3 hilt, Vector3 tip, float dt)
    {
        var way = (tip - hilt).normalized; float len = (tip - hilt).magnitude, far = len + .05f, best = 1.4f; foreach (var e in game.rounds.Alive) if (e && e.Alive) { float miss = Miss(e, hilt, hilt + way * (len + Extra), out _); if (miss > best) continue; best = miss; far = Mathf.Lerp(Mathf.Clamp((e.Chest - hilt).magnitude - .30f, len * .70f, len + .95f), len + .05f, Mathf.InverseLerp(.5f, 1.4f, miss)); }
        if (first) { first = false; lastHilt = hilt; lastWay = way; lastFar = far; } far = Mathf.Lerp(lastFar, far, 1 - Mathf.Exp(-dt * 18)); int steps = Mathf.Clamp(Mathf.CeilToInt(((hilt + way * far) - (lastHilt + lastWay * lastFar)).magnitude / .035f), 1, 20);
        for (int i = 1; i <= steps; i++) { float k = i / (float)steps; var b = new Bar { hilt = Vector3.Lerp(lastHilt, hilt, k), way = Vector3.Slerp(lastWay, way, k), len = len, far = Mathf.Lerp(lastFar, far, k) }; if (bars.Count > 0) { float d = (b.At - bars[^1].At).magnitude; if (d < .02f || bars.Count >= 120) continue; b.run = bars[^1].run + d; if (bars.Count % 6 == 0) { var go = (b.At - bars[^1].At).normalized; var side = Vector3.Cross(b.way, go) * (Random.value < .5f ? -1 : 1); glass.Add(new() { at = b.At + side * .03f, v = side * Random.Range(.15f, .5f) + go * Random.Range(.1f, .7f), size = Random.Range(.008f, .024f), seed = Random.value }); } } bars.Add(b); }
        lastHilt = hilt; lastWay = way; lastFar = far;
    }
    public void Shut()
    {
        shut = 0; int n = bars.Count; if (n < 6) { Destroy(gameObject); return; } contact = (n - 1) * .5f; float first_ = 99;
        foreach (var e in game.rounds.Alive) if (e && e.Alive) { float least = 9; int at = 0; for (int i = 0; i < n; i++) { float d = Miss(e, bars[i].hilt, bars[i].End, out _); if (d < least) { least = d; at = i; } } if (least > .26f) continue; prey.Add(e); e.Still(Holds + Closes + .04f); float far = (e.Chest - bars[at].hilt).magnitude; if (far < first_) { first_ = far; int lo = at, hi = at; while (lo > 0 && Miss(e, bars[lo - 1].hilt, bars[lo - 1].End, out _) < .26f) lo--; while (hi < n - 1 && Miss(e, bars[hi + 1].hilt, bars[hi + 1].End, out _) < .26f) hi++; contact = (lo + hi) * .5f; } }
    }
    Vector3 Place(float f) { int i = Mathf.Clamp((int)f, 0, Mathf.Max(0, bars.Count - 2)); return bars.Count < 2 ? transform.position : Vector3.Lerp(bars[i].At, bars[i + 1].At, f - i); }
    float Find(float run) { for (int i = 1; i < bars.Count; i++) if (bars[i].run >= run) return i - 1 + Mathf.InverseLerp(bars[i - 1].run, bars[i].run, run); return bars.Count - 1; }
    void LateUpdate()
    {
        float dt = Time.deltaTime; age += dt; if (dt <= 0) return; body.Clear(); if (shut >= 0) shut += dt; if (snapAge < 0 && shut >= Holds + Closes) Snap(); if (snapAge >= 0 && (snapAge += dt) > Snaps) { Destroy(gameObject); return; } int n = bars.Count; if (n < 2) return; var eye = Camera.main.transform.position;
        float close = shut < 0 ? 0 : Mathf.Clamp01((shut - Holds) / Closes), pull = close * close * (1.6f - .6f * close); Color tint(float hot, float a) => new(1, hot, 0, a);
        if (snapAge < 0)
        {
            float open = Mathf.SmoothStep(0, 1, age / .11f), breath = 1 + .03f * Mathf.Sin(age * 38); Line(eye, Mathf.Lerp(0, contact, pull), Mathf.Lerp(n - 1, contact, pull), Wide * open * breath * (1 - .25f * pull), tint(Mathf.Max(1 - age / .12f, pull), 1));
            if (shut >= 0) for (shed += dt * (30 + 260 * pull); shed > 1; shed--) { float f = Random.value < .5f ? Mathf.Lerp(0, contact, pull) : Mathf.Lerp(n - 1, contact, pull); var at = Place(f); Effects.Now?.Spark(at, (Place(contact) - at) * 4 + Random.insideUnitSphere * .25f, Tint, Random.Range(.12f, .25f), Random.Range(.0015f, .0035f)); }
        }
        else { float k = snapAge / Snaps, reach = .95f * (1 - Mathf.Pow(1 - k, 4)), mid = Mathf.Lerp(bars[(int)contact].run, bars[Mathf.Min(n - 1, (int)contact + 1)].run, contact - (int)contact); Line(eye, Find(mid - reach), Find(mid + reach), .010f * (1 - k), tint(1, (1 - k) * (1 - k))); }
        for (int i = 0; i < glass.Count && snapAge < 0; i++)
        {
            var g = glass[i]; g.v *= Mathf.Exp(-dt * 4); g.at += g.v * dt; if (pull > 0) g.at = Vector3.Lerp(g.at, Place(contact), 1 - Mathf.Exp(-dt * 26 * pull)); glass[i] = g; float a = Mathf.Clamp01(age * 9 - .4f) * (1 - pull) * Mathf.Clamp01(((g.at - eye).magnitude - .40f) * 3); if (a < .05f) continue; var q = Quaternion.Euler(g.seed * 700 + age * 90, g.seed * 1300 + age * 70, 0); int m = body.Count; var c = new Color(1, 0, .75f, a); float z = g.size;
            body.Add(g.at + q * new Vector3(-z, -z * .5f, 0), new(0, 0, g.seed, 0), c); body.Add(g.at + q * new Vector3(z * 1.3f, -z * .1f, 0), new(1, 0, g.seed, 0), c); body.Add(g.at + q * new Vector3(-z * .2f, z * .9f, 0), new(0, 1, g.seed, 0), c); body.Tri(m, m + 1, m + 2);
        }
        if (mix == 0) { body.core = Cleave.RedCore; body.edge = Cleave.RedEdge; } body.Draw(mix > 0 ? mix : 2, default);
    }
    void Line(Vector3 eye, float lo, float hi, float wide, Color c)
    {
        int from = body.Count; for (int i = 0; i < Cols; i++) { float t = i / (Cols - 1f), f = Mathf.Lerp(lo, hi, t), e = .35f; var at = Place(f); var along = Place(Mathf.Min(f + e, bars.Count - 1)) - Place(Mathf.Max(f - e, 0)); var side = Vector3.Cross(along, eye - at).normalized * Broad; float w = wide * Mathf.Pow(4 * t * (1 - t), .75f) / Broad, run = Mathf.Lerp(bars[(int)f].run, bars[Mathf.Min((int)f + 1, bars.Count - 1)].run, f - (int)f); body.Add(at - side, new(run, -1, t * 2 - 1, w), c); body.Add(at + side, new(run, 1, t * 2 - 1, w), c); } body.Weave(from, Cols, 2);
    }
    Color Tint => mix > 0 ? Elements.All[mix].core * 2.4f : Random.value < .6f ? new Color(3.2f, .3f, .4f) : new Color(3.2f, 2.6f, 2.4f);
    void Snap()
    {
        snapAge = 0; Cleave.Blot = .075f; var spot = Place(contact); Glint.Flash(spot, mix == 0 ? Cleave.RedEdge : Tint, 9, .7f, .25f); Sounds.Now?.Play("voidsnap", spot, 1); var go = (Place(Mathf.Min(contact + 1, bars.Count - 1)) - Place(Mathf.Max(contact - 1, 0))).normalized; CutAt = spot; for (int i = 0; i < 46; i++) Effects.Now?.Spark(spot, go * Random.Range(-5f, 7) + Random.insideUnitSphere * .9f, Tint, Random.Range(.15f, .5f), Random.Range(.0015f, .0045f)); foreach (var e in prey.ToArray()) if (e && e.Alive) Hurt(e, go);
    }
    void Hurt(Enemy e, Vector3 go)
    {
        var ease = Vector3.zero; float least = 9; foreach (var b in bars) { float d = Miss(e, b.hilt, b.End, out var on); if (d >= least) continue; least = d; var a = e.transform.position + Vector3.up * .3f; var up = Vector3.up * (e.Chest.y + .10f - e.transform.position.y); var axis = a + up * Mathf.Clamp01(Vector3.Dot(on - a, up) / up.sqrMagnitude); ease = Vector3.ProjectOnPlane(axis - on, b.way); }
        int cuts = 0; sword.might = Cleave.Might; if (Effects.Now) Effects.Now.Bare = true; for (int k = 0; k < 3 && cuts == 0; k++)
        {
            var shift = Vector3.ClampMagnitude(ease, .06f * k); for (int i = 1; i < bars.Count && e.Alive && cuts < 3; i++) { Bar a = bars[i - 1], b = bars[i]; var step = b.End - a.End; if (step.sqrMagnitude < 1e-6f) continue; var got = e.Strike(a.hilt + shift, a.End + shift, b.hilt + shift, b.End + shift, step.normalized, step.magnitude / 16, sword); if (got is Hit.None or Hit.Clang) continue; if (cuts++ == 0) { CutAt = e.Where; Off = PlayerBody.Closest(b.hilt, b.End, e.Where, e.Where + Vector3.up * .001f, out _); } Effects.Now?.Land(got, e.Where, (b.At - a.At).normalized * 12); }
        }
        sword.might = 1; if (Effects.Now) Effects.Now.Bare = false; if (cuts == 0) return; if (mix > 0) Spell.Work(mix, e, 1.2f, go); if (e && e.Alive) { e.Harm(2.2f, go * 1.2f); if (e.Alive) e.Stagger(go * 2.4f); }
    }
}
