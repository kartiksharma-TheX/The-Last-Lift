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
    /// Reproducible CI/local build pipeline. A fresh clone builds with zero
    /// manual steps: data import -> scene build -> player settings ->
    /// keystore wiring -> player build.
    /// Custom args: -runNumber &lt;n&gt; (versionCode), -logFile (handled by Unity).
    /// Usage (CI): -executeMethod Apex.Editor.ApexBuildScript.BuildAndroid
    /// </summary>
    public static class ApexBuildScript
    {
        private const string KeystoreRelPath = "Tools/apex.keystore";
        private const string KeystorePropsRelPath = "Tools/keystore.properties";

        public static void BuildAndroid()
        {
            PrepareProject();
            string output = Environment.GetEnvironmentVariable("APEX_ANDROID_PATH");
            if (string.IsNullOrEmpty(output)) output = "build/Android/APEX-World-Tour.apk";
            EnsureParentDir(output);
            EditorUserBuildSettings.buildAppBundle = output.EndsWith(".aab", StringComparison.OrdinalIgnoreCase);
            EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;

            var opts = new BuildPlayerOptions
            {
                scenes = EnabledScenes(),
                locationPathName = output,
                target = BuildTarget.Android,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(opts);
            Report(report, "Android");
        }

        public static void BuildWindows()
        {
            PrepareProject();
            string output = Environment.GetEnvironmentVariable("APEX_WINDOWS_PATH");
            if (string.IsNullOrEmpty(output)) output = "build/StandaloneWindows64/APEX World Tour.exe";
            EnsureParentDir(output);
            var opts = new BuildPlayerOptions
            {
                scenes = EnabledScenes(),
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(opts);
            Report(report, "Windows");
        }

        // ---- Pipeline ----

        private static void PrepareProject()
        {
            Debug.Log("[APEX] Build pipeline: importing data...");
            DataImporter.ImportAll();
            Debug.Log("[APEX] Build pipeline: ensuring pipeline assets...");
            PipelineSetup.EnsurePipelineAssets();
            Debug.Log("[APEX] Build pipeline: building scenes...");
            ApexProjectSetup.BuildAllScenes();
            ApplyPlayerSettings();
            ConfigureAndroidKeystore();
            AssetDatabase.SaveAssets();
        }

        private static void ApplyPlayerSettings()
        {
            PlayerSettings.companyName = "APEX Studio";
            PlayerSettings.productName = "APEX: World Tour";
            PlayerSettings.applicationIdentifier = "com.apex.worldtour";
            PlayerSettings.bundleVersion = "0.1.0";

            int runNumber = GetIntArg("-runNumber", 0);
            if (runNumber > 0)
            {
                PlayerSettings.Android.bundleVersionCode = runNumber;
                Debug.Log($"[APEX] versionCode = {runNumber}");
            }
            else
            {
                PlayerSettings.Android.bundleVersionCode =
                    (int)(DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 60);
                Debug.Log("[APEX] versionCode = timestamp fallback (local build)");
            }

            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            Debug.Log("[APEX] Player settings applied (com.apex.worldtour, ARM64).");
        }

        private static void ConfigureAndroidKeystore()
        {
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string keystorePath = Path.Combine(projectRoot, KeystoreRelPath);
            string propsPath = Path.Combine(projectRoot, KeystorePropsRelPath);
            if (!File.Exists(keystorePath) || !File.Exists(propsPath))
            {
                Debug.LogWarning("[APEX] No committed keystore found; Unity will sign " +
                    "with a throwaway debug key. Run the CI keystore job to provision one.");
                return;
            }
            var props = ParseProps(File.ReadAllText(propsPath));
            PlayerSettings.Android.keystoreName = keystorePath; // absolute: container-proof
            PlayerSettings.Android.keystorePass = GetProp(props, "storepass");
            PlayerSettings.Android.keyaliasName = GetProp(props, "alias");
            PlayerSettings.Android.keyaliasPass = GetProp(props, "keypass");
            Debug.Log("[APEX] Committed keystore wired for stable APK signatures.");
        }

        private static System.Collections.Generic.Dictionary<string, string> ParseProps(string text)
        {
            var dict = new System.Collections.Generic.Dictionary<string, string>();
            foreach (var raw in text.Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                int eq = line.IndexOf('=');
                if (eq > 0) dict[line.Substring(0, eq).Trim()] = line.Substring(eq + 1).Trim();
            }
            return dict;
        }

        private static string GetProp(System.Collections.Generic.Dictionary<string, string> props, string key)
            => props.TryGetValue(key, out var v) ? v : string.Empty;

        private static int GetIntArg(string name, int fallback)
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i + 1 < args.Length; i++)
                if (args[i] == name && int.TryParse(args[i + 1], out int v)) return v;
            return fallback;
        }

        private static string[] EnabledScenes()
        {
            var scenes = EditorBuildSettings.scenes
                .Where(s => s.enabled)
                .Select(s => s.path)
                .ToArray();
            Debug.Log($"[APEX] Building {scenes.Length} scenes: {string.Join(", ", scenes)}");
            return scenes;
        }

        private static void EnsureParentDir(string output)
        {
            string dir = Path.GetDirectoryName(output);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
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
                Debug.LogError($"[APEX] {label} build FAILED: {report.summary.result} " +
                               $"({report.summary.totalErrors} errors). See unity log.");
                EditorApplication.Exit(2);
            }
        }
    }
}
#endif
