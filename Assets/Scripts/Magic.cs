using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class Magic : MonoBehaviour
{
    public int Mix { get; private set; } public int Count { get; private set; } public int Shape { get; private set; } = 1; public int Formed { get; private set; } public float charge = 1; public int Smeared => smearLeft > 0 ? smear : 0; public readonly HashSet<int> known = new(); public Vector3 PotAt => pot.transform.position; public bool Full => Count > 0;
    public event System.Action<string, Vector3, float> Did; public event System.Action<int> Found; public void Say(string what, Vector3 at, float much = 1) => Did?.Invoke(what, at, much);
    Player player; Sword sword; GameObject pot, above; MeshRenderer potLook, aboveLook; float left, sign, off, smearLeft, touching, bandFor, swell; int signing, smear, band; Vector3 up0, near0, hilt0, tip0; float since, nearSince; bool wasNear; const float Cost = .15f;
    readonly float[] coat = new float[16]; int coatMix; bool spreading, carries; public float Posing { get; private set; } public float Pushing { get; private set; } int posed; public float[] Pose => Elements.Hands[posed]; Effects.Ribbon[] tips = new Effects.Ribbon[5]; readonly Vector4[] casts = new Vector4[2], colors = new Vector4[2]; float flare;
    public float Covered { get { int n = 0; foreach (float c in coat) if (c > .5f) n++; return n / 16f; } }

    public static Magic Make(Player player, Rounds rounds)
    {
        var m = new GameObject("Magic").AddComponent<Magic>(); m.player = player; m.sword = player.sword; m.pot = Spell.Ball("Pot", 1, .1f); m.above = Spell.Ball("Element", 1, .1f); m.potLook = m.pot.GetComponent<MeshRenderer>(); m.aboveLook = m.above.GetComponent<MeshRenderer>(); m.pot.transform.SetParent(m.transform); m.above.transform.SetParent(m.transform); m.pot.SetActive(false); m.above.SetActive(false);
        m.sword.Cutting += m.Carried; m.sword.Struck += (hit, _, _) => { float k = m.sword.Data == null ? 1 : Stuff.Woods[m.sword.Data.wood].magic; if (hit is Hit.Cut or Hit.Gash) m.charge = Mathf.Min(1, m.charge + (hit == Hit.Cut ? .14f : .07f) * k); }; rounds.Cast += m.Foe; return m;
    }

    void Foe(Enemy e, int side) { int[] mixes = { 1, 2, 4, 8, 3, 6 }; int mix = e.Brew > 0 ? e.Brew : mixes[Random.Range(0, Game.Now.rounds.round > 5 ? 6 : 4)]; var to = player.Head + Vector3.down * .25f; var s = Spell.Send(mix, 1, 2, e.CastHand + e.transform.forward * .2f, to - e.CastHand, 1, true, .55f); s.side = side; s.Stolen += Steal; Say("cast", e.CastHand); }
    public void Steal(Spell s) { Words.Pop(Elements.All[s.mix].name + " taken", s.transform.position, Style.Element, s.mix); for (int b = 1; b <= 8; b *= 2) if ((s.mix & b) != 0) Add(b, s.transform.position); Say("steal", s.transform.position); }


    public void Add(int element, Vector3 from)
    {
        if (Count == 0) { pot.transform.position = from; Mix = 0; Shape = 1; } if (!player.Off.tracked && System.Array.IndexOf(Elements.Singles, element) >= 0) { posed = element; Posing = .55f; } int was = Mix; Mix |= element; Count = Mathf.Min(Count + 1, 8); left = 8; swell = 1; pot.SetActive(true); Effects.Now?.Break(element, from, Vector3.up * .4f, 16, .9f, .12f); Say(was != 0 && was != Mix ? "mix" : "push", from, Count);
        if (was != Mix && known.Add(Mix) && Count > 1) { Hint.Say("New: " + Elements.All[Mix].name + "!", 3, Style.Element, Mix); Found?.Invoke(Mix); }
    }
    public void Cancel() { if (Formed != 0) { Formed = 0; above.SetActive(false); } if (Count == 0) return; Effects.Now?.Break(Mix, PotAt, Vector3.down * .3f, 20, 1, .12f); Clear(); Say("cancel", PotAt); }
    void Clear() { Count = 0; Mix = 0; pot.SetActive(false); }
    public void Squeeze(int shape) { shape = Mathf.Clamp(shape, 0, 3); if (Shape != shape && Count > 0) { Shape = shape; swell = .7f; Say("shape", PotAt, shape); } }

    public bool Launch(int how, Vector3 way, float heavy = 1)
    {
        if (Count == 0) return false; float cost = Cost * Count; if (charge < cost) { Hint.Say("Not enough magic. Cut enemies to charge it."); return false; } charge -= cost; float power = (.8f + .35f * (Count - 1)) * (how switch { 3 => 1.4f, 1 => 1.2f, _ => 1 }); Spell.Send(Mix, Shape, how, PotAt, way, power, false, heavy); known.Add(Mix * 100 + Shape * 10 + how); Effects.Now?.Break(Mix, PotAt, way.normalized * 1.1f, 26, 2.4f, .22f); Effects.Now?.Launched(Mix, PotAt, way, power); Pushing = .28f; Posing = 0; flare = 1; Say("launch", PotAt, power); Clear(); return true;
    }


    public bool Smear() { if (Count == 0) return false; if (coatMix != Mix) System.Array.Clear(coat, 0, 16); smear = coatMix = Mix; smearLeft = 30; flare = 1; Say("smear", PotAt); Hint.Say(Elements.All[Mix].name + " on the blade", 2.2f, Style.Element, Mix); Clear(); return true; }
    public bool Pull() { int e = sword.Data?.element ?? -1; if (!sword.Held || e <= 0 || Count > 0) return false; Mix = 0; for (int b = 1; b <= 8; b *= 2) if ((e & b) != 0) Add(b, sword.Body.position + sword.Body.rotation * Vector3.up * .4f); Say("pull", PotAt); return true; }
    public bool Pull(Hand h) { if (h != player.Off || !sword.Held || !h.tracked) return false; Vector3 a = sword.Body.position + sword.Body.rotation * sword.hilt, b = sword.Body.position + sword.Body.rotation * sword.tip; return PlayerBody.Closest(a, b, h.palm, h.palm + Vector3.up * .01f, out _) < .2f && Pull(); }
    public bool Lock(SwordData d, Item crystal)
    {
        int k = System.Array.IndexOf(Stuff.CrystalNames, crystal.kind), mix = Smeared != 0 ? Smeared : Mix; if (k < 0) return false; if (mix == 0) { Hint.Say("Put an element on the sword or in the air first."); return false; } coatMix = mix; for (int i = 0; i < 16; i++) coat[i] = 1; d.element = mix; d.crystal = k; smearLeft = 0; if (Count > 0) Clear(); Effects.Now?.Break(mix, crystal.transform.position, Vector3.up * .5f, 50, 1.8f, .2f); Hint.Say(Elements.All[mix].name + " is locked in for good", 4, Style.Element, mix); Say("lock", crystal.transform.position); return true;
    }
    public int OnBlade => Smeared != 0 ? Smeared : Mathf.Max(0, sword.Data?.element ?? 0); float Strong => Smeared != 0 ? .5f : .45f * Stuff.Crystals[Mathf.Clamp(sword.Data?.crystal ?? 0, 0, 2)];
    float carried; void Carried(Enemy e, Vector3 at) { if (OnBlade == 0 || Time.time < carried + .25f) return; carried = Time.time; if (e) Spell.Work(OnBlade, e, Strong, sword.transform.forward); Effects.Now?.Break(OnBlade, at, sword.Drawn.Item2 * Vector3.up * .5f, 16, 1.8f, .16f); }


    void Update()
    {
        float dt = Time.deltaTime; if (dt <= 0) return; var h = player.Off; Posing -= dt; Pushing -= dt; flare = Mathf.MoveTowards(flare, 0, dt * 3); spreading = Spread(h, dt); charge = Mathf.Min(1, charge + dt * .012f); smearLeft -= dt; swell = Mathf.Lerp(swell, 0, 1 - Mathf.Exp(-dt * 6)); if (Count > 0 && (left -= dt) < 0) { Hint.Say("The spell faded."); Cancel(); }
        var f = Vector3.ProjectOnPlane(player.Aiming, Vector3.up).normalized; var side = Vector3.Cross(Vector3.up, f) * (player.lefty ? 1 : -1); var home = player.Head + f * .58f + side * (h.tracked ? .26f : .20f) + Vector3.down * (h.tracked ? .30f : .16f);
        carries = Count > 0 && !spreading && h.tracked && !h.held && h.Curl4 < .5f && Vector3.Dot(h.Facing, Vector3.up) > .5f && (PotAt - h.palm).magnitude < .45f; if (carries) home = h.palm + Vector3.up * .13f;
        if (Count > 0) { if (Random.value < dt * (18 + 60 * swell)) Effects.Now?.Gather(Mix, PotAt, .24f + .16f * swell); if (!spreading) pot.transform.position = Vector3.Lerp(PotAt, home + Vector3.up * Mathf.Sin(Time.time * 2) * .012f, 1 - Mathf.Exp(-dt * (carries ? 20 : 7))); float s = (spreading ? 1 - .55f * Covered : 1) * (.11f + .018f * Count) * (1 + swell * .5f) * (Shape == 0 ? .8f : Shape == 2 ? 1.2f : 1); pot.transform.localScale = Shape switch { 0 => new Vector3(.6f, .6f, 1.9f), 3 => new Vector3(1.9f, 1.1f, .35f), _ => Vector3.one } * s; pot.transform.rotation = Quaternion.LookRotation(f); Spell.Paint(potLook, Mix, Mathf.Clamp01(1 - left / 1.5f) * .7f, Shape == 2 ? .95f : Shape == 0 ? .25f : .5f); if (Random.value < dt * 16) Effects.Now?.Wisp(Mix, PotAt + Random.insideUnitSphere * s * .5f, Random.insideUnitSphere * .3f + Vector3.up * .2f, s * .55f); }
        if (h.tracked && !spreading) Signs(h, dt); else if (Posing > 0) Show(h, posed, Mathf.Clamp01((.55f - Posing) / .25f)); Coating(dt); Shine();
        if (OnBlade > 0 && sword.Held && Random.value < dt * 22) Effects.Now?.Wisp(OnBlade, sword.transform.TransformPoint(Vector3.Lerp(sword.hilt, sword.tip, Random.value)), Vector3.up * .3f + Random.insideUnitSphere * .2f, .06f);
    }
    static readonly int Lit = Shader.PropertyToID("_Magic");

    static readonly int[] Coats = { Shader.PropertyToID("_CoatA"), Shader.PropertyToID("_CoatB"), Shader.PropertyToID("_CoatC"), Shader.PropertyToID("_CoatD") }; static readonly int CoatY = Shader.PropertyToID("_CoatY"), CastAt = Shader.PropertyToID("_MfCast"), CastColor = Shader.PropertyToID("_MfCastC");
    bool Spread(Hand h, float dt)
    {
        if (Count == 0 || !sword.Held || h.held || !(h.tracked || player.Coats)) return false; var q = sword.Body.rotation; Vector3 a = sword.Body.position + q * sword.hilt, b = sword.Body.position + q * sword.tip, axis = (b - a).normalized; float len = (b - a).magnitude;
        if (Mathf.Abs(axis.y) > Tuning.CoatLevel || Mathf.Abs(Vector3.Dot(axis, Vector3.Cross(Vector3.up, Vector3.ProjectOnPlane(player.Aiming, Vector3.up).normalized))) < Tuning.CoatSide || sword.Tip > Tuning.CoatSpeed || PlayerBody.Closest(a, b, h.palm, h.palm + Vector3.up * .001f, out var on) > Tuning.CoatNear) return false;
        if (coatMix != Mix) { System.Array.Clear(coat, 0, 16); coatMix = Mix; } float k = Vector3.Dot(on - a, axis) / len; left = Mathf.Max(left, 3); for (int i = 0; i < 16; i++) coat[i] = Mathf.MoveTowards(coat[i], 1, dt * 26 * Mathf.Clamp01(1.7f - Mathf.Abs((i + .5f) / 16 - k) * len / Tuning.CoatWide));
        pot.transform.position = Vector3.Lerp(PotAt, on + (h.palm - on) * .4f, 1 - Mathf.Exp(-dt * 24)); if (Random.value < dt * 70) Effects.Now?.Wisp(Mix, on + Random.insideUnitSphere * .04f, axis * Random.Range(-.5f, .5f) + Vector3.up * .25f, .09f); if (Covered < Tuning.CoatEnough) return true; Smear(); Effects.Now?.Break(coatMix, on, Vector3.up * .3f, 30, 1.4f, .18f); Effects.Now?.Glyph(coatMix, on, Vector3.up, 1, .2f); return false;
    }
    void Coating(float dt)
    {
        if (OnBlade > 0) { if (coatMix != OnBlade) { coatMix = OnBlade; System.Array.Clear(coat, 0, 16); } for (int i = 0; i < 16; i++) coat[i] = Mathf.MoveTowards(coat[i], 1, dt * 3.5f * (i == 0 ? 1 : .15f + coat[i - 1])); } else if (!spreading) for (int i = 0; i < 16; i++) coat[i] = Mathf.MoveTowards(coat[i], 0, dt * .22f);
        float most = 0; foreach (float c in coat) most = Mathf.Max(most, c); bool on = most > .02f && coatMix > 0; if (on && !film) { film = new Material(Game.Now.coatMat); if (Effects.Noise) film.SetTexture("_Noise", Effects.Noise); } if (on != filmed || on && sword.Shape != filmOn) { filmed = on; filmOn = sword.Shape; sword.Coat(on ? film : null); } var row = Elements.All[coatMix]; if (on) { film.SetColor("_Core", row.core); film.SetColor("_Edge", row.edge); film.SetVector("_Kind", row.kind); Paint(film, Smeared != 0 ? Mathf.Clamp01(smearLeft / 3) : 1); } if (!sword.BladeLook) return; var look = sword.BladeLook; var e = row.core; look.SetColor(Lit, new(e.r, e.g, e.b, OnBlade > 0 ? Smeared != 0 ? Mathf.Clamp01(smearLeft / 3) : 1 : most > .02f ? 1 : 0)); Paint(look, 1);
        void Paint(Material m, float k) { for (int i = 0; i < 4; i++) m.SetVector(Coats[i], new Vector4(coat[i * 4], coat[i * 4 + 1], coat[i * 4 + 2], coat[i * 4 + 3]) * k); m.SetVector(CoatY, new(sword.hilt.y, 1 / Mathf.Max(sword.tip.y - sword.hilt.y, .05f))); }
    }
    Material film; bool filmed; GameObject filmOn;
    void Shine()
    {
        int mine = Count > 0 ? Mix : Formed != 0 ? Formed : OnBlade; float strong = Count > 0 ? .7f + .12f * Count + swell * .5f : Formed != 0 ? .55f : OnBlade > 0 ? .16f : 0; Set(0, mine, Count > 0 ? PotAt : Formed != 0 ? above.transform.position : sword.Held ? sword.transform.TransformPoint(Vector3.Lerp(sword.hilt, sword.tip, .6f)) : player.Head, (strong + flare * .8f) * (.92f + .08f * Mathf.Sin(Time.time * 23)), 9);
        Spell near = null; float best = 0; foreach (var s in Spell.Flying) if (s) { float w = s.Glow / (1 + (s.transform.position - player.Head).sqrMagnitude * .02f); if (w > best) { best = w; near = s; } } if (near) { lamp = near.mix; lampAt = near.transform.position; lampOn = Mathf.Clamp(near.Glow * 3.2f, .4f, 1.6f); } else lampOn = Mathf.MoveTowards(lampOn, 0, Time.deltaTime * 4); Set(1, lamp, lampAt, lampOn, 1.1f); Shader.SetGlobalVectorArray(CastAt, casts); Shader.SetGlobalVectorArray(CastColor, colors);
        void Set(int i, int mix, Vector3 at, float much, float fall) { var c = Color.Lerp(Elements.All[mix].core, Elements.All[mix].edge, .55f); casts[i] = new(at.x, at.y, at.z, much * Tuning.CastLight); colors[i] = new(c.r, c.g, c.b, fall); }
    }
    int lamp; Vector3 lampAt; float lampOn; void OnDisable() { Shader.SetGlobalVectorArray(CastAt, new Vector4[2]); Shader.SetGlobalVectorArray(CastColor, new Vector4[2]); }
    void Show(Hand h, int element, float k)
    {
        if (element == 0 || Effects.Now is not { } fx) return; var n = (player.Head - h.palm).normalized; fx.Glyph(element, h.palm - n * .05f + h.Fingers * .05f, n, k, .15f); for (int f = 0; f < 5; f++) if (element == Elements.Water || h.curl[f] < .35f || element == Elements.Stone && f == 2) { if (tips[f] is { used: false }) tips[f] = null; tips[f] ??= fx.Tail(element, .38f); fx.Follow(tips[f], h.points[5 + f * 5], .007f, 1.4f); }
    }
    Vector3 Aim(Hand h)
    {
        var look = player.Aiming; var way = (look * (1 - Tuning.CastSwipe - Tuning.CastPalm) + h.Swipe.normalized * Tuning.CastSwipe + h.Facing * Tuning.CastPalm).normalized; if (Vector3.Angle(way, look) > 70) way = look; float best = Tuning.CastAssist; var to = way; foreach (var e in Game.Now.rounds.Alive) if (e && e.Alive) Try(e.Chest); if (Game.Now.Boss) Try(Game.Now.Boss.Heart); return Vector3.Slerp(way, to, .75f);
        void Try(Vector3 at) { float off = Vector3.Angle(way, at - PotAt); if (off < best) { best = off; to = (at - PotAt).normalized; } }
    }

    void Signs(Hand h, float dt)
    {
        var toEye = (player.Head - h.palm).normalized; bool facing = Vector3.Dot(h.Facing, toEye) > .5f, bench = player.forge && (player.forge.top.position - h.palm).sqrMagnitude < 1; float potFar = Count > 0 ? (PotAt - h.palm).magnitude : 9;
        if (!h.held && !bench && potFar > .22f && facing && Formed == 0) { int s = Elements.Sign(h.curl); if (s != signing) { signing = s; sign = 0; } if (s != 0) Show(h, s, Mathf.Clamp01(sign / .3f)); if (s != 0 && h.speed.magnitude < .7f && (sign += dt) > .3f) Form(s); } else if (Formed == 0) { sign = 0; signing = 0; }
        if (Formed != 0)
        {
            Show(h, Formed, 1); if (Random.value < dt * 26) Effects.Now?.Gather(Formed, above.transform.position, .2f);
            above.transform.position = Vector3.Lerp(above.transform.position, h.palm + Vector3.up * .15f, 1 - Mathf.Exp(-dt * 18)); bool open = h.Curl4 < .3f; if (!open) { up0 = h.palm; since = 0; } else { since += dt; if (h.palm.y < up0.y) up0 = h.palm; }
            if (open && h.palm.y - up0.y > .10f && since < 1.2f) { int e = Formed; Formed = 0; above.SetActive(false); Add(e, above.transform.position); } off = facing || open ? 0 : off + dt; if (off > .5f) Cancel1();
        }
        else if (carries) { wasNear = false; var swipe = h.Swipe; if (Vector3.Dot(swipe, player.Aiming) > 1.9f && h.speed.magnitude > 1.1f) Launch(4, Aim(h)); }
        else if (Count > 0 && potFar < .24f && !h.held) Mold(h, dt); else wasNear = false;
    }
    public void Form(int e) { Formed = e; sign = off = 0; above.SetActive(true); above.transform.position = player.Off.palm + Vector3.up * .1f; above.transform.localScale = Vector3.one * .09f; Spell.Paint(aboveLook, e, 0, .5f); up0 = player.Off.palm; since = 0; Say("sign", above.transform.position, e); }
    void Cancel1() { Formed = 0; above.SetActive(false); Effects.Now?.Burst(above.transform.position, new(.8f, .8f, .9f), 10, .6f, .004f, 0); }

    void Mold(Hand h, float dt)
    {
        if (!wasNear) { wasNear = true; near0 = h.palm; nearSince = 0; bandFor = 0; } nearSince += dt; left = Mathf.Max(left, 3); var d = h.palm - near0; if (nearSince > .45f) { near0 = h.palm; nearSince = 0; }
        var f = Vector3.ProjectOnPlane(player.Aiming, Vector3.up).normalized; float down = -d.y, fwd = Vector3.Dot(d, f), across = Mathf.Abs(Vector3.Dot(d, Vector3.Cross(Vector3.up, f))), best = Mathf.Max(down, Mathf.Max(fwd, across)); int clear = (down > best * .66f ? 1 : 0) + (fwd > best * .66f ? 1 : 0) + (across > best * .66f ? 1 : 0);
        if (best > .10f && clear == 1 && h.speed.magnitude > .4f) { if (fwd == best && h.speed.magnitude > 1.1f) { Launch(4, Aim(h)); return; } if (h.Curl4 < .35f) { if (down == best) { Cancel(); return; } if (across == best && across > .15f) { Squeeze(3); near0 = h.palm; return; } } }
        if (Shape == 3 && h.Curl4 < .34f || h.speed.magnitude > .35f) { bandFor = 0; return; } int b = Elements.Squeeze(h.Curl4); if (b != band) { band = b; bandFor = 0; } if ((bandFor += dt) > .3f) Squeeze(b);
    }

    void FixedUpdate()
    {
        if (!sword.Held) { touching = 0; return; } var q = sword.Body.rotation; Vector3 h1 = sword.Body.position + q * sword.hilt, t1 = sword.Body.position + q * sword.tip; float dt = Time.fixedDeltaTime;
        if (Count > 0 && hilt0 != Vector3.zero) { float d = 9, k = 0; for (int i = 0; i <= 4; i++) { Vector3 a = Vector3.Lerp(hilt0, h1, i / 4f), b = Vector3.Lerp(tip0, t1, i / 4f); float n = PlayerBody.Closest(a, b, PotAt, PotAt + Vector3.up * .001f, out var on); if (n < d) { d = n; k = Mathf.Clamp01((on - a).magnitude / Mathf.Max((b - a).magnitude, .01f)); } } var v = (Vector3.Lerp(h1, t1, k) - Vector3.Lerp(hilt0, tip0, k)) / dt; if (d < .15f) Meet(v, q, sword.Sharp(k), dt); else touching = 0; } hilt0 = h1; tip0 = t1;
    }
    void Meet(Vector3 v, Quaternion q, bool sharp, float dt)
    {
        if (v.magnitude < 2.6f || !sword.live) return; touching = 0; var blade = q * Vector3.up; float along = Vector3.Dot(v.normalized, blade), off = Vector3.Angle(Vector3.ProjectOnPlane(v, blade), q * Vector3.right); off = Mathf.Min(off, 180 - off); var aim = player.Aiming;
        if (along > .75f) Launch(2, blade, 1.2f); else if (!sharp || off > 60) Launch(3, Vector3.Slerp(aim, v.normalized, .25f), Mathf.Clamp(.8f + .4f * sword.Heft, .9f, 1.7f)); else if (-v.y > new Vector2(v.x, v.z).magnitude) Launch(1, aim); else Launch(0, aim);
    }
}
