using PhoenixDynasty.Core;
using UnityEngine;

namespace PhoenixDynasty.Vehicle
{
    /// <summary>
    /// Arcade handling model: force-based acceleration, separate lateral grip so
    /// the handbrake turns into a drift, nitro that charges from drifting, and
    /// contact-based grounding so it works on any generated surface.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class ArcadeCar : MonoBehaviour
    {
        public Rigidbody Body { get; private set; }
        public float SpeedKph { get; private set; }
        public float Speed01 { get { return Mathf.Clamp01(SpeedKph / 220f); } }
        public float Nitro { get; private set; }
        public bool NitroActive { get; private set; }
        public bool Drifting { get; private set; }
        public bool Locked { get; set; }
        public float LastImpact { get; private set; }

        /// <summary>Set by the bootstrap so the car can put itself back on the road.</summary>
        public PhoenixDynasty.World.RaceSpline Spline;
        public int Recovered { get; private set; }

        public float Throttle { get; set; }
        public float Steer { get; set; }
        public bool Brake { get; set; }
        public bool DriftHeld { get; set; }
        public bool BoostHeld { get; set; }

        Transform[] _wheels;
        float _lastGroundTime;
        float _wheelSpin;
        float _throttleSmooth;
        float _steerSmooth;

        public void Setup(Transform[] wheels, float startNitro = 0.55f)
        {
            _wheels = wheels;
            Nitro = startNitro;
        }

        void Awake()
        {
            Body = GetComponent<Rigidbody>();
            Body.mass = 1150f;
            Body.linearDamping = 0.06f;
            Body.angularDamping = 1.6f;
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            Body.centerOfMass = new Vector3(0f, -0.25f, 0.1f);
        }

        void OnCollisionStay(Collision collision)
        {
            for (int i = 0; i < collision.contactCount; i++)
            {
                if (collision.GetContact(i).normal.y > 0.35f)
                {
                    _lastGroundTime = Time.time;
                    return;
                }
            }
        }

        void OnCollisionEnter(Collision collision)
        {
            float impact = collision.relativeVelocity.magnitude;
            if (impact > 3f) LastImpact = Mathf.Min(impact, 25f);
        }

        /// <summary>Called by the race director once the camera shake has consumed it.</summary>
        public void ClearImpact()
        {
            LastImpact = 0f;
        }

        /// <summary>
        /// If the car has ended up under the world (a spawn inside the terrain mesh,
        /// or a launch through a gap), drop it back onto the nearest piece of road.
        /// </summary>
        void RecoverIfBelowRoad()
        {
            Vector3 p = transform.position;
            float d, roadY, side;
            Spline.NearestInfo(p, out d, out roadY, out side);
            if (p.y > roadY - 20f) return;

            Vector3 onRoad = Spline.PointAtDistance(d);
            Vector3 tangent = Spline.TangentAtDistance(d);

            Body.linearVelocity = tangent * 12f;
            Body.angularVelocity = Vector3.zero;
            transform.position = onRoad + Vector3.up * 1.5f;
            transform.rotation = Quaternion.LookRotation(tangent, Vector3.up);
            _lastGroundTime = Time.time;
            Recovered++;
            RuntimeDiagnostics.Log("car recovered onto the road (" + Recovered + ")");
        }

        void FixedUpdate()
        {
            if (Spline != null) RecoverIfBelowRoad();

            float dt = Time.fixedDeltaTime;
            bool grounded = (Time.time - _lastGroundTime) < 0.18f;

            Vector3 velocity = Body.linearVelocity;
            Vector3 flat = new Vector3(velocity.x, 0f, velocity.z);
            float forwardSpeed = Vector3.Dot(velocity, transform.forward);
            SpeedKph = flat.magnitude * 3.6f;

            // A real pedal does not go 0 to 100% in one frame: smoothing the input
            // removed the rocket launch feel.
            float throttleTarget = Locked ? 0f : Mathf.Clamp01(Throttle);
            _throttleSmooth = Mathf.MoveTowards(_throttleSmooth, throttleTarget, dt * 2.6f);
            float throttle = _throttleSmooth;

            float steerTarget = Locked ? 0f : Mathf.Clamp(Steer, -1f, 1f);
            _steerSmooth = Mathf.MoveTowards(_steerSmooth, steerTarget, dt * 6f);
            float steer = _steerSmooth;

            bool wantBoost = !Locked && BoostHeld && Nitro > 0.02f;
            NitroActive = wantBoost;
            float boostMul = wantBoost ? GameSettings.NitroMultiplier : 1f;

            // --- engine
            if (throttle > 0.01f && grounded)
            {
                float limit = GameSettings.MaxSpeed * boostMul;
                if (forwardSpeed < limit)
                    Body.AddForce(transform.forward * (GameSettings.EngineForce * throttle * boostMul),
                                  ForceMode.Acceleration);
            }

            // --- brake / reverse
            if (Brake && grounded)
            {
                if (forwardSpeed > 1.5f)
                    Body.AddForce(-transform.forward * 34f, ForceMode.Acceleration);
                else if (forwardSpeed > -12f)
                    Body.AddForce(-transform.forward * 11f, ForceMode.Acceleration);
            }

            // --- lateral grip: dropping it is what makes the car drift
            Vector3 lateral = transform.right * Vector3.Dot(velocity, transform.right);
            bool wantDrift = DriftHeld && SpeedKph > 35f;
            float grip = wantDrift ? 2.1f : 8.5f;
            if (grounded) Body.AddForce(-lateral * grip, ForceMode.Acceleration);

            Drifting = wantDrift && lateral.magnitude > 3.2f;

            // --- yaw
            // Torque was fighting the angular damping, so the car barely rotated.
            // Drive the yaw rate directly: predictable, still speed dependent so it
            // cannot spin on the spot.
            float speedFactor = Mathf.Clamp01(flat.magnitude / 5f);
            float maxYawRate = wantDrift ? 2.35f : 1.65f;
            if (forwardSpeed < 0f) steer = -steer;            // reversing steers the other way
            float targetYaw = grounded ? steer * maxYawRate * speedFactor : 0f;

            Vector3 angVel = Body.angularVelocity;
            angVel.y = Mathf.MoveTowards(angVel.y, targetYaw, 14f * dt);
            angVel.x *= 0.9f;
            angVel.z *= 0.9f;
            Body.angularVelocity = angVel;

            // only scrub speed when actually cornering at speed: this used to be strong
            // enough, combined with a stuck steer button, to stop the car accelerating
            if (grounded && Mathf.Abs(steer) > 0.25f && flat.magnitude > 8f)
                Body.linearVelocity *= 1f - Mathf.Clamp01(Mathf.Abs(steer) * 0.05f * dt);

            // --- downforce keeps it planted at speed
            if (grounded)
                Body.AddForce(-transform.up * Mathf.Clamp(flat.sqrMagnitude * 0.05f, 0f, 34f), ForceMode.Acceleration);

            // --- nitro economy
            if (wantBoost)
                Nitro = Mathf.Max(0f, Nitro - GameSettings.NitroDrain * dt);
            else
            {
                float gain = GameSettings.NitroGainIdle + (Drifting ? GameSettings.NitroGainDrift : 0f);
                Nitro = Mathf.Min(1f, Nitro + gain * dt);
            }

            AnimateWheels(steer, forwardSpeed, dt);
        }

        void AnimateWheels(float steer, float forwardSpeed, float dt)
        {
            if (_wheels == null) return;

            _wheelSpin += forwardSpeed * dt * 220f;
            _wheelSpin = Mathf.Repeat(_wheelSpin, 360f);

            for (int i = 0; i < _wheels.Length; i++)
            {
                if (_wheels[i] == null) continue;
                bool front = i < 2;
                _wheels[i].localRotation = Quaternion.Euler(_wheelSpin, front ? steer * 26f : 0f, 0f);
            }
        }
    }
}
