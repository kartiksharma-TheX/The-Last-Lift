using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Apex.Camera;

namespace Apex.Editor
{
    /// <summary>
    /// Builds the cinematic post stack into generated scenes (#31): a
    /// global URP Volume (bloom + vignette + chromatic aberration, tuned
    /// per track) and the RacePostFx driver bound to it. Camera post is
    /// enabled only when the generated renderer provably carries post
    /// data — safe rendering always, bloom when URP cooperates.
    /// </summary>
    public static class PostFxBuilder
    {
        /// <summary>Calm preset for menu/garage cameras.</summary>
        public static void BuildCalm(UnityEngine.Camera cam) =>
            Build(cam, 0.25f, 0.18f);

        /// <summary>Per-theme race preset (spec carries the tuning).</summary>
        public static void BuildForRace(UnityEngine.Camera cam, TrackArtSpec spec) =>
            Build(cam, spec.BloomStrength, spec.VignetteStrength);

        public static void Build(UnityEngine.Camera cam, float bloom, float vignette)
        {
            var go = new GameObject("PostFX");
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 0;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "APEX_PostProfile";
            if (!profile.Has<Bloom>()) profile.Add<Bloom>();
            if (!profile.Has<Vignette>()) profile.Add<Vignette>();
            if (!profile.Has<ChromaticAberration>()) profile.Add<ChromaticAberration>();
            if (profile.TryGet(out Bloom b))
            {
                b.threshold.value = 0.85f;
                b.intensity.value = bloom;
                b.scatter.value = 0.6f;
            }
            if (profile.TryGet(out Vignette v))
            {
                v.intensity.value = vignette;
                v.smoothness.value = 0.6f;
            }
            if (profile.TryGet(out ChromaticAberration c)) c.intensity.value = 0f;
            volume.profile = profile;

            var driver = go.AddComponent<RacePostFx>();
            driver.Bind(volume, bloom, vignette);

            var camData = cam.GetUniversalAdditionalCameraData();
            bool postOk = PipelineSetup.RendererHasPostData();
            camData.renderPostProcessing = postOk;
            if (!postOk)
                Debug.LogWarning("[APEX] Post disabled on " + cam.name +
                    ": renderer has no post data (run Ensure Pipeline Assets first).");
        }
    }
}
