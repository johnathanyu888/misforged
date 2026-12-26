using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// Builds the courtyard scene from the art files. Menu: Misforged > Build World.
public static class WorldBuilder
{
    const string Art = "Assets/Art/", Scene = "Assets/Scenes/Courtyard.unity";

    internal static readonly string[] Enemies = { "Skeleton", "Goblin", "HauntedArmor", "Bandit", "Knight", "Wizard", "Dragon" };

    class Import : AssetPostprocessor
    {
        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(Art)) return;
            var m = (ModelImporter)assetImporter;
            m.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription; m.importAnimation = false; m.animationType = Enemies.Append("Gauntlet").Contains(Path.GetFileNameWithoutExtension(assetPath)) ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None; m.avatarSetup = ModelImporterAvatarSetup.NoAvatar; m.optimizeGameObjects = false;
            m.importTangents = ModelImporterTangents.CalculateMikk; m.importNormals = ModelImporterNormals.Import; m.indexFormat = ModelImporterIndexFormat.Auto; m.isReadable = Enemies.Append("Props").Contains(Path.GetFileNameWithoutExtension(assetPath));      // clothes are cut while playing
            m.importLights = m.importCameras = false; m.generateSecondaryUV = false;
        }
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Art)) return;
            var t = (TextureImporter)assetImporter; string n = Path.GetFileNameWithoutExtension(assetPath);
            bool data = n.EndsWith("_n") || n is "Light" or "Noise" or "Shade";
            t.sRGBTexture = !data; t.alphaIsTransparency = false; t.mipMapsPreserveCoverage = n == "Leaf"; t.alphaTestReferenceValue = .42f; t.mipmapEnabled = true; t.anisoLevel = n.StartsWith("Floor") || n.StartsWith("Dirt") || n == "Grass" ? 4 : 2; t.maxTextureSize = n is "Leaf" or "Relief_n" or "Tree_c" or "Tree_n" ? 4096 : 2048; if (n is "Relief_n" or "Shade") t.wrapMode = TextureWrapMode.Clamp;
            if (n is "Gear" or "Gear_n") { var q = new TextureImporterSettings(); t.ReadTextureSettings(q); q.textureShape = TextureImporterShape.Texture2DArray; q.flipbookColumns = 1; q.flipbookRows = 6; t.SetTextureSettings(q); t.maxTextureSize = 4096; }
            t.wrapMode = n == "Light" ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            t.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Android", overridden = true, maxTextureSize = t.maxTextureSize, format = data ? TextureImporterFormat.ASTC_5x5 : TextureImporterFormat.ASTC_6x6 });
        }
    }

    static Texture2D Tex(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "Textures/" + n + ".png");
    static Material Mat(string name, string shader, params (string, object)[] set)
    {
        string path = Art + "Materials/" + name + ".mat"; var sh = Shader.Find("Misforged/" + shader); var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
        m.shader = sh;
        foreach (var (k, v) in set)
            if (v is Texture t) m.SetTexture(k, t); else if (v is Vector4 q) m.SetVector(k, q); else if (v is Color c) m.SetColor(k, c); else m.SetFloat(k, System.Convert.ToSingle(v));
        EditorUtility.SetDirty(m); return m;
    }
    static Material Surface(string n, string tex, float bump, float gloss, float metal, float moss, float wet = 0, float age = 0, float deep = 0) =>
        Mat(n, "World", ("_Color", Tex(tex)), ("_Detail", Tex(tex + "_n")), ("_Light", Tex("Light")), ("_Bump", bump), ("_Gloss", gloss), ("_Metal", metal), ("_Moss", moss), ("_Wet", wet), ("_Age", age), ("_Deep", deep));

    static Material Surface(string n, string color, string detail, float bump, float gloss) =>       // one of a kind, with its own unwrapped pictures: no tiling moss, age or depth
        Mat(n, "World", ("_Color", Tex(color)), ("_Detail", Tex(detail)), ("_Light", Tex("Light")), ("_Bump", bump), ("_Gloss", gloss), ("_Metal", 0f), ("_Moss", 0f), ("_Wet", 0f), ("_Age", 0f), ("_Deep", 0f));

    static Material GearMat() => Mat("Gear", "Gear", ("_Color", AssetDatabase.LoadAssetAtPath<Texture2DArray>(Art + "Textures/Gear.png")), ("_Detail", AssetDatabase.LoadAssetAtPath<Texture2DArray>(Art + "Textures/Gear_n.png")), ("_Power", 2f));
    // Characters and hero props carry their own two pictures; everything else shares Gear.
    internal static Material HeroMat(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "Textures/" + n + "_c.png") == null ? GearMat() : Mat(n, "Hero", ("_Color", Tex(n + "_c")), ("_Detail", Tex(n + "_n")), ("_Bump", 1f), ("_Power", 3f));
    static readonly string[] Big = { "ForgingBox", "ForgingSlab", "WaterBarrel", "SwordRack", "Bell", "TrainingDummy", "MoltenPool" };
    static Material PropMat(string n) => HeroMat(Big.Contains(n) ? "PropsBig" : n.StartsWith("Ore") || n.StartsWith("Ingot") || n.StartsWith("Wood") || n.StartsWith("Crystal") ? "PropsRaw" : "PropsSmall");
    static GameObject Prop(Transform root, string name, Vector3 at, float turn = 0)
    {
        var mesh = AssetDatabase.LoadAllAssetsAtPath(Art + "Models/Props.fbx").OfType<Mesh>().First(m => m.name == name); var g = Put(root, name, mesh, PropMat(name)); g.transform.SetLocalPositionAndRotation(at, Quaternion.Euler(0, turn, 0)); return g;
    }
    // Two pictures of the whole valley taken from the lake, one at night and one at sunrise. The water mirrors them, so it needs no second camera.
    // shortcut: uncompressed, about 16 MB in memory; compress to ASTC if headset memory gets tight
    static void Mirror(Material water)
    {
        var w = Object.FindFirstObjectByType<World>(); var g = new GameObject("Mirror"); var c = g.AddComponent<Camera>(); var at = new Vector3(6, -41.5f, 285); g.transform.position = at; c.nearClipPlane = 1; c.farClipPlane = 6000; c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Color.black;
        foreach (var (n, wake) in new[] { ("_Night", 0f), ("_Dawn", 1f) })
        {
            w.courtyard = w.valley = w.sky = wake; w.SendMessage("OnEnable"); var m = new Cubemap(512, TextureFormat.RGBA32, true) { name = "Mirror" + n, wrapMode = TextureWrapMode.Clamp }; if (!c.RenderToCubemap(m)) throw new System.Exception("mirror picture failed"); m.Apply(true);
            string p = Art + "Textures/Mirror" + n + ".asset"; AssetDatabase.DeleteAsset(p); AssetDatabase.CreateAsset(m, p); water.SetTexture(n, m);
        }
        w.courtyard = w.valley = w.sky = 0; w.SendMessage("OnEnable"); water.SetVector("_Eye", at); EditorUtility.SetDirty(water); Object.DestroyImmediate(g);
    }
    static Mesh Save(Mesh m, string name) { string p = Art + "Models/" + name + ".asset"; m.name = name; AssetDatabase.DeleteAsset(p); AssetDatabase.CreateAsset(m, p); return m; }
    static GameObject Put(Transform root, string name, Mesh mesh, Material mat)
    {
        var g = new GameObject(name); g.transform.SetParent(root, false); g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; Quiet(r); return g;
    }
    static void Quiet(Renderer r) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion; }

    [MenuItem("Misforged/Build World")]
    public static void Build()
    {
        AssetDatabase.Refresh();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.skybox = null; RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = Color.black; RenderSettings.fog = false;
        var root = new GameObject("World").transform; root.gameObject.AddComponent<World>();
        var noise = Tex("Noise");
        var mats = new Dictionary<string, Material> {
            ["Floor"] = Surface("Floor", "Floor", 1.4f, 1.1f, 0, 1, .8f, .8f, .035f), ["Masonry"] = Surface("Masonry", "Masonry", 1.5f, .9f, 0, 1, 0, 1, .05f), ["Stone"] = Surface("Stone", "Stone", 1.4f, .7f, 0, .8f, 0, .8f, .015f), ["Scan"] = Surface("Scan", "Scan", 1.2f, .6f, 0, .25f, 0, .5f),
            ["Wood"] = Surface("Wood", "Wood", 1.5f, .8f, 0, .3f, 0, .8f, .01f), ["Metal"] = Surface("Metal", "Metal", 1, 1, 1, 0), ["Bark"] = Surface("Bark", "Bark", 1.8f, .7f, 0, .8f, 0, .6f, .02f), ["Tree"] = Surface("Tree", "Tree_c", "Tree_n", 1.25f, .45f), ["Bough"] = Surface("Bough", "Bough_c", "Bough_n", 1.25f, .45f), ["Ink"] = Surface("Ink", "Stone", 0, 0, 0, 0),
            ["Ember"] = Mat("Ember", "Glow", ("_Power", 2.7f), ("_Rune", 0f)), ["Glow"] = Mat("Glow", "Glow", ("_Power", 4f), ("_Rune", 0f)), ["Sigil"] = Mat("Sigil", "Glow", ("_Power", 1.5f), ("_Rune", 1f)),
            ["Leaf"] = Mat("Leaf", "Foliage", ("_Color", Tex("Leaf")), ("_Detail", Tex("Leaf_n")), ("_Cloth", 0f), ("_Wind", 1f)), ["Cloth"] = Mat("Cloth", "Foliage", ("_Color", Tex("Cloth")), ("_Cloth", 1f), ("_Wind", 1.5f)),
            ["Turf"] = Mat("Turf", "Foliage", ("_Turf", Tex("Grass")), ("_Noise", noise), ("_Color", Tex("Leaf")), ("_Detail", Tex("Leaf_n")), ("_Cloth", 0f), ("_Wind", 1f), ("_Up", 1f)), ["Bloom"] = Mat("Bloom", "Foliage", ("_Color", Tex("Leaf")), ("_Detail", Tex("Leaf_n")), ("_Cloth", 0f), ("_Wind", 1.2f), ("_Lum", .30f)), ["Pine"] = Mat("Pine", "Foliage", ("_Color", Tex("Leaf")), ("_Detail", Tex("Leaf_n")), ("_Cloth", 0f), ("_Wind", 0f), ("_Valley", 1f)), ["Land"] = Mat("Land", "Land", ("_Grass", Tex("Grass")), ("_GrassN", Tex("Grass_n")), ("_Pave", Tex("Floor")), ("_PaveN", Tex("Floor_n")), ("_Dirt", Tex("Dirt")), ("_DirtN", Tex("Dirt_n")), ("_RockN", Tex("Rock_n")), ("_Relief", Tex("Relief_n")), ("_Shade", Tex("Shade")), ("_Rock", Tex("Rock")), ("_Noise", noise)), ["Water"] = Mat("Water", "Water", ("_Waves", Tex("Waves_n"))), ["Far"] = Mat("Far", "Far", ("_Color", Tex("Masonry"))),
            ["Fall"] = Mat("Fall", "Veil", ("_Noise", noise), ("_Tint", new Color(.42f, .52f, .70f, .75f)), ("_Move", new Vector4(.6f, .5f, 0, -.10f)), ("_Sky", .35f), ("_Shape", 1f)) };
        var env = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Art + "Models/Environment.fbx"), root);
        env.transform.localRotation = Quaternion.Euler(0, 180, 0);
        foreach (var r in env.GetComponentsInChildren<MeshRenderer>())
        {
            Quiet(r); r.sharedMaterials = r.sharedMaterials.Select(m => mats[m.name.Split(' ', '.')[0]]).ToArray();
            GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.OccludeeStatic);
        }
        Put(root, "Sky", Save(Dome(), "SkyDome"), Mat("Sky", "Sky", ("_Noise", noise), ("_Photo", Tex("Sky")), ("_Moon", Tex("Moon"))));
        Put(root, "Mist", Save(MistSheets(), "Mist"), Mat("Mist", "Veil", ("_Noise", noise), ("_Tint", new Color(1, 1, 1, .26f)), ("_Move", new Vector4(5, .55f, .004f, .002f)), ("_Sky", 1f), ("_Shape", 0f)));
        Put(root, "Shafts", Save(Shafts(), "Shafts"), Mat("Shaft", "Veil", ("_Noise", noise), ("_Tint", new Color(.42f, .56f, .80f, .075f)), ("_Move", new Vector4(.35f, .22f, .010f, .006f)), ("_Sky", 0f), ("_Shape", 2f)));
        Put(root, "Sparks", Save(Sparks(), "Sparks"), Mat("Spark", "Spark", ("_Noise", noise)));

        var camp = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Art + "Models/Camp.fbx"), root); camp.transform.localRotation = Quaternion.Euler(0, 180, 0);
        foreach (var r in camp.GetComponentsInChildren<MeshRenderer>()) { Quiet(r); r.sharedMaterial = GearMat(); }
        var stone = Mat("Statue", "Hero", ("_Color", Tex("Knight_c")), ("_Detail", Tex("Knight_n")), ("_Rock", Tex("Stone")), ("_Bump", 1f), ("_Stone", 1f)); var knight = AssetDatabase.LoadAllAssetsAtPath(Art + "Models/Statue.fbx").OfType<Mesh>().First();
        foreach (int s in new[] { -1, 1 }) { var g = Put(root, "Stone Knight", knight, stone); g.transform.SetLocalPositionAndRotation(new(s * 7.35f, 1.28f, 8.7f), Quaternion.Euler(0, s * -142, 0)); g.transform.localScale = Vector3.one * 1.75f; }
        var ways = new GameObject("Ways In").transform; ways.SetParent(root, false);                                  // where enemies enter, and which way they face
        foreach (var (n, p, turn) in new[] { ("Iron Gate", new Vector3(0, -.4f, -21), 0f), ("Breach", new Vector3(-13.5f, -.4f, -16.5f), 40f), ("Broken Gate", new Vector3(3, 0, 24), 180f), ("Cold Forge", new Vector3(.2f, -.4f, -29.6f), 0f), ("West Door", new Vector3(-4.6f, -.4f, -20.8f), 90f), ("East Door", new Vector3(4.7f, -.4f, -18.2f), -90f), ("Far Road", new Vector3(0, -.4f, -40), 0f) }) { var g = new GameObject(n).transform; g.SetParent(ways, false); g.SetLocalPositionAndRotation(p, Quaternion.Euler(0, turn, 0)); }
        var low = new List<Vector3>(); var lt = new List<int>(); var lu = new List<Vector2>();
        foreach (var (x, y, z, s) in new[] { (0f, .16f, 0f, 9.3f) }) { int b = low.Count; foreach (var q in new Vector2[] { new(0, 0), new(1, 0), new(0, 1), new(1, 1) }) { low.Add(new(x + (q.x * 2 - 1) * s, y, z + (q.y * 2 - 1) * s)); lu.Add(q); } lt.AddRange(new[] { b, b + 2, b + 1, b + 1, b + 2, b + 3 }); }
        Put(root, "Low Mist", Save(Make(low, lt, lu), "LowMist"), Mat("LowMist", "Veil", ("_Noise", noise), ("_Tint", new Color(1, 1, 1, .15f)), ("_Move", new Vector4(.055f, 0, .022f, 0)), ("_Sky", 1f), ("_Shape", 3f)));

        // the forge corner, and the bell that starts a round
        Prop(root, "ForgingSlab", new(6.6f, 0, 1.6f), -70); Prop(root, "ForgingBox", new(6.7f, .86f, 1.3f), 110); Prop(root, "MoltenPool", new(6.7f, 1.13f, 1.3f), 110); Prop(root, "WaterBarrel", new(8.4f, 0, 2.9f)); Prop(root, "SwordRack", new(7.9f, 0, -3.6f), 125);
        Prop(root, "TrainingDummy", new(-6.6f, 0, -3.4f), 60); Prop(root, "Bell", new(3.9f, 0, 8.3f), 200);

        // the headset rig comes from PICO's template scene
        var sample = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Additive);
        foreach (var g in sample.GetRootGameObjects()) if (g.name.StartsWith("XR ")) UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(g, scene);
        EditorSceneManager.CloseScene(sample, true); EditorSceneManager.SetActiveScene(scene);
        var c = Camera.main; c.nearClipPlane = .05f; c.farClipPlane = 6000; c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Color.black; c.allowHDR = false; c.GetComponentInParent<Unity.XR.CoreUtils.XROrigin>().transform.position = new Vector3(0, 0, -3);
        var rig = c.GetComponentInParent<Unity.XR.CoreUtils.XROrigin>(); var body = rig.GetComponent<PlayerBody>(); if (!body) body = rig.gameObject.AddComponent<PlayerBody>(); body.head = c.transform; body.floor = rig.transform;
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) };
        Mirror(mats["Water"]); EditorSceneManager.SaveScene(scene, Scene); AssetDatabase.SaveAssets();
    }

    static Mesh Make(List<Vector3> v, List<int> t, List<Vector2> uv, List<Color> c = null, List<Vector4> k = null)
    {
        var m = new Mesh { indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; m.SetVertices(v); m.SetUVs(0, uv); if (c != null) m.SetColors(c); if (k != null) m.SetUVs(1, k); m.SetTriangles(t, 0); m.RecalculateBounds(); return m;
    }
    static Mesh Dome()
    {
        var v = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>(); const int N = 32, R = 10;
        for (int j = 0; j <= R; j++) for (int i = 0; i <= N; i++) { float a = i * Mathf.PI * 2 / N, e = Mathf.Lerp(-.45f, Mathf.PI / 2, j / (float)R); v.Add(new Vector3(Mathf.Cos(a) * Mathf.Cos(e), Mathf.Sin(e), Mathf.Sin(a) * Mathf.Cos(e))); uv.Add(default); }
        for (int j = 0; j < R; j++) for (int i = 0; i < N; i++) { int a = j * (N + 1) + i, b = a + N + 1; t.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 }); }
        var m = Make(v, t, uv); m.bounds = new Bounds(Vector3.zero, Vector3.one * 4000); return m;
    }
    static Mesh MistSheets()
    {
        var v = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>(); const int N = 40;
        foreach (var (r, lo, hi) in new[] { (930f, -46f, 96f), (520f, -45f, 14f), (300f, -44f, -14f), (170f, -44f, -22f) })
            for (int i = 0, b = v.Count; i <= N; i++) { float a = i * Mathf.PI * 2 / N; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * r; v.Add(d + Vector3.up * lo); v.Add(d + Vector3.up * hi); uv.Add(new(i / (float)N, 0)); uv.Add(new(i / (float)N, 1)); if (i < N) { int q = b + i * 2; t.AddRange(new[] { q, q + 1, q + 2, q + 2, q + 1, q + 3 }); } }
        return Make(v, t, uv);
    }
    static Mesh Shafts()
    {
        var v = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>(); var L = -new Vector3(-.1045f, .515f, .851f).normalized; var rng = new System.Random(3); float F(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        foreach (var x in new[] { -3f, -1.2f, .8f, 2.6f, 5.8f, -7.4f }) { var p = new Vector3(x, F(8.5f, 10), 12.5f); var s = Quaternion.AngleAxis(F(-25, 25), L) * Vector3.right * F(.8f, 1.5f); float len = 19; int b = v.Count; v.Add(p - s); v.Add(p + s); v.Add(p - s * 1.5f + L * len); v.Add(p + s * 1.5f + L * len); uv.AddRange(new Vector2[] { new(0, 0), new(1, 0), new(0, 1), new(1, 1) }); t.AddRange(new[] { b, b + 1, b + 2, b + 2, b + 1, b + 3 }); }
        return Make(v, t, uv);
    }
    // the art scripts save lights as rows of numbers in Blender axes (z up)
    static IEnumerable<float[]> Rows(string file, int width)
    {
        var n = File.ReadAllText(Art + "Models/" + file + ".json").Split(new[] { '[', ']', ',', '{', '}', ':', '"', ' ' }, System.StringSplitOptions.RemoveEmptyEntries).Skip(1).Select(s => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        for (int i = 0; i + width <= n.Length; i += width) yield return n.Skip(i).Take(width).ToArray();
    }
    static Mesh Sparks()
    {
        var v = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>(); var c = new List<Color>(); var k = new List<Vector4>(); var rng = new System.Random(5); float F(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        void Q(Vector3 p, int kind, float size, Color col, float h = 0) { int b = v.Count; float s = F(0, 1); foreach (var q in new Vector2[] { new(-1, -1), new(1, -1), new(-1, 1), new(1, 1) }) { v.Add(p); uv.Add(q); c.Add(col); k.Add(new(kind, s, size, h)); } t.AddRange(new[] { b, b + 2, b + 1, b + 1, b + 2, b + 3 }); }
        Color fire = new(1, .56f, .26f, .085f), teal = new(.62f, .95f, .85f, 1), gold = new(1, .78f, .45f, 1);
        foreach (var l in Rows("fires", 4))
        {
            var p = new Vector3(l[0], l[2], l[1]); float s = l[3];
            Q(p + Vector3.up * .35f, 1, s * 2.4f, new Color(1, .50f, .20f, .08f)); Q(p + Vector3.up * .25f, 1, s * 1.35f, new Color(1, .60f, .24f, .30f)); Q(p + Vector3.down * .06f, 0, s * .92f, Color.white);
            for (int j = 0; j < 4; j++) { float a = j * 1.57f + F(0, 1); Q(p + new Vector3(Mathf.Cos(a) * .20f * s, -.05f, Mathf.Sin(a) * .20f * s), 0, s * F(.42f, .66f), Color.white); }
            for (int j = 0; j < 16; j++) Q(p + Vector3.up * .4f, 4, F(.010f, .022f), new Color(1, .56f, .22f, .16f), F(1.8f, 4.2f)); Q(p + Vector3.up * .9f, 6, s * .7f, new Color(.30f, .28f, .30f, .20f), 3.2f);
        }
        for (int i = 0; i < 90; i++) { float a = F(0, 6.283f), r = 13 * Mathf.Sqrt(F(.05f, 1)); Q(new Vector3(r * Mathf.Cos(a), F(.4f, 5), r * Mathf.Sin(a)), 2, F(.018f, .04f), F(0, 1) < .6f ? gold : teal); }
        for (int i = 0; i < 130; i++) Q(new Vector3(F(-15, 5), F(3.4f, 9), F(-6, 6)), 3, F(.022f, .05f), Color.Lerp(new Color(1, .93f, .95f, 1), new Color(.98f, .72f, .82f, 1), F(0, 1)), F(3.4f, 9));       // blossom on the wind
        foreach (var l in Rows("lamps", 4)) Q(new(l[0], l[2] - .02f, l[1]), 1, .62f * l[3], new Color(1, .70f, .36f, .16f));
        foreach (var l in Rows("campfires", 5))
        {
            var p = new Vector3(l[0], l[2], l[1]); bool cold = l[4] > .5f; var tint = cold ? new Color(.55f, .34f, 1, .16f) : fire;
            Q(p + Vector3.up * .3f, 1, l[3] * 1.7f, tint); for (int n = 0; n < (cold ? 5 : 2); n++) Q(p + new Vector3(F(-.5f, .5f), -.05f, F(-.5f, .5f)) * l[3] * (cold ? .8f : .3f), 0, l[3] * F(.5f, .8f), cold ? new Color(.45f, .3f, 1, 1) : Color.white);
            for (int n = 0; n < (cold ? 16 : 6); n++) Q(p + Vector3.up * .3f, 4, F(.015f, .03f), tint, F(2, cold ? 6 : 3.6f));
            if (l[3] > .7f) for (int n = 0; n < 7; n++) Q(p + Vector3.up * .8f, 6, F(.9f, 1.5f), cold ? new Color(.30f, .24f, .52f, .30f) : new Color(.34f, .34f, .44f, .26f), F(7, 12));
        }
        for (int n = 0; n < 12; n++) Q(new Vector3(11.6f, 10.8f, 0), 6, F(1.0f, 1.7f), new Color(.40f, .36f, .44f, .30f), F(8, 13));                     // forge chimney
        for (int n = 0; n < 16; n++) Q(new Vector3(F(-9, 9), F(1.2f, 6.5f), F(-9, 11)), 5, F(1.6f, 3.4f), new Color(.80f, .88f, 1, .16f));                 // the wind itself, seen as thin silver lines
        foreach (var l in Rows("way", 4)) Q(new(l[0], l[2], l[1]), 1, l[3], new Color(1, .60f, .24f, .30f));                                            // torches along their road
        for (int n = 0; n < 16; n++) Q(new Vector3(F(-110, 120), F(2, 26), F(545, 600)), 6, F(16, 28), new Color(.34f, .26f, .40f, .30f), F(60, 110));       // smoke over the city
        Q(new Vector3(-14, 20, 560), 1, 150, new Color(1, .44f, .16f, .10f)); Q(new Vector3(-6, 84, 625), 1, 62, new Color(1, .42f, .14f, .16f));
        var m = Make(v, t, uv, c, k); m.bounds = new Bounds(new Vector3(0, 20, 0), new Vector3(1500, 400, 1500)); return m;
    }

    /// Renders fixed views so changes can be compared. Args after -shots: output folder.
    public static void Shots()
    {
        if (!File.Exists(Scene) || !System.Environment.GetCommandLineArgs().Contains("-keep")) Build(); else EditorSceneManager.OpenScene(Scene);
        QualitySettings.SetQualityLevel(0);                         // review with the headset's own settings, edge smoothing included
        var args = System.Environment.GetCommandLineArgs(); string dir = args[System.Array.IndexOf(args, "-shots") + 1]; Directory.CreateDirectory(dir);
        var cam = Camera.main; var w = Object.FindFirstObjectByType<World>(); var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt;
        var views = new (string n, Vector3 p, Vector3 at, float fov, float wake)[] {
            ("1_gate", new(0, 1.65f, -3.5f), new(0, 5.2f, 12), 72, 0), ("2_keep", new(0, 1.65f, 5), new(0, 4.8f, -12), 76, 0), ("3_forge", new(2, 1.65f, -1.5f), new(11, 2.4f, .5f), 66, 0),
            ("4_tree", new(1, 1.65f, -2), new(-11, 4.2f, 2), 74, 0), ("5_stone", new(-4.6f, 1.6f, 5.2f), new(-7.5f, 3.4f, 9.5f), 60, 0), ("6_vista", new(1, 1.7f, 12.5f), new(0, 1.5f, 60), 80, 0), ("7_dawn", new(0, 1.65f, -3.5f), new(0, 5.2f, 12), 72, 1), ("8_above", new(3, 15, -9), new(0, 1.5f, -30), 72, 0), ("9_breach", new(0, 1.65f, 0), new(-9.2f, 1.7f, -9.2f), 68, 0), ("a_camp", new(.6f, 1.7f, -15.6f), new(-.2f, 2.5f, -32), 78, 0), ("k6_smithy", new(-4.6f, 1.7f, -25.6f), new(3, 1.7f, -34), 74, 0), ("k7_pavilion", new(-1.6f, 1.7f, -28.5f), new(1.5f, 5.2f, -13), 80, 0), ("b_meadow", new(3, 1.5f, 19), new(-2, -6, 120), 74, 0), ("c_land", new(-70, 40, -90), new(0, -10, 260), 66, 0), ("k1_grass", new(4, .8f, 17.5f), new(1, -.1f, 24), 62, 0), ("k2_wall", new(6.8f, 1.6f, -7.2f), new(9.4f, 1.3f, -9.6f), 58, 0), ("k3_floor", new(-4, 1.2f, -5), new(-7, 0, -9), 60, 0), ("k4_trunk", new(-7.6f, 1.6f, 1), new(-11.5f, 2.2f, 1.6f), 66, 0), ("k5_road", new(1.2f, 1.6f, -56), new(-14, -.5f, -66), 66, 0), ("d_city", new(-20, 6, 250), new(-20, 42, 600), 50, 0) };
        foreach (var s in views)
        {
            w.courtyard = w.valley = w.sky = s.wake; w.SendMessage("OnEnable"); cam.transform.position = s.p; cam.transform.LookAt(s.at); cam.fieldOfView = s.fov; cam.Render();
            Snap(rt, dir, s.n);
        }
        int tris = 0, draws = 0; foreach (var f in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None)) for (int i = 0; i < f.sharedMesh.subMeshCount; i++) { tris += (int)f.sharedMesh.GetIndexCount(i) / 3; draws++; }
        Debug.Log($"MISFORGED world: {tris} triangles, {draws} draw calls");
        if (tris > 300000 || draws > 40) throw new System.Exception("World is over budget");
    }
    internal static void Snap(RenderTexture rt, string dir, string n) { RenderTexture.active = rt; var t = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); File.WriteAllBytes(Path.Combine(dir, n + ".jpg"), t.EncodeToJPG(90)); Object.DestroyImmediate(t); }

    /// Renders every enemy and prop in the courtyard, for review. Nothing is saved to the scene.
    public static void Lineup()
    {
        QualitySettings.SetQualityLevel(0); EditorSceneManager.OpenScene(Scene); var args = System.Environment.GetCommandLineArgs(); string dir = args[System.Array.IndexOf(args, "-shots") + 1]; var cam = Camera.main; var mat = GearMat();
        var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt; var w = Object.FindFirstObjectByType<World>(); w.SendMessage("OnEnable");
        void Look(string n, Vector3 p, Vector3 at, float fov) { cam.transform.position = p; cam.transform.LookAt(at); cam.fieldOfView = fov; cam.Render(); Snap(rt, dir, n); }
        GameObject Spawn(string n, Vector3 p, float turn) { var g = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Art + "Models/" + n + ".fbx")); g.transform.SetPositionAndRotation(p, Quaternion.Euler(0, turn, 0)); foreach (var r in g.GetComponentsInChildren<Renderer>()) { Quiet(r); r.sharedMaterial = HeroMat(n); if (r is SkinnedMeshRenderer k) k.updateWhenOffscreen = true; } return g; }
        var all = new List<GameObject>(); for (int i = 0; i < 6; i++) all.Add(Spawn(Enemies[i], new((i - 2.5f) * 1.25f, 0, -1), 0 + (2.5f - i) * 6));
        for (int i = 0; i < 6; i++) Stance.Apply(all[i], Enemies[i]);
        Look("e0_lineup", new(0, 1.5f, 4.2f), new(0, 1.0f, -1), 58); for (int i = 0; i < 6; i++) all[i].SetActive(false);
        for (int i = 0; i < 6; i++) { all[i].SetActive(true); all[i].transform.SetPositionAndRotation(new(0, 0, 0), Quaternion.Euler(0, 22, 0)); Look("e" + (i + 1) + "_" + Enemies[i], new(0, 1.3f, 2.1f), new(0, .98f, 0), 54); float hy = i == 1 ? .98f : 1.5f; Look("f" + (i + 1) + "_" + Enemies[i], new(-.28f, hy + .06f, .95f), new(0, hy - .06f, 0), 46); float fy = i == 1 ? 1.08f : 1.565f, fz = i == 1 ? .26f : .08f; Look("h" + (i + 1) + "_" + Enemies[i], new(.07f, fy + .01f, fz + .56f), new(.03f, fy - .01f, fz), 38); all[i].SetActive(false); }
        var d = Spawn("Dragon", new(0, 0, -2), 25); Look("e7_Dragon", new(2.2f, 1.7f, 5.6f), new(0, 2.5f, -2), 78); Look("f7_Dragon", new(2.6f, 3.2f, 3.4f), new(0, 3.9f, .6f), 62); d.SetActive(false);
        var gl = new[] { Spawn("Gauntlet", new(.13f, 1.40f, .25f), 0), Spawn("Gauntlet", new(-.13f, 1.40f, .25f), 0) }; gl[1].transform.localScale = new(-1, 1, 1); Look("m7_gauntlets", new(0, 1.78f, .02f), new(0, 1.40f, .32f), 50);      // as the player sees their own hands
        gl[1].SetActive(false); gl[0].transform.SetPositionAndRotation(new(0, 1.40f, .3f), Quaternion.Euler(-62, 35, 0)); Look("m8_gauntlet", new(0, 1.45f, .92f), new(0, 1.42f, .3f), 34); gl[0].SetActive(false);
        var props = AssetDatabase.LoadAllAssetsAtPath(Art + "Models/Props.fbx").OfType<Mesh>().OrderBy(m => m.name).ToArray(); var big = new[] { "ForgingBox", "ForgingSlab", "WaterBarrel", "SwordRack", "Bell", "TrainingDummy", "MoltenPool" };
        Look("p1_forge", new(4.2f, 1.65f, 0), new(8.4f, .9f, .9f), 70); Look("p2_bell", new(2.6f, 1.6f, 5.2f), new(3.9f, 1.1f, 8.3f), 56); Look("p3_dummy", new(-4.6f, 1.5f, -2.2f), new(-6.6f, 1, -3.4f), 56);
        foreach (var (shot, names) in new[] { ("m1_ores", "OreBronze OreIron OreSteel OreSkysteel"), ("m2_bars", "IngotBronze IngotIron IngotSteel IngotSkysteel"), ("m3_woods", "WoodPine WoodOak WoodYew WoodMoonwood"), ("m4_crystals", "CrystalCloudy CrystalClear CrystalBright"), ("m5_tools", "Pickaxe Hammer CarvingKnife SwordStarter"), ("m6_guards", "GuardBar GuardWings GuardRound") })
        {
            var root = new GameObject("tray").transform; var list = names.Split(' '); float step = 1.5f / list.Length;
            for (int i = 0; i < list.Length; i++)
            {   // side by side, left to right as the camera sees them, each turned to its best side
                var m = props.First(q => q.name == list[i]); var g = Put(root, m.name, m, PropMat(m.name)); float k = step * .84f / Mathf.Max(m.bounds.size.x, m.bounds.size.y, m.bounds.size.z);
                var turn = m.name.StartsWith("Wood") ? Quaternion.Euler(28, 0, 62) : m.name.StartsWith("Ingot") ? Quaternion.Euler(38, 24, 0) : m.name is "OreSkysteel" ? Quaternion.Euler(12, 165, 0) : m.name.StartsWith("Guard") ? Quaternion.Euler(m.name == "GuardRound" ? 70 : 22, 18, 0) : m.name is "Hammer" or "Pickaxe" ? Quaternion.Euler(0, 62, 24) : m.name is "CarvingKnife" ? Quaternion.Euler(0, 78, 40) : m.name is "SwordStarter" ? Quaternion.Euler(0, 0, 40) : Quaternion.Euler(8, 200, 0);
                g.transform.localScale = Vector3.one * k; g.transform.rotation = turn; g.transform.position = new Vector3(.75f - step * (i + .5f), 1.42f, .3f) - turn * (k * m.bounds.center);
            }
            Look(shot, new(0, 1.42f, 1.78f), new(0, 1.42f, 0), 32); Object.DestroyImmediate(root.gameObject);
        }
    }

    [MenuItem("Misforged/Build APK")]
    public static void Apk()
    {
        EditorUserBuildSettings.exportAsGoogleAndroidProject = false; EditorUserBuildSettings.buildAppBundle = false; Directory.CreateDirectory("Builds");
        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(), locationPathName = "Builds/Misforged.apk", target = BuildTarget.Android }).summary;
        Debug.Log($"MISFORGED world: APK {r.result}, {r.totalSize / 1048576} MB, {r.totalErrors} errors"); if (r.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) throw new System.Exception("APK build failed");
    }
}
