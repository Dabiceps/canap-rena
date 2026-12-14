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

## DA d'UI v2 (agent ui-artist, après refus de la v1)

Contexte : le client a refusé les 5 pistes v1 (« beaucoup trop IA, ça se voit, c'est pas clean »). Il veut du minimaliste propre, inspiré de vrais jeux (League of Legends d'abord), sans doré, sans police fantasy, sans fonds de couleur, sans tics d'IA. Les dispositions retenues (DECISIONS.md) sont appliquées. La bible §6 (parchemin, doré, Cinzel) est **caduque** pour l'UI : la v2 la remplace si le client valide.

```
Rôle : ui-artist. Modèle : sonnet. Effort : medium. Outils : WebSearch, WebFetch. Limite : 25 min (au-delà de 15 min : feu vert client à demander par le boss).
Objectif : refaire la DA d'UI en minimaliste propre, à partir de vraies références. La v1 a été refusée : « beaucoup trop IA, ça se voit, c'est pas clean ».
Lis (et rien d'autre) : docs/art/BIBLE_DA.md §3 (palette des 4 joueurs seulement, §6 est caduque) ; docs/art/lookTest/C.png (Read : la vraie capture du jeu, 1920x1080) ; coordination/DECISIONS.md (2 dernières lignes) ; docs/ux/maquettes-ui-v1.html (grep « svg.ic » : pictos de sorts à réutiliser tels quels).

ÉTAPE 1, RECHERCHE (avant tout dessin)
Trouve par WebSearch/WebFetch au moins 20 références réelles d'UI de jeux, chacune avec son URL réelle. N'invente jamais une URL ni une référence : si tu n'as pas pu ouvrir ou voir la page, ne la liste pas. Commence par League of Legends (HUD en jeu, client), puis TFT, Valorant, Overwatch 2, Battlerite, Supervive, Brawl Stars, Hades II, Smash Ultimate, Rocket League, Brawlhalla, TowerFall, Splitgate ; ajoute des archives d'UI (Game UI Database, Interface In Game). Privilégie les jeux d'action à 4 joueurs ou compétitifs, lisibles de loin.
Pour chaque référence, note ce qu'on retient : hiérarchie, typo, espacement, contraste, animation.
Livrable : docs/ux/refs-ui-v2.json, tableau d'objets {jeu, ecran, url, retenu: {hierarchie, typo, espacement, contraste, animation}}.

TICS D'IA INTERDITS (liste à respecter ; tout tic présent dans un PNG = refus)
- doré, filets dorés, tout jaune métallique ;
- serifs à capitales fantasy (Cinzel et consorts), toute police « fantasy » ;
- dégradés et halos lumineux partout, lueurs de couleur ;
- ornements, coins sculptés, vignettes, parchemin, grain décoratif ;
- fonds teintés pleins (panneaux colorés) ;
- glassmorphism (flou, translucide givré) ;
- surcharge de pictos, un picto par élément « pour faire riche » ;
- même arrondi sur tout ; pilules partout ;
- texte en capitales espacées partout ;
- cartes toutes identiques, symétrie décorative sans fonction ;
- ombres portées colorées ;
- textes de remplissage génériques (« Embrasez vos ennemis ») : utiliser des textes courts, concrets, de jeu.
À viser : grille stricte (un pas de base, ex. 8 px, respecté) ; très peu de couleurs : neutres (noir, gris, blanc) plus la couleur du joueur, utilisée seulement pour dire « à qui » ; une seule famille sans-serif de jeu (Google Fonts, repli système indiqué), choisie et justifiée par une référence ; hiérarchie forte (2 à 3 tailles, un poids fort et un faible) ; formes nettes, angles cohérents ; une UI qui se fond dans le jeu (peu de surface, pas de cadres autour de tout) ; qualité de détail : alignements, espacements réguliers, états clairs (repos, sélectionné, désactivé, prêt). Lisible à 3 m sur canapé : texte clé grand.

ÉTAPE 2, 3 à 4 PISTES DE DA
Chaque piste cite explicitement 2 ou 3 références de refs-ui-v2.json (par jeu et écran) et dit quel principe elle en tire. On s'inspire d'un niveau de finition et de principes ; jamais d'un logo, d'un nom, d'une forme ou d'un élément reconnaissable (bible §8). Les pistes diffèrent vraiment (densité, typo, forme des éléments, usage de l'ombre ou du filet), pas par la teinte. Sous chaque piste : une phrase d'intention, la police et pourquoi, les références, les risques.

ÉTAPE 3, MAQUETTES (4 écrans par piste, dispositions retenues par le client)
- hud : fond = docs/art/lookTest/C.png en pleine page (1920x1080, <img>), UI posée par-dessus. Repère les persos en regardant l'image (Read) et place l'UI à leurs positions réelles. Anneau au sol sous chaque perso ET barre au-dessus de chaque perso (les deux). Garde le HUD minimal, aucune boîte autour des persos.
- choix : choix d'augmentations en 4 quarts d'écran (un quart par joueur, sa couleur seulement comme repère), chaque quart avec ses propres augmentations (nom, rareté, effet en une ligne). Fond sombre neutre ou la capture assombrie.
- vote : vote de la Couronne, 4 cartes au centre (un candidat par carte).
- lobby : 4 emplacements en bas (rejoint / en attente / prêt, avec le bouton à appuyer).
Couleurs des joueurs : bible §3 (#D8403A, #2F7FE0, #F2B91E, #2FB58A). Réutiliser les pictos de sorts v1 sans en ajouter.

Livrables
- docs/ux/refs-ui-v2.json ;
- docs/ux/da-ui-v2.html (page unique : sommaire des pistes, puis les écrans de chaque piste) ;
- docs/ux/captures/daui2-<piste>-<ecran>.png (ecran : hud, choix, vote, lobby), capturés avec :
  "/c/Program Files (x86)/Microsoft/Edge/Application/msedge.exe" --headless=new --disable-gpu --hide-scrollbars --virtual-time-budget=8000 --window-size=1920,1080 --screenshot=<png> file:///...
  Une page ou un paramètre par écran et par piste pour que chaque capture soit 1920x1080 (ex. ?piste=a&ecran=hud). Les polices doivent être chargées sur le PNG.

Boucle de contrôle (obligatoire) : ouvre chaque PNG avec Read et pose-toi la question « est-ce que ça fait IA ? » en repassant la liste des tics, puis vérifie alignements, espacements, texte non coupé, lisibilité à 3 m. Corrige et recapture. Au plus 2 boucles de correction par piste.

Contraintes : pas de dossier game/, aucun commit, règle 17 (pas de code UI Unity avant choix du client). Aucun logo, élément ou nom copié d'un jeu. Pas d'animation, de son, ni de nouvelles icônes.
Arrêt : refs-ui-v2.json (20 références ou plus, toutes avec URL ouverte), la page et les 12 à 16 PNG existent, chacun regardé et sans tic de la liste. Si tu bloques ou dépasses la limite : rends ce qui est fait et dis ce qui manque.
Si on coupe : d'abord la 4e piste, puis les références au-delà de 20, puis l'écran lobby des pistes non retenues. Jamais : l'étape recherche, le contrôle « fait IA ? », le fond réel C.png.
Sous-agents : aucun. Rapport : 10 lignes au plus : livré (chemins), pistes et leurs références, vérifié, reste.
```

Coût : 1 agent neuf Sonnet medium, environ 200 000 à 300 000 tokens (recherche web, HTML long, 12 à 16 PNG regardés), zéro Opus, zéro Unity. Durée 20 à 25 min : feu vert client requis (plus de 15 min). Alternative moins chère : 3 pistes et 3 écrans par piste (hud, choix, vote), lobby seulement pour la piste retenue (environ -30 %) ; ou une recherche seule d'abord (refs-ui-v2.json, environ 8 min), validée par le boss, puis les maquettes. Suite : le boss montre les PNG au client ; son choix est noté dans DECISIONS.md ; la bible §6 est alors réécrite. Seulement ensuite un dev UI peut coder (règle 17).
