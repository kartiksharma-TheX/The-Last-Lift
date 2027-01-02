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
        private float _markTimer;
        private bool _nitroOn;

        /// <summary>One-shots spawned (tests + debugging).</summary>
        public int SkidPuffsSpawned { get; private set; }

        public int SkidmarksLaid { get; private set; }
        public int SparkBursts { get; private set; }

        /// <summary>Flame systems currently playing (tests).</summary>
        public int FlamesPlaying
        {
            get
            {
                int n = 0;
                if (_nitroFlames != null)
                    foreach (var p in _nitroFlames)
                        if (p != null && p.isPlaying) n++;
                return n;
            }
        }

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
            FxFactory.RegisterOnce();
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

        /// <summary>
        /// Bind code-built per-car systems after Bind (#21). Flame color
        /// follows fuel: Electric gets cyan flames, combustion gets orange.
        /// </summary>
        public void BindFx(float width, float height, float length, bool electric)
        {
            _nitroFlames = FxFactory.BuildNitroFlames(transform,
                width * 0.28f, height * 0.35f, -length * 0.52f, electric);
            var wp = new[]
            {
                new Vector3(-width * 0.42f, 0f, length * 0.34f),
                new Vector3(width * 0.42f, 0f, length * 0.34f),
                new Vector3(-width * 0.42f, 0f, -length * 0.34f),
                new Vector3(width * 0.42f, 0f, -length * 0.34f),
            };
            _tyreSmoke = FxFactory.BuildTyreSmoke(transform, wp);
            _skidAnchors = FxFactory.BuildSkidAnchors(transform, wp);
            SetFlames(false);
        }

        /// <summary>Winner celebration: confetti above the car.</summary>
        public void PlayFinish(bool isPlayerWinner)
        {
            if (!isPlayerWinner || !Application.isPlaying) return;
            FxFactory.RegisterOnce();
            var pm = PoolManager.Instance;
            if (pm == null) return;
            var go = pm.Spawn(FxFactory.ConfettiKey,
                transform.position + Vector3.up * 3f, Quaternion.identity);
            if (go != null) pm.Despawn(FxFactory.ConfettiKey, go, 2.5f);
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

            // Skid puffs + skidmarks via pools at intervals.
            if (smoking && PoolManager.Instance != null && Application.isPlaying)
            {
                _skidTimer -= Time.deltaTime;
                if (_skidTimer <= 0f)
                {
                    _skidTimer = 0.06f;
                    foreach (var a in _skidAnchors)
                    {
                        if (a == null) continue;
                        var puff = PoolManager.Instance.Spawn(_skidPoolKey, a.position, Quaternion.identity);
                        if (puff != null)
                        {
                            PoolManager.Instance.Despawn(_skidPoolKey, puff, 0.8f);
                            SkidPuffsSpawned++;
                        }
                    }
                }
                _markTimer -= Time.deltaTime;
                if (_markTimer <= 0f)
                {
                    _markTimer = 0.12f;
                    foreach (var a in _skidAnchors)
                    {
                        if (a == null) continue;
                        var mark = PoolManager.Instance.Spawn(FxFactory.SkidMarkKey,
                            new Vector3(a.position.x, 0.06f, a.position.z), transform.rotation);
                        if (mark != null)
                        {
                            PoolManager.Instance.Despawn(FxFactory.SkidMarkKey, mark, 12f);
                            SkidmarksLaid++;
                        }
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
            if (!Application.isPlaying) return;
            if (PoolManager.Instance != null && impact > 6f)
            {
                var s = PoolManager.Instance.Spawn(_sparkPoolKey, point, Quaternion.identity);
                if (s != null)
                {
                    PoolManager.Instance.Despawn(_sparkPoolKey, s, 0.6f);
                    SparkBursts++;
                }
            }
        }
    }
}
