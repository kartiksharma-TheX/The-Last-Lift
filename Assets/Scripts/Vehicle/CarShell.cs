using System.Collections.Generic;
using UnityEngine;

namespace PhoenixDynasty.Vehicle
{
    /// <summary>
    /// Procedural supercar shell.
    ///
    /// The body is lofted from cross sections instead of stacked boxes: each section
    /// is a superellipse (a rounded rectangle, exponent 3-4 reads as a car panel),
    /// and the sections are bridged with quads and smooth normals. Varying the width,
    /// height and centre per section gives the wedge nose, the low cockpit, the wide
    /// rear haunches and the tapered tail in one continuous surface.
    /// </summary>
    public static class CarShell
    {
        public struct Section
        {
            public float Z;        // along the car, +Z is forward
            public float HalfW;    // half width
            public float CentreY;  // vertical centre of the section
            public float HalfH;    // half height
            public float Power;    // superellipse exponent: higher = boxier

            public Section(float z, float halfW, float centreY, float halfH, float power)
            {
                Z = z; HalfW = halfW; CentreY = centreY; HalfH = halfH; Power = power;
            }
        }

        // nose -> tail, measured from the front bumper
        public static readonly Section[] BodySections =
        {
            new Section( 2.28f, 0.46f, 0.52f, 0.13f, 2.6f),
            new Section( 2.10f, 0.72f, 0.55f, 0.19f, 2.9f),
            new Section( 1.82f, 0.90f, 0.60f, 0.25f, 3.1f),
            new Section( 1.40f, 1.00f, 0.65f, 0.33f, 3.4f),  // front arch
            new Section( 0.92f, 0.96f, 0.70f, 0.40f, 3.5f),  // windscreen base
            new Section( 0.30f, 0.95f, 0.74f, 0.44f, 3.5f),  // cockpit
            new Section(-0.35f, 0.99f, 0.76f, 0.46f, 3.6f),
            new Section(-1.05f, 1.06f, 0.76f, 0.48f, 3.8f),  // rear haunch, widest
            new Section(-1.70f, 1.02f, 0.74f, 0.45f, 3.6f),
            new Section(-2.10f, 0.90f, 0.70f, 0.38f, 3.3f),
            new Section(-2.30f, 0.74f, 0.68f, 0.31f, 3.0f)
        };

        // the greenhouse sits on top of the body: low glass front, roof, fast rear glass
        public static readonly Section[] CanopySections =
        {
            new Section( 1.02f, 0.62f, 0.92f, 0.05f, 2.4f),
            new Section( 0.52f, 0.80f, 1.02f, 0.16f, 3.0f),
            new Section(-0.05f, 0.86f, 1.10f, 0.20f, 3.4f),
            new Section(-0.55f, 0.82f, 1.08f, 0.18f, 3.2f),
            new Section(-1.15f, 0.60f, 0.94f, 0.08f, 2.6f)
        };

        /// <summary>Lofts a closed tube through the sections. 28 points per ring.</summary>
        public static Mesh Loft(string name, Section[] sections, int radial = 28, bool caps = true)
        {
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            int rings = sections.Length;

            for (int s = 0; s < rings; s++)
            {
                Section sec = sections[s];
                for (int k = 0; k < radial; k++)
                {
                    float a = (k / (float)radial) * Mathf.PI * 2f;
                    float cx = Mathf.Cos(a);
                    float sy = Mathf.Sin(a);
                    float e = 2f / sec.Power;

                    var p = new Vector3(
                        sec.HalfW * Mathf.Sign(cx) * Mathf.Pow(Mathf.Abs(cx), e),
                        sec.CentreY + sec.HalfH * Mathf.Sign(sy) * Mathf.Pow(Mathf.Abs(sy), e),
                        sec.Z);

                    verts.Add(p);
                    uvs.Add(new Vector2(k / (float)radial, s / (float)(rings - 1)));
                }
            }

            for (int s = 0; s < rings - 1; s++)
            {
                for (int k = 0; k < radial; k++)
                {
                    int k2 = (k + 1) % radial;
                    int a0 = s * radial + k;
                    int a1 = s * radial + k2;
                    int b0 = (s + 1) * radial + k;
                    int b1 = (s + 1) * radial + k2;

                    // sections run nose to tail, so the winding that faces out is this order
                    tris.Add(a0); tris.Add(b0); tris.Add(a1);
                    tris.Add(a1); tris.Add(b0); tris.Add(b1);
                }
            }

            // caps: fan from the ring centre, so the nose and tail are not hollow
            if (caps)
            {
                for (int end = 0; end < 2; end++)
                {
                    int ring = end == 0 ? 0 : rings - 1;
                    Section sec = sections[ring];
                    int centreIndex = verts.Count;
                    verts.Add(new Vector3(0f, sec.CentreY, sec.Z));
                    uvs.Add(new Vector2(0.5f, 0.5f));

                    for (int k = 0; k < radial; k++)
                    {
                        int k2 = (k + 1) % radial;
                        int a = ring * radial + k;
                        int b = ring * radial + k2;
                        if (end == 0) { tris.Add(centreIndex); tris.Add(a); tris.Add(b); }
                        else { tris.Add(centreIndex); tris.Add(b); tris.Add(a); }
                    }
                }
            }

            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Body shell with the wheel arches darkened by a trim strip.</summary>
        public static Mesh Body()
        {
            return Loft("CarShell", BodySections, 30, true);
        }

        public static Mesh Canopy()
        {
            return Loft("CarCanopy", CanopySections, 24, true);
        }
    }
}
