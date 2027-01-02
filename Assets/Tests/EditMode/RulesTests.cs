using NUnit.Framework;
using UnityEngine;
using Apex.Racing;

namespace Apex.Tests.EditMode
{
    /// <summary>EditMode tests for the deterministic race-rules tables.</summary>
    public class RulesTests
    {
        [Test] public void Points_Descend_With_Position()
        {
            int prev = int.MaxValue;
            for (int i = 1; i <= 10; i++)
            {
                int p = RaceRules.PointsForPosition(i, 8);
                Assert.LessOrEqual(p, prev, $"position {i}");
                Assert.Greater(p, 0);
                prev = p;
            }
            Assert.AreEqual(25, RaceRules.PointsForPosition(1, 8));
        }

        [Test] public void Rubberband_Zero_For_TimeTrial_And_Boss()
        {
            Assert.AreEqual(0f, RaceRules.RubberbandAllowance(RaceMode.TimeTrial, 4));
            Assert.AreEqual(0f, RaceRules.RubberbandAllowance(RaceMode.FinalBoss, 4));
        }

        [Test] public void Rubberband_Within_Fair_Bounds()
        {
            foreach (RaceMode m in System.Enum.GetValues(typeof(RaceMode)))
                for (int d = 0; d <= 4; d++)
                {
                    float r = RaceRules.RubberbandAllowance(m, d);
                    Assert.GreaterOrEqual(r, 0f);
                    Assert.LessOrEqual(r, 0.05f, $"{m} d{d}");
                }
        }

        [Test] public void Elimination_Interval_Clamped()
        {
            var cfg = ScriptableObject.CreateInstance<RaceConfig>();
            cfg.EliminationIntervalSec = 25f;
            for (int d = 0; d <= 4; d++)
            {
                cfg.Difficulty = d;
                float t = RaceRules.EliminationInterval(cfg);
                Assert.GreaterOrEqual(t, 12f);
                Assert.LessOrEqual(t, 30f);
            }
            Object.DestroyImmediate(cfg);
        }

        [Test] public void Every_Mode_Has_Objective_And_Count_Is_13()
        {
            var modes = System.Enum.GetValues(typeof(RaceMode));
            Assert.AreEqual(13, modes.Length, "launch mode roster is 13");
            foreach (RaceMode m in modes)
            {
                var cfg = ScriptableObject.CreateInstance<RaceConfig>();
                cfg.Mode = m;
                cfg.Laps = 2;
                cfg.TargetScore = 5000;
                Assert.IsNotEmpty(RaceRules.ModeObjective(cfg), m.ToString());
                Object.DestroyImmediate(cfg);
            }
        }

        [Test] public void Lap_And_Position_Contract_Per_Mode()
        {
            // Exact contract: which modes run laps, which rank positions.
            // Any change here must be a conscious design decision.
            var laps = new System.Collections.Generic.HashSet<RaceMode>
            {
                RaceMode.ClassicCircuit, RaceMode.Career, RaceMode.Elimination,
                RaceMode.TimeTrial, RaceMode.Championship, RaceMode.FinalBoss,
                RaceMode.CheckpointRush,
            };
            var noPositions = new System.Collections.Generic.HashSet<RaceMode>
            {
                RaceMode.TimeTrial, RaceMode.DriftChallenge,
                RaceMode.NitroChallenge, RaceMode.CheckpointRush,
            };
            foreach (RaceMode m in System.Enum.GetValues(typeof(RaceMode)))
            {
                Assert.AreEqual(laps.Contains(m), RaceRules.ModeUsesLaps(m),
                    $"laps contract: {m}");
                Assert.AreEqual(!noPositions.Contains(m), RaceRules.ModeHasPositions(m),
                    $"positions contract: {m}");
            }
        }

        [Test] public void Difficulty_Skill_Monotonic()
        {
            float prev = 0f;
            for (int d = 0; d <= 4; d++)
            {
                float s = RaceRules.DifficultyAiSkill(d);
                Assert.Greater(s, prev);
                Assert.GreaterOrEqual(s, 0.5f);
                Assert.LessOrEqual(s, 1f);
                prev = s;
            }
        }

        [Test] public void Drift_Score_Scales_With_Combo()
        {
            int base0 = RaceRules.DriftScore(50f, 1f, 0f);
            int combo = RaceRules.DriftScore(50f, 1f, 5f);
            Assert.Greater(combo, base0);
            Assert.Greater(base0, 0);
        }

        [Test] public void Points_Table_Is_F1_Style_Top8()
        {
            int[] expect = { 25, 18, 15, 12, 10, 8, 6, 4 };
            for (int i = 0; i < expect.Length; i++)
                Assert.AreEqual(expect[i], RaceRules.PointsForPosition(i + 1, 8), $"P{i + 1}");
            Assert.GreaterOrEqual(RaceRules.PointsForPosition(9, 10), 1, "stragglers score >= 1");
        }

        [Test] public void CheckpointClock_Decays_But_Floors_At_8s()
        {
            var cfg = ScriptableObject.CreateInstance<RaceConfig>();
            cfg.CheckpointBonusSec = 30f;
            float first = RaceRules.CheckpointClock(cfg, 0);
            float tenth = RaceRules.CheckpointClock(cfg, 10);
            Assert.AreEqual(30f, first, 0.01f);
            Assert.Less(tenth, first, "decays to keep tension");
            Assert.AreEqual(8f, RaceRules.CheckpointClock(cfg, 500), 0.01f, "floors at 8s");
            Object.DestroyImmediate(cfg);
        }
    }
}
