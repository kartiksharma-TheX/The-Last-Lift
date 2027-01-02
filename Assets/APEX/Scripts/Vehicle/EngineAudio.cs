using UnityEngine;
using Apex.Audio;

namespace Apex.Vehicle
{
    /// <summary>
    /// Per-car sound: original SynthEngine voices — per-character engine loop
    /// (combustion recipe by rasp/turbo, electric whine for EVs), skid bed,
    /// speed wind, nitro roar, shift blips and impact thuds (#18). Engine
    /// loops build in Start once car data is known (building in Awake used
    /// default rasp/turbo for every car).
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class VehicleAudioBridge : MonoBehaviour
    {
        [Header("Refs")]
        [SerializeField] private VehicleController _car;
        [SerializeField] private AudioSource _engineSource;
        [SerializeField] private AudioSource _skidSource;
        [SerializeField] private AudioSource _windSource;
        [SerializeField] private AudioSource _nitroSource;
        [SerializeField] private AudioSource _oneShotSource;

        [Header("Sample Override (optional licensed clips)")]
        [SerializeField] private AudioClip _engineLoopClip;
        [SerializeField] private AudioClip _skidLoopClip;

        private float _baseHz = 70f, _topHz = 320f;
        private int _lastGear = 1;
        private bool _wasDrifting;
        private AudioClip _crashA, _crashB, _slide;

        /// <summary>Impact power of the last thud (tests + debugging).</summary>
        public float LastThudPower { get; private set; } = -1f;

        /// <summary>Drift-initiate whooshes played (tests + debugging).</summary>
        public int SlidePlays { get; private set; }

        private void Awake()
        {
            if (_car == null) _car = GetComponent<VehicleController>();
            if (_engineSource == null) _engineSource = GetComponent<AudioSource>();
            SetupLoop(_engineSource, null);
            _skidSource = EnsureLoopVoice("SkidVoice", _skidSource,
                _skidLoopClip != null ? _skidLoopClip : SynthEngine.SkidLoop());
            _windSource = EnsureLoopVoice("WindVoice", _windSource, SynthEngine.WindLoop());
            _nitroSource = EnsureLoopVoice("NitroVoice", _nitroSource, SynthEngine.NitroLoop());

            if (_oneShotSource == null)
            {
                var go = new GameObject("OneShotVoice");
                go.transform.SetParent(transform);
                _oneShotSource = go.AddComponent<AudioSource>();
            }
            _oneShotSource.spatialBlend = 0.6f;
            // Free CC0 samples; synth thud covers when missing (#19).
            _crashA = Resources.Load<AudioClip>("Audio/SFX/car_crash-1");
            _crashB = Resources.Load<AudioClip>("Audio/SFX/car_crash-2");
            _slide = Resources.Load<AudioClip>("Audio/SFX/slide");
        }

        private AudioSource EnsureLoopVoice(string name, AudioSource existing, AudioClip clip)
        {
            var src = existing;
            if (src == null)
            {
                var go = new GameObject(name);
                go.transform.SetParent(transform);
                src = go.AddComponent<AudioSource>();
            }
            src.clip = clip;
            SetupLoop(src, clip);
            src.volume = 0f;
            return src;
        }

        private static void SetupLoop(AudioSource src, AudioClip clip)
        {
            if (clip != null) src.clip = clip;
            src.loop = true;
            src.playOnAwake = false;
            src.spatialBlend = 0.6f;
            src.minDistance = 8f;
            src.maxDistance = 120f;
        }

        private void Start()
        {
            float rasp = 0.35f, turbo = 0.4f;
            bool electric = false;
            if (_car != null && _car.Data != null)
            {
                _baseHz = _car.Data.EngineBaseHz;
                _topHz = _car.Data.EngineTopHz;
                rasp = _car.Data.EngineRasp;
                turbo = _car.Data.TurboWhistle;
                electric = _car.Data.Class == VehicleClass.Electric;
            }
            // Built here (not Awake): per-car character needs loaded data.
            _engineSource.clip = _engineLoopClip != null ? _engineLoopClip
                : SynthEngine.EngineLoop(rasp, turbo, electric);
            _engineSource.Play();
            _skidSource.Play();
            _windSource.Play();
            _nitroSource.Play();
        }

        private void Update()
        {
            if (_car == null || _car.Data == null) return;
            float rpm = _car.Rpm01;
            bool nitro = _car.Nitro != null && _car.Nitro.IsBurning;

            float hz = Mathf.Lerp(_baseHz, _topHz, rpm) * (nitro ? 1.18f : 1f);
            // Synth loops render at 110Hz base; pitch retunes across rpm.
            _engineSource.pitch = Mathf.Clamp(hz / 110f, 0.4f, 4.5f);
            _engineSource.volume = 0.35f + rpm * 0.5f + (nitro ? 0.15f : 0f);

            if (_car.Gear != _lastGear)
            {
                _lastGear = _car.Gear;
                PlayShiftBlip();
            }

            // Skid: drifting or hard braking at speed.
            bool skidding = (_car.IsDrifting || _car.Input.Brake > 0.6f) && _car.SpeedKmh > 40f;
            float skidTarget = skidding ? Mathf.Clamp01(_car.SpeedMs / 40f) * 0.55f : 0f;
            _skidSource.volume = Mathf.MoveTowards(_skidSource.volume, skidTarget, Time.deltaTime * 3f);
            _skidSource.pitch = 0.9f + _car.SpeedMs * 0.004f;

            // Drift-initiate whoosh on the rising edge.
            if (_car.IsDrifting && !_wasDrifting && _oneShotSource != null)
            {
                if (_slide != null) _oneShotSource.PlayOneShot(_slide, 0.5f);
                SlidePlays++;
            }
            _wasDrifting = _car.IsDrifting;

            // Wind rises with speed; nitro roar only while burning.
            float windTarget = Mathf.Clamp01((_car.SpeedKmh - 60f) / 200f) * 0.35f;
            _windSource.volume = Mathf.MoveTowards(_windSource.volume, windTarget, Time.deltaTime * 2f);
            float nitroTarget = nitro ? 0.5f : 0f;
            _nitroSource.volume = Mathf.MoveTowards(_nitroSource.volume, nitroTarget, Time.deltaTime * 6f);
        }

        public void OnCollisionImpact(float impact)
        {
            if (_oneShotSource == null || impact < 4f) return;
            float power = Mathf.Clamp01(impact / 30f);
            LastThudPower = power;
            var crash = (Time.frameCount & 1) == 0 ? _crashA : _crashB;
            if (crash != null) _oneShotSource.PlayOneShot(crash, 0.4f + power * 0.5f);
            else
            {
                uint seed = (uint)(Time.frameCount * 2654435761u + 7u);
                _oneShotSource.PlayOneShot(SynthEngine.Thud(power, seed), 0.7f);
            }
        }

        private void PlayShiftBlip()
        {
            if (_oneShotSource == null) return;
            _oneShotSource.PlayOneShot(SynthEngine.ShiftBlip(), 0.35f);
        }
    }
}
