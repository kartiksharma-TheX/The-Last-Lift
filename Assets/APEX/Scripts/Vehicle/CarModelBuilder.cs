using UnityEngine;

namespace Apex.Vehicle
{
    /// <summary>
    /// One loft cross-section (a quad ring): rear-to-front stations are
    /// skinned into the body/cabin meshes. All values in metres, Z+ forward.
    /// </summary>
    public struct LoftStation
    {
        public float Z;
        public float YBot;
        public float YTop;
        public float HalfBot;
        public float HalfTop;

        public LoftStation(float z, float yBot, float yTop, float halfBot, float halfTop)
        {
            Z = z; YBot = yBot; YTop = yTop; HalfBot = halfBot; HalfTop = halfTop;
        }
    }

    public enum SpoilerKind { None, Lip, Wing }

    /// <summary>Full visual recipe for one original APEX body style.</summary>
    public struct BodySpec
    {
        public string StyleName;
        public LoftStation[] Body;
        public LoftStation[] Glass;
        public float WheelZFront;
        public float WheelZRear;
        public float TrackHalf;
        public float WheelRadius;
        public float WheelWidth;
        public SpoilerKind Spoiler;
        public bool RoundHeadlights;
        public int ExhaustCount;
        public bool CenterExhaust;
        public bool LedSignature;
        public bool FrontSplitter;
        public bool ChromeBumpers;
        public Color Paint;
    }

    /// <summary>
    /// Original APEX vehicle art, generated in code: each vehicle class gets
    /// a distinct lofted body + cabin, trim, lights and aero. No external
    /// meshes, no licence baggage — every vertex below is ours (#8).
    /// Part names follow the CustomizationManager convention (Body, Glass,
    /// Wheel_*, Rim_*, Spoiler_stock, Underglow, BrakeLight).
    /// </summary>
    public static class CarModelBuilder
    {
        public struct BuiltCar
        {
            public Renderer BrakeLight;
            public Renderer Underglow;
            public Transform[] WheelPivots;
        }

        public struct Mats
        {
            public Material Paint;
            public Material Glass;
            public Material Trim;
            public Material Tyre;
            public Material Rim;
            public Material Headlight;
            public Material Taillight;
            public Material Underglow;
            public Material LedRed;
            public Material Caliper;
        }

        // ---------------- specs: 8 classes, 8 silhouettes ----------------

        public static BodySpec SpecFor(VehicleClass cls)
        {
            switch (cls)
            {
                case VehicleClass.Tuned: return TunedSpec();
                case VehicleClass.Super: return SuperSpec();
                case VehicleClass.Electric: return ElectricSpec();
                case VehicleClass.Hyper: return HyperSpec();
                case VehicleClass.Track: return TrackSpec();
                case VehicleClass.Concept: return ConceptSpec();
                case VehicleClass.Classic: return ClassicSpec();
                default: return StreetSpec();
            }
        }

        private static BodySpec BaseSpec(string name, Color paint)
        {
            return new BodySpec
            {
                StyleName = name,
                WheelZFront = 1.45f,
                WheelZRear = -1.45f,
                TrackHalf = 0.88f,
                WheelRadius = 0.34f,
                WheelWidth = 0.30f,
                Spoiler = SpoilerKind.Lip,
                ExhaustCount = 2,
                Paint = paint,
            };
        }

        private static BodySpec StreetSpec() // Apex Swift S: friendly starter coupe.
        {
            var s = BaseSpec("Street Coupe", new Color(0.60f, 0.05f, 0.06f));
            s.Body = new[]
            {
                new LoftStation(-2.20f, 0.30f, 0.78f, 0.90f, 0.82f),
                new LoftStation(-1.60f, 0.20f, 0.82f, 0.93f, 0.84f),
                new LoftStation(-0.90f, 0.18f, 0.86f, 0.93f, 0.82f),
                new LoftStation(0.20f, 0.18f, 0.88f, 0.92f, 0.80f),
                new LoftStation(1.10f, 0.20f, 0.78f, 0.90f, 0.78f),
                new LoftStation(1.80f, 0.24f, 0.62f, 0.86f, 0.74f),
                new LoftStation(2.20f, 0.30f, 0.52f, 0.80f, 0.68f),
            };
            s.Glass = new[]
            {
                new LoftStation(-1.70f, 0.80f, 0.95f, 0.76f, 0.60f),
                new LoftStation(-1.10f, 0.82f, 1.22f, 0.78f, 0.62f),
                new LoftStation(-0.20f, 0.84f, 1.30f, 0.80f, 0.64f),
                new LoftStation(0.50f, 0.82f, 1.24f, 0.78f, 0.62f),
                new LoftStation(0.95f, 0.78f, 0.98f, 0.72f, 0.58f),
            };
            return s;
        }

        private static BodySpec TunedSpec() // Kaze R-Tune: long-hood drift coupe, big wing.
        {
            var s = BaseSpec("Drift Coupe", new Color(0.85f, 0.30f, 0.02f));
            s.Body = new[]
            {
                new LoftStation(-2.20f, 0.32f, 0.74f, 0.88f, 0.80f),
                new LoftStation(-1.40f, 0.20f, 0.80f, 0.92f, 0.82f),
                new LoftStation(-0.50f, 0.18f, 0.86f, 0.93f, 0.80f),
                new LoftStation(0.50f, 0.18f, 0.84f, 0.92f, 0.80f),
                new LoftStation(1.30f, 0.22f, 0.70f, 0.88f, 0.76f),
                new LoftStation(1.90f, 0.26f, 0.58f, 0.84f, 0.72f),
                new LoftStation(2.20f, 0.32f, 0.50f, 0.78f, 0.66f),
            };
            s.Glass = new[]
            {
                new LoftStation(-1.50f, 0.78f, 1.02f, 0.76f, 0.60f),
                new LoftStation(-0.80f, 0.82f, 1.28f, 0.80f, 0.64f),
                new LoftStation(0.00f, 0.82f, 1.26f, 0.78f, 0.62f),
                new LoftStation(0.75f, 0.78f, 0.94f, 0.72f, 0.58f),
            };
            s.Spoiler = SpoilerKind.Wing;
            s.RoundHeadlights = true;
            return s;
        }

        private static BodySpec SuperSpec() // Veltro GTS: cab-forward mid-engine hero.
        {
            var s = BaseSpec("Mid-Engine Super", new Color(0.05f, 0.25f, 0.70f));
            s.Body = new[]
            {
                new LoftStation(-2.25f, 0.34f, 0.72f, 0.94f, 0.84f),
                new LoftStation(-1.50f, 0.20f, 0.80f, 0.97f, 0.86f),
                new LoftStation(-0.60f, 0.18f, 0.84f, 0.95f, 0.82f),
                new LoftStation(0.40f, 0.18f, 0.80f, 0.92f, 0.80f),
                new LoftStation(1.20f, 0.22f, 0.66f, 0.88f, 0.76f),
                new LoftStation(1.80f, 0.26f, 0.54f, 0.84f, 0.70f),
                new LoftStation(2.25f, 0.34f, 0.46f, 0.76f, 0.62f),
            };
            s.Glass = new[]
            {
                new LoftStation(-1.20f, 0.78f, 1.02f, 0.78f, 0.62f),
                new LoftStation(-0.40f, 0.82f, 1.22f, 0.80f, 0.64f),
                new LoftStation(0.40f, 0.80f, 1.18f, 0.78f, 0.62f),
                new LoftStation(1.00f, 0.74f, 0.88f, 0.72f, 0.58f),
            };
            s.CenterExhaust = true;
            return s;
        }

        private static BodySpec ElectricSpec() // Magnate S Volt: tall aero sedan, no exhausts.
        {
            var s = BaseSpec("Electric Sedan", new Color(0.75f, 0.80f, 0.85f));
            s.Body = new[]
            {
                new LoftStation(-2.40f, 0.32f, 0.82f, 0.90f, 0.82f),
                new LoftStation(-1.70f, 0.20f, 0.88f, 0.93f, 0.84f),
                new LoftStation(-0.80f, 0.18f, 0.92f, 0.94f, 0.84f),
                new LoftStation(0.40f, 0.18f, 0.92f, 0.94f, 0.84f),
                new LoftStation(1.40f, 0.22f, 0.82f, 0.90f, 0.80f),
                new LoftStation(2.00f, 0.26f, 0.68f, 0.86f, 0.74f),
                new LoftStation(2.40f, 0.34f, 0.58f, 0.80f, 0.68f),
            };
            s.Glass = new[]
            {
                new LoftStation(-1.70f, 0.86f, 1.18f, 0.80f, 0.64f),
                new LoftStation(-0.70f, 0.90f, 1.36f, 0.82f, 0.66f),
                new LoftStation(0.45f, 0.90f, 1.34f, 0.82f, 0.66f),
                new LoftStation(1.20f, 0.82f, 1.00f, 0.76f, 0.60f),
            };
            s.WheelZFront = 1.60f;
            s.WheelZRear = -1.60f;
            s.Spoiler = SpoilerKind.None;
            s.ExhaustCount = 0;
            return s;
        }

        private static BodySpec HyperSpec() // NOIR ECLIPSE: flagship. Black, LED, carbon wing.
        {
            var s = BaseSpec("NOIR ECLIPSE Hyper", new Color(0.03f, 0.03f, 0.045f));
            s.Body = new[]
            {
                new LoftStation(-2.30f, 0.36f, 0.66f, 0.98f, 0.86f),
                new LoftStation(-1.50f, 0.16f, 0.76f, 1.00f, 0.88f),
                new LoftStation(-0.60f, 0.14f, 0.80f, 0.98f, 0.84f),
                new LoftStation(0.40f, 0.14f, 0.76f, 0.94f, 0.82f),
                new LoftStation(1.20f, 0.18f, 0.60f, 0.90f, 0.78f),
                new LoftStation(1.80f, 0.22f, 0.48f, 0.86f, 0.72f),
                new LoftStation(2.30f, 0.30f, 0.42f, 0.78f, 0.64f),
            };
            s.Glass = new[]
            {
                new LoftStation(-1.20f, 0.72f, 0.96f, 0.76f, 0.58f),
                new LoftStation(-0.40f, 0.78f, 1.12f, 0.78f, 0.60f),
                new LoftStation(0.40f, 0.76f, 1.04f, 0.74f, 0.56f),
                new LoftStation(0.95f, 0.68f, 0.80f, 0.70f, 0.54f),
            };
            s.WheelZFront = 1.50f;
            s.WheelZRear = -1.50f;
            s.TrackHalf = 0.92f;
            s.WheelRadius = 0.35f;
            s.Spoiler = SpoilerKind.Wing;
            s.CenterExhaust = true;
            s.LedSignature = true;
            return s;
        }

        private static BodySpec TrackSpec() // Circuit Falke R: splitter, huge wing, quads.
        {
            var s = BaseSpec("Track Racer", new Color(0.85f, 0.85f, 0.87f));
            s.Body = new[]
            {
                new LoftStation(-2.25f, 0.34f, 0.70f, 0.96f, 0.86f),
                new LoftStation(-1.50f, 0.18f, 0.78f, 0.98f, 0.86f),
                new LoftStation(-0.60f, 0.16f, 0.82f, 0.96f, 0.84f),
                new LoftStation(0.40f, 0.16f, 0.80f, 0.94f, 0.82f),
                new LoftStation(1.20f, 0.20f, 0.64f, 0.90f, 0.78f),
                new LoftStation(1.80f, 0.24f, 0.52f, 0.86f, 0.72f),
                new LoftStation(2.25f, 0.28f, 0.48f, 0.82f, 0.68f),
            };
            s.Glass = new[]
            {
                new LoftStation(-1.20f, 0.74f, 0.98f, 0.78f, 0.60f),
                new LoftStation(-0.40f, 0.80f, 1.18f, 0.80f, 0.62f),
                new LoftStation(0.40f, 0.78f, 1.10f, 0.76f, 0.58f),
                new LoftStation(0.95f, 0.70f, 0.84f, 0.72f, 0.56f),
            };
            s.TrackHalf = 0.92f;
            s.Spoiler = SpoilerKind.Wing;
            s.ExhaustCount = 4;
            s.FrontSplitter = true;
            return s;
        }

        private static BodySpec ConceptSpec() // Mirage X: wedge with glass canopy.
        {
            var s = BaseSpec("Concept Wedge", new Color(0.30f, 0.10f, 0.50f));
            s.Body = new[]
            {
                new LoftStation(-2.35f, 0.36f, 0.62f, 0.92f, 0.80f),
                new LoftStation(-1.50f, 0.18f, 0.72f, 0.95f, 0.82f),
                new LoftStation(-0.50f, 0.16f, 0.78f, 0.94f, 0.80f),
                new LoftStation(0.50f, 0.16f, 0.72f, 0.92f, 0.78f),
                new LoftStation(1.30f, 0.20f, 0.60f, 0.88f, 0.74f),
                new LoftStation(1.90f, 0.24f, 0.50f, 0.84f, 0.68f),
                new LoftStation(2.35f, 0.32f, 0.42f, 0.76f, 0.60f),
            };
            s.Glass = new[]
            {
                new LoftStation(-1.30f, 0.68f, 1.02f, 0.74f, 0.56f),
                new LoftStation(-0.40f, 0.76f, 1.20f, 0.76f, 0.58f),
                new LoftStation(0.50f, 0.72f, 1.04f, 0.72f, 0.54f),
                new LoftStation(1.05f, 0.62f, 0.74f, 0.68f, 0.52f),
            };
            s.CenterExhaust = true;
            return s;
        }

        private static BodySpec ClassicSpec() // Heritage GT 72: long hood, notchback, chrome.
        {
            var s = BaseSpec("Classic GT", new Color(0.05f, 0.25f, 0.12f));
            s.Body = new[]
            {
                new LoftStation(-2.25f, 0.34f, 0.80f, 0.88f, 0.80f),
                new LoftStation(-1.60f, 0.22f, 0.86f, 0.90f, 0.82f),
                new LoftStation(-0.90f, 0.20f, 0.90f, 0.91f, 0.82f),
                new LoftStation(0.20f, 0.20f, 0.92f, 0.91f, 0.82f),
                new LoftStation(1.10f, 0.24f, 0.84f, 0.88f, 0.80f),
                new LoftStation(1.80f, 0.28f, 0.74f, 0.85f, 0.76f),
                new LoftStation(2.25f, 0.36f, 0.66f, 0.80f, 0.70f),
            };
            s.Glass = new[]
            {
                new LoftStation(-1.40f, 0.84f, 1.18f, 0.78f, 0.66f),
                new LoftStation(-0.60f, 0.88f, 1.34f, 0.80f, 0.68f),
                new LoftStation(0.25f, 0.88f, 1.32f, 0.80f, 0.68f),
                new LoftStation(0.90f, 0.82f, 1.02f, 0.76f, 0.62f),
            };
            s.Spoiler = SpoilerKind.None;
            s.RoundHeadlights = true;
            s.ChromeBumpers = true;
            return s;
        }

        // ---------------- loft mesh ----------------

        /// <summary>
        /// Skins rear-to-front quad-ring stations into a closed mesh.
        /// Per-station verts: 0 BL, 1 TL, 2 TR, 3 BR. All windings outward.
        /// </summary>
        public static Mesh BuildLoft(LoftStation[] stations, string name)
        {
            int n = stations.Length;
            var verts = new Vector3[n * 4];
            var uvs = new Vector2[n * 4];
            for (int i = 0; i < n; i++)
            {
                var st = stations[i];
                int b = i * 4;
                verts[b + 0] = new Vector3(-st.HalfBot, st.YBot, st.Z);
                verts[b + 1] = new Vector3(-st.HalfTop, st.YTop, st.Z);
                verts[b + 2] = new Vector3(st.HalfTop, st.YTop, st.Z);
                verts[b + 3] = new Vector3(st.HalfBot, st.YBot, st.Z);
                float u = n > 1 ? i / (float)(n - 1) : 0f;
                uvs[b + 0] = new Vector2(u, 0f);
                uvs[b + 1] = new Vector2(u, 0.33f);
                uvs[b + 2] = new Vector2(u, 0.66f);
                uvs[b + 3] = new Vector2(u, 1f);
            }

            var tris = new System.Collections.Generic.List<int>((n - 1) * 24 + 12);
            for (int i = 0; i < n - 1; i++)
            {
                int b = i * 4;
                int nx = (i + 1) * 4;
                // Right (+x).
                tris.Add(b + 3); tris.Add(nx + 3); tris.Add(nx + 2);
                tris.Add(b + 3); tris.Add(nx + 2); tris.Add(b + 2);
                // Top (+y).
                tris.Add(b + 1); tris.Add(nx + 1); tris.Add(nx + 2);
                tris.Add(b + 1); tris.Add(nx + 2); tris.Add(b + 2);
                // Left (-x).
                tris.Add(b + 0); tris.Add(nx + 0); tris.Add(nx + 1);
                tris.Add(b + 0); tris.Add(nx + 1); tris.Add(b + 1);
                // Bottom (-y).
                tris.Add(b + 0); tris.Add(nx + 3); tris.Add(nx + 0);
                tris.Add(b + 0); tris.Add(b + 3); tris.Add(nx + 3);
            }
            // Front cap (+z, last station).
            int f = (n - 1) * 4;
            tris.Add(f + 0); tris.Add(f + 3); tris.Add(f + 2);
            tris.Add(f + 0); tris.Add(f + 2); tris.Add(f + 1);
            // Rear cap (-z, first station).
            tris.Add(0); tris.Add(2); tris.Add(3);
            tris.Add(0); tris.Add(1); tris.Add(2);

            var mesh = new Mesh { name = name };
            mesh.SetVertices(new System.Collections.Generic.List<Vector3>(verts));
            mesh.SetUVs(0, new System.Collections.Generic.List<Vector2>(uvs));
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static float SpecLength(BodySpec spec)
        {
            return spec.Body[spec.Body.Length - 1].Z - spec.Body[0].Z;
        }

        public static float SpecWidth(BodySpec spec)
        {
            float w = 0f;
            foreach (var st in spec.Body)
                if (st.HalfBot > w) w = st.HalfBot;
            return w * 2f;
        }

        public static float SpecHeight(BodySpec spec)
        {
            float h = 0f;
            foreach (var st in spec.Body)
                if (st.YTop > h) h = st.YTop;
            foreach (var st in spec.Glass)
                if (st.YTop > h) h = st.YTop;
            return h;
        }

        // ---------------- full car ----------------

        public static BuiltCar Build(Transform root, Transform tilt, BodySpec spec, Mats mats)
        {
            var built = new BuiltCar();
            float zR = spec.Body[0].Z;
            float zF = spec.Body[spec.Body.Length - 1].Z;
            float noseTop = spec.Body[spec.Body.Length - 1].YTop;
            float tailTop = spec.Body[0].YTop;
            float tailWide = spec.Body[0].HalfBot * 2f;

            // Body + cabin lofts.
            AddMesh(tilt, "Body", BuildLoft(spec.Body, "APEX_Body_" + spec.StyleName), mats.Paint);
            AddMesh(tilt, "Glass", BuildLoft(spec.Glass, "APEX_Glass_" + spec.StyleName), mats.Glass);

            // Headlights: round (classic/tuner) or slit (modern).
            float lampY = noseTop - 0.10f;
            float lampX = spec.Body[spec.Body.Length - 1].HalfBot * 0.62f;
            if (spec.RoundHeadlights)
            {
                AddLamp(tilt, "HeadlightL", mats.Headlight, new Vector3(-lampX, lampY, zF + 0.02f), true);
                AddLamp(tilt, "HeadlightR", mats.Headlight, new Vector3(lampX, lampY, zF + 0.02f), true);
            }
            else
            {
                AddBox(tilt, "HeadlightL", mats.Headlight,
                    new Vector3(-lampX, lampY, zF + 0.01f), new Vector3(0.42f, 0.10f, 0.08f));
                AddBox(tilt, "HeadlightR", mats.Headlight,
                    new Vector3(lampX, lampY, zF + 0.01f), new Vector3(0.42f, 0.10f, 0.08f));
            }

            // Full-width taillight bar + flagship red LED signature.
            var tail = AddBox(tilt, "BrakeLight", mats.Taillight,
                new Vector3(0, tailTop - 0.10f, zR - 0.01f), new Vector3(tailWide * 0.86f, 0.10f, 0.08f));
            built.BrakeLight = tail.GetComponent<Renderer>();
            if (spec.LedSignature)
            {
                AddBox(tilt, "LedSignatureF", mats.LedRed,
                    new Vector3(0, lampY - 0.16f, zF + 0.01f), new Vector3(tailWide * 0.70f, 0.05f, 0.06f));
                AddBox(tilt, "LedSignatureR", mats.LedRed,
                    new Vector3(0, tailTop - 0.24f, zR - 0.01f), new Vector3(tailWide * 0.70f, 0.05f, 0.06f));
            }

            // Diffuser + fins.
            AddBox(tilt, "Diffuser", mats.Trim,
                new Vector3(0, 0.24f, zR + 0.05f), new Vector3(tailWide * 0.94f, 0.20f, 0.22f));
            if (spec.LedSignature || spec.Spoiler == SpoilerKind.Wing && spec.FrontSplitter)
            {
                for (int i = -1; i <= 1; i++)
                    AddBox(tilt, "Fin" + i, mats.Trim,
                        new Vector3(i * 0.35f, 0.22f, zR - 0.06f), new Vector3(0.05f, 0.22f, 0.30f));
            }

            // Exhausts (EVs have none).
            float exY = 0.30f;
            if (spec.ExhaustCount == 4)
            {
                float[] xs = { -0.45f, -0.15f, 0.15f, 0.45f };
                for (int i = 0; i < 4; i++)
                    AddPipe(tilt, "Exhaust" + i, mats.Trim, mats.Rim, mats.Tyre,
                        new Vector3(xs[i], exY, zR - 0.05f));
            }
            else if (spec.ExhaustCount == 2)
            {
                float x = spec.CenterExhaust ? 0.18f : tailWide * 0.5f - 0.35f;
                AddPipe(tilt, "ExhaustL", mats.Trim, mats.Rim, mats.Tyre,
                    new Vector3(-x, exY, zR - 0.05f));
                AddPipe(tilt, "ExhaustR", mats.Trim, mats.Rim, mats.Tyre,
                    new Vector3(x, exY, zR - 0.05f));
            }

            // Spoiler anchor always exists (customization variant set Spoiler_*).
            var spoiler = new GameObject("Spoiler_stock").transform;
            spoiler.SetParent(tilt);
            if (spec.Spoiler == SpoilerKind.Lip)
            {
                AddBox(spoiler, "Lip", mats.Paint,
                    new Vector3(0, tailTop + 0.03f, zR + 0.10f), new Vector3(tailWide * 0.80f, 0.06f, 0.30f));
            }
            else if (spec.Spoiler == SpoilerKind.Wing)
            {
                float wingY = tailTop + 0.42f;
                AddBox(spoiler, "Wing", mats.Trim,
                    new Vector3(0, wingY, zR + 0.10f), new Vector3(tailWide * 0.98f, 0.07f, 0.50f));
                AddBox(spoiler, "StrutL", mats.Trim,
                    new Vector3(-tailWide * 0.32f, wingY - 0.22f, zR + 0.10f), new Vector3(0.09f, 0.42f, 0.28f));
                AddBox(spoiler, "StrutR", mats.Trim,
                    new Vector3(tailWide * 0.32f, wingY - 0.22f, zR + 0.10f), new Vector3(0.09f, 0.42f, 0.28f));
            }

            if (spec.FrontSplitter)
            {
                AddBox(tilt, "Splitter", mats.Trim,
                    new Vector3(0, 0.14f, zF + 0.10f), new Vector3(tailWide * 0.96f, 0.08f, 0.45f));
                // Dive-plane canards on the nose corners.
                foreach (float side in new[] { -1f, 1f })
                    AddBox(tilt, side < 0 ? "CanardL" : "CanardR", mats.Trim,
                        new Vector3(side * (tailWide * 0.5f - 0.28f), 0.30f, zF + 0.02f),
                        new Vector3(0.30f, 0.04f, 0.20f), -side * 18f);
            }
            if (spec.ChromeBumpers)
            {
                AddBox(tilt, "BumperF", mats.Rim,
                    new Vector3(0, 0.42f, zF + 0.06f), new Vector3(tailWide * 0.92f, 0.12f, 0.14f));
                AddBox(tilt, "BumperR", mats.Rim,
                    new Vector3(0, 0.42f, zR - 0.06f), new Vector3(tailWide * 0.92f, 0.12f, 0.14f));
            }

            // Mirrors + shark-fin read off the glasshouse stations (#30).
            if (spec.Glass != null && spec.Glass.Length > 0)
            {
                var shield = spec.Glass[spec.Glass.Length - 1];
                float roofY = shield.YTop;
                float roofZ = shield.Z;
                foreach (var g in spec.Glass)
                    if (g.YTop > roofY) { roofY = g.YTop; roofZ = g.Z; }
                foreach (float side in new[] { -1f, 1f })
                {
                    string tag = side < 0 ? "L" : "R";
                    float mx = side * (shield.HalfTop + 0.10f);
                    float my = shield.YBot + 0.18f;
                    float mz = shield.Z - 0.25f;
                    AddBox(tilt, "MirrorStalk" + tag, mats.Trim,
                        new Vector3(side * (shield.HalfTop + 0.02f), my, mz),
                        new Vector3(0.16f, 0.05f, 0.08f));
                    AddBox(tilt, "Mirror" + tag, mats.Paint,
                        new Vector3(mx, my + 0.03f, mz), new Vector3(0.20f, 0.12f, 0.10f));
                    AddBox(tilt, "MirrorGlass" + tag, mats.Glass,
                        new Vector3(mx, my + 0.03f, mz - 0.055f), new Vector3(0.16f, 0.09f, 0.02f));
                }
                AddBox(tilt, "AntennaFin", mats.Glass,
                    new Vector3(0, roofY + 0.09f, roofZ - 0.2f),
                    new Vector3(0.06f, 0.18f, 0.34f));
            }

            // Underglow plane (off by default; effects toggle it).
            var glow = GameObject.CreatePrimitive(PrimitiveType.Plane);
            glow.name = "Underglow";
            glow.transform.SetParent(root);
            glow.transform.localPosition = new Vector3(0, 0.06f, 0);
            glow.transform.localScale = new Vector3(tailWide * 0.11f, 1f, SpecLength(spec) * 0.105f);
            glow.GetComponent<Renderer>().material = mats.Underglow;
            Object.Destroy(glow.GetComponent<Collider>());
            glow.SetActive(false);
            built.Underglow = glow.GetComponent<Renderer>();

            built.WheelPivots = BuildWheels(root, spec, mats);
            return built;
        }

        public static Transform[] BuildWheels(Transform root, BodySpec spec, Mats mats)
        {
            string[] ids = { "FL", "FR", "RL", "RR" };
            Vector3[] pos =
            {
                new Vector3(-spec.TrackHalf, spec.WheelRadius, spec.WheelZFront),
                new Vector3(spec.TrackHalf, spec.WheelRadius, spec.WheelZFront),
                new Vector3(-spec.TrackHalf, spec.WheelRadius, spec.WheelZRear),
                new Vector3(spec.TrackHalf, spec.WheelRadius, spec.WheelZRear),
            };
            var pivots = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                // Carrier steers, pivot spins: brake calipers stay put while
                // discs + spokes rotate, like a real knuckle (#30).
                var carrier = new GameObject("Carrier_" + ids[i]).transform;
                carrier.SetParent(root);
                carrier.localPosition = pos[i];
                var pivot = new GameObject("Wheel_" + ids[i]).transform;
                pivot.SetParent(carrier);
                pivot.localPosition = Vector3.zero;
                float wr = spec.WheelRadius;
                float hw = spec.WheelWidth * 0.5f;
                AddWheelDrum(pivot, "Tyre", mats.Tyre, Vector3.zero, wr, spec.WheelWidth);
                float xFace = hw * 0.72f;
                foreach (float side in new[] { -1f, 1f })
                {
                    string tag = side < 0 ? "L" : "R";
                    // Dark dished face + 5 silver spokes + hub, both sides.
                    AddWheelDrum(pivot, "Rim_" + ids[i] + "_Face" + tag, mats.Trim,
                        new Vector3(side * xFace, 0f, 0f), wr * 0.70f, 0.03f);
                    for (int k = 0; k < 5; k++)
                    {
                        var spoke = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        spoke.name = "Rim_" + ids[i] + "_Spoke" + tag + k;
                        spoke.transform.SetParent(pivot);
                        spoke.transform.localPosition = new Vector3(side * (xFace + 0.025f), 0f, 0f);
                        spoke.transform.localRotation = Quaternion.Euler(k * 72f, 0f, 0f);
                        spoke.transform.localScale = new Vector3(0.05f, wr * 1.24f, 0.09f);
                        spoke.GetComponent<Renderer>().material = mats.Rim;
                        Object.Destroy(spoke.GetComponent<Collider>());
                    }
                    AddWheelDrum(pivot, "Rim_" + ids[i] + "_Hub" + tag, mats.Rim,
                        new Vector3(side * (xFace + 0.03f), 0f, 0f), wr * 0.16f, 0.07f);
                    // Brake disc spins with the wheel, tucked behind the face.
                    AddWheelDrum(pivot, "BrakeDisc_" + ids[i] + tag, mats.Tyre,
                        new Vector3(side * hw * 0.30f, 0f, 0f), wr * 0.45f, 0.05f);
                }
                // Caliper rides the carrier: steers, never spins.
                var cal = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cal.name = "Caliper_" + ids[i];
                cal.transform.SetParent(carrier);
                cal.transform.localPosition = new Vector3(0f, wr * 0.40f, -wr * 0.24f);
                cal.transform.localScale = new Vector3(hw * 1.1f, 0.13f, 0.17f);
                cal.GetComponent<Renderer>().material = mats.Caliper;
                Object.Destroy(cal.GetComponent<Collider>());
                pivots[i] = pivot;
            }
            return pivots;
        }

        /// <summary>Axle-along-X drum (tyre, rim face, hub, brake disc).</summary>
        private static void AddWheelDrum(Transform parent, string name, Material mat,
            Vector3 localPos, float radius, float width)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0, 0, 90f);
            go.transform.localScale = new Vector3(radius * 2f, width, radius * 2f);
            go.GetComponent<Renderer>().material = mat;
            Object.Destroy(go.GetComponent<Collider>());
        }

        // ---------------- parts ----------------

        private static GameObject AddMesh(Transform parent, string name, Mesh mesh, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            var filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.material = mat;
            return go;
        }

        private static GameObject AddBox(Transform parent, string name, Material mat,
            Vector3 pos, Vector3 size, float yawDeg = 0f)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, yawDeg, 0f);
            go.transform.localScale = size;
            go.GetComponent<Renderer>().material = mat;
            Object.Destroy(go.GetComponent<Collider>());
            return go;
        }

        private static void AddLamp(Transform parent, string name, Material mat, Vector3 pos, bool round)
        {
            if (!round)
            {
                AddBox(parent, name, mat, pos, new Vector3(0.42f, 0.10f, 0.08f));
                return;
            }
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(90f, 0, 0);
            go.transform.localScale = new Vector3(0.30f, 0.10f, 0.30f);
            go.GetComponent<Renderer>().material = mat;
            Object.Destroy(go.GetComponent<Collider>());
        }

        private static void AddPipe(Transform parent, string name,
            Material pipeMat, Material tipMat, Material boreMat, Vector3 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.localPosition = pos;
            AddPipeDrum(go.transform, name + "_Pipe", pipeMat, Vector3.zero, 0.10f, 0.22f);
            // Chrome tip ring + dark bore: exhausts read finished, not capped.
            AddPipeDrum(go.transform, name + "_Tip", tipMat, new Vector3(0f, 0f, -0.10f), 0.115f, 0.07f);
            AddPipeDrum(go.transform, name + "_Bore", boreMat, new Vector3(0f, 0f, -0.135f), 0.085f, 0.02f);
        }

        private static void AddPipeDrum(Transform parent, string name, Material mat,
            Vector3 localPos, float radius, float length)
        {
            var drum = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            drum.name = name;
            drum.transform.SetParent(parent);
            drum.transform.localPosition = localPos;
            drum.transform.localRotation = Quaternion.Euler(90f, 0, 0);
            drum.transform.localScale = new Vector3(radius * 2f, length, radius * 2f);
            drum.GetComponent<Renderer>().material = mat;
            Object.Destroy(drum.GetComponent<Collider>());
        }
    }
}
