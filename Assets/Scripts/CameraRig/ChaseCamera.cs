using UnityEngine;

namespace PhoenixDynasty.CameraRig
{
    /// <summary>
    /// Chase camera: lags behind the car, widens the FOV with speed so 200 km/h
    /// reads as fast, and shakes on impacts.
    /// </summary>
    public class ChaseCamera : MonoBehaviour
    {
        public Transform Target;
        public float Height = 3.1f;
        public float Distance = 8.2f;

        Camera _camera;
        float _shake;
        float _currentDistance;
        float _currentHeight;

        void Awake()
        {
            _camera = GetComponent<Camera>();
            _currentDistance = Distance;
            _currentHeight = Height;
        }

        public void Shake(float amount)
        {
            _shake = Mathf.Min(_shake + amount, 1.2f);
        }

        public void Snap()
        {
            if (Target != null) transform.position = Target.position - Target.forward * Distance + Vector3.up * Height;
        }

        public void Tick(float dt, float speed01)
        {
            if (Target == null) return;

            float targetDist = Mathf.Lerp(Distance, Distance + 2.6f, speed01);
            float targetHeight = Mathf.Lerp(Height, Height - 0.4f, speed01);

            _currentDistance = Mathf.Lerp(_currentDistance, targetDist, dt * 3f);
            _currentHeight = Mathf.Lerp(_currentHeight, targetHeight, dt * 3f);

            Vector3 desired = Target.position
                              - Target.forward * _currentDistance
                              + Vector3.up * _currentHeight;

            transform.position = Vector3.Lerp(transform.position, desired, dt * 7f);

            Vector3 lookAt = Target.position + Target.forward * 7f + Vector3.up * 1.1f;
            Quaternion rot = Quaternion.LookRotation(lookAt - transform.position, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, rot, dt * 8f);

            if (_camera != null)
                _camera.fieldOfView = Mathf.Lerp(_camera.fieldOfView, Mathf.Lerp(60f, 84f, speed01 * speed01), dt * 4f);

            if (_shake > 0.001f)
            {
                _shake = Mathf.Lerp(_shake, 0f, dt * 3.5f);
                Vector3 offset = new Vector3(
                    (Mathf.PerlinNoise(Time.time * 22f, 0.3f) - 0.5f),
                    (Mathf.PerlinNoise(0.7f, Time.time * 19f) - 0.5f),
                    0f) * _shake * 0.55f;
                transform.position += transform.TransformDirection(offset);
            }
        }
    }
}
