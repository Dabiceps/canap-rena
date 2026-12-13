# Arène Canapé : Game Design Document (titre de travail)

Version 0.1 (J0, 2026-12-13). Propriétaire : game designer. Source : `docs/design/PITCH.md`.
Ce document est la référence de l'équipe. Toutes les valeurs chiffrées sont des **valeurs de départ** : elles vivent dans des données (ScriptableObjects ou config), jamais en dur, et le QA les fait évoluer.

---

## 1. Vision

### 1.1 Le jeu en une phrase
Un brawler roguelite de canapé pour 1 à 4 joueurs à la manette : des rounds d'une minute dans une arène-diorama vue de biais, une augmentation à choisir entre chaque round, et des builds qui deviennent un feu d'artifice de sorts qui rebondissent, explosent et se répondent.

### 1.2 Le moment qu'on vend
Round 9. Ton sort rebondit sur un pilier, explose, se divise en trois éclats qui laissent des traînées de feu ; ton pote traverse tout ça en clignement électrique et te renvoie un projectile à la batte. Tout le canapé crie. Huit secondes plus tard, on rejoue.

### 1.3 Piliers
| # | Pilier | Ce que ça veut dire concrètement | Test du pilier |
|---|---|---|---|
| P1 | **Manette en main en 10 s** | 1 stick + 3 boutons. Aucune règle à lire avant de jouer. | Un nouveau joueur touche un adversaire avant 10 s. |
| P2 | **Tac tac tac** | Rounds courts, inter-round court, zéro chargement visible, scoreboard de 2 s. | Temps mort entre deux rounds ≤ 12 s (§3.4). |
| P3 | **Des builds qui se voient et se combotent** | Chaque augmentation change ce qu'on **voit** à l'écran, et les augmentations se branchent entre elles par des règles simples (§4.3). | On reconnaît le build d'un joueur à ses effets, sans HUD. |
| P4 | **Le canapé se venge, en rigolant** | L'anti-snowball est un moment de comédie collective, pas une punition. | Le vote fait rire ; le leader n'a pas envie de quitter. |

### 1.4 Public
- Groupes de 2 à 4 amis sur un canapé, un PC branché à la télé, une soirée. Joueurs occasionnels comme joueurs confirmés.
- Session type : 2 à 4 parties de 10 à 18 min.
- Solo (1 joueur) : contre des bots simples (à partir de J3), pour découvrir les augmentations. Le cœur du jeu reste le multi local.
- Plateforme : PC Windows, manettes XInput / DualSense via l'Input System d'Unity. Clavier en secours pour un joueur.

### 1.5 Références et ce qu'on prend à chacune
| Référence | Ce qu'on prend | Ce qu'on ne prend pas |
|---|---|---|
| **Bopl Battle** (référence d'esprit) | Rounds très courts, choix d'un pouvoir entre les rounds, chaos physique drôle, ton léger | Le one-shot systématique (trop frustrant avec des builds longs) |
| **Mode Arena de League of Legends** | Augmentations par paliers argent / or / prismatique, choix parmi 3, reroll, builds absurdes en fin de partie | Les phases d'achat d'objets, la complexité des stats |
| **Archero** | Modificateurs de projectile empilables et lisibles (ricochet, multishot, perçant, rebond) | Le tir automatique à l'arrêt |
| **Super Smash Bros. / Brawlhalla** | Recul qui augmente avec les dégâts subis, éjection hors de l'arène, caméra qui cadre tout le monde, lisibilité des coups | Les inputs complexes, les combos techniques |
| **Hades** | Tags de synergie et « dons duo » : deux augmentations précises débloquent une fusion | La méta-progression longue |
| **Vampire Survivors** | Escalade visuelle : l'écran se remplit d'effets en fin de partie ; évolutions par combinaison | Le jeu sans viser |
| **TowerFall Ascension** | Multi local en arène à écran unique, rounds rapides, lisibilité à 4 | L'archerie de précision |
| **Captain Toad: Treasure Tracker** | Le terrain-diorama vu de biais, compact, lisible, « jouet » | La caméra rotative libre (cf. §6.2) |
| Nuclear Throne et le travail de Vlambeer sur le game feel, *Game Feel* de Swink | Recul, hit-stop, screen shake, retour immédiat de chaque action | — |

---

## 2. Les 3C

### 2.1 Contrôles (le kit de base)
Quatre verbes. Pas de saut (le terrain est en plateaux, on y monte par des rampes).

| Verbe | Manette (Xbox / PlayStation) | Clavier (secours, 1 joueur) | Rôle |
|---|---|---|---|
| **Bouger** | Stick gauche | ZQSD ou WASD (configurable) | Déplacement 8 directions analogique |
| **Frappe** | X / Carré | J ou clic gauche | Coup de mêlée en arc devant soi, gros recul |
| **Sort** | RB / R1 (aussi B / Rond) | K ou clic droit | Projectile de base, le support de la plupart des augmentations |
| **Dash** | A / Croix (aussi LB / L1) | Espace | Esquive courte avec invulnérabilité brève |
| Viser (optionnel) | Stick droit | Souris | Si le stick droit est neutre, on vise dans la direction du mouvement |
| Rejoindre / Prêt | Start / Options | Entrée | Lobby « appuie pour rejoindre » |

Règles du kit :
- **Visée par défaut = direction du personnage**, avec une aide à la visée de 12° vers l'ennemi le plus proche dans un cône. Le stick droit donne une visée libre sans aide : les débutants l'ignorent, les confirmés l'utilisent.
- **Buffer d'input** de 0,12 s sur tous les boutons, **coyote time** de 0,1 s au bord du vide.
- **Aucun bouton supplémentaire** apporté par les augmentations : elles modifient les 4 verbes ou ajoutent des passifs. Le kit reste compréhensible du round 1 au round 15.
- Clavier + souris possible pour un seul joueur. Pas de partage de clavier à deux.

**Écran d'accueil d'une partie** (le seul tuto) : sous chaque perso, 3 pictos 1 s au premier round (X frappe, RB sort, A dash). Objectif P1.

### 2.2 Caméra
- **Une seule caméra partagée** (pas d'écran scindé), perspective à faible FOV (≈ 25 à 30°) pour l'effet diorama, inclinaison ≈ 50° vers le bas, orientation fixe pendant le round (voir §6.2 pour la question rotative).
- **Cadrage automatique** : la caméra suit le barycentre des joueurs vivants et ajuste le zoom pour tous les garder avec une marge de 15 % de l'écran ; zoom borné entre l'arène entière (zoom min) et ≈ 60 % de l'arène (zoom max). Lissage 0,35 s, pas de rotation.
- **Lecture à travers les obstacles** : un bloc qui cache un joueur devient semi-transparent (dither) dans un rayon de 1,5 m autour de lui. Contour de couleur du joueur visible à travers le décor.
- **Screen shake** : jamais sur la rotation, seulement en translation, amplitude max 0,25 m, budget cumulé plafonné (§8.4). Désactivable dans les options.
- **Fin de round** : léger zoom sur le dernier coup + ralenti 0,6 s (temps de présentation uniquement, la simulation est déjà terminée).

### 2.3 Personnage
- Silhouette simple et trapue, lisible à la taille d'un pouce sur une télé : ≈ 0,8 m de large, 1,2 m de haut (le bloc de terrain fait 1 m).
- **Couleur du joueur** sur le corps, l'anneau au sol et tous ses projectiles (§8.2). Un **picto de forme** par joueur (cercle, triangle, carré, losange) dans l'anneau, pour les daltoniens.
- **PV : 100**. Barre segmentée courte au-dessus de la tête (ou arc autour de l'anneau, au choix de l'UX).
- **Recul croissant** à la Smash : multiplicateur de recul subi = 1 + (PV perdus / 100) × 1,2. À 20 PV, on vole presque 2 fois plus loin. On meurt à 0 PV **ou** en tombant de l'arène.
- Un seul personnage au départ (les joueurs se distinguent par la couleur et par leur build). Des skins de couleur ou de forme possibles plus tard, sans effet de jeu.
- Toutes les valeurs de mouvement sont au §9.1.

---

## 3. La boucle

### 3.1 Vue d'ensemble
```
Lobby (appuie pour rejoindre) → Round 1 (tout le monde a le kit de base)
  → Fin de round (ralenti 0,6 s, +1 point au gagnant)
  → [si un joueur est couronné : vote anti-snowball 4 s]
  → Choix d'augmentation en parallèle (8 s max)
  → Décompte 1,5 s → Round suivant … → un joueur atteint le score cible → Podium 6 s → Rejouer / Changer d'arène
```

### 3.2 Round
| Paramètre | Valeur de départ |
|---|---|
| Durée visée | 40 à 70 s (médiane 55 s) |
| Condition de victoire du round | **Dernier en vie.** Mort = 0 PV ou chute dans le vide. |
| Égalité (dernières morts dans la même fenêtre de 0,2 s) | Personne ne marque. Le round compte quand même pour les augmentations. |
| Mort subite | À **50 s**, les blocs du bord de l'arène s'effondrent, une couronne de 1 bloc toutes les **5 s** (annoncée 1,5 s avant par tremblement + lueur). Arrêt à un îlot central de 4 × 4. Plafond pratique ≈ 90 s. |
| Respawn | Aucun pendant le round. Un mort devient **spectateur actif** : il voit sa prochaine offre d'augmentation en avance (prévisualisation, pas de choix), ce qui rend l'attente utile et raccourcit l'inter-round. |
| Spawns | Symétriques, à distance égale du centre, face au centre. |

### 3.3 Partie
- **Victoire de la partie : premier à 5 rounds gagnés** (réglable dans le lobby : 3 / 5 / 7). En 1 contre 1, même règle.
- Durée estimée à 4 joueurs : 11 à 16 rounds × ≈ 65 s (round + inter-round) ≈ **12 à 17 min**. À 2 joueurs : 5 à 9 rounds ≈ 6 à 10 min.
- Chaque joueur reçoit **une augmentation après chaque round**, qu'il ait gagné ou perdu. Les builds grossissent pour tout le monde au même rythme ; c'est la course à la combinaison qui fait la différence.

### 3.4 Entre deux rounds
| Étape | Durée | Détail |
|---|---|---|
| Ralenti + annonce du gagnant | 1,5 s | Le gagnant fait une pose, +1 pip sur son score. Le score de tous s'affiche en surimpression, pas d'écran dédié. |
| Vote anti-snowball (seulement si quelqu'un est couronné) | 4 s | §5. |
| **Choix d'augmentation** | **8 s max**, se termine dès que les 4 ont validé | Les 4 joueurs choisissent **en même temps**, chacun dans son quadrant de l'écran, la manette naviguant sur 3 cartes (stick gauche / croix, A pour valider). À 0 s, choix au hasard parmi les cartes proposées. |
| Décompte et réapparition | 1,5 s | Les persos sont déjà en place pendant le choix (arène visible en fond, floutée), décompte « 3-2-1 » compressé en 1,5 s. |

**Règles de l'offre :**
- 3 cartes par joueur. Le **premier éliminé** du round en voit **4** (consolation).
- **1 reroll par joueur et par partie** (Y / Triangle), plus 1 reroll gagné en éliminant le joueur couronné (§5.6).
- Une carte sur trois au moins est « en synergie » avec un tag que le joueur possède déjà (si possible) : les combos arrivent naturellement.
- Pas de doublon entre les cartes d'une même offre. Une augmentation déjà possédée peut revenir pour monter de niveau (§4.4).

**Objectif chiffré de temps mort total** (de la mort du dernier adversaire au retour du contrôle) :
- **Médiane ≤ 8 s, maximum ≤ 12 s** sans vote ; **maximum ≤ 16 s** avec vote.
- Aucun écran de chargement entre deux rounds sur la même arène. Changement d'arène : uniquement entre deux parties.

### 3.5 Rareté par round (probabilité de chaque carte)
| Rounds | Argent | Or | Prismatique |
|---|---|---|---|
| 1 à 3 | 80 % | 20 % | 0 % |
| 4 à 7 | 50 % | 40 % | 10 % |
| 8 et + | 30 % | 50 % | 20 % |
| **Round 6 : « round prismatique »** | — | — | 1 carte prismatique garantie pour tout le monde |

Moment fort annoncé (bandeau irisé + son dédié) qui fait basculer la partie dans le spectaculaire.

---

## 4. Le système d'augmentations

### 4.1 Paliers de rareté
| Palier | Rôle | Puissance visée | Couleur du cadre de carte |
|---|---|---|---|
| **Argent** | Modificateur simple d'un verbe ou stat | +10 à 20 % de valeur de combat | Argent |
| **Or** | Change la forme d'un verbe (ajoute un comportement) | +20 à 35 % | Or |
| **Prismatique** | Règle qui transforme le build, souvent multiplicatrice | +35 à 60 %, et du spectacle | Irisé animé |
| **Fusion** (spéciale) | Apparaît seulement si on possède les 2 prérequis | Comme un prismatique | Irisé + les icônes des 2 parents |

### 4.2 Familles et tags
Chaque augmentation a une **famille** (le verbe qu'elle touche) et des **tags** (ce qu'elle produit ou déclenche). Les tags pilotent l'offre en synergie et les fusions.

| Tag | Sens |
|---|---|
| `PROJ` | Concerne les projectiles. Tout objet marqué `PROJ` hérite des modificateurs de projectile. |
| `MELEE` | Concerne la frappe |
| `DASH` | Concerne le dash |
| `EXPLO` | Crée une explosion (zone instantanée) |
| `TRAIL` | Laisse une zone au sol qui dure |
| `BOUNCE`, `SPLIT`, `PIERCE`, `SEEK`, `ORBIT` | Comportements de trajectoire |
| `FIRE`, `FROST`, `SHOCK` | Éléments (statuts sur la cible) |
| `TERRAIN` | Crée ou détruit des blocs |
| `SUMMON` | Crée une entité alliée temporaire |
| `DEF`, `STAT` | Survie, stats brutes |
| `KILL` | Se déclenche à l'élimination |

### 4.3 Règles de combo (le moteur des synergies)
1. **Émetteurs et héritage.** Il existe 5 types d'objets offensifs : projectile (P), frappe (M), explosion (E), zone/traînée (Z), invocation (S). Un modificateur s'applique à **tout** objet de son type appartenant au joueur, qu'il vienne du kit ou d'une autre augmentation. Exemple : *Lame d'onde* transforme la frappe en onde marquée `PROJ` : l'onde rebondit si on a *Ricochet*, explose si on a *Charge creuse*.
2. **Génération.** Chaque objet porte une génération g. Le sort de base est g0 ; un objet créé par un autre est g+1. Les effets qui **créent** des objets (éclats, explosions déclenchées, échos, novas) ne s'appliquent que si g ≤ 1. **Profondeur max = 2.** Ça garde les chaînes spectaculaires mais finies (et lisibles, et à 60 fps).
3. **Les éléments se transmettent.** Un statut (feu, givre, foudre) est appliqué par tout dégât du joueur, enfants compris, au taux indiqué. Les enfants g2 appliquent les statuts à 50 % de leur taux.
4. **Réactions élémentaires** (sur une cible portant deux statuts, quel que soit le propriétaire) :
   - Feu + Givre = **Choc thermique** : 10 dégâts, nuage de vapeur, retire les deux statuts.
   - Givre + Foudre = **Éclatement** : la cible gelée lâche 3 éclats de glace (`PROJ`, g+1, 5 dégâts).
   - Feu + Foudre = **Surcharge** : explosion rayon 1,5 m, 10 dégâts (`EXPLO`).
   Les réactions créditent le joueur qui pose le second statut.
5. **Pas d'auto-dégât.** Nos propres explosions, traînées et réactions ne nous blessent pas et ne nous poussent pas. Casu d'abord.
6. **Antispam par cible.** Une même source (zone, orbite, traînée) ne touche une même cible qu'une fois toutes les 0,5 s.
7. **Budget de perf.** Max 60 objets offensifs actifs par joueur ; au-delà, le plus ancien se dissipe (avec son animation de dissipation, jamais de disparition sèche).
8. **Fusions.** Quand un joueur possède les deux parents d'une fusion, celle-ci peut apparaître dans ses offres (25 % par offre, cartes prismatiques). Elle **remplace** les deux parents dans le build (on garde leurs effets, plus le bonus).

### 4.4 Niveaux
- Reprendre une augmentation déjà possédée la fait passer au **niveau 2**, puis **3** (max). La colonne « effet » donne le niveau 1 et le gain par niveau.
- Les prismatiques et les fusions n'ont pas de niveau.

### 4.5 Format de données (pour le dev, détail dans `coordination/INTEGRATION.md`)
Chaque augmentation est un asset : `id`, `nameKey`, `descKey` (table de chaînes), `rarity`, `family`, `tags[]`, `maxLevel`, `values[niveau]` (dictionnaire nom → valeur), `vfxId`, `sfxId`, `iconId`, `fusionParents[]` (optionnel). Les malus anti-snowball (§5.5) utilisent le même format avec `rarity = Malus`.

### 4.6 Liste de départ (38 augmentations)
Légende rareté : A = argent, O = or, P = prismatique. « /niv » = gain par niveau supplémentaire.
Colonne J1 : ✔ = dans le prototype J1 (10 augmentations).

#### Projectile (le sort)
| id | Nom | R | Effet chiffré | Tags | Besoin VFX (une ligne) | J1 |
|---|---|---|---|---|---|---|
| AUG_PROJ_BOUNCE | Ricochet | A | Le projectile rebondit 2 fois sur les blocs et bords (+1 /niv), −10 % dégâts par rebond | PROJ, BOUNCE | Étincelle + flash à chaque rebond, la traînée change d'angle net | ✔ |
| AUG_PROJ_EXPLODE | Charge creuse | O | Explosion à l'impact ou en fin de portée : rayon 1,5 m (+0,3 /niv), 8 dégâts (+3 /niv) | PROJ, EXPLO | Boule de lumière de la couleur du joueur, onde au sol, fumée courte | ✔ |
| AUG_PROJ_TRAIL | Comète | A | Le projectile laisse une traînée au sol 2 s, 6 dégâts/s (+2 /niv) | PROJ, TRAIL | Ruban lumineux au sol qui s'amincit et s'éteint en braises | ✔ |
| AUG_PROJ_SPLIT | Fourche | O | À l'impact, se divise en 3 éclats (+1 /niv) à 40 % des dégâts, éventail de 60° | PROJ, SPLIT | Éclatement en étoile, 3 mini-projectiles avec micro-traînées | ✔ |
| AUG_PROJ_MULTI | Salve | O | +2 projectiles en éventail de 15°, chacun à 70 % des dégâts (+1 projectile /niv) | PROJ | Muzzle flash élargi, éventail lisible | ✔ |
| AUG_PROJ_PIERCE | Perforant | A | Traverse 1 cible (+1 /niv), +10 % de vitesse | PROJ, PIERCE | Projectile étiré en aiguille, anneau de choc à chaque traversée | |
| AUG_PROJ_SEEK | Tête chercheuse | O | S'oriente vers l'ennemi le plus proche dans un cône de 60°, rotation 120°/s (+60 /niv) | PROJ, SEEK | Traînée sinueuse, petit « œil » lumineux en tête | |
| AUG_PROJ_BIG | Gros calibre | A | Taille ×1,5, dégâts +25 % (+15 % /niv), vitesse −20 % | PROJ | Projectile plus gros et plus lent, ombre portée au sol, impact plus lourd | |
| AUG_PROJ_BOOMERANG | Boomerang | O | En fin de portée, revient vers le lanceur et peut toucher à nouveau (dégâts au retour 70 %) | PROJ | Rotation visible du projectile, traînée en arc de retour | |
| AUG_PROJ_ORBIT | Satellites | O | 2 orbes (+1 /niv) tournent autour du joueur (rayon 1,5 m), 6 dégâts au contact, comptent comme `PROJ` mais ne se déplacent pas en ligne | ORBIT, PROJ | Orbes lumineux avec traînée circulaire, cercle discret au sol | |

#### Frappe
| id | Nom | R | Effet chiffré | Tags | Besoin VFX | J1 |
|---|---|---|---|---|---|---|
| AUG_MELEE_WAVE | Lame d'onde | O | La frappe projette une onde de 5 m à 50 % des dégâts (+15 % /niv). L'onde est un `PROJ` | MELEE, PROJ | Croissant lumineux qui part de l'arc de la frappe | ✔ |
| AUG_MELEE_ARC | Grand arc | A | Arc 120° → 200°, portée +30 % (+15 % /niv) | MELEE | Traînée d'arme plus large et plus longue | |
| AUG_MELEE_BAT | Batte | A | Recul de la frappe ×1,6 (+0,3 /niv) | MELEE | Impact « home run » : étoile, lignes de vitesse sur la cible | ✔ |
| AUG_MELEE_THIRD | Troisième temps | O | La 3e frappe d'un enchaînement (< 0,8 s entre frappes) crée une onde de choc rayon 2 m, 10 dégâts | MELEE, EXPLO | Anneau d'onde au sol + soulèvement de poussière, 3e coup plus large | |
| AUG_MELEE_REFLECT | Renvoi | O | La frappe renvoie les projectiles ennemis, qui deviennent les vôtres (couleur et modificateurs `PROJ` compris) | MELEE, PROJ | Flash de parade, le projectile change de couleur en vol | |

#### Dash
| id | Nom | R | Effet chiffré | Tags | Besoin VFX | J1 |
|---|---|---|---|---|---|---|
| AUG_DASH_TRAIL | Sillage | A | Le dash laisse une traînée 2,5 s, 8 dégâts/s (+3 /niv) | DASH, TRAIL | Bande de lumière au sol sur le trajet | ✔ |
| AUG_DASH_IMPACT | Atterrissage | O | Explosion rayon 2 m, 10 dégâts (+4 /niv) à la fin du dash | DASH, EXPLO | Onde de choc + cratère décalque bref | |
| AUG_DASH_DOUBLE | Double dash | A | 2 charges de dash (+1 /niv), recharge par charge | DASH | Pips de charge sur l'anneau, images rémanentes | |
| AUG_DASH_DECOY | Leurre | O | Laisse un clone 2 s qui tire 1 sort de base (hérite `PROJ`) vers l'ennemi le plus proche | DASH, SUMMON, PROJ | Clone translucide de la couleur du joueur, s'éteint en pixels | |
| AUG_DASH_BLINK | Clignement | O | Le dash devient une téléportation de 5 m, traverse les blocs (pas le vide) | DASH | Disparition en éclat, ligne pointillée, réapparition en implosion | |
| AUG_DASH_GUARD | Garde | A | Invulnérabilité du dash +0,1 s, bouclier de 15 PV 2 s après le dash (+5 /niv) | DASH, DEF | Bulle brève de la couleur du joueur | |
| AUG_DASH_MINE | Mineur | A | Le dash dépose une mine (armement 0,8 s, rayon 1,5 m, 15 dégâts). Max 3 mines | DASH, EXPLO | Mine clignotante couleur joueur, explosion sèche | |

#### Éléments
| id | Nom | R | Effet chiffré | Tags | Besoin VFX | J1 |
|---|---|---|---|---|---|---|
| AUG_ELEM_FIRE | Brasier | A | Tous vos dégâts appliquent Brûlure : 3 dégâts/s pendant 3 s (+1 /niv) | FIRE | Flammèches sur la cible, braises sur vos projectiles | ✔ |
| AUG_ELEM_FROST | Givre | A | Chaque coup : −12 % de vitesse 2 s, cumul ×3 ; à 3 cumuls, gel 0,8 s | FROST | Cristaux qui couvrent la cible par paliers, bloc de glace au gel | ✔ |
| AUG_ELEM_SHOCK | Arc électrique | A | 25 % de chance (+10 /niv) qu'un coup saute sur 2 cibles proches (4 m), 5 dégâts | SHOCK | Éclair en zigzag entre les cibles, flash bref | |
| AUG_ELEM_CATALYST | Catalyseur | O | Vos réactions élémentaires font +50 % de dégâts et +30 % de rayon | FIRE, FROST, SHOCK | Réactions plus grosses, anneau irisé autour du joueur | |

#### Terrain
| id | Nom | R | Effet chiffré | Tags | Besoin VFX | J1 |
|---|---|---|---|---|---|---|
| AUG_TERRAIN_PILLAR | Rempart | O | Le sort crée un pilier de 1 bloc à l'impact au sol (max 3, durée 6 s). Les piliers bloquent les tirs et font rebondir `BOUNCE` | PROJ, TERRAIN | Bloc qui jaillit du sol avec poussière, s'effrite à la fin | |
| AUG_TERRAIN_DRILL | Foreuse | O | Vos explosions détruisent les blocs destructibles dans leur rayon | EXPLO, TERRAIN | Blocs qui éclatent en débris physiques, poussière | |
| AUG_TERRAIN_ICEBRIDGE | Pont de glace | A | Dasher au-dessus du vide crée des dalles de glace 4 s (sur lesquelles on glisse) | DASH, TERRAIN, FROST | Dalles qui se cristallisent sous les pieds puis fondent | |

#### Survie et stats
| id | Nom | R | Effet chiffré | Tags | Besoin VFX | J1 |
|---|---|---|---|---|---|---|
| AUG_DEF_HEART | Gros cœur | A | +25 PV max (+15 /niv), taille +8 % | DEF, STAT | Perso légèrement plus gros, pulsation au spawn | |
| AUG_DEF_VAMP | Vampire | O | Soigne 12 % des dégâts infligés (+5 /niv) | DEF | Fines particules qui volent de la cible vers le joueur | |
| AUG_DEF_THORNS | Hérisson | A | Renvoie 30 % des dégâts de mêlée subis et repousse l'attaquant | DEF, MELEE | Piquants lumineux qui sortent du perso quand on le frappe | |
| AUG_STAT_TURBO | Turbo | A | +12 % de vitesse de déplacement (+6 /niv) | STAT | Lignes de vitesse et images rémanentes légères | |
| AUG_KILL_FIREWORK | Feu d'artifice | O | À chaque élimination, la victime explose en 8 projectiles de base (`PROJ`, g1) | KILL, PROJ, EXPLO | Gerbe de feu d'artifice couleur du tueur | |

#### Prismatiques
| id | Nom | R | Effet chiffré | Tags | Besoin VFX | J1 |
|---|---|---|---|---|---|---|
| AUG_PRISM_ECHO | Écho | P | Chaque sort se relance une seconde fois 0,35 s après, à 60 % des dégâts (g1) | PROJ | Double fantôme du projectile, décalé et plus transparent | |
| AUG_PRISM_CHAIN | Réaction en chaîne | P | Chaque explosion en déclenche une seconde à 2 m dans une direction aléatoire (rayon −40 %, g+1) | EXPLO | Chapelet d'explosions décalées, crescendo sonore | |
| AUG_PRISM_TITAN | Titan | P | Taille ×1,4, PV +50, recul subi −40 %, chaque pas fait trembler (pas de dégâts), vitesse −12 % | DEF, STAT | Perso géant, empreintes, petites ondes au sol | |
| AUG_PRISM_NOVA | Œil du cyclone | P | Toutes les 4 s, émet une nova de 8 sorts de base autour de soi (`PROJ`, g1) | PROJ | Anneau de charge qui se remplit, éclatement circulaire | |

#### Fusions (en plus des 38, cartes spéciales)
| id | Nom | Parents | Effet | Besoin VFX |
|---|---|---|---|---|
| FUS_PINBALL | Flipper | Ricochet + Charge creuse | Chaque rebond déclenche une explosion à 60 % ; rebonds +1 | Flash + mini-explosion à chaque rebond, « ding » de flipper |
| FUS_INFERNO | Comète de feu | Comète + Brasier | Traînées en flammes, brûlure ×2 dans les traînées | Sol en feu vivant, flammes hautes |
| FUS_THUNDERSTEP | Pas de foudre | Clignement + Arc électrique | Le trajet du clignement est un éclair : 12 dégâts à tout ce qu'il traverse | Éclair épais entre départ et arrivée, écran qui flashe 1 frame |
| FUS_GLACIER | Glacier | Rempart + Givre | Les piliers sont en glace et gèlent au contact (0,8 s) ; ils éclatent en 3 éclats à la fin | Piliers cristallins, éclatement en éclats |

---

## 5. Anti-snowball : « La Couronne »

### 5.1 Principe
Un joueur qui gagne trop d'affilée est **couronné**. Avant le choix d'augmentation suivant, les autres votent pour lui **retirer une augmentation** ou lui **imposer un malus**. Le ton : une farce entre potes, avec annonce, roulements de tambour et réaction du perso.

### 5.2 Seuil
| Joueurs | Couronné après | Remarque |
|---|---|---|
| 4 ou 3 | **2 rounds gagnés d'affilée** | À 4, gagner 2 fois de suite sans aide est déjà fort (25 % au hasard par round) |
| 2 | **3 rounds gagnés d'affilée** | En duel, 2 d'affilée est trop fréquent (50 %) |
| Garde-fou | Pas de couronne avant le round 3 | Laisse les builds démarrer |

- La couronne reste tant qu'il continue de gagner : **un nouveau vote après chaque victoire supplémentaire**.
- Elle disparaît dès qu'il perd un round.
- Un joueur qui atteint le score cible gagne la partie, couronne ou pas : la couronne n'empêche jamais de finir.

### 5.3 Déroulé du vote (4 s, en parallèle pour tous les votants)
1. Bandeau « [Couleur] est couronné ! » (0,5 s, compris dans les 4 s).
2. Chaque votant voit **4 cartes** identiques pour tous : **2 augmentations du couronné** (tirées parmi ses augmentations or et prismatiques en priorité, sinon argent) et **2 malus** tirés au hasard dans la liste §5.5.
3. Le votant déplace son curseur (sa couleur) au stick ou à la croix et valide avec A. Il peut changer d'avis jusqu'à la fin du chrono. Les curseurs de tous sont visibles : on voit les alliances se former, c'est le but.
4. À 0 s : la carte qui a le plus de votes s'applique.

Le couronné ne vote pas. Il commence son propre choix d'augmentation pendant le vote (il dispose donc de 12 s au lieu de 8, sans rallonger le temps mort).

### 5.4 Égalités et cas limites
- **Égalité** : « la roue » : les cartes à égalité tournent 1 s comme une machine à sous et une seule s'arrête. Fait partie du spectacle, pas de règle à expliquer.
- **Aucun vote** (tout le monde s'abstient) : tirage au hasard parmi les 4 cartes, même animation.
- **Un seul votant** (partie à 2) : il décide seul.
- **Le couronné n'a aucune augmentation retirable** : les 4 cartes sont des malus.
- **Fusion retirée** : on retire la fusion et on lui rend **un** des deux parents (au hasard).
- **Bots** (solo, J3) : votent au hasard pondéré vers les malus.

### 5.5 Malus (10, drôles et lisibles)
Durée : **jusqu'à ce qu'il perde un round, 2 rounds max**. Un malus actif se voit sur le perso (règle P3).

| id | Nom | Effet chiffré | Signal visuel |
|---|---|---|---|
| MAL_HOTPOTATO | Patate chaude | Porte une bombe qui explose après 15 s (40 dégâts à lui) sauf s'il la refile d'une frappe ; celui qui la reçoit a 5 s pour la rendre | Bombe sur la tête, mèche qui fume, bip qui accélère |
| MAL_SOAP | Pieds savonnés | Accélération et freinage ×0,3 : il glisse | Bulles sous les pieds, traces mousseuses |
| MAL_BIGHEAD | Grosse tête | Tête ×2 : hitbox +40 % | Tête gonflée, ressort quand il bouge |
| MAL_HICCUP | Hoquet | Un dash involontaire dans sa direction toutes les 5 s (annoncé 0,5 s avant) | Bulle « hic ! », petit sursaut |
| MAL_BALLOON | Ballon | Recul subi ×1,6 | Ballon attaché au dos, il flotte un peu |
| MAL_MAGNET | Aimant | Les projectiles ennemis à moins de 4 m dévient vers lui (40°/s) | Fer à cheval rouge au-dessus de lui, lignes de champ |
| MAL_FOAM | Munitions en mousse | Ses sorts font −40 % de dégâts mais repoussent 2× plus | Projectiles en mousse rose qui font « pouic » |
| MAL_WOBBLY | Tir capricieux | 1 sort sur 3 part avec un écart aléatoire de ±45° | Canon qui tremble, sort qui zigzague au départ |
| MAL_GLASS | Verre | PV max −30 % | Corps translucide, fissures qui apparaissent avec les dégâts |
| MAL_TIN_CANS | Casseroles | −10 % de vitesse, il laisse des confettis et fait du bruit à chaque pas (on le repère partout) | Casseroles qui traînent, confettis |

### 5.6 Prime
Celui qui **élimine le couronné** gagne **1 reroll** et voit **+1 carte** à sa prochaine offre. Annonce « Prime ! ». Ça donne aux autres une raison de s'allier contre le leader en jeu, pas seulement au vote.

### 5.7 Autres freins doux (déjà dans la boucle)
- Tout le monde reçoit une augmentation par round (le perdant n'est pas privé).
- Le premier éliminé voit 4 cartes (§3.4).
- Le recul croissant rend un joueur blessé fragile, quel que soit son build.

---

## 6. Questions ouvertes du pitch

### 6.1 Tech de la map : voxel ou tilemap de cubes / hexagones
| Option | Description | Avantages | Inconvénients | Coût équipe (Unity 6 URP) |
|---|---|---|---|---|
| A. Voxel fin | Voxels de 0,25 m ou moins, destruction au voxel, maillage dynamique | Destruction très fine et spectaculaire, terrain sculptable | Maillage et collisions à régénérer en continu ; lisibilité réduite (terrain irrégulier) ; style « Minecraft » qui contredit le diorama propre ; IA et spawns plus durs | **Élevé** : 2 à 3 semaines de dev pour un système solide (chunks, greedy meshing, collisions, jobs/Burst), risques de perf avec 4 joueurs et beaucoup d'explosions |
| **B. Grille 3D de blocs de 1 m** (« voxel gros grain », esprit Captain Toad) | Chaque case (x, y, z) contient un type de bloc : vide, plein, destructible, glace, rampe, vide mortel… Maillage par chunk généré depuis les données, blocs préfabriqués par l'artiste 3D | Lisible (un bloc = 1 m = une unité de jeu) ; destruction et création au bloc près (piliers, ponts de glace, foreuse) ; les arènes sont des **données** éditables par le level designer ; parfait pour l'iso et le diorama | Destruction moins « fine » : on la vend par des VFX de débris ; les formes organiques demandent des blocs spéciaux (rampes, demi-blocs) | **Faible à moyen** : 3 à 5 jours dev pour grille + maillage + destruction + collisions, éditeur simple compris |
| C. Grille d'hexagones | Même principe en hexagones | Look de jeu de plateau, 6 directions de recul agréables | Mal adapté aux rampes et aux murs ; caméra iso pensée pour des cubes ; outils Unity (Tilemap 3D, ProBuilder) moins directs ; pas d'apport réel en jeu temps réel | **Moyen** : +30 à 50 % par rapport à B |

**Recommandation : B, grille 3D de blocs de 1 m.** C'est un voxel à grosse maille : on garde la promesse « des augmentations qui créent et détruisent du terrain », pour une fraction du coût et avec une lisibilité bien meilleure. Les blocs destructibles sont un **type de bloc** dans les données ; la destruction remplace le bloc par du vide et lance un VFX de débris (morceaux physiques cosmétiques qui disparaissent en 1,5 s, sans collision de jeu). Possible plus tard : demi-blocs (0,5 m) pour enrichir le relief sans changer de système.

### 6.2 Caméra fixe ou rotative
| Option | Avantages | Inconvénients | Coût |
|---|---|---|---|
| **A. Fixe pendant le round, cadrage automatique** | Le stick « haut » veut toujours dire la même chose pour les 4 joueurs ; lisibilité maximale ; level design maîtrisé (on sait ce qui est caché) | Certains recoins cachés par le relief (réglé par la transparence §2.2) | Faible |
| B. Rotative par un joueur (ou par tous) | Exploration du diorama | En écran partagé à 4, celui qui tourne désoriente les 3 autres ; les contrôles relatifs à la caméra changent en plein combat ; conflit de contrôle | Moyen, et coût de design élevé (qui contrôle ?) |
| C. Rotation automatique lente pendant le round | Joli, met en valeur le diorama | Désoriente les contrôles en permanence ; nausée sur télé | Faible en tech, fort en lisibilité |
| D. **Fixe en round + rotation de 90° entre deux rounds** (option) | Montre le diorama sous un autre angle à chaque round, renouvelle la lecture de l'arène, aucun impact en combat | Le joueur doit relire l'arène à chaque round (léger) ; demande des arènes lisibles sous 4 angles | Faible (une animation de transition pendant le choix d'augmentation) |

**Recommandation : A, avec D en option à tester au J2.** Caméra fixe en round, orientation choisie par arène ; la rotation de 90° se fait pendant l'écran d'augmentations (temps déjà mort, donc gratuit) et peut être coupée dans le lobby. Pas de caméra contrôlée par les joueurs.

### 6.3 Événements aléatoires
**Recommandation : oui, mais rares, annoncés et désactivables ; pas avant J3.** Un événement maximum par round, 50 % de chance, déclenché entre 20 et 35 s, toujours **télégraphié 2 s** à l'avance (signal visuel au sol + son). Ils ne doivent jamais tuer seuls un joueur attentif, et ne se cumulent pas avec la mort subite (aucun événement après 45 s).
Avantages : variété, moments drôles, casse les positions statiques. Inconvénients : brouille la lecture du skill, ajoute du bruit visuel à des builds déjà chargés. Coût : ≈ 1 jour dev par événement (données + logique) + VFX/SFX ; le level designer choisit quels événements chaque arène autorise.

| id | Nom | Effet | Durée |
|---|---|---|---|
| EVT_METEORS | Pluie de météores | 8 impacts annoncés par des cercles au sol (1,5 s), rayon 1,5 m, 20 dégâts, détruisent les blocs destructibles | 6 s |
| EVT_GOLDEN_CHICKEN | Poulet doré | Un poulet traverse l'arène ; le frapper donne 1 reroll et +1 carte à la prochaine offre | Jusqu'à capture ou 8 s |
| EVT_WIND | Rafale | Vent latéral (direction affichée) qui pousse joueurs et projectiles de 3 m/s | 5 s |
| EVT_RISING_BLOCKS | Le sol respire | Une rangée de blocs monte d'un niveau puis redescend, coupe l'arène en deux | 6 s |
| EVT_SURGE | Surcharge | Tous les sorts de tous les joueurs ont l'effet de *Charge creuse* | 8 s |
| EVT_BLACKOUT | Coupure | Lumières baissées, seuls joueurs et sorts brillent (montre le juice !) | 6 s |

### 6.4 Moteur
| Option | Avantages | Inconvénients | Coût |
|---|---|---|---|
| **Unity 6 URP** (installé, 6000.3.11f1) | Maîtrisé par l'équipe ; Input System avec multi-manettes et `PlayerInputManager` (lobby « appuie pour rejoindre » quasi gratuit) ; VFX Graph et Shader Graph pour le juice ; Jobs/Burst si la grille grossit ; build Windows simple | Licence et politique tarifaire à surveiller (pas bloquant pour ce projet) ; VFX Graph demande un GPU compatible compute (tout PC récent) | **Le plus faible** : zéro montée en compétence |
| Godot 4 | Léger, open source, itération rapide | Équipe non formée ; écosystème VFX moins riche ; perfs particules en dessous de VFX Graph | Moyen à élevé (réapprentissage) |
| Unreal 5 | Niagara très puissant, rendu haut de gamme | Lourd pour un jeu minimaliste de canapé ; C++/Blueprints non maîtrisés ; temps de build et d'itération | Élevé |

**Recommandation : Unity 6 URP.** Le juice repose sur VFX Graph + Shader Graph + post-process URP (bloom, couleur), tout est déjà disponible et connu. Architecture imposée par le brief : simulation séparée de la présentation, inputs abstraits en commandes, toutes les valeurs en données.

---

## 7. Arènes

### 7.1 Principes de level design pour la vue iso
1. **Taille** : 14 × 14 à 18 × 18 blocs de surface jouable pour 4 joueurs ; 10 × 10 à 12 × 12 pour 2 (l'arène peut se réduire par données). Un joueur traverse l'arène en ≈ 3 s.
2. **Hauteur** : 3 niveaux max (0, 1, 2). Tout bloc de niveau 2 est placé **côté fond** de la caméra ou il cache un joueur ; règle : aucune zone jouable cachée à plus de 30 % sans transparence.
3. **Bords** : au moins 50 % du périmètre donne sur le vide (le ring-out est la mort la plus drôle). Le reste : murs bas (1 bloc) qui font rebondir les projectiles.
4. **Couverts** : 4 à 8 couverts de 1 à 2 blocs, dont au moins la moitié destructibles. Aucun couloir de plus de 2 blocs de large sans sortie (pas de piège à campeur).
5. **Spawns** : symétrie par rotation de 90° (4 joueurs) ou centrale (2 joueurs). Aucun spawn en ligne de tir directe d'un autre au départ.
6. **Rampes** : passage d'un niveau à l'autre par rampes de 1 bloc ; jamais plus de 3 s pour atteindre n'importe quel point.
7. **Lisibilité du sol** : le sol jouable est calme (peu de détails, contraste bas) pour que les sorts colorés ressortent ; le vide est clairement sombre ou lointain.
8. **Mort subite** : l'arène définit l'ordre d'effondrement (anneaux de l'extérieur vers un îlot 4 × 4 central).
9. **Données** : chaque arène est un fichier de données (grille, types de blocs, spawns, événements autorisés, orientation de caméra). Propriétaire : level designer.

### 7.2 Concepts d'arènes
| Arène | Concept | Particularité de jeu | Destruction | Pour |
|---|---|---|---|---|
| **L'Îlot** (J1) | Plateau carré 14 × 14 de niveau 0, un petit tertre central de niveau 1, 4 couverts | Arène de référence : tout le kit s'y lit | 4 couverts destructibles | Prototype, tuning |
| **Les Quatre Ponts** | 4 îlots aux coins reliés par des ponts de 2 blocs à un îlot central | Ponts = zones de ring-out ; *Pont de glace* et *Clignement* brillent ici | Ponts partiellement destructibles | Jeu de positionnement et de recul |
| **La Forge** | Arène en U autour d'un bassin de lave (vide mortel) ; murs de briques destructibles au centre | Le terrain change beaucoup au fil du round ; les builds `TERRAIN` dominent | Forte | Builds explosifs |
| **Les Étages** | Deux niveaux superposés avec trous dans le sol supérieur ; on tombe d'un étage à l'autre (sans mourir) | Verticalité, embuscades par le haut ; exige une transparence irréprochable | Moyenne (planchers) | Arène avancée (J3+) |

---

## 8. Direction du juice

La DA (style, palette, formes) sera choisie par le client parmi les pistes du concept artiste. Ce chapitre fixe **les règles de lisibilité et de ressenti** que toute DA devra respecter.

### 8.1 Lisibilité à 4 joueurs
1. **Hiérarchie de luminosité** : sorts offensifs > joueurs > décor. Le décor est la couche la moins saturée et la moins lumineuse de l'image.
2. **Ce qui fait mal brille ; ce qui ne fait pas mal ne brille pas.** Les effets cosmétiques (traînée de vitesse, confettis) restent mats.
3. **Le sol dit le danger** : toute zone de dégâts au sol (traînée, explosion à venir, météore) a un contour net et un remplissage pulsé.
4. **Forme avant couleur** : chaque famille a une forme lisible en silhouette (projectile = point + traînée, onde = croissant, explosion = anneau, zone = tache au contour net, éclair = zigzag).
5. **Densité** : quand l'écran se remplit, les effets de génération 2 sont plus petits et plus transparents (60 % d'opacité) que ceux de génération 0.

### 8.2 Couleur par joueur
- 4 couleurs de joueur à forte distance de teinte et de luminosité, testées en daltonisme (protanopie, deutéranopie) ; proposition de départ à valider par le concept artiste : **orange, bleu, jaune citron, magenta**. Doublées par les pictos de forme (§2.3).
- **La couleur du joueur = le cœur de ses sorts** (noyau du projectile, anneau d'explosion, bord des zones).
- **L'élément = les particules secondaires et la forme**, pas la teinte principale : feu = flammèches qui montent, givre = cristaux anguleux, foudre = zigzags blancs. Ainsi un sort de feu du joueur bleu reste « bleu avec des flammèches », jamais confondu avec le joueur orange.
- Couleurs réservées au système (jamais utilisées par un joueur) : rouge vif = danger du terrain (mort subite, météores), blanc pur = flash d'impact.

### 8.3 Ce que chaque sort doit montrer
| Phase | Durée de départ | Ce qu'on voit / entend | Règle |
|---|---|---|---|
| **Anticipation** | 0 à 0,1 s (sort), 0,08 s (frappe), 1,5 à 2 s (danger de terrain) | Lueur au point de départ, petite compression du perso, son de charge | Les actions des joueurs sont **quasi instantanées** (réactivité d'abord) ; les dangers du système sont **longuement annoncés** |
| **Action / trajet** | Durée de vie du projectile | Noyau lumineux + traînée qui montre la direction | On doit pouvoir lire la direction sur une image fixe |
| **Impact** | 1 à 3 frames de flash, hit-stop 50 à 90 ms **local aux deux persos concernés** | Flash blanc sur la cible, éclats, chiffre de dégâts optionnel, son sec | Plus le coup est fort, plus le hit-stop et le shake sont longs, dans les plafonds §8.4 |
| **Dissipation** | 0,2 à 0,6 s | L'effet s'éteint (braises, fumée, cristaux qui fondent), sans hitbox | Jamais de disparition sèche ; la dissipation n'a **jamais** de dégâts |

### 8.4 Plafonds de juice (pour que 4 builds fous restent jouables)
- Hit-stop local : max 90 ms par coup, jamais global (le temps global ne bouge qu'au ralenti de fin de round).
- Screen shake : budget cumulé max 0,25 m d'amplitude, décroissance 0,2 s ; les explosions de génération 2 ne secouent pas l'écran.
- Flash plein écran : interdit (sauf fusion *Pas de foudre*, 1 frame, atténué).
- Bloom : réglé pour que 20 explosions simultanées ne saturent pas l'image en blanc (test QA §9.3).

### 8.5 Son
- Chaque verbe a un son court et sec, reconnaissable les yeux fermés (frappe, sort, dash).
- Chaque modificateur ajoute une **couche** au son de base plutôt qu'un son à part (ricochet = « ting » sur le rebond, feu = crépitement) : le build s'entend.
- **Variation de hauteur** de ±5 % aléatoire pour éviter la répétition ; chaînes d'explosions en hauteur montante (crescendo).
- **Limite de voix** : max 6 instances du même son simultané, priorité aux impacts sur joueurs > lancers > ambiance.
- Musique : boucle de round qui monte d'une couche à la mort subite ; jingle court de fin de round (≤ 1,5 s) ; musique calme pendant les choix.
- Le jeu doit être **jouable son coupé** (les tests QA le sont) : aucune info importante uniquement sonore.

---

## 9. Tuning et critères de fun

### 9.1 Valeurs de départ
| Domaine | Paramètre | Valeur |
|---|---|---|
| Déplacement | Vitesse max | 6 m/s |
| | Temps pour atteindre la vitesse max / pour s'arrêter | 0,08 s / 0,06 s |
| | Rotation du perso | Instantanée vers la direction du stick (lissage visuel 0,05 s) |
| | Zone morte du stick | 0,2 |
| Frappe | Dégâts | 12 |
| | Arc / portée | 120° / 1,6 m |
| | Startup / actif / récupération | 0,06 s / 0,10 s / 0,20 s |
| | Recul de base | 7 m/s |
| | Ralentissement pendant la frappe | −50 % de vitesse |
| Sort | Dégâts | 15 |
| | Vitesse / portée | 14 m/s / 10 m |
| | Temps de recharge | 0,7 s |
| | Rayon de collision | 0,25 m |
| | Recul | 3 m/s |
| Dash | Distance / durée | 4 m / 0,15 s |
| | Invulnérabilité | 0,12 s (début du dash) |
| | Temps de recharge | 1,2 s |
| Personnage | PV | 100 |
| | Facteur de recul croissant | 1 + (PV perdus / 100) × 1,2 |
| | Aide à la visée | Cône 12° |
| Buffers | Input buffer / coyote time | 0,12 s / 0,1 s |
| Round | Début de mort subite | 50 s |
| | Effondrement | 1 anneau / 5 s, annoncé 1,5 s avant |
| | Score cible | 5 (réglable 3/5/7) |
| Inter-round | Annonce / vote / choix / décompte | 1,5 s / 4 s / 8 s max / 1,5 s |
| Couronne | Seuil 3-4 joueurs / 2 joueurs | 2 / 3 victoires d'affilée |
| | Durée des malus | Jusqu'à une défaite, 2 rounds max |
| Combos | Profondeur de génération max | 2 |
| | Objets offensifs max par joueur | 60 |
| | Fréquence max d'une source sur une cible | 1 coup / 0,5 s |
| Feel | Hit-stop local | 50 ms (sort), 70 ms (frappe), 90 ms (kill) |
| | Screen shake max | 0,25 m |
| Perf | Cible | 60 fps à 4 joueurs en round 15, 1080p, GPU milieu de gamme |

Temps pour tuer à titre indicatif (kit de base, sans augmentation) : 7 sorts ou 9 frappes ; en pratique, la plupart des morts viendront du recul et du vide à partir de 40 PV perdus.

### 9.2 Critères de fun mesurables par le QA
Le dev expose un journal de partie (CSV ou JSON) : durée de chaque round, temps mort inter-round, cause de chaque mort, augmentations offertes / prises, votes.

| # | Critère | Cible | Mesure |
|---|---|---|---|
| F1 | Prise en main | Premier coup touché par un nouveau joueur en ≤ 10 s | Chrono depuis le décompte, 3 testeurs |
| F2 | Durée de round | Médiane 40 à 70 s ; < 20 % des rounds atteignent la mort subite ; < 5 % dépassent 90 s | Journal |
| F3 | Temps mort | Inter-round médian ≤ 8 s ; max ≤ 12 s (≤ 16 s avec vote) | Journal |
| F4 | Causes de mort | Entre 30 et 60 % des morts par chute (le recul compte) | Journal |
| F5 | Équilibre des augmentations | Aucune augmentation prise < 10 % ou > 70 % du temps quand elle est offerte (sur 50 offres) | Journal |
| F6 | Snowball | À 4 joueurs, le gagnant de la partie a gagné ≤ 60 % des rounds en moyenne ; série de 4 victoires dans < 10 % des parties | Journal |
| F7 | Comeback | Un joueur dernier au round 6 gagne la partie dans ≥ 10 % des parties | Journal sur 20 parties (bots acceptés) |
| F8 | Visibilité des builds | Sur 5 captures de round 10+, le QA identifie pour chaque joueur au moins 2 de ses augmentations sans HUD | Captures `docs/screens/` |
| F9 | Lisibilité des coups | Sur 5 captures de mêlée à 4, le QA dit qui a touché qui | Captures |
| F10 | Perf | 60 fps tenus (1 % low ≥ 50) au round 15 à 4 joueurs | Overlay fps dans le build de test |
| F11 | Vote | Un vote se termine dans les 4 s dans 100 % des cas ; ≥ 75 % des votants votent avant la fin | Journal |

---

## 10. Périmètre et jalons

### 10.1 J1 : prototype jouable minimal
**But : prouver que le kit est fun à 2-4 et que la boucle s'enchaîne sans temps mort.**
- Lobby « appuie pour rejoindre » : 2 à 4 manettes (+ clavier pour 1 joueur), couleurs assignées.
- Player controller complet : déplacer, frappe, sort, dash, visée stick droit + aide, recul croissant, chute dans le vide, PV.
- Arène **L'Îlot** sur la grille de blocs de 1 m (données), avec 4 couverts destructibles par le *Charge creuse* seulement si la destruction est prête, sinon couverts fixes.
- Caméra fixe à cadrage automatique, transparence des blocs qui cachent un joueur.
- Boucle complète : round → fin de round → choix parmi 3 en parallèle (8 s) → décompte → round ; score cible 5 ; podium minimal ; rejouer.
- Mort subite (effondrement des anneaux).
- **10 augmentations** (marquées ✔ au §4.6) : Ricochet, Charge creuse, Comète, Fourche, Salve, Lame d'onde, Batte, Sillage, Brasier, Givre. Elles suffisent à tester l'héritage `PROJ` et la génération.
- Juice minimal : flash d'impact, hit-stop local, shake, traînées (placeholders du VFX acceptés).
- Journal de partie pour le QA, option `-mute`.
- **Hors J1** : couronne et vote, rareté (tout est argent en J1), niveaux, fusions, réactions élémentaires, événements, bots, autres arènes, menus.

### 10.2 J2 : le jeu tel qu'on le vend
- Couronne + vote + 10 malus + prime.
- Raretés, reroll, round prismatique, niveaux.
- 25 augmentations (+ réactions élémentaires), 2 fusions.
- Destruction de terrain complète, *Rempart*, *Foreuse*.
- Passe de juice sur les 10 augmentations J1 avec la DA choisie ; premiers sons.
- Test de la rotation de 90° entre rounds.

### 10.3 J3 : contenu et variété
- 38 augmentations + 4 fusions ; 3 arènes (Îlot, Quatre Ponts, Forge).
- Événements aléatoires (6), réglage dans le lobby.
- Bots simples pour le solo et pour compléter à 4.
- Musique, mixage, HUD final, écran de choix final.

### 10.4 J4 : finition
- Arène Les Étages, équilibrage sur journaux QA (critères F1 à F11), options (shake, daltonisme, score cible), performances, build de démo.

---

## 11. Décisions à prendre par le client

| # | Question | Recommandation | Pourquoi |
|---|---|---|---|
| D1 | Moteur : on part sur **Unity 6 URP** ? | **Oui.** | Équipe déjà formée, multi-manettes et VFX Graph prêts : on gagne des semaines. |
| D2 | Map : voxel fin, **grille de blocs de 1 m**, ou hexagones ? | **Grille de blocs de 1 m** (voxel gros grain). | Destruction et création de terrain possibles, lisible en iso, 3 à 5 jours de dev au lieu de 2 à 3 semaines. |
| D3 | Caméra : fixe, ou rotative ? | **Fixe pendant le round**, cadrage automatique ; rotation de 90° entre les rounds à tester au J2. | À 4 sur un écran, une caméra qui tourne désoriente tout le monde. |
| D4 | Événements aléatoires ? | **Oui, rares (1 par round max, 50 %), annoncés, désactivables, à partir de J3.** | Variété et fous rires, sans brouiller le prototype. |
| D5 | Mort : **PV + éjection** (à la Smash) ou un coup = une mort (à la Bopl) ? | **PV + éjection avec recul croissant.** | Les builds ont le temps de s'exprimer ; le ring-out garde le côté chaotique et drôle. |
| D6 | Fin de partie : **premier à 5 rounds** ? | **Oui**, réglable 3 / 5 / 7. | 12 à 17 min à 4, une soirée en contient plusieurs. |
| D7 | Anti-snowball : couronne à **2 victoires d'affilée** (3 en duel), vote de 4 s entre « retirer une augmentation » et « malus » ? | **Oui.** | Assez fréquent pour exister, assez rare pour rester un événement. |
| D8 | Solo : bots dès J3, ou multi uniquement au début ? | **Multi uniquement jusqu'à J3, bots simples ensuite.** | Le cœur du jeu est le canapé ; les bots servent aussi au QA (F7). |
