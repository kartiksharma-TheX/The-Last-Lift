import * as THREE from 'three';

/**
 * Golden-hour HDR-ish equirectangular sky painted to a canvas, plus the sun
 * light that drives shadows. No image files, no imports.
 */
export function buildSky(scene, renderer) {
  const w = 2048, h = 1024;
  const canvas = document.createElement('canvas');
  canvas.width = w; canvas.height = h;
  const ctx = canvas.getContext('2d');

  const grad = ctx.createLinearGradient(0, 0, 0, h);
  grad.addColorStop(0.00, '#0a1430');
  grad.addColorStop(0.30, '#2a3f6b');
  grad.addColorStop(0.52, '#8a6d72');
  grad.addColorStop(0.62, '#e09a58');
  grad.addColorStop(0.70, '#f7c079');
  grad.addColorStop(1.00, '#3a2a22');
  ctx.fillStyle = grad;
  ctx.fillRect(0, 0, w, h);

  // sun: equirect u=0.5 corresponds to +Z-ish; we place it above the horizon band
  const sunX = w * 0.30;
  const sunY = h * 0.40;

  const glow = ctx.createRadialGradient(sunX, sunY, 0, sunX, sunY, w * 0.30);
  glow.addColorStop(0.00, 'rgba(255,244,214,1)');
  glow.addColorStop(0.04, 'rgba(255,214,150,0.92)');
  glow.addColorStop(0.18, 'rgba(255,168,92,0.42)');
  glow.addColorStop(0.45, 'rgba(240,130,70,0.14)');
  glow.addColorStop(1.00, 'rgba(200,90,50,0)');
  ctx.fillStyle = glow;
  ctx.fillRect(0, 0, w, h);

  // streaky clouds
  ctx.globalAlpha = 0.5;
  for (let i = 0; i < 26; i++) {
    const cx = Math.random() * w;
    const cy = h * (0.22 + Math.random() * 0.28);
    const cw = 120 + Math.random() * 420;
    const ch = 8 + Math.random() * 26;
    const g = ctx.createRadialGradient(cx, cy, 0, cx, cy, cw);
    const warm = Math.random() > 0.5 ? '255,190,140' : '255,220,190';
    g.addColorStop(0, `rgba(${warm},0.55)`);
    g.addColorStop(1, `rgba(${warm},0)`);
    ctx.fillStyle = g;
    ctx.save();
    ctx.translate(cx, cy);
    ctx.scale(1, ch / cw);
    ctx.beginPath();
    ctx.arc(0, 0, cw, 0, Math.PI * 2);
    ctx.fill();
    ctx.restore();
  }
  ctx.globalAlpha = 1;

  const tex = new THREE.CanvasTexture(canvas);
  tex.mapping = THREE.EquirectangularReflectionMapping;
  tex.colorSpace = THREE.SRGBColorSpace;
  scene.background = tex;
  scene.backgroundIntensity = 1.0;

  scene.fog = new THREE.FogExp2(0xd9a171, 0.0022);

  // sun direction matching the painted sun (roughly)
  const sunDir = new THREE.Vector3(0.62, 0.24, 0.75).normalize();

  const sun = new THREE.DirectionalLight(0xffd2a1, 3.4);
  sun.position.copy(sunDir.clone().multiplyScalar(260));
  sun.castShadow = true;
  sun.shadow.mapSize.set(2048, 2048);
  sun.shadow.camera.near = 1;
  sun.shadow.camera.far = 700;
  sun.shadow.camera.left = -190;
  sun.shadow.camera.right = 190;
  sun.shadow.camera.top = 190;
  sun.shadow.camera.bottom = -190;
  sun.shadow.bias = -0.0008;
  sun.shadow.normalBias = 0.6;
  scene.add(sun);
  scene.add(sun.target);

  const hemi = new THREE.HemisphereLight(0xffd9b0, 0x2a2a20, 0.55);
  scene.add(hemi);

  renderer.toneMapping = THREE.ACESFilmicToneMapping;
  renderer.toneMappingExposure = 1.05;
  renderer.shadowMap.enabled = true;
  renderer.shadowMap.type = THREE.PCFSoftShadowMap;

  return { sun, sunDir, skyTexture: tex };
}
