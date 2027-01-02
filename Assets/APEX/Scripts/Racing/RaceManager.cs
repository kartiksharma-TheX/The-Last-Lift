using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Apex.Core;
using Apex.Vehicle;

namespace Apex.Racing
{
    public enum RaceState { Idle, Countdown, Racing, Finished }

    /// <summary>
    /// Directs a race: grid setup, countdown, timers, per-mode rules
    /// (elimination, checkpoint clock, drift/nitro scoring), positions,
    /// finish order, rewards. Player is always racer index 0.
    /// </summary>
    public class RaceManager : Singleton<RaceManager>
    {
        [Header("Scene Refs")]
        [SerializeField] private TrackPath _path;
        [SerializeField] private RacePositionTracker _tracker;
        [SerializeField] private CountdownController _countdown;
        [SerializeField] private Transform[] _gridSlots = new Transform[8];

        [Header("Event")]
        [SerializeField] private RaceConfig _config;

        public RaceConfig Config => _config;
        public RaceState State { get; private set; } = RaceState.Idle;
        public float RaceTime { get; private set; }
        public IReadOnlyList<VehicleController> Racers => _racers;
        public int PlayerScore { get; private set; }
        public float CheckpointClock { get; private set; }
        public float EliminationClock { get; private set; }

        private readonly List<VehicleController> _racers = new List<VehicleController>(8);
        private readonly List<bool> _eliminated = new List<bool>(8);
        private readonly List<float> _finishTimes = new List<float>(8);
        private int _gatesPassed;
        private float _driftCombo;
        private float _driftComboTimer;
        private Coroutine _finishRoutine;

        protected override void OnSingletonAwake()
        {
            if (_tracker == null) _tracker = GetComponent<RacePositionTracker>();
            if (_countdown == null) _countdown = GetComponent<CountdownController>();
        }

        /// <summary>Scene wiring (called by builders/bootstrap, no manual refs).</summary>
        public void WireScene(TrackPath path, Transform[] gridSlots)
        {
            _path = path;
            _gridSlots = gridSlots;
            if (_tracker == null) _tracker = GetComponent<RacePositionTracker>();
            if (_countdown == null) _countdown = GetComponent<CountdownController>();
        }

        /// <summary>Called by the scene bootstrap with the chosen event + cars.</summary>
        public void Setup(RaceConfig config, List<VehicleController> grid)
        {
            _config = config;
            _racers.Clear();
            _racers.AddRange(grid);
            _eliminated.Clear();
            _finishTimes.Clear();
            for (int i = 0; i < _racers.Count; i++)
            {
                _eliminated.Add(false);
                _finishTimes.Add(-1f);
            }

            int laps = RaceRules.ModeUsesLaps(config.Mode) ? config.Laps : 1;
            _tracker.Configure(_path, laps);
            for (int i = 0; i < _racers.Count; i++)
            {
                _racers[i].RacerIndex = i;
                _racers[i].SetLocked(true);
                _tracker.RegisterRacer(i, _racers[i].transform);
                if (i < _gridSlots.Length && _gridSlots[i] != null)
                    _racers[i].ResetTo(_gridSlots[i].position, _gridSlots[i].rotation);
            }
        }

        public void BeginRace()
        {
            if (State != RaceState.Idle || _config == null || _racers.Count == 0) return;
            State = RaceState.Countdown;
            RaceTime = 0f;
            PlayerScore = 0;
            _gatesPassed = 0;
            CheckpointClock = _config.StartCheckpointTimeSec;
            EliminationClock = RaceRules.EliminationInterval(_config);
            EventBus.Publish(new RaceStateEvent { State = State });

            _tracker.StartTracking(null);
            // Intro cinematic sweeps the grid during countdown (#21).
            Apex.Camera.RaceCamera.Instance?.PlayIntroCine(
                _countdown != null ? _countdown.TotalDuration : 3.2f);
            _countdown.Begin(OnGo);
        }

        private void OnGo()
        {
            State = RaceState.Racing;
            foreach (var r in _racers) r.SetLocked(false);
            EventBus.Publish(new RaceStateEvent { State = State });
        }

        private void Update()
        {
            if (State != RaceState.Racing) return;
            float dt = Time.deltaTime;
            RaceTime += dt;

            _tracker.Tick(dt, RaceTime);
            EventBus.Publish(new PositionEvent { Order = ToOrderArray() });

            // Mode-specific rules.
            switch (_config.Mode)
            {
                case RaceMode.Elimination:
                    TickElimination(dt);
                    break;
                case RaceMode.CheckpointRush:
                    TickCheckpointRush(dt);
                    break;
                case RaceMode.DriftChallenge:
                    TickDrift(dt);
                    break;
                case RaceMode.NitroChallenge:
                    TickNitroChallenge(dt);
                    break;
            }

            if (_config.TimeLimitSec > 0f && RaceTime >= _config.TimeLimitSec)
            {
                FinishRace();
                return;
            }

            CheckFinishConditions();
        }

        private void TickElimination(float dt)
        {
            EliminationClock -= dt;
            if (EliminationClock > 0f) return;
            EliminationClock = RaceRules.EliminationInterval(_config);
            // Eliminate last unfinished, uneliminated racer.
            int idx = _tracker.FindLastActive();
            if (idx < 0 || idx >= _racers.Count) return;
            _eliminated[idx] = true;
            _tracker.SetEliminated(idx);
            _racers[idx].SetLocked(true);
            EventBus.Publish(new EliminationEvent
            {
                RacerIndex = idx,
                Remaining = RemainingCount()
            });
            if (idx == 0) FinishRace(); // player eliminated -> race over
        }

        private void TickCheckpointRush(float dt)
        {
            var pr = _tracker.GetRacer(0);
            if (pr == null) return;
            CheckpointClock -= dt;
            if (pr.CheckpointsHit > _gatesPassed)
            {
                _gatesPassed = pr.CheckpointsHit;
                CheckpointClock += RaceRules.CheckpointClock(_config, _gatesPassed);
            }
            if (CheckpointClock <= 0f) FinishRace();
        }

        private void TickDrift(float dt)
        {
            var car = _racers.Count > 0 ? _racers[0] : null;
            if (car == null) return;
            if (car.IsDrifting)
            {
                _driftComboTimer = 2f;
                PlayerScore += RaceRules.DriftScore(car.DriftScoreRate, dt, _driftCombo);
                _driftCombo += dt;
            }
            else
            {
                _driftComboTimer -= dt;
                if (_driftComboTimer <= 0f) _driftCombo = 0f;
            }
            if (_config.TargetScore > 0 && PlayerScore >= _config.TargetScore) FinishRace();
        }

        private void TickNitroChallenge(float dt)
        {
            var car = _racers.Count > 0 ? _racers[0] : null;
            if (car == null || car.Nitro == null) return;
            if (car.Nitro.IsBurning)
                PlayerScore += Mathf.RoundToInt(120f * dt);
            if (car.IsAirborne)
                PlayerScore += Mathf.RoundToInt(90f * dt);
            if (car.IsDrifting)
                PlayerScore += Mathf.RoundToInt(60f * dt);
            if (_config.TargetScore > 0 && PlayerScore >= _config.TargetScore) FinishRace();
        }

        private void CheckFinishConditions()
        {
            var player = _tracker.GetRacer(0);
            if (player == null) return;

            if (!RaceRules.ModeHasPositions(_config.Mode))
            {
                // Score/time modes end on target, timer, or player finish line.
                if (player.Finished) FinishRace();
                return;
            }

            if (player.Finished && _finishRoutine == null)
            {
                _finishTimes[0] = player.FinishTime;
                // Let AI finish shortly after (15s grace), then close.
                _finishRoutine = StartCoroutine(FinishGrace(15f));
            }
            // All finished?
            bool allDone = true;
            foreach (var r in _tracker.Racers)
                if (!r.Finished && !_eliminated[r.Index]) { allDone = false; break; }
            if (allDone) FinishRace();
        }

        private IEnumerator FinishGrace(float grace)
        {
            yield return new WaitForSeconds(grace);
            FinishRace();
        }

        private int RemainingCount()
        {
            int n = 0;
            foreach (bool e in _eliminated) if (!e) n++;
            return n;
        }

        private int[] ToOrderArray()
        {
            var o = _tracker.Order;
            int[] arr = new int[o.Count];
            for (int i = 0; i < o.Count; i++) arr[i] = o[i];
            return arr;
        }

        public void AbandonRace()
        {
            if (State == RaceState.Finished) return;
            FinishRace(abandoned: true);
        }

        private void FinishRace(bool abandoned = false)
        {
            if (State == RaceState.Finished) return;
            State = RaceState.Finished;
            _tracker.StopTracking();
            foreach (var r in _racers) r.SetLocked(true);
            EventBus.Publish(new RaceStateEvent { State = State });

            var order = ToOrderArray();
            float[] times = new float[_racers.Count];
            for (int i = 0; i < _racers.Count; i++)
            {
                var rs = _tracker.GetRacer(i);
                times[i] = rs != null && rs.Finished ? rs.FinishTime : -1f;
            }
            int playerPos = _tracker.PlayerPosition();
            bool won = !abandoned && playerPos == 1 && RaceRules.ModeHasPositions(_config.Mode);

            // Score-mode win = beat target.
            if (!RaceRules.ModeHasPositions(_config.Mode) && !abandoned)
                won = _config.TargetScore <= 0 || PlayerScore >= _config.TargetScore;

            EventBus.Publish(new RaceFinishedEvent
            {
                Order = order,
                Times = times,
                PlayerWon = won
            });

            // Win celebration: camera orbit + confetti (#21).
            if (won && _racers.Count > 0 && _racers[0] != null)
            {
                Apex.Camera.RaceCamera.Instance?.PlayWinCine();
                _racers[0].GetComponent<Apex.Vehicle.VehicleEffects>()?.PlayFinish(true);
            }

            // Rewards via progression (deterministic, audited tables).
            var prog = Apex.Progression.ProgressionManager.Instance;
            prog?.SubmitRaceResult(_config, playerPos, won, PlayerScore, RaceTime, abandoned);
        }
    }
}
