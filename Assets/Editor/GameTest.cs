using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

/// Checks sword weight and cutting, then plays the real game with a pretend mouse and keyboard and takes pictures.
public static class GameTest
{
    static void Check(bool ok, string what) { Debug.Log($"MISFORGED game test: {(ok ? "pass" : "FAIL")} - {what}"); if (!ok) throw new System.Exception("Game test failed: " + what); }

    [MenuItem("Misforged/Test Sword and Cutting")]
    public static void Run()
    {
        GameBuilder.Build(); EditorSceneManager.OpenScene("Assets/Scenes/Courtyard.unity"); var game = Resources.Load<Game>("Game");
        var bar = new GameObject("bar").AddComponent<Rigidbody>(); Sword.Weigh(bar, Enumerable.Range(0, 10).Select(i => (new Vector3(0, (i + .5f) * .1f, 0), new Vector3(.04f, .1f, .005f), .2f))); float end = bar.inertiaTensor.z + bar.mass * bar.centerOfMass.sqrMagnitude;
        Check(Mathf.Abs(bar.mass - 2) < .001f && Mathf.Abs(bar.centerOfMass.y - .5f) < .001f && Mathf.Abs(end / (2f / 3) - 1) < .01f, $"a 2 kg, 1 m bar balances at its middle and resists swinging by {end:F3}, textbook 0.667"); Object.DestroyImmediate(bar.gameObject);

        var mesh = Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).First(m => m.name == "TrainingDummy").sharedMesh; float Area(Mesh m) { var v = m.vertices; var t = m.GetTriangles(0); float s = 0; for (int i = 0; i < t.Length; i += 3) s += Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]).magnitude / 2; return s; }
        Cuttable Fresh() { foreach (var o in Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None)) if (o.name == "Cut piece") Object.DestroyImmediate(o.gameObject); var g = new GameObject("dummy"); g.AddComponent<MeshFilter>().sharedMesh = mesh; g.AddComponent<MeshRenderer>().sharedMaterial = game.swordMat; var c = Game.Dummy(g, game.hot); if (g.GetComponent<MeshRenderer>().sharedMaterials.Length < 2) c.Setup(); return c; }
        // a downward chop through the right arm, blade pointing forward, over a number of frames
        Cuttable.Hit Chop(Cuttable c, float x, int frames, float speed, Vector3 edge, float reach = .3f) { const float far = .5f; float dt = far / speed / frames; for (int i = 0; i < frames; i++) { Vector3 H(int k) => new(x, 1.6f - far * k / frames, -.6f); Vector3 T(int k) => new(x, 1.6f - far * k / frames, reach); var hit = c.Strike(H(i), T(i), H(i + 1), T(i + 1), edge, dt); if (hit != Cuttable.Hit.None) return hit; } return Cuttable.Hit.None; }
        Mesh Fell() => Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Where(o => o.name == "Cut piece").Select(o => o.GetComponent<MeshFilter>().sharedMesh).FirstOrDefault();

        foreach (int frames in new[] { 1, 5, 40 })
        {
            var d = Fresh(); Check(Chop(d, .33f, frames, 6, Vector3.up) == Cuttable.Hit.Cut && Fell(), $"a good chop takes the arm off in {frames} frame(s)"); var left = d.GetComponent<MeshFilter>().sharedMesh; float a = Area(mesh), b = Area(left), f = Area(Fell());
            Check(Mathf.Abs(b + f - a) < a * .002f && f > .02f && f < a * .3f, $"nothing is lost: {a:F3} m2 before, {b:F3} standing and {f:F3} fallen"); Check(left.GetTriangles(1).Length > 0 && Fell().GetTriangles(1).Length > 0, "both ends of the cut are closed and glowing");
            Check(left.vertices.Max(v => v.x) < .37f && left.vertices.Min(v => v.x) < -.45f && left.vertices.Max(v => v.y) > 1.8f, "the other arm and the head are untouched"); Check(Chop(d, .28f, 5, 6, Vector3.up) == Cuttable.Hit.Cut, "the stump can be cut again"); Object.DestroyImmediate(d.gameObject);
        }
        var e = Fresh(); Check(Chop(e, .33f, 5, 6, Vector3.up, -.2f) == Cuttable.Hit.None, "a swing that stops short misses"); Check(Chop(e, .33f, 20, 1, Vector3.up) == Cuttable.Hit.Bash, "a slow push only bashes"); Check(Chop(e, .33f, 5, 6, Vector3.right) == Cuttable.Hit.Bash, "the flat of the blade only bashes"); Check(!Fell(), "bashing cuts nothing off");
        Check(Chop(e, -.33f, 5, 6, Vector3.up) == Cuttable.Hit.Cut, "the left arm comes off too"); var h0 = new Vector3(.8f, 1.6f, -.5f); var side = Vector3.left * 1.6f; Check(e.Strike(h0, h0 + Vector3.forward * .8f, h0 + side, h0 + side + Vector3.forward * .8f, Vector3.right, .2f) == Cuttable.Hit.Cut && e.GetComponent<MeshFilter>().sharedMesh.vertices.Max(v => v.y) < 1.75f, "a level swing takes the head off"); Fresh();
        foreach (float x in new[] { -30f, 0, 75f }) { var q = Quaternion.Euler(x, 40, 20); Check(Vector3.Angle(Gauntlet.ForSword(q) * Vector3.left, q * Vector3.up) < .1f && Vector3.Angle(Gauntlet.ForSword(q) * Vector3.forward, q * Vector3.right) < .1f, "the blade leaves on the thumb side with the knuckles behind the edge"); }
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
    }

    // ---- the real game, played by a pretend mouse and keyboard. Run with -play so Unity doesn't quit at once.
    const string Flag = "MisforgedPlay";
    public static void Play()
    {
        GameBuilder.Build(); EditorSceneManager.OpenScene("Assets/Scenes/Courtyard.unity"); var a = System.Environment.GetCommandLineArgs(); SessionState.SetString(Flag, a[System.Array.IndexOf(a, "-shots") + 1]); EditorApplication.EnterPlaymode();
    }

    [InitializeOnLoadMethod]
    static void Resume() { if (SessionState.GetString(Flag, "") != "") EditorApplication.update += Step; }

    static int frame, shot, cuts, bashes; static Mouse mouse; static Keyboard keys; static RenderTexture rt; static Player me; static float began, lag; static bool failed;
    static void Step()
    {
        if (!EditorApplication.isPlaying || Time.frameCount == frame) return; frame = Time.frameCount; string dir = SessionState.GetString(Flag, "");
        try
        {
            if (!me)
            {
                me = Object.FindFirstObjectByType<Player>(); if (!me) { if (Time.realtimeSinceStartup > 600) throw new System.Exception("the game never started"); return; }
                Application.logMessageReceived += (m, _, t) => { if (t == LogType.Exception || t == LogType.Error && m.Contains("Assets/Scripts")) failed = true; };
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                mouse = InputSystem.AddDevice<Mouse>(); keys = InputSystem.AddDevice<Keyboard>(); mouse.MakeCurrent(); keys.MakeCurrent(); Time.captureDeltaTime = 1 / 72f; QualitySettings.SetQualityLevel(0); rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
                me.sword.Struck += h => { if (h == Cuttable.Hit.Cut) cuts++; else bashes++; }; began = Time.time; Cursor.lockState = CursorLockMode.Locked; return;
            }
            float t = Time.time - began; var dummy = Cuttable.All[0]; var cam = Camera.main.transform; Vector2 drag = default; bool press = false; Key[] held = { };
            var to = dummy.transform.position - me.transform.position; to.y = 0; var stand = dummy.transform.position + dummy.transform.TransformDirection(Vector3.back) * .95f - me.transform.position; stand.y = 0; void Face(Vector3 way) { float turn = Mathf.DeltaAngle(cam.eulerAngles.y, Quaternion.LookRotation(way).eulerAngles.y); drag.x = Mathf.Clamp(turn, -6, 6) / me.look; }
            if (t < 6 && stand.magnitude > .12f) { Face(stand); if (Mathf.Abs(Mathf.DeltaAngle(cam.eulerAngles.y, Quaternion.LookRotation(stand).eulerAngles.y)) < 12) held = new[] { UnityEngine.InputSystem.Key.W }; }
            else if (t < 7) Face(to);
            else
            {   // slashes: up and to one side, then hard across, again and again, each from a new side
                float s = (t - 7) % 1.5f; int n = (int)((t - 7) / 1.5f); press = s is > .05f and < 1f; Vector2 from = (n % 3) switch { 0 => new(1, .9f), 1 => new(-1, .9f), _ => new(1, .35f) }, end = (n % 3) switch { 0 => new(-.6f, -.8f), 1 => new(.6f, -.8f), _ => new(-1, .3f) };
                if (press) drag = Vector2.ClampMagnitude((s < .55f ? from : end) - me.Aim, s < .55f ? .05f : .16f) / me.swing;
            }
            InputSystem.QueueStateEvent(mouse, new MouseState { delta = drag }.WithButton(MouseButton.Left, press)); InputSystem.QueueStateEvent(keys, new KeyboardState(held));
            lag = Mathf.Max(lag, (me.sword.Body.position + me.sword.Body.rotation * Sword.Grip - (me.right.transform.position + me.right.transform.rotation * Gauntlet.Palm)).magnitude);
            if (t is > 5.5f and < 6 && shot == 0 || t > 7 && shot < 60 && Time.frameCount % 6 == 0) { var c = Camera.main; c.targetTexture = rt; c.Render(); WorldBuilder.Snap(rt, dir, $"play_{shot++:00}"); c.targetTexture = null; }
            if (t < 13.5f) return;
            Debug.Log($"MISFORGED play: {cuts} cuts, {bashes} bashes, grip strayed at most {lag * 100:F1} cm, player at {me.transform.position}"); Check(cuts >= 2, "mouse slashes cut the dummy in the real game"); Check(lag < .15f, "the sword never leaves the hand"); Check(!failed, "no errors while playing"); Done(0);
        }
        catch (System.Exception x) { Debug.LogException(x); Done(1); }
    }
    static void Done(int code) { EditorApplication.update -= Step; SessionState.EraseString(Flag); if (Application.isBatchMode) EditorApplication.Exit(code); else EditorApplication.ExitPlaymode(); }
}
