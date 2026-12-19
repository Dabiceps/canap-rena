# Conversation DA : map

Responsable : conversation « DA : la map ». Dernière mise à jour : 2026-12-19.

## État
**3 directions livrées, en attente du choix du client** (lieu et palette se choisissent séparément).

| Direction | Lieu | Murs | Destructibles | Mort subite | Reliques des persos |
|---|---|---|---|---|---|
| A. La tour qui tombe (avis DA : celle-ci) | sommet d'une tour en chute libre, plein jour | pierre violette à chevrons | cheminées de brique ocre, débris en l'air | l'anneau part vers le haut | inchangées |
| B. La souche | arbre géant coupé, forêt sombre, soleil bas | écorce saignée en V, latex blanc | bûches de bois mort | l'anneau bascule dans les arbres | à refaire en écorce |
| C. La cour des marées | palais englouti découvert par la mer | céramique pétrole à vague | corail violet rond | l'anneau coule | à refaire en céramique |

- Choix par défaut écarté : l'îlot de ruines qui flotte dans un vide violet, avec mousse et runes. Chaque lieu part d'un fait du jeu : morceaux qui flottent autour des persos (A), anneaux qui tombent dans l'ordre (B), arène remise à neuf à chaque round (C).
- Même code de lecture partout : chevron ou vague claire = rebond (faces et dessus des murs), matière qui s'ouvre sur un cœur clair = destructible, barres claires = rampe, lignes du sol = anneaux de chute, rouge orangé = anneau qui va tomber. Le chevron n'est jamais sur une rampe.
- Page de choix : https://claude.ai/artifact/UnMmNgMZcbByHsWUQNHWec ; collection `choix`, ids `dA` `dB` `dC` (lieux, avec note) et `pA` `pB` `pC` (palettes) ; slug `e0fc02a9-4a53-4487-9f52-25feacb50709`.
- Planches : `docs/art/map/planches/` (`-jeu`, `-chute`, `-matieres`, `-gris`). Palettes : `docs/art/map/src/palettes.js`, une seule source pour le rendu et la page. Tout refaire : `bash docs/art/map/src/shots.sh <dossier absolu> [A B C]`.

## Contrôles
Faits à l'œil, les 12 planches ouvertes. Mur, destructible et rampe restent distincts en niveaux de gris dans les 3 directions ; la rampe à l'ombre reste lisible ; les 4 persos ressortent au soleil et à l'ombre. Faiblesses vues :
- A : à l'ombre, l'anneau bleu au sol disparaît en niveaux de gris (il ne tient que par sa couleur). Un liseré clair ou sombre sur l'anneau réglerait ça pour toutes les maps.
- B : à l'ombre, les bûches sont proches de la valeur du sol.
- C : au soleil, l'anneau vert est proche du sol en niveaux de gris.
- Le rouge orangé du danger (GDD §8.2) est voisin du joueur rouge : à vérifier en jeu.

## Décisions du client
Aucune pour l'instant.

## Points à savoir
- Rendu three.js réglé pour ressembler au look C : ni capture d'Unity, ni assets de production. Budget non mesuré, test daltonien pas fait, sorts pas encore posés sur les sols.
- Les persos v2 (environ 2 m) sont copiés de `docs/art/persos/src/` ; l'échelle face aux blocs de 1 m reste à trancher.

## Reste
1. Retour du client : un lieu, une palette.
2. Développer seulement la direction choisie : kit de blocs, variantes, bord, états de casse, sorts sur le sol, daltonisme.
3. Si B ou C est choisie, prévenir la conversation DA persos (reliques à refaire). Mettre à jour la bible §3 et §4 avec le superviseur.
