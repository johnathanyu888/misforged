using System.Collections;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class LookTest
{
    const string Flag = "MisforgedLooks"; static int frame; static RenderTexture rt; static float t0; static GameObject[] balls; static bool failed;
    public static void Film() { GameBuilder.Build(); EditorSceneManager.OpenScene("Assets/Scenes/Courtyard.unity"); var a = System.Environment.GetCommandLineArgs(); SessionState.SetString(Flag, a[System.Array.IndexOf(a, "-shots") + 1]); EditorApplication.EnterPlaymode(); }
    public static void World() { SessionState.SetBool(Flag + "W", true); Film(); }
    static int shot; static float at0;
    static void Tour(Game g, Camera c)
    {
        var cam = c.transform; if (rt == null) { Time.captureDeltaTime = 1 / 30f; QualitySettings.SetQualityLevel(0); rt = new RenderTexture(1500, 860, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; g.player.enabled = false; g.player.sword.gameObject.SetActive(false); g.player.left.glove.gameObject.SetActive(false); g.player.right.glove.gameObject.SetActive(false); at0 = Time.time; }
        float t = Time.time - at0; int[] tiers = { 0, 1, 3, 5, 7, 8 }; int want = Mathf.FloorToInt(t / .8f); if (want < 12) { if (want * 2 % 2 == 0 && shot <= want && t > want * .8f + .5f) { Take(want < 6 ? "yard" : "keep", tiers[want % 6]); } else if (t % .8f < .05f) g.world.Woken(tiers[want % 6]); return; }
        if (shot == 12) { g.world.Woken(2); g.world.Woken(3, true); shot++; at0 = Time.time - 9.7f; } t = Time.time - at0 - 9.7f; if (t > (shot - 12) * .55f && shot < 19) Take("surge", shot); if (shot >= 19) { EditorApplication.update -= Step; SessionState.EraseString(Flag); SessionState.EraseBool(Flag + "W"); EditorApplication.Exit(0); }
        void Take(string n, int k) { var (p, q) = (cam.position, cam.rotation); cam.position = new(0, 1.65f, -3.5f); cam.LookAt(n == "keep" ? new Vector3(-6, 3, -12) : new Vector3(0, 3.4f, 12)); if (n == "keep") cam.position = new(3, 1.65f, 5); c.targetTexture = rt; float f = c.fieldOfView; c.fieldOfView = 78; c.Render(); c.fieldOfView = f; c.targetTexture = null; WorldBuilder.Snap(rt, SessionState.GetString(Flag, ""), $"world_{shot:00}_{n}{k}"); cam.SetPositionAndRotation(p, q); shot++; }
    }
    [InitializeOnLoadMethod] static void Resume() { if (SessionState.GetString(Flag, "") != "") EditorApplication.update += Step; }
    static void Step()
    {
        if (!EditorApplication.isPlaying || Time.frameCount == frame) return; frame = Time.frameCount; var g = Game.Now; if (!g) return; var c = Camera.main; var cam = c.transform; if (SessionState.GetBool(Flag + "W", false)) { Tour(g, c); return; } var from = new Vector3(0, 1.5f, -3);
        if (balls == null) { Time.captureDeltaTime = 1 / 72f; QualitySettings.SetQualityLevel(0); rt = new RenderTexture(2200, 1320, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; g.player.enabled = false; g.player.sword.gameObject.SetActive(false); g.player.left.glove.gameObject.SetActive(false); g.player.right.glove.gameObject.SetActive(false); balls = Enumerable.Range(1, 15).Select(m => { var b = Spell.Ball("e" + m, m, .15f); b.GetComponent<Living>().held = true; return b; }).ToArray(); t0 = Time.time; }
        int n = Time.frameCount; if (Time.time > t0 + .8f && n % 6 == 0) { var (p, q) = (cam.position, cam.rotation); cam.SetPositionAndRotation(from, Quaternion.identity); c.targetTexture = rt; c.Render(); WorldBuilder.Snap(rt, SessionState.GetString(Flag, ""), $"look_{n:000}"); c.targetTexture = null; cam.SetPositionAndRotation(p, q); }
        Vector3 Seat(int m) => from + new Vector3(((m - 1) % 5 - 2) * .30f, (1 - (m - 1) / 5) * .29f, .82f); float moved = Mathf.Clamp(Time.time - t0 - .9f, 0, 9) * 7.5f;
        for (int m = 1; m < 16; m++) { balls[m - 1].transform.position = Seat(m) + new Vector3(Mathf.Sin(moved), Mathf.Sin(moved * 2) * .5f, 0) * .075f; Spell.Paint(balls[m - 1].GetComponent<MeshRenderer>(), m, 0, .5f); if (Random.value < Time.deltaTime * 14) Effects.Now?.Wisp(m, balls[m - 1].transform.position + Random.insideUnitSphere * .05f, Vector3.up * .25f + Random.insideUnitSphere * .2f, .09f); }
        if (Time.time > t0 + 1.9f) { EditorApplication.update -= Step; SessionState.EraseString(Flag); EditorApplication.Exit(0); }
    }
}
