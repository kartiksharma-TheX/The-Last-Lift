using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Apex.Editor;
using Apex.Physics;
using Apex.Racing;

namespace Apex.Tests.EditMode
{
    /// <summary>
    /// World-expansion tests (#20, #27): all 12 canonical layouts build valid art,
    /// layouts match tracks.json, themes are distinct (no reskins), builds
    /// are deterministic, sprints get finish checkers + ground ribbons.
    /// </summary>
    public class TrackBuilderTests
    {
        private readonly List<GameObject> _trash = new List<GameObject>();

        [TearDown]
        public void Cleanup()
        {
            foreach (var go in _trash)
                if (go != null) Object.DestroyImmediate(go);
            _trash.Clear();
            foreach (string id in TrackLayouts.TrackIds)
            {
                string root = id == "MAP01" ? "TokyoTrackArt" : id + "TrackArt";
                var leaked = GameObject.Find(root);
                if (leaked != null) Object.DestroyImmediate(leaked);
                var leakedPath = GameObject.Find("TestPath_" + id);
                if (leakedPath != null) Object.DestroyImmediate(leakedPath);
            }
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

        private GameObject TakeRoot(string trackId)
        {
            string name = trackId == "MAP01" ? "TokyoTrackArt" : trackId + "TrackArt";
            var root = GameObject.Find(name);
            Assert.IsNotNull(root, name + " created");
            root.name = name + "_Taken";
            _trash.Add(root);
            return root;
        }

        [Test]
        public void All_Layouts_Build_Valid_Art()
        {
            foreach (string id in TrackLayouts.TrackIds)
            {
                var layout = TrackLayouts.For(id);
                var path = BuildPath(layout);
                var report = TokyoTrackBuilder.Build(path, TrackArtSpec.For(id));
                var root = TakeRoot(id);
                Assert.IsFalse(report.HasError, id);
                float minLen = id == "MAP01" ? 500f : 1500f;
                Assert.Greater(report.LengthM, minLen, id + " length");
                Assert.AreEqual(layout.HalfWidth * 2f, report.RoadWidthM, 0.01f, id + " width");
                Assert.GreaterOrEqual(report.MeshCount, 8, id + " meshes");
                // 30: blossom + frond + trunk buckets + petal volume (#30).
                Assert.LessOrEqual(report.MeshCount, 30, id + " mesh count sane");
                Assert.GreaterOrEqual(report.ColliderCount, 3, id + " colliders");
                Assert.Greater(report.TriangleTotal, 8000, id + " non-empty");
                // x40: sakura avenues + tree v2 detail pass (#30); still a
                // fraction of what a modern phone draws per frame.
                Assert.Less(report.TriangleTotal, report.LengthM * 40f, id + " tri budget");
                Assert.AreEqual(report.MeshCount, root.transform.childCount, id + " children");

                var road = root.transform.Find("Road");
                Assert.IsNotNull(road, id + " road");
                Assert.AreEqual(SurfaceType.Asphalt, road.GetComponent<SurfaceTag>().Surface, id);
                Assert.IsNotNull(road.GetComponent<MeshCollider>(), id + " road collider");
            }
        }

        [Test]
        public void Layouts_Match_TracksJson()
        {
            string json = File.ReadAllText("Assets/APEX/Data/Tracks/tracks.json");
            foreach (string id in TrackLayouts.TrackIds)
            {
                var layout = TrackLayouts.For(id);
                Assert.IsTrue(json.Contains("\"id\": \"" + id + "\""), id + " in json");
                Assert.IsTrue(json.Contains("\"scene\": \"" + layout.Scene + "\""), id + " scene");
            }
            Assert.IsTrue(json.Contains("\"status\": \"playable_first\""), "MAP01 first");
            int playable = 0, idx = 0;
            while ((idx = json.IndexOf("\"status\": \"playable\"", idx + 1)) >= 0) playable++;
            Assert.AreEqual(11, playable, "11 more playable");
        }

        [Test]
        public void Themes_Are_Distinct_No_Reskins()
        {
            var banners = new HashSet<string>();
            var asphalt = new HashSet<Color>();
            var weathers = new HashSet<string>();
            int tunnels = 0;
            foreach (string id in TrackLayouts.TrackIds)
            {
                var spec = TrackArtSpec.For(id);
                Assert.IsTrue(banners.Add(spec.Banner), "banner unique: " + spec.Banner);
                asphalt.Add(spec.Asphalt);
                weathers.Add(spec.DefaultWeather);
                if (spec.Tunnel) tunnels++;
            }
            Assert.AreEqual(12, banners.Count, "12 banners");
            Assert.GreaterOrEqual(asphalt.Count, 8, "asphalt palettes differ");
            Assert.GreaterOrEqual(weathers.Count, 5, "default weathers differ");
            Assert.Greater(tunnels, 0, "some tunnels");
            Assert.Less(tunnels, 12, "not all tunnels");
        }

        [Test]
        public void Builds_Are_Deterministic()
        {
            var layout = TrackLayouts.For("MAP08");
            var path = BuildPath(layout);
            var spec = TrackArtSpec.For("MAP08");
            var r1 = TokyoTrackBuilder.Build(path, spec);
            var root1 = TakeRoot("MAP08");
            var m1 = root1.transform.Find("Road").GetComponent<MeshFilter>().sharedMesh;
            int v1 = m1.vertexCount;
            Vector3 p1 = m1.vertices[0];
            var r2 = TokyoTrackBuilder.Build(path, spec);
            var root2 = GameObject.Find("MAP08TrackArt");
            var m2 = root2.transform.Find("Road").GetComponent<MeshFilter>().sharedMesh;
            _trash.Add(root2);
            Assert.AreEqual(r1.TriangleTotal, r2.TriangleTotal, "tris stable");
            Assert.AreEqual(r1.MeshCount, r2.MeshCount, "meshes stable");
            Assert.AreEqual(v1, m2.vertexCount, "verts stable");
            Assert.AreEqual(p1, m2.vertices[0], "geometry stable");
        }

        [Test]
        public void Sprints_Get_Ribbons_Water_And_Finish_Checkers()
        {
            foreach (string id in new[] { "MAP03", "MAP06", "MAP12" })
            {
                var layout = TrackLayouts.For(id);
                Assert.IsFalse(layout.IsLoop, id + " sprint");
                var path = BuildPath(layout);
                var spec = TrackArtSpec.For(id);
                TokyoTrackBuilder.Build(path, spec);
                var root = TakeRoot(id);
                var ribbon = root.transform.Find("GroundRibbon");
                Assert.IsNotNull(ribbon, id + " ribbon");
                Assert.AreEqual(spec.GroundSurface, ribbon.GetComponent<SurfaceTag>().Surface, id);
                Assert.IsNotNull(ribbon.GetComponent<MeshCollider>(), id + " verge collider");
            }
            // Coastal tracks get water; others stay dry.
            foreach (string id in TrackLayouts.TrackIds)
            {
                var layout = TrackLayouts.For(id);
                var path = BuildPath(layout);
                TokyoTrackBuilder.Build(path, TrackArtSpec.For(id));
                var root = TakeRoot(id);
                bool wantWater = id == "MAP04" || id == "MAP06" || id == "MAP10" || id == "MAP12";
                Assert.AreEqual(wantWater, root.transform.Find("Water") != null, id + " water");
            }
        }

        [Test]
        public void Weather_Defaults_All_Exist()
        {
            foreach (string id in TrackLayouts.TrackIds)
            {
                string w = TrackArtSpec.For(id).DefaultWeather;
                Assert.IsTrue(WeatherController.HasPreset(w), id + " -> " + w);
            }
        }
    }
}
