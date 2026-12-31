import * as THREE from 'three';
import { Reflector } from 'three/addons/objects/Reflector.js';

/**
 * Lake with real planar reflections (Reflector renders a mirrored camera) plus
 * procedural ripple distortion, fresnel and depth tint in one shader.
 */
export function buildWater(scene, level = 0) {
  const geo = new THREE.PlaneGeometry(1400, 1400);
  geo.rotateX(-Math.PI / 2);

  const shader = {
    uniforms: {
      color: { value: null },
      tDiffuse: { value: null },
      textureMatrix: { value: null },
      uTime: { value: 0 },
      uDeep: { value: new THREE.Color(0x07161c) },
      uShallow: { value: new THREE.Color(0x2f5f57) },
      uSun: { value: new THREE.Color(0xffd2a1) }
    },
    vertexShader: /* glsl */`
      uniform mat4 textureMatrix;
      varying vec4 vUv;
      varying vec3 vWorld;
      void main() {
        vec4 world = modelMatrix * vec4(position, 1.0);
        vWorld = world.xyz;
        vUv = textureMatrix * vec4(position, 1.0);
        gl_Position = projectionMatrix * viewMatrix * world;
      }
    `,
    fragmentShader: /* glsl */`
      uniform sampler2D tDiffuse;
      uniform float uTime;
      uniform vec3 uDeep;
      uniform vec3 uShallow;
      uniform vec3 uSun;
      varying vec4 vUv;
      varying vec3 vWorld;

      void main() {
        vec2 uv = vUv.xy / vUv.w;

        // procedural swell: two crossing wave sets
        float w1 = sin(vWorld.x * 0.35 + uTime * 1.1) + sin(vWorld.z * 0.28 - uTime * 0.85);
        float w2 = sin(vWorld.x * 0.9 - uTime * 1.7) + sin(vWorld.z * 1.1 + uTime * 1.4);
        vec2 ripple = vec2(w1 * 0.0035 + w2 * 0.0012, w2 * 0.0035 + w1 * 0.0011);

        vec3 refl = texture2D(tDiffuse, clamp(uv + ripple, 0.001, 0.999)).rgb;

        vec3 viewDir = normalize(cameraPosition - vWorld);
        float fres = pow(1.0 - clamp(viewDir.y, 0.0, 1.0), 3.2);
        fres = clamp(0.06 + fres * 0.94, 0.0, 1.0);

        vec3 body = mix(uDeep, uShallow, 0.45 + 0.35 * sin(vWorld.x * 0.02 + vWorld.z * 0.02));

        // sun glitter on the swell
        vec3 n = normalize(vec3(ripple.x * 26.0, 1.0, ripple.y * 26.0));
        vec3 sunDir = normalize(vec3(0.62, 0.24, 0.75));
        vec3 h = normalize(sunDir + viewDir);
        float spec = pow(max(dot(n, h), 0.0), 220.0);

        vec3 col = mix(body, refl, fres);
        col += uSun * spec * 1.8;

        gl_FragColor = vec4(col, 0.94);
      }
    `
  };

  const water = new Reflector(geo, {
    clipBias: 0.003,
    textureWidth: 512,
    textureHeight: 512,
    color: 0x8899aa,
    shader
  });

  water.position.y = level;
  water.name = 'water';
  water.material.transparent = true;
  water.material.depthWrite = false;
  scene.add(water);

  return {
    mesh: water,
    update(t) {
      water.material.uniforms.uTime.value = t;
    }
  };
}
