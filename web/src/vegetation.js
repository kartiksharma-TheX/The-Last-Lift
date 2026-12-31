import * as THREE from 'three';
import { heightAt, ROAD_HALF } from './world.js';
import { smoothstep } from './noise.js';
import { grassBlade, noiseBump } from './textures.js';

const up = new THREE.Vector3(0, 1, 0);

/** Scatter helper: returns valid ground placements for a set of rules. */
function scatter(track, { count, attempts = 12, minRoad = ROAD_HALF + 9, maxRoad = Infinity,
                          minH = 1.2, maxH = 90, spread = 880 }) {
  const out = [];
  let guard = 0;
  while (out.length < count && guard < count * attempts) {
    guard++;
    const x = (Math.random() - 0.5) * spread;
    const z = (Math.random() - 0.5) * spread;
    const n = track.nearest(x, z);
    if (n.dist < minRoad || n.dist > maxRoad) continue;

    const h = heightAt(x, z, track);
    if (h < minH || h > maxH) continue;
    if (Math.random() > 1.05 - smoothstep(10, 80, h) * 0.8) continue;

    out.push({ x, y: h, z, s: 0.75 + Math.random() * 0.9, r: Math.random() * Math.PI * 2 });
  }
  return out;
}

function fillInstances(mesh, placements, build) {
  const m = new THREE.Matrix4();
  const q = new THREE.Quaternion();
  const pos = new THREE.Vector3();
  const scl = new THREE.Vector3();
  const color = new THREE.Color();

  placements.forEach((p, i) => {
    const { scale = [1, 1, 1], tint } = build(p, i);
    pos.set(p.x, p.y, p.z);
    scl.set(scale[0] * p.s, scale[1] * p.s, scale[2] * p.s);
    q.setFromAxisAngle(up, p.r);
    m.compose(pos, q, scl);
    mesh.setMatrixAt(i, m);
    if (tint) mesh.setColorAt(i, color.setHSL(tint[0], tint[1], tint[2]));
  });

  mesh.count = placements.length;
  mesh.instanceMatrix.needsUpdate = true;
  if (mesh.instanceColor) mesh.instanceColor.needsUpdate = true;
}

export function buildVegetation(track, scene) {
  const bump = noiseBump(128, 5, 2.6);

  // ---------------------------------------------------------------- broadleaf
  const broadCount = 1300;
  const broad = scatter(track, { count: broadCount });
  const trunkGeo = new THREE.CylinderGeometry(0.26, 0.46, 3.6, 5, 1);
  trunkGeo.translate(0, 1.8, 0);
  const canopyGeo = new THREE.IcosahedronGeometry(2.2, 0);
  canopyGeo.translate(0, 4.6, 0);

  const trunkMat = new THREE.MeshStandardMaterial({ color: 0x4a3524, roughness: 0.95, bumpMap: bump, bumpScale: 0.06 });
  const leafMat = new THREE.MeshStandardMaterial({
    color: 0xffffff, roughness: 0.82, flatShading: true, bumpMap: bump, bumpScale: 0.04
  });

  const trunks = new THREE.InstancedMesh(trunkGeo, trunkMat, broadCount);
  const canopies = new THREE.InstancedMesh(canopyGeo, leafMat, broadCount);
  trunks.castShadow = canopies.castShadow = true;
  trunks.receiveShadow = canopies.receiveShadow = true;

  fillInstances(trunks, broad, () => ({ scale: [1, 0.9 + Math.random() * 0.35, 1] }));
  fillInstances(canopies, broad, () => {
    const t = Math.random();
    // warm autumn greens into gold, matching the low sun
    return {
      scale: [0.85 + Math.random() * 0.5, 0.8 + Math.random() * 0.6, 0.85 + Math.random() * 0.5],
      tint: [0.20 + t * 0.10, 0.38 + t * 0.22, 0.20 + t * 0.15]
    };
  });
  scene.add(trunks, canopies);

  // ----------------------------------------------------------------- conifers
  const coniferCount = 900;
  const conifer = scatter(track, { count: coniferCount, minH: 3, maxH: 95 });
  const coneGeo = new THREE.ConeGeometry(1.9, 6.5, 7);
  coneGeo.translate(0, 5.2, 0);
  const coniferMat = new THREE.MeshStandardMaterial({
    color: 0xffffff, roughness: 0.88, flatShading: true, bumpMap: bump, bumpScale: 0.05
  });
  const conifers = new THREE.InstancedMesh(coneGeo, coniferMat, coniferCount);
  conifers.castShadow = conifers.receiveShadow = true;
  fillInstances(conifers, conifer, () => ({
    scale: [0.8 + Math.random() * 0.5, 0.9 + Math.random() * 0.9, 0.8 + Math.random() * 0.5],
    tint: [0.28 + Math.random() * 0.05, 0.42, 0.13 + Math.random() * 0.07]
  }));
  scene.add(conifers);

  // ------------------------------------------------------------------ bushes
  const bushCount = 1100;
  const bushes = scatter(track, { count: bushCount, minRoad: ROAD_HALF + 4, minH: 0.7, maxH: 60 });
  const bushGeo = new THREE.IcosahedronGeometry(1.1, 0);
  bushGeo.scale(1, 0.7, 1);
  bushGeo.translate(0, 0.7, 0);
  const bushMat = new THREE.MeshStandardMaterial({ color: 0xffffff, roughness: 0.9, flatShading: true });
  const bushMesh = new THREE.InstancedMesh(bushGeo, bushMat, bushCount);
  bushMesh.castShadow = bushMesh.receiveShadow = true;
  fillInstances(bushMesh, bushes, () => ({
    scale: [0.8 + Math.random() * 0.9, 0.7 + Math.random() * 0.8, 0.8 + Math.random() * 0.9],
    tint: [0.24 + Math.random() * 0.08, 0.45, 0.17 + Math.random() * 0.1]
  }));
  scene.add(bushMesh);

  // ------------------------------------------------------------------- grass
  const grassCount = 7000;
  const blades = scatter(track, {
    count: grassCount, minRoad: ROAD_HALF + 1.2, maxRoad: ROAD_HALF + 34,
    minH: 0.8, maxH: 40, spread: 700
  });
  const bladeGeo = new THREE.PlaneGeometry(1.6, 1.1);
  bladeGeo.translate(0, 0.55, 0);
  const bladeMat = new THREE.MeshStandardMaterial({
    map: grassBlade(), transparent: true, alphaTest: 0.35, side: THREE.DoubleSide,
    roughness: 0.9, color: 0x9fb35c
  });
  const grass = new THREE.InstancedMesh(bladeGeo, bladeMat, Math.max(1, blades.length));
  grass.receiveShadow = true;
  fillInstances(grass, blades, () => ({
    scale: [0.7 + Math.random() * 0.9, 0.7 + Math.random() * 1.1, 1],
    tint: [0.22 + Math.random() * 0.06, 0.5, 0.30 + Math.random() * 0.12]
  }));
  scene.add(grass);

  // ------------------------------------------------------------------- rocks
  const rockGeo = new THREE.IcosahedronGeometry(1, 0);
  const stone = new THREE.MeshStandardMaterial({
    map: (() => { const b = noiseBump(128, 4, 2.2); return b; })(),
    color: 0x8a8276, roughness: 0.72, metalness: 0.06, flatShading: true
  });
  const rockCount = 420;
  const rocks = new THREE.InstancedMesh(rockGeo, stone, rockCount);
  rocks.castShadow = rocks.receiveShadow = true;

  const rockPlaces = [];
  let rguard = 0;
  while (rockPlaces.length < rockCount && rguard < rockCount * 12) {
    rguard++;
    const x = (Math.random() - 0.5) * 760;
    const z = (Math.random() - 0.5) * 760;
    const n = track.nearest(x, z);
    if (n.dist < ROAD_HALF + 2) continue;
    const h = heightAt(x, z, track);
    if (h < -2) continue;
    rockPlaces.push({ x, y: h, z, s: 0.6 + Math.random() * 2.6, r: Math.random() * Math.PI * 2 });
  }
  fillInstances(rocks, rockPlaces, () => ({ scale: [1, 0.62, 1.15], tint: null }));
  scene.add(rocks);

  return { trees: broad.length + conifer.length, bushes: bushes.length, grass: blades.length };
}

/** Additive light shafts angled along the sun. */
export function buildSunShafts(scene, sunDir, count = 26) {
  const geo = new THREE.PlaneGeometry(1, 1);
  const mat = new THREE.MeshBasicMaterial({
    color: 0xffc27a, transparent: true, opacity: 0.10,
    blending: THREE.AdditiveBlending, depthWrite: false, side: THREE.DoubleSide
  });

  const group = new THREE.Group();
  for (let i = 0; i < count; i++) {
    const a = Math.random() * Math.PI * 2;
    const r = 80 + Math.random() * 260;
    const shaft = new THREE.Mesh(geo, mat);
    shaft.position.set(Math.cos(a) * r, 18 + Math.random() * 22, Math.sin(a) * r);
    shaft.scale.set(8 + Math.random() * 12, 38 + Math.random() * 26, 1);
    shaft.rotation.z = -0.35 + Math.random() * 0.2;
    shaft.rotation.y = Math.atan2(sunDir.x, sunDir.z) + (Math.random() - 0.5) * 0.6;
    group.add(shaft);
  }
  scene.add(group);
  return group;
}
