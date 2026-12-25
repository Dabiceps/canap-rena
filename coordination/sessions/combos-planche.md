# Combos entre ses propres sorts : l'apparence (passe v10)

La vue sait changer un sort de matière. Aucune règle n'existe : rien n'appelle ceci en jeu, seul le test de planche le fait.

## Point d'entrée, pour l'équipe règles
`MagicView.Take(int spellId, AugTag element, Vector3 from)` (`Code/Presentation/Magie/MagicView.Combos.cs`)
- `spellId` : id du TornadoState, WallState, WaveState ou SliderState.
- `element` : FIRE, FROST ou SHOCK. `from` : point touché, la matière se propage depuis là.
- Une fois, à l'instant du contact. Renvoie faux si rien ne change (sort inconnu, pas encore dessiné, même élément).
- Le dernier élément reçu l'emporte. Le sort finit et se casse dans sa nouvelle matière sans autre appel.

La règle devrait passer par un événement de jeu que la vue lit, pour que les joueurs en ligne voient la même chose.

## Limites
- Le sort doit avoir été dessiné au moins une image avant `Take`.
- Les copies et les enfants d'un sort n'héritent pas de la matière.
- L'apparence n'est pas un état de jeu : un sort revu en cours de route reprend sa matière d'origine si `Take` n'est pas rappelé.
- La Vague va presque aussi vite que certains tirs : sur la planche, le feu et la foudre ne la rattrapent pas seuls, le test force le contact. À régler avec la règle.

## Test
`SpellVfxTests.Combos_AreSeen_AndGiveEverythingBack` : lance les deux sorts, avale le tir, appelle `Take`, vérifie que tout est rendu et que rien n'est créé en jouant.
Images : `VFX_FILM=<dossier>`, `VFX_COMBOS=tornade+feu,muraille`, `VFX_EVERY=2`.
