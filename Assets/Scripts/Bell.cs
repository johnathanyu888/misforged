using System.Collections.Generic;
using UnityEngine;

public struct Sway
{
    public Vector3 lean, turn;
    public bool Still => lean.sqrMagnitude < 1e-6f && turn.sqrMagnitude < 1e-6f;
    public Quaternion Turned => Quaternion.AngleAxis(lean.magnitude * Mathf.Rad2Deg, lean);
    public void Step(Vector3 pull, float drag, float most, float dt)
    {
        for (float h; dt > 0; dt -= h) { h = Mathf.Min(dt, .005f); turn += (-Vector3.Scale(lean, pull) - turn * drag) * h; lean += turn * h; if (lean.sqrMagnitude > most * most) { lean = lean.normalized * most; turn *= -.2f; } }
    }
}

public class Bell : Hittable
{
    public System.Action<float> Rung; const float Heavy = 21.4f, Long = .53f, Gap = .05f; static readonly Vector3 Hung = new(0, 1.62f, 0), Pin = new(0, 1.4f, 0), Pull = new(15, 0, 15), Quick = new(18.5f, 0, 18.5f);
    Sway swing, knock; Transform shell, clapper; float last = -9, tolled = -9;

    void Start()
    {
        var mesh = GetComponent<MeshFilter>().sharedMesh; var v = mesh.vertices; var t = mesh.triangles; List<int> frame = new(), cast = new(), tongue = new();
        float Off(int i) => new Vector2(v[i].x, v[i].z).magnitude; bool Cast(int i) => v[i].y > .8f && v[i].y < 1.64f && Off(i) < (v[i].y > 1.5f ? .15f : .4f); bool Tongue(int i) => v[i].y > .8f && v[i].y < 1.42f && Off(i) < .07f;
        for (int i = 0; i < t.Length; i += 3) { int a = t[i], b = t[i + 1], c = t[i + 2]; var to = Tongue(a) && Tongue(b) && Tongue(c) ? tongue : Cast(a) && Cast(b) && Cast(c) ? cast : frame; to.Add(a); to.Add(b); to.Add(c); }
        shell = Split(mesh, cast, "Bell cast"); clapper = Split(mesh, tongue, "Bell clapper"); GetComponent<MeshFilter>().sharedMesh = Only(mesh, frame);
    }
    static Mesh Only(Mesh mesh, List<int> tri) { var m = Instantiate(mesh); m.subMeshCount = 1; m.SetTriangles(tri, 0); return m; }
    Transform Split(Mesh mesh, List<int> tri, string name)
    {
        var g = new GameObject(name); g.transform.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = Only(mesh, tri); MeshRenderer r = g.AddComponent<MeshRenderer>(), like = GetComponent<MeshRenderer>();
        r.sharedMaterial = like.sharedMaterial; r.shadowCastingMode = like.shadowCastingMode; r.receiveShadows = like.receiveShadows; r.lightProbeUsage = like.lightProbeUsage; r.reflectionProbeUsage = like.reflectionProbeUsage; return g.transform;
    }

    public override Hit Strike(Vector3 hilt0, Vector3 tip0, Vector3 hilt1, Vector3 tip1, Vector3 edge, float dt, Sword by = null)
    {
        var at = transform.TransformPoint(new Vector3(0, 1.25f, 0)); float len = (tip1 - hilt1).magnitude; if (Time.time < last + 1 || (at - hilt1).magnitude > len + .8f) return Hit.None; int n = Steps(hilt0, tip0, hilt1, tip1);
        for (int s = 1; s <= n; s++)
        {
            var (h, e) = At(hilt0, tip0, hilt1, tip1, (float)s / n); if (PlayerBody.Closest(h, e, at - Vector3.up * .1f, at + Vector3.up * .15f, out var on) > .27f) continue; var v = Moving(hilt0, tip0, hilt1, tip1, Mathf.Clamp01((on - h).magnitude / len), (e - h) / len, dt); if (v.magnitude < 1.5f) return Hit.None;
            last = Time.time; Where = on; Way = v; Ring(v.magnitude * (by ? by.Heft : 1), Vector3.Cross(transform.InverseTransformPoint(on) - Hung, transform.InverseTransformDirection(v) * (1.3f * (by ? by.Body.mass : 1.24f)))); return Hit.Clang;
        }
        return Hit.None;
    }
    public void Ring(float force) => Ring(force, Vector3.right * (force * .8f));
    void Ring(float force, Vector3 twist) { twist.y = 0; swing.turn += twist * (Tuning.BellGain / Heavy); tolled = Time.time; Rung?.Invoke(Mathf.Clamp01(force / 12)); }
    void Toll(float speed) { if (speed < .04f || Time.time < tolled + .25f) return; tolled = Time.time; Sounds.Now?.Play("bell", shell.TransformPoint(Pin), Mathf.Clamp(speed * 1.3f, .06f, .5f)); }

    void Update()
    {
        if (swing.Still && knock.Still) return;
        for (float left = Time.deltaTime, h; left > 0; left -= h)
        {
            h = Mathf.Min(left, .005f); swing.Step(Pull, .22f, Tuning.BellMost, h); knock.Step(Quick, .15f, .8f, h); var off = knock.lean - swing.lean; float far = off.magnitude; if (far <= Gap) continue;
            off /= far; float hit = Vector3.Dot(knock.turn - swing.turn, off); knock.lean = swing.lean + off * Gap; if (hit > 0) { knock.turn -= off * (hit * 1.5f); Toll(hit * Long); }
        }
        var q = swing.Turned; shell.localRotation = q; shell.localPosition = Hung - q * Hung; var k = knock.Turned; clapper.localRotation = k; clapper.localPosition = Hung + q * (Pin - Hung) - k * Pin;
    }
}
