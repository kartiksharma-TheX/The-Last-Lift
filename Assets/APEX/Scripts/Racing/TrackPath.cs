using System.Collections.Generic;
using UnityEngine;

namespace Apex.Racing
{
    /// <summary>
    /// Defines the drivable racing line backbone: ordered waypoints with an
    /// arc-length table. Provides projection (world -> distance/lateral),
    /// point/tangent lookup, curvature lookahead for AI braking, and editor
    /// validation. Works for loops and point-to-point sprints.
    /// </summary>
    public class TrackPath : MonoBehaviour
    {
        [SerializeField] private List<Transform> _waypoints = new List<Transform>();
        [SerializeField] private bool _isLoop = true;
        [SerializeField] private float _trackHalfWidth = 9f;
        [SerializeField] private int _smoothingPasses = 2;

        private Vector3[] _points;
        private float[] _cumulative;
        private float _totalLength;

        public float TotalLength => _totalLength;
        public bool IsLoop => _isLoop;
        public float TrackHalfWidth => _trackHalfWidth;
        public int PointCount => _points != null ? _points.Length : 0;

        private void Awake() => Rebuild();

        public void Rebuild()
        {
            _waypoints.RemoveAll(w => w == null);
            int n = _waypoints.Count;
            if (n < 4)
            {
                Debug.LogError("[APEX] TrackPath needs at least 4 waypoints.");
                _points = new Vector3[0];
                _cumulative = new float[0];
                _totalLength = 0f;
                return;
            }
            _points = new Vector3[n];
            for (int i = 0; i < n; i++) _points[i] = _waypoints[i].position;

            for (int p = 0; p < _smoothingPasses; p++)
                ChaikinSmooth();

            _cumulative = new float[_points.Length + 1];
            _totalLength = 0f;
            for (int i = 0; i < _points.Length; i++)
            {
                _cumulative[i] = _totalLength;
                int j = (i + 1) % _points.Length;
                if (!_isLoop && i == _points.Length - 1) break;
                _totalLength += Vector3.Distance(_points[i], _points[j]);
            }
            _cumulative[_points.Length] = _totalLength;
        }

        private void ChaikinSmooth()
        {
            int n = _points.Length;
            var outPts = new List<Vector3>(n * 2);
            int count = _isLoop ? n : n - 1;
            for (int i = 0; i < count; i++)
            {
                Vector3 a = _points[i];
                Vector3 b = _points[(i + 1) % n];
                outPts.Add(Vector3.Lerp(a, b, 0.25f));
                outPts.Add(Vector3.Lerp(a, b, 0.75f));
            }
            if (!_isLoop) { outPts.Insert(0, _points[0]); outPts.Add(_points[n - 1]); }
            _points = outPts.ToArray();
        }

        public struct Projection
        {
            public float Distance;   // arc length along path
            public float Lateral;    // + right of travel dir
            public Vector3 Closest;
            public Vector3 Tangent;
            public int Segment;
        }

        /// <summary>Project a world position onto the path. O(segments).</summary>
        public Projection Project(Vector3 pos)
        {
            var proj = new Projection();
            if (_points == null || _points.Length < 2) return proj;
            float best = float.MaxValue;
            int segCount = _isLoop ? _points.Length : _points.Length - 1;
            for (int i = 0; i < segCount; i++)
            {
                Vector3 a = _points[i];
                Vector3 b = _points[(i + 1) % _points.Length];
                Vector3 ab = b - a;
                float lenSq = ab.sqrMagnitude;
                if (lenSq < 1e-6f) continue;
                float t = Mathf.Clamp01(Vector3.Dot(pos - a, ab) / lenSq);
                Vector3 c = a + ab * t;
                float d = (pos - c).sqrMagnitude;
                if (d < best)
                {
                    best = d;
                    proj.Closest = c;
                    proj.Segment = i;
                    proj.Distance = _cumulative[i] + Mathf.Sqrt(lenSq) * t;
                    proj.Tangent = ab.normalized;
                }
            }
            Vector3 toPos = pos - proj.Closest;
            proj.Lateral = Vector3.Dot(toPos, Vector3.Cross(Vector3.up, proj.Tangent).normalized);
            return proj;
        }

        public Vector3 GetPointAtDistance(float distance)
        {
            float d = Wrap(distance);
            int seg = FindSegment(d);
            int next = (seg + 1) % _points.Length;
            float segLen = Mathf.Max(0.001f, _cumulative[seg + 1] - _cumulative[seg]);
            float t = (d - _cumulative[seg]) / segLen;
            return Vector3.Lerp(_points[seg], _points[next], t);
        }

        public Vector3 GetTangentAtDistance(float distance)
        {
            float d = Wrap(distance);
            int seg = FindSegment(d);
            int next = (seg + 1) % _points.Length;
            return (_points[next] - _points[seg]).normalized;
        }

        /// <summary>Max turning angle (degrees) over a lookahead window; AI braking input.</summary>
        public float MaxCurvatureAhead(float distance, float lookahead)
        {
            float maxAngle = 0f;
            Vector3 prev = GetTangentAtDistance(distance);
            int steps = Mathf.Max(2, Mathf.RoundToInt(lookahead / 12f));
            for (int i = 1; i <= steps; i++)
            {
                Vector3 t = GetTangentAtDistance(distance + lookahead * i / steps);
                maxAngle = Mathf.Max(maxAngle, Vector3.Angle(prev, t));
                prev = t;
            }
            return maxAngle;
        }

        private float Wrap(float d)
        {
            if (_totalLength <= 0f) return 0f;
            if (_isLoop) { d %= _totalLength; if (d < 0f) d += _totalLength; return d; }
            return Mathf.Clamp(d, 0f, _totalLength);
        }

        private int FindSegment(float d)
        {
            int lo = 0, hi = _points.Length - 1;
            while (lo < hi)
            {
                int mid = (lo + hi + 1) / 2;
                if (_cumulative[mid] <= d) lo = mid; else hi = mid - 1;
            }
            return Mathf.Min(lo, _points.Length - 1);
        }

#if UNITY_EDITOR
        public void EditorSetWaypoints(List<Transform> wps) { _waypoints = wps; Rebuild(); }
        public void EditorSetShape(bool isLoop, float halfWidth)
        {
            // No Rebuild: waypoints arrive next and rebuild then (avoids a
            // spurious needs-4-waypoints error during scene baking).
            _isLoop = isLoop;
            _trackHalfWidth = halfWidth;
        }
        public List<string> Validate()
        {
            var issues = new List<string>();
            if (_waypoints.Count < 4) issues.Add("Need at least 4 waypoints.");
            if (_totalLength < 200f) issues.Add($"Track suspiciously short ({_totalLength:F0}m).");
            if (_isLoop && _points.Length > 1)
            {
                float gap = Vector3.Distance(_points[_points.Length - 1], _points[0]);
                if (gap > 60f) issues.Add($"Loop closure gap too large ({gap:F0}m).");
            }
            return issues;
        }

        private void OnDrawGizmos()
        {
            if (_points == null || _points.Length < 2) return;
            Gizmos.color = Color.cyan;
            int segCount = _isLoop ? _points.Length : _points.Length - 1;
            for (int i = 0; i < segCount; i++)
                Gizmos.DrawLine(_points[i] + Vector3.up, _points[(i + 1) % _points.Length] + Vector3.up);
        }
#endif
    }
}
