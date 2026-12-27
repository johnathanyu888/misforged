using System.Collections.Generic;
using UnityEngine;

public class Tutor : MonoBehaviour
{
    class Step { public string headset, mouse, done; public System.Func<bool> ready; public float need = 1; public string show; public System.Func<Vector3> where; public int round; }
    Game game; Player player; Gauntlet left, right; Material ghost; GameObject dome; Material rift; readonly List<Step> steps = new(); int at = -1; float got, stuck, showing, open = -1; Vector3 cutAt; public bool Running => at >= 0; public int At => at; public string Showing => Running ? steps[at].show : ""; public string Wants => Running ? steps[at].done : ""; public int Count => steps.Count; int First;
    static readonly Vector3 Room = new(7.3f, 1.2f, 1.9f), Stand = new(5.9f, 0, 1.7f);

    public static Tutor Make(Game g)
    {
        var t = new GameObject("Tutor").AddComponent<Tutor>(); t.transform.SetParent(g.transform); t.game = g; t.player = g.player; t.Write(); g.forge.Did += (what, _, much) => t.Hear(what, 1); g.magic.Did += (what, _, _) => t.Hear("m-" + what, 1); g.player.sword.Struck += (hit, _, _) => { if (hit == Hit.Cut) t.Hear("cut", 1); }; g.rounds.Began += _ => t.Bell(); g.rounds.Won += n => t.After(n); return t;
    }
    void Do(int round, string headset, string mouse, string done, string show, System.Func<Vector3> where, float need = 1, System.Func<bool> ready = null) => steps.Add(new Step { round = round, headset = headset, mouse = mouse, done = done, show = show, where = where, need = need, ready = ready });
    void Write()
    {
        var f = game.forge; Vector3 Bench(float x, float z) => f.top.TransformPoint(x, .05f, z); bool Holds(string kind) => player.left.held && player.left.held.kind == kind || player.right.held && player.right.held.kind == kind; Vector3 Ahead() => player.Head + Flat * .5f + Vector3.down * .25f;
        Do(0, "Open your hand toward the bronze. When it floats to you, close your hand", "Look at the bronze and press E", "", "grab", () => new(5, .4f, 3.5f), 1, () => Holds("Bronze"));
        Do(0, "Drop it in the box", "Look at the box and press E", "melt", "drop", () => f.box.transform.position + Vector3.up * .15f);
        Do(0, "Take the box and tip it over the slab", "Press E on the box, then hold the left button to pour", "pour", "tip", () => Bench(0, 0) + Vector3.up * .25f);
        Do(0, "Hold the metal still with the tongs. Hammer the middle to stretch it, and the edges to narrow it", "Press E on the hammer. Hold the right button to hold the metal, and click to strike. Hit the edges to narrow it", "hammer", "strike", () => Bench(0, 0) + Vector3.up * .1f, 8);
        Do(0, "It's hot. Put the hammer down and lift it with the tongs", "Press E to put the hammer down, E on the tongs, then look at the blade", "lift", "grab", () => Bench(-.3f, .3f));
        Do(0, "Dip it in the water", "Look at the barrel and hold the left button", "hiss", "dip", () => new(8.4f, 1.15f, 2.9f));
        Do(0, "Put a piece of pine on the slab", "Bring a piece of pine to the slab with E", "clamp", "drop", () => Bench(.1f, 0));
        Do(0, "Take the handle", "Press E on the handle", "handle", "grab", () => Bench(.1f, 0));
        Do(0, "Push blade and handle together. Squeeze to the beat", "Pick up the blade too, then click to the beat", "sword", "join", Ahead);
        Do(0, "Now cut the dark open", "Hold the left button and drag to slash", "slice", "slash", Ahead);
        Do(0, "Jog on the spot to run to the dummy", "W A S D to walk to the dummy", "", "jog", Ahead, 1, () => (Vector3.ProjectOnPlane(game.dummy.transform.position - player.Head, Vector3.up)).magnitude < 1.9f);
        Do(0, "Cut off an arm", "Hold the left button and drag across its arm", "cut", "slash", Ahead);
        Do(0, "Ring the bell with your sword", "Hit the bell with your sword", "bell", "slash", () => game.bell.transform.position + Vector3.up);
        Do(1, "Put new wood on the slab and carve it", "Bring new wood to the slab, then use the hammer or knife on it", "carve", "strike", () => Bench(0, 0) + Vector3.up * .1f);
        Do(1, "Turn your palm to you and hold up one finger", "Press 1 to make fire", "m-sign", "sign", Ahead);
        Do(1, "Open your hand and push the fire up", "Press 1 to make fire", "m-push", "up", Ahead);
        Do(1, "Hit it with your sword", "Slash through the fire", "m-launch", "slash", Ahead);
        Do(2, "What happens if you add another one?", "Press 1, then 2, 3 or 4. What happens?", "m-mix", "sign", Ahead);
        Do(2, "Push it down with an open hand to cancel", "Press Q to cancel it", "m-cancel", "down", Ahead);
        Do(2, "Draw your sword arm back, snap it forward and open your hand", "Hold T to draw back, let go to throw your sword", "throw", "push", Ahead);
        Do(3, "Make an element and wipe it along your sword", "Make an element, then press R", "m-smear", "up", Ahead);
        Do(3, "Push a crystal into glowing metal to keep it for good", "Bring a crystal to glowing metal with E", "m-lock", "drop", () => Bench(0, 0)); First = steps.FindIndex(s => s.round == 1);
    }
    Vector3 Flat { get { var f = Vector3.ProjectOnPlane(player.Aiming, Vector3.up).normalized; return f == Vector3.zero ? Vector3.forward : f; } }

    public void Begin() { Save.Now.step = 0; game.rounds.Jump(1); foreach (var i in Item.All) if (i.tool && i.by == null && !i.on) i.Home(); game.forge.Stock(); player.transform.position = Stand; Physics.SyncTransforms(); player.Unhand(); Dark(); Goto(0); }
    public void Skip() { if (Running) Hint.Clear(); at = -1; Hands(false); Lift(); Save.Now.step = 99; Save.Write(); if (!player.Armed) player.Wield(player.sword.Data); }
    void After(int round) { if (Save.Now.step >= 99 || round > 3) return; int i = steps.FindIndex(s => s.round == round); if (i >= 0) Goto(i); }
    void Bell() { if (Running && steps[at].done == "bell") Hear("bell", 1); else if (Running && steps[at].round > 0) { Hint.Clear(); at = -1; Hands(false); } }
    public bool Holding => Running && at < First - 1;
    void Goto(int i) { at = i; got = 0; stuck = 0; showing = 4; Tell(); }
    void Tell() => Hint.Say(player.Vr ? steps[at].headset : steps[at].mouse, 9999);
    public void Hear(string what, float much) { if (!Running || steps[at].done != what || (got += much) < steps[at].need) return; Next(); }
    void Next()
    {
        int was = steps[at].round, i = at + 1; Effects.Now?.Burst(player.Head + Flat * .9f + Vector3.down * .3f, new(2.6f, 1.8f, .6f), 24, 1.2f, .004f, 0); Sounds.Now?.Play("step", player.Head); Save.Now.step = i; Save.Write(); if (!player.Vr && i < steps.Count && steps[at].done == "m-sign") i++; if (i >= steps.Count) { Hint.Say("That's everything. The rest is yours to find.", 6); at = -1; Hands(false); Save.Now.step = 99; Save.Write(); return; }
        if (steps[i].round != was) { at = -1; Hands(false); Hint.Say(was == 0 ? "Here they come." : "Ring the bell when you're ready.", 5); return; } Goto(i);
    }

    void Update()
    {
        float dt = Time.deltaTime; if (dt <= 0) return; if (open >= 0) { open += dt; rift.SetFloat("_Open", open); if (open > 2.6f) Lift(); } if (!Running) return; var s = steps[at]; if (s.ready != null && s.ready()) { Next(); return; }
        if (!player.Vr && s.done == "m-sign") { Goto(at + 1); return; } if (Hint.Showing == "" || s.mouse != s.headset && Hint.Showing == (player.Vr ? s.mouse : s.headset)) Tell(); if (s.done == "slice" && dome && player.sword.Held && player.sword.Tip > 3.2f) { Slice(); Hear("slice", 1); return; }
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
            case "up": free.Place(where - r * .12f + Vector3.up * (-.1f + .3f * e), palmDown * Quaternion.Euler(-10, 0, 180), C(.05f, .05f, .05f, .05f)); break;
            case "down": free.Place(where - r * .12f + Vector3.up * (.2f - .3f * e), palmDown, C(.05f, .05f, .05f, .05f)); break;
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
