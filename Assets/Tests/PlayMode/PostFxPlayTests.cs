using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Apex.Camera;
using Apex.Core;
using Apex.Vehicle;

namespace Apex.Tests.PlayMode
{
    /// <summary>
    /// Post + trauma behaviour (#31): nitro drives chroma, crashes kick
    /// trauma/vignette and decay, wins swell bloom. Mapping values only —
    /// no pixels asserted (headless-safe).
    /// </summary>
    public class PostFxPlayTests
    {
        private readonly List<GameObject> _trash = new List<GameObject>();
        private readonly List<ScriptableObject> _assets = new List<ScriptableObject>();

        [TearDown]
        public void Cleanup()
        {
            foreach (var go in _trash)
                if (go != null) Object.Destroy(go);
            _trash.Clear();
            foreach (var so in _assets)
                if (so != null) Object.Destroy(so);
            _assets.Clear();
        }

        private VehicleController SpawnPlayer()
        {
            var data = VehicleRoster.BuildData("ST-01");
            _assets.Add(data);
            var carGo = CarFactory.BuildCar(data, true);
            _trash.Add(carGo);
            var car = carGo.GetComponent<VehicleController>();
            car.ResetTo(new Vector3(0f, 0.5f, 0f), Quaternion.identity);
            car.SetLocked(false);
            return car;
        }

        [UnityTest]
        public IEnumerator Nitro_Drives_Chroma()
        {
            var car = SpawnPlayer();
            var fxGo = new GameObject("TestPostFx");
            _trash.Add(fxGo);
            var fx = fxGo.AddComponent<RacePostFx>();
            var volume = fxGo.AddComponent<Volume>();
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            _assets.Add(profile);
            volume.profile = profile;
            fx.Bind(volume, 0.6f, 0.25f);
            fx.Follow(car);
            yield return null;
            float calm = fx.CurrentChroma;
            Assert.IsTrue(car.Nitro.Activate(), "meter to burn");
            car.Input = new VehicleController.InputState { Throttle = 1f };
            yield return new WaitForSeconds(0.3f);
            Assert.Greater(fx.CurrentChroma, calm + 0.2f, "nitro kicks chroma");
            Assert.Greater(fx.CurrentBloom, 0.6f, "nitro swells bloom");
        }

        [UnityTest]
        public IEnumerator Crash_Kicks_Trauma_Then_Decays()
        {
            var car = SpawnPlayer();
            var camGo = new GameObject("TestRaceCam");
            _trash.Add(camGo);
            camGo.AddComponent<UnityEngine.Camera>();
            var rig = camGo.AddComponent<RaceCamera>();
            rig.Follow(car);
            var fxGo = new GameObject("TestPostFx");
            _trash.Add(fxGo);
            var fx = fxGo.AddComponent<RacePostFx>();
            fx.Bind(null, 0.6f, 0.25f);
            fx.Follow(car);
            yield return null;
            Assert.AreEqual(0f, rig.Trauma, 0.001f, "starts calm");
            EventBus.Publish(new CrashEvent
            {
                RacerIndex = car.RacerIndex,
                Impact = 30f,
                Point = car.transform.position,
            });
            yield return null;
            Assert.Greater(rig.Trauma, 0.5f, "crash kicks trauma");
            Assert.Greater(fx.CrashPulse, 0.5f, "crash pulses vignette");
            float kicked = rig.Trauma;
            yield return new WaitForSeconds(0.6f);
            Assert.Less(rig.Trauma, kicked, "trauma decays");
            Assert.Less(fx.CrashPulse, 0.6f, "pulse decays");
        }

        [UnityTest]
        public IEnumerator Win_Swells_Bloom()
        {
            var car = SpawnPlayer();
            var fxGo = new GameObject("TestPostFx");
            _trash.Add(fxGo);
            var fx = fxGo.AddComponent<RacePostFx>();
            fx.Bind(null, 0.6f, 0.25f);
            fx.Follow(car);
            yield return null;
            float racing = fx.CurrentBloom;
            EventBus.Publish(new RaceFinishedEvent
            {
                Order = new[] { 0 },
                Times = new[] { 60f },
                PlayerWon = true,
            });
            yield return null;
            Assert.Greater(fx.CurrentBloom, racing + 0.4f, "win swells bloom");
        }
    }
}
