using System.Collections.Generic;
using UnityEngine;
using Apex.Core;

namespace Apex.Racing
{
    /// <summary>
    /// Lap + checkpoint + position tracking with anti-cut validation and
    /// wrong-way detection. Progress = lap * trackLength + distance.
    /// </summary>
    public class RacePositionTracker : MonoBehaviour
    {
        public class RacerState
        {
            public int Index;
            public Transform Transform;
            public int Lap;
            public int NextCheckpoint;
            public float Distance;
            public float Progress;
            public float LastLapTime;
            public float BestLap = float.MaxValue;
            public bool Finished;
            public float FinishTime;
            public bool WrongWay;
            public int Position;
            public float DriftScore;
            public int CheckpointsHit;
        }

        [SerializeField] private TrackPath _path;
        [SerializeField] private int _checkpointCount = 12;
        [SerializeField] private float _wrongWayGraceSec = 2.5f;

        private readonly List<RacerState> _racers = new List<RacerState>(8);
        private readonly List<int> _order = new List<int>(8);
        private float _raceTime;
        private bool _running;
        private int _totalLaps = 3;
        private readonly Dictionary<int, float> _wrongWayTimers = new Dictionary<int, float>();

        public IReadOnlyList<RacerState> Racers => _racers;
        public IReadOnlyList<int> Order => _order;

        public void Configure(TrackPath path, int totalLaps)
        {
            _path = path;
            _totalLaps = Mathf.Max(1, totalLaps);
        }

        public void RegisterRacer(int index, Transform t)
        {
            _racers.Add(new RacerState { Index = index, Transform = t });
            _order.Add(index);
            _wrongWayTimers[index] = 0f;
        }

        public void StartTracking(float[] startDistances)
        {
            for (int i = 0; i < _racers.Count; i++)
            {
                _racers[i].Distance = startDistances != null && i < startDistances.Length ? startDistances[i] : 0f;
                _racers[i].Lap = 0;
                _racers[i].NextCheckpoint = 1;
            }
            _raceTime = 0f;
            _running = true;
        }

        public void StopTracking() => _running = false;

        public void Tick(float dt, float raceTime)
        {
            if (!_running || _path == null) return;
            _raceTime = raceTime;

            foreach (var r in _racers)
            {
                if (r.Finished || r.Transform == null) continue;
                var proj = _path.Project(r.Transform.position);
                float prev = r.Distance;
                r.Distance = proj.Distance;

                // Lap wrap detection (loop tracks).
                if (_path.IsLoop && prev - r.Distance > _path.TotalLength * 0.5f)
                    OnLapLine(r);
                else if (!_path.IsLoop && r.Distance >= _path.TotalLength - 1f)
                    OnFinishLine(r, allowFinish: true);

                // Checkpoint anti-cut: must pass sequential gates.
                float cpSpacing = _path.TotalLength / _checkpointCount;
                float nextCpDist = r.NextCheckpoint * cpSpacing;
                if (r.Distance >= nextCpDist || (r.Distance < prev && _path.IsLoop))
                {
                    r.NextCheckpoint++;
                    r.CheckpointsHit++;
                }

                r.Progress = r.Lap * _path.TotalLength + r.Distance;

                // Wrong-way: moving against tangent for longer than grace.
                var rb = r.Transform.GetComponent<Rigidbody>();
                if (rb != null)
                {
                    float along = Vector3.Dot(rb.velocity, proj.Tangent);
                    if (along < -3f && rb.velocity.magnitude > 5f)
                    {
                        _wrongWayTimers[r.Index] += dt;
                        if (_wrongWayTimers[r.Index] > _wrongWayGraceSec && !r.WrongWay)
                        {
                            r.WrongWay = true;
                            if (r.Index == 0) EventBus.Publish(new WrongWayEvent { Active = true });
                        }
                    }
                    else
                    {
                        _wrongWayTimers[r.Index] = 0f;
                        if (r.WrongWay)
                        {
                            r.WrongWay = false;
                            if (r.Index == 0) EventBus.Publish(new WrongWayEvent { Active = false });
                        }
                    }
                }
            }

            // Sort by progress desc; finished racers by finish time first.
            _order.Sort((a, b) =>
            {
                var ra = _racers[a]; var rb2 = _racers[b];
                if (ra.Finished != rb2.Finished) return ra.Finished ? -1 : 1;
                if (ra.Finished) return ra.FinishTime.CompareTo(rb2.FinishTime);
                return rb2.Progress.CompareTo(ra.Progress);
            });
            for (int i = 0; i < _order.Count; i++) _racers[_order[i]].Position = i + 1;
        }

        private void OnLapLine(RacerState r)
        {
            bool cutSuspect = r.NextCheckpoint < _checkpointCount; // skipped gates
            r.Lap++;
            r.NextCheckpoint = 1;
            float lapTime = _raceTime - r.LastLapTime;
            // First crossing after start: lap 1 begins (don't count a lap time).
            if (r.Lap == 1)
            {
                r.LastLapTime = _raceTime;
                return;
            }
            int completedLap = r.Lap - 1;
            if (!cutSuspect)
            {
                bool best = lapTime < r.BestLap;
                if (best) r.BestLap = lapTime;
                r.LastLapTime = _raceTime;
                EventBus.Publish(new LapEvent
                {
                    RacerIndex = r.Index, Lap = completedLap, LapTime = lapTime, IsBest = best
                });
            }
            else
            {
                r.LastLapTime = _raceTime; // lap counts for position, not for best
            }
            if (completedLap >= _totalLaps) OnFinishLine(r, allowFinish: !cutSuspect);
        }

        private void OnFinishLine(RacerState r, bool allowFinish)
        {
            if (!allowFinish) return; // cut track: must run a clean lap/leg
            r.Finished = true;
            r.FinishTime = _raceTime;
        }

        public RacerState GetRacer(int index) => _racers.Count > index ? _racers[index] : null;
        public int PlayerPosition() => _racers.Count > 0 ? _racers[0].Position : 1;
    }
}
