# anim-corps : état de la session

Branche `claude/anim-corps-37c61e`. Tâche : frappes en corps entier, élan, jambes (voir `coordination/RETOURS_V7.md`).

## Fait
- Élan : `PlayerSimulation.Lunge.cs`, réglages dans `WEAPON_*.asset` (`lunge`, `lungeFrom`), tests `LungeTests`.
- Lance : ses 3 m partent de l'endroit où le coup a commencé, élan compris (`LungeInReach`). Arc des autres armes gardé malgré l'élan (`LungeDone`).
- Dague tenue en courant : 85 % de la course (`moveSpeedFactor` 0,52), testé. Ses pieds passent alors sur les foulées de `HeroSteps.Step`.
- Pieds : `HeroSteps.Step` (accordés à l'élan), `HeroSteps.Follow` (clips v7 qui font leurs pas).
- Course : cycle de 0,60 s, 7 courses. Fin du coup rendue à la course en 0,1 s.
- Clips v7 dague (5), légère (3), lance branchés ; perso régénéré et commité.
- Film 1 regardé : légère, lance, lourde, arc, arbalète et coups de dash bons. Dague en courant et reprise après le disque corrigées ensuite.

Glissement du pied d'appui pendant le coup (m/s), avant puis film 1 : dague 1,00 / 0,32 ; disque 0,92 / 0,10 ; légère 0,70 / 0,26 ; lance 0,32 / 0,15 ; lourde 0,14 / 0,05 ; arbalète 0,36 / 0,05 ; arc 0,06 / 0,00.

## En cours
Film 2 (`HERO_FILM=<dossier>`, filtre `HeroFilmTests`) avec `HeroLegsTests|HeroBodyTests|HeroStanceTests`, puis EditMode ciblés.

## Suite
- Regarder le film 2 (dague tenue, disque), corriger, puis vidéo muette dans `docs/art/persos/planches-v7/`, puis compte rendu.
