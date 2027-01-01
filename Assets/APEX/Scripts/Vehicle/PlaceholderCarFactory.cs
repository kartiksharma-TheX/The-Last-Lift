using UnityEngine;

namespace Apex.Vehicle
{
    /// <summary>
    /// Builds clearly-labelled stylized placeholder cars from primitives so the
    /// full game loop (garage -> grid -> race -> results) is playable and
    /// CI-testable before final vehicle art lands (Phase 5).
    /// Every object is prefixed PLACEHOLDER_ and this factory is deleted once
    /// real models arrive. It is never presented as final art.
    /// Follows the CustomizationManager naming convention (Body, Glass,
    /// Wheel_*, Rim_*, Spoiler_stock, Underglow) so customization code paths
    /// execute against it.
    /// </summary>
    public static class PlaceholderCarFactory
    {
        public static GameObject BuildCar(VehicleData data, bool isPlayer)
        {
            var root = new GameObject($"PLACEHOLDER_Car_{data.VehicleId}");
            try { root.tag = "Racer"; }
            catch { Debug.LogWarning("[APEX] Tag 'Racer' missing; run APEX > Project Setup > Ensure Tags."); }

            var tilt = new GameObject("BodyTilt").transform;
            tilt.SetParent(root.transform);

            // --- Materials ---
            var bodyMat = MakeMat("PLACEHOLDER_Body", new Color(0.03f, 0.03f, 0.045f), 0.85f, 0.8f);
            var glassMat = MakeMat("PLACEHOLDER_Glass", new Color(0.05f, 0.08f, 0.12f), 0.9f, 0.9f);
            var trimMat = MakeMat("PLACEHOLDER_Trim", new Color(0.01f, 0.01f, 0.01f), 0.3f, 0.4f);
            var tyreMat = MakeMat("PLACEHOLDER_Tyre", new Color(0.02f, 0.02f, 0.02f), 0.1f, 0.3f);
            var rimMat = MakeMat("PLACEHOLDER_Rim", new Color(0.75f, 0.75f, 0.78f), 1f, 0.6f);
            var headMat = MakeEmissive("PLACEHOLDER_Headlight", Color.white, 3f);
            var tailMat = MakeEmissive("PLACEHOLDER_Taillight", new Color(1f, 0.05f, 0.08f), 1.2f);
            var glowMat = MakeEmissive("PLACEHOLDER_Underglow", Color.cyan, 2f);

            // --- Body shell ---
            AddBox(tilt, "Body", bodyMat, new Vector3(0, 0.55f, 0), new Vector3(1.9f, 0.55f, 4.4f));
            AddBox(tilt, "Nose", bodyMat, new Vector3(0, 0.42f, 2.3f), new Vector3(1.8f, 0.35f, 0.7f));
            AddBox(tilt, "Glass", glassMat, new Vector3(0, 1.02f, -0.25f), new Vector3(1.55f, 0.5f, 2.0f));
            AddBox(tilt, "Diffuser", trimMat, new Vector3(0, 0.25f, -2.25f), new Vector3(1.85f, 0.22f, 0.25f));
            // Spoiler (customization variant set Spoiler_*).
            var spoiler = new GameObject("Spoiler_stock").transform;
            spoiler.SetParent(tilt);
            AddBox(spoiler, "Wing", trimMat, new Vector3(0, 1.25f, -2.05f), new Vector3(1.9f, 0.08f, 0.55f));
            AddBox(spoiler, "StrutL", trimMat, new Vector3(-0.6f, 0.95f, -2.05f), new Vector3(0.1f, 0.5f, 0.3f));
            AddBox(spoiler, "StrutR", trimMat, new Vector3(0.6f, 0.95f, -2.05f), new Vector3(0.1f, 0.5f, 0.3f));
            // Lights.
            AddBox(tilt, "HeadlightL", headMat, new Vector3(-0.6f, 0.55f, 2.62f), new Vector3(0.45f, 0.14f, 0.08f));
            AddBox(tilt, "HeadlightR", headMat, new Vector3(0.6f, 0.55f, 2.62f), new Vector3(0.45f, 0.14f, 0.08f));
            var tail = AddBox(tilt, "BrakeLight", tailMat, new Vector3(0, 0.72f, -2.22f), new Vector3(1.7f, 0.12f, 0.08f));
            // Exhausts.
            AddBox(tilt, "ExhaustL", trimMat, new Vector3(-0.35f, 0.32f, -2.28f), new Vector3(0.22f, 0.16f, 0.15f));
            AddBox(tilt, "ExhaustR", trimMat, new Vector3(0.35f, 0.32f, -2.28f), new Vector3(0.22f, 0.16f, 0.15f));
            // Underglow plane (off by default).
            var glow = GameObject.CreatePrimitive(PrimitiveType.Plane);
            glow.name = "Underglow";
            glow.transform.SetParent(root.transform);
            glow.transform.localPosition = new Vector3(0, 0.06f, 0);
            glow.transform.localScale = new Vector3(0.22f, 1f, 0.48f);
            glow.GetComponent<Renderer>().material = glowMat;
            Object.Destroy(glow.GetComponent<Collider>());
            glow.SetActive(false);

            // --- Wheels (pivot gets steer+spin; mesh child axis mapped to X) ---
            string[] ids = { "FL", "FR", "RL", "RR" };
            Vector3[] pos =
            {
                new Vector3(-0.88f, 0.34f, 1.45f), new Vector3(0.88f, 0.34f, 1.45f),
                new Vector3(-0.88f, 0.34f, -1.45f), new Vector3(0.88f, 0.34f, -1.45f),
            };
            var pivots = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                var pivot = new GameObject($"Wheel_{ids[i]}").transform;
                pivot.SetParent(root.transform);
                pivot.localPosition = pos[i];
                var tyre = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                tyre.name = "Tyre";
                tyre.transform.SetParent(pivot);
                tyre.transform.localRotation = Quaternion.Euler(0, 0, 90f);
                tyre.transform.localScale = new Vector3(0.34f, 0.3f, 0.34f);
                tyre.GetComponent<Renderer>().material = tyreMat;
                Object.Destroy(tyre.GetComponent<Collider>());
                var rim = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                rim.name = $"Rim_{ids[i]}";
                rim.transform.SetParent(pivot);
                rim.transform.localRotation = Quaternion.Euler(0, 0, 90f);
                rim.transform.localScale = new Vector3(0.19f, 0.32f, 0.19f);
                rim.GetComponent<Renderer>().material = rimMat;
                Object.Destroy(rim.GetComponent<Collider>());
                pivots[i] = pivot;
            }

            // --- Physics ---
            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0, 0.65f, 0);
            col.size = new Vector3(1.9f, 1.1f, 4.4f);
            var rb = root.AddComponent<Rigidbody>();
            rb.mass = data.MassKg;

            // --- Behaviour ---
            var car = root.AddComponent<VehicleController>();
            car.BindVisuals(pivots, tilt);
            car.Configure(data, isPlayer ? 0 : -1);
            var fx = root.AddComponent<VehicleEffects>();
            fx.Bind(new[] { tail.GetComponent<Renderer>() }, glow.GetComponent<Renderer>());
            root.AddComponent<VehicleAudioBridge>();

            return root;
        }

        private static GameObject AddBox(Transform parent, string name, Material mat, Vector3 pos, Vector3 size)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent);
            go.transform.localPosition = pos;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().material = mat;
            Object.Destroy(go.GetComponent<Collider>());
            return go;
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
