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
