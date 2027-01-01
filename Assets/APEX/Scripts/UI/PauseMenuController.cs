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
        private Button _resume;
        private Button _restart;
        private Button _quit;

        public void Wire(GameObject root, Button resume, Button restart, Button quit)
        {
            _root = root;
            _resume = resume;
            _restart = restart;
            _quit = quit;
            if (_root != null) _root.SetActive(false);
        }

        private void Start()
        {
            // Bind at runtime: listeners added in edit mode do not serialize.
            if (_resume != null) _resume.onClick.AddListener(() => GameManager.Instance?.ResumeRace());
            if (_restart != null) _restart.onClick.AddListener(Restart);
            if (_quit != null) _quit.onClick.AddListener(() => GameManager.Instance?.QuitToMenu());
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
