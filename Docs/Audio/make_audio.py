# PC Man - Nexus: sound effects, music loops and BYTE voice lines (3-day plan 2.4).
# Everything is synthesised here (no third-party samples), written as 16-bit mono WAV for Unity.
import numpy as np, subprocess, os, wave
from scipy import signal

SR = 44100
OUT = '/home/claude/audio/out'
os.makedirs(OUT, exist_ok=True)
rng = np.random.default_rng(7)

def write(name, x, sr=SR, peak=0.89):
    x = np.asarray(x, dtype=np.float64)
    m = np.max(np.abs(x)) or 1.0
    x = x / m * peak
    with wave.open(f'{OUT}/{name}.wav', 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(sr)
        w.writeframes((x * 32767).astype('<i2').tobytes())

def t_(d): return np.arange(int(round(d * SR))) / SR
def env(d, a=0.005, r=None, curve=6.0):
    t = t_(d); e = np.minimum(1, t / max(a, 1e-4))
    return e * np.exp(-t * (curve if r is None else 1.0 / r))
def note(f, d, a=0.004, dec=5.0, harm=((1, 1),), detune=0.0):
    t = t_(d); y = np.zeros_like(t)
    for k, g in harm:
        y += g * np.sin(2 * np.pi * f * k * t * (1 + detune))
    return y * env(d, a, curve=dec)
def mtof(m): return 440.0 * 2 ** ((m - 69) / 12)
def place(buf, x, at):
    i = int(at * SR); j = min(len(buf), i + len(x)); buf[i:j] += x[:j - i]
def lp(x, fc, order=2): b, a = signal.butter(order, fc / (SR / 2), 'low'); return signal.lfilter(b, a, x)
def hp(x, fc, order=2): b, a = signal.butter(order, fc / (SR / 2), 'high'); return signal.lfilter(b, a, x)
def bp(x, lo, hi, order=2): b, a = signal.butter(order, [lo / (SR / 2), hi / (SR / 2)], 'band'); return signal.lfilter(b, a, x)
def echo(x, d, fb, n=4):
    y = x.copy(); k = int(d * SR)
    out = np.concatenate([y, np.zeros(k * n)])
    for i in range(1, n + 1): out[k * i:k * i + len(y)] += y * fb ** i
    return out
BELL = ((1, 1), (2.0, 0.35), (3.01, 0.18), (4.2, 0.08))

# ---------------- sound effects ----------------
# orb: tiny soft blip (very frequent, so short and quiet)
x = note(1760, 0.07, 0.002, 60, ((1, 1), (2, 0.2)))
write('sfx_orb', x, peak=0.35)
# core: bright rising bell arpeggio + shimmer
buf = np.zeros(int(1.4 * SR))
for i, m in enumerate([84, 88, 91, 96]):
    place(buf, note(mtof(m), 1.0, 0.003, 4.5, BELL), i * 0.065)
sh = rng.standard_normal(len(buf)) * env(len(buf) / SR, 0.02, curve=5) * 0.05
buf += hp(sh, 6000)
write('sfx_core', echo(buf, 0.11, 0.25, 3)[:int(1.6 * SR)])
# power-up: upward sweep + sparkle
d = 0.6; t = t_(d); f = 300 * (2 ** (t / d * 3))
x = np.sin(2 * np.pi * np.cumsum(f) / SR) * env(d, 0.01, curve=3) * 0.6
for i, m in enumerate([79, 83, 86, 91]): place(x, note(mtof(m), 0.3, 0.002, 12, BELL) * 0.5, 0.25 + i * 0.05)
write('sfx_power', x)
# hit: low thud + downward zap + noise crunch
d = 0.6; t = t_(d)
thud = np.sin(2 * np.pi * (45 + 90 * np.exp(-t * 18)) * t) * np.exp(-t * 7)
zap = signal.sawtooth(2 * np.pi * np.cumsum(900 * np.exp(-t * 6) + 80) / SR) * np.exp(-t * 9) * 0.35
crunch = lp(rng.standard_normal(len(t)), 2500) * np.exp(-t * 18) * 0.5
write('sfx_hit', np.tanh((thud + lp(zap, 3000) + crunch) * 1.6))
# blast: deep whoomp + bright ring
d = 0.8; t = t_(d)
x = np.sin(2 * np.pi * (60 + 220 * np.exp(-t * 10)) * t) * np.exp(-t * 5)
x += hp(rng.standard_normal(len(t)), 1500) * np.exp(-t * 14) * 0.3
x += note(1320, d, 0.002, 6, BELL) * 0.25
write('sfx_blast', x)
# gate / portal / tube open: whoosh + major chord swell
d = 1.6; t = t_(d)
wh = bp(rng.standard_normal(len(t)), 300, 3000) * np.sin(np.pi * np.minimum(1, t / 0.9)) ** 2 * 0.5
ch = sum(note(mtof(m), d, 0.35, 2.2, ((1, 1), (2, 0.25))) for m in [62, 66, 69, 74]) * 0.4
write('sfx_gate', wh + ch)
# level complete: short fanfare
buf = np.zeros(int(2.4 * SR))
for at, ms in [(0.0, [72]), (0.14, [76]), (0.28, [79]), (0.45, [72, 76, 79, 84])]:
    for m in ms: place(buf, note(mtof(m), 1.8 if len(ms) > 1 else 0.4, 0.004, 2.5, ((1, 1), (2, 0.4), (3, 0.15))), at)
write('sfx_complete', echo(buf, 0.16, 0.2, 3)[:int(2.6 * SR)])
# game over: descending minor, low and slow
buf = np.zeros(int(2.4 * SR))
for i, m in enumerate([67, 63, 60, 55]): place(buf, note(mtof(m), 1.2, 0.01, 2.6, ((1, 1), (2, 0.3), (3, 0.1))), i * 0.28)
write('sfx_gameover', lp(buf, 3500))

# ---------------- music loops (seamless) ----------------
def music(name, bpm, root, scale, bars, mood):
    beat = 60 / bpm; bar = 4 * beat; L = bars * bar
    n = int(L * SR); buf = np.zeros(n + int(4 * SR))
    prog = {'neon': [0, 5, 3, 4], 'sky': [0, 3, 5, 4], 'park': [0, 5, 0, 4], 'lab': [0, 1, 0, 6]}[mood]
    for b in range(bars):
        deg = prog[b % 4]; chord = [scale[(deg + k) % 7] + 12 * ((deg + k) // 7) for k in (0, 2, 4)]
        t0 = b * bar
        # pad: soft detuned saw, low-passed
        for m in chord:
            f = mtof(root + 12 + m); d = bar + 0.6; t = t_(d)
            saw = (signal.sawtooth(2 * np.pi * f * t) + signal.sawtooth(2 * np.pi * f * 1.004 * t)) * 0.5
            a = np.minimum(1, t / 0.4) * np.minimum(1, np.maximum(0, (d - t) / 0.6))
            place(buf, lp(saw, 1200 if mood != 'lab' else 700) * a * (0.09 if mood != 'park' else 0.05), t0)
        # bass: root on beats 1 and 3 (lab: pulsing eighths)
        steps = range(8) if mood == 'lab' else (0, 2)
        for s in steps:
            at = t0 + s * (beat / 2 if mood == 'lab' else beat)
            f = mtof(root - 12 + chord[0]); d = beat * (0.45 if mood == 'lab' else 1.6); t = t_(d)
            x = (np.sin(2 * np.pi * f * t) + 0.3 * signal.square(2 * np.pi * f * t)) * np.exp(-t * (5 if mood == 'lab' else 1.8))
            place(buf, lp(x, 600) * 0.28, at)
        # arpeggio / melody voice
        if mood in ('neon', 'sky'):
            pat = [0, 1, 2, 1, 2, 0, 1, 2] if mood == 'neon' else [0, 2, 1, 2]
            step = beat / 2 if mood == 'neon' else beat
            for s in range(int(bar / step)):
                m = chord[pat[s % len(pat)]] + 24
                place(buf, note(mtof(root + m), step * 1.8, 0.003, 9, ((1, 1), (3, 0.12))) * (0.11 if mood == 'neon' else 0.08), t0 + s * step)
        if mood == 'park':   # music-box melody, slightly out of tune (abandoned park)
            mel = [4, 2, 0, 2, 4, 4, 4, None]
            for s, dg in enumerate(mel):
                if dg is None: continue
                m = scale[(deg + dg) % 7] + 12 * ((deg + dg) // 7) + 24
                place(buf, note(mtof(root + m), beat * 2, 0.002, 4, BELL, detune=rng.uniform(-0.006, 0.006)) * 0.13, t0 + s * beat / 2 + (b % 2) * 0.0)
        if mood == 'lab':    # dripping bio-lab: sparse high pings
            for s in rng.choice(16, 3, replace=False):
                place(buf, note(mtof(root + 36 + scale[s % 7]), 0.6, 0.002, 7, BELL) * 0.06, t0 + s * beat / 4)
        # drums: soft kick + hat (park: none, just a slow tick)
        if mood != 'park':
            for s in range(4):
                t = t_(0.3); kick = np.sin(2 * np.pi * (48 + 70 * np.exp(-t * 30)) * t) * np.exp(-t * 12)
                place(buf, kick * (0.35 if mood == 'neon' else 0.25), t0 + s * beat)
            for s in range(8):
                t = t_(0.05); hat = hp(rng.standard_normal(len(t)), 7000) * np.exp(-t * 90)
                place(buf, hat * (0.06 if s % 2 else 0.03), t0 + s * beat / 2)
        else:
            for s in range(2):
                place(buf, note(2200, 0.04, 0.001, 80) * 0.05, t0 + s * 2 * beat)
    # seamless loop: fold the tail back into the start
    tail = buf[n:]; loop = buf[:n].copy(); loop[:len(tail)] += tail[:n]
    write(name, loop, peak=0.8)

AM = [0, 2, 3, 5, 7, 8, 10]   # natural minor
DOR = [0, 2, 3, 5, 7, 9, 10]
music('music_level1', 112, 57, AM, 16, 'neon')     # A minor, neon synthwave
music('music_level2', 120, 62, DOR, 16, 'sky')     # D dorian, airy and faster
music('music_level3', 84, 60, AM, 12, 'park')      # C minor music box, eerie
music('music_level4', 100, 52, AM, 16, 'lab')      # E minor, dark pulsing bio-lab

# ---------------- BYTE voice ----------------
VOICE = {
    'find_cores': "Find the Nexus Cores!",
    'tube_open': "All cores collected! The tube station is open.",
    'elevator_open': "All cores collected! The elevator is open.",
    'generator': "All cores! Back to the Generator!",
    'section_clear': "Section clear! Ride the tube when you're ready.",
    'floor_clear': "Floor clear! Take the elevator up.",
    'restored': "Generator online. Region restored!",
    'devour': "Overcharge! Eat the Bugs!",
    'speed': "Speed burst! Go, go, go!",
    'shield': "Energy shield up!",
    'magnet': "Magnetic field! The orbs come to you.",
    'portal_open': "The next portal is open. Go in!",
    'sector_done': "That's every core in this sector! Back to the portal.",
    'reveal': "Now we know! A cracked containment vat leaked into the reactor's coolant lines. That is why the whole city went dark. The leak is sealed. Start the reactor!",
    'ouch': "Ouch! Careful, PC Man!",
    'last_life': "Last life! Be careful!",
}
def byte_fx(x, sr):
    x = x / (np.max(np.abs(x)) or 1)
    t = np.arange(len(x)) / sr
    x = x * (0.88 + 0.12 * np.sin(2 * np.pi * 38 * t))          # light ring modulation: hologram buzz
    b, a = signal.butter(2, [180 / (sr / 2), 6000 / (sr / 2)], 'band'); x = signal.lfilter(b, a, x)
    k = int(0.011 * sr); d = np.concatenate([np.zeros(k), x])[:len(x)]
    x = x + 0.35 * d                                              # doubling: small digital chorus
    k = int(0.085 * sr); e = np.concatenate([np.zeros(k), x * 0.16])
    x = np.concatenate([x, np.zeros(k)]) + e                       # short room echo
    f = int(0.01 * sr); x[:f] *= np.linspace(0, 1, f); x[-f:] *= np.linspace(1, 0, f)
    return x
for key, text in VOICE.items():
    raw = f'/home/claude/audio/voice/{key}_raw.wav'
    subprocess.run(['espeak-ng', '-v', 'mb-us2', '-s', '158', '-p', '68', '-w', raw, text], check=True, capture_output=True)
    with wave.open(raw) as w:
        sr = w.getframerate(); y = np.frombuffer(w.readframes(w.getnframes()), dtype='<i2').astype(np.float64)
    write('voice_' + key, byte_fx(y, sr), sr=sr, peak=0.9)
print(sorted(os.listdir(OUT)))
