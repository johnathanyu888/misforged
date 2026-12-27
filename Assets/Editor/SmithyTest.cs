using System.Collections;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SmithyTest
{
    static void Check(bool ok, string what) { Debug.Log($"MISFORGED smithy test: {(ok ? "pass" : "FAIL")} - {what}"); failed |= !ok; }
    const string Flag = "MisforgedSmithy"; static int frame, shot; static RenderTexture rt; static IEnumerator play; static bool failed; static Game g; static Player p;
    public static void Film() { GameBuilder.Build(); EditorSceneManager.OpenScene("Assets/Scenes/Courtyard.unity"); var a = System.Environment.GetCommandLineArgs(); SessionState.SetString(Flag, a[System.Array.IndexOf(a, "-shots") + 1]); EditorApplication.EnterPlaymode(); }
    [InitializeOnLoadMethod] static void Resume() { if (SessionState.GetString(Flag, "") != "") EditorApplication.update += Step; }
    static void Step()
    {
        if (!EditorApplication.isPlaying || Time.frameCount == frame) return; frame = Time.frameCount; g = Game.Now; if (!g || !g.smithy) return; p = g.player;
        try { if (play == null) { Time.captureDeltaTime = 1 / 30f; QualitySettings.SetQualityLevel(0); rt = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; Application.logMessageReceived += (m, t, k) => { if (k == LogType.Exception && !t.Contains("UnityEditor.Search")) failed = true; }; play = Story(); } if (!play.MoveNext()) { Check(!failed, "no errors"); Done(failed ? 1 : 0); } }
        catch (System.Exception x) { Debug.LogException(x); Done(1); }
    }
    static void Done(int code) { EditorApplication.update -= Step; SessionState.EraseString(Flag); if (Application.isBatchMode) EditorApplication.Exit(code); else EditorApplication.ExitPlaymode(); }
    static void Shot(string n, Vector3 look) { var c = Camera.main; var t = c.transform; var q = t.rotation; t.rotation = Quaternion.LookRotation(look - t.position); c.targetTexture = rt; c.Render(); WorldBuilder.Snap(rt, SessionState.GetString(Flag, ""), $"smithy_{shot++:00}_{n}"); c.targetTexture = null; t.rotation = q; }
    static void Put(Vector3 at) { var f = p.GetComponent<CharacterController>(); f.enabled = false; p.transform.position = at; f.enabled = true; Physics.SyncTransforms(); }

    static IEnumerator Story()
    {
        var s = g.smithy; var r = g.rounds; var yard = new Vector3(0, 0, -1.5f); System.Func<Vector3> ahead = () => p.Head + p.Aiming; for (int i = 0; i < 40; i++) yield return null; Check(!r.Fighting && s.Left < 0, "nothing starts before you have been in the smithy"); s.Return(true); yield return null; Check(s.Inside && s.Ready && (p.transform.position - Smithy.Stand).magnitude < .1f, "you stand at the slab"); for (int i = 0; i < 20; i++) yield return null;
        Put(new(3.4f, 0, 1)); for (int i = 0; i < 20; i++) yield return null; Shot("edge", new(1.5f, 0, -.5f)); Put(yard); for (int i = 0; i < 60; i++) yield return null; Check(s.Left is > 2.5f and < 3.5f, $"leaving starts the countdown ({s.Left:F1} s left)"); Shot("count", ahead()); Put(Smithy.Stand); for (int i = 0; i < 6; i++) yield return null; Check(s.Left < 0 && !r.Fighting, "coming back in time stops it"); Put(yard); float t = 0; while (!r.Fighting && t < 8) { t += Time.deltaTime; yield return null; } Check(r.Fighting && t is > 4.8f and < 5.3f, $"the raid starts {t:F1} s after you leave");
        for (int i = 0; i < 2000 && r.Fighting; i++) { r.health = Rounds.Full; foreach (var e in r.Alive.ToArray()) if (e && e.Alive) e.Die(Vector3.forward); yield return null; } for (int i = 0; i < 150; i++) yield return null; Check(s.Way, "a rift home opens after the win"); Shot("rift", s.Way.transform.position); Shot("lights", new(3, 0, 0)); Check(!r.Fighting && s.Left < 0, "and no new raid starts out there");
        var c = s.Way.transform.position; var side = s.Way.transform.right; Vector3 h = p.Head + Vector3.down * .3f; for (int i = 0; i < 12; i++) { Vector3 a = c + side * (.4f - i * .07f), b = c + side * (.33f - i * .07f); s.Way?.Strike(h, a, h, b, side, 1 / 90f, p.sword); if (!s.Way) break; } yield return null; Shot("blink", ahead()); for (int i = 0; i < 25; i++) yield return null; Check(s.Inside && s.Ready, "cutting it takes you home"); Shot("home", g.forge.top.position);
        p.jogs = false; for (int i = 0; i < 130; i++) yield return null; Check(s.Way, "without jogging, a rift opens inside the smithy"); if (s.Way) { Shot("rift_out", s.Way.transform.position); s.Way.Cut(); } for (int i = 0; i < 20; i++) yield return null; Check(!s.Inside && s.Left > 3, "and it leads out to the raid"); p.jogs = true;
        t = 0; while (!r.Fighting && t < 8) { t += Time.deltaTime; yield return null; } while (r.Alive.Count == 0) yield return null; r.Hurt(99, p.Head, Vector3.back); for (int i = 0; i < 130; i++) yield return null; Check(s.Inside && s.Ready && !r.Fighting, "after a loss you wake in the smithy"); Shot("woken", g.forge.top.position);
    }
}
