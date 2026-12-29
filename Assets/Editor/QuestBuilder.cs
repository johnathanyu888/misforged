using System.IO;
using System.Linq;
using System.Xml;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.XR.Management;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Hands.OpenXR;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;
using UnityEngine.XR.OpenXR.Features.MetaQuestSupport;

public class QuestBuilder : IProcessSceneWithReport, IPreprocessBuildWithReport, IPostGenerateGradleAndroidProject
{
    static bool quest; public int callbackOrder => 10000;

    public static void Apk()
    {
        const string file = "Builds/Misforged-Quest3.apk"; var all = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Android).AssignedSettings; var before = all.activeLoaders.ToList(); quest = true; string old = PlayerSettings.bundleVersion; PlayerSettings.bundleVersion = Game.Version;
        try
        {
            Directory.CreateDirectory("Assets/XR/Loaders"); const string at = "Assets/XR/Loaders/OpenXRLoader.asset"; var loader = AssetDatabase.LoadAssetAtPath<OpenXRLoader>(at); if (!loader) { loader = ScriptableObject.CreateInstance<OpenXRLoader>(); AssetDatabase.CreateAsset(loader, at); }
            FeatureHelpers.RefreshFeatures(BuildTargetGroup.Android); var set = OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Android); foreach (var f in set.GetFeatures()) f.enabled = f is HandTracking or FoveatedRenderingFeature or MetaQuestFeature or MetaHandTrackingAim; set.renderMode = OpenXRSettings.RenderMode.SinglePassInstanced; EditorUtility.SetDirty(set);
            if (!set.GetFeature<HandTracking>() || !set.GetFeature<MetaQuestFeature>()) throw new System.Exception("the Quest or hand tracking feature is missing"); if (!all.TrySetLoaders(new() { loader })) throw new System.Exception("OpenXR could not be chosen"); AssetDatabase.SaveAssets();
            EditorUserBuildSettings.exportAsGoogleAndroidProject = false; EditorUserBuildSettings.buildAppBundle = false; Directory.CreateDirectory("Builds");
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(), locationPathName = file, target = BuildTarget.Android }).summary;
            Debug.Log($"MISFORGED quest: APK {r.result}, {r.totalSize / 1048576} MB, {r.totalErrors} errors"); if (r.result != BuildResult.Succeeded) throw new System.Exception("Quest build failed");
        }
        finally { quest = false; PlayerSettings.bundleVersion = old; all.TrySetLoaders(before); AssetDatabase.SaveAssets(); }
    }

    public void OnPreprocessBuild(BuildReport report) { foreach (var p in PluginImporter.GetAllImporters()) if (quest && p.isNativePlugin && p.assetPath.Contains("com.bytedance.pico")) p.SetIncludeInBuildDelegate(_ => false); else if (p.assetPath.EndsWith("LoaderForUnitySDK.aar")) p.SetIncludeInBuildDelegate(_ => !quest); }
    public void OnProcessScene(Scene scene, BuildReport report) { if (quest) foreach (var root in scene.GetRootGameObjects()) foreach (var m in root.GetComponentsInChildren<ByteDance.PICO.XR.PXR_Manager>(true)) Object.DestroyImmediate(m); }

    public void OnPostGenerateGradleAndroidProject(string path)
    {
        if (!quest) return; const string uri = "http://schemas.android.com/apk/res/android"; foreach (var each in Directory.GetFiles(path, "AndroidManifest.xml", SearchOption.AllDirectories)) { var page = new XmlDocument(); page.Load(each); var eyes = page.DocumentElement.ChildNodes.OfType<XmlElement>().Where(e => e.GetAttribute("name", uri) is "com.oculus.permission.EYE_TRACKING" or "oculus.software.eye_tracking").ToList(); if (eyes.Count == 0) continue; foreach (var e in eyes) e.ParentNode.RemoveChild(e); page.Save(each); } string file = path + "/src/main/AndroidManifest.xml"; var doc = new XmlDocument(); doc.Load(file); var top = doc.DocumentElement;
        XmlElement Need(string tag, string name) { foreach (XmlElement e in top.GetElementsByTagName(tag)) if (e.GetAttribute("name", uri) == name) return e; var made = doc.CreateElement(tag); made.SetAttribute("name", uri, name); top.AppendChild(made); return made; }
        Need("uses-permission", "com.oculus.permission.HAND_TRACKING"); Need("uses-permission", "com.picovr.permission.HAND_TRACKING"); Need("uses-feature", "oculus.software.handtracking").SetAttribute("required", uri, "true"); foreach (var (name, value) in new[] { ("pvr.app.type", "vr"), ("handtracking", "1") }) { var tag = doc.CreateElement("meta-data"); tag.SetAttribute("name", uri, name); tag.SetAttribute("value", uri, value); top.GetElementsByTagName("application")[0].AppendChild(tag); } doc.Save(file);
    }
}
