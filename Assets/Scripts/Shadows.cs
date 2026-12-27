using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(90)]
public class Shadows : MonoBehaviour
{
    class Foe { public Enemy e; public float y; }
    struct Shape { public Vector3 a, b; public float r; }
    const int Most = 420; const float Near = 20, Far = 30, Yard = 14, Lift = .004f, Moonlit = .6f, Touch = 5, Reach = 23;
    static readonly Vector3 Moon = new(-.1045f, .515f, .851f), Sun = new(.317f, .375f, .871f);
    static readonly Vector3[] Fires = { new(4.14f, 1.22f, 6.13f), new(-4.14f, 1.22f, 6.13f), new(5.99f, 1.22f, -4.35f), new(-5.27f, 1.22f, -3.97f), new(11.15f, 1.12f, .65f) };
    static readonly int Wake = Shader.PropertyToID("_MfWake"), Gone = Shader.PropertyToID("_Burn");

    readonly List<Vector3> P = new(), spots = new(), some = new(); readonly List<Vector4> K = new(), H = new(); readonly List<Vector2> E = new(); readonly List<int> T = new(); readonly List<MeshFilter> parts = new();
    readonly List<Foe> foes = new(); readonly Dictionary<Transform, Shape> shapes = new(); readonly List<(Transform a, Transform b, float r)> bones = new(); readonly List<Transform> paws = new(); readonly Vector3[] points = new Vector3[26];
    Game game; Mesh mesh; MeshRenderer show; MaterialPropertyBlock block; Dragon boss; Transform top; Vector3 eye, slope, away; float fade, ground, low;

    public static Shadows Make(Transform root, Material mat, Game game)
    {
        var g = new GameObject("Shadows"); g.transform.SetParent(root, false); var s = g.AddComponent<Shadows>(); s.game = game; s.top = game.forge.top; s.block = new(); s.mesh = new Mesh { name = "Shadows" }; s.mesh.MarkDynamic();
        g.AddComponent<MeshFilter>().sharedMesh = s.mesh; var r = s.show = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; return s;
    }
    void OnDestroy() => Destroy(mesh);

    void LateUpdate()
    {
        P.Clear(); K.Clear(); H.Clear(); E.Clear(); T.Clear(); eye = game.player.Head; var light = Vector3.Lerp(Moon, Sun, Shader.GetGlobalVector(Wake).x); slope = new(-light.x / light.y, 0, -light.z / light.y); away = slope.normalized; low = light.y / light.magnitude;
        Hands(game.player.right); Hands(game.player.left); Blade(game.player.sword); Wood(); Foes(); Boss();
        foreach (var i in Item.All) if (i) Thing(i.transform, i == game.forge.blank ? 1 - game.forge.heat : 1, i.head > 0 ? i : null);
        foreach (var g in Cuttable.Pieces) if (g) Thing(g.transform, Left(g), null);
        mesh.Clear(); show.enabled = P.Count > 0; if (P.Count == 0) return; mesh.SetVertices(P); mesh.SetUVs(0, K); mesh.SetUVs(1, H); mesh.SetUVs(2, E); mesh.SetTriangles(T, 0, false); mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 200);
    }

    bool Seen(Vector3 at)
    {
        float far = (at - eye).magnitude; if (far > Far) return false; float warm = 0; foreach (var f in Fires) warm += 1 / (1 + (at - f).sqrMagnitude); fade = Mathf.InverseLerp(Far, Near, far) * (1 - .45f * Mathf.Min(1, warm * 1.2f)); return fade > .02f;
    }

    void Hands(Hand h)
    {
        var g = h.glove; if (!g || !g.gameObject.activeInHierarchy) return; var at = g.transform.position; if (at.y > .6f && (at - top.position).sqrMagnitude > 1.7f || !Seen(at)) return; ground = 0; g.Points(points);
        Cast(h.elbow, Vector3.Lerp(points[0], h.elbow, .18f), .043f, 1, Moonlit); Cast(points[0], points[12], .034f, 1, Moonlit); for (int f = 0; f < 5; f++) { int i = f == 0 ? 2 : 2 + 5 * f; Cast(Vector3.Lerp(points[i], points[i + 1], .35f), points[i + 1], .0105f, 1, Moonlit); Cast(points[i + 1], points[i + 3], .0105f, 1, Moonlit); }
    }
    void Blade(Sword s)
    {
        if (!s || !s.Held && !s.Thrown) return; var (p, q) = s.Drawn; if (!Seen(p)) return; ground = 0; Cast(p + q * (Sword.Grip * 1.9f), p + q * s.hilt, s.Thick, 1, Moonlit); Cast(p + q * s.hilt, p + q * s.tip, .020f, 1, Moonlit);
    }
    void Wood()
    {
        var f = game.forge; if (!f.Clamped || !Seen(top.position)) return; ground = 0; Cast(top.TransformPoint(-f.length / 2, .036f, 0), top.TransformPoint(f.length / 2, .036f, 0), .020f, 1, Moonlit);
    }

    void Foes()
    {
        foreach (var e in game.rounds.Alive) { bool known = false; foreach (var f in foes) known |= f.e == e; if (!known && e) foes.Add(new Foe { e = e }); }
        for (int i = foes.Count - 1; i >= 0; i--) if (foes[i].e) Stand(foes[i]); else foes.RemoveAt(i);
    }
    void Stand(Foe f)
    {
        var e = f.e; var r = e.rig; bool dead = !e.Alive; if (!e.coat || !e.coat.skin.enabled) return; if (!dead) f.y = e.transform.position.y; var hips = r.hips.position; if (!Seen(hips)) return; ground = f.y;
        float k = r.size * e.transform.lossyScale.y, high = Mathf.Clamp01((hips.y - ground) / (.9f * k)), dark = dead ? 1 : 0; Vector3 right = r.footR.position, left = r.footL.position, mid = (right + left + hips * 2) / 4;
        if (r.robe && !dead) { Cast(new(hips.x, ground + .26f * k, hips.z), new(hips.x, ground + .26f * k, hips.z), .24f * k, 1, 0); Cast(new(hips.x, ground + .2f * k, hips.z), hips, .2f * k, 0, Moonlit); }
        else
        {
            var up = e.transform.up * ((r.ankle - .045f) * k); Sole(right - up, r.footR); Sole(left - up, r.footL); void Sole(Vector3 p, Transform foot) { var way = foot.rotation * r.Sole(foot) * Vector3.forward * k; Cast(p - way * .04f, p + way * .15f, .045f * k, 1, 0); }
            mid.y = ground + .4f * k; Cast(mid, mid, .24f * k * high, 1, 0);
            Cast(right, r.legR.position, .068f * k, dark, Moonlit); Cast(left, r.legL.position, .068f * k, dark, Moonlit);
        }
        Cast(Vector3.Lerp(hips, r.neck.position, .2f), r.neck.position, .15f * k, dark, Moonlit); if (!dead) return; Cast(r.head.position, r.head.position, .10f * k, 1, 0); Cast(r.armR.position, r.handR.position, .05f * k, 1, 0); Cast(r.armL.position, r.handL.position, .05f * k, 1, 0);
    }

    void Boss()
    {
        var d = game.Boss; if (d != boss) { boss = d; bones.Clear(); paws.Clear(); if (d) Learn(d.GetComponent<Garment>().skin.bones); } if (!d || !Seen(d.Heart)) return; ground = 0;
        foreach (var (a, b, r) in bones) Cast(a.position, b.position, r, 1, Moonlit); var way = d.transform.forward; foreach (var p in paws) { var at = p.position + Vector3.down * (.19f * Tuning.DragonSize); Cast(at, at + way * .5f, .13f * Tuning.DragonSize, 1, 0); }
    }
    void Learn(Transform[] all)
    {
        Transform B(string n) { foreach (var t in all) if (t && t.name == n) return t; return null; }
        void Add(string a, string b, float r) { Transform x = B(a), y = B(b); if (x && y) bones.Add((x, y, r * Tuning.DragonSize)); }
        Add("Hips", "Spine", .7f); Add("Spine", "Chest", .75f); Add("Chest", "Neck1", .5f); Add("Neck1", "Neck3", .33f); Add("Neck3", "Head", .28f); Add("Tail1", "Tail3", .30f); Add("Tail3", "Tail5", .20f); Add("Tail5", "Tail6", .12f);
        foreach (var s in new[] { "Left", "Right" }) { foreach (var l in new[] { "Fore", "Hind" }) { Add(s + l + "Upper", s + l + "Lower", .26f); Add(s + l + "Lower", s + l + "Foot", .16f); var p = B(s + l + "Foot"); if (p) paws.Add(p); } Add(s + "WingArm", s + "WingFore", .4f); Add(s + "WingFore", s + "WingTip", .5f); }
    }

    float Left(GameObject g)
    {
        if (!g.TryGetComponent(out Renderer r) || !r.HasPropertyBlock()) return 1; r.GetPropertyBlock(block); return 1 - Mathf.Clamp01(block.GetFloat(Gone));
    }
    void Thing(Transform t, float left, Item tool)
    {
        var at = t.position; if (at.x * at.x + at.z * at.z > Yard * Yard || !Seen(at)) return; fade *= left; ground = 0;
        if (tool) { Vector3 head = t.TransformPoint(tool.grip + Vector3.up * tool.head), way = t.TransformVector(0, 0, .055f); Cast(t.TransformPoint(0, -.11f, 0), head, .016f, 1, Moonlit); Cast(head - way, head + way, .030f, 1, Moonlit); return; }
        if (!shapes.TryGetValue(t, out var s)) { if (shapes.Count > 160) shapes.Clear(); shapes[t] = s = Measure(t); } Cast(t.TransformPoint(s.a), t.TransformPoint(s.b), s.r * Mathf.Abs(t.lossyScale.y), 1, Moonlit);
    }

    Shape Measure(Transform t)
    {
        spots.Clear(); t.GetComponentsInChildren(false, parts);
        foreach (var f in parts)
        {
            var m = f.sharedMesh; if (!m) continue; var to = t.worldToLocalMatrix * f.transform.localToWorldMatrix; if (m.isReadable) m.GetVertices(some); else { some.Clear(); var b = m.bounds; for (int i = 0; i < 8; i++) some.Add(b.center + Vector3.Scale(b.extents, new((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))); }
            for (int i = 0, step = 1 + some.Count / 500; i < some.Count; i += step) spots.Add(to.MultiplyPoint3x4(some[i]));
        }
        int n = spots.Count; if (n == 0) return new Shape { r = .03f }; var mid = Vector3.zero; foreach (var p in spots) mid += p / n;
        Vector3 x = Vector3.zero, y = Vector3.zero, z = Vector3.zero; foreach (var p in spots) { var d = p - mid; x += d * (d.x / n); y += d * (d.y / n); z += d * (d.z / n); } float all = x.x + y.y + z.z;
        var (way, most) = Main(); x -= way * (way.x * most); y -= way * (way.y * most); z -= way * (way.z * most); var (_, second) = Main(); float third = Mathf.Max(0, all - most - second), r = Mathf.Max(.006f, 1.732f * Mathf.Pow(Mathf.Max(0, second) * third, .25f)), lo = 0, hi = 0;
        foreach (var p in spots) { float d = Vector3.Dot(p - mid, way); lo = Mathf.Min(lo, d); hi = Mathf.Max(hi, d); } if (hi - lo < 2 * r) lo = hi = (lo + hi) / 2; else { lo += r; hi -= r; } return new Shape { a = mid + way * lo, b = mid + way * hi, r = r };
        Vector3 Times(Vector3 v) => new(Vector3.Dot(x, v), Vector3.Dot(y, v), Vector3.Dot(z, v));
        (Vector3, float) Main() { var v = new Vector3(.62f, .48f, .37f); for (int i = 0; i < 40; i++) { v = Times(v * 1e4f); float size = v.magnitude; if (size < 1e-12f) return (Vector3.up, 0); v /= size; } return (v, Vector3.Dot(v, Times(v))); }
    }

    void Cast(Vector3 a, Vector3 b, float r, float dark, float moon)
    {
        var p = top.InverseTransformPoint((a + b) / 2); bool over = Mathf.Abs(p.x + .19f) < .71f && Mathf.Abs(p.z) < .33f && p.y > -.02f; if (!over) Fall(a, b, r, ground, dark, moon, false); if (p.sqrMagnitude < 2) Fall(a, b, r, top.position.y, dark, moon, true);
    }
    void Fall(Vector3 a, Vector3 b, float r, float y, float dark, float moon, bool slab)
    {
        if (a.y > b.y) (a, b) = (b, a); float ha = a.y - y, hb = b.y - y; if (r <= 0 || hb < -r) return; if (ha < 0 && hb > 0) { a = Vector3.Lerp(a, b, -ha / (hb - ha)); ha = 0; } ha = Mathf.Max(ha, 0); hb = Mathf.Max(hb, 0);
        if (dark > 0 && ha < Touch * r) { float h = Mathf.Min(hb, Touch * r); var e = hb > h ? Vector3.Lerp(a, b, (h - ha) / (hb - ha)) : b; Quad(a, e, ha, h, r, Mathf.Pow(25 * r * r * Mathf.Max(h, r), 1 / 3f), y, dark * fade, slab, false); }
        if (moon > 0 && ha < Reach * r) { float h = Mathf.Min(hb, Reach * r); var e = hb > h ? Vector3.Lerp(a, b, (h - ha) / (hb - ha)) : b; Quad(a + slope * ha, e + slope * h, ha, h, r, r + .012f + .12f * Mathf.Max(h, r), y, -moon * fade, slab, true); }
    }
    void Quad(Vector3 a, Vector3 b, float ha, float hb, float r, float wide, float y, float much, bool slab, bool moon)
    {
        int n = P.Count; if (n >= Most * 4 || much == 0) return; a.y = b.y = 0; if (moon) { a += away * (Vector3.Dot(a, away) * (low - 1)); b += away * (Vector3.Dot(b, away) * (low - 1)); } var way = b - a; float len = way.magnitude; way = len > .001f ? way / len : Vector3.right; var side = new Vector3(-way.z, 0, way.x);
        for (int i = 0; i < 4; i++) { float x = i < 2 ? -wide : len + wide, z = i % 2 == 0 ? -wide : wide; var p = a + way * x + side * z; if (moon) p += away * (Vector3.Dot(p, away) * (1 / low - 1)); p.y = y + Lift; P.Add(p); K.Add(new(x, z, len, r)); H.Add(new(ha, hb, much, 0)); if (slab) { p = top.InverseTransformPoint(p); E.Add(new((p.x + .19f) / .71f, p.z / .33f)); } else E.Add(default); }
        T.Add(n); T.Add(n + 1); T.Add(n + 2); T.Add(n + 2); T.Add(n + 1); T.Add(n + 3);
    }
}
