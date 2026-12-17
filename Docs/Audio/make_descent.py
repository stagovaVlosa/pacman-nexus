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
exec(open('make_audio.py').read().split('# ---------------- sound effects ----------------')[0])
import subprocess, wave
# rumble: low filtered noise swelling, with metal creaks
d = 3.2; t = t_(d)
n = lp(rng.standard_normal(len(t)), 120, 3) * 6
sw = np.sin(np.pi * np.minimum(1, t / d)) ** 0.7
creak = sum(np.sin(2 * np.pi * (180 + 40 * np.sin(t * 9 + k)) * t) * np.exp(-((t - s) ** 2) / 0.02) * 0.25 for k, s in enumerate([0.8, 1.7, 2.5]))
write('sfx_rumble', np.tanh((n + lp(rng.standard_normal(len(t)), 900) * 0.25) * sw * 1.4) + creak)
# fall: long downward whoosh with a sub drop
d = 3.0; t = t_(d)
wh = bp(rng.standard_normal(len(t)), 250, 2500) * np.sin(np.pi * t / d) ** 1.5 * 0.6
sub = np.sin(2 * np.pi * np.cumsum(140 * np.exp(-t * 0.9) + 30) / SR) * np.minimum(1, t / 0.5) * np.exp(-np.maximum(0, t - 2.2) * 4) * 0.7
write('sfx_fall', wh + sub)

import subprocess, wave
raw = '/home/claude/audio/voice/drain_raw.wav'
subprocess.run(['espeak-ng', '-v', 'mb-us2', '-s', '165', '-p', '72', '-w', raw, "Wait! The power is draining into the ground. Something is under the park! Hold on, PC Man!"], check=True, capture_output=True)
with wave.open(raw) as w:
    sr = w.getframerate(); y = np.frombuffer(w.readframes(w.getnframes()), dtype='<i2').astype(np.float64)
write('voice_drain', byte_fx(y, sr), sr=sr, peak=0.9)
