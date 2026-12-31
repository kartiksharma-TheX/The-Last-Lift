using PhoenixDynasty.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace PhoenixDynasty.Rendering
{
    /// <summary>
    /// Golden hour lighting rig: sun, HDR sky, soft shadows, height fog, valley
    /// mist and volumetric light shafts. Publishes the sun/ambient/fog values as
    /// global shader properties that every PhoenixDynasty shader reads.
    /// </summary>
    public class Atmosphere : MonoBehaviour
    {
        public Light Sun { get; private set; }
        public Vector3 SunDirection { get; private set; }

        Material _skyMaterial;
        Texture2D _skyTexture;
        ParticleSystem _mist;

        public void Build()
        {
            BuildSun();
            BuildSky();
            BuildFog();
            BuildMist();
            PublishGlobals();
        }

        void BuildSun()
        {
            var go = new GameObject("Sun");
            go.transform.SetParent(transform, false);

            Sun = go.AddComponent<Light>();
            Sun.type = LightType.Directional;
            Sun.color = GameSettings.SunColor;
            Sun.intensity = 1.55f;

            // feature 6: soft shadows - long raking shadows across the road
            Sun.shadows = LightShadows.Soft;
            Sun.shadowStrength = 0.82f;
            Sun.shadowBias = 0.04f;
            Sun.shadowNormalBias = 0.45f;
            Sun.renderMode = LightRenderMode.ForcePixel;

            float elev = GameSettings.SunElevation * Mathf.Deg2Rad;
            float azim = GameSettings.SunAzimuth * Mathf.Deg2Rad;
            Vector3 toSun = new Vector3(
                Mathf.Cos(elev) * Mathf.Cos(azim),
                Mathf.Sin(elev),
                Mathf.Cos(elev) * Mathf.Sin(azim)).normalized;

            SunDirection = toSun;
            go.transform.rotation = Quaternion.LookRotation(-toSun);
        }

        void BuildSky()
        {
            // feature 5: HDR sky instead of flat ambient
            _skyTexture = TextureKit.Sky(1024, 512, GameSettings.WorldSeed + 5, SunDirection);

            _skyMaterial = new Material(MaterialKit.GetShader("Sky"));
            _skyMaterial.SetTexture("_MainTex", _skyTexture);
            _skyMaterial.SetFloat("_Exposure", 1.15f);
            _skyMaterial.SetColor("_Tint", Color.white);

            RenderSettings.skybox = _skyMaterial;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = GameSettings.HorizonColor * 0.55f;
            RenderSettings.ambientEquatorColor = GameSettings.FogColor * 0.32f;
            RenderSettings.ambientGroundColor = new Color(0.10f, 0.10f, 0.09f);
            RenderSettings.reflectionIntensity = 0.85f;

            try { DynamicGI.UpdateEnvironment(); }
            catch { /* editor-only in some setups */ }
        }

        void BuildFog()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = GameSettings.FogColor;
            RenderSettings.fogDensity = GameSettings.FogDensity;
        }

        void BuildMist()
        {
            var go = new GameObject("ValleyMist");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(0f, GameSettings.WaterLevel + 1.2f, 0f);

            _mist = go.AddComponent<ParticleSystem>();
            _mist.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = _mist.main;
            main.duration = 10f;
            main.loop = true;
            main.startLifetime = 16f;
            main.startSpeed = 0.55f;
            main.startSize = new ParticleSystem.MinMaxCurve(14f, 26f);
            main.maxParticles = 60;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1f, 0.82f, 0.62f, 0.045f),
                new Color(1f, 0.70f, 0.45f, 0.075f));

            var emission = _mist.emission;
            emission.rateOverTime = 3.5f;

            var shape = _mist.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(420f, 6f, 420f);

            var sizeOverLife = _mist.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.4f, 1f, 1.0f));

            var colOverLife = _mist.colorOverLifetime;
            colOverLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.35f), new GradientAlphaKey(0f, 1f) });
            colOverLife.color = new ParticleSystem.MinMaxGradient(grad);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.material = MaterialKit.Glow(new Color(1f, 0.78f, 0.55f), 0.10f);
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            _mist.Play();
        }

        void PublishGlobals()
        {
            // feature 10 uses these too - the shafts are geometric, the light is global
            Shader.SetGlobalVector("_PD_SunDir", SunDirection);
            Shader.SetGlobalColor("_PD_SunColor", GameSettings.SunColor);
            Shader.SetGlobalColor("_PD_AmbientSky", RenderSettings.ambientSkyColor);
            Shader.SetGlobalColor("_PD_AmbientGround", RenderSettings.ambientGroundColor);
            Shader.SetGlobalColor("_PD_FogColor", GameSettings.FogColor);
            Shader.SetGlobalFloat("_PD_FogDensity", GameSettings.FogDensity);
        }

        void Update()
        {
            Shader.SetGlobalFloat("_PD_FogDensity", RenderSettings.fogDensity);
        }
    }
}
