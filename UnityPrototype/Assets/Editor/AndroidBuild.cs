#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
namespace ColorSortArabic.Editor
{
    public static class AndroidBuild
    {
        [MenuItem("Color Sort/Build Android APK")]
        public static void Build()
        {
            PrototypeSceneSetup.EnsureForBuild();
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android,BuildTarget.Android);
            PlayerSettings.companyName="ColorSortArabic"; PlayerSettings.productName="فرز الألوان";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,"com.colorsortarabic.game");
            PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
            PlayerSettings.defaultInterfaceOrientation=UIOrientation.Portrait;
            Directory.CreateDirectory("build/Android");
            var options=new BuildPlayerOptions {
                scenes=new[]{"Assets/Scenes/ColorSort.unity"},
                locationPathName=Path.Combine("build/Android","ColorSortArabic.apk"),
                target=BuildTarget.Android, options=BuildOptions.None
            };
            BuildReport report=BuildPipeline.BuildPlayer(options);
            if(report.summary.result!=BuildResult.Succeeded)
                throw new System.Exception("Android build failed: "+report.summary.result+
                    " with "+report.summary.totalErrors+" error(s).");
        }
    }
}
#endif