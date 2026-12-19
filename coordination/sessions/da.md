# Conversation DA : persos

Responsable : conversation « DA ». Dernière mise à jour : 2026-12-19.

## État
Étape 1 livrée, **en attente du choix du client** : 3 directions pour le groupe des 4, en idées et silhouettes (pas de polish).

- Page de choix (privée) : https://claude.ai/artifact/F9mrnw9E57uPQ7hdV8AEmA ; choix lus dans la collection `choix` (ids `A`, `B`, `C`, `A1` à `C4`, `gabarit`), slug `72998952-ed95-47cb-9480-1859be07322d`.
- Planches : `docs/art/persos/planches/` (groupe, jeu, silhouettes, unique, unique-silhouettes par direction).
- Source : `docs/art/persos/src/`. Tout refaire : `cd docs/art/persos/src && bash shots.sh <dossier absolu>` (Chrome installé, three.js par CDN, rien à installer).

| Direction | Massif | Élancé | Moyen | Petit et vif |
|---|---|---|---|---|
| A. Un bout de l'arène arraché | pan de mur à chevrons | demi-arche | escalier sur le bras | cloche en capuchon |
| B. L'armure rembourrée (avis DA : celle-ci) | accoudoirs en épaulières | dossier à oreilles | abat-jour et plaid | pouf éventré à ressorts |
| C. Le vide leur a pris un morceau | bras de cristal géant | jambes en lames | corps coupé en deux | dos en éclats |

## Contrôles
Part de la surface visible à la couleur du joueur, mesurée en vue de jeu (caméra à 50°), ordre massif, élancé, moyen, petit :

| | 4 gabarits | Gabarit unique |
|---|---|---|
| A | 30, 32, 50, 54 % | 31, 31, 50, 51 % |
| B | 54, 38, 48, 42 % | 59, 37, 48, 44 % |
| C | 57, 49, 55, 53 % | 63, 42, 55, 55 % |

La cible est d'environ 30 % : B et C sont nettement au-dessus, à redescendre sur la direction choisie. Silhouettes à 64 px (épée comprise) jugées distinctes à l'œil dans les 3 directions ; les plus faibles : le moyen de C (la coupure du corps ne se voit pas) et le petit de A (la cloche fait capuche). Les 15 images ont été ouvertes et regardées.

## Décisions du client
2026-12-19, après la v1 (retour en chat) :
- **A est la meilleure des trois** : il aime la tête des persos et l'idée des murs. **B refusée** (« vraiment pas ouf »). **C** : il comprend l'idée mais n'est pas fan.
- Aucune des trois n'est la fantasy qu'il imagine : trop « chevalerie ». Il veut de la **fantasy animée, anime japonais / dessin animé, avec plus de magie**, une magie **adulte**, pas enfantine.
- Les 4 persos sont trop différents entre eux. Il veut **un gabarit commun** : des humanoïdes, homme et femme, déclinés en **recolors et reskins**. Les 4 gabarits sont donc abandonnés.

## Points à savoir
- Rendu des planches : three.js, réglé à l'œil pour ressembler au look C. Ce n'est pas une capture d'Unity.
- Les planches ne sont pas des modèles de production : pas de rig, pas de dépliage, budget de triangles non mesuré.
- Le GDD §2.3 décrit encore un seul perso trapu de 1,2 m ; les planches suivent la bible (adulte, 6,5 à 7 têtes), donc des persos de 1,5 à 2,1 m pour des blocs de 1 m. Échelle à trancher avant le passage dans Unity.
- Couleurs des joueurs : celles de la bible, toujours provisoires. Elles ne sont pas liées à un perso.

## Reste
1. Choix du client : direction, persos à récupérer dans les autres, 4 gabarits ou gabarit unique.
2. Développer à fond la direction retenue : vues face / dos, visages, matières, couleur ramenée vers 30 %, test des 4 couleurs sur chaque perso et test daltonien.
3. En tirer les principes pour la DA d'UI v3 et mettre à jour la bible §2.
