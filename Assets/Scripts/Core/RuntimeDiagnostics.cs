using System.Collections.Generic;
using UnityEngine;

namespace PhoenixDynasty.Core
{
    /// <summary>
    /// Draws runtime errors and the frame rate straight onto the screen.
    ///
    /// This exists because the build is tested on a phone with no console attached:
    /// if a script throws while the world is being generated, the player sees a
    /// black screen and nothing else. With this in place a screenshot is enough to
    /// report the exact exception.
    ///
    /// Silent when the game runs clean, and folded away after a few seconds.
    /// </summary>
    public class RuntimeDiagnostics : MonoBehaviour
    {
        struct Entry
        {
            public string Text;
            public float Time;
            public bool Error;
            public bool Important;
        }

        const int MaxEntries = 8;
        const float ShowForSeconds = 12f;
        const float ShowStageSeconds = 8f;

        static readonly List<Entry> Entries = new List<Entry>();
        static bool _hooked;

        float _fps = 60f;
        float _smoothedDt = 0.016f;
        GUIStyle _style;

        void Awake()
        {
            if (_hooked) return;
            _hooked = true;
            Application.logMessageReceived += OnLog;
        }

        void OnDestroy()
        {
            if (!_hooked) return;
            _hooked = false;
            Application.logMessageReceived -= OnLog;
        }

        /// <summary>Called by setup code so the screen shows which stage it reached.</summary>
        public static void Log(string text, bool error = false)
        {
            Entries.Add(new Entry
            {
                Text = (error ? "x " : "> ") + text,
                Time = Time.unscaledTime,
                Error = error,
                Important = true
            });
            while (Entries.Count > MaxEntries) Entries.RemoveAt(0);
        }

        static void OnLog(string condition, string stackTrace, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Warning)
                return;

            // One line per error: the exception type and message are enough to act on.
            string text = type == LogType.Warning ? "! " + condition : "x " + condition;
            if (text.Length > 220) text = text.Substring(0, 220) + "...";

            for (int i = 0; i < Entries.Count; i++)
            {
                if (Entries[i].Text == text)
                {
                    Entry e = Entries[i];
                    e.Time = Time.unscaledTime;
                    Entries[i] = e;
                    return;
                }
            }

            Entries.Add(new Entry { Text = text, Time = Time.unscaledTime, Error = type != LogType.Warning });
            while (Entries.Count > MaxEntries) Entries.RemoveAt(0);
        }

        void Update()
        {
            _smoothedDt = Mathf.Lerp(_smoothedDt, Time.unscaledDeltaTime, 0.1f);
            _fps = 1f / Mathf.Max(0.0001f, _smoothedDt);
        }

        void OnGUI()
        {
            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.label)
                {
                    fontSize = Mathf.Max(9, Screen.height / 46),
                    wordWrap = true,
                    richText = false
                };
                _style.normal.textColor = Color.white;
            }

            // Errors and setup lines stay until the app is restarted; warnings and
            // Unity's own log spam fade out, so a clean run leaves a clean screen.
            var live = new List<Entry>();
            for (int i = 0; i < Entries.Count; i++)
            {
                bool recent = Time.unscaledTime - Entries[i].Time <
                              (Entries[i].Important ? ShowStageSeconds : ShowForSeconds);
                if (Entries[i].Error || recent) live.Add(Entries[i]);
            }

            if (live.Count == 0) return;

            float lineH = _style.fontSize * 1.35f;
            float boxW = Screen.width * 0.86f;
            float boxH = lineH * (live.Count + 1) + 12f;
            var rect = new Rect(8f, 8f, boxW, boxH);

            Color old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.72f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = old;

            float y = rect.y + 6f;
            for (int i = 0; i < live.Count; i++)
            {
                _style.normal.textColor = live[i].Error
                    ? new Color(1f, 0.45f, 0.35f)
                    : new Color(1f, 0.85f, 0.35f);
                GUI.Label(new Rect(rect.x + 8f, y, boxW - 16f, lineH), live[i].Text, _style);
                y += lineH;
            }

            _style.normal.textColor = new Color(0.75f, 0.85f, 0.95f);
            GUI.Label(new Rect(rect.x + 8f, y, boxW - 16f, lineH),
                      "fps " + Mathf.RoundToInt(_fps) + "   " + SystemInfo.graphicsDeviceType, _style);
        }
    }
}
