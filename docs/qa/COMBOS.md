# Matrice des combos

Écrit par `CombosMatrixTests` (ne pas modifier à la main). Chaque transformation est posée seule sur chaque porteur, puis on joue le même échange de 7 s contre 5 cibles (devant, loin, de côté, derrière, en diagonale) sur une arène avec murs qui rebondissent, un vide à traverser et un ennemi qui frappe en retour, et on compare avec le même échange sans carte. Sur un sort, la carte dit aussi quelles formes de sort elle accepte (`spellForms` : projectile, zone, mur, puits, doublure, projectile perforant).

- **✔** : la carte change l'échange (la lettre dit ce qui change : H = les PV de quelqu'un, P = les positions, S = les états comme brûlure ou gel, E = les événements du jeu, dont la durée de la fenêtre de parade, O = le nombre de projectiles encore en vol à la fin de l'échange).
- **✖** : la carte déclare qu'elle n'accepte pas ce porteur (`accepts`), le kit refuse de la poser.
- **⚠** : acceptée mais sans effet mesurable : c'est un défaut, le test échoue.

| Carte | Frappe | Dash | Parade | Boule de feu | Souffle | Braises | Pique | Mur | Cercle | Éclair | Orbe | Poteau | Vague | Puits | Doublure | Pic fendu | Tornade | Zigzag | Muraille | Vis-à-vis |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| ALL_OR_NOTHING | ✔ HPE | ✖ | ✖ | ✔ HPE | ✔ HPE | ✔ HEP | ✔ HPE | ✔ E | ✔ HPSE | ✔ H | ✔ HPSEO | ✔ HE | ✔ HPSE | ✖ | ✔ E | ✔ HPE | ✔ HP | ✔ HPE | ✔ HP | ✔ HPE |
| DASH_BLINK | ✖ | ✔ HPE | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ |
| DASH_DECOY | ✖ | ✔ HPE | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ |
| DASH_DOUBLE | ✖ | ✔ HPE | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ |
| DASH_GUARD | ✖ | ✔ HE | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ |
| DASH_IMPACT | ✖ | ✔ HPE | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ |
| DASH_MINE | ✖ | ✔ HPE | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ |
| DASH_TRAIL | ✖ | ✔ HE | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ |
| DEF_VAMP | ✔ HPE | ✔ HPE | ✔ HPE | ✔ HEP | ✔ HEP | ✔ HE | ✔ HEP | ✖ | ✔ HPSE | ✔ HPE | ✔ HEP | ✔ HEP | ✔ HEP | ✔ HEP | ✖ | ✔ HEP | ✔ HE | ✔ HEP | ✔ HE | ✔ HPE |
| ELEM_FIRE | ✔ HPE | ✔ HPE | ✔ HPE | ✔ HE | ✔ HE | ✔ HSEP | ✔ HE | ✖ | ✔ HPSE | ✔ HE | ✔ HPSE | ✔ HSE | ✔ HSE | ✔ HEP | ✖ | ✔ HE | ✔ HE | ✔ HE | ✔ HE | ✔ HPE |
| ELEM_FROST | ✔ E | ✔ HPE | ✔ HPE | ✔ E | ✔ E | ✔ HPE | ✔ E | ✖ | ✔ SE | ✔ E | ✔ SE | ✔ HPSE | ✔ SE | ✔ HEP | ✖ | ✔ E | ✔ E | ✔ E | ✔ E | ✔ E |
| ELEM_SHOCK | ✔ HE | ✔ HPE | ✔ HPE | ✔ HEP | ✔ HE | ✔ HSEP | ✔ HPE | ✖ | ✔ HPSE | ✔ HE | ✔ HEP | ✔ HSE | ✔ HPSE | ✔ HEP | ✖ | ✔ HEP | ✔ HEP | ✔ HE | ✔ HE | ✔ HPE |
| ELEM_WATER | ✔ HPE | ✔ HPE | ✔ HPE | ✔ PE | ✔ PE | ✔ SE | ✔ PE | ✖ | ✔ SE | ✔ PE | ✔ PSE | ✔ SE | ✔ P | ✔ HPE | ✖ | ✔ PE | ✔ EP | ✔ E | ✔ PE | ✔ HPE |
| FLAMEBACK | ✔ E | ✔ HE | ✔ E | ✔ HEP | ✔ HE | ✔ HEP | ✔ HE | ✔ HEP | ✔ HEP | ✔ HE | ✔ HEP | ✔ EH | ✔ EHP | ✔ EHP | ✔ HEP | ✔ HEP | ✔ EH | ✔ HEP | ✔ EH | ✔ EH |
| FUSE | ✔ HPE | ✖ | ✖ | ✔ HPE | ✔ HPE | ✖ | ✔ HPE | ✖ | ✔ HPSE | ✔ HEP | ✔ HPSE | ✖ | ✔ HPSE | ✖ | ✔ HE | ✔ HPE | ✔ HPE | ✔ HPE | ✔ HPE | ✔ HPSE |
| GRAPPLE | ✔ HPE | ✖ | ✖ | ✔ HPE | ✔ HPE | ✖ | ✔ HPE | ✖ | ✔ PHSE | ✔ P | ✔ HPES | ✖ | ✔ HPSE | ✖ | ✖ | ✔ HPSE | ✔ HPE | ✔ HPE | ✔ P | ✔ HPE |
| KILL_FIREWORK | ✔ HPE | ✔ HPE | ✔ HPE | ✔ HPE | ✔ O | ✖ | ✔ HPE | ✖ | ✔ HPSE | ✔ HE | ✔ HPSE | ✖ | ✔ HPE | ✔ HEP | ✖ | ✔ HPE | ✔ HPE | ✔ HPE | ✔ HPE | ✔ HPE |
| MELEE_ARC | ✔ HPE | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ |
| MELEE_BAT | ✔ HPE | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ |
| MELEE_REFLECT | ✔ HPE | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ |
| MELEE_THIRD | ✔ HPE | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ |
| MELEE_WAVE | ✔ HPE | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ |
| PRISM_CHAIN | ✔ HPE | ✔ HPE | ✖ | ✔ HPSE | ✔ E | ✔ EHP | ✔ E | ✔ EHP | ✔ HPE | ✔ EHPS | ✔ E | ✔ EHP | ✔ EHP | ✔ EHP | ✔ EHP | ✔ HPE | ✔ E | ✔ E | ✔ EHP | ✔ EP |
| PRISM_ECHO | ✔ HPE | ✔ HPE | ✔ HPE | ✔ HPEO | ✔ HPE | ✔ HPE | ✔ HPEO | ✔ HPE | ✔ HPSE | ✔ HPE | ✔ HPEO | ✔ HPE | ✔ HPE | ✔ HE | ✔ HPE | ✔ HPE | ✔ HPE | ✔ HPE | ✔ HPE | ✔ HPE |
| PRISM_NOVA | ✔ HPE | ✔ HPE | ✔ HPE | ✔ HPE | ✔ HPE | ✔ HPE | ✔ HPE | ✔ PE | ✔ HPSE | ✔ HPE | ✔ HPSE | ✔ HPE | ✔ HPE | ✔ PE | ✔ PE | ✔ HPE | ✔ HPE | ✔ HPE | ✔ HPE | ✔ HPE |
| PROJ_AVALANCHE | ✖ | ✖ | ✖ | ⚠ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✔ HPE | ✖ | ✖ | ✖ | ✖ |
| PROJ_BIG | ✔ HPE | ✔ HPE | ✔ E | ✔ HPO | ✔ HP | ✔ HEP | ✔ HPE | ✔ E | ✔ HPSE | ✔ HSE | ✔ HPSE | ✔ HE | ✔ HPE | ✔ PHE | ✖ | ✔ HPE | ✔ HPE | ✔ HE | ✔ HPE | ✔ HPE |
| PROJ_BOOMERANG | ✔ HPE | ✔ HPE | ✔ HPE | ✔ O | ✔ HPE | ✔ HPE | ✖ | ✔ HPE | ✔ E | ✔ HPE | ✖ | ✔ HPE | ✔ HPE | ✔ HPE | ✔ HPEO | ✔ HPE | ✔ HPE | ✔ HPE | ✔ HPE | ✔ HPE |
| PROJ_BOUNCE | ✔ HPE | ✔ HPE | ✔ HPE | ✔ HPESO | ✔ HPE | ✔ HPE | ✖ | ✔ HPE | ✔ HPE | ✔ HPE | ✖ | ✔ HPE | ✔ HPE | ✔ HPE | ✔ HPE | ✔ HPSE | ✔ HPE | ✔ HPSE | ✔ HPE | ✔ HPE |
| PROJ_EXPLODE | ✔ HPE | ✔ HPE | ✔ HPE | ✔ HPSE | ✔ HPES | ✔ HPE | ✔ EHP | ✔ HPE | ✔ HPSE | ✔ HPE | ✔ EHP | ✔ HPE | ✔ HPES | ✔ HPE | ✔ HPE | ✔ HPE | ✔ HPE | ✔ HPE | ✔ HPE | ✔ HPE |
| PROJ_FUSION | ✖ | ✖ | ✖ | ⚠ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ⚠ | ✖ | ✖ | ✖ | ✖ |
| PROJ_LEASH | ✖ | ✖ | ✖ | ✔ HPE | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✔ HPE | ✖ | ✖ | ✖ | ✖ |
| PROJ_MULTI | ✔ HPE | ✔ E | ✔ HPE | ✔ HPE | ✔ O | ✔ HEO | ✔ HPE | ✔ EO | ✔ HPSE | ✔ HE | ✔ HPEO | ✔ HEO | ✔ HPSE | ✔ PEH | ✔ HE | ✔ HPE | ✔ HPE | ✔ HPEO | ✔ EHP | ✔ HPE |
| PROJ_PIERCE | ✔ HPE | ✔ E | ✔ HE | ✔ HPE | ✔ HPE | ✔ HEP | ✖ | ✔ HE | ✔ HPE | ✔ HE | ✖ | ✔ HE | ✔ HPE | ✔ HE | ✔ HE | ✔ HPE | ✔ HPE | ✔ HPE | ✔ HE | ✔ HPE |
| PROJ_RAIN | ✖ | ✖ | ✖ | ✔ HPE | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✔ HPE | ✖ | ✖ | ✖ | ✖ |
| PROJ_SATELLITES | ✖ | ✖ | ✖ | ✔ HPSE | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✔ HPSEO | ✖ | ✖ | ✖ | ✖ |
| PROJ_SEEK | ✔ P | ✔ P | ✖ | ✔ HPE | ✔ HPSE | ✔ HE | ✖ | ✔ E | ✖ | ✔ HSE | ✖ | ✔ HE | ✔ PHSE | ✔ HPE | ✔ HE | ✔ HPE | ✔ HPE | ✔ HPE | ✔ HPE | ✔ HPE |
| PROJ_SOW | ✖ | ✖ | ✖ | ✔ EHP | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ⚠ | ✖ | ✖ | ✖ | ✖ |
| PROJ_SPLIT | ✔ HPE | ✔ PE | ✔ PE | ✔ HPEO | ✔ O | ✔ HEO | ✔ EHP | ✔ EO | ✔ HPSE | ✔ HE | ✔ HPE | ✔ HEO | ✔ HPSEO | ✔ HPE | ✔ EO | ✔ HPE | ✔ HPE | ✔ HPEO | ✔ HPE | ✔ E |
| PROJ_TRAIL | ✔ HPE | ✔ HE | ✔ E | ✔ HEP | ✔ HPE | ✔ HEP | ✔ HE | ✔ EH | ✔ HPE | ✔ HE | ✔ HE | ✔ HE | ✔ HEP | ✔ HEP | ✔ HEP | ✔ HE | ✔ HE | ✔ HE | ✔ HE | ✔ HPE |
| RELAY | ✔ HPE | ✖ | ✖ | ✔ HPE | ✔ HPE | ✔ HPESO | ✔ HPE | ✖ | ✔ HPES | ✔ HPE | ✔ HPSEO | ✔ HPSE | ✔ HPSEO | ✖ | ✔ HPE | ✔ HPE | ✔ HPE | ✔ HPE | ✔ HPE | ✔ HPE |
| SPELL_MAGNET | ✖ | ✖ | ✖ | ✔ HPE | ✖ | ✖ | ✔ HPE | ✖ | ✖ | ✖ | ✔ HPEO | ✖ | ✔ HPES | ✖ | ✖ | ✔ HPE | ✔ HPE | ✔ HPEO | ✔ P | ✔ HPE |
| SWAP | ✔ HPE | ✖ | ✖ | ✔ HPSE | ✔ HPSE | ✔ HPE | ✔ HPSE | ✖ | ✔ HPSE | ✔ HPSE | ✔ HPSE | ✔ HPE | ✔ HPSE | ✖ | ✔ HPE | ✔ HPE | ✔ P | ✔ HPE | ✔ P | ✔ HPE |
| TERRAIN_ICEBRIDGE | ✖ | ✔ HPE | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ |
| TERRAIN_PILLAR | ✖ | ✖ | ✖ | ✔ EP | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✔ HPES | ✖ | ✖ | ✔ EP | ✔ HPE | ✔ EP | ✔ PE | ✔ HPE |

45 transformations, 20 contextes : 467 combinaisons lisibles, 429 refusées par la carte, 4 sans effet.

Cartes générales (hors cartes d'arme et de dash, qui restent propres à leur porteur) : 454 lisibles sur 636 cases, soit 71 %.

## Pourquoi un ✖

- **ALL_OR_NOTHING** : Ne vaut que sur la frappe et les sorts qui font des dégâts : le dash et la parade n'en ont pas à multiplier, et le puits n'en fait pas.
- **DASH_BLINK** : Carte de dash : elle change le dash, elle ne vaut que sur le dash.
- **DASH_DECOY** : Carte de dash : elle change le dash, elle ne vaut que sur le dash.
- **DASH_DOUBLE** : Carte de dash : elle change le dash, elle ne vaut que sur le dash.
- **DASH_GUARD** : Carte de dash : elle change le dash, elle ne vaut que sur le dash.
- **DASH_IMPACT** : Carte de dash : elle change le dash, elle ne vaut que sur le dash.
- **DASH_MINE** : Carte de dash : elle change le dash, elle ne vaut que sur le dash.
- **DASH_TRAIL** : Carte de dash : elle change le dash, elle ne vaut que sur le dash.
- **DEF_VAMP** : Refuse le mur de sort (il bloque, il ne touche personne) et la doublure (elle copie un autre sort : pose la carte sur ce sort-là).
- **ELEM_FIRE** : Refuse le mur de sort (il bloque, il ne touche personne) et la doublure (elle copie un autre sort : pose la carte sur ce sort-là).
- **ELEM_FROST** : Refuse le mur de sort (il bloque, il ne touche personne) et la doublure (elle copie un autre sort : pose la carte sur ce sort-là).
- **ELEM_SHOCK** : Refuse le mur de sort (il bloque, il ne touche personne) et la doublure (elle copie un autre sort : pose la carte sur ce sort-là).
- **ELEM_WATER** : Refuse le mur de sort (il bloque, il ne touche personne) et la doublure (elle copie un autre sort : pose la carte sur ce sort-là).
- **FUSE** : Ne vaut que sur la frappe et les sorts qui touchent d'un coup : le dash et la parade ne touchent personne, les zones, le mur et le puits non plus.
- **GRAPPLE** : Ne vaut que sur la frappe et les sorts qui repoussent (tir, éclair, souffle, cercle) : le dash, la parade, le mur, les zones, le puits et la doublure ne repoussent personne.
- **KILL_FIREWORK** : Refuse le mur de sort (il bloque, il ne touche personne) et la doublure (elle copie un autre sort : pose la carte sur ce sort-là). Refuse aussi les sorts de zone : une zone ne transmet pas l'élimination à la carte (à reprendre).
- **MELEE_ARC** : Carte d'arme : elle change la frappe, elle ne vaut que sur la frappe.
- **MELEE_BAT** : Carte d'arme : elle change la frappe, elle ne vaut que sur la frappe.
- **MELEE_REFLECT** : Carte d'arme : elle change la frappe, elle ne vaut que sur la frappe.
- **MELEE_THIRD** : Carte d'arme : elle change la frappe, elle ne vaut que sur la frappe.
- **MELEE_WAVE** : Carte d'arme : elle change la frappe, elle ne vaut que sur la frappe.
- **PRISM_CHAIN** : Refuse la parade : une parade ne déclenche aucune explosion, et elle n'a qu'une place, alors que la carte en demande deux avec une explosion.
- **PROJ_AVALANCHE** : Refuse les sorts qui ne sont pas une boule : il n'y a rien qui roule.
- **PROJ_BIG** : Refuse la doublure : elle n'a ni taille ni dégâts à elle.
- **PROJ_BOOMERANG** : Refuse la Pique et l'Orbe : ils perforent déjà, le rebond ou le retour d'un tir qui traverse ne se lit pas.
- **PROJ_BOUNCE** : Refuse la Pique et l'Orbe : ils perforent déjà, le rebond ou le retour d'un tir qui traverse ne se lit pas.
- **PROJ_FUSION** : Refuse les sorts qui ne sont pas une boule : il faut deux boules qui se touchent.
- **PROJ_LEASH** : Refuse les sorts qui ne sont pas une boule : il n'y a pas de vol à diriger.
- **PROJ_PIERCE** : Refuse la Pique et l'Orbe : ils perforent déjà.
- **PROJ_RAIN** : Refuse les sorts qui ne sont pas une boule : il n'y a rien qui monte et retombe.
- **PROJ_SATELLITES** : Refuse les sorts qui ne sont pas une boule : il n'y a rien à faire tourner.
- **PROJ_SEEK** : Refuse la parade (elle renvoie déjà vers le tireur), le cercle (autour de toi, sans direction), la Pique et l'Orbe (perforants : le virage ne se lit pas).
- **PROJ_SOW** : Refuse les sorts qui ne sont pas une boule : rien ne vole pour semer.
- **RELAY** : Ne vaut que sur la frappe et les sorts qui touchent quelqu'un : le dash et la parade ne touchent personne, le mur et le puits non plus.
- **SPELL_MAGNET** : Ne vaut que sur un sort qui lance un projectile ou une boule : la frappe, le dash et la parade n'en lancent pas, les zones, le mur et le puits non plus.
- **SWAP** : Ne vaut que sur la frappe et les sorts qui touchent quelqu'un : le dash et la parade ne touchent personne, le mur et le puits non plus.
- **TERRAIN_ICEBRIDGE** : Le pont de glace se pose sur le trajet d'un dash : il ne vaut que sur le dash.
- **TERRAIN_PILLAR** : Le pilier se pose là où un tir s'arrête, jamais sur un joueur : sur une frappe, un dash, une parade ou un sort sans projectile, l'impact est sur un joueur et rien ne pousserait. Ne vaut que sur les sorts à projectile simple.

Les cartes globales (survie, stats, règles) ne sont pas dans la matrice : elles s'appliquent au joueur, sans porteur.

## Sans effet (à corriger)
- AUG_PROJ_AVALANCHE on Boule de feu
- AUG_PROJ_FUSION on Boule de feu
- AUG_PROJ_FUSION on Pic fendu
- AUG_PROJ_SOW on Pic fendu
