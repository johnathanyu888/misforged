using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BalanceTest
{
    const string Flag = "MisforgedBalance";
    static int frame, shot, stage; static float start, bend, low = 9, tip; static bool failed; static Enemy[] who; static RenderTexture rt;

    public static void Film() { GameBuilder.Build(); EditorSceneManager.OpenScene("Assets/Scenes/Courtyard.unity"); var a = System.Environment.GetCommandLineArgs(); SessionState.SetString(Flag, a[System.Array.IndexOf(a, "-shots") + 1]); EditorApplication.EnterPlaymode(); }
    [InitializeOnLoadMethod] static void Resume() { if (SessionState.GetString(Flag, "") != "") EditorApplication.update += Step; }
    static void Check(bool ok, string what) { Debug.Log($"MISFORGED balance test: {(ok ? "pass" : "FAIL")} - {what}"); if (!ok) throw new System.Exception("Balance test failed: " + what); }

    static void Step()
    {
        if (!EditorApplication.isPlaying || Time.frameCount == frame) return; frame = Time.frameCount; var g = Game.Now; if (!g) return;
        try
        {
            float t = Time.time - start; var cam = Camera.main;
            if (stage == 0)
            {
                Check(Enemy.Balanced(0, 0, 1, .15f) && Enemy.Balanced(.05f, .2f, 1, .15f) && !Enemy.Balanced(0, 1, 1, .15f) && !Enemy.Balanced(.2f, 0, 1, .15f), "only weight past the feet topples a body");
                Time.captureDeltaTime = 1 / 72f; start = Time.time; stage = 1; rt = new RenderTexture(1280, 640, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; Application.logMessageReceived += (m, trace, k) => { if (k == LogType.Exception && !trace.Contains("UnityEditor.Search")) failed = true; };
                g.player.enabled = false; g.player.sword.gameObject.SetActive(false); g.player.right.glove.gameObject.SetActive(false); g.player.left.glove.gameObject.SetActive(false); who = new Enemy[4]; for (int i = 0; i < 4; i++) who[i] = Enemy.Make(g.Foe("Bandit"), "Bandit", g.hot, g.player, null, new Vector3[] { new(i * 1.7f - 2.6f, 0, 1.3f) });
            }
            else if (stage == 1) { foreach (var e in who) e.held = 1; if (t > .8f) { stage = 2; who[0].Die(Vector3.forward * 4); who[1].Die(Vector3.forward * .3f); Leg(who[2]); who[3].frozen = 1; who[3].Die(Vector3.forward * 3); Check(who[0].Topples, "a hard blow topples him"); Check(!who[1].Topples, "a light one leaves him on his knees"); Check(!who[2].Alive && who[2].Topples, "with one leg gone he falls over"); } }
            else
{
    foreach (var e in who) if (e && e.GetComponent<Ragdoll>()) foreach (var (a, b) in new[] { (e.rig.legR, e.rig.shinR), (e.rig.legL, e.rig.shinL), (e.rig.armR, e.rig.foreR), (e.rig.armL, e.rig.foreL) }) if (b.TryGetComponent<ConfigurableJoint>(out var hinge) && Vector3.Angle(a.up, b.up) < 170) bend = Mathf.Min(bend, Vector3.SignedAngle(a.up, b.up, b.TransformDirection(hinge.axis)));
    if (who[0] && who[0].GetComponent<Ragdoll>()) low = Mathf.Min(low, who[0].Chest.y); if (who[1] && who[1].GetComponent<Ragdoll>()) tip = Mathf.Max(tip, Vector3.Angle(who[1].rig.hips.up, Vector3.up));
    if (t > 11) { Check(bend > -25, $"knees and elbows only bend one way ({bend:F0} degrees)"); Check(low < .5f, $"the toppled body reaches the ground ({low:F2} m)"); Check(tip < 30, $"the balanced one stays on his knees ({tip:F0} degrees)"); Check(System.Array.TrueForAll(who, e => !e), "they settle and are gone"); Check(!failed, "no errors"); Done(0); return; }
}
            if (Time.frameCount % 3 == 0) { cam.transform.SetPositionAndRotation(new(.6f, 1.9f, -3.6f), Quaternion.Euler(14, -4, 0)); cam.targetTexture = rt; cam.Render(); WorldBuilder.Snap(rt, SessionState.GetString(Flag, ""), $"balance_{shot++:000}"); cam.targetTexture = null; }
        }
        catch (System.Exception x) { Debug.LogException(x); Done(1); }
    }

    static void Leg(Enemy e)
    {
        var at = e.rig.shinR.position + Vector3.down * .15f; Vector3 hilt = at + new Vector3(.40f, 0, -.45f), tip = at + new Vector3(.40f, 0, .35f), go = Vector3.left * .09f;
        for (int i = 0; i < 8 && e.Alive; i++) { e.Strike(hilt, tip, hilt + go, tip + go, Vector3.right, 1 / 90f); hilt += go; tip += go; }
    }
    static void Done(int code) { EditorApplication.update -= Step; SessionState.EraseString(Flag); if (Application.isBatchMode) EditorApplication.Exit(code); else EditorApplication.ExitPlaymode(); }
}
