using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Apex.Editor;
using Apex.Racing;

namespace Apex.Tests.EditMode
{
    /// <summary>
    /// Premium nature guards (#30): sakura structure (trunk/canopy/carpet),
    /// pine/palm v2 bands, mesh-helper geometry, texture validity, and the
    /// Tokyo sakura avenue + petal fall in a full track build.
    /// </summary>
    public class NatureTests
    {
        private readonly List<GameObject> _trash = new List<GameObject>();

        [TearDown]
        public void Cleanup()
        {
            foreach (var go in _trash)
                if (go != null) Object.DestroyImmediate(go);
            _trash.Clear();
            var leaked = GameObject.Find("TokyoTrackArt");
            if (leaked != null) Object.DestroyImmediate(leaked);
            var leakedPath = GameObject.Find("TestPath_MAP01");
            if (leakedPath != null) Object.DestroyImmediate(leakedPath);
        }

        [Test]
        public void Mesh_Helpers_Produce_Exact_Geometry()
        {
            var tapered = new TrackMeshData();
            tapered.AddTapered(Vector3.zero, Vector3.up * 2f, 0.3f, 0.15f, 6);
            Assert.AreEqual(12, tapered.TriCount, "6-sided tube");
            Assert.AreEqual(24, tapered.VertCount, "6 quads");

            var cone = new TrackMeshData();
            cone.AddCone(Vector3.zero, 2f, 3f, 8, 0f);
            Assert.AreEqual(8, cone.TriCount, "8-sided cone");
            Assert.AreEqual(24, cone.VertCount, "8 tris");

            var card = new TrackMeshData();
            card.AddCard(Vector3.zero, 2f, 3f, 30f, -10f);
            Assert.AreEqual(4, card.TriCount, "double card");
            Assert.AreEqual(8, card.VertCount, "2 quads");
        }

        [Test]
        public void Sakura_Has_Trunk_Canopy_And_Carpet()
        {
            var blossom = new TrackMeshData();
            var bark = new TrackMeshData();
            TrackNature.AddSakura(blossom, bark, Vector3.zero, 42f, new System.Random(7));
            // 12 double cards: 5 tip pairs + crown cap + petal carpet.
            Assert.AreEqual(48, blossom.TriCount, "canopy + carpet");
            // Trunk 3x7x2 + branches 5x2x5x2.
            Assert.AreEqual(142, bark.TriCount, "trunk + branches");
            Assert.Greater(blossom.VertCount, 100, "canopy verts");
        }

        [Test]
        public void Nature_Is_Deterministic()
        {
            var b1 = new TrackMeshData();
            var t1 = new TrackMeshData();
            TrackNature.AddSakura(b1, t1, Vector3.zero, 42f, new System.Random(7));
            var b2 = new TrackMeshData();
            var t2 = new TrackMeshData();
            TrackNature.AddSakura(b2, t2, Vector3.zero, 42f, new System.Random(7));
            Assert.AreEqual(b1.TriCount, b2.TriCount, "blossom tris");
            Assert.AreEqual(t1.TriCount, t2.TriCount, "bark tris");
            var m1 = b1.ToMesh("n1");
            var m2 = b2.ToMesh("n2");
            Assert.AreEqual(m1.vertices[0], m2.vertices[0], "first vert");
            Assert.AreEqual(m1.vertices[m1.vertexCount - 1],
                m2.vertices[m2.vertexCount - 1], "last vert");
            Object.DestroyImmediate(m1);
            Object.DestroyImmediate(m2);
        }

        [Test]
        public void Pine_And_Palm_V2_Match_Bands()
        {
            var leaf = new TrackMeshData();
            var trunk = new TrackMeshData();
            TrackNature.AddPineV2(leaf, trunk, Vector3.zero, new System.Random(3));
            Assert.AreEqual(32, leaf.TriCount, "4 cone layers");
            Assert.AreEqual(12, trunk.TriCount, "pine trunk");

            var frond = new TrackMeshData();
            var ptrunk = new TrackMeshData();
            TrackNature.AddPalmV2(frond, ptrunk, Vector3.zero, 90f, new System.Random(5));
            Assert.AreEqual(32, frond.TriCount, "7 fronds + crown");
            Assert.AreEqual(48, ptrunk.TriCount, "curved trunk");
        }

        [Test]
        public void Foliage_Textures_Are_Valid()
        {
            var blossom = TrackTextures.BlossomSprite();
            var frond = TrackTextures.FrondSprite();
            var bark = TrackTextures.BarkDetail();
            Assert.AreEqual(256, blossom.width, "blossom size");
            Assert.AreEqual(256, frond.width, "frond size");
            Assert.AreEqual(256, bark.width, "bark size");
            Assert.AreEqual(TextureWrapMode.Clamp, blossom.wrapMode, "blossom clamp");
            Assert.AreEqual(TextureWrapMode.Repeat, bark.wrapMode, "bark repeat");
            // Cutout textures need real transparency AND solid petals.
            if (blossom.name.StartsWith("APEX_"))
            {
                AssertAlphaVariety(blossom, "blossom");
                AssertAlphaVariety(frond, "frond");
                var again = TrackTextures.BlossomSprite();
                var a = blossom.GetPixels32();
                var b = again.GetPixels32();
                for (int i = 0; i < a.Length; i += 4097)
                    Assert.AreEqual(a[i], b[i], "pixel " + i);
                if (!Application.isPlaying)
                {
                    Object.DestroyImmediate(blossom);
                    Object.DestroyImmediate(frond);
                    Object.DestroyImmediate(bark);
                    Object.DestroyImmediate(again);
                }
            }
        }

        private static void AssertAlphaVariety(Texture2D tex, string what)
        {
            var px = tex.GetPixels32();
            int clear = 0, solid = 0;
            for (int i = 0; i < px.Length; i += 16)
            {
                if (px[i].a < 25) clear++;
                if (px[i].a > 230) solid++;
            }
            Assert.Greater(clear, 100, what + " transparent");
            Assert.Greater(solid, 100, what + " solid");
        }

        [Test]
        public void Foliage_Materials_Carry_Maps()
        {
            var mats = TrackMats.FromSpec(TrackArtSpec.For("MAP01"));
            Assert.IsNotNull(mats.Blossom, "blossom mat");
            Assert.IsNotNull(mats.Frond, "frond mat");
            Assert.IsNotNull(mats.Blossom.mainTexture, "blossom map");
            Assert.IsNotNull(mats.Frond.mainTexture, "frond map");
            Assert.IsNotNull(mats.Trunk.mainTexture, "bark map");
            foreach (var f in typeof(TrackMats).GetFields())
            {
                var mat = f.GetValue(mats) as Material;
                if (mat != null) Object.DestroyImmediate(mat);
            }
        }

        [Test]
        public void Tokyo_Has_Sakura_Avenue_And_Petals()
        {
            var spec = TrackArtSpec.For("MAP01");
            Assert.IsTrue((spec.Props & PropSet.Sakura) != 0, "Tokyo sakura flag");
            var layout = TrackLayouts.For("MAP01");
            var path = BuildPath(layout);
            var report = TokyoTrackBuilder.Build(path, spec);
            Assert.IsFalse(report.HasError, "tokyo builds");
            var root = GameObject.Find("TokyoTrackArt");
            Assert.IsNotNull(root, "art root");
            root.name = "TokyoTrackArt_Taken";
            _trash.Add(root);
            var canopy = root.transform.Find("PropsBlossom");
            Assert.IsNotNull(canopy, "blossom mesh");
            Assert.Greater(canopy.GetComponent<MeshFilter>().sharedMesh.vertexCount,
                1000, "avenue verts");
            var petals = root.transform.Find("PetalFall");
            Assert.IsNotNull(petals, "petal fall");
            var ps = petals.GetComponent<ParticleSystem>();
            Assert.IsNotNull(ps, "petal system");
            Assert.AreEqual(400, ps.main.maxParticles, "petal budget");
            Assert.IsNotNull(root.transform.Find("PropsTrunk"), "bark mesh");
        }

        private TrackPath BuildPath(TrackLayouts.Layout layout)
        {
            var root = new GameObject("TestPath_" + layout.TrackId);
            _trash.Add(root);
            LogAssert.Expect(LogType.Error, "[APEX] TrackPath needs at least 4 waypoints.");
            var path = root.AddComponent<TrackPath>();
            path.EditorSetShape(layout.IsLoop, layout.HalfWidth);
            var wps = new List<Transform>();
            foreach (var p in layout.Points)
            {
                var wp = new GameObject("WP").transform;
                wp.SetParent(root.transform);
                wp.position = p;
                wps.Add(wp);
            }
            path.EditorSetWaypoints(wps);
            return path;
        }
    }
}
