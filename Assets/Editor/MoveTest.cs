using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class MoveTest
{
    const string Flag = "MisforgedMoves"; const int Marks = 9;
    static int frame, shot, kind, at, hits, casts, side; static float tell, live, slide, fast, wait, roam; static bool failed, going; static string missed = ""; static string slid, quick; static Enemy e; static RenderTexture rt; static Game g; static Transform[] bones; static Vector3[] was; static readonly Vector3?[] foot = new Vector3?[2]; static readonly List<Vector3> path = new(); static readonly List<(string name, Vector3[] path)> paths = new(); static readonly List<Enemy> idle = new(); static readonly Dictionary<Enemy, Vector3> hand = new(); static readonly Dictionary<Enemy, float> moved = new();

    public static void Film() { GameBuilder.Build(); EditorSceneManager.OpenScene("Assets/Scenes/Courtyard.unity"); var a = System.Environment.GetCommandLineArgs(); SessionState.SetString(Flag, a[System.Array.IndexOf(a, "-shots") + 1]); EditorApplication.EnterPlaymode(); }
    [InitializeOnLoadMethod] static void Resume() { if (SessionState.GetString(Flag, "") != "") EditorApplication.update += Step; }
    static void Check(bool ok, string what) { Debug.Log($"MISFORGED move test: {(ok ? "pass" : "FAIL")} - {what}"); if (!ok) throw new System.Exception("Move test failed: " + what); }

    static void Step()
    {
        if (!EditorApplication.isPlaying || Time.frameCount == frame) return; frame = Time.frameCount; g = Game.Now; if (!g) return;
        try
        {
            var cam = Camera.main; var names = Enemy.Kinds.Keys.ToArray();
            if (!rt)
            {
                Random.InitState(4); Time.captureDeltaTime = 1 / 60f; QualitySettings.SetQualityLevel(0); rt = new RenderTexture(640, 480, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; Application.logMessageReceived += (m, trace, k) => { if (k == LogType.Exception && !trace.Contains("UnityEditor.Search")) failed = true; };
                g.player.enabled = false; g.player.sword.gameObject.SetActive(false); g.player.right.glove.gameObject.SetActive(false); g.player.left.glove.gameObject.SetActive(false); cam.transform.SetPositionAndRotation(new(0, 1.65f, -3), Quaternion.identity); g.rounds.Wounded += _ => { hits++; g.rounds.health = Rounds.Full; }; g.rounds.Cast += (_, s) => { casts++; side = s; }; Spawn(names[0]); return;
            }
            if (kind < names.Length) { if (going) Watch(); else if ((wait -= Time.deltaTime) < 0) Start(); if (kind < names.Length && going && Time.frameCount % 5 == 0) Shoot(names[kind]); return; }
            if (idle.Count == 0) { roam = 0; foreach (var n in names) { var o = Enemy.Make(g.Foe(n), n, g.hot, g.player, null, new Vector3[] { new(idle.Count * 1.5f - 3.75f, 0, 1.2f) }); idle.Add(o); hand[o] = Hand(o); moved[o] = 0; } return; }
            roam += Time.deltaTime; foreach (var o in idle) { moved[o] += (Hand(o) - hand[o]).magnitude; hand[o] = Hand(o); } if (Time.frameCount % 5 == 0) Shoot("idle");
            if (roam < 12) return; foreach (var o in idle) Check(moved[o] > 1.5f, $"{o.name} never stands still: its hands travel {moved[o]:F1} m in {roam:F0} s of waiting"); Check(missed == "", $"every blow can hit a player who stands still {missed}"); Check(!failed, "no errors"); Done(0);
        }
        catch (System.Exception x) { Debug.LogException(x); Done(1); }
    }
    static Vector3 Hand(Enemy o) => o.transform.InverseTransformPoint(o.rig.handR.position);

    static void Spawn(string n)
    {
        if (e) { g.rounds.Done(e); Object.Destroy(e.gameObject); } g.rounds.Alive.Clear(); e = Enemy.Make(g.Foe(n), n, g.hot, g.player, g.rounds, new Vector3[] { new(0, 0, 0) }); var m = e.Moveset[at]; e.held = 99; e.transform.SetPositionAndRotation(new(0, 0, -3 + (m.Casts ? 3.8f : e.Want(m) + .1f)), Quaternion.Euler(0, 180, 0)); g.rounds.Alive.Add(e); var r = e.rig; bones = new[] { r.hips, r.chest, r.head, r.armR, r.foreR, r.handR, r.armL, r.foreL, r.handL, r.shinR, r.footR, r.shinL, r.footL }; wait = .6f;
    }
    static void Start()
    {
        e.held = 0; hits = casts = 0; tell = live = slide = fast = 0; slid = quick = ""; was = null; foot[0] = foot[1] = null; path.Clear(); going = true; e.Do(at);
    }

    static void Watch()
    {
        float dt = Time.deltaTime; var m = e.Moveset[at]; var root = e.transform; if (e.Now == Enemy.State.Winding) tell += dt; if (e.Live || e.Now == Enemy.State.Striking) live += dt;
        if (m.Casts ? e.Now == Enemy.State.Winding : e.Now == Enemy.State.Striking) path.Add(root.InverseTransformPoint(m.Casts ? e.CastHand : e.Reaching.b));
        var now = bones.Select(b => b.position - root.position).ToArray(); if (was != null) for (int i = 0; i < now.Length; i++) { float v = (now[i] - was[i]).magnitude / dt; if (v > fast) { fast = v; quick = bones[i].name; } } was = now;
        if (!e.rig.robe) for (int i = 0; i < 2; i++) { var p = (i == 0 ? e.rig.footR : e.rig.footL).position; if (!e.Planted(i == 0)) { foot[i] = null; continue; } foot[i] ??= p; var d = p - foot[i].Value; d.y = 0; if (d.magnitude > slide) { slide = d.magnitude; slid = e.Now.ToString(); } }
        if (e.Now is Enemy.State.Winding or Enemy.State.Striking or Enemy.State.Recovering && e.Blow == at) return; going = false;

        string who = $"{e.name} {m.name}"; Debug.Log($"MISFORGED moves: {who}: tell {tell:F2} s, live {live:F2} s, feet slide {slide * 100:F1} cm {slid}, fastest joint {fast:F1} m/s {quick}, {hits} hits"); Check(tell >= .45f, $"{who} shows itself for {tell:F2} s"); if (!e.rig.robe) Check(slide < .02f, $"{who} plants its feet ({slide * 100:F1} cm)"); Check(fast < 20, $"{who} moves without jumps ({fast:F0} m/s, {quick})");
        if (m.Casts) Check(casts == 1 && side == m.arm, $"{who} lets one spell go, arm {(m.arm == 0 ? "up" : "out")}"); else if (hits == 0) { missed += who + ", "; Debug.Log($"MISFORGED moves: MISS {who}"); }
        var line = Enumerable.Range(0, Marks).Select(i => path[Mathf.RoundToInt(i * (path.Count - 1f) / (Marks - 1))]).ToArray(); foreach (var (name, other) in paths) { float apart = line.Select((p, i) => (p - other[i]).magnitude).Average(); Check(apart > .08f, $"{who} looks different from {name} ({apart * 100:F0} cm apart)"); } paths.Add((m.name, line));
        var names = Enemy.Kinds.Keys.ToArray(); if (++at >= e.Moveset.Length) { at = 0; paths.Clear(); kind++; } if (kind < names.Length) Spawn(names[kind]); else { g.rounds.Done(e); Object.Destroy(e.gameObject); g.rounds.Alive.Clear(); }
    }

    static void Shoot(string name)
    {
        var cam = Camera.main; var (q0, r0) = (cam.transform.position, cam.transform.rotation); string dir = SessionState.GetString(Flag, ""); void View(string way, Vector3 p, Vector3 look) { cam.transform.SetPositionAndRotation(p, Quaternion.LookRotation(look - p)); cam.targetTexture = rt; cam.Render(); WorldBuilder.Snap(rt, dir, $"move_{way}_{shot:00000}_{name}"); cam.targetTexture = null; }
        if (name == "idle") View("wide", new(0, 1.9f, -3.6f), new(0, .8f, 1.2f)); else { var mid = e.transform.position; View("side", mid + new Vector3(-2.6f, 1.2f, -.5f), mid + new Vector3(0, .9f, -.5f)); View("front", mid + new Vector3(.3f, 1.45f, -2.5f), mid + Vector3.up * .95f); } shot++; cam.transform.SetPositionAndRotation(q0, r0);
    }
    static void Done(int code) { EditorApplication.update -= Step; SessionState.EraseString(Flag); if (Application.isBatchMode) EditorApplication.Exit(code); else EditorApplication.ExitPlaymode(); }
}
