using UnityEngine;
using UnityEngine.EventSystems;
using LastLift.Core;

namespace LastLift.Player
{
    /// <summary>
    /// One input surface for desktop and touch. The mobile HUD writes into
    /// VirtualMove / VirtualLook; touch swipes on the right half feed the camera
    /// directly. Nothing here requires the Input System package.
    ///
    /// Pressed flags are STICKY QUEUES: set any time (touch callbacks run in the
    /// EventSystem, outside our Update), cleared only when a consumer reads them.
    /// The old "clear at start of Update" scheme raced the Interactor/Flashlight
    /// updates and dropped most on-screen button presses.
    /// </summary>
    public class PlayerInput : MonoBehaviour
    {
        public Vector2 Move { get; private set; }
        public Vector2 LookDelta { get; private set; }

        public bool SprintHeld { get; private set; }
        public bool CrouchHeld { get; private set; }

        bool _qi, _qf, _qinv, _qradio, _qpause, _qcam;

        public bool InteractPressed { get { bool v = _qi; _qi = false; return v; } }
        public bool FlashlightPressed { get { bool v = _qf; _qf = false; return v; } }
        public bool InventoryPressed { get { bool v = _qinv; _qinv = false; return v; } }
        public bool RadioPressed { get { bool v = _qradio; _qradio = false; return v; } }
        public bool PausePressed { get { bool v = _qpause; _qpause = false; return v; } }
        public bool CameraModePressed { get { bool v = _qcam; _qcam = false; return v; } }

        public bool VirtualSprint { get; set; }
        public bool VirtualCrouch { get; set; }
        public bool InputLocked { get; set; }

        Vector2 _virtualMove;
        Vector2 _virtualLook;
        int _lookFingerId = -1;
        Vector2 _lastLookPos;
        float _lookSensitivityFactor = 0.14f;

        public void SetVirtualMove(Vector2 v) { _virtualMove = Vector2.ClampMagnitude(v, 1f); }

        public void AddVirtualLook(Vector2 delta) { _virtualLook += delta * _lookSensitivityFactor; }

        public void PressInteract() { _qi = true; }
        public void PressFlashlight() { _qf = true; }
        public void PressInventory() { _qinv = true; }
        public void PressRadio() { _qradio = true; }
        public void PressPause() { _qpause = true; }
        public void PressCameraMode() { _qcam = true; }

        void Update()
        {
            LookDelta = Vector2.zero;

            if (InputLocked)
            {
                _qi = _qf = _qinv = _qradio = _qpause = _qcam = false;
                Move = Vector2.zero;
                SprintHeld = false;
                CrouchHeld = false;
                _virtualLook = Vector2.zero;
                return;
            }

            if (Application.isMobilePlatform)
            {
                Move = _virtualMove;
                LookDelta = _virtualLook;
                _virtualLook = Vector2.zero;
                SprintHeld = VirtualSprint;
                CrouchHeld = VirtualCrouch;
                ReadTouches();
                if (Input.GetKeyDown(KeyCode.Escape)) _qpause = true;
            }
            else
            {
                float h = Input.GetAxisRaw("Horizontal");
                float v = Input.GetAxisRaw("Vertical");
                Move = Vector2.ClampMagnitude(new Vector2(h, v), 1f);
                LookDelta = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"))
                            * (2.2f * GameSettings.LookSensitivity);
                SprintHeld = Input.GetKey(KeyCode.LeftShift);
                CrouchHeld = Input.GetKey(KeyCode.LeftControl);
                if (Input.GetKeyDown(KeyCode.E)) _qi = true;
                if (Input.GetKeyDown(KeyCode.F)) _qf = true;
                if (Input.GetKeyDown(KeyCode.Tab)) _qinv = true;
                if (Input.GetKeyDown(KeyCode.R)) _qradio = true;
                if (Input.GetKeyDown(KeyCode.C)) _qcam = true;
                if (Input.GetKeyDown(KeyCode.Escape)) _qpause = true;
            }

            if (GameSettings.InvertY) LookDelta = new Vector2(LookDelta.x, -LookDelta.y);
        }

        void ReadTouches()
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i);
                if (t.phase == TouchPhase.Began)
                {
                    if (IsOverUI(t.fingerId)) continue;
                    // Right half of the screen drives the camera.
                    if (t.position.x > Screen.width * 0.45f && _lookFingerId == -1)
                    {
                        _lookFingerId = t.fingerId;
                        _lastLookPos = t.position;
                    }
                }
                else if (t.fingerId == _lookFingerId)
                {
                    if (t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary)
                    {
                        Vector2 d = t.position - _lastLookPos;
                        _lastLookPos = t.position;
                        LookDelta += d * _lookSensitivityFactor * 0.06f * GameSettings.LookSensitivity;
                    }
                    else if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                    {
                        _lookFingerId = -1;
                    }
                }
            }
        }

        static bool IsOverUI(int fingerId)
        {
            if (EventSystem.current == null) return false;
            return EventSystem.current.IsPointerOverGameObject(fingerId);
        }
    }
}
