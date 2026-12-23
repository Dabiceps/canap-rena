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
