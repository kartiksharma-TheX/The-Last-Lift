using UnityEngine;

namespace Apex.Racing
{
    public enum RaceMode
    {
        Career, ClassicCircuit, Sprint, Elimination, TimeTrial, CheckpointRush,
        DriftChallenge, NitroChallenge, RivalShowdown, Championship,
        FinalBoss, DailyChallenge, SpecialEvent
    }

    /// <summary>
    /// One playable event: mode + rules + field + rewards. Career chapters,
    /// championships and dailies are all built from these assets.
    /// </summary>
    [CreateAssetMenu(menuName = "APEX/Race Config", fileName = "Race_")]
    public class RaceConfig : ScriptableObject
    {
        [Header("Identity")]
        public string EventId = "EVT_TOKYO_01";
        public string DisplayName = "Tokyo Neon Sprint";
        public string TrackScene = "Race_TokyoNeon";
        public string TrackId = "MAP01";
        public string WeatherId = string.Empty;
        public RaceMode Mode = RaceMode.ClassicCircuit;
        public bool IsNight = true;

        [Header("Rules")]
        public int Laps = 2;
        public int AiCount = 5;
        public int Difficulty = 2; // 0 Rookie .. 4 Apex
        public float TimeLimitSec; // 0 = none
        public float EliminationIntervalSec = 20f;
        public int TargetScore;    // drift / nitro challenges
        public float CheckpointBonusSec = 30f;
        public int StartCheckpointTimeSec = 60;

        [Header("Field")]
        public string[] RivalIds;  // empty = auto-fill by difficulty
        public string RequiredCarClass = string.Empty; // empty = any
        public int RecommendedLevel = 1;

        [Header("Rewards")]
        public int WinCredits = 2500;
        public int BaseCredits = 600;
        public int WinXp = 400;
        public int BaseXp = 120;
        public string UnlockCarId = string.Empty;
        public string UnlockTrackId = string.Empty;

        public bool IsLoopMode()
        {
            return Mode != RaceMode.Sprint && Mode != RaceMode.RivalShowdown
                && Mode != RaceMode.DriftChallenge;
        }
    }
}
