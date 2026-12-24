# Anim-melee : suivi

## Mêlée v6 (2026-12-23)
**Fait** : garde, course et coup pour l'épée légère, l'épée lourde, la dague et la lance (12 FBX, dans `HerosHomme/` et `docs/art/persos/export/`). Les coups gardent leurs noms actuels (`frappe` = épée légère). Durées de jeu inchangées.
- **Contrat pour le branchement** : `docs/art/persos/blender/v6/melee-temps.md` (durées, instants, tables `Twist`).
- **Scripts** : `melee_base.py` (socle), un script par arme, `melee_controle.py` (mesures, planches, vidéo).
- **Planches et vidéo** : `docs/art/persos/planches-v6/melee/`.

**Refaire une arme** : `blender -b --factory-startup docs/art/persos/blender/heros-jeu.blend -P docs/art/persos/blender/v6/melee_<arme>.py`, puis `melee_controle.py -- <arme> docs/art/persos/export <dossier images>`.

## À savoir
- Bassin et jambes de la course = `heros-homme-course.fbx`. Si cette course change, relancer les quatre scripts.
- Le coude et le genou plient autour de leur vrai axe, la torsion du poignet est partagée avec l'avant-bras. Avant, l'avant-bras vrillait jusqu'à 180°.
- Les profondeurs de traversée données par `melee_controle.py` sont des indices : elles comptent aussi la peau qui se touche au pli. Confirmer avec `pres=coup:16,course:0`.

## Pas fait
- Rien n'a été vu dans Unity. Les `.meta` des 8 nouveaux FBX sont à créer par l'éditeur.
- Épée légère, garde : vue de face depuis la caméra de jeu, la lame pointe vers l'objectif et paraît courte.
- Planches : les taches noires des lignes « avant » viennent du rendu de contrôle, pas des anciens clips.
- Pas de version pour un héros femme ni de deuxième coup d'enchaînement.

## Lance reprise par le talon (2026-12-23)
- Retour du client : elle était tenue presque par la pointe. Garde, course et estoc refaits, main droite devant le talon, main gauche avant le milieu.
- La prise recule de 0,72 m le long de la hampe. Valeur et formule dans `melee-temps.md`, à appliquer dans `HeroWeapon.cs` par anim-corps. Les nouveaux clips et ce décalage vont ensemble.
- Pointe à 2,45 m aux dégâts et 2,71 m bras tendu, pour une portée de 3,00 m. Règles et modèle inchangés.
- Comparaison : `planches-v6/melee/lance-prise.png`. Dans `melee_controle.py`, l'option `centre` montre l'ancienne prise.
- À surveiller : la main gauche s'écarte de la hampe de 2,1 cm au pire (image 10) ; l'avant-bras droit est très tourné bras tendu (162°), sans défaut visible de près.

## Lourde, dague et légère retouchées (2026-12-23)
- **Lourde** : lame à plat posée sur l'épaule en garde et en course, garde de l'épée sous le menton et non plus au visage. Coup : grand arc bras allongés, fin basse à gauche, pointe à 0,2 m du sol.
- **Dague** : en garde, lame à plat devant la hanche, pointe vers la cible, visible d'en haut. Coup : même fente, 9 cm plus loin aux dégâts.
- **Légère** : lame à 2° de l'axe aux dégâts (24° avant), taille qui finit ouverte sur la gauche. Garde et course inchangées.
- **Contrat** : seules les trois tables `Twist` changent (`melee-temps.md`). Durées, instants, noms, prise et appuis identiques. FBX changés : `garde-lourde`, `course-lourde`, `lourde`, `garde-dague`, `dague`, `frappe`.
- **Socle** (`melee_base.py`) : `pose` fait reposer l'arme sur l'épaule ; `vrille` laisse tourner l'avant-bras plutôt que casser le poignet ; la torsion reste continue au-delà de 180°. La lance n'a pas été régénérée.
- **Images** : `planches-v6/melee/<arme>-avant-apres.png` et `retouche-avant-apres.mp4`. L'ancienne vidéo `melee-avant-apres.mp4` n'est plus à jour que pour la lance. Option `grand` de `melee_controle.py` : cadrage des planches.

**À surveiller**
- Lourde, coup : l'avant-bras droit frôle le torse au décollage (images 3 à 15, 7 cm mesurés, contre 5 avant), le pommeau frôle le ventre (images 17 à 37, 4 cm comme avant). Rien de choquant de près.
- Lourde, coup : la main droite se plie fort au décollage (103°, image 3), et l'avant-bras droit est très tourné après l'impact (200°), sans défaut visible de près.
- Lourde, course : la main gauche s'écarte de la poignée de 2,7 cm au pire (image 16).
- Rien n'a été vu dans Unity.

## Le buste travaille (2026-12-23)
Retour du client : buste toujours droit, frappe sans élan. Garde, course et coup refaits pour les quatre armes, d'après `POSTURES.md` et les planches 279, 350 et 360 de Muybridge.

Bascule du buste pendant le coup, en degrés (+ = vers l'avant), et voyage de la tête :

| Arme | Charge | Dégâts | Fin | Tête | Cibles |
|---|---|---|---|---|---|
| Lourde | +2 → **-28** | 26 → **38** | 44 → **66** | 68 → **132 cm** | -15 / 30 / 55 / 35 cm |
| Lance | +4 → **-28** | 20 → **38** | 26 → **54** | 68 → **135 cm** | -12 / 35 / 45 / 35 cm |
| Légère | +5 → **-10** | 15 → **28** | 19 → **50** | 35 → **86 cm** | -8 / 22 / 35 / 25 cm |
| Dague | +24 → **+4** | 24 → **38** | 30 → **53** | 20 → **86 cm** | +8 / 38 / 45 / 25 cm |

- Les cibles sont dépassées exprès : à la valeur de la fiche, l'élan ne se voyait pas assez en silhouette.
- **Course** : pieds identiques au millimètre, bassin incliné. Le buste s'enfonce à chaque appui (14 à 17° d'écart, avant : 4 à 8°) et roule d'un pied à l'autre.
- **Contrat** : `melee-temps.md`. Changent : les quatre `Twist`, la règle du bassin en course, la portée de la lance.
- **Socle** : `ar` et `mr` placent les mains depuis le milieu des épaules, pour qu'elles suivent le buste ; `foulee` et `bassin` animent la course.
- **Contrôle** : lignes BUSTE, TETE et CIBLES. Option `sil=coup:11,coup:27` : silhouettes pleines et images normales, de côté et en vue de jeu.
- **Images** : `planches-v6/melee/<arme>-avant-apres.png` et `buste-avant-apres.mp4` (muette). Les anciennes vidéos et `silhouettes.png` sont retirées, elles montraient les clips d'avant.

**À surveiller**
- La tête et le bassin voyagent bien plus loin du centre du joueur qu'avant, alors que la zone touchée ne bouge pas. À juger en jeu.
- Coup en courant : la bascule donnée par le bassin est perdue si seul le haut du corps joue le clip.
- La charge de la dague dure une image et celle de la légère deux : à vitesse réelle, c'est surtout la fin du geste qui se lit.
- En course, la bascule moyenne reste au-dessus de la cible (39 à 67° contre 18 à 24°) : la course du jeu était déjà aussi penchée, la redresser aurait refait le défaut.
- Lourde, coup : avant-bras droit contre le torse au décollage (7,1 cm mesurés, comme avant), poignet gauche très plié aux dégâts (121°, avant 113°). Rien de choquant de près.
- Rien n'a été vu dans Unity.

## Dague en rafale et légère en course (2026-12-24)
- **Dague** : cinq clips (`dague-ouvre`, `dague-a`, `dague-b`, `dague-fin-a`, `dague-fin-b`). Gauche-droite sur des appuis fixes, tête presque immobile. À brancher : `melee-temps.md`, « Dague en rafale ».
- **Légère** : `course-legere` refaite, lame devant et ouverte à droite. En passant à la garde ou au coup, la lame reste à 22 cm du corps au moins (avant : 1 cm).
- **Images** : `planches-v6/melee/dague-rafale-avant-apres.png` et `.mp4` (vitesse réelle deux fois, puis cinq fois plus lent), `legere-course-avant-apres.png`. La ligne course de `legere-avant-apres.png` est périmée.
- **Refaire** : `melee_dague.py -- suite`, `melee_legere.py -- course`. Contrôle : options `suite=` (avec `mesure`) et `tour=` de `melee_controle.py`.

**À surveiller**
- Rien n'a été vu dans Unity. Les `.meta` des cinq FBX sont à créer par l'éditeur.
- Entre les dégâts et la fin de A et B, la lame part sur le côté (37° à droite, 23° à gauche) : la traînée devient un arc, alors que la zone touchée ne change pas.
- Pendant la rafale, le corps reste 23 à 27 cm devant le centre du joueur.
- Coup droit : poignet plié à 100° juste après les dégâts, comme dans le coup d'avant. Rien de choquant de près.

## Mêlée v7 : gestes corps entier (2026-12-24)
Dague (5 gestes), épée légère (3 gestes), lance (prise au milieu). Le joueur avance pendant le coup, les jambes font le vrai pas.
- **Contrat** : `docs/art/persos/blender/v7/melee-temps-v7.md`.
- **Images** : `docs/art/persos/planches-v7/` (une planche vue du jeu, une de profil, un film muet par arme : vitesse réelle deux fois, puis cinq fois plus lent). La trace grise est un repère de contrôle, pas un effet.
- **Refaire** : `v7/b.sh dague7.py livre` (ou `legere7.py`, `lance7.py`). Essai sans FBX : `v7/essai.sh`. Vues de près des FBX : `v7/pres7.sh`.
- **Pied d'appui** : écrit fixe dans le monde. Il glisse si l'avance du jeu ne suit pas la courbe du contrat.

**À surveiller**
- Portée de la lance : voir le contrat, un choix de jeu est à faire.
- Lance, armé : l'avant-bras gauche serre le ventre (images 2 à 5), rien de choquant de près.
- Dague, 5e coup : tour complet en 10 images. La tête reste à 26-52 cm devant le joueur.
- Mélange, élan et course en jeu : pas vus, c'est à anim-corps.

**État (nuit du 24, pour reprendre)**
- Fait et commité : dague, épée légère, lance (clips, `.meta`, contrat, planches, films). anim-corps prévenue.
- En cours : import Unity en batch de ce worktree, pour vérifier les `.meta` des 10 nouveaux clips. S'il a été coupé : le relancer, et enlever le verrou `respell-unity.lock` s'il est resté sans Unity actif.
- Suite : décider de la portée de la lance ; regarder les gestes en jeu une fois branchés par anim-corps.
