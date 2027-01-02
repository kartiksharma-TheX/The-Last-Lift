using NUnit.Framework;
using UnityEngine;
using Apex.Audio;

namespace Apex.Tests.EditMode
{
    /// <summary>
    /// Verifies the original procedural audio bank (#18): every clip valid,
    /// no clipping/DC, loops cycle without transients, synthesis is
    /// deterministic, and character parameters actually change the sound.
    /// </summary>
    public class SynthTests
    {
        [TearDown]
        public void Cleanup()
        {
            SynthEngine.ClearCache();
        }

        private static float[] Samples(AudioClip clip)
        {
            var data = new float[clip.samples];
            clip.GetData(data, 0);
            return data;
        }

        private static float MaxAbs(float[] d)
        {
            float m = 0f;
            foreach (float v in d)
            {
                float a = Mathf.Abs(v);
                if (a > m) m = a;
            }
            return m;
        }

        private static float Mean(float[] d)
        {
            double sum = 0;
            foreach (float v in d) sum += v;
            return (float)(sum / d.Length);
        }

        private static float Rms(float[] d)
        {
            double sum = 0;
            foreach (float v in d) sum += v * v;
            return Mathf.Sqrt((float)(sum / d.Length));
        }

        private static float MaxStep(float[] d)
        {
            float m = 0f;
            for (int i = 0; i < d.Length - 1; i++)
            {
                float s = Mathf.Abs(d[i + 1] - d[i]);
                if (s > m) m = s;
            }
            return m;
        }

        private static void AssertValidClip(AudioClip clip, string what)
        {
            Assert.IsNotNull(clip, what);
            Assert.AreEqual(SynthEngine.Rate, clip.frequency, what + " rate");
            Assert.AreEqual(1, clip.channels, what + " mono");
            Assert.Greater(clip.samples, 100, what + " length");
            Assert.IsTrue(clip.name.StartsWith("APEX_"), what + " original label, got " + clip.name);
        }

        [Test]
        public void All_Clips_Are_Valid()
        {
            AssertValidClip(SynthEngine.EngineLoop(0.35f, 0.4f, false), "engine");
            AssertValidClip(SynthEngine.EngineLoop(0.1f, 0f, true), "ev");
            AssertValidClip(SynthEngine.SkidLoop(), "skid");
            AssertValidClip(SynthEngine.WindLoop(), "wind");
            AssertValidClip(SynthEngine.NitroLoop(), "nitro");
            AssertValidClip(SynthEngine.Thud(0.8f, 42u), "thud");
            AssertValidClip(SynthEngine.ShiftBlip(), "shift");
            AssertValidClip(SynthEngine.Click(), "click");
            AssertValidClip(SynthEngine.Beep(440f, 0.25f), "beep");
            AssertValidClip(SynthEngine.WinSting(), "win");
            AssertValidClip(SynthEngine.LoseSting(), "lose");
            AssertValidClip(SynthEngine.Chime(), "chime");
            AssertValidClip(SynthEngine.DropSting(), "drop");
            AssertValidClip(SynthEngine.MenuMusic(), "menu");
            AssertValidClip(SynthEngine.RaceMusic(), "race");
            AssertValidClip(SynthEngine.RaceMusic2(), "race2");
            AssertValidClip(SynthEngine.BossMusic(), "boss");
            AssertValidClip(SynthEngine.VictoryMusic(), "victory");
            AssertValidClip(SynthEngine.GarageMusic(), "garage");
        }

        [Test]
        public void No_Clipping_And_No_DC_Offset()
        {
            AudioClip[] clips =
            {
                SynthEngine.EngineLoop(0.7f, 0.7f, false), SynthEngine.SkidLoop(),
                SynthEngine.WindLoop(), SynthEngine.NitroLoop(), SynthEngine.WinSting(),
                SynthEngine.MenuMusic(), SynthEngine.RaceMusic(), SynthEngine.RaceMusic2(),
                SynthEngine.BossMusic(), SynthEngine.VictoryMusic(), SynthEngine.GarageMusic(),
            };
            foreach (var clip in clips)
            {
                var d = Samples(clip);
                Assert.LessOrEqual(MaxAbs(d), 1f, clip.name + " clips");
                Assert.That(Mathf.Abs(Mean(d)), Is.LessThan(0.05f), clip.name + " DC");
                Assert.Greater(Rms(d), 0.01f, clip.name + " non-silent");
            }
        }

        [Test]
        public void Loops_Cycle_Without_Transients()
        {
            AudioClip[] loops =
            {
                SynthEngine.EngineLoop(0.5f, 0.5f, false),
                SynthEngine.EngineLoop(0.1f, 0f, true),
                SynthEngine.SkidLoop(), SynthEngine.WindLoop(), SynthEngine.NitroLoop(),
                SynthEngine.MenuMusic(), SynthEngine.RaceMusic(), SynthEngine.RaceMusic2(),
                SynthEngine.BossMusic(), SynthEngine.VictoryMusic(), SynthEngine.GarageMusic(),
            };
            foreach (var clip in loops)
            {
                var d = Samples(clip);
                float wrap = Mathf.Abs(d[0] - d[d.Length - 1]);
                // The wrap step must be no worse than the worst internal step:
                // musical downbeats are fine, digital clicks are not.
                Assert.LessOrEqual(wrap, MaxStep(d) * 1.05f + 0.001f, clip.name + " seamless");
            }
            // Integer-cycle engine beds are near-exact loops.
            var eng = Samples(SynthEngine.EngineLoop(0.5f, 0.5f, false));
            Assert.Less(Mathf.Abs(eng[0] - eng[eng.Length - 1]), 0.05f, "engine periodic");
        }

        [Test]
        public void Synthesis_Is_Deterministic()
        {
            var a = Samples(SynthEngine.EngineLoop(0.55f, 0.6f, false));
            SynthEngine.ClearCache();
            var b = Samples(SynthEngine.EngineLoop(0.55f, 0.6f, false));
            Assert.AreEqual(a.Length, b.Length);
            for (int i = 0; i < a.Length; i += 97)
                Assert.AreEqual(a[i], b[i], "engine sample " + i);

            var t1 = Samples(SynthEngine.Thud(0.7f, 99u));
            var t2 = Samples(SynthEngine.Thud(0.7f, 99u));
            for (int i = 0; i < t1.Length; i += 53)
                Assert.AreEqual(t1[i], t2[i], "thud sample " + i);
            var t3 = Samples(SynthEngine.Thud(0.7f, 100u));
            bool differs = false;
            for (int i = 0; i < t1.Length; i += 53)
                if (t1[i] != t3[i]) { differs = true; break; }
            Assert.IsTrue(differs, "seed changes thud");
        }

        [Test]
        public void Character_Changes_The_Sound()
        {
            var mild = Samples(SynthEngine.EngineLoop(0f, 0f, false));
            var wild = Samples(SynthEngine.EngineLoop(1f, 1f, false));
            bool differs = false;
            for (int i = 0; i < mild.Length; i += 61)
                if (mild[i] != wild[i]) { differs = true; break; }
            Assert.IsTrue(differs, "rasp/turbo reshape the engine");
            var ev = Samples(SynthEngine.EngineLoop(0.1f, 0f, true));
            differs = false;
            for (int i = 0; i < mild.Length; i += 61)
                if (mild[i] != ev[i]) { differs = true; break; }
            Assert.IsTrue(differs, "EV recipe differs from combustion");
        }

        [Test]
        public void Music_Loops_Differ_And_Match_Tempo_Math()
        {
            var menu = SynthEngine.MenuMusic();
            var race = SynthEngine.RaceMusic();
            Assert.AreNotEqual(menu.samples, race.samples, "distinct compositions");
            float menuSec = 4f * 4f * 60f / 90f;
            float raceSec = 8f * 4f * 60f / 140f;
            Assert.AreEqual(menuSec, menu.length, 0.05f, "menu 4 bars at 90bpm");
            Assert.AreEqual(raceSec, race.length, 0.05f, "race 8 bars at 140bpm");
            Assert.Greater(Rms(Samples(menu)), 0.02f, "menu audible");
            Assert.Greater(Rms(Samples(race)), 0.02f, "race audible");
        }

        [Test]
        public void Stings_Are_Distinct_And_Correct_Length()
        {
            var win = Samples(SynthEngine.WinSting());
            var lose = Samples(SynthEngine.LoseSting());
            var chime = Samples(SynthEngine.Chime());
            bool differs = win.Length != lose.Length;
            int n = win.Length < lose.Length ? win.Length : lose.Length;
            for (int i = 0; i < n && !differs; i += 41)
                if (win[i] != lose[i]) differs = true;
            Assert.IsTrue(differs, "win vs lose");
            Assert.AreEqual(1.2f, SynthEngine.WinSting().length, 0.02f);
            Assert.AreEqual(1.2f, SynthEngine.LoseSting().length, 0.02f);
            Assert.AreEqual(0.5f, SynthEngine.Chime().length, 0.02f);
            Assert.Greater(Rms(chime), 0.01f, "chime audible");
        }

        [Test]
        public void Thud_Scales_With_Power()
        {
            float soft = Rms(Samples(SynthEngine.Thud(0.05f, 7u)));
            float hard = Rms(Samples(SynthEngine.Thud(1f, 7u)));
            Assert.Greater(hard, soft * 1.5f, "impact scales thud");
        }

        [Test]
        public void Cache_Returns_Same_Instances()
        {
            var first = SynthEngine.RaceMusic();
            var second = SynthEngine.RaceMusic();
            Assert.AreSame(first, second, "music cached");
            SynthEngine.ClearCache();
            var third = SynthEngine.RaceMusic();
            Assert.AreNotSame(first, third, "cache cleared");
        }
    }
}
