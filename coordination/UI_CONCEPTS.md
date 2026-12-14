# Concepts d'UI : dispositions et DA (brief du producteur, 2026-12-15)

Cadre : règle 17 de `coordination/PROMPTS.md` (maquettes seulement, aucun code Unity, aucun dev UI). Le client veut **peu d'UI** et choisira une disposition et une DA : deux livrables distincts, deux agents, fichiers disjoints. Ils ne touchent pas `game/`, ne lancent pas Unity (règle 18 sans objet ici) et ne commitent pas. Les maquettes v1 (Salon cosy, Néon arcade, Papier découpé) sont refusées : on ne les reprend pas, sauf les pictos de sorts. Lancement en parallèle, les deux sont indépendants.

Captures : `"/c/Program Files (x86)/Microsoft/Edge/Application/msedge.exe" --headless=new --disable-gpu --hide-scrollbars --window-size=W,H --screenshot=<png> file:///...` ; Edge headless n'ouvre aucune fenêtre visible. Dossier `docs/ux/captures/` à créer s'il manque. L'agent regarde ses PNG (Read) avant de rendre.

## a) Dispositions (agent ui-ux)

```
Rôle : ui-ux. Modèle : sonnet. Effort : medium. Limite : 25 min (au-delà de 15 min : feu vert client à demander par le boss).
Objectif : le client veut peu d'UI et va choisir une disposition ; lui donner des concepts clairs et comparables de HUD de combat, de choix d'augmentations, de vote et de lobby, pour qu'il juge la place de l'information, pas le style.
Lis (et rien d'autre) : coordination/BRIEF.md (grep « HUD », « canapé », « UI » seulement) ; docs/art/BIBLE_DA.md §3 (palette et couleurs joueurs) ; docs/ux/maquettes-ui-v1.html (grep « svg.ic », seulement pour réutiliser les pictos de sorts) ; grep « Augmentation », « Couronne », « vote », « lobby » dans coordination/GDD.md (ciblé, pas de fichier entier).
Livrable : docs/ux/dispositions-v1.html (page unique, un concept par fiche) et un PNG par concept dans docs/ux/captures/dispo-<écran>-<nom>.png (Edge headless, 1920x1080).
 1. HUD de combat à 4 joueurs en vue iso, au moins 10 concepts : vie dans les coins ; au-dessus du perso ; anneau au sol ; diégétique (tenue ou aura qui s'abîme) ; barre unique en bas ; cooldowns autour du perso ; HUD qui n'apparaît qu'aux dégâts ; bandeau de manche ; plus au moins 2 de ton choix (ex. points de vie en pastilles sur le bord de la caméra, couleur du halo seule).
 2. 2 à 3 dispositions pour chacun de ces écrans : choix d'augmentations à 4 joueurs (3 cartes chacun), vote de la Couronne, lobby appuie-pour-rejoindre.
 3. Chaque concept : un schéma net sur une arène iso stylisée (blocs, rampe, 4 persos en silhouettes aux couleurs joueurs de la bible §3, pas de boîtes grises vides), une phrase d'intention, et avantages et inconvénients sur trois critères notés : lisibilité à 3 m sur canapé, part d'écran occupée par l'UI (en %), lisibilité à 4 joueurs. Un tableau récapitulatif en tête de page, avec une recommandation en 3 lignes à la fin.
Contraintes : DA neutre et sobre (fond sombre, un seul filet clair, une sans-serif lisible, la couleur ne vient que des joueurs et des pictos) : on juge la disposition, pas le style. Textes de l'UI en français, grands. Pas de logo ni d'élément copié d'un jeu existant. Aucune dépendance de réseau obligatoire (SVG et CSS inline ; polices système).
Périmètre : fais ce qui est demandé, pas plus. Hors périmètre : DA d'UI (autre agent), code Unity, animations, sons, nouveaux pictos de sorts, game design.
Arrêt : la page et tous les PNG existent, chacun regardé et lisible (texte non coupé, schéma reconnaissable). Si tu bloques ou dépasses la limite : rends ce qui est fait et dis ce qui manque.
Sous-agents : aucun. Rapport : 10 lignes au plus : livré (chemins, nombre de concepts), vérifié, reste.
Si on coupe : d'abord le 3e concept des écrans de choix, puis les 2 concepts de HUD « de ton choix ». Jamais : le schéma sur arène iso, les 3 critères, les 4 écrans.
```

## b) DA d'UI (agent ui-artist)

```
Rôle : ui-artist. Modèle : sonnet. Effort : medium. Limite : 25 min (au-delà de 15 min : feu vert client à demander par le boss).
Objectif : donner au client 4 à 5 pistes de style d'UI à choisir. Deux refus précédents (« trop simpliste », « trop enfantin ») : le rendu doit être riche, adulte et travaillé, pas des aplats ni des pastilles.
Lis (et rien d'autre) : docs/art/BIBLE_DA.md §1, §3, §6 et §8 ; docs/ux/maquettes-ui-v1.html (grep « svg.ic » : réutiliser tels quels les pictos de sorts déjà aimés, copiés dans la nouvelle page) ; coordination/DECISIONS.md (les 4 dernières lignes « DA » seulement).
Livrable : docs/ux/da-ui-v1.html (page unique) et un PNG par piste dans docs/ux/captures/daui-<nom>.png (Edge headless, 1920x1080), plus un daui-comparatif.png (les pistes côte à côte).
 1. 4 à 5 pistes de style, toutes sur le même écran-type pour être comparables : un HUD de 4 joueurs (couleurs de la bible §3), une carte d'augmentation (nom, rareté, texte, picto) et un bouton (repos, sélectionné, désactivé).
 2. Chaque piste suit la bible §6 : fantasy adulte colorée façon Waven, Hades pour les menus ; cadres sculptés, parchemin sombre, filet doré #C9A24A, fond #14131F, grain peint ; titres en serif élégante (Cinzel ou équivalent), corps en sans-serif lisible et gros (lecture à 3 m) ; lueur de la couleur du joueur sur son élément. Les pistes diffèrent vraiment entre elles (matière, ornement, densité, chaleur), pas par un simple changement de teinte.
 3. Richesse : CSS et SVG travaillés : dégradés multiples, filtres SVG (feTurbulence pour le grain, ombres internes, biseaux), ornements de coin et filets en SVG, textures de parchemin, métal ou pierre générées en SVG, lueurs. Rien de plat.
 4. Sous chaque piste : une phrase d'intention, 3 mots-clés de matière, et ses risques (trop chargé, lisibilité à 3 m, enfantin ou simpliste).
Contraintes : aucun logo, personnage, blason, cadre ou élément copié d'un jeu existant (bible §8) : on reprend un ton, pas une forme. Polices Google Fonts autorisées (lien dans la page ; indiquer la police de repli système). Les captures doivent attendre le chargement des polices (ou utiliser une police de repli visible) : vérifier sur le PNG. Pas de code Unity.
Périmètre : fais ce qui est demandé, pas plus. Hors périmètre : dispositions et placement de l'UI (autre agent, la disposition du HUD ici n'est qu'un exemple), icônes de sorts nouvelles, animations, sons, Unity.
Arrêt : la page et tous les PNG existent, chacun regardé : textes lisibles et non coupés, polices chargées, 4 pistes au moins nettement différentes. Si tu bloques ou dépasses la limite : rends ce qui est fait et dis ce qui manque.
Sous-agents : aucun. Rapport : 10 lignes au plus : livré (chemins, nombre de pistes), vérifié, reste.
Si on coupe : d'abord la 5e piste et le comparatif, puis le bouton désactivé. Jamais : la richesse des matières et le respect de la bible §6.
```

## Coût et suite
2 agents neufs Sonnet medium en parallèle, environ 120 000 à 200 000 tokens chacun (HTML et SVG longs, captures regardées), zéro Opus, zéro Unity. Durée 20 à 25 min chacun : feu vert client requis au-delà de 15 min. Alternative moins chère : réduire a) à 6 concepts de HUD et 2 dispositions par écran, et b) à 3 pistes (environ -35 %) ; ou faire a) seul d'abord, la DA ensuite sur la disposition choisie (économise de la place sur les mauvaises dispositions, mais allonge le délai).
Suite : le boss montre les PNG au client, qui choisit une disposition et une DA ; l'une et l'autre sont notées dans `DECISIONS.md`. Seulement ensuite un dev UI peut coder (règle 17).
