using UnityEngine;

namespace LastLift.World
{
    /// <summary>
    /// Real water flow for the Doraemon lake: the surface texture and ripple
    /// normal map scroll in two directions at different speeds, giving a
    /// continuous drifting current with moving highlights.
    /// </summary>
    public class LakeWater : MonoBehaviour
    {
        Material _m;
        float _t;

        void Awake()
        {
            var r = GetComponent<Renderer>();
            if (r != null) _m = r.material; // per-instance so offsets don't leak
        }

        void Update()
        {
            if (_m == null) return;
            _t += Time.deltaTime;
            // slow drift one way, faster cross-current the other
            _m.SetTextureOffset("_BaseMap", new Vector2(_t * 0.016f, _t * 0.010f));
            _m.SetTextureOffset("_BumpMap", new Vector2(_t * 0.030f, -_t * 0.021f));
        }
    }
}
