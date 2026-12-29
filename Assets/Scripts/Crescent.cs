using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(71)]
public class Crescent : MonoBehaviour
{
    public const float Window = .30f, Floats = 1.0f, Reach = 6.5f; const int Cols = 30, Rows = 5; struct Past { public Vector3 hilt, tip; public float at, speed; }
    class Arc { public Vector3 from; public readonly Vector3[] way = new Vector3[Cols]; public readonly float[] near = new float[Cols], most = new float[Cols]; public float age, seed; public int mix; public readonly HashSet<Enemy> met = new(); public Sheet body; }
    Game game; Player player; readonly List<Past> path = new(); readonly List<Arc> arcs = new(); float sent = -9; public int Sent { get; private set; } public int Hits { get; private set; }
    public static Crescent Make(Game g) { var c = new GameObject("Crescent").AddComponent<Crescent>(); c.transform.SetParent(g.transform); c.game = g; c.player = g.player; return c; }
    int told; float cuts; void Start() => player.sword.Struck += (hit, _, _) => { if (Sent > 0 || told > 1 || !player.Hands || !game.rounds.Fighting || ++cuts < 5) return; cuts = 0; told++; Hint.Say("Let go at the end of a swing to send the cut flying, then catch your sword", 4.5f); };
    void OnDestroy() { foreach (var a in arcs) a.body.Free(); }

    void LateUpdate()
    {
        float dt = Time.deltaTime; if (dt <= 0) return; var s = player.sword; float now = Time.time; path.RemoveAll(p => now - p.at > .45f);
        if (s.Held && player.Armed) { var (p, q) = s.Drawn; Vector3 h = p + q * s.hilt, t = p + q * s.tip; float fast = path.Count > 0 ? ((t - path[^1].tip) / dt - player.Drift).magnitude : 0; if (fast > 45) path.Clear(); path.Add(new() { hilt = h, tip = t, at = now, speed = fast }); }
        for (int i = arcs.Count - 1; i >= 0; i--) if (!Fly(arcs[i], dt)) { arcs[i].body.Clear(); arcs[i].body.Draw(2, default); arcs[i].body.Free(); arcs.RemoveAt(i); }
    }

    public bool Try(Hand a)
    {
        if (path.Count < 5 || Time.time < sent + .5f) return false; float top = 0, topAt = 0, long_ = 0; foreach (var p in path) if (p.speed > top) { top = p.speed; topAt = p.at; } for (int i = 1; i < path.Count; i++) if (path[i].speed > 1.5f) long_ += (path[i].tip - path[i - 1].tip).magnitude;
        if (top < 5.5f || long_ < .85f || Time.time - topAt > Window) return false; var swipe = a.Swipe - player.Drift; if (swipe.magnitude < 1.2f || Vector3.Dot(swipe.normalized, player.Aiming) > .62f) return false; Send(); return true;
    }
    void Send()
    {
        sent = Time.time; Sent++; var use = path.FindAll(p => p.speed > 1.5f); if (use.Count < 3) use = new(path); var from = Vector3.zero; foreach (var p in use) from += p.hilt / use.Count; var chest = player.Head + Vector3.down * .28f; from = Vector3.Lerp(from, chest, .55f); var arc = new Arc { from = from, mix = game.magic.OnBlade, seed = Random.value, body = new Sheet("Flying cut", transform, game.clearMat) };
        Enemy foe = null; float close = Reach; var look = Vector3.ProjectOnPlane(player.Aiming, Vector3.up); foreach (var e in game.rounds.Alive) if (e && e.Alive) { var to = Vector3.ProjectOnPlane(e.Chest - from, Vector3.up); if (to.magnitude < close && Vector3.Angle(to, look) < 40) { close = to.magnitude; foe = e; } }
        float all = 0; for (int i = 1; i < use.Count; i++) all += (use[i].tip - use[i - 1].tip).magnitude; int k = 0; float gone = 0; for (int c = 0; c < Cols; c++)
        {
            float want = all * c / (Cols - 1f); while (k < use.Count - 2 && gone + (use[k + 1].tip - use[k].tip).magnitude < want) { gone += (use[k + 1].tip - use[k].tip).magnitude; k++; } float len = (use[k + 1].tip - use[k].tip).magnitude; var at = Vector3.Lerp(use[k].tip, use[k + 1].tip, len > 1e-4f ? Mathf.Clamp01((want - gone) / len) : 0); arc.way[c] = (at - from).normalized; arc.near[c] = (at - from).magnitude;
        }
        for (int turn = 0; turn < 3; turn++) for (int c = 1; c < Cols - 1; c++) arc.way[c] = (arc.way[c - 1] + arc.way[c] * 2 + arc.way[c + 1]).normalized;
        if (foe) { var to = (foe.Chest - from).normalized; float miss = 180; Vector3 best = to; foreach (var w in arc.way) { float off = Vector3.Angle(w, to); if (off < miss) { miss = off; best = w; } } var bend = Quaternion.RotateTowards(Quaternion.identity, Quaternion.FromToRotation(best, to), 32); for (int c = 0; c < Cols; c++) arc.way[c] = bend * arc.way[c]; }
        for (int c = 0; c < Cols; c++) { float far = Reach; if (Physics.Raycast(from, arc.way[c], out var hit, Reach, 1 << Sword.Stops, QueryTriggerInteraction.Ignore) && !hit.collider.GetComponentInParent<Hittable>()) far = hit.distance; if (arc.way[c].y < -.02f) far = Mathf.Min(far, (from.y - .02f) / -arc.way[c].y); arc.most[c] = Mathf.Max(far, arc.near[c]); }
        arcs.Add(arc); var mid = path[^1].tip; Sounds.Now?.Play("cleavewave", mid, 1); Glint.Flash(mid, arc.mix > 0 ? Elements.All[arc.mix].edge : new Color(.8f, .9f, 1), 4, .35f); game.tutor.Hear("wave", 1);
    }
    static float Out(float age) => Reach * (1 - Mathf.Exp(-age * 4.6f)) / (1 - Mathf.Exp(-.62f * 4.6f)); const float Life = .62f;
    bool Fly(Arc a, float dt)
    {
        float was = Out(a.age); a.age += dt; if (a.age >= Life) return false; float now = Out(a.age), fade = Mathf.SmoothStep(0, 1, a.age / .06f) * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Life * .55f, Life, a.age))), thick = .55f + .95f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(a.age / Life * .9f)); a.body.Clear();
        for (int c = 0; c < Cols; c++) { float r = a.near[c] + now, end = a.most[c], shown = Mathf.Clamp01((end - r + .5f) * 2), x = c / (Cols - 1f) * 2 - 1; for (int j = 0; j < Rows; j++) { float y = j / (Rows - 1f); y = 1 - (1 - y) * (1 - y); a.body.Add(a.from + a.way[c] * Mathf.Min(end, r - thick * (1 - y)), new(x, y, 0, a.seed), new(a.age / Life, 0, 0, fade * shown)); } } a.body.Weave(0, Cols, Rows); int face = a.body.Count; const int Tall = 7; float high = .10f + .30f * Mathf.Clamp01(a.age / Life * 1.6f); for (int c = 0; c < Cols; c++)
        {
            float r = a.near[c] + now, end = a.most[c], shown = Mathf.Clamp01((end - r + .5f) * 2), x = c / (Cols - 1f) * 2 - 1; var along = (a.way[Mathf.Min(c + 1, Cols - 1)] - a.way[Mathf.Max(c - 1, 0)]).normalized; var up = Vector3.Cross(a.way[c], along).normalized * (high * Mathf.Sqrt(Mathf.Max(0, 1 - x * x)));
            for (int j = 0; j < Tall; j++) { float v = j / (Tall - 1f) * 2 - 1; a.body.Add(a.from + a.way[c] * Mathf.Min(end, r - .45f * v * v * high) + up * v, new(x, 1 - Mathf.Abs(v), 0, a.seed + .37f), new(a.age / Life, 0, 0, fade * shown)); }
        }
        a.body.Weave(face, Cols, Tall); if (a.mix > 0) { a.body.core = null; a.body.edge = null; } else { a.body.core = Color.white; a.body.edge = new Color(.55f, .78f, 1); } a.body.Draw(a.mix > 0 ? a.mix : 2, default);
        for (int n = 0; n < 3; n++) { int c = Random.Range(3, Cols - 3); float r = a.near[c] + now; if (r < a.most[c] - .05f && Random.value < dt * 60) { var p = a.from + a.way[c] * r; if (a.mix > 0) Effects.Now?.Wisp(a.mix, p, a.way[c] * 3, .10f); else Effects.Now?.Spark(p, a.way[c] * 2.5f + Random.insideUnitSphere * .5f, new(1.6f, 2.0f, 2.6f), .3f, .003f); } }
        var alive = game.rounds.Alive; for (int i = alive.Count - 1; i >= 0; i--) if (i < alive.Count && alive[i] is var e && e && e.Alive && !a.met.Contains(e)) Cut(a, e, was, now); return true;
    }
    void Cut(Arc a, Enemy e, float was, float now)
    {
        int at = -1; float best = .34f, far = 0; var feet = e.transform.position; foreach (float high in new[] { .22f, .5f, .8f, 1.05f }) { var p = Vector3.LerpUnclamped(feet, e.Chest, high); float d = (p - a.from).magnitude; for (int c = 0; c < Cols; c++) { if (d > a.most[c] + .3f || a.near[c] + now < d - .15f) continue; float off = (a.from + a.way[c] * d - p).magnitude; if (off < best) { best = off; at = c; far = d; } } }
        if (at < 0) return; a.met.Add(e); var go = (a.way[Mathf.Min(at + 2, Cols - 1)] - a.way[Mathf.Max(at - 2, 0)]).normalized; var dir = a.way[at]; var on = a.from + dir * far; var hit = Hit.None; for (float d = -.5f; d < .5f && hit is not (Hit.Cut or Hit.Gash); d += .10f) { Vector3 p = on + go * d, q = on + go * (d + .10f); var got = e.Strike(p - dir * .38f, p + dir * .38f, q - dir * .38f, q + dir * .38f, go, 1 / 90f); if (got != Hit.None) hit = got; } if (hit == Hit.None && e.Alive) e.Harm(.5f, go);
        Hits++; if (e.Alive) { e.Harm(Tuning.WaveCut, go); if (e.Alive) e.Stagger((dir + go).normalized * 1.3f); } if (a.mix > 0 && e) { if (e.Alive) Spell.Work(a.mix, e, .5f, dir); e.Afflict(a.mix, Tuning.AilFor); } Effects.Now?.Land(hit == Hit.None ? Hit.Gash : hit, on, go * 9); Sounds.Now?.Play("inkhit", on, .8f);
    }
}
