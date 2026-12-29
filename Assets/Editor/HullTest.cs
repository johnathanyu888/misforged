using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class HullTest
{
    const string Flag = "MisforgedHull"; const float Room = .35f, Most = 110;
    static int frame, shot, stage; static float start, close = 9, limb = 9, wait = 9; static bool failed; static Enemy[] who; static RenderTexture rt; static string nearBy = "", nearLimb = "", waits = ""; static float walk; static readonly HashSet<Dragon.State> seen = new(); static readonly Dragon.State[] Blows = System.Enum.GetValues(typeof(Dragon.State)).Cast<Dragon.State>().Where(s => s is not (Dragon.State.Landing or Dragon.State.Watching or Dragon.State.Rearing or Dragon.State.Stunned or Dragon.State.Dead)).ToArray(); static readonly System.Reflection.PropertyInfo live = typeof(Dragon).GetProperty("Live"); static readonly System.Reflection.MethodInfo force = typeof(Dragon).GetMethod("Force"); static readonly List<string> bad = new();

    public static void Film() { GameBuilder.Build(); EditorSceneManager.OpenScene("Assets/Scenes/Courtyard.unity"); var a = System.Environment.GetCommandLineArgs(); SessionState.SetString(Flag, a[System.Array.IndexOf(a, "-shots") + 1]); EditorApplication.EnterPlaymode(); }
    [InitializeOnLoadMethod] static void Resume() { if (SessionState.GetString(Flag, "") != "") EditorApplication.update += Step; }
    static void Note(bool ok, string what) { Debug.Log($"MISFORGED hull test: {(ok ? "pass" : "FAIL")} - {what}"); if (!ok) bad.Add(what); }
    static float U(float a, float b) => Random.Range(a, b);

    static void Step()
    {
        if (!EditorApplication.isPlaying || Time.frameCount == frame) return; frame = Time.frameCount; var g = Game.Now; if (!g) return;
        try
        {
            float t = Time.time - start; var cam = Camera.main;
            if (stage == 0)
            {
                Random.InitState(7); Time.captureDeltaTime = 1 / 72f; start = Time.time; stage = 1; rt = new RenderTexture(1280, 640, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; Application.logMessageReceived += (m, trace, k) => { if (k == LogType.Exception && !trace.Contains("UnityEditor.Search")) failed = true; };
                g.player.enabled = false; g.player.sword.gameObject.SetActive(false); g.player.right.glove.gameObject.SetActive(false); g.player.left.glove.gameObject.SetActive(false); var names = Enemy.Kinds.Keys.ToArray(); who = new Enemy[names.Length]; for (int i = 0; i < names.Length; i++) who[i] = Enemy.Make(g.Foe(names[i]), names[i], g.hot, g.player, g.rounds, new Vector3[] { new(i * 1.5f - 3.75f, 0, 1.6f) }); g.rounds.Alive.AddRange(who);
            }
            else if (stage == 1)
            {
                foreach (var e in who) e.held = 1; if (t < 1) return; Hull.Show(true); foreach (var e in who) Measure(e.name, e.coat.skin, e.coat.cloth, e.Shell, false); Crowd(); stage = 2;
            }
            else if (stage == 2) { foreach (var e in who) if (e) e.held = 1; Shoot(cam, new(0, 1.7f, -3.2f), new(0, 1, 1.6f), "enemies", 6); if (t < 2) return; foreach (var e in who) if (e) Object.Destroy(e.gameObject); g.rounds.Alive.Clear(); Hull.Show(false); g.SendDragon(); start = Time.time; stage = 3; }
            else if (stage == 3)
            {
                var d = g.Boss; g.rounds.health = Rounds.Full; Stand(g, cam, new(0, 1.65f, 1.6f)); if (d.Now == Dragon.State.Landing) return; Hull.Show(true); Measure("Dragon", d.GetComponent<Garment>().skin, null, d.Shape, true); stage = 4; start = Time.time;
            }
            else if (stage == 4)
            {
                var d = g.Boss; g.rounds.health = Rounds.Full; Near(d, g.player.Head); seen.Add(d.Now); bool all = Blows.All(seen.Contains) || t > Most; if (all && walk == 0 && d.Now == Dragon.State.Watching) walk = t;
                if (walk == 0) { Stand(g, cam, new(Mathf.Sin(t * .4f) * .8f, 1.65f, 1.4f)); if (!all && force != null && d.Now == Dragon.State.Watching && Time.frameCount % 72 == 0) force.Invoke(d, new object[] { Blows.First(s => !seen.Contains(s)) }); }
                else Stand(g, cam, new(0, 1.65f, Mathf.MoveTowards(cam.transform.position.z, d.Heart.z - 1.2f, Time.deltaTime * .8f)));
                var eye = cam.transform.position; Shoot(cam, new(6.5f, 2.2f, 1.5f), d.Heart + Vector3.back, "dragon", 12); cam.transform.SetPositionAndRotation(eye, Quaternion.identity); if (walk == 0 || t < walk + 4) return;
                Note(close >= Room, $"the dragon's body stays {Room:F2} m from your head ({close:F2} m, {nearBy})"); Note(limb >= Room, $"so do its head, legs, wings and tail, but for the paws in a live claw or slam ({limb:F2} m, {nearLimb})"); Note(Blows.All(seen.Contains), "it used every attack meanwhile: " + string.Join(", ", seen)); Note(!failed, "no errors"); Hull.Show(false); Done(bad.Count == 0 ? 0 : 1);
            }
        }
        catch (System.Exception x) { Debug.LogException(x); Done(1); }
    }

    static void Stand(Game g, Camera cam, Vector3 at) => cam.transform.SetPositionAndRotation(at, Quaternion.identity);
    static void Shoot(Camera cam, Vector3 from, Vector3 to, string name, int every) { if (Time.frameCount % every != 0) return; cam.transform.position = from; cam.transform.LookAt(to); cam.targetTexture = rt; cam.Render(); WorldBuilder.Snap(rt, SessionState.GetString(Flag, ""), $"hull_{name}_{shot++:0000}"); cam.targetTexture = null; }

    static void Near(Dragon d, Vector3 eye)
    {
        if (d.Now is Dragon.State.Landing or Dragon.State.Stunned or Dragon.State.Dead) return; var h = d.Shape; h.Place(); bool hot = live != null && (bool)live.GetValue(d); string now = d.Now.ToString(); if (!hot && wait < limb) { limb = wait; nearLimb = waits; } wait = 9;
        for (int i = 0; i < h.Count; i++)
        {
            string n = h.Bone(i); float gap = Hull.Gap(h.now[i], eye, eye, out _, out _, out _); if (n is "Hips" or "Spine" or "Chest" or "Ribs" or "Neck1" or "Neck2" or "Neck3" || n.EndsWith("Upper")) { if (gap < close) { close = gap; nearBy = $"{n} while {now}"; } continue; }
            bool strikes = now switch { "Clawing" or "Slamming" => n.EndsWith("ForeFoot") || n.Contains("ForeClaw"), _ => false }; if (hot && strikes) continue;
            if (strikes) { if (gap < wait) { wait = gap; waits = $"{n} while {now}"; } } else if (gap < limb) { limb = gap; nearLimb = $"{n} while {now}"; }
        }
    }

    static void Crowd()
    {
        Enemy a = who[0], b = who[2]; a.transform.position = b.transform.position + new Vector3(.1f, 0, 0); for (int i = 0; i < 40; i++) { a.SendMessage("FixedUpdate"); b.SendMessage("FixedUpdate"); }
        var apart = (a.transform.position - b.transform.position).magnitude; Note(apart > .5f, $"two enemies in one spot step apart ({apart:F2} m)"); var eye = Game.Now.player.Head; b.transform.position = new(eye.x + .1f, 0, eye.z); for (int i = 0; i < 20; i++) b.SendMessage("FixedUpdate"); var gap = b.transform.position - eye; gap.y = 0; Note(gap.magnitude > .45f, $"an enemy backs out of you ({gap.magnitude:F2} m)");
    }

    static void Measure(string name, SkinnedMeshRenderer skin, byte[] cloth, Hull h, bool big)
    {
        var mesh = new Mesh(); skin.BakeMesh(mesh, true); var to = skin.transform.localToWorldMatrix; var raw = mesh.vertices; var w = skin.sharedMesh.boneWeights; var names = skin.bones.Select(b => b.name).ToArray(); var P = raw.Select(p => to.MultiplyPoint3x4(p)).ToArray(); var tri = skin.sharedMesh.GetTriangles(0); h.Place();
        bool Soft(int i) { if (cloth == null || i >= cloth.Length || cloth[i] == 0) return false; string n = names[w[i].boneIndex0]; return n == "Strand" || n.EndsWith("Chest") || n.EndsWith("Hips") || n.EndsWith("UpperLeg"); }
        var body = Enumerable.Range(0, P.Length).Where(i => !Soft(i)).ToArray(); var outs = body.Select(i => h.Clear(P[i], Hull.All, out _, out _)).OrderBy(d => d).ToArray(); float grow = big ? Tuning.DragonSize : 1, slip = big ? .03f * grow : .01f, past = outs.Count(d => d > slip) * 100f / outs.Length;
        Note(past < (big ? 6 : 5), $"{name}: {h.Count} shapes, {past:F2}% of {outs.Length} vertices lie more than {slip * 100:F0} cm outside, the worst {outs[^1] * 100:F1} cm");
        if (big) { float solid = 0, wing = 0; foreach (int i in body) { float d = h.Clear(P[i], Hull.All, out _, out _); if (names[w[i].boneIndex0].Contains("Wing")) wing = Mathf.Max(wing, d); else solid = Mathf.Max(solid, d); } Note(h.Count <= 250 && solid < .09f * grow, $"{name}: at most 250 shapes, solid parts at worst {solid * 100:F1} cm outside, wings {wing * 100:F1} cm"); }

        var faces = Enumerable.Range(0, tri.Length / 3).Where(i => !Soft(tri[i * 3])).ToArray(); var points = new List<Vector3>(); foreach (int f in faces) { Vector3 a = P[tri[f * 3]], b = P[tri[f * 3 + 1]], c = P[tri[f * 3 + 2]]; int n = Mathf.Min(10, 1 + Mathf.CeilToInt(Mathf.Max((a - b).magnitude, Mathf.Max((b - c).magnitude, (c - a).magnitude)) / (big ? .08f : .04f))); for (int x = 0; x <= n; x++) for (int y = 0; x + y <= n; y++) points.Add((a * x + b * y + c * (n - x - y)) / n); }
        float cell = big ? .4f : .15f; var grid = new Dictionary<Vector3Int, List<Vector3>>(); foreach (var p in points) { var k = Vector3Int.FloorToInt(p / cell); if (!grid.TryGetValue(k, out var l)) grid[k] = l = new(); l.Add(p); }
        float Far(Vector3 p) { var k = Vector3Int.FloorToInt(p / cell); float d = cell; for (int x = -1; x < 2; x++) for (int y = -1; y < 2; y++) for (int z = -1; z < 2; z++) if (grid.TryGetValue(k + new Vector3Int(x, y, z), out var l)) foreach (var q in l) d = Mathf.Min(d, (q - p).magnitude); return d; }
        var air = new List<float>(); for (int i = 0; i < h.Count; i++) for (int s = 0; s < 30; s++) { var f = Random.onUnitSphere * (h.now[i].far * 1.2f) + h.now[i].mid; Hull.Gap(h.now[i], f, f, out _, out var on, out _); if (h.Clear(on, Hull.All, out _, out _) > -.003f) air.Add(Far(on)); }
        float empty = air.Average() * 100; Note(empty < (big ? 9 * grow : 4), $"{name}: the shapes stand {empty:F1} cm off the skin on average");

        const int Many = 200; float size = big ? 16 : 4; int over = 0, under = 0; for (int s = 0; s < Many; s++)
        {
            var n = Random.onUnitSphere; var b = Vector3.Cross(n, Mathf.Abs(n.y) < .9f ? Vector3.up : Vector3.right).normalized; var go = Vector3.Cross(n, b); var top = P[body[0]]; foreach (int i in body) if (Vector3.Dot(P[i] - top, n) > 0) top = P[i];
            bool Hits(float off) { var c = top + n * off; return h.Sweep(c - (go + b) * size, c - (go - b) * size, c + (go - b) * size, c + (go + b) * size, .004f, Hull.All, out _); } if (Hits(.03f)) over++; if (!Hits(-.03f)) under++;
        }
        float o = over * 100f / Many, u = under * 100f / Many; Note(o <= (big ? 25 : 12) && u <= (big ? 5 : 2), $"{name}: a blade 3 cm outside the outline misses {100 - o:F0}% of the time and 3 cm inside it hits {100 - u:F0}%"); Object.Destroy(mesh);
    }
    static void Done(int code) { EditorApplication.update -= Step; SessionState.EraseString(Flag); if (Application.isBatchMode) EditorApplication.Exit(code); else EditorApplication.ExitPlaymode(); }
}
