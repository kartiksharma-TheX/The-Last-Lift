using UnityEngine;

namespace Apex.Physics
{
    public enum SurfaceType { Asphalt, Concrete, Tunnel, Wet, Sand, Snow, Grass, Gravel, Ramp }

    /// <summary>
    /// Raycasts down to resolve the driving surface. Track pieces carry a
    /// SurfaceTag component (or tag); anything else defaults to Asphalt.
    /// </summary>
    public class SurfaceDetector : MonoBehaviour
    {
        [SerializeField] private float _rayLength = 1.6f;
        [SerializeField] private LayerMask _groundMask = ~0;

        public SurfaceType CurrentSurface { get; private set; } = SurfaceType.Asphalt;
        public float GripMultiplier { get; private set; } = 1f;
        public float RollingMultiplier { get; private set; } = 1f;
        public bool IsGrounded { get; private set; }
        public Vector3 GroundNormal { get; private set; } = Vector3.up;
        public RaycastHit LastHit { get; private set; }

        public void UpdateSurface(Vector3 origin)
        {
            if (UnityEngine.Physics.Raycast(origin, Vector3.down, out var hit, _rayLength, _groundMask))
            {
                IsGrounded = true;
                GroundNormal = hit.normal;
                LastHit = hit;
                Resolve(hit.collider.gameObject);
            }
            else
            {
                IsGrounded = false;
                GroundNormal = Vector3.up;
                CurrentSurface = SurfaceType.Asphalt;
                GripMultiplier = 1f;
                RollingMultiplier = 1f;
            }
        }

        private void Resolve(GameObject go)
        {
            var tag = go.GetComponent<SurfaceTag>();
            SurfaceType type = tag != null ? tag.Surface : SurfaceTypeFromTag(go.tag);
            CurrentSurface = type;
            switch (type)
            {
                case SurfaceType.Asphalt: GripMultiplier = 1f; RollingMultiplier = 1f; break;
                case SurfaceType.Concrete: GripMultiplier = 0.97f; RollingMultiplier = 1.02f; break;
                case SurfaceType.Tunnel: GripMultiplier = 1f; RollingMultiplier = 1f; break;
                case SurfaceType.Wet: GripMultiplier = 0.82f; RollingMultiplier = 1.05f; break;
                case SurfaceType.Sand: GripMultiplier = 0.68f; RollingMultiplier = 1.6f; break;
                case SurfaceType.Snow: GripMultiplier = 0.72f; RollingMultiplier = 1.35f; break;
                case SurfaceType.Grass: GripMultiplier = 0.6f; RollingMultiplier = 1.9f; break;
                case SurfaceType.Gravel: GripMultiplier = 0.78f; RollingMultiplier = 1.4f; break;
                case SurfaceType.Ramp: GripMultiplier = 1f; RollingMultiplier = 0.9f; break;
            }
        }

        private static SurfaceType SurfaceTypeFromTag(string tag)
        {
            switch (tag)
            {
                case "Sand": return SurfaceType.Sand;
                case "Snow": return SurfaceType.Snow;
                case "Grass": return SurfaceType.Grass;
                case "Wet": return SurfaceType.Wet;
                case "Ramp": return SurfaceType.Ramp;
                default: return SurfaceType.Asphalt;
            }
        }
    }

    /// <summary>Attach to track/ground pieces to declare their surface.</summary>
    public class SurfaceTag : MonoBehaviour
    {
        public SurfaceType Surface = SurfaceType.Asphalt;
    }
}
