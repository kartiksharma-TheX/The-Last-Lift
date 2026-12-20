using UnityEngine;
using LastLift.Audio;
using LastLift.Horror;
using LastLift.UI;
using LastLift.World;

namespace LastLift.Core
{
    /// <summary>
    /// The only MonoBehaviour in the Boot scene. Everything else — world, player,
    /// lift, UI, audio, AI — is constructed from code here. This keeps the project
    /// free of hand-maintained prefabs and merge-conflict-prone scene YAML.
    /// </summary>
    public class GameBootstrap : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void ConfigureRuntime()
        {
            Application.targetFrameRate = 40;
            QualitySettings.vSyncCount = 0;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Application.runInBackground = false;
        }

        void Awake()
        {
            GameSettings.Load();
            if (!PlayerPrefs.HasKey("ll.quality"))
            {
                GameSettings.Preset = GameSettings.RecommendForDevice();
                Debug.Log("[Boot] first run — recommended preset: " + GameSettings.Preset);
            }
            GameSettings.Apply();
            Loc.Load();

            Debug.Log("[Boot] THE LAST LIFT starting on " + SystemInfo.deviceModel +
                      " | " + SystemInfo.graphicsDeviceName +
                      " | " + SystemInfo.systemMemorySize + " MB RAM");

            AudioDirector.Create(transform);
            GameManager.Create(transform);

            WorldBuilder.BuildAll();

            var rig = LastLift.Player.PlayerRig.Instance;
            HUD.Create(rig);

            var lift = ElevatorController.Instance;
            HorrorDirector.Create(transform, rig, lift);

            var occupant = LastLift.AI.OccupantAI.Spawn(transform, new Vector3(0f, 0f, 8.5f), rig);
            LastLift.Gameplay.PassengerVerification.Create(transform);

            rig.SetActive(false);
            GameManager.Instance.SetState(GameState.MainMenu);
            HUD.Instance.ShowMainMenu(true);

            AudioDirector.Instance.PlayAmbient("amb_rain", 0.45f);
            Debug.Log("[Boot] ready. Paranormal events authored: " + ParanormalEventLibrary.Count);
        }

        void Update()
        {
            // Android back button / Escape at the menu level.
            if (GameManager.Instance == null) return;
            if (GameManager.Instance.State == GameState.MainMenu && Input.GetKeyDown(KeyCode.Escape))
                GameManager.Instance.QuitApp();
        }
    }
}
