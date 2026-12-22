# Matrice des combos

Écrit par `CombosMatrixTests` (ne pas modifier à la main). Chaque transformation est posée seule sur chaque porteur, puis on joue le même échange de 7 s contre 5 cibles (devant, loin, de côté, derrière, en diagonale) sur une arène avec murs qui rebondissent, un vide à traverser et un ennemi qui frappe en retour, et on compare avec le même échange sans carte. Sur un sort, la carte dit aussi quelles formes de sort elle accepte (`spellForms` : projectile, zone, mur, puits, doublure, projectile perforant).

- **✔** : la carte change l'échange (H = PV, P = positions, S = états, E = événements).
- **✖** : la carte déclare qu'elle n'accepte pas ce porteur (`accepts`), le kit refuse de la poser.
- **⚠** : acceptée mais sans effet mesurable : c'est un défaut, le test échoue.

| Carte | Frappe | Dash | Parade | Boule de feu | Souffle | Braises | Pique | Mur | Cercle | Éclair | Orbe | Poteau | Onde | Puits | Doublure |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| DASH_BLINK | ✖ | ✔ HPE | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ |
| DASH_DECOY | ✖ | ✔ HPE | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ |
| DASH_DOUBLE | ✖ | ✔ HPE | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ |
| DASH_GUARD | ✖ | ✔ HE | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ |
| DASH_IMPACT | ✖ | ✔ HPE | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ |
| DASH_MINE | ✖ | ✔ HPE | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ |
| DASH_TRAIL | ✖ | ✔ HE | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ |
| DEF_VAMP | ✔ HPE | ✖ | ✖ | ✔ HEP | ✔ HEP | ✔ HE | ✔ HEP | ✖ | ✔ HPSE | ✔ HPE | ✔ HEP | ✔ HEP | ✔ HE | ✖ | ✖ |
| ELEM_FIRE | ✔ HE | ✖ | ✖ | ✔ HE | ✔ HE | ✔ HSEP | ✔ HE | ✖ | ✔ HPSE | ✔ HE | ✔ HSEP | ✔ HSE | ✔ HSE | ✖ | ✖ |
| ELEM_FROST | ✔ E | ✖ | ✖ | ✔ E | ✔ E | ✔ HPE | ✔ E | ✖ | ✔ SE | ✔ E | ✔ SE | ✔ HPSE | ✔ SE | ✖ | ✖ |
| ELEM_SHOCK | ✔ HE | ✖ | ✖ | ✔ HEP | ✔ HE | ✔ HSEP | ✔ HPE | ✖ | ✔ HPSE | ✔ HE | ✔ HEP | ✔ HSE | ✔ HPSE | ✖ | ✖ |
| KILL_FIREWORK | ✔ HPE | ✖ | ✖ | ✔ HPE | ✔ O | ✖ | ✔ HPE | ✖ | ✔ HPSE | ✔ HE | ✔ HPSE | ✖ | ✔ O | ✖ | ✖ |
| MELEE_ARC | ✔ HPE | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ |
| MELEE_BAT | ✔ HPE | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ |
| MELEE_REFLECT | ✔ HPE | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ |
| MELEE_THIRD | ✔ HPE | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ |
| MELEE_WAVE | ✔ HPE | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ |
| PRISM_CHAIN | ✔ E | ✔ HPE | ✖ | ✔ HPSE | ✔ E | ✔ E | ✔ E | ✔ EHP | ✔ HPE | ✔ EHPS | ✔ E | ✔ E | ✔ EHP | ✔ E | ✔ EHP |
| PRISM_ECHO | ✔ HPE | ✔ HPE | ✔ HPE | ✔ HPEO | ✔ HPE | ✔ HPE | ✔ HPE | ✔ HPE | ✔ HPSE | ✔ HPE | ✔ HPEO | ✔ HPE | ✔ HPE | ✔ HEP | ✔ HPE |
| PRISM_NOVA | ✔ HPE | ✔ HPE | ✔ HPE | ✔ HPE | ✔ HPE | ✔ HPE | ✔ HPE | ✔ PE | ✔ HPSE | ✔ HPE | ✔ HPSE | ✔ HPE | ✔ HPE | ✔ PE | ✔ PE |
| PROJ_BIG | ✔ HPE | ✔ HPE | ✔ E | ✔ HP | ✔ HP | ✔ HEP | ✔ H | ✔ E | ✔ HPES | ✔ H | ✔ H | ✔ HE | ✔ HPE | ✔ PHE | ✖ |
| PROJ_BOOMERANG | ✔ HPE | ✔ HPE | ✔ HPE | ✔ O | ✔ HPE | ✔ HPE | ✖ | ✔ HPE | ✔ E | ✔ HPE | ✖ | ✔ HPE | ✔ HPE | ✔ HPE | ✔ HPEO |
| PROJ_BOUNCE | ✔ HPE | ✔ HPE | ✔ HPE | ✔ HPE | ✔ HPE | ✔ HPE | ✖ | ✔ HPE | ✔ HPE | ✔ HPE | ✖ | ✔ HPE | ✔ HPE | ✔ HPE | ✔ HPE |
| PROJ_EXPLODE | ✔ HPE | ✔ HPE | ✔ HPE | ✔ HPSE | ✔ HPES | ✔ HPE | ✔ EHP | ✔ HPE | ✔ HPES | ✔ HPE | ✔ E | ✔ HPE | ✔ HPE | ✔ HPE | ✔ HPE |
| PROJ_MULTI | ✔ HPE | ✔ E | ✔ E | ✔ HPE | ✔ O | ✔ HEO | ✔ HPE | ✔ EO | ✔ HPSE | ✔ OHE | ✔ HPEO | ✔ HEO | ✔ HPEO | ✔ PEH | ✔ HE |
| PROJ_PIERCE | ✔ HPE | ✔ E | ✔ HE | ✔ HPE | ✔ HPE | ✔ HEP | ✖ | ✔ HE | ✔ HPE | ✔ HE | ✖ | ✔ HE | ✔ HPE | ✔ HE | ✔ HE |
| PROJ_SEEK | ✔ P | ✔ P | ✖ | ✔ HPE | ✔ HPSE | ✔ HE | ✖ | ✔ E | ✖ | ✔ HSE | ✖ | ✔ HE | ✔ PHE | ✔ HPE | ✔ HE |
| PROJ_SPLIT | ✔ HPE | ✔ E | ✔ PE | ✔ HPEO | ✔ O | ✔ EO | ✔ HPEO | ✔ EO | ✔ HPSE | ✔ OHE | ✔ EHP | ✔ EO | ✔ HPEO | ✔ PE | ✔ E |
| PROJ_TRAIL | ✔ HPE | ✔ HE | ✔ E | ✔ HEP | ✔ HPE | ✔ HEP | ✔ HE | ✔ EH | ✔ HPE | ✔ HE | ✔ HE | ✔ HE | ✔ HE | ✔ HEP | ✔ HEP |
| TERRAIN_ICEBRIDGE | ✖ | ✔ HPE | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ |
| TERRAIN_PILLAR | ✖ | ✖ | ✖ | ✔ EP | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ | ✖ |

31 transformations, 15 contextes : 230 combinaisons lisibles, 235 refusées par la carte, 0 sans effet.

Les cartes globales (survie, stats, règles) ne sont pas dans la matrice : elles s'appliquent au joueur, sans porteur.
