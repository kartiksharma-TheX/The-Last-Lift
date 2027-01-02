using UnityEngine;
using UnityEngine.UI;

namespace Apex.UI
{
    /// <summary>
    /// Code-built UI primitives shared by editor scene builders and runtime
    /// controllers. Every screen in the game is generated from these so a
    /// fresh clone has working UI with zero hand-made prefabs.
    /// </summary>
    public static class UiFactory
    {
        public static readonly Color Panel = new Color(0.05f, 0.06f, 0.10f, 0.92f);
        public static readonly Color PanelSolid = new Color(0.05f, 0.06f, 0.10f, 1f);
        public static readonly Color Accent = new Color(1f, 0.25f, 0.3f);
        public static readonly Color AccentDark = new Color(0.45f, 0.08f, 0.1f);
        public static readonly Color TextWhite = new Color(0.95f, 0.95f, 0.98f);
        public static readonly Color TextDim = new Color(0.65f, 0.68f, 0.75f);

        public static Canvas MkCanvas(string name)
        {
            var go = new GameObject(name);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static RectTransform Full(Transform parent, string name)
        {
            var go = new GameObject(name);
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static RectTransform Box(Transform parent, string name,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = new GameObject(name);
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            return rt;
        }

        public static Image MkPanel(Transform parent, string name, Color color)
        {
            var rt = Full(parent, name);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            return img;
        }

        public static Text MkText(Transform parent, string name, string content,
            int size, Color color, TextAnchor align = TextAnchor.MiddleCenter,
            bool bold = false)
        {
            var rt = Full(parent, name);
            var t = rt.gameObject.AddComponent<Text>();
            EnsureFont(t, bold);
            t.text = content;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        public static Button MkButton(Transform parent, string name, string label,
            UnityEngine.Events.UnityAction onClick, int fontSize = 40)
        {
            var rt = Full(parent, name);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = AccentDark;
            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.pressedColor = Accent;
            btn.colors = colors;
            var t = MkText(rt, "Label", label, fontSize, TextWhite,
                TextAnchor.MiddleCenter, true);
            t.raycastTarget = false;
            if (onClick != null) btn.onClick.AddListener(onClick);
            return btn;
        }

        public static Slider MkSlider(Transform parent, string name)
        {
            var rt = Full(parent, name);
            var slider = rt.gameObject.AddComponent<Slider>();
            var bg = Full(rt, "Background");
            var bgImg = bg.gameObject.AddComponent<Image>();
            bgImg.color = new Color(0.2f, 0.22f, 0.28f);
            var fillArea = Full(rt, "Fill Area");
            var fill = Full(fillArea, "Fill");
            var fillImg = fill.gameObject.AddComponent<Image>();
            fillImg.color = Accent;
            slider.fillRect = fill;
            slider.targetGraphic = fillImg;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            return slider;
        }

        public static VerticalLayoutGroup MkVertical(Transform parent, string name,
            int spacing = 12, int pad = 24)
        {
            var rt = Full(parent, name);
            var group = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            group.spacing = spacing;
            group.padding = new RectOffset(pad, pad, pad, pad);
            group.childControlWidth = true;
            group.childControlHeight = false;
            group.childForceExpandWidth = true;
            group.childForceExpandHeight = false;
            return group;
        }

        public static RectTransform Place(RectTransform rt,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            return rt;
        }

        public static void FitHeight(RectTransform rt, float height)
        {
            var le = rt.gameObject.GetComponent<LayoutElement>() ?? rt.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.flexibleHeight = 0;
        }

        /// <summary>
        /// Default typeface: OFL Chakra Petch (#19), LegacyRuntime fallback.
        /// </summary>
        public static void EnsureFont(Text t, bool bold = false)
        {
            if (t.font != null) return;
            t.font = Resources.Load<Font>(bold ? "Fonts/ChakraPetch-Bold" : "Fonts/ChakraPetch-SemiBold")
                ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }
    }
}
