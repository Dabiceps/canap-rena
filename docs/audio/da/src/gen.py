"""Bruitages de Canap'Rena, tour 3 : des sons simples et agreables, 3 prises par action, plus Lame nue (tour 1) pour comparer.
Regles : un geste = un vrai son (2 ou 3 couches au plus), aucune hauteur qui glisse, aucune distorsion, 3 demi-tons au plus, une seule petite piece pour tous.
Tours precedents dans git : e95a917 (La bete, Le ravale), 03440a8 (L'acier chante, Le grand trait, L'ether).
Usage : python -P docs/audio/da/src/gen.py DOSSIER_TRAVAIL   (WAV et rapports la ; MP3, mesures et sources dans docs/audio/da)
Ne joue aucun son. Utilise le skill sfx-designer (~/.claude/skills). Sources CC0 seulement."""
import copy, json, sys
from pathlib import Path
from concurrent.futures import ProcessPoolExecutor
import numpy as np
SK = Path.home() / ".claude/skills/sfx-designer"
sys.path[:0] = [str(SK / "scripts"), str(Path(__file__).resolve().parent)]
from confort import confort                                           # noqa: E402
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

# --- tour 3
def A(name, i, start, dur, db, st=0, at=0, fi=.03, fo=None, low=90, role="body", anchor="peak", **k):
    """Un vrai son, garde presque tel quel : on coupe le grondement sous `low` et on fond l'entree et la sortie."""
    return S(name, i, start, dur, at, db, st, role, anchor, fi=fi, fo=fo or dur * .6, chain=[hp(low), *([{"op": "width", "amount": .5}] if role != "attack" else [])], **k)
def halo(db, notes, dur, at=0):
    """Magie douce : deux ou trois notes fixes et accordees (la, mi, si), attaque ronde, qui s'eteignent toutes seules."""
    return [G(f"halo-{n}", "tone", at, db - 4 * k, [{"op": "env", "points": [[0, -50], [.025, 0], [dur * .35, -9], [dur, -40]]}, {"op": "fade", "in": .01, "out": .05},
              {"op": "reverb", "decay": .8, "predelay_ms": 5, "damp_hz": 6000, "wet": .35}], "body", dur=dur, freq=f, wave="sine", voices=3, detune_cents=4) for k, (n, f) in enumerate(notes)]
LA, MI, SI = ("la", 440), ("mi", 659.3), ("si", 987.8)
choc = lambda db=-4, at=0: A("choc", 395357, .1, .25, db, 0, at, .002, .2, 60, "attack", "onset")
D.update({
 "S": {  # Souffle : presque rien que de l'air
  "epee": [A("air", 733890, 0, .34, 0, 3, fi=.02)],
  "touche": [choc(), A("corps", 522332, .14, .3, -6, 0, .0, .002, .2, 50, anchor="onset")],
  "sort": [A("flamme", 267887, 0, .75, 0, 2, fi=.06)],
  "explosion": [A("charge", 251759, .05, 1.1, 0, 0, 0, .002, .8, 45, "attack", "onset"), A("poussiere", 619424, 11.9, 1.1, -12, 0, .05, .08, .8, anchor=None)],
  "dash": [A("air", 449994, .30, .6, 0, 0, fi=.09, fo=.42)],
  "mort": [choc(), A("corps", 519262, 1.36, .4, -7, 0, .22, .01, .2, 60, anchor="onset"), A("souffle", 403003, 6.2, 1.1, -8, 0, .08, .12, .9, anchor=None)]},
 "P": {  # Plein : le meme air, avec du corps
  "epee": [A("air", 263595, 1.04, .26, 0, 0, fi=.015, fo=.16), A("traine", 449994, .33, .4, -7, 3, fi=.05, fo=.3)],
  "touche": [A("impact", 385938, .13, .3, 0, 0, 0, .002, .2, 50, "attack", "onset"), choc(-8), A("corps", 522332, .14, .3, -8, 0, 0, .002, .2, 50, anchor="onset")],
  "sort": [A("flamme", 267887, 0, .75, 0, -2, fi=.06), A("allumage", 412558, .4, .4, -9, 0, .02, .04, .3)],
  "explosion": [A("charge", 251759, .05, 1.1, 0, -1, 0, .002, .8, 45, "attack", "onset"), A("impact", 397596, .25, .8, -6, 0, 0, .002, .6, 45, anchor="onset"), A("pierre", 711657, 0, 1.0, -9, 0, .02, .002, .8, anchor="onset")],
  "dash": [A("air", 267887, .02, .5, 0, 0, fi=.07, fo=.36, low=130), A("tissu", 494795, .2, .28, -9, 0, fi=.04)],
  "mort": [A("impact", 385938, .13, .3, -1, 0, 0, .002, .2, 50, "attack", "onset"), A("corps", 519262, 1.36, .4, -5, 0, .22, .01, .2, 60, anchor="onset"), A("souffle", 738085, .15, 1.1, -10, 0, .05, .1, .9, 80, anchor=None)]},
 "F": {  # Feerique : le meme air, avec un halo doux
  "epee": [A("air", 733890, 0, .34, 0, 3, fi=.02), *halo(-21, [MI], .34, 0)],
  "touche": [choc(), A("corps", 522332, .14, .3, -6, 0, .0, .002, .2, 50, anchor="onset"), *halo(-16, [LA, MI], .4)],
  "sort": [A("air", 449994, .28, .75, 0, 1, fi=.07), A("vent", 403003, 6.2, .7, -8, 2, 0, .06, .5, anchor=None), *halo(-16, [LA, MI, SI], .7)],
  "explosion": [A("charge", 251759, .05, 1.1, 0, 0, 0, .002, .8, 45, "attack", "onset"), A("poussiere", 619424, 11.9, 1.1, -10, 0, .05, .08, .8, anchor=None), *halo(-11, [("la-grave", 220), ("mi-grave", 329.6), LA], 1.1, .03)],
  "dash": [A("air", 449994, .30, .6, 0, 0, fi=.09, fo=.42), *halo(-21, [LA, MI], .42, 0)],
  "mort": [choc(), A("souffle", 403003, 6.2, 1.2, -6, 0, .06, .12, 1.0, anchor=None), *halo(-16, [("la-grave", 220), ("mi-grave", 329.6)], 1.2, .05)]}})
DUR = {"epee": .38, "touche": .42, "sort": .8, "explosion": 1.25, "dash": .5, "mort": 1.3}
MONTEE = {"epee": .07, "dash": .10, "sort": .08}     # la montee de l'air avant le plus fort : c'est elle qui fait le whoosh
def long(s, e): return EV[e][2] if s == "L" else DUR[e]

def recipe(s, e):
    return {"name": f"{s}-{e}", "duration": T + long(s, e) + .1, "seed": 7, "style": "cinematic", "tags": ["organic"], "fade_out": .002,
            "buses": {"main": {"chain": [hp(40)] if s == "L" else [hp(40), {"op": "reverb", "decay": .35, "predelay_ms": 6, "damp_hz": 8000, "wet": .12, "early": .4}]}, "sub": {"mono": True, "chain": [{"op": "lowpass", "freq": 120, "order": 4}]}},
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
    x = audio_io.load(wav); tgt, pre, _ = EV[e]; n = long(s, e); pre = pre if s == "L" else MONTEE.get(e, pre)
    x = x[:, int((T - pre) * SR):int((T - pre + n) * SR)].copy()
    k = int(.004 * SR); x[:, :k] *= np.linspace(0, 1, k); k = int((.06 if s == "L" else .12) * SR); x[:, -k:] *= np.linspace(1, 0, k)
    x = finish(x, tgt); w = Path(work) / "wav" / f"{s}-{e}.wav"; audio_io.save_wav(w, x, SR, "PCM_16")
    audio_io.save_mp3(w, OUT / "sons" / f"{s}-{e}.mp3", 192)
    env = np.abs(x).max(0); b = int(.005 * SR); en = env[: len(env) // b * b].reshape(-1, b).max(1); over = np.where(en > en.max() * .1)[0]
    pkk = np.where(en > en.max() * .5)[0][0]
    mes = {"duree_s": round(x.shape[1] / SR, 3), "duree_audible_s": round((over[-1] + 1) * .005, 3), "attaque_ms": int(pkk * 5), "volume_200ms_lufs": round(moment(x), 1),
           "crete_dbtp": round(loudness.true_peak_db(x), 1), "correlation_mono": round(float(np.corrcoef(x)[0, 1]), 2), **bands(x), **confort(x)}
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
