# Conversation DA : armes

Responsable : conversation « DA : les armes ». Dernière mise à jour : 2026-12-20.


## DÉCISION DU CLIENT, 2026-12-20 (remplace la v1)
- **v1 refusée** (étoffe, creux, carapaces) : « tu vas un peu loin ».
- **Une épée ressemble à une épée : une lame de métal et une garde.** On stylise cette lame et cette garde, sans en faire trop.
- **Style choisi : `E`, Large** (« elle est vraiment bien, pile comme je pensais »). `D` et `F` ne sont pas gardés.
- Il se garde le droit d'ajuster après ses playtests.

## v2 livrée, style Large choisi
Cadre et règles : `docs/art/armes/DIRECTIONS.md`. Sept armes par style : épée légère, épée lourde, dague, lance, arc, arbalète, grimoire.

| Id | Style | Lame | Garde |
|---|---|---|---|
| **`E` CHOISI** | Large | un tranchant, dos droit, bout coupé en biais | bloc d'acier, plaque à la couleur du joueur, crochet |
| `F` | Courbe | un tranchant, courbée, dos à crans | croissant ouvert vers la lame |
| `D` | Tendue | droite, deux tranchants, renflée avant la pointe | deux ailettes inégales en V |

- Persos des planches : base `N` « Taillé au pinceau » choisie par le client. Matières reprises d'elle.
- **Montré sur les planches choisies, sans confirmation à part du client** : à l'attaque, seul le tranchant s'allume, à la couleur de l'élément. Couleurs reprises de la magie validée (2026-12-20, `da-magie.md`) : « moyen » sur le tranchant (feu `#FF6A14`, glace `#78D2F4`, foudre `#A050FF`, magie pure `#5FE0AE`, pas encore montrée), filet « cœur » au centre (feu `#FFF1B8`, les autres blanc). Pointes de flèche et texte du grimoire : « moyen » seul. Planches `E` refaites, `D` et `F` non.
- Page : https://claude.ai/artifact/GTUuwQ1wEDS9cGxaC1HDHv (même lien que la v1) ; slug `7d2b9ea7-abdf-477e-a95a-956bea1da6a5` ; collection `choix`, ids `D` `E` `F` (avec note) et `d1` à `f7`.
- Planches : `docs/art/armes/planches-v2/`. Tout refaire : `cd docs/art/armes/src-v2 && python prep.py && bash shots.sh <dossier absolu>` (environ 1 min). `prep.py` recopie la base des persos : si `persos/src/base.js` change, il s'arrête sur un message au lieu de rendre de travers.
- Vérifié : toutes les planches regardées ; en noir, les 7 armes d'un style se distinguent, et les 3 styles aussi sur les lames.
- Retouches faites après le choix : plaque de garde et lacets plus larges, bague de couleur en bas des poignées et sur la hampe, dague un tiers plus longue, grimoire ouvert avec blocs d'acier sur le dos et les bords.
- Faiblesses : une épée tenue de profil montre encore peu la couleur du joueur en vue du jeu ; enregistrement des choix en ligne non testé.
- La page en ligne ne montre plus que le style Large ; D et F restent dans `planches-v2/` (rendus avant les retouches).

## Reste
1. Épée légère dans Blender, pour mesurer le coût avant les six autres : attend le feu vert du client.
2. Variantes et autres types d'armes, puis production dans le jeu (à lancer par le superviseur).

# Archive v1 (refusée)
Page `docs/art/armes/v1.html`, règles `DIRECTIONS-v1.md`, source `src/`, planches `planches/`.

## État
**3 directions livrées, 7 armes chacune, en attente du choix du client.** Règles et descriptions : `docs/art/armes/DIRECTIONS.md`.

| Direction | Règle | Couleur du joueur | Ce qui s'allume |
|---|---|---|---|
| `C` Les carapaces (avis DA : celle-ci) | l'arme est un insecte qui ouvre sa carapace pour frapper | les grandes plaques | ailes, joints, dards |
| `A` L'étoffe | une seule bande de tissu, souple dans la main, coupante au bout | le tissu | la doublure |
| `B` Le creux | un contour dont le trou se remplit de magie | le bord du trou | tout le trou |

- Dans chaque direction, dans l'ordre : épée légère, épée lourde, arc, arbalète, grimoire, lance, puis une arme à part (A marteau, B cerceau, C gantelets). Ids `a1` à `a7`, `b1` à `b7`, `c1` à `c7`.
- Toutes les armes ont deux états, repos et attaque, visibles depuis la caméra du jeu.
- 30 autres idées d'armes en une ligne, à cocher (`i1` à `i30`, ordre du tableau de `DIRECTIONS.md`). Aucune règle de jeu décidée.
- Page de choix : https://claude.ai/artifact/GTUuwQ1wEDS9cGxaC1HDHv ; collection `choix` (`choix` = `y` ou `n`, `note`) ; slug `7d2b9ea7-abdf-477e-a95a-956bea1da6a5`.
- Planches : `docs/art/armes/planches/`. Tout refaire : `cd docs/art/armes/src && bash shots.sh <dossier absolu> [A B C]`. `prep.py` recopie le kit des persos et y ajoute la laque et le mannequin (à relancer seulement si on veut la dernière version du kit).

## Contrôles
Planches regardées à l'œil. Silhouettes en aplat noir, à peu près à la taille du jeu :
- C : les 7 armes sont nettes.
- A : vrille et enroulée (épée légère et lance) se rapprochent quand elles sont petites.
- B : épée légère et épée lourde ont la même forme à deux tailles ; pleine lune et anneau se ressemblent.

Autres faiblesses vues : en rouge, la partie allumée se détache peu du tissu ou de la plaque ; l'arc de la mante est fin en vue de jeu ; la vue de jeu ne montre que 4 armes sur 7 (épée lourde, arc, grimoire, lance).

## Lien avec les autres sujets
- Magie (2026-12-20, transmis par la conversation magie) : le client a refusé la magie à la couleur du joueur. Chaque élément a sa couleur et sa texture, avec de la lueur. Les planches d'armes montrent encore la partie allumée à la couleur du joueur. **À trancher avec le client** : la partie allumée garde la couleur du joueur, ou prend celle de l'élément (la couleur du joueur reste alors sur le tissu, le bord du trou ou les plaques). Rien n'est changé en attendant.
- Map : testé sur les couleurs d'écran des 3 sols, soleil et ombre (`planches/sols.png`, colonnes A, B, C ; paramètre `sol=` de la vue `iso`). Les armes ressortent partout grâce au contour. Le plus faible : les armes jaunes sur le sol ocre de la Souche. Test fait sur des aplats, sans l'ombre portée ni l'assombrissement des persos. Les chevrons clairs du grimoire A sont devenus des lignes d'écriture, parce que le chevron veut dire « mur qui rebondit ».
- Persos : corps v2 sans reliques, utilisés comme mannequins. À refaire avec la nouvelle base.

## Décisions du client
Aucune pour l'instant.

## Reste
1. Retour du client : une direction, les armes gardées, les idées cochées.
2. Pousser la direction choisie : plus de types d'armes, poses de frappe, ouverture animée, test daltonien.
3. Budget de triangles non mesuré, ce ne sont pas des modèles de production.
