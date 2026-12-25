# Multijoueur en ligne

## Le choix

**A. Simulation identique partout, seules les commandes voyagent, avec retour en arrière (retenu).**
Chaque ordinateur joue toute la partie. Il devine la commande des autres (« ils continuent »), et quand la vraie arrive et diffère, il revient au pas concerné et rejoue jusqu'à maintenant.

**B. Un hôte qui fait foi et envoie l'état (écarté).** Plus de débit, une prédiction à écrire pour chaque sort, un avantage à l'hôte. Avec des règles qui changent toutes les semaines, chaque sort coûterait du code réseau.

| | A | B |
|---|---|---|
| Nouveau sort, carte, arme | rien à écrire | état à envoyer et prédiction à écrire |
| Ses propres gestes | 1 à 4 pas de délai, égal pour tous | immédiats, mais corrigés par l'hôte |
| Condition | même version, même calcul partout | aucune |

Mesures : voir la fin. **Ce qui n'est pas prouvé** : le même résultat sur deux processeurs différents (`Mathf.Sin/Cos/Tan`, `Quaternion.AngleAxis/Euler`, `Vector3.Angle/RotateTowards` passent par des bibliothèques natives). Le secours est en place : empreintes comparées chaque seconde, puis état complet renvoyé à celui qui diffère. Si de vrais écarts apparaissent entre deux PC, il faudra remplacer ces fonctions par les nôtres (environ 35 appels).

## Les modules

Le jeu local ne dépend d'aucun d'eux et marche sans Steam.

| Module (`Code/Net/`) | Rôle | Ne connaît pas |
|---|---|---|
| `State` | copie, remise, empreinte, envoi de n'importe quel état, par réflexion | le jeu |
| `Play` | `MatchSimulation` (un pas), `RollbackMatch` (retour en arrière), `EventGate` (chaque effet une seule fois à l'écran) | le réseau |
| `Transport` | `ITransport` : porter des paquets. Mémoire (tests), boucle locale 127.0.0.1, `BadWeather` (mauvais réseau simulé) | le lobby, le jeu |
| `Session` | `NetSession` (lobby, lancement, pause, départs), `NetMatch` (commandes, horloge, écarts) | Steam, les écrans |
| `Steam` | trouver ses amis et porter les paquets par Steam | le jeu, les écrans |
| `Door` | `SteamDoor`, derrière `OnlineDoor` (`Match/Lobby`) : tout ce que les écrans demandent et lisent | les règles |

## Ce que doit respecter une règle de jeu

1. Le hasard vient de `SimRandom` ou `DraftRandom`. Jamais `UnityEngine.Random`, `Time.*`, `DateTime`.
2. L'écran ne change jamais la partie. Un choix de joueur passe par `RoundController.Apply(id, ChoiceCommand)`. Un nouvel écran de choix ajoute une valeur à `ChoiceKind`, rien d'autre.
3. Un asset de données n'est jamais modifié pendant une partie.
4. Dans l'état : pas de tableau à plusieurs dimensions, pas de `HashSet`, des dictionnaires à clé simple, et jamais de résultat qui dépend de leur ordre.
5. Une règle réglée au lancement (`Configure…` dans `MatchHost.ConfigureDraft`) s'ajoute aussi dans `MatchFactory.Create` : c'est elle que jouent les tests. Le jeu en ligne passe par `MatchHost`.
6. Une carte, un sort ou une rareté tirés au hasard partent de la graine de la partie (`_draftSeed`, la même chez tous) : rien à envoyer. Le mode d'essai F6 est coupé en ligne.
7. Un nouveau **bouton** de `PlayerCommand` s'ajoute dans `WireInput` (un test le rappelle).

`Tests/Net/DeterminismTests` le vérifie et nomme le premier champ qui diffère.

## Une partie

1. **Lobby.** L'hôte tient la liste (ordinateurs, places, couleurs, réglages) et l'envoie entière à chaque changement. Un ordinateur peut tenir plusieurs places : 2 sur un canapé et 2 ailleurs.
2. **Lancement.** L'hôte envoie la recette (`MatchRecipe` : carte, graine, places, bots, événements, score). Chacun construit la partie, attend que ses premières images soient fluides et dit « chargé ». Quand tous le sont : départ.
3. **Jeu.** 50 pas par seconde. Chacun envoie ses commandes à l'hôte, qui fixe la commande définitive de chaque pas et la renvoie à tous. Les paquets répètent ce qui n'est pas confirmé : une perte ne se voit pas. Les bots sont dans la simulation, ils ne coûtent rien.
4. **Podium**, puis tout le monde revient ensemble au lobby.

- **Retard.** Une commande qui manque depuis 12 pas (0,24 s) est décidée par l'hôte : personne ne bloque les autres. Un ordinateur sans nouvelles s'arrête 26 pas devant ce qui est sûr (il faut couvrir l'aller-retour vers l'hôte).
- **Délai de frappe.** 1 à 4 pas selon la distance.
- **À l'écran.** Les effets passent tout de suite. Mort, chute, manche et cartes attendent d'être sûres : jamais de mort annulée.
- **Pause.** Tout le monde peut la mettre. Celui qui l'a mise, ou l'hôte, l'enlève. Elle tombe s'il part.
- **Un joueur part** (ou 5 s sans nouvelles) : son perso est retiré au même pas partout, la partie continue. S'il ne reste qu'un joueur, la règle locale s'applique.
- **L'hôte part** : le premier des autres reprend. Chacun lui donne les dernières commandes sûres, la partie continue. Au lobby, pareil. Celui qui n'entend plus personne comprend que c'est sa ligne qui est coupée et s'arrête.
- **Revenir après une coupure** : pas encore. L'envoi d'état complet existe déjà et le permettra.
- **Versions différentes** : refusées à la porte, avec un message clair.
- **Triche** : acceptée entre amis. Un tricheur peut lire toute la partie (elle est chez lui). Il ne peut pas donner de fausse vie ou de faux dégâts : seules ses commandes voyagent. L'hôte pourrait envoyer un faux état.
- **Paquets reçus** : bornés et vérifiés, seuls nos types peuvent être créés. Aucune adresse IP ne circule dans nos messages.

## Steam

Bibliothèque : Steamworks.NET 2025.165.0 (`Assets/ThirdParty/Steamworks.NET`, voir son `RESPELL.md`). Seul `Net/Steam` la connaît, et Steam ne démarre qu'à l'ouverture du jeu en ligne.

| Classe (`Net/Steam`) | Rôle |
|---|---|
| `ISteamWorld` | tout ce qu'on demande à Steam ; les tests ont un faux Steam derrière |
| `SteamWorld` | le vrai, seule classe qui appelle Steamworks.NET |
| `SteamRelay` | `ITransport` sur `SteamNetworkingMessages`, par les relais seulement : aucun joueur ne voit l'adresse IP d'un autre |
| `SteamOnline` | créer, inviter, rejoindre, quitter. Les écrans passent par `OnlineDoor` |

- **Le lobby Steam n'est qu'un panneau sur la porte** : il porte notre marque, la version, l'hôte et un secret. `NetSession` décide qui entre. Sur le numéro d'essai 480, partagé par tout le monde, seuls les lobbies d'amis qui ont notre marque sont montrés.
- **Amis seulement** (par défaut) ou **privé** (invitation ou code).
- **Le code** (8 signes, `XXXX-XXXX`) désigne l'hôte et contient un secret. Rien n'est publié. Il change quand l'hôte change.
- **`Net/SteamPanel`** : panneau d'essai sur F1. Il ne parle qu'à `OnlineDoor`. Gardé pour une seule chose que les écrans ne font pas : choisir plusieurs joueurs sur le même PC.
- **Écrans** : `BootMenu.Online` lit `IOnlineService`, dont la vraie version est `Match/Lobby/Online/DoorService` (traduit `OnlineDoor`). `FakeOnlineService` ne sert qu'aux tests. En partie, `OnlineMatchLine` dit qui on attend, qui part et qui décide au podium ; `PauseMenu` s'ouvre aussi chez les autres. Panneau F1 : Marche à suivre : `MULTI_ESSAI_STEAM.md`.

## Mesures

Prises le 24 décembre 2026, dans l'éditeur (Mono), sur le PC du client. Budget d'une image à 60 par seconde : 16,7 ms.

| | Moyenne | 99 % sous |
|---|---|---|
| Un pas de simulation | 0,02 ms | 0,08 ms |
| Copie de l'état (97 Ko, 1 980 objets) | 0,25 ms | 0,32 ms |
| Remise d'une copie | 0,13 ms | 0,18 ms |
| Empreinte | 0,24 ms | 0,33 ms |
| Retour de 8 pas, copies comprises | 2,3 ms | 3,0 ms |
| État complet envoyé | 13 Ko au plus | |

**Preuve.** 8 parties complètes sur 6 cartes, 41 428 pas, avec les 13 sorts, les 7 armes, 67 cartes, les votes, la mort subite et les 6 événements de carte : empreinte identique à chaque pas entre deux mondes, puis entre deux processus. 5 062 retours en arrière de 8 pas n'ont rien changé à la partie.

**Parties en ligne simulées** (du lobby au podium et retour, temps virtuel, délai d'un aller) :

| Partie | Délai de frappe | Retour moyen / au plus | Commandes décidées d'office | Débit de l'hôte |
|---|---|---|---|---|
| 2 ordinateurs, 50 ms, 2 % de pertes | 2 pas | 3,5 / 6 pas | 0 | 7 Ko/s |
| 2 au canapé + 2, 50 ms, 3 % | 2 pas | 5 / 10 pas | 0 | 20 Ko/s |
| 4 ordinateurs, 100 ms, 3 % | 3 pas | 10 / 16 pas | 0,1 % | 49 Ko/s |
| 4 ordinateurs, 150 ms, 5 % | 4 pas | 15 / 21 pas | 0,5 % | 78 Ko/s |

À 150 ms l'aller entre chacun et l'hôte, deux invités ont 0,3 s entre eux : on joue, mais les adversaires sautent parfois.

**Vrais exemplaires du jeu** (un par processus, vraie scène, sur le même PC, joués par des bots, du lobby au podium et retour, pause comprise) :

| Partie | Pas | Empreintes communes | Différences | États renvoyés |
|---|---|---|---|---|
| 2 ordinateurs, 50 ms, 2 % de pertes | 814 | 19 | 0 | 0 |
| 2 au canapé + 1 + un bot, 150 ms, 5 % | 6 268 | 128 | 0 | 0 |
| 2 au canapé + 2, 150 ms, 5 % | 2 107 | 44 | 0 | 0 |
| 4 ordinateurs, 100 ms, 3 % | 8 378 | 170 | 0 | 0 |

99 % des images sous 15 ms avec neuf exemplaires lancés en même temps. Les commandes décidées d'office se concentrent dans la première seconde et au podium, quand un exemplaire charge.

### Avec les builds (v8, 25 décembre 2026)

5 cartes sur chacun des 3 sorts de chaque joueur dès le départ, puis 2 cartes par round. Même PC, occupé en même temps par les Unity d'autres équipes : les durées sont des plafonds, pas des records.

| Vrais exemplaires, délai d'un aller | Pas | Empreintes communes | Différences | Retour au plus | Débit de l'hôte | 99 % des images sous |
|---|---|---|---|---|---|---|
| 2, 50 ms, 2 % de pertes | 1 874 | 40 | 0 | 8 pas | 4 Ko/s | 13 ms |
| 4, 100 ms, 3 % | 7 439 | 151 | 0 | 22 pas | 27 Ko/s | 33 ms |
| 4, 150 ms, 5 % | 3 847 | 79 | 0 | 25 pas | 51 Ko/s | 32 ms |
| 3, un invité coupé net | 3 001 | 62 | 0 | 18 pas | 4 Ko/s | 10 ms |
| 3, l'hôte coupé net (pendant sa pause) | 3 238 | 413 | 0 | 19 pas | 5 Ko/s | 12 ms |

Aucun état renvoyé, aucune exception. À 4 exemplaires sur le même PC chargé, les images passent au-dessus de 16,7 ms : à remesurer sur deux PC.

Dans l'éditeur, PC chargé : état de 112 Ko, un pas 0,14 ms, copie 0,87 ms, retour de 8 pas 8,3 ms en moyenne (15 ms pour 99 %). Déterminisme : 8 parties, 53 768 pas, 13 sorts, 7 armes, 84 cartes, sans écart ; 2 473 retours en arrière avec 6 cartes par sort, 41 projectiles au plus, sans écart.

## Essayer sans Steam

Plusieurs exemplaires du jeu sur le même PC, joués par des bots à travers le réseau. Options dans `Code/Net/Dev/NetRehearsal.cs` : `-netHost 47001 -netComputers 2 -netBad 50,0.02 -netReport hote.txt` pour l'un, `-netJoin 47001` pour l'autre. `-netBuild 5` pour des builds chargés (le même nombre partout).
