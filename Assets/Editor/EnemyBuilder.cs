using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Turns the enemy models into prefabs whose hanging clothes can be cut, and tests the cutting.
public static class EnemyBuilder
{
    const string Models = "Assets/Art/Models/", Out = "Assets/Art/Enemies/";

    [MenuItem("Misforged/Build Enemies")]
    public static void Build()
    {
        Directory.CreateDirectory(Out);
        foreach (var n in WorldBuilder.Enemies)
        {
            var im = (ModelImporter)AssetImporter.GetAtPath(Models + n + ".fbx"); if (!im.isReadable) im.SaveAndReimport();
            var g = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Models + n + ".fbx")); var skin = g.GetComponentInChildren<SkinnedMeshRenderer>(); if (!skin) { Object.DestroyImmediate(g); continue; }
            skin.sharedMaterial = WorldBuilder.HeroMat(n); skin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var c = g.AddComponent<Garment>(); c.skin = skin; c.cloth = Hanging(skin, n, out int sheets); PrefabUtility.SaveAsPrefabAsset(g, Out + n + ".prefab"); Object.DestroyImmediate(g); Debug.Log($"MISFORGED enemy: {n} has {sheets} hanging pieces");
        }
    }

    // Finds sheets that hang: one bone, open edges, thin, longer than 15 cm, not metal and not on the head.
    static byte[] Hanging(SkinnedMeshRenderer skin, string name, out int sheets)
    {
        var m = skin.sharedMesh; var p = m.vertices; var uv = m.uv; var w = m.boneWeights; var t = m.triangles; var mark = new byte[p.Length]; sheets = 0;
        var pic = new Texture2D(2, 2); pic.LoadImage(File.ReadAllBytes("Assets/Art/Textures/" + name + "_n.png"));
        var spot = new Dictionary<Vector3Int, int>(); var id = p.Select(q => { var k = Vector3Int.RoundToInt(q * 20000); if (!spot.TryGetValue(k, out int i)) spot[k] = i = spot.Count; return i; }).ToArray();
        var up = Enumerable.Range(0, spot.Count).ToArray(); int Root(int i) { while (up[i] != i) i = up[i] = up[up[i]]; return i; }
        for (int i = 0; i < t.Length; i += 3) { up[Root(id[t[i]])] = Root(id[t[i + 1]]); up[Root(id[t[i + 1]])] = Root(id[t[i + 2]]); }
        var world = skin.transform.localToWorldMatrix; var bones = skin.bones;
        foreach (var part in Enumerable.Range(0, t.Length / 3).GroupBy(i => Root(id[t[i * 3]])))
        {
            var pts = part.SelectMany(i => new[] { t[i * 3], t[i * 3 + 1], t[i * 3 + 2] }).Distinct().ToArray(); int bone = w[pts[0]].boneIndex0;
            if (pts.Any(i => w[i].boneIndex0 != bone || w[i].weight0 < .99f) || bones[bone].name.EndsWith("Head")) continue;
            var edges = new Dictionary<(int, int), int>(); foreach (int i in part) for (int e = 0; e < 3; e++) { int a = id[t[i * 3 + e]], b = id[t[i * 3 + (e + 1) % 3]]; var k = a < b ? (a, b) : (b, a); edges[k] = edges.GetValueOrDefault(k) + 1; }
            if (!edges.Values.Contains(1) || pts.Average(i => pic.GetPixelBilinear(uv[i].x, uv[i].y).a) > .15f) continue;
            var q = pts.Select(i => world.MultiplyPoint3x4(p[i])).ToArray(); float top = q.Max(a => a.y), low = q.Min(a => a.y); if (top - low < .15f) continue;
            var mid = q.Aggregate(Vector3.zero, (a, b) => a + b) / q.Length; float thin = Enumerable.Range(0, 12).Min(k => { var d = Quaternion.Euler(k / 4 * 10 - 10, k % 4 * 45, 0) * Vector3.forward; return Mathf.Sqrt(q.Average(a => Mathf.Pow(Vector3.Dot(a - mid, d), 2))); }); if (thin > .055f) continue;
            sheets++; for (int i = 0; i < pts.Length; i++) mark[pts[i]] = (byte)(q[i].y > top - Mathf.Max(.02f, (top - low) * .08f) ? 2 : 1);
        }
        Object.DestroyImmediate(pic); return mark;
    }

    static float Area(Mesh m, Matrix4x4 to, System.Func<int, bool> want) { var v = m.vertices; var t = m.triangles; float s = 0; for (int i = 0; i < t.Length; i += 3) if (want(t[i])) s += Vector3.Cross(to.MultiplyVector(v[t[i + 1]] - v[t[i]]), to.MultiplyVector(v[t[i + 2]] - v[t[i]])).magnitude / 2; return s; }
    static void Check(bool ok, string what) { Debug.Log($"MISFORGED cut test: {(ok ? "pass" : "FAIL")} - {what}"); if (!ok) throw new System.Exception("Cut test failed: " + what); }

    /// Cuts real enemies with real sword swings, checks the result, and films it. Args after -shots: output folder.
    public static void Test()
    {
        Build(); QualitySettings.SetQualityLevel(0); EditorSceneManager.OpenScene("Assets/Scenes/Courtyard.unity"); var args = System.Environment.GetCommandLineArgs(); string dir = args[System.Array.IndexOf(args, "-shots") + 1]; var cam = Camera.main; Object.FindFirstObjectByType<World>().SendMessage("OnEnable");
        var rt = new RenderTexture(960, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt; Garment who = null;
        // A model changed after its first picture isn't redrawn in this mode, so take the picture of a frozen copy of the real cut mesh.
        void Look(string n, Vector3 p, Vector3 at, float fov) { var frozen = new Mesh(); var copy = new GameObject("copy"); if (who) { who.skin.BakeMesh(frozen, true); copy.transform.SetPositionAndRotation(who.skin.transform.position, who.skin.transform.rotation); copy.transform.localScale = who.skin.transform.lossyScale; copy.AddComponent<MeshFilter>().sharedMesh = frozen; copy.AddComponent<MeshRenderer>().sharedMaterial = who.skin.sharedMaterial; who.skin.enabled = false; } Shoot(n, p, at, fov); Object.DestroyImmediate(copy); Object.DestroyImmediate(frozen); }
        void Shoot(string n, Vector3 p, Vector3 at, float fov) { cam.transform.position = p; cam.transform.LookAt(at); cam.fieldOfView = fov; cam.Render(); WorldBuilder.Snap(rt, dir, n); }
        Garment Spawn(string n, float turn) { var g = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Out + n + ".prefab")); g.transform.rotation = Quaternion.Euler(0, turn, 0); return who = g.GetComponent<Garment>(); }
        // hilt and tip move along a straight line; the blade points the way "blade" says
        List<Scrap> Swing(Garment g, Vector3 a, Vector3 b, Vector3 blade) { for (int i = 0; i <= 10; i++) { var p = Vector3.Lerp(a, b, i / 10f); g.Sweep(p, p + blade); } return g.EndSweep(); }

        var k = Spawn("Knight", 0); var to = k.skin.transform.localToWorldMatrix; var whole = k.skin.sharedMesh; float cloth = Area(whole, to, i => k.cloth[i] > 0), steel = Area(whole, to, i => k.cloth[i] == 0); Check(cloth > .5f, $"the knight has {cloth:F2} m2 of hanging cloth");
        Check(Swing(k, new(-1, 1, 2), new(1, 1, 2), Vector3.up * .8f).Count == 0 && k.skin.sharedMesh == whole, "a swing through empty air changes nothing");
        var slit = Swing(k, new(.05f, .30f, -.75f), new(.05f, .55f, -.75f), Vector3.forward * .7f); Check(slit.Count == 0 && k.skin.sharedMesh.triangles.Length > whole.triangles.Length, "a short upright poke leaves a slit and nothing falls");
        Look("cut_slit", new(.7f, 1.2f, -2.3f), new(0, .85f, 0), 46); Object.DestroyImmediate(k.gameObject);

        foreach (var (n, a, b, eye, at) in new[] { ("Knight", new Vector3(-.75f, .95f, -.75f), new Vector3(.75f, .45f, -.75f), new Vector3(.9f, 1.25f, -2.5f), new Vector3(0, .80f, -.1f)), ("Bandit", new Vector3(.75f, 1.05f, -.75f), new Vector3(-.75f, .70f, -.75f), new Vector3(-.9f, 1.25f, -2.5f), new Vector3(0, .80f, -.1f)) })
        {
            var g = Spawn(n, 0); to = g.skin.transform.localToWorldMatrix; whole = g.skin.sharedMesh; cloth = Area(whole, to, i => g.cloth[i] > 0); steel = Area(whole, to, i => g.cloth[i] == 0); var blade = new Vector3(0, .02f, .66f);        // reaches through the cape and stops at the back of the legs
            Look($"cut_{n}_0", eye, at, 46); var off = Swing(g, a, b, blade); var cb = new Bounds(); bool first = true; var bk = new Mesh(); g.skin.BakeMesh(bk, true); var bv = bk.vertices; for (int i = 0; i < g.cloth.Length; i++) if (g.cloth[i] > 0) { var q = to.MultiplyPoint3x4(bv[i]); if (q.z > -.05f) continue; if (first) { cb = new Bounds(q, Vector3.zero); first = false; } cb.Encapsulate(q); } Debug.Log($"MISFORGED cut test: cloth behind {n} spans {cb.min} to {cb.max}, crossed {Garment.LastEdges} edges"); Check(off.Count >= 1, $"a near miss behind the {n} cuts off {off.Count} piece(s)");
            var left = g.skin.sharedMesh; int old = whole.vertexCount; float now = Area(left, to, i => i >= old || g.cloth[i] > 0), fell = off.Sum(s => Area(s.GetComponent<MeshFilter>().sharedMesh, Matrix4x4.identity, _ => true));
            Check(Mathf.Abs(now + fell - cloth) < cloth * .01f, $"no cloth is lost: {cloth:F3} m2 before, {now:F3} on the enemy and {fell:F3} falling"); Check(Mathf.Abs(Area(left, to, i => i < old && g.cloth[i] == 0) - steel) < 1e-3f, "the body is untouched");
            for (int f = 1; f <= 40; f++) { foreach (var s in off) for (int i = 0; i < 4; i++) s.Step(1 / 80f); Look($"cut_{n}_{f}", eye, at, 46); }
            Check(off.All(s => s.GetComponent<Renderer>().bounds.max.y < .15f), "the piece ends up lying on the floor");
            var watch = System.Diagnostics.Stopwatch.StartNew(); Swing(g, a + Vector3.up * .15f, b + Vector3.up * .15f, blade); Debug.Log($"MISFORGED cut test: one more cut took {watch.Elapsed.TotalMilliseconds:F1} ms on this PC"); foreach (var s in Object.FindObjectsByType<Scrap>(FindObjectsSortMode.None)) Object.DestroyImmediate(s.gameObject); Object.DestroyImmediate(g.gameObject);
        }
    }
}
