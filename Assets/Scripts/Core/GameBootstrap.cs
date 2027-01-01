using PhoenixDynasty.Audio;
using PhoenixDynasty.CameraRig;
using PhoenixDynasty.Rendering;
using PhoenixDynasty.UI;
using PhoenixDynasty.Vehicle;
using PhoenixDynasty.World;
using UnityEngine;

namespace PhoenixDynasty.Core
{
    /// <summary>
    /// Entry point. The Boot scene contains only this component - everything else
    /// (world, water, car, rivals, camera, HUD, audio) is generated at runtime.
    /// </summary>
    public class GameBootstrap : MonoBehaviour
    {
        WorldBuilder _world;
        ArcadeCar _car;
        ChaseCamera _chase;
        PostFX _post;
        ProceduralAudio _audio;
        SprayFX _spray;
        RaceDirector _race;
        Transform[] _wheels;

        void Awake()
        {
            // Attached before anything is generated, so a failure while building the
            // world still reports itself on screen instead of leaving a black frame.
            gameObject.AddComponent<RuntimeDiagnostics>();
        }

        void Start()
        {
            GameSettings.ApplyQuality();
            Application.targetFrameRate = 60;

            // --- lighting rig first: everything else reads its globals
            var atmosphereGo = new GameObject("Atmosphere");
            atmosphereGo.transform.SetParent(transform, false);
            var atmosphere = atmosphereGo.AddComponent<Atmosphere>();
            atmosphere.Build();

            // --- world
            var worldGo = new GameObject("WorldBuilder");
            worldGo.transform.SetParent(transform, false);
            _world = worldGo.AddComponent<WorldBuilder>();
            _world.Build();
            RuntimeDiagnostics.Log("world built");

            // --- camera
            var camGo = new GameObject("MainCamera");
            camGo.transform.SetParent(transform, false);
            camGo.tag = "MainCamera";

            var camera = camGo.AddComponent<Camera>();
            camera.fieldOfView = 62f;
            camera.nearClipPlane = 0.25f;
            camera.farClipPlane = 1200f;
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.allowHDR = true;
            camera.allowMSAA = false;

            camGo.AddComponent<AudioListener>();

            _post = camGo.AddComponent<PostFX>();
            _post.Build();

            _chase = camGo.AddComponent<ChaseCamera>();

            // --- water needs the camera for planar reflections
            _world.BuildWater(camera);
            RuntimeDiagnostics.Log("water built");

            // --- player
            Vector3 startPos = _world.Spline.StartPoint;
            Vector3 startTan = _world.Spline.StartTangent;
            Quaternion startRot = Quaternion.LookRotation(startTan, Vector3.up);

            // Drop the car exactly onto whatever surface is under the start line.
            // Spawning at a guessed height used to put the car inside the terrain
            // mesh, which has no inside, so it fell straight through the world.
            Vector3 spawn = startPos - startTan * 7f + Vector3.up * 12f;
            RaycastHit groundHit;
            if (Physics.Raycast(spawn, Vector3.down, out groundHit, 120f))
            {
                spawn = groundHit.point + Vector3.up * 1.15f;
                RuntimeDiagnostics.Log("spawn on " + groundHit.collider.name + " at y" +
                                       groundHit.point.y.ToString("0.0"));
            }
            else
            {
                spawn = startPos + Vector3.up * 1.15f;
                RuntimeDiagnostics.Log("nothing under the start line, using spline height", true);
            }

            var playerGo = CarBuilder.Build(spawn, startRot,
                new Color(0.92f, 0.31f, 0.09f), true, out _wheels);

            playerGo.transform.SetParent(transform, true);
            _car = playerGo.AddComponent<ArcadeCar>();
            _car.Setup(_wheels, 0.55f);
            _car.Spline = _world.Spline;
            RuntimeDiagnostics.Log("player car ready");

            _chase.Target = playerGo.transform;
            _chase.Snap();

            _spray = playerGo.AddComponent<SprayFX>();
            _spray.Build();

            // --- rivals
            var bots = new AiDriver[3];
            Color[] rivalColors =
            {
                new Color(0.15f, 0.45f, 0.85f),
                new Color(0.85f, 0.78f, 0.15f),
                new Color(0.30f, 0.72f, 0.45f)
            };

            for (int i = 0; i < bots.Length; i++)
            {
                Transform[] ignored;
                var botGo = CarBuilder.Build(
                    startPos - startTan * (11f + i * 4.5f) + Vector3.up * 1.15f, startRot,
                    rivalColors[i % rivalColors.Length], false, out ignored);

                botGo.transform.SetParent(transform, true);
                var rb = botGo.GetComponent<Rigidbody>();
                if (rb != null) rb.isKinematic = true;

                var ai = botGo.AddComponent<AiDriver>();
                // negative distance = a few metres behind the start line on a loop
                ai.Init(_world.Spline, -7f - i * 4.2f, 34f + i * 1.8f, (i - 1) * 3.4f,
                        botGo.transform.GetChild(0));
                bots[i] = ai;
            }

            // --- UI
            var uiGo = new GameObject("UI");
            uiGo.transform.SetParent(transform, false);

            var hud = uiGo.AddComponent<Hud>();
            hud.Build();
            RuntimeDiagnostics.Log("hud + controls ready");

            var controls = uiGo.AddComponent<TouchControls>();
            controls.Build();

            // --- audio
            var audioGo = new GameObject("Audio");
            audioGo.transform.SetParent(transform, false);
            _audio = audioGo.AddComponent<ProceduralAudio>();
            _audio.Build();

            // --- race
            var raceGo = new GameObject("RaceDirector");
            raceGo.transform.SetParent(transform, false);
            _race = raceGo.AddComponent<RaceDirector>();
            _race.Setup(_world.Spline, _car, _chase, _post, hud, bots);

            // --- title screen: the world is already alive behind it, the countdown waits
            var menu = uiGo.AddComponent<MainMenu>();
            menu.Build(_race, controls, _audio);
            RuntimeDiagnostics.Log("menu ready");

            Debug.Log("[PhoenixDynasty] " + GameSettings.ProductName + " " + GameSettings.Version + " booted.");
        }

        void Update()
        {
            if (_car == null) return;

            _car.Steer = InputRouter.Steer;
            _car.Throttle = InputRouter.Throttle;
            _car.Brake = InputRouter.Brake;
            _car.DriftHeld = InputRouter.Drift;
            _car.BoostHeld = InputRouter.Boost;

            if (_spray != null) _spray.Tick(_car.Speed01, _car.Drifting);

            if (_audio != null)
                _audio.Tick(_car.Speed01, _car.NitroActive, _car.Drifting);
        }
    }
}
