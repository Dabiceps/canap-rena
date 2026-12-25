# Raretés et cartes-méta : suivi et contrat

Branche `claude/raretes`. Commande : `coordination/PASSE_BUILDS_TOUS.md`, section Raretés. Lecteurs : `ui` et `multi`.

## Lire la rareté du round
- `round.RoundRarityId` (`string`) : `RAR_SILVER` (Griffonnée), `RAR_GOLD` (Gravée), `RAR_PRISMATIC` (Interdite). `null` au premier choix (arme, sort) et tant qu'aucun round n'est fini. Même valeur pour tous les joueurs, les 3 propositions et les 2 choix. Elle reste lisible jusqu'au choix suivant.
- Évènement `RoundEventKind.RarityRolled` (21), une fois par choix, juste avant `DraftOpened` : `AugmentationId` = l'id de la rareté, `PlayerId` = -1.
- La rareté **d'une carte proposée** se lit sur elle : `draft.Cards[i].rarity`. Elle peut différer de celle du round quand il manque des cartes : on complète avec le rang du dessous (ou du dessus s'il n'y a rien dessous). Afficher le vrai rang de la carte.
- Un **sort** proposé (`draft.Offers[i].Spell`) n'a pas de rareté ; `draft.Cards[i]` est alors `null`.
- Une relance (`TryReroll`) garde la rareté du round. Le bonus « une carte un rang au-dessus » ne sort plus : il contredisait la règle.

## Cartes-méta
- Champ `AugmentationDefinition.meta` (`MetaCardKind`, `None` pour les autres). Ce sont des cartes sans porteur (`transformation` = faux) : aucun écran « sur quelle action ? ». Elles agissent au moment du choix et **ne sont pas gardées** dans le build.

| Id | Nom | `meta` | Rang |
|---|---|---|---|
| `AUG_META_DRAFT` | Brouillon | `RoughDraft` | Griffonnée |
| `AUG_META_ERASE` | Rature | `Erasure` | Griffonnée |
| `AUG_META_MARKET` | Marché noir | `BlackMarket` | Gravée |
| `AUG_META_PLAGIARISM` | Plagiat | `Plagiarism` | Gravée |
| `AUG_META_REWRITE` | Réécriture | `Rewrite` | Gravée |
| `AUG_META_BLANK` | Page blanche | `BlankPage` | Interdite |
| `AUG_META_QUILLS` | Deux plumes | `TwoQuills` | Interdite |

## Ce qu'une carte-méta a donné ou effacé
- `round.GetDraft(playerId).Changes` : `IReadOnlyList<CardChange>`, dans l'ordre où c'est arrivé, vidée à l'ouverture du choix suivant. Champs de `CardChange` :
  - `Gained` : vrai = reçue, faux = perdue ;
  - `Card` (`AugmentationDefinition`, donc nom, rang, icône) ;
  - `Carrier` : l'action concernée, `Carrier.None` pour une carte du joueur entier ;
  - `Source` : la carte-méta ; `Pick` : 0 ou 1, le choix du round ;
  - `FromPlayerId` : le joueur copié par Plagiat, -1 sinon.
- Même chose en évènements, pour le réseau et le son : `RoundEventKind.CardChanged` (22), un par carte, juste après `DraftCardChosen` de la carte-méta : `PlayerId`, `AugmentationId` = la carte perdue ou reçue, `CardIndex` = `(int)Carrier`, `Amount` = 1 reçue / 0 perdue, `OtherId` = joueur copié ou -1.
- Quand un joueur humain prend une carte-méta en dernier, la phase `Draft` reste ouverte `RoundTuning.metaResultHold` secondes (2,5) pour qu'on lise le résultat. `draft.Finished` est déjà vrai ; `round.MetaHoldLeft` donne le temps restant (0 sinon).

## Partage avec `ui`
Je change les noms des raretés et j'ajoute les textes des 7 cartes dans `Resources/Texts/fr.json`. `ui` garde les couleurs et les bords (`frameColor`, `frameStyleId` des `RAR_*.asset`) et dessine les icônes `icon_meta_draft`, `icon_meta_erase`, `icon_meta_market`, `icon_meta_plagiarism`, `icon_meta_rewrite`, `icon_meta_blank`, `icon_meta_quills`.

## Changements de rang
- Tête chercheuse, Semis : Gravée → Griffonnée (document).
- Division, Satellites, Fusion : Gravée → Interdite (document).
- `AUG_PRISM_TITAN` : Interdite → Gravée. Que des chiffres (+50 PV, moins de recul, plus lent) : rien ne casse le jeu.
- `AUG_GLOBAL_TINY` : Gravée → Griffonnée. Deux petits chiffres, du niveau de Turbo.
- Les autres gardent leur rang.

## Règles précisées en codant
- « Au plus tard au 4e choix » = après le round 4 (`RoundTuning.prismaticRound`), seulement si aucune Interdite n'est encore sortie.
- L'évènement `PrismaticRound` part maintenant à chaque round Interdit. `MatchTexts.PrismaticRound` affiche encore « Round prismatique ! » : à renommer par `ui`.
- Bonus du premier éliminé : 4e carte ou relance gratuite, jamais plus « un rang au-dessus » (poids 0 dans `ROUND_TUNING`).
- Une carte qui n'a plus aucune place libre n'est plus proposée (elle était proposée et ne faisait rien).
- Les cartes-méta sortent au 2e choix : le 1er est réservé aux cartes d'un sort déjà possédé.
- Plagiat : le joueur en tête a le plus de rounds gagnés ; à égalité, au hasard parmi eux ; jamais proposé à celui qui est seul en tête. Il copie ce que le joueur avait à l'ouverture du choix, donc l'ordre des réponses ne change rien.
- Page blanche : une Interdite effacée donne une autre Interdite ; s'il n'y en a plus assez, le rang du dessous complète, pour rendre toujours le même nombre de cartes.
- Une carte-méta ne donne jamais un changement d'arme, un malus ou une fusion.

## Tests (EditMode, filtrés)
- `RarityTests` : 200 matchs à 4 joueurs × 5 rounds (même rareté, garantie), même graine rejouée 10 fois, complément, chaque carte-méta avec build vide, build plein et build mixte.
- Deux lancements : 270 verts sur 271 (le rouge, un test à la pioche trop petite, est corrigé et repassé au vert), puis 140 sur 141. Seul rouge restant : `CombosMatrixTests` (71 % de cases utiles pour 75 % demandés), déjà rouge sur `main` : la table produite est identique à celle de `main`. C'est le chantier de `gameplay`.
