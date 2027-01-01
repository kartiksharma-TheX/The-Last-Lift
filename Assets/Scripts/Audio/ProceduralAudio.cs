using UnityEngine;

namespace PhoenixDynasty.Audio
{
    /// <summary>
    /// Synthesised soundscape - no audio files in the repo. Engine note is a
    /// harmonic stack whose pitch tracks RPM, wind rises with speed, nitro hisses,
    /// and tyres squeal while drifting.
    /// </summary>
    public class ProceduralAudio : MonoBehaviour
    {
        const int SampleRate = 44100;

        AudioSource _engine;
        AudioSource _wind;
        AudioSource _nitro;
        AudioSource _tyres;

        public void Build()
        {
            _engine = MakeSource("Engine", BuildEngineClip(), 0.32f, true, 0.75f);
            _wind = MakeSource("Wind", BuildNoiseClip(0.55f, 12f), 0f, true, 0.5f);
            _nitro = MakeSource("Nitro", BuildNoiseClip(0.35f, 40f), 0f, true, 1f);
            _tyres = MakeSource("Tyres", BuildNoiseClip(0.5f, 90f), 0f, true, 1.1f);
        }

        AudioSource MakeSource(string name, AudioClip clip, float volume, bool loop, float pitch)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var source = go.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = loop;
            source.volume = volume;
            source.pitch = pitch;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.Play();
            return source;
        }

        AudioClip BuildEngineClip()
        {
            int seconds = 1;
            int count = SampleRate * seconds;
            var data = new float[count];

            float baseFreq = 62f; // ~ a V8 idle at low rpm

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float sample = 0f;

                for (int h = 1; h <= 9; h++)
                {
                    float amp = 1f / h;
                    if ((h & 1) == 0) amp *= 0.55f;
                    sample += Mathf.Sin(2f * Mathf.PI * baseFreq * h * t) * amp;
                }

                // combustion rasp
                sample += (Random.value - 0.5f) * 0.06f;

                data[i] = Mathf.Clamp(sample * 0.16f, -1f, 1f);
            }

            var clip = AudioClip.Create("EngineLoop", count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        AudioClip BuildNoiseClip(float duration, float lowpass)
        {
            int count = Mathf.RoundToInt(SampleRate * duration);
            var data = new float[count];
            float smoothed = 0f;
            float k = Mathf.Clamp01(lowpass / SampleRate) * 6f;

            for (int i = 0; i < count; i++)
            {
                float noise = Random.value * 2f - 1f;
                smoothed += (noise - smoothed) * k;
                data[i] = Mathf.Clamp(smoothed * 0.5f, -1f, 1f);
            }

            // fade the ends so the loop does not click
            int fade = Mathf.Min(2048, count / 4);
            for (int i = 0; i < fade; i++)
            {
                float f = i / (float)fade;
                data[i] *= f;
                data[count - 1 - i] *= f;
            }

            var clip = AudioClip.Create("NoiseLoop", count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        float _rpm01;
        int _gear = 1;

        public void Tick(float speed01, bool boosting, bool drifting)
        {
            float s01 = Mathf.Clamp01(speed01);

            // Six gears: revs climb through a gear and drop on the shift, which is what
            // makes a synthesised engine read as a car instead of a siren.
            const int gears = 6;
            float span = 1f / gears;
            int gear = Mathf.Clamp(Mathf.FloorToInt(s01 / span) + 1, 1, gears);
            float within = Mathf.Clamp01((s01 - (gear - 1) * span) / span);
            float targetRpm = 0.18f + within * 0.82f;
            _rpm01 = Mathf.Lerp(_rpm01, targetRpm, Time.deltaTime * (gear != _gear ? 20f : 9f));
            _gear = gear;

            if (_engine != null)
            {
                _engine.pitch = Mathf.Lerp(0.72f, 2.30f, _rpm01) * (boosting ? 1.07f : 1f);
                _engine.volume = Mathf.Lerp(0.24f, 0.46f, _rpm01);
            }

            if (_wind != null)
            {
                _wind.volume = Mathf.Lerp(_wind.volume, speed01 * 0.30f, Time.deltaTime * 3f);
                _wind.pitch = Mathf.Lerp(0.8f, 1.4f, speed01);
            }

            if (_nitro != null)
                _nitro.volume = Mathf.Lerp(_nitro.volume, boosting ? 0.35f : 0f, Time.deltaTime * 8f);

            if (_tyres != null)
                _tyres.volume = Mathf.Lerp(_tyres.volume, drifting ? 0.22f : 0f, Time.deltaTime * 6f);
        }
    }
}
