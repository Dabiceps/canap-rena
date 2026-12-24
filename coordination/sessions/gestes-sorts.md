# Gestes des sorts : état de la session `anim-corps`

Branche `claude/gestes-sorts` (depuis `main`). Règles : `coordination/PASSE_BUILDS_TOUS.md`.

## Où c'est
- `Code/MapArt/HeroSpell.cs` : les 21 gestes, en poses clés (main libre, main armée, buste, hanches, pieds). Une ligne = une pose et son instant. **C'est le seul fichier à toucher pour régler un geste.**
- `Code/MapArt/HeroMotion.Spell.cs` : quelle phase se joue (départ, maintien, réappui, fin), lue dans la simulation, et comment le corps la suit.
- Les autres animations du perso vivent déjà dans `Code/MapArt` ; `Presentation/Animation` est vide et ne voit pas ces classes. J'ai donc laissé les gestes à côté de `HeroMotion`.
- Aucune donnée ni aucun fichier de simulation modifié. Le sort part à la même image qu'avant.

## Les 8 nouveaux sorts
Reconnus par leur id (`SPELL_ICE_SNARE`, `SPELL_SLIDER`, `SPELL_WIND_SHIFT`, `SPELL_SHADOW_DOUBLE`, `SPELL_MOVE_OUT`, `SPELL_SURF`, `SPELL_SHADOW_LATE`, `SPELL_ROLL`), donc rien à brancher à l'assemblage. Tant que la simulation n'est pas là, ils sont testés sur un sort de remplacement.
- Déménagement : porté tant que `CanRecast` est vrai ; le lancer se joue quand il devient faux, réappui ou non.
- Glisse et Roulis : maintenus tant que le bouton est tenu (1 s et 2,9 s au plus). **Après l'assemblage**, lire plutôt `world.SurfOf` et `world.RollOf` dans `StillOut` : un coup qui arrête le sort arrêtera alors aussi le geste.

## Tests et images
`HeroSpellTests` (PlayMode) : main sortie en 2 images au plus, phases du sort suivies, main revenue sur l'arme à deux mains, pieds au-dessus du sol, pas de saut de pose, deux gestes jamais semblables. `HERO_SPELLS=dossier` enregistre les images. Planches : `docs/art/persos/planches-sorts/`.
