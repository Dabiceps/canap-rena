"""Bruitages des animations du perso, cales sur l'image. Memes regles que gen.py (vrais sons presque pas retouches, 3 couches au plus, CC0).
Usage : python -P docs/audio/da/src/anim.py DOSSIER_TRAVAIL   (WAV, videos et mesures dans docs/audio/da/anim)
Chaque WAV se lance A L'INSTANT DE L'EVENEMENT DU JEU : le pic tombe PIC secondes apres. Ne joue aucun son."""
import json, subprocess, sys
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path
import numpy as np
sys.path.insert(0, str(Path(__file__).resolve().parent))
from gen import A, FS, SR, T, analyze, audio_io, bands, finish, hp, loudness, moment, write_outputs   # noqa: E402

ROOT = Path(__file__).resolve().parents[4]; OUT = ROOT / "docs/audio/da/anim"; SFX = ROOT / "game/Assets/_Project/Resources/Sfx"
VID = {"epee": ROOT / "docs/art/armes/planches-unity/course-frappe-epee.mp4", "dash": ROOT / "docs/art/persos/planches-mouvement/dash-sort-chute-mort-jeu.mp4"}
at = lambda name, i, start, dur, db, t=0, **k: A(name, i, start, dur, db, at=t, **{"fi": .002, "anchor": "onset", **k})
lame = lambda start: A("lame", 107590, start, .2, -17, fi=.03, low=400)
corps = lambda st=0: at("corps", 522332, .14, .3, -6, st=st, low=50, fo=.2)
coupe = lambda db=-10: at("coupe", 395373, .2, .2, db, low=200, fo=.14)
clair = lambda db=-9, st=0: A("air-clair", 475132, .08, .3, db, st, fi=.05, low=250)
# nom : (couches, pic apres l'evenement, duree, volume percu sur 200 ms)
SONS = {
 "epee_1": ([A("air", 733890, 0, .34, 0, 2, fi=.02), clair(), lame(0)], .11, .36, -19),
 "epee_2": ([A("air", 263595, 1.02, .28, 0, 0, fi=.02), clair(-8, -1), lame(.1)], .11, .36, -19),
 "epee_3": ([A("air", 855286, 2.74, .24, 0, -3, fi=.02), clair(-13), lame(.2)], .11, .36, -19),
 "touche_1": ([at("choc", 395357, .135, .22, -2, low=60, role="attack", fo=.2), corps(), coupe()], .012, .40, -14),
 "touche_2": ([at("choc", 385938, .15, .3, -2, low=50, role="attack", fo=.2), corps(-1), coupe(-5)], .012, .40, -14),
 "touche_3": ([at("choc", 344409, 4.14, .28, -2, low=60, role="attack", fo=.2), corps(1), coupe()], .012, .40, -14),
 "dash_1": ([A("air", 449994, .30, .6, 0, 0, fi=.09, fo=.42)], .075, .45, -20),
 "dash_2": ([A("air", 449994, .30, .6, 0, 2, fi=.09, fo=.42), A("tissu", 494795, .2, .28, -14, fi=.04)], .075, .45, -20),
 "dash_3": ([A("air", 449994, .30, .6, 0, -2, fi=.09, fo=.42), A("air-clair", 475132, .05, .45, -7, fi=.08, low=200)], .075, .45, -20),
 "pas_1": ([at("pierre", 517124, .14, .075, 0, role="attack", fo=.045)], .012, .16, -31),
 "pas_2": ([at("pierre", 517136, .16, .075, 0, role="attack", fo=.045)], .012, .16, -31),
 "pas_3": ([at("pierre", "rpg_footstep00.ogg", 0, .13, 0, role="attack", fo=.1)], .012, .16, -31),
 "sort_geste": ([A("air", 855286, 1.68, .25, 0, -3, fi=.03), A("tissu", 494795, .2, .32, -1, fi=.05)], .06, .32, -25),
 "chute": ([A("vent", 403003, 5.0, 1.0, 0, 2, fi=.12, fo=.75, low=160), A("tissu", 844390, .5, .8, -9, fi=.08, fo=.6, low=120)], .16, .95, -21),
 # corps sur le dos 0,60 s apres la mort (images 176 a 194), assise juste avant, epee posee juste apres
 "mort": ([at("assise", 614064, 0, .45, -7, -.11, low=60), at("dos", 519262, 2.75, .45, 0, low=70, role="attack", fo=.3), at("epee-sol", 815763, 5.8, .45, -17, .19, low=300, fo=.35)], .60, 1.25, -16),
}
# instant (images a 30/s, lues une par une) du moment le plus fort attendu ; evenement = instant - PIC
f = lambda n: n / 30
IMG = {"epee": [("pas_1", f(14)), ("pas_2", f(26)), ("pas_3", f(40)), ("epee_1", f(60.5)), ("pas_2", f(111)), ("epee_2", f(119.7)), ("pas_3", f(127.5))],
       "dash": [("dash_1", f(13.5)), ("pas_1", f(87)), ("sort_geste", f(96)), ("pas_2", f(101)), ("pas_3", f(113)), ("pas_1", f(137)), ("sort_geste", f(146)), ("epee_3", f(149.5)),
                ("pas_2", f(154)), ("touche_1", f(176)), ("mort", f(194)), ("chute", f(220) + .16)]}
AVANT = {"epee": "strike", "touche": "hit", "dash": "dash", "sort": "spell", "mort": "death"}     # ni pas ni chute dans les provisoires

def env(x, w=.01):                              # volume lisse sur 10 ms : c'est lui qui donne l'instant du pic
    k = int(w * SR); return np.sqrt(np.convolve((x ** 2).mean(0), np.ones(k) / k, "same"))

def one(a):
    n, work = a; lay, pic, dur, cible = SONS[n]; d = Path(work) / n; d.mkdir(parents=True, exist_ok=True); pre = max(T, pic + .15)
    for l in lay: l["at"] = round(l["at"] - T + pre, 4); assert "owner-" not in l["source"].get("path", "")
    r = {"name": n, "duration": pre + dur + .3, "seed": 7, "style": "realistic", "tags": ["organic"], "fade_out": .002, "layers": lay,
         "buses": {"main": {"chain": [hp(40), {"op": "reverb", "decay": .35, "predelay_ms": 6, "damp_hz": 8000, "wet": .1, "early": .4}]}},
         "master": {"ceiling_db": -1, "mono_lows_hz": 150, "clip": False}, "beats": [{"t": pre, "name": "pic", "hit": True}]}
    p = d / "recipe.json"; p.write_text(json.dumps(r, indent=1), encoding="utf8"); w = d / f"{n}.wav"; w.unlink(missing_ok=True)
    log = write_outputs(p, d, n_variations=1); m = analyze.analyze(w, r, stems_dir=d / "stems", base_dir=d)
    x = audio_io.load(w); i = int(np.argmax(env(x))) - int(pic * SR)     # recale : le pic reel tombe exactement a PIC
    x = np.pad(x, ((0, 0), (max(0, -i), SR)))[:, max(0, i):][:, :int(dur * SR)].copy()
    doux = n.startswith(("dash", "sort", "chute")); k = int((pic * .85 if doux else .004) * SR); x[:, :k] *= np.linspace(0, 1, k) ** (1.5 if doux else 1);      # l'air monte, il ne claque pas
    k = int(min(.12, dur * .4) * SR); x[:, -k:] *= np.linspace(1, 0, k)
    x = finish(x, cible)
    if n.startswith("pas"): x = np.stack([x.mean(0)] * 2)
    audio_io.save_wav(OUT / f"{n}.wav", x, SR, "PCM_16"); e = env(x)
    return n, {"duree_s": round(x.shape[1] / SR, 3), "pic_apres_evenement_ms": round(np.argmax(e) / SR * 1000), "pic_prevu_ms": round(pic * 1000), "volume_200ms_lufs": round(moment(x), 1), "crete_dbtp": round(loudness.true_peak_db(x), 1),
               "correlation_mono": round(float(np.corrcoef(x)[0, 1]), 2), **bands(x)}, log["warnings"] + [f"{c['check']}: {c['detail']}" for c in m["checks"] if c["pass"] is not True] + [f"{c['check']}: {c['detail']}" for c in m["cheapness"] if c["status"] == "warn"]

def prov(n):
    p = subprocess.run(["ffmpeg", "-v", "error", "-i", str(SFX / f"{n}.wav"), "-f", "f32le", "-ac", "2", "-ar", str(SR), "-"], capture_output=True, check=True).stdout
    return np.frombuffer(p, "<f4").reshape(-1, 2).T.astype(float)

def video(a):
    v, avant, work = a; dur = float(subprocess.run(["ffprobe", "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", str(VID[v])], capture_output=True, text=True).stdout)
    y = np.zeros((2, int(dur * SR))); mes = []; solo = []
    for n, t in IMG[v]:
        ev = t - SONS[n][1]
        if n == "mort" and avant: ev = f(176)
        if avant:
            q = AVANT.get(n.split("_")[0])
            if not q: continue
            x = prov(q) * VOL[q]
        else: x = audio_io.load(OUT / f"{n}.wav")
        i = max(0, int(ev * SR)); k = min(x.shape[1], y.shape[1] - i); y[:, i:i + k] += x[:, :k]; solo.append((n, t, i, x[:, :k]))
    g = -15 - moment(y); y = y * 10 ** (g / 20); y *= min(1, 10 ** (-1.5 / 20) / np.abs(y).max())    # meme volume percu pour les deux versions
    s = "avant" if avant else "nouveau"; w = Path(work) / f"{v}-{s}.wav"; audio_io.save_wav(w, y, SR, "PCM_16"); o = OUT / f"{VID[v].stem}-{s}.mp4"
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", str(VID[v]), "-i", str(w), "-map", "0:v", "-map", "1:a", "-c:v", "copy", "-c:a", "aac", "-b:a", "256k", "-movflags", "+faststart", str(o)], check=True)
    raw = subprocess.run(["ffmpeg", "-v", "error", "-i", str(o), "-f", "f32le", "-ac", "2", "-ar", str(SR), "-"], capture_output=True, check=True).stdout
    z = np.frombuffer(raw, "<f4").reshape(-1, 2).T.astype(float); F = 2 ** 20
    c = np.fft.irfft(np.fft.rfft(z.mean(0), F) * np.conj(np.fft.rfft(y.mean(0), F)), F); lag = int(np.argmax(c)); lag -= F * (lag > F // 2)    # retard ajoute par l'AAC
    for n, t, i, x in solo:                      # pic retrouve dans le son DECODE de la video, a +-40 ms du pic du fichier
        c0 = i + int(np.argmax(env(x))); a0 = max(0, c0 - int(.04 * SR)); e = env(z[:, a0:c0 + int(.04 * SR)])
        mes.append({"son": AVANT.get(n.split("_")[0]) if avant else n, "image": round(t * 30, 1), "image_s": round(t, 3), "pic_seul_ms": round((c0 / SR - t) * 1000), "pic_dans_la_video_ms": round(((a0 + np.argmax(e)) / SR - t) * 1000)})
    return f"{v}-{s}", {"video": o.name, "retard_aac_ms": round(lag / SR * 1000, 2), "volume_200ms_lufs": round(moment(z), 1), "crete_dbtp": round(loudness.true_peak_db(z), 1), "ecarts": mes}

VOL = {"strike": .8, "hit": 1, "dash": .6, "spell": .8, "death": 1}     # volumes de SfxPlayer.cs
if __name__ == "__main__":
    work = Path(sys.argv[1]).resolve(); work.mkdir(parents=True, exist_ok=True); OUT.mkdir(parents=True, exist_ok=True); mes = {"sons": {}, "videos": {}}
    with ProcessPoolExecutor(8) as ex:
        for n, m, w in ex.map(one, [(n, str(work)) for n in SONS]):
            mes["sons"][n] = m; print(n, *m.values()); [print("    !", z[:230]) for z in w]
        for n, m in ex.map(video, [(v, b, str(work)) for v in VID for b in (False, True)]):
            mes["videos"][n] = m; print(n, {k: q for k, q in m.items() if k != "ecarts"}); [print("   ", *q.values()) for q in m["ecarts"]]
    q = []                                      # toutes les variantes a la suite, pour comparer a l'oreille
    for n in SONS: q += [audio_io.load(OUT / f"{n}.wav"), np.zeros((2, int(.55 * SR)))]
    audio_io.save_wav(work / "variantes.wav", np.concatenate(q, 1), SR, "PCM_16"); audio_io.save_mp3(work / "variantes.wav", OUT / "variantes.mp3", 192)
    (OUT / "mesures.json").write_text(json.dumps(mes, indent=1), encoding="utf8")
    use = {}
    for n, (lay, *_) in SONS.items():
        for l in lay: use.setdefault(Path(l["source"]["path"]).stem, set()).add(n)
    o = ["# Sources et licences des sons d'animation", "", "Que des enregistrements en CC0 1.0 (domaine public), aucune synthèse. Rien ne vient d'un jeu ou d'une œuvre. Fichier écrit par `../src/anim.py`.", "", "| Source | Auteur | Licence | Utilisé dans |", "|---|---|---|---|"]
    for k in sorted(use):
        if k[2:] in FS:
            q = FS[k[2:]]; assert "publicdomain/zero" in q["license"], k; o.append(f"| [{q['name'].replace('|', '/')}]({q['url']}) | {q['username']} | CC0 1.0 | {', '.join(sorted(use[k]))} |")
        else: o.append(f"| [{k}](https://kenney.nl/assets/rpg-audio) | Kenney | CC0 1.0 | {', '.join(sorted(use[k]))} |")
    (OUT / "SOURCES.md").write_text("\n".join(o) + "\n", encoding="utf8")
