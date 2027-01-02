using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Apex.Physics;
using Apex.Racing;

namespace Apex.Tests.EditMode
{
    /// <summary>
    /// Weather preset tests (#20): all 10 presets valid, unknown ids fall
    /// back, static bakes set fog/road, live switches drive particles +
    /// ambience. RenderSettings are saved and restored around each test.
    /// </summary>
    public class WeatherTests
    {
        private readonly List<GameObject> _trash = new List<GameObject>();
        private bool _fog;
        private Color _fogColor;
        private float _fogDensity;
        private UnityEngine.Rendering.AmbientMode _ambientMode;
        private Color _ambientSky, _ambientGround;

        private static readonly string[] AllPresets =
        {
            "clear_day", "clear_night", "sunset", "golden_hour", "light_rain",
            "rain_night", "wet_night", "snow", "fog", "sandstorm",
        };

        [SetUp]
        public void SaveRenderSettings()
        {
            _fog = RenderSettings.fog;
            _fogColor = RenderSettings.fogColor;
            _fogDensity = RenderSettings.fogDensity;
            _ambientMode = RenderSettings.ambientMode;
            _ambientSky = RenderSettings.ambientSkyColor;
            _ambientGround = RenderSettings.ambientGroundColor;
        }

        [TearDown]
        public void Cleanup()
        {
            RenderSettings.fog = _fog;
            RenderSettings.fogColor = _fogColor;
            RenderSettings.fogDensity = _fogDensity;
            RenderSettings.ambientMode = _ambientMode;
            RenderSettings.ambientSkyColor = _ambientSky;
            RenderSettings.ambientGroundColor = _ambientGround;
            foreach (var go in _trash)
                if (go != null) Object.DestroyImmediate(go);
            _trash.Clear();
        }

        private GameObject Mk(string name)
        {
            var go = new GameObject(name);
            _trash.Add(go);
            return go;
        }

        [Test]
        public void All_Presets_Are_Valid()
        {
            Assert.AreEqual(10, AllPresets.Length, "preset count locked");
            foreach (string id in AllPresets)
            {
                Assert.IsTrue(WeatherController.HasPreset(id), id);
                var p = WeatherController.GetPreset(id);
                Assert.Greater(p.FogDensity, 0f, id + " fog");
                Assert.Greater(p.SunIntensity, 0f, id + " sun");
            }
            Assert.AreEqual(SurfaceType.Wet, WeatherController.GetPreset("rain_night").RoadSurface);
            Assert.AreEqual(SurfaceType.Snow, WeatherController.GetPreset("snow").RoadSurface);
            Assert.AreEqual(SurfaceType.Sand, WeatherController.GetPreset("sandstorm").RoadSurface);
            Assert.AreEqual(SurfaceType.Asphalt, WeatherController.GetPreset("clear_day").RoadSurface);
        }

        [Test]
        public void Unknown_Preset_Falls_Back()
        {
            var p = WeatherController.GetPreset("nope");
            var night = WeatherController.GetPreset("clear_night");
            Assert.AreEqual(night.FogDensity, p.FogDensity, "fallback values");
            var wc = Mk("WC").AddComponent<WeatherController>();
            wc.Apply("nope");
            Assert.AreEqual("clear_night", wc.Current, "fallback id");
        }

        [Test]
        public void ApplyStatic_Sets_Fog_Sun_And_Road()
        {
            var sunGo = Mk("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            var road = Mk("Road");
            var tag = road.AddComponent<SurfaceTag>();
            tag.Surface = SurfaceType.Asphalt;

            WeatherController.ApplyStatic("snow");
            Assert.IsTrue(RenderSettings.fog, "fog on");
            Assert.AreEqual(0.003f, RenderSettings.fogDensity, 0.0001f, "snow fog");
            Assert.AreEqual(SurfaceType.Snow, tag.Surface, "road snow");
            Assert.AreEqual(0.9f, sun.intensity, 0.001f, "dim sun");

            WeatherController.ApplyStatic("rain_night");
            Assert.AreEqual(SurfaceType.Wet, tag.Surface, "road wet");
            Assert.AreEqual(0.006f, RenderSettings.fogDensity, 0.0001f, "rain fog");
        }

        [Test]
        public void Apply_Rain_Drives_Fall_And_Ambience()
        {
            var wc = Mk("WC").AddComponent<WeatherController>();
            wc.Apply("rain_night");
            Assert.AreEqual("rain_night", wc.Current);
            var fall = wc.GetComponentInChildren<ParticleSystem>();
            Assert.IsNotNull(fall, "fall system");
            Assert.IsTrue(fall.gameObject.activeSelf, "fall active");
            Assert.AreEqual(1200f, fall.emission.rateOverTime.constant, 1f, "rain rate");
            var ambience = wc.GetComponentInChildren<AudioSource>();
            Assert.IsNotNull(ambience.clip, "ambience clip");
            Assert.AreEqual("rain-loop", ambience.clip.name, "rain loop");
            Assert.IsTrue(ambience.loop, "ambience loops");

            // Snow is silent; clear skies stop the fall.
            wc.Apply("snow");
            Assert.AreEqual("snow", wc.Current);
            Assert.IsFalse(ambience.isPlaying, "snow silent");
            wc.Apply("clear_day");
            Assert.IsFalse(fall.gameObject.activeSelf, "fall off");
        }

        [Test]
        public void Apply_Sandstorm_Roars_With_Synth_Wind()
        {
            var wc = Mk("WC").AddComponent<WeatherController>();
            wc.Apply("sandstorm");
            var ambience = wc.GetComponentInChildren<AudioSource>();
            Assert.IsNotNull(ambience.clip, "storm clip");
            Assert.IsTrue(ambience.clip.name.StartsWith("APEX_"), "synth wind, got " + ambience.clip.name);
        }
    }
}
