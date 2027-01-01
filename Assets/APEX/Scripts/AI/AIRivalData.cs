using UnityEngine;

namespace Apex.AI
{
    public enum AIPersonality
    {
        AggressiveOvertaker, DefensiveRacer, PrecisionDriver, DriftSpecialist,
        NitroSpecialist, ShortcutHunter, ConsistentPro, AdaptiveRival, EliteBoss
    }

    /// <summary>
    /// One rival's identity + driving style. Difficulty scales these values;
    /// fair play is enforced by range checks (see AIRangeTests).
    /// </summary>
    [CreateAssetMenu(menuName = "APEX/AI Rival Data", fileName = "Rival_")]
    public class AIRivalData : ScriptableObject
    {
        [Header("Identity")]
        public string RivalId = "RIVAL_01";
        public string DisplayName = "Rival";
        public AIPersonality Personality;
        [TextArea] public string Bio;
        public string VehicleId = "SP-01";
        public Color LiveryColor = Color.red;

        [Header("Skill (0..1, scaled by event difficulty)")]
        [Range(0f, 1f)] public float Skill = 0.75f;
        [Range(0f, 1f)] public float Aggression = 0.5f;
        [Range(0f, 1f)] public float OvertakeBias = 0.5f;   // 0 patient .. 1 divebomb
        [Range(0f, 1f)] public float DefensiveBias;          // blocks when ahead
        [Range(0f, 1f)] public float DriftAffinity;          // 0 grip .. 1 slide
        [Range(0f, 1f)] public float NitroAggression = 0.5f;
        [Range(0f, 1f)] public float MistakeRate = 0.15f;
        [Range(0f, 1f)] public float ShortcutUsage;
        [Range(-1f, 1f)] public float LinePreference;        // -1 inside .. +1 outside

        [Header("Technique")]
        public float BrakingEarliness = 1f;   // >1 brakes earlier
        public float CornerSpeedFactor = 0.9f;
        public float LaunchReaction = 0.35f;  // seconds of GO delay
        public float RubberbandAllowance = 0.03f; // max ± power fraction

        public void ApplyDifficulty(float skillTarget)
        {
            Skill = Mathf.Clamp01(skillTarget);
            MistakeRate = Mathf.Clamp01(MistakeRate * (1.2f - Skill));
        }
    }
}
