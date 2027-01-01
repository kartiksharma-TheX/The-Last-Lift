using UnityEngine;
using UnityEngine.UI;
using Apex.Core;

namespace Apex.UI
{
    /// <summary>
    /// Main menu wiring: every button performs a real action. Screens are
    /// plain GameObjects toggled by UIManager; controllers validate refs.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [Header("Buttons")]
        [SerializeField] private Button _careerButton;
        [SerializeField] private Button _quickRaceButton;
        [SerializeField] private Button _garageButton;
        [SerializeField] private Button _dailyButton;
        [SerializeField] private Button _settingsButton;
        [SerializeField] private Button _creditsButton;
        [SerializeField] private Button _quitButton;

        [Header("Labels")]
        [SerializeField] private Text _profileLabel;
        [SerializeField] private Text _creditsLabel;
        [SerializeField] private Text _versionLabel;

        private void Awake()
        {
            Bind(_careerButton, OnCareer);
            Bind(_quickRaceButton, OnQuickRace);
            Bind(_garageButton, OnGarage);
            Bind(_dailyButton, OnDaily);
            Bind(_settingsButton, () => UIManager.Instance?.Show("Settings", true));
            Bind(_creditsButton, () => UIManager.Instance?.Show("Credits", true));
            Bind(_quitButton, OnQuit);
        }

        /// <summary>Builder wiring (called right after AddComponent).</summary>
        public void Bind(Button career, Button quick, Button garage, Button daily,
            Button settings, Button credits, Button quit,
            Text profile, Text creditsLbl, Text version)
        {
            _careerButton = career;
            _quickRaceButton = quick;
            _garageButton = garage;
            _dailyButton = daily;
            _settingsButton = settings;
            _creditsButton = credits;
            _quitButton = quit;
            _profileLabel = profile;
            _creditsLabel = creditsLbl;
            _versionLabel = version;
        }

        private void Start() => RefreshProfile();

        private void OnEnable()
        {
            if (Progression.ProgressionManager.Instance != null)
                Progression.ProgressionManager.Instance.CreditsChanged += OnCreditsChanged;
        }

        private void OnDisable()
        {
            if (Progression.ProgressionManager.Instance != null)
                Progression.ProgressionManager.Instance.CreditsChanged -= OnCreditsChanged;
        }

        private static void Bind(Button b, UnityEngine.Events.UnityAction action)
        {
            if (b != null) { b.onClick.RemoveAllListeners(); b.onClick.AddListener(action); }
        }

        private void OnCareer() => UIManager.Instance?.Show("Career", true);

        private void OnQuickRace()
        {
            Gameplay.RaceSelection.Select(Gameplay.RaceSelection.DefaultConfig);
            var cfg = Gameplay.RaceSelection.Load();
            if (cfg != null) GameManager.Instance?.GoToRace(cfg.TrackScene);
        }

        private void OnGarage() => GameManager.Instance?.GoToGarage();

        private void OnDaily()
        {
            var prog = Progression.ProgressionManager.Instance;
            if (prog == null) return;
            if (!prog.DailyAvailable())
            {
                UIManager.Instance?.Toast("Daily challenge completed — come back tomorrow.");
                return;
            }
            // Seeded daily: cycle Chapter 1 events by date.
            string[] dailyPool = { "CH1_E1", "CH1_E2", "CH1_E3", "CH1_E4", "CH1_E5", "CH1_E6" };
            string pick = dailyPool[Mathf.Abs(prog.DailySeedUtc()) % dailyPool.Length];
            var cfg = Resources.Load<Racing.RaceConfig>($"Races/{pick}");
            if (cfg == null) return;
            prog.ClaimDaily();
            Gameplay.RaceSelection.Select($"Races/{pick}");
            GameManager.Instance?.GoToRace(cfg.TrackScene);
        }

        private void OnQuit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void OnCreditsChanged(int credits, int delta) => RefreshProfile();

        private void RefreshProfile()
        {
            var s = SaveSystem.Data;
            if (_profileLabel != null)
                _profileLabel.text = $"{s.Profile.DisplayName}  •  Lv {s.Profile.Level}";
            if (_creditsLabel != null)
                _creditsLabel.text = $"{s.Profile.Credits:N0} CR";
            if (_versionLabel != null)
                _versionLabel.text = $"APEX: WORLD TOUR  •  {Application.version}";
        }
    }
}
