import * as THREE from 'three';
import { heightAt, ROAD_HALF } from './world.js';
import { smoothstep } from './noise.js';

/**
 * Instanced forest + rocks: a whole valley of trees from a handful of draw calls.
 */
export function buildVegetation(track, scene, count = 1600) {
  const trunkGeo = new THREE.CylinderGeometry(0.24, 0.42, 3.4, 5, 1);
  trunkGeo.translate(0, 1.7, 0);

  const canopyGeo = new THREE.IcosahedronGeometry(2.1, 0);
  canopyGeo.translate(0, 4.3, 0);

  const trunkMat = new THREE.MeshStandardMaterial({ color: 0x4a3524, roughness: 0.95 });
  const canopyMat = new THREE.MeshStandardMaterial({
    color: 0xffffff, roughness: 0.86, vertexColors: false, flatShading: true
  });

  const trunk = new THREE.InstancedMesh(trunkGeo, trunkMat, count);
  const canopy = new THREE.InstancedMesh(canopyGeo, canopyMat, count);
  trunk.castShadow = true;
  canopy.castShadow = true;
  canopy.receiveShadow = true;

  const m = new THREE.Matrix4();
  const q = new THREE.Quaternion();
  const pos = new THREE.Vector3();
  const scl = new THREE.Vector3();
  const color = new THREE.Color();

  let placed = 0;
  let guard = 0;
  while (placed < count && guard < count * 10) {
    guard++;
    const x = (Math.random() - 0.5) * 880;
    const z = (Math.random() - 0.5) * 880;
    const n = track.nearest(x, z);
    if (n.dist < ROAD_HALF + 9) continue;

    const h = heightAt(x, z, track);
    if (h < 1.2) continue;
    if (h > 90) continue;
    // denser low down, sparse on the peaks
    if (Math.random() > 1.05 - smoothstep(10, 80, h) * 0.8) continue;

    const s = 0.75 + Math.random() * 0.9;
    pos.set(x, h - 0.15, z);
    scl.set(s, s * (0.9 + Math.random() * 0.35), s);
    q.setFromAxisAngle(new THREE.Vector3(0, 1, 0), Math.random() * Math.PI * 2);
    m.compose(pos, q, scl);

    trunk.setMatrixAt(placed, m);
    canopy.setMatrixAt(placed, m);

    // autumn / green mix, warmer in the low sun
    const t = Math.random();
    color.setHSL(0.22 + t * 0.10, 0.42 + t * 0.2, 0.20 + t * 0.16);
    canopy.setColorAt(placed, color);

    placed++;
  }

  trunk.count = placed;
  canopy.count = placed;
  trunk.instanceMatrix.needsUpdate = true;
  canopy.instanceMatrix.needsUpdate = true;
  if (canopy.instanceColor) canopy.instanceColor.needsUpdate = true;

  scene.add(trunk, canopy);

  // rocks along the shoreline and road cuts
  const rockGeo = new THREE.IcosahedronGeometry(1, 0);
  const rockMat = new THREE.MeshStandardMaterial({ color: 0x6b6257, roughness: 0.95, flatShading: true });
  const rockCount = 260;
  const rocks = new THREE.InstancedMesh(rockGeo, rockMat, rockCount);
  rocks.castShadow = true;
  rocks.receiveShadow = true;

  let rplaced = 0;
  let rguard = 0;
  while (rplaced < rockCount && rguard < rockCount * 10) {
    rguard++;
    const x = (Math.random() - 0.5) * 700;
    const z = (Math.random() - 0.5) * 700;
    const n = track.nearest(x, z);
    if (n.dist < ROAD_HALF + 2) continue;

    const h = heightAt(x, z, track);
    if (h < -1.5) continue;

    const s = 0.6 + Math.random() * 2.4;
    pos.set(x, h + s * 0.18, z);
    scl.set(s, s * 0.62, s * 1.15);
    q.setFromEuler(new THREE.Euler(Math.random() * 0.5, Math.random() * Math.PI, Math.random() * 0.5));
    m.compose(pos, q, scl);
    rocks.setMatrixAt(rplaced++, m);
  }
  rocks.count = rplaced;
  rocks.instanceMatrix.needsUpdate = true;
  scene.add(rocks);

  return { placed, rplaced };
}

/** Light shafts: additive quads angled along the sun, cheap volumetric feel. */
export function buildSunShafts(scene, sunDir, count = 26) {
  const geo = new THREE.PlaneGeometry(1, 1);
  const mat = new THREE.MeshBasicMaterial({
    color: 0xffc27a,
    transparent: true,
    opacity: 0.10,
    blending: THREE.AdditiveBlending,
    depthWrite: false,
    side: THREE.DoubleSide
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
