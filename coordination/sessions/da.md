# Conversation DA : persos

Responsable : conversation « DA ». Dernière mise à jour : 2026-12-20.

## État
**Étape 1 dans Blender livrée : un corps homme avec sa tête, sans costume. En attente de la validation du client ; aucun skin avant sa réponse.**

- Source : `docs/art/persos/blender/` (`corps.py` = maillage, `perso.py` = visage, cheveux, matières, squelette et rendus, `apercu.py` = aperçu argile, `corps-homme.blend`). Images : `docs/art/persos/planches-corps/`.
- Tout refaire : `blender -b --factory-startup -P perso.py -- <dossier absolu> [face,tq,profil,dos,tete,tface,jeu,zoomjeu,test]`.
- Une seule peau continue de la tête aux pieds, faite par boucles, fermée (0 arête ouverte). Oreilles, cheveux, traits du visage et ourlets sont des pièces posées dessus.
- Taille : 2,05 m avec les cheveux.
- Triangles sans lissage : corps 7 340, cheveux 2 812, visage 1 476, ourlets et traits 1 998, oreilles 304, total 13 930. La bible vise 8 à 12 k : le visage et les traits passeront en texture, et le corps caché sous une tenue sera retiré. Les images ont un niveau de lissage en plus ; la vue de jeu a été comparée sans lissage, la différence se voit à peine.
- Squelette de 21 os aux noms du format Humanoid, sans os de doigts. Pose de test (bras levé, coude et genoux pliés) regardée : rien ne casse. Jusqu'à 5 os par point, à ramener à 4 pour Unity.
- Pas fait : dépliage, texture, export, test dans Unity, poing fermé pour tenir l'arme.

### V5 (skins)
**V5 livrée : les 8 DA sont gardées par le client, comme skins au choix dans le lobby. Le corps est à refaire (trop « amas de sphères »).** Le détail des 8 est dans `docs/art/persos/V5.md`.

| DA | Couleur du joueur en vue de jeu (cible environ 30 %) |
|---|---|
| `R` Mages de combat (avis DA : celle-ci, la plus fantasy) | 37, 33, 51, 41 % |
| `S` Rôdeurs | 37, 20, 35, 44 % |
| `Q` Arts martiaux | 32, 28, 30, 33 % |
| `T` Fauves | 26, 29, 28, 29 % |
| `P` Voyageurs | 41, 33, 42, 45 % |
| `W` Désert | 24, 25, 21, 26 % |
| `U` Uniforme | 38, 38, 44, 31 % |
| `V` Street | 44, 36, 33, 32 % |

- Les 32 planches ont été ouvertes et regardées. Silhouettes à 64 px distinctes à l'œil ; les chapeaux, capuches et cols de fourrure aident le plus. Plus proches entre elles : `U` et `V`.
- Écarts à reprendre sur la DA choisie : `R3` trop coloré (51 %), `S2` pas assez (20 %), `W` un peu pâle. Sur `W`, le jaune et le crème se détachent moins du sol en bois.
- Rien n'a été testé dans Unity.
- Planches : `docs/art/persos/planches-v5/` ; source : `src/tenues.js` ; tout refaire : `cd docs/art/persos/src && bash shots-v5.sh <dossier absolu> [P Q ...]`.
- Page de choix : https://claude.ai/artifact/1Sce2TtcPkE1aNmBiYw428 ; collection `choix`, ids `P` à `W` et `p1` à `w4` (1 tenue, 2 couleurs, 3 matières, 4 carrure) ; slug `03938ea2-ebb1-4d6c-bd38-8b244155eb2d`.

## v4 (base `N` choisie)
Page locale : `docs/art/persos/v4.html`. Base `N` « Taillé au pinceau » choisie par le client. La base des persos est refaite de zéro : corps, visage peint, cheveux en mèches, peau et matières. Même tenue simple partout, pour juger seulement la base.

| Version | Idée | Couleur du joueur en vue de jeu (cible environ 30 %) |
|---|---|---|
| `M` Sang d'étoile (avis DA : celle-ci) | pas humains : peau violette, bleue ou pâle, oreilles longues, étoile dans la pupille, cheveux qui finissent en lumière | 34, 28, 33, 45 % |
| `N` Taillé au pinceau | corps large, visage plus dur, ombres brossées, cuir et laiton | 30, 27, 31, 42 % |
| `L` Trait net | dessin animé japonais classique, peaux naturelles, tissus clairs | 35, 30, 35, 46 % |

- Les 12 planches ont été ouvertes et regardées. Silhouettes à 64 px distinctes à l'œil, mais surtout grâce à la pose, à l'épée et aux cheveux : le costume est le même pour tous.
- Le perso 4 dépasse la cible de couleur (42 à 46 %) : à redescendre sur la version choisie.
- Planches : `docs/art/persos/planches-v4/` ; source : `src/base.js` (corps, têtes, coiffures) et `src/matiere.js` (matières, visage peint) ; tout refaire : `cd docs/art/persos/src && bash shots-v4.sh <dossier absolu>`.
- Page de choix : https://claude.ai/artifact/Swx432RhXGzpdTmj4BRJVm ; collection `choix`, ids `M`, `N`, `L` et `m1` à `l4` (1 visage, 2 cheveux, 3 corps, 4 peau et matières) ; slug `d2208ea9-f8b3-4469-90b6-91bb8f4a87a8`.

## v3 (idées gardées en réserve : esprits et doublure ; base refusée)
Page locale : `docs/art/persos/v3.html`. Repartie de zéro : fantasy anime, magie adulte, sans morceaux d'arène ni reliques. Même corps homme / femme partout ; trois pistes selon l'endroit où vit la magie.

| Piste | Idée | Couleur du joueur en vue de jeu (cible environ 30 %) |
|---|---|---|
| `K` Les esprits (avis DA : celle-ci) | cornes, queue en flamme, mains et pieds colorés ; `k1` bélier, `k2` droites, `k3` bois de cerf, `k4` croissant | 32, 33, 31, 37 % |
| `I` La doublure | tissu simple dehors, ciel étoilé dedans ; `i1` cape, `i2` manches, `i3` capuche, `i4` chapeau | 45, 43, 30, 70 % |
| `H` Les cheveux | cheveux à la couleur du joueur, pointes en feu ; `h1` comète, `h2` tresse, `h3` torsade, `h4` boucles | 42, 38, 37, 48 % |

- Silhouettes à 64 px : nettes en K et H ; en I, la cape et la demi-cape se ressemblent. Faiblesses : en I le ciel étoilé se voit peu depuis la caméra du jeu et le chapeau cache le visage ; en H les tenues sont encore simples.
- Planches : `docs/art/persos/planches-v3/` ; source : `src/trois.js` ; tout refaire : `cd docs/art/persos/src && bash shots-v3.sh <dossier absolu>`.
- Page de choix : https://claude.ai/artifact/HmyoENFfzuSkUpki7nYAQ3 ; collection `choix`, ids ci-dessus ; slug `87d9f266-dd08-4685-9da2-7d7575ee78a4`.

## v2 (GARDÉE par le client comme bonne base, à retravailler si on la choisit)
Figée au commit `74183eb`. Page locale : `docs/art/persos/v2.html`. Ne pas modifier ses planches ni sa page en ligne.

Contenu : fantasy anime, magie adulte, gabarit commun homme / femme.

- Base : 2 corps (homme, femme), environ 7 têtes, même hauteur à 6 cm près. Pièces combinables : 4 coiffures, 4 tenues (`t1` manteau fendu, `t2` tunique croisée, `t3` écharpe, `t4` demi-cape), 4 reliques (`r1` pans de mur, `r2` arche brisée, `r3` marches, `r4` couronne de pierres), couleur du joueur sur tissu, yeux, pointes de cheveux, lame et magie.
- Idée gardée de A : les morceaux d'arène, maintenant en lévitation avec leurs chevrons allumés.
- Couleur du joueur en vue de jeu : 31, 27, 29, 39 % (cible environ 30 %). Silhouettes à 64 px distinctes à l'œil.
- Planches : `docs/art/persos/planches-v2/` ; source : `src/heros.js` ; tout refaire : `cd docs/art/persos/src && bash shots-v2.sh <dossier absolu>`.
- Page de choix (même lien) : https://claude.ai/artifact/F9mrnw9E57uPQ7hdV8AEmA ; collection `choix`, ids `v2`, `t1` à `t4`, `r1` à `r4` ; slug `72998952-ed95-47cb-9480-1859be07322d`. L'enregistrement en ligne marche (un choix du client reçu sur la v1 : B enlevée).

## v1 (archivée)
Planches dans `docs/art/persos/planches/`, source `src/persos.js`, `bash shots.sh <dossier absolu>`.

| Direction | Massif | Élancé | Moyen | Petit et vif |
|---|---|---|---|---|
| A. Un bout de l'arène arraché | pan de mur à chevrons | demi-arche | escalier sur le bras | cloche en capuchon |
| B. L'armure rembourrée (avis DA : celle-ci) | accoudoirs en épaulières | dossier à oreilles | abat-jour et plaid | pouf éventré à ressorts |
| C. Le vide leur a pris un morceau | bras de cristal géant | jambes en lames | corps coupé en deux | dos en éclats |

## Contrôles
Part de la surface visible à la couleur du joueur, mesurée en vue de jeu (caméra à 50°), ordre massif, élancé, moyen, petit :

| | 4 gabarits | Gabarit unique |
|---|---|---|
| A | 30, 32, 50, 54 % | 31, 31, 50, 51 % |
| B | 54, 38, 48, 42 % | 59, 37, 48, 44 % |
| C | 57, 49, 55, 53 % | 63, 42, 55, 55 % |

La cible est d'environ 30 % : B et C sont nettement au-dessus, à redescendre sur la direction choisie. Silhouettes à 64 px (épée comprise) jugées distinctes à l'œil dans les 3 directions ; les plus faibles : le moyen de C (la coupure du corps ne se voit pas) et le petit de A (la cloche fait capuche). Les 15 images ont été ouvertes et regardées.

## Décisions du client
2026-12-19, après la v1 (retour en chat) :
- **A est la meilleure des trois** : il aime la tête des persos et l'idée des murs. **B refusée** (« vraiment pas ouf »). **C** : il comprend l'idée mais n'est pas fan.
- Aucune des trois n'est la fantasy qu'il imagine : trop « chevalerie ». Il veut de la **fantasy animée, anime japonais / dessin animé, avec plus de magie**, une magie **adulte**, pas enfantine.
- Les 4 persos sont trop différents entre eux. Il veut **un gabarit commun** : des humanoïdes, homme et femme, déclinés en **recolors et reskins**. Les 4 gabarits sont donc abandonnés.

2026-12-19, après la v2 :
- **v2 à garder** : « une assez bonne base », à retravailler si on part dessus.
- **Plus de morceaux de mur ni de reliques.** Repartir de zéro avec pour seule contrainte la fantasy anime et la magie.

2026-12-19, après la v3 :
- **Gardés en réserve** : les esprits (cornes) et la doublure (vêtements), « pas mal ».
- **Refusé : la base des persos.** Gabarit, visage, textures et matières ne font pas du tout magie / anime / fantasy. Le problème est dans le modeling, pas dans les idées.
- Refaire une passe de zéro avec ce critère : corps, visage, texture et matières d'abord, le costume ensuite.

2026-12-20, après la v4 :
- **Base choisie : `N` « Taillé au pinceau »**, « vraiment pas mal », « beaucoup mieux ».
- Lancer une V5 qui garde cette base, avec beaucoup de propositions de DA différentes et originales.

2026-12-20, pendant la V5 :
- Les premières idées (plantes, membres en verre, masques) vont trop loin. **Pas d'histoire ni de background** : une DA, c'est l'identité visuelle du perso (couleurs, textures, carrure, tenue réfléchie). Il veut aussi du plus classique.

2026-12-20, après la V5 :
- **Les 8 DA plaisent toutes : ce sont des skins**, chaque joueur met celui qu'il veut dans le lobby.
- **Le modeling est à refaire** : le corps et la tête se lisent comme un amas de sphères. Il veut un modèle plus lisse et continu. Références de qualité citées : Hades, Wakfu, Dofus (aucune forme reprise).
- Il demande si Blender donnerait un rendu plus lisse. Réponse : oui. Feu vert donné le 2026-12-20 (« Go, lance tout »), transmis par la session principale.

2026-12-20, après le premier corps Blender :
- **Corps non validé.** Trop plat, vêtements pas naturels, gros aplats de couleur. Il demande de regarder beaucoup plus de références (corps, vêtements, concept art, character design, modeling), puis un rendu propre, niveau professionnel.
- Plan : 1) regarder en images des making-of pro (80.lv : Ares, Zagreus et Link façon Hades ; les 7 familles de plis) sans rien copier dans le dépôt ; 2) anatomie et plans du visage plus sculptés ; 3) tenue simple et ample (haut, pantalon, bottes) avec vrais plis par simulation de tissu, épaisseur et coutures, sans faire un des 8 skins ; 4) couleur peinte : occlusion, arêtes claires, dégradé de haut en bas, ombres teintées, lumière de bord.

2026-12-20, deuxième corps Blender, **gardé par le client** (« Oui, lance le perso ») :
- `docs/art/persos/blender/heros.py` (script) et `heros-homme.blend` ; images dans `docs/art/persos/planches-heros/`.
- Fait : muscles et plans sculptés, mèches striées, haut et pantalon passés en simulation de tissu puis grands plis ajoutés à la main, biais de cuir, bandes, ceinture à boucle, sandales ; matière peinte (creux presque noirs, arêtes claires, ombres teintées, lumière de bord). Tenue neutre, pas un des 8 skins.
- Ce `.blend` est la **sculpture**, pas le modèle du jeu : 960 000 triangles, contours compris. Le maillage de jeu (7 340 triangles pour le corps nu) existe, mais la tenue reste à retopologiser et à cuire en textures pour tenir 8 à 12 k.
- Défauts connus : la cuisse traverse la jupe quand le genou monte haut ; petit pli sale derrière le genou ; dos du haut pauvre en plis ; bas du visage mou de face.
- `perso.py` et `planches-corps/` sont l'ancienne version, gardés tant que celle-ci n'est pas validée.

2026-12-20, visage et pose, version jeu, essai dans Unity :
- **Visage et pose** (`d9b98ab`, main) : mâchoire et joues plus nettes, sourcils et regard plus durs, sourire en coin, poids sur une jambe. Corrigés : cuisse à travers la jupe, pli du genou, dos pauvre en plis. Chaussures : bout et talon renforcés. Images `planches-heros/avant-apres-*.png`.
- **Version jeu** (`fb96eca`, main) : `heros.py ... cuire` lance `jeu.py`, `controle.py` réimporte l'export. 11 359 triangles, 1 matériau, 1 texture 1024, 30 os, 4 os au plus par point, 2,05 m debout, regarde vers +Z dans Unity. Pas de carte de normales : le shader du look C ne la lit pas. Doigts : les 4 ensemble + le pouce. Arme : os `Weapon.R` dans la paume droite. Poses vérifiées : `planches-jeu/poses.png`.
- **Unity** (branche `claude/perso-unity`, worktree `.claude/worktrees/perso-unity`, pas fusionnée) : avatar humanoïde, garde animée de 2 s, `HeroBody` remplace le bloc dans la rue des lanternes. Reconstruire : menu CanapRena/Build hero character. Captures dans `docs/art/persos/planches-unity/` de la branche.
- **Tests** : PlayMode 10/10, EditMode 451/451. Coût de 4 héros au lieu de 4 blocs : environ 0,4 ms par image (2,45 à 2,82 ms au départ, deux passes identiques ; RTX 5060 portable).
- **À ajuster, pas touché** : corps simulé de 0,4 m de rayon et 1,8 m de haut ; le héros en garde fait 1,95 m, et ses mains et ses pieds dépassent un peu du cercle.
- **Pas fait** : course, dash, frappe, sort et mort (le perso glisse en garde) ; arme en main ; couleur du joueur sur la tenue (seulement anneau, barre et contour teinté) ; autres maps que la rue ; test à la manette par le client.
- **Défauts connus** : en accroupi profond, la jupe se froisse derrière ; le contour fait des marches d'escalier dans les captures ; `perso.py` et `planches-corps/` sont à archiver.

2026-12-20, course et frappe (branche `claude/perso-unity`, `3224dc7` et `55e8b8c`, pas fusionnée, pas poussée) :
- **Sources** : `Jog_Fwd_Loop` et `Sword_Regular_A` (Quaternius, CC0), transférés et stylisés par `docs/art/persos/blender/mouvement.py`. Sprint écarté : 8,25 m/s d'origine, trop loin de nos 6 m/s.
- **Unity** : `HeroMotion` lit la simulation et ne la change pas. 4 couches : garde, course, frappe corps entier (à l'arrêt), frappe haut du corps (en courant, le dos ajoute la rotation que le bassin ne donne plus). Reconstruire : menu CanapRena/Build hero character.
- **Mesuré dans Unity, à 60 images/s** : course à 6,00 m/s ; pied posé, glissement moyen 0,21 m/s et pire 0,37 (Blender : 0,05 et 0,16), donc **au-dessus du seuil de 0,2 de `ANIMATION.md`**. Frappe : 20 images, comme la simulation ; pendant le coup, la pointe va d'environ +90° à droite à -55° à gauche, à l'arrêt comme en courant.
- **Transitions, depuis le geste au stick** : course pleine en 6 images (0,10 s), garde en 8 images (0,13 s). Le fondu lui-même dure 0,08 et 0,06 s ; à l'arrêt il attend que le joueur ait fini de freiner.
- **Tests** : PlayMode 11/11 (nouveau : `Hero_RunsAndStrikes_LikeTheSimulation`), EditMode 451/451. 4 héros au lieu de 4 blocs : environ +0,5 ms par image (2,4 à 2,9 ms, deux passes, RTX 5060 portable).
- **Images** : `docs/art/persos/planches-mouvement/` (vidéo en vue du jeu, poses clés de profil et de haut, frappe en courant).
- **Provisoire** : lame simple dans la main, visible en jeu ; `HeroBody.TrainingBlade = false` l'enlève. La vraie épée vient de la session armes.
- **Pas vérifié** : viser ailleurs que là où on court et courir à reculons (codé, ni testé ni regardé), arrêt sur image au moment où un coup touche, essai à la manette.
- **Pas fait** : dash, sort, mort (pendant un dash, le perso court), skins, couleur du joueur sur la tenue.

2026-12-20, dash, sort, chute et mort (branche `claude/perso-unity`, `d175c49` et `2ec92ec`, partie de main `a816859`, pas fusionnée, pas poussée) :
- **Choix** : le dash est une **glissade fendue** (`Sword_Dash`) : corps bas, jambe arrière tendue, épée devant. La roulade (`Roll`) écartée : en 0,15 s ses poses tête en bas ne se lisent pas de haut. Sort : `Spell_Simple_Shoot`, main libre seule. Chute : début de `Hit_Knockback`, bras en l'air. Mort : `Death01`, sur le dos. Tous Quaternius (CC0), même méthode que course et frappe.
- **Unity** : 4 couches de plus dans `HeroMotion` (dash, chute, mort, sort sur un masque main gauche). Le sort se lit sur `PlayerSimulation.SpellsCast`, donc après le tir : il ne le retarde jamais. Le bras vise la direction du regard. Mort : le corps reste couché là où il est tombé jusqu'à la manche suivante, comme avant ; mort après une chute : la pose de chute continue sous le sol.
- **Mesuré dans Unity, 60 i/s** : dash 9 images (0,15 s), montré en entier à la 2e, tête à 0,80 m du sol au plus bas (1,95 m debout), puis reprise en 0,12 s. Sort : main tendue 1 image après le tir, à 0,56 m devant la poitrine à l'arrêt, 0,81 en courant ; il reste tendu quand une frappe part juste après. Mort : tête à 0,25 m du sol. Chute : 38 images avant la mort.
- **Épée** : distance lame-centre de la tête au plus près : dash 0,43 m, sort 0,31 m, mort 0,28 m (seuil 0,12 ; test de la session armes : 0,22 m, vert).
- **Tests** : PlayMode 12/12 (nouveau : `Hero_DashesCastsFallsAndDies_LikeTheSimulation`), EditMode 451/451.
- **Perf** : 4 héros au lieu de 4 blocs, environ +0,8 ms par image (2,8 à 3,5-3,7 ms, deux passes ; avant ce passage et sans l'épée : +0,5). Huit couches d'animation par héros : à alléger si ça compte un jour.
- **Images** : `docs/art/persos/planches-mouvement/` (`dash-sort-chute-mort-jeu.mp4`, `dash-sort-jeu.png`, poses clés `dash`, `sort`, `chute`, `mort`).
- **Pas vérifié** : dash en arrière ou de côté par rapport au regard (le corps entier se tourne vers le dash), mort pendant un dash ou une frappe, essai à la manette. La chute n'a été regardée qu'en vue d'ensemble : la caméra lâche vite le joueur qui tombe.
- **Défauts connus** : de haut, le geste du sort à l'arrêt est petit. La glissade fait glisser les pieds au sol, c'est voulu. Côté simulation, rien ne manquait pour animer.

## Essai du 2026-12-22 : le héros refait à zéro (demande directe du client)
- **But** : comparer, rien d'autre. Même brief, mêmes caméras, même lumière. Le modèle du jeu et Unity n'ont pas bougé ; à lui de dire s'il remplace l'ancien.
- **Fichiers** : `docs/art/persos/blender/sculpte*.py` ; images dans `docs/art/persos/planches-heros-v2/` (`comparaison-corps.png`, `comparaison-tete.png` : ancien d'abord, nouveau ensuite).
- **Pas commité** : `heros-v2.blend` (91 Mo), il se refait en 3 min : `blender -b --factory-startup -P sculpte.py -- <dossier absolu> face blend`.
- **Choix du client (2026-12-22)** : « Le nouveau, peaufine-le ». Fait : main sur la ceinture et déhanché, visage plus animé (yeux agrandis, nez et mâchoire affinés), cheveux redessinés avec une raie, plis de jupe, col continu. Images : `avant-apres-corps.png`, `avant-apres-tete.png` (les `comparaison-*.png` montrent l'essai d'avant).
- **Nouvelle tête (2026-12-22)**, demandée par le client (« le corps est bien et le visage est pas ouf », repartir de zéro et suivre la DA). Idée : la coupe du logo. Grandes lames asymétriques, nuit en haut, un seul plan en biais passe les pointes en cyan ; sourcil droit entaillé ; visage lisse, traits dessinés, ombres nettes. Source : `sculpte_tete.py` (`tete-seule` pour itérer en moins d'une minute). Images : `nouvelle-tete.png`, `avant-apres-nouvelle-tete.png`. Attend l'avis du client.
- **Proportions de la tête** : le client la trouvait trop allongée. Hauteur sur largeur passée de 1,77 à 1,41 (réglages `BAS, HAUT, SOMMET, LARGE` dans `sculpte.py`), coupe un peu remontée. Image : `avant-apres-proportions.png`.
- **À trancher** : les pointes peuvent prendre la couleur du joueur, comme le bas des textes dans l'UI La coupe. Le cyan actuel est proche du joueur bleu.
- **Limites** : sculpture de 3,5 millions de triangles, sans squelette ni version jeu. Défauts restants : raccord en pointe au bas du V, bords un peu crénelés de près (pointes de cheveux, un pli de la jupe), petites taches d'ombre sur la joue et sous le cou.
- **Suite, si le client valide** : version légère, squelette aux mêmes noms d'os, reprise des animations, essai dans Unity dans un worktree.

## Lien avec les autres DA (lues le 2026-12-20, aucune n'est encore choisie par le client)
- Magie : leur règle est « contour sombre, jamais de halo ». Les planches v4 ont encore un halo sur la lame, la gemme et le sort : à enlever si cette règle est validée.
- Magie : la foudre violette (`#A24DFF` en palette A, `#6A35F0` en C) est proche de la peau violette de `M` : à vérifier ensemble si `M` est choisie.
- Map : les 3 sols sont clairs au soleil et sombres à l'ombre. `M` est sombre : bien au soleil, à vérifier à l'ombre. Les planches v4 sont sur l'ancien sol en bois.
- Armes : la lame des planches v4 est provisoire, l'arme viendra de la DA armes. Les planches armes et map montrent encore d'anciens persos.

## Points à savoir
- Rendu des planches : three.js, réglé à l'œil pour ressembler au look C. Ce n'est pas une capture d'Unity.
- Les planches ne sont pas des modèles de production : pas de rig, pas de dépliage, budget de triangles non mesuré.
- Le GDD §2.3 décrit encore un seul perso trapu de 1,2 m ; les planches suivent la bible (adulte, 6,5 à 7 têtes), donc des persos d'environ 2 m (v2) pour des blocs de 1 m. Échelle à trancher avant le passage dans Unity.
- Couleurs des joueurs : celles de la bible, toujours provisoires. Elles ne sont pas liées à un perso.

## Reste
1. Faire essayer dash, sort, chute et mort (branche `claude/perso-unity`) au client, puis fusion. Ensuite : premier skin (avis DA : Mages de combat), corps femme, puis les 7 autres skins.
2. Poser dessus les idées en réserve (cornes, doublure), puis vues de dos, poses de frappe, dash et sort, test daltonien.
   Passage dans Blender pour le vrai modèle : seulement quand le client a validé la DA (règle 9 de `SESSIONS.md`).
3. En tirer les principes pour la DA d'UI v3 et mettre à jour la bible §2 (gabarit commun au lieu de 4).
4. À faire valider en jeu : cornes, queues, capes et cheveux (ou pierres de la v2) élargissent la silhouette sans changer la hitbox, donc il faut vérifier qu'on comprend où taper.

## Héros v3, refait de zéro (2026-12-22)

- **Demande du client** : repartir de zéro (corps, tenue, visage), inspiré du ton de Hades, Sworn, Dofus et Waven ; rendu propre et pro, corps bien proportionné, visage bien défini. La coiffure pourra changer plus tard.
- **Corps** : anatomie muscle par muscle, environ 7 têtes, en appui sur une jambe. **Visage** : paupières, arête du nez, lèvres et mâchoire sculptées, et non plus dessinées à plat.
- **Tenue** : manteau sans manches à la couleur du joueur, deux pans coupés en biais (inégaux), maillot sombre, ceinture à boucle barrée d'une diagonale, brassards, bottes hautes. Dessin original, aucune forme reprise d'un jeu.
- **Fichiers** : `docs/art/persos/blender/heros_v3.py` et `blender/v3/`, planches dans `docs/art/persos/planches-heros-v3/`. Options : `torsenu`, `couleurs`, `couleur=#hex`, `argile`, `vite`, `blend`.
- **Limites** : sculpture d'environ 3,7 millions de triangles, sans squelette, pas dans Unity. Petites marques d'ombre de chaque côté du nez, bas du cou un peu raide, liserés légèrement ondulés de très près. Contrôle fait à l'œil seulement.
- **Suite si validé** : version légère, squelette aux mêmes noms d'os, reprise des animations, test dans Unity. Les pans devront bouger avec la course et le dash.

## Héros v4, sur une base anatomique (2026-12-22)

- **Retour du client sur la v3** : corps pas réaliste, trapèzes et proportions bizarres. Demande : s'informer sur les méthodes de pros, puis refaire de zéro.
- **Ce que disent les sources** : chez Supergiant, presque tous les personnages de Hades partent d'un de leurs deux corps de base, remodelé ensuite (artiste 3D Paige Carter, article Game Developer, octobre 2020).
- **Décision du client** : exception à la règle « pas d'import de modèles » pour un corps de base CC0. Choix : Quaternius, « Superhero Male » (`docs/art/persos/base-corps/`).
- **Corps** : base remodelée (avant-bras affinés, trapèzes abaissés, épaules, jambes et tête ajustées), environ 7 têtes. Le squelette porte les noms d'os Quaternius, comme les animations sources. **Visage** : yeux agrandis, nez raccourci, menton et mâchoire renforcés, cils et cheveux créés pour nous ; les sourcils viennent du pack.
- **Tenue** : tunique croisée en biais (une épaule nue), ceinture d'étoffe nouée, pan coupé en diagonale, pantalon ample, bottes, un brassard et un avant-bras bandé, broche fendue comme le logo. Pan, pantalon et bouts de ceinture tombés par simulation de tissu. La couleur du joueur est sur la tunique et le pan.
- **Fichiers** : `docs/art/persos/blender/heros_v4.py` et `blender/v4/`, planches dans `docs/art/persos/planches-heros-v4/`. Options : `nu` (corps en argile), `torsenu`, `couleur=#hex`, `vite`, `blend`.
- **Limites** : rendu Blender, contrôle à l'œil, pas dans Unity. Maillage d'affichage trop lourd pour le jeu, mais le corps d'origine ne fait qu'environ 6 300 faces. Pan, pantalon et bouts de ceinture n'ont pas encore de poids d'os. Col un peu irrégulier de très près.
- **Suite si validé** : version légère, tenue liée au squelette, animations, test dans Unity.

## Héros v4 en version jeu, dans Unity (2026-12-22)

- **Décision du client** : « on peut partir sur ce perso ». Fait sur la branche `claude/heros-v4` (partie de main `cb6c367`), ni fusionnée ni poussée.
- **Modèle** : 12 533 triangles, une texture 2048, 52 os (mêmes noms que l'ancien héros, plus 22 os de tissu), 4 os par point au plus. Au-dessus de la bible (12 000 triangles, texture 1024) : à accepter ou à réduire.
- **Couleur du joueur** : masque dans l'alpha de la texture (1 = tunique et pan, 0,5 = bordures), multiplié par `_TeamColor` dans `LookB_Toon`. Bordures en bronze sombre pour le joueur jaune (`_TrimTint`). Un seul modèle et une seule texture pour les 4 joueurs.
- **Animations** : garde, course, frappe, dash, sort, chute et mort refaites pour ce corps, mêmes durées. Règles, collisions et événements inchangés.
- **Tissu** : `HeroCloth.cs` fait bouger la jupe et les bouts de ceinture (gravité, inertie, jambes qui poussent le tissu, gel pendant le hit-stop).
- **Mesuré dans Unity** : jupe à 8,5 cm au moins de l'axe des cuisses ; épée à 24 cm au moins du centre de la tête ; pied au sol 0,29 m/s de glissement moyen ; dash 9 images, comme la simulation. Nouveau test : `HeroLookTests` (`HERO_LOOK=<dossier>` écrit des vues de près).
- **Coût** (3 séries, machine au repos, verrou Unity pris) : 4 héros au lieu de 4 blocs = +0,5 ms par image au départ, +0,8 pendant la casse, +1,3 en mort subite ; image moyenne à 5 ms environ. Tissu : 0,1 ms par héros.
- **Tests** : PlayMode 35/35, EditMode 623 réussis et 1 ignoré (avant un petit allègement de `HeroCloth.cs`, sans lien). `Hero_Sounds` a raté 2 fois sur 4 (stick simulé sans effet) quand d'autres sessions lançaient Unity sans verrou commun, puis 0 fois sur 5 séries identiques avec le verrou. Cause probable : lancements en parallèle, pas démontrée.
- **Limites** : couché (mort), le pantalon dépasse un peu de la jupe. De loin, l'épaule nue réduit la part de couleur du joueur, le cercle au sol aide. Pas essayé à la manette.
- **Fichiers** : `docs/art/persos/blender/v4/jeu.py` (option `cuire` de `heros_v4.py`), `garde.py`, `mouvement.py`, `controle.py` ; images et vidéo dans `docs/art/persos/planches-jeu-v4/`.
- **Lobby et réglages** : `main` (10e2778) intégré dans la branche, sans conflit. `HeroBody.CreatePuppet` pose `{corps, corps, contour}` avec la tunique à la couleur de la place, et le tissu bouge aussi dans les menus. Corrigé en même temps, menus et combat : les bouts de ceinture traversaient la jupe quand la cuisse avançait. Affiché petit, le contour perçait autour de la bouche et du nez : `_Behind` dans `LookB_Outline` le recule de 4 cm pour le héros et l'épée (0 par défaut, sans effet ailleurs). Images : `planches-jeu-v4/lobby-1.jpg`, `lobby-4.jpg`. Tests : EditMode 629 réussis et 1 ignoré, 18/18 en PlayMode (kit, lobby, menus, héros) ; après la retouche du contour, seulement le test du lobby à 4 et `HeroLookTests`, verts.

## Gestes des armes, et constat des animations (2026-12-22)

Branche `claude/gestes-armes`, ni fusionnée ni poussée. Aucune durée, règle ou zone de dégâts ne change.

- **Retour du client** : « les armes n'ont pas les bonnes animations ». À l'épée lourde, les dégâts semblaient tomber quand il ramenait l'épée.
- **Trois causes trouvées** : la lame était encore sur le côté au premier instant du coup (65° de l'avant), l'arrêt sur image figeait cette pose, puis le geste sautait à la fin ; la traînée du coup s'affichait dès l'appui, 0,32 s avant les dégâts.
- **Corrections** : lame devant dès l'instant des dégâts ; après l'arrêt sur image, le geste reprend de la pose figée au lieu de sauter ; la traînée part avec le coup ; retour lame à la verticale, qui ne repasse pas devant. La dague a son propre coup de pointe. L'épée légère passe devant au moment des dégâts.
- **Mesure** : `Kit_TheBladeIsInFront_WhenTheDamageFalls` relève, image par image, l'angle entre l'avant du joueur et la pointe quand les dégâts tombent : lourde 28°, lance 0°, légère 36°, dague 6° (avant : 65, 1, 166, 113).
- **Planches** : `docs/art/persos/planches-gestes/`. Elles datent d'avant la correction de la traînée, qui y apparaît encore dès l'appui ; `trainee-corrigee.jpg` montre le résultat.
- **Ceinture du lobby** : le test passe, 31° au plus après une image longue, 29° après un retournement.
- **Tests** : gestes, héros, lobby et EditMode réussis. Le test de la lame n'a pas été relancé après la dernière retouche de l'épée légère (3 lancements déjà faits) ; le son du coup part toujours dès l'appui.

### Fluidité des animations déjà en place

Constat fait avec `blender/constat.py`, puis corrigé. Planches `avant-apres-*.jpg` (avant en haut, après en bas) et vidéo `animations.mp4`, dans `planches-gestes/`. Gestes de sort non touchés.

| Animation | Avant | Après |
|---|---|---|
| Garde | immobile à l'œil | souffle visible, poids qui passe d'une jambe à l'autre, pieds fixes |
| Frappe légère | pieds qui glissent jusqu'à 10 cm par image au départ, tête qui plonge à 1,14 m | 3,7 cm au plus au départ, tête à 1,26 m au plus bas ; au retour, un petit pas ramène les jambes en garde |
| Dash | figé de l'image 4 à 13, finit accroupi (tête à 1,16 m) | bras et buste continuent de bouger, finit debout dans la garde (1,54 m) |
| Course | tête qui monte et descend de 22 cm ; glissement moyen du pied posé 0,29 m/s | environ 14 cm ; 0,16 m/s |
| Chute | part plié en deux, presque figé après 0,3 s | part de la garde, se débat pendant 0,9 s |
| Mort | à-coup de 30°/image² aux jambes, bras à travers la jambe | 10, plus rien ne traverse |
| Passages | mélanges linéaires | entrée et sortie de course adoucies, sortie du dash adoucie ; l'entrée du dash et de la frappe reste immédiate |

- **Tests Unity** : `Hero_RunsAndStrikes`, `Hero_DashesCastsFallsAndDies`, `Hero_WearsThePlayerColour`, `Hero_Sounds` réussis. Dash : 9 images, comme avant.
- **Restes** : en course, l'avant-bras frôle la cuisse sur 2 images ; après un arrêt complet, la course repart toujours du même pied.

### Assemblage pour le client (2026-12-22)

- Réunis sur `claude/gestes-armes` : `main`, `claude/retours-test`, `claude/sons-v2`, `claude/armes-v2`. Seul conflit : `MenuSoundTests.cs`, volume muet et vérifications des sons gardés.
- Nouvelle dague et nouvel arc regardés avec les gestes : rien à corriger à la distance de jeu.
- EditMode : 637 réussis, 1 ignoré. PlayMode complet : 47 sur 48. Lame au moment des dégâts : lourde 27°, lance 2°, légère 37°, dague 7°.
- Rouge : `Title_Match_Podium_Title_WithGamepads`, 4 échecs sur 4 (série complète, puis 3 fois seul). Il attend 60 s le début du combat, alors que deux choix de 30 s sans réponse les prennent déjà. Attente passée à 90 s, pas encore relancé.
- Vidéo : `docs/art/persos/planches-gestes/combat-7-armes.mp4` (20,5 s, sans son).

### Marque des frappes retirée (2026-12-22, demande du client)

- Plus de secteur bleu au sol, ni de trait de la lance, ni d'arc à la couleur du joueur : le geste montre le coup. Dégâts et portée inchangés.
- EditMode : 637 réussis, 1 ignoré. PlayMode : seulement les 3 tests d'armes, réussis. Vidéo `combat-7-armes.mp4` refaite.
