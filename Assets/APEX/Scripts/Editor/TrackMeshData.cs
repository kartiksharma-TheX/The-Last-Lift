using System.Collections.Generic;
using UnityEngine;

namespace Apex.Editor
{
    /// <summary>
    /// Merged-mesh accumulator shared by the track builder and prop scatter
    /// (#20). Extracted verbatim from TokyoTrackBuilder: CCW quads, double
    /// quads for two-sided faces, yawed boxes, UInt32 overflow handling.
    /// </summary>
    public sealed class TrackMeshData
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

    /// <summary>
    /// Per-track material set built from the art spec (#20). Tokyo values
    /// reproduce the original #7 palette exactly.
    /// </summary>
    public sealed class TrackMats
    {
        public Material Asphalt, Concrete, ConcreteDark, Building;
        public Material Marking, Gate, CrownL, CrownR;
        public Material Ground, Water, Leaf, Trunk, Rock;
        public Material ContainerA, ContainerB, ContainerC;
        public Material StandBase, StandSeat, Glass;

        public static TrackMats FromSpec(TrackArtSpec spec)
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            string p = spec.TrackId;
            var m = new TrackMats
            {
                Asphalt = Flat(lit, p + "_Asphalt", spec.Asphalt, spec.AsphaltSmooth),
                Concrete = Flat(lit, p + "_Concrete", spec.Concrete, 0.1f),
                ConcreteDark = Flat(lit, p + "_ConcreteDark", spec.ConcreteDark, 0.05f),
                Building = Flat(lit, p + "_Building", spec.Building, 0f),
                Marking = Glow(lit, p + "_Marking", spec.Marking, spec.MarkingGlow),
                Gate = Glow(lit, p + "_Gate", spec.Gate, spec.GateGlow),
                CrownL = Glow(lit, p + "_CrownL", spec.CrownL, spec.CrownGlow),
                CrownR = Glow(lit, p + "_CrownR", spec.CrownR, spec.CrownGlow),
                Ground = Flat(lit, p + "_Ground", spec.Ground, 0f),
                Water = Flat(lit, p + "_Water", spec.WaterColor, 0.9f),
                Leaf = Flat(lit, p + "_Leaf", new Color(0.12f, 0.35f, 0.12f), 0f),
                Trunk = Flat(lit, p + "_Trunk", new Color(0.3f, 0.2f, 0.12f), 0f),
                Rock = Flat(lit, p + "_Rock", new Color(0.35f, 0.33f, 0.3f), 0f),
                ContainerA = Flat(lit, p + "_BoxR", new Color(0.7f, 0.15f, 0.1f), 0.2f),
                ContainerB = Flat(lit, p + "_BoxB", new Color(0.1f, 0.3f, 0.65f), 0.2f),
                ContainerC = Flat(lit, p + "_BoxG", new Color(0.15f, 0.55f, 0.25f), 0.2f),
                StandBase = Flat(lit, p + "_Stand", new Color(0.55f, 0.55f, 0.58f), 0.1f),
                StandSeat = Flat(lit, p + "_Seat", new Color(0.75f, 0.2f, 0.2f), 0.1f),
                Glass = Flat(lit, p + "_Glass", new Color(0.1f, 0.15f, 0.2f), 0.8f),
            };
            // Detail maps multiply the theme colors (#27).
            m.Asphalt.mainTexture = TrackTextures.AsphaltDetail();
            m.Ground.mainTexture = TrackTextures.GroundDetail();
            return m;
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
    }
}
