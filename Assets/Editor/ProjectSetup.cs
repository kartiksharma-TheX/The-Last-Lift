using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PhoenixDynasty.EditorTools
{
    /// <summary>
    /// One-click project configuration. Creates the URP render pipeline assets,
    /// generates the Boot scene and applies every Android player setting the game
    /// needs. Runs from CI before every build and from the Tools menu in the editor.
    /// </summary>
    public static class ProjectSetup
    {
        public const string ScenePath = "Assets/Scenes/Boot.unity";
        public const string SettingsDir = "Assets/Settings";
        const string BundleId = "com.toxicdevil.phoenixdynasty";
        const string ProductName = "Phoenix Dynasty";

        [MenuItem("PHOENIX DYNASTY/1. Set Up Project", false, 1)]
        public static void Ensure()
        {
            EnsureFolders();
            var urp = EnsureRenderPipeline();
            EnsurePlayerSettings();
            EnsureScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Setup] project configured. URP asset: " + (urp != null ? urp.name : "NONE"));
        }

        static void EnsureFolders()
        {
            string[] dirs =
            {
                "Assets/Scenes", SettingsDir, "Assets/Resources",
                "Assets/Resources/Shaders"
            };
            foreach (var d in dirs)
                if (!Directory.Exists(d)) Directory.CreateDirectory(d);
        }

        static UniversalRenderPipelineAsset EnsureRenderPipeline()
        {
            string rendererPath = SettingsDir + "/UniversalRenderer.asset";
            string assetPath = SettingsDir + "/URP-Mobile.asset";

            var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
            if (rendererData == null)
            {
                rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                rendererData.name = "UniversalRenderer";
                AssetDatabase.CreateAsset(rendererData, rendererPath);
            }

            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(assetPath);
            if (urp == null)
            {
                try
                {
                    urp = UniversalRenderPipelineAsset.Create(rendererData);
                    urp.name = "URP-Mobile";
                    AssetDatabase.CreateAsset(urp, assetPath);
                }
                catch (System.Exception e)
                {
                    Debug.LogError("[Setup] could not create URP asset: " + e);
                    return null;
                }
            }

            // Public setters are stable across URP 14-17. Anything that is not
            // guaranteed public goes through TrySet so a rename cannot break the build.
            try
            {
                urp.renderScale = 0.85f;
                urp.supportsHDR = true;              // bloom + ACES need HDR to look right
                urp.shadowDistance = 120f;           // open valley, long golden-hour shadows
                urp.supportsCameraDepthTexture = true; // water depth fade + soft particles
                urp.supportsCameraOpaqueTexture = false;
                urp.msaaSampleCount = 2;
                TrySet(urp, "supportsTerrainHoles", false); // read-only in URP 17
                EditorUtility.SetDirty(urp);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[Setup] URP retune skipped: " + e.Message);
            }

            TrySet(urp, "shadowCascadeCount", 2);
            TrySet(urp, "supportsSoftShadows", true);
            TrySet(urp, "shadowDepthBias", 1.0f);
            TrySet(urp, "shadowNormalBias", 1.0f);
            TrySet(urp, "useSRPBatcher", true);

            // UniversalRenderPipelineGlobalSettings is internal in URP 17, so call
            // Ensure() through reflection and skip quietly if the type moved again.
            try
            {
                System.Type gs = null;
                foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies())
                {
                    gs = asm.GetType("UnityEngine.Rendering.Universal.UniversalRenderPipelineGlobalSettings");
                    if (gs != null) break;
                }
                var ensure = gs == null ? null : gs.GetMethod(
                    "Ensure",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                if (ensure != null) ensure.Invoke(null, null);
                else Debug.Log("[Setup] URP global settings: Ensure() not found, continuing");
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[Setup] URP global settings: " + e.Message);
            }

            GraphicsSettings.defaultRenderPipeline = urp;
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = urp;
            }
            QualitySettings.SetQualityLevel(2, false);

            return urp;
        }

        static void TrySet(object target, string property, object value)
        {
            if (target == null) return;
            try
            {
                var p = target.GetType().GetProperty(property);
                if (p != null && p.CanWrite) p.SetValue(target, value);
            }
            catch { /* property renamed or read-only in this URP version */ }
        }

        static void EnsurePlayerSettings()
        {
            PlayerSettings.companyName = "Toxic Devil";
            PlayerSettings.productName = ProductName;
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, BundleId);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, BundleId);

            // --- Android
            // version code follows the CI run number so Android treats each build as
            // an upgrade instead of a same-version reinstall
            int versionCode = 1;
            string envCode = System.Environment.GetEnvironmentVariable("BUILD_VERSION_CODE");
            if (!string.IsNullOrEmpty(envCode) && int.TryParse(envCode, out int parsed) && parsed > 0)
                versionCode = parsed;
            PlayerSettings.Android.bundleVersionCode = versionCode;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            // both ABIs: a 64-bit-only APK is rejected as invalid on older 32-bit phones
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
            // A fixed signing key. CI used to let Unity invent a fresh debug key on
            // every run, so each APK had a different signature and installing it over
            // the previous build failed with "invalid package".
            const string ksPass = "phoenix2027";
            const string ksAlias = "phoenix";

            // The editor's working directory is not the project root inside CI, so
            // resolve the keystore from dataPath instead of a relative path.
            string ksName = System.IO.Path.GetFullPath(
                System.IO.Path.Combine(Application.dataPath, "..", "keystore", "phoenix.keystore"));

            Debug.Log("[Setup] keystore lookup: " + ksName + " exists=" + File.Exists(ksName));
            if (File.Exists(ksName))
            {
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = ksName;
                PlayerSettings.Android.keystorePass = ksPass;
                PlayerSettings.Android.keyaliasName = ksAlias;
                PlayerSettings.Android.keyaliasPass = ksPass;

                // Unity keeps a second set of properties for a user supplied keystore
                // and the Android build reads those. Set them by name so a rename in a
                // future Unity version cannot break the compile.
                var android = typeof(PlayerSettings.Android);
                var flags = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static;
                string[,] extra =
                {
                    { "UserKeystorePath", ksName },
                    { "UserKeystorePass", ksPass },
                    { "UserKeyaliasName", ksAlias },
                    { "UserKeyaliasPass", ksPass }
                };
                for (int i = 0; i < extra.GetLength(0); i++)
                {
                    var prop = android.GetProperty(extra[i, 0], flags);
                    if (prop != null && prop.CanWrite)
                    {
                        prop.SetValue(null, extra[i, 1]);
                        Debug.Log("[Setup] set " + extra[i, 0]);
                    }
                    else Debug.Log("[Setup] missing property " + extra[i, 0]);
                }

                Debug.Log("[Setup] signed with the project keystore.");
            }
            else
            {
                PlayerSettings.Android.useCustomKeystore = false;
                Debug.LogWarning("[Setup] keystore/phoenix.keystore missing, falling back to a debug key.");
            }
            PlayerSettings.Android.blitType = AndroidBlitType.Never;

            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetApiCompatibilityLevel(NamedBuildTarget.Android, ApiCompatibilityLevel.NET_Standard);
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Medium);
            PlayerSettings.SetIl2CppCompilerConfiguration(NamedBuildTarget.Android, Il2CppCompilerConfiguration.Release);
            PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.Android, Il2CppCodeGeneration.OptimizeSpeed);

            // OpenGL ES 3.0 only: GLES3 is the safe path on the low-end Mali/PowerVR
            // GPUs most players will install this on.
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });

            // --- orientation: racing is landscape only
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;

            // --- Windows (fast editor iteration)
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.SetApiCompatibilityLevel(NamedBuildTarget.Standalone, ApiCompatibilityLevel.NET_Standard);

            Debug.Log("[Setup] player settings applied for Android + Windows.");
        }

        [MenuItem("PHOENIX DYNASTY/2. Generate Boot Scene", false, 2)]
        public static void EnsureScene()
        {
            if (File.Exists(ScenePath))
            {
                EnsureSceneInBuildSettings();
                return;
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var go = new GameObject("GameBootstrap");
            go.AddComponent<PhoenixDynasty.Core.GameBootstrap>();

            Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            EnsureSceneInBuildSettings();
            Debug.Log("[Setup] Boot scene generated at " + ScenePath);
        }

        public static void EnsureSceneInBuildSettings()
        {
            var scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            EditorBuildSettings.scenes = scenes;
        }

        [MenuItem("PHOENIX DYNASTY/3. Full Setup + Build Settings", false, 3)]
        public static void Full()
        {
            Ensure();
            EnsureSceneInBuildSettings();
        }
    }
}
