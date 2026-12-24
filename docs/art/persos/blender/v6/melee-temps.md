# Mêlée v6 : temps des clips, pour le branchement

Contrat entre anim-melee (clips) et anim-corps (code). Les fichiers sont dans `game/Assets/_Project/Art/Models/Characters/HerosHomme/` et `docs/art/persos/export/`. Les `.meta` des nouveaux fichiers sont à créer par Unity.

## Commun
- **Durées de jeu** : inchangées. `Startup`, `Blow`, `Length` et `Hold` de `Gesture` restent les mêmes.
- **Dégâts** : la lame est devant dès `Startup` ; c'est cette pose que fige l'arrêt sur image.
- **Garde et course** : une par arme, en boucle. La première image de chaque garde est la pose de départ et de fin du coup.
- **Course** : pieds et place du bassin identiques à `heros-homme-course.fbx` (écart mesuré : 0,0 mm). **La règle « bassin identique » ne vaut plus pour sa rotation** : il est incliné de 12 à 22° vers l'avant et bouge à chaque foulée, les genoux compensent. Même cycle (0,9333 s), mêmes appuis (0,04 gauche, 0,54 droite), même vitesse de pied : `RunSpeed`, `RunCycle`, `FootA`, `FootB` ne changent pas. La phase doit être gardée en changeant d'arme.
- **En passant d'une course à l'autre** (arme changée, course commune) : mélanger les clips entiers. Prendre les jambes d'une course et le bassin d'une autre ferait glisser les pieds.
- **Coup en courant** : si seul le haut du corps joue le coup, la part de bascule donnée par le bassin est perdue (jusqu'à 40° pour la lourde, 34° pour la lance). Le buste garde la sienne, 20 à 26° en plus du bassin. À regarder en jeu.
- **Penché ajouté par le code** : ces courses sont déjà penchées. Si `HeroMotion` ajoute sa propre inclinaison, vérifier que le total ne plie pas trop le héros.
- **`Twist`** : à remplacer par la table de chaque arme. Les anciennes valeurs supposaient un bassin tourné dans l'autre sens. `Eyes` = 0 partout : la tête regarde déjà la cible.
- **Prise** : l'arme reste attachée à `Weapon.R`, sans rotation ajoutée. La prise dans la main ne change pas, sauf pour la lance (voir sa section).

## Dague
| Clip | Durée | Début du coup | Impact | Fin du coup | Début du retour |
|---|---|---|---|---|---|
| `garde-dague` | 1,6 s en boucle, 30 i/s | | | | |
| `course-dague` | 0,9333 s en boucle, 60 i/s | | | | |
| `dague` | 0,2167 s, 60 i/s | 0,0167 | 0,05 | 0,1167 | 0,1167 |

- **Tenue** : pied gauche devant, tapi, buste engagé (35 à 42°), épaule droite déjà en arrière ; dague dégagée devant la hanche droite, lame à plat et pointe vers la cible.
- **Coup** : il se ramasse en reculant, puis fente du pied gauche (30 cm) : l'épaule droite plonge, le talon arrière décolle, le bras gauche part en arrière. Pointe à 1,63 m devant aux dégâts (avant : 1,48 m), 1,88 m à la fin.
- **`Twist`** : `0f, 34f, 0.0167f, 39f, 0.0333f, 12f, 0.05f, -14f, 0.075f, -28f, 0.1167f, -31f, 0.165f, 10f, 0.2167f, 34f`

### Dague en rafale (2026-12-24)
Cinq nouveaux clips, 60 i/s, sans boucle. `dague` reste dans le dépôt, inchangé ; une fois la rafale branchée, il ne sert plus.

| Clip | État proposé | Durée | Début du coup | Impact | Fin du coup | `Hold` | Part de | Arrive à |
|---|---|---|---|---|---|---|---|---|
| `dague-ouvre` | `Dague-ouvre` | 0,2167 s (images 0 à 13) | 0,0167 | 0,05 (image 3) | 0,1167 (image 7) | 0,2167 | garde | pose gauche |
| `dague-a` (revers, gauche à droite) | `Dague-a` | 0,2167 s | 0 | 0,05 (image 3) | 0,1167 (image 7) | 0,2167 | pose gauche | pose droite |
| `dague-b` (coup droit, droite à gauche) | `Dague-b` | 0,2167 s | 0 | 0,05 (image 3) | 0,1167 (image 7) | 0,2167 | pose droite | pose gauche |
| `dague-fin-a` | `Dague-fin-a` | 0,20 s (images 0 à 12) | | | | 0,14 | pose droite, après A | garde |
| `dague-fin-b` | `Dague-fin-b` | 0,20 s | | | | 0,14 | pose gauche, après B ou l'ouverture | garde |

**Enchaîner** : `ouvre → A → B → A → B…`, puis la fin qui correspond au dernier coup.
- **Le jeu n'a rien à deviner** : chaque coup finit engagé, qu'un autre suive ou non. Si aucun coup ne part à la fin du retour de la simulation, jouer la fin. Un coup isolé = `ouvre` puis `fin-b`.
- **La fin est seulement visuelle** : elle se joue après le retour de la simulation et ne doit rien bloquer. Si le joueur court, dashe ou est touché, la couper.
- **Coup donné pendant la fin** : avant 0,07 s, reprendre la suite (B après `fin-a`, A après `fin-b`) avec un `Join` de 0,06 s ; plus tard, repartir par `ouvre`.
- **Durées de la simulation inchangées** : mêmes `Startup` 0,05, `Blow` 0,1167, `Length` 0,2167 que `Stab`, étirés pareil.
- **`Hold` = `Length`** pour ouvre, A et B : sinon le coup rend la main à la garde et le corps recommence à bouger.
- **Pas de `Join` entre deux coups qui s'enchaînent** : les poses sont identiques (écart mesuré 0,0° et 0,0 cm). `Show` en lance un quand le temps du clip recule, il faut l'éviter ici.
- **Arrêt sur image** : image 3 des trois coups, lame devant (-2 à -3° de l'axe).

| Mesure | Avant, à chaque coup | A et B |
|---|---|---|
| Voyage de la tête vers l'avant | 86 cm | 7 cm |
| Voyage du bassin vers l'avant | 47 cm | 4 cm |
| Pas du pied avant | 30 cm | 0 |
| Pointe devant le centre aux dégâts | 1,63 m | 1,67 m |

- **`Twist`**, s'il sert encore : ouvre `0f, 34f, 0.05f, -14f, 0.1167f, -31f, 0.2167f, -13f` ; A `0f, -13f, 0.05f, -9f, 0.1167f, -3f, 0.2167f, -3f` ; B `0f, -3f, 0.05f, -8f, 0.1167f, -14f, 0.2167f, -13f` ; fin-a `0f, -3f, 0.2f, 34f` ; fin-b `0f, -13f, 0.2f, 34f`.

## Épée lourde
| Clip | Durée | Début du coup | Impact | Fin du coup | Début du retour |
|---|---|---|---|---|---|
| `garde-lourde` | 2,4 s en boucle, 30 i/s | | | | |
| `course-lourde` | 0,9333 s en boucle, 60 i/s | | | | |
| `lourde` | 0,90 s, 60 i/s | 0,235 | 0,30 | 0,45 | 0,56 |

- **Tenue** : pied gauche devant, appuis larges, buste penché de 23 à 31° sous le poids ; les deux mains sur la poignée, lame à plat posée sur l'épaule droite. La lame suit l'épaule quand il respire et quand il court.
- **Coup** : il s'assoit sur la jambe arrière, buste renversé de 28° à 0,18 ; pas du pied gauche (30 cm) posé à 0,25, le bassin ouvre, le buste plonge, la lame en retard fait un grand arc et l'emporte : 66° à la fin, une seule ligne du talon arrière à la tête, pointe à 0,5 m du sol à 0,45. Pose tenue de 0,45 à 0,56, puis il se rattrape.
- **`Twist`** : `0f, 24f, 0.1f, 44f, 0.18f, 50f, 0.235f, 12f, 0.27f, -9f, 0.3f, -21f, 0.345f, -33f, 0.41f, -43f, 0.45f, -47f, 0.56f, -50f, 0.7f, -14f, 0.78f, 14f, 0.9f, 24f`

## Lance
| Clip | Durée | Début du coup | Impact | Fin du coup | Début du retour |
|---|---|---|---|---|---|
| `garde-lance` | 2,0 s en boucle, 30 i/s | | | | |
| `course-lance` | 0,9333 s en boucle, 60 i/s | | | | |
| `lance` | 0,55 s, 60 i/s | 0,10 | 0,15 | 0,25 | 0,25 |

- **Tenue** : de profil, pied gauche devant, ramassé derrière la hampe. Main droite à la hanche, juste devant le talon ; main gauche 0,42 m plus haut, avant le milieu de la hampe. Tout le fer et la moitié de la hampe dépassent devant.
- **Coup** : buste renversé de 28° sur la jambe arrière à 0,06, puis fente du pied gauche (45 cm) ; tout le corps passe devant et le pied arrière quitte le sol. La hampe coulisse dans la main gauche. Bras tendu à 0,18, tenu jusqu'à 0,25.
- **`Twist`** : `0f, 44f, 0.06f, 53f, 0.1f, 31f, 0.125f, 8f, 0.15f, -6f, 0.18f, -18f, 0.25f, -20f, 0.38f, 22f, 0.55f, 44f`
- **Prise à déplacer dans `HeroWeapon.cs`** (lance seulement, sinon les mains tiennent le vide) :
  - Avancer le modèle de **+0,72 m le long de la hampe, vers la pointe**. Le poing tient alors le manchon arrière, au lieu du milieu.
  - Position locale du modèle sous `Weapon.R`, rotation inchangée : `Tilt(-30f, 10f) * Vector3.up * 0.72f`, soit `(-0.108, 0.614, -0.360)`.
  - Dans le repère Blender du modèle : `(0.108, 0.360, 0.614)`, l'axe de la hampe étant +Z incliné de (-30, 10) degrés.
  - Contrôle : la pointe doit être à 1,935 m du poing, l'embout à 0,245 m derrière. Calculé d'après l'inclinaison du modèle, pas essayé dans Unity.
- **Portée** (`WEAPON_SPEAR.range` = 3,00 m depuis le centre du joueur, plus le rayon de la cible) :

| Instant | Pointe devant le centre | Écart à 3,00 m |
|---|---|---|
| Dégâts, 0,15 | 2,58 m (avant : 2,45 m) | 0,42 m |
| Bras tendu, 0,18 à 0,25 | 2,96 m (avant : 2,71 m) | 0,04 m |

## Épée légère
| Clip | Durée | Début du coup | Impact | Fin du coup | Début du retour |
|---|---|---|---|---|---|
| `garde-legere` | 1,8 s en boucle, 30 i/s | | | | |
| `course-legere` | 0,9333 s en boucle, 60 i/s | | | | |
| `frappe` | 0,36 s, 60 i/s | 0,033 | 0,06 | 0,16 | 0,21 |

- **Tenue** : escrime ramassée : pied droit devant, poids sur la jambe arrière, buste penché de 26 à 34°, lame pointée vers la cible, main gauche en arrière. En course (refaite le 2026-12-24), prise normale : lame presque à plat devant la hanche droite, ouverte vers la droite de 11 à 37° selon la foulée. Avant, elle pointait vers l'arrière. Même nom, même durée, mêmes appuis : rien à changer dans le code.
- **Coup** : détente de la jambe arrière, fente du pied droit (26 cm), taille de droite à gauche ; la lame est dans l'axe aux dégâts (1°), puis emporte le buste qui s'enroule vers l'avant (50°). Fin ouverte sur la gauche, à 63° de l'axe, tenue de 0,16 à 0,21. Le clip dure 0,3667 s (22 images), comme arrondi à l'image.
- **`Twist`** : `0f, -24f, 0.025f, -8f, 0.06f, -18f, 0.09f, -38f, 0.13f, -52f, 0.16f, -57f, 0.21f, -58f, 0.28f, -38f, 0.36f, -24f`
