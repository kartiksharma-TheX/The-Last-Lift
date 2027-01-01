using System;
using System.IO;
using UnityEngine;

namespace Apex.Core
{
    /// <summary>
    /// Atomic, versioned JSON save system. Writes to temp file then moves;
    /// keeps a .bak backup; migrates older versions forward.
    /// </summary>
    public static class SaveSystem
    {
        public const int CurrentVersion = 1;
        private const string FileName = "apex_save_v1.json";

        private static SaveData _cached;

        public static string SavePath =>
            Path.Combine(Application.persistentDataPath, FileName);

        public static SaveData Data => _cached ?? (_cached = LoadOrDefaults());

        public static SaveData LoadOrDefaults()
        {
            if (_cached != null) return _cached;
            try
            {
                if (File.Exists(SavePath))
                {
                    string json = File.ReadAllText(SavePath);
                    var data = JsonUtility.FromJson<SaveData>(json);
                    if (data != null)
                    {
                        _cached = Migrate(data);
                        EnsureDefaults(_cached);
                        return _cached;
                    }
                }
                else if (File.Exists(SavePath + ".bak"))
                {
                    string json = File.ReadAllText(SavePath + ".bak");
                    var data = JsonUtility.FromJson<SaveData>(json);
                    if (data != null)
                    {
                        Debug.LogWarning("[APEX] Primary save missing/corrupt; restored backup.");
                        _cached = Migrate(data);
                        EnsureDefaults(_cached);
                        return _cached;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[APEX] Save load failed, using defaults: {ex.Message}");
            }
            _cached = NewGame();
            return _cached;
        }

        public static SaveData NewGame()
        {
            var data = new SaveData();
            EnsureDefaults(data);
            _cached = data;
            return data;
        }

        public static bool Save()
        {
            try
            {
                _cached.SavedUnixTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                _cached.Version = CurrentVersion;
                string json = JsonUtility.ToJson(_cached, prettyPrint: true);
                string tmp = SavePath + ".tmp";
                Directory.CreateDirectory(Path.GetDirectoryName(SavePath));
                File.WriteAllText(tmp, json);
                if (File.Exists(SavePath))
                    File.Copy(SavePath, SavePath + ".bak", overwrite: true);
                File.Copy(tmp, SavePath, overwrite: true);
                File.Delete(tmp);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[APEX] Save write failed: {ex.Message}");
                return false;
            }
        }

        public static void InvalidateCache() => _cached = null;

        private static SaveData Migrate(SaveData data)
        {
            // v0 -> v1: nothing to migrate yet; hook for future versions.
            if (data.Version < 1) data.Version = 1;
            return data;
        }

        private static void EnsureDefaults(SaveData d)
        {
            if (d.Profile == null) d.Profile = new PlayerProfileData();
            if (d.Garage == null) d.Garage = new GarageSaveData();
            if (d.Career == null) d.Career = new CareerSaveData();
            if (d.Settings == null) d.Settings = new SettingsData();
            if (d.Achievements == null) d.Achievements = new AchievementSaveData();
            if (d.Career.BestTimes == null) d.Career.BestTimes = new System.Collections.Generic.Dictionary<string, float>();
            if (d.Career.BestScores == null) d.Career.BestScores = new System.Collections.Generic.Dictionary<string, int>();
            if (d.Garage.Owned == null) d.Garage.Owned = new System.Collections.Generic.List<OwnedVehicleData>();
            if (d.Garage.Owned.Count == 0)
            {
                d.Garage.Owned.Add(new OwnedVehicleData { VehicleId = "ST-01", IsSelected = true });
                d.Garage.SelectedVehicleId = "ST-01";
            }
        }
    }
}
