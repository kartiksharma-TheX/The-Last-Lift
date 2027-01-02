using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Apex.Vehicle;

namespace Apex.Tests.PlayMode
{
    /// <summary>
    /// In-editor handling pass (#6): every roster car is driven with real
    /// physics and measured against its rated spec — 0-100 time, reachable
    /// top speed, braking distance, drift character ladder, nitro effect and
    /// steering response. Data comes from the real roster JSON, so this also
    /// proves the tune actually reaches the car.
    /// </summary>
    public class HandlingTests
    {
        private static readonly string[] Ids =
        {
            "ST-01", "ST-02", "SP-01", "SP-02",
            "HY-01", "TR-01", "CX-01", "CL-01",
            "KN-01", "KN-02", "KN-03", "KN-04",
        };

        private readonly List<GameObject> _trash = new List<GameObject>();
        private readonly List<ScriptableObject> _assets = new List<ScriptableObject>();

        [TearDown]
        public void Cleanup()
        {
            foreach (var go in _trash)
                if (go != null) Object.Destroy(go);
            _trash.Clear();
            foreach (var asset in _assets)
                if (asset != null) Object.Destroy(asset);
            _assets.Clear();
        }

        private void EnsureGround()
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "HandlingGround";
            ground.transform.localScale = new Vector3(400f, 1f, 400f);
            _trash.Add(ground);
        }

        private VehicleController Spawn(string id, int lane)
        {
            var data = VehicleRoster.BuildData(id);
            Assert.IsNotNull(data, "roster data for " + id);
            _assets.Add(data);
            var carGo = CarFactory.BuildCar(data, false);
            _trash.Add(carGo);
            var car = carGo.GetComponent<VehicleController>();
            car.ResetTo(new Vector3(-1500f, 0.5f, lane * 10f), Quaternion.LookRotation(Vector3.right));
            car.SetLocked(false);
            return car;
        }

        private static void SetSpeed(VehicleController car, float ms)
        {
            car.Rb.velocity = car.transform.forward * ms;
            car.Rb.angularVelocity = Vector3.zero;
        }

        [UnityTest]
        public IEnumerator Accel_0_100_Matches_Rating_All_Classes()
        {
            EnsureGround();
            var times = new Dictionary<string, float>();
            int lane = 0;
            foreach (var id in Ids)
            {
                var car = Spawn(id, lane++);
                yield return new WaitForSeconds(0.5f); // settle on the ground
                car.Input = new VehicleController.InputState { Throttle = 1f };
                float start = Time.time;
                float timeout = car.Data.ZeroToHundredSec * 1.6f + 4f;
                while (car.SpeedKmh < 100f && Time.time - start < timeout)
                    yield return null;
                Assert.GreaterOrEqual(car.SpeedKmh, 100f, id + " reaches 100 km/h");
                float took = Time.time - start;
                float rated = car.Data.ZeroToHundredSec;
                Assert.LessOrEqual(took, rated * 1.2f + 1f, id + " 0-100 within +20% (" + took + "s)");
                Assert.GreaterOrEqual(took, rated * 0.5f, id + " 0-100 not absurdly fast");
                times[id] = took;
            }
            Assert.Less(times["HY-01"], times["SP-02"], "hyper out-launches electric");
            Assert.Less(times["HY-01"], times["CX-01"], "hyper out-launches concept");
            foreach (var id in Ids)
                if (id != "ST-01") Assert.Greater(times["ST-01"], times[id], "street is slowest");
        }

        [UnityTest]
        public IEnumerator Top_Speed_Is_Reachable_All_Classes()
        {
            EnsureGround();
            int lane = 0;
            foreach (var id in Ids)
            {
                var car = Spawn(id, lane++);
                yield return new WaitForSeconds(0.3f);
                // Skip the long climb: start at 90%, prove equilibrium above 96%.
                SetSpeed(car, 0.9f * car.Data.TopSpeedMs);
                car.Input = new VehicleController.InputState { Throttle = 1f };
                float start = Time.time;
                float target = car.Data.TopSpeedKmh * 0.96f;
                while (car.SpeedKmh < target && Time.time - start < 14f)
                    yield return null;
                Assert.GreaterOrEqual(car.SpeedKmh, target, id + " reaches 96% of rated top speed");
                // Governor: hold on, speed must not run away past the rating.
                yield return new WaitForSeconds(1f);
                Assert.LessOrEqual(car.SpeedKmh, car.Data.TopSpeedKmh + 3f, id + " governed at rating");
            }
        }

        [UnityTest]
        public IEnumerator Braking_100_0_Ordering()
        {
            EnsureGround();
            var dist = new Dictionary<string, float>();
            int lane = 0;
            foreach (var id in Ids)
            {
                var car = Spawn(id, lane++);
                yield return new WaitForSeconds(0.3f);
                SetSpeed(car, 100f / 3.6f);
                car.Input = new VehicleController.InputState { Brake = 1f };
                Vector3 startPos = car.transform.position;
                float start = Time.time;
                while (car.SpeedMs > 0.5f && Time.time - start < 6f)
                    yield return null;
                Assert.LessOrEqual(car.SpeedMs, 0.5f, id + " stops");
                float d = Vector3.Distance(car.transform.position, startPos);
                dist[id] = d;
                Assert.Less(d, 45f, id + " stops within 45m (" + d + "m)");
            }
            Assert.Less(dist["TR-01"], 16f, "track car stops shortest");
            Assert.Greater(dist["CL-01"], dist["TR-01"], "classic (no ABS) stops longer than track");
        }

        [UnityTest]
        public IEnumerator Drift_Ladder_High_Speed_All_Drift()
        {
            EnsureGround();
            int lane = 0;
            foreach (var id in Ids)
            {
                var car = Spawn(id, lane++);
                yield return new WaitForSeconds(0.3f);
                SetSpeed(car, 120f / 3.6f);
                car.Input = new VehicleController.InputState { Throttle = 0.2f, Steer = 1f, Handbrake = true };
                bool ever = false;
                float start = Time.time;
                while (Time.time - start < 1.2f)
                {
                    ever |= car.IsDrifting;
                    yield return null;
                }
                Assert.IsTrue(ever, id + " drifts at 120 km/h with handbrake");
            }
        }

        [UnityTest]
        public IEnumerator Drift_Ladder_75_Splits_By_Character()
        {
            EnsureGround();
            var drifters = new HashSet<string> { "ST-02", "CL-01", "CX-01", "SP-01", "KN-01", "KN-02", "KN-03" };
            int lane = 0;
            foreach (var id in Ids)
            {
                var car = Spawn(id, lane++);
                yield return new WaitForSeconds(0.3f);
                SetSpeed(car, 75f / 3.6f);
                car.Input = new VehicleController.InputState { Throttle = 0.2f, Steer = 1f, Handbrake = true };
                bool ever = false;
                float start = Time.time;
                while (Time.time - start < 1.0f)
                {
                    ever |= car.IsDrifting;
                    yield return null;
                }
                if (drifters.Contains(id))
                    Assert.IsTrue(ever, id + " (initiate<75) must drift at 75 km/h");
                else
                    Assert.IsFalse(ever, id + " (initiate>75) must grip at 75 km/h");
            }
            // Slide pays: drifting at speed scores.
            var tune = Spawn("ST-02", 20);
            SetSpeed(tune, 120f / 3.6f);
            tune.Input = new VehicleController.InputState { Throttle = 0.2f, Steer = 1f, Handbrake = true };
            yield return new WaitForSeconds(0.5f);
            Assert.Greater(tune.DriftScoreRate, 0f, "drifting scores");
        }

        [UnityTest]
        public IEnumerator Nitro_Shortens_0_100()
        {
            EnsureGround();
            string[] ids = { "HY-01", "ST-01" };
            int lane = 0;
            foreach (var id in ids)
            {
                // Baseline.
                var plain = Spawn(id, lane++);
                yield return new WaitForSeconds(0.5f);
                plain.Input = new VehicleController.InputState { Throttle = 1f };
                float start = Time.time;
                while (plain.SpeedKmh < 100f && Time.time - start < 20f)
                    yield return null;
                float baseline = Time.time - start;
                // Nitro run: burning whenever the meter allows.
                var boosted = Spawn(id, lane++);
                yield return new WaitForSeconds(0.5f);
                boosted.Input = new VehicleController.InputState { Throttle = 1f };
                Assert.IsTrue(boosted.Nitro.Activate(), id + " has meter to burn");
                start = Time.time;
                while (boosted.SpeedKmh < 100f && Time.time - start < 20f)
                {
                    if (!boosted.Nitro.IsBurning) boosted.Nitro.Activate();
                    yield return null;
                }
                float withNitro = Time.time - start;
                Assert.Less(withNitro, baseline * 0.9f,
                    id + " nitro 0-100 (" + withNitro + "s) beats baseline (" + baseline + "s)");
            }
        }

        [UnityTest]
        public IEnumerator Steering_Response_Matches_Yaw_Tune()
        {
            EnsureGround();
            var turned = new Dictionary<string, float>();
            int lane = 0;
            foreach (var id in Ids)
            {
                var car = Spawn(id, lane++);
                yield return new WaitForSeconds(0.3f);
                SetSpeed(car, 100f / 3.6f);
                car.Input = new VehicleController.InputState { Throttle = 0.3f, Steer = 1f };
                Vector3 before = car.transform.forward;
                yield return new WaitForSeconds(0.75f);
                float got = Mathf.Abs(Vector3.SignedAngle(before, car.transform.forward, Vector3.up));
                turned[id] = got;
                float authority = car.Data.SteerVsSpeed.Evaluate(27.78f / car.Data.TopSpeedMs);
                float predicted = authority * car.Data.YawResponse * Mathf.Rad2Deg * 0.5f * 0.75f;
                Assert.That(got, Is.InRange(predicted * 0.6f, predicted * 1.4f),
                    id + " turn " + got + "deg vs predicted " + predicted + "deg");
            }
            Assert.Greater(turned["TR-01"], turned["CL-01"], "track out-turns classic");
        }
    }
}
