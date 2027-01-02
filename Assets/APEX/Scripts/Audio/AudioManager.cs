using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Apex.Core;

namespace Apex.Audio
{
    /// <summary>
    /// Central audio: pooled SFX voices, crossfading music, UI/event stings.
    /// Volumes persist via SaveSystem. All clips are original SynthEngine
    /// synthesis unless a licensed clip is assigned in the Inspector (#18):
    /// inspector clips always win, synth is the musical fallback (never
    /// silence — empty playlists used to no-op the music entirely).
    /// </summary>
    public class AudioManager : PersistentSingleton<AudioManager>
    {
        [Header("Music (licensed/original clips override the synth loops)")]
        [SerializeField] private List<AudioClip> _menuMusic = new List<AudioClip>();
        [SerializeField] private List<AudioClip> _raceMusic = new List<AudioClip>();

        [Header("SFX (clips override; empty = synth)")]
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
        private readonly List<AudioClip> _synthMenu = new List<AudioClip>(1);
        private readonly List<AudioClip> _synthRace = new List<AudioClip>(1);
        private float _master = 0.9f, _music = 0.7f, _sfx = 0.9f;

        /// <summary>Most recent clip handed to a voice (tests + debugging).</summary>
        public AudioClip LastPlayedClip { get; private set; }

        protected override void OnSingletonAwake()
        {
            _musicA = CreateVoice("MusicA", false);
            _musicB = CreateVoice("MusicB", false);
            for (int i = 0; i < _sfxVoices; i++) _pool.Add(CreateVoice($"SFX_{i}", false));
            _synthMenu.Add(SynthEngine.MenuMusic());
            _synthRace.Add(SynthEngine.RaceMusic());
            ApplySettings();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<CountdownTickEvent>(OnCountdown);
            EventBus.Subscribe<RaceFinishedEvent>(OnFinished);
            EventBus.Subscribe<EliminationEvent>(OnElimination);
            EventBus.Subscribe<LapEvent>(OnLap);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<CountdownTickEvent>(OnCountdown);
            EventBus.Unsubscribe<RaceFinishedEvent>(OnFinished);
            EventBus.Unsubscribe<EliminationEvent>(OnElimination);
            EventBus.Unsubscribe<LapEvent>(OnLap);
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

        public void PlayMenuMusic() => Crossfade(_menuMusic.Count > 0 ? _menuMusic : _synthMenu);
        public void PlayRaceMusic() => Crossfade(_raceMusic.Count > 0 ? _raceMusic : _synthRace);
        public void StopMusic()
        {
            _musicA.Stop();
            _musicB.Stop();
        }

        public bool IsMusicPlaying => _musicA.isPlaying || _musicB.isPlaying;

        private void Crossfade(List<AudioClip> playlist)
        {
            if (playlist == null || playlist.Count == 0) return;
            var clip = playlist[Random.Range(0, playlist.Count)];
            var from = _usingA ? _musicA : _musicB;
            var to = _usingA ? _musicB : _musicA;
            _usingA = !_usingA;
            LastPlayedClip = clip;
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

        /// <summary>Plays on a free voice (or steals voice 0). Returns the voice.</summary>
        public AudioSource PlaySfx(AudioClip clip, float volume = 1f, float pitch = 1f)
        {
            if (clip == null) return null;
            var voice = _pool.Find(v => !v.isPlaying) ?? _pool[0];
            voice.clip = clip;
            voice.volume = _master * _sfx * volume;
            voice.pitch = pitch;
            voice.Play();
            LastPlayedClip = clip;
            return voice;
        }

        public AudioSource UiClick()
        {
            return PlaySfx(_uiClick != null ? _uiClick : SynthEngine.Click(), 0.6f);
        }

        public void PlayChime() => PlaySfx(SynthEngine.Chime(), 0.7f);

        private void OnCountdown(CountdownTickEvent e)
        {
            if (e.IsGo) PlaySfx(_goBeep != null ? _goBeep : SynthEngine.Beep(880f, 0.4f), 0.8f);
            else PlaySfx(_countdownBeep != null ? _countdownBeep : SynthEngine.Beep(440f, 0.25f), 0.8f);
        }

        private void OnFinished(RaceFinishedEvent e)
        {
            if (e.PlayerWon) PlaySfx(_winSting != null ? _winSting : SynthEngine.WinSting(), 0.9f);
            else PlaySfx(_loseSting != null ? _loseSting : SynthEngine.LoseSting(), 0.9f);
        }

        private void OnElimination(EliminationEvent e)
        {
            PlaySfx(SynthEngine.DropSting(), e.RacerIndex == 0 ? 1f : 0.6f);
        }

        private void OnLap(LapEvent e)
        {
            if (e.RacerIndex == 0) PlayChime();
        }
    }
}
