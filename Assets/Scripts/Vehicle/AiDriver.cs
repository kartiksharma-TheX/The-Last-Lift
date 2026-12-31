using PhoenixDynasty.World;
using UnityEngine;

namespace PhoenixDynasty.Vehicle
{
    /// <summary>
    /// Bot rival. Follows the racing line at a target speed, holds a lateral
    /// offset so the pack spreads across the road, and gets a mild rubber-band
    /// so races stay close without feeling scripted.
    /// </summary>
    public class AiDriver : MonoBehaviour
    {
        public float Distance { get; private set; }
        public float SpeedKph { get; private set; }
        public bool Locked { get; set; }

        RaceSpline _spline;
        float _startOffset;
        float _baseSpeed;
        float _lateral;
        float _laneWobble;
        Transform _visual;

        public void Init(RaceSpline spline, float startDistance, float baseSpeed, float lateral, Transform visual)
        {
            _spline = spline;
            _startOffset = startDistance;
            _baseSpeed = baseSpeed;
            _lateral = lateral;
            _visual = visual;
            Distance = startDistance;
            _laneWobble = Random.Range(0f, 10f);
        }

        public void Tick(float dt, float playerDistance)
        {
            if (_spline == null) return;

            float gap = Distance - playerDistance;
            float rubber = Mathf.Clamp(-gap * 0.012f, -5.5f, 6.5f);
            float speed = Locked ? 0f : Mathf.Max(6f, _baseSpeed + rubber);

            Distance += speed * dt;
            SpeedKph = speed * 3.6f;

            float d = Distance;
            Vector3 point = _spline.PointAtDistance(d);
            Vector3 tangent = _spline.TangentAtDistance(d);
            Vector3 side = Vector3.Cross(Vector3.up, tangent).normalized;

            float wobble = Mathf.Sin((d * 0.02f) + _laneWobble) * 1.1f;
            Vector3 target = point + side * (_lateral + wobble);

            transform.position = new Vector3(target.x, target.y + 0.05f, target.z);

            Vector3 lookDir = tangent;
            if (lookDir.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.Slerp(transform.rotation,
                    Quaternion.LookRotation(lookDir, Vector3.up), Mathf.Clamp01(dt * 6f));

            if (_visual != null)
                _visual.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Clamp((_lateral + wobble) * 1.5f, -6f, 6f));
        }
    }
}
