import * as THREE from 'three';
import { clamp, damp } from './noise.js';
import { heightAt, ROAD_HALF } from './world.js';
import { glowSprite } from './textures.js';

export const MAX_SPEED = 62;
export const ENGINE = 26;
export const NITRO_MULT = 1.75;

const shadowTexture = (() => {
  const s = 128;
  const c = document.createElement('canvas');
  c.width = c.height = s;
  const ctx = c.getContext('2d');
  const g = ctx.createRadialGradient(s / 2, s / 2, 0, s / 2, s / 2, s / 2);
  g.addColorStop(0, 'rgba(0,0,0,0.55)');
  g.addColorStop(0.6, 'rgba(0,0,0,0.22)');
  g.addColorStop(1, 'rgba(0,0,0,0)');
  ctx.fillStyle = g;
  ctx.fillRect(0, 0, s, s);
  return new THREE.CanvasTexture(c);
})();

/** Taper a box into a wedge: lower/scale the vertices in front of `fromZ`. */
function taper(geo, axisCheck, fn) {
  const p = geo.attributes.position;
  for (let i = 0; i < p.count; i++) {
    const [vx, vy, vz] = [p.getX(i), p.getY(i), p.getZ(i)];
    const out = fn(vx, vy, vz);
    if (out) p.setXYZ(i, out[0], out[1], out[2]);
  }
  p.needsUpdate = true;
  geo.computeVertexNormals();
}

export function buildCarMesh(colorHex, { player = true } = {}) {
  const group = new THREE.Group();

  const bodyMat = new THREE.MeshStandardMaterial({ color: colorHex, roughness: 0.26, metalness: 0.72 });
  const glassMat = new THREE.MeshStandardMaterial({ color: 0x0a1620, roughness: 0.08, metalness: 0.4 });
  const trimMat = new THREE.MeshStandardMaterial({ color: 0x101116, roughness: 0.5, metalness: 0.5 });
  const tyreMat = new THREE.MeshStandardMaterial({ color: 0x0a0a0c, roughness: 0.92 });
  const rimMat = new THREE.MeshStandardMaterial({ color: 0xc9ced6, roughness: 0.28, metalness: 0.95 });

  const add = (geo, mat, x, y, z, rx = 0) => {
    const m = new THREE.Mesh(geo, mat);
    m.position.set(x, y, z);
    m.rotation.x = rx;
    m.castShadow = true;
    group.add(m);
    return m;
  };

  // --- main hull: wide at the middle, wedged at the nose
  const hull = new THREE.BoxGeometry(1.92, 0.5, 4.3, 1, 1, 3);
  taper(hull, null, (x, y, z) => {
    let ny = y, nx = x;
    if (z > 1.2) ny = y - (z - 1.2) * 0.16;      // sloping bonnet
    if (z > 1.8) nx = x * 0.86;                   // narrowing nose
    if (z < -1.7 && y > 0) ny = y + 0.06;         // slight rear kick-up
    return [nx, ny, z];
  });
  add(hull, bodyMat, 0, 0.62, 0);

  // splitter + side skirts
  add(new THREE.BoxGeometry(2.02, 0.08, 0.55), trimMat, 0, 0.26, 2.3);
  add(new THREE.BoxGeometry(2.06, 0.1, 2.4), trimMat, 0, 0.3, 0);

  // --- cabin, tapered like a greenhouse
  const cabin = new THREE.BoxGeometry(1.52, 0.5, 2.0, 1, 1, 1);
  taper(cabin, null, (x, y, z) => (y > 0 ? [x * 0.84, y, z * 0.86] : [x, y, z]));
  add(cabin, glassMat, 0, 1.02, -0.18);

  // roof + wing
  add(new THREE.BoxGeometry(1.34, 0.1, 1.5), bodyMat, 0, 1.3, -0.2);
  add(new THREE.BoxGeometry(1.86, 0.1, 0.46), trimMat, 0, 1.02, -2.06);
  for (const s of [-1, 1]) {
    add(new THREE.BoxGeometry(0.1, 0.34, 0.12), trimMat, s * 0.86, 0.86, -2.02);
  }

  // --- wheels + rims
  const wheels = [];
  const wheelGeo = new THREE.CylinderGeometry(0.39, 0.39, 0.28, 16);
  wheelGeo.rotateZ(Math.PI / 2);
  const rimGeo = new THREE.CylinderGeometry(0.23, 0.23, 0.3, 10);
  rimGeo.rotateZ(Math.PI / 2);

  for (const [x, z] of [[-0.95, 1.32], [0.95, 1.32], [-0.95, -1.36], [0.95, -1.36]]) {
    const w = new THREE.Mesh(wheelGeo, tyreMat);
    w.position.set(x, 0.39, z);
    w.castShadow = true;
    group.add(w);

    const rim = new THREE.Mesh(rimGeo, rimMat);
    rim.position.set(0, 0, 0);
    w.add(rim);

    wheels.push(w);
  }

  // --- lights
  const headMat = new THREE.MeshBasicMaterial({ color: 0xfff4dc });
  const tailMat = new THREE.MeshStandardMaterial({
    color: 0x4a0b06, emissive: new THREE.Color(0xff2a12), emissiveIntensity: 1.2, roughness: 0.4
  });

  for (const s of [-1, 1]) {
    const hl = new THREE.Mesh(new THREE.PlaneGeometry(0.46, 0.17), headMat);
    hl.position.set(s * 0.58, 0.6, 2.16);
    hl.rotation.x = -0.12;
    group.add(hl);

    const halo = new THREE.Sprite(new THREE.SpriteMaterial({
      map: glowSprite('#fff0cf'), blending: THREE.AdditiveBlending,
      depthWrite: false, transparent: true, opacity: 0.75
    }));
    halo.position.set(s * 0.58, 0.6, 2.24);
    halo.scale.set(2.2, 2.2, 1);
    group.add(halo);

    const tl = new THREE.Mesh(new THREE.PlaneGeometry(0.5, 0.18), tailMat);
    tl.position.set(s * 0.62, 0.74, -2.16);
    tl.rotation.y = Math.PI;
    group.add(tl);
  }

  const tailGlow = new THREE.Sprite(new THREE.SpriteMaterial({
    map: glowSprite('#ff3a1e'), blending: THREE.AdditiveBlending,
    depthWrite: false, transparent: true, opacity: 0.35
  }));
  tailGlow.position.set(0, 0.74, -2.3);
  tailGlow.scale.set(3.4, 1.6, 1);
  group.add(tailGlow);

  // --- nitro flame
  const flame = new THREE.Mesh(
    new THREE.ConeGeometry(0.34, 2.4, 8, 1, true),
    new THREE.MeshBasicMaterial({
      color: 0x8fe9ff, transparent: true, opacity: 0.85,
      blending: THREE.AdditiveBlending, depthWrite: false, side: THREE.DoubleSide
    })
  );
  flame.rotation.x = Math.PI / 2;
  flame.position.set(0, 0.62, -2.6);
  flame.visible = false;
  group.add(flame);

  // --- soft contact shadow
  const blob = new THREE.Mesh(
    new THREE.PlaneGeometry(3.6, 5.4),
    new THREE.MeshBasicMaterial({ map: shadowTexture, transparent: true, depthWrite: false, opacity: 0.9 })
  );
  blob.rotation.x = -Math.PI / 2;
  blob.position.y = 0.03;
  group.add(blob);

  // --- player-only underglow
  let underglow = null;
  if (player) {
    underglow = new THREE.Mesh(
      new THREE.PlaneGeometry(3.0, 5.2),
      new THREE.MeshBasicMaterial({
        map: glowSprite('#ff7a2f'), transparent: true, opacity: 0.35,
        blending: THREE.AdditiveBlending, depthWrite: false
      })
    );
    underglow.rotation.x = -Math.PI / 2;
    underglow.position.y = 0.06;
    group.add(underglow);
  }

  return { group, wheels, tailMat, tailGlow, flame, underglow };
}

export class Car {
  constructor(scene, { color = 0xe8401a, player = true, startD = 0, lateral = 0, track }) {
    const parts = buildCarMesh(color, { player });
    this.mesh = parts.group;
    this.wheels = parts.wheels;
    this.tailMat = parts.tailMat;
    this.tailGlow = parts.tailGlow;
    this.flame = parts.flame;
    this.underglow = parts.underglow;

    this.player = player;
    this.track = track;

    const p = track.pointAt(startD);
    const t = track.tangentAt(startD);
    const side = new THREE.Vector3().crossVectors(new THREE.Vector3(0, 1, 0), t).normalize();

    this.pos = p.clone().addScaledVector(side, lateral);
    this.pos.y = p.y + 0.42;
    this.heading = Math.atan2(t.x, t.z);
    this.vel = new THREE.Vector3();
    this.nitro = 0.55;
    this.boosting = false;
    this.drifting = false;
    this.speed = 0;
    this.spin = 0;

    if (!player) {
      this.botD = startD;
      this.botLateral = lateral;
      this.botSpeed = 34 + Math.random() * 4;
    }

    scene.add(this.mesh);
    this.syncMesh();
  }

  get forward() {
    return new THREE.Vector3(Math.sin(this.heading), 0, Math.cos(this.heading));
  }

  update(dt, input) {
    const fwd = this.forward;

    if (!this.player) {
      this.botD += this.botSpeed * dt;
      const p = this.track.pointAt(this.botD);
      const t = this.track.tangentAt(this.botD);
      const side = new THREE.Vector3().crossVectors(new THREE.Vector3(0, 1, 0), t).normalize();
      const target = p.clone().addScaledVector(side, this.botLateral);
      target.y = p.y + 0.42;

      this.pos.lerp(target, clamp(dt * 8, 0, 1));
      this.heading = Math.atan2(t.x, t.z);
      this.speed = this.botSpeed;
      this.syncMesh();
      return;
    }

    let speed = this.vel.dot(fwd);
    this.boosting = input.boost && this.nitro > 0.02;
    const boostMul = this.boosting ? NITRO_MULT : 1;
    const maxS = MAX_SPEED * boostMul;

    let accel = ENGINE * boostMul * (1 - clamp(speed / maxS, 0, 1));
    if (input.brake) accel = speed > 1.5 ? -34 : -11;
    this.vel.addScaledVector(fwd, accel * dt);

    const lateralVel = this.vel.clone().addScaledVector(fwd, -this.vel.dot(fwd));
    this.drifting = input.drift && Math.abs(speed) > 10;
    const grip = this.drifting ? 2.3 : 8.6;
    this.vel.addScaledVector(lateralVel, -clamp(grip * dt, 0, 1));

    const speedFactor = clamp(Math.abs(speed) / 14, 0, 1);
    const turn = (this.drifting ? 2.7 : 1.85) * speedFactor * (speed < 0 ? -1 : 1);
    this.heading += input.steer * turn * dt;

    const n = this.track.nearest(this.pos.x, this.pos.z);
    const offRoad = n.dist > ROAD_HALF + 2.0;
    this.vel.multiplyScalar(1 - clamp((offRoad ? 1.15 : 0.055) * dt, 0, 0.8));

    if (this.boosting) this.nitro = Math.max(0, this.nitro - 0.34 * dt);
    else if (this.drifting && lateralVel.length() > 3) this.nitro = Math.min(1, this.nitro + 0.40 * dt);

    this.pos.addScaledVector(this.vel, dt);
    this.speed = this.vel.dot(this.forward);

    const groundY = Math.max(
      heightAt(this.pos.x, this.pos.z, this.track),
      n.dist < ROAD_HALF + 1.5 ? n.y : -Infinity
    ) + 0.42;
    this.pos.y = damp(this.pos.y, groundY, 12, dt);

    this.spin += this.speed * dt * 4.5;
    this.syncMesh(input);
  }

  syncMesh(input = { steer: 0, brake: false }) {
    this.mesh.position.copy(this.pos);
    this.mesh.rotation.y = this.heading;

    const steerVis = (input.steer || 0) * 0.42;
    this.wheels.forEach((w, i) => {
      w.rotation.x = this.spin;
      if (i < 2) w.rotation.y = steerVis;
    });

    if (this.tailMat) {
      this.tailMat.emissiveIntensity = input.brake ? 4.2 : 1.2;
    }
    if (this.tailGlow) {
      this.tailGlow.material.opacity = input.brake ? 0.95 : 0.35;
    }
    if (this.flame) {
      this.flame.visible = this.boosting;
      if (this.boosting) {
        const s = 0.8 + Math.random() * 0.6;
        this.flame.scale.set(s, s * (0.9 + Math.random() * 0.4), s);
      }
    }
    if (this.underglow) {
      this.underglow.material.opacity = this.boosting ? 0.6 : 0.32;
    }
  }

  get speedKph() {
    return Math.abs(this.speed) * 3.6;
  }
}
