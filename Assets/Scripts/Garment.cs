using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// Hanging clothes that a blade really cuts, even when it misses the body. Call Sweep every frame the sword moves and EndSweep when the swing is over.
/// The cloth is split where the blade's path crosses it. Anything no longer attached falls off as a Scrap; a shallow swipe only leaves a slit.
public class Garment : MonoBehaviour
{
    public SkinnedMeshRenderer skin;
    [HideInInspector] public byte[] cloth;              // per vertex: 0 body, 1 hanging, 2 where it is sewn on. Filled in by EnemyBuilder.
    public float fray = .006f;
    public static int LastEdges;                        // how many edges the last swing crossed, for the test
    const int MaxExtra = 2500;                          // shortcut: stops cutting after this many added points per enemy; raise it if long fights need more

    readonly List<Vector3> hilts = new(), tips = new(); Mesh own, posed; int start; List<byte> tag;

    public void Sweep(Vector3 hilt, Vector3 tip) { hilts.Add(hilt); tips.Add(tip); }

    /// Cuts along the swing so far. Returns the pieces that came off.
    public List<Scrap> EndSweep()
    {
        var off = new List<Scrap>();
        if (hilts.Count > 1 && Near()) Cut(off);
        hilts.Clear(); tips.Clear(); return off;
    }

    bool Near() { var b = skin.bounds; b.Expand(.3f); for (int i = 0; i < tips.Count; i++) if (b.Contains(tips[i]) || b.Contains(hilts[i]) || b.IntersectRay(new Ray(hilts[i], tips[i] - hilts[i]), out float d) && d < (tips[i] - hilts[i]).magnitude) return true; return false; }

    struct Point { public Vector3 p, n, w, wn; public Vector4 t; public Vector2 uv; public Color c; public BoneWeight b; }

    void Cut(List<Scrap> off)
    {
        if (!own) { own = Instantiate(skin.sharedMesh); own.name = skin.sharedMesh.name + " (cut)"; own.MarkDynamic(); start = own.vertexCount; tag = new List<byte>(cloth); posed = new Mesh(); }
        if (own.vertexCount > start + MaxExtra) return;
        skin.BakeMesh(posed, true); var to = skin.transform.localToWorldMatrix;
        Vector3[] P = own.vertices, N = own.normals, W = posed.vertices, WN = posed.normals; var T = own.tangents; var U = own.uv; var C = own.colors; var B = own.boneWeights; int[] tri = own.triangles;
        var v = new List<Point>(P.Length + 256);
        for (int i = 0; i < P.Length; i++) v.Add(new Point { p = P[i], n = N[i], t = T[i], uv = U[i], c = C[i], b = B[i], w = to.MultiplyPoint3x4(W[i]), wn = to.MultiplyVector(WN[i]).normalized });

        // The model repeats points where its texture is split, so match them by position to know what is really joined.
        var spot = new Dictionary<Vector3Int, int>(); var id = new List<int>(new int[P.Length]); int ids = 0;
        for (int i = 0; i < P.Length; i++) if (tag[i] > 0) { var q = Vector3Int.RoundToInt(P[i] * 20000); if (!spot.TryGetValue(q, out int k)) spot[q] = k = ids++; id[i] = k; }

        var hits = new Dictionary<(int, int), float>(); var ends = new Dictionary<(int, int), int>(); var made = new Dictionary<(int, int), int>(); bool any = false;
        float Hit(int a, int b)                          // where the blade crosses the edge a-b, or -1
        {
            bool swap = id[a] > id[b]; var key = swap ? (id[b], id[a]) : (id[a], id[b]);
            if (!hits.TryGetValue(key, out float t)) { t = Cross(v[swap ? b : a].w, v[swap ? a : b].w); if (t >= 0) { float len = (v[a].w - v[b].w).magnitude; t = Mathf.Clamp(t + (Mathf.PerlinNoise(key.Item1 * .73f, key.Item2 * .37f) - .5f) * 2 * fray / Mathf.Max(len, .001f), .04f, .96f); any = true; } hits[key] = t; }
            return t < 0 ? -1 : swap ? 1 - t : t;
        }
        int New(int a, int b, float t)                   // the new point on edge a-b that stays with a
        {
            if (made.TryGetValue((a, b), out int i)) return i;
            Point x = v[a], y = v[b]; i = v.Count; made[(a, b)] = i;
            v.Add(new Point { p = Vector3.Lerp(x.p, y.p, t), n = Vector3.Lerp(x.n, y.n, t).normalized, w = Vector3.Lerp(x.w, y.w, t), wn = Vector3.Lerp(x.wn, y.wn, t).normalized, t = x.t, uv = Vector2.Lerp(x.uv, y.uv, t), c = Color.Lerp(x.c, y.c, t), b = t < .5f ? x.b : y.b });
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
            {   // turn it so the cut starts on a-b, and for two cuts so that a is the corner cut off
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
        own.triangles = new int[0]; own.vertices = P; own.normals = N; own.tangents = T; own.uv = U; own.colors = C; own.boneWeights = B; own.triangles = body.ToArray(); skin.sharedMesh = own;

        LastEdges = hits.Values.Count(t => t >= 0);
        var push = (tips[^1] - tips[0]).normalized * 1.1f;
        foreach (var piece in loose.Values)
        {
            var map = new Dictionary<int, int>(); var q = new List<Point>(); var t = new int[piece.Count];
            for (int i = 0; i < t.Length; i++) { if (!map.TryGetValue(piece[i], out int k)) { map[piece[i]] = k = q.Count; q.Add(v[piece[i]]); } t[i] = k; }
            off.Add(Scrap.Drop(q.ConvertAll(x => x.w), q.ConvertAll(x => x.wn), q.ConvertAll(x => x.t), q.ConvertAll(x => x.uv), q.ConvertAll(x => x.c), t, skin.sharedMaterial, push));
        }
    }

    // First place the segment a-b goes through the surface the blade swept, as a fraction of a-b.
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
