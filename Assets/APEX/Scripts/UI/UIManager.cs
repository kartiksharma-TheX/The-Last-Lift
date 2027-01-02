using System.Collections.Generic;
using UnityEngine;
using Apex.Core;

namespace Apex.UI
{
    /// <summary>
    /// Screen stack + modal layer + toasts. Screens register by id; navigation
    /// is explicit Show/Hide/Back — every button in the game routes through
    /// here or a screen controller, never to a dead end.
    /// </summary>
    public class UIManager : Singleton<UIManager>
    {
        [SerializeField] private List<ScreenEntry> _screens = new List<ScreenEntry>();
        [SerializeField] private GameObject _modalBlocker;

        [System.Serializable]
        public class ScreenEntry
        {
            public string Id;
            public GameObject Root;
            public bool IsModal;
        }

        private readonly Dictionary<string, ScreenEntry> _byId = new Dictionary<string, ScreenEntry>();
        private readonly Stack<string> _history = new Stack<string>();
        private string _current;

        [Header("Transitions (#21)")]
        [SerializeField] private float _fadeDuration = 0.25f;
        private readonly Dictionary<string, UnityEngine.UI.Graphic[]> _graphicsCache =
            new Dictionary<string, UnityEngine.UI.Graphic[]>();

        public string Current => _current;
        public event System.Action<string> ToastRequested;

        protected override void OnSingletonAwake()
        {
            _byId.Clear();
            foreach (var s in _screens)
            {
                if (s == null || string.IsNullOrEmpty(s.Id) || s.Root == null) continue;
                _byId[s.Id] = s;
                s.Root.SetActive(false);
            }
            if (_modalBlocker != null) _modalBlocker.SetActive(false);
        }

        /// <summary>Runtime/builder screen registration.</summary>
        public void RegisterScreen(string id, GameObject root, bool isModal = false)
        {
            if (string.IsNullOrEmpty(id) || root == null) return;
            var entry = new ScreenEntry { Id = id, Root = root, IsModal = isModal };
            _byId[id] = entry;
            if (!_screens.Exists(s => s.Id == id)) _screens.Add(entry);
            root.SetActive(false);
        }

        public void Show(string id, bool remember = true)
        {
            if (!_byId.TryGetValue(id, out var entry))
            {
                Debug.LogError($"[APEX] Unknown screen '{id}'.");
                return;
            }
            if (!entry.IsModal)
            {
                if (!string.IsNullOrEmpty(_current) && _byId.TryGetValue(_current, out var cur))
                    cur.Root.SetActive(false);
                if (remember && !string.IsNullOrEmpty(_current)) _history.Push(_current);
                _current = id;
            }
            entry.Root.SetActive(true);
            if (_modalBlocker != null && entry.IsModal) _modalBlocker.SetActive(true);
            FadeIn(id);
            EventBus.Publish(new ScreenEvent { ScreenId = id, Shown = true });
        }

        public void Hide(string id)
        {
            if (_byId.TryGetValue(id, out var entry))
            {
                entry.Root.SetActive(false);
                if (_modalBlocker != null && entry.IsModal) _modalBlocker.SetActive(false);
                EventBus.Publish(new ScreenEvent { ScreenId = id, Shown = false });
            }
        }

        public void Back()
        {
            if (_history.Count == 0) return;
            Audio.AudioManager.Instance?.UiBack();
            string prev = _history.Pop();
            if (!string.IsNullOrEmpty(_current) && _byId.TryGetValue(_current, out var cur))
                cur.Root.SetActive(false);
            _current = prev;
            _byId[prev].Root.SetActive(true);
            EventBus.Publish(new ScreenEvent { ScreenId = prev, Shown = true });
        }

        public void Toast(string message) => ToastRequested?.Invoke(message);

        /// <summary>
        /// Fade-in transition: snapshot each graphic's alpha, start at 0,
        /// tween back. Missing CanvasGroups tolerated; modal or not, same path.
        /// </summary>
        public void FadeIn(string id)
        {
            if (!_byId.TryGetValue(id, out var entry) || entry.Root == null) return;
            if (!Application.isPlaying || _fadeDuration <= 0f) return;
            if (!_graphicsCache.TryGetValue(id, out var graphics))
            {
                graphics = entry.Root.GetComponentsInChildren<UnityEngine.UI.Graphic>(true);
                _graphicsCache[id] = graphics;
            }
            StopAllCoroutines();
            StartCoroutine(FadeRoutine(graphics));
        }

        private System.Collections.IEnumerator FadeRoutine(UnityEngine.UI.Graphic[] graphics)
        {
            var targets = new float[graphics.Length];
            for (int i = 0; i < graphics.Length; i++)
            {
                var g = graphics[i];
                if (g == null) continue;
                targets[i] = g.color.a;
                var c = g.color;
                c.a = 0f;
                g.color = c;
            }
            float t = 0f;
            while (t < _fadeDuration)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / _fadeDuration);
                for (int i = 0; i < graphics.Length; i++)
                {
                    var g = graphics[i];
                    if (g == null) continue;
                    var c = g.color;
                    c.a = targets[i] * k;
                    g.color = c;
                }
                yield return null;
            }
            for (int i = 0; i < graphics.Length; i++)
            {
                var g = graphics[i];
                if (g == null) continue;
                var c = g.color;
                c.a = targets[i];
                g.color = c;
            }
        }

        public bool IsShown(string id)
            => _byId.TryGetValue(id, out var e) && e.Root.activeSelf;
    }
}
