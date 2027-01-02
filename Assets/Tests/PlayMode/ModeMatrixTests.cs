using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Apex.Core;
using Apex.Progression;
using Apex.Racing;
using Apex.Vehicle;

namespace Apex.Tests.PlayMode
{
    /// <summary>
    /// End-to-end rules matrix for all 13 modes (#9): real countdown, real
    /// RaceManager + tracker ticks, scripted stand-in drivers (teleport race
    /// lines, donuts, nitro burns) instead of AI. Each mode must reach its
    /// documented end state: finish order, eliminations, clocks, targets,
    /// and reward payout.
    /// </summary>
    public class ModeMatrixTests
    {
        // Teleport steps per lap: small enough to cross gates one at a time
        // (gate spacing ~90m), large enough to keep the suite fast.
        private const int StepsPerLap = 160;

        private readonly List<GameObject> _trash = new List<GameObject>();
        private readonly List<Object> _assets = new List<Object>();
        private readonly List<VehicleController> _cars = new List<VehicleController>();
        private TrackPath _path;
        private RaceManager _race;
        private RacePositionTracker _tracker;
        private RaceFinishedEvent? _finished;
        private RewardEvent? _reward;
        private readonly List<EliminationEvent> _eliminations = new List<EliminationEvent>();

        [TearDown]
        public void Cleanup()
        {
            TeardownRace();
        }

        private void OnFinished(RaceFinishedEvent e) { _finished = e; }
        private void OnElimination(EliminationEvent e) { _eliminations.Add(e); }
        private void OnReward(RewardEvent e) { _reward = e; }

        private void TeardownRace()
        {
            EventBus.Unsubscribe<RaceFinishedEvent>(OnFinished);
            EventBus.Unsubscribe<EliminationEvent>(OnElimination);
            EventBus.Unsubscribe<RewardEvent>(OnReward);
            foreach (var go in _trash)
                if (go != null) Object.Destroy(go);
            _trash.Clear();
            foreach (var a in _assets)
                if (a != null) Object.Destroy(a);
            _assets.Clear();
            _cars.Clear();
            _eliminations.Clear();
            _finished = null;
            _reward = null;
            _path = null;
            _race = null;
            _tracker = null;
        }

        private GameObject NewGo(string name)
        {
            var go = new GameObject(name);
            _trash.Add(go);
            return go;
        }

        private void BuildWorld()
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "MatrixGround";
            // Huge: the drift test builds speed in a straight line first.
            ground.transform.localScale = new Vector3(200f, 1f, 200f);
            _trash.Add(ground);

            var pathRoot = NewGo("MatrixPath");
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
        }

        private void BuildRace(RaceMode mode, int carCount, System.Action<RaceConfig> tune)
        {
            BuildWorld();
            var data = ScriptableObject.CreateInstance<VehicleData>();
            _assets.Add(data);
            var gridRoot = NewGo("MatrixSlots");
            var slots = new List<Transform>();
            for (int i = 0; i < carCount; i++)
            {
                int row = i / 2;
                float lateral = i % 2 == 0 ? -3f : 3f;
                float back = -(6f + row * 8f);
                Vector3 c = _path.GetPointAtDistance(back);
                Vector3 tan = _path.GetTangentAtDistance(back);
                Vector3 side = Vector3.Cross(Vector3.up, tan).normalized;
                var slot = new GameObject($"Slot_{i}").transform;
                slot.SetParent(gridRoot.transform);
                slot.position = c + side * lateral + Vector3.up * 0.5f;
                slot.rotation = Quaternion.LookRotation(tan);
                slots.Add(slot);

                var carGo = PlaceholderCarFactory.BuildCar(data, i == 0);
                _trash.Add(carGo);
                _cars.Add(carGo.GetComponent<VehicleController>());
            }

            var raceGo = NewGo("MatrixRace");
            _race = raceGo.AddComponent<RaceManager>();
            _tracker = raceGo.AddComponent<RacePositionTracker>();
            raceGo.AddComponent<CountdownController>();
            _race.WireScene(_path, slots.ToArray());
            var config = ScriptableObject.CreateInstance<RaceConfig>();
            _assets.Add(config);
            config.Mode = mode;
            config.Laps = 1;
            if (tune != null) tune(config);
            _race.Setup(config, new List<VehicleController>(_cars));

            EventBus.Subscribe<RaceFinishedEvent>(OnFinished);
            EventBus.Subscribe<EliminationEvent>(OnElimination);
            EventBus.Subscribe<RewardEvent>(OnReward);
            _race.BeginRace();
        }

        private IEnumerator WaitForGo(float timeoutSec = 10f)
        {
            float waited = 0f;
            while (_race.State != RaceState.Racing && waited < timeoutSec)
            {
                waited += Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(RaceState.Racing, _race.State, "countdown must reach GO");
        }

        private IEnumerator WaitForFinish(float timeoutSec)
        {
            float waited = 0f;
            while (_race.State != RaceState.Finished && waited < timeoutSec)
            {
                waited += Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(RaceState.Finished, _race.State, "race must finish in time");
        }

        private void TeleportCar(int index, float distance)
        {
            Vector3 tan = _path.GetTangentAtDistance(distance);
            Vector3 side = Vector3.Cross(Vector3.up, tan).normalized;
            Vector3 pos = _path.GetPointAtDistance(distance) + side * (index * 2.5f);
            _cars[index].ResetTo(pos, Quaternion.LookRotation(tan));
        }

        // Drive the given cars one full lap, gate by gate. One step per
        // frame so the tracker sees genuine forward gate crossings.
        private IEnumerator DriveLap(params int[] indexes)
        {
            float total = _path.TotalLength;
            for (int s = 0; s <= StepsPerLap; s++)
            {
                float d = total * s / StepsPerLap;
                foreach (int i in indexes) TeleportCar(i, d);
                yield return null;
            }
        }

        private static bool OrderContains(int[] order, int index)
        {
            foreach (int o in order)
                if (o == index) return true;
            return false;
        }

        // ---- Shape 1: laps + positions (circuit family) ----

        [UnityTest]
        public IEnumerator CircuitFamily_Finishes_In_Order_And_Pays_Rewards()
        {
            RaceMode[] modes =
            {
                RaceMode.ClassicCircuit, RaceMode.Career,
                RaceMode.Championship, RaceMode.FinalBoss,
            };
            bool first = true;
            int firstCredits = -1;
            int firstXp = -1;
            foreach (RaceMode mode in modes)
            {
                BuildRace(mode, 3, null);
                if (first)
                {
                    // Rewards end-to-end: real progression manager + payout event.
                    var progGo = NewGo("MatrixProgression");
                    progGo.AddComponent<ProgressionManager>();
                }
                yield return WaitForGo();

                // Player finishes alone: race stays open on grace, no finish yet.
                yield return DriveLap(0);
                Assert.IsTrue(_tracker.GetRacer(0).Finished, $"{mode}: player lap counts");
                Assert.AreEqual(RaceState.Racing, _race.State, $"{mode}: waits for field");

                yield return DriveLap(1, 2);
                yield return WaitForFinish(5f);
                Assert.IsNotNull(_finished, $"{mode}: finish event fires");
                var f = _finished.Value;
                Assert.AreEqual(3, f.Order.Length, $"{mode}: full order");
                Assert.AreEqual(0, f.Order[0], $"{mode}: player wins");
                Assert.IsTrue(OrderContains(f.Order, 1) && OrderContains(f.Order, 2));
                Assert.Greater(f.Times[0], 0f, $"{mode}: winner time recorded");
                Assert.IsTrue(f.PlayerWon, $"{mode}: win flag");

                if (first)
                {
                    // Capture now: per-iteration teardown clears the event cache.
                    Assert.IsNotNull(_reward, "victory must pay rewards");
                    firstCredits = _reward.Value.Credits;
                    firstXp = _reward.Value.Xp;
                    first = false;
                }
                TeardownRace();
                yield return null; // let singletons fully destroy before rebuild
            }

            // First iteration paid through the real rewards pipeline.
            Assert.Greater(firstCredits, 0, "credits > 0");
            Assert.Greater(firstXp, 0, "xp > 0");
        }

        // ---- Shape 2: single leg + positions (sprint family) ----

        [UnityTest]
        public IEnumerator SprintFamily_Finishes_Single_Leg_In_Order()
        {
            RaceMode[] modes =
            {
                RaceMode.Sprint, RaceMode.RivalShowdown,
                RaceMode.DailyChallenge, RaceMode.SpecialEvent,
            };
            foreach (RaceMode mode in modes)
            {
                BuildRace(mode, 2, null);
                yield return WaitForGo();
                yield return DriveLap(0);
                yield return DriveLap(1);
                yield return WaitForFinish(5f);
                Assert.IsNotNull(_finished, $"{mode}: finish event fires");
                var f = _finished.Value;
                Assert.AreEqual(2, f.Order.Length, $"{mode}: full order");
                Assert.AreEqual(0, f.Order[0], $"{mode}: player wins");
                Assert.IsTrue(f.PlayerWon, $"{mode}: win flag");
                TeardownRace();
                yield return null;
            }
        }

        // ---- Shape 3: time trial (laps, no positions, instant close) ----

        [UnityTest]
        public IEnumerator TimeTrial_Finishes_On_Player_Line_With_Best_Lap()
        {
            BuildRace(RaceMode.TimeTrial, 1, cfg => { cfg.Laps = 2; });
            yield return WaitForGo();
            yield return DriveLap(0);
            Assert.AreEqual(RaceState.Racing, _race.State, "lap 1 of 2 still racing");
            yield return DriveLap(0);
            yield return WaitForFinish(5f);
            var rs = _tracker.GetRacer(0);
            Assert.Less(rs.BestLap, float.MaxValue, "clean laps record a best");
            Assert.Greater(rs.BestLap, 0f);
            Assert.IsNotNull(_finished);
            Assert.Greater(_finished.Value.Times[0], 0f);
            Assert.IsTrue(_finished.Value.PlayerWon, "target 0 = completion win");
        }

        // ---- Shape 4: elimination ----

        [UnityTest]
        public IEnumerator Elimination_Removes_Last_Place_Until_Player_Wins()
        {
            BuildRace(RaceMode.Elimination, 3, cfg =>
            {
                cfg.EliminationIntervalSec = 12f;
                cfg.Difficulty = 4;
            });
            yield return WaitForGo();
            Assert.LessOrEqual(_race.EliminationClock, 12.01f, "interval clamps at 12s");

            // Stagger the field so the parked car is deterministically last.
            TeleportCar(0, 300f);
            TeleportCar(1, 10f);
            yield return null;

            float waited = 0f;
            while (_eliminations.Count < 1 && waited < 18f)
            {
                waited += Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(1, _eliminations.Count, "first interval eliminates");
            Assert.AreEqual(2, _eliminations[0].RacerIndex, "parked car goes first");
            Assert.AreEqual(2, _eliminations[0].Remaining);
            Assert.IsTrue(_tracker.GetRacer(2).Eliminated);

            waited = 0f;
            while (_eliminations.Count < 2 && waited < 18f)
            {
                waited += Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(2, _eliminations.Count, "second interval eliminates");
            Assert.AreEqual(1, _eliminations[1].RacerIndex, "slower car goes second");
            Assert.AreEqual(1, _eliminations[1].Remaining);

            yield return DriveLap(0);
            yield return WaitForFinish(5f);
            Assert.IsNotNull(_finished);
            Assert.IsTrue(_finished.Value.PlayerWon, "last car standing wins");
        }

        // ---- Shape 5: checkpoint rush (clock bonus + expiry) ----

        [UnityTest]
        public IEnumerator CheckpointRush_Banks_Bonus_Time_Per_Gate()
        {
            BuildRace(RaceMode.CheckpointRush, 1, cfg => { cfg.StartCheckpointTimeSec = 30; });
            yield return WaitForGo();
            float before = _race.CheckpointClock;
            // Roll through half a lap of gates; each banks decaying bonus
            // time. (A full lap would legitimately finish the 1-lap race.)
            float total = _path.TotalLength;
            for (int s = 0; s <= 20; s++)
            {
                TeleportCar(0, total * s / 40f);
                yield return null;
            }
            Assert.Greater(_race.CheckpointClock, before + 10f, "gates bank bonus time");
            Assert.AreEqual(RaceState.Racing, _race.State, "funded clock keeps racing");
        }

        [UnityTest]
        public IEnumerator CheckpointRush_Expires_To_Finish_And_Lose()
        {
            BuildRace(RaceMode.CheckpointRush, 1, cfg =>
            {
                cfg.StartCheckpointTimeSec = 2;
                cfg.TargetScore = 5000;
            });
            yield return WaitForGo();
            yield return WaitForFinish(8f);
            Assert.IsNotNull(_finished);
            Assert.IsFalse(_finished.Value.PlayerWon, "expired clock with no score loses");
        }

        // ---- Shape 6: drift target via real slides ----

        [UnityTest]
        public IEnumerator DriftChallenge_Real_Slides_Reach_Target_And_Win()
        {
            BuildRace(RaceMode.DriftChallenge, 1, cfg => { cfg.TargetScore = 30; });
            yield return WaitForGo();
            var car = _cars[0];

            // Phase 1: straight-line speed past the drift threshold (70 km/h).
            car.Input = new VehicleController.InputState { Throttle = 1f };
            float waited = 0f;
            while (car.SpeedKmh < 80f && waited < 8f)
            {
                waited += Time.deltaTime;
                yield return null;
            }
            Assert.Greater(car.SpeedKmh, 70f, "test car must reach drift speed");

            // Phase 2: handbrake donuts, re-building speed when it bleeds off.
            bool sawDrift = false;
            waited = 0f;
            while (_race.State != RaceState.Finished && waited < 15f)
            {
                waited += Time.deltaTime;
                sawDrift |= car.IsDrifting;
                car.Input = car.SpeedKmh < 72f
                    ? new VehicleController.InputState { Throttle = 1f }
                    : new VehicleController.InputState { Throttle = 0.35f, Steer = 1f, Handbrake = true };
                yield return null;
            }
            Assert.IsTrue(sawDrift, "car must genuinely slide");
            Assert.AreEqual(RaceState.Finished, _race.State, "target score closes the race");
            Assert.GreaterOrEqual(_race.PlayerScore, 30, "score meets target");
            Assert.IsNotNull(_finished);
            Assert.IsTrue(_finished.Value.PlayerWon, "reaching target wins");
        }

        // ---- Shape 7: nitro target via real burns ----

        [UnityTest]
        public IEnumerator NitroChallenge_Real_Burns_Reach_Target_And_Win()
        {
            BuildRace(RaceMode.NitroChallenge, 1, cfg => { cfg.TargetScore = 100; });
            yield return WaitForGo();
            var car = _cars[0];
            Assert.IsTrue(car.Nitro.Activate(), "fresh car has meter to burn");

            float waited = 0f;
            while (_race.State != RaceState.Finished && waited < 10f)
            {
                waited += Time.deltaTime;
                if (!car.Nitro.IsBurning) car.Nitro.Activate();
                yield return null;
            }
            Assert.AreEqual(RaceState.Finished, _race.State, "burn score closes the race");
            Assert.GreaterOrEqual(_race.PlayerScore, 100, "score meets target");
            Assert.IsNotNull(_finished);
            Assert.IsTrue(_finished.Value.PlayerWon, "reaching target wins");
        }
    }
}
