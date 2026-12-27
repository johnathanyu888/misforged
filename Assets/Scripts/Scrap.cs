using System.Collections.Generic;
using UnityEngine;

public class Scrap : MonoBehaviour
{
    const int Most = 12; const float Lies = 20, Catch = 2.4f, Sinks = 1.6f;
    static readonly Queue<Scrap> all = new();
    Mesh mesh; Vector3[] flat, now, from, to; Vector3 vel, spin, face; float down = -1, seed, wide, clock, time; public float floor;

    public static Scrap Drop(List<Vector3> at, List<Vector3> n, List<Vector4> tan, List<Vector2> uv, List<Color> c, int[] tris, Material mat, Vector3 push)
    {
        Vector3 mid = Vector3.zero, face = Vector3.zero; foreach (var p in at) mid += p / at.Count; foreach (var q in n) face += q;
        for (int i = 0; i < at.Count; i++) at[i] -= mid;
        var g = new GameObject("Cloth scrap"); g.transform.position = mid; var s = g.AddComponent<Scrap>(); s.mesh = new Mesh { name = "Cloth scrap" }; s.mesh.SetVertices(at); s.mesh.SetNormals(n); s.mesh.SetTangents(tan); s.mesh.SetUVs(0, uv); s.mesh.SetColors(c); s.mesh.SetTriangles(tris, 0);
        g.AddComponent<MeshFilter>().sharedMesh = s.mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        s.face = face.sqrMagnitude > .01f ? face.normalized : Vector3.forward; s.vel = push; s.mesh.MarkDynamic(); s.flat = at.ToArray(); s.now = at.ToArray(); foreach (var p in at) s.wide = Mathf.Max(s.wide, p.magnitude); s.wide = Mathf.Max(s.wide, .04f); s.seed = mid.x * 7 + mid.y * 13; all.Enqueue(s);
        while (all.Count > Most) { var old = all.Dequeue(); if (old) Remove(old.gameObject); }
        return s;
    }
    static void Remove(GameObject g) { if (Application.isPlaying) Destroy(g); else DestroyImmediate(g); }
    void OnDestroy() { if (Application.isPlaying) Destroy(mesh); else DestroyImmediate(mesh); }
    void Update() { Step(Time.deltaTime); if (down > Lies) Remove(gameObject); }

    public void Step(float dt)
    {
        if (down >= 0) { Settle(dt); return; }
        for (float left = dt, h; left > 0; left -= h) { h = Mathf.Min(left, .01f); Fly(h); } Billow(dt);
    }
    void Fly(float h)
    {
        var n = transform.rotation * face; float speed = vel.magnitude, along = Vector3.Dot(vel, n); Vector3 slip = vel - n * along, air = n * (-along * speed * Catch);
        vel += (Physics.gravity + air - slip * (speed * .12f)) * h; spin += (Vector3.Cross(slip * (.66f / (wide * Mathf.Max(speed, .1f))), air) - spin * (.6f + spin.magnitude) + new Vector3(Mathf.Sin(seed), 0, Mathf.Cos(seed)) * 2) * h;
        transform.SetPositionAndRotation(transform.position + vel * h, Quaternion.AngleAxis(spin.magnitude * h * Mathf.Rad2Deg, spin) * transform.rotation);
    }
    void Billow(float dt)
    {
        clock += dt; var q = transform.rotation; float cup = Mathf.Clamp(Vector3.Dot(vel, q * face) * .5f, -1, 1) * -.28f, low = float.MaxValue;
        for (int i = 0; i < flat.Length; i++) { var p = flat[i]; float rim = p.sqrMagnitude / wide; now[i] = p + face * (rim * (cup + .07f * Mathf.Sin(clock * 11 + seed + (p.x + p.y + p.z) * 5 / wide))); low = Mathf.Min(low, (q * now[i]).y); }
        Show(); if (transform.position.y + low < floor + .01f) Land();
    }
    void Show() { mesh.vertices = now; mesh.RecalculateNormals(); mesh.RecalculateBounds(); }
    void Land()
    {
        down = 0; from = new Vector3[now.Length]; to = new Vector3[now.Length]; var q = transform.rotation; var up = q * face; var turn = Quaternion.FromToRotation(up, up.y < 0 ? Vector3.down : Vector3.up) * q; float h = transform.position.y - floor; int foot = 0;
        for (int i = 0; i < now.Length; i++) { from[i] = q * now[i]; if (from[i].y < from[foot].y) foot = i; } var slide = from[foot] - turn * flat[foot] + vel * .08f;
        for (int i = 0; i < now.Length; i++) { var p = turn * flat[i] + slide; to[i] = new Vector3(p.x, .008f - h + .035f * Mathf.PerlinNoise(p.x * 9 + seed, p.z * 9), p.z); from[i].y = Mathf.Max(from[i].y, .008f - h); time = Mathf.Max(time, Takes(i)); }
        transform.rotation = Quaternion.identity;
    }
    float Takes(int i) => Mathf.Max(from[i].y - to[i].y, 0) / Sinks + .12f;
    void Settle(float dt)
    {
        bool done = down >= time; down += dt; if (done) return;
        for (int i = 0; i < now.Length; i++) now[i] = Vector3.Lerp(from[i], to[i], Mathf.SmoothStep(0, 1, down / Takes(i))); Show(); if (down >= time) mesh.RecalculateTangents();
    }
}
