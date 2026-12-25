# Perfs : ce qui a été mesuré, et comment remesurer

Mesure du 2026-12-25 (branche `claude/perfs-v10`) : 4 joueurs, 3 sorts et 5 cartes chacun, maps RUE et RUCHE, 2 parties de 40 s par map, même graine.
Unity en mode test, 1920×1080, RTX 5060 portable, Ryzen 9 9955HX, aucun autre Unity ouvert, jeu du client fermé. Mode d'alimentation Windows : « Silent ».
« Avant » et « après » ont été lancés à la suite. Ce n'est ni un build, ni la vue Game de l'éditeur.

## En combat (moyenne des 4 parties)

| | avant | après |
|---|---|---|
| image moyenne | 6,82 ms | 6,63 ms |
| 1 % les plus lentes | 12,6 ms | 11,7 ms |
| pire image | 18,3 ms | 12,9 ms |
| dessins au plus | 1059 | 578 |
| mémoire créée par image | 1,7 à 2,2 Ko | 1,7 à 2,3 Ko |

60 images par seconde = 16,7 ms.

## Hors combat

| à-coup | avant | après |
|---|---|---|
| toute première ouverture de l'interface | 235 + 90 + 44 ms | 168 + 41 + 38 ms |
| ouverture des matchs suivants | 36 à 43 ms | 38 à 43 ms |
| premier écran de score | 48 ms | sous le seuil relevé (11 ms) |
| tirages suivants | jusqu'à 45 ms | sous le seuil relevé (11 ms) |

Le but est tenu en combat et entre les rounds, pas à l'ouverture d'un match (création de tous les objets de l'interface d'un coup).

## Les 5 postes, par image de combat (relevé détaillé, après, RUE puis RUCHE)

| poste | moyenne | images lentes |
|---|---|---|
| préparation du dessin (processeur), lumières comprises | 3,5 / 2,7 ms | 4,0 / 3,1 ms |
| animation (squelettes, tissu, gestes) | 1,3 / 1,2 ms | non séparé |
| effets des sorts et des coups | 0,8 / 0,7 ms | 0,9 / 0,9 ms (effets des sorts seuls) |
| interface (écran, barres de vie) | 0,65 / 0,6 ms | non séparé |
| simulation | 0,2 / 0,2 ms | non séparé |

Lumières ponctuelles, mesurées à part en les éteignant : 0,1 à 0,45 ms par image.

## Ce qui a changé

- **Sorts** (`MagicPool`, `Magic.hlsl`) : la même forme répétée part en un seul envoi. Une image dessinée deux fois (séparé, groupé) : 41 pixels d'écart au plus sur 2 millions, un bout de fissure tiré au hasard dans la formule.
  Nouveau shader dans `Art/Magie` : `#pragma multi_compile_instancing`, `MAGIC_BEGIN(v)` au début du vertex, `MAGIC_PASS(v, o)` dès que `o` existe, `UNITY_SETUP_INSTANCE_ID(i)` au début du fragment. Puis refaire `WarmList` (voir `WarmListTests`).
- **Interface** (`SpriteStore`, `MatchHud.Prepare`) : les images dessinées par le code le sont d'avance, sur les autres cœurs. Une nouvelle taille ou couleur d'image s'ajoute dans `MatchHud.Prepare` ; oubliée, elle est dessinée sur place comme avant.
  Le dessin passé à `SpriteStore.Get` tourne sur un autre fil : il ne lit aucun objet Unity.
- **Caméra, tissu** : lectures répétées supprimées, même résultat.

## Remesurer

Test `MatchPerfTests`, avec `MATCH_PERF` = fichier de sortie. Autres réglages : `MATCH_MAP` = RUE,RUCHE ; `MATCH_SECONDS` = 40 ; `MATCH_CARDS` = 5 ; `MATCH_GAMES` = 2 ;
`MATCH_TRACE` = 1 (détail par poste, fausse les temps) ; `MATCH_TWICE` = 1 (compare séparé et groupé) ; `MATCH_DARK` = 1 (sans lumières ponctuelles) ; `MATCH_SHOTS` = dossier d'images.
