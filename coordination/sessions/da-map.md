# Conversation DA : map

Responsable : conversation « DA : la map ». Dernière mise à jour : 2026-12-19.

## Couleurs de sol (pour la conversation magie)
Provisoires tant que le client n'a pas choisi : tester un sort sur les 3 sols. Le code de palette est la couleur de la matière ; un sort se juge sur les couleurs à l'écran, mesurées sur les planches.

| Map | Palette | À l'écran, au soleil | À l'écran, à l'ombre | Vide derrière l'arène |
|---|---|---|---|---|
| A. Tour | `#C3BEB1` | `#D1BB9C` | `#75706E` | `#2E7286` et nuages `#A9CFCB` |
| B. Souche | `#C9BCA4` | `#C79F73` | `#70655C` | `#10302D` à `#2E6650` |
| C. Marées | `#C9B3AE` | `#C69E96` | `#746568` | `#0E3D4C` à `#58A6A4` |

- Le sol au soleil est clair : un sort a besoin d'un bord foncé ou saturé, un cœur blanc seul s'y perd. À l'ombre, c'est l'inverse.
- Déjà pris : `#FF4A2A` (anneau qui va tomber), blanc cassé en chevron ou en vague (mur qui rebondit), barres claires (rampe).

## État
**3 directions livrées, en attente du choix du client** (lieu et palette se choisissent séparément).

| Direction | Lieu | Murs | Destructibles | Mort subite |
|---|---|---|---|---|
| A. La tour qui tombe (avis DA : celle-ci) | sommet d'une tour en chute libre, plein jour | pierre violette à chevrons | cheminées de brique ocre, débris en l'air | l'anneau part vers le haut |
| B. La souche | arbre géant coupé, forêt sombre, soleil bas | écorce saignée en V, latex blanc | bûches de bois mort | l'anneau bascule dans les arbres |
| C. La cour des marées | palais englouti découvert par la mer | céramique pétrole à vague | corail violet rond | l'anneau coule |

- Choix par défaut écarté : l'îlot de ruines qui flotte dans un vide violet, avec mousse et runes. Chaque lieu part d'un fait du jeu : chute dans le vide et morceaux qui se détachent (A), anneaux qui tombent dans l'ordre (B), arène remise à neuf à chaque round (C).
- Pourquoi A : le sol le plus clair et le plus neutre des trois, donc persos et magie ressortent le mieux. L'ancien argument (expliquer les reliques flottantes) est tombé avec elles.
- Même code de lecture partout : chevron ou vague claire = rebond (faces et dessus des murs), matière qui s'ouvre sur un cœur clair = destructible, barres claires = rampe, lignes du sol = anneaux de chute, rouge orangé = anneau qui va tomber. Le chevron n'est jamais sur une rampe.
- Page de choix : https://claude.ai/artifact/UnMmNgMZcbByHsWUQNHWec ; collection `choix`, ids `dA` `dB` `dC` (lieux, avec note) et `pA` `pB` `pC` (palettes) ; slug `e0fc02a9-4a53-4487-9f52-25feacb50709`.
- Planches : `docs/art/map/planches/` (`-jeu`, `-chute`, `-matieres`, `-gris`). Palettes : `docs/art/map/src/palettes.js`, une seule source pour le rendu et la page. Tout refaire : `bash docs/art/map/src/shots.sh <dossier absolu> [A B C]`.

## Contrôles
Faits à l'œil, les 12 planches ouvertes. Mur, destructible et rampe restent distincts en niveaux de gris dans les 3 directions ; la rampe à l'ombre reste lisible ; les 4 persos ressortent au soleil et à l'ombre. Faiblesses vues :
- A : à l'ombre, l'anneau bleu au sol disparaît en niveaux de gris (il ne tient que par sa couleur). Un liseré clair ou sombre sur l'anneau réglerait ça pour toutes les maps.
- B : à l'ombre, les bûches sont proches de la valeur du sol.
- B et C : au soleil, l'anneau vert est proche du sol en niveaux de gris.
- Le rouge orangé du danger (GDD §8.2) est voisin du joueur rouge : à vérifier en jeu.

## Décisions du client
- 2026-12-19, relayé par le superviseur : plus de morceaux de mur ni de reliques flottantes autour des persos. La map n'a plus à partager de motifs avec eux ; elle doit aller avec des persos anime et magie.
- Lieu et palette : pas encore choisis.

## Points à savoir
- Rendu three.js réglé pour ressembler au look C : ni capture d'Unity, ni assets de production. Budget non mesuré, test daltonien pas fait, sorts pas encore posés sur les sols.
- Les persos posés sur les planches sont la piste `K` de la v3 (environ 2 m), copiée de `docs/art/persos/src/`, juste pour juger les couleurs : le client n'a pas encore choisi. Autre piste : paramètre `p=H` ou `p=I` de `map.js`. L'échelle face aux blocs de 1 m reste à trancher.

## Reste
1. Retour du client : un lieu, une palette.
2. Développer seulement la direction choisie : kit de blocs, variantes, bord, états de casse, sorts sur le sol, daltonisme.
3. Refaire les planches avec les persos choisis. Mettre à jour la bible §3 et §4 avec le superviseur.
