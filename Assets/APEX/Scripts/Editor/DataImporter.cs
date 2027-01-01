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
    /// Also generates runtime Resources (databases, race configs, JSON
    /// TextAssets) so players resolve content without the editor.
    /// Menu: APEX > Project Setup > Import Data (JSON -> Assets).
    /// </summary>
    public static class DataImporter
    {
        private const string DataRoot = "Assets/APEX/Data";
        private const string CarDir = "Assets/APEX/Data/Cars/Generated";
        private const string AiDir = "Assets/APEX/Data/AI/Generated";
        private const string ResDir = "Assets/APEX/Resources";
        private const string ResRaces = "Assets/APEX/Resources/Races";
        private const string ResJson = "Assets/APEX/Resources/JSON";

        [MenuItem("APEX/Project Setup/Import Data (JSON -> Assets)")]
        public static void ImportAll()
        {
            EnsureDir(CarDir);
            EnsureDir(AiDir);
            EnsureDir(ResDir);
            EnsureDir(ResRaces);
            EnsureDir(ResJson);
            int cars = ImportCars();
            int rivals = ImportRivals();
            ImportDatabases();
            int races = ImportRaces();
            CopyJsonToResources();
            Debug.Log($"[APEX] Data import complete: {cars} vehicles, {rivals} rivals, {races} race configs + Resources.");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static void EnsureDir(string dir)
        {
            if (AssetDatabase.IsValidFolder(dir)) return;
            string parent = Path.GetDirectoryName(dir).Replace('\\', '/');
            if (!AssetDatabase.IsValidFolder(parent)) EnsureDir(parent);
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

        // ---- Runtime databases ----

        private static void ImportDatabases()
        {
            var vdb = GetOrCreate<VehicleDatabase>($"{ResDir}/VehicleDatabase.asset");
            vdb.Vehicles.Clear();
            foreach (var guid in AssetDatabase.FindAssets("t:VehicleData", new[] { CarDir }))
            {
                var v = AssetDatabase.LoadAssetAtPath<VehicleData>(AssetDatabase.GUIDToAssetPath(guid));
                if (v != null && !vdb.Vehicles.Contains(v)) vdb.Vehicles.Add(v);
            }
            vdb.Vehicles.Sort((a, b) => string.Compare(a.VehicleId, b.VehicleId, StringComparison.Ordinal));
            EditorUtility.SetDirty(vdb);

            var rdb = GetOrCreate<RivalDatabase>($"{ResDir}/RivalDatabase.asset");
            rdb.Rivals.Clear();
            foreach (var guid in AssetDatabase.FindAssets("t:AIRivalData", new[] { AiDir }))
            {
                var r = AssetDatabase.LoadAssetAtPath<AIRivalData>(AssetDatabase.GUIDToAssetPath(guid));
                if (r != null && !rdb.Rivals.Contains(r)) rdb.Rivals.Add(r);
            }
            EditorUtility.SetDirty(rdb);
        }

        private static T GetOrCreate<T>(string assetPath) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(assetPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, assetPath);
            }
            return asset;
        }

        // ---- Race configs ----

        [Serializable] private class ChapterFile { public EventRow[] events; }
        [Serializable]
        private class EventRow
        {
            public string eventId, name, trackId, layout, mode;
            public int laps, aiCount, difficulty, targetScore;
            public string[] rivals;
            public float eliminationInterval;
            public int winCredits, baseCredits, winXp, baseXp;
            public string unlockCar, unlockTrack;
        }

        [Serializable] private class TrackFile { public TrackRow[] tracks; }
        [Serializable] private class TrackRow { public string id, scene; }

        private static int ImportRaces()
        {
            string chPath = $"{DataRoot}/Events/career_chapter1.json";
            if (!File.Exists(chPath)) { Debug.LogWarning("[APEX] career_chapter1.json missing."); return 0; }
            var chapter = JsonUtility.FromJson<ChapterFile>(File.ReadAllText(chPath));
            var trackScenes = new System.Collections.Generic.Dictionary<string, string>();
            string trPath = $"{DataRoot}/Tracks/tracks.json";
            if (File.Exists(trPath))
            {
                var tracks = JsonUtility.FromJson<TrackFile>(File.ReadAllText(trPath));
                foreach (var t in tracks.tracks) trackScenes[t.id] = t.scene;
            }

            int n = 0;
            foreach (var e in chapter.events)
            {
                var cfg = GetOrCreate<RaceConfig>($"{ResRaces}/{e.eventId}.asset");
                cfg.EventId = e.eventId;
                cfg.DisplayName = e.name;
                cfg.TrackId = e.trackId;
                cfg.TrackScene = trackScenes.TryGetValue(e.trackId, out var scene) ? scene : "Race_TokyoNeon";
                if (Enum.TryParse(e.mode, out RaceMode mode)) cfg.Mode = mode;
                cfg.Laps = Mathf.Max(1, e.laps);
                cfg.AiCount = Mathf.Clamp(e.aiCount, 0, 7);
                cfg.Difficulty = Mathf.Clamp(e.difficulty, 0, 4);
                cfg.EliminationIntervalSec = e.eliminationInterval > 0f ? e.eliminationInterval : 22f;
                cfg.TargetScore = e.targetScore;
                cfg.RivalIds = e.rivals ?? new string[0];
                cfg.WinCredits = e.winCredits;
                cfg.BaseCredits = e.baseCredits;
                cfg.WinXp = e.winXp;
                cfg.BaseXp = e.baseXp;
                cfg.UnlockCarId = e.unlockCar ?? string.Empty;
                cfg.UnlockTrackId = e.unlockTrack ?? string.Empty;
                EditorUtility.SetDirty(cfg);
                n++;
            }

            // Quick-race fallback (also the CI smoke-test event).
            var quick = GetOrCreate<RaceConfig>($"{ResRaces}/DefaultRace_Tokyo.asset");
            quick.EventId = "QUICK_TOKYO";
            quick.DisplayName = "Tokyo Quick Race";
            quick.TrackId = "MAP01";
            quick.TrackScene = "Race_TokyoNeon";
            quick.Mode = RaceMode.ClassicCircuit;
            quick.Laps = 2;
            quick.AiCount = 3;
            quick.Difficulty = 2;
            quick.RivalIds = new[] { "RV_ONYX", "RV_SABLE", "RV_STONE" };
            quick.WinCredits = 2500;
            quick.BaseCredits = 600;
            quick.WinXp = 400;
            quick.BaseXp = 120;
            EditorUtility.SetDirty(quick);
            return n + 1;
        }

        private static void CopyJsonToResources()
        {
            string[] files = { "Cars/roster.json", "AI/rivals.json", "Tracks/tracks.json", "Events/career_chapter1.json", "Upgrades/upgrades.json" };
            foreach (var rel in files)
            {
                string src = $"{DataRoot}/{rel}";
                string dst = $"{ResJson}/{Path.GetFileNameWithoutExtension(rel)}.json";
                if (File.Exists(src)) File.Copy(src, dst, overwrite: true);
            }
            AssetDatabase.Refresh();
        }
    }
}
#endif
