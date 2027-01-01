#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using Apex.Vehicle;
using Apex.AI;
using Apex.Racing;

namespace Apex.Editor
{
    /// <summary>
    /// Imports JSON data (Data/*) into ScriptableObject assets so designers
    /// tune in the Inspector while JSON stays the versioned source of truth.
    /// Menu: APEX > Project Setup > Import Data (JSON -> Assets).
    /// </summary>
    public static class DataImporter
    {
        private const string DataRoot = "Assets/APEX/Data";
        private const string CarDir = "Assets/APEX/Data/Cars/Generated";
        private const string AiDir = "Assets/APEX/Data/AI/Generated";
        private const string EventDir = "Assets/APEX/Data/Events/Generated";

        [MenuItem("APEX/Project Setup/Import Data (JSON -> Assets)")]
        public static void ImportAll()
        {
            EnsureDir(CarDir);
            EnsureDir(AiDir);
            EnsureDir(EventDir);
            int cars = ImportCars();
            int rivals = ImportRivals();
            Debug.Log($"[APEX] Data import complete: {cars} vehicles, {rivals} rivals. " +
                      "RaceConfigs are authored per event from career JSON in Phase 6 tooling.");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static void EnsureDir(string dir)
        {
            if (AssetDatabase.IsValidFolder(dir)) return;
            string parent = Path.GetDirectoryName(dir).Replace('\\', '/');
            EnsureDir(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(dir));
        }

        // ---- Vehicles ----

        [Serializable] private class RosterFile { public VehicleRow[] vehicles; }
        [Serializable]
        private class VehicleRow
        {
            public string id, name, @class, drive, desc;
            public int price, unlockLevel;
            public float topSpeedKmh, zeroToHundred;
            public int gearCount;
            public float maxSteer, frontGrip, rearGrip, downforce, brakePower, stability;
            public float nitroCapacity, nitroPower;
            public float[] engineHz;
            public float rasp, turbo;
        }

        private static int ImportCars()
        {
            string path = $"{DataRoot}/Cars/roster.json";
            if (!File.Exists(path)) { Debug.LogWarning("[APEX] roster.json missing."); return 0; }
            var roster = JsonUtility.FromJson<RosterFile>(File.ReadAllText(path));
            int n = 0;
            foreach (var row in roster.vehicles)
            {
                string assetPath = $"{CarDir}/{row.id}.asset";
                var data = AssetDatabase.LoadAssetAtPath<VehicleData>(assetPath);
                if (data == null)
                {
                    data = ScriptableObject.CreateInstance<VehicleData>();
                    AssetDatabase.CreateAsset(data, assetPath);
                }
                data.VehicleId = row.id;
                data.DisplayName = row.name;
                if (Enum.TryParse(row.@class, out VehicleClass vc)) data.Class = vc;
                if (Enum.TryParse(row.drive, out Drivetrain dt)) data.Drive = dt;
                data.Description = row.desc;
                data.PriceCredits = row.price;
                data.UnlockLevel = row.unlockLevel;
                data.TopSpeedKmh = row.topSpeedKmh;
                data.ZeroToHundredSec = row.zeroToHundred;
                data.GearCount = row.gearCount;
                data.MaxSteerAngle = row.maxSteer;
                data.FrontGrip = row.frontGrip;
                data.RearGrip = row.rearGrip;
                data.Downforce = row.downforce;
                data.BrakePower = row.brakePower;
                data.StabilityAssist = row.stability;
                data.NitroCapacity = row.nitroCapacity;
                data.NitroPowerMultiplier = row.nitroPower;
                if (row.engineHz != null && row.engineHz.Length >= 2)
                {
                    data.EngineBaseHz = row.engineHz[0];
                    data.EngineTopHz = row.engineHz[1];
                }
                data.EngineRasp = row.rasp;
                data.TurboWhistle = row.turbo;
                EditorUtility.SetDirty(data);
                n++;
            }
            return n;
        }

        // ---- Rivals ----

        [Serializable] private class RivalFile { public RivalRow[] rivals; }
        [Serializable]
        private class RivalRow
        {
            public string id, name, personality, bio, vehicleId, livery;
            public float skill, aggression, overtake, defensive, drift, nitro,
                mistakes, shortcut, line, braking, corner, launch, rubberband;
        }

        private static int ImportRivals()
        {
            string path = $"{DataRoot}/AI/rivals.json";
            if (!File.Exists(path)) { Debug.LogWarning("[APEX] rivals.json missing."); return 0; }
            var file = JsonUtility.FromJson<RivalFile>(File.ReadAllText(path));
            int n = 0;
            foreach (var row in file.rivals)
            {
                string assetPath = $"{AiDir}/{row.id}.asset";
                var data = AssetDatabase.LoadAssetAtPath<AIRivalData>(assetPath);
                if (data == null)
                {
                    data = ScriptableObject.CreateInstance<AIRivalData>();
                    AssetDatabase.CreateAsset(data, assetPath);
                }
                data.RivalId = row.id;
                data.DisplayName = row.name;
                if (Enum.TryParse(row.personality, out AIPersonality p)) data.Personality = p;
                data.Bio = row.bio;
                data.VehicleId = row.vehicleId;
                if (ColorUtility.TryParseHtmlString(row.livery, out var c)) data.LiveryColor = c;
                data.Skill = row.skill;
                data.Aggression = row.aggression;
                data.OvertakeBias = row.overtake;
                data.DefensiveBias = row.defensive;
                data.DriftAffinity = row.drift;
                data.NitroAggression = row.nitro;
                data.MistakeRate = row.mistakes;
                data.ShortcutUsage = row.shortcut;
                data.LinePreference = row.line;
                data.BrakingEarliness = row.braking;
                data.CornerSpeedFactor = row.corner;
                data.LaunchReaction = row.launch;
                data.RubberbandAllowance = row.rubberband;
                EditorUtility.SetDirty(data);
                n++;
            }
            return n;
        }
    }
}
#endif
