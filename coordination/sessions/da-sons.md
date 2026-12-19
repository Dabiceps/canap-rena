# Conversation DA : bruitages

Responsable : conversation « DA : les sons ». Dernière mise à jour : 2026-12-20.

## État
**Tour 2 livré : 3 façons de mettre l'anime et la magie sur la base Lame nue, en attente du choix du client.** Pas de musique (le client la veut plus tard).

| Style | Comment la magie entre dans le son | Matières ajoutées |
|---|---|---|
| `V` L'acier chante (avis DA : celui-ci) | la lame résonne, et la magie est cette résonance ; elle monte au sort, tombe à la mort | vraies lames, hauteur qui glisse ; aucune synthèse |
| `T` Le grand trait | exagération d'anime : l'air fouette, le contact claque, un court vide, puis l'onde de choc | impacts, air sous pression, étincelles ; un peu de synthèse (épée, dash) |
| `E` L'éther | l'air est chargé : vent et souffle d'harmoniques qui s'ouvre puis se referme | vent, verre fondu en texture, synthèse |
| `L` Lame nue | la base brute, gardée pour comparer | air, acier, tissu, pierre |

- Page d'écoute : https://claude.ai/artifact/UhxSQnC4adMweWEACvxfrC ; collection `choix` (`choix` = `y` ou `n`, `note`) ; slug `e05ea8d9-3b6b-468c-b326-ac60c23b9705`.
- Ids : `V`, `T`, `E` pour un style, puis `V-epee`, `-touche`, `-sort`, `-explosion`, `-dash`, `-mort`.
- Fichiers : `docs/audio/da/sons/` (MP3), `SOURCES.md` (auteur et licence par son, tout en CC0 ou synthèse), `mesures.json`.
- Tout refaire, WAV compris : `python -P docs/audio/da/src/gen.py <dossier de travail>` (40 s, skill `sfx-designer` nécessaire). Le script remet aussi les formes d'onde dans la page.

## Décisions du client
- 2026-12-20, tour 1 : **Lame nue est la préférée des trois**, mais trop brute : il lui manque la DA fantasy animée et la magie.
- **La DA sonore doit être globale**, pas un thème. La bête et Le ravalé sont refusés comme style du jeu : trop ciblés. La bête irait pour un sort qui invoque une bête (recette gardée dans le commit `e95a917`).
- Pas de musique pour l'instant.

## Règle de dosage (tour 2)
Part de magie visée au moment le plus fort, la même dans les 3 styles : épée 35 %, coup 38 %, explosion 45 %, dash 50 %, mort 50 %, sort 65 %. Réglée par le script (`MAGIE` dans `gen.py`), donc facile à monter ou à baisser si le client trouve ça trop ou pas assez magique.

## Contrôles
**Personne n'a écouté ces sons avant le client** : ils sont réglés par la mesure (volume, durée, attaque, spectre).
- Même volume perçu pour un même son dans toutes les versions. Durées : épée et dash 0,42 s, coup 0,55 s, sort 0,75 s, explosion 1,4 s, mort 1,5 s.
- Mêlée : les mêmes 46 sons en 8 s, hauteur ±5 % comme dans le GDD §8.5.
- Dash rendu plus grave et en deux temps (pied, puis air) pour ne plus ressembler au coup d'épée.

Points faibles connus : explosion et mort restent proches dans les trois ; Trait et Éther se ressemblent sur les gestes physiques ; les queues magiques de L'éther perdent du volume sur une enceinte mono.

## Ce qui changera
- **Magie choisie** : une couche par élément (feu, glace, foudre) par-dessus le sort, l'explosion et le dash.
- **Armes choisies** : l'épée et le coup qui touche prennent le poids et la matière de chaque arme.
- La façon de mettre la magie ne change pas.

## Reste
1. Retour du client : un style, la dose de magie, les sons à revoir.
2. Pousser le style choisi : 3 à 4 variantes par son, couches par élément et par arme, sons de map et d'interface.
3. Brancher dans Unity à la place des sons provisoires de `docs/audio/SONS_J1.md`.

Note licence : les dossiers `owner-*` du skill `sfx-designer` ne sont pas en CC0, donc pas utilisés. Les voix et chœurs CC0 du skill demandent un téléchargement, pas fait.
