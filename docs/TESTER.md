# Tester Canap'Rena dans Unity

1. Ouvre Unity Hub, puis le projet `arene-canape/game` (Unity 6000.3.11f1).
   Si Unity est déjà ouvert : reviens dessus, il recompile tout seul les derniers changements (attends la fin de la barre de chargement ; les 8 sons s'importent à ce moment).
2. Dans la fenêtre Project, ouvre la scène `Assets/_Project/Scenes/Boot.unity` (le point de départ du jeu).
3. Branche 1 à 4 manettes si tu veux jouer à plusieurs (4 joueurs max, clavier compris).
4. Appuie sur **Play** (▶ en haut). Clique une fois dans la vue Game pour qu'elle reçoive le clavier.

## Menus
Tout se fait à la manette ou au clavier, sans souris : haut/bas pour choisir, gauche/droite pour changer une valeur, A / Entrée pour valider, B / Échap pour revenir.

0. **Au lancement** : le logo arrive, se fait couper, puis attend une touche (A / Entrée). Il monte alors à sa place et le menu apparaît.
1. **Titre** : Jouer, Options, Quitter. Chaque changement d'écran passe par la lame qui coupe l'écran.
2. **Lobby** : A / Entrée pour rejoindre (chacun prend une couleur), B / Échap pour quitter, puis Start / Entrée pour continuer (1 joueur suffit).
   **Couleur** : une fois rejoint, gauche / droite (croix, stick, flèches ou A / D au clavier) change ta couleur parmi 8 (Rouge, Bleu, Jaune, Vert, Violet, Rose, Turquoise, Blanc) ; une couleur prise par un autre est sautée, elle se libère quand le joueur part. Ton perso, ton anneau et ton nom changent tout de suite, et la couleur te suit au combat (perso, arme, HUD, cartes, score, vote, podium) et au retour au lobby. Les bots prennent des couleurs que personne n'a. Rien n'est gardé entre deux lancements du jeu ; les sorts ne prennent jamais ta couleur.
3. **Réglages** : carte (ou « au hasard »), nombre de bots, événements, rounds à gagner, puis « Lancer ». Seul, il faut au moins 1 bot.
4. **Match**, puis **podium** : Rejouer, Changer de carte, Revenir au titre.
- **Pause** (Start / Échap en match) : Reprendre, Options, Quitter vers le titre.
- **Options** : volume, tremblement de caméra, rotation de caméra, flashs réduits, plein écran, et les vibrations de chaque joueur (page à part, pas de 25 %), gardés d'un lancement à l'autre. Les touches affichées en bas suivent la manette (PS, Xbox) ou le clavier utilisé en dernier.

Les réglages (carte, bots, événements, rounds à gagner) sont lus par le match. Les 8 cartes sont dans la liste ; seul, mets au moins 1 bot.

**Scènes de dev** (`Assets/_Project/Scenes/Dev/`, par exemple `IlotTest`) : elles démarrent directement comme avant, avec leur lobby (Entrée / A pour rejoindre, puis Entrée / Start pour lancer, 2 joueurs minimum).

## Touches en match

| Action | Clavier + souris | Manette |
|---|---|---|
| Bouger | ZQSD ou flèches | stick gauche |
| Viser | souris | stick droit |
| Frapper (épée) | J ou clic gauche | X (Xbox) / ▢ (PS) |
| Sorts 1 à 4 | K ou clic droit, Q, E, R | L1, R1, L2, R2 |
| Dash | Espace | A / ✕ |
| Parade | F | B / ○ |
| Choisir une carte (tirage) | 1, 2 ou 3 | stick gauche ou croix gauche/droite pour viser, A / ✕ pour valider |
| Rejouer (fin de match) | Entrée | A / ✕ |

Sans choix à la fin du temps du tirage, la carte est choisie automatiquement.

## Déroulé d'un match
Compte à rebours, puis le round. Au bout de 50 s, c'est la mort subite : l'arène rétrécit par anneaux. Ensuite, chaque joueur tire 3 cartes d'augmentation (nom et effet écrits dessus) et en garde une. Le premier à 5 rounds gagne.

## Couronne, vote, raretés (J2 passe 1)
- **Couronne** : 3 victoires d'affilée (à partir du round 3) ; une couronne s'affiche sur le porteur. En partie à 2 c'est long : lance avec la graine de démo pour accélérer.
- **Vote** : les joueurs votent pour 1 carte parmi 4 (manette : gauche/droite + Sud ; clavier : 1 à 4) ; la carte gagnante s'applique au porteur.
- **Reroll** : Nord (Y / △) à la manette ou R au clavier, pendant le tirage ; 1 par partie, +1 de prime.
- **Cadres de rareté** : argent, or, prismatique (animé) sur les cartes ; round 6 = round prismatique. Une offre fait 3 cartes, 4 avec un bonus.
- **Podium** : à la fin du match, classement des joueurs avec leurs scores.

## Règles client et game feel (J2 passe 2)
À regarder dans cet ordre, en Play sur `IlotTest` (les réglages sont dans `Assets/_Project/Resources/FeelTuning.asset`, modifiables en direct dans l'inspecteur) :
1. **Hit-stop local** : frappe un adversaire. Les deux joueurs touchés se figent une fraction de seconde (30 à 80 ms, plus long avec les dégâts), pose et effets compris ; les autres joueurs, les projectiles et le décompte continuent. Pas de ralenti global. Si le rattrapage après l'arrêt te paraît saccadé : `hitStopCatchUp`.
2. **Tremblement de caméra** : les gros coups (dégâts à partir de 6) secouent la caméra, plus fort avec les dégâts, jamais au-delà de `shakeMax`. Pour le couper : décoche `shakeEnabled` dans `FeelTuning`, ou lance un build/QA avec `-noshake`. En Play dans l'éditeur, passe par `shakeEnabled`.
3. **Transparence** : place-toi derrière un mur ou une couverture vu de la caméra : le bloc devient translucide (`occluderAlpha`, fondu `occluderFadeSeconds`) puis redevient opaque quand tu en sors. Les sols et rampes ne changent jamais. Si un bloc reste opaque ou devient tout noir, dis-le moi : c'est le matériau `Resources/GhostBlock.mat`.
4. **Tirage : mêmes raretés pour tous** : à chaque round, regarde les cadres de rareté (argent, or, prismatique) des cartes de deux joueurs : ils sont identiques emplacement par emplacement ; seules les augmentations diffèrent. Une offre normale fait **3 cartes**.
5. **Bonus au hasard** : le premier éliminé du round, et le joueur qui fait la prime (il a éliminé le porteur de la couronne), tirent chacun un bonus au hasard à l'ouverture du tirage, annoncé par une bannière : « Bonus : 4e carte ! » (une 4e carte dans la ligne), « Bonus : relance offerte ! » (le compteur de relances monte, mais pour ce round seulement), « Bonus : rareté en plus ! » (une carte monte d'une rareté). Les poids (1/1/1) sont dans `RoundTuning`. Joue plusieurs matchs pour voir les trois.
6. **Gel pendant un dash** : si un joueur gelé est en plein dash, le dash s'arrête net (et son invulnérabilité aussi). À revoir en playtest.
7. **Provisoire, à confirmer** : la prime garde sa relance permanente en plus du bonus au hasard ; le repli de rareté (rareté vide) reste propre à chaque joueur.

## Augmentations 11 à 25 (J2 passe 3)
15 augmentations et 2 fusions de plus (25 augmentations au total hors malus). Le choix est **provisoire** (à valider ou remplacer).

**Forcer une augmentation (outil de test)** : dans `IlotTest`, sélectionne l'objet qui porte `MatchHost`, remplis la liste **Debug Give** dans l'inspecteur (une ligne par id, ex. `AUG_PRISM_NOVA`), puis Play. Tous les joueurs reçoivent ces augmentations au niveau 1 au début du match. Un id inconnu donne un avertissement jaune dans la Console (« give: unknown augmentation »), rien ne plante. En build ou en ligne de commande : `-give AUG_PRISM_NOVA,FUS_PINBALL`. Les fusions se donnent directement par ce moyen ; en jeu normal, elles n'apparaissent qu'avec leurs deux parents. Vide la liste pour revenir au jeu normal.

| Id | Quoi regarder |
|---|---|
| `AUG_STAT_TURBO` Turbo | Tu cours visiblement plus vite (+12 %, +6 % par niveau). |
| `AUG_DEF_HEART` Gros cœur | PV max +25 (jauge plus longue, 125 PV). La taille du perso ne change pas (hors passe). |
| `AUG_MELEE_ARC` Grand arc | La frappe touche sur 200° et plus loin (+30 %) : un adversaire sur le côté ou un peu derrière est touché. |
| `AUG_PROJ_BIG` Gros calibre | Le sort est plus gros, fait +25 % de dégâts, mais vole 20 % moins vite. |
| `AUG_PRISM_TITAN` Titan | +50 PV max, recul subi -40 %, vitesse -12 %. Pas de changement de taille ni de pas qui tremblent (hors passe). |
| `AUG_PRISM_NOVA` Œil du cyclone | Toutes les 4 s, 8 sorts partent en cercle autour de toi, sans que tu fasses rien. |
| `AUG_KILL_FIREWORK` Feu d'artifice | Quand tu élimines quelqu'un, 8 projectiles partent de l'endroit où il est tombé. |
| `AUG_PROJ_PIERCE` Perforant | Le sort traverse le premier joueur et touche le second (une seule fois chacun). Un peu plus rapide. |
| `AUG_PROJ_SEEK` Tête chercheuse | Le sort s'incurve vers l'ennemi le plus proche dans un cône de 60° devant lui ; il ne vise ni toi ni un joueur mort. |
| `AUG_PROJ_BOOMERANG` Boomerang | En fin de portée le sort revient vers toi et peut retoucher à 70 % des dégâts. **Sans Perforant**, un tir qui touche à l'aller disparaît à ce moment (décision actée) ; donne aussi `AUG_PROJ_PIERCE` pour voir l'aller-retour complet. |
| `AUG_DEF_VAMP` Vampire | Quand tu touches, tu récupères 12 % des dégâts en PV (jamais au-dessus du max). |
| `AUG_DEF_THORNS` Hérisson | Un coup de **mêlée** reçu renvoie 30 % des dégâts et repousse l'attaquant ; un sort ne renvoie rien. Un coup qui te tue ne renvoie rien non plus. |
| `AUG_DASH_IMPACT` Atterrissage | Petite explosion (2 m, 10 dégâts, sans te toucher) là où le dash se termine. Rien si le dash est coupé par un gel, ni si tu tombes dans le vide. |
| `AUG_MELEE_THIRD` Troisième temps | Une onde de choc de 2 m (10 dégâts) à la 3e frappe d'un enchaînement (moins de 0,8 s entre deux frappes). Provisoire : elle repart aussi aux 6e, 9e... frappes. |
| `AUG_PRISM_ECHO` Écho | Chaque sort se relance une fois 0,35 s plus tard, à 60 % des dégâts ; l'écho ne s'écho pas. Rien ne part après la mort ni la fin du round. |
| `FUS_PINBALL` Flipper | Donne aussi (ou laisse venir) `AUG_PROJ_BOUNCE` et `AUG_PROJ_EXPLODE` : chaque rebond du sort contre un mur bas déclenche une explosion à 60 %, +1 rebond. |
| `FUS_INFERNO` Comète de feu | Avec Comète (`AUG_PROJ_TRAIL`) et Brasier (`AUG_ELEM_FIRE`) : une cible touchée par la traînée brûle 6 dégâts/s pendant 3 s, en plus de la brûlure de Brasier. **Provisoire** : la valeur est fixe, pas un vrai « x2 » de Brasier. |

Les fusions **s'ajoutent** à leurs parents (ils restent dans ton équipement) : provisoire, le design dit « remplace ».
**Limites** : pas de VFX ni de son propres à ces augmentations (passe de juice) ; la taille de Gros cœur et de Titan est hors passe ; `UI/AugmentationTexts` ne couvre pas encore ces cartes (textes de `fr.json`).
**À tester aussi** : une partie normale sans `Debug Give`, pour sentir la variété des offres (le round 6 prismatique a maintenant 3 prismatiques à tirer).

## Destruction de terrain (J2 passe 4)
Même outil que ci-dessus : champ **Debug Give** de `MatchHost` dans `IlotTest`, ou `-give id1,id2`. Sur L'Îlot, **les 8 couverts (marqués `D` : 2 en haut au centre, 2 en bas au centre, 2 de chaque côté du plateau) sont tous destructibles** ; les murs (`w`) ne le sont pas.
- **Voir la destruction** : donne `AUG_PROJ_EXPLODE` (Charge creuse) et tire sur un couvert : seul le bloc touché par l'explosion tombe, le sol reste. Règle de base provisoire : toute explosion fait tomber le bloc dont elle touche la face (centre à 0,35 m ou moins du bloc).
- **Foreuse** `AUG_TERRAIN_DRILL` : `-give AUG_TERRAIN_DRILL,AUG_PROJ_EXPLODE`, tire sur un couvert : tous les blocs destructibles du rayon de l'explosion éclatent, pas seulement celui touché.
- **Rempart** `AUG_TERRAIN_PILLAR` : le sort fait pousser un pilier à l'impact (sol libre, y compris contre un mur : le pilier se pose devant), 3 maximum par joueur (le plus ancien disparaît), 6 s, il bloque les tirs et les fait rebondir ; un tir explosif le détruit ; jamais posé sur un joueur.
- **Pont de glace** `AUG_TERRAIN_ICEBRIDGE` : dashe au-dessus du bord de l'arène (pas sur un anneau déjà effondré par la mort subite : il reste du vide) : des dalles se posent sur la ligne du dash (4 m), elles portent, 4 s plus tard elles disparaissent et on tombe. Dasher de nouveau sur le même tracé prolonge les dalles.
- **Mort subite** : un anneau effondré ne se reconstruit jamais (ni dalle, ni expiration). **Nouveau round** : tout est remis (blocs détruits, piliers, dalles).
**Limites** : pas de VFX ni de son dédiés (passe de juice) ; pas de glisse sur la glace ; pas de débris ; la longueur du pont est fixe (4 m), même si le dash devient plus long ; Mineur, Clignement, FUS_GLACIER et événements de map : J3.

## Rotation et réactions (J2 passe 5)
Même outil que ci-dessus : champ **Debug Give** de `MatchHost` dans `IlotTest`, ou `-give id1,id2` (tous les joueurs reçoivent la liste, donc les réactions se jouent entre eux).
- **Rotation de la caméra** : finis un round, pendant le vote ou le tirage d'augmentations la caméra tourne de 90° (sens horaire vu du dessus, 1 s), une seule fois par intermanche ; pas avant le round 1, pas après la victoire finale ; si elle n'est pas finie quand le round démarre, elle saute à l'angle d'arrivée. Trois manches de suite = trois quarts de tour. Le stick reste relatif à l'écran (haut = haut de l'écran) aux quatre angles, la souris vise sous la caméra tournée. `-noRotate` coupe la rotation (ou décoche `cameraRotationEnabled` dans `Resources/FeelTuning`, durée et pas dans le même asset).
- **Choc thermique** (`-give AUG_ELEM_FIRE,AUG_ELEM_FROST`) : un joueur brûlé puis givré (ou l'inverse) prend 10 dégâts directs, les deux statuts partent. Marche aussi sur une cible gelée.
- **Surcharge** (`-give AUG_ELEM_FIRE,AUG_ELEM_SHOCK`) : brûlé puis électrisé : explosion de 1,5 m de rayon, 10 dégâts, la cible comprise, jamais le joueur à qui elle est créditée.
- **Éclatement** (`-give AUG_ELEM_FROST,AUG_ELEM_SHOCK`) : seulement si la cible est **gelée** (3 coups de givre = gel 0,8 s), puis foudre : 3 éclats de glace à 120° (5 dégâts), le gel est consommé. Sans gel, rien ne se passe.
- **Catalyseur** (`AUG_ELEM_CATALYST` en plus d'une des listes ci-dessus) : réactions plus grosses (+50 % de dégâts, +30 % de rayon pour le joueur qui en profite).
- **Arc électrique** (`AUG_ELEM_SHOCK`) : tout coup électrise 3 s ; 25 % du temps (+10 % par niveau) le coup saute sur 2 cibles à moins de 4 m (5 dégâts, électrisées aussi).
- Une réaction n'en déclenche jamais une autre (l'explosion de Surcharge et les éclats ne posent aucun statut) : Feu + Arc électrique chez le même joueur donne une Surcharge par application, pas de boucle.
**Limites** : les réactions n'ont ni VFX ni son (passe de juice, l'événement `ElementalReaction` est prêt) ; pas de cadrage automatique de la caméra ; pas d'option de rotation dans le lobby (maquette demandée au client, en attendant `-noRotate`) ; durée de la foudre (3 s) inventée.

## Sons
Placeholders (frappe, touche, dash, sort, mort, explosion, décompte, carte choisie), volume modéré. Ils ne sont là que pour juger le ressenti des coups, pas la musique ni le mixage final.

## Ressenti : dash, armes, arrêt sur image, vibrations (FEEL 1 à 8)
- **Dash** : 8 pas, 4 m, rapide au départ puis qui ralentit. Appuie dessus pendant une frappe légère : il part tout de suite (jamais pendant le coup lui-même ; l'épée lourde seulement après 0,22 s de retour). Au-dessus d'un trou de 3,9 m tu passes, à 4,1 m tu tombes. Contre un mur de face il s'arrête net.
- **Armes** (`MatchHost.useKit`, case à cocher, désactivée) : légère, lourde, dague, lance, arbalète, arc, disque. Sans écran de choix, les touches du tirage de debug marchent. Rien n'est dessiné pour l'arc, les carreaux et le disque : ce sont des formes de base.
- **Arrêt sur image** : celui qui reçoit le coup reste vraiment sur place 20 à 80 ms, puis son recul part ; celui qui frappe ne s'arrête qu'à l'image. Pas d'arrêt pendant un dash, sous protection, ni pour l'épée lourde qui frappe. Un dash prêt libère. 80 ms par 300 ms au plus, par joueur.
- **Vibrations** : seulement la manette concernée (touchée, qui touche, parade, mort, chute). Tout s'arrête à la pause, en fin de manche et en quittant. Réglage : `FeelOptions` (pas encore dans un menu).
- **Sons** : deux sons par coup reçu (l'arme, puis le corps, plus grave, une hauteur par joueur). Un « clic » quand le dash revient, un « toc » sourd si tu appuies trop tôt (2 par seconde au plus).
- **Chute** : le son part à la première image sans sol ; la mort compte à 0,30 s, l'image continue de tomber. L'éclat de mort est un anneau au sol, il ne cache plus le corps.
- **Options** : secousse de caméra 0 / 50 / 100 % et flashs réduits dans `FeelOptions` (à brancher dans le menu).

## Ce qui est utile à me remonter
- Le feel : vitesse, poids des coups, dash, lisibilité des effets et des cartes.
- Les augmentations qui te paraissent nulles ou trop fortes.
- Tout ce qui bug (lobby, manette au tirage), avec ce que tu faisais à ce moment-là.

Arrête le jeu avec Play une deuxième fois. Le score repart à zéro à chaque Play.

## Test de rendu A / B (style, pas le rendu final)
Compare deux looks sur la vraie arène, à la même caméra : **A** = peint à la Arcane (textures peintes, cel doux), **B** = toon propre à la Hades (aplats, bandes nettes, contour sur les persos).
1. Ouvre la scène `Assets/_Project/Scenes/Dev/LookTest.unity` (créée par le menu `Canap'Rena/Look Test/Créer la scène` si elle manque), puis **Play**.
2. Clique une fois dans la vue Game, puis : **F1** = look A, **F2** = look B, **F3** = rendu actuel du jeu (retour à zéro).
3. Dans la vraie scène de jeu (ou un build `.exe`) : ajoute l'option de lancement `-look A` ou `-look B` (éditeur : ligne de commande du Unity ; build : le `.exe` lancé avec `-look B`). F1, F2, F3 marchent aussi en match. Sans `-look`, rien ne change.
4. À savoir : le premier F1 ou F2 fige l'écran une fraction de seconde (textures générées). Dans tous les looks, les murs (rebondissants compris) sont en pierre chaude, plus en bleu-vert ; les dalles de glace restent bleu pâle.
5. Captures de la caméra de jeu, post-process compris : `docs/art/lookTest/A.png` et `B.png` (menu `Canap'Rena/Look Test/Capturer tous les looks en jeu (avec post-process)`). Le menu `Capturer tous les looks` (hors Play) ne rend pas le post-process.
6. Hybrides (test de rendu hybride) : **F4** = look C (décor peint continu : la texture ne suit plus les cubes, avec des persos toon et contour), **F5** = look D (décor toon + persos peints). Options de lancement `-look C` et `-look D`. Les murs redeviennent transparents derrière un perso dans tous les looks (fondu tramé, sans clignotement). Captures : `A.png`, `B.png`, `C.png`, `D.png` et `sol-gros-plan.png` (sol en C, pour juger la répétition) dans `docs/art/lookTest/`, menu `Canap'Rena/Look Test/Capturer tous les looks en jeu (avec post-process)`.
7. Passe lumière du look C : en **F4** (ou `-look C`), la lumière est plus haute, les ombres sont plus claires et à bord doux (plus de dents de scie), chaque rampe a un liseré clair visible même à l'ombre, et tous les bords de chute (bord de l'arène et coins du plateau central surélevé) sont en dalle sombre à liseré clair. Les murs rebondissants portent des chevrons bleu pâle. À vérifier aussi après une rotation de caméra. Captures : `docs/art/lookTest/C.png`, `C-rampe.png` (gros plan des rampes) et `C-rot90.png` (caméra tournée de 90°). Les ombres douces valent pour tous les looks, rendu actuel du jeu compris.

## Porteurs, transformations et les 12 sorts (2026-12-22)
Pas encore branché au menu (`MatchHost.useKit` éteint) : on essaie par les tests et par la matrice.
1. Ouvre `docs/qa/COMBOS.md` : une ligne par carte transformation, une colonne par porteur (frappe, dash, parade, les 12 sorts). ✔ = la carte change ce qui se passe ; ✖ = la carte dit qu'elle n'accepte pas ce porteur.
2. Test Runner, EditMode : `CombosMatrixTests` (réécrit la matrice, échoue si une combinaison acceptée ne change rien), `TransformationTests` (poser une carte, refus, niveau supérieur), `SpellTests` (un test par sort).
3. Les sorts : Boule de feu, Souffle (cône), Braises (zone), Pique de glace (perforant), Mur de givre, Cercle froid, Éclair (ligne), Orbe orageux, Poteau électrique, Onde, Puits (aspire), Doublure.

## Cartes d'arme, mélange des éléments, cartes en plus (2026-12-22)
- Cartes d'arme : au tirage de la phase de cartes, à partir du round 2 tu peux voir « Prendre : <arme> » (jamais l'arme que tu tiens) ; la prendre change l'arme, garde tes cartes posées et te donne une carte argent en plus. À partir du round 4, la variante prismatique de ton arme peut apparaître (ex. « Traversée » pour l'épée légère).
- Éléments : lance une zone de feu (Braises) puis un cercle de froid dessus : de la vapeur ralentit ceux qui sont dedans. Un éclair (Poteau électrique) dans la vapeur ou sur la glace électrise toute la zone. Une boule de feu sur un mur de givre le fait fondre en flaque.
- Cartes en plus : Peau de verre, Miniature, Corps à corps, Dos au mur, Sursis, Doublé, Chaos, Tout ou rien, Retour de flamme, Grappin, Échange, Relais sortent dans les tirages comme les autres cartes (pas d'interface de choix de porteur : placement automatique).

## Assemblage : kit complet (2026-12-22)
Ouvre `Assets/_Project/Scenes/Boot.unity` et lance Play (menu → lobby → réglages → Lancer). `RueTest` et `IlotTest` démarrent le même match sans menu.
1. **Choix d'arme** (3 sur 7) à l'ouverture, puis **premier sort**. Clavier : 1, 2, 3. Manette : stick ou croix gauche/droite, A / ✕. Les bots choisissent seuls.
2. En match, sous chaque joueur en bas de l'écran : son arme, ses sorts avec le bouton et la recharge (provisoire, pas de style).
3. À chaque tirage de cartes, les cartes à poser ouvrent **« Sur quoi ? »** : appuie sur le bouton de l'action visée (frappe, dash, parade, sort 1 à 4). « impossible » = la carte ne s'y pose pas. Retour : Retour arrière / Triangle (Y).
4. Formes provisoires : lame, arbalète (carreau), arc (se tend, flèche), disque (planté au sol, ligne de rappel), lance (ligne), zone de coup à la bonne taille. L'épée légère garde le modèle du héros.
5. À essayer : arc chargé puis lâché au flash, disque lancé puis rappelé, deux sorts de la même couleur, une carte sur un sort.
6. Pas fait : cartes d'arme Trio, Mèche, Aimant à sorts ; lignes vibration et flashs réduits dans le menu d'options ; le choix « Sur quoi ? » n'a pas de style.
Captures : `docs/qa/captures/assemblage/`.

## Cartes Trio, Mèche, Aimant à sorts
- **Mèche** (argent, frappe ou sort qui touche d'un coup) : le coup part 1 s plus tard, là où il est tombé, dégâts +60 % (plafond 60). Un anneau au sol (provisoire) montre l'endroit ; on peut l'esquiver.
- **Aimant à sorts** (or, sort qui lance un projectile ou une boule) : le dernier projectile attire tes autres projectiles et les fusionne (dégâts +80 % des leurs, éléments mélangés). Essaie-le avec Multi : la salve devient une grosse boule.
- **Trio** (prismatique, avec le disque, à partir du round 4) : 3 disques posés un par un ; le 4e appui les rappelle tous.
- Choix provisoires : zones de sort exclues de Mèche (un coup par tick serait ingérable) ; pas de VFX, pas de son dédié.


### Toutes les cartes avec toutes les armes (2026-12-23)
Prends n'importe quelle arme, puis n'importe quelle carte de frappe ou variante prismatique : elle fait quelque chose. À essayer : disque + Gros calibre / Éclat / Tout ou rien ; arc ou arbalète + Rebond, Boomerang, Salve, Éventail (3 tirs), Reflet (le tir renvoie les projectiles qu'il croise) ; lourde ou disque + Troisième coup / Traversée (les coups se comptent plus longtemps) ; Tête chercheuse en mêlée (le coup se tourne vers l'ennemi proche). Changer d'arme ne fait perdre aucune variante.
