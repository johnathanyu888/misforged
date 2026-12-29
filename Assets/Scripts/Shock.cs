using System.Collections.Generic;
using UnityEngine;

public static class Glint
{
    struct One { public Vector3 at; public Color c; public float on, born, life, fall; } static readonly List<One> all = new();
    public static int Lit { get; private set; }
    public static void Flash(Vector3 at, Color c, float on, float life, float fall = .9f)
    {
        if (Effects.Now && !Effects.Now.Flashes) on *= .35f; if (all.Count > 11) all.RemoveAt(0); float most = Mathf.Max(c.maxColorComponent, .01f); all.Add(new() { at = at, c = c / most, on = on, born = Time.time, life = life, fall = fall });
    }
    public static void Fill(Vector4[] at, Vector4[] color, int from)
    {
        all.RemoveAll(g => Time.time - g.born >= g.life || Time.time < g.born); var eye = Camera.main.transform.position; Lit = 0;
        for (int i = from; i < at.Length; i++) at[i] = default;
        for (int i = from; i < at.Length; i++) { int best = -1; float top = .01f; for (int k = 0; k < all.Count; k++) { float w = Now(all[k]) / (1 + (all[k].at - eye).sqrMagnitude * .02f); bool used = false; for (int j = from; j < i; j++) used |= (Vector3)at[j] == all[k].at; if (!used && w > top) { top = w; best = k; } } if (best < 0) return; var g = all[best]; at[i] = new(g.at.x, g.at.y, g.at.z, Now(g) * Tuning.CastLight); color[i] = new(g.c.r, g.c.g, g.c.b, g.fall); Lit++; }
    }
    static float Now(One g) { float k = 1 - (Time.time - g.born) / g.life; return g.on * k * k * Mathf.Clamp01((Time.time - g.born) / .04f + .35f); }
    public static void Clear() => all.Clear();
}

public class Shock : MonoBehaviour
{
    const int Round = 49; const float Life = .62f; static readonly List<Shock> all = new(); int mix; float reach, power, age, seed; bool low, foe; Vector3 at; HashSet<Enemy> met; Sheet ring; public static int Live => all.Count;
    void OnEnable() => all.Add(this); void OnDisable() { all.Remove(this); ring?.Free(); }
    public static void Make(int mix, Vector3 at, float power, bool foe, HashSet<Enemy> hit = null, bool air = true)
    {
        if (all.Count > 2) Destroy(all[0].gameObject); var s = new GameObject("Shock").AddComponent<Shock>(); s.mix = mix; s.at = at; s.power = power; s.foe = foe; s.met = hit == null ? new() : new(hit); s.low = at.y < 1.8f; s.air = air; s.seed = Random.value; s.reach = Mathf.Min(Tuning.ShockFar, Tuning.ShockNear + 1.1f * power) * (foe ? .6f : 1); s.ring = new Sheet("Shock ring", s.transform, Game.Now.voidMat);
        var e = Elements.All[mix]; Glint.Flash(at + Vector3.up * .3f, Color.Lerp(e.core, e.edge, .55f), Mathf.Min(13, 7 + 2.6f * power), .75f, .22f); Sounds.Now?.Play("shock", at, Mathf.Clamp01(.55f + .25f * power));
        if (s.low) for (int i = 0; i < 14; i++) { float a = i * Mathf.PI / 7 + s.seed; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); Effects.Now?.Dust(new Vector3(at.x, .06f, at.z) + d * .4f, d * s.reach * 1.5f + Vector3.up * .4f, new(.30f, .28f, .27f, .22f), .7f, .20f); } s.Update();
    }
    bool air;
    void Update()
    {
        age += Time.deltaTime; float t = age / Life; if (t >= 1) { Destroy(gameObject); return; } float r = reach * (1 - Mathf.Pow(1 - t, 3)), high = .30f * Mathf.Clamp(power, .6f, 1.6f) * (1 - t) * Mathf.Clamp01(t * 8); ring.Clear();
        void Ring(Vector3 x, Vector3 y, Vector3 up, Vector3 mid, float wide, float tall, float strong)
        {
            int from = ring.Count; for (int i = 0; i < Round; i++) { float a = i * Mathf.PI * 2 / (Round - 1); var d = x * Mathf.Cos(a) + y * Mathf.Sin(a); for (int j = 0; j < 4; j++) { var (v, far, rise) = j switch { 0 => (0f, .42f, 0f), 1 => (.55f, .82f, .12f), 2 => (.88f, .97f, 1f), _ => (1f, 1.0f, .35f) }; ring.Add(mid + d * (wide * far) + up * (tall * rise), new(i / (Round - 1f), v, seed, 0), new Color(t, 0, 1.5f, strong)); } } ring.Weave(from, Round, 4);
        }
        if (low) Ring(Vector3.right, Vector3.forward, Vector3.up, new(at.x, .03f, at.z), r, high, 1);
        if (air) { var cam = Camera.main.transform; var look = (cam.position - at).normalized; float off = (cam.position - at).magnitude; var x = Vector3.Cross(Vector3.up, look); x = x.sqrMagnitude > .01f ? x.normalized : cam.right; Ring(x, Vector3.Cross(look, x), look, at, Mathf.Min(r * .55f, off * .5f), .06f, Mathf.InverseLerp(.6f, 1.6f, off) * .8f); }
        ring.Draw(mix, default); if (foe || !low) return;
        var alive = Game.Now.rounds.Alive; for (int i = alive.Count - 1; i >= 0; i--) if (i < alive.Count && alive[i] is var e && e && e.Alive && !met.Contains(e)) { var to = Vector3.ProjectOnPlane(e.transform.position - at, Vector3.up); if (to.magnitude > r) continue; met.Add(e); e.Stagger((to.sqrMagnitude > .01f ? to.normalized : Vector3.forward) * (Tuning.ShockPush * Mathf.Sqrt(Mathf.Min(power, 2)) * (1 - .7f * to.magnitude / reach))); }
    }
}
