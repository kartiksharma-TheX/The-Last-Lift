using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Apex.Core;

namespace Apex.UI
{
    /// <summary>Pause menu: resume / restart / quit. Shown by PauseEvent.</summary>
    public class PauseMenuController : MonoBehaviour
    {
        private GameObject _root;

        public void Wire(GameObject root, Button resume, Button restart, Button quit)
        {
            _root = root;
            if (resume != null) resume.onClick.AddListener(() => GameManager.Instance?.ResumeRace());
            if (restart != null) restart.onClick.AddListener(Restart);
            if (quit != null) quit.onClick.AddListener(() => GameManager.Instance?.QuitToMenu());
            if (_root != null) _root.SetActive(false);
        }

        private void OnEnable() => EventBus.Subscribe<PauseEvent>(OnPause);
        private void OnDisable() => EventBus.Unsubscribe<PauseEvent>(OnPause);

        private void OnPause(PauseEvent e)
        {
            if (_root != null) _root.SetActive(e.Paused);
        }

        private void Restart()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }
}
