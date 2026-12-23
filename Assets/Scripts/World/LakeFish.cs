using UnityEngine;

namespace LastLift.World
{
    /// <summary>
    /// A live fish in the lake: swims a slow ellipse around its home point,
    /// yaws to face the direction of travel, bobs gently with the current and
    /// wags side to side so the school reads as alive.
    /// </summary>
    public class LakeFish : MonoBehaviour
    {
        public Vector3 Center;
        public float Radius = 4f;
        public float Speed = 0.35f;   // radians per second
        public float Phase;
        public float BobAmp = 0.10f;

        Vector3 _prev;

        void Update()
        {
            float a = Phase + Time.time * Speed;
            Vector3 p = Center + new Vector3(
                Mathf.Cos(a) * Radius,
                Mathf.Sin(a * 1.7f + Phase) * BobAmp,
                Mathf.Sin(a) * Radius * 0.72f);
            transform.position = p;

            Vector3 dir = p - _prev;
            dir.y = 0f;
            if (dir.sqrMagnitude > 1e-7f)
            {
                var look = Quaternion.LookRotation(dir.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, look,
                                                      Time.deltaTime * 4f);
                // gentle body roll into the turn
                float roll = Mathf.Sin(Time.time * 6f + Phase) * 4f;
                transform.rotation *= Quaternion.Euler(0f, 0f, roll);
            }
            _prev = p;
        }
    }
}
