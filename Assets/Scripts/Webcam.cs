using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net.Sockets;
using System.Threading;
using Unity.Collections;
using UnityEngine;
using UnityEngine.XR.Hands;
using UnityEngine.XR.Hands.ProviderImplementation;

public static class Webcam
{
    public class Frame { public float yaw, pitch, bob, back; public bool faced; public Vector3[] left, right; public double stamp = -1; }
    static volatile Frame news; static volatile int count; static int seen; static float at = -9; static Thread reader; static TcpClient client; static volatile bool quits; static XRHandSubsystem hands;
    public static Frame Now { get; private set; } public static bool Live => Now != null && Time.unscaledTime < at + .6f; public static XRHandSubsystem Hands => hands;

    public static void Listen(string host)
    {
        if (reader == null) { quits = false; reader = new Thread(() => Read(host)) { IsBackground = true }; reader.Start(); Application.quitting += Stop; } if (count != seen) { seen = count; at = Time.unscaledTime; Now = news; } if (hands != null) { hands.TryUpdateHands(XRHandSubsystem.UpdateType.Dynamic); return; } if (!Live) return;
        var made = new List<XRHandSubsystemDescriptor>(); XRHandSubsystemDescriptor.Register(new() { id = "Misforged webcam", providerType = typeof(Source) }); SubsystemManager.GetSubsystemDescriptors(made); hands = made.Find(d => d.id == "Misforged webcam").Create(); hands.Start();
    }
    public static void Stop() { quits = true; client?.Close(); reader = null; }
    static void Read(string host)
    {
        while (!quits) try { using var c = client = new TcpClient(); c.NoDelay = true; c.Connect(host, 7791); using var lines = new StreamReader(c.GetStream()); while (!quits && lines.ReadLine() is { } line) if (Parse(line) is { } f) { news = f; count++; } } catch (System.Exception x) when (x is SocketException or IOException or System.ObjectDisposedException or System.InvalidOperationException) { } finally { if (!quits) Thread.Sleep(1500); }
    }
    public static Frame Parse(string line)
    {
        var part = line.Split('|'); if (part.Length is not (3 or 4)) return null; var face = Numbers(part[0], 4); var f = new Frame { faced = face != null, left = Points(part[1]), right = Points(part[2]) }; if (part.Length == 4 && double.TryParse(part[3], NumberStyles.Float, CultureInfo.InvariantCulture, out var ms) && ms is > 0 and < 1e12) f.stamp = ms / 1000; if (face != null) (f.yaw, f.pitch, f.bob, f.back) = (face[0], face[1], face[2], face[3]); return f;
        static float[] Numbers(string s, int n) { var bits = s.Split(','); if (bits.Length != n) return null; var v = new float[n]; for (int i = 0; i < n; i++) if (!float.TryParse(bits[i], NumberStyles.Float, CultureInfo.InvariantCulture, out v[i]) || !float.IsFinite(v[i]) || Mathf.Abs(v[i]) > 360) return null; return v; }
        static Vector3[] Points(string s) { var v = Numbers(s, 63); if (v == null) return null; var p = new Vector3[21]; for (int i = 0; i < 21; i++) p[i] = new(v[i * 3], v[i * 3 + 1], v[i * 3 + 2]); return p; }
    }

    static readonly int[] From = { -1, 0, 1, 2, 3, 4, -2, 5, 6, 7, 8, -2, 9, 10, 11, 12, -2, 13, 14, 15, 16, -2, 17, 18, 19, 20 };
    public static bool Pose(Vector3[] p, bool left, Pose[] joints)
    {
        Vector3 along = (p[9] - p[0]).normalized, back = Vector3.Cross(p[5] - p[0], p[17] - p[0]) * (left ? -1 : 1); if (back.sqrMagnitude < 1e-7f || along == Vector3.zero) return false; back.Normalize(); var at = new Vector3[26];
        for (int i = 0; i < 26; i++) at[Id(i)] = From[i] >= 0 ? p[From[i]] : From[i] == -1 ? Vector3.zero : Vector3.Lerp(p[0], p[From[i + 1]], .28f); at[Id(0)] = (at[Id(11)] + at[Id(12)]) * .5f; for (int i = 0; i < 26; i++)
        {
            int id = Id(i); bool tip = i is 5 or 10 or 15 or 20 or 25; var way = i < 2 ? along : tip ? at[id] - at[Id(i - 1)] : at[Id(i + 1)] - at[id]; if (way.sqrMagnitude < 1e-8f) way = along; way.Normalize(); var across = Vector3.Cross(back, along); var up = i is >= 2 and <= 5 ? Vector3.ProjectOnPlane(back + across * (left ? .9f : -.9f), way).normalized : Vector3.Cross(way, across).normalized; if (up == Vector3.zero) up = back; joints[id] = new Pose(at[id], Quaternion.LookRotation(way, up));
        }
        return true;
        static int Id(int openxr) => openxr == 0 ? XRHandJointID.Palm.ToIndex() : openxr == 1 ? XRHandJointID.Wrist.ToIndex() : openxr;
    }

    const float Hold = .7f;
    public static Vector3 Seen(Vector3 palm) { var to = palm + Vector3.up * .12f; to.z = Mathf.Clamp(to.z, .28f, .62f); to.x = Mathf.Clamp(to.x, -to.z, to.z); to.y = Mathf.Clamp(to.y, -.52f * to.z, .7f * to.z); return to - palm; }

    class Source : XRHandSubsystemProvider
    {
        readonly Pose[] joints = new Pose[26], calmL = new Pose[26], calmR = new Pose[26]; readonly Pose[] rawL = new Pose[26], rawR = new Pose[26]; readonly Glide glideL = new(), glideR = new(); Frame fed; float lostL, lostR; bool hadL, hadR;
        public override void Start() { } public override void Stop() { } public override void Destroy() { }
        public override void GetHandLayout(NativeArray<bool> has) { for (int i = 0; i < has.Length; i++) has[i] = i < 26; }
        public override XRHandSubsystem.UpdateSuccessFlags TryUpdateHands(XRHandSubsystem.UpdateType type, ref Pose rootL, NativeArray<XRHandJoint> left, ref Pose rootR, NativeArray<XRHandJoint> right)
        {
            float dt = type == XRHandSubsystem.UpdateType.Dynamic ? Time.unscaledDeltaTime : 0; var done = XRHandSubsystem.UpdateSuccessFlags.None; bool news = fed != Now; fed = Now; double stamp = Now == null ? -1 : Now.stamp < 0 ? Time.unscaledTimeAsDouble : Now.stamp; hadL = Fill(Live ? Now.left : null, true, ref rootL, left, calmL, rawL, glideL, news, stamp, hadL, ref lostL, dt); hadR = Fill(Live ? Now.right : null, false, ref rootR, right, calmR, rawR, glideR, news, stamp, hadR, ref lostR, dt);
            if (hadL) done |= XRHandSubsystem.UpdateSuccessFlags.LeftHandRootPose | XRHandSubsystem.UpdateSuccessFlags.LeftHandJoints; if (hadR) done |= XRHandSubsystem.UpdateSuccessFlags.RightHandRootPose | XRHandSubsystem.UpdateSuccessFlags.RightHandJoints; return done;
        }
        bool Fill(Vector3[] p, bool isLeft, ref Pose root, NativeArray<XRHandJoint> to, Pose[] calm, Pose[] raw, Glide glide, bool news, double stamp, bool had, ref float lost, float dt)
        {
            if (!Camera.main) return false; if (p == null || !Pose(p, isLeft, joints)) { lost += dt; if (!had || lost > Hold) { glide.Reset(); return false; } } else { lost = 0; System.Array.Copy(joints, raw, 26); if (news) glide.Feed(p[9], stamp); } var on = glide.Step(dt); on += Seen(raw[XRHandJointID.Palm.ToIndex()].position + on); for (int i = 0; i < 26; i++) joints[i] = new(raw[i].position + on, raw[i].rotation); var head = Camera.main.transform; float k = had ? 1 - Mathf.Exp(-dt * Glide.Sharp) : 1; for (int i = 0; i < 26; i++)
            {
                calm[i] = new(Vector3.Lerp(calm[i].position, joints[i].position, k), had ? Quaternion.Slerp(calm[i].rotation, joints[i].rotation, k) : joints[i].rotation); var pose = new Pose(head.localPosition + head.localRotation * calm[i].position, head.localRotation * calm[i].rotation);
                to[i] = XRHandProviderUtility.CreateJoint(isLeft ? Handedness.Left : Handedness.Right, XRHandJointTrackingState.Pose, XRHandJointIDUtility.FromIndex(i), pose, .009f); if (i == XRHandJointID.Wrist.ToIndex()) root = pose;
            } return true;
        }
    }
}

public class Glide
{
    public const float Sharp = 55, Lead = .04f, Most = .15f; Vector3 last, speed; double at; bool begun; float age;
    public void Reset() { begun = false; speed = Vector3.zero; }
    public void Feed(Vector3 palm, double stamp)
    {
        float gap = (float)(stamp - at); if (begun && gap is > 0 and < .25f) { if (gap < .004f) return; var now = Vector3.ClampMagnitude((palm - last) / gap, 6); now.z *= .5f; speed = now; } else speed = Vector3.zero; last = palm; at = stamp; age = 0; begun = true;
    }
    public Vector3 Step(float dt) { age += dt; return speed * (Mathf.Min(age + Lead, Most) * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.15f, .6f, speed.magnitude))); }
}

public class Steer
{
    public float Turn { get; private set; } public float Tilt { get; private set; } = Level; public bool Runs { get; private set; }
    const float Level = -8; readonly Stride body = new(); float yaw, pitch, aside, spun, seen; bool turns;
    public void Step(Webcam.Frame w, float bounce, float dt)
    {
        Turn = 0; Runs = false; if (w is not { faced: true }) { seen = Mathf.Max(0, seen - dt); turns = false; aside = 0; body.Reset(); return; } seen = Mathf.Min(seen + dt, 1); float off = w.yaw - yaw;
        if (seen < .6f || Mathf.Abs(off) < 18) { float k = 1 - Mathf.Exp(-dt * (seen < .6f ? 8 : .25f)); yaw += off * k; pitch += (w.pitch - pitch) * (seen < .6f || Mathf.Abs(w.pitch - pitch) < 9 ? k : k * .15f); off = w.yaw - yaw; }
        aside = Mathf.Abs(off) > (turns ? 14 : 23) ? aside + dt : 0; turns = aside > .25f; if (turns) { Turn = Mathf.Sign(off) * Mathf.Clamp(35 + (Mathf.Abs(off) - 14) * 5, 35, 140); spun += Mathf.Abs(Turn) * dt; if (spun > 400) { yaw = w.yaw; spun = 0; } } else spun = 0;
        float nod = w.pitch - pitch; Tilt = Mathf.Lerp(Tilt, Mathf.Clamp(Level + Mathf.Sign(nod) * Mathf.Max(0, Mathf.Abs(nod) - 9) * 2, -48, 22), 1 - Mathf.Exp(-dt * 5)); Runs = seen >= .6f && body.Step(w.bob, .028f / bounce, .20f, dt, .62f, 3);
    }
}

public class Gait
{
    float mark, peak, troughAt = -9, left, wasDrop, tiltLow, tiltHigh, over; Vector2 low, high; bool begun, falling; int beats; public bool On => left > 0; public float Quick { get; private set; } = 1;
    void Fresh(Vector3 p, float tilt) { low = high = new(p.x, p.z); tiltLow = tiltHigh = tilt; }
    public bool Step(Vector3 p, float tilt, float need, float dt)
    {
        if (!begun) { begun = true; mark = peak = p.y; Fresh(p, tilt); } var flat = new Vector2(p.x, p.z); low = Vector2.Min(low, flat); high = Vector2.Max(high, flat); tiltLow = Mathf.Min(tiltLow, tilt); tiltHigh = Mathf.Max(tiltHigh, tilt); over += dt; left -= dt;
        if (falling) { if (p.y < mark) { mark = p.y; over = 0; } else if (p.y - mark > need) { Beat(peak - mark, Time.time - over); falling = false; mark = p.y; Fresh(p, tilt); } } else if (p.y > mark) mark = p.y; else if (mark - p.y > need) { peak = mark; falling = true; mark = p.y; over = 0; }
        if (Time.time - troughAt > 1.3f) beats = 0; return left > 0;
    }
    void Beat(float drop, float at)
    {
        float gap = at - troughAt; if (gap < .19f) return; troughAt = at; bool like = drop < .17f && gap < 1.2f && (high - low).magnitude < .10f && tiltHigh - tiltLow < 11 && Mathf.Min(drop, wasDrop) > .3f * Mathf.Max(drop, wasDrop); wasDrop = drop; if (!like) { beats = 0; if (drop > .17f) left = 0; return; }
        beats++; Quick = Mathf.Lerp(beats == 1 && left <= 0 ? 1 : Quick, Mathf.Lerp(1.4f, .72f, Mathf.InverseLerp(.24f, .52f, gap)), .4f); left = Mathf.Clamp(gap * 1.32f, .5f, 1.35f);
    }
}

public class Stride
{
    float tall, low, beatAt = -9, left; bool under, begun; int beats; public bool On => left > 0; public float Quick { get; private set; } = 1;
    public bool Step(float y, float need, float deep, float dt, float slow = .62f, int least = 2)
    {
        tall = begun ? Mathf.Lerp(tall, y, 1 - Mathf.Exp(-dt * 1.2f)) : y; begun = true; float off = y - tall; if (!under && off < -need) { under = true; low = off; } if (under) low = Mathf.Min(low, off);
        if (under && off > need * .4f) { under = false; float gap = Time.time - beatAt; beatAt = Time.time; bool even = gap > .2f && gap < slow && low > -deep; beats = even ? beats + 1 : 0; if (even) Quick = Mathf.Lerp(Quick, Mathf.Lerp(1.4f, .72f, Mathf.InverseLerp(.24f, .52f, gap)), .4f); else Quick = 1; if (beats >= least) left = slow; } left -= dt; if (left <= 0 && Time.time > beatAt + slow) beats = 0; return left > 0;
    }
    public void Reset() { begun = under = false; beats = 0; left = 0; }
}
