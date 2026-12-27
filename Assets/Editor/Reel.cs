using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

public static class Reel
{
    const string Flag = "MisforgedReel", Only = "MisforgedReelBoss";
    public static void Film() { GameBuilder.Build(); EditorSceneManager.OpenScene("Assets/Scenes/Courtyard.unity"); var a = System.Environment.GetCommandLineArgs(); SessionState.SetString(Flag, a[System.Array.IndexOf(a, "-shots") + 1]); EditorApplication.EnterPlaymode(); }
    public static void Boss() { SessionState.SetBool(Only, true); Film(); }
    [InitializeOnLoadMethod] static void Resume() { if (SessionState.GetString(Flag, "") != "") EditorApplication.update += Step; }
    static int frame, shot, slashes; static RenderTexture rt; static Stack<IEnumerator> play; static bool hush, filming = true, failed, press; static Vector2 drag; static readonly HashSet<Key> held = new(); static Mouse mouse; static Keyboard keys; static Player p; static Game g; static Vector3 eye, look; static bool own; static Quaternion shown; static float blend; static readonly List<string> marks = new();

    static void Step()
    {
        if (!EditorApplication.isPlaying || Time.frameCount == frame) return; frame = Time.frameCount; g = Game.Now; if (!g) return;
        try
        {
            if (play == null)
            {
                p = g.player; Application.logMessageReceived += (m, t, k) => { if (k == LogType.Exception && !t.Contains("UnityEditor.Search")) failed = true; }; InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView; mouse = InputSystem.AddDevice<Mouse>(); keys = InputSystem.AddDevice<Keyboard>(); mouse.MakeCurrent(); keys.MakeCurrent();
                Time.captureDeltaTime = 1 / 60f; QualitySettings.SetQualityLevel(0); rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; play = new(); play.Push(SessionState.GetBool(Only, false) ? Alone() : Story());
            }
            if (own) { var t = Camera.main.transform; t.position = p.transform.position + Vector3.up * 1.62f + t.forward * .04f; t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(look - t.position), .08f); } InputSystem.QueueStateEvent(mouse, new MouseState { delta = drag }.WithButton(MouseButton.Left, press)); InputSystem.QueueStateEvent(keys, new KeyboardState(held.ToArray())); if (Time.frameCount % 2 == 0 && filming && !hush) Shoot(); drag = default; if (filming && !hush && shot > 0) { all++; if (p.Crossed) { cross++; if (crossAt != marks.LastOrDefault()) Debug.Log("MISFORGED reel: arms cross during " + (crossAt = marks.LastOrDefault())); } }
            while (play.Count > 0) { var top = play.Peek(); if (!top.MoveNext()) { play.Pop(); continue; } if (top.Current is IEnumerator inner) { play.Push(inner); continue; } return; }
            File.WriteAllLines(Path.Combine(SessionState.GetString(Flag, ""), "reel_marks.txt"), marks); Debug.Log($"MISFORGED reel: {shot} pictures, {(failed ? "with errors" : "no errors")}, arms crossed in {cross} of {all} frames"); if (cross > all * .01f) throw new System.Exception("arms cross"); Done(failed ? 1 : 0);
        }
        catch (System.Exception x) { Debug.LogException(x); Done(1); }
    }
    static void Done(int code) { EditorApplication.update -= Step; SessionState.EraseString(Flag); SessionState.EraseBool(Only); if (Application.isBatchMode) EditorApplication.Exit(code); else EditorApplication.ExitPlaymode(); }
    static void Shoot()
    {
        var c = Camera.main; var t = c.transform; var (q0, r0) = (t.position, t.rotation); var want = own ? Quaternion.LookRotation(look - eye) : r0; blend = Mathf.MoveTowards(blend, 0, 1 / 30f); shown = shot == 0 || !own && blend <= 0 ? want : own ? r0 : Quaternion.Slerp(shown, want, Mathf.Lerp(1, .12f, blend)); if (!own) t.rotation = shown; c.targetTexture = rt; c.Render(); WorldBuilder.Snap(rt, SessionState.GetString(Flag, ""), $"reel_{shot++:00000}"); c.targetTexture = null; t.SetPositionAndRotation(q0, r0);
    }
    static void Mark(string s) { marks.Add($"{shot}|{s}"); Debug.Log("MISFORGED reel: " + s); }
    static IEnumerator Wait(float s) { for (float t = 0; t < s; t += Time.deltaTime) yield return null; }
    static IEnumerator Tap(Key k) { held.Add(k); yield return null; yield return null; held.Remove(k); yield return null; yield return null; }


    static float Off(Vector3 at) { var to = at - p.Head; return Vector3.Angle(p.Aiming, to); }
    static void Face(Vector3 at) { var cam = Camera.main.transform; var e = Quaternion.LookRotation(at - cam.position).eulerAngles; drag = new Vector2(Mathf.Clamp(Mathf.DeltaAngle(cam.eulerAngles.y, e.y) * .11f, -3.4f, 3.4f), -Mathf.Clamp(Mathf.DeltaAngle(cam.eulerAngles.x, e.x) * .10f, -2, 2)) / p.look; }
    static IEnumerator Turn(Vector3 at, float most = 1.6f) { for (float t = 0; t < most && Off(at) > 4; t += Time.deltaTime) { Face(at); yield return null; } }
    static IEnumerator Go(Vector3 to, float near, Vector3 see, float most = 6) { for (float t = 0; t < most && Vector3.ProjectOnPlane(to - p.Head, Vector3.up).magnitude > near; t += Time.deltaTime) { Face(see); if (Off(new(see.x, p.Head.y, see.z)) < 40) held.Add(Key.W); else held.Remove(Key.W); yield return null; } held.Remove(Key.W); }
    static IEnumerator Slash(float slow = 1)
    {
        int n = slashes++ % 3; Vector2 from = n switch { 0 => new(1, .9f), 1 => new(-1, .9f), _ => new(1, .35f) }, end = n switch { 0 => new(-.6f, -.8f), 1 => new(.6f, -.8f), _ => new(-1, .3f) };
        for (float s = 0; s < .78f * slow; s += Time.deltaTime) { float k = s / slow; press = true; var goal = k < .30f ? Vector2.Lerp(new(.3f, .55f), from, Mathf.SmoothStep(0, 1, k / .28f)) : Vector2.Lerp(from, end, Mathf.SmoothStep(0, 1, (k - .30f) / .22f)); drag = (goal - p.Aim) / p.swing; yield return null; } press = false; yield return Wait(.16f);
    }
    static Vector3 Prey(Dragon b) { if (b.HeadAt.y < 2.6f) return b.HeadAt; return b.GetComponent<Garment>().skin.bones.Where(t => t.name.EndsWith("ForeFoot")).Select(t => t.position + Vector3.up * .7f).OrderBy(v => (v - p.Head).sqrMagnitude).First(); }
    static IEnumerator Alone() { for (int i = 0; i < 4; i++) yield return null; g.Plain(); yield return null; yield return Finale(p.sword.Data); }
    static Enemy Near() => g.rounds.Alive.Where(e => e && e.Alive).OrderBy(e => (e.transform.position - p.Head).sqrMagnitude).FirstOrDefault();
    static int all, cross; static string crossAt; static bool hurls; static IEnumerator Fight(float most, Key[] spell = null, float every = 5)
    {
        float hurl = Time.time + .5f;  float t0 = Time.time, cast = Time.time + 1.2f; while (Time.time < t0 + most && g.rounds.Fighting)
        {
            g.rounds.health = Mathf.Max(g.rounds.health, 3); var boss = g.Boss && g.Boss.Alive ? g.Boss : null; var e = Near(); filming = boss || e && (e.transform.position - p.Head).magnitude < 7.5f; if (!e && !boss) { yield return Go(new(.5f, 0, -1), 1.2f, new(.8f, 1.4f, 9), 1); yield return Wait(.2f); continue; }
            Vector3 at = boss ? Prey(boss) : e.Chest; float Flat(Vector3 v) => Vector3.ProjectOnPlane(v - p.Head, Vector3.up).magnitude; float far = Flat(at); if (boss && Vector3.ProjectOnPlane(p.transform.position, Vector3.up).magnitude > 6) { yield return Go(new(0, 0, 1), 2, new(boss.Heart.x, 2, boss.Heart.z), 1.2f); continue; } held.Remove(Key.S); if (boss && far < .6f) { held.Remove(Key.W); held.Add(Key.S); Face(at); yield return null; continue; }
            if (hurls && Time.time > hurl && e && far > 2.6f && far < 6.5f) { yield return Turn(at, .7f); held.Add(Key.T); yield return Wait(.5f); held.Remove(Key.T); yield return Wait(1.0f); yield return Turn(p.sword.Middle, 1); yield return Wait(.35f); yield return Tap(Key.E); for (float t = 0; t < 3 && p.sword.Thrown; t += Time.deltaTime) { if (e && e.Alive) Face(e.Chest); yield return null; } if (p.sword.Thrown) yield return Tap(Key.T); hurl = Time.time + 2.2f; continue; }
            if (spell != null && Time.time > cast && far > 2.2f) { cast = Time.time + every; g.magic.charge = Mathf.Max(g.magic.charge, .7f); foreach (var k in spell) { yield return Tap(k); yield return Wait(.28f); } at = boss ? new(boss.Heart.x, 2, boss.Heart.z) : e ? e.Chest : at; yield return Turn(at, .8f); yield return Slash(); if (g.magic.Full) yield return Tap(Key.G); continue; }
            if (boss && boss.Now == Dragon.State.Breathing) { held.Add(Key.D); yield return Wait(.5f); held.Remove(Key.D); continue; }
            float reach = 1.75f; if (far > reach) { Face(boss ? new(at.x, 2, at.z) : at); if (far > reach + .4f && Off(new(at.x, p.Head.y, at.z)) < 35 && (boss || far < 5.5f)) held.Add(Key.W); else held.Remove(Key.W); yield return null; continue; } held.Remove(Key.W); yield return Turn(at, .45f); yield return Slash();
        }
        held.Remove(Key.W); held.Remove(Key.S); press = false; filming = true;
    }

    static IEnumerator Story()
    {
        for (int i = 0; i < 4; i++) yield return null; var f = g.forge; var hand = p.Off; g.tutor.Begin(); p.scripted = true; p.transform.position = new(5.75f, 0, 2.0f); Physics.SyncTransforms(); for (int i = 0; i < 3; i++) yield return null;
        Vector3 On(float x, float z) => f.top.TransformPoint(new(x, 0, z)); Vector3 forward = Vector3.ProjectOnPlane(f.top.position - p.transform.position, Vector3.up).normalized; var arm = p.Arm; void Idle(Hand busy = null) { var cam = Camera.main.transform; foreach (var h in new[] { arm, hand }) if (!h.held && h != busy) h.Place(cam.TransformPoint(h.left ? -.25f : .25f, -.32f, .36f), cam.rotation * Quaternion.Euler(-30, h.left ? 22 : -22, h.left ? 38 : -38), .5f); } Idle(); Hand Closer(Vector3 at) => Vector3.Dot(at - p.Head, Vector3.Cross(Vector3.up, forward)) > 0 ? p.right : p.left; IEnumerator Move(float s, System.Func<float, Vector3> to, System.Func<float, bool> down, float up = 0, Hand with = null) { for (float t = 0; t < s; t += Time.deltaTime) { var h = with ?? Closer(to(t)); Idle(h); p.Put(h, to(t), forward, down(t), up); yield return null; } } IEnumerator Both(float s, System.Func<float, Vector3> to, System.Func<float, bool> down, float up = 0, bool brace = true, System.Action also = null) { for (float t = 0; t < s; t += Time.deltaTime) { p.Brace(brace, Time.deltaTime, forward); p.Put(arm, to(t), forward, down(t), up); also?.Invoke(); yield return null; } }
        p.scripted = false; Mark("Open your hand to pull things to you"); for (int i = 0; i < 2; i++) { press = i == 0; yield return null; yield return null; } var near = Item.All.Where(i => i.kind == "Bronze" && i.by == null).OrderBy(i => (i.transform.position - p.Head).sqrMagnitude).First(i => (i.transform.position - p.Head).magnitude > 1.6f); yield return Turn(near.transform.position, 2.5f); yield return Wait(.3f); yield return Tap(Key.E); for (float t = 0; t < 3 && !hand.held; t += Time.deltaTime) { if (near && t < .3f) Face(near.transform.position); yield return null; } if (!hand.held) throw new System.Exception("the bronze never came"); yield return Wait(.5f);
        p.scripted = true; hand.held.Drop(default); hand.held = null; blend = 1; own = true; eye = p.transform.position + Vector3.up * 1.65f; look = On(-.45f, .1f); Mark("Melt bronze"); yield return Wait(.6f);
        float Rim(float x, float side) { float far = 0; bool any = false; for (int v = 0; v < SwordData.V; v++) { var c = Metal.Place(Mathf.RoundToInt(Metal.Spot(new(x, 0, 0)).x), v); if (f.metal.Thick(c) > SwordData.Thinnest && (!any || c.z * side > far * side)) { far = c.z; any = true; } } return any ? far : 0; }
        for (int n = 0; n < 3; n++) { var ore = Item.All.First(i => i.kind == "Bronze" && i.by == null); ore.Take(hand); for (float t = 0; t < .7f && ore; t += Time.deltaTime) { Idle(); p.Put(hand, f.box.transform.TransformPoint(0, .1f, 0), forward, t > .2f, .12f * Mathf.Clamp01(1 - t * 3)); yield return null; } }
        Mark("The ore melts down"); eye = p.Head + forward * .25f; look = f.box.transform.position; for (float t = 0; t < 2.1f; t += Time.deltaTime) { Idle(); yield return null; } Mark("Tip it with both hands"); f.box.Take(hand); look = On(-.05f, 0); for (float t = 0; t < 4.4f && f.pot.Sum() > 0; t += Time.deltaTime) { p.Put(hand, On(Mathf.Lerp(-.28f, .30f, Mathf.PingPong(t * .8f, 1)), 0), forward, t > .4f, 0); p.Support(); yield return null; } hand.held?.Drop(default); hand.held = null; Idle(); yield return Move(.4f, _ => On(-.36f, .055f), _ => false);
        eye = p.Head + forward * .10f; look = On(0, .02f); Mark("Loose metal jumps away"); f.hammer.Take(arm); for (int k = 0; k < 2; k++) yield return Both(.55f, _ => On(.05f, 0), t => t > .3f, 0, false); Mark("So hold it down and hammer"); yield return Both(.35f, _ => On(-.2f, 0), _ => false); for (int k = 0; k < 14; k++) { int n = k; yield return Both(.40f, _ => On(-.24f + n * .042f, 0), t => t > .22f); } Mark("Hammer the edges to narrow it"); foreach (float side in new[] { 1f, -1 }) for (int k = 0; k < 11; k++) { float x = -.24f + k * .05f, z = Rim(x, side) + side * .012f; yield return Both(.34f, _ => On(x, z), t => t > .18f); } arm.held?.Drop(default); arm.held = null; Idle(); for (float t = 0; t < .3f; t += Time.deltaTime) { p.Brace(false, Time.deltaTime, forward); yield return null; }
        var tail = f.metal.End(-1); var grabAt = On(tail.x, tail.z); Mark("Hot metal burns, so use tongs"); yield return Move(.5f, _ => grabAt, _ => true, .05f); arm.Place(grabAt + Vector3.up * .05f, Quaternion.LookRotation(forward), .9f); f.Grab(arm, true); for (float t = 0; t < .8f; t += Time.deltaTime) { Idle(arm); p.Put(arm, grabAt, forward, false, .08f); arm.grab = false; yield return null; }
        f.tongs.Take(arm); for (float t = 0; t < 2 && !f.blank; t += Time.deltaTime) { Idle(); p.Put(arm, grabAt, forward, t > .25f, 0); yield return null; } if (!f.blank) throw new System.Exception("the tongs never took it"); yield return Move(.4f, _ => On(-.2f, 0), _ => false, .1f, arm);
        Mark("Dip it to harden it"); look = new(8.3f, .8f, 2.9f); for (float t = 0; t < 3.4f; t += Time.deltaTime) { Idle(); p.Dunk(arm, forward); yield return null; } look = On(0, 0); for (float t = 0; t < .8f; t += Time.deltaTime) { p.Step((new Vector3(5.75f, 0, 2.0f) - p.transform.position) * .06f); Idle(); yield return null; } arm.held?.Drop(default); arm.held = null;
        Mark("Carve a handle"); eye = p.Head + forward * .25f; look = On(0, 0); var pine = Item.All.First(i => i.kind == "Pine"); pine.Take(hand); for (float t = 0; t < 1 && pine; t += Time.deltaTime) { Idle(); p.Put(hand, On(0, 0), forward, t > .3f, 0); yield return null; }
        f.knife.Take(arm); yield return Both(3, t => On(Mathf.PingPong(t * .5f, .20f) - .20f, 0), _ => true, f.Bench0, true, () => f.Turn(Time.deltaTime * 200)); arm.held?.Drop(default); arm.held = null; f.hammer.Take(arm); for (int k = 0; k < 3; k++) yield return Both(.42f, _ => On(.01f - f.length / 2, 0), t => t > .22f, .05f); arm.held?.Drop(default); arm.held = null; Idle();
        Mark("Join them to the beat"); hand.palm = On(0, 0); f.Grab(hand, true); if (!f.handle || !f.blank) throw new System.Exception("nothing to join"); f.handle.Take(hand); f.blank.Take(p.Arm); eye = p.Head; bool made = false; f.Did += (what, _, _) => made |= what == "sword";
        for (float t = 0; !made && t < 7; t += Time.deltaTime) { var m = p.Head + forward * .5f + Vector3.down * .3f; var s = Vector3.Cross(Vector3.up, forward) * .10f; p.Arm.Place(m + s, Gauntlet.ForSword(Quaternion.LookRotation(Vector3.Cross(Vector3.down, Vector3.up + s), Vector3.up + s * 3), p.Arm.left), .9f); p.Off.Place(m - s, Gauntlet.ForSword(Quaternion.LookRotation(Vector3.Cross(Vector3.down, Vector3.up), Vector3.up), p.Off.left), .9f); look = m; f.Press(false, t > .1f && Mathf.Repeat(t, .62f) < Time.deltaTime); yield return null; } if (!made) throw new System.Exception("the sword was never joined");

        var mine = p.sword.Data; for (int i = 0; i < 20 && g.tutor.Running && g.tutor.Wants != "slice"; i++) g.tutor.Hear(g.tutor.Wants, 9); own = false; blend = 1; p.scripted = false; press = true; yield return null; press = false; Mark("Cut the dark open"); yield return Turn(new(-1, 1.7f, 1.4f)); yield return Wait(.6f); yield return Slash(1.1f); if (g.tutor.InTheDark && g.tutor.Wants == "slice") yield return Slash(); yield return Wait(2.6f);
        for (int i = 0; i < 4 && g.tutor.Running && g.tutor.Wants != "bell"; i++) { g.tutor.Hear(g.tutor.Wants, 9); if (g.tutor.Wants == "") break; } var bell = g.bell.transform.position; Mark("Ring the bell"); g.tutor.Skip(); if (p.sword.Data != mine) p.Wield(mine); yield return Go(bell, 1.05f, bell + Vector3.up * 1.3f, 5); for (int i = 0; i < 6 && !g.rounds.Fighting; i++) { yield return Turn(bell + Vector3.up * 1.25f, .6f); yield return Slash(); } if (!g.rounds.Fighting) { Debug.Log("MISFORGED reel: missed the bell"); g.bell.Ring(9); }
        Mark("Round 1: skeletons"); yield return Go(new(.5f, 0, 0), 1.2f, new(.6f, 1.5f, 3), 4); yield return Turn(new(1, 1.5f, 12)); yield return Fight(34);

        IEnumerator Round(int n, string name, float most, Key[] spell, float every) { g.Jump(n); p.Wield(mine); mine.worn = 0; p.transform.position = new(.4f, 0, -1.5f); Physics.SyncTransforms(); g.rounds.Begin(); filming = false; for (float t = 0; t < 7 && !g.Boss && !(g.rounds.Alive.Count > 0 && Near() is { } e && (e.transform.position - p.Head).magnitude < 8); t += Time.deltaTime) { Face(new(.8f, 1.5f, 9)); yield return null; } filming = true; Mark(name); yield return Fight(most, spell, every); }
        Mark("Paint an element along your blade"); p.transform.position = new(.4f, 0, -1.5f); Physics.SyncTransforms(); g.magic.charge = 1; yield return Turn(new(.8f, 1.5f, 9)); yield return Tap(Key.Digit1); yield return Wait(1.0f); yield return Tap(Binds.Of(Act.Smear)); yield return Wait(2.4f); yield return Slash(); yield return Slash(); yield return Wait(.4f);
        hurls = true; yield return Round(3, "Throw your sword, then pull it back", 16, null, 5); hurls = false; yield return Round(4, "Round 4: fire + wind = lightning", 17, new[] { Key.Digit1, Key.Digit2 }, 4.5f); yield return Round(7, "Round 7: water + wind = ice", 17, new[] { Key.Digit3, Key.Digit2 }, 4.5f);
        yield return Finale(mine);
    }
    static IEnumerator Finale(SwordData mine)
    {
        g.Jump(8); p.Wield(mine); p.transform.position = new(.4f, 0, -2.5f); Physics.SyncTransforms(); g.rounds.Begin(); Mark("Round 8: the dragon"); for (float t = 0; t < 6.2f; t += Time.deltaTime) { Face(g.Boss ? g.Boss.Heart + Vector3.up : new(0, 5, 14)); yield return null; } yield return Fight(20, new[] { Key.Digit3, Key.Digit2, Key.Digit4 }, 6);
        filming = false; for (float t = 0; t < 60 && g.Boss && g.Boss.Alive && g.Boss.health > 9; t += 1) { mine.worn = 0; hush = true; yield return Fight(1, new[] { Key.Digit3, Key.Digit2, Key.Digit4 }, 4); } hush = false; filming = true; Debug.Log($"MISFORGED reel: player at {p.transform.position:F1}, dragon at {(g.Boss ? g.Boss.health : 0):F1}"); if (g.rounds.Fighting) { Mark("All four elements: a star"); yield return Fight(16, new[] { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4 }, 3); } for (float t = 0; t < 50 && g.rounds.Fighting; t += 1) { hush = true; yield return Fight(1, new[] { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4 }, 2); hush = false; }
        Mark("The sun rises"); for (float t = 0; t < 9; t += Time.deltaTime) { Face(p.Head + new Vector3(.36f + .1f * t * .3f, .10f, .87f)); yield return null; }
    }
}
