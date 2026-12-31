using PhoenixDynasty.Core;
using UnityEngine;

namespace PhoenixDynasty.Rendering
{
    /// <summary>
    /// Feature 9: particles. Fine spray kicked up behind the rear wheels, heavier
    /// when drifting, which turns the flat tarmac into something that reads as
    /// motion at 200 km/h.
    /// </summary>
    public class SprayFX : MonoBehaviour
    {
        ParticleSystem _spray;
        ParticleSystem.EmissionModule _emission;

        public void Build()
        {
            var go = new GameObject("TireSpray");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0.25f, -1.9f);

            _spray = go.AddComponent<ParticleSystem>();
            _spray.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = _spray.main;
            main.duration = 5f;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 5.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.38f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1f, 0.97f, 0.92f, 0.32f),
                new Color(0.85f, 0.93f, 1f, 0.16f));
            main.maxParticles = 220;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0.35f;

            _emission = _spray.emission;
            _emission.rateOverTime = 0f;

            var shape = _spray.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 26f;
            shape.radius = 0.35f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            var sizeOverLife = _spray.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.4f, 1f, 1.6f));

            var colorOverLife = _spray.colorOverLifetime;
            colorOverLife.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.9f, 0.95f, 1f), 1f) },
                new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0.35f, 0.4f), new GradientAlphaKey(0f, 1f) });
            colorOverLife.color = new ParticleSystem.MinMaxGradient(gradient);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.material = MaterialKit.Glow(new Color(0.85f, 0.92f, 1f), 0.30f);
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            _spray.Play();
        }

        public void Tick(float speed01, bool drifting)
        {
            if (_spray == null) return;

            float rate = Mathf.Lerp(0f, 55f, Mathf.Clamp01(speed01));
            if (drifting) rate *= 2.1f;
            _emission.rateOverTime = rate;
        }
    }
}
