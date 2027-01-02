using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Apex.Editor;
using Apex.Vehicle;

namespace Apex.Tests.EditMode
{
    /// <summary>
    /// Content-blast guards (#27): licensed mesh override (Kenney Car Kit,
    /// CC0) resolves and builds drivable cars, roster KN rows carry mesh
    /// keys, and procedural track detail textures are valid, deterministic
    /// and wired into the track materials.
    /// </summary>
    public class ContentBlastTests
    {
        private readonly List<Object> _trash = new List<Object>();

        [TearDown]
        public void Cleanup()
        {
            foreach (var o in _trash)
                if (o != null) Object.DestroyImmediate(o);
            _trash.Clear();
        }

        [Test]
        public void Kenney_Meshes_Resolve_And_Misses_Fall_Back()
        {
            string[] bodies =
            {
                "Kenney/hatchback-sports", "Kenney/sedan-sports",
                "Kenney/race-future", "Kenney/suv",
            };
            string[] wheels =
            {
                "Kenney/wheel-default", "Kenney/wheel-dark", "Kenney/wheel-racing",
            };
            foreach (var id in bodies)
                Assert.IsTrue(ExternalCarBody.Available(id), id);
            foreach (var id in wheels)
                Assert.IsTrue(ExternalCarBody.Available(id), id);
            Assert.IsFalse(ExternalCarBody.Available("Kenney/not-a-car"), "miss");
            Assert.IsFalse(ExternalCarBody.Available(null), "null");
            Assert.IsFalse(ExternalCarBody.Available(string.Empty), "empty");
        }

        [Test]
        public void Roster_KN_Cars_Carry_Mesh_Keys()
        {
            var rows = VehicleRoster.Parse(VehicleRoster.LoadJsonText());
            foreach (var row in rows)
            {
                if (row.id.StartsWith("KN-"))
                {
                    Assert.IsTrue(row.meshId.StartsWith("Kenney/"), row.id + " mesh");
                    Assert.IsTrue(row.wheelMeshId.StartsWith("Kenney/"), row.id + " wheels");
                    var data = VehicleRoster.BuildData(row.id);
                    _trash.Add(data);
                    Assert.AreEqual(row.meshId, data.MeshId, row.id + " mapped");
                    Assert.AreEqual(row.wheelMeshId, data.WheelMeshId, row.id + " mapped");
                }
                else
                {
                    Assert.IsTrue(string.IsNullOrEmpty(row.meshId), row.id + " procedural");
                }
            }
        }

        [Test]
        public void Licensed_Build_Has_Body_And_Four_Pivots()
        {
            var data = VehicleRoster.BuildData("KN-03");
            _trash.Add(data);
            Assert.IsTrue(ExternalCarBody.Available(data.MeshId), "licensed branch");
            var car = CarFactory.BuildCar(data, false);
            _trash.Add(car);
            var body = car.transform.Find("BodyTilt/Body");
            Assert.IsNotNull(body, "KN-03 body");
            var mesh = body.GetComponentInChildren<MeshFilter>();
            Assert.IsNotNull(mesh, "body mesh");
            Assert.IsNotNull(mesh.sharedMesh, "licensed mesh loaded");
            Assert.Greater(mesh.sharedMesh.vertexCount, 100, "real geometry");
            foreach (string id in new[] { "FL", "FR", "RL", "RR" })
                Assert.IsNotNull(car.transform.Find("Carrier_" + id + "/Wheel_" + id), "pivot " + id);
        }

        [Test]
        public void Track_Detail_Textures_Are_Valid_And_Deterministic()
        {
            var asphalt = TrackTextures.AsphaltDetail();
            var ground = TrackTextures.GroundDetail();
            Assert.IsNotNull(asphalt, "asphalt");
            Assert.IsNotNull(ground, "ground");
            Assert.AreEqual(1024, asphalt.width, "asphalt size");
            Assert.AreEqual(1024, asphalt.height, "asphalt size");
            Assert.AreEqual(512, ground.width, "ground size");
            Assert.AreEqual(512, ground.height, "ground size");
            Assert.AreEqual(TextureWrapMode.Repeat, asphalt.wrapMode, "asphalt repeat");
            Assert.AreEqual(TextureWrapMode.Repeat, ground.wrapMode, "ground repeat");
            // Deterministic: two fresh in-memory instances agree on a strided
            // sample. (Baked PNG imports are GPU-only, so this checks the
            // fallback path CI exercises; the bake path shares the painter.)
            if (asphalt.name.StartsWith("APEX_"))
            {
                var again = TrackTextures.AsphaltDetail();
                var a = asphalt.GetPixels32();
                var b = again.GetPixels32();
                Assert.AreEqual(a.Length, b.Length, "same size");
                for (int i = 0; i < a.Length; i += 4097)
                    Assert.AreEqual(a[i], b[i], "pixel " + i);
                if (!Application.isPlaying)
                {
                    Object.DestroyImmediate(asphalt);
                    Object.DestroyImmediate(ground);
                    Object.DestroyImmediate(again);
                }
            }
        }

        [Test]
        public void Track_Materials_Carry_Detail_Maps()
        {
            foreach (string id in TrackLayouts.TrackIds)
            {
                var mats = TrackMats.FromSpec(TrackArtSpec.For(id));
                Assert.IsNotNull(mats.Asphalt.mainTexture, id + " asphalt map");
                Assert.IsNotNull(mats.Ground.mainTexture, id + " ground map");
                foreach (var f in typeof(TrackMats).GetFields())
                {
                    var mat = f.GetValue(mats) as Material;
                    if (mat != null) Object.DestroyImmediate(mat);
                }
            }
        }
    }
}
