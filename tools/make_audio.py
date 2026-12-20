import os, math, wave, struct
import numpy as np

ROOT = "/scratch/work/THE-LAST-LIFT"
OUT = os.path.join(ROOT, "Assets/Resources/Audio")
os.makedirs(OUT, exist_ok=True)
SR = 22050

rng = np.random.default_rng(20291017)

def t(dur): return np.arange(int(SR*dur)) / SR

def env(n, attack=0.005, decay=0.2, sustain=0.0, release=0.3):
    a = max(1, int(n*attack)); r = max(1, int(n*release)); s = max(0, n-a-r)
    e = np.concatenate([np.linspace(0,1,a), np.ones(s)*(1-sustain), np.linspace(1-sustain,0,r)])
    if len(e) < n: e = np.pad(e, (0, n-len(e)))
    return e[:n]

def noise(n): return rng.standard_normal(n)

def lp(x, a=0.2):
    y = np.empty_like(x); acc = 0.0
    for i in range(len(x)):
        acc += a*(x[i]-acc); y[i] = acc
    return y

def lp_fast(x, cutoff=0.2):
    # one-pole via lfilter-free cumulative trick
    y = np.copy(x).astype(np.float64)
    k = float(np.clip(cutoff, 1e-4, 1.0))
    acc = 0.0
    for i in range(y.size):
        acc += k*(y[i]-acc)
        y[i] = acc
    return y

def hp(x, a=0.02):
    return x - lp(x, a)

def norm(x, peak=0.85):
    m = np.max(np.abs(x)) or 1.0
    return x/m*peak

def fade(x, ms=8):
    n = max(1, int(SR*ms/1000))
    x[:n] *= np.linspace(0,1,n); x[-n:] *= np.linspace(1,0,n)
    return x

def write(name, x, loopable=False):
    x = np.asarray(x, dtype=np.float64)
    if loopable:
        n = int(SR*0.02)
        x[-n:] *= np.linspace(1,0,n); x[:n] *= np.linspace(0,1,n)
    else:
        x = fade(x)
    x = norm(x)
    data = (np.clip(x, -1, 1)*32767).astype('<i2')
    path = os.path.join(OUT, name + ".wav")
    with wave.open(path, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes(data.tobytes())
    return path, os.path.getsize(path)

files = []

# --- footsteps: 4 variants, short thump + rubber squeak
for i in range(1, 5):
    n = int(SR*0.20)
    thump = np.sin(2*np.pi*(85+i*7)*t(0.20)) * np.exp(-t(0.20)*26)
    nz = lp_fast(noise(n), 0.06) * np.exp(-t(0.20)*40)
    files.append(write("step_%d" % i, thump*0.9 + nz*1.6))

# --- doors
x = t(1.3)
slide = hp(lp_fast(noise(x.size), 0.10), 0.004) * (0.35 + 0.65*np.sin(np.pi*x/1.3))
slide += np.sin(2*np.pi*58*x)*0.10*np.exp(-x*2)
files.append(write("door_slide", slide, loopable=True))

x = t(0.35)
files.append(write("door_stop", np.sin(2*np.pi*120*x)*np.exp(-x*30)*0.7 + lp_fast(noise(x.size),0.3)*np.exp(-x*55)))

x = t(0.55)
files.append(write("door_close", np.sin(2*np.pi*62*x)*np.exp(-x*14)*1.0 + lp_fast(noise(x.size),0.05)*np.exp(-x*22)*1.2))

x = t(0.09)
files.append(write("button_beep", np.sin(2*np.pi*1180*x)*env(x.size,0.02,0,0.1,0.3)))

x = t(0.6)
files.append(write("click_heavy", lp_fast(noise(x.size),0.5)*np.exp(-x*90)*1.4 + np.sin(2*np.pi*900*x)*np.exp(-x*70)*0.3))

x = t(0.07)
files.append(write("ui_click", np.sin(2*np.pi*1750*x)*np.exp(-x*90)*0.6 + lp_fast(noise(x.size),0.6)*np.exp(-x*120)*0.5))

x = t(0.14)
files.append(write("flashlight_click", np.sin(2*np.pi*2200*x)*np.exp(-x*70)*0.5 + lp_fast(noise(x.size),0.7)*np.exp(-x*95)*0.8))

# --- lift motor / motion
x = t(2.4)
motor = (np.sin(2*np.pi*52*x) + 0.5*np.sin(2*np.pi*104*x) + 0.25*np.sin(2*np.pi*156*x))
motor *= 0.5 + 0.5*np.sin(2*np.pi*1.7*x)
motor += lp_fast(noise(x.size), 0.02)*0.55
files.append(write("lift_motor", motor, loopable=True))

x = t(1.1)
files.append(write("lift_start", np.sin(2*np.pi*40*x)*env(x.size,0.3,0,0.2,0.4)*1.2 + lp_fast(noise(x.size),0.03)*env(x.size,0.4,0,0.3,0.3)))

x = t(1.6)
bell = np.sin(2*np.pi*880*x)*np.exp(-x*3) + 0.6*np.sin(2*np.pi*1320*x)*np.exp(-x*4) + 0.3*np.sin(2*np.pi*1760*x)*np.exp(-x*6)
files.append(write("lift_arrive", bell))

x = t(0.55)
files.append(write("alarm_bell", np.sin(2*np.pi*740*x)*np.exp(-x*6) + 0.5*np.sin(2*np.pi*1110*x)*np.exp(-x*8), loopable=True))

# --- body / breath
x = t(2.2)
hb = np.sin(2*np.pi*48*x)*np.exp(-x*9)
hb += np.sin(2*np.pi*44*np.maximum(x-0.34,0))*np.exp(-np.maximum(x-0.34,0)*11)*(x>0.34)
hb += np.sin(2*np.pi*40*np.maximum(x-0.62,0))*np.exp(-np.maximum(x-0.62,0)*12)*(x>0.62)
files.append(write("heartbeat_slow", hb, loopable=True))

x = t(3.0)
breath = lp_fast(noise(x.size), 0.045) * (0.5 + 0.5*np.sin(2*np.pi*0.42*x - np.pi/2))
files.append(write("breath_slow", breath, loopable=True))

x = t(0.7)
files.append(write("breath_sharp", lp_fast(noise(x.size), 0.09)*env(x.size,0.08,0,0.3,0.55)))

x = t(3.2)
wh = lp_fast(noise(x.size), 0.16) * (0.4 + 0.6*np.abs(np.sin(2*np.pi*1.3*x)))
wh *= 0.5 + 0.5*np.sin(2*np.pi*0.7*x)
files.append(write("whisper_low", wh))

# --- telephony / radio
x = t(3.0)
ring = np.zeros_like(x)
for start in (0.0, 1.1):
    m = (x >= start) & (x < start + 0.7)
    ring[m] = np.sin(2*np.pi*440*x[m]) + np.sin(2*np.pi*480*x[m])
files.append(write("phone_ring", ring))

x = t(2.5)
files.append(write("radio_static", lp_fast(noise(x.size), 0.45)*0.8 + np.sin(2*np.pi*1200*x)*0.06, loopable=True))

x = t(0.5)
files.append(write("static_burst", lp_fast(noise(x.size), 0.6)*env(x.size,0.01,0,0.2,0.5)))

# --- atmosphere
x = t(4.0)
drone = (np.sin(2*np.pi*(38 + 12*x/4)*x) + 0.5*np.sin(2*np.pi*(76 + 20*x/4)*x)) * (0.3 + 0.7*x/4)
drone += lp_fast(noise(x.size), 0.015)*0.4
files.append(write("drone_rise", drone))

x = t(0.9)
ceil_steps = np.zeros_like(x)
for start in (0.0, 0.32, 0.66):
    m = x >= start
    seg = x[m] - start
    ceil_steps[m] += np.sin(2*np.pi*70*seg)*np.exp(-seg*16)
files.append(write("step_ceiling", lp_fast(ceil_steps, 0.25)))

x = t(0.25)
files.append(write("step_distant", lp_fast(noise(x.size),0.05)*np.exp(-x*26)*0.8 + np.sin(2*np.pi*90*x)*np.exp(-x*30)))

x = t(0.75)
knock = np.zeros_like(x)
for start in (0.0, 0.22, 0.44):
    m = x >= start
    seg = x[m] - start
    knock[m] += np.sin(2*np.pi*150*seg)*np.exp(-seg*40)
files.append(write("knock", knock))

x = t(1.8)
creak = np.sin(2*np.pi*(180 + 90*np.sin(2*np.pi*0.8*x))*x) * env(x.size, 0.15, 0, 0.4, 0.5)
creak += lp_fast(noise(x.size), 0.03)*env(x.size, 0.2, 0, 0.3, 0.5)*0.6
files.append(write("metal_creak", creak))

x = t(1.4)
files.append(write("buzz", (np.sin(2*np.pi*100*x)*0.5 + 0.3*np.sin(2*np.pi*200*x) + lp_fast(noise(x.size),0.35)*0.4), loopable=True))

x = t(4.0)
melody = [523.25, 659.25, 783.99, 659.25, 523.25, 440.0, 392.0]
box = np.zeros_like(x)
step = 0.55
for i, f in enumerate(melody):
    start = i*step
    m = x >= start
    seg = x[m]-start
    box[m] += np.sin(2*np.pi*f*seg)*np.exp(-seg*3.2)*0.6
    box[m] += np.sin(2*np.pi*f*2*seg)*np.exp(-seg*6)*0.2
files.append(write("music_box", box))

x = t(1.8)
scream = lp_fast(noise(x.size), 0.12) * env(x.size, 0.2, 0, 0.35, 0.6)
scream *= 0.6 + 0.4*np.sin(2*np.pi*(320 + 90*np.sin(2*np.pi*3*x))*x)
files.append(write("scream_far", scream))

x = t(0.4)
files.append(write("drip", np.sin(2*np.pi*(1400 - 900*x/0.4)*x)*np.exp(-x*28)))

x = t(0.6)
files.append(write("paper", hp(lp_fast(noise(x.size), 0.35), 0.02)*env(x.size, 0.05, 0, 0.25, 0.6)))

x = t(1.2)
beeps = np.zeros_like(x)
for start in (0.0, 0.25, 0.5, 0.75):
    m = (x >= start) & (x < start + 0.12)
    beeps[m] = np.sin(2*np.pi*1500*x[m])
files.append(write("sensor_alert", beeps))

x = t(10.0)
rain = lp_fast(noise(x.size), 0.28)*0.5 + lp_fast(noise(x.size), 0.06)*0.5
drops = np.zeros_like(x)
for _ in range(140):
    p = rng.integers(0, x.size-400)
    seg = np.arange(400)/SR
    drops[p:p+400] += np.sin(2*np.pi*rng.uniform(1200, 2600)*seg)*np.exp(-seg*60)*rng.uniform(0.1, 0.5)
files.append(write("amb_rain", rain*0.7 + drops*0.5, loopable=True))

x = t(12.0)
bed = (np.sin(2*np.pi*41*x)*0.5 + np.sin(2*np.pi*61.5*x)*0.3 + np.sin(2*np.pi*82*x)*0.15)
bed *= 0.55 + 0.45*np.sin(2*np.pi*0.06*x)
bed += lp_fast(noise(x.size), 0.01)*0.35
files.append(write("mus_dread", bed, loopable=True))

total = sum(s for _, s in files)
print("clips:", len(files), "total bytes:", total, "=", round(total/1048576, 2), "MB")
for p, s in files[:3]: print("  ", os.path.basename(p), s)
