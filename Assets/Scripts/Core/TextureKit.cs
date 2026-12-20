using System;
using UnityEngine;

namespace LastLift.Core
{
    /// <summary>
    /// Deterministic procedural PBR texture generation. No external image assets:
    /// every surface in the game is synthesised from noise on first boot and cached.
    /// All generators take a fixed seed so builds are reproducible.
    /// </summary>
    public static class TextureKit
    {
        public const int Seed = 20291017;

        static System.Random Rng(int salt)
        {
            return new System.Random(Seed + salt);
        }

        static float Fract(float v) { return v - Mathf.Floor(v); }

        static float Hash(int x, int y, int salt)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + salt * 1442695041;
                h = (h ^ (h >> 13)) * 1274126177;
                h = h ^ (h >> 16);
                return (h & 0x7fffffff) / (float)0x7fffffff;
            }
        }

        static float ValueNoise(float x, float y, int salt)
        {
            int xi = Mathf.FloorToInt(x);
            int yi = Mathf.FloorToInt(y);
            float xf = x - xi;
            float yf = y - yi;
            float u = xf * xf * (3f - 2f * xf);
            float v = yf * yf * (3f - 2f * yf);
            float a = Hash(xi, yi, salt);
            float b = Hash(xi + 1, yi, salt);
            float c = Hash(xi, yi + 1, salt);
            float d = Hash(xi + 1, yi + 1, salt);
            return Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);
        }

        static float Fbm(float x, float y, int octaves, int salt, float gain = 0.5f)
        {
            float sum = 0f, amp = 1f, norm = 0f, freq = 1f;
            for (int i = 0; i < octaves; i++)
            {
                sum += ValueNoise(x * freq, y * freq, salt + i * 31) * amp;
                norm += amp;
                amp *= gain;
                freq *= 2f;
            }
            return sum / Mathf.Max(norm, 0.0001f);
        }

        static Texture2D NewTex(int size, string name)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, true, false);
            t.name = name;
            t.wrapMode = TextureWrapMode.Repeat;
            t.filterMode = FilterMode.Trilinear;
            t.anisoLevel = 4;
            return t;
        }

        /// <summary>Scratched brushed stainless steel, as used on the lift cabin walls.</summary>
        public static Texture2D BrushedSteel(int size = 512)
        {
            var t = NewTex(size, "T_Steel_Albedo");
            var px = new Color32[size * size];
            var r = Rng(1);
            var scratchRow = new float[size];
            for (int i = 0; i < size; i++) scratchRow[i] = (float)r.NextDouble();

            for (int y = 0; y < size; y++)
            {
                float vy = y / (float)size;
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    // Vertical brushed streaks
                    float streak = 0.5f + 0.5f * Mathf.Sin((u * 220f + scratchRow[x] * 6f) * Mathf.PI);
                    float micro = Fbm(u * 90f, vy * 2.5f, 3, 7);
                    float grime = Mathf.Pow(Fbm(u * 3.2f, vy * 3.2f, 5, 11), 3.2f) * 0.55f;
                    float finger = Mathf.Pow(Fbm(u * 8f + 4f, vy * 8f, 4, 19), 6f) * 0.35f;

                    float baseV = 0.52f + streak * 0.10f + micro * 0.16f;
                    baseV -= grime * 0.45f;
                    baseV -= finger * 0.30f;
                    baseV = Mathf.Clamp(baseV, 0.10f, 0.92f);

                    // Slight cold blue-green tint of industrial stainless
                    float rr = baseV * 0.97f;
                    float gg = baseV * 1.00f;
                    float bb = baseV * 1.02f;
                    px[y * size + x] = new Color32(
                        (byte)(Mathf.Clamp01(rr) * 255f),
                        (byte)(Mathf.Clamp01(gg) * 255f),
                        (byte)(Mathf.Clamp01(bb) * 255f), 255);
                }
            }
            t.SetPixels32(px);
            t.Apply(true, false);
            return t;
        }

        /// <summary>Poured concrete with water staining — the renovation floors and basement.</summary>
        public static Texture2D Concrete(int size = 512)
        {
            var t = NewTex(size, "T_Concrete_Albedo");
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float vy = y / (float)size;
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float grain = Fbm(u * 40f, vy * 40f, 4, 23);
                    float blotch = Fbm(u * 5f, vy * 5f, 5, 29);
                    float stain = Mathf.Pow(Fbm(u * 2.5f + 9f, vy * 2.5f, 4, 37), 2.4f);
                    float v = 0.34f + grain * 0.20f + blotch * 0.14f - stain * 0.22f;
                    v = Mathf.Clamp(v, 0.06f, 0.78f);
                    px[y * size + x] = new Color32(
                        (byte)(v * 1.00f * 255f),
                        (byte)(v * 0.99f * 255f),
                        (byte)(v * 0.95f * 255f), 255);
                }
            }
            t.SetPixels32(px);
            t.Apply(true, false);
            return t;
        }

        /// <summary>Industrial rubber floor with tread, dirt and dried spills.</summary>
        public static Texture2D RubberFloor(int size = 512)
        {
            var t = NewTex(size, "T_RubberFloor_Albedo");
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float vy = y / (float)size;
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float tread = Mathf.Abs(Mathf.Sin(u * 64f * Mathf.PI)) * 0.5f
                                + Mathf.Abs(Mathf.Sin(vy * 64f * Mathf.PI)) * 0.5f;
                    tread = Mathf.Pow(tread, 3f);
                    float dirt = Fbm(u * 18f, vy * 18f, 4, 41);
                    float v = 0.10f + tread * 0.075f + dirt * 0.07f;
                    v = Mathf.Clamp(v, 0.02f, 0.42f);
                    px[y * size + x] = new Color32(
                        (byte)(v * 0.92f * 255f),
                        (byte)(v * 0.94f * 255f),
                        (byte)(v * 0.98f * 255f), 255);
                }
            }
            t.SetPixels32(px);
            t.Apply(true, false);
            return t;
        }

        /// <summary>Faded wall paint over plasterboard for the residential floors.</summary>
        public static Texture2D PaintedWall(int size = 512, Color? tint = null)
        {
            Color baseTint = tint ?? new Color(0.52f, 0.50f, 0.46f);
            var t = NewTex(size, "T_Wall_Albedo");
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float vy = y / (float)size;
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float orange = Mathf.Pow(Fbm(u * 6f, vy * 6f, 4, 53), 2.6f);
                    float peel = Mathf.Pow(Fbm(u * 26f, vy * 26f, 3, 59), 8f);
                    float v = 0.86f + Fbm(u * 60f, vy * 60f, 3, 61) * 0.10f;
                    v -= orange * 0.34f;
                    v -= peel * 0.22f;
                    v = Mathf.Clamp(v, 0.18f, 1f);
                    px[y * size + x] = new Color32(
                        (byte)(Mathf.Clamp01(baseTint.r * v) * 255f),
                        (byte)(Mathf.Clamp01(baseTint.g * v) * 255f),
                        (byte)(Mathf.Clamp01(baseTint.b * v) * 255f), 255);
                }
            }
            t.SetPixels32(px);
            t.Apply(true, false);
            return t;
        }

        /// <summary>Smudged, tarnished mirror plate. Reflection itself comes from the mirror shader.</summary>
        public static Texture2D TarnishedMirror(int size = 256)
        {
            var t = NewTex(size, "T_Mirror_Albedo");
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float vy = y / (float)size;
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float smudge = Mathf.Pow(Fbm(u * 7f, vy * 7f, 5, 67), 1.6f);
                    float desilver = Mathf.Pow(Fbm(u * 3.5f + 2f, vy * 3.5f, 4, 71), 4f);
                    float v = 0.92f - smudge * 0.30f - desilver * 0.55f;
                    v = Mathf.Clamp(v, 0.10f, 1f);
                    px[y * size + x] = new Color32(
                        (byte)(v * 255f), (byte)(v * 0.99f * 255f), (byte)(v * 1.0f * 255f), 255);
                }
            }
            t.SetPixels32(px);
            t.Apply(true, false);
            return t;
        }

        /// <summary>Derives a tangent-space normal map from any albedo's luminance.</summary>
        public static Texture2D NormalFromHeight(Texture2D src, float strength = 3.5f)
        {
            int size = src.width;
            var px = src.GetPixels32();
            var outPx = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int xl = (x - 1 + size) % size, xr = (x + 1) % size;
                    int yd = (y - 1 + size) % size, yu = (y + 1) % size;
                    float l = px[y * size + xl].r / 255f;
                    float r2 = px[y * size + xr].r / 255f;
                    float d = px[yd * size + x].r / 255f;
                    float up = px[yu * size + x].r / 255f;
                    float dx = (l - r2) * strength;
                    float dy = (d - up) * strength;
                    Vector3 n = new Vector3(dx, dy, 1f).normalized;
                    outPx[y * size + x] = new Color32(
                        (byte)((n.x * 0.5f + 0.5f) * 255f),
                        (byte)((n.y * 0.5f + 0.5f) * 255f),
                        (byte)((n.z * 0.5f + 0.5f) * 255f), 255);
                }
            }
            var t = new Texture2D(size, size, TextureFormat.RGBA32, true, true);
            t.name = src.name + "_Normal";
            t.wrapMode = TextureWrapMode.Repeat;
            t.filterMode = FilterMode.Trilinear;
            t.SetPixels32(outPx);
            t.Apply(true, false);
            return t;
        }

        /// <summary>Soft radial falloff used for light cookies and flashlight beams.</summary>
        public static Texture2D RadialCookie(int size = 256, float power = 2.2f)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false, false);
            t.name = "T_RadialCookie";
            t.wrapMode = TextureWrapMode.Clamp;
            var px = new Color32[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(half, half)) / half;
                    float v = Mathf.Clamp01(1f - Mathf.Pow(d, power));
                    v *= v;
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(v * 255f));
                }
            }
            t.SetPixels32(px);
            t.Apply(false, false);
            return t;
        }

        /// <summary>Film grain / sensor noise tile for the bodycam and cinematic grades.</summary>
        public static Texture2D FilmGrain(int size = 256)
        {
            var t = NewTex(size, "T_FilmGrain");
            var px = new Color32[size * size];
            var r = Rng(97);
            for (int i = 0; i < px.Length; i++)
            {
                float v = (float)r.NextDouble();
                v = 0.5f + (v - 0.5f) * 0.6f;
                byte b = (byte)(Mathf.Clamp01(v) * 255f);
                px[i] = new Color32(b, b, b, 255);
            }
            t.SetPixels32(px);
            t.Apply(false, false);
            return t;
        }
    }
}
