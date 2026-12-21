using System.Collections;
using UnityEngine;
using LastLift.Core;
using LastLift.Gameplay;
using LastLift.Player;

namespace LastLift.World
{
    /// <summary>
    /// Chapter 9: the buried laboratory behind Basement 4. Appears once the
    /// drainage is restored. Holds the Resonance Glass slab, Dr. Vale's
    /// confession tape and the memory separator — two of the story's secret
    /// ending requirements live here, plus the eleventh and twelfth identities.
    /// </summary>
    public static class ResonanceLab
    {
        public static bool Built { get; private set; }

        /// <summary>Root container of every lab object — bound to Floor B4 by the director.</summary>
        public static GameObject Container { get; private set; }

        public static void MaybeBuild(Transform parent, bool drained)
        {
            if (Built || !drained || parent == null) return;
            Built = true;
            Build(parent);
        }

        static void Build(Transform parent)
        {
            var box = new GameObject("ResonanceLab");
            box.transform.SetParent(parent, false);
            Container = box;
            Transform root = box.transform;

            // wet concrete floor patch under the lab
            MeshKit.Spawn("lab_floor", MeshKit.Plane(4.4f, 3.6f, new Vector2(3f, 3f)),
                PhotoKit.Surface("basement_concrete", new Color(0.30f, 0.33f, 0.36f), 0.35f, 0.05f,
                    new Vector2(2f, 2f), "lab_concrete"),
                root, new Vector3(0f, 0.006f, 8.9f), default, false);

            var steel = MaterialKit.SteelDark();
            var dark = MaterialKit.Flat("labDark", new Color(0.09f, 0.10f, 0.12f), 0.45f, 0.2f);
            var glow = MaterialKit.Emissive("resGlow", new Color(0.20f, 0.92f, 0.84f));

            // work bench
            MeshKit.Spawn("lab_bench_top", MeshKit.Box(new Vector3(2.3f, 0.08f, 0.85f)), steel,
                root, new Vector3(0f, 0.92f, 9.15f), default, false);
            MeshKit.Spawn("lab_bench_legs", MeshKit.Box(new Vector3(2.15f, 0.88f, 0.7f)), dark,
                root, new Vector3(0f, 0.44f, 9.15f), default, false);
            var benchCol = new GameObject("lab_bench_col");
            benchCol.transform.SetParent(root, false);
            benchCol.transform.position = new Vector3(0f, 0.92f, 9.15f);
            var bc = benchCol.AddComponent<BoxCollider>();
            bc.size = new Vector3(2.3f, 1.0f, 0.85f);

            // photoreal CC0 props on the bench (GLBLoader — see Assets/CREDITS.md)
            GLBLoader.Spawn("chemset", root, new Vector3(-0.55f, 0.96f, 9.15f), 15f);
            GLBLoader.Spawn("cassette", root, new Vector3(0.42f, 0.96f, 9.3f), -12f, 0.9f);

            // memory separator: column, chamber and a slow ring
            var sep = new GameObject("separator");
            sep.transform.SetParent(root, false);
            sep.transform.position = new Vector3(-1.25f, 0f, 9.6f);
            MeshKit.Spawn("sep_col", MeshKit.Box(new Vector3(0.5f, 2.1f, 0.5f)), dark,
                sep.transform, new Vector3(0f, 1.05f, 0f), default, false);
            MeshKit.Spawn("sep_chamber", MeshKit.Cylinder(0.26f, 0.9f, 14), glow,
                sep.transform, new Vector3(0f, 1.35f, 0f), default, false);
            var ring = MeshKit.Spawn("sep_ring", MeshKit.Cylinder(0.40f, 0.06f, 18), steel,
                sep.transform, new Vector3(0f, 1.35f, 0f), new Vector3(90f, 0f, 0f), false);
            sep.AddComponent<SeparatorSpin>().Ring = ring.transform;
            var sepCol = sep.AddComponent<BoxCollider>();
            sepCol.size = new Vector3(0.7f, 2.2f, 0.7f);
            sepCol.center = new Vector3(0f, 1.1f, 0f);

            // Resonance Glass — the slab the twelve memories were pressed into
            MeshKit.Spawn("res_glass_frame", MeshKit.Box(new Vector3(1.3f, 1.95f, 0.1f)), steel,
                root, new Vector3(1.15f, 1.25f, 10.22f), default, false);
            MeshKit.Spawn("res_glass", MeshKit.Panel(1.15f, 1.8f), glow,
                root, new Vector3(1.15f, 1.25f, 10.15f), new Vector3(0f, 180f, 0f), false);
            AddLight(root, new Vector3(1.15f, 1.4f, 9.6f), new Color(0.24f, 0.95f, 0.86f), 1.1f, 5f);
            AddLight(root, new Vector3(-1.25f, 1.6f, 9.1f), new Color(0.30f, 0.70f, 1.0f), 0.7f, 4f);

            // separator console
            var console = SeparatorConsole.Spawn(root, new Vector3(0.35f, 1.06f, 8.75f));

            // the last two memory patterns (id_11 / id_12 are registered here
            // because this room only exists once the drainage is restored)
            IdentityShard.Spawn(root, new Vector3(-1.7f, 1.35f, 7.9f), "id_11");
            IdentityShard.Spawn(root, new Vector3(1.7f, 1.35f, 7.4f), "id_12");

            // Dr. Vale's confession
            EvidencePickup.Spawn(root, new Vector3(-0.55f, 1.06f, 9.05f), 165f,
                "confession",
                "Dr. Adrian Vale, recorded 2023: 'The Resonance Glass did not fail. It remembered. Twelve patterns are still awake in there — and one of them has learned to wear a face.'",
                "डॉ. एड्रियन वेल, रिकॉर्डिंग 2023: 'रेज़ोनेंस ग्लास विफल नहीं हुआ। उसने याद किया। बारह पैटर्न अभी भी जागे हुए हैं — और उनमें से एक ने चेहरा पहनना सीख लिया है।'",
                "tape");

            Debug.Log("[ResonanceLab] built behind Basement 4.");
        }

        static void AddLight(Transform root, Vector3 pos, Color color, float intensity, float range)
        {
            var go = new GameObject("lab_light");
            go.transform.SetParent(root, false);
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
        }
    }

    /// <summary>Slowly rotates the separator ring.</summary>
    public class SeparatorSpin : MonoBehaviour
    {
        public Transform Ring;

        void Update()
        {
            if (Ring != null) Ring.Rotate(0f, 0f, 44f * Time.deltaTime, Space.Self);
        }
    }

    /// <summary>The console that runs the memory separation — needs the confession first.</summary>
    public class SeparatorConsole : MonoBehaviour, IInteractable
    {
        bool _busy;

        public string PromptKey => "prompt.button";
        public bool CanInteract => !_busy;

        public static SeparatorConsole Spawn(Transform parent, Vector3 worldPos)
        {
            var go = new GameObject("separator_console");
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;

            MeshKit.Spawn("box", MeshKit.Box(new Vector3(0.55f, 0.30f, 0.4f)),
                MaterialKit.Flat("sepConsole", new Color(0.12f, 0.13f, 0.15f), 0.5f, 0.15f),
                go.transform, Vector3.zero, default, false);
            MeshKit.Spawn("face", MeshKit.Panel(0.48f, 0.22f),
                MaterialKit.Emissive("sepFace", new Color(0.16f, 0.55f, 0.50f)),
                go.transform, new Vector3(0f, 0.03f, -0.21f), new Vector3(0f, 180f, 0f), false);

            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(0.6f, 0.4f, 0.5f);

            return go.AddComponent<SeparatorConsole>();
        }

        public void OnInteract(PlayerRig rig)
        {
            var gm = GameManager.Instance;
            if (gm == null || _busy) return;

            if (!gm.HasFlag("confession"))
            {
                Campaign.CampaignText.Note(
                    "The separator is armed, but the primary slot is empty — it wants Dr. Vale's recording.",
                    "सेपरेटर तैयार है, पर प्राथमिक स्लॉट खाली है — डॉ. वेल की रिकॉर्डिंग चाहिए।", 4.5f);
                LastLift.Audio.AudioDirector.Instance?.Play2D("buzz", 0.5f);
                return;
            }

            if (!gm.HasFlag("separator"))
            {
                gm.SetFlag("separator");
                StartCoroutine(Run(gm.Data));
                return;
            }

            Campaign.CampaignText.Say(
                "The separator is quiet now. Twelve warm currents are walking out of the glass.",
                "सेपरेटर अब शांत है। बारह गर्म धाराएँ काँच से बाहर निकल रही हैं।");
        }

        IEnumerator Run(SaveData data)
        {
            _busy = true;
            LastLift.Audio.AudioDirector.Instance?.Play2D("lift_motor", 0.5f, 0.6f);
            LastLift.Audio.AudioDirector.Instance?.Play2D("sensor_alert", 0.6f, 1.4f);

            Campaign.CampaignText.Say(
                "Separation initiated. Pattern count: twelve. Stability: falling.",
                "पृथक्करण शुरू। पैटर्न गणना: बारह। स्थिरता: गिर रही है।");
            yield return new WaitForSeconds(4f);

            LastLift.Horror.HorrorDirector.Instance?.AddFear(-20f);
            LastLift.Audio.AudioDirector.Instance?.Play2D("drone_rise", 0.6f, 1.2f);

            Campaign.CampaignText.Say(
                "They are not haunting the building. They were prisoners in it.",
                "वे इमारत में भूत नहीं थे। वे इसके कैदी थे।");
            yield return new WaitForSeconds(4.5f);

            Campaign.CampaignText.Note(
                "MEMORY SEPARATION COMPLETE — 12/12",
                "स्मृति पृथक्करण पूर्ण — 12/12", 5f);
            _busy = false;
        }
    }
}
