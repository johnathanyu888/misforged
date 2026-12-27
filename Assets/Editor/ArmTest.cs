using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

public static class ArmTest
{
    class Seen { public float strain, jump; public Vector2 bend; public string at = "", leapt = ""; }
    static readonly Dictionary<string, Seen> all = new(); static readonly Vector3[] was = new Vector3[2], hands = new Vector3[2]; static readonly bool[] had = new bool[2];
    public static bool Watch(string phase)
    {
        var p = Game.Now.player; var cam = Camera.main.transform; bool bad = false; if (!all.TryGetValue(phase, out var s)) all[phase] = s = new(); for (int i = 0; i < 2; i++)
        {
            var h = i == 0 ? p.left : p.right; if (!h.Posed || h.Hurting) { had[i] = false; continue; } var t = h.glove.transform; var d = Hand.Wrist(t.position - h.elbow, t.rotation, h.left); float k = Hand.Strain(d); if (k > s.strain) { bad = k > 1.02f; s.strain = k; s.bend = d; s.at = (h.left ? "left " : "right ") + Time.time.ToString("F2"); }
            var e = cam.InverseTransformPoint(h.elbow); var hand = cam.InverseTransformPoint(t.position); if (had[i]) { float moved = (e - was[i]).magnitude - (hand - hands[i]).magnitude * 1.3f; if (moved > s.jump) { s.jump = moved; s.leapt = (h.left ? "left " : "right ") + Time.time.ToString("F2"); } } was[i] = e; hands[i] = hand; had[i] = true;
        }
        return bad;
    }
    public static void Skip() => had[0] = had[1] = false;
    public static bool Report(float strain = 1.05f, float jump = .05f)
    {
        bool ok = true; foreach (var (n, s) in all.Select(x => (x.Key, x.Value))) { bool good = s.strain <= strain && s.jump <= jump; ok &= good; Debug.Log($"MISFORGED arms: {(good ? "pass" : "FAIL")} - {n}: wrist at {s.strain:P0} of its limit (sideways {s.bend.x:F0}, up/down {s.bend.y:F0}, {s.at}), elbow moves {s.jump * 100:F0} cm a frame at most ({s.leapt})"); } return ok;
    }

    const string Flag = "MisforgedArms"; static int frame, shot; static Mouse mouse; static Keyboard keys; static RenderTexture rt; static IEnumerator play; static bool failed, press; static Key[] held = { }; static Vector2 drag; static string phase = "standing", dir;
    public static void Film() { GameBuilder.Build(); EditorSceneManager.OpenScene("Assets/Scenes/Courtyard.unity"); var a = System.Environment.GetCommandLineArgs(); SessionState.SetString(Flag, a[System.Array.IndexOf(a, "-shots") + 1]); EditorApplication.EnterPlaymode(); }
    [InitializeOnLoadMethod] static void Resume() { if (SessionState.GetString(Flag, "") != "") EditorApplication.update += Step; }
    static void Step()
    {
        if (!EditorApplication.isPlaying || Time.frameCount == frame) return; frame = Time.frameCount; if (!Game.Now) return;
        try
        {
            if (play == null)
            {
                dir = SessionState.GetString(Flag, ""); Application.logMessageReceived += (m, t, k) => { if (k == LogType.Exception && !t.Contains("UnityEditor.Search")) failed = true; }; InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                mouse = InputSystem.AddDevice<Mouse>(); keys = InputSystem.AddDevice<Keyboard>(); mouse.MakeCurrent(); keys.MakeCurrent(); Time.captureDeltaTime = 1 / 72f; QualitySettings.SetQualityLevel(0); rt = new RenderTexture(640, 480, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; play = Story();
            }
            if (Time.frameCount > 20 && Watch(phase)) Shot("worst"); if (Time.frameCount % 12 == 0) Shot("arm"); bool more = play.MoveNext(); InputSystem.QueueStateEvent(mouse, new MouseState { delta = drag }.WithButton(MouseButton.Left, press)); InputSystem.QueueStateEvent(keys, new KeyboardState(held)); drag = default; if (more) return; bool ok = Report(); Done(ok && !failed ? 0 : 1);
        }
        catch (System.Exception x) { Debug.LogException(x); Done(1); }
    }
    static void Done(int code) { EditorApplication.update -= Step; SessionState.EraseString(Flag); if (Application.isBatchMode) EditorApplication.Exit(code); else EditorApplication.ExitPlaymode(); }
    static void Shot(string kind)
    {
        var c = Camera.main; var t = c.transform; var (q, r) = (t.position, t.rotation); var flat = Quaternion.Euler(0, r.eulerAngles.y, 0); void Take(string v) { c.targetTexture = rt; c.Render(); WorldBuilder.Snap(rt, dir, $"{kind}_{shot:0000}_{v}_{phase.Replace(' ', '_')}"); c.targetTexture = null; }
        Take("eye"); t.position = q + flat * new Vector3(1.0f, .1f, .75f); t.rotation = Quaternion.LookRotation(q + flat * new Vector3(.05f, -.3f, .3f) - t.position); Take("side"); t.SetPositionAndRotation(q, r); shot++;
    }
    static IEnumerator Wait(float s, System.Action each = null) { for (float t = 0; t < s; t += Time.deltaTime) { each?.Invoke(); yield return null; } }
    static IEnumerator Tap(Key k) { held = new[] { k }; yield return null; yield return null; held = new Key[0]; }

    static IEnumerator Story()
    {
        var g = Game.Now; var p = g.player; var stack = new Stack<IEnumerator>(); stack.Push(Acts(g, p)); while (stack.Count > 0) { var top = stack.Peek(); if (!top.MoveNext()) { stack.Pop(); continue; } if (top.Current is IEnumerator inner) { stack.Push(inner); continue; } yield return null; }
    }
    static IEnumerator Acts(Game g, Player p)
    {
        if (g.tutor.Running) g.tutor.Skip(); p.transform.position = new(0, 0, -3); Physics.SyncTransforms(); press = true; yield return Wait(.1f); press = false; yield return Wait(.5f);
        phase = "looking around"; yield return Wait(1, () => drag.y = -9); yield return Wait(1.8f, () => drag.y = 9); yield return Wait(.8f, () => drag.y = -9); yield return Wait(1, () => drag.x = 14);
        Vector2[] spots = { new(1, .9f), new(-.8f, -.9f), new(-1, .9f), new(.8f, -.9f), new(1, 0), new(-1, 0), new(0, 1), new(0, -1), new(-1, -1), new(1, 1), new(.3f, .5f) };
        phase = "slashing"; press = true; foreach (var to in spots) { yield return Wait(.32f, () => drag = Vector2.ClampMagnitude((to - p.Aim) / p.swing, 60)); } press = false; yield return Wait(.6f);
        phase = "throwing"; held = new[] { Key.T }; yield return Wait(.9f); held = new Key[0]; yield return Wait(1.4f); phase = "calling back"; yield return Tap(Key.T); yield return Wait(1.6f);
        phase = "spells"; g.magic.charge = 1; yield return Tap(Key.Digit1); yield return Wait(1.2f); yield return Tap(Key.Digit3); yield return Wait(1.2f); phase = "imbuing"; yield return Tap(Key.R); yield return Wait(2.6f); phase = "throwing a spell"; yield return Tap(Key.Digit2); yield return Wait(1.2f); yield return Tap(Key.G); yield return Wait(1);
        phase = "sheathing"; yield return Tap(Key.F); yield return Wait(1); yield return Tap(Key.F); yield return Wait(1);
        phase = "holding tools"; p.transform.position = new(5.75f, 0, 2); Physics.SyncTransforms(); Skip(); foreach (var i in new[] { g.forge.hammer, g.forge.knife, g.forge.pick, g.forge.tongs, g.forge.box }) { var h = i == g.forge.box || i == g.forge.tongs ? p.Off : p.Arm; if (h == p.Arm) p.Unhand(); i.Take(h); yield return Wait(.8f); phase = "holding the " + i.kind; yield return Wait(.6f, () => drag.y = -5); yield return Wait(.6f, () => drag.y = 5); h.held = null; i.Home(); i.by = null; }
    }
}
