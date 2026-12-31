import * as THREE from 'three';
import { clamp, damp } from './noise.js';
import { heightAt, ROAD_HALF } from './world.js';

export const MAX_SPEED = 62;   // m/s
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

export function buildCarMesh(colorHex) {
  const group = new THREE.Group();

  const bodyMat = new THREE.MeshStandardMaterial({ color: colorHex, roughness: 0.32, metalness: 0.55 });
  const glassMat = new THREE.MeshStandardMaterial({ color: 0x0d1a24, roughness: 0.12, metalness: 0.2 });
  const trimMat = new THREE.MeshStandardMaterial({ color: 0x14151a, roughness: 0.55, metalness: 0.4 });
  const tyreMat = new THREE.MeshStandardMaterial({ color: 0x0a0a0c, roughness: 0.9 });

  const add = (geo, mat, x, y, z, rx = 0) => {
    const m = new THREE.Mesh(geo, mat);
    m.position.set(x, y, z);
    m.rotation.x = rx;
    m.castShadow = true;
    group.add(m);
    return m;
  };

  add(new THREE.BoxGeometry(1.9, 0.5, 4.2), bodyMat, 0, 0.62, 0);
  add(new THREE.BoxGeometry(1.75, 0.3, 1.0), bodyMat, 0, 0.5, 1.95, -0.09);
  add(new THREE.BoxGeometry(1.5, 0.5, 1.9), glassMat, 0, 1.02, -0.2);
  add(new THREE.BoxGeometry(1.8, 0.1, 0.45), trimMat, 0, 0.98, -2.02);
  add(new THREE.BoxGeometry(2.0, 0.08, 0.5), trimMat, 0, 0.28, 2.32);

  const wheels = [];
  const wheelGeo = new THREE.CylinderGeometry(0.38, 0.38, 0.26, 14);
  wheelGeo.rotateZ(Math.PI / 2);
  for (const [x, z] of [[-0.94, 1.32], [0.94, 1.32], [-0.94, -1.36], [0.94, -1.36]]) {
    const w = new THREE.Mesh(wheelGeo, tyreMat);
    w.position.set(x, 0.38, z);
    w.castShadow = true;
    group.add(w);
    wheels.push(w);
  }

  const lightMat = new THREE.MeshBasicMaterial({ color: 0xfff2d0 });
  const tailMat = new THREE.MeshBasicMaterial({ color: 0xff2a12 });
  for (const s of [-1, 1]) {
    const hl = new THREE.Mesh(new THREE.PlaneGeometry(0.42, 0.16), lightMat);
    hl.position.set(s * 0.6, 0.62, 2.12);
    group.add(hl);

    const tl = new THREE.Mesh(new THREE.PlaneGeometry(0.42, 0.16), tailMat);
    tl.position.set(s * 0.62, 0.72, -2.12);
    tl.rotation.y = Math.PI;
    group.add(tl);
  }

  // soft contact shadow blob
  const blob = new THREE.Mesh(
    new THREE.PlaneGeometry(3.4, 5.2),
    new THREE.MeshBasicMaterial({
      map: shadowTexture, transparent: true, depthWrite: false, opacity: 0.85
    })
  );
  blob.rotation.x = -Math.PI / 2;
  blob.position.y = 0.03;
  group.add(blob);

  return { group, wheels };
}

export class Car {
  constructor(scene, { color = 0xe8401a, player = true, startD = 0, lateral = 0, track }) {
    const { group, wheels } = buildCarMesh(color);
    this.mesh = group;
    this.wheels = wheels;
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
      // bots follow the racing line with rubber-banding handled by caller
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

    // lateral grip — drop it to drift
    const lateralVel = this.vel.clone().addScaledVector(fwd, -this.vel.dot(fwd));
    this.drifting = input.drift && Math.abs(speed) > 10;
    const grip = this.drifting ? 2.3 : 8.6;
    this.vel.addScaledVector(lateralVel, -clamp(grip * dt, 0, 1));

    // steering
    const speedFactor = clamp(Math.abs(speed) / 14, 0, 1);
    const turn = (this.drifting ? 2.7 : 1.85) * speedFactor * (speed < 0 ? -1 : 1);
    this.heading += input.steer * turn * dt;

    // off-road drag
    const n = this.track.nearest(this.pos.x, this.pos.z);
    const offRoad = n.dist > ROAD_HALF + 2.0;
    this.vel.multiplyScalar(1 - clamp((offRoad ? 1.15 : 0.055) * dt, 0, 0.8));

    // nitro economy
    if (this.boosting) this.nitro = Math.max(0, this.nitro - 0.34 * dt);
    else if (this.drifting && lateralVel.length() > 3) this.nitro = Math.min(1, this.nitro + 0.40 * dt);

    this.pos.addScaledVector(this.vel, dt);
    this.speed = this.vel.dot(this.forward);

    // stick to the ground
    const groundY = Math.max(
      heightAt(this.pos.x, this.pos.z, this.track),
      n.dist < ROAD_HALF + 1.5 ? n.y : -Infinity
    ) + 0.42;
    this.pos.y = damp(this.pos.y, groundY, 12, dt);

    this.spin += this.speed * dt * 4.5;
    this.syncMesh(input);
  }

  syncMesh(input = { steer: 0 }) {
    this.mesh.position.copy(this.pos);
    this.mesh.rotation.y = this.heading;

    const steerVis = (input.steer || 0) * 0.42;
    this.wheels.forEach((w, i) => {
      w.rotation.x = this.spin;
      if (i < 2) w.rotation.y = steerVis;
    });
  }

  get speedKph() {
    return Math.abs(this.speed) * 3.6;
  }
}
