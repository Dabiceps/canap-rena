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

- Film final (état du commit 7152868) : `docs/art/persos/planches-v7/frappes-corps-entier.mp4`, muet, 7 armes, caméra du jeu puis de près au ralenti.

Glissement moyen du pied d'appui pendant le coup (m/s), avant puis film final : dague 1,00 / 0,09 ; disque 0,92 / 0,10 ; légère 0,70 / 0,27 ; lance 0,32 / 0,19 ; lourde 0,14 / 0,07 ; arbalète 0,36 / 0,04 ; arc 0,06 / 0,00.

Tests : EditMode 74/74 (`LungeTests|StrikeTimingTests|WeaponTests|WeaponMatrixTests`, sur af6dc0f) ; PlayMode `HeroLegsTests|HeroBodyTests` 6/6 et `HeroFilmTests` 2/2 (sur 7152868) ; `HeroStanceTests` 2/2 (sur af6dc0f). Série complète non lancée.

Tests adaptés au nouveau geste : hanches de la dague en rafale 260 -> 300 deg/s (282 mesurés) ; disque en courant, au moins un passage de pied au lieu de 3 pas/s ; prise de la lance 1,295 / 0,885 m.

## Reste faible
- Disque : le buste plonge encore un peu juste après le lancer en courant.
- Légère et lance : pointes de glissement (2,7 et 2,3 m/s au 95e centile).
- Dague : la course juste après un coup glisse encore (0,60 m/s sur 19 mesures).
- Lance : la zone touchée est testée dans la simulation, pas mesurée sur l'image face à la pointe.
- Vidéo : des caisses et un tréteau cachent les jambes par moments dans la vue de côté.
