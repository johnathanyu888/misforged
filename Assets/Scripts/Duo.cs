using System.Collections.Generic;
using UnityEngine;

public class Duo : MonoBehaviour
{
    public enum Shape { Ball, Squeezed, Drawn } Magic magic; Player player; GameObject ball; MeshRenderer look; MeshRenderer[] bits; int mix; int signL, signR, sumOf = 1; Sheet strandA, strandB, seam; float touch, puff, same, broke, start, gap, squeeze, draw, age, left, fly, hum, pulse, spent, circle, around; Vector3 mid, side, was, a0, b0, va, vb; Transform cam;
    public bool On => mix != 0; public int Mix => mix; public float Squeeze => squeeze; public float Draw => draw; public Shape Now => mix == 0 ? Shape.Ball : squeeze > .12f ? Shape.Squeezed : draw > .12f ? Shape.Drawn : Shape.Ball; public Vector3 Middle => mid; public float Span => gap - .11f; float Thick => .125f * (1 - .22f * draw);
    public static Duo Make(Magic magic, Player player)
    {
        var d = new GameObject("Two-handed magic").AddComponent<Duo>(); d.transform.SetParent(magic.transform); d.magic = magic; d.player = player; d.cam = Camera.main.transform; d.ball = Spell.Ball("Shared", 1, .1f); d.ball.transform.SetParent(d.transform); d.look = d.ball.GetComponent<MeshRenderer>(); d.ball.SetActive(false); d.bits = Spell.Bits(d.transform); d.strandA = new Sheet("Reach", d.transform); d.strandB = new Sheet("Reach back", d.transform); d.seam = new Sheet("Seam", d.transform); return d;
    }
    bool Can(Hand h) => h.tracked && !h.held && !h.call && !h.Hurting && !(h == player.Arm && player.Armed);
    int Sign(Hand h) { var to = (player.Head - h.palm).normalized; return Can(h) && Vector3.Dot(h.Fingers, Vector3.up) > -.25f && Vector3.Dot(-to, player.Aiming) > .25f ? h.Fingers_ : 0; }
    static Vector3 Tip(Hand h) => (h.points[10] + h.points[15] + h.palm) / 3;

    void LateUpdate()
    {
        float dt = Time.deltaTime; if (dt <= 0) return; var l = player.left; var r = player.right; if (spent > 0) { spent = Sign(l) == 0 && Sign(r) == 0 ? spent - dt * 6 : spent - dt; magic.Pause(); magic.other.Pause(); return; } if (!On) { Wait(l, r, dt); if (!On) Meet(l, r, dt); return; } if (Lap > 0) Part();
        int sl = Sign(l), sr = Sign(r); bool lost = l.Unseen || r.Unseen, open = !lost && (sl == 0 && l.Curl4 < .3f || sr == 0 && r.Curl4 < .3f || !Can(l) || !Can(r)); age += dt; left -= dt; pulse = Mathf.MoveTowards(pulse, 0, dt * 2.5f); broke = !lost && (open || sl != signL && sr != signR) ? broke + dt : Mathf.Max(0, broke - dt * 2); if (broke > .28f || left < 0) { if (open && left > 0 && signL != signR && (Can(l) || Can(r))) { int e = mix, n = sumOf; var at = mid; var to = Can(player.Off) && player.Off.Curl4 < .3f ? magic : magic.other; End(false); to.Give(e, n, at); return; } if (left < 0) Hint.Say("The spell faded."); End(true); return; }
        Vector3 a = Tip(l), b = Tip(r); if (!lost) { va = Vector3.Lerp(va, (a - a0) / dt - player.Drift, 1 - Mathf.Exp(-dt * 26)); vb = Vector3.Lerp(vb, (b - b0) / dt - player.Drift, 1 - Mathf.Exp(-dt * 26)); } a0 = a; b0 = b;
        var way = player.Aiming; var go = (va + vb) / 2; float ahead = Vector3.Dot(go, way), least = Mathf.Min(Vector3.Dot(va, way), Vector3.Dot(vb, way)); fly = age > .35f && ahead > .55f && least > .35f && ahead > go.magnitude * .7f ? fly + ahead * dt : Mathf.MoveTowards(fly, 0, dt * .6f); if (age > .35f && magic.Flicked && magic.other.Flicked) { Throw(way); return; } if (fly > .07f && ahead > .85f) { Throw((way * .75f + go.normalized * .25f).normalized); return; }
        float now = (a - b).magnitude; if (!lost && ahead < .7f) { gap = Mathf.Lerp(gap, now, 1 - Mathf.Exp(-dt * 18)); } float wasS = squeeze, wasD = draw; draw = Mathf.Clamp01((gap - start - .04f) / .34f); squeeze = Mathf.Clamp01((start - gap - .02f) / Mathf.Max(.08f, start - .09f)); if ((int)(squeeze * 4) > (int)(wasS * 4) || (int)(draw * 4) > (int)(wasD * 4)) { pulse = 1; if (squeeze > draw) Sounds.Now?.Play("squeeze", mid, .6f, .9f + .5f * squeeze); else Sounds.Now?.Play("stretch", mid, .6f, 1.1f - .3f * draw); }
        mid = Vector3.Lerp(mid, (a + b) / 2, 1 - Mathf.Exp(-dt * 24)); side = (b - a).normalized; for (float c = dt * 90 * draw + Random.value; c > 1; c--) { float o = Random.Range(-1f, 1); Effects.Now?.Wisp(mix, mid + side * (o * gap * .42f) + Random.insideUnitSphere * .02f, side * (Mathf.Sign(o) * Random.Range(.3f, 1.0f)) + Vector3.up * (mix == 4 ? -.1f : .25f), .06f); }
        float pulled = Mathf.SmoothStep(0, 1, draw * 1.5f), grown = Mathf.SmoothStep(0, 1, age / .35f), shake = squeeze * squeeze * .006f; ball.SetActive(true); ball.transform.position = mid + Random.insideUnitSphere * shake; ball.transform.localScale = Vector3.one * (grown * Mathf.Lerp(.125f, .088f, squeeze) * (1 + .18f * pulse + .05f * Mathf.Sin(Time.time * (6 + 26 * squeeze)))); if (pulled > 0) Spell.Stretch(look, mix, side, gap - .11f, Thick, pulled, 0, .5f); else Spell.Paint(look, mix, 0, .5f + squeeze, Vector3.up * (1 - squeeze), Mathf.SmoothStep(0, 1, squeeze * 1.35f)); Spell.Strew(bits, mix, mid, side, gap, pulled, 1);
        for (hum += dt * (14 + 130 * squeeze); hum > 1; hum--) { if (squeeze > .05f) { var from = Random.onUnitSphere * Mathf.Lerp(.16f, .34f, squeeze); Effects.Now?.Wisp(mix, mid + from, -from * 5.5f + Vector3.Cross(from, Vector3.up) * 7, .05f + .04f * squeeze); } else Effects.Now?.Wisp(mix, mid + Random.insideUnitSphere * .05f, Vector3.up * .4f + Random.insideUnitSphere * .2f, .07f); }
        if (squeeze > .3f && Random.value < dt * 30 * squeeze) Effects.Now?.Spark(mid, Random.onUnitSphere * (1 + 2.5f * squeeze), Elements.All[mix].core * (2 + 3 * squeeze), .25f, .004f);
        var face = -player.Aiming; float room = Mathf.Min((mid - l.palm).magnitude, (mid - r.palm).magnitude) - .055f; around = Mathf.Lerp(around, Mathf.Clamp(room, .045f, .13f), 1 - Mathf.Exp(-dt * 12)); circle = Mathf.MoveTowards(circle, room > .035f ? 1 : 0, dt * 4); if (circle > .01f) Effects.Now?.Glyph(mix, mid - face * .10f, face, grown * circle, Mathf.Min(around, Mathf.Max(.03f, room)));
    }
    void Wait(Hand l, Hand r, float dt)
    {
        int s = Sign(l); bool match = s != 0 && s == Sign(r) && !l.Unseen && !r.Unseen && (Tip(l) - Tip(r)).magnitude is > .10f and < .62f && magic.Only(s) && magic.other.Only(s) && l.speed.magnitude < .9f && r.speed.magnitude < .9f; same = match ? same + dt : 0; if (same < .16f) return; signL = signR = s; sumOf = 2; Begin(s, l, r);
    }
    void Begin(int e, Hand l, Hand r)
    {
        same = 0; mix = e; age = broke = fly = squeeze = draw = 0; left = 20; a0 = Tip(l); b0 = Tip(r); va = vb = default; start = gap = (a0 - b0).magnitude; circle = 0; around = .13f; mid = was = (a0 + b0) / 2; magic.Hush(); magic.other.Hush(); magic.Say("sign", mid, 1.4f, mix); magic.Strike(mix, mid, .9f); Effects.Now?.Break(mix, mid, Vector3.up * .5f, 30, 1.4f, .10f); Effects.Now?.Halo(mix, mid, (cam.position - mid).normalized, 1.2f); magic.Say("duo", mid, 1, mix);
    }
    public float Lap { get; private set; } public int Puffs { get; private set; }
    void Part() { Lap = touch = 0; foreach (var s in new[] { strandA, strandB, seam }) { s.Clear(); s.Draw(1, default); } }
    void Meet(Hand l, Hand r, float dt)
    {
        bool two = magic.Body(out int a, out int na, out var pa, out float ra) & magic.other.Body(out int b, out int nb, out var pb, out float rb); Tug(two, ra + rb, dt);
        if (!two) { if (Lap > 0) Part(); return; }
        var gap = pb - pa; float d = gap.magnitude, lap = 1 - d / (ra + rb); if (lap <= -.35f) { if (Lap > 0) Part(); return; } Lap = Mathf.Max(.001f, lap); var axis = d > .002f ? gap / d : cam.right; var on = pa + axis * Mathf.Clamp(d * .5f + (ra * ra - rb * rb) / Mathf.Max(.01f, 2 * d), 0, d);
        Join(pa, pb, axis, on, ra, rb, a, b, lap); if (lap > 0) React(a, b, on, axis, Mathf.Sqrt(Mathf.Max(.0001f, ra * ra - d * d * .25f)), lap, dt);
        touch = lap > .33f ? touch + dt : 0; if (touch < .08f) return; var hand = magic.Full || magic.other.Full; Part(); int mixed = a | b, n = Mathf.Min(na + nb, 8); var at = (pa + pb) / 2; magic.Say("join", at, n, mixed); magic.Strike(mixed, at, 1.1f); Effects.Now?.Break(mixed, at, Vector3.up * .4f, 34, 1.7f, .12f); Effects.Now?.Halo(mixed, at, (cam.position - at).normalized, 1.6f);
        if (hand || Sign(l) == 0 || Sign(r) == 0) { magic.Hush(); magic.other.Hush(); magic.Give(mixed, n, at); return; } signL = Sign(l); signR = Sign(r); sumOf = n; Begin(mixed, l, r); mid = at;
    }
    public const float Near = .60f, Pull = .45f; float drawn, beside; public float Drawn => drawn;
    void Tug(bool two, float reach, float dt)
    {
        var o = magic.other; var gap = o.Poised - magic.Poised; bool near = two && !magic.Full && !o.Full && gap.magnitude < reach * 1.04f && player.left.speed.magnitude < 1.4f && player.right.speed.magnitude < 1.4f; beside = near ? beside + dt : Mathf.Max(0, beside - dt * 3); drawn = Mathf.MoveTowards(drawn, near && beside > Near ? 1 : 0, dt / (near ? Pull : .25f)); float k = drawn * drawn; magic.tug = gap * (.46f * k); o.tug = gap * (-.46f * k);
    }
    void Join(Vector3 pa, Vector3 pb, Vector3 axis, Vector3 on, float ra, float rb, int a, int b, float lap)
    {
        float t = Time.time, k = Mathf.InverseLerp(-.35f, .5f, lap); var u = Vector3.Cross(axis, cam.forward).normalized; var w = Vector3.Cross(axis, u); strandA.Clear(); strandB.Clear(); seam.Clear();
        void Strand(Sheet s, Vector3 from, Vector3 to, float r, float turn) { const int L = 18; for (int i = 0; i < L; i++) { float v = i / (L - 1f), th = turn + v * 5.2f - t * 4.2f, wide = .0085f * k * Mathf.Sin(Mathf.PI * Mathf.Min(1, v * 1.15f)) * (.75f + .25f * Mathf.Sin(v * 9 - t * 8)); var p = Vector3.Lerp(from, to, v) + (u * Mathf.Cos(th) + w * Mathf.Sin(th)) * (r * (.80f + .12f * Mathf.Sin(v * 7 + t * 3))); var over = Vector3.Cross((to - from).normalized + (w * Mathf.Cos(th) - u * Mathf.Sin(th)) * .6f, cam.position - p).normalized; for (int j = 0; j < 3; j++) { float x = j - 1; s.Add(p + over * (x * wide), new(v * 3 - t * 1.5f, Mathf.Abs(x), 1.8f, 2), new(.4f, .55f * k * Mathf.Sin(Mathf.PI * v) * (1 - .6f * Mathf.Abs(x)), .7f, 1)); } } s.Weave(0, L, 3); s.Draw(a == 0 ? 1 : s == strandA ? a : b, new(1.6f, 1.2f, 0, 1), true); }
        if (a < 4) Strand(strandA, pa, pb + axis * rb * .4f, ra, 0); else strandA.Draw(1, default); if (b < 4) Strand(strandB, pb, pa - axis * ra * .4f, rb, 3.1f); else strandB.Draw(1, default);
        if (lap > .02f) { float half = (pb - pa).magnitude * .5f, ring = Mathf.Sqrt(Mathf.Max(.00001f, ra * ra - half * half)); const int N = 26; for (int i = 0; i < N; i++) { float th = i * 6.2832f / (N - 1); var o = u * Mathf.Cos(th) + w * Mathf.Sin(th); float r = ring * (1.02f + .06f * Mathf.Sin(th * 5 + t * 6) + .04f * Mathf.Sin(th * 9 - t * 4)); for (int j = 0; j < 3; j++) seam.Add(on + o * (r + (j - 1) * .007f), new(th * 1.4f, j / 2f, 2.4f, 2), new(.5f, j == 1 ? .85f : 0, .75f, 1)); } seam.Weave(0, N, 3); } seam.Draw(a | b, new(1.2f, 1.6f, 0, 0), true);
    }
    void React(int a, int b, Vector3 on, Vector3 axis, float ring, float lap, float dt)
    {
        var fx = Effects.Now; if (!fx) return; int all = 0; int[] pairs = { 0, 0, 0, 0, 0, 0 }; void Has(int x, int y, int k) { if ((a & x) != 0 && (b & y) != 0 || (a & y) != 0 && (b & x) != 0) pairs[all++] = k; } Has(1, 4, 1); Has(1, 2, 2); Has(1, 8, 3); Has(2, 4, 4); Has(2, 8, 5); Has(4, 8, 6); if (all == 0) pairs[all++] = 0;
        Sounds.Now?.React(pairs[Random.Range(0, all)], on, lap); var u = Vector3.Cross(axis, cam.forward).normalized; var w = Vector3.Cross(axis, u);
        for (puff += dt * (9 + 13 * Mathf.Clamp01(lap * 1.5f)); puff > 1; puff--)
        {
            Puffs++; float th = Random.value * 6.2832f; var o = u * Mathf.Cos(th) + w * Mathf.Sin(th); var p = on + o * (ring * Random.Range(.55f, 1.05f)) + (cam.position - on).normalized * (ring * .8f); var up = Vector3.up; var whirl = Vector3.Cross(axis, o);
            switch (pairs[Random.Range(0, all)])
            {
                case 1: if (Random.value < .38f) Puff.Waft(5, p, Random.Range(.026f, .050f), up * Random.Range(.16f, .30f) + o * .06f); break;
                case 2: fx.Spark(p, whirl * .55f + up * .45f + o * .15f, new Color(2.4f, 1.0f, .22f), Random.Range(.35f, .7f), Random.Range(.0025f, .0045f)); if (Random.value < .10f) fx.Spark(p, o * 1.1f, new Color(1.2f, 1.9f, 3), .12f, .005f); break;
                case 3: if (Random.value < .55f) fx.Spark(p, o * .25f + up * .10f, new Color(2.8f, .85f, .10f), .55f, Random.Range(.004f, .0065f), true); else fx.Dust(p, up * .22f, new(.20f, .16f, .15f, .9f), 1.1f, .060f); break;
                case 4: if (Random.value < .6f) fx.Spark(p, whirl * .5f + o * .2f + up * .15f, new Color(.55f, .85f, 1.2f), .5f, .0028f, true); else fx.Dust(p, whirl * .25f + up * .05f, new(1.2f, 1.6f, 1.8f, .85f), 1.0f, .070f); break;
                case 5: if (Random.value < .55f) fx.Dust(p, whirl * .55f + up * .08f, new(1.0f, .78f, .50f, .95f), .9f, .065f); else fx.Spark(p, whirl * .8f + o * .15f, new Color(.70f, .55f, .34f), .45f, .0024f, true); break;
                case 6: if (Random.value < .5f) fx.Spark(p, o * .20f + up * .12f, new Color(.18f, .30f, .34f), .55f, .0045f, true); else fx.Wisp(12, p, o * .18f + up * .22f, .030f); break;
                default: fx.Wisp(a, p, o * .22f + up * .28f, .034f); break;
            }
        }
    }
    void Throw(Vector3 way)
    {
        float s = squeeze, d = draw; int e = mix; if (!magic.Spend(2)) { End(true); return; } var at = mid; way = magic.Guide(way, at); player.left.Jolt(-way * 1.8f); player.right.Jolt(-way * 1.8f); magic.known.Add(e);
        if (d > .12f) { Wave.Send(e, new() { mid - side * (Span / 2), mid + side * (Span / 2) }, way, 1 + 1.6f * d, Thick); Shock.Make(e, new(mid.x, 0, mid.z), 1 + d, false, null, false); magic.Say("wave", at, 1.6f + d, e); }
        else { var ball_ = Spell.Send(e, at, way, 1.3f + 1.2f * s, false, 1.25f + .25f * s); ball_.blast = s; Effects.Now?.Launched(e, at, way, 1.5f + s); magic.Say("launch", at, 1.5f + s, e); } magic.Say(d > .12f ? "duo-wave" : s > .12f ? "duo-blast" : "duo-throw", at, 1, e); End(false); spent = 1.4f;
    }
    void End(bool fades) { if (fades) { magic.Strike(mix, mid, .5f); Effects.Now?.Break(mix, mid, Vector3.up * .35f, 40, 1.5f, .14f); magic.Say("cancel", mid, 1, mix); Leaving.Go(mix, mid, Mathf.Min(.125f, ball.transform.localScale.x)); foreach (var r in bits) if (r.gameObject.activeSelf) Leaving.Go(mix, r.transform.position, r.transform.localScale.x); } mix = 0; squeeze = draw = same = broke = 0; ball.SetActive(false); foreach (var r in bits) r.gameObject.SetActive(false); magic.Hush(); magic.other.Hush(); }
    public void Stop() { if (On) End(true); }
    void OnDestroy() { strandA?.Free(); strandB?.Free(); seam?.Free(); }
}
