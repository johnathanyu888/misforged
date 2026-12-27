using System.Collections.Generic;
using UnityEngine;

public partial class Enemy
{
    static readonly List<Enemy> None = new();
    Motion motion; Form[] moves; Form move, taunt; Stance.Pose goal; Stance.Pose[] guards; int before = -1, struck = -1, plan, guard, sees; float turned, wind, dash, mood, tauntFor, seeFor, reelHigh, reelSide; bool begun, rolls, leapt, recoil; Vector3 lastA, lastB;
    public bool Planted(bool right) => motion != null && motion.Down(right); public bool Live => Now == State.Striking && !landed;
    public int Brew { get; private set; } public string Doing => move?.name ?? ""; public Form[] Moveset => moves ??= Forms.For(kind.name);

    public void Do(int which) { plan = which; chains = 0; feints = false; Attack(which, false); }
    public float Want(Form m) => Near(m) + m.step * transform.lossyScale.y;
    float Near(Form m) => m.Reach(rig.size, blades, rig.ankle) * transform.lossyScale.y;

    void Turning(State next)
    {
        moves ??= Forms.For(kind.name); if (motion == null || next == State.Striking || next == State.Recovering) return;
        turned = next switch { State.Guarding => 34, State.Reeling => 26, State.Dodging => 24, State.Winding => quick ? 14 : 11, _ => kind.name == "HauntedArmor" ? 5.5f : 8 }; if (next != State.Waiting && next != State.Coming) taunt = null;
    }

    bool Can(Form m) { if (m.with != Form.Part.Shield) return true; if (!rig.shield) return false; foreach (var l in limbs) if (l.gone && rig.shield.IsChildOf(l.root)) return false; return true; }

    int Choose(float far, bool near = false)
    {
        bool wizard = kind.name == "Wizard", close = far < 1.7f; var s = player.sword; bool armedYou = s && s.Held; float side = 0, high = 0; if (armedYou) { side = Vector3.Dot(s.Middle - player.Head, Vector3.Cross(Vector3.up, Facing)) > 0 ? 1 : -1; high = Mathf.Clamp((s.Middle.y - player.Head.y + .45f) * 3, -1, 1); }
        int best = 0; float most = -99; for (int i = 0; i < moves.Length; i++)
        {
            var m = moves[i]; if (!Can(m) || i == blow && move != null || wizard && m.Casts == close || near && m.step > .6f || !wizard && i == struck) continue; if (m.mix is 3 or 6 && !(rounds && rounds.round > 5) && m.Casts) continue;
            float score = Random.Range(0, 1.6f) - (i == before ? .7f : 0) + .9f * Skill * m.side * side - .5f * Skill * m.high * high; if (!m.Casts) { float gap = far - Want(m); score -= gap < -.35f ? 1 : 0; if (m.step > .6f) score += far > 1.9f ? .5f : -1; if (Open && m.tell * kind.windup > .9f) score += .4f; if (far < 1.15f && m.with is Form.Part.Shield or Form.Part.Foot or Form.Part.Pommel) score += .5f; }
            if (score > most) { most = score; best = i; }
        }
        return best;
    }
    int Follow(float far) { for (int i = 0, n = move.links.Length, k = n > 0 ? Random.Range(0, n) : 0; i < n; i++) { int m = move.links[(k + i) % n]; if (m != struck && Can(moves[m])) return m; } return Choose(far, true); }

    public float Nearing => Now == State.Winding ? Mathf.Clamp01(clock / Mathf.Max(wind, .1f)) : 0;
    void Launch(float far) { struck = blow; dash = Mathf.Clamp(far - Near(move), 0, move.step * transform.lossyScale.y * 1.3f + .12f) / (move.strike * move.cut); if (move.leap > 0) motion?.Leap(move.strike * Mathf.Min(1, move.cut + .12f), move.leap); (lastA, lastB) = Striker(out _); }

    Stance.Pose Idle(float dt, float far)
    {
        guards ??= Forms.Guards(kind.name); if (taunt != null) { tauntFor += dt; if (tauntFor < taunt.tell + taunt.rest) return taunt.At(tauntFor, taunt.tell); taunt = null; mood = .5f; }
        if (held > 0 || (mood -= dt) > 0) return ready; float calmness = kind.name switch { "Goblin" => .55f, "HauntedArmor" => 1.7f, "Bandit" => .8f, _ => 1 }; mood = Random.Range(.8f, 2.4f) * calmness;
        if (Now == State.Waiting && far > 1.9f && clock > .4f && restless > .45f && Random.value < .22f) { taunt = Forms.Taunt(kind.name, 0); tauntFor = 0; motion?.Cut(7); return taunt.At(0, taunt.tell); }
        guard = (guard + Random.Range(1, guards.Length)) % guards.Length; ready = guards[guard]; motion?.Cut(kind.name switch { "Goblin" => 13, "HauntedArmor" => 4.5f, "Wizard" => 5, _ => 7.5f }); return ready;
    }
    Stance.Pose Stalk(float dt, float far) { var p = Idle(dt, far); p.lean += 6; p.drop += .03f; return p; }

    void Look(float dt) { if ((seeFor -= dt) > 0) return; seeFor = Random.Range(.35f, 1.5f); float r = Random.value; sees = r < .5f ? 0 : r < .8f ? 1 : 2; }
    Vector3 Eyes { get { var s = player.sword; if (Now is State.Winding or State.Striking || sees == 0 || !s || !s.Held) return player.Head; return sees == 1 ? s.Body.position + s.Body.rotation * s.tip : s.Body.position; } }

    void Animate(float dt, Vector3 v)
    {
        motion ??= new Motion(rig, kind.name, GetInstanceID() % 89) { blade = blades / rig.size }; var (ease, busy) = Now switch { State.Winding => (.35f, .45f), State.Striking => (0f, 0f), State.Recovering => (.55f, .6f), State.Reeling => (.4f, 1f), State.Dodging => (0f, .9f), _ => (1f, 1f) };
        pose = motion.Step(pose, dt, v, ease, busy, held > 0, Eyes, bent, blind > 0); rig.Set(pose); pose.twist -= bent.x; pose.lean -= bent.y; pose.spin = Mathf.DeltaAngle(0, pose.spin); pose.roll = 0;
    }

    float Bound(float t)
    {
        if (kind.name == "Wizard") return 3.6f * Mathf.Sin(Mathf.Clamp01(t / .46f) * Mathf.PI); if (rolls) return 3.1f * Mathf.Clamp01(t * 12) * Mathf.Clamp01((.60f - t) * 6); if (t < .06f) return 0;
        if (!leapt) { leapt = true; motion?.Leap(.30f, kind.mass < 40 ? .16f : .07f); } return 4.9f * Mathf.Clamp01(1.12f - (t - .06f) / .34f);
    }
    Stance.Pose Ducking(float t)
    {
        var p = guards == null ? ready : guards[0]; var way = transform.InverseTransformDirection(hop); float yaw = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
        if (kind.name == "Wizard") { float s = Ease(t / .46f), d = Mathf.Sin(s * Mathf.PI); p.spin = (way.x < 0 ? -360 : 360) * s; p.right += V(.10f, .10f, -.10f) * d; p.left = Vector3.Lerp(p.left, V(-.62f, 1.40f, .10f), d); p.weapon = V(.30f * d, 1, 0); p.lean += 8 * d; p.drop += .05f * d; p.side = way.x * 9 * d; return p; }
        if (rolls)
        {
            if (!leapt && t > .05f) { leapt = true; motion?.Leap(.46f, 0); } bool back = Mathf.Abs(yaw) > 100; float s = Mathf.Clamp01((t - .05f) / .46f), d = Mathf.Min(Ease(t / .10f), Ease((.60f - t) / .14f)); p.spin = (back ? Mathf.DeltaAngle(180, yaw) : yaw) * d; p.roll = (back ? -360 : 360) * Mathf.SmoothStep(0, 1, s);
            p.drop = Mathf.Lerp(p.drop, .50f, d); p.lean = Mathf.Lerp(p.lean, 62, d); p.nod = 35 * d; p.right = Vector3.Lerp(p.right, V(.24f, .56f, .30f), d); p.left = Vector3.Lerp(p.left, V(-.22f, .54f, .32f), d); p.weapon = Vector3.Lerp(p.weapon, V(-.5f, -.2f, .7f), d); return p;
        }
        float load = Mathf.Sin(Mathf.Clamp01(t / .12f) * Mathf.PI), fly = Mathf.Sin(Mathf.Clamp01((t - .04f) / .36f) * Mathf.PI), land = Mathf.Sin(Mathf.Clamp01((t - .32f) / .16f) * Mathf.PI); p.drop += .14f * load + .03f * fly + .12f * land; p.lean += way.z * 15 * fly + 10 * land + 8 * load; p.side = way.x * 16 * fly - way.x * 7 * load; p.twist += way.x * -16 * fly; p.right += V(.05f, .08f, -way.z * .10f) * fly; p.left += V(-.12f, .14f, .10f) * fly; return p;
    }

    void Reeled() { recoil = Now == State.Striking && landed; bool struck = Time.time < hitAt + .05f; var at = struck ? transform.InverseTransformDirection(hitOn - Chest) / High : Vector3.zero; reelHigh = struck ? Mathf.Clamp01((at.y + .15f) / .35f) : .6f; reelSide = struck ? Mathf.Clamp(at.x / .2f, -1, 1) : 0; if (recoil) motion?.Jolt(Vector3.back, Vector3.up * .1f, .5f); }
    Stance.Pose Reel()
    {
        Stance.Pose p, end = guards == null ? ready : guards[0]; float x = reel.x, z = reel.z; end.drop += .08f; end.lean += 8; Vector3 fR = V(.19f, 0, -.16f), fL = V(-.17f, 0, .12f);
        if (recoil) p = new() { right = V(.50f, 1.50f, -.14f), left = V(-.50f, 1.24f, .10f), weapon = V(.45f, .72f, -.55f), drop = .09f, twist = 38, yaw = 12, lean = -13, hips = V(0, 0, -.08f), side = 6, nod = 8 };
        else if (reelHigh < .35f) p = new() { right = V(.40f, .92f, .22f), left = V(-.08f, 1.02f, .26f), weapon = V(.5f, -.4f, .7f), drop = .17f, twist = reelSide * 20, yaw = reelSide * 14, lean = 32 + 6 * z, side = x * 12 + reelSide * 8, nod = 18, hips = V(0, 0, -.08f) };
        else if (z > .4f) p = new() { right = V(.44f, .94f, .30f), left = V(-.42f, 1.02f, .38f), weapon = V(.4f, -.3f, .8f), drop = .13f, twist = x * -20, lean = 27, side = x * 14, nod = -12, hips = V(0, 0, .06f) };
        else p = new() { right = V(.52f, 1.26f + .12f * reelHigh, .10f), left = V(-.50f, 1.30f + .10f * reelHigh, .20f), weapon = V(.62f, .55f, .10f), drop = .08f, twist = x * -26 + reelSide * z * -30, yaw = x * -10, lean = 19 * z - 4, side = x * 22, nod = -16 * reelHigh, hips = V(x * .05f, 0, -.05f) };
        p.footR = fR; p.footL = fL; float t = clock, sag = Mathf.Sin(Mathf.Clamp01((t - .16f) / .5f) * Mathf.PI); p.drop += .05f * sag; p.lean += 9 * sag; p.side += Mathf.Sin(t * 11) * 4 * Mathf.Exp(-t * 2); return Stance.Pose.Mix(p, end, Ease((t - .38f) / .60f));
    }

    (Vector3 a, Vector3 b) Striker(out float r)
    {
        float k = High; var fist = rig.handR.position; r = .05f * k; switch (move.with)
        {
            case Form.Part.Shield: r = .12f * k; var c = rig.shield.position; return (c - transform.up * (.20f * k), c + transform.up * (.20f * k));
            case Form.Part.Pommel: r = .06f * k; return (fist, fist - rig.Weapon * (.14f * k));
            case Form.Part.Foot: r = .07f * k; return (rig.footR.position, rig.footR.position + rig.footR.rotation * rig.Sole(rig.footR) * V(0, -.02f, .16f) * k);
            case Form.Part.Staff: r = .09f * k; return (fist - rig.Weapon * (.10f * k), fist + rig.Weapon * (.60f * k));
            case Form.Part.Body: r = .17f * k; return (rig.chest.position, rig.armL.position);
            default: return (fist, fist + rig.Weapon * Blades);
        }
    }
    public (Vector3 a, Vector3 b) Reaching => Striker(out _);
    void Thump()
    {
        var (a, b) = Striker(out float r); var s = player.sword; if (!landed && s && s.Held && move.with is Form.Part.Shield or Form.Part.Pommel or Form.Part.Staff) { Vector3 h = s.Body.position + s.Body.rotation * s.hilt, e = s.Body.position + s.Body.rotation * s.tip; if (PlayerBody.Closest(a, b, h, e, out var on) < r + .04f) { landed = true; Effects.Now?.Land(Hit.Clang, on, transform.forward * 4); s.Knock(.45f, on, transform.forward * 2); s.Wear(1); Stagger(-transform.forward * 1.1f); } }
        if (!landed && target.Hit(lastA, lastB, a, b, r, out _, out var at)) { landed = true; rounds?.Hurt(kind.harm * .6f, at, transform.forward * 3); } lastA = a; lastB = b;
    }
}
