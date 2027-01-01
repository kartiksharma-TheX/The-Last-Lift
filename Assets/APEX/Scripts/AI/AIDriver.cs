using UnityEngine;
using Apex.Racing;
using Apex.Vehicle;

namespace Apex.AI
{
    /// <summary>
    /// Fair-play AI driver. Steers the same VehicleController physics as the
    /// player via the same input struct: pure-pursuit on TrackPath with a
    /// personality lateral offset, curvature-based corner speed, overtake
    /// planner, avoidance raycasts, seeded mistakes, strategy nitro use.
    /// No teleports, no off-physics speedups; rubber-band is a small clamped
    /// power multiplier, disabled in time trial / boss modes.
    /// </summary>
    [RequireComponent(typeof(VehicleController))]
    public class AIDriver : MonoBehaviour
    {
        [SerializeField] private AIRivalData _rival;
        [SerializeField] private TrackPath _path;
        [SerializeField] private LayerMask _avoidMask = ~0;

        [Header("Tuning")]
        [SerializeField] private float _lookaheadBase = 14f;
        [SerializeField] private float _lookaheadSpeedGain = 0.55f;
        [SerializeField] private float _avoidDistance = 22f;

        private VehicleController _car;
        private VehicleController _playerCar;
        private float _skill = 0.78f;
        private float _lateralTarget;
        private float _mistakeTimer;
        private float _mistakeSteer;
        private float _mistakeThrottleCut;
        private System.Random _rng;
        private float _nitroCooldown;
        private float _overtakeSide; // -1 / +1 / 0
        private float _overtakeTimer;
        private float _rubberbandAllowance = 0.03f;
        private float _reactionLeft;
        private bool _racing;

        public AIRivalData Rival => _rival;

        private void Awake()
        {
            _car = GetComponent<VehicleController>();
            _rng = new System.Random(GetInstanceID() * 7919 + 13);
        }

        public void Configure(AIRivalData rival, TrackPath path, VehicleController player,
            float skill, float rubberbandAllowance)
        {
            _rival = rival;
            _path = path;
            _playerCar = player;
            _skill = Mathf.Clamp01(skill);
            _rubberbandAllowance = Mathf.Clamp(rubberbandAllowance, 0f, 0.05f);
            if (_rival != null)
            {
                _reactionLeft = _rival.LaunchReaction * (1.3f - _skill);
                _lateralTarget = _rival.LinePreference;
            }
            ScheduleMistake();
        }

        public void SetRacing(bool racing)
        {
            _racing = racing;
            if (!racing)
            {
                _car.Input = new VehicleController.InputState();
                _car.Nitro.Release();
            }
        }

        private void FixedUpdate()
        {
            if (!_racing || _car == null || _path == null || _car.ControlsLocked)
                return;

            if (_reactionLeft > 0f)
            {
                _reactionLeft -= Time.fixedDeltaTime;
                _car.Input = new VehicleController.InputState { Throttle = 0.2f };
                return;
            }

            var proj = _path.Project(transform.position);
            float speed = _car.SpeedMs;

            UpdateOvertakePlan(proj, speed);
            UpdateMistakes();

            // --- Steering: pure pursuit with lateral offset ---
            float lookahead = _lookaheadBase + speed * _lookaheadSpeedGain;
            float targetDist = proj.Distance + lookahead;
            Vector3 targetPt = _path.GetPointAtDistance(targetDist);
            Vector3 tangent = _path.GetTangentAtDistance(targetDist);
            Vector3 side = Vector3.Cross(Vector3.up, tangent).normalized;

            float laneOffset = Mathf.Clamp(_lateralTarget + _overtakeSide * 0.55f, -1f, 1f)
                               * _path.TrackHalfWidth * 0.7f;
            // Defensive: move toward the attacker's line when ahead.
            if (_rival != null && _rival.DefensiveBias > 0.4f && _overtakeSide == 0f)
                laneOffset *= 0.4f;
            targetPt += side * laneOffset;

            Vector3 toTarget = targetPt - transform.position;
            toTarget.y = 0f;
            float angle = Vector3.SignedAngle(transform.forward, toTarget.normalized, Vector3.up);
            float steer = Mathf.Clamp(angle / 24f, -1f, 1f);
            steer += _mistakeSteer;
            steer = Mathf.Clamp(steer, -1f, 1f);

            // --- Speed control: corner speed from curvature ---
            float curveAhead = _path.MaxCurvatureAhead(proj.Distance + speed * 0.6f, 40f + speed * 0.8f);
            float cornerFactor = _rival != null ? _rival.CornerSpeedFactor : 0.9f;
            float targetSpeed = CornerTargetSpeed(curveAhead, cornerFactor);
            targetSpeed *= 0.9f + _skill * 0.12f;

            float throttle = 1f, brake = 0f;
            bool handbrake = false;

            float brakeDist = Mathf.Max(10f, speed * speed * 0.028f)
                              * (_rival != null ? _rival.BrakingEarliness : 1f);
            float distToCorner = DistanceToCorner(proj.Distance, speed);
            if (speed > targetSpeed || distToCorner < brakeDist)
            {
                float over = Mathf.Clamp01((speed - targetSpeed) / 12f);
                throttle = 1f - over;
                if (speed > targetSpeed * 1.04f) brake = Mathf.Clamp01(over * 1.6f);
            }
            throttle *= 1f - _mistakeThrottleCut;

            // Drift specialists flick the handbrake into hairpins.
            if (_rival != null && _rival.DriftAffinity > 0.55f && curveAhead > 55f
                && speed > _car.Data.DriftInitiateSpeedKmh / 3.6f && Mathf.Abs(steer) > 0.5f)
                handbrake = true;

            // Avoidance: raycast fan, steer away from blockers.
            if (AvoidanceSteer(ref steer, ref throttle, ref brake))
            {
                // avoidance applied
            }

            _car.Input = new VehicleController.InputState
            {
                Steer = steer,
                Throttle = Mathf.Clamp01(throttle),
                Brake = Mathf.Clamp01(brake),
                Handbrake = handbrake
            };

            UpdateNitro(proj, curveAhead, speed);
            UpdateRubberband(proj);
        }

        private float CornerTargetSpeed(float curveAngle, float factor)
        {
            // curveAngle: max direction change over lookahead. Map to m/s.
            float top = _car.Data.TopSpeedMs;
            if (curveAngle < 8f) return top;
            if (curveAngle < 20f) return top * 0.82f * factor;
            if (curveAngle < 35f) return top * 0.62f * factor;
            if (curveAngle < 55f) return top * 0.45f * factor;
            return top * 0.32f * factor;
        }

        private float DistanceToCorner(float fromDist, float speed)
        {
            // March ahead until curvature exceeds threshold.
            for (float d = 10f; d < 30f + speed * 2f; d += 10f)
            {
                if (_path.MaxCurvatureAhead(fromDist + d, 15f) > 25f) return d;
            }
            return float.MaxValue;
        }

        private void UpdateOvertakePlan(TrackPath.Projection proj, float speed)
        {
            _overtakeTimer -= Time.fixedDeltaTime;
            if (_overtakeTimer > 0f) return;
            _overtakeTimer = 0.4f;

            _overtakeSide = 0f;
            if (_rival == null) return;
            // Find nearest racer ahead within a window.
            var mgr = RaceManager.Instance;
            if (mgr == null) return;
            float bestGap = float.MaxValue;
            float blockLateral = 0f;
            foreach (var other in mgr.Racers)
            {
                if (other == null || other == _car) continue;
                Vector3 rel = other.transform.position - transform.position;
                float ahead = Vector3.Dot(rel, transform.forward);
                if (ahead < 2f || ahead > 45f) continue;
                float side = Vector3.Dot(rel, transform.right);
                if (Mathf.Abs(side) > 4.5f) continue;
                float gap = ahead + Mathf.Abs(side);
                if (gap < bestGap) { bestGap = gap; blockLateral = side; }
            }
            if (bestGap < float.MaxValue)
            {
                float patience = 1f - _rival.OvertakeBias * _rival.Aggression;
                if (_rng.NextDouble() > patience * 0.7)
                    _overtakeSide = blockLateral >= 0f ? -1f : 1f; // pass opposite side
                // Aggressive rivals also crowd the line slightly.
                if (_rival.Personality == AIPersonality.AggressiveOvertaker)
                    _lateralTarget = Mathf.Clamp(blockLateral * 0.2f, -1f, 1f);
                else
                    _lateralTarget = _rival.LinePreference;
            }
            else
            {
                _lateralTarget = _rival.LinePreference;
            }
        }

        private bool AvoidanceSteer(ref float steer, ref float throttle, ref float brake)
        {
            Vector3 origin = transform.position + Vector3.up * 0.8f;
            float[] angles = { 0f, -18f, 18f, -34f, 34f };
            bool blocked = false;
            float clearest = 0f;
            float bestDist = 0f;
            foreach (float a in angles)
            {
                Vector3 dir = Quaternion.Euler(0, a, 0) * transform.forward;
                if (UnityEngine.Physics.Raycast(origin, dir, out var hit, _avoidDistance, _avoidMask))
                {
                    if (hit.transform == transform) continue;
                    if (a == 0f) blocked = true;
                }
                else
                {
                    if (_avoidDistance > bestDist) { bestDist = _avoidDistance; clearest = a; }
                }
            }
            if (blocked)
            {
                steer = Mathf.Clamp(steer + clearest / 30f, -1f, 1f);
                throttle = Mathf.Min(throttle, 0.6f);
                if (_car.SpeedMs > _car.Data.TopSpeedMs * 0.5f) brake = Mathf.Max(brake, 0.4f);
                return true;
            }
            return false;
        }

        private void UpdateMistakes()
        {
            _mistakeTimer -= Time.fixedDeltaTime;
            if (_mistakeTimer <= 0f)
            {
                ScheduleMistake();
                // Roll a mistake scaled by (1 - skill) and personality rate.
                float rate = _rival != null ? _rival.MistakeRate : 0.15f;
                if (_rng.NextDouble() < rate * (1.3f - _skill))
                {
                    _mistakeSteer = (float)(_rng.NextDouble() * 0.5 - 0.25);
                    _mistakeThrottleCut = _rng.NextDouble() < 0.4 ? (float)_rng.NextDouble() * 0.5f : 0f;
                }
                else
                {
                    _mistakeSteer = 0f;
                    _mistakeThrottleCut = 0f;
                }
            }
        }

        private void ScheduleMistake()
        {
            _mistakeTimer = 2f + (float)_rng.NextDouble() * 3f;
        }

        private void UpdateNitro(TrackPath.Projection proj, float curveAhead, float speed)
        {
            _nitroCooldown -= Time.fixedDeltaTime;
            if (_rival == null || _car.Nitro == null) return;
            bool straight = curveAhead < 10f;
            bool wantsNitro = straight && speed > 15f &&
                              (_rng.NextDouble() < _rival.NitroAggression * 0.3f + 0.02f ||
                               _rival.Personality == AIPersonality.NitroSpecialist && straight);
            if (_car.Nitro.IsBurning)
            {
                if (!straight && curveAhead > 30f) _car.Nitro.Release();
                return;
            }
            if (wantsNitro && _nitroCooldown <= 0f && _car.Nitro.Normalized > 0.25f)
            {
                if (_car.Nitro.Normalized > 0.999f && straight && _rival.NitroAggression > 0.6f)
                    _car.Nitro.TryShockwave();
                else
                    _car.Nitro.Activate();
                _nitroCooldown = 4f;
            }
        }

        private void UpdateRubberband(TrackPath.Projection proj)
        {
            if (_playerCar == null || _rubberbandAllowance <= 0f)
            {
                _car.RubberbandPowerMult = 1f;
                return;
            }
            var playerProj = _path.Project(_playerCar.transform.position);
            float gap = playerProj.Distance - proj.Distance;
            // Wrap-aware gap on loops.
            if (_path.IsLoop)
            {
                float half = _path.TotalLength * 0.5f;
                if (gap > half) gap -= _path.TotalLength;
                if (gap < -half) gap += _path.TotalLength;
            }
            // Behind -> tiny boost; ahead -> tiny cut. Strictly clamped.
            float t = Mathf.Clamp(gap / 150f, -1f, 1f);
            _car.RubberbandPowerMult = 1f + t * _rubberbandAllowance;
        }

        public void NotifyNearMiss() => _car.Nitro?.OnNearMiss();
    }
}
