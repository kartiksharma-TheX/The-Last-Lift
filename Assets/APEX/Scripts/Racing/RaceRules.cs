using UnityEngine;

namespace Apex.Racing
{
    /// <summary>
    /// Deterministic rules tables for all 13 modes: points, elimination timing,
    /// checkpoint-rush clocks, drift/nitro scoring, championship points.
    /// Pure functions — fully unit-testable, no scene state.
    /// </summary>
    public static class RaceRules
    {
        // Position points (8-deep) used by Circuit/Sprint/Showdown/Championship legs.
        private static readonly int[] PositionPoints = { 25, 18, 15, 12, 10, 8, 6, 4 };

        public static int PointsForPosition(int position, int fieldSize)
        {
            if (position < 1) position = 1;
            if (position <= PositionPoints.Length) return PositionPoints[position - 1];
            return Mathf.Max(1, 5 - (position - PositionPoints.Length));
        }

        public static bool ModeUsesLaps(RaceMode mode)
        {
            switch (mode)
            {
                case RaceMode.ClassicCircuit:
                case RaceMode.Career:
                case RaceMode.Elimination:
                case RaceMode.TimeTrial:
                case RaceMode.Championship:
                case RaceMode.FinalBoss:
                case RaceMode.CheckpointRush:
                    return true;
                default:
                    return false;
            }
        }

        public static bool ModeHasPositions(RaceMode mode)
        {
            switch (mode)
            {
                case RaceMode.TimeTrial:
                case RaceMode.DriftChallenge:
                case RaceMode.NitroChallenge:
                case RaceMode.CheckpointRush:
                    return false;
                default:
                    return true;
            }
        }

        public static float EliminationInterval(RaceConfig cfg)
        {
            // Tighter intervals at higher difficulty, clamped for fairness.
            float baseT = cfg.EliminationIntervalSec > 0f ? cfg.EliminationIntervalSec : 25f;
            return Mathf.Clamp(baseT - cfg.Difficulty * 1.5f, 12f, 30f);
        }

        public static float CheckpointClock(RaceConfig cfg, int gatesPassed)
        {
            // Each gate adds bonus time, slightly decaying to keep tension.
            float bonus = cfg.CheckpointBonusSec * Mathf.Pow(0.96f, gatesPassed);
            return Mathf.Max(8f, bonus);
        }

        public static int DriftScore(float driftRate, float dt, float combo)
        {
            return Mathf.RoundToInt(driftRate * dt * (1f + combo * 0.1f));
        }

        public static float DifficultyAiSkill(int difficulty)
        {
            switch (difficulty)
            {
                case 0: return 0.55f;
                case 1: return 0.68f;
                case 2: return 0.78f;
                case 3: return 0.88f;
                case 4: return 0.95f;
                default: return 0.78f;
            }
        }

        public static float RubberbandAllowance(RaceMode mode, int difficulty)
        {
            // Strictly limited: only career/championship, never time trial/boss.
            if (mode == RaceMode.TimeTrial || mode == RaceMode.FinalBoss) return 0f;
            if (mode == RaceMode.Career || mode == RaceMode.Championship)
                return 0.02f + difficulty * 0.005f; // 2%..4% power clamp
            return 0.02f;
        }

        public static string ModeObjective(RaceConfig cfg)
        {
            switch (cfg.Mode)
            {
                case RaceMode.ClassicCircuit: return $"Finish {cfg.Laps} laps in the top 3";
                case RaceMode.Career: return "Win the event to advance the tour";
                case RaceMode.Sprint: return "Reach the finish line first";
                case RaceMode.Elimination: return "Survive — last place is eliminated";
                case RaceMode.TimeTrial: return "Set your best lap time";
                case RaceMode.CheckpointRush: return "Beat the clock through every gate";
                case RaceMode.DriftChallenge: return $"Score {cfg.TargetScore} drift points";
                case RaceMode.NitroChallenge: return $"Score {cfg.TargetScore} nitro points";
                case RaceMode.RivalShowdown: return "Defeat your rival head-to-head";
                case RaceMode.Championship: return "Score series points across events";
                case RaceMode.FinalBoss: return "Defeat the elite final rival";
                case RaceMode.DailyChallenge: return "One scored entry — make it count";
                case RaceMode.SpecialEvent: return "Complete the special objectives";
                default: return "Win the race";
            }
        }
    }
}
