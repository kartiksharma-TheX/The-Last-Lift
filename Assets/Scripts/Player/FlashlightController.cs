using UnityEngine;
using LastLift.Core;

namespace LastLift.Player
{
    /// <summary>
    /// Handheld flashlight with battery drain, flicker on low charge, and a
    /// public IsOn flag the Occupant AI reads to decide whether it can see you.
    /// </summary>
    public class FlashlightController : MonoBehaviour
    {
        public float BatteryMax = 100f;
        public float DrainPerSecond = 0.42f;
        public float Range = 16f;
        public float Intensity = 3.4f;
        public float Angle = 46f;

        public float Battery { get; private set; } = 100f;
        public bool IsOn { get; private set; }
        public Light Beam { get; private set; }

        PlayerInput _input;
        float _flickerTimer;
        float _flickerValue = 1f;
        bool _forcedOff;
        float _forcedOffUntil;

        public void Init(PlayerInput input)
        {
            _input = input;
            Battery = 100f;
            var go = new GameObject("Flashlight");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0.16f, -0.10f, 0.12f);
            var l = go.AddComponent<Light>();
            l.type = LightType.Spot;
            l.range = Range;
            l.spotAngle = Angle;
            l.innerSpotAngle = Angle * 0.45f;
            l.intensity = Intensity;
            l.color = new Color(1f, 0.96f, 0.88f);
            l.shadows = LightShadows.Soft;
            l.shadowStrength = 0.75f;
            l.shadowBias = 0.05f;
            l.shadowNormalBias = 0.4f;
            l.renderMode = LightRenderMode.ForcePixel;
            l.enabled = false;
            Beam = l;
            IsOn = false;
        }

        void Update()
        {
            if (_input != null && _input.FlashlightPressed) Toggle();

            if (IsOn && !_forcedOff)
            {
                Battery = Mathf.Max(0f, Battery - DrainPerSecond * Time.deltaTime);
                if (Battery <= 0f) { IsOn = false; Beam.enabled = false; }
            }

            if (_forcedOff && Time.time > _forcedOffUntil) _forcedOff = false;

            if (IsOn)
            {
                float low = Mathf.InverseLerp(28f, 0f, Battery);
                _flickerTimer -= Time.deltaTime;
                if (_flickerTimer <= 0f)
                {
                    _flickerTimer = Random.Range(0.04f, Mathf.Lerp(1.2f, 0.09f, low));
                    _flickerValue = (low > 0.05f && Random.value < low * 0.55f) ? Random.Range(0.05f, 0.5f) : 1f;
                }
                float target = Intensity * _flickerValue;
                Beam.intensity = Mathf.Lerp(Beam.intensity, target, Time.deltaTime * 26f);
                Beam.enabled = !_forcedOff && _flickerValue > 0.03f;
            }
        }

        public void Toggle()
        {
            if (Battery <= 0f) return;
            IsOn = !IsOn;
            Beam.enabled = IsOn;
            LastLift.Audio.AudioDirector.Instance?.Play2D("flashlight_click", 0.5f, Random.Range(0.95f, 1.05f));
        }

        /// <summary>Used by the Horror Director for scripted blackouts.</summary>
        public void ForceOff(float seconds)
        {
            _forcedOff = true;
            _forcedOffUntil = Time.time + seconds;
            if (Beam != null) Beam.enabled = false;
        }

        public void AddBattery(float amount)
        {
            Battery = Mathf.Clamp(Battery + amount, 0f, BatteryMax);
        }

        public float Battery01 => BatteryMax <= 0f ? 0f : Battery / BatteryMax;
    }
}
