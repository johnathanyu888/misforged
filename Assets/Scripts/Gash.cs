using System.Collections.Generic;
using UnityEngine;

public class Gash : MonoBehaviour
{
    Mesh mesh; float age; bool wet;
    void Update() { if (!wet || age > Tuning.WoundDrips) return; age += Time.deltaTime; if (Random.value < Time.deltaTime * 14 * (1 - age / Tuning.WoundDrips)) Effects.Now?.Trickle(transform.TransformPoint(mesh.bounds.center + Vector3.Scale(Random.insideUnitSphere, mesh.bounds.extents) * .7f)); }
    void OnDestroy() { if (Application.isPlaying) Destroy(mesh); else DestroyImmediate(mesh); }

    class Strip { public readonly List<Vector3> P = new(), N = new(); public readonly List<Vector2> U = new(); public readonly List<int> T = new(); }
    static Gash Put(Strip s, Transform parent, Material hot, bool wet)
    {
        float lo = 1e9f, hi = -1e9f, seed = Random.value * 90, now = Time.time; foreach (var u in s.U) { lo = Mathf.Min(lo, u.x); hi = Mathf.Max(hi, u.x); } var g = new GameObject("Gash"); g.transform.SetParent(parent, false); var m = new Mesh { name = "Gash" }; var uv = new List<Vector4>(); var k = new List<Vector4>(); var c = new List<Color>(); var magic = Game.Now ? Game.Now.magic : null; var tint = magic && magic.OnBlade > 0 ? Color.Lerp(Elements.All[magic.OnBlade].core, Elements.All[magic.OnBlade].edge, .4f) : new Color(1, .42f, .09f); tint.a = 1;
        foreach (var u in s.U) { uv.Add(new(u.x, u.y, (u.x - lo) / Mathf.Max(.001f, hi - lo), seed)); k.Add(new(now, wet ? 1 : 0, 0, 0)); c.Add(tint); }
        m.SetVertices(s.P.ConvertAll(p => parent.InverseTransformPoint(p))); m.SetNormals(s.N.ConvertAll(n => parent.InverseTransformDirection(n))); m.SetUVs(0, uv); m.SetUVs(1, k); m.SetColors(c); m.SetTriangles(s.T, 0); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = Game.Now && Game.Now.woundMat ? Game.Now.woundMat : hot; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; var gash = g.AddComponent<Gash>(); gash.mesh = m; gash.wet = wet; return gash;
    }
    public static Gash Pierce(Vector3 on, Vector3 normal, Vector3 edge, Transform parent, Material hot, bool wet)
    {
        normal.Normalize(); var x = Vector3.ProjectOnPlane(edge, normal); x = x.sqrMagnitude > .01f ? x.normalized : Vector3.Cross(normal, Vector3.up).normalized; var y = Vector3.Cross(normal, x); if (y.y > 0) y = -y; var s = new Strip(); const int n = 7;
        for (int i = 0; i < n; i++) { float u = i / (n - 1f) * 2 - 1; for (int j = -1; j < 2; j += 2) { s.P.Add(on + normal * .006f + x * (u * .050f) + y * (j * .042f)); s.N.Add(normal); s.U.Add(new(u * .050f, j)); } if (i > 0) { int k = i * 2; s.T.AddRange(new[] { k - 2, k - 1, k, k, k - 1, k + 1 }); } } return Put(s, parent, hot, wet);
    }
    public static Gash Burn(IList<Vector3> p, IList<Vector3> normal, IList<int> tri, Vector3 on, Vector3 hilt, Vector3 blade, float len, Vector3 way, Vector3 a, Vector3 b, float near, Transform parent, Material hot, bool wet = false)
    {
        var n = Vector3.Cross(blade, way).normalized; if (n.y > 0) n = -n; var side = new float[p.Count]; for (int i = 0; i < side.Length; i++) side[i] = Vector3.Dot(p[i] - on, n); var s = new Strip(); var ends = new (Vector3 p, Vector3 n)[3]; float broad = wet ? .046f : .040f;
        for (int i = 0; i < tri.Count; i += 3)
        {
            int k = 0; for (int e = 0; e < 3; e++) { int f = tri[i + e], q = tri[i + (e + 1) % 3]; float x = side[f], y = side[q]; if (x > 0 != y > 0) ends[k++] = (Vector3.Lerp(p[f], p[q], x / (x - y)), Vector3.Lerp(normal[f], normal[q], x / (x - y)).normalized); }
            if (k < 2) continue; var c = (ends[0].p + ends[1].p) / 2; float far = Vector3.Dot(c - hilt, blade); if (Vector3.Dot(c - on, way) > .12f || far < 0 || far > len || PlayerBody.Closest(c, c, a, b, out _) > near) continue;
            int w = s.P.Count; for (int e = 0; e < 2; e++) { var (at, m) = ends[e]; var wide = Vector3.ProjectOnPlane(n, m).normalized * broad; for (int j = -1; j < 2; j++) { s.P.Add(at + m * (j == 0 ? .007f : .004f) + wide * j); s.N.Add(m); s.U.Add(new(Vector3.Dot(at - on, blade), j)); } } for (int j = 0; j < 2; j++) s.T.AddRange(new[] { w + j, w + j + 1, w + j + 3, w + j + 3, w + j + 1, w + j + 4 });
        }
        return s.P.Count == 0 ? null : Put(s, parent, hot, wet);
    }
}
