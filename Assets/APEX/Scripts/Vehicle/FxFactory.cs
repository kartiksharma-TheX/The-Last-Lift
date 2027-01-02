using System.Collections.Generic;
using UnityEngine;
using Apex.Core;

namespace Apex.Vehicle
{
    /// <summary>
    /// Code-built VFX (#21): pooled one-shot prefabs (smoke puffs, sparks,
    /// confetti, skidmarks) plus per-car nitro flames and tyre smoke. Default
    /// particle material + vertex colors only — zero shader/texture risk.
    /// </summary>
    public static class FxFactory
    {
        public const string SkidPuffKey = "SkidPuff";
        public const string SparksKey = "Sparks";
        public const string ConfettiKey = "Confetti";
        public const string SkidMarkKey = "SkidMark";

        private static PoolManager _registeredTo;

        /// <summary>Registers all FX pools once per PoolManager instance.</summary>
        public static void RegisterOnce()
        {
            var pm = PoolManager.Instance;
            if (pm == null || _registeredTo == pm) return;
            _registeredTo = pm;
            Register(pm, SkidPuffKey, SkidPuffPrefab(), 24, 96);
            Register(pm, SparksKey, SparksPrefab(), 16, 64);
            Register(pm, ConfettiKey, ConfettiPrefab(), 8, 32);
            Register(pm, SkidMarkKey, SkidMarkPrefab(), 48, 160);
        }

        private static void Register(PoolManager pm, string key, GameObject prefab, int prewarm, int max)
        {
            pm.Register(new PoolManager.PoolConfig { Key = key, Prefab = prefab, Prewarm = prewarm, MaxSize = max });
            prefab.SetActive(false); // template sleeps; prewarmed clones do the work
        }

        // ---- Pooled one-shots (playOnAwake: Spawn activation fires them) ----

        private static ParticleSystem PuffBase(string name, int burst, float lifetime,
            float speed, float size, Color color, float gravity)
        {
            var go = new GameObject(name);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = true;
            main.startLifetime = lifetime;
            main.startSpeed = speed;
            main.startSize = size;
            main.startColor = color;
            main.gravityModifier = gravity;
            main.maxParticles = 64;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[]
            {
                new ParticleSystem.Burst(0f, (short)burst, (short)burst),
            });
            return ps;
        }

        private static GameObject SkidPuffPrefab()
        {
            var ps = PuffBase("FX_SkidPuff", 6, 0.7f, 2f, 0.6f,
                new Color(0.7f, 0.7f, 0.7f, 0.55f), -0.3f);
            var sz = ps.sizeOverLifetime;
            sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f,
                new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(1f, 1.8f)));
            return ps.gameObject;
        }

        private static GameObject SparksPrefab()
        {
            var ps = PuffBase("FX_Sparks", 14, 0.5f, 9f, 0.12f,
                new Color(1f, 0.75f, 0.25f), 9f);
            return ps.gameObject;
        }

        private static GameObject ConfettiPrefab()
        {
            var ps = PuffBase("FX_Confetti", 40, 2.2f, 6f, 0.16f, Color.white, 3f);
            var main = ps.main;
            main.maxParticles = 120;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[]
                {
                    new GradientColorKey(Color.red, 0f),
                    new GradientColorKey(Color.yellow, 0.25f),
                    new GradientColorKey(Color.green, 0.5f),
                    new GradientColorKey(Color.cyan, 0.75f),
                    new GradientColorKey(Color.magenta, 1f),
                },
                new[]
                {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(1f, 0.8f),
                    new GradientAlphaKey(0f, 1f),
                });
            col.color = grad;
            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.z = 180f;
            return ps.gameObject;
        }

        private static GameObject SkidMarkPrefab()
        {
            var go = new GameObject("FX_SkidMark");
            var mf = go.AddComponent<MeshFilter>();
            var mesh = new Mesh { name = "SkidMark" };
            mesh.SetVertices(new List<Vector3>
            {
                new Vector3(-0.2f, 0f, -0.7f), new Vector3(0.2f, 0f, -0.7f),
                new Vector3(0.2f, 0f, 0.7f), new Vector3(-0.2f, 0f, 0.7f),
            });
            mesh.SetNormals(new List<Vector3> { Vector3.up, Vector3.up, Vector3.up, Vector3.up });
            mesh.SetUVs(0, new List<Vector2> { Vector2.zero, Vector2.right, Vector2.one, Vector2.up });
            mesh.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0); // faces +Y
            mesh.RecalculateBounds();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            mat.name = "FX_SkidMark";
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(0.04f, 0.04f, 0.04f));
            else if (mat.HasProperty("_Color")) mat.SetColor("_Color", new Color(0.04f, 0.04f, 0.04f));
            mr.sharedMaterial = mat;
            return go;
        }

        // ---- Per-car systems (attached, toggled by VehicleEffects) ----

        public static ParticleSystem[] BuildNitroFlames(Transform parent,
            float xOff, float y, float z, bool electric)
        {
            var arr = new ParticleSystem[2];
            for (int i = 0; i < 2; i++)
            {
                var go = new GameObject(i == 0 ? "NitroFlameL" : "NitroFlameR");
                go.transform.SetParent(parent, false);
                go.transform.localPosition = new Vector3(i == 0 ? -xOff : xOff, y, z);
                go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f); // cone -> backwards
                var ps = go.AddComponent<ParticleSystem>();
                var main = ps.main;
                main.loop = true;
                main.playOnAwake = false;
                main.startLifetime = 0.3f;
                main.startSpeed = 8f;
                main.startSize = 0.35f;
                main.startColor = electric ? new Color(0.3f, 0.8f, 1f) : new Color(1f, 0.5f, 0.1f);
                main.gravityModifier = 0f;
                main.maxParticles = 48;
                var emission = ps.emission;
                emission.rateOverTime = 70f;
                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = 10f;
                shape.radius = 0.12f;
                var col = ps.colorOverLifetime;
                col.enabled = true;
                var grad = new Gradient();
                grad.SetKeys(
                    new[]
                    {
                        new GradientColorKey(Color.white, 0f),
                        new GradientColorKey(Color.white, 1f),
                    },
                    new[]
                    {
                        new GradientAlphaKey(1f, 0f),
                        new GradientAlphaKey(0f, 1f),
                    });
                col.color = grad;
                arr[i] = ps;
            }
            return arr;
        }

        public static ParticleSystem[] BuildTyreSmoke(Transform parent, Vector3[] localPos)
        {
            var arr = new ParticleSystem[localPos.Length];
            for (int i = 0; i < localPos.Length; i++)
            {
                var go = new GameObject("TyreSmoke" + i);
                go.transform.SetParent(parent, false);
                go.transform.localPosition = localPos[i] + Vector3.up * 0.3f;
                var ps = go.AddComponent<ParticleSystem>();
                var main = ps.main;
                main.loop = true;
                main.playOnAwake = false;
                main.startLifetime = 0.9f;
                main.startSpeed = 1.5f;
                main.startSize = 0.5f;
                main.startColor = new Color(0.7f, 0.7f, 0.7f, 0.5f);
                main.gravityModifier = -0.2f;
                main.maxParticles = 60;
                var emission = ps.emission;
                emission.rateOverTime = 0f; // VehicleEffects toggles 0/40
                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = 0.3f;
                arr[i] = ps;
            }
            return arr;
        }

        public static Transform[] BuildSkidAnchors(Transform parent, Vector3[] localPos)
        {
            var arr = new Transform[localPos.Length];
            for (int i = 0; i < localPos.Length; i++)
            {
                var go = new GameObject("SkidAnchor" + i);
                go.transform.SetParent(parent, false);
                go.transform.localPosition = new Vector3(localPos[i].x, 0.05f, localPos[i].z);
                arr[i] = go.transform;
            }
            return arr;
        }
    }
}
