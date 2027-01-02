using System;
using UnityEngine;
using Apex.Physics;
using Apex.Racing;

namespace Apex.Editor
{
    /// <summary>
    /// Procedural track art builder. Tokyo (#7) was first; #20 generalizes to
    /// all 8 tracks via TrackArtSpec themes + TrackProps dressing. Tokyo's
    /// preset reproduces the original geometry exactly (same meshes, counts,
    /// colliders) — only material names changed.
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

        public static TrackArtReport Build(TrackPath path) => Build(path, TrackArtSpec.Tokyo());

        public static TrackArtReport Build(TrackPath path, TrackArtSpec spec)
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

            var root = new GameObject(spec.TrackId == "MAP01" ? "TokyoTrackArt" : spec.TrackId + "TrackArt");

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

            var mats = TrackMats.FromSpec(spec);
            int tris = 0;

            // 1. Road ribbon (single-sided, faces +Y).
            var road = new TrackMeshData();
            for (int i = 0; i < samples; i++)
                road.AddQuad(
                    center[i] + side[i] * half + Up(RoadLift),
                    center[i] - side[i] * half + Up(RoadLift),
                    center[i + 1] - side[i + 1] * half + Up(RoadLift),
                    center[i + 1] + side[i + 1] * half + Up(RoadLift),
                    Vector3.up,
                    UvStrip(i, samples, length, half));
            tris += Emit(root, "Road", road, mats.Asphalt, true);
            var surf = root.transform.Find("Road").gameObject.AddComponent<SurfaceTag>();
            surf.Surface = SurfaceType.Asphalt;

            // 2. Markings: center dashes + start checker (+ finish checker on sprints).
            var mark = new TrackMeshData();
            if (spec.Dashes)
            {
                float dashLen = 3f, dashGap = 9f;
                for (float d = dashGap; d < length; d += dashGap)
                {
                    if (NearStart(d, length, 7f)) continue; // keep the start line clean
                    AddStripAlongPath(mark, path, d, d + dashLen, 0f, MarkingLift);
                }
            }
            AddChecker(mark, path, half, 0f);
            if (!path.IsLoop) AddChecker(mark, path, half, length);

            // 3. Barriers: concrete walls, both sides, double-sided quads.
            var wall = new TrackMeshData();
            for (int i = 0; i < samples; i++)
            {
                float o0 = half + WallOffset, o1 = half + WallOffset + WallThick;
                // Left wall (faces +/- side).
                AddWallRun(wall, center[i], side[i], center[i + 1], side[i + 1], -o1, -o0);
                // Right wall.
                AddWallRun(wall, center[i], side[i], center[i + 1], side[i + 1], o0, o1);
            }

            // 4/5. Crowns: orientation cue (colors per theme) + optional edge glow.
            var crownL = new TrackMeshData();
            var crownR = new TrackMeshData();
            for (int i = 0; i < samples; i++)
            {
                AddCrown(crownL, center[i], side[i], center[i + 1], side[i + 1],
                    -(half + WallOffset + WallThick * 0.5f));
                AddCrown(crownR, center[i], side[i], center[i + 1], side[i + 1],
                    half + WallOffset + WallThick * 0.5f);
                if (spec.EdgeGlow)
                {
                    AddStrip(crownL, center[i] - side[i] * (half - 0.6f), side[i],
                        center[i + 1] - side[i + 1] * (half - 0.6f), MarkingLift, 0.16f);
                    AddStrip(crownR, center[i] + side[i] * (half - 0.6f), side[i],
                        center[i + 1] + side[i + 1] * (half - 0.6f), MarkingLift, 0.16f);
                }
            }

            // 6. Tunnel: portal frames + roof + ceiling strips.
            float tunD0 = -100f, tunD1 = -100f;
            var tunnel = new TrackMeshData();
            if (spec.Tunnel)
            {
                tunD0 = length * spec.TunnelStartF;
                tunD1 = length * spec.TunnelEndF;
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
            }

            // 7. Start gantry + banner at d = 0 (faces oncoming traffic).
            {
                Vector3 c = path.GetPointAtDistance(0f);
                Vector3 t = path.GetTangentAtDistance(0f);
                Vector3 s = Vector3.Cross(Vector3.up, t).normalized;
                float yaw = Mathf.Atan2(t.x, t.z) * Mathf.Rad2Deg;
                wall.AddBox(c - s * (half + 2f) + Up(4f), new Vector3(1.2f, 8f, 1.2f), yaw);
                wall.AddBox(c + s * (half + 2f) + Up(4f), new Vector3(1.2f, 8f, 1.2f), yaw);
                wall.AddBox(c + Up(8f), new Vector3(half * 2f + 6.5f, 1.6f, 1.4f), yaw);
                wall.AddBox(c - t * 0.8f + Up(8f), new Vector3(half * 2f + 2f, 1.5f, 0.2f), yaw);
                var banner = new GameObject("StartBanner");
                banner.transform.SetParent(root.transform, false);
                banner.transform.position = c - t * 0.95f + Up(8f);
                banner.transform.rotation = Quaternion.LookRotation(-t);
                var tm = banner.AddComponent<TextMesh>();
                tm.text = spec.Banner;
                tm.font = Resources.Load<Font>("Fonts/ChakraPetch-Bold")
                    ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                tm.fontSize = 72;
                tm.characterSize = 0.85f;
                tm.anchor = TextAnchor.MiddleCenter;
                tm.alignment = TextAlignment.Center;
                tm.color = spec.BannerColor;
            }

            // 8. Checkpoint gates at 25/50/75% (visual only, no colliders).
            var gates = new TrackMeshData();
            foreach (float f in new[] { 0.25f, 0.5f, 0.75f })
            {
                Vector3 c = path.GetPointAtDistance(length * f);
                Vector3 t = path.GetTangentAtDistance(length * f);
                Vector3 s = Vector3.Cross(Vector3.up, t).normalized;
                float yaw = Mathf.Atan2(t.x, t.z) * Mathf.Rad2Deg;
                gates.AddBox(c - s * (half + 1.6f) + Up(1.6f), new Vector3(0.7f, 3.2f, 0.7f), yaw);
                gates.AddBox(c + s * (half + 1.6f) + Up(1.6f), new Vector3(0.7f, 3.2f, 0.7f), yaw);
                gates.AddBox(c + Up(6.5f), new Vector3(half * 2f + 4f, 0.35f, 0.35f), yaw);
            }

            // 9. Street lights, alternating sides, skipping the tunnel.
            if (spec.Lamps)
            {
                for (float d = spec.LampSpacing * 0.5f, k = 0f; d < length; d += spec.LampSpacing, k += 1f)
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
            }

            tris += Emit(root, "Markings", mark, mats.Marking, false);
            tris += Emit(root, "Barriers", wall, mats.Concrete, true);
            tris += Emit(root, "NeonLeft", crownL, mats.CrownL, false);
            tris += Emit(root, "NeonRight", crownR, mats.CrownR, false);
            if (spec.Tunnel) tris += Emit(root, "Tunnel", tunnel, mats.ConcreteDark, true);
            tris += Emit(root, "Gates", gates, mats.Gate, false);

            // 10. Theme dressing: skyline/props/ribbon/water per spec.
            tris += TrackProps.BuildProps(root, mats, path, spec, center, samples);

            report.TriangleTotal = tris;
            report.MeshCount = root.transform.childCount;
            report.ColliderCount = root.GetComponentsInChildren<MeshCollider>().Length;
            return report;
        }

        // ---- Pieces ----

        private static void AddChecker(TrackMeshData mark, TrackPath path, float half, float dCenter)
        {
            // 3m band: white squares only, gaps show asphalt beneath.
            for (int r = 0; r < 2; r++)
                for (int c = 0; c < 10; c++)
                {
                    if ((r + c) % 2 != 0) continue;
                    float d0 = dCenter - 1.5f + r * 1.5f, d1 = d0 + 1.5f;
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

        private static void AddStripAlongPath(TrackMeshData m, TrackPath path,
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

        private static void AddStrip(TrackMeshData m, Vector3 c0, Vector3 s0,
            Vector3 c1, float lift, float halfWidth)
        {
            Vector3 s1 = Vector3.Cross(Vector3.up,
                (c1 - c0).sqrMagnitude > 1e-6f ? (c1 - c0).normalized : Vector3.forward).normalized;
            m.AddQuad(c0 + s0 * halfWidth + Up(lift), c0 - s0 * halfWidth + Up(lift),
                c1 - s1 * halfWidth + Up(lift), c1 + s1 * halfWidth + Up(lift), Vector3.up);
        }

        private static Vector3 SideAt(TrackPath path, float d) =>
            Vector3.Cross(Vector3.up, path.GetTangentAtDistance(d)).normalized;

        private static void AddWallRun(TrackMeshData w, Vector3 c0, Vector3 s0,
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

        private static void AddCrown(TrackMeshData m, Vector3 c0, Vector3 s0,
            Vector3 c1, Vector3 s1, float offset)
        {
            Vector3 a0 = c0 + s0 * (offset - 0.18f), b0 = c0 + s0 * (offset + 0.18f);
            Vector3 a1 = c1 + s1 * (offset - 0.18f), b1 = c1 + s1 * (offset + 0.18f);
            float y = WallHeight + 0.06f;
            m.AddQuadDouble(a0 + Up(y), b0 + Up(y), b1 + Up(y), a1 + Up(y), Vector3.up);
        }

        private static bool NearStart(float d, float length, float margin) =>
            d < margin || d > length - margin;

        private static int Emit(GameObject root, string name, TrackMeshData data,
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

        private static Vector2[] UvStrip(int i, int samples, float length, float half)
        {
            // ~8m texture tiles both ways (Repeat wrap) for even texel density.
            float u1 = half * 2f / 8f;
            float v0 = length * i / samples / 8f, v1 = length * (i + 1) / samples / 8f;
            return new[] { new Vector2(0f, v0), new Vector2(u1, v0), new Vector2(u1, v1), new Vector2(0f, v1) };
        }
    }
}
