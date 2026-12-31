using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace PhoenixDynasty.EditorTools
{
    /// <summary>
    /// CI entry points. Invoked by game-ci/unity-builder via buildMethod.
    /// Each method: prepares the project, builds, writes build-report.json with
    /// real byte sizes, and exits non-zero on failure so CI fails loudly.
    /// </summary>
    public static class CIBuild
    {
        const string AndroidDir = "build/Android";
        const string WindowsDir = "build/StandaloneWindows64";

        [MenuItem("PHOENIX DYNASTY/Build/Android APK")]
        public static void BuildAndroidApk()
        {
            Run(BuildTarget.Android, AndroidDir, "PHOENIX-DYNASTY.apk", appBundle: false);
        }

        public static void BuildAndroidBundle()
        {
            Run(BuildTarget.Android, AndroidDir, "PHOENIX-DYNASTY.aab", appBundle: true);
        }

        [MenuItem("PHOENIX DYNASTY/Build/Windows x64")]
        public static void BuildWindows64()
        {
            Run(BuildTarget.StandaloneWindows64, WindowsDir, "PHOENIX-DYNASTY.exe", appBundle: false);
        }

        static void Run(BuildTarget target, string outDir, string fileName, bool appBundle)
        {
            try
            {
                ProjectSetup.Ensure();
                ProjectSetup.EnsureSceneInBuildSettings();

                Directory.CreateDirectory(outDir);
                string output = Path.Combine(outDir, fileName);

                if (target == BuildTarget.Android)
                {
                    EditorUserBuildSettings.buildAppBundle = appBundle;
                    EditorUserBuildSettings.androidBuildType = AndroidBuildType.Release;
                    EditorUserBuildSettings.androidCreateSymbols = appBundle
                        ? AndroidCreateSymbols.Disabled
                        : AndroidCreateSymbols.Debugging;
                }

                var options = new BuildPlayerOptions
                {
                    scenes = new[] { ProjectSetup.ScenePath },
                    locationPathName = output,
                    target = target,
                    targetGroup = target == BuildTarget.Android
                        ? BuildTargetGroup.Android
                        : BuildTargetGroup.Standalone,
                    options = BuildOptions.None
                };

                Debug.Log("[CI] building " + target + " -> " + output);
                BuildReport report = BuildPipeline.BuildPlayer(options);
                BuildSummary summary = report.summary;

                WriteReport(target.ToString(), summary, output);

                if (summary.result != BuildResult.Succeeded)
                {
                    Debug.LogError("[CI] BUILD FAILED: " + summary.result + " (" + summary.totalErrors + " errors)");
                    EditorApplication.Exit(1);
                    return;
                }

                Debug.Log("[CI] BUILD OK: " + output + " (" + new FileInfo(output).Length + " bytes)");
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError("[CI] exception: " + e);
                EditorApplication.Exit(1);
            }
        }

        static void WriteReport(string target, BuildSummary summary, string artifact)
        {
            long bytes = 0;
            try { if (File.Exists(artifact)) bytes = new FileInfo(artifact).Length; } catch { }

            string json = "{\n" +
                "  \"target\": \"" + target + "\",\n" +
                "  \"result\": \"" + summary.result + "\",\n" +
                "  \"artifact\": \"" + artifact.Replace("\\", "/") + "\",\n" +
                "  \"bytes\": " + bytes + ",\n" +
                "  \"errors\": " + summary.totalErrors + ",\n" +
                "  \"warnings\": " + summary.totalWarnings + ",\n" +
                "  \"buildSeconds\": " + summary.totalTime.TotalSeconds.ToString("F1") + ",\n" +
                "  \"unityVersion\": \"" + Application.unityVersion + "\"\n" +
                "}\n";

            try
            {
                Directory.CreateDirectory("build");
                File.WriteAllText(Path.Combine("build", "build-report-" + target + ".json"), json);
                Debug.Log("[CI] report:\n" + json);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[CI] report write failed: " + e.Message);
            }
        }
    }
}
