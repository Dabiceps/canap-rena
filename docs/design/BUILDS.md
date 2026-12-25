# Les builds : les cartes transforment le sort et s'enchaînent

Statut : **à coder en premier essai, pas encore joué.** Demande du client du 2026-12-24. Remplace `ROGUELITE.md` (règles de partie et transformations : refusées) et `KIT.md` §4 pour le nombre de places.

## Ce que le client veut
« Quelle que soit la game, ma boule de feu elle sera toujours pareille. » Il veut qu'elle explose en d'autres boules de feu, que le build devienne n'importe quoi comme dans The Binding of Isaac, et que la liberté vienne de **comment les augmentes marchent entre elles**.

## Pourquoi ça ne marche pas aujourd'hui (vérifié dans le code)
1. **Les enfants sont vides.** Un tir né d'un impact est un tir simple (`Spawn` : « what is born from an impact is a plain shot »).
2. **Rien ne s'enchaîne.** Division, Fourche et Écho n'agissent que sur le tir de départ (`maxSourceGeneration: 0`).
3. **3 places par sort.**
4. **L'image ignore les cartes.** `MagicView` ne lit pas les cartes du sort.
5. **Trop peu de cartes.** Une par round, réparties entre frappe, dash, parade et 3 sorts.

La table `COMBOS.md` est verte parce qu'elle essaie chaque carte **seule**. Elle ne dit rien des mélanges.

## Les règles
1. **Un enfant hérite de toutes les cartes.** Une boule née d'une division rebondit, cherche, sème et explose comme sa mère.
2. **Chaque carte agit une fois par lignée**, à chaque génération où elle n'a pas encore agi. Division puis Écho donne un écho qui se divise. Aucune carte ne se relance elle-même, donc une chaîne finit toujours.
3. **Aucune limite de places** sur les sorts et l'arme. Jamais deux fois la même carte sur le même porteur : la variété vient du mélange, pas de l'empilement.
4. **Une carte ne connaît pas les autres.** Elle agit sur un moment du sort : départ, vol, contact, fin. Aucun mélange codé à la main.
5. **Le mélange se voit avant de toucher** : chaque carte ajoute sa marque à l'objet qui vole (forme, taille, satellites, trajectoire).

## Garde-fous
- Un même lancer enlève **60 points de vie au plus à une même personne**, toutes ses boules comprises. Le chaos se voit, il ne tue pas d'un coup.
- 40 objets vivants au plus par lancer. Au-delà, les nouveaux ne naissent pas ; on ne supprime jamais un tir en vol.
- Un enfant fait 65 % de la taille et 50 % des dégâts de sa mère, et s'arrête sous 25 % de la taille d'origine.
- 60 images par seconde avec 4 joueurs aux builds chargés.

## Le rythme
- Après chaque round : **2 cartes** au lieu d'une, 3 propositions à chaque fois. La première s'adresse à un sort que tu as déjà, la seconde est libre.
- Toutes les cartes et toutes les familles peuvent sortir. Le tirage réduit disparaît.
- La carte dit ce qu'elle fait à **ton** sort, avec ce qu'il a déjà : « Ta boule se divise en 5. Chaque morceau rebondira aussi. »

## Les cartes du premier essai
Refaites, plus franches :

| Carte | Sur la boule de feu |
|---|---|
| **Division** | là où elle finit, elle éclate en **5 vraies boules de feu** |
| **Charge creuse** | grosse explosion à chaque fin, enfants compris |
| **Ricochet** | rebondit 3 fois sur murs, blocs et personnes |
| **Fourche** | part en 3 |
| **Écho** | repart toute seule 0,4 s après |
| **Tête chercheuse** | tourne franchement vers le plus proche |
| **Boomerang** | revient vers toi et retouche au passage |
| **Gros calibre** | deux fois plus grosse, plus lente |

Nouvelles :

| Carte | Sur la boule de feu |
|---|---|
| **Avalanche** | grossit tant qu'elle roule, et emporte les caisses |
| **Semis** | lâche une petite boule sur le côté tous les 2 m |
| **Satellites** | ne part pas : tourne autour de toi. Relancer le sort envoie tout |
| **Laisse** | tu la diriges en vol avec la visée |
| **Pluie** | monte, puis retombe là où tu vises, en 3 fois |
| **Fusion** | deux de tes boules qui se touchent en font une plus grosse |

Ces six cartes agissent sur les 21 sorts, chacune à la façon du sort : la Muraille tombe où tu vises (Laisse), le Collet grossit tant qu'il attend (Avalanche), l'Éclair s'entoure de trois petits éclairs (Satellites). Fusion donne aussi un jumeau au lancer : il rejoint le sort et le grossit.

Exemples à obtenir sans code spécial :
- **Division + Ricochet + Semis** : cinq boules qui rebondissent partout en semant.
- **Satellites + Fourche + Avalanche** : trois boules qui grossissent autour de toi, puis partent d'un coup.
- **Pluie + Division + Tête chercheuse** : une averse dont chaque goutte éclate et poursuit les gens.
- **Laisse + Fusion + Écho** : une boule pilotée qui avale ses échos.

## Portée du premier essai
Trois sorts très différents : **Boule de feu**, **Tornade**, **Muraille**. Les autres sorts gardent leur fonctionnement actuel. Si l'essai plaît, on étend à tous les sorts, puis à la frappe, puis aux liens entre actions (un coup d'épée qui lance le sort).

## Comment on sait que c'est réussi
- **L'œil d'abord** : une planche de 12 boules de feu avec 12 mélanges différents. Si deux se ressemblent, c'est raté.
- Un test tire 200 mélanges de 2 à 6 cartes par sort : chaque chaîne finit, reste sous 40 objets et 60 dégâts par personne, et **ajouter une carte change toujours le résultat**.
- Le client lance deux parties et n'a pas la même boule de feu.
