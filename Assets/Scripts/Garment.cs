using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[DefaultExecutionOrder(-5)]
public class Garment : MonoBehaviour
{
    public SkinnedMeshRenderer skin;
    [HideInInspector] public byte[] cloth;
    public float fray = .006f;
    public static int LastEdges;
    const int MaxExtra = 2500;

    readonly List<Vector3> hilts = new(), tips = new(); Mesh own, posed; int start; List<byte> tag;

    public void Sweep(Vector3 hilt, Vector3 tip) { hilts.Add(hilt); tips.Add(tip); }

    public List<Scrap> EndSweep()
    {
        var off = new List<Scrap>();
        if (hilts.Count > 1 && Near()) { Cut(off); Stir(); }
        hilts.Clear(); tips.Clear(); return off;
    }

    bool Touched()
    {
        if (cloth == null || System.Array.IndexOf(cloth, (byte)1) < 0) return false; if (weave == null) return true; float wide = .22f * transform.lossyScale.y; for (int k = 0; k < x.Length; k++) for (int i = 0; i < tips.Count; i++) if ((x[k] - Nearest(x[k], hilts[i], tips[i])).sqrMagnitude < wide * wide) return true; return false;
    }
    bool Near() { var b = skin.bounds; b.Expand(.3f); for (int i = 0; i < tips.Count; i++) if (b.Contains(tips[i]) || b.Contains(hilts[i]) || b.IntersectRay(new Ray(hilts[i], tips[i] - hilts[i]), out float d) && d < (tips[i] - hilts[i]).magnitude) return true; return false; }

    struct Point { public Vector3 p, n, w, wn; public Vector4 t; public Vector2 uv; public Color c; public BoneWeight b; }

    void Cut(List<Scrap> off)
    {
        Own();
        if (own.vertexCount > start + MaxExtra || !Touched()) return;
        skin.BakeMesh(posed, true); var to = skin.transform.localToWorldMatrix;
        Vector3[] P = own.vertices, N = own.normals, W = posed.vertices, WN = posed.normals; var T = own.tangents; var U = own.uv; var C = own.colors; var B = own.boneWeights; int[] tri = own.GetTriangles(0), glow = own.subMeshCount > 1 ? own.GetTriangles(1) : null;
        var v = new List<Point>(P.Length + 256);
        for (int i = 0; i < P.Length; i++) v.Add(new Point { p = P[i], n = N[i], t = T[i], uv = U[i], c = C[i], b = B[i], w = to.MultiplyPoint3x4(W[i]), wn = to.MultiplyVector(WN[i]).normalized });

        var spot = new Dictionary<Vector3Int, int>(); var id = new List<int>(new int[P.Length]); int ids = 0;
        for (int i = 0; i < P.Length; i++) if (tag[i] > 0) { var q = Vector3Int.RoundToInt(P[i] * 20000); if (!spot.TryGetValue(q, out int k)) spot[q] = k = ids++; id[i] = k; }

        var hits = new Dictionary<(int, int), float>(); var ends = new Dictionary<(int, int), int>(); var made = new Dictionary<(int, int), int>(); bool any = false;
        float Hit(int a, int b)
        {
            bool swap = id[a] > id[b]; var key = swap ? (id[b], id[a]) : (id[a], id[b]);
            if (!hits.TryGetValue(key, out float t)) { t = Cross(v[swap ? b : a].w, v[swap ? a : b].w); if (t >= 0) { float len = (v[a].w - v[b].w).magnitude; t = Mathf.Clamp(t + (Mathf.PerlinNoise(key.Item1 * .73f, key.Item2 * .37f) - .5f) * 2 * fray / Mathf.Max(len, .001f), .04f, .96f); any = true; } hits[key] = t; }
            return t < 0 ? -1 : swap ? 1 - t : t;
        }
        int New(int a, int b, float t)
        {
            if (made.TryGetValue((a, b), out int i)) return i;
            Point x = v[a], y = v[b]; i = v.Count; made[(a, b)] = i;
            v.Add(new Point { p = Vector3.Lerp(x.p, y.p, t), n = Vector3.Lerp(x.n, y.n, t).normalized, w = Vector3.Lerp(x.w, y.w, t), wn = Vector3.Lerp(x.wn, y.wn, t).normalized, t = x.t, uv = Vector2.Lerp(x.uv, y.uv, t), c = Singe(Color.Lerp(x.c, y.c, t), .5f), b = Mix(x.b, y.b, t) });
            if (!ends.TryGetValue((id[a], id[b]), out int k)) ends[(id[a], id[b])] = k = ids++;
            id.Add(k); tag.Add(1); return i;
        }

        var body = new List<int>(tri.Length); var parts = new List<int>();
        for (int i = 0; i < tri.Length; i += 3)
        {
            int a = tri[i], b = tri[i + 1], c = tri[i + 2];
            if (tag[a] == 0) { body.Add(a); body.Add(b); body.Add(c); continue; }
            float ab = Hit(a, b), bc = Hit(b, c), ca = Hit(c, a); int n = (ab >= 0 ? 1 : 0) + (bc >= 0 ? 1 : 0) + (ca >= 0 ? 1 : 0);
            if (n == 1 || n == 2)
            {
                while (!(n == 1 ? ab >= 0 : ab >= 0 && ca >= 0)) { (a, b, c) = (b, c, a); (ab, bc, ca) = (bc, ca, ab); }
                int p = New(a, b, ab), q = New(b, a, 1 - ab);
                if (n == 1) parts.AddRange(new[] { a, p, c, q, b, c });
                else { int r = New(a, c, 1 - ca), s = New(c, a, ca); parts.AddRange(new[] { a, p, r, q, b, c, q, c, s }); }
            }
            else { parts.Add(a); parts.Add(b); parts.Add(c); }
        }
        if (!any) { tag.RemoveRange(P.Length, tag.Count - P.Length); return; }

        var up = new int[ids]; for (int i = 0; i < ids; i++) up[i] = i;
        int Root(int i) { while (up[i] != i) i = up[i] = up[up[i]]; return i; }
        for (int i = 0; i < parts.Count; i += 3) { up[Root(id[parts[i]])] = Root(id[parts[i + 1]]); up[Root(id[parts[i + 1]])] = Root(id[parts[i + 2]]); }
        var sewn = new HashSet<int>(); foreach (int i in parts) if (tag[i] == 2) sewn.Add(Root(id[i]));
        var loose = new Dictionary<int, List<int>>();
        for (int i = 0; i < parts.Count; i += 3)
        {
            int r = Root(id[parts[i]]); List<int> to_ = body; if (!sewn.Contains(r) && !loose.TryGetValue(r, out to_)) loose[r] = to_ = new List<int>();
            to_.Add(parts[i]); to_.Add(parts[i + 1]); to_.Add(parts[i + 2]);
        }

        int m = v.Count; P = new Vector3[m]; N = new Vector3[m]; T = new Vector4[m]; U = new Vector2[m]; C = new Color[m]; B = new BoneWeight[m];
        for (int i = 0; i < m; i++) { var q = v[i]; P[i] = q.p; N[i] = q.n; T[i] = q.t; U[i] = q.uv; C[i] = q.c; B[i] = q.b; }
        Fill(P, N, T, U, C, B, body, glow);

        LastEdges = hits.Values.Count(t => t >= 0);
        var push = (tips[^1] - tips[0]).normalized * 1.1f;
        foreach (var piece in loose.Values)
        {
            var map = new Dictionary<int, int>(); var q = new List<Point>(); var t = new int[piece.Count];
            for (int i = 0; i < t.Length; i++) { if (!map.TryGetValue(piece[i], out int k)) { map[piece[i]] = k = q.Count; q.Add(v[piece[i]]); } t[i] = k; }
            off.Add(Scrap.Drop(q.ConvertAll(x => x.w), q.ConvertAll(x => x.wn), q.ConvertAll(x => x.t), q.ConvertAll(x => x.uv), q.ConvertAll(x => x.c), t, skin.sharedMaterial, push));
        }
    }

    void Own() { if (own) return; own = Instantiate(skin.sharedMesh); own.name = skin.sharedMesh.name + " (cut)"; own.MarkDynamic(); start = own.vertexCount; tag = new List<byte>(cloth); posed = new Mesh(); }
    void Fill(Vector3[] P, Vector3[] N, Vector4[] T, Vector2[] U, Color[] C, BoneWeight[] B, List<int> body, IList<int> glow)
    {
        own.triangles = new int[0]; own.vertices = P; own.normals = N; own.tangents = T; own.uv = U; own.colors = C; own.boneWeights = B; own.subMeshCount = glow == null ? 1 : 2; own.SetTriangles(body, 0); if (glow != null) own.SetTriangles(glow as int[] ?? glow.ToArray(), 1); skin.sharedMesh = own;
    }

    public (Vector3[] p, Vector3[] n, int[] t) Posed()
    {
        Own(); if (skin.sharedMesh != own) skin.sharedMesh = own; skin.BakeMesh(posed, true); var to = skin.transform.localToWorldMatrix; var p = posed.vertices; var n = posed.normals; for (int i = 0; i < p.Length; i++) { p[i] = to.MultiplyPoint3x4(p[i]); n[i] = to.MultiplyVector(n[i]).normalized; } return (p, n, own.GetTriangles(0));
    }

    public Mesh Sever(HashSet<Transform> limb, Vector3 at, Vector3 n, Material hot, out Vector3 mid)
    {
        mid = at; var (W, WN, tri) = Posed(); Vector3[] P = own.vertices, N = own.normals; var T = own.tangents; var U = own.uv; var C = own.colors; var B = own.boneWeights; int[] old = own.subMeshCount > 1 ? own.GetTriangles(1) : new int[0]; var bones = skin.bones; var on = System.Array.ConvertAll(bones, limb.Contains); if (C.Length == 0) C = Enumerable.Repeat(Color.white, P.Length).ToArray();
        int had = P.Length; var v = new List<Point>(400); Point V(int i) => i >= had ? v[i - had] : new Point { p = P[i], n = N[i], t = T[i], uv = U[i], c = C[i], b = B[i], w = W[i], wn = WN[i] }; Vector3 At(int i) => i >= had ? v[i - had].w : W[i]; var sides = new float[P.Length]; for (int i = 0; i < sides.Length; i++) sides[i] = Vector3.Dot(W[i] - at, n); bool In(int i) => on[B[i].boneIndex0]; float Side(int i) => sides[i];
        List<int> stay = new(), fall = new(), stayCap = new(), fallCap = new(); var made = new Dictionary<(int, int), int>(); var rim = new List<(int a, int b)>();
        int New(int a, int b) { var key = a < b ? (a, b) : (b, a); if (made.TryGetValue(key, out int i)) return i; Point x = V(key.Item1), y = V(key.Item2); float s = Side(key.Item1), t = s / (s - Side(key.Item2)); i = had + v.Count; made[key] = i; tag.Add(tag[key.Item1] > 0 ? (byte)1 : (byte)0); v.Add(new Point { p = Vector3.Lerp(x.p, y.p, t), n = Vector3.Lerp(x.n, y.n, t).normalized, w = Vector3.Lerp(x.w, y.w, t), wn = Vector3.Lerp(x.wn, y.wn, t).normalized, t = x.t, uv = Vector2.Lerp(x.uv, y.uv, t), c = Singe(Color.Lerp(x.c, y.c, t), .2f), b = tag[key.Item1] > 0 ? Mix(x.b, y.b, t) : x.b }); return i; }
        void Sort(int[] from, List<int> keep, List<int> off, bool edge)
        {
            for (int i = 0; i < from.Length; i += 3)
            {
                int a = from[i], b = from[i + 1], c = from[i + 2]; if (!(In(a) && In(b) && In(c))) { keep.Add(a); keep.Add(b); keep.Add(c); continue; }
                bool x = Side(a) > 0, y = Side(b) > 0, z = Side(c) > 0; if (x == y && y == z) { var to = x ? off : keep; to.Add(a); to.Add(b); to.Add(c); continue; }
                while (!(x != y && x != z)) { (a, b, c) = (b, c, a); (x, y, z) = (y, z, x); } int p = New(a, b), q = New(a, c); (x ? off : keep).AddRange(new[] { a, p, q }); (x ? keep : off).AddRange(new[] { p, b, c, p, c, q }); if (edge && tag[a] == 0) rim.Add((p, q));
            }
        }
        Sort(tri, stay, fall, true); Sort(old, stayCap, fallCap, false); if (fall.Count < 30) { tag.RemoveRange(P.Length, tag.Count - P.Length); return null; }

        var spot = new Dictionary<Vector3Int, int>(); int Id(int i) { var k = Vector3Int.RoundToInt(At(i) * 4000); if (!spot.TryGetValue(k, out int g)) spot[k] = g = spot.Count; return g; } var ends = rim.Select(e => (Id(e.a), Id(e.b))).ToArray(); var up = Enumerable.Range(0, spot.Count).ToArray(); int Root(int i) { while (up[i] != i) i = up[i] = up[up[i]]; return i; } foreach (var (a, b) in ends) up[Root(a)] = Root(b);
        Vector3 e1 = Vector3.Cross(n, Mathf.Abs(n.y) < .9f ? Vector3.up : Vector3.right).normalized, e2 = Vector3.Cross(n, e1), ln = skin.transform.InverseTransformDirection(n);
        foreach (var loop in Enumerable.Range(0, rim.Count).GroupBy(i => Root(ends[i].Item1)))
        {
            var ids = loop.ToArray(); if (ids.Length < 3) continue; Vector3 cw = Vector3.zero, cp = Vector3.zero; foreach (int i in ids) { cw += (At(rim[i].a) + At(rim[i].b)) / (2 * ids.Length); cp += (V(rim[i].a).p + V(rim[i].b).p) / (2 * ids.Length); }
            foreach (int i in ids) { var (a, b) = rim[i]; if (Vector3.Dot(Vector3.Cross(At(a) - cw, At(b) - cw), n) < 0) (a, b) = (b, a); int k = had + v.Count; foreach (var (p, w) in new[] { (cp, cw), (V(a).p, At(a)), (V(b).p, At(b)) }) { v.Add(new Point { p = p, w = w, n = ln, wn = n, t = new(1, 0, 0, 1), uv = Ember(w == cw ? 0 : 1, wet), c = Grain(Vector3.Dot(w - cw, e1), Vector3.Dot(w - cw, e2)), b = V(a).b }); tag.Add(0); } stayCap.AddRange(new[] { k, k + 1, k + 2 }); fallCap.AddRange(new[] { k, k + 2, k + 1 }); }
        }
        var piece = Piece(had + v.Count, V, fall, fallCap, out mid); int m = had + v.Count; System.Array.Resize(ref P, m); System.Array.Resize(ref N, m); System.Array.Resize(ref T, m); System.Array.Resize(ref U, m); System.Array.Resize(ref C, m); System.Array.Resize(ref B, m); for (int i = had; i < m; i++) { var q = v[i - had]; P[i] = q.p; N[i] = q.n; T[i] = q.t; U[i] = q.uv; C[i] = q.c; B[i] = q.b; }
        Fill(P, N, T, U, C, B, stay, stayCap); if (skin.sharedMaterials.Length < 2) skin.sharedMaterials = new[] { skin.sharedMaterial, hot }; start = Mathf.Max(start, m - MaxExtra); return piece;
    }

    static int[] places = new int[0]; static readonly List<Vector3> pp = new(), pn = new(); static readonly List<Vector4> pt = new(); static readonly List<Vector2> pu = new(); static readonly List<Color> pc = new();
    static Mesh Gather(int count, List<int> tri, List<int> caps, System.Func<int, Vector3> at, System.Action<int> put, out Vector3 mid)
    {
        if (places.Length < count) places = new int[count + 2048]; System.Array.Clear(places, 0, count); pp.Clear(); pn.Clear(); pt.Clear(); pu.Clear(); pc.Clear(); var lo = Vector3.one * 1e9f; var hi = -lo; int used = 0;
        void Pack(List<int> t) { for (int i = 0; i < t.Count; i++) { int k = t[i]; if (places[k] == 0) { places[k] = ++used; var w = at(k); lo = Vector3.Min(lo, w); hi = Vector3.Max(hi, w); put(k); } t[i] = places[k] - 1; } } Pack(tri); Pack(caps); mid = (lo + hi) / 2; for (int i = 0; i < pp.Count; i++) pp[i] -= mid;
        var m = new Mesh { name = "Limb", subMeshCount = 2 }; if (used > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; m.SetVertices(pp); m.SetNormals(pn); m.SetTangents(pt); m.SetUVs(0, pu); m.SetColors(pc); m.SetTriangles(tri, 0); m.SetTriangles(caps, 1); return m;
    }
    static Mesh Piece(int count, System.Func<int, Point> v, List<int> tri, List<int> caps, out Vector3 mid) => Gather(count, tri, caps, i => v(i).w, i => { var q = v(i); pp.Add(q.w); pn.Add(q.wn); pt.Add(q.t); pu.Add(q.uv); pc.Add(q.c); }, out mid);

    public IEnumerable<(Mesh mesh, Vector3 mid)> Shatter(System.Func<Transform, int> group)
    {
        var (W, WN, tri) = Posed(); var T = own.tangents; var U = own.uv; var C = own.colors; var B = own.boneWeights; bool plain = C.Length == 0; var bones = skin.bones; var g = new int[bones.Length]; for (int i = 0; i < g.Length; i++) g[i] = group(bones[i]); int[] caps = own.subMeshCount > 1 ? own.GetTriangles(1) : new int[0];
        var parts = new Dictionary<int, (List<int> t, List<int> c)>(); void Share(int[] from, bool cap) { for (int i = 0; i < from.Length; i += 3) { int k = g[B[from[i]].boneIndex0]; if (!parts.TryGetValue(k, out var p)) parts[k] = p = (new(from.Length / 3), new()); var to = cap ? p.c : p.t; to.Add(from[i]); to.Add(from[i + 1]); to.Add(from[i + 2]); } } Share(tri, false); Share(caps, true);
        skin.enabled = false; foreach (var (t, c) in parts.Values) if (t.Count > 30) { var m = Gather(W.Length, t, c, i => W[i], i => { pp.Add(W[i]); pn.Add(WN[i]); pt.Add(T[i]); pu.Add(U[i]); pc.Add(plain ? Color.white : C[i]); }, out var mid); yield return (m, mid); }
    }

    public static Vector2 Ember(float rim, bool wet = false) => new(2 + rim + (wet ? 4 : 0), Time.time);
    [System.NonSerialized] public bool wet;
    public static Color Grain(float x, float y) => new(1, .30f + .24f * Mathf.Clamp01(x / .4f + .5f), .04f + .12f * Mathf.Clamp01(y / .4f + .5f), 1);
    static Color Singe(Color c, float k) { c.r *= k; return c; }

    static readonly int[] who = new int[8]; static readonly float[] share = new float[8]; static int many;
    static void Give(int bone, float w) { if (w <= 0) return; for (int i = 0; i < many; i++) if (who[i] == bone) { share[i] += w; return; } who[many] = bone; share[many++] = w; }
    static BoneWeight Settled()
    {
        for (int i = many; i < 4; i++) { who[i] = 0; share[i] = 0; }
        for (int i = 0; i < 4; i++) for (int k = i + 1; k < many; k++) if (share[k] > share[i]) { (share[i], share[k]) = (share[k], share[i]); (who[i], who[k]) = (who[k], who[i]); }
        float all = share[0] + share[1] + share[2] + share[3]; many = 0;
        return new BoneWeight { boneIndex0 = who[0], weight0 = share[0] / all, boneIndex1 = who[1], weight1 = share[1] / all, boneIndex2 = who[2], weight2 = share[2] / all, boneIndex3 = who[3], weight3 = share[3] / all };
    }
    static void Give(in BoneWeight b, float k) { Give(b.boneIndex0, b.weight0 * k); Give(b.boneIndex1, b.weight1 * k); Give(b.boneIndex2, b.weight2 * k); Give(b.boneIndex3, b.weight3 * k); }
    static BoneWeight Mix(in BoneWeight a, in BoneWeight b, float t) { many = 0; Give(a, 1 - t); Give(b, t); return Settled(); }

    class Sheet { public int anchor, cols, rows, first; public Vector3 up; }
    class Weave { public Mesh mesh; public Sheet[] sheets; public Vector3[] p; public Quaternion[] q; public float[] room; public int[] a, b; }
    static readonly Dictionary<Mesh, Weave> woven = new();
    static readonly (string a, string b, float r)[] Solid = { ("Hips", "Chest", .15f), ("Chest", "Neck", .15f), ("RightUpperLeg", "RightLowerLeg", .13f), ("LeftUpperLeg", "LeftLowerLeg", .13f), ("RightLowerLeg", "RightFoot", .12f), ("LeftLowerLeg", "LeftFoot", .12f) };
    static Vector3 Nearest(Vector3 p, Vector3 a, Vector3 b) { var d = b - a; float l = d.sqrMagnitude; return l < 1e-9f ? a : a + d * Mathf.Clamp01(Vector3.Dot(p - a, d) / l); }
    static Quaternion Frame(Vector3 down, Vector3 across, Quaternion old) { var n = Vector3.Cross(down.normalized, across.normalized); return n.sqrMagnitude < 1e-4f ? old : Quaternion.LookRotation(down, n); }
    static (Vector3 down, Vector3 across) Around(Vector3[] at, Sheet s, int i, int j) { int n = s.first + i * s.cols + j; return (at[i < s.rows - 1 ? n + s.cols : n] - at[n - s.cols], at[j < s.cols - 1 ? n + 1 : n] - at[j > 0 ? n - 1 : n]); }

    static Weave Spin(Mesh from, byte[] cloth, Transform[] bones, Matrix4x4 to)
    {
        var P = from.vertices; var B = from.boneWeights; var tri = from.triangles; var bind = new List<Matrix4x4>(from.bindposes); var sheets = new List<Sheet>(); var p = new List<Vector3>(); var q = new List<Quaternion>(); var room = new List<float>(); var back = to.inverse;
        int Bone(string n) => System.Array.FindIndex(bones, t => t.name == n || t.name.EndsWith(":" + n) || t.name.EndsWith("_" + n));
        bool wizard = from.name.StartsWith("Wizard"); var solid = Solid.Select(s => (a: Bone(s.a), b: Bone(s.b), s.r)).Where(s => s.a >= 0 && s.b >= 0).ToArray(); var ends = solid.Select(s => (a: to.MultiplyPoint3x4(bind[s.a].inverse.GetColumn(3)), b: to.MultiplyPoint3x4(bind[s.b].inverse.GetColumn(3)), s.r)).ToArray();
        var spot = new Dictionary<Vector3Int, int>(); var id = new int[P.Length]; for (int i = 0; i < P.Length; i++) if (cloth[i] > 0) { var k = Vector3Int.RoundToInt(P[i] * 20000); if (!spot.TryGetValue(k, out int g)) spot[k] = g = spot.Count; id[i] = g; }
        var up = Enumerable.Range(0, spot.Count).ToArray(); int Root(int i) { while (up[i] != i) i = up[i] = up[up[i]]; return i; }
        for (int i = 0; i < tri.Length; i += 3) if (cloth[tri[i]] > 0) { up[Root(id[tri[i]])] = Root(id[tri[i + 1]]); up[Root(id[tri[i + 1]])] = Root(id[tri[i + 2]]); }
        foreach (var part in Enumerable.Range(0, P.Length).Where(i => cloth[i] > 0).GroupBy(i => Root(id[i])).ToArray())
        {
            var pts = part.ToArray(); int bone = B[pts[0]].boneIndex0; var at = pts.Select(i => to.MultiplyPoint3x4(P[i])).ToArray(); float top = at.Max(a => a.y), high = top - at.Min(a => a.y); if (high < .1f || bones[bone].name is var on && (on.EndsWith("LowerLeg") || on.EndsWith("Foot") || on.EndsWith("Hand") || on.EndsWith("Head") || on.EndsWith("LowerArm") && !from.name.StartsWith("Wizard"))) continue;
            var mid = at.Aggregate(Vector3.zero, (a, b) => a + b) / at.Length; float xx = 0, zz = 0, xz = 0; foreach (var a in at) { var d = a - mid; xx += d.x * d.x; zz += d.z * d.z; xz += d.x * d.z; } float turn = .5f * Mathf.Atan2(2 * xz, xx - zz); var side = new Vector3(Mathf.Cos(turn), 0, Mathf.Sin(turn));
            var s = at.Select(a => Vector3.Dot(a - mid, side)).ToArray(); int R = Mathf.Clamp(Mathf.RoundToInt(high / .16f), 2, 5), cols = Mathf.Clamp(Mathf.RoundToInt((s.Max() - s.Min()) / .14f) + 1, 2, 5);
            var t = at.Select(a => Mathf.Clamp01(((top - a.y) / high - .07f) / .93f) * R).ToArray(); var lo = new float[R + 1]; var hi = new float[R + 1];
            for (int i = 0; i <= R; i++) { lo[i] = 1e9f; hi[i] = -1e9f; for (int k = 0; k < s.Length; k++) if (Mathf.Abs(t[k] - i) < .6f) { lo[i] = Mathf.Min(lo[i], s[k]); hi[i] = Mathf.Max(hi[i], s[k]); } if (hi[i] - lo[i] < .01f) { lo[i] = i > 0 ? lo[i - 1] : s.Min(); hi[i] = i > 0 ? hi[i - 1] : s.Max(); } }
            var u = new float[s.Length]; for (int k = 0; k < u.Length; k++) { int i = Mathf.Min((int)t[k], R - 1); u[k] = Mathf.InverseLerp(Mathf.Lerp(lo[i], lo[i + 1], t[k] - i), Mathf.Lerp(hi[i], hi[i + 1], t[k] - i), s[k]) * (cols - 1); }
            var sheet = new Sheet { anchor = bone, cols = cols, rows = R + 1, first = p.Count }; var local = bind[bone] * back; sheet.up = local.MultiplyVector(Vector3.up).normalized; sheets.Add(sheet);
            for (int i = 0; i <= R; i++) for (int j = 0; j < cols; j++)
                {
                    var sum = Vector3.zero; float all = 0; for (int k = 0; k < at.Length; k++) { float d = (u[k] - j) * (u[k] - j) + (t[k] - i) * (t[k] - i) + .02f, w = 1 / (d * d * d); sum += at[k] * w; all += w; } sum /= all;
                    p.Add(local.MultiplyPoint3x4(sum)); foreach (var c in ends) room.Add(wizard ? (sum - Nearest(sum, c.a, c.b)).magnitude < .45f ? (sum - Nearest(sum, c.a, c.b)).magnitude * 1.01f : c.r : Mathf.Min(c.r, (sum - Nearest(sum, c.a, c.b)).magnitude * .94f));
                }
            var grid = p.ToArray(); int bones0 = bind.Count - cols; for (int i = 0; i <= R; i++) for (int j = 0; j < cols; j++) { if (i == 0) { q.Add(Quaternion.identity); continue; } var (down, across) = Around(grid, sheet, i, j); var r = Frame(down, across, Quaternion.identity); q.Add(r); bind.Add(Matrix4x4.TRS(grid[sheet.first + i * cols + j], r, Vector3.one).inverse * bind[bone]); }
            for (int k = 0; k < pts.Length; k++)
            {
                int i = Mathf.Min((int)t[k], R - 1), j = Mathf.Min((int)u[k], cols - 2); float f = t[k] - i, g = u[k] - j; int To(int a, int b) => a == 0 ? bone : bones0 + a * cols + b;
                many = 0; Give(To(i, j), (1 - f) * (1 - g)); Give(To(i, j + 1), (1 - f) * g); Give(To(i + 1, j), f * (1 - g)); Give(To(i + 1, j + 1), f * g); B[pts[k]] = Settled();
            }
        }
        if (!wizard && sheets.Any(s => bones[s.anchor].name.EndsWith("Hips"))) for (int side = 0; side < 2; side++)
        {
            int leg = Bone(side == 0 ? "RightUpperLeg" : "LeftUpperLeg"), shin = Bone(side == 0 ? "RightLowerLeg" : "LeftLowerLeg"); if (leg < 0 || shin < 0) continue; Vector3 a = bind[leg].inverse.GetColumn(3), b = bind[shin].inverse.GetColumn(3), line = b - a;
            for (int i = 0; i < P.Length; i++) if (cloth[i] == 0 && B[i].boneIndex0 == leg) { float t = Vector3.Dot(P[i] - a, line) / line.sqrMagnitude; var on = a + line * t; P[i] = on + (P[i] - on) * Mathf.Lerp(.66f, 1, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.50f, .82f, t))); }
        }
        var m = Instantiate(from); m.name = from.name; m.vertices = P; m.bindposes = bind.ToArray(); m.boneWeights = B; return new Weave { mesh = m, sheets = sheets.ToArray(), p = p.ToArray(), q = q.ToArray(), room = room.ToArray(), a = solid.Select(s => s.a).ToArray(), b = solid.Select(s => s.b).ToArray() };
    }

    Weave weave; Transform[] strand, frame; Vector3[] x, v, old, goal, was, face, a0, a1, b0, b1; float[] drop, wide, reach; float wait, floor; bool hung; Vector3 stood; Enemy foe;

    void Hang()
    {
        hung = true; if (own || cloth == null || System.Array.IndexOf(cloth, (byte)1) < 0) return;
        var from = skin.sharedMesh; frame = skin.bones; if (!woven.TryGetValue(from, out var w) || !w.mesh) woven[from] = w = Spin(from, cloth, frame, transform.worldToLocalMatrix * skin.transform.localToWorldMatrix); if (w.sheets.Length == 0) return;
        int n = w.p.Length, c = w.a.Length; x = new Vector3[n]; v = new Vector3[n]; old = new Vector3[n]; goal = new Vector3[n]; was = new Vector3[n]; face = new Vector3[n]; drop = new float[n]; wide = new float[n]; reach = new float[n]; strand = new Transform[n]; a0 = new Vector3[c]; a1 = new Vector3[c]; b0 = new Vector3[c]; b1 = new Vector3[c];
        var bones = new List<Transform>(frame); foreach (var s in w.sheets)
        {
            var at = frame[s.anchor]; for (int i = 0; i < s.rows; i++) for (int j = 0; j < s.cols; j++)
                {
                    int k = s.first + i * s.cols + j; x[k] = at.TransformPoint(w.p[k]); if (j > 0) wide[k] = (x[k] - x[k - 1]).magnitude; if (i == 0) continue; drop[k] = (x[k] - x[k - s.cols]).magnitude; reach[k] = reach[k - s.cols] + drop[k];
                    var t = strand[k] = new GameObject("Strand").transform; t.SetParent(at, false); t.localPosition = w.p[k]; t.localRotation = w.q[k]; face[k] = t.up; bones.Add(t);
                }
        }
        skin.bones = bones.ToArray(); skin.sharedMesh = w.mesh; skin.quality = SkinQuality.Bone4; foe = GetComponent<Enemy>(); floor = transform.position.y; weave = w; Aim(); Still();
    }

    void Aim()
    {
        for (int c = 0; c < a1.Length; c++) { a1[c] = frame[weave.a[c]].position; b1[c] = frame[weave.b[c]].position; }
        foreach (var s in weave.sheets)
        {
            var at = frame[s.anchor]; var to = at.localToWorldMatrix; var level = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(at.rotation * s.up, Vector3.up), Mathf.Clamp01((Vector3.Dot(at.rotation * s.up, Vector3.up) - .3f) / .4f));
            for (int k = s.first, end = s.first + s.rows * s.cols; k < end; k++) { var g = to.MultiplyPoint3x4(weave.p[k]); int top = s.first + (k - s.first) % s.cols; goal[k] = k == top ? g : goal[top] + level * (g - goal[top]); }
        }
    }
    void Still() { System.Array.Copy(goal, x, x.Length); System.Array.Clear(v, 0, v.Length); Keep(); }
    void Keep() { System.Array.Copy(goal, was, was.Length); System.Array.Copy(a1, a0, a0.Length); System.Array.Copy(b1, b0, b0.Length); stood = transform.position; }

    static int live, turns; int turnOf; public static int Live => live; void OnEnable() { live++; turnOf = turns++; } void OnDisable() => live--;
    void LateUpdate()
    {
        if (!hung) Hang(); if (weave == null || !skin.enabled || foe && foe.frozen > 0) return;
        wait += Time.deltaTime; if (wait < .002f || Live > 3 && (Time.frameCount + turnOf) % (Live > 5 ? 3 : 2) != 0) return; float dt = Mathf.Min(wait, .05f); wait = 0; if (transform.up.y > .98f) floor = transform.position.y;
        Aim(); if ((transform.position - stood).sqrMagnitude > 1) Still(); else { int steps = Mathf.Clamp(Mathf.CeilToInt(dt * (Live > 2 ? 60 : 120)), 1, 5); for (int i = 1; i <= steps; i++) Swing(dt / steps, (float)i / steps); Keep(); }
        foreach (var s in weave.sheets) for (int i = 1; i < s.rows; i++) for (int j = 0; j < s.cols; j++) { int k = s.first + i * s.cols + j; var (down, across) = Around(x, s, i, j); var r = Frame(down, across, strand[k].rotation); face[k] = r * Vector3.up; strand[k].SetPositionAndRotation(x[k], r); }
    }

    const float G = 9.81f, Drag = .9f;
    static Vector3 Wind(Vector3 p) { float t = Time.time, a = (p.x * .93f - p.z * .36f) * .11f - t * .75f, g = Mathf.Sin(a) * .5f + Mathf.Sin(a * 2.3f + p.z * .07f) * .3f + Mathf.Sin(t * .23f) * .35f; return new Vector3(.93f, 0, -.36f) * (.3f + 1.1f * Mathf.Clamp01(.38f + g * .62f)); }

    void Swing(float h, float part)
    {
        var wind = Wind(transform.position); float size = transform.lossyScale.y, time = Time.time; int caps = a1.Length;
        foreach (var s in weave.sheets)
        {
            int c = s.cols, first = s.first, body = first + c, end = first + s.rows * c; float tip = Vector3.Dot(frame[s.anchor].rotation * s.up, Vector3.up), hold = Mathf.Clamp01((tip - .3f) / .4f), flat = Mathf.Clamp01(1 - tip * tip * (tip < 0 ? 5 : 1.5f)), pull = hold + (1 - hold) * 4 * flat, fall = (1 - hold) * (1 - .7f * flat);
            for (int k = first; k < body; k++) x[k] = Vector3.Lerp(was[k], goal[k], part);
            for (int k = body; k < end; k++)
            {
                var u = v[k]; float f = Vector3.Dot(wind * (1 + .4f * Mathf.Sin(time * 5.1f + k * 1.7f)) - u, face[k]); u += face[k] * (f * Mathf.Min(Drag * Mathf.Abs(f) * h, .5f));
                u += (Vector3.Lerp(was[k], goal[k], part) - x[k]) * (G / reach[k] * pull * h); u.y -= G * fall * h; u = Vector3.ClampMagnitude(u * (1 - 1.8f * h), 9); old[k] = x[k]; x[k] += u * h;
            }
            for (int pass = 0; pass < 3; pass++) for (int k = body; k < end; k++)
                {
                    var d = x[k] - x[k - c]; float len = Mathf.Max(d.magnitude, 1e-5f), off = (len - drop[k]) / len; if (off < 0) off *= .4f; if (k < body + c) x[k] -= d * off; else { x[k] -= d * (off * .65f); x[k - c] += d * (off * .35f); }
                    if ((k - first) % c == 0) continue; d = x[k] - x[k - 1]; len = Mathf.Max(d.magnitude, 1e-5f); d *= (len - wide[k]) / len * .4f; x[k] -= d; x[k - 1] += d;
                }
            for (int k = body; k < end; k++)
            {
                var top = x[first + (k - first) % c]; x[k] = top + Vector3.ClampMagnitude(x[k] - top, reach[k] * 1.01f);
                for (int i = 0; i < caps; i++) { var on = Nearest(x[k], Vector3.Lerp(a0[i], a1[i], part), Vector3.Lerp(b0[i], b1[i], part)); var d = x[k] - on; float r = Mathf.Min(weave.room[k * caps + i] * size, on.y - floor - .012f), l = d.sqrMagnitude; if (r > 0 && l < r * r && l > 1e-8f) x[k] = on + d * (r / Mathf.Sqrt(l)); }
                bool low = x[k].y < floor + .012f; if (low) x[k].y = floor + .012f; v[k] = (x[k] - old[k]) / h; if (low) { v[k].x *= .8f; v[k].z *= .8f; }
            }
        }
    }

    void Stir()
    {
        if (weave == null) return; var push = Vector3.ClampMagnitude((tips[^1] - tips[0]) * 4, 2.5f);
        for (int k = 0; k < x.Length; k++) if (strand[k]) { float d = 1; for (int i = 0; i < tips.Count; i++) d = Mathf.Min(d, (x[k] - Nearest(x[k], hilts[i], tips[i])).magnitude); if (d < .3f) v[k] += push * (1 - d / .3f); }
    }

    float Cross(Vector3 a, Vector3 b)
    {
        Vector3 d = b - a;
        for (int i = 1; i < tips.Count; i++) { float t = Tri(a, d, hilts[i - 1], tips[i - 1], tips[i]); if (t < 0) t = Tri(a, d, hilts[i - 1], tips[i], hilts[i]); if (t >= 0) return t; }
        return -1;
    }
    static float Tri(Vector3 o, Vector3 d, Vector3 a, Vector3 b, Vector3 c)
    {
        Vector3 e = b - a, f = c - a, p = Vector3.Cross(d, f); float k = Vector3.Dot(e, p); if (Mathf.Abs(k) < 1e-12f) return -1;
        Vector3 s = o - a; float u = Vector3.Dot(s, p) / k; if (u < 0 || u > 1) return -1;
        Vector3 q = Vector3.Cross(s, e); float w = Vector3.Dot(d, q) / k; if (w < 0 || u + w > 1) return -1;
        float t = Vector3.Dot(f, q) / k; return t is >= 0 and <= 1 ? t : -1;
    }
    void OnDestroy() { if (Application.isPlaying) { Destroy(own); Destroy(posed); } }
}
