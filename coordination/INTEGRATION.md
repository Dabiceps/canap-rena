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
- Le validateur du dev outils vérifie chaque augmentation (id unique, tags connus, références présentes) ; un test EditMode instancie chaque effet.
- Un guide d'une page `docs/tech/AJOUTER_UNE_AUGMENTATION.md` (lead dev) montre les trois cas, avec un exemple.

### Socle des augmentations (lead dev, J1 étape 1)
- Assembly `CanapRena.Core`, namespace `CanapRena.Core.Augmentations` ; données `AugmentationDefinition`, `RarityDefinition`, `FamilyDefinition`, `SynergyRule` (ScriptableObjects), tags `AugTag` (flags, GDD §4.2).
- Effets : interface unique `IAugmentationEffect.Execute(EffectContext)`, branchés par `EffectBinding` (`TriggerKind` + filtre de tags) ; exemples `StatModifierEffect`, `SpawnObjectEffect`.
- La simulation implémente `IEffectWorld` (création d'objets) et appelle `AugmentationLoadout.Dispatch/Tick` ; stats via `StatSheet` (base + Add, × (1 + PercentAdd), × Multiply).
- La présentation implémente `IAugmentationEventSink` (ids VFX/SFX/icône) ; registre : `AugmentationRegistry.Discover()`. Guide : `docs/tech/AJOUTER_UNE_AUGMENTATION.md`.
