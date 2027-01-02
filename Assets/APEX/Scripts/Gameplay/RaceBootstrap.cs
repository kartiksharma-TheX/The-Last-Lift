using System.Collections.Generic;
using UnityEngine;
using Apex.AI;
using Apex.Core;
using Apex.Garage;
using Apex.Mobile;
using Apex.Racing;
using Apex.Vehicle;

namespace Apex.Gameplay
{
    /// <summary>
    /// Builds the race at scene start with zero manual wiring: loads the
    /// selected RaceConfig + databases from Resources, spawns the player's
    /// saved car and the AI field, wires the camera/input/audio, starts the
    /// countdown. Works in editor, CI builds and on device identically.
    /// </summary>
    public class RaceBootstrap : MonoBehaviour
    {
        [SerializeField] private RaceConfig _configOverride;
        [SerializeField] private string _gridSlotsObject = "GridSlots";

        private readonly List<AIDriver> _aiDrivers = new List<AIDriver>(8);

        private void Start()
        {
            var config = _configOverride != null ? _configOverride : RaceSelection.Load();
            var vehicles = VehicleRoster.LoadOrBuildFallback();
            var rivals = RivalDatabase.Load();
            var path = FindObjectOfType<TrackPath>();
            var race = RaceManager.Instance ?? FindObjectOfType<RaceManager>();

            if (!Validate(config, vehicles, rivals, path, race)) return;

            // Wire track + grid slots.
            var gridRoot = GameObject.Find(_gridSlotsObject);
            var slots = new List<Transform>();
            if (gridRoot != null)
                foreach (Transform child in gridRoot.transform) slots.Add(child);
            race.WireScene(path, slots.ToArray());

            // Player car (saved selection, upgrades applied).
            var save = SaveSystem.Data;
            string carId = save.Garage.SelectedVehicleId;
            var spec = vehicles.Find(carId) ?? vehicles.Vehicles[0];
            var owned = save.Garage.Owned.Find(o => o.VehicleId == spec.VehicleId);
            var playerGo = CarFactory.BuildCar(spec, true);
            var player = playerGo.GetComponent<VehicleController>();
            GarageManager.ApplyUpgradesToCar(player, owned);
            Customization.CustomizationManager.Instance?.ApplyToCar(playerGo, owned);
            playerGo.AddComponent<PlayerDriver>();

            var grid = new List<VehicleController> { player };

            // AI field.
            float skill = RaceRules.DifficultyAiSkill(config.Difficulty);
            float rubber = RaceRules.RubberbandAllowance(config.Mode, config.Difficulty);
            int aiCount = Mathf.Min(config.AiCount, slots.Count > 0 ? slots.Count - 1 : 7);
            for (int i = 0; i < aiCount; i++)
            {
                AIRivalData rival = ResolveRival(config, rivals, i);
                var aiSpec = vehicles.Find(rival.VehicleId) ?? vehicles.Vehicles[0];
                var aiGo = CarFactory.BuildCar(aiSpec, false);
                var aiCar = aiGo.GetComponent<VehicleController>();
                var driver = aiGo.AddComponent<AIDriver>();
                driver.Configure(rival, path, player, skill * (0.92f + 0.08f * ((i % 3) / 2f)), rubber);
                _aiDrivers.Add(driver);
                grid.Add(aiCar);
            }

            race.Setup(config, grid);

            // Camera + input + audio + weather.
            var raceCam = Apex.Camera.RaceCamera.Instance ?? FindObjectOfType<Apex.Camera.RaceCamera>();
            if (raceCam != null) raceCam.Follow(player);
            var postFx = FindObjectOfType<Apex.Camera.RacePostFx>();
            if (postFx != null) postFx.Follow(player);
            if (MobileInputManager.Instance != null) MobileInputManager.Instance.BindPlayer(player);
            var audioMgr = Audio.AudioManager.Instance;
            if (audioMgr != null)
            {
                if (config.Mode == RaceMode.FinalBoss) audioMgr.PlayBossMusic();
                else audioMgr.PlayRaceMusicForTrack(config.TrackId);
            }
            var weather = FindObjectOfType<WeatherController>();
            if (weather != null)
                weather.Apply(string.IsNullOrEmpty(config.WeatherId) ? weather.DefaultWeather : config.WeatherId);

            EventBus.Subscribe<RaceStateEvent>(OnRaceState);
            race.BeginRace();
        }

        private void OnDestroy()
        {
            EventBus.Unsubscribe<RaceStateEvent>(OnRaceState);
        }

        private void OnRaceState(RaceStateEvent e)
        {
            bool racing = e.State == RaceState.Racing;
            foreach (var d in _aiDrivers)
                if (d != null) d.SetRacing(racing);
        }

        private AIRivalData ResolveRival(RaceConfig config, RivalDatabase db, int i)
        {
            if (config.RivalIds != null && i < config.RivalIds.Length)
            {
                var named = db.Find(config.RivalIds[i]);
                if (named != null) return named;
            }
            // Auto-fill: cycle the roster, never the boss outside FinalBoss.
            var pool = db.Rivals.FindAll(r => r.Personality != AIPersonality.EliteBoss ||
                config.Mode == RaceMode.FinalBoss);
            if (pool.Count == 0) pool = db.Rivals;
            return pool[i % pool.Count];
        }

        private bool Validate(RaceConfig config, VehicleDatabase vehicles,
            RivalDatabase rivals, TrackPath path, RaceManager race)
        {
            if (config == null) { Debug.LogError("[APEX] RaceBootstrap: no RaceConfig in Resources. Run APEX > Project Setup > Import Data."); return false; }
            if (vehicles == null || vehicles.Vehicles.Count == 0) { Debug.LogError("[APEX] RaceBootstrap: no VehicleDatabase in Resources."); return false; }
            if (rivals == null || rivals.Rivals.Count == 0) { Debug.LogError("[APEX] RaceBootstrap: no RivalDatabase in Resources."); return false; }
            if (path == null) { Debug.LogError("[APEX] RaceBootstrap: no TrackPath in scene."); return false; }
            if (race == null) { Debug.LogError("[APEX] RaceBootstrap: no RaceManager in scene."); return false; }
            return true;
        }
    }
}
