using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using LastLift.UI;

namespace LastLift.Campaign
{
    /// <summary>
    /// Modal choice dialog used by dialogue decisions: verification accept/reject,
    /// the thirteenth-floor dispatch offer, the Other Elias confrontation and the
    /// final evacuation decision. Own canvas at a high sorting order so it sits
    /// above the HUD; touches on the backdrop are swallowed while visible.
    /// </summary>
    public static class ChoiceUI
    {
        public static bool Visible { get; private set; }

        static Canvas _canvas;
        static GameObject _root;
        static Text _title;
        static Text _hint;
        static RectTransform _stack;
        static Action<int> _onPick;

        const float BtnW = 620f;
        const float BtnH = 58f;
        const float Gap = 12f;

        public static void Show(string titleEn, string titleHi, string[] labels, Action<int> onPick,
                                string hintEn = "", string hintHi = "")
        {
            Ensure();
            _onPick = onPick;
            _title.text = CampaignText.Label(titleEn, titleHi);
            _hint.text = CampaignText.Label(hintEn, hintHi);

            // rebuild buttons
            for (int i = _stack.childCount - 1; i >= 0; i--)
                UnityEngine.Object.Destroy(_stack.GetChild(i).gameObject);

            for (int i = 0; i < labels.Length; i++)
            {
                int idx = i;
                MakeButton(labels[i], () => Pick(idx));
            }

            _root.SetActive(true);
            Visible = true;
            LockInput(true);
            LastLift.Audio.AudioDirector.Instance?.Play2D("ui_click", 0.55f);
        }

        public static void Hide()
        {
            if (_root == null) return;
            _root.SetActive(false);
            Visible = false;
            _onPick = null;
            LockInput(false);
        }

        static void LockInput(bool locked)
        {
            var rig = LastLift.Player.PlayerRig.Instance;
            if (rig != null && rig.Input != null) rig.Input.InputLocked = locked;
        }

        static void Pick(int index)
        {
            var cb = _onPick;
            Hide();
            LastLift.Audio.AudioDirector.Instance?.Play2D("button_beep", 0.6f);
            cb?.Invoke(index);
        }

        static void Ensure()
        {
            if (_root != null) return;

            if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }

            _root = new GameObject("ChoiceCanvas");
            UnityEngine.Object.DontDestroyOnLoad(_root);

            _canvas = _root.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 800;

            var scaler = _root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            _root.AddComponent<GraphicRaycaster>();

            // backdrop
            var bg = MakeImage(_root.transform, "backdrop", new Color(0.008f, 0.010f, 0.014f, 0.72f));
            Stretch(bg.rectTransform);

            // title
            _title = MakeText(_root.transform, "title", 34, new Color(0.93f, 0.92f, 0.86f));
            _title.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            _title.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _title.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            _title.rectTransform.anchoredPosition = new Vector2(0f, 190f);
            _title.rectTransform.sizeDelta = new Vector2(900f, 150f);

            _hint = MakeText(_root.transform, "hint", 22, new Color(0.66f, 0.70f, 0.72f));
            _hint.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            _hint.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _hint.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            _hint.rectTransform.anchoredPosition = new Vector2(0f, 96f);
            _hint.rectTransform.sizeDelta = new Vector2(880f, 70f);

            // button stack
            var stackGo = new GameObject("stack");
            stackGo.transform.SetParent(_root.transform, false);
            _stack = stackGo.AddComponent<RectTransform>();
            _stack.anchorMin = new Vector2(0.5f, 0.5f);
            _stack.anchorMax = new Vector2(0.5f, 0.5f);
            _stack.pivot = new Vector2(0.5f, 0.5f);
            _stack.anchoredPosition = new Vector2(0f, 10f);
            _stack.sizeDelta = new Vector2(BtnW, 400f);

            _root.SetActive(false);
        }

        static void MakeButton(string label, Action onClick)
        {
            int n = _stack.childCount;

            var go = new GameObject("btn_" + n);
            go.transform.SetParent(_stack, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, 10f - n * (BtnH + Gap));
            rt.sizeDelta = new Vector2(BtnW, BtnH);

            var img = go.AddComponent<Image>();
            img.color = new Color(0.10f, 0.12f, 0.15f, 0.96f);

            var txt = MakeText(go.transform, "label", 26, new Color(0.92f, 0.92f, 0.88f));
            Stretch(txt.rectTransform);
            txt.text = label;

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => onClick());
        }

        static Image MakeImage(Transform parent, string name, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = true;
            return img;
        }

        static Text MakeText(Transform parent, string name, int size, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = FontKit.Get();
            t.fontSize = size;
            t.color = color;
            t.alignment = TextAnchor.MiddleCenter;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
