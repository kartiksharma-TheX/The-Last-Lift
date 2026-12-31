import * as THREE from 'three';

/**
 * Closed circuit spline with an arc-length table.
 * Everything hangs off this: road mesh, terrain corridor, lap logic, bot lines.
 */
export class Track {
  constructor(seed = 7) {
    const count = 14;
    const pts = [];
    for (let i = 0; i < count; i++) {
      const a = (i / count) * Math.PI * 2;
      const radius = 205 + Math.sin(a * 2) * 34 + (Math.sin(a * 3.1 + seed) * 0.5 + 0.5) * 60;
      const y = 4.2 + Math.sin(a * 3 + 0.7) * 2.4 + Math.sin(a * 5.2) * 1.1;
      pts.push(new THREE.Vector3(Math.cos(a) * radius, y, Math.sin(a) * radius));
    }

    this.curve = new THREE.CatmullRomCurve3(pts, true, 'catmullrom', 0.5);
    this.count = 520;
    this.samples = this.curve.getSpacedPoints(this.count);
    this.samples.pop(); // last == first on a closed curve
    this.count = this.samples.length;

    // arc length between evenly spaced samples
    this.step = this.curve.getLength() / this.count;
    this.length = this.step * this.count;
  }

  pointAt(d) {
    const t = ((d % this.length) + this.length) % this.length;
    return this.samples[Math.floor(t / this.step) % this.count];
  }

  tangentAt(d) {
    const d2 = 6;
    const a = this.pointAt(d - d2);
    const b = this.pointAt(d + d2);
    return b.clone().sub(a).setY(0).normalize();
  }

  /** Nearest centreline sample to a world position (XZ). */
  nearest(x, z) {
    let best = Infinity, bestIdx = 0;
    const stride = 3;
    for (let i = 0; i < this.count; i += stride) {
      const p = this.samples[i];
      const dx = p.x - x, dz = p.z - z;
      const d = dx * dx + dz * dz;
      if (d < best) { best = d; bestIdx = i; }
    }
    for (let k = -stride; k <= stride; k++) {
      const i = (bestIdx + k + this.count) % this.count;
      const p = this.samples[i];
      const dx = p.x - x, dz = p.z - z;
      const d = dx * dx + dz * dz;
      if (d < best) { best = d; bestIdx = i; }
    }
    const p = this.samples[bestIdx];
    return { dist: Math.sqrt(best), y: p.y, d: bestIdx * this.step, index: bestIdx };
  }
}
