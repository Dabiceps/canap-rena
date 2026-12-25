# Conversation UI : placeholder

Responsable : conversation « UI ». Dernière mise à jour : 2026-12-21.

## La lame : lots 1 et 2 (2026-12-22, branche `claude/menus-reste`)
Le client a choisi La lame (`coordination/sessions/da-ui.md`). Fait, en uGUI par code, sans image importée :
- **Socle** : `UiStyle` (palette nuit/acier/encre/os, durées 0,23 / 0,14 / 0,13 / 0,42 s, deux « graisses » qui pointent encore la même police), `UiShapes.cs` (lame, garde, touches, formes PS dessinées en code, mis en cache), `ScreenCut.cs` (la lame qui coupe l'écran, 0,23 s ; les menus ne lisent rien pendant ; `ScreenCut.Skip` pour les tests), `HintBar.cs` (touches PS, Xbox ou clavier selon le dernier appareil touché).
- **Titre** : le logo « la coupe » (`LogoAnim.cs`, contours de `docs/art/ui/logo-anim.js` dans `LogoPaths.cs`) arrive, est coupé, les moitiés s'écartent et la moitié basse prend la couleur d'un élément (un nouvel élément toutes les 3 s), puis monte à sa place en 0,42 s. Une fois par lancement ; après un match on revient direct au menu.
- **Menu, lobby, réglages, options, pause** : la lame de sélection se dessine de gauche à droite sous la ligne visée, la garde (couleur du joueur 1) dépasse à gauche, la validation décale la ligne de 34 px (0,14 s). Options : volume, tremblement, rotation, **flashs réduits**, plein écran, **vibrations par joueur** (page dédiée, 4 lignes, pas de 25 %).
- **Hors maquette** : le lobby n'a pas l'état « pas prêt » (rejoindre = prêt, Start continue) ; pas d'images de héros ni de carte (on n'en a pas dans Unity) ; la garde est toujours Rouge (on ne sait pas qui a ouvert le menu) ; pas de flammes ni d'étincelles sur le logo (VFX au polish) ; Alegreya Sans non installée, police inchangée.
- **Pas encore fait** : lots 3 et 4 (armes, sorts, cartes, « Sur quoi ? », HUD de combat, score, podium, vote). L'écran de fin de match (`MatchEndMenu`) a la lame mais garde le panneau provisoire de `MatchHud` au-dessus.
- **Tests** : voir le rapport au superviseur. Captures : `docs/ux/captures/lame/`.

## Menus et icônes (2026-12-21, branche `claude/menus-reste`)
Base : `claude/base-reste` (contrat `MatchSettings`, champs non modifiés). Placeholders neutres ; pas de push ni de fusion.

- **Parcours** depuis `Boot` : titre « Respell » -> lobby -> réglages -> match (`Dev/IlotTest`) -> podium (rejouer, changer de carte, titre). Les scènes de dev démarrent comme avant. Code : `Code/Match/Lobby/` (`BootMenu`, `MatchSetup`, `MenuSession`, `PauseMenu`, `MatchEndMenu`, `OptionsMenu`, `MenuInput`), `Code/UI/MenuPanel.cs`, `Code/Core/GameOptions.cs`.
- **Icônes** : `Code/UI/AugmentationIcons.cs`, une forme par famille et un détail par carte. Une carte sans dessin garde la forme de sa famille ; pour lui en donner un, ajouter une entrée dans `Badges`.
- **HUD** : fond sombre sous les scores et le titre du round.
- **Hors périmètre, touché** : `CameraShaker` et `CameraOrbit` (lecture des options), `Editor/ProjectSetup` et `EditorBuildSettings` (`IlotTest` dans les scènes du build).
- **Bug corrigé** : « A : rejouer » ne marchait jamais en fin de match (`PhaseTime` reste à 0 en `MatchEnd`) ; `MatchHost` a son propre chrono.
- **Pas fait ou pas vérifié** : `MatchHost` ne lit pas encore carte, bots, événements ni score (sessions gameplay et carte), donc 1 humain + bots non jouable ; couleurs fixées par emplacement ; pas de souris ; dossier `Resources/Maps` vide sur cette branche (« au hasard » invisible) ; plein écran et volume non vérifiés dans un build ; pas testé avec de vraies manettes.

La suite de ce fichier décrit la passe précédente (UI en jeu).

## État
UI placeholder en jeu avec les dispositions retenues par le client. **À regarder** : `docs/ux/captures/placeholder/` (lobby-4j, hud-4j, vote-4j, choix-4j, choix-2j). Branche `claude/ui-placeholder-4986de`, pas de push ni de fusion.

- Style : tout dans `game/Assets/_Project/Code/UI/UiStyle.cs` (couleurs, tailles, police, sprites, tailles de l'anneau et de la barre). Gris et couleurs des joueurs, sans doré (le cadre « Or » est un blanc), police Legacy en gras, corps de texte >= 24 px à 1080p. Reskin plus tard = ce seul fichier.
- HUD : anneau au sol (arc = PV) et barre au-dessus du perso (`PlayerMarkers.cs`), en haut seulement le round et les scores. Plus de ligne d'augmentations en bas : elle est dans l'en-tête du quart pendant le choix.
- Choix : 4 quarts d'écran (2 joueurs : deux demi-zones côte à côte, 3 : trois quarts). Cartes centrées (3 par round, 4e en bonus). `MatchHud.SetDraftViewer(id)` : n'affiche que le quart d'un joueur (pour le réseau plus tard, rien de codé côté réseau).
- Vote : 4 cartes au centre, curseurs par joueur. Lobby : 4 emplacements en bas.
- Gardé : raretés, reroll, niveaux, malus, podium, navigation multi-manettes (MatchHost inchangé), 2 à 4 joueurs.

## Choix de carte : états (voulu)
Même aspect pour tous les joueurs : cadre blanc = carte visée ou choisie, fond plus clair = choisie, les autres cartes du joueur sont assombries. Aucune taille ne change.

## Corrections de la revue
- Bug du jeu : sur l'îlot (`spawnSlots = {0, 2}`) le joueur 3 partageait la place du joueur 2. `MatchHost.AssignSpawnSlots` : place configurée si libre, sinon première place libre ; test `SpawnSlotTests` (2 joueurs : 0 et 2 ; 3 et 4 : toutes différentes). Scène non modifiée.
- Bandeau (« Bonus : relance offerte ! ») : bande libre en haut de l'écran, plus sur les cartes.

## Tests (sur le code final)
EditMode 443/443. PlayMode 6/6 (un premier passage avait fait échouer 2 tests de lobby, deux fois verts au passage suivant : à surveiller, non reproduit) : les 4 d'avant + `UiPlaceholderCaptureTests` (4 joueurs : lobby, HUD, vote, choix ; 2 joueurs : choix). Captures : `UI_CAPTURE=<dossier>` avant de lancer le PlayMode. Piège : `WaitForEndOfFrame` ne tire pas en batch, la capture rend la caméra dans une texture.

## Reste / limites
- Captures prises sur l'îlot de test avec des cubes ; le vote est déclenché à la main dans le test (pas un vrai round avec couronne).
- Police et sprites : placeholders, à reprendre après la DA des persos.

## La lame : corrections après contrôle (2026-12-22)
- Mots collés et bords baveux : défaut de la **capture** (canvas calculé pour la petite fenêtre batch, puis agrandi). Les captures sont maintenant rendues à l'échelle 1:1 et les textes régénérés ; espaces et bords sont corrects. Rien à corriger dans le jeu, `Text` reste, TextMeshPro n'est pas dans le projet.
- Moitié droite : panneau nuit incliné sur une image fixe de map (`MapBackdrop`, `Resources/MapShots/<ID>.jpg`, 960 x 540, prises dans le jeu sans perso ni HUD, chargées une fois). Titre et options : la rue. Réglages : la map choisie, `NEUTRAL.jpg` pour « Au hasard » (et pour L'Îlot, map grise de test, sans image). Pause : la partie en cours derrière. Reprendre les images : `MAP_SHOTS=<dossier>` + test `MapShots_ForTheMenus`.
- Lobby (jeu et menu) : fond nuit. Bots : 1 par défaut pour un joueur seul (déjà en place).
- Touches : `touches-ps.png`, `touches-clavier.png`, `options-ps.png` (test `Hints_FollowTheDevice`). Planche : `docs/ux/captures/lame/planche.html`.

## La lame : lots 3 et 4 (2026-12-22)
- **Lot 3, les choix** (`MatchHud.Draft.cs`, `KeyCaps.cs`) : arme, sort, cartes = 4 quarts d'écran, une manette chacun, cartes « lame debout » (garde en couleur du joueur sous la carte visée ou choisie). Chacun avance à son rythme : arme → sort se suit tout seul pour un joueur, sans attendre les autres. « Sur quoi ? » : la carte fantôme + 7 places (Frappe, Dash, Parade, L2, R2, L1, R1), on appuie directement sur le bouton de l'action (touches du type de manette du joueur : PS, Xbox, clavier). Place pleine : grisée « plein ». Refus : la raison s'affiche 3,5 s (`refusalNote` de la carte). Retour : Triangle, ou Rond quand la carte n'a pas de parade (KIT §9).
- **Lot 4, le match** : combat = barre de PV en lame au-dessus du perso, 4 encoches de recharge (L2, L1, R1, R2), un chrono en haut au centre ; l'icône d'un sort n'apparaît que 0,6 s, quand on l'appuie pendant sa recharge. Plus de score, de couronne ni de malus à l'écran en combat. Entre les rounds : écran nuit « X gagne le round » + lames classées (longueur = rounds gagnés). Vote : écran nuit, 4 cartes au centre (la carte de La lame), languette numérotée par votant. Podium : écran nuit, titre « X est le meilleur. », lames classées, une grande lame à droite (pas de photo, pas de map). Aucun nouvel écran n'utilise `MapBackdrop`.
- Ajout gameplay minimal (affichage seul) : `PlayerSimulation.SpellCooldownTotal(slot)`, `RefusedCount`, `LastRefused`.
- Test de bout en bout : `LamePathTests` (4 manettes : arme, sort, combat avec sort refusé, score, carte, « Sur quoi ? » avec refus, vote à 4 manettes, podium). Captures 1:1 dans `docs/ux/captures/lame/` (`arme, sort, combat, score, cartes, sur-quoi, sur-quoi-refus, vote, podium`).
- Simplifié : pictogrammes d'armes dessinés en code (le disque aussi), rareté en pastilles, pas de visée au stick dans « Sur quoi ? », anneau au sol gardé (choix du client), pas de couronne en combat (visible dans le vote seulement).

## Appui simulé perdu dans les tests d'entrée (diagnostic, non résolu)
- Symptôme : `MenuFlowTests.Hints_FollowTheDevice` (« Expected Title / was Intro ») échoue environ 1 fois sur 2 au premier lancement à froid (après changement de branche), même sur c1cead8 : ce n'est pas une régression du lot 4. `LamePathTests` a aussi échoué 1 fois sur 4 (« player 2 took a weapon… Expected Spell / was Weapon »), même schéma `Press / yield return null / Release`.
- Traces : dans l'échec, `BootMenu.Update` tourne une fois entre l'appui et la reprise du test, mais `buttonSouth.isPressed` est faux ; après `Press()`, `isPressed` est faux aussi dans les runs verts (l'événement n'est appliqué qu'à la mise à jour suivante). Attendre `isPressed` pendant 120 images ne suffit pas à froid : l'appui n'arrive jamais dans l'état du pad.
- Éliminé : images longues de 0 à 900 ms (24 rechargements, 0 échec) ; 300 appuis simulés sur un composant simple (0 perdu) ; focus (`isFocused` faux partout, pad actif, `IgnoreFocus` sans effet) ; répétition de l'appui (refusée). Type de mise à jour qui a pris l'événement : inconnu.
- Le jeu : `BriefPressTests` (permanent) prouve qu'un appui et un relâchement traités par la même mise à jour sont lus une fois par `MenuInput` et par `PlayerInputSource` (frappe, dash). Cela ne prouve pas que le jeu ne perd jamais un appui quand le pad ne reçoit pas l'événement.

## Le sol : fond commun des menus (choix du client, 2026-12-22)
- Code : `MenuFloor` (traits du sol et anneaux, dessinés en code, en cache), `MenuDecor` (sol + anneaux + persos, premier enfant de chaque page), `SeatStage` (caméra orthographique dédiée à 30°, texture transparente 1920 x 1080, allumée seulement quand un perso est montré), `SeatLook` (modèle + couleur + skin, skin non utilisé), `MenuPuppets` (dit à `SeatStage` comment construire le héros : `HeroBody.CreatePuppet`, pose de garde, sans arme). Le modèle du héros se remplace en changeant `SeatLook.HeroModel` ou la fabrique.
- Écrans : titre (4 anneaux, couleur du joueur dès qu'une manette est branchée), lobby (héros en pied, « Prêt » centré, deux lignes vides sous le nom : `LobbyScreen.SetDetails`), réglages (joueurs présents en petit, pas de bots), options, pause (traits sur la plaque nuit, effacés avant son bord).
- Retiré : `MapBackdrop`, `Resources/MapShots`, `MapShots_ForTheMenus`.
- Mesure : 120 images du lobby à 4 héros en batchmode, côté CPU : 2,3 à 4,1 ms par image, un à-coup de 80 à 150 ms à l'apparition des persos. Pas de mesure GPU ni de vsync.

## Le sol, suite (2026-12-22) : héros préchargés, logo puis menu, test de l'arc
- `SeatStage.Warm()` (appelée à l'intro, pendant le logo) charge le héros et le dessine 2 images dans la texture, sans l'afficher. Premier héros du lobby : pire image 99,7 ms avant, 27 à 50 ms après (batchmode).
- Titre : les lignes du menu apparaissent quand le logo est arrivé (`MenuPanel.OpenDelay`, une fois) ; un appui pendant la montée agit tout de suite. Test : `Title_PressDuringTheLogoClimb_IsNotLost_AndRowsComeAfterIt`.
- Les héros du lobby de `MatchHost` sont détruits au lancement du match ; `Kit_EachWeapon` vérifie 0 héros de menu.
- `Kit_EachWeapon` : message distinct pour « l'appui n'est pas arrivé », « le relâchement n'est pas arrivé » et « l'arc est parti sans flèche ».
- `MenuFlowTests.Tap` tient l'appui 3 images (un appui d'une image est parfois perdu au démarrage à froid, voir plus haut) ; `BriefPressTests` couvre l'appui bref.

## Couleur au choix au lobby (2026-12-23, branche claude/couleurs-lobby)
- `PlayerPalette` (Core) : 8 couleurs, 4 d'origine inchangées par défaut + Violet B05CE0, Rose FF8AB8, Turquoise 1EC8D8, Blanc F2F2F2 (écart de couleur « redmean » vérifié par test, pas d'or). `Get(id)` / `Name(id)` gardent leurs signatures : derrière, une table place → couleur publiée par `PlayerPalette.Apply` (`Version` monte à chaque changement).
- Le choix vit dans `LobbyRoster` (logique pure, testée) : `CycleColor`, `SetColor`, `ColorOf`, `ColorsOfSlots` ; la couleur suit le joueur quand les places se décalent, se libère au départ, les bots (places libres) prennent des couleurs que personne n'a. `MenuSession.CopyTo` la fait voyager vers le match, `MenuSession.Clear` remet les défauts.
- Caches de matériaux (`HeroBody`, `PlayerLook`, `WeaponModels`) : clés par indice de couleur, plus par id de joueur. `PresentationDirector` garde son cache par instance de scène (neuf à chaque match).
- Lobby : gauche / droite (croix, stick une fois par poussée, flèches ou A / D), deux flèches discrètes autour du grand nom (le nom reste centré), pas de seconde ligne (Detail1 et Detail2 restent vides, réservées). Le lobby de dev de `MatchHost` n'a pas le choix, il applique seulement ce qui vient des menus.
- Sorts : aucun code de sort ne lit `PlayerPalette` (vérifié par grep), rien à changer.
- Anneau sous les pieds en match : `PresentationDirector` le posait avant que les couleurs soient finales (agents déjà là au premier Tick) ; il suit maintenant `PlayerPalette.Version` et recolore les anneaux. Trouvé par la capture du combat sur la Rue, plus par un test : `Colors_…` vérifie maintenant l'anneau.
- Pages de vibrations (`OptionsMenu.OpenRumble`) : les noms sont lus à l'ouverture, donc ils suivent déjà la couleur choisie quand on les ouvre depuis la pause d'un match ; depuis le titre il n'y a pas de joueur, ce sont les défauts.

## Souris dans tous les menus (2026-12-24, branche claude/couleurs-lobby)
- Demande du client : « navigable à la souris, là il l'est qu'au clavier ». Titre, réglages, lobby, options (curseurs et bascules), pause, cartes, « Sur quoi ? », vote, podium : tous.
- **Une seule couche d'entrée.** `MenuPointer` (Match/Lobby) lit la souris une fois par image pour tous les écrans ; `MenuInput.Drive(panel)` la traduit en mêmes actions que clavier et manette (survol = la sélection existante, clic = Valider, clic droit = Retour, molette = défilement d'une page trop haute, curseur glissé). Le futur menu « En ligne » n'a qu'à appeler `Read()` puis `Drive(panel)`.
- **Règles.** La souris ne prend la main que si elle BOUGNE (6 px cumulés) ou clique : une souris posée ne vole jamais la sélection à une manette. Une touche ou une manette reprend la main et cache le curseur. Après l'ouverture d'un écran, 0,25 s sans lecture de clic. Pas de son en boucle : la sélection change seulement d'une ligne à l'autre, avec 10 px de tolérance au bord.
- **Souris et combat.** `MouseGate` (Core) : un clic pris par un menu est retiré du combat (le coup déjà mémorisé, puis le bouton tenu jusqu'au relâchement). Un clic sur une carte ne devient jamais un coup au round suivant ; un coup qui ouvre le tirage ne choisit pas de carte.
- **Plusieurs joueurs.** La souris est celle du joueur clavier : elle rejoint avec le clavier, change la couleur de SA place, choisit les cartes de SON quart (`MatchHost.Mouse.cs`), vote pour lui. Jamais pour une manette.
- **Barre d'aide.** `InputFamily.Mouse` : « Clic : Valider », « Clic droit : Retour ». Le « Relancer » et le « Retour » de la barre d'un quart se cliquent.
- **Cibles.** Calculées depuis les rectangles réels (`UiPointer`), donc justes à toute résolution : la lame, la garde à gauche, une marge à droite, sans trou entre deux lignes. Page plus haute que la fenêtre (fenêtre large) : elle défile, la ligne choisie reste visible, la barre d'aide suit le bas.
- Nouveaux fichiers : `Core/MouseGate`, `UI/UiPointer`, `UI/MenuPanel.Pointer`, `UI/LobbyScreen.Pointer`, `UI/MatchHud.Pointer`, `Match/Lobby/MenuPointer`, `MenuInput.Pointer`, `BootMenu.Mouse`, `Match/MatchHost.Mouse`. Dans `MatchHost.cs`, 3 lignes en tout.
- Tests : `MenuMouseTests` (marche des pages jusqu'au lancement ; tirage, pause et retour au titre ; manette + souris posée ; canapé 2 joueurs ; cibles à 7 tailles de fenêtre). Piège connu : un appui simulé est parfois perdu à froid (voir plus haut), les clics qui changent d'état sont donc réessayés (`ClickUntil`).

## Raretés, écran Tab, écrans en ligne (2026-12-25, branche claude/ui-raretes)
- **Raretés (UI/RarityStyle, RarityFeed).** Griffonnée / Gravée / Interdite = `RAR_SILVER` / `RAR_GOLD` / `RAR_PRISMATIC` (ids inchangés). Le rang se lit à la forme du bord : trait fin tremblé (graphite 6E7683), double trait droit avec un clou à chaque coin (cuivre sombre 8C5A2B), bande épaisse noire à dents de scie vers l'intérieur (noir 0E0C18, dents gris-lilas 8E86A0). Plus : le mot du rang et 1 à 3 pastilles sur la carte. Aucune des couleurs n'est une couleur de joueur (écart Lab >= 30, test `RankColours_AreNotPlayerColours`), aucune n'est dorée.
- **Annonce du rang.** Une fois par round, 1,9 s, en haut de chaque quart (« Rareté : Gravée »), sans rien bloquer : le choix est ouvert dès la première image. Le rang vient de `RarityFeed.RoundRank` quand la règle le donne, sinon de la carte la plus haute proposée.
- **Cartes-méta (ce que `map-rue` / `gameplay` doivent appeler).** `RarityFeed.Clear()` à l'ouverture d'un tirage, puis `RarityFeed.Report(new MetaChange(joueur, idCarte, rang 1..3, donnée?, idSortOuNull, carrier))` pour chaque carte donnée (`Gained = true`) ou effacée (`false`). L'écran les liste dans le quart du joueur, une ligne chacune : « + [bord] Fourche sur Boule de feu », « − … ». `raretes.md` n'existait pas encore dans le worktree `map-rue-bd6357` à 00:15 : le contrat est donc écrit côté UI, à brancher.
- **Écran Tab (`MatchHud.Overview`).** Tab maintenu, ou Vue / Select d'une manette : 1 à 4 colonnes, par joueur le score, l'arme, les 3 sorts avec leurs cartes, Dash, Parade, « Pour toi » ; cartes en puces à deux par ligne, bord de rang sur chaque puce, ×N pour le niveau. Rien n'est mis en pause, rien ne dépend du réseau : il lit les `PlayerSimulation` du `MatchHud`, local comme en ligne. `UI` référence maintenant `Unity.InputSystem` pour lire la touche.
- **Écrans en ligne (`Match/Lobby/BootMenu.Online.cs`, `Online/`).** Titre : Jouer · En ligne · Options · Quitter. Pages : En ligne, Rejoindre avec un code (clavier, Ctrl+V, ligne « Coller le code » à la souris, manette : A pour écrire, haut / bas change le signe, gauche / droite avance), Parties de mes amis, Lobby (pseudos, « Prêt », code, Amis seulement / Privé, boutons à la souris), Attente (« On attend Zoé… »), Connexion perdue. Messages = ceux de `MULTI_ECRANS.md`.
- **Interface à brancher pour `multi`.** `IOnlineService` (Match/Lobby/Online) : `SteamOpen`, `Phase`, `Problem`, `Code`, `FriendsOnly`, `IsHost`, `AllReady`, `Notice`, `WaitingFor`, `Seat(i)`, `FriendGames()`, `Create`, `JoinByCode`, `Join`, `SetFriendsOnly`, `SetReady`, `Invite`, `Start`, `Leave`, `Tick`. Aujourd'hui `OnlineServices.Current` est un `FakeOnlineService` (Zoé s'assoit après 1,2 s, codes d'essai `FFFF-FFFF` plein, `VVVV-VVVV` autre version, `NNNN-NNNN` sans réponse, `TTTT-TTTT` partie commencée). Pour brancher le vrai : un adaptateur autour de `SteamOnline` / `NetSession` et `OnlineServices.Current = adaptateur` au démarrage ; aucun écran à toucher. Le lancement du match en ligne depuis la phase `Playing` reste à `multi`.
- Tests : `RaretesUiTests` (rangs, formes, couleurs, flux de service, Tab 4 joueurs 15 cartes, pages en ligne à la manette, Steam fermé). Captures : `docs/ux/captures/raretes/`.
