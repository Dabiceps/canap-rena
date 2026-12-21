"""Foudre d'anime : vrai ciel qui se dechire et vrai tonnerre (CC0), plus un zap de synthese saute de forme en forme comme le dessin (15 images/s).
fais(nom) rend un son stereo dont le coup tombe a PIC secondes. Utilise par logo.py. Ne joue aucun son."""
import sys
from pathlib import Path
import numpy as np
from scipy import signal
sys.path.insert(0, str(Path(__file__).resolve().parent))
from gen import SK, SR, audio_io, finish, moment                      # noqa: E402

PIC = .02
CIEL, PETARD = 760212, 559842            # tonnerre enregistre : dechirement clair a 0,70 s, gros claquement a 1,67 s ; petard : attaque nette
def filtre(x, f, k="highpass", o=2): return signal.sosfilt(signal.butter(o, f, k, fs=SR, output="sos"), x)
def pris(i, a, d, fi=.002, fo=None, low=60):
    x = audio_io.load(next((SK / "library/freesound/originals").glob(f"fs{i}.*")))[:, int(a * SR):int((a + d) * SR)].copy()
    x = filtre(x, low); k = int(fi * SR); x[:, :k] *= np.linspace(0, 1, k); k = int((fo or d * .6) * SR); x[:, -k:] *= np.linspace(1, 0, k) ** 1.6; return x
def zap(d, seed, coups=(0,)):
    """Arc dessine : dents de scie graves dont la note et la couleur sautent au hasard, jamais de glissement, hachees par du bruit."""
    r = np.random.default_rng(seed); n = int(d * SR); t = np.arange(n) / SR; out = []
    pas = np.minimum((t * 45).astype(int), 999); note = r.choice([82.4, 110, 123.5, 164.8, 220], 1000)[pas]     # mi, la, si : accorde avec la glace
    for c in range(2):
        s = sum(signal.sawtooth(2 * np.pi * np.cumsum(note * (1 + q)) / SR + r.uniform(0, 6)) for q in (-.006, .002, .007))
        s = s * (.55 + .9 * filtre(r.standard_normal(n), 900, "lowpass") * 4); b = np.zeros(n); im = (t * 30).astype(int)
        for k in range(im.max() + 1):                  # une couleur par image, comme un nouvel eclair redessine
            m = im == k; f = r.uniform(900, 3200); b[m] = signal.sosfilt(signal.butter(1, [f * .6, f * 1.7], "bandpass", fs=SR, output="sos"), s)[m]
        out.append(b)
    x = np.stack(out); x = .7 * x + .3 * x[::-1]; g = np.zeros(n)
    for q, c in enumerate(coups): g = np.maximum(g, (t >= c) * np.exp(-(t - c).clip(0) / (.10 if q < len(coups) - 1 else .15)) * .85 ** q)
    trous = np.convolve(r.uniform(.25, 1, 1000)[(t * 60).astype(int)], np.ones(96) / 96, "same"); x = np.tanh(x / np.abs(x).std() * .8) * g * trous
    k = int(.05 * SR); x[:, -k:] *= np.linspace(1, 0, k); return filtre(x, 7500, "lowpass", 1)
# (couche, decalage apres le coup, volume relatif sur 200 ms)
F = {
 "foudre_1": ([(lambda: pris(PETARD, .172, .2, low=450), 0, 3), (lambda: pris(CIEL, .68, .42, low=500), .01, 1), (lambda: zap(.42, 3), 0, -3), (lambda: pris(CIEL, 1.67, .9, fi=.03, low=70), .05, -9)], .95),
 "foudre_2": ([(lambda: pris(PETARD, .172, .2, low=450), 0, 3), (lambda: zap(.6, 8, (0, .133, .2)), 0, -1), (lambda: pris(PETARD, .172, .15, low=700), .133, -2), (lambda: pris(CIEL, .68, .35, low=500), .133, -3), (lambda: pris(CIEL, 1.67, .8, fi=.02, low=70), .05, -10)], .90),
 "foudre_3": ([(lambda: pris(PETARD, .172, .2, low=250), 0, 4), (lambda: pris(CIEL, .68, .5, low=400), .01, 1), (lambda: zap(.35, 5), 0, -6), (lambda: pris(CIEL, 1.67, 1.5, fi=.04, low=55), .06, -4)], 1.50)}
SOURCES = (CIEL, PETARD)
def fais(nom, cible):
    lay, d = F[nom]; y = np.zeros((2, int((d + PIC) * SR)))
    for f, t, db in lay:
        x = f(); x = x * 10 ** ((db - 20 - moment(x)) / 20); i = int((t + PIC - .004) * SR); k = min(x.shape[1], y.shape[1] - i); y[:, i:i + k] += x[:, :k]
    k = int(.25 * SR); y[:, -k:] *= np.linspace(1, 0, k); return finish(y, cible)
