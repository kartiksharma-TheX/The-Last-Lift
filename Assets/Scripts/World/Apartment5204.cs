using UnityEngine;
using LastLift.Core;
using LastLift.Gameplay;
using LastLift.Player;

namespace LastLift.World
{
    /// <summary>
    /// Apartment 5204 — the abandoned birthday party from Chapter 1. The room
    /// lives in a staging area far from the landing (the tower is only ever one
    /// floor deep) and is reached by warping through the corridor door, so the
    /// FloorBuilder shell never has to change. Built once, the first time the
    /// campaign reaches Floor 52.
    /// </summary>
    public static class Apartment5204
    {
        public static bool Built { get; private set; }

        /// <summary>The corridor-side warp door — bound to Floor 52 by the director.</summary>
        public static WarpDoor Entrance { get; private set; }

        static Vector3 C = new Vector3(60f, 0f, 0f);   // room centre
        const float HX = 3.5f;                          // half width  (x)
        const float HZ = 2.8f;                          // half depth  (z)
        const float H = 2.7f;                           // wall height

        public static void MaybeBuild(Transform parent, int chapter)
        {
            if (Built || chapter < 1 || parent == null) return;
            Built = true;
            Build(parent);
        }

        static void Build(Transform root)
        {
            var wallMat = PhotoKit.Surface("wallpaper", new Color(0.36f, 0.42f, 0.38f), 0.18f, 0f,
                new Vector2(2f, 1f), "apt_wall");
            var floorMat = PhotoKit.Surface("carpet", new Color(0.34f, 0.24f, 0.22f), 0.12f, 0f,
                new Vector2(3f, 2.5f), "apt_floor");
            var ceilMat = MaterialKit.Ceiling();
            var wood = MaterialKit.Flat("aptWood", new Color(0.30f, 0.21f, 0.14f), 0.35f);

            // shell
            MeshKit.Spawn("apt_floor", MeshKit.Plane(HX * 2f, HZ * 2f, new Vector2(5f, 4f)),
                floorMat, root, C + Vector3.up * -0.02f, default, false);
            var fcol = new GameObject("apt_floor_col");
            fcol.transform.SetParent(root, false);
            fcol.transform.position = C;
            var fc = fcol.AddComponent<BoxCollider>();
            fc.size = new Vector3(HX * 2f, 0.06f, HZ * 2f);

            MeshKit.Spawn("apt_ceiling", MeshKit.Plane(HX * 2f, HZ * 2f),
                ceilMat, root, C + Vector3.up * H, new Vector3(180f, 0f, 0f), false);

            Wall(root, wallMat, new Vector3(0.1f, H, HZ * 2f), C + new Vector3(HX, H * 0.5f, 0f));
            Wall(root, wallMat, new Vector3(HX * 2f + 0.2f, H, 0.1f), C + new Vector3(0f, H * 0.5f, HZ));
            Wall(root, wallMat, new Vector3(HX * 2f + 0.2f, H, 0.1f), C + new Vector3(0f, H * 0.5f, -HZ));

            // entrance wall with a door gap at z = 0
            Wall(root, wallMat, new Vector3(0.1f, H, HZ - 0.5f), C + new Vector3(-HX, H * 0.5f, -(0.5f + (HZ - 0.5f) * 0.5f)));
            Wall(root, wallMat, new Vector3(0.1f, H, HZ - 0.5f), C + new Vector3(-HX, H * 0.5f, 0.5f + (HZ - 0.5f) * 0.5f));
            Wall(root, wallMat, new Vector3(0.1f, H - 2.1f, 1.0f), C + new Vector3(-HX, 2.1f + (H - 2.1f) * 0.5f, 0f));

            // door slab (open, wedged)
            MeshKit.Spawn("apt_door", MeshKit.Box(new Vector3(0.06f, 2.05f, 0.92f)),
                MaterialKit.Flat("aptDoor5204", new Color(0.25f, 0.20f, 0.16f), 0.3f),
                root, C + new Vector3(-HX + 0.10f, 1.03f, -1.15f), new Vector3(0f, 55f, 0f), false);

            // lights
            AddLight(root, C + new Vector3(0f, 2.45f, 0.1f), new Color(1f, 0.86f, 0.62f), 1.15f, 7.5f);
            AddLight(root, C + new Vector3(-1.6f, 2.3f, -1.8f), new Color(1f, 0.55f, 0.30f), 0.35f, 3.5f);

            BuildParty(root, wood);

            // story objects
            EvidencePickup.Spawn(root, C + new Vector3(0.9f, 1.62f, -HZ + 0.06f), 0f,
                "apt_5204_read",
                "A birthday photograph: Evelyn Brooks, smiling, twenty-three. The newspaper folded beside it says she died in 2023. The cake has not been cut.",
                "जन्मदिन की तस्वीर: एवेलिन ब्रूक्स, मुस्कुराती हुई, तेईस साल की। बगल में रखा अखबार कहता है कि उसकी मृत्यु 2023 में हो गई। केक काटा नहीं गया।",
                "photo");

            EvidencePickup.Spawn(root, C + new Vector3(-0.15f, 0.80f, 0.62f), 200f,
                "apt_5204_read",
                "Six place settings. Five guests left. One plate was never touched — the card reads 'EVELYN'.",
                "छह थालियाँ। पाँच मेहमान चले गए। एक थाली छुई ही नहीं गई — कार्ड पर लिखा है 'एवेलिन'।",
                "paper");

            // warps (id_01 is spawned by the campaign director's shard table)
            Entrance = WarpDoor.Spawn(root, new Vector3(-1.70f, 1.05f, 3.20f),
                new Vector3(0.10f, 2.05f, 0.92f),
                new Vector3(57.4f, 0.08f, 0f), 90f, "5204");
            WarpDoor.Spawn(root, C + new Vector3(-HX + 0.35f, 1.05f, 0f), new Vector3(0.12f, 2.05f, 1.0f),
                new Vector3(-1.15f, 0.08f, 3.20f), -90f, "corridor");

            Debug.Log("[Apartment5204] built at " + C);
        }

        static void BuildParty(Transform root, Material wood)
        {
            // table
            MeshKit.Spawn("table_top", MeshKit.Box(new Vector3(1.7f, 0.06f, 0.95f)), wood,
                root, C + new Vector3(0.3f, 0.72f, 0.2f), default, false);
            MeshKit.Spawn("table_skirt", MeshKit.Box(new Vector3(1.55f, 0.66f, 0.82f)),
                MaterialKit.Flat("tablecloth", new Color(0.55f, 0.50f, 0.44f), 0.4f),
                root, C + new Vector3(0.3f, 0.37f, 0.2f), default, false);

            // cake
            Vector3 cake = C + new Vector3(-0.15f, 0.75f, 0.15f);
            MeshKit.Spawn("cake_plate", MeshKit.Cylinder(0.21f, 0.02f, 16),
                MaterialKit.Flat("cakePlate", new Color(0.85f, 0.85f, 0.82f), 0.55f),
                root, cake + Vector3.up * 0.02f, default, false);
            MeshKit.Spawn("cake_t1", MeshKit.Cylinder(0.155f, 0.11f, 18),
                MaterialKit.Flat("cake1", new Color(0.93f, 0.90f, 0.84f), 0.35f),
                root, cake + Vector3.up * 0.085f, default, false);
            MeshKit.Spawn("cake_t2", MeshKit.Cylinder(0.11f, 0.085f, 16),
                MaterialKit.Flat("cake2", new Color(0.92f, 0.55f, 0.62f), 0.35f),
                root, cake + Vector3.up * 0.185f, default, false);

            for (int i = 0; i < 5; i++)
            {
                float a = i * Mathf.PI * 2f / 5f;
                var p = cake + new Vector3(Mathf.Cos(a) * 0.085f, 0.27f, Mathf.Sin(a) * 0.085f);
                MeshKit.Spawn("candle_" + i, MeshKit.Cylinder(0.008f, 0.09f, 6),
                    MaterialKit.Flat("candle_" + i, new Color(0.9f, 0.82f, 0.45f)),
                    root, p, default, false);
                MeshKit.Spawn("flame_" + i, MeshKit.Box(new Vector3(0.018f, 0.028f, 0.018f)),
                    MaterialKit.Emissive("flame_" + i, new Color(1f, 0.72f, 0.28f)),
                    root, p + Vector3.up * 0.065f, default, false);
            }
            AddLight(root, cake + new Vector3(0f, 0.35f, 0f), new Color(1f, 0.62f, 0.25f), 0.55f, 2.2f);

            // plates and cups
            for (int i = 0; i < 4; i++)
            {
                float px = 0.3f + ((i % 2) == 0 ? -0.55f : 0.55f);
                float pz = 0.2f + ((i < 2) ? -0.32f : 0.32f);
                MeshKit.Spawn("plate_" + i, MeshKit.Cylinder(0.095f, 0.014f, 12),
                    MaterialKit.Flat("plate_" + i, new Color(0.88f, 0.87f, 0.83f), 0.5f),
                    root, C + new Vector3(px, 0.765f, pz), default, false);
                MeshKit.Spawn("cup_" + i, MeshKit.Cylinder(0.033f, 0.075f, 10),
                    MaterialKit.Flat("cup_" + i, new Color(0.62f, 0.66f, 0.70f), 0.4f),
                    root, C + new Vector3(px + 0.13f, 0.80f, pz), default, false);
            }

            // chairs — three upright, one knocked over
            Chair(root, wood, C + new Vector3(0.3f, 0f, 1.15f), 180f);
            Chair(root, wood, C + new Vector3(0.3f, 0f, -0.75f), 0f);
            Chair(root, wood, C + new Vector3(-0.85f, 0f, 0.2f), 90f);
            var down = Chair(root, wood, C + new Vector3(1.55f, 0f, -0.55f), 0f);
            down.transform.rotation = Quaternion.Euler(0f, 35f, 78f);

            // photoreal CC0 props (GLBLoader — see Assets/CREDITS.md)
            GLBLoader.Spawn("sofa", root, C + new Vector3(-1.35f, 0f, -1.95f), 0f);
            GLBLoader.Spawn("armchair", root, C + new Vector3(1.62f, 0f, -1.5f), -40f);
            GLBLoader.Spawn("side_table", root, C + new Vector3(-0.45f, 0f, -1.98f), 0f);
            GLBLoader.Spawn("vase", root, C + new Vector3(-0.45f, 0.51f, -1.98f), 0f, 0.85f);
            GLBLoader.Spawn("cake", root, C + new Vector3(0.78f, 0.755f, 0.34f), 0f, 0.9f);
            GLBLoader.Spawn("radio", root, C + new Vector3(1.9f, 0.9f, 1.55f), -90f, 0.8f);
            GLBLoader.Spawn("Television_01", root, C + new Vector3(2.05f, 0f, 0.15f), -90f, 0.8f);
            down.transform.position = C + new Vector3(1.55f, 0.24f, -0.55f);

            // balloons in the corner
            Color[] bcol = { new Color(0.80f, 0.16f, 0.20f), new Color(0.88f, 0.72f, 0.20f),
                             new Color(0.24f, 0.44f, 0.78f), new Color(0.30f, 0.65f, 0.36f) };
            for (int i = 0; i < 4; i++)
            {
                MeshKit.Spawn("balloon_" + i, MeshKit.Cylinder(0.13f, 0.20f, 12),
                    MaterialKit.Plastic("balloon5204_" + i, bcol[i]),
                    root, C + new Vector3(-2.6f + i * 0.30f, 1.45f + (i % 2) * 0.35f, -2.1f + (i % 3) * 0.22f),
                    new Vector3(0f, 0f, (i % 2 == 0) ? 8f : -6f), false);
            }

            // confetti on the carpet
            for (int i = 0; i < 14; i++)
            {
                float rx = (Mathf.PerlinNoise(i * 1.7f, 3.1f) - 0.5f) * (HX * 2f - 1f);
                float rz = (Mathf.PerlinNoise(i * 2.3f, 7.7f) - 0.5f) * (HZ * 2f - 1f);
                MeshKit.Spawn("confetti_" + i, MeshKit.Box(new Vector3(0.05f, 0.003f, 0.05f)),
                    MaterialKit.Flat("conf_" + i, Color.HSVToRGB((i * 0.13f) % 1f, 0.7f, 0.85f), 0.4f),
                    root, C + new Vector3(rx, 0.008f, rz), new Vector3(0f, i * 41f, 0f), false);
            }

            // birthday banner
            MeshKit.Spawn("banner", MeshKit.Panel(3.3f, 0.6f),
                MaterialKit.Flat("banner", new Color(0.85f, 0.42f, 0.55f), 0.4f),
                root, C + new Vector3(0f, 2.05f, HZ - 0.06f), new Vector3(0f, 180f, 0f), false);
            Label3D("HAPPY BIRTHDAY", 48, new Color(0.98f, 0.95f, 0.88f),
                C + new Vector3(0f, 2.05f, HZ - 0.10f), new Vector3(0f, 180f, 0f), root, 0.0085f);

            // calendar frozen on the month she died
            MeshKit.Spawn("calendar", MeshKit.Panel(0.5f, 0.62f),
                MaterialKit.Flat("cal", new Color(0.88f, 0.86f, 0.80f), 0.3f),
                root, C + new Vector3(HX - 0.06f, 1.60f, 0.75f), new Vector3(0f, -90f, 0f), false);
            Label3D("OCT\n2023", 40, new Color(0.55f, 0.12f, 0.12f),
                C + new Vector3(HX - 0.10f, 1.60f, 0.75f), new Vector3(0f, -90f, 0f), root, 0.010f);

            // family photos on the far wall
            EvidencePickup.Spawn(root, C + new Vector3(-1.5f, 1.60f, -HZ + 0.06f), 0f,
                "apt_5204_seen",
                "A family photo. Everyone in it is smiling except the woman by the window — she is looking at something behind the camera.",
                "परिवार की तस्वीर। सब मुस्कुरा रहे हैं, सिवाय खिड़की के पास खड़ी औरत के — वह कैमरे के पीछे कुछ देख रही है।",
                "photo");
        }

        static GameObject Chair(Transform root, Material wood, Vector3 pos, float rotY)
        {
            var seat = MeshKit.Spawn("chair_seat", MeshKit.Box(new Vector3(0.42f, 0.05f, 0.42f)), wood,
                root, pos + Vector3.up * 0.45f, new Vector3(0f, rotY, 0f), false);
            MeshKit.Spawn("chair_back", MeshKit.Box(new Vector3(0.42f, 0.50f, 0.05f)), wood,
                seat.transform, new Vector3(0f, 0.27f, -0.19f), default, false);
            MeshKit.Spawn("chair_legs", MeshKit.Box(new Vector3(0.36f, 0.43f, 0.36f)),
                MaterialKit.Flat("chairLegs", new Color(0.22f, 0.16f, 0.11f)),
                seat.transform, new Vector3(0f, -0.24f, 0f), default, false);
            return seat;
        }

        static void Wall(Transform root, Material mat, Vector3 size, Vector3 pos)
        {
            var go = MeshKit.Spawn("apt_wall", MeshKit.Box(size, new Vector2(3f, 3f)), mat,
                root, pos, default, false);
            MeshKit.AddBoxCollider(go, size);
        }

        static void AddLight(Transform root, Vector3 pos, Color color, float intensity, float range)
        {
            var go = new GameObject("apt_light");
            go.transform.SetParent(root, false);
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.Soft;
            l.shadowStrength = 0.6f;
        }

        static TextMesh Label3D(string text, int size, Color color, Vector3 pos, Vector3 euler,
                                Transform parent, float charSize)
        {
            var go = new GameObject("label");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.eulerAngles = euler;
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.font = LastLift.UI.FontKit.Get();
            tm.fontSize = size;
            tm.characterSize = charSize;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null && tm.font != null) mr.sharedMaterial = tm.font.material;
            return tm;
        }
    }

    /// <summary>A door that warps the player between the landing and the staged apartment.</summary>
    public class WarpDoor : MonoBehaviour, IInteractable
    {
        public Vector3 Target;
        public float Yaw;
        public string DoorName = "door";

        public string PromptKey => "prompt.button";
        public bool CanInteract => true;

        public static WarpDoor Spawn(Transform parent, Vector3 pos, Vector3 colliderSize,
                                     Vector3 target, float yaw, string name)
        {
            var go = new GameObject("warp_" + name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var col = go.AddComponent<BoxCollider>();
            col.size = colliderSize;
            var w = go.AddComponent<WarpDoor>();
            w.Target = target;
            w.Yaw = yaw;
            w.DoorName = name;
            return w;
        }

        public void OnInteract(PlayerRig rig)
        {
            LastLift.Audio.AudioDirector.Instance?.Play2D("door_slide", 0.7f);
            rig.Teleport(Target, Yaw, 0f);
            LastLift.Horror.HorrorDirector.Instance?.AddFear(3f);
        }
    }
}
