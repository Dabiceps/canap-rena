# Conversation DA : bruitages

Responsable : conversation « DA : les sons ». Dernière mise à jour : 2026-12-21.

## État
**2026-12-21 : sons des animations branchés dans le jeu à la demande du client (« Oui, on branche »), sur la branche `claude/sons-anim`, pas encore fusionnée.** Sons du logo Respell livrés, à faire écouter. Les explosions et les sons d'éléments du jeu attendent toujours les VFX.

Avant ça : **en pause à la demande du client : on reprend les explosions et les éléments avec le skill `sfx-designer` quand les effets visuels (VFX) seront faits.** Tour 3 livré : 3 prises simples et douces des 6 mêmes sons. Aucune prise choisie. Pas de musique (le client la veut plus tard).

| Prise | Contenu |
|---|---|
| `S` Souffle | presque rien que de l'air ; le dash est un simple whoosh |
| `P` Plein | le même naturel avec du corps : vrai impact, tissu, pierre |
| `F` Féerique (avis DA : celle-ci) | l'air de Souffle avec un halo doux de deux ou trois notes fixes (la, mi, si) |
| `L` Lame nue | préférée du tour 1, gardée pour comparer |

- Page d'écoute : https://claude.ai/artifact/UhxSQnC4adMweWEACvxfrC ; collection `choix` (`choix` = `y` ou `n`, `note`) ; slug `e05ea8d9-3b6b-468c-b326-ac60c23b9705`.
- Ids : `S`, `P`, `F` pour une prise, puis `S-epee`, `-touche`, `-sort`, `-explosion`, `-dash`, `-mort`. Le client peut mélanger les prises son par son.
- Fichiers : `docs/audio/da/sons/` (MP3), `SOURCES.md` (auteur et licence par son, tout en CC0 ou synthèse), `mesures.json`.
- Tout refaire, WAV compris : `python -P docs/audio/da/src/gen.py <dossier de travail>` (skill `sfx-designer` nécessaire). Le script remet aussi les formes d'onde dans la page.

## Sons des animations (2026-12-21)
Dossier : `docs/audio/da/anim/`. **Personne ne les a écoutés avant le client.**

**Branchement (branche `claude/sons-anim`, copie de travail `.claude/worktrees/sons-anim`)**
- `SfxPlayer` tire une variante au hasard, jamais deux fois la même de suite. Les pas ont leurs propres pistes : ils ne coupent pas un coup.
- `HeroMotion.FootPlanted` signale le contact du pied, à 0,04 et 0,54 du cycle de course. À revoir si l'animation de course change.
- Chute dans le vide : `chute` seul, sans le corps sur la pierre.
- Test `Hero_Sounds_FollowTheSimulation`. Toutes les suites passent : PlayMode 13, EditMode 451.
- Pas mesuré : le retard ajouté par le tampon audio d'Unity. Pas entendu en jeu.
- Explosion, compte à rebours et choix gardent leurs sons provisoires.

- **À écouter** : `course-frappe-epee-nouveau.mp4` et `dash-sort-chute-mort-jeu-nouveau.mp4`. Les mêmes en `-avant.mp4` ont les sons provisoires du jeu, au même volume perçu. `variantes.mp3` : les 15 sons à la suite, dans l'ordre du tableau.
- **Refaire** : `python -P docs/audio/da/src/anim.py <dossier de travail>`. Sources : `anim/SOURCES.md`. Mesures : `anim/mesures.json`.

| WAV (48 kHz, 16 bits) | Contenu | Pic après l'événement |
|---|---|---|
| `epee_1` à `3` | air, air plus clair, léger frottement de lame | 110 ms, au milieu du coup |
| `touche_1` à `3` | choc, corps, lame qui entre | 12 ms |
| `dash_1` à `3` | whoosh du tour 3, raccourci ; 2 avec un peu de tissu, 3 plus clair | 75 ms |
| `pas_1` à `3` | un pas sur pierre, 12 LUFS sous l'épée | 12 ms |
| `sort_geste` | tissu et un peu d'air, sans élément | 60 ms, main tendue |
| `chute` | vent et tissu qui s'éteignent | 160 ms |
| `mort` | assise, dos au sol, épée posée | 600 ms, dos au sol |

**Règle** : lancer chaque WAV à l'instant de l'événement du jeu, le retard du pic est déjà dans le fichier. Si la durée d'un coup change, recaler le son.

**Calage** : dans les vidéos livrées, le pic tombe à moins de 1 ms de l'instant visé. Cet instant vient d'images lues une par une à 30 images/s, donc la vraie marge est d'environ une image (33 ms), et deux pour les pas.
- Avec les sons provisoires : l'épée tombe 104 ms trop tôt, le dash 85 ms trop tard.
- **La chute ne se voit pas dans la vidéo** : le joueur jaune disparaît à 7,33 s. Son son est placé là par déduction.
- **Aucun coup ne touche dans les vidéos** : `touche_1` est posé sur la mort du joueur bleu (5,87 s).
- Le dash au ralenti de la fin (à partir de 8,2 s) est muet exprès.

**Avis sur le skill `sfx-designer`**
- *Bien tout seul* : grosse banque CC0 déjà installée (aucun téléchargement), rendu rapide, sources tracées, mesures utiles. Ses préréglages épée, whoosh et pas partent de vrais sons, proches de ce qu'on veut.
- *Corrigé à la main* : timbres (premières épées trop sourdes, mort à 90 % sous 150 Hz), whoosh qui démarrait trop sec, pas qui claquaient deux fois, durées et place du pic.
- *Faible* : le repérage dans la vidéo donne 3 instants dans la première et rate tous les pas ; il faut lire les images. Le préréglage de gros coup empile 6 couches, dont 2 non CC0. L'analyse juge un whoosh comme un choc et se plaint à tort ; elle n'a signalé ni le double choc des pas ni la mort trop grave. Peu de vrais pas sur pierre en stock (2, plus un de Kenney). Il ne dit pas si un son est agréable.

Points faibles connus : les trois dashs partagent le même whoosh ; `touche_2` est plus sourd que les deux autres ; la source du vent de la chute vient d'un auteur qui l'a peut-être traitée.

## Sons du logo Respell (2026-12-21)
Demandés par le client via la conversation « DA : l'identité du jeu ». Dossier `docs/audio/da/logo/`. **À écouter : `respell-titre-son.mp4`**, puis `attente-30s.mp3` (30 s sur l'écran titre). Refaire : `python -P docs/audio/da/src/logo.py <dossier de travail>`. Rien dans Unity.

| WAV | Départ dans la vidéo | Contenu | Volume (200 ms, LUFS) |
|---|---|---|---|
| `arrivee` | 0 s, pic à 0,26 | air, puis choc du freinage | -18 |
| `tension` | 0,58 s | lame qu'on tire, à peine audible | -31 |
| `coupe` | 0,80 s | air et tranche | -16 |
| `glace` | 0,90 s | craquement, éclats, trois notes fixes très bas | -18 |
| `coupe_retour` | 3,90 s puis toutes les 3 s | le même air, 11 LUFS plus bas | -27 |
| `feu` | 3,90 s | souffle de flamme, crépitement | -24 |
| `foudre` | 6,90 s | claquement, ciel qui se déchire, tonnerre qui roule, zap de synthèse | -21 |
| `foudre_retour` | en boucle | la même, plus bas | -24 |
| `glace_retour` | 9,90 s, retour du cycle | la glace sans les notes | -25 |

La coupe et les éléments vont de gauche à droite comme à l'image. Aucune matière d'élément n'avait été choisie avant : c'est une première proposition, à ne pas prendre comme base des sorts sans son avis.

**Retours du client (2026-12-21)** : la vidéo est « pas mal », mais l'éclair (`foudre.wav`) fait trop « vraie électricité », il le veut façon animé. Trois éclairs refusés (commit `76993bf`) : « pas vraiment des sons d'éclair », un son d'épée et un son féerique. **Il veut la foudre** : craquement et tonnerre d'abord.

**Foudre choisie par le client : la 3**, la plus grosse, avec le tonnerre qui roule 1,5 s. Elle est maintenant dans `foudre.wav`, dans la vidéo complète et dans la boucle (`foudre_retour`, 3 LUFS plus bas). Code : `src/foudre.py`. Les deux autres sont dans git (commit `439bd36`). À reprendre comme base pour le sort de foudre du jeu.

**Dans le jeu (2026-12-25, branche `claude/sons-logo`)** : le client n'entendait un son « que sur la glace ». En fait aucun élément n'avait de son : `logo_coupe.wav` est la lame seule (`coupe.wav`, octet pour octet), et la glace apparaît 0,1 s après elle.
- `logo_glace`, `logo_feu`, `logo_foudre` : un signal par élément (`Cue.LogoIce/LogoFire/LogoBolt`), levé par `LogoAnim` à l'image où l'élément sort de la coupe, au lancement comme au titre, à chaque passage (toutes les 3 s).
- Même volume pour les trois : -23 LUFS sur 200 ms, la coupe est à -16. Voix à part, hors de `CueMix`, qui aurait baissé la glace juste après la lame.
- Matière : `glace_court` et le pouf de `boule_de_feu` (`docs/audio/sorts`, pas encore écoutés par le client) ; pour la foudre, celle qu'il a choisie pour ce logo, pas `eclair`, fait de vraie électricité comme l'éclair qu'il avait refusé. Refaire : `python -P docs/audio/da/src/logo_jeu.py`.

## Décisions du client
- Tour 1 : Lame nue est la préférée, mais trop brute, il lui manque la fantasy animée et la magie. La bête et Le ravalé sont refusés comme style du jeu : **la DA sonore doit être globale, pas un thème**. La bête irait pour un sort d'invocation (commit `e95a917`).
- Tour 2 : L'acier chante, Le grand trait et L'éther sont refusés (commit `03440a8`) : **pas agréables à l'oreille**, trop aigus ou trop graves par moments, trop modifiés.
- **Le dash doit être juste un bruit d'air, un whoosh.**
- **Référence d'agrément : Hades 1 et 2.** On s'en inspire, on n'en reprend aucun son.
- Tour 3 (commit `e597bdc`) : **le dash est « pas mal »**, prise non précisée. **Les explosions sont à refaire** : elles sonnent comme des bombes réalistes, il veut des explosions de sorts, de feu et de magie. Pas maintenant.
- Pas de musique pour l'instant (**changé le 2026-12-22 : il en veut une**).

## Règles tirées des retours
1. Un geste = un vrai son, deux ou trois couches au plus.
2. Aucune hauteur qui glisse, aucune distorsion, 3 demi-tons de réglage au plus.
3. Un whoosh monte, passe et s'éteint : garder la montée d'air (70 à 100 ms), ne pas la couper.
4. La magie est derrière : notes fixes et accordées entre elles, donc jamais fausses quand 4 joueurs jouent ensemble.

## Recherche
- **Hades** : aucune source trouvée sur la fabrication du dash, des coups ou des sorts. Darren Korb fait les sons lui-même, joue beaucoup pour régler l'équilibre, et met en avant le son le plus important du moment. [The Sound of Hades](https://gameplay.co/hades-game-music-sound-design-darren-korb-supergiant-games/)
- **Diablo IV** : vrais enregistrements (bâtons enflammés agités devant les micros pour un sort de feu), jamais deux fois le même son à l'identique, nombre de sons simultanés limité à cause de la vue iso. [Blizzard](https://news.blizzard.com/en-gb/article/23731236/diablo-iv-quarterly-updateoctober-2021)
- **Baldur's Gate 3** : actions puissantes mais subtiles, sans trop en faire. [Larian](https://www.asoundeffect.com/baldurs-gate-3-game-sound-design/)
- **Gêne à l'écoute** : des études pointent l'acuité (aigus perçants), et pour certaines la rugosité. Lu seulement dans des résumés de recherche.

## Contrôles
**Personne n'a écouté ces sons avant le client** : ils sont réglés par la mesure (volume, durée, attaque, spectre).
- `src/confort.py` mesure une acuité et une rugosité approchées. **Elle ne prédit pas le goût du client** : Lame nue, sa préférée, y est la plus rugueuse des quatre versions des tours 1 et 2. Elle sert de garde-fou, pas de note.
- Même volume perçu pour un même son dans toutes les versions. Mêlée : les mêmes 46 sons en 8 s, hauteur ±5 % comme dans le GDD §8.5.

Points faibles connus : Souffle et Féerique partagent les mêmes sources, la différence est le halo ; explosion et mort restent proches ; dans Plein, l'épée et le coup qui touche ont une forme proche ; le sort de Féerique perd un peu de volume en mono.

## Sons des menus (branche `claude/sons-menus`, à écouter par le client)
- **25 sons + 2 du logo** dans `Resources/Sfx`, faits par `src/menus.py` : bois, tissu, cartes, acier de couteau, vrais sons CC0 seulement. Sources et mesures : `docs/audio/da/menus/`. Vidéo du parcours : `docs/audio/da/menus/parcours.mp4`.
- **L'UI ne joue rien** : elle lève `UiCue` (assembly UI), `SfxPlayer` répond. Seuls les appuis des joueurs sonnent, pas les bots ni les fins de temps.
- **Pas d'empilement** : `CueMix`, un même son une fois par 60 ms, et chaque son de menu baisse si d'autres viennent de partir. 6 voix à part : un menu ne coupe jamais un coup.
- **Le match était muet** : seule la scène Boot avait un `AudioListener`. `SfxPlayer` écoute lui-même quand la scène n'en a pas.
- Provisoires remplacés : corps, dash prêt, sort prêt, refus, compte à rebours, départ. `countdown.wav` et `pick.wav` supprimés. Il reste `explosion.wav` (après les VFX).
- Refaire la vidéo : test `MenuSoundTests` avec `MENU_VIDEO=dossier`, puis `src/menus_video.py dossier`.

## Retour du client après avoir joué (2026-12-22) et branche `claude/sons-v2`
- « Il manque une musique, du coup on entend trop les sons », et les bruitages « pourraient être mieux ».
- **Répétés baissés** (`SfxPlayer.VolumeOf`) : épée, dash, déplacement de lame, carte visée -3 dB, pas -6 dB.
- **Trois refaits** : pas (5 de la même semelle au lieu de 3 dépareillés), corps touché (3 au lieu d'un), déplacement de lame (le même fourreau à trois endroits, sur un bois feutré). Tous dans `src/menus.py` ; les pas de `docs/audio/da/anim` sont l'ancienne version.
- **Frappe calée sur les dégâts** (`StrikeCue`, suit l'horloge de la simulation) : le pic du whoosh tombe au `startup` de l'arme. Lance et épée lourde attendent (`epee_*`, pic à 110 ms) ; épée légère et dague partent à l'appui avec une version plus courte (`epee_vite_*`, pic à 40 ms). L'épée lourde a un bruit de levée discret. Arc, arbalète et disque sonnent au départ du tir (`tir_*`). Une préparation interrompue (dash, chute, gel) coupe le son en 30 ms.
- **Place de la musique** : déposer `Resources/Music/menu` et `Resources/Music/combat`, rien d'autre à brancher. `MusicPlayer` fond de l'un à l'autre en 1,5 s, baisse à 60 % pendant les choix et la pause, et cède la place 0,15 s sous un gros coup (mort, explosion, 20 dégâts ou plus). La ligne « Musique » des options n'apparaît que s'il y a un morceau. Sans fichier, rien n'est créé.
- **Musiques proposées, CC-BY 4.0, rien de téléchargé, choix du client attendu** : [Ishikari Lore](https://incompetech.com/music/royalty-free/index.html?isrc=USUAN1100192) + [Perigrine Grandeur](https://incompetech.com/music/royalty-free/index.html?isrc=USUAN1100114) (recommandé) ; [Intervention](https://www.scottbuckley.com.au/library/intervention/) + [Nightfall](https://www.scottbuckley.com.au/library/nightfall/) ; [A Dragon's Lullaby](https://www.scottbuckley.com.au/library/a-dragons-lullaby-2023/) + [Shadowreign](https://creatorchords.com/music/shadowreign/). CC-BY demande un crédit visible dans le jeu : écran à faire.

## Ce qui changera
- **Magie choisie** : une couche par élément (feu, glace, foudre) par-dessus le sort, l'explosion et le dash.
- **Armes choisies** : l'épée et le coup qui touche prennent le poids et la matière de chaque arme.

## Reste
0. `claude/sons-anim` est fusionnée dans main. Attendre le retour du client sur les sons du perso en jouant, et sur les sons de menus (vidéo).
1. Attendre les VFX pour les explosions et les éléments.
2. Refaire les explosions, et revoir le lancement du sort, en explosions de magie calées sur l'image de chaque VFX : le feu ou l'élément devant, pas le souffle de bombe ni les gravats.
3. Pousser les autres sons : 3 à 4 variantes par son, couches par élément et par arme, sons de map.
4. Brancher dans Unity à la place des sons provisoires de `docs/audio/SONS_J1.md`.

Note licence : les dossiers `owner-*` du skill `sfx-designer` ne sont pas en CC0, donc pas utilisés.

## Pas par type de sol (branche claude/pas-sols, 2026-12-22)
Demande du client : « il faut que tu fasses des bruits de pas pour chaque type de sol, parce que là c'est des bruits de cailloux, mais la map dragon, c'est de la terre ». Le son suit la case sous les pieds (`StepGround`), rampes et sol dégagé par la casse compris ; sol inconnu = pierre.

| Sol du jeu (`look`) | Son | Fichiers |
|---|---|---|
| dalle (sans look), brick, crown, slate | pierre | `pas_1..5` (inchangés) |
| soil, earth | terre | `pas_terre_1..5` |
| grass, moss | herbe | `pas_herbe_1..5` |
| deck, hold, hull, wood | bois | `pas_bois_1..5` |
| clay | argile | `pas_argile_1..5` |
| comb, wax | cire, qui colle un peu | `pas_cire_1..5` |

Nouvelle matière : l'ajouter dans `StepGround.TryOf` (un test échoue si une map a un sol non classé).
**Musique** : client = « Cordes et peaux », avec plusieurs thèmes de combat. Déposer les fichiers dans `Resources/Music/combat/` (ou un seul `combat`) ; un thème par round, au hasard, jamais deux fois de suite (`ThemePicker`), fondu de 1,5 s entre deux.

## Musiques branchées (2026-12-22)
« on garde toutes les musiques » : 7 morceaux de Kevin MacLeod (CC BY 4.0, crédits dans `CREDITS.md` et sous les options du titre). Menu : Ishikari Lore ; combat : les 6 autres, un par round. Boucles coupées par `docs/audio/da/src/musiques.py`, points de coupe et mesures dans `docs/audio/da/musique/mesures.json`. Toutes à -23,5 LUFS, lecture en continu. Raccords vérifiés par la mesure, écoutés par personne ; Ibn Al-Noor est le moins sûr (il ne se répète pas à l'identique).
