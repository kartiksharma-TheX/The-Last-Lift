using UnityEngine;
using LastLift.Core;

namespace LastLift.Player
{
    /// <summary>
    /// CharacterController-based first person movement with stamina, crouch,
    /// gravity and head bob. Tuned for a 4 GB Android device: no rigidbody,
    /// no physics queries per frame beyond the controller's own sweep.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        public float WalkSpeed = 2.1f;
        public float SprintSpeed = 4.2f;
        public float CrouchSpeed = 1.05f;
        public float Acceleration = 14f;
        public float Gravity = -18f;
        public float StaminaMax = 100f;
        public float StaminaDrainPerSecond = 22f;
        public float StaminaRegenPerSecond = 12f;
        public float StandHeight = 1.78f;
        public float CrouchHeight = 1.10f;
        public float EyeOffset = 0.12f;

        public float Stamina { get; private set; } = 100f;
        public bool IsSprinting { get; private set; }
        public bool IsCrouching { get; private set; }
        public bool IsMoving { get; private set; }
        public float Speed01 { get; private set; }
        public Vector3 Velocity => _velocity;

        CharacterController _cc;
        Transform _camPivot;
        PlayerInput _input;
        Vector3 _velocity;
        float _bobTimer;
        float _targetHeight;
        float _currentHeight;
        float _stepAccum;
        float _landingDip;

        public void Init(Transform camPivot, PlayerInput input)
        {
            _camPivot = camPivot;
            _input = input;
            _cc = GetComponent<CharacterController>();
            _currentHeight = StandHeight;
            _targetHeight = StandHeight;
            _cc.height = StandHeight;
            _cc.radius = 0.30f;
            _cc.center = new Vector3(0f, StandHeight * 0.5f, 0f);
            _cc.slopeLimit = 50f;
            _cc.stepOffset = 0.32f;
            _cc.skinWidth = 0.02f;
        }

        void Update()
        {
            if (_cc == null || _input == null) return;
            if (_input.InputLocked) { _velocity = Vector3.zero; return; }

            float dt = Time.deltaTime;
            Vector2 move = _input.Move;

            bool wantsCrouch = _input.CrouchHeld;
            bool wantsSprint = _input.SprintHeld && !wantsCrouch && Stamina > 1f && move.sqrMagnitude > 0.05f;

            IsCrouching = wantsCrouch;
            _targetHeight = wantsCrouch ? CrouchHeight : StandHeight;
            _currentHeight = Mathf.Lerp(_currentHeight, _targetHeight, dt * 9f);
            _cc.height = _currentHeight;
            _cc.center = new Vector3(0f, _currentHeight * 0.5f, 0f);

            if (IsSprinting) Stamina -= StaminaDrainPerSecond * dt;
            else Stamina += StaminaRegenPerSecond * dt;
            Stamina = Mathf.Clamp(Stamina, 0f, StaminaMax);

            IsSprinting = wantsSprint && Stamina > 1f;

            float targetSpeed = IsCrouching ? CrouchSpeed : (IsSprinting ? SprintSpeed : WalkSpeed);
            Vector3 wish = transform.right * move.x + transform.forward * move.y;
            if (wish.sqrMagnitude > 1f) wish.Normalize();
            Vector3 wishVel = wish * targetSpeed;

            Vector3 horizontal = new Vector3(_velocity.x, 0f, _velocity.z);
            horizontal = Vector3.MoveTowards(horizontal, wishVel, Acceleration * dt);
            _velocity.x = horizontal.x;
            _velocity.z = horizontal.z;

            if (_cc.isGrounded && _velocity.y < 0f) _velocity.y = -2f;
            _velocity.y += Gravity * dt;

            Vector3 before = transform.position;
            _cc.Move(_velocity * dt);
            Vector3 after = transform.position;

            float travelled = new Vector3(after.x - before.x, 0f, after.z - before.z).magnitude;
            Speed01 = Mathf.Clamp01(travelled / Mathf.Max(dt * SprintSpeed, 0.0001f));
            IsMoving = travelled > 0.0005f;

            UpdateHead(_cc.isGrounded, dt, travelled);
            UpdateFootsteps(travelled);
        }

        void UpdateHead(bool grounded, float dt, float travelled)
        {
            if (_camPivot == null) return;

            float baseY = _currentHeight - 0.10f;
            float bobY = 0f, bobX = 0f, roll = 0f;

            if (GameSettings.HeadBob && !GameSettings.ReduceMotion && grounded && travelled > 0.0005f)
            {
                float freq = IsSprinting ? 9.6f : (IsCrouching ? 4.2f : 6.4f);
                _bobTimer += dt * freq;
                float amp = (IsSprinting ? 0.030f : (IsCrouching ? 0.012f : 0.019f)) * GameSettings.ShakeStrength;
                bobY = Mathf.Sin(_bobTimer * 2f) * amp;
                bobX = Mathf.Cos(_bobTimer) * amp * 0.6f;
                roll = Mathf.Cos(_bobTimer) * 0.55f * GameSettings.ShakeStrength;
            }
            else
            {
                _bobTimer = Mathf.Lerp(_bobTimer, 0f, dt * 4f);
            }

            _landingDip = Mathf.Lerp(_landingDip, 0f, dt * 6f);
            Vector3 local = _camPivot.localPosition;
            local.x = Mathf.Lerp(local.x, bobX, dt * 12f);
            local.y = Mathf.Lerp(local.y, baseY + bobY - _landingDip, dt * 12f);
            _camPivot.localPosition = local;
            _camPivot.localRotation = Quaternion.Euler(0f, 0f, roll);
        }

        void UpdateFootsteps(float travelled)
        {
            if (!_cc.isGrounded || travelled <= 0.0005f) return;
            _stepAccum += travelled;
            float stride = IsCrouching ? 1.35f : (IsSprinting ? 2.10f : 1.65f);
            if (_stepAccum >= stride)
            {
                _stepAccum = 0f;
                LastLift.Audio.AudioDirector.Instance?.PlayAt("step_" + Random.Range(1, 5), transform.position, 0.55f, Random.Range(0.92f, 1.08f), 18f);
            }
        }

        public void Teleport(Vector3 worldPos)
        {
            if (_cc != null) _cc.enabled = false;
            transform.position = worldPos;
            _velocity = Vector3.zero;
            if (_cc != null) _cc.enabled = true;
        }
    }
}
