using UnityEngine;

namespace PhoenixDynasty.Core
{
    /// <summary>
    /// Seamless value noise. Everything in the world - riverbanks, terrain relief,
    /// texture detail, cloud shapes - comes out of here, so nothing has to be
    /// shipped as an image or a mesh.
    /// </summary>
    public static class MathNoise
    {
        public static int Mod(int a, int m)
        {
            int r = a % m;
            return r < 0 ? r + m : r;
        }

        public static float Hash01(int x, int y, int seed)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + seed * 1442695041;
                h = (h ^ (h >> 13)) * 1274126177;
                h ^= h >> 16;
                return (h & 0x7FFFFFFF) / 2147483647f;
            }
        }

        static float Smooth(float t) { return t * t * (3f - 2f * t); }

        /// <summary>Non-tiling value noise.</summary>
        public static float Value(float x, float y, int seed)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float xf = x - xi, yf = y - yi;
            float u = Smooth(xf), v = Smooth(yf);
            float a = Hash01(xi, yi, seed);
            float b = Hash01(xi + 1, yi, seed);
            float c = Hash01(xi, yi + 1, seed);
            float d = Hash01(xi + 1, yi + 1, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);
        }

        /// <summary>Tileable value noise: repeats exactly every `period` units.</summary>
        public static float TileValue(float x, float y, int period, int seed)
        {
            if (period < 1) period = 1;
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float xf = x - xi, yf = y - yi;
            float u = Smooth(xf), v = Smooth(yf);

            int x0 = Mod(xi, period), x1 = Mod(xi + 1, period);
            int y0 = Mod(yi, period), y1 = Mod(yi + 1, period);

            float a = Hash01(x0, y0, seed);
            float b = Hash01(x1, y0, seed);
            float c = Hash01(x0, y1, seed);
            float d = Hash01(x1, y1, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);
        }

        public static float Fbm(float x, float y, int octaves, int seed)
        {
            float sum = 0f, amp = 0.5f, freq = 1f, norm = 0f;
            for (int i = 0; i < octaves; i++)
            {
                sum += Value(x * freq, y * freq, seed + i * 131) * amp;
                norm += amp;
                amp *= 0.5f;
                freq *= 2f;
            }
            return norm > 0f ? sum / norm : 0f;
        }

        public static float TileFbm(float x, float y, int period, int octaves, int seed)
        {
            float sum = 0f, amp = 0.5f, freq = 1f, norm = 0f;
            for (int i = 0; i < octaves; i++)
            {
                sum += TileValue(x * freq, y * freq, Mathf.Max(1, Mathf.RoundToInt(period * freq)), seed + i * 977) * amp;
                norm += amp;
                amp *= 0.5f;
                freq *= 2f;
            }
            return norm > 0f ? sum / norm : 0f;
        }

        /// <summary>Ridged multifractal - sharp mountain crests instead of soft hills.</summary>
        public static float Ridged(float x, float y, int octaves, int seed)
        {
            float sum = 0f, amp = 0.5f, freq = 1f, norm = 0f;
            for (int i = 0; i < octaves; i++)
            {
                float n = 1f - Mathf.Abs(Value(x * freq, y * freq, seed + i * 57) * 2f - 1f);
                sum += n * n * amp;
                norm += amp;
                amp *= 0.5f;
                freq *= 2f;
            }
            return norm > 0f ? sum / norm : 0f;
        }
    }
}
