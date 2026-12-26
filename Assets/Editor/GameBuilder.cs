using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// Gathers the models the game needs while playing into Resources/Game. Run again after the props or gauntlets are rebaked.
public static class GameBuilder
{
    [MenuItem("Misforged/Build Game")]
    public static void Build()
    {
        const string art = "Assets/Art/"; var im = (ModelImporter)AssetImporter.GetAtPath(art + "Models/Props.fbx"); if (!im.isReadable) im.SaveAndReimport();
        Material Mat(string n) => AssetDatabase.LoadAssetAtPath<Material>(art + "Materials/" + n + ".mat");
        var g = new GameObject("Game"); var c = g.AddComponent<Game>(); c.sword = AssetDatabase.LoadAllAssetsAtPath(art + "Models/Props.fbx").OfType<Mesh>().First(m => m.name == "SwordStarter"); c.swordMat = Mat("PropsSmall"); c.gauntletMat = Mat("Gauntlet"); c.hot = Mat("Ember"); c.gauntlet = AssetDatabase.LoadAssetAtPath<GameObject>(art + "Models/Gauntlet.fbx");
        if (!c.sword || !c.swordMat || !c.gauntletMat || !c.hot || !c.gauntlet) throw new System.Exception("Game is missing a model or material");
        Directory.CreateDirectory("Assets/Resources"); PrefabUtility.SaveAsPrefabAsset(g, "Assets/Resources/Game.prefab"); Object.DestroyImmediate(g); Debug.Log("MISFORGED game: built Resources/Game");
    }
}
