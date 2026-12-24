# Multi en ligne : suivi

Branche `claude/multi-steam-6026b5`. Architecture : `docs/tech/MULTI.md`.

## Fait
- État : copie, remise, empreinte, envoi (`Net/State`).
- Partie rejouable et retour en arrière (`Net/Play`).
- Transports mémoire et boucle locale, mauvais réseau simulé (`Net/Transport`).
- Session : lobby, lancement, pause, départs, changement d'hôte (`Net/Session`).

## En cours
- Preuve du déterminisme et parties en ligne simulées (`Tests/Net`).

## Suite
- Brancher au vrai jeu, essais entre vrais processus.
- Écrans « En ligne » : proposition d'abord.
- Steam : attend l'accord pour Steamworks.NET.

## Pour les autres équipes
- `claude/roguelite` : la graine et la loi de la partie devront entrer dans `MatchRecipe` ; l'arrêt `GameplayWorldHost.Hold` devra être décidé dans la simulation ; les métamorphoses codées sont à déclarer avec `StateCatalog.AddShared`.
- `claude/couleurs-lobby` : les couleurs du lobby en ligne sont dans `Seat.Color`.
