using System.Collections.Generic;
using UnityEngine;

namespace Apex.Vehicle
{
    /// <summary>
    /// One row of Cars/roster.json. New handling keys (#6) are optional at
    /// parse time but every shipped row states them; ApplyRow only overwrites
    /// a field when the row carries a positive value (missing-key safe).
    /// </summary>
    [System.Serializable]
    public class RosterVehicleRow
    {
        public string id, name, @class, drive, desc;
        public int price, unlockLevel;
        public string meshId, wheelMeshId;
        public float topSpeedKmh, zeroToHundred;
        public int gearCount;
        public float maxSteer, frontGrip, rearGrip, downforce, brakePower, stability;
        public float nitroCapacity, nitroPower;
        public float[] engineHz;
        public float rasp, turbo;
        // Handling pass (#6).
        public float massKg;
        public float[] power; // flat time,value pairs for the power curve
        public float drag, rolling, yawResponse, steerSpeed;
        public float driftInitiateKmh, driftBoost, counterSteer, driftGripMult;
        public float nitroBurn, nitroRegenDrift, nitroRegenAir;
        public bool abs;
    }

    [System.Serializable]
    public class RosterFile
    {
        public List<RosterVehicleRow> vehicles = new List<RosterVehicleRow>();
    }

    /// <summary>
    /// Runtime roster access. THE mapping from JSON rows to VehicleData lives
    /// here: the editor importer, the game fallback path and the handling
    /// tests all share ApplyRow, so assets, builds and tests can never drift
    /// apart (#6).
    /// </summary>
    public static class VehicleRoster
    {
        public const string RosterResourceName = "roster";

        public static List<RosterVehicleRow> Parse(string json)
        {
            if (string.IsNullOrEmpty(json)) return new List<RosterVehicleRow>();
            var file = JsonUtility.FromJson<RosterFile>(json);
            return file != null && file.vehicles != null ? file.vehicles : new List<RosterVehicleRow>();
        }

        public static RosterVehicleRow Find(List<RosterVehicleRow> rows, string vehicleId)
        {
            if (rows == null) return null;
            foreach (var row in rows)
                if (row != null && row.id == vehicleId) return row;
            return null;
        }

        /// <summary>Find-or-null by id from the shipped roster JSON.</summary>
        public static RosterVehicleRow FindInShippedRoster(string vehicleId)
        {
            return Find(Parse(LoadJsonText()), vehicleId);
        }

        /// <summary>
        /// Applies a roster row onto live data. Floats apply only when
        /// positive so older/sparser rows keep healthy VehicleData defaults.
        /// </summary>
        public static void ApplyRow(VehicleData data, RosterVehicleRow row)
        {
            if (data == null || row == null) return;
            data.VehicleId = row.id;
            data.DisplayName = row.name;
            if (System.Enum.TryParse(row.@class, out VehicleClass vc)) data.Class = vc;
            if (System.Enum.TryParse(row.drive, out Drivetrain dt)) data.Drive = dt;
            data.Description = row.desc;
            data.PriceCredits = row.price;
            data.UnlockLevel = row.unlockLevel;
            data.MeshId = row.meshId ?? string.Empty;
            data.WheelMeshId = row.wheelMeshId ?? string.Empty;
            if (row.topSpeedKmh > 0f) data.TopSpeedKmh = row.topSpeedKmh;
            if (row.zeroToHundred > 0f) data.ZeroToHundredSec = row.zeroToHundred;
            if (row.gearCount > 0) data.GearCount = row.gearCount;
            if (row.maxSteer > 0f) data.MaxSteerAngle = row.maxSteer;
            if (row.frontGrip > 0f) data.FrontGrip = row.frontGrip;
            if (row.rearGrip > 0f) data.RearGrip = row.rearGrip;
            if (row.downforce > 0f) data.Downforce = row.downforce;
            if (row.brakePower > 0f) data.BrakePower = row.brakePower;
            if (row.stability > 0f) data.StabilityAssist = row.stability;
            if (row.nitroCapacity > 0f) data.NitroCapacity = row.nitroCapacity;
            if (row.nitroPower > 0f) data.NitroPowerMultiplier = row.nitroPower;
            if (row.engineHz != null && row.engineHz.Length >= 2)
            {
                data.EngineBaseHz = row.engineHz[0];
                data.EngineTopHz = row.engineHz[1];
            }
            data.EngineRasp = row.rasp;
            data.TurboWhistle = row.turbo;
            // Handling pass: every shipped row states these (see _comment).
            if (row.massKg > 0f) data.MassKg = row.massKg;
            if (row.drag > 0f) data.DragCoefficient = row.drag;
            if (row.rolling > 0f) data.RollingResistance = row.rolling;
            if (row.yawResponse > 0f) data.YawResponse = row.yawResponse;
            if (row.steerSpeed > 0f) data.SteerSpeed = row.steerSpeed;
            if (row.driftInitiateKmh > 0f) data.DriftInitiateSpeedKmh = row.driftInitiateKmh;
            if (row.driftBoost > 0f) data.DriftBoost = row.driftBoost;
            if (row.counterSteer > 0f) data.CounterSteerHelp = row.counterSteer;
            if (row.driftGripMult > 0f) data.DriftGripMultiplier = row.driftGripMult;
            if (row.nitroBurn > 0f) data.NitroBurnPerSec = row.nitroBurn;
            if (row.nitroRegenDrift > 0f) data.NitroRechargeDrift = row.nitroRegenDrift;
            if (row.nitroRegenAir > 0f) data.NitroRechargeAir = row.nitroRegenAir;
            data.AbsAssist = row.abs;
            if (row.power != null && row.power.Length >= 4 && row.power.Length % 2 == 0)
            {
                var keys = new Keyframe[row.power.Length / 2];
                for (int i = 0; i < keys.Length; i++)
                    keys[i] = new Keyframe(row.power[i * 2], row.power[i * 2 + 1]);
                data.PowerCurve = new AnimationCurve(keys);
            }
        }

        /// <summary>Fresh in-memory VehicleData for one roster id (or null).</summary>
        public static VehicleData BuildData(string vehicleId)
        {
            var row = FindInShippedRoster(vehicleId);
            if (row == null) return null;
            var data = ScriptableObject.CreateInstance<VehicleData>();
            ApplyRow(data, row);
            return data;
        }

        /// <summary>
        /// In-memory database fallback when the imported VehicleDatabase is
        /// missing (fresh checkout, skipped import): real roster, zero NREs.
        /// </summary>
        public static VehicleDatabase LoadOrBuildFallback()
        {
            var db = VehicleDatabase.Load();
            if (db != null && db.Vehicles != null && db.Vehicles.Count > 0) return db;
            var rows = Parse(LoadJsonText());
            if (rows.Count == 0) return null;
            db = ScriptableObject.CreateInstance<VehicleDatabase>();
            foreach (var row in rows)
            {
                var data = ScriptableObject.CreateInstance<VehicleData>();
                ApplyRow(data, row);
                db.Vehicles.Add(data);
            }
            Debug.LogWarning("[APEX] VehicleDatabase asset missing; running on in-memory roster fallback. Run APEX > Project Setup > Import Data.");
            return db;
        }

        /// <summary>
        /// Roster JSON text: generated Resources copy in players, source file
        /// in the editor. Tests (editor) always resolve the source file.
        /// </summary>
        public static string LoadJsonText()
        {
            var text = Resources.Load<TextAsset>("JSON/" + RosterResourceName);
            if (text != null) return text.text;
#if UNITY_EDITOR
            string src = System.IO.Path.Combine(
                Application.dataPath, "APEX/Data/Cars/roster.json");
            if (System.IO.File.Exists(src)) return System.IO.File.ReadAllText(src);
#endif
            return null;
        }
    }
}
