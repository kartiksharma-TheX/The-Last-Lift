using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Apex.Core;
using Apex.Vehicle;

namespace Apex.Camera
{
    /// <summary>
    /// Cinematic post driver (#31): nitro chromatic kick, drift fringe,
    /// speed vignette, crash pulse and win bloom-swell on the scene's URP
    /// Volume. Mappings are pure statics so EditMode tests pin the look
    /// without rendering a pixel.
    /// </summary>
    public class RacePostFx : MonoBehaviour
    {
        [SerializeField] private Volume _volume;

        private VehicleController _target;
        private Bloom _bloom;
        private Vignette _vig;
        private ChromaticAberration _chroma;
        private float _baseBloom = 0.6f;
        private float _baseVig = 0.25f;
        private float _crashPulse;
        private bool _won;

        public float CurrentChroma { get; private set; }
        public float CurrentBloom { get; private set; }
        public float CurrentVignette { get; private set; }
        public float CrashPulse => _crashPulse;

        public void Bind(Volume volume, float baseBloom, float baseVig)
        {
            _volume = volume;
            _baseBloom = baseBloom;
            _baseVig = baseVig;
            CacheComponents();
        }

        public void Follow(VehicleController target) => _target = target;

        private void Awake() => CacheComponents();

        private void CacheComponents()
        {
            if (_volume == null) _volume = GetComponent<Volume>();
            if (_volume != null && _volume.profile != null)
            {
                _volume.profile.TryGet(out _bloom);
                _volume.profile.TryGet(out _vig);
                _volume.profile.TryGet(out _chroma);
            }
        }

        private void OnEnable()
        {
            EventBus.Subscribe<CrashEvent>(OnCrash);
            EventBus.Subscribe<RaceFinishedEvent>(OnFinished);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<CrashEvent>(OnCrash);
            EventBus.Unsubscribe<RaceFinishedEvent>(OnFinished);
        }

        private void OnCrash(CrashEvent e)
        {
            if (_target != null && e.RacerIndex == _target.RacerIndex)
                _crashPulse = Mathf.Clamp01(Mathf.Max(_crashPulse, e.Impact / 30f));
        }

        private void OnFinished(RaceFinishedEvent e) => _won = e.PlayerWon;

        private void LateUpdate()
        {
            _crashPulse = Mathf.Max(0f, _crashPulse - Time.deltaTime * 1.4f);
            bool nitro = _target != null && _target.Nitro != null && _target.Nitro.IsBurning;
            bool drift = _target != null && _target.IsDrifting;
            float speed01 = 0f;
            if (_target != null && _target.Data != null && _target.Data.TopSpeedMs > 0f)
                speed01 = Mathf.Clamp01(_target.SpeedMs / _target.Data.TopSpeedMs);
            CurrentChroma = ComputeChroma(nitro, drift, speed01);
            CurrentBloom = ComputeBloom(_baseBloom, nitro, _won);
            CurrentVignette = ComputeVignette(_baseVig, _crashPulse, speed01);
            if (_chroma != null) _chroma.intensity.value = CurrentChroma;
            if (_bloom != null) _bloom.intensity.value = CurrentBloom;
            if (_vig != null) _vig.intensity.value = CurrentVignette;
        }

        public static float ComputeChroma(bool nitro, bool drift, float speed01) =>
            (nitro ? 0.35f : 0f) + (drift ? 0.12f : 0f) + Mathf.Clamp01(speed01) * 0.08f;

        public static float ComputeBloom(float baseBloom, bool nitro, bool won) =>
            baseBloom + (nitro ? 0.25f : 0f) + (won ? 0.6f : 0f);

        public static float ComputeVignette(float baseVig, float crashPulse, float speed01) =>
            baseVig + Mathf.Clamp01(crashPulse) * 0.45f + Mathf.Clamp01(speed01) * 0.1f;
    }
}
