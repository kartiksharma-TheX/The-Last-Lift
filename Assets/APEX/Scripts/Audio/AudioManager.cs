using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Apex.Core;

namespace Apex.Audio
{
    /// <summary>
    /// Central audio: pooled SFX voices, music playlist, UI clicks, ambience.
    /// Volumes persist via SaveSystem. Clips start as clearly-labelled
    /// procedural placeholders until original/licensed audio lands (manifested).
    /// </summary>
    public class AudioManager : PersistentSingleton<AudioManager>
    {
        [Header("Music (licensed/original clips land here)")]
        [SerializeField] private List<AudioClip> _menuMusic = new List<AudioClip>();
        [SerializeField] private List<AudioClip> _raceMusic = new List<AudioClip>();

        [Header("SFX")]
        [SerializeField] private AudioClip _uiClick;
        [SerializeField] private AudioClip _countdownBeep;
        [SerializeField] private AudioClip _goBeep;
        [SerializeField] private AudioClip _winSting;
        [SerializeField] private AudioClip _loseSting;
        [SerializeField] private int _sfxVoices = 12;

        private AudioSource _musicA;
        private AudioSource _musicB;
        private bool _usingA = true;
        private readonly List<AudioSource> _pool = new List<AudioSource>(16);
        private float _master = 0.9f, _music = 0.7f, _sfx = 0.9f;

        protected override void OnSingletonAwake()
        {
            _musicA = CreateVoice("MusicA", false);
            _musicB = CreateVoice("MusicB", false);
            for (int i = 0; i < _sfxVoices; i++) _pool.Add(CreateVoice($"SFX_{i}", false));
            ApplySettings();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<CountdownTickEvent>(OnCountdown);
            EventBus.Subscribe<RaceFinishedEvent>(OnFinished);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<CountdownTickEvent>(OnCountdown);
            EventBus.Unsubscribe<RaceFinishedEvent>(OnFinished);
        }

        private AudioSource CreateVoice(string name, bool spatial)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform);
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = spatial ? 1f : 0f;
            return src;
        }

        public void ApplySettings()
        {
            var s = SaveSystem.Data.Settings;
            _master = s.MasterVolume;
            _music = s.MusicVolume;
            _sfx = s.SfxVolume;
            if (_musicA != null) _musicA.volume = _master * _music;
            if (_musicB != null) _musicB.volume = _master * _music;
        }

        public void PlayMenuMusic() => Crossfade(_menuMusic);
        public void PlayRaceMusic() => Crossfade(_raceMusic);
        public void StopMusic()
        {
            _musicA.Stop();
            _musicB.Stop();
        }

        private void Crossfade(List<AudioClip> playlist)
        {
            if (playlist == null || playlist.Count == 0) return;
            var clip = playlist[Random.Range(0, playlist.Count)];
            var from = _usingA ? _musicA : _musicB;
            var to = _usingA ? _musicB : _musicA;
            _usingA = !_usingA;
            StartCoroutine(FadeRoutine(from, to, clip));
        }

        private IEnumerator FadeRoutine(AudioSource from, AudioSource to, AudioClip clip)
        {
            float target = _master * _music;
            float t = 0f;
            to.clip = clip;
            to.volume = 0f;
            to.Play();
            while (t < 1f)
            {
                t += Time.deltaTime / 1.2f;
                from.volume = Mathf.Lerp(target, 0f, t);
                to.volume = Mathf.Lerp(0f, target, t);
                yield return null;
            }
            from.Stop();
        }

        public void PlaySfx(AudioClip clip, float volume = 1f, float pitch = 1f)
        {
            if (clip == null) return;
            var voice = _pool.Find(v => !v.isPlaying) ?? _pool[0];
            voice.clip = clip;
            voice.volume = _master * _sfx * volume;
            voice.pitch = pitch;
            voice.Play();
        }

        public void UiClick()
        {
            if (_uiClick != null) PlaySfx(_uiClick, 0.6f);
            else PlaySfx(ProceduralClick(), 0.4f);
        }

        private void OnCountdown(CountdownTickEvent e)
        {
            if (e.IsGo) PlaySfx(_goBeep != null ? _goBeep : ProceduralBeep(880f), 0.8f);
            else PlaySfx(_countdownBeep != null ? _countdownBeep : ProceduralBeep(440f), 0.8f);
        }

        private void OnFinished(RaceFinishedEvent e)
        {
            if (e.PlayerWon) PlaySfx(_winSting != null ? _winSting : ProceduralBeep(660f), 0.9f);
            else PlaySfx(_loseSting != null ? _loseSting : ProceduralBeep(220f), 0.9f);
        }

        // ---- Procedural placeholders (labelled PROC_) ----

        private AudioClip _clickCache;
        private AudioClip ProceduralClick()
        {
            if (_clickCache != null) return _clickCache;
            int rate = 22050, len = rate / 20;
            _clickCache = AudioClip.Create("PROC_UiClick", len, 1, rate, false);
            float[] d = new float[len];
            for (int i = 0; i < len; i++)
            {
                float k = i / (float)len;
                d[i] = Mathf.Sin(2f * Mathf.PI * 1200f * i / rate) * (1f - k) * 0.5f;
            }
            _clickCache.SetData(d, 0);
            return _clickCache;
        }

        private readonly Dictionary<float, AudioClip> _beeps = new Dictionary<float, AudioClip>();
        private AudioClip ProceduralBeep(float hz)
        {
            if (_beeps.TryGetValue(hz, out var c)) return c;
            int rate = 22050, len = rate / 3;
            c = AudioClip.Create($"PROC_Beep{hz}", len, 1, rate, false);
            float[] d = new float[len];
            for (int i = 0; i < len; i++)
            {
                float k = i / (float)len;
                d[i] = Mathf.Sin(2f * Mathf.PI * hz * i / rate) * Mathf.Sin(k * Mathf.PI) * 0.6f;
            }
            c.SetData(d, 0);
            _beeps[hz] = c;
            return c;
        }
    }
}
