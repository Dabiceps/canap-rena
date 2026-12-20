# Conversation : la map rue dans Unity

Responsable : conversation « map rue ». Branche `claude/map-rue-bd6357`, commits locaux. Dernière mise à jour : 2026-12-20.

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

### Objets clean : séparation faite, style en attente
- Les objets (caisses, cloches, lampadaires, guirlandes) sont dans `Code/MapArt/StreetObjects.cs`, avec leur propre maillage. `SurfaceNets` ne sert plus qu'au sol et aux maisons.
- Caisses : cubes nets de 1 m, provisoires. Cloches, lampadaires et guirlandes : formes inchangées pour l'instant.
- Nouveau test : chaque objet est dessiné sur les cases qu'il bloque, et une caisse cassée disparaît sans emporter sa voisine.
- Tests : EditMode 451/451, PlayMode 9/9.
- Reste : le style de la DA map, les captures avant / après, la mesure d'images par seconde.
