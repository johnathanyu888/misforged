using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SpecTest
{
    const string Flag = "MisforgedSpec";
    static void Check(bool ok, string what) { Debug.Log($"MISFORGED spec: {(ok ? "pass" : "FAIL")} - {what}"); failed |= !ok; }
    static void Open(string part) { GameBuilder.Build(); EditorSceneManager.OpenScene("Assets/Scenes/Courtyard.unity"); var a = System.Environment.GetCommandLineArgs(); SessionState.SetString(Flag, part + "|" + a[System.Array.IndexOf(a, "-shots") + 1]); EditorApplication.EnterPlaymode(); }
    public static void Hands() => Open("hands"); public static void Fight() => Open("fight"); public static void Magic() => Open("magic"); public static void Text() => Open("text"); public static void Stab() => Open("stab");
    [InitializeOnLoadMethod] static void Resume() { if (SessionState.GetString(Flag, "") != "") EditorApplication.update += Step; }
    static int frame; static bool failed; static RenderTexture rt; static Stack<IEnumerator> play; static Game g; static Player p; static string part, dir;

    static void Step()
    {
        if (!EditorApplication.isPlaying || Time.frameCount == frame) return; frame = Time.frameCount; g = Game.Now; if (!g) return;
        try
        {
            if (play == null)
            {
                var way = SessionState.GetString(Flag, "").Split('|'); part = way[0]; dir = way[1]; p = g.player; Time.captureDeltaTime = 1 / 72f; QualitySettings.SetQualityLevel(0); rt = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
                Application.logMessageReceived += (m, trace, t) => { if (t == LogType.Exception && !trace.Contains("UnityEditor.Search")) failed = true; }; play = new(); play.Push(part switch { "fight" => FightPart(), "magic" => MagicPart(), "text" => TextPart(), "stab" => StabPart(), _ => HandsPart() });
            }
            while (play.Count > 0) { var top = play.Peek(); if (!top.MoveNext()) { play.Pop(); continue; } if (top.Current is IEnumerator inner) { play.Push(inner); continue; } return; } Done(failed ? 1 : 0);
        }
        catch (System.Exception x) { Debug.LogException(x); Done(1); }
    }
    static void Done(int code) { EditorApplication.update -= Step; SessionState.EraseString(Flag); if (Application.isBatchMode) EditorApplication.Exit(code); else EditorApplication.ExitPlaymode(); }
    static void Shot(string name, Vector3? from = null, Vector3? at = null)
    {
        var c = Camera.main; var t = c.transform; var (q0, r0) = (t.position, t.rotation); if (from is { } f) t.SetPositionAndRotation(f, Quaternion.LookRotation(at.Value - f)); c.targetTexture = rt; c.Render(); WorldBuilder.Snap(rt, dir, "spec_" + name); c.targetTexture = null; t.SetPositionAndRotation(q0, r0);
    }
    static IEnumerator Wait(int n) { for (int i = 0; i < n; i++) yield return null; }
    static Enemy Foe(string kind, Vector3 at) { foreach (var o in g.rounds.Alive) if (o) Object.Destroy(o.gameObject); g.rounds.Alive.Clear(); var e = Enemy.Make(g.Foe(kind), kind, g.hot, p, g.rounds, new[] { at, at + Vector3.back * .01f }); g.rounds.Alive.Add(e); return e; }

    static IEnumerator HandsPart()
    {
        yield return Wait(5); p.scripted = true; var cam = Camera.main.transform; var arm = p.Arm;
        foreach (var (v, least, most) in new[] { (1.3f, 0f, 3f), (3f, 3f, 11f), (6.5f, 17f, 23f) })
        {
            p.Wield(null); arm.palm = cam.TransformPoint(.2f, -.2f, .5f); p.sword.Hold(arm.palm, cam.rotation); yield return Wait(12); p.Throw(cam.forward * v); float fast = p.sword.Speed.magnitude; Check(fast >= least && fast <= most, $"a {v} m/s swipe throws the sword at {fast:F1} m/s"); yield return Wait(20); p.sword.Land();
        }
        var h = new Hand(false, null); for (int i = 0; i < 30; i++) { h.palm = Vector3.forward * (Time.time * 5) + Random.insideUnitSphere * .004f; Mute(h); yield return null; } Check(Mathf.Abs(h.Swipe.magnitude - 5) < .8f, $"a steady 5 m/s swipe with shaky tracking reads as {h.Swipe.magnitude:F1}");
        p.Wield(null); var e = Foe("Goblin", new(0, 0, 2.5f)); yield return Wait(10); float before = e.health; int hits = 0; for (int i = 0; i < 108 && e.Alive; i++) { var on = e.Chest; var side = Vector3.Cross(Vector3.up, on - cam.position).normalized; var a = on - side * .4f + Vector3.up * .02f; var b = on + side * .4f; var step = Vector3.down * (.6f / 72); if (e.Strike(a, b, a + step, b + step, Vector3.down, 1 / 72f) != Hit.None) hits++; yield return null; }
        Check(before - e.health is > .1f and < .4f, $"holding a slow blade on a goblin for 1.5 s hurt it {before - e.health:F2} over {hits} touches"); Object.Destroy(e.gameObject); g.rounds.Alive.Clear();
        yield return Pour();
    }
    static Hit Swing(Enemy e, Vector3 on, float speed, Vector3 way, Vector3? from = null, float back = .35f)
    {
        var blade = from ?? -e.transform.forward; var h = on - blade * .75f - way * back; var t = on + blade * .05f - way * back; var step = way * (speed / 72); for (int i = 0; i < 90; i++) { var hit = e.Strike(h, t, h + step, t + step, way, 1 / 72f); if (hit != Hit.None) { Effects.Now.Land(hit, e.Where, e.Way); return hit; } h += step; t += step; } return Hit.None;
    }
    static IEnumerator StabPart()
    {
        UnityEngine.InputSystem.InputSystem.settings.backgroundBehavior = UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus; UnityEngine.InputSystem.InputSystem.settings.editorInputBehaviorInPlayMode = UnityEngine.InputSystem.InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView; var keys = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>(); keys.MakeCurrent(); void Key(bool on) => UnityEngine.InputSystem.InputSystem.QueueStateEvent(keys, on ? new UnityEngine.InputSystem.LowLevel.KeyboardState(UnityEngine.InputSystem.Key.X) : new UnityEngine.InputSystem.LowLevel.KeyboardState());
        yield return Wait(20); var hits = new List<Hit>(); p.sword.Struck += (h, _, v) => { hits.Add(h); Debug.Log($"MISFORGED spec: {h} at {v.magnitude:F1} m/s"); }; foreach (var kind in new[] { "Goblin", "Skeleton", "Bandit", "Knight" })
        {
            var e = Foe(kind, p.transform.position + new Vector3(.05f, 0, 1.55f)); e.held = 99; yield return Wait(25); hits.Clear(); float before = e.health; Key(true); yield return Wait(2); Key(false); for (int i = 0; i < 46; i++) { yield return null; if (i is 10 or 17 or 20 or 24 or 34) Shot($"stab_{kind}_{i}"); if (i == 20) Shot($"stab_{kind}_side", e.Chest + new Vector3(1.5f, .2f, -.6f), e.Chest + Vector3.back * .3f); }
            Check(kind == "Knight" ? hits.Any(h => h is Hit.Clang or Hit.Stab) : hits.Contains(Hit.Stab), $"a thrust at a {kind} gives {string.Join(", ", hits)} and hurts it {before - e.health:F1}"); yield return Wait(30);
        }
        foreach (var o in g.rounds.Alive) if (o) Object.Destroy(o.gameObject); g.rounds.Alive.Clear();
    }
    static IEnumerator FightPart()
    {
        yield return Wait(5); p.scripted = true; var eye = new Vector3(.75f, 1.6f, .75f);
        foreach (var kind in new[] { "Knight", "Goblin", "Bandit", "Skeleton" })
        {
            var e = Foe(kind, new(0, 0, 2.3f)); yield return Wait(20); var right = e.transform.right; float before = e.health; var hit = Swing(e, e.Chest + e.transform.forward * (kind == "Knight" ? .09f : 0), kind == "Knight" ? 6.5f : 4, right, null, kind == "Knight" ? .24f : .35f); yield return Wait(3); Shot($"{kind}_chest", eye, e.Chest); if (kind == "Knight") { Check(hit == Hit.Clang && before - e.health < .2f, $"a 6.5 m/s cut glances off the knight's plate ({hit}, {before - e.health:F2} hurt)"); }
            else Check(hit is Hit.Gash or Hit.Cut, $"a 4 m/s cut wounds a {kind} ({hit})"); yield return Wait(12); Shot($"{kind}_after", eye, new(0, 1.2f, 2.3f)); yield return Wait(30); if (!e.Alive) continue; var r = e.rig; var on = e.Chest; if (kind == "Knight") e.health = 2; hit = kind == "Knight" ? Swing(e, Vector3.Lerp(r.armR.position, r.foreR.position, .5f), 10.5f, e.transform.forward, -right) : Swing(e, Vector3.Lerp(r.armL.position, r.foreL.position, .5f), 10.5f, (r.foreL.position - r.armL.position).y < -.1f ? right : Vector3.down); yield return Wait(4); Shot($"{kind}_arm", kind == "Knight" ? new(-.75f, 1.6f, .75f) : eye, on); if (kind == "Knight") Check(hit == Hit.Cut, $"a 10.5 m/s cut goes through a wounded knight's arm ({hit})"); yield return Wait(40); Shot($"{kind}_late", eye, new(0, .7f, 2.3f));
        }
        foreach (var kind in new[] { "Knight", "Bandit", "Skeleton" }) { var e = Foe(kind, new(0, 0, 1.6f)); int seen = 0; for (int i = 0; i < 900 && seen < 3; i++) { if (e.Nearing > new[] { .4f, .75f, .92f }[seen]) Shot($"warn_{kind}_{seen++}", p.Head + new Vector3(0, 0, -.1f), e.Chest); yield return null; } Check(seen == 3, $"the {kind} winds up in view"); }
    }
    static void Mute(Hand h) => h.Settle(Time.deltaTime);

    static IEnumerator TextPart()
    {
        yield return Wait(60); Shot("t0_help"); Shot("t1_calm"); var stone = Shader.PropertyToID("_MfMood"); Check(Shader.GetGlobalVector(stone).x < .01f, "calm before the bell"); g.rounds.Begin(); for (int i = 0; i < 200; i++) { yield return null; if (i is 12 or 40 or 110 or 199) Shot("t2_banner_" + i.ToString("000")); } Check(Shader.GetGlobalVector(stone).x > .95f, "the light turns tense in a fight"); foreach (var o in g.rounds.Alive) if (o) o.held = 99;
        Hint.Say("Lightning on the blade", 1.6f, Style.Element, 3); yield return Wait(30); Shot("t3_element"); Hint.Say("Silverthorn, toughness 84", 1.6f, Style.Heat); yield return Wait(45); Shot("t4_heat"); yield return Wait(95); Shot("t4_leaving"); Hint.Say("Out of mana. Cut enemies to win it back.", 1); yield return Wait(40); Shot("t5_prompt"); Words.Pop("Perfect cut", p.Head + p.Aiming * 1.4f, Style.Crit); yield return Wait(4); Shot("t6_crit_04"); yield return Wait(16); Shot("t6_crit_20"); yield return Wait(50);
        var ear = Object.FindFirstObjectByType<AudioLowPassFilter>(FindObjectsInactive.Include); g.rounds.Hurt(.5f, p.Head + Vector3.forward * .4f, Vector3.back); yield return Wait(3); Shot("t7_hurt_small"); yield return Wait(80); g.rounds.Hurt(2, p.Head + Vector3.forward * .4f, Vector3.back); yield return Wait(3); Check(ear && ear.enabled && ear.cutoffFrequency < 4000, $"a hard blow muffles the sound to {(ear ? ear.cutoffFrequency : 0):F0} Hz"); Shot("t7_hurt_hard"); yield return Wait(30); Shot("t7_hurt_fading"); yield return Wait(60); Check(ear && !ear.enabled, "and it clears again"); g.menu.Begin(); yield return Wait(10); Shot("t8_menu"); g.menu.Go("settings"); yield return Wait(4); Shot("t8_settings"); g.menu.Close();
    }

    static IEnumerator MagicPart()
    {
        var m = g.magic; yield return Wait(30); m.charge = 1; m.Ask(Elements.Fire); yield return Wait(40); Shot("sign_fire"); m.Combine(); for (int i = 0; i < 500 && !m.Ready; i++) yield return null; yield return Wait(10); Shot("held_fire"); Shot("held_side", p.Head + new Vector3(-.75f, .05f, .55f), m.PotAt); Check((p.Off.palm - m.PotAt).magnitude < .30f, $"the off hand sits {(p.Off.palm - m.PotAt).magnitude * 100:F0} cm under the spell");
        Check(m.Full && m.Mix == Elements.Fire, "one element comes to the upturned palm as itself"); p.Coat(); float most = 0, early = 0; int at60 = 0; for (int i = 0; i < 190; i++) { yield return null; if (m.Smeared == 0) early = Mathf.Max(early, m.Covered); else if (at60 == 0) at60 = i; most = Mathf.Max(most, m.Covered); if (i is 45 or 60 or 75) Shot("coat_" + i); } Shot("coated"); Check(early > .25f && early < .75f, $"the blade was painted bit by bit, {early:P0} just before it took"); Check(at60 > 40 && m.Smeared == Elements.Fire && most >= .99f, $"it took hold after {at60} frames and then covered {most:P0}");
        foreach (int mix in new[] { 1, 6, 3, 8, 9, 13 }) { var e = Foe("Bandit", p.Head.y * Vector3.zero + new Vector3(p.Head.x, 0, p.Head.z + 4)); e.held = 99; m.charge = 1; for (int b = 1; b < 9; b *= 2) if ((mix & b) != 0) m.Add(b, p.Off.palm); yield return Wait(45); string n = Elements.All[mix].name; Shot(n + "_a"); float hp = e.health; m.Launch((e.Chest - m.PotAt).normalized); yield return Wait(4); Shot(n + "_b"); yield return Wait(8); Shot(n + "_c"); Shot(n + "_side", p.Head + new Vector3(2.2f, .1f, 1.6f), p.Head + new Vector3(0, -.3f, 2)); for (int i = 0; i < 60 && e.health >= hp; i++) yield return null; yield return Wait(3); Shot(n + "_d"); Check(e.health < hp || !e.Alive, n + " hits"); yield return Wait(50); Shot(n + "_e"); }
        foreach (var o in g.rounds.Alive) if (o) Object.Destroy(o.gameObject); g.rounds.Alive.Clear(); m.Cancel(); var c = g.Drop("Clear", p.Head + new Vector3(-1.5f, -.4f, 3)); yield return Wait(110); c.Light(g.haloMat); Shot("lit", c.transform.position + new Vector3(.25f, .2f, -.45f), c.transform.position); c.Light(null); c.Call(p.Off); float slow = 0, fast = 0, far = 9; var was = c.transform.position; for (int i = 0; i < 260 && far > .35f; i++) { yield return null; float v = (c.transform.position - was).magnitude / Time.deltaTime; was = c.transform.position; if (i < 18) slow = Mathf.Max(slow, v); fast = Mathf.Max(fast, v); far = (c.transform.position - p.Off.palm).magnitude; } Check(slow < .8f && fast > 3 && far <= .35f, $"a pulled item starts at {slow:F2} m/s, reaches {fast:F1} m/s and arrives");
    }

    static IEnumerator Pour()
    {
        var f = g.forge; p.Unhand(); p.transform.position = new(5.75f, 0, 2.0f); Physics.SyncTransforms(); yield return null; var cam = Camera.main.transform; var fwd = Vector3.ProjectOnPlane(f.top.position - p.transform.position, Vector3.up).normalized; Vector3 On(float x) => f.top.TransformPoint(new(x, 0, 0)); f.pot[0] = Stuff.Lump * 3; float before = f.metal.data.Volume;
        f.box.Take(p.Off); float far = 0, bend = 0; for (int i = 0; i < 230; i++)
        {
            cam.rotation = Quaternion.LookRotation(On(0) + Vector3.up * .05f - cam.position); p.Put(p.Off, On(Mathf.Lerp(-.28f, .28f, Mathf.PingPong(i / 110f, 1))), fwd, i > 40, 0); p.Support(); yield return null; var b = f.box.transform; if (i > 60) foreach (float s in new[] { -.385f, .385f }) { var at = b.TransformPoint(s, .243f, 0); far = Mathf.Max(far, Mathf.Min((p.Off.palm - at).magnitude, (p.Arm.palm - at).magnitude)); }
            foreach (var h in new[] { p.left, p.right }) bend = Mathf.Max(bend, i > 60 ? Vector3.Angle(h.palm - h.elbow, h.Fingers) : 0); if (i is 30 or 80 or 130 or 200) Shot($"pour_{i:000}"); if (i == 130) Shot("pour_side", b.position + Vector3.Cross(Vector3.up, fwd) * .9f + Vector3.up * .3f - fwd * .2f, b.position);
        }
        Check(far < .035f, $"both hands stay on the box handles, off by {far * 100:F1} cm at most"); Check(f.metal.data.Volume > before + Stuff.Lump * 2, $"the box pours, {f.metal.data.Volume / Stuff.Lump:F1} lumps on the slab"); Debug.Log($"MISFORGED spec: wrist bend while pouring reaches {bend:F0} degrees"); Check(bend < 80, "wrists stay inside a human range"); p.Off.held?.Drop(default);
    }
}
