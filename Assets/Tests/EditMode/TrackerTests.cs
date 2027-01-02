using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Apex.Core;
using Apex.Racing;

namespace Apex.Tests.EditMode
{
    /// <summary>
    /// RacePositionTracker core: lap counting, sequential checkpoints,
    /// anti-cut validation, positions, elimination ordering, wrong-way,
    /// sprint finish. Manual Tick() calls — no physics, no realtime.
    /// NOTE: EditMode AddComponent does not fire Awake, so no LogAssert is
    /// needed for the transient TrackPath validation error here.
    /// </summary>
    public class TrackerTests
    {
        private GameObject _pathRoot;
        private TrackPath _path;
        private GameObject _trackerGo;
        private RacePositionTracker _tracker;
        private readonly List<GameObject> _racers = new List<GameObject>();
        private float _raceTime;

        [SetUp]
        public void Setup()
        {
            _pathRoot = new GameObject("TestPath");
            _path = _pathRoot.AddComponent<TrackPath>();
            var wps = new List<Transform>();
            Vector3[] oval =
            {
                new Vector3(0, 0, -100), new Vector3(100, 0, -60),
                new Vector3(100, 0, 60), new Vector3(0, 0, 100),
                new Vector3(-100, 0, 60), new Vector3(-100, 0, -60),
            };
            foreach (var p in oval)
            {
                var wp = new GameObject("WP").transform;
                wp.SetParent(_pathRoot.transform);
                wp.position = p;
                wps.Add(wp);
            }
            _path.EditorSetWaypoints(wps);

            _trackerGo = new GameObject("Tracker");
            _tracker = _trackerGo.AddComponent<RacePositionTracker>();
            _tracker.Configure(_path, 3);
            _raceTime = 0f;
        }

        [TearDown]
        public void Cleanup()
        {
            foreach (var go in _racers)
                if (go != null) Object.DestroyImmediate(go);
            _racers.Clear();
            if (_trackerGo != null) Object.DestroyImmediate(_trackerGo);
            if (_pathRoot != null) Object.DestroyImmediate(_pathRoot);
        }

        private GameObject AddRacerAt(float distance)
        {
            var go = new GameObject($"Racer_{_racers.Count}");
            go.transform.position = _path.GetPointAtDistance(distance);
            _racers.Add(go);
            _tracker.RegisterRacer(_racers.Count - 1, go.transform);
            return go;
        }

        private void MoveRacer(int index, float distance)
        {
            _racers[index].transform.position = _path.GetPointAtDistance(distance);
        }

        private void Tick(float dt = 0.016f)
        {
            _raceTime += dt;
            _tracker.Tick(dt, _raceTime);
        }

        [Test]
        public void StartTracking_Seeds_Distance_And_Next_Gate_From_Grid()
        {
            float L = _path.TotalLength;
            AddRacerAt(L - 10f);
            _tracker.StartTracking(null);
            var r = _tracker.GetRacer(0);
            Assert.AreEqual(L - 10f, r.Distance, 0.5f, "grid slot projects behind the line");
            Assert.AreEqual(12, r.NextCheckpoint, "parked past gate 11, next is 12");
            Assert.AreEqual(0, r.CheckpointsHit);
        }

        [Test]
        public void StandingStill_Accumulates_No_Phantom_Checkpoints()
        {
            // REGRESSION: the old >= check granted a gate per tick while
            // parked past it (free CheckpointRush time, dead anti-cut).
            AddRacerAt(_path.TotalLength - 10f);
            _tracker.StartTracking(null);
            for (int i = 0; i < 30; i++) Tick();
            var r = _tracker.GetRacer(0);
            Assert.AreEqual(0, r.CheckpointsHit);
            Assert.AreEqual(12, r.NextCheckpoint);
            Assert.AreEqual(0, r.Lap);
        }

        [Test]
        public void Gates_Advance_Sequentially_When_Driven_Forward()
        {
            AddRacerAt(5f);
            _tracker.StartTracking(null);
            float spacing = _path.TotalLength / 12f;
            for (float d = 10f; d <= 200f; d += 5f)
            {
                MoveRacer(0, d);
                Tick();
            }
            int expect = Mathf.FloorToInt(200f / spacing) - Mathf.FloorToInt(5f / spacing);
            Assert.AreEqual(expect, _tracker.GetRacer(0).CheckpointsHit);
            Assert.Greater(expect, 0, "test must actually cross gates");
        }

        [Test]
        public void Reversing_Through_Gate_Does_Not_Count()
        {
            float spacing = _path.TotalLength / 12f;
            AddRacerAt(spacing + 5f); // past gate 1, seeded Next = 2
            _tracker.StartTracking(null);
            Assert.AreEqual(2, _tracker.GetRacer(0).NextCheckpoint);
            for (int i = 0; i < 5; i++) Tick();
            MoveRacer(0, spacing - 5f); // reverse back through gate 1
            Tick();
            MoveRacer(0, spacing + 5f); // re-pass it forward
            Tick();
            Assert.AreEqual(0, _tracker.GetRacer(0).CheckpointsHit);
            MoveRacer(0, spacing * 2f + 5f); // genuinely reach gate 2
            Tick();
            Assert.AreEqual(1, _tracker.GetRacer(0).CheckpointsHit);
        }

        [Test]
        public void CleanLap_Counts_And_Emits_LapEvent()
        {
            var laps = new List<LapEvent>();
            void Handler(LapEvent e) => laps.Add(e);
            EventBus.Subscribe<LapEvent>(Handler);
            try
            {
                float L = _path.TotalLength;
                AddRacerAt(L - 20f);
                _tracker.StartTracking(null);
                for (float d = L - 10f; d <= L * 2f + 20f; d += 10f)
                {
                    MoveRacer(0, d > L ? d - L : d);
                    Tick();
                }
                var r = _tracker.GetRacer(0);
                Assert.AreEqual(2, r.Lap, "line, full lap, line");
                Assert.AreEqual(1, laps.Count);
                Assert.AreEqual(1, laps[0].Lap, "first completed lap");
                Assert.IsTrue(laps[0].IsBest, "first lap sets best");
                Assert.Less(r.BestLap, float.MaxValue);
                Assert.IsFalse(r.Finished, "3-lap race still running");
                Assert.AreEqual(13, r.CheckpointsHit, "11 gates + 2 line crossings");
            }
            finally
            {
                EventBus.Unsubscribe<LapEvent>(Handler);
            }
        }

        [Test]
        public void CutLap_Blocks_Finish_Until_Clean_Lap()
        {
            _tracker.Configure(_path, 1); // single lap decider
            float L = _path.TotalLength;
            AddRacerAt(L - 20f);
            _tracker.StartTracking(null);

            MoveRacer(0, 20f); // cross the line, lap 1 begins (clean: seeded Next=12)
            Tick();
            Assert.AreEqual(1, _tracker.GetRacer(0).Lap);

            MoveRacer(0, L - 5f); // teleport: skip gates 2..11
            Tick();
            MoveRacer(0, 5f); // cross the line on a cut lap
            Tick();
            var r = _tracker.GetRacer(0);
            Assert.IsFalse(r.Finished, "cut lap must not finish");
            Assert.Less(r.FinishTime, 0f);

            // Run the mandatory clean lap: all gates + line.
            for (float d = 15f; d <= L + 15f; d += 10f)
            {
                MoveRacer(0, d > L ? d - L : d);
                Tick();
            }
            Assert.IsTrue(_tracker.GetRacer(0).Finished, "clean lap finishes");
        }

        [Test]
        public void Positions_Sort_By_Progress_Finished_First()
        {
            AddRacerAt(100f);
            AddRacerAt(200f);
            AddRacerAt(300f);
            _tracker.StartTracking(null);
            Tick();
            Assert.AreEqual(new[] { 2, 1, 0 }, _tracker.Order, "leader first");
            Assert.AreEqual(3, _tracker.PlayerPosition());

            // Finished racers jump ahead, ordered by finish time.
            _tracker.GetRacer(0).Finished = true;
            _tracker.GetRacer(0).FinishTime = 50f;
            _tracker.GetRacer(2).Finished = true;
            _tracker.GetRacer(2).FinishTime = 60f;
            Tick();
            Assert.AreEqual(new[] { 0, 2, 1 }, _tracker.Order);
        }

        [Test]
        public void Elimination_Drops_Racer_To_Back_And_Finds_Last_Active()
        {
            AddRacerAt(100f);
            AddRacerAt(200f);
            AddRacerAt(300f);
            AddRacerAt(400f);
            _tracker.StartTracking(null);
            Tick();

            Assert.AreEqual(0, _tracker.FindLastActive(), "lowest progress, index 0");
            _tracker.SetEliminated(3); // zap the leader
            Tick();
            Assert.AreEqual(3, _tracker.Order[3], "eliminated sinks to last");
            Assert.AreEqual(0, _tracker.FindLastActive(), "still lowest active");
            Assert.AreEqual(3, _tracker.PlayerPosition(), "player P3 of 3 active");

            _tracker.SetEliminated(0);
            _tracker.SetEliminated(1);
            _tracker.SetEliminated(2);
            Assert.AreEqual(-1, _tracker.FindLastActive(), "field decided");
        }

        [Test]
        public void WrongWay_Detected_After_Grace_Then_Clears()
        {
            bool? lastActive = null;
            void Handler(WrongWayEvent e) => lastActive = e.Active;
            EventBus.Subscribe<WrongWayEvent>(Handler);
            try
            {
                var go = AddRacerAt(100f);
                var rb = go.AddComponent<Rigidbody>();
                _tracker.StartTracking(null);

                Vector3 tangent = _path.GetTangentAtDistance(100f);
                rb.velocity = -tangent * 10f; // reversing down the track
                for (int i = 0; i < 30; i++) Tick(0.1f); // 3s > 2.5s grace
                Assert.IsTrue(_tracker.GetRacer(0).WrongWay);
                Assert.AreEqual(true, lastActive, "HUD banner event");

                rb.velocity = tangent * 10f;
                for (int i = 0; i < 5; i++) Tick(0.1f);
                Assert.IsFalse(_tracker.GetRacer(0).WrongWay);
                Assert.AreEqual(false, lastActive);
            }
            finally
            {
                EventBus.Unsubscribe<WrongWayEvent>(Handler);
            }
        }

        [Test]
        public void Sprint_Finishes_At_End_Of_Leg()
        {
            // Flip the loop flag via reflection (no public setter by design).
            typeof(TrackPath)
                .GetField("_isLoop", System.Reflection.BindingFlags.NonPublic
                    | System.Reflection.BindingFlags.Instance)
                .SetValue(_path, false);
            _path.Rebuild();
            _tracker.Configure(_path, 1);

            float L = _path.TotalLength;
            AddRacerAt(L - 50f);
            _tracker.StartTracking(null);
            for (float d = L - 40f; d <= L + 5f; d += 10f)
            {
                MoveRacer(0, Mathf.Min(d, L));
                Tick();
            }
            var r = _tracker.GetRacer(0);
            Assert.IsTrue(r.Finished, "crossing L-1 finishes a sprint leg");
            Assert.GreaterOrEqual(r.FinishTime, 0f);
        }
    }
}
