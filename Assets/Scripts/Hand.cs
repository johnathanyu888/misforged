using UnityEngine;
using UnityEngine.XR.Hands;

public class Hand
{
    public readonly bool left; public readonly Gauntlet glove; public bool tracked;
    public Vector3 palm, speed, elbow; public Quaternion turn = Quaternion.identity;
    public readonly float[] curl = new float[5];
    public readonly Vector3[] points = new Vector3[26];
    public bool Fist { get; private set; } public bool Shut { get; private set; } public bool Opened { get; private set; }
    public bool grab, eager; bool loose, pinched; float shutAt = -9, gripped = 1, flat = 1; public bool Pinch { get; private set; } public bool Grips => tracked ? Fist && Time.time - shutAt < .4f : Shut; public void Used() => shutAt = -9;
    public Item held, call; public Grapple.Hold foe; public float lifts; public bool Full => held || foe != null;
    public Vector3 Facing => turn * Vector3.down;
    public Vector3 Fingers => turn * Vector3.forward;
    public Vector3 Finger => points[XRHandJointID.IndexTip.ToIndex()];
    public bool Tucked { get; private set; } public float Least => Mathf.Min(Mathf.Min(curl[1], curl[2]), Mathf.Min(curl[3], curl[4]));
    public float Curl4 => (curl[1] + curl[2] + curl[3] + curl[4]) / 4;
    public bool armed; public int Fingers_ => Elements.Sign(curl, tracked ? Tucked : curl[0] > .55f);
    Vector3 last; float wide; bool fresh = true; readonly (Vector3 at, float t)[] trail = new (Vector3, float)[24]; int trails, step;
    public Vector3 Swipe
    {
        get
        {
            var best = Vector3.zero; if (trails == 0) return best; float now = trail[step].t;
            for (int i = 0; i < trails; i++) { var a = trail[(step - i + 24) % 24]; if (now - a.t > Tuning.SwipeWindow) break; for (int k = i + 1; k < trails; k++) { var b = trail[(step - k + 24) % 24]; float gap = a.t - b.t; if (gap < .036f) continue; var v = (a.at - b.at) / gap; if (v.sqrMagnitude > best.sqrMagnitude) best = v; break; } } return best;
        }
    }

    public Hand(bool left, Gauntlet glove) { this.left = left; this.glove = glove; }

    public void Settle(float dt)
    {
        if (Unseen) { Shut = Opened = false; speed = Vector3.zero; last = palm; return; }
        if (fresh) { last = palm; speed = Vector3.zero; trails = 0; } else if (dt > 0) speed = Vector3.Lerp(speed, (palm - last) / dt, 1 - Mathf.Exp(-dt * 30)); last = palm; fresh = false; if (dt > 0) { step = (step + 1) % 24; trail[step] = (palm, Time.time); trails = Mathf.Min(trails + 1, 24); }
        if (tracked) { var gap = (points[XRHandJointID.ThumbTip.ToIndex()] - points[XRHandJointID.IndexTip.ToIndex()]).magnitude; Pinch = gap < (Pinch ? .045f : .022f); } else Pinch = false;
        Slip(dt); bool was = Fist, firm = Pinch && loose; flat = Mathf.Min(flat + dt * .5f, Curl4); wide = Curl4 < (held && held.jaws ? .17f : loose ? Mathf.Clamp(gripped - .14f, .16f, .34f) : .34f) && !firm ? wide + dt : 0;
        bool closing = tracked && eager && !was && (Pinch && !pinched || Curl4 > .38f && Curl4 - flat > .13f && Least > .24f); pinched = Pinch; if (closing) { loose = true; gripped = Curl4; } else if (!was) loose = false; else gripped = Mathf.Max(gripped, Curl4);
        Fist = closing || (!tracked ? grab : was && loose && !(Full || armed) ? firm || Curl4 > Mathf.Max(.2f, gripped - .14f) : was ? Full || armed ? wide < (speed.magnitude > 2.2f ? .30f : .13f) : Curl4 > .42f : Curl4 > .56f && Least > .42f); Shut = Fist && !was; if (Shut) shutAt = Time.time; Opened = was && !Fist;
    }
    float tight, slips = -1; Quaternion turnWas; Vector3 spins; public Vector3 Flick { get; private set; } public Vector3 Twist { get; private set; }
    void Slip(float dt)
    {
        if (dt <= 0) return; (turn * Quaternion.Inverse(turnWas)).ToAngleAxis(out float a, out var axis); if (a > 180) a -= 360; spins = Vector3.Lerp(spins, float.IsInfinity(axis.x) ? Vector3.zero : axis * (a * Mathf.Deg2Rad / dt), 1 - Mathf.Exp(-dt * 30)); turnWas = turn; tight = Fist || Full || armed ? Mathf.Max(tight - dt * .25f, Curl4) : 0;
        if (Curl4 > tight - .12f) { slips = -1; Flick = speed; Twist = spins; return; } if (slips < 0) slips = 0; if ((slips += dt) > .09f) return; if (speed.sqrMagnitude > Flick.sqrMagnitude) Flick = speed; if (spins.sqrMagnitude > Twist.sqrMagnitude) Twist = spins;
    }
    public float force; public Vector3 kick, snap; Vector3 kicking; public void Jolt(Vector3 speed) => kicking = Vector3.ClampMagnitude(kicking + speed, 3);
    public void Ease(float dt) { for (int i = 0; i < 4; i++) { kicking += (kick * -700 - kicking * 30) * (dt / 4); kick += kicking * (dt / 4); } }
    float hurt = 9; Vector3 away;
    public void Flinch(Vector3 from) { hurt = 0; away = ((palm - from).normalized + Vector3.up * .8f).normalized; grab = false; if (held) { var i = held; held = null; i.Drop(default); } }
    public bool Hurting => hurt < .55f;
    public void Recoil(float dt) { hurt += dt; if (!Hurting) return; float k = hurt < .07f ? hurt / .07f : 1 - Mathf.SmoothStep(0, 1, (hurt - .07f) / .48f); glove.Curl(1 - k > .9f ? Curl4 : .05f); glove.transform.position += (away * .24f + Random.insideUnitSphere * .012f * k) * k; }
    public void Jumped() => fresh = true;

    [System.NonSerialized] public bool pulled; float lost; Vector3 spaceAt; public bool Lingers => tracked && lost < (Full || armed ? 1.5f : .6f); public bool Unseen => tracked && lost > 0;
    public bool Track(XRHand hand, Transform space)
    {
        bool was = tracked, sees = hand.isTracked && glove.Track(hand, space, out var wrist) && Read(hand, space, wrist); if (sees) { if (!was) Jumped(); else if (lost > 0) last = palm - (palm - last) * Mathf.Min(1, Time.deltaTime / (lost + Time.deltaTime)); lost = 0; } else { lost += Time.deltaTime; if (Lingers) { var by = space.position - spaceAt; palm += by; for (int i = 0; i < points.Length; i++) points[i] += by; glove.transform.position += by; } } spaceAt = space.position; tracked = sees || Lingers; if (was && !tracked) { Jumped(); grab = Full || armed; } return tracked;
    }
    bool Read(XRHand hand, Transform space, Pose wrist)
    {
        turn = wrist.rotation; palm = wrist.position + turn * (left ? Vector3.Scale(Gauntlet.Palm, new(-1, 1, 1)) : Gauntlet.Palm);
        for (int i = 0; i < 26; i++) if (hand.GetJoint(XRHandJointIDUtility.FromIndex(i)).TryGetPose(out var p)) points[i] = space.TransformPoint(p.position);
        for (int f = 0; f < 5; f++)
        {
            int first = f == 0 ? XRHandJointID.ThumbMetacarpal.ToIndex() : XRHandJointID.IndexMetacarpal.ToIndex() + (f - 1) * 5, n = f == 0 ? 3 : 4; float bend = 0;
            Vector3 way = points[first + 1] - points[first]; for (int k = 1; k < n; k++) { var next = points[first + k + 1] - points[first + k]; bend += Vector3.Angle(way, next); way = next; }
            curl[f] = Mathf.Clamp01((bend - 12) / (f == 0 ? 75 : 185));
        }
        { Vector3 a = points[XRHandJointID.IndexProximal.ToIndex()], b = points[XRHandJointID.LittleProximal.ToIndex()], x = b - a; float broad = x.magnitude; Tucked = broad > .001f && Vector3.Dot(points[XRHandJointID.ThumbTip.ToIndex()] - a, x / broad) > broad * .16f; }
        return true;
    }

    public static Transform Eye; Vector3 aimed, gap; Quaternion twist = Quaternion.identity; float there, takes = 1; public Item goal; public float goalAt;
    public void Place(Vector3 at, Quaternion angle, params float[] bend)
    {
        if (tracked) { tracked = false; Jumped(); }
        if (!fresh && (at - aimed).magnitude > .14f) { gap = palm - at; twist = turn * Quaternion.Inverse(angle); takes = Mathf.Clamp(.15f + .3f * gap.magnitude, .15f, .42f); there = Time.time + takes; } aimed = at;
        float k = Mathf.SmoothStep(0, 1, (there - Time.time) / takes); palm = at + gap * k; turn = Quaternion.Slerp(Quaternion.identity, twist, k) * angle; if (Eye) turn = Fit(Eye, palm, turn); for (int i = 0; i < 5; i++) curl[i] = fresh ? bend[bend.Length == 1 ? 0 : i] : Mathf.MoveTowards(curl[i], bend[bend.Length == 1 ? 0 : i], Time.deltaTime * 8);
        glove.Place(palm, turn, curl); glove.Points(points);
    }

    public static Vector3 Shoulder(Transform head, bool left) { var (face, side) = Body(head, left); return head.position + side * .19f + Vector3.down * .25f - face * .06f; }
    public static Vector3 Shoulder(Transform head, bool left, Vector3 wrist) => Shoulder(head, left) - Body(head, left).face * .08f;
    public static (Vector3 face, Vector3 side) Body(Transform head, bool left) { var face = Vector3.ProjectOnPlane(head.forward - head.up * head.forward.y, Vector3.up).normalized; if (face == Vector3.zero) face = Vector3.forward; return (face, Vector3.Cross(Vector3.up, face) * (left ? -1 : 1)); }
    static float Span(float far) => far > .46f ? .55f - .09f * Mathf.Exp((.46f - far) / .09f) : Mathf.Max(far, .19f);
    public const float Fold = 68, Cock = 58, ToThumb = 22, ToLittle = 38;
    public static Vector2 Wrist(Vector3 along, Quaternion hand, bool left) { var to = Quaternion.Inverse(hand) * along; if (left) to.x = -to.x; var d = new Vector2(to.x, to.y); return d.normalized * (Mathf.Atan2(d.magnitude, to.z) * Mathf.Rad2Deg); }
    public static float Strain(Vector2 d) => new Vector2(d.x / (d.x < 0 ? ToLittle : ToThumb), d.y / (d.y > 0 ? Fold : Cock)).magnitude;
    public static Vector3 Elbow(Transform head, Vector3 wrist, bool left) => Joint(head, wrist, left, 35);
    static Vector3 Joint(Transform head, Vector3 wrist, bool left, float swivel)
    {
        var (face, side) = Body(head, left); const float u = .30f, l = .26f; var way = wrist - Shoulder(head, left); float far = way.magnitude, d = Span(far); way = far > .001f ? way / far : face; float cos = Mathf.Clamp((u * u + d * d - l * l) / (2 * u * d), -1, 1);
        var pole = Vector3.ProjectOnPlane(Vector3.down + side * .30f - face * .35f, way).normalized; return wrist - way * (d - u * cos) + Quaternion.AngleAxis(left ? -swivel : swivel, way) * pole * (u * Mathf.Sqrt(1 - cos * cos));
    }
    static float Swivel(Transform head, Vector3 wrist, bool left, Quaternion hand, float near)
    {
        float best = 0, least = 1e9f; for (int pass = 0; pass < 2; pass++) { float mid = best; for (int i = -7; i <= 7; i++) { float s = pass == 0 ? 35 + i * 10 : mid + i * 1.4f, ease = s / 80, over = Mathf.Max(0, Strain(Wrist(wrist - Joint(head, wrist, left, s), hand, left)) - .75f), cost = ease * ease * .35f + over * over * 7 + Mathf.Abs(s - near) * .0012f; if (cost < least) { least = cost; best = s; } } } return best;
    }
    float swivel = 15; bool bent; int fitted = -9; public bool Posed => tracked || Time.frameCount - fitted < 2;
    void Lean(float to) { float dt = Time.deltaTime; swivel = bent ? Mathf.MoveTowards(swivel, Mathf.Lerp(swivel, to, 1 - Mathf.Exp(-dt * 16)), dt * 420) : to; bent = true; }
    public Vector3 Elbow(Transform head) { var t = glove.transform; if (fitted != Time.frameCount) Lean(Swivel(head, t.position, left, t.rotation, swivel)); return Joint(head, t.position, left, swivel); }
    public Quaternion Fit(Transform head, Vector3 at, Quaternion hand) { fitted = Time.frameCount; Lean(Swivel(head, at - hand * Off, left, hand, swivel)); return Within(head, at, hand); }
    Vector3 Off => left ? Vector3.Scale(Gauntlet.Palm, new(-1, 1, 1)) : Gauntlet.Palm;
    public Quaternion Within(Transform head, Vector3 at, Quaternion hand)
    {
        for (int i = 0; i < 5; i++)
        {
            var wrist = at - hand * Off; var arm = wrist - Joint(head, wrist, left, swivel); var d = Wrist(arm, hand, left); float over = Strain(d); if (over <= 1) break; d /= over * 1.01f; float a = d.magnitude * Mathf.Deg2Rad; d = d.normalized * Mathf.Sin(a); if (left) d.x = -d.x; hand *= Quaternion.FromToRotation(new Vector3(d.x, d.y, Mathf.Cos(a)), Quaternion.Inverse(hand) * arm.normalized);
        }
        return hand;
    }
}
