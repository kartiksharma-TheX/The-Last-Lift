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
        // DEBUG HARNESS: any runtime exception is shown as a red on-screen overlay
        // (so a screenshot always explains a black screen) and mirrored to
        // persistentDataPath/crash.log. Invisible while the game runs clean.
        static string _err = "";
        GUIStyle _errStyle;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void ConfigureRuntime()
        {
            Application.targetFrameRate = 40;
            QualitySettings.vSyncCount = 0;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Application.runInBackground = false;

            Application.logMessageReceived += OnUnityLog;
        }

        static void OnUnityLog(string condition, string stackTrace, LogType type)
        {
            if (type != LogType.Exception && type != LogType.Assert) return;
            if (_err.Length > 3500) return;
            if (_err.Length > 0) _err += "\n";
            _err += condition + "\n" + TrimStack(stackTrace);
            try
            {
                System.IO.File.WriteAllText(
                    System.IO.Path.Combine(Application.persistentDataPath, "crash.log"), _err);
            }
            catch { }
        }

        static string TrimStack(string st)
        {
            if (string.IsNullOrEmpty(st)) return "";
            var lines = st.Split('\n');
            int n = Mathf.Min(lines.Length, 5);
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < n; i++) sb.AppendLine(lines[i].TrimEnd());
            return sb.ToString();
        }

        void Awake()
        {
            try
            {
                Boot();
            }
            catch (System.Exception e)
            {
                // Never leave a silent black screen: the handler above already
                // captured the exception into the on-screen overlay + crash.log.
                Debug.LogException(e);
            }
        }

        void Boot()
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

        void OnGUI()
        {
            if (_err.Length == 0) return;
            if (_errStyle == null)
            {
                _errStyle = new GUIStyle(GUI.skin.label);
                _errStyle.fontSize = Mathf.Max(16, Screen.height / 40);
                _errStyle.normal.textColor = new Color(1f, 0.30f, 0.25f);
                _errStyle.wordWrap = true;
            }
            GUI.Label(new Rect(10f, 10f, Screen.width - 20f, Screen.height - 20f), _err, _errStyle);
        }
    }
}
