using UnityEngine;
using LastLift.Core;
using LastLift.Player;

namespace LastLift.Gameplay
{
    /// <summary>
    /// A readable story object — obituary, medical record, security report,
    /// confession tape. Reading it sets a persistent flag on the save and shows
    /// a bilingual line. Repeat reads are allowed (harmless) so nothing can soft
    /// lock after a continue.
    /// </summary>
    public class EvidencePickup : MonoBehaviour, IInteractable
    {
        public string FlagKey = "";
        public string TextEn = "";
        public string TextHi = "";
        public string ClipName = "paper";

        public string PromptKey => "prompt.button";
        public bool CanInteract => true;

        /// <summary>
        /// kind: "paper" (flat sheet), "photo" (framed picture), "tape" (audio
        /// cassette), "doc" (clipboard).
        /// </summary>
        public static EvidencePickup Spawn(Transform parent, Vector3 worldPos, float rotY,
                                           string flag, string en, string hi, string kind = "paper")
        {
            var go = new GameObject("evidence_" + flag);
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            switch (kind)
            {
                case "photo":
                    MeshKit.Spawn("frame", MeshKit.Box(new Vector3(0.36f, 0.28f, 0.02f)),
                        MaterialKit.Flat("frame_" + flag, new Color(0.16f, 0.12f, 0.09f), 0.4f),
                        go.transform, Vector3.zero, default, false);
                    MeshKit.Spawn("print", MeshKit.Panel(0.30f, 0.22f),
                        MaterialKit.Emissive("print_" + flag, new Color(0.55f, 0.52f, 0.44f)),
                        go.transform, new Vector3(0f, 0f, 0.015f), default, false);
                    break;

                case "tape":
                    MeshKit.Spawn("cassette", MeshKit.Box(new Vector3(0.16f, 0.10f, 0.025f)),
                        MaterialKit.Flat("tape_" + flag, new Color(0.10f, 0.10f, 0.11f), 0.5f),
                        go.transform, Vector3.zero, default, false);
                    MeshKit.Spawn("reel_a", MeshKit.Cylinder(0.024f, 0.03f, 10),
                        MaterialKit.Flat("reelA_" + flag, new Color(0.35f, 0.30f, 0.22f)),
                        go.transform, new Vector3(-0.035f, 0f, 0.016f), new Vector3(90f, 0f, 0f), false);
                    MeshKit.Spawn("reel_b", MeshKit.Cylinder(0.024f, 0.03f, 10),
                        MaterialKit.Flat("reelB_" + flag, new Color(0.35f, 0.30f, 0.22f)),
                        go.transform, new Vector3(0.035f, 0f, 0.016f), new Vector3(90f, 0f, 0f), false);
                    break;

                case "doc":
                    MeshKit.Spawn("board", MeshKit.Box(new Vector3(0.26f, 0.36f, 0.02f)),
                        MaterialKit.Flat("doc_" + flag, new Color(0.62f, 0.60f, 0.52f), 0.3f),
                        go.transform, Vector3.zero, default, false);
                    MeshKit.Spawn("clip", MeshKit.Box(new Vector3(0.12f, 0.035f, 0.03f)),
                        MaterialKit.SteelDark(), go.transform, new Vector3(0f, 0.17f, 0.01f), default, false);
                    break;

                default: // paper
                    MeshKit.Spawn("sheet", MeshKit.Box(new Vector3(0.22f, 0.30f, 0.006f)),
                        MaterialKit.Flat("paper_" + flag, new Color(0.82f, 0.80f, 0.72f), 0.25f),
                        go.transform, Vector3.zero, default, false);
                    MeshKit.Spawn("ink", MeshKit.Box(new Vector3(0.16f, 0.18f, 0.004f)),
                        MaterialKit.Flat("ink_" + flag, new Color(0.28f, 0.28f, 0.30f), 0.2f),
                        go.transform, new Vector3(0f, 0.01f, 0.005f), default, false);
                    break;
            }

            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(0.45f, 0.45f, 0.18f);

            var ev = go.AddComponent<EvidencePickup>();
            ev.FlagKey = flag;
            ev.TextEn = en;
            ev.TextHi = hi;
            return ev;
        }

        public void OnInteract(PlayerRig rig)
        {
            bool first = !string.IsNullOrEmpty(FlagKey) && !HasFlag();
            if (first) { GameManager.Instance?.SetFlag(FlagKey); GameManager.Instance?.Data?.evidence?.Add(FlagKey); }

            Campaign.CampaignText.Say(TextEn, TextHi);
            LastLift.Audio.AudioDirector.Instance?.Play2D(string.IsNullOrEmpty(ClipName) ? "paper" : ClipName, 0.7f);

            if (first) LastLift.Horror.HorrorDirector.Instance?.AddFear(4f);
        }

        bool HasFlag()
        {
            var gm = GameManager.Instance;
            return gm != null && gm.HasFlag(FlagKey);
        }
    }
}
