using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class MagicTest
{
    static void Check(bool ok, string what) { Debug.Log($"MISFORGED magic test: {(ok ? "pass" : "FAIL")} - {what}"); if (!ok) throw new System.Exception("Magic test failed: " + what); }
    static void Signs()
    {
        Check(Elements.Singles.All(e => Elements.Sign(Elements.Hands[e], Elements.Hands[e][0] > .55f) == e), "one to four fingers are told apart"); Check(Elements.Sign(new[] { 0f, 0, 0, 0, 0 }, false) == 0 && Elements.Sign(new[] { .1f, .26f, .32f, .36f, .38f }, false) == 0 && Elements.Sign(new[] { .3f, .4f, .4f, .4f, .4f }, true) == 0 && Elements.Sign(Elements.Fist, true) == 0, "open, relaxed and closed hands are no sign"); Check(Elements.All.Skip(1).Select(e => e.name).Distinct().Count() == 15, "fifteen elements");
    }
    const string Flag = "MisforgedMagic";
    public static void Film() { Signs(); GameBuilder.Build(); EditorSceneManager.OpenScene("Assets/Scenes/Courtyard.unity"); var a = System.Environment.GetCommandLineArgs(); SessionState.SetString(Flag, a[System.Array.IndexOf(a, "-shots") + 1]); EditorApplication.EnterPlaymode(); }
    [InitializeOnLoadMethod] static void Resume() { if (SessionState.GetString(Flag, "") != "") EditorApplication.update += Step; }
    static int frame, shot; static RenderTexture rt; static System.Collections.IEnumerator play; static bool failed; static Vector3 eye = new(1.7f, 1.6f, -4.9f), look = new(-.3f, 1.0f, .5f);
    static void Step()
    {
        if (!EditorApplication.isPlaying || Time.frameCount == frame) return; frame = Time.frameCount; if (!Game.Now) return;
        try { if (play == null) { Time.captureDeltaTime = 1 / 72f; QualitySettings.SetQualityLevel(0); rt = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; Application.logMessageReceived += (m, t, k) => { if (k == LogType.Exception && !t.Contains("UnityEditor.Search")) failed = true; }; play = Story(); } if (Time.frameCount % 6 == 0) Shoot(); if (!play.MoveNext()) { Check(!failed, "no errors"); Done(0); } }
        catch (System.Exception x) { Debug.LogException(x); Done(1); }
    }
    static void Shoot() { var c = Camera.main; var cam = c.transform; var (p, q) = (cam.position, cam.rotation); cam.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye)); c.targetTexture = rt; c.Render(); WorldBuilder.Snap(rt, SessionState.GetString(Flag, ""), $"magic_{shot++:0000}"); c.targetTexture = null; cam.SetPositionAndRotation(p, q); }
    static void Done(int code) { EditorApplication.update -= Step; SessionState.EraseString(Flag); if (Application.isBatchMode) EditorApplication.Exit(code); else EditorApplication.ExitPlaymode(); }

    static System.Collections.IEnumerator Story()
    {
        var g = Game.Now; var m = g.magic; var p = g.player; yield return null; yield return null; Enemy Foe(string who, float x, float z) { var e = Enemy.Make(g.Foe(who), who, g.hot, p, g.rounds, new Vector3[] { new(x, 0, z) }); g.rounds.Alive.Add(e); e.held = 99; return e; } System.Collections.IEnumerator Wait(float s) { for (float t = 0; t < s; t += Time.deltaTime) yield return null; }
        int hitBy = 0; string missed = ""; for (int mix = 1; mix < 16; mix++)
        {
            foreach (var e in g.rounds.Alive.ToArray()) if (e) Object.Destroy(e.gameObject); g.rounds.Alive.Clear(); var foes = new[] { Foe("Skeleton", -.7f, .6f), Foe("Goblin", .5f, 1.2f), Foe("Bandit", -.1f, 1.9f) }; float before = foes.Sum(e => e.health); m.charge = 1; yield return null;
            for (int b = 1; b < 9; b *= 2) if ((mix & b) != 0) m.Add(b, p.Off.palm); Check(m.Mix == mix, "mixes to " + Elements.All[mix].name); var w = Wait(.45f); while (w.MoveNext()) yield return null; Check(m.Launch((foes[0].Chest - m.PotAt).normalized), "it launches"); w = Wait(1.25f); while (w.MoveNext()) yield return null; float after = foes.Sum(e => e && e.Alive ? e.health : 0); if (after < before - .05f) hitBy++; else missed += Elements.All[mix].name + " ";
        }
        Check(hitBy == 15, $"every element hurts what it hits ({hitBy} of 15; missed: {missed})");
        foreach (var e in g.rounds.Alive.ToArray()) if (e) Object.Destroy(e.gameObject); g.rounds.Alive.Clear(); m.Cancel(); Spell Bad(int side) { var s = Spell.Send(Elements.Fire, p.Head + Vector3.forward * 3, Vector3.back, 1, true, .55f); s.side = side; s.Stolen += m.Steal; return s; }
        var bad = Bad(0); yield return null; var at = bad.transform.position; bad.Strike(at + new Vector3(-.3f, .6f, -.3f), at + new Vector3(.3f, .6f, .3f), at + new Vector3(-.3f, -.1f, -.3f), at + new Vector3(.3f, -.1f, .3f), Vector3.down, 1 / 30f); Check(m.Air == 1, "cutting down through a raised-arm spell takes it"); m.Cancel(); Check(!m.Busy, "cancelling empties the pot");
        bad = Bad(1); yield return null; at = bad.transform.position; bad.Strike(at + new Vector3(-.3f, .6f, -.3f), at + new Vector3(.3f, .6f, .3f), at + new Vector3(-.3f, -.1f, -.3f), at + new Vector3(.3f, -.1f, .3f), Vector3.down, 1 / 30f); Check(!m.Busy, "cutting it the wrong way does not"); float hp = g.rounds.health; Bad(0); var z = Wait(1.2f); while (z.MoveNext()) yield return null; Check(g.rounds.health < hp, "a spell you don't cut hurts");
        m.Add(Elements.Water, p.Off.palm); m.Add(Elements.Wind, p.Off.palm); Check(m.Smear() && m.Smeared == 6, "the pot smears onto the blade"); g.Plain(); var foe = Foe("Knight", 0, .4f); yield return null; p.sword.Touched(foe, foe.Chest); Check(foe.frozen > 0, "and the cut carries it"); var c = g.Drop("Clear", new(0, 1, -2)); Check(m.Lock(p.sword.Data, c) && p.sword.Data.element == 6, "a crystal locks it in"); Check(m.Pull() && m.Mix == 6, "and it can be pulled back off"); eye = p.Head + new Vector3(.1f, .05f, -.1f); look = p.Head + Vector3.forward * 2 + Vector3.down * .5f; z = Wait(1.5f); while (z.MoveNext()) yield return null;
        foreach (var e in g.rounds.Alive.ToArray()) if (e) Object.Destroy(e.gameObject); g.rounds.Alive.Clear(); m.Cancel(); m.charge = 1; eye = p.Head + new Vector3(-.02f, .03f, -.12f); look = p.Head + Vector3.forward * 2 + Vector3.down * .55f; System.Collections.IEnumerator Until(System.Func<bool> ok, float most) { for (float t = 0; t < most && !ok(); t += Time.deltaTime) yield return null; }
        m.Ask(Elements.Fire); z = Until(() => m.Stage == Magic.Step.Circle, 2); while (z.MoveNext()) yield return null; Check(m.Formed == Elements.Fire, "a sign draws the circle on the hand"); z = Until(() => m.Air == 1, 2); while (z.MoveNext()) yield return null; Check(m.Air == 1 && m.Formed == 0 && !m.Full, "then the element is born and stays where the hand made it");
        m.Ask(Elements.Wind); z = Until(() => m.Air == 2, 4); while (z.MoveNext()) yield return null; Check(m.Air == 2, "and the next sign puts another beside it"); m.Combine(); z = Until(() => m.Rapt, 4); while (z.MoveNext()) yield return null; Check(m.Air == 1, "a swipe pushes them into one"); z = Until(() => m.Full, 6); while (z.MoveNext()) yield return null; Check(m.Mix == 3 && m.Count == 2 && !m.Waving, "a palm turned up takes the new element"); z = Until(() => m.Ready, 4); while (z.MoveNext()) yield return null;
        var far = new[] { Foe("Skeleton", -2.0f, 1.0f), Foe("Goblin", .1f, 1.6f), Foe("Bandit", 1.9f, 1.2f) }; float[] hp3 = far.Select(e => e.health).ToArray(); m.Sweep(); z = Until(() => m.Waving, 4); while (z.MoveNext()) yield return null; Check(m.Waving, "an open palm held out starts the chain"); z = Until(() => !m.Full, 4); while (z.MoveNext()) yield return null; z = Wait(1.6f); while (z.MoveNext()) yield return null; Check(far.Select((e, i) => !e || !e.Alive || e.health < hp3[i]).All(x => x), "and the wave hits all three across the yard");
        foreach (var row in new[] { new[] { 1, 8 }, new[] { 4, 2, 8 }, new[] { 8, 8 } }) { m.Cancel(); m.charge = 1; int all = 0; foreach (int e in row) { m.Ask(e); all |= e; } m.Combine(); z = Until(() => m.Full, 25); while (z.MoveNext()) yield return null; Check(m.Mix == all && m.Count == row.Length, $"signs {string.Join(" + ", row)} make {Elements.All[all].name} (got {m.Mix}, {m.Count})"); z = Wait(.5f); while (z.MoveNext()) yield return null; } m.Cancel();
        foreach (var e in g.rounds.Alive.ToArray()) if (e) Object.Destroy(e.gameObject); g.rounds.Alive.Clear(); m.charge = 1; var pair = new[] { Foe("Knight", -.1f, 1.4f), Foe("Knight", 1.1f, 1.9f) }; m.Ask(Elements.Stone); z = Until(() => m.Air == 1, 4); while (z.MoveNext()) yield return null; Check(m.Air == 1, "the fist sign still makes stone"); m.Throw(); z = Until(() => !m.Busy, 3); while (z.MoveNext()) yield return null; Check(!m.Busy && Spell.Flying.Any(x => x && x.mix == Elements.Stone), "a push of the palm throws it straight from the air"); z = Wait(1.8f); while (z.MoveNext()) yield return null; Check(pair.All(e => !e || !e.Alive || e.health < Enemy.Kinds["Knight"].health), "and it hurts everyone near where it lands");
    }
}
