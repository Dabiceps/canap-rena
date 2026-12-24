# Conversation : effets de combat

Responsable : conversation « vfx-impacts ». Branche `claude/vfx-impacts-1f9b51`, commits locaux, pas fusionnée. Dernière mise à jour : 2026-12-23.

## Fait
Coups, sang, mort, parade, dash, pas, chute et traînées d'armes : plus de cubes provisoires. Description, réglages, images et mesures : `docs/art/vfx/combat/README.md`.

## À savoir pour la fusion
- `FxPool.Burst`, `Flash` et `Ring` gardent leur signature : les sorts s'en servent toujours, ils dessinent maintenant des étincelles et des lueurs.
- `CombatFx` avance et dessine la réserve en `LateUpdate`, après les animations. `PresentationDirector` n'appelle plus `_pool.Tick`.
- Dans `PresentationDirector.OnEvent`, les cas des sorts (`Cast`, `ProjectileImpact`, `ZoneStarted`, `Explosion`, `FuseLit`, `StatusApplied`, `StatusLock`) n'ont pas changé.
- Les traînées lisent la lame sur le modèle (`HeroWeapon.Model`) et les pas viennent de `HeroMotion.FootPlanted` : à revérifier si les animations changent.

## Vérifié le 2026-12-23
- EditMode complet : 729 verts, 1 sauté. PlayMode complet : 55 verts, 1 sauté. Aucun échec.
- Images regardées sur la rue, le dragon (terre) et l'argile claire (`MAIN`).

## Reste à faire, hors de cette tâche
- Une ligne « Sang » dans le menu des options (`GameOptions`, clé `opt.blood`).
- Avec les flashs réduits, le corps blanc du coup reçu reste affiché : il vient de `HeroMotion`.
- L'anneau blanc qui grossit autour du joueur touché vient de `UI/PlayerMarkers.cs`, pas des effets. À trancher : garder ou non.
- Pas d'événement « garde brisée » dans le jeu, donc pas d'effet.
- `PresentationDirector.EventNames` affiche des accents cassés (« Pluie de mÃ©tÃ©ores »).
- Budget à mesurer sur un PC modeste.
