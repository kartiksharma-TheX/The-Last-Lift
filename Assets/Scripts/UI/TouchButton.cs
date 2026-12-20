using UnityEngine;
using UnityEngine.EventSystems;

namespace LastLift.UI
{
    /// <summary>Press/release handler shared by every on-screen button.</summary>
    public class TouchButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public System.Action OnClick;
        public System.Action OnDown;
        public System.Action OnUp;

        bool _held;

        public void OnPointerDown(PointerEventData e)
        {
            _held = true;
            OnDown?.Invoke();
            OnClick?.Invoke();
            transform.localScale = Vector3.one * 0.94f;
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (_held) { _held = false; OnUp?.Invoke(); }
            transform.localScale = Vector3.one;
        }

        public void OnPointerExit(PointerEventData e)
        {
            if (_held) { _held = false; OnUp?.Invoke(); }
            transform.localScale = Vector3.one;
        }

        void OnDisable()
        {
            if (_held) { _held = false; OnUp?.Invoke(); }
        }
    }
}
