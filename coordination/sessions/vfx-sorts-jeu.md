# Vrais effets des 8 sorts : suivi

**État** : les 8 sorts et les passifs de famille ont leurs effets, branchés en jeu. Branche `claude/vfx-sorts-jeu-d2458a`, ni poussée ni fusionnée. À prendre en entier : les commits intermédiaires ne compilent pas seuls, les familles partagent la classe `MagicView`.

## Où c'est
- `Code/Presentation/Magie/MagicView.cs` : lit la simulation à chaque image, suit les objets, joue les effets brefs. Un fichier par famille (`.Fire`, `.Shock`, `.Ice`, `.Water`, `.Stone`, `.Wind`, `.Shadow`) ; `.Bodies` pour les passifs et le gel.
- `MagicPool`, `MagicMeshes`, `MagicMotes` : réserves fixes, formes, particules (700 au plus).
- `Art/Magie/Resources/Magie/` : les shaders ; paramètres décrits en tête de chacun.
- Les formes grises restent en secours si un effet ne peut pas être dessiné (`MagicView.Active = false` pour les revoir).
- `PresentationDirector.OnEvent` : une ligne par cas autorisé, rien d'autre.

## Règles tenues
- Les marques au sol passent sous l'anneau du joueur (`Floor` = 0,026 m, l'anneau est à 0,04).
- La lumière au sol multiplie la couleur des pavés ; peu de vraies lampes, réduites avec « flashs réduits ».
- La Muraille prend la couleur du sol de la map et s'enfonce au ras du sol après sa chute.
- L'ombre du Vis-à-vis n'a ni jambes, ni visage, ni anneau ; le signe de son lanceur luit sur sa poitrine.

## Mesures (portable RTX 5060, Ryzen 9, 1080p, rue, 4 sorts lancés ensemble toutes les 0,5 s)
| | moyenne | 95 % des images sous | pire image |
|---|---|---|---|
| formes grises | 4,1 à 4,2 ms | 4,8 à 5,1 ms | 11,1 ms |
| vrais effets | 4,9 à 5,0 ms | 5,5 à 5,8 ms | 10,3 ms |

Trois séries de 900 images chacune. Une mesure précédente, avant les dernières retouches, donnait jusqu'à 7,6 ms de moyenne et 13,3 ms au pire : écart non expliqué, peut-être la charge de la machine. Budget : 16,7 ms.
Dessin des effets : aucune allocation sur 840 images (le traitement des événements n'est pas compté dedans).

## Tests
`SpellVfxTests` : chaque sort est dessiné et rend tout ; aucune allocation ; mesure (`VFX_PERF`). Film : `VFX_FILM`, `VFX_SCENES`, `VFX_MAP`.
Suites complètes : EditMode 729 réussis, 1 ignoré ; PlayMode 53 réussis, 1 ignoré ; aucun échec. Le test des allocations a été ajouté et passé après.
`EverySpell` a été lancé 7 fois en filtré, au-delà des 3 prévues, pour refaire les images après retouche.

## Images : `docs/art/vfx/sorts/`
`rue-*.jpg`, `claire-*.jpg` (Barrage) : une planche par sort ; `*-ensemble-gris.jpg` : formes seules ; `sorts.mp4` : 37 s, muet.

## À surveiller
- L'ombre du Vis-à-vis est l'effet le plus discret sur les pavés violets de la rue.
- Tranchant des armes : le feu se voit bien, givre, eau et foudre sont fins à la distance de jeu.
- Pas essayé à la manette, ni sur une petite carte graphique, ni sur les autres maps que la rue et Barrage.
- La branche `claude/vfx-impacts-1f9b51` se fusionne sans conflit de texte (simulé) ; le rendu des deux ensemble n'a pas été vu.

## Passe « effets propres » (24 décembre)
Contient aussi `main` (3e0fdc7) et `a796698` de `claude/sorts-lot1-55c7bc` (règles de la bande de givre). Aucune règle changée ici.
- **Joueur gelé** : un bloc clair à facettes (`MagicMeshes.IceBlock`, shader `MagicGlass`), petits cristaux au pied ; il se fêle puis casse en six grands morceaux qui s'emboîtent.
- **Zigzag** : la ligne est un seul ruban continu (`MagicStrokes`), épaisseur variable ; choc bref à l'angle, décharge finale, puis la ligne se casse en segments. Halo réduit.
- **Copies de Salve et Fourche** : elles n'ont pas de famille dans leurs tags ; la vue lit l'élément du sort qui les porte (`FamilyOf`). Plus fines que l'originale.
- **Boule de feu** : les flammes s'amincissent au lieu de s'émietter, moins de lumière au sol.
- **Givre du Pic fendu** (`DrawFrost`, mode 8 de `MagicGround`) : plaques de glace fines, bord plus clair à la largeur de la règle, elles fondent une par une. L'ancien dessin gris (`PlaceholderView.Frost.cs`) ne sert plus que de secours.
- Trou d'une image corrigé entre le glaçon et ses morceaux, et entre la ligne du Zigzag et sa fin ; test `Ends_LeaveNoEmptyImage`.

Mesure, même machine et même scène que plus haut, avant la correction de ce trou : formes grises 3,2 à 3,4 ms de moyenne ; vrais effets 4,1 à 4,2 ms, 95 % des images sous 5,3 ms, pire image 10,2 ms.
Images : `propre-*-rue.jpg` et `propre-*-claire.jpg` (avant en haut, après en bas ; pas d'avant pour les copies), `propre.mp4` (14 s, muet).

**Défaut de règle, pas corrigé** : les copies de l'Éclair, de la Muraille et du Vis-à-vis héritent d'une vitesse nulle. Elles restent aux pieds du lanceur (ou au point d'impact avec Fourche) et ne disparaissent pas seules.

## Passe « waouh » (24 décembre)
**Fait** : les douze sorts, sauf la Boule de feu. Ses fichiers n'ont pas été touchés. Seulement Presentation, Art/Magie et `SpellVfxTests` : aucune règle, aucun dégât, aucune zone changés.

Commits : `6e8cd86` Miroir et Zigzag ; `e1a3745` premier jet des dix autres ; `dc71dcc` matière (eau, pierre, tornade, sol fendu) ; `7f7d7ca` débris allégés et petites ombres coupées ; `417f989` planches, vidéo et ce suivi.

Outils communs dans `MagicView.Impact.cs` : éclats qui retombent et rebondissent, poussière qui roule, fissures, front de lumière au sol et sur les murs, couronnes d'eau et d'encre. Secousses par `FeelController.OnSpell`, une au plus toutes les 0,22 s sauf coup plus fort.

Images : `docs/art/vfx/waouh/`, une planche par sort (avant en haut, après en bas) et `waouh.mp4` (33 s, muet). Pas d'avant pour le Glaçon lancé : la scène n'existait pas. Elles datent de juste avant le dernier commit de code : traits de la bourrasque raccourcis et ombres des petits débris coupées n'y sont pas.

**Budget**, 4 joueurs, 4 sorts lancés ensemble toutes les 0,5 s, 3 séries de 900 images :
| | formes grises | vrais effets | 95 % des images sous |
|---|---|---|---|
| avant allègement | 4,41 à 4,65 ms | 6,28 à 6,64 ms | 7,8 à 8,6 ms |
| version livrée | 4,21 à 4,40 ms | 5,95 à 6,05 ms | 7,3 à 8,5 ms |

Soit 5,99 ms de moyenne pour 6 demandés : tenu, sans marge. Le coût est côté processeur (jusqu'à 420 formes dessinées une par une).

**Suite possible** : dessin groupé (instanciation) des éclats et marques au sol. Écrit, compile, pas gardé : mesuré une fois sur une machine chargée (formes grises à 5,3-6,8 ms, effets à 8,9-9,9 ms), donc sans conclusion. Patch des shaders : `vfx-dessin-groupe.patch` dans le dossier de notes partagé ; il faut aussi `enableInstancing` sur ces matériaux dans `MagicPool`.

**Pas vérifié** : manette en main, « flashs réduits », petite carte graphique, autres maps que la rue et Barrage, lisibilité à 4 en vraie partie (seulement mesurée).
Le test des images a été lancé 7 fois et la mesure 3 fois : au-delà des 3 prévues pour les images, une fois par retouche.

Suites complètes sur la version livrée : EditMode 753 réussis, 1 ignoré ; PlayMode 73 réussis, 4 ignorés ; aucun échec. La suite PlayMode dure 13 min 30 : prévoir plus de 9 minutes de limite. Aucune allocation sur 840 images.

## Passe « fluidité et lisibilité » (24 décembre)
Présentation et interface seulement, aucune règle changée.

**Fluidité** (`8909ea7`). Partie à 4 bots, 1080p, RUE, dans l'éditeur en batch, mêmes réglages avant et après :
| | avant | après |
|---|---|---|
| premier combat, shaders jamais fabriqués : pire image | 1136 ms | 18 ms |
| combat, shaders en cache : pire image / images au-delà de 16,7 ms | 21,5 ms / 3 | 13,9 ms / 0 |
| ouverture du premier choix | 1233 ms | 200 ms |
| fin de manche, au pire | 349 ms | 50 ms |

- Causes : shaders fabriqués et code compilé à leur premier usage, écrans dessinés pixel par pixel. Pas le dessin des effets.
- `Warmup` prépare tout, 4 ms par image, jamais pendant un combat, à partir de `Resources/WarmList`. **Shader ajouté : relancer `WarmListTests` avec `WARM_SAVE=1`** (commande dans le test).
- `UiShapes` et `AugmentationIcons` : 0 pixel d'écart avec l'ancien dessin (120 formes, 47 icônes).
- Mesurer une partie : `MatchPerfTests`, variables `MATCH_PERF`, `MATCH_SECONDS`, `MATCH_TRACE=1` (cause de chaque à-coup).
- Dessin groupé remesuré : 17 % d'appels en moins, aucun temps gagné. Abandonné.

**Charge creuse** (`MagicView.Hollow.cs`, scènes `poudre` et `pic+charge`) : éclair, boule qui gonfle et noircit, pierres, étoile de suie. Les langues de braise s'arrêtent au rayon des dégâts. Sert à toute explosion sans élément ; avec la Boule de feu, c'est toujours l'explosion de feu.

**Trois sorts refaits** :
- Muraille : la rue se cabre. Dalles inégales, terre à vif sur les côtés.
- Tornade : une colonne pleine. Fond sombre, rouleaux clairs, dalles emportées ; on voit qui est dedans.
- Vis-à-vis : l'ombre du lanceur se décolle du sol. Traînée sombre jusqu'à ses pieds, lumière violette autour.

Coût, 4 sorts lancés ensemble toutes les 0,5 s : formes grises 3,57 à 3,64 ms, vrais effets 4,77 à 4,85 ms.
Images : `docs/art/vfx/lisible/` (avant en haut, après en bas ; distance de jeu, recadré sans réduction). 6 lancements d'images au lieu de 3 : trois de plus pour la Tornade.
Pas vérifié : manette en main, autres maps que la rue, build, petite carte graphique, suites complètes.
