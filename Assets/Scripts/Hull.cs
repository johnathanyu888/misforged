using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

public class Hull
{
    public const int Body = 1, Shield = 2, Weapon = 4, All = 7;
    public class Form { public int bone, kind; public bool box, hard; public Vector3 a, b, x, y, z, half; public float ra, rb, size; public float[] lo, hi, share; public int[] who; public Vector3[] off; }
    public struct Solid { public bool box; public Vector3 a, b, x, y, z, half, mid; public float ra, rb, far; }
    public struct Touch { public int i; public float t, f, gap; public Vector3 on, n; }

    static readonly Dictionary<Mesh, Task<Form[]>> made = new(); static readonly List<Hull> all = new();
    public readonly Form[] forms; public readonly Solid[] now, was; public readonly bool[] off; public readonly Transform[] bones; readonly string[] names; readonly Transform root; readonly Vector3[] at; readonly Quaternion[] turn; float kept = -9;
    public int Count => forms.Length; public string Bone(int i) => names[i]; public Transform Of(int i) => bones[forms[i].bone];

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Warm() { all.Clear(); var g = Resources.Load<Game>("Game"); if (g && Object.FindFirstObjectByType<World>()) foreach (var f in g.foes) if (f && f.name != "Dragon" && f.TryGetComponent<Garment>(out var c)) Early(f.transform, c.skin, c.cloth); }

    public Hull(Transform root, SkinnedMeshRenderer skin, byte[] cloth)
    {
        this.root = root; bones = skin.bones; forms = Early(root, skin, cloth).Result; now = new Solid[forms.Length]; was = new Solid[forms.Length]; off = new bool[forms.Length]; names = System.Array.ConvertAll(forms, f => bones[f.bone].name); if (forms[0].who != null) { at = new Vector3[bones.Length]; turn = new Quaternion[bones.Length]; } Place(); all.RemoveAll(h => !h.root); all.Add(this);
    }

    public void Place()
    {
        float k = root.lossyScale.y; int last = -1; Vector3 p = default; Quaternion q = default; if (at != null) for (int i = 0; i < at.Length; i++) bones[i].GetPositionAndRotation(out at[i], out turn[i]);
        for (int i = 0; i < forms.Length; i++)
        {
            var f = forms[i]; if (off[i]) continue; if (at != null) Mix(f.who, f.share, f.off, k, at, turn, out p, out q); else if (f.bone != last) { last = f.bone; bones[last].GetPositionAndRotation(out p, out q); } ref var s = ref now[i];
            s.box = f.box; s.a = p + q * (f.a * k); s.b = p + q * (f.b * k); s.mid = (s.a + s.b) * .5f; s.ra = f.ra * k; s.rb = f.rb * k; s.far = f.size * k; s.x = q * f.x; s.y = q * f.y; s.z = q * f.z; s.half = f.half * k;
        }
    }
    public void Keep() { System.Array.Copy(now, was, now.Length); kept = Time.time; }
    public bool Fresh => Time.time - kept < .12f;

    public bool Sweep(Vector3 h0, Vector3 t0, Vector3 h1, Vector3 t1, float thick, int kinds, out Touch hit, float ward = 0)
    {
        hit = new Touch { i = -1, t = 2, gap = 9 }; Vector3 d0 = t0 - h0, d1 = t1 - h1, mid = (h0 + t0 + h1 + t1) * .25f; float len = d1.magnitude, wide = Mathf.Sqrt(Mathf.Max(Mathf.Max((h0 - mid).sqrMagnitude, (t0 - mid).sqrMagnitude), Mathf.Max((h1 - mid).sqrMagnitude, (t1 - mid).sqrMagnitude))) + thick;
        float fast = (h1 - h0).magnitude + (d1 - d0).magnitude * len / Mathf.Max((d0 + d1).magnitude * .5f, len * .3f + 1e-4f);
        for (int i = 0; i < forms.Length; i++)
        {
            if (off[i] || (forms[i].kind & kinds) == 0) continue; ref var s = ref now[i]; float more = thick + (forms[i].kind == Body ? 0 : ward), room = wide + s.far + more; if ((s.mid - mid).sqrMagnitude > room * room) continue;
            for (float t = 0; t <= 1 && t <= hit.t;)
            {
                var h = h0 + (h1 - h0) * t; var e = h + (d0 + (d1 - d0) * t).normalized * len; float d = Gap(s, h, e, out float f, out var on, out var n) - more;
                if (d <= Near) { if (Misses(forms[i], s, h, e, more)) { if (fast < 1e-6f) break; t += .008f / fast; continue; } if (t < hit.t || d < hit.gap) hit = new Touch { i = i, t = t, f = f, gap = d, on = on, n = n }; break; }
                if (fast < 1e-6f) break; t += Mathf.Max(d, .004f) / fast;
            }
        }
        return hit.i >= 0;
    }
    const float Near = .002f;

    static readonly Vector3[] Ways = { new(1, 0, 0), new(0, 1, 0), new(0, 0, 1), new(.7071f, .7071f, 0), new(.7071f, -.7071f, 0), new(0, .7071f, .7071f), new(0, .7071f, -.7071f), new(.7071f, 0, .7071f), new(-.7071f, 0, .7071f), new(.5774f, .5774f, .5774f), new(-.5774f, .5774f, .5774f), new(.5774f, -.5774f, .5774f), new(.5774f, .5774f, -.5774f) };
    static bool Misses(Form f, in Solid s, Vector3 h, Vector3 e, float more)
    {
        h -= s.mid; e -= s.mid; h = new(Vector3.Dot(h, s.x), Vector3.Dot(h, s.y), Vector3.Dot(h, s.z)); e = new(Vector3.Dot(e, s.x), Vector3.Dot(e, s.y), Vector3.Dot(e, s.z)); float k = s.far / f.size;
        float from = 0, to = 1; for (int i = 0; i < Ways.Length; i++) { float a = Vector3.Dot(h, Ways[i]), b = Vector3.Dot(e, Ways[i]) - a, lo = f.lo[i] * k - more - a, hi = f.hi[i] * k + more - a; if (Mathf.Abs(b) < 1e-7f) { if (lo > 0 || hi < 0) return true; continue; } if (b < 0) (lo, hi) = (hi, lo); from = Mathf.Max(from, lo / b); to = Mathf.Min(to, hi / b); if (from > to) return true; } return false;
    }

    public float Clear(Vector3 at, int kinds, out Vector3 way, out int which) { float best = 1e9f; way = Vector3.up; which = -1; for (int i = 0; i < forms.Length; i++) { if (off[i] || (forms[i].kind & kinds) == 0 || (now[i].mid - at).magnitude - now[i].far > best) continue; float d = Gap(now[i], at, at, out _, out _, out var n); if (d < best) { best = d; way = n; which = i; } } return best; }

    public static float Gap(in Solid s, Vector3 p, Vector3 q, out float f, out Vector3 on, out Vector3 n)
    {
        var u = q - p; float uu = u.sqrMagnitude;
        if (s.box)
        {
            var o = p - s.mid; Vector3 a = new(Vector3.Dot(o, s.x), Vector3.Dot(o, s.y), Vector3.Dot(o, s.z)), v = new(Vector3.Dot(u, s.x), Vector3.Dot(u, s.y), Vector3.Dot(u, s.z)), h = s.half;
            float Pull(float t) => Out(a.x + v.x * t, h.x) * v.x + Out(a.y + v.y * t, h.y) * v.y + Out(a.z + v.z * t, h.z) * v.z;
            f = 0; if (uu > 1e-9f && Pull(0) < 0) { if (Pull(1) <= 0) f = 1; else { float lo = 0, hi = 1; for (int i = 0; i < 12; i++) { f = (lo + hi) * .5f; if (Pull(f) < 0) lo = f; else hi = f; } f = hi; } }
            var c = a + v * f; Vector3 far = new(Out(c.x, h.x), Out(c.y, h.y), Out(c.z, h.z)); float d = far.magnitude;
            if (d > 1e-5f) far /= d; else { float x = h.x - Mathf.Abs(c.x), y = h.y - Mathf.Abs(c.y), z = h.z - Mathf.Abs(c.z); if (x < y && x < z) { far = new(c.x < 0 ? -1 : 1, 0, 0); d = -x; } else if (y < z) { far = new(0, c.y < 0 ? -1 : 1, 0); d = -y; } else { far = new(0, 0, c.z < 0 ? -1 : 1); d = -z; } }
            c += far * (s.ra - d); on = s.mid + s.x * c.x + s.y * c.y + s.z * c.z; n = s.x * far.x + s.y * far.y + s.z * far.z; return d - s.ra;
        }
        var w = s.b - s.a; float L = w.magnitude, g = 0, wide = s.rb - s.ra, lean = L > Mathf.Abs(wide) + 1e-4f ? wide / Mathf.Sqrt(L * L - wide * wide) : 0; f = 0; var to = p - s.a;
        if (L > 1e-4f) { w /= L; if (uu > 1e-9f) { float uw = Vector3.Dot(u, w), k = uu - uw * uw; f = k > 1e-7f ? Mathf.Clamp01((uw * Vector3.Dot(w, to) - Vector3.Dot(u, to)) / k) : 0; } } else w = Vector3.zero;
        for (int i = 0; i < 4; i++) { var o = to + u * f; float x = Vector3.Dot(o, w); g = Mathf.Clamp(x + (o - w * x).magnitude * lean, 0, L); if (uu < 1e-9f) break; f = Mathf.Clamp01(Vector3.Dot(w * g - to, u) / uu); }
        var mid = s.a + w * g; n = p + u * f - mid; float r = L > 1e-4f ? Mathf.Lerp(s.ra, s.rb, g / L) : Mathf.Max(s.ra, s.rb), m = n.magnitude; if (m > 1e-5f) n /= m; else { n = Vector3.Cross(w, u); m = n.magnitude; n = m > 1e-5f ? n / m : Vector3.up; m = 0; } on = mid + n * r; return m - r;
    }
    static float Out(float v, float h) => v > h ? v - h : v < -h ? v + h : 0;

    public static Task<Form[]> Early(Transform root, SkinnedMeshRenderer skin, byte[] cloth)
    {
        var m = skin.sharedMesh; if (made.TryGetValue(m, out var old)) return old; var v = m.vertices; var w = m.boneWeights; var tri = m.triangles; var bind = m.bindposes; float unit = root.lossyScale.y, own = skin.transform.lossyScale.y / unit; var name = System.Array.ConvertAll(skin.bones, b => b.name); var size = System.Array.ConvertAll(skin.bones, b => b.lossyScale.y / unit);
        Matrix4x4[] pose = null; var up = System.Array.ConvertAll(skin.bones, b => System.Array.IndexOf(skin.bones, b.parent)); var lay = root.worldToLocalMatrix * skin.transform.localToWorldMatrix; if (System.Array.IndexOf(name, "Jaw") >= 0) { var home = root.worldToLocalMatrix; pose = System.Array.ConvertAll(skin.bones, b => home * b.localToWorldMatrix); }
        return made[m] = Task.Run(() => pose == null ? Forms(v, w, tri, bind, name, size, own, cloth) : Beast(v, w, tri, System.Array.ConvertAll(bind, b => b * lay.inverse), name, pose, lay, up));
    }

    static Form[] Forms(Vector3[] v, BoneWeight[] w, int[] tri, Matrix4x4[] bind, string[] name, float[] size, float unit, byte[] cloth)
    {
        int many = name.Length; bool big = System.Array.IndexOf(name, "Jaw") >= 0;
        var pts = new List<Vector3>[many]; var arm = new List<Vector3>(); int[] stiff = new int[many], all = new int[many]; int hand = big ? -1 : System.Array.FindIndex(name, n => n.EndsWith("RightHand")); var held = hand < 0 ? null : Held(v, w, tri, bind[hand], size[hand], hand);
        var loose = System.Array.ConvertAll(name, n => n.EndsWith("Chest") || n.EndsWith("Hips") || n.EndsWith("UpperLeg"));
        Vector3 To(int b, Vector3 p) => bind[b].MultiplyPoint3x4(p) * size[b]; bool Hangs(int i) => cloth != null && i < cloth.Length && cloth[i] > 0 && loose[w[i].boneIndex0]; void Add(int i, int b, Vector3 p) => (held != null && b == hand && held[i] ? arm : pts[b] ??= new()).Add(To(b, p));
        for (int i = 0; i < v.Length; i++) { if (Hangs(i)) continue; int b = w[i].boneIndex0; all[b]++; if (w[i].weight0 > .99f) stiff[b]++; Add(i, b, v[i]); }
        float cell = (big ? .10f : .05f) / unit;
        for (int i = 0; i < tri.Length; i += 3)
        {
            int a = tri[i], b = tri[i + 1], c = tri[i + 2]; if (Hangs(a)) continue; float side = Mathf.Max((v[a] - v[b]).magnitude, Mathf.Max((v[b] - v[c]).magnitude, (v[c] - v[a]).magnitude)); int n = Mathf.Min(Mathf.CeilToInt(side / cell), 12); if (n < 2) continue;
            for (int x = 0; x <= n; x++) for (int y = 0; x + y <= n; y++) { int z = n - x - y; if (x == n || y == n || z == n) continue; int own = x >= y && x >= z ? a : y >= z ? b : c; Add(own, w[own].boneIndex0, (v[a] * x + v[b] * y + v[c] * z) / n); }
        }
        var to = new List<Form>(); for (int b = 0; b < many; b++) { if (pts[b] == null || pts[b].Count < 8) continue; int from = to.Count; Fit(pts[b], big ? 4 : 3, to); for (int i = from; i < to.Count; i++) { to[i].bone = b; to[i].kind = name[b].EndsWith("Shield") ? Shield : Body; to[i].hard = stiff[b] > all[b] * .7f; } if (b == hand && arm.Count > 7) { from = to.Count; Fit(arm, 3, to); for (int i = from; i < to.Count; i++) { to[i].bone = b; to[i].kind = Weapon; to[i].hard = true; } } }
        return to.ToArray();
    }

    const int Budget = 240;
    static Form[] Beast(Vector3[] v, BoneWeight[] w, int[] tri, Matrix4x4[] bind, string[] name, Matrix4x4[] pose, Matrix4x4 lay, int[] up)
    {
        int many = name.Length; var pts = new Dictionary<int, List<Dot>>(); var move = new Matrix4x4[many]; var stand = new Vector3[many]; var rest = new Vector3[many]; var stood = new Quaternion[many]; var rested = new Quaternion[many]; var at = new Dot[v.Length];
        for (int i = 0; i < many; i++) { move[i] = pose[i] * bind[i]; var o = bind[i].inverse; stand[i] = pose[i].GetColumn(3); stood[i] = pose[i].rotation; rest[i] = o.GetColumn(3); rested[i] = o.rotation; }
        var bent = new Vector3[many]; var turned = new Quaternion[many]; var bend = new Matrix4x4[many]; var done = new bool[many]; void Bend(int i) { if (done[i]) return; done[i] = true; var r = Quaternion.AngleAxis(45, new Vector3(Mathf.Sin(i * 2.4f), Mathf.Cos(i * 2.4f), Mathf.Sin(i * 1.7f)).normalized); int u = up[i]; if (u < 0) { bent[i] = stand[i]; turned[i] = r * stood[i]; } else { Bend(u); var o = turned[u] * Quaternion.Inverse(stood[u]); bent[i] = bent[u] + o * (stand[i] - stand[u]); turned[i] = r * o * stood[i]; } bend[i] = Matrix4x4.TRS(bent[i], turned[i], Vector3.one) * Matrix4x4.TRS(stand[i], stood[i], Vector3.one).inverse * move[i]; } for (int i = 0; i < many; i++) Bend(i);
        Vector3 Skin(Matrix4x4[] m, in BoneWeight o, Vector3 p) => m[o.boneIndex0].MultiplyPoint3x4(p) * o.weight0 + m[o.boneIndex1].MultiplyPoint3x4(p) * o.weight1 + m[o.boneIndex2].MultiplyPoint3x4(p) * o.weight2 + m[o.boneIndex3].MultiplyPoint3x4(p) * o.weight3;
        for (int i = 0; i < v.Length; i++) { var o = w[i]; var p = lay.MultiplyPoint3x4(v[i]); at[i] = new Dot { w = o, rest = p, now = Skin(move, o, p), odd = Skin(bend, o, p) }; Add(at[i]); }
        void Add(Dot d) { string n = name[d.w.boneIndex0]; int b = n.EndsWith("Eye") ? System.Array.IndexOf(name, "Head") : d.w.boneIndex0; int key = b * many + (d.w.weight1 > .3f && b == d.w.boneIndex0 ? d.w.boneIndex1 + 1 : 0); if (!pts.TryGetValue(key, out var l)) pts[key] = l = new(); l.Add(d); }
        for (int i = 0; i < tri.Length; i += 3) { Dot a = at[tri[i]], b = at[tri[i + 1]], c = at[tri[i + 2]]; int n = Mathf.Min(Mathf.CeilToInt(Mathf.Max((a.rest - b.rest).magnitude, Mathf.Max((b.rest - c.rest).magnitude, (c.rest - a.rest).magnitude)) / .10f), 12); for (int x = 0; x <= n; x++) for (int y = 0; x + y <= n; y++) { int z = n - x - y; if (n < 2 || x == n || y == n || z == n) continue; Add(new Dot { w = x >= y && x >= z ? a.w : y >= z ? b.w : c.w, now = (a.now * x + b.now * y + c.now * z) / n, odd = (a.odd * x + b.odd * y + c.odd * z) / n, rest = (a.rest * x + b.rest * y + c.rest * z) / n }); } }
        Node Make(List<Dot> l)
        {
            var sum = new float[many]; var mid = Vector3.zero; foreach (var d in l) { mid += d.rest; sum[d.w.boneIndex0] += d.w.weight0; sum[d.w.boneIndex1] += d.w.weight1; sum[d.w.boneIndex2] += d.w.weight2; sum[d.w.boneIndex3] += d.w.weight3; } mid /= l.Count; var n = new Node { all = l }; float whole = 0; int used = 0;
            for (; used < 4; used++) { int b = 0; for (int i = 1; i < many; i++) if (sum[i] > sum[b]) b = i; if (used > 0 && sum[b] < l.Count * .12f) break; n.who[used] = b; n.share[used] = sum[b]; whole += sum[b]; sum[b] = 0; }
            System.Array.Resize(ref n.who, used); System.Array.Resize(ref n.share, used); n.off = new Vector3[used]; for (int i = 0; i < used; i++) { n.share[i] /= whole; n.off[i] = Quaternion.Inverse(rested[n.who[i]]) * (mid - rest[n.who[i]]); }
            Mix(n.who, n.share, n.off, 1, stand, stood, out var p0, out var q0); q0 = Quaternion.Inverse(q0); n.pts = new(l.Count); foreach (var d in l) n.pts.Add(q0 * (d.now - p0)); Mix(n.who, n.share, n.off, 1, bent, turned, out var p2, out var q2); q2 = Quaternion.Inverse(q2); var test = new List<Vector3>(n.pts); foreach (var d in l) test.Add(q2 * (d.odd - p2));
            if (l.Count < 12) return n; test = Thin(test); Best(test, out float room); n.gain = (room - Cut(test, 9e9f, out var side, out float line)) * Mathf.Pow(room, -.66f); if (side == default) { n.gain = 0; return n; } n.a = new(); n.b = new(); for (int i = 0; i < l.Count; i++) (Vector3.Dot(n.pts[i], side) < line ? n.a : n.b).Add(l[i]); if (n.a.Count < 4 || n.b.Count < 4) n.gain = 0; return n;
        }
        var tree = new List<Node>(); foreach (var (key, l) in new List<KeyValuePair<int, List<Dot>>>(pts)) if (key % many > 0 && l.Count < 100) { int b = key / many * many; if (!pts.TryGetValue(b, out var o)) pts[b] = o = new(); o.AddRange(l); pts.Remove(key); } foreach (var l in pts.Values) tree.Add(Make(l));
        while (tree.Count < Budget) { int best = 0; for (int i = 1; i < tree.Count; i++) if (tree[i].gain > tree[best].gain) best = i; var n = tree[best]; if (n.gain <= 0) break; tree[best] = Make(n.a); tree.Add(Make(n.b)); }
        return tree.ConvertAll(n => { var f = Trim(n.pts); f.bone = n.who[0]; f.kind = Body; f.who = n.who; f.share = n.share; f.off = n.off; return f; }).ToArray();
    }
    struct Dot { public Vector3 now, rest, odd; public BoneWeight w; }
    class Node { public List<Dot> all, a, b; public List<Vector3> pts; public float gain; public int[] who = new int[4]; public float[] share = new float[4]; public Vector3[] off; }
    static void Mix(int[] who, float[] share, Vector3[] off, float k, Vector3[] at, Quaternion[] turn, out Vector3 p, out Quaternion q)
    {
        q = turn[who[0]]; p = at[who[0]] + q * (off[0] * k); if (who.Length == 1) return; p *= share[0]; var o = q; float x = q.x * share[0], y = q.y * share[0], z = q.z * share[0], w = q.w * share[0];
        for (int i = 1; i < who.Length; i++) { var r = turn[who[i]]; float s = share[i]; p += (at[who[i]] + r * (off[i] * k)) * s; if (Quaternion.Dot(o, r) < 0) s = -s; x += r.x * s; y += r.y * s; z += r.z * s; w += r.w * s; } q = new Quaternion(x, y, z, w).normalized;
    }
    static List<Vector3> Thin(List<Vector3> p) { if (p.Count <= 600) return p; var few = new List<Vector3>(700); for (int i = 0, skip = p.Count / 300; i < p.Count; i += skip) few.Add(p[i]); return few; }
    static float Cut(List<Vector3> p, float least, out Vector3 side, out float at)
    {
        var few = Thin(p); if (least < 9e8f) { Best(few, out least); least *= Worth; } side = default; at = 0; Axes(p, out var x, out var y, out _); List<Vector3> a = new(), b = new();
        foreach (var axis in new[] { x, y }) { float lo = 1e9f, hi = -1e9f; foreach (var q in few) { float d = Vector3.Dot(q, axis); lo = Mathf.Min(lo, d); hi = Mathf.Max(hi, d); } foreach (float cut in Cuts) { float line = Mathf.Lerp(lo, hi, cut); a.Clear(); b.Clear(); foreach (var q in few) (Vector3.Dot(q, axis) < line ? a : b).Add(q); if (a.Count < 8 || b.Count < 8) continue; Best(a, out float ra); if (ra >= least) continue; Best(b, out float rb); if (ra + rb < least) { least = ra + rb; side = axis; at = line; } } }
        return least;
    }

    static bool[] Held(Vector3[] v, BoneWeight[] w, int[] tri, Matrix4x4 bind, float unit, int hand)
    {
        var spot = new Dictionary<Vector3, int>(); var id = new int[v.Length]; var up = new List<int>(); int Root(int i) { while (up[i] != i) i = up[i] = up[up[i]]; return i; }
        for (int i = 0; i < v.Length; i++) if (w[i].boneIndex0 == hand) { if (!spot.TryGetValue(v[i], out int k)) { spot[v[i]] = k = up.Count; up.Add(k); } id[i] = k; }
        for (int i = 0; i < tri.Length; i += 3) { int a = tri[i], b = tri[i + 1], c = tri[i + 2]; if (w[a].boneIndex0 != hand || w[b].boneIndex0 != hand || w[c].boneIndex0 != hand) continue; up[Root(id[a])] = Root(id[b]); up[Root(id[b])] = Root(id[c]); }
        var pile = new Dictionary<int, List<Vector3>>(); for (int i = 0; i < v.Length; i++) if (w[i].boneIndex0 == hand) { int r = Root(id[i]); if (!pile.TryGetValue(r, out var l)) pile[r] = l = new(); l.Add(bind.MultiplyPoint3x4(v[i]) * unit); }
        var arm = new HashSet<int>(); foreach (var (r, l) in pile) { Axes(l, out var x, out _, out _); float lo = 1e9f, hi = -1e9f, far = 0; foreach (var p in l) { float d = Vector3.Dot(p, x); lo = Mathf.Min(lo, d); hi = Mathf.Max(hi, d); far = Mathf.Max(far, p.magnitude); } if (hi - lo > .21f || far > .30f) arm.Add(r); }
        var held = new bool[v.Length]; for (int i = 0; i < v.Length; i++) held[i] = w[i].boneIndex0 == hand && arm.Contains(Root(id[i])); return held;
    }

    static void Fit(List<Vector3> p, int deep, List<Form> to)
    {
        if (deep > 0 && p.Count >= 24)
        {
            Cut(p, 0, out var side, out float at); List<Vector3> a = new(), b = new();
            if (side != default) { a.Clear(); b.Clear(); foreach (var q in p) (Vector3.Dot(q, side) < at ? a : b).Add(q); Fit(a, deep - 1, to); Fit(b, deep - 1, to); return; }
        }
        to.Add(Trim(p));
    }
    static Form Trim(List<Vector3> p)
    {
        var best = Best(p, out _); best.lo = new float[Ways.Length]; best.hi = new float[Ways.Length]; var mid = (best.a + best.b) * .5f; for (int i = 0; i < Ways.Length; i++) { var way = best.x * Ways[i].x + best.y * Ways[i].y + best.z * Ways[i].z; float lo = 1e9f, hi = -1e9f; foreach (var q in p) { float d = Vector3.Dot(q - mid, way); lo = Mathf.Min(lo, d); hi = Mathf.Max(hi, d); } best.lo[i] = lo - .003f; best.hi[i] = hi + .003f; } return best;
    }
    static readonly float[] Cuts = { .15f, .3f, .5f, .7f, .85f };

    static Form Best(List<Vector3> p, out float room)
    {
        Axes(p, out var x, out var y, out var z); const float pad = .008f; float least = 1e9f; Vector3 mid = default, half = default, u = y, v = z;
        for (int k = 0; k < 8; k++)
        {
            float a = k * Mathf.PI / 16; Vector3 e = y * Mathf.Cos(a) + z * Mathf.Sin(a), g = z * Mathf.Cos(a) - y * Mathf.Sin(a), lo = Vector3.one * 1e9f, hi = -lo; foreach (var q in p) { var d = new Vector3(Vector3.Dot(q, x), Vector3.Dot(q, e), Vector3.Dot(q, g)); lo = Vector3.Min(lo, d); hi = Vector3.Max(hi, d); }
            var h = (hi - lo) / 2; float size = 8 * (h.x + pad) * (h.y + pad) * (h.z + pad); if (size < least) { least = size; half = h; u = e; v = g; var c = (lo + hi) / 2; mid = x * c.x + e * c.y + g * c.z; }
        }
        room = least; var box = new Form { box = true, x = x, y = u, z = v, half = half, a = mid - x * half.x, b = mid + x * half.x, size = half.magnitude };
        float wa = 0, wb = 0, L = half.x; foreach (var q in p) { var o = q - mid; float d = Vector3.Dot(o, x), r = (o - x * d).magnitude; if (d < L / 3) wa = Mathf.Max(wa, r); if (d > -L / 3) wb = Mathf.Max(wb, r); }
        if (wa > wb * 1.05f || wb > wa * 1.05f) { float s = (wb - wa) / (4 * L / 3), over = 0, c = (wa + wb) / 2; foreach (var q in p) { var o = q - mid; float d = Vector3.Dot(o, x); over = Mathf.Max(over, (o - x * d).magnitude - (c + s * d)); } wa = Mathf.Max(c - s * L + over, .002f); wb = Mathf.Max(c + s * L + over, .002f); }
        var way = x; float ca = -L + wa, cb = L - wb; if (ca > cb) { ca = cb = (ca * wb + cb * wa) / (wa + wb); wa = wb = Mathf.Max(wa, wb); }
        var pill = new Solid { a = mid + x * ca, b = mid + x * cb, ra = wa, rb = wb }; float len = cb - ca, grow = Spill(p, pill), A = wa + grow + pad, B = wb + grow + pad, full = Mathf.PI / 3 * len * (A * A + A * B + B * B) + Mathf.PI * 2 / 3 * (A * A * A + B * B * B);
        var best = box; if (full < room) { room = full; best = new Form { x = x, y = u, z = v, a = pill.a, b = pill.b, ra = wa + grow, rb = wb + grow, size = len / 2 + Mathf.Max(wa, wb) + grow }; }
        foreach (float part in Rounds) { float r = Mathf.Min(half.y, half.z) * part; if (r < .012f) break; var h = half - Vector3.one * r; r += Spill(p, new Solid { box = true, x = x, y = u, z = v, mid = mid, half = h, ra = r }); float R = r + pad; full = 8 * h.x * h.y * h.z + 8 * R * (h.x * h.y + h.y * h.z + h.z * h.x) + 2 * Mathf.PI * R * R * (h.x + h.y + h.z) + Mathf.PI * 4 / 3 * R * R * R; if (full < room) { room = full; best = new Form { box = true, x = x, y = u, z = v, half = h, a = mid - x * h.x, b = mid + x * h.x, ra = r, rb = r, size = h.magnitude + r }; } }
        return best;
    }
    static readonly float[] Rounds = { .5f, .75f, 1 };
    static float Spill(List<Vector3> p, in Solid s)
    {
        bins ??= new int[64]; System.Array.Clear(bins, 0, 64); foreach (var q in p) { float d = Gap(s, q, q, out _, out _, out _); if (d > 0) bins[Mathf.Min(63, (int)(d * 500))]++; } for (int i = 63, seen = 0; i >= 0; i--) { seen += bins[i]; if (seen > p.Count * .004f) return (i + 1) * .002f; } return 0;
    }
    [System.ThreadStatic] static int[] bins; const float Worth = .84f;

    static void Axes(List<Vector3> p, out Vector3 x, out Vector3 y, out Vector3 z)
    {
        var c = Vector3.zero; foreach (var q in p) c += q; c /= p.Count; float xx = 0, yy = 0, zz = 0, xy = 0, yz = 0, zx = 0; foreach (var q in p) { var d = q - c; xx += d.x * d.x; yy += d.y * d.y; zz += d.z * d.z; xy += d.x * d.y; yz += d.y * d.z; zx += d.z * d.x; }
        Vector3 Pull(Vector3 v) => new(xx * v.x + xy * v.y + zx * v.z, xy * v.x + yy * v.y + yz * v.z, zx * v.x + yz * v.y + zz * v.z); x = Vector3.right; y = Vector3.up; z = Vector3.forward;
        for (int i = 0; i < 12; i++) { Turn(ref x, ref y); Turn(ref y, ref z); Turn(ref z, ref x); } void Turn(ref Vector3 a, ref Vector3 b) { float d = Vector3.Dot(a, Pull(a)) - Vector3.Dot(b, Pull(b)), t = .5f * Mathf.Atan2(2 * Vector3.Dot(a, Pull(b)) * (d < 0 ? -1 : 1), Mathf.Abs(d)), s = Mathf.Sin(t), k = Mathf.Cos(t); (a, b) = ((a * k + b * s).normalized, (b * k - a * s).normalized); }
        float A = Vector3.Dot(x, Pull(x)), B = Vector3.Dot(y, Pull(y)), C = Vector3.Dot(z, Pull(z)); if (B > A && B >= C) (x, y, z) = (y, z, x); else if (C > A) (x, y, z) = (z, x, y); if (Vector3.Dot(z, Pull(z)) > Vector3.Dot(y, Pull(y))) (y, z) = (z, -y);
    }

    static int Edges(in Solid s, Vector3[] into, out float r)
    {
        if (!s.box) { into[0] = s.a; into[1] = s.b; r = Mathf.Min(s.ra, s.rb); return 1; } bool wide = s.half.y > s.half.z; Vector3 way = wide ? s.y : s.z; float big = wide ? s.half.y : s.half.z, small = wide ? s.half.z : s.half.y; r = small + s.ra; Vector3 end = s.x * Mathf.Max(0, s.half.x - small);
        int n = Mathf.Clamp(1 + Mathf.CeilToInt((big - small) / Mathf.Max(r, .01f)), 1, 4); for (int k = 0; k < n; k++) { var side = way * (n == 1 ? 0 : Mathf.Lerp(-1, 1, k / (n - 1f)) * (big - small)); into[k * 2] = s.mid - end + side; into[k * 2 + 1] = s.mid + end + side; } return n;
    }
    public int Edges(int i, Vector3[] past, Vector3[] into, out float r) { Edges(was[i], past, out _); return Edges(now[i], into, out r); }
    static readonly Vector3[] from = new Vector3[8], to = new Vector3[8];
    public bool Lands(int i, PlayerBody body, float pad, bool arms, out PlayerBody.Part part, out Vector3 at, out float when)
    {
        part = PlayerBody.Part.None; at = default; when = 2; int n = Edges(now[i], to, out float r); Edges(was[i], from, out _);
        for (int k = 0; k < n; k++) if (body.Hit(from[k * 2], from[k * 2 + 1], to[k * 2], to[k * 2 + 1], r + pad, arms, out var p, out var o, out float t) && t < when) { when = t; part = p; at = o; } return when <= 1;
    }

    static Lines view; public static void Show(bool on) { if (!on) { if (view) Object.Destroy(view.gameObject); view = null; } else if (!view) view = new GameObject("Hulls").AddComponent<Lines>(); }
    [DefaultExecutionOrder(900)]
    class Lines : MonoBehaviour
    {
        Mesh mesh; Material mat; readonly List<Vector3> p = new(); readonly List<Color> c = new(); readonly List<int> t = new(); Color ink; PlayerBody you;
        void Awake() { mesh = new Mesh { name = "Hulls", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; mesh.MarkDynamic(); mat = new Material(Shader.Find("Hidden/Internal-Colored")); mat.SetInt("_ZTest", (int)UnityEngine.Rendering.CompareFunction.Always); mat.SetInt("_ZWrite", 0); mat.SetInt("_Cull", 0); gameObject.AddComponent<MeshFilter>().sharedMesh = mesh; var r = gameObject.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
        void OnDestroy() { Destroy(mesh); Destroy(mat); }
        void Line(Vector3 a, Vector3 b) { t.Add(p.Count); t.Add(p.Count + 1); p.Add(a); p.Add(b); c.Add(ink); c.Add(ink); }
        void Ring(Vector3 at, Vector3 x, Vector3 y) { const int n = 14; var last = at + x; for (int i = 1; i <= n; i++) { float a = i * 2 * Mathf.PI / n; var next = at + x * Mathf.Cos(a) + y * Mathf.Sin(a); Line(last, next); last = next; } }
        void Pill(Vector3 a, Vector3 b, float ra, float rb) { var w = (b - a).normalized; if (w == Vector3.zero) w = Vector3.up; var x = Vector3.Cross(w, Mathf.Abs(w.y) < .9f ? Vector3.up : Vector3.right).normalized; var y = Vector3.Cross(w, x); Ring(a, x * ra, y * ra); Ring(b, x * rb, y * rb); Ring(a, x * ra, w * ra); Ring(b, y * rb, w * rb); Line(a + x * ra, b + x * rb); Line(a - x * ra, b - x * rb); Line(a + y * ra, b + y * rb); Line(a - y * ra, b - y * rb); }
        void Box(in Solid s) { var h = s.half + Vector3.one * s.ra; Vector3 x = s.x * h.x, y = s.y * h.y, z = s.z * h.z; for (int i = -1; i < 2; i += 2) for (int k = -1; k < 2; k += 2) { Line(s.mid - x + y * i + z * k, s.mid + x + y * i + z * k); Line(s.mid - y + x * i + z * k, s.mid + y + x * i + z * k); Line(s.mid - z + x * i + y * k, s.mid + z + x * i + y * k); } }
        void LateUpdate()
        {
            p.Clear(); c.Clear(); t.Clear(); foreach (var h in all) { if (!h.root) continue; h.Place(); for (int i = 0; i < h.Count; i++) { if (h.off[i]) continue; ink = h.forms[i].kind == Weapon ? new(1, .55f, .1f) : h.forms[i].kind == Shield ? new(.2f, .7f, 1) : h.forms[i].hard ? new(.75f, .8f, .85f) : new(.3f, 1, .4f); if (h.now[i].box) Box(h.now[i]); else Pill(h.now[i].a, h.now[i].b, h.now[i].ra, h.now[i].rb); } }
            if (!you) you = Object.FindFirstObjectByType<PlayerBody>(); ink = new(1, .25f, .2f); if (you) for (int i = 0; i < you.Count; i++) if (you.At(i).r > 0) Pill(you.At(i).a, you.At(i).b, you.At(i).r, you.At(i).r);
            mesh.Clear(); mesh.SetVertices(p); mesh.SetColors(c); mesh.SetIndices(t, MeshTopology.Lines, 0, false); mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1000);
        }
    }
}
