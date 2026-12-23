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
| `recharge` | 1,25 s | corde saisie 0,27, tirée 0,34 à 0,62, main à la ceinture 0,80 à 0,86, **carreaux posés 0,96**, main reposée sur le fût à 1,25 |

- Main droite sur la poignée. Main gauche sous le fût, en **(-0,23 ; 0,075 ; 0)** : nouvelle valeur de `StockHold`. Elle y est en garde, en course et pendant le tir ; pas pendant la recharge.
- `Recoil` : à mettre à 0, le recul (10° et 8 cm) est dans le clip.
- Pendant la recharge, montrer les carreaux à 0,95 du clip plutôt qu'à la fin serait plus juste (facultatif).
- Twist `Arbalete` : `0f, 36f, 0.05f, 36f, 0.1167f, 42f, 0.2667f, 36f`
- Twist `Recharge` : `0f, 36f, 0.2f, 22f, 0.34f, 20f, 0.43f, 26f, 0.62f, 44f, 0.8f, 36f, 1.25f, 36f`

## Arc
| Clip | Durée | Repères |
|---|---|---|
| `garde-arc` | 2 s, boucle | arc bas en travers, corps de profil, pied droit devant, main gauche **sur la corde au repos** |
| `course-arc` | 0,933 s, boucle | arc tenu bas à droite, main gauche **libre** (elle balance) |
| `arc` | 1,15 s | encoché à 0,10 ; pleine corde à 0,80 ; **la flèche part au relâché**, phase 0,80 ; la main s'ouvre de 0,80 à 0,817 et part en arrière ; fin du suivi 0,8667 ; garde à 1,15 |

- **`Pull` : 0,35 devient 0,43.** La corde se tire plus loin, jusqu'à la joue ; sans ça la main dépasse la corde de 8 cm. La charge va toujours en ligne droite de 0,10 à 0,80, donc un tir partiel reste juste.
- `StringHold` ne change pas : (0,225 ; -0,02 ; 0). La main y est en garde aussi, corde au repos, mais pas en course.
- Main droite sur la poignée, `BowTilt` inchangé.
- Twist `Arc` : `0f, -46f, 0.05f, -46f, 0.42f, -55f, 0.8f, -62f, 0.8667f, -65f, 1.15f, -46f`

## Disque
| Clip | Durée | Repères |
|---|---|---|
| `garde-disque` | 2 s, boucle | corps de profil, disque ramené sur le côté droit, bras gauche vers la cible, pied gauche devant |
| `course-disque` | 0,933 s, boucle | disque qui traîne derrière la hanche droite |
| `disque` | 0,45 s | élan jusqu'à 0,05 ; **départ du disque à 0,1167**, main devant, disque à plat ; suivi du geste jusqu'à 0,27 ; garde à 0,45 |
| `rattrape` | 0,40 s | main tendue à 0,06 ; **prise à 0,15** ; le corps absorbe jusqu'à 0,30 ; garde à 0,40 |

- Une seule main sur l'arme, la droite. `DiscTilt` inchangé. `Reach` de la main gauche : aucun.
- Pendant que le disque vole, garde et course se jouent telles quelles, main droite vide.
- Twist `Disque` : `0f, 48f, 0.05f, 18f, 0.0833f, -6f, 0.1167f, -22f, 0.2f, -36f, 0.27f, -40f, 0.36f, 4f, 0.45f, 48f`
- Twist `Rattrape` : `0f, 48f, 0.06f, 18f, 0.12f, 8f, 0.22f, 33f, 0.3f, 52f, 0.4f, 48f`
