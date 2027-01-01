using UnityEngine;
using UnityEngine.EventSystems;
using Apex.Core;
using Apex.Vehicle;

namespace Apex.Mobile
{
    /// <summary>
    /// Touch-first input: steer zones / buttons / tilt, throttle, brake,
    /// handbrake, nitro, with sensitivity + layout settings. Keyboard fallback
    /// for editor testing. UI buttons drive the Held flags via TouchButton.
    /// </summary>
    public class MobileInputManager : Singleton<MobileInputManager>
    {
        public enum SteeringMode { TouchZones, Buttons, Tilt }

        [Header("Tilt Tuning")]
        [SerializeField] private float _tiltDeadzone = 0.08f;
        [SerializeField] private float _tiltFull = 0.45f;

        // Set by TouchButton / TouchSteerZone UI components.
        public bool LeftHeld, RightHeld, ThrottleHeld, BrakeHeld, HandbrakeHeld;
        [HideInInspector] public float ZoneSteer; // -1..1 analog from steer zone

        private VehicleController _player;
        private float _lastNitroPress = -10f;

        public SteeringMode Mode { get; private set; } = SteeringMode.TouchZones;
        public float Sensitivity { get; private set; } = 1f;
        public bool Invert { get; private set; }

        protected override void OnSingletonAwake()
        {
            ReloadSettings();
        }

        public void ReloadSettings()
        {
            var s = SaveSystem.Data.Settings;
            Mode = (SteeringMode)Mathf.Clamp(s.SteeringMode, 0, 2);
            Sensitivity = Mathf.Clamp(s.SteeringSensitivity, 0.4f, 2f);
            Invert = s.InvertSteer;
        }

        public void BindPlayer(VehicleController player) => _player = player;

        public VehicleController.InputState BuildInput()
        {
            float steer = 0f;
            switch (Mode)
            {
                case SteeringMode.TouchZones:
                    steer = ZoneSteer;
                    break;
                case SteeringMode.Buttons:
                    steer = (RightHeld ? 1f : 0f) - (LeftHeld ? 1f : 0f);
                    break;
                case SteeringMode.Tilt:
                    float ax = Input.acceleration.x;
                    steer = Mathf.Clamp01((Mathf.Abs(ax) - _tiltDeadzone) /
                        Mathf.Max(0.01f, _tiltFull - _tiltDeadzone)) * Mathf.Sign(ax);
                    break;
            }
            // Keyboard fallback (editor + PC).
            steer += Input.GetAxis("Horizontal");
            steer = Mathf.Clamp(steer * Sensitivity, -1f, 1f);
            if (Invert) steer = -steer;

            float throttle = ThrottleHeld || Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W) ? 1f : 0f;
            float brake = BrakeHeld || Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S) ? 1f : 0f;
            bool hb = HandbrakeHeld || Input.GetKey(KeyCode.Space);

            return new VehicleController.InputState
            {
                Steer = steer, Throttle = throttle, Brake = brake, Handbrake = hb
            };
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.N) || Input.GetKeyDown(KeyCode.LeftShift))
                PressNitro();
            if (Input.GetKeyDown(KeyCode.C))
                Camera.RaceCamera.Instance?.CycleMode();
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
            {
                if (GameManager.Instance != null)
                {
                    if (GameManager.Instance.State == GameState.Race) GameManager.Instance.PauseRace();
                    else if (GameManager.Instance.State == GameState.Paused) GameManager.Instance.ResumeRace();
                }
            }
        }

        /// <summary>
        /// Nitro button: full meter = shockwave; otherwise activate (a second
        /// press inside the perfect window triggers perfect nitro).
        /// </summary>
        public void PressNitro()
        {
            if (_player == null || _player.Nitro == null || _player.ControlsLocked) return;
            var nitro = _player.Nitro;
            if (!nitro.IsBurning && nitro.Normalized > 0.999f)
            {
                if (nitro.TryShockwave()) { Vibrate(60); return; }
            }
            if (nitro.Activate()) Vibrate(20);
            _lastNitroPress = Time.time;
        }

        public void Vibrate(int ms)
        {
            // NOTE: ms is reserved for a future native-duration plugin.
            // Unity exposes only Handheld.Vibrate() (fixed short buzz), and
            // Handheld exists ONLY on mobile targets: unguarded use breaks
            // the Windows player compile (CS0103, run 14). Never remove guard.
#if UNITY_ANDROID || UNITY_IOS
            if (!SaveSystem.Data.Settings.Vibration) return;
            if (SystemInfo.supportsVibration) Handheld.Vibrate();
#endif
        }
    }

    /// <summary>Hold-to-press touch button wiring into MobileInputManager flags.</summary>
    public class TouchButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public enum Action { Left, Right, Throttle, Brake, Handbrake }
        public Action ButtonAction = Action.Throttle;

        public void OnPointerDown(PointerEventData e) => Set(true);
        public void OnPointerUp(PointerEventData e) => Set(false);
        public void OnPointerExit(PointerEventData e) => Set(false);

        private void Set(bool held)
        {
            var m = MobileInputManager.Instance;
            if (m == null) return;
            switch (ButtonAction)
            {
                case Action.Left: m.LeftHeld = held; break;
                case Action.Right: m.RightHeld = held; break;
                case Action.Throttle: m.ThrottleHeld = held; break;
                case Action.Brake: m.BrakeHeld = held; break;
                case Action.Handbrake: m.HandbrakeHeld = held; break;
            }
        }
    }

    /// <summary>
    /// Analog steer zone: horizontal drag position maps to -1..1 steering.
    /// Place transparent over the left half of the race HUD.
    /// </summary>
    public class TouchSteerZone : MonoBehaviour, IDragHandler, IPointerDownHandler, IPointerUpHandler
    {
        private RectTransform _rect;
        private void Awake() => _rect = transform as RectTransform;

        public void OnPointerDown(PointerEventData e) => OnDrag(e);
        public void OnDrag(PointerEventData e)
        {
            var m = MobileInputManager.Instance;
            if (m == null || _rect == null) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _rect, e.position, e.pressEventCamera, out var local))
            {
                float half = Mathf.Max(1f, _rect.rect.width * 0.5f);
                m.ZoneSteer = Mathf.Clamp(local.x / half, -1f, 1f);
            }
        }
        public void OnPointerUp(PointerEventData e)
        {
            if (MobileInputManager.Instance != null)
                MobileInputManager.Instance.ZoneSteer = 0f;
        }
    }
}
