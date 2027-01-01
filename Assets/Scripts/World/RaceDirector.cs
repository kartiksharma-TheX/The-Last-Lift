using PhoenixDynasty.CameraRig;
using PhoenixDynasty.Core;
using PhoenixDynasty.Rendering;
using PhoenixDynasty.UI;
using PhoenixDynasty.Vehicle;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PhoenixDynasty.World
{
    /// <summary>
    /// Owns the race: countdown, laps from spline crossings, live position against
    /// the bots, lap timing and restart.
    /// </summary>
    public class RaceDirector : MonoBehaviour
    {
        public int Lap { get; private set; }
        public int TotalLaps = GameSettings.Laps;
        public float RaceTime { get; private set; }
        public float BestLap { get; private set; }
        public int Position { get; private set; }
        public int Countdown { get; private set; }
        public bool Finished { get; private set; }
        public bool Started { get; private set; }

        /// <summary>True while the title screen is open: the countdown does not run.</summary>
        public bool Holding;

        RaceSpline _spline;
        ArcadeCar _car;
        ChaseCamera _camera;
        PostFX _post;
        Hud _hud;
        AiDriver[] _bots;

        float _countdownTimer = 3.9f;
        float _lapStartTime;
        int _lastIndex;

        public void Setup(RaceSpline spline, ArcadeCar car, ChaseCamera camera, PostFX post, Hud hud, AiDriver[] bots)
        {
            _spline = spline;
            _car = car;
            _camera = camera;
            _post = post;
            _hud = hud;
            _bots = bots;
            BestLap = -1f;

            if (_car != null) _car.Locked = true;
            if (_bots != null)
                foreach (var b in _bots) if (b != null) b.Locked = true;

            if (_spline != null && _car != null)
                _lastIndex = _spline.NearestIndex(_car.transform.position);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (Holding) return;

            if (!Started)
            {
                _countdownTimer -= dt;
                Countdown = Mathf.Max(0, Mathf.CeilToInt(_countdownTimer - 0.6f));

                if (_countdownTimer <= 0.9f)
                {
                    Started = true;
                    Countdown = 0;
                    _lapStartTime = 0f;
                    if (_car != null) _car.Locked = false;
                    if (_bots != null)
                        foreach (var b in _bots) if (b != null) b.Locked = false;
                }
            }
            else if (!Finished)
            {
                RaceTime += dt;
            }

            // --- player progress from the spline
            float playerDistance = 0f;
            if (_spline != null && _car != null)
            {
                int index = _spline.NearestIndex(_car.transform.position);
                playerDistance = Lap * _spline.Length + _spline.Distances[index];

                if (Started && !Finished)
                {
                    int n = _spline.Samples.Length;
                    bool wrappedForward = _lastIndex > n * 3 / 4 && index < n / 4;
                    if (wrappedForward)
                    {
                        float lapTime = RaceTime - _lapStartTime;
                        if (lapTime > 8f)
                        {
                            if (BestLap < 0f || lapTime < BestLap) BestLap = lapTime;
                            _lapStartTime = RaceTime;
                            Lap++;
                            if (Lap >= TotalLaps)
                            {
                                Lap = TotalLaps - 1;
                                Finished = true;
                            }
                        }
                    }
                    _lastIndex = index;
                }
            }

            // --- bots
            if (_bots != null)
            {
                Position = 1;
                for (int i = 0; i < _bots.Length; i++)
                {
                    var bot = _bots[i];
                    if (bot == null) continue;
                    bot.Tick(dt, playerDistance);
                    if (bot.Distance > playerDistance) Position++;
                }
            }

            // --- camera + post
            if (_car != null && _camera != null)
            {
                _camera.Tick(dt, _car.Speed01);
                if (_post != null) _post.SetSpeed(_car.SpeedKph / 3.6f);

                if (_car.LastImpact > 0f)
                {
                    _camera.Shake(_car.LastImpact * 0.045f);
                    _car.ClearImpact();
                }
            }

            if (_hud != null && _car != null)
            {
                float lapTime = Started && !Finished ? RaceTime - _lapStartTime : 0f;
                _hud.SetState(_car.SpeedKph, _car.Nitro, Lap + 1, TotalLaps, Position,
                              RaceTime, lapTime, BestLap, Countdown, Finished, _car.NitroActive, _car.Drifting);
            }

            if (Finished)
            {
                bool tap = Input.GetKeyDown(KeyCode.R) || Input.GetMouseButtonDown(0);
                if (!tap && Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began) tap = true;
                if (tap) Restart();
            }
        }

        public void Restart()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
