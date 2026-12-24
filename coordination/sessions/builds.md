# Builds (gameplay) : suivi et contrat pour les effets

Branche `claude/builds`. Conception : `docs/design/BUILDS.md`. Cette session code le moteur ; la session `vfx-sorts-jeu` (`claude/builds-vue`) dessine les marques dans `Presentation/Magie`.

## Ce que les effets peuvent lire (commit « Builds 2/6 »)

**Sur `ProjectileState`** (`world.Projectiles`) :
- `Generation` : 0 = le premier tir, 1 = un enfant, etc. (inchangé).
- `Scale` : taille par rapport au premier tir du lancer (1, puis 0,65, 0,42, 0,27 ; rien ne naît sous 0,25). `Radius` est déjà à la bonne taille (le rayon du sort, Gros calibre compris, fois `Scale`).
- `ScaleToMother` : taille par rapport à sa mère (0,65 pour un enfant de Division, 0,85 pour un frère de Fourche, 1 pour un écho).
- `LaunchId` : l'identifiant du lancer. Tous les tirs, enfants et échos d'un même lancer le partagent. 0 = pas un lancer du moteur (les autres sorts).
- `Lineage` : bits des cartes qui ont déjà agi sur les ancêtres. Pour savoir si une carte est « passée » : `Kit.Loadout(p.Carrier).Instances[i].Bit & p.Lineage`.
- Les cartes du sort : `world.Players[p.OwnerId].Kit.Loadout(p.Carrier).Instances` (`AugmentationInstance.Definition.id`, `.Bit`). Un tir n'a plus de niveau : une carte par sort, jamais deux fois la même.

**Sur `TornadoState` et `WallState`** (Tornade, Muraille) : mêmes champs `Launch`, `Lineage`, `Scale`. Les enfants d'une Tornade sont de petites tornades (`world.Tornadoes`), ceux d'une Muraille de petits murs (`world.Walls`) qui tombent tout de suite.

**Garde-fous** (`PlayerTuning`) : `maxObjectsPerLaunch` = 40, `maxDamagePerLaunch` = 60 (par personne). `world.LaunchDamageDealt(launchId, targetId)` donne ce qu'un lancer a déjà pris.

## Comportement des 8 cartes sur la boule de feu
Division (id `AUG_PROJ_SPLIT`) : à la fin, 5 boules en cercle, 0,65 de taille, 50 % des dégâts. Fourche (`AUG_PROJ_MULTI`) : 2 frères à ±30° au départ. Écho (`AUG_PRISM_ECHO`) : repart 0,4 s après, depuis l'endroit où est née la boule pour un enfant. Ricochet (`AUG_PROJ_BOUNCE`) : 3 rebonds, sur les murs, les blocs et les corps. Charge creuse (`AUG_PROJ_EXPLODE`) : grosse explosion à chaque fin, enfants compris, à la taille de la boule. Tête chercheuse, Boomerang, Gros calibre : propriétés héritées par les enfants.

## Pas encore là
Les 6 nouvelles cartes (Avalanche, Semis, Satellites, Laisse, Pluie, Fusion), le mode d'essai (F6), le rythme du tirage.
