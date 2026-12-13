# Conventions d'intégration

À remplir par le dev au J1 : unités (1 unité Unity = 1 m, taille d'un bloc de map), axes et orientation de la caméra, layers, noms de fichiers, contrat de données des augmentations et des sorts (ScriptableObjects), points d'accroche des VFX sur les persos.

## Modularité des augmentations (exigence du client, 2026-12-13)

Ajouter une augmentation, un effet ou un **type** d'augmentation doit être trivial. Critères vérifiés par le reviewer :
- **Nouvelle augmentation = zéro ligne de code** : un asset (ScriptableObject) qui assemble des effets existants, avec ses valeurs, tags, rareté, icône, VFX et SFX en références. Elle apparaît dans le tirage sans toucher à aucune liste en dur.
- **Nouvel effet = une seule classe** dans un seul fichier, qui implémente l'interface d'effet et se branche sur des déclencheurs génériques (au toucher, au lancement du sort, au dash, au kill, périodique, à la mort…). Aucun `switch` central sur des types d'effets, aucun autre fichier à modifier. Sérialisation polymorphe (`[SerializeReference]`) pour composer les effets dans l'éditeur.
- **Nouveau type / nouvelle famille d'augmentation** (ex. malus de la Couronne, fusions, augmentations de map) = une nouvelle donnée de catégorie, pas un nouveau système.
- Les modificateurs de stats passent par un système de stats générique (base + ajouts + multiplicateurs, ordre défini), jamais par des champs ajoutés au joueur.
- Les synergies passent par des tags et des règles en données (GDD §4), pas par des tests du genre « si le joueur a l'augmentation X ».
- La présentation (VFX, SFX, icône) est reliée par référence dans la donnée, et déclenchée par des événements : la simulation ne connaît pas la présentation.
- **Ordre de résolution en données** : chaque catégorie d'augmentation (et chaque opération de stat : ajout, pourcentage, multiplicateur, plafond…) appartient à une **phase** définie par un asset, placée avant ou après d'autres phases. Ajouter une catégorie qui s'applique avant ou après une autre = créer un asset de phase et le positionner, sans toucher au code. Même règle pour l'ordre d'exécution des effets sur un même déclencheur (ex. les malus de la Couronne après tout le reste, les boucliers avant les dégâts). Ordre déterministe, cycles refusés par le validateur et par un test.
- Le validateur du dev outils vérifie chaque augmentation (id unique, tags connus, références présentes) ; un test EditMode instancie chaque effet.
- Un guide d'une page `docs/tech/AJOUTER_UNE_AUGMENTATION.md` (lead dev) montre les quatre cas (dont l'ordre de résolution), avec un exemple.

### Socle des augmentations (lead dev, J1 étape 1)
- Assembly `CanapRena.Core`, namespace `CanapRena.Core.Augmentations` ; données `AugmentationDefinition`, `RarityDefinition`, `FamilyDefinition`, `SynergyRule` (ScriptableObjects), tags `AugTag` (flags, GDD §4.2).
- Effets : interface unique `IAugmentationEffect.Execute(EffectContext)`, branchés par `EffectBinding` (`TriggerKind` + filtre de tags) ; exemples `StatModifierEffect`, `SpawnObjectEffect`.
- La simulation implémente `IEffectWorld` (création d'objets) et appelle `AugmentationLoadout.Dispatch/Tick` ; stats via `StatSheet`.
- Ordre de résolution (passe 1, étape 1b) : `StatSheet` n'est plus à formule fixe, il applique les modificateurs phase par phase selon les assets `ResolutionPhase` (`Data/Augmentations/Phases/`, tri topologique déterministe, cycle refusé), via `ResolutionPhaseService.Current` (cache invalidé par `Discover()`). Les phases par défaut redonnent `(base + Add) × (1 + PercentAdd) × Multiply`.
- `AugmentationLoadout.Dispatch/Tick` exécutent les augmentations dans l'ordre de la phase de leur catégorie (`resolutionPhase` de la rareté, sinon de la famille), l'acquisition ne départage qu'à phase égale (`DispatchOrder`). `Instances` reste dans l'ordre d'acquisition.
- La présentation implémente `IAugmentationEventSink` (ids VFX/SFX/icône) ; registre : `AugmentationRegistry.Discover()`. Guide : `docs/tech/AJOUTER_UNE_AUGMENTATION.md`.

### Entrées et événements de gameplay (lead dev, J1 étape 2-intégration)
- Assembly `CanapRena.Gameplay` (réf. Core seulement) ; `CanapRena.Input` (réf. Gameplay + Input System). Seul contrat d'entrée : `PlayerCommand` (Move, Aim en plan sol x = X monde, y = Z monde, valeurs brutes, zone morte appliquée par la simulation ; Strike/Spell/Dash = fronts depuis le pas précédent), un par joueur et par pas fixe.
- Toute source (humain, bot, replay, réseau) hérite de `PlayerCommandSource.ReadCommand()` ; `PlayerAgent` (position = pieds) la lit, `GameplayWorldHost` fait avancer `GameplayWorld` en FixedUpdate.
- Événements pour la présentation : `GameplayEvent` (Strike, Cast, Dash, Hit, Fall, Death ; PlayerId = acteur, OtherId = cible ou tueur), émis via `IGameplayEventSink`, exposés par `GameplayWorldHost.GameplayEventRaised`. La simulation n'appelle jamais la présentation.
- Scène de test : `Scenes/Dev/ControllerTest.unity`, reconstruite par `CanapRena.EditorTools.ProjectSetupControllerTest.Run`.
- Vie d'un joueur (passe 2) : `PlayerSimulation.Respawn(pos)` / `ResetForRound(pos)` remettent vie, PV, action, timers, vitesses, `LastAttackerId` à zéro (loadout gardé, `Facing`/`Aim` non remis) ; `GameplayWorld.RemovePlayer(id)` marque le joueur retiré (mort, ignoré par coups, projectiles, aide à la visée), id jamais réutilisé ; appelé par `PlayerAgent.OnDestroy`.

### Arènes en données (lead dev, J1 passe 2)
- Format : `docs/level/FORMAT_MAP.md` v1 (propriétaire level designer), maps dans `Data/Maps/*.json`. Case (x,z) = [x,x+1]×[z,z+1] depuis le coin de grille, sol de niveau L à y = L, spawn au centre de la case.
- Chargeur : assembly `CanapRena.Level` (réf. Core seulement, aucune dépendance vers Gameplay) : `ArenaMap.Parse(json)` (données pures, `FormatException` si invalide) puis `ArenaBuilder.Build(map, origin)` (cubes unitaires avec collider, colonnes de y = −1 au niveau, marqueur `ArenaBlock`, transforms `Spawn_<slot>`). Couverts destructibles construits fixes ; murs, couverts et rampes ne sont pas encore lus par la simulation.
- Caméra des arènes : yaw/pitch lus dans la map (L'Îlot : 45°, 50°, FOV 50, distance 24 m sur le centre). Scène `Scenes/Dev/IlotTest.unity`, reconstruite par `CanapRena.EditorTools.ProjectSetupIlotTest.Run`.
