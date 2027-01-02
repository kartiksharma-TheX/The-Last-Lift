using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Apex.Camera;
using Apex.Core;
using Apex.Editor;

namespace Apex.Tests.EditMode
{
    /// <summary>
    /// Pipeline + post guards (#31): URP assets generate and wire, the boot
    /// assign makes URP current (the magenta era ends), volumes carry three
    /// overrides, pure mappings pin the look, trauma math clamps.
    /// </summary>
    public class PostFxTests
    {
        private readonly List<GameObject> _trash = new List<GameObject>();
        private readonly List<ScriptableObject> _assets = new List<ScriptableObject>();

        [TearDown]
        public void Cleanup()
        {
            foreach (var go in _trash)
                if (go != null) Object.DestroyImmediate(go);
            _trash.Clear();
            foreach (var so in _assets)
                if (so != null) Object.DestroyImmediate(so);
            _assets.Clear();
            var leaked = GameObject.Find("PostFX");
            if (leaked != null) Object.DestroyImmediate(leaked);
        }

        [Test]
        public void Pipeline_Assets_Generate_And_Wire()
        {
            PipelineSetup.EnsurePipelineAssets();
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(
                PipelineSetup.RendererPath);
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(
                PipelineSetup.PipelinePath);
            Assert.IsNotNull(renderer, "renderer data");
            Assert.IsNotNull(pipeline, "pipeline asset");
            var so = new SerializedObject(pipeline);
            var list = so.FindProperty("m_RendererDataList");
            Assert.IsNotNull(list, "renderer list");
            Assert.GreaterOrEqual(list.arraySize, 1, "renderer wired");
            Assert.AreSame(renderer, list.GetArrayElementAtIndex(0).objectReferenceValue,
                "apex renderer first");
            Assert.IsTrue(PipelineSetup.RendererHasPostData(), "post data resolved");
            // Idempotent: second run keeps the same assets.
            PipelineSetup.EnsurePipelineAssets();
            Assert.AreSame(pipeline, AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(
                PipelineSetup.PipelinePath), "stable asset");
        }

        [Test]
        public void Pipeline_Assign_Makes_URP_Current()
        {
            PipelineSetup.EnsurePipelineAssets();
            var before = GraphicsSettings.currentRenderPipeline;
            try
            {
                Assert.IsTrue(PipelineBoot.EnsureAssigned(), "assign succeeds");
                Assert.IsTrue(PipelineBoot.IsUrpActive, "URP current");
                Assert.IsTrue(GraphicsSettings.currentRenderPipeline
                    is UniversalRenderPipelineAsset, "URP asset type");
            }
            finally
            {
                // Restore the editor session; players keep the assignment.
                QualitySettings.renderPipeline = before;
            }
        }

        [Test]
        public void Materials_Use_URP_Lit()
        {
            // The exact branch that rendered magenta under Built-in.
            var mats = TrackMats.FromSpec(TrackArtSpec.For("MAP01"));
            Assert.AreEqual("Universal Render Pipeline/Lit",
                mats.Asphalt.shader.name, "URP branch live");
            foreach (var f in typeof(TrackMats).GetFields())
            {
                var mat = f.GetValue(mats) as Material;
                if (mat != null) Object.DestroyImmediate(mat);
            }
        }

        [Test]
        public void Volume_Builds_With_Three_Overrides()
        {
            var camGo = new GameObject("TestCam");
            _trash.Add(camGo);
            var cam = camGo.AddComponent<UnityEngine.Camera>();
            PipelineSetup.EnsurePipelineAssets();
            PostFxBuilder.Build(cam, 0.7f, 0.3f);
            var post = GameObject.Find("PostFX");
            Assert.IsNotNull(post, "post object");
            _trash.Add(post);
            var volume = post.GetComponent<Volume>();
            Assert.IsNotNull(volume, "volume");
            Assert.IsTrue(volume.isGlobal, "global");
            Assert.IsTrue(volume.profile.Has<Bloom>(), "bloom");
            Assert.IsTrue(volume.profile.Has<Vignette>(), "vignette");
            Assert.IsTrue(volume.profile.Has<ChromaticAberration>(), "chroma");
            Assert.IsTrue(volume.profile.TryGet(out Bloom b), "bloom get");
            Assert.AreEqual(0.7f, b.intensity.value, 0.001f, "bloom tuned");
            var driver = post.GetComponent<RacePostFx>();
            Assert.IsNotNull(driver, "driver bound");
            _assets.Add(volume.profile);
            bool postOn = cam.GetUniversalAdditionalCameraData().renderPostProcessing;
            Assert.AreEqual(PipelineSetup.RendererHasPostData(), postOn, "adaptive post");
        }

        [Test]
        public void Themes_Carry_Sane_Post_Tuning()
        {
            foreach (string id in TrackLayouts.TrackIds)
            {
                var spec = TrackArtSpec.For(id);
                Assert.That(spec.BloomStrength, Is.InRange(0.3f, 0.9f), id + " bloom");
                Assert.That(spec.VignetteStrength, Is.InRange(0.15f, 0.4f), id + " vignette");
            }
            Assert.Greater(TrackArtSpec.For("MAP01").BloomStrength,
                TrackArtSpec.For("MAP02").BloomStrength, "neon > day");
        }

        [Test]
        public void Post_Mappings_Pin_The_Look()
        {
            Assert.AreEqual(0f, RacePostFx.ComputeChroma(false, false, 0f), 0.001f, "calm");
            Assert.AreEqual(0.43f, RacePostFx.ComputeChroma(true, false, 1f), 0.001f, "nitro max");
            Assert.AreEqual(0.12f, RacePostFx.ComputeChroma(false, true, 0f), 0.001f, "drift");
            Assert.AreEqual(0.6f, RacePostFx.ComputeBloom(0.6f, false, false), 0.001f, "base");
            Assert.AreEqual(1.45f, RacePostFx.ComputeBloom(0.6f, true, true), 0.001f, "nitro+win");
            Assert.AreEqual(0.25f, RacePostFx.ComputeVignette(0.25f, 0f, 0f), 0.001f, "base");
            Assert.AreEqual(0.8f, RacePostFx.ComputeVignette(0.25f, 1f, 1f), 0.001f, "crash+speed");
            // Clamped: garbage in, sane out.
            Assert.AreEqual(0.43f, RacePostFx.ComputeChroma(true, false, 5f), 0.001f, "clamp");
        }

        [Test]
        public void Trauma_Clamps_Zero_To_One()
        {
            var camGo = new GameObject("TestRaceCam");
            _trash.Add(camGo);
            camGo.AddComponent<UnityEngine.Camera>();
            var rig = camGo.AddComponent<RaceCamera>();
            Assert.AreEqual(0f, rig.Trauma, 0.001f, "starts calm");
            rig.AddTrauma(0.4f);
            rig.AddTrauma(0.9f);
            Assert.AreEqual(1f, rig.Trauma, 0.001f, "clamps at 1");
            rig.AddTrauma(-5f);
            Assert.AreEqual(1f, rig.Trauma, 0.001f, "negatives ignored");
        }
    }
}
