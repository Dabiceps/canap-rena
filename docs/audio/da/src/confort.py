"""Mesures de confort d'ecoute, approchees : acuite (facon Zwicker, aigus percants) et rugosite (modulation rapide 30-150 Hz, grincement).
Les deux servent a comparer des sons entre eux, pas a donner une valeur officielle en acum ou en asper."""
import numpy as np
from scipy import signal
BARK = np.array([20, 100, 200, 300, 400, 510, 630, 770, 920, 1080, 1270, 1480, 1720, 2000, 2320, 2700, 3150, 3700, 4400, 5300, 6400, 7700, 9500, 12000, 15500])

def confort(x, sr=48000):
    m = np.atleast_2d(x).mean(0); m = m / (np.sqrt(np.mean(m ** 2)) + 1e-9); z = np.arange(24) + .5
    g = np.where(z < 15.8, 1, .15 * np.exp(.42 * (z - 15.8)) + .85); N, R = [], []
    for a, b in zip(BARK[:-1], BARK[1:]):
        y = signal.sosfilt(signal.butter(2, [a, b], "band", fs=sr, output="sos"), m); N.append(np.mean(y ** 2) ** .23)
        e = np.abs(signal.hilbert(y)); lo = signal.sosfiltfilt(signal.butter(2, 25, fs=sr, output="sos"), e)
        mod = signal.sosfilt(signal.butter(2, [30, 150], "band", fs=sr, output="sos"), e); act = lo > lo.max() * .2
        R.append(np.sqrt(np.mean(mod[act] ** 2)) / (np.mean(lo[act]) + 1e-9))
    N, R = np.array(N), np.array(R); P = np.abs(np.fft.rfft(m)) ** 2; f = np.fft.rfftfreq(len(m), 1 / sr)
    S = P[(f > 60)]; q = f[f > 60]; k = np.ones(9) / 9; pic = 10 * np.log10(np.max(np.convolve(S, k, "same")[q < 9000] / (signal.medfilt(np.convolve(S, k, "same"), 301)[q < 9000] + 1e-9)))
    return {"acuite": round(float(.11 * (N * g * z).sum() / N.sum()), 2), "rugosite": round(float((N * R).sum() / N.sum()), 2), "pic_db": round(float(pic), 0),
            "aigu_pct": round(float(100 * P[f > 5000].sum() / P.sum()), 1), "grave_pct": round(float(100 * P[f < 120].sum() / P.sum()), 1)}
