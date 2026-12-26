using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// A solid thing whose limbs a blade can cut off. The mesh really splits where the blade went through, and the cut glows like hot metal.
/// Limbs are lines from the body (a) to the end (b). Only connected pieces of the model that reach a limb's end can be cut, so an arm cut never slices the chest.
public class Cuttable : MonoBehaviour
{
    [System.Serializable] public class Limb { public string name; public Vector3 a, b; public float r; [HideInInspector] public Vector3 end; [HideInInspector] public bool gone; }
    public enum Hit { None, Bash, Cut }

    public Limb[] limbs; public Material hot;
    [Tooltip("Seconds after the last cut until it is whole again. 0 never heals.")] public float heals = 8;
    public static readonly List<Cuttable> All = new();
    public const float MinSpeed = 2.5f, MaxAngle = 60;  // meters a second at the point of contact, and degrees off the edge

    struct Point { public Vector3 p, n; public Vector4 t; public Vector2 uv; public Color c; public int isle; }
    List<Point> pts; List<int> skin, cap; Bounds[] isles; Mesh whole, own; Material[] mats; float cutAt; Vector2 tilt, sway; Quaternion rest;
    static readonly Queue<GameObject> loose = new(); const int Most = 12;

    void OnEnable() { All.Add(this); if (whole == null) Setup(); }
    void OnDisable() => All.Remove(this);
    void OnDestroy() => Kill(own);
    static void Kill(Object o) { if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }

    public void Setup()
    {
        whole = GetComponent<MeshFilter>().sharedMesh; rest = transform.localRotation; mats = new[] { GetComponent<MeshRenderer>().sharedMaterial, hot }; GetComponent<MeshRenderer>().sharedMaterials = mats; Restore();
    }

    void Restore()
    {
        Vector3[] P = whole.vertices, N = whole.normals; var T = whole.tangents; var U = whole.uv; var C = whole.colors; skin = new List<int>(whole.triangles); cap = new List<int>();
        // the model repeats points where its texture is split, so match them by position to find what is really joined
        var spot = new Dictionary<Vector3Int, int>(); var id = P.Select(q => { var k = Vector3Int.RoundToInt(q * 20000); if (!spot.TryGetValue(k, out int i)) spot[k] = i = spot.Count; return i; }).ToArray();
        var up = Enumerable.Range(0, spot.Count).ToArray(); int Root(int i) { while (up[i] != i) i = up[i] = up[up[i]]; return i; }
        for (int i = 0; i < skin.Count; i += 3) { up[Root(id[skin[i]])] = Root(id[skin[i + 1]]); up[Root(id[skin[i + 1]])] = Root(id[skin[i + 2]]); }
        var number = new Dictionary<int, int>(); var box = new List<Bounds>(); pts = new List<Point>(P.Length);
        for (int i = 0; i < P.Length; i++)
        {
            int r = Root(id[i]); if (!number.TryGetValue(r, out int k)) { number[r] = k = box.Count; box.Add(new Bounds(P[i], Vector3.zero)); }
            var b = box[k]; b.Encapsulate(P[i]); box[k] = b; pts.Add(new Point { p = P[i], n = N[i], t = T[i], uv = U[i], c = C.Length > 0 ? C[i] : Color.white, isle = k });
        }
        isles = box.ToArray(); foreach (var l in limbs) { l.end = l.b; l.gone = false; }
        Show();
    }

    void Show() { Kill(own); own = Build(pts, skin, cap, Vector3.zero); GetComponent<MeshFilter>().sharedMesh = own; }

    static Mesh Build(List<Point> from, List<int> skin, List<int> cap, Vector3 mid)
    {
        var map = new Dictionary<int, int>(); var q = new List<Point>(); List<int> Pack(List<int> t) => t.ConvertAll(i => { if (!map.TryGetValue(i, out int k)) { map[i] = k = q.Count; q.Add(from[i]); } return k; });
        List<int> s = Pack(skin), c = Pack(cap); var m = new Mesh { name = "Cut piece", subMeshCount = 2 }; m.SetVertices(q.ConvertAll(x => x.p - mid)); m.SetNormals(q.ConvertAll(x => x.n)); m.SetTangents(q.ConvertAll(x => x.t)); m.SetUVs(0, q.ConvertAll(x => x.uv)); m.SetColors(q.ConvertAll(x => x.c)); m.SetTriangles(s, 0); m.SetTriangles(c, 1); return m;
    }

    /// The blade moved from (hilt0, tip0) to (hilt1, tip1) in dt seconds; edge points out of its sharp side. The path between is checked, so fast swings can't skip through.
    public Hit Strike(Vector3 hilt0, Vector3 tip0, Vector3 hilt1, Vector3 tip1, Vector3 edge, float dt)
    {
        int steps = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max((tip1 - tip0).magnitude, (hilt1 - hilt0).magnitude) / .03f), 1, 200); float len = (tip1 - hilt1).magnitude;
        for (int s = 1; s <= steps; s++)
        {
            float k = (float)s / steps; Vector3 h = Vector3.Lerp(hilt0, hilt1, k), e = h + (Vector3.Lerp(tip0, tip1, k) - h).normalized * len;
            foreach (var l in limbs)
            {
                if (l.gone) continue; Vector3 a = transform.TransformPoint(l.a), b = transform.TransformPoint(l.end);
                if (PlayerBody.Closest(h, e, a, b, out var on) > l.r * .5f) continue;                       // it has to bite, not graze
                float f = Mathf.Clamp01((on - h).magnitude / len); var blade = (e - h).normalized; var v = Vector3.ProjectOnPlane(Vector3.Lerp(hilt1, tip1, f) - Vector3.Lerp(hilt0, tip0, f), blade) / dt; float speed = v.magnitude;
                var push = transform.InverseTransformDirection(v); sway += new Vector2(push.z, -push.x) * 12;
                float off = Vector3.Angle(v, edge); if (speed < MinSpeed || Mathf.Min(off, 180 - off) > MaxAngle) return Hit.Bash;
                Cut(l, on, Vector3.Cross(blade, v), v); return Hit.Cut;
            }
        }
        return Hit.None;
    }

    void Cut(Limb l, Vector3 at, Vector3 normal, Vector3 v)
    {
        Vector3 axis = l.end - l.a; float full = axis.magnitude; axis /= full; float d = Mathf.Clamp(Vector3.Dot(transform.InverseTransformPoint(at) - l.a, axis), .02f, full - .02f); var mid = l.a + axis * d;
        // a cut along the arm would never come out, so it is turned to at most 45 degrees
        var n = transform.InverseTransformDirection(normal).normalized; if (Vector3.Dot(n, axis) < 0) n = -n; float lean = Vector3.Angle(axis, n); if (lean > 45) n = Vector3.Slerp(axis, n, 45 / lean).normalized;
        float Side(Vector3 p) => Vector3.Dot(p - mid, n);

        // what each connected piece does: 0 stays, 1 is split by the cut, 2 falls whole (a shield strapped to the arm)
        var does = new int[isles.Length];
        for (int i = 0; i < does.Length; i++)
        {
            var near = isles[i]; near.Expand(.3f); if (!near.Contains(l.b)) continue;
            var tight = isles[i]; tight.Expand(.01f); bool on = false; for (int k = 0; k <= 20; k++) on |= tight.Contains(Vector3.Lerp(l.a, l.b, k / 20f)); does[i] = on ? 1 : Side(isles[i].center) > 0 ? 2 : 0;
        }

        List<int> stay = new(), fall = new(), stayCap = new(), fallCap = new(); var rim = new Dictionary<int, List<(Vector3, Vector3)>>(); var made = new Dictionary<(int, int), int>();
        int On(int a, int b) { var key = a < b ? (a, b) : (b, a); if (made.TryGetValue(key, out int i)) return i; Point x = pts[key.Item1], y = pts[key.Item2]; float s = Side(x.p), t = s / (s - Side(y.p)); i = pts.Count; made[key] = i; pts.Add(new Point { p = Vector3.Lerp(x.p, y.p, t), n = Vector3.Lerp(x.n, y.n, t).normalized, t = x.t, uv = Vector2.Lerp(x.uv, y.uv, t), c = Color.Lerp(x.c, y.c, t), isle = x.isle }); return i; }
        void Sort(List<int> tri, List<int> keep, List<int> off, bool edge)
        {
            for (int i = 0; i < tri.Count; i += 3)
            {
                int a = tri[i], b = tri[i + 1], c = tri[i + 2], what = does[pts[a].isle]; if (what != 1) { (what == 0 ? keep : off).AddRange(new[] { a, b, c }); continue; }
                bool A = Side(pts[a].p) > 0, B = Side(pts[b].p) > 0, C = Side(pts[c].p) > 0; if (A == B && B == C) { (A ? off : keep).AddRange(new[] { a, b, c }); continue; }
                while (!(A != B && A != C)) { (a, b, c) = (b, c, a); (A, B, C) = (B, C, A); }                  // turn it so a is alone on its side
                int p = On(a, b), q = On(a, c); (A ? off : keep).AddRange(new[] { a, p, q }); (A ? keep : off).AddRange(new[] { p, b, c, p, c, q });
                if (edge) { int k = pts[a].isle; if (!rim.TryGetValue(k, out var list)) rim[k] = list = new(); list.Add((pts[p].p, pts[q].p)); }
            }
        }
        Sort(skin, stay, fall, true); Sort(cap, stayCap, fallCap, false);

        // close both ends with a glowing face. shortcut: a fan from the middle, right for round limbs; needs real filling for hollow or C-shaped ones
        var glow = new Color(1, .42f, .10f, 1);
        foreach (var (isle, list) in rim)
        {
            var c = Vector3.zero; foreach (var (p, q) in list) c += (p + q) / (2 * list.Count);
            foreach (var (p, q) in list)
            {
                int i = pts.Count; bool turn = Vector3.Dot(Vector3.Cross(p - c, q - c), n) > 0; foreach (var x in new[] { c, turn ? p : q, turn ? q : p }) pts.Add(new Point { p = x, n = n, t = new(1, 0, 0, 1), c = glow, isle = isle });
                stayCap.AddRange(new[] { i, i + 1, i + 2 }); fallCap.AddRange(new[] { i, i + 2, i + 1 });
            }
        }
        skin = stay; cap = stayCap; Show(); l.end = mid; l.gone = d < .08f; cutAt = Time.time; if (fall.Count > 0) Drop(fall, fallCap, v, transform.TransformDirection(n));
    }

    void Drop(List<int> tri, List<int> tops, Vector3 v, Vector3 away)
    {
        var box = new Bounds(pts[tri[0]].p, Vector3.zero); foreach (int i in tri) box.Encapsulate(pts[i].p);
        var g = new GameObject("Cut piece"); g.transform.SetPositionAndRotation(transform.TransformPoint(box.center), transform.rotation); g.transform.localScale = transform.lossyScale;
        g.AddComponent<MeshFilter>().sharedMesh = Build(pts, tri, tops, box.center); var r = g.AddComponent<MeshRenderer>(); r.sharedMaterials = mats; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        g.AddComponent<BoxCollider>().size = box.size; var b = g.AddComponent<Rigidbody>(); b.interpolation = RigidbodyInterpolation.Interpolate; b.linearVelocity = Vector3.ClampMagnitude(v * .22f, 3) + away * .8f + Vector3.up * .6f; b.angularVelocity = Vector3.Cross(away, v).normalized * 5;
        loose.Enqueue(g); while (loose.Count > Most) Discard(loose.Dequeue());
    }
    static void Discard(GameObject g) { if (!g) return; Kill(g.GetComponent<MeshFilter>().sharedMesh); Kill(g); }

    void Update()
    {
        // rocks on its foot when hit
        sway += (-tilt * 160 - sway * 7) * Time.deltaTime; tilt = Vector2.ClampMagnitude(tilt + sway * Time.deltaTime, 14); transform.localRotation = rest * Quaternion.Euler(tilt.x, 0, tilt.y);
        if (heals > 0 && cutAt > 0 && Time.time > cutAt + heals) { cutAt = 0; Restore(); }
    }
}
