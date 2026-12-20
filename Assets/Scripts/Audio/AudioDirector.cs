using System.Collections.Generic;
using UnityEngine;
using LastLift.Core;

namespace LastLift.Audio
{
    /// <summary>
    /// Plays the procedurally generated foley library from Resources/Audio.
    /// Clips are short .wav files synthesised by tools/make_audio.py and committed,
    /// so no external licensed audio is required.
    /// </summary>
    public class AudioDirector : MonoBehaviour
    {
        public static AudioDirector Instance { get; private set; }

        readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        readonly List<AudioSource> _pool = new List<AudioSource>();
        AudioSource _music;
        AudioSource _ambient;

        public static AudioDirector Create(Transform parent)
        {
            if (Instance != null) return Instance;
            var go = new GameObject("AudioDirector");
            go.transform.SetParent(parent, false);
            var d = go.AddComponent<AudioDirector>();
            Instance = d;
            return d;
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            Preload();
            for (int i = 0; i < 10; i++) _pool.Add(MakeSource("voice" + i, false));
            _music = MakeSource("music", true);
            _ambient = MakeSource("ambient", true);
        }

        AudioSource MakeSource(string name, bool loop)
        {
            var go = new GameObject("src_" + name);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.spatialBlend = 0f;
            s.volume = 0f;
            return s;
        }

        void Preload()
        {
            var all = Resources.LoadAll<AudioClip>("Audio");
            foreach (var c in all)
            {
                if (c != null && !_clips.ContainsKey(c.name)) _clips[c.name] = c;
            }
            Debug.Log("[Audio] loaded " + _clips.Count + " clips");
        }

        public AudioClip Clip(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (_clips.TryGetValue(name, out var c)) return c;
            return null;
        }

        AudioSource FreeSource()
        {
            for (int i = 0; i < _pool.Count; i++)
                if (!_pool[i].isPlaying) return _pool[i];
            var s = MakeSource("voice_extra" + _pool.Count, false);
            _pool.Add(s);
            return s;
        }

        /// <summary>Plays a one-shot at a world position (3D attenuated).</summary>
        public void PlayAt(string clipName, Vector3 worldPos, float volume = 1f, float pitch = 1f, float maxDistance = 25f)
        {
            var clip = Clip(clipName);
            if (clip == null) return;
            var go = new GameObject("oneshot_" + clipName);
            go.transform.position = worldPos;
            var s = go.AddComponent<AudioSource>();
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume) * GameSettings.SfxVolume;
            s.pitch = pitch;
            s.spatialBlend = 1f;
            s.rolloffMode = AudioRolloffMode.Linear;
            s.minDistance = 1.5f;
            s.maxDistance = maxDistance;
            s.dopplerLevel = 0f;
            s.Play();
            Destroy(go, clip.length + 0.2f);
        }

        public void Play2D(string clipName, float volume = 1f, float pitch = 1f)
        {
            var clip = Clip(clipName);
            if (clip == null) return;
            var s = FreeSource();
            s.spatialBlend = 0f;
            s.clip = clip;
            s.pitch = pitch;
            s.volume = Mathf.Clamp01(volume) * GameSettings.SfxVolume;
            s.Play();
        }

        public void PlayMusic(string clipName, float fadeSeconds = 2f)
        {
            var clip = Clip(clipName);
            if (clip == null) return;
            _music.clip = clip;
            _music.loop = true;
            _music.volume = 0f;
            _music.Play();
            StopAllCoroutines();
            StartCoroutine(FadeTo(_music, GameSettings.MusicVolume, fadeSeconds));
        }

        public void PlayAmbient(string clipName, float volume = 0.5f)
        {
            var clip = Clip(clipName);
            if (clip == null) return;
            _ambient.clip = clip;
            _ambient.loop = true;
            _ambient.volume = 0f;
            _ambient.Play();
            StartCoroutine(FadeTo(_ambient, volume * GameSettings.MusicVolume, 3f));
        }

        System.Collections.IEnumerator FadeTo(AudioSource src, float target, float seconds)
        {
            float start = src.volume;
            float t = 0f;
            while (t < seconds && src != null)
            {
                t += Time.unscaledDeltaTime;
                src.volume = Mathf.Lerp(start, target, t / Mathf.Max(seconds, 0.01f));
                yield return null;
            }
            if (src != null) src.volume = target;
        }

        public void DuckMusic(float target, float seconds)
        {
            StartCoroutine(FadeTo(_music, target, seconds));
        }
    }
}
