using UnityEngine;
using UnityEngine.UI;
using LastLift.UI;

namespace LastLift.World
{
    /// <summary>Seven-segment style floor readout above the door, plus arrow direction.</summary>
    public class FloorIndicator : MonoBehaviour
    {
        Text _text;
        Canvas _canvas;
        int _floor = 47;
        int _target = 47;
        float _blinkTimer;

        public void Setup(Transform parent, Vector3 localPos)
        {
            var go = new GameObject("FloorIndicator");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            // Identity: the panel must face the cabin interior (-Z), i.e. readable
            // from the player's side. A 180° yaw showed its mirrored backside.
            go.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);
            go.transform.localScale = Vector3.one * 0.0016f;

            _canvas = go.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.WorldSpace;
            var rt = go.GetComponent<RectTransform>();
            if (rt == null) rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(320f, 96f);

            var bg = new GameObject("bg");
            bg.transform.SetParent(go.transform, false);
            var bgImg = bg.AddComponent<Image>();
            bgImg.color = new Color(0.02f, 0.02f, 0.02f, 0.92f);
            var bgRt = bg.GetComponent<RectTransform>();
            bgRt.sizeDelta = new Vector2(320f, 96f);

            var textGo = new GameObject("digits");
            textGo.transform.SetParent(go.transform, false);
            _text = textGo.AddComponent<Text>();
            _text.font = FontKit.Get();
            _text.fontSize = 74;
            _text.alignment = TextAnchor.MiddleCenter;
            _text.color = new Color(0.95f, 0.62f, 0.18f);
            _text.text = "47";
            var tRt = textGo.GetComponent<RectTransform>();
            tRt.sizeDelta = new Vector2(320f, 96f);
        }

        public void SetFloor(int floor)
        {
            _floor = floor;
            if (_text != null) _text.text = floor < 0 ? "B" + (-floor) : floor.ToString("00");
        }

        public void SetTarget(int floor) { _target = floor; }

        public void SetColor(Color c) { if (_text != null) _text.color = c; }

        void Update()
        {
            if (_text == null) return;
            _blinkTimer += Time.deltaTime;
            if (_floor != _target && _blinkTimer > 0.4f)
            {
                _blinkTimer = 0f;
                _text.enabled = !_text.enabled;
            }
            else if (_floor == _target)
            {
                _text.enabled = true;
            }
        }
    }
}
