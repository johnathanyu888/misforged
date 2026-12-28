using System.Collections.Generic;
using UnityEngine;

public class Wave : MonoBehaviour
{
    const float Life = 1.25f, Reach = 11.2f, Rate = 1.35f, Spread = .62f, Most = 2.8f; int mix; float power, age, shed, next, mark, dust, rocks, climb, half, thick, eye; bool boss; Vector3 from, way, side, pole; readonly HashSet<Enemy> met = new(); MeshRenderer look; MeshRenderer[] bits; static readonly List<Wave> all = new(); void OnEnable() => all.Add(this); void OnDisable() => all.Remove(this);
    public Vector3 Origin => from; public float Lowest { get; private set; } = 9; public float Gone => Go(age); public float Start => half; public float Half => half * Grown; public Vector3 Middle => transform.position;
    float Grown => Mathf.Min(1 + Spread * Gone / eye, Mathf.Max(1, Most / half)); float Wide => Half * Mathf.Abs(Vector3.Dot(pole, side)) + thick * Grown * .5f; float Tall => Half * Mathf.Abs(pole.y) + thick * Grown * .5f;
    public static bool Stops(Vector3 a, Vector3 b) { foreach (var w in all) { float g = w.Gone, x = Vector3.Dot(a - w.from, w.way) - g, y = Vector3.Dot(b - w.from, w.way) - g; if (x > 0 != y > 0 && Mathf.Abs(Vector3.Dot(Vector3.Lerp(a, b, x / (x - y)) - w.from, w.side)) < w.Wide) return true; } return false; }
    public static Wave Send(int mix, List<Vector3> links, Vector3 way, float power, float thick = .10f)
    {
        var g = Spell.Ball("Wave", mix, .1f); g.GetComponent<Living>().enabled = false; var w = g.AddComponent<Wave>(); w.look = g.GetComponent<MeshRenderer>(); w.bits = Spell.Bits(null); w.mix = mix; w.power = power; w.thick = thick; var flat = Vector3.ProjectOnPlane(way, Vector3.up); w.climb = Mathf.Clamp(way.y / Mathf.Max(flat.magnitude, .05f), -.7f, .7f); w.way = flat.normalized; w.side = Vector3.Cross(Vector3.up, w.way); foreach (var p in links) w.from += p / links.Count;
        w.pole = Vector3.ProjectOnPlane(links[^1] - links[0], w.way); w.pole = w.pole.sqrMagnitude > .001f ? w.pole.normalized : w.side; foreach (var p in links) w.half = Mathf.Max(w.half, Mathf.Abs(Vector3.Dot(p - w.from, w.pole))); w.half = Mathf.Max(.12f, w.half); w.eye = Mathf.Max(.35f, (w.from - Camera.main.transform.position).magnitude); w.Update(); return w;
    }
    static float Go(float a) { a = Mathf.Max(0, a); a -= .045f * (1 - Mathf.Exp(-a / .045f)); return Reach * (1 - Mathf.Exp(-a * Rate)); }
    void OnDestroy() { foreach (var r in bits) if (r) Destroy(r.gameObject); }
    void Update()
    {
        float dt = Time.deltaTime, was = Gone; age += dt; if (age > Life) { Destroy(gameObject); return; } float gone = Gone, grown = Grown, fade = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.90f, Life, age)), wide = Wide, tall = Tall, pace = dt > 0 ? (gone - was) / dt : 0; var c = from + way * gone + Vector3.up * (climb * gone); c.y = Mathf.Max(c.y, tall * .9f); float low = c.y - tall; if (gone < 2.5f) Lowest = Mathf.Min(Lowest, low);
        transform.position = c; Spell.Stretch(look, mix, pole, Half * 2, thick * grown, 1, fade, .5f); Spell.Strew(bits, mix, c, pole, Half * 2, 1 - fade, grown); Spell.Shine(mix, c, 1.0f * (1 - fade)); Vector3 Any() => c + pole * (Random.Range(-.95f, .95f) * Half) + Random.insideUnitSphere * (thick * grown * .3f);
        for (shed += dt * (70 + 12 * pace) * (1 - fade * .5f); shed > 1; shed--) Effects.Now?.Wisp(mix, Any(), way * (pace * Random.Range(.15f, .6f)) + Random.insideUnitSphere * .3f, Mathf.Min(.24f, thick * grown * .5f));
        if (Spell.Hard(mix) && fade < .5f) for (rocks += (gone - was) * 5; rocks > 1; rocks--) Puff.Fly(mix, Any(), Random.Range(.10f, .22f) * Mathf.Min(1.6f, grown * .5f), (way + Vector3.up * climb) * pace + Random.insideUnitSphere * .5f);
        if (low < .5f && gone > 2 && fade < .6f) { for (dust += dt * 5 * pace; dust > 1; dust--) { var p = c + side * (Random.Range(-.9f, .9f) * wide); p.y = .08f; Effects.Now?.Dust(p, way * pace * .2f + Vector3.up * Random.Range(.2f, .8f), new(.30f, .28f, .27f, .20f), Random.Range(.7f, 1.3f), Random.Range(.12f, .26f)); } if ((mark -= gone - was) < 0) { mark = .8f; Effects.Now?.Trace(mix, c + side * (Random.Range(-.7f, .7f) * wide), Random.Range(.40f, .60f)); } }
        if (Elements.All[mix].jumps > 0 && fade < .5f && (next -= gone - was) < 0) { next = .55f; Spell.Bolt(Any(), Any(), mix); }
        var alive = Game.Now.rounds.Alive; for (int i = alive.Count - 1; i >= 0; i--) if (i < alive.Count && alive[i] is var e && e && e.Alive && !met.Contains(e))
        {
            var to = e.transform.position - from; float along = Vector3.Dot(to, way); if (along < was - 1.4f || along > gone + .15f || Mathf.Abs(Vector3.Dot(to, side)) > wide + .45f || low > e.Chest.y + .7f) continue; met.Add(e); Effects.Now?.Break(mix, e.Chest, way, 30, 3.4f, .34f); if (Elements.All[mix].jumps > 0) Spell.Bolt(c, e.Chest, mix); Spell.Work(mix, e, power * Tuning.WaveHurt, way); if (e && e.Alive) e.Stagger(way * Tuning.WaveShove); Game.Now.magic?.Say("burst", e.Chest, power, mix);
        }
        for (int i = Spell.Flying.Count - 1; i >= 0; i--) if (Spell.Flying[i] is var s && s.foe && Mathf.Abs(Vector3.Dot(s.transform.position - from, way) - gone) < .7f && Mathf.Abs(Vector3.Dot(s.transform.position - from, side)) < wide + .3f) s.Pop();
        if (!boss && Game.Now.Boss is var d && d && Vector3.Dot(d.Heart - from, way) < gone + 1.6f) { boss = true; Spell.Send(mix, d.Heart - way * 1.4f, way, power * Tuning.WaveHurt, false); }
    }
}

public class Blast : MonoBehaviour
{
    const int Many = 24; const float Swell = .22f, Life = .80f; int mix; float age, reach, power, shed; Vector3 at; HashSet<Enemy> met; Sheet body; readonly Vector3[] way = new Vector3[Many]; readonly float[] far = new float[Many]; readonly int[] order = new int[Many]; void OnDisable() => body?.Free();
    public static void Make(int mix, Vector3 at, float power, float tight, HashSet<Enemy> met)
    {
        var b = new GameObject("Blast").AddComponent<Blast>(); b.mix = mix; b.reach = Mathf.Min(2.0f + .7f * tight, Mathf.Max(1.2f, (at - Camera.main.transform.position).magnitude * .55f)); b.power = power; b.met = met; b.at = at; b.body = new Sheet("Surge", b.transform, Game.Now.surgeMat); float spin = Random.value * 6; for (int i = 0; i < Many; i++) { float y = 1 - 2 * (i + .5f) / Many, a = i * 2.39996f + spin, r = Mathf.Sqrt(1 - y * y); b.way[i] = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r) * (i % 3 == 0 ? .35f : i % 3 == 1 ? .68f : .85f); b.order[i] = i; }
        Effects.Now?.Trace(mix, at, b.reach * .5f); for (int i = 0; i < 110; i++) { var d = Random.onUnitSphere; Effects.Now?.Wisp(mix, at + d * .15f, d * Random.Range(3f, 12), .34f); } b.Update();
    }
    void Update()
    {
        float dt = Time.deltaTime; age += dt; if (age > Life) { Destroy(gameObject); return; } float k = 1 - Mathf.Clamp01(age / Swell), r = reach * (1 - k * k * k), gone = Mathf.InverseLerp(Swell * .8f, Life, age); var eye = Camera.main.transform.position; body.Clear();
        Vector3 Heart(int i, float size) { var p = at + way[i] * (r * .72f + age * .35f) + Vector3.up * (age * age * 1.2f); p.y = Mathf.Max(p.y, size * .42f); return p; } float Size(int i) => (r * .80f + .1f) * (.85f + .3f * Mathf.Repeat(i * .618f, 1)); for (int i = 0; i < Many; i++) far[i] = (Heart(i, Size(i)) - eye).sqrMagnitude; System.Array.Sort(order, (a, b) => far[b].CompareTo(far[a]));
        foreach (int i in order) { float size = Size(i); var heart = Heart(i, size); var look = (eye - heart).normalized; var out_ = Vector3.ProjectOnPlane(way[i] + Vector3.up * .55f, look); out_ = out_.sqrMagnitude > .01f ? out_.normalized : Vector3.up; var up = out_ * size * 1.15f; var right = Vector3.Cross(out_, look).normalized * size * -.62f; int from = body.Count; var tone = new Color(Mathf.Clamp01(1 - age / .16f), 1, 0, gone); void Corner(float u, float v) { var p = heart + right * u + up * (v - .45f); body.Add(p, new(u, v, i * .41f, Vector3.Dot(p - at, right.normalized)), tone); } Corner(-1, 0); Corner(-1, 1); Corner(1, 0); Corner(1, 1); body.Weave(from, 2, 2); }
        body.Draw(mix, new(mix == 2 ? 1 : 0, 0, 0, 0), Spell.Hard(mix)); Spell.Shine(mix, at, 2.6f * (1 - gone)); if (Spell.Hard(mix) && age < Swell) for (int i = 0; i < 2; i++) { var d = Random.onUnitSphere; d.y = Mathf.Abs(d.y); Puff.Fly(mix, at + d * r * .6f, Random.Range(.2f, .45f), d * 6); }
        for (shed += dt * 200 * (1 - gone); shed > 1; shed--) { var d = Random.onUnitSphere; Effects.Now?.Wisp(mix, at + d * r * .9f, d * Random.Range(1f, 3.5f) + Vector3.up * .5f, .34f); }
        var alive = Game.Now.rounds.Alive; for (int i = alive.Count - 1; i >= 0; i--) if (i < alive.Count && alive[i] is var e && e && e.Alive && !met.Contains(e) && (e.Chest - at).magnitude < r + .25f) { met.Add(e); var to = (e.Chest - at).normalized; Effects.Now?.Break(mix, e.Chest, to, 16, 3, .3f); Spell.Work(mix, e, power, to); }
    }
}
