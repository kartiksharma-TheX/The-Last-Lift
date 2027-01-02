using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Apex.Audio;
using Apex.Core;
using Apex.Vehicle;

namespace Apex.Tests.PlayMode
{
    /// <summary>
    /// Proves the game plays its free-licensed samples (#19): real countdown,
    /// win/lose, lap, reward, UI, crash, horn, ignition and crowd sounds fire
    /// on their events (synth stays as the fallback layer), volumes apply,
    /// and per-car voices track live car state.
    /// </summary>
    public class AudioTests
    {
        private readonly List<GameObject> _trash = new List<GameObject>();
        private readonly List<ScriptableObject> _assets = new List<ScriptableObject>();
        private AudioManager _audio;
        private float _savedMaster, _savedMusic, _savedSfx;

        [TearDown]
        public void Cleanup()
        {
            var settings = SaveSystem.Data.Settings;
            settings.MasterVolume = _savedMaster;
            settings.MusicVolume = _savedMusic;
            settings.SfxVolume = _savedSfx;
            if (_audio != null) _audio.ApplySettings();
            foreach (var go in _trash)
                if (go != null) Object.Destroy(go);
            _trash.Clear();
            foreach (var asset in _assets)
                if (asset != null) Object.Destroy(asset);
            _assets.Clear();
            _audio = null;
        }

        private void BuildAudio()
        {
            var settings = SaveSystem.Data.Settings;
            _savedMaster = settings.MasterVolume;
            _savedMusic = settings.MusicVolume;
            _savedSfx = settings.SfxVolume;
            var go = new GameObject("AudioManager");
            _trash.Add(go);
            _audio = go.AddComponent<AudioManager>();
        }

        private VehicleController BuildCar(string id, Vector3 pos)
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "AudioGround";
            ground.transform.localScale = new Vector3(100f, 1f, 100f);
            _trash.Add(ground);
            var data = VehicleRoster.BuildData(id);
            Assert.IsNotNull(data, "roster " + id);
            _assets.Add(data);
            var carGo = CarFactory.BuildCar(data, false);
            _trash.Add(carGo);
            var car = carGo.GetComponent<VehicleController>();
            car.ResetTo(pos, Quaternion.LookRotation(Vector3.forward));
            car.SetLocked(false);
            return car;
        }

        private AudioSource VoiceOf(GameObject root, string child)
        {
            var found = root.transform.Find(child);
            Assert.IsNotNull(found, child + " voice exists");
            return found.GetComponent<AudioSource>();
        }

        [UnityTest]
        public IEnumerator Manager_Plays_Music_And_Event_Stings()
        {
            BuildAudio();
            yield return null;

            // Music: licensed menu loop committed (#27); the rest synth-covered.
            _audio.PlayMenuMusic();
            var musicA = VoiceOf(_audio.gameObject, "MusicA");
            var musicB = VoiceOf(_audio.gameObject, "MusicB");
            Assert.IsTrue(musicA.clip != null || musicB.clip != null, "menu music assigned");
            Assert.AreEqual("menu_calm", _audio.LastPlayedClip.name, "licensed menu loop");
            _audio.PlayRaceMusic();
            Assert.AreSame(SynthEngine.RaceMusic(), _audio.LastPlayedClip, "synth race loop");
            // Soundtrack slots (#27): per-track mix, boss, garage, victory.
            _audio.PlayRaceMusicForTrack("MAP02");
            Assert.IsTrue(_audio.LastPlayedClip == SynthEngine.RaceMusic()
                || _audio.LastPlayedClip == SynthEngine.RaceMusic2(), "track mix");
            _audio.PlayBossMusic();
            Assert.AreSame(SynthEngine.BossMusic(), _audio.LastPlayedClip, "synth boss loop");
            _audio.PlayGarageMusic();
            Assert.AreSame(SynthEngine.GarageMusic(), _audio.LastPlayedClip, "synth garage loop");
            _audio.PlayVictoryMusic();
            Assert.AreSame(SynthEngine.VictoryMusic(), _audio.LastPlayedClip, "synth victory loop");

            // UI voices use the free pack.
            Assert.AreEqual("click-soft", _audio.UiClick().clip.name, "click");
            Assert.AreEqual("confirm", _audio.UiConfirm().clip.name, "confirm");
            Assert.AreEqual("cancel", _audio.UiBack().clip.name, "back");
            Assert.AreEqual("error", _audio.UiError().clip.name, "error");

            // Countdown: ignition on the first tick, real tick + GO.
            EventBus.Publish(new CountdownTickEvent { Value = 3, IsGo = false });
            Assert.IsTrue(_audio.PlayedClipNames.Contains("car_start-1"), "ignition");
            Assert.IsTrue(_audio.PlayedClipNames.Contains("countdown-tick"), "tick");
            EventBus.Publish(new CountdownTickEvent { Value = 0, IsGo = true });
            Assert.AreEqual("countdown-go", _audio.LastPlayedClip.name, "GO");

            // Finish: win layers the crowd, lose stands alone.
            EventBus.Publish(new RaceFinishedEvent { PlayerWon = true });
            Assert.IsTrue(_audio.PlayedClipNames.Contains("win-short"), "win sting");
            Assert.IsTrue(_audio.PlayedClipNames.Contains("applause-1"), "crowd");
            EventBus.Publish(new RaceFinishedEvent { PlayerWon = false });
            Assert.AreEqual("lose", _audio.LastPlayedClip.name, "lose sting");

            // Elimination: rivals chime, the player gets the game-over.
            EventBus.Publish(new EliminationEvent { RacerIndex = 2, Remaining = 2 });
            Assert.AreEqual("achievement", _audio.LastPlayedClip.name, "rival drop");
            EventBus.Publish(new EliminationEvent { RacerIndex = 0, Remaining = 2 });
            Assert.AreEqual("game-over", _audio.LastPlayedClip.name, "player out");

            // Laps: AI silent, player checkpoints, best laps fanfare.
            int before = _audio.PlayedClipNames.Count;
            EventBus.Publish(new LapEvent { RacerIndex = 1, Lap = 1, LapTime = 60f });
            Assert.AreEqual(before, _audio.PlayedClipNames.Count, "AI laps stay silent");
            EventBus.Publish(new LapEvent { RacerIndex = 0, Lap = 1, LapTime = 60f });
            Assert.AreEqual("checkpoint", _audio.LastPlayedClip.name, "player lap");
            EventBus.Publish(new LapEvent { RacerIndex = 0, Lap = 2, LapTime = 55f, IsBest = true });
            Assert.AreEqual("level-up", _audio.LastPlayedClip.name, "best lap");

            // Rewards coin out; empty payouts stay silent.
            before = _audio.PlayedClipNames.Count;
            EventBus.Publish(new RewardEvent { Credits = 500, Xp = 50, Reason = "win" });
            Assert.AreEqual("coin-gold", _audio.LastPlayedClip.name, "reward coin");
            EventBus.Publish(new RewardEvent { Credits = 0, Xp = 10, Reason = "xp" });
            Assert.AreEqual(before + 1, _audio.PlayedClipNames.Count, "no coin without credits");

            // Wrong-way horns while active only.
            EventBus.Publish(new WrongWayEvent { Active = true });
            Assert.AreEqual("car_horn-1", _audio.LastPlayedClip.name, "horn");
            EventBus.Publish(new WrongWayEvent { Active = false });
            Assert.AreEqual("car_horn-1", _audio.LastPlayedClip.name, "no second horn");

            // Pause clunks, resume clicks.
            EventBus.Publish(new PauseEvent { Paused = true });
            Assert.AreEqual("click-hard", _audio.LastPlayedClip.name, "pause");
            EventBus.Publish(new PauseEvent { Paused = false });
            Assert.AreEqual("click-soft", _audio.LastPlayedClip.name, "resume");
        }

        [UnityTest]
        public IEnumerator Settings_Volumes_Apply_To_Voices()
        {
            BuildAudio();
            yield return null;
            var settings = SaveSystem.Data.Settings;
            settings.MasterVolume = 0.8f;
            settings.MusicVolume = 0.5f;
            settings.SfxVolume = 0.6f;
            _audio.ApplySettings();

            var musicA = VoiceOf(_audio.gameObject, "MusicA");
            Assert.AreEqual(0.4f, musicA.volume, 0.001f, "music bus = master*music");
            var voice = _audio.PlaySfx(SynthEngine.Click(), 0.5f);
            Assert.AreEqual(0.8f * 0.6f * 0.5f, voice.volume, 0.001f, "sfx bus = master*sfx*vol");
        }

        [UnityTest]
        public IEnumerator Engine_Pitch_Tracks_RPM_Per_Car()
        {
            BuildAudio();
            var car = BuildCar("ST-01", new Vector3(0, 0.5f, 0));
            yield return new WaitForSeconds(0.5f); // bridge Start builds the loop
            var engine = car.GetComponent<AudioSource>();
            Assert.IsNotNull(engine.clip, "engine loop assigned");
            Assert.IsTrue(engine.clip.name.StartsWith("APEX_"), "original loop, got " + engine.clip.name);

            car.Input = new VehicleController.InputState { Throttle = 0.5f };
            car.Rb.velocity = Vector3.forward * 15f;
            yield return new WaitForSeconds(0.3f);
            float rpm = car.Rpm01;
            float expected = Mathf.Clamp(Mathf.Lerp(65f, 260f, rpm) / 110f, 0.4f, 4.5f);
            Assert.AreEqual(expected, engine.pitch, 0.03f, "pitch follows ST-01 rpm " + rpm);

            // EV builds a different loop (electric recipe).
            var ev = BuildCar("SP-02", new Vector3(0, 0.5f, 20f));
            yield return new WaitForSeconds(0.3f);
            var evEngine = ev.GetComponent<AudioSource>();
            Assert.AreNotSame(engine.clip, evEngine.clip, "EV gets its own loop");
        }

        [UnityTest]
        public IEnumerator Skid_Wind_Nitro_Track_Car_State()
        {
            BuildAudio();
            var car = BuildCar("ST-02", new Vector3(0, 0.5f, 0));
            yield return new WaitForSeconds(0.5f);
            var bridge = car.GetComponent<VehicleAudioBridge>();
            var skid = VoiceOf(car.gameObject, "SkidVoice");
            var wind = VoiceOf(car.gameObject, "WindVoice");
            var nitro = VoiceOf(car.gameObject, "NitroVoice");

            // Clean cruise: no skid, faint wind.
            car.Rb.velocity = Vector3.forward * 120f / 3.6f;
            car.Input = new VehicleController.InputState { Throttle = 0.3f };
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(0f, skid.volume, 0.01f, "no skid while gripping");
            float windCruise = wind.volume;

            // Handbrake slide: skid bed swells + whoosh on initiate.
            car.Input = new VehicleController.InputState { Throttle = 0.2f, Steer = 1f, Handbrake = true };
            yield return new WaitForSeconds(0.8f);
            Assert.Greater(skid.volume, 0.2f, "skid swells while drifting");
            Assert.Greater(bridge.SlidePlays, 0, "drift-initiate whoosh");

            // Wind follows speed.
            car.Input = new VehicleController.InputState { Throttle = 0.3f };
            car.Rb.velocity = Vector3.forward * 200f / 3.6f;
            yield return new WaitForSeconds(0.8f);
            Assert.Greater(wind.volume, windCruise, "wind rises with speed");

            // Nitro roar only while burning.
            Assert.IsTrue(car.Nitro.Activate(), "meter to burn");
            yield return new WaitForSeconds(0.4f);
            Assert.Greater(nitro.volume, 0.2f, "nitro roars while burning");
            car.Nitro.Release();
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(0f, nitro.volume, 0.01f, "nitro silent after release");
        }

        [UnityTest]
        public IEnumerator Collision_Thud_Scales_With_Impact()
        {
            BuildAudio();
            var car = BuildCar("SP-01", new Vector3(0, 0.5f, 0));
            yield return null;
            var bridge = car.GetComponent<VehicleAudioBridge>();
            Assert.IsNotNull(bridge);

            bridge.OnCollisionImpact(3f);
            Assert.AreEqual(-1f, bridge.LastThudPower, "light taps stay silent");
            bridge.OnCollisionImpact(15f);
            Assert.AreEqual(0.5f, bridge.LastThudPower, 0.001f, "medium impact");
            bridge.OnCollisionImpact(60f);
            Assert.AreEqual(1f, bridge.LastThudPower, 0.001f, "capped at full");
        }
    }
}
