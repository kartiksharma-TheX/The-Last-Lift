using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Apex.AI;

namespace Apex.Tests.EditMode
{
    /// <summary>
    /// Fair-play verification for the 9 AI personalities: technique params in
    /// sane bounds, every personality leads its signature stat, the boss is
    /// elite but unassisted, and difficulty scaling clamps correctly.
    /// Complements DataValidationTests (which covers 0..1 ranges + ids).
    /// </summary>
    public class AIRangeTests
    {
        [Serializable] private class RivalFile { public RivalRow[] rivals; }
        [Serializable]
        private class RivalRow
        {
            public string id, name, personality, vehicleId;
            public float skill, aggression, overtake, defensive, drift, nitro,
                mistakes, shortcut, braking, corner, launch, rubberband;
            public float line;
        }

        private static RivalFile Load() => JsonUtility.FromJson<RivalFile>(
            File.ReadAllText(Path.Combine(Application.dataPath, "APEX/Data/AI/rivals.json")));

        private static RivalRow Leader(RivalRow[] rivals, Func<RivalRow, float> stat, bool max = true) =>
            max ? rivals.OrderByDescending(stat).First() : rivals.OrderBy(stat).First();

        [Test]
        public void Technique_Params_Within_Sane_Bounds()
        {
            var rivals = Load().rivals;
            foreach (var r in rivals)
            {
                Assert.That(r.braking, Is.InRange(0.5f, 1.5f), $"{r.id} braking earliness");
                Assert.That(r.corner, Is.InRange(0.5f, 1.2f), $"{r.id} corner speed factor");
                Assert.That(r.launch, Is.InRange(0f, 1.0f), $"{r.id} launch reaction");
                Assert.That(r.skill, Is.InRange(0.3f, 1.0f), $"{r.id} min competence");
                Assert.LessOrEqual(r.mistakes, 0.6f, $"{r.id} mistake cap");
            }
        }

        [Test]
        public void Each_Personality_Leads_Its_Specialty()
        {
            var rivals = Load().rivals;
            Assert.AreEqual("AggressiveOvertaker", Leader(rivals, r => r.aggression).personality);
            Assert.AreEqual("AggressiveOvertaker", Leader(rivals, r => r.overtake).personality);
            Assert.AreEqual("DefensiveRacer", Leader(rivals, r => r.defensive).personality);
            Assert.AreEqual("PrecisionDriver", Leader(rivals, r => r.braking).personality);
            Assert.AreEqual("PrecisionDriver", Leader(rivals, r => r.drift, max: false).personality,
                "precision driver slides least");
            Assert.AreEqual("DriftSpecialist", Leader(rivals, r => r.drift).personality);
            Assert.AreEqual("NitroSpecialist", Leader(rivals, r => r.nitro).personality);
            Assert.AreEqual("ShortcutHunter", Leader(rivals, r => r.shortcut).personality);
        }

        [Test]
        public void ConsistentPro_Is_Clean_And_Adaptive_Has_No_Weakness()
        {
            var rivals = Load().rivals;
            var pro = rivals.First(r => r.personality == "ConsistentPro");
            Assert.LessOrEqual(pro.mistakes, 0.10f, "pro rarely errs");
            Assert.GreaterOrEqual(pro.skill, 0.80f);

            var adaptive = rivals.First(r => r.personality == "AdaptiveRival");
            foreach (float v in new[] { adaptive.skill, adaptive.aggression, adaptive.overtake,
                adaptive.defensive, adaptive.drift, adaptive.nitro, adaptive.shortcut })
                Assert.GreaterOrEqual(v, 0.25f, "adaptive has no glaring weakness");
        }

        [Test]
        public void Boss_Is_Elite_And_Unassisted()
        {
            var rivals = Load().rivals;
            Assert.AreEqual("EliteBoss", Leader(rivals, r => r.skill).personality);
            Assert.AreEqual("EliteBoss", Leader(rivals, r => r.corner).personality);
            Assert.AreEqual("EliteBoss", Leader(rivals, r => r.mistakes, max: false).personality);
            var boss = rivals.First(r => r.personality == "EliteBoss");
            Assert.AreEqual(0f, boss.rubberband, "boss gets no rubber-band");
        }

        [Test]
        public void ApplyDifficulty_Clamps_And_Scales_Mistakes()
        {
            var rival = ScriptableObject.CreateInstance<AIRivalData>();
            try
            {
                rival.MistakeRate = 0.2f;
                rival.ApplyDifficulty(0.9f);
                Assert.AreEqual(0.9f, rival.Skill);
                Assert.Less(rival.MistakeRate, 0.2f, "higher skill, fewer mistakes");

                rival.ApplyDifficulty(2f);
                Assert.AreEqual(1f, rival.Skill, "clamped");
                rival.ApplyDifficulty(-1f);
                Assert.AreEqual(0f, rival.Skill, "clamped");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(rival);
            }
        }
    }
}
