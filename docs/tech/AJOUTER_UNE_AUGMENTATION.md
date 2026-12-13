# Ajouter une augmentation, un effet ou un type

Code : `game/Assets/_Project/Code/Core/Augmentations/` (assembly `CanapRena.Core`, namespace `CanapRena.Core.Augmentations`). Données : `game/Assets/_Project/Data/Augmentations/`. Le registre (`AugmentationRegistry.Discover()`) trouve tous les assets `AugmentationDefinition` tout seul : aucune liste à tenir.

Rappel du modèle : une `AugmentationDefinition` porte ses données (id, clés de texte, rareté, famille, tags, `maxLevel`, `values[niveau]`, ids VFX/SFX/icône, parents de fusion) et une liste d'`EffectBinding` = un **déclencheur** générique (`Passive`, `OnHit`, `OnCast`, `OnDash`, `OnKill`, `Periodic`, `OnDeath`) + un filtre de tags sur le sujet + un **effet** (`[SerializeReference]`). La simulation appelle `AugmentationLoadout.Dispatch(trigger, args)` ; le loadout émet des événements (`IAugmentationEventSink`) avec les ids VFX/SFX : la simulation ne connaît pas la présentation. Les stats passent par `StatSheet`, qui applique les modificateurs **phase par phase dans l'ordre de résolution** (données, voir cas 4), chaque modificateur pouvant être limité à un tag (§4.3 : un modificateur `PROJ` s'applique à tout objet `PROJ`).

## 1. Nouvelle augmentation = un asset, zéro ligne de code
Clic droit > Create > CanapRena > Augmentations > Augmentation, nommer `AUG_<FAMILLE>_<NOM>`, puis remplir. Exemple : *Batte* (`AUG_MELEE_BAT.asset`) :
- `id` AUG_MELEE_BAT, rareté `RAR_SILVER`, famille `FAM_MELEE`, tags `MELEE`, `maxLevel` 3 ;
- `values` : niveau 1 `knockbackMult = 1.6`, niveau 2 `1.9`, niveau 3 `2.2` (une clé absente d'un niveau reprend la valeur du niveau précédent) ;
- `effects` : déclencheur `Passive`, effet `StatModifierEffect` (stat `Knockback`, phase `PHASE_STAT_MULTIPLY`, clé `knockbackMult`, portée `MELEE`).

Elle apparaît dans le registre et le tirage sans rien toucher d'autre. Autres exemples : `AUG_PROJ_BOUNCE` (deux `StatModifierEffect`), `AUG_PROJ_TRAIL` (`SpawnObjectEffect` sur `OnCast` filtré `PROJ`, zone qui suit le projectile, valeur `damage` = dégâts/s).

## 2. Nouvel effet = une classe, un fichier
Créer `Effects/<Nom>Effect.cs`, `[Serializable]`, non générique, constructeur sans paramètre, qui implémente `IAugmentationEffect`. Lire les valeurs par clé (`context.GetValue(cle)`), agir via `context.OwnerStats` ou `context.World` (`IEffectWorld`, implémenté par le Gameplay). L'effet est partagé entre joueurs : **sans état**. S'il crée des objets, respecter la génération (`context.Args.Generation <= 1`, voir `SpawnObjectEffect`). Exemple :

```csharp
[Serializable]
public sealed class NovaEffect : IAugmentationEffect   // N projectiles en cercle, ex. sur OnKill
{
    public string countKey = "count";
    public string damageKey = "damage";
    public void Execute(EffectContext context)
    {
        if (context?.World == null || context.Args.Generation > 1) return;
        int n = (int)context.GetValue(countKey);
        for (int i = 0; i < n; i++)
        {
            var r = new SpawnRequest { OwnerId = context.OwnerId, Kind = OffensiveKind.Projectile, Tags = AugTag.PROJ,
                Generation = context.Args.Generation + 1, Position = context.Args.Position,
                Direction = Quaternion.Euler(0f, 360f * i / n, 0f) * Vector3.forward, Damage = context.GetValue(damageKey) };
            context.World.Spawn(in r);
        }
    }
}
```
La classe apparaît dans le menu `[SerializeReference]` de l'inspecteur ; le test EditMode `EveryEffectClass_IsSerializableAndExecutesSafely` l'instancie par réflexion. Aucun autre fichier à modifier (l'exemple des tests : `CountingTestEffect`).

## 3. Nouveau type d'augmentation = une donnée de catégorie
Rareté et famille sont des assets (`Data/Augmentations/Categories/`). Exemple : les malus de la Couronne utilisent `RAR_MALUS` (`isMalus`, `offerWeight` 0, `maxLevelCap` 1) ; une fusion utilise `RAR_FUSION` (`requiresFusionParents`) + `fusionParents` dans l'augmentation. Une nouvelle famille (ex. augmentations de map) : Create > CanapRena > Augmentations > Family, `FAM_MAP`. Les synergies sont des `SynergyRule` (`Data/Augmentations/Synergies/`) : « si le joueur possède ≥ N augmentations taguées X, les candidates taguées Y pèsent ×W » (`OfferWeighting`), jamais un test sur une augmentation précise.

## 4. Une catégorie qui s'applique avant ou après une autre = un asset de phase
L'ordre de résolution est fait d'assets `ResolutionPhase` (`Data/Augmentations/Phases/`, Create > CanapRena > Augmentations > Resolution Phase) : `id`, `domain` (`Stat` ou `Effect`), listes `before` / `after` vers d'autres phases, `statOp` (comment la phase combine ses modificateurs : `Add` v += Σ, `PercentAdd` v ×= 1 + Σ, `Multiply` v ×= Π) et `isDefault`. L'ordre global est un tri topologique déterministe (égalités départagées par id) ; un cycle est refusé avec un message qui le nomme (`PHASE_A -> PHASE_B -> PHASE_A`) et le jeu retombe sur l'ordre par défaut. Le cache est reconstruit à chaque `AugmentationRegistry.Discover()`.
- **Stats** : un `StatModifierEffect` référence sa `phase` (sans phase : la phase par défaut de son `op`).
- **Effets d'un même déclencheur** : ils passent dans l'ordre de la phase de leur catégorie, `resolutionPhase` de la rareté, sinon de la famille, sinon `PHASE_EFFECT_DEFAULT` ; l'ordre d'acquisition ne sert qu'à départager.

Exemple, un bonus plat appliqué après les pourcentages mais avant les multiplicateurs : créer `PHASE_STAT_ADD_LATE.asset` (`domain` Stat, `statOp` Add, `after` = `PHASE_STAT_PERCENT`, `before` = `PHASE_STAT_MULTIPLY`), puis le choisir comme `phase` du `StatModifierEffect` de l'augmentation. Avec base 10, +2, +50 %, ×2 et +3 dans cette phase : ((10 + 2) × 1,5 + 3) × 2 = 42 au lieu de 45. Les malus de la Couronne après tout le reste : `PHASE_EFFECT_MALUS` (`domain` Effect, `after` = `PHASE_EFFECT_DEFAULT`) dans le `resolutionPhase` de `RAR_MALUS`.

Phases par défaut (reproduisent l'ordre d'avant, `(base + Σ Add) × (1 + Σ PercentAdd) × Π Multiply`) :

| Ordre | Asset | Domaine | statOp | Liens |
|---|---|---|---|---|
| 1 | `PHASE_STAT_ADD` | Stat | Add | — |
| 2 | `PHASE_STAT_PERCENT` | Stat | PercentAdd | after `PHASE_STAT_ADD` |
| 3 | `PHASE_STAT_MULTIPLY` | Stat | Multiply | after `PHASE_STAT_PERCENT` |
| — | `PHASE_EFFECT_DEFAULT` | Effect | — | — (toutes les catégories sans phase) |

Limite connue : en build joueur, la découverte passe par `Resources` ; un pas de build qui emballe les assets reste à faire (étape outils).
