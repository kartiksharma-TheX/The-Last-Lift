using System;
using System.Collections.Generic;
using UnityEngine;
using Apex.Physics;
using Apex.Racing;

namespace Apex.Editor
{
    /// <summary>
    /// Procedural Tokyo Neon District art pass (issue #7): road ribbon,
    /// markings, concrete barriers with neon crowns, start gantry + banner,
    /// checkpoint gates, drive-through tunnel, street lights, and a glowing
    /// skyline ring — all merged into ~10 meshes + 3 static colliders, built
    /// deterministically from the TrackPath so CI rebuilds are identical.
    /// Physics contract: road ribbon carries a MeshCollider + SurfaceTag so
    /// SurfaceDetector raycasts hit asphalt; barriers/tunnel collide so
    /// VehicleController.OnCollisionEnter fires on wall hits.
    /// </summary>
    public static class TokyoTrackBuilder
    {
        public const float SampleStep = 3f;
        public const float RoadLift = 0.02f;
        public const float MarkingLift = 0.035f;
        public const float WallOffset = 0.7f;
        public const float WallHeight = 1.1f;
        public const float WallThick = 0.5f;
        public const float TunnelStartF = 0.44f;
        public const float TunnelEndF = 0.53f;
        public const int SkylineSeed = 1337;

        [Serializable]
        public struct TrackArtReport
        {
            public int SampleCount;
            public float LengthM;
            public float RoadWidthM;
            public int MeshCount;
            public int TriangleTotal;
            public int ColliderCount;
            public bool HasError;
        }

        public static TrackArtReport Build(TrackPath path)
        {
            var report = new TrackArtReport();
            if (path == null || path.TotalLength <= 0f)
            {
                Debug.LogError("[APEX] TokyoTrackBuilder: path is null or empty.");
                report.HasError = true;
                return report;
            }

            float length = path.TotalLength;
            float half = path.TrackHalfWidth;
            int samples = Mathf.Max(8, Mathf.CeilToInt(length / SampleStep));
            report.SampleCount = samples;
            report.LengthM = length;
            report.RoadWidthM = half * 2f;

            var root = new GameObject("TokyoTrackArt");

            // Sampled centerline frames (shared by every ribbon).
            var center = new Vector3[samples + 1];
            var tangent = new Vector3[samples + 1];
            var side = new Vector3[samples + 1];
            for (int i = 0; i <= samples; i++)
            {
                float d = length * i / samples;
                center[i] = path.GetPointAtDistance(d);
                tangent[i] = path.GetTangentAtDistance(d);
                side[i] = Vector3.Cross(Vector3.up, tangent[i]).normalized;
            }

            var mats = MakeMaterials();
            int tris = 0;

            // 1. Road ribbon (single-sided, faces +Y).
            var road = new MeshData();
            for (int i = 0; i < samples; i++)
                road.AddQuad(
                    center[i] + side[i] * half + Up(RoadLift),
                    center[i] - side[i] * half + Up(RoadLift),
                    center[i + 1] - side[i + 1] * half + Up(RoadLift),
                    center[i + 1] + side[i + 1] * half + Up(RoadLift),
                    Vector3.up,
                    UvStrip(i, samples, length));
            tris += Emit(root, "Road", road, mats.Asphalt, true);
            var surf = root.transform.Find("Road").gameObject.AddComponent<SurfaceTag>();
            surf.Surface = SurfaceType.Asphalt;

            // 2. Markings: center dashes + start checker + tunnel strips + lamp heads.
            var mark = new MeshData();
            float dashLen = 3f, dashGap = 9f;
            for (float d = dashGap; d < length; d += dashGap)
            {
                if (NearStart(d, length, 7f)) continue; // keep the start line clean
                AddStripAlongPath(mark, path, d, d + dashLen, 0f, MarkingLift);
            }
            AddChecker(mark, path, half);
            // (tunnel strips + lamp heads appended below; same mesh/material)

            // 3. Barriers: concrete walls, both sides, double-sided quads.
            var wall = new MeshData();
            for (int i = 0; i < samples; i++)
            {
                float o0 = half + WallOffset, o1 = half + WallOffset + WallThick;
                // Left wall (faces +/- side).
                AddWallRun(wall, center[i], side[i], center[i + 1], side[i + 1], -o1, -o0);
                // Right wall.
                AddWallRun(wall, center[i], side[i], center[i + 1], side[i + 1], o0, o1);
            }

            // 4/5. Neon crowns: left cyan, right magenta (orientation cue).
            var neonL = new MeshData();
            var neonR = new MeshData();
            for (int i = 0; i < samples; i++)
            {
                AddCrown(neonL, center[i], side[i], center[i + 1], side[i + 1],
                    -(half + WallOffset + WallThick * 0.5f));
                AddCrown(neonR, center[i], side[i], center[i + 1], side[i + 1],
                    half + WallOffset + WallThick * 0.5f);
                // Edge glow lines on the asphalt, same materials.
                AddStrip(neonL, center[i] - side[i] * (half - 0.6f), side[i],
                    center[i + 1] - side[i + 1] * (half - 0.6f), MarkingLift, 0.16f);
                AddStrip(neonR, center[i] + side[i] * (half - 0.6f), side[i],
                    center[i + 1] + side[i + 1] * (half - 0.6f), MarkingLift, 0.16f);
            }

            // 6. Tunnel: portal frames + roof + ceiling strips.
            var tunnel = new MeshData();
            float tunD0 = length * TunnelStartF, tunD1 = length * TunnelEndF;
            float postX = half + 1.5f;
            for (float d = tunD0; d <= tunD1 + 0.01f; d += 4f)
            {
                Vector3 c = path.GetPointAtDistance(d);
                Vector3 t = path.GetTangentAtDistance(d);
                Vector3 s = Vector3.Cross(Vector3.up, t).normalized;
                float yaw = Mathf.Atan2(t.x, t.z) * Mathf.Rad2Deg;
                tunnel.AddBox(c - s * postX + Up(3.75f), new Vector3(1f, 7.5f, 1f), yaw);
                tunnel.AddBox(c + s * postX + Up(3.75f), new Vector3(1f, 7.5f, 1f), yaw);
                tunnel.AddBox(c + Up(7.6f), new Vector3(postX * 2f + 2f, 1.2f, 1.2f), yaw);
                // Roof panel to next frame.
                float dn = Mathf.Min(d + 4f, tunD1);
                if (dn > d + 0.01f)
                {
                    Vector3 cn = path.GetPointAtDistance(dn);
                    Vector3 sn = Vector3.Cross(Vector3.up, path.GetTangentAtDistance(dn)).normalized;
                    tunnel.AddQuadDouble(
                        c - s * (postX + 0.5f) + Up(8.25f), c + s * (postX + 0.5f) + Up(8.25f),
                        cn + sn * (postX + 0.5f) + Up(8.25f), cn - sn * (postX + 0.5f) + Up(8.25f),
                        Vector3.up);
                }
            }
            AddStripAlongPath(mark, path, tunD0, tunD1, 4.5f, 7.9f, 0.3f); // ceiling L
            AddStripAlongPath(mark, path, tunD0, tunD1, -4.5f, 7.9f, 0.3f); // ceiling R

            // 7. Start gantry + banner at d = 0 (faces oncoming traffic).
            {
                Vector3 c = path.GetPointAtDistance(0f);
                Vector3 t = path.GetTangentAtDistance(0f);
                Vector3 s = Vector3.Cross(Vector3.up, t).normalized;
                float yaw = Mathf.Atan2(t.x, t.z) * Mathf.Rad2Deg;
                wall.AddBox(c - s * 11f + Up(4f), new Vector3(1.2f, 8f, 1.2f), yaw);
                wall.AddBox(c + s * 11f + Up(4f), new Vector3(1.2f, 8f, 1.2f), yaw);
                wall.AddBox(c + Up(8f), new Vector3(24.5f, 1.6f, 1.4f), yaw);
                wall.AddBox(c - t * 0.8f + Up(8f), new Vector3(20f, 1.5f, 0.2f), yaw);
                var banner = new GameObject("StartBanner");
                banner.transform.SetParent(root.transform, false);
                banner.transform.position = c - t * 0.95f + Up(8f);
                banner.transform.rotation = Quaternion.LookRotation(-t);
                var tm = banner.AddComponent<TextMesh>();
                tm.text = "TOKYO NEON GP";
                tm.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                tm.fontSize = 72;
                tm.characterSize = 0.85f;
                tm.anchor = TextAnchor.MiddleCenter;
                tm.alignment = TextAlignment.Center;
                tm.color = new Color(0.4f, 1f, 1f);
            }

            // 8. Checkpoint gates at 25/50/75% (visual only, no colliders).
            var gates = new MeshData();
            foreach (float f in new[] { 0.25f, 0.5f, 0.75f })
            {
                Vector3 c = path.GetPointAtDistance(length * f);
                Vector3 t = path.GetTangentAtDistance(length * f);
                Vector3 s = Vector3.Cross(Vector3.up, t).normalized;
                float yaw = Mathf.Atan2(t.x, t.z) * Mathf.Rad2Deg;
                gates.AddBox(c - s * 10.6f + Up(1.6f), new Vector3(0.7f, 3.2f, 0.7f), yaw);
                gates.AddBox(c + s * 10.6f + Up(1.6f), new Vector3(0.7f, 3.2f, 0.7f), yaw);
                gates.AddBox(c + Up(6.5f), new Vector3(22f, 0.35f, 0.35f), yaw);
            }

            // 9. Street lights every 25m, alternating sides, skipping tunnel.
            for (float d = 12.5f, k = 0f; d < length; d += 25f, k += 1f)
            {
                if (d > tunD0 - 6f && d < tunD1 + 6f) continue;
                float dir = (Mathf.RoundToInt(k) % 2 == 0) ? -1f : 1f;
                Vector3 c = path.GetPointAtDistance(d);
                Vector3 t = path.GetTangentAtDistance(d);
                Vector3 s = Vector3.Cross(Vector3.up, t).normalized;
                float yaw = Mathf.Atan2(t.x, t.z) * Mathf.Rad2Deg;
                Vector3 base_ = c + s * (dir * (half + 2.5f));
                wall.AddBox(base_ + Up(4.25f), new Vector3(0.35f, 8.5f, 0.35f), yaw);
                wall.AddBox(base_ - s * (dir * 1.1f) + Up(8.3f), new Vector3(2.5f, 0.25f, 0.25f), yaw);
                mark.AddBox(base_ - s * (dir * 2.1f) + Up(8.15f), new Vector3(1.4f, 0.25f, 0.6f), yaw);
            }

            tris += Emit(root, "Markings", mark, mats.GlowWarm, false);
            tris += Emit(root, "Barriers", wall, mats.Concrete, true);
            tris += Emit(root, "NeonLeft", neonL, mats.NeonCyan, false);
            tris += Emit(root, "NeonRight", neonR, mats.NeonPink, false);
            tris += Emit(root, "Tunnel", tunnel, mats.ConcreteDark, true);
            tris += Emit(root, "Gates", gates, mats.GlowOrange, false);

            // 10. Skyline ring (seeded = deterministic).
            tris += BuildSkyline(root, mats, center, samples);

            report.TriangleTotal = tris;
            report.MeshCount = root.transform.childCount;
            report.ColliderCount = root.GetComponentsInChildren<MeshCollider>().Length;
            return report;
        }

        // ---- Pieces ----

        private static void AddChecker(MeshData mark, TrackPath path, float half)
        {
            // 3m band at d=0: white squares only, gaps show asphalt beneath.
            for (int r = 0; r < 2; r++)
                for (int c = 0; c < 10; c++)
                {
                    if ((r + c) % 2 != 0) continue;
                    float d0 = -1.5f + r * 1.5f, d1 = d0 + 1.5f;
                    float x0 = -half + c * (half * 2f / 10f), x1 = x0 + half * 2f / 10f;
                    Vector3 p00 = PathPoint(path, d0, x0, MarkingLift);
                    Vector3 p01 = PathPoint(path, d0, x1, MarkingLift);
                    Vector3 p11 = PathPoint(path, d1, x1, MarkingLift);
                    Vector3 p10 = PathPoint(path, d1, x0, MarkingLift);
                    mark.AddQuad(p00, p01, p11, p10, Vector3.up);
                }
        }

        private static Vector3 PathPoint(TrackPath path, float d, float lateral, float lift)
        {
            Vector3 c = path.GetPointAtDistance(d);
            Vector3 s = Vector3.Cross(Vector3.up, path.GetTangentAtDistance(d)).normalized;
            return c + s * lateral + Up(lift);
        }

        private static void AddStripAlongPath(MeshData m, TrackPath path,
            float d0, float d1, float lateral, float lift, float halfWidth = 0.14f)
        {
            // Subdivide long strips so they follow curves (4m chords max).
            int n = Mathf.Max(1, Mathf.CeilToInt((d1 - d0) / 4f));
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.Lerp(d0, d1, (float)i / n);
                float b = Mathf.Lerp(d0, d1, (float)(i + 1) / n);
                AddStrip(m, PathPoint(path, a, lateral, 0f), SideAt(path, a),
                    PathPoint(path, b, lateral, 0f), lift, halfWidth);
            }
        }

        private static void AddStrip(MeshData m, Vector3 c0, Vector3 s0,
            Vector3 c1, float lift, float halfWidth)
        {
            Vector3 s1 = Vector3.Cross(Vector3.up,
                (c1 - c0).sqrMagnitude > 1e-6f ? (c1 - c0).normalized : Vector3.forward).normalized;
            m.AddQuad(c0 + s0 * halfWidth + Up(lift), c0 - s0 * halfWidth + Up(lift),
                c1 - s1 * halfWidth + Up(lift), c1 + s1 * halfWidth + Up(lift), Vector3.up);
        }

        private static Vector3 SideAt(TrackPath path, float d) =>
            Vector3.Cross(Vector3.up, path.GetTangentAtDistance(d)).normalized;

        private static void AddWallRun(MeshData w, Vector3 c0, Vector3 s0,
            Vector3 c1, Vector3 s1, float offA, float offB)
        {
            // offA = outer face, offB = inner face (both signed, |offA|>|offB|).
            Vector3 in0 = c0 + s0 * offB, in1 = c1 + s1 * offB;
            Vector3 out0 = c0 + s0 * offA, out1 = c1 + s1 * offA;
            w.AddQuadDouble(in0, in1, in1 + Up(WallHeight), in0 + Up(WallHeight), s0);
            w.AddQuadDouble(out1, out0, out0 + Up(WallHeight), out1 + Up(WallHeight), -s0);
            w.AddQuadDouble(in0 + Up(WallHeight), out0 + Up(WallHeight),
                out1 + Up(WallHeight), in1 + Up(WallHeight), Vector3.up);
        }

        private static void AddCrown(MeshData m, Vector3 c0, Vector3 s0,
            Vector3 c1, Vector3 s1, float offset)
        {
            Vector3 a0 = c0 + s0 * (offset - 0.18f), b0 = c0 + s0 * (offset + 0.18f);
            Vector3 a1 = c1 + s1 * (offset - 0.18f), b1 = c1 + s1 * (offset + 0.18f);
            float y = WallHeight + 0.06f;
            m.AddQuadDouble(a0 + Up(y), b0 + Up(y), b1 + Up(y), a1 + Up(y), Vector3.up);
        }

        private static bool NearStart(float d, float length, float margin) =>
            d < margin || d > length - margin;

        private static int BuildSkyline(GameObject root, Mats mats,
            Vector3[] center, int samples)
        {
            var rng = new System.Random(SkylineSeed);
            var centroid = Vector3.zero;
            for (int i = 0; i < samples; i++) centroid += center[i];
            centroid /= samples;

            var dark = new MeshData();
            var cool = new MeshData();
            var warm = new MeshData();
            int count = 44;
            for (int i = 0; i < count; i++)
            {
                float ang = (float)i / count * Mathf.PI * 2f + (float)rng.NextDouble() * 0.1f;
                Vector3 dir = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                float dist = 200f + (float)rng.NextDouble() * 60f;
                // Push out until clear of the road ribbon.
                for (int push = 0; push < 6; push++)
                {
                    Vector3 p = centroid + dir * dist;
                    bool clear = true;
                    for (int s = 0; s < samples; s += 4)
                        if ((center[s] - p).sqrMagnitude < 30f * 30f) { clear = false; break; }
                    if (clear) break;
                    dist += 25f;
                }
                Vector3 pos = centroid + dir * dist;
                float w = 20f + (float)rng.NextDouble() * 24f;
                float h = 35f + (float)rng.NextDouble() * 95f;
                float dep = 20f + (float)rng.NextDouble() * 24f;
                float yaw = Mathf.Atan2(-dir.x, -dir.z) * Mathf.Rad2Deg
                    + ((float)rng.NextDouble() - 0.5f) * 20f;
                dark.AddBox(pos + Up(h * 0.5f), new Vector3(w, h, dep), yaw);
                // Window bands on the track-facing side (single quads).
                var glow = (i % 2 == 0) ? cool : warm;
                Quaternion q = Quaternion.Euler(0f, yaw, 0f);
                foreach (float hf in new[] { 0.45f, 0.75f })
                {
                    Vector3 faceC = pos + q * new Vector3(0f, h * hf, dep * 0.5f + 0.3f);
                    Vector3 right = q * Vector3.right;
                    Vector3 up = Vector3.up;
                    float hw = w * 0.35f;
                    glow.AddQuadDouble(faceC - right * hw - up * 0.6f, faceC + right * hw - up * 0.6f,
                        faceC + right * hw + up * 0.6f, faceC - right * hw + up * 0.6f, q * Vector3.forward);
                }
            }
            int tris = 0;
            tris += Emit(root, "Skyline", dark, mats.Building, false);
            tris += Emit(root, "SkylineGlowCool", cool, mats.NeonCyan, false);
            tris += Emit(root, "SkylineGlowWarm", warm, mats.GlowWarm, false);
            return tris;
        }

        // ---- Materials / emit ----

        private sealed class Mats
        {
            public Material Asphalt, Concrete, ConcreteDark, Building;
            public Material GlowWarm, GlowOrange, NeonCyan, NeonPink;
        }

        private static Mats MakeMaterials()
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            return new Mats
            {
                Asphalt = Flat(lit, "Tokyo_Asphalt", new Color(0.10f, 0.10f, 0.13f), 0.25f),
                Concrete = Flat(lit, "Tokyo_Concrete", new Color(0.16f, 0.16f, 0.19f), 0.1f),
                ConcreteDark = Flat(lit, "Tokyo_ConcreteDark", new Color(0.07f, 0.07f, 0.10f), 0.05f),
                Building = Flat(lit, "Tokyo_Building", new Color(0.045f, 0.055f, 0.09f), 0f),
                GlowWarm = Glow(lit, "Tokyo_GlowWarm", new Color(1f, 0.85f, 0.6f), 2f),
                GlowOrange = Glow(lit, "Tokyo_GlowOrange", new Color(1f, 0.45f, 0.1f), 2.5f),
                NeonCyan = Glow(lit, "Tokyo_NeonCyan", new Color(0.2f, 0.9f, 1f), 3f),
                NeonPink = Glow(lit, "Tokyo_NeonPink", new Color(1f, 0.2f, 0.8f), 3f),
            };
        }

        private static Material Flat(Shader lit, string name, Color c, float smooth)
        {
            var m = new Material(lit) { name = name };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            else if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            return m;
        }

        private static Material Glow(Shader lit, string name, Color c, float intensity)
        {
            var m = new Material(lit) { name = name };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c * 0.25f);
            else if (m.HasProperty("_Color")) m.SetColor("_Color", c * 0.25f);
            m.EnableKeyword("_EMISSION");
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", c * intensity);
            return m;
        }

        private static int Emit(GameObject root, string name, MeshData data,
            Material mat, bool collider)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            var mf = go.AddComponent<MeshFilter>();
            var mesh = data.ToMesh(name);
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            if (collider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            return data.TriCount;
        }

        private static Vector3 Up(float y) => new Vector3(0f, y, 0f);

        private static Vector2[] UvStrip(int i, int samples, float length)
        {
            float v0 = length * i / samples / 8f, v1 = length * (i + 1) / samples / 8f;
            return new[] { new Vector2(0f, v0), new Vector2(1f, v0), new Vector2(1f, v1), new Vector2(0f, v1) };
        }

        // ---- Merged-mesh accumulator ----

        private sealed class MeshData
        {
            private readonly List<Vector3> _v = new List<Vector3>();
            private readonly List<Vector3> _n = new List<Vector3>();
            private readonly List<Vector2> _uv = new List<Vector2>();
            private readonly List<int> _t = new List<int>();

            public int TriCount => _t.Count / 3;
            public int VertCount => _v.Count;

            /// <summary>CCW quad viewed from the normal side.</summary>
            public void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n,
                Vector2[] uv = null)
            {
                int base_ = _v.Count;
                _v.Add(a); _v.Add(b); _v.Add(c); _v.Add(d);
                _n.Add(n); _n.Add(n); _n.Add(n); _n.Add(n);
                if (uv != null) _uv.AddRange(uv);
                else { _uv.Add(Vector2.zero); _uv.Add(Vector2.right); _uv.Add(Vector2.one); _uv.Add(Vector2.up); }
                _t.Add(base_); _t.Add(base_ + 1); _t.Add(base_ + 2);
                _t.Add(base_); _t.Add(base_ + 2); _t.Add(base_ + 3);
            }

            /// <summary>Both windings: for walls/roofs seen from either side.</summary>
            public void AddQuadDouble(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n)
            {
                AddQuad(a, b, c, d, n);
                AddQuad(d, c, b, a, -n);
            }

            /// <summary>24-vert box, yawed about Y. Faces verified CCW-out.</summary>
            public void AddBox(Vector3 center, Vector3 size, float yawDeg)
            {
                Vector3 h = size * 0.5f;
                Quaternion q = Quaternion.Euler(0f, yawDeg, 0f);
                Vector3 P(float x, float y, float z) => center + q * new Vector3(x * h.x, y * h.y, z * h.z);
                AddQuad(P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1), P(-1, 1, -1), q * Vector3.up);
                AddQuad(P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), P(-1, -1, 1), q * Vector3.down);
                AddQuad(P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), q * Vector3.forward);
                AddQuad(P(1, -1, -1), P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), q * Vector3.back);
                AddQuad(P(1, -1, 1), P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), q * Vector3.right);
                AddQuad(P(-1, -1, -1), P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), q * Vector3.left);
            }

            public Mesh ToMesh(string name)
            {
                var mesh = new Mesh { name = name };
                if (_v.Count > 60000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.SetVertices(_v);
                mesh.SetNormals(_n);
                mesh.SetUVs(0, _uv);
                mesh.SetTriangles(_t, 0);
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
