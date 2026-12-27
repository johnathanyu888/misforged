using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class DragonTest
{
    const string Flag = "MisforgedDragon"; static int frame, shot; static float neckBend, slide, speed, low, gap, held, feet; static string worst; static bool failed; static IEnumerator play; static RenderTexture rt; static Dragon d; static Game g; static Vector3[] was, lows, tops, whole0, whole1; static readonly Vector3[] foot = new Vector3[4]; static readonly bool[] down = new bool[4];
    static readonly string[] Group = { "right foreleg", "left foreleg", "right hind leg", "left hind leg", "right wing", "left wing", "tail tip", "neck", "jaw", "chest" };

    public static void Film() { GameBuilder.Build(); EditorSceneManager.OpenScene("Assets/Scenes/Courtyard.unity"); var a = System.Environment.GetCommandLineArgs(); SessionState.SetString(Flag, a[System.Array.IndexOf(a, "-shots") + 1]); EditorApplication.EnterPlaymode(); }
    [InitializeOnLoadMethod] static void Resume() { if (SessionState.GetString(Flag, "") != "") EditorApplication.update += Step; }
    static void Check(bool ok, string what) { Debug.Log($"MISFORGED dragon test: {(ok ? "pass" : "FAIL")} - {what}"); if (!ok) failed = true; }

    static void Step()
    {
        if (!EditorApplication.isPlaying || Time.frameCount == frame) return; frame = Time.frameCount; g = Game.Now; if (!g) return;
        try { if (play == null) { Random.InitState(6); Time.captureDeltaTime = 1 / 60f; rt = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; Application.logMessageReceived += (m, t, k) => { if (k == LogType.Exception && !t.Contains("UnityEditor.Search")) failed = true; }; play = Play(); } if (!play.MoveNext()) Done(failed ? 1 : 0); }
        catch (System.Exception x) { Debug.LogException(x); Done(1); }
    }

    static IEnumerator Play()
    {
        g.rounds.Wounded += _ => g.rounds.health = Rounds.Full; Stand(); yield return null; g.SendDragon(); d = g.Boss; whole0 = Enumerable.Repeat(Vector3.one * 99, Group.Length).ToArray(); whole1 = Enumerable.Repeat(Vector3.one * -99, Group.Length).ToArray();
        Clear(); while (d.Now == Dragon.State.Landing) { Look(d.Landed); yield return null; } Report("Landing", 100, false);
        Clear(); for (float t = 0; t < 1.2f; t += Time.deltaTime) { Look(true); yield return null; } Report("Watching", 45, false);
        foreach (var s in new[] { Dragon.State.Biting, Dragon.State.Clawing, Dragon.State.Clawing, Dragon.State.Slamming, Dragon.State.Breathing, Dragon.State.Sweeping, Dragon.State.Buffeting, Dragon.State.Scorching, Dragon.State.Spitting, Dragon.State.Hopping })
        {
            d.Force(s); float t = 0; while (d.Now != s && t < 12) { t += Time.deltaTime; Look(true); yield return null; } Check(d.Now == s, $"{s} begins"); if (d.Now != s) continue; Clear(); while (d.Now == s) { Look(true); yield return null; } Report(s.ToString(), 45, true);
        }
        Harm(Dragon.Full * .23f); Clear(); while (d.Now == Dragon.State.Stunned) { Look(true); yield return null; } Report("Stunned", 45, false);
        for (int i = 0; i < Group.Length; i++) Check((whole1[i] - whole0[i]).magnitude > (Group[i] == "chest" ? .1f : .2f), $"{Group[i]} moves {(whole1[i] - whole0[i]).magnitude:F2} m over the fight");
        Harm(99); Clear(); float end = 0; while (d && end < 6) { end += Time.deltaTime; if (d) Look(true); yield return null; } Report("Dead", 45, false); Check(end is > 1.5f and < 6, $"it falls, then breaks after {end:F1} s"); for (int i = 0; i < 90; i++) { Stand(); if (i % 3 == 0) Shoot(new(0, 0, 5)); yield return null; }
    }

    static void Harm(float much) => typeof(Dragon).GetMethod("Harm", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(d, new object[] { much, d.HeadAt });
    static void Stand() { g.rounds.health = Rounds.Full; g.player.transform.position = new(0, 0, 1.2f); }
    static void Clear() { slide = speed = held = feet = 0; low = gap = 99; worst = ""; was = null; System.Array.Clear(down, 0, 4); lows = Enumerable.Repeat(Vector3.one * 99, Group.Length).ToArray(); tops = Enumerable.Repeat(Vector3.one * -99, Group.Length).ToArray(); }

    static void Look(bool floor)
    {
        Stand(); var b = d.rig; var T = d.transform; var bones = d.GetComponent<Garment>().skin.bones; float dt = Time.deltaTime; var now = new Vector3[bones.Length];
        for (int i = 0; i < 4; i++) { feet++; if (!b.Planted(i)) { down[i] = false; continue; } held++; var q = b.Toe(i); if (!down[i]) { down[i] = true; foot[i] = q; } q -= foot[i]; q.y = 0; slide = Mathf.Max(slide, q.magnitude); }
        for (int i = 0; i < bones.Length; i++) { now[i] = bones[i].position - T.position; if (float.IsNaN(now[i].x + now[i].y + now[i].z)) throw new System.Exception("NaN in " + bones[i].name); if (was != null) { float v = (now[i] - was[i]).magnitude / dt / Tuning.DragonSize; if (v > speed) { speed = v; worst = bones[i].name; } } if (floor) low = Mathf.Min(low, bones[i].position.y); }
        was = now; if (floor) { low = Mathf.Min(low, b.TailEnd.y, b.ChinAt.y); low = Mathf.Min(low, b.Snout.y); for (int i = 0; i < 4; i++) { low = Mathf.Min(low, b.FingerEnd(0, i).y, b.FingerEnd(1, i).y); for (int k = 0; k < 3; k++) low = Mathf.Min(low, b.Claw(i, k).y); } } gap = Mathf.Min(gap, d.Gap); for (int i = 0; i < 4; i++) neckBend = Mathf.Max(neckBend, b.bend[i]);
        var ends = new[] { b.Toe(0), b.Toe(1), b.Toe(2), b.Toe(3), b.FingerEnd(0, 1), b.FingerEnd(1, 1), b.TailEnd, b.Snout, b["Head"].InverseTransformPoint(b.ChinAt * Tuning.DragonSize) * b["Head"].lossyScale.x, b["Chest"].position }; for (int i = 0; i < ends.Length; i++) { var q = i == 8 ? ends[i] : i == 9 ? T.InverseTransformPoint(ends[i]) : T.InverseTransformPoint(ends[i] * Tuning.DragonSize); lows[i] = Vector3.Min(lows[i], q); tops[i] = Vector3.Max(tops[i], q); whole0[i] = Vector3.Min(whole0[i], q); whole1[i] = Vector3.Max(whole1[i], q); }
        if (Time.frameCount % 3 == 0) Shoot(d.Heart);
    }

    static void Report(string s, float most, bool attack)
    {
        Debug.Log($"MISFORGED dragon: {s} slide {slide * 100:F1} cm, fastest {speed:F0} m/s {worst}, lowest {low:F3}, gap {gap:F2}, feet down {held / Mathf.Max(1, feet):P0}, " + string.Join(", ", Group.Select((n, i) => $"{n} {(tops[i] - lows[i]).magnitude:F2}")));
        Debug.Log($"MISFORGED dragon: {s} widest neck joint {neckBend:F0} degrees"); Check(s != "Watching" || neckBend < 20.5f, $"{s}: neck joints stay under 20 degrees"); neckBend = 0; Check(slide < .05f, $"{s}: planted feet hold still"); Check(speed < most, $"{s}: no bone jumps"); Check(low > -.03f, $"{s}: nothing under the floor"); if (attack) Check(gap >= 1.2f, $"{s}: the body stays {gap:F2} m from your head"); if (s != "Landing" && s != "Hopping") Check(held / feet > .35f, $"{s}: it stands on its feet");
        foreach (var (i, least) in new[] { (4, .05f), (5, .05f), (6, .05f), (7, .05f), (9, .01f) }) Check((tops[i] - lows[i]).magnitude > least, $"{s}: {Group[i]} moves");
        float Leg(int i) => (tops[i] - lows[i]).magnitude; if (s is "Landing" or "Biting" or "Slamming" or "Breathing" or "Scorching" or "Spitting" or "Dead") Check(Leg(8) > .1f, $"{s}: the jaw opens"); if (s == "Clawing") Check(Mathf.Max(Leg(0), Leg(1)) > 1, $"{s}: a paw swings"); if (s == "Slamming") Check(Mathf.Min(Leg(0), Leg(1)) > 1, $"{s}: both paws come down");
        if (s is "Sweeping" or "Hopping") for (int i = 0; i < 4; i++) Check(Leg(i) > (s == "Sweeping" ? .5f : .08f), $"{s}: {Group[i]} moves");
    }

    static void Shoot(Vector3 at)
    {
        var cam = Camera.main; var (p, q) = (cam.transform.position, cam.transform.rotation); bool mine = shot / 90 % 2 == 1; if (!mine) { var eye = new Vector3(9.5f, 5.2f, -2.5f); cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(new Vector3(0, Mathf.Clamp(at.y, 2.6f, 16), Mathf.Min(at.z, 12)) - eye)); } else cam.transform.rotation = Quaternion.LookRotation(at + Vector3.up * .4f - p);
        cam.targetTexture = rt; cam.Render(); WorldBuilder.Snap(rt, SessionState.GetString(Flag, ""), $"dragon_{shot++:0000}"); cam.targetTexture = null; cam.transform.SetPositionAndRotation(p, q);
    }
    static void Done(int code) { EditorApplication.update -= Step; SessionState.EraseString(Flag); if (Application.isBatchMode) EditorApplication.Exit(code); else EditorApplication.ExitPlaymode(); }
}
