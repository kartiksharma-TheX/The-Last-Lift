using UnityEngine;
using Apex.Racing;

namespace Apex.Progression
{
    /// <summary>
    /// Deterministic, auditable reward tables. No randomness, no pay-to-win.
    /// Pure functions — covered by RewardsTests.
    /// </summary>
    public static class RewardsCalculator
    {
        // Position payout fractions of (win - base) + base.
        private static readonly float[] PositionFractions =
            { 1f, 0.72f, 0.55f, 0.42f, 0.33f, 0.27f, 0.22f, 0.18f };

        public struct Payout
        {
            public int Credits;
            public int Xp;
            public bool IsWin;
        }

        public static Payout Compute(RaceConfig cfg, int playerPosition, bool won,
            int score, float raceTime, bool abandoned)
        {
            var p = new Payout { IsWin = won };
            if (abandoned)
            {
                // Small consolation so quitting never soft-locks progress, but no win pay.
                p.Credits = Mathf.RoundToInt(cfg.BaseCredits * 0.25f);
                p.Xp = Mathf.RoundToInt(cfg.BaseXp * 0.25f);
                return p;
            }

            if (RaceRules.ModeHasPositions(cfg.Mode))
            {
                int idx = Mathf.Clamp(playerPosition - 1, 0, PositionFractions.Length - 1);
                float f = won ? 1f : PositionFractions[idx];
                p.Credits = Mathf.RoundToInt(cfg.BaseCredits + (cfg.WinCredits - cfg.BaseCredits) * f);
                p.Xp = Mathf.RoundToInt(cfg.BaseXp + (cfg.WinXp - cfg.BaseXp) * f);
            }
            else
            {
                // Score/time modes: win = full, else scaled by target progress.
                float progress = cfg.TargetScore > 0
                    ? Mathf.Clamp01(score / (float)cfg.TargetScore) : 0.5f;
                float f = won ? 1f : 0.3f + 0.5f * progress;
                p.Credits = Mathf.RoundToInt(cfg.BaseCredits + (cfg.WinCredits - cfg.BaseCredits) * f);
                p.Xp = Mathf.RoundToInt(cfg.BaseXp + (cfg.WinXp - cfg.BaseXp) * f);
            }

            // Difficulty bonus: +10% per difficulty tier above Rookie.
            float diffMult = 1f + Mathf.Max(0, cfg.Difficulty) * 0.1f;
            p.Credits = Mathf.RoundToInt(p.Credits * diffMult);
            p.Xp = Mathf.RoundToInt(p.Xp * diffMult);
            return p;
        }

        public static int XpForLevel(int level, int baseXp = 500, float growth = 1.35f)
        {
            if (level <= 1) return 0;
            return Mathf.RoundToInt(baseXp * Mathf.Pow(growth, level - 2));
        }

        public static int UpgradeCost(string category, int toLevel)
        {
            // Mirrors upgrades.json; code fallback if JSON unreadable.
            int[,] table =
            {
                { 1200, 2800, 5200, 9000, 15000 },  // engine
                { 1000, 2400, 4600, 8000, 13500 },  // turbo
                { 900, 2100, 4000, 7000, 12000 },   // transmission
                { 1100, 2600, 4800, 8500, 14000 },  // tyres
                { 900, 2100, 4000, 7000, 12000 },   // suspension
                { 800, 1900, 3600, 6300, 10500 },   // brakes
                { 1000, 2300, 4400, 7700, 13000 },  // nitro
            };
            int row = CategoryIndex(category);
            int col = Mathf.Clamp(toLevel - 1, 0, 4);
            return table[row, col];
        }

        public static int CategoryIndex(string category)
        {
            switch (category)
            {
                case "engine": return 0;
                case "turbo": return 1;
                case "transmission": return 2;
                case "tyres": return 3;
                case "suspension": return 4;
                case "brakes": return 5;
                case "nitro": return 6;
                default: return 0;
            }
        }
    }
}
