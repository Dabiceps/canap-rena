# Conversation DA : map

Responsable : conversation « DA : la map ». Dernière mise à jour : 2026-12-20.

## Décisions du client
- 2026-12-20 : **les 3 premières directions (tour, souche, marées) sont abandonnées.** Elles avaient toutes la même forme : carré, 4 murs, centre surélevé. On repart de zéro. Seules contraintes : une DA propre à chaque map qui respecte la DA globale, et un lieu où la destruction en blocs a un sens. Pas de forme imposée. La map actuelle du jeu est un placeholder à remplacer. Il a cité les plateformes volantes comme exemple, en demandant de ne pas les reprendre.
- 2026-12-19, relayé par le superviseur : plus de morceaux de mur ni de reliques flottantes autour des persos. La map va avec des persos anime et magie, sans partager de motifs avec eux.
- 2026-12-20 (retour) : « magnifiques », il les garde, mais il les veut **plus grandes** (des augmentations donneront des sorts énormes, il faut la place d'esquiver), avec **3 maps de plus, pour arriver à 6**. La **verticalité** était dure à lire sur les deux premières (barrage, dragon), bonne sur la rue.
- Il a parlé de 3 maps alors qu'il y en avait 4, sans clic sur la page : les 4 sont agrandies, il y en a donc 7, à lui d'en enlever une.
- 2026-12-20 (décision) : **on garde les 7**, le tri se fera en playtest. Son doute : sur l'épave et la ruche, détruire n'a pas beaucoup d'intérêt. Il a ensuite relativisé : la destruction n'est pas la mécanique principale, c'est un plus.
- À regarder en playtest : est-ce qu'on casse par envie sur l'épave et la ruche, et est-ce que ces maps restent bonnes quand personne ne casse rien ?

## État
**7 maps validées par le client pour un essai en jeu : on garde les 7.** Point de départ de chacune : qu'est-ce qu'on casse, et qu'est-ce que ça change ?

| Map (id) | Surface au sol, murs et trous compris | Forme | Ce qu'on casse | Ce qui rebondit | Fin de round proposée |
|---|---|---|---|---|---|
| Le barrage (`barrage`) | 820 m², environ ×2 | arc en gradins, 3 étages | brique ; une brèche dans la digue lâche un torrent | blocs de pierre claire | la digue cède par les deux bouts |
| Le dragon enterré (`dragon`) | 995 m², environ ×1,6 | couloir en S dans une cage thoracique, buttes à creuser, rampes | la terre | os, incassables | la colline s'éboule par les bords |
| La rue des lanternes (`rue`) | 814 m², environ ×1,5 | deux rues en escalier, 2 m d'écart, maisons creuses entre les deux | murs et toits | cloches de bronze | la rue du bas glisse, puis celle du haut |
| La main (`main`) | 708 m², environ ×2,9 | paume à buttes et 5 doigts au-dessus des nuages | l'argile ; un doigt coupé à la base tombe entier | bagues de jade, incassables | les doigts tombent un par un |
| La ruche (`ruche`, nouvelle) | 998 m² | 13 chambres presque toutes fermées | murs de cire : on fait ses portes | cocons laqués | les chambres du bord se détachent |
| L'épave (`epave`, nouvelle) | 752 m² | coque pointue, pont et cale 3 m dessous | le pont, sous les pieds | cabestans de cuivre | la coque casse par les deux bouts |
| La carrière (`carriere`, nouvelle) | 941 m² | spirale en creux, 1 m par marche | les corniches d'ardoise | bouquets de cristal | les tours du haut s'effondrent |

- Pour comparer, la map actuelle du jeu fait 14 × 14 m, soit 196 m².
- **Règle de hauteur, la même partout** : plus haut = plus clair, murs foncés, liseré clair au bord d'une chute, ombre au pied d'un mur, rampes en barres claires. Elle est tirée de la grille (`relief()` dans `monde.js`), donc elle suit aussi la casse. À reprendre dans Unity.
- Page de choix : https://claude.ai/artifact/UnMmNgMZcbByHsWUQNHWec ; collection `choix`, ids du tableau (choix et note) ; slug `e0fc02a9-4a53-4487-9f52-25feacb50709`.
- Planches : `docs/art/map/planches/v3/` (`-avant`, `-proche`, `-apres`, `-sorts` : 5 disques de 3 m de rayon, le double de l'explosion de base). `planches/v2/` : les 4 maps avant agrandissement.
- Code : `src/monde.js` (grille, casse, maillage, matières, hauteur, recherche de rampes), `src/lieux.js` (les 7 maps). Tout refaire : `cd docs/art/map/src && bash shots-v3.sh <dossier absolu> ["maps"] ["vues"]` (PNG, à convertir en JPG).
- Directions abandonnées (tour, souche, marées) : `planches/A-*`, `B-*`, `C-*`, `src/map.js`, `src/palettes.js`. Ne plus s'en servir.

## Couleurs de sol (pour la conversation magie)
Provisoires tant que le tri n'est pas fini. Mesurées à l'écran sur les planches v3 ; elles remplacent les valeurs d'avant.

| Map | Sol haut ou éclairé | Sol bas | Autour de l'arène |
|---|---|---|---|
| Barrage | `#DDC99B` | `#BAA98C` | lac `#2A8291` environ, vallée `#4E7F6E` |
| Dragon | herbe `#B9BA61` | terre `#B58E69` | plaine `#8FB7A8` à `#DCE8C8` |
| Rue (nuit) | `#BD8D9E` près des lanternes | `#7D7AAD` | nuit `#141C3A` |
| Main | `#E2B89E` | `#EBBEA0` (zone claire) | ciel `#5A5E9C`, nuages `#F3C9BC` |
| Ruche | murs `#F0C3A6` (matière) | `#815E74` | arbre `#12302E` |
| Épave | pont `#BA916B` | cale à l'ombre `#3E3031` | dunes `#C9694F` à `#F0B48A` |
| Carrière | `#B8BFC5` | `#969EB1` | automne `#8A5B3A` à `#D99A52` |

- À tester en premier : le feu sur l'épave (pont et dunes orangés), la glace sur la carrière (sol bleu gris clair), la foudre violette sur la rue et la ruche.

## Objets posés : la règle « fabriqué » (les 7 maps)
Demandé par le client après avoir joué la rue : du clean, des contours bien définis. Planche : `docs/art/map/planches/v3/objets.jpg`. Géométrie exacte, en mètres : `docs/art/map/src/objets.js`.

**Le terrain est peint et fondu, les objets sont fabriqués.** Ce contraste dit aussi ce qui est un objet.
1. **Forme** : pièces séparées (cadre, panneau, coin), jamais passées par le maillage lissé des voxels. Détails en vrai relief, 6 cm au moins ; rien de plus fin, ça ne se voit pas à la caméra.
2. **Arêtes** : faces plates, normales franches, chanfrein de 2 à 4 cm, environ 1,5 fois plus clair que la face. Pas de coin arrondi, pas de gros liseré blanc.
3. **Matière** : un aplat par pièce, 3 tons d'ombre nets. Ni texture peinte, ni bruit, ni reflet blanc.
4. **Contour** : `#1E1730`, 1,7 px en 1080, épaisseur constante à l'écran, sur chaque pièce principale. Normales soudées pour la coque, sinon elle s'ouvre aux coins.
5. **Lumière** : les lanternes n'éclairent les objets qu'à 45 %, sinon le bois vire au jaune du joueur ou à l'orange des sorts.
6. **Code de jeu** : ça casse = assemblé, joints et lattes visibles. Ça rebondit = rond, massif, deux bandes claires. Décor sans collision = fin.

| Objet | Forme | Couleurs |
|---|---|---|
| Caisse | 0,94 m dans sa case de 1 m. Cadre de 13 à 15 cm, panneaux en retrait d'environ 5 cm, couvercle à 3 lattes qui déborde, 4 coins de fer en haut | cadre et lattes `#A5806F`, panneaux `#7E5C52`, fer `#3B4468` |
| Caisse longue | la même, prolongée : 6 lattes, un montant au milieu, 6 fers. Jamais étirée. Pas de sangles ni de serrure : elle ressemblerait à un coffre à ouvrir | idem |
| Cloche | rayon 0,98 m, hauteur 1,85 m. Lèvre, jupe, deux bandes en saillie de 7 cm, 10 bossages entre les deux, épaule en marche, anse carrée de 3 pièces | bronze `#40717F`, bandes et bossages `#8FB4BC`, anse `#3B4468` |
| Lampadaire | 2,5 m. Socle de pierre à 2 marches, poteau carré de 13 cm, cage à 4 montants, vitres en retrait, toit à 4 pans qui déborde | pierre `#8E86A6`, fer `#3B4468`, toit `#41658C`, vitres `#FFE3B5` |
| Lanterne | 58 cm de large, 8 pans, un cerclage au milieu, coiffes étroites pour que le papier se voie du dessus. Contre un mur : la tête du lampadaire, en plus petit | papier `#FFE3B5`, une sur trois `#F7B98A`, jamais le jaune du joueur ; fer `#3B4468` |

- Les autres maps gardent les 6 points et changent seulement de matière : pierre taillée (barrage), bois et cordage (épave), laque (ruche), etc. L'os, le cristal et l'argile restent des formes naturelles, mais à facettes franches et avec le contour.
- Vu en 3D dans la rue, de près et au plus large. Pas fait : Unity, versions des 6 autres maps, état cassé (dans la planche « après », la rue montre encore les anciennes caisses).

## Conséquences pour le GDD (à trancher par le superviseur avec le game designer)
- La mort subite en anneaux carrés et la couronne centrale de 4×4 ne collent plus à ces formes. Chaque map propose sa propre façon de rétrécir.
- Main : il faut que les blocs qui ne sont plus reliés au reste tombent. Fait dans les planches (`fall()`), pas vérifié dans le moteur du jeu.
- Barrage : l'eau qui passe dans une brèche est une mécanique à part, la plus chère de toutes. Dans la planche, la brèche est calculée mais le courant est posé à la main.
- Rue et épave : les toits cachent les persos derrière, le pont cache ceux de la cale. Le GDD prévoit déjà des blocs transparents devant un joueur ; à étendre à ces cas.
- Taille : caméra au plus large, un perso de 2 m fait 42 à 54 pixels de haut sur une image de 1080. Le cadrage automatique du GDD, qui se rapproche quand les joueurs sont proches, devient indispensable.
- Traverser la plus longue map (environ 50 m) prend un peu plus de 8 s à 6 m/s : la durée des rounds est à revoir en playtest.

## Contrôles
- Faits à l'œil : les 7 maps vues entières, de près, cassées et avec 5 sorts géants ; barrage et dragon rendus en gris (les étages se lisent sans la couleur) ; page vue en large et en étroit.
- Faiblesses vues : la main reste la plus serrée avec de gros sorts ; les côtes du dragon passent parfois devant un perso ; sur la carrière, les murs proches de la caméra ne se voient pas, seul le liseré indique la chute.
- Pas faits : clic sur les boutons de la page en ligne, test daltonien, vrais sorts sur les sols, équilibre et lignes de vue, budget dans Unity (les maps font 4 à 5 fois la surface de l'actuelle).
- Rendu three.js réglé pour ressembler au look C : ni capture d'Unity, ni assets de production. Persos posés : piste `K` de la v3, à remplacer par la base choisie.

## Reste
1. Tri du client.
2. Développer seulement les maps gardées : kit de blocs, états de casse, rebonds, rampes, sorts sur le sol, daltonisme.
3. Mettre à jour la bible §3 et §4 avec le superviseur.
