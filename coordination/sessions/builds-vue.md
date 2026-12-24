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

## À trancher : le mélange qui noie les persos
Division + Gros calibre + Écho + Fourche au contact : les enfants gardent le rayon doublé (environ 1,3 fois la boule nue) et ils sont une quinzaine, plus l'écho. L'écran sature et les deux persos au centre se lisent mal (dernière ligne d'`enfants.jpg`). La règle « ne jamais cacher un perso » n'est pas tenue. Pistes : queue plus courte et corps plus transparent près d'un perso (vue seule), ou Gros calibre qui ne double pas les enfants (règle de jeu).

## Mesure (42 à 43 boules, 1080p, rue, éditeur en batch, 3 séries de 300 images)
Nues : 3,8 à 4,6 ms de moyenne. Avec 4 cartes par joueur : 6,1 à 6,4 ms, 95 % sous 7,6 ms, pire image 15,2 ms. Avant la fusion : 5,6 à 5,9 ms. Aucune allocation sur 840 images.
Les enfants de ce banc ont la bonne taille mais pas de lignée : ils portent toutes les marques, c'est plus lourd que le jeu.

## Planches : `docs/art/vfx/builds/`
Toutes refaites après la fusion : `boule-cartes.jpg` (15 vignettes), `rebond.jpg` (Ricochet contre le bourdon, puis avec Charge creuse et Division), `enfants.jpg` (ce qui naît de la boule au contact, 4 mélanges, 3 instants).
Lancements de `Builds_AreSeenOnTheBall` : 5 (les 4e et 5e autorisés). `Builds_FortyBalls` et `Drawing_AllocatesNothing` : 3 chacun. Plus de lancement disponible sans accord.

## Corrigé au passage
Le feu couché au sol (`MagicFire` mode 6 : traînée de Comète, mèche) sortait en bandes carrées.

## Tests
`SpellVfxTests` : `Builds_AreSeenOnTheBall` (images : `VFX_FILM`, `VFX_MIX`), `Builds_FortyBalls` (`VFX_PERF`).
