using UnityEngine;
using LastLift.Core;
using LastLift.Player;

namespace LastLift.CameraModes
{
    /// <summary>
    /// Three selectable camera modes. Human = neutral 72deg. Bodycam = wide 92deg,
    /// sensor overlay, recording timestamp, extra inertia. Cinematic = 60deg,
    /// letterbox, graded contrast, damped shake.
    /// </summary>
    public class CameraModeController : MonoBehaviour
    {
        public Camera Cam { get; private set; }
        public CameraMode Mode { get; private set; } = CameraMode.Human;

        PlayerInput _input;
        Transform _pivotYaw;
        Transform _pivotPitch;
        float _yaw, _pitch;
        Vector2 _lookSmooth;
        float _baseFov = 72f;

        public float Yaw => _yaw;
        public float Pitch => _pitch;

        public void Init(Camera cam, Transform yawPivot, Transform pitchPivot, PlayerInput input)
        {
            Cam = cam;
            _pivotYaw = yawPivot;
            _pivotPitch = pitchPivot;
            _input = input;
            SetMode(GameSettings.Camera);
        }

        public void SetMode(CameraMode mode)
        {
            Mode = mode;
            GameSettings.Camera = mode;
            switch (mode)
            {
                case CameraMode.Human:
                    _baseFov = 72f;
                    break;
                case CameraMode.Bodycam:
                    _baseFov = 92f;
                    break;
                case CameraMode.Cinematic:
                    _baseFov = 60f;
                    break;
            }
            if (Cam != null) Cam.fieldOfView = _baseFov;
            LastLift.UI.HUD.Instance?.ApplyCameraMode(mode);
        }

        public void CycleMode()
        {
            var next = (CameraMode)(((int)Mode + 1) % 3);
            SetMode(next);
            LastLift.UI.HUD.Instance?.Toast(Loc.Get("hud.camera") + ": " + next.ToString());
        }

        void Update()
        {
            if (_input == null || _pivotYaw == null) return;
            if (_input.InputLocked) return;

            float inertia = Mode == CameraMode.Bodycam ? 0.055f : 0.018f;
            if (Mode == CameraMode.Cinematic) inertia = 0.10f;
            _lookSmooth = Vector2.Lerp(_lookSmooth, _input.LookDelta, 1f - Mathf.Exp(-Time.deltaTime / Mathf.Max(inertia, 0.001f)));

            _yaw += _lookSmooth.x;
            _pitch = Mathf.Clamp(_pitch - _lookSmooth.y, -82f, 82f);

            _pivotYaw.localRotation = Quaternion.Euler(0f, _yaw, 0f);
            _pivotPitch.localRotation = Quaternion.Euler(_pitch, 0f, 0f);

            if (_input.CameraModePressed) CycleMode();

            float targetFov = _baseFov;
            if (Cam != null)
            {
                float sprintKick = 0f;
                var mover = GetComponentInParent<FirstPersonController>();
                if (mover != null && mover.IsSprinting) sprintKick = Mode == CameraMode.Bodycam ? 5f : 3f;
                targetFov += sprintKick;
                Cam.fieldOfView = Mathf.Lerp(Cam.fieldOfView, targetFov, Time.deltaTime * 3.5f);
            }
        }

        public void SetLook(float yaw, float pitch)
        {
            _yaw = yaw;
            _pitch = Mathf.Clamp(pitch, -82f, 82f);
        }
    }
}
