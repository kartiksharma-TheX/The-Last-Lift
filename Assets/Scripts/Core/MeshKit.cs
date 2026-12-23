using System.Collections.Generic;
using UnityEngine;

namespace LastLift.Core
{
    /// <summary>
    /// Procedural geometry builders. Every mesh is generated in code with sane UVs,
    /// recalculated normals and a bounding volume, so the game ships zero imported models.
    /// </summary>
    public static class MeshKit
    {
        static readonly List<Vector3> V = new List<Vector3>(256);
        static readonly List<Vector3> N = new List<Vector3>(256);
        static readonly List<Vector2> U = new List<Vector2>(256);
        static readonly List<int> T = new List<int>(512);

        static void Clear() { V.Clear(); N.Clear(); U.Clear(); T.Clear(); }

        static void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 uvScale)
        {
            int i = V.Count;
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            V.Add(a); V.Add(b); V.Add(c); V.Add(d);
            N.Add(n); N.Add(n); N.Add(n); N.Add(n);
            U.Add(new Vector2(0f, 0f));
            U.Add(new Vector2(uvScale.x, 0f));
            U.Add(new Vector2(uvScale.x, uvScale.y));
            U.Add(new Vector2(0f, uvScale.y));
            T.Add(i); T.Add(i + 2); T.Add(i + 1);
            T.Add(i); T.Add(i + 3); T.Add(i + 2);
        }

        static Mesh Finish(string name)
        {
            var m = new Mesh { name = name };
            if (V.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(V);
            m.SetNormals(N);
            m.SetUVs(0, U);
            m.SetTriangles(T, 0);
            m.RecalculateTangents();
            m.RecalculateBounds();
            Clear();
            return m;
        }

        /// <summary>Axis-aligned box centred on the origin, outward facing.</summary>
        public static Mesh Box(Vector3 size, Vector2 uvScale = default, string name = "Box")
        {
            if (uvScale == Vector2.zero) uvScale = Vector2.one;
            Clear();
            float x = size.x * 0.5f, y = size.y * 0.5f, z = size.z * 0.5f;
            // front (+z)
            Quad(new Vector3(-x, -y, z), new Vector3(x, -y, z), new Vector3(x, y, z), new Vector3(-x, y, z), uvScale);
            // back (-z)
            Quad(new Vector3(x, -y, -z), new Vector3(-x, -y, -z), new Vector3(-x, y, -z), new Vector3(x, y, -z), uvScale);
            // left (-x)
            Quad(new Vector3(-x, -y, -z), new Vector3(-x, -y, z), new Vector3(-x, y, z), new Vector3(-x, y, -z), uvScale);
            // right (+x)
            Quad(new Vector3(x, -y, z), new Vector3(x, -y, -z), new Vector3(x, y, -z), new Vector3(x, y, z), uvScale);
            // top (+y)
            Quad(new Vector3(-x, y, z), new Vector3(x, y, z), new Vector3(x, y, -z), new Vector3(-x, y, -z), uvScale);
            // bottom (-y)
            Quad(new Vector3(-x, -y, -z), new Vector3(x, -y, -z), new Vector3(x, -y, z), new Vector3(-x, -y, z), uvScale);
            return Finish(name);
        }

        /// <summary>Box whose faces point inward — one mesh for a whole room shell.</summary>
        public static Mesh RoomShell(Vector3 size, Vector2 uvScale = default, string name = "RoomShell")
        {
            if (uvScale == Vector2.zero) uvScale = new Vector2(3f, 3f);
            Clear();
            float x = size.x * 0.5f, y = size.y * 0.5f, z = size.z * 0.5f;
            // floor
            Quad(new Vector3(-x, -y, -z), new Vector3(-x, -y, z), new Vector3(x, -y, z), new Vector3(x, -y, -z), uvScale);
            // ceiling
            Quad(new Vector3(-x, y, z), new Vector3(-x, y, -z), new Vector3(x, y, -z), new Vector3(x, y, z), uvScale);
            // +z wall (inward = -z)
            Quad(new Vector3(x, -y, z), new Vector3(-x, -y, z), new Vector3(-x, y, z), new Vector3(x, y, z), uvScale);
            // -z wall
            Quad(new Vector3(-x, -y, -z), new Vector3(x, -y, -z), new Vector3(x, y, -z), new Vector3(-x, y, -z), uvScale);
            // +x wall
            Quad(new Vector3(x, -y, -z), new Vector3(x, -y, z), new Vector3(x, y, z), new Vector3(x, y, -z), uvScale);
            // -x wall
            Quad(new Vector3(-x, -y, z), new Vector3(-x, -y, -z), new Vector3(-x, y, -z), new Vector3(-x, y, z), uvScale);
            return Finish(name);
        }

        /// <summary>Single horizontal plane facing up.</summary>
        public static Mesh Plane(float width, float depth, Vector2 uvScale = default, string name = "Plane")
        {
            if (uvScale == Vector2.zero) uvScale = Vector2.one;
            Clear();
            float x = width * 0.5f, z = depth * 0.5f;
            Quad(new Vector3(-x, 0f, -z), new Vector3(-x, 0f, z), new Vector3(x, 0f, z), new Vector3(x, 0f, -z), uvScale);
            return Finish(name);
        }

        /// <summary>UV sphere, double-wound so a face always renders regardless
        /// of winding convention (statues, heads, bells).</summary>
        public static Mesh Sphere(float radius, int segments = 20, string name = "Sphere")
        {
            Clear();
            int ring = segments + 1;
            for (int y = 0; y <= segments; y++)
            {
                float v = y / (float)segments;
                float phi = v * Mathf.PI;
                for (int x = 0; x <= segments; x++)
                {
                    float u = x / (float)segments;
                    float theta = u * 2f * Mathf.PI;
                    var n = new Vector3(Mathf.Sin(phi) * Mathf.Cos(theta),
                                        Mathf.Cos(phi),
                                        Mathf.Sin(phi) * Mathf.Sin(theta));
                    V.Add(n * radius);
                    N.Add(n);
                    U.Add(new Vector2(u, 1f - v));
                }
            }
            for (int y = 0; y < segments; y++)
            {
                for (int x = 0; x < segments; x++)
                {
                    int i = y * ring + x;
                    T.Add(i); T.Add(i + 1); T.Add(i + ring + 1);
                    T.Add(i); T.Add(i + ring + 1); T.Add(i + ring);
                    // opposite winding (double-sided)
                    T.Add(i); T.Add(i + ring + 1); T.Add(i + 1);
                    T.Add(i); T.Add(i + ring); T.Add(i + ring + 1);
                }
            }
            return Finish(name);
        }

        /// <summary>Single vertical quad facing +z.</summary>
        public static Mesh Panel(float width, float height, Vector2 uvScale = default, string name = "Panel")
        {
            if (uvScale == Vector2.zero) uvScale = Vector2.one;
            Clear();
            float x = width * 0.5f, y = height * 0.5f;
            Quad(new Vector3(-x, -y, 0f), new Vector3(x, -y, 0f), new Vector3(x, y, 0f), new Vector3(-x, y, 0f), uvScale);
            return Finish(name);
        }

        /// <summary>Vertical cylinder centred on the origin, capped both ends.</summary>
        public static Mesh Cylinder(float radius, float height, int segments = 16, string name = "Cylinder")
        {
            Clear();
            float h = height * 0.5f;
            for (int i = 0; i < segments; i++)
            {
                float a0 = (i / (float)segments) * Mathf.PI * 2f;
                float a1 = ((i + 1) / (float)segments) * Mathf.PI * 2f;
                Vector3 p0 = new Vector3(Mathf.Cos(a0) * radius, -h, Mathf.Sin(a0) * radius);
                Vector3 p1 = new Vector3(Mathf.Cos(a1) * radius, -h, Mathf.Sin(a1) * radius);
                Vector3 p2 = new Vector3(p1.x, h, p1.z);
                Vector3 p3 = new Vector3(p0.x, h, p0.z);
                int baseIdx = V.Count;
                V.Add(p0); V.Add(p1); V.Add(p2); V.Add(p3);
                Vector3 n0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0));
                Vector3 n1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                N.Add(n0); N.Add(n1); N.Add(n1); N.Add(n0);
                float u0 = i / (float)segments, u1 = (i + 1) / (float)segments;
                U.Add(new Vector2(u0, 0f)); U.Add(new Vector2(u1, 0f));
                U.Add(new Vector2(u1, 1f)); U.Add(new Vector2(u0, 1f));
                T.Add(baseIdx); T.Add(baseIdx + 2); T.Add(baseIdx + 1);
                T.Add(baseIdx); T.Add(baseIdx + 3); T.Add(baseIdx + 2);
            }
            // caps
            for (int cap = 0; cap < 2; cap++)
            {
                float yv = cap == 0 ? -h : h;
                Vector3 ny = cap == 0 ? Vector3.down : Vector3.up;
                int centre = V.Count;
                V.Add(new Vector3(0f, yv, 0f)); N.Add(ny); U.Add(new Vector2(0.5f, 0.5f));
                for (int i = 0; i <= segments; i++)
                {
                    float a = (i / (float)segments) * Mathf.PI * 2f;
                    V.Add(new Vector3(Mathf.Cos(a) * radius, yv, Mathf.Sin(a) * radius));
                    N.Add(ny);
                    U.Add(new Vector2(Mathf.Cos(a) * 0.5f + 0.5f, Mathf.Sin(a) * 0.5f + 0.5f));
                }
                for (int i = 0; i < segments; i++)
                {
                    if (cap == 0) { T.Add(centre); T.Add(centre + 1 + i); T.Add(centre + 2 + i); }
                    else { T.Add(centre); T.Add(centre + 2 + i); T.Add(centre + 1 + i); }
                }
            }
            return Finish(name);
        }

        /// <summary>Creates a renderer GameObject from a generated mesh.</summary>
        public static GameObject Spawn(string name, Mesh mesh, Material mat, Transform parent,
                                       Vector3 localPos, Vector3 localEuler = default, bool castShadows = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localEulerAngles = localEuler;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = castShadows
                ? UnityEngine.Rendering.ShadowCastingMode.On
                : UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = true;
            mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.BlendProbes;
            return go;
        }

        /// <summary>Adds a box collider sized to the mesh bounds.</summary>
        public static BoxCollider AddBoxCollider(GameObject go, Vector3 size)
        {
            var bc = go.AddComponent<BoxCollider>();
            bc.size = size;
            return bc;
        }
    }
}
