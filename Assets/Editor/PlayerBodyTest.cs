using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Checks that the unseen player body is hit when it should be and missed when it should be.
public static class PlayerBodyTest
{
    static void Check(bool ok, string what) { Debug.Log($"MISFORGED body test: {(ok ? "pass" : "FAIL")} - {what}"); if (!ok) throw new System.Exception("Body test failed: " + what); }

    [MenuItem("Misforged/Test Player Hitboxes")]
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Courtyard.unity"); Check(Object.FindFirstObjectByType<PlayerBody>() is { } own && own.head == Camera.main.transform && own.floor, "the scene's player has a body tied to the headset and the floor");
        var b = new GameObject("test").AddComponent<PlayerBody>(); var ahead = Quaternion.identity; const float dt = 1 / 72f; PlayerBody.Part part; Vector3 at;
        void Stand(Vector3 eye, Quaternion look) { b.Moved(); b.eyes = 1.6f; b.Track(eye, look, 0, dt); b.Track(eye, look, 0, dt); }
        // a level swing from right to left at a height, reaching z, in a number of frames
        bool Swing(float y, int frames, float z = -.3f) { for (int i = 0; i < frames; i++) { Vector3 H(int k) => new(Mathf.Lerp(.9f, -.9f, (float)k / frames), y, .9f); Vector3 T(int k) => new(H(k).x, y, z); if (b.Hit(H(i), T(i), H(i + 1), T(i + 1), .01f, out part, out at)) return true; } part = PlayerBody.Part.None; return false; }

        Stand(new(0, 1.6f, 0), ahead);
        Check(Swing(1.58f, 12) && part == PlayerBody.Part.Head, "a swing at eye height hits the head");
        Check(Swing(1.25f, 12) && part == PlayerBody.Part.Chest, "a swing at chest height hits the chest"); Check(Swing(.95f, 12) && part == PlayerBody.Part.Belly, "a low swing hits the belly");
        Check(Swing(1.25f, 1), "a swing that crosses the whole body in one frame still hits"); Check(!Swing(1.85f, 12), "a swing over the head misses"); Check(!Swing(1.25f, 12, .45f), "a swing that stops short misses");
        foreach (int fps in new[] { 20, 72, 120 }) for (float y = .8f; y < 1.7f; y += .02f) if (Swing(y, Mathf.Max(1, fps / 8)) != Swing(y, 1)) Check(false, $"same result at {fps} frames per second, height {y:F2}"); Check(true, "the frame rate doesn't change what hits");
        Stand(new(0, 1.05f, .05f), ahead); Check(!Swing(1.35f, 12), "ducking lets a head-height swing pass over"); Check(Swing(1.03f, 12), "a duck doesn't make you untouchable");
        Stand(new(0, 1.6f, 0), ahead); for (int i = 0; i < 20; i++) b.Track(new(.3f * i / 19, 1.6f - .06f * i / 19, 0), Quaternion.Euler(0, 0, -15f * i / 19), 0, dt); Vector3 up = new(-.06f, 2.2f, 0), down = new(-.06f, 1.5f, 0); Check(!b.Hit(up + Vector3.forward * .5f, down + Vector3.forward * .5f, up, down, .01f, out _, out _), "leaning aside dodges an overhead cut to the head");
        Check(b[PlayerBody.Part.Belly].b.x < .22f, "the hips stay behind while you lean"); for (int i = 0; i < 200; i++) b.Track(new(.3f, 1.6f, 0), ahead, 0, dt); Check(Mathf.Abs(b[PlayerBody.Part.Belly].b.x - .3f) < .02f, "the hips follow once you step");
        Stand(new(0, 1.6f, 0), ahead); b.Track(new(0, 1.6f, .5f), ahead, 0, dt); Check(b.Hit(new(-1, 1.3f, .25f), new(1, 1.3f, .25f), new(-1, 1.3f, .25f), new(1, 1.3f, .25f), .01f, out _, out _), "running through a held blade hits");
        Stand(new(0, 1.6f, 0), ahead); b.Track(new(float.NaN, 0, 0), ahead, 0, dt); Check(Swing(1.25f, 12), "losing tracking keeps the last good body"); b.Track(Vector3.zero, ahead, 0, dt); Check(Swing(1.25f, 12), "a headset reporting the floor is ignored");
        Vector3 s0 = new(0, 1.3f, 6), s1 = new(0, 1.3f, -6); Check(b.Hit(s0, s0, s1, s1, .08f, out part, out at) && Mathf.Abs(at.z) < .4f, "a spell that crosses 12 m in one frame hits, at the right spot");
        Stand(new(0, 1.6f, 0), Quaternion.Euler(70, 0, 0)); Check(Swing(1.25f, 12), "looking down doesn't move the body away"); Stand(new(0, 1.15f, 0), ahead); Check(Swing(.85f, 12), "sitting down still leaves a body to hit");
        var watch = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < 1000; i++) Swing(1.9f, 1); Debug.Log($"MISFORGED body test: one full-speed miss takes {watch.Elapsed.TotalMilliseconds:F0} microseconds on this PC"); Object.DestroyImmediate(b.gameObject);
    }
}
