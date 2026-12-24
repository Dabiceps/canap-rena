# Multi en ligne : suivi

Branche `claude/multi-steam-6026b5`. Architecture : `docs/tech/MULTI.md`.

## Fait
- État : copie, remise, empreinte, envoi (`Net/State`).
- Partie rejouable et retour en arrière (`Net/Play`).
- Transports mémoire et boucle locale, mauvais réseau simulé (`Net/Transport`).
- Session : lobby, lancement, pause, départs, changement d'hôte (`Net/Session`).

- Déterminisme prouvé sur ce PC : deux mondes, deux processus (`Tests/Net/DeterminismTests`).
- Parties en ligne simulées à 2, 3 et 4 : choix, vote, pause, départs, hôte qui part (`Tests/Net/OnlineTests`).
- Branché au vrai jeu (`Net/Game/OnlineGame`), essayé entre 2, 3 et 4 vrais exemplaires (`Net/Dev/NetRehearsal`).
- Jeu local contrôlé après branchement : 32 tests PlayMode, du titre au podium.
- Écrans « En ligne » : proposition dans `docs/tech/MULTI_ECRANS.md`.
- Steam (`Net/Steam`) : lobby amis ou privé, invitation, liste d'amis, code, pseudos, avatars, relais sans IP. Testé avec un faux Steam seulement (`Tests/Net/SteamTests`).
- Panneau d'essai F1 (`Net/SteamPanel`), à supprimer quand les vrais écrans existeront.

## En cours
- Essai par le client : deux PC, deux comptes (`docs/tech/MULTI_ESSAI_STEAM.md`). Premier contact avec le vrai Steam, et seule preuve qui manque : deux processeurs différents.

## Suite
- Valider la proposition d'écrans (`docs/tech/MULTI_ECRANS.md`), puis les coder sur `SteamOnline`.
- Notre propre numéro Steam : sans lui, une invitation acceptée jeu fermé ouvre Spacewar.
- Revenir dans une partie après une coupure.

## Pour les autres équipes
- `claude/roguelite` : la graine et la loi de la partie devront entrer dans `MatchRecipe` ; l'arrêt `GameplayWorldHost.Hold` devra être décidé dans la simulation ; les métamorphoses codées sont à déclarer avec `StateCatalog.AddShared`.
- `claude/couleurs-lobby` : les couleurs du lobby en ligne sont dans `Seat.Color`.
