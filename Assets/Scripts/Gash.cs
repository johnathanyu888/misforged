using System.Collections.Generic;
using UnityEngine;

public class Gash : MonoBehaviour
{
    Mesh mesh; float age, open; bool wet; Color[] dye; Vector3[] lips, wide;
    void Update() { if (age < 4) { age += Time.deltaTime; Paint(); } }
    void OnDestroy() { if (Application.isPlaying) Destroy(mesh); else DestroyImmediate(mesh); }
    void Paint() { float h = Mathf.Exp(-age * 1.3f), white = Mathf.Exp(-age * 9); var c = new Color(.05f + 1.15f * h + 1.6f * white, .03f + .60f * h * h + 1.5f * white, .03f + .20f * h * h * h + 1.1f * white, 1); if (wet) c = new(.27f + .25f * white, .035f + .06f * white, .03f + .05f * white, 1); dye ??= new Color[mesh.vertexCount]; System.Array.Fill(dye, c); mesh.colors = dye; if (age > .3f && open >= 1) return; open = Mathf.Clamp01(.25f + age * 5); lips ??= mesh.vertices; wide ??= new Vector3[lips.Length]; for (int i = 0; i < wide.Length; i += 2) { var mid = (lips[i] + lips[i + 1]) / 2; wide[i] = Vector3.Lerp(mid, lips[i], open); wide[i + 1] = Vector3.Lerp(mid, lips[i + 1], open); } mesh.vertices = wide; }

    public static Gash Burn(IList<Vector3> p, IList<Vector3> normal, IList<int> tri, Vector3 on, Vector3 hilt, Vector3 blade, float len, Vector3 way, Vector3 a, Vector3 b, float near, Transform parent, Material hot, bool wet = false)
    {
        var n = Vector3.Cross(blade, way).normalized; var side = new float[p.Count]; for (int i = 0; i < side.Length; i++) side[i] = Vector3.Dot(p[i] - on, n); var v = new List<Vector3>(); var t = new List<int>(); var ends = new (Vector3 p, Vector3 n)[3];
        for (int i = 0; i < tri.Count; i += 3)
        {
            int k = 0; for (int e = 0; e < 3; e++) { int s = tri[i + e], q = tri[i + (e + 1) % 3]; float x = side[s], y = side[q]; if (x > 0 != y > 0) ends[k++] = (Vector3.Lerp(p[s], p[q], x / (x - y)), Vector3.Lerp(normal[s], normal[q], x / (x - y)).normalized); }
            if (k < 2) continue; var c = (ends[0].p + ends[1].p) / 2; float far = Vector3.Dot(c - hilt, blade); if (Vector3.Dot(c - on, way) > .12f || far < 0 || far > len || PlayerBody.Closest(c, c, a, b, out _) > near) continue;
            int w = v.Count; for (int e = 0; e < 2; e++) { var (at, m) = ends[e]; var wide = Vector3.ProjectOnPlane(n, m).normalized * (wet ? .010f : .006f); v.Add(parent.InverseTransformPoint(at + m * .003f - wide)); v.Add(parent.InverseTransformPoint(at + m * .003f + wide)); } t.AddRange(new[] { w, w + 1, w + 2, w + 2, w + 1, w + 3, w, w + 2, w + 1, w + 2, w + 3, w + 1 });
        }
        if (v.Count == 0) return null; var g = new GameObject("Gash"); g.transform.SetParent(parent, false); var made = new Mesh { name = "Gash" }; made.SetVertices(v); made.SetTriangles(t, 0); g.AddComponent<MeshFilter>().sharedMesh = made; g.AddComponent<MeshRenderer>().sharedMaterial = hot;
        var gash = g.AddComponent<Gash>(); gash.mesh = made; gash.wet = wet; gash.Paint(); return gash;
    }
}
