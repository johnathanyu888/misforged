using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public partial class Dragon : Hittable
{
    public enum State { Landing, Watching, Rearing, Biting, Clawing, Breathing, Spitting, Stunned, Dead, Slamming, Sweeping, Buffeting, Scorching, Hopping }
    public State Now { get; private set; } public const float Full = 34; public float health = Full; public bool Alive => Now != State.Dead; public System.Action Fell; public event System.Action<string, Vector3> Did; public Vector3 Heart => chest.position; public Vector3 HeadAt => head.position;
    Garment coat; Player player; PlayerBody body; Rounds rounds; Material hot; Transform hips, spine, chest, head, jaw; Transform[] neck, tail, wings, fore, all; readonly Dictionary<Transform, Quaternion> home = new(); float clock, stun, scored = -1, burnt, open, flap, next = 2.4f, slam; int turn, claw, spat; Vector3 ground, aim, reach, lastHead; bool bit; State then; float lunge, gap;
    const float Down = 2.6f, Size = Tuning.DragonSize; Vector3 Eye => player.Head / Size; Vector3 Skull => head.position / Size; Vector3 Core => chest.position / Size;
    void Tell(string what, Vector3 at) => Did?.Invoke(what, at * Size);
    static void Dust(Vector3 at, Vector3 v, Color c, float life, float size) => Effects.Now?.Dust(at * Size, v * 1.4f, c, life * 1.15f, size * Size);
    static void Spark(Vector3 at, Vector3 v, Color c, float life, float size, bool falls = false) => Effects.Now?.Spark(at * Size, v * 1.4f, c, life, size * 1.4f, falls);

    public static Dragon Make(GameObject prefab, Material hot, Player player, Rounds rounds, Vector3 at)
    {
        var g = Instantiate(prefab, at + (Vector3.up * 26 + Vector3.forward * 22) * Size, Quaternion.LookRotation(Vector3.back)); g.name = "Dragon"; g.SetActive(false); g.transform.localScale = Vector3.one * Size; var d = g.AddComponent<Dragon>(); d.hot = hot; d.player = player; d.body = player.GetComponent<PlayerBody>(); d.rounds = rounds; d.ground = at / Size; d.coat = g.GetComponent<Garment>(); d.coat.skin.updateWhenOffscreen = true;
        d.all = d.coat.skin.bones; Transform B(string n) => d.all.First(t => t.name == n); foreach (var t in d.all) d.home[t] = t.localRotation; d.hips = B("Hips"); d.spine = B("Spine"); d.chest = B("Chest"); d.head = B("Head"); d.jaw = B("Jaw"); d.neck = new[] { B("Neck1"), B("Neck2"), B("Neck3"), B("Neck4") }; d.tail = Enumerable.Range(1, 6).Select(i => B("Tail" + i)).ToArray(); d.wings = d.all.Where(t => t.name.Contains("Wing")).ToArray(); d.fore = d.all.Where(t => t.name.Contains("Fore") && !t.name.Contains("Wing")).ToArray();
        g.SetActive(true); d.Fit();  return d;
    }

    void Go(State s) { Now = s; clock = 0; bit = false; }
    static float Ease(float t) => Mathf.SmoothStep(0, 1, t);

    void Update()
    {
        float dt = Time.deltaTime * Tuning.DragonTempo; if (Now == State.Dead || dt <= 0) return; clock += dt; Vector3 eye = Eye, face = player.Head; var flat = Vector3.ProjectOnPlane(eye - transform.position / Size, Vector3.up); float want = 0, low = 0, roar = 0; Vector3 at; var mouth = head.position + head.rotation * MouthWay * (.5f * Size); Vector3 look = eye;
        if (burnt > 0) { burnt -= dt; Harm(dt * .5f, chest.position); if (Now == State.Dead) return; }
        switch (Now)
        {
            case State.Landing: Arrive(dt); if (clock > Down + 1.8f) Go(State.Watching); break;
            case State.Watching: if (Watch(eye, flat, dt)) { Go(State.Rearing); aim = eye; Did?.Invoke("rear", head.position); if (Effects.Now) Effects.Now.Due = then; } break;
            case State.Rearing: want = -1; roar = then is State.Breathing or State.Spitting ? .5f : .15f; if (then is State.Breathing or State.Spitting) for (int i = 0; i < 2; i++) Effects.Now?.Spark(mouth + Random.insideUnitSphere * .5f, (mouth - head.position) * .2f - Random.insideUnitSphere, new(3, 1, .15f), .35f, .018f); if (clock > (then == State.Biting ? .9f : 1.1f)) { Go(then); aim = eye; gap = Mathf.Clamp(flat.magnitude - (then == State.Biting ? 3.3f : 2.2f), 0, 4); spat = 0; claw ^= 1; } break;
            case State.Biting: want = clock < .32f ? Ease(clock / .32f) : 1 - Ease((clock - .55f) / .7f); roar = clock < .26f ? 1 : 0; look = aim; if (!bit && clock is > .10f and < Tuning.BiteEnd && Snaps(out at)) { bit = true; rounds.Hurt(2, at, transform.forward); } if (clock > 1.4f) Rest(1.6f); break;
            case State.Clawing: { float k = clock < .5f ? -Ease(clock / .5f) * .6f : Ease((clock - .5f) / .22f); reach = clock < 1 ? new(claw == 0 ? 1 : -1, k, 0) : Vector3.Lerp(reach, Vector3.zero, dt * 6); if (!bit && clock is > .5f and < .8f) { if (Claws(claw, out at)) { bit = true; rounds.Hurt(1.5f, at, transform.forward); } if (slam == 1 && clock > .7f) { slam = 2; } } if (clock > 1.3f) { slam = 1; reach = Vector3.zero; Rest(1.5f); } break; }
            case State.Breathing:
                {
                    float k = clock / 2.2f; roar = 1; want = .1f; var side = Vector3.Cross(Vector3.up, flat.normalized); look = aim + side * Mathf.Lerp(-3.2f, 3.2f, k) * (turn % 2 == 0 ? 1 : -1); low = .1f; var way = (new Vector3(look.x * Size, face.y > 1.25f ? 1.45f : 1.55f, look.z * Size) - mouth).normalized; Effects.Now?.Breathe(mouth, way, dt);
                    bool safe = Wave.Stops(mouth, face); if (!bit && !safe && clock > .25f && body.Hit(mouth, mouth + way * 14, mouth, mouth + way * 14, .20f, out _, out at)) { bit = true; rounds.Hurt(1.5f, at, way); } if (k > 1) Rest(1.8f); break;
                }
            case State.Spitting: roar = .8f; if (spat < 3 && clock > .35f + spat * .6f) { var s = Spell.Send(Elements.Fire, mouth, face + Vector3.down * .2f - mouth, 1, true, .62f); s.side = spat % 2; s.Stolen += Game.Now.magic.Steal; spat++; Did?.Invoke("spit", mouth); } if (clock > 2.4f) Rest(1.4f); break;
            case State.Stunned: low = 1; if (clock > 4) { stun = 0; Go(State.Watching); next = 1; } break;
            default: More(eye, flat, dt, ref look, ref roar); break;
        }
        open = Mathf.Lerp(open, roar, 1 - Mathf.Exp(-dt * 12)); rig.place += Yield(Vector3.zero); Pose(look, want, low, dt); lastHead = mouth;
    }
    void Rest(float s) { Go(State.Watching); next = s * Mathf.Lerp(.6f, 1, health / Full); }
    Vector3 Paw(int side) => rig.Toe(side);
    Vector3 MouthWay => rig.FaceLocal;

    public override Hit Strike(Vector3 hilt0, Vector3 tip0, Vector3 hilt1, Vector3 tip1, Vector3 edge, float dt, Sword by = null)
    {
        if (Now == State.Dead) return Hit.None; float len = (tip1 - hilt1).magnitude, wide = len + 8 * Size; if ((Heart - hilt1).sqrMagnitude > wide * wide) return Hit.None; Placed(); if (!shape.Sweep(hilt0, tip0, hilt1, tip1, by ? by.Half : .004f, Hull.All, out var c)) return Hit.None;
        var (h, e) = At(hilt0, tip0, hilt1, tip1, c.t); var blade = (e - h) / len; var on = c.on; float g = c.f, worth = worths[c.i]; var v = Moving(hilt0, tip0, hilt1, tip1, g, blade, dt); Where = on; Way = v; Facet = c.n; Hard = Tuning.Scale; if (Stabs(tip0, tip1, blade, v, g, dt, by, out float drive)) { if (Time.time < scored + .45f) return Hit.Stab; scored = Time.time; Way = blade * drive; Gash.Pierce(on, c.n, edge, shape.Of(c.i), hot, false); by.Touched(null, on); Harm(worth * by.Bite * 1.3f, on); return Hit.Stab; } if (v.magnitude < 1.5f) return Hit.Bash; float bite = by ? by.Bite : 1, heft = by ? by.Heft : 1; if (!Cuts(v, edge, g, by)) { if (v.magnitude * heft > 5 && Time.time > scored + .3f) { scored = Time.time; Harm(.35f * heft * worth, on); } return Hit.Bash; }
        if (Time.time > scored + .3f) { scored = Time.time; var (P, N, T) = coat.Posed(); Gash.Burn(P, N, T, on, h, blade, len, v.normalized, on, on, .5f * Size, shape.Of(c.i), hot); by?.Touched(null, on); Harm(worth * bite * Mathf.Clamp(v.magnitude / 5, .6f, 1.6f), on); } return Hit.Gash;
    }
    public bool Touch(Spell s, Vector3 a, Vector3 b)
    {
        if (Now == State.Dead) return false; Placed(); if (!shape.Sweep(a, a + Vector3.up * .01f, b, b + Vector3.up * .01f, .12f, Hull.All, out var c)) return false; var r = Elements.All[s.mix]; if (r.burn > 0) burnt = Mathf.Max(burnt, r.burn * .5f); if (r.blind > 0 || r.freeze > 0 || r.hold > 0) next = Mathf.Max(next, 2.5f); Harm(r.hurt * s.power * 1.1f * worths[c.i], c.on); return true;
    }
    void Harm(float much, Vector3 at)
    {
        if (Now is State.Dead or State.Landing) return; health -= much; stun += much; Flinch(much, at); if (health <= 0) { Die(); return; } if (stun > Full * .22f && Now != State.Stunned) { stun = 0; Go(State.Stunned); reach = Vector3.zero; opened = false; Did?.Invoke("stun", head.position); Hint.Say("It's down! Run in!"); }
    }
    void Die() { Now = State.Dead; clock = 0; dying = 0; Did?.Invoke("dying", head.position); }
    void Shatter()
    {
        var heart = chest.position; int G(Transform t) => t.IsChildOf(neck[2]) ? 0 : t.IsChildOf(neck[0]) ? 1 : t.IsChildOf(tail[3]) ? 2 : t.IsChildOf(tail[0]) ? 3 : t.name.Contains("Wing") ? t.name.Contains("Left") ? 4 : 5 : t.IsChildOf(chest) ? 6 : 7; foreach (var (m, mid) in coat.Shatter(G)) Cuttable.Loose(m, mid, Quaternion.identity, Vector3.one, new[] { coat.skin.sharedMaterials[0], hot }, (mid - heart) * .5f + Vector3.up * 1.2f, Random.insideUnitSphere * .8f);
        for (int i = 0; i < 6; i++) Effects.Now?.Burst(heart + Random.insideUnitSphere * (1.6f * Size), new(1.4f, 2.2f, 3.4f), 50, 4, .014f, 1.2f); Did?.Invoke("die", heart); Fell?.Invoke(); Destroy(gameObject, .05f);
    }
}
