# Conversation UI : placeholder

Responsable : conversation « UI ». Dernière mise à jour : 2026-12-19.

## État
UI placeholder en jeu avec les dispositions retenues par le client. **À regarder** : `docs/ux/captures/placeholder/` (lobby-4j, hud-4j, vote-4j, choix-4j, choix-2j). Branche `claude/ui-placeholder-4986de`, pas de push ni de fusion.

- Style : tout dans `game/Assets/_Project/Code/UI/UiStyle.cs` (couleurs, tailles, police, sprites, tailles de l'anneau et de la barre). Gris et couleurs des joueurs, sans doré (le cadre « Or » est un blanc), police Legacy en gras, corps de texte >= 24 px à 1080p. Reskin plus tard = ce seul fichier.
- HUD : anneau au sol (arc = PV) et barre au-dessus du perso (`PlayerMarkers.cs`), en haut seulement le round et les scores. Plus de ligne d'augmentations en bas : elle est dans l'en-tête du quart pendant le choix.
- Choix : 4 quarts d'écran (2 joueurs : deux demi-zones côte à côte, 3 : trois quarts). Cartes centrées (3 par round, 4e en bonus). `MatchHud.SetDraftViewer(id)` : n'affiche que le quart d'un joueur (pour le réseau plus tard, rien de codé côté réseau).
- Vote : 4 cartes au centre, curseurs par joueur. Lobby : 4 emplacements en bas.
- Gardé : raretés, reroll, niveaux, malus, podium, navigation multi-manettes (MatchHost inchangé), 2 à 4 joueurs.

## Tests
EditMode 439/439 (xml lu). PlayMode 6/6 : les 4 d'avant + `UiPlaceholderCaptureTests` (4 joueurs : lobby, HUD, vote, choix ; 2 joueurs : choix). Captures : `UI_CAPTURE=<dossier>` avant de lancer le PlayMode. Piège : `WaitForEndOfFrame` ne tire pas en batch, la capture rend la caméra dans une texture.

## Reste / limites
- Captures prises sur l'îlot de test avec des cubes ; le vote est déclenché à la main dans le test (pas un vrai round avec couronne).
- Le texte du banner (« Bonus : relance offerte ») passe au-dessus des quarts : à décaler à la passe DA.
- Police et sprites : placeholders, à reprendre après la DA des persos.
