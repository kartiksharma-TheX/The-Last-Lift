using UnityEngine;

namespace Apex.Vehicle
{
    public enum VehicleClass { Street, Tuned, Super, Hyper, Track, Concept, Electric, Classic }
    public enum Drivetrain { FWD, RWD, AWD }

    /// <summary>
    /// Full tuning + identity definition for one vehicle. Create via
    /// APEX menu or Assets > Create > APEX > Vehicle Data.
    /// Every car gets its own asset: no shared generic handling.
    /// </summary>
    [CreateAssetMenu(menuName = "APEX/Vehicle Data", fileName = "Vehicle_")]
    public class VehicleData : ScriptableObject
    {
        [Header("Identity")]
        public string VehicleId = "ST-01";
        public string DisplayName = "New Vehicle";
        public VehicleClass Class;
        public Drivetrain Drive = Drivetrain.RWD;
        [TextArea] public string Description;
        public int PriceCredits = 20000;
        public int UnlockLevel = 1;
        [Tooltip("External body mesh under Resources/CarMeshes (empty = procedural).")]
        public string MeshId = string.Empty;
        [Tooltip("External wheel mesh under Resources/CarMeshes (empty = procedural).")]
        public string WheelMeshId = string.Empty;

        [Header("Mass & Power")]
        public float MassKg = 1400f;
        public float TopSpeedKmh = 240f;
        public float ZeroToHundredSec = 5.5f;
        public AnimationCurve PowerCurve = AnimationCurve.EaseInOut(0, 1, 1, 0.25f);
        public float ReverseMaxKmh = 60f;
        public float DragCoefficient = 0.42f;
        public float RollingResistance = 12f;

        [Header("Gears (0-100 normalized top of each gear)")]
        public int GearCount = 6;
        public float FinalDrive = 3.4f;

        [Header("Steering")]
        public float MaxSteerAngle = 32f;
        public AnimationCurve SteerVsSpeed = AnimationCurve.EaseInOut(0, 1, 1, 0.28f);
        public float SteerSpeed = 6f;
        public float SteerReturnSpeed = 9f;
        public float YawResponse = 2.2f;

        [Header("Grip & Handling")]
        public float FrontGrip = 9f;
        public float RearGrip = 8f;
        public float DriftGripMultiplier = 0.35f;
        public float Downforce = 1.6f;
        public float BrakePower = 22000f;
        public bool AbsAssist = true;
        public float StabilityAssist = 0.6f; // 0 raw .. 1 glued

        [Header("Drift Character")]
        public float DriftInitiateSpeedKmh = 70f;
        public float DriftBoost = 1.1f;      // extra yaw while drifting
        public float CounterSteerHelp = 0.7f;

        [Header("Nitro")]
        public float NitroCapacity = 100f;
        public float NitroBurnPerSec = 28f;
        public float NitroPowerMultiplier = 1.55f;
        public float NitroRechargeDrift = 14f;   // per second while drifting
        public float NitroRechargeAir = 18f;     // per second airborne
        public float NitroRechargeNearMiss = 8f; // per near-miss event
        public float PerfectNitroWindow = 0.6f;  // s after activation
        public float PerfectNitroBonus = 1.35f;  // extra multiplier
        public float ShockwaveMultiplier = 2.0f;
        public float ShockwaveDuration = 2.5f;

        [Header("Air & Collision")]
        public float AirControlTorque = 4f;
        public float LandingStability = 6f;
        public float CollisionSlowdown = 0.55f;

        [Header("Upgrades (multiplier per level, 5 levels each)")]
        public float EngineTopSpeedPerLevel = 0.03f;
        public float EngineAccelPerLevel = 0.04f;
        public float TurboNitroPerLevel = 0.05f;
        public float TransmissionShiftPerLevel = 0.04f;
        public float TyreGripPerLevel = 0.035f;
        public float SuspensionStabilityPerLevel = 0.04f;
        public float BrakePowerPerLevel = 0.05f;
        public float NitroCapacityPerLevel = 0.06f;

        [Header("Audio Profile")]
        public float EngineBaseHz = 70f;
        public float EngineTopHz = 320f;
        public float EngineRasp = 0.35f;   // harmonic richness 0..1
        public float TurboWhistle = 0.4f;  // 0 none .. 1 loud
        public float ExhaustCrackle = 0.3f;

        [Header("Camera")]
        public Vector3 ChaseOffset = new Vector3(0, 2.4f, -6.4f);
        public Vector3 HoodOffset = new Vector3(0, 1.15f, 1.6f);
        public Vector3 CockpitOffset = new Vector3(0, 1.2f, 0.4f);
        public float CameraLag = 5f;

        [Header("Customization Slots")]
        public bool SupportsSpoiler = true;
        public bool SupportsKit = true;
        public bool SupportsUnderglow = true;
        public bool SupportsDecals = true;

        public float TopSpeedMs => TopSpeedKmh / 3.6f;

        private void OnValidate()
        {
            MassKg = Mathf.Max(600f, MassKg);
            TopSpeedKmh = Mathf.Clamp(TopSpeedKmh, 120f, 480f);
            GearCount = Mathf.Clamp(GearCount, 4, 9);
        }
    }
}
