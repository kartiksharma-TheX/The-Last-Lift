using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Apex.Editor;
using Apex.Physics;
using Apex.Racing;

namespace Apex.Tests.EditMode
{
    /// <summary>
    /// Tokyo art-pass tests: the builder must emit the full merged-mesh set
    /// with colliders + surface tags, deterministically (CI rebuilds must be
    /// identical), and fail cleanly on a degenerate path.
    /// </summary>
    public class TokyoTrackBuilderTests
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
            var leakedPath = GameObject.Find("TestPath");
            if (leakedPath != null) Object.DestroyImmediate(leakedPath);
        }

        private TrackPath BuildTestPath()
        {
            var root = new GameObject("TestPath");
            _trash.Add(root);
            // AddComponent fires Awake before waypoints exist: expect the
            // one-shot validation error (same as PlayMode RaceFlowTests).
            LogAssert.Expect(LogType.Error, "[APEX] TrackPath needs at least 4 waypoints.");
            var path = root.AddComponent<TrackPath>();
            var wps = new List<Transform>();
            Vector3[] oval =
            {
                new Vector3(0, 0, -100), new Vector3(100, 0, -60),
                new Vector3(100, 0, 60), new Vector3(0, 0, 100),
                new Vector3(-100, 0, 60), new Vector3(-100, 0, -60),
            };
            foreach (var p in oval)
            {
                var wp = new GameObject("WP").transform;
                wp.SetParent(root.transform);
                wp.position = p;
                wps.Add(wp);
            }
            path.EditorSetWaypoints(wps);
            return path;
        }

        private GameObject TakeRoot(string rename)
        {
            var root = GameObject.Find("TokyoTrackArt");
            Assert.IsNotNull(root, "builder must create TokyoTrackArt root");
            root.name = rename;
            _trash.Add(root);
            return root;
        }

        [Test]
        public void Build_ValidPath_CreatesFullMeshSet()
        {
            var path = BuildTestPath();
            var report = TokyoTrackBuilder.Build(path);
            var root = TakeRoot("TokyoTrackArt_A");

            Assert.IsFalse(report.HasError);
            Assert.Greater(report.LengthM, 200f);
            Assert.Greater(report.SampleCount, 50);
            // Road, Markings, Barriers, NeonLeft, NeonRight, Tunnel,
            // StartBanner, Gates, Skyline, SkylineGlowCool, SkylineGlowWarm.
            Assert.AreEqual(11, report.MeshCount, "merged mesh set changed?");
            Assert.AreEqual(11, root.transform.childCount);
            Assert.Greater(report.TriangleTotal, 8000, "art suspiciously empty");
            Assert.Less(report.TriangleTotal, 40000, "art over mobile budget");
            Assert.AreEqual(3, report.ColliderCount, "road + barriers + tunnel");

            // Every MeshFilter must hold a real mesh with triangles.
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>())
            {
                Assert.IsNotNull(mf.sharedMesh, mf.name);
                Assert.Greater(mf.sharedMesh.triangles.Length, 0, mf.name);
            }

            // Physics contract: road raycasts as asphalt.
            var road = root.transform.Find("Road");
            Assert.IsNotNull(road);
            var tag = road.GetComponent<SurfaceTag>();
            Assert.IsNotNull(tag, "road needs SurfaceTag for SurfaceDetector");
            Assert.AreEqual(SurfaceType.Asphalt, tag.Surface);
            Assert.IsNotNull(road.GetComponent<MeshCollider>());

            // Neon orientation cue: both crowns present.
            Assert.IsNotNull(root.transform.Find("NeonLeft"));
            Assert.IsNotNull(root.transform.Find("NeonRight"));
        }

        [Test]
        public void Build_IsDeterministic()
        {
            var path = BuildTestPath();
            var r1 = TokyoTrackBuilder.Build(path);
            var root1 = TakeRoot("TokyoTrackArt_A");
            var r2 = TokyoTrackBuilder.Build(path);
            var root2 = TakeRoot("TokyoTrackArt_B");

            Assert.AreEqual(r1.TriangleTotal, r2.TriangleTotal);
            Assert.AreEqual(r1.MeshCount, r2.MeshCount);
            var m1 = root1.transform.Find("Road").GetComponent<MeshFilter>().sharedMesh;
            var m2 = root2.transform.Find("Road").GetComponent<MeshFilter>().sharedMesh;
            Assert.AreEqual(m1.vertexCount, m2.vertexCount);
            Assert.AreEqual(m1.vertices[0], m2.vertices[0]);
            Assert.AreEqual(m1.bounds.min, m2.bounds.min);
        }

        [Test]
        public void Build_NullPath_LogsErrorAndCreatesNothing()
        {
            LogAssert.Expect(LogType.Error, "[APEX] TokyoTrackBuilder: path is null or empty.");
            var report = TokyoTrackBuilder.Build(null);
            Assert.IsTrue(report.HasError);
            Assert.IsNull(GameObject.Find("TokyoTrackArt"));
        }
    }
}
