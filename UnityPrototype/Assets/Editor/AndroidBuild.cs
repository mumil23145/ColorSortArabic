#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ColorSortArabic.Editor
{
    /// <summary>
    /// Reproducible Android APK entry point for the GameCI cloud build.
    /// </summary>
    public static class AndroidBuild
    {
        public static void Build()
        {
            PrototypeSceneSetup.EnsureForBuild();

            const string outputDirectory = "build/Android";
            Directory.CreateDirectory(outputDirectory);

            EditorUserBuildSettings.SwitchActiveBuildTarget(
                BuildTargetGroup.Android, BuildTarget.Android);

            PlayerSettings.companyName = "ColorSortArabic";
            PlayerSettings.productName = "ColorSortArabic";
            PlayerSettings.SetApplicationIdentifier(
                BuildTargetGroup.Android, "com.colorsortarabic.game");
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;

            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Prototype.unity" },
                locationPathName = Path.Combine(outputDirectory, "ColorSortArabic.apk"),
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
                throw new System.Exception(
                    "Android APK build failed: " + report.summary.result +
                    " (" + report.summary.totalErrors + " errors).");

            Debug.Log("ColorSortArabic Android APK created: " +
                      report.summary.outputPath);
        }
    }
}
#endif
