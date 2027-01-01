using System.Collections.Generic;
using PhoenixDynasty.Core;
using PhoenixDynasty.Rendering;
using UnityEngine;

namespace PhoenixDynasty.World
{
    /// <summary>
    /// Builds the entire valley: spline circuit, noise-shaped terrain and
    /// riverbanks, the lake, guardrails, trees, rocks, start gate and sunbeams.
    /// Nothing here is imported - it is all generated from MathNoise and MeshKit.
    /// </summary>
    public class WorldBuilder : MonoBehaviour
    {
        public RaceSpline Spline { get; private set; }
        public Transform Root { get; private set; }

        Material _terrainMat, _roadMat, _railMat, _rockMat, _trunkMat, _gateMat;
        Material _treeMatA, _treeMatB, _contactMat;
        Mesh _trunkMesh, _canopyMeshA, _canopyMeshB, _rockMesh;
        readonly List<GameObject> _contactBlobs = new List<GameObject>();

        public void Build()
        {
            Root = new GameObject("World").transform;
            Root.SetParent(transform, false);

            BuildSpline();
            BuildMaterials();
            BuildTerrain();
            BuildRoad();
            BuildGuardrails();
            BuildTrees();
            BuildRocks();
            BuildStartGate();
            BuildLightShafts();
            FinishBatch();
        }

        void BuildSpline()
        {
            // A closed circuit around a lake: radius breathes in and out so the
            // track has real straights, hairpins and elevation changes.
            const int count = 14;
            var pts = new Vector3[count];
            int seed = GameSettings.WorldSeed;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float angle = t * Mathf.PI * 2f;

                float radius = 205f
                    + Mathf.Sin(angle * 2f) * 34f
                    + (MathNoise.Fbm(t * 3.1f, 0.5f, 3, seed) - 0.5f) * 90f;

                float height = 3.5f
                    + Mathf.Sin(angle * 3f + 0.7f) * 2.6f
                    + (MathNoise.Fbm(t * 4.3f, 7.7f, 3, seed + 9) - 0.5f) * 7f;

                pts[i] = new Vector3(Mathf.Cos(angle) * radius, height, Mathf.Sin(angle) * radius);
            }

            Spline = new RaceSpline(pts);
        }

        void BuildMaterials()
        {
            int seed = GameSettings.WorldSeed;

            var groundAlbedo = TextureKit.Noise(256, seed + 3, 6, 5, 1.35f);
            var groundNormal = TextureKit.NormalMap(256, seed + 4, 7f, 10, 4);
            var groundRough = TextureKit.Roughness(128, seed + 5, 0.82f, 0.22f);

            _terrainMat = MaterialKit.SurfaceWithMaps(
                new Color(0.40f, 0.44f, 0.24f), 0.08f,
                groundAlbedo, groundNormal, groundRough, 1f, 0.55f);
            _terrainMat.SetFloat("_UVScale", 0.22f);

            var asphalt = TextureKit.Asphalt(seed + 6);
            var roadNormal = TextureKit.NormalMap(256, seed + 7, 3.5f, 18, 3);
            var roadRough = TextureKit.Roughness(128, seed + 8, 0.55f, 0.30f);

            _roadMat = MaterialKit.SurfaceWithMaps(
                Color.white, 0.30f, asphalt, roadNormal, roadRough, 1f, 0.35f);

            _railMat = MaterialKit.Surface(new Color(0.62f, 0.63f, 0.66f), 0.65f, 0.75f);
            _rockMat = MaterialKit.SurfaceWithMaps(
                new Color(0.42f, 0.39f, 0.35f), 0.12f,
                TextureKit.Noise(128, seed + 12, 5, 4, 1.6f),
                TextureKit.NormalMap(128, seed + 13, 9f, 6, 4),
                null, 1f, 0.9f);

            _trunkMat = MaterialKit.Surface(new Color(0.30f, 0.21f, 0.14f), 0.05f);
            _gateMat = MaterialKit.Surface(new Color(0.15f, 0.16f, 0.18f), 0.55f, 0.4f);

            _treeMatA = MaterialKit.Foliage(new Color(0.22f, 0.40f, 0.16f), 1.15f);
            _treeMatB = MaterialKit.Foliage(new Color(0.33f, 0.44f, 0.18f), 0.95f);

            _contactMat = new Material(MaterialKit.GetShader("ContactShadow"));
            _contactMat.SetTexture("_MainTex", MaterialKit.RadialSoft);
            _contactMat.SetFloat("_Strength", 0.55f);
        }

        // ---------------------------------------------------------------- terrain

        public float HeightAt(float wx, float wz)
        {
            float d, roadY, side;
            Spline.NearestInfo(new Vector3(wx, 0f, wz), out d, out roadY, out side);

            int seed = GameSettings.WorldSeed;
            float broad = MathNoise.Fbm(wx * 0.012f, wz * 0.012f, 4, seed) - 0.5f;
            float detail = MathNoise.Fbm(wx * 0.05f, wz * 0.05f, 3, seed + 17) - 0.5f;

            // The terrain grid is coarser than the road, so the flattened corridor has
            // to be wider than the tarmac itself or interpolation lifts the ground above
            // the road and the car spawns inside the mesh.
            if (d < 13f) return roadY - 0.12f;             // under the tarmac + shoulders

            float verge = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(13f, 30f, d));
            float h = roadY - 0.12f - verge * 2.0f + detail * 1.4f * verge;

            if (side < 0f)
            {
                // feature 1: noise breaks up the flat riverbank
                float toWater = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(17f, 58f, d));
                h = Mathf.Lerp(h, GameSettings.WaterLevel - 1.8f + broad * 1.6f, toWater);

                float farBank = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(135f, 215f, d));
                h = Mathf.Lerp(h, GameSettings.WaterLevel + 8f + broad * 14f, farBank);
            }
            else
            {
                float rise = Mathf.Max(0f, d - 24f);
                float ridge = MathNoise.Ridged(wx * 0.0045f, wz * 0.0045f, 4, seed + 31);
                float mountainK = Mathf.Clamp01((rise - 90f) / 150f);
                h += rise * 0.14f + ridge * mountainK * 95f + broad * 12f * Mathf.Clamp01(rise / 60f);
            }

            return h;
        }

        void BuildTerrain()
        {
            var mesh = MeshKit.Ground(196, new Vector2(620f, 620f), HeightAt, 12f, 2.4f);
            Core.RuntimeDiagnostics.Log("terrain " + mesh.vertexCount + " verts, y " +
                mesh.bounds.min.y.ToString("0.0") + ".." + mesh.bounds.max.y.ToString("0.0"));
            var go = MeshKit.MeshObject("Terrain", mesh, _terrainMat, Root);
            var mr = go.GetComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        // ------------------------------------------------------------------ road

        void BuildRoad()
        {
            Vector3[] pts = Spline.Samples;

            var roadMesh = MeshKit.Ribbon(pts, GameSettings.RoadWidth * 0.5f, 0.02f, true, 26f);
            var road = MeshKit.MeshObject("Road", roadMesh, _roadMat, Root);
            road.GetComponent<MeshRenderer>().receiveShadows = true;

            // The tarmac needs its own collider: the player should drive on the road
            // surface, not on the terrain that sits 12 cm under it.
            road.AddComponent<MeshCollider>().sharedMesh = roadMesh;
            Core.RuntimeDiagnostics.Log("road " + roadMesh.vertexCount + " verts, collider on");

            // shoulders: darker gravel ribbons either side of the tarmac
            var shoulderMat = MaterialKit.Surface(new Color(0.34f, 0.31f, 0.26f), 0.12f);
            float half = GameSettings.RoadWidth * 0.5f;
            for (int s = -1; s <= 1; s += 2)
            {
                var m = MeshKit.Strip(pts, s * half, 0.01f, s * (half + 2.2f), -0.16f, true, 18f);
                MeshKit.MeshObject("Shoulder", m, shoulderMat, Root);
            }
        }

        void BuildGuardrails()
        {
            Vector3[] pts = Spline.Samples;
            float half = GameSettings.RoadWidth * 0.5f + 1.5f;

            for (int s = -1; s <= 1; s += 2)
            {
                // vertical ribbon = the rail beam itself
                var beam = MeshKit.Strip(pts, s * half, 0.85f, s * half, 0.45f, true, 12f);
                MeshKit.MeshObject("Guardrail", beam, _railMat, Root);
            }

            // posts every 14 m
            float spacing = 14f;
            int count = Mathf.FloorToInt(Spline.Length / spacing);
            var postPieces = new List<ShapeKit.Piece>();
            var postMesh = ShapeKit.Cone(6, 0.16f, 0.13f, 1.0f);

            for (int i = 0; i < count; i++)
            {
                float dist = i * spacing;
                Vector3 p = Spline.PointAtDistance(dist);
                Vector3 tan = Spline.TangentAtDistance(dist);
                Vector3 sideDir = Vector3.Cross(Vector3.up, tan).normalized;

                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 pos = p + sideDir * (s * half);
                    postPieces.Add(new ShapeKit.Piece(postMesh,
                        Matrix4x4.TRS(new Vector3(pos.x, pos.y - 0.1f, pos.z), Quaternion.identity, Vector3.one)));
                }
            }

            var combined = ShapeKit.Combine(postPieces, "GuardrailPosts");
            MeshKit.MeshObject("GuardrailPosts", combined, _railMat, Root);
        }

        // ----------------------------------------------------------------- water

        public WaterSurface BuildWater(Camera mainCamera)
        {
            var reflGo = new GameObject("ReflectionRig");
            reflGo.transform.SetParent(transform, false);
            var reflection = reflGo.AddComponent<PlanarReflection>();
            reflection.Init(mainCamera, GameSettings.WaterLevel);

            var waterGo = new GameObject("Lake");
            waterGo.transform.SetParent(Root, false);
            waterGo.transform.position = new Vector3(0f, GameSettings.WaterLevel, 0f);
            waterGo.layer = PlanarReflection.WaterLayer;

            var surface = waterGo.AddComponent<WaterSurface>();
            surface.Build(reflection, 900f);
            return surface;
        }

        // ----------------------------------------------------------------- trees

        void BuildTrees()
        {
            _trunkMesh = ShapeKit.Cone(7, 0.30f, 0.16f, 3.6f);
            _canopyMeshA = BuildCanopyMesh(1.0f, 0.55f);
            _canopyMeshB = BuildCanopyMesh(1.3f, -0.65f);

            int seed = GameSettings.WorldSeed;
            var rng = new System.Random(seed + 71);
            int planted = 0;
            int attempts = 0;

            while (planted < 210 && attempts < 1400)
            {
                attempts++;
                float wx = ((float)rng.NextDouble() - 0.5f) * 560f;
                float wz = ((float)rng.NextDouble() - 0.5f) * 560f;

                float d = Spline.DistanceToRoad(new Vector3(wx, 0f, wz));
                if (d < 24f) continue;

                float h = HeightAt(wx, wz);
                if (h < GameSettings.WaterLevel + 1.1f) continue;
                if (h > GameSettings.WaterLevel + 95f) continue;

                bool variant = (planted & 1) == 0;
                float scale = 0.85f + (float)rng.NextDouble() * 0.7f;
                float yaw = (float)rng.NextDouble() * 360f;
                Vector3 basePos = new Vector3(wx, h - 0.15f, wz);
                Quaternion rot = Quaternion.Euler(0f, yaw, 0f);

                var trunkGo = MeshKit.MeshObject("TreeTrunk", _trunkMesh, _trunkMat, Root);
                trunkGo.transform.position = basePos;
                trunkGo.transform.rotation = rot;
                trunkGo.transform.localScale = Vector3.one * scale;

                var canopyGo = MeshKit.MeshObject("TreeCanopy",
                    variant ? _canopyMeshA : _canopyMeshB,
                    variant ? _treeMatA : _treeMatB, Root);
                canopyGo.transform.position = basePos;
                canopyGo.transform.rotation = rot;
                canopyGo.transform.localScale = Vector3.one * scale;

                AddContactBlob(new Vector3(wx, h + 0.06f, wz), 3.2f * scale);
                planted++;
            }

            // a few trees hugging the water line
            for (int i = 0; i < 40; i++)
            {
                float dist = (float)rng.NextDouble() * Spline.Length;
                Vector3 p = Spline.PointAtDistance(dist);
                Vector3 tan = Spline.TangentAtDistance(dist);
                Vector3 sideDir = Vector3.Cross(Vector3.up, tan).normalized;

                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 pos = p + sideDir * (s * (GameSettings.RoadWidth * 0.5f + 9f + (float)rng.NextDouble() * 8f));
                    float h = HeightAt(pos.x, pos.z);
                    if (h < GameSettings.WaterLevel + 0.4f) continue;

                    bool variantB = (i & 1) == 0;
                    float bankScale = 0.7f + (float)rng.NextDouble() * 0.5f;
                    Vector3 bankPos = new Vector3(pos.x, h - 0.15f, pos.z);
                    Quaternion bankRot = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);

                    var bankTrunk = MeshKit.MeshObject("BankTreeTrunk", _trunkMesh, _trunkMat, Root);
                    bankTrunk.transform.position = bankPos;
                    bankTrunk.transform.rotation = bankRot;
                    bankTrunk.transform.localScale = Vector3.one * bankScale;

                    var bankCanopy = MeshKit.MeshObject("BankTreeCanopy",
                        variantB ? _canopyMeshA : _canopyMeshB,
                        variantB ? _treeMatA : _treeMatB, Root);
                    bankCanopy.transform.position = bankPos;
                    bankCanopy.transform.rotation = bankRot;
                    bankCanopy.transform.localScale = Vector3.one * bankScale;
                }
            }
        }

        Mesh BuildCanopyMesh(float scale, float lean)
        {
            var pieces = new List<ShapeKit.Piece>();

            pieces.Add(new ShapeKit.Piece(ShapeKit.Sphere(8, 6, 1.65f * scale),
                Matrix4x4.TRS(new Vector3(0f, 4.0f * scale, 0f), Quaternion.identity, Vector3.one)));

            pieces.Add(new ShapeKit.Piece(ShapeKit.Sphere(7, 5, 1.15f * scale),
                Matrix4x4.TRS(new Vector3(lean * scale, 5.2f * scale, 0.2f * scale), Quaternion.identity, Vector3.one)));

            return ShapeKit.Combine(pieces, "CanopyMesh");
        }

        void BuildRocks()
        {
            var pieces = new List<ShapeKit.Piece>();
            var sphere = ShapeKit.Sphere(7, 5, 1f);
            pieces.Add(new ShapeKit.Piece(sphere, Matrix4x4.TRS(Vector3.zero, Quaternion.identity,
                new Vector3(1f, 0.62f, 1.25f))));
            _rockMesh = ShapeKit.Combine(pieces, "RockMesh");

            var rng = new System.Random(GameSettings.WorldSeed + 401);
            for (int i = 0; i < 90; i++)
            {
                float dist = (float)rng.NextDouble() * Spline.Length;
                Vector3 p = Spline.PointAtDistance(dist);
                Vector3 tan = Spline.TangentAtDistance(dist);
                Vector3 sideDir = Vector3.Cross(Vector3.up, tan).normalized;
                int side = (i % 2 == 0) ? -1 : 1;

                Vector3 pos = p + sideDir * (side * (GameSettings.RoadWidth * 0.5f + 3f + (float)rng.NextDouble() * 14f));
                float h = HeightAt(pos.x, pos.z);

                var rock = MeshKit.MeshObject("Rock", _rockMesh, _rockMat, Root);
                float s = 0.7f + (float)rng.NextDouble() * 2.4f;
                rock.transform.position = new Vector3(pos.x, h + s * 0.18f, pos.z);
                rock.transform.rotation = Quaternion.Euler(
                    (float)rng.NextDouble() * 25f,
                    (float)rng.NextDouble() * 360f,
                    (float)rng.NextDouble() * 25f);
                rock.transform.localScale = Vector3.one * s;

                AddContactBlob(new Vector3(pos.x, h + 0.07f, pos.z), s * 2.4f);
            }
        }

        void AddContactBlob(Vector3 worldPos, float size)
        {
            var blob = MeshKit.MeshObject("ContactAO", MeshKit.Quad(size, size, 1f), _contactMat, Root);
            var mr = blob.GetComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            blob.transform.position = worldPos;
            blob.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            _contactBlobs.Add(blob);
        }

        void BuildStartGate()
        {
            Vector3 p = Spline.StartPoint;
            Vector3 tan = Spline.StartTangent;
            Vector3 side = Vector3.Cross(Vector3.up, tan).normalized;
            Quaternion rot = Quaternion.LookRotation(tan, Vector3.up);

            var gateRoot = new GameObject("StartGate");
            gateRoot.transform.SetParent(Root, false);
            gateRoot.transform.position = p;
            gateRoot.transform.rotation = rot;

            float half = GameSettings.RoadWidth * 0.5f + 2.2f;
            for (int s = -1; s <= 1; s += 2)
            {
                MeshKit.Block("Pillar", gateRoot.transform,
                    new Vector3(s * half, 2.4f, 0f), new Vector3(0.9f, 4.8f, 0.9f),
                    Quaternion.identity, _gateMat, true);
            }

            MeshKit.Block("Beam", gateRoot.transform,
                new Vector3(0f, 5.1f, 0f), new Vector3(half * 2f + 1f, 1.1f, 0.75f),
                Quaternion.identity, _gateMat, true);

            // lit banner strip facing the drivers
            var banner = MeshKit.MeshObject("GateGlow", ShapeKit.QuadXY(half * 1.6f, 0.55f),
                MaterialKit.Glow(new Color(1f, 0.45f, 0.12f), 1.4f), gateRoot.transform);
            banner.transform.localPosition = new Vector3(0f, 4.55f, -0.42f);
            banner.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

            var lineMat = MaterialKit.Glow(new Color(1f, 0.9f, 0.75f), 0.85f);
            var line = MeshKit.MeshObject("StartLine", MeshKit.Quad(GameSettings.RoadWidth, 1.6f, 1f), lineMat, Root);
            line.transform.position = new Vector3(p.x, p.y + 0.04f, p.z);
            line.transform.rotation = rot;
        }

        void BuildLightShafts()
        {
            // feature 10: geometric volumetric sunbeams raking through the valley
            var shaftMesh = ShapeKit.QuadXY(1f, 1f);
            var mat = MaterialKit.Glow(new Color(1f, 0.78f, 0.50f), 0.55f);
            var rng = new System.Random(GameSettings.WorldSeed + 613);

            var group = new GameObject("SunShafts");
            group.transform.SetParent(Root, false);

            for (int i = 0; i < 22; i++)
            {
                float angle = (i / 22f) * Mathf.PI * 2f + (float)rng.NextDouble() * 0.3f;
                float radius = 60f + (float)rng.NextDouble() * 190f;
                Vector3 pos = new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                float ground = HeightAt(pos.x, pos.z);

                var shaft = MeshKit.MeshObject("Shaft", shaftMesh, mat, group.transform);
                shaft.transform.position = new Vector3(pos.x, Mathf.Max(ground, GameSettings.WaterLevel) + 12f, pos.z);
                shaft.transform.localScale = new Vector3(9f + (float)rng.NextDouble() * 8f, 26f + (float)rng.NextDouble() * 16f, 1f);
                shaft.transform.rotation = Quaternion.Euler(0f, angle * Mathf.Rad2Deg + 90f, 12f);
            }
        }

        void FinishBatch()
        {
            try
            {
                StaticBatchingUtility.Combine(Root.gameObject);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[World] static batching skipped: " + e.Message);
            }
        }
    }
}
