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
    /// Proves the game is fully audible (#18): music plays, every race event
    /// triggers its sting, volumes apply from settings, and per-car voices
    /// (engine pitch, skid, wind, nitro, thuds) track live car state.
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

            _audio.PlayMenuMusic();
            var musicA = VoiceOf(_audio.gameObject, "MusicA");
            var musicB = VoiceOf(_audio.gameObject, "MusicB");
            Assert.IsTrue(musicA.clip != null || musicB.clip != null, "menu music assigned");
            Assert.AreSame(SynthEngine.MenuMusic(), _audio.LastPlayedClip, "synth menu loop");
            _audio.PlayRaceMusic();
            Assert.AreSame(SynthEngine.RaceMusic(), _audio.LastPlayedClip, "synth race loop");

            var voice = _audio.UiClick();
            Assert.IsNotNull(voice, "click voice");
            Assert.IsNotNull(voice.clip, "click clip");

            EventBus.Publish(new CountdownTickEvent { Value = 3, IsGo = false });
            Assert.AreSame(SynthEngine.Beep(440f, 0.25f), _audio.LastPlayedClip, "count beep");
            EventBus.Publish(new CountdownTickEvent { Value = 0, IsGo = true });
            Assert.AreSame(SynthEngine.Beep(880f, 0.4f), _audio.LastPlayedClip, "GO beep");

            EventBus.Publish(new RaceFinishedEvent { PlayerWon = true });
            Assert.AreSame(SynthEngine.WinSting(), _audio.LastPlayedClip, "win sting");
            EventBus.Publish(new RaceFinishedEvent { PlayerWon = false });
            Assert.AreSame(SynthEngine.LoseSting(), _audio.LastPlayedClip, "lose sting");

            EventBus.Publish(new EliminationEvent { RacerIndex = 2, Remaining = 2 });
            Assert.AreSame(SynthEngine.DropSting(), _audio.LastPlayedClip, "elimination drop");

            var before = _audio.LastPlayedClip;
            EventBus.Publish(new LapEvent { RacerIndex = 1, Lap = 1, LapTime = 60f });
            Assert.AreSame(before, _audio.LastPlayedClip, "AI laps stay silent");
            EventBus.Publish(new LapEvent { RacerIndex = 0, Lap = 1, LapTime = 60f, IsBest = true });
            Assert.AreSame(SynthEngine.Chime(), _audio.LastPlayedClip, "player lap chimes");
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
            var skid = VoiceOf(car.gameObject, "SkidVoice");
            var wind = VoiceOf(car.gameObject, "WindVoice");
            var nitro = VoiceOf(car.gameObject, "NitroVoice");

            // Clean cruise: no skid, faint wind.
            car.Rb.velocity = Vector3.forward * 120f / 3.6f;
            car.Input = new VehicleController.InputState { Throttle = 0.3f };
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(0f, skid.volume, 0.01f, "no skid while gripping");
            float windCruise = wind.volume;

            // Handbrake slide: skid bed swells.
            car.Input = new VehicleController.InputState { Throttle = 0.2f, Steer = 1f, Handbrake = true };
            yield return new WaitForSeconds(0.8f);
            Assert.Greater(skid.volume, 0.2f, "skid swells while drifting");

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
