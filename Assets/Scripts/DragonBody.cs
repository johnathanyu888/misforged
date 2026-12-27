using System.Collections.Generic;
using UnityEngine;

public class DragonBody
{
    public struct Spring
    {
        public float x, v;
        public void To(float goal, float hz, float damp, float dt) { float w = hz * 6.283f; int n = Mathf.Clamp(Mathf.CeilToInt(dt * 180), 1, 9); dt /= n; for (int i = 0; i < n; i++) { v += ((goal - x) * w * w - 2 * damp * w * v) * dt; x += v * dt; } }
    }
    public struct Spring3
    {
        public Vector3 x, v;
        public void To(Vector3 goal, float hz, float damp, float dt) { float w = hz * 6.283f; int n = Mathf.Clamp(Mathf.CeilToInt(dt * 180), 1, 9); dt /= n; for (int i = 0; i < n; i++) { v += ((goal - x) * (w * w) - v * (2 * damp * w)) * dt; x += v * dt; } }
    }
    public enum Mode { Down, Step, Free }
    public struct Leg { public Mode mode; public Vector3 at, from, to, bow; public float t, last, high, turn; public int hip, knee, ankle, toe; public bool fore; public float side; }

    class Kit { public Mesh mesh; public string[] name; public int[] up; public Vector3[] p; public Quaternion[] q; public int old; }
    static readonly Dictionary<Mesh, Kit> made = new();
    static readonly Vector3[] Tips = { new(5.2f, 4.9f, -.55f), new(4.7f, 3.5f, -1.7f), new(3.55f, 2.55f, -2.35f), new(2, 2, -2.35f) };
    static readonly Vector3 Root = new(.5f, 2.15f, -1), Toe0 = new(.68f, .06f, .98f), Toe1 = new(.74f, .06f, -1.18f), Eye0 = new(.222f, 4.109f, 3.261f), Chin = new(0, 3.55f, 3.72f), Nose = new(0, 3.93f, 3.87f), Spade = new(0, .5f, -6.45f), Brow = new(0, -.166f, .986f), Crown = new(0, .986f, .166f);
    const float Sole = .06f;

    static Vector3 Side(Vector3 v, float s) => new(v.x * s, v.y, v.z);
    static Vector3 Bend(Vector3 a, Vector3 m, Vector3 e, float u) => a * ((1 - u) * (1 - u)) + (m * 2 - (a + e) * .5f) * (2 * u * (1 - u)) + e * (u * u);
    static float Smooth(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }

    static readonly int[] who = new int[12]; static readonly float[] share = new float[12]; static int many;
    static void Give(int bone, float w) { if (w <= .001f) return; for (int i = 0; i < many; i++) if (who[i] == bone) { share[i] += w; return; } who[many] = bone; share[many++] = w; }
    static void Give(in BoneWeight b, float k) { Give(b.boneIndex0, b.weight0 * k); Give(b.boneIndex1, b.weight1 * k); Give(b.boneIndex2, b.weight2 * k); Give(b.boneIndex3, b.weight3 * k); }
    static BoneWeight Settle()
    {
        for (int i = 0; i < many; i++) for (int k = i + 1; k < many; k++) if (share[k] > share[i]) { (share[i], share[k]) = (share[k], share[i]); (who[i], who[k]) = (who[k], who[i]); }
        for (int i = many; i < 4; i++) { who[i] = 0; share[i] = 0; } float all = share[0] + share[1] + share[2] + share[3]; many = 0;
        return new BoneWeight { boneIndex0 = who[0], weight0 = share[0] / all, boneIndex1 = who[1], weight1 = share[1] / all, boneIndex2 = who[2], weight2 = share[2] / all, boneIndex3 = who[3], weight3 = share[3] / all };
    }

    static Kit Split(Mesh from, Transform[] bones, Matrix4x4 to)
    {
        var name = new List<string>(); var up = new List<int>(); var p = new List<Vector3>(); var q = new List<Quaternion>(); var bind = new List<Matrix4x4>(from.bindposes); int old = bones.Length;
        for (int i = 0; i < old; i++) { var m = to * bind[i].inverse; name.Add(bones[i].name); up.Add(System.Array.IndexOf(bones, bones[i].parent)); p.Add(m.GetColumn(3)); q.Add(m.rotation); }
        int B(string n) => name.IndexOf(n);
        int Add(string n, int on, Vector3 at) { name.Add(n); up.Add(on); p.Add(at); q.Add(Quaternion.identity); bind.Add(Matrix4x4.TRS(at, Quaternion.identity, Vector3.one).inverse * to); return name.Count - 1; }

        int chest = B("Chest"), spine = B("Spine"), hips = B("Hips"), head = B("Head"), jaw = B("Jaw"), last = B("Tail6"); int[] arm = new int[2], fore = new int[2], hand = new int[2]; var finger = new int[2, 4, 2]; var skin = new int[2, 4]; var toe = new int[4, 3];
        int ribs = Add("Ribs", chest, new(0, 1.85f, .35f)), throat = Add("Throat", B("Neck3"), p[B("Neck3")]), tongue = Add("Tongue", jaw, new(0, 3.95f, 3.06f)), tip = Add("TailTip", last, new(0, .5f, -5.6f)); int[] eye = { Add("RightEye", head, Eye0), Add("LeftEye", head, Side(Eye0, -1)) };
        var node = new List<(Vector3 at, int side, int panel, float u, float t)>(); var curve = new Vector3[4, 11];
        for (int s = 0; s < 2; s++)
        {
            string n = s == 0 ? "Right" : "Left"; float x = s == 0 ? 1 : -1; arm[s] = B(n + "WingArm"); fore[s] = B(n + "WingFore"); hand[s] = B(n + "WingTip"); Vector3 a0 = Side(p[arm[s]], x), a1 = Side(p[fore[s]], x), a2 = Side(p[hand[s]], x); var mid = new Vector3[4]; for (int i = 0; i < 4; i++) mid[i] = Vector3.Lerp(a2, Tips[i], .5f) + Vector3.up * (.22f - .06f * i);
            for (int i = 0; i < 4; i++) { finger[s, i, 0] = Add(n + "WingFinger" + i, hand[s], Side(a2, x)); finger[s, i, 1] = Add(n + "WingEnd" + i, finger[s, i, 0], Side(mid[i], x)); }
            void Sheet(int panel, Vector3 p0, Vector3 p1, Vector3 e0, Vector3 e1, Vector3 m0, Vector3 m1, int rows)
            {
                for (int i = 0; i <= rows; i++) for (int w = 0; w < 5; w++) { float u = (float)i / rows, t = w / 4f, hang = Mathf.Sin(Mathf.PI * t); var c = Vector3.Lerp(Bend(p0, m0, e0, u), Bend(p1, m1, e1, u), t); c += (a2 - c) * (.16f * hang * u) + Vector3.down * (.12f * hang * u); node.Add((Side(c, x), s, panel, u, t)); }
            }
            for (int i = 0; i < 3; i++) Sheet(i, a2, a2, Tips[i], Tips[i + 1], mid[i], mid[i + 1], 5);
            Sheet(3, a2, a0, Tips[3], Root, mid[3], (a0 + Root) / 2, 5); Sheet(4, a2, a0, Vector3.Lerp(a1, a2, .02f), Vector3.Lerp(a1, a0, .02f), Vector3.Lerp(a2, a1, .5f), Vector3.Lerp(a0, a1, .5f), 2);
            for (int i = 0; i < 4; i++) { var c = Vector3.Lerp(Bend(a2, mid[i], Tips[i], .6f), i < 3 ? Bend(a2, mid[i + 1], Tips[i + 1], .6f) : Bend(a0, (a0 + Root) / 2, Root, .6f), .5f); skin[s, i] = Add(n + "WingSkin" + i, hand[s], Side(c, x)); for (int k = 0; k < 11; k++) curve[i, k] = Bend(a2, mid[i], Tips[i], k / 10f); }
            for (int l = 0; l < 2; l++) { var t = l == 0 ? Toe0 : Toe1; for (int k = 0; k < 3; k++) toe[l * 2 + s, k] = Add($"{n}{(l == 0 ? "Fore" : "Hind")}Claw{k}", B(n + (l == 0 ? "ForeFoot" : "HindFoot")), new(x * t.x + (k - 1) * .07f, .09f, t.z)); }
        }
        var foot = new[] { B("RightForeFoot"), B("LeftForeFoot"), B("RightHindFoot"), B("LeftHindFoot") }; int neck1 = B("Neck1"), neck4 = B("Neck4"); var V = from.vertices; var W = from.boneWeights; var C = from.colors; var way = new Vector3(0, -.439f, .899f); var over = new Vector3(0, .899f, .439f); var under = new Vector3(0, 3.95f, 2.97f);
        for (int i = 0; i < V.Length; i++)
        {
            var v = to.MultiplyPoint3x4(V[i]); var w = W[i]; int b = w.boneIndex0, s = v.x > 0 ? 0 : 1; float flat = Mathf.Abs(v.x), lit = C.Length > 0 ? C[i].a : 0; bool rigid = w.weight0 > .99f; many = 0; bool wing = b == arm[s] || b == fore[s] || b == hand[s];
            if (lit > .4f && lit < .6f)
            {
                int o = up[b], child = -1; for (int k = 0; k < old; k++) if (up[k] == b && (name[k].StartsWith("Tail") || name[k].StartsWith("Neck") || k == spine || k == chest || k == head) && !(b == hips && name[k] == "Tail1")) child = k; if (b == hips && v.z < p[hips].z + .1f) o = B("Tail1"); if (b == B("Tail1") && v.z > -1.1f) o = hips; var near = child >= 0 && (p[child] - v).sqrMagnitude < (p[b] - v).sqrMagnitude ? child : o; var axis = near == child ? p[child] : p[b];
                Give(w, .5f); Give(near >= 0 ? near : b, .5f); W[i] = Settle(); V[i] = to.inverse.MultiplyPoint3x4(Vector3.Lerp(v, axis, .32f)); continue;
            }
            if (rigid && (wing || b == chest && v.y > 2) || !rigid && flat > .6f && lit < .01f)
            {
                int best = -1; float near = .0009f; for (int k = 0; k < node.Count; k++) { if (node[k].side != s) continue; float d = (node[k].at - v).sqrMagnitude; if (d < near) { near = d; best = k; } }
                if (best >= 0)
                {
                    var (_, _, panel, u, t) = node[best]; float end = Smooth(.25f, .75f, u);
                    if (panel == 4) { Give(fore[s], 1 - t); Give(arm[s], t); }
                    else
                    {
                        float hold = panel == 3 ? Mathf.Clamp01(u * 5) : 1, hump = 4 * t * (1 - t) * Mathf.Min(1, u * 1.6f) * .7f, rest = (1 - hump) * hold; if (hold < 1) { Give(fore[s], (1 - t) * (1 - hold)); Give(arm[s], t * (1 - hold)); }
                        Give(finger[s, panel, 0], (1 - t) * (1 - end) * rest); Give(finger[s, panel, 1], (1 - t) * end * rest); Give(panel < 3 ? finger[s, panel + 1, 0] : chest, t * (1 - end) * rest); Give(panel < 3 ? finger[s, panel + 1, 1] : spine, t * end * rest); Give(skin[s, panel], hump * hold);
                    }
                    W[i] = Settle(); continue;
                }
                if (!rigid || b == fore[s])
                {
                    int f = 0; float most = .08f, u = 0; var m = Side(v, s == 0 ? 1 : -1); for (int k = 0; k < 4; k++) for (int c = 0; c < 10; c++) { Vector3 a = curve[k, c], d = curve[k, c + 1] - a; float t = Mathf.Clamp01(Vector3.Dot(m - a, d) / d.sqrMagnitude), far = (m - a - d * t).magnitude; if (far < most) { most = far; f = k; u = (c + t) / 10; } }
                    if (u > .08f) { float end = Smooth(.35f, .65f, u); Give(finger[s, f, 0], 1 - end); Give(finger[s, f, 1], end); W[i] = Settle(); continue; }
                }
                if (b == hand[s]) { int f = 0, at = 0; float most = 9; var m = Side(v, s == 0 ? 1 : -1); for (int k = 0; k < 4; k++) for (int c = 0; c < 11; c++) { float d = (curve[k, c] - m).sqrMagnitude; if (d < most) { most = d; f = k; at = c; } } if (at > 0) { float end = Smooth(.35f, .65f, at / 10f); Give(finger[s, f, 0], 1 - end); Give(finger[s, f, 1], end); W[i] = Settle(); continue; } }
            }
            int step = System.Array.IndexOf(foot, b);
            if (step >= 0)
            {
                var t = Side(step < 2 ? Toe0 : Toe1, step % 2 == 0 ? 1 : -1); int k = 0; float most = 9, far = 0; for (int c = 0; c < 3; c++) { var dir = new Vector3((c - 1) * .42f, 0, 1).normalized; var on = v - new Vector3(t.x + (c - 1) * .07f, 0, t.z); on.y = 0; float a = Vector3.Dot(on, dir), off = (on - dir * a).magnitude; if (off < most) { most = off; k = c; far = a; } }
                float w1 = Smooth(0, .12f, far); if (w1 > 0) { Give(w, 1 - w1); Give(toe[step, k], w1); W[i] = Settle(); } continue;
            }
            if (b == head && lit > .3f && flat > .1f && (v - Side(Eye0, s == 0 ? 1 : -1)).sqrMagnitude < .009f) { Give(eye[s], 1); W[i] = Settle(); continue; }
            if (b == jaw && lit > .01f && lit < .2f) { Give(tongue, 1); W[i] = Settle(); continue; }
            if (b == last && v.z < -5.52f) { float k = Smooth(-5.52f, -5.68f, v.z); Give(w, 1 - k); Give(tip, k); W[i] = Settle(); continue; }
            if (b == hips || b == spine || b == chest) { float k = .75f * Mathf.Exp(-(v.z - .35f) * (v.z - .35f) / .4f) * Mathf.Clamp01((2.75f - v.y) / .7f) * Mathf.Clamp01((v.y - .9f) * 3); if (k > .02f) { Give(w, 1 - k); Give(ribs, k); W[i] = Settle(); } continue; }
            if (b >= neck1 && b <= neck4) { float k = .8f * Mathf.Exp(-(v - p[throat]).sqrMagnitude / .16f); if (k > .02f) { Give(w, 1 - k); Give(throat, k); W[i] = Settle(); } }
        }
        var mesh = Object.Instantiate(from); mesh.name = from.name; mesh.vertices = V; mesh.bindposes = bind.ToArray(); mesh.boneWeights = W; return new Kit { mesh = mesh, name = name.ToArray(), up = up.ToArray(), p = p.ToArray(), q = q.ToArray(), old = old };
    }

    public Vector3 place, head, look; public float yaw, floor; public readonly Leg[] legs = new Leg[4]; public readonly Vector3[] tail = new Vector3[8]; public System.Action<int, Vector3, float> Landed;
    public float high = -.16f, lean, sway, pitch, roll, twist, curl, quick = 1.6f, stiff = 1.3f, limp, shiver, gulp, shut, lick, fast = 1, spread = 0;
    public float fold = .9f, flare, raise, beat, pace = 1.2f, whip, lift, wag = 9, tense = 1; public float jaw;
    public Spring sHigh, sLean, sSway, sPitch, sRoll, sTwist, sFold, sFlare, sRaise, sBeat, sWhip, sLift; public Spring3 sHead;
    readonly Transform[] bone; readonly Vector3[] p, X; readonly Quaternion[] q, D; readonly int[] up; readonly Vector3[] N = new Vector3[5], T = new Vector3[8], tv = new Vector3[8]; readonly float[] nl = new float[4], tl = new float[7];
    readonly int hips, spine, chest, skull, jawbone, ribs, throat, tongue; readonly int[] neck = new int[4], tails = new int[7], eye = new int[2], arm = new int[2], fore = new int[2], hand = new int[2]; readonly int[,,] finger = new int[2, 4, 2]; readonly int[,] skin = new int[2, 4], toe = new int[4, 3]; readonly Spring3[] tip = new Spring3[8]; readonly Spring[] sail = new Spring[8]; readonly Vector3[] was = new Vector3[8];
    public float track; float supple = Tuning.NeckBend; readonly float size; Spring sAimSpine, sAimChest, sAimNeck; float breath, wave, stroke, lastYaw, turning; bool ready; Quaternion gaze = Quaternion.identity; Vector3 lastPlace, moving; readonly float[] twists = new float[8];

    public DragonBody(SkinnedMeshRenderer skinned, Transform root)
    {
        var from = skinned.sharedMesh; var bones = skinned.bones; if (!made.TryGetValue(from, out var k) || !k.mesh) made[from] = k = Split(from, bones, root.worldToLocalMatrix * skinned.transform.localToWorldMatrix);
        p = k.p; q = k.q; up = k.up; int n = p.Length; X = new Vector3[n]; D = new Quaternion[n]; bone = new Transform[n]; for (int i = 0; i < k.old; i++) bone[i] = bones[i];
        for (int i = k.old; i < n; i++) { var t = bone[i] = new GameObject(k.name[i]).transform; t.SetParent(bone[up[i]], false); t.SetPositionAndRotation(root.TransformPoint(p[i]), root.rotation); }
        skinned.bones = bone; skinned.sharedMesh = k.mesh; skinned.quality = SkinQuality.Bone4; int B(string s) => System.Array.IndexOf(k.name, s);
        hips = B("Hips"); spine = B("Spine"); chest = B("Chest"); skull = B("Head"); jawbone = B("Jaw"); ribs = B("Ribs"); throat = B("Throat"); tongue = B("Tongue"); for (int i = 0; i < 4; i++) neck[i] = B("Neck" + (i + 1)); for (int i = 0; i < 6; i++) tails[i] = B("Tail" + (i + 1)); tails[6] = B("TailTip"); eye[0] = B("RightEye"); eye[1] = B("LeftEye");
        for (int i = 0; i < 4; i++) nl[i] = ((i < 3 ? p[neck[i + 1]] : p[skull]) - p[neck[i]]).magnitude; for (int i = 0; i < 7; i++) tl[i] = ((i < 6 ? p[tails[i + 1]] : Spade) - p[tails[i]]).magnitude;
        for (int s = 0; s < 2; s++) { string w = s == 0 ? "Right" : "Left"; arm[s] = B(w + "WingArm"); fore[s] = B(w + "WingFore"); hand[s] = B(w + "WingTip"); for (int i = 0; i < 4; i++) { finger[s, i, 0] = B(w + "WingFinger" + i); finger[s, i, 1] = B(w + "WingEnd" + i); skin[s, i] = B(w + "WingSkin" + i); } }
        for (int i = 0; i < 4; i++) { string w = (i % 2 == 0 ? "Right" : "Left") + (i < 2 ? "Fore" : "Hind"); for (int c = 0; c < 3; c++) toe[i, c] = B(w + "Claw" + c); legs[i] = new Leg { hip = B(w + "Upper"), knee = B(w + "Lower"), ankle = B(w + "Foot"), toe = toe[i, 1], fore = i < 2, side = i % 2 == 0 ? 1 : -1, mode = Mode.Free }; }
        yaw = root.eulerAngles.y; place = lastPlace = root.position / root.lossyScale.y; size = root.lossyScale.y; lastYaw = yaw; head = At(0, 3.3f, 2.6f); look = At(0, 2, 8); for (int i = 0; i < 4; i++) legs[i].at = legs[i].to = Home(i); sHigh.x = high; sFold.x = fold; Solve(1 / 90f);
    }

    Quaternion Facing => Quaternion.Euler(0, yaw, 0);
    public Vector3 At(float x, float y, float z) => place + Facing * new Vector3(x, y, z);
    public Vector3 Home(int i) => At((i < 2 ? .62f : .70f) * legs[i].side * (1 + spread), Sole, i < 2 ? .98f : -1.18f);
    public bool Planted(int i) => legs[i].mode == Mode.Down;
    public Vector3 Toe(int i) => bone[toe[i, 1]].position / size - Vector3.up * (.09f - Sole);
    public Vector3 Claw(int i, int k) { var a = new Vector3((k - 1) * .42f, 0, 1).normalized; int b = toe[i, k]; return X[b] + D[b] * (a * .54f + Vector3.down * .075f); }
    public Vector3 Snout => X[skull] + D[skull] * (Nose - p[skull]); public Vector3 ChinAt => X[jawbone] + D[jawbone] * (Chin - p[jawbone]); public Vector3 TailEnd => T[7]; public Vector3 FingerEnd(int s, int i) => tip[s * 4 + i].x;
    public Vector3 Face => D[skull] * Brow; public Vector3 Mouth => X[skull] + D[skull] * Brow * .5f; public Vector3 NeckBase => X[neck[0]]; public Vector3 HeadPoint => X[skull]; public Vector3 Flesh(int i) => i switch { 0 => X[hips], 1 => X[spine], 2 => X[chest], _ => X[neck[0]] }; public Vector3 FaceLocal => Quaternion.Inverse(q[skull]) * Brow; public Transform this[string n] => System.Array.Find(bone, t => t.name == n);
    public float Gap(Vector3 eye) { float d = 99; for (int i = 0; i < 3; i++) { Vector3 a = Flesh(i), b = Flesh(i + 1); a.y = b.y = eye.y = 0; var u = b - a; float t = Mathf.Clamp01(Vector3.Dot(eye - a, u) / Mathf.Max(u.sqrMagnitude, 1e-5f)); d = Mathf.Min(d, (eye - a - u * t).magnitude - (i == 2 ? Mathf.Lerp(.62f, .46f, t) : .62f)); } return d; }

    public void Step(int i, Vector3 to, float last, float high, float wait = 0) { ref var l = ref legs[i]; l.mode = Mode.Step; l.from = l.at; l.to = to; l.last = last; l.high = high; l.t = -wait / last; }
    public void Lift(int i, Vector3 to) { ref var l = ref legs[i]; l.mode = Mode.Free; l.to = to; }
    public void Fly() { for (int i = 0; i < 4; i++) Lift(i, Home(i) + Facing * new Vector3(0, legs[i].fore ? .22f : .05f, legs[i].fore ? .05f : -.25f)); }
    public void Land(float much) { for (int i = 0; i < 4; i++) { ref var l = ref legs[i]; l.at.y = floor + Sole; l.mode = Mode.Down; l.turn = yaw; Landed?.Invoke(i, l.at, much); } }
    public bool Stepping { get { for (int i = 0; i < 4; i++) if (legs[i].mode == Mode.Step) return true; return false; } }

    public void Walk(float dt)
    {
        moving = Vector3.Lerp(moving, (place - lastPlace) / Mathf.Max(dt, .001f), 1 - Mathf.Exp(-dt * 14)); turning = Mathf.Lerp(turning, Mathf.DeltaAngle(lastYaw, yaw) / Mathf.Max(dt, .001f), 1 - Mathf.Exp(-dt * 14)); var move = place - lastPlace; lastPlace = place; lastYaw = yaw; float speed = new Vector2(moving.x, moving.z).magnitude + Mathf.Abs(turning) * .02f;
        int busy = -1; for (int i = 0; i < 4; i++) if (legs[i].mode == Mode.Step) busy = i is 0 or 3 ? 0 : 1; float last = Mathf.Lerp(.46f, .22f, Mathf.InverseLerp(.4f, 3.2f, speed)); Vector3 flat = new(moving.x, 0, moving.z);
        Vector3 Next(int i) { var h = Home(i); var arm = h - place; arm.y = 0; return h + (flat + Vector3.Cross(Vector3.up, arm) * (turning * Mathf.Deg2Rad)) * (last * 1.05f); }
        if (busy < 0)
        {
            float most = 0; int first = -1; for (int i = 0; i < 4; i++) if (legs[i].mode == Mode.Down) { var off = legs[i].at - Home(i); off.y = 0; float e = off.magnitude + Mathf.Abs(Mathf.DeltaAngle(legs[i].turn, yaw)) * .005f; if (e > most) { most = e; first = i; } }
            if (first >= 0 && most > (speed > .15f ? .17f : .11f)) { int pair = 3 - first; Step(first, Next(first), last, .16f + .05f * Mathf.Min(speed, 2)); if (legs[pair].mode == Mode.Down) { var off = legs[pair].at - Home(pair); off.y = 0; if (off.magnitude > .05f) Step(pair, Next(pair), last, .14f + .05f * Mathf.Min(speed, 2), .07f); } }
        }
        for (int i = 0; i < 4; i++)
        {
            ref var l = ref legs[i];
            if (l.mode == Mode.Free) { l.at = Vector3.Lerp(l.at + move, l.to, 1 - Mathf.Exp(-dt * 26)); l.turn = Mathf.MoveTowardsAngle(l.turn, yaw, dt * 400); continue; }
            if (l.mode != Mode.Step) continue; l.t += dt / l.last; if (l.t < .55f) { var to = Next(i); l.to = l.t < 0 ? to : Vector3.Lerp(l.to, to, .5f); } if (l.t <= 0) continue;
            if (l.t >= 1) { l.at = new(l.to.x, floor + Sole, l.to.z); l.mode = Mode.Down; l.turn = yaw; float much = l.high * 2.2f; sHigh.v -= .30f * much; sRoll.v -= l.side * 14 * much; sPitch.v += (l.fore ? -9 : 7) * much; Landed?.Invoke(i, l.at, much); continue; }
            float k = l.t * l.t * (3 - 2 * l.t); l.at = Vector3.Lerp(l.from, l.to, k); l.at.y = Mathf.Lerp(l.from.y, floor + Sole, k) + Mathf.Sin(Mathf.PI * Mathf.Pow(l.t, .8f)) * l.high; l.turn = Mathf.LerpAngle(l.turn, yaw, k * .5f);
        }
    }

    static Quaternion Turn(Vector3 a, Vector3 b) => Quaternion.FromToRotation(a, b);
    void Follow(int i) { int u = up[i]; D[i] = D[u]; X[i] = X[u] + D[u] * (p[i] - p[u]); }
    void Spot(int i) { int u = up[i]; X[i] = X[u] + D[u] * (p[i] - p[u]); }

    public void Solve(float dt)
    {
        var R = Facing; float t = Time.time; breath += dt * fast * .24f; float air = Mathf.Sin(breath * 6.283f), deep = .6f + .5f * Mathf.Min(fast, 2.5f); wave += dt * tense;
        sHigh.To(high, 2.1f, .45f, dt); sLean.To(lean, 2.3f, .7f, dt); sSway.To(sway, 1.5f, .65f, dt); sPitch.To(pitch, 1.9f, .6f, dt); sRoll.To(roll, 1.7f, .5f, dt); sTwist.To(twist + Mathf.Clamp(turning * .16f, -16, 16), 1.8f, .6f, dt);
        for (int i = 0; i < 8; i++) twists[i] = shiver * Mathf.Sin(t * 27 - i * .95f) * (5 + i * 1.6f);
        float y = Mathf.Max(sHigh.x + air * .012f * deep, -1.35f), pit = sPitch.x + air * .5f * deep, rol = sRoll.x, tw = sTwist.x; var see = Quaternion.Inverse(R) * (look - place - R * p[chest]); float aside = Mathf.Clamp(Mathf.Atan2(see.x, see.z) * Mathf.Rad2Deg, -85, 85) * (1 - Mathf.Clamp01(limp)); sAimSpine.To(aside * Tuning.AimSpine, .8f, 1, dt); sAimChest.To(aside * Tuning.AimChest, 1.1f, 1, dt); sAimNeck.To(aside * (Tuning.AimNeckLow + Tuning.AimNeckHigh) * track, 1.7f, 1, dt); X[hips] = place + R * (p[hips] + new Vector3(sSway.x, y, sLean.x)); D[hips] = R * Quaternion.Euler(-pit * .7f, -tw * .35f, rol + twists[2]); X[spine] = X[hips] + D[hips] * (p[spine] - p[hips]); D[spine] = R * Quaternion.Euler(-pit * .9f, tw * .3f + sAimSpine.x, rol * .85f + twists[1]); X[chest] = X[spine] + D[spine] * (p[chest] - p[spine]); D[chest] = R * Quaternion.Euler(-pit * 1.1f, tw + sAimSpine.x + sAimChest.x, rol * .7f + twists[0]);
        for (int pass = 0; pass < 2; pass++) for (int i = 0; i < 4; i++) { ref var l = ref legs[i]; if (l.mode != Mode.Down) continue; int o = up[l.hip]; var h = X[o] + D[o] * (p[l.hip] - p[o]); var low = l.at + Quaternion.Euler(0, l.turn, 0) * new Vector3(0, .30f, l.fore ? -.12f : -.10f); var to = low - h; float much = to.magnitude - (Long(l) - .02f); if (much > 0) { to = to.normalized * much; X[hips] += to; X[spine] += to; X[chest] += to; } }
        for (int i = 0; i < 4; i++) Reach(ref legs[i], i, dt);
        Spot(ribs); D[ribs] = D[chest]; Spine(dt, R, air * deep); Whip(dt, R); for (int s = 0; s < 2; s++) Wing(s, dt);
        for (int i = 0; i < bone.Length; i++) bone[i].SetPositionAndRotation(X[i] * size, D[i] * q[i]);
        float swell = 1 + air * .035f * deep + gulp * .07f; bone[ribs].localScale = new(swell, 1 + (swell - 1) * .8f, 1); float g = 1 + gulp * .42f + air * .02f; bone[throat].localScale = new(g, g, 1 + gulp * .15f); shut = Mathf.Clamp01(shut); var lid = new Vector3(1 - .25f * shut, 1 - .94f * shut, 1); bone[eye[0]].localScale = lid; bone[eye[1]].localScale = lid; ready = true;
    }
    float Long(in Leg l) => (p[l.knee] - p[l.hip]).magnitude + (p[l.ankle] - p[l.knee]).magnitude;

    void Reach(ref Leg l, int i, float dt)
    {
        Follow(l.hip); int o = up[l.hip]; var h = X[l.hip]; var rest = Side(l.fore ? Toe0 : Toe1, l.side); var bone0 = p[l.ankle] - rest; float a = (p[l.knee] - p[l.hip]).magnitude, b = (p[l.ankle] - p[l.knee]).magnitude, most = (a + b) * .992f; bool air = l.mode == Mode.Free; var turn = Quaternion.Euler(0, l.turn, 0); var at = l.at;
        float tip = l.mode == Mode.Step && l.t > 0 ? Mathf.Sin(Mathf.PI * l.t) * 34 : air ? 12 + 20 * curl : 0; Vector3 Ankle(float deg) => at + turn * (Quaternion.Euler(deg, 0, 0) * bone0); var k = Ankle(tip);
        if ((k - h).magnitude > most) { float lo = tip, hi = 78; for (int n = 0; n < 7; n++) { float m = (lo + hi) / 2; if ((Ankle(m) - h).magnitude > most) lo = m; else hi = m; } tip = hi; k = Ankle(tip); }
        var to = k - h; float d = Mathf.Clamp(to.magnitude, Mathf.Abs(a - b) + .12f, most); var way = to.normalized; k = h + way * d; var old = p[l.ankle] - p[l.hip]; var bow = p[l.knee] - p[l.hip]; bow -= old * (Vector3.Dot(bow, old) / old.sqrMagnitude); var out0 = D[o] * bow.normalized; if (limp > 0) out0 = Vector3.Slerp(out0, (D[o] * new Vector3(l.side, .55f, l.fore ? -.5f : .5f)).normalized, limp * .7f); var face = Quaternion.Euler(0, yaw, 0); l.bow = l.bow == Vector3.zero ? Quaternion.Inverse(face) * out0 : Vector3.Slerp(l.bow, Quaternion.Inverse(face) * out0, 1 - Mathf.Exp(-dt * 14)); out0 = face * l.bow; out0 = (out0 - way * Vector3.Dot(out0, way)).normalized;
        float c = (d * d + a * a - b * b) / (2 * d); var knee = h + way * c + out0 * Mathf.Sqrt(Mathf.Max(0, a * a - c * c)); if (knee.y < floor + .14f) knee.y = floor + .14f; D[l.hip] = Turn(D[o] * (p[l.knee] - p[l.hip]), knee - h) * D[o]; X[l.knee] = h + D[l.hip] * (p[l.knee] - p[l.hip]); D[l.knee] = Turn(D[l.hip] * (p[l.ankle] - p[l.knee]), k - X[l.knee]) * D[l.hip]; X[l.ankle] = k;
        D[l.ankle] = Turn(turn * bone0, X[l.ankle] - l.at) * turn; float clear = Mathf.Clamp01((at.y - floor - Sole) / .45f), press = l.mode == Mode.Down ? 1 : 0, bend = air ? 18 + 26 * curl : l.mode == Mode.Step && l.t > 0 ? Mathf.Sin(Mathf.PI * l.t) * 30 : 0;
        for (int n = 0; n < 3; n++) { int e = toe[i, n]; X[e] = X[l.ankle] + D[l.ankle] * (p[e] - p[l.ankle]); D[e] = Quaternion.Slerp(turn, air ? D[l.ankle] : turn, clear) * Quaternion.Euler(bend * clear, (n - 1) * (press * 9 - bend * .3f), 0); }
    }

    void Spine(float dt, Quaternion R, float air)
    {
        Follow(neck[0]); var b = X[neck[0]]; var C = D[chest]; float all = nl[0] + nl[1] + nl[2] + nl[3]; var goal = b + Quaternion.AngleAxis((sAimSpine.x + sAimChest.x) * track + sAimNeck.x, Vector3.up) * (head - b); goal.y = Mathf.Max(goal.y, floor + .60f); var way = goal - b; float far = way.magnitude; if (far > all * .985f) goal = b + way * (all * .985f / far); else if (far < .8f) goal = b + (far > .01f ? way / far : R * Vector3.forward) * .8f;
        if (!ready) { sHead.x = goal; for (int i = 0; i < 5; i++) N[i] = Vector3.Lerp(b, goal, i / 4f); } sHead.To(goal, quick, quick < 2 ? 1 : .7f, dt); var h = sHead.x; h.y = Mathf.Max(h.y, floor + .55f); way = h - b; far = way.magnitude; if (far > all * .992f) h = b + way * (all * .992f / far);
        var aim = look - h; if (aim.sqrMagnitude < .04f) aim = R * Vector3.forward; aim = aim.normalized; float slack = 1 - Mathf.Clamp01((h - b).magnitude / all); var first = (C * new Vector3(0, .80f, .60f)).normalized; var flat = Vector3.Slerp(aim, (h - b).normalized, .45f);
        var n1 = b + Vector3.Slerp((h - b).normalized, first, .45f + slack) * nl[0]; var n3 = h - Vector3.Slerp((h - b).normalized, (flat + Vector3.up * .35f).normalized, .55f + slack * .6f) * nl[3]; var n2 = (n1 + n3) / 2 + C * new Vector3(0, .22f, -.40f) * (slack * 1.6f);
        float lag = Mathf.Lerp(1, 4, Mathf.InverseLerp(2, 6, quick)); N[1] = Vector3.Lerp(N[1], n1, 1 - Mathf.Exp(-dt * 8 * lag)); N[2] = Vector3.Lerp(N[2], n2, 1 - Mathf.Exp(-dt * 10 * lag)); N[3] = Vector3.Lerp(N[3], n3, 1 - Mathf.Exp(-dt * 14 * lag)); N[0] = b;
        for (int pass = 0; pass < 8; pass++) { N[4] = h; for (int i = 3; i > 0; i--) { N[i].y = Mathf.Max(N[i].y, floor + .33f); N[i] = N[i + 1] + (N[i] - N[i + 1]).normalized * nl[i]; } for (int i = 0; i < 4; i++) N[i + 1] = N[i] + (N[i + 1] - N[i]).normalized * nl[i]; }
        supple = Mathf.MoveTowards(supple, Mathf.Lerp(Tuning.NeckBend, Tuning.NeckBendStrike, Mathf.InverseLerp(2.4f, 4, quick)) + 70 * limp, dt * 55);
        for (int i = 0; i < 4; i++) { int o = up[neck[i]], e = i < 3 ? neck[i + 1] : skull; if (i > 0) Spot(neck[i]); var dir = N[i + 1] - X[neck[i]]; var rest = D[o] * (p[e] - p[neck[i]]); float bent = Vector3.Angle(rest, dir), most = supple; if (bent > most) dir = Vector3.Slerp(rest.normalized, dir.normalized, most / bent) * dir.magnitude; bend[i] = Mathf.Min(bent, most); D[neck[i]] = Quaternion.AngleAxis((twists[i + 3] - twists[i + 2]) * .8f, dir.normalized) * Turn(D[o] * (p[e] - p[neck[i]]), dir) * D[o]; }
        Spot(skull); var level = Vector3.Slerp(Vector3.up, R * Vector3.right, sRoll.x * .004f + nod.x); var to = Quaternion.LookRotation(aim, level) * Quaternion.Inverse(Quaternion.LookRotation(Brow, Crown)); var stem = D[neck[3]] * Quaternion.Inverse(Turn(p[skull] - p[neck[3]], Brow)); float off = Quaternion.Angle(stem, to); float free = Tuning.HeadBend + 35 * limp; if (off > free) to = Quaternion.Slerp(stem, to, free / off); if (!ready) gaze = to; gaze = Quaternion.RotateTowards(gaze, Quaternion.Slerp(gaze, to, 1 - Mathf.Exp(-dt * (6 + quick * 3))), dt * Tuning.HeadTurn); D[skull] = Quaternion.AngleAxis(twists[7], gaze * Brow) * gaze;
        for (int i = 0; i < 4; i++) { Follow(jawbone); D[jawbone] = D[skull] * Quaternion.Euler(jaw * 50 - 14 + air * .5f, 0, 0); Vector3 a = Snout, c = ChinAt, deep = a.y < c.y ? a : c; float sunk = floor + .02f - deep.y; if (sunk <= 0) break; var arm = deep - X[skull]; var side = Vector3.Cross(arm, Vector3.up); if (side.sqrMagnitude < .001f) break; D[skull] = Quaternion.AngleAxis(Mathf.Min(sunk / side.magnitude * 60, 30), side.normalized) * D[skull]; } Follow(tongue); D[tongue] = D[jawbone] * Quaternion.Euler(-jaw * 9 - lick * 14, Mathf.Sin(Time.time * 7) * lick * 9, 0); Follow(throat); Spot(eye[0]); Spot(eye[1]); D[eye[0]] = D[eye[1]] = D[skull];
    }
    public readonly float[] bend = new float[4]; public Vector2 nod; public Vector3 duck = Vector3.up * 99;

    void Whip(float dt, Quaternion R)
    {
        sWhip.To(whip, 2.4f * stiff, .7f, dt); sLift.To(lift, 1.6f, .7f, dt); Follow(tails[0]); T[0] = X[tails[0]]; var turn = D[hips]; int n = Mathf.Clamp(Mathf.CeilToInt(dt * 120), 1, 6); float h = dt / n; Vector3 g = T[0]; if (!ready) for (int i = 0; i < 7; i++) T[i + 1] = T[i] + R * ((i < 6 ? p[tails[i + 1]] : Spade) - p[tails[i]]);
        for (int i = 0; i < 7; i++)
        {
            var seg = (i < 6 ? p[tails[i + 1]] : Spade) - p[tails[i]]; float a = Mathf.Sin(wave * 1.15f - i * .62f) * wag * (.35f + i * .13f) + sWhip.x * (i < 3 ? .22f : .10f); turn = turn * Quaternion.Euler(sLift.x * (i < 2 ? .5f : -.12f) + Mathf.Sin(wave * .7f - i * .5f) * 1.6f - pitch * (i == 0 ? .5f : 0), a, 0); g += turn * seg; tail[i + 1] = g; 
        }
        for (int s = 1; s <= n; s++)
        {
            for (int i = 1; i < 8; i++) { float w = Mathf.Lerp(3.0f, 1.25f, (i - 1) / 6f) * stiff * 6.283f; tv[i] += ((tail[i] - T[i]) * (w * w) - tv[i] * (.62f * w)) * h; tail[0] = T[i]; T[i] += tv[i] * h; var a = T[i - 1]; var d = T[i] - a; T[i] = a + d * (tl[i - 1] / Mathf.Max(d.magnitude, 1e-4f)); float low = floor + (i < 5 ? .22f - i * .02f : .10f), top = Mathf.Max(low, duck.y - .80f / size + Mathf.Max(0, new Vector2(T[i].x - duck.x, T[i].z - duck.z).magnitude - 1.2f)); bool capped = T[i].y > top; if (capped) { T[i].y = top; d = T[i] - a; T[i] = a + d * (tl[i - 1] / Mathf.Max(d.magnitude, 1e-4f)); } if (T[i].y < low) { T[i].y = low; d = T[i] - a; T[i] = a + d * (tl[i - 1] / Mathf.Max(d.magnitude, 1e-4f)); if (T[i].y < low) T[i].y = low; } tv[i] = Vector3.ClampMagnitude((T[i] - tail[0]) / h, 24); if (capped) tv[i].y = Mathf.Max(tv[i].y, 0); }
        }
        for (int i = 0; i < 7; i++) { if (i > 0) Spot(tails[i]); int o = up[tails[i]]; var seg = (i < 6 ? p[tails[i + 1]] : Spade) - p[tails[i]]; D[tails[i]] = Turn(D[o] * seg, T[i + 1] - X[tails[i]]) * D[o]; } for (int i = 0; i < 8; i++) tail[i] = T[i];
    }

    static readonly Vector3 ArmIn = new Vector3(.34f, .30f, -.89f).normalized, ForeIn = new Vector3(.16f, -.12f, .98f).normalized, ArmOut = new Vector3(.88f, .46f, -.10f).normalized, ForeOut = new Vector3(.90f, .34f, .28f).normalized;
    static readonly Vector3[] In = { new Vector3(.20f, -.05f, -.98f).normalized, new Vector3(.14f, -.20f, -.97f).normalized, new Vector3(.07f, -.33f, -.94f).normalized, new Vector3(-.01f, -.44f, -.90f).normalized }, Out = { new Vector3(.97f, .06f, -.20f).normalized, new Vector3(.80f, -.26f, -.54f).normalized, new Vector3(.45f, -.42f, -.79f).normalized, new Vector3(-.02f, -.46f, -.89f).normalized };

    void Wing(int s, float dt)
    {
        if (s == 0) { sFold.To(fold, 1.7f, .62f, dt); sFlare.To(flare, 1.9f, .6f, dt); sRaise.To(raise, 1.7f, .6f, dt); sBeat.To(beat, 2.2f, .9f, dt); stroke += dt * pace; }
        float x = s == 0 ? 1 : -1, amp = sBeat.x, idle = Mathf.Sin(breath * 6.283f - .6f - s * .5f) * 1.6f; var C = D[chest]; float ph = stroke * 6.283f, a = Mathf.Sin(ph) * amp, b = Mathf.Sin(ph - .6f) * amp, c = Mathf.Sin(ph - 1.15f) * amp, up1 = Mathf.Max(0, Mathf.Cos(ph)) * Mathf.Clamp01(amp / 30), f = Mathf.Clamp(sFold.x + up1 * .22f + twists[3] * .01f, -.05f, 1.05f), o = Mathf.Clamp(sFlare.x, -.05f, 1.05f) * (1 - up1 * .4f);
        Vector3 Way(Vector3 rest, Vector3 shut, Vector3 wide, float deg) { var d = Vector3.Slerp(Vector3.Slerp(rest.normalized, shut, f), wide, o); d = Quaternion.AngleAxis(deg, Vector3.forward) * d; d.x *= x; return C * d; }
        Follow(arm[s]); Vector3 r1 = p[fore[s]] - p[arm[s]], r2 = p[hand[s]] - p[fore[s]], a2 = Side(p[hand[s]], x); D[arm[s]] = Turn(C * r1, Way(Side(r1, x), ArmIn, ArmOut, sRaise.x + a + idle)) * C; Spot(fore[s]); D[fore[s]] = Turn(C * r2, Way(Side(r2, x), ForeIn, ForeOut, sRaise.x * 1.05f + b * 1.1f + idle * 1.4f)) * C; Spot(hand[s]); var root = X[hand[s]];
        for (int i = 0; i < 4; i++)
        {
            int k = s * 4 + i; var rest = Tips[i] - a2; float len = rest.magnitude; var way = Way(rest, In[i], Out[i], sRaise.x * 1.05f + c * 1.15f + idle * 1.8f); var goal = root + way * len; if (!ready) { tip[k].x = goal; was[k] = goal; } var lag = tip[k]; lag.To(goal, 4.2f - i * .35f, .55f, dt); var d = lag.x - root; d = d.normalized * len; if ((root + d).y < floor + .10f) { d.y = floor + .10f - root.y; float side = Mathf.Sqrt(Mathf.Max(.01f, len * len - d.y * d.y)), now = Mathf.Max(.01f, new Vector2(d.x, d.z).magnitude); d.x *= side / now; d.z *= side / now; } lag.x = root + d; tip[k] = lag;
            int f0 = finger[s, i, 0], f1 = finger[s, i, 1]; var m = p[f1] - p[f0]; var full = Side(rest, x); var lead = Vector3.Slerp(way, d / len, .45f); X[f0] = root; D[f0] = Turn(C * full, lead) * C; X[f1] = root + D[f0] * m; if (X[f1].y < floor + .10f) { var low = X[f1]; low.y = floor + .10f; D[f0] = Turn(D[f0] * m, low - root) * D[f0]; X[f1] = root + D[f0] * m; } D[f1] = Turn(D[f0] * (Side(Tips[i], x) - p[f1]), lag.x - X[f1]) * D[f0];
        }
        D[hand[s]] = Quaternion.Slerp(D[fore[s]], D[finger[s, 1, 0]], .5f);
        for (int i = 0; i < 4; i++)
        {
            int k = s * 4 + i, e = skin[s, i], fa = finger[s, i, 0]; var P = p[e]; Vector3 pa = root + D[fa] * (P - p[hand[s]]), pb; Quaternion Db; if (i < 3) { int fb = finger[s, i + 1, 0]; Db = D[fb]; pb = root + Db * (P - p[hand[s]]); } else { Db = D[chest]; pb = X[chest] + Db * (P - p[chest]); }
            D[e] = Quaternion.Slerp(D[fa], Db, .5f); var mid = (pa + pb) / 2; var n = D[e] * Vector3.up; var v = (mid - was[k]) / Mathf.Max(dt, .001f); was[k] = mid; float push = ready ? Mathf.Clamp(-Vector3.Dot(v, n) * .085f, -.42f, .42f) : 0; sail[k].To(push + Mathf.Sin(Time.time * 2.3f + k * 1.7f) * .015f, 2.6f, .35f, dt); X[e] = mid + n * Mathf.Clamp(sail[k].x, -.5f, .5f); if (X[e].y < floor + .12f) X[e].y = floor + .12f;
        }
    }
}
