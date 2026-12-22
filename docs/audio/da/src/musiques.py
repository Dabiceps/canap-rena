"""Boucles de musique : coupe, raccord fondu, meme volume percu, OGG dans Resources/Music. Morceaux de Kevin MacLeod (CC BY 4.0, voir CREDITS.md).
Usage : python -P docs/audio/da/src/musiques.py DOSSIER   (un seul dossier contenant m1, c1, c4..c8 .mp3, sous-dossiers compris). Ne joue aucun son."""
import json, subprocess, sys
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
import numpy as np
ROOT = Path(__file__).resolve().parents[4]; JEU = ROOT / "game/Assets/_Project/Resources/Music"; OUT = ROOT / "docs/audio/da/musique"; SR = 48000
CIBLE = -23.5; FONDU = .06                                            # LUFS sur le morceau ; fondu du raccord (s)
# fichier : (nom dans le jeu, titre, debut, fin vises en s). Le raccord exact est cherche a 40 ms pres autour de la fin.
MORCEAUX = {
 "m1": ("menu", "Ishikari Lore", .5, 70.74), "c1": ("combat/perigrine_grandeur", "Perigrine Grandeur", 1.68, 206.26), "c4": ("combat/big_mojo", "Big Mojo", 35.76, 122.78),
 "c5": ("combat/blue_scorpion", "Blue Scorpion", 28.14, 146.30), "c6": ("combat/celtic_impulse", "Celtic Impulse", 32.48, 112.48), "c7": ("combat/ibn_al_noor", "Ibn Al-Noor", 38.78, 198.435),
 "c8": ("combat/mountain_emperor", "Mountain Emperor", 20.36, 164.36)}
def lis(p): return np.frombuffer(subprocess.run(["ffmpeg", "-v", "error", "-i", str(p), "-f", "f32le", "-ac", "2", "-ar", str(SR), "-"], capture_output=True, check=True).stdout, np.float32).reshape(-1, 2)
def volume(p):
    r = subprocess.run(["ffmpeg", "-hide_banner", "-nostats", "-i", str(p), "-af", "ebur128=peak=true", "-f", "null", "-"], capture_output=True, text=True).stderr.split("Summary:")[1]
    return float(r.split("I:")[1].split()[0]), float(r.split("Peak:")[1].split()[0])
def niveau(y): return 10 * np.log10((y ** 2).mean() + 1e-12)
def attaque(x, t):                                                    # l'attaque la plus forte a 120 ms pres : le morceau repart juste avant elle
    n = SR // 200; i = int((t - .12) * SR); s = x[i:i + int(.3 * SR)].mean(1); s = np.diff(s, prepend=s[0]); e = np.sqrt((s[:len(s) // n * n].reshape(-1, n) ** 2).mean(1)); k = np.diff(e).argmax() + 1
    return i + k * n - SR // 200
def fais(k):
    nom, titre, a, b = MORCEAUX[k]; x = lis(next(Path(sys.argv[1]).rglob(k + ".mp3"))); a = attaque(x, a); b0 = int(b * SR)
    m = x.mean(1); r = m[a - 4800:a + 24000]; w = int(.16 * SR); z = m[b0 - 4800 - w:b0 + 24000 + w]; N = 2 ** 17
    c = np.fft.irfft(np.fft.rfft(z, N) * np.conj(np.fft.rfft(r, N)))[:2 * w]; en = np.cumsum(np.r_[0, z.astype(float) ** 2]); en = en[len(r):len(r) + 2 * w] - en[:2 * w]
    c = c / np.sqrt(en * (r.astype(float) ** 2).sum()); j = int(c.argmax()); cor = float(c[j]); b = b0 - w + j if cor > .5 else attaque(x, b0 / SR)
    y = x[a:b].copy(); f = int(FONDU * SR); f = min(f, a); u = np.linspace(0, 1, f)[:, None]; p = 1 if cor > .7 else .5
    y[-f:] = y[-f:] * (1 - u) ** p + x[a - f:a] * u ** p
    out = JEU / (nom + ".ogg"); out.parent.mkdir(parents=True, exist_ok=True); tmp = OUT / (k + ".tmp.wav")
    def ecris(g, cible, *codec): subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "f32le", "-ac", "2", "-ar", str(SR), "-i", "-", *codec, str(cible)], input=(y * g).astype(np.float32).tobytes(), check=True)
    ecris(1, tmp, "-c:a", "pcm_f32le"); i, _ = volume(tmp); g = 10 ** ((CIBLE - i) / 20); tmp.unlink()
    ecris(g, out, "-c:a", "libvorbis", "-q:a", "4", "-map_metadata", "-1", "-metadata", f"title={titre} (loop edit)", "-metadata", "artist=Kevin MacLeod", "-metadata", "license=CC BY 4.0")
    # controle sur le fichier ecrit : il est lu deux fois bout a bout
    v = lis(out); i, pic = volume(out); d = np.r_[v[-SR:], v[:SR]]; h = abs(np.diff(d.mean(1))); av = SR
    e = [niveau(d[q:q + 2400]) for q in range(0, len(d) - 2400, 2400)]; tout = [niveau(v[q:q + 2400]) for q in range(0, len(v) - 2400, 2400)]
    return k, {"fichier": nom + ".ogg", "titre": titre, "debut_s": round(a / SR, 3), "fin_s": round(b / SR, 3), "boucle_s": round((b - a) / SR, 3), "ressemblance_au_raccord": round(cor, 2),
        "echantillons_perdus": len(y) - len(v), "volume_lufs": i, "crete_dbtp": pic, "gain_db": round(20 * np.log10(g), 1), "poids_mo": round(out.stat().st_size / 1e6, 2),
        "saut_au_raccord": round(float(h[av - 1]), 4), "saut_max_autour": round(float(h[av - 4800:av + 4800].max()), 4), "creux_au_raccord_db": round(min(e[16:24]), 1), "creux_5pct_morceau_db": round(float(np.percentile(tout, 5)), 1),
        "avant_apres_db": [round(niveau(d[:SR]), 1), round(niveau(d[SR:]), 1)]}
if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True)
    with ThreadPoolExecutor(7) as ex: r = dict(ex.map(fais, MORCEAUX))
    (OUT / "mesures.json").write_text(json.dumps(r, indent=1, ensure_ascii=False, default=float), encoding="utf8")
    for k, m in r.items(): print(k, *[f"{c}={v}" for c, v in m.items() if c not in ("titre",)])
    print("total Mo", round(sum(m["poids_mo"] for m in r.values()), 2))
