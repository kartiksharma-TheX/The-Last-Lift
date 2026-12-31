import * as THREE from 'three';
import { fbm } from './noise.js';

const canvas = (w, h) => {
  const c = document.createElement('canvas');
  c.width = w; c.height = h;
  return c;
};

const finish = (c, repeat = 1) => {
  const t = new THREE.CanvasTexture(c);
  t.wrapS = t.wrapT = THREE.RepeatWrapping;
  t.repeat.set(repeat, repeat);
  t.anisotropy = 4;
  return t;
};

/** Grayscale fbm used as a bump / roughness map so surfaces are never flat. */
export function noiseBump(size = 256, scale = 6, contrast = 2.2) {
  const c = canvas(size, size);
  const ctx = c.getContext('2d');
  const img = ctx.createImageData(size, size);
  for (let y = 0; y < size; y++) {
    for (let x = 0; x < size; x++) {
      let n = fbm((x / size) * scale, (y / size) * scale, 11, 4);
      n = Math.min(1, Math.max(0, (n - 0.5) * contrast + 0.5));
      const v = n * 255;
      const i = (y * size + x) * 4;
      img.data[i] = img.data[i + 1] = img.data[i + 2] = v;
      img.data[i + 3] = 255;
    }
  }
  ctx.putImageData(img, 0, 0);
  return finish(c, 3);
}

/** Wet stone: darker with speckled highlights, for shoreline rocks. */
export function wetStone(size = 256) {
  const c = canvas(size, size);
  const ctx = c.getContext('2d');
  const img = ctx.createImageData(size, size);
  for (let y = 0; y < size; y++) {
    for (let x = 0; x < size; x++) {
      const n = fbm((x / size) * 5, (y / size) * 5, 31, 4);
      const v = 60 + n * 90;
      const i = (y * size + x) * 4;
      img.data[i] = v * 0.86;
      img.data[i + 1] = v * 0.9;
      img.data[i + 2] = v * 0.82;
      img.data[i + 3] = 255;
    }
  }
  ctx.putImageData(img, 0, 0);
  return finish(c, 2);
}

/** Grass blade billboard with soft alpha edges, for instanced tufts. */
export function grassBlade() {
  const w = 64, h = 64;
  const c = canvas(w, h);
  const ctx = c.getContext('2d');
  ctx.clearRect(0, 0, w, h);
  for (let i = 0; i < 16; i++) {
    const x = 6 + Math.random() * (w - 12);
    const hh = h * (0.45 + Math.random() * 0.5);
    const wob = (Math.random() - 0.5) * 10;
    const grad = ctx.createLinearGradient(x, h, x + wob, h - hh);
    grad.addColorStop(0, 'rgba(46,66,28,1)');
    grad.addColorStop(1, 'rgba(122,150,62,0.95)');
    ctx.strokeStyle = grad;
    ctx.lineWidth = 1.6 + Math.random() * 1.4;
    ctx.beginPath();
    ctx.moveTo(x, h);
    ctx.quadraticCurveTo(x + wob * 0.4, h - hh * 0.55, x + wob, h - hh);
    ctx.stroke();
  }
  const t = new THREE.CanvasTexture(c);
  t.anisotropy = 2;
  return t;
}

/** Red / white kerb stripes. */
export function kerbStripe() {
  const c = canvas(64, 64);
  const ctx = c.getContext('2d');
  ctx.fillStyle = '#e8e8e8';
  ctx.fillRect(0, 0, 64, 64);
  ctx.fillStyle = '#c62b1c';
  ctx.fillRect(0, 0, 32, 64);
  return finish(c, 1);
}

/** Glowing roadside board: bold text on a dark panel, used as an emissive map. */
export function neonSign(text, color = '#ff7a2f', bg = '#0e1016') {
  const w = 512, h = 192;
  const c = canvas(w, h);
  const ctx = c.getContext('2d');

  ctx.fillStyle = bg;
  ctx.fillRect(0, 0, w, h);

  // panel frame
  ctx.strokeStyle = color;
  ctx.lineWidth = 6;
  ctx.strokeRect(8, 8, w - 16, h - 16);

  ctx.font = 'bold 76px ui-monospace, Menlo, monospace';
  ctx.textAlign = 'center';
  ctx.textBaseline = 'middle';

  ctx.shadowColor = color;
  ctx.shadowBlur = 28;
  ctx.fillStyle = color;
  ctx.fillText(text, w / 2, h / 2);

  ctx.shadowBlur = 12;
  ctx.fillStyle = 'rgba(255,255,255,0.85)';
  ctx.fillText(text, w / 2, h / 2);

  const t = new THREE.CanvasTexture(c);
  t.colorSpace = THREE.SRGBColorSpace;
  return t;
}

/** Soft radial glow sprite for lights, headlights and nitro flare. */
export function glowSprite(color = '#ffbb66') {
  const s = 128;
  const c = canvas(s, s);
  const ctx = c.getContext('2d');
  const g = ctx.createRadialGradient(s / 2, s / 2, 0, s / 2, s / 2, s / 2);
  g.addColorStop(0, 'rgba(255,255,255,1)');
  g.addColorStop(0.25, color);
  g.addColorStop(1, 'rgba(0,0,0,0)');
  ctx.fillStyle = g;
  ctx.fillRect(0, 0, s, s);
  const t = new THREE.CanvasTexture(c);
  t.colorSpace = THREE.SRGBColorSpace;
  return t;
}
