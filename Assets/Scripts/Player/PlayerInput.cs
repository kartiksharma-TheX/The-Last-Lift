using UnityEngine;
using UnityEngine.EventSystems;
using LastLift.Core;

namespace LastLift.Player
{
    /// <summary>
    /// One input surface for desktop and touch. The mobile HUD writes into
    /// VirtualMove / VirtualLook; touch swipes on the right half feed the camera
    /// directly. Nothing here requires the Input System package.
    /// </summary>
    public class PlayerInput : MonoBehaviour
    {
        public Vector2 Move { get; private set; }
        public Vector2 LookDelta { get; private set; }

        public bool SprintHeld { get; private set; }
        public bool CrouchHeld { get; private set; }

        public bool InteractPressed { get; private set; }
        public bool FlashlightPressed { get; private set; }
        public bool InventoryPressed { get; private set; }
        public bool RadioPressed { get; private set; }
        public bool PausePressed { get; private set; }
        public bool CameraModePressed { get; private set; }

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

        public void PressInteract() { InteractPressed = true; }
        public void PressFlashlight() { FlashlightPressed = true; }
        public void PressInventory() { InventoryPressed = true; }
        public void PressRadio() { RadioPressed = true; }
        public void PressPause() { PausePressed = true; }
        public void PressCameraMode() { CameraModePressed = true; }

        void Update()
        {
            LookDelta = Vector2.zero;
            InteractPressed = false;
            FlashlightPressed = false;
            InventoryPressed = false;
            RadioPressed = false;
            PausePressed = false;
            CameraModePressed = false;

            if (InputLocked)
            {
                Move = Vector2.zero;
                SprintHeld = false;
                CrouchHeld = false;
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
                if (Input.GetKeyDown(KeyCode.Escape)) PausePressed = true;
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
                if (Input.GetKeyDown(KeyCode.E)) InteractPressed = true;
                if (Input.GetKeyDown(KeyCode.F)) FlashlightPressed = true;
                if (Input.GetKeyDown(KeyCode.Tab)) InventoryPressed = true;
                if (Input.GetKeyDown(KeyCode.R)) RadioPressed = true;
                if (Input.GetKeyDown(KeyCode.C)) CameraModePressed = true;
                if (Input.GetKeyDown(KeyCode.Escape)) PausePressed = true;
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
