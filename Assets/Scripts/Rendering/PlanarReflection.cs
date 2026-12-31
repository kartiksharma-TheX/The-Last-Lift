using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace PhoenixDynasty.Rendering
{
    /// <summary>
    /// Feature 7: planar reflection. A mirrored camera renders the valley into a
    /// render texture every other frame, which the water shader samples. Mountains,
    /// trees and the sky all end up in the river for a fraction of the cost of
    /// real-time reflection probes.
    /// </summary>
    public class PlanarReflection : MonoBehaviour
    {
        public const int WaterLayer = 4; // Unity's built-in "Water" layer

        Camera _source;
        Camera _mirror;
        RenderTexture _rt;
        float _planeHeight;

        public RenderTexture Texture { get { return _rt; } }

        public void Init(Camera source, float planeHeight)
        {
            _source = source;
            _planeHeight = planeHeight;

            var go = new GameObject("MirrorCamera");
            go.transform.SetParent(transform, false);
            _mirror = go.AddComponent<Camera>();
            _mirror.enabled = false;
            _mirror.clearFlags = CameraClearFlags.Skybox;
            _mirror.cullingMask = source != null ? (source.cullingMask & ~(1 << WaterLayer)) : ~(1 << WaterLayer);
            _mirror.allowHDR = false;
            _mirror.allowMSAA = false;
            _mirror.depth = -10;

            var data = _mirror.GetUniversalAdditionalCameraData();
            if (data != null)
            {
                data.renderPostProcessing = false;
                data.renderShadows = false;
            }

            EnsureTarget();
        }

        void EnsureTarget()
        {
            int w = Mathf.Clamp(Screen.width / 2, 256, 1024);
            int h = Mathf.Clamp(Screen.height / 2, 128, 512);

            if (_rt != null && _rt.width == w && _rt.height == h) return;

            if (_rt != null) { _rt.Release(); Destroy(_rt); }

            _rt = new RenderTexture(w, h, 16, RenderTextureFormat.Default);
            _rt.name = "PlanarReflection";
            _rt.hideFlags = HideFlags.DontSave;
            _rt.wrapMode = TextureWrapMode.Clamp;
            _rt.filterMode = FilterMode.Bilinear;
            _rt.Create();

            if (_mirror != null) _mirror.targetTexture = _rt;
        }

        void LateUpdate()
        {
            if (_source == null || _mirror == null) return;

            // half-rate: reflections are blurry anyway, and this buys ~4 ms on mobile
            if ((Time.frameCount & 1) == 1) return;

            EnsureTarget();

            Vector3 p = _source.transform.position;
            Vector3 f = _source.transform.forward;
            Vector3 u = _source.transform.up;

            _mirror.transform.position = new Vector3(p.x, 2f * _planeHeight - p.y, p.z);
            _mirror.transform.rotation = Quaternion.LookRotation(
                new Vector3(f.x, -f.y, f.z),
                new Vector3(u.x, -u.y, u.z));

            _mirror.fieldOfView = _source.fieldOfView;
            _mirror.nearClipPlane = _source.nearClipPlane;
            _mirror.farClipPlane = _source.farClipPlane;
            _mirror.aspect = _source.aspect;
            _mirror.cullingMask = _source.cullingMask & ~(1 << WaterLayer);

            _mirror.Render();
        }

        void OnDestroy()
        {
            if (_rt != null) { _rt.Release(); Destroy(_rt); }
        }
    }
}
