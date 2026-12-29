using System.Linq;
using UnityEngine;

public partial class Enemy
{
    const float Rises = 2.1f; public Ragdoll Doll => doll; public bool Held => doll && doll.kept; public event System.Action<string> Cried;
    float Fells => Tuning.Topple * (Crest > 0 ? 1.6f : 1) * Mathf.Clamp(Mathf.Sqrt(Whole / 75), .8f, 1.4f); float calm, crashed = -9, bowled = -9; bool prone; Vector3 Spot0 => new(rig.hips.position.x, ground.y, rig.hips.position.z); public Vector3 Spot => Now == State.Down ? Spot0 : transform.position;

    public float Gap(Vector3 at, out Vector3 on)
    {
        float best = 9; on = Chest; foreach (var l in limbs) { if (l.gone) continue; Vector3 a = l.a.position, b = l.b.position + (l.past == Vector3.zero ? Vector3.zero : l.a.rotation * Vector3.up * l.past.magnitude), ab = b - a; var p = a + ab * Mathf.Clamp01(Vector3.Dot(at - a, ab) / Mathf.Max(ab.sqrMagnitude, .0001f)); float d = (at - p).magnitude - l.r * transform.lossyScale.y; if (d < best) { best = d; on = p + (at - p).normalized * (l.r * transform.lossyScale.y); } } return best;
    }

    public void Topple(Vector3 v)
    {
        if (Now == State.Dead) return; if (Now == State.Down) { if (doll) doll.Push(v); return; } if (Trips(v)) { Trip(v); return; }
        Ragdoll.Room(); rounds?.Done(this); taunt = null; stall = calm = 0; v = Vector3.ClampMagnitude(v, 6); if (doll) doll.Lift(); Go(State.Down); body.enabled = false; push = bent = sway = Vector3.zero; coat.EndSweep();
        doll = gameObject.AddComponent<Ragdoll>(); doll.alive = true; doll.Drop(rig, t => limbs.Any(l => l.gone && t.IsChildOf(l.root)), Whole, blades, ground.y, v, .9f * High, false, coat.skin, kind.name);
    }
    public void Cry(string what) => Cried?.Invoke(what);
    public void Fling(Vector3 v) { clock = 0; if (!doll) return; if (v.magnitude > 1.5f) doll.Thrown(); doll.Heave(v, .85f); if (v.magnitude > 2.5f) Cry("thrown"); }

    void Downed(float dt)
    {
        clock += dt; slowed -= dt; held -= dt; blind -= dt; Wounded(dt); if (Now != State.Down || !doll) return; if (frozen > 0) frozen -= dt;
        float thud = doll.Thump(), crash = doll.Crash(); if (thud > 0) Dusty(Flat0(Chest), .35f, thud); if (crash > Tuning.CrashFrom && Time.time > crashed + .4f) { crashed = Time.time; float hard = Mathf.InverseLerp(Tuning.CrashFrom, 9, crash); Sounds.Now?.Play("bash", Chest, .6f + .4f * hard); Harm(.2f + Tuning.CrashHurt * hard, Vector3.zero); if (Now != State.Down) return; }
        Bowl(); if (Now != State.Down) return; var at = Spot0; if (rig.hips.position.y < ground.y - 1.5f || at.magnitude > 32) { Die(Vector3.zero); return; }
        calm = doll.kept || !doll.Calm || frozen > 0 ? 0 : calm + dt; if (doll.kept) clock = 0; else if (frozen <= 0 && clock > .9f && (calm > .3f || doll.Rested > .75f + (GetInstanceID() & 3) * .15f && doll.Speed.magnitude < .5f || clock > 5)) GetUp();
    }
    Vector3 Flat0(Vector3 at) => new(at.x, ground.y, at.z);
    void Bowl()
    {
        if (!doll || !rounds || Time.time < bowled + .25f) return; var v = doll.Speed; float quick = v.magnitude; if (quick < 2.4f) return;
        for (int i = rounds.Alive.Count - 1; i >= 0; i--)
        {
            var o = rounds.Alive[i]; if (!o || o == this || !o.Alive || o.Now == State.Down || Mathf.Min(o.Gap(Chest, out _), o.Gap(rig.hips.position, out _)) > .30f) continue; bowled = Time.time; Sounds.Now?.Play("punch", o.Chest, 1, .9f); Effects.Now?.Punch((o.Chest + Chest) / 2, v, .7f, false); o.Topple(v * Mathf.Clamp(.65f * Whole / o.Whole, .3f, 1)); o.Harm(.3f, Vector3.zero); if (doll) doll.Push(v * -.35f); Harm(.3f, Vector3.zero); return;
        }
    }

    void GetUp()
    {
        Vector3 hip = rig.hips.position, flat = Vector3.ProjectOnPlane(rig.neck.position - hip, Vector3.up); prone = rig.Front.y < 0; if (flat.magnitude < .05f) flat = prone ? transform.forward : -transform.forward; if (Vector3.ProjectOnPlane(hip, Vector3.up).magnitude < 9) ground.y = 0;
        rig.Keep(); doll.Lift(); doll = null; transform.SetPositionAndRotation(new(hip.x, ground.y, hip.z), Quaternion.LookRotation((prone ? flat : -flat).normalized)); rig.Lay(); was = transform.position; motion = null; seated = false; Go(State.Rising); Rise(0);
    }
    public bool Floored => Now is State.Down or State.Stumbling; Vector3 away, plantR, plantL, liftFrom, liftTo; float pace, beat; int pacesAll, paces; bool aft, seated, rightFoot;
    bool Trips(Vector3 v) { float flat = Vector3.ProjectOnPlane(v, Vector3.up).magnitude; return Now is not (State.Down or State.Rising or State.Stumbling) && frozen <= 0 && !doll && flat > .8f && flat < Tuning.StumbleMost && v.y < flat * .4f && !limbs.Any(l => l.gone); }
    void Trip(Vector3 v)
    {
        rounds?.Done(this); taunt = null; away = Vector3.ProjectOnPlane(v, Vector3.up); float hard = away.magnitude; away /= hard; aft = Vector3.Dot(transform.forward, away) < .35f; pace = Mathf.Clamp(hard * .62f, 1.2f, 2.4f); pacesAll = hard > 2.9f ? 4 : 3; paces = 0; beat = 0; push = bent = sway = Vector3.zero; coat.EndSweep(); motion = null; Vector3 Flat(Transform t) => new(t.position.x, ground.y, t.position.z); plantR = Flat(rig.footR); plantL = Flat(rig.footL); rightFoot = Vector3.Dot(plantR - plantL, away) < 0; Go(State.Stumbling); Stride();
    }
    void Stride()
    {
        float side = rightFoot ? 1 : -1, last = paces == pacesAll - 1 ? .02f : .20f; liftFrom = rightFoot ? plantR : plantL; liftTo = transform.position + away * (pace * .21f + last * High) + (aft ? -1 : 1) * side * .16f * High * Vector3.Cross(Vector3.up, away); liftTo.y = ground.y;
    }
    void Stumble(float dt)
    {
        float tall = High; beat += dt; if (dt <= 0) return; var turn = Quaternion.LookRotation(aft ? -away : away); Vector3 In(Vector3 p) => transform.InverseTransformDirection(p - transform.position) / tall; void Slide(float v) { var to = transform.position + away * (v * dt); if (Vector3.ProjectOnPlane(to, Vector3.up).magnitude < 9 || Vector3.Dot(to, away) < 0) transform.position = to; }
        float s = Mathf.Sin(clock * 10.5f), c = Mathf.Cos(clock * 10.5f), back = aft ? -1 : 1; Stance.Pose p;
        if (paces < pacesAll)
        {
            float k = Mathf.Clamp01(beat / .21f), n = (paces + k) / pacesAll; pace = Mathf.MoveTowards(pace, 1, dt * 1.4f); Slide(pace); transform.rotation = Quaternion.RotateTowards(transform.rotation, turn, dt * 320); var foot = Vector3.Lerp(liftFrom, liftTo, Mathf.SmoothStep(0, 1, k)) + Vector3.up * (.10f * tall * Mathf.Sin(k * Mathf.PI)); if (rightFoot) plantR = foot; else plantL = foot;
            p = new() { right = V(.52f + .07f * c, 1.08f + .26f * s, .24f), left = V(-.56f - .07f * c, 1.12f - .28f * s, .22f), weapon = V(.55f, .25f + .5f * s, .65f), drop = .07f + .13f * n, lean = back * (7 + 17 * n), nod = aft ? 14 : 4, twist = 11 * s, side = 6 * c, toe = .01f, pitchR = rightFoot ? back * 14 * Mathf.Sin(k * Mathf.PI) : 0, pitchL = rightFoot ? 0 : back * 14 * Mathf.Sin(k * Mathf.PI) };
            if (k >= 1) { Sounds.Now?.Play("tread", foot, .8f); if (rightFoot) plantR = liftTo; else plantL = liftTo; rightFoot = !rightFoot; paces++; beat = 0; if (paces < pacesAll) Stride(); else if (!aft || rig.robe) { Dive(); return; } }
        }
        else
        {
            const float Drop = .38f; float k = Mathf.Clamp01(beat / Drop), q = k * k; bool sat = beat > Drop; float after = beat - Drop, rock = sat ? Mathf.Exp(-after * 4.5f) * Mathf.Cos(after * 11) : 0; Slide(sat ? 0 : pace * .55f * (1 - q)); float reach = Mathf.SmoothStep(0, 1, k * 1.15f);
            p = new() { right = Vector3.Lerp(V(.54f, .95f, .12f), V(.46f, .10f, -.14f), reach), left = Vector3.Lerp(V(-.54f, .92f, .06f), V(-.37f, .06f, -.34f), reach), weapon = Vector3.Lerp(V(.6f, .4f, .65f), V(.80f, .10f, .58f), reach), drop = Mathf.Lerp(.20f, .84f, q), lean = sat ? -27 - 14 * rock : Mathf.Lerp(-24, -41, q), nod = Mathf.Lerp(14, 24, k) - (sat ? 10 * Mathf.Clamp01(after * 2) : 0), face = sat ? 16 * Mathf.Sin(after * 10) * Mathf.Exp(-after * 2) : 0, high = Mathf.Clamp01(k * 1.5f), turnR = 8 * k, turnL = -30 * k, toe = .01f };
            Vector3 fr = In(plantR), fl = In(plantL); fr = V(Mathf.Lerp(fr.x, Mathf.Clamp(fr.x, .15f, .24f), q), 0, Mathf.Max(fr.z, .62f * q)); fl = V(Mathf.Lerp(fl.x, Mathf.Clamp(fl.x, -.26f, -.17f), q), 0, Mathf.Max(fl.z, .50f * q)); plantR = transform.position + transform.TransformDirection(fr) * tall; plantL = transform.position + transform.TransformDirection(fl) * tall;
            if (sat && after - dt <= 0) { Dusty(Flat0(rig.hips.position), .35f, .85f); Harm(.15f, Vector3.zero); if (Now != State.Stumbling) return; } if (after > .55f + (GetInstanceID() & 3) * .08f) { prone = false; seated = true; Go(State.Rising); Rise(0); return; }
        }
        pose = Stance.Pose.Mix(pose, p, 1 - Mathf.Exp(-dt * 17)); pose.footR = In(plantR); pose.footL = In(plantL); goal = pose; rig.Set(pose); rig.Clear(ground.y); was = transform.position;
    }
    void Dive() => Topple(away * (aft ? 2.0f : 2.7f));

    static readonly float[] Front = { 0, .20f, .38f, .54f, .70f, .85f, 1 }, Back = { 0, .22f, .36f, .54f, .74f, .89f, 1 }, Sat = { 0, .16f, .30f, .48f, .71f, .88f, 1 }; static readonly float[] Float = { 0, .30f, .62f, .85f, 1 }; float[] Beats => rig.robe ? Float : prone ? Front : seated ? Sat : Back; Stance.Pose[] steps;
    Stance.Pose[] Steps()
    {
        float tall = High; Vector3 In(Vector3 p) => transform.InverseTransformDirection(p - transform.position) / tall; Vector3 Sole(Transform f) { var q = In(f.position); return new(q.x, Mathf.Max(0, q.y - rig.ankle), q.z); } var up = transform.InverseTransformDirection(rig.neck.position - rig.hips.position); ready = Stance.Ready(kind.name);
        if (rig.robe) { Stance.Pose Tilt(float a, float hover, float limp) { var q = ready; q.roll = prone ? a : -a; q.drop = 1 - Mathf.Cos(a * Mathf.Deg2Rad) - hover; q.right = Vector3.Lerp(ready.right, V(.42f, .92f, .10f), limp); q.left = Vector3.Lerp(ready.left, V(-.42f, .90f, .08f), limp); q.nod = Mathf.Lerp(0, prone ? -20 : 25, limp); return q; } return new[] { Tilt(86, .10f, 1), Tilt(64, .16f, .9f), Tilt(24, .13f, .5f), Tilt(4, .05f, .1f), ready }; }
        var lie = new Stance.Pose { right = In(rig.handR.position), left = In(rig.handL.position), weapon = transform.InverseTransformDirection(rig.Weapon), footR = Sole(rig.footR), footL = Sole(rig.footL), pitchR = prone ? 62 : -10, pitchL = prone ? 62 : -10, toe = .01f, drop = .86f, lean = Mathf.Clamp(Mathf.Atan2(up.z, up.y) * Mathf.Rad2Deg, -86, 86), nod = prone ? 40 : -50 };
        if (!prone)
        {
            if (seated) lie = pose; Vector3 fr = V(Mathf.Clamp(lie.footR.x, .15f, .24f), 0, Mathf.Clamp(lie.footR.z, .38f, .50f)), fl = V(Mathf.Clamp(lie.footL.x, -.26f, -.17f), 0, Mathf.Clamp(lie.footL.z, .38f, .50f));
            Stance.Pose Feet(Stance.Pose p, float high) { p.footR = fr; p.footL = fl; p.high = high; p.turnR = 8 * high; p.turnL = -30 * high; p.toe = .01f; return p; }
            var sit = Feet(new() { right = V(.46f, .10f, -.14f), left = V(-.37f, .06f, -.34f), weapon = V(.80f, .10f, .58f), drop = .84f, lean = -20, twist = -8, nod = 12 }, 1); var fore = Feet(new() { right = V(.48f, .16f, .04f), left = V(-.38f, .06f, -.16f), weapon = V(.85f, .02f, .50f), drop = .80f, lean = 24, twist = -10, nod = 10, hips = V(0, 0, .05f) }, 1);
            var squat = Feet(new() { right = V(.50f, .36f, .36f), left = V(-.36f, .66f, .52f), weapon = V(.70f, -.14f, .70f), drop = .58f, lean = 50, nod = 8, hips = V(0, 0, .22f) }, .7f); var stand = Feet(new() { right = V(.44f, .56f, .42f), left = V(-.30f, .76f, .56f), weapon = V(.45f, -.30f, .84f), drop = .27f, lean = 40, twist = 6, nod = 6, hips = V(0, 0, .28f) }, .25f);
            settle = V(fl.x - ready.footL.x, 0, fl.z - ready.footL.z); var tall_ = Stance.Pose.Mix(stand.Shift(-settle), ready, .72f); tall_.right = V(.40f, .84f, .20f); tall_.weapon = ready.weapon.z < 0 ? V(.50f, .74f, .45f) : V(.35f, .10f, .93f); tall_.footR = ready.footR; tall_.footL = ready.footL; tall_.nod = 2; tall_.high = tall_.turnR = tall_.turnL = 0; return new[] { lie, sit, fore, squat, stand, tall_.Shift(settle), ready.Shift(settle) };
        }
        float thigh = (rig.shinR.position - rig.legR.position).magnitude / tall; var knee = In(rig.shinR.position); pin = V(Mathf.Clamp(knee.x, .09f, .22f), .065f, Mathf.Clamp(knee.z, -.60f, -.34f)); lie.knee = pin; Vector3 At(float x, float z) => V(x - rig.Hip.x, 0, z - rig.Hip.z); var under = V(pin.x - .15f, 0, pin.z - .04f);
        var one = new Stance.Pose { right = V(.30f, .06f, .36f), left = V(-.28f, .05f, .38f), weapon = V(.35f, .04f, .94f), footR = pin + V(0, .035f, -.50f), footL = V(-.14f, .11f, pin.z - .46f), pitchR = 60, pitchL = 60, toe = .01f, drop = .60f, lean = 64, nod = 26, hips = At(rig.Hip.x, pin.z + .36f), knee = pin, plant = 1 };
        var two = new Stance.Pose { right = V(.30f, .07f, pin.z + .60f), left = V(-.27f, .05f, pin.z + .62f), weapon = V(.35f, .06f, .93f), footR = pin + V(0, .035f, -.50f), footL = V(-.14f, .12f, pin.z - .42f), pitchR = 60, pitchL = 58, toe = .01f, drop = .46f, lean = 80, nod = 16, hips = At(rig.Hip.x, pin.z + .04f), knee = pin, plant = 1 };
        var kneel = new Stance.Pose { right = V(.42f, .36f, .20f), left = V(-.25f, .70f, .42f), weapon = V(.35f, -.22f, .90f), footR = V(.13f, .07f, -.45f), footL = V(-.22f, 0, .32f), pitchR = 56, toe = .01f, drop = .45f, lean = 32, twist = 4, nod = 14, knee = V(.15f, .065f, .04f), plant = 1 };
        var push = new Stance.Pose { right = V(.42f, .54f, .24f), left = V(-.24f, .72f, .42f), weapon = V(.35f, -.34f, .86f), footR = V(.13f, .07f, -.45f), footL = kneel.footL, pitchR = 50, toe = .01f, drop = .26f, lean = 40, twist = 8, nod = 8, hips = V(-.02f, 0, .14f), knee = V(.15f, .30f, .20f) };
        var step = V(kneel.footL.x - ready.footL.x, 0, kneel.footL.z - ready.footL.z); settle = under + step; var up_ = Stance.Pose.Mix(push.Shift(-step), ready, .72f); up_.right = V(.40f, .84f, .20f); up_.weapon = ready.weapon.z < 0 ? V(.50f, .74f, .45f) : V(.35f, .10f, .93f); up_.footR = ready.footR; up_.footL = ready.footL; up_.pitchR = 0; up_.nod = 2; up_.plant = 0; long_ = thigh; return new[] { lie, one, two, kneel.Shift(under), push.Shift(under), up_.Shift(settle), ready.Shift(settle) };
    }
    Vector3 pin, settle; float long_;
    void Plant()
    {
        if (pose.plant <= 0 || rig.robe) return; float w = Mathf.Clamp01(pose.plant); var hip = rig.Hip + pose.hips; float x = hip.x - pose.knee.x, z = hip.z - pose.knee.z, y = pose.knee.y + Mathf.Sqrt(Mathf.Max(.0004f, long_ * long_ - x * x - z * z)); pose.drop = Mathf.Lerp(pose.drop, rig.Hip.y - y, w);
        var ankle = pose.footR + Vector3.up * rig.ankle; var to = ankle - pose.knee; ankle = pose.knee + to.normalized * (rig.Leg - long_); pose.footR = Vector3.Lerp(pose.footR, ankle - Vector3.up * rig.ankle, w);
    }
    float eases = .24f;
    void Rise(float dt)
    {
        if (dt <= 0) { settle = Vector3.zero; steps = Steps(); pose = steps[0]; } ready = Stance.Ready(kind.name); float t = clock / (Rises * Mathf.Clamp(Mathf.Sqrt(Whole / 75), .75f, 1.3f)); int i = 0; while (i < Beats.Length - 2 && t > Beats[i + 1]) i++; float k = Mathf.Clamp01((t - Beats[i]) / (Beats[i + 1] - Beats[i]));
        if (settle != Vector3.zero && i >= Beats.Length - 4) { transform.position += transform.TransformDirection(settle) * High; for (int n = 0; n < steps.Length; n++) steps[n] = steps[n].Shift(-settle); pose = pose.Shift(-settle); settle = Vector3.zero; }
        var to = Stance.Pose.Mix(steps[i], steps[i + 1], Mathf.Lerp(k, Ease(k), .7f)); if (!rig.robe) for (int side = 0; side < 2; side++) { Vector3 a = side == 0 ? steps[i].footR : steps[i].footL, b = side == 0 ? steps[i + 1].footR : steps[i + 1].footL; float lift = Mathf.Min(.09f, new Vector2(a.x - b.x, a.z - b.z).magnitude * .3f) * Mathf.Sin(k * Mathf.PI); if (side == 0) to.footR.y += lift; else to.footL.y += lift; }
        pose = dt <= 0 ? to : Stance.Pose.Mix(pose, to, 1 - Mathf.Exp(-dt * 16)); Plant(); float deep = Mathf.Clamp((.03f - pose.right.y) * High / Mathf.Max(Blades, .2f), -1, .9f); if (pose.weapon.normalized.y < deep) { var flat = V(pose.weapon.x, 0, pose.weapon.z + .02f).normalized; pose.weapon = flat * Mathf.Sqrt(1 - deep * deep) + Vector3.up * deep; } goal = pose; var face = Vector3.ProjectOnPlane(player.Head - transform.position, Vector3.up); if (t > .62f && blind <= 0 && face.magnitude > .1f) { float turn = Vector3.SignedAngle(transform.forward, face, Vector3.up); transform.RotateAround(rig.robe ? transform.position : rig.footL.position, Vector3.up, Mathf.Clamp(turn, -dt * 130, dt * 130)); }
        rig.Set(pose); if (dt <= 0) { float far = Mathf.InverseLerp(50, 150, rig.Astray); eases = prone ? Whole < 50 ? Mathf.Lerp(.36f, .60f, far) : .24f : Mathf.Lerp(.24f, .56f, far); } if (!seated) rig.Melt(1 - Ease(t / (rig.robe ? .5f : eases))); if (rig.robe && t < .9f && Random.value < dt * 40) Effects.Now?.Wisp(6, rig.hips.position + Random.insideUnitSphere * .4f, Vector3.up * .8f, .16f); rig.Clear(ground.y); was = transform.position; if (t < 1.1f) return;
        body.enabled = true; stall = 0; begun = false; lastHilt = lastTip = Vector3.zero; restless = Mathf.Max(restless, .5f); goal = pose = ready; Go(path.Count > 0 ? State.Coming : State.Waiting); turned = 0;
    }
}
