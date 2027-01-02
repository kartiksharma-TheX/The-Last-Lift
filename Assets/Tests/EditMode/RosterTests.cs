using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Apex.Vehicle;

namespace Apex.Tests.EditMode
{
    /// <summary>
    /// Guards the roster source of truth (#6, #27): 12 stable vehicles, every
    /// handling key stated on every row, design rules (tiers, drift ladder,
    /// EV torque curve), and the shared JSON-to-data mapping.
    /// </summary>
    public class RosterTests
    {
        private readonly List<ScriptableObject> _assets = new List<ScriptableObject>();

        private static readonly string[] RequiredIds =
        {
            "ST-01", "ST-02", "SP-01", "SP-02",
            "HY-01", "TR-01", "CX-01", "CL-01",
            "KN-01", "KN-02", "KN-03", "KN-04",
        };

        private static readonly string[] HandlingKeys =
        {
            "massKg", "power", "drag", "rolling", "yawResponse", "steerSpeed",
            "driftInitiateKmh", "driftBoost", "counterSteer", "driftGripMult",
            "nitroBurn", "nitroRegenDrift", "nitroRegenAir", "abs",
        };

        [TearDown]
        public void Cleanup()
        {
            foreach (var asset in _assets)
                if (asset != null) Object.DestroyImmediate(asset);
            _assets.Clear();
        }

        private static int CountOccurrences(string haystack, string needle)
        {
            int n = 0;
            int at = 0;
            while (true)
            {
                int found = haystack.IndexOf(needle, at, System.StringComparison.Ordinal);
                if (found < 0) return n;
                n++;
                at = found + needle.Length;
            }
        }

        [Test]
        public void Roster_Has_12_Stable_Vehicles()
        {
            var rows = VehicleRoster.Parse(VehicleRoster.LoadJsonText());
            Assert.AreEqual(12, rows.Count, "roster is 12 cars");
            foreach (var id in RequiredIds)
                Assert.IsNotNull(VehicleRoster.Find(rows, id), "stable id " + id);
            var classes = new HashSet<VehicleClass>();
            foreach (var row in rows)
            {
                Assert.IsNotEmpty(row.name, row.id);
                Assert.IsTrue(System.Enum.IsDefined(typeof(VehicleClass), row.@class), row.id);
                Assert.IsTrue(System.Enum.IsDefined(typeof(Drivetrain), row.drive), row.id);
                classes.Add((VehicleClass)System.Enum.Parse(typeof(VehicleClass), row.@class));
            }
            Assert.AreEqual(8, classes.Count, "all 8 classes covered");
        }

        [Test]
        public void Every_Row_States_All_Handling_Keys()
        {
            // Raw-text presence: JsonUtility cannot tell "abs:false" from a
            // missing key, so the file itself must state each key 12 times.
            string json = VehicleRoster.LoadJsonText();
            Assert.IsNotNull(json, "roster JSON must resolve in-editor");
            foreach (var key in HandlingKeys)
                Assert.AreEqual(12, CountOccurrences(json, "\"" + key + "\""), "key " + key);
        }

        [Test]
        public void Design_Rules_Hold()
        {
            var rows = VehicleRoster.Parse(VehicleRoster.LoadJsonText());
            var byId = new Dictionary<string, RosterVehicleRow>();
            foreach (var row in rows) byId[row.id] = row;

            // Speed tiers: Hyper > Concept > Track > Electric > Super > Classic > Tuned > Street.
            string[] tier = { "HY-01", "CX-01", "TR-01", "SP-02", "SP-01", "CL-01", "ST-02", "ST-01" };
            for (int i = 0; i < tier.Length - 1; i++)
                Assert.Greater(byId[tier[i]].topSpeedKmh, byId[tier[i + 1]].topSpeedKmh,
                    tier[i] + " faster than " + tier[i + 1]);

            // Drift ladder: Tuned initiates easiest, Track most reluctantly.
            Assert.AreEqual(55f, byId["ST-02"].driftInitiateKmh, 0.01f);
            Assert.AreEqual(95f, byId["TR-01"].driftInitiateKmh, 0.01f);
            foreach (var row in rows)
                Assert.That(row.driftInitiateKmh, Is.InRange(50f, 100f), row.id);

            // Classic: no ABS, loosest stability, heaviest steering response.
            Assert.IsFalse(byId["CL-01"].abs, "classic has no ABS");
            Assert.Less(byId["CL-01"].stability, 0.5f);
            float minYaw = float.MaxValue;
            foreach (var row in rows) minYaw = Mathf.Min(minYaw, row.yawResponse);
            Assert.AreEqual(minYaw, byId["CL-01"].yawResponse, 0.001f, "classic laziest yaw");

            // EV: flat instant-torque curve (power holds 1.0 through 0.6).
            var evPower = byId["SP-02"].power;
            Assert.GreaterOrEqual(evPower.Length, 4);
            Assert.AreEqual(1f, evPower[3], 0.001f, "EV torque flat to 60% speed");

            // Starter is free; everyone else costs credits.
            Assert.AreEqual(0, byId["ST-01"].price);
            foreach (var row in rows)
                if (row.id != "ST-01") Assert.Greater(row.price, 0, row.id);
        }

        [Test]
        public void ApplyRow_Maps_All_Fields()
        {
            var rows = VehicleRoster.Parse(VehicleRoster.LoadJsonText());
            var data = ScriptableObject.CreateInstance<VehicleData>();
            _assets.Add(data);
            VehicleRoster.ApplyRow(data, VehicleRoster.Find(rows, "HY-01"));
            Assert.AreEqual("HY-01", data.VehicleId);
            Assert.AreEqual(VehicleClass.Hyper, data.Class);
            Assert.AreEqual(1250f, data.MassKg, 0.01f);
            Assert.AreEqual(0.28f, data.DragCoefficient, 0.001f);
            Assert.AreEqual(2.3f, data.YawResponse, 0.001f);
            Assert.AreEqual(90f, data.DriftInitiateSpeedKmh, 0.01f);
            Assert.AreEqual(0.42f, data.DriftGripMultiplier, 0.001f);
            Assert.AreEqual(26f, data.NitroBurnPerSec, 0.01f);
            Assert.IsTrue(data.AbsAssist);
            Assert.AreEqual(0.22f, data.PowerCurve.Evaluate(0.95f), 0.02f, "hyper curve top");

            var classic = ScriptableObject.CreateInstance<VehicleData>();
            _assets.Add(classic);
            VehicleRoster.ApplyRow(classic, VehicleRoster.Find(rows, "CL-01"));
            Assert.IsFalse(classic.AbsAssist, "classic ABS off");
            Assert.AreEqual(1.8f, classic.YawResponse, 0.001f);
        }

        [Test]
        public void Sparse_Rows_Keep_Healthy_Defaults()
        {
            var data = ScriptableObject.CreateInstance<VehicleData>();
            _assets.Add(data);
            float mass = data.MassKg;
            float yaw = data.YawResponse;
            VehicleRoster.ApplyRow(data, new RosterVehicleRow());
            Assert.AreEqual(mass, data.MassKg, 0.001f, "mass default kept");
            Assert.AreEqual(yaw, data.YawResponse, 0.001f, "yaw default kept");
            Assert.IsNotNull(data.PowerCurve, "curve default kept");
            // abs has no missing-key default by design: rows must state it
            // (enforced by Every_Row_States_All_Handling_Keys).
            Assert.IsFalse(data.AbsAssist);
        }

        [Test]
        public void BuildData_Resolves_All_12()
        {
            foreach (var id in RequiredIds)
            {
                var data = VehicleRoster.BuildData(id);
                Assert.IsNotNull(data, id);
                _assets.Add(data);
                Assert.AreEqual(id, data.VehicleId);
            }
        }
    }
}
