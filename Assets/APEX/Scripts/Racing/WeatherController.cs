using System.Collections.Generic;
using UnityEngine;
using Apex.Physics;

namespace Apex.Racing
{
    /// <summary>
    /// Runtime weather (#20): fog/lighting presets, rain/snow/sand particles,
    /// ambience loops, and road-surface flips (wet/snow/sand grip). Scene
    /// builders bake the track default via ApplyStatic; races switch presets
    /// live through RaceConfig.WeatherId. Snow is silent (realistic); storms
    /// roar.
    /// </summary>
    public class WeatherController : MonoBehaviour
    {
        public enum Fall { None, Rain, Snow, Sand }

        [System.Serializable]
        public struct Preset
        {
            public Color FogColor;
            public float FogDensity;
            public Color AmbientSky;
            public Color AmbientGround;
            public Color SunColor;
            public float SunIntensity;
            public Fall Fall;
            public float FallIntensity;
            public SurfaceType RoadSurface;
            public string Ambience;
            public float AmbienceVolume;
        }

        private static readonly Dictionary<string, Preset> Presets = new Dictionary<string, Preset>
        {
            ["clear_day"] = new Preset
            {
                FogColor = new Color(0.6f, 0.68f, 0.8f), FogDensity = 0.0008f,
                AmbientSky = new Color(0.55f, 0.62f, 0.75f), AmbientGround = new Color(0.25f, 0.3f, 0.2f),
                SunColor = new Color(1f, 0.97f, 0.9f), SunIntensity = 1.3f,
                Fall = Fall.None, RoadSurface = SurfaceType.Asphalt,
            },
            ["clear_night"] = new Preset
            {
                FogColor = new Color(0.03f, 0.04f, 0.09f), FogDensity = 0.004f,
                AmbientSky = new Color(0.08f, 0.1f, 0.2f), AmbientGround = new Color(0.02f, 0.02f, 0.04f),
                SunColor = new Color(0.55f, 0.65f, 0.95f), SunIntensity = 0.4f,
                Fall = Fall.None, RoadSurface = SurfaceType.Asphalt,
            },
            ["sunset"] = new Preset
            {
                FogColor = new Color(0.35f, 0.2f, 0.3f), FogDensity = 0.002f,
                AmbientSky = new Color(0.35f, 0.25f, 0.35f), AmbientGround = new Color(0.15f, 0.1f, 0.15f),
                SunColor = new Color(1f, 0.5f, 0.25f), SunIntensity = 1f,
                Fall = Fall.None, RoadSurface = SurfaceType.Asphalt,
            },
            ["golden_hour"] = new Preset
            {
                FogColor = new Color(0.6f, 0.55f, 0.45f), FogDensity = 0.0012f,
                AmbientSky = new Color(0.55f, 0.5f, 0.45f), AmbientGround = new Color(0.3f, 0.28f, 0.2f),
                SunColor = new Color(1f, 0.8f, 0.55f), SunIntensity = 1.2f,
                Fall = Fall.None, RoadSurface = SurfaceType.Asphalt,
            },
            ["light_rain"] = new Preset
            {
                FogColor = new Color(0.25f, 0.28f, 0.35f), FogDensity = 0.004f,
                AmbientSky = new Color(0.3f, 0.33f, 0.4f), AmbientGround = new Color(0.12f, 0.12f, 0.14f),
                SunColor = new Color(0.6f, 0.65f, 0.75f), SunIntensity = 0.5f,
                Fall = Fall.Rain, FallIntensity = 0.4f, RoadSurface = SurfaceType.Wet,
                Ambience = "rain-loop", AmbienceVolume = 0.25f,
            },
            ["rain_night"] = new Preset
            {
                FogColor = new Color(0.08f, 0.09f, 0.12f), FogDensity = 0.006f,
                AmbientSky = new Color(0.1f, 0.11f, 0.16f), AmbientGround = new Color(0.03f, 0.03f, 0.05f),
                SunColor = new Color(0.4f, 0.5f, 0.8f), SunIntensity = 0.3f,
                Fall = Fall.Rain, FallIntensity = 1f, RoadSurface = SurfaceType.Wet,
                Ambience = "rain-loop", AmbienceVolume = 0.45f,
            },
            ["wet_night"] = new Preset
            {
                FogColor = new Color(0.06f, 0.07f, 0.1f), FogDensity = 0.005f,
                AmbientSky = new Color(0.09f, 0.1f, 0.14f), AmbientGround = new Color(0.03f, 0.03f, 0.04f),
                SunColor = new Color(0.45f, 0.55f, 0.85f), SunIntensity = 0.35f,
                Fall = Fall.None, RoadSurface = SurfaceType.Wet,
            },
            ["snow"] = new Preset
            {
                FogColor = new Color(0.7f, 0.75f, 0.85f), FogDensity = 0.003f,
                AmbientSky = new Color(0.55f, 0.6f, 0.7f), AmbientGround = new Color(0.4f, 0.42f, 0.5f),
                SunColor = new Color(1f, 0.98f, 0.92f), SunIntensity = 0.9f,
                Fall = Fall.Snow, FallIntensity = 0.7f, RoadSurface = SurfaceType.Snow,
            },
            ["fog"] = new Preset
            {
                FogColor = new Color(0.45f, 0.47f, 0.5f), FogDensity = 0.012f,
                AmbientSky = new Color(0.4f, 0.42f, 0.46f), AmbientGround = new Color(0.15f, 0.15f, 0.16f),
                SunColor = new Color(0.7f, 0.72f, 0.75f), SunIntensity = 0.4f,
                Fall = Fall.None, RoadSurface = SurfaceType.Asphalt,
            },
            ["sandstorm"] = new Preset
            {
                FogColor = new Color(0.75f, 0.6f, 0.4f), FogDensity = 0.009f,
                AmbientSky = new Color(0.6f, 0.5f, 0.35f), AmbientGround = new Color(0.35f, 0.27f, 0.17f),
                SunColor = new Color(1f, 0.8f, 0.55f), SunIntensity = 0.7f,
                Fall = Fall.Sand, FallIntensity = 1f, RoadSurface = SurfaceType.Sand,
                Ambience = "sandstorm", AmbienceVolume = 0.5f,
            },
        };

        public static bool HasPreset(string id) => Presets.ContainsKey(id);

        public static Preset GetPreset(string id)
        {
            if (id != null && Presets.TryGetValue(id, out var p)) return p;
            return Presets["clear_night"];
        }

        /// <summary>Bakes fog/ambient/sun/road for a preset. Editor-safe.</summary>
        public static void ApplyStatic(string id)
        {
            var p = GetPreset(id);
            RenderSettings.fog = true;
            RenderSettings.fogColor = p.FogColor;
            RenderSettings.fogDensity = p.FogDensity;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = p.AmbientSky;
            RenderSettings.ambientGroundColor = p.AmbientGround;
            var sun = Object.FindObjectOfType<Light>();
            if (sun != null && sun.type == LightType.Directional)
            {
                sun.color = p.SunColor;
                sun.intensity = p.SunIntensity;
            }
            var road = GameObject.Find("Road");
            if (road != null)
            {
                var tag = road.GetComponent<SurfaceTag>();
                if (tag != null) tag.Surface = p.RoadSurface;
            }
        }

        /// <summary>Track default baked by the scene builder.</summary>
        public string DefaultWeather = "clear_night";

        /// <summary>Currently applied preset id (tests + debugging).</summary>
        public string Current { get; private set; } = string.Empty;

        private ParticleSystem _fall;
        private AudioSource _ambience;

        /// <summary>Full live switch: statics + particles + ambience.</summary>
        public void Apply(string id)
        {
            if (string.IsNullOrEmpty(id)) return;
            var p = GetPreset(id);
            ApplyStatic(id);
            Current = Presets.ContainsKey(id) ? id : "clear_night";
            SetFall(p);
            SetAmbience(p);
        }

        private void Update()
        {
            // The fall volume follows the camera so coverage never runs out.
            if (_fall != null && _fall.isPlaying && UnityEngine.Camera.main != null)
            {
                var pos = UnityEngine.Camera.main.transform.position;
                _fall.transform.position = new Vector3(pos.x, pos.y + 10f, pos.z);
            }
        }

        private void SetFall(Preset p)
        {
            if (_fall != null) { _fall.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); }
            if (p.Fall == Fall.None)
            {
                if (_fall != null) _fall.gameObject.SetActive(false);
                return;
            }
            if (_fall == null)
            {
                var go = new GameObject("WeatherFall");
                go.transform.SetParent(transform);
                _fall = go.AddComponent<ParticleSystem>();
                var renderer = go.GetComponent<ParticleSystemRenderer>();
                renderer.renderMode = ParticleSystemRenderMode.Billboard;
            }
            _fall.gameObject.SetActive(true);
            var main = _fall.main;
            var emission = _fall.emission;
            var shape = _fall.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(120f, 1f, 120f);
            switch (p.Fall)
            {
                case Fall.Rain:
                    main.startLifetime = 0.7f;
                    main.startSpeed = 28f;
                    main.startSize = 0.12f;
                    main.startColor = new Color(0.6f, 0.7f, 0.9f, 0.7f);
                    main.gravityModifier = 1f;
                    emission.rateOverTime = 1200f * p.FallIntensity;
                    main.maxParticles = 1500;
                    break;
                case Fall.Snow:
                    main.startLifetime = 6f;
                    main.startSpeed = 2.5f;
                    main.startSize = 0.18f;
                    main.startColor = new Color(0.95f, 0.96f, 1f, 0.9f);
                    main.gravityModifier = 0.05f;
                    emission.rateOverTime = 500f * p.FallIntensity;
                    main.maxParticles = 2500;
                    break;
                default: // Sand: fast sideways blast.
                    main.startLifetime = 2.5f;
                    main.startSpeed = 22f;
                    main.startSize = 0.25f;
                    main.startColor = new Color(0.8f, 0.65f, 0.42f, 0.55f);
                    main.gravityModifier = 0.1f;
                    emission.rateOverTime = 900f * p.FallIntensity;
                    main.maxParticles = 2000;
                    break;
            }
            var vel = _fall.velocityOverLifetime;
            vel.enabled = p.Fall == Fall.Sand;
            if (p.Fall == Fall.Sand) vel.x = 18f;
            if (Application.isPlaying) _fall.Play();
        }

        private void SetAmbience(Preset p)
        {
            if (_ambience == null)
            {
                var go = new GameObject("WeatherAmbience");
                go.transform.SetParent(transform);
                _ambience = go.AddComponent<AudioSource>();
                _ambience.loop = true;
                _ambience.playOnAwake = false;
                _ambience.spatialBlend = 0f;
            }
            if (string.IsNullOrEmpty(p.Ambience))
            {
                _ambience.Stop();
                return;
            }
            AudioClip clip = p.Ambience == "sandstorm"
                ? Audio.SynthEngine.WindLoop()
                : Resources.Load<AudioClip>("Audio/SFX/" + p.Ambience);
            if (clip == null) { _ambience.Stop(); return; }
            if (_ambience.clip != clip)
            {
                _ambience.clip = clip;
                _ambience.volume = p.AmbienceVolume;
                // EditMode-safe: tests assert the clip, play mode hears it.
                if (Application.isPlaying) _ambience.Play();
            }
        }
    }
}
