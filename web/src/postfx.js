import * as THREE from 'three';
import { EffectComposer } from 'three/addons/postprocessing/EffectComposer.js';
import { RenderPass } from 'three/addons/postprocessing/RenderPass.js';
import { UnrealBloomPass } from 'three/addons/postprocessing/UnrealBloomPass.js';
import { ShaderPass } from 'three/addons/postprocessing/ShaderPass.js';
import { AfterimagePass } from 'three/addons/postprocessing/AfterimagePass.js';

/** Cinematic grade: ACES-ish contrast, warm lift/gamma/gain, vignette, grain. */
const GradeShader = {
  uniforms: {
    tDiffuse: { value: null },
    uTime: { value: 0 },
    uContrast: { value: 1.10 },
    uSaturation: { value: 1.12 },
    uWarmth: { value: 0.06 },
    uVignette: { value: 0.42 },
    uGrain: { value: 0.045 }
  },
  vertexShader: /* glsl */`
    varying vec2 vUv;
    void main() {
      vUv = uv;
      gl_Position = projectionMatrix * modelViewMatrix * vec4(position, 1.0);
    }
  `,
  fragmentShader: /* glsl */`
    uniform sampler2D tDiffuse;
    uniform float uTime, uContrast, uSaturation, uWarmth, uVignette, uGrain;
    varying vec2 vUv;

    float rand(vec2 co) {
      return fract(sin(dot(co, vec2(12.9898, 78.233))) * 43758.5453);
    }

    void main() {
      vec3 col = texture2D(tDiffuse, vUv).rgb;

      // lift / gamma / gain, warm highlights
      col = col * (1.0 + uWarmth) + vec3(uWarmth * 0.05, uWarmth * 0.02, 0.0);

      // contrast around 0.5
      col = (col - 0.5) * uContrast + 0.5;

      // saturation
      float luma = dot(col, vec3(0.2126, 0.7152, 0.0722));
      col = mix(vec3(luma), col, uSaturation);

      // vignette
      vec2 d = vUv - 0.5;
      float vig = 1.0 - smoothstep(0.35, 0.85, length(d) * 1.6) * uVignette;
      col *= vig;

      // film grain
      col += (rand(vUv * 1024.0 + uTime) - 0.5) * uGrain;

      gl_FragColor = vec4(max(col, 0.0), 1.0);
    }
  `
};

export function buildPostFX(renderer, scene, camera) {
  const size = renderer.getSize(new THREE.Vector2());

  const composer = new EffectComposer(renderer);
  composer.addPass(new RenderPass(scene, camera));

  const motion = new AfterimagePass(0.72);
  composer.addPass(motion);

  const bloom = new UnrealBloomPass(new THREE.Vector2(size.x, size.y), 0.55, 0.85, 0.85);
  composer.addPass(bloom);

  const grade = new ShaderPass(GradeShader);
  composer.addPass(grade);

  return {
    composer,
    resize(w, h) {
      composer.setSize(w, h);
      bloom.setSize(w, h);
    },
    setSpeed(speed01, dt) {
      // motion blur only really bites past ~100 km/h
      const damp = THREE.MathUtils.lerp(0.72, 0.30, speed01 * speed01);
      motion.uniforms['damp'].value = THREE.MathUtils.lerp(
        motion.uniforms['damp'].value, damp, Math.min(1, dt * 4)
      );
    },
    update(t) {
      grade.uniforms.uTime.value = t;
    },
    render(dt) {
      composer.render(dt);
    }
  };
}
