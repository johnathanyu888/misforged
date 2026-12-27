using System.Collections;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ExtraTest
{
    static void Check(bool ok, string what) { Debug.Log($"MISFORGED extra test: {(ok ? "pass" : "FAIL")} - {what}"); failed |= !ok; }
    const string Flag = "MisforgedExtra"; static int frame, shot; static RenderTexture rt; static IEnumerator play; static bool failed; static Game g; static Player p;
    public static void Film() { GameBuilder.Build(); EditorSceneManager.OpenScene("Assets/Scenes/Courtyard.unity"); var a = System.Environment.GetCommandLineArgs(); SessionState.SetString(Flag, a[System.Array.IndexOf(a, "-shots") + 1]); EditorApplication.EnterPlaymode(); }
    [InitializeOnLoadMethod] static void Resume() { if (SessionState.GetString(Flag, "") != "") EditorApplication.update += Step; }
    static void Step()
    {
        if (!EditorApplication.isPlaying || Time.frameCount == frame) return; frame = Time.frameCount; g = Game.Now; if (!g || !g.smithy || !g.player.rune) return; p = g.player;
        try { if (play == null) { Time.captureDeltaTime = 1 / 30f; QualitySettings.SetQualityLevel(0); rt = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; Application.logMessageReceived += (m, t, k) => { if (k == LogType.Exception && !t.Contains("UnityEditor.Search")) failed = true; }; play = Story(); } if (!play.MoveNext()) { Check(!failed, "no errors"); Done(failed ? 1 : 0); } }
        catch (System.Exception x) { Debug.LogException(x); Done(1); }
    }
    static void Done(int code) { EditorApplication.update -= Step; SessionState.EraseString(Flag); if (Application.isBatchMode) EditorApplication.Exit(code); else EditorApplication.ExitPlaymode(); }
    static void Shot(string n, Vector3 look) { var c = Camera.main; var t = c.transform; var q = t.rotation; t.rotation = Quaternion.LookRotation(look - t.position); c.targetTexture = rt; c.Render(); WorldBuilder.Snap(rt, SessionState.GetString(Flag, ""), $"extra_{shot++:00}_{n}"); c.targetTexture = null; t.rotation = q; }
    static void Put(Vector3 at) { var f = p.GetComponent<CharacterController>(); f.enabled = false; p.transform.position = at; f.enabled = true; Physics.SyncTransforms(); }

    static IEnumerator Story()
    {
        IEnumerator Wait(int n) { for (int i = 0; i < n; i++) yield return null; } var z = Wait(20); while (z.MoveNext()) yield return null; var f = g.forge; var d = new SwordData { mix = new float[] { 1, 0, 0, 0 }, name = "Test" }; for (int u = 20; u < 92; u++) for (int v = 28; v < 34; v++) d.metal[u * SwordData.V + v] = .006f; Check(d.Build(), "a test blade builds"); g.smithy.Return(true); p.Wield(d); z = Wait(30); while (z.MoveNext()) yield return null;
        var r = p.rune; Check(r.Able, "a rune can be drawn in the smithy"); r.Toggle(); z = Wait(25); while (z.MoveNext()) yield return null; Check(r.On, "drawing starts"); var way = new[] { new Vector2(0, .20f), new(.012f, .24f), new(-.012f, .28f), new(.012f, .32f), new(0, .36f) }; for (int i = 0; i < way.Length - 1; i++) for (int k = 0; k <= 8; k++) { r.Move(Vector2.Lerp(way[i], way[i + 1], k / 8f), true); yield return null; } r.Move(new(0, .42f), false); for (int k = 0; k <= 8; k++) { r.Move(new(.010f * Mathf.Cos(k * .78f), .45f + .012f * Mathf.Sin(k * .78f)), true); yield return null; } Shot("rune", r.World(new(0, .33f)));
        int n = d.rune?.Length ?? 0; Check(n > 20, $"the line is kept on the sword ({n} points)"); Check(!p.Crossed, "the arms do not cross while drawing"); r.Toggle(); var back = JsonUtility.FromJson<SwordData>(JsonUtility.ToJson(d)); Check(back.rune.Length == d.rune.Length && back.glow == d.glow, "and it is saved with the sword"); z = Wait(30); while (z.MoveNext()) yield return null; Shot("held", p.sword.transform.TransformPoint(0, .4f, 0)); r.Wipe(); yield return null; Check(d.rune == null, "wiping removes it");
        d.length = .32f; p.Wield(d); z = Wait(20); while (z.MoveNext()) yield return null; float Lag(bool two) { var j = p.sword.GetComponentInChildren<ConfigurableJoint>(); if (!j) j = Object.FindObjectsByType<ConfigurableJoint>(FindObjectsSortMode.None).First(x => x.connectedBody == p.sword.Body || x.GetComponent<Rigidbody>() == p.sword.Body); p.sword.Both = two; return j.slerpDrive.positionSpring; } float one = Lag(false), both = Lag(true); p.sword.Both = false; Check(both > one * 2, $"a second hand on a long handle steadies it ({both / one:F1} times)");
        float was = d.Volume, bronze = d.mix[0]; var m = new Metal(d); for (int i = 0; i < 40; i++) m.Pour(Metal.Place(50, 31), Stuff.Lump * .02f, 2); for (int i = 0; i < 60; i++) m.Run(1 / 60f); Check(d.Volume > was * 1.02f && d.mix[2] > 0 && d.mix[0] >= bronze * .99f, $"new metal can be poured onto an old blade ({(d.Volume / was - 1) * 100:F0}% more)"); d.Build(); Check(d.blade, "and it is still a blade");
        p.Unhand(); int had = Item.All.Count(i => i.kind == "Bronze"); var pick = f.pick; pick.by = p.Arm; p.Arm.held = pick; p.enabled = false; var rock = pick.transform.position; var rb = pick.GetComponent<Rigidbody>(); if (rb) rb.isKinematic = true; var mid = f.RockAt + Vector3.up * .3f; for (int i = 0; i < 12; i++) { pick.transform.position = mid + Vector3.up * (.9f - i * .10f) - Vector3.up * .22f; pick.transform.rotation = Quaternion.identity; yield return null; } int got = Item.All.Count(i => i.kind == "Bronze"); Check(got > had, $"a pickaxe swing breaks ore off ({got - had} pieces)"); Shot("ore", mid); pick.by = null; p.Arm.held = null; p.enabled = true;
    }
}
