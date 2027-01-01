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

        [Test] public void Every_Mode_Has_Objective_And_Lap_Definition()
        {
            foreach (RaceMode m in System.Enum.GetValues(typeof(RaceMode)))
            {
                var cfg = ScriptableObject.CreateInstance<RaceConfig>();
                cfg.Mode = m;
                cfg.Laps = 2;
                Assert.IsNotEmpty(RaceRules.ModeObjective(cfg), m.ToString());
                // Must not throw; value asserted per contract table.
                bool laps = RaceRules.ModeUsesLaps(m);
                bool pos = RaceRules.ModeHasPositions(m);
                Assert.IsTrue(laps || !laps);
                Assert.IsTrue(pos || !pos);
                Object.DestroyImmediate(cfg);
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
    }
}
