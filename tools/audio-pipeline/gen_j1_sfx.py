"""Synthesise the 8 J1 placeholder SFX (WAV 16 bit, 44.1 kHz, mono, peak -3 dBFS). Deterministic (seeded)."""
import sys, wave
import numpy as np

SR = 44100
PEAK = 10 ** (-3 / 20)
rng = np.random.default_rng(1234)


def t_(d): return np.arange(int(SR * d)) / SR
def env(t, a, d): return np.minimum(t / max(a, 1e-4), 1.0) * np.exp(-t / d)
def noise(n): return rng.uniform(-1, 1, n)


def lp(x, fc):
    a = np.exp(-2 * np.pi * fc / SR); y = np.zeros_like(x); s = 0.0
    for i, v in enumerate(x): s = (1 - a) * v + a * s; y[i] = s
    return y


def hp(x, fc): return x - lp(x, fc)


def sweep(t, f0, f1, k):  # exponential-ish pitch glide, returns sine
    f = f1 + (f0 - f1) * np.exp(-t / k)
    return np.sin(2 * np.pi * np.cumsum(f) / SR)


def fade(x, ms=4):
    n = int(SR * ms / 1000); x = x.copy(); x[-n:] *= np.linspace(1, 0, n); return x


def strike():
    t = t_(0.22)
    w = hp(noise(len(t)), 1500) * env(t, 0.002, 0.05)
    body = sweep(t, 400, 150, 0.04) * env(t, 0.001, 0.07) * 0.6
    return fade(w + body)


def hit():
    t = t_(0.3)
    thump = sweep(t, 160, 55, 0.05) * env(t, 0.001, 0.09)
    crack = lp(noise(len(t)), 5000) * env(t, 0.0008, 0.025) * 0.9
    return fade(thump + crack)


def dash():
    t = t_(0.28)
    n = noise(len(t))
    out = np.zeros_like(t)
    # band-ish noise whose brightness rises then falls
    lo, hi = lp(n, 900), lp(n, 4500)
    mix = np.sin(np.pi * np.clip(t / 0.28, 0, 1))
    out = (lo * (1 - mix) + hi * mix)
    out = hp(out, 400) * np.sin(np.pi * np.clip(t / 0.28, 0, 1)) ** 0.8
    return fade(out)


def spell():
    t = t_(0.45)
    f = 520 * np.exp(t * 1.6)
    ph = 2 * np.pi * np.cumsum(f) / SR
    tone = (np.sin(ph) + 0.5 * np.sin(2 * ph * 1.5) + 0.25 * np.sin(ph * 2.01)) * env(t, 0.01, 0.2)
    sh = hp(noise(len(t)), 3000) * env(t, 0.02, 0.15) * 0.3
    return fade(tone + sh, 10)


def death():
    t = t_(0.55)
    drop = sweep(t, 300, 40, 0.18) * env(t, 0.002, 0.22)
    grit = lp(noise(len(t)), 1800) * env(t, 0.001, 0.08) * 0.7
    return fade(drop + grit, 10)


def explosion():
    t = t_(0.6)
    boom = sweep(t, 120, 35, 0.12) * env(t, 0.002, 0.2)
    rumble = lp(noise(len(t)), 700) * env(t, 0.003, 0.18) * 1.2
    crack = hp(noise(len(t)), 2000) * env(t, 0.0005, 0.03) * 0.8
    return fade(boom + rumble + crack, 15)


def countdown():
    t = t_(0.16)
    s = (np.sin(2 * np.pi * 660 * t) + 0.3 * np.sin(2 * np.pi * 1320 * t)) * env(t, 0.003, 0.07)
    return fade(s)


def pick():
    t = t_(0.28)
    a = np.sin(2 * np.pi * 784 * t) * env(t, 0.002, 0.08)
    b = np.where(t > 0.07, np.sin(2 * np.pi * 1175 * np.maximum(t - 0.07, 0)) * env(np.maximum(t - 0.07, 0), 0.002, 0.1), 0)
    return fade(a * 0.7 + b)


def write(path, x):
    x = x - np.mean(x)
    x = x / np.max(np.abs(x)) * PEAK
    pcm = np.round(x * 32767).astype('<i2')
    with wave.open(path, 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes(pcm.tobytes())
    return len(pcm) / SR, 20 * np.log10(np.max(np.abs(pcm)) / 32767), int(np.max(np.abs(pcm)) >= 32767)


if __name__ == '__main__':
    out = sys.argv[1]
    for name, fn in [('strike', strike), ('hit', hit), ('dash', dash), ('spell', spell), ('death', death),
                     ('explosion', explosion), ('countdown', countdown), ('pick', pick)]:
        d, pk, clip = write(f'{out}/{name}.wav', fn())
        print(f'{name}.wav  {d:.2f}s  peak {pk:.1f} dBFS  clipped={clip}')
