using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PhoenixDynasty.UI
{
    /// <summary>Shared input state the car reads every frame.</summary>
    public static class InputRouter
    {
        public static float Steer;
        public static float Throttle;
        public static bool Brake;
        public static bool Drift;
        public static bool Boost;

        public static void Clear()
        {
            Steer = 0f;
            Throttle = 0f;
            Brake = false;
            Drift = false;
            Boost = false;
        }
    }

    /// <summary>Pointer-driven hold button (works for touch and mouse).</summary>
    public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public bool Pressed { get; private set; }
        public Image Background;
        public Color IdleColor = new Color(1f, 1f, 1f, 0.13f);
        public Color PressedColor = new Color(1f, 0.72f, 0.35f, 0.42f);

        public void OnPointerDown(PointerEventData eventData) { SetPressed(true); }
        public void OnPointerUp(PointerEventData eventData) { SetPressed(false); }
        public void OnPointerExit(PointerEventData eventData) { SetPressed(false); }

        /// <summary>
        /// If the finger slides off a button the pointer-up can be missed, and a stuck
        /// button looks exactly like "the car will not move". TouchControls clears them
        /// whenever the screen has no touches at all.
        /// </summary>
        public void ForceRelease() { SetPressed(false); }

        void SetPressed(bool pressed)
        {
            Pressed = pressed;
            if (Background != null) Background.color = pressed ? PressedColor : IdleColor;
        }
    }

    /// <summary>
    /// On-screen driving controls plus keyboard fallback for the editor.
    /// Auto-accelerate is on by default so one thumb can just steer.
    /// </summary>
    public class TouchControls : MonoBehaviour
    {
        public bool AutoAccelerate = true;

        HoldButton _left, _right, _brake, _nitro, _drift, _gas;

        public void Build()
        {
            if (EventSystem.current == null)
            {
                var esGo = new GameObject("EventSystem");
                esGo.transform.SetParent(transform, false);
                esGo.AddComponent<EventSystem>();
                esGo.AddComponent<StandaloneInputModule>();
            }

            var canvasGo = new GameObject("ControlCanvas");
            canvasGo.transform.SetParent(transform, false);

            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 101;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();

            var root = canvasGo.transform;

            _left = MakeButton(root, "STEER LEFT", "<", new Vector2(0f, 0f), new Vector2(40f, 110f), 150f);
            _right = MakeButton(root, "STEER RIGHT", ">", new Vector2(0f, 0f), new Vector2(212f, 110f), 150f);

            _drift = MakeButton(root, "DRIFT", "DRIFT", new Vector2(1f, 0f), new Vector2(-360f, 110f), 130f);
            _brake = MakeButton(root, "BRAKE", "BRAKE", new Vector2(1f, 0f), new Vector2(-215f, 110f), 130f);
            _nitro = MakeButton(root, "NITRO", "NITRO", new Vector2(1f, 0f), new Vector2(-70f, 110f), 150f);

            // explicit throttle, so the game is drivable even with auto-accelerate off
            _gas = MakeButton(root, "GAS", "GAS", new Vector2(1f, 0f), new Vector2(-70f, 290f), 150f);
        }

        HoldButton MakeButton(Transform parent, string name, string label, Vector2 anchor,
                              Vector2 position, float size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);

            var image = go.AddComponent<Image>();
            image.color = new Color(1f, 1f, 1f, 0.13f);
            image.raycastTarget = true;

            var button = go.AddComponent<HoldButton>();
            button.Background = image;

            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(size, size);

            var labelGo = new GameObject("Label");
            labelGo.transform.SetParent(go.transform, false);

            var text = labelGo.AddComponent<Text>();
            text.font = Hud.DefaultFont;
            text.text = label;
            text.fontSize = label.Length > 2 ? 24 : 52;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(1f, 1f, 1f, 0.85f);
            text.raycastTarget = false;

            var labelRect = labelGo.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;

            return button;
        }

        void Update()
        {
            // nothing touching the screen means nothing should still be held down
            bool touching = Input.touchCount > 0 || Input.GetMouseButton(0);
            if (!touching)
            {
                _left?.ForceRelease();
                _right?.ForceRelease();
                _brake?.ForceRelease();
                _drift?.ForceRelease();
                _nitro?.ForceRelease();
                _gas?.ForceRelease();
            }

            InputRouter.Clear();

            float steer = 0f;
            if (_left != null && _left.Pressed) steer -= 1f;
            if (_right != null && _right.Pressed) steer += 1f;

            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) steer -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) steer += 1f;

            InputRouter.Steer = Mathf.Clamp(steer, -1f, 1f);

            bool keyboardThrottle = Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow);
            bool keyboardBrake = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);

            bool gasHeld = _gas != null && _gas.Pressed;
            InputRouter.Throttle = (AutoAccelerate || keyboardThrottle || gasHeld) ? 1f : 0f;

            InputRouter.Brake = keyboardBrake || (_brake != null && _brake.Pressed);
            InputRouter.Drift = Input.GetKey(KeyCode.LeftShift) || (_drift != null && _drift.Pressed);
            InputRouter.Boost = Input.GetKey(KeyCode.Space) || (_nitro != null && _nitro.Pressed);
        }
    }
}
