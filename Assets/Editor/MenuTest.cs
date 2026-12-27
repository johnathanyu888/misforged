using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;

public static class MenuTest
{
    static void Check(bool ok, string what) { Debug.Log($"MISFORGED menu test: {(ok ? "pass" : "FAIL")} - {what}"); if (!ok) throw new System.Exception("Menu test failed: " + what); }
    static void Saving()
    {
        string file = Path.Combine(Path.GetTempPath(), "misforged-test.json"); File.Delete(file); bool was = Save.On; Save.On = true; Save.File_ = file; Save.Forget();
        try
        {
            var d = SwordData.Plain(2); d.name = "Test"; d.element = 6; d.join = 1; d.blows = 12; Save.Now.swords.Add(d); Save.Now.round = 5; Save.Now.known.Add(6); Save.Now.settings.lefty = true; Binds.Set(Act.Grab, Key.W); Save.Write(); Save.Write(); Save.Forget(); var s = Save.Now;
            Check(s.round == 5 && s.known.Contains(6) && s.settings.lefty && s.swords.Count == 1, "progress and settings come back"); var e = s.swords[0]; Check(e.Build() && e.element == 6 && e.name == "Test" && Mathf.Abs(e.Tough - d.Tough) < .01f && Mathf.Abs(e.Volume - d.Volume) < 1e-7f, "and so does a sword, shape and all"); Check(Binds.Of(Act.Grab) == Key.W && Binds.Of(Act.Forward) == Key.Space, "a key used twice swaps");
            File.WriteAllText(file, "{ broken"); Save.Forget(); Check(Save.Now.round == 1 && File.Exists(file + ".bad"), "a broken save starts fresh and is kept aside");
        }
        finally { File.Delete(file); File.Delete(file + ".bad"); File.Delete(file + ".new"); Save.On = was; Save.File_ = null; Save.Forget(); }
    }
    const string Flag = "MisforgedMenu";
    public static void Film() { Saving(); GameBuilder.Build(); EditorSceneManager.OpenScene("Assets/Scenes/Courtyard.unity"); var a = System.Environment.GetCommandLineArgs(); SessionState.SetString(Flag, a[System.Array.IndexOf(a, "-shots") + 1]); EditorApplication.EnterPlaymode(); }
    [InitializeOnLoadMethod] static void Resume() { if (SessionState.GetString(Flag, "") != "") EditorApplication.update += Step; }
    static int frame, shot; static RenderTexture rt; static System.Collections.IEnumerator play; static bool failed;
    static void Step()
    {
        if (!EditorApplication.isPlaying || Time.frameCount == frame) return; frame = Time.frameCount; if (!Game.Now) return;
        try { if (play == null) { Time.captureDeltaTime = 1 / 36f; QualitySettings.SetQualityLevel(0); rt = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; Application.logMessageReceived += (m, t, k) => { if (k == LogType.Exception && !t.Contains("UnityEditor.Search")) failed = true; }; play = Story(); } if (!play.MoveNext()) { Check(!failed, "no errors"); Done(0); } }
        catch (System.Exception x) { Debug.LogException(x); Done(1); }
    }
    static void Shoot(Vector3 look) { var c = Camera.main; var q = c.transform.rotation; if (look != Vector3.zero) c.transform.rotation = Quaternion.LookRotation(look - c.transform.position); c.targetTexture = rt; c.Render(); WorldBuilder.Snap(rt, SessionState.GetString(Flag, ""), $"menu_{shot++:000}"); c.targetTexture = null; c.transform.rotation = q; }
    static void Done(int code) { EditorApplication.update -= Step; SessionState.EraseString(Flag); if (Application.isBatchMode) EditorApplication.Exit(code); else EditorApplication.ExitPlaymode(); }

    static System.Collections.IEnumerator Story()
    {
        var g = Game.Now; var p = g.player; var t = g.tutor; for (int i = 0; i < 5; i++) yield return null;
        g.menu.Begin(); Check(g.menu.Open && Time.timeScale == 0 && p.paused, "the menu stops the game"); foreach (var page in new[] { "", "rounds", "spellbook", "settings", "keys", "keys2" }) { if (page == "spellbook") foreach (int k in new[] { 1, 2, 4, 3, 6, 9, 130 }) g.magic.known.Add(k); g.menu.Go(page); yield return null; yield return null; Shoot(Vector3.zero); }
        g.menu.Go("settings"); g.menu.Press(0); Check(p.lefty && Save.Now.settings.lefty, "the sword changes hands"); g.menu.Press(0); g.menu.Press(5, -1); Check(Mathf.Abs(Save.Now.settings.sound - .9f) < .01f, "volume steps down"); g.menu.Press(2); Check(!p.jogs, "low energy turns jogging off"); g.menu.Press(2); g.menu.Go("rounds"); g.menu.Press(5); Check(!g.menu.Open && Time.timeScale == 1 && g.rounds.round == 6 && Item.All.Any(i => i.kind == "Steel"), "jumping to round 6 brings its materials");
        p.scripted = true; p.transform.position = new(3.6f, 0, 1.2f); Physics.SyncTransforms(); var h = p.Off; Vector3 Eye() => Camera.main.transform.position; var ore = Item.All.First(i => i.body && i.by == null && (i.transform.position - Eye()).magnitude > 1.5f); var cam = Camera.main.transform; System.Collections.IEnumerator Palm(float s, Vector3 way, float bend, System.Func<bool> until) { for (float w = 0; w < s && !until(); w += Time.deltaTime) { h.Place(Eye() + cam.forward * .45f, Quaternion.LookRotation(Vector3.ProjectOnPlane(Vector3.up, way), -way), bend); h.tracked = true; h.Settle(Time.deltaTime); p.Force(h, Time.deltaTime); yield return null; } }
        cam.rotation = Quaternion.LookRotation(ore.transform.position - Eye()); h.Jumped(); var m = Palm(2, cam.forward, .05f, () => h.call); while (m.MoveNext()) yield return null; Check(h.call, "an open palm makes something lift off"); var got = h.call; m = Palm(.35f, cam.forward, .05f, () => false); while (m.MoveNext()) yield return null; Shoot(got.transform.position); m = Palm(3, cam.forward, .05f, () => got.called == null || (got.transform.position - h.palm).magnitude < .22f); while (m.MoveNext()) yield return null; Check(got.called == h && (got.transform.position - h.palm).magnitude < .22f, "it floats to the hand"); Shoot(got.transform.position);
        m = Palm(.2f, -cam.forward, .05f, () => got.called == null); while (m.MoveNext()) yield return null; m = Palm(.3f, Vector3.up, .05f, () => got.called == null); while (m.MoveNext()) yield return null; if (got.called != null) { h.Place(Eye() + cam.forward * .45f + cam.right * .6f, Quaternion.LookRotation(Vector3.up, cam.forward), .05f); h.tracked = true; p.Force(h, .02f); } Check(got.called == null && h.call == null && !got.body.isKinematic, "turning away lets it fall"); h.tracked = false; p.scripted = false; var tool = g.forge.hammer; tool.Take(h); for (int i = 0; i < 20; i++) yield return null; tool.Drop(Vector3.right); for (int i = 0; i < 120; i++) yield return null; Check(tool.by == null && !tool.body.isKinematic && tool.body.mass > 3 && tool.transform.position.y is > -.05f and < 1.2f && (tool.transform.position - tool.home).magnitude > .2f, "a dropped hammer falls and stays"); tool.Home();
        p.Wield(null); p.transform.position = g.dummy.transform.position + new Vector3(3, 0, 0); Physics.SyncTransforms(); for (int i = 0; i < 20; i++) yield return null; bool cut = false; System.Action<Hit, Vector3, Vector3> saw = (hit, _, _) => cut |= hit == Hit.Cut; p.sword.Struck += saw; p.Throw((g.dummy.transform.position + Vector3.up * 1.5f - p.sword.Middle).normalized * Tuning.ThrowFull); Check(p.sword.Thrown && !p.Armed && !p.sword.Held, "the sword leaves the hand"); for (int i = 0; i < 200; i++) { if (i is 3 or 6 or 9 or 60) Shoot(p.sword.Middle); yield return null; }
        Check(cut, "a thrown sword cuts the dummy"); Check(p.sword.Stuck && !p.Armed, "it stays where it landed"); var lies = p.sword.Middle; for (int i = 0; i < 120; i++) yield return null; Check(p.sword.Stuck && (p.sword.Middle - lies).magnitude < .01f && lies.y > -.05f, "and stays there until it is called"); p.sword.Struck -= saw; p.sword.Back(); for (int i = 0; i < 12; i++) yield return null; Shoot(p.sword.Middle); for (int i = 0; i < 150 && p.sword.Thrown; i++) yield return null; Check(p.Armed && p.sword.Held && !p.sword.Body.isKinematic, "and flies back when it is called");
        t.Begin(); for (int i = 0; i < 40; i++) yield return null; Check(t.Running && t.InTheDark && t.Holding && !p.Armed && g.rounds.round == 1, "it starts at the bench, in the dark"); Check(g.smithy.Left < 0 && !g.rounds.Fighting, "no raid while you learn"); Shoot(new(7.2f, .9f, 1.4f)); var bronze = Item.All.First(i => i.kind == "Bronze" && i.by == null); bronze.Take(p.Off); yield return null; yield return null; Check(t.At == 1, "holding bronze is the first step"); p.Off.held = null; bronze.Drop(default);
        int guard = 0; while (t.Running && guard++ < 40)
        {
            int at = t.At; string wants = t.Wants; for (int i = 0; i < 46; i++) yield return null; Shoot(at < 10 ? new(7.4f, .95f, 1.5f) : Vector3.zero); if (wants == "slice") { p.Wield(null); for (int i = 0; i < 20; i++) yield return null; t.Slice(); for (int i = 0; i < 100; i++) { if (i is 8 or 24 or 50 or 72) Shoot(new(5.5f, 1.6f, -3)); yield return null; } Check(!t.InTheDark, "the cut opens the dark"); }
            if (wants == "") { p.transform.position = g.dummy.transform.position + new Vector3(1.2f, 0, 0); Physics.SyncTransforms(); for (int i = 0; i < 4; i++) yield return null; } else for (int i = 0; i < 9; i++) if (t.At == at) t.Hear(wants, 1); Check(t.At > at || !t.Running, $"step {at} ends with '{wants}'");
        }
        for (int i = 0; i < 6 * 80 && !g.rounds.Fighting; i++) yield return null; Check(g.rounds.Fighting, "the lesson over, the first raid comes by itself");
        foreach (int n in new[] { 1, 2, 3 }) { g.rounds.Jump(n); g.rounds.Begin(); for (int i = 0; i < 6000 && g.rounds.Fighting; i++) { foreach (var e in g.rounds.Alive.ToArray()) if (e && e.Alive) e.Die(Vector3.zero); g.rounds.health = 6; yield return null; } Check(t.Running, $"after round {n} there is something new to learn"); while (t.Running) { int at = t.At; for (int i = 0; i < 46; i++) yield return null; Shoot(Vector3.zero); for (int i = 0; i < 9; i++) if (t.At == at && t.Running) t.Hear(t.Wants, 1); Check(t.At > at || !t.Running, $"step {at} ends"); } }
        Check(Save.Now.step == 99, "and then it is over for good"); var need = Sounds.Now.asked.OrderBy(s => s); Debug.Log("MISFORGED sounds asked for: " + string.Join(", ", need));
    }
}
