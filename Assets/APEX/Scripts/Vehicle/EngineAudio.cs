using UnityEngine;

namespace Apex.Vehicle
{
    /// <summary>
    /// Per-car procedural engine voice. Until licensed/original engine samples
    /// land (see ASSET_MANIFEST), this synthesizes a clean, clearly-labelled
    /// placeholder tone so the game is fully audible and testable.
    /// RPM -> pitch/filter; gear shifts blip; nitro raises pitch; skid noise.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class VehicleAudioBridge : MonoBehaviour
    {
        [Header("Refs")]
        [SerializeField] private VehicleController _car;
        [SerializeField] private AudioSource _engineSource;
        [SerializeField] private AudioSource _skidSource;
        [SerializeField] private AudioSource _oneShotSource;

        [Header("Sample Override (optional licensed clips)")]
        [SerializeField] private AudioClip _engineLoopClip;
        [SerializeField] private AudioClip _skidLoopClip;

        private const int SynthRate = 22050;
        private float _phase;
        private float _noiseSeed;
        private float _baseHz = 70f, _topHz = 320f, _rasp = 0.35f, _turbo = 0.4f;
        private int _lastGear = 1;
        private float _shiftBlip;

        private void Awake()
        {
            if (_car == null) _car = GetComponent<VehicleController>();
            if (_engineSource == null) _engineSource = GetComponent<AudioSource>();
            _engineSource.loop = true;
            _engineSource.playOnAwake = false;
            _engineSource.spatialBlend = 0.6f;
            _engineSource.minDistance = 8f;
            _engineSource.maxDistance = 120f;

            if (_engineLoopClip == null)
                _engineSource.clip = BuildEngineLoop();
            else
                _engineSource.clip = _engineLoopClip;

            if (_skidSource == null)
            {
                var go = new GameObject("SkidVoice");
                go.transform.SetParent(transform);
                _skidSource = go.AddComponent<AudioSource>();
            }
            _skidSource.loop = true;
            _skidSource.playOnAwake = false;
            _skidSource.clip = _skidLoopClip != null ? _skidLoopClip : BuildNoiseLoop();
            _skidSource.volume = 0f;
            _skidSource.spatialBlend = 0.6f;

            if (_oneShotSource == null)
            {
                var go = new GameObject("OneShotVoice");
                go.transform.SetParent(transform);
                _oneShotSource = go.AddComponent<AudioSource>();
            }
            _oneShotSource.spatialBlend = 0.6f;
        }

        private void Start()
        {
            if (_car != null && _car.Data != null)
            {
                _baseHz = _car.Data.EngineBaseHz;
                _topHz = _car.Data.EngineTopHz;
                _rasp = _car.Data.EngineRasp;
                _turbo = _car.Data.TurboWhistle;
            }
            _engineSource.Play();
            _skidSource.Play();
        }

        private void Update()
        {
            if (_car == null || _car.Data == null) return;
            float rpm = _car.Rpm01;
            bool nitro = _car.Nitro != null && _car.Nitro.IsBurning;

            float hz = Mathf.Lerp(_baseHz, _topHz, rpm) * (nitro ? 1.18f : 1f);
            // Our synth loop is rendered at 110Hz base; pitch retunes it.
            _engineSource.pitch = Mathf.Clamp(hz / 110f, 0.4f, 4.5f);
            _engineSource.volume = 0.35f + rpm * 0.5f + (nitro ? 0.15f : 0f);

            if (_car.Gear != _lastGear)
            {
                _lastGear = _car.Gear;
                _shiftBlip = 1f;
                PlayShiftBlip();
            }
            _shiftBlip = Mathf.Max(0f, _shiftBlip - Time.deltaTime * 4f);

            // Skid: drifting or hard braking at speed.
            bool skidding = (_car.IsDrifting || _car.Input.Brake > 0.6f) && _car.SpeedKmh > 40f;
            float target = skidding ? Mathf.Clamp01(_car.SpeedMs / 40f) * 0.55f : 0f;
            _skidSource.volume = Mathf.MoveTowards(_skidSource.volume, target, Time.deltaTime * 3f);
            _skidSource.pitch = 0.9f + _car.SpeedMs * 0.004f;
        }

        public void OnCollisionImpact(float impact)
        {
            // Placeholder thud: filtered noise burst via one-shot synth clip.
            if (_oneShotSource == null || impact < 4f) return;
            _oneShotSource.PlayOneShot(BuildThud(Mathf.Clamp01(impact / 30f)), 0.7f);
        }

        private void PlayShiftBlip()
        {
            if (_oneShotSource == null) return;
            _oneShotSource.pitch = 1.4f;
            _oneShotSource.PlayOneShot(BuildThud(0.25f), 0.35f);
            _oneShotSource.pitch = 1f;
        }

        // ---- Procedural placeholder clips (labelled; replaced by real SFX) ----

        private AudioClip BuildEngineLoop()
        {
            int len = SynthRate; // 1 second loop
            var clip = AudioClip.Create("PROC_EngineLoop", len, 1, SynthRate, false);
            float[] data = new float[len];
            float f0 = 110f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)SynthRate;
                float ph = 2f * Mathf.PI * f0 * t;
                // Saw-ish stack + sub octave + rasp harmonics.
                float s = Mathf.Sin(ph) * 0.5f
                        + Mathf.Sin(ph * 2f) * 0.25f * (0.4f + _rasp)
                        + Mathf.Sin(ph * 0.5f) * 0.35f
                        + Mathf.Sin(ph * 3.02f) * 0.12f * _rasp
                        + Mathf.Sin(ph * 8f + 1.3f) * 0.05f * _turbo;
                data[i] = Mathf.Clamp(s * 0.6f, -1f, 1f);
            }
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip BuildNoiseLoop()
        {
            int len = SynthRate / 2;
            var clip = AudioClip.Create("PROC_SkidLoop", len, 1, SynthRate, false);
            float[] data = new float[len];
            var rng = new System.Random(1234);
            float last = 0f;
            for (int i = 0; i < len; i++)
            {
                float white = (float)rng.NextDouble() * 2f - 1f;
                last = last * 0.86f + white * 0.14f; // band-ish
                data[i] = last * 2.2f;
            }
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip BuildThud(float power)
        {
            int len = SynthRate / 6;
            var clip = AudioClip.Create("PROC_Thud", len, 1, SynthRate, false);
            float[] data = new float[len];
            var rng = new System.Random((int)(Time.time * 1000f) + 7);
            for (int i = 0; i < len; i++)
            {
                float k = i / (float)len;
                float env = (1f - k) * (1f - k);
                float s = Mathf.Sin(2f * Mathf.PI * (90f - 50f * k) * i / SynthRate) * 0.8f
                        + ((float)rng.NextDouble() * 2f - 1f) * 0.3f * (1f - k);
                data[i] = s * env * (0.4f + power);
            }
            clip.SetData(data, 0);
            return clip;
        }
    }
}
