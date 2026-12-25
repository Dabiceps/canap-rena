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
Division (id `AUG_PROJ_SPLIT`) : à la fin, 5 boules en cercle, 0,65 de taille, 50 % des dégâts. Fourche (`AUG_PROJ_MULTI`) : 2 frères à ±30° au départ. Écho (`AUG_PRISM_ECHO`) : repart 0,4 s après, depuis l'endroit où est née la boule pour un enfant. Ricochet (`AUG_PROJ_BOUNCE`) : 3 rebonds, sur les murs, les blocs et les corps. Charge creuse (`AUG_PROJ_EXPLODE`) : grosse explosion à chaque fin, enfants compris, à la taille de la boule. Tête chercheuse et Boomerang : propriétés héritées par les enfants. Gros calibre : **seule la mère est énorme** (rayon ×2, vitesse ×0,7) ; ses enfants repartent du rayon normal du sort fois leur `Scale`.

## Les 6 nouvelles cartes : contrat pour les marques
Elles n'acceptent que les sorts-boule (boule de feu et tir de base). Chacune est un passif sur les stats du porteur (lues à la création de chaque tir) ; Semis ajoute un déclencheur. Aucune ne connaît les autres.

- **Avalanche** (`AUG_PROJ_AVALANCHE`) : `ProjectileState.GrowRate` > 0. `Radius` grandit de `StartRadius × GrowRate` par mètre, jusqu'à 3 × `StartRadius`. Elle détruit les blocs destructibles (caisses) devant elle. À dessiner : la boule qui enfle, plus la poussière des caisses (événement `TerrainChanged`).
- **Semis** (`AUG_PROJ_SOW`) : `SowStep` = 2 m, `SowCount` = nombre de graines déjà lâchées. Déclencheur `OnTravel` ; une graine est un enfant (`Generation` 1, `Scale` 0,65) parti à ±90° de sa mère, une fois à gauche, une fois à droite. Les graines ne sèment pas (leur `Lineage` contient le bit de Semis).
- **Satellites** (`AUG_PROJ_SATELLITES`) : `ProjectileState.Orbiting` = vrai tant que la boule tourne autour de son lanceur (rayon 1,5 m + son rayon, 260°/s, 6 s au plus), `OrbitAngle` en degrés. Elle ne bouge plus en ligne droite ; `Direction` est la tangente. Relancer le sort envoie tout dans la visée (`Orbiting` repasse à faux). Forme provisoire : la même boule, en orbite.
- **Laisse** (`AUG_PROJ_LEASH`) : `ProjectileState.Leash` = vrai. Le tir tourne de l'angle dont le lanceur tourne la visée pendant le vol (360°/s au plus) ; un éventail reste un éventail. À dessiner : un fil ou une traînée plus nette entre lanceur et boule.
- **Pluie** (`AUG_PROJ_RAIN`) : `ProjectileState.RainTime` > 0 pendant la montée (0,45 s) : la boule ne bouge pas, rien ne la touche. Elle retombe ensuite là où le lanceur vise (80 % de la portée, 3 m au moins) : elle-même sur place, puis deux gouttes à 0,16 s et 0,32 s, à ±0,9 m de côté (des tirs de portée presque nulle, `Generation` 1). Forme provisoire : la boule reste en place et les gouttes naissent au sol.
- **Fusion** (`AUG_PROJ_FUSION`) : `ProjectileState.Fusion` = vrai. Deux tirs du même lanceur qui se touchent (nés depuis plus de 0,35 s) n'en font qu'un : le plus ancien avale l'autre (`Radius` ×√2, `Scale` ×1,25, `Fused` compte les fusions, 3 au plus). L'avalé disparaît sans atterrir.

## Rythme, refus et limites (commit « Builds 5/6 » et « 6/6 »)
- Les 6 cartes en boule sont refusées par Tornade et Muraille (`AugmentationDefinition.momentRefused`) : elles n'ont rien à faire voler. Écho, Boomerang, Tête chercheuse (et Gros calibre sur la Muraille) sont acceptées par ces sorts mais n'y changent rien ou presque : à revoir si l'essai plaît.
- Rythme : 2 cartes après chaque round (`RoundController.ConfigurePicks(2)`, appelé par `MatchHost` quand la couche rogue-lite est coupée). La première va à un sort déjà possédé, la seconde est libre, 3 propositions chaque fois. Plus de limite de places sur les sorts et l'arme (`Carriers.Places` = 99 ; le choix n'affiche plus de nombre de places pour eux).
- Planche de contrôle : `docs/qa/captures/builds/` (12 mélanges de la première série ; 9 mélanges × 3 instants avec les nouvelles cartes, `*-1-depart`, `*-2-contact`, `*-3-apres`).

---

# Passe « tous les sorts » (branche `claude/builds-tous`, 2026-12-25) : contrat pour un sort quelconque

Écrit avant le code. Il vaut pour les 13 sorts existants et pour les 8 de `sorts-lot1`. **Les cartes ne connaissent pas les sorts** : tout ce qui suit est porté par la forme du sort (`SpellShape`), jamais par une carte.

## Ce qu'un sort fait pour entrer dans le moteur
1. **Lancer.** `BeginSpell` ; le premier objet (tir, mur, tornade, ligne, vague…) donne son `Id` au lancer : `_spellLaunch = id` (pour un tir : `projectile.LaunchId = projectile.Id`). Cet objet porte `Launch`, `Lineage` (0), `Scale` (1). `EndSpell` envoie `OnCast` avec `LaunchId` : c'est ce qui fait agir les cartes de départ (Fourche, Écho, Satellites…).
2. **Moment fort.** Le sort appelle `StrongMoment(owner, carrier, tags, subjectId, targetId, position, direction, damage, …, generation, launch: Launch, lineage: Lineage, scale: Scale)` à l'instant du tableau §3 de `SORTS_V3.md` (l'impact, la mise à feu, l'atterrissage, la cassure, chaque virage, le contact, l'arrivée, l'éclat, chaque renvoi, chaque coup de l'ombre). Les cartes d'impact y agissent (OnImpact). `targetId` = la personne touchée, -1 = le lieu. **Un sort qui n'appelle pas `StrongMoment` avec son `Launch` n'est pas dans le moteur** : ses cartes retombent sur l'ancienne règle (génération 0 seulement).
3. **Enfant réduit.** La forme redéfinit `SpellShape.SpawnChild(world, owner, in SpawnRequest)` (aujourd'hui un `if` par forme dans `CopyStandingSpell`, qui devient un appel virtuel) : elle fabrique une vraie copie d'elle-même à `request.Position` / `request.Direction`, à la taille `request.Scale` (0,65 de sa mère), avec `request.Lineage` et `request.LaunchId` copiés sur son état. Un enfant est toujours un objet du même type que sa mère, avec toutes les cartes du porteur (il les relit par `Carrier`). Il ne naît pas sous `PlayerTuning.MinScale`, ni au-delà des 40 objets du lancer.
4. **Compte et dégâts.** Tout objet vivant du lancer est compté par `LiveInLaunch(launch)` (40 au plus). Tout dégât passe par `ApplyHit` avec `HitInfo.LaunchId = Launch` : 60 au plus par personne et par lancer.
5. **Fin.** Un objet disparaît de sa propre liste quand il a fini : une chaîne finit toujours (une carte agit une fois par lignée, `Lineage & Instance.Bit`).

## Ce que les effets (et les marques de `Presentation`) peuvent lire
- Sur tout état de sort : `Launch` (ou `LaunchId`), `Lineage`, `Scale`, `Generation` ; les cartes : `world.Players[id].Kit.Loadout(state.Carrier).Instances`.
- Déjà en place : `ProjectileState`, `TornadoState`, `WallState`.
- Ajoutés par cette passe : `WaveState` (Vague) et `PendingLine` (Éclair, et les éclats-lignes) portent `Launch`, `Lineage`, `Scale`, `Generation`. Pic fendu et Zigzag sont des `ProjectileState` (`SpellShape.FliesAsShot`) : ils entrent par `LaunchSpell`, rien de neuf à lire ; leurs éclats de pic portent le `LaunchId` du pic. Traînée, Réacteur, Retour, Glaçon, Miroir n'ont pas d'état copiable : leur lancer porte l'`Id` de leur objet comme `Launch`, leur moment fort passe `launch = Id` (voir `StrongMoment`), et leur enfant est un éclat de leur élément (`CopySpark`, une ligne courte).
- `TornadoState` lit aussi `SeekTurnRate`, `SeekCone`, `BoomerangReturn`, `Returning` (Tête chercheuse et Boomerang agissent sur la tornade).
- Événement `SpellMoment` : inchangé (émis par `StrongMoment`).

## Ordre de travail
Pic fendu, Zigzag (tirs) ; Vague, Éclair ; Tornade, Muraille (reprise, cartes qui ne font rien) ; Retour, Traînée, Réacteur, Glaçon, Miroir, Vis-à-vis. Boule de feu : inchangée.

## Pour `sorts-lot1`
Un nouveau sort branche ces 3 appels (lancer, `StrongMoment`, `SpawnChild`) et c'est tout ; il n'ajoute aucune ligne au moteur. S'il fait un tir, il passe par `LaunchSpell` / `Spawn` et déclare `FliesAsShot => true`. S'il fait un objet qui reste, il déclare `MakesChildren => true` et `SpawnChild(...)`, et appelle `StrongMoment(...)` ; `EndSpell(..., subjectId)` donne l'`Id` de l'objet : c'est ce qui lui vaut le lancer, l'écho (`GameplayWorld.Standing.cs`) et les 40 objets (`LiveInLaunch` doit compter sa liste).

## État à la fin de la passe (branche `claude/builds-tous`, à vérifier au tableau ci-dessous)

**Branché au moteur** (lancer, moment fort, enfant réduit, 40 objets, 60 dégâts) : Boule de feu (inchangée), **Pic fendu** et **Zigzag** (tirs : toutes les cartes agissent comme sur la boule ; les éclats du pic portent le lancer), **Vague** (enfant = petite vague ; Boomerang = elle se retire en une vague qui revient), **Éclair** (enfant = petite ligne), **Tornade** (Tête chercheuse la fait virer, Écho la refait ; le Boomerang est écrit mais débranché : `TornadoBoomerang = false`, la chaîne ne finit pas en 25 s avec Division + Fourche + Écho), **Muraille** (Boomerang : un petit mur retombe vers toi, Écho), **Miroir** (nouveau moment fort : chaque renvoi).
**Branché à moitié** : Retour, Traînée de poudre, Réacteur, Glaçon, Vis-à-vis : (les tests 200 mélanges de Retour et du Miroir sont ignorés, leur scénario ne déclenche que 2 cartes) le lancer porte un lancer (`EndSpell` donne l'`Id`), leur moment fort passe le lancer, mais leur enfant est un **éclat-ligne** de leur élément (`CopySpark`), pas une vraie copie réduite du sort. Écho passe par `GameplayWorld.Standing.cs` pour tous les sorts qui ne volent pas.
**Pas fait** : les 6 nouvelles cartes (Avalanche, Semis, Satellites, Laisse, Pluie, Fusion) restent refusées par les sorts à moment fort ; `EveryTransformation_OnEveryCarrier_DoesSomethingOrIsRefused` était déjà rouge sur `main` (4 cases sans effet, 71 % < 75 %) et ne peut pas passer tant que ces 6 cartes sont refusées presque partout et que Fusion et Avalanche n'ont rien à faire seules ; la moyenne de `Builds_FortyBalls` (PlayMode, Presentation) n'est pas mesurée.

# Passe v10 « toutes les cartes sur tous les sorts » (branche `claude/cartes-partout`, 2026-12-25)

Remplace ci-dessus « Branché à moitié », « Pas fait » et le refus des 6 cartes par les sorts à moment fort.

**De vraies petites copies.** Les états de Glaçon, Réacteur, Retour, Traînée, Miroir et Vis-à-vis héritent de `LotObject` (`Launch`, `Lineage`, `Scale`, `Generation`). Enfants :
- Retour : une petite étincelle se plante plus loin, un petit éclair la rejoint (0,35 s). Le lanceur ne bouge jamais.
- Traînée : une courte ligne déjà versée, qui prend feu en 0,18 s. Réacteur : un petit jet vole seul et se pose (`SmallJets`). Glaçon : un petit bloc glisse 0,45 s et éclate (`SmallIceBlocks`).
- Miroir : une petite plaque, 2 tirs, moitié moins longtemps. Vis-à-vis : une petite ombre comptée dans son lancer.
- `CopySpark` n'existe plus. Un parcours qui cherche « le » bloc, « le » jet d'un joueur lit `IceBlocks` / `Jets`, qui n'ont que ceux des lanceurs.

**Les 6 cartes.** `SpellShape.AcceptsBuildCard` : tout sort qui a un enfant (`MakesChildren`) ou qui tire (`FliesAsShot`). Un sort à enfant accepte aussi toute carte de la forme « moment ». Chaque sort appelle dans son pas `LotTurn` (Laisse), `LotGrow` (Avalanche), `LotSow` (Semis), `Orbits` (Satellites) ; le reste est dans `GameplayWorld.SixCards.cs`.
- **Avalanche** grossit avec le chemin ; ce qui attend (collet, sosie, miroir, mur, pente) grossit avec le temps, ×2 au plus. Éclair et Retour : plus le trait est long, plus il est large. Saute de vent : souffle une seconde fois, plus large.
- **Semis** : une graine tous les 2 m, ou toutes les 1,25 s sur place. Muraille : deux petits murs se lèvent à ses bouts quand elle est tombée.
- **Satellites** : Tornade, Miroir, Vis-à-vis, Sosie et Déménagement tournent eux-mêmes. Les autres : 3 petites boules (`CardOrbs`, 6 s) ; qui en touche une reçoit la petite copie du sort ; relancer envoie tout.
- **Laisse** : le trait, le mur au moment de tomber, l'étincelle, le collet, la plaque, l'ombre suivent la visée ; Glaçon : le bloc glisse où tu vises ; Réacteur : la flamme suit la visée, le vol suit le stick ; Traînée : le feu continue 3 m où tu vises ; Roulis : tu peux marcher pendant que tu penches.
- **Pluie** : le sort part comme d'habitude, et 3 gouttes tombent là où tu vises, chacune est une petite copie (`_dropping` : à cet endroit exact). « Là où tu vises » = sur la première personne à ±25° de la visée, sinon à 80 % de la portée.
- **Fusion** : un jumeau naît à côté du sort et le rejoint (taille ×1,3) ; si le sort est déjà fini, il en fait une petite copie. Deux copies qui se touchent n'en font qu'une, 3 fois au plus ; le premier objet du lancer n'est jamais avalé. Vaut aussi pour les tirs : Fusion seule agit donc sur la boule de feu.

**Boomerang sur Tornade** : remis. Seule la tornade du lancer (`Generation` 0) revient, une fois ; ses copies ne reviennent pas, comme pour la Vague et la Muraille : la chaîne finit.

**Paires refusées par le sort, à trancher par le client** : Sosie et Saute de vent avec Relais, Vol de vie ou Feu d'artifice (ces deux sorts ne font pas de dégâts eux-mêmes) ; Glisse avec la famille Eau (il est déjà d'eau).

**Tests** : `SpellLotTests.EverySpell.cs` pose chaque carte sur chacun des 21 sorts et compare ce que les joueurs subissent (PV, position, coups), jamais la seule présence d'un objet.
