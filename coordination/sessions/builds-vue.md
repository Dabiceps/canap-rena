# Les cartes se voient sur la boule de feu : suivi

Branche `claude/builds-vue`, ni poussée ni fusionnée. Boule de feu seulement ; ni `Gameplay/` ni `Core/` touchés.

## Où c'est
- `Presentation/Magie/MagicView.Builds.cs` : la table `Marks`, une ligne par carte. Une marque change la fiche `Ball` (cœur, queue, hauteur, écrasement...) ou ajoute sa forme autour. Aucune n'en connaît une autre : un mélange est leur somme. Nouvelle carte = une ligne.
- `MagicFire.shader`, modes 0 (paramètres à zéro = boule nue), 9 (croissant), 10 (langue). Pas de nouveau shader ni de variante : la liste de préchauffage n'a pas à être refaite.
- Boule sans carte : toujours `DrawBall`, inchangé.

## Correspondance des noms
Division = `AUG_PROJ_SPLIT`, Fourche = `AUG_PROJ_MULTI` (noms de BUILDS.md, pas ceux du jeu actuel).

## À brancher quand `claude/builds` expose génération, échelle et cartes déjà jouées
`ReadBuild` : `Mark.Once` (Division, Écho) suppose qu'un enfant ne rejoue pas la carte. À remplacer par la vraie donnée. La taille suit déjà `ProjectileState.Radius` ; un enfant plus petit perd rubans, lampe et une partie des étincelles.

## Mesure (43 boules, 1080p, rue, éditeur en batch, 3 séries de 300 images)
Nues : 3,9 à 4,6 ms de moyenne. Avec 4 cartes par joueur : 5,6 à 5,9 ms, 95 % sous 7,1 ms, pire image 16,7 ms (une fois ; 11 à 12 ms dans les deux autres séries). Aucune allocation sur 840 images.

## Planches : `docs/art/vfx/builds/`
`boule-cartes.jpg` (15 vignettes) et `rebond.jpg` (Ricochet contre le bourdon de la rue, puis avec Charge creuse et Division). Prises avant quatre petites retouches : reflet du Ricochet moins blanc, braises de Division + Ricochet moins fondues et moins sombres entre elles, bout des langues de la Fourche arrondi. À revoir au lancement prévu après la fusion de `claude/builds`.
Lancements de `Builds_AreSeenOnTheBall` : 4 (le 4e autorisé).

## Corrigé au passage
Le feu couché au sol (`MagicFire` mode 6 : traînée de Comète, mèche) sortait en bandes carrées.

## Tests
`SpellVfxTests` : `Builds_AreSeenOnTheBall` (images : `VFX_FILM`, `VFX_MIX`), `Builds_FortyBalls` (`VFX_PERF`).
