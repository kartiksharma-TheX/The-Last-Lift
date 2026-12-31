using PhoenixDynasty.Core;
using PhoenixDynasty.Rendering;
using UnityEngine;

namespace PhoenixDynasty.World
{
    /// <summary>
    /// The lake. Owns the water material and feeds it the planar reflection each
    /// frame. Ripples come from two scrolling normal maps, roughness from a
    /// generated map, shore foam from a generated mask.
    /// </summary>
    public class WaterSurface : MonoBehaviour
    {
        Material _material;
        PlanarReflection _reflection;

        public Material Material { get { return _material; } }

        public void Build(PlanarReflection reflection, float size)
        {
            _reflection = reflection;
            int seed = GameSettings.WorldSeed;

            var mesh = MeshKit.Quad(size, size, 8f);

            _material = new Material(MaterialKit.GetShader("Water"));
            _material.SetColor("_DeepColor", GameSettings.WaterDeep);
            _material.SetColor("_ShallowColor", GameSettings.WaterShallow);
            _material.SetTexture("_NormalA", TextureKit.NormalMap(256, seed + 21, 5.5f, 8, 4));
            _material.SetTexture("_NormalB", TextureKit.NormalMap(256, seed + 22, 4.0f, 5, 5));
            _material.SetTexture("_FoamTex", MaterialKit.Foam);
            _material.SetFloat("_NormalStrength", 0.9f);
            _material.SetFloat("_ReflectionStrength", 0.9f);
            _material.SetFloat("_Roughness", 0.14f);
            _material.SetFloat("_FoamWidth", 1.35f);
            _material.SetVector("_ScrollA", new Vector4(0.018f, 0.012f, 0f, 0f));
            _material.SetVector("_ScrollB", new Vector4(-0.011f, 0.017f, 0f, 0f));

            var filter = gameObject.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;

            var renderer = gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = _material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        void Update()
        {
            if (_reflection != null && _material != null)
                _material.SetTexture("_ReflectionTex", _reflection.Texture);
        }
    }
}
