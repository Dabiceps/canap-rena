# Conversation UI : placeholder

Responsable : conversation « UI ». Dernière mise à jour : 2026-12-21.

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
