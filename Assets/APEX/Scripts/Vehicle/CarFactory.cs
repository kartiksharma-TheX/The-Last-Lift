using UnityEngine;

namespace Apex.Vehicle
{
    /// <summary>
    /// Builds original APEX cars: a class-distinct procedural body from
    /// <see cref="CarModelBuilder"/> (no external meshes, Phase 5 #8) plus
    /// physics and behaviour components. Part names follow the
    /// CustomizationManager convention (Body, Glass, Wheel_*, Rim_*,
    /// Spoiler_stock, Underglow, BrakeLight).
    /// </summary>
    public static class CarFactory
    {
        public static GameObject BuildCar(VehicleData data, bool isPlayer)
        {
            var spec = CarModelBuilder.SpecFor(data.Class);
            var root = new GameObject($"Car_{data.VehicleId}");
            try { root.tag = "Racer"; }
            catch { Debug.LogWarning("[APEX] Tag 'Racer' missing; run APEX > Project Setup > Ensure Tags."); }

            var tilt = new GameObject("BodyTilt").transform;
            tilt.SetParent(root.transform);

            // --- Materials (fresh instances per car; garage repaints Body) ---
            var mats = new CarModelBuilder.Mats
            {
                Paint = MakeMat("APEX_Body", spec.Paint, 0.85f, 0.8f),
                Glass = MakeMat("APEX_Glass", new Color(0.05f, 0.08f, 0.12f), 0.9f, 0.9f),
                Trim = MakeMat("APEX_Trim", new Color(0.01f, 0.01f, 0.01f), 0.3f, 0.4f),
                Tyre = MakeMat("APEX_Tyre", new Color(0.02f, 0.02f, 0.02f), 0.1f, 0.3f),
                Rim = MakeMat("APEX_Rim", new Color(0.75f, 0.75f, 0.78f), 1f, 0.6f),
                Headlight = MakeEmissive("APEX_Headlight", Color.white, 3f),
                Taillight = MakeEmissive("APEX_Taillight", new Color(1f, 0.05f, 0.08f), 1.2f),
                Underglow = MakeEmissive("APEX_Underglow",
                    spec.LedSignature ? new Color(1f, 0.05f, 0.08f) : Color.cyan, 2f),
                LedRed = MakeEmissive("APEX_LedSignature", new Color(1f, 0.02f, 0.05f), 2.5f),
                Caliper = MakeMat("APEX_Caliper", new Color(0.75f, 0.06f, 0.06f), 0.2f, 0.5f),
            };

            // --- Body: licensed mesh when the roster says so, else procedural ---
            CarModelBuilder.BuiltCar built;
            if (ExternalCarBody.Available(data.MeshId))
                built = ExternalCarBody.Build(root.transform, tilt, spec,
                    data.MeshId, data.WheelMeshId);
            else
                built = CarModelBuilder.Build(root.transform, tilt, spec, mats);

            // --- Physics (collider fitted to the class silhouette) ---
            float length = CarModelBuilder.SpecLength(spec);
            float width = CarModelBuilder.SpecWidth(spec);
            float height = CarModelBuilder.SpecHeight(spec);
            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0, height * 0.5f, 0);
            col.size = new Vector3(width, height * 0.85f, length);
            var rb = root.AddComponent<Rigidbody>();
            rb.mass = data.MassKg;

            // --- Behaviour ---
            var car = root.AddComponent<VehicleController>();
            car.BindVisuals(built.WheelPivots, tilt);
            car.Configure(data, isPlayer ? 0 : -1);
            var fx = root.AddComponent<VehicleEffects>();
            fx.Bind(new[] { built.BrakeLight }, built.Underglow);
            fx.BindFx(width, height, length, data.Class == VehicleClass.Electric);
            root.AddComponent<VehicleAudioBridge>();

            return root;
        }

        private static Material MakeMat(string name, Color c, float metallic, float smoothness)
        {
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            mat.name = name;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
            else if (mat.HasProperty("_Color")) mat.SetColor("_Color", c);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            return mat;
        }

        private static Material MakeEmissive(string name, Color c, float intensity)
        {
            var mat = MakeMat(name, Color.black, 0f, 0.5f);
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.SetColor("_EmissionColor", c * intensity);
                mat.EnableKeyword("_EMISSION");
            }
            return mat;
        }
    }
}
