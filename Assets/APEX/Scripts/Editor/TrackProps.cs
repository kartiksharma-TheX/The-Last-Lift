using UnityEngine;
using Apex.Physics;
using Apex.Racing;

namespace Apex.Editor
{
    /// <summary>
    /// Procedural theme dressing for tracks (#20): seeded trackside prop
    /// scatter (palms/pines/rocks/containers/warehouses), skyline rings,
    /// start grandstands, a drivable ground ribbon that follows the road
    /// elevation, and flat water for coastal tracks. All chunky low-poly to
    /// match the car art; every placement is seeded-deterministic.
    /// </summary>
    public static class TrackProps
    {
        private static Vector3 Up(float y) => new Vector3(0f, y, 0f);

        public static int BuildProps(GameObject root, TrackMats mats, TrackPath path,
            TrackArtSpec spec, Vector3[] center, int samples)
        {
            int tris = 0;
            float length = path.TotalLength;
            float half = path.TrackHalfWidth;

            if (!spec.SkipGroundRibbon)
                tris += BuildGroundRibbon(root, mats, spec, center, samples, half);

            if (spec.Water)
                tris += BuildWater(root, mats, spec, center, samples);

            if ((spec.Props & PropSet.Skyline) != 0)
                tris += BuildSkyline(root, mats, spec, center, samples);

            tris += Scatter(root, mats, path, spec, length, half);

            if ((spec.Props & PropSet.Grandstands) != 0)
                tris += BuildGrandstands(root, mats, path, half);

            return tris;
        }

        // ---- Ground ribbon (drivable verges, follows elevation) ----

        private static int BuildGroundRibbon(GameObject root, TrackMats mats,
            TrackArtSpec spec, Vector3[] center, int samples, float half)
        {
            var g = new TrackMeshData();
            float w = spec.GroundRibbonHalf;
            for (int i = 0; i < samples; i++)
            {
                Vector3 t0 = (center[i + 1] - center[i]).normalized;
                Vector3 s0 = Vector3.Cross(Vector3.up, t0).normalized;
                Vector3 t1 = (center[Mathf.Min(i + 2, samples)] - center[i + 1]).normalized;
                if (t1.sqrMagnitude < 1e-6f) t1 = t0;
                Vector3 s1 = Vector3.Cross(Vector3.up, t1).normalized;
                Vector3 a = center[i] - s0 * w + Up(-3f);
                Vector3 b = center[i] + s0 * w + Up(-3f);
                Vector3 c = center[i + 1] + s1 * w + Up(-3f);
                Vector3 d = center[i + 1] - s1 * w + Up(-3f);
                // World-planar UVs: 12m ground tiles, no per-quad stretching.
                g.AddQuad(a, b, c, d, Vector3.up, new[]
                {
                    new Vector2(a.x / 12f, a.z / 12f), new Vector2(b.x / 12f, b.z / 12f),
                    new Vector2(c.x / 12f, c.z / 12f), new Vector2(d.x / 12f, d.z / 12f),
                });
            }
            var go = Emit(root, "GroundRibbon", g, mats.Ground, true);
            go.AddComponent<SurfaceTag>().Surface = spec.GroundSurface;
            return g.TriCount;
        }

        private static int BuildWater(GameObject root, TrackMats mats,
            TrackArtSpec spec, Vector3[] center, int samples)
        {
            var min = center[0];
            var max = center[0];
            for (int i = 1; i <= samples; i++)
            {
                min = Vector3.Min(min, center[i]);
                max = Vector3.Max(max, center[i]);
            }
            float cx = (min.x + max.x) * 0.5f, cz = (min.z + max.z) * 0.5f;
            float ex = Mathf.Max(max.x - min.x, 200f) * 2f;
            float ez = Mathf.Max(max.z - min.z, 200f) * 2f;
            var w = new TrackMeshData();
            float y = spec.WaterLevel;
            w.AddQuad(
                new Vector3(cx - ex, y, cz - ez), new Vector3(cx + ex, y, cz - ez),
                new Vector3(cx + ex, y, cz + ez), new Vector3(cx - ex, y, cz + ez),
                Vector3.up);
            Emit(root, "Water", w, mats.Water, false);
            return w.TriCount;
        }

        // ---- Skyline ring (generalized Tokyo #7 algorithm) ----

        private static int BuildSkyline(GameObject root, TrackMats mats,
            TrackArtSpec spec, Vector3[] center, int samples)
        {
            var rng = new System.Random(spec.PropSeed);
            var centroid = Vector3.zero;
            float maxDim = 0f;
            for (int i = 0; i < samples; i++)
            {
                centroid += center[i];
                maxDim = Mathf.Max(maxDim, Mathf.Abs(center[i].x), Mathf.Abs(center[i].z));
            }
            centroid /= samples;
            // Tokyo pins the original 200m ring; larger tracks scale out.
            float ringBase = spec.TrackId == "MAP01" ? 200f : Mathf.Max(220f, maxDim * 0.85f);

            var dark = new TrackMeshData();
            var cool = new TrackMeshData();
            var warm = new TrackMeshData();
            int count = 44;
            for (int i = 0; i < count; i++)
            {
                float ang = (float)i / count * Mathf.PI * 2f + (float)rng.NextDouble() * 0.1f;
                Vector3 dir = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                float dist = ringBase + (float)rng.NextDouble() * 60f;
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
                var glow = (i % 2 == 0) ? cool : warm;
                Quaternion q = Quaternion.Euler(0f, yaw, 0f);
                foreach (float hf in new[] { 0.45f, 0.75f })
                {
                    Vector3 faceC = pos + q * new Vector3(0f, h * hf, dep * 0.5f + 0.3f);
                    Vector3 right = q * Vector3.right;
                    float hw = w * 0.35f;
                    glow.AddQuadDouble(faceC - right * hw - Up(0.6f), faceC + right * hw - Up(0.6f),
                        faceC + right * hw + Up(0.6f), faceC - right * hw + Up(0.6f), q * Vector3.forward);
                }
            }
            // Day skylines get dark glass; night skylines glow.
            var coolMat = spec.SkyGlow ? mats.CrownL : mats.Glass;
            var warmMat = spec.SkyGlow ? mats.Marking : mats.Glass;
            Emit(root, "Skyline", dark, mats.Building, false);
            Emit(root, "SkylineGlowCool", cool, coolMat, false);
            Emit(root, "SkylineGlowWarm", warm, warmMat, false);
            return dark.TriCount + cool.TriCount + warm.TriCount;
        }

        // ---- Trackside scatter ----

        private static int Scatter(GameObject root, TrackMats mats, TrackPath path,
            TrackArtSpec spec, float length, float half)
        {
            var leaf = new TrackMeshData();
            var trunk = new TrackMeshData();
            var rock = new TrackMeshData();
            var boxA = new TrackMeshData();
            var boxB = new TrackMeshData();
            var boxC = new TrackMeshData();
            var house = new TrackMeshData();
            var rng = new System.Random(spec.PropSeed + 77);
            int side = 1;
            int placed = 0;
            for (float d = 20f; d < length - 20f; d += spec.PropSpacing)
            {
                if (NearStart(d, length, 40f)) continue;
                side = -side;
                float lateral = side * (half + 18f + (float)rng.NextDouble() * 40f);
                Vector3 c = path.GetPointAtDistance(d);
                Vector3 t = path.GetTangentAtDistance(d);
                Vector3 s = Vector3.Cross(Vector3.up, t).normalized;
                Vector3 pos = c + s * lateral;
                pos.y = c.y - 3f;
                float yaw = (float)rng.NextDouble() * 360f;
                double roll = rng.NextDouble();
                if ((spec.Props & PropSet.Palms) != 0 && roll < 0.4) AddPalm(leaf, trunk, pos, yaw, rng);
                else if ((spec.Props & PropSet.Pines) != 0 && roll < 0.7) AddPine(leaf, trunk, pos, rng);
                else if ((spec.Props & PropSet.Containers) != 0 && roll < 0.6)
                {
                    var bucket = placed % 3 == 0 ? boxA : (placed % 3 == 1 ? boxB : boxC);
                    AddContainer(bucket, pos, yaw, rng);
                }
                else if ((spec.Props & PropSet.Warehouses) != 0 && roll >= 0.6 && roll < 0.75)
                    AddWarehouse(house, pos, yaw);
                else if ((spec.Props & PropSet.Rocks) != 0) AddRock(rock, pos, yaw, rng);
                else if ((spec.Props & PropSet.Pines) != 0) AddPine(leaf, trunk, pos, rng);
                else if ((spec.Props & PropSet.Palms) != 0) AddPalm(leaf, trunk, pos, yaw, rng);
                placed++;
                if (placed >= 220) break;
            }
            int tris = 0;
            if (leaf.TriCount > 0) { Emit(root, "PropsLeaf", leaf, mats.Leaf, false); tris += leaf.TriCount; }
            if (trunk.TriCount > 0) { Emit(root, "PropsTrunk", trunk, mats.Trunk, false); tris += trunk.TriCount; }
            if (rock.TriCount > 0) { Emit(root, "PropsRock", rock, mats.Rock, false); tris += rock.TriCount; }
            if (boxA.TriCount > 0) { Emit(root, "PropsBoxA", boxA, mats.ContainerA, false); tris += boxA.TriCount; }
            if (boxB.TriCount > 0) { Emit(root, "PropsBoxB", boxB, mats.ContainerB, false); tris += boxB.TriCount; }
            if (boxC.TriCount > 0) { Emit(root, "PropsBoxC", boxC, mats.ContainerC, false); tris += boxC.TriCount; }
            if (house.TriCount > 0) { Emit(root, "PropsHouse", house, mats.Building, false); tris += house.TriCount; }
            return tris;
        }

        private static void AddPalm(TrackMeshData leaf, TrackMeshData trunk,
            Vector3 pos, float yaw, System.Random rng)
        {
            float h = 6f + (float)rng.NextDouble() * 3f;
            float lean = ((float)rng.NextDouble() - 0.5f) * 2f;
            trunk.AddBox(pos + new Vector3(lean * 0.5f, h * 0.5f, 0f),
                new Vector3(0.5f, h, 0.5f), yaw);
            Vector3 top = pos + new Vector3(lean, h, 0f);
            for (int f = 0; f < 4; f++)
                leaf.AddBox(top + Up(0.2f), new Vector3(4.5f, 0.15f, 1.1f), yaw + f * 90f + 20f);
        }

        private static void AddPine(TrackMeshData leaf, TrackMeshData trunk,
            Vector3 pos, System.Random rng)
        {
            float s = 0.8f + (float)rng.NextDouble() * 0.7f;
            trunk.AddBox(pos + Up(1f * s), new Vector3(0.6f * s, 2f * s, 0.6f * s), 0f);
            leaf.AddBox(pos + Up(3.2f * s), new Vector3(3.4f * s, 2.6f * s, 3.4f * s), 0f);
            leaf.AddBox(pos + Up(5f * s), new Vector3(2.2f * s, 2f * s, 2.2f * s), 45f);
        }

        private static void AddRock(TrackMeshData rock, Vector3 pos, float yaw, System.Random rng)
        {
            float s = 1.5f + (float)rng.NextDouble() * 3f;
            rock.AddBox(pos + Up(s * 0.3f), new Vector3(s, s * 0.8f, s * 0.9f), yaw);
        }

        private static void AddContainer(TrackMeshData bucket, Vector3 pos, float yaw, System.Random rng)
        {
            int stack = rng.NextDouble() < 0.25 ? 2 : 1;
            for (int i = 0; i < stack; i++)
                bucket.AddBox(pos + Up(1.3f + i * 2.6f), new Vector3(6f, 2.6f, 2.4f), yaw);
        }

        private static void AddWarehouse(TrackMeshData house, Vector3 pos, float yaw)
        {
            house.AddBox(pos + Up(5f), new Vector3(30f, 10f, 18f), yaw);
            house.AddBox(pos + Up(10.6f), new Vector3(31f, 1.2f, 19f), yaw);
        }

        // ---- Start grandstands (flank the start/finish straight) ----

        private static int BuildGrandstands(GameObject root, TrackMats mats,
            TrackPath path, float half)
        {
            var stand = new TrackMeshData();
            var seat = new TrackMeshData();
            foreach (float d in new[] { 60f, 110f })
            {
                foreach (float side in new[] { -1f, 1f })
                {
                    Vector3 c = path.GetPointAtDistance(d);
                    Vector3 t = path.GetTangentAtDistance(d);
                    Vector3 s = Vector3.Cross(Vector3.up, t).normalized;
                    Vector3 pos = c + s * (side * (half + 26f));
                    pos.y = c.y - 3f;
                    float yaw = Mathf.Atan2(t.x, t.z) * Mathf.Rad2Deg;
                    for (int step = 0; step < 3; step++)
                        stand.AddBox(pos + s * (side * step * 3f) + Up(1.5f + step * 1.5f),
                            new Vector3(40f, 1.5f, 3.2f), yaw);
                    seat.AddBox(pos + Up(7.2f), new Vector3(40f, 0.5f, 9f), yaw);
                    stand.AddBox(pos + Up(10f), new Vector3(42f, 0.6f, 12f), yaw);
                }
            }
            Emit(root, "Grandstand", stand, mats.StandBase, false);
            Emit(root, "GrandstandSeats", seat, mats.StandSeat, false);
            return stand.TriCount + seat.TriCount;
        }

        private static bool NearStart(float d, float length, float margin) =>
            d < margin || d > length - margin;

        private static GameObject Emit(GameObject root, string name, TrackMeshData data,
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
            return go;
        }
    }
}
