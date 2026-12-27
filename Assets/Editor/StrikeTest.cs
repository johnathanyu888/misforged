using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class StrikeTest
{
    static void Check(bool ok, string what) { Debug.Log($"MISFORGED strike test: {(ok ? "pass" : "FAIL")} - {what}"); if (!ok) throw new System.Exception("Strike test failed: " + what); }
    const string Flag = "MisforgedStrike"; const float Most = 1.5f;
    public static void Film() { GameBuilder.Build(); EditorSceneManager.OpenScene("Assets/Scenes/Courtyard.unity"); var a = System.Environment.GetCommandLineArgs(); SessionState.SetString(Flag, a[System.Array.IndexOf(a, "-shots") + 1]); EditorApplication.EnterPlaymode(); }
    [InitializeOnLoadMethod] static void Resume() { if (SessionState.GetString(Flag, "") != "") EditorApplication.update += Step; }
    static int frame; static RenderTexture rt; static System.Collections.IEnumerator play; static bool failed; static Vector3 eye = new(0, 1.62f, -1.6f), look = new(0, 1.1f, .2f); static float peak; static string worst = "nothing";
    static void Step()
    {
        if (!EditorApplication.isPlaying || Time.frameCount == frame) return; frame = Time.frameCount; if (!Game.Now) return;
        try { if (play == null) { Time.captureDeltaTime = 1 / 72f; QualitySettings.SetQualityLevel(0); rt = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; Application.logMessageReceived += (m, t, k) => { if (k == LogType.Exception && !t.Contains("UnityEditor.Search")) failed = true; }; play = Story(); } if (!play.MoveNext()) { Debug.Log($"MISFORGED strike test: worst overdraw {peak:F2} screens in {worst}"); Check(peak < Most, $"never more than {Most} screens of effects"); Check(!failed, "no errors"); Done(0); } }
        catch (System.Exception x) { Debug.LogException(x); Done(1); }
    }
    static void Shoot(string name) { var c = Camera.main; c.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye)); c.targetTexture = rt; c.Render(); WorldBuilder.Snap(rt, SessionState.GetString(Flag, ""), "strike_" + name); float over = Overdraw(c); if (over > 1.2f) Debug.Log($"MISFORGED strike test: {over:F2} screens in {name}"); if (over > peak) { peak = over; worst = name; } c.targetTexture = null; }
    static float Overdraw(Camera c)
    {
        const int W = 64, H = 36; long hits = 0; foreach (var f in Effects.Now.GetComponentsInChildren<MeshFilter>())
        {
            var v = f.sharedMesh.vertices; var t = f.sharedMesh.triangles; for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 a = c.WorldToViewportPoint(v[t[i]]), b = c.WorldToViewportPoint(v[t[i + 1]]), d = c.WorldToViewportPoint(v[t[i + 2]]); if (a.z < .05f || b.z < .05f || d.z < .05f) continue; float Side(Vector3 p, Vector3 q, float x, float y) => (q.x - p.x) * (y - p.y) - (q.y - p.y) * (x - p.x);
                int x0 = Mathf.Max(0, (int)(Mathf.Min(a.x, b.x, d.x) * W)), x1 = Mathf.Min(W - 1, (int)(Mathf.Max(a.x, b.x, d.x) * W)), y0 = Mathf.Max(0, (int)(Mathf.Min(a.y, b.y, d.y) * H)), y1 = Mathf.Min(H - 1, (int)(Mathf.Max(a.y, b.y, d.y) * H));
                for (int x = x0; x <= x1; x++) for (int y = y0; y <= y1; y++) { float px = (x + .5f) / W, py = (y + .5f) / H, s = Side(a, b, px, py), r = Side(b, d, px, py), q = Side(d, a, px, py); if (s >= 0 && r >= 0 && q >= 0 || s <= 0 && r <= 0 && q <= 0) hits++; }
            }
        }
        return hits / (float)(W * H);
    }
    static void Done(int code) { EditorApplication.update -= Step; SessionState.EraseString(Flag); if (Application.isBatchMode) EditorApplication.Exit(code); else EditorApplication.ExitPlaymode(); }

    static int landed; static Hit Slash(Enemy e, Vector3 at) { Vector3 hilt = at + new Vector3(.62f, .05f, -.45f), tip = at + new Vector3(.62f, .02f, .30f), go = Vector3.left * .09f; for (int i = 0; i < 16; i++) { var h = e.Strike(hilt, tip, hilt + go, tip + go, Vector3.right, 1 / 90f); hilt += go; tip += go; if (h != Hit.None) return h; } return Hit.None; }

    static System.Collections.IEnumerator Story()
    {
        var g = Game.Now; var fx = Effects.Now; var p = g.player; p.enabled = false; p.sword.gameObject.SetActive(false); g.rounds.Wounded += _ => g.rounds.health = Rounds.Full; yield return null; yield return null;
        void Clear() { foreach (var e in g.rounds.Alive.ToArray()) if (e) Object.Destroy(e.gameObject); g.rounds.Alive.Clear(); }
        Enemy Foe(string who, float z, bool still) { Clear(); var e = Enemy.Make(g.Foe(who), who, g.hot, p, g.rounds, new Vector3[] { new(0, 0, z) }); g.rounds.Alive.Add(e); if (still) e.held = 99; return e; }
        System.Collections.IEnumerator Watch(string name, System.Action<int> each = null) { for (int f = 1; f <= 48; f++) { each?.Invoke(f); yield return null; if (f is 1 or 3 or 6 or 12 or 24 or 48) Shoot($"{name}_{f:00}"); } Check(Time.timeScale == 1, name + " gives time back"); }
        foreach (var who in Enemy.Kinds.Keys.ToArray())
        {
            foreach (var part in new[] { "chest", "forearm", "shield" }) { var e = Foe(who, .1f, true); yield return null; yield return null; if (part == "shield" && !e.rig.shield) continue; var hit = Slash(e, part == "chest" ? e.Chest : part == "shield" ? e.rig.shield.position : e.rig.foreR.position); Debug.Log($"MISFORGED strike test: {who} {part} gives {hit}"); if (hit == Hit.None) continue; var (at, way) = (e.Where, e.Way); var w = Watch($"{who}_{part}_{hit}", f => { if (f == 1) fx.Land(hit, at, way); }); landed++; while (w.MoveNext()) yield return null; }
            var dying = Foe(who, .1f, true); yield return null; yield return null; { var w = Watch(who + "_kill", f => { if (f == 1) dying.Harm(999, Vector3.forward); }); while (w.MoveNext()) yield return null; }
            var live = Foe(who, .3f, false); for (int f = 0; f < 72 * 4; f++) { p.transform.position = new(0, p.transform.position.y, -1.6f); if (live && live.Alive && f % 8 == 0) Shoot($"{who}_attack_{f:000}"); yield return null; }
        }
        Check(landed >= 6, $"blades reach every kind ({landed})"); Clear(); eye = new(0, 1.62f, -3); look = new(0, 1, 0);
        var acts = new (string name, System.Action<int> go)[] { ("parry", f => { if (f == 1) fx.Land(Hit.Clang, new(0, 1.3f, -1.6f), new Vector3(3, 4, 0)); }), ("slam", f => { if (f == 1) fx.Slam(Vector3.zero, 1.6f, true); }), ("gust", f => { if (f == 1) fx.Gust(Vector3.zero, Vector3.back, 1.5f); }), ("snap", f => { if (f == 1) fx.Snap(new(0, 1.5f, 0), Vector3.back); }), ("breath_across", f => fx.Breathe(new(-3, 2.3f, 1.5f), new(1, -.12f, -.2f), Time.deltaTime)), ("breath_at_you", f => fx.Breathe(new(0, 2.3f, 3), eye - new Vector3(.3f, 2.4f, 3), Time.deltaTime)) };
        foreach (var (name, go) in acts) { var w = Watch(name, go); while (w.MoveNext()) yield return null; for (int i = 0; i < 90; i++) yield return null; }
        for (int mix = 1; mix < 16; mix++) { int m = mix; var w = Watch("spell_" + Elements.All[m].name, f => { if (f == 1) fx.Launched(m, new(-.8f, 1.2f, -1.8f), new(1, -.7f, 2), 1); if (f == 10) { fx.Break(m, Vector3.up * .02f, Vector3.up * .7f, 36, 3, .42f); fx.Impact(m, Vector3.up * .02f, Vector3.forward, 1, true); } }); while (w.MoveNext()) yield return null; for (int i = 0; i < 90; i++) yield return null; }
        fx.flashes = false; for (int i = 0; i < 40; i++) yield return null; fx.Land(Hit.Cut, new(0, 1.2f, -1), new Vector3(-9, 0, 0)); fx.Snap(new(0, 1.5f, 0), Vector3.back); fx.Impact(Elements.Fire, Vector3.zero, Vector3.forward, 1, true); fx.Launched(1, new(0, 1, -1), Vector3.forward, 1); Check(fx.Flashing == 0, "no bright flashes when they are turned off"); fx.flashes = true; for (int i = 0; i < 60; i++) yield return null;
    }
}
