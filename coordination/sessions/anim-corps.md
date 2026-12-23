# anim-corps : mouvements du corps et branchement des armes

Branche `claude/anim-corps-37c61e` (contient les effets et la première livraison des deux équipes d'animation ; reprise de l'étape 2 en bas). Purement visuel : aucune règle, durée ni aucun dégât n'a changé.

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

---

# Reprise : étape 2 (lance, arc, puis les cinq autres armes)

**Ne rien intégrer avant le message de la session principale** : tout se fusionne et se teste en une fois.

## État
- Étape 1 finie : `claude/vfx-impacts-1f9b51` (517a201) et `claude/vfx-sorts-jeu-d2458a` (59950e4) sont fusionnées ici, sans conflit. Le commit de l'étape 1 est celui qui ajoute cette section.
- Raccords relus : les traînées (`WeaponTrails`) et les passifs sur la lame (`MagicView.Bodies`) lisent le transform du modèle en main ; `CombatFx` (ordre 60) passe après `HeroWeapon` (50).
- Corrigé : `StepGround` créait un objet en mémoire à chaque pas. `Hero_FourPlayers_AllocateNothing` le vérifie et nomme maintenant le composant fautif.
- **Suites complètes pas relancées depuis cette fusion**, seulement des tests filtrés.

## À fusionner
| Branche | Commit reçu | Contenu |
|---|---|---|
| `claude/anim-melee-6d87a5` | 51c482f | lance : garde, course, coup |
| `claude/anim-distance-b0a9c0` | bdd8870 | arc : garde, course, tir |

Les cinq autres armes viendront par-dessus : prendre le dernier commit annoncé. Contrats : `melee-temps.md` et `distance-temps.md` dans `docs/art/persos/blender/v6/`. Ignorer les tables `Twist`, la rotation est lue dans les clips. Les FBX du jeu sont ceux de `Art/Models/Characters/HerosHomme/` : vérifier que la fusion les apporte, puis lancer `Heros`.

## Lance : à coder
- Avancer le modèle de 0,72 m vers la pointe : position locale sous `Weapon.R` `(-0.108, 0.614, -0.360)`, rotation inchangée. `WeaponModels.Create` met aujourd'hui `localPosition` à zéro. Clips et décalage vont ensemble.
- **Piège** : `ProjectSetupHero` enregistre la place de la main gauche par rapport au poing, et `HeroWeapon` l'applique dans le repère du modèle. Il faut le même décalage des deux côtés (par exemple un `HeldAt(model)` à côté de `HeldTurn`), sinon la main gauche part de 0,72 m.
- Contrôler : pointe à 1,935 m du poing, embout à 0,245 m derrière (calculé par l'équipe, jamais essayé dans Unity ; si la pointe recule, inverser le signe). La hampe coulisse dans la main gauche pendant le coup.
- La traînée mesure la pointe depuis l'origine du modèle : rien à changer en principe, à voir sur image.

## Arc : à coder
- La main gauche tient la corde en course aussi. Vérifier que `LeftHand` la reconnaît dans la nouvelle course.
- Dans `HeroStanceTests`, enlever la ligne `if (bow) run = 0f` : la course de l'arc doit être contrôlée comme le reste.
- Dans le tir : main gauche tenue de 0 à 0,80, libre de 0,817 à 1,05, revenue à 1,15.
- Rien à changer en principe : `BowTilt`, `StringHold`, `Pull` (0,43), pas de redressement hors du tir. Vérifier que le petit lacet de visée (`AimMost`, au plus 30°) ne tord pas l'arc quand il se relève et se recouche.

## Commandes, depuis la racine du worktree (Git Bash)
```
U=docs/art/persos/blender/v6/unity.sh; S=<dossier temporaire>
bash $U $S/r Heros                                  # reconstruit le héros
bash $U $S/r PlayMode "HeroStanceTests|Kit_TheBladeIsInFront_WhenTheDamageFalls"
HERO_BOARD=$S/img bash $U $S/r PlayMode HeroBoardTests   # images, puis v6/planche.sh
FX_PERF=$S/fx.txt VFX_PERF=$S/vfx.txt bash $U $S/r PlayMode "Perf_FourPlayers"
bash $U $S/r PlayMode ; bash $U $S/r EditMode       # complets, une fois à la fin
```
Le script prend et rend le verrou partagé, en batch et son coupé. Le lancer en arrière-plan sans délai court : il peut attendre son tour. Au plus 3 lancements d'un même test. Un passage peut modifier `docs/qa/COMBOS.md` : ne pas le commiter. Le client joue parfois sur ce PC : s'il demande une pause, rien ne tourne.

## Demandé à la fin
- EditMode et PlayMode complets sur l'état final ; dire ce qui a été relancé ou non.
- Temps par image à 4 joueurs avec coups **et** sorts ensemble : aucun test ne mélange les deux, `Perf_FourPlayersFighting` fait les coups et `Perf_FourPlayers` les sorts.
- Images regardées : lance et arc (repos, course, coup, vue de jeu et de près), mêlée à 4 avec sorts, coups et une mort. `FX_VIDEO` et `VFX_FILM` filment les effets, `KIT_VIDEO` les armes.
- `docs/art/persos/planches-v6/jeu/ensemble.mp4` : muette, 30 s au plus, caméra assez proche pour juger les gestes.
- Revoir en jeu la pose de victoire. Ne pas toucher à l'anneau blanc de `PlayerMarkers.cs`. Aucune règle, durée ni dégât ne change. Ni push ni fusion vers main.

# Étape 2 : les 7 armes intégrées (2026-12-23)
- Fusionnées : `anim-melee-6d87a5` (46dd574) et `anim-distance-b0a9c0` (cd11e74). La rotation du bassin est lue dans les clips : tables `Twist` ignorées.
- Lance : `HeroWeapon.HeldAt` avance le modèle de 0,72 m, lu aussi par `ProjectSetupHero` pour la main gauche. Mesuré en jeu : pointe à 1,935 m du poing, embout à 0,249 m derrière.
- Arc : les deux mains dessus en course aussi (1,3 cm au plus). L'exception du test est enlevée.
- Suites complètes sur cet état : EditMode 729 réussis sur 730 (1 ignoré), PlayMode 61 sur 64 (3 captures à la demande ignorées), aucun échec.
- 4 joueurs, coups et sorts ensemble, 1920x1080 (RTX 5060 portable) : 3,4 à 3,9 ms par image en moyenne, 95 % sous 4,4 ms. Une seule image à 236 ms, dans la première série avec les vrais effets des sorts, pas dans la seconde : cause non cherchée (préparation des shaders ?), à vérifier dans un build.
- Film : `ENSEMBLE=<dossier>` avec `Film_Ensemble` ; mesure : `FX_PERF=<fichier>` avec `Perf_FourPlayersFighting`.
