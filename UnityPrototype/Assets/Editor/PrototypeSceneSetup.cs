#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using ColorSortArabic.Runtime;

namespace ColorSortArabic.Editor
{
    [InitializeOnLoad]
    internal static class PrototypeSceneSetup
    {
        private const string ScenePath="Assets/Scenes/ColorSort.unity";
        static PrototypeSceneSetup(){EditorApplication.delayCall+=EnsureScene;}
        [MenuItem("Color Sort/Repair Play Scene")]
        private static void EnsureScene()
        {
            if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;
            if(!AssetDatabase.IsValidFolder("Assets/Scenes"))AssetDatabase.CreateFolder("Assets","Scenes");
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath)==null)
            {
                Scene scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                new GameObject("Color Sort Game").AddComponent<ColorSortGame>();
                EditorSceneManager.SaveScene(scene,ScenePath);
            }
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
            AssetDatabase.SaveAssets();
        }
        public static void EnsureForBuild()
        {
            EnsureScene();
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath)==null)
                throw new System.InvalidOperationException("Color Sort scene was not created.");
        }
    }
}
#endif