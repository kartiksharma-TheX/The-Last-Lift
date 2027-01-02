using System.Collections.Generic;
using UnityEngine;
using Apex.Racing;

namespace Apex.Editor
{
    /// <summary>
    /// Premium procedural nature (#30): gnarled sakura (cherry blossom)
    /// trees with layered petal-canopy cards + fallen-petal carpet, cone-
    /// layer pines and curved-arch palms replacing the box trees. All
    /// seeded-deterministic; canopy cards share one alpha-cutout material
    /// so an avenue costs a single draw call.
    /// </summary>
    public static class TrackNature
    {
        // ---------------- sakura (cherry blossom) ----------------

        public static void AddSakura(TrackMeshData blossom, TrackMeshData bark,
            Vector3 pos, float yaw, System.Random rng)
        {
            float s = 0.85f + (float)rng.NextDouble() * 0.5f;
            // Gnarled trunk: 3 wandering tapered segments, buried base.
            Vector3 p = pos + Vector3.down * 0.3f;
            Vector3 dir = Vector3.up;
            float r = 0.34f * s;
            for (int i = 0; i < 3; i++)
            {
                float segLen = (1.1f + (float)rng.NextDouble() * 0.5f) * s;
                dir = (dir + new Vector3(
                    ((float)rng.NextDouble() - 0.5f) * 0.7f, 0f,
                    ((float)rng.NextDouble() - 0.5f) * 0.7f)).normalized;
                Vector3 q = p + dir * segLen;
                bark.AddTapered(p, q, r, r * 0.62f, 7);
                p = q;
                r *= 0.62f;
            }
            // Vase crown: 5 two-joint branches from the crown point.
            var tips = new List<Vector3>(5);
            for (int b = 0; b < 5; b++)
            {
                float ba = yaw * Mathf.Deg2Rad + b * Mathf.PI * 2f / 5f
                    + ((float)rng.NextDouble() - 0.5f) * 0.5f;
                Vector3 bd = new Vector3(Mathf.Cos(ba),
                    0.55f + (float)rng.NextDouble() * 0.3f, Mathf.Sin(ba)).normalized;
                Vector3 tip = p + bd * (1.6f + (float)rng.NextDouble() * 1.2f) * s;
                Vector3 mid = (p + tip) * 0.5f + Vector3.up * 0.2f * s;
                bark.AddTapered(p, mid, 0.13f * s, 0.08f * s, 5);
                bark.AddTapered(mid, tip, 0.08f * s, 0.03f * s, 5);
                tips.Add(tip);
            }
            // Canopy: paired cards per tip + crown cap + petal carpet.
            foreach (var tip in tips)
            {
                float w = (2.4f + (float)rng.NextDouble()) * s;
                float h = (2.0f + (float)rng.NextDouble() * 0.8f) * s;
                float y0 = (float)rng.NextDouble() * 360f;
                blossom.AddCard(tip + Vector3.up * 0.45f * s, w, h,
                    y0, ((float)rng.NextDouble() - 0.5f) * 50f);
                blossom.AddCard(tip + Vector3.up * 0.15f * s, w * 0.7f, h * 0.7f,
                    y0 + 90f + (float)rng.NextDouble() * 30f,
                    ((float)rng.NextDouble() - 0.5f) * 60f);
            }
            blossom.AddCard(p + Vector3.up * 1.3f * s, 3f * s, 2.4f * s,
                (float)rng.NextDouble() * 360f, -15f - (float)rng.NextDouble() * 20f);
            blossom.AddCard(pos + Vector3.up * 0.08f, 5.5f * s, 5.5f * s, yaw, 90f);
        }

        /// <summary>
        /// Start-straight sakura rows + mid-track groves, with a looping
        /// petal-fall particle volume over the avenue.
        /// </summary>
        public static void BuildSakuraAvenue(GameObject root, TrackPath path,
            TrackArtSpec spec, float half, TrackMeshData blossom, TrackMeshData bark)
        {
            var rng = new System.Random(spec.PropSeed + 3001);
            float length = path.TotalLength;
            float d = 60f;
            float end = Mathf.Min(420f, length - 60f);
            Vector3 midC = path.GetPointAtDistance(Mathf.Min(240f, length * 0.5f));
            while (d < end)
            {
                foreach (float side in new[] { -1f, 1f })
                {
                    Vector3 c = path.GetPointAtDistance(d);
                    Vector3 t = path.GetTangentAtDistance(d);
                    Vector3 s = Vector3.Cross(Vector3.up, t).normalized;
                    float lateral = side * (half + 13f + (float)rng.NextDouble() * 4f);
                    Vector3 pos = c + s * lateral;
                    pos.y = c.y - 3f;
                    AddSakura(blossom, bark, pos, (float)rng.NextDouble() * 360f, rng);
                }
                d += 30f;
            }
            for (int g = 0; g < 3; g++)
            {
                float gd = length * (0.35f + g * 0.15f);
                Vector3 gc = path.GetPointAtDistance(gd);
                Vector3 gt = path.GetTangentAtDistance(gd);
                Vector3 gs = Vector3.Cross(Vector3.up, gt).normalized;
                for (int k = 0; k < 4; k++)
                {
                    float lateral = (k % 2 == 0 ? 1f : -1f)
                        * (half + 22f + (float)rng.NextDouble() * 22f);
                    float along = gd + ((float)rng.NextDouble() - 0.5f) * 60f;
                    Vector3 c = path.GetPointAtDistance(Mathf.Clamp(along, 40f, length - 40f));
                    Vector3 pos = c + gs * lateral;
                    pos.y = c.y - 3f;
                    AddSakura(blossom, bark, pos, (float)rng.NextDouble() * 360f, rng);
                }
            }
            Vector3 petalAt = new Vector3(midC.x, midC.y + 4f, midC.z);
            BuildPetalFall(root, petalAt, 90f);
        }

        /// <summary>Looping petal drift over the avenue (plays on awake).</summary>
        public static GameObject BuildPetalFall(GameObject root, Vector3 center, float size)
        {
            var go = new GameObject("PetalFall");
            go.transform.SetParent(root.transform, false);
            go.transform.position = center;
            var ps = go.AddComponent<ParticleSystem>();
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            var main = ps.main;
            main.startLifetime = 7f;
            main.startSpeed = 1.2f;
            main.startSize = 0.16f;
            main.startColor = new Color(1f, 0.75f, 0.85f, 0.95f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 360f);
            main.gravityModifier = 0.12f;
            main.maxParticles = 400;
            var emission = ps.emission;
            emission.rateOverTime = 45f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(size, 1f, size);
            var spin = ps.rotationOverLifetime;
            spin.enabled = true;
            spin.z = new ParticleSystem.MinMaxCurve(-120f, 120f);
            var drift = ps.velocityOverLifetime;
            drift.enabled = true;
            drift.x = new ParticleSystem.MinMaxCurve(0.4f, 1f);
            return go;
        }

        // ---------------- pine v2 (cone layers, no boxes) ----------------

        public static void AddPineV2(TrackMeshData leaf, TrackMeshData trunk,
            Vector3 pos, System.Random rng)
        {
            float s = 0.8f + (float)rng.NextDouble() * 0.7f;
            trunk.AddTapered(pos + Vector3.down * 0.2f, pos + Vector3.up * 2.2f * s,
                0.28f * s, 0.16f * s, 6);
            float yaw = (float)rng.NextDouble() * 360f;
            float[] ys = { 2.6f, 4.0f, 5.2f, 6.2f };
            float[] rs = { 2.2f, 1.7f, 1.25f, 0.8f };
            float[] hs = { 2.6f, 2.2f, 1.9f, 1.6f };
            for (int i = 0; i < 4; i++)
            {
                float jitter = 1f + ((float)rng.NextDouble() - 0.5f) * 0.12f;
                leaf.AddCone(pos + Vector3.up * ys[i] * s,
                    rs[i] * s * jitter, hs[i] * s, 8, yaw + i * 22.5f);
            }
        }

        // ---------------- palm v2 (curved trunk, arched fronds) ----------------

        public static void AddPalmV2(TrackMeshData frond, TrackMeshData trunk,
            Vector3 pos, float yaw, System.Random rng)
        {
            float h = 6f + (float)rng.NextDouble() * 3f;
            Vector3 leanDir = new Vector3(Mathf.Cos(yaw * Mathf.Deg2Rad), 0f,
                Mathf.Sin(yaw * Mathf.Deg2Rad)) * (0.25f + (float)rng.NextDouble() * 0.45f);
            Vector3 p = pos + Vector3.down * 0.2f;
            for (int i = 0; i < 4; i++)
            {
                Vector3 q = p + Vector3.up * (h / 4f) + leanDir * (i * 0.4f);
                trunk.AddTapered(p, q, 0.30f - i * 0.03f, 0.27f - i * 0.03f, 6);
                p = q;
            }
            for (int f = 0; f < 7; f++)
            {
                float fa = yaw + f * (360f / 7f) + (float)rng.NextDouble() * 20f;
                float fr = fa * Mathf.Deg2Rad;
                Vector3 outDir = new Vector3(Mathf.Cos(fr), 0f, Mathf.Sin(fr));
                float len = 3.1f + (float)rng.NextDouble() * 0.7f;
                frond.AddCard(p + outDir * (len * 0.42f) + Vector3.up * 0.35f,
                    1.4f, len, fa + 90f, -52f - (float)rng.NextDouble() * 14f);
            }
            frond.AddCard(p + Vector3.up * 0.5f, 1.6f, 1.2f, yaw, 0f);
        }
    }
}
