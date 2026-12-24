# anim-corps : état de la session

Branche `claude/anim-corps-37c61e`. Tâche : frappes en corps entier, élan, jambes (voir `coordination/RETOURS_V7.md`).

## Fait (compile hors Unity, PAS encore testé ni vu en jeu)
- Élan : `PlayerSimulation.Lunge.cs`, réglages dans `WEAPON_*.asset` (`lunge`, `lungeFrom`), tests `LungeTests`.
- Pieds : `HeroSteps.Step` (pas accordés à l'élan), `HeroSteps.Follow` (clips v7 qui font leurs pas eux-mêmes).
- Coup de dash : penché, glissade. Fin du coup rendue à la course en 0,1 s (`HeroMotion.StepCut`).
- Course : cycle de 0,60 s (`docs/art/persos/blender/v6/course_jambes.py`), 7 courses ré-exportées.
- Chaînes d'anim-melee branchées dans `HeroGesture` : dague (5 coups), légère (3), lance. `BladeRoll` enlevé.

## En cours
1. `bash docs/art/persos/blender/v6/unity.sh <dossier> Heros` : OBLIGATOIRE avant tout test PlayMode (contrôleur, prefab et `HerosHommeClips` à régénérer puis commiter).
2. EditMode : `LungeTests|StrikeTimingTests|WeaponTests|WeaponMatrixTests|KitTests|PlayerSimulationTests|FeelTests`.
Légère, dague et lance v7 sont toutes branchées (lance : `HeldAt` 0,08, élan dès 50 % de l'armé).

3. PlayMode : `HERO_FILM=<dossier>` avec le filtre `HeroFilmTests` (images et csv par arme).

## Suite
- Regarder le film image par image ; comparer le glissement du pied d'appui.
  Avant, pendant le coup (m/s) : dague 1,00 ; disque 0,92 ; légère 0,70 ; arbalète 0,36 ; lance 0,32 ; lourde 0,14 ; arc 0,06.
- PlayMode ciblés : `HeroLegsTests|HeroBodyTests|HeroStanceTests`. Vérifier `CombatFxTests.cs:362` (utilise `moveSpeedFactor`).
- Arc et arbalète : retouches prudentes seulement, l'arc plaît.
- Vidéo muette dans `docs/art/persos/planches-v7/` (caméra du jeu, puis de près), puis compte rendu.
- À signaler : dague tenue en courant, on avance moins vite qu'avant.
