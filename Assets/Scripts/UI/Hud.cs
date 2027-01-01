using UnityEngine;
using UnityEngine.UI;

namespace PhoenixDynasty.UI
{
    /// <summary>
    /// Race HUD built entirely in code: speed, nitro bar, lap counter, position,
    /// timers and the countdown. No prefabs, no font assets, nothing to import.
    /// </summary>
    public class Hud : MonoBehaviour
    {
        Text _speedText;
        Text _unitText;
        Text _lapText;
        Text _posText;
        Text _timeText;
        Text _countdownText;
        Text _statusText;
        Image _nitroFill;
        Text _nitroText;
        Image _nitroBack;

        static Font _font;

        public static Font DefaultFont
        {
            get
            {
                if (_font != null) return _font;
                try { _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { }
                if (_font == null) { try { _font = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { } }
                if (_font == null) _font = Font.CreateDynamicFontFromOSFont("Arial", 32);
                return _font;
            }
        }

        public void Build()
        {
            var canvasGo = new GameObject("HUDCanvas");
            canvasGo.transform.SetParent(transform, false);

            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();

            var root = canvasGo.transform;

            _lapText = MakeText(root, "LapText", "LAP 1/3", new Vector2(0f, 1f), new Vector2(30f, -34f),
                                new Vector2(340f, 44f), 30, TextAnchor.UpperLeft, new Color(1f, 0.94f, 0.85f));

            _posText = MakeText(root, "PosText", "1st", new Vector2(1f, 1f), new Vector2(-30f, -34f),
                                new Vector2(240f, 52f), 40, TextAnchor.UpperRight, new Color(1f, 0.85f, 0.55f));

            _speedText = MakeText(root, "SpeedText", "0", new Vector2(0.5f, 0f), new Vector2(0f, 96f),
                                  new Vector2(420f, 110f), 86, TextAnchor.LowerCenter, Color.white);

            _unitText = MakeText(root, "UnitText", "KM/H", new Vector2(0.5f, 0f), new Vector2(0f, 58f),
                                 new Vector2(300f, 40f), 26, TextAnchor.LowerCenter, new Color(1f, 0.72f, 0.42f));

            _timeText = MakeText(root, "TimeText", "0:00.00", new Vector2(0.5f, 1f), new Vector2(0f, -34f),
                                 new Vector2(420f, 40f), 28, TextAnchor.UpperCenter, new Color(1f, 0.94f, 0.85f));

            _countdownText = MakeText(root, "Countdown", "", new Vector2(0.5f, 0.5f), new Vector2(0f, 40f),
                                      new Vector2(700f, 260f), 150, TextAnchor.MiddleCenter, new Color(1f, 0.86f, 0.55f));

            _statusText = MakeText(root, "Status", "", new Vector2(0.5f, 0.5f), new Vector2(0f, -60f),
                                   new Vector2(900f, 220f), 46, TextAnchor.MiddleCenter, Color.white);

            // nitro bar
            var nitroBackGo = new GameObject("NitroBack");
            nitroBackGo.transform.SetParent(root, false);
            _nitroBack = nitroBackGo.AddComponent<Image>();
            _nitroBack.sprite = null;
            _nitroBack.color = new Color(0f, 0f, 0f, 0.35f);
            var backRect = nitroBackGo.GetComponent<RectTransform>();
            backRect.anchorMin = new Vector2(0f, 0f);
            backRect.anchorMax = new Vector2(0f, 0f);
            backRect.pivot = new Vector2(0f, 0f);
            backRect.anchoredPosition = new Vector2(30f, 30f);
            backRect.sizeDelta = new Vector2(330f, 30f);

            var nitroFillGo = new GameObject("NitroFill");
            nitroFillGo.transform.SetParent(nitroBackGo.transform, false);
            _nitroFill = nitroFillGo.AddComponent<Image>();
            _nitroFill.color = new Color(0.25f, 0.85f, 1f, 0.95f);
            var fillRect = nitroFillGo.GetComponent<RectTransform>();
            fillRect.anchorMin = new Vector2(0f, 0f);
            fillRect.anchorMax = new Vector2(1f, 1f);
            fillRect.pivot = new Vector2(0f, 0.5f);
            fillRect.offsetMin = new Vector2(3f, 3f);
            fillRect.offsetMax = new Vector2(-3f, -3f);
            _nitroFill.type = Image.Type.Filled;
            _nitroFill.fillMethod = Image.FillMethod.Horizontal;
            _nitroFill.fillAmount = 0.5f;

            var nitroLabel = MakeText(nitroBackGo.transform, "NitroLabel", "NITRO", new Vector2(0f, 0f),
                                      new Vector2(4f, 34f), new Vector2(200f, 26f), 18, TextAnchor.LowerLeft,
                                      new Color(0.75f, 0.95f, 1f));
            if (nitroLabel != null) nitroLabel.transform.SetParent(root, false);

            // numeric readout: how much is left, and whether it is filling or burning
            _nitroText = MakeText(root, "NitroValue", "NITRO  55%", new Vector2(0f, 0f),
                                  new Vector2(30f, 66f), new Vector2(360f, 30f), 24,
                                  TextAnchor.LowerLeft, new Color(0.7f, 0.95f, 1f));
        }

        Text MakeText(Transform parent, string name, string content, Vector2 anchor, Vector2 position,
                      Vector2 size, int fontSize, TextAnchor anchorMode, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);

            var text = go.AddComponent<Text>();
            text.font = DefaultFont;
            text.text = content;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = anchorMode;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;

            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.75f);
            outline.effectDistance = new Vector2(2f, -2f);

            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            return text;
        }

        public void SetState(float speedKph, float nitro, int lap, int totalLaps, int position,
                             float raceTime, float lapTime, float bestLap, int countdown,
                             bool finished, bool boosting, bool drifting)
        {
            if (_speedText != null)
            {
                _speedText.text = Mathf.RoundToInt(speedKph).ToString();
                _speedText.color = boosting
                    ? Color.Lerp(Color.white, new Color(0.4f, 0.9f, 1f), 0.7f)
                    : Color.white;
            }

            if (_nitroText != null)
            {
                int pct = Mathf.RoundToInt(Mathf.Clamp01(nitro) * 100f);
                if (boosting) _nitroText.text = "NITRO  " + pct + "%   BOOSTING";
                else if (pct < 8) _nitroText.text = "NITRO  " + pct + "%   EMPTY";
                else _nitroText.text = "NITRO  " + pct + "%";

                _nitroText.color = boosting ? new Color(1f, 0.75f, 0.35f)
                                 : pct < 8 ? new Color(1f, 0.5f, 0.45f)
                                 : new Color(0.7f, 0.95f, 1f);
            }

            if (_nitroFill != null && _nitroFill.fillAmount < Mathf.Clamp01(nitro))
                _nitroFill.color = new Color(0.45f, 1f, 0.6f, 0.95f);   // refilling
            else if (_nitroFill != null)
                _nitroFill.color = new Color(0.25f, 0.85f, 1f, 0.95f);

            if (_unitText != null)
                _unitText.color = drifting ? new Color(1f, 0.55f, 0.2f) : new Color(1f, 0.72f, 0.42f);

            if (_lapText != null)
                _lapText.text = "LAP " + Mathf.Clamp(lap, 1, totalLaps) + "/" + totalLaps;

            if (_posText != null)
                _posText.text = Ordinal(position);

            if (_timeText != null)
            {
                string best = bestLap > 0f ? "   BEST " + Format(bestLap) : "";
                _timeText.text = Format(raceTime) + best;
            }

            if (_nitroFill != null)
            {
                _nitroFill.fillAmount = Mathf.Clamp01(nitro);
                _nitroFill.color = nitro < 0.15f
                    ? new Color(0.9f, 0.35f, 0.2f, 0.95f)
                    : new Color(0.25f, 0.85f, 1f, 0.95f);
            }

            if (_countdownText != null)
            {
                if (countdown > 0) _countdownText.text = countdown.ToString();
                else if (raceTime < 1.2f && !finished) _countdownText.text = "GO";
                else _countdownText.text = "";
            }

            if (_statusText != null)
            {
                if (finished)
                    _statusText.text = "FINISHED  -  tap to race again";
                else if (drifting)
                    _statusText.text = "DRIFT  +NITRO";
                else
                    _statusText.text = "";
            }
        }

        public static string Format(float seconds)
        {
            if (seconds < 0f) seconds = 0f;
            int minutes = Mathf.FloorToInt(seconds / 60f);
            float rest = seconds - minutes * 60f;
            return minutes + ":" + rest.ToString("00.00");
        }

        static string Ordinal(int n)
        {
            if (n <= 0) return "-";
            string suffix = "th";
            if (n % 100 < 11 || n % 100 > 13)
            {
                switch (n % 10)
                {
                    case 1: suffix = "st"; break;
                    case 2: suffix = "nd"; break;
                    case 3: suffix = "rd"; break;
                }
            }
            return n + suffix;
        }
    }
}
