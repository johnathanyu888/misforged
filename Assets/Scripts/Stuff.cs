using System.Collections.Generic;
using UnityEngine;

public static class Stuff
{
    public struct Metal { public float density, hard; public Color tint; }
    public struct Wood { public float density, control, magic; public Color light, dark; }
    public static readonly string[] MetalNames = { "Bronze", "Iron", "Steel", "Skysteel" }, WoodNames = { "Pine", "Oak", "Yew", "Moonwood" }, CrystalNames = { "Cloudy", "Clear", "Bright" };
    public static readonly Metal[] Metals = {
        new() { density = 8800, hard = .95f, tint = new(.68f, .62f, .57f) }, new() { density = 7870, hard = 1.1f, tint = new(.50f, .50f, .53f) }, new() { density = 7850, hard = 1.4f, tint = new(.72f, .75f, .80f) }, new() { density = 5000, hard = 1.9f, tint = new(.56f, .74f, 1f) } };
    public static readonly Wood[] Woods = {
        new() { density = 500, control = .9f, magic = 1, light = new(.56f, .40f, .26f), dark = new(.34f, .21f, .12f) }, new() { density = 750, control = 1.1f, magic = 1.15f, light = new(.58f, .41f, .24f), dark = new(.33f, .20f, .10f) }, new() { density = 670, control = 1.3f, magic = 1.3f, light = new(.72f, .38f, .20f), dark = new(.42f, .16f, .08f) }, new() { density = 450, control = 1.5f, magic = 1.8f, light = new(.62f, .68f, .82f), dark = new(.32f, .36f, .56f) } };
    public static readonly Metal Flint = new() { density = 2600, hard = .55f, tint = new(.40f, .41f, .43f) };
    public static readonly float[] Crystals = { 1, 1.5f, 2.2f };
    public const float Lump = 48e-6f;
    const float Iron = 7870, Rock = 2700, Quartz = 2650;
    static readonly Dictionary<string, (float low, float high, float thick, float shaft, float neck, float head)> Tools = new() { ["Hammer"] = (-.12f, .24f, .017f, .21f, .15f, 3.5f), ["Pickaxe"] = (-.36f, .258f, .019f, .43f, .122f, 3.4f), ["CarvingKnife"] = (-.075f, .05f, .013f, .05f, .045f, .05f) };
    static readonly Dictionary<(Mesh, float), (Mesh hull, float volume)> hulls = new(); static readonly Dictionary<string, PhysicsMaterial> feels = new();
    static PhysicsMaterial Feel(string what, float still, float slide, float bounce) => feels.TryGetValue(what, out var f) && f ? f : feels[what] = new PhysicsMaterial(what) { staticFriction = still, dynamicFriction = slide, bounciness = bounce, frictionCombine = PhysicsMaterialCombine.Average, bounceCombine = PhysicsMaterialCombine.Maximum };

    public static (Mesh hull, float volume) Hull(Mesh m, float above = -9)
    {
        if (hulls.TryGetValue((m, above), out var known) && known.hull) return known; var v = m.vertices; var t = m.triangles; float six = 0; for (int i = 0; i < t.Length; i += 3) six += Vector3.Dot(v[t[i]], Vector3.Cross(v[t[i + 1]], v[t[i + 2]]));
        var seen = new HashSet<Vector3>(); var p = new List<Vector3>(); for (int i = 0; i < 64; i++) { float y = 1 - (i + .5f) / 32, r = Mathf.Sqrt(1 - y * y), a = i * 2.39996f, far = -1e9f; var way = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); var best = Vector3.zero; foreach (var q in v) { if (q.y <= above) continue; float d = Vector3.Dot(q, way); if (d > far) { far = d; best = q; } } if (far > -1e8f && seen.Add(best)) p.Add(best); }
        var fan = new List<int>(); for (int i = 2; i < p.Count; i++) { fan.Add(0); fan.Add(i - 1); fan.Add(i); } var h = new Mesh { name = m.name + " hull" }; h.SetVertices(p); h.SetTriangles(fan, 0); h.RecalculateBounds(); return hulls[(m, above)] = (h, Mathf.Abs(six) / 6);
    }

    public static string Solid(GameObject g, Rigidbody b, string kind)
    {
        int metal = System.Array.IndexOf(MetalNames, kind), wood = System.Array.IndexOf(WoodNames, kind), crystal = System.Array.IndexOf(CrystalNames, kind); bool timber = wood >= 0 || kind == "Handle";
        var feel = timber ? Feel("Wood", .5f, .4f, .35f) : metal >= 0 ? Feel("Ore", .7f, .6f, .12f) : crystal >= 0 ? Feel("Crystal", .5f, .4f, .25f) : Feel("Metal", .45f, .35f, .3f); var look = g.GetComponent<MeshFilter>(); var lumps = new List<(Vector3 at, Vector3 size, float kg)>(); float kg = 0;
        void Box(Vector3 at, Vector3 size) { var c = g.AddComponent<BoxCollider>(); c.center = at; c.size = size; c.sharedMaterial = feel; }
        void Rod(float low, float high, float r) { var c = g.AddComponent<CapsuleCollider>(); c.center = new(0, (low + high) / 2, 0); c.height = high - low; c.radius = r; c.sharedMaterial = feel; }
        (Mesh hull, float volume) Shell(Mesh m, float above) { var h = Hull(m, above); var c = g.AddComponent<MeshCollider>(); c.convex = true; c.sharedMesh = h.hull; c.sharedMaterial = feel; return h; }

        if (Tools.TryGetValue(kind, out var t)) { Rod(t.low, t.high, t.thick); var top = Shell(look.sharedMesh, t.neck).hull.bounds; lumps.Add((new(0, (t.low + t.high) / 2, 0), new(t.thick * 2, t.high - t.low, t.thick * 2), t.shaft)); lumps.Add((top.center, top.size, t.head)); }
        else if (kind is "Blade" or "Sword")
        {
            var m = g.transform.Find("Blade").GetComponent<MeshFilter>().sharedMesh; var f = Game.Now.forge; var d = f.made != null && f.made.blade == m ? f.made : f.rack.Find(r => r.blade == m); Box(m.bounds.center, Vector3.Max(m.bounds.size, Vector3.one * .006f));
            if (d == null) kg = Hull(m).volume * Iron; else { lumps.AddRange(d.lumps); if (d.rings is { Length: > 0 }) { Rod(-.03f - d.length, -.005f, d.Thick); Box(new(0, -.008f, 0), d.guard == 1 ? new(.10f, .012f, .10f) : new(.23f, .022f, .028f)); } }
        }
        else if (kind == "Handle") { var a = look.sharedMesh.bounds; float r = a.extents.x * .92f; Rod(a.min.y, a.max.y, r); lumps.Add((a.center, new(r * 2, a.size.y, r * 2), Mathf.PI * r * r * a.size.y * Woods[Game.Now.forge.wood].density)); if (Game.Now.forge.Guarded) { Box(new(0, -.008f, 0), new(.20f, .02f, .03f)); lumps.Add((new(0, -.008f, 0), new(.20f, .02f, .03f), .14f)); } }
        else if (kind == "ForgingBox") { Box(new(0, .16f, 0), new(.62f, .32f, .48f)); kg = 16; }
        else if (kind == "Tongs") { Box(look.sharedMesh.bounds.center, look.sharedMesh.bounds.size); kg = .83f; }
        else { float all = Shell(look.sharedMesh, -9).volume; kg = kind == "Stone" ? all * Rock : metal >= 0 ? Lump * Metals[metal].density + Mathf.Max(0, all - Lump) * Rock : all * (wood >= 0 ? Woods[wood].density : crystal >= 0 ? Quartz : Iron); }

        if (lumps.Count == 0) b.mass = Mathf.Clamp(kg, .03f, 30); else { Sword.Weigh(b, lumps.ConvertAll(l => (l.at, l.size, l.kg * 100))); var spin = b.inertiaTensor / 100; b.mass /= 100; b.inertiaTensor = spin; }
        return timber ? "chop" : metal >= 0 || crystal >= 0 || kind == "Stone" ? "chip" : "clang";
    }
}

[System.Serializable]
public class SwordData
{
    public const int U = 110, V = 62; public const float Cell = .01f, Thinnest = .0011f, Blunt = .014f; public const int Rings = 16, Sides = 10;
    public float[] metal = new float[U * V]; public float[] mix = new float[4]; public int wood, guard, element = -1, crystal = -1; public float[] rings; public float length = .22f, join = .7f; public Vector2[] rune; public Color glow = new(1, .6f, .25f); public string name = "Sword"; public bool starter, stone;
    public float blows, worn, brittle; public int dips = 1; public const int Tempers = 5; public const float Brittle = .35f; public int Tempered => Mathf.Clamp(dips - 1, 0, Tempers); [System.NonSerialized] public float thisHeat;
    public float Tough => (50 + blows * 1.5f + Tempered * 30) * Average(m => m.hard) * Bond * (1 - brittle);
    public void Temper() { dips++; brittle = Mathf.Max(0, brittle - .15f); worn = Mathf.Max(0, worn - Tough * .35f); }
    public float Bond => Mathf.Lerp(.7f, 1.4f, Mathf.InverseLerp(.5f, 1, join));
    public float Left => Mathf.Clamp01(1 - worn / Tough);
    public void Blow(float force) { thisHeat++; if (stone) return; blows += force * Mathf.Min(1, 40 / Mathf.Max(thisHeat, 1) * .5f + .5f) * (thisHeat > 40 ? .3f : 1); worn = Mathf.Max(0, worn - force * 4); }

    [System.NonSerialized] public Mesh blade; [System.NonSerialized] public List<(Vector3 at, Vector3 size, float kg)> lumps; [System.NonSerialized] public List<(Vector3 a, Vector3 b, bool sharp)> lines; [System.NonSerialized] public float reach, thinness;
    public float Volume { get { float s = 0; foreach (float t in metal) s += t; return s * Cell * Cell; } }
    public float Average(System.Func<Stuff.Metal, float> f) { if (stone) return f(Stuff.Flint); float s = 0, w = 0; for (int i = 0; i < 4; i++) { s += f(Stuff.Metals[i]) * mix[i]; w += mix[i]; } return w > 0 ? s / w : f(Stuff.Metals[0]); }
    public Color Tint { get { if (stone) return Stuff.Flint.tint; Vector4 s = default; float w = 0; for (int i = 0; i < 4; i++) { s += (Vector4)Stuff.Metals[i].tint * mix[i]; w += mix[i]; } return w > 0 ? s / w : Stuff.Metals[0].tint; } }
    public static float[] Whole() { var r = new float[Rings * Sides]; for (int i = 0; i < r.Length; i++) r[i] = .026f; return r; }

    public bool Build()
    {
        if (!Largest()) return false; var t = Smooth(); int u0 = U, u1 = 0; float mean = 0, w = 0; for (int u = 0; u < U; u++) for (int v = 0; v < V; v++) if (t[u * V + v] > Thinnest) { u0 = Mathf.Min(u0, u); u1 = Mathf.Max(u1, u); }
        if (u1 - u0 < 8) return false; for (int u = u0; u < Mathf.Min(u0 + 6, U); u++) for (int v = 0; v < V; v++) { float a = t[u * V + v]; if (a > Thinnest) { mean += v; w++; } } mean /= Mathf.Max(1, w);
        Vector3 At(float u, float v) => new((v - mean) * Cell, (u - u0) * Cell - .004f, 0); float density = Average(m => m.density);

        lumps = new(); for (int u = u0; u <= u1; u += 4) { float kg = 0, sum = 0, thick = 0; int lo = V, hi = 0, n = 0; for (int k = u; k < Mathf.Min(u + 4, U); k++) for (int v = 0; v < V; v++) { float a = t[k * V + v]; if (a <= Thinnest) continue; float g = a * Cell * Cell * density; kg += g; sum += v * g; thick += a; n++; lo = Mathf.Min(lo, v); hi = Mathf.Max(hi, v); } if (kg > 0) { var at = At(u + 1.5f, sum / kg); lumps.Add((at, new((hi - lo + 1) * Cell, .04f, thick / n), kg)); } }
        Handle(density);

        lines = new(); int parts = Mathf.Clamp((u1 - u0) / 16, 2, 5); float widest = 0; var rows = new List<(float mid, float lo, float hi)>(); for (int i = 0; i <= parts; i++) { int u = Mathf.RoundToInt(Mathf.Lerp(u0 + 2, u1 - 1, (float)i / parts)); int lo = V, hi = -1; for (int v = 0; v < V; v++) if (t[u * V + v] > Thinnest) { lo = Mathf.Min(lo, v); hi = Mathf.Max(hi, v); } if (hi < 0) { var p = rows.Count > 0 ? rows[^1] : (mean, mean, mean); rows.Add(p); } else rows.Add(((lo + hi) / 2f, lo + .5f, hi - .5f)); widest = Mathf.Max(widest, hi - lo); }
        bool Thin(int i) { int from = Mathf.RoundToInt(Mathf.Lerp(u0 + 2, u1 - 1, (float)i / parts)), to = Mathf.RoundToInt(Mathf.Lerp(u0 + 2, u1 - 1, (i + 1f) / parts)); float s = 0; int n = 0; for (int u = from; u <= to; u++) { int lo = -1, hi = -1; for (int v = 0; v < V; v++) if (metal[u * V + v] > Thinnest) { if (lo < 0) lo = v; hi = v; } if (lo < 0) continue; s += Mathf.Min(metal[u * V + lo] + metal[u * V + Mathf.Min(lo + 1, hi)], metal[u * V + hi] + metal[u * V + Mathf.Max(hi - 1, lo)]) / 2; n++; } return n == 0 || s / n < Blunt; }
        for (int i = 0; i < parts; i++) { float a = Mathf.Lerp(u0 + 2, u1 - 1, (float)i / parts), b = Mathf.Lerp(u0 + 2, u1 - 1, (i + 1f) / parts); bool thin = Thin(i); if (wide = widest > 9) { lines.Add((At(a, rows[i].lo), At(b, rows[i + 1].lo), thin)); lines.Add((At(a, rows[i].hi), At(b, rows[i + 1].hi), thin)); } lines.Add((At(a, rows[i].mid), At(b, rows[i + 1].mid), thin)); }
        reach = (u1 - u0) * Cell; float full = 0; int cells = 0; foreach (float a in t) if (a > Thinnest) { full += a; cells++; } thinness = Mathf.Clamp(.0042f / (full / cells), .55f, 1.25f);
        blade = Shape(t, u0, u1, At, 1500); return true;
    }

    public float Thick { get { if (rings is not { Length: > 0 }) return .012f; float s = 0; int n = 0; for (int r = 0; r < Rings; r++) { float y = length * r / (Rings - 1); if (y is > .03f and < .11f) for (int k = 0; k < Sides; k++) { s += rings[r * Sides + k]; n++; } } return s / Mathf.Max(n, 1); } }
    public bool Middle(int i) => lines.Count % 3 != 0 || !wide || i % 3 == 2;
    [System.NonSerialized] bool wide;

    public GameObject Model(Game game, out Material metal, bool handle = true)
    {
        var g = new GameObject("Forged"); GameObject Add(string n, Mesh m, Material mat, Vector3 at = default) { var o = new GameObject(n); o.transform.SetParent(g.transform, false); o.transform.localPosition = at; o.AddComponent<MeshFilter>().sharedMesh = m; var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return o; }
        metal = new Material(game.bladeMat); metal.SetFloat("_Worn", 1 - Left); metal.SetFloat("_Folds", dips); metal.SetFloat("_Stone", stone ? 1 : 0); if (blade == null) Build(); Add("Blade", blade, metal); if (!handle) return g; Add("Handle", Grip(), wood == 3 ? game.moonMat : game.timberMat); Add("Guard", game.Prop(guard switch { 1 => "GuardRound", 2 => "GuardWings", _ => "GuardBar" }), game.swordMat, new(0, -.008f, 0)); return g;
    }

    void Handle(float density)
    {
        if (starter) { lumps.Add((Sword.Grip, new(.03f, .15f, .036f), .14f)); lumps.Add((new(0, -.187f, 0), new(.048f, .04f, .04f), .20f)); lumps.Add((Vector3.zero, new(.21f, .02f, .03f), .16f)); return; }
        if (rings is not { Length: > 0 }) return;
        float step = length / Rings, d = Stuff.Woods[wood].density; for (int r = 0; r < Rings; r++) { float a = 0; for (int s = 0; s < Sides; s++) a += rings[r * Sides + s]; a /= Sides; lumps.Add((new(0, -.02f - step * (r + .5f), 0), new(a * 2, step, a * 2), Mathf.PI * a * a * step * d)); }
        lumps.Add((new(0, -.02f - length - .012f, 0), new(.045f, .035f, .045f), .10f)); lumps.Add((new(0, -.008f, 0), guard == 1 ? new(.10f, .012f, .10f) : new(.24f, .02f, .03f), guard == 2 ? .20f : .14f));
    }

    bool Largest()
    {
        var group = new int[U * V]; var sizes = new List<float> { 0 }; var todo = new Stack<int>();
        for (int i = 0; i < metal.Length; i++) { if (group[i] != 0 || metal[i] < Thinnest) continue; int g = sizes.Count; sizes.Add(0); todo.Push(i); group[i] = g; while (todo.Count > 0) { int c = todo.Pop(); sizes[g] += metal[c]; int u = c / V, v = c % V; void Go(int a, int b) { if (a < 0 || b < 0 || a >= U || b >= V) return; int n = a * V + b; if (group[n] == 0 && metal[n] >= Thinnest) { group[n] = g; todo.Push(n); } } Go(u - 1, v); Go(u + 1, v); Go(u, v - 1); Go(u, v + 1); } }
        int best = 0; for (int g = 1; g < sizes.Count; g++) if (sizes[g] > sizes[best]) best = g; if (best == 0) return false; for (int i = 0; i < metal.Length; i++) if (group[i] != best) metal[i] = 0; return true;
    }
    public (int row, float area, float thick) Weakest()
    {
        var t = Smooth(); int u0 = U, u1 = 0; for (int u = 0; u < U; u++) for (int v = 0; v < V; v++) if (t[u * V + v] > Thinnest) { u0 = Mathf.Min(u0, u); u1 = Mathf.Max(u1, u); } var worst = (row: -1, area: 9f, thick: 9f); int last = u1 - Mathf.Max(5, (u1 - u0) / 5);
        for (int u = u0 + 4; u <= last; u++) { float sum = 0; int n = 0; for (int k = u - 1; k <= u + 1; k++) for (int v = 0; v < V; v++) if (t[k * V + v] > Thinnest) { sum += t[k * V + v]; n++; } if (n > 0 && sum * Cell / 3 < worst.area) worst = (u, sum * Cell / 3, sum / n); } return worst;
    }
    public bool Frail { get { if (stone) return false; var w = Weakest(); return !starter && w.row >= 0 && (w.area < Tuning.FrailArea || w.thick < Tuning.FrailThick); } }
    public float Low { get { for (int i = 0; i < metal.Length; i++) if (metal[i] > Thinnest) return i / V; return 0; } }
    public SwordData Split(int row) { var top = new SwordData { stone = stone, mix = (float[])mix.Clone(), blows = blows, dips = dips, worn = worn }; for (int i = row * V; i < metal.Length; i++) { top.metal[i] = metal[i]; metal[i] = 0; } blade = null; return top; }
    float[] Smooth()
    {
        var a = (float[])metal.Clone(); var b = new float[a.Length]; for (int pass = 0; pass < 2; pass++) { for (int u = 0; u < U; u++) for (int v = 0; v < V; v++) { float s = 0, w = 0; for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) { int p = u + x, q = v + y; float k = x == 0 && y == 0 ? 4 : x == 0 || y == 0 ? 2 : 1; w += k; if (p >= 0 && q >= 0 && p < U && q < V) s += a[p * V + q] * k; } b[u * V + v] = s / w; } (a, b) = (b, a); } return a;
    }

    Mesh Shape(float[] t, int u0, int u1, System.Func<float, float, Vector3> at, int most)
    {
        for (int step = 1; ; step++)
        {
            var v = new List<Vector3>(); var c = new List<Color>(); var tri = new List<int>(); var seen = new Dictionary<(int, int, int), int>(); var tint = Tint; float T(int u, int w) => u < 0 || w < 0 || u >= U || w >= V ? 0 : t[u * V + w];
            for (int side = 0; side < 2; side++) for (int u = u0 / step * step - step; u <= u1 + step; u += step) for (int w = -step; w < V + step; w += step)
            {
                var corner = new (int u, int v)[] { (u, w), (u + step, w), (u + step, w + step), (u, w + step) }; var poly = new List<int>(6);
                for (int k = 0; k < 4; k++)
                {
                    var (a, b) = (corner[k], corner[(k + 1) % 4]); float x = T(a.u, a.v), y = T(b.u, b.v);
                    if (x > Thinnest) { var key = (side, a.u * 1000 + a.v, -1); if (!seen.TryGetValue(key, out int i)) { seen[key] = i = v.Count; v.Add(at(a.u, a.v) + Vector3.forward * (x * .5f * (side == 0 ? 1 : -1))); c.Add(new(tint.r, tint.g, tint.b, Mathf.Clamp01(x / .02f))); } poly.Add(i); }
                    if (x > Thinnest != y > Thinnest) { int p = a.u * 1000 + a.v, q = b.u * 1000 + b.v; var key = (side, Mathf.Min(p, q), Mathf.Max(p, q)); if (!seen.TryGetValue(key, out int i)) { seen[key] = i = v.Count; float f = (Thinnest - x) / (y - x); v.Add(at(Mathf.Lerp(a.u, b.u, f), Mathf.Lerp(a.v, b.v, f))); c.Add(new(tint.r, tint.g, tint.b, 0)); } poly.Add(i); }
                }
                for (int k = 2; k < poly.Count; k++) { tri.Add(poly[0]); if (side == 0) { tri.Add(poly[k - 1]); tri.Add(poly[k]); } else { tri.Add(poly[k]); tri.Add(poly[k - 1]); } }
            }
            if (tri.Count / 3 > most && step < 4) continue; var m = new Mesh { name = "Blade" }; m.SetVertices(v); m.SetColors(c); m.SetTriangles(tri, 0); m.RecalculateNormals(); m.RecalculateBounds(); if (v.Count > 0 && Vector3.Dot(m.normals[0], Vector3.forward) < 0) { tri.Reverse(); m.SetTriangles(tri, 0); m.RecalculateNormals(); } return m;
        }
    }

    public Mesh Grip()
    {
        rings ??= Whole(); var v = new List<Vector3>(); var c = new List<Color>(); var uv = new List<Vector2>(); var t = new List<int>(); float step = length / (Rings - 1); Stuff.Wood w = Stuff.Woods[wood];
        for (int r = -1; r <= Rings; r++) for (int s = 0; s <= Sides; s++) { int k = Mathf.Clamp(r, 0, Rings - 1); float a = s * Mathf.PI * 2 / Sides, rad = r != k ? 0 : rings[k * Sides + s % Sides]; v.Add(new(Mathf.Cos(a) * rad, -.016f - step * k, Mathf.Sin(a) * rad)); c.Add(new(w.light.r, w.light.g, w.light.b, rings[k * Sides + s % Sides] < .0255f ? 1 : 0)); uv.Add(new(a * .02f, step * k)); }
        for (int r = 0; r <= Rings; r++) for (int s = 0; s < Sides; s++) { int a = r * (Sides + 1) + s, b = a + Sides + 1; t.AddRange(new[] { a, a + 1, b, a + 1, b + 1, b }); }
        var m = new Mesh { name = "Handle" }; m.SetVertices(v); m.SetColors(c); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateNormals(); return m;
    }

    public float Keen { get { int keen = 0, all = 0; for (int u = 0; u < U; u++) { int lo = -1, hi = -1; for (int v = 0; v < V; v++) if (metal[u * V + v] > Thinnest) { if (lo < 0) lo = v; hi = v; } if (lo < 0) continue; all++; if (Mathf.Min(metal[u * V + lo] + metal[u * V + Mathf.Min(lo + 1, hi)], metal[u * V + hi] + metal[u * V + Mathf.Max(hi - 1, lo)]) / 2 < Blunt * .75f) keen++; } return all == 0 ? 0 : (float)keen / all; } }
    public float Span { get { int all = 0; for (int u = 0; u < U; u++) for (int v = 0; v < V; v++) if (metal[u * V + v] > Thinnest) { all++; break; } return all * Cell; } }
    public (float keen, float kg, float tough, float span) Worth => (Keen, Volume * Average(m => m.density), Tough, Span);
    public static SwordData Flint()
    {
        var d = new SwordData { stone = true }; for (int u = 22; u < 88; u++) { float k = (u - 22f) / 66, half = 4.6f * (k > .72f ? Mathf.Lerp(1, .22f, (k - .72f) / .28f) : 1); for (int v = 0; v < V; v++) { float off = v - V / 2, side = half + 1.3f * (Mathf.PerlinNoise(u * .21f, off < 0 ? 3 : 9) - .5f); if (Mathf.Abs(off) <= side) d.metal[u * V + v] = .017f + .005f * Mathf.PerlinNoise(u * .3f, v * .3f); } } return d;
    }

    public static SwordData Plain(int metal, float length = .74f, float width = .05f, float thick = .0045f)
    {
        var d = new SwordData { rings = Whole() }; int n = Mathf.RoundToInt(length / Cell), half = Mathf.Max(1, Mathf.RoundToInt(width / Cell / 2)); for (int u = 3; u < 3 + n && u < U; u++) { float k = (u - 3f) / n, w = k > .82f ? Mathf.Lerp(half, 0, (k - .82f) / .18f) : half; for (int v = V / 2 - half; v <= V / 2 + half; v++) if (Mathf.Abs(v - V / 2) <= w) d.metal[u * V + v] = thick; } d.mix[metal] = 1; for (int i = 0; i < d.rings.Length; i++) d.rings[i] = .0165f; return d;
    }
}
