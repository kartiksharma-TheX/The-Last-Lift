using UnityEngine;
using UnityEngine.EventSystems;

namespace LastLift.UI
{
    /// <summary>Floating-free fixed joystick. Writes a normalised Vector2 to OnChanged.</summary>
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform Knob;
        public float Radius = 95f;
        public System.Action<Vector2> OnChanged;

        Vector2 _value;
        Vector2 _origin;

        public void OnPointerDown(PointerEventData e)
        {
            _origin = e.position;
            UpdateFromPointer(e);
        }

        public void OnDrag(PointerEventData e)
        {
            UpdateFromPointer(e);
        }

        public void OnPointerUp(PointerEventData e)
        {
            _value = Vector2.zero;
            if (Knob != null) Knob.anchoredPosition = Vector2.zero;
            OnChanged?.Invoke(Vector2.zero);
        }

        void UpdateFromPointer(PointerEventData e)
        {
            Vector2 delta = (e.position - _origin) / Mathf.Max(Radius, 1f);
            _value = Vector2.ClampMagnitude(delta, 1f);
            if (Knob != null) Knob.anchoredPosition = _value * Radius;
            OnChanged?.Invoke(_value);
        }
    }
}
