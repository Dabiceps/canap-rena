"""Les trois elements du logo dans le jeu : un son court par element, au meme volume percu, sous la coupe (-16).
Glace et feu : morceaux de docs/audio/sorts ; foudre : celle que le client a choisie pour ce logo (da/logo/foudre.wav), telle quelle.
Usage : python -P docs/audio/da/src/logo_jeu.py   (WAV dans le jeu, mesures dans docs/audio/da/logo/mesures_jeu.json). Ne joue aucun son."""
import json, sys
from pathlib import Path
import numpy as np
sys.path.insert(0, str(Path(__file__).resolve().parent))
from gen import SR, audio_io, bands, finish, loudness, moment   # noqa: E402
from foudre import filtre                                             # noqa: E402

ROOT = Path(__file__).resolve().parents[4]; JEU = ROOT / "game/Assets/_Project/Resources/Sfx"; VOLUME = -23
# nom : (source, debut, duree, montee, descente, duree du trajet gauche-droite a l'image ou None)
SONS = {
 "logo_glace": ("sorts/glace_court.wav", 0, .50, .002, .20, .42),
 "logo_feu": ("sorts/boule_de_feu.wav", .598, .85, .03, .30, .42),       # le pouf et les braises, sans le vol
 "logo_foudre": ("da/logo/foudre.wav", 0, None, 0, 0, None),
}

def env(x): return np.sqrt(np.convolve((x ** 2).mean(0), np.ones(480) / 480, "same"))

if __name__ == "__main__":
    mes = {}
    for n, (src, a, d, fi, fo, balaye) in SONS.items():
        x = audio_io.load(ROOT / "docs/audio" / src); x = x[:, int(a * SR):int((a + d) * SR) if d else None].copy(); x = np.repeat(x, 2, 0) if x.shape[0] == 1 else x
        if fi: k = int(fi * SR); x[:, :k] *= np.linspace(0, 1, k)
        if fo: k = int(fo * SR); x[:, -k:] *= np.linspace(1, 0, k)
        if n == "logo_glace": x = filtre(x, 5000, "lowpass", 1)      # aigus ramenes a ceux de glace.wav, deja entendue par le client
        if balaye:                               # suit l'element, sans aller tout au bord (comme logo.py)
            t = np.arange(x.shape[1]) / SR; pan = (-.4 + .8 * np.clip(t / balaye, 0, 1) ** .7) * np.clip(1 - (t - balaye) / .4, .3, 1)
            th = (pan + 1) * np.pi / 4; x = x * np.stack([np.cos(th), np.sin(th)]) * 2 ** .5
        x = finish(x, VOLUME); audio_io.save_wav(JEU / f"{n}.wav", x, SR, "PCM_16"); e = env(x); z = np.pad(x, ((0, 0), (0, SR // 2)))
        mes[n] = {"duree_s": round(x.shape[1] / SR, 2), "debut_ms": round(int(np.argmax(e > e.max() * .1)) / SR * 1000), "pic_ms": round(int(e.argmax()) / SR * 1000), "volume_200ms_lufs": round(moment(z), 1),
                  "volume_400ms_lufs": round(float(np.max(loudness._lufs(loudness._block_power(z, SR, .4, .01)))), 1), "crete_dbtp": round(float(loudness.true_peak_db(x)), 1), **{k: float(v) for k, v in bands(x).items()}}
        print(n, mes[n])
    (ROOT / "docs/audio/da/logo/mesures_jeu.json").write_text(json.dumps(mes, indent=1), encoding="utf8")
