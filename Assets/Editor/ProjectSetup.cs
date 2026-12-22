using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace LastLift.EditorTools
{
    /// <summary>
    /// One-click project configuration. Creates the URP assets, generates the Boot
    /// scene and applies every Android/Windows player setting the game needs.
    /// Runs from CI before every build, and from the Tools menu in the editor.
    /// </summary>
    public static class ProjectSetup
    {
        public const string ScenePath = "Assets/Scenes/Boot.unity";
        public const string SettingsDir = "Assets/Settings";
        const string BundleId = "com.toxicdevil.thelastlift";

        [MenuItem("THE LAST LIFT/1. Set Up Project", false, 1)]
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
            string[] dirs = { "Assets/Scenes", SettingsDir, "Assets/Resources", "Assets/Resources/Localization", "Assets/Resources/Audio", "Assets/Resources/Fonts" };
            foreach (var d in dirs)
                if (!Directory.Exists(d)) Directory.CreateDirectory(d);
        }

        static UniversalRenderPipelineAsset EnsureRenderPipeline()
        {
            string rendererPath = SettingsDir + "/UniversalRenderer.asset";
            string assetPath = SettingsDir + "/URP-Mid.asset";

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
                    urp.name = "URP-Mid";
                    AssetDatabase.CreateAsset(urp, assetPath);
                }
                catch (System.Exception e)
                {
                    Debug.LogError("[Setup] could not create URP asset: " + e);
                    return null;
                }
            }

            try
            {
                urp.renderScale = 0.75f;
                urp.supportsHDR = false;
                urp.shadowDistance = 25f;
                urp.supportsCameraDepthTexture = true;
                urp.supportsCameraOpaqueTexture = false;
                urp.msaaSampleCount = 2;
                // supportsTerrainHoles is read-only in URP 17.3 (Unity 6000.3)
                EditorUtility.SetDirty(urp);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[Setup] URP retune skipped: " + e.Message);
            }

            // UniversalRenderPipelineGlobalSettings is internal in URP 17.3;
            // Unity creates/ensures it automatically on first load.

            GraphicsSettings.defaultRenderPipeline = urp;
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = urp;
            }
            QualitySettings.SetQualityLevel(2, false);

            // BUILD-CRITICAL: every runtime material is created via Shader.Find().
            // Shaders not referenced by a saved asset get STRIPPED from player
            // builds → all surfaces render INVISIBLE (blue void + floating UI).
            var want = new[]
            {
                "Universal Render Pipeline/Lit",
                "Universal Render Pipeline/Simple Lit",
                "Universal Render Pipeline/Unlit",
                "Universal Render Pipeline/Baked Lit",
                "Standard",
                "Legacy Shaders/Diffuse",
                "UI/Default",
                "Sprites/Default"
            };
            var list = new System.Collections.Generic.List<Shader>(
                GraphicsSettings.alwaysIncludedShaders ?? new Shader[0]);
            var seen = new System.Collections.Generic.HashSet<Shader>();
            foreach (var s in list) if (s != null) seen.Add(s);
            int added = 0;
            foreach (var n in want)
            {
                var sh = Shader.Find(n);
                if (sh != null && seen.Add(sh)) { list.Add(sh); added++; }
            }
            GraphicsSettings.alwaysIncludedShaders = list.ToArray();
            Debug.Log("[Setup] alwaysIncludedShaders +" + added + " total=" + list.Count);

            return urp;
        }

        static void EnsurePlayerSettings()
        {
            PlayerSettings.companyName = "Toxic Devil";
            PlayerSettings.productName = "THE LAST LIFT";
            PlayerSettings.bundleVersion = "0.1.2";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, BundleId);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, BundleId);

            // --- Android
            PlayerSettings.Android.bundleVersionCode = 2;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.useCustomKeystore = false;
            PlayerSettings.Android.blitType = AndroidBlitType.Never;

            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetApiCompatibilityLevel(NamedBuildTarget.Android, ApiCompatibilityLevel.NET_Standard);
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Medium);
            PlayerSettings.SetIl2CppCompilerConfiguration(NamedBuildTarget.Android, Il2CppCompilerConfiguration.Release);
            PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.Android, Il2CppCodeGeneration.OptimizeSpeed);

            // OpenGL ES 3.0 only: the PowerVR GE8320 in the OPPO A16 has unreliable
            // Vulkan drivers under Unity, and GLES3 is the safe path on that GPU.
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });

            // --- orientation
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;

            // --- Windows
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.SetApiCompatibilityLevel(NamedBuildTarget.Standalone, ApiCompatibilityLevel.NET_Standard);

            Debug.Log("[Setup] player settings applied for Android + Windows.");
        }

        [MenuItem("THE LAST LIFT/2. Generate Boot Scene", false, 2)]
        public static void EnsureScene()
        {
            if (File.Exists(ScenePath))
            {
                // already generated this session
                EnsureSceneInBuildSettings();
                return;
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var go = new GameObject("GameBootstrap");
            go.AddComponent<LastLift.Core.GameBootstrap>();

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

        [MenuItem("THE LAST LIFT/3. Full Setup + Build Settings", false, 3)]
        public static void Full()
        {
            Ensure();
            EnsureSceneInBuildSettings();
        }
    }
}
