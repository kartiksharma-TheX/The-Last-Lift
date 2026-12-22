using UnityEngine;

namespace LastLift.Core
{
    public enum GameState { Boot, MainMenu, Playing, Paused, ChapterTransition, Ended }

    /// <summary>
    /// Owns the run: state machine, chapter, autosave and the single source of
    /// truth for progression flags used by endings.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public GameState State { get; private set; } = GameState.Boot;
        public SaveData Data { get; private set; } = new SaveData();
        public int Chapter => Data.chapter;
        public float SessionSeconds { get; private set; }

        public System.Action<GameState> StateChanged;

        public static GameManager Create(Transform parent)
        {
            if (Instance != null) return Instance;
            var go = new GameObject("GameManager");
            go.transform.SetParent(parent, false);
            Instance = go.AddComponent<GameManager>();
            return Instance;
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        void Update()
        {
            if (State == GameState.Playing) SessionSeconds += Time.unscaledDeltaTime;
        }

        public void SetState(GameState s)
        {
            if (State == s) return;
            State = s;
            StateChanged?.Invoke(s);
            Time.timeScale = (s == GameState.Paused) ? 0f : 1f;
        }

        public void StartNewGame()
        {
            Data = new SaveData { chapter = 0, currentFloor = 47 };
            SessionSeconds = 0f;
            SetState(GameState.Playing);
            LastLift.Player.PlayerRig.Instance?.SetActive(true);
            LastLift.UI.HUD.Instance?.HideMainMenu();
            LastLift.UI.HUD.Instance?.Toast(Loc.Get("chapter.prologue"));
            // Arrived at floor 47 with the doors shut — open them so the player
            // can step out into the landing immediately.
            LastLift.World.ElevatorController.Instance?.OpenDoors();
            StartCoroutine(ControlHint());
            LastLift.Audio.AudioDirector.Instance?.PlayAmbient("amb_rain", 0.55f);
            LastLift.Audio.AudioDirector.Instance?.PlayMusic("mus_dread", 1.5f);
        }

        System.Collections.IEnumerator ControlHint()
        {
            yield return new WaitForSeconds(5f);
            LastLift.UI.HUD.Instance?.Toast(Loc.Get("hint.controls"), 9f);
        }

        public bool ContinueGame()
        {
            var d = SaveSystem.Read(0);
            if (d == null) return false;
            Data = d;
            SetState(GameState.Playing);
            var rig = LastLift.Player.PlayerRig.Instance;
            if (rig != null)
            {
                rig.Teleport(new Vector3(d.playerX, d.playerY, d.playerZ), d.yaw, d.pitch);
                rig.SetActive(true);
                rig.Flashlight.AddBattery(d.flashlightBattery * 100f - rig.Flashlight.Battery);
            }
            LastLift.UI.HUD.Instance?.HideMainMenu();
            LastLift.UI.HUD.Instance?.Toast(Loc.Get("menu.continue"));
            LastLift.World.ElevatorController.Instance?.OpenDoors();
            return true;
        }

        public void SaveNow()
        {
            var rig = LastLift.Player.PlayerRig.Instance;
            if (rig != null)
            {
                var p = rig.transform.position;
                Data.playerX = p.x; Data.playerY = p.y; Data.playerZ = p.z;
                Data.yaw = rig.CamMode.Yaw;
                Data.pitch = rig.CamMode.Pitch;
                Data.flashlightBattery = rig.Flashlight.Battery01;
            }
            if (LastLift.World.ElevatorController.Instance != null)
                Data.currentFloor = LastLift.World.ElevatorController.Instance.CurrentFloor;
            Data.playSeconds += SessionSeconds;
            SaveSystem.Write(Data, 0);
            LastLift.UI.HUD.Instance?.Toast(Loc.Get("hud.saved"));
        }

        public void Pause()
        {
            if (State != GameState.Playing) return;
            SetState(GameState.Paused);
            LastLift.Player.PlayerRig.Instance?.SetActive(false);
            LastLift.UI.HUD.Instance?.ShowPauseMenu(true);
        }

        public void Resume()
        {
            if (State != GameState.Paused) return;
            SetState(GameState.Playing);
            LastLift.Player.PlayerRig.Instance?.SetActive(true);
            LastLift.UI.HUD.Instance?.ShowPauseMenu(false);
        }

        public void QuitToMenu()
        {
            SaveNow();
            SetState(GameState.MainMenu);
            LastLift.Player.PlayerRig.Instance?.SetActive(false);
            LastLift.UI.HUD.Instance?.ShowPauseMenu(false);
            LastLift.UI.HUD.Instance?.ShowMainMenu(true);
        }

        public void QuitApp()
        {
            SaveNow();
            Application.Quit();
        }

        public void SetFlag(string flag) { Data.SetFlag(flag); }
        public bool HasFlag(string flag) { return Data.HasFlag(flag); }

        public void CollectIdentity(string id)
        {
            if (!Data.collectedIdentities.Contains(id)) Data.collectedIdentities.Add(id);
            LastLift.UI.HUD.Instance?.Toast(Loc.Get("hud.identity") + " " + Data.collectedIdentities.Count + "/12");
        }
    }
}
