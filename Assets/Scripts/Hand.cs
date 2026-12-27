using UnityEngine;
using UnityEngine.XR.Hands;

public class Hand
{
    public readonly bool left; public readonly Gauntlet glove; public bool tracked;
    public Vector3 palm, speed, elbow; public Quaternion turn = Quaternion.identity;
    public readonly float[] curl = new float[5];
    public readonly Vector3[] points = new Vector3[26];
    public bool Fist { get; private set; } public bool Shut { get; private set; } public bool Opened { get; private set; }
    public bool grab;
    public Item held, call;
    public Vector3 Facing => turn * Vector3.down;
    public Vector3 Fingers => turn * Vector3.forward;
    public float Curl4 => (curl[1] + curl[2] + curl[3] + curl[4]) / 4;
    public bool armed;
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
        if (fresh) { last = palm; speed = Vector3.zero; trails = 0; } else if (dt > 0) speed = Vector3.Lerp(speed, (palm - last) / dt, 1 - Mathf.Exp(-dt * 30)); last = palm; fresh = false; if (dt > 0) { step = (step + 1) % 24; trail[step] = (palm, Time.time); trails = Mathf.Min(trails + 1, 24); }
        wide = Curl4 < .22f ? wide + dt : 0; bool was = Fist;
        Fist = !tracked ? grab : was ? held || armed ? wide < .25f : Curl4 > .42f : Curl4 > .62f; Shut = Fist && !was; Opened = was && !Fist;
    }
    public Vector3 kick; Vector3 kicking; public void Jolt(Vector3 speed) => kicking = Vector3.ClampMagnitude(kicking + speed, 3);
    public void Ease(float dt) { for (int i = 0; i < 4; i++) { kicking += (kick * -700 - kicking * 30) * (dt / 4); kick += kicking * (dt / 4); } }
    float hurt = 9; Vector3 away;
    public void Flinch(Vector3 from) { hurt = 0; away = ((palm - from).normalized + Vector3.up * .8f).normalized; grab = false; if (held) { var i = held; held = null; i.Drop(default); } }
    public bool Hurting => hurt < .55f;
    public void Recoil(float dt) { hurt += dt; if (!Hurting) return; float k = hurt < .07f ? hurt / .07f : 1 - Mathf.SmoothStep(0, 1, (hurt - .07f) / .48f); glove.Curl(1 - k > .9f ? Curl4 : .05f); glove.transform.position += (away * .24f + Random.insideUnitSphere * .012f * k) * k; }
    public void Jumped() => fresh = true;

    public bool Track(XRHand hand, Transform space)
    {
        bool was = tracked; tracked = hand.isTracked && glove.Track(hand, space, out var wrist) && Read(hand, space, wrist); if (tracked != was) Jumped(); return tracked;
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
        return true;
    }

    Vector3 aimed, gap; Quaternion twist = Quaternion.identity; float there, takes = 1; public Item goal; public float goalAt;
    public void Place(Vector3 at, Quaternion angle, params float[] bend)
    {
        if (tracked) { tracked = false; Jumped(); }
        if (!fresh && (at - aimed).magnitude > .14f) { gap = palm - at; twist = turn * Quaternion.Inverse(angle); takes = Mathf.Clamp(.15f + .3f * gap.magnitude, .15f, .42f); there = Time.time + takes; } aimed = at;
        float k = Mathf.SmoothStep(0, 1, (there - Time.time) / takes); palm = at + gap * k; turn = Quaternion.Slerp(Quaternion.identity, twist, k) * angle; for (int i = 0; i < 5; i++) curl[i] = fresh ? bend[bend.Length == 1 ? 0 : i] : Mathf.MoveTowards(curl[i], bend[bend.Length == 1 ? 0 : i], Time.deltaTime * 12);
        glove.Place(palm, turn, curl); glove.Points(points);
    }

    public static Vector3 Shoulder(Transform head, bool left) { var (face, side) = Body(head, left); return head.position + side * .19f + Vector3.down * .25f - face * .06f; }
    public static Vector3 Shoulder(Transform head, bool left, Vector3 wrist) => Shoulder(head, left) - Body(head, left).face * .08f;
    static (Vector3 face, Vector3 side) Body(Transform head, bool left) { var face = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized; if (face == Vector3.zero) face = Vector3.forward; return (face, Vector3.Cross(Vector3.up, face) * (left ? -1 : 1)); }
    static float Span(float far) => far > .46f ? .55f - .09f * Mathf.Exp((.46f - far) / .09f) : Mathf.Max(far, .19f);
    public static Vector3 Bend(Transform head, Vector3 wrist, bool left, Quaternion? hand = null)
    {
        var (face, side) = Body(head, left); const float u = .30f, l = .26f; var way = wrist - Shoulder(head, left); float far = way.magnitude, d = Span(far); way = far > .001f ? way / far : face; float cos = Mathf.Clamp((u * u + d * d - l * l) / (2 * u * d), -1, 1);
        var pole = Quaternion.FromToRotation(face, way) * (Vector3.down + side * .35f).normalized; if (hand is { } q) pole += Vector3.ProjectOnPlane(q * Vector3.back, way) * .2f;
        return wrist - way * (d - u * cos) + pole.normalized * (u * Mathf.Sqrt(1 - cos * cos));
    }
}
