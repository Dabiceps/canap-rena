# anim-corps : mouvements du corps et branchement des armes

Branche `claude/anim-corps-37c61e` (contient `claude/anim-melee-6d87a5` et `claude/anim-distance-b0a9c0`). Purement visuel : aucune règle, durée ni aucun dégât n'a changé.

## Ce qui est branché
- **Une garde et une course par arme** (7 armes), avec repli sur les communes si un fichier manque. Même cycle et mêmes appuis : changer d'arme en courant garde la foulée.
- **Coup en courant** : les jambes courent, le bassin et le buste prennent la rotation, l'inclinaison et une part du poids du clip.
- **Deux mains** sur épée lourde, lance, arc et arbalète. La place de la main gauche est lue dans chaque clip, puis tenue par IK. Elle lâche pour un sort, un dash, une chute ou quand le coup est paré, puis revient. Arc en course : main libre, voulu.
- **Poids** : le corps se penche au départ, à l'arrêt et au demi-tour ; pas de saut entre deux clips ni au changement d'arme.
- **Arc et arbalète** : l'arme suit les mains ; au tir, seul un petit lacet la ramène sur la visée.

## Mouvements du corps refaits
Dash, coups reçus (4 côtés, léger et lourd dès 20 de dégâts), parade, parade réussie, attaquant paré, sort lancé, sort posé au sol, mort vers l'arrière (gardée) ou vers l'avant, chute, victoire (le gagnant immobile en fin de round).
Les coups reçus et le buste des sorts s'ajoutent au mouvement en cours : ils ne bloquent rien.

## Où
| Quoi | Fichier |
|---|---|
| Choix des clips, temps | `Code/MapArt/HeroMotion.cs`, `HeroGesture.cs` |
| Bassin, inclinaisons, réactions, raccords | `Code/MapArt/HeroPose.cs` |
| Données lues dans les clips | `Code/MapArt/HeroClips.cs`, `Resources/HerosHommeClips.asset` |
| Arme en main | `Code/MapArt/HeroWeapon.cs` |
| Import et animator | `Code/Editor/ProjectSetupHero.cs` |
| Clips du corps | `docs/art/persos/blender/v6/corps_*.py` |

**Changer un clip** : l'exporter, le copier dans `Art/Models/Characters/HerosHomme/`, lancer le menu `CanapRena/Build hero character`. Les tables `Twist` des équipes ne servent plus : la rotation du bassin est lue dans le clip.

## Refaire les images
`v6/unity.sh <dossier> PlayMode HeroBoardTests` avec `HERO_BOARD=<dossier>`, puis `v6/planche.sh`.

## Vérifié (2026-12-23)
- PlayMode complet 56/56, EditMode complet 729 verts, 1 ignoré. `Kit_TheBladeIsInFront_WhenTheDamageFalls` vert.
- Main gauche à 3,4 cm au plus de l'arme au repos, en course, au coup et après un sort (`HeroStanceTests`).
- Code d'animation des 4 persos : 0,09 ms par image, aucune allocation. Les 7 maps à 4 joueurs : 3,6 à 4,6 ms par image au départ du round. Pas de mesure « avant » pour comparer.
- Images et vidéo muette : `docs/art/persos/planches-v6/jeu/`.

## Changé dans les tests
- `Hero_RunsAndStrikes_LikeTheSimulation` : la lame de l'épée légère doit partir de la droite de plus de 5° (60° avant). La nouvelle taille est courte et croise l'axe à 0,08 s.
- `Kit_WeaponGestures_ImageByImage` : corde de l'arc tirée à 0,43 m (0,35 avant).

## Doutes
- **Victoire** : épée redressée après le dernier passage de tests ; vue dans Blender sous 4 angles (`victoire-4-angles.png`), pas revue en jeu.
- **Paré, contre, coups reçus** : captures obtenues en envoyant l'événement du jeu à la main, pas par un vrai échange entre deux joueurs.
- **Coup léger de face** : discret vu d'en haut, le flash blanc et le recul portent l'essentiel.
- **Épée légère en courant** : la lame passe de derrière à devant en 3 images, durée imposée par le coup.
- **Mort vers l'arrière** : ancien clip gardé.
