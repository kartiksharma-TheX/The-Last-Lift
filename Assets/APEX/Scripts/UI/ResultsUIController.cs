using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Apex.Core;

namespace Apex.UI
{
    /// <summary>
    /// Race results: position, time, payout. Retry / menu / garage all work.
    /// </summary>
    public class ResultsUIController : MonoBehaviour
    {
        private GameObject _root;
        private Text _title;
        private Text _lines;
        private Button _retry;
        private Button _menu;
        private Button _garage;
        private int _lastCredits;
        private int _lastXp;

        public void Wire(GameObject root, Text title, Text lines,
            Button retry, Button menu, Button garage)
        {
            _root = root;
            _title = title;
            _lines = lines;
            _retry = retry;
            _menu = menu;
            _garage = garage;
            if (_root != null) _root.SetActive(false);
        }

        private void Start()
        {
            // Bind at runtime: listeners added in edit mode do not serialize.
            if (_retry != null) _retry.onClick.AddListener(() =>
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            });
            if (_menu != null) _menu.onClick.AddListener(() => GameManager.Instance?.QuitToMenu());
            if (_garage != null) _garage.onClick.AddListener(() =>
            {
                Time.timeScale = 1f;
                GameManager.Instance?.GoToGarage();
            });
        }

        private void OnEnable()
        {
            EventBus.Subscribe<RaceFinishedEvent>(OnFinished);
            EventBus.Subscribe<RewardEvent>(OnReward);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<RaceFinishedEvent>(OnFinished);
            EventBus.Unsubscribe<RewardEvent>(OnReward);
        }

        private void OnReward(RewardEvent e)
        {
            _lastCredits = e.Credits;
            _lastXp = e.Xp;
        }

        private void OnFinished(RaceFinishedEvent e)
        {
            if (_root == null) return;
            int playerPos = 0;
            float playerTime = -1f;
            for (int i = 0; i < e.Order.Length; i++)
                if (e.Order[i] == 0)
                {
                    playerPos = i + 1;
                    if (e.Times != null && i < e.Times.Length) playerTime = e.Times[i];
                    break;
                }
            if (_title != null)
            {
                _title.text = e.PlayerWon ? "VICTORY!" : $"P{playerPos} — FINISHED";
                _title.color = e.PlayerWon ? new Color(1f, 0.85f, 0.3f) : UiFactory.TextWhite;
            }
            if (_lines != null)
                _lines.text = $"Position: P{playerPos} / {e.Order.Length}\n" +
                              $"Time: {HUDController.FormatTime(playerTime)}\n" +
                              $"Reward: +{_lastCredits:N0} CR  •  +{_lastXp} XP";
            _root.SetActive(true);
        }
    }
}
