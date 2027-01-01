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
        private void OnQuickRace() => UIManager.Instance?.Show("EventSelect", true);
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
            // Daily event is resolved by the event-select screen with today's seed.
            UIManager.Instance?.Show("EventSelect", true);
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
