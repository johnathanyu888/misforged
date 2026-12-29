using System.Collections.Generic;
using UnityEngine;

public class Tutor : MonoBehaviour
{
    class Step { public string headset, mouse, done; public System.Func<bool> ready; public float need = 1; public string show; public System.Func<Vector3> where; public System.Func<Item> what; public int round; public Goal goal; }
    Game game; Player player; Gauntlet left, right; Material ghost; GameObject dome; Material rift; readonly List<Step> steps = new(); int at = -1; Step extra; System.Func<Vector3> aheads; float got, showing, open = -1, cue; Vector3 began; Enemy foe; Item ore; Guide guide; string line = ""; SwordData before; Runner runner; string verdict = ""; float praise, other, think, hop; Guide.Cue shown;
    Step Now => extra ?? (at >= 0 ? steps[at] : null); public bool Teaching => at >= 0; public bool Running => Now != null; public int At => at; public string Showing => Now?.show ?? ""; public string Wants => Now?.done ?? ""; public Goal Aim => Now?.goal ?? Goal.None; public int Count => steps.Count; public string Line => line; public Enemy Foe => foe; public Item Prize => ore; public SwordData Before => before;
    static readonly Vector3 Room = new(7.3f, 1.2f, 1.9f), Stand = new(5.9f, 0, 1.7f); public static readonly Vector3 Flat_ = new(6.0f, .12f, 3.0f);

    public static Tutor Make(Game g)
    {
        var t = new GameObject("Tutor").AddComponent<Tutor>(); t.transform.SetParent(g.transform); t.game = g; t.player = g.player; t.guide = g.guide; t.Write(); g.forge.Did += (what, _, much) => t.Hear(what, 1); g.magic.Did += (what, _, _) => t.Hear("m-" + what, 1); g.rounds.Began += _ => t.Bell(); g.rounds.Won += n => t.After(n); g.rounds.Dropped += (what, at) => t.Fell(what); return t;
    }
    void Do(int round, string headset, string mouse, string done, string show, System.Func<Vector3> where, float need = 1, System.Func<bool> ready = null, Goal goal = Goal.None, System.Func<Item> what = null) => steps.Add(new Step { round = round, headset = headset, mouse = mouse, done = done, show = show, where = where, need = need, ready = ready, goal = goal, what = what });
    void Write()
    {
        var f = game.forge; Vector3 Bench(float x, float z) => f.top.TransformPoint(x, .05f, z); Vector3 Ahead() => player.Head + Flat * .5f + Vector3.down * .25f; Vector3 Him() => foe ? foe.Chest : Ahead(); float Far() => foe ? Vector3.ProjectOnPlane(foe.transform.position - player.Head, Vector3.up).magnitude : 0;
        aheads = Ahead; string K(Act a) => Binds.Name(a); string grab = K(Act.Grab);
        Do(0, "", "", "sword", "", Ahead, 1, null, Goal.Stone);
        Do(0, "The dark seals the smithy. Slash it open", "The dark seals the smithy. Hold the left button and drag to slash it open", "slice", "slash", Ahead);
        Do(0, "A goblin is coming. Look at it and jog on the spot to run there", "A goblin is coming. Run at it with W A S D", "", "jog", Him, 1, () => !foe || !foe.Alive || Far() < 2.6f || Vector3.ProjectOnPlane(player.transform.position - began, Vector3.up).magnitude > 3.5f);
        Do(0, "Swing fast to cut it down", "Hold the left button and drag across it to cut it down", "", "slash", Him, 1, () => !foe || !foe.Alive);
        Do(0, "The goblin dropped ore. Enemies carry the metal you forge with. Pick it up", $"The goblin dropped ore. Point at it and press {grab}", "", "grab", () => ore ? ore.transform.position : Ahead(), 1, () => !ore || ore.by != null, Goal.None, () => ore);
        Do(0, "", "", "sword", "", Ahead, 1, null, Goal.New);
        Do(1, "Put new wood on the table and carve it", "Bring new wood to the table, then use the hammer or knife on it", "carve", "strike", () => Bench(0, 0) + Vector3.up * .1f);
        Do(1, "Hold up one finger, like counting to one. One is fire", $"Step away from the table and press {K(Act.Fire)} to make fire", "m-sign", "sign", Ahead);
        Do(1, "Now open your hand. The fire comes to your palm and stays with it", $"Press {K(Act.Combine)} to turn your palm up. The fire comes down to it", "m-palm", "open", Ahead);
        Do(1, "Turn your palm away from you. A circle marks where it will land. Now shove your hand forward to throw it", $"Press {K(Act.Throw)} to throw it", "m-launch", "push", Ahead);
        Do(2, "One finger is fire, two is wind, three is water, four is stone. Make two or more side by side. To merge them, open your hand beside the row and sweep across them all, from either side. Or hold one in each hand and bring your palms together", $"Press {K(Act.Fire)}, then {K(Act.Wind)}, then {K(Act.Combine)}. What happens?", "m-mixed", "sweep", Ahead);
        Do(2, "With an element in your hand, hold your palm out, still, until it flashes. Then sweep sideways", $"Press {K(Act.Wave)} to sweep it into a wave", "m-wave", "sweep", Ahead);
        Do(2, "Draw your sword arm back, snap it forward and open your hand", $"Hold {K(Act.Hurl)} to draw back, let go to throw your sword", "throw", "push", Ahead);
        Do(3, "Make an element and wipe it along your sword", $"Make an element, then press {K(Act.Smear)}", "m-smear", "up", Ahead);
        Do(3, "Push a crystal into glowing metal to keep it for good", $"Bring a crystal to glowing metal with {grab}", "m-lock", "drop", () => Bench(0, 0));
    }
    Vector3 Flat { get { var f = Vector3.ProjectOnPlane(player.Aiming, Vector3.up).normalized; return f == Vector3.zero ? Vector3.forward : f; } }

    float held;
    public bool Fresh => Save.Now.step < steps.FindIndex(s => s.round == 1);
    public void Begin()
    {
        Save.Now.step = 0; extra = null; game.rounds.Jump(1); game.forge.Clean(); foreach (var i in Item.All.ToArray()) if (i.kind == "Stone") { i.gameObject.SetActive(false); Destroy(i.gameObject); } else if (i.tool && i.by == null && !i.on) i.Home();
        game.forge.Stock(); game.forge.Flint(Flat_); game.forge.Spare(); player.transform.position = Stand; Physics.SyncTransforms(); player.Unhand(); player.Bare = true; Dark(); before = null; Goto(0); if (!player.Vr || player.Desk) player.Travel(Stand, Flat_ + Vector3.up);
    }
    public void Skip() { if (Running) Hint.Clear(); at = -1; extra = null; Rest(); Lift(); Save.Now.step = 99; Save.Write(); if (!player.Armed) player.Wield(player.sword.Data); }
    public void Face() { if (at == 0) player.Travel(Stand, Flat_ + Vector3.up); }
    void After(int round) { if (Save.Now.step >= 99 || round > 3) return; int i = steps.FindIndex(s => s.round == round); if (i >= 0) Goto(i); }
    void Bell() { if (Running) { Hint.Clear(); at = -1; extra = null; Rest(); } }
    public bool Holding => at >= 0 && steps[at].round == 0;
    void Rest() { Hands(false); guide.Mark(null); line = ""; if (runner) Destroy(runner.gameObject); runner = null; }
    public void Help(Goal goal) { if (Holding || goal == Goal.None) return; before = player.sword.Data; extra = new Step { goal = goal, done = "sword", show = "", where = aheads, need = 1 }; got = 0; showing = 4; line = ""; Tell(); }
    public void Stop() { if (extra == null) return; extra = null; Rest(); Hint.Clear(); if (at >= 0) Goto(at); }
    Words title; float titled;
    void Title(string what) { if (title) Destroy(title.gameObject); title = Words.Make(transform, default, .085f, Style.Banner, 3); title.Said = what; titled = 3.6f; gaze = player.Aiming; Lead(1); }
    Vector3 gaze; public string Lesson => title ? title.Said : ""; void Lead(float k) { gaze = Vector3.Slerp(gaze, player.Aiming, k).normalized; var side = Vector3.Cross(Vector3.up, gaze).normalized; var way = Quaternion.AngleAxis(-13, side) * gaze; title.transform.SetPositionAndRotation(player.Head + way * 1.7f, Quaternion.LookRotation(way)); }
    static readonly string[] Titles = { "Lesson one\nYour first sword", "Lesson two\nYour first fight", "Lesson three\nForge real metal" };
    void Goto(int i) { if (steps[i].goal == Goal.Stone) Title(Titles[0]); else if (steps[i].done == "slice") Title(Titles[1]); else if (steps[i].goal == Goal.New) Title(Titles[2]); at = i; got = 0; showing = 4; line = ""; began = player.transform.position; Tell(); }
    void Tell()
    {
        var s = Now; if (s == null || verdict != "") return; think = .1f; var c = shown = Cue(); string text = player.Hands || c.mouse == null ? c.line : c.mouse; if (text == line && (Hint.Showing == text || Hint.Showing != "" && (other += Time.deltaTime) < 2.5f)) return; other = 0; bool fresh = text != line; line = text; Hint.Say(text, 9999); if (fresh) { showing = 4; if (cue > .5f) Sounds.Now?.Play("press", player.Head, .5f, 1.3f); cue = 0; }
    }
    Guide.Cue Cue() { var s = Now; return s.goal != Goal.None ? guide.Next(s.goal) : new() { line = s.show == "jog" && player.leans ? "A goblin is coming. Lean toward it to move, further to go faster. Stand straight to stop" : s.headset, mouse = s.mouse, show = s.show, at = s.where(), item = s.what?.Invoke() }; }
    public void Hear(string what, float much) { if (what == "sword" && Aim == Goal.New && player.sword.Data is { stone: true }) return; if (Now == null || Now.done != what || (got += much) < Now.need) return; Next(); }

    void Come() { foe = game.rounds.Send("Goblin", .92f, new Vector3[] { new(1, 0, 13), new(.5f, 0, 6.5f) }); foe.health = 1; foe.slowed = 0; game.rounds.gift = "Iron"; Sounds.Now?.Music("fight"); }
    void Hop() { hop = 1.3f; var side = Vector3.Cross(Vector3.up, Flat) * (player.Off.left ? -1 : 1); ore.Loosen(side * 1.5f - Flat * .5f + Vector3.up * 2.4f, Random.insideUnitSphere * 4); }
    public bool Hidden => ore && Physics.Linecast(player.Head, ore.Middle, out var hit) && hit.collider.GetComponentInParent<Enemy>();
    void Fell(string what)
    {
        if (!Holding || what != "Iron") return; Item best = null; foreach (var i in Item.All) if (i.kind == "Iron" && i.by == null) best = i; ore = best; if (!ore) return; ore.rich = 3; ore.transform.localScale *= 1.5f; Hop(); Sounds.Now?.Music("forge"); Sounds.Now?.Play("find", ore.transform.position); Words.Pop("Iron ore", ore.transform.position + Vector3.up * .4f, Style.Heat, 0, 2.2f); Effects.Now?.Burst(ore.transform.position, new(3, 1.8f, .6f), 40, 1.8f, .006f, .2f);
    }
    void Next()
    {
        Sounds.Now?.Play("step", player.Head, .8f); Effects.Now?.Burst(player.Head + Flat * .9f + Vector3.down * .3f, new(2.6f, 1.8f, .6f), 24, 1.2f, .004f, 0); if (extra != null) { extra = null; Rest(); verdict = Board.Verdict(before, player.sword.Data); if (at >= 0) Goto(at); return; }
        int was = steps[at].round, i = at + 1; if (steps[at].goal == Goal.New) verdict = Board.Verdict(before, player.sword.Data); if (steps[at].goal == Goal.Stone) before = player.sword.Data; Rest(); Save.Now.step = i; Save.Write(); if (i >= steps.Count) { Hint.Say("That's everything. The rest is yours to find.", 6); at = -1; Save.Now.step = 99; Save.Write(); return; }
        if (steps[i].round != was) { at = -1; if (was == 0) game.smithy.Arm(); else Hint.Say("Leave the smithy when you're ready.", 5); return; } if (steps[i].show == "jog") { Come(); if (!player.jogs && player.Hands) i++; } Goto(i);
    }

    void Update()
    {
        float dt = Time.deltaTime; if (dt <= 0) return; if (title) { if ((titled -= dt) < 0) title.Leave(); if (title.Done) { Destroy(title.gameObject); title = null; } else Lead(1 - Mathf.Exp(-dt * 4)); } if (open >= 0) { open += dt; rift.SetFloat("_Open", open); if (open > 2.6f) Lift(); } if (verdict != "") { if (praise == 0) Hint.Say(verdict, 5); praise += dt; if (praise < 4) return; verdict = ""; praise = 0; line = ""; } var s = Now; if (s == null) return; if (s.ready != null && s.ready()) { Next(); return; } cue += dt; if (ore && ore.by == null && s.show == "grab" && s.what?.Invoke() == ore && (hop -= dt) < 0) { hop = .5f; if (Hidden) Hop(); }
        held = s.done == "slice" && player.sword.Held ? held + Time.deltaTime : 0; if (held > 1.2f && dome && (!player.Desk || Pad.Left) && player.sword.Tip > 3.2f) { Slice(); Hear("slice", 1); return; }
        if (cue > .4f || Hint.Showing == "") Tell(); if ((think -= dt) < 0) { think = .1f; shown = Cue(); } var c = shown; guide.Mark(c); bool jog = c.show == "jog" && player.Hands && !player.leans; if (jog && !runner) runner = Runner.Make(game, transform); if (runner) { if (jog) runner.Stand(player.Head, Flat); else { Destroy(runner.gameObject); runner = null; } }
        showing -= dt; if (showing < -8) showing = 4; bool busy = player.Off.held && c.show is "grab" or "strike" && player.Arm.held, on = showing > 0 && got == 0 && c.show is not (null or "" or "jog") && !busy && player.Hands && (c.at - player.Head).magnitude < 3; Hands(on); if (on) Demo(c.show, c.at, (4 - showing) % 2 / 2, Mathf.Clamp01(Mathf.Min(showing, 4 - showing) * 3));
    }

    void Hands(bool on) { if (on && !right) { ghost = new Material(game.ghostMat); right = Gauntlet.Make(game.gauntlet, ghost, ghost, false); left = Gauntlet.Make(game.gauntlet, ghost, ghost, true); right.transform.SetParent(transform); left.transform.SetParent(transform); right.Bare(); left.Bare(); } if (right) { right.gameObject.SetActive(on); left.gameObject.SetActive(on); } }
    void Demo(string what, Vector3 where, float k, float seen)
    {
        ghost.SetFloat("_Seen", seen); var f = Flat; var r = Vector3.Cross(Vector3.up, f) * (player.lefty ? -1 : 1); var (free, arm) = player.lefty ? (right, left) : (left, right); bool lone = what is not ("jog" or "join" or "tip"); arm.gameObject.SetActive(!lone || what is "slash" or "strike"); free.gameObject.SetActive(!lone || what is not ("slash" or "strike")); float e = Mathf.SmoothStep(0, 1, k * 1.4f), wave = Mathf.Sin(k * Mathf.PI); var palmDown = Quaternion.LookRotation(f); var toMe = Quaternion.LookRotation(Vector3.up, -f); float[] C(float t, float i, float m, float o) => new[] { t, i, m, o, o };
        switch (what)
        {
            case "grab": free.Place(where + Vector3.up * (.22f * (1 - e)) - f * .06f, palmDown * Quaternion.Euler(35, 0, 0), C(e, e, e, e)); break;
            case "drop": free.Place(where + Vector3.up * .15f, palmDown * Quaternion.Euler(20, 0, 0), C(1 - e, 1 - e, 1 - e, 1 - e)); break;
            case "tip": case "join": { float gap = what == "join" ? .22f * (1 - e) + .06f : .2f; free.Place(where - r * gap, palmDown * Quaternion.Euler(0, 0, what == "tip" ? 80 * e : 90), C(1, 1, 1, 1)); arm.Place(where + r * gap, palmDown * Quaternion.Euler(0, 0, what == "tip" ? -80 * e : -90), C(1, 1, 1, 1)); break; }
            case "push": free.Place(where + f * (-.12f + .24f * e) + Vector3.up * .03f, palmDown * Quaternion.Euler(20, 0, 0), C(.1f, .1f, .1f, .1f)); break;
            case "carve": arm.gameObject.SetActive(true); free.gameObject.SetActive(false); arm.Place(where + r * (.16f - .32f * e) + Vector3.up * .05f, palmDown * Quaternion.Euler(10, 0, 0), C(1, 1, 1, 1)); break;
            case "dip": free.Place(where + Vector3.up * (.35f - .35f * wave), palmDown * Quaternion.Euler(70, 0, 0), C(1, 1, 1, 1)); break;
            case "strike": arm.Place(where - f * .22f + Vector3.up * (.05f + .28f * Mathf.Abs(Mathf.Cos(k * Mathf.PI * 2))), palmDown * Quaternion.Euler(20 - 50 * Mathf.Abs(Mathf.Cos(k * Mathf.PI * 2)), 0, 90 * (player.lefty ? -1 : 1)), C(1, 1, 1, 1)); break;
            case "slash": arm.Place(where + r * (.32f - .64f * e) + Vector3.up * (.2f - .3f * e), palmDown * Quaternion.Euler(-20, -40 * (e - .5f), 60), C(1, 1, 1, 1)); break;
            case "jog": { float b = Mathf.Abs(Mathf.Sin(k * Mathf.PI * 4)) * .07f, sw = Mathf.Sin(k * Mathf.PI * 4) * .10f; free.Place(where - r * .2f + Vector3.up * b + f * sw, palmDown * Quaternion.Euler(-30, 0, 80), C(1, 1, 1, 1)); arm.Place(where + r * .2f + Vector3.up * b - f * sw, palmDown * Quaternion.Euler(-30, 0, -80), C(1, 1, 1, 1)); break; }
            case "sign": free.Place(where - r * .12f, toMe, C(.8f, .02f, .95f, .95f)); break;
            case "open": free.Place(where - r * .12f, Quaternion.Slerp(toMe, palmDown * Quaternion.Euler(-10, 0, 180), e), C(.8f * (1 - e), .05f, .9f * (1 - e), .9f * (1 - e))); break;
            case "fist": free.Place(where - r * .12f, palmDown * Quaternion.Euler(-10, 0, 180), C(e, e, e, e)); break;
            case "sweep": free.Place(where + r * (-.28f + .56f * e), Quaternion.LookRotation(Vector3.up, -f), C(.05f, .05f, .05f, .05f)); break;
            case "up": free.Place(where - r * .12f + Vector3.up * (-.1f + .3f * e), palmDown * Quaternion.Euler(-10, 0, 180), C(.05f, .05f, .05f, .05f)); break;
        }
    }


    void Dark()
    {
        Lift(); dome = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(dome.GetComponent<Collider>()); dome.name = "The dark"; dome.transform.SetParent(transform); dome.transform.position = Room; dome.transform.localScale = Vector3.one * 8.6f; rift = new Material(game.riftMat); var r = dome.GetComponent<MeshRenderer>(); r.sharedMaterial = rift; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; open = -1; rift.SetFloat("_Open", -1);
        if (Save.Now.settings.room && player.Vr) See(true);
    }
    void See(bool on)
    {
        rift?.SetFloat("_See", on ? 1 : 0);
#if UNITY_ANDROID && !UNITY_EDITOR
        try { ByteDance.PICO.XR.PXR_Manager.EnableVideoSeeThrough = on; Camera.main.backgroundColor = new Color(0, 0, 0, on ? 0 : 1); } catch (System.Exception x) { Debug.LogWarning("MISFORGED room view: " + x.Message); rift?.SetFloat("_See", 0); }
#endif
    }
    public bool InTheDark => dome; public const float Bound = 3.6f; public Vector3? Fence => dome && open < 0 ? Room : null; float bumped = -9;
    public void Bump() { if (Time.time < bumped + 6) return; bumped = Time.time; Words.Pop(player.sword.Data is { stone: true } && player.Armed ? "Slash the dark open" : "Your sword will cut the way out", player.Head + Flat * 1.6f, Style.Prompt, 0, 2.4f); Sounds.Now?.Play("warn", player.Head + Flat, .5f); }
    public void Slice() { var tip = player.sword.Body.position + player.sword.Body.rotation * player.sword.tip; var way = player.sword.TipWay; var look = (tip - player.Head).normalized; var n = Vector3.Cross(look, way).normalized; rift.SetVector("_Cut", new(n.x, n.y, n.z, 0)); rift.SetVector("_Eye", player.Head); rift.SetVector("_Mid", look); open = 0; Effects.Now?.Burst(tip, new(3, 1.6f, .5f), 60, 3, .008f, .3f); Sounds.Now?.Play("rift", tip); }
    void Lift() { if (!dome) return; if (Save.Now.settings.room && player.Vr) See(false); Destroy(dome); Destroy(rift); dome = null; open = -1; }
}
