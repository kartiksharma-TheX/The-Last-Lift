using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Apex.Editor
{
    /// <summary>
    /// Generates the URP pipeline assets (#31): renderer data + pipeline
    /// asset under Resources/Pipeline, wired via SerializedObject (URP
    /// exposes no public renderer-list setter). Runs pre-build in CI
    /// (ApexBuildScript) and on demand via the APEX menu; like imported
    /// data and built scenes, the .assets are generated, not versioned.
    /// </summary>
    public static class PipelineSetup
    {
        public const string Dir = "Assets/APEX/Resources/Pipeline";
        public const string RendererPath = Dir + "/ApexRenderer.asset";
        public const string PipelinePath = Dir + "/ApexURP.asset";

        [MenuItem("APEX/Project Setup/Ensure Pipeline Assets")]
        public static void EnsurePipelineAssets()
        {
            if (!AssetDatabase.IsValidFolder(Dir))
            {
                Directory.CreateDirectory(Dir);
                AssetDatabase.Refresh();
            }
            var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (rendererData == null)
            {
                rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(rendererData, RendererPath);
            }
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (pipeline == null)
            {
                pipeline = ScriptableObject.CreateInstance<UniversalRenderPipelineAsset>();
                AssetDatabase.CreateAsset(pipeline, PipelinePath);
            }

            // Wire the renderer list (SerializedObject is the only route).
            var so = new SerializedObject(pipeline);
            var list = so.FindProperty("m_RendererDataList");
            if (list == null)
                throw new System.Exception("[APEX] URP asset has no m_RendererDataList — URP API drift?");
            if (list.arraySize == 0 || list.GetArrayElementAtIndex(0).objectReferenceValue != rendererData)
            {
                list.arraySize = 1;
                list.GetArrayElementAtIndex(0).objectReferenceValue = rendererData;
                var defIdx = so.FindProperty("m_DefaultRendererIndex");
                if (defIdx != null) defIdx.intValue = 0;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // Post-process data: prefer the package default so bloom works.
            // A null here would NRE every frame once cameras enable post,
            // so resolve it now (or fail loudly in validation, not in game).
            var rso = new SerializedObject(rendererData);
            var ppd = rso.FindProperty("m_PostProcessData") ?? rso.FindProperty("postProcessData");
            if (ppd != null && ppd.objectReferenceValue == null)
            {
                var found = AssetDatabase.FindAssets("PostProcessData t:PostProcessData");
                foreach (string guid in found)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    var ppAsset = AssetDatabase.LoadAssetAtPath<PostProcessData>(path);
                    if (ppAsset != null)
                    {
                        ppd.objectReferenceValue = ppAsset;
                        rso.ApplyModifiedPropertiesWithoutUndo();
                        Debug.Log("[APEX] PostProcessData resolved: " + path);
                        break;
                    }
                }
            }

            EditorUtility.SetDirty(pipeline);
            EditorUtility.SetDirty(rendererData);
            AssetDatabase.SaveAssets();
            Debug.Log("[APEX] Pipeline assets ready: " + PipelinePath);
        }

        /// <summary>True when the generated renderer carries post data.</summary>
        public static bool RendererHasPostData()
        {
            var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (rendererData == null) return false;
            var rso = new SerializedObject(rendererData);
            var ppd = rso.FindProperty("m_PostProcessData") ?? rso.FindProperty("postProcessData");
            return ppd != null && ppd.objectReferenceValue != null;
        }
    }
}
