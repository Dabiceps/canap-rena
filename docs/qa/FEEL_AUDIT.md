# Audit game feel (dash, coups, vibrations)

QA, 2026-12-21. Aucune partie jouée, aucun build lancé. Trois niveaux de preuve : **[L]** lu dans le code (branche `gameplay-reste`), **[V]** mesuré sur les vidéos `docs/audio/da/anim/*-nouveau.mp4` (30 i/s, donc 33 ms d'incertitude), **[S]** supposé, à vérifier en jeu. Les chemins sont sous `game/Assets/_Project/Code/`.

## 1. Appui → première image qui bouge → effet

Le pas de simulation est de **20 ms (50 Hz)** [L `ProjectSettings/TimeManager.asset`]. L'écran est en V-sync (qualité 5, aucun `targetFrameRate`) [L].

Chaîne commune : manette → `Update` mémorise l'appui (`Input/PlayerInputSource.cs:64-74`) → le prochain `FixedUpdate` le lit (`Gameplay/Agents/GameplayWorldHost.cs:90-102`) → `PlayerSimulation.Step` (`PlayerSimulation.cs:236`) → image : `PlayerAgent.LateUpdate` interpole entre les deux derniers pas (`PlayerAgent.cs:111-118`), donc **le perso affiché a toujours un pas (20 ms) de retard sur la simulation**. Le lissage de rotation est de 0,05 s, visuel seulement (`PlayerAgent.cs:20`).

| Action | Attente du pas | Effet dans la simulation | Première image qui bouge |
|---|---|---|---|
| Dash | 0 à 20 ms (moy. 10) | Dash lancé **dans le même pas** que l'appui, 0,53 m déjà parcourus (`PlayerSimulation.cs:277-285`). Particules au départ (`PresentationDirector.cs:201`), pose du dash à pleine force en 20 ms (`MapArt/HeroMotion.cs`, `DashIn`) | Même image que le pas [V : pose de dash dès la 1re image où il bouge] |
| Frappe | 0 à 20 ms | Le pas de départ compte déjà : 0,02 puis 0,04 puis 0,06 s, donc **dégâts au 3e pas, 40 ms après le départ, pas 60** (`PlayerSimulation.cs:629-640`, `GameplayWorld.cs:1076`). L'arc et le son partent dès le pas de départ (`PresentationDirector.cs:165`, `SfxPlayer.cs:97`), donc 40 ms avant les dégâts | Arc visible 3 images (~100 ms), pose de coup 1 image avant [V] |
| Sort | 0 à 20 ms | Projectile créé tout de suite, sans temps de lancer (`PlayerSimulation.cs:609-627`). Le bras n'apparaît qu'**après** le tir (`HeroMotion.cs`, `StepSpell`) | 3 petites particules (`PresentationDirector.cs:198`) |

Latence totale manette → écran : environ **40 à 70 ms** [S : poll manette, pas, V-sync]. Rien ne la mesure aujourd'hui.

## 2. Appuis trop tôt

- Chaque appui est gardé **0,12 s** (`inputBuffer`, `PlayerTuning.cs:59`, `PlayerSimulation.cs:266-269`), puis perdu sans signe.
- Une action ne démarre que si `Action == None` (`PlayerSimulation.cs:515`). Priorité : dash, puis frappe, puis sort.
- **Dasher pendant un coup : non.** Le coup dure 0,36 s ; un appui de dash n'est gardé que dans ses 0,12 dernières secondes. Avant : perdu. Pareil pour un sort pendant un coup ou un dash.
- Recharge du dash (1,2 s) ou du sort (0,7 s) : appui dans les 0,12 s avant la fin = exécuté, plus tôt = perdu, sans bruit ni image [L, tests `PlayerSimulationTests` l. 107-129].
- Le sort n'a pas d'action : on peut le lancer puis frapper ou dasher tout de suite. Une frappe appuyée pendant un dash (0,15 s) n'est gardée que si c'est dans les 0,12 dernières secondes.
- Gelé (givre) : tous les appuis et les mémoires sont effacés (`:249-250`, `:406-413`).
- Pour le kit : `ARMES.md` veut que le dash annule l'arc et recharge l'arbalète, et `KIT.md` met les sorts sur L1/R1/L2/R2. Aujourd'hui L1 = dash et R1 = sort (`PlayerInputSource.cs:70-71`), et L2/R2 ne sont pas lus [L].

## 3. Le dash

- **Vitesse** : carrée, **26,7 m/s dès le premier pas, pendant 0,15 s, 4 m** (`PlayerSimulation.cs:133`, `:280-293`). Pas d'élan ni de freinage.
- **Arrêt** : à la fin la vitesse tombe à 6 m/s dans la direction du dash, puis 0 en ~0,06 s (~0,2 m de glisse) [L]. Sur la vidéo : environ 5 images de déplacement régulier puis arrêt net en 1 à 2 images [V].
- **Invulnérable 0,12 s** sur 0,15 s : 1 à 2 pas vulnérables à la fin (`:543`). Traverse les autres joueurs (`GameplayWorld.cs:1028`). Les tirs passent à travers.
- **Direction** : le stick de déplacement, sinon le regard. Pas le stick de visée.
- **Murs** : le dash glisse le long du mur et s'arrête contre lui, sans prolonger ni rembourser (`TerrainCollision.cs`, sous-pas 0,2 m). La recharge de 1,2 s est payée quand même, **sans aucun retour** [L].
- **Bords** : le vide ne bloque pas. Après 0,1 s sans sol (coyote), le joueur tombe **au milieu du dash** (`PlayerSimulation.cs:333-337`) : franchissement de vide max ≈ 2,7 m, alors que le dash en fait 4 [L].
- Rampes : montées. Blocs de plus de 0,4 m : mur.
- Retard d'un pas : sur la vidéo, l'anneau blanc (position simulée) devance de ~0,5 m l'anneau de couleur (position affichée) pendant le dash [V]. Pas grave, mais la boîte de touche est un pas devant ce que le joueur voit.

## 4. Retours existants et manquants

Légende : oui (existe), non (absent), faible. Source : `PresentationDirector.cs:162-232`, `SfxPlayer.cs:95-104`, `FeelTuning.cs`. Vibration : **aucune ligne de code** (`grep Haptic|Rumble|SetMotorSpeeds` = 0 résultat) [L].

| Événement | Image | Caméra | Son | Vibration | Manque |
|---|---|---|---|---|---|
| Dash | 4 particules au départ (`:201`), rien le long du trajet [V] | non | oui (`dash`, 85 ms en retard avant les nouveaux sons) | non | traînée, poussière à l'arrivée, léger zoom, tout |
| Coup dans le vide | arc 3 images | non | oui (part 40 ms avant les dégâts) | non | un « raté » différent d'un « touché » |
| Touche (je frappe) | flash 0,1 s + 6 étincelles | secousse si ≥ 6 dégâts | oui | non | arrêt sur image **côté attaquant** à peine perceptible ; rien de fort pour un gros coup |
| Coup reçu | flash | idem | même son que « je touche » | non | rien ne dit « c'est moi » : pas de clignotement, de couleur, de vibration |
| Sort | 3 particules, projectile | non | oui | non | recul, lueur de départ |
| Impact de sort | 6 particules (`:204`) | non | **non** (`ProjectileImpact` absent de `SfxPlayer`) | non | son d'impact sur mur |
| Mort | flash plein de la couleur du joueur, 0,25 s, 2,2 m : **cache le corps 7 images (~230 ms)** [V] | secousse seulement si le dernier coup ≥ 6 | oui | non | ralenti, zoom, plan sur le tué |
| Chute | 10 particules au bord (`:182`) | non | **non** (la mort vient 0,7 s plus tard : chute + 5 m) | non | son à la chute, la mort sous l'arène est invisible |
| Recharge finie | non | non | non | non | **tout** : aucun événement, aucun HUD (`DashCooldownRemaining` n'est lu que par la simulation) [L] |
| Esquive (i-frames) | non | non | non | non | « raté » d'un coup annulé par le dash |

Dégâts de zone et de brûlure : ils émettent un `Hit` (`GameplayWorld.cs:769`) qui déclenche arrêt sur image, flash et son comme un vrai coup, toutes les 0,25 s. Le **propriétaire de la zone se fige aussi** (`FeelController.cs:33-34`) [L].

Valeurs : arrêt sur image 0,03 à 0,08 s (2 à 5 images à 60 Hz), le temps de simulation ne s'arrête pas : à la fin, le perso rattrape son retard en ~0,06 s, donc **il glisse de 0,4 à 0,6 m en 3 images** sur un recul de 7 à 11 m/s [L, calcul]. Secousse : 0,06 m pour 12 dégâts, 0,12 m au maximum, soit environ 2 à 5 px sur un écran 720p [S : estimé à ~40 px/m sur la vidéo du dash].

## 5. À 4 joueurs : plusieurs événements en même temps

- **Arrêts sur image** : par joueur, cumulés et plafonnés à 0,08 s (`FreezeMath.Extend`). Pas de gel global, donc rien ne s'arrête tout seul si 3 combats ont lieu. Mais chaque touche fige aussi l'attaquant [L].
- **Secousse** : une seule pour la caméra, cumulée, plafond 0,12 m, durée remise à 0,2 s à chaque coup. Dans une mêlée, elle tremble en continu, sans direction ni lien avec celui qui est touché [L].
- **Sons** : tous en 2D, sans position, pool de 8 voix, tourniquet (la plus vieille est coupée), **un seul son par type dans les 40 ms** (`SfxPlayer.cs:19,162`). Deux frappes ou deux touches presque simultanées de joueurs différents = un seul son [L].
- **Caméra de groupe** : elle cadre les vivants, 0,35 s de lissage ; les persos font ~25 à 40 px/m sur la vidéo de la rue, soit environ 50 px de haut sur 720p. À 4 sur une TV, c'est petit [V, S].
- Rien ne distingue « mon » son ou « ma » vibration des autres.

## 6. Les 8 plus gros problèmes, classés

| # | Problème | Test qui prouve qu'il est réglé |
|---|---|---|
| 1 | **Aucune vibration** : on ne sent ni coup, ni dash, ni mort. Sur canapé, c'est le retour le plus direct. | Auto : une couche `Haptics` abstraite, test qui vérifie qu'un `Hit` sur le joueur 2 envoie un moteur au pad 2 seulement, et que tout s'arrête à la fin de la manche. Playtest : « Yeux fermés, tu sais quand tu touches ? quand tu es touché ? » (4 sur 4) |
| 2 | **Aucun retour de recharge ni d'appui perdu** (dash, sort). Le joueur ne sait pas pourquoi son bouton ne répond pas. | Auto : un événement émis une seule fois au passage de `DashCooldownRemaining` à 0, idem sort. Playtest : « Tu sais quand ton dash est de retour sans regarder le HUD ? » |
| 3 | **Dash plat** : vitesse carrée, arrêt net, particules à peine visibles, aucun signe sur le trajet ni à l'arrivée. | Auto : la vitesse monte et descend sur ≥ 2 pas, la distance reste 4 m (test existant `Dash_CoversItsDistance...`). Playtest : « Le dash est-il puissant ? Vois-tu où tu atterris ? » |
| 4 | **Coup reçu = coup donné** : même son, même flash, rien ne signale « c'est moi ». Un coup de 12 et un de 30 sont presque pareils (secousse x2, 5 px). | Auto : test des valeurs mini et maxi de `HitStopMath` / `ShakeMath` (écart perceptible ≥ 2x). Playtest : « Qui vient de se faire toucher, sans regarder ses PV ? » |
| 5 | **Arrêt sur image faux** : la simulation continue, le perso saute de 0,4 à 0,6 m à la reprise ; les brûlures déclenchent aussi des arrêts, y compris chez le propriétaire de la zone. | Auto : un `Hit` de zone (direction nulle) ne déclenche ni arrêt ni secousse ; position affichée après un arrêt = position simulée à ≤ 0,2 m près après 3 images. Playtest : « Tu vois le recul ou tu vois un saut ? » |
| 6 | **Bloqué 0,36 s après un coup raté** ; le dash n'annule pas. Appuis perdus sans signe. Bloquant pour l'arc et l'arbalète. | Auto : appui de dash à 0,05 s d'un coup (décision à prendre : annulation oui/non, avec test dans les deux cas). Playtest : « Combien de fois as-tu appuyé et rien ne s'est passé ? » (noter par joueur) |
| 7 | **Mort et chute illisibles** : disque plein sur le corps ~230 ms, chute qui meurt 0,7 s plus tard hors champ, sans son. | Auto : délai `Fall` → `Death` ≤ 0,3 s ou son de chute à `Fall` ; le flash de mort reste sous 50 % d'opacité sur le corps. Playtest : « Qui est mort, et comment ? » (chute ou coup) |
| 8 | **Lisibilité à 4** : sons 2D fusionnés (40 ms), secousse globale, persos petits. | Auto : 2 `Hit` à 30 ms sur 2 cibles = 2 sons. Playtest à 4 : « Qui a frappé qui à l'instant ? » sans regarder, puis taille des persos sur TV (lisible à 3 m ?) |

À mesurer d'abord : la latence manette → écran (§1, [S]). Pas de test auto possible sans build ; à demander au lead dev (horodatage appui → pas → image, en PlayMode).

## Non vérifié

Aucun jeu lancé ; les vidéos montrent un seul joueur, **sans aucun coup reçu** (pas de preuve visuelle d'arrêt sur image, de secousse, de « touche »). Distance et taille réelles à l'écran, latence manette, ressenti des vibrations : supposés. La caméra de groupe et `CameraOrbit` (rotation entre manches) pilotent la même caméra : non testé ensemble.
