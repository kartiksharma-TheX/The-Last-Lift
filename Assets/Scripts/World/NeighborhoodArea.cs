using UnityEngine;
using LastLift.Core;

namespace LastLift.World
{
    /// <summary>
    /// The Doraemon neighborhood beyond the tower's exit door: Nobita's
    /// two-storey house with his study window over the gully, the general
    /// store with its striped awning, the vacant lot with stacked concrete
    /// pipes, and the fishing lake — real Barramundi fish under flowing
    /// water, reeds, trees, sky dome and the Nobita + Doraemon statues at
    /// the shore. Grass, asphalt, sky, foam, fish and trees all come from
    /// the real texture/model library, not placeholders.
    /// </summary>
    public static class NeighborhoodArea
    {
        public static Transform Root;

        // ── primitive helpers (MeshKit builds a mesh, Spawn places it) ──
        static GameObject Box(Vector3 pos, Vector3 size, Material mat, string name = "nb")
        {
            return MeshKit.Spawn(name, MeshKit.Box(size), mat, Root, pos);
        }

        static GameObject BoxR(Vector3 pos, Vector3 size, Vector3 euler, Material mat, string name)
        {
            return MeshKit.Spawn(name, MeshKit.Box(size), mat, Root, pos, euler);
        }

        static GameObject Quad(Vector3 pos, float w, float d, Material mat, string name)
        {
            return MeshKit.Spawn(name, MeshKit.Plane(w, d), mat, Root, pos,
                                 default, false);
        }

        static GameObject Sph(Vector3 pos, float r, Material mat, string name,
                              Vector3 scale, Vector3 euler)
        {
            var go = MeshKit.Spawn(name, MeshKit.Sphere(r, 14), mat, Root, pos, euler);
            go.transform.localScale = scale;
            return go;
        }

        static GameObject Cyl(Vector3 pos, float r, float h, Material mat, string name,
                              Vector3 euler)
        {
            return MeshKit.Spawn(name, MeshKit.Cylinder(r, h), mat, Root, pos, euler);
        }

        static TextMesh Label(string text, Vector3 pos, Vector3 euler, float charSize, Color color)
        {
            var go = new GameObject("label");
            go.transform.SetParent(Root, false);
            go.transform.position = pos;
            go.transform.eulerAngles = euler;
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.font = LastLift.UI.FontKit.Get();
            tm.fontSize = 90;
            tm.characterSize = charSize;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null && tm.font != null) mr.sharedMaterial = tm.font.material;
            return tm;
        }

        /// <summary>Scale a spawned model so its largest dimension equals target.</summary>
        static void Fit(GameObject go, float targetMax)
        {
            if (go == null) return;
            var r = go.GetComponentInChildren<Renderer>();
            if (r == null) return;
            var s = r.bounds.size;
            float m = Mathf.Max(s.x, Mathf.Max(s.y, s.z));
            if (m < 1e-4f) return;
            float k = targetMax / m;
            go.transform.localScale = new Vector3(k, k, k);
        }

        // ── build ────────────────────────────────────────────────────────
        public static void Build(Transform worldRoot)
        {
            Root = new GameObject("Neighborhood").transform;
            if (worldRoot != null) Root.SetParent(worldRoot, false);

            BuildGround();
            BuildStreet();
            BuildBoundaryWalls();
            BuildHouse();
            BuildVacantLot();
            BuildStore();
            BuildStreetProps();
            BuildLake();
            BuildShoreStatues();
            BuildSkyDome();
            BuildReturnDoor();
            BuildBounds();
        }

        // ── water material (real scrolling current + ripple normal) ─────
        static Material WaterMaterial()
        {
            int n = 256;
            var hgt = new Texture2D(n, n, TextureFormat.RGBA32, false);
            hgt.wrapMode = TextureWrapMode.Repeat;
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float fx = x / (float)n, fy = y / (float)n;
                    float v = Mathf.Sin(fx * 21f) * 0.30f
                            + Mathf.Sin(fy * 17f + 1.3f) * 0.30f
                            + Mathf.Sin((fx + fy) * 33f + 0.7f) * 0.20f
                            + Mathf.Sin((fx - fy) * 47f) * 0.20f;
                    float g = v * 0.5f + 0.5f;
                    px[y * n + x] = new Color(g, g, g, 1f);
                }
            hgt.SetPixels(px);
            hgt.Apply();

            var col = new Texture2D(n, n, TextureFormat.RGBA32, false);
            col.wrapMode = TextureWrapMode.Repeat;
            var cp = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float g = (px[y * n + x].r - 0.5f) * 0.35f;
                    float glint = px[y * n + x].r > 0.86f ? 0.30f : 0f;
                    cp[y * n + x] = new Color(0.14f + g + glint, 0.42f + g * 0.6f + glint,
                                             0.47f + glint, 1f);
                }
            col.SetPixels(cp);
            col.Apply();

            Texture2D normal = TextureKit.NormalFromHeight(hgt, 1.6f);

            var m = new Material(MaterialKit.LitShader);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = 3000;
            m.SetColor("_BaseColor", new Color(0.13f, 0.40f, 0.45f, 0.80f));
            m.SetTexture("_BaseMap", col);
            m.SetTextureScale("_BaseMap", new Vector2(5f, 5f));
            if (normal != null)
            {
                m.SetTexture("_BumpMap", normal);
                m.SetTextureScale("_BumpMap", new Vector2(5f, 5f));
                m.SetFloat("_BumpScale", 1.6f);
                m.EnableKeyword("_NORMALMAP");
            }
            m.SetFloat("_Smoothness", 0.92f);
            m.SetFloat("_Metallic", 0.08f);
            return m;
        }

        // ── ground / street ──────────────────────────────────────────────

        static void BuildGround()
        {
            var grass = PhotoKit.Surface("valleygrass", new Color(0.62f, 0.78f, 0.50f), 0.12f, 0f);
            // four strips around the lake hole (x ±26, z 96..144)
            Quad(new Vector3(0f, 0f, 75.5f), 60f, 41f, grass, "nb_grass_s");
            Quad(new Vector3(0f, 0f, 149.5f), 60f, 11f, grass, "nb_grass_n");
            Quad(new Vector3(-28f, 0f, 120f), 4f, 48f, grass, "nb_grass_w");
            Quad(new Vector3(28f, 0f, 120f), 4f, 48f, grass, "nb_grass_e");
        }

        static void BuildStreet()
        {
            var road = PhotoKit.Surface("asphalt", new Color(0.80f, 0.80f, 0.82f), 0.30f, 0f);
            Quad(new Vector3(0f, 0.012f, 67f), 52f, 7f, road, "nb_road");

            var walk = PhotoKit.Surface("basement_concrete", new Color(0.78f, 0.77f, 0.74f), 0.20f, 0f);
            Quad(new Vector3(0f, 0.02f, 62.2f), 52f, 2.2f, walk, "nb_walk_s");
            Quad(new Vector3(0f, 0.02f, 71.9f), 52f, 2.8f, walk, "nb_walk_n");

            var paint = MaterialKit.Flat("nb_paint", new Color(0.92f, 0.90f, 0.80f), 0.15f);
            for (int x = -24; x <= 24; x += 6)
                Box(new Vector3(x + 1.5f, 0.022f, 67f), new Vector3(2.4f, 0.02f, 0.15f),
                    paint, "nb_dash");
        }

        static void BuildBoundaryWalls()
        {
            var wall = PhotoKit.Surface("basement_concrete", new Color(0.70f, 0.69f, 0.65f), 0.22f, 0f);
            // wall along the north sidewalk: gate gap x −11.4..−8.6 (house),
            // opening x −4.5..2.5 (vacant lot)
            Box(new Vector3(-18.7f, 0.75f, 73.45f), new Vector3(14.6f, 1.5f, 0.30f), wall, "nb_bw1");
            Box(new Vector3(-6.55f, 0.75f, 73.45f), new Vector3(4.1f, 1.5f, 0.30f), wall, "nb_bw2");
            Box(new Vector3(14.25f, 0.75f, 73.45f), new Vector3(23.5f, 1.5f, 0.30f), wall, "nb_bw3");
        }

        // ── Nobita's house ───────────────────────────────────────────────

        static void BuildHouse()
        {
            var plaster = PhotoKit.Surface("plaster_wall", new Color(0.95f, 0.92f, 0.84f), 0.18f, 0f);
            var roofMat = MaterialKit.Flat("nb_roof", new Color(0.24f, 0.27f, 0.33f), 0.35f);
            var frame = MaterialKit.Flat("nb_frame", new Color(0.26f, 0.17f, 0.10f), 0.25f);
            var glass = MaterialKit.Glass();
            var doorMat = PhotoKit.Surface("wood_door", new Color(0.85f, 0.80f, 0.72f), 0.30f, 0f);
            var yardWall = PhotoKit.Surface("basement_concrete", new Color(0.76f, 0.74f, 0.70f), 0.20f, 0f);

            // yard side walls (the block-wall gate is the front entrance)
            Box(new Vector3(-13.1f, 0.45f, 74.8f), new Vector3(0.25f, 0.9f, 2.4f), yardWall, "nb_yw1");
            Box(new Vector3(-6.9f, 0.45f, 74.8f), new Vector3(0.25f, 0.9f, 2.4f), yardWall, "nb_yw2");

            // bodies
            Box(new Vector3(-10f, 1.35f, 79.75f), new Vector3(6f, 2.7f, 7.5f), plaster, "nb_h1");
            Box(new Vector3(-10f, 3.90f, 79.75f), new Vector3(5.6f, 2.4f, 7.1f), plaster, "nb_h2");

            // gable roof, front gable over the street
            BoxR(new Vector3(-10f, 5.72f, 77.80f), new Vector3(6.8f, 0.16f, 4.2f),
                 new Vector3(-19f, 0f, 0f), roofMat, "nb_roof1");
            BoxR(new Vector3(-10f, 5.72f, 81.70f), new Vector3(6.8f, 0.16f, 4.2f),
                 new Vector3(19f, 0f, 0f), roofMat, "nb_roof2");
            Box(new Vector3(-10f, 6.45f, 79.75f), new Vector3(6.9f, 0.18f, 0.34f), roofMat, "nb_ridge");

            // front windows — the upper pair is Nobita's study room
            WindowFront(-11.4f, 3.9f, frame, glass);
            WindowFront(-8.6f, 3.9f, frame, glass);
            WindowFront(-11.5f, 1.55f, frame, glass);

            // front door + knob
            Box(new Vector3(-8.5f, 1.10f, 75.99f), new Vector3(1.05f, 2.20f, 0.10f), frame, "nb_dframe");
            Box(new Vector3(-8.5f, 1.05f, 75.94f), new Vector3(0.95f, 2.05f, 0.06f), doorMat, "nb_door");
            Sph(new Vector3(-8.15f, 1.05f, 75.90f), 0.045f,
                MaterialKit.Flat("nb_knob", new Color(0.85f, 0.72f, 0.30f), 0.7f),
                "nb_knob", Vector3.one, Vector3.zero);

            // side window (east face)
            Box(new Vector3(-6.99f, 1.6f, 80f), new Vector3(0.10f, 1.30f, 1.20f), frame, "nb_swf");
            Box(new Vector3(-6.95f, 1.6f, 80f), new Vector3(0.05f, 1.15f, 1.05f), glass, "nb_swg");

            // balcony over the entrance
            Box(new Vector3(-10f, 2.78f, 75.60f), new Vector3(2.6f, 0.12f, 0.95f), plaster, "nb_balc");
            Box(new Vector3(-10f, 3.35f, 75.20f), new Vector3(2.6f, 0.06f, 0.06f), frame, "nb_brail");
            for (int i = -2; i <= 2; i++)
                Box(new Vector3(-10f + i * 0.6f, 3.05f, 75.20f), new Vector3(0.05f, 0.62f, 0.05f),
                    frame, "nb_bbal");

            // nameplate + path
            Box(new Vector3(-9.15f, 1.62f, 75.93f), new Vector3(0.40f, 0.50f, 0.05f),
                MaterialKit.Flat("nb_plate", new Color(0.94f, 0.93f, 0.88f), 0.3f), "nb_plate");
            Label("NOBI", new Vector3(-9.15f, 1.62f, 75.89f), new Vector3(0f, 180f, 0f),
                  0.055f, new Color(0.15f, 0.15f, 0.18f));
            var path = PhotoKit.Surface("basement_concrete", new Color(0.84f, 0.82f, 0.76f), 0.18f, 0f);
            Quad(new Vector3(-8.5f, 0.022f, 74.85f), 1.3f, 2.3f, path, "nb_path");
        }

        static void WindowFront(float x, float y, Material frame, Material glass)
        {
            Box(new Vector3(x, y, 75.99f), new Vector3(1.20f, 1.35f, 0.10f), frame, "nb_wf");
            Box(new Vector3(x, y, 75.93f), new Vector3(1.05f, 1.20f, 0.05f), glass, "nb_wg");
            Box(new Vector3(x, y, 75.90f), new Vector3(0.06f, 1.20f, 0.04f), frame, "nb_wm1");
            Box(new Vector3(x, y, 75.90f), new Vector3(1.05f, 0.06f, 0.04f), frame, "nb_wm2");
        }

        // ── vacant lot + concrete pipes ──────────────────────────────────

        static void BuildVacantLot()
        {
            var dirt = PhotoKit.Surface("asphalt", new Color(0.55f, 0.44f, 0.33f), 0.10f, 0f);
            Quad(new Vector3(-1f, 0.015f, 79f), 6.8f, 10f, dirt, "nb_lot");

            var pipe = PhotoKit.Surface("basement_concrete", new Color(0.80f, 0.79f, 0.75f), 0.28f, 0f);
            Pipe(new Vector3(-2.6f, 0.72f, 77.4f), pipe);
            Pipe(new Vector3(-2.6f, 0.72f, 79.0f), pipe);
            Pipe(new Vector3(-2.6f, 1.99f, 78.2f), pipe);

            for (int i = 0; i < 4; i++)
            {
                var w = GLBLoader.Spawn("grass_bermuda_01", Root,
                    new Vector3(-3.6f + i * 1.7f, 0.01f, 75.5f + (i % 2) * 5.5f),
                    (i * 83f) % 360f, 1f, false);
                Fit(w, 0.45f);
            }
        }

        static void Pipe(Vector3 pos, Material mat)
        {
            // outer concrete cylinder; dark discs set slightly proud of each
            // end make the pipe read as a hollow bore
            Cyl(pos, 0.72f, 2.6f, mat, "nb_pipe", new Vector3(0f, 0f, 90f));
            var bore = MaterialKit.Flat("nb_pipe_in", new Color(0.09f, 0.09f, 0.09f), 0.05f);
            Cyl(pos + new Vector3(1.305f, 0f, 0f), 0.58f, 0.05f, bore,
                "nb_pipe_end1", new Vector3(0f, 0f, 90f));
            Cyl(pos + new Vector3(-1.305f, 0f, 0f), 0.58f, 0.05f, bore,
                "nb_pipe_end2", new Vector3(0f, 0f, 90f));
        }

        // ── general store ────────────────────────────────────────────────

        static void BuildStore()
        {
            var wall = PhotoKit.Surface("plaster_wall", new Color(0.90f, 0.86f, 0.76f), 0.18f, 0f);
            var frame = MaterialKit.Flat("nb_sframe", new Color(0.24f, 0.16f, 0.09f), 0.25f);
            var glass = MaterialKit.Glass();
            var doorMat = PhotoKit.Surface("wood_door", new Color(0.80f, 0.75f, 0.68f), 0.30f, 0f);

            Box(new Vector3(10f, 1.7f, 79f), new Vector3(7f, 3.4f, 6f), wall, "nb_store");

            // display window + door
            Box(new Vector3(8.4f, 1.75f, 76.01f), new Vector3(3.5f, 2.0f, 0.12f), frame, "nb_swf");
            Box(new Vector3(8.4f, 1.75f, 75.94f), new Vector3(3.2f, 1.7f, 0.05f), glass, "nb_swg");
            Box(new Vector3(12.2f, 1.15f, 76.01f), new Vector3(1.30f, 2.30f, 0.12f), frame, "nb_sdf");
            Box(new Vector3(12.2f, 1.10f, 75.95f), new Vector3(1.05f, 2.10f, 0.06f), doorMat, "nb_sd");

            // striped awning sloping over the pavement
            var red = MaterialKit.Flat("nb_awn_red", new Color(0.78f, 0.16f, 0.13f), 0.30f);
            var cream = MaterialKit.Flat("nb_awn_cream", new Color(0.95f, 0.93f, 0.87f), 0.30f);
            for (int i = 0; i < 4; i++)
                BoxR(new Vector3(7.0f + i * 1.75f, 2.90f, 75.45f),
                     new Vector3(1.75f, 0.08f, 1.40f), new Vector3(-14f, 0f, 0f),
                     i % 2 == 0 ? red : cream, "nb_awn");

            // sign
            Box(new Vector3(10f, 3.95f, 75.92f), new Vector3(5.4f, 0.9f, 0.15f),
                MaterialKit.Flat("nb_sign", new Color(0.13f, 0.28f, 0.16f), 0.30f), "nb_signboard");
            Label("GENERAL STORE", new Vector3(10f, 3.95f, 75.82f), new Vector3(0f, 180f, 0f),
                  0.085f, new Color(0.96f, 0.95f, 0.90f));

            // produce stand + crates
            Box(new Vector3(9.6f, 0.45f, 75.15f), new Vector3(1.7f, 0.9f, 0.9f),
                MaterialKit.Flat("nb_stand", new Color(0.52f, 0.38f, 0.22f), 0.20f), "nb_stand");
            Box(new Vector3(7.7f, 0.30f, 75.30f), new Vector3(0.65f, 0.6f, 0.65f),
                MaterialKit.Flat("nb_crate1", new Color(0.62f, 0.48f, 0.30f), 0.20f), "nb_crate1");
            Box(new Vector3(8.35f, 0.26f, 75.45f), new Vector3(0.55f, 0.52f, 0.55f),
                MaterialKit.Flat("nb_crate2", new Color(0.58f, 0.44f, 0.27f), 0.20f), "nb_crate2");

            // fruit (oranges + banana bunch when the model is available)
            var orange = MaterialKit.Flat("nb_orange", new Color(0.95f, 0.55f, 0.10f), 0.35f);
            for (int i = 0; i < 6; i++)
                Sph(new Vector3(9.2f + (i % 3) * 0.22f, 0.96f, 74.95f + (i / 3) * 0.24f),
                    0.075f, orange, "nb_orange", Vector3.one, Vector3.zero);
            var bananas = GLBLoader.Spawn("bananas", Root,
                new Vector3(10.1f, 0.92f, 75.10f), 20f, 1f, false);
            Fit(bananas, 0.55f);
        }

        // ── street furniture ─────────────────────────────────────────────

        static void BuildStreetProps()
        {
            var wood = MaterialKit.Flat("nb_polewood", new Color(0.32f, 0.24f, 0.16f), 0.15f);
            var metal = MaterialKit.Flat("nb_metal", new Color(0.35f, 0.36f, 0.38f), 0.55f);
            var glow = MaterialKit.Emissive("nb_lampglow", new Color(1.0f, 0.85f, 0.55f));

            float[] px = { -19.5f, 4f, 18.5f };
            foreach (var x in px)
            {
                Cyl(new Vector3(x, 3.2f, 72.4f), 0.13f, 6.4f, wood, "nb_pole", Vector3.zero);
                Box(new Vector3(x, 5.9f, 72.4f), new Vector3(2.0f, 0.14f, 0.14f), wood, "nb_cross");
                Box(new Vector3(x, 5.5f, 72.4f), new Vector3(1.6f, 0.12f, 0.12f), wood, "nb_cross2");
                for (int i = -1; i <= 1; i++)
                    Cyl(new Vector3(x + i * 0.75f, 6.05f, 72.4f), 0.05f, 0.14f,
                        metal, "nb_ins", Vector3.zero);
            }

            Lamp(-14.5f, glow, metal);
            Lamp(15.5f, glow, metal);
        }

        static void Lamp(float x, Material glow, Material poleMat)
        {
            Cyl(new Vector3(x, 2.4f, 71.3f), 0.08f, 4.8f, poleMat, "nb_lamp", Vector3.zero);
            BoxR(new Vector3(x + 0.45f, 4.78f, 71.0f), new Vector3(1.0f, 0.07f, 0.07f),
                 new Vector3(0f, 25f, -8f), poleMat, "nb_lamparm");
            Box(new Vector3(x + 0.9f, 4.62f, 70.75f), new Vector3(0.5f, 0.14f, 0.3f),
                glow, "nb_lamphead");

            var go = new GameObject("nb_lamp_light");
            go.transform.SetParent(Root, false);
            go.transform.position = new Vector3(x + 0.9f, 4.5f, 70.75f);
            var li = go.AddComponent<Light>();
            li.type = LightType.Point;
            li.color = new Color(1.0f, 0.82f, 0.55f);
            li.intensity = 0.75f;
            li.range = 11f;
            li.shadows = LightShadows.None;
        }

        // ── the lake ─────────────────────────────────────────────────────

        static void BuildLake()
        {
            var soil = PhotoKit.Surface("asphalt", new Color(0.45f, 0.35f, 0.26f), 0.08f, 0f);
            // banks around the basin (hole x ±26, z 96..144, water y −0.34)
            Box(new Vector3(0f, -0.22f, 96.0f), new Vector3(52.5f, 0.5f, 0.55f), soil, "nb_bankN");
            Box(new Vector3(0f, -0.22f, 144.0f), new Vector3(52.5f, 0.5f, 0.55f), soil, "nb_bankS");
            Box(new Vector3(-26.0f, -0.22f, 120f), new Vector3(0.55f, 0.5f, 47.6f), soil, "nb_bankW");
            Box(new Vector3(26.0f, -0.22f, 120f), new Vector3(0.55f, 0.5f, 47.6f), soil, "nb_bankE");

            // basin bed — visible through the water, reads as depth
            Box(new Vector3(0f, -0.55f, 120f), new Vector3(51.5f, 0.1f, 47.5f),
                MaterialKit.Flat("nb_bed", new Color(0.13f, 0.12f, 0.10f), 0.05f), "nb_bed");

            // flowing water
            var water = MeshKit.Spawn("nb_water", MeshKit.Plane(51f, 47f), WaterMaterial(),
                                      Root, new Vector3(0f, -0.34f, 120f), default, false);
            water.AddComponent<LakeWater>();

            // foam line hugging the banks
            var foam = new Material(MaterialKit.LitShader);
            foam.SetFloat("_Surface", 1f);
            foam.SetFloat("_Blend", 0f);
            foam.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            foam.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            foam.SetFloat("_ZWrite", 0f);
            foam.SetFloat("_Cull", 0f);
            foam.SetOverrideTag("RenderType", "Transparent");
            foam.renderQueue = 3001;
            foam.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0.55f));
            var foamTex = Resources.Load<Texture2D>("Textures/water_foam");
            if (foamTex != null) foam.SetTexture("_BaseMap", foamTex);
            foam.SetFloat("_Smoothness", 0.9f);
            Foil(new Vector3(0f, -0.325f, 96.7f), 51f, 1.1f, foam, "nb_foamN");
            Foil(new Vector3(0f, -0.325f, 143.3f), 51f, 1.1f, foam, "nb_foamS");
            Foil(new Vector3(-25.3f, -0.325f, 120f), 1.1f, 46f, foam, "nb_foamW");
            Foil(new Vector3(25.3f, -0.325f, 120f), 1.1f, 46f, foam, "nb_foamE");

            // reeds at the water's edge
            for (int i = 0; i < 14; i++)
            {
                Vector3 p = i < 9
                    ? new Vector3(-22f + i * 5.2f, -0.14f, 97.2f + (i % 3) * 0.5f)
                    : new Vector3((i % 2 == 0 ? -1f : 1f) * (24.6f - (i - 9)), -0.14f,
                                  104f + (i - 9) * 8.5f);
                var r = GLBLoader.Spawn("grass_medium_01", Root, p, (i * 61f) % 360f, 1f, false);
                Fit(r, 1.0f);
            }

            // lawn tufts + bushes + trees around the water
            Vector3[] tufts =
            {
                new Vector3(-18f, 0f, 88f), new Vector3(18f, 0f, 89f),
                new Vector3(-22f, 0f, 93f), new Vector3(22f, 0f, 93.5f),
                new Vector3(-7f, 0f, 86f), new Vector3(14f, 0f, 86.5f),
                new Vector3(-15f, 0f, 148f), new Vector3(10f, 0f, 147f)
            };
            foreach (var p in tufts)
            {
                var t = GLBLoader.Spawn("grass_bermuda_01", Root, p, Random.Range(0f, 360f), 1f, false);
                Fit(t, 0.6f);
            }

            Vector3[] bushes =
            {
                new Vector3(-16f, 0f, 84.6f), new Vector3(16.5f, 0f, 84.2f),
                new Vector3(-24f, 0f, 97.5f), new Vector3(24f, 0f, 98f),
                new Vector3(-24f, 0f, 139f), new Vector3(24f, 0f, 137f)
            };
            foreach (var p in bushes)
            {
                var b = GLBLoader.Spawn("wild_rooibos_bush", Root, p, Random.Range(0f, 360f), 1f, false);
                Fit(b, 1.15f);
            }

            string[] trees = { "tree1", "tree2", "tree3" };
            Vector3[] treePos =
            {
                new Vector3(-20f, 0f, 86f), new Vector3(20f, 0f, 86.5f),
                new Vector3(-25f, 0f, 106f), new Vector3(25f, 0f, 112f),
                new Vector3(-22f, 0f, 138f), new Vector3(22f, 0f, 140f)
            };
            for (int i = 0; i < treePos.Length; i++)
            {
                var t = GLBLoader.Spawn(trees[i % trees.Length], Root, treePos[i],
                                        Random.Range(0f, 360f), 1f, false);
                Fit(t, 4.8f);
            }

            // shore rocks
            var rockMat = MaterialKit.Flat("nb_rock", new Color(0.44f, 0.43f, 0.41f), 0.10f);
            Vector3[] rocks =
            {
                new Vector3(-12f, 0f, 96.6f), new Vector3(9f, 0f, 96.4f),
                new Vector3(20f, 0f, 97.1f), new Vector3(-20f, 0f, 143.4f),
                new Vector3(14f, 0f, 143.8f), new Vector3(-25.4f, 0f, 118f),
                new Vector3(25.4f, 0f, 127f)
            };
            for (int i = 0; i < rocks.Length; i++)
                Sph(rocks[i] + new Vector3(0f, 0.05f, 0f), 0.45f + (i % 3) * 0.15f,
                    rockMat, "nb_rock", new Vector3(1.2f, 0.6f, 1f),
                    new Vector3(0f, i * 47f, 0f));

            BuildFish();
        }

        static void Foil(Vector3 pos, float w, float d, Material mat, string name)
        {
            MeshKit.Spawn(name, MeshKit.Plane(w, d), mat, Root, pos, default, false);
        }

        static void BuildFish()
        {
            Color[] tints =
            {
                new Color(1.00f, 1.00f, 1.00f), new Color(1.00f, 0.88f, 0.74f),
                new Color(0.82f, 0.90f, 1.00f), new Color(1.00f, 0.80f, 0.62f),
                new Color(0.90f, 0.94f, 0.98f), new Color(1.00f, 0.92f, 0.80f),
                new Color(0.78f, 0.86f, 0.94f), new Color(0.96f, 0.84f, 0.70f)
            };
            for (int i = 0; i < 8; i++)
            {
                float cx = -16f + (i % 4) * 10.5f + Random.Range(-2f, 2f);
                float cz = 105f + (i / 4) * 20f + Random.Range(-4f, 4f);
                var go = GLBLoader.Spawn("BarramundiFish", Root,
                    new Vector3(cx, -0.62f, cz), Random.Range(0f, 360f), 1f, false);
                if (go == null) continue;
                Fit(go, 0.62f + (i % 3) * 0.12f);
                go.transform.position = new Vector3(cx, -0.62f, cz);

                // per-fish tint so the school isn't a clone army
                foreach (var rend in go.GetComponentsInChildren<Renderer>())
                {
                    foreach (var sm in rend.sharedMaterials)
                    {
                        if (sm == null) continue;
                        var inst = UnityEngine.Object.Instantiate(sm);
                        if (inst.HasProperty("_BaseColor"))
                            inst.SetColor("_BaseColor", inst.GetColor("_BaseColor") * tints[i]);
                        rend.material = inst;
                    }
                }

                var fish = go.AddComponent<LakeFish>();
                fish.Center = new Vector3(cx, -0.62f, cz);
                fish.Radius = 3.5f + (i % 4) * 1.3f;
                fish.Speed = 0.28f + (i % 3) * 0.09f;
                fish.Phase = i * 0.83f;
                fish.BobAmp = 0.10f;
            }
        }

        // ── statues, sky, doors, bounds ──────────────────────────────────

        static void BuildShoreStatues()
        {
            // Nobita + Doraemon at the lake shore, looking out over the water
            CharacterStatues.SpawnPair(Root, new Vector3(0f, 0f, 94.4f), 180f);
        }

        static void BuildSkyDome()
        {
            var sky = Resources.Load<Texture2D>("Textures/sky_day");
            if (sky == null) return;
            var m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            m.SetTexture("_BaseMap", sky);
            m.SetFloat("_Cull", 0f);
            MeshKit.Spawn("nb_sky", MeshKit.Sphere(110f, 40), m, Root,
                          new Vector3(0f, 4f, 95f), default, false)
                .GetComponent<MeshRenderer>().receiveShadows = false;
        }

        static void BuildReturnDoor()
        {
            // visible door on the south edge warps back into the landing
            var wood = PhotoKit.Surface("wood_door", new Color(0.80f, 0.76f, 0.70f), 0.30f, 0f);
            var frame = MaterialKit.Flat("nb_rframe", new Color(0.26f, 0.18f, 0.11f), 0.25f);
            Box(new Vector3(-0.68f, 1.15f, 60.6f), new Vector3(0.16f, 2.30f, 0.34f), frame, "nb_rpost1");
            Box(new Vector3(0.68f, 1.15f, 60.6f), new Vector3(0.16f, 2.30f, 0.34f), frame, "nb_rpost2");
            Box(new Vector3(0f, 2.40f, 60.6f), new Vector3(1.52f, 0.20f, 0.34f), frame, "nb_rlintel");
            Box(new Vector3(0f, 1.10f, 60.62f), new Vector3(1.10f, 2.15f, 0.10f), wood, "nb_rdoor");
            Box(new Vector3(0f, 2.70f, 60.6f), new Vector3(1.0f, 0.34f, 0.10f),
                MaterialKit.Emissive("nb_rexit", new Color(0.2f, 0.9f, 0.4f)), "nb_rexit");
            Label("E-07", new Vector3(0f, 2.70f, 60.53f), Vector3.zero, 0.075f,
                  new Color(0.05f, 0.20f, 0.08f));

            WarpDoor.Spawn(Root, new Vector3(0f, 1.0f, 60.6f), new Vector3(1.3f, 2.3f, 0.4f),
                           new Vector3(0f, 0.08f, 3.0f), 0f, "back_to_landing");
        }

        static void BuildBounds()
        {
            Wall(new Vector3(0f, 4f, 154.8f), new Vector3(62f, 8f, 0.4f));
            Wall(new Vector3(0f, 4f, 55.2f), new Vector3(62f, 8f, 0.4f));
            Wall(new Vector3(29.8f, 4f, 105f), new Vector3(0.4f, 8f, 100f));
            Wall(new Vector3(-29.8f, 4f, 105f), new Vector3(0.4f, 8f, 100f));
        }

        static void Wall(Vector3 pos, Vector3 size)
        {
            var go = new GameObject("nb_wall");
            go.transform.SetParent(Root, false);
            go.transform.position = pos;
            var c = go.AddComponent<BoxCollider>();
            c.size = size;
        }
    }
}
