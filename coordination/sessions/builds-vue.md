# Les cartes se voient sur la boule de feu : suivi

Branche `claude/builds-vue`, ni poussée ni fusionnée. Boule de feu seulement ; ni `Gameplay/` ni `Core/` touchés.

## Où c'est
- `Presentation/Magie/MagicView.Builds.cs` : la table `Marks`, une ligne par carte. Une marque change la fiche `Ball` (cœur, queue, hauteur, écrasement...) ou ajoute sa forme autour. Aucune n'en connaît une autre : un mélange est leur somme. Nouvelle carte = une ligne.
- `MagicFire.shader`, modes 0 (paramètres à zéro = boule nue), 9 (croissant), 10 (langue). Pas de nouveau shader ni de variante : la liste de préchauffage n'a pas à être refaite.
- Boule sans carte : toujours `DrawBall`, inchangé.

## Correspondance des noms
Division = `AUG_PROJ_SPLIT`, Fourche = `AUG_PROJ_MULTI` (noms de BUILDS.md, pas ceux du jeu actuel).

## Lignée (branchée sur le moteur, b694c84)
`ReadBuild` lit la vraie donnée. `Mark.Promise` (Division, Écho) : la marque annonce ce que le tir va faire, elle disparaît dès que `Bit & Lineage` dit que la carte a agi sur un ancêtre. Les autres marques restent sur les enfants. Enfant = `Scale < 0,7` : il perd rubans, lampe et une partie des étincelles. La traînée de la Fourche ne va qu'au premier tir et à ses frères (`ScaleToMother` = 0,85).

## Lisibilité : `MagicView.Readable.cs`
- **Persos** : tout ce que dessine une boule à cartes (corps, queue, langues, croissant) s'amincit dans un rayon de 0,3 à 0,7 m autour d'un perso, à l'écran (`_MagicBodies`, `voile()` dans `MagicFire`). Plus il y a de boules sur lui, plus chacune est fine : elles en cachent 45 % à elles toutes (`MostHidden`). La queue se rétracte quand elle passe sur quelqu'un. Les impacts empilés d'un lancer à cartes s'amincissent aussi ; un impact seul ne change pas.
- **Lueur au sol** : `FireGlow` range les demandes, `DrawGlows` les partage à la fin de l'image. Un feu seul garde sa lumière exacte ; plusieurs au même endroit ne dépassent pas `MostGlow`. Les lampes du feu se partagent de même (`MagicPool.Lamp`, `shared`). Vaut aussi pour les zones, le jet et la poudre.
- Boule sans carte : `DrawBall` inchangé, sauf sa lampe, partagée quand d'autres feux sont tout près.

## Les 6 nouvelles cartes (moteur 52cd213)
- Avalanche : roule au sol, emporte des éclats noirs, grossit jusqu'à 3 fois, laisse un sillon de suie. Semis : un bourgeon gonfle du côté où la prochaine graine partira (`SowCount`, `SowCarry`). Satellites : deux étincelles en anneau, et l'orbite brûle tant que `Orbiting`. Laisse : un fil de feu de la main à la boule. Pluie : la boule monte hors du cadre, les pavés rougissent là où elle tombera, puis elle tombe, et les deux gouttes suivantes aussi (`Fx.Drop`, dessin seul : la simulation fait naître la goutte au sol). Fusion : deux boules à demi fondues qui tournent, une langue vers la plus proche ; l'avalée ne fait pas d'impact.
- Pluie, Satellites et Laisse se lisent sur le tir (`RainTime`, `Orbiting`, `Leash`), pas sur la carte : un enfant n'en porte pas la marque.
- La Pluie recalcule dans la vue le point de chute de `FallRain` (80 % de la portée, 3 m au moins, 0,45 s) et les gouttes (0,16 s, 0,32 s, 0,9 m de côté) : si ces nombres changent dans la simulation, les changer aussi dans `RainShape` et `RainLands`.

## Mesure (41 à 43 boules, 1080p, rue, éditeur en batch, 3 séries de 300 images)
| | nues | 4 cartes par joueur | écart |
|---|---|---|---|
| lot précédent | 3,8 à 4,6 ms | 6,1 à 6,4 ms | environ 2 ms |
| ce lot, avant les 6 cartes | 4,1 à 5,0 ms | 6,8 à 6,9 ms | environ 2,2 ms |
| ce lot, final | 6,8 à 7,0 ms | 9,7 à 9,9 ms, 95 % sous 12,1 ms, pire 23,7 ms | environ 2,9 ms |

Remesuré après la fusion de 52cd213 : nues 6,6 à 6,8 ms, avec cartes 9,4 à 9,9 ms, pire 28,2 ms. Le ralentissement des boules nues (environ 2 ms) se reproduit donc. Relecture de b694c84..52cd213 : rien de coûteux à chaque image sans carte. Cause inconnue (code ou machine) ; pour trancher, mesurer 4152daa (avant la fusion) et la tête l'un après l'autre. Aucune allocation sur 840 images. Le banc ne porte pas les 6 nouvelles cartes.

## Planches : `docs/art/vfx/builds/`
`boule-cartes.jpg` (15 vignettes), `enfants.jpg` (4 mélanges au contact, 3 instants), `nouvelles-cartes.jpg` (10 lignes, 3 instants), `rebond.jpg`. Toutes prises avec le code final.
Lancements de ce lot : `Builds_AreSeenOnTheBall` 3 sur 3, `Builds_FortyBalls` 3, `Drawing_AllocatesNothing` 3, `EverySpell_IsDrawn` 1, `SecondSet_IsDrawn` 1, `BuildsBoardTests` 1.
Sur le banc, Satellites seul touche tout de suite le joueur vert, trop près : l'orbite se voit dans Satellites + Fourche + Avalanche.

## Corrigé au passage
Le feu couché au sol (`MagicFire` mode 6 : traînée de Comète, mèche) sortait en bandes carrées.

## Tests
`SpellVfxTests` : `Builds_AreSeenOnTheBall` (images : `VFX_FILM`, `VFX_MIX`), `Builds_FortyBalls` (`VFX_PERF`).
