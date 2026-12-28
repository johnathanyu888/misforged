using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class Cuttable : Hittable
{
    [System.Serializable] public class Limb { public string name; public Vector3 a, b; public float r; [Tooltip("Stops the blade instead of being cut.")] public bool tough; [HideInInspector] public Vector3 end; [HideInInspector] public bool gone; [HideInInspector] public float wide; }
    public Limb[] limbs; public Material hot;
    [Tooltip("Seconds after the last cut until it is whole again. 0 never heals.")] public float heals = 8;

    struct Point { public Vector3 p, n; public Vector4 t; public Vector2 uv; public Color c; public int isle; }
    List<Point> pts; List<int> skin, cap; Bounds[] isles; Mesh whole, own; Material[] mats; float cutAt, scored, pushed, pushedAt = -9; Sway sway; Quaternion rest;
    readonly List<Gash> gashes = new(); static readonly Queue<GameObject> loose = new(); public static Queue<GameObject> Pieces => loose; const int Most = 24;
    const int Around = 10; public const float Straw = 200, Plate = 400, Flesh = 1010, Bone = 1400; static readonly Vector3 Stiff = new(64, 484, 64); static readonly Dictionary<float, PhysicsMaterial> feels = new();

    protected override void OnEnable() { base.OnEnable(); if (whole == null) Setup(); }
    void OnDestroy() => Kill(own);
    static void Kill(Object o) { if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }

    public void Setup()
    {
        whole = GetComponent<MeshFilter>().sharedMesh; rest = transform.localRotation; mats = new[] { GetComponent<MeshRenderer>().sharedMaterial, hot }; GetComponent<MeshRenderer>().sharedMaterials = mats; Restore();
    }

    void Restore()
    {
        Vector3[] P = whole.vertices, N = whole.normals; var T = whole.tangents; var U = whole.uv; var C = whole.colors; skin = new List<int>(whole.triangles); cap = new List<int>();
        var spot = new Dictionary<Vector3Int, int>(); var id = P.Select(q => { var k = Vector3Int.RoundToInt(q * 20000); if (!spot.TryGetValue(k, out int i)) spot[k] = i = spot.Count; return i; }).ToArray();
        var up = Enumerable.Range(0, spot.Count).ToArray(); int Root(int i) { while (up[i] != i) i = up[i] = up[up[i]]; return i; }
        for (int i = 0; i < skin.Count; i += 3) { up[Root(id[skin[i]])] = Root(id[skin[i + 1]]); up[Root(id[skin[i + 1]])] = Root(id[skin[i + 2]]); }
        var number = new Dictionary<int, int>(); var box = new List<Bounds>(); pts = new List<Point>(P.Length);
        for (int i = 0; i < P.Length; i++)
        {
            int r = Root(id[i]); if (!number.TryGetValue(r, out int k)) { number[r] = k = box.Count; box.Add(new Bounds(P[i], Vector3.zero)); }
            var b = box[k]; b.Encapsulate(P[i]); box[k] = b; pts.Add(new Point { p = P[i], n = N[i], t = T[i], uv = U[i], c = C.Length > 0 ? C[i] : Color.white, isle = k });
        }
        isles = box.ToArray(); foreach (var l in limbs) { l.end = l.b; l.gone = false; if (l.wide <= 0) l.wide = Wide(l, P); } foreach (var g in gashes) Discard(g.gameObject); gashes.Clear();
        Show();
    }

    static float Wide(Limb l, Vector3[] p)
    {
        var axis = l.b - l.a; float len = axis.magnitude; axis /= len; var far = new List<float>(); foreach (var q in p) { var o = q - l.a; float d = Vector3.Dot(o, axis), r = (o - axis * d).magnitude; if (d > len * .1f && d < len * .9f && r < l.r * 1.5f) far.Add(r); } if (far.Count < 12) return l.r * .5f; far.Sort(); return Mathf.Clamp(far[far.Count * 3 / 5], l.r * .4f, l.r);
    }

    void Show() { Kill(own); own = Build(pts, skin, cap, Vector3.zero); GetComponent<MeshFilter>().sharedMesh = own; }

    static Mesh Build(List<Point> from, List<int> skin, List<int> cap, Vector3 mid)
    {
        var map = new Dictionary<int, int>(); var q = new List<Point>(); List<int> Pack(List<int> t) => t.ConvertAll(i => { if (!map.TryGetValue(i, out int k)) { map[i] = k = q.Count; q.Add(from[i]); } return k; });
        List<int> s = Pack(skin), c = Pack(cap); var m = new Mesh { name = "Cut piece", subMeshCount = 2 }; m.SetVertices(q.ConvertAll(x => x.p - mid)); m.SetNormals(q.ConvertAll(x => x.n)); m.SetTangents(q.ConvertAll(x => x.t)); m.SetUVs(0, q.ConvertAll(x => x.uv)); m.SetColors(q.ConvertAll(x => x.c)); m.SetTriangles(s, 0); m.SetTriangles(c, 1); return m;
    }

    public override Hit Strike(Vector3 hilt0, Vector3 tip0, Vector3 hilt1, Vector3 tip1, Vector3 edge, float dt, Sword by = null)
    {
        int steps = Steps(hilt0, tip0, hilt1, tip1); float len = (tip1 - hilt1).magnitude, thick = by ? by.Half : .004f;
        for (int s = 1; s <= steps; s++)
        {
            var (h, e) = At(hilt0, tip0, hilt1, tip1, (float)s / steps);
            foreach (var l in limbs)
            {
                if (l.gone) continue; Vector3 a = transform.TransformPoint(l.a), b = transform.TransformPoint(l.end);
                float near = PlayerBody.Closest(h, e, a, b, out var on); if (near > l.wide + thick) continue;
                float f = Mathf.Clamp01((on - h).magnitude / len); var blade = (e - h).normalized; var v = Moving(hilt0, tip0, hilt1, tip1, f, blade, dt); Where = on; Way = v; Girth = l.r; Hard = Tuning.Wood; Facet = Vector3.ProjectOnPlane(on - a, b - a);
                bool cuts = Cuts(v, edge, f, by); if (Time.time < stabbed + .4f) return Hit.Stab; if (Stabs(tip0, tip1, blade, v, f, dt, by, out float drive) && by.Sharp(1)) { stabbed = Time.time; Way = blade * drive; Rock(on, Way * by.Body.mass); Gash.Pierce(on, Facet, edge, transform, hot, false); return Hit.Stab; } Rock(on, v * ((by ? by.Body.mass : 1.24f) * (cuts && !l.tough ? .2f : 1.3f)));
                if (!cuts) return Hit.Bash;
                if (l.tough) { Score(on, h, blade, len, v.normalized, a, b, Mathf.Max(l.r * .6f, l.wide + .03f)); return Hit.Gash; }
                Cut(l, on, Vector3.Cross(blade, v), v, by); return Hit.Cut;
            }
        }
        return Hit.None;
    }

    float stabbed = -9;
    void Rock(Vector3 on, Vector3 blow)
    {
        float had = Time.time < pushedAt + .3f ? pushed : 0, much = blow.magnitude; if (much <= had) return; pushed = much; pushedAt = Time.time;
        var twist = Vector3.Cross(transform.InverseTransformPoint(on), transform.InverseTransformDirection(blow) * (1 - had / much)); sway.turn += new Vector3(twist.x / 18, twist.y / 1.5f, twist.z / 18);
    }

    void Score(Vector3 on, Vector3 hilt, Vector3 blade, float len, Vector3 way, Vector3 a, Vector3 b, float near)
    {
        if (Time.time < scored + .3f && gashes.Count > 0) return; scored = Time.time;
        var g = Gash.Burn(pts.ConvertAll(q => transform.TransformPoint(q.p)), pts.ConvertAll(q => transform.TransformDirection(q.n)), skin, on, hilt, blade, len, way, a, b, near, transform, hot); if (!g) return;
        gashes.Add(g); cutAt = Time.time; if (gashes.Count > Most) { Discard(gashes[0].gameObject); gashes.RemoveAt(0); }
    }

    void Cut(Limb l, Vector3 at, Vector3 normal, Vector3 v, Sword by)
    {
        Vector3 axis = l.end - l.a; float full = axis.magnitude; axis /= full; float d = Mathf.Clamp(Vector3.Dot(transform.InverseTransformPoint(at) - l.a, axis), .02f, full - .02f); var mid = l.a + axis * d;
        var n = transform.InverseTransformDirection(normal).normalized; if (Vector3.Dot(n, axis) < 0) n = -n; float lean = Vector3.Angle(axis, n); if (lean > 45) n = Vector3.Slerp(axis, n, 45 / lean).normalized;
        float Side(Vector3 p) => Vector3.Dot(p - mid, n);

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
                while (!(A != B && A != C)) { (a, b, c) = (b, c, a); (A, B, C) = (B, C, A); }
                int p = On(a, b), q = On(a, c); (A ? off : keep).AddRange(new[] { a, p, q }); (A ? keep : off).AddRange(new[] { p, b, c, p, c, q });
                if (edge) { int k = pts[a].isle; if (!rim.TryGetValue(k, out var list)) rim[k] = list = new(); list.Add((pts[p].p, pts[q].p)); }
            }
        }
        Sort(skin, stay, fall, true); Sort(cap, stayCap, fallCap, false);

        Vector3 e1 = Vector3.Cross(n, Mathf.Abs(n.y) < .9f ? Vector3.up : Vector3.right).normalized, e2 = Vector3.Cross(n, e1);
        foreach (var (isle, list) in rim)
        {
            var c = Vector3.zero; foreach (var (p, q) in list) c += (p + q) / (2 * list.Count);
            foreach (var (p, q) in list)
            {
                int i = pts.Count; bool turn = Vector3.Dot(Vector3.Cross(p - c, q - c), n) > 0; foreach (var x in new[] { c, turn ? p : q, turn ? q : p }) pts.Add(new Point { p = x, n = n, t = new(1, 0, 0, 1), uv = Garment.Ember(x == c ? 0 : 1), c = Garment.Grain(Vector3.Dot(x - c, e1), Vector3.Dot(x - c, e2)), isle = isle });
                stayCap.AddRange(new[] { i, i + 1, i + 2 }); fallCap.AddRange(new[] { i, i + 2, i + 1 });
            }
        }
        skin = stay; cap = stayCap; Show(); l.end = mid; l.gone = d < .08f; cutAt = Time.time; if (fall.Count > 0) Drop(fall, fallCap, v, transform.TransformDirection(n), transform.TransformPoint(mid), l.r, by);
    }

    void Drop(List<int> tri, List<int> tops, Vector3 v, Vector3 away, Vector3 at, float wide, Sword by)
    {
        var box = new Bounds(pts[tri[0]].p, Vector3.zero); foreach (int i in tri) box.Encapsulate(pts[i].p);
        Part(Loose(Build(pts, tri, tops, box.center), transform.TransformPoint(box.center), transform.rotation, transform.lossyScale, mats, Vector3.zero, Vector3.zero, Straw), v, away, at, wide, by, transform);
    }

    public static Mesh Chunk(float size, Vector2 uv)
    {
        var p = new Vector3[8]; for (int i = 0; i < 8; i++) { float a = (i % 4 + Random.Range(-.3f, .3f)) * Mathf.PI / 2, w = Random.Range(.35f, .8f); p[i] = new Vector3(Mathf.Cos(a) * w, (i < 4 ? -1 : 1) * Random.Range(.6f, 1.5f), Mathf.Sin(a) * w) * size; }
        var v = new List<Vector3>(); void Side(int a, int b, int c) { v.Add(p[a]); v.Add(p[b]); v.Add(p[c]); } for (int i = 0; i < 4; i++) { int j = (i + 1) % 4; Side(i, i + 4, j); Side(i + 4, j + 4, j); } Side(0, 1, 2); Side(0, 2, 3); Side(4, 6, 5); Side(4, 7, 6);
        var m = new Mesh { name = "Chunk" }; m.SetVertices(v); m.SetTriangles(System.Linq.Enumerable.Range(0, v.Count).ToArray(), 0); m.SetUVs(0, v.ConvertAll(_ => uv)); m.SetColors(v.ConvertAll(_ => Color.white)); m.SetTangents(v.ConvertAll(_ => new Vector4(1, 0, 0, 1))); m.RecalculateNormals(); m.RecalculateBounds(); return m;
    }

    public static Rigidbody Loose(Mesh mesh, Vector3 at, Quaternion turn, Vector3 scale, Material[] mats, Vector3 speed, Vector3 spin, float density = Flesh)
    {
        var p = mesh.vertices; var box = mesh.bounds; var (h, t) = Hull(p, box.center); float room = Fill(h, t, scale, out var mid, out var I, out var o), full = Fill(p, mesh.triangles, scale, out var mid2, out var I2, out var o2);
        if (full > room * .1f && full < room * 1.3f && Mathf.Min(I2.x, Mathf.Min(I2.y, I2.z)) > 0 && new Bounds(Vector3.Scale(box.center, scale), Vector3.Scale(box.size, scale)).Contains(mid2)) { mid = mid2; I = I2; o = o2; } else { full = room * .4f; I *= .4f; o *= .4f; }
        var g = new GameObject("Cut piece"); g.transform.SetPositionAndRotation(at, turn); g.transform.localScale = scale; Collider c;
        if (room > .0003f * Vector3.Scale(box.size, scale).sqrMagnitude) { var m = g.AddComponent<MeshCollider>(); m.convex = true; m.sharedMesh = new Mesh { name = "Hull", vertices = h, triangles = t }; c = m; }
        else { var b0 = g.AddComponent<BoxCollider>(); b0.center = box.center; b0.size = Vector3.Max(box.size * .95f, Vector3.one * .02f); c = b0; mid = Vector3.Scale(box.center, scale); }
        c.sharedMaterial = Feel(density); g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterials = mats; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var b = g.AddComponent<Rigidbody>(); Weigh(b, Mathf.Clamp(full * density, .05f, 300), full, mid, I, o); b.interpolation = RigidbodyInterpolation.Interpolate; b.maxDepenetrationVelocity = 1; b.maxAngularVelocity = 25; b.linearDamping = .05f; b.angularDamping = density < 300 || density > 700 && density < 1200 ? 1 : .3f; b.sleepThreshold = .02f; b.linearVelocity = speed; b.angularVelocity = spin; Watch(b);
        if (Application.isPlaying) g.AddComponent<BurnAway>().sound = density > 300 && density < 700 ? "clang" : "bash"; loose.Enqueue(g); while (loose.Count > Most) Discard(loose.Dequeue()); return b;
    }
    static void Watch(Rigidbody b) => b.collisionDetectionMode = b.linearVelocity.sqrMagnitude > 9 ? CollisionDetectionMode.ContinuousDynamic : CollisionDetectionMode.Discrete;

    public static void Part(Rigidbody b, Vector3 v, Vector3 n, Vector3 on, float wide, Sword by, Transform from)
    {
        Vector3 mid = b.position + b.rotation * b.centerOfMass, at = Vector3.Lerp(on, mid, .6f), push = v + n * (v.magnitude * .15f), I = b.inertiaTensor; var q = b.rotation * b.inertiaTensorRotation;
        var bend = Quaternion.Inverse(q) * Vector3.Cross(at - mid, push); var give = new Vector3(bend.x / I.x, bend.y / I.y, bend.z / I.z); float blade = by ? by.Body.mass : 1.24f, share = .3f / (1 / blade + 1 / b.mass + Vector3.Dot(bend, give) / Mathf.Max(push.sqrMagnitude, .01f));
        b.linearVelocity += push * (share / b.mass); b.angularVelocity += q * give * share; Watch(b); if (!Application.isPlaying) return;
        var own = b.GetComponent<Collider>(); var whole = from.GetComponentInParent<Hittable>(); if (whole) foreach (var c in whole.GetComponentsInChildren<Collider>()) if (Physics.ComputePenetration(own, b.position, b.rotation, c, c.transform.position, c.transform.rotation, out _, out _)) Physics.IgnoreCollision(own, c);
        if (n.y < .3f) return; var g = new GameObject("Stump"); g.transform.SetPositionAndRotation(on - n * .025f, Quaternion.LookRotation(n)); g.transform.SetParent(from, true); var top = g.AddComponent<BoxCollider>(); top.size = new(wide * 1.6f, wide * 1.6f, .04f); top.sharedMaterial = Feel(0); if (Game.Now && Game.Now.player.TryGetComponent<CharacterController>(out var feet)) Physics.IgnoreCollision(top, feet); Destroy(g, .8f);
    }

    static PhysicsMaterial Feel(float density)
    {
        if (feels.TryGetValue(density, out var m) && m) return m; var (grip, bounce) = density <= 0 ? (.04f, 0f) : density < 300 ? (.8f, .05f) : density < 700 ? (.4f, .35f) : density < 1200 ? (.7f, .08f) : (.5f, .35f);
        return feels[density] = new PhysicsMaterial("Piece") { dynamicFriction = grip, staticFriction = grip * 1.15f, bounciness = bounce, frictionCombine = density <= 0 ? PhysicsMaterialCombine.Minimum : PhysicsMaterialCombine.Average, bounceCombine = PhysicsMaterialCombine.Maximum };
    }

    static (Vector3[] p, int[] t) Hull(Vector3[] from, Vector3 mid)
    {
        var p = new Vector3[Around * 3 + 2]; int step = Mathf.Max(1, from.Length / 1200), low = p.Length - 2, top = p.Length - 1; var t = new List<int>();
        for (int i = 0; i < p.Length; i++)
        {
            float a = Mathf.PI * 2 * (i % Around + i / Around * .5f) / Around, e = (i / Around - 1) * Mathf.PI / 4, far = float.MinValue; var way = i == low ? Vector3.down : i == top ? Vector3.up : new Vector3(Mathf.Cos(e) * Mathf.Cos(a), Mathf.Sin(e), Mathf.Cos(e) * Mathf.Sin(a)); int best = 0;
            for (int k = 0; k < from.Length; k += step) { float d = from[k].x * way.x + from[k].y * way.y + from[k].z * way.z; if (d > far) { far = d; best = k; } } p[i] = Vector3.Lerp(mid, from[best], .95f);
        }
        void Add(int a, int b, int c) { if (p[a] != p[b] && p[b] != p[c] && p[c] != p[a]) { t.Add(a); t.Add(b); t.Add(c); } }
        for (int i = 0; i < Around; i++) { int j = (i + 1) % Around; for (int r = 0; r < Around * 2; r += Around) { Add(r + i, r + Around + i, r + j); Add(r + Around + i, r + Around + j, r + j); } Add(low, i, j); Add(top, Around * 2 + j, Around * 2 + i); }
        return (p, t.ToArray());
    }

    static float Fill(Vector3[] p, int[] t, Vector3 scale, out Vector3 mid, out Vector3 I, out Vector3 o)
    {
        float all = 0; Vector3 sum = Vector3.zero, sq = Vector3.zero, mix = Vector3.zero; static Vector3 Mix(Vector3 q) => new(q.y * q.z, q.z * q.x, q.x * q.y);
        for (int i = 0; i < t.Length; i += 3)
        {
            Vector3 a = Vector3.Scale(p[t[i]], scale), b = Vector3.Scale(p[t[i + 1]], scale), c = Vector3.Scale(p[t[i + 2]], scale), s = a + b + c; float d = Vector3.Dot(a, Vector3.Cross(b, c)) / 6; all += d; sum += s * (d / 4);
            sq += (Vector3.Scale(s, s) + Vector3.Scale(a, a) + Vector3.Scale(b, b) + Vector3.Scale(c, c)) * (d / 20); mix += (Mix(s) + Mix(a) + Mix(b) + Mix(c)) * (d / 20);
        }
        mid = I = o = Vector3.zero; if (all < 1e-7f) return 0; mid = sum / all; sq -= Vector3.Scale(mid, mid) * all; o = mix - Mix(mid) * all; I = new(sq.y + sq.z, sq.z + sq.x, sq.x + sq.y); return all;
    }

    static void Weigh(Rigidbody b, float kg, float room, Vector3 mid, Vector3 I, Vector3 o)
    {
        Vector3 Pull(Vector3 v) => new(I.x * v.x - o.z * v.y - o.y * v.z, I.y * v.y - o.z * v.x - o.x * v.z, I.z * v.z - o.y * v.x - o.x * v.y); static Vector3 Axis(int i) => new(i == 0 ? 1 : 0, i == 1 ? 1 : 0, i == 2 ? 1 : 0); var q = Quaternion.identity;
        for (int i = 0; i < 12; i++) { int k = i % 3; Vector3 x = q * Axis((k + 1) % 3), y = q * Axis((k + 2) % 3); q *= Quaternion.AngleAxis(.5f * Mathf.Atan2(2 * Vector3.Dot(x, Pull(y)), Vector3.Dot(x, Pull(x)) - Vector3.Dot(y, Pull(y))) * Mathf.Rad2Deg, Axis(k)); }
        Vector3 e = q * Vector3.right, f = q * Vector3.up, g = q * Vector3.forward; b.mass = kg; b.centerOfMass = mid; b.inertiaTensorRotation = q.normalized; b.inertiaTensor = Vector3.Max(new Vector3(Vector3.Dot(e, Pull(e)), Vector3.Dot(f, Pull(f)), Vector3.Dot(g, Pull(g))) * (kg / Mathf.Max(room, 1e-7f)), Vector3.one * (kg * .0004f));
    }

    public static void Discard(GameObject g) { if (!g) return; if (g.TryGetComponent<MeshCollider>(out var c)) Kill(c.sharedMesh); Kill(g.GetComponent<MeshFilter>().sharedMesh); Kill(g); }

    void Update()
    {
        if (!sway.Still) { sway.Step(Stiff, 2.4f, .25f, Time.deltaTime); transform.localRotation = rest * sway.Turned; }
        if (heals > 0 && cutAt > 0 && Time.time > cutAt + heals) { cutAt = 0; Restore(); }
    }
}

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
