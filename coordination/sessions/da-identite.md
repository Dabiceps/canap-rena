# Conversation DA : identité du jeu

Responsable : conversation « DA : l'identité ». Dernière mise à jour : 2026-12-20.

## État
**3 identités livrées, en attente du choix du client.** Histoire, nom et logo se choisissent séparément. Détail et recherche des noms : `docs/art/identite/TEXTES.md`.

| Id | Identité | Histoire en bref | Ton | Va le mieux avec (sans choisir) |
|---|---|---|---|---|
| `s` | Sursaut (avis DA : celle-ci) | 4 rêves dans la tête d'un géant endormi, un seul sera retenu ; l'arène tombe quand il se réveille | calme, une phrase | persos v3 K ou v4 M, map main géante, magie la Meute |
| `a` | Ardoise | 4 magiciens endettés se battent dans ce que la prêteuse a saisi ; elle reprend le sol | poli et sec | persos v4 N, map rue, magie l'Entaille |
| `p` | Pousse-toi | 4 immortels, une seule place assise, en haut d'une tour qui tombe | colocataires de mauvaise foi | persos v4 M ou v2, map tour, magie le Vif |

- Noms : `s1` à `s4`, `a1` à `a4`, `p1` à `p4` (ordre de `TEXTES.md`, « Canap'Rena » = `p2`). Logos : `sL1`, `sL2`, `aL1`, `aL2`, `pL1`, `pL2`.
- Page de choix : https://claude.ai/artifact/4uRgWa6pGP9eijAE6EdyEJ ; slug `1f9d4d66-f822-4941-afe8-75a7662bbe33` ; collection `choix`, champs `ref`, `choix` (`y` ou `n`), `note`.
- Logos : `docs/art/identite/logos/` (SVG) et `png/` ; `.t.png` = fond transparent. Écrans titre : `planches/`.
- Tout refaire : `cd docs/art/identite/src && uv run --no-project --with fonttools --with skia-pathops python logos.py && node png.mjs`. Les écrans titre lisent des planches de `docs/art/map/planches/`.
- Polices : Anybody, Big Shoulders Display, Dela Gothic One, toutes OFL 1.1 (`src/polices/LICENCES.md`).

## Contrôles
- Les 6 logos regardés en couleur, en noir, en blanc et en icône. Lisibles jusqu'à 32 px ; à 16 px, les traits d'Ardoise 2, le géant et le siège ne sont plus que des taches.
- Noms cherchés sur Steam, itch.io et le web. Pas de vérification juridique.

## Décisions du client
Aucune pour l'instant.

## Reste
1. Retour du client : une identité, un nom, un logo.
2. Vérification juridique du nom choisi avant toute annonce (INPI, EUIPO, consoles, mobile, domaines).
3. Décliner le ton choisi dans l'UI, le lobby, les sons et le podium.
