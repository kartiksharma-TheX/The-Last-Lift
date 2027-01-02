using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Apex.Editor
{
    /// <summary>
    /// Procedural track textures (#27): tileable value-noise detail maps for
    /// asphalt + ground, generated once and baked to PNG assets shared by all
    /// race scenes (Unity compresses them at build time). Tests and ad-hoc
    /// builds use the identical in-memory fallback when baked files are
    /// absent. Deterministic seeds — every build looks the same.
    /// </summary>
    public static class TrackTextures
    {
        public const string BakedDir = "Assets/APEX/Art/Textures/Baked";
        public const int AsphaltSize = 1024;
        public const int GroundSize = 512;

        private static readonly Dictionary<string, Texture2D> _mem =
            new Dictionary<string, Texture2D>();

        public static Texture2D AsphaltDetail() =>
            Get("asphalt_detail", AsphaltSize, 4101u, PaintAsphalt);

        public static Texture2D GroundDetail() =>
            Get("ground_detail", GroundSize, 4202u, PaintGround);

        private delegate float Painter(int x, int y, int size, uint seed);

        private static Texture2D Get(string name, int size, uint seed, Painter paint)
        {
            var baked = AssetDatabase.LoadAssetAtPath<Texture2D>($"{BakedDir}/{name}.png");
            if (baked != null) return baked;
            if (_mem.TryGetValue(name, out var tex)) return tex;
            tex = Generate(size, seed, paint);
            tex.name = name;
            _mem[name] = tex;
            return tex;
        }

        /// <summary>Writes missing baked PNGs (called before scene baking).</summary>
        public static void EnsureBakedAssets()
        {
            if (!AssetDatabase.IsValidFolder(BakedDir))
            {
                Directory.CreateDirectory(BakedDir);
                AssetDatabase.Refresh();
            }
            Bake("asphalt_detail", AsphaltSize, 4101u, PaintAsphalt);
            Bake("ground_detail", GroundSize, 4202u, PaintGround);
            AssetDatabase.Refresh();
        }

        private static void Bake(string name, int size, uint seed, Painter paint)
        {
            string path = $"{BakedDir}/{name}.png";
            if (File.Exists(path)) return;
            var tex = Generate(size, seed, paint);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        private static Texture2D Generate(int size, uint seed, Painter paint)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float v = paint(x, y, size, seed);
                    px[y * size + x] = new Color(v, v, v, 1f);
                }
            tex.SetPixels(px);
            tex.Apply(true);
            return tex;
        }

        private static float PaintAsphalt(int x, int y, int size, uint seed)
        {
            // Mid-grey aggregate: soft blotches + per-pixel speckle (wrapped: tileable).
            float nx = x / (float)size, ny = y / (float)size;
            float blotch = Fbm(nx, ny, seed, 4, 6);
            float grain = Hash(x, y, seed ^ 0x9e37u);
            return Mathf.Clamp01(0.42f + blotch * 0.30f + (grain - 0.5f) * 0.22f);
        }

        private static float PaintGround(int x, int y, int size, uint seed)
        {
            // Gentle large-scale mottling; track color provides the hue.
            float nx = x / (float)size, ny = y / (float)size;
            float mottle = Fbm(nx, ny, seed, 3, 4);
            float grain = Hash(x, y, seed ^ 0x51f7u);
            return Mathf.Clamp01(0.55f + mottle * 0.30f + (grain - 0.5f) * 0.12f);
        }

        /// <summary>Tileable fractal value noise in [-0.5, 0.5]-ish.</summary>
        private static float Fbm(float nx, float ny, uint seed, int octaves, int cells)
        {
            float sum = 0f, amp = 0.5f, total = 0f;
            int freq = cells;
            for (int o = 0; o < octaves; o++)
            {
                sum += (ValueNoise(nx * freq, ny * freq, seed + (uint)o * 101u, freq) - 0.5f) * amp;
                total += amp;
                amp *= 0.5f;
                freq *= 2;
            }
            return sum / total;
        }

        private static float ValueNoise(float x, float y, uint seed, int period)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float xf = x - xi, yf = y - yi;
            float u = xf * xf * (3f - 2f * xf);
            float v = yf * yf * (3f - 2f * yf);
            // Wrapped lattice: noise coord freq meets 0 seamlessly.
            int x0 = ((xi % period) + period) % period;
            int y0 = ((yi % period) + period) % period;
            int x1 = (x0 + 1) % period;
            int y1 = (y0 + 1) % period;
            float a = Hash(x0, y0, seed);
            float b = Hash(x1, y0, seed);
            float c = Hash(x0, y1, seed);
            float d = Hash(x1, y1, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);
        }

        private static float Hash(float x, float y, uint seed)
        {
            uint h = (uint)(x * 374761393f + y * 668265263f) + seed * 974634211u;
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (h & 0xffffff) / (float)0x1000000;
        }
    }
}
