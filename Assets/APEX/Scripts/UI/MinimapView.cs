using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Apex.Racing;

namespace Apex.UI
{
    /// <summary>
    /// Vector mini-map drawn from the TrackPath polyline: track outline,
    /// player dot, rival dots. Custom UGUI graphic, resolution-independent.
    /// </summary>
    public class MinimapView : MaskableGraphic
    {
        [SerializeField] private TrackPath _path;
        [SerializeField] private Color _trackColor = new Color(1f, 1f, 1f, 0.85f);
        [SerializeField] private Color _playerColor = new Color(0.2f, 1f, 0.4f);
        [SerializeField] private Color _rivalColor = new Color(1f, 0.3f, 0.3f);
        [SerializeField] private float _lineWidth = 3f;
        [SerializeField] private float _dotRadius = 5f;
        [SerializeField] private int _samples = 128;

        private readonly List<Vector2> _pts = new List<Vector2>(160);
        private Vector2 _min, _max;

        protected override void Awake()
        {
            base.Awake();
            if (_path == null) _path = FindObjectOfType<TrackPath>();
        }

        /// <summary>Cached path points (tests).</summary>
        public int PointCount => _pts.Count;

        /// <summary>Test/editor injection without a live scene path.</summary>
        public void BindPath(TrackPath path)
        {
            _path = path;
            Rebuild();
        }

        public void Rebuild()
        {
            _pts.Clear();
            if (_path == null || _path.TotalLength <= 0f) { SetVerticesDirty(); return; }
            _min = new Vector2(float.MaxValue, float.MaxValue);
            _max = new Vector2(float.MinValue, float.MinValue);
            for (int i = 0; i < _samples; i++)
            {
                Vector3 p = _path.GetPointAtDistance(_path.TotalLength * i / _samples);
                Vector2 v = new Vector2(p.x, p.z);
                _pts.Add(v);
                _min = Vector2.Min(_min, v);
                _max = Vector2.Max(_max, v);
            }
            SetVerticesDirty();
        }

        private void Update()
        {
            if (isActiveAndEnabled && _pts.Count > 0) SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_pts.Count < 2) return;
            Rect r = GetPixelAdjustedRect();
            Vector2 size = _max - _min;
            if (size.x < 1f) size.x = 1f;
            if (size.y < 1f) size.y = 1f;
            float scale = Mathf.Min((r.width - 16f) / size.x, (r.height - 16f) / size.y);

            Vector2 Map(Vector2 p)
            {
                Vector2 n = (p - _min - size * 0.5f) * scale;
                return r.center + new Vector2(n.x, n.y);
            }

            // Track polyline as quads.
            for (int i = 0; i < _pts.Count; i++)
            {
                Vector2 a = Map(_pts[i]);
                Vector2 b = Map(_pts[(i + 1) % _pts.Count]);
                DrawLine(vh, a, b, _lineWidth, _trackColor);
            }

            // Racer dots.
            var race = RaceManager.Instance;
            if (race != null)
            {
                foreach (var car in race.Racers)
                {
                    if (car == null) continue;
                    Vector3 wp = car.transform.position;
                    Vector2 d = Map(new Vector2(wp.x, wp.z));
                    DrawDot(vh, d, _dotRadius, car.RacerIndex == 0 ? _playerColor : _rivalColor);
                }
            }
        }

        private static void DrawLine(VertexHelper vh, Vector2 a, Vector2 b, float w, Color c)
        {
            Vector2 dir = (b - a).normalized;
            Vector2 n = new Vector2(-dir.y, dir.x) * w * 0.5f;
            int i = vh.currentVertCount;
            AddVert(vh, a + n, c); AddVert(vh, b + n, c);
            AddVert(vh, b - n, c); AddVert(vh, a - n, c);
            vh.AddTriangle(i, i + 1, i + 2);
            vh.AddTriangle(i, i + 2, i + 3);
        }

        private static void DrawDot(VertexHelper vh, Vector2 c, float rad, Color col)
        {
            int start = vh.currentVertCount;
            AddVert(vh, c, col);
            const int seg = 10;
            for (int i = 0; i <= seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f;
                AddVert(vh, c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rad, col);
            }
            for (int i = 0; i < seg; i++)
                vh.AddTriangle(start, start + 1 + i, start + 2 + i);
        }

        private static void AddVert(VertexHelper vh, Vector2 p, Color c)
        {
            vh.AddVert(new Vector3(p.x, p.y, 0), c, Vector2.zero);
        }
    }
}
