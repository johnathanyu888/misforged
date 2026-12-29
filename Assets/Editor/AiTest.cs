using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class AiTest
{
    const string Flag = "MisforgedAi"; const int Each = 5, Tries = 8;
    static int frame, shot, stage, kind, tries, most, hits; static float start, spread, faced; static bool failed; static readonly List<Enemy> who = new(); static RenderTexture rt; static Game g;
    static readonly Dictionary<string, (int dodge, int guard)> seen = new(); static readonly Dictionary<Enemy, (Enemy.State now, int blow)> was = new(); static int feints, chains, flips, blocks; static readonly HashSet<string> swung = new();

    public static void Film() { GameBuilder.Build(); EditorSceneManager.OpenScene("Assets/Scenes/Courtyard.unity"); var a = System.Environment.GetCommandLineArgs(); SessionState.SetString(Flag, a[System.Array.IndexOf(a, "-shots") + 1]); EditorApplication.EnterPlaymode(); }
    [InitializeOnLoadMethod] static void Resume() { if (SessionState.GetString(Flag, "") != "") EditorApplication.update += Step; }
    static void Check(bool ok, string what) { Debug.Log($"MISFORGED ai test: {(ok ? "pass" : "FAIL")} - {what}"); if (!ok) throw new System.Exception("Ai test failed: " + what); }

    static void Step()
    {
        if (!EditorApplication.isPlaying || Time.frameCount == frame) return; frame = Time.frameCount; g = Game.Now; if (!g) return;
        try
        {
            float t = Time.time - start; var cam = Camera.main; var names = Enemy.Kinds.Keys.ToArray();
            if (stage == 0)
            {
                Random.InitState(4); Time.captureDeltaTime = 1 / 60f; rt = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; Application.logMessageReceived += (m, trace, k) => { if (k == LogType.Exception && !trace.Contains("UnityEditor.Search")) failed = true; };
                g.player.enabled = false; g.player.sword.gameObject.SetActive(false); g.player.right.glove.gameObject.SetActive(false); g.player.left.glove.gameObject.SetActive(false); cam.transform.SetPositionAndRotation(new(0, 1.65f, -3), Quaternion.identity); g.rounds.Swung += e => swung.Add(e.name); g.rounds.Wounded += _ => { hits++; g.rounds.health = Rounds.Full; }; stage = 1; start = Time.time; Spawn(names[0]);
            }
            else if (stage == 1)
            {
                float c = t % 2.4f; if (c < Time.deltaTime * 1.5f) foreach (var e in who) e.held = 0;
                if (t > .6f && c is > 1 and < 1.25f) foreach (var e in who) { bool busy = e.Now is Enemy.State.Dodging or Enemy.State.Guarding; e.See(e.Chest + new Vector3(-.9f + (c - 1) * 3, .1f, -.3f), new Vector3(9, -2, 2), 1.7f, Time.deltaTime); if (!busy && e.Now is Enemy.State.Dodging) Add(e.name, 1, 0); if (!busy && e.Now is Enemy.State.Guarding) { Add(e.name, 0, 1); } }
                if (t > Tries * 2.4f) { foreach (var e in who) Object.Destroy(e.gameObject); who.Clear(); start = Time.time; if (++kind == names.Length) Answers(); else Spawn(names[kind]); }
            }
            else if (stage == 2) Watch(t);
            if (stage == 2 && Time.frameCount % 3 == 0) { var (q0, r0) = (cam.transform.position, cam.transform.rotation); cam.transform.SetPositionAndRotation(new(3.6f, 3.6f, -6.2f), Quaternion.Euler(27, -34, 0)); cam.targetTexture = rt; cam.Render(); WorldBuilder.Snap(rt, SessionState.GetString(Flag, ""), $"ai_{shot++:0000}"); cam.targetTexture = null; cam.transform.SetPositionAndRotation(q0, r0); }
        }
        catch (System.Exception x) { Debug.LogException(x); Done(1); }
    }

    static void Add(string n, int d, int b) { seen.TryGetValue(n, out var s); seen[n] = (s.dodge + d, s.guard + b); }
    static void Spawn(string n) { for (int i = 0; i < Each; i++) who.Add(Enemy.Make(g.Foe(n), n, g.hot, g.player, null, new Vector3[] { new(i * 1.7f - 3.4f, 0, 1.5f) })); }

    static void Answers()
    {
        float all = Each * Tries; float D(string n) => seen.TryGetValue(n, out var s) ? s.dodge / all : 0; float B(string n) => seen.TryGetValue(n, out var s) ? s.guard / all : 0;
        foreach (var n in Enemy.Kinds.Keys) Debug.Log($"MISFORGED ai: {n} dodges {D(n):P0}, blocks {B(n):P0}");
        Check(D("Goblin") > .35f && B("Goblin") == 0, "goblins dodge"); Check(B("Knight") > .4f, "knights block"); Check(D("Skeleton") + B("Skeleton") < .35f, "skeletons are slow to react"); Check(D("HauntedArmor") == 0, "haunted armor never dodges"); Check(D("Bandit") > .1f && B("Bandit") > .1f, "bandits do both");
        stage = 2; start = Time.time; g.rounds.round = 5; foreach (var n in new[] { "Knight", "Bandit", "Goblin", "Skeleton" }) { var e = Enemy.Make(g.Foe(n), n, g.hot, g.player, g.rounds, new Vector3[] { new(who.Count * .8f - 1.2f, 0, 2.4f) }); who.Add(e); g.rounds.Alive.Add(e); }
    }

    static void Watch(float t)
    {
        int busy = 0; foreach (var e in who)
        {
            if (e.Now is Enemy.State.Closing or Enemy.State.Winding or Enemy.State.Striking) busy++; if (was.TryGetValue(e, out var w)) { if (w.now != e.Now) { flips++; if (w.now == Enemy.State.Recovering && e.Now == Enemy.State.Winding) chains++; } else if (e.Now == Enemy.State.Winding && w.blow != e.Blow) feints++; } was[e] = (e.Now, e.Blow);
        }
        most = Mathf.Max(most, busy); if (t > 5) { var a = who.Select(e => Vector3.SignedAngle(Vector3.forward, Vector3.ProjectOnPlane(e.transform.position - g.player.Head, Vector3.up), Vector3.up)).OrderBy(x => x).ToArray(); spread += a[^1] - a[0]; faced++; }
        if (t < 30) return; Debug.Log($"MISFORGED ai: {most} attack at once, spread {spread / faced:F0} degrees, {feints} feints, {chains} second blows, {hits} hits, {flips / 30f / who.Count:F1} changes a second");
        Check(most <= Game.Now.rounds.Attackers, "never more attack at once than the round allows"); Check(spread / faced > 60, "they spread around you"); Check(feints > 0 && chains > 0, "they feint and follow up"); Check(swung.Count >= 4, "every one of them gets to attack: " + string.Join(", ", swung)); Check(flips / 30f / who.Count < 2.5f, "they don't dither"); Check(!failed, "no errors"); Done(0);
    }
    static void Done(int code) { EditorApplication.update -= Step; SessionState.EraseString(Flag); if (Application.isBatchMode) EditorApplication.Exit(code); else EditorApplication.ExitPlaymode(); }
}
