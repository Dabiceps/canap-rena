# Multi en ligne : suivi

Branche `claude/multi-v9`. Architecture : `docs/tech/MULTI.md`.

## Interface pour les écrans (contrat, passe du 25)
Tout est dans **`Code/Match/Lobby/OnlineDoor.cs`** (à copier tel quel dans ta branche pour compiler). `ui` n'a besoin d'aucun module réseau : on parle à `OnlineDoor.Current` (null = pas de jeu en ligne, cacher l'entrée). `multi` écrit la vraie classe derrière ; pour tes captures, fais une fausse classe qui étend `OnlineDoor`.

| Besoin de l'écran | Appel |
|---|---|
| Entrer dans « En ligne » (démarre Steam) | `Open()` ; faux = lire `Error` |
| Créer, amis seulement ou privé | `Create(bool amis, appareils)` |
| Rejoindre par code | `JoinByCode(texte, appareils)` |
| Parties des amis | `FriendRooms()` toutes les 3 s, puis `Join(Id, appareils)` ; griser si `SameVersion` est faux |
| Inviter | `ShowInvite()` ; faux = proposer `Code` ou `OnlineFriends()` + `Invite(Id)` |
| Liste des joueurs | `Seats` : pseudo, avatar, couleur, prêt, hôte, `LocalIndex` (-1 = ailleurs), `Waited` |
| Prêt, couleur, joueur en plus au canapé | `SetReady`, `CycleColor(LocalIndex, ±1)`, `SetDevices(appareils)` |
| Réglages (hôte seul) | `Options`, `SetOptions` |
| Lancer (hôte seul) | `Launch()`, bouton actif si `CanLaunch` |
| Quitter ou annuler, à tout moment | `Leave()` |
| Attente | `State == Entering` : « Connexion… » ; `State == Loading` : « On attend » + les places `Waited` |
| Pause | `Paused`, `PausedBy`, « Reprendre » si `CanResume` ; `PauseMenu` envoie déjà la demande |
| Erreurs | évènement `Failed(OnlineError)`, textes dans `docs/tech/MULTI_ECRANS.md` |
| Petites nouvelles | évènement `News(genre, pseudo)` |
| Invitation acceptée | évènement `Invited(id)`, puis `Join(id, appareils)` |

- Redessiner à chaque `Changed`. Aucun appel ne bloque. Tout arrive sur le fil principal. Se désabonner quand la scène se ferme : `Current` lui survit.
- **Scènes** : `multi` charge la partie au lancement, et la scène des menus au retour. Quand le menu démarre, si `Current != null && Current.State == OnlineState.Lobby`, ouvrir directement le lobby en ligne. Si la partie s'arrête sur une erreur, le menu démarre avec `State == Outside` et `Error` rempli : afficher le message.
- **Podium** : seul l'hôte ramène tout le monde (touche actuelle) ; les autres lisent « L'hôte choisit la suite ».
- En ligne : pas d'essai F6, pas de « Rejouer » local.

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
- Écrans « En ligne » branchés au vrai service (`Match/Lobby/Online/DoorService`) ; le faux ne sert qu'aux tests. Retour au lobby après une partie, erreurs, pause à distance, invitation acceptée, couleurs et carte.
- Panneau d'essai F1 (`Net/SteamPanel`) gardé : lui seul permet plusieurs joueurs sur le même PC.

- `claude/multi-v9` : remis sur `main` v8 (14 cartes, 2 choix par round, souris). Choix à la souris et au clavier 1-4 envoyés comme les autres ; F6 coupé en ligne ; couleurs du lobby en ligne reprises en partie ; graine de l'hôte pour tous.
- `OnlineDoor` et sa version Steam (`Net/Door/SteamDoor`), testées avec le faux Steam (`Tests/Net/DoorTests`). Le panneau F1 passe par elle.
- Répétitions à builds chargés : `-netBuild 5` donne 5 cartes à chacun des 3 sorts de chaque joueur (`Net/Dev/LoadedBuild`).

## En cours
- Essai par le client : deux PC, deux comptes (`docs/tech/MULTI_ESSAI_STEAM.md`). Premier contact avec le vrai Steam, et seule preuve qui manque : deux processeurs différents.

## Passe v10 (25/12)
- **Appuis simulés perdus : cause trouvée** (le « non résolu » de `ui.md`). Le paquet InputSystem 1.19.0 jette les appuis datés entre la sortie du mode édition et l'entrée en jeu, en secondes réelles ; l'horloge de `InputTestFixture` part de 0 et avance de 1/60 s par image, donc elle traverse cette fenêtre en plein test. Mesuré : 55 puis 54 appuis perdus d'affilée, dès l'entrée dans la fenêtre. D'où des échecs qui changent de test selon le démarrage. Le message Steam « vide » venait de là : le test était resté sur une autre page.
- Correctif : `Tests/PlayMode/PadTestFixture`, base de tous nos tests avec manette, clavier ou souris. **Ne plus hériter de `InputTestFixture` directement.** Les vrais appuis portent l'heure réelle : le client n'est pas touché.
- **Vrai défaut derrière la garde `this == null`** : une erreur pendant la transition laissait `ScreenCut.Busy` vrai pour toujours, donc tous les menus sourds. `ScreenCut` finit maintenant toujours ; la garde est dans `BootMenu.Go`, donc pour toutes les pages.
- Le message Steam s'affiche aussi quand on revient à « En ligne » avec une raison vide alors que Steam est fermé.
- **Entrées décidées par l'hôte** : toutes entre les pas 13 et 64 (sept parties, 50 à 150 ms par trajet), 46 par invité au plus, 0 ensuite ; le combat commence au pas 276 au plus tôt. `Heeded` vérifie ces trois choses au lieu d'un total.
- `GoingBack_WithLoadedBuilds` : enfants présents pendant 1505 pas sur 3417 et 1644 sur 4679 ; seuil relevé de 100 pas à un pas sur cinq.

## Suite
- À l'assemblage avec un seul choix par round : `OnlineTests.LoadedBuilds_AWholeMatch` exige encore deux cartes par round (fin du test, « two cards per round ») ; à retirer avec la règle, puis relancer `Tests/Net`.
- Fait sur l'assemblage v9 : `Tests/Net`, puis `NetRehearsal` à 2 (4 matchs, 21 sorts, raretés, cartes-méta) : 142 empreintes communes, 0 différente.
- Refaire le build d'essai : menu `CanapRena/Tools/Build du jeu complet (Windows)`. L'ancienne commande n'emporte pas le menu, donc pas les écrans « En ligne ».
- Écran pour jouer à plusieurs sur le même PC en ligne, puis supprimer `Net/SteamPanel`. Bots, évènements et score de la partie en ligne n'ont pas d'écran non plus.
- Notre propre numéro Steam : sans lui, une invitation acceptée jeu fermé ouvre Spacewar.
- Revenir dans une partie après une coupure.

## Pour les autres équipes
- `raretes` : rien à envoyer. La rareté du round, les cartes-méta et leurs tirages partent de `_draftSeed` (la graine de la partie, la même chez tous), et `RarityRolled` / `CardChanged` arrivent à l'écran une seule fois, quand ils sont sûrs. Un nouveau `Configure…` dans `MatchHost` est à recopier dans `Net/Play/MatchFactory` (tests).
- `builds` et `sorts-lot3` : un nouvel état dans `GameplayWorld` voyage tout seul. À éviter : tableau à plusieurs dimensions, variable statique modifiée en partie, `UnityEngine.Random`, `Time`.
- `ui` : un écran ne change jamais la partie ; dans `MatchHost`, passer par `Choose(id, genre, index)`, jamais par `_round.Choose…` directement.
