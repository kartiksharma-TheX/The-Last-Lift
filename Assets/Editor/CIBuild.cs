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

        /// <summary>
        /// Progress breadcrumbs. Unity's editor log is not always retrievable from
        /// the runner, so every stage of the build writes here and CI publishes the
        /// file into a GitHub issue when something fails.
        /// </summary>
        static void Trace(string message)
        {
            try
            {
                Directory.CreateDirectory("build");
                File.AppendAllText("build/ci-trace.txt",
                    "[" + System.DateTime.UtcNow.ToString("HH:mm:ss") + "] " + message + "\n");
            }
            catch { }
        }

        static string DiskSpace()
        {
            try
            {
                var drive = new DriveInfo(Path.GetPathRoot(Path.GetFullPath(".")));
                return "free=" + (drive.AvailableFreeSpace / (1024L * 1024L)) + "MB";
            }
            catch { return "free=unknown"; }
        }

        static void Run(BuildTarget target, string outDir, string fileName, bool appBundle)
        {
            try
            {
                Trace("=== build start: " + target + " appBundle=" + appBundle + " " + DiskSpace());

                ProjectSetup.Ensure();
                Trace("=== ProjectSetup.Ensure done " + DiskSpace());

                ProjectSetup.EnsureSceneInBuildSettings();
                Trace("=== build settings done");

                Directory.CreateDirectory(outDir);
                string output = Path.Combine(outDir, fileName);
                Trace("=== output path " + output);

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

                Trace("=== BuildPlayer starting " + DiskSpace());
                Debug.Log("[CI] building " + target + " -> " + output);
                BuildReport report = BuildPipeline.BuildPlayer(options);
                BuildSummary summary = report.summary;
                Trace("=== BuildPlayer returned: " + summary.result +
                      " errors=" + summary.totalErrors + " warnings=" + summary.totalWarnings);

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
                Trace("!!! EXCEPTION: " + e.GetType().Name + ": " + e.Message);
                Trace(e.ToString());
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
