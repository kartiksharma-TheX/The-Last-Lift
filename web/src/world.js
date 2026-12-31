import * as THREE from 'three';
import { fbm, lerp, smoothstep } from './noise.js';
import { noiseBump } from './textures.js';

export const WATER_LEVEL = 0;
export const ROAD_HALF = 8.5;

/** Terrain height: lake bowl in the middle, hills outside, flattened road corridor. */
export function heightAt(x, z, track) {
  const seed = 21;
  let h = (fbm(x * 0.0045, z * 0.0045, seed, 4) - 0.5) * 26
        + (fbm(x * 0.021, z * 0.021, seed + 7, 3) - 0.5) * 3.2;

  const r = Math.hypot(x, z);

  // lake bowl
  const land = smoothstep(140, 235, r);
  h = lerp(-9, h, land);

  // distant mountain ring
  const far = smoothstep(300, 480, r);
  h += far * (55 + fbm(x * 0.008, z * 0.008, seed + 3, 4) * 95);

  // flatten a corridor under and beside the road
  const n = track.nearest(x, z);
  const corridor = 1 - smoothstep(ROAD_HALF + 2, ROAD_HALF + 26, n.dist);
  h = lerp(h, n.y - 0.5, corridor);

  return h;
}

export function buildTerrain(track, scene) {
  const size = 920;
  const seg = 190;
  const geo = new THREE.PlaneGeometry(size, size, seg, seg);
  geo.rotateX(-Math.PI / 2);

  const pos = geo.attributes.position;
  const colors = new Float32Array(pos.count * 3);
  const grass = new THREE.Color(0x4a5a30);
  const dry = new THREE.Color(0x6d6440);
  const rock = new THREE.Color(0x5a5147);
  const sand = new THREE.Color(0x7a6a4c);
  const c = new THREE.Color();

  const side = seg + 1;
  const heights = new Float32Array(pos.count);

  // pass 1: heights only (the spline query is the expensive part, so once per vertex)
  for (let i = 0; i < pos.count; i++) {
    const h = heightAt(pos.getX(i), pos.getZ(i), track);
    heights[i] = h;
    pos.setY(i, h);
  }

  for (let i = 0; i < pos.count; i++) {
    const x = pos.getX(i), z = pos.getZ(i);
    const h = heights[i];

    // slope from the height grid instead of extra terrain samples
    const ix = i % side;
    const iz = (i / side) | 0;
    const hx = heights[iz * side + Math.min(side - 1, ix + 1)] - h;
    const hz = heights[Math.min(side - 1, iz + 1) * side + ix] - h;
    const slope = Math.min(1, Math.hypot(hx, hz) * 0.55);

    const nearWater = 1 - smoothstep(0.2, 3.2, h);
    const noise = fbm(x * 0.05, z * 0.05, 5, 2);

    c.copy(grass).lerp(dry, noise * 0.65);
    c.lerp(sand, nearWater * 0.85);
    c.lerp(rock, slope * 0.8);

    // baked ambient occlusion: low, tucked-in ground darkens
    const ao = 0.72 + 0.28 * smoothstep(-2, 9, h);
    colors[i * 3] = c.r * ao;
    colors[i * 3 + 1] = c.g * ao;
    colors[i * 3 + 2] = c.b * ao;
  }

  geo.setAttribute('color', new THREE.BufferAttribute(colors, 3));
  geo.computeVertexNormals();

  // surface detail so the ground never reads as flat plastic
  const bump = noiseBump(256, 9, 2.0);
  bump.repeat.set(48, 48);

  const mat = new THREE.MeshStandardMaterial({
    vertexColors: true,
    roughness: 0.93,
    metalness: 0.02,
    bumpMap: bump,
    bumpScale: 1.6
  });

  const mesh = new THREE.Mesh(geo, mat);
  mesh.receiveShadow = true;
  mesh.name = 'terrain';
  scene.add(mesh);
  return mesh;
}

/** Asphalt albedo with edge lines and a dashed centre line, drawn to a canvas. */
export function asphaltTexture() {
  const w = 128, h = 512;
  const canvas = document.createElement('canvas');
  canvas.width = w; canvas.height = h;
  const ctx = canvas.getContext('2d');
  const img = ctx.createImageData(w, h);

  for (let y = 0; y < h; y++) {
    for (let x = 0; x < w; x++) {
      const grain = fbm(x * 0.35, y * 0.35, 3, 3);
      const shade = 34 + grain * 34;
      let r = shade, g = shade, b = shade;

      const u = x / w, v = y / h;
      if (u < 0.035 || u > 0.965) { r = g = b = 210; }
      else if (Math.abs(u - 0.5) < 0.012 && (v * 8) % 1 < 0.5) { r = g = b = 220; }

      const i = (y * w + x) * 4;
      img.data[i] = r; img.data[i + 1] = g; img.data[i + 2] = b; img.data[i + 3] = 255;
    }
  }
  ctx.putImageData(img, 0, 0);

  const tex = new THREE.CanvasTexture(canvas);
  tex.wrapS = THREE.RepeatWrapping;
  tex.wrapT = THREE.RepeatWrapping;
  tex.anisotropy = 4;
  return tex;
}

/** Road ribbon + gravel shoulders, built along the spline. */
export function buildRoad(track, scene) {
  const groups = [
    { half: ROAD_HALF, lift: 0.06, mat: null, vTile: 26 },
    { half: ROAD_HALF + 2.6, lift: -0.18, mat: null, vTile: 14 }
  ];

  const asphalt = asphaltTexture();
  asphalt.repeat.set(1, 1);

  const roadMat = new THREE.MeshStandardMaterial({
    map: asphalt, roughness: 0.62, metalness: 0.05, color: 0xffffff
  });
  const shoulderMat = new THREE.MeshStandardMaterial({ color: 0x4a4438, roughness: 0.95 });

  const meshes = [];
  const n = track.count;

  groups.forEach((g, gi) => {
    const verts = [], uvs = [], idx = [];
    let travelled = 0;
    for (let i = 0; i < n; i++) {
      const p = track.pointAt(i * track.step);
      const t = track.tangentAt(i * track.step);
      const side = new THREE.Vector3().crossVectors(new THREE.Vector3(0, 1, 0), t).normalize();

      if (i > 0) travelled += track.step;

      const a = p.clone().addScaledVector(side, -g.half); a.y += g.lift;
      const b = p.clone().addScaledVector(side, g.half); b.y += g.lift;

      verts.push(a.x, a.y, a.z, b.x, b.y, b.z);
      uvs.push(0, travelled / g.vTile, 1, travelled / g.vTile);
    }
    for (let i = 0; i < n; i++) {
      const a = i * 2, b = a + 1, c = ((i + 1) % n) * 2, d = c + 1;
      idx.push(a, c, b, b, c, d);
    }

    const geo = new THREE.BufferGeometry();
    geo.setAttribute('position', new THREE.Float32BufferAttribute(verts, 3));
    geo.setAttribute('uv', new THREE.Float32BufferAttribute(uvs, 2));
    geo.setIndex(idx);
    geo.computeVertexNormals();

    const mesh = new THREE.Mesh(geo, gi === 0 ? roadMat : shoulderMat);
    mesh.receiveShadow = true;
    mesh.name = gi === 0 ? 'road' : 'shoulder';
    scene.add(mesh);
    meshes.push(mesh);
  });

  // guard rails
  const railMat = new THREE.MeshStandardMaterial({ color: 0x9aa0a6, roughness: 0.42, metalness: 0.7 });
  const railGeo = new THREE.BoxGeometry(0.18, 0.9, track.step * 2.2);
  const railCount = Math.floor(n / 2) * 2;
  const rails = new THREE.InstancedMesh(railGeo, railMat, railCount);
  const m = new THREE.Matrix4();
  const q = new THREE.Quaternion();
  const up = new THREE.Vector3(0, 1, 0);
  let ri = 0;
  for (let i = 0; i < n && ri < railCount; i += 2) {
    const p = track.pointAt(i * track.step);
    const t = track.tangentAt(i * track.step);
    const side = new THREE.Vector3().crossVectors(up, t).normalize();
    for (const s of [-1, 1]) {
      if (ri >= railCount) break;
      const pos = p.clone().addScaledVector(side, s * (ROAD_HALF + 1.4));
      pos.y += 0.55;
      q.setFromUnitVectors(new THREE.Vector3(0, 0, 1), t);
      m.compose(pos, q, new THREE.Vector3(1, 1, 1));
      rails.setMatrixAt(ri++, m);
    }
  }
  rails.count = ri;
  rails.castShadow = true;
  rails.instanceMatrix.needsUpdate = true;
  scene.add(rails);

  return meshes;
}
