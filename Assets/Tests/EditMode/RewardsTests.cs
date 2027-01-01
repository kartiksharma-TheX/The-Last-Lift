using NUnit.Framework;
using Apex.Progression;
using Apex.Racing;
using UnityEngine;

namespace Apex.Tests.EditMode
{
    /// <summary>Reward determinism + economy sanity (no randomness allowed).</summary>
    public class RewardsTests
    {
        private RaceConfig _cfg;

        [SetUp]
        public void Setup()
        {
            _cfg = ScriptableObject.CreateInstance<RaceConfig>();
            _cfg.Mode = RaceMode.ClassicCircuit;
            _cfg.WinCredits = 2500;
            _cfg.BaseCredits = 600;
            _cfg.WinXp = 400;
            _cfg.BaseXp = 120;
            _cfg.Difficulty = 2;
        }

        [TearDown]
        public void Teardown() => Object.DestroyImmediate(_cfg);

        [Test] public void Same_Inputs_Same_Payout()
        {
            var a = RewardsCalculator.Compute(_cfg, 2, false, 0, 120f, false);
            var b = RewardsCalculator.Compute(_cfg, 2, false, 0, 120f, false);
            Assert.AreEqual(a.Credits, b.Credits);
            Assert.AreEqual(a.Xp, b.Xp);
        }

        [Test] public void Win_Pays_More_Than_Loss()
        {
            var win = RewardsCalculator.Compute(_cfg, 1, true, 0, 100f, false);
            var mid = RewardsCalculator.Compute(_cfg, 4, false, 0, 120f, false);
            Assert.Greater(win.Credits, mid.Credits);
            Assert.Greater(win.Xp, mid.Xp);
        }

        [Test] public void Abandoned_Pays_Consolation_Only()
        {
            var ab = RewardsCalculator.Compute(_cfg, 8, false, 0, 30f, true);
            var last = RewardsCalculator.Compute(_cfg, 8, false, 0, 200f, false);
            Assert.Less(ab.Credits, last.Credits);
            Assert.Greater(ab.Credits, 0);
        }

        [Test] public void Difficulty_Increases_Payout()
        {
            _cfg.Difficulty = 0;
            var easy = RewardsCalculator.Compute(_cfg, 1, true, 0, 100f, false);
            _cfg.Difficulty = 4;
            var hard = RewardsCalculator.Compute(_cfg, 1, true, 0, 100f, false);
            Assert.Greater(hard.Credits, easy.Credits);
        }

        [Test] public void Xp_Curve_Monotonic_And_Positive()
        {
            int prev = 0;
            for (int lvl = 2; lvl <= 50; lvl++)
            {
                int need = RewardsCalculator.XpForLevel(lvl);
                Assert.Greater(need, 0);
                Assert.GreaterOrEqual(need, prev);
                prev = need;
            }
        }

        [Test] public void Upgrade_Costs_Increase_Per_Level()
        {
            string[] cats = { "engine", "turbo", "transmission", "tyres", "suspension", "brakes", "nitro" };
            foreach (var c in cats)
            {
                int prev = 0;
                for (int lvl = 1; lvl <= 5; lvl++)
                {
                    int cost = RewardsCalculator.UpgradeCost(c, lvl);
                    Assert.Greater(cost, prev, $"{c} lvl{lvl}");
                    prev = cost;
                }
            }
        }
    }
}
