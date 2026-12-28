using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class HoldTest
{
    const string Flag = "MisforgedHold";
    public static void Film() { GameBuilder.Build(); EditorSceneManager.OpenScene("Assets/Scenes/Courtyard.unity"); var a = System.Environment.GetCommandLineArgs(); SessionState.SetString(Flag, a[System.Array.IndexOf(a, "-shots") + 1]); EditorApplication.EnterPlaymode(); }
    [InitializeOnLoadMethod] static void Resume() { if (SessionState.GetString(Flag, "") != "") EditorApplication.update += Step; }
    static int frame, wait, n; static RenderTexture rt;
    static void Step()
    {
        if (!EditorApplication.isPlaying || Time.frameCount == frame) return; frame = Time.frameCount; var g = Game.Now; if (!g) return;
        try
        {
            var p = g.player; var f = g.forge; if (!rt) { Time.captureDeltaTime = 1 / 72f; QualitySettings.SetQualityLevel(0); rt = new RenderTexture(640, 480, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; p.scripted = true; p.transform.position = new(5.75f, 0, 2.0f); }
            var items = new[] { f.hammer, f.knife, f.tongs, f.hammer, null, null, null }; if (n >= items.Length) { End(0); return; } var h = n == 2 ? p.Off : p.Arm; var i = items[n]; if (i) p.Unhand(); if (wait == 0 && i) i.Take(h); if (wait == 0 && n == 5) g.Plain();
            var fwd = Vector3.ProjectOnPlane(f.top.position - p.transform.position, Vector3.up).normalized; Vector3 at = p.Head + fwd * .5f + Vector3.down * .25f; var hold = Quaternion.LookRotation(Vector3.Cross(Vector3.down, fwd), fwd); if (i) { h.Place(at, Gauntlet.ForSword(hold, h.left, i.slant), .95f); } else if (n == 6) { p.scripted = false; h = p.Arm; at = h.palm; } else { h = p.Arm; h.palm = at; h.turn = Gauntlet.ForSword(hold, h.left); for (int k = 0; k < 5; k++) h.curl[k] = 1; p.sword.Hold(at, hold); }
            Camera.main.transform.rotation = Quaternion.LookRotation(fwd); if (!i) p.Off.Place(p.Head + Vector3.down, Quaternion.identity, .2f); if (++wait < 40) return; wait = 0; var side = Vector3.Cross(Vector3.up, fwd); var views = new[] { side * .34f, -side * .34f, Vector3.up * .34f + side * .02f, n == 6 ? p.Head - at : (p.Head - at).normalized * .42f, fwd * .30f + Vector3.up * .12f }; int v = 0;
            foreach (var way in views) { var c = Camera.main; var t = c.transform; var (q0, r0) = (t.position, t.rotation); float nearWas = c.nearClipPlane; c.nearClipPlane = .02f; t.SetPositionAndRotation(at + way, Quaternion.LookRotation(-way, Mathf.Abs(way.normalized.y) > .9f ? fwd : Vector3.up)); c.targetTexture = rt; c.Render(); WorldBuilder.Snap(rt, SessionState.GetString(Flag, ""), $"hold_{n}{v++}"); c.targetTexture = null; c.nearClipPlane = nearWas; t.SetPositionAndRotation(q0, r0); }
            if (i) { h.held = null; i.Drop(default); } n++;
        }
        catch (System.Exception x) { Debug.LogException(x); End(1); }
    }
    static void End(int code) { EditorApplication.update -= Step; SessionState.EraseString(Flag); if (Application.isBatchMode) EditorApplication.Exit(code); else EditorApplication.ExitPlaymode(); }
}
