using UnityEngine;
using Apex.Core;
using Apex.Physics;

namespace Apex.Vehicle
{
    /// <summary>
    /// Arcade-simulation hybrid vehicle controller. Rigidbody-based with a
    /// custom tyre/grip model: acceleration curves, speed steering, drift,
    /// nitro, air control, surfaces, collisions, gears/RPM. Shared by player
    /// and AI (AI writes the same input struct — no cheat physics).
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class VehicleController : MonoBehaviour
    {
        public struct InputState
        {
            public float Steer;      // -1..1
            public float Throttle;   // 0..1
            public float Brake;      // 0..1
            public bool Handbrake;
        }

        [Header("References")]
        [SerializeField] private VehicleData _data;
        [SerializeField] private Transform[] _wheelVisuals = new Transform[4]; // FL FR RL RR
        [SerializeField] private Transform _bodyTilt;
        [SerializeField] private Transform _centerOfMass;

        [Header("Suspension Visual")]
        [SerializeField] private float _suspensionTravel = 0.08f;
        [SerializeField] private float _bodyRoll = 2.2f;
        [SerializeField] private float _bodyPitch = 1.6f;

        public VehicleData Data => _data;
        public Rigidbody Rb { get; private set; }
        public NitroSystem Nitro { get; private set; }
        public SurfaceDetector Surface { get; private set; }
        public InputState Input;

        public int RacerIndex { get; set; }
        public bool ControlsLocked { get; set; } = true;
        public float RubberbandPowerMult { get; set; } = 1f; // AI only, strictly clamped

        // Telemetry
        public float SpeedMs { get; private set; }
        public float SpeedKmh => SpeedMs * 3.6f;
        public float ForwardSpeedMs { get; private set; }
        public int Gear { get; private set; } = 1;
        public float Rpm01 { get; private set; }
        public bool IsDrifting { get; private set; }
        public bool IsAirborne => Surface != null && !Surface.IsGrounded;
        public float DriftScoreRate => IsDrifting ? SpeedMs * 2f : 0f;

        // Upgrade levels (0..5 each), applied as multipliers.
        public int LvlEngine, LvlTurbo, LvlTransmission, LvlTyres, LvlSuspension, LvlBrakes, LvlNitro;

        private float _steerVisual;
        private float _wheelSpin;
        private bool _wasDrifting;
        private float _airTime;
        private Vector3 _prevVelocity;
        private float _topSpeedMs;
        private float _accelForce;
        private float _gripF, _gripR;

        private void Awake()
        {
            Rb = GetComponent<Rigidbody>();
            Nitro = GetComponent<NitroSystem>() ?? gameObject.AddComponent<NitroSystem>();
            Surface = GetComponent<SurfaceDetector>() ?? gameObject.AddComponent<SurfaceDetector>();
            Nitro.RacerIndex = RacerIndex;
        }

        public void Configure(VehicleData data, int racerIndex)
        {
            _data = data;
            RacerIndex = racerIndex;
            Nitro.RacerIndex = racerIndex;
            Rb.mass = data.MassKg;
            // Unity drag is stability damping only; aero drag is data-driven
            // (DragCoefficient). 0.05 made every rated top speed unreachable
            // (drag alone exceeded engine force); 0.008 keeps stability while
            // letting the per-car tune dictate equilibrium (#6).
            Rb.drag = 0.008f;
            Rb.angularDrag = 1.2f;
            Rb.interpolation = RigidbodyInterpolation.Interpolate;
            Rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            if (_centerOfMass != null) Rb.centerOfMass = transform.InverseTransformPoint(_centerOfMass.position);
            else Rb.centerOfMass = new Vector3(0, -0.35f, 0);
            RecomputeUpgrades();
            Nitro.Configure(data, LvlNitro);
        }

        public void RecomputeUpgrades()
        {
            if (_data == null) return;
            _topSpeedMs = _data.TopSpeedMs * (1f + _data.EngineTopSpeedPerLevel * LvlEngine);
            // Force needed to hit 100km/h in rated time: F = m * dv/dt.
            _accelForce = _data.MassKg * (27.78f / Mathf.Max(1.5f, _data.ZeroToHundredSec))
                          * (1f + _data.EngineAccelPerLevel * LvlEngine);
            float tyre = 1f + _data.TyreGripPerLevel * LvlTyres;
            float susp = 1f + _data.SuspensionStabilityPerLevel * LvlSuspension;
            _gripF = _data.FrontGrip * tyre * (0.7f + 0.3f * susp);
            _gripR = _data.RearGrip * tyre * (0.7f + 0.3f * susp);
        }

        private void FixedUpdate()
        {
            if (_data == null) return;
            float dt = Time.fixedDeltaTime;

            InputState input = ControlsLocked
                ? new InputState()
                : Input;

            Surface.UpdateSurface(transform.position + Vector3.up * 0.5f);
            Vector3 forward = transform.forward;
            Vector3 right = transform.right;

            float fwdSpeed = Vector3.Dot(Rb.velocity, forward);
            float latSpeed = Vector3.Dot(Rb.velocity, right);
            ForwardSpeedMs = fwdSpeed;
            SpeedMs = Rb.velocity.magnitude;

            bool grounded = Surface.IsGrounded;
            if (!grounded) _airTime += dt; else _airTime = 0f;

            // ---- Drift state ----
            float speedKmhAbs = Mathf.Abs(SpeedKmh);
            bool wantDrift = grounded && speedKmhAbs > _data.DriftInitiateSpeedKmh &&
                             (input.Handbrake || (Mathf.Abs(input.Steer) > 0.85f &&
                              Mathf.Abs(latSpeed) > 6f && speedKmhAbs > 120f));
            IsDrifting = wantDrift;
            if (IsDrifting != _wasDrifting)
            {
                _wasDrifting = IsDrifting;
                EventBus.Publish(new DriftEvent { RacerIndex = RacerIndex, Drifting = IsDrifting, Score = 0f });
            }

            // ---- Steering ----
            float speed01 = Mathf.Clamp01(speedKmhAbs / _topSpeedMs * 3.6f / _data.TopSpeedKmh * _data.TopSpeedKmh / Mathf.Max(1f, _data.TopSpeedKmh));
            speed01 = Mathf.Clamp01(SpeedMs / Mathf.Max(1f, _topSpeedMs));
            float steerAuthority = _data.SteerVsSpeed.Evaluate(speed01);
            float targetSteer = input.Steer * steerAuthority;
            float steerRate = Mathf.Abs(input.Steer) > 0.05f ? _data.SteerSpeed : _data.SteerReturnSpeed;
            _steerVisual = Mathf.MoveTowards(_steerVisual, targetSteer, steerRate * dt);

            if (grounded)
            {
                float yawRate = _steerVisual * _data.YawResponse * (IsDrifting ? _data.DriftBoost : 1f);
                yawRate *= Mathf.Clamp01(SpeedMs / 8f); // no turning when parked
                // Counter-steer help while drifting.
                if (IsDrifting)
                {
                    float slideDir = Mathf.Sign(latSpeed + 0.001f);
                    float steerDir = Mathf.Sign(input.Steer + 0.001f);
                    if (slideDir == steerDir) yawRate *= 1f + _data.CounterSteerHelp * 0.5f;
                }
                transform.Rotate(Vector3.up, yawRate * Mathf.Rad2Deg * dt * 0.5f, Space.Self);
            }
            else
            {
                // Air control: steer yaws, throttle/brake pitches.
                Vector3 torque = transform.up * (input.Steer * _data.AirControlTorque)
                               + transform.right * ((input.Brake - input.Throttle) * _data.AirControlTorque * 0.7f);
                Rb.AddTorque(torque, ForceMode.Acceleration);
                // Gentle self-level for readable landings.
                Quaternion level = Quaternion.FromToRotation(transform.up, Vector3.up);
                Rb.MoveRotation(Quaternion.Slerp(Rb.rotation, level * Rb.rotation,
                    Mathf.Clamp01(_data.LandingStability * 0.15f * dt)));
            }

            // ---- Longitudinal: engine / brake / drag ----
            float nitroMult = Nitro.CurrentMultiplier;
            float powerMult = RubberbandPowerMult;
            float surfRoll = Surface.RollingMultiplier;
            float engineForce = 0f;

            if (grounded || _airTime < 0.25f)
            {
                float pCurve = _data.PowerCurve.Evaluate(speed01);
                if (input.Throttle > 0f && fwdSpeed < _topSpeedMs * nitroMult)
                    engineForce = input.Throttle * _accelForce * pCurve * nitroMult * powerMult / surfRoll;

                if (input.Brake > 0f)
                {
                    if (fwdSpeed > 1f)
                    {
                        float brake = _data.BrakePower * (1f + _data.BrakePowerPerLevel * LvlBrakes);
                        engineForce -= input.Brake * brake / surfRoll * 0.02f * _data.MassKg * 0.05f;
                        engineForce -= input.Brake * _accelForce * 2.2f; // strong arcade brakes
                        if (_data.AbsAssist && !input.Handbrake)
                            latSpeed *= 1f - Mathf.Min(0.9f, 4f * dt); // ABS keeps it straight
                    }
                    else
                    {
                        // Reverse.
                        float revMax = _data.ReverseMaxKmh / 3.6f;
                        if (fwdSpeed > -revMax) engineForce -= input.Brake * _accelForce * 0.4f;
                    }
                }

                // Engine braking + drag + rolling resistance.
                float drag = _data.DragCoefficient * fwdSpeed * Mathf.Abs(fwdSpeed) * 0.5f;
                float roll = Mathf.Sign(fwdSpeed) * _data.RollingResistance * surfRoll * _data.MassKg * 0.01f;
                float engineBrake = input.Throttle <= 0f ? Mathf.Sign(fwdSpeed) * _accelForce * 0.06f : 0f;
                engineForce -= drag + roll + engineBrake;

                Rb.AddForce(forward * engineForce, ForceMode.Force);

                // Downforce.
                Rb.AddForce(-transform.up * (_data.Downforce * fwdSpeed * Mathf.Abs(fwdSpeed) * 0.02f * _data.MassKg * 0.05f + _data.Downforce * 9.81f * _data.MassKg * 0.002f * Mathf.Abs(fwdSpeed)), ForceMode.Force);

                // ---- Lateral grip ----
                float grip = Mathf.Lerp(_gripR, _gripF, 0.35f) * Surface.GripMultiplier;
                if (IsDrifting) grip *= _data.DriftGripMultiplier;
                if (input.Handbrake && grounded) grip *= 0.5f;
                float stability = 1f + _data.StabilityAssist * (0.5f + 0.5f * (1f - speed01));
                latSpeed *= Mathf.Clamp01(1f - grip * stability * dt);

                Vector3 v = Rb.velocity;
                Vector3 fwdPart = forward * Vector3.Dot(v, forward);
                Vector3 latPart = right * latSpeed;
                Vector3 vertPart = Vector3.up * Vector3.Dot(v, Vector3.up);
                Rb.velocity = fwdPart + latPart + vertPart * (grounded ? 0f : 1f);
            }

            // ---- Nitro tick + recharge sources ----
            Nitro.Tick(dt, IsDrifting, !grounded, SpeedMs);

            // ---- Gears / RPM ----
            UpdateGears(speed01, input);

            // ---- Visuals ----
            UpdateWheelVisuals(dt, fwdSpeed, input);

            _prevVelocity = Rb.velocity;
        }

        private void UpdateGears(float speed01, InputState input)
        {
            float g = speed01 * _data.GearCount;
            Gear = Mathf.Clamp(Mathf.FloorToInt(g) + 1, 1, _data.GearCount);
            float inGear = g - Mathf.Floor(g);
            Rpm01 = Mathf.Clamp01(0.25f + inGear * 0.75f + (IsDrifting ? 0.1f : 0f));
            if (input.Throttle <= 0f) Rpm01 *= 0.7f;
        }

        private void UpdateWheelVisuals(float dt, float fwdSpeed, InputState input)
        {
            _wheelSpin += fwdSpeed / 0.34f * dt;
            for (int i = 0; i < _wheelVisuals.Length; i++)
            {
                var w = _wheelVisuals[i];
                if (w == null) continue;
                bool front = i < 2;
                float yaw = front ? _steerVisual * _data.MaxSteerAngle : 0f;
                // Carrier rigs split steer (carrier) from spin (pivot) so
                // brake calipers never rotate; legacy pivots keep combined.
                var carrier = w.parent != null && w.parent.name.StartsWith("Carrier")
                    ? w.parent : null;
                if (carrier != null)
                {
                    w.localRotation = Quaternion.Euler(_wheelSpin * Mathf.Rad2Deg, 0f, 0f);
                    carrier.localRotation = Quaternion.Euler(0f, yaw, 0f);
                }
                else w.localRotation = Quaternion.Euler(_wheelSpin * Mathf.Rad2Deg, yaw, 0f);
            }
            if (_bodyTilt != null)
            {
                float latG = Vector3.Dot(Rb.velocity, transform.right) * 0.02f;
                float lonG = (Rb.velocity - _prevVelocity).magnitude * 0.5f;
                var e = _bodyTilt.localEulerAngles;
                e.z = Mathf.LerpAngle(e.z, Mathf.Clamp(-latG * _bodyRoll, -6f, 6f), dt * 6f);
                e.x = Mathf.LerpAngle(e.x, Mathf.Clamp(lonG * _bodyPitch * (Input.Throttle > 0 ? -1 : 1), -4f, 4f), dt * 6f);
                _bodyTilt.localEulerAngles = e;
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            float impact = collision.relativeVelocity.magnitude;
            if (impact < 3f) return;
            // Kill into-wall velocity, keep slide: arcade wall-ride forgiveness.
            Vector3 n = collision.contacts.Length > 0 ? collision.contacts[0].normal : -transform.forward;
            float intoWall = Vector3.Dot(Rb.velocity, -n);
            if (intoWall > 0f)
            {
                Rb.velocity -= (-n) * intoWall * _data.CollisionSlowdown;
                Rb.velocity *= 1f - Mathf.Clamp01(impact * 0.012f);
            }
            EventBus.Publish(new CrashEvent
            {
                RacerIndex = RacerIndex,
                Impact = impact,
                Point = collision.contacts.Length > 0 ? collision.contacts[0].point : transform.position,
            });
            var fx = GetComponent<VehicleEffects>();
            if (fx != null) fx.OnCollisionImpact(impact, collision.contacts[0].point);
            var audio = GetComponent<VehicleAudioBridge>();
            if (audio != null) audio.OnCollisionImpact(impact);
        }

        public void ResetTo(Vector3 pos, Quaternion rot)
        {
            Rb.velocity = Vector3.zero;
            Rb.angularVelocity = Vector3.zero;
            transform.SetPositionAndRotation(pos + Vector3.up * 0.5f, rot);
        }

        public void SetLocked(bool locked) => ControlsLocked = locked;

        /// <summary>Runtime visual binding (used by factories, no prefab needed).</summary>
        public void BindVisuals(Transform[] wheelPivots, Transform bodyTilt)
        {
            _wheelVisuals = wheelPivots;
            _bodyTilt = bodyTilt;
        }
    }
}
