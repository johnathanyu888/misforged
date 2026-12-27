using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class RoundTest
{
    static void Check(bool ok, string what) { Debug.Log($"MISFORGED round test: {(ok ? "pass" : "FAIL")} - {what}"); if (!ok) throw new System.Exception("Round test failed: " + what); }
    const string Flag = "MisforgedRounds", Boss = "MisforgedBossOnly";
    public static void Film() => Start(false);
    public static void Dragon() => Start(true);
    static void Start(bool boss) { GameBuilder.Build(); EditorSceneManager.OpenScene("Assets/Scenes/Courtyard.unity"); var a = System.Environment.GetCommandLineArgs(); SessionState.SetString(Flag, a[System.Array.IndexOf(a, "-shots") + 1]); SessionState.SetBool(Boss, boss); EditorApplication.EnterPlaymode(); }
    [InitializeOnLoadMethod] static void Resume() { if (SessionState.GetString(Flag, "") != "") EditorApplication.update += Step; }
    static int frame, shot; static RenderTexture rt; static System.Collections.IEnumerator play; static bool failed; static Vector3 eye = new(4.6f, 1.9f, -6.2f), look = new(0, 1.9f, 4);
    static void Step()
    {
        if (!EditorApplication.isPlaying || Time.frameCount == frame) return; frame = Time.frameCount; if (!Game.Now) return;
        try { if (play == null) { Time.captureDeltaTime = SessionState.GetBool(Boss, false) ? 1 / 36f : 1 / 24f; QualitySettings.SetQualityLevel(0); rt = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; Application.logMessageReceived += (m, t, k) => { if (k == LogType.Exception && !t.Contains("UnityEditor.Search")) failed = true; }; play = SessionState.GetBool(Boss, false) ? Fight() : All(); } if (!play.MoveNext()) { Check(!failed, "no errors"); Done(0); } }
        catch (System.Exception x) { Debug.LogException(x); Done(1); }
    }
    static void Shoot(string name) { var c = Camera.main; var cam = c.transform; var (p, q) = (cam.position, cam.rotation); cam.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye)); c.targetTexture = rt; c.Render(); WorldBuilder.Snap(rt, SessionState.GetString(Flag, ""), $"{name}_{shot++:0000}"); c.targetTexture = null; cam.SetPositionAndRotation(p, q); }
    static void Done(int code) { EditorApplication.update -= Step; SessionState.EraseString(Flag); if (Application.isBatchMode) EditorApplication.Exit(code); else EditorApplication.ExitPlaymode(); }

    static System.Collections.IEnumerator All()
    {
        var g = Game.Now; var r = g.rounds; var w = Object.FindFirstObjectByType<World>(); int won = 0, lost = 0, met = 0; r.Won += _ => won++; r.Lost += () => lost++; r.Came += _ => met++; yield return null; g.Plain(); var mine = g.player.sword.Data; yield return null; look = new(0, 3, 20); eye = new(0, 1.7f, -4);
        r.Begin(); while (r.Alive.Count == 0) yield return null; r.Hurt(99, g.player.Head, Vector3.back); Check(lost == 1 && !r.Fighting, "dying ends the round"); for (float t = 0; t < 4; t += Time.deltaTime) yield return null; Check(r.round == 1 && r.health == Rounds.Full && r.Alive.Count == 0, "and the same round waits, with full health"); Check(g.player.sword.Data != mine && Item.All.Any(i => i.kind == "Bronze" && (i.transform.position - new Vector3(5, 0, 3.5f)).magnitude < 2), "the sword went back to the forge as metal, and the old one is in your hand"); g.Plain(); met = 0;
        for (int n = 1; n <= 8; n++)
        {
            float light = w.courtyard + w.valley + w.sky, t = 0; int most = 0; r.Begin(); Check(r.Fighting && r.round == n, $"the bell starts round {n}"); while (r.Fighting && t < 90) { t += Time.deltaTime; r.health = Rounds.Full; most = Mathf.Max(most, r.Alive.Count); foreach (var e in r.Alive.ToArray()) if (e && e.Alive && (e.transform.position - g.player.transform.position).magnitude < 7.5f) e.Die(Vector3.forward); if (g.Boss && g.Boss.Alive && g.Boss.Now != global::Dragon.State.Landing) g.Boss.Touch(Hit(), g.Boss.Heart, g.Boss.Heart); yield return null; }
            Check(won == n, $"round {n} is won after {t:F0} s, {met} enemies so far, {most} at once"); Check(most <= Rounds.AtOnce, "never more than four"); Check(w.courtyard + w.valley + w.sky > light, "and the world gets lighter"); for (t = 0; t < (n == 8 ? 9 : 5); t += Time.deltaTime) yield return null; Shoot("wake");
        }
        Check(r.round == 9, "endless rounds open"); Check(Item.All.Any(i => i.kind == "Bright"), "the dragon leaves its heart"); r.Begin(); for (float t = 0; t < 6; t += Time.deltaTime) yield return null; Check(r.Fighting && r.Alive.Count > 0, "endless rounds send enemies"); foreach (var s in Object.FindObjectsByType<Spell>(FindObjectsSortMode.None)) Object.Destroy(s.gameObject);
    }
    static Spell held; static Spell Hit() { if (!held) { held = Spell.Send(15, 1, 2, new(0, 30, 0), Vector3.up, 1, false); held.enabled = false; } return held; }

    static System.Collections.IEnumerator Fight()
    {
        var g = Game.Now; var r = g.rounds; yield return null; g.Plain(); r.round = 8; r.Begin(); float hurt = 0; var by = new System.Collections.Generic.HashSet<global::Dragon.State>(); var seen = new System.Collections.Generic.HashSet<global::Dragon.State>(); int k = 0; r.Wounded += m => { hurt += m; by.Add(g.Boss.Now); Debug.Log($"MISFORGED dragon: {g.Boss.Now} hurts {m}"); }; while (!g.Boss) yield return null; var d = g.Boss; d.Did += (what, at) => Debug.Log($"MISFORGED dragon: {what} at {at:F1}, head to player {(at - g.player.Head).magnitude:F1}");
        for (float t = 0; t < 34; t += Time.deltaTime) { r.health = Rounds.Full; seen.Add(d.Now); if (t > 13) g.player.transform.position = new(0, 0, 1.2f); if (k++ % 12 == 0) { bool mine = (int)(t / 6) % 2 == 1; eye = mine ? g.player.Head : new(9, 4.6f, -1.5f); look = mine ? d.Heart : new(0, 3, 5); Shoot("dragon"); } yield return null; }
        Check(new[] { global::Dragon.State.Biting, global::Dragon.State.Clawing, global::Dragon.State.Breathing, global::Dragon.State.Spitting }.All(seen.Contains), "it uses its attacks: " + string.Join(", ", seen)); Debug.Log($"MISFORGED dragon: {hurt} in all, by {string.Join(", ", by)}");
        foreach (var (s, away) in new[] { (global::Dragon.State.Biting, true), (global::Dragon.State.Clawing, false), (global::Dragon.State.Biting, false) })
        {
            int hits = 0; for (int n = 0; n < (away ? 4 : 8); n++) { g.player.transform.position = new(0, 0, 1.2f); by.Clear(); d.Force(s); for (float t = 0; t < 12 && d.Now != s; t += Time.deltaTime) { r.health = Rounds.Full; yield return null; } by.Clear(); float near = 99, since = 0; bool first = false; string where = ""; while (d.Now == s) { since += Time.deltaTime * Tuning.DragonTempo; if (since < Tuning.BiteEnd + .06f) first |= by.Contains(s); r.health = Rounds.Full; if (away) g.player.transform.position = new(0, 0, d.transform.position.z > 1.2f ? .2f : 2.2f); var to = d.rig.Snout * Tuning.DragonSize - g.player.Head; if (to.magnitude < near) { near = to.magnitude; where = $"{to:F2}"; } yield return null; } if (away ? first : by.Contains(s)) hits++; else Debug.Log($"MISFORGED dragon: {s} missed, snout at best {where} from your head"); }
            Debug.Log($"MISFORGED dragon: {s} lands {hits}{(away ? " on a dodge" : " of 8")}"); if (away) Check(hits <= 1, $"stepping back a metre dodges the bite ({hits} of 4 land)"); else Check(hits >= 6, $"{s} reaches someone who stands still ({hits} of 8)");
        }
        float before = d.health; int cuts = 0; for (int n = 0; n < 60 && d && d.Alive && d.health > 0; n++) { var at = d.GetComponent<Garment>().skin.bones.First(b => b.name == "Neck3").position; Vector3 hilt = at + new Vector3(.9f, .05f, -.45f), go = Vector3.left * .09f; for (int i = 0; i < 20; i++) { var tip = hilt + new Vector3(0, -.03f, .85f); var h = d.Strike(hilt, tip, hilt + go, tip + go, Vector3.right, 1 / 90f); hilt += go; if (h == global::Hit.Gash) { cuts++; Effects.Now.Land(h, d.Where, d.Way); break; } } if (n == 6) Check(d.health < before, $"blades hurt it ({before:F1} to {d.health:F1})"); seen.Add(d.Now); for (float t = 0; t < .5f && d; t += Time.deltaTime) { if (k++ % 12 == 0) { eye = new(9, 4.6f, -1.5f); look = new(0, 3, 5); Shoot("dragon"); } yield return null; } }
        Check(seen.Contains(global::Dragon.State.Stunned), "enough hits bring it down"); Check(!d || !d.Alive, $"and it falls after {cuts} cuts"); for (float t = 0; t < 7; t += Time.deltaTime) { if (k++ % 18 == 0) Shoot("dragon"); yield return null; } Check(r.round == 9, "the round is won");
    }
}
