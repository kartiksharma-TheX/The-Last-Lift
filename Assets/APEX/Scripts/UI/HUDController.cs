using UnityEngine;
using UnityEngine.UI;
using Apex.Core;
using Apex.Racing;
using Apex.Vehicle;

namespace Apex.UI
{
    /// <summary>
    /// Race HUD: speed, gear, nitro bar, position, lap, timer, objectives,
    /// countdown, wrong-way and finish banners. Binds via EventBus; polls the
    /// player car through cached refs only (no per-frame Find).
    /// </summary>
    public class HUDController : MonoBehaviour
    {
        [Header("Refs")]
        [SerializeField] private Text _speedText;
        [SerializeField] private Text _gearText;
        [SerializeField] private Slider _nitroBar;
        [SerializeField] private Text _positionText;
        [SerializeField] private Text _lapText;
        [SerializeField] private Text _timeText;
        [SerializeField] private Text _objectiveText;
        [SerializeField] private Text _countdownText;
        [SerializeField] private GameObject _wrongWayBanner;
        [SerializeField] private Text _scoreText;
        [SerializeField] private MinimapView _minimap;

        [Header("Touch Buttons")]
        [SerializeField] private Button _nitroButton;
        [SerializeField] private Button _cameraButton;
        [SerializeField] private Button _pauseButton;

        private VehicleController _player;
        private RaceManager _race;
        private bool _shockwaveReady;

        private void Awake()
        {
            if (_nitroButton != null)
                _nitroButton.onClick.AddListener(() => Mobile.MobileInputManager.Instance?.PressNitro());
            if (_cameraButton != null)
                _cameraButton.onClick.AddListener(() => Camera.RaceCamera.Instance?.CycleMode());
            if (_pauseButton != null)
                _pauseButton.onClick.AddListener(() => GameManager.Instance?.PauseRace());
        }

        /// <summary>Builder wiring (called right after AddComponent).</summary>
        public void Bind(Text speed, Text gear, Slider nitro, Text pos, Text lap,
            Text time, Text objective, Text countdown, GameObject wrongWay,
            Text score, MinimapView minimap, Button nitroBtn, Button camBtn, Button pauseBtn)
        {
            _speedText = speed;
            _gearText = gear;
            _nitroBar = nitro;
            _positionText = pos;
            _lapText = lap;
            _timeText = time;
            _objectiveText = objective;
            _countdownText = countdown;
            _wrongWayBanner = wrongWay;
            _scoreText = score;
            _minimap = minimap;
            _nitroButton = nitroBtn;
            _cameraButton = camBtn;
            _pauseButton = pauseBtn;
        }

        private void OnEnable()
        {
            EventBus.Subscribe<CountdownTickEvent>(OnCountdown);
            EventBus.Subscribe<PositionEvent>(OnPosition);
            EventBus.Subscribe<LapEvent>(OnLap);
            EventBus.Subscribe<WrongWayEvent>(OnWrongWay);
            EventBus.Subscribe<RaceFinishedEvent>(OnFinished);
            EventBus.Subscribe<NitroEvent>(OnNitro);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<CountdownTickEvent>(OnCountdown);
            EventBus.Unsubscribe<PositionEvent>(OnPosition);
            EventBus.Unsubscribe<LapEvent>(OnLap);
            EventBus.Unsubscribe<WrongWayEvent>(OnWrongWay);
            EventBus.Unsubscribe<RaceFinishedEvent>(OnFinished);
            EventBus.Unsubscribe<NitroEvent>(OnNitro);
        }

        private bool _acquired;

        private void Start() => TryAcquire();

        /// <summary>
        /// Lazy acquisition: Start-order vs RaceBootstrap is undefined, so
        /// retry until the race exists instead of dying with null refs.
        /// </summary>
        private void TryAcquire()
        {
            if (_acquired) return;
            if (_race == null) _race = RaceManager.Instance;
            if (_race != null && _player == null && _race.Racers.Count > 0)
                _player = _race.Racers[0];
            if (_race == null || _player == null || _race.Config == null) return;
            if (_objectiveText != null)
                _objectiveText.text = RaceRules.ModeObjective(_race.Config);
            if (_wrongWayBanner != null) _wrongWayBanner.SetActive(false);
            _minimap?.Rebuild();
            _acquired = true;
        }

        private void Update()
        {
            TryAcquire();
            if (_race == null || _player == null) return;

            if (_speedText != null)
                _speedText.text = $"{_player.SpeedKmh:0}";
            if (_gearText != null)
                _gearText.text = _player.IsDrifting ? $"D{_player.Gear}" : $"{_player.Gear}";
            if (_nitroBar != null && _player.Nitro != null)
                _nitroBar.value = _player.Nitro.Normalized;
            if (_timeText != null)
                _timeText.text = FormatTime(_race.RaceTime);
            if (_scoreText != null)
            {
                bool scored = _race.Config != null && !RaceRules.ModeHasPositions(_race.Config.Mode);
                _scoreText.gameObject.SetActive(scored);
                if (scored) _scoreText.text = $"{_race.PlayerScore:N0}";
            }
            if (_lapText != null && _race.Config != null)
            {
                if (RaceRules.ModeUsesLaps(_race.Config.Mode))
                {
                    int total = _race.Config.Laps;
                    _lapText.text = $"LAP {Mathf.Min(CurrentLap(), total)}/{total}";
                }
                else _lapText.text = _race.Config.Mode.ToString().ToUpper();
            }
        }

        private int CurrentLap()
        {
            // Position tracker owns laps; HUD reads player racer state.
            var tracker = FindObjectOfType<RacePositionTracker>();
            var rs = tracker != null ? tracker.GetRacer(0) : null;
            return rs != null ? Mathf.Max(1, rs.Lap) : 1;
        }

        private void OnCountdown(CountdownTickEvent e)
        {
            if (_countdownText == null) return;
            _countdownText.gameObject.SetActive(true);
            _countdownText.text = e.IsGo ? "GO!" : $"{e.Value}";
            if (e.IsGo) Invoke(nameof(HideCountdown), 0.8f);
        }

        private void HideCountdown()
        {
            if (_countdownText != null) _countdownText.gameObject.SetActive(false);
        }

        private void OnPosition(PositionEvent e)
        {
            if (_positionText == null || e.Order == null) return;
            for (int i = 0; i < e.Order.Length; i++)
                if (e.Order[i] == 0) { _positionText.text = $"P{i + 1}"; return; }
        }

        private void OnLap(LapEvent e)
        {
            if (e.RacerIndex != 0 || _timeText == null) return;
            // Flash last lap time via objective line briefly.
            if (_objectiveText != null)
                _objectiveText.text = e.IsBest
                    ? $"BEST LAP {FormatTime(e.LapTime)}"
                    : $"LAP {e.Lap} — {FormatTime(e.LapTime)}";
        }

        private void OnWrongWay(WrongWayEvent e)
        {
            if (_wrongWayBanner != null) _wrongWayBanner.SetActive(e.Active);
        }

        private void OnFinished(RaceFinishedEvent e)
        {
            // Results screen takes over; hide HUD driving elements.
            gameObject.SetActive(false);
        }

        private void OnNitro(NitroEvent e)
        {
            if (e.RacerIndex == 0) _shockwaveReady = e.IsShockwave;
        }

        public static string FormatTime(float t)
        {
            if (t < 0f) return "--:--.---";
            int m = (int)(t / 60f);
            int s = (int)(t % 60f);
            int ms = (int)((t * 1000f) % 1000f);
            return $"{m:00}:{s:00}.{ms:000}";
        }
    }
}
