# Conversation DA : identité du jeu

Responsable : conversation « DA : l'identité ». Dernière mise à jour : 2026-12-21.

## Décisions du client
- 2026-12-20 : **pas de backstory**. Party game casual façon Gang Beasts ou Party Animals : quatre combattants qui maîtrisent les armes et la magie se tapent pour savoir qui est le meilleur.
- 2026-12-20 : pas de système d'argent, peur de gonfler le scope. L'idée du « mage impayé » lui plaît comme blague ; le nom « Ardoise » non.
- Écartés : Sursaut et Pousse-toi, trop poussés.
- 2026-12-20 : **nom en anglais**. Mage Beef est le préféré du client jusqu'ici, pas encore validé. 6 autres noms anglais proposés dans `TEXTES.md` (tour 3), sans logo ; aucun trouvé sur Steam, itch.io ou le web.
- 2026-12-20 : il aimerait que le nom évoque le roguelike, une idée de répétition. 6 noms proposés (`TEXTES.md`, tour 4), avis DA : Mage Beef Again. Pas encore choisi.
- 2026-12-20 : il aime bien **Respell** et **One More Spell**, demande leur DA et un troisième nom du même style. Choix final pas encore fait.
- 2026-12-20 : **nom choisi : Respell.** Logo aux lettres de tailles différentes refusé (« trop bizarre »).
- 2026-12-21 : **logo choisi : la coupe** (`l3`).
- 2026-12-21 : **animation du logo validée** (coupe, puis glace, feu, foudre). Reste le son et l'intégration dans Unity.

## État
**Nom et logo choisis : Respell, logo « la coupe » (`docs/art/identite/logos/respell-coupe-*.svg`, icône `respell-coupe-icone-*.svg`, PNG dans `png/`).** Couleurs : haut `#F4EFE6` et bas `#86E6FF` sur fond sombre ; `#1B1528` et `#1583B5` sur fond clair. Police de départ : Dela Gothic One. Écartés : `l1` la lame, `l2` l'écho ; fichiers `respell-lame*`, `respell-echo*`, `respell-coupe*`, même page de choix. Refaire, dans `src/` : `uv run --no-project --with fonttools --with skia-pathops --with shapely python logos.py 6 && node png.mjs 6`, puis passer les écrans en jpg. Le titre de travail Canap'Rena n'a pas été remplacé dans le reste du dépôt. Enregistrement en ligne de la page pas testé.

### Logo animé (VALIDÉ par le client, 2026-12-21)
Vidéo de référence : `docs/art/identite/animation/respell-titre.mp4` (1920x1080, 60 i/s, 9,9 s, sans son). Version vivante sur la page. Prototype navigateur, rien dans Unity.

| Temps | Ce qui se passe |
|---|---|
| 0 à 0,26 s | le mot entier entre par la gauche, laisse trois images, freine |
| 0,58 s | il tremble un peu |
| 0,80 s | la lame traverse en 0,075 s, puis 0,10 s d'arrêt sur image |
| 0,90 s | les moitiés s'écartent trop puis se calent, le bas se colore de gauche à droite en 0,42 s, secousse |
| 1,75 s | « Appuie sur A pour te battre » |
| toutes les 3 s | la lame repasse plus fine, l'élément change : glace, feu, foudre |

Son à caler : arrivée à 0,26 s, lame à 0,80 s, élément à 0,90 s. Formes nettes à 15 i/s, sans texture ni flash plein écran. Code : `src/anim.js` (`dessine(ctx, t)`), moitiés séparées en tracés dans `src/logo.js` (écrit par `logos.py`). Refaire la vidéo : `cd docs/art/identite/src && node video.mjs` (15 s).

### Tour 5
**Tour 5 livré : Respell (`rs`, avis DA), One More Spell (`om`, déconseillé : « Just One More Spell » arrive sur Steam), Wand More Time (`wm`). Même page de choix, en attente du client.** Fichiers `respell*`, `one-more-spell*`, `wand-more-time*`. Refaire : dans `src/`, `python logos.py 5` (avec la commande `uv` ci-dessous) puis `node png.mjs 5`, puis passer les écrans en jpg. Les écrans lisent `map/planches/v3/` et `persos/planches-v5/`. Contrôlé : page en local sur bureau et mobile, boutons compris ; enregistrement en ligne pas testé.

### Tour 2 (page dans git, `359c973`)
**Tour 2 livré : 4 noms avec logo, 2 noms sans logo, un seul ton de textes. En attente du choix.** Détail : `docs/art/identite/TEXTES.md`.

| Id | Nom | Logo | Fichiers |
|---|---|---|---|
| `f` | Mages Fauchés (avis DA : celui-ci) | le mot fauché en deux ; icône : le chapeau coupé | `mages-fauches-*` |
| `d` | Sort de là | le bloc éjecte LÀ | `sort-de-la-*` |
| `b` | Mage Beef | Rouge et Bleu se rentrent dedans | `mage-beef-*` |
| `c` | Canap'Rena | quatre persos, un canapé, un de trop | `canaprena-*` |

- Sans logo : `r` Rude Mages, `g` Sale Sort. Textes en jeu : `t`.
- Page de choix : https://claude.ai/artifact/4uRgWa6pGP9eijAE6EdyEJ ; slug `1f9d4d66-f822-4941-afe8-75a7662bbe33` ; collection `choix`, champs `ref`, `choix` (`y` ou `n`), `note`. La page du tour 1 est dans git (`a0c3fba`).
- Logos : `docs/art/identite/logos/` (SVG) et `png/` (`.t.png` = fond transparent). Écrans titre : `planches/`.
- Tout refaire : `cd docs/art/identite/src && uv run --no-project --with fonttools --with skia-pathops python logos.py && node png.mjs 2`. Les écrans titre lisent des planches de `docs/art/map/planches/`, aucune map n'est choisie.
- Polices : Big Shoulders Display, Dela Gothic One, OFL 1.1 (`src/polices/LICENCES.md`).

## Contrôles
- 4 logos regardés en couleur, noir, blanc et icône. Nets à 32 px ; à 16 px seul le chapeau reste clair.
- Noms cherchés sur Steam, itch.io et le web. Pas de vérification juridique.

## Reste
1. Choix du client : le ton des textes. Nom et logo faits.
2. Vérification juridique du nom avant toute annonce (INPI, EUIPO, consoles, mobile, domaines).
3. Reprendre le ton dans l'UI, le lobby, les sons et le podium.
