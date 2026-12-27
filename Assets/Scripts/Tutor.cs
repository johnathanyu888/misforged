using System.Collections.Generic;
using UnityEngine;

public class Tutor : MonoBehaviour
{
    class Step { public string headset, mouse, done; public System.Func<bool> ready; public float need = 1; public string show; public System.Func<Vector3> where; public int round; }
    Game game; Player player; Gauntlet left, right; Material ghost; GameObject dome; Material rift; readonly List<Step> steps = new(); int at = -1; bool faced, sought; System.Func<Vector3> aheads; float guide, got, stuck, showing, open = -1; Vector3 cutAt; public bool Running => at >= 0; public int At => at; public string Showing => Running ? steps[at].show : ""; public string Wants => Running ? steps[at].done : ""; public int Count => steps.Count;
    static readonly Vector3 Room = new(7.3f, 1.2f, 1.9f), Stand = new(5.9f, 0, 1.7f);

    public static Tutor Make(Game g)
    {
        var t = new GameObject("Tutor").AddComponent<Tutor>(); t.transform.SetParent(g.transform); t.game = g; t.player = g.player; t.Write(); g.forge.Did += (what, _, much) => t.Hear(what, 1); g.magic.Did += (what, _, _) => t.Hear("m-" + what, 1); g.player.sword.Struck += (hit, _, _) => { if (hit == Hit.Cut) t.Hear("cut", 1); }; g.rounds.Began += _ => t.Bell(); g.rounds.Won += n => t.After(n); return t;
    }
    void Do(int round, string headset, string mouse, string done, string show, System.Func<Vector3> where, float need = 1, System.Func<bool> ready = null) => steps.Add(new Step { round = round, headset = headset, mouse = mouse, done = done, show = show, where = where, need = need, ready = ready });
    void Write()
    {
        var f = game.forge; Vector3 Bench(float x, float z) => f.top.TransformPoint(x, .05f, z); bool Holds(string kind) => player.left.held && player.left.held.kind == kind || player.right.held && player.right.held.kind == kind; Vector3 Ahead() => player.Head + Flat * .5f + Vector3.down * .25f;
        aheads = Ahead; string K(Act a) => Binds.Name(a); string grab = K(Act.Grab);
        Do(0, "Open your hand toward the bronze. When it floats to you, close your hand", $"Point at the bronze and press {grab}", "", "grab", () => new(5, .4f, 3.5f), 1, () => Holds("Bronze"));
        Do(0, "Drop it in the box", $"Point at the box and press {grab}", "melt", "drop", () => f.box.transform.position + Vector3.up * .15f);
        Do(0, "Take the box and tip it over the slab", $"Press {grab} on the box, look at the middle of the slab, then hold the left button to pour", "pour", "tip", () => Bench(0, 0) + Vector3.up * .25f);
        Do(0, "Hold the metal still with the tongs. Hammer the middle to stretch it, and the edges to narrow it", $"Press {grab} on the hammer, then click on the metal to strike. Hit the edges to narrow it", "hammer", "strike", () => Bench(0, 0) + Vector3.up * .1f, 8);
        Do(0, "It's hot. Put the hammer down and lift it with the tongs", $"Press {grab} to put the hammer down, {grab} on the tongs, then hold them on the blade", "lift", "grab", () => Bench(-.3f, 0));
        Do(0, "Push the whole blade under the water", "Point at the barrel and hold there until the blade is cold", "cool", "dip", () => new(8.4f, 1.15f, 2.9f));
        Do(0, "Put a piece of pine on the slab", $"Bring a piece of pine to the slab with {grab}", "clamp", "drop", () => Bench(.1f, 0));
        Do(0, "Take the handle", $"Press {grab} on the handle", "handle", "grab", () => Bench(.1f, 0));
        Do(0, "Hold the blade in one hand and the handle in the other. Push them together each time the ring closes", $"Press {grab} on the blade too, then click each time the ring closes", "sword", "join", Ahead);
        Do(0, "The dark seals the smithy. Slash it open to step outside", "The dark seals the smithy. Hold the left button and drag to slash it open", "slice", "slash", Ahead);
        Do(0, "Jog on the spot to run to the dummy", "Walk to the dummy with W A S D", "", "jog", Ahead, 1, () => (Vector3.ProjectOnPlane(game.dummy.transform.position - player.Head, Vector3.up)).magnitude < 1.9f);
        Do(0, "Cut off an arm", "Hold the left button and drag across its arm", "cut", "slash", Ahead);
        Do(1, "Put new wood on the slab and carve it", "Bring new wood to the slab, then use the hammer or knife on it", "carve", "strike", () => Bench(0, 0) + Vector3.up * .1f);
        Do(1, "Step away from the slab. Turn your palm to you and hold up one finger. The fire stays where you made it", $"Step away from the slab and press {K(Act.Fire)} to make fire", "m-sign", "sign", Ahead);
        Do(1, "Turn your open palm up. The fire comes down to it", $"Press {K(Act.Combine)} to turn your palm up. The fire comes down to it", "m-palm", "open", Ahead);
        Do(1, "Throw it: face your palm forward and push your hand out, fast", $"Press {K(Act.Throw)} to throw it", "m-launch", "push", Ahead);
        Do(2, "Make one element on the left and another beside it. Then swipe your open hand from left to right to push them together", $"Press {K(Act.Fire)}, then {K(Act.Wind)}, then {K(Act.Combine)}. What happens?", "m-mixed", "sweep", Ahead);
        Do(2, "Hold your open palm out and sweep it slowly sideways", $"Press {K(Act.Wave)} to sweep it into a wave", "m-wave", "sweep", Ahead);
        Do(2, "Draw your sword arm back, snap it forward and open your hand", $"Hold {K(Act.Hurl)} to draw back, let go to throw your sword", "throw", "push", Ahead);
        Do(3, "Make an element and wipe it along your sword", $"Make an element, then press {K(Act.Smear)}", "m-smear", "up", Ahead);
        Do(3, "Push a crystal into glowing metal to keep it for good", $"Bring a crystal to glowing metal with {grab}", "m-lock", "drop", () => Bench(0, 0));
    }
    Vector3 Flat { get { var f = Vector3.ProjectOnPlane(player.Aiming, Vector3.up).normalized; return f == Vector3.zero ? Vector3.forward : f; } }

    float held;
    public bool Fresh => Save.Now.step < steps.FindIndex(s => s.done == "slice");
    public void Begin() { Save.Now.step = 0; game.rounds.Jump(1); foreach (var i in Item.All) if (i.tool && i.by == null && !i.on) i.Home(); game.forge.Stock(); player.transform.position = Stand; Physics.SyncTransforms(); player.Unhand(); Dark(); faced = false; Goto(0); }
    public void Skip() { if (Running) Hint.Clear(); at = -1; Hands(false); Lift(); Save.Now.step = 99; Save.Write(); if (!player.Armed) player.Wield(player.sword.Data); }
    void After(int round) { if (Save.Now.step >= 99 || round > 3) return; int i = steps.FindIndex(s => s.round == round); if (i >= 0) Goto(i); }
    void Bell() { if (Running) { Hint.Clear(); at = -1; Hands(false); } }
    public bool Holding => Running && steps[at].round == 0;
    void Goto(int i) { at = i; got = 0; stuck = 0; showing = 4; Tell(); }
    void Tell() { told = player.Desk; Hint.Say(player.Hands ? steps[at].headset : told ? (steps[at].mouse + "|").Replace($"ress {Binds.Name(Act.Grab)} on ", $"ress {Binds.Name(Act.Grab)} or click on ").Replace($"ress {Binds.Name(Act.Grab)}|", $"ress {Binds.Name(Act.Grab)} or click|").Replace("with W A S D", "with W A S D or the Walk button").Replace("to the slab with Space", "to the slab: click it, then hold on the slab").TrimEnd('|') : steps[at].mouse, 9999); } bool told;
    public void Hear(string what, float much) { if (!Running || steps[at].done != what || (got += much) < steps[at].need) return; Next(); }
    void Next()
    {
        int was = steps[at].round, i = at + 1; Effects.Now?.Burst(player.Head + Flat * .9f + Vector3.down * .3f, new(2.6f, 1.8f, .6f), 24, 1.2f, .004f, 0); Sounds.Now?.Play("step", player.Head); Save.Now.step = i; Save.Write(); if (i >= steps.Count) { Hint.Say("That's everything. The rest is yours to find.", 6); at = -1; Hands(false); Save.Now.step = 99; Save.Write(); return; }
        if (steps[i].round != was) { at = -1; Hands(false); if (was == 0) { Hint.Say("Your sword is ready. Leaving the smithy starts a raid.", 5); game.smithy.Arm(); } else Hint.Say("Leave the smithy when you're ready.", 5); return; } Goto(i);
    }

    void Update()
    {
        float dt = Time.deltaTime; if (dt <= 0) return; if (open >= 0) { open += dt; rift.SetFloat("_Open", open); if (open > 2.6f) Lift(); } if (!Running) return; var s = steps[at]; if (s.ready != null && s.ready()) { Next(); return; }
        if (Hint.Showing == "" || s.mouse != s.headset && Hint.Showing == (player.Hands ? s.mouse : s.headset)) Tell(); held = s.done == "slice" && player.sword.Held ? held + Time.deltaTime : 0; if (held > 1.2f && dome && (!player.Desk || Pad.Left) && player.sword.Tip > 3.2f) { Slice(); Hear("slice", 1); return; }
        if (player.Desk != told) Tell(); if (!faced && player.Desk && at == 0) { faced = true; player.Travel(Stand, s.where()); } bool far = s.show == "jog", leads = far || s.where != aheads; var spot = far ? game.dummy.transform.position + Vector3.up : s.where(); if (!far) sought = false; else if (player.Desk && !sought) { var to = Vector3.ProjectOnPlane(spot - player.Head, Vector3.up); float turn = Vector3.SignedAngle(Vector3.ProjectOnPlane(player.Aiming, Vector3.up), to, Vector3.up); sought = Mathf.Abs(turn) < 3; float up = -Mathf.Asin(player.Aiming.y) * Mathf.Rad2Deg; sought &= Mathf.Abs(up) < 4; player.Turn(Mathf.Clamp(turn, -110 * dt, 110 * dt), Mathf.Clamp(up, -60 * dt, 60 * dt)); }
        if (!player.Hands && Vector3.Angle(player.Point, spot - player.Head) is var off && (guide += dt) > .05f) { guide = 0; var from = player.Head + player.Point * .7f; if (off > 16 && leads) Effects.Now?.Spark(from + Random.insideUnitSphere * .02f, Vector3.ProjectOnPlane(spot - from, player.Point).normalized * 1.1f, new(2.4f, 1.4f, .5f), .45f, .006f); else if (leads) Effects.Now?.Spark(spot + Vector3.up * .3f + Random.insideUnitSphere * .02f, Vector3.down * .55f, new(2.4f, 1.4f, .5f), .45f, .007f); }
        stuck += dt; showing -= dt; if (showing < -8) showing = 4; bool on = showing > 0 && got == 0 && !player.Off.held; Hands(on);
        if (on) Demo(s.show, s.where(), (4 - showing) % 2 / 2, Mathf.Clamp01(Mathf.Min(showing, 4 - showing) * 3));
    }


    void Hands(bool on) { if (on && !right) { ghost = new Material(game.ghostMat); right = Gauntlet.Make(game.gauntlet, ghost, ghost, false); left = Gauntlet.Make(game.gauntlet, ghost, ghost, true); right.transform.SetParent(transform); left.transform.SetParent(transform); right.Bare(); left.Bare(); } if (right) { right.gameObject.SetActive(on); left.gameObject.SetActive(on); } }
    void Demo(string what, Vector3 where, float k, float seen)
    {
        ghost.SetFloat("_Seen", seen); var f = Flat; var r = Vector3.Cross(Vector3.up, f) * (player.lefty ? -1 : 1); var (free, arm) = player.lefty ? (right, left) : (left, right); bool lone = what is not ("jog" or "join" or "tip"); arm.gameObject.SetActive(!lone || what is "slash" or "strike"); free.gameObject.SetActive(!lone || what is not ("slash" or "strike")); float e = Mathf.SmoothStep(0, 1, k * 1.4f), wave = Mathf.Sin(k * Mathf.PI); var palmDown = Quaternion.LookRotation(f); var toMe = Quaternion.LookRotation(Vector3.up, f); float[] C(float t, float i, float m, float o) => new[] { t, i, m, o, o };
        switch (what)
        {
            case "grab": free.Place(where + Vector3.up * (.22f * (1 - e)) - f * .06f, palmDown * Quaternion.Euler(35, 0, 0), C(e, e, e, e)); break;
            case "drop": free.Place(where + Vector3.up * .15f, palmDown * Quaternion.Euler(20, 0, 0), C(1 - e, 1 - e, 1 - e, 1 - e)); break;
            case "tip": case "join": { float gap = what == "join" ? .22f * (1 - e) + .06f : .2f; free.Place(where - r * gap, palmDown * Quaternion.Euler(0, 0, what == "tip" ? 80 * e : 90), C(1, 1, 1, 1)); arm.Place(where + r * gap, palmDown * Quaternion.Euler(0, 0, what == "tip" ? -80 * e : -90), C(1, 1, 1, 1)); break; }
            case "push": free.Place(where + f * (-.12f + .24f * e) + Vector3.up * .03f, palmDown * Quaternion.Euler(20, 0, 0), C(.1f, .1f, .1f, .1f)); break;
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
        Lift(); dome = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(dome.GetComponent<Collider>()); dome.name = "The dark"; dome.transform.SetParent(transform); dome.transform.position = Room; dome.transform.localScale = Vector3.one * 9.6f; rift = new Material(game.riftMat); var r = dome.GetComponent<MeshRenderer>(); r.sharedMaterial = rift; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; open = -1; rift.SetFloat("_Open", -1);
        if (Save.Now.settings.room && player.Vr) See(true);
    }
    void See(bool on)
    {
        rift?.SetFloat("_See", on ? 1 : 0);
#if UNITY_ANDROID && !UNITY_EDITOR
        try { ByteDance.PICO.XR.PXR_Manager.EnableVideoSeeThrough = on; Camera.main.backgroundColor = new Color(0, 0, 0, on ? 0 : 1); } catch (System.Exception x) { Debug.LogWarning("MISFORGED room view: " + x.Message); rift?.SetFloat("_See", 0); }
#endif
    }
    public bool InTheDark => dome;
    public void Slice() { var tip = player.sword.Body.position + player.sword.Body.rotation * player.sword.tip; var way = player.sword.TipWay; var look = (tip - player.Head).normalized; var n = Vector3.Cross(look, way).normalized; rift.SetVector("_Cut", new(n.x, n.y, n.z, 0)); rift.SetVector("_Eye", player.Head); rift.SetVector("_Mid", look); open = 0; Effects.Now?.Burst(tip, new(3, 1.6f, .5f), 60, 3, .008f, .3f); Sounds.Now?.Play("rift", tip); }
    void Lift() { if (!dome) return; if (Save.Now.settings.room && player.Vr) See(false); Destroy(dome); Destroy(rift); dome = null; open = -1; }
}
