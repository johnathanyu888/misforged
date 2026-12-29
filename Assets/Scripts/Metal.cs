using UnityEngine;

public class Metal
{
    const int U = SwordData.U, V = SwordData.V; const float Cell = SwordData.Cell, Most = .045f; public readonly SwordData data; public float heat = 1, wet, thick = .006f; public bool changed = true; readonly float[] add = new float[U * V]; Vector3[] at; Color[] tone; public const float Warm = .55f;
    public Metal(SwordData data) { this.data = data; }
    float[] T => data.metal;
    public static Vector2 Spot(Vector3 p) => new(p.x / Cell + U * .5f, p.z / Cell + V * .5f);
    public static Vector3 Place(float u, float v, float y = 0) => new((u - U * .5f) * Cell, y, (v - V * .5f) * Cell);
    public float Thick(Vector3 p) { var s = Spot(p); int u = Mathf.RoundToInt(s.x), v = Mathf.RoundToInt(s.y); return u < 0 || v < 0 || u >= U || v >= V ? 0 : T[u * V + v]; }
    public bool Any => data.Volume > 1e-6f;
    static float Kelvin(float heat) => 673 + 800 * heat;
    public static float Glow(float heat) => Mathf.Pow(Kelvin(heat) / Kelvin(1), 4) * Mathf.InverseLerp(0, .2f, heat);
    public static float Air(float heat, float thick, float dt) => heat <= Warm ? heat : Mathf.Max(Warm, heat - .8f * 5.67e-8f * Mathf.Pow(Kelvin(heat), 4) / (4.8e6f * Mathf.Max(thick, .003f)) / 800 * dt);
    float Soft(float least) => Mathf.Lerp(least, 1, Mathf.InverseLerp(Warm, .85f, heat));

    public bool Slide(int du, int dv)
    {
        for (int u = 0; u < U; u++) for (int v = 0; v < V; v++) if (T[u * V + v] > 0 && (u + du < 2 || u + du > U - 3 || v + dv < 2 || v + dv > V - 3)) return false; var was = (float[])T.Clone(); System.Array.Clear(T, 0, T.Length); for (int u = 0; u < U; u++) for (int v = 0; v < V; v++) if (was[u * V + v] > 0) T[(u + du) * V + v + dv] = was[u * V + v]; return changed = true;
    }
    public Vector3 End(float side)
    {
        Vector3 best = default; float far = -9; for (int u = 0; u < U; u++) for (int v = 0; v < V; v++) if (T[u * V + v] > SwordData.Thinnest) { var p = Place(u, v); float d = p.x * side - Mathf.Abs(p.z) * .5f; if (d > far) { far = d; best = p; } } best.x -= side * .035f; best.y = Thick(best); return best;
    }

    public void Pour(Vector3 p, float volume, int metal)
    {
        var s = Spot(p); float r = 2.2f, w = 0; for (int pass = 0; pass < 2; pass++) for (int u = Mathf.Max(1, (int)(s.x - r)); u <= Mathf.Min(U - 2, s.x + r + 1); u++) for (int v = Mathf.Max(1, (int)(s.y - r)); v <= Mathf.Min(V - 2, s.y + r + 1); v++) { float d = (new Vector2(u, v) - s).magnitude; if (d > r) continue; float k = 1 - d / r; if (pass == 0) w += k; else T[u * V + v] += volume * k / w / (Cell * Cell); }
        if (w > 0) { data.mix[metal] += volume * 1e4f; wet = Mathf.Max(wet, .9f); changed = true; }
    }

    public void Run(float dt)
    {
        if (wet <= 0) return; wet -= dt; float stiff = Mathf.Lerp(.0065f, .0045f, Mathf.Clamp01(wet)); for (int pass = 0; pass < 2; pass++) { System.Array.Clear(add, 0, add.Length); for (int u = 1; u < U - 1; u++) for (int v = 1; v < V - 1; v++) { int i = u * V + v; float h = T[i]; if (h <= stiff) continue; float spare = (h - stiff) * .25f; Flow(i, i + 1, spare); Flow(i, i - 1, spare); Flow(i, i + V, spare); Flow(i, i - V, spare); } for (int i = 0; i < add.Length; i++) T[i] += add[i]; } changed = true;
        void Flow(int a, int b, float spare) { int u = b / V, v = b % V; if (u < 1 || v < 1 || u > U - 2 || v > V - 2) return; float d = Mathf.Min((T[a] - T[b]) * .16f, spare); if (d > 0) { add[a] -= d; add[b] += d; } }
    }

    public bool Under(Vector3 p, float radius = .036f) { var s = Spot(p); float r = radius / Cell; for (int u = Mathf.Max(1, (int)(s.x - r)); u <= Mathf.Min(U - 2, s.x + r + 1); u++) for (int v = Mathf.Max(1, (int)(s.y - r)); v <= Mathf.Min(V - 2, s.y + r + 1); v++) if (T[u * V + v] > SwordData.Thinnest && (new Vector2(u, v) - s).magnitude <= r) return true; return false; }

    public bool Chip(Vector3 p, float force, float radius = .055f)
    {
        var s = Spot(p); float r = radius / Cell; bool any = false; bool Bare(int a, int b) => a < 0 || b < 0 || a >= U || b >= V || T[a * V + b] <= SwordData.Thinnest; System.Array.Clear(add, 0, add.Length);
        for (int u = Mathf.Max(1, (int)(s.x - r)); u <= Mathf.Min(U - 2, s.x + r + 1); u++) for (int v = Mathf.Max(1, (int)(s.y - r)); v <= Mathf.Min(V - 2, s.y + r + 1); v++)
        {
            int i = u * V + v; if (T[i] <= SwordData.Thinnest || (new Vector2(u, v) - s).magnitude > r) continue; int e = 4; for (int k = 1; k < 4 && e == 4; k++) if (Bare(u, v - k) || Bare(u, v + k) || Bare(u + k, v)) e = k; if (e == 4) continue;
            float to = .0036f + .0042f * (e - 1) + Random.Range(0, .0012f); if (T[i] > to) add[i] = Mathf.Min(T[i], Mathf.Lerp(T[i], to, .45f + .6f * force)) - T[i]; any |= add[i] < 0;
        }
        for (int i = 0; i < add.Length; i++) T[i] += add[i]; changed |= any; return any;
    }

    public float Hammer(Vector3 p, float force, float radius = .042f)
    {
        if (heat < .2f) return 0; var s = Spot(p); float r = radius / Cell, moved = 0, mean = 0; int n = 0; var lean = Vector2.zero; for (int u = Mathf.Max(1, (int)(s.x - r)); u <= Mathf.Min(U - 2, s.x + r + 1); u++) for (int v = Mathf.Max(1, (int)(s.y - r)); v <= Mathf.Min(V - 2, s.y + r + 1); v++) if ((new Vector2(u, v) - s).magnitude <= r && T[u * V + v] > 0) { mean += T[u * V + v]; lean += (new Vector2(u, v) - s) * T[u * V + v]; n++; }
        if (n == 0) return 0; lean /= mean * r; mean /= n; if (lean.magnitude > Tuning.HammerPack) return Pack(s, r, lean.normalized, Mathf.Clamp01(force * Soft(.55f))) * Cell * Cell; float hard = Mathf.Clamp01(force * Soft(.55f)), to = Mathf.Max(.0032f, mean * (1 - .64f * hard)); if (!data.stone) data.brittle = Mathf.Min(SwordData.Brittle, data.brittle + .022f * hard);
        for (int u = Mathf.Max(1, (int)(s.x - r)); u <= Mathf.Min(U - 2, s.x + r + 1); u++) for (int v = Mathf.Max(1, (int)(s.y - r)); v <= Mathf.Min(V - 2, s.y + r + 1); v++) { float d = (new Vector2(u, v) - s).magnitude; int i = u * V + v; float bowl = to * (1 + .25f * d * d / (r * r)); if (d > r || T[i] <= bowl) continue; float e = (T[i] - bowl) * Mathf.Clamp01((r - d) * .8f + .35f); T[i] -= e; moved += e; }
        if (moved > 0) { Ring(s, r * .8f, r + 1.6f, Vector2.zero, moved); Even(s, r + 3); changed = true; } return moved * Cell * Cell;
    }

    float Pack(Vector2 s, float r, Vector2 way, float much)
    {
        float moved = 0; System.Array.Clear(add, 0, add.Length);
        for (int u = Mathf.Max(1, (int)(s.x - r)); u <= Mathf.Min(U - 2, s.x + r + 1); u++) for (int v = Mathf.Max(1, (int)(s.y - r)); v <= Mathf.Min(V - 2, s.y + r + 1); v++)
        {
            var off = new Vector2(u, v) - s; float d = off.magnitude; int i = u * V + v; if (d > r || T[i] <= 0) continue; float e = T[i] * Mathf.Clamp01(1.25f - d / r) * much;
            for (float step = 2.4f; step > .9f; step -= .7f) { int a = Mathf.RoundToInt(u + way.x * step), b = Mathf.RoundToInt(v + way.y * step), k = a * V + b; if (k == i || a < 1 || b < 1 || a > U - 2 || b > V - 2 || T[k] <= SwordData.Thinnest || T[k] + add[k] + e > Most) continue; add[i] -= e; add[k] += e; moved += e; break; }
        }
        for (int i = 0; i < add.Length; i++) T[i] += add[i]; if (moved > 0) changed = true; return moved;
    }

    void Even(Vector2 s, float r)
    {
        System.Array.Clear(add, 0, add.Length); for (int u = Mathf.Max(1, (int)(s.x - r)); u <= Mathf.Min(U - 3, s.x + r); u++) for (int v = Mathf.Max(1, (int)(s.y - r)); v <= Mathf.Min(V - 3, s.y + r); v++) { int i = u * V + v; Share(i, i + 1); Share(i, i + V); }
        for (int i = 0; i < add.Length; i++) T[i] += add[i]; void Share(int a, int b) { float d = (T[a] - T[b]) * .15f; add[a] -= d; add[b] += d; }
    }

    void Ring(Vector2 s, float from, float to, Vector2 way, float much)
    {
        way = way.sqrMagnitude > 1e-4f ? way.normalized : Vector2.zero; for (int grow = 0; grow < 6 && much > 1e-9f; grow++, to += 1.5f)
        {
            float w = 0, given = 0; for (int pass = 0; pass < 2; pass++) for (int u = Mathf.Max(1, Mathf.FloorToInt(s.x - to)); u <= Mathf.Min(U - 2, Mathf.CeilToInt(s.x + to)); u++) for (int v = Mathf.Max(1, Mathf.FloorToInt(s.y - to)); v <= Mathf.Min(V - 2, Mathf.CeilToInt(s.y + to)); v++) { var d = new Vector2(u, v) - s; float m = d.magnitude; int i = u * V + v; if (m < from || m > to || T[i] >= Most) continue; float k = way == Vector2.zero ? 1 : Mathf.Max(.04f, .25f + Vector2.Dot(d / m, way)); k *= T[i] > .0005f ? 1.6f : 1; if (pass == 0) w += k; else { float g = Mathf.Min(much * k / w, Most - T[i]); T[i] += g; given += g; } }
            much -= given;
        }
        if (much > 1e-9f) { int i = Mathf.Clamp(Mathf.RoundToInt(s.x), 1, U - 2) * V + Mathf.Clamp(Mathf.RoundToInt(s.y), 1, V - 2); T[i] += much; }
    }

    public void Draw(Mesh m)
    {
        if (m.vertexCount != U * V) { var tri = new int[(U - 1) * (V - 1) * 6]; int k = 0; for (int u = 0; u < U - 1; u++) for (int v = 0; v < V - 1; v++) { int a = u * V + v; tri[k++] = a; tri[k++] = a + 1; tri[k++] = a + V; tri[k++] = a + 1; tri[k++] = a + V + 1; tri[k++] = a + V; } m.Clear(); m.vertices = new Vector3[U * V]; m.SetTriangles(tri, 0); m.MarkDynamic(); }
        var p = at ??= new Vector3[U * V]; var c = tone ??= new Color[U * V]; var tint = data.Tint; float sum = 0; int wide = 0; for (int u = 0; u < U; u++) for (int v = 0; v < V; v++) { int i = u * V + v; float h = T[i]; if (h > SwordData.Thinnest) { sum += h; wide++; } if (u > 0 && v > 0 && u < U - 1 && v < V - 1) h = h * .5f + (T[i - 1] + T[i + 1] + T[i - V] + T[i + V]) * .125f; p[i] = Place(u, v, h * 1.25f - .0006f); c[i] = new(tint.r, tint.g, tint.b, Mathf.Clamp01(h / .02f)); }
        if (wide > 0) thick = sum / wide; m.vertices = p; m.colors = c; m.RecalculateNormals(); m.bounds = new Bounds(Vector3.zero, new(U * Cell, .2f, V * Cell)); changed = false;
    }
}
