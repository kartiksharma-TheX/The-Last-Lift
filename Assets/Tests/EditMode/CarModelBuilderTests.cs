using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Apex.Vehicle;

namespace Apex.Tests.EditMode
{
    /// <summary>
    /// Verifies the 8 original class bodies (#8): every class builds a valid
    /// lofted mesh, silhouettes are pairwise distinct, trim matches spec
    /// (flagship LED, EV no-exhaust, quad pipes, spoilers), and factory cars
    /// are drive-ready with fitted colliders.
    /// </summary>
    public class CarModelBuilderTests
    {
        private readonly List<GameObject> _trash = new List<GameObject>();
        private readonly List<Material> _mats = new List<Material>();
        private readonly List<Mesh> _meshes = new List<Mesh>();
        private readonly List<ScriptableObject> _assets = new List<ScriptableObject>();

        private static readonly VehicleClass[] AllClasses =
        {
            VehicleClass.Street, VehicleClass.Tuned, VehicleClass.Super,
            VehicleClass.Electric, VehicleClass.Hyper, VehicleClass.Track,
            VehicleClass.Concept, VehicleClass.Classic,
        };

        [TearDown]
        public void Cleanup()
        {
            foreach (var go in _trash)
                if (go != null) Object.DestroyImmediate(go);
            _trash.Clear();
            foreach (var mesh in _meshes)
                if (mesh != null) Object.DestroyImmediate(mesh);
            _meshes.Clear();
            foreach (var mat in _mats)
                if (mat != null) Object.DestroyImmediate(mat);
            _mats.Clear();
            foreach (var asset in _assets)
                if (asset != null) Object.DestroyImmediate(asset);
            _assets.Clear();
        }

        private Material TestMat(Color c)
        {
            var mat = new Material(Shader.Find("Standard"));
            mat.color = c;
            _mats.Add(mat);
            return mat;
        }

        private CarModelBuilder.Mats TestMats(Color paint)
        {
            return new CarModelBuilder.Mats
            {
                Paint = TestMat(paint),
                Glass = TestMat(Color.black),
                Trim = TestMat(Color.black),
                Tyre = TestMat(Color.black),
                Rim = TestMat(Color.gray),
                Headlight = TestMat(Color.white),
                Taillight = TestMat(Color.red),
                Underglow = TestMat(Color.cyan),
                LedRed = TestMat(Color.red),
                Caliper = TestMat(Color.red),
            };
        }

        private GameObject BuildStyle(VehicleClass cls)
        {
            var spec = CarModelBuilder.SpecFor(cls);
            var root = new GameObject("TestCar_" + cls);
            _trash.Add(root);
            var tilt = new GameObject("BodyTilt").transform;
            tilt.SetParent(root.transform);
            CarModelBuilder.Build(root.transform, tilt, spec, TestMats(spec.Paint));
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>())
            {
                // Only our lofts (APEX_*): built-in Cube/Cylinder/Plane
                // meshes are shared resources and must never be destroyed.
                var shared = filter.sharedMesh;
                if (shared != null && shared.name.StartsWith("APEX_") && !_meshes.Contains(shared))
                    _meshes.Add(shared);
            }
            return root;
        }

        private static int CountNamed(Transform parent, string prefix)
        {
            int n = 0;
            foreach (Transform child in parent)
                if (child.name.StartsWith(prefix)) n++;
            return n;
        }

        [Test]
        public void All_Classes_Produce_Valid_Lofts()
        {
            Assert.AreEqual(8, AllClasses.Length, "8 roster classes, 8 bodies");
            foreach (var cls in AllClasses)
            {
                var spec = CarModelBuilder.SpecFor(cls);
                Assert.IsNotNull(spec.Body, cls + " body stations");
                Assert.IsNotNull(spec.Glass, cls + " glass stations");
                var body = CarModelBuilder.BuildLoft(spec.Body, "b");
                var glass = CarModelBuilder.BuildLoft(spec.Glass, "g");
                _meshes.Add(body);
                _meshes.Add(glass);
                Assert.Greater(body.vertexCount, 0, cls + " body verts");
                Assert.Greater(body.triangles.Length, 0, cls + " body tris");
                Assert.Greater(glass.vertexCount, 0, cls + " glass verts");
                Vector3 size = body.bounds.size;
                Assert.Greater(size.x, 1f, cls + " width");
                Assert.Less(size.x, 2.5f, cls + " width");
                Assert.Greater(size.z, 3.5f, cls + " length");
                Assert.Less(size.z, 5.5f, cls + " length");
            }
        }

        [Test]
        public void Silhouettes_Are_Pairwise_Distinct()
        {
            var seen = new HashSet<string>();
            foreach (var cls in AllClasses)
            {
                var spec = CarModelBuilder.SpecFor(cls);
                string sig = cls + "|";
                foreach (var st in spec.Body)
                    sig += st.Z + "," + st.YBot + "," + st.YTop + "," + st.HalfBot + "," + st.HalfTop + ";";
                Assert.IsTrue(seen.Add(sig), cls + " profile must be unique, 8 distinct silhouettes");
            }
            Assert.AreEqual(8, seen.Count);
        }

        [Test]
        public void Tri_Budget_Stays_LowPoly()
        {
            foreach (var cls in AllClasses)
            {
                var spec = CarModelBuilder.SpecFor(cls);
                var body = CarModelBuilder.BuildLoft(spec.Body, "b");
                var glass = CarModelBuilder.BuildLoft(spec.Glass, "g");
                _meshes.Add(body);
                _meshes.Add(glass);
                int tris = body.triangles.Length / 3 + glass.triangles.Length / 3;
                Assert.Less(tris, 150, cls + " loft tris " + tris);
            }
        }

        [Test]
        public void Bounds_Match_Spec()
        {
            foreach (var cls in AllClasses)
            {
                var spec = CarModelBuilder.SpecFor(cls);
                var body = CarModelBuilder.BuildLoft(spec.Body, "b");
                _meshes.Add(body);
                Vector3 size = body.bounds.size;
                Assert.AreEqual(CarModelBuilder.SpecLength(spec), size.z, 0.01f, cls + " length");
                Assert.AreEqual(CarModelBuilder.SpecWidth(spec), size.x, 0.01f, cls + " width");
            }
        }

        [Test]
        public void Flagship_Noir_Eclipse_Has_Signature()
        {
            var spec = CarModelBuilder.SpecFor(VehicleClass.Hyper);
            Assert.IsTrue(spec.LedSignature);
            Assert.AreEqual(SpoilerKind.Wing, spec.Spoiler);
            Assert.Less(spec.Paint.r + spec.Paint.g + spec.Paint.b, 0.3f, "deep black paint");

            var root = BuildStyle(VehicleClass.Hyper);
            var tilt = root.transform.Find("BodyTilt");
            Assert.IsNotNull(tilt.Find("LedSignatureF"), "front LED strip");
            Assert.IsNotNull(tilt.Find("LedSignatureR"), "rear LED strip");
            var spoiler = tilt.Find("Spoiler_stock");
            Assert.IsNotNull(spoiler);
            Assert.IsNotNull(spoiler.Find("Wing"), "carbon wing");
            Assert.IsNotNull(root.transform.Find("Underglow"));
        }

        [Test]
        public void Trim_Matches_Spec_Per_Class()
        {
            // EV: silent (no pipes). Track: quad pipes. Street: duals.
            var ev = BuildStyle(VehicleClass.Electric);
            Assert.AreEqual(0, CountNamed(ev.transform.Find("BodyTilt"), "Exhaust"), "EV has no exhausts");
            var track = BuildStyle(VehicleClass.Track);
            Assert.AreEqual(4, CountNamed(track.transform.Find("BodyTilt"), "Exhaust"), "track quads");
            var street = BuildStyle(VehicleClass.Street);
            Assert.AreEqual(2, CountNamed(street.transform.Find("BodyTilt"), "Exhaust"), "street duals");

            // Spoilers: EV none (empty anchor), Street lip, Tuned wing.
            Assert.AreEqual(0, ev.transform.Find("BodyTilt/Spoiler_stock").childCount, "EV spoilerless");
            Assert.IsNotNull(street.transform.Find("BodyTilt/Spoiler_stock/Lip"), "street lip");
            var tuned = BuildStyle(VehicleClass.Tuned);
            Assert.IsNotNull(tuned.transform.Find("BodyTilt/Spoiler_stock/Wing"), "tuned wing");

            // Classic chrome + round lamps; Track splitter.
            var classic = BuildStyle(VehicleClass.Classic);
            Assert.IsNotNull(classic.transform.Find("BodyTilt/BumperF"), "classic chrome");
            Assert.IsNotNull(track.transform.Find("BodyTilt/Splitter"), "track splitter");
        }

        [Test]
        public void Wheels_Have_Spokes_Discs_And_Calipers()
        {
            // Carrier rig: discs + spokes spin on the pivot, the caliper
            // rides the carrier (steers, never spins) — like a real knuckle.
            foreach (var cls in AllClasses)
            {
                var root = BuildStyle(cls);
                foreach (string id in new[] { "FL", "FR", "RL", "RR" })
                {
                    var carrier = root.transform.Find("Carrier_" + id);
                    var pivot = root.transform.Find("Carrier_" + id + "/Wheel_" + id);
                    Assert.IsNotNull(carrier, cls + " carrier " + id);
                    Assert.AreEqual(10, CountNamed(pivot, "Rim_" + id + "_Spoke"),
                        cls + " 5 spokes x2 sides " + id);
                    Assert.AreEqual(2, CountNamed(pivot, "Rim_" + id + "_Face"),
                        cls + " dished faces " + id);
                    Assert.AreEqual(2, CountNamed(pivot, "BrakeDisc_" + id),
                        cls + " brake discs " + id);
                    Assert.AreEqual(1, CountNamed(carrier, "Caliper_"),
                        cls + " caliper " + id);
                }
            }
        }

        [Test]
        public void Body_Has_Mirrors_Fin_And_Finished_Exhausts()
        {
            foreach (var cls in AllClasses)
            {
                var root = BuildStyle(cls);
                var tilt = root.transform.Find("BodyTilt");
                Assert.IsNotNull(tilt.Find("MirrorL"), cls + " mirror L");
                Assert.IsNotNull(tilt.Find("MirrorR"), cls + " mirror R");
                Assert.IsNotNull(tilt.Find("MirrorGlassL"), cls + " mirror glass L");
                Assert.IsNotNull(tilt.Find("AntennaFin"), cls + " shark fin");
                // Every pipe gets a chrome tip + dark bore (EVs: no pipes).
                var spec = CarModelBuilder.SpecFor(cls);
                foreach (Transform child in tilt)
                {
                    if (!child.name.StartsWith("Exhaust")) continue;
                    Assert.IsNotNull(child.Find(child.name + "_Tip"), cls + " tip");
                    Assert.IsNotNull(child.Find(child.name + "_Bore"), cls + " bore");
                }
                if (spec.FrontSplitter)
                {
                    Assert.IsNotNull(tilt.Find("CanardL"), cls + " canard L");
                    Assert.IsNotNull(tilt.Find("CanardR"), cls + " canard R");
                }
            }
        }

        [Test]
        public void Every_Style_Has_Core_Parts()
        {
            foreach (var cls in AllClasses)
            {
                var root = BuildStyle(cls);
                var tilt = root.transform.Find("BodyTilt");
                Assert.IsNotNull(tilt.Find("Body"), cls + " body");
                Assert.IsNotNull(tilt.Find("Glass"), cls + " glass");
                Assert.IsNotNull(tilt.Find("BrakeLight"), cls + " brakelight");
                Assert.IsNotNull(tilt.Find("HeadlightL"), cls + " headlight L");
                Assert.IsNotNull(tilt.Find("HeadlightR"), cls + " headlight R");
                Assert.IsNotNull(root.transform.Find("Underglow"), cls + " underglow");
                foreach (string id in new[] { "FL", "FR", "RL", "RR" })
                {
                    Assert.IsNotNull(root.transform.Find("Carrier_" + id), cls + " carrier " + id);
                    Assert.IsNotNull(root.transform.Find("Carrier_" + id + "/Wheel_" + id), cls + " wheel " + id);
                }
            }
        }

        [Test]
        public void Factory_Car_Per_Class_Is_Drive_Ready()
        {
            foreach (var cls in AllClasses)
            {
                var data = ScriptableObject.CreateInstance<VehicleData>();
                _assets.Add(data);
                data.Class = cls;
                var carGo = CarFactory.BuildCar(data, false);
                _trash.Add(carGo);
                foreach (var filter in carGo.GetComponentsInChildren<MeshFilter>())
                {
                    var shared = filter.sharedMesh;
                    if (shared != null && !_meshes.Contains(shared) && shared.name.StartsWith("APEX_"))
                        _meshes.Add(shared);
                }

                var car = carGo.GetComponent<VehicleController>();
                Assert.IsNotNull(car, cls + " controller");
                var rb = carGo.GetComponent<Rigidbody>();
                Assert.IsNotNull(rb, cls + " rigidbody");
                Assert.AreEqual(data.MassKg, rb.mass, 0.01f, cls + " mass");
                foreach (string id in new[] { "FL", "FR", "RL", "RR" })
                    Assert.IsNotNull(carGo.transform.Find("Carrier_" + id + "/Wheel_" + id), cls + " bound wheel " + id);

                var spec = CarModelBuilder.SpecFor(cls);
                var col = carGo.GetComponent<BoxCollider>();
                Assert.IsNotNull(col, cls + " collider");
                Assert.AreEqual(CarModelBuilder.SpecLength(spec), col.size.z, 0.001f, cls + " collider length");
                Assert.AreEqual(CarModelBuilder.SpecWidth(spec), col.size.x, 0.001f, cls + " collider width");
            }
        }
    }
}
