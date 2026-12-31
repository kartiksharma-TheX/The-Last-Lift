using System.Collections.Generic;
using UnityEngine;

namespace PhoenixDynasty.Core
{
    /// <summary>Low-poly primitives + mesh combining, for trees, rocks and props.</summary>
    public static class ShapeKit
    {
        public struct Piece
        {
            public Mesh mesh;
            public Matrix4x4 matrix;
            public Piece(Mesh m, Matrix4x4 mat) { mesh = m; matrix = mat; }
        }

        public static Mesh Combine(List<Piece> pieces, string name)
        {
            var instances = new CombineInstance[pieces.Count];
            for (int i = 0; i < pieces.Count; i++)
            {
                instances[i] = new CombineInstance
                {
                    mesh = pieces[i].mesh,
                    transform = pieces[i].matrix
                };
            }

            var mesh = new Mesh();
            mesh.name = name;
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.CombineMeshes(instances, true, true);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh Sphere(int segments, int rings, float radius)
        {
            segments = Mathf.Max(4, segments);
            rings = Mathf.Max(3, rings);

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (int r = 0; r <= rings; r++)
            {
                float v = r / (float)rings;
                float phi = v * Mathf.PI;
                for (int s = 0; s <= segments; s++)
                {
                    float u = s / (float)segments;
                    float theta = u * Mathf.PI * 2f;
                    verts.Add(new Vector3(
                        Mathf.Sin(phi) * Mathf.Cos(theta) * radius,
                        Mathf.Cos(phi) * radius,
                        Mathf.Sin(phi) * Mathf.Sin(theta) * radius));
                    uvs.Add(new Vector2(u, v));
                }
            }

            int stride = segments + 1;
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < segments; s++)
                {
                    int a = r * stride + s;
                    int b = a + 1;
                    int c = a + stride;
                    int d = c + 1;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                }
            }

            var mesh = new Mesh();
            mesh.name = "Sphere";
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh Cone(int segments, float bottomRadius, float topRadius, float height)
        {
            segments = Mathf.Max(3, segments);

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (int s = 0; s <= segments; s++)
            {
                float u = s / (float)segments;
                float theta = u * Mathf.PI * 2f;
                float cx = Mathf.Cos(theta), cz = Mathf.Sin(theta);

                verts.Add(new Vector3(cx * bottomRadius, 0f, cz * bottomRadius));
                verts.Add(new Vector3(cx * topRadius, height, cz * topRadius));
                uvs.Add(new Vector2(u, 0f));
                uvs.Add(new Vector2(u, 1f));
            }

            for (int s = 0; s < segments; s++)
            {
                int a = s * 2, b = a + 1, c = a + 2, d = a + 3;
                tris.Add(a); tris.Add(c); tris.Add(b);
                tris.Add(b); tris.Add(c); tris.Add(d);
            }

            var mesh = new Mesh();
            mesh.name = "Cone";
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh QuadXY(float width, float height)
        {
            float hw = width * 0.5f, hh = height * 0.5f;
            var mesh = new Mesh();
            mesh.name = "QuadXY";
            mesh.vertices = new[]
            {
                new Vector3(-hw, -hh, 0f), new Vector3(-hw, hh, 0f),
                new Vector3( hw, -hh, 0f), new Vector3( hw, hh, 0f)
            };
            mesh.uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 0f), new Vector2(1f, 1f) };
            mesh.triangles = new[] { 0, 1, 2, 2, 1, 3 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
