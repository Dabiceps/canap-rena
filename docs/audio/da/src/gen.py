"""Bruitages de Canap'Rena : une base (Lame nue) et 3 facons globales d'y mettre la magie, 6 sons et une melee a 4 joueurs chacune.
Les 2 styles refuses au tour 1 (La bete, Le ravale) sont dans le commit e95a917.
Usage : python -P docs/audio/da/src/gen.py DOSSIER_TRAVAIL   (WAV et rapports la ; MP3, mesures et sources dans docs/audio/da)
Ne joue aucun son. Utilise le skill sfx-designer (~/.claude/skills). Sources CC0 seulement."""
import copy, json, sys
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
           S("lame-tombe", 815763, 5.75, .55, .62, -15, 1, fo=.4)]}}

# --- la magie, posee par-dessus Lame nue. Noms en "m-" : le script mesure leur part dans le son.
def M(name, i, start, dur, at, db, st=0, bend=None, room=.5, wet=.3, chain=(), **k):
    """Couche magique : matiere enregistree, hauteur qui glisse (bend = demi-tons au debut, a la fin), petit espace clair."""
    c = [*chain]
    if bend: c.append({"op": "varispeed", "st": [[0, bend[0]], [dur * .8, bend[1]]]})
    c += [{"op": "fade", "in": .002, "out": dur * .5}, {"op": "reverb", "decay": room, "predelay_ms": 8, "damp_hz": 9000, "wet": wet, "early": .3}, {"op": "widen", "amount": .2, "min_hz": 300}]
    k.setdefault("fo", .05)
    return S("m-" + name, i, start, dur, at, db, st, chain=c, **k)
def H(name, at, db, dur, f, cut, room=.6, voices=5):
    """Souffle d'harmoniques : plusieurs voix desaccordees, hauteur qui glisse, aigus ouverts puis fermes. Toujours sous le reste."""
    return G("m-" + name, "tone", at, db, [{"op": "lowpass", "freq": cut}, {"op": "fade", "in": dur * .12, "out": dur * .6},
             {"op": "reverb", "decay": room, "predelay_ms": 5, "damp_hz": 9000, "wet": .4}, {"op": "widen", "amount": .3, "min_hz": 250}], "body", dur=dur, freq=f, wave="saw", voices=voices, detune_cents=22)
def plus(e, db, *magie):             # base Lame nue, baissee de db, + magie
    b = copy.deepcopy(D["L"][e])
    for l in b:
        l["gain_db"] += db
        if e == "dash" and l["name"] in ("tissu", "air"):   # plus grave que l'epee et en deux temps, pour ne pas les confondre
            l["source"]["pitch_st"] -= 7; l["at"] += .07
        if e == "dash" and l["name"] == "pied": l["gain_db"] += 6                # la reponse au bouton doit etre immediate
    return b + list(magie)
ST, SH = 788532, 320521              # lame tiree (chante a 3 kHz), lame degainee (tres claire)
pdr = lambda dur, g=200: {"op": "granulate", "dur": dur, "grain_ms": g, "density": 45, "spread": 3, "pitch_st": 1}
D.update({
 "V": {  # L'acier qui chante : la lame resonne, la magie est cette resonance
  "epee": plus("epee", 0, M("chant", ST, .15, .4, 0, -14, -5, (0, 3)), M("fil", SH, .05, .25, 0, -19, -3)),
  "touche": plus("touche", 0, M("chant", ST, .15, .5, .01, -10, -12, (1, -1), chain=[dr(8, .4)]), M("eclat", SH, .05, .35, 0, -13, -5)),
  "sort": plus("sort", -4, M("chant", ST, .15, .6, 0, -5, -12, (-3, 4), .7, .4), M("chant-haut", ST, .17, .55, .03, -11, -5, (-3, 4), .7, .4), M("fil", SH, .05, .4, 0, -13, -7, (0, 5))),
  "explosion": plus("explosion", 0, M("cloche", 815763, 1.95, .6, .01, -5, -17, (0, -2), .9, .4, [dr(10, .5)]), M("chant", ST, .15, .8, .03, -6, -14, (2, -3), .9, .45), M("eclat", SH, .05, .5, 0, -10, -7)),
  "dash": plus("dash", 0, M("chant", ST, .17, .3, 0, -11, -16, (5, -5), .4), M("fil", SH, .07, .22, .02, -19, -10, (4, -4), .4)),
  "mort": plus("mort", 0, M("chant", ST, .15, .85, .05, -6, -9, (1, -10), 1.0, .5), M("chant-bas", ST, .17, .85, .08, -9, -14, (1, -10), 1.0, .5), M("eclat", SH, .05, .5, 0, -12, -5, (0, -6)))},
 "T": {  # Le grand trait : l'exageration d'un anime, contact enorme, vide, puis l'onde de choc
  "epee": plus("epee", -2, G("m-trait", "whoosh", -.05, -9, [hp(500)], "body", dur=.15, f_start=900, f_end=8000, peak=.45), S("m-fouet", 393811, 0, .2, 0, -6, 5, anchor="peak", chain=[hp(300)]), M("sillage", 532492, 1, .22, .05, -15, 5, (4, -6), .3, .25)),
  "touche": plus("touche", 0, S("m-claque", 770176, 0, .1, 0, -6, 0, chain=[pk(5, -3)]), S("m-craque", 559842, .13, .12, 0, -7, 2, fo=.08, chain=[hp(200)]), M("onde", 701309, 0, .4, .09, -5, 0, (3, -5), .4, .3), M("decharge", 582631, .1, .22, .09, -12, 5, None, .3, .2)),
  "sort": plus("sort", -3, S("m-craque", 559842, .13, .1, 0, -9, 4, fo=.07, chain=[hp(250)]), M("jet", 440146, .38, .5, .03, -6, 7, (4, -4), .5, .3, [hp(120)]), M("pression", 532492, .75, .4, .04, -10, 2, (5, -3), .4, .3), M("decharge", 582631, .1, .3, .02, -10, 7, None, .4, .25)),
  "explosion": [S("claquement", 559842, .12, .07, 0, -1, 0, "attack", fo=.05, chain=[pk(4, -4)]), S("coup", 385938, .13, .07, 0, -5, 0, fo=.05), S("charge", 251759, .03, 1.0, .10, 0, -1, fo=.6),
                M("onde", 701309, 0, .8, .10, -3, -3, (3, -5), .8, .35), S("pierre", 711657, 0, .8, .12, -7, -1, fo=.5), M("decharge", 582631, .1, .5, .14, -10, 2, None, .6, .3), low(.10, -7)],
  "dash": plus("dash", -1, G("m-trait", "whoosh", -.01, -9, [hp(150)], "body", dur=.22, f_start=2200, f_end=250, peak=.15), S("m-fouet", 393811, 0, .2, 0, -8, -8, anchor="peak"), M("jet", 267887, .05, .28, .09, -5, 2, (5, -4), .3, .25, [hp(150)])),
  "mort": plus("mort", -3, S("m-claque", 770176, 0, .1, 0, -4, -2, chain=[pk(5, -3)]), S("m-craque", 559842, .13, .1, 0, -4, 0, fo=.07), M("onde", 701309, 0, 1.0, .16, 1, -2, (4, -8), 1.0, .4), M("pression", 532492, .75, .7, .16, -8, 0, (3, -9), .8, .35))},
 "E": {  # L'ether : l'air se charge, un souffle d'harmoniques et de la poussiere de verre
  "epee": plus("epee", 0, M("vent", 403003, 5, .3, -.04, -14, 12, (-3, 4), .4, .35, [hp(500)], anchor=None), H("souffle", -.03, -24, .3, [[0, 260], [.3, 420]], [[0, 5000], [.3, 1500]], .4)),
  "touche": plus("touche", 0, H("souffle", 0, -20, .4, [[0, 440], [.4, 200]], [[0, 7000], [.4, 1000]], .5), M("poudre", 521345, 4.7, 1.4, .02, -14, -12, None, .5, .4, [pdr(.35), hp(1200)], anchor=None)),
  "sort": plus("sort", -5, H("souffle", 0, -13, .6, [[0, 196], [.12, 392], [.6, 440]], [[0, 9000], [.6, 1800]], .7, 7), M("vent", 403003, 5, .55, .0, -5, 5, (-4, 4), .6, .4, [hp(150)], anchor=None), M("poudre", 521345, 4.7, 1.4, .01, -11, -10, None, .7, .45, [pdr(.5), hp(1200)], anchor=None)),
  "explosion": plus("explosion", 0, H("souffle", .01, -12, 1.1, [[0, 330], [.15, 196], [1.1, 147]], [[0, 9000], [1.1, 900]], .9, 7), M("poudre", 521345, 4.7, 1.4, .06, -9, -13, None, .9, .45, [pdr(.9), hp(900)], anchor=None), M("vent", 403003, 5, .9, .03, -8, 2, (3, -5), .9, .4, [hp(120)], anchor=None)),
  "dash": plus("dash", -1, H("souffle", .03, -18, .34, [[0, 330], [.34, 110]], [[0, 7000], [.26, 1500]], .4), M("vent", 403003, 5, .34, .04, -7, 1, (4, -6), .4, .35, [hp(120)], anchor=None)),
  "mort": plus("mort", 0, H("souffle", .04, -13, 1.1, [[0, 440], [.3, 392], [1.1, 130]], [[0, 8000], [1.1, 900]], 1.0, 7), M("vent", 403003, 5, 1.0, .1, -7, 3, (3, -8), 1.0, .45, [hp(120)], anchor=None), M("poudre", 521345, 4.7, 1.4, .1, -12, -11, (2, -6), 1.0, .45, [pdr(1.0), hp(1000)], anchor=None))}})
# les queues magiques ont un peu plus de place que la base
DUR = {"epee": .42, "touche": .55, "sort": .75, "explosion": 1.4, "dash": .42, "mort": 1.5}
# part de magie visee au moment le plus fort, la meme pour les 3 styles : le physique reste physique, les pouvoirs sont magiques
MAGIE = {"epee": .35, "touche": .38, "sort": .65, "explosion": .45, "dash": .5, "mort": .5}
def long(s, e): return EV[e][2] if s == "L" else DUR[e]

def recipe(s, e):
    return {"name": f"{s}-{e}", "duration": T + long(s, e) + .1, "seed": 7, "style": "cinematic", "tags": ["organic"], "fade_out": .002,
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
    for tour in range(1 if s == "L" else 2):
        log = write_outputs(p, d, n_variations=1)
        if s == "L" or tour: break
        sm = {q.stem: audio_io.load(q) for q in (d / "stems").glob("*.wav")}
        ecart = moment(sum(v for q, v in sm.items() if "m-" in q)) - moment(sum(v for q, v in sm.items() if "m-" not in q))
        for l in r["layers"]:
            if l["name"].startswith("m-"): l["gain_db"] = round(l["gain_db"] + 10 * np.log10(MAGIE[e] / (1 - MAGIE[e])) - ecart, 2)
        p.write_text(json.dumps(r, indent=1), encoding="utf8")
    m = analyze.analyze(wav, r, stems_dir=d / "stems", base_dir=d)
    x = audio_io.load(wav); tgt, pre, _ = EV[e]; n = long(s, e)
    x = x[:, int((T - pre) * SR):int((T - pre + n) * SR)].copy()
    k = int(.004 * SR); x[:, :k] *= np.linspace(0, 1, k); k = int((.06 if s == "L" else .12) * SR); x[:, -k:] *= np.linspace(1, 0, k)
    x = finish(x, tgt); w = Path(work) / "wav" / f"{s}-{e}.wav"; audio_io.save_wav(w, x, SR, "PCM_16")
    audio_io.save_mp3(w, OUT / "sons" / f"{s}-{e}.mp3", 192)
    env = np.abs(x).max(0); b = int(.005 * SR); en = env[: len(env) // b * b].reshape(-1, b).max(1); over = np.where(en > en.max() * .1)[0]
    pkk = np.where(en > en.max() * .5)[0][0]
    sm = {q.stem: audio_io.load(q) for q in (d / "stems").glob("*.wav")}; tot = sum(v for v in sm.values())
    mag = [v for q, v in sm.items() if "m-" in q]; part = round(100 * 10 ** ((moment(sum(mag)) - moment(tot)) / 10)) if mag else 0
    mes = {"magie_pct": part, "duree_s": round(x.shape[1] / SR, 3), "duree_audible_s": round((over[-1] + 1) * .005, 3), "attaque_ms": int(pkk * 5), "volume_200ms_lufs": round(moment(x), 1),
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
