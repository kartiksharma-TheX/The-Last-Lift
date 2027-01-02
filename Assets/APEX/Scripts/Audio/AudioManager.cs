using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Apex.Core;

namespace Apex.Audio
{
    /// <summary>
    /// Central audio: pooled SFX voices, crossfading music, UI/event stings.
    /// Volumes persist via SaveSystem. Clip priority per voice (#19): assigned
    /// Inspector clip, then free-licensed Resources file (see ASSET_MANIFEST),
    /// then the original SynthEngine fallback — never silence.
    /// </summary>
    public class AudioManager : PersistentSingleton<AudioManager>
    {
        [Header("Music (licensed/original clips override the synth loops)")]
        [SerializeField] private List<AudioClip> _menuMusic = new List<AudioClip>();
        [SerializeField] private List<AudioClip> _raceMusic = new List<AudioClip>();
        [SerializeField] private List<AudioClip> _bossMusic = new List<AudioClip>();
        [SerializeField] private List<AudioClip> _garageMusic = new List<AudioClip>();

        [Header("SFX (clips override; empty = Resources file, then synth)")]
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
        private readonly List<AudioClip> _synthRace2 = new List<AudioClip>(1);
        private readonly List<AudioClip> _synthBoss = new List<AudioClip>(1);
        private readonly List<AudioClip> _synthVictory = new List<AudioClip>(1);
        private readonly List<AudioClip> _synthGarage = new List<AudioClip>(1);
        private readonly Dictionary<string, AudioClip> _res = new Dictionary<string, AudioClip>();
        private float _master = 0.9f, _music = 0.7f, _sfx = 0.9f;

        /// <summary>Most recent clip handed to a voice (tests + debugging).</summary>
        public AudioClip LastPlayedClip { get; private set; }

        /// <summary>Names of recently played clips, oldest-first, capped (tests).</summary>
        public readonly List<string> PlayedClipNames = new List<string>(32);

        protected override void OnSingletonAwake()
        {
            _musicA = CreateVoice("MusicA", false);
            _musicB = CreateVoice("MusicB", false);
            for (int i = 0; i < _sfxVoices; i++) _pool.Add(CreateVoice($"SFX_{i}", false));
            _synthMenu.Add(SynthEngine.MenuMusic());
            _synthRace.Add(SynthEngine.RaceMusic());
            _synthRace2.Add(SynthEngine.RaceMusic2());
            _synthBoss.Add(SynthEngine.BossMusic());
            _synthVictory.Add(SynthEngine.VictoryMusic());
            _synthGarage.Add(SynthEngine.GarageMusic());
            ApplySettings();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<CountdownTickEvent>(OnCountdown);
            EventBus.Subscribe<RaceFinishedEvent>(OnFinished);
            EventBus.Subscribe<EliminationEvent>(OnElimination);
            EventBus.Subscribe<LapEvent>(OnLap);
            EventBus.Subscribe<RewardEvent>(OnReward);
            EventBus.Subscribe<WrongWayEvent>(OnWrongWay);
            EventBus.Subscribe<PauseEvent>(OnPause);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<CountdownTickEvent>(OnCountdown);
            EventBus.Unsubscribe<RaceFinishedEvent>(OnFinished);
            EventBus.Unsubscribe<EliminationEvent>(OnElimination);
            EventBus.Unsubscribe<LapEvent>(OnLap);
            EventBus.Unsubscribe<RewardEvent>(OnReward);
            EventBus.Unsubscribe<WrongWayEvent>(OnWrongWay);
            EventBus.Unsubscribe<PauseEvent>(OnPause);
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

        /// <summary>Cached Resources lookup. Missing files return null (synth covers).</summary>
        private AudioClip Res(string name)
        {
            if (_res.TryGetValue(name, out var clip)) return clip;
            clip = Resources.Load<AudioClip>("Audio/SFX/" + name);
            _res[name] = clip;
            return clip;
        }

        private AudioClip Resolve(AudioClip slot, string resName, System.Func<AudioClip> synth)
        {
            if (slot != null) return slot;
            return Res(resName) ?? synth();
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

        public void PlayMenuMusic() => Crossfade(MusicOr(_menuMusic, "menu_calm", _synthMenu));
        public void PlayRaceMusic() => Crossfade(MusicOr(_raceMusic, "race", _synthRace));

        /// <summary>
        /// Race soundtrack by track: even hash gets the 140 BPM anthem, odd
        /// hash the 150 BPM night mix. Char-sum hash (stable across runs).
        /// </summary>
        public void PlayRaceMusicForTrack(string trackId)
        {
            int h = 0;
            if (!string.IsNullOrEmpty(trackId))
                foreach (char c in trackId) h = h * 31 + c;
            if (h % 2 == 0) PlayRaceMusic();
            else Crossfade(MusicOr(_raceMusic, "race2", _synthRace2));
        }

        public void PlayGarageMusic() => Crossfade(MusicOr(_garageMusic, "garage", _synthGarage));
        public void PlayBossMusic() => Crossfade(MusicOr(_bossMusic, "boss", _synthBoss));
        public void PlayVictoryMusic() => Crossfade(MusicOr(null, "victory", _synthVictory));

        private List<AudioClip> MusicOr(List<AudioClip> slots, string resName, List<AudioClip> synth)
        {
            if (slots != null && slots.Count > 0) return slots;
            // Drop licensed loops at Resources/Audio/Music/{menu,menu_calm,race,
            // race2,garage,boss,victory} to override the synth per slot.
            var licensed = Resources.Load<AudioClip>("Audio/Music/" + resName);
            if (licensed != null) return new List<AudioClip> { licensed };
            return synth;
        }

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
            PlayedClipNames.Add(clip.name);
            while (PlayedClipNames.Count > 32) PlayedClipNames.RemoveAt(0);
            return voice;
        }

        public AudioSource UiClick()
        {
            return PlaySfx(Resolve(_uiClick, "click-soft", () => SynthEngine.Click()), 0.6f);
        }

        public AudioSource UiConfirm()
        {
            return PlaySfx(Res("confirm") ?? SynthEngine.Chime(), 0.7f);
        }

        public AudioSource UiBack()
        {
            return PlaySfx(Res("cancel") ?? SynthEngine.Click(), 0.6f);
        }

        public AudioSource UiError()
        {
            return PlaySfx(Res("error") ?? SynthEngine.Beep(220f, 0.2f), 0.7f);
        }

        public void PlayChime() => PlaySfx(Res("checkpoint") ?? SynthEngine.Chime(), 0.7f);

        private void OnCountdown(CountdownTickEvent e)
        {
            if (e.IsGo)
            {
                PlaySfx(Resolve(_goBeep, "countdown-go", () => SynthEngine.Beep(880f, 0.4f)), 0.8f);
                return;
            }
            if (e.Value == 3) PlaySfx(Res("car_start-1") ?? SynthEngine.ShiftBlip(), 0.7f);
            PlaySfx(Resolve(_countdownBeep, "countdown-tick", () => SynthEngine.Beep(440f, 0.25f)), 0.8f);
        }

        private void OnFinished(RaceFinishedEvent e)
        {
            if (e.PlayerWon)
            {
                PlaySfx(Resolve(_winSting, "win-short", () => SynthEngine.WinSting()), 0.9f);
                PlaySfx(Res("applause-1"), 0.8f);
                PlayVictoryMusic();
            }
            else PlaySfx(Resolve(_loseSting, "lose", () => SynthEngine.LoseSting()), 0.9f);
        }

        private void OnElimination(EliminationEvent e)
        {
            if (e.RacerIndex == 0) PlaySfx(Res("game-over") ?? SynthEngine.DropSting(), 1f);
            else PlaySfx(Res("achievement") ?? SynthEngine.DropSting(), 0.7f);
        }

        private void OnLap(LapEvent e)
        {
            if (e.RacerIndex != 0) return;
            if (e.IsBest) PlaySfx(Res("level-up") ?? SynthEngine.Chime(), 0.9f);
            else PlayChime();
        }

        private void OnReward(RewardEvent e)
        {
            if (e.Credits > 0) PlaySfx(Res("coin-gold") ?? SynthEngine.Chime(), 0.7f);
        }

        private void OnWrongWay(WrongWayEvent e)
        {
            if (e.Active) PlaySfx(Res("car_horn-1") ?? SynthEngine.Beep(330f, 0.3f), 0.8f);
        }

        private void OnPause(PauseEvent e)
        {
            if (e.Paused) PlaySfx(Res("click-hard") ?? SynthEngine.Click(), 0.7f);
            else UiClick();
        }
    }
}
