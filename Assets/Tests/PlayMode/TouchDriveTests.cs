using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Apex.Core;
using Apex.Gameplay;
using Apex.Mobile;
using Apex.Vehicle;

namespace Apex.Tests.PlayMode
{
    /// <summary>
    /// Proves the #6 exit criterion in-editor: one car drives well on touch.
    /// Everything flows through the real chain (touch flags -> zone/buttons
    /// -> MobileInputManager -> PlayerDriver -> car); the tests never write
    /// car.Input directly.
    /// </summary>
    public class TouchDriveTests
    {
        private readonly List<GameObject> _trash = new List<GameObject>();
        private readonly List<ScriptableObject> _assets = new List<ScriptableObject>();
        private VehicleController _car;
        private MobileInputManager _input;
        private int _savedMode;
        private float _savedSens;
        private bool _savedInvert;

        [TearDown]
        public void Cleanup()
        {
            if (_input != null)
            {
                var settings = SaveSystem.Data.Settings;
                settings.SteeringMode = _savedMode;
                settings.SteeringSensitivity = _savedSens;
                settings.InvertSteer = _savedInvert;
            }
            foreach (var go in _trash)
                if (go != null) Object.Destroy(go);
            _trash.Clear();
            foreach (var asset in _assets)
                if (asset != null) Object.Destroy(asset);
            _assets.Clear();
            _car = null;
            _input = null;
        }

        private void BuildTouchCar()
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "TouchGround";
            ground.transform.localScale = new Vector3(100f, 1f, 100f);
            _trash.Add(ground);

            var data = VehicleRoster.BuildData("ST-01");
            Assert.IsNotNull(data, "roster ST-01 resolves");
            _assets.Add(data);
            var carGo = CarFactory.BuildCar(data, true);
            _trash.Add(carGo);
            carGo.AddComponent<PlayerDriver>();
            _car = carGo.GetComponent<VehicleController>();
            _car.ResetTo(new Vector3(0, 0.5f, -300f), Quaternion.LookRotation(Vector3.forward));
            _car.SetLocked(false);

            var inputGo = new GameObject("TouchInput");
            _trash.Add(inputGo);
            _input = inputGo.AddComponent<MobileInputManager>();

            var settings = SaveSystem.Data.Settings;
            _savedMode = settings.SteeringMode;
            _savedSens = settings.SteeringSensitivity;
            _savedInvert = settings.InvertSteer;
        }

        [UnityTest]
        public IEnumerator Full_Touch_Chain_Drives_One_Car_Well()
        {
            BuildTouchCar();
            var settings = SaveSystem.Data.Settings;
            settings.SteeringMode = 0;
            settings.SteeringSensitivity = 1f;
            settings.InvertSteer = false;
            _input.ReloadSettings();
            yield return new WaitForSeconds(0.5f);

            // Throttle button -> pumped input -> real speed.
            _input.ThrottleHeld = true;
            float start = Time.time;
            while (_car.SpeedKmh < 60f && Time.time - start < 8f)
                yield return null;
            Assert.AreEqual(1f, _car.Input.Throttle, "PlayerDriver pumps touch throttle");
            Assert.GreaterOrEqual(_car.SpeedKmh, 60f, "touch throttle reaches 60 km/h");

            // Steer zone -> heading change at speed.
            _input.ZoneSteer = 0.6f;
            Vector3 before = _car.transform.forward;
            yield return new WaitForSeconds(1f);
            float turned = Mathf.Abs(Vector3.SignedAngle(before, _car.transform.forward, Vector3.up));
            Assert.Greater(turned, 8f, "touch steer turns the car (" + turned + "deg)");
            _input.ZoneSteer = 0f;

            // Nitro button -> real burn.
            _input.PressNitro();
            Assert.IsTrue(_car.Nitro.IsBurning, "touch nitro burns");

            // Brake button -> speed falls.
            _input.ThrottleHeld = false;
            _input.BrakeHeld = true;
            float was = _car.SpeedKmh;
            yield return new WaitForSeconds(1.5f);
            Assert.Less(_car.SpeedKmh, was, "touch brake slows the car");
        }

        [UnityTest]
        public IEnumerator Steering_Modes_Map_Correctly()
        {
            BuildTouchCar();
            yield return null; // let Awake/Start bind
            var settings = SaveSystem.Data.Settings;

            // Touch zones (default): analog steer through sensitivity.
            settings.SteeringMode = 0;
            settings.SteeringSensitivity = 1f;
            settings.InvertSteer = false;
            _input.ReloadSettings();
            _input.ZoneSteer = -0.5f;
            Assert.AreEqual(-0.5f, _input.BuildInput().Steer, 0.001f, "zone analog steer");

            // Sensitivity scales, clamped to [-1, 1].
            settings.SteeringSensitivity = 2f;
            _input.ReloadSettings();
            _input.ZoneSteer = 0.4f;
            Assert.AreEqual(0.8f, _input.BuildInput().Steer, 0.001f, "sensitivity scales");
            _input.ZoneSteer = 0.8f;
            Assert.AreEqual(1f, _input.BuildInput().Steer, 0.001f, "steer clamps");

            // Invert flips the sign.
            settings.SteeringSensitivity = 1f;
            settings.InvertSteer = true;
            _input.ReloadSettings();
            _input.ZoneSteer = 0.5f;
            Assert.AreEqual(-0.5f, _input.BuildInput().Steer, 0.001f, "invert flips");

            // Buttons: digital left/right.
            settings.SteeringMode = 1;
            settings.InvertSteer = false;
            _input.ReloadSettings();
            _input.RightHeld = true;
            Assert.AreEqual(1f, _input.BuildInput().Steer, 0.001f, "right button");
            _input.LeftHeld = true;
            Assert.AreEqual(0f, _input.BuildInput().Steer, 0.001f, "both cancel");
            _input.RightHeld = false;
            Assert.AreEqual(-1f, _input.BuildInput().Steer, 0.001f, "left button");
            _input.LeftHeld = false;

            // Tilt: no acceleration in-editor -> centered, no crash.
            settings.SteeringMode = 2;
            _input.ReloadSettings();
            Assert.AreEqual(0f, _input.BuildInput().Steer, 0.001f, "tilt centered without input");

            // Pedals + handbrake flags map.
            settings.SteeringMode = 0;
            _input.ReloadSettings();
            _input.ThrottleHeld = true;
            _input.BrakeHeld = true;
            _input.HandbrakeHeld = true;
            var state = _input.BuildInput();
            Assert.AreEqual(1f, state.Throttle);
            Assert.AreEqual(1f, state.Brake);
            Assert.IsTrue(state.Handbrake);
        }
    }
}
