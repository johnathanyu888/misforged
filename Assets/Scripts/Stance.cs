using System.Linq;
using UnityEngine;

public class Stance
{
    public struct Pose
    {
        public Vector3 right, left, weapon, footR, footL, hips, knee; public float plant, high, drop, twist, lean, toe, yaw, side, nod, tilt, face, spin, roll, way, both, grip, kick, shield, pitchR, pitchL, turnR, turnL;
        public static Pose Mix(in Pose a, in Pose b, float t) { var p = Plus(a, Plus(b, a, -1), t); p.right = Round(a.right, b.right, t); p.left = Round(a.left, b.left, t); p.weapon = Vector3.Slerp(a.weapon, b.weapon, t); return p; }
        public static Pose Plus(in Pose a, in Pose b, float k) => new()
        {
            right = a.right + b.right * k, left = a.left + b.left * k, weapon = a.weapon + b.weapon * k, footR = a.footR + b.footR * k, footL = a.footL + b.footL * k, hips = a.hips + b.hips * k, knee = a.knee + b.knee * k, plant = a.plant + b.plant * k, high = a.high + b.high * k, drop = a.drop + b.drop * k, twist = a.twist + b.twist * k, lean = a.lean + b.lean * k, toe = a.toe + b.toe * k, yaw = a.yaw + b.yaw * k, side = a.side + b.side * k, nod = a.nod + b.nod * k, tilt = a.tilt + b.tilt * k, face = a.face + b.face * k,
            spin = a.spin + b.spin * k, roll = a.roll + b.roll * k, way = a.way + b.way * k, both = a.both + b.both * k, grip = a.grip + b.grip * k, kick = a.kick + b.kick * k, shield = a.shield + b.shield * k, pitchR = a.pitchR + b.pitchR * k, pitchL = a.pitchL + b.pitchL * k, turnR = a.turnR + b.turnR * k, turnL = a.turnL + b.turnL * k
        };
        public Pose Shift(Vector3 o) { var p = this; p.right += o; p.left += o; p.footR += o; p.footL += o; p.hips += o; p.knee += o; return p; }
        public Pose Kicked(Vector3 foot) { if (kick > 0) footR = foot; return this; }
        static Vector3 Round(Vector3 a, Vector3 b, float t) { var c = new Vector3(0, 1.25f, -.1f); return c + Vector3.Slerp(a - c, b - c, t); }
    }
    public static Vector3 V(float x, float y, float z) => new(x, y, z);

    public static Pose Ready(string who) => who switch
    {
        "Knight" => new Pose { right = V(.46f, 1.12f, .16f), left = V(-.20f, 1.12f, .38f), weapon = V(-.18f, .86f, .42f), footR = V(.20f, 0, -.24f), footL = V(-.13f, 0, .22f), drop = .07f, twist = 28, lean = 7 },
        "HauntedArmor" => new Pose { right = V(.40f, .80f, .14f), left = V(-.40f, .84f, .10f), weapon = V(-.10f, -.42f, .90f), footR = V(.17f, 0, -.20f), footL = V(-.15f, 0, .20f), drop = .05f, twist = 12, lean = 9 },
        "Bandit" => new Pose { right = V(.27f, 1.24f, .24f), left = V(-.34f, .92f, .16f), weapon = V(.20f, .62f, -.76f), footR = V(.20f, 0, -.10f), footL = V(-.17f, 0, .14f), drop = .04f, twist = -10, lean = 3 },
        "Goblin" => new Pose { right = V(.46f, .92f, .26f), left = V(-.30f, .88f, .40f), weapon = V(.25f, .75f, .30f), footR = V(.24f, 0, -.22f), footL = V(-.20f, 0, .22f), drop = .17f, twist = 14, lean = 14 },
        "Wizard" => new Pose { right = V(.40f, 1.12f, .30f), left = V(-.38f, 1.08f, .46f), weapon = V(.03f, 1, .02f), footR = V(.10f, 0, -.04f), footL = V(-.10f, 0, .06f), drop = 0, twist = -8, lean = 2 },
        _ => new Pose { right = V(.36f, .86f, .10f), left = V(-.20f, 1.20f, .44f), weapon = V(.12f, -.48f, .87f), footR = V(.15f, 0, -.22f), footL = V(-.12f, 0, .20f), drop = .06f, twist = 16, lean = 10 }
    };

    public static void Apply(GameObject g, string who) => new Stance(g, who).Set(Ready(who));

    public readonly Transform root, hips, spine, chest, neck, head, handR, handL, shield, armR, armL, foreR, foreL, legR, legL, shinR, shinL, footR, footL; public readonly float size, ankle, Leg; public readonly Vector3 Hip; public readonly bool robe;
    readonly Transform[] all; readonly Vector3[] place; readonly Quaternion[] turn; readonly Vector3 grip, sideA, sideB; readonly Quaternion look, flatR, flatL, guard, restS, restC; (Vector3 p, Quaternion q)[] here, past; float now, then; Vector3 bentR, bentL;

    public Stance(GameObject g, string who)
    {
        root = g.transform; all = g.GetComponentsInChildren<Transform>().Where(t => t != root).ToArray(); here = new (Vector3, Quaternion)[all.Length]; past = new (Vector3, Quaternion)[all.Length]; place = all.Select(t => t.localPosition).ToArray(); turn = all.Select(t => t.localRotation).ToArray(); robe = who == "Wizard"; Transform B(string n) => all.FirstOrDefault(t => t.name == n || t.name.EndsWith(":" + n) || t.name.EndsWith("_" + n));
        hips = B("Hips"); spine = B("Spine"); chest = B("Chest"); neck = B("Neck"); head = B("Head"); handR = B("RightHand"); handL = B("LeftHand"); shield = B("Shield"); armR = B("RightUpperArm"); armL = B("LeftUpperArm"); foreR = B("RightLowerArm"); foreL = B("LeftLowerArm"); legR = B("RightUpperLeg"); legL = B("LeftUpperLeg"); shinR = B("RightLowerLeg"); shinL = B("LeftLowerLeg"); footR = B("RightFoot"); footL = B("LeftFoot");
        size = root.InverseTransformPoint(legL.position).y; ankle = root.InverseTransformPoint(footR.position).y / size; Leg = ((shinR.position - legR.position).magnitude + (footR.position - shinR.position).magnitude) / (size * root.lossyScale.y); Hip = root.InverseTransformPoint(legR.position) / size; var back = Quaternion.Inverse(root.rotation); restS = back * spine.rotation; restC = back * chest.rotation; look = back * head.rotation; flatR = back * footR.rotation; flatL = back * footL.rotation; if (shield) guard = back * shield.rotation;
        sideA = Quaternion.Inverse(legR.rotation) * root.right; sideB = Quaternion.Inverse(shinR.rotation) * root.right; grip = Quaternion.Inverse(handR.rotation) * root.TransformDirection(V(0, .43f, .903f));
    }

    public Vector3 Weapon => handR.rotation * grip; public Quaternion Sole(Transform foot) => Quaternion.Inverse(foot == footR ? flatR : flatL);

    public void Set(in Pose pose, float face = 0)
    {
        var p = pose; for (int i = 0; i < all.Length; i++) { all[i].localPosition = place[i]; all[i].localRotation = turn[i]; }
        float k = size, tall = k * root.lossyScale.y; Vector3 up = root.up; Quaternion rot = root.rotation, whirl = Quaternion.AngleAxis(p.spin, up), body = whirl * rot; Vector3 At(Vector3 v) => root.position + body * (v * tall); Quaternion Torso(float f) => whirl * Quaternion.AngleAxis(p.twist * f, up) * Quaternion.AngleAxis(p.lean * f, rot * Vector3.right) * Quaternion.AngleAxis(-p.side * f, rot * Vector3.forward) * rot;
        hips.position = At(root.InverseTransformPoint(hips.position) / k + p.hips) - up * (p.drop * tall); hips.rotation = whirl * Quaternion.AngleAxis(p.yaw, up) * Quaternion.AngleAxis(-p.side * .3f, rot * Vector3.forward) * hips.rotation; spine.rotation = Torso(.6f) * restS; chest.rotation = Torso(1) * restC;
        var gaze = whirl * Quaternion.AngleAxis(p.face + face, up) * Quaternion.AngleAxis(p.nod, rot * Vector3.right) * Quaternion.AngleAxis(-p.tilt, rot * Vector3.forward); var skull = gaze * Quaternion.Slerp(rot * look, Quaternion.Inverse(whirl) * head.rotation, .15f); neck.rotation = Quaternion.Slerp(Quaternion.identity, skull * Quaternion.Inverse(head.rotation), .35f) * neck.rotation; head.rotation = skull;
        if (!robe || p.toe > 0)
        {
            var rest = robe ? new[] { legR, shinR, footR, legL, shinL, footL }.Select(t => (t, t.localRotation)).ToArray() : null; Limb(legR, shinR, footR, p.footR, p.turnR, p.pitchR + p.toe, .35f, 32, flatR); Limb(legL, shinL, footL, p.footL, p.turnL, p.pitchL + p.toe, -.15f, -8, flatL); if (p.plant > 0) Kneel(p.plant, root.position + rot * (p.knee * tall)); if (rest != null) foreach (var (t, q) in rest) t.localRotation = Quaternion.Slerp(q, t.localRotation, p.toe / .01f);
            void Limb(Transform a, Transform b, Transform c, Vector3 to, float turn, float pitch, float knee, float splay, Quaternion flat) { Bend(a, b, c, root.position + rot * ((to + V(0, ankle, 0)) * tall), rot * (Quaternion.AngleAxis(turn + 28 * Mathf.Sin((p.spin + p.yaw - turn) * Mathf.Deg2Rad), Vector3.up) * V(knee, Mathf.Clamp01(to.y) * 1.6f + p.high * 2, 1))); c.rotation = Quaternion.AngleAxis(splay + turn, up) * Quaternion.AngleAxis(pitch, rot * Vector3.right) * rot * flat; }
        }
        var trunk = whirl * Quaternion.AngleAxis(p.twist * .5f, up) * rot; float ease = here[0].q.w != 0 && Time.time - now is > 0 and < .1f ? 1 - Mathf.Exp((now - Time.time) * 20) : Time.time == now ? 0 : 1; Vector3 Elbow(float s, Transform a, Vector3 to, ref Vector3 last) { var way = Quaternion.Inverse(trunk) * (to - a.position) / tall; float high = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-.22f, .42f, way.y)), back = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.14f, -.18f, way.z)) * (1 - high); var side = Vector3.ProjectOnPlane(Vector3.Lerp(V(s * .55f, -.65f, -.52f), V(s * .85f, -.30f, .42f), high) + V(s * .15f, .80f, -.45f) * back, way).normalized; last = last == Vector3.zero ? side : Vector3.Slerp(last, side, ease); return trunk * last; }
        var hand = At(p.right); Bend(armR, foreR, handR, hand, Elbow(1, armR, hand, ref bentR)); if (p.weapon != Vector3.zero) handR.rotation = Quaternion.FromToRotation(Weapon, body * p.weapon) * handR.rotation;
        hand = At(p.left); if (p.both > 0) hand = Vector3.Lerp(hand, handR.position + Weapon * (p.grip * tall), p.both); Bend(armL, foreL, handL, hand, Elbow(-1, armL, hand, ref bentL));
        if (shield) { var q = whirl * Quaternion.AngleAxis(50 + p.shield, up); shield.rotation = q * rot * guard; shield.position = Vector3.Lerp(foreL.position, handL.position, .75f) + q * (rot * V(-.95f, 0, .31f)) * (.175f * tall); }
        if (p.roll != 0) { var mid = hips.position - up * (.08f * tall); var q = Quaternion.AngleAxis(p.roll, Quaternion.AngleAxis(p.way, up) * rot * Vector3.right); hips.SetPositionAndRotation(mid + q * (hips.position - mid), q * hips.rotation); }
        if (Time.time != now) { (past, here) = (here, past); then = now; now = Time.time; } for (int i = 0; i < all.Length; i++) here[i] = (all[i].position, all[i].rotation);
    }

    void Kneel(float w, Vector3 knee)
    {
        var foot = footR.position; var sole = footR.rotation; Bend(legR, shinR, footR, foot, Vector3.Slerp(shinR.position - legR.position, knee - legR.position, w)); foot = footR.position; Vector3 a = shinR.position - legR.position, b = foot - shinR.position, hinge = Vector3.Cross(a, b); if (hinge.sqrMagnitude < 1e-6f) return; hinge.Normalize();
        void Face(Transform t, Vector3 axis, Vector3 side) { float turn = Vector3.SignedAngle(Vector3.ProjectOnPlane(t.rotation * side, axis), Vector3.ProjectOnPlane(hinge, axis), axis); t.rotation = Quaternion.AngleAxis(turn * w, axis.normalized) * t.rotation; }
        Face(legR, a, sideA); shinR.rotation = Quaternion.FromToRotation(footR.position - shinR.position, b) * shinR.rotation; Face(shinR, b, sideB); footR.rotation = Quaternion.Slerp(sole, Quaternion.AngleAxis(42, hinge) * footR.rotation, w);
    }
    public Vector3 Front => chest.rotation * Quaternion.Inverse(restC) * Vector3.forward; (Vector3 p, Quaternion q)[] laid;
    public void Keep() => laid = all.Select(t => (t.position, t.rotation)).ToArray();
    public void Lay() { for (int i = 0; i < all.Length; i++) all[i].SetPositionAndRotation(laid[i].p, laid[i].q); for (int i = 0; i < all.Length; i++) laid[i] = (all[i].localPosition, all[i].localRotation); round = new Quaternion[all.Length]; }
    public void Clear(float floor)
    {
        float k = size * root.lossyScale.y, need = 0; void Low(Transform t, float r) => need = Mathf.Max(need, floor + r * k - t.position.y); Low(hips, .12f); Low(chest, .13f); Low(head, .10f); Low(shinR, .075f); Low(shinL, .075f); Low(handR, .05f); Low(handL, .05f); if (need > 0) hips.position += Vector3.up * need;
        if (!robe) foreach (var (a, b, c) in new[] { (legR, shinR, footR), (legL, shinL, footL) }) { var q = c.rotation * Sole(c); float toe = (q * new Vector3(0, -ankle, .18f)).y, heel = (q * new Vector3(0, -ankle, -.07f)).y, low = floor + .004f - c.position.y - Mathf.Min(toe, heel) * k; if (low <= 0) continue; var was = c.rotation; Bend(a, b, c, c.position + Vector3.up * low, b.position - a.position + root.forward * .05f); c.rotation = was; }
    }
    public void Melt(float k) { if (k <= 0 || laid == null) return; for (int i = 0; i < all.Length; i++) { all[i].localPosition = Vector3.Lerp(all[i].localPosition, laid[i].p, k); all[i].localRotation *= Onward(i, Quaternion.Inverse(all[i].localRotation) * laid[i].q, k); } }
    public float Astray { get { float far = 0; if (laid != null) for (int i = 0; i < all.Length; i++) far = Mathf.Max(far, Quaternion.Angle(all[i].localRotation, laid[i].q)); return far; } }
    Quaternion[] round;
    Quaternion Onward(int i, Quaternion d, float k)
    {
        if (round == null || round.Length != all.Length) round = new Quaternion[all.Length]; float same = Quaternion.Dot(round[i], d); if (same < 0 || same == 0 && d.w < 0) d = new(-d.x, -d.y, -d.z, -d.w); round[i] = d;
        float half = Mathf.Acos(Mathf.Clamp(d.w, -1, 1)), sin = Mathf.Sin(half); if (sin < 1e-3f) return Quaternion.Slerp(Quaternion.identity, d, k); float s = Mathf.Sin(half * k) / sin; return new(d.x * s, d.y * s, d.z * s, Mathf.Cos(half * k));
    }

    public Vector3 Speed(Transform t, out Vector3 spin)
    {
        spin = Vector3.zero; int i = System.Array.IndexOf(all, t); float dt = now - then; if (i < 0 || dt <= 0 || dt > .1f || Mathf.Abs(Time.time - now) > .1f) return Vector3.zero;
        (here[i].q * Quaternion.Inverse(past[i].q)).ToAngleAxis(out float turned, out var axis); if (turned > 180) turned -= 360; if (Mathf.Abs(turned) > .01f) spin = Vector3.ClampMagnitude(axis * (turned * Mathf.Deg2Rad / dt), 12); return Vector3.ClampMagnitude((here[i].p - past[i].p) / dt, 6);
    }

    static void Bend(Transform a, Transform b, Transform c, Vector3 to, Vector3 pole)
    {
        float u = (b.position - a.position).magnitude, l = (c.position - b.position).magnitude; var way = to - a.position; float d = Mathf.Clamp(way.magnitude, Mathf.Abs(u - l) + .01f, u + l - .003f); way.Normalize();
        float cos = Mathf.Clamp((u * u + d * d - l * l) / (2 * u * d), -1, 1); var side = Vector3.ProjectOnPlane(pole, way).normalized; var joint = a.position + way * (u * cos) + side * (u * Mathf.Sqrt(1 - cos * cos)); var end = a.position + way * d;
        a.rotation = Quaternion.FromToRotation(b.position - a.position, joint - a.position) * a.rotation; b.rotation = Quaternion.FromToRotation(c.position - b.position, end - b.position) * b.rotation;
    }
}
