# Mêlée v6 : temps des clips, pour le branchement

Contrat entre anim-melee (clips) et anim-corps (code). Les fichiers sont dans `game/Assets/_Project/Art/Models/Characters/HerosHomme/` et `docs/art/persos/export/`. Les `.meta` des nouveaux fichiers sont à créer par Unity.

## Commun
- **Durées de jeu** : inchangées. `Startup`, `Blow`, `Length` et `Hold` de `Gesture` restent les mêmes.
- **Dégâts** : la lame est devant dès `Startup` ; c'est cette pose que fige l'arrêt sur image.
- **Garde et course** : une par arme, en boucle. La première image de chaque garde est la pose de départ et de fin du coup.
- **Course** : bassin et pieds identiques à `heros-homme-course.fbx`, os par os. Même cycle (0,9333 s), mêmes appuis (0,04 gauche, 0,54 droite), même vitesse de pied : `RunSpeed`, `RunCycle`, `FootA`, `FootB` ne changent pas. La phase doit être gardée en changeant d'arme.
- **`Twist`** : à remplacer par la table de chaque arme. Les anciennes valeurs supposaient un bassin tourné dans l'autre sens. `Eyes` = 0 partout : la tête regarde déjà la cible.
- **Prise** : l'arme reste attachée à `Weapon.R`, sans rotation ajoutée. La prise dans la main ne change pas, sauf pour la lance (voir sa section).

## Dague
| Clip | Durée | Début du coup | Impact | Fin du coup | Début du retour |
|---|---|---|---|---|---|
| `garde-dague` | 1,6 s en boucle, 30 i/s | | | | |
| `course-dague` | 0,9333 s en boucle, 60 i/s | | | | |
| `dague` | 0,2167 s, 60 i/s | 0,0167 | 0,05 | 0,1167 | 0,1167 |

- **Tenue** : pied gauche devant, bas sur les jambes, dague dégagée devant la hanche droite, lame à plat et pointe vers la cible, main gauche ouverte de l'autre côté.
- **Coup** : fente du pied gauche (22 cm), bassin et épaule droite qui passent devant, bras gauche qui part en arrière. Bras tendu à 0,075. Pointe à 1,48 m devant aux dégâts (avant : 1,39 m), 1,59 m bras tendu.
- **`Twist`** : `0f, 34f, 0.0167f, 40f, 0.0333f, 14f, 0.05f, -12f, 0.075f, -24f, 0.1167f, -23f, 0.165f, 10f, 0.2167f, 34f`

## Épée lourde
| Clip | Durée | Début du coup | Impact | Fin du coup | Début du retour |
|---|---|---|---|---|---|
| `garde-lourde` | 2,4 s en boucle, 30 i/s | | | | |
| `course-lourde` | 0,9333 s en boucle, 60 i/s | | | | |
| `lourde` | 0,90 s, 60 i/s | 0,235 | 0,30 | 0,45 | 0,56 |

- **Tenue** : pied gauche devant, les deux mains sur la poignée devant la poitrine, lame à plat posée sur l'épaule droite, buste et tête penchés sous le poids. La lame suit l'épaule quand il respire et quand il court.
- **Coup** : le corps recule et se charge jusqu'à 0,18, pas du pied gauche (27 cm) posé à 0,25, le bassin ouvre, la lame part loin à droite bras allongés, passe devant à hauteur de poitrine et finit à gauche, pointe à 0,2 m du sol, corps plié derrière elle. Pose tenue de 0,45 à 0,56.
- **`Twist`** : `0f, 24f, 0.1f, 46f, 0.18f, 50f, 0.235f, 14f, 0.27f, -8f, 0.3f, -20f, 0.345f, -32f, 0.41f, -43f, 0.45f, -47f, 0.56f, -49f, 0.7f, -16f, 0.78f, 10f, 0.9f, 24f`

## Lance
| Clip | Durée | Début du coup | Impact | Fin du coup | Début du retour |
|---|---|---|---|---|---|
| `garde-lance` | 2,0 s en boucle, 30 i/s | | | | |
| `course-lance` | 0,9333 s en boucle, 60 i/s | | | | |
| `lance` | 0,55 s, 60 i/s | 0,10 | 0,15 | 0,25 | 0,25 |

- **Tenue** : de profil, pied gauche devant. Main droite à la hanche, juste devant le talon ; main gauche 0,42 m plus haut, avant le milieu de la hampe. Tout le fer et la moitié de la hampe dépassent devant.
- **Coup** : recul sur la jambe arrière, puis fente du pied gauche (48 cm) ; la hampe coulisse dans la main gauche, qui finit à 0,15 m de la droite. Bras tendu à 0,18, tenu jusqu'à 0,25.
- **`Twist`** : `0f, 44f, 0.06f, 54f, 0.1f, 34f, 0.125f, 10f, 0.15f, -4f, 0.18f, -14f, 0.25f, -14f, 0.38f, 16f, 0.55f, 44f`
- **Prise à déplacer dans `HeroWeapon.cs`** (lance seulement, sinon les mains tiennent le vide) :
  - Avancer le modèle de **+0,72 m le long de la hampe, vers la pointe**. Le poing tient alors le manchon arrière, au lieu du milieu.
  - Position locale du modèle sous `Weapon.R`, rotation inchangée : `Tilt(-30f, 10f) * Vector3.up * 0.72f`, soit `(-0.108, 0.614, -0.360)`.
  - Dans le repère Blender du modèle : `(0.108, 0.360, 0.614)`, l'axe de la hampe étant +Z incliné de (-30, 10) degrés.
  - Contrôle : la pointe doit être à 1,935 m du poing, l'embout à 0,245 m derrière. Calculé d'après l'inclinaison du modèle, pas essayé dans Unity.
- **Portée** (`WEAPON_SPEAR.range` = 3,00 m depuis le centre du joueur, plus le rayon de la cible) :

| Instant | Pointe devant le centre | Écart à 3,00 m |
|---|---|---|
| Dégâts, 0,15 | 2,45 m (avant : 1,69 m) | 0,55 m |
| Bras tendu, 0,18 à 0,25 | 2,71 m | 0,29 m |

## Épée légère
| Clip | Durée | Début du coup | Impact | Fin du coup | Début du retour |
|---|---|---|---|---|---|
| `garde-legere` | 1,8 s en boucle, 30 i/s | | | | |
| `course-legere` | 0,9333 s en boucle, 60 i/s | | | | |
| `frappe` | 0,36 s, 60 i/s | 0,033 | 0,06 | 0,16 | 0,21 |

- **Tenue** : escrime : pied droit devant, lame pointée vers la cible, main gauche en arrière. En course, la lame traîne basse derrière la hanche droite.
- **Coup** : fente du pied droit (22 cm), taille de droite à gauche ; la lame est dans l'axe aux dégâts (2° à droite, avant : 24°) et finit grande ouverte sur la gauche, à 71° de l'axe, tenue de 0,16 à 0,21. Le clip dure 0,3667 s (22 images), comme arrondi à l'image.
- **`Twist`** : `0f, -34f, 0.025f, -14f, 0.06f, -16f, 0.09f, -38f, 0.13f, -52f, 0.16f, -57f, 0.21f, -57f, 0.28f, -43f, 0.36f, -34f`
