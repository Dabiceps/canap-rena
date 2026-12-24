# Sorts, lot 3 : contrat pour l'image et les gestes

Branche `claude/sorts-lot3` (worktree `sorts-lot1-55c7bc`). Chiffres : `docs/design/SORTS_V3.md`. Simulation seule : aucune image n'est faite ici.

## Lecture commune
Chaque sort a sa liste dans `GameplayWorld`, chaque objet hérite de `LotObject` : `Id`, `OwnerId`, `Carrier`, `Tags`, `Position`, `Direction`, `Launch`, `Lineage`, `Scale` (1 = la mère, 0,65 = son enfant), `Generation`, `Age` (secondes depuis sa naissance). Les cartes : `world.Players[OwnerId].Kit.Loadout(Carrier).Instances`.

Évènements communs : `Cast` au lancer (`SubjectId` = `Id`, `Amount` = emplacement 0-2) ; `SpellMoment` au moment fort (`SubjectId` = `Id`, `OtherId` = la personne touchée ou -1). Un enfant n'envoie pas de `Cast` : il apparaît dans la liste (`Generation` > 0).

Pour savoir quel sort parle dans un évènement : `world.Players[PlayerId].Kit.Spell(slot)?.id`, ou l'objet de même `Id`.

| Sort | id | Liste | Bouton |
|---|---|---|---|
| Collet | `SPELL_ICE_SNARE` | `Snares` (`SnareState`) | un appui |
| Gros caillou | `SPELL_SLIDER` | `Sliders` (`SliderState`) | un appui, puis on le frappe |
| Saute de vent | `SPELL_WIND_SHIFT` | `WindShifts` (`WindShiftState`) | un appui |
| Sosie | `SPELL_SHADOW_DOUBLE` | `Sosies` (`SosieState`) | un appui, puis n'importe quel autre sort |
| Déménagement | `SPELL_MOVE_OUT` | `Chunks` (`ChunkState`) | un appui, réappui pour lancer |
| Glisse | `SPELL_SURF` | `Surfs` (`SurfState`) | maintien |
| Retardataire | `SPELL_SHADOW_LATE` | `LateShadows` (`LateShadowState`) | un appui |
| Roulis | `SPELL_ROLL` | `Rolls` (`RollState`), et `Tilt` | maintien |

## Sort par sort
**Collet.** `Radius`, `ArmLeft` (> 0 : pas encore prêt, 0,6 s), `Armed`, `Remaining` (8 s). Toujours visible. Moment fort : le gel, avec `StatusLock` sur la victime. Geste : poser au sol devant soi.

**Gros caillou.** `Radius`, `Moving`, `Speed` (10, ou 16 après un coup fort), `Direction`, `Remaining`, `LastStrikerId` (-1 : jamais frappé). Pierre basse, on la traverse au repos. `SpellMoment` au choc. Coup reçu : évènement `Reflect` (`PlayerId` = le frappeur, `OtherId` = le précédent, `SubjectId` = `Id`, `Amount` = vitesse). Fin ou chute dans le vide : elle quitte la liste. Geste : poser, puis le coup d'arme normal.

**Saute de vent.** Le souffle agit tout de suite, l'objet reste 0,35 s pour l'image : `Radius` (6 m), `Direction`, `Changed` (combien de choses ont tourné), `Delay` (> 0 : un enfant qui n'a pas encore soufflé). Un `SpellMoment` par chose tournée, à sa place. Geste : balayer du bras vers la visée.

**Sosie.** `Facing`, `Remaining` (5 s), `Radius`. `SpellMoment` à la copie (`Direction` = visée), puis il disparaît. Cassé d'un coup : `ShadowBroken`. Même silhouette que Vis-à-vis, immobile. Geste : se décoller de son ombre.

**Déménagement.** `Phase` : `Crack` (fissure 0,25 s, `Position` = centre au sol), `Carried` (porté 2 s, au plus), `Flying` (le lancer). `Half` = demi-côté (1 m), `Height` = hauteur du dessus par rapport au sol, `Progress` 0-1 dans la phase, `Passengers` (ids). Les joueurs portés ont déjà leur vraie `Position` en hauteur. Trou : la case devient du vide 5 s, `TerrainChanged` avec `Amount` inchangé et `terrain.TemporaryAt(cx, cz) == TemporaryKind.Hole`. **Le trou doit se voir** : `ArenaBuilder.Sync` cache déjà les blocs gris, la rue (`StreetView`) est à vérifier. Au-dessus du vide, le morceau posé devient des cases `TemporaryKind.Slab` pendant 4 s. `SpellMoment` à l'atterrissage. Gestes : s'accroupir et arracher ; porter les bras levés ; lancer à deux mains.

**Glisse.** `Position`, `Direction`, `HalfWidth`, `Riders` (ids, 2 au plus), `Ghost` (vrai : une vaguelette sans surfeur, née d'une carte), `Remaining`. `world.SurfOf(playerId)` : non nul tant qu'on surfe. `SpellMoment` à l'arrêt, un par passager. Geste : genoux pliés, un bras devant.

**Retardataire.** `Facing`, `Progress` 0-1, `Path` (les points du trajet, pour le tracé au sol, de `PathIndex` à la fin), `Radius`. Il donne ses coups : `ShadowStrike` (`SubjectId` = `Id`), puis `SpellMoment` s'il touche. Cassé : `ShadowBroken`. Geste : un claquement de doigts ou un signe derrière soi.

**Roulis.** `Direction` (vers le bas de la pente), `Strength` 0-1 (0,4 s pour monter), `Remaining` (2,5 s), `Radius` (0 = toute l'arène ; > 0 = une petite pente locale née d'une carte). `world.Tilt` = la pente de l'arène entière, longueur 0-1 : multiplier par `GameplayWorld.RollDegrees` (3° au départ) pour l'angle. **Mal au cœur : pencher le décor ou la caméra, jamais les deux, et pas de roulis si l'option « moins de mouvements » existe.** `world.RollOf(playerId)` : non nul tant qu'on tient. `SpellMoment` quand la pente est au plus fort. Geste : planté, jambes écartées, les bras penchent avec le stick.

## Suivi (25 décembre, 00:50)
Les 8 sorts sont codés, au catalogue (`draftable: 1`), dans l'essai F6/F7, joués par les bots. Tests : `SpellLotTests.Lot3.cs` (simulation), `SpellLotCaptureTests.Lot3.cs` (vraie rue, manette).

**Précisions depuis la première version du contrat**
- Saute de vent : 6 `SpellMoment` au plus par souffle ; `Amount` = `Changed`. Au moins un, même si rien ne vole.
- Sosie : à la copie, la personne la plus proche de l'ombre (1,5 m) est touchée sans dégât (passif Ombre, cartes). `SpellMoment.OtherId` = elle, ou -1. 3 ombres copient au plus par sort. Il ne copie pas : Réacteur, Traînée, Glaçon, Retour, Glisse, Roulis, Déménagement, ni un autre sort d'ombre ; il attend alors le suivant.
- Roulis : au plus fort de la pente, la personne la plus proche (8 m) est touchée sans dégât (passif Vent, cartes).
- Déménagement : trou de 2 à 4 cases ; pas de sol devant = rien, bouton rendu en 0,5 s. Il s'arrête aux murs. S'il retombe sur un de ses trous, il le rebouche. Le trou a un aplat sombre provisoire (`TemporaryBlockPool`, matière `Hole`) : à remplacer par l'image finale, ne pas dessiner les deux.
- Retardataire : au plus une série de copies par ombre.

**Cartes** : `SpellShape.Refuses(cardId)` (nouveau, lu par `PlayerKit.CanPlace`) retire une carte qui ne ferait rien. Sosie et Saute de vent refusent Relais, Vampire et Feu d'artifice (aucun dégât propre) ; Glisse refuse Averse (elle est déjà d'eau). Toutes les autres cartes acceptées changent quelque chose, sauf trois qui demandent autre chose qu'un lancer (Réaction en chaîne, Aimant à sorts, Œil du cyclone : les deux premières veulent une autre carte ou un autre tir, la troisième attend 4 s).

**À voir** : un contact sans dégât (Saute de vent, Sosie, Roulis) fait quand même le flash blanc du coup reçu. À garder ou à adoucir côté image.

**Tête chercheuse** : Collet et Sosie avancent vers le plus proche, Gros caillou et Glisse tournent, les tirs renvoyés par Saute de vent cherchent, Déménagement vise quelqu'un, Retardataire se tourne vers qui est là, Roulis fait glisser les gens les uns vers les autres.

**Réglages rapides** : `GameplayWorld.RollDegrees` (3°, image seulement), `tiltSeconds`, vitesse et durée dans `SPELL_ROLL.asset`. Les autres chiffres sont dans les fiches `Resources/Kit/Spells/`.

**Fusion avec `claude/builds-tous`** (conflits attendus, petits)
- `SpellShape.cs` : `MakesChildren` et `SpawnChild` sont copiés mot pour mot, garder une seule fois ; garder `Refuses`.
- `CopyStandingSpell` : garder leur version entière (la mienne n'ajoute qu'une ligne au-dessus de l'ancienne).
- `LiveInLaunch` : garder la leur, avec `return n + LiveInLot3(launchId);` à la fin.
- `RecastSpell` : garder les deux lignes, **`EchoLot3` avant `RecastStanding`**, sinon l'Écho d'un sort du lot 3 naît décalé.
