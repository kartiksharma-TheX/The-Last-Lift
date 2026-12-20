using UnityEngine;
using UnityEngine.Rendering;

namespace LastLift.Core
{
    public enum QualityPreset { Potato = 0, Low = 1, Medium = 2, High = 3, Ultra = 4, Cinematic = 5 }

    public enum SubtitleLanguage { Off = 0, English = 1, Hindi = 2, Both = 3 }

    public enum CameraMode { Human = 0, Bodycam = 1, Cinematic = 2 }

    public enum Difficulty { Story = 0, Normal = 1, Nightmare = 2, Psychological = 3, OneLife = 4, Custom = 5 }

    /// <summary>
    /// Persistent user settings. Written to PlayerPrefs so it survives app restarts
    /// without touching the save file. Every value is clamped on load.
    /// </summary>
    public static class GameSettings
    {
        const string K_Preset = "ll.quality";
        const string K_Camera = "ll.camera";
        const string K_Fov = "ll.fov";
        const string K_Look = "ll.look";
        const string K_InvertY = "ll.invertY";
        const string K_Master = "ll.vol.master";
        const string K_Sfx = "ll.vol.sfx";
        const string K_Music = "ll.vol.music";
        const string K_Subs = "ll.subs";
        const string K_Lang = "ll.lang";
        const string K_ReduceMotion = "ll.reduceMotion";
        const string K_HeadBob = "ll.headBob";
        const string K_Shake = "ll.shake";
        const string K_MotionBlur = "ll.motionBlur";
        const string K_Difficulty = "ll.difficulty";
        const string K_LeftHanded = "ll.leftHanded";
        const string K_HudScale = "ll.hudScale";

        public static QualityPreset Preset = QualityPreset.Medium;
        public static CameraMode Camera = CameraMode.Human;
        public static float Fov = 72f;
        public static float LookSensitivity = 1f;
        public static bool InvertY = false;
        public static float MasterVolume = 1f;
        public static float SfxVolume = 0.9f;
        public static float MusicVolume = 0.55f;
        public static SubtitleLanguage Subtitles = SubtitleLanguage.English;
        public static Difficulty Difficulty = Difficulty.Normal;
        public static bool ReduceMotion = false;
        public static bool HeadBob = true;
        public static float ShakeStrength = 1f;
        public static bool MotionBlur = false;
        public static bool LeftHanded = false;
        public static float HudScale = 1f;

        public static bool Loaded { get; private set; }

        public static void Load()
        {
            Preset = (QualityPreset)Mathf.Clamp(PlayerPrefs.GetInt(K_Preset, (int)QualityPreset.Medium), 0, 5);
            Camera = (CameraMode)Mathf.Clamp(PlayerPrefs.GetInt(K_Camera, 0), 0, 2);
            Fov = Mathf.Clamp(PlayerPrefs.GetFloat(K_Fov, 72f), 55f, 100f);
            LookSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(K_Look, 1f), 0.2f, 3f);
            InvertY = PlayerPrefs.GetInt(K_InvertY, 0) == 1;
            MasterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(K_Master, 1f));
            SfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(K_Sfx, 0.9f));
            MusicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(K_Music, 0.55f));
            Subtitles = (SubtitleLanguage)Mathf.Clamp(PlayerPrefs.GetInt(K_Subs, 1), 0, 3);
            Difficulty = (Difficulty)Mathf.Clamp(PlayerPrefs.GetInt(K_Difficulty, 1), 0, 5);
            ReduceMotion = PlayerPrefs.GetInt(K_ReduceMotion, 0) == 1;
            HeadBob = PlayerPrefs.GetInt(K_HeadBob, 1) == 1;
            ShakeStrength = Mathf.Clamp01(PlayerPrefs.GetFloat(K_Shake, 1f));
            MotionBlur = PlayerPrefs.GetInt(K_MotionBlur, 0) == 1;
            LeftHanded = PlayerPrefs.GetInt(K_LeftHanded, 0) == 1;
            HudScale = Mathf.Clamp(PlayerPrefs.GetFloat(K_HudScale, 1f), 0.7f, 1.5f);
            Loaded = true;
        }

        public static void Save()
        {
            PlayerPrefs.SetInt(K_Preset, (int)Preset);
            PlayerPrefs.SetInt(K_Camera, (int)Camera);
            PlayerPrefs.SetFloat(K_Fov, Fov);
            PlayerPrefs.SetFloat(K_Look, LookSensitivity);
            PlayerPrefs.SetInt(K_InvertY, InvertY ? 1 : 0);
            PlayerPrefs.SetFloat(K_Master, MasterVolume);
            PlayerPrefs.SetFloat(K_Sfx, SfxVolume);
            PlayerPrefs.SetFloat(K_Music, MusicVolume);
            PlayerPrefs.SetInt(K_Subs, (int)Subtitles);
            PlayerPrefs.SetInt(K_Difficulty, (int)Difficulty);
            PlayerPrefs.SetInt(K_ReduceMotion, ReduceMotion ? 1 : 0);
            PlayerPrefs.SetInt(K_HeadBob, HeadBob ? 1 : 0);
            PlayerPrefs.SetFloat(K_Shake, ShakeStrength);
            PlayerPrefs.SetInt(K_MotionBlur, MotionBlur ? 1 : 0);
            PlayerPrefs.SetInt(K_LeftHanded, LeftHanded ? 1 : 0);
            PlayerPrefs.SetFloat(K_HudScale, HudScale);
            PlayerPrefs.Save();
        }

        /// <summary>Pushes the preset into Unity's quality pipeline and the runtime.</summary>
        public static void Apply()
        {
            int level = Mathf.Clamp((int)Preset, 0, QualitySettings.names.Length - 1);
            QualitySettings.SetQualityLevel(level, true);
            QualitySettings.vSyncCount = 0;

            switch (Preset)
            {
                case QualityPreset.Potato:
                    QualitySettings.shadowDistance = 12f;
                    QualitySettings.shadowCascades = 1;
                    QualitySettings.antiAliasing = 0;
                    Application.targetFrameRate = 30;
                    break;
                case QualityPreset.Low:
                    QualitySettings.shadowDistance = 18f;
                    QualitySettings.shadowCascades = 1;
                    QualitySettings.antiAliasing = 0;
                    Application.targetFrameRate = 30;
                    break;
                case QualityPreset.Medium:
                    QualitySettings.shadowDistance = 25f;
                    QualitySettings.shadowCascades = 2;
                    QualitySettings.antiAliasing = 2;
                    Application.targetFrameRate = 40;
                    break;
                case QualityPreset.High:
                    QualitySettings.shadowDistance = 35f;
                    QualitySettings.shadowCascades = 2;
                    QualitySettings.antiAliasing = 2;
                    Application.targetFrameRate = 60;
                    break;
                case QualityPreset.Ultra:
                    QualitySettings.shadowDistance = 50f;
                    QualitySettings.shadowCascades = 4;
                    QualitySettings.antiAliasing = 4;
                    Application.targetFrameRate = 60;
                    break;
                case QualityPreset.Cinematic:
                    QualitySettings.shadowDistance = 60f;
                    QualitySettings.shadowCascades = 4;
                    QualitySettings.antiAliasing = 4;
                    Application.targetFrameRate = 60;
                    break;
            }

            // Render scale per tier — the single biggest lever on a Helio G35.
            float scale = RenderScaleFor(Preset);
            var urp = GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
            if (urp != null)
            {
                try
                {
                    urp.renderScale = scale;
                    urp.supportsHDR = Preset >= QualityPreset.High;
                    urp.shadowDistance = QualitySettings.shadowDistance;
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning("[Settings] URP asset could not be retuned: " + e.Message);
                }
            }

            ApplyVolume();
        }

        public static float RenderScaleFor(QualityPreset p)
        {
            switch (p)
            {
                case QualityPreset.Potato: return 0.50f;
                case QualityPreset.Low: return 0.65f;
                case QualityPreset.Medium: return 0.75f;
                case QualityPreset.High: return 0.85f;
                case QualityPreset.Ultra: return 1.00f;
                default: return 1.00f;
            }
        }

        public static int TextureBudgetFor(QualityPreset p)
        {
            switch (p)
            {
                case QualityPreset.Potato: return 128;
                case QualityPreset.Low: return 256;
                case QualityPreset.Medium: return 512;
                case QualityPreset.High: return 1024;
                default: return 1024;
            }
        }

        public static void ApplyVolume()
        {
            AudioListener.volume = Mathf.Clamp01(MasterVolume);
        }

        /// <summary>Picks a sane preset from the device's reported memory, first run only.</summary>
        public static QualityPreset RecommendForDevice()
        {
            int ramMb = SystemInfo.systemMemorySize;
            string gpu = SystemInfo.graphicsDeviceName.ToLowerInvariant();
            bool weakGpu = gpu.Contains("powervr") || gpu.Contains("mali-4") || gpu.Contains("adreno (tm) 5");
            if (ramMb > 0 && ramMb <= 3072) return QualityPreset.Potato;
            if (ramMb <= 4096) return weakGpu ? QualityPreset.Potato : QualityPreset.Low;
            if (ramMb <= 6144) return QualityPreset.Medium;
            if (ramMb <= 8192) return QualityPreset.High;
            return QualityPreset.Ultra;
        }
    }
}
