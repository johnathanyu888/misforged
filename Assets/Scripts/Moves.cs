using System.Collections.Generic;
using UnityEngine;

public class Form
{
    public enum Part { Blade, Shield, Pommel, Foot, Staff, Body, None }
    public struct Key { public float u; public Stance.Pose p; }
    public string name; public Part with; public float tell = 1, strike = .24f, rest = .95f, cut = .5f, step = .12f, leap, side, high, jerk; public int mix, arm; public int[] links = new int[0]; public Key[] keys;

    public bool Casts => with == Part.None;
    public float Tell(float windup, bool quick) => Mathf.Max(.46f, windup * tell * (quick ? .74f : 1));
    float When(int i, float wind) { float u = keys[i].u; return u <= 1 ? u * wind : u <= 2 ? wind + (u - 1) * strike : wind + strike + (u - 2) * rest; }

    public Stance.Pose At(float t, float wind)
    {
        if (jerk > 0 && t < wind) { float beat = 2 * Mathf.PI * 3 / wind; t -= Mathf.Sin(t * beat) / beat * jerk; }
        int i = Seg(t + .045f, wind, out var h), feet = Mathf.Min(Seg(t + .10f, wind, out _) + 1, keys.Length - 1), j = Seg(t + .02f, wind, out var c), k = Seg(t, wind, out var a), m = Seg(t - .012f, wind, out var w); ref readonly var f = ref keys[feet].p;
        ref readonly var h0 = ref P(i - 1); ref readonly var h1 = ref P(i); ref readonly var h2 = ref P(i + 1); ref readonly var h3 = ref P(i + 2); ref readonly var c0 = ref P(j - 1); ref readonly var c1 = ref P(j); ref readonly var c2 = ref P(j + 1); ref readonly var c3 = ref P(j + 2); ref readonly var a0 = ref P(k - 1); ref readonly var a1 = ref P(k); ref readonly var a2 = ref P(k + 1); ref readonly var a3 = ref P(k + 2);
        return new Stance.Pose
        {
            footR = new(f.footR.x, 0, f.footR.z), footL = f.footL, kick = c.Of(c0.kick, c1.kick, c2.kick, c3.kick), hips = h.Of(h0.hips, h1.hips, h2.hips, h3.hips), drop = h.Of(h0.drop, h1.drop, h2.drop, h3.drop), yaw = h.Of(h0.yaw, h1.yaw, h2.yaw, h3.yaw), spin = h.Of(h0.spin, h1.spin, h2.spin, h3.spin),
            twist = c.Of(c0.twist, c1.twist, c2.twist, c3.twist), lean = c.Of(c0.lean, c1.lean, c2.lean, c3.lean), side = c.Of(c0.side, c1.side, c2.side, c3.side), nod = c.Of(c0.nod, c1.nod, c2.nod, c3.nod), right = a.Of(a0.right, a1.right, a2.right, a3.right), left = a.Of(a0.left, a1.left, a2.left, a3.left), both = a.Of(a0.both, a1.both, a2.both, a3.both), grip = a.Of(a0.grip, a1.grip, a2.grip, a3.grip), shield = a.Of(a0.shield, a1.shield, a2.shield, a3.shield), pitchR = c.Of(c0.pitchR, c1.pitchR, c2.pitchR, c3.pitchR),
            weapon = w.Of(P(m - 1).weapon, P(m).weapon, P(m + 1).weapon, P(m + 2).weapon).normalized
        }.Kicked(c.Of(c0.footR, c1.footR, c2.footR, c3.footR));
    }

    ref Stance.Pose P(int i) => ref keys[Mathf.Clamp(i, 0, keys.Length - 1)].p;
    int Seg(float t, float wind, out Curve c) { int i = 0; while (i < keys.Length - 2 && t > When(i + 1, wind)) i++; float b = When(i, wind), d = When(i + 1, wind); c = new(b - When(Mathf.Max(i - 1, 0), wind), d - b, When(Mathf.Min(i + 2, keys.Length - 1), wind) - d, d > b ? Mathf.Clamp01((t - b) / (d - b)) : 1); return i; }

    readonly struct Curve
    {
        readonly float before, span, after, a, b, c, d;
        public Curve(float before, float span, float after, float t) { this.before = before; this.span = span; this.after = after; float q = t * t, r = q * t; a = 2 * r - 3 * q + 1; b = (r - 2 * q + t) * span; c = 3 * q - 2 * r; d = (r - q) * span; }
        static float Slope(float x, float y, float dx, float dy) { if (dx <= 1e-4f || dy <= 1e-4f || x * y <= 0) return 0; float u = 2 * dy + dx, v = dy + 2 * dx; return (u + v) / (u * dx / x + v * dy / y); }
        public float Of(float p, float q, float r, float s) => a * q + b * Slope(q - p, r - q, before, span) + c * r + d * Slope(r - q, s - r, span, after);
        public Vector3 Of(Vector3 p, Vector3 q, Vector3 r, Vector3 s) => new(Of(p.x, q.x, r.x, s.x), Of(p.y, q.y, r.y, s.y), Of(p.z, q.z, r.z, s.z));
    }

    public float Aside(float size, float blade)
    {
        if (with != Part.Blade || side != 0) return 0; if (high > .9f) return leap > 0 ? 0 : -8; Key at = keys[0]; float best = 9; foreach (var k in keys) if (Mathf.Abs(k.u - 1 - cut) < best) { best = Mathf.Abs(k.u - 1 - cut); at = k; } var spot = Quaternion.AngleAxis(at.p.spin, Vector3.up) * (at.p.right * size + at.p.weapon.normalized * (blade * .67f)); return Mathf.Clamp(Mathf.Atan2(spot.x, Mathf.Max(spot.z, .5f)) * Mathf.Rad2Deg, -18, 18);
    }

    public float Reach(float size, float blade, float ankle)
    {
        Key at = keys[0]; float best = 9; foreach (var k in keys) if (Mathf.Abs(k.u - 1 - cut) < best) { best = Mathf.Abs(k.u - 1 - cut); at = k; } var p = at.p; var spin = Quaternion.AngleAxis(p.spin, Vector3.up); Vector3 fist = spin * p.right * size, way = spin * p.weapon.normalized;
        return with switch { Part.Shield => p.left.z * size + .19f, Part.Pommel => fist.z + .12f, Part.Foot => p.footR.z * size + .02f, Part.Staff => fist.z - .02f, Part.Body => .60f, _ => Mathf.Max(fist.z + way.z * blade * .67f, .72f) - .05f };
    }
}

public static class Forms
{
    static Vector3 V(float x, float y, float z) => new(x, y, z);
    static readonly Dictionary<string, Form[]> made = new(), idle = new(); static readonly Dictionary<string, Stance.Pose[]> guards = new();

    static Form.Key K(float u, Vector3 right, Vector3 weapon, Vector3 left, float twist, float lean, float drop, Vector3 footR, Vector3 footL, float hip = 0, float side = 0) => new() { u = u, p = new() { right = right, weapon = weapon.normalized, left = left, twist = twist, yaw = twist * .45f, lean = lean, drop = drop, footR = footR, footL = footL, hips = V(0, 0, hip), side = side } };
    static Form.Key K(float u, Stance.Pose p) => new() { u = u, p = p };

    static Form Slash(string who, string name, float angle, float big = 1, float high = 1.30f, bool two = false)
    {
        var ready = Stance.Ready(who); bool small = who == "Goblin", guard = who == "Knight"; float c = Mathf.Cos(angle * Mathf.Deg2Rad), s = Mathf.Sin(angle * Mathf.Deg2Rad), over = Mathf.InverseLerp(.1f, -.9f, c), flat = Mathf.Abs(c), deep = small ? .10f : 0, rise = small ? .42f : -.02f, tuck = (small ? .05f : .17f) * Mathf.Max(0, Mathf.Max(-c, -s)); if (small) high += .16f;
        Vector3 mid = V(.14f, 1.30f, 0), shield = V(-.24f, 1.14f, .36f); Vector3 S(float x, float y, float z) => mid + V(c * x, s * y, z); Vector3 L(Vector3 v) => guard ? Vector3.Lerp(v, shield, .75f) : v;
        Vector3 fR = Vector3.Lerp(V(.20f, 0, -.28f), V(.20f, 0, .02f), over), fL = Vector3.Lerp(V(-.15f, 0, .20f), V(-.19f, 0, .10f), over), gR = Vector3.Lerp(V(.19f, 0, -.10f), V(.18f, 0, .46f), over), gL = Vector3.Lerp(V(-.15f, 0, .48f), V(-.18f, 0, -.06f), over); float coil = (c >= 0 ? Mathf.Lerp(20, 46, flat) : -46 * flat) * big;
        var keys = new[] {
            K(0, ready),
            K(.28f, S(-.06f, -.10f, .30f), V(-c * .3f, .35f, .9f), L(V(-.24f, 1.16f, .34f)), -coil * .25f, 6, .06f + deep, fR, fL, .03f),
            K(.72f, S(.42f * big, .33f * big, Mathf.Lerp(-.14f, .24f, over)), V(c * .72f, s * .45f + .30f, -.62f), L(V(-.22f - .16f * over, 1.20f - .16f * over, .40f - .30f * over)), coil, 2 - 13 * Mathf.Max(0, s), .05f + deep + .05f * Mathf.Max(0, -s), fR, fL, -.08f, c * 8),
            K(1, S(.46f * big, .36f * big, Mathf.Lerp(-.19f, .20f, over)), V(c * .74f, s * .45f + .22f, -.72f), L(V(-.22f - .17f * over, 1.21f - .17f * over, .42f - .34f * over)), coil * 1.12f, 0 - 15 * Mathf.Max(0, s), .07f + deep + .06f * Mathf.Max(0, -s), fR, fL, -.10f, c * 10),
            K(1.5f, V(.14f - c * .05f, high - .04f, .72f - tuck), V(-c * .06f, rise, 1), L(V(-.34f, 1.06f, .16f)), -coil * .30f, 15 + 7 * s, .13f + deep, gR, gL, .08f),
            K(2, S(-.46f, -.40f, .46f - tuck), V(-c * .92f, -s * .62f, .30f), L(Vector3.Lerp(V(-.42f, .98f, -.06f), V(-.48f, 1.10f, .06f), over)), -coil * .95f, 19 + 15 * s, .17f + deep, gR, gL, .10f, c * -9),
            K(2.16f, S(-.50f, -.46f, .30f - tuck * .6f), V(-c * .85f, -s * .60f, Mathf.Lerp(.20f, -.42f, flat)), L(Vector3.Lerp(V(-.44f, .96f, -.12f), V(-.50f, 1.12f, 0), over)), -coil * 1.08f, 20 + 17 * s, .19f + deep, gR, gL, .08f, c * -11),
            K(2.45f, S(-.40f, -.40f, .30f), V(-c * .70f, -s * .4f, .25f), L(V(-.36f, 1.02f, .10f)), -coil * .7f, 9 + 6 * s, .10f + deep, gR, gL, .02f),
            K(3, ready) };
        if (two) for (int i = 1; i < keys.Length - 1; i++) { keys[i].p.both = 1; keys[i].p.grip = -.20f; }
        return new Form { name = name, keys = keys, side = Mathf.Abs(c) < .3f ? 0 : c, high = s };
    }

    static Form Thrust(string who, string name, float high = 1.28f, float lunge = .46f, bool two = false)
    {
        var ready = Stance.Ready(who); bool small = who == "Goblin", guard = who == "Knight"; float deep = small ? .08f : 0, rise = small ? .45f : 0; if (small) high += .10f; var L = guard ? V(-.24f, 1.18f, .38f) : V(-.26f, 1.22f, .42f);
        Vector3 fR = V(.20f, 0, -.30f), fL = V(-.14f, 0, .18f), gR = V(.19f, 0, -.16f), gL = V(-.13f, 0, lunge); var keys = new[] {
            K(0, ready), K(.30f, V(.32f, 1.16f, .22f), V(-.05f, .22f, .97f), L, 18, 8, .08f + deep, fR, fL, .02f), K(.75f, V(.38f, 1.02f, -.14f), V(-.16f, .12f + rise * .5f, .98f), L, 46, 2, .10f + deep, fR, fL, -.12f), K(1, V(.39f, 1.01f, -.18f), V(-.17f, .12f + rise * .5f, .98f), L, 50, 0, .13f + deep, fR, fL, -.14f),
            K(1.3f, V(.30f, 1.04f, .26f), V(-.10f, .10f + rise, 1), V(-.34f, 1.14f, .22f), 14, 8, .15f + deep, fR, gL, -.02f), K(1.6f, V(.27f, high - .02f, .74f), V(-.02f, rise, 1), V(-.36f, 1.04f, .02f), -18, 13, .15f + deep, gR, gL, .10f), K(2, V(.36f, high, .73f), V(0, rise, 1), V(-.42f, 1.02f, -.10f), -28, 17, .17f + deep, gR, gL, .14f), K(2.22f, V(.33f, high - .03f, .68f), V(.02f, rise + .04f, 1), V(-.40f, 1.02f, -.08f), -24, 16, .16f + deep, gR, gL, .12f), K(2.55f, V(.34f, 1.06f, .30f), V(-.05f, .22f, .97f), L, 16, 8, .09f + deep, gR, gL, 0), K(3, ready) };
        if (guard) for (int i = 4; i < 8; i++) keys[i].p.left = V(-.34f, 1.10f, .20f); if (two) for (int i = 1; i < 9; i++) { keys[i].p.both = 1; keys[i].p.grip = .26f; } return new Form { name = name, keys = keys, cut = .6f, strike = .22f, step = .28f, side = .3f };
    }

    static Form Whirl(string who, string name, float high = 1.24f, bool two = false)
    {
        var ready = Stance.Ready(who); bool small = who == "Goblin"; float deep = small ? .10f : 0, rise = small ? .40f : .02f; if (small) high += .16f; Vector3 fR = V(.18f, 0, -.10f), fL = V(-.18f, 0, .10f), arm = V(.46f, high, .34f), blade = V(.78f, rise, .62f), L = V(-.44f, 1.16f, .06f);
        var keys = new[] { K(0, ready), K(.34f, V(-.10f, 1.10f, .30f), V(-.80f, -.10f, .40f), V(-.36f, 1.06f, .14f), -34, 8, .10f + deep, fR, fL), K(.70f, V(.22f, 1.02f, .26f), V(-.10f, -.80f, .50f), V(-.34f, 1.08f, .20f), 6, 12, .15f + deep, fR, fL), K(1, V(.44f, 1.14f, -.04f), V(.75f, -.10f, -.55f), V(-.36f, 1.14f, .24f), 34, 8, .13f + deep, fR, fL), K(1.5f, arm, blade, L, -6, 7, .10f + deep, fR, fL), K(2, V(.10f, high, .62f), V(-.55f, rise, .80f), L, -30, 9, .12f + deep, fR, fL), K(2.25f, V(-.14f, 1.16f, .52f), V(-.90f, -.05f, .20f), V(-.46f, 1.08f, -.04f), -42, 11, .13f + deep, fR, fL), K(3, ready) };
        float[] turn = { 0, 38, -60, -205, -412, -455, -418, -360 }; for (int i = 0; i < keys.Length; i++) { keys[i].p.spin = turn[i]; if (two && i > 0 && i < 7) { keys[i].p.both = 1; keys[i].p.grip = -.20f; } } return new Form { name = name, keys = keys, strike = .34f, rest = 1.05f, step = .20f, side = 1 };
    }

    static Form Kick(string who, string name)
    {
        var ready = Stance.Ready(who); Vector3 fR = V(.20f, 0, -.24f), fL = V(-.12f, 0, .16f), hold = V(.44f, 1.16f, -.02f), up = V(.40f, .60f, -.62f); var keys = new[] { K(0, ready), K(.40f, V(.40f, 1.12f, .10f), up, V(-.30f, 1.20f, .30f), 22, 10, .10f, fR, fL, -.06f), K(.80f, hold, up, V(-.30f, 1.24f, .36f), 26, 2, .08f, V(.10f, .30f, .12f), fL, .02f), K(1, hold, up, V(-.28f, 1.26f, .38f), 22, -5, .06f, V(.09f, .46f, .16f), fL, .04f), K(1.5f, V(.48f, 1.10f, -.10f), V(.55f, .50f, -.60f), V(-.40f, 1.20f, .20f), -14, -17, .05f, V(.03f, .84f, .76f), fL, .12f), K(2, V(.50f, 1.08f, -.10f), V(.55f, .50f, -.60f), V(-.42f, 1.18f, .16f), -10, -12, .07f, V(.04f, .78f, .72f), fL, .12f), K(2.3f, V(.44f, 1.08f, .08f), V(.35f, .70f, -.30f), V(-.36f, 1.10f, .28f), 0, 8, .10f, V(.10f, .34f, .30f), fL, .12f), K(2.6f, V(.40f, 1.06f, .14f), up, V(-.34f, 1.06f, .26f), -10, 12, .12f, V(.16f, 0, .34f), V(-.16f, 0, -.04f), .06f), K(3, ready) };
        float[] k = { 0, 0, 1, 1, 1, 1, .5f, 0, 0 }, toe = { 0, 0, 25, -10, -78, -70, 0, 0, 0 }; for (int i = 0; i < keys.Length; i++) { keys[i].p.kick = k[i]; keys[i].p.pitchR = toe[i]; keys[i].p.yaw = keys[i].p.twist * -.4f; } return new Form { name = name, keys = keys, with = Form.Part.Foot, strike = .20f, step = .10f, high = -.6f };
    }

    static Form Bash(string who, string name)
    {
        var ready = Stance.Ready(who); Vector3 fR = V(.20f, 0, -.28f), fL = V(-.15f, 0, .16f), gR = V(.18f, 0, -.12f), gL = V(-.14f, 0, .44f), blade = V(.30f, .70f, -.62f), arm = V(.46f, 1.10f, -.04f);
        var keys = new[] { K(0, ready), K(.35f, arm, V(.10f, .80f, .30f), V(-.22f, 1.14f, .40f), 18, 8, .09f, fR, fL), K(.78f, arm, blade, V(-.32f, 1.10f, .14f), -34, 10, .16f, fR, fL, -.10f), K(1, arm, blade, V(-.33f, 1.10f, .10f), -40, 12, .19f, fR, fL, -.12f), K(1.5f, V(.44f, 1.08f, -.14f), blade, V(-.08f, 1.30f, .54f), 34, 14, .10f, gR, gL, .12f), K(2, V(.46f, 1.06f, -.16f), blade, V(-.06f, 1.34f, .58f), 42, 17, .10f, gR, gL, .15f), K(2.35f, arm, blade, V(-.16f, 1.22f, .44f), 30, 10, .10f, gR, gL, .06f), K(3, ready) };
        float[] face = { 0, 0, -10, -14, 24, 30, 14, 0 }; for (int i = 0; i < keys.Length; i++) keys[i].p.shield = face[i]; return new Form { name = name, keys = keys, with = Form.Part.Shield, strike = .22f, step = .42f, side = -.3f };
    }

    static Form Ram(string who, string name)
    {
        var ready = Stance.Ready(who); Vector3 fR = V(.20f, 0, -.30f), fL = V(-.15f, 0, .18f), gR = V(.18f, 0, -.14f), gL = V(-.14f, 0, .40f), arm = V(.46f, 1.02f, -.10f), blade = V(.35f, -.12f, -.92f), tuck = V(-.08f, 1.16f, .34f); var keys = new[] { K(0, ready), K(.32f, V(.40f, 1.02f, .12f), V(.30f, -.30f, .60f), V(-.34f, 1.06f, .30f), 6, 4, .06f, fR, fL), K(.74f, arm, blade, V(-.18f, 1.14f, .32f), 24, 16, .14f, fR, fL, -.10f), K(1, arm, blade, tuck, 30, 20, .17f, fR, fL, -.12f), K(1.5f, arm, blade, tuck, 62, 34, .15f, gR, gL, .24f, -5), K(2, arm, blade, V(-.06f, 1.18f, .36f), 68, 30, .13f, gR, gL, .26f, -7), K(2.35f, V(.46f, 1.00f, -.06f), V(.60f, -.30f, .10f), V(-.36f, 1.10f, .26f), 34, 12, .12f, gR, gL, .06f), K(3, ready) };
        for (int i = 3; i < 6; i++) keys[i].p.yaw = 20; return new Form { name = name, keys = keys, with = Form.Part.Body, side = -.4f };
    }

    static Form Pommel(string who, string name)
    {
        var ready = Stance.Ready(who); var L = who == "Knight" ? V(-.26f, 1.12f, .32f) : V(-.34f, 1.10f, .24f); Vector3 fR = V(.19f, 0, -.20f), fL = V(-.15f, 0, .16f), gR = V(.18f, 0, .26f), gL = V(-.16f, 0, .06f); var keys = new[] { K(0, ready), K(.35f, V(.30f, 1.26f, .26f), V(-.20f, .90f, .30f), L, 14, 6, .06f, fR, fL), K(.78f, V(.40f, 1.50f, -.06f), V(-.10f, .72f, -.68f), L, 40, -4, .05f, fR, fL, -.06f), K(1, V(.41f, 1.52f, -.10f), V(-.12f, .66f, -.75f), L, 44, -6, .07f, fR, fL, -.08f), K(1.5f, V(.08f, 1.42f, .66f), V(.10f, .55f, -.83f), V(-.40f, 1.02f, .06f), -26, 16, .10f, gR, gL, .12f), K(2, V(.02f, 1.30f, .68f), V(.16f, .62f, -.76f), V(-.42f, 1.0f, .02f), -34, 22, .12f, gR, gL, .13f), K(2.4f, V(.20f, 1.22f, .36f), V(.10f, .95f, -.20f), L, -8, 12, .09f, gR, gL, .05f), K(3, ready) };
        return new Form { name = name, keys = keys, with = Form.Part.Pommel, strike = .20f, rest = .85f, step = .24f, high = .6f };
    }

    static Form Fly(Form m, float step, float leap, float strike, float cut) { m.step = step; m.leap = leap; m.strike = strike; m.cut = cut; for (int i = 0; i < m.keys.Length; i++) { ref var k = ref m.keys[i]; if (Mathf.Abs(k.u - 1.5f) < .01f) k.u = 1 + cut; if (k.u is > .5f and <= 1) { k.p.drop += .16f; k.p.lean += 16; k.p.hips.z -= .03f; } if (k.u is > 2 and < 2.4f) k.p.drop += .12f; } return m; }
    static Form Run(Form m, float step, float strike, float cut) { m.step = step; m.strike = strike; m.cut = cut; for (int i = 0; i < m.keys.Length; i++) { ref var k = ref m.keys[i]; if (Mathf.Abs(k.u - 1.5f) < .01f) k.u = 1 + cut; if (k.u is > .5f and <= 1) { k.p.drop += .09f; k.p.lean += 12; } } return m; }
    static Form Late(Form m, float tell) { m.tell = tell; var k = new List<Form.Key>(m.keys); var held = k[2]; held.u = .40f; k.RemoveAt(1); k[1] = held; m.keys = k.ToArray(); return m; }
    static Form Then(Form m, params int[] next) { m.links = next; return m; }

    static Form Cast(string name, int mix, int arm, params Form.Key[] keys) { var all = new List<Form.Key> { K(0, Stance.Ready("Wizard")) }; all.AddRange(keys); all.Add(K(3, Stance.Ready("Wizard"))); return new Form { name = name, with = Form.Part.None, mix = mix, arm = arm, strike = 0, rest = 1.0f, step = 0, keys = all.ToArray() }; }
    static Form.Key C(float u, Vector3 left, Vector3 right, Vector3 staff, float twist, float lean, float drop = 0, float hip = 0, float side = 0, float nod = 0) { var k = K(u, right, staff, left, twist, lean, drop, V(.12f, 0, -.10f), V(-.12f, 0, .14f), hip, side); k.p.nod = nod; return k; }

    static Form[] Wizardry()
    {
        Vector3 R = V(.42f, 1.14f, .26f), up = V(.03f, 1, .02f);
        var push = new Form { name = "staff push", with = Form.Part.Staff, tell = .5f, strike = .20f, rest = .85f, step = .20f, keys = new[] { K(0, Stance.Ready("Wizard")), C(.45f, V(-.20f, 1.16f, .30f), V(.28f, 1.12f, .14f), V(-.90f, .30f, .20f), 14, -2, .05f, -.05f), C(1, V(-.20f, 1.18f, .10f), V(.30f, 1.16f, .02f), V(-1, .16f, .06f), 18, -8, .09f, -.10f), C(1.5f, V(-.20f, 1.30f, .60f), V(.20f, 1.28f, .60f), V(-1, .10f, .02f), 0, 17, .06f, .18f), C(2, V(-.20f, 1.34f, .62f), V(.20f, 1.32f, .62f), V(-1, .10f, .04f), -4, 22, .08f, .20f), C(2.35f, V(-.22f, 1.22f, .40f), V(.26f, 1.20f, .36f), V(-.80f, .50f, .10f), 0, 8, .04f, .05f), K(3, Stance.Ready("Wizard")) } }; for (int i = 1; i < 6; i++) { push.keys[i].p.both = 1; push.keys[i].p.grip = .44f; }
        var swing = Slash("Wizard", "staff sweep", 14); swing.tell = .62f; swing.step = .16f;
        return new[] {
            Cast("hurl", 1, 0, C(.18f, V(-.30f, .78f, .24f), R, up, 14, 12, .06f, -.04f), C(.48f, V(-.30f, 1.86f, -.06f), V(.44f, 1.10f, .20f), V(.25f, .95f, .10f), -26, -10, .02f, -.08f, -4, -14), C(.84f, V(-.32f, 1.90f, -.14f), V(.45f, 1.08f, .18f), V(.28f, .95f, .08f), -32, -13, .04f, -.10f, -5, -16), C(1, V(-.10f, 1.36f, .58f), V(.46f, 1.12f, .02f), V(.20f, .95f, -.10f), 24, 17, .06f, .10f, 3), C(2.12f, V(.02f, 1.06f, .50f), V(.46f, 1.12f, 0), V(.20f, .95f, -.12f), 30, 20, .08f, .08f, 4, 4), C(2.5f, V(-.24f, 1.02f, .42f), R, up, 6, 8, .03f)),
            Cast("backhand", 2, 1, C(.22f, V(.14f, 1.24f, .42f), V(.44f, 1.12f, .10f), V(.10f, 1, -.10f), 24, 6, .03f), C(.52f, V(-.74f, 1.36f, .04f), V(.40f, 1.16f, .32f), V(-.12f, 1, .12f), -34, -2, .05f, -.05f, -7), C(.84f, V(-.78f, 1.38f, -.02f), V(.40f, 1.17f, .34f), V(-.14f, 1, .14f), -40, -3, .06f, -.06f, -9), C(1, V(-.04f, 1.30f, .62f), V(.46f, 1.12f, .06f), V(.16f, 1, -.08f), 22, 10, .05f, .08f, 4), C(2.14f, V(.26f, 1.28f, .46f), V(.48f, 1.12f, -.02f), V(.22f, 1, -.14f), 40, 10, .05f, .06f, 6), C(2.5f, V(-.16f, 1.14f, .46f), R, up, 14, 5, .02f)),
            Cast("scoop", 4, 1, C(.26f, V(-.34f, .72f, .16f), V(.42f, 1.10f, .28f), up, -10, 18, .12f, 0, -5, 10), C(.56f, V(-.70f, 1.22f, -.10f), V(.40f, 1.18f, .36f), V(-.05f, 1, .15f), -30, 0, .07f, -.04f, -10), C(.84f, V(-.77f, 1.40f, -.04f), V(.40f, 1.20f, .38f), V(-.08f, 1, .16f), -36, -5, .05f, -.07f, -11), C(1, V(-.16f, 1.46f, .60f), V(.45f, 1.12f, .12f), V(.10f, 1, -.04f), 16, 8, .02f, .09f), C(2.16f, V(-.14f, 1.62f, .50f), V(.45f, 1.12f, .10f), V(.12f, 1, -.06f), 20, 2, 0, .06f, 0, -8), C(2.55f, V(-.34f, 1.10f, .48f), R, up, 0, 3)),
            Cast("staff slam", 8, 0, C(.30f, V(-.26f, 1.04f, .36f), V(.36f, 1.36f, .30f), up, -4, -2, 0, -.02f), C(.56f, V(-.24f, 1.94f, .06f), V(.36f, 1.56f, .30f), V(0, 1, .04f), -10, -9, -.03f, -.05f, 0, -12), C(.84f, V(-.24f, 1.96f, .04f), V(.36f, 1.60f, .30f), V(0, 1, .04f), -12, -11, -.04f, -.06f, 0, -14), C(1, V(-.16f, 1.22f, .60f), V(.36f, 1.04f, .38f), V(0, 1, .02f), 6, 17, .15f, .06f, 0, 6), C(2.14f, V(-.16f, 1.16f, .58f), V(.36f, 1.02f, .38f), V(0, 1, .02f), 8, 20, .18f, .05f, 0, 8), C(2.6f, V(-.32f, 1.06f, .48f), R, up, 0, 6, .05f)),
            Cast("staff call", 3, 0, C(.24f, V(-.28f, 1.10f, .40f), V(.40f, 1.05f, .34f), V(-.10f, 1, .20f), 10, 8, .06f), C(.54f, V(-.20f, 1.98f, .14f), V(.38f, 1.66f, .16f), V(-.16f, 1, .10f), -6, -12, -.02f, -.08f, 0, -22), C(.84f, V(-.18f, 2.00f, .10f), V(.37f, 1.70f, .14f), V(-.20f, 1, .10f), -8, -15, -.03f, -.10f, 0, -24), C(1, V(-.22f, 1.40f, .60f), V(.24f, 1.44f, .46f), V(-.10f, .42f, .90f), 4, 15, .06f, .10f), C(2.10f, V(-.26f, 1.36f, .58f), V(.24f, 1.40f, .50f), V(-.10f, .32f, .94f), 6, 18, .08f, .12f), C(2.55f, V(-.36f, 1.12f, .46f), V(.38f, 1.18f, .30f), V(0, .9f, .35f), 0, 6, .02f)),
            Cast("wide gather", 6, 1, C(.20f, V(-.10f, 1.10f, .50f), V(.30f, 1.14f, .40f), V(-.20f, 1, .10f), 8, 6, .04f), C(.40f, V(-.44f, .98f, .34f), V(.50f, 1.18f, .22f), V(.40f, .90f, .10f), -12, 2, .05f, 0, -4), C(.62f, V(-.76f, 1.34f, .10f), V(.62f, 1.36f, .10f), V(.60f, .80f, .05f), -18, -8, .01f, -.06f, 0, -8), C(.84f, V(-.79f, 1.42f, .04f), V(.64f, 1.40f, .06f), V(.64f, .76f, .02f), -20, -11, 0, -.08f, 0, -10), C(1, V(-.12f, 1.32f, .62f), V(.30f, 1.24f, .46f), V(-.10f, 1, .10f), 6, 14, .05f, .10f), C(2.16f, V(-.06f, 1.26f, .58f), V(.26f, 1.22f, .48f), V(-.14f, 1, .12f), 8, 16, .06f, .09f), C(2.6f, V(-.34f, 1.10f, .46f), R, up, 0, 5, .01f)),
            push, swing };
    }

    public static Form[] For(string who)
    {
        if (made.TryGetValue(who, out var all)) return all; Form S(string n, float a, float big = 1, float high = 1.30f, bool two = false) => Slash(who, n, a, big, high, two);
        all = who switch
        {
            "Skeleton" => new[] { Then(S("chop", 86), 1), Then(S("slash", 34, 1.1f), 2), Then(S("backhand", 150), 0, 3), S("reap", -38, 1.05f, 1.16f), Thrust(who, "jab"), Whirl(who, "flail") },
            "Goblin" => new[] { Then(S("bop", 72), 2), Then(S("swat", 12, 1.1f), 2), Then(S("backswat", 170), 1, 0), Fly(S("pounce", 88, 1.05f), 1.15f, .34f, .42f, .74f), Run(S("scamper", -28, 1.1f, 1.24f), 1.10f, .40f, .72f), Whirl(who, "tumble swing"), Thrust(who, "poke") },
            "Bandit" => new[] { Then(S("shoulder chop", 58, 1.1f), 2), Then(S("haymaker", 14, 1.2f), 2), Then(S("backfist", 168, 1.05f), 0, 5), Kick(who, "boot"), Thrust(who, "prod", 1.30f, .40f), S("uppercut", -58, 1.1f, 1.18f), Late(S("held chop", 84, 1.12f), 1.5f), Run(S("rush", 30, 1.1f), 1.0f, .36f, .68f) },
            "HauntedArmor" => new[] { Then(S("cleave", 84, 1.1f, 1.30f, true), 2), Then(S("mow", 8, 1.15f, 1.24f, true), 2), Then(S("return", 172, 1.1f, 1.24f, true), 1, 0), Thrust(who, "lance", 1.24f, .50f, true), Run(Ram(who, "trample"), 1.35f, .50f, .70f), S("drag", -56, 1.1f, 1.16f), Whirl(who, "millstone", 1.22f) },
            "Knight" => new[] { Then(S("overhead", 80), 2), Then(S("right cut", 42), 2, 3), Then(S("left cut", 146), 1, 4), Thrust(who, "thrust"), Then(Bash(who, "shield bash"), 0, 3), S("low cut", -32, 1, 1.12f), Then(Pommel(who, "pommel"), 2) },
            _ => Wizardry()
        };
        if (who == "Skeleton") foreach (var m in all) { m.jerk = .75f; m.rest = 1.0f; } if (who == "HauntedArmor") foreach (var m in all) { m.rest = 1.15f; m.strike *= 1.12f; } if (who == "Goblin") foreach (var m in all) { m.strike *= .92f; m.rest = .80f; } return made[who] = all;
    }

    static Stance.Pose With(Stance.Pose p, Vector3 right, Vector3 weapon, Vector3 left, float twist, float lean, float drop, bool swap = false, float side = 0) { p.right = right; p.weapon = weapon.normalized; p.left = left; p.twist = twist; p.yaw = twist * .3f; p.lean = lean; p.drop = drop; p.side = side; if (swap) (p.footR.z, p.footL.z) = (p.footL.z, p.footR.z); return p; }

    public static Stance.Pose[] Guards(string who)
    {
        if (guards.TryGetValue(who, out var g)) return g; var r = Stance.Ready(who); return guards[who] = who switch
        {
            "Skeleton" => new[] { r, With(r, V(.44f, 1.30f, -.02f), V(.10f, .88f, -.42f), V(-.24f, 1.10f, .40f), 28, 6, .07f), With(r, V(.30f, .82f, .26f), V(-.45f, -.30f, .84f), V(-.36f, .86f, .06f), -6, 17, .10f, true, 5), With(r, V(.38f, 1.02f, .24f), V(-.10f, .30f, .95f), V(-.40f, .98f, .02f), 26, 9, .05f, false, -5) },
            "Goblin" => new[] { r, With(r, V(.40f, 1.26f, .02f), V(.20f, .80f, -.55f), V(-.36f, 1.00f, .36f), 26, 18, .22f), With(r, V(.40f, .74f, .20f), V(.45f, -.35f, .80f), V(-.40f, .74f, .24f), -8, 26, .26f, true), With(r, V(.30f, 1.06f, .40f), V(-.30f, .80f, .45f), V(-.40f, 1.12f, .20f), -14, 10, .15f, true, -6) },
            "Bandit" => new[] { r, With(r, V(.42f, .92f, .14f), V(.35f, -.50f, .78f), V(-.30f, 1.00f, .22f), 20, 4, .05f, false, 4), With(r, V(.34f, 1.36f, .06f), V(.25f, .75f, -.60f), V(-.26f, 1.18f, .40f), 26, 8, .09f), With(r, V(.30f, 1.08f, .36f), V(-.55f, .72f, .40f), V(-.40f, 1.02f, .10f), -20, 5, .06f, true, -4) },
            "HauntedArmor" => new[] { r, With(r, V(.44f, .84f, -.10f), V(.32f, -.62f, -.68f), V(-.38f, .92f, .24f), 34, 14, .09f), With(r, V(.28f, 1.02f, .24f), V(-.52f, .30f, .80f), V(-.24f, 1.06f, .40f), 16, 9, .07f), With(r, V(.40f, 1.12f, .02f), V(-.10f, .90f, .30f), V(-.40f, .88f, .10f), 20, 5, .05f, true) },
            "Knight" => new[] { r, With(r, V(.40f, 1.42f, .02f), V(-.05f, .80f, -.55f), V(-.22f, 1.16f, .40f), 36, 6, .09f), With(r, V(.42f, 1.02f, .06f), V(-.16f, .12f, .97f), V(-.18f, 1.20f, .40f), 38, 10, .12f), With(r, V(.40f, .92f, .22f), V(-.20f, -.40f, .88f), V(-.26f, 1.04f, .36f), 18, 6, .06f, true) },
            _ => new[] { r, With(r, V(.44f, 1.20f, .20f), V(.18f, 1, .08f), V(-.46f, 1.34f, .30f), -18, 0, 0), With(r, V(.34f, 1.10f, .38f), V(-.14f, 1, .16f), V(-.22f, 1.02f, .50f), 14, 6, .02f, true), With(r, V(.46f, 1.12f, .22f), V(.10f, 1, .04f), V(-.52f, .92f, .22f), -4, -3, 0, false, -3) }
        };
    }

    public static Form Taunt(string who, int which)
    {
        if (!idle.TryGetValue(who, out var all)) { var r = Stance.Ready(who); Form T(float time, params Form.Key[] k) { var l = new List<Form.Key> { K(0, r) }; l.AddRange(k); l.Add(K(3, r)); return new Form { name = "taunt", strike = 0, rest = time * .5f, tell = time * .5f, keys = l.ToArray() }; } Form.Key G(float u, Stance.Pose p, float nod = 0, float tilt = 0) { p.nod = nod; return K(u, p); }
            all = idle[who] = who switch
            {
                "Skeleton" => new[] { T(1.6f, G(.3f, With(r, V(.40f, .84f, .12f), V(.10f, -.70f, .70f), V(-.42f, .84f, .04f), 0, 22, .12f), 24), G(.62f, With(r, V(.48f, 1.02f, -.06f), V(.60f, -.10f, .40f), V(-.52f, 1.06f, -.04f), 18, -8, .02f), -16), G(1, With(r, V(.42f, .92f, .10f), V(.20f, -.50f, .80f), V(-.44f, .90f, .06f), -20, 8, .06f)), G(2.4f, With(r, V(.40f, .90f, .12f), V(.15f, -.48f, .85f), V(-.40f, .92f, .10f), 16, 9, .06f))) },
                "Goblin" => new[] { T(1.3f, G(.35f, With(r, V(.36f, 1.42f, .10f), V(.10f, .95f, .10f), V(-.40f, 1.36f, .14f), 0, 4, .08f), -10), G(.65f, With(r, V(.40f, 1.02f, .30f), V(.20f, .60f, .60f), V(-.42f, 1.00f, .30f), 10, 26, .26f), 6), G(1, With(r, V(.36f, 1.44f, .10f), V(-.10f, .95f, .10f), V(-.40f, 1.38f, .14f), -10, 4, .07f), -10), G(2.3f, With(r, V(.42f, .98f, .28f), V(.25f, .65f, .50f), V(-.40f, .94f, .32f), 8, 24, .25f), 4)) },
                "Bandit" => new[] { T(1.7f, G(.3f, With(r, V(.40f, 1.14f, .20f), V(.10f, .95f, .20f), V(-.40f, 1.24f, .40f), 10, -4, .02f), -8), G(.62f, With(r, V(.42f, 1.12f, .20f), V(.80f, .30f, .40f), V(-.22f, 1.32f, .30f), 6, -5, .02f), -8), G(1, With(r, V(.42f, 1.10f, .22f), V(.10f, -.80f, .55f), V(-.40f, 1.24f, .42f), 10, -5, .02f), -8), G(2.3f, With(r, V(.42f, 1.12f, .20f), V(-.60f, .50f, .55f), V(-.22f, 1.32f, .30f), 8, -4, .02f), -6)) },
                "HauntedArmor" => new[] { T(2.2f, G(.4f, With(r, V(.40f, 1.00f, .20f), V(-.10f, .90f, .30f), V(-.42f, 1.00f, .20f), -8, 0, .03f), -6), G(.75f, With(r, V(.38f, 1.24f, .26f), V(-.04f, 1, .10f), V(-.44f, 1.02f, .16f), -10, -4, .01f), -10), G(1, With(r, V(.38f, .98f, .28f), V(-.04f, 1, .06f), V(-.42f, .96f, .16f), -4, 9, .09f), 4), G(2.4f, With(r, V(.38f, 1.00f, .26f), V(-.10f, .90f, .30f), V(-.40f, .92f, .14f), 0, 8, .07f))) },
                "Knight" => new[] { T(1.5f, G(.35f, With(r, V(.34f, 1.20f, .20f), V(-.60f, .60f, .40f), V(-.20f, 1.14f, .40f), 20, 6, .07f)), G(.6f, With(r, V(.18f, 1.24f, .40f), V(-.85f, .35f, .35f), V(-.20f, 1.12f, .42f), 6, 8, .08f)), G(.8f, With(r, V(.34f, 1.22f, .24f), V(-.65f, .60f, .35f), V(-.20f, 1.14f, .40f), 18, 6, .07f)), G(1, With(r, V(.18f, 1.24f, .40f), V(-.85f, .35f, .35f), V(-.20f, 1.12f, .42f), 6, 9, .09f)), G(2.3f, With(r, V(.38f, 1.20f, .20f), V(-.45f, .75f, .40f), V(-.20f, 1.14f, .40f), 22, 6, .07f))) },
                _ => new[] { T(2.2f, G(.35f, With(r, V(.42f, 1.14f, .26f), V(.10f, 1, .02f), V(-.14f, 1.10f, .46f), 6, 3, .01f)), G(.7f, With(r, V(.46f, 1.18f, .16f), V(.22f, 1, -.02f), V(-.56f, 1.36f, .28f), -20, -3, 0), -8), G(1, With(r, V(.46f, 1.18f, .16f), V(.18f, 1, 0), V(-.48f, 1.56f, .24f), -22, -5, 0), -12), G(2.4f, With(r, V(.42f, 1.14f, .26f), V(.06f, 1, .02f), V(-.34f, 1.20f, .44f), -8, 1, 0))) }
            }; }
        return all[which % all.Length];
    }
}
