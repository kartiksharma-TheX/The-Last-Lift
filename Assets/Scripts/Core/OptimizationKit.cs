// THE LAST LIFT — OptimizationKit: the runtime performance layer.
//
// * Quality budgets — shadow distance / pixel lights / LOD bias scaled to the
//   active GameSettings preset (the OPPO A16 preset never pays for cinematic
//   shadows it cannot render).
// * PropLOD — distance culling for photoreal GLB props (registered here so
//   there is one ticker instead of N Update()s).
// * Chapter streaming — the Addressables-equivalent for this project.
//   com.unity.addressables cannot be added (Packages/manifest.json is fixed by
//   the brief and the Unity registry is unreachable from this environment), so
//   chapter asset flow is done the Resources way: props/textures are loaded
//   on floor entry (floor dressing already streams per-floor) and heavy
//   allocations are released on every chapter transition.
// * True occlusion culling must be BAKED in the Editor; the runtime stand-in
//   is the combination below (bounded shadow distance + per-prop distance
//   cull + light range discipline).

using System.Collections.Generic;
using UnityEngine;

namespace LastLift.Core
{
    public static class OptimizationKit
    {
        static readonly List<PropLOD> _props = new List<PropLOD>();
        static float _nextTick;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            ApplyBudgets();
            var go = new GameObject("OptimizationKit");
            Object.DontDestroyOnLoad(go);
            go.AddComponent<Ticker>();
        }

        /// <summary>Scaled rendering budgets for the active quality preset.</summary>
        public static void ApplyBudgets()
        {
            var p = GameSettings.Preset;
            bool potato = p == QualityPreset.Potato || p == QualityPreset.Low;

            // (shadow distance / AA / target framerate belong to
            //  GameSettings.Apply — we only add what it does not set)
            QualitySettings.lodBias = potato ? 0.4f : p <= QualityPreset.Medium ? 0.7f : 1.2f;
            QualitySettings.maximumLODLevel = potato ? 1 : 0;
            QualitySettings.particleRaycastBudget = potato ? 16 : p <= QualityPreset.Medium ? 64 : 256;
            QualitySettings.anisotropicFiltering =
                p >= QualityPreset.High ? AnisotropicFiltering.Enable : AnisotropicFiltering.Disable;
        }

        public static void Register(PropLOD p) { if (p != null && !_props.Contains(p)) _props.Add(p); }
        public static void Unregister(PropLOD p) { _props.Remove(p); }

        /// <summary>One cheap tick drives every registered prop LOD check.</summary>
        public static void TickProps(Transform cam)
        {
            if (cam == null) return;
            if (Time.unscaledTime < _nextTick) return;
            _nextTick = Time.unscaledTime + 0.25f;

            Vector3 cp = cam.position;
            for (int i = _props.Count - 1; i >= 0; i--)
            {
                var p = _props[i];
                if (p == null) { _props.RemoveAt(i); continue; }
                p.Check(cp);
            }
        }

        /// <summary>Chapter transition: drop unused Resources and compact the
        /// heap — the Resources-side equivalent of an Addressables unload.</summary>
        public static void OnChapterEnd()
        {
            Resources.UnloadUnusedAssets();
            System.GC.Collect();
            System.GC.WaitForPendingFinalizers();
            System.GC.Collect();
        }

        class Ticker : MonoBehaviour
        {
            void Update()
            {
                var cam = Camera.main;
                if (cam != null) TickProps(cam.transform);
            }
        }
    }

    /// <summary>Distance cull attached to every GLB prop: fully visible up to
    /// `visibleRange`, hidden beyond `cullRange` (hysteresis prevents flicker).
    /// Cheap stand-in for LOD groups on scattered set dressing.</summary>
    public class PropLOD : MonoBehaviour
    {
        public float visibleRange = 26f;
        public float cullRange = 34f;

        Renderer[] _rends;
        bool _shown = true;
        float _nextCheck;

        void Awake()
        {
            _rends = GetComponentsInChildren<Renderer>(true);
            OptimizationKit.Register(this);
        }

        void OnDestroy() { OptimizationKit.Unregister(this); }

        public void Check(Vector3 camPos)
        {
            if (Time.unscaledTime < _nextCheck) return;
            _nextCheck = Time.unscaledTime + 0.1f;

            float d = Vector3.Distance(camPos, transform.position);
            bool want = _shown ? d <= cullRange : d <= visibleRange;
            if (want == _shown) return;
            _shown = want;
            for (int i = 0; i < _rends.Length; i++)
                if (_rends[i] != null) _rends[i].enabled = want;
        }
    }
}
