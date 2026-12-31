// Surface any startup error on screen instead of a black canvas.
window.addEventListener('error', (e) => {
  const el = document.getElementById('loading');
  if (!el) return;
  el.classList.remove('hidden');
  el.innerHTML = '<h1>ERROR</h1><p style="max-width:80vw;text-align:center">'
    + (e.message || 'unknown') + '</p><p>'
    + ((e.filename || '').split('/').pop()) + ':' + (e.lineno || '') + '</p>';
});

import * as THREE from 'three';
import { Track } from './track.js';
import { buildTerrain, buildRoad, heightAt } from './world.js';
import { buildSky } from './sky.js';
import { buildWater } from './water.js';
import { buildVegetation, buildSunShafts } from './vegetation.js';
import { buildKerbs, buildSigns, buildStartGate, buildRoadFurniture } from './props.js';
import { Car } from './car.js';
import { buildPostFX } from './postfx.js';
import { createInput } from './input.js';
import { createHud } from './hud.js';
import { clamp, damp } from './noise.js';

const TOTAL_LAPS = 3;
const COUNTDOWN = 3.9;

const canvas = document.getElementById('scene');
const renderer = new THREE.WebGLRenderer({ canvas, antialias: true, powerPreference: 'high-performance' });
renderer.setPixelRatio(Math.min(window.devicePixelRatio, 2));
renderer.setSize(window.innerWidth, window.innerHeight);

const scene = new THREE.Scene();
const camera = new THREE.PerspectiveCamera(62, window.innerWidth / window.innerHeight, 0.25, 1500);

const { sun, sunDir } = buildSky(scene, renderer);

const track = new Track();

buildTerrain(track, scene);
buildRoad(track, scene);
const water = buildWater(scene, 0);

buildKerbs(track, scene);
buildStartGate(track, scene);
buildSigns(track, scene, 12);
buildRoadFurniture(track, scene, 28);

const veg = buildVegetation(track, scene);
buildSunShafts(scene, sunDir, 24);
console.log('[phoenix] vegetation', veg);

const player = new Car(scene, { color: 0xff5a1f, player: true, startD: 0, lateral: 0, track });

const rivalColors = [0x2f6fe0, 0xe7c81f, 0x3fb277];
const bots = rivalColors.map((c, i) => new Car(scene, {
  color: c,
  player: false,
  startD: track.length - 10 - i * 7,
  lateral: (i - 1) * 3.6,
  track
}));

const post = buildPostFX(renderer, scene, camera);
const input = createInput();
const hud = createHud(TOTAL_LAPS);

// ---------------------------------------------------------------- race state
let raceTime = 0;
let countdown = COUNTDOWN;
let started = false;
let lap = 1;
let lastIndex = track.nearest(player.pos.x, player.pos.z).index;
let position = 1;
let shake = 0;

const camPos = new THREE.Vector3();
const camLook = new THREE.Vector3();
let camInit = false;

// place the camera behind the car on frame one
camPos.copy(player.pos).addScaledVector(player.forward, -9).add(new THREE.Vector3(0, 3.4, 0));

const clock = new THREE.Clock();
let elapsed = 0;

function frame() {
  requestAnimationFrame(frame);
  const dt = Math.min(clock.getDelta(), 0.05);
  elapsed += dt;

  const raw = input.sample();
  const locked = !started;
  const cmd = {
    steer: locked ? 0 : raw.steer,
    brake: !locked && raw.brake,
    drift: !locked && raw.drift,
    boost: !locked && raw.boost
  };

  // countdown
  if (!started) {
    countdown -= dt;
    if (countdown <= 0.9) started = true;
  } else {
    raceTime += dt;
  }

  // bots get a little rubber-banding toward the player
  const playerD = lap * track.length + track.nearest(player.pos.x, player.pos.z).d;
  bots.forEach((b, i) => {
    const gap = b.botD - playerD;
    b.botSpeed = clamp(34 + i * 1.6 - gap * 0.015, 22, 52);
    b.update(dt, cmd);
  });

  player.update(dt, cmd);

  // lap counting
  const ni = track.nearest(player.pos.x, player.pos.z).index;
  const n = track.count;
  if (started && lastIndex > n * 0.75 && ni < n * 0.25) {
    if (raceTime > 8) lap = Math.min(lap + 1, TOTAL_LAPS);
  }
  lastIndex = ni;

  // position
  position = 1;
  const pD = lap * track.length + ni * track.step;
  bots.forEach((b) => { if (b.botD > pD) position++; });

  // chase camera
  const speed01 = clamp(player.speedKph / 220, 0, 1);
  const back = 8.4 + speed01 * 2.4;
  const up = 3.3 - speed01 * 0.45;
  const desired = player.pos.clone()
    .addScaledVector(player.forward, -back)
    .add(new THREE.Vector3(0, up, 0));

  if (!camInit) { camPos.copy(desired); camInit = true; }
  camPos.x = damp(camPos.x, desired.x, 7, dt);
  camPos.y = damp(camPos.y, desired.y, 6, dt);
  camPos.z = damp(camPos.z, desired.z, 7, dt);

  camera.position.copy(camPos);
  camLook.copy(player.pos).addScaledVector(player.forward, 7).add(new THREE.Vector3(0, 1.1, 0));
  camera.lookAt(camLook);

  const targetFov = 60 + speed01 * speed01 * 24;
  camera.fov = damp(camera.fov, targetFov, 4, dt);
  camera.updateProjectionMatrix();

  if (shake > 0.001) {
    shake = damp(shake, 0, 4, dt);
    camera.position.x += (Math.random() - 0.5) * shake;
    camera.position.y += (Math.random() - 0.5) * shake;
  }

  // sun follows the player so shadow resolution stays useful
  sun.position.copy(player.pos).addScaledVector(sunDir, 260);
  sun.target.position.copy(player.pos);
  sun.target.updateMatrixWorld();

  water.update(elapsed);
  post.setSpeed(speed01, dt);
  post.update(elapsed);

  hud.set({
    speedKph: player.speedKph,
    nitroLevel: player.nitro,
    lapNum: lap,
    position,
    raceTime,
    countdownValue: started ? (raceTime < 1.4 ? 0 : -1) : Math.max(1, Math.ceil(countdown - 0.9)),
    drifting: player.drifting,
    boosting: player.boosting
  });

  post.render(dt);
}

window.addEventListener('resize', () => {
  const w = window.innerWidth, h = window.innerHeight;
  camera.aspect = w / h;
  camera.updateProjectionMatrix();
  renderer.setSize(w, h);
  post.resize(w, h);
});

// hide the loading veil once the first frame is on screen
requestAnimationFrame(() => {
  frame();
  document.getElementById('loading').classList.add('hidden');
});

// expose a couple of handles for debugging from the console
window.__phoenix = { scene, track, player, heightAt };
