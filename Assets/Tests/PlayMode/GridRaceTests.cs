using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Apex.AI;
using Apex.Core;
using Apex.Racing;
using Apex.Vehicle;

namespace Apex.Tests.PlayMode
{
    /// <summary>
    /// End-to-end grid test: 6 identical cars, 6 distinct AI personalities,
    /// real countdown, real physics, real tracking. Proves the grid launches
    /// fairly, everyone races, and positions reflect progress (#9).
    /// </summary>
    public class GridRaceTests
    {
        private readonly List<GameObject> _trash = new List<GameObject>();
        private readonly List<Object> _assets = new List<Object>();
        private TrackPath _path;
        private RaceManager _race;
        private RacePositionTracker _tracker;
        private readonly List<VehicleController> _cars = new List<VehicleController>();
        private readonly List<AIDriver> _drivers = new List<AIDriver>();
        private readonly List<Vector3> _spawns = new List<Vector3>();

        [TearDown]
        public void Cleanup()
        {
            EventBus.Unsubscribe<RaceStateEvent>(OnRaceState);
            foreach (var go in _trash)
                if (go != null) Object.Destroy(go);
            _trash.Clear();
            foreach (var a in _assets)
                if (a != null) Object.Destroy(a);
            _assets.Clear();
            _cars.Clear();
            _drivers.Clear();
            _spawns.Clear();
            _path = null;
            _race = null;
            _tracker = null;
        }

        private void OnRaceState(RaceStateEvent e)
        {
            // Mirrors RaceBootstrap: release the field on GO.
            bool racing = e.State == RaceState.Racing;
            foreach (var d in _drivers)
                if (d != null) d.SetRacing(racing);
        }

        private GameObject Track(string name)
        {
            var go = new GameObject(name);
            _trash.Add(go);
            return go;
        }

        [UnityTest]
        public IEnumerator SixCarGrid_Launches_And_Races_Fairly()
        {
            // --- World: ground plane + oval path ---
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "TestGround";
            ground.transform.localScale = new Vector3(60f, 1f, 60f);
            _trash.Add(ground);

            var pathRoot = Track("TestPath");
            // PlayMode AddComponent fires Awake before waypoints: expect it.
            LogAssert.Expect(LogType.Error, "[APEX] TrackPath needs at least 4 waypoints.");
            _path = pathRoot.AddComponent<TrackPath>();
            var wps = new List<Transform>();
            Vector3[] oval =
            {
                new Vector3(0, 0, -160), new Vector3(120, 0, -140), new Vector3(180, 0, -40),
                new Vector3(150, 0, 80), new Vector3(40, 0, 150), new Vector3(-80, 0, 140),
                new Vector3(-170, 0, 60), new Vector3(-150, 0, -80),
            };
            foreach (var p in oval)
            {
                var wp = new GameObject("WP").transform;
                wp.SetParent(pathRoot.transform);
                wp.position = p;
                wps.Add(wp);
            }
            _path.EditorSetWaypoints(wps);

            // --- 6 identical cars (shared data = pure fairness test) ---
            var data = ScriptableObject.CreateInstance<VehicleData>();
            _assets.Add(data);
            var gridRoot = Track("GridSlots");
            var slots = new List<Transform>();
            for (int i = 0; i < 6; i++)
            {
                int row = i / 2;
                float lateral = i % 2 == 0 ? -3f : 3f;
                float d = -(6f + row * 8f);
                Vector3 c = _path.GetPointAtDistance(d);
                Vector3 tan = _path.GetTangentAtDistance(d);
                Vector3 s = Vector3.Cross(Vector3.up, tan).normalized;
                var slot = new GameObject($"Slot_{i}").transform;
                slot.SetParent(gridRoot.transform);
                slot.position = c + s * lateral + Vector3.up * 0.5f;
                slot.rotation = Quaternion.LookRotation(tan);
                slots.Add(slot);

                var carGo = PlaceholderCarFactory.BuildCar(data, i == 0);
                _trash.Add(carGo);
                var car = carGo.GetComponent<VehicleController>();
                _cars.Add(car);

                // Distinct personality per seat (signature params only).
                var rival = ScriptableObject.CreateInstance<AIRivalData>();
                _assets.Add(rival);
                rival.Personality = (AIPersonality)i;
                rival.LinePreference = -0.6f + i * 0.24f;
                switch (rival.Personality)
                {
                    case AIPersonality.AggressiveOvertaker:
                        rival.Aggression = 0.95f; rival.OvertakeBias = 0.95f; break;
                    case AIPersonality.DefensiveRacer:
                        rival.DefensiveBias = 0.95f; break;
                    case AIPersonality.PrecisionDriver:
                        rival.MistakeRate = 0.05f; rival.CornerSpeedFactor = 0.97f; break;
                    case AIPersonality.DriftSpecialist:
                        rival.DriftAffinity = 0.95f; break;
                    case AIPersonality.NitroSpecialist:
                        rival.NitroAggression = 0.95f; break;
                    case AIPersonality.ShortcutHunter:
                        rival.ShortcutUsage = 0.95f; break;
                }
                var driver = carGo.AddComponent<AIDriver>();
                driver.Configure(rival, _path, _cars[0], 0.75f, 0.03f);
                _drivers.Add(driver);
            }

            // --- Director: manager + tracker + countdown on one GO ---
            var raceGo = Track("RaceManager");
            _race = raceGo.AddComponent<RaceManager>();
            _tracker = raceGo.AddComponent<RacePositionTracker>();
            raceGo.AddComponent<CountdownController>();
            _race.WireScene(_path, slots.ToArray());
            var config = ScriptableObject.CreateInstance<RaceConfig>();
            _assets.Add(config);
            config.Mode = RaceMode.ClassicCircuit;
            config.Laps = 2;
            _race.Setup(config, new List<VehicleController>(_cars));

            EventBus.Subscribe<RaceStateEvent>(OnRaceState);
            _race.BeginRace();

            // --- Countdown must reach GO ---
            float t = 0f;
            while (_race.State != RaceState.Racing && t < 10f)
            {
                t += Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(RaceState.Racing, _race.State, "countdown must reach GO");
            float[] progressAtGo = new float[6];
            for (int i = 0; i < 6; i++)
            {
                _spawns.Add(_cars[i].transform.position);
                progressAtGo[i] = _tracker.GetRacer(i).Progress;
            }

            // --- Let the grid race ---
            yield return new WaitForSeconds(6f);

            Assert.AreEqual(RaceState.Racing, _race.State, "2-lap race still running");
            var positions = new HashSet<int>();
            float minProgress = float.MaxValue, maxProgress = float.MinValue;
            for (int i = 0; i < 6; i++)
            {
                var rs = _tracker.GetRacer(i);
                Assert.IsNotNull(rs, $"tracker state for car {i}");
                float moved = (_cars[i].transform.position - _spawns[i]).magnitude;
                Assert.Greater(moved, 5f, $"car {i} must drive off the grid");
                Assert.Greater(rs.Progress, progressAtGo[i] + 15f,
                    $"car {i} must advance down the track");
                Assert.IsFalse(rs.Finished, "nobody finishes 2 laps in 6s");
                positions.Add(rs.Position);
                minProgress = Mathf.Min(minProgress, rs.Progress);
                maxProgress = Mathf.Max(maxProgress, rs.Progress);
            }
            Assert.AreEqual(6, positions.Count, "positions 1..6 all distinct");
            Assert.Greater(maxProgress - minProgress, 3f, "field spreads (differential racing)");
            Assert.That(_tracker.PlayerPosition(), Is.InRange(1, 6));
        }
    }
}
