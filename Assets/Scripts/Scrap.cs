using System.Collections.Generic;
using UnityEngine;

/// A piece of cut cloth: it flutters down like a sheet, not a stone, then lies flat and creased on the floor.
public class Scrap : MonoBehaviour
{
    const int Most = 12; const float Lies = 20;         // oldest pieces go first, so a long fight stays cheap
    static readonly Queue<Scrap> all = new();
    Mesh mesh; Vector3[] from, to; Vector3 vel, spin, face; float down = -1, seed; public float floor;

    public static Scrap Drop(List<Vector3> at, List<Vector3> n, List<Vector4> tan, List<Vector2> uv, List<Color> c, int[] tris, Material mat, Vector3 push)
    {
        Vector3 mid = Vector3.zero, face = Vector3.zero; foreach (var p in at) mid += p / at.Count; foreach (var q in n) face += q;
        for (int i = 0; i < at.Count; i++) at[i] -= mid;
        var g = new GameObject("Cloth scrap"); g.transform.position = mid; var s = g.AddComponent<Scrap>(); s.mesh = new Mesh { name = "Cloth scrap" }; s.mesh.SetVertices(at); s.mesh.SetNormals(n); s.mesh.SetTangents(tan); s.mesh.SetUVs(0, uv); s.mesh.SetColors(c); s.mesh.SetTriangles(tris, 0);
        g.AddComponent<MeshFilter>().sharedMesh = s.mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        s.face = face.sqrMagnitude > .01f ? face.normalized : Vector3.forward; s.vel = push; s.seed = mid.x * 7 + mid.y * 13; all.Enqueue(s);
        while (all.Count > Most) { var old = all.Dequeue(); if (old) Remove(old.gameObject); }
        return s;
    }
    static void Remove(GameObject g) { if (Application.isPlaying) Destroy(g); else DestroyImmediate(g); }
    void OnDestroy() { if (Application.isPlaying) Destroy(mesh); else DestroyImmediate(mesh); }
    void Update() { Step(Time.deltaTime); if (down > Lies) Remove(gameObject); }

    public void Step(float dt)
    {
        if (down >= 0) { Settle(dt); return; }
        Vector3 n = transform.rotation * face; float along = Vector3.Dot(vel, n);
        vel += (Physics.gravity - n * along * 8 - vel * 1.4f) * dt;                                     // air pushes hard on the flat side, so it slides and swoops
        spin += (Vector3.Cross(n, vel) * -5 * Mathf.Sign(along) + new Vector3(Mathf.Sin(seed), 0, Mathf.Cos(seed)) * 3 - spin * 2.2f) * dt;
        transform.position += vel * dt; transform.rotation = Quaternion.AngleAxis(spin.magnitude * dt * Mathf.Rad2Deg, spin) * transform.rotation;
        if (transform.position.y < floor + .06f || Lowest() < floor) Land();
    }
    float Lowest() { float y = 1e9f; var b = mesh.bounds; for (int i = 0; i < 8; i++) y = Mathf.Min(y, transform.TransformPoint(b.center + Vector3.Scale(b.extents, new((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))).y); return y + .25f * b.extents.magnitude; }
    void Land()
    {
        down = 0; from = mesh.vertices; to = new Vector3[from.Length]; var turn = Quaternion.FromToRotation(transform.rotation * face, Vector3.up) * transform.rotation; float h = transform.position.y - floor;
        for (int i = 0; i < to.Length; i++) { from[i] = transform.rotation * from[i]; var q = turn * mesh.vertices[i]; to[i] = new Vector3(q.x, .008f - h + .045f * Mathf.PerlinNoise(q.x * 9 + seed, q.z * 9), q.z) ; from[i].y = Mathf.Max(from[i].y, .008f - h); }
        transform.rotation = Quaternion.identity;
    }
    void Settle(float dt)
    {
        const float time = .45f; bool done = down >= time; down += dt; if (done) return;
        float t = Mathf.SmoothStep(0, 1, down / time); var v = new Vector3[from.Length]; for (int i = 0; i < v.Length; i++) v[i] = Vector3.Lerp(from[i], to[i], t); mesh.vertices = v; mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
    }
}
