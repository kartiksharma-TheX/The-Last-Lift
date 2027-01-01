using UnityEngine;

namespace PhoenixDynasty.Core
{
    /// <summary>All gameplay + look tunables in one place.</summary>
    public static class GameSettings
    {
        public const string ProductName = "Phoenix Dynasty";
        public const string Version = "0.1.0";

        // --- World
        public const float RoadWidth = 16f;
        public const float LaneWidth = 4f;
        public const int   Laps = 3;
        public const float WaterLevel = -2.4f;
        public const int   WorldSeed = 20261231;

        // --- Golden hour palette
        public static readonly Color SunColor     = new Color(1.00f, 0.72f, 0.42f);
        public static readonly Color SunGlow      = new Color(1.00f, 0.55f, 0.20f);
        public static readonly Color HorizonColor = new Color(1.00f, 0.62f, 0.34f);
        public static readonly Color ZenithColor  = new Color(0.10f, 0.18f, 0.42f);
        public static readonly Color FogColor     = new Color(0.85f, 0.58f, 0.36f);
        public static readonly Color WaterDeep    = new Color(0.03f, 0.11f, 0.14f);
        public static readonly Color WaterShallow = new Color(0.18f, 0.36f, 0.34f);

        public const float FogDensity = 0.0045f;
        public const float SunElevation = 14f;   // degrees above horizon
        public const float SunAzimuth   = 35f;

        // --- Car
        public const float MaxSpeed        = 62f;   // m/s ~ 223 km/h
        public const float EngineForce     = 9.5f;   // m/s^2, supercar quick but not a rocket
        public const float NitroMultiplier = 1.75f;
        public const float NitroDrain      = 0.34f;  // per second
        public const float NitroGainDrift  = 0.40f;
        public const float NitroGainIdle   = 0.055f; // automatic refill while not boosting

        public static void ApplyQuality()
        {
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }
    }
}
