using System.Collections.Generic;
using UnityEngine;

namespace PhoenixDynasty.World
{
    /// <summary>
    /// Closed Catmull-Rom circuit with an arc-length table. Everything positions
    /// itself from this: the road mesh, rails, banks, AI racing lines and lap logic.
    /// </summary>
    public class RaceSpline
    {
        public readonly Vector3[] ControlPoints;
        public readonly Vector3[] Samples;
        public readonly float[] Distances;
        public readonly float Length;

        const int SamplesPerSegment = 24;
        const int SearchSamples = 256;
        readonly Vector3[] _searchPoints;

        public RaceSpline(Vector3[] controlPoints)
        {
            ControlPoints = controlPoints;
            int n = controlPoints.Length;
            int total = n * SamplesPerSegment;

            Samples = new Vector3[total];
            Distances = new float[total];

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)total;
                Samples[i] = Evaluate(t);
            }

            float acc = 0f;
            for (int i = 0; i < total; i++)
            {
                Distances[i] = acc;
                int next = (i + 1) % total;
                acc += Vector3.Distance(Samples[i], Samples[next]);
            }
            Length = acc;

            // coarse cloud used for fast nearest-point queries on terrain vertices
            _searchPoints = new Vector3[SearchSamples];
            for (int i = 0; i < SearchSamples; i++)
                _searchPoints[i] = Samples[Mathf.RoundToInt(i / (float)SearchSamples * total) % total];
        }

        static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;
            return 0.5f * ((2f * p1) + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        public Vector3 Evaluate(float t)
        {
            int n = ControlPoints.Length;
            t = Mathf.Repeat(t, 1f);
            float seg = t * n;
            int i = Mathf.FloorToInt(seg);
            float f = seg - i;

            Vector3 p0 = ControlPoints[Mathf.Abs((i - 1 + n) % n)];
            Vector3 p1 = ControlPoints[i % n];
            Vector3 p2 = ControlPoints[(i + 1) % n];
            Vector3 p3 = ControlPoints[(i + 2) % n];

            return CatmullRom(p0, p1, p2, p3, f);
        }

        public Vector3 TangentAt(float t)
        {
            const float e = 0.0008f;
            Vector3 a = Evaluate(t - e);
            Vector3 b = Evaluate(t + e);
            Vector3 d = b - a;
            if (d.sqrMagnitude < 1e-8f) return Vector3.forward;
            return d.normalized;
        }

        public Vector3 PointAtDistance(float distance)
        {
            distance = Mathf.Repeat(distance, Mathf.Max(Length, 1f));
            int lo = 0, hi = Distances.Length - 1;
            while (lo < hi)
            {
                int mid = (lo + hi + 1) >> 1;
                if (Distances[mid] <= distance) lo = mid; else hi = mid - 1;
            }
            return Samples[lo];
        }

        public Vector3 TangentAtDistance(float distance)
        {
            Vector3 a = PointAtDistance(distance - 2f);
            Vector3 b = PointAtDistance(distance + 2f);
            Vector3 d = b - a;
            return d.sqrMagnitude < 1e-6f ? Vector3.forward : d.normalized;
        }

        /// <summary>Nearest centreline point. Used by terrain shaping and lap logic.</summary>
        public void NearestInfo(Vector3 worldPos, out float distance, out float roadHeight, out float side)
        {
            float best = float.MaxValue;
            int bestIndex = 0;

            for (int i = 0; i < _searchPoints.Length; i++)
            {
                Vector3 p = _searchPoints[i];
                float dx = p.x - worldPos.x;
                float dz = p.z - worldPos.z;
                float d = dx * dx + dz * dz;
                if (d < best) { best = d; bestIndex = i; }
            }

            // refine locally at full sample resolution
            int n = Samples.Length;
            int center = Mathf.RoundToInt(bestIndex / (float)SearchSamples * n) % n;
            int window = Mathf.Max(2, n / SearchSamples);

            for (int k = -window; k <= window; k++)
            {
                int idx = Mathf.Abs((center + k + n) % n);
                Vector3 p = Samples[idx];
                float dx = p.x - worldPos.x;
                float dz = p.z - worldPos.z;
                float d = dx * dx + dz * dz;
                if (d < best) { best = d; bestIndex = idx; }
            }

            int finalIdx = Mathf.Abs(bestIndex % n);
            Vector3 nearest = Samples[finalIdx];

            Vector3 tangent = TangentAtDistance(Distances[finalIdx]);
            Vector3 sideDir = Vector3.Cross(Vector3.up, tangent);
            Vector3 offset = worldPos - nearest;
            side = Mathf.Sign(Vector3.Dot(offset, sideDir));

            distance = Mathf.Sqrt(best);
            roadHeight = nearest.y;
        }

        /// <summary>Index into Samples of the nearest centreline point (lap tracking).</summary>
        public int NearestIndex(Vector3 worldPos)
        {
            float best = float.MaxValue;
            int bestSearch = 0;

            for (int i = 0; i < _searchPoints.Length; i++)
            {
                Vector3 p = _searchPoints[i];
                float dx = p.x - worldPos.x;
                float dz = p.z - worldPos.z;
                float d = dx * dx + dz * dz;
                if (d < best) { best = d; bestSearch = i; }
            }

            int n = Samples.Length;
            int center = Mathf.RoundToInt(bestSearch / (float)SearchSamples * n) % n;
            int window = Mathf.Max(2, n / SearchSamples);
            int bestIndex = center;

            for (int k = -window; k <= window; k++)
            {
                int idx = Mathf.Abs((center + k + n) % n);
                Vector3 p = Samples[idx];
                float dx = p.x - worldPos.x;
                float dz = p.z - worldPos.z;
                float d = dx * dx + dz * dz;
                if (d < best) { best = d; bestIndex = idx; }
            }

            return Mathf.Abs(bestIndex % n);
        }

        public float DistanceToRoad(Vector3 worldPos)
        {
            float d, h, s;
            NearestInfo(worldPos, out d, out h, out s);
            return d;
        }

        public Vector3 StartPoint { get { return Samples[0]; } }
        public Vector3 StartTangent { get { return TangentAtDistance(0f); } }
    }
}
