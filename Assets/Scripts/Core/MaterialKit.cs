using System.Collections.Generic;
using UnityEngine;

namespace PhoenixDynasty.Core
{
    /// <summary>
    /// Material factory. Every material is built from our own shaders in
    /// Assets/Resources/Shaders so a build can never strip them.
    /// </summary>
    public static class MaterialKit
    {
        static readonly Dictionary<string, Shader> _shaderCache = new Dictionary<string, Shader>();
        static Texture2D _radialSoft;
        static Texture2D _foam;

        public static Shader GetShader(string name)
        {
            Shader s;
            if (_shaderCache.TryGetValue(name, out s) && s != null) return s;
            s = Resources.Load<Shader>("Shaders/" + name);
            if (s == null)
            {
                Debug.LogError("[MaterialKit] missing shader Resources/Shaders/" + name);
                s = Shader.Find("Universal Render Pipeline/Lit");
            }
            _shaderCache[name] = s;
            return s;
        }

        public static Texture2D RadialSoft
        {
            get
            {
                if (_radialSoft == null) _radialSoft = TextureKit.RadialSoft(64);
                return _radialSoft;
            }
        }

        public static Texture2D Foam
        {
            get
            {
                if (_foam == null) _foam = TextureKit.Foam(256, GameSettings.WorldSeed + 91);
                return _foam;
            }
        }

        /// <summary>Generic world surface material (road, terrain, banks, props, car body).</summary>
        public static Material Surface(Color tint, float smoothness, float metallic = 0f)
        {
            var m = new Material(GetShader("Surface"));
            m.SetColor("_Color", tint);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_NormalStrength", 0f);
            m.SetFloat("_AOStrength", 1f);
            return m;
        }

        public static Material SurfaceWithMaps(Color tint, float smoothness, Texture2D albedo,
                                               Texture2D normal, Texture2D roughness, float uvScale,
                                               float normalStrength, float metallic = 0f)
        {
            var m = Surface(tint, smoothness, metallic);
            if (albedo != null) m.SetTexture("_BaseMap", albedo);
            if (normal != null) m.SetTexture("_NormalMap", normal);
            if (roughness != null) m.SetTexture("_RoughnessMap", roughness);
            m.SetFloat("_NormalStrength", normalStrength);
            m.SetFloat("_UVScale", uvScale);
            return m;
        }

        /// <summary>Soft additive glow - light shafts, headlights, nitro flare.</summary>
        public static Material Glow(Color color, float intensity)
        {
            var m = new Material(GetShader("LightShaft"));
            m.SetColor("_Color", color * intensity);
            m.SetFloat("_Intensity", intensity);
            return m;
        }

        /// <summary>Backlit foliage with subsurface scattering.</summary>
        public static Material Foliage(Color tint, float translucency)
        {
            var m = new Material(GetShader("Foliage"));
            m.SetColor("_Color", tint);
            m.SetFloat("_Translucency", translucency);
            m.SetFloat("_WindStrength", 0.35f);
            return m;
        }
    }
}
