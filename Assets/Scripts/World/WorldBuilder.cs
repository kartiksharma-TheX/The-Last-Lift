using UnityEngine;
using UnityEngine.Rendering;
using LastLift.Core;

namespace LastLift.World
{
    /// <summary>
    /// Top-level scene construction. Called once from GameBootstrap. Order matters:
    /// player first (the mirror needs a camera), then the lift, then the landing.
    /// </summary>
    public static class WorldBuilder
    {
        public static GameObject Root { get; private set; }
        public static Transform RootTransform => Root != null ? Root.transform : null;

        public static void BuildAll()
        {
            ConfigureEnvironment();

            Root = new GameObject("WORLD");
            Object.DontDestroyOnLoad(Root);

            var player = LastLift.Player.PlayerRig.Create(new Vector3(0f, 0.08f, -0.15f));

            var lift = ElevatorController.Build(RootTransform, Vector3.zero);
            var landing = FloorBuilder.Build(RootTransform, Vector3.zero);

            AddStormWindow(RootTransform);

            // The Doraemon neighborhood (house, gully, store, lake, statues)
            // lives beyond the tower — built once at boot.
            NeighborhoodArea.Build(RootTransform);

            player.Teleport(new Vector3(0f, 0.08f, -0.15f), 0f, 0f);
            Debug.Log("[World] built: cabin + landing, floor " + lift.CurrentFloor);
        }

        static void ConfigureEnvironment()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            // Invisible indoors (~10 m), a light daylight haze outdoors so the
            // neighborhood lake and sky dome read with real atmosphere.
            RenderSettings.fogDensity = 0.0035f;
            RenderSettings.fogColor = new Color(0.55f, 0.62f, 0.70f);

            RenderSettings.ambientMode = AmbientMode.Flat;
            // Was (0.055,0.062,0.075) — so dark the world read as an empty blue
            // void. Bright enough to see the photoreal textures, still moody.
            RenderSettings.ambientLight = new Color(0.30f, 0.32f, 0.36f);
            RenderSettings.ambientIntensity = 1f;

            RenderSettings.skybox = null;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;

            // A very dim, cold directional light stands in for the storm outside.
            var sunGo = new GameObject("Light_Storm");
            Object.DontDestroyOnLoad(sunGo);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 0.30f;
            sun.color = new Color(0.55f, 0.65f, 0.85f);
            sun.shadows = LightShadows.None;
            sunGo.transform.rotation = Quaternion.Euler(62f, 148f, 0f);

            Physics.gravity = new Vector3(0f, -18f, 0f);
        }

        /// <summary>A single glazed window at the end of the corridor so the storm reads.</summary>
        static void AddStormWindow(Transform parent)
        {
            var glass = MeshKit.Spawn("storm_window", MeshKit.Panel(3.0f, 2.0f),
                MaterialKit.Glass(), parent, new Vector3(0f, 1.45f, 10.32f), new Vector3(0f, 180f, 0f), false);
            glass.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            var glow = new GameObject("Light_WindowGlow");
            glow.transform.SetParent(parent, false);
            glow.transform.position = new Vector3(0f, 1.6f, 9.9f);
            var l = glow.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = 7f;
            l.intensity = 0.35f;
            l.color = new Color(0.35f, 0.45f, 0.70f);
            l.shadows = LightShadows.None;
        }
    }
}
