using UnityEngine;
using Apex.Core;
using Apex.Vehicle;

namespace Apex.Camera
{
    public enum CameraMode { Chase, Close, Hood, Cockpit }

    /// <summary>
    /// Race camera rig: chase/close/hood/cockpit with speed FOV, nitro kick,
    /// drift yaw offset, seeded shake, collision pull-in. Works standalone;
    /// optional Cinemachine impulse hooks compile in with APEX_CINEMACHINE.
    /// </summary>
    public class RaceCamera : Singleton<RaceCamera>
    {
        [SerializeField] private UnityEngine.Camera _cam;
        [SerializeField] private float _baseFov = 62f;
        [SerializeField] private float _maxSpeedFov = 78f;
        [SerializeField] private float _nitroFovKick = 8f;
        [SerializeField] private float _shakeStrength = 0.12f;
        [SerializeField] private LayerMask _occlusionMask = ~0;

        private VehicleController _target;
        private CameraMode _mode = CameraMode.Chase;
        private Vector3 _posVel;
        private float _fovVel;
        private float _shakeSeed;
        private bool _nitroOn;
        private float _trauma;

        public CameraMode Mode => _mode;

        protected override void OnSingletonAwake()
        {
            if (_cam == null) _cam = GetComponent<UnityEngine.Camera>();
            _shakeSeed = Random.Range(0f, 100f);
        }

        private void OnEnable()
        {
            EventBus.Subscribe<NitroEvent>(OnNitro);
            EventBus.Subscribe<RaceFinishedEvent>(OnFinished);
            EventBus.Subscribe<CrashEvent>(OnCrash);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<NitroEvent>(OnNitro);
            EventBus.Unsubscribe<RaceFinishedEvent>(OnFinished);
            EventBus.Unsubscribe<CrashEvent>(OnCrash);
        }

        public void Follow(VehicleController target)
        {
            _target = target;
            _mode = (CameraMode)Mathf.Clamp(SaveSystem.Data.Settings.CameraMode, 0, 3);
            SnapBehind();
        }

        public void CycleMode()
        {
            _mode = (CameraMode)(((int)_mode + 1) % 4);
            SaveSystem.Data.Settings.CameraMode = (int)_mode;
            SaveSystem.Save();
        }

        // ---- Cinematic (#21) ----
        private bool _cineActive;
        private float _cineDuration;
        private float _cineTimer;
        private float _cineRadius;
        private int _cineTurns;
        private bool _cineWin;

        /// <summary>True while an orbit shot is playing (tests).</summary>
        public bool CineActive => _cineActive;

        /// <summary>Intro orbit during countdown / win celebration orbit.</summary>
        public void PlayIntroCine(float duration = 3.2f, float radius = 9f)
        {
            _cineActive = true;
            _cineWin = false;
            _cineDuration = Mathf.Max(duration, 0.5f);
            _cineTimer = 0f;
            _cineRadius = radius;
            _cineTurns = 1;
        }

        public void PlayWinCine(float duration = 4f, float radius = 11f)
        {
            _cineActive = true;
            _cineWin = true;
            _cineDuration = Mathf.Max(duration, 0.5f);
            _cineTimer = 0f;
            _cineRadius = radius;
            _cineTurns = 1;
        }

        public void StopCine() => _cineActive = false;

        private bool UpdateCine(Transform t)
        {
            if (!_cineActive) return false;
            if (_target == null || _cam == null) { _cineActive = false; return false; }
            _cineTimer += Time.deltaTime;
            float k = Mathf.Clamp01(_cineTimer / _cineDuration);
            float ang = k * _cineTurns * Mathf.PI * 2f + Mathf.PI;
            Vector3 center = t.position + Vector3.up * 1.4f;
            // Push-in: radius shrinks on intro, rises+pulls on win.
            float r = _cineWin
                ? Mathf.Lerp(_cineRadius * 0.7f, _cineRadius, k)
                : Mathf.Lerp(_cineRadius, _cineRadius * 0.6f, k);
            float h = _cineWin ? Mathf.Lerp(1f, 4f, k) : Mathf.Lerp(3.5f, 2f, k);
            Vector3 want = center + new Vector3(Mathf.Cos(ang) * r, h, Mathf.Sin(ang) * r);
            _cam.transform.position = want;
            _cam.transform.LookAt(center);
            _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, _baseFov, Time.deltaTime * 3f);
            if (k >= 1f)
            {
                _cineActive = false;
                if (!_cineWin) SnapBehind();
            }
            return true;
        }

        private void OnNitro(NitroEvent e)
        {
            if (_target != null && e.RacerIndex == _target.RacerIndex)
                _nitroOn = e.Active;
        }

        private void OnFinished(RaceFinishedEvent e) => _nitroOn = false;

        // ---- Impact trauma (#31): crashes kick the camera, then settle ----

        /// <summary>Current trauma 0..1 (tests).</summary>
        public float Trauma => _trauma;

        public void AddTrauma(float amount) =>
            _trauma = Mathf.Clamp01(_trauma + Mathf.Max(0f, amount));

        private void OnCrash(CrashEvent e)
        {
            if (_target != null && e.RacerIndex == _target.RacerIndex)
                AddTrauma(Mathf.Clamp01(e.Impact / 40f));
        }

        private void LateUpdate()
        {
            if (_target == null || _cam == null) return;
            Transform t = _target.transform;
            if (UpdateCine(t)) return;
            var data = _target.Data;

            Vector3 anchorLocal;
            float lookAhead;
            switch (_mode)
            {
                case CameraMode.Close:
                    anchorLocal = data != null ? data.ChaseOffset * 0.7f : new Vector3(0, 1.8f, -4.4f);
                    lookAhead = 6f;
                    break;
                case CameraMode.Hood:
                    anchorLocal = data != null ? data.HoodOffset : new Vector3(0, 1.15f, 1.6f);
                    lookAhead = 12f;
                    break;
                case CameraMode.Cockpit:
                    anchorLocal = data != null ? data.CockpitOffset : new Vector3(0, 1.2f, 0.4f);
                    lookAhead = 12f;
                    break;
                default:
                    anchorLocal = data != null ? data.ChaseOffset : new Vector3(0, 2.4f, -6.4f);
                    lookAhead = 8f;
                    break;
            }

            bool firstPerson = _mode == CameraMode.Hood || _mode == CameraMode.Cockpit;
            Vector3 desired = t.TransformPoint(anchorLocal);

            if (!firstPerson)
            {
                // Pull in on occlusion so walls never block the view.
                Vector3 from = t.position + Vector3.up * 1.5f;
                Vector3 dir = desired - from;
                float dist = dir.magnitude;
                if (UnityEngine.Physics.Raycast(from, dir.normalized, out var hit, dist, _occlusionMask))
                    desired = from + dir.normalized * Mathf.Max(1.2f, hit.distance - 0.4f);

                float lag = data != null ? data.CameraLag : 5f;
                _cam.transform.position = Vector3.SmoothDamp(
                    _cam.transform.position, desired, ref _posVel, 1f / lag);
            }
            else
            {
                _cam.transform.position = desired;
            }

            // Look ahead + drift yaw offset for cinematic feel.
            Vector3 lookPt = t.position + t.forward * lookAhead + Vector3.up * 1.2f;
            if (_target.IsDrifting)
            {
                float slide = Vector3.Dot(_target.Rb.velocity, t.right);
                lookPt += t.right * Mathf.Clamp(slide * 0.12f, -2f, 2f);
            }
            Quaternion lookRot = Quaternion.LookRotation(lookPt - _cam.transform.position, Vector3.up);

            // Seeded shake scaled by speed + nitro + crash trauma.
            _trauma = Mathf.Max(0f, _trauma - Time.deltaTime * 1.6f);
            float speed01 = data != null ? Mathf.Clamp01(_target.SpeedMs / data.TopSpeedMs) : 0.5f;
            float shake = _shakeStrength * speed01 + (_nitroOn ? _shakeStrength : 0f)
                + _trauma * _trauma * 0.9f;
            float time = Time.time * 31f + _shakeSeed;
            Quaternion noise = Quaternion.Euler(
                (Mathf.PerlinNoise(time, 0f) - 0.5f) * shake * 10f,
                (Mathf.PerlinNoise(0f, time) - 0.5f) * shake * 10f, 0f);
            _cam.transform.rotation = lookRot * noise;

            // FOV: speed + nitro kick, smoothed.
            float targetFov = Mathf.Lerp(_baseFov, _maxSpeedFov, speed01) + (_nitroOn ? _nitroFovKick : 0f);
            _cam.fieldOfView = Mathf.SmoothDamp(_cam.fieldOfView, targetFov, ref _fovVel, 0.25f);
        }

        private void SnapBehind()
        {
            if (_target == null || _cam == null) return;
            var data = _target.Data;
            Vector3 anchor = data != null ? data.ChaseOffset : new Vector3(0, 2.4f, -6.4f);
            _cam.transform.position = _target.transform.TransformPoint(anchor);
            _cam.transform.LookAt(_target.transform.position + Vector3.up);
            _posVel = Vector3.zero;
        }
    }
}
