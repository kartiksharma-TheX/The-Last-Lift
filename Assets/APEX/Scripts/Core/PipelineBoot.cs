using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Apex.Core
{
    /// <summary>
    /// Render-pipeline boot (#31): every APEX material is authored for URP,
    /// but no pipeline asset ever shipped — so players ran Built-in and the
    /// 3D world rendered magenta (unsupported-shader fallback). The asset is
    /// generated at build time (PipelineSetup, like DataImporter) and this
    /// assigns it before the first scene renders anything.
    /// </summary>
    public static class PipelineBoot
    {
        public const string ResourcePath = "Pipeline/ApexURP";

        public static bool IsUrpActive =>
            GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset;

        /// <summary>Assigns the URP asset unless one is already active.</summary>
        public static bool EnsureAssigned()
        {
            if (IsUrpActive) return true;
            var asset = Resources.Load<UniversalRenderPipelineAsset>(ResourcePath);
            if (asset == null)
            {
                Debug.LogError("[APEX] URP pipeline asset missing at Resources/" + ResourcePath +
                    ". Run APEX > Project Setup > Ensure Pipeline Assets (CI does this pre-build).");
                return false;
            }
            QualitySettings.renderPipeline = asset;
            Debug.Log("[APEX] URP pipeline assigned: " + asset.name);
            return true;
        }
    }
}
