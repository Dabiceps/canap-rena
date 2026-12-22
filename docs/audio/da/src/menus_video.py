"""Monte la video du parcours des menus : images et journal de MenuSoundTests (MENU_VIDEO), chaque son pose a l'instant ou le jeu l'a lance.
Usage : python -P docs/audio/da/src/menus_video.py DOSSIER_FILM   -> docs/audio/da/menus/parcours.mp4. Ne joue aucun son."""
import subprocess, sys
from pathlib import Path
import numpy as np
SR = 48000; film = Path(sys.argv[1]); R = Path(__file__).resolve().parents[4]; S = R / "game/Assets/_Project/Resources/Sfx"
img, snd = [], []
for l in (film / "journal.txt").read_text().splitlines():
    p = l.split(); (img if p[0] == "I" else snd).append(p[1:])
fr = np.array([int(i[0]) for i in img]); t = np.array([float(i[2]) for i in img])
end = t[-1] + .1; y = np.zeros((int((end + 2) * SR), 2)); kept = []
def wav(n):
    b = subprocess.run(["ffmpeg", "-v", "error", "-i", str(S / f"{n}.wav"), "-ac", "2", "-ar", str(SR), "-f", "f32le", "-"], capture_output=True, check=True).stdout
    return np.frombuffer(b, "<f4").reshape(-1, 2)
for f, n, v, d in snd:
    k = int(np.searchsorted(fr, int(f)))
    if k >= len(fr) or fr[k] - int(f) > 3: continue                 # hors film
    at = t[k] + float(d); x = wav(n) * float(v); i = int(at * SR); x = x[:max(0, len(y) - i)]; y[i:i + len(x)] += x; kept.append((round(at, 2), n))
y = y[:int(end * SR)]; print("images", len(img), "duree", round(end, 1), "i/s", round(len(img) / end, 1), "pire image", round(float(np.diff(t).max()), 2), "s, crete avant gain", round(float(abs(y).max()), 3))
gain = min(10 ** (6 / 20), .84 / abs(y).max()); y *= gain
(film / "s.f32").write_bytes(y.astype("<f4").tobytes())
(film / "l.txt").write_text("".join(f"file '{int(i[1]):05d}.jpg'\nduration {max(.001, b - a):.4f}\n" for i, a, b in zip(img, t, list(t[1:]) + [end])))
out = R / "docs/audio/da/menus/parcours.mp4"
subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "concat", "-i", str(film / "l.txt"), "-f", "f32le", "-ar", str(SR), "-ac", "2", "-i", str(film / "s.f32"), "-vf", "fps=30,scale=1280:-2", "-c:v", "libx264", "-crf", "25", "-preset", "medium",
                "-pix_fmt", "yuv420p", "-c:a", "aac", "-b:a", "160k", "-shortest", "-movflags", "+faststart", str(out)], check=True)
print("gain", round(float(gain), 2)); print(" ".join(f"{a}:{n}" for a, n in kept))
