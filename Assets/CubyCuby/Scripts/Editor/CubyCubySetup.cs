using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CubyCuby.EditorTools
{
    // CUBYCUBY > Setup: crea (o rehace) la escena. La primera vez que se abre el proyecto se ejecuta solo.
    [InitializeOnLoad]
    public static class CubyCubySetup
    {
        private const string ScenePath = "Assets/CubyCuby/Scenes/Game.unity";

        static CubyCubySetup() => EditorApplication.delayCall += FirstRun;

        private static void FirstRun()
        {
            if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode || File.Exists(ScenePath)) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += FirstRun; return; }
            Setup();
        }

        [MenuItem("CUBYCUBY/Setup (escena)", priority = 0)]
        public static void Setup()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var eye = new GameObject("Main Camera") { tag = "MainCamera" };
            eye.AddComponent<Camera>().backgroundColor = new Color32(164, 214, 245, 255);
            eye.AddComponent<AudioListener>();
            new GameObject("Game").AddComponent<CubyCubyGame>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log($"[CubyCuby] Escena lista en {ScenePath}. Ponga la ventana Game en vertical (1080×1920) y pulse Play.");
        }
    }

    /// Los modelos de Blender: legibles desde codigo (los sellos se giran segun su silueta), sin animacion ni luces.
    public class CubyCubyModels : AssetPostprocessor
    {
        private void OnPreprocessModel()
        {
            if (!assetPath.StartsWith("Assets/CubyCuby/Resources/Models/")) return;
            var importer = (ModelImporter)assetImporter;
            importer.isReadable = true;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.importCameras = importer.importLights = importer.importBlendShapes = false;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
        }
    }
}
