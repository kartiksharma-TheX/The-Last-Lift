const el = (id) => document.getElementById(id);

export function createHud(totalLaps) {
  const speed = el('speed');
  const nitro = el('nitro-fill');
  const lap = el('lap');
  const pos = el('pos');
  const time = el('time');
  const countdown = el('countdown');
  const drift = el('drift');

  return {
    set({ speedKph, nitroLevel, lapNum, position, raceTime, countdownValue, drifting, boosting }) {
      speed.textContent = Math.round(speedKph);
      speed.classList.toggle('boosting', !!boosting);
      nitro.style.width = `${Math.round(nitroLevel * 100)}%`;
      nitro.classList.toggle('low', nitroLevel < 0.15);
      lap.textContent = `LAP ${lapNum}/${totalLaps}`;
      pos.textContent = ordinal(position);
      time.textContent = formatTime(raceTime);
      drift.style.opacity = drifting ? '1' : '0';

      if (countdownValue > 0) {
        countdown.textContent = countdownValue;
        countdown.style.opacity = '1';
        countdown.style.transform = 'scale(1.15)';
      } else if (countdownValue === 0) {
        countdown.textContent = 'GO';
        countdown.style.opacity = '1';
        countdown.style.transform = 'scale(1)';
      } else {
        countdown.style.opacity = '0';
      }
    }
  };
}

function ordinal(n) {
  const s = ['th', 'st', 'nd', 'rd'];
  const v = n % 100;
  return n + (s[(v - 20) % 10] || s[v] || s[0]);
}

function formatTime(sec) {
  const m = Math.floor(sec / 60);
  const s = sec - m * 60;
  return `${m}:${s.toFixed(2).padStart(5, '0')}`;
}
