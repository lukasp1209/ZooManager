using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ZooRummel.Editor
{
    public static class ProjectSetup
    {
        const string ScenePath = "Assets/Scenes/Zoo.unity";

        [MenuItem("Zoo Rummel/1 - Szene vorbereiten")]
        public static void Prepare()
        {
            foreach (var path in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Resources/Nature" }))
            {
                var importer = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(path)) as TextureImporter;
                if (importer == null || (importer.npotScale == TextureImporterNPOTScale.None && !importer.mipmapEnabled && importer.wrapMode == TextureWrapMode.Clamp)) continue;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }
            if (!File.Exists(ScenePath))
            {
                Directory.CreateDirectory("Assets/Scenes");
                var active = SceneManager.GetActiveScene();
                bool replaceEmpty = SceneManager.sceneCount == 1 && string.IsNullOrEmpty(active.path) && !active.isDirty;
                if (!replaceEmpty)
                    for (int i = 0; i < SceneManager.sceneCount; i++)
                        if (string.IsNullOrEmpty(SceneManager.GetSceneAt(i).path))
                            throw new System.InvalidOperationException("Bitte die offene ungespeicherte Szene zuerst speichern. Deine Arbeit bleibt unverändert.");
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, replaceEmpty ? NewSceneMode.Single : NewSceneMode.Additive);
                EditorSceneManager.SaveScene(scene, ScenePath);
                if (!replaceEmpty) EditorSceneManager.CloseScene(scene, true);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            PlayerSettings.companyName = "ZooManager";
            PlayerSettings.productName = "Zoo Rummel";
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 800;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultIsNativeResolution = true;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = false;
            AssetDatabase.SaveAssets();
            Debug.Log("Zoo vorbereitet. Play drücken oder über Zoo Rummel einen Windows-Build erzeugen.");
        }

        [MenuItem("Zoo Rummel/2 - Windows-Build")]
        public static void BuildWindows()
            => BuildWindowsPlayer("Builds/Windows/ZooRummel.exe", BuildOptions.None);

        public static void BuildSmokeWindows()
            => BuildWindowsPlayer("Builds/Smoke/ZooRummel.exe", BuildOptions.Development);

        public static void BuildWindowsAndSmoke()
        {
            BuildSmokeWindows();
            BuildWindows();
        }

        static void BuildWindowsPlayer(string output, BuildOptions options)
        {
            Prepare();
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath }, target = BuildTarget.StandaloneWindows64,
                locationPathName = output, options = options
            });
            if (result.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("Windows-Build fehlgeschlagen: " + result.summary.result);
        }
    }
}
