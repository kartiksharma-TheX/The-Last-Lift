using UnityEngine;
using Apex.Core;

namespace Apex.Vehicle
{
    /// <summary>
    /// Visual effects driven by vehicle state: brake lights, nitro flames,
    /// tyre smoke, skidmarks, underglow, collision shake/damage hooks.
    /// All spawns go through PoolManager (no Instantiate spikes).
    /// </summary>
    public class VehicleEffects : MonoBehaviour
    {
        [Header("Refs")]
        [SerializeField] private VehicleController _car;
        [SerializeField] private Renderer[] _brakeLights;
        [SerializeField] private ParticleSystem[] _nitroFlames;
        [SerializeField] private ParticleSystem[] _tyreSmoke;
        [SerializeField] private Transform[] _skidAnchors = new Transform[2];
        [SerializeField] private Renderer _underglow;
        [SerializeField] private string _skidPoolKey = "SkidPuff";
        [SerializeField] private string _sparkPoolKey = "Sparks";

        private Material[] _brakeMats;
        private float _smokeRate;
        private float _skidTimer;
        private bool _nitroOn;

        private void Awake()
        {
            if (_car == null) _car = GetComponent<VehicleController>();
            if (_brakeLights != null && _brakeLights.Length > 0)
            {
                _brakeMats = new Material[_brakeLights.Length];
                for (int i = 0; i < _brakeLights.Length; i++)
                    if (_brakeLights[i] != null)
                        _brakeMats[i] = _brakeLights[i].material; // instance per car
            }
            SetFlames(false);
            SetSmoke(false);
        }

        /// <summary>Runtime FX binding (used by factories, no prefab needed).</summary>
        public void Bind(Renderer[] brakeLights, Renderer underglow)
        {
            _brakeLights = brakeLights;
            _underglow = underglow;
            if (_brakeLights != null && _brakeLights.Length > 0)
            {
                _brakeMats = new Material[_brakeLights.Length];
                for (int i = 0; i < _brakeLights.Length; i++)
                    if (_brakeLights[i] != null)
                        _brakeMats[i] = _brakeLights[i].material;
            }
        }

        private void OnEnable()
        {
            EventBus.Subscribe<NitroEvent>(OnNitroEvent);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<NitroEvent>(OnNitroEvent);
        }

        private void OnNitroEvent(NitroEvent e)
        {
            if (_car == null || e.RacerIndex != _car.RacerIndex) return;
            _nitroOn = e.Active;
            SetFlames(e.Active);
            if (e.IsShockwave && PoolManager.Instance != null)
                PoolManager.Instance.Spawn(_sparkPoolKey, transform.position, Quaternion.identity);
        }

        private void Update()
        {
            if (_car == null) return;

            // Brake lights: emissive up when braking.
            bool braking = _car.Input.Brake > 0.1f;
            if (_brakeMats != null)
                foreach (var m in _brakeMats)
                {
                    if (m == null || !m.HasProperty("_EmissionIntensity")) continue;
                    m.SetFloat("_EmissionIntensity", braking ? 4f : 1.2f);
                }

            // Tyre smoke while drifting hard.
            bool smoking = _car.IsDrifting && _car.SpeedKmh > 60f;
            SetSmoke(smoking);

            // Skid puffs via pool at intervals.
            if (smoking && PoolManager.Instance != null)
            {
                _skidTimer -= Time.deltaTime;
                if (_skidTimer <= 0f)
                {
                    _skidTimer = 0.06f;
                    foreach (var a in _skidAnchors)
                    {
                        if (a == null) continue;
                        var puff = PoolManager.Instance.Spawn(_skidPoolKey, a.position, Quaternion.identity);
                        if (puff != null) PoolManager.Instance.Despawn(_skidPoolKey, puff, 0.8f);
                    }
                }
            }
        }

        private void SetFlames(bool on)
        {
            if (_nitroFlames == null) return;
            foreach (var p in _nitroFlames)
            {
                if (p == null) continue;
                if (on && !p.isPlaying) p.Play();
                else if (!on && p.isPlaying) p.Stop();
            }
        }

        private void SetSmoke(bool on)
        {
            _smokeRate = on ? 1f : 0f;
            if (_tyreSmoke == null) return;
            foreach (var p in _tyreSmoke)
            {
                if (p == null) continue;
                var em = p.emission;
                em.rateOverTime = on ? 40f : 0f;
                if (on && !p.isPlaying) p.Play();
            }
        }

        public void SetUnderglow(Color c, bool on)
        {
            if (_underglow == null) return;
            _underglow.material.SetColor("_EmissionColor", on ? c * 2f : Color.black);
            _underglow.gameObject.SetActive(on);
        }

        public void OnCollisionImpact(float impact, Vector3 point)
        {
            if (PoolManager.Instance != null && impact > 6f)
            {
                var s = PoolManager.Instance.Spawn(_sparkPoolKey, point, Quaternion.identity);
                if (s != null) PoolManager.Instance.Despawn(_sparkPoolKey, s, 0.6f);
            }
        }
    }
}
