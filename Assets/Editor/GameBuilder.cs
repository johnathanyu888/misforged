using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class GameBuilder
{
    [MenuItem("Misforged/Build Game")]
    public static void Build()
    {
        const string art = "Assets/Art/"; foreach (var f in new[] { "Props", "Gauntlet" }) { var im = (ModelImporter)AssetImporter.GetAtPath(art + "Models/" + f + ".fbx"); if (!im.isReadable) im.SaveAndReimport(); }
        Material Mat(string n) => AssetDatabase.LoadAssetAtPath<Material>(art + "Materials/" + n + ".mat");
        Material Own(string n) { var m = Mat(n); if (!m) AssetDatabase.CreateAsset(m = new Material(Shader.Find("Misforged/" + n)), art + "Materials/" + n + ".mat"); return m; }
        var g = new GameObject("Game"); var c = g.AddComponent<Game>(); c.sword = AssetDatabase.LoadAllAssetsAtPath(art + "Models/Props.fbx").OfType<Mesh>().First(m => m.name == "SwordStarter"); c.swordMat = Mat("PropsSmall"); c.gauntletMat = Mat("Gauntlet"); c.hot = Own("Cut"); c.woundMat = Own("Wound"); c.vialMat = Own("Vial"); c.streak = Own("Streak"); c.skin = Own("Skin"); c.bladeMat = Own("Blade"); c.timberMat = Own("Timber"); c.spellMat = Own("Spell"); c.slabMat = Own("Slab"); c.ghostMat = Own("Ghost"); c.pageMat = Own("Page"); c.riftMat = Own("Rift"); c.tearMat = Own("Tear"); c.edgeMat = Own("Edge"); c.haloMat = Own("Halo"); c.auraMat = Own("Aura"); c.surgeMat = Own("Surge"); c.voidMat = Own("Void"); c.clearMat = Own("Clear"); c.essenceMat = Own("Essence"); c.graceMat = Own("Grace"); c.lettersMat = Own("Letters"); c.gaugeMat = Own("Gauge"); c.fontBig = Font("Display"); c.fontSmall = Font("Body"); c.smeltMat = Own("Smelt"); c.shadeMat = Own("Shade"); foreach (var t in new[] { "_Color", "_Detail" }) c.slabMat.SetTexture(t, Mat("PropsBig").GetTexture(t)); c.moonMat = Mat("Moonwood"); if (!c.moonMat) { AssetDatabase.CreateAsset(c.moonMat = new Material(Shader.Find("Misforged/Timber")), art + "Materials/Moonwood.mat"); c.moonMat.SetFloat("_Moon", 1); } c.propsRaw = Mat("PropsRaw"); c.props = AssetDatabase.LoadAllAssetsAtPath(art + "Models/Props.fbx").OfType<Mesh>().ToArray(); c.foes = WorldBuilder.Enemies.Append("Dragon").Distinct().Select(n => AssetDatabase.LoadAssetAtPath<GameObject>(art + "Enemies/" + n + ".prefab")).ToArray(); c.walls = Walls(art + "Models/Walls.asset"); c.gauntlet = AssetDatabase.LoadAssetAtPath<GameObject>(art + "Models/Gauntlet.fbx");
        if (!c.sword || !c.swordMat || !c.gauntletMat || !c.hot || !c.gauntlet || c.foes.Any(f => !f)) throw new System.Exception("Game is missing a model or material");
        Directory.CreateDirectory("Assets/Resources"); PrefabUtility.SaveAsPrefabAsset(g, "Assets/Resources/Game.prefab"); Object.DestroyImmediate(g); Debug.Log($"MISFORGED game: built Resources/Game, walls are {c.walls.triangles.Length / 3} triangles");
    }

    static TMPro.TMP_FontAsset Font(string name)
    {
        string own = "Assets/Art/Fonts/" + name + ".ttf", from = File.Exists(own) ? own : "Assets/TextMesh Pro/Fonts/LiberationSans.ttf", path = "Assets/Art/Fonts/" + name + ".asset"; var had = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>(path); var font = AssetDatabase.LoadAssetAtPath<Font>(from); if (had && had.creationSettings.sourceFontFileName == from) return had; Directory.CreateDirectory("Assets/Art/Fonts");
        var a = TMPro.TMP_FontAsset.CreateFontAsset(font, 72, 9, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024, TMPro.AtlasPopulationMode.Dynamic, false); a.name = name; var all = new System.Text.StringBuilder(); for (char x = ' '; x <= '~'; x++) all.Append(x); if (!a.TryAddCharacters(all.ToString(), out string missing) && missing.Trim() != "") Debug.LogWarning("MISFORGED game: no letters for " + missing); a.atlasPopulationMode = TMPro.AtlasPopulationMode.Static; var made = a.creationSettings; made.sourceFontFileName = from; a.creationSettings = made;
        if (had) AssetDatabase.DeleteAsset(path); AssetDatabase.CreateAsset(a, path); a.atlasTexture.name = name + " atlas"; a.material.name = name + " material"; AssetDatabase.AddObjectToAsset(a.atlasTexture, a); AssetDatabase.AddObjectToAsset(a.material, a); AssetDatabase.SaveAssets(); return a;
    }

    static Mesh Walls(string path)
    {
        const string file = "Assets/Scenes/Courtyard.unity"; var scene = EditorSceneManager.GetSceneByPath(file); bool open = scene.isLoaded; if (!open) scene = EditorSceneManager.OpenScene(file, OpenSceneMode.Additive);
        var solid = new HashSet<string> { "Masonry", "Stone", "Scan", "Wood", "Metal", "Bark", "Tree", "Statue", "Gear", "PropsBig", "PropsSmall", "PropsRaw" }; var P = new List<Vector3>(); var T = new List<int>(); var seen = new Dictionary<Vector3, int>();
        foreach (var r in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MeshRenderer>()))
        {
            if (r.name is "TrainingDummy" or "ForgingBox" or "MoltenPool") continue; var m = r.GetComponent<MeshFilter>().sharedMesh; var v = m.vertices.Select(r.transform.TransformPoint).ToArray();
            for (int s = 0; s < m.subMeshCount; s++)
            {
                if (!solid.Contains(r.sharedMaterials[Mathf.Min(s, r.sharedMaterials.Length - 1)].name)) continue; var t = m.GetTriangles(s);
                for (int i = 0; i < t.Length; i += 3)
                {
                    var b = new Bounds(v[t[i]], Vector3.zero); b.Encapsulate(v[t[i + 1]]); b.Encapsulate(v[t[i + 2]]); if (b.max.y < .3f || b.min.y > 2.7f || b.min.x > 11 || b.max.x < -11 || b.min.z > 11 || b.max.z < -11) continue;
                    for (int k = 0; k < 3; k++) { var p = v[t[i + k]]; if (!seen.TryGetValue(p, out int n)) { seen[p] = n = P.Count; P.Add(p); } T.Add(n); }
                }
            }
        }
        if (!open) EditorSceneManager.CloseScene(scene, true); if (T.Count == 0) throw new System.Exception("the map has no walls");
        var w = AssetDatabase.LoadAssetAtPath<Mesh>(path); if (!w) AssetDatabase.CreateAsset(w = new Mesh(), path); w.Clear(); w.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; w.SetVertices(P); w.SetTriangles(T, 0); EditorUtility.SetDirty(w); AssetDatabase.SaveAssets(); return w;
    }
}
