# Conversation : la map rue dans Unity

Responsable : conversation « map rue ». Branches `claude/map-rue-bd6357` puis `claude/maps-reste`, commits locaux. Dernière mise à jour : 2026-12-22.

## Tester dans Unity
1. Ouvrir `Assets/_Project/Scenes/Dev/RueTest.unity`, puis Play.
2. Rejoindre avec Entrée (clavier) ou A (manette), puis Entrée ou Start : 2 à 4 joueurs.
3. La mort subite commence à 50 s. `IlotTest.unity` reste là pour les tests.

## Fait
- **Map jouable** : `Data/Maps/RUE.json`, écrite par `docs/level/src/rue.mjs`. 818 m², dont 666 cases praticables ; deux rues, 2 m d'écart entre elles ; 9 maisons creuses avec toit, escaliers et rampes à 26°, caisses cassables de 1 m, 4 cloches qui renvoient les sorts.
- **Format v2** (`docs/level/FORMAT_MAP.md`) : toits, rampes douces, décor, zones de mort subite. Les maps v1 se chargent comme avant.
- **Toits** : ils tombent par tranche quand un mur casse, et reviennent au round suivant.
- **Caméra de groupe** : cadre les joueurs vivants avec 15 % de marge, se rapproche jusqu'à 60 % de la distance maximale. Un toit, un mur ou une cloche devant un joueur s'ouvre en fenêtre tramée.
- **Mort subite par zones** : les 4 zones de la rue du bas, puis 3 de la rue du haut ; il reste un îlot. Chaque zone tremble et passe en bandes rouges pendant 3 s, puis glisse dans la pente.
- **Look C** : décor peint en coordonnées monde, persos toon avec contour, nuit, lanternes, règle de hauteur, rampes en barres claires.

## Décisions prises ici
- **Échelle** : persos de 2 m à l'écran. La simulation n'a pas changé, elle comptait déjà un corps de 1,8 m de haut et 0,4 m de rayon. Portées, vitesse et couverts de 1 m sont donc inchangés.
- **Portes** : la planche validée n'en avait pas. Chaque maison a une porte de 1 ou 2 cases côté rue, pour que personne ne reste enfermé.
- **Cloche déplacée** : une cloche fermait une ruelle de 5 cases après la chute de deux zones. Trouvé par le test, corrigé, et le générateur le contrôle maintenant.
- **Rythme** : une zone toutes les 5 s, annoncée 3 s avant (1,5 s sur l'îlot), parce que la plus longue fuite prend 2,7 s à pied. Dernière chute à 83 s, avant la limite de 90 s.
- **Réglages de rendu communs à tout le jeu** : ombres jusqu'à 90 m (50 avant) en 4096, anticrénelage ×4, 8 lumières par objet. Le post-traitement n'était relié à rien dans `URP_Renderer.asset`, donc aucun effet de halo n'a jamais pu s'afficher, look test compris : c'est branché.

## Mesuré
Méthode : test PlayMode `RueMatchTests.Perf_*` dans l'éditeur en batch, 4 joueurs immobiles, 1920 × 1080, RTX 5060 Laptop et Ryzen 9 9955HX. On chronomètre l'image entière en attendant la carte graphique à chaque fois, donc plutôt pessimiste. Relancer : variable `RUE_PERF` = fichier de sortie.

| Scène | Moyenne | 95 % sous | Pire image |
|---|---|---|---|
| Îlot, avant | 1,45 ms | 2,47 ms | 9,7 ms |
| Îlot, après | 1,39 ms | 2,35 ms | 7,7 ms |
| Rue en blocs simples, avant le look | 3,67 ms | 4,66 ms | 12,2 ms |
| Rue finie, au départ | 3,89 ms (257 i/s) | 5,32 ms | 9,0 ms |
| Rue finie, une explosion toutes les 0,2 s | 4,41 ms (227 i/s) | 5,73 ms | 14,2 ms |
| Rue finie, mort subite | 3,62 ms (276 i/s) | 4,64 ms | 15,7 ms |

Cible de 60 i/s = 16,7 ms : tenue sur ce PC, pire image comprise. Les pires images « avant » ont été prises avec un échauffement moins propre, donc seules les moyennes se comparent vraiment.

## Tests
EditMode 450/450, PlayMode 9/9 (dont 2 tests de mesure, qui ne font rien sans `RUE_PERF`). Le test principal joue un round à 4 du lobby à la fin par mort subite, puis vérifie que la rue est revenue au round 2. Un autre fait marcher un joueur simulé entre tous les départs et dans les 9 maisons.

Captures relues : `docs/level/captures/rue/`.

## Pas testé
- Une vraie partie manette en main : lisibilité en mouvement, équilibre des départs, plaisir.
- Un PC plus modeste, et un build.
- De vrais sorts et effets sur ce sol, et les nouveaux persos. Le contour ne sait habiller que des maillages fixes : à étendre pour un perso animé.
- Le mode `-demo` sur cette map : ses robots visent un cercle au centre et marcheront mal dans la rue.

## À décider
1. **Tirs entre les deux rues** : un projectile ignore la hauteur de sa cible, donc un tir depuis la rue du haut touche un joueur en bas. Le garder, ou demander la même hauteur ?
2. **Départs** : adversaire le plus proche à 12 ou 13 m pour tous, mais les départs du bas à droite et du haut à gauche sont plus à l'écart (20 et 21 m en moyenne contre 15 et 16). À juger en playtest.
3. **Rotation de la caméra entre les rounds** : elle ne joue plus sur cette map, les maisons du fond cacheraient la rue. D'accord pour s'en passer ici ?
4. **Textes du HUD** : le score se lit mal sur les toits du fond. À voir avec la conversation UI (un fond derrière le texte suffirait).

## Retour du client après test, 2026-12-20
- Caméra : « pas mal ». Taille de la map : parfaite. Maisons : parfaites, ne pas y toucher.
- **À refaire : les objets posés sur la map (caisses, cloches, etc.).** Ils ont le même rendu fondu que les voxels : les caisses ne sont pas carrées et sortent bizarres. Seule exigence : **clean, contours bien définis, plus de rendu fondu**. Le style (hard surface ou autre) est au choix de l'agent DA.
- Pas testé : mort subite. Tirs du haut vers le bas : décision en suspens, pas assez de sorts qui marchent.

### À faire : objets clean
- Style : la conversation DA map (`local_dd5c3558-abd0-4085-8ec4-68028253be0f`) tranche, puis la conversation map-rue l'applique.
- Cause des caisses : `StreetMeshes.Prop()` les met dans la `CellGrid` puis `SurfaceNets.Build`, comme les murs. Il leur faut leur propre maillage, sans changer l'emprise au sol ni la collision.
- À revoir dans la même passe : cloches (`Bell()`, anneau fait de sphères collées), lampadaires et lanternes.
- Contrôles : tests EditMode et PlayMode, captures proche et large avant / après, regardées ; images par seconde non dégradées.

### Objets clean : fait, 2026-12-20
Style « fabriqué » de la DA map, porté de `docs/art/map/src/objets.js` dans Unity.
- **Où** : `Code/MapArt/StreetObjects.cs` (les objets), `ObjectMesh.cs` (blocs à chanfrein, solides tournés, couleurs), `Resources/StreetObject.shader` (aplats, 3 tons, contour de 1,7 px en 1080). `SurfaceNets` ne sert plus qu'au sol et aux maisons.
- **Refaits** : caisses, caisses longues, cloches, lampadaires, guirlandes, lanternes des portes.
- **Caisse cassée** : elle éclate en lattes et coins de fer. Une caisse longue à moitié cassée devient une petite caisse.
- **Pas touché** : murs, toits et fenêtres des maisons, forme du sol, taille de la map, emprise et collision des objets.
- **Écarts avec la planche** : bandes des cloches moins bleues (`#A3B8B0`), notre lune les tirait vers le bleu du joueur ; objets levés de 3 cm, sinon le sol irrégulier mange le contour du bas.
- **Sol** : l'ombre au pied des objets continue maintenant sous eux, sinon un carré clair dépassait sous les cloches.
- **Tests** : EditMode 451/451, PlayMode 9/9. Nouveau test : chaque objet est dessiné sur les cases qu'il bloque, et une caisse cassée disparaît sans emporter sa voisine.
- **Captures relues** : `docs/level/captures/rue/` (après) et `avant-objets/` (avant, proche et large).

Images par seconde, même méthode que plus haut, deux passes avant et deux après, le même jour. Blender était ouvert au début des passes « avant » et fermé à la fin, absent des passes « après » : la comparaison n'est pas parfaite.

| Rue | Avant, moyenne | Après, moyenne | Pire image avant | Pire image après |
|---|---|---|---|---|
| 4 joueurs au départ | 4,20 et 3,37 ms | 3,71 et 3,22 ms | 20,2 et 10,2 ms | 7,1 et 4,9 ms |
| Une explosion toutes les 0,2 s | 5,31 et 3,69 ms | 4,37 et 3,80 ms | 24,3 et 15,4 ms | 18,1 et 16,2 ms |
| Mort subite | 4,23 et 3,03 ms | 3,52 et 3,04 ms | 22,6 et 14,9 ms | 19,2 et 11,1 ms |

Pas de perte mesurable. En moyenne on reste au-dessus de 220 i/s, mais quelques images isolées dépassent 16,7 ms pendant la casse et la mort subite, avant comme après.

À juger par le client : de loin, les petits toits bleus des lanternes de porte cachent une bonne part de leur lumière, et les fenêtres des maisons restent jaunes alors que les lanternes sont crème.

## Les six autres maps, 2026-12-21 (branche `claude/maps-reste`)

### Choisir une map
- Les maps sont dans `Resources/Maps/`. `MatchHost` charge `Maps/<MatchSettings.MapId>` ; vide ou inconnu, la scène garde la sienne.
- Identifiants : `RUE`, `BARRAGE`, `DRAGON`, `MAIN`, `RUCHE`, `EPAVE`, `CARRIERE`, et `ILOT` (tests, à ne pas proposer dans le menu).
- **Champ qui manque pour le menu** : aucune vignette. Le JSON donne `id` et `name`. Proposition : l'interface charge une image `Resources/Maps/Vignettes/<id>`, à créer avec les captures larges.
- `coordination/INTEGRATION.md` et le brief citent encore l'ancien dossier `Data/Maps`.

### Un seul rendu, des données
- `Code/MapArt/MapTheme.cs` : une entrée par map (couleurs, motifs du sol, lumière, décor de fond, couleurs des objets). La rue est une entrée comme les autres et n'a pas changé à l'image.
- `MapScenery.cs` : les décors hors d'atteinte (lac, vallée, colline, forêt, tronc, avant-bras, nuages).
- Les maps s'écrivent avec `node docs/level/src/maps.mjs [ID]`. Il refuse une map où un joueur peut rester piégé, y compris après la casse et à chaque étape de la mort subite. Format : `docs/level/FORMAT_MAP.md`.

### Ce que fait chaque map
| Map | Forme | Mort subite |
|---|---|---|
| Barrage | arc en terrasses, deux tours, bornes qui renvoient | les deux bouts d'abord, il reste le milieu |
| Dragon | colline de terre et d'herbe, côtes et crâne, os qui renvoient les sorts | les bords, il reste la cage thoracique |
| Main | paume et cinq doigts, trois bagues qui renvoient, jarres | les doigts un par un, puis le poignet |
| Ruche | cire cassable partout, trois trous de miel, cocons qui renvoient | les alvéoles du tour |
| Épave | pont, deux cales ouvertes, cabestans | les deux bouts, il reste une cale |
| Carrière | trois anneaux qui descendent, cristaux qui renvoient | l'anneau du haut, puis celui du milieu |

Toutes ont 4 départs, et la dernière zone tombe avant 84 s (le round est coupé à 90 s). Annonce : 3 s, ou 3,5 s sur le dragon, la main et l'épave, où la fuite est plus longue.

La caméra recule maintenant jusqu'à montrer la tête d'un joueur au bout de la map quand les quatre sont très écartés. Ça vaut aussi pour la rue, l'écart y est petit.

### Simplifié ou laissé de côté
- **Barrage** : pas de courant ni de brèche. Le lac reste debout comme un mur quand le barrage tombe.
- **Main** : aucun bloc d'argile détaché, et un doigt glisse d'un seul bloc comme les zones de la rue.
- **Épave** : on descend dans les cales à ciel ouvert, on ne passe pas sous le pont.
- **Ruche** : le miel est un simple trou, il ne ralentit pas.
- **Mousse et veines** : leurs bords restent un peu en escalier vus de près.

### Tests
EditMode 482 réussis, 1 ignoré (l'Îlot n'a pas de look peint) ; PlayMode 28/28, lancés après le dernier changement de code.
Un test par map : départs sur du sol plein, reliés à pied par la vraie simulation, encore reliés quand tout est cassé, match lancé depuis le lobby, mort subite jouée jusqu'au bout, map entière au round suivant.

Captures relues : `docs/level/captures/<map>/` (large, proche, et la fin de la mort subite).

### Images par seconde
Méthode de la rue (`MapMatchTests.Perf_Map`, variable `RUE_PERF`) : éditeur en batch, 4 joueurs, 1920 × 1080, RTX 5060 Laptop et Ryzen 9 9955HX, deux passes. L'éditeur Unity du client était ouvert à côté (processeur à 19 et 27 % avant les passes), pas de Blender.

| Map | Départ, moyenne | Casse, moyenne | Mort subite, moyenne | Pire image |
|---|---|---|---|---|
| Barrage | 2,69 et 2,95 ms | 3,17 et 3,22 ms | 3,09 et 2,91 ms | 18,3 ms |
| Dragon | 3,57 et 2,92 ms | 4,06 et 3,10 ms | 3,60 et 2,85 ms | 54,9 ms |
| Main | 4,19 et 3,09 ms | 4,25 et 3,44 ms | 4,19 et 3,12 ms | 10,2 ms |
| Ruche | 4,24 et 3,10 ms | 4,22 et 3,33 ms | 4,20 et 3,04 ms | 16,4 ms |
| Épave | 3,31 et 2,89 ms | 3,92 et 3,06 ms | 4,19 et 2,84 ms | 21,6 ms |
| Carrière | 4,22 et 3,28 ms | 4,36 et 3,55 ms | 3,74 et 3,15 ms | 50,4 ms |
| Rue | 4,24 et 3,66 ms | 4,59 et 3,94 ms | 4,23 et 4,33 ms | 40,7 ms |

Moyennes entre 2,8 et 4,6 ms, soit plus de 210 images par seconde partout. Quelques images isolées dépassent 16,7 ms pendant la casse ou la mort subite (jusqu'à 55 ms sur le dragon dans une passe, 10,9 ms dans l'autre). Comme sur la rue, ce sont des pics rares, pas une tendance.

### Pas testé
- Une vraie partie manette en main : équilibre des départs, plaisir, lisibilité en mouvement.
- Les vrais effets de sorts sur ces couleurs, les bots sur ces maps, un PC plus modeste, un build.

### En attente du client
Contour des objets : quelqu'un a fait remarquer au client que seuls les objets en ont un. Proposé : l'adoucir sur ce qui se casse ou renvoie, l'enlever sur la déco. Rien changé sans sa réponse.

### Dash au-dessus du vide (FEEL.md §3, 2026-12-22)
Trous de vide en ligne droite entre deux sols, comptés par `python docs/level/src/trous.py` (en blocs : 3 se passe, 4 demande d'être parfait, 5 non) :

| Map | 1 à 2 | 3 | 4 | Où sont les 4 |
|---|---|---|---|---|
| Barrage, dragon | 3 | 0 | 0 | |
| Épave, carrière, îlot | 0 | 0 | 0 | |
| Main | 27 | 13 | 4 | entre le pouce et l'index, entre l'annulaire et l'auriculaire |
| Ruche | 6 | 9 | 10 | les trois trous de miel, 4 cases de large |
| Rue | 0 | 0 | 1 | la ruelle vide entre deux maisons du haut |

Rien changé. Sauter d'un doigt à l'autre ou par-dessus le miel devient un raccourci risqué, ce qui colle à ces deux maps. Aucun départ n'en dépend : les tests relient tout à pied. Si le playtest trouve ces trous de 4 frustrants, il suffit de les passer à 3 ou à 5 : rayon du miel dans `maps.mjs` (1,45 pour 3 cases), écart des doigts. Les zones tombées de la mort subite ne laissent rien où atterrir, donc rien à corriger là.
