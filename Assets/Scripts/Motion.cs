using System.Collections.Generic;
using UnityEngine;

public class Motion
{
    class Nature { public float breath = 1.5f, heave = 1, step = .30f, lift = .10f, loose = .10f, bob = 1, sway = 1, soft = 1, stiff = 150, hunt = 1, jerk, heavy; }
    static readonly Dictionary<string, Nature> Natures = new()
    {
        ["Skeleton"] = new() { breath = .5f, heave = .4f, step = .31f, lift = .09f, loose = .12f, bob = 1.1f, sway = 1.5f, soft = 1.5f, stiff = 95, hunt = .7f, jerk = 1 },
        ["Goblin"] = new() { breath = 4.2f, heave = 1.3f, step = .19f, lift = .13f, loose = .08f, bob = 1.5f, sway = 1.3f, soft = 1.1f, stiff = 260, hunt = 1.7f, jerk = .35f },
        ["Bandit"] = new() { breath = 1.7f, heave = 1, step = .28f, lift = .08f, loose = .10f, bob = 1.3f, sway = 1.6f, soft = 1.3f, stiff = 150, hunt = 1 },
        ["HauntedArmor"] = new() { breath = .8f, heave = .7f, step = .42f, lift = .11f, loose = .14f, bob = 1.6f, sway = .7f, soft = 1.7f, stiff = 60, hunt = .4f, heavy = 1 },
        ["Knight"] = new() { breath = 1.6f, heave = .8f, step = .30f, lift = .07f, loose = .09f, bob = .8f, sway = .6f, soft = .7f, stiff = 220, hunt = .8f, heavy = .5f },
        ["Wizard"] = new() { breath = 1.1f, heave = 1.3f, step = .36f, lift = .04f, loose = .12f, bob = .35f, sway = 1.4f, soft = 1.2f, stiff = 70, hunt = .6f }
    };
    struct Spring
    {
        public Vector3 x, v;
        public void Step(Vector3 goal, float stiff, float damp, float dt) { int n = Mathf.CeilToInt(dt * 130); float h = dt / Mathf.Max(n, 1), c = 2 * damp * Mathf.Sqrt(stiff); for (int i = 0; i < n; i++) { v += ((goal - x) * stiff - v * c) * h; x += v * h; } }
    }
    class Foot { public Vector3 at, from, to, aim; public bool tight; public float yaw, s = 1, dur, high, pitch; public bool Down => s >= 1; }

    readonly Stance rig; readonly Nature n; public float blade = .5f; readonly float seed; readonly Foot[] feet = { new(), new() };
    Stance.Pose off, offV, last, vel; bool cut, begun; float rate = 12, age, rest, calm, soft, air, airFor, airHigh, rattle, swell; Vector3 go; Spring bend, head, armR, armL, wrist, free, sink, gaze, lean, carry;
    public Stance.Pose Shown { get; private set; } public bool Aloft => air < airFor; public bool Down(bool right) => feet[right ? 0 : 1].Down && feet[right ? 0 : 1].high >= 0 && Mathf.Abs(last.roll) < 2;

    public Motion(Stance rig, string who, float seed) { this.rig = rig; n = Natures[who]; this.seed = seed; }

    static Vector3 V(float x, float y, float z) => new(x, y, z);
    float N(float rate, float k) { float t = age * rate + seed * 7.3f + k * 11.7f; return (Mathf.Sin(t) + .6f * Mathf.Sin(t * 1.732f + 1.3f + k) + .35f * Mathf.Sin(t * 2.89f + k * 2.1f)) / 1.95f; }

    public void Cut(float rate = 12) { cut = true; this.rate = rate; }
    public void Leap(float time, float high) { air = 0; airFor = time; airHigh = high; foreach (var f in feet) { f.from = f.at; f.s = 0; f.dur = time; f.high = high + .05f; } }

    public void Jolt(Vector3 way, Vector3 at, float force)
    {
        if (force <= 0) return; way *= force; float high = Mathf.Clamp01((at.y - .10f) / .25f), low = Mathf.Clamp01((-.20f - at.y) / .25f), away = Mathf.Clamp(at.x / .25f, -1, 1);
        head.v += V(-way.z, way.x, way.x * .8f) * (60 + 220 * high); bend.v += V(at.x * way.z * -260 + way.x * 30, way.z * 70, way.x * 60) * (1 - low * .7f); lean.v += V(way.x, 0, way.z) * (.3f + .5f * low); sink.v += V(0, .25f + .9f * low + Mathf.Max(0, -way.y) * .4f, 0) * Mathf.Min(force, 2);
        var fling = V(way.x * 1.1f, .5f * force, way.z * 1.3f); if (away > -.3f) armR.v += fling * (.6f + .9f * Mathf.Max(0, away)); if (away < .3f) armL.v += fling * (.7f + 1.1f * Mathf.Max(0, -away)); wrist.v += V(way.x, .5f * force, way.z) * 3;
    }

    static Stance.Pose Turned(Stance.Pose p) { p.spin = Mathf.DeltaAngle(0, p.spin); p.roll = Mathf.DeltaAngle(0, p.roll); return p; }

    Stance.Pose Blend(in Stance.Pose want, float dt)
    {
        if (!begun) { last = want; cut = false; }
        if (cut) { off = Turned(Stance.Pose.Plus(last, want, -1)); offV = Stance.Pose.Plus(default, vel, .7f); offV.spin = Mathf.Clamp(offV.spin, -300, 300); offV.roll = 0; offV.way = 0; offV.right = Vector3.ClampMagnitude(offV.right, 3); offV.left = Vector3.ClampMagnitude(offV.left, 3); offV.weapon = Vector3.ClampMagnitude(offV.weapon, 7); cut = false; }
        var push = Stance.Pose.Plus(offV, off, rate); float fade = Mathf.Exp(-rate * dt); offV = Stance.Pose.Plus(default, Stance.Pose.Plus(offV, push, -rate * dt), fade); off = Stance.Pose.Plus(default, Stance.Pose.Plus(off, push, dt), fade);
        var now = Stance.Pose.Plus(want, off, 1); if (dt > 0) vel = Stance.Pose.Plus(default, Turned(Stance.Pose.Plus(now, last, -1)), 1 / dt); last = now; return now;
    }

    public Stance.Pose Step(in Stance.Pose want, float dt, Vector3 speed, float ease, float busy, bool held, Vector3 look, Vector2 rock, bool blind)
    {
        var root = rig.root; float tall = rig.size * root.lossyScale.y; age += dt; if (!begun) calm = ease;
        var p = Blend(want, dt); p.weapon.Normalize(); calm = Mathf.MoveTowards(calm, ease, dt * 6); soft = Mathf.MoveTowards(soft, busy, dt * 9); var level = Quaternion.Inverse(root.rotation); speed = Vector3.ClampMagnitude(speed / tall, 5); var gained = level * (speed - go); go = Vector3.Lerp(go, speed, 1 - Mathf.Exp(-dt * 14)); var v = level * go; v.y = 0; float pace = v.magnitude; rest = pace < .06f ? rest + dt : 0;

        float idle = calm * (held ? .3f : 1), breath = Mathf.Sin(age * n.breath * (1 + .06f * N(.37f, 9)) * 2 + N(.6f, 1) * .7f) * n.heave * (1 + swell), w = N(.55f * n.hunt, 2) * n.sway * idle * (1 - Mathf.Clamp01(pace)); swell = Mathf.MoveTowards(swell, busy < 1 ? 1.6f : 0, dt * (busy < 1 ? 1 : .22f));
        var hip = V(w * .040f, 0, N(.41f * n.hunt, 3) * .018f * idle); float twist = N(.47f * n.hunt, 4) * 5 * n.sway * idle, tip = N(.36f, 5) * 2.2f * idle - breath * .7f * calm, side = w * -3; p.yaw += w * 5; p.tilt += N(.7f, 6) * 3 * idle; p.drop += breath * .005f * calm + Mathf.Abs(w) * .008f;

        Walk(p, dt, tall, pace, held, busy); Foot a = feet[0], b = feet[1]; Vector3 fr = Local(a, level, tall), fl = Local(b, level, tall); float gait = Mathf.Clamp01(pace / .5f) * (1 - p.kick) * (Aloft ? 0 : 1), stride = Mathf.Clamp(fr.z - fl.z, -.7f, .7f) * gait, swing = Mathf.Max(Lift(a), Lift(b));
        carry.Step(V(a.Down == b.Down ? 0 : a.Down ? .034f : -.034f, 0, 0) * (robe ? .3f : n.sway * .5f + .5f), 160, .8f, dt); hip.x += carry.x.x; p.side += carry.x.x * -60 * n.bob; hip += Vector3.ClampMagnitude(((fr + fl) * .5f - (p.footR + p.footL) * .5f) * (.35f * (1 - p.kick)), .07f); hip.y = 0;
        p.yaw -= stride * 26; twist += stride * 24 * n.sway; float arms = stride * .22f * calm * n.sway; p.drop += gait * (.030f - .030f * swing) * n.bob; tip += v.z * 2.6f * (1 - n.heavy * .5f); side += v.x * 2.2f;

        lean.v -= V(gained.x, 0, gained.z) * .05f; lean.Step(Vector3.zero, 90, .55f, dt); hip += Vector3.ClampMagnitude(lean.x, .09f); bend.Step(Vector3.zero, 120, .40f, dt); twist += rock.x + Mathf.Clamp(bend.x.x, -35, 35); tip += rock.y + Mathf.Clamp(bend.x.y, -30, 30) - lean.x.z * 60; side += Mathf.Clamp(bend.x.z, -25, 25) - lean.x.x * 60;
        sink.Step(Vector3.zero, 210, .55f, dt); p.drop += Mathf.Clamp(sink.x.y, -.03f, .26f);
        if (n.jerk > 0 && (rattle -= dt * (1 + pace + 2 * (1 - calm))) < 0) { rattle = Random.Range(.12f, 1.5f); float hard = n.jerk * Random.Range(.4f, 1); head.v += Random.insideUnitSphere * (150 * hard); armL.v += Random.insideUnitSphere * (.9f * hard); armR.v += Random.insideUnitSphere * (.45f * hard * calm); bend.v += Random.insideUnitSphere * (50 * hard * (.3f + .7f * calm)); }

        head.Step(Vector3.zero, n.stiff, .34f, dt); armR.Step(Vector3.zero, n.stiff * .8f, .5f, dt); armL.Step(Vector3.zero, n.stiff * .7f, .42f, dt);
        var about = Quaternion.AngleAxis(twist, Vector3.up) * Quaternion.AngleAxis(tip, Vector3.right) * Quaternion.AngleAxis(-side, Vector3.forward); Vector3 waist = V(0, 1.05f, 0); Vector3 Carry(Vector3 h) => waist + about * (h - waist) + hip; var low = Vector3.up * (breath * .006f * calm);
        p.right = Carry(p.right) + low + Vector3.ClampMagnitude(armR.x, .22f) + V(0, 0, -arms) + V(N(.9f * n.hunt, 7), N(1.1f * n.hunt, 8), 0) * (.016f * idle); p.left = Carry(p.left) + low + V(0, 0, arms * (rig.shield ? .3f : 1)) + V(N(.8f * n.hunt, 10), N(.95f * n.hunt, 11), N(.7f, 12)) * (.02f * idle);
        if (!begun) { free.x = p.left; wrist.x = p.weapon; } free.Step(p.left, n.stiff * 1.6f, .6f, dt); p.left = Vector3.Lerp(p.left, p.left + Vector3.ClampMagnitude(free.x - p.left, .10f), soft * (1 - p.both) * Mathf.Min(1, n.soft)) + Vector3.ClampMagnitude(armL.x, .25f);
        var aim = (p.weapon + V(N(.83f * n.hunt, 13), N(.71f * n.hunt, 14), 0) * (.09f * n.sway * idle)).normalized; wrist.Step(aim, n.stiff, .42f, dt); p.weapon = (aim + Vector3.ClampMagnitude(wrist.x - aim, .5f) * (soft * Mathf.Min(1, n.soft))).normalized;

        float deep = (.04f - p.right.y) / blade; if (p.weapon.y < deep) { deep = Mathf.Clamp(deep, -1, .9f); var flat = V(p.weapon.x, 0, p.weapon.z + .02f).normalized; p.weapon = flat * Mathf.Sqrt(1 - deep * deep) + Vector3.up * deep; } p.hips += hip; p.twist += twist; p.lean += tip; p.side += side; See(ref p, look, dt, tall, blind, gained);
        if (Aloft) { air = Mathf.Min(air + dt, airFor); float s = air / airFor; float up = airHigh * 4 * s * (1 - s); p.drop -= up; p.right.y += up; p.left.y += up; if (!Aloft) sink.v += Vector3.up * Mathf.Min(1.5f + airHigh * 4, 3); }
        p.footR = fr; p.footL = fl; p.turnR = Mathf.DeltaAngle(root.eulerAngles.y, a.yaw); p.turnL = Mathf.DeltaAngle(root.eulerAngles.y, b.yaw); p.pitchR += a.pitch + Heel(fr, p, ref p.footR); p.pitchL += b.pitch + Heel(fl, p, ref p.footL); p.kick = 0; if (!robe) Reach(ref p);
        begun = true; return Shown = p;
    }

    bool robe => rig.robe;
    static float Lift(Foot f) => f.Down ? 0 : Mathf.Sin(f.s * Mathf.PI);
    Vector3 Local(Foot f, Quaternion level, float tall) => level * (f.at - rig.root.position) / tall;
    static float Heel(Vector3 at, in Stance.Pose p, ref Vector3 foot) { float up = foot.y > .02f ? 0 : Mathf.Clamp((p.hips.z - at.z - .22f) * 110, 0, 38); foot.y += Mathf.Sin(up * Mathf.Deg2Rad) * .13f; return up; }

    void Reach(ref Stance.Pose p)
    {
        float need = p.drop; var turn = Quaternion.AngleAxis(p.spin + p.yaw, Vector3.up); for (int i = 0; i < 2; i++)
        {
            var hip = turn * V(i == 0 ? rig.Hip.x : -rig.Hip.x, 0, rig.Hip.z) + Quaternion.AngleAxis(p.spin, Vector3.up) * p.hips; var foot = i == 0 ? p.footR : p.footL; float far = Vector3.ProjectOnPlane(foot - hip, Vector3.up).sqrMagnitude, l = rig.Leg * .985f, tall = Mathf.Sqrt(Mathf.Max(l * l - far, .04f)); if (Aloft) continue; float s = feet[i].s; float ask = rig.Hip.y + p.hips.y + Mathf.Abs(p.side) * .0006f - foot.y - rig.ankle - tall; feet[i].tight = s >= 1 && ask > p.drop + .13f; need = Mathf.Max(need, Mathf.Lerp(p.drop, ask, s >= 1 ? 1 : Mathf.Max(1 - s * 3, s * 2 - 1)));
        }
        p.drop = Mathf.Min(need, p.drop + .22f);
    }

    void See(ref Stance.Pose p, Vector3 look, float dt, float tall, bool blind, Vector3 gained)
    {
        var to = rig.root.InverseTransformPoint(look) / rig.size - V(0, 1.62f - p.drop, .05f); float yaw = Mathf.Clamp(Mathf.DeltaAngle(p.spin, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg), -65, 65), nod = Mathf.Clamp(-Mathf.Atan2(to.y, Mathf.Max(new Vector2(to.x, to.z).magnitude, .4f)) * Mathf.Rad2Deg, -28, 34);
        if (Mathf.Abs(p.roll) > 20 || Mathf.Abs(Mathf.DeltaAngle(0, p.spin)) > 70) (yaw, nod) = (0, 10); gaze.Step(blind ? V(Mathf.Sin(age * 9) * 35, 15 + Mathf.Sin(age * 5.3f) * 12, 0) : V(yaw, nod, 0), 60 * n.hunt + 25, .75f, dt); p.face += gaze.x.x + Mathf.Clamp(head.x.y, -45, 45); p.nod += gaze.x.y + Mathf.Clamp(head.x.x, -40, 45); p.tilt += Mathf.Clamp(head.x.z, -35, 35) + p.side * -.3f;
    }

    void Walk(in Stance.Pose p, float dt, float tall, float pace, bool held, float busy)
    {
        var root = rig.root; var spin = Quaternion.AngleAxis(p.spin, Vector3.up); float dur = n.step * Mathf.Lerp(1, .68f, pace / 2.4f) * (busy < 1 ? .62f : 1) * (Mathf.Abs(vel.spin) > 200 ? .55f : 1), yaw = root.eulerAngles.y + p.spin; Vector3 fast = go * tall; int pick = -1; float worst = 0;
        for (int i = 0; i < 2; i++)
        {
            var f = feet[i]; var rest0 = i == 0 ? p.footR : p.footL; float up = rest0.y; rest0.y = 0; if (p.kick <= 0) rest0 = f.aim = f.Down ? rest0 : Vector3.Lerp(f.aim, rest0, 1 - Mathf.Exp(-dt * 16)); var goal = root.position + root.rotation * (spin * rest0) * tall;
            if (!begun) { f.at = goal; f.yaw = yaw; continue; }
            if (i == 0 && p.kick > 0) { float k = Mathf.SmoothStep(0, 1, p.kick); if (f.s >= 1 || f.high >= 0) { f.from = f.at; f.high = -1; } f.s = .5f; if (k > .6f) f.from = Vector3.Lerp(f.from, goal - root.rotation * V(0, 0, rest0.z * .6f) * tall, 1 - Mathf.Exp(-dt * 10)); f.at = Vector3.Lerp(new(f.from.x, root.position.y, f.from.z), goal, k) + Vector3.up * (up * tall); f.yaw = yaw; f.pitch = Mathf.Lerp(f.pitch, 0, 1 - Mathf.Exp(-dt * 12)); continue; }
            if (f.high < 0) { f.from = f.at; f.s = 0; f.dur = .16f; f.high = 0; }
            float late = Mathf.DeltaAngle(f.yaw, yaw); if (Mathf.Abs(late) > 55) f.yaw = yaw - Mathf.Sign(late) * 55;
            if (!f.Down)
            {
                f.s = Mathf.Min(1, f.s + dt / Mathf.Max(f.dur, .05f)); float left = f.dur * (1 - f.s); f.to = goal + fast * (Aloft ? left * .5f : left + .55f * f.dur); float s = f.s, e = s * s * (3 - 2 * s), y0 = Mathf.Lerp(f.from.y, root.position.y, e), far = (f.to - f.from).magnitude / tall;
                f.at = Vector3.Lerp(f.from, f.to, e); f.at.y = y0 + Mathf.Sin(Mathf.Pow(s, .8f) * Mathf.PI) * (f.high + n.lift * Mathf.Clamp(far * 2.2f, .25f, 1.2f)) * tall; f.yaw += Mathf.DeltaAngle(f.yaw, yaw) * Mathf.Clamp01(dt / ((1 - f.s) * f.dur + dt));
                float ahead = Mathf.Clamp(Vector3.Dot(f.to - f.from, root.forward) / tall * 2.5f, -1, 1), peel = Mathf.Clamp01(far * 3); f.pitch = s < .45f ? Mathf.Sin(s / .45f * Mathf.PI) * 32 * peel * Mathf.Max(.3f, ahead) : Mathf.SmoothStep(0, 1, (s - .45f) / .45f) * -15 * ahead * peel;
                if (f.Down) { f.at.y = root.position.y; f.high = 0; sink.v += Vector3.up * (Mathf.Min(far, .8f) * (.35f + .5f * n.heavy) * n.bob); } continue;
            }
            f.pitch *= Mathf.Exp(-dt * 16); var gap = goal + fast * (dur * .5f) - f.at; gap.y = 0; float loose = Mathf.Lerp(n.loose, .045f, (rest - .5f) * 2) + (held ? .12f : 0), miss = gap.magnitude / tall / (loose + .5f * pace * dur), turned = Mathf.Abs(Mathf.DeltaAngle(f.yaw, yaw)) / (held ? 60 : 26); miss = Mathf.Max(miss, turned); if (miss > worst) { worst = miss; pick = i; }
            var hung = goal - f.at; hung.y = 0; if (f.tight || hung.magnitude > (pace > 1.5f ? .42f : .50f) * tall && (pace < 1.5f || Vector3.Dot(hung, fast) > 0)) { Begin(f, dur * .7f); pick = -1; worst = 9; }
        }
        if (pick >= 0 && worst > 1 && (feet[1 - pick].Down || feet[1 - pick].s > (pace > 1.8f ? .6f : .88f))) Begin(feet[pick], dur);
        static void Begin(Foot f, float time) { f.from = f.at; f.s = 0; f.dur = time; f.high = 0; }
    }
}
