using System;
using System.Collections.Generic;
using UnityEngine;

namespace Apex.Core
{
    /// <summary>Versioned root save blob. Version bump = migration path.</summary>
    [Serializable]
    public class SaveData
    {
        public int Version = SaveSystem.CurrentVersion;
        public PlayerProfileData Profile = new PlayerProfileData();
        public GarageSaveData Garage = new GarageSaveData();
        public CareerSaveData Career = new CareerSaveData();
        public SettingsData Settings = new SettingsData();
        public AchievementSaveData Achievements = new AchievementSaveData();
        public string LastDailyClaimUtc = string.Empty;
        public long SavedUnixTime;
    }

    [Serializable]
    public class PlayerProfileData
    {
        public string DisplayName = "Racer";
        public int Level = 1;
        public int Xp;
        public int Credits = 15000; // starter grant: affords first upgrades, not a hypercar
        public int TotalRaces;
        public int TotalWins;
        public float BestTopSpeedKmh;
    }

    [Serializable]
    public class OwnedVehicleData
    {
        public string VehicleId;
        public int Engine, Turbo, Transmission, Tyres, Suspension, Brakes, Nitro;
        public string PaintId = "stock_black";
        public string Finish = "metallic";
        public string WheelId = "stock";
        public string RimColor = "#C0C0C0";
        public string CaliperColor = "#CC2222";
        public string SpoilerId = "stock";
        public string KitId = "stock";
        public string DecalId = "none";
        public string Underglow = "none";
        public bool IsSelected;

        public int TotalUpgradeSpend()
            => Engine + Turbo + Transmission + Tyres + Suspension + Brakes + Nitro;
    }

    [Serializable]
    public class GarageSaveData
    {
        public List<OwnedVehicleData> Owned = new List<OwnedVehicleData>();
        public string SelectedVehicleId = "ST-01";
    }

    [Serializable]
    public class CareerSaveData
    {
        public int ChapterIndex;
        public int EventIndex;
        public List<string> CompletedEventIds = new List<string>();
        public Dictionary<string, float> BestTimes = new Dictionary<string, float>();
        public Dictionary<string, int> BestScores = new Dictionary<string, int>();
        public int ChampionshipPoints;
        public List<string> DefeatedRivals = new List<string>();
    }

    [Serializable]
    public class SettingsData
    {
        [Range(0, 3)] public int QualityTier = 1; // 0 Low, 1 Med, 2 High, 3 Ultra
        public int FpsCap = 60;
        public bool VSync;
        public float MasterVolume = 0.9f;
        public float MusicVolume = 0.7f;
        public float SfxVolume = 0.9f;
        public float EngineVolume = 1.0f;
        public int SteeringMode; // 0 touch zones, 1 buttons, 2 tilt
        public float SteeringSensitivity = 1.0f;
        public bool Vibration = true;
        public bool InvertSteer;
        public int CameraMode;
    }

    [Serializable]
    public class AchievementSaveData
    {
        public List<string> UnlockedIds = new List<string>();
    }
}
