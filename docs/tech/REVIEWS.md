# Revues de code

Chemins relatifs à `game/Assets/_Project/`. Les numéros de ligne sont ceux des fichiers au moment de la revue.

## Revue 1 : dev gameplay, J1 étape 2 (passe 1), 2026-12-13

Périmètre : fichiers non commités de `Code/Gameplay/**`, `Code/Input/**`, `Tests/Gameplay/**`, `Data/Gameplay/PLAYER_TUNING_DEFAULT.asset`. Socle Core relu en direct (HEAD ebd6cde), sans Graphify. Lecture seule : rien n'est compilé ni corrigé, Unity n'a pas été lancé.

Verdict : 0 bloquant. Je n'ai trouvé aucune erreur de compilation par lecture : les appels au socle (`StatSheet`, `AugmentationLoadout`, `IEffectWorld.Spawn(in SpawnRequest)`, `TriggerArgs`, `ResolutionOrder.CreateFallback()`) correspondent aux signatures, les asmdef sont cohérents (Gameplay vers Core ; Input vers Gameplay et Unity.InputSystem ; Tests vers Core et Gameplay), le package `com.unity.inputsystem` 1.19.0 est installé et `activeInputHandler` vaut 1. J'ai vérifié à la main les 17 tests contre la simulation, avec dt = 0,01 : ils devraient passer. Seule la compilation de Unity tranche.

### Bloquant

Aucun.

### À corriger

1. `Code/Gameplay/Agents/PlayerAgent.cs:37` : la position affichée est recopiée en `LateUpdate` depuis un état qui ne change qu'à 50 Hz (`GameplayWorldHost.cs:67`, `Time.fixedDeltaTime`), sans interpolation. Sur un écran à 60 Hz ou plus, le personnage saccade. Le « feel » est la priorité n° 1 du GDD. Interpoler entre les deux derniers états de simulation (position précédente et courante), ou activer l'interpolation de la présentation.
2. `Code/Gameplay/Agents/PlayerAgent.cs:38` et `Code/Gameplay/Simulation/PlayerSimulation.cs:132` : le personnage regarde `Facing`, qui ne suit que le stick gauche, alors que la frappe et le sort partent vers `Aim` (stick droit ou souris). Un joueur qui vise à la souris frappe donc dans une direction autre que celle où le modèle regarde. Exposer `Aim` à la présentation pour l'orientation, ou orienter `Facing` sur la visée pendant une action.
3. `Code/Gameplay/Agents/GameplayWorldHost.cs:58` : le monde est créé sans `IAugmentationEventSink` (4e argument de `GameplayWorld`). Les événements `OnAugmentationTriggered` et `OnAugmentationAcquired` (ids de VFX, SFX et icône de la donnée) sont donc perdus en scène. La règle « la présentation est déclenchée par des événements » n'est pas tenue de bout en bout. Faire relayer ces deux événements par l'hôte, comme `GameplayEventRaised`.
4. `Code/Gameplay/Simulation/GameplayWorld.cs:102` et `:30` : tout `SpawnRequest` qui n'est pas un projectile est rangé dans `UnhandledSpawns`, vidé au début de chaque `Step` (`:62`). Personne ne le lit. `AUG_PROJ_TRAIL` (OnCast, Zone) ne fait donc rien en scène, et ne produit aucune erreur ni avertissement. Acceptable pour l'étape 2 si l'étape 4 est prévue. Il faut le dire au lead dev, et ajouter un `Debug.LogWarning` unique dans l'hôte tant que rien ne consomme la liste.
5. `Data/Augmentations/AUG_PROJ_BOUNCE.asset:55,63` : les stats `Bounces` et `BounceDamageFalloff` n'existent pas dans `StatIds` (`Code/Gameplay/Simulation/StatIds.cs`) et aucun projectile ne les lit (`GameplayWorld.StepProjectiles`, `:185`). L'augmentation est acquise mais sans effet. Même remarque que le point 4 : à noter pour l'étape 4, avec un test qui prouve qu'un rebond a lieu.
6. `Code/Gameplay/Agents/GameplayWorldHost.cs:61` et `Code/Gameplay/Simulation/GameplayWorld.cs:46` : un joueur ne peut jamais être retiré du monde (`AddPlayer` prend `_players.Count` comme id). Un `PlayerAgent` détruit laisse un fantôme qui reste cible des coups, des projectiles et de l'aide à la visée. Prévoir `RemovePlayer` (marquer inactif, sans réutiliser l'id) ou un état « retiré », appelé depuis `OnDestroy` de l'agent.
7. `Code/Gameplay/Simulation/PlayerSimulation.cs:104` : `Teleport` ne ramène pas le joueur à la vie, ne remet pas `Health`, les timers, `LastAttackerId` ni les vitesses à zéro. Il n'existe aucun `Respawn` ou `ResetForRound`. L'étape 3 (manche, réapparition) en aura besoin. À ajouter avec un test, sinon un mort reste mort après un `Teleport`.
8. `Code/Gameplay/Simulation/PlayerSimulation.cs:194` et `:83` : le kill est crédité à `LastAttackerId` sans limite de temps. Un joueur qui tombe 30 s après un vieux coup donne un `OnKill` et un crédit de kill à l'ancien attaquant. Ajouter une fenêtre de crédit (valeur dans `PlayerTuning`, à valider avec le GDD).
9. `Code/Gameplay/Simulation/GameplayWorld.cs:76` : le `Tick` des effets périodiques n'est appelé que pour les joueurs `Alive`. Un joueur en `Falling` n'exécute plus ses effets périodiques, ni ses timers (cas qui peut surprendre une augmentation « toutes les 2 s »). À documenter ou à trancher.
10. `Code/Gameplay/Simulation/PlayerSimulation.cs:120-129`, `:140` et `PlayerTuning.cs` : les durées de la frappe (`strikeStartup/Active/Recovery`), du dash (`dashDuration`) et du tampon de saisie ne sont pas des stats. Une future augmentation de vitesse d'attaque ou de dash devrait modifier le code ou le `PlayerTuning`, ce qui contredit « jamais de champ ajouté au joueur ». Les passer dans `StatIds` (avec `ApplyBaseStats`) dès maintenant coûte peu.
11. `Code/Gameplay/Simulation/StatIds.cs` : pas de stat générique de dégâts. Un « +20 % de dégâts » devra viser `StrikeDamage` et `SpellDamage` séparément, alors que `Knockback` est déjà générique. Prévoir un `Damage` générique multiplié aux deux endroits (`PlayerSimulation.cs:249` et `GameplayWorld.cs:176`), et l'appliquer aussi aux projectiles issus d'un effet (`GameplayWorld.cs:110`, `request.Damage` brut).
12. `Tests/Gameplay/PlayerSimulationTests.cs:277` : `StatModifiers_FromAugmentations_ChangeTheSimulation` ne teste que `StatSheet.Get`, pas la simulation (aucun coup n'est porté). Tests manquants sur la logique : OnHit, OnKill, OnDeath et OnDash dispatchés ; frappe hors de l'arc ou hors de la portée ; projectile qui touche et qui traverse un dasheur ; aide à la visée (12°, le plus proche, égalité à l'id le plus bas) ; ordre des effets sur un même déclencheur ; `Spawn` d'un projectile via `IEffectWorld` avec la limite de génération. Le dev avait la place pour au moins les quatre premiers.
13. `Code/Gameplay/Simulation/GameplayWorld.cs:191-212` : le projectile avance de `speed × dt` sans test balayé. Avec un `dt` plus grand, une vitesse bonifiée par une augmentation, ou un rayon faible, il peut traverser un joueur entre deux pas (14 m/s × 0,02 s = 0,28 m aujourd'hui, pour une portée de contact de 0,65 m : marge faible). Tester le segment parcouru, et toucher la cible la plus proche le long du trajet plutôt que le premier joueur dans l'ordre de la liste.

### Détail

14. `Code/Input/PlayerInputSource.cs:6` : le namespace `CanapRena.Input` masque `UnityEngine.Input` pour tout code placé sous `CanapRena.*` (un futur `Input.GetKey` ne compilera plus). Renommer en `CanapRena.PlayerInput`, ou rester sur l'Input System sans jamais utiliser l'ancienne classe.
15. `Code/Input/PlayerInputSource.cs:58-60` et `:51-52` : touches et boutons en dur dans le code (J, K, Espace, boutons de manette), pas de `InputActionAsset` ni de remappage. Ça suffit pour une scène de test, mais le GDD prévoit sans doute des réglages. À remplacer avant les menus.
16. `Code/Input/PlayerInputSource.cs:20` : `ActivityThreshold = 0.2f` répète la zone morte de `PlayerTuning.stickDeadZone`. Le garder en un seul endroit, ou le sérialiser.
17. `Code/Input/PlayerInputSource.cs:117` : `Camera.main` est lu à chaque `Update` et à chaque `ReadCommand` quand `viewCamera` est vide. C'est mis en cache par Unity, mais autant résoudre la caméra une fois dans `Start`.
18. `Code/Gameplay/Simulation/PlayerSimulation.cs:233` et `GameplayWorld.cs:162` : tags `MELEE` et `PROJ` en dur pour la frappe et le sort de base. Cohérent avec `StatIds`, mais une famille d'armes (ex. coup de balai) ne pourra pas changer ses tags sans code. À reporter dans `PlayerTuning` si le besoin apparaît.
19. `Code/Gameplay/Simulation/PlayerSimulation.cs:86-100` : `MaxHealth` est une stat, mais `Health` n'est pas rabotée ni relevée quand elle change (une augmentation « -20 PV max » laisse `Health` au-dessus du max). Définir la règle.
20. `Code/Gameplay/Simulation/ProjectileState.cs:6` : `ProjectileState` est une classe allouée à chaque sort, avec `RemoveAll` chaque pas (sans allocation grâce au lambda statique). Pas un problème à 2 joueurs ; à pooler quand les zones, explosions et invocations arriveront.
21. `Code/Gameplay/Simulation/GameplayWorld.cs:136` : `AssistAim` tourne à chaque pas, même sans bouton pressé. O(n), négligeable à 4 joueurs.
22. `Code/Gameplay/Agents/PhysicsGroundProbe.cs:25` : `GetComponentInParent<PlayerAgent>()` à chaque impact, à chaque pas et par joueur. Sans allocation mais coûteux ; un `LayerMask` dédié aux joueurs l'éviterait.
23. `Code/Gameplay/Simulation/PlayerSimulation.cs:226-241` : `TriggerArgs.SubjectId` mélange des ids de joueurs (dans `OnDeath` et `OnKill`, `:203`) et des ids d'objets (projectiles, coups, du compteur `NextObjectId`) : les deux espaces d'ids se recouvrent (le joueur 1 et le projectile 1). Sans conséquence aujourd'hui ; un effet qui s'en servira comme clé se trompera.
24. `Code/Gameplay/Simulation/PlayerSimulation.cs:287-292` : pendant la chute, la vitesse horizontale reste constante (aucun freinage). Probablement voulu (on continue dans son élan) ; à confirmer avec le « feel » de chute du GDD.
25. `Code/Gameplay/Simulation/PlayerSimulation.cs:209-215` : seul `Action == None` autorise une nouvelle action, et le tampon (0,12 s) est plus court que la récupération de frappe (0,20 s). Un dash pressé au début de la récupération est perdu. Vérifier avec le GDD si le dash doit pouvoir annuler la récupération de frappe.

## Revue 2 : passe 2 du dev gameplay, 2026-12-14

Périmètre : diff de `Code/Gameplay/**` et `Tests/Gameplay/**` contre HEAD (+ `CombatLogicTests.cs` nouveau). Lecture directe des fichiers (pas de Graphify, fichiers modifiés). Rien compilé, Unity non lancé.

Verdict : 0 bloquant, 4 remarques. Les signatures utilisées par les nouveaux tests existent toutes (`Listen`, `GameplayRecordingTestEffect`, `RectGroundProbe`, `ApplyHit` public, `Projectiles`, `IsStriking`, `IsInvulnerable`, `TimeOffGround`, `LastAttackerId`, `GameplayEvent.Cause`, `StatModifier` est un `readonly struct` donc `StatModifier?` compile). Je n'ai vu aucun nom public renommé : les 33 tests existants devraient compiler. J'ai déroulé à la main les 27 tests ajoutés ou modifiés avec dt = 0,01 : ils devraient passer.

### Bloquant

Aucun.

### À corriger

1. `Tests/Gameplay/CombatLogicTests.cs:219` : dans `AimAssist_IgnoresAnEnemyOutsideTheConeOrTheRange`, l'ennemi « hors portée » est aligné à 0° : sans le test de portée, la visée serait aussi `+Z`. La moitié « portée » du test passe dans le vide. Correction : le placer à `Dir(5f) * 12f` (dans le cône, hors portée) ; la visée doit alors rester à 0°.
2. `Tests/Gameplay/CombatLogicTests.cs:163` (`Projectile_PassesThroughADasherInItsIFrames`) : aucun témoin sans dash. Si le projectile ne croisait pas la cible pour une autre raison, le test passerait quand même. Mon calcul à la main dit que le croisement a lieu aux pas 5 à 8, dans les i-frames (0,12 s), donc le test est valide aujourd'hui ; ajouter une variante où b ne dashe pas et prend 15 PV verrouillerait l'hypothèse.

### Détail

3. `Code/Gameplay/Simulation/PlayerSimulation.cs:135` : `Respawn` ne remet pas `Facing` / `Aim` (le modèle réapparaît tourné comme à sa mort) ni `CurrentStrikeId`. Sans conséquence de logique ; à décider pour le « feel » de la manche.
4. `Code/Gameplay/Agents/PlayerAgent.cs:47-49` : l'alpha est correct : `(Time.time - Time.fixedTime) / Time.fixedDeltaTime`, borné par `Clamp01`, donc dans [0, 1], normalisé par le pas fixe. `Lerp(PreviousPosition, Position, alpha)` affiche l'état à `t - 1 pas` (20 ms de retard constant, sans saut ni saccade) : choix classique, à garder en tête pour la latence ressentie. Pas de saut au `Teleport` / `Respawn` (`PreviousPosition` suit).

### Les cinq contrôles

(1) compilation : OK (voir verdict). (2) interpolation : `PreviousPosition` est écrit en tête de `Step`, avant tout déplacement, y compris en chute ; la simulation ne lit pas ce champ ; pas de retard d'un pas au-delà du choix ci-dessus. (3) `Respawn` / `RemovePlayer` : vie, action, timers, vitesses, tampons, `LastAttackerId`, chute remis à zéro, loadout conservé ; id jamais réutilisé (index de liste) ; un joueur retiré est `Dead`, donc ignoré par coups, projectiles, aide à la visée et `ReceiveHit` ; ses projectiles (y compris en attente) sont tués ; `PlayerAgent.OnDestroy` n'instancie jamais l'hôte (`Current`). (4) tests : valides sauf les points 1 et 2. (5) déterminisme : aucune dépendance Unity ajoutée à la simulation ; tri des touches stable, égalités au plus petit id ; `_sweepHits` réutilisé, pas d'allocation par frame.
