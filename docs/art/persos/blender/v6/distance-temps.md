# Armes à distance : contrat avec le branchement Unity

Clips faits par `distance_clips.py`, relus et mesurés par `distance_vues.py`. Fichiers : `game/Assets/_Project/Art/Models/Characters/HerosHomme/heros-homme-<clip>.fbx`, 60 images/s (gardes : 30). Pas de `.meta` pour les nouveaux clips : Unity les crée à l'import.

**Durées, phases et vitesse de pied inchangées.** Bassin et jambes des courses : copiés de `heros-homme-course.fbx`, donc mêmes appuis (0,04 et 0,54), même cycle (22,4/24 s), même `RunSpeed`.

## Règle commune
- L'arme **suit l'os `Weapon.R`**, avec l'inclinaison déjà dans `HeroWeapon.cs` (arbalète : aucune ; arc : `BowTilt` ; disque : `DiscTilt`). Les poses sont faites pour ça.
- Le redressement à plat vers la visée (`level`, `_aim`) **casse les nouvelles gardes** : l'arme quitterait les mains. À couper en garde et en course. Pendant le tir, garder au plus une petite correction de lacet, surtout en courant ; debout, l'arme est déjà droit devant au moment du tir.
- Repères des points : celui de l'arme dans Unity (avant = -X, haut = +Y). `LeftGrip` ne change pas.
- `Twist` : même sens que dans `HeroMotion.cs` (opposé du lacet du bassin dans le clip). **À remplacer**, sinon le buste part du mauvais côté en courant. `Eyes` = 0 partout : la tête regarde déjà la cible.

## Arbalète
| Clip | Durée | Repères |
|---|---|---|
| `garde-arbalete` | 2 s, boucle | crosse près de l'épaule droite, nez vers le bas, pied gauche devant |
| `course-arbalete` | 0,933 s, boucle | arme en travers devant le buste, qui balance peu |
| `arbalete` | 0,2667 s | épaulée à 0,0833 = **départ du carreau** ; recul au plus fort à 0,1167 ; retour dès 0,16 |
| `recharge` | 1,25 s | corde saisie 0,27, tirée 0,34 à 0,62, main à la ceinture 0,80 à 0,86, **carreaux posés 0,96**, reprise du fût 1,20 |

- Main droite sur la poignée. Main gauche sous le fût, en **(-0,23 ; 0,075 ; 0)** : nouvelle valeur de `StockHold`. Elle y est en garde, en course et pendant le tir ; pas pendant la recharge.
- `Recoil` : à mettre à 0, le recul (10° et 8 cm) est dans le clip.
- Pendant la recharge, montrer les carreaux à 0,95 du clip plutôt qu'à la fin serait plus juste (facultatif).
- Twist `Arbalete` : `0f, 36f, 0.05f, 36f, 0.1167f, 42f, 0.2667f, 36f`
- Twist `Recharge` : `0f, 36f, 0.2f, 22f, 0.34f, 20f, 0.43f, 26f, 0.62f, 44f, 0.8f, 36f, 1.25f, 36f`
