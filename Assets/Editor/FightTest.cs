using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class FightTest
{
    static void Check(bool ok, string what) { Debug.Log($"MISFORGED fight test: {(ok ? "pass" : "FAIL")} - {what}"); if (!ok) throw new System.Exception("Fight test failed: " + what); }

    public static void Routes()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Courtyard.unity"); foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) if (r.sharedMaterials.Any(m => m && new[] { "Masonry", "Stone", "Scan", "Wood", "Metal", "Bark", "Gear" }.Contains(m.name))) r.gameObject.AddComponent<MeshCollider>(); Physics.SyncTransforms(); bool all = true;
        foreach (var w in Rounds.Ways) for (int i = 1; i < w.Length; i++) foreach (float x in new[] { -.6f, 0, .6f }) { Vector3 a = w[i - 1] + new Vector3(x, 1, 0), b = w[i] + new Vector3(x, 1, 0); if (Physics.SphereCast(a, .22f, b - a, out var hit, (b - a).magnitude)) { all = false; Debug.Log($"MISFORGED route from {w[i - 1]} to {w[i]} at {x} is blocked at {hit.point} by {hit.collider.name}"); } if (Physics.Raycast(b, Vector3.down, out var f, 5)) Debug.Log($"MISFORGED route floor at {w[i]} is {f.point.y:F2}"); }
        Check(all, "both ways in are clear");
    }

    const string Flag = "MisforgedFight";
    public static void Film() { GameBuilder.Build(); EditorSceneManager.OpenScene("Assets/Scenes/Courtyard.unity"); var a = System.Environment.GetCommandLineArgs(); SessionState.SetString(Flag, a[System.Array.IndexOf(a, "-shots") + 1]); EditorApplication.EnterPlaymode(); }
    [InitializeOnLoadMethod] static void Resume() { if (SessionState.GetString(Flag, "") != "") EditorApplication.update += Step; }

    static int frame, shot, hurt, parts; static RenderTexture rt; static bool failed, began, parried; static float start; static readonly HashSet<string> seen = new(); static float worst; static int dead;
    static void Step()
    {
        if (!EditorApplication.isPlaying || Time.frameCount == frame) return; frame = Time.frameCount; var g = Game.Now; if (!g) return;
        try
        {
            if (!began)
            {
                began = true; Time.captureDeltaTime = 1 / 72f; QualitySettings.SetQualityLevel(0); start = Time.time; rt = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
                Application.logMessageReceived += (m, trace, t) => { if (t == LogType.Exception && !trace.Contains("UnityEditor.Search")) failed = true; }; g.rounds.Wounded += _ => { hurt++; landed.Add(g.rounds.Alive.First(e => e && e.Alive).name); g.rounds.health = Rounds.Full; }; g.rounds.Swung += e => { swings++; Debug.Log($"MISFORGED fight: {e.name} swings {e.Blow} from {Vector3.ProjectOnPlane(e.transform.position - g.player.Head, Vector3.up).magnitude:F2} m, weapon {e.Blades:F2} m"); }; g.player.enabled = false; g.player.sword.gameObject.SetActive(false); g.player.right.glove.gameObject.SetActive(false); g.player.left.glove.gameObject.SetActive(false); g.rounds.Dropped += (_, _) => dead++; return;
            }
            float t = Time.time - start; var cam = Camera.main; var kinds = Enemy.Kinds.Keys.ToArray(); var alive = g.rounds.Alive;
            int turn = (int)(t / 5.8f); float s = t - turn * 5.8f; if (turn >= kinds.Length) { Finish(); return; }
            if (seen.Add(kinds[turn])) { foreach (var e in alive) if (e) Object.Destroy(e.gameObject); alive.Clear(); var w = new Vector3[] { new(0, 0, .8f), new(0, 0, -.6f) }; var n = Enemy.Make(g.Foe(kinds[turn]), kinds[turn], g.hot, g.player, g.rounds, w); n.Fell += _ => dead++; alive.Add(n); swung = 0; }
            var foe = alive.FirstOrDefault(e => e && e.Alive); if (foe) { worst = Mathf.Max(worst, Mathf.Abs(foe.rig.footR.position.y - foe.transform.position.y - foe.rig.ankle * foe.rig.size)); }
            if (foe && s > 4.5f && swung == 0) { swung = 1; Slash(foe, foe.rig.foreR.position); } if (foe && s > 5.1f && swung == 1) { swung = 2; Slash(foe, turn % 2 == 0 ? foe.rig.neck.position : foe.rig.spine.position); if (foe && foe.Alive) Slash(foe, foe.rig.head.position + Vector3.up * .05f); } if (foe && foe.Alive && s > 5.4f && swung == 2) { swung = 3; Slash(foe, foe.rig.neck.position); if (foe && foe.Alive) Slash(foe, foe.rig.foreR.position); }
            if (Time.frameCount % 6 == 0) { cam.transform.SetPositionAndRotation(new(2.5f, 1.45f, -2.9f), Quaternion.Euler(7, -72, 0)); cam.targetTexture = rt; cam.Render(); WorldBuilder.Snap(rt, SessionState.GetString(Flag, ""), $"fight_{shot++:0000}"); cam.targetTexture = null; cam.transform.SetPositionAndRotation(new(0, 1.65f, -3), Quaternion.identity); }
        }
        catch (System.Exception x) { Debug.LogException(x); Done(1); }
    }
    static int swung, swings; static readonly HashSet<string> landed = new();
    static void Slash(Enemy e, Vector3 at)
    {
        Vector3 hilt = at + new Vector3(.62f, .05f, -.45f), tip = at + new Vector3(.62f, .02f, .30f), go = Vector3.left * .09f; for (int i = 0; i < 16; i++) { var h = e.Strike(hilt, tip, hilt + go, tip + go, Vector3.right, 1 / 90f); hilt += go; tip += go; if (h == Hit.None) continue; Debug.Log($"MISFORGED fight: {h} on {e.name}, health {e.health:F1}"); Effects.Now.Land(h, e.Where, e.Way); if (h == Hit.Cut) parts++; if (h is Hit.Cut or Hit.Gash) break; if (!e.Alive) break; }
    }
    static void Finish() { Debug.Log($"MISFORGED fight: {parts} limbs off, player hit {hurt} times in {swings} swings by {string.Join(", ", landed)}, {dead} fell"); Check(parts >= 6, "blades take limbs off every kind"); foreach (var k in Enemy.Kinds.Keys) if (k != "Wizard") Check(landed.Contains(k), k + " reaches and hits the player"); Check(dead >= 5, "they fall apart when beaten"); Check(!failed, "no errors"); Done(0); }
    static void Done(int code) { EditorApplication.update -= Step; SessionState.EraseString(Flag); if (Application.isBatchMode) EditorApplication.Exit(code); else EditorApplication.ExitPlaymode(); }
}
