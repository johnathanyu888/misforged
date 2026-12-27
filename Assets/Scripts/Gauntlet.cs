using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.XR.Hands;

public class Gauntlet : MonoBehaviour
{
    static readonly string[] Fingers = { "Thumb", "Index", "Middle", "Ring", "Little" }, Parts = { "Proximal", "Intermediate", "Distal" };
    static readonly XRHandJointID[] Joints = {
        XRHandJointID.ThumbMetacarpal, XRHandJointID.ThumbProximal, XRHandJointID.ThumbDistal, XRHandJointID.IndexProximal, XRHandJointID.IndexIntermediate, XRHandJointID.IndexDistal,
        XRHandJointID.MiddleProximal, XRHandJointID.MiddleIntermediate, XRHandJointID.MiddleDistal, XRHandJointID.RingProximal, XRHandJointID.RingIntermediate, XRHandJointID.RingDistal,
        XRHandJointID.LittleProximal, XRHandJointID.LittleIntermediate, XRHandJointID.LittleDistal };
    Transform[] bones; Quaternion[] bind, aim; Quaternion palm; bool left; Transform forearm;

    public static Gauntlet Make(GameObject model, Material mat, Material skin, bool left)
    {
        var g = Instantiate(model); g.name = left ? "Left hand" : "Right hand"; g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); var h = g.AddComponent<Gauntlet>(); h.left = left;
        foreach (var r in g.GetComponentsInChildren<SkinnedMeshRenderer>()) { r.sharedMaterial = mat; r.updateWhenOffscreen = true; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
        var all = g.GetComponentsInChildren<Transform>(); h.bones = Fingers.SelectMany(f => Parts.Select(p => all.First(t => t.name.EndsWith(f + p)))).ToArray(); h.bind = h.bones.Select(b => b.rotation).ToArray(); h.palm = h.bones[3].parent.rotation; h.rest = h.bones.Select(b => b.position).ToArray(); h.aim = new Quaternion[15];
        for (int i = 0; i < 15; i++) { int k = i - i % 3 + Mathf.Min(i % 3, 1); h.aim[i] = Quaternion.LookRotation(h.bones[k + 1].position - h.bones[k].position, Vector3.up); }
        h.Wrist(); h.Arm(skin); g.transform.localScale = new(left ? -1 : 1, 1, 1); return h;
    }

    void Wrist()
    {
        forearm = new GameObject("Forearm").transform; forearm.SetParent(transform, false);
        foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            var m = r.sharedMesh = Instantiate(r.sharedMesh); var bones = r.bones.Append(forearm).ToArray(); var v = m.vertices; var w = m.boneWeights; var toRoot = r.bones[0].localToWorldMatrix * m.bindposes[0];
            m.bindposes = m.bindposes.Append(forearm.worldToLocalMatrix * toRoot).ToArray(); r.bones = bones;
            for (int i = 0; i < v.Length; i++) { float f = Mathf.InverseLerp(.012f, -.012f, toRoot.MultiplyPoint3x4(v[i]).z); if (f > 0) w[i] = new BoneWeight { boneIndex0 = bones.Length - 1, weight0 = f, boneIndex1 = w[i].boneIndex0, weight1 = 1 - f }; }
            m.boneWeights = w;
        }
    }

    const int Around = 16, Mid = 17; const float Lower = .26f;
    static readonly (float s, float w, float h, float dark, int kind)[] Rings = Profile();
    static (float, float, float, float, int)[] Profile()
    {
        var l = new List<(float, float, float, float, int)> { (-.26f, .028f, .022f, .6f, 1), (-.21f, .029f, .023f, .7f, 1), (-.17f, .033f, .028f, .8f, 1), (-.13f, .038f, .034f, .95f, 1), (-.09f, .0415f, .0385f, 1, 1), (-.064f, .037f, .0345f, .45f, 1), (-.073f, .049f, .0465f, 1, 0), (-.070f, .0525f, .050f, 1, 0), (-.061f, .053f, .0505f, 1, 0), (-.054f, .0505f, .048f, 1, 0), (-.051f, .047f, .045f, .66f, 0), (-.047f, .0485f, .0465f, 1, 0) };
        for (int i = 0; i < 15; i++) l.Add((-.0375f + i * .0075f, .049f + .002f * i / 14, .0475f + .003f * i / 14, 1, 0));
        l.AddRange(new[] { (1.15f, .052f, .052f, 1f, 0), (1.32f, .052f, .052f, 1f, 0), (1.5f, .053f, .053f, 1f, 0), (1.7f, .054f, .054f, 1f, 0), (1.86f, .053f, .053f, 1f, 0), (1.96f, .046f, .046f, 1f, 0), (1.995f, .028f, .028f, 1f, 0), (2f, .0005f, .0005f, 1f, 0) }); return l.ToArray();
    }
    static float Ruck(int r, float a) => r < 12 ? 0 : .018f * Mathf.Sin(a * 3 + Rings[r].s * 55) + .016f * Mathf.Sin(a * 2 - Rings[r].s * 83);
    Mesh sleeve; Vector3[] at, facing; float[] ruck; readonly float[] cos = new float[Around + 1], sin = new float[Around + 1]; bool full;

    void Arm(Material skin)
    {
        const int w = Around + 1; int n = Rings.Length * w; at = new Vector3[n]; facing = new Vector3[n]; ruck = new float[n]; var c = new Color[n]; var u = new Vector2[n]; var t = new List<int>();
        for (int i = 0; i < w; i++) { float a = i * Mathf.PI * 2 / Around; cos[i] = Mathf.Cos(a); sin[i] = Mathf.Sin(a); }
        for (int r = 0; r < Rings.Length; r++) for (int i = 0; i < w; i++)
        {
            var ring = Rings[r]; int k = r * w + i; float a = i * Mathf.PI * 2 / Around; ruck[k] = Ruck(r, a); float d = ring.dark * (1 + ruck[k] * 3); c[k] = ring.kind == 1 ? new(.53f * d, .43f * d, .365f * d, 1) : new(.40f * d, .36f * d, .29f * d, 0); u[k] = new(a * .045f, ring.s < 1 ? ring.s : .065f + (ring.s - 1) * .3f);
            if (r < Rings.Length - 1 && i < Around) t.AddRange(new[] { k, k + w, k + 1, k + 1, k + w, k + w + 1 });
        }
        sleeve = new Mesh { name = "Arm" }; sleeve.MarkDynamic(); sleeve.SetVertices(at); sleeve.SetNormals(facing); sleeve.SetColors(c); sleeve.SetUVs(0, u); sleeve.SetTriangles(t, 0, false); sleeve.bounds = new(new(0, 0, -.3f), Vector3.one * 2.4f);
        var g = new GameObject("Arm"); g.transform.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = sleeve; var show = g.AddComponent<MeshRenderer>(); show.sharedMaterial = skin; show.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; Straight();
    }
    public void Bare() => transform.Find("Arm").gameObject.SetActive(false);
    void OnDestroy() { if (sleeve) Destroy(sleeve); }

    void Straight() => Shape(new Vector3(0, .002f, 0) + forearm.localRotation * Vector3.back * (Lower + .2f));

    void Shape(Vector3 shoulder)
    {
        const int w = Around + 1; const float most = 140; Vector3 c = forearm.localRotation * Vector3.back, elbow = new Vector3(0, .002f, 0) + c * Lower, g = shoulder - elbow; float length = Mathf.Max(g.magnitude, .2f); g = g.normalized; if (g == Vector3.zero) g = c;
        float turn = Vector3.Angle(c, g); if (turn > most) { g = Quaternion.AngleAxis(most, Vector3.Cross(c, g)) * c; turn = most; }
        var hinge = Vector3.Cross(c, g); hinge = (hinge + Vector3.ProjectOnPlane(new(.7f, .7f, 0), c) * (Mathf.Max(0, 1 - hinge.magnitude * 4) * .1f)).normalized;
        float flex = turn / most, round = .025f + .045f * flex; Vector3 mid = (c + g).normalized, point = Vector3.Cross(c, hinge).normalized, across = Vector3.Cross(point, c);
        float roll = Mathf.Atan2(across.x, point.x); if (Mathf.Abs(roll) > Mathf.PI * 2 / 3) roll = Mathf.Sign(roll) * (Mathf.PI - Mathf.Abs(roll)) * 2;
        for (int r = 0; r < Rings.Length; r++)
        {
            var ring = Rings[r]; float s = ring.s < 1 ? ring.s : .065f + (length - .065f) * (ring.s - 1); Vector3 p, way;
            if (s <= -round) { p = elbow + c * s; way = c; } else if (s >= round) { p = elbow + g * s; way = g; } else { float k = (s + round) / (2 * round); p = elbow - c * (round * (1 - k) * (1 - k)) + g * (round * k * k); way = (c * (1 - k) + g * k).normalized; }
            Vector3 o = Vector3.Cross(way, hinge).normalized, b = Vector3.Cross(o, way); float spin = Mathf.Clamp01((-s - .03f) / .2f) * roll, cs = Mathf.Cos(spin), sn = Mathf.Sin(spin); Vector3 x = o * cs + b * sn, y = b * cs - o * sn;
            float pinch = .42f * flex * Mathf.Exp(-s * s * 900), gather = r < 12 ? 0 : .0065f * flex * Mathf.Exp(-s * s * 420) * Mathf.Sin(s * 230), bone = r < 12 ? 0 : .012f * flex * Mathf.Exp(-s * s * 2200), room = Vector3.Dot(p - elbow, mid), edge = (r - Mid) * .0004f;
            for (int i = 0; i < w; i++)
            {
                float into = Mathf.Max(0, -cos[i]), off = Mathf.Max(0, cos[i]), size = (1 + ruck[r * w + i]) * (1 - pinch * into), extra = gather * (into * .9f + Mathf.Abs(sin[i]) * .35f) + bone * off * off * off * off * off * off;
                var ray = x * (cos[i] * (ring.w * size + extra)) + y * (sin[i] * (ring.h * size + extra)); float d = Vector3.Dot(ray, mid); if (r < Mid ? room + d > edge : r > Mid && room + d < edge) ray *= (edge - room) / d; at[r * w + i] = p + ray;
            }
        }
        for (int r = 0; r < Rings.Length; r++) for (int i = 0; i < w; i++) { int k = r * w; facing[k + i] = Vector3.Cross(1e4f * (at[Mathf.Min(r + 1, Rings.Length - 1) * w + i] - at[Mathf.Max(r - 1, 0) * w + i]), at[k + (i < Around ? i + 1 : 1)] - at[k + (i > 0 ? i - 1 : Around - 1)]).normalized; }
        sleeve.SetVertices(at); sleeve.SetNormals(facing);
    }

    void Finger(int i, Quaternion q) { var parent = i % 3 == 0 ? palm : now[i - 1]; now[i] = q * Quaternion.Inverse(aim[i]) * bind[i]; bones[i].localRotation = Quaternion.Inverse(parent) * now[i]; }
    readonly Quaternion[] now = new Quaternion[15];

    public bool Track(XRHand hand, Transform space, out Pose wrist)
    {
        if (!hand.GetJoint(XRHandJointID.Wrist).TryGetPose(out wrist)) return false; var back = Quaternion.Inverse(wrist.rotation);
        for (int i = 0; i < 15; i++) { if (hand.GetJoint(Joints[i]).TryGetPose(out var p)) { var q = back * p.rotation; Finger(i, left ? new(q.x, -q.y, -q.z, q.w) : q); } else Finger(i, i % 3 == 0 ? aim[i] : now[i - 1] * Quaternion.Inverse(bind[i - 1]) * aim[i]); }
        wrist = new Pose(space.TransformPoint(wrist.position), space.rotation * wrist.rotation); transform.SetPositionAndRotation(wrist.position, wrist.rotation); return true;
    }

    public void Curl(float c) { for (int i = 0; i < 5; i++) bend[i] = c; Curl(bend); }
    readonly float[] bend = new float[5];
    public void Curl(float[] each) { for (int i = 0; i < 15; i++) { float c = each[i / 3]; Finger(i, (i < 3 ? Quaternion.FromToRotation(aim[i] * Vector3.forward, Vector3.Slerp(aim[i] * Vector3.forward, ThumbShut[i], c)) : Quaternion.Euler((62 + 78 * (i % 3)) * c, 0, 0)) * aim[i]); } }
    static readonly Vector3[] ThumbShut = { new Vector3(-.55f, -.55f, .63f).normalized, new Vector3(-.05f, -.78f, .62f).normalized, new Vector3(.45f, -.12f, .88f).normalized };

    public const float Sword = 40, Tool = 56; static Quaternion OnHandle(float slant) => Quaternion.LookRotation(new Vector3(Mathf.Cos(slant * Mathf.Deg2Rad), Mathf.Sin(slant * Mathf.Deg2Rad), 0), Vector3.back);
    static Quaternion Handle(bool left, float slant) { var q = OnHandle(slant); return left ? new Quaternion(0, 1, 0, 0) * new Quaternion(q.x, -q.y, -q.z, q.w) : q; }
    public static Quaternion ForSword(Quaternion sword, bool left = false, float slant = Sword) => sword * Handle(left, slant);
    public static Quaternion ToSword(Quaternion hand, bool left = false, float slant = Sword) => hand * Quaternion.Inverse(Handle(left, slant));

    public void Wrap(float thick, float slant = Sword)
    {
        int mm = Mathf.RoundToInt(thick * 1000), key = mm * 100 + (int)slant; if (!wraps.TryGetValue(key, out var q)) wraps[key] = q = Close(mm * .001f, slant); for (int i = 0; i < 15; i++) Finger(i, q[i]);
    }
    readonly System.Collections.Generic.Dictionary<int, Quaternion[]> wraps = new(); Vector3[] rest;
    Quaternion[] Close(float thick, float slant)
    {
        var q = new Quaternion[15]; Vector3 along = Quaternion.Inverse(OnHandle(slant)) * Vector3.up, mid = new(0, -.017f - thick, Palm.z), a = mid - along * .12f, b = mid + along * .12f;
        for (int f = 1; f < 5; f++)
        {
            var p = rest[f * 3]; float turn = 0, skin = thick + (f == 4 ? .008f : .0095f); for (int j = 0; j < 3; j++) { int i = f * 3 + j; float len = j < 2 ? (rest[i + 1] - rest[i]).magnitude : .026f, most = turn + (j == 0 ? 95 : j == 1 ? 112 : 85); Vector3 To(float t) => p + Quaternion.Euler(t, 0, 0) * aim[i] * Vector3.forward * len; float Gap(float t) { float k = PlayerBody.Closest(p, To(t), a, b, out var on); return k; }
                float was = Gap(turn); for (; turn < most; turn += 1.5f) { float next = Gap(turn + 1.5f); if (next < skin && next < was) break; was = next; } q[i] = Quaternion.Euler(turn, 0, 0) * aim[i]; p = To(turn); }
        }
        var front = Vector3.ProjectOnPlane(Vector3.forward, along).normalized; var at = rest[0]; for (int j = 0; j < 3; j++) { float phi = (j == 0 ? 38 : j == 1 ? 98 : 158) * Mathf.Deg2Rad, far = thick + .0115f; var to = mid + along * (j == 0 ? .042f : .049f) + (-front * Mathf.Cos(phi) + Vector3.down * Mathf.Sin(phi)) * far; var way = (to - at).normalized; q[j] = Quaternion.FromToRotation(aim[j] * Vector3.forward, way) * aim[j]; at += way * (j < 2 ? (rest[j + 1] - rest[j]).magnitude : .03f); }
        return q;
    }

    public void Grip(Vector3 at, Quaternion sword, Vector3 elbow, float thick = .015f)
    {
        var hand = ForSword(sword, left); transform.SetPositionAndRotation(at - hand * (left ? Vector3.Scale(Palm, new(-1, 1, 1)) : Palm), hand); Wrap(thick);
        Forearm(elbow);
    }

    public void Forearm(Vector3 elbow)
    {
        var to = Quaternion.Inverse(transform.rotation) * (transform.position - elbow); if (left) to.x = -to.x; var d = new Vector2(to.x, to.y); float swing = Mathf.Atan2(d.magnitude, to.z) * Mathf.Rad2Deg; d = d.normalized * swing;
        forearm.localRotation = Quaternion.AngleAxis(swing / Mathf.Max(1, new Vector2(d.x / (d.x < 0 ? 75 : 65), d.y / 85).magnitude), new(-d.y, d.x, 0)); if (!full) Straight();
    }

    public void Upper(Vector3 shoulder) { full = true; Shape(transform.InverseTransformPoint(shoulder)); }

    public void Place(Vector3 palm, Quaternion turn, float[] curl) { transform.SetPositionAndRotation(palm - turn * (left ? Vector3.Scale(Palm, new(-1, 1, 1)) : Palm), turn); Curl(curl); }

    public void Points(Vector3[] to)
    {
        var tr = transform; to[0] = tr.position; to[1] = tr.TransformPoint(Palm); int k = 2;
        for (int f = 0; f < 5; f++) { Transform a = bones[f * 3], b = bones[f * 3 + 1], c = bones[f * 3 + 2]; if (f > 0) to[k++] = Vector3.Lerp(tr.position, a.position, .35f); to[k++] = a.position; to[k++] = b.position; to[k++] = c.position; to[k++] = c.position + (c.position - b.position) * .9f; }
    }
    public static readonly Vector3 Palm = new(0, -.033f, .066f);
}
