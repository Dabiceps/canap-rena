"""Sons des menus, des ecrans de choix et petits signaux du combat : bois, tissu, cartes, acier leger. Que de vrais sons CC0, 3 couches au plus,
aucune hauteur qui glisse. Chaque fichier part a l'instant du geste. Usage : python -P docs/audio/da/src/menus.py   (3 s ; WAV dans le jeu, mesures et sources
dans docs/audio/da/menus). Ne joue aucun son."""
import json, sys
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path
import numpy as np
sys.path.insert(0, str(Path(__file__).resolve().parent))
from gen import FS, SK, SR, audio_io, bands, finish, loudness, moment   # noqa: E402
from foudre import filtre                                                # noqa: E402

ROOT = Path(__file__).resolve().parents[4]; JEU = ROOT / "game/Assets/_Project/Resources/Sfx"; OUT = ROOT / "docs/audio/da/menus"
K = "rpg_"; TISSU = 494795; TISSU2 = 494790; TAMPON = 470710; DEGAINE = 788532; FOURREAU = 107590; TIRE = 666580; AIR = 733890; HALL = 103997; LAME = 320521; CHAIR = 779805; COLLE = 451416
def c(src, a, d, db, t=0, bas=140, haut=7000, fi=.002): return (src, a, d, db, t, bas, haut, fi)
# nom : (duree, volume sur 200 ms, couches (source, debut, duree, volume relatif, decalage, coupe-bas, coupe-haut, entree))
SONS = {
 # v2 : une seule matiere (le fourreau) prise a trois endroits, posee sur un bois feutre
 "ui_lame_1": (.11, -35, [c(FOURREAU, .08, .09, 0, haut=3200, fi=.015), c(K+"bookPlace1", .04, .08, -2, .02, haut=2000)]),
 "ui_lame_2": (.11, -35, [c(FOURREAU, .17, .09, 0, haut=3200, fi=.015), c(K+"bookPlace1", .04, .08, -2, .02, haut=2000)]),
 "ui_lame_3": (.11, -35, [c(FOURREAU, .26, .09, 0, haut=3200, fi=.015), c(K+"bookPlace1", .04, .08, -2, .02, haut=2000)]),
 "ui_valider": (.22, -26, [c(K+"chop", .045, .12, 0), c(K+"bookPlace3", .0, .14, 0), c(K+"drawKnife3", .09, .18, -8, .015, haut=5000, fi=.01)]),
 "ui_retour": (.24, -29, [c(K+"cloth2", .08, .2, 0, fi=.01), c(K+"bookPlace1", .04, .12, -1, .07)]),
 "ui_refus": (.22, -27, [c(K+"bookPlace1", .04, .10, 0, haut=2500), c(K+"bookPlace1", .04, .10, -3, .095, haut=2000)]),
 "ui_entree": (.42, -23, [c(K+"bookClose", .06, .16, 0, bas=110), c(TISSU, .28, .25, -3, .01, fi=.02), c(DEGAINE, .18, .35, -11, .03, haut=4500, fi=.01)]),
 "ui_pret": (.36, -23, [c(FOURREAU, .24, .28, 0, haut=5000, fi=.03), c(K+"chop", .045, .12, 0, .2), c(K+"bookPlace2", .03, .14, 0, .2)]),
 "ui_lancement": (.75, -20, [c(TIRE, .60, .34, -4, 0, 300, 6000, .03), c(AIR, 0, .34, 0, .17, fi=.03), c(TAMPON, .53, .3, -4, .26, 130)]),
 "ui_pause": (.36, -25, [c(K+"cloth1", .08, .32, 0, bas=160, fi=.02), c(K+"bookClose", .06, .16, 0, .03, 110)]),
 "ui_carte_1": (.14, -33, [c("casino_card-slide-7", .27, .14, 0, bas=200, haut=2500, fi=.015)]),
 "ui_carte_2": (.12, -33, [c("casino_card-slide-8", .22, .12, 0, bas=200, haut=5000, fi=.015)]),
 "ui_carte_3": (.14, -33, [c("casino_card-place-2", .10, .14, 0, bas=200, haut=2500, fi=.015)]),
 "ui_choisie": (.28, -25, [c("casino_card-place-3", .37, .14, 0, bas=180, haut=3500), c(K+"chop", .045, .12, 0, .03), c(K+"drawKnife3", .09, .2, -8, .04, haut=4500, fi=.01)]),
 "ui_pose": (.36, -23, [c(K+"bookPlace2", .03, .14, 0), c(FOURREAU, .42, .12, -4, .02, haut=5000), c(TAMPON, .53, .25, -3, .03, 170)]),
 "ui_vote": (.24, -26, [c(TAMPON, .53, .2, 0, bas=190), c("casino_card-place-1", .14, .10, -3, bas=250, haut=5000)]),
 "ui_resultat": (.60, -22, [c(TAMPON, .53, .3, 0, bas=80), c(K+"doorClose_2", .01, .4, -2, .0, 120, 3500), c(DEGAINE, .18, .45, -9, .02, haut=4500, fi=.01)]),
 "ui_score": (.62, -25, [c(FOURREAU, .04, .5, 0, haut=5000, fi=.04), c(K+"cloth4", .02, .34, -3, .05, fi=.03), c(K+"bookPlace2", .03, .14, 0, .43)]),
 "ui_podium": (1.40, -19, [c(TAMPON, .53, .35, 0, bas=75), c(HALL, .05, 1.2, -7, .0, 200, 4000), c(LAME, .06, 1.2, -17, .02, 500, 5000, .01)]),
 # v2 : trois corps au lieu d'un ; cinq pas de la meme semelle, jamais deux fois le meme de suite
 "corps_1": (.20, -20, [c("impact_impactPunch_medium_002", 0, .2, 0, bas=100), c(CHAIR, .02, .15, -5, bas=250, haut=4000)]),
 "corps_2": (.20, -20, [c("impact_impactPunch_medium_004", 0, .2, 0, bas=100), c(K+"dropLeather", .10, .13, -4, bas=200, haut=3500)]),
 "corps_3": (.20, -20, [c("impact_impactPunch_medium_003", 0, .2, 0, bas=100), c(K+"bookClose", .06, .12, -4, bas=200, haut=3500)]),
 **{f"pas_{i + 1}": (.13, -34, [c(f"rpg_footstep{n}", 0, .16, 0, bas=150, haut=2500)]) for i, n in enumerate(["05", "07", "08", "01", "06"])},
 # un jeu de pas par sol (StepGround) ; pas_1..5 = la pierre. Terre : grain sourd ; herbe : pied doux et brins ; bois : planche creuse ; argile : coup mat et sec ; cire : pied mou qui se decolle
 **{f"pas_terre_{i + 1}": (.17, -34, [c(f"impact_footstep_snow_00{i}", 0, .16, 0, bas=110, haut=1800, fi=.004), c(f"impact_footstep_carpet_00{n}", 0, .1, -4, bas=90, haut=1200)]) for i, n in enumerate([0, 1, 3, 0, 1])},
 **{f"pas_herbe_{i + 1}": (.18, -35, [c(f"impact_footstep_grass_00{i}", 0, .12, -2, bas=140, haut=2500), c(TISSU, a, .13, 0, .01, 500, 5000, .02)]) for i, a in enumerate([.24, .28, .32, .36, .40])},
 **{f"pas_bois_{i + 1}": (.17, -34, [c(f"impact_impactPlank_medium_00{i}", 0, .15, 0, bas=170, haut=2500), c(f"rpg_footstep{n}", 0, .1, -6, bas=300, haut=2500)]) for i, n in enumerate(["05", "07", "08", "06", "09"])},
 **{f"pas_argile_{i + 1}": (.10, -34, [c(f"impact_footstep_concrete_00{i}", 0, .09, 0, bas=220, haut=2500), c(K+"bookPlace1", .04 + .002 * i, .06, -7, bas=500, haut=2500)]) for i in range(5)},
 **{f"pas_cire_{i + 1}": (.22, -34, [c(f"impact_footstep_carpet_00{n}", 0, .12, 0, bas=110, haut=1200), c(COLLE, a, .10, -5, .075, 500, 3000, .02)]) for i, (n, a) in enumerate([(0, 1.95), (1, 2.45), (3, 4.8), (0, 5.2), (1, 11.0)])},
 # preparation de l'epee lourde (0,32 s) : le tissu et le fer qu'on souleve ; depart d'un tir : le bois qui lache, puis l'air
 "levee": (.30, -31, [c(TISSU, .24, .26, 0, bas=200, haut=4000, fi=.06), c(FOURREAU, .06, .24, -5, .02, 300, 3500, .06)]),
 **{f"tir_{i + 1}": (.24, -20, [c(K+"chop", .045, .12, 0, haut=5000), c(475132, a, .2, -1, 0, 200, 2500, .008), c(K+"drawKnife3", .10, .1, -13, 0, 300, 3000, .004)]) for i, a in enumerate([.075, .085, .095])},
 "pret_dash": (.16, -31, [c(TISSU2, .24, .15, 0, bas=250, fi=.012), c(K+"bookPlace3", 0, .1, -3)]),
 "pret_sort": (.20, -31, [c(DEGAINE, .18, .18, 0, bas=400, haut=4000, fi=.008), c(K+"chop", .045, .1, 0)]),
 "refus_combat": (.12, -31, [c(K+"bookPlace1", .04, .10, 0, haut=2000)]),
 "compte": (.20, -25, [c(K+"chop", .045, .12, 0), c(K+"bookPlace2", .03, .14, 0)]),
 "depart": (.55, -20, [c(TAMPON, .53, .3, 0, bas=80), c(DEGAINE, .18, .45, -4, .0, haut=4500, fi=.006), c(AIR, 0, .3, -3, 0, fi=.02)]),
}
def chemin(s): return SK / f"library/kenney/{s}.ogg" if isinstance(s, str) else next((SK / "library/freesound/originals").glob(f"fs{s}.*"))
def fais(n):
    d, cible, lay = SONS[n]; y = np.zeros((2, SR * 2))
    for s, a, dur, db, t, bas, haut, fi in lay:
        x = audio_io.load(chemin(s))[:, int(a * SR):int((a + dur) * SR)]; x = np.repeat(x, 2, 0) if x.shape[0] == 1 else x
        x = filtre(filtre(x, bas), haut, "lowpass", 1)
        e = np.sqrt(np.convolve((x ** 2).mean(0), np.ones(96) / 96, "same")); i = max(0, int(np.argmax(e > e.max() * .12)) - int((fi + .001) * SR)); x = x[:, i:].copy()     # part tout de suite
        k = min(int(fi * SR), x.shape[1] // 3); x[:, :k] *= np.linspace(0, 1, k); k = int(x.shape[1] * .6); x[:, -k:] *= np.linspace(1, 0, k) ** 1.5
        x = np.pad(x, ((0, 0), (0, SR // 2))); x *= 10 ** ((db - 25 - moment(x)) / 20); i = int(t * SR); y[:, i:i + x.shape[1]] += x
    m = y.mean(0); y = .6 * y + .4 * m; y = y[:, :int(d * SR)].copy(); k = int(d * .3 * SR); y[:, -k:] *= np.linspace(1, 0, k)      # peu large : quatre joueurs, un seul ecran
    y = finish(np.pad(y, ((0, 0), (0, SR // 2))), cible)[:, :int(d * SR)]; audio_io.save_wav(JEU / f"{n}.wav", y, SR, "PCM_16")
    e = np.sqrt(np.convolve((y ** 2).mean(0), np.ones(240) / 240, "same")); z = np.pad(y, ((0, 0), (0, SR // 2)))
    return n, {"duree_s": d, "debut_ms": round(int(np.argmax(e > e.max() * .1)) / 48), "pic_ms": round(int(e.argmax()) / 48), "volume_200ms_lufs": round(moment(z), 1), "crete_dbtp": round(float(loudness.true_peak_db(y)), 1), **{k: float(v) for k, v in bands(y).items()}}
if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True)
    for i in (1, 2, 3):                                                 # armes rapides : les memes epees, pic a 40 ms au lieu de 110
        x = audio_io.load(ROOT / f"docs/audio/da/anim/epee_{i}.wav")[:, int(.07 * SR):].copy(); k = int(.012 * SR); x[:, :k] *= np.linspace(0, 1, k); audio_io.save_wav(JEU / f"epee_vite_{i}.wav", x, SR, "PCM_16")
        e = np.sqrt(np.convolve((x ** 2).mean(0), np.ones(480) / 480, "same")); print(f"epee_vite_{i} pic", round(int(e.argmax()) / 48), "ms, volume", round(moment(np.pad(x, ((0, 0), (0, SR // 2)))), 1))
    with ProcessPoolExecutor(8) as ex: mes = dict(ex.map(fais, SONS))
    for n, m in mes.items(): print(f"{n:14}", *m.values())
    (OUT / "mesures.json").write_text(json.dumps(mes, indent=1), encoding="utf8"); use = {}
    man = json.loads((SK / "library/kenney/manifest.json").read_text(encoding="utf8"))
    for n, (_, _, lay) in SONS.items():
        for l in lay: use.setdefault(l[0], []).append(n)
    o = ["# Sources et licences des sons de menus", "", "Que des enregistrements en CC0 1.0 (domaine public), aucune synthèse. Rien ne vient d'un jeu ou d'une œuvre. Fichier écrit par `../src/menus.py`.", "", "| Source | Auteur | Licence | Utilisé dans |", "|---|---|---|---|"]
    for s in sorted(use, key=str):
        q = man[s + ".ogg"] if isinstance(s, str) else FS[str(s)]; assert "publicdomain/zero" in q["license"], s
        o.append(f"| [{q['name'].replace('|', '/')}]({q['url']}) | {q['username']} | CC0 1.0 | {', '.join(dict.fromkeys(use[s]))} |")
    (OUT / "SOURCES.md").write_text("\n".join(o) + "\n", encoding="utf8")
