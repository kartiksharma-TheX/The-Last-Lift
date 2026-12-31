using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PhoenixDynasty.Rendering
{
    /// <summary>
    /// Runtime post-processing stack, built in code so no volume profile asset has
    /// to be committed. Covers motion blur (speed sensation), ACES tonemapping,
    /// warm grade, bloom for the sun and nitro, vignette and a light film grain.
    /// </summary>
    public class PostFX : MonoBehaviour
    {
        Volume _volume;
        VolumeProfile _profile;

        MotionBlur _motionBlur;
        Bloom _bloom;
        ColorAdjustments _color;
        Vignette _vignette;

        float _targetBlur;
        float _currentBlur;

        public void Build()
        {
            _volume = gameObject.AddComponent<Volume>();
            _volume.isGlobal = true;
            _volume.priority = 10f;

            _profile = ScriptableObject.CreateInstance<VolumeProfile>();
            _volume.profile = _profile;

            // ACES keeps the sunset from clipping into orange soup
            var tonemap = _profile.Add<Tonemapping>(true);
            tonemap.mode.Override(TonemappingMode.ACES);

            _bloom = _profile.Add<Bloom>(true);
            _bloom.threshold.Override(1.05f);
            _bloom.intensity.Override(0.72f);
            _bloom.scatter.Override(0.72f);
            _bloom.tint.Override(new Color(1f, 0.88f, 0.72f));
            _bloom.highQualityFiltering.Override(false);

            // feature 11: motion blur, driven from the car's speed below
            _motionBlur = _profile.Add<MotionBlur>(true);
            _motionBlur.mode.Override(MotionBlurMode.CameraOnly);
            _motionBlur.quality.Override(MotionBlurQuality.Medium);
            _motionBlur.intensity.Override(0.05f);

            // feature 12: the grade that ties everything together
            _color = _profile.Add<ColorAdjustments>(true);
            _color.postExposure.Override(0.10f);
            _color.contrast.Override(11f);
            _color.saturation.Override(9f);
            _color.colorFilter.Override(new Color(1f, 0.96f, 0.90f));

            var liftGamma = _profile.Add<LiftGammaGain>(true);
            liftGamma.lift.Override(new Vector4(0.995f, 0.985f, 0.975f, 0f));
            liftGamma.gamma.Override(new Vector4(1.01f, 1.0f, 0.99f, 0f));
            liftGamma.gain.Override(new Vector4(1.04f, 1.01f, 0.97f, 0f));

            var chroma = _profile.Add<ChromaticAberration>(true);
            chroma.intensity.Override(0.08f);

            _vignette = _profile.Add<Vignette>(true);
            _vignette.intensity.Override(0.30f);
            _vignette.smoothness.Override(0.42f);
            _vignette.color.Override(new Color(0.10f, 0.06f, 0.04f));

            var grain = _profile.Add<FilmGrain>(true);
            grain.type.Override(FilmGrainLookup.Thin1);
            grain.intensity.Override(0.18f);
            grain.response.Override(0.8f);
        }

        /// <summary>Speed in m/s. Blur only really kicks in past ~100 km/h.</summary>
        public void SetSpeed(float metresPerSecond)
        {
            float t = Mathf.InverseLerp(18f, 62f, metresPerSecond);
            _targetBlur = Mathf.Lerp(0.03f, 0.62f, t * t);
        }

        void Update()
        {
            _currentBlur = Mathf.Lerp(_currentBlur, _targetBlur, Time.deltaTime * 4f);
            if (_motionBlur != null) _motionBlur.intensity.Override(_currentBlur);
        }
    }
}
