using UnityEngine;

namespace PhoenixDynasty.Core
{
    /// <summary>
    /// Generates every texture at runtime: asphalt, normal maps, roughness maps,
    /// foam, and the HDR equirect sky. No image files in the repo, no import
    /// settings to get wrong, and no texture-memory surprises on device.
    /// </summary>
    public static class TextureKit
    {
        static Texture2D Finish(Texture2D t, bool linear, TextureWrapMode wrap)
        {
            t.wrapMode = wrap;
            t.filterMode = FilterMode.Bilinear;
            t.anisoLevel = 4;
            t.Apply(true, false);
            return t;
        }

        /// <summary>Tileable grayscale noise, sRGB (albedo / detail modulation).</summary>
        public static Texture2D Noise(int size, int seed, int period, int octaves, float contrast = 1f)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true, false);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size * period;
                    float v = y / (float)size * period;
                    float n = MathNoise.TileFbm(u, v, period, octaves, seed);
                    n = Mathf.Clamp01((n - 0.5f) * contrast + 0.5f);
                    byte b = (byte)(n * 255f);
                    px[y * size + x] = new Color32(b, b, b, 255);
                }
            }
            tex.SetPixels32(px);
            return Finish(tex, false, TextureWrapMode.Repeat);
        }

        /// <summary>
        /// Tangent-space normal map from noise. Stored as plain RGB (no DXT5nm
        /// swizzle) because our own shaders decode it - that keeps it correct on
        /// every mobile texture format.
        /// </summary>
        public static Texture2D NormalMap(int size, int seed, float strength, int period, int octaves)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true, true);
            float[] h = new float[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size * period;
                    float v = y / (float)size * period;
                    h[y * size + x] = MathNoise.TileFbm(u, v, period, octaves, seed);
                }

            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float hl = h[y * size + MathNoise.Mod(x - 1, size)];
                    float hr = h[y * size + MathNoise.Mod(x + 1, size)];
                    float hd = h[MathNoise.Mod(y - 1, size) * size + x];
                    float hu = h[MathNoise.Mod(y + 1, size) * size + x];

                    Vector3 n = new Vector3((hl - hr) * strength, (hd - hu) * strength, 1f).normalized;
                    px[y * size + x] = new Color32(
                        (byte)((n.x * 0.5f + 0.5f) * 255f),
                        (byte)((n.y * 0.5f + 0.5f) * 255f),
                        (byte)((n.z * 0.5f + 0.5f) * 255f),
                        255);
                }
            }
            tex.SetPixels32(px);
            return Finish(tex, true, TextureWrapMode.Repeat);
        }

        /// <summary>Roughness map - kills the plastic shine on water and terrain.</summary>
        public static Texture2D Roughness(int size, int seed, float baseRough, float variation)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true, true);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float n = MathNoise.TileFbm(x / (float)size * 8f, y / (float)size * 8f, 8, 4, seed);
                    float r = Mathf.Clamp01(baseRough + (n - 0.5f) * variation);
                    byte b = (byte)(r * 255f);
                    px[y * size + x] = new Color32(b, b, b, 255);
                }
            }
            tex.SetPixels32(px);
            return Finish(tex, true, TextureWrapMode.Repeat);
        }

        /// <summary>Asphalt albedo with painted edge lines and a dashed centre line.</summary>
        public static Texture2D Asphalt(int seed, int width = 256, int height = 512)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, true, false);
            var px = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float u = x / (float)width;
                    float v = y / (float)height;

                    float grain = MathNoise.TileFbm(u * 64f, v * 64f, 64, 4, seed);
                    float patch = MathNoise.TileFbm(u * 6f, v * 6f, 6, 3, seed + 7);
                    float shade = 0.20f + grain * 0.16f + (patch - 0.5f) * 0.08f;

                    float r = shade, g = shade, b = shade;

                    // solid edge lines
                    if (u < 0.035f || u > 0.965f) { r = g = b = 0.86f; }
                    // dashed centre line (8 dashes per tile)
                    else if (Mathf.Abs(u - 0.5f) < 0.012f && (v * 8f) % 1f < 0.55f) { r = g = b = 0.88f; }

                    px[y * width + x] = new Color32(
                        (byte)(Mathf.Clamp01(r) * 255f),
                        (byte)(Mathf.Clamp01(g) * 255f),
                        (byte)(Mathf.Clamp01(b) * 255f),
                        255);
                }
            }
            tex.SetPixels32(px);
            return Finish(tex, false, TextureWrapMode.Repeat);
        }

        /// <summary>Foam / whitewater blob mask for river edges.</summary>
        public static Texture2D Foam(int size, int seed)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true, true);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float n = MathNoise.TileFbm(x / (float)size * 10f, y / (float)size * 10f, 10, 4, seed);
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.52f, 0.78f, n));
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }
            tex.SetPixels32(px);
            return Finish(tex, true, TextureWrapMode.Repeat);
        }

        /// <summary>Soft radial blob - used for contact-style ambient occlusion decals.</summary>
        public static Texture2D RadialSoft(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true, true);
            var px = new Color32[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - half) / half;
                    float dy = (y + 0.5f - half) / half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a * a;
                    px[y * size + x] = new Color32(0, 0, 0, (byte)(a * 255f));
                }
            }
            tex.SetPixels32(px);
            return Finish(tex, true, TextureWrapMode.Clamp);
        }

        /// <summary>
        /// HDR equirectangular golden-hour sky. RGBAHalf so the sun disc is
        /// genuinely brighter than 1.0 and the bloom pass picks it up.
        /// </summary>
        public static Texture2D Sky(int width, int height, int seed, Vector3 sunDir)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBAHalf, true, true);
            var px = new Color[width * height];
            sunDir = sunDir.normalized;

            for (int y = 0; y < height; y++)
            {
                float elev = ((y + 0.5f) / height - 0.5f) * Mathf.PI; // -pi/2 .. pi/2
                for (int x = 0; x < width; x++)
                {
                    float azim = (x + 0.5f) / width * Mathf.PI * 2f;

                    Vector3 dir = new Vector3(
                        Mathf.Cos(elev) * Mathf.Cos(azim),
                        Mathf.Sin(elev),
                        Mathf.Cos(elev) * Mathf.Sin(azim));

                    float up = Mathf.Clamp01(dir.y);
                    Color c = Color.Lerp(GameSettings.HorizonColor, GameSettings.ZenithColor, Mathf.Pow(up, 0.45f));

                    if (dir.y < 0f)
                        c = Color.Lerp(GameSettings.HorizonColor * 0.55f, GameSettings.FogColor * 0.35f, Mathf.Clamp01(-dir.y * 2f));

                    // sun disc + broad glow
                    float cosSun = Vector3.Dot(dir, sunDir);
                    float disc = Mathf.Pow(Mathf.Max(cosSun, 0f), 900f) * 26f;
                    float glow = Mathf.Pow(Mathf.Max(cosSun, 0f), 22f) * 1.6f;
                    float haze = Mathf.Pow(Mathf.Max(cosSun, 0f), 4f) * 0.35f;
                    c += GameSettings.SunGlow * (glow + haze) + new Color(disc, disc, disc);

                    // cloud streaks, only above the horizon
                    if (dir.y > 0.01f)
                    {
                        float cu = azim * 2.2f;
                        float cv = dir.y * 7f;
                        float cloud = MathNoise.Fbm(cu * 2f, cv, 5, seed);
                        cloud = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.52f, 0.80f, cloud)) * Mathf.Clamp01(1f - dir.y * 1.4f);
                        Color cloudCol = Color.Lerp(GameSettings.SunGlow, GameSettings.HorizonColor, 0.45f) * 1.15f;
                        c = Color.Lerp(c, cloudCol, cloud * 0.75f);
                    }

                    c.a = 1f;
                    px[y * width + x] = c;
                }
            }
            tex.SetPixels(px);
            return Finish(tex, true, TextureWrapMode.Repeat);
        }
    }
}
