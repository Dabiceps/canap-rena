# Les cartes se voient sur tous les sorts : suivi

Branche `claude/builds-vue-tous`, ni poussée ni fusionnée. La boule de feu ne change pas (suivi : `builds-vue.md`). Ni `Gameplay/` ni `Core/` touchés.

## Où c'est (`Presentation/Magie/`)
- `MagicView.Cards.cs` : une carte = une idée, écrite une fois (`WearFive`, `WearHollow`, `WearSeek`...). La famille prête sa matière : `Bit` (un morceau), `Link` (un lien), `Burst` (un éclat), `Shine` (sa lumière). Nouvelle carte = une méthode `Wear...` ; nouvelle famille = une branche dans ces quatre.
- `MagicView.Dress.cs` : branche les sorts qui ne volent pas (Miroir, Muraille, Retour, Glaçon, Réacteur, Poudre, Éclair).
- La forme même du sort change aussi : `Sheet` (Vague coupée en cinq, creusée, courbée, en bec), `StandingBlock` (Muraille), `DrawSpike` (Pic en cinq pointes), `Whirls` (Tornade), `StrikeCards` (Éclair : la frappe est trop brève pour des marques autour).
- Charge creuse : l'événement n'a pas de famille. `HollowOf` la retrouve par la position de l'objet qui vient d'exploser, `HollowBurst` éclate dans cette matière. L'anneau s'arrête au rayon exact des dégâts. Le feu garde son explosion.
- Fusion : `Gulp`, 0,42 s, déclenché quand un tir en avale un autre ; le dessin de la boule reste le même.
- Un des 8 nouveaux sorts veut les marques : remplir une `Form` puis `Wear(ref form)`, après `ReadCards` à la première image.

## Foule
Au-delà de 10 objets à cartes, chacun ne montre plus que deux de ses cartes, puis une seule au-delà de 18 (`Told`). Toutes ensemble disent le build.

## À brancher après la fusion de `claude/builds-tous`
Sur `main`, seuls les tirs, la Tornade et la Muraille portent `Lineage`. Ailleurs l'enfant est deviné par sa taille (moins de 0,75 fois le sort). Après la fusion : dans `MagicView.Water.cs`, `MagicView.Shadow.cs` et `MagicView.Dress.cs`, passer `x.Lineage` à `ReadCards` à la place du `0`.
Le code compile contre `claude/builds-tous` (1a58036) ; il n'a pas tourné avec.

## Mesure (`Cards_FortyThings`, 40 à 41 objets, 1080p, Rue, éditeur en batch, une autre session Unity ouverte)
| Familles | nus | 4 cartes par joueur |
|---|---|---|
| glace, foudre, eau, ombre | 10,7 ms | 11,8 ms, 95 % sous 15,9, pire 24,9 |
| pierre, vent, glace, eau | 9,7 ms | 11,2 ms, 95 % sous 14,8, pire 23,3 |

Avant l'allègement de la foule, la première ligne coûtait 13,5 ms de plus avec cartes que sans. Le banc lance des tirs de chaque famille, pas 40 Vagues ou 40 Murailles. Aucune allocation (`Drawing_AllocatesNothing`).

## Planches : `docs/art/vfx/builds/tous/`
Une par sort (nu + 14 cartes, Rue), et `ruche.jpg` (12 sorts, 4 cas, autre sol). Images : `Cards_AreSeenOnEverySpell` avec `VFX_FILM`, `VFX_SPELLS`, `VFX_MIX`, `VFX_MAP=RUE,RUCHE`.

`fusion-et-eclair.jpg` : la fusion de deux boules (une image sur deux) et la frappe finale de l'Éclair ; `eclair.jpg` montre encore ses traits d'avant, plus fins (`Fusion_IsSeen`).

## Encore faible
- Poudre et Réacteur : Division, Charge creuse et Fourche se lisent, les autres cartes presque pas (fumée, sort bref).
- Tornade : Charge, Écho, Satellites et Laisse restent discrets ; la colonne nue est encore grise à distance.
- Muraille : Charge, Écho, Avalanche et Laisse discrets. Vis-à-vis : les morceaux d'encre sont petits depuis que leur liseré est parti.
- Gros calibre n'agrandit pas encore Miroir ni Glaçon : le moteur de `main` ne le fait pas.
