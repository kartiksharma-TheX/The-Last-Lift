using System.Collections.Generic;
using UnityEngine;

namespace LastLift.Core
{
    /// <summary>
    /// Materials built from the photographic texture scans in
    /// Resources/Textures (plaster, terrazzo, steel, wood, rubber, fabric…).
    /// Every surface gets a runtime-derived normal map so the geometry reads as
    /// a real material instead of flat colour; the height source is the
    /// optional `*_h` texture when present, otherwise the albedo itself.
    /// Falls back to a flat tint when a texture is missing so the project
    /// still runs before the textures are imported.
    /// </summary>
    public static class PhotoKit
    {
        static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();
        static readonly Dictionary<string, Texture2D> Normals = new Dictionary<string, Texture2D>();

        public static bool Has(string texName)
        {
            return Resources.Load<Texture2D>("Textures/" + texName) != null;
        }

        /// <summary>URP Lit material sampling a Resources/Textures scan + derived normal.</summary>
        public static Material Surface(string texName, Color tint, float smoothness = 0.25f,
                                       float metallic = 0f, Vector2 tiling = default, string cacheKey = null,
                                       float normalStrength = 2.4f)
        {
            if (tiling == Vector2.zero) tiling = Vector2.one; // default param can't express (1,1)
            string key = cacheKey ?? (texName + "_" + tint.ToString("F2") + "_" + smoothness + "_" + metallic);
            if (Cache.TryGetValue(key, out var cached) && cached != null) return cached;

            var mat = new Material(MaterialKit.LitShader);
            mat.name = "M_Photo_" + key;

            var tex = Resources.Load<Texture2D>("Textures/" + texName);
            if (tex != null)
            {
                mat.SetTexture("_BaseMap", tex);
                mat.SetTextureScale("_BaseMap", tiling);
                mat.SetColor("_BaseColor", Color.white);

                var normal = NormalFor(texName, normalStrength);
                if (normal != null)
                {
                    mat.SetTexture("_BumpMap", normal);
                    mat.SetFloat("_BumpScale", 1f);
                    mat.EnableKeyword("_NORMALMAP");
                }
            }
            else
            {
                mat.SetColor("_BaseColor", tint);
            }

            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_EnvironmentReflections", 1f);
            mat.SetFloat("_SpecularHighlights", 1f);
            mat.SetFloat("_WorkflowMode", 1f); // metallic workflow

            Cache[key] = mat;
            return mat;
        }

        /// <summary>Convenience: default tiling.</summary>
        public static Material Surface(string texName, Color tint, float smoothness = 0.25f, float metallic = 0f)
        {
            return Surface(texName, tint, smoothness, metallic, Vector2.one);
        }

        /// <summary>
        /// Normal map derived from the texture's height data. Non-square safe
        /// and guarded: if the importer left the texture unreadable the material
        /// simply keeps its photographic albedo without bump detail.
        /// </summary>
        static Texture2D NormalFor(string texName, float strength)
        {
            if (Normals.TryGetValue(texName, out var existing) && existing != null) return existing;

            Texture2D result = null;
            try
            {
                var height = Resources.Load<Texture2D>("Textures/" + texName + "_h");
                if (height == null) height = Resources.Load<Texture2D>("Textures/" + texName);
                if (height != null && height.isReadable && height.width >= 4 && height.height >= 4)
                    result = DeriveNormal(height, strength);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[PhotoKit] normal skipped for " + texName + ": " + e.Message);
            }

            if (result != null) Normals[texName] = result;
            return result;
        }

        static Texture2D DeriveNormal(Texture2D src, float strength)
        {
            // Downsample on the GPU first: works even when the importer left the
            // texture unreadable, and keeps the sobel pass at a fixed 512² so a
            // 4K source costs the same as a 1K one.
            const int N = 512;
            Texture2D small = Downsample(src, N);
            if (small == null) return null;

            int w = small.width, h = small.height;
            var px = small.GetPixels32();
            UnityEngine.Object.Destroy(small);
            var outPx = new Color32[w * h];

            for (int y = 0; y < h; y++)
            {
                int yd = (y - 1 + h) % h;
                int yu = (y + 1) % h;
                for (int x = 0; x < w; x++)
                {
                    int xl = (x - 1 + w) % w;
                    int xr = (x + 1) % w;
                    float l = px[y * w + xl].r / 255f;
                    float r = px[y * w + xr].r / 255f;
                    float d = px[yd * w + x].r / 255f;
                    float u = px[yu * w + x].r / 255f;
                    float dx = (l - r) * strength;
                    float dy = (d - u) * strength;
                    var n = new Vector3(dx, dy, 1f).normalized;
                    outPx[y * w + x] = new Color32(
                        (byte)(n.x * 127.5f + 127.5f),
                        (byte)(n.y * 127.5f + 127.5f),
                        (byte)(n.z * 127.5f + 127.5f), 255);
                }
            }

            var t = new Texture2D(w, h, TextureFormat.RGBA32, true, true)
            {
                name = src.name + "_N",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear
            };
            t.SetPixels32(outPx);
            t.Apply(true, false);
            return t;
        }

        static Texture2D Downsample(Texture2D src, int size)
        {
            try
            {
                var rt = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32);
                var prev = RenderTexture.active;
                Graphics.Blit(src, rt);
                RenderTexture.active = rt;
                var tmp = new Texture2D(size, size, TextureFormat.RGBA32, false, true);
                tmp.ReadPixels(new Rect(0, 0, size, size), 0, 0);
                tmp.Apply();
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);
                return tmp;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[PhotoKit] downsample failed: " + e.Message);
                return null;
            }
        }

        public static void ClearCache()
        {
            Cache.Clear();
            Normals.Clear();
        }
    }
}
