using UnityEngine;
using LastLift.Core;
using LastLift.Player;
using LastLift.Gameplay;

namespace LastLift.World
{
    /// <summary>
    /// One of the twelve trapped memory patterns. A slowly rotating shard of
    /// Resonance Glass; collecting it registers on the save for the secret
    /// ending. Re-collecting after the Endless Shift loop is allowed because
    /// the loop clears the save's identity list.
    /// </summary>
    public class IdentityShard : MonoBehaviour, IInteractable
    {
        public string Id = "id_01";

        public string PromptKey => "prompt.button";
        public bool CanInteract => !_collected;

        bool _collected;
        Transform _glow;

        public static IdentityShard Spawn(Transform parent, Vector3 worldPos, string id)
        {
            var go = new GameObject("shard_" + id);
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;

            var core = MeshKit.Spawn("core", MeshKit.Box(new Vector3(0.10f, 0.26f, 0.10f)),
                MaterialKit.Emissive("shard_" + id, new Color(0.20f, 0.95f, 0.85f)),
                go.transform, Vector3.zero, new Vector3(0f, 0f, 45f), false);
            core.transform.SetParent(go.transform, true);

            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(0.5f, 0.6f, 0.5f);
            col.isTrigger = false;

            var lightGo = new GameObject("glow");
            lightGo.transform.SetParent(go.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0f, 0f);
            var l = lightGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = 2.6f;
            l.intensity = 0.9f;
            l.color = new Color(0.25f, 0.95f, 0.88f);
            l.shadows = LightShadows.None;

            var shard = go.AddComponent<IdentityShard>();
            shard.Id = id;
            shard._glow = lightGo.transform;

            // already owned from an earlier save?
            var gm = GameManager.Instance;
            if (gm != null && gm.Data.collectedIdentities.Contains(id))
            {
                shard._collected = true;
                if (l != null) l.intensity = 0.15f;
                var m = core.GetComponent<Renderer>().material;
                m.SetColor("_BaseColor", new Color(0.25f, 0.35f, 0.34f));
                m.SetColor("_EmissionColor", new Color(0.02f, 0.06f, 0.05f));
            }

            return shard;
        }

        void Update()
        {
            transform.Rotate(0f, 38f * Time.deltaTime, 0f, Space.World);
            if (_glow != null)
            {
                float pulse = 0.75f + 0.25f * Mathf.Sin(Time.time * 2.4f);
                var l = _glow.GetComponent<Light>();
                if (l != null && !_collected) l.intensity = 0.9f * pulse;
            }
        }

        /// <summary>Re-arms the shard for the Endless Shift loop.</summary>
        public void ResetShard()
        {
            _collected = false;
            var l = _glow != null ? _glow.GetComponent<Light>() : null;
            if (l != null) l.intensity = 0.9f;

            var r = GetComponentInChildren<Renderer>();
            if (r != null)
            {
                var m = r.material;
                m.SetColor("_BaseColor", new Color(0.20f, 0.95f, 0.85f));
                m.SetColor("_EmissionColor", new Color(0.48f, 2.28f, 2.04f));
            }
        }

        public void OnInteract(PlayerRig rig)
        {
            var gm = GameManager.Instance;
            if (gm == null || _collected) return;

            _collected = true;
            gm.CollectIdentity(Id);
            LastLift.Audio.AudioDirector.Instance?.Play2D("music_box", 0.65f, 1.15f);
            LastLift.Horror.HorrorDirector.Instance?.AddFear(-6f); // a real memory is calm

            Campaign.CampaignText.Say(
                "A memory surface — warm, and unmistakably human.",
                "एक याद की परत — गर्म, और बिल्कुल इंसानी।");

            var l = _glow != null ? _glow.GetComponent<Light>() : null;
            if (l != null) l.intensity = 0.15f;

            var r = GetComponentInChildren<Renderer>();
            if (r != null)
            {
                var m = r.material;
                m.SetColor("_BaseColor", new Color(0.25f, 0.35f, 0.34f));
                m.SetColor("_EmissionColor", new Color(0.02f, 0.06f, 0.05f));
            }
        }
    }
}
