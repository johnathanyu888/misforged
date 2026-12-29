using System.Linq;
using UnityEngine;

[DefaultExecutionOrder(60)]
public class Fists : MonoBehaviour
{
    public const int Blows = 8; public const float Lasts = 25;
    public class Fist { public Hand h; public Vector3 a, b, c; public bool ready = true, whooshed; public float idle, near, left, lit, open; public int mix, blows, worn; public float shown; public Effects.Ribbon tail; public GameObject ball; public MeshRenderer look; }
    readonly Fist[] both = { new(), new() }; Player player; Game game; public System.Action<Hit, Vector3, float> Landed; public Fist On(Hand h) => both[h.left ? 0 : 1];
    public static Fists Make(Game g) { var f = new GameObject("Fists").AddComponent<Fists>(); f.transform.SetParent(g.transform); f.game = g; f.player = g.player; f.both[0].h = g.player.left; f.both[1].h = g.player.right; return f; }
    bool Closed(Hand h) => h.tracked && h.Fist && !h.Unseen && !h.Full && !h.call && !h.Hurting && !(h == player.Arm && (player.Armed || player.sword.Bent)) && h.Fingers_ == 0;
    void LateUpdate()
    {
        float dt = Time.deltaTime; if (dt <= 0 || player.paused) return;
        foreach (var f in both)
        {
            var h = f.h; var ahead = h.Fingers; var side = Vector3.Cross(ahead, h.Facing).normalized * .045f; var c = h.palm + ahead * .055f; Vector3 a = c - side, b = c + side; var v = (c - f.c) / dt; bool jumped = (c - f.c).magnitude > .35f; float quick = Vector3.Dot(v - player.Drift, ahead), idle = f.idle; f.idle = Closed(h) ? 0 : f.idle + dt;
            if (quick < .8f) { f.ready = true; f.whooshed = false; } if (f.idle == 0 && quick > 2.2f && !f.whooshed && !jumped) { f.whooshed = true; Sounds.Now?.Play("fist", c, .6f + .1f * quick); } if (idle == 0 && f.idle == 0 && !jumped && f.ready && quick > 1.7f && quick > .45f * (v - player.Drift).magnitude) Swing(f, a, b, v, dt, quick); f.a = a; f.b = b; f.c = c; Imbue(f, dt); Glow(f, Top(h, c), v, dt);
        }
    }
    static readonly int[] Knuckles = { 7, 12, 17, 22 };
    public static Vector3 Top(Hand h, Vector3 c) { var at = c - h.Fingers * .02f; if (h.tracked) { at = Vector3.zero; foreach (int k in Knuckles) at += h.points[k] / 4; } return at + (h.Fingers * .5f - h.Facing).normalized * .068f; }
    void Swing(Fist f, Vector3 a, Vector3 b, Vector3 v, float dt, float quick)
    {
        foreach (var t in Hittable.All.ToArray())
        {
            if (!t || t is Spell || t is Cuttable && t.GetComponentInParent<Item>()) continue; var hit = t.Strike(f.a, f.b, a, b, (b - a).normalized, dt); if (hit == Hit.None) continue;
            f.ready = false; var at = t.Where; float hard = Mathf.Clamp01((quick - 1.4f) / 3.5f); bool blocked = hit == Hit.Clang; f.h.Jolt(-v * (blocked ? .35f : .18f)); Sounds.Now?.Play(blocked ? "clang" : "punch", at, .5f + .5f * hard, blocked ? .8f : 1.15f - .3f * hard); Effects.Now?.Punch(at, v, hard, blocked); Landed?.Invoke(hit, at, hard);
            if (t is Enemy e && e.Alive) { if (!blocked) { e.Harm(.22f + .45f * hard, v * .10f); if (e.Alive && hard > .7f && e.Now == Enemy.State.Reeling) e.Topple(v * .45f + Vector3.up * .4f); else if (e.Alive && hard > .2f) e.Stagger(v * (.20f + .14f * hard)); } if (f.mix > 0 && e.Alive) { Spell.Work(f.mix, e, .45f + .35f * hard, v.normalized); e.Afflict(f.mix, Tuning.AilFor * .7f); } }
            if (f.mix > 0) { Effects.Now?.Impact(f.mix, at, v, 1 + hard, hard > .5f); Effects.Now?.Break(f.mix, at, v.normalized, 26, 3, .24f); game.magic.Strike(f.mix, at, .25f + .2f * hard); Puff.Burst(f.mix, at, .13f + .10f * hard); game.magic.Say("burst", at, 1, f.mix); if (--f.blows <= 0) Out(f); }
            return;
        }
    }
    void Imbue(Fist f, float dt)
    {
        if (f.mix > 0 && (f.left -= dt) <= 0) Out(f); f.open = f.mix > 0 && f.h.tracked && !f.h.Unseen && !f.h.Fist && f.h.Curl4 < .42f ? f.open + dt : 0; if (f.open > .12f) Disperse(f); var from = f.h == player.Arm ? game.magic : game.magic.other; bool near = f.idle == 0 && !(game.magic.duo && game.magic.duo.On) && from.Body(out int mix, out int n, out var at, out float wide) && (at - f.c).magnitude < wide + .085f; f.near = near ? f.near + dt : Mathf.Max(0, f.near - dt * 2); if (!near) return; from.Body(out mix, out n, out at, out _);
        for (float k = dt * 40; k > Random.value; k--) Effects.Now?.Wisp(mix, at + Random.insideUnitSphere * .05f, (f.c - at) * 4 + Random.insideUnitSphere * .3f, .07f); if (f.near < .22f) return; f.near = 0; if (!from.Spend(1)) return; from.Hush(); Light(f, mix, n);
    }
    public void Light(Fist f, int mix, int n = 1) { f.mix = mix; f.blows = Blows + 2 * (n - 1); f.left = Lasts; f.lit = 1; game.magic.known.Add(mix); game.magic.Strike(mix, f.c, 1.3f); game.magic.Say("fist", f.c, 1, mix); Effects.Now?.Break(mix, f.c, Vector3.up * .5f, 40, 1.8f, .12f); Hint.Say($"{Elements.All[mix].name} fist", 2, Style.Element, mix); }
    void Disperse(Fist f)
    {
        var at = Top(f.h, f.c); Leaving.Go(f.mix, at, .08f, Vector3.up * .5f, .45f); for (int i = 0; i < 26; i++) { var o = Random.onUnitSphere; Effects.Now?.Wisp(f.mix, at + o * .03f, o * Random.Range(.4f, 1.1f) + Vector3.up * .45f, .08f); } game.magic.Say("cancel", at, .7f, f.mix); f.open = 0; f.shown = 0; f.mix = 0; f.tail = null;
    }
    void Out(Fist f) { Effects.Now?.Break(f.mix, f.c, Vector3.up * .3f, 18, 1, .10f); f.mix = 0; f.tail = null; }
    void Glow(Fist f, Vector3 c, Vector3 v, float dt)
    {
        bool shows = f.mix > 0 && f.h.tracked && !f.h.Unseen; if (shows) { if (f.worn != f.mix) { if (f.shown > .3f) Leaving.Go(f.worn, c, .09f, Vector3.up * .3f); f.worn = f.mix; f.shown = Mathf.Min(f.shown, .2f); } } f.shown = Mathf.MoveTowards(f.shown, shows ? 1 : 0, dt * (shows ? 5 : 2.6f)); if (f.ball && f.ball.activeSelf != f.shown > 0) f.ball.SetActive(f.shown > 0); if (f.shown <= 0 || !(Effects.Now is { } fx)) return; if (!f.ball) { f.ball = Spell.Ball("Fist fire", f.worn, .1f); f.ball.transform.SetParent(transform); f.look = f.ball.GetComponent<MeshRenderer>(); } f.lit = Mathf.MoveTowards(f.lit, 0, dt * 2); float here = Mathf.SmoothStep(0, 1, f.shown), fade = Mathf.Clamp01(f.mix > 0 ? f.left : 1) * here; f.tail ??= fx.Tail(f.worn, .24f); fx.Follow(f.tail, c, (.022f + .016f * Mathf.Clamp01(v.magnitude / 4) + .02f * f.lit) * fade, 1.1f);
        f.ball.transform.position = c; f.ball.transform.localScale = Vector3.one * ((.076f + .024f * f.lit + .004f * Mathf.Sin(Time.time * 9)) * Mathf.Lerp(.4f, 1, fade) * Mathf.Min(1, here * 2)); Spell.Paint(f.look, f.worn, .34f + .5f * (1 - fade), .8f, Vector3.up * .8f - Vector3.ClampMagnitude(v, 4) * .35f);
        for (float k = dt * (24 + 14 * v.magnitude) * fade; k > Random.value; k--) { var o = Random.onUnitSphere * .038f; fx.Wisp(f.worn, c + o, o * 2.2f + Vector3.up * .32f + v * .12f, .062f); }
    }
}
