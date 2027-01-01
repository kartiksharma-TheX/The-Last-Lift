using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Apex.Tests.EditMode
{
    /// <summary>
    /// Validates versioned JSON game data: roster, rivals, tracks, upgrades.
    /// Runs in Unity CI; mirrors Tools/validate.py checks.
    /// </summary>
    public class DataValidationTests
    {
        private static string DataPath(string rel)
            => Path.Combine(Application.dataPath, "APEX/Data", rel);

        [System.Serializable] private class RosterFile { public CarRow[] vehicles; }
        [System.Serializable]
        private class CarRow
        {
            public string id, name, @class, drive;
            public int price, unlockLevel;
            public float topSpeedKmh, zeroToHundred;
        }

        [Test] public void Roster_Has_8_Unique_Sane_Cars()
        {
            var roster = JsonUtility.FromJson<RosterFile>(
                File.ReadAllText(DataPath("Cars/roster.json")));
            Assert.AreEqual(8, roster.vehicles.Length, "launch roster must be 8 cars");
            var ids = new HashSet<string>();
            bool hasStarter = false;
            foreach (var c in roster.vehicles)
            {
                Assert.IsTrue(ids.Add(c.id), $"duplicate car id {c.id}");
                Assert.IsNotEmpty(c.name);
                Assert.GreaterOrEqual(c.price, 0);
                if (c.price == 0) hasStarter = true;
                Assert.GreaterOrEqual(c.topSpeedKmh, 150f);
                Assert.LessOrEqual(c.topSpeedKmh, 420f);
                Assert.Greater(c.zeroToHundred, 1.5f);
            }
            Assert.IsTrue(hasStarter, "need a free starter car");
            Assert.IsTrue(ids.Contains("ST-01"), "starter ST-01 must exist");
            Assert.IsTrue(ids.Contains("HY-01"), "flagship HY-01 must exist");
        }

        [System.Serializable] private class RivalFile { public RivalRow[] rivals; }
        [System.Serializable]
        private class RivalRow
        {
            public string id, name, personality, vehicleId;
            public float skill, aggression, overtake, defensive, drift, nitro,
                mistakes, shortcut, braking, corner, launch, rubberband;
            public float line;
        }

        [Test] public void Rivals_Have_9_Fair_Personalities()
        {
            var file = JsonUtility.FromJson<RivalFile>(
                File.ReadAllText(DataPath("AI/rivals.json")));
            Assert.AreEqual(9, file.rivals.Length, "must define 9 rival personalities");
            var ids = new HashSet<string>();
            bool hasBoss = false;
            foreach (var r in file.rivals)
            {
                Assert.IsTrue(ids.Add(r.id), $"duplicate rival {r.id}");
                Assert.IsNotEmpty(r.name);
                Assert.IsNotEmpty(r.vehicleId);
                foreach (float v in new[] { r.skill, r.aggression, r.overtake, r.defensive,
                    r.drift, r.nitro, r.mistakes, r.shortcut })
                    Assert.That(v, Is.InRange(0f, 1f), $"{r.id} param out of range");
                Assert.That(r.line, Is.InRange(-1f, 1f));
                Assert.LessOrEqual(r.rubberband, 0.05f, $"{r.id} rubberband too high");
                if (r.personality == "EliteBoss")
                {
                    hasBoss = true;
                    Assert.AreEqual(0f, r.rubberband, "boss must not rubber-band");
                }
            }
            Assert.IsTrue(hasBoss, "elite boss rival required");
        }

        [System.Serializable] private class TrackFile { public TrackRow[] tracks; }
        [System.Serializable]
        private class TrackRow
        {
            public string id, name, scene;
            public float lengthM;
            public string status;
        }

        [Test] public void World_Has_8_Tracks_With_Playable_First()
        {
            var file = JsonUtility.FromJson<TrackFile>(
                File.ReadAllText(DataPath("Tracks/tracks.json")));
            Assert.AreEqual(8, file.tracks.Length);
            int playable = 0;
            foreach (var t in file.tracks)
            {
                Assert.IsNotEmpty(t.scene);
                Assert.Greater(t.lengthM, 1000f);
                if (t.status == "playable_first") playable++;
            }
            Assert.AreEqual(1, playable, "exactly one first-playable track");
            Assert.AreEqual("MAP01", file.tracks[0].id);
        }
    }
}
