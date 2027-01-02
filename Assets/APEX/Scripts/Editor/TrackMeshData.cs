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

        /// <summary>
        /// Tapered tube between two points (trunks, branches, lamp posts).
        /// Open-ended; ends hide inside the next segment or the ground.
        /// </summary>
        public void AddTapered(Vector3 from, Vector3 to, float rBase, float rTop, int sides)
        {
            Vector3 axis = to - from;
            float len = axis.magnitude;
            if (len < 1e-4f || sides < 3) return;
            Vector3 up = axis / len;
            Vector3 refA = Mathf.Abs(up.y) > 0.9f ? Vector3.forward : Vector3.up;
            Vector3 u = Vector3.Cross(refA, up).normalized;
            Vector3 v = Vector3.Cross(up, u).normalized;
            for (int i = 0; i < sides; i++)
            {
                float a0 = i / (float)sides * Mathf.PI * 2f;
                float a1 = (i + 1) / (float)sides * Mathf.PI * 2f;
                Vector3 d0 = u * Mathf.Cos(a0) + v * Mathf.Sin(a0);
                Vector3 d1 = u * Mathf.Cos(a1) + v * Mathf.Sin(a1);
                // CCW-out: (d0,d1) ring order faces away from the axis.
                AddQuad(from + d0 * rBase, from + d1 * rBase,
                    to + d1 * rTop, to + d0 * rTop, (d0 + d1).normalized);
            }
        }

        /// <summary>Solid cone: pine foliage layers, cavern spikes.</summary>
        public void AddCone(Vector3 baseCenter, float radius, float height, int sides, float yawDeg)
        {
            if (sides < 3 || radius <= 0f || height <= 0f) return;
            Quaternion q = Quaternion.Euler(0f, yawDeg, 0f);
            Vector3 apex = baseCenter + Vector3.up * height;
            Vector3 prev = q * new Vector3(radius, 0f, 0f) + baseCenter;
            for (int i = 1; i <= sides; i++)
            {
                float a = i / (float)sides * Mathf.PI * 2f;
                Vector3 cur = q * new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius) + baseCenter;
                Vector3 n = (cur + prev - baseCenter * 2f + Vector3.up * radius * 0.6f).normalized;
                int base_ = _v.Count;
                _v.Add(cur); _v.Add(prev); _v.Add(apex);
                _n.Add(n); _n.Add(n); _n.Add(n);
                _uv.Add(Vector2.zero); _uv.Add(Vector2.right); _uv.Add(Vector2.one);
                _t.Add(base_); _t.Add(base_ + 1); _t.Add(base_ + 2);
                prev = cur;
            }
        }

        /// <summary>
        /// Double-sided foliage card (blossom clusters, palm fronds). Full
        /// 0-1 UVs; yaw spins about Y, tilt leans the card off vertical.
        /// </summary>
        public void AddCard(Vector3 center, float width, float height, float yawDeg, float tiltDeg)
        {
            Quaternion q = Quaternion.Euler(tiltDeg, yawDeg, 0f);
            Vector3 hw = q * Vector3.right * (width * 0.5f);
            Vector3 hh = q * Vector3.up * (height * 0.5f);
            AddQuadDouble(center - hw - hh, center + hw - hh,
                center + hw + hh, center - hw + hh, q * Vector3.forward);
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
        public Material Blossom, Frond;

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
                Blossom = Cutout(lit, p + "_Blossom", Color.white, TrackTextures.BlossomSprite()),
                Frond = Cutout(lit, p + "_Frond", new Color(0.20f, 0.48f, 0.20f), TrackTextures.FrondSprite()),
            };
            // Detail maps multiply the theme colors (#27).
            m.Asphalt.mainTexture = TrackTextures.AsphaltDetail();
            m.Ground.mainTexture = TrackTextures.GroundDetail();
            m.Trunk.mainTexture = TrackTextures.BarkDetail();
            return m;
        }

        /// <summary>
        /// Alpha-cutout foliage: crisp petal edges, no transparent-sort
        /// artifacts, lit like any other opaque surface (#30).
        /// </summary>
        private static Material Cutout(Shader lit, string name, Color c, Texture map)
        {
            var m = new Material(lit) { name = name };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            else if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            m.mainTexture = map;
            if (m.HasProperty("_AlphaCutoutEnable")) m.SetFloat("_AlphaCutoutEnable", 1f);
            if (m.HasProperty("_Cutoff")) m.SetFloat("_Cutoff", 0.45f);
            // Standard fallback reads _Cutoff too; force double-sided.
            if (m.HasProperty("_CullMode")) m.SetFloat("_CullMode", 0f);
            else m.doubleSidedGI = true;
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0f);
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
