# Rapport QA J1 Passe 5

Remplace RAPPORT_J1_P4 (qui n'avait rien pu constater).

## Conditions
- Commit 79c0ae7, build `game/Builds/J1_P5/CanapRena.exe` (D3D12), 1 seul lancement.
- Commande : `node tools/capture.mjs --exe game/Builds/J1_P5/CanapRena.exe --duration 120 --every 5` (mute, demo, capture moteur).
- Durée 120 s, sortie propre (le jeu s'est fermé seul, `tasklist` : aucun CanapRena.exe après).
- Preuves : `docs/qa/captures/2026-12-14-03-28-22/` (events.log, contact.png, 24 PNG). La planche est lue en entier (3x3 = shots 1, 4, 7, 10, 13, 16, 19, 22, 24).
- Le mode démo prouve que la boucle tourne. Il ne prouve rien sur le fun ni le feel : personne n'est aux commandes.

## Verdict
La boucle round, tirage, round tourne : OUI (7 rounds, match fini 5-2 à t=65 s). Le contenu de ces rounds est faussé par le script démo (voir plus bas).

## Question du boss : rounds 3 à 7 finis 0,4 à 1,5 s après Active, joueur 1 hors map

Verdict : (a) le script démo, très probablement. Ce n'est pas un bug de simulation.
Établi par le journal, la planche et la lecture du code. Pas prouvé par un essai instrumenté (un seul lancement).

Faits du journal :
- Rounds 1 et 2 : 12,2 s et 8,2 s, vrais combats (hp 7 contre 61 au tir 3, 49 contre 55 au tir 6). Rounds 3 à 6 : 0,4 / 1,4 / 1,0 / 1,0 s. Round 7 : 1,0 s.
- À chaque round court, p1 est à `hp=100` (jamais touché) et hors map : `(6.7,-3.3)` t=45, `(-3.9,7.3)` t=60, `(-1.3,4.7)` t=65, puis figé en `(-4.0,7.4)` jusqu'à t=120. La map ILOT fait 14x14 (0 à 14), spawn p1 = (2.5, 2.5).
- Planche, cases 5 et 6 (shots 13 et 16) : le cube rouge est dans le vide à gauche de l'îlot, le bleu est vivant au spawn haut.
- p1 sort toujours du côté opposé à p0, pas vers lui : ce n'est pas un recul de coup.

Causes écartées :
- Anneaux de mort subite non réinitialisés : `suddenDeathStart = 50 s` (`RoundTuning.cs:17`), aucun round n'a dépassé 12,2 s, donc aucun anneau n'a jamais tombé. En plus `BeginRound` remet `Terrain.Reset()` et les compteurs d'anneaux à zéro (`RoundController.cs:195, 207-209`).
- Respawn : `PlayerSimulation.Respawn` (l.140-167) remet état, vitesses, recul, TimeOffGround, `_fallSpeed`, `_dropSpeed`. Propre. Les shots en Countdown montrent les deux joueurs aux spawns exacts, hp 100.
- Recul de la batte niveau 4 : il faut un coup reçu. p1 reste à hp 100 et p0 est à 12 m. Écarté.

Cause probable, dans `DemoCommandSource.cs` :
- Détection de blocage, l.90-100 : si le joueur a bougé de moins de 0,25 m depuis 0,6 s, il part en fuite latérale de 1,5 s (`_escapeDir` perpendiculaire à la visée, l.95-97). Le compteur `t` (l.63-64) avance à chaque pas pendant Countdown, RoundEnd et Draft, quand le joueur est vivant mais immobile (gagnant qui attend, perso figé au compte à rebours). Au lancement du round suivant, la fuite est donc déclenchée ou prête.
- L.102 : `if (t < _escapeUntil) move = _escapeDir;` écrase le rappel vers le centre des l.82-88. Le garde-fou du bord est désactivé pendant la fuite.
- Spawn à (2.5, 2.5) : le bord est à 2,5 m, `moveSpeed = 6` m/s (`PlayerTuning.cs:15`) soit 0,42 s, plus coyote 0,1 s (`PlayerTuning.cs:60`). Colle avec le round de 0,4 s (la fuite démarre avant Active) et les suivants (1,0 à 1,5 s si le dash `DashPeriod` s'ajoute dans la direction de fuite).
- Côté simulation, c'est la règle voulue : `RoundController.CheckRoundEnd` (l.249-260) compte un joueur `Falling` comme sorti dès `StartFalling`, pas à la mort (la chute prend 0,63 s de plus). Un round finit donc 0,1 s après avoir quitté le sol.

Fichiers suspects : `game/Assets/_Project/Code/Match/Demo/DemoCommandSource.cs` l.63-64, 90-102 (cause), `Code/Match/MatchHost.cs` l.99-100 (`safeRadius` = 3 m seulement, l'arène jouable est un anneau étroit).
Pour trancher à coup sûr : journaliser la position de p1 à Active+0,3 s, +0,6 s, +1 s sur un round court, ou avancer `t` seulement en phase Active et ignorer le stuck check hors Active.
Conséquence : à partir du round 3 le démo ne montre plus de combat, donc plus de tests des augmentations en situation. Les compteurs `trigger` ci-dessous sont sous-estimés par ce biais.

## Constats

| Point | Constat | Preuve | Gravité |
|---|---|---|---|
| Ordre des phases | Vu : Countdown, Active, RoundEnd, Draft, Countdown du round suivant, pour les rounds 1 à 6 | events.log t=0.8 à 61.0 | RAS |
| Round gagné et score | Vu, score final 5-2 | `roundWon` t=15.9 ... `matchWon round=7 player=0 score=5-2` t=65.0 | RAS |
| 3 cartes puis 1 choisie par joueur | Vu, 3 cartes par joueur et par tirage, 1 carte choisie | lignes `draft` + `card` à chaque RoundEnd->Draft | RAS |
| Carte présente au round suivant | Partiellement : le niveau monte (AUG_MELEE_BAT level 1 puis 2 pour les deux joueurs, t=18.9 et 33.1). Effet non constaté en jeu | `card ... level=2` | détail |
| Dérive des rounds 3 à 7 | Round raccourci par la sortie de map du joueur 1 | voir plus haut | gênant (démo seulement) |
| Mort subite | Non vue : aucun round n'a dépassé 12,2 s (seuil 50 s) | pas de ligne `suddenDeath` | non vérifiable |
| Fin de match (premier à 5) | Vu : `matchWon` à 5-2, puis phase MatchEnd stable | t=65.0 ; shots 13 à 24 identiques (p0=(10.3,12.7), p1=(-4.0,7.4)) | RAS (écran figé voulu après MatchEnd) |
| Plantage, round coincé (>90 s) | Non : plus long round 12,2 s | log | RAS |
| Temps mort entre rounds | RoundEnd 3,0 s + Draft ~0 s (le démo choisit à l'instant) + Countdown 3,0 s = 6 s par round, rounds de 1 s | log | gênant à tester avec un humain : un round de 1 s pour 6 s d'attente |
| Planche lisible | Oui : arène en losange, joueurs bleu et rouge distincts, relief visible. Pas de texte de debug lisible sur la planche (rendu caméra de jeu sans HUD) | contact.png | détail |
| PNG non noirs | Vu : 24 PNG, planche colorée | contact.png | RAS |

## Augmentations (les 10, vues dans les tirages)

| ID | Tirée | Choisie (cartes) | Compteur trigger |
|---|---|---|---|
| AUG_MELEE_BAT | oui | 4 | 0 (pas de ligne trigger) |
| AUG_DASH_TRAIL | oui | 3 | 5 |
| AUG_ELEM_FROST | oui | 2 | 0 |
| AUG_PROJ_BOUNCE | oui | 2 | 0 |
| AUG_PROJ_MULTI | oui | 1 | 3 |
| AUG_PROJ_TRAIL | oui | 0 | 0 |
| AUG_PROJ_EXPLODE | oui | 0 | 0 |
| AUG_ELEM_FIRE | oui | 0 | 0 |
| AUG_PROJ_SPLIT | oui | 0 | 0 |
| AUG_MELEE_WAVE | oui | 0 | 0 |

- Déclenchées (>0) : AUG_DASH_TRAIL (5, première ligne t=50.7), AUG_PROJ_MULTI (3, t=64.7).
- Choisies mais à zéro : AUG_MELEE_BAT (4 cartes cumulées, passif de stats, il faut vérifier si un trigger est prévu), AUG_ELEM_FROST (2) et AUG_PROJ_BOUNCE (2) : prises aux rounds 4 à 5, qui ont duré 1 s, aucun tir ni coup donc pas de preuve de défaut.
- Jamais choisies, donc jamais testées : AUG_PROJ_TRAIL, AUG_PROJ_EXPLODE, AUG_ELEM_FIRE, AUG_PROJ_SPLIT, AUG_MELEE_WAVE. Le chooser du démo est aléatoire, et la partie était courte.
- À noter : AUG_PROJ_TRAIL a été proposée 4 fois (rounds 1, 2, 3, 5) et jamais prise.

## Non vérifiable en démo
- Feel et réactivité du controller, lisibilité des sorts à 4 joueurs, son (coupé), choix humain d'augmentation, synergies, fun du GDD, mort subite.

## Recommandation passe 6
1. Corriger le script démo (avancer `t` et le stuck check seulement en Active ; ne pas écraser le rappel au centre pendant la fuite). Sans ça, la démo ne dépasse pas 2 rounds de combat réel.
2. Relancer 120 s : viser des rounds de 8 à 15 s, et un seed qui force un tirage des 5 augmentations jamais choisies (ou un journal `trigger` par carte possédée) pour compter les déclenchements.
3. Mesurer à la main (client) : un round de 1 s suivi de 6 s d'attente n'est pas acceptable en vrai ; vérifier que le round ne se finit pas dès `Falling` sans un temps de grâce voulu par le GDD.
