"""Sons du logo Respell, cales sur docs/art/identite/animation/respell-titre.mp4 (temps lus dans docs/art/identite/src/anim.js). Memes regles que anim.py.
Usage : python -P docs/audio/da/src/logo.py DOSSIER_TRAVAIL   (WAV, video, cycle et mesures dans docs/audio/da/logo). Ne joue aucun son."""
import json, subprocess, sys
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path
import numpy as np
sys.path.insert(0, str(Path(__file__).resolve().parent))
import anim                                                          # noqa: E402
from anim import A, FS, ROOT, SR, at, audio_io, bands, env, loudness, moment   # noqa: E402
from gen import LA, MI, SI, halo                                     # noqa: E402

OUT = ROOT / "docs/audio/da/logo"; VID = ROOT / "docs/art/identite/animation/respell-titre.mp4"
glace = lambda db=0: [at("glace", 624163, .03, .5, db, low=150, fo=.35), at("glace-fine", 764657, .5, .6, db + 5, .06, low=200, fo=.3), A("eclats", 566448, .28, .55, db - 9, -2, .05, fi=.01, fo=.4, low=250, anchor="onset")]
# nom : (couches, pic apres le depart du fichier, duree, volume percu sur 200 ms)
SONS = {
 "arrivee": ([A("air", 449994, .15, .5, -5, 0, -.09, fi=.1, fo=.25), at("frein", 519262, 2.75, .4, 0, low=60, role="attack", fo=.3), at("pierre", 517124, .14, .1, -9, fo=.06)], .26, .62, -18),
 "tension": ([A("lame-tiree", 666580, .5, .4, 0, -2, fi=.12, fo=.08, low=250)], .20, .27, -31),
 "coupe": ([A("air", 733890, 0, .34, 0, 2, fi=.02), A("air-clair", 475132, .08, .3, -7, 0, fi=.05, low=250), at("tranche", 395373, .2, .3, -9, .0, low=200, fo=.22)], .038, .42, -16),
 "coupe_retour": ([A("air", 855286, 2.74, .24, 0, -2, fi=.02), A("air-clair", 475132, .08, .3, -11, 0, fi=.05, low=250)], .038, .30, -27),
 "glace": ([*glace(), *halo(-27, [LA, MI, SI], .9, .03)], .05, 1.0, -18),
 "glace_retour": (glace(), .05, .75, -25),
 "feu": ([A("flamme", 267887, 0, .95, 0, 2, fi=.06, fo=.6), A("crepite", 714566, .2, .9, 8, 0, .1, fi=.1, fo=.5, low=400, anchor=None)], .20, .95, -24),
 "foudre": ([at("arc", 582631, .1, .55, 0, low=120, fo=.35), at("etincelles", 807671, 1.7, .4, -14, low=300, fo=.3)], .06, .60, -25),
}
# retour du client : "foudre" fait trop vraie electricite, il veut un eclair d'anime. Trois pistes, sans enregistrement electrique.
snap = lambda t, db, st: at(f"claque-{int(t * 1000)}", 652660, .1, .06, db, t, st=st, low=300, role="attack" if t == 0 else "body", fo=.04)
SONS.update({
 "eclair_1": ([at("claque", 559842, .14, .22, 0, low=180, role="attack", fo=.18), A("tonnerre", 760212, 1.75, .8, -15, 3, .0, fi=.03, fo=.65, low=90, anchor=None), snap(0, -1, 0)], .02, .80, -22),
 "eclair_2": ([at("tranche", 370204, 0, .4, 0, 2, low=250, role="attack", fo=.3), A("lame", 788532, .16, .7, -14, -2, .03, fi=.01, fo=.6, low=400, anchor="onset"), snap(0, -4, 0)], .03, .80, -22),
 "eclair_3": ([snap(0, 0, 0), snap(.067, -1, 2), snap(.133, -3, -1), at("plasma", 440145, .58, .5, -20, 0, st=3, low=200, fo=.4), *halo(-31, [MI, SI], .7, .01)], .02, .80, -22),
})
BALAYE = {"coupe": .075, "coupe_retour": .075, "glace": .42, "glace_retour": .42, "feu": .42, "foudre": .15, "eclair_1": .15, "eclair_2": .15, "eclair_3": .15}   # duree du trajet gauche-droite a l'image
SUITE = [("arrivee", 0), ("tension", .58), ("coupe", .80), ("glace", .90), ("coupe_retour", 3.90), ("feu", 3.90), ("coupe_retour", 6.90), ("foudre", 6.90)]

def one(a):
    n, work = a; anim.SONS = SONS; anim.OUT = OUT; r = anim.one(a); p = OUT / f"{n}.wav"; x = audio_io.load(p)
    if n == "tension": k = int(.12 * SR); x[:, :k] *= np.linspace(0, 1, k) ** 1.5
    if n in BALAYE:                              # le son suit la lame ou l'element, sans aller tout au bord
        pan = -.4 + .8 * np.clip(np.arange(x.shape[1]) / SR / BALAYE[n], 0, 1) ** .7; pan *= np.clip(1 - (np.arange(x.shape[1]) / SR - BALAYE[n]) / .4, .3, 1)
        th = (pan + 1) * np.pi / 4; x = x * np.stack([np.cos(th), np.sin(th)]) * 2 ** .5
    g = 10 ** ((SONS[n][3] - moment(x)) / 20); x = x * min(g, 10 ** ((-1.2 - loudness.true_peak_db(x)) / 20)); audio_io.save_wav(p, x, SR, "PCM_16"); e = env(x)
    r[1].update(pic_apres_evenement_ms=round(np.argmax(e) / SR * 1000), volume_200ms_lufs=round(moment(x), 1), crete_dbtp=round(loudness.true_peak_db(x), 1), correlation_mono=round(float(np.corrcoef(x)[0, 1]), 2), **bands(x)); return r

def pose(suite, dur):
    y = np.zeros((2, int(dur * SR)))
    for n, t in suite:
        x = audio_io.load(OUT / f"{n}.wav"); i = int(t * SR); k = min(x.shape[1], y.shape[1] - i); y[:, i:i + k] += x[:, :k]
    k = int(.03 * SR); y[:, -k:] *= np.linspace(1, 0, k); return y

if __name__ == "__main__":
    work = Path(sys.argv[1]).resolve(); work.mkdir(parents=True, exist_ok=True); OUT.mkdir(parents=True, exist_ok=True); mes = {"sons": {}}
    with ProcessPoolExecutor(8) as ex:
        for n, m, w in ex.map(one, [(n, str(work)) for n in SONS]): mes["sons"][n] = m; print(n, m); [print("    !", z[:200]) for z in w]
    y = pose(SUITE, 9.9); w = work / "titre.wav"; audio_io.save_wav(w, y, SR, "PCM_16"); o = OUT / "respell-titre-son.mp4"
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", str(VID), "-i", str(w), "-map", "0:v", "-map", "1:a", "-c:v", "copy", "-c:a", "aac", "-b:a", "256k", "-movflags", "+faststart", str(o)], check=True)
    z = np.frombuffer(subprocess.run(["ffmpeg", "-v", "error", "-i", str(o), "-f", "f32le", "-ac", "2", "-ar", str(SR), "-"], capture_output=True, check=True).stdout, "<f4").reshape(-1, 2).T.astype(float)
    e = env(z); pics = {}                        # pics relus dans la video decodee : la coupe et les passages
    for n, t in SUITE:
        if n in ("tension", "coupe_retour"): continue
        p = t + SONS[n][1]; a = int((p - .04) * SR); pics[f"{n} {t:.2f}"] = {"attendu_s": round(p, 3), "ecart_ms": round((a + int(np.argmax(e[a:int((p + .04) * SR)]))) / SR * 1000 - p * 1000)}
    lv = lambda a, b: round(moment(z[:, int(a * SR):int(b * SR)]), 1)
    mes["video"] = {"pics": pics, "crete_dbtp": round(loudness.true_peak_db(z), 1), "volume_200ms_lufs": {"arrivee": lv(0, .58), "coupe": lv(.75, 1.9), "feu": lv(3.85, 5), "foudre": lv(6.85, 8)}}; print(json.dumps(mes["video"]))
    deb, dur = 6.4, 1.8; noms = [("foudre", "AVANT"), ("eclair_1", "1"), ("eclair_2", "2"), ("eclair_3", "3")]     # le meme passage quatre fois, numero a l'image
    w = work / "eclairs.wav"; audio_io.save_wav(w, np.concatenate([pose([("coupe_retour", 6.9 - deb), (n, 6.9 - deb)], dur) for n, _ in noms], 1), SR, "PCM_16")
    g = ";".join(f"[0:v]trim={deb}:{deb + dur},setpts=PTS-STARTPTS,scale=1280:-2,drawtext=fontfile=arialbd.ttf:text='{t}':fontsize=90:fontcolor=white:borderw=6:x=50:y=40[v{i}]" for i, (_, t) in enumerate(noms))
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", str(VID), "-i", str(w), "-filter_complex", g + ";" + "".join(f"[v{i}]" for i in range(4)) + "concat=n=4[v]", "-map", "[v]", "-map", "1:a", "-c:v", "libx264", "-crf", "18", "-pix_fmt", "yuv420p",
                    "-c:a", "aac", "-b:a", "256k", "-movflags", "+faststart", str(OUT / "eclairs-comparaison.mp4")], check=True, cwd="C:/Windows/Fonts")
    boucle = SUITE + [(n, 9.9 + 3 * k) for k in range(7) for n in ("coupe_retour", ("glace_retour", "feu", "foudre")[k % 3])]      # 30 s d'attente sur l'ecran titre
    w = work / "attente.wav"; audio_io.save_wav(w, pose(boucle, 30.9), SR, "PCM_16"); audio_io.save_mp3(w, OUT / "attente-30s.mp3", 192)
    (OUT / "mesures.json").write_text(json.dumps(mes, indent=1), encoding="utf8"); use = {}
    for n, (lay, *_) in SONS.items():
        for l in lay:
            if l["source"]["gen"] == "sample": use.setdefault(Path(l["source"]["path"]).stem[2:], set()).add(n)
    s = ["# Sources et licences des sons du logo", "", "Enregistrements en CC0 1.0 (domaine public). Seule synthèse : le halo de trois notes fixes de `glace`. Rien ne vient d'un jeu ou d'une œuvre. Fichier écrit par `../src/logo.py`.", "", "| Source | Auteur | Licence | Utilisé dans |", "|---|---|---|---|"]
    for k in sorted(use): q = FS[k]; assert "publicdomain/zero" in q["license"], k; s.append(f"| [{q['name'].replace('|', '/')}]({q['url']}) | {q['username']} | CC0 1.0 | {', '.join(sorted(use[k]))} |")
    (OUT / "SOURCES.md").write_text("\n".join(s) + "\n", encoding="utf8")
