using UnityEngine;
using UnityEngine.UI;
using Apex.Core;

namespace Apex.UI
{
    /// <summary>
    /// Fully functional settings: quality, steering, FPS, volumes, vibration.
    /// Every control applies immediately and persists to the save file.
    /// </summary>
    public class SettingsUIController : MonoBehaviour
    {
        private Transform _listParent;
        private Button _backButton;

        private static readonly string[] QualityNames = { "LOW", "MEDIUM", "HIGH", "ULTRA" };
        private static readonly string[] SteerNames = { "TOUCH ZONES", "BUTTONS", "TILT" };
        private static readonly int[] FpsOptions = { 30, 60, 120 };

        public void Wire(Transform listParent, Button backButton)
        {
            _listParent = listParent;
            _backButton = backButton;
        }

        private void Start()
        {
            if (_backButton != null)
                _backButton.onClick.AddListener(() => UIManager.Instance?.Back());
            Rebuild();
        }

        private void OnEnable() => Rebuild();

        public void Rebuild()
        {
            if (_listParent == null) return;
            foreach (Transform child in _listParent) Destroy(child.gameObject);
            var s = SaveSystem.Data.Settings;

            CycleRow("QUALITY", QualityNames[s.QualityTier], () =>
            {
                s.QualityTier = (s.QualityTier + 1) % 4;
                QualityApplicator.ApplySaved();
                SaveSystem.Save();
                Rebuild();
            });
            CycleRow("STEERING", SteerNames[Mathf.Clamp(s.SteeringMode, 0, 2)], () =>
            {
                s.SteeringMode = (s.SteeringMode + 1) % 3;
                SaveSystem.Save();
                if (Mobile.MobileInputManager.Instance != null)
                    Mobile.MobileInputManager.Instance.ReloadSettings();
                Rebuild();
            });
            CycleRow("FPS CAP", s.FpsCap <= 0 ? "UNLIMITED" : $"{s.FpsCap}", () =>
            {
                int i = System.Array.IndexOf(FpsOptions, s.FpsCap);
                s.FpsCap = FpsOptions[(i + 1) % FpsOptions.Length];
                QualityApplicator.ApplySaved();
                SaveSystem.Save();
                Rebuild();
            });
            CycleRow("VIBRATION", s.Vibration ? "ON" : "OFF", () =>
            {
                s.Vibration = !s.Vibration;
                SaveSystem.Save();
                Rebuild();
            });
            VolumeRow("MASTER", s.MasterVolume, v => s.MasterVolume = v);
            VolumeRow("MUSIC", s.MusicVolume, v => s.MusicVolume = v);
            VolumeRow("SFX", s.SfxVolume, v => s.SfxVolume = v);
            VolumeRow("ENGINE", s.EngineVolume, v => s.EngineVolume = v);

            var reset = UiFactory.MkButton(_listParent, "ResetSave", "RESET SAVE", null, 34);
            UiFactory.FitHeight(reset.GetComponent<RectTransform>(), 100f);
            reset.onClick.AddListener(() =>
            {
                SaveSystem.NewGame();
                SaveSystem.Save();
                QualityApplicator.ApplySaved();
                Rebuild();
            });
        }

        private void CycleRow(string label, string value, UnityEngine.Events.UnityAction onTap)
        {
            var btn = UiFactory.MkButton(_listParent, $"Set_{label}", $"{label}:  {value}", null, 34);
            UiFactory.FitHeight(btn.GetComponent<RectTransform>(), 100f);
            btn.onClick.AddListener(() => { Audio.AudioManager.Instance?.UiClick(); onTap?.Invoke(); });
        }

        private void VolumeRow(string label, float value, System.Action<float> set)
        {
            var btn = UiFactory.MkButton(_listParent, $"Vol_{label}", $"{label}:  {(int)(value * 100)}%", null, 34);
            UiFactory.FitHeight(btn.GetComponent<RectTransform>(), 100f);
            btn.onClick.AddListener(() =>
            {
                float v = SaveSystem.Data.Settings.MasterVolume; // placeholder read
                v = value + 0.1f;
                if (v > 1.01f) v = 0f;
                set(Mathf.Clamp01(v));
                SaveSystem.Save();
                if (Audio.AudioManager.Instance != null) Audio.AudioManager.Instance.ApplySettings();
                Rebuild();
            });
        }
    }
}
