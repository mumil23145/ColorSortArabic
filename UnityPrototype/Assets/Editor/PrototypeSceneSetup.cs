#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using ColorSortArabic.Prototype;

namespace ColorSortArabic.Editor
{
    /// <summary>
    /// Creates a minimal playable scene and registers it for Android builds.
    /// This runs only inside the Unity Editor.
    /// </summary>
    [InitializeOnLoad]
    internal static class PrototypeSceneSetup
    {
        private const string ScenePath = "Assets/Scenes/Prototype.unity";

        static PrototypeSceneSetup()
        {
            EditorApplication.delayCall += EnsurePrototypeScene;
        }

        public static void EnsureForBuild()
        {
            EnsurePrototypeScene();
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
                throw new System.InvalidOperationException("Prototype scene could not be created.");
        }

        [MenuItem("ColorSortArabic/Create or Repair Prototype Scene")]
        private static void EnsurePrototypeScene()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
                return;

            if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
                AssetDatabase.CreateFolder("Assets", "Scenes");

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var root = new GameObject("ColorSortArabic Prototype");
                root.AddComponent<PrototypeBootstrap>();
                EditorSceneManager.SaveScene(scene, ScenePath);
            }

            var scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };
            EditorBuildSettings.scenes = scenes;
            AssetDatabase.SaveAssets();
        }
    }
}
#endif
