# Conversation DA : bruitages

Responsable : conversation « DA : les sons ». Dernière mise à jour : 2026-12-20.

## État
**3 styles livrés, 6 sons chacun et une mêlée à 4 joueurs par style, en attente du choix du client.** Pas de musique (le client la veut plus tard).

| Style | Règle | Matières |
|---|---|---|
| `B` La bête (avis DA : celui-ci) | la magie est vivante : elle feule, elle mord, elle souffle | cris d'animaux, os, cuir, battements d'ailes ; aucune synthèse |
| `R` Le ravalé | chaque son frappe, puis il est aspiré à l'envers et coupé net | verre, glace, arcs électriques ; un peu de synthèse (épée et sort) |
| `L` Lame nue (choix sûr) | que du vrai, sec et proche | air, acier, tissu, pierre ; ni écho ni synthèse |

- Page d'écoute : https://claude.ai/artifact/UhxSQnC4adMweWEACvxfrC ; collection `choix` (`choix` = `y` ou `n`, `note`) ; slug `e05ea8d9-3b6b-468c-b326-ac60c23b9705`.
- Ids : `B`, `R`, `L` pour un style, puis `B-epee`, `-touche`, `-sort`, `-explosion`, `-dash`, `-mort`.
- Fichiers : `docs/audio/da/sons/` (MP3), `SOURCES.md` (auteur et licence par son, tout en CC0 ou synthèse), `mesures.json`.
- Tout refaire, WAV compris : `python -P docs/audio/da/src/gen.py <dossier de travail>` (30 s, skill `sfx-designer` nécessaire). Le script remet aussi les formes d'onde dans la page.

## Contrôles
**Personne n'a écouté ces sons avant le client** : ils sont réglés par la mesure (volume, durée, attaque, spectre).
- Même volume perçu pour un même son dans les 3 styles. L'ordre suit le GDD §8.5 : explosion et coup qui touche devant, puis mort, sort, épée, dash.
- Durées : épée et dash 0,35 s au plus, coup 0,45 s, sort 0,55 s, explosion 1,15 s, mort 1,25 s.
- Mêlée : les mêmes 46 sons en 8 s dans les 3 styles, hauteur ±5 % comme dans le GDD.
- Ressemblance entre les sons d'un même style (corrélation du spectre dans le temps) : les 6 sons du Ravalé sont les plus distincts, ceux de Lame nue les plus proches (épée, coup et dash).

Points faibles connus : les explosions sont graves et risquent de perdre du poids sur de petites enceintes ; dans La bête, le coup qui touche et le sort se ressemblent.

## Ce qui changera
- **Magie choisie** : le sort, l'explosion et le dash prennent sa matière, plus une couche par élément (feu, glace, foudre). Proximité : La bête avec « La Meute », Le ravalé avec « L'Entaille ».
- **Armes choisies** : l'épée et le coup qui touche prennent le poids et la matière de chaque arme.
- La mort d'un joueur et la règle du style restent.

## Décisions du client
- Pas de musique pour l'instant (dans le brief). Rien d'autre.

## Reste
1. Retour du client : un style, les sons gardés, les notes.
2. Pousser le style choisi : 3 à 4 variantes par son, une couche par élément et par arme, sons de map et d'interface.
3. Brancher dans Unity à la place des sons provisoires de `docs/audio/SONS_J1.md`.

Note licence : les dossiers `owner-*` du skill `sfx-designer` ne sont pas en CC0, donc pas utilisés. Les voix et chœurs CC0 du skill demandent un téléchargement, pas fait.
