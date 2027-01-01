#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Apex.Editor
{
    /// <summary>
    /// CLI build entry points for CI/local reproducible builds.
    /// Usage:
    ///   Unity -batchmode -nographics -quit -projectPath . \
    ///     -executeMethod Apex.Editor.ApexBuildScript.BuildAndroid \
    ///     -logFile build-android.log
    /// </summary>
    public static class ApexBuildScript
    {
        private static string[] EnabledScenes()
        {
            return EditorBuildSettings.scenes
                .Where(s => s.enabled)
                .Select(s => s.path)
                .ToArray();
        }

        public static void BuildAndroid()
        {
            string output = Environment.GetEnvironmentVariable("APEX_ANDROID_PATH");
            if (string.IsNullOrEmpty(output)) output = "Builds/Android/apex.aab";
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            EditorUserBuildSettings.buildAppBundle = output.EndsWith(".aab");
            EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;

            var opts = new BuildPlayerOptions
            {
                scenes = EnabledScenes(),
                locationPathName = output,
                target = BuildTarget.Android,
                options = BuildOptions.None,
            };
            Report(BuildPipeline.BuildPlayer(opts), "Android");
        }

        public static void BuildWindows()
        {
            string output = Environment.GetEnvironmentVariable("APEX_WINDOWS_PATH");
            if (string.IsNullOrEmpty(output)) output = "Builds/Windows/APEX World Tour.exe";
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var opts = new BuildPlayerOptions
            {
                scenes = EnabledScenes(),
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };
            Report(BuildPipeline.BuildPlayer(opts), "Windows");
        }

        private static void Report(BuildReport report, string label)
        {
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[APEX] {label} build SUCCEEDED: {report.summary.outputPath} " +
                          $"({report.summary.totalSize / 1048576} MB, " +
                          $"{report.summary.totalTime.TotalSeconds:F0}s)");
            }
            else
            {
                Debug.LogError($"[APEX] {label} build FAILED: {report.summary.result}");
                EditorApplication.Exit(2);
            }
        }
    }
}
#endif
