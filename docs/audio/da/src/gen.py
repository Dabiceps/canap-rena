"""Bruitages de Canap'Rena : 3 styles x 6 sons + une melee a 4 joueurs par style.
Usage : python -P docs/audio/da/src/gen.py DOSSIER_TRAVAIL   (WAV et rapports la ; MP3, mesures et sources dans docs/audio/da)
Ne joue aucun son. Utilise le skill sfx-designer (~/.claude/skills). Sources CC0 seulement."""
import json, sys, hashlib
from pathlib import Path
from concurrent.futures import ProcessPoolExecutor
import numpy as np
SK = Path.home() / ".claude/skills/sfx-designer"
sys.path.insert(0, str(SK / "scripts"))
from sfx import analyze, audio_io, effects, loudness, ops            # noqa: E402
from sfx.render import write_outputs                                  # noqa: E402

OUT = Path(__file__).resolve().parents[1]; SR = 48000
T = .25                      # instant de l'attaque dans la recette ; le debut est coupe ensuite
FS = json.loads((SK / "library/freesound/manifest.json").read_text(encoding="utf8"))
FS = {str(v["id"]): v for v in (FS.values() if isinstance(FS, dict) else FS)}

def S(name, i, start, dur, at=0, db=0, st=0, role="body", anchor="onset", ch=None, bus="main", fi=.002, fo=None, chain=()):
    """Une couche enregistree. at = secondes apres l'attaque."""
    i = str(i); path = f"freesound/{FS[i]['original']['file']}" if i in FS else f"kenney/{i}"
    ch = ch or (1 if role in ("attack", "sub") else 2)
    return {"name": name, "role": role, "recording_kind": "real", "bus": bus, "at": round(T + at, 4), "gain_db": db, "anchor": anchor,
            "jitter": {"time_ms": 0}, "source": {"gen": "sample", "path": path, "start": start, "dur": dur, "pitch_st": st, "channels": ch},
            "chain": [*chain, {"op": "fade", "in": fi, "out": fo if fo is not None else dur * .5}]}

def G(name, gen, at, db, chain=(), role="sweetener", anchor=None, **k):
    return {"name": name, "role": role, "bus": "main", "at": round(T + at, 4), "gain_db": db, "anchor": anchor,
            "jitter": {"time_ms": 0}, "source": {"gen": gen, **k}, "chain": list(chain)}

def R(name, i, start, dur, end, db, st=0, chain=()):
    """Couche a l'envers qui enfle et s'arrete net a `end` secondes apres l'attaque."""
    d = dur * 2 ** (-st / 12)
    return S(name, i, start, dur, end - d, db, st, "tail", None, 2, fi=d * .35, fo=.002, chain=[{"op": "reverse"}, *chain])

hp = lambda f: {"op": "highpass", "freq": f}
pk = lambda a=4, s=-2: {"op": "transient", "attack_db": a, "sustain_db": s}
dr = lambda d=8, m=.4: {"op": "distort", "drive_db": d, "mode": "tanh", "mix": m}
kick = lambda at=.01, db=-6, st=0: S("poids", 459217, 0, .3, at, db, st, "sub", bus="sub", fo=.18)
low = lambda at=.01, db=-5, d=.8: S("poids", 397596, .25, d, at, db + 2, -5, "sub", bus="sub", fo=d * .6)

# cible = volume percu du moment le plus fort (200 ms) ; avant = ms gardees avant l'attaque ; duree totale visee
EV = {"epee": (-19, .05, .34), "touche": (-13, .008, .45), "sort": (-17, .008, .55), "explosion": (-12, .008, 1.15),
      "dash": (-20, .015, .32), "mort": (-14, .008, 1.25)}
D = {
 "L": {  # Lame nue : que du vrai, sec
  "epee": [S("air", 733890, 0, .34, 0, -4, 4, "attack", "peak", fi=.02), S("baton", 422495, 0, .28, 0, -9, 2, anchor="peak"),
           S("lame", 107590, .0, .25, .0, -14, 0, fo=.15), S("manche", 494795, .25, .3, .06, -17, 2)],
  "touche": [S("chair", 779805, .0, .3, 0, -2, 0, "attack", chain=[pk()]), S("tranchant", 118797, .1, .25, 0, -9, -1),
             S("os", 630594, 0, .25, .02, -11, 0, chain=[hp(250)]), S("corps", 659460, 0, .3, .022, -8, 0), kick(.01, -7)],
  "sort": [S("claque", 844390, 1.32, .4, 0, -2, 2, "attack", chain=[hp(70), pk(3, -1)]), S("souffle", 412558, .5, .5, .02, -8, 2, chain=[hp(60)]),
           S("acier", 788532, .15, .5, .02, -15, 2, fo=.4), S("depart", 267887, .02, .5, .02, -8, 4)],
  "explosion": [S("charge", 251759, .03, 1.1, 0, -2, 0, "attack", fo=.6), S("claquement", 559842, .12, .4, 0, -4, 0),
                S("pierre", 711657, 0, 1.0, .022, -7, -2, fo=.6), S("gravats", 691985, 0, .7, .12, -12, -2, fo=.4), low(.01, -8)],
  "dash": [S("pied", 517136, 0, .25, -.025, -1, 0, "attack", chain=[pk(6, -2)]), S("tissu", 494795, .2, .32, .07, -3, 3, anchor="peak", chain=[hp(120)]),
           S("air", 475132, .05, .3, .07, -8, 0, anchor="peak", chain=[hp(200)])],
  "mort": [S("coup", 779805, 0, .3, 0, -2, -2, "attack", chain=[pk()]), S("tranchant", 118797, .1, .3, 0, -7, -2), kick(.01, -5, -1),
           S("chute", 519262, 1.36, .5, .36, -5, 0), S("sol", 614064, 0, .4, .38, -9, 0),
           S("lame-tombe", 815763, 5.75, .55, .62, -15, 1, fo=.4)]},
 "B": {  # La bete : la magie est vivante
  "epee": [S("griffe", 118797, .05, .16, -.01, -6, 2, "attack"), S("patte", 422499, 0, .28, 0, -6, 3, anchor="peak", fi=.02), S("feulement", 675442, 4.5, .3, 0, -7, 5, anchor="peak", fi=.03, chain=[hp(180)]),
           S("air", 733890, 0, .3, 0, -8, 1, anchor="peak", fi=.02)],
  "touche": [S("croc", 762891, .1, .3, 0, -2, -3, "attack", chain=[pk(4, -1)]), S("chair", 779805, 0, .3, 0, -5, -3),
             S("gueule", 170454, 10.42, .42, .02, -6, 4, chain=[hp(160), dr(12, .6)]), S("feulement", 675442, 4.5, .4, .02, -4, 0, chain=[hp(160)]), S("mouille", 148974, .08, .2, .045, -11, -2), kick(.01, -12)],
  "sort": [S("croc", 762891, .1, .12, 0, -5, 0, "attack", chain=[pk(5, -3)]), S("aboi", 170454, 10.42, .5, .01, -5, 6, chain=[hp(140), dr(12, .55)]), S("feulement", 675442, 4.5, .45, .02, -3, 3, chain=[hp(140)]),
           S("aile", 844390, 1.32, .35, 0, -8, 0, chain=[hp(70)]), S("depart", 267887, .02, .45, .03, -9, 2)],
  "explosion": [S("charge", 251759, .03, .7, 0, -3, -1, "attack", fo=.5), S("rugit", 546391, 2.35, .95, .05, -3, 1, anchor=None, fi=.03, fo=.5, chain=[dr(9, .45)]),
                S("machoire", 762891, .1, .4, 0, -4, -5), S("claquement", 559842, .12, .3, 0, -6, -2), low(.01, -7)],
  "dash": [S("aile", 844390, 1.32, .22, -.05, -4, -1, "attack", chain=[hp(60), pk(4, -2)]), S("aile-2", 844390, 3.85, .2, .12, -11, -2, chain=[hp(60)]), S("souffle", 567723, 1.5, .28, .0, -8, 4, anchor=None, fi=.06, chain=[hp(300)])],
  "mort": [S("croc", 762891, .1, .35, 0, -4, -5, "attack", chain=[pk()]), S("chair", 779805, 0, .3, 0, -5, -4), kick(.01, -5, -1),
           S("plainte", 675442, 4.45, 1.0, .1, -1, 2, anchor=None, fi=.04, fo=.6, chain=[{"op": "varispeed", "st": [[0, 1], [.3, 0], [1.0, -8]]}, hp(110)]), S("poitrine", 410343, 1.55, 1.0, .1, -10, 4, anchor=None, fi=.04, fo=.6, chain=[dr(12, .6)]),
           S("souffle", 567723, 1.3, .9, .3, -3, 0, anchor=None, fi=.2, fo=.5)]},
 "R": {  # Le ravale : frappe, puis repart d'ou il vient et coupe net
  "epee": [G("fil", "whoosh", -.06, -7, [hp(300)], "body", dur=.16, f_start=700, f_end=5200, peak=.6),
           S("glace", 624163, .02, .12, 0, -8, 0, "attack"), R("retour", 107590, .0, .25, .27, -6, 2), R("air", 733890, .0, .28, .27, -6, 5)],
  "touche": [S("verre", 566448, .28, .16, 0, -3, -4, "attack", chain=[pk(4, -3)]), S("chair", 779805, 0, .14, 0, -4, -1),
             S("arc", 871766, 1, .09, 0, -13, 0, anchor=None, fo=.05), kick(.01, -4), S("corps", 659460, 0, .16, .01, -8, -2),
             R("retour", 711657, 0, .24, .40, -5, 2), R("retour-verre", 566448, .28, .26, .40, -9, 0)],
  "sort": [S("decharge", 582631, .08, .22, 0, -4, 4, "attack", chain=[pk(4, -2)]), S("glace", 621138, 0, .15, 0, -6, 0),
           G("chute", "tone", 0, -15, [dr(14, .8), {"op": "fade", "in": .002, "out": .12}], dur=.2, freq=[[0, 1100], [.2, 130]], wave="saw", voices=3, detune_cents=30),
           kick(.01, -11), R("retour", 609395, .2, .3, .5, -5, 4, [{"op": "width", "amount": .4}]), R("retour-arc", 871766, 2, .24, .5, -14, 0)],
  "explosion": [S("claquement", 559842, .12, .32, 0, -2, -2, "attack"), S("plasma", 804681, .62, .4, .01, -9, 0, anchor=None, fo=.2, chain=[hp(40), dr(12, .6)]),
                S("glace", 566448, .28, .3, 0, -7, -7), low(.01, -7, .4), R("retour", 760212, 1.85, .55, 1.08, -5, 1, [dr(6, .3)]),
                R("retour-pierre", 711657, 0, .5, 1.08, -6, 0), S("clic", 621138, 0, .06, 1.08, -12, 0)],
  "dash": [S("decharge", 621138, 0, .12, -.028, -2, 3, "attack", chain=[pk()]), R("retour", 733890, 0, .26, .27, -3, 3), R("retour-arc", 871766, 3, .2, .27, -15, 0)],
  "mort": [S("eclat", 566448, .28, .3, 0, -5, -6, "attack", fo=.2, chain=[pk(4, -3)]), S("chair", 779805, 0, .2, 0, -1, -3), S("corps", 659460, 0, .2, .01, -5, -2), kick(.01, -4, -1),
           R("retour", 848312, .4, .6, 1.12, -15, -7), R("retour-grave", 760212, 1.85, .5, 1.12, -4, 3, [dr(8, .4)]), R("retour-vent", 609395, .2, .5, 1.12, -3, 0, [{"op": "width", "amount": .5}]),
           S("clic", 659460, 0, .08, 1.12, -9, 0)]}}

def recipe(s, e):
    return {"name": f"{s}-{e}", "duration": T + EV[e][2] + .1, "seed": 7, "style": "cinematic", "tags": ["organic"], "fade_out": .002,
            "buses": {"main": {"chain": [hp(40)]}, "sub": {"mono": True, "chain": [{"op": "lowpass", "freq": 120, "order": 4}]}},
            "master": {"ceiling_db": -1, "mono_lows_hz": 150, "clip": False}, "layers": D[s][e],
            "beats": [{"t": T, "name": "attaque", "hit": e != "epee"}]}

def moment(x):                       # volume percu de la fenetre de 200 ms la plus forte
    return float(np.max(loudness._lufs(loudness._block_power(x, SR, .2, .01))))

def finish(x, target):
    g = target - moment(x)
    for _ in range(6):
        y = effects.soft_clip(x * 10 ** (g / 20), 1.0)
        y = ops.apply(y, SR, np.random.default_rng(1), {"op": "limit", "ceiling_db": -1.2})
        g += target - moment(y)
    return y

def bands(x):
    m = x.mean(0); P = np.abs(np.fft.rfft(m * np.hanning(len(m)))) ** 2; f = np.fft.rfftfreq(len(m), 1 / SR); t = P.sum()
    c = np.cumsum(P) / t
    return {"centre_hz": int((P * f).sum() / t), "sous_150hz_pct": round(100 * P[f < 150].sum() / t), "au_dessus_4khz_pct": round(100 * P[f > 4000].sum() / t, 1), "85pct_sous_hz": int(f[np.searchsorted(c, .85)])}

def one(a):
    s, e, work = a; d = Path(work) / f"{s}-{e}"; d.mkdir(parents=True, exist_ok=True)
    r = recipe(s, e); p = d / "recipe.json"; p.write_text(json.dumps(r, indent=1), encoding="utf8")
    wav = d / f"{s}-{e}.wav"; wav.unlink(missing_ok=True)
    log = write_outputs(p, d, n_variations=1)
    m = analyze.analyze(wav, r, stems_dir=d / "stems", base_dir=d)
    x = audio_io.load(wav); tgt, pre, n = EV[e]
    x = x[:, int((T - pre) * SR):int((T - pre + n) * SR)].copy()
    k = int(.004 * SR); x[:, :k] *= np.linspace(0, 1, k); k = int((.002 if s == "R" else .06) * SR); x[:, -k:] *= np.linspace(1, 0, k)
    x = finish(x, tgt); w = Path(work) / "wav" / f"{s}-{e}.wav"; audio_io.save_wav(w, x, SR, "PCM_16")
    audio_io.save_mp3(w, OUT / "sons" / f"{s}-{e}.mp3", 192)
    env = np.abs(x).max(0); b = int(.005 * SR); en = env[: len(env) // b * b].reshape(-1, b).max(1); over = np.where(en > en.max() * .1)[0]
    pkk = np.where(en > en.max() * .5)[0][0]
    mes = {"duree_s": round(x.shape[1] / SR, 3), "duree_audible_s": round((over[-1] + 1) * .005, 3), "attaque_ms": int(pkk * 5), "volume_200ms_lufs": round(moment(x), 1),
           "crete_dbtp": round(loudness.true_peak_db(x), 1), "correlation_mono": round(float(np.corrcoef(x)[0, 1]), 2), **bands(x)}
    prof = [round(float(v), 3) for v in (env[: len(env) // 90 * 90].reshape(90, -1).max(1) / env.max())]
    return f"{s}-{e}", mes, prof, log["warnings"], [f"{c['check']}: {c['detail']}" for c in m["checks"] if c["pass"] is not True], [f"{c['check']}: {c['detail']}" for c in m["cheapness"] if c["status"] == "warn"]

def melee(a):
    """Meme bagarre de 8 s pour les 3 styles : 4 joueurs, hauteur +-5 %, 6 instances max du meme son."""
    s, work = a; rng = np.random.default_rng(4); ev = []
    for p in range(4):
        t = .15 + .17 * p
        while t < 7:
            e = rng.choice(["epee", "touche", "sort", "dash", "explosion"], p=[.34, .22, .22, .16, .06])
            ev.append((t + (EV["touche"][1] if e == "touche" else 0), e, p)); t += rng.uniform(.35, .85)
    ev += [(5.0, "mort", 1), (7.05, "mort", 2)]; y = np.zeros((2, int(8.5 * SR)))
    snd = {e: audio_io.load(Path(work) / "wav" / f"{s}-{e}.wav") for e in EV}
    for t, e, p in ev:
        x = snd[e]; q = rng.uniform(.95, 1.05); idx = np.arange(0, x.shape[1] - 1, q); x = np.stack([np.interp(idx, np.arange(x.shape[1]), c) for c in x])
        pan = [-.5, -.17, .17, .5][p]; th = (pan + 1) * np.pi / 4; i = int(t * SR); n = min(x.shape[1], y.shape[1] - i)
        y[:, i:i + n] += x[:, :n] * np.array([[np.cos(th)], [np.sin(th)]]) * 1.2
    y = finish(y, -11); w = Path(work) / "wav" / f"{s}-melee.wav"; audio_io.save_wav(w, y, SR, "PCM_16"); audio_io.save_mp3(w, OUT / "sons" / f"{s}-melee.mp3", 192)
    env = np.abs(y).max(0); return f"{s}-melee", {"duree_s": round(y.shape[1] / SR, 2), "evenements": len(ev), "volume_200ms_lufs": round(moment(y), 1), "crete_dbtp": round(loudness.true_peak_db(y), 1)}, [round(float(v), 3) for v in env[: len(env) // 180 * 180].reshape(180, -1).max(1) / env.max()]

if __name__ == "__main__":
    work = Path(sys.argv[1]).resolve(); (work / "wav").mkdir(parents=True, exist_ok=True); bad = 0
    with ProcessPoolExecutor(9) as ex:
        mes, prof = {}, {}
        for k, m, p, w, f, c in ex.map(one, [(s, e, str(work)) for s in D for e in EV]):
            mes[k], prof[k] = m, p; print(k, m)
            for z in w + f + c: print("    !", z[:260])
        for k, m, p in ex.map(melee, [(s, str(work)) for s in D]): mes[k], prof[k] = m, p; print(k, m)
    (OUT / "mesures.json").write_text(json.dumps(mes, indent=1), encoding="utf8")
    pg = OUT / "index.html"
    if pg.exists():                  # formes d'onde de la page
        h = pg.read_text(encoding="utf8"); i, j = h.index("/*PROFILS*/") + 11, h.index("/*FIN*/")
        pg.write_text(h[:i] + json.dumps(prof, separators=(",", ":")) + h[j:], encoding="utf8", newline="\n")
    use = {}
    for s in D:
        for e in EV:
            for l in D[s][e]:
                if l["source"]["gen"] == "sample": use.setdefault(Path(l["source"]["path"]).stem, set()).add(f"{s}-{e}")
    out = ["# Sources et licences", "", "Tous les enregistrements sont en CC0 1.0 (domaine public). Le reste est de la synthèse faite par `src/gen.py`. Aucun son ne vient d'un jeu ou d'une œuvre. Fichier écrit par `src/gen.py`.", "", "| Source | Auteur | Licence | Utilisé dans |", "|---|---|---|---|"]
    for k in sorted(use):
        if k.startswith("fs"):
            v = FS[k[2:]]; assert "publicdomain/zero" in v["license"], k; out.append(f"| [{v['name'].replace('|', '/')}]({v['url']}) | {v['username']} | CC0 1.0 | {', '.join(sorted(use[k]))} |")
        else: out.append(f"| [{k}](https://kenney.nl/assets/sci-fi-sounds) | Kenney | CC0 1.0 | {', '.join(sorted(use[k]))} |")
    (OUT / "SOURCES.md").write_text("\n".join(out) + "\n", encoding="utf8")
