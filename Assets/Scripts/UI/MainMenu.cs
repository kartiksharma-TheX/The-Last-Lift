using PhoenixDynasty.Audio;
using PhoenixDynasty.Core;
using PhoenixDynasty.World;
using UnityEngine;
using UnityEngine.UI;

namespace PhoenixDynasty.UI
{
    /// <summary>
    /// Title screen: the world is already generated behind it, the countdown is
    /// held until the player presses PLAY. Settings persist through PlayerPrefs.
    /// </summary>
    public class MainMenu : MonoBehaviour
    {
        const string KeyAuto = "pd.autoAccelerate";
        const string KeySound = "pd.sound";
        const string KeyQuality = "pd.quality";

        RaceDirector _race;
        TouchControls _controls;
        ProceduralAudio _audio;

        GameObject _root;
        GameObject _settings;
        float _shownAt;
        bool _played;

        Text _autoLabel;
        Text _soundLabel;
        Text _qualityLabel;

        public void Build(RaceDirector race, TouchControls controls, ProceduralAudio audio)
        {
            _race = race;
            _controls = controls;
            _audio = audio;

            if (_race != null) _race.Holding = true;

            var canvasGo = new GameObject("MenuCanvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);

            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 300;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();

            _root = canvasGo;

            // Tapping anywhere starts the race too: a menu that cannot be dismissed
            // must never be the reason the car will not move.
            var dim = Dim(canvasGo.transform, new Color(0.02f, 0.02f, 0.03f, 0.55f));
            var dimButton = dim.AddComponent<Button>();
            dimButton.targetGraphic = dim.GetComponent<Image>();
            dimButton.onClick.AddListener(() =>
            {
                if (_settings != null && _settings.activeSelf) return;
                Play();
            });

            _shownAt = Time.unscaledTime;

            Label(canvasGo.transform, "PHOENIX DYNASTY", 104, new Color(1f, 0.62f, 0.24f),
                  new Vector2(0.5f, 1f), new Vector2(0f, -170f), TextAnchor.MiddleCenter, 1400f);
            Label(canvasGo.transform, "RACING ONLINE  ·  COMING SOON", 34,
                  new Color(1f, 0.86f, 0.70f, 0.9f),
                  new Vector2(0.5f, 1f), new Vector2(0f, -258f), TextAnchor.MiddleCenter, 1400f);

            Button(canvasGo.transform, "PLAY", new Vector2(0f, 40f), new Vector2(460f, 108f),
                   new Color(0.95f, 0.42f, 0.12f, 0.95f), Play);
            Button(canvasGo.transform, "SETTINGS", new Vector2(0f, -90f), new Vector2(460f, 96f),
                   new Color(1f, 1f, 1f, 0.16f), ShowSettings);
            Button(canvasGo.transform, "GARAGE  ·  SOON", new Vector2(0f, -210f), new Vector2(460f, 88f),
                   new Color(1f, 1f, 1f, 0.08f), null);

            Label(canvasGo.transform, "3 laps  ·  4 cars  ·  drift to refill nitro", 26,
                  new Color(1f, 1f, 1f, 0.55f), new Vector2(0.5f, 0f), new Vector2(0f, 70f),
                  TextAnchor.MiddleCenter, 1200f);

            BuildSettings(canvasGo.transform);
            ApplySavedSettings();
            _settings.SetActive(false);
        }

        void BuildSettings(Transform parent)
        {
            _settings = new GameObject("SettingsPanel", typeof(RectTransform));
            _settings.transform.SetParent(parent, false);

            var rect = _settings.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(900f, 620f);

            var bg = _settings.AddComponent<Image>();
            bg.color = new Color(0.06f, 0.07f, 0.09f, 0.97f);
            bg.raycastTarget = true;

            Label(_settings.transform, "SETTINGS", 58, new Color(1f, 0.72f, 0.36f),
                  new Vector2(0.5f, 1f), new Vector2(0f, -70f), TextAnchor.MiddleCenter, 800f);

            _autoLabel = Button(_settings.transform, "", new Vector2(0f, 90f), new Vector2(700f, 84f),
                                new Color(1f, 1f, 1f, 0.12f), ToggleAuto);
            _soundLabel = Button(_settings.transform, "", new Vector2(0f, -10f), new Vector2(700f, 84f),
                                 new Color(1f, 1f, 1f, 0.12f), ToggleSound);
            _qualityLabel = Button(_settings.transform, "", new Vector2(0f, -110f), new Vector2(700f, 84f),
                                   new Color(1f, 1f, 1f, 0.12f), ToggleQuality);

            Button(_settings.transform, "BACK", new Vector2(0f, -220f), new Vector2(300f, 84f),
                   new Color(0.95f, 0.42f, 0.12f, 0.9f), () => _settings.SetActive(false));
        }

        void Update()
        {
            // Safety net: if nothing on this screen responds for 12 s, start anyway.
            if (!_played && Time.unscaledTime - _shownAt > 12f) Play();
        }

        void Play()
        {
            if (_played) return;
            _played = true;
            if (_root != null) _root.SetActive(false);
            if (_race != null) _race.Holding = false;
        }

        void ShowSettings()
        {
            RefreshSettingsLabels();
            _settings.SetActive(true);
        }

        void ToggleAuto()
        {
            bool on = PlayerPrefs.GetInt(KeyAuto, 1) == 1;
            PlayerPrefs.SetInt(KeyAuto, on ? 0 : 1);
            PlayerPrefs.Save();
            if (_controls != null) _controls.AutoAccelerate = !on;
            RefreshSettingsLabels();
        }

        void ToggleSound()
        {
            bool on = PlayerPrefs.GetInt(KeySound, 1) == 1;
            PlayerPrefs.SetInt(KeySound, on ? 0 : 1);
            PlayerPrefs.Save();
            AudioListener.volume = on ? 0f : 1f;
            RefreshSettingsLabels();
        }

        void ToggleQuality()
        {
            int step = PlayerPrefs.GetInt(KeyQuality, 1);      // 1 = high
            step = step == 1 ? 0 : 1;
            PlayerPrefs.SetInt(KeyQuality, step);
            PlayerPrefs.Save();
            QualitySettings.SetQualityLevel(step, true);
            RefreshSettingsLabels();
        }

        void ApplySavedSettings()
        {
            if (_controls != null) _controls.AutoAccelerate = PlayerPrefs.GetInt(KeyAuto, 1) == 1;
            AudioListener.volume = PlayerPrefs.GetInt(KeySound, 1) == 1 ? 1f : 0f;
            QualitySettings.SetQualityLevel(PlayerPrefs.GetInt(KeyQuality, 1), true);
            RefreshSettingsLabels();
        }

        void RefreshSettingsLabels()
        {
            if (_autoLabel != null)
                _autoLabel.text = "AUTO ACCELERATE      " +
                                  (PlayerPrefs.GetInt(KeyAuto, 1) == 1 ? "ON" : "OFF");
            if (_soundLabel != null)
                _soundLabel.text = "SOUND                        " +
                                   (PlayerPrefs.GetInt(KeySound, 1) == 1 ? "ON" : "OFF");
            if (_qualityLabel != null)
                _qualityLabel.text = "GRAPHICS                     " +
                                     (PlayerPrefs.GetInt(KeyQuality, 1) == 1 ? "HIGH" : "LOW");
        }

        // ------------------------------------------------------------------ widgets

        static GameObject Dim(Transform parent, Color color)
        {
            var go = new GameObject("Dim", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var image = go.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = true;
            return go;
        }

        static Text Label(Transform parent, string text, int size, Color color, Vector2 anchor,
                          Vector2 position, TextAnchor align, float width)
        {
            var go = new GameObject("Label", typeof(RectTransform));
            go.transform.SetParent(parent, false);

            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(width, size * 1.6f);

            var label = go.AddComponent<Text>();
            label.font = Hud.DefaultFont;
            label.text = text;
            label.fontSize = size;
            label.alignment = align;
            label.color = color;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;

            return label;
        }

        static Text Button(Transform parent, string text, Vector2 position, Vector2 size,
                           Color color, System.Action onClick)
        {
            var go = new GameObject("Button", typeof(RectTransform));
            go.transform.SetParent(parent, false);

            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            var image = go.AddComponent<Image>();
            image.color = color;

            if (onClick != null)
            {
                var button = go.AddComponent<Button>();
                button.targetGraphic = image;
                button.onClick.AddListener(() => onClick());
            }

            var label = Label(go.transform, text, Mathf.RoundToInt(size.y * 0.42f), Color.white,
                              new Vector2(0.5f, 0.5f), Vector2.zero, TextAnchor.MiddleCenter, size.x);
            var labelRect = label.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            labelRect.sizeDelta = Vector2.zero;

            return label;
        }
    }
}
