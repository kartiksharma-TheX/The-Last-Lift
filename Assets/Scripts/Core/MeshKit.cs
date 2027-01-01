using System;
using System.Collections.Generic;
using UnityEngine;

namespace PhoenixDynasty.Core
{
    /// <summary>
    /// Mesh construction helpers. Road, banks, terrain, rails and water are all
    /// built from these, so the geometry is ours and the repo stays tiny.
    /// All surfaces render double-sided (Cull Off in our shaders) so winding
    /// order can never produce an invisible track.
    /// </summary>
    public static class MeshKit
    {
        public static GameObject MeshObject(string name, Mesh mesh, Material mat, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            mr.receiveShadows = true;
            return go;
        }

        public static GameObject Block(string name, Transform parent, Vector3 localPos, Vector3 size,
                                      Quaternion rot, Material mat, bool withCollider = false)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = rot;
            go.transform.localScale = size;
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null && mat != null) mr.sharedMaterial = mat;
            var col = go.GetComponent<Collider>();
            if (col != null) { if (withCollider) { col.enabled = true; } else { UnityEngine.Object.Destroy(col); } }
            return go;
        }

        /// <summary>
        /// A strip between two lateral offsets along a centreline.
        /// Used for the road surface, riverbanks, guardrail beams and the river bed.
        /// </summary>
        public static Mesh Strip(Vector3[] pts, float off0, float y0, float off1, float y1,
                                 bool closed, float vTiles)
        {
            int n = pts.Length;
            int segments = closed ? n : n - 1;
            var verts = new List<Vector3>(n * 2);
            var uvs = new List<Vector2>(n * 2);
            var tris = new List<int>(segments * 6);

            float travelled = 0f;
            for (int i = 0; i < n; i++)
            {
                Vector3 prev = pts[(i - 1 + n) % n];
                Vector3 next = pts[(i + 1) % n];
                if (!closed)
                {
                    if (i == 0) prev = pts[0];
                    if (i == n - 1) next = pts[n - 1];
                }

                Vector3 tangent = (next - prev);
                if (tangent.sqrMagnitude < 1e-6f) tangent = Vector3.forward;
                tangent.y = 0f;
                tangent.Normalize();

                Vector3 side = Vector3.Cross(Vector3.up, tangent).normalized;

                Vector3 p = pts[i];
                verts.Add(p + side * off0 + Vector3.up * y0);
                verts.Add(p + side * off1 + Vector3.up * y1);

                if (i > 0) travelled += Vector3.Distance(pts[i - 1], pts[i]);
                uvs.Add(new Vector2(0f, travelled / vTiles));
                uvs.Add(new Vector2(1f, travelled / vTiles));
            }

            for (int i = 0; i < segments; i++)
            {
                int a = i * 2, b = a + 1;
                int c = ((i + 1) % n) * 2, d = c + 1;
                tris.Add(a); tris.Add(c); tris.Add(b);
                tris.Add(c); tris.Add(d); tris.Add(b);
            }

            var mesh = new Mesh();
            mesh.name = "Strip";
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh Ribbon(Vector3[] pts, float halfWidth, float yLift, bool closed, float vTiles)
        {
            return Strip(pts, -halfWidth, yLift, halfWidth, yLift, closed, vTiles);
        }

        /// <summary>
        /// Height-field grid with baked vertex AO in the colour channel.
        /// AO comes from local concavity, so crevices between rocks and dips in
        /// the banks darken on their own without a screen-space pass.
        /// </summary>
        public static Mesh Ground(int res, Vector2 size, Func<float, float, float> heightAt,
                                  float uvTile, float aoStrength)
        {
            int side = res + 1;
            var verts = new Vector3[side * side];
            var uvs = new Vector2[side * side];
            var cols = new Color[side * side];
            var heights = new float[side * side];

            for (int z = 0; z < side; z++)
            {
                for (int x = 0; x < side; x++)
                {
                    float u = x / (float)res;
                    float v = z / (float)res;
                    float wx = (u - 0.5f) * size.x;
                    float wz = (v - 0.5f) * size.y;
                    // height functions work in world space, so pass world XZ
                    float h = heightAt(wx, wz);

                    int i = z * side + x;
                    verts[i] = new Vector3(wx, h, wz);
                    uvs[i] = new Vector2(wx / uvTile, wz / uvTile);
                    heights[i] = h;
                }
            }

            for (int z = 0; z < side; z++)
            {
                for (int x = 0; x < side; x++)
                {
                    int i = z * side + x;
                    float h = heights[i];
                    float hl = heights[z * side + Mathf.Max(0, x - 1)];
                    float hr = heights[z * side + Mathf.Min(res, x + 1)];
                    float hd = heights[Mathf.Max(0, z - 1) * side + x];
                    float hu = heights[Mathf.Min(res, z + 1) * side + x];

                    float avg = (hl + hr + hd + hu) * 0.25f;
                    float concave = Mathf.Clamp01((avg - h) * aoStrength);
                    float ao = Mathf.Lerp(1f, 0.42f, concave);
                    cols[i] = new Color(ao, ao, ao, 1f);
                }
            }

            var tris = new int[res * res * 6];
            int ti = 0;
            for (int z = 0; z < res; z++)
            {
                for (int x = 0; x < res; x++)
                {
                    int a = z * side + x;
                    int b = a + 1;
                    int c = a + side;
                    int d = c + 1;
                    tris[ti++] = a; tris[ti++] = c; tris[ti++] = b;
                    tris[ti++] = b; tris[ti++] = c; tris[ti++] = d;
                }
            }

            var mesh = new Mesh();
            mesh.name = "Ground";
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.colors = cols;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh Quad(float sizeX, float sizeZ, float uvTile)
        {
            float hx = sizeX * 0.5f, hz = sizeZ * 0.5f;
            var mesh = new Mesh();
            mesh.name = "Quad";
            mesh.vertices = new[]
            {
                new Vector3(-hx, 0f, -hz), new Vector3(-hx, 0f, hz),
                new Vector3( hx, 0f, -hz), new Vector3( hx, 0f, hz)
            };
            mesh.uv = new[]
            {
                new Vector2(0f, 0f), new Vector2(0f, sizeZ / uvTile),
                new Vector2(sizeX / uvTile, 0f), new Vector2(sizeX / uvTile, sizeZ / uvTile)
            };
            mesh.triangles = new[] { 0, 1, 2, 2, 1, 3 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
