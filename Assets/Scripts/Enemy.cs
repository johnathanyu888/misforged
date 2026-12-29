using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public partial class Enemy : Hittable
{
    public class Kind { public string name, drop; public float health, pace, armor, harm, windup, mass; public Color light; }
    public static readonly Dictionary<string, Kind> Kinds = new Kind[] {
        new() { name = "Skeleton", mass = 25, drop = "Iron", health = 2.2f, pace = 1.15f, armor = 0, harm = 1, windup = .75f, light = new(1.2f, 1.9f, 2.6f) },
        new() { name = "Goblin", mass = 35, drop = "Oak", health = 2, pace = 1.9f, armor = 0, harm = .75f, windup = .55f, light = new(1.4f, 2.4f, .7f) },
        new() { name = "Bandit", mass = 75, drop = "Yew", health = 3, pace = 1.4f, armor = 0, harm = 1, windup = .65f, light = new(2.4f, 1.6f, .7f) },
        new() { name = "HauntedArmor", mass = 90, drop = "Steel", health = 3.6f, pace = .95f, armor = .5f, harm = 1.5f, windup = .95f, light = new(3f, 1.2f, .3f) },
        new() { name = "Knight", mass = 105, drop = "Metal", health = 4.5f, pace = 1.15f, armor = 1, harm = 1.5f, windup = .8f, light = new(1.6f, 1.2f, 2.8f) },
        new() { name = "Wizard", mass = 70, drop = "Crystal", health = 2.2f, pace = 1.2f, armor = 0, harm = 1, windup = 1.3f, light = new(1.2f, 1.6f, 3f) } }.ToDictionary(k => k.name);

    public enum State { Coming, Waiting, Closing, Winding, Striking, Recovering, Reeling, Guarding, Dodging, Stumbling, Down, Rising, Dead }
    public State Now { get; private set; } public Kind kind; public float health; public bool Alive => Now != State.Dead; public Stance rig; public Garment coat; public float slowed, held, blind, frozen, burning;
    public int Blow => blow; public float Blades => blades * transform.lossyScale.y; public Vector3 Chest => rig.chest.position; public bool Threat => Now is State.Winding or State.Striking;
    public System.Action<Enemy> Fell;

    class Limb { public string name; public Transform a, b, root; public float r, worth; public bool gone; public Vector3 past; }
    Limb[] limbs; Material hot; Player player; PlayerBody target; readonly Queue<Vector3> path = new(); Vector3 push, was, lastHilt, lastTip; Stance.Pose from, pose, ready; float clock, step, spin, reach, near, blades, tilt, tiltTo, gashAt = -1, swipeAt = -1; int blow; bool landed, armed = true, met; Vector3 ground; float stride; Rounds rounds; CapsuleCollider body;
    static readonly Dictionary<string, float> Length = new();

    public static Enemy Make(GameObject prefab, string who, Material hot, Player player, Rounds rounds, Vector3[] way, float grown = 1)
    {
        var g = Instantiate(prefab, way[0], Quaternion.identity); g.name = who; g.SetActive(false); g.transform.localScale = Vector3.one * grown; var e = g.AddComponent<Enemy>(); e.kind = Kinds[who]; e.mind = Styles[who]; e.restless = e.mind.patience * Random.Range(.4f, 1); e.health = e.kind.health * (1 + .10f * Mathf.Clamp((rounds ? rounds.round : 1) - 1, 0, 12)); e.whole = e.health; e.hot = hot; e.player = player; e.target = player.GetComponent<PlayerBody>(); e.rounds = rounds; e.coat = g.GetComponent<Garment>(); e.coat.skin.updateWhenOffscreen = true; e.Wears(rounds ? rounds.round : 1);
        e.rig = new Stance(g, who); e.blades = Tip(e); for (int i = 1; i < way.Length; i++) e.path.Enqueue(way[i]); var r = e.rig; e.pose = e.from = e.ready = Stance.Ready(who); e.ground = way[0];
        Limb L(string n, Transform a, Transform b, float rad, float worth, Vector3 past = default) => new() { name = n, a = a, b = b, root = a, r = rad * r.size, worth = worth, past = past };
        e.limbs = new[] { L("Head", r.neck, r.head, .11f, 99, Vector3.up * .16f * r.size), L("Forearm", r.foreR, r.handR, .06f, 1), L("Forearm", r.foreL, r.handL, .06f, 1), L("Arm", r.armR, r.foreR, .075f, 1), L("Arm", r.armL, r.foreL, .075f, 1), L("Shin", r.shinR, r.footR, .075f, 99), L("Shin", r.shinL, r.footL, .075f, 99), L("Thigh", r.legR, r.shinR, .10f, 99), L("Thigh", r.legL, r.shinL, .10f, 99), L("Waist", r.spine, r.chest, .17f, 99), L("Chest", r.chest, r.neck, .18f, 1) };
        if (way.Length > 1) g.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(way[1] - way[0], Vector3.up)); e.body = new GameObject("Body") { layer = Sword.Stops }.AddComponent<CapsuleCollider>(); e.body.transform.SetParent(g.transform, false); e.body.center = Vector3.up * 1.05f * r.size; e.body.height = .9f * r.size; e.body.radius = .08f; e.body.excludeLayers = 1 << Ragdoll.Layer; e.Fit(); g.SetActive(true); e.Place(0); return e;
    }

    static readonly Dictionary<(string, int), Material> suits = new(); static readonly Dictionary<Mesh, Mesh> glowing = new(); public Color Suit => coat.skin.sharedMaterial.HasProperty("_Cast") ? coat.skin.sharedMaterial.GetColor("_Cast") : default;
    void Wears(int round)
    {
        int tier = round < 4 ? 1 : round < 7 ? 2 : 3; if (kind.name == "Knight") { if (!suits.TryGetValue((kind.name, tier), out var m) || !m) { m = new Material(coat.skin.sharedMaterial); var c = tier == 1 ? new Color(.46f, .36f, .29f, .92f) : tier == 2 ? new Color(1.25f, 1.30f, 1.40f, .85f) : new Color(.62f, 1.05f, 1.75f, .85f); m.SetColor("_Cast", c); suits[(kind.name, tier)] = m; } coat.skin.sharedMaterial = m; }
        if (kind.name != "Goblin" || round < 7) return; var skin = coat.skin; var from = skin.sharedMesh; if (!glowing.TryGetValue(from, out var lit) || !lit)
        {
            lit = Instantiate(from); lit.name = from.name; var hand = System.Array.FindIndex(skin.bones, b => b && (b.name == "RightHand" || b.name.EndsWith(":RightHand") || b.name.EndsWith("_RightHand"))); var v = lit.vertices; var w = lit.boneWeights; var c = lit.colors; if (c.Length != v.Length) c = Enumerable.Repeat(Color.white, v.Length).ToArray(); var to = skin.bones[hand].worldToLocalMatrix * skin.transform.localToWorldMatrix; for (int i = 0; i < v.Length; i++) if (w[i].boneIndex0 == hand) { float far = Vector3.Scale(to.MultiplyPoint3x4(v[i]), skin.bones[hand].lossyScale).magnitude; c[i].a = Mathf.Max(c[i].a, Mathf.InverseLerp(.13f, .30f, far) * .75f); } lit.colors = c; glowing[from] = lit;
        }
        skin.sharedMesh = lit; if (!suits.TryGetValue(("Goblin", 3), out var moon) || !moon) { moon = new Material(skin.sharedMaterial); moon.SetFloat("_Moon", 1); suits[("Goblin", 3)] = moon; } skin.sharedMaterial = moon;
    }

    static float Tip(Enemy e)
    {
        if (Length.TryGetValue(e.kind.name, out float far)) return far; var skin = e.coat.skin; var m = skin.sharedMesh; int hand = System.Array.IndexOf(skin.bones, e.rig.handR); var to = skin.transform.localToWorldMatrix; var v = m.vertices; var w = m.boneWeights; far = .3f;
        for (int i = 0; i < v.Length; i++) if (w[i].boneIndex0 == hand) far = Mathf.Max(far, Vector3.Dot(to.MultiplyPoint3x4(v[i]) - e.rig.handR.position, e.rig.Weapon)); return Length[e.kind.name] = far / e.transform.lossyScale.y;
    }

    void Go(State s) { Turning(s); Now = s; clock = 0; from = pose; }
    static Vector3 V(float x, float y, float z) => new(x, y, z);

    void Update()
    {
        float dt = Time.deltaTime; if (dt <= 0) return; if (Now == State.Dead) { if (crumbles && !crumbled) { crumbled = true; Break(crumbs); Destroy(gameObject, .05f); return; } Ended(dt); if (falls && !doll && stall > 0) { stall -= dt; flash = Mathf.Max(0, flash - dt * 3); Show(0); Quiver(); return; } if (falls) Fall(dt); return; } if (Now == State.Down) { Downed(dt); return; } if (stall > 0) { stall -= dt; Show(0); Quiver(); return; } if (quiver != Vector3.zero) Quiver(); if (frozen > 0) { frozen -= dt; Wounded(dt); return; }
        Reign(dt); slowed -= dt; held -= dt; blind -= dt; if (slowed > 0) dt *= .45f; clock += dt; Wounded(dt); if (Now is State.Dead or State.Down) return; if (Now == State.Rising) { Rise(dt); return; } if (Now == State.Stumbling) { Stumble(dt); return; } Sense(dt); if (turned > 0) { motion.Cut(turned); turned = 0; }
        var eye = player.Head; var to = Vector3.ProjectOnPlane(eye - transform.position, Vector3.up); float far = to.magnitude; var way = far > .01f ? to / far : transform.forward; float k = rig.size, arm = (.52f + blades * .60f) * transform.lossyScale.y; Vector3 go = Vector3.zero; bool wizard = kind.name == "Wizard"; var hold = begun ? goal : ready; begun = true; Look(dt);
        switch (Now)
        {
            case State.Coming:
                if (path.Count == 0) { Go(State.Waiting); break; } var next = path.Peek() - transform.position; float drop = next.y; next.y = 0; if (next.magnitude < .3f) { ground.y = path.Dequeue().y; break; }
                way = next.normalized; go = way * kind.pace * 1.35f; ground.y = Mathf.MoveTowards(ground.y, path.Peek().y, dt * .8f); hold = Idle(dt, far); if (path.Count <= 1 && far < 5) path.Clear(); break;
            case State.Waiting:
                hold = Idle(dt, far); near = (wizard ? player.jogs ? 4.4f : 3.8f : arm + 1.1f) + (wary > 0 ? 1.2f : 0) + (health < Full * .5f ? .4f * (1 - mind.nerve) : 0); restless -= dt * (Open ? 2 : 1); if (burning > 0 && mind.nerve < .6f) { go = (transform.right * Mathf.Sin(clock * 5) - way * .4f) * kind.pace * 1.4f; break; } if (blind > 0) { go = transform.right * .5f; break; }
                go = way * Mathf.Clamp((far - near) * 1.5f, wizard ? far < 2.6f ? 0 : -kind.pace * .35f : -kind.pace * .7f, kind.pace) + Circle(way, far); bool close = wizard && far < 1.7f; if (armed && clock > .3f && (restless <= 0 && wary <= 0 && far < near + 1.2f || close) && rounds && (!wizard || close || Clear()) && rounds.Turn(this)) { plan = Choose(far); if (wizard) Begin(); else Go(State.Closing); } break;
            case State.Closing:
                hold = Stalk(dt, far); go = way * kind.pace * 1.5f; if (far < Want(moves[plan]) + .12f) Begin(); else if (clock > 3) Leave(State.Waiting); break;
            case State.Winding:
                hold = move.At(clock, wind); if (move.Casts) { if (clock > wind) { rounds.Bolt(this, castSide); Go(State.Recovering); } break; }
                if (feints && clock > wind * .62f) { feints = false; Attack(Choose(far, true), false); break; } go = way * Mathf.Clamp((far - Want(move)) * 2.5f, -.5f, 1.1f); if (clock > wind) { Go(State.Striking); Launch(far); lastHilt = rig.handR.position; lastTip = lastHilt + rig.Weapon * Blades; if (rounds) rounds.Swing(this); } break;
            case State.Striking:
                hold = move.At(wind + clock, wind); go = way * (clock < move.strike * move.cut && far > .55f ? dash * (.35f + 1.3f * clock / (move.strike * move.cut)) : 0); if (clock > move.strike) Go(State.Recovering); break;
            case State.Recovering:
                hold = move.At(wind + move.strike + clock, wind); if (clock < .18f && far > .85f) go = way * (Mathf.Min(dash, 1.6f) * .5f * (1 - clock / .18f)); if (chains > 0 && clock > .26f && far < arm + .5f && armed && !move.Casts) { chains--; feints = false; Attack(Follow(far), true); break; }
                if (clock > move.rest) { restless = mind.patience * Random.Range(.6f, 1.5f); if (mind.dodge > .5f && far < near && Random.value < .7f) Hop(Vector3.zero); else Leave(State.Waiting); } break;
            case State.Guarding: hold = Guard(); go = way * Mathf.Clamp((far - arm) * 1.5f, -.6f, .3f); if (clock > .75f) { if (riposte && rounds && far < arm + .6f && rounds.Turn(this)) { plan = Choose(far); Begin(); } else { riposte = false; Go(State.Waiting); } } break;
            case State.Dodging: hold = Ducking(clock); go = hop * Bound(clock); if (clock > (rolls ? .60f : .46f)) { if (!wizard && restless > .3f) restless = .3f; Go(State.Waiting); } break;
            case State.Reeling: hold = Reel(); if (clock > 1.05f) { rounds?.Done(this); Go(State.Waiting); } break;
        }
        if (held > 0) go = Vector3.zero; goal = pose = hold; step = go.magnitude; if (Now is State.Winding or State.Striking) way = Quaternion.AngleAxis(-move.Aside(rig.size, blades), Vector3.up) * way; Move(go, way, dt); Place(dt); if (Now == State.Striking) { if (move.with == Form.Part.Blade) Bite(); else Thump(); }
    }
    static float Ease(float t) => Mathf.SmoothStep(0, 1, t);

    public int castSide; float openUntil = -9; public int Crest { get; private set; } bool raging; float crowned, burstAt;
    static int Against(int mix) => (mix & 1) != 0 ? 4 : (mix & 4) != 0 ? 2 : (mix & 8) != 0 ? 1 : 8;
    static readonly Dictionary<int, string> Titles = new() { [1] = "Flamebound", [8] = "Stonebound", [6] = "Frostbound", [3] = "Stormbound", [4] = "Tidebound", [9] = "Moltenbound", [7] = "Tempestbound", [13] = "Nightbound" };
    public void Crown(int mix) { Crest = mix; health = health * 1.7f + 1; whole = health; Sounds.Now?.Play("champion", Chest, 1.2f); var name_ = kind.name == "HauntedArmor" ? "Armor" : kind.name; Words.Pop($"{Titles.GetValueOrDefault(mix, "Runebound")} {name_}", Chest + Vector3.up * .7f, global::Style.Element, mix); Hint.Say($"{Titles.GetValueOrDefault(mix, "Runebound")} {name_}. {Elements.All[Against(mix)].name} breaks its ward.", 4, global::Style.Element, mix); }
    float whole; public float Life => Mathf.Clamp01(health / Mathf.Max(whole, .01f)); public float Ward(int mix) => Crest == 0 ? 1 : (mix & Against(Crest)) != 0 ? 1.9f : (mix & Crest) != 0 ? .45f : 1;
    void Reign(float dt)
    {
        if (Crest == 0 || !Alive || Effects.Now is not { } fx) return; crowned = Mathf.MoveTowards(crowned, 1, dt); if (!raging && health < whole * .5f) { raging = true; mind = new Style { wits = mind.wits * .8f, guard = mind.guard, dodge = mind.dodge, patience = mind.patience * .55f, flank = mind.flank, chain = Mathf.Min(.9f, mind.chain + .3f), feint = mind.feint, nerve = 1 }; fx.Break(Crest, Chest, Vector3.up * .5f, 60, 3.4f, .30f); fx.Halo(Crest, Chest, transform.forward, 2.2f); fx.Stomp(transform.position, .8f); Sounds.Now?.Play("enrage", Chest, 1.2f); Words.Pop("Enraged", Chest + Vector3.up * .6f, global::Style.Crit); flash = 1; }
        float hot = raging ? 1.7f : 1; for (float k = dt * 20 * hot; k > Random.value; k--) { var at = Vector3.Lerp(transform.position + Vector3.up * .2f, Chest + Vector3.up * .35f, Random.value) + Random.insideUnitSphere * .24f; fx.Wisp(Crest, at, Vector3.up * Random.Range(.3f, .9f), .13f); } var hand = rig.handR.position; if (Random.value < dt * 34 * hot) fx.Wisp(Crest, hand + rig.Weapon * (Blades * Random.Range(.2f, 1)), Vector3.up * .3f, .10f); fx.Glyph(Crest, transform.position + Vector3.up * .035f, Vector3.up, crowned * .7f, .62f);
        if (Now == State.Striking && clock > move.strike * move.cut && Time.time > burstAt + 1) { burstAt = Time.time; var tip = hand + rig.Weapon * Blades; fx.Break(Crest, tip, transform.forward, 26, 2.8f, .22f); fx.Impact(Crest, tip, transform.forward, 1, false); }
    }
    public Vector3 CastHand => rig.handL.position;

    public const float Yard = 7.8f;
    void Move(Vector3 go, Vector3 way, float dt)
    {
        foreach (var o in rounds ? rounds.Alive : None) if (o != this) { var d = transform.position - o.Spot; d.y = 0; if (d.magnitude < 1.1f && d != Vector3.zero) go += d.normalized * (1.1f - d.magnitude) * 2; }
        var toYou = transform.position - player.Head; toYou.y = 0; if (Now != State.Coming && toYou.magnitude < .7f) go += toYou.normalized * (.7f - toYou.magnitude) * 3; push = Vector3.Lerp(push, Vector3.zero, 1 - Mathf.Exp(-dt * (Now == State.Reeling ? Mathf.Sqrt(9.81f / High) : 5))); go += push;
        float len = go.magnitude; if (len > .02f)
        {
            var chest = transform.position + Vector3.up * .8f; if (Now != State.Coming && Physics.SphereCast(chest, .25f, go / len, out var hit, .5f, 1 << Sword.Stops) && !hit.collider.GetComponentInParent<Enemy>()) { var along = Vector3.ProjectOnPlane(go, Vector3.ProjectOnPlane(hit.normal, Vector3.up).normalized); if (along.magnitude < len * .3f) along = Vector3.Cross(Vector3.up, hit.normal) * len * (GetInstanceID() % 2 == 0 ? 1 : -1); go = along; }
            var now = transform.position; var to = now + new Vector3(go.x, 0, go.z) * dt; if (Now != State.Coming) { float was = new Vector2(now.x, now.z).magnitude, far = new Vector2(to.x, to.z).magnitude, most = Mathf.Max(Yard, was); if (far > most) { to.x *= most / far; to.z *= most / far; } } transform.position = to;
        }
        going = Vector3.ProjectOnPlane(go, Vector3.up);
        transform.position = new(transform.position.x, Mathf.Lerp(transform.position.y, ground.y, 1 - Mathf.Exp(-dt * 8)), transform.position.z);
        if (blind <= 0) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(way), dt * (Now == State.Striking ? 40 : 220));
    }

    void Place(float dt)
    {
        sway += (-bent * 130 - sway * 11) * dt; bent = Vector2.ClampMagnitude(bent + sway * dt, 38); var v = dt > 0 ? (transform.position - was) / dt : Vector3.zero; v.y = 0; was = transform.position; Animate(dt, v);
    }

    Vector2 bent, sway; void Rock(Vector3 v, Vector3 on) { var way = transform.InverseTransformDirection(Vector3.ClampMagnitude(v * (75 / Weight), 14)); var at = transform.InverseTransformDirection(on - Chest); sway += new Vector2(way.x * -14 + at.x * way.z * 30, way.z * 14 + Mathf.Max(0, -way.y) * 9) * (.6f * Tuning.HitRock); motion?.Jolt(way.normalized, at / High, Mathf.Clamp(way.magnitude / 5, .25f, 1.25f) * Tuning.HitRock); }
    Vector3 quiver, jarred; void Quiver() { var to = stall > 0 ? jarred * (Mathf.Sin(stall * 190) * .016f * Mathf.Clamp01(stall * 12)) : Vector3.zero; transform.position += to - quiver; quiver = to; }
    void Reel(Vector3 v, float hard) { var way = Vector3.ProjectOnPlane(v, Vector3.up).normalized; float light = Mathf.Clamp(Mathf.Sqrt(75 / Whole), .6f, 1.25f) * (Crest > 0 ? .6f : 1); push = Vector3.ClampMagnitude(push + way * (Tuning.HitPush * hard * light), Fells * .95f); if (Now is not State.Dead and not State.Down) Stagger(Vector3.zero); }

    void Parried(Vector3 at) { Effects.Now?.Land(Hit.Clang, at, rig.Weapon * 5); player.sword.Knock(.35f, at, Vector3.ClampMagnitude((rig.handR.position + rig.Weapon * blades * transform.lossyScale.y - lastTip) / Time.deltaTime * .25f, 2.5f)); player.sword.Wear(1.5f); player.sword.Strain(); Stagger(-transform.forward * 1.6f); openUntil = Time.time + 1.5f; flash = 1; }
    public void Drive(Vector3 v) { if (Now is State.Dead or State.Down or State.Stumbling) return; push = Vector3.ClampMagnitude(push + v, Mathf.Max(push.magnitude, Fells * .9f)); }
    public void Stagger(Vector3 shove) { if (Now == State.Dead) return; if (Now == State.Down) { if (doll) doll.Push(shove); return; } if (Now == State.Stumbling) { if (shove.magnitude > Fells) Topple(shove); return; } push += Vector3.ProjectOnPlane(shove, Vector3.up); if (Now == State.Rising || push.magnitude > Fells) { Topple(push); return; } if (Now == State.Reeling) return; float fast = push.magnitude; reel = fast > .1f ? transform.InverseTransformDirection(push / fast) : Vector3.back; caught = Mathf.Clamp(fast * Mathf.Sqrt(High / 9.81f) / High, .2f, .4f); Reeled(); Go(State.Reeling); }

    const float Arm = 5; Vector3 reel = Vector3.back, hitOn, hitP; float caught = .28f, hitAt = -1, kickedAt = -1;
    float High => rig.size * transform.lossyScale.y; float Whole => kind.mass * Mathf.Pow(transform.lossyScale.y, 3);
    float Weight { get { float left = 0; foreach (var l in limbs) if (!l.gone) left += Mass(l.name); return Whole * Mathf.Max(left / 75, .1f); } }
    bool Tips(Vector3 going) => !Balanced(0, going.magnitude, High, .2f * High);
    void Shoved(Vector3 v, Sword by, Vector3 on, float part)
    {
        hitOn = on; hitP = v * ((by ? by.Body.mass + (by.Thrown ? 0 : Arm) : 1.24f + Arm) * part); hitAt = Time.time; if (Now == State.Down) { if (doll) doll.Blow(on, hitP); return; } if (Time.time < kickedAt + .15f) return; kickedAt = Time.time; stall = Tuning.FoeStop; jarred = v.normalized;
        push += Vector3.ProjectOnPlane(hitP / Weight, Vector3.up) * (by && !by.Thrown && kind.armor <= 0 ? Tuning.CutShove : 1); if (by && !by.Thrown && health > whole * .3f) push = Vector3.ClampMagnitude(push, Fells * .9f); Rock(v * (by ? by.Heft : 1), on); if (Tips(push)) Stagger(Vector3.zero);
    }

    static readonly int Frost = Shader.PropertyToID("_Frost"), Fire = Shader.PropertyToID("_Fire"), Flash = Shader.PropertyToID("_Flash"); float flash, flashed; MaterialPropertyBlock look; float frost, fire;
    public int Ailing => ailFor > 0 ? ail : 0; int ail; float ailFor, twitch, ailing, ailed; static readonly int Ail = Shader.PropertyToID("_Ail");
    int mark, seen; float markFor; public int Shown => frozen > 0 ? mark is 14 ? 14 : 6 : burning > 0 && ailFor <= 0 ? mark is 9 or 11 or 15 && markFor > 0 ? mark : 1 : ailFor > 0 ? ail : markFor > 0 ? mark : 0; public void Mark(int mix, float time) { if (mix <= 0) return; mark = mix; markFor = Mathf.Max(markFor, time); Plight.On(this); }
    public void Afflict(int mix, float time)
    {
        if (Now == State.Dead || mix <= 0) return; Plight.On(this); bool fresh = Ailing != mix; ail = mix; ailFor = Mathf.Max(ailFor, time); if (fresh) twitch = .30f;
        if (mix is 1 or 9 or 11 or 15) burning = Mathf.Max(burning, time); if (mix is 4 or 6 or 7 or 8 or 10 or 14) slowed = Mathf.Max(slowed, time); if (mix == 12) held = Mathf.Max(held, time * .6f); if (mix is 5 or 10) blind = Mathf.Max(blind, time * .8f);
    }
    void Suffer(float dt)
    {
        markFor -= dt; if (Shown > 0) seen = Shown; ailed = Mathf.MoveTowards(ailed, Shown > 0 ? 1 : 0, dt * (Shown > 0 ? 3 : 1.2f)); if (ailFor <= 0) return; ailFor -= dt; if (Random.value < dt * 30) Effects.Now?.Wisp(ail, transform.position + Vector3.up * Random.Range(.2f, 1.6f) + Random.insideUnitSphere * .28f, ail is 4 or 6 ? Vector3.down * .3f : Vector3.up * Random.Range(.2f, .8f), .20f);
        if (ail == 13) Harm(dt * .30f, Vector3.zero); if (frozen > 0 || (twitch -= dt) > 0) return; if (ail is 3 or 7 or 15) { twitch = .80f; held = Mathf.Max(held, .3f); Harm(.10f, Vector3.zero); flash = .7f; for (int i = 0; i < 3; i++) Effects.Now?.Bolt(Chest + Random.insideUnitSphere * .45f, Chest + Random.insideUnitSphere * .6f, Elements.All[ail].edge, false); if (Alive) Stagger(Random.insideUnitSphere * .25f); } else if (ail == 2) { twitch = .85f; var side = transform.right * (Random.value < .5f ? -1.3f : 1.3f); Effects.Now?.Break(ail, Chest, side, 10, 1.4f, .2f); Stagger(side); }
    }
    float ended; Color shade; void Ended(float dt) { ended += dt; if (ended > 2.2f) frozen = burning = ailFor = markFor = 0; if (Shown > 0) seen = Shown; ailed = Mathf.MoveTowards(ailed, Shown > 0 ? 1 : 0, dt * 1.2f); Show(dt); }
    void Show(float dt) { float a = Mathf.MoveTowards(frost, frozen > 0 ? 1 : 0, dt * (frozen > 0 ? 4 : 1.2f)), b = Mathf.MoveTowards(fire, burning > 0 ? 1 : 0, dt * (burning > 0 ? 3 : 1.2f)); var c = Color.Lerp(Elements.All[seen].edge, Elements.All[seen].core, .55f); c.a = seen is 1 or 9 or 11 or 15 or 6 or 14 ? 0 : ailed; float near = Mathf.Abs(c.r - shade.r) + Mathf.Abs(c.g - shade.g) + Mathf.Abs(c.b - shade.b) + Mathf.Abs(c.a - shade.a); flash = Mathf.MoveTowards(flash, 0, Time.deltaTime * 4.5f); if (a == frost && b == fire && flash == flashed && ailed == ailing && near < .004f) return; shade = near < .02f || shade.a < .01f && c.a < .01f ? c : Color.Lerp(shade.a < .01f ? new(c.r, c.g, c.b, shade.a) : shade, c, 1 - Mathf.Exp(-dt * 8)); ailing = ailed; flashed = flash; frost = a; fire = b; look ??= new(); look.SetColor(Ail, shade); look.SetFloat(Frost, a); look.SetFloat(Fire, b); look.SetFloat(Flash, flash * flash); coat.skin.SetPropertyBlock(look); }
    void Wounded(float dt) { Suffer(Time.deltaTime); if (Now == State.Dead) return; Show(dt); if (burning > 0) { burning -= dt; if (Random.value < dt * 26) Effects.Now?.Wisp(Elements.Fire, Chest + Random.insideUnitSphere * .35f, Vector3.up * Random.Range(.2f, .8f), .22f); Harm(dt * .45f, Vector3.zero); } }

    public void Harm(float much, Vector3 shove)
    {
        if (Now == State.Dead) return; health -= much * (Time.time < openUntil ? 1.6f : 1); push += Vector3.ProjectOnPlane(shove, Vector3.up); if (health <= 0) Die(shove);
    }

    public override Hit Strike(Vector3 hilt0, Vector3 tip0, Vector3 hilt1, Vector3 tip1, Vector3 edge, float dt, Sword by = null)
    {
        if (Now == State.Dead) return Carve(hilt0, tip0, hilt1, tip1, edge, dt, by); float len = (tip1 - hilt1).magnitude; if ((Chest - hilt1).sqrMagnitude > (len + 1.4f) * (len + 1.4f)) return Hit.None;
        if (!by || !by.Extra) coat.Sweep(hilt1, tip1); swipeAt = Time.time; Trim(); hull.Place(); int kinds = by && Time.time < barredAt + .1f ? Hull.Shield | Hull.Weapon : Hull.All; bool guards = Now == State.Guarding && clock > .05f, front = Now is State.Waiting or State.Closing or State.Coming or State.Guarding or State.Winding or State.Striking;
        while (hull.Sweep(hilt0, tip0, hilt1, tip1, by ? by.Half : .004f, kinds, out var c, guards ? .05f : 0))
        {
            var (h, e) = At(hilt0, tip0, hilt1, tip1, c.t); var blade = (e - h) / len; float f = c.f, bite = by ? by.Bite : 1, heft = by ? by.Heft : 1; var on = c.on; var v = Moving(hilt0, tip0, hilt1, tip1, f, blade, dt); float speed = v.magnitude; int what = hull.forms[c.i].kind; Facet = c.n; Hard = Tuning.Plate;
            if (what == Hull.Shield)
            {
                if (Stabs(tip0, tip1, blade, v, f, dt, by, out float ram)) { v = blade * ram; speed = ram; } if (!front || speed < 1 || Vector3.Dot(v, c.n) > 0) { kinds &= ~Hull.Shield; continue; } Where = on; Way = v; Shoved(v, by, on, 1); push = Vector3.ClampMagnitude(push + Vector3.ProjectOnPlane(v, Vector3.up).normalized * (.55f + .06f * speed), Fells * .9f); if (speed * heft > 9) Stagger(Vector3.zero); return Barred();
            }
            if (what == Hull.Weapon)
            {
                if (Stabs(tip0, tip1, blade, v, f, dt, by, out _)) { kinds &= ~Hull.Weapon; continue; }
                if (speed < 1.5f || c.gap < -.03f || Vector3.Dot(v, c.n) > 0) { kinds &= ~Hull.Weapon; continue; } bool swings = Now is State.Winding or State.Striking;
                if (guards) { Where = on; Way = v; Blocked(v, speed * heft, on); return Barred(); }
                if (swings && by) { Where = on; Way = v; if (Now == State.Striking) { landed = true; Stagger(v * .15f); } else Rock(v * (.35f * heft), on); return Barred(); }
                if (Time.time > grazedAt + .25f) { grazedAt = Time.time; Effects.Now?.Land(Hit.Clang, on, v * .35f); Rock(v * .2f, on); } kinds &= ~Hull.Weapon; continue;
            }
            var l = owner[c.i]; Where = on; Way = v; Girth = l.r * (1 + kind.armor); Hard = kind.name switch { "Skeleton" => Tuning.Bone, "HauntedArmor" => Tuning.Plate, _ => Plated(c, l) ? Tuning.Plate : Tuning.Flesh }; if (Time.time < stabbedAt + .45f && (Time.time < stabbedAt + .12f || Vector3.Dot(v.normalized, stabWay) > .2f)) return Hit.Stab; if (Stabs(tip0, tip1, blade, v, f, dt, by, out float drive)) return Pierced(c, l, on, blade, edge, drive, bite, by);
            if (speed < MinSpeed) Graze(speed, on, v, f, by, c, l); if (Now == State.Dead || speed < 1.2f) return Hit.Bash;
            bool cuts = Cuts(v, edge, f, by), chest = l.name == "Chest", through = cuts && speed * bite >= MinSpeed + kind.armor * (!Plated(c, l) ? Tuning.ArmorJoint : by && Game.Now && Game.Now.magic && Game.Now.magic.OnBlade > 0 ? Tuning.ArmorMagic : Tuning.ArmorPlate), arm = l.name is "Arm" or "Forearm"; float hurt = Tuning.CutHurt(l.name) * bite * Mathf.Clamp(speed / 5, .7f, 1.5f) * (Time.time < openUntil ? 1.6f : 1) * (frozen > 0 ? 1.6f : 1); bool ends = through && health <= hurt, deep = ends || through && arm && speed > 5 && health < whole * .55f; Shoved(v, by, on, deep ? .35f : 1);
            by?.Touched(this, on); if (Now == State.Dead) return Hit.Gash; if (!cuts) { if (speed * heft > 5) { Splinter(on, v, 2); Harm(.4f * heft, Vector3.zero); if (Now != State.Dead) Reel(v, .7f); } return Hit.Bash; }
            if (!through && Plated(c, l)) { if (Time.time > grazedAt + .25f) { grazedAt = Time.time; Harm(.12f * bite, Vector3.zero); } return Barred(); }
            l.worth = ends ? 99 : hurt; Splinter(on, v, deep ? 5 : 3);
            flash = 1; stall = deep ? Tuning.FoeCut : Tuning.FoeGash; Sounds.Now?.Play("hurt-" + kind.name, Chest); if (!deep) { Score(on, h, blade, len, v.normalized, l); health -= hurt; if (Now != State.Dead) Reel(v, Mathf.Clamp(speed / 6, .6f, 1.3f)); return Hit.Gash; }
            var n = Vector3.Cross(blade, v); Off(l, Across(l, on, n), n, v, by); return Hit.Cut;
        }
        return Hit.None;
    }

    float carvedAt = -9, lain; public bool Carved => Time.time == carvedAt;
    Hit Carve(Vector3 hilt0, Vector3 tip0, Vector3 hilt1, Vector3 tip1, Vector3 edge, float dt, Sword by)
    {
        if (!falls || !coat.skin.enabled || Time.time < carvedAt + .22f || Time.time < hitAt + .22f) return Hit.None; float len = (tip1 - hilt1).magnitude; if ((rig.hips.position - hilt1).sqrMagnitude > (len + 1.6f) * (len + 1.6f)) return Hit.None; Trim(); hull.Place(); if (!hull.Sweep(hilt0, tip0, hilt1, tip1, by ? by.Half : .004f, Hull.Body, out var c)) return Hit.None;
        var (h, e) = At(hilt0, tip0, hilt1, tip1, c.t); var blade = (e - h) / len; var v = Moving(hilt0, tip0, hilt1, tip1, c.f, blade, dt); var l = owner[c.i]; if (l == null || l.gone || !Cuts(v, edge, c.f, by)) return Hit.None;
        carvedAt = Time.time; Where = c.on; Way = v; Facet = c.n; Girth = l.r; Hard = Tuning.Flesh; lain = 0; if (doll) doll.Push(v * .12f); var n = Vector3.Cross(blade, v); Off(l, Across(l, c.on, n), n, v, by); return Hit.Cut;
    }
    Vector3 stabWay; float stabbedAt = -9;
    Hit Pierced(in Hull.Touch c, Limb l, Vector3 on, Vector3 blade, Vector3 edge, float drive, float bite, Sword by)
    {
        var v = blade * drive; Way = v; bool point = by.Sharp(1), plated = Plated(c, l), through = point && drive * bite * 1.7f >= MinSpeed + kind.armor * (plated ? Game.Now.magic.OnBlade > 0 ? Tuning.ArmorMagic : Tuning.ArmorPlate : Tuning.ArmorJoint); Shoved(v, by, on, through ? .7f : 1);
        if (!through) { if (plated) return Barred(); if (drive * by.Heft > 4) Harm(.3f * by.Heft, Vector3.zero); return Hit.Bash; }
        stabbedAt = Time.time; stabWay = Way.normalized; flash = 1; stall = Tuning.FoeStab; by.Touched(this, on); Splinter(on, -v, 4); Gash.Pierce(on, c.n, edge, l.a, hot, Bleeds); Harm(Tuning.StabFull * bite * Mathf.Clamp(drive / 4, .7f, 1.4f) * l.name switch { "Head" => 1.8f, "Chest" or "Waist" => 1, _ => .5f }, v * .25f); if (Now != State.Dead) Reel(v, .8f); return Hit.Stab;
    }

    bool Fleshy => kind.name is "Goblin" or "Bandit" or "Wizard" or "Knight"; public bool Bleeds => Fleshy && frozen <= 0 && Hard == Tuning.Flesh;
    static readonly Dictionary<string, Vector2> boned = new();
    void Splinter(Vector3 on, Vector3 v, int many)
    {
        if (kind.name != "Skeleton" || !Application.isPlaying) return; if (!boned.TryGetValue(kind.name, out var bone)) { var m = coat.skin.sharedMesh; boned[kind.name] = bone = m.uv[0]; }
        for (int i = 0; i < many; i++) Cuttable.Loose(Cuttable.Chunk(Random.Range(.018f, .040f), bone), on + Random.insideUnitSphere * .03f, Random.rotation, Vector3.one, new[] { coat.skin.sharedMaterials[0] }, v * Random.Range(.15f, .45f) + Random.insideUnitSphere * 1.4f + Vector3.up * Random.Range(.4f, 1.6f), Random.insideUnitSphere * 22, Cuttable.Bone).GetComponent<BurnAway>().wait = Random.Range(1.2f, 2.4f);
    }
    float nicked = -9, stall; public void Still(float time) => stall = Mathf.Max(stall, time);
    void Graze(float speed, Vector3 on, Vector3 v, float f, Sword by, Hull.Touch c, Limb l)
    {
        if (speed < Tuning.GrazeFrom || Time.time < nicked + Tuning.GrazeEvery || by && !by.Sharp(f) || Plated(c, l)) return; nicked = Time.time; if (Bleeds) Effects.Now?.Bleed(on, v, .25f); else Effects.Now?.Burst(on, kind.light, 5, .7f, .003f, 0); Harm(Tuning.GrazeHurt, Vector3.zero);
    }
    void Score(Vector3 on, Vector3 hilt, Vector3 blade, float len, Vector3 way, Limb l) { if (Time.time < gashAt + .3f) return; gashAt = Time.time; var (p, n, t) = coat.Posed(); Gash.Burn(p, n, t, on, hilt, blade, len, way, l.a.position, l.b.position, Mathf.Max(l.r * 1.7f, PlayerBody.Closest(on, on, l.a.position, l.b.position, out _) + .04f), l.a, hot, Bleeds); }

    float Dense => kind.name switch { "Skeleton" => Cuttable.Bone, "HauntedArmor" => Cuttable.Plate, _ => Cuttable.Flesh };
    void Off(Limb l, Vector3 on, Vector3 normal, Vector3 v, Sword by)
    {
        Vector3 axis = (l.b.position + transform.rotation * l.past - l.a.position).normalized, n = normal.normalized; if (Vector3.Dot(n, axis) < 0) n = -n; float lean = Vector3.Angle(axis, n); if (lean > 45) n = Vector3.Slerp(axis, n, 45 / lean).normalized;
        bool half = l.name is "Waist" or "Chest"; var below = new HashSet<Transform>(l.root.GetComponentsInChildren<Transform>()); coat.wet = Fleshy && frozen <= 0; var piece = coat.Sever(below, on, n, hot, out var mid); var own = Moves(l, mid, out var turning); if (piece) Cuttable.Part(Cuttable.Loose(piece, mid, Quaternion.identity, Vector3.one, new[] { coat.skin.sharedMaterials[0], hot }, own, turning, Dense), v, n, on, l.r, by, l.a);
        foreach (var o in limbs) if (o == l || o.root != l.root && o.root.IsChildOf(l.root)) o.gone = true; if (doll) doll.Loose(l.root); if (below.Contains(rig.handR)) armed = false; Harm(l.worth, Vector3.zero); if (Now != State.Dead) { if (!armed) { health = Mathf.Min(health, whole * .4f); } Reel(v, 1); }
    }

    static int Group(Stance r, Transform t) => t.IsChildOf(r.neck) ? 0 : t.IsChildOf(r.armR) ? 1 : t.IsChildOf(r.armL) ? 2 : t.IsChildOf(r.legR) ? 3 : t.IsChildOf(r.legL) ? 4 : 5;
    Limb Near(Vector3 at) { Limb best = null; float far = 1e9f; foreach (var l in limbs) if (!l.gone) { float d = PlayerBody.Closest(at, at, l.a.position, l.b.position, out _); if (d < far) { far = d; best = l; } } return best; }
    Vector3 Moves(Limb l, Vector3 at, out Vector3 spin) { spin = Vector3.zero; return l == null ? Vector3.zero : rig.Speed(l.a, out spin) + Vector3.Cross(spin, at - l.a.position); }
    bool crumbles, crumbled; Vector3 crumbs;
    void Break(Vector3 v)
    {
        bool struck = felt; var hit = struck ? Near(hitOn) : null; var all = struck ? hitP / Weight : Vector3.ClampMagnitude(v * .12f, 1.5f); var look = coat.skin.sharedMaterials.Length > 1 ? coat.skin.sharedMaterials : new[] { coat.skin.sharedMaterial, hot };
        foreach (var (m, mid) in coat.Shatter(t => Group(rig, t))) { var l = Near(mid); var own = Moves(l, mid, out var spin); if (hit != null && Group(rig, hit.a) == Group(rig, l.a)) own += Vector3.ClampMagnitude(hitP / (Mass(hit.name) * Whole / 75), 3); Cuttable.Loose(m, mid, Quaternion.identity, Vector3.one, look, own + all + (mid - Chest) * .3f, spin + Random.insideUnitSphere, Dense); }
    }
    public void Die(Vector3 v)
    {
        if (Now == State.Dead) return; bool flesh = kind.name is not ("Skeleton" or "HauntedArmor") && frozen <= 0; Go(State.Dead); coat.EndSweep(); body.enabled = false; if (flesh) { falls = true; stood = transform.rotation; stoodAt = doll ? Spot0 : transform.position; Weigh(v); Destroy(body.gameObject); if (doll) { topples = true; doll.Slump(); } else { limps = topples; felt = Time.time == hitAt; } } else { crumbles = true; crumbs = v; felt = Time.time == hitAt; }
        Effects.Now?.Burst(Chest, kind.light, 46, 2.2f, .009f, .5f); rounds?.Done(this); Fell?.Invoke(this);
    }

    bool falls, down, topples, limps, felt; Quaternion stood; Vector3 stoodAt, fallWay, going, kick; float gone, rush, lever, edge, landedAt; Ragdoll doll;
    public bool Topples => topples;
    static float Mass(string limb) => limb switch { "Head" => 5.2f, "Chest" => 12, "Waist" => 20.6f, "Thigh" => 10.6f, "Shin" => 4.25f, "Arm" => 2.05f, _ => 1.7f };
    public static bool Balanced(float lean, float speed, float height, float foot) => lean + speed * Mathf.Sqrt(Mathf.Max(height, .2f) / 9.81f) <= foot;
    void Weigh(Vector3 shove)
    {
        Vector3 middle = Vector3.zero, base0 = Vector3.zero; float mass = 0; var feet = new List<Vector3>(); foreach (var l in limbs) { if (l.gone) continue; float m = Mass(l.name); mass += m; middle += m * .5f * (l.a.position + l.b.position); if (l.name == "Shin") feet.Add(l.b.position); }
        middle = mass > 0 ? middle / mass : Chest; foreach (var f in feet) base0 += f / feet.Count; if (feet.Count == 0) base0 = middle;
        float high = rig.size * transform.lossyScale.y; lever = Mathf.Max(middle.y - stoodAt.y, .3f * high); var off = Vector3.ProjectOnPlane(middle - base0, Vector3.up); kick = Vector3.ProjectOnPlane(Time.time == hitAt ? hitP / Weight : shove * .35f, Vector3.up); var speed = Vector3.ClampMagnitude(kick + going * .5f, 2.2f);
        var tip = off + speed * Mathf.Sqrt(lever / 9.81f); fallWay = tip.sqrMagnitude > .0001f ? tip.normalized : -transform.forward; float span = 0; foreach (var f in feet) span = Mathf.Max(span, Mathf.Abs(Vector3.Dot(f - base0, fallWay))); edge = feet.Count == 0 ? 0 : span + .10f * high; gone = Vector3.Dot(off, fallWay); rush = Vector3.Dot(speed, fallWay); topples = !Balanced(gone, rush, lever, edge); started = gone;
    }
    float started; const float Lies = 5;
    void Limp(bool kneels)
    {
        bool struck = !kneels && felt; doll = gameObject.AddComponent<Ragdoll>(); doll.Drop(rig, t => limbs.Any(l => l.gone && t.IsChildOf(l.root)), Whole, blades, stoodAt.y, kneels ? Vector3.down * (1.4f * High) : struck ? Vector3.zero : Vector3.ClampMagnitude(kick, 2.2f), lever, kneels, coat.skin, kind.name); if (struck) doll.Blow(hitOn, hitP);
    }
    void Fall(float dt)
    {
        if (limps) { limps = false; if (Ragdoll.Free) Limp(false); } clock += dt; if (doll) { Bowl(); float hit = doll.Thump(); if (hit > 0) Thud(Flat(Chest), .35f, hit); if (doll.Settled) { if (!down) Thud(Flat(Chest), .35f, .4f); if ((lain += dt) > Lies || lain > .6f && Ragdoll.Crowded) Rest(); } return; }
        float high = High, buckle = Ease(clock / .42f); bool back = Vector3.Dot(stood * Vector3.forward, fallWay) < 0; Stance.Pose limp;
        sway += (-bent * 130 - sway * 11) * dt; bent = Vector2.ClampMagnitude(bent + sway * dt, 38);
        if (!topples)
        {
            float sink = Mathf.Clamp01(clock / .5f); sink *= sink; float nod = Ease((clock - .35f) / .6f); limp = new() { right = V(.32f, .50f, .16f), left = V(-.32f, .50f, .14f), weapon = V(.55f, -.20f, .80f), footR = V(.14f, .08f, -.10f), footL = V(-.14f, .08f, -.08f), drop = .60f, twist = 4, lean = 6 + 16 * nod, toe = 75 }; var q = Stance.Pose.Mix(from, limp, sink); q.twist += bent.x; q.lean += bent.y * .6f; rig.Set(q, 14 * nod);
            if (!down && clock + dt >= .5f) { if (Ragdoll.Free) Limp(true); Thud(stoodAt, .35f, .6f); } if (!doll && clock > 1.7f) Rest(); return;
        }
        if (!down) { rush += 9.81f / lever * (gone - edge) * dt; gone += rush * dt; } float t = Mathf.Clamp01((gone - started) / lever / 1.536f), late = down ? clock - landedAt : 0, ang = 88 * t - (down ? 5 * Mathf.Exp(-late * 9) * Mathf.Abs(Mathf.Sin(late * 16)) : 0);
        var turned = Quaternion.Slerp(stood, Quaternion.LookRotation(back ? -fallWay : fallWay), Ease(clock / .6f)); transform.SetPositionAndRotation(stoodAt + fallWay * (.18f * t) + Vector3.up * (.13f * high * Mathf.Sin(ang * Mathf.Deg2Rad)), Quaternion.AngleAxis(ang, Vector3.Cross(Vector3.up, fallWay)) * turned);
        limp = new() { right = V(.46f, 1.02f + .25f * t, back ? .10f : .02f), left = V(-.50f, .92f + .42f * t, back ? .04f : .03f), weapon = V(.86f, .45f, .05f), footR = V(.20f, 0, .04f), footL = V(-.16f, 0, back ? .10f : -.02f), drop = .34f * (1 - .85f * t), twist = 12 * t, lean = (back ? -10 : 20) * (1 - t) }; var p = Stance.Pose.Mix(from, limp, buckle); p.twist += bent.x * (1 - t); p.lean += bent.y * (1 - t); rig.Set(p, 25 * t);
        if (t >= 1 && !down) Thud(stoodAt + fallWay * (.8f * high), .8f * high, .8f); if (down && late > .5f) Rest();
    }
    Vector3 Flat(Vector3 at) => new(at.x, stoodAt.y, at.z);
    void Thud(Vector3 at, float wide, float loud) { down = true; landedAt = clock; Dusty(at, wide, loud); }
    void Dusty(Vector3 at, float wide, float loud) { Sounds.Now?.Play("fall", at, loud); for (int i = 0; i < 12; i++) Effects.Now?.Dust(at + Vector3.up * .06f + Vector3.Scale(Random.insideUnitSphere, new(wide, .06f, wide)), Random.insideUnitSphere * .7f, new(.30f, .27f, .24f, .30f), Random.Range(.5f, 1), Random.Range(.08f, .18f)); }
    void Rest() { falls = false; foreach (var (m, mid) in coat.Shatter(_ => 0)) { var b = Cuttable.Loose(m, mid, Quaternion.identity, Vector3.one, coat.skin.sharedMaterials.Length > 1 ? coat.skin.sharedMaterials : new[] { coat.skin.sharedMaterial, hot }, Vector3.zero, Vector3.zero); b.isKinematic = true; b.GetComponent<Collider>().enabled = false; } Destroy(gameObject); }

    void LateUpdate() { if (swipeAt > 0 && Time.time > swipeAt + .05f) { swipeAt = -1; if (Now != State.Dead) coat.EndSweep(); } }
}
