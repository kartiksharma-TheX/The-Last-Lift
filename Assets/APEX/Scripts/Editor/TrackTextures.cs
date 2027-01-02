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

        public const int BlossomSize = 256;
        public const int BarkSize = 256;
        public const int FrondSize = 256;

        public static Texture2D BlossomSprite() =>
            GetRgba("blossom_sprite", BlossomSize, 4301u, PaintBlossom);

        public static Texture2D FrondSprite() =>
            GetRgba("frond_sprite", FrondSize, 4501u, PaintFrond);

        public static Texture2D BarkDetail() =>
            Get("bark_detail", BarkSize, 4401u, PaintBark);

        private delegate float Painter(int x, int y, int size, uint seed);
        private delegate Color RgbaPainter(int x, int y, int size, uint seed);

        private static Texture2D Get(string name, int size, uint seed, Painter paint)
        {
            var baked = AssetDatabase.LoadAssetAtPath<Texture2D>($"{BakedDir}/{name}.png");
            if (baked != null) return baked;
            if (_mem.TryGetValue(name, out var tex)) return tex;
            tex = Generate(size, seed, paint);
            tex.name = "APEX_" + name; // marks the readable in-memory path
            _mem[name] = tex;
            return tex;
        }

        private static Texture2D GetRgba(string name, int size, uint seed, RgbaPainter paint)
        {
            var baked = AssetDatabase.LoadAssetAtPath<Texture2D>($"{BakedDir}/{name}.png");
            if (baked != null) return baked;
            if (_mem.TryGetValue(name, out var tex)) return tex;
            tex = GenerateRgba(size, seed, paint);
            tex.name = "APEX_" + name;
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
            Bake("bark_detail", BarkSize, 4401u, PaintBark);
            BakeRgba("blossom_sprite", BlossomSize, 4301u, PaintBlossom);
            BakeRgba("frond_sprite", FrondSize, 4501u, PaintFrond);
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

        private static void BakeRgba(string name, int size, uint seed, RgbaPainter paint)
        {
            string path = $"{BakedDir}/{name}.png";
            if (File.Exists(path)) return;
            var tex = GenerateRgba(size, seed, paint);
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

        private static Texture2D GenerateRgba(int size, uint seed, RgbaPainter paint)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    px[y * size + x] = paint(x, y, size, seed);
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

        private struct Blossom
        {
            public float X, Y, R, Rot;
        }

        private static Blossom[] _blossomLayout;
        private static uint _blossomSeed;

        private static Blossom[] BlossomLayout(uint seed)
        {
            if (_blossomLayout != null && _blossomSeed == seed) return _blossomLayout;
            var rng = new System.Random((int)seed);
            var layout = new Blossom[16];
            for (int i = 0; i < layout.Length; i++)
            {
                // Clumped center, sparse edges: organic cluster, clean card rim.
                float spread = i < 10 ? 0.22f : 0.36f;
                float gx = ((float)rng.NextDouble() + (float)rng.NextDouble() - 1f) * spread;
                float gy = ((float)rng.NextDouble() + (float)rng.NextDouble() - 1f) * spread;
                layout[i] = new Blossom
                {
                    X = 0.5f + gx,
                    Y = 0.5f + gy,
                    R = 0.055f + (float)rng.NextDouble() * 0.075f,
                    Rot = (float)rng.NextDouble() * Mathf.PI * 2f,
                };
            }
            _blossomLayout = layout;
            _blossomSeed = seed;
            return layout;
        }

        private static Color PaintBlossom(int x, int y, int size, uint seed)
        {
            float nx = (x + 0.5f) / size, ny = (y + 0.5f) / size;
            float best = 0f;
            Color tint = new Color(1f, 1f, 1f, 0f);
            foreach (var f in BlossomLayout(seed))
            {
                float dx = nx - f.X, dy = ny - f.Y;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float edge = f.R * 1.7f;
                if (dist >= edge) continue;
                float ang = Mathf.Atan2(dy, dx) - f.Rot;
                // Five petals: radius breathes with angle, notched tips.
                float petal = 0.74f + 0.26f * Mathf.Cos(ang * 5f);
                float t = Mathf.Clamp01(1f - dist / (f.R * petal * 1.7f));
                float cover = Mathf.Clamp01(t / 0.22f);
                if (cover <= best) continue;
                best = cover;
                float core = Mathf.Clamp01(1f - dist / (f.R * 0.55f));
                // Pale rim -> pink mid -> deep heart + cream stamen dots.
                Color c = new Color(1f, 0.86f, 0.92f);
                c = Color.Lerp(c, new Color(1f, 0.62f, 0.78f), Mathf.Clamp01(1f - t));
                c = Color.Lerp(c, new Color(0.88f, 0.38f, 0.60f), core * core);
                float dots = 0f;
                for (int k = 0; k < 5; k++)
                {
                    float da = f.Rot + k * Mathf.PI * 2f / 5f;
                    float sx = f.X + Mathf.Cos(da) * f.R * 0.30f - nx;
                    float sy = f.Y + Mathf.Sin(da) * f.R * 0.30f - ny;
                    float dd = Mathf.Sqrt(sx * sx + sy * sy) / f.R;
                    dots = Mathf.Max(dots, Mathf.Clamp01(1f - dd / 0.16f));
                }
                c = Color.Lerp(c, new Color(1f, 0.97f, 0.82f), dots * 0.9f);
                float grain = Hash(x, y, seed ^ 0xB105u);
                c.r = Mathf.Clamp01(c.r + (grain - 0.5f) * 0.05f);
                tint = c;
            }
            // Transparent card corners: the cutout silhouette stays organic.
            float rim = Mathf.Max(Mathf.Abs(nx - 0.5f), Mathf.Abs(ny - 0.5f));
            best *= Mathf.Clamp01((0.5f - rim) / 0.06f);
            tint.a = best;
            return tint;
        }

        private static Color PaintFrond(int x, int y, int size, uint seed)
        {
            // Vertical palm feather: pale rib, barbed blade, pointed tip.
            // White blade takes the material tint; alpha drives the cutout.
            float u = (x + 0.5f) / size, v = (y + 0.5f) / size;
            float w = 0.44f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(v, 0.8f)), 0.75f);
            float across = Mathf.Abs(u - 0.5f);
            if (across >= w) return new Color(0f, 0f, 0f, 0f);
            float rib = 0.028f + 0.022f * (1f - v);
            bool isRib = across < rib;
            float barb = (v * 17f + across * 4f) % 1f;
            if (!isRib && barb < 0.10f) return new Color(0f, 0f, 0f, 0f);
            float edge = Mathf.Clamp01((w - across) / 0.03f);
            Color c = isRib ? new Color(0.82f, 0.92f, 0.66f) : new Color(1f, 1f, 1f);
            c = Color.Lerp(c, new Color(0.95f, 0.85f, 0.55f), Mathf.Clamp01((v - 0.88f) / 0.12f));
            float grain = Hash(x, y, seed ^ 0xF20Du);
            c.g = Mathf.Clamp01(c.g + (grain - 0.5f) * 0.08f);
            c.a = edge;
            return c;
        }

        private static float PaintBark(int x, int y, int size, uint seed)
        {
            // Tileable vertical bark: wavy ridges + strata + crack bands.
            float nx = x / (float)size, ny = y / (float)size;
            float warp = Fbm(nx, ny, seed, 3, 4);
            float ridges = Mathf.Sin(nx * Mathf.PI * 2f * 9f + warp * 5f);
            float strata = Fbm(nx, ny, seed ^ 77u, 4, 6);
            float c = Fbm(nx, ny, seed ^ 913u, 3, 8);
            float crack = Mathf.Clamp01(1f - Mathf.Abs(c - 0.05f) / 0.06f);
            return Mathf.Clamp01(0.55f + ridges * 0.10f + strata * 0.25f - crack * 0.35f);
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
