using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Apex.Core
{
    public enum GameState { Boot, Menu, Garage, Loading, Race, Paused, Results }

    /// <summary>
    /// Root game state machine + async scene flow + quality/FPS application.
    /// Lives in the Boot scene, persists across scenes.
    /// </summary>
    public class GameManager : PersistentSingleton<GameManager>
    {
        public static event Action<GameState, GameState> StateChanged;

        [Header("Scenes")]
        [SerializeField] private string _menuScene = "MainMenu";
        [SerializeField] private string _garageScene = "Garage";
        [SerializeField] private string _loadingScreenId = "Loading";

        public GameState State { get; private set; } = GameState.Boot;
        public string ActiveRaceScene { get; private set; } = string.Empty;
        public bool IsLoading { get; private set; }

        private AsyncOperation _loadOp;

        protected override void OnSingletonAwake()
        {
            PipelineBoot.EnsureAssigned();
            Application.targetFrameRate = 60;
            QualityApplicator.ApplySaved();
        }

        private void Start()
        {
            // Boot -> Menu
            GoToMenu();
        }

        public void SetState(GameState next)
        {
            if (next == State) return;
            var prev = State;
            State = next;
            StateChanged?.Invoke(prev, next);
        }

        public void GoToMenu() => LoadSceneSingle(_menuScene, GameState.Menu);
        public void GoToGarage() => LoadSceneSingle(_garageScene, GameState.Garage);

        public void GoToRace(string raceSceneName)
        {
            if (string.IsNullOrEmpty(raceSceneName))
            {
                Debug.LogError("[APEX] GoToRace called with empty scene name.");
                return;
            }
            ActiveRaceScene = raceSceneName;
            LoadSceneSingle(raceSceneName, GameState.Race);
        }

        public void PauseRace()
        {
            if (State != GameState.Race) return;
            Time.timeScale = 0f;
            SetState(GameState.Paused);
            EventBus.Publish(new PauseEvent { Paused = true });
        }

        public void ResumeRace()
        {
            if (State != GameState.Paused) return;
            Time.timeScale = 1f;
            SetState(GameState.Race);
            EventBus.Publish(new PauseEvent { Paused = false });
        }

        public void QuitToMenu()
        {
            Time.timeScale = 1f;
            GoToMenu();
        }

        private void LoadSceneSingle(string sceneName, GameState onDone)
        {
            if (IsLoading) return;
            StartCoroutine(LoadRoutine(sceneName, onDone));
        }

        private IEnumerator LoadRoutine(string sceneName, GameState onDone)
        {
            IsLoading = true;
            SetState(GameState.Loading);
            EventBus.Publish(new ScreenEvent { ScreenId = _loadingScreenId, Shown = true });

            // Let loading UI paint at least one frame.
            yield return null;

            _loadOp = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            _loadOp.allowSceneActivation = true;
            while (_loadOp != null && !_loadOp.isDone)
            {
                EventBus.Publish(new LoadingProgressEvent { Progress = _loadOp.progress });
                yield return null;
            }

            EventBus.Publish(new ScreenEvent { ScreenId = _loadingScreenId, Shown = false });
            IsLoading = false;
            SetState(onDone);
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && State == GameState.Race)
                Apex.Progression.ProgressionManager.Instance?.FlushPendingSave();
        }
    }

    public struct LoadingProgressEvent { public float Progress; }

    /// <summary>
    /// Applies Low/Medium/High/Ultra quality presets + FPS cap from settings.
    /// Real scaling per tier; never enables every effect on every device.
    /// </summary>
    public static class QualityApplicator
    {
        public static void ApplySaved()
        {
            var s = SaveSystem.LoadOrDefaults().Settings;
            Apply(s.QualityTier, s.FpsCap, s.VSync);
        }

        public static void Apply(int tier, int fpsCap, bool vSync)
        {
            tier = Mathf.Clamp(tier, 0, 3);
            // Map tiers to Unity quality levels if present, else set key knobs directly.
            if (tier < QualitySettings.names.Length)
                QualitySettings.SetQualityLevel(tier, true);

            QualitySettings.vSyncCount = vSync ? 1 : 0;
            Application.targetFrameRate = fpsCap <= 0 ? -1 : Mathf.Clamp(fpsCap, 30, 120);

            // Guardrails per tier (pixel light count, shadows, LOD bias).
            switch (tier)
            {
                case 0: // LOW
                    QualitySettings.pixelLightCount = 0;
                    QualitySettings.shadows = ShadowQuality.Disable;
                    QualitySettings.lodBias = 0.7f;
                    break;
                case 1: // MEDIUM
                    QualitySettings.pixelLightCount = 1;
                    QualitySettings.shadows = ShadowQuality.HardOnly;
                    QualitySettings.lodBias = 1.0f;
                    break;
                case 2: // HIGH
                    QualitySettings.pixelLightCount = 2;
                    QualitySettings.shadows = ShadowQuality.All;
                    QualitySettings.lodBias = 1.2f;
                    break;
                case 3: // ULTRA
                    QualitySettings.pixelLightCount = 3;
                    QualitySettings.shadows = ShadowQuality.All;
                    QualitySettings.lodBias = 1.5f;
                    break;
            }
        }
    }
}
