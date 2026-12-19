# Conversation DA : map

Responsable : conversation « DA : la map ». Dernière mise à jour : 2026-12-20.

## Décisions du client
- 2026-12-20 : **les 3 premières directions (tour, souche, marées) sont abandonnées.** Elles avaient toutes la même forme : carré, 4 murs, centre surélevé. On repart de zéro. Seules contraintes : une DA propre à chaque map qui respecte la DA globale, et un lieu où la destruction en blocs a un sens. Pas de forme imposée. La map actuelle du jeu est un placeholder à remplacer. Il a cité les plateformes volantes comme exemple, en demandant de ne pas les reprendre.
- 2026-12-19, relayé par le superviseur : plus de morceaux de mur ni de reliques flottantes autour des persos. La map va avec des persos anime et magie, sans partager de motifs avec eux.
- Choix parmi les 4 maps : pas encore fait.

## État
**4 maps livrées, en attente du tri du client.** Point de départ de chacune : qu'est-ce qu'on casse, et qu'est-ce que ça change ?

| Map (id) | Forme | Ce qu'on casse | Ce qui rebondit | Fin de round proposée |
|---|---|---|---|---|
| Le barrage (`barrage`, avis DA) | arc en gradins, 3 étages | brique ; une brèche dans la digue lâche un torrent | blocs de pierre claire | la digue cède par les deux bouts |
| Le dragon enterré (`dragon`) | couloir en S dans une cage thoracique, poches fermées autour | la terre : map presque pleine au début, ouverte à la fin | os, incassables | la colline s'éboule par les bords |
| La rue des lanternes (`rue`) | deux rues en escalier, 2 m d'écart, maisons creuses entre les deux | murs et toits, pour couper d'une rue à l'autre | pas encore choisi | la rue du bas glisse, puis celle du haut |
| La main (`main`) | paume et 5 doigts au-dessus des nuages | l'argile ; un doigt coupé à la base tombe entier | bagues de jade, incassables | les doigts tombent un par un |

- Page de choix : https://claude.ai/artifact/UnMmNgMZcbByHsWUQNHWec ; collection `choix`, ids `barrage`, `dragon`, `rue`, `main` (choix et note) ; slug `e0fc02a9-4a53-4487-9f52-25feacb50709`.
- Planches : `docs/art/map/planches/v2/` (`-avant`, `-apres`, `-blocs`, `-gris`).
- Code : `src/monde.js` (grille de blocs de 1 m, casse, maillage lissé, matières peintes), `src/lieux.js` (les 4 maps). Tout refaire : `cd docs/art/map/src && bash shots-v2.sh <dossier absolu> [barrage dragon rue main]` (sort des PNG, à convertir en JPG).
- Anciennes directions : `planches/A-*`, `B-*`, `C-*`, `src/map.js`, `src/palettes.js`. Archives, ne plus s'en servir.

## Couleurs de sol (pour la conversation magie)
Provisoires tant que le client n'a pas choisi. Elles remplacent les sols A, B et C. Un sort se juge sur les couleurs à l'écran, mesurées sur les planches.

| Map | Matière du sol | À l'écran, au clair | À l'écran, à l'ombre | Autour de l'arène |
|---|---|---|---|---|
| Barrage | `#D3C6A8` | `#D5C39B` (`#EADBAF` au plus clair) | `#737872` | lac `#2A8291` environ, vallée `#4E7F6E` |
| Dragon, terre | `#D2BE9C` | `#E2C190` | `#747065` | plaine `#8FB7A8` à `#DCE8C8` |
| Dragon, herbe | `#8E9E58` | `#787646` (zone foncée) | non mesurée | |
| Rue (nuit) | `#B3A6B4` | `#E8A7AD` sous les lanternes | `#86729A` | nuit `#141C3A` |
| Main | `#DCCDB8` | `#CAA08B` | `#9D5C5E` | ciel `#5A5E9C`, nuages `#F3C9BC` |

- Cas difficiles à tester en premier : le vert sur l'herbe du dragon, le jaune sur la terre claire, le rouge sous les lanternes.

## Conséquences pour le GDD (à trancher par le superviseur avec le game designer)
- La mort subite en anneaux carrés et la couronne centrale de 4×4 ne collent plus à ces formes. Chaque map propose sa propre façon de rétrécir.
- Main : il faut que les blocs qui ne sont plus reliés au reste tombent. Fait dans les planches (`fall()`), pas vérifié dans le moteur du jeu.
- Barrage : l'eau qui passe dans une brèche est une mécanique à part, la plus chère des quatre. Dans la planche, la brèche est calculée mais le courant est posé à la main.
- Rue : il faut rendre un toit transparent quand un perso est derrière.

## Contrôles
- Faits à l'œil : chaque map vue intacte, cassée, en blocs et en gris ; sol, obstacles et rampes se distinguent sans la couleur ; page vue en large et en étroit.
- Faiblesses vues : les côtes du dragon passent parfois devant un perso, et aucune rampe ne mène encore sur ses buttes ; les toits de la rue cachent ; la paume est un peu nue.
- Pas faits : clic sur les boutons de la page en ligne, test daltonien, sorts sur les sols, équilibre et lignes de vue, budget dans Unity.
- Rendu three.js réglé pour ressembler au look C : ni capture d'Unity, ni assets de production. Persos posés : piste `K` de la v3, juste pour juger couleurs et taille.

## Reste
1. Tri du client.
2. Développer seulement les maps gardées : kit de blocs, états de casse, rebonds, rampes, sorts sur le sol, daltonisme.
3. Mettre à jour la bible §3 et §4 avec le superviseur.
