using UnityEngine;
using LastLift.Core;

namespace LastLift.CameraModes
{
    /// <summary>Trauma-based shake. Add trauma, it decays; offset is applied to a child transform.</summary>
    public class CameraShake : MonoBehaviour
    {
        public float DecayPerSecond = 1.4f;

        Transform _target;
        float _trauma;
        Vector3 _baseLocalPos;
        float _noiseSeed;

        public void Init(Transform target)
        {
            _target = target;
            _baseLocalPos = target.localPosition;
            _noiseSeed = Random.value * 100f;
        }

        public void AddTrauma(float amount)
        {
            _trauma = Mathf.Clamp01(_trauma + amount * GameSettings.ShakeStrength);
        }

        public void AddBump(float amount)
        {
            AddTrauma(amount);
        }

        void LateUpdate()
        {
            if (_target == null) return;
            if (GameSettings.ReduceMotion) { _trauma = 0f; return; }

            _trauma = Mathf.Max(0f, _trauma - DecayPerSecond * Time.deltaTime);
            float shake = _trauma * _trauma;

            float t = Time.time * 22f + _noiseSeed;
            float ox = (Mathf.PerlinNoise(t, 0.13f) - 0.5f) * 0.14f * shake;
            float oy = (Mathf.PerlinNoise(0.71f, t) - 0.5f) * 0.14f * shake;
            float roll = (Mathf.PerlinNoise(t * 0.6f, 5.3f) - 0.5f) * 3.2f * shake;

            _target.localPosition = _baseLocalPos + new Vector3(ox, oy, 0f);
            _target.localRotation = Quaternion.Euler(0f, 0f, roll);
        }
    }
}
