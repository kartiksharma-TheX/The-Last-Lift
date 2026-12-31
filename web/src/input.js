/** Unified input: touch buttons + keyboard fallback. */
export function createInput() {
  const state = { steer: 0, brake: false, drift: false, boost: false };
  const held = { left: false, right: false, brake: false, drift: false, boost: false };
  const keys = new Set();

  const bind = (id, name) => {
    const el = document.getElementById(id);
    if (!el) return;
    const down = (e) => { e.preventDefault(); held[name] = true; el.classList.add('pressed'); };
    const up = (e) => { e.preventDefault(); held[name] = false; el.classList.remove('pressed'); };
    el.addEventListener('pointerdown', down);
    el.addEventListener('pointerup', up);
    el.addEventListener('pointercancel', up);
    el.addEventListener('pointerleave', up);
  };

  bind('btn-left', 'left');
  bind('btn-right', 'right');
  bind('btn-brake', 'brake');
  bind('btn-drift', 'drift');
  bind('btn-boost', 'boost');

  window.addEventListener('keydown', (e) => {
    keys.add(e.code);
    if (['Space', 'ArrowUp', 'ArrowDown', 'ArrowLeft', 'ArrowRight'].includes(e.code)) e.preventDefault();
  });
  window.addEventListener('keyup', (e) => keys.delete(e.code));

  return {
    sample() {
      let steer = 0;
      if (held.left || keys.has('KeyA') || keys.has('ArrowLeft')) steer -= 1;
      if (held.right || keys.has('KeyD') || keys.has('ArrowRight')) steer += 1;

      state.steer = steer;
      state.brake = held.brake || keys.has('KeyS') || keys.has('ArrowDown');
      state.drift = held.drift || keys.has('ShiftLeft');
      state.boost = held.boost || keys.has('Space');
      return state;
    }
  };
}
