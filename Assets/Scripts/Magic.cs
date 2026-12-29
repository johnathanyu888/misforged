using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class Magic : MonoBehaviour
{
    public enum Step { None, Circle }
    class Mote { public int mix, count; public GameObject ball; public MeshRenderer look; public Living life; public Vector3 seat, at, was, go; public float age, bloom; }
    class Drawn { public int mix; public GameObject ball; public Vector3 from; public float age; public Sheet ribbon; }
    public int Mix { get; private set; } public int Count { get; private set; } public int Formed { get; private set; } public Step Stage { get; private set; } float mana = 1; public float charge { get => main ? main.mana : mana; set { if (main) main.mana = value; else mana = value; } } public int Smeared => smearLeft > 0 ? smear : 0; readonly HashSet<int> found = new(); public HashSet<int> known => main ? main.found : found; public Vector3 PotAt => pot.transform.position; public bool Full => Count > 0; public int Air => air.Count; public bool Busy => Full || Formed != 0 || air.Count > 0; public bool Waving => links.Count > 0;
    public event System.Action<string, Vector3, float> Did; public event System.Action<int> Found; public int Told { get; private set; } public void Say(string what, Vector3 at, float much = 1, int mix = 0) { Told = mix; if (main) main.Say(what, at, much, mix); else Did?.Invoke(what, at, much); }
    Player player; Sword sword; GameObject pot; MeshRenderer potLook; float left, sign, smearLeft, swell, since, quiet, slow, front; int signing, smear; readonly List<Mote> air = new(); const float Cost = .15f; float born, fall; Vector3 hub; bool home = true; Transform cam; Sheet aura, scarf, slash; Living potLife; public Vector3 Sway; Vector3 potWas, potGo; float waits; public bool Ready => Full && home; public IEnumerable<Vector3> Shown { get { foreach (var a in air) yield return a.at; } }
    readonly float[] coat = new float[16]; int coatMix; bool spreading; Effects.Ribbon[] tips = new Effects.Ribbon[5]; readonly Vector4[] casts = new Vector4[4], colors = new Vector4[4]; float flare;
    public float Covered { get { int n = 0; foreach (float c in coat) if (c > .5f) n++; return n / 16f; } }

    public static Magic Make(Player player, Rounds rounds) { var a = One(player); a.sword.Cutting += a.Carried; a.sword.Struck += (hit, _, _) => { float k = a.sword.Data == null ? 1 : Stuff.Woods[a.sword.Data.wood].magic; if (!a.sword.Dull && hit is Hit.Cut or Hit.Gash or Hit.Stab) a.charge = Mathf.Min(1, a.charge + (hit == Hit.Cut ? .14f : .07f) * k); }; rounds.Cast += a.Foe; var b = a.other = One(player); b.main = a; b.transform.SetParent(a.transform); b.name = "Magic, sword hand"; a.duo = Duo.Make(a, player); return a; }
    static Magic One(Player player)
    {
        var m = new GameObject("Magic").AddComponent<Magic>(); m.player = player; m.sword = player.sword; m.pot = Spell.Ball("Pot", 1, .1f); m.potLook = m.pot.GetComponent<MeshRenderer>(); m.pot.transform.SetParent(m.transform); m.potLife = m.pot.GetComponent<Living>(); m.pot.SetActive(false); m.cam = Camera.main.transform; m.aura = new Sheet("Aura", m.transform); m.scarf = new Sheet("Scarf", m.transform); m.slash = new Sheet("Slash", m.transform); m.grace = new Grace(m.transform) { Room = m.Gap }; return m;
    }

    void Foe(Enemy e, int side) { int[] mixes = { 1, 2, 4, 8, 3, 6 }; int mix = e.Brew > 0 ? e.Brew : mixes[Random.Range(0, Game.Now.rounds.round > 5 ? 6 : 4)]; var to = player.Head + Vector3.down * .25f; var s = Spell.Send(mix, e.CastHand + e.transform.forward * .2f, to - e.CastHand, 1, true, .55f); s.side = side; s.Stolen += Steal; Say("cast", e.CastHand, 1, mix); }
    public void Steal(Spell s) { Words.Pop(Elements.All[s.mix].name + " taken", s.transform.position, Style.Element, s.mix); Put(s.mix, Bits(s.mix), s.transform.position); Hint.Say(By.tracked ? "Open your hand to take it." : $"Press {Binds.Name(Act.Combine)} to take it.", 3); Say("steal", s.transform.position, 1, s.mix); }


    public void Add(int element, Vector3 from)
    {
        if (Count == 0) { pot.transform.position = from; Mix = 0; } int was = Mix; Mix |= element; Count = Mathf.Min(Count + 1, 8); left = 14; home = true; swell = 1; pot.SetActive(true); Effects.Now?.Break(element, from, Vector3.up * .4f, 16, .9f, .12f); if (was != Mix) Learn(Mix, Count);
    }
    Vector3 Clear(Vector3 p)
    {
        var arm = Rest; if (sword.Held) { Vector3 a = sword.Body.position + sword.Body.rotation * sword.hilt, b = sword.Body.position + sword.Body.rotation * sword.tip; PlayerBody.Closest(a, b, p, p + Vector3.up * .001f, out var on); p = Off(p, on, .17f); } return Off(p, arm.palm, .20f);
        Vector3 Off(Vector3 q, Vector3 from, float room) { var way = Vector3.ProjectOnPlane(q - from, cam.forward); float d = (q - from).magnitude; if (d >= room) return q; var out_ = (way.normalized - cam.right * (By.left ? .8f : -.8f)).normalized; return q + out_ * (room - d); }
    }
    static Vector3 Spot(Hand h) => h.palm + Vector3.up * .27f; public float nearest = 9, ringAt;
    static Vector3 Along(Hand h, int i) => h.palm + h.turn * Vector3.forward * Mathf.Lerp(-.08f, .18f * (1 - .45f * h.Curl4), i / 5f);
    [System.NonSerialized] public Magic other, main; public Hand By => main ? player.Arm : player.Off; Hand Rest => main ? player.Off : player.Arm; 
    float Gap(Vector3 at) { float least = 9; for (int i = 0; i < 6; i++) least = Mathf.Min(least, Mathf.Min((Along(By, i) - at).magnitude, (Along(Rest, i) - at).magnitude)); return least - .060f; }
    void Sigil(int mix, Vector3 at, Vector3 n, float k, float wide)
    {
        float least = 9; for (int i = 0; i < 12; i++) { var to = Along(i < 6 ? By : Rest, i % 6) - at; float off = Vector3.Dot(to, n), past = Mathf.Max(0, (to - n * off).magnitude - wide); least = Mathf.Min(least, Mathf.Sqrt(off * off + past * past)); }
        k *= Smooth((least - .060f) / .025f); if (k < .02f) return; nearest = Mathf.Min(nearest, least); ringAt = Time.time; Effects.Now?.Glyph(mix, at, n, k, wide);
    }
    float boom; public void Strike(int mix, Vector3 at, float much, Vector3 flat = default) { grace.Hit(mix, at, much, flat); boom = Mathf.Max(boom, much); }
    void Learn(int mix, int count) { if (known.Add(mix) && count > 1) { Hint.Say("New: " + Elements.All[mix].name + "!", 3, Style.Element, mix); (main ?? this).Found?.Invoke(mix); } }
    static int Bits(int mix) => (mix & 1) + (mix >> 1 & 1) + (mix >> 2 & 1) + (mix >> 3 & 1);
    void Put(int mix, int count, Vector3 from)
    {
        if (air.Count >= 6) return; if (air.Count == 0) Row(0); var b = Spell.Ball("In the air", mix, .001f); b.transform.SetParent(transform); b.transform.position = from; var m = new Mote { mix = mix, count = count, ball = b, look = b.GetComponent<MeshRenderer>(), life = b.GetComponent<Living>(), seat = Seat(from), at = from, was = from };
        m.seat.x = Mathf.Clamp(m.seat.x, -.36f, .36f); for (int i = 0; i < 6; i++) { Mote near = null; foreach (var o in air) if (Mathf.Abs(o.seat.x - m.seat.x) < Apart - .001f) near = o; if (near == null) break; float d = m.seat.x >= near.seat.x ? 1 : -1; if (Mathf.Abs(near.seat.x + d * Apart) > .40f) d = -d; m.seat.x = near.seat.x + d * Apart; }
        air.Add(m); puts++; left = 14; waits = 0; Strike(mix, from, .55f); Say("ignite", from, air.Count, mix);
    }
    void Swap(int to) { if (coatMix == to) return; float most = 0; foreach (float c in coat) most = Mathf.Max(most, c); if (coatMix > 0 && most > .1f) { aura.Free(); aura = new Sheet("Aura", transform); older = Elements.All[coatMix].core; older.a = most; } coatMix = to; System.Array.Clear(coat, 0, 16); } Color older; static readonly int Older = Shader.PropertyToID("_Older");
    public void Cancel() { script.Clear(); act = Acts.None; bool any = Busy; int lost = Count > 0 ? Mix : air.Count > 0 ? air[^1].mix : Formed; var where = Count > 0 ? PotAt : air.Count > 0 ? air[^1].at : Spot(By); if (Formed != 0) { Dissolve(Formed, Spot(By)); Unform(); } loosing = false; foreach (var m in air) { Dissolve(m.mix, m.at); Leaving.Go(m.mix, m.at, m.ball.transform.localScale.x); Destroy(m.ball); } air.Clear(); foreach (var d in drawn) End(d); drawn.Clear(); carry = null; rite = dwell = 0; grace.Shut(); Unlink(); if (Count > 0) { Dissolve(Mix, PotAt); Leaving.Go(Mix, PotAt, pot.transform.localScale.x); Clear(); } if (any) Say("cancel", where, 1, lost); if (duo) duo.Stop(); }
    void Dissolve(int mix, Vector3 at) { Strike(mix, at, .6f); Effects.Now?.Break(mix, at, Vector3.up * .35f, 40, 1.5f, .14f); for (int i = 0; i < 16; i++) Effects.Now?.Wisp(mix, at + Random.insideUnitSphere * .05f, Random.onUnitSphere * .7f + Vector3.up * .5f, .12f); }
    bool loosing; float loose; Vector3 hurled;
    bool Hurl(Vector3 way) { int n = 0; foreach (var m in air) n += m.count; if (!Endless && charge < Cost * n) { Sounds.Now?.Play("empty", By.palm); Hint.Say("Out of mana. Cut enemies to win it back."); return false; } charge -= Cost * n; hurled = way; loosing = true; loose = 0; By.Jolt(-way * 1.4f); return true; }
    void Volley(float dt)
    {
        if (!loosing || (loose -= dt) > 0) return; Mote m = null; foreach (var o in air) if (m == null || o.seat.x < m.seat.x) m = o; if (m == null) { loosing = false; return; }
        loose = .07f; float power = .8f + .35f * (m.count - 1); var way = Assist(hurled, m.at); Spell.Send(m.mix, m.at, way, power, false, 1.25f); known.Add(m.mix * 100 + 1); Effects.Now?.Launched(m.mix, m.at, way, power); Leaving.Go(m.mix, m.at, m.ball.transform.localScale.x, way * 4, .20f); Destroy(m.ball); air.Remove(m); Say("launch", m.at, power, m.mix);
    }
    void Clear() { home = true; Count = 0; Mix = 0; pot.SetActive(false); Unlink(); }
    void Unform() { Formed = 0; Stage = Step.None; }

    bool Pay() { float cost = Cost * Count; if (!Endless && charge < cost) { Sounds.Now?.Play("empty", By.palm); Hint.Say("Out of mana. Cut enemies to win it back."); return false; } charge -= cost; return true; }
    public bool Endless => !Game.Now || !Game.Now.rounds.Fighting; public bool Low => charge < Cost;
    float Power => .8f + .35f * (Count - 1);
    public bool Launch(Vector3 way, float quick = 1)
    {
        if (Count == 0 || !Pay()) return false; float power = Power; Spell.Send(Mix, PotAt, way, power, false, quick); known.Add(Mix * 100 + 1); Effects.Now?.Launched(Mix, PotAt, way, power); By.Jolt(-way.normalized * 1.4f); flare = 1; Say("launch", PotAt, power, Mix); Leaving.Go(Mix, PotAt, pot.transform.localScale.x, way.normalized * 4, .20f); Clear(); return true;
    }
    public bool Surge(Vector3 way)
    {
        if (Count == 0 || links.Count < 2) return false; if (!Pay()) { Unlink(); return false; } Wave.Send(Mix, links, way, Power); Shock.Make(Mix, new(player.Head.x, 0, player.Head.z), Power, false, null, false); known.Add(Mix * 100 + 3); flare = 1; Say("wave", PotAt, Power, Mix); Leaving.Go(Mix, PotAt, pot.transform.localScale.x, way.normalized * 4, .20f); Clear(); return true;
    }

    public bool Smear() { if (Count == 0) return false; Swap(Mix); smear = Mix; smearLeft = 30; flare = 1; known.Add(Mix * 100 + 2); Say("smear", PotAt, 1, Mix); Hint.Say(Elements.All[Mix].name + " on the blade", 2.2f, Style.Element, Mix); Leaving.Go(Mix, PotAt, pot.transform.localScale.x, default, .30f); Clear(); return true; }
    public bool Pull() { int e = sword.Data?.element ?? -1; if (!sword.Held || e <= 0 || Count > 0) return false; Mix = 0; for (int b = 1; b <= 8; b *= 2) if ((e & b) != 0) Add(b, sword.Body.position + sword.Body.rotation * Vector3.up * .4f); Say("pull", PotAt, 1, Mix); return true; }
    public bool Pull(Hand h) { if (h != player.Off || !sword.Held || !h.tracked) return false; Vector3 a = sword.Body.position + sword.Body.rotation * sword.hilt, b = sword.Body.position + sword.Body.rotation * sword.tip; return PlayerBody.Closest(a, b, h.palm, h.palm + Vector3.up * .01f, out _) < .2f && Pull(); }
    public bool Lock(SwordData d, Item crystal)
    {
        int k = System.Array.IndexOf(Stuff.CrystalNames, crystal.kind), mix = Smeared != 0 ? Smeared : Mix; if (k < 0) return false; if (mix == 0) { Hint.Say("Put an element on the sword or in the air first."); return false; } Swap(mix); for (int i = 0; i < 16; i++) coat[i] = 1; d.element = mix; d.crystal = k; smearLeft = 0; if (Count > 0) Clear(); Effects.Now?.Break(mix, crystal.transform.position, Vector3.up * .5f, 50, 1.8f, .2f); Hint.Say(Elements.All[mix].name + " is locked in for good", 4, Style.Element, mix); Say("lock", crystal.transform.position, 1, mix); return true;
    }
    public int OnBlade => Smeared != 0 ? Smeared : Mathf.Max(0, sword.Data?.element ?? 0); float Strong => Smeared != 0 ? .5f : .45f * Stuff.Crystals[Mathf.Clamp(sword.Data?.crystal ?? 0, 0, 2)];
    float carried; void Carried(Enemy e, Vector3 at) { if (OnBlade == 0 || Time.time < carried + .25f) return; carried = Time.time; if (e) { Spell.Work(OnBlade, e, Strong, sword.transform.forward); e.Afflict(OnBlade, Tuning.AilFor); } Effects.Now?.Break(OnBlade, at, sword.Drawn.Item2 * Vector3.up * .5f, 16, 1.8f, .16f); }


    void Update()
    {
        float dt = Time.deltaTime; if (dt <= 0) return; var h = By; if (main && player.Armed && Busy) Cancel(); Rested = Busy ? 0 : Rested + dt; flare = Mathf.MoveTowards(flare, 0, dt * 3); boom *= Mathf.Exp(-dt * 7); Volley(dt); if (links.Count == 0 && !main) spreading = (!Full || home) && Spread(h, dt); if (!main) charge = Endless ? 1 : Mathf.Min(1, charge + dt * .012f); smearLeft -= dt; swell = Mathf.Lerp(swell, 0, 1 - Mathf.Exp(-dt * 6)); Row(dt); if (Busy && rite <= 0 && carry == null && (left -= dt) < 0) { Hint.Say("The spell faded."); Cancel(); }
        Snaps(h, dt); bool twin = (main ?? this).duo is { On: true }; if (twin) Rested = 0; else if (!Closes(h, dt) && !spreading) Flow(h, dt); Follow(h, dt); Float(h, dt); Hold(h, dt); Bless(h, dt); potLife.held = home && !spreading; if (Busy || Stage != Step.None) Circle(h); if (main) return; Slash(dt); Coating(dt); Shine(); if (OnBlade > 0 && sword.Held && Random.value < dt * 22) Effects.Now?.Wisp(OnBlade, sword.transform.TransformPoint(Vector3.Lerp(sword.hilt, sword.tip, Random.value)), Vector3.up * .3f + Random.insideUnitSphere * .2f, .06f);
    }

    const float Apart = .128f, Rite = .50f, Reach = .30f, Lead = .15f; Vector3 rowAt, palmWas; float rowYaw, rite, dwell, carryFor, slowFor, cupped, broke; int puts, spent; float openFor, shutFor; bool pushes; public float Rested { get; private set; } = 9; Vector3 lastSeat; Vector3 spentAt; Mote carry; readonly List<Drawn> drawn = new(); public bool Rapt => rite > 0 || dwell > 0; public bool Swiping => carry != null; public System.Func<(Vector3 at, Vector3 fingers, Vector3 facing, float[] curl)> Puppet;
    Quaternion Facing => Quaternion.Euler(0, rowYaw, 0); Vector3 Seat(Vector3 p) => Quaternion.Inverse(Facing) * (p - rowAt); Vector3 Place(Vector3 seat) => rowAt + Facing * seat;
    void Row(float dt) { float yaw = cam.eulerAngles.y; if (air.Count == 0) { rowYaw = yaw; rowAt = cam.position; return; } rowYaw = yaw + Mathf.Clamp(Mathf.DeltaAngle(yaw, rowYaw), -22, 22); rowAt = Vector3.Lerp(rowAt, cam.position, 1 - Mathf.Exp(-dt * 12)); }
    Mote Next(Mote m) { Mote best = null; foreach (var o in air) if (o != m && o.seat.x * dir > m.seat.x * dir && (best == null || best.seat.x * dir > o.seat.x * dir)) best = o; return best; }

    bool Closes(Hand h, float dt)
    {
        bool closed = h.Curl4 > .62f && h.Least > .5f; openFor = closed ? openFor - dt : .6f; bool now = Busy && !loosing && closed && openFor > 0 && !h.Full && !h.call && !h.Hurting && (h.tracked || Puppet != null || act == Acts.Close); shutFor = now ? shutFor + dt : 0; if (shutFor < (h.tracked ? .16f : .10f)) return false; shutFor = openFor = 0; Cancel(); quiet = .4f; spent = 0; spentAt = h.palm; broke = 0; return true;
    }
    [System.NonSerialized] public Duo duo; public bool Only(int e) => !Full && air.Count < 2 && air.TrueForAll(a => a.mix == e); public void Hush() { if (Count > 0) { Leaving.Go(Mix, PotAt, pot.transform.localScale.x, default, .30f); Clear(); } foreach (var m in air) { Leaving.Go(m.mix, m.at, m.ball.transform.localScale.x, default, .30f); Destroy(m.ball); } air.Clear(); foreach (var d in drawn) End(d); drawn.Clear(); carry = null; rite = dwell = 0; grace.Shut(); if (Formed != 0) Unform(); sign = 0; signing = 0; quiet = .5f; Rested = 0; } public void Pause() => quiet = Mathf.Max(quiet, .12f); public bool Spend(int n) { if (!Endless && charge < Cost * n) { Sounds.Now?.Play("empty", By.palm); Hint.Say("Out of mana. Cut enemies to win it back."); return false; } charge -= Cost * n; return true; } public Vector3 Guide(Vector3 way, Vector3 from) => Assist(way, from);
    public bool Body(out int mix, out int count, out Vector3 at, out float wide) { mix = count = 0; at = default; wide = 0; if (rite > 0 || loosing || links.Count > 0 || carry != null || drawn.Count > 0) return false; if (Full) { if (!home) return false; mix = Mix; count = Count; at = PotAt; wide = pot.transform.localScale.x * .5f; return true; } if (air.Count != 1 || Formed != 0) return false; var m = air[0]; mix = m.mix; count = m.count; at = m.at; wide = m.ball.transform.localScale.x * .5f; if (By.tracked && By.Fingers_ == m.mix) kept = Time.time; return By.tracked && Time.time - kept < .5f; } float kept = -9;
    public Vector3 tug; public Vector3 Poised => By.palm + Vector3.Slerp(Vector3.up, By.Fingers, .85f) * .25f;
    void Follow(Hand h, float dt) { if (!h.tracked || h.Unseen || air.Count != 1 || Formed != 0 || Full || h.Fingers_ != air[0].mix || !(other ? other : main).Holds) return; var m = air[0]; m.seat = Vector3.Lerp(m.seat, Seat(Poised + tug), 1 - Mathf.Exp(-dt * 16)); spent = m.mix; spentAt = h.palm; broke = 0; left = Mathf.Max(left, 6); }
    bool Holds => air.Count == 1 && By.tracked && By.Fingers_ == air[0].mix; public void Give(int mix, int count, Vector3 at) { Put(mix, count, at); quiet = .3f; }
    float snapAt = -9; public bool Flicked => Time.time - snapAt < .18f; float snap, snapping, shown = -9; Vector3 fingersWas; float snapFrom = -9; public bool Snapped { get { bool on = Mathf.Abs(snap) > .38f && Time.time - shown < (snap < 0 ? .25f : .08f) && (By.speed - player.Drift).magnitude < 2.6f && !(By.Fingers_ == 0 && By.Curl4 < .36f) && (snap < 0 || By.Facing.y < .3f); if (!on) { snapFrom = -9; return false; } if (snapFrom < 0) snapFrom = Time.time; return Time.time - snapFrom > .04f; } }
    void Snaps(Hand h, float dt)
    {
        var f = h.Fingers; float raw = Vector3.Dot(f - fingersWas, player.Aiming) / dt; fingersWas = f; if (!h.tracked || h.Unseen || Mathf.Abs(raw) > 40) { snap = snapping = 0; return; }
        snapping = Mathf.Lerp(snapping, raw, 1 - Mathf.Exp(-dt * 35)); if (Mathf.Abs(snapping) > 2.4f && snap * snapping >= 0) snap += snapping * dt; else snap = Mathf.MoveTowards(snap, 0, dt * 3); if (h.Fingers_ != 0) shown = Time.time; if (Snapped) snapAt = Time.time;
    }
    bool level; float aimed, thrust, low;
    Vector3 Aims(Hand h) { float down = Mathf.InverseLerp(.1f, .75f, -h.Facing.y); return Vector3.Slerp((player.Aiming * .7f + h.Facing * .3f).normalized, (h.Facing * .65f + player.Aiming * .35f).normalized, down); }
    public Vector3 aimAt; public bool Aimed => aimed > .15f && Busy && level;
    void Sight(Hand h, float dt)
    {
        var way = Assist(Aims(h), h.palm); var from = Full ? PotAt : h.palm + h.Facing * .15f; var core = Elements.All[Full ? Mix : air[^1].mix].core; float strong = Mathf.Clamp01((aimed - .15f) * 4) * (1 + thrust * 8);
        float far = Physics.Raycast(from, way, out var wall, 9, 1 << Sword.Stops, QueryTriggerInteraction.Ignore) ? wall.distance - .05f : way.y < -.02f ? Mathf.Min(9, (from.y - .05f) / -way.y) : 9; foreach (var e in Game.Now.rounds.Alive) if (e && e.Alive) { var to = e.Chest - from; float t = Vector3.Dot(to, way); if (t > .5f && t < far && (to - way * t).magnitude < .6f) far = t - .35f; }
        if (far > 1) { float k = Mathf.Clamp01((aimed - .15f) * 4); aimAt = from + way * far; Effects.Now?.Glyph(Full ? Mix : air[^1].mix, aimAt, -way, k * .8f, (.08f + .06f * far) * (1 - Mathf.Min(.4f, thrust * 3))); }
        for (int i = 0; i < 2; i++) if (Random.value < dt * 70) Effects.Now?.Spark(from + way * Random.Range(.2f, Mathf.Max(.3f, far * .8f)), way * 1.6f, core * (1.8f * strong), .4f, .012f);
    }
    void Flow(Hand h, float dt)
    {
        var toEye = (player.Head - h.palm).normalized; bool bench = h.tracked && player.forge && player.forge.Over(h.palm), live = h.tracked || Puppet != null, able = !h.Full && !(main && player.Armed) && !h.call && !h.Hurting && !bench && (live || act != Acts.None || Busy); float curl = h.Curl4, lift = Vector3.Dot(h.Facing, Vector3.up); bool open = curl < .34f, eye = h.tracked ? Vector3.Dot(h.Fingers, Vector3.up) > .15f && Mathf.Max(Mathf.Abs(Vector3.Dot(h.Facing, toEye)), Mathf.Abs(Vector3.Dot(h.Facing, player.Aiming))) > .35f && Vector3.Dot(-toEye, player.Aiming) > .28f : Vector3.Dot(h.Facing, toEye) > .55f && lift < .75f; var drift = h.speed - player.Drift; quiet -= dt; since += dt;
        var before = palmWas; var palm = palmWas = Seat(h.palm); if (rite > 0 || loosing || Full && !home) return; if (!able) { sign = cupped = 0; signing = 0; carry = null; return; }
        float ahead = Vector3.Dot(drift, player.Aiming); bool real = h.tracked; if (real && !h.Unseen) { bool out_ = carry == null && curl < .5f && (Vector3.Dot(h.Facing, player.Aiming) > (aimed > 0 ? .35f : .5f) || h.Facing.y < (aimed > 0 ? -.3f : -.4f)); aimed = out_ ? aimed + dt : Mathf.MoveTowards(Mathf.Min(aimed, .16f), 0, dt * 2); float quick = drift.magnitude; ahead = quick > .01f && aimed > 0 && Vector3.Dot(drift, h.Facing) > .55f * quick && Vector3.Dot(drift, toEye) < .35f * quick && (Vector3.Dot(drift, player.Aiming) > .5f * quick || drift.y < -.6f * quick) ? quick : 0; low = quick > .01f ? Mathf.Clamp01(-drift.y / quick) : 0; thrust = ahead > .4f ? thrust + ahead * dt : Mathf.MoveTowards(thrust, 0, dt * .8f); level = Vector3.Dot(h.Facing, player.Aiming) > .3f || low > .7f && thrust > .05f; if (Aimed && (Full || air.Count > 0 && Formed == 0)) Sight(h, dt); } pushes = real ? carry == null && curl < .6f && thrust > .12f + .05f * low && aimed > .04f && ahead > .9f + .7f * low : (live || act == Acts.Throw) && carry == null && curl < .5f && Vector3.Dot(h.Facing, player.Aiming) > .5f && ahead > Tuning.PushFast && ahead > 1.2f * (drift - player.Aiming * ahead).magnitude; if (pushes && Formed == 0 && !Full && air.Count > 0 && drawn.Count == 0) { quiet = .5f; thrust = 0; Hurl(Toward(h)); return; }
        if (real && Snapped && !Full && carry == null && drawn.Count == 0 && (air.Count > 0 || Formed != 0 && since > .12f)) { if (Formed != 0) { int now = Formed; Unform(); Put(now, 1, Spot(h)); } spent = air[^1].mix; spentAt = h.palm; broke = snap = thrust = 0; quiet = .4f; sign = 0; Hurl(player.Aiming); return; }
        if (Stage == Step.Circle) { if (since < .26f) return; int e = Formed; Unform(); Put(e, 1, Spot(h)); spent = e; spentAt = h.palm; broke = 0; return; }
        if (!Full && air.Count > 0 && (live || carry != null || act == Acts.Swipe && acted > ready) && Swipe(before, palm, curl, dt)) return;
        if (Full && links.Count == 0 && (pushes || !real && Vector3.Dot(h.Swipe, player.Aiming) > 1.9f && h.speed.magnitude > 1.1f && curl < .6f)) { Launch(Aim(h), Mathf.Clamp(h.Swipe.magnitude / 4, .85f, 1.5f)); quiet = .5f; thrust = 0; return; } if (Full && Chain(h, dt, open)) return;
        if (!Full && air.Count > 0) { cupped = (live || act == Acts.Open) && open && lift > .6f && h.speed.magnitude < .5f ? cupped + dt : 0; if (cupped > .14f && air.Count == 1) { Take(air[0]); return; } if (cupped > .9f) { cupped = 0; Hint.Say("Open your hand beside the row, then sweep across them all.", 3, Style.Element, air[^1].mix); } if (live && (waits += dt) > 4.5f) { waits = -8; Hint.Say(air.Count == 1 ? "Open your hand to take it, or make another sign beside it." : "Add another sign beside them. To merge, open your hand beside the row and sweep across them all.", 3.5f, Style.Element, air[^1].mix); } }
        int s = eye ? h.Fingers_ : 0; if (real && !Full && air.Count == 1 && s == 0 && curl < .42f && air[0].age > .5f) { Take(air[0]); return; }
        if (spent != 0) { broke = s != spent ? broke + dt : 0; if (broke > .12f || (h.palm - spentAt).magnitude > Apart * .85f) spent = 0; } if (!eye || quiet > 0) { sign = 0; signing = 0; return; }
        if (s != signing) { signing = s; sign = 0; } if (s == 0 || s == spent || drift.magnitude > .55f || (sign += dt) < (real && (Vector3.Dot(-toEye, player.Aiming) < .6f || Vector3.Dot(h.Fingers, Vector3.up) < .5f) ? .42f : Full ? .34f : real ? .26f : .2f)) return; if (Full) { var at = PotAt; int mix = Mix, count = Count; Clear(); Put(mix, count, at); if (real) { var m = air[^1]; var spot = Seat(Spot(h)); m.seat.x = By.left ? Mathf.Max(-.36f, Mathf.Min(m.seat.x, spot.x - Apart)) : Mathf.Min(.36f, Mathf.Max(m.seat.x, spot.x + Apart)); m.seat.y = Mathf.Clamp(spot.y, -.16f, .13f); } } Form(s);
    }
    public void Form(int e) { Formed = e; Stage = Step.Circle; since = sign = 0; left = 14; Ring(e, Spot(By), .8f); Say("sign", By.palm, e); }
    float dir = 1, rested, fromAt = -9, begunAt, bends; int side, from;
    bool Swipe(Vector3 was, Vector3 now, float curl, float dt)
    {
        float vx = (now.x - was.x) / dt; if (Mathf.Abs(now.x - was.x) > .3f) return carry != null; bool real = By.tracked;
        if (carry == null && real)
        {
            float a = 9, b = -9; foreach (var m in air) { a = Mathf.Min(a, m.seat.x); b = Mathf.Max(b, m.seat.x); } float most = Mathf.Max(Mathf.Max(By.curl[1], By.curl[2]), Mathf.Max(By.curl[3], By.curl[4])), palms = Vector3.Dot(By.Facing, Facing * Vector3.right); bool leads = Mathf.Abs(palms) > .4f, flat = leads ? curl < .52f && most < .74f : curl < .36f && !By.Tucked && most < .52f; bends = flat ? 0 : bends + dt; if (bends > .2f || air.Count < 2) { from = side = 0; rested = 0; return false; }
            int at = leads ? now.x < a + .02f ? -1 : now.x > b - .02f ? 1 : 0 : now.x < a - .02f ? -1 : now.x > b + .02f ? 1 : 0; if (at != side || at == 0) { side = at; rested = 0; } if (at != 0 && (leads || (By.speed - player.Drift).magnitude < .4f && (rested += dt) > .12f)) { from = at; fromAt = Time.time; }
            if (from == 0 || Time.time > fromAt + .9f) return false; dir = -from; if (vx * dir < (leads ? .22f : .35f) || (now.x - (dir > 0 ? a : b)) * dir < 0) return false; Mote first = null; foreach (var m in air) if (first == null || m.seat.x * dir < first.seat.x * dir) first = m; if (Mathf.Abs(first.seat.y - .10f - now.y) > .55f) return false;
            carry = first; lastSeat = first.seat; carryFor = slowFor = 0; begunAt = now.x; from = 0; Say("push", first.at, first.count);
        }
        else if (carry == null)
        {
            dir = 1; if (vx < Tuning.SwipeFast || curl > .62f || air.Count < 2) return false; Mote hit = null; foreach (var m in air) if (m.seat.x > was.x + .02f && m.seat.x < now.x + Lead + .02f && Mathf.Abs(m.seat.y - .10f - now.y) < Reach && (hit == null || m.seat.x < hit.seat.x)) hit = m;
            if (hit == null || Next(hit) == null) return false; carry = hit; lastSeat = hit.seat; carryFor = slowFor = 0; Say("push", hit.at, hit.count);
        }
        float v = vx * dir, mine = carry.seat.x * dir; carryFor += dt; left = 14; waits = 0; slowFor = v < .2f ? slowFor + dt : 0; float goal = Mathf.Max(mine, real && (now.x - begunAt) * dir > .06f ? 9 : now.x * dir + (real ? .05f : Lead)); foreach (var m in air) if (m != carry && Next(m) == null) goal = Mathf.Min(goal, m.seat.x * dir); float to = Mathf.Lerp(mine, goal, 1 - Mathf.Exp(-dt * 34));
        for (Mote n; (n = Next(carry)) != null && n.seat.x * dir - to < .055f;) Join(carry, n); carry.seat.x = to * dir;
        if (Next(carry) != null && slowFor < .16f && v > -.3f) return true; carry.seat = lastSeat; if (air.Count == 1 && carry.count > 1) { rite = Rite; Say("hush", carry.at, carry.count); } carry = null; quiet = .3f; cupped = 0; dir = 1; return true;
    }
    void Join(Mote a, Mote b)
    {
        drawn.Add(new Drawn { mix = b.mix, ball = b.ball, from = b.at, ribbon = new Sheet("Drawn", transform) }); if (a.count == 1) drawn.Add(new Drawn { mix = a.mix, from = a.at - Facing * Vector3.right * .09f, ribbon = new Sheet("Drawn", transform) }); a.mix |= b.mix; a.count = Mathf.Min(a.count + b.count, 8); a.bloom = 1; Strike(a.mix, b.at, .35f + .10f * a.count); lastSeat = b.seat; a.seat.y = Mathf.Lerp(a.seat.y, b.seat.y, .5f); air.Remove(b); Say("join", a.at, a.count, a.mix);
    }
    void End(Drawn d) { if (d.ball) { if (d.age < .2f) Leaving.Go(d.mix, d.ball.transform.position, d.ball.transform.localScale.x); Destroy(d.ball); } d.ribbon.Free(); }
    void Take(Mote m) { Count = m.count; Mix = m.mix; home = false; born = Dwell; fall = 0; hub = m.at; pot.SetActive(true); pot.transform.position = potWas = hub; potGo = Vector3.zero; Destroy(m.ball); air.Remove(m); left = 14; cupped = 0; Learn(Mix, Count); Say("take", hub, Count); }

    Vector3 View(Vector3 p, float side, float up) { var q = Quaternion.Inverse(cam.rotation) * (p - cam.position); q.z = Mathf.Max(q.z, .34f); float x = q.z * Mathf.Tan(side * Mathf.Deg2Rad), y = q.z * Mathf.Tan(up * Mathf.Deg2Rad); q.x = Mathf.Clamp(q.x, -x, x); q.y = Mathf.Clamp(q.y, -y, y); return cam.position + cam.rotation * q; }
    static float Smooth(float k) => Mathf.SmoothStep(0, 1, k); static float Spring(float k) { k = Mathf.Clamp01(k) - 1; return 1 + 2.9f * k * k * k + 1.9f * k * k; }
    const float Lands = .46f, Dwell = .18f; Grace grace;
    float Descend(Vector3 from, Vector3 rest, Vector3 face, float t, float dt, out Vector3 at)
    {
        float k = Mathf.Clamp01(t / Lands), q = Mathf.Pow(k, .92f), e = q * q * q * (q * (6 * q - 15) + 10), air = Mathf.Sin(Mathf.PI * k), late = Mathf.Clamp01((t - Lands) / (Tuning.PalmTime - Lands)); at = Vector3.Lerp(from, rest, e) + Vector3.up * (.022f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(k * 2.2f)) * (1 - e)) + cam.right * (.020f * air * Mathf.Sin(k * 7.5f)) - face * (.012f * Mathf.Sin(Mathf.PI * late) * (1 - late));
        if (t - dt < Lands * .80f && t >= Lands * .80f) grace.Open(); return 1 + .05f * Mathf.Sin(t * 3.4f) * air;
    }
    void Bless(Hand h, float dt)
    {
        var last = air.Count > 0 ? air[^1] : null; bool pots = Count > 0; float shines = 0, crowns = 0; if (pots) { graceAt = PotAt; graceMix = Mix; shines = home ? 0 : 1; crowns = spreading || h.held ? 0 : home ? .8f : 1; } else if (Formed != 0) { graceAt = Spot(h); graceMix = Formed; shines = .8f; } else if (last != null) { var m = carry ?? last; graceAt = m.at; graceMix = m.mix; shines = carry != null || Rapt || m.age < .95f ? 1 : 0; }
        grace.Show(graceMix, graceAt, .056f, shines, crowns, cam, Vector3.Distance(h.palm, graceAt) < .6f ? h.palm : graceAt - Vector3.up * .12f, h.Facing, dt);
    }
    Vector3 graceAt; int graceMix = 1;
    static Vector3 Stream(ref Vector3 was, ref Vector3 go, Vector3 now, float dt) { var v = (now - was) / dt; was = now; go = v.magnitude > 9 ? go : Vector3.Lerp(go, v, 1 - Mathf.Exp(-dt * 11)); return Vector3.ClampMagnitude(Vector3.up - go * 1.7f, 4); }
    Vector3 Cupped(Hand h) => h.palm + h.Facing * Mathf.Lerp(.092f, .055f, Mathf.InverseLerp(.3f, .8f, h.Curl4)) + Vector3.up * (.009f * Mathf.Sin(Time.time * 2.4f));
    void Float(Hand h, float dt)
    {
        if (Stage == Step.Circle && Random.value < dt * 60) Effects.Now?.Gather(Formed, Spot(h), .13f); dwell = Mathf.Max(0, dwell - dt); if (carry != null) grace.Follow(h.palm + Vector3.up * .05f);
        float level = 0; foreach (var m in air) level += m.seat.y / air.Count; float solemn = rite > 0 ? 1 - rite / Rite : 0;
        foreach (var m in air)
        {
            m.age += dt; m.bloom = Mathf.MoveTowards(m.bloom, 0, dt * 3.2f); bool led = m == carry; float ease = 1 - Mathf.Exp(-dt * 2.2f); if (rite <= 0 && dwell <= 0) { m.seat.y = Mathf.Lerp(m.seat.y, Mathf.Clamp(level, -.16f, .13f) + (air.Count > 2 && !led ? .030f - m.seat.x * m.seat.x * .85f : 0), ease); m.seat.z = Mathf.Lerp(m.seat.z, Mathf.Sqrt(Mathf.Max(.09f, .30f - m.seat.x * m.seat.x)), ease); }
            var to = View(Place(m.seat) + Vector3.up * (.007f * Mathf.Sin(Time.time * 1.9f + m.seat.x * 9)), 36, 23); to = Clear(to); m.at = Vector3.Lerp(m.at, to, 1 - Mathf.Exp(-dt * (led ? 40 : 10))); float k = Mathf.Clamp01(m.age / .42f), grown = Spring(k), star = rite > 0 ? 1 - .80f * Smooth(solemn * 1.7f) : 1;
            m.ball.transform.position = m.at; m.ball.transform.localScale = Vector3.one * Mathf.Max(.001f, .100f * grown * star * (1 + .08f * (m.count - 1)) * (1 + .22f * m.bloom)); m.life.trails = led; Spell.Paint(m.look, m.mix, (1 - k) * .4f + (1 - star) * .35f, .5f, Stream(ref m.was, ref m.go, m.at, dt)); Shed(m.mix, m.at, .08f, dt * 6);
            var gaze = (m.at - cam.position).normalized; Sigil(m.mix, m.at + gaze * .06f, -gaze, Smooth(m.age / .25f) * (1 - Smooth(solemn * 1.5f)), (.064f + .012f * (m.count - 1)) * (1 + .45f * m.bloom)); grace.Star(m.mix, m.at, Mathf.Max(Smooth(m.age / .3f) * (1 - Smooth((m.age - .9f) / 1.2f)), m.bloom * .8f) * (1 - solemn), Smooth(m.age / 1.1f) * (rite > 0 ? 1 - Smooth(solemn * 3) : 1));
            var beside = Next(m); if (beside != null) grace.Link(m.at, beside.at, Smooth(Mathf.Min(m.age, beside.age) / 1.2f));
        }
        for (int i = drawn.Count - 1; i >= 0; i--)
        {
            var d = drawn[i]; var into = carry ?? (air.Count > 0 ? air[^1] : null); d.age += dt; float k = d.age / .34f; if (k >= 1 || into == null) { End(d); drawn.RemoveAt(i); continue; } var from = d.from; var to = into.at; var way = to - from; var up = Vector3.up * (i % 2 == 0 ? .055f : -.045f); Vector3 Path(float u) => from + way * u + up * Mathf.Sin(Mathf.PI * u) + cam.forward * (.03f * Mathf.Sin(u * 6.3f)); float head = Smooth(k * 1.9f), tail = Smooth(k * 1.6f - .6f);
            d.ribbon.Clear(); if (head > tail + .02f) Strand(d.ribbon, Path, tail, head, .034f); d.ribbon.Draw(d.mix, new(3.2f, 1, 0, d.mix == 12 ? 1 : -1), true); if (!d.ball) continue; d.ball.transform.position = Path(tail); d.ball.transform.localScale = Vector3.one * Mathf.Max(.001f, .100f * (1 - Smooth(k * 1.5f)));
        }
        if (carry != null) grace.Unite(carry.at, Mathf.Min(.44f, carryFor * 1.8f), .075f); if (rite <= 0 || air.Count == 0) return; var one = air[0]; grace.Unite(one.at, Mathf.Lerp(.44f, 1, solemn), .075f); if ((rite -= dt) > 0) return; rite = 0; one.age = 0; dwell = Dwell; quiet = .4f; left = 14; grace.Reveal(one.at); Strike(one.mix, one.at, 1.5f); By.Jolt(-cam.forward * 1.2f); Effects.Now?.Break(one.mix, one.at, Vector3.zero, 40, 2.6f, .16f); Effects.Now?.Stomp(one.at, .6f); Learn(one.mix, one.count); Say("mixed", one.at, one.count, one.mix);
    }
    void Strand(Sheet s, System.Func<float, Vector3> path, float tail, float head, float wide)
    {
        const int Long = 20; for (int side = -1; side <= 1; side += 2)
        {
            int from = s.Count; float far = 0; var last = path(tail); for (int k = 0; k < Long; k++) { float u = k / (Long - 1f), q = Mathf.Lerp(tail, head, u); var p = path(q); far += (p - last).magnitude; last = p; var over = Vector3.Cross(path(Mathf.Min(q + .02f, 1)) - path(Mathf.Max(q - .02f, 0)), cam.position - p).normalized; for (int j = 0; j < 4; j++) { float v = j / 3f; s.Add(p + over * (side * wide * v * (.15f + .85f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(.08f + .84f * u)))), new(far * 13, v, 1.6f, 2.2f), new(.45f * u * u, Smooth(u * 3) * Smooth((1 - u) * 5 + .3f), .70f + .2f * u, 1)); } } s.Weave(from, Long, 4);
        }
    }
    void Ring(int mix, Vector3 at, float much) => Effects.Now?.Halo(mix, at, (cam.position - at).normalized, much);
    void Shed(int mix, Vector3 at, float size, float chance) { for (chance += Random.value; chance > 1; chance--) Effects.Now?.Wisp(mix, at + Random.insideUnitSphere * size * .5f, Random.insideUnitSphere * .22f + Vector3.up * .25f, size); }
    void Hold(Hand h, float dt)
    {
        if (Count == 0) return; var f = Vector3.ProjectOnPlane(player.Aiming, Vector3.up).normalized; bool mine = !h.Full && !h.call; var to = mine ? Cupped(h) : player.Head + f * .58f + Vector3.Cross(Vector3.up, f) * (By.left ? -.26f : .26f) + Vector3.down * .20f; float pop = 1;
        if (!home)
        {
            born += dt; float wake = Mathf.Clamp01(born / .95f); pop = 1 - Mathf.Pow(1 - wake, 3); { fall += dt / Tuning.PalmTime; pop = Descend(hub, to, mine ? h.Facing : Vector3.up, fall * Tuning.PalmTime, dt, out var at); pot.transform.position = at; Shed(Mix, PotAt, .07f, dt * 8); if (fall >= 1) { home = true; swell = 1; Strike(Mix, PotAt, .45f + .08f * Count, h.Facing); h.Jolt(Vector3.down * 1.1f); Effects.Now?.Break(Mix, PotAt, Vector3.up * .5f, 22, 1.5f, .10f); Say("palm", PotAt, Mix, Mix); } }
        }
        else if (!spreading) pot.transform.position = Vector3.Lerp(PotAt, to, 1 - Mathf.Exp(-dt * (mine ? 24 : 7)));
        float s = (spreading ? 1 - .55f * Covered : 1) * (.108f + .010f * Count) * (1 + swell * .22f) * pop * (mine && home ? Mathf.Lerp(1, .62f, Mathf.InverseLerp(.3f, .8f, h.Curl4)) : 1) * (Waving ? .72f : 1); pot.transform.localScale = Vector3.one * s; Spell.Paint(potLook, Mix, Mathf.Clamp01(1 - left / 1.5f) * .7f, .5f, Stream(ref potWas, ref potGo, PotAt, dt)); Shed(Mix, PotAt, s, dt * 14); if (Random.value < dt * (10 + 40 * swell)) Effects.Now?.Gather(Mix, PotAt, .2f + .10f * swell);
    }
    void Circle(Hand h)
    {
        if (h.held ) return; int e = Formed != 0 ? Formed : Full && home ? Mix : 0; if (Full && !home && fall < .4f) Sigil(Mix, hub + cam.forward * .05f, -cam.forward, 1 - Smooth(fall / .4f), .10f * (1 + .6f * Smooth(fall / .4f))); if (e == 0) return; float k = Formed != 0 ? Mathf.Clamp01(since / .18f) : 1, pop = Formed != 0 ? .35f + .65f * k + .35f * Mathf.Sin(k * Mathf.PI) : 1 + .06f * swell; if (Formed != 0) { var at = Spot(h); Sigil(e, at, (cam.position - at).normalized, k, .068f * pop); } else Sigil(e, PotAt + h.Facing * Mathf.Max(.035f, .125f - Vector3.Dot(PotAt - h.palm, h.Facing)), h.Facing, 1, .105f * pop);
    }

    readonly List<Vector3> links = new(); const float Span = .62f, Least = .26f;
    bool Chain(Hand h, float dt, bool open)
    {
        bool ahead = Vector3.Dot(h.Facing, player.Aiming) > .50f && open; if (links.Count == 0) { front = ahead && h.speed.magnitude < (h.tracked ? .35f : 1.6f) ? front + dt : 0; if (front < (h.tracked ? .5f : .14f)) return false; front = slow = 0; links.Add(PotAt); Ring(Mix, PotAt, .7f); return true; }
        left = Mathf.Max(left, 3); var side = Vector3.Cross(Vector3.up, Vector3.ProjectOnPlane(player.Aiming, Vector3.up).normalized); if ((PotAt - links[^1]).magnitude > .024f && links.Count < 60) { links.Add(PotAt); Effects.Now?.Wisp(Mix, PotAt, Vector3.up * .3f, .10f); if (links.Count % 3 == 0) Say("link", PotAt, links.Count / 3f); }
        float a = 9e9f, b = -9e9f; foreach (var p in links) { float x = Vector3.Dot(p, side); a = Mathf.Min(a, x); b = Mathf.Max(b, x); } slow = h.speed.magnitude < .12f ? slow + dt : 0; bool shoves = Vector3.Dot(h.speed, player.Aiming) > 1.1f; Scarf(); if (pushes && (h.tracked || b - a < Least)) { Unlink(); Launch(Aim(h)); quiet = .5f; return true; }
        if (b - a >= Span || b - a >= Least && (slow > .22f || shoves || !ahead)) { Surge(h.tracked ? player.Aiming : player.Point); quiet = .5f; return true; } if (!ahead && (front += dt) > .35f || slow > 2.5f) { Unlink(); return false; } if (ahead) front = 0; return true;
    }
    void Scarf()
    {
        scarf.Clear(); int n = links.Count; if (n > 1) for (int s = -1; s <= 1; s += 2)
        {
            int from = scarf.Count; float far = 0; for (int i = 0; i < n; i++)
            {
                var p = i == n - 1 ? PotAt : links[i]; if (i > 0) far += (p - links[i - 1]).magnitude; float k = i / (n - 1f), ends = Smooth(k * 5) * Smooth((1 - k) * 4 + .35f), tall = (s > 0 ? .17f : .09f) * (.55f + .45f * ends); p += cam.up * (.010f * Mathf.Sin(Time.time * 5 + i * .5f)); for (int j = 0; j < 4; j++) { float v = j / 3f; scarf.Add(p + cam.up * (s * tall * v) + cam.forward * (.03f * v * v), new(far * 11, v, 2.2f, 2.2f), new(Mathf.Pow(k, 6) * .9f, ends, .78f, 1)); }
            } scarf.Weave(from, n, 4);
        } scarf.Draw(Mix, new(.5f, 1.3f, 0, 0));
    }
    void Unlink() { links.Clear(); scarf.Clear(); scarf.Draw(1, default); }

    float ready = .3f; enum Acts { None, Sign, Swipe, Open, Throw, Wave, Close } Acts act; int slot, had; float swipeA, swipeB; float acted; int asked; readonly Queue<int> script = new(); System.Action then; public bool Acting => act != Acts.None || script.Count > 0 || Puppet != null;
    public void Ask(int element) { if (script.Count < 4) script.Enqueue(element); }
    public void Combine(System.Action next = null) { if (Ready) { next?.Invoke(); return; } if (!Busy && !Acting) { Hint.Say("Make an element first."); return; } then = next; script.Enqueue(-1); }
    public void Fold() { script.Clear(); then = null; if (Busy && Puppet == null && !By.tracked && !By.held) Do(Acts.Close); else Cancel(); }
    public void Throw() { if (Ready) Do(Acts.Throw); else if (!Busy && !Acting) Hint.Say("Make an element first."); else script.Enqueue(-2); } public void Sweep() => Combine(() => Do(Acts.Wave));
    void Do(Acts a) { act = a; acted = 0; }
    static readonly float[] Flat5 = { .05f, .05f, .05f, .05f, .05f }, Loose5 = { .2f, .18f, .2f, .2f, .22f };
    Vector3 midAt, nowAt; Quaternion midTurn, nowTurn; readonly float[] midCurl = new float[5], nowCurl = new float[5]; float moved = -9;
    public void Perform(float dt, out Vector3 at, out Vector3 fingers, out Vector3 facing, out float[] curl)
    {
        Plan(dt, out at, out fingers, out facing, out curl); if (Puppet != null) return; var h = By; if (Time.time > moved + dt * 2.5f) { midAt = nowAt = cam.InverseTransformPoint(h.palm); midTurn = nowTurn = Quaternion.Inverse(cam.rotation) * h.turn; for (int i = 0; i < 5; i++) midCurl[i] = nowCurl[i] = h.curl[i]; } moved = Time.time;
        float quick = act == Acts.Throw && acted > .38f ? 46 : act == Acts.Swipe && acted > ready ? 30 : 17, e = 1 - Mathf.Exp(-dt * quick), t = Time.time; var live = new Vector3(Mathf.PerlinNoise(t * 1.3f, 3) - .5f, Mathf.PerlinNoise(t * 1.1f, 7) - .5f, Mathf.PerlinNoise(t * .9f, 11) - .5f); midAt = Vector3.Lerp(midAt, at + live * .016f, e); nowAt = Vector3.Lerp(nowAt, midAt, e);
        midTurn = Quaternion.Slerp(midTurn, Quaternion.LookRotation(fingers, -facing) * Quaternion.Euler(live * 9), e); nowTurn = Quaternion.Slerp(nowTurn, midTurn, e); for (int i = 0; i < 5; i++) { float f = 1 - Mathf.Exp(-dt * (25 - 1.8f * i)); midCurl[i] = Mathf.Lerp(midCurl[i], curl[i], f); nowCurl[i] = Mathf.Lerp(nowCurl[i], midCurl[i], f); } at = nowAt; fingers = nowTurn * Vector3.forward; facing = nowTurn * Vector3.down; curl = nowCurl;
    }
    void Plan(float dt, out Vector3 at, out Vector3 fingers, out Vector3 facing, out float[] curl)
    {
        acted += dt; float s = player.lefty ? 1 : -1; at = new Vector3(.17f * s, -.165f, .50f) + Sway; fingers = new(-.30f * s, .05f, 1); facing = Vector3.up; curl = Loose5; if (Puppet != null) { (at, fingers, facing, curl) = Puppet(); return; }
        if (act == Acts.None && script.Count > 0 && !Rapt && carry == null) { if (script.Peek() >= 0) { if (Formed == 0) { asked = script.Dequeue(); slot = air.Count + (Full ? 1 : 0); had = puts + (Full ? 1 : 0); Do(Acts.Sign); } } else if (script.Peek() == -2) { if (Formed == 0 && !loosing && (!Full || home)) { script.Dequeue(); if (Busy) Do(Acts.Throw); } } else if (Ready) { script.Dequeue(); var n = then; then = null; n?.Invoke(); } else if (air.Count > 1) { swipeA = 9; swipeB = -9; foreach (var m in air) { swipeA = Mathf.Min(swipeA, m.seat.x - .12f); swipeB = Mathf.Max(swipeB, m.seat.x); } ready = Mathf.Clamp(Mathf.Abs(Seat(By.palm).x - swipeA) / 1.5f, .26f, .48f); Do(Acts.Swipe); } else if (air.Count == 1) Do(Acts.Open); else if (!Full) script.Dequeue(); }
        switch (act)
        {
            case Acts.Sign: at = new(Mathf.Clamp((s < 0 ? -.31f : -.10f) + Apart * slot, -.31f, .29f), -.15f, .46f); fingers = new(.10f * s, 1, 0); facing = Vector3.back; curl = Elements.Hands[asked]; if (acted < .16f) { at += new Vector3(-.04f, -.07f, -.03f); curl = Loose5; } if (puts > had && Formed == 0) { if (since > .36f) Do(Acts.None); } else if (acted > 2.5f) Do(Acts.None); break;
            case Acts.Swipe: { float turn = Smooth(acted / (ready * .8f)), last = Mathf.Clamp(Mathf.Abs(swipeB - swipeA) / 1.1f, .26f, .52f), k = Smooth((acted - ready) / last); at = Vector3.Lerp(at, new(Mathf.Lerp(swipeA, swipeB, k), -.05f + .03f * Mathf.Sin(k * Mathf.PI), .46f), turn); fingers = Vector3.Slerp(fingers, new(0, 1, .25f), turn); facing = Vector3.Slerp(facing, new(1, 0, .15f), turn); curl = Flat5; if (acted > ready + last + .16f) Do(Acts.None); break; }
            case Acts.Open: curl = Flat5; if (Ready || acted > 5 || air.Count == 0 && !Full) Do(Acts.None); break;
            case Acts.Close: curl = acted < .22f ? Flat5 : Elements.Fist; if (!Busy && acted > .55f) Do(Acts.None); else if (acted > .9f) Cancel(); break;
            case Acts.Throw: { float back = Mathf.SmoothStep(0, 1, acted / .36f), go = Mathf.Clamp01((acted - .40f) / .14f); at = Vector3.Lerp(Vector3.Lerp(at, new(.31f * s, .02f, .14f), back), new(.06f * s, -.06f, .70f), go * go); fingers = Vector3.Lerp(fingers, new(0, 1, -.15f + .3f * go), back); facing = Vector3.Slerp(facing, Vector3.forward, back); curl = Flat5; if (acted > .85f || !Busy && acted > .70f) Do(Acts.None); break; }
            case Acts.Wave: { float turn = Mathf.SmoothStep(0, 1, acted / .35f), k = Mathf.SmoothStep(0, 1, (acted - .60f) / 1.15f); at = Vector3.Lerp(at, new(Mathf.Lerp(.43f, -.21f, k) * s, -.10f + .07f * Mathf.Sin(k * Mathf.PI), .50f), turn); fingers = Vector3.Slerp(fingers, new(.12f * s, 1, .1f), turn); facing = Vector3.Slerp(facing, Vector3.forward, turn); curl = Flat5; if (acted > 2.2f || !Full && acted > .5f) Do(Acts.None); break; }
        }
    }
    static readonly int Lit = Shader.PropertyToID("_Magic");

    static readonly int[] Coats = { Shader.PropertyToID("_CoatA"), Shader.PropertyToID("_CoatB"), Shader.PropertyToID("_CoatC"), Shader.PropertyToID("_CoatD") }; static readonly int CoatY = Shader.PropertyToID("_CoatY"), CastAt = Shader.PropertyToID("_MfCast"), CastColor = Shader.PropertyToID("_MfCastC");
    bool Spread(Hand h, float dt)
    {
        if (Count == 0 || !sword.Held || h.held || !(h.tracked || player.Coats)) return false; var q = sword.Body.rotation; Vector3 a = sword.Body.position + q * sword.hilt, b = sword.Body.position + q * sword.tip, axis = (b - a).normalized; float len = (b - a).magnitude;
        if (Mathf.Abs(axis.y) > Tuning.CoatLevel || Mathf.Abs(Vector3.Dot(axis, Vector3.Cross(Vector3.up, Vector3.ProjectOnPlane(player.Aiming, Vector3.up).normalized))) < Tuning.CoatSide || sword.Tip > Tuning.CoatSpeed || PlayerBody.Closest(a, b, h.palm, h.palm + Vector3.up * .001f, out var on) > Tuning.CoatNear) return false;
        Swap(Mix); float k = Vector3.Dot(on - a, axis) / len; left = Mathf.Max(left, 3); for (int i = 0; i < 16; i++) coat[i] = Mathf.MoveTowards(coat[i], 1, dt * 26 * Mathf.Clamp01(1.7f - Mathf.Abs((i + .5f) / 16 - k) * len / Tuning.CoatWide));
        pot.transform.position = Vector3.Lerp(PotAt, on + (h.palm - on) * .4f, 1 - Mathf.Exp(-dt * 24)); if (Random.value < dt * 70) Effects.Now?.Wisp(Mix, on + Random.insideUnitSphere * .04f, axis * Random.Range(-.5f, .5f) + Vector3.up * .25f, .09f); if (Covered < Tuning.CoatEnough) return true; Smear(); Effects.Now?.Break(coatMix, on, Vector3.up * .3f, 30, 1.4f, .18f); Sigil(coatMix, on, Vector3.up, 1, .2f); return false;
    }
    void Coating(float dt)
    {
        if (OnBlade > 0 && !spreading) { Swap(OnBlade); for (int i = 0; i < 16; i++) coat[i] = Mathf.MoveTowards(coat[i], 1, dt * 3.5f * (i == 0 ? 1 : .15f + coat[i - 1])); } else if (!spreading) for (int i = 0; i < 16; i++) coat[i] = Mathf.MoveTowards(coat[i], 0, dt * .22f);
        float most = 0; foreach (float c in coat) most = Mathf.Max(most, c); float fading = Smeared != 0 ? Mathf.Clamp01(smearLeft / 3) : 1; Burn(most > .02f && coatMix > 0 && sword.Held, fading, dt); if (!sword.BladeLook) return; var look = sword.BladeLook; var e = Elements.All[coatMix].core; look.SetColor(Lit, new(e.r, e.g, e.b, OnBlade > 0 ? fading : most > .02f ? 1 : 0)); Paint(look, 1); older.a = Mathf.MoveTowards(older.a, 0, dt * 1.6f); look.SetColor(Older, older);
        void Paint(Material m, float k) { for (int i = 0; i < 4; i++) m.SetVector(Coats[i], new Vector4(coat[i * 4], coat[i * 4 + 1], coat[i * 4 + 2], coat[i * 4 + 3]) * k); m.SetVector(CoatY, new(sword.hilt.y, 1 / Mathf.Max(sword.tip.y - sword.hilt.y, .05f))); }
    }
    struct Cutline { public Vector3 a, b; public float at, hot; } readonly List<Cutline> cuts = new(); Vector3 cutAt; Quaternion cutTurn; bool cutting; int cutMix;
    void Slash(float dt)
    {
        int mix = OnBlade; bool on = mix > 0 && !sword.ghost && (sword.Held || sword.Flying), hard = Spell.Hard(mix); float now = Time.time, life = hard ? .30f : .38f; if (mix > 0) cutMix = mix; if (sword.ghost) cuts.Clear(); cuts.RemoveAll(c => now - c.at > life);
        if (on) { var (at, q) = sword.Drawn; if (cutting) { float speed = (at + q * sword.tip - cutAt - cutTurn * sword.tip).magnitude / dt, hot = Mathf.InverseLerp(2.0f, 6, speed); if (speed < 60) for (int i = 1; i <= 3; i++) { float k = i / 3f; var p = Vector3.Lerp(cutAt, at, k); var r = Quaternion.Slerp(cutTurn, q, k); cuts.Add(new() { a = p + r * Vector3.Lerp(sword.hilt, sword.tip, .22f), b = p + r * (sword.tip * 1.05f), at = now - dt * (1 - k), hot = hot }); } for (float c = dt * hot * 70 + Random.value; c > 1; c--) Effects.Now?.Wisp(mix, at + q * Vector3.Lerp(sword.hilt, sword.tip, Random.Range(.35f, 1)), (at + q * sword.tip - cutAt - cutTurn * sword.tip) / dt * Random.Range(.08f, .3f) + Random.insideUnitSphere * .4f, .16f); } (cutAt, cutTurn, cutting) = (at, q, true); } else cutting = false;
        slash.Clear(); int n = cuts.Count; if (n > 2) { const int Wide = 11; for (int i = 0; i < Wide; i++) { float k = i / (Wide - 1f), ends = Smooth(k * 3.2f) * Smooth((1 - k) * 9 + .25f); for (int j = 0; j < n; j++) { var c = cuts[n - 1 - j]; float v = Mathf.Clamp01((now - c.at) / life); var p = Vector3.Lerp(c.a, c.b, k); slash.Add(p + (hard ? Vector3.zero : Vector3.up * (.07f * v * v)), new(k * (c.b - c.a).magnitude * 9, v * .76f, 3.2f, 1.7f), new(.70f * (1 - v) * (1 - v) * (1 - v), c.hot * ends * (1 - v * v * v), .92f, Mathf.Clamp01(c.hot * 1.5f))); } } slash.Weave(0, Wide, n);
            foreach (float k in new[] { .52f, .90f }) for (int s = -1; s <= 1; s += 2)
            {
                int from = slash.Count; float far = 0; var last = Vector3.zero; for (int j = 0; j < n; j++) { var c = cuts[n - 1 - j]; var p = Vector3.Lerp(c.a, c.b, k); if (j > 0) far += (p - last).magnitude; last = p; var o = cuts[Mathf.Max(n - 3 - j, 0)]; var u = cuts[Mathf.Min(n + 1 - j, n - 1)]; var over = Vector3.Cross(Vector3.Lerp(u.a, u.b, k) - Vector3.Lerp(o.a, o.b, k), cam.position - p); over = over.sqrMagnitude > 1e-9f ? over.normalized : cam.up; float old = Mathf.Clamp01((now - c.at) / life), thick = (hard ? .045f : .085f) * Mathf.Sqrt(Mathf.Clamp01(old * 5 + .1f)) * (1 - .45f * old); for (int i = 0; i < 4; i++) { float v = i / 3f; slash.Add(p + over * (s * thick * v) + (hard ? Vector3.zero : Vector3.up * (.07f * old * old)), new(far * 9 + k * 7, Mathf.Lerp(v, 1, old * .35f), 1.8f, 1.9f), new(.45f * (1 - old) * (1 - old), c.hot * (1 - old * old) * Smooth(old * 9), .92f, 1)); } } slash.Weave(from, n, 4);
            }
        }
        slash.Draw(cutMix, new(.25f, 1.6f, 0, cutMix == 12 ? 1 : -1), true);
    }
    readonly Vector3[] spots = new Vector3[Cuts], lags = new Vector3[Cuts]; const int Cuts = 21; bool burnt;
    void Burn(bool on, float much, float dt)
    {
        aura.Clear(); if (!on) { burnt = false; aura.Draw(1, default); return; } var (at, q) = sword.Drawn; Vector3 a = at + q * sword.hilt, b = at + q * (sword.tip + Vector3.up * .035f), axis = (b - a).normalized; float len = (b - a).magnitude; bool hard = Spell.Hard(coatMix); float beat = 1 + .06f * Mathf.Sin(Time.time * 6) + flare * .5f;
        for (int i = 0; i < Cuts; i++) { var p = Vector3.Lerp(a, b, i / (Cuts - 1f)); var v = burnt ? (p - spots[i]) / dt : Vector3.zero; spots[i] = p; lags[i] = Vector3.Lerp(lags[i], Vector3.ClampMagnitude(Vector3.ProjectOnPlane(v, axis) * -.026f, hard ? .05f : .19f), 1 - Mathf.Exp(-dt * 22)); if (!burnt) lags[i] = Vector3.zero; } burnt = true;
        for (int s = -1; s <= 1; s += 2)
        {
            int from = aura.Count; for (int i = 0; i < Cuts; i++)
            {
                float k = i / (Cuts - 1f), c = Mathf.Clamp(k * 16 - .5f, 0, 14.99f), on1 = Mathf.Lerp(coat[(int)c], coat[(int)c + 1], c - (int)c) * much; var eye = (cam.position - spots[i]).normalized; var side = Vector3.Cross(axis, eye); side = side.sqrMagnitude > .003f ? side.normalized : cam.right; float shape = Smooth(k * 7) * (1 - .96f * Mathf.Pow(Mathf.Clamp01((k - .62f) / .38f), 1.6f)), wide = (sword.Wide + (hard ? .012f : .014f)) * shape * beat, front = on1 * (1 - on1) * 4;
                for (int j = 0; j < 5; j++) { float v = j / 4f; aura.Add(spots[i] + side * (s * wide * v) + lags[i] * (v * v) + axis * (hard ? 0 : (.05f + .05f * k) * v) + eye * .012f, new(k * len * 13 + (s > 0 ? 5 : 0), v, 2.2f, 2.8f), new(front * .8f + flare * .4f, Smooth(on1 * 1.6f) * (.30f + .70f * Mathf.Clamp01(v * 2.6f)), .60f, on1)); }
            } aura.Weave(from, Cuts, 5);
        } aura.Draw(coatMix, new(1.5f, 1.5f, 0, 0));
    }
    void Shine()
    {
        int mine = Count > 0 ? Mix : Formed != 0 || air.Count > 0 ? graceMix : OnBlade; float strong = Count > 0 ? .7f + .12f * Count + swell * .5f + grace.Light * .25f + boom * 1.2f : Formed != 0 || air.Count > 0 ? .45f + grace.Light * .3f + boom * 1.2f : (OnBlade > 0 ? .16f : 0) + boom * .8f; Set(0, mine, Count > 0 ? PotAt : Formed != 0 || air.Count > 0 ? graceAt : sword.Held ? sword.transform.TransformPoint(Vector3.Lerp(sword.hilt, sword.tip, .6f)) : player.Head, (strong + flare * .8f) * (.92f + .08f * Mathf.Sin(Time.time * 23)), 9);
        if (!Busy && other && other.Busy) Set(0, other.Count > 0 ? other.Mix : other.graceMix, other.Count > 0 ? other.PotAt : other.graceAt, .8f + other.boom, 9);
        Spell near = null; float best = 0; foreach (var s in Spell.Flying) if (s) { float w = s.Glow / (1 + (s.transform.position - player.Head).sqrMagnitude * .02f); if (w > best) { best = w; near = s; } } if (near) { lamp = near.mix; lampAt = near.transform.position; lampOn = Mathf.Clamp(near.Glow * 3.2f, .4f, 1.6f); } else if (Spell.Lamp.when >= Time.frameCount - 1 && Spell.Lamp.on > 0) { lamp = Spell.Lamp.mix; lampAt = Spell.Lamp.at; lampOn = Spell.Lamp.on; } else lampOn = Mathf.MoveTowards(lampOn, 0, Time.deltaTime * 4); Set(1, lamp, lampAt, lampOn, 1.1f); for (int i = 0; i < 2; i++) { float to = wants[i]; lits[i] = Mathf.MoveTowards(lits[i], to, Time.deltaTime * (to > lits[i] ? 16 : 5)); casts[i].w = lits[i]; } Glint.Fill(casts, colors, 2); Shader.SetGlobalVectorArray(CastAt, casts); Shader.SetGlobalVectorArray(CastColor, colors);
        void Set(int i, int mix, Vector3 at, float much, float fall) { var c = Color.Lerp(Elements.All[mix].core, Elements.All[mix].edge, .55f); wants[i] = much * Tuning.CastLight; if (much < .01f && lits[i] > .01f) return; casts[i] = new(at.x, at.y, at.z, 0); colors[i] = new(c.r, c.g, c.b, fall); }
    }
    readonly float[] wants = new float[2], lits = new float[2]; int lamp; Vector3 lampAt; float lampOn; void OnDestroy() { grace?.Free(); slash?.Free(); foreach (var d in drawn) d.ribbon.Free(); aura?.Free(); scarf?.Free(); } void OnDisable() { Glint.Clear(); Shader.SetGlobalVectorArray(CastAt, new Vector4[4]); Shader.SetGlobalVectorArray(CastColor, new Vector4[4]); }
    Vector3 Aim(Hand h) => Assist(Toward(h), PotAt); Vector3 Toward(Hand h) { if (h.tracked) return (Aims(h) * .75f + h.Swipe.normalized * .25f).normalized; var look = h.tracked || Puppet != null ? player.Aiming : player.Point; var way = (look * (1 - Tuning.CastSwipe - Tuning.CastPalm) + h.Swipe.normalized * Tuning.CastSwipe + h.Facing * Tuning.CastPalm).normalized; return Vector3.Angle(way, look) > 70 ? look : way; }
    Vector3 Assist(Vector3 way, Vector3 from)
    {
        float best = Tuning.CastAssist; var to = way; foreach (var e in Game.Now.rounds.Alive) if (e && e.Alive) Try(e.Chest); if (Game.Now.Boss) Try(Game.Now.Boss.Heart); return Vector3.Slerp(way, to, .75f);
        void Try(Vector3 at) { float off = Vector3.Angle(way, at - from); if (off < best) { best = off; to = (at - from).normalized; } }
    }
}
