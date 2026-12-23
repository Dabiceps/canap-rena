# Gameplay : suivi

## Contrat pour l'UI (socle des porteurs, KIT.md)

**Porteurs** : `Carrier` = `None, Strike, Dash, Parry, Spell1..Spell4` (`Carriers.Spell(slot)`, `Carriers.SpellSlot(c)`, `Carriers.Places(c)` = 3 / 2 / 1 / 3).

**Tirage** (`RoundController`, phase `Draft`) :
- Avant `StartMatch` : `ConfigureDraft(...)`, `ConfigureKit(armes, sorts)`, `SetDraftManual(id, true)`.
- `RoundNumber == 0` : choix de départ (arme puis premier sort). Ensuite : un choix après chaque round.
- `GetDraft(id)` → `PlayerDraft` : `Step` (`Weapon, Spell, Card, Carrier, SpellSlot, Done`), `Offers` (`DraftOffer` : `Card` **ou** `Spell` **ou** `Weapon`), `ChosenIndex`, `Finished`.
- `ChooseDraftCard(id, index)` : aux étapes `Weapon`, `Spell`, `Card`.
- `ChooseCarrier(id, porteur)` : aux étapes `Carrier` (carte à poser) et `SpellSlot` (sort à remplacer). `CancelCarrier(id)` revient aux offres.
- `ChoiceTimeLeft(id)` : temps restant de l'étape du joueur (8 s, puis 4 s pour le porteur ; au bout : première offre, première place libre, sort 4).
- `TryReroll(id)` à l'étape `Card`. `Cards[i]` est nul quand l'offre est un sort : lire `Offers`.
- Événements : `DraftOpened`, `DraftCardChosen` (index, id), `DraftCarrierChosen` (`CardIndex = (int)Carrier`, id), `Rerolled`.

**Qui peut prendre quoi** (pour griser) : `player.Kit.CanPlace(carte, porteur)`, `PlacesUsed(porteur)`, `FirstFree(carte)`, `carte.transformation`, `carte.accepts`.

**HUD** (`PlayerSimulation`) :
- `Kit.Weapon`, `Kit.Spell(0..3)`, `Kit.HasSpell(i)`, `Kit.Loadout(porteur)?.Instances` ; les cartes globales restent dans `Loadout`.
- `SpellCooldown(i)`, total : `Kit.Stats(Carriers.Spell(i)).Get(StatIds.SpellCooldown)`.
- `ParryCooldownRemaining` (total `Tuning.parryCooldown`), `DashCooldownRemaining`, `DashChargesLeft`, `IsParrying`.

**Événements de jeu** : `Cast` (`Amount` = emplacement 0-3), `ParryStarted`, `Parried` (`PlayerId` = pareur, `OtherId` = attaquant).

**Données** : `WeaponDefinition`, `SpellDefinition` (`id, nameKey, descKey, element`, chiffres, `shape`). `AugmentationDefinition.transformation / accepts`.

**Pas encore là** : les assets des armes et des sorts, et l'appel à `ConfigureKit` dans `MatchHost` (lots 3 et 4). En attendant, l'UI peut créer des définitions avec `ScriptableObject.CreateInstance`. Aucune carte existante n'est encore une transformation.

## Choix provisoires
- Parade : fenêtre ouverte = sorts renvoyés et frappes annulées ; les zones et les explosions passent. Ratée : aucune action 0,25 s, on peut bouger.
- Un sort paré revient avec les cartes posées sur la parade.
- Remplacer un sort ou changer d'arme garde les cartes du porteur.
- Carte-sort dans le tirage : la dernière des cartes, rounds 1 à 4, tant qu'un emplacement est libre.
- Clavier : parade F, sorts clic droit / A / E / R, frappe clic gauche (J et K restent en secours).
- Leurre : couleur du joueur. Orbes : 0,5 s, 200°/s. Blink : ne traverse pas le vide. Les éclats du Glacier ne relèvent pas de pilier (sinon boucle sans fin, trouvée par les matchs de bots).
- Événements : météores sur des cases au hasard, blocs montants = ligne de piliers temporaires, coupure = lumières baissées (la variante émissive peut manquer dans un build), bannière `OnGUI`.
- Bots : le vote du malus pèse 3 fois plus contre le porteur de la Couronne.

## Passe FEEL 1-2 et armes (2026-12-22)

**FEEL lots 1 et 2** (commit `14b3f16`) : temps écrits = temps réels (le pas de départ ne compte plus ; légère 0,04 / 0,10 / 0,22, dégâts au bon pas) ; tampon 0,16 s ; le dash annule préparation et retour d'un coup, jamais le coup (lourde : seulement après 0,22 s de retour) ; dash en 8 pas, `PlayerTuning.dashProfile` (30 m/s × 5, 24, 16, 10 = 4,00 m, exact quel que soit le pas) ; il va au bout au-dessus du vide puis on tombe tout de suite ; contre un mur de face (80 % bloqué pendant 2 pas) il s'arrête, i-frames coupées, recharge payée, événement `DashBlocked` ; sortie à 10 m/s stick poussé. Test existant modifié : `Dash_CoversItsDistanceInItsDuration` (0,15 → 0,16 s).
Tests : `FeelTests`. **Pas fait** : le saut visuel du dash côté présentation (HeroMotion lit encore `dashDuration`).

**Armes** (commits `5935b94`, `8fa84ab`) : assets `Resources/Kit/Weapons/WEAPON_*` (légère, lourde, dague, lance, arbalète, arc, disque), `KitCatalog`, `WeaponKind`. Plafond `PlayerTuning.maxHitDamage = 60` sur les coups d'arme (les tests qui tuent d'un coup `ApplyHit` restent valables). Les états suivent la force du coup d'arme (`TriggerArgs.Strength`). `MatchHost.useKit` (désactivé : activer quand l'écran de choix existe ; les touches debug du tirage marchent déjà).
Tests : `WeaponTests` (15).
Provisoire : recul de la lance 5 m/s pour la pointe et le manche (ARMES : 4 et 6) ; l'arc ralentit de 40 % sans différence de charge ; disque paré : pas encore de blocage de rappel ; disque et arc n'ont pas de modèle (formes simples côté présentation : **rien dessiné** pour les nouvelles armes, ni les carreaux, ni le disque).
**Pas fait** : cartes « changer d'arme », variantes prismatiques, « casse les caisses » vérifié seulement par code (pas de test), vibrations et lots FEEL 3 à 8, tir de l'arme par les bots (ils tapent seulement : l'arc fait des tirs rapides, le disque se rappelle au hasard).

## FEEL lots 3 à 8 (2026-12-22)
Commits : `1741cbd` (3 vibrations), `7cbb3ef` puis `42ec4eb` (4 arrêt sur image ; le premier figeait tout, corrigé selon FEEL §3), `23df955` (5 sons), `2f65b56` (6 chute), `62bc360` (7 prêt / refusé), `c76055f` (8 caméra, options, animation du dash).
Tests : `RumbleTests`, `HitStopTests`, `SoundGateTests`, `ShakeOptionsTests`, `FeelTests` (chute, prêt, toc). Tests existants modifiés : `PlayerSimulationTests.Falling_KillsThePlayer…` et `TerrainCollisionTests.WalkingOffTheArena…` (profondeur de mort 5 m -> 1,1 m), `WeaponTests.Light_ThirdBlowPushesHarder` (fenêtre de mesure plus longue à cause de l'arrêt).
Provisoire : sons « corps », « chute », « prêt » et « toc » reprennent les clips existants à d'autres hauteurs (aucun son neuf) ; durées d'arrêt = 20 ms jusqu'à 5 dégâts, 80 ms à 26, linéaire entre (FEEL : 20 / 40 / 80).
**Pas fait** : anneau de la victime ×1,5 et tremblement de la barre de PV (UI), corps blanc 50 ms, caméra directionnelle 0,10 m dans le sens du coup, ralenti de fin de round, vibrations dans le lobby et menu des options (`FeelOptions` existe, rien ne l'écrit), flash d'arme à la parade, mesure du saut visuel à chaque image (PlayMode), délai appui-image. `GameOptions.CameraShake` de la branche menus n'est pas lu : à relier quand les branches se rejoignent.

## Passe « tout combote » (2026-12-22)
**Fait** : (1) cartes en transformations posées sur un porteur (`transformation`, `accepts`, `spellForms` en données ; le kit refuse ce que la carte n'accepte pas ; choix auto provisoire = porteur qui a déjà la carte, sinon première place libre compatible). Frappe, arrivée de dash et parade déclenchent « à l'impact » comme un tir. (2) les 12 sorts de base (`Resources/Kit/Spells/SPELL_*.asset`, formes dans `SpellShapes.cs`, visuels placeholders = événements existants). (3) `docs/qa/COMBOS.md` écrit par `CombosMatrixTests` : chaque carte transformation sur chaque porteur (frappe, dash, parade, chacun des 12 sorts) change l'échange (✔) ou la carte refuse (✖) ; 149 lisibles, 316 refusées, 0 sans effet.
**Choix provisoires** : Souffle ne se répète pas tenu ; Poteau électrique = zone de choc (pas d'arc vers le joueur) ; Doublure tire avec le sort d'un autre emplacement (pas « le suivant ») ; mur = 3 m de piliers de travers ; zone et puits se posent sur l'ennemi le plus proche dans 20° sinon au bout de la portée ; les cartes disent les formes de sort acceptées (`spellForms` : projectile 1, zone-aire 2, zone 4, mur 8, puits 16, doublure 32, perforant 64) : Rebond, Boomerang, Tête chercheuse, Perforant, Rempart n'acceptent que le projectile simple, Poing/Éclat/Vampire etc. plus large ; Orbe et Pique (perforants) refusent Rebond/Boomerang/Tête chercheuse.
**Tests existants changés** : aucun dans cette passe (les modifs de règles précédentes sont dans les passes FEEL). `TransformationTests` : deux assertions passent de ELEM_FIRE/FROST sur le dash à DASH_TRAIL/DASH_MINE, parce que les éléments acceptent maintenant frappe, dash et sort.
**Pas fait** : binômes et builds aléatoires, bots avec 4 sorts et parade, cartes en plus (KIT §7), évolutions, événements, mélange d'éléments entre sorts (KIT §6), 10-15 cartes de liaison, cartes de changement d'arme, choix 3 armes sur 7, `MatchHost.useKit` encore éteint, écran « Sur quoi ? » de l'UI. `KILL_FIREWORK` refuse les zones (le sort de zone ne transmet pas l'élimination), à reprendre.

## Passe « moins de ✖ » (2026-12-22)
**Fait** : les cartes générales valent sur frappe, dash, parade et formes de sort sans projectile (85 % de cases lisibles, 0 ⚠). Mécanique : tag `CARRIERHIT` sur l'impact d'un porteur, `OnCarrierEffect` (enveloppe), `PulseEffect` (Écho = coup rond 0,35 s plus tard ; Boomerang = coup rond sur le lanceur 0,5 s plus tard), `HitNearestEffect` (Ricochet = l'ennemi le plus proche prend 60 %), `PierceBehindEffect` (Perforant = ligne derrière l'impact), Comète = zone au sol à l'impact ou traînée de dash, Fourche = éventail de tirs depuis l'impact, Gros calibre = stats de frappe / dash / fenêtre de parade (`StatIds.ParryWindow`) / taille du mur, Tête chercheuse = `StatIds.AimAssist` (frappe, dash, zones, puits), Œil du cyclone et Charge/Fourche déjà sur tous. Éléments, Vampire, Feu d'artifice : `contact` sur la carte, un toucher de `Tuning.contactDamage` (6) sur le trajet du dash, autour de la parade, dans le puits (toutes les 0,5 s). Formes de sort : `Burst` (cercle) en plus, `Orb` = projectile perforant (Pique, Orbe).
**Raisons des ✖** : écrites dans `refusalNote` de chaque carte et reprises par `docs/qa/COMBOS.md` ; le test échoue s'il manque une raison ou si moins de 75 % des cases des cartes générales font quelque chose.
**Choix provisoires** : le toucher du dash et de la parade fait 6 dégâts réels (donc Vampire soigne peu) ; Écho sur sort de zone = coup rond autour de l'impact, pas un relancement du sort ; Boomerang sur une zone ou une frappe = coup rond sur toi, pas un retour de la zone ; Tête chercheuse sur un sort de zone = la zone se pose sur l'ennemi le plus proche dans 50°.
**Tests existants changés** : aucun. Nouveaux : `CarrierRiderTests` (10).

## Passe « armes, éléments, cartes en plus » (2026-12-22)
**Fait** : (1) cartes d'arme `AUG_WEAPON_SWAP_*` (7, argent, round 2+, jamais l'arme en main ; l'arme change, les transformations restent, la variante prismatique est perdue, bonus argent offert ou +1 niveau si les 3 places de la frappe sont prises) et 6 variantes `AUG_WEAPON_*` (round 4+, seulement pour l'arme en main) : Traversée, Soulève-terre, Ombre cousue, Brochette, Fil tendu, Toupie. (2) Mélange des éléments dans la map : table `ElementMix.Rules` (6 sortes de lignes) + `GameplayWorld.Mix.cs` : un tir qui traverse une zone ou un puits prend ses éléments (le puits garde ceux des tirs qui le traversent), glace au sol laissée par le cercle de froid, feu + glace = vapeur (ralentit), foudre dans vapeur / glace / flaque = zone électrisée, feu sur un mur de givre = il fond en flaque, foudre près d'un mur de givre = zone électrique le long du mur. (3) Cartes KIT §7 : Peau de verre, Miniature, Corps à corps, Dos au mur, Sursis, Doublé, Chaos (globales) ; Tout ou rien, Retour de flamme, Grappin, Échange, Relais (transformations).
**Garde-fous** : Doublé ne se déclenche jamais depuis un de ses propres doubles ni depuis un tir de génération 1 ; Relais tire en génération 1 et ne relaie pas pendant un double ; la limite de 60 objets par joueur passe par `CreateProjectile` comme avant.
**Choix provisoires** : Ombre cousue = le même coup repart 2 s plus tard à 60 % où que soit la cible (pas de condition « dans le dos », pas d'ombre visible) ; Brochette = 0,6 s plus tard la cible est lancée à 5 m (pas de portage) ; Fil tendu = zone d'éclairs au point d'impact (pas de fil) ; Toupie ne recharge pas ; Traversée = 3e coup de la chaîne ; Soulève-terre = rangée de blocs de 6 m pendant 3 s ; le cercle de froid laisse maintenant un patch de glace 3 s (règle nouvelle) ; vapeur sans effet de cache ; Miniature n'agit pas sur la taille (présentation) ; Dos au mur = chaque 0,1 s on retire 0,1 s de recharge sous 30 % PV.
**Tests existants changés** : `SpellTests.FrostWall_StopsAShot` tire maintenant une pique de glace et non une boule de feu (le feu fait fondre le mur, règle voulue, testée dans `ElementMixTests`). Nouveaux : `WeaponCardTests` (9), `ElementMixTests` (9), `ExtraCardTests` (12).
**Pas fait** : Trio (disque à 3 disques, demande un changement de l'arme), Mèche (effet 1 s plus tard), Aimant à sorts (fusion des projectiles), Sangsue (= Vampire existant), carte liée « objet électrique relié à un mur » au sens strict (fait par proximité), évolutions, événements, cartes de liaison, bots avec les nouvelles cartes, écran « Sur quoi ? ».

## Passe « assemblage » (2026-12-22)
- Fusions dans l'ordre : main (rien), maps-reste (propre), menus-reste (conflit CameraShaker.cs : une seule source = `GameOptions`, `FeelOptions` n'est plus qu'une façade ; ma limite d'amplitude et ses règles gardées), sons-anim (conflit SfxPlayer.cs : 16 voix + 4 pour les pas, anti-doublon par cible, clips du héros en variantes, son « corps » = ancien clip `hit`, distinct de celui de l'arme).
- `MatchSettings.KitEnabled` (vrai par défaut) coupe le kit pour les vieux tests de match (`MatchTestBase.UseKit` = faux). `MatchHost.useKit` est vrai.
- Écran « Sur quoi ? » : même panneau du tirage, texte neutre (liste des actions avec leur bouton) ; entrée dans `MatchHost.ReadCarrierKeys/ReadCarrierPad`.
- Bots : 4 sorts en tournante, arc chargé (maintien puis relâche), arbalète, disque (lancer puis rappel quand planté), portée de frappe selon l'arme.
- `LobbySceneSmokeTests.Islot_…` : le lancement dépend du temps réel, pas des images (le mode batch rend des centaines d'images par seconde) ; l'attente est maintenant « jusqu'à 2 joueurs, 15 s max ». 3 passes d'affilée au vert.
- Tests changés : `LobbySceneSmokeTests` (attente), `RueMatchTests.Hero_Sounds…` (le sort est sur L1, plus sur R1), `BotMatchTests` (chemin de RUE.json), `MenuTests.Icons…` (badge généré pour les cartes sans dessin).

## Cartes restantes (claude/cartes-reste)
- Mèche : `GameplayWorld.Carriers.cs` (LightFuse/StepFuses, intercepte ApplyHit, cercle 1,1 m, ×1,6, 1 s, plafond 60, anneau via l'évènement FuseLit). Aimant : ApplySpellMagnet (le plus récent projectile du porteur mange les autres, jamais un autre aimant). Trio : MaxDiscs/DiscCount/RecallDisc.
- Tests changés : `CombosMatrixTests` (partenaire Multi pour l'aimant), `UiPlaceholderCaptureTests` (tirage raccourci en mémoire : le vrai dure 30 s).
- Un PlayMode complet a planté 3 fois (Unity « IPC stream … Upm not connected », pas un test) ; passé en deux morceaux : tout sauf RueMatchTests, puis RueMatchTests seul (7/7).

- 2026-12-23, cartes sur toutes les armes : 41 cases sans effet -> 0 sur 245 (`WeaponMatrixTests`, `docs/qa/COMBOS_ARMES.md`). Disque et tirs d'arc/arbalète passent par OnCast/OnImpact/bonus de frappe ; Éventail = 3 tirs ; Reflet par tir et disque (`ReflectProjectiles` avec centre) ; fenêtre de chaîne adaptée à l'arme (`PlayerSimulation`) ; Tête chercheuse en mêlée (`SeekDirection`). Tests changés : `WeaponCardTests` (Soulève-terre proposé avec toute arme).

## Sorts, premier lot de SORTS_V3 (claude/sorts-lot1-55c7bc, 2026-12-23)
**Fait** : Pic fendu, Vague, Tornade, Zigzag, Muraille, Vis-à-vis (`Resources/Kit/Spells`, formes dans `SpellShapes.cs`, un fichier `GameplayWorld.<Sort>.cs` par mécanique) ; passifs des 7 familles et jauge d'arme (`GameplayWorld.Passives.cs`, `PlayerSimulation.Passives.cs`) ; cartes Givre et Averse (`AugmentationDefinition.passive`) ; réaction Prise en glace (`ReactionTable`, `lockSeconds`) ; 2,5 s sans regel pour toute source (`StatusSet`) ; 3 sorts (L1, R1, R2), L2 pare aussi ; draft = les sorts `draftable` (8) ; fil de l'Éclair ; mode d'essai F6 (`docs/qa/ESSAI_SORTS.md`). Captures : `docs/qa/captures/sorts-lot1/` (`SpellLotCaptureTests`, variable `SPELL_CAPTURE`).
**Infrastructure** : `StrongMoment` = le moment fort d'un sort, où toutes ses cartes agissent ; `SpellForm.Moment` accepte toute carte de sort ; `SpellShape.CanRecast/Recast` = réappui.
**Réglages provisoires** :
- Pic : éclats de 0,2 m de rayon, 80 % des dégâts du pic. Vague : 5 bandes arrêtées séparément, s'arrête au vide. Tornade : dévie aussi les tirs du lanceur (120°/s), s'arrête aux blocs et au vide. Zigzag : +40 % de la base à chaque virage, cartes à chaque virage et à la fin. Muraille : blocs de 1 m, n'abrite plus dès qu'elle penche, 9 cases au plus par joueur, un seul moment fort par chute.
- Une parade fait passer Vague, Tornade et Muraille sans les renvoyer ; elle renvoie Pic et Zigzag.
- Vis-à-vis : apparaît plus près si 5 m est pris ou au-dessus du vide ; une ombre par joueur ; ses coups font 50 % des dégâts et du recul ; à l'arc, à l'arbalète et au disque elle envoie un tir simple (son disque ne revient pas).
- Éclair : la ligne part de l'endroit du lancer, même si le lanceur bouge. Ombre collée : la copie touche à 0,5 m près.
- Une carte d'élément de la même famille que le sort = version forte du passif (choix pour qu'aucune carte ne soit sans effet).
- Givre plein pendant les 2,5 s sans regel : reste à 2 marques. Prise en glace pendant ce temps : ne part pas, les deux états restent.
- Le Saut vaut pour tous les sorts de foudre, donc aussi les anciens (Orbe).
- Bots : ils réappuient sur Zigzag et Muraille toutes les 0,45 s et plus, sans viser finement.
**Tests existants changés** : `SpellTests` (compte des 12 sorts → les anciens sont gardés et le lot s'ajoute ; Éclair : touche après 0,25 s de fil et plus tout de suite ; Orbe : 4 dégâts de l'arc qui saute), `AugmentationsJ1Tests.AUG_ELEM_FROST_Values` (les chiffres du givre sont dans `PlayerTuning`), `Passe5ReactionTests` (4 réactions au lieu de 3, une peut n'avoir qu'un gel), `LamePathTests` (sort 3 sur R2), `BotMatchTests` (sorts du draft), `CombosMatrixTests` (5 sorts de plus ; scène : frappes pour Vis-à-vis, visée du mur pour Zigzag et Pic, cible fragile à portée, une poussée pour voir Averse).
**Pas fait** : cartes Gravats, Bourrasque, Hantise ; Brasier et Arc électrique gardent leur ancienne règle (pas de jauge) ; Brûlure qui se refile et ses 4 s ; 3e élément sur l'arme qui en remplace un ; carte d'élément garantie dans les deux premiers choix ; les autres réactions du §5 ; lame à la matière de l'élément ; sons et effets définitifs.
**Contrôleur des cartes** (`AugmentationValidator`) : une carte `passive` peut n'avoir ni valeurs ni effets ; un gel (`lockSeconds`) compte comme effet d'une réaction.
**Tests complets** : EditMode 728 verts, 1 échec, 1 ignoré sur 730 ; l'échec (`AugmentationData_PassesValidator`) est corrigé ensuite et revérifié seul avec les tests d'outils, sans relancer la suite. PlayMode 51 verts, 1 ignoré sur 52.
