# Format de map (grille de blocs) : versions 1 et 2

**Statut : prêt** (une seule décision ouverte, la caméra : voir « Questions » en bas ; elle ne bloque pas le chargeur).

Propriétaire : level designer. Exemple complet : `game/Assets/_Project/Resources/Maps/ILOT.json`, plan : `docs/level/ILOT_plan.png`.

## Conventions
- 1 unité Unity = 1 m = 1 bloc. Axes Unity : X à droite, Y en haut, Z en avant.
- La case `(x, z)` occupe `[x, x+1] × [z, z+1]` en plan, origine de la grille = case (0,0) à `x = 0, z = 0`. Le chargeur peut décaler l'arène (par exemple la centrer) avec un seul vecteur.
- Altitude : le **niveau L** est un sol dont la **face supérieure est à y = L** (le niveau 0 a sa face à y = 0, comme le sol de `ControllerTest`). Une colonne de niveau L est pleine de y = L−1 à y = L (ou plus bas, à la discrétion du chargeur).
- `grid` est un tableau de `depth` chaînes de `width` caractères. **`grid[z][x]`** : la première chaîne est la ligne z = 0, la dernière la ligne z = depth − 1. Un caractère = une case ; son sens vient de `legend` (le chargeur ne code aucun caractère en dur).

## Champs du JSON
| Champ | Type | Sens |
|---|---|---|
| `formatVersion` | int | 1 ou 2 (champs en plus, tous optionnels : voir « Version 2 »). Le chargeur refuse une autre valeur. |
| `id`, `name` | string | Identifiant technique, nom affiché. |
| `width`, `depth` | int | Nombre de cases en X et en Z. |
| `cameraYawDegrees` | float | Lacet de la caméra (Unity, 0 = regarde vers +Z, sens horaire vu du dessus). 45 : la caméra est du côté (−X, −Z) et regarde vers (+X, +Z). Le « fond » de l'arène est le coin (+X, +Z). |
| `cameraPitchDegrees` | float | Inclinaison vers le bas (GDD §3 : ≈ 50°). |
| `legend` | objet | Un caractère → un type de case (ci-dessous). |
| `grid` | string[] | La carte. |
| `spawns` | liste | `{slot, x, z, yawDegrees}` : `slot` 0 à 3 (ordre de joueur, le chargeur associe slot → joueur), case, orientation initiale (lacet Unity, même convention que la caméra). Le joueur apparaît au **centre de la case**, à l'altitude de son niveau (`(x+0.5, niveau, z+0.5)`). Un spawn est toujours sur une case `floor`. |
| `allowedEvents` | string[] | Événements aléatoires autorisés sur cette arène (GDD §6.3, pas avant J3). **Vide** pour L'Îlot. |
| `suddenDeath` | objet | Voir plus bas. |

## Types de cases (`legend[c].kind`)
| kind | Champs | Géométrie |
|---|---|---|
| `void` | | Rien. On tombe (ring-out). Toute case hors grille est du vide. |
| `floor` | `level` (0, 1 ou 2) | Sol praticable, face supérieure à y = `level`. Le **tertre** est simplement du `floor` de niveau 1. |
| `wall` | `level`, `height`, `bounces`, `destructible` | Sol de niveau `level` + un bloc plein de `height` mètres dessus. Bloque le déplacement ; `bounces: true` : les projectiles rebondissent. |
| `cover` | `level`, `height`, `bounces`, `destructible` | Idem `wall` (un couvert est un bloc plein). `destructible: true` : détruit par *Charge creuse* ; **tant que la destruction n'existe pas, le chargeur le traite comme fixe**. |
| `ramp` | `level`, `rises` (`+x`, `-x`, `+z`, `-z`) | Coin incliné : face supérieure à y = `level` du côté bas et `level + 1` du côté `rises`. Il relie le niveau `level` au niveau `level + 1` en une case. |

Caractères utilisés par la légende de ILOT.json : `.` vide, `0` `1` `2` sols, `w` mur bas, `C` couvert fixe, `D` couvert destructible, `^ v > <` rampes (le symbole indique le sens de la montée en plan : `^` monte vers +Z, `v` vers −Z, `>` vers +X, `<` vers −X). Les caractères sont libres, seule la légende fait foi.

## Mort subite
`suddenDeath.collapseRings` : liste ordonnée des anneaux qui s'effondrent, de l'extérieur vers l'intérieur. Anneau d'une case : `r = min(x, z, width-1-x, depth-1-z)`. Au pas k, toutes les cases d'anneau `collapseRings[k]` deviennent du vide (murs, rampes et couverts compris). `finalIsland` (`x0, z0, x1, z1`, bornes incluses) : la zone qui reste, pour information et validation. Le rythme (50 s, un anneau toutes les 5 s, annonce 1,5 s avant) vient du tuning du round, pas de la map. L'Îlot : anneaux 0 à 4, reste le 4 × 4 central (le tertre).

## Choisir une map
Les maps sont dans `game/Assets/_Project/Resources/Maps/`. `MatchHost` charge celle de `MatchSettings.MapId` (nom du fichier) ; vide ou introuvable : celle de la scène. Un menu les liste avec `Resources.LoadAll<TextAsset>("Maps")` et affiche `name`.

## Version 2 (les maps dessinées)
Tout est optionnel : une map v1 se charge comme avant. Exemple : `RUE.json`, **écrit par** `docs/level/src/rue.mjs` (modifier le script puis `node docs/level/src/rue.mjs`, jamais le JSON à la main ; le script refuse une case isolée). Les six autres (`BARRAGE`, `DRAGON`, `MAIN`, `RUCHE`, `EPAVE`, `CARRIERE`) viennent de `docs/level/src/maps.mjs [id] [-v]`, qui place aussi les départs et signale les pièges, les cases coupées et les zones qu'on n'a pas le temps de quitter.

| Champ | Sens |
|---|---|
| `view` | Vue dédiée qui dessine la map (`lanterns`, `dam`, `dragon`, `hand`, `hive`, `wreck`, `quarry` : palettes et réglages dans `Code/MapArt/MapTheme.cs`). Absent : blocs simples. |
| `cameraFov` | Champ de vision de la caméra de groupe. |
| `legend[c].from`, `to` | Rampe : hauteurs au-dessus de `level` du côté bas et du côté haut. Deux cases 0 → 0,5 puis 0,5 → 1 = 1 m en 2 m (26°). |
| `legend[c].look` | Ce que la case représente : `plaster`, `crate`, `bell`, `brick`, `earth`, `slate`… Dessin seulement, aucune règle. `hidden` : bloque sans rien dessiner (un décor le couvre). |
| `legend[c].ground` | Bloc : ce que devient son sol, vu quand le bloc est cassé. |
| `originX`, `originZ` | Où tombe le centre des planches dans la grille : place le paysage autour. |
| `roofs` | Maisons creuses : `{x0, z0, x1, z1, y, rise, tint}`, cases incluses. Le toit va de `y` à `y + rise`, une tranche par colonne x. La tranche tombe au premier mur qu'elle perd (pignons : au deuxième). |
| `decor.garlands`, `decor.lamps` | Guirlandes et lampadaires, sans collision. `zone` : la zone avec laquelle ils tombent. |
| `decor.things` | Autres décors sans collision : `{kind, x, y, z, yawDegrees, size, zone}` (`tower-roof`, `skull`, `rib`, `ring`, `honey`, `sail`, `bowsprit`). |
| `suddenDeath.zones` | Une chaîne par ligne, un chiffre par case : la zone qui s'effondre d'un bloc. Remplace les anneaux ; `collapseRings` donne l'ordre des zones. |
| `suddenDeath.intervalSeconds`, `announceSeconds` | Rythme propre à la map. Absent : tuning du round. Tout doit être tombé avant 90 s, le round est coupé là. |

**Règle utile :** on marche sur le dessus d'un bloc, et un bloc cassable qui casse laisse son sol à `level`. La terre, l'argile, les corniches et le bord du pont sont donc des blocs cassables bas. Ils touchent toujours un sol où l'on marche, sinon on resterait coincé dans le trou.

## Plan de L'Îlot (vue du dessus, +X à droite, +Z en haut ; chiffres = spawns slot+1, tous sur sol de niveau 0)
```
13 0 0 0 0 w w w w w w 0 0 0 0
12 0 0 0 0 0 0 0 0 0 0 0 0 0 0
11 0 0 4 0 0 0 D D 0 0 0 3 0 0
10 0 0 0 0 0 0 0 0 0 0 0 0 0 0
 9 w 0 0 0 0 0 v v 0 0 0 0 0 w
 8 w 0 0 0 0 1 1 1 1 0 0 0 0 w
 7 w 0 D 0 > 1 1 1 1 < 0 D 0 w
 6 w 0 D 0 > 1 1 1 1 < 0 D 0 w
 5 w 0 0 0 0 1 1 1 1 0 0 0 0 w
 4 w 0 0 0 0 0 ^ ^ 0 0 0 0 0 w
 3 0 0 0 0 0 0 0 0 0 0 0 0 0 0
 2 0 0 1 0 0 0 D D 0 0 0 2 0 0
 1 0 0 0 0 0 0 0 0 0 0 0 0 0 0
 0 0 0 0 0 w w w w w w 0 0 0 0
   0 1 2 3 4 5 6 7 8 9 0 1 2 3
```
Spawns : slot 0 = (2,2) regard 45°, slot 1 = (11,2) regard 315°, slot 2 = (11,11) regard 225°, slot 3 = (2,11) regard 135° (tous tournés vers le centre). Rotation de 90° de l'arène : `(x, z) → (13−z, x)`.

## Checklist GDD §7.1 pour L'Îlot
| # | Règle | État |
|---|---|---|
| 1 | Taille 14 × 14 ; traversée ≈ 3 s | Tenu : diagonale ≈ 18 m, `moveSpeed` 6 m/s ≈ 3,1 s (au tuning par défaut, couverts et tertre contournés compris, ordre de grandeur) |
| 2 | 3 niveaux max, niveau 2 côté fond, < 30 % caché | Tenu : niveau 1 seulement (tertre 4 × 4 au centre), aucun niveau 2 ; murs et couverts de 1 m cachent un liseré d'environ 1 m derrière eux (estimé à la main, bien sous 30 %) |
| 3 | ≥ 50 % du périmètre sur le vide, le reste en murs bas | Tenu : 32 des 56 segments de bord sur le vide (57 %), 24 en murs bas (6 par côté, au milieu) |
| 4 | 4 à 8 couverts de 1 à 2 blocs, ≥ moitié destructibles, pas de couloir > 2 de large sans sortie | Tenu : 4 couverts de 2 blocs, 4 destructibles ; le couloir entre mur et couvert est large de 1 et ouvert aux deux bouts |
| 5 | Spawns en rotation 90°, aucun en ligne de tir au départ | Tenu : vérifié par script (rayons entre 9 points de chaque case de spawn, 0 rayon libre ; un bloc de 1 m ou plus compte comme bloquant). **Non tenu si les couverts destructibles sont détruits**, ce qui est voulu |
| 6 | Rampes de 1 bloc, jamais > 3 s pour atteindre un point | Tenu : 8 rampes (2 par face du tertre), toutes les 164 cases praticables sont atteignables depuis un spawn |
| 7 | Sol calme, vide sombre | Donnée seulement : un seul type de sol, pas de détail ; le rendu (teintes) est à l'artiste |
| 8 | Ordre d'effondrement défini | Tenu : anneaux 0 à 4, îlot final 4 × 4 = le tertre |
| 9 | Arène en données | Tenu : `ILOT.json` |

## Questions
1. **Caméra** : `INTEGRATION.md` ne fixe pas encore la caméra. J'ai pris yaw 45° et pitch 50° (GDD §3) ; la scène `ControllerTest` utilise pitch 40° et FOV 50. À confirmer par le lead dev ; le chargeur n'en dépend pas, et ces deux champs ne servent qu'à la caméra de la scène.
2. **Rebond sur couvert** : `bounces` est faux pour les couverts (ils absorbent) et vrai pour les murs bas (GDD §7.1.3). À changer en donnée si le tuning veut l'inverse.
