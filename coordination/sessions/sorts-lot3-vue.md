# Sorts, lot 3 : l'image

Branche `claude/sorts-lot3-vue` (worktree `vfx-impacts-1f9b51`), qui contient `claude/sorts-lot3`. Planches : `docs/art/vfx/sorts-lot3/`.

- Un fichier par sort dans `Code/Presentation/Magie/` : `Collet`, `Caillou`, `SauteDeVent`, `Sosie`, `Demenagement`, `Glisse`, `Retardataire`, `Roulis`. `MagicView.Lot3.cs` lit les états du monde, trie les évènements et dessine les marques des 14 cartes dans la matière de la famille.
- Dans les fichiers partagés, seulement des appels : `MagicView.cs` (`DrawLot3`, `Lot3Event`, `Lot3Gone`, `PlayLot3`, fins des listes `Fx` et `Thing`) et `MagicView.Stage.cs` (cas par défaut).
- Shaders : `MagicStroke` sait tracer air, écume et encre (force + 4, 6 ou 8) ; `MagicGround` mode 11 = le trou du Déménagement.
- Le Roulis ne penche ni la caméra ni le décor : la pente se lit à l'eau. Si le décor doit pencher, c'est `world.Tilt`, ailleurs.
- La taille des copies vient du rayon donné par la simulation, jamais d'une échelle à part.
- Refaire les images : test PlayMode `SpellVfxLot3Tests`, avec `LOT3_FILM` = dossier et `LOT3_SCENES` = `glisse`, `petit:glisse`, `glisse+division+gros` ou `SPELL_SURF` (vraies règles).
- Charge : au pire cas du test (4 joueurs, 3 cartes par sort, un sort chacun toutes les 0,7 s), 4173 formes. Le plafond des traits est passé de 1800 à 3600 et semble encore atteint : au-delà, les derniers traits de l'image ne sont pas dessinés. Images par seconde non mesurées.
