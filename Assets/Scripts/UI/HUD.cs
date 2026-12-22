using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using LastLift.Core;
using LastLift.Player;

namespace LastLift.UI
{
    /// <summary>
    /// Entire user interface, built in code: mobile touch controls, crosshair,
    /// prompt, toasts, subtitles, battery/stamina, the bodycam overlay, the main
    /// menu and the pause menu. No prefabs, no imported sprites.
    /// </summary>
    public class HUD : MonoBehaviour
    {
        public static HUD Instance { get; private set; }

        Canvas _canvas;
        RectTransform _hudRoot;
        RectTransform _menuRoot;
        RectTransform _pauseRoot;

        Text _prompt;
        Text _toast;
        Text _subtitle;
        Text _sensorMini;
        Text _batteryText;
        Text _timestamp;
        Image _batteryFill;
        Image _staminaFill;
        Image _crosshair;

        RawImage _bodycamGrainA;
        RawImage _bodycamGrainB;
        RawImage _bodycamVignette;
        RawImage _bodycamScan;
        RectTransform _bodycamRoot;
        RectTransform _letterboxTop;
        RectTransform _letterboxBottom;

        float _toastTimer;
        PlayerRig _rig;

        // ------------------------------------------------------------------ build
        public static HUD Create(PlayerRig rig)
        {
            if (Instance != null) return Instance;
            var go = new GameObject("HUD");
            var hud = go.AddComponent<HUD>();
            hud._rig = rig;
            hud.Build();
            Instance = hud;
            return hud;
        }

        void Build()
        {
            EnsureEventSystem();

            var canvasGo = new GameObject("Canvas");
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 10;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            var root = canvasGo.transform;

            _hudRoot = MakeRect(root, "HUD_Root", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _bodycamRoot = MakeRect(root, "Bodycam", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _menuRoot = MakeRect(root, "Menu", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _pauseRoot = MakeRect(root, "Pause", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            BuildBodycam();
            BuildHudElements();
            BuildMobileControls();
            BuildMainMenu();
            BuildPauseMenu();

            ApplyCameraMode(GameSettings.Camera);
            ShowPauseMenu(false);
            SetPrompt("");
            SetSubtitle("");
        }

        static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        static RectTransform MakeRect(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
                                      Vector2 pivot, Vector2 offset)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = offset;
            rt.sizeDelta = Vector2.zero;
            rt.localScale = Vector3.one;
            return rt;
        }

        static Image MakeImage(Transform parent, string name, Color color, Sprite sprite = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            if (sprite != null) img.sprite = sprite;
            var rt = img.rectTransform;
            rt.sizeDelta = new Vector2(100f, 100f);
            return img;
        }

        // Round sprite for the emulator-style joystick + action buttons.
        static Sprite _circle;
        static Sprite CircleSprite()
        {
            if (_circle != null) return _circle;
            const int s = 128;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var px = new Color32[s * s];
            float r = s * 0.5f - 1f;
            var c = new Vector2(s * 0.5f, s * 0.5f);
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), c);
                    byte a;
                    if (d <= r - 1.5f) a = 255;
                    else if (d <= r) a = (byte)(255f * (r - d) / 1.5f);
                    else a = 0;
                    px[y * s + x] = new Color32(255, 255, 255, a);
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            _circle = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
            _circle.name = "ui_circle";
            return _circle;
        }

        static Text MakeText(Transform parent, string name, int size, Color color, TextAnchor anchor)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = FontKit.Get();
            t.fontSize = size;
            t.color = color;
            t.alignment = anchor;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.rectTransform.sizeDelta = new Vector2(600f, 80f);
            return t;
        }

        // ------------------------------------------------------------- bodycam fx
        void BuildBodycam()
        {
            _bodycamVignette = MakeFullRaw(_bodycamRoot, "vignette", TextureKit.RadialCookie(256, 1.35f), new Color(0f, 0f, 0f, 0.72f), true);
            _bodycamScan = MakeFullRaw(_bodycamRoot, "scan", MakeScanlineTexture(), new Color(0.6f, 0.9f, 0.8f, 0.10f), false);
            _bodycamGrainA = MakeFullRaw(_bodycamRoot, "grainA", TextureKit.FilmGrain(256), new Color(1f, 1f, 1f, 0.085f), false);
            _bodycamGrainB = MakeFullRaw(_bodycamRoot, "grainB", TextureKit.FilmGrain(256), new Color(1f, 1f, 1f, 0.055f), false);

            _timestamp = MakeText(_bodycamRoot, "timestamp", 20, new Color(0.85f, 1f, 0.90f, 0.85f), TextAnchor.UpperLeft);
            _timestamp.rectTransform.anchorMin = new Vector2(0f, 1f);
            _timestamp.rectTransform.anchorMax = new Vector2(0f, 1f);
            _timestamp.rectTransform.pivot = new Vector2(0f, 1f);
            _timestamp.rectTransform.anchoredPosition = new Vector2(26f, -22f);
            _timestamp.rectTransform.sizeDelta = new Vector2(560f, 40f);
            _timestamp.text = "";

            _letterboxTop = MakeRect(_bodycamRoot, "letterboxTop", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero);
            _letterboxTop.gameObject.AddComponent<Image>().color = Color.black;
            _letterboxTop.gameObject.GetComponent<Image>().raycastTarget = false;

            _letterboxBottom = MakeRect(_bodycamRoot, "letterboxBottom", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero);
            _letterboxBottom.gameObject.AddComponent<Image>().color = Color.black;
            _letterboxBottom.gameObject.GetComponent<Image>().raycastTarget = false;
        }

        RawImage MakeFullRaw(Transform parent, string name, Texture tex, Color color, bool preserveAspect)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var raw = go.AddComponent<RawImage>();
            raw.texture = tex;
            raw.color = color;
            raw.raycastTarget = false;
            var rt = raw.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return raw;
        }

        static Texture2D MakeScanlineTexture()
        {
            var t = new Texture2D(2, 8, TextureFormat.RGBA32, false);
            t.name = "T_Scanlines";
            t.wrapMode = TextureWrapMode.Repeat;
            t.filterMode = FilterMode.Point;
            for (int y = 0; y < 8; y++)
                for (int x = 0; x < 2; x++)
                    t.SetPixel(x, y, y < 2 ? new Color(1f, 1f, 1f, 1f) : new Color(1f, 1f, 1f, 0.15f));
            t.Apply();
            return t;
        }

        // ---------------------------------------------------------------- HUD body
        void BuildHudElements()
        {
            _crosshair = MakeImage(_hudRoot, "crosshair", new Color(1f, 1f, 1f, 0.35f));
            _crosshair.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            _crosshair.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _crosshair.rectTransform.sizeDelta = new Vector2(5f, 5f);

            _prompt = MakeText(_hudRoot, "prompt", 26, new Color(0.92f, 0.92f, 0.88f), TextAnchor.MiddleCenter);
            _prompt.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            _prompt.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _prompt.rectTransform.anchoredPosition = new Vector2(0f, -70f);
            _prompt.rectTransform.sizeDelta = new Vector2(700f, 60f);
            _prompt.text = "";

            _toast = MakeText(_hudRoot, "toast", 24, new Color(0.85f, 0.85f, 0.80f), TextAnchor.MiddleCenter);
            _toast.rectTransform.anchorMin = new Vector2(0.5f, 0.72f);
            _toast.rectTransform.anchorMax = new Vector2(0.5f, 0.72f);
            _toast.rectTransform.anchoredPosition = Vector2.zero;
            _toast.rectTransform.sizeDelta = new Vector2(900f, 80f);
            _toast.text = "";

            _subtitle = MakeText(_hudRoot, "subtitle", 26, new Color(0.96f, 0.94f, 0.86f), TextAnchor.LowerCenter);
            _subtitle.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            _subtitle.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            _subtitle.rectTransform.anchoredPosition = new Vector2(0f, 130f);
            _subtitle.rectTransform.sizeDelta = new Vector2(1000f, 120f);
            _subtitle.text = "";

            _sensorMini = MakeText(_hudRoot, "sensor", 18, new Color(0.45f, 0.90f, 0.62f, 0.9f), TextAnchor.UpperLeft);
            _sensorMini.rectTransform.anchorMin = new Vector2(0f, 1f);
            _sensorMini.rectTransform.anchorMax = new Vector2(0f, 1f);
            _sensorMini.rectTransform.pivot = new Vector2(0f, 1f);
            _sensorMini.rectTransform.anchoredPosition = new Vector2(24f, -20f);
            _sensorMini.rectTransform.sizeDelta = new Vector2(360f, 120f);
            _sensorMini.text = "";

            // battery
            var bBatBg = MakeImage(_hudRoot, "batBg", new Color(0.08f, 0.09f, 0.10f, 0.75f));
            bBatBg.rectTransform.anchorMin = new Vector2(1f, 0f);
            bBatBg.rectTransform.anchorMax = new Vector2(1f, 0f);
            bBatBg.rectTransform.pivot = new Vector2(1f, 0f);
            bBatBg.rectTransform.anchoredPosition = new Vector2(-26f, 200f);
            bBatBg.rectTransform.sizeDelta = new Vector2(180f, 16f);

            _batteryFill = MakeImage(bBatBg.transform, "batFill", new Color(0.85f, 0.78f, 0.30f));
            _batteryFill.rectTransform.anchorMin = Vector2.zero;
            _batteryFill.rectTransform.anchorMax = new Vector2(1f, 1f);
            _batteryFill.rectTransform.offsetMin = new Vector2(2f, 2f);
            _batteryFill.rectTransform.offsetMax = new Vector2(-2f, -2f);
            _batteryFill.type = Image.Type.Filled;
            _batteryFill.fillMethod = Image.FillMethod.Horizontal;

            _batteryText = MakeText(_hudRoot, "batText", 16, new Color(0.8f, 0.8f, 0.78f), TextAnchor.LowerRight);
            _batteryText.rectTransform.anchorMin = new Vector2(1f, 0f);
            _batteryText.rectTransform.anchorMax = new Vector2(1f, 0f);
            _batteryText.rectTransform.pivot = new Vector2(1f, 0f);
            _batteryText.rectTransform.anchoredPosition = new Vector2(-26f, 220f);
            _batteryText.rectTransform.sizeDelta = new Vector2(200f, 30f);

            // stamina
            var sBg = MakeImage(_hudRoot, "stamBg", new Color(0.08f, 0.09f, 0.10f, 0.55f));
            sBg.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            sBg.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            sBg.rectTransform.pivot = new Vector2(0.5f, 0f);
            sBg.rectTransform.anchoredPosition = new Vector2(0f, 96f);
            sBg.rectTransform.sizeDelta = new Vector2(260f, 8f);

            _staminaFill = MakeImage(sBg.transform, "stamFill", new Color(0.72f, 0.78f, 0.82f, 0.9f));
            _staminaFill.rectTransform.anchorMin = Vector2.zero;
            _staminaFill.rectTransform.anchorMax = new Vector2(1f, 1f);
            _staminaFill.rectTransform.offsetMin = Vector2.zero;
            _staminaFill.rectTransform.offsetMax = Vector2.zero;
            _staminaFill.type = Image.Type.Filled;
            _staminaFill.fillMethod = Image.FillMethod.Horizontal;
        }

        // ------------------------------------------------------------ touch input
        void BuildMobileControls()
        {
            bool mobile = Application.isMobilePlatform;

            var stickRoot = MakeImage(_hudRoot, "joystick", new Color(1f, 1f, 1f, mobile ? 0.10f : 0.06f));
            stickRoot.rectTransform.anchorMin = new Vector2(0f, 0f);
            stickRoot.rectTransform.anchorMax = new Vector2(0f, 0f);
            stickRoot.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            stickRoot.rectTransform.anchoredPosition = new Vector2(170f, 170f);
            stickRoot.rectTransform.sizeDelta = new Vector2(260f, 260f);
            stickRoot.raycastTarget = true;
            stickRoot.sprite = CircleSprite();

            var stickKnob = MakeImage(stickRoot.transform, "knob", new Color(1f, 1f, 1f, mobile ? 0.28f : 0.18f));
            stickKnob.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            stickKnob.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            stickKnob.rectTransform.sizeDelta = new Vector2(110f, 110f);
            stickKnob.raycastTarget = false;
            stickKnob.sprite = CircleSprite();

            var stick = stickRoot.gameObject.AddComponent<VirtualJoystick>();
            stick.Knob = stickKnob.rectTransform;
            stick.Radius = 95f;
            stick.OnChanged = v => _rig?.Input.SetVirtualMove(v);

            // action buttons (right cluster)
            float bx = -110f;
            AddTouchButton("btn_interact", "E", new Vector2(bx - 90f, 150f), new Vector2(120f, 120f),
                new Color(0.92f, 0.92f, 0.86f, 0.22f), () => _rig?.Input.PressInteract());
            AddTouchButton("btn_light", "F", new Vector2(bx - 200f, 235f), new Vector2(96f, 96f),
                new Color(0.95f, 0.85f, 0.45f, 0.20f), () => _rig?.Input.PressFlashlight());
            AddTouchButton("btn_cam", "C", new Vector2(bx - 200f, 70f), new Vector2(96f, 96f),
                new Color(0.55f, 0.80f, 0.90f, 0.18f), () => _rig?.Input.PressCameraMode());
            AddTouchButton("btn_radio", "R", new Vector2(bx - 20f, 250f), new Vector2(84f, 84f),
                new Color(0.70f, 0.75f, 0.72f, 0.18f), () => _rig?.Input.PressRadio());
            AddTouchButton("btn_bag", "I", new Vector2(bx - 20f, 40f), new Vector2(84f, 84f),
                new Color(0.70f, 0.75f, 0.72f, 0.18f), () => _rig?.Input.PressInventory());
            AddTouchButton("btn_pause", "II", new Vector2(-70f, 640f), new Vector2(70f, 70f),
                new Color(0.80f, 0.80f, 0.80f, 0.16f), () => GameManager.Instance?.Pause());

            // sprint / crouch hold buttons
            var sprint = AddTouchButton("btn_sprint", ">>", new Vector2(bx - 320f, 150f), new Vector2(88f, 88f),
                new Color(0.85f, 0.85f, 0.85f, 0.16f), null);
            sprint.OnDown = () => { if (_rig != null) _rig.Input.VirtualSprint = true; };
            sprint.OnUp = () => { if (_rig != null) _rig.Input.VirtualSprint = false; };

            var crouch = AddTouchButton("btn_crouch", "v", new Vector2(bx - 320f, 40f), new Vector2(88f, 88f),
                new Color(0.85f, 0.85f, 0.85f, 0.16f), null);
            crouch.OnDown = () => { if (_rig != null) _rig.Input.VirtualCrouch = true; };
            crouch.OnUp = () => { if (_rig != null) _rig.Input.VirtualCrouch = false; };
        }

        TouchButton AddTouchButton(string name, string label, Vector2 pos, Vector2 size, Color color, System.Action onClick)
        {
            var img = MakeImage(_hudRoot, name, color);
            img.raycastTarget = true;
            img.sprite = CircleSprite();
            var rt = img.rectTransform;
            rt.anchorMin = new Vector2(1f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var txt = MakeText(rt, "label", 24, new Color(1f, 1f, 1f, 0.75f), TextAnchor.MiddleCenter);
            txt.text = label;
            txt.rectTransform.anchorMin = Vector2.zero;
            txt.rectTransform.anchorMax = Vector2.one;
            txt.rectTransform.offsetMin = Vector2.zero;
            txt.rectTransform.offsetMax = Vector2.zero;

            var btn = img.gameObject.AddComponent<TouchButton>();
            btn.OnClick = onClick;
            return btn;
        }

        // -------------------------------------------------------------- main menu
        void BuildMainMenu()
        {
            var bg = MakeImage(_menuRoot, "menuBg", new Color(0.012f, 0.014f, 0.018f, 0.92f));
            bg.raycastTarget = true;
            bg.rectTransform.anchorMin = Vector2.zero;
            bg.rectTransform.anchorMax = Vector2.one;
            bg.rectTransform.offsetMin = Vector2.zero;
            bg.rectTransform.offsetMax = Vector2.zero;

            var title = MakeText(_menuRoot, "title", 78, new Color(0.94f, 0.92f, 0.86f), TextAnchor.MiddleCenter);
            title.text = "THE LAST LIFT";
            title.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            title.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            title.rectTransform.anchoredPosition = new Vector2(0f, -170f);
            title.rectTransform.sizeDelta = new Vector2(1200f, 110f);

            var tagline = MakeText(_menuRoot, "tagline", 26, new Color(0.62f, 0.62f, 0.60f), TextAnchor.MiddleCenter);
            tagline.text = "Some floors were never built.";
            tagline.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            tagline.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            tagline.rectTransform.anchoredPosition = new Vector2(0f, -240f);
            tagline.rectTransform.sizeDelta = new Vector2(1200f, 50f);

            string[] labels = { "menu.continue", "menu.newgame", "menu.chapters", "menu.settings", "menu.extras", "menu.credits", "menu.quit" };
            for (int i = 0; i < labels.Length; i++)
            {
                string key = labels[i];
                var b = AddMenuButton(_menuRoot, Loc.Get(key), new Vector2(0f, 40f - i * 62f), () => OnMenuChoice(key));
                if (key == "menu.continue" && !SaveSystem.Exists(0))
                {
                    var c = b.GetComponentInChildren<Text>();
                    if (c != null) c.color = new Color(0.35f, 0.35f, 0.35f);
                }
            }

            var hint = MakeText(_menuRoot, "hint", 18, new Color(0.42f, 0.42f, 0.40f), TextAnchor.LowerCenter);
            hint.text = "v0.1.0  |  Unity 6 URP  |  Android + Windows";
            hint.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            hint.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            hint.rectTransform.anchoredPosition = new Vector2(0f, 30f);
            hint.rectTransform.sizeDelta = new Vector2(900f, 40f);
        }

        Button AddMenuButton(Transform parent, string label, Vector2 pos, System.Action onClick)
        {
            var img = MakeImage(parent, "btn_" + label, new Color(0.10f, 0.11f, 0.13f, 0.85f));
            img.raycastTarget = true;
            var rt = img.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(360f, 50f);

            var txt = MakeText(rt, "label", 26, new Color(0.90f, 0.90f, 0.86f), TextAnchor.MiddleCenter);
            txt.text = label;
            txt.rectTransform.anchorMin = Vector2.zero;
            txt.rectTransform.anchorMax = Vector2.one;
            txt.rectTransform.offsetMin = Vector2.zero;
            txt.rectTransform.offsetMax = Vector2.zero;

            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() =>
            {
                LastLift.Audio.AudioDirector.Instance?.Play2D("ui_click", 0.5f);
                onClick?.Invoke();
            });
            return btn;
        }

        void OnMenuChoice(string key)
        {
            switch (key)
            {
                case "menu.continue":
                    if (!GameManager.Instance.ContinueGame()) Toast(Loc.Get("menu.nosave"));
                    break;
                case "menu.newgame":
                    GameManager.Instance.StartNewGame();
                    break;
                case "menu.chapters":
                    MenuScreens.Open(MenuScreens.Kind.Chapters);
                    break;
                case "menu.settings":
                    MenuScreens.Open(MenuScreens.Kind.Settings);
                    break;
                case "menu.extras":
                    MenuScreens.Open(MenuScreens.Kind.Extras);
                    break;
                case "menu.credits":
                    MenuScreens.Open(MenuScreens.Kind.Credits);
                    break;
                case "menu.quit":
                    GameManager.Instance.QuitApp();
                    break;
            }
        }

        // ------------------------------------------------------------- pause menu
        void BuildPauseMenu()
        {
            var bg = MakeImage(_pauseRoot, "pauseBg", new Color(0.01f, 0.012f, 0.016f, 0.88f));
            bg.raycastTarget = true;
            bg.rectTransform.anchorMin = Vector2.zero;
            bg.rectTransform.anchorMax = Vector2.one;
            bg.rectTransform.offsetMin = Vector2.zero;
            bg.rectTransform.offsetMax = Vector2.zero;

            var title = MakeText(_pauseRoot, "pauseTitle", 48, new Color(0.90f, 0.90f, 0.86f), TextAnchor.MiddleCenter);
            title.text = "PAUSED";
            title.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            title.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            title.rectTransform.anchoredPosition = new Vector2(0f, 150f);
            title.rectTransform.sizeDelta = new Vector2(800f, 70f);

            AddMenuButton(_pauseRoot, "RESUME", new Vector2(0f, 60f), () => GameManager.Instance.Resume());
            AddMenuButton(_pauseRoot, "SAVE", new Vector2(0f, 0f), () => GameManager.Instance.SaveNow());
            AddMenuButton(_pauseRoot, "QUIT TO MENU", new Vector2(0f, -60f), () => GameManager.Instance.QuitToMenu());
            AddMenuButton(_pauseRoot, "GRAPHICS: NEXT PRESET", new Vector2(0f, -120f), () =>
            {
                GameSettings.Preset = (QualityPreset)(((int)GameSettings.Preset + 1) % 6);
                GameSettings.Save();
                GameSettings.Apply();
                MaterialKit.ClearCache();
                Toast("Quality: " + GameSettings.Preset);
            });
            AddMenuButton(_pauseRoot, "CAMERA: NEXT MODE", new Vector2(0f, -180f), () => _rig?.CamMode.CycleMode());
        }

        // ---------------------------------------------------------------- runtime
        void Update()
        {
            if (_rig == null) return;

            SetBattery(_rig.Flashlight.Battery01);
            SetStamina(_rig.Mover.Stamina / _rig.Mover.StaminaMax);

            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.unscaledDeltaTime;
                if (_toastTimer <= 0f && _toast != null) _toast.text = "";
            }

            if (GameSettings.Camera == CameraMode.Bodycam)
            {
                float t = Time.unscaledTime;
                if (_bodycamGrainA != null) _bodycamGrainA.uvRect = new Rect(t * 0.37f, t * 0.61f, 3f, 3f);
                if (_bodycamGrainB != null) _bodycamGrainB.uvRect = new Rect(-t * 0.23f, -t * 0.41f, 5f, 5f);
                if (_bodycamScan != null) _bodycamScan.uvRect = new Rect(0f, t * 0.03f, 1f, Screen.height / 8f);
                if (_timestamp != null)
                    _timestamp.text = "REC " + System.DateTime.UtcNow.ToString("HH:mm:ss") + "  //  CAM-07  FL47";
            }

            var lift = LastLift.World.ElevatorController.Instance;
            if (lift != null && _sensorMini != null)
            {
                _sensorMini.text = string.Format("FLOOR {0}\nPERSONS {1}  HEART {2}\nWEIGHT {3} KG",
                    lift.CurrentFloor < 0 ? "B" + (-lift.CurrentFloor) : lift.CurrentFloor.ToString(),
                    lift.VisiblePersons, lift.Heartbeats, Mathf.RoundToInt(lift.WeightKg));
            }

            // R = radio (static sweep), I = evidence inventory — both were
            // pressing into queues nothing ever read; wire them here.
            if (_rig.Input.RadioPressed)
            {
                LastLift.Audio.AudioDirector.Instance?.PlayAt("radio_static",
                    _rig.transform.position, 0.55f, Random.Range(0.96f, 1.05f));
                SetSubtitle(Loc.Get("ui.radio_on"));
            }
            if (_rig.Input.InventoryPressed)
            {
                var d = GameManager.Instance != null ? GameManager.Instance.Data : null;
                int ev = d != null && d.evidence != null ? d.evidence.Count : 0;
                Toast(string.Format(Loc.Get("ui.inventory"), ev));
            }

            if (GameManager.Instance != null && GameManager.Instance.State == GameState.Playing && _rig.Input.PausePressed)
                GameManager.Instance.Pause();
        }

        // ------------------------------------------------------------------- API
        public void ApplyCameraMode(CameraMode mode)
        {
            if (_bodycamRoot != null) _bodycamRoot.gameObject.SetActive(mode == CameraMode.Bodycam);
            if (_letterboxTop != null)
            {
                float h = mode == CameraMode.Cinematic ? 62f : 0f;
                _letterboxTop.sizeDelta = new Vector2(0f, h);
                _letterboxBottom.sizeDelta = new Vector2(0f, h);
                _letterboxTop.gameObject.SetActive(h > 0f);
                _letterboxBottom.gameObject.SetActive(h > 0f);
            }
        }

        public void SetPrompt(string text)
        {
            if (_prompt != null) _prompt.text = string.IsNullOrEmpty(text) ? "" : "[ E ] " + text;
        }

        public void Toast(string text, float seconds = 3.0f)
        {
            if (_toast == null) return;
            _toast.text = text;
            _toastTimer = seconds;
        }

        public void SetSubtitle(string text)
        {
            if (_subtitle == null) return;
            _subtitle.text = text ?? "";
        }

        public void SetBattery(float t)
        {
            if (_batteryFill != null) _batteryFill.fillAmount = Mathf.Clamp01(t);
            if (_batteryText != null) _batteryText.text = "BATTERY " + Mathf.RoundToInt(Mathf.Clamp01(t) * 100f) + "%";
        }

        public void SetStamina(float t)
        {
            if (_staminaFill != null) _staminaFill.fillAmount = Mathf.Clamp01(t);
        }

        public void ShowMainMenu(bool show)
        {
            if (_menuRoot != null) _menuRoot.gameObject.SetActive(show);
            if (_hudRoot != null) _hudRoot.gameObject.SetActive(!show);
        }

        public void HideMainMenu() { ShowMainMenu(false); }

        public void ShowPauseMenu(bool show)
        {
            if (_pauseRoot != null) _pauseRoot.gameObject.SetActive(show);
        }
    }
}
