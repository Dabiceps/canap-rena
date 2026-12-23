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
| `arbalete` | 0,2667 s | le poids passe sur la jambe avant ; épaulée à 0,0833 = **départ du carreau** ; nez au plus haut à 0,1167 ; corps au plus loin en arrière à 0,15 ; retour souple jusqu'à la fin |
| `recharge` | 1,25 s | corde saisie 0,27, tirée 0,34 à 0,62, main à la ceinture 0,80 à 0,86, **carreaux posés 0,96**, main reposée sur le fût à 1,25 |

- Main droite sur la poignée. Main gauche sous le fût, en **(-0,23 ; 0,075 ; 0)** : nouvelle valeur de `StockHold`. Elle y est en garde, en course et pendant le tir ; pas pendant la recharge.
- `Recoil` : à mettre à 0, le recul est dans le clip (nez relevé de 16°, arme reculée de 30 cm, bassin de 24 cm).
- Pendant la recharge, montrer les carreaux à 0,95 du clip plutôt qu'à la fin serait plus juste (facultatif).
- Twist `Arbalete` : `0f, 36f, 0.0667f, 32f, 0.1167f, 42f, 0.15f, 50f, 0.2667f, 36f` (**changé**)
- Twist `Recharge` : `0f, 36f, 0.2f, 20f, 0.34f, 16f, 0.43f, 26f, 0.62f, 50f, 0.8f, 28f, 0.96f, 32f, 1.12f, 40f, 1.25f, 36f` (**changé**)

## Arc
Au repos, l'arc est **couché** : branches à l'horizontale devant les hanches, corde vers le ventre, main gauche sur la corde. Il se redresse pour tirer.

| Clip | Durée | Repères |
|---|---|---|
| `garde-arc` | 2 s, boucle | arc couché, pente des branches 4°, pied droit devant |
| `course-arc` | 0,933 s, boucle | arc couché et stable (pente 7° au plus, cap ± 14°), les deux mains dessus |
| `arc` | 1,15 s | l'arc se redresse de 0 à 0,10 ; encoché à 0,10 ; pleine corde à 0,80 ; **la flèche part au relâché**, phase 0,80 ; fin du suivi 0,8667 ; l'arc se recouche de 0,95 à 1,15 |

- **Inclinaison : `BowTilt` ne change pas** (`Tilt(-30, 30)`), et c'est l'os `Weapon.R` qui couche l'arc. Le redressement à la verticale (`level`, `_aim`) doit être **coupé en garde et en course**, sinon l'arc se relève et quitte la main gauche. Pendant le tir, il n'est possible que de 0,10 à 0,95, et n'est pas nécessaire : l'arc est déjà droit et face à la cible.
- **Main gauche (`FreeHandOnWeapon`)** : 1 en garde, **1 en course (nouveau : elle était libre)**, 1 dans le tir de 0 à 0,80, 0 de 0,817 à 1,05, puis retour à 1 à 1,15.
- **Corde** : au repos en garde et en course, tirée de 0,10 à 0,80 seulement, puis droite dès le relâché. `StringHold` ne change pas : (0,225 ; -0,02 ; 0).
- **`Pull` : 0,35 devient 0,43** (déjà demandé). La charge va en ligne droite de 0,10 à 0,80, donc un tir partiel reste juste.
- Twist `Arc` (**le début et la fin changent**) : `0f, -34f, 0.05f, -42f, 0.42f, -55f, 0.8f, -62f, 0.8667f, -65f, 1.15f, -34f`

## Disque
| Clip | Durée | Repères |
|---|---|---|
| `garde-disque` | 2 s, boucle | genoux fléchis, disque à plat sur le côté droit, bras gauche plié devant le buste, pied gauche devant |
| `course-disque` | 0,933 s, boucle | coude rentré, disque à plat sur le côté droit, poignet presque droit |
| `disque` | 0,45 s | élan jusqu'à 0,05 (buste enroulé à 96°, le bassin repart avant lui) ; **départ du disque à 0,1167**, main devant, disque à plat ; la main traverse devant le corps jusqu'à 0,27 ; garde à 0,45 |
| `rattrape` | 0,40 s | main tendue à 0,06 ; **prise à 0,15** ; le corps absorbe jusqu'à 0,30 ; garde à 0,40 |

- Une seule main sur l'arme, la droite. `DiscTilt` inchangé. `Reach` de la main gauche : aucun.
- Pendant que le disque vole, garde et course se jouent telles quelles, main droite vide.
- Twist `Disque` : `0f, 44f, 0.0333f, 54f, 0.0833f, -8f, 0.1167f, -30f, 0.2f, -46f, 0.27f, -52f, 0.36f, -4f, 0.45f, 44f` (**changé**)
- Twist `Rattrape` : `0f, 44f, 0.06f, 18f, 0.12f, 8f, 0.22f, 33f, 0.3f, 54f, 0.4f, 44f` (**changé**)
