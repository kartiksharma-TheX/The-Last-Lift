using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Apex.Core;
using Apex.Gameplay;

namespace Apex.UI
{
    /// <summary>
    /// Career chapter screen: builds event buttons from the chapter JSON in
    /// Resources. Tapping an event loads its race scene with that config.
    /// Completed events show a checkmark from the save file.
    /// </summary>
    public class CareerUIController : MonoBehaviour
    {
        private Transform _listParent;
        private Button _backButton;
        private Text _title;

        [System.Serializable] private class ChapterFile { public int chapter; public string title; public EventRow[] events; }
        [System.Serializable]
        private class EventRow
        {
            public string eventId, name, trackId, layout, mode;
            public int laps, aiCount, difficulty;
        }

        public void Wire(Transform listParent, Button backButton, Text title)
        {
            _listParent = listParent;
            _backButton = backButton;
            _title = title;
        }

        private void Start()
        {
            if (_backButton != null)
                _backButton.onClick.AddListener(() => UIManager.Instance?.Back());
            Rebuild();
        }

        private void OnEnable() => Rebuild();

        public void Rebuild()
        {
            if (_listParent == null) return;
            foreach (Transform child in _listParent) Destroy(child.gameObject);

            var json = Resources.Load<TextAsset>("JSON/career_chapter1");
            if (json == null)
            {
                UiFactory.MkText(_listParent, "Empty", "No career data. Run APEX > Import Data.", 36, UiFactory.TextDim);
                return;
            }
            var chapter = JsonUtility.FromJson<ChapterFile>(json.text);
            if (_title != null) _title.text = $"CHAPTER {chapter.chapter} — {chapter.title.ToUpper()}";

            var completed = new HashSet<string>(SaveSystem.Data.Career.CompletedEventIds);
            foreach (var e in chapter.events)
            {
                string path = $"Races/{e.eventId}";
                bool done = completed.Contains(e.eventId);
                string label = $"{(done ? "[X] " : "")}{e.name}  •  {e.mode}  •  D{e.difficulty}";
                var btn = UiFactory.MkButton(_listParent, $"Evt_{e.eventId}", label, null, 32);
                UiFactory.FitHeight(btn.GetComponent<RectTransform>(), 110f);
                btn.onClick.AddListener(() =>
                {
                    var cfg = Resources.Load<Racing.RaceConfig>(path);
                    if (cfg == null) return;
                    Audio.AudioManager.Instance?.UiClick();
                    RaceSelection.Select(path);
                    GameManager.Instance?.GoToRace(cfg.TrackScene);
                });
            }
        }
    }
}
