using System.Collections.Generic;
using UnityEngine;

namespace LastLift.Core
{
    /// <summary>
    /// Central material factory. Builds URP/Lit materials from procedural textures and
    /// caches them so every instance shares one material (SRP Batcher friendly).
    /// Falls back to the built-in Standard shader if URP is not the active pipeline.
    /// </summary>
    public static class MaterialKit
    {
        static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();
        static Shader _lit;

        public static Shader LitShader
        {
            get
            {
                if (_lit != null) return _lit;
                _lit = Shader.Find("Universal Render Pipeline/Lit");
                if (_lit == null) _lit = Shader.Find("Standard");
                if (_lit == null) _lit = Shader.Find("Diffuse");
                return _lit;
            }
        }

        public static int TextureSize
        {
            get
            {
                // Presets scale the procedural texture budget on the weakest hardware.
                int tier = QualityTier();
                if (tier <= 0) return 128;
                if (tier == 1) return 256;
                if (tier == 2) return 512;
                return 512;
            }
        }

        public static int QualityTier()
        {
            // 0 = Potato, 1 = Low, 2 = Medium, 3 = High, 4 = Ultra, 5 = Cinematic
            int idx = QualitySettings.GetQualityLevel();
            return Mathf.Clamp(idx, 0, 5);
        }

        static Material Make(string key, Texture2D albedo, float metallic, float smoothness,
                             Color tint, Texture2D normal = null, float normalScale = 1f,
                             Vector2 tiling = default, bool emissive = false, Color emissiveColor = default)
        {
            if (Cache.TryGetValue(key, out var existing) && existing != null) return existing;

            var m = new Material(LitShader) { name = "M_" + key };
            if (tiling == Vector2.zero) tiling = Vector2.one;
            if (albedo != null)
            {
                m.SetTexture("_BaseMap", albedo);
                m.SetTextureScale("_BaseMap", tiling);
                m.SetColor("_BaseColor", tint);
            }
            else
            {
                m.SetColor("_BaseColor", tint);
            }
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_EnvironmentReflections", 1f);
            m.SetFloat("_SpecularHighlights", 1f);
            m.SetFloat("_WorkflowMode", 1f); // metallic workflow

            if (normal != null)
            {
                m.SetTexture("_BumpMap", normal);
                m.SetFloat("_BumpScale", normalScale);
                m.EnableKeyword("_NORMALMAP");
            }

            if (emissive)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emissiveColor);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }

            Cache[key] = m;
            return m;
        }

        public static Material Steel()
        {
            int s = TextureSize;
            var alb = TextureKit.BrushedSteel(s);
            return Make("Steel", alb, 0.85f, 0.62f, Color.white,
                        TextureKit.NormalFromHeight(alb, 1.4f), 0.35f, new Vector2(2f, 2f));
        }

        public static Material SteelDark()
        {
            int s = TextureSize;
            var alb = TextureKit.BrushedSteel(s);
            return Make("SteelDark", alb, 0.80f, 0.45f, new Color(0.45f, 0.46f, 0.48f),
                        TextureKit.NormalFromHeight(alb, 1.2f), 0.3f, new Vector2(1.5f, 1.5f));
        }

        public static Material Concrete()
        {
            int s = TextureSize;
            var alb = TextureKit.Concrete(s);
            return Make("Concrete", alb, 0.0f, 0.18f, Color.white,
                        TextureKit.NormalFromHeight(alb, 2.6f), 0.9f, new Vector2(3f, 3f));
        }

        public static Material Rubber()
        {
            int s = TextureSize;
            var alb = TextureKit.RubberFloor(s);
            return Make("Rubber", alb, 0.0f, 0.22f, Color.white,
                        TextureKit.NormalFromHeight(alb, 3.0f), 1.0f, new Vector2(3f, 3f));
        }

        public static Material PaintedWall()
        {
            int s = TextureSize;
            var alb = TextureKit.PaintedWall(s);
            return Make("Wall", alb, 0.0f, 0.14f, Color.white,
                        TextureKit.NormalFromHeight(alb, 1.6f), 0.6f, new Vector2(2f, 2f));
        }

        public static Material Ceiling()
        {
            int s = TextureSize;
            var alb = TextureKit.PaintedWall(s, new Color(0.72f, 0.71f, 0.68f));
            return Make("Ceiling", alb, 0.0f, 0.10f, Color.white,
                        TextureKit.NormalFromHeight(alb, 1.2f), 0.4f, new Vector2(4f, 4f));
        }

        public static Material MirrorPlate()
        {
            int s = Mathf.Max(128, TextureSize);
            var alb = TextureKit.TarnishedMirror(Mathf.Min(s, 256));
            return Make("Mirror", alb, 1.0f, 0.94f, Color.white, null, 1f, Vector2.one);
        }

        public static Material Glass()
        {
            return Make("Glass", null, 0.0f, 0.96f, new Color(0.55f, 0.62f, 0.66f, 0.28f));
        }

        public static Material Emissive(string key, Color color)
        {
            return Make("Emissive_" + key, null, 0f, 0.5f, color, null, 1f, Vector2.one, true, color * 2.4f);
        }

        public static Material Flat(string key, Color color, float smoothness = 0.3f, float metallic = 0f)
        {
            return Make("Flat_" + key, null, metallic, smoothness, color);
        }

        public static Material Plastic(string key, Color color)
        {
            return Make("Plastic_" + key, null, 0f, 0.55f, color);
        }

        public static Material Button(string key, Color color)
        {
            return Make("Button_" + key, null, 0.1f, 0.72f, color);
        }

        /// <summary>Drops every cached material — call after a quality-tier change.</summary>
        public static void ClearCache()
        {
            Cache.Clear();
        }
    }
}
