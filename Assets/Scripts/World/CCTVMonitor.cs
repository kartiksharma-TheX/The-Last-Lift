using System.Collections;
using UnityEngine;
using LastLift.Core;
using LastLift.Player;
using LastLift.Gameplay;

namespace LastLift.World
{
    /// <summary>
    /// Chapter 3: the security monitor on Floor 33. Playing the footage shows
    /// the corridor exactly seven minutes ahead — then the predicted event
    /// really happens while the player watches. First viewing sets saw_future
    /// on the save, which the campaign director waits for.
    /// </summary>
    public class CCTVMonitor : MonoBehaviour, IInteractable
    {
        public static CCTVMonitor Instance { get; private set; }

        bool _playing;

        public string PromptKey => "prompt.button";
        public bool CanInteract => !_playing;

        public static CCTVMonitor Spawn(Transform parent, Vector3 worldPos, float rotY)
        {
            if (Instance != null) return Instance;

            var go = new GameObject("cctv_monitor");
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            // stand
            MeshKit.Spawn("pole", MeshKit.Box(new Vector3(0.07f, 1.0f, 0.07f)),
                MaterialKit.SteelDark(), go.transform, new Vector3(0f, -0.75f, 0f), default, false);
            MeshKit.Spawn("base", MeshKit.Box(new Vector3(0.4f, 0.05f, 0.35f)),
                MaterialKit.SteelDark(), go.transform, new Vector3(0f, -1.24f, 0f), default, false);

            // housing + screen
            MeshKit.Spawn("housing", MeshKit.Box(new Vector3(0.72f, 0.5f, 0.07f)),
                MaterialKit.Flat("cctvHousing", new Color(0.10f, 0.11f, 0.12f), 0.4f),
                go.transform, Vector3.zero, default, false);
            var screen = MeshKit.Spawn("screen", MeshKit.Panel(0.64f, 0.42f),
                MaterialKit.Emissive("cctvScreen", new Color(0.16f, 0.30f, 0.34f)),
                go.transform, new Vector3(0f, 0.01f, 0.04f), default, false);

            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(0.8f, 0.6f, 0.2f);

            var cctv = go.AddComponent<CCTVMonitor>();
            Instance = cctv;
            return cctv;
        }

        public void OnInteract(PlayerRig rig)
        {
            if (_playing) return;
            _playing = true;

            var gm = GameManager.Instance;
            bool first = gm != null && !gm.HasFlag("saw_future");
            if (first) gm.SetFlag("saw_future");

            StartCoroutine(Sequence(first));
        }

        IEnumerator Sequence(bool first)
        {
            var hd = LastLift.Horror.HorrorDirector.Instance;
            hd?.Fire("cctv_future_footage");
            hd?.AddFear(10f);
            LastLift.Audio.AudioDirector.Instance?.Play2D("radio_static", 0.55f);

            Campaign.CampaignText.Say(
                "CAM 12 — CORRIDOR 33 — REC 02:44:00  (SEVEN MINUTES AHEAD)",
                "कैम 12 — कॉरिडोर 33 — रिकॉर्ड 02:44:00  (सात मिनट आगे)");
            yield return new WaitForSeconds(4.5f);

            Campaign.CampaignText.Say(
                "02:44:03 — the corridor is empty. The left door is closed. Nobody is there.",
                "02:44:03 — कॉरिडोर खाली है। बायाँ दरवाज़ा बंद है। कोई नहीं है।");
            yield return new WaitForSeconds(4.5f);

            // the recorded event plays out in real space
            LastLift.Audio.AudioDirector.Instance?.PlayAt("door_slide",
                transform.position + Vector3.left * 3f, 0.8f);
            hd?.Fire("door_opens_alone");

            Campaign.CampaignText.Say(
                "02:44:07 — the door opens by itself. Watch the timestamp.",
                "02:44:07 — दरवाज़ा अपने आप खुल गया। टाइमस्टैम्प देखो।");
            yield return new WaitForSeconds(4.5f);

            if (first)
            {
                Campaign.CampaignText.Say(
                    "You are watching the future. In seven minutes, this will happen around you.",
                    "तुम भविष्य देख रहे हो। सात मिनट में यह तुम्हारे चारों ओर घटेगा।");
            }
            else
            {
                Campaign.CampaignText.Say(
                    "It already happened. You were standing here when it did.",
                    "यह पहले हो चुका है। तब तुम यहीं खड़े थे।");
            }
            yield return new WaitForSeconds(5f);

            Campaign.CampaignText.ClearSay();
            _playing = false;
        }
    }
}
