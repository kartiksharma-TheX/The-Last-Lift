import * as THREE from 'three';
import { ROAD_HALF } from './world.js';
import { kerbStripe, neonSign, glowSprite } from './textures.js';

const up = new THREE.Vector3(0, 1, 0);

/** Red/white kerbs on the corners where curvature is high. */
export function buildKerbs(track, scene) {
  const tex = kerbStripe();
  const mat = new THREE.MeshStandardMaterial({ map: tex, roughness: 0.7, metalness: 0.05 });
  const geo = new THREE.BoxGeometry(0.55, 0.12, track.step * 2.2);

  const spots = [];
  for (let i = 0; i < track.count; i += 2) {
    const d = i * track.step;
    const t1 = track.tangentAt(d);
    const t2 = track.tangentAt(d + track.step * 4);
    const curvature = 1 - Math.abs(t1.dot(t2));
    if (curvature > 0.006) spots.push(i);
  }

  const inst = new THREE.InstancedMesh(geo, mat, Math.max(1, spots.length * 2));
  const m = new THREE.Matrix4();
  const q = new THREE.Quaternion();
  const pos = new THREE.Vector3();
  let n = 0;

  for (const i of spots) {
    const d = i * track.step;
    const p = track.pointAt(d);
    const t = track.tangentAt(d);
    const side = new THREE.Vector3().crossVectors(up, t).normalize();
    q.setFromUnitVectors(new THREE.Vector3(0, 0, 1), t);

    for (const s of [-1, 1]) {
      pos.copy(p).addScaledVector(side, s * (ROAD_HALF - 0.3));
      pos.y += 0.08;
      m.compose(pos, q, new THREE.Vector3(1, 1, 1));
      inst.setMatrixAt(n++, m);
    }
  }
  inst.count = n;
  inst.instanceMatrix.needsUpdate = true;
  inst.receiveShadow = true;
  scene.add(inst);
  return n;
}

/** Glowing boards around the circuit - they give the track an identity at night. */
export function buildSigns(track, scene, count = 16) {
  const words = ['PHOENIX', 'DYNASTY', 'APEX', 'SECTOR 7', 'BOOST', 'DRIFT', 'LAP 3', 'NO BRAKES'];
  const colors = ['#ff7a2f', '#ffcf5c', '#5ce1ff', '#ff4d6d'];
  const group = new THREE.Group();

  for (let i = 0; i < count; i++) {
    const d = (i / count) * track.length + 40;
    const p = track.pointAt(d);
    const t = track.tangentAt(d);
    const side = new THREE.Vector3().crossVectors(up, t).normalize();
    const sideSign = i % 2 === 0 ? 1 : -1;

    const base = p.clone().addScaledVector(side, sideSign * (ROAD_HALF + 7));
    base.y += 0;

    const word = words[i % words.length];
    const color = colors[i % colors.length];
    const tex = neonSign(word, color);

    const panelMat = new THREE.MeshStandardMaterial({
      map: tex,
      emissive: new THREE.Color(color),
      emissiveMap: tex,
      emissiveIntensity: 2.4,
      roughness: 0.5,
      metalness: 0.2,
      side: THREE.DoubleSide
    });

    const board = new THREE.Mesh(new THREE.PlaneGeometry(9, 3.4), panelMat);
    board.position.copy(base).add(new THREE.Vector3(0, 5.2, 0));
    board.rotation.y = Math.atan2(t.x, t.z) + Math.PI / 2;
    board.castShadow = false;
    group.add(board);

    // posts
    const postMat = new THREE.MeshStandardMaterial({ color: 0x1b1e24, roughness: 0.7, metalness: 0.5 });
    for (const s of [-1, 1]) {
      const post = new THREE.Mesh(new THREE.BoxGeometry(0.28, 5.2, 0.28), postMat);
      post.position.copy(base).add(new THREE.Vector3(s * 3.4, 2.6, 0));
      post.castShadow = true;
      group.add(post);
    }

    // bloom trap: additive halo behind the board
    const halo = new THREE.Sprite(new THREE.SpriteMaterial({
      map: glowSprite(color),
      color: new THREE.Color(color),
      blending: THREE.AdditiveBlending,
      depthWrite: false,
      transparent: true,
      opacity: 0.55
    }));
    halo.position.copy(board.position);
    halo.scale.set(16, 8, 1);
    group.add(halo);
  }

  scene.add(group);
  return group;
}

/** Start / finish gantry with lit gate and a chequered strip on the tarmac. */
export function buildStartGate(track, scene) {
  const p = track.pointAt(0);
  const t = track.tangentAt(0);
  const side = new THREE.Vector3().crossVectors(up, t).normalize();
  const yaw = Math.atan2(t.x, t.z);

  const group = new THREE.Group();
  group.position.copy(p);
  group.rotation.y = yaw;

  const steel = new THREE.MeshStandardMaterial({ color: 0x2a2f38, roughness: 0.45, metalness: 0.75 });
  const span = ROAD_HALF + 2.4;

  for (const s of [-1, 1]) {
    const pillar = new THREE.Mesh(new THREE.BoxGeometry(0.7, 7.4, 0.7), steel);
    pillar.position.set(s * span, 3.7, 0);
    pillar.castShadow = true;
    group.add(pillar);
  }

  const beam = new THREE.Mesh(new THREE.BoxGeometry(span * 2 + 1.4, 1.5, 0.9), steel);
  beam.position.set(0, 7.6, 0);
  beam.castShadow = true;
  group.add(beam);

  const signTex = neonSign('START', '#7cf3ff');
  const banner = new THREE.Mesh(
    new THREE.PlaneGeometry(span * 1.7, 2.0),
    new THREE.MeshStandardMaterial({
      map: signTex, emissive: new THREE.Color('#7cf3ff'), emissiveMap: signTex,
      emissiveIntensity: 2.8, side: THREE.DoubleSide
    })
  );
  banner.position.set(0, 7.6, -0.5);
  banner.rotation.y = Math.PI;
  group.add(banner);

  const bannerBack = banner.clone();
  bannerBack.position.z = 0.5;
  bannerBack.rotation.y = 0;
  group.add(bannerBack);

  // gate lights
  const lightGeo = new THREE.SphereGeometry(0.22, 8, 6);
  const lightMat = new THREE.MeshBasicMaterial({ color: 0xffd08a });
  for (let i = -4; i <= 4; i++) {
    const bulb = new THREE.Mesh(lightGeo, lightMat);
    bulb.position.set(i * (span / 4.6), 6.6, 0);
    group.add(bulb);

    const halo = new THREE.Sprite(new THREE.SpriteMaterial({
      map: glowSprite('#ffcf8a'), blending: THREE.AdditiveBlending,
      depthWrite: false, transparent: true, opacity: 0.7
    }));
    halo.position.copy(bulb.position);
    halo.scale.set(2.4, 2.4, 1);
    group.add(halo);
  }

  // chequered strip
  const strip = new THREE.Mesh(
    new THREE.PlaneGeometry(ROAD_HALF * 2, 2.6),
    new THREE.MeshStandardMaterial({ color: 0xf2f2f2, roughness: 0.6, emissive: 0x222222 })
  );
  strip.rotation.x = -Math.PI / 2;
  strip.position.set(0, 0.1, 0);
  group.add(strip);

  scene.add(group);
  return group;
}

/** Telegraph poles + lamp posts down the straights, for depth cues at speed. */
export function buildRoadFurniture(track, scene, count = 46) {
  const poleMat = new THREE.MeshStandardMaterial({ color: 0x23262c, roughness: 0.8, metalness: 0.35 });
  const lampMat = new THREE.MeshBasicMaterial({ color: 0xffcf8a });
  const group = new THREE.Group();

  for (let i = 0; i < count; i++) {
    const d = (i / count) * track.length;
    const p = track.pointAt(d);
    const t = track.tangentAt(d);
    const side = new THREE.Vector3().crossVectors(up, t).normalize();
    const sign = i % 2 === 0 ? 1 : -1;
    const base = p.clone().addScaledVector(side, sign * (ROAD_HALF + 3.2));

    const pole = new THREE.Mesh(new THREE.CylinderGeometry(0.11, 0.16, 6.4, 6), poleMat);
    pole.position.copy(base).add(new THREE.Vector3(0, 3.2, 0));
    pole.castShadow = true;
    group.add(pole);

    const arm = new THREE.Mesh(new THREE.BoxGeometry(1.5, 0.12, 0.12), poleMat);
    arm.position.copy(base).add(new THREE.Vector3(-sign * 0.7, 6.3, 0));
    group.add(arm);

    const lamp = new THREE.Mesh(new THREE.SphereGeometry(0.22, 8, 6), lampMat);
    lamp.position.copy(base).add(new THREE.Vector3(-sign * 1.35, 6.2, 0));
    group.add(lamp);

    if (i % 3 === 0) {
      const halo = new THREE.Sprite(new THREE.SpriteMaterial({
        map: glowSprite('#ffca86'), blending: THREE.AdditiveBlending,
        depthWrite: false, transparent: true, opacity: 0.6
      }));
      halo.position.copy(lamp.position);
      halo.scale.set(3, 3, 1);
      group.add(halo);
    }
  }

  scene.add(group);
  return group;
}
