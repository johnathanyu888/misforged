using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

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
        Hit Chop(Cuttable c, float x, int frames, float speed, Vector3 edge, float reach = .3f) { const float far = .5f; float dt = far / speed / frames; for (int i = 0; i < frames; i++) { Vector3 H(int k) => new(x, 1.6f - far * k / frames, -.6f); Vector3 T(int k) => new(x, 1.6f - far * k / frames, reach); var hit = c.Strike(H(i), T(i), H(i + 1), T(i + 1), edge, dt); if (hit != Hit.None) return hit; } return Hit.None; }
        Mesh Fell() => Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Where(o => o.name == "Cut piece").Select(o => o.GetComponent<MeshFilter>().sharedMesh).FirstOrDefault();

        foreach (int frames in new[] { 1, 5, 40 })
        {
            var d = Fresh(); Check(Chop(d, .33f, frames, 6, Vector3.up) == Hit.Cut && Fell(), $"a good chop takes the arm off in {frames} frame(s)"); var left = d.GetComponent<MeshFilter>().sharedMesh; float a = Area(mesh), b = Area(left), f = Area(Fell());
            Check(Mathf.Abs(b + f - a) < a * .002f && f > .02f && f < a * .3f, $"nothing is lost: {a:F3} m2 before, {b:F3} standing and {f:F3} fallen"); Check(left.GetTriangles(1).Length > 0 && Fell().GetTriangles(1).Length > 0, "both ends of the cut are closed and glowing");
            Check(left.vertices.Max(v => v.x) < .37f && left.vertices.Min(v => v.x) < -.45f && left.vertices.Max(v => v.y) > 1.8f, "the other arm and the head are untouched"); Check(Chop(d, .28f, 5, 6, Vector3.up) == Hit.Cut, "the stump can be cut again"); Object.DestroyImmediate(d.gameObject);
        }
        var e = Fresh(); Check(Chop(e, .33f, 5, 6, Vector3.up, -.2f) == Hit.None, "a swing that stops short misses"); Check(Chop(e, .33f, 20, 1, Vector3.up) == Hit.Bash, "a slow push only bashes"); Check(Chop(e, .33f, 5, 6, Vector3.right) == Hit.Bash, "the flat of the blade only bashes"); Check(!Fell(), "bashing cuts nothing off"); var mid = Fresh(); var low = new Vector3(.6f, 1.05f, -.5f); var over = Vector3.left * .6f; Check(mid.Strike(low, low + Vector3.forward * .8f, low + over, low + over + Vector3.forward * .8f, Vector3.right, .1f) == Hit.Gash, "the body stops a good slash"); var wound = mid.transform.Find("Gash"); Check(wound && wound.GetComponent<MeshFilter>().sharedMesh.vertexCount > 20 && wound.GetComponent<MeshFilter>().sharedMesh.bounds.size.y < .1f, "and is left with a gash where the blade went in"); Check(!Fell(), "but nothing falls off"); Object.DestroyImmediate(mid.gameObject);
        Check(Chop(e, -.33f, 5, 6, Vector3.up) == Hit.Cut, "the left arm comes off too"); var h0 = new Vector3(.8f, 1.6f, -.5f); var side = Vector3.left * 1.6f; Check(e.Strike(h0, h0 + Vector3.forward * .8f, h0 + side, h0 + side + Vector3.forward * .8f, Vector3.right, .2f) == Hit.Cut && e.GetComponent<MeshFilter>().sharedMesh.vertices.Max(v => v.y) < 1.75f, "a level swing takes the head off"); Fresh();
        foreach (float x in new[] { -30f, 0, 75f }) { var q = Quaternion.Euler(x, 40, 20); var hand = Gauntlet.ForSword(q); Check(Quaternion.Angle(Gauntlet.ToSword(hand), q) < .1f && Vector3.Angle(hand * Vector3.left, q * Vector3.up) < 45 && Vector3.Angle(hand * Vector3.forward, q * Vector3.right) < 45, "the blade leaves on the thumb side with the knuckles behind the edge"); }
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
    }

    public static void Quick() { Run(); PlayerBodyTest.Run(); }

    public static void Map()
    {
        GameBuilder.Build(); EditorSceneManager.OpenScene("Assets/Scenes/Courtyard.unity"); var a = System.Environment.GetCommandLineArgs(); var cam = Camera.main; cam.orthographic = true; cam.orthographicSize = 11; cam.nearClipPlane = .01f; cam.farClipPlane = 20; cam.transform.SetPositionAndRotation(new(0, 2.2f, 0), Quaternion.Euler(90, 0, 0)); var rt = new RenderTexture(1100, 1100, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt;
        cam.Render(); WorldBuilder.Snap(rt, a[System.Array.IndexOf(a, "-shots") + 1], "map_0"); var g = new GameObject("w"); var m = Object.Instantiate(Resources.Load<Game>("Game").walls); m.colors = Enumerable.Repeat(new Color(1, .05f, .05f, 1), m.vertexCount).ToArray(); g.transform.position = Vector3.up * .02f; g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterial = Resources.Load<Game>("Game").hot; cam.Render(); WorldBuilder.Snap(rt, a[System.Array.IndexOf(a, "-shots") + 1], "map_1");
    }

    public static void Grip()
    {
        GameBuilder.Build(); EditorSceneManager.OpenScene("Assets/Scenes/Courtyard.unity"); var game = Resources.Load<Game>("Game"); var at = new Vector3(0, 1.5f, 0); var hand = Gauntlet.Make(game.gauntlet, game.gauntletMat, game.skin, false);
        var s = new GameObject("s"); s.AddComponent<MeshFilter>().sharedMesh = game.sword; s.AddComponent<MeshRenderer>().sharedMaterial = game.swordMat; s.transform.position = at - Sword.Grip; hand.Grip(at, Quaternion.identity); hand.Forearm(at + new Vector3(-.3f, -.25f, 0));
        var a = System.Environment.GetCommandLineArgs(); var cam = Camera.main; cam.fieldOfView = 30; cam.nearClipPlane = .02f; var rt = new RenderTexture(640, 640, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt; int n = 0;
        foreach (var from in new[] { new Vector3(1, .1f, 0), new(-1, .3f, .4f), new(0, .1f, 1), new(0, .1f, -1), new(-.8f, .45f, -.25f), new(-1, .12f, -.05f) }) { cam.transform.position = at + from.normalized * .75f; cam.transform.LookAt(at); cam.Render(); WorldBuilder.Snap(rt, a[System.Array.IndexOf(a, "-shots") + 1], "grip_" + n++); }
    }

    const string Flag = "MisforgedPlay";
    public static void Play()
    {
        GameBuilder.Build(); EditorSceneManager.OpenScene("Assets/Scenes/Courtyard.unity"); var a = System.Environment.GetCommandLineArgs(); SessionState.SetString(Flag, a[System.Array.IndexOf(a, "-shots") + 1]); EditorApplication.EnterPlaymode();
    }

    [InitializeOnLoadMethod]
    static void Resume() { if (SessionState.GetString(Flag, "") != "") EditorApplication.update += Step; }

    static int frame, shot, cuts, bashes, gashes; static Mouse mouse; static Keyboard keys; static RenderTexture rt; static Player me; static float began, lag, spun, bent; static Quaternion wristWas, goalWas = Quaternion.identity; static Vector3 elbowWas; static string spunAt = ""; static bool failed, passed;
    static void Step()
    {
        if (!EditorApplication.isPlaying || Time.frameCount == frame) return; frame = Time.frameCount; string dir = SessionState.GetString(Flag, "");
        try
        {
            if (!me)
            {
                me = Object.FindFirstObjectByType<Player>(); if (!me) { if (Time.realtimeSinceStartup > 600) throw new System.Exception("the game never started"); return; }
                Application.logMessageReceived += (m, trace, t) => { if (t == LogType.Exception && !trace.Contains("UnityEditor.Search") || t == LogType.Error && (m + trace).Contains("Assets/Scripts")) failed = true; };
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                mouse = InputSystem.AddDevice<Mouse>(); keys = InputSystem.AddDevice<Keyboard>(); mouse.MakeCurrent(); keys.MakeCurrent(); Time.captureDeltaTime = 1 / 72f; QualitySettings.SetQualityLevel(0); rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
                me.sword.Struck += (h, _, _) => { if (h == Hit.Cut) cuts++; else bashes++; if (h == Hit.Gash) gashes++; }; began = Time.time; return;
            }
            float t = Time.time - began; var dummy = Hittable.All.OfType<Cuttable>().First(); var cam = Camera.main.transform; Vector2 drag = default; bool press = false; Key[] held = { };
            var to = dummy.transform.position - me.transform.position; to.y = 0; var stand = dummy.transform.position + dummy.transform.TransformDirection(Vector3.back) * 1.05f - me.transform.position; stand.y = 0; var round = dummy.transform.position + dummy.transform.TransformDirection(Vector3.left) * 1.3f - me.transform.position; round.y = 0; if (!passed && t < 6) { if (round.magnitude < .2f) passed = true; else stand = round; }
            void Face(Vector3 way) { float turn = Mathf.DeltaAngle(cam.eulerAngles.y, Quaternion.LookRotation(way).eulerAngles.y); drag.x = Mathf.Clamp(turn * .07f, -2.2f, 2.2f) / me.look; }
            if (t < .2f) press = true;
            else if (t < 6 && stand.magnitude > .12f) { Face(stand); if (Mathf.Abs(Mathf.DeltaAngle(cam.eulerAngles.y, Quaternion.LookRotation(stand).eulerAngles.y)) < 12) held = new[] { UnityEngine.InputSystem.Key.W }; }
            else if (t > 13.5f) { var goal = GameObject.Find("ForgingSlab").transform.position - me.transform.position; goal.y = 0; Face(goal); held = new[] { UnityEngine.InputSystem.Key.W }; }
            else if (t < 7) { Face(to); if (cuts + bashes > 0) throw new System.Exception("walking or looking around hit something"); }
            else
            {
                float s = (t - 7) % 1.5f; int n = (int)((t - 7) / 1.5f); press = s is > .05f and < 1f; Vector2 from = (n % 3) switch { 0 => new(1, .9f), 1 => new(-1, .9f), _ => new(1, .35f) }, end = (n % 3) switch { 0 => new(-.6f, -.8f), 1 => new(.6f, -.8f), _ => new(-1, .3f) };
                var goal = s < .5f ? Vector2.Lerp(new(.3f, .55f), from, Mathf.SmoothStep(0, 1, (s - .05f) / .4f)) : Vector2.Lerp(from, end, Mathf.SmoothStep(0, 1, (s - .5f) / .24f)); if (press) drag = (goal - me.Aim) / me.swing;
            }
            InputSystem.QueueStateEvent(mouse, new MouseState { delta = drag }.WithButton(MouseButton.Left, press)); InputSystem.QueueStateEvent(keys, new KeyboardState(held));
            lag = Mathf.Max(lag, (me.sword.Drawn.Item1 + me.sword.Drawn.Item2 * Sword.Grip - (me.right.glove.transform.position + me.right.glove.transform.rotation * Gauntlet.Palm)).magnitude);
            { var q = Quaternion.Inverse(cam.rotation) * me.sword.Drawn.Item2; var e = cam.InverseTransformPoint(me.right.elbow); if (t > 7.2f && t < 13.4f) { float turned = Quaternion.Angle(q, Quaternion.FromToRotation(wristWas * Vector3.up, q * Vector3.up) * wristWas), moved = (e - elbowWas).magnitude; var g = Quaternion.Inverse(cam.rotation) * Gauntlet.ToSword(me.right.turn, false); float aimed = Quaternion.Angle(g, Quaternion.FromToRotation(goalWas * Vector3.up, g * Vector3.up) * goalWas); if (turned > 14) Debug.Log($"MISFORGED twist: {t:F2}s drawn {turned:F1} hand {aimed:F1} slack {me.sword.Slack:F2} lodged {me.sword.Lodged}"); if (turned > spun) { spun = turned; spunAt = $"{t:F2}s"; } goalWas = g; bent = Mathf.Max(bent, moved); } wristWas = q; elbowWas = e; }
            if (Time.frameCount % 2 == 0) { var c = Camera.main; c.targetTexture = rt; c.Render(); WorldBuilder.Snap(rt, dir, $"play_{shot++:000}"); c.targetTexture = null; }
            if (t < 17.5f) return;
            Walls(dummy);
            Debug.Log($"MISFORGED arm: the wrist twisted around the blade at most {spun:F1} degrees in one frame at {spunAt}, elbow moved at most {bent * 100:F1} cm in one frame");
            Debug.Log($"MISFORGED play: {cuts} cuts, {bashes} stopped, {gashes} of them gashes, the drawn grip strayed at most {lag * 100:F1} cm, player at {me.transform.position}"); Check(cuts >= 2, "mouse slashes cut the dummy in the real game"); Check(gashes >= 1, "a slash the body stops leaves a gash"); Check(lag < .01f, "the sword never leaves the hand"); Check(spun < 15, "the wrist never flips between swings"); Check(Time.timeScale == 1 && Camera.main.fieldOfView > 59, "time and view are back to normal after the hits"); Check(!failed, "no errors while playing"); Done(0);
        }
        catch (System.Exception x) { Debug.LogException(x); Done(1); }
    }
    static void Walls(Cuttable dummy)
    {
        var feet = me.GetComponent<CharacterController>(); void Put(Vector3 at) { feet.enabled = false; me.transform.position = at; feet.enabled = true; }
        bool Clear() => !Physics.CheckCapsule(me.transform.position + Vector3.up * .4f, me.transform.position + Vector3.up * 1.4f, .27f, 1 << Sword.Stops); int stopped = 0;
        foreach (var name in new[] { "ForgingSlab", "WaterBarrel", "SwordRack", "Bell", "TrainingDummy" })
        {
            var thing = GameObject.Find(name); var at = name == "TrainingDummy" ? thing.transform.position : thing.GetComponent<Renderer>().bounds.center; at.y = 0; var way = at.normalized; Put(at - way * 2.2f); if (!Clear()) Debug.Log($"MISFORGED walls: the test starts inside something near {name}");
            float near = 9; for (int i = 0; i < 200; i++) { me.Step(way * .03f); near = Mathf.Min(near, (me.transform.position - at).magnitude); } Debug.Log($"MISFORGED walls: got within {near:F2} m of the middle of {name}"); Check(near > .4f && Clear(), $"you can't walk through the {name}");
        }
        for (int a = 0; a < 360; a += 15) { Put(new(0, 0, -3)); var way = Quaternion.Euler(0, a, 0) * Vector3.forward; for (int i = 0; i < 500; i++) me.Step(way * .03f); Check(Clear() && Mathf.Abs(me.transform.position.y) < .001f, $"walking {a} degrees never ends inside a wall"); var p = me.transform.position; if (new Vector2(p.x, p.z).magnitude < 9.1f) stopped++; }
        Debug.Log($"MISFORGED walls: {stopped} of 24 ways are blocked before the edge of the yard"); Put(new(0, 0, -3)); for (int i = 0; i < 60; i++) me.Step(Vector3.forward * .03f); Check(me.transform.position.z > -1.3f, "the open yard is free to walk");
    }
    static void Done(int code) { EditorApplication.update -= Step; SessionState.EraseString(Flag); if (Application.isBatchMode) EditorApplication.Exit(code); else EditorApplication.ExitPlaymode(); }
}
