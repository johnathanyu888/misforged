using System.Collections.Generic;
using UnityEngine;

public partial class Enemy
{
    class Style { public float wits, guard, dodge, patience, flank, chain, feint, nerve; }
    static readonly Dictionary<string, Style> Styles = new()
    {
        ["Skeleton"] = new() { wits = .16f, guard = .15f, dodge = 0, patience = 1.1f, flank = 10, chain = .1f, feint = 0, nerve = 1 },
        ["Goblin"] = new() { wits = .05f, guard = 0, dodge = .70f, patience = .6f, flank = 55, chain = .15f, feint = .15f, nerve = .25f },
        ["Bandit"] = new() { wits = .07f, guard = .30f, dodge = .40f, patience = .8f, flank = 40, chain = .35f, feint = .45f, nerve = .5f },
        ["HauntedArmor"] = new() { wits = .18f, guard = .10f, dodge = 0, patience = 1.2f, flank = 0, chain = .55f, feint = 0, nerve = 1 },
        ["Knight"] = new() { wits = .06f, guard = .75f, dodge = .08f, patience = .9f, flank = 20, chain = .5f, feint = .2f, nerve = .9f },
        ["Wizard"] = new() { wits = .10f, guard = 0, dodge = .55f, patience = .8f, flank = 25, chain = 0, feint = 0, nerve = .4f }
    };
    Style mind; float sawFor, sawAt = -9, restless, dodgedAt = -9, wary; bool answered, feints, quick, riposte; int chains; Vector3 hop, guardWay;
    float Skill => Mathf.Clamp(.70f + .06f * (rounds ? rounds.round : 4), .7f, 1.15f);
    float Full => kind.health;

    void Sense(float dt)
    {
        wary -= dt; if (blind > 0 || !player) return; var s = player.sword;
        if (s && s.Held) See(s.Body.position + s.Body.rotation * s.tip, s.TipWay, 1.7f, dt); else if (s && s.Flying && !s.Coming) See(s.Middle, s.Speed, 6, dt);
        foreach (var f in Spell.Flying) if (f && !f.foe && f.speed.sqrMagnitude > 1) See(f.transform.position, f.speed, 7, dt);
    }

    public void See(Vector3 at, Vector3 speed, float range, float dt)
    {
        var to = Chest - at; float quickness = speed.magnitude; if (quickness < 4.5f || to.magnitude > range || Vector3.Dot(speed, to) <= 0) return; bool shot = range > 2; if (shot && Vector3.ProjectOnPlane(to, speed / quickness).magnitude > .9f) return;
        if (Time.time > sawAt + .35f) { sawFor = 0; answered = false; } sawAt = Time.time; sawFor += dt; if (answered || sawFor < mind.wits || held > 0 || Now is not (State.Waiting or State.Closing)) return; answered = true;
        float r = Random.value, dodge = Time.time < dodgedAt + 2 ? 0 : mind.dodge * Skill, guard = shot || !armed ? 0 : mind.guard * Skill; if (r < dodge) Hop(shot ? speed : Vector3.zero); else if (r < dodge + guard) { guardWay = transform.InverseTransformDirection(speed).normalized; Leave(State.Guarding); }
    }

    void Leave(State next) { rounds?.Done(this); Go(next); }

    void Hop(Vector3 from)
    {
        var back = Vector3.ProjectOnPlane(transform.position - player.Head, Vector3.up).normalized; var side = Vector3.Cross(Vector3.up, from == Vector3.zero ? back : from).normalized * (Random.value < .5f ? 1 : -1); hop = from == Vector3.zero ? (back + side * Random.Range(.1f, .7f)).normalized : side;
        if (Physics.SphereCast(transform.position + Vector3.up * .8f, .25f, hop, out var hit, 1.1f, 1 << Sword.Stops) && !hit.collider.GetComponentInParent<Enemy>()) hop = Vector3.Reflect(hop, Vector3.ProjectOnPlane(hit.normal, Vector3.up).normalized); dodgedAt = Time.time; rolls = kind.name switch { "Goblin" => Random.value < .45f, "Bandit" => Random.value < .25f, _ => false }; leapt = false; Leave(State.Dodging);
    }

    Stance.Pose Guard()
    {
        var bar = Vector3.Cross(Vector3.forward, new Vector3(guardWay.x, guardWay.y, 0)); if (bar.sqrMagnitude < .05f) bar = Vector3.up; bar.Normalize(); bool flat = Mathf.Abs(bar.y) < .6f; if (flat ? bar.x > 0 : bar.y < 0) bar = -bar;
        var p = ready; p.right = flat ? V(.34f, 1.52f, .36f) : V(-guardWay.x * .26f + .04f, 1.12f, .46f); p.left = V(-.20f, 1.20f, .36f); p.weapon = (bar + Vector3.forward * .15f).normalized; p.drop += .05f; p.lean -= 4; p.twist = guardWay.x * 14; p.side = guardWay.x * 5; if (kind.name == "Knight") p.left = V(-.16f + guardWay.x * -.06f, 1.30f - guardWay.y * .08f, .44f); return p;
    }

    bool Blocks(Vector3 h, Vector3 e, float len, out Vector3 on) { var fist = rig.handR.position; on = default; return Now == State.Guarding && armed && clock > .05f && PlayerBody.Closest(h, e, fist, fist + rig.Weapon * Blades, out on) < .15f; }

    void Blocked(Vector3 u, float force, Vector3 on) { if (force > 12) { Stagger(u.normalized * 2); return; } push += Vector3.ProjectOnPlane(u, Vector3.up).normalized * .8f; Rock(u * .35f, on); riposte = true; clock = Mathf.Min(clock, .30f); }

    Vector3 Facing { get { var f = Vector3.ProjectOnPlane(player.Aiming, Vector3.up).normalized; return f == Vector3.zero ? Vector3.forward : f; } }
    bool Open => !player.sword.Held || player.sword.Tip > 6 && (player.sword.Middle - Chest).magnitude > 1.2f || Vector3.Dot(Facing, (transform.position - player.Head).normalized) < .2f;

    void Attack(int which, bool fast) { before = blow; blow = which; move = moves[which]; quick = fast; landed = met = false; wind = move.Tell(kind.windup, fast) * Mathf.Lerp(1.12f, .80f, Mathf.Clamp01(((rounds ? rounds.round : 4) - 1) / 7f)) * (raging ? .82f : 1); castSide = move.arm; Brew = move.mix; Go(State.Winding); }
    void Begin() { chains = Random.value < mind.chain * Skill ? rounds && rounds.round >= 6 ? 2 : 1 : 0; feints = !riposte && moves[plan].step < .6f && Random.value < mind.feint * Skill; Attack(plan, riposte); riposte = false; }

    Vector3 Circle(Vector3 way, float far)
    {
        float now = Vector3.SignedAngle(Facing, -way, Vector3.up), want = rounds ? rounds.Post(this, mind.flank) : now; float turn = Mathf.Clamp(Mathf.DeltaAngle(now, want) * .05f, -1, 1); return Vector3.Cross(Vector3.up, -way) * (turn * kind.pace * .85f + Mathf.Sin(Time.time * .4f + GetInstanceID()) * .18f);
    }

    bool Clear() { foreach (var o in rounds.Alive) if (o && o != this && o.Alive && PlayerBody.Closest(Chest, player.Head, o.transform.position, o.Chest + Vector3.up * .3f, out _) < .4f) return false; return true; }

    public void SawFall() { if (Random.value > mind.nerve) { wary = Random.Range(.8f, 1.6f); if (Now == State.Closing) Leave(State.Waiting); } else restless *= .5f; }
}
