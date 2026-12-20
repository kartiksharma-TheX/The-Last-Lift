using UnityEngine;

namespace LastLift.World
{
    /// <summary>
    /// Real planar reflection: a mirrored camera renders to a RenderTexture which is
    /// drawn on the mirror plate. The Horror Director can desync it (ReflectionOffset)
    /// so the reflection moves independently of the player.
    /// </summary>
    public class MirrorSurface : MonoBehaviour
    {
        public float DesyncStrength { get; set; }
        public bool HidePlayerInReflection { get; set; }
        public float ReflectionBrightness { get; set; } = 1f;

        Camera _mirrorCam;
        RenderTexture _rt;
        Transform _plate;
        Camera _mainCam;
        Material _mat;
        Vector3 _desync;
        float _desyncTimer;

        public void Setup(Transform plate, Camera mainCam, Vector3 plateNormal)
        {
            _plate = plate;
            _mainCam = mainCam;

            _rt = new RenderTexture(384, 512, 16, RenderTextureFormat.Default);
            _rt.name = "RT_Mirror";
            _rt.filterMode = FilterMode.Bilinear;
            _rt.Create();

            var go = new GameObject("MirrorCam");
            go.transform.SetParent(transform, false);
            _mirrorCam = go.AddComponent<Camera>();
            _mirrorCam.clearFlags = CameraClearFlags.SolidColor;
            _mirrorCam.backgroundColor = new Color(0.01f, 0.012f, 0.014f);
            _mirrorCam.targetTexture = _rt;
            _mirrorCam.fieldOfView = 62f;
            _mirrorCam.nearClipPlane = 0.05f;
            _mirrorCam.farClipPlane = 40f;
            _mirrorCam.allowHDR = false;
            _mirrorCam.allowMSAA = false;
            _mirrorCam.depth = _mainCam != null ? _mainCam.depth - 1 : -1;
            _mirrorCam.enabled = true;

            var mr = plate.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                _mat = new Material(mr.sharedMaterial);
                _mat.SetTexture("_BaseMap", _rt);
                _mat.SetColor("_BaseColor", Color.white);
                _mat.SetFloat("_Smoothness", 0.98f);
                _mat.SetFloat("_Metallic", 0.0f);
                _mat.EnableKeyword("_EMISSION");
                mr.sharedMaterial = _mat;
            }
        }

        void LateUpdate()
        {
            if (_mirrorCam == null || _mainCam == null || _plate == null) return;

            // Mirror the main camera's pose across the plate plane (plate faces -Z locally).
            Vector3 platePos = _plate.position;
            Vector3 plateNormal = -_plate.forward;

            Vector3 camPos = _mainCam.transform.position;
            Vector3 reflectedPos = camPos - 2f * Vector3.Dot(camPos - platePos, plateNormal) * plateNormal;

            Vector3 fwd = _mainCam.transform.forward;
            Vector3 reflectedFwd = fwd - 2f * Vector3.Dot(fwd, plateNormal) * plateNormal;

            _mirrorCam.transform.position = reflectedPos;
            _mirrorCam.transform.rotation = Quaternion.LookRotation(reflectedFwd, Vector3.up);

            if (DesyncStrength > 0.001f)
            {
                _desyncTimer -= Time.deltaTime;
                if (_desyncTimer <= 0f)
                {
                    _desyncTimer = Random.Range(0.4f, 2.2f);
                    _desync = new Vector3(
                        Random.Range(-1f, 1f),
                        Random.Range(-0.6f, 0.6f),
                        Random.Range(-0.4f, 0.4f)) * DesyncStrength;
                }
                _mirrorCam.transform.rotation *= Quaternion.Euler(_desync * 6f);
                _mirrorCam.transform.position += _desync * 0.15f;
            }

            _mirrorCam.fieldOfView = Mathf.Lerp(_mirrorCam.fieldOfView, _mainCam.fieldOfView, Time.deltaTime * 4f);

            if (_mat != null)
            {
                float b = Mathf.Clamp(ReflectionBrightness, 0f, 2f);
                _mat.SetColor("_BaseColor", new Color(b, b, b, 1f));
            }
        }

        void OnDestroy()
        {
            if (_rt != null) { _rt.Release(); Destroy(_rt); }
        }
    }
}
