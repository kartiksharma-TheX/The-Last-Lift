using System.Collections.Generic;
using UnityEngine;

namespace Apex.Audio
{
    /// <summary>
    /// Original procedural audio factory: every clip the game plays is
    /// synthesized here in code — per-car engine loops, skid/wind/nitro beds,
    /// impact/UI/event one-shots, and two composed music loops. Zero external
    /// assets, zero licence baggage, ~3MB runtime, fully deterministic (#18).
    /// Loops use integer-cycle partials + tail crossfades so they cycle
    /// click-free; music is rendered bar-exact for the same reason.
    /// </summary>
    public static class SynthEngine
    {
        public const int Rate = 22050;

        private delegate void FillFn(float[] data);

        private sealed class Rng
        {
            private uint _s;
            public Rng(uint seed) { _s = seed == 0 ? 1u : seed; }
            public float Next()
            {
                _s ^= _s << 13; _s ^= _s >> 17; _s ^= _s << 5;
                return (_s >> 8) / 16777216f * 2f - 1f;
            }
        }

        private static readonly Dictionary<string, AudioClip> Clips = new Dictionary<string, AudioClip>();

        public static void ClearCache()
        {
            foreach (var pair in Clips)
            {
                if (pair.Value != null)
                {
#if UNITY_EDITOR
                    Object.DestroyImmediate(pair.Value);
#else
                    Object.Destroy(pair.Value);
#endif
                }
            }
            Clips.Clear();
        }

        private static AudioClip Render(string name, float seconds, FillFn fill)
        {
            int len = Mathf.Max(1, Mathf.RoundToInt(seconds * Rate));
            var clip = AudioClip.Create(name, len, 1, Rate, false);
            float[] data = new float[len];
            fill(data);
            // Safety: hard-normalize any overshoot, kill DC offset.
            float peak = 0.0001f;
            double sum = 0;
            for (int i = 0; i < len; i++) { sum += data[i]; float a = Mathf.Abs(data[i]); if (a > peak) peak = a; }
            float dc = (float)(sum / len);
            float gain = peak > 0.98f ? 0.98f / peak : 1f;
            for (int i = 0; i < len; i++) data[i] = (data[i] - dc) * gain;
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip Cached(string key, string name, float seconds, FillFn fill)
        {
            if (Clips.TryGetValue(key, out var clip) && clip != null) return clip;
            clip = Render(name, seconds, fill);
            Clips[key] = clip;
            return clip;
        }

        /// <summary>
        /// Tail crossfade toward the head: the loop's last samples blend from
        /// tail content into head content, so the wrap plays as continuous
        /// texture instead of a transient. For noise beds only — pitched loops
        /// below are integer-cycle exact, and music decays bar-exact.
        /// </summary>
        private static void Seam(float[] data, float fadeSec)
        {
            int fade = Mathf.Min(data.Length / 4, Mathf.RoundToInt(fadeSec * Rate));
            for (int i = 0; i < fade; i++)
            {
                float k = i / (float)fade;
                float gOut = Mathf.Cos(k * Mathf.PI * 0.5f);
                float gIn = Mathf.Sin(k * Mathf.PI * 0.5f);
                int tail = data.Length - fade + i;
                data[tail] = data[tail] * gOut + data[i] * gIn;
            }
        }

        private static float NoteHz(int midi)
        {
            return 440f * Mathf.Pow(2f, (midi - 69) / 12f);
        }

        // ---------------- loops ----------------

        /// <summary>
        /// 1s engine bed rendered at 110Hz base; the bridge pitch-shifts it
        /// across the car's rpm range. Integer partials only = seamless.
        /// </summary>
        public static AudioClip EngineLoop(float rasp, float turbo, bool electric)
        {
            rasp = Mathf.Clamp01(rasp);
            turbo = Mathf.Clamp01(turbo);
            string key = "eng_" + Mathf.RoundToInt(rasp * 100f) + "_" + Mathf.RoundToInt(turbo * 100f) + "_" + (electric ? 1 : 0);
            return Cached(key, "APEX_EngineLoop", 1f, data =>
            {
                float f0 = 110f;
                for (int i = 0; i < data.Length; i++)
                {
                    float t = i / (float)Rate;
                    float ph = 2f * Mathf.PI * f0 * t;
                    float s;
                    if (electric)
                    {
                        float whine = Mathf.Sin(ph * 12f) * 0.10f;
                        float wobble = 0.85f + 0.15f * Mathf.Sin(2f * Mathf.PI * 5f * t); // 5 cycles/loop
                        s = (Mathf.Sin(ph) * 0.55f + Mathf.Sin(ph * 2f) * 0.18f + whine) * wobble;
                    }
                    else
                    {
                        s = Mathf.Sin(ph) * 0.50f
                          + Mathf.Sin(ph * 2f) * 0.25f * (0.4f + rasp)
                          + Mathf.Sin(ph * 0.5f) * 0.35f
                          + Mathf.Sin(ph * 3f) * 0.12f * rasp
                          + Mathf.Sin(ph * 4f) * 0.07f * rasp
                          + Mathf.Sin(ph * 8f + 1.3f) * 0.05f * turbo;
                    }
                    data[i] = s * 0.6f;
                }
            });
        }

        public static AudioClip SkidLoop()
        {
            return Cached("skid", "APEX_SkidLoop", 0.5f, data =>
            {
                var rng = new Rng(1234);
                float last = 0f;
                for (int i = 0; i < data.Length; i++)
                {
                    float white = rng.Next();
                    last = last * 0.86f + white * 0.14f;
                    data[i] = last * 2.2f;
                }
                Seam(data, 0.05f);
            });
        }

        public static AudioClip WindLoop()
        {
            return Cached("wind", "APEX_WindLoop", 1f, data =>
            {
                var rng = new Rng(777);
                float last = 0f;
                for (int i = 0; i < data.Length; i++)
                {
                    float t = i / (float)Rate;
                    float white = rng.Next();
                    last = last * 0.965f + white * 0.035f; // deep rumble bed
                    float swell = 0.8f + 0.2f * Mathf.Sin(2f * Mathf.PI * 1f * t); // 1 cycle/loop
                    data[i] = last * 4f * swell;
                }
                Seam(data, 0.08f);
            });
        }

        public static AudioClip NitroLoop()
        {
            return Cached("nitro", "APEX_NitroLoop", 0.5f, data =>
            {
                var rng = new Rng(4242);
                float last = 0f;
                for (int i = 0; i < data.Length; i++)
                {
                    float t = i / (float)Rate;
                    float white = rng.Next();
                    last = last * 0.90f + white * 0.10f;
                    float growl = Mathf.Sin(2f * Mathf.PI * 56f * t) * 0.5f; // 28 cycles/loop
                    data[i] = last * 1.6f + growl;
                }
                Seam(data, 0.05f);
            });
        }

        // ---------------- one-shots ----------------

        public static AudioClip Thud(float power, uint seed)
        {
            power = Mathf.Clamp01(power);
            return Render("APEX_Thud", 1f / 6f, data =>
            {
                var rng = new Rng(seed);
                for (int i = 0; i < data.Length; i++)
                {
                    float k = i / (float)data.Length;
                    float env = (1f - k) * (1f - k);
                    float s = Mathf.Sin(2f * Mathf.PI * (90f - 50f * k) * i / Rate) * 0.8f
                            + rng.Next() * 0.3f * (1f - k);
                    data[i] = s * env * (0.4f + power);
                }
            });
        }

        public static AudioClip ShiftBlip()
        {
            return Cached("shift", "APEX_Shift", 0.12f, data =>
            {
                for (int i = 0; i < data.Length; i++)
                {
                    float k = i / (float)data.Length;
                    float hz = 300f + 400f * k;
                    float s = Mathf.Sin(2f * Mathf.PI * hz * i / Rate) * (1f - k);
                    data[i] = s * 0.5f;
                }
            });
        }

        public static AudioClip Click()
        {
            return Cached("click", "APEX_UiClick", 0.05f, data =>
            {
                for (int i = 0; i < data.Length; i++)
                {
                    float k = i / (float)data.Length;
                    data[i] = Mathf.Sin(2f * Mathf.PI * 1200f * i / Rate) * (1f - k) * 0.5f;
                }
            });
        }

        public static AudioClip Beep(float hz, float seconds)
        {
            string key = "beep_" + Mathf.RoundToInt(hz) + "_" + Mathf.RoundToInt(seconds * 100f);
            return Cached(key, "APEX_Beep", seconds, data =>
            {
                for (int i = 0; i < data.Length; i++)
                {
                    float k = i / (float)data.Length;
                    float env = Mathf.Sin(k * Mathf.PI);
                    data[i] = (Mathf.Sin(2f * Mathf.PI * hz * i / Rate) * 0.6f
                             + Mathf.Sin(4f * Mathf.PI * hz * i / Rate) * 0.15f) * env;
                }
            });
        }

        public static AudioClip WinSting()
        {
            return Cached("win", "APEX_Win", 1.2f, data =>
            {
                int[] notes = { 72, 76, 79, 84 }; // C5 E5 G5 C6, triumphant up
                Arp(data, notes, 0.22f, 0.5f);
            });
        }

        public static AudioClip LoseSting()
        {
            return Cached("lose", "APEX_Lose", 1.2f, data =>
            {
                int[] notes = { 69, 65, 62 }; // A4 F4 D4, resigned down
                Arp(data, notes, 0.32f, 0.45f);
            });
        }

        public static AudioClip Chime()
        {
            return Cached("chime", "APEX_Chime", 0.5f, data =>
            {
                int[] notes = { 76, 81 }; // E5 A5
                Arp(data, notes, 0.18f, 0.45f);
            });
        }

        public static AudioClip DropSting()
        {
            return Cached("drop", "APEX_Drop", 0.6f, data =>
            {
                for (int i = 0; i < data.Length; i++)
                {
                    float k = i / (float)data.Length;
                    float hz = 400f - 320f * k;
                    float s = Mathf.Sin(2f * Mathf.PI * hz * i / Rate) * (1f - k * 0.7f);
                    data[i] = s * 0.55f;
                }
            });
        }

        private static void Arp(float[] data, int[] midis, float stepSec, float vol)
        {
            int step = Mathf.RoundToInt(stepSec * Rate);
            for (int n = 0; n < midis.Length; n++)
            {
                float hz = NoteHz(midis[n]);
                int start = n * step;
                int noteLen = Mathf.Min(data.Length - start, step * 2);
                for (int i = 0; i < noteLen; i++)
                {
                    float k = i / (float)noteLen;
                    float env = Mathf.Min(1f, i / (float)Rate / 0.01f) * (1f - k);
                    float s = Mathf.Sin(2f * Mathf.PI * hz * i / Rate) * 0.6f
                            + Mathf.Sin(4f * Mathf.PI * hz * i / Rate) * 0.2f;
                    data[start + i] += s * env * vol;
                }
            }
        }

        // ---------------- composed music ----------------

        /// <summary>90 BPM chill loop: Am-F-C-G pads + arp + shaker. 4 bars.</summary>
        public static AudioClip MenuMusic()
        {
            return Cached("menu", "APEX_MenuMusic", 4f * 4f * 60f / 90f, data =>
            {
                float beat = 60f / 90f;
                int[][] chords = { new[] { 57, 60, 64 }, new[] { 53, 57, 60 }, new[] { 48, 52, 55 }, new[] { 55, 59, 62 } };
                var rng = new Rng(9001);
                for (int bar = 0; bar < 4; bar++)
                {
                    int barStart = Mathf.RoundToInt(bar * 4f * beat * Rate);
                    int barLen = Mathf.RoundToInt(4f * beat * Rate);
                    // Pad: soft triad, slow attack/release inside the bar.
                    foreach (int midi in chords[bar])
                    {
                        float hz = NoteHz(midi);
                        for (int i = 0; i < barLen && barStart + i < data.Length; i++)
                        {
                            float k = i / (float)barLen;
                            float env = Mathf.Min(1f, k / 0.15f) * Mathf.Min(1f, (1f - k) / 0.15f);
                            data[barStart + i] += Mathf.Sin(2f * Mathf.PI * hz * i / Rate) * env * 0.10f;
                        }
                    }
                    // Arp: chord tones on 8ths, octave up.
                    for (int e = 0; e < 8; e++)
                    {
                        int midi = chords[bar][e % 3] + 12;
                        int start = barStart + Mathf.RoundToInt(e * 0.5f * beat * Rate);
                        Pluck(data, start, NoteHz(midi), 0.22f, 0.16f);
                    }
                    // Shaker: quiet ticks on 8ths.
                    for (int e = 0; e < 8; e++)
                    {
                        int start = barStart + Mathf.RoundToInt(e * 0.5f * beat * Rate);
                        Tick(data, start, 0.03f, 0.05f, rng);
                    }
                }
                // No seam: every voice decays before the barline, so the loop
                // point is a clean downbeat by composition.
            });
        }

        /// <summary>140 BPM driving loop: kick/hats/snare + 16th bass + lead. 8 bars.</summary>
        public static AudioClip RaceMusic()
        {
            return Cached("race", "APEX_RaceMusic", 8f * 4f * 60f / 140f, data =>
            {
                float beat = 60f / 140f;
                var rng = new Rng(14001);
                int[] bassLine = { 33, 33, 36, 33, 40, 33, 36, 38, 33, 33, 36, 33, 43, 42, 40, 38 }; // A1 groove, 16ths
                int[] leadLine = { 69, 72, 74, 76, 79, 76, 74, 72 }; // A-minor pent arp, 8ths
                for (int bar = 0; bar < 8; bar++)
                {
                    int barStart = Mathf.RoundToInt(bar * 4f * beat * Rate);
                    for (int b = 0; b < 4; b++)
                    {
                        int beatStart = barStart + Mathf.RoundToInt(b * beat * Rate);
                        Kick(data, beatStart, 0.55f);
                        if (b == 1 || b == 3) Snare(data, beatStart, 0.4f, rng);
                        Hat(data, beatStart + Mathf.RoundToInt(0.5f * beat * Rate), 0.16f, rng);
                    }
                    for (int s = 0; s < 16; s++)
                    {
                        int start = barStart + Mathf.RoundToInt(s * 0.25f * beat * Rate);
                        Bass(data, start, NoteHz(bassLine[s]), 0.09f, 0.30f);
                    }
                    for (int e = 0; e < 8; e++)
                    {
                        int start = barStart + Mathf.RoundToInt(e * 0.5f * beat * Rate);
                        Lead(data, start, NoteHz(leadLine[(e + bar) % leadLine.Length]), 0.16f, 0.13f);
                    }
                }
                // No seam: last 16th + lead decay before the loop point, so
                // the wrap lands on a clean downbeat by composition.
            });
        }

        /// <summary>150 BPM night-race loop: E-minor four-floor + rolling bass. 8 bars.</summary>
        public static AudioClip RaceMusic2()
        {
            return Cached("race2", "APEX_RaceMusic2", 8f * 4f * 60f / 150f, data =>
            {
                float beat = 60f / 150f;
                var rng = new Rng(15002);
                int[] bassLine = { 28, 28, 28, 31, 28, 28, 33, 31, 28, 28, 28, 31, 35, 33, 31, 30 }; // E1 groove
                int[] leadLine = { 64, 67, 69, 71, 72, 71, 69, 67 }; // E-minor arp, 8ths
                for (int bar = 0; bar < 8; bar++)
                {
                    int barStart = Mathf.RoundToInt(bar * 4f * beat * Rate);
                    for (int b = 0; b < 4; b++)
                    {
                        int beatStart = barStart + Mathf.RoundToInt(b * beat * Rate);
                        Kick(data, beatStart, 0.55f);
                        if (b == 1 || b == 3) Snare(data, beatStart, 0.35f, rng);
                        Hat(data, beatStart + Mathf.RoundToInt(0.25f * beat * Rate), 0.10f, rng);
                        Hat(data, beatStart + Mathf.RoundToInt(0.75f * beat * Rate), 0.14f, rng);
                    }
                    for (int s = 0; s < 16; s++)
                    {
                        int start = barStart + Mathf.RoundToInt(s * 0.25f * beat * Rate);
                        Bass(data, start, NoteHz(bassLine[s]), 0.09f, 0.30f);
                    }
                    for (int e = 0; e < 8; e++)
                    {
                        int start = barStart + Mathf.RoundToInt(e * 0.5f * beat * Rate);
                        Lead(data, start, NoteHz(leadLine[(e + bar * 3) % leadLine.Length]), 0.16f, 0.12f);
                    }
                }
            });
        }

        /// <summary>100 BPM half-time boss loop: D-minor chugs + war drums. 8 bars.</summary>
        public static AudioClip BossMusic()
        {
            return Cached("boss", "APEX_BossMusic", 8f * 4f * 60f / 100f, data =>
            {
                float beat = 60f / 100f;
                var rng = new Rng(10003);
                int[] chug = { 26, 26, 29, 26, 24, 26, 31, 29 }; // D1 riff, 8ths
                for (int bar = 0; bar < 8; bar++)
                {
                    int barStart = Mathf.RoundToInt(bar * 4f * beat * Rate);
                    Kick(data, barStart, 0.7f);
                    Kick(data, barStart + Mathf.RoundToInt(1.75f * beat * Rate), 0.5f);
                    Snare(data, barStart + Mathf.RoundToInt(2f * beat * Rate), 0.55f, rng);
                    Kick(data, barStart + Mathf.RoundToInt(3f * beat * Rate), 0.6f);
                    for (int e = 0; e < 8; e++)
                    {
                        int start = barStart + Mathf.RoundToInt(e * 0.5f * beat * Rate);
                        Bass(data, start, NoteHz(chug[e]), 0.14f, 0.34f);
                        if (e % 2 == 0) Hat(data, start, 0.10f, rng);
                    }
                    // Ominous high pedal every 2 bars.
                    if (bar % 2 == 0)
                        Lead(data, barStart + Mathf.RoundToInt(2f * beat * Rate), NoteHz(74), 0.8f, 0.10f);
                }
            });
        }

        /// <summary>126 BPM victory fanfare loop: C-major arp + driving beat. 4 bars.</summary>
        public static AudioClip VictoryMusic()
        {
            return Cached("victory", "APEX_VictoryMusic", 4f * 4f * 60f / 126f, data =>
            {
                float beat = 60f / 126f;
                var rng = new Rng(12604);
                int[] fanfare = { 60, 64, 67, 72, 76, 79, 76, 72 }; // C major climb
                int[][] chords = { new[] { 48, 52, 55 }, new[] { 53, 57, 60 }, new[] { 55, 59, 62 }, new[] { 48, 52, 55 } };
                for (int bar = 0; bar < 4; bar++)
                {
                    int barStart = Mathf.RoundToInt(bar * 4f * beat * Rate);
                    for (int b = 0; b < 4; b++)
                    {
                        int beatStart = barStart + Mathf.RoundToInt(b * beat * Rate);
                        Kick(data, beatStart, 0.5f);
                        if (b % 2 == 1) Snare(data, beatStart, 0.35f, rng);
                        Hat(data, beatStart + Mathf.RoundToInt(0.5f * beat * Rate), 0.13f, rng);
                    }
                    for (int e = 0; e < 8; e++)
                    {
                        int start = barStart + Mathf.RoundToInt(e * 0.5f * beat * Rate);
                        int midi = e < 4 ? fanfare[(e + bar * 2) % fanfare.Length] : chords[bar][e % 3] + 12;
                        Lead(data, start, NoteHz(midi), 0.18f, 0.14f);
                        Bass(data, start, NoteHz(chords[bar][0] - 12), 0.12f, 0.22f);
                    }
                }
            });
        }

        /// <summary>96 BPM garage funk loop: syncopated E bass + plucked 9ths. 4 bars.</summary>
        public static AudioClip GarageMusic()
        {
            return Cached("garage", "APEX_GarageMusic", 4f * 4f * 60f / 96f, data =>
            {
                float beat = 60f / 96f;
                var rng = new Rng(9605);
                int[] bassPat = { 28, -1, 28, 31, -1, 28, -1, 33, 28, -1, 35, -1, 33, 31, 28, -1 }; // E funk, 16ths (-1 = rest)
                int[] stab = { 52, 55, 59, 62 }; // E9 voicing
                for (int bar = 0; bar < 4; bar++)
                {
                    int barStart = Mathf.RoundToInt(bar * 4f * beat * Rate);
                    for (int b = 0; b < 4; b++)
                    {
                        int beatStart = barStart + Mathf.RoundToInt(b * beat * Rate);
                        if (b == 0 || b == 2 || (b == 3 && bar % 2 == 1)) Kick(data, beatStart, 0.45f);
                        if (b == 1 || b == 3) Snare(data, beatStart, 0.3f, rng);
                    }
                    for (int s = 0; s < 16; s++)
                    {
                        int start = barStart + Mathf.RoundToInt(s * 0.25f * beat * Rate);
                        if (s % 2 == 0) Hat(data, start, 0.08f, rng);
                        int midi = bassPat[s];
                        if (midi > 0) Bass(data, start, NoteHz(midi), 0.10f, 0.32f);
                    }
                    // Chord stabs on the "and" of 2 and 4.
                    foreach (float off in new[] { 1.5f, 3.5f })
                    {
                        int start = barStart + Mathf.RoundToInt(off * beat * Rate);
                        foreach (int midi in stab) Pluck(data, start, NoteHz(midi + bar % 2), 0.20f, 0.07f);
                    }
                }
            });
        }

        private static void Kick(float[] data, int start, float vol)
        {
            int len = Mathf.RoundToInt(0.14f * Rate);
            for (int i = 0; i < len && start + i < data.Length; i++)
            {
                float k = i / (float)len;
                float hz = 110f - 68f * k;
                data[start + i] += Mathf.Sin(2f * Mathf.PI * hz * i / Rate) * (1f - k) * vol;
            }
        }

        private static void Snare(float[] data, int start, float vol, Rng rng)
        {
            int len = Mathf.RoundToInt(0.12f * Rate);
            for (int i = 0; i < len && start + i < data.Length; i++)
            {
                float k = i / (float)len;
                data[start + i] += (rng.Next() * 0.6f + Mathf.Sin(2f * Mathf.PI * 190f * i / Rate) * 0.4f) * (1f - k) * vol;
            }
        }

        private static void Hat(float[] data, int start, float vol, Rng rng)
        {
            int len = Mathf.RoundToInt(0.035f * Rate);
            float prev = 0f;
            for (int i = 0; i < len && start + i < data.Length; i++)
            {
                float k = i / (float)len;
                float atk = Mathf.Min(1f, i / (float)Rate / 0.002f);
                float white = rng.Next();
                float hp = white - prev; // crude highpass => metallic tick
                prev = white;
                data[start + i] += hp * (1f - k) * atk * vol;
            }
        }

        private static void Bass(float[] data, int start, float hz, float durSec, float vol)
        {
            int len = Mathf.RoundToInt(durSec * Rate);
            for (int i = 0; i < len && start + i < data.Length; i++)
            {
                float k = i / (float)len;
                float s = Mathf.Sin(2f * Mathf.PI * hz * i / Rate) * 0.6f
                        + Mathf.Sin(4f * Mathf.PI * hz * i / Rate) * 0.25f
                        + Mathf.Sin(6f * Mathf.PI * hz * i / Rate) * 0.12f;
                data[start + i] += s * (1f - k) * vol;
            }
        }

        private static void Lead(float[] data, int start, float hz, float durSec, float vol)
        {
            int len = Mathf.RoundToInt(durSec * Rate);
            for (int i = 0; i < len && start + i < data.Length; i++)
            {
                float k = i / (float)len;
                float atk = Mathf.Min(1f, i / (float)Rate / 0.003f);
                float sq = (i / (float)Rate * hz % 1f) < 0.5f ? 0.6f : -0.6f;
                float s = sq * 0.5f + Mathf.Sin(2f * Mathf.PI * hz * i / Rate) * 0.5f;
                data[start + i] += s * (1f - k) * atk * vol;
            }
        }

        private static void Pluck(float[] data, int start, float hz, float durSec, float vol)
        {
            int len = Mathf.RoundToInt(durSec * Rate);
            for (int i = 0; i < len && start + i < data.Length; i++)
            {
                float k = i / (float)len;
                float env = Mathf.Min(1f, i / (float)Rate / 0.008f) * (1f - k);
                data[start + i] += (Mathf.Sin(2f * Mathf.PI * hz * i / Rate) * 0.7f
                                  + Mathf.Sin(4f * Mathf.PI * hz * i / Rate) * 0.2f) * env * vol;
            }
        }

        private static void Tick(float[] data, int start, float durSec, float vol, Rng rng)
        {
            int len = Mathf.RoundToInt(durSec * Rate);
            float prev = 0f;
            for (int i = 0; i < len && start + i < data.Length; i++)
            {
                float k = i / (float)len;
                float atk = Mathf.Min(1f, i / (float)Rate / 0.002f);
                float white = rng.Next();
                float hp = white - prev;
                prev = white;
                data[start + i] += hp * (1f - k) * atk * vol;
            }
        }
    }
}
