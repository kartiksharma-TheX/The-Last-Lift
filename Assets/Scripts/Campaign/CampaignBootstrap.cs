using UnityEngine;

namespace LastLift.Campaign
{
    /// <summary>
    /// Hooks the campaign layer into the existing boot flow without modifying
    /// GameBootstrap. Runs after the first scene loads, by which point
    /// GameBootstrap.Awake has already built the world, UI, lift and AI.
    /// </summary>
    public static class CampaignBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Attach()
        {
            var boot = Object.FindFirstObjectByType<LastLift.Core.GameBootstrap>();
            if (boot == null)
            {
                Debug.LogWarning("[Campaign] GameBootstrap not found — campaign layer idle.");
                return;
            }
            if (boot.GetComponent<CampaignDirector>() != null) return;

            boot.gameObject.AddComponent<CampaignDirector>();

            // Photographic material pass over everything the world builders made.
            LastLift.Core.PBRUpgrade.UpgradeAll();

            Debug.Log("[Campaign] campaign director attached.");
        }
    }
}
