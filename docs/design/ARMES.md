# Les armes

Validé par le client le 2026-12-21, changement d’arme avec transformation argent et plafond de 60 dégâts par coup compris. Elle précise `KIT.md` §3. Tous les chiffres sont des valeurs de départ, calculées mais pas encore jouées.

## 1. Ce que l'arme décide
**L'arme décide à quelle distance tu te bats et à quel rythme ; les sorts et les cartes décident du reste.**

## 2. Les 7 armes
Une seule touche, Carré. Chaque arme a son geste.

| Arme | Style de jeu | Geste sur Carré | Ce qu'elle est seule à faire | Point faible |
|---|---|---|---|---|
| **Épée légère** | Tu colles et tu enchaînes. | 3 appuis de suite | Le 3e coup avance de 0,8 m et envoie valser | Rien d'exceptionnel, il faut finir l'enchaînement |
| **Épée lourde** | Tu attends le bon moment, puis tu envoies quelqu'un dans le vide. | 1 appui, coup lent | Personne ne peut te repousser pendant la préparation et le coup. Elle casse les caisses | On la voit venir. Un coup raté te laisse exposé 0,44 s |
| **Dague** | Tu tournes autour des gens. | Rester appuyé, ça pique tout seul | Dégâts ×2 dans le dos | Très courte, faible de face |
| **Lance** | Tu tiens les gens à la bonne distance. | 1 appui, coup droit | La pointe fait ×2. Le manche fait peu mal, mais repousse la cible vers la pointe | Très étroite, faible si on te colle |
| **Arc** | Tu prépares un gros tir. | Maintenir, puis lâcher | Lâcher pile au flash : la flèche traverse tout le monde | Lent pendant la charge, le dash l'annule |
| **Arbalète** | Tu fonces, tu vides, tu dashes, tu recommences. | 3 appuis, puis recharge | **Dasher recharge les 3 carreaux d'un coup** | Faible de loin. Si tu dashes pour attaquer, tu ne l'as plus pour fuir |
| **Disque** (nouveau) | Tu places ton arme, puis tu la fais revenir à travers les gens. | 1 appui lance, 1 appui rappelle | Il reste planté là où il finit et frappe aussi au retour. En attendant, tu lances tes sorts | Mains vides tant qu'il n'est pas revenu |

**Dessins** : les 6 premières sont déjà dessinées, seule l'épée légère est modélisée. Le disque demande **un dessin en plus** : un grand anneau d'acier large, avec la prise à la couleur du joueur.

### Pourquoi le tir n'écrase pas la mêlée
- Une arme à distance fait moins de dégâts par seconde qu'une arme de mêlée bien jouée.
- Elle repousse peu. Pour éjecter quelqu'un de l'arène, la mêlée reste la meilleure.
- Tirer ralentit. Fuir montre son dos, et la dague adore ça.
- Les blocs arrêtent les tirs. La parade les renvoie. Un disque paré tombe sur place et ne peut pas être rappelé pendant 1 s.
- L'arc ne gagne rien à être loin : seule la charge compte. L'arbalète est meilleure à moins de 4 m.

## 3. Les chiffres de départ

### Le coup
Temps en secondes. Le recul est la distance de glissade d'une cible à 100 PV ; à 50 PV, elle glisse environ 2,6 fois plus loin.

| Arme | Préparation / coup / retour | Portée | Forme | Dégâts | Recul (vitesse) | Vitesse du joueur pendant le coup |
|---|---|---|---|---|---|---|
| Épée légère, coups 1 et 2 | 0,04 / 0,10 / 0,22 | 1,6 m | arc 120° | 12 | 0,6 m (4 m/s) | 50 % |
| Épée légère, coup 3 | 0,04 / 0,10 / 0,22 | 1,6 m | arc 120° | 12 | 2,9 m (9 m/s) | 50 %, plus l'avancée |
| Épée lourde | 0,32 / 0,14 / 0,44 | 2,2 m | arc 160° | 26 | 3,6 m (10 m/s) | 30 % |
| Dague | 0,04 / 0,06 / 0,10 | 1,1 m | arc 70° | 5, dos 10 | 0,1 m (1,5 m/s) | 85 % |
| Lance | 0,14 / 0,08 / 0,30 | 3 m | ligne de 0,5 m | pointe 18, manche 9 | pointe 0,6 m (4 m/s), manche 1,3 m (6 m/s) | 40 % |
| Arc, tir rapide | 0,10 / 0,06 / 0,34 | 5 m | flèche, 16 m/s | 7 | 0,1 m (2 m/s) | 60 % |
| Arc, pleine charge | 0,80 / 0,06 / 0,34 | 11 m | flèche, 24 m/s | 25 | 0,9 m (5 m/s) | 40 % |
| Arbalète, 1 carreau | 0,08 / 0,06 / 0,12 | 7 m | carreau, 18 m/s | 10 à moins de 4 m, sinon 6 | 0,1 m (2 m/s) | 70 % |
| Disque, aller | 0,12, puis 0,44 de vol | 6 m | disque de 1 m de large, 14 m/s | 12 | 0,6 m (4 m/s) | 80 % au lancer, puis 100 % |
| Disque, retour | 0,06, puis 0,34 de vol, 0,12 pour le rattraper | jusqu'à toi | le même, 18 m/s | 18 | 0,9 m vers toi (5 m/s) | 100 % |

Détails utiles :
- **Épée légère** : dégâts et vitesse d'aujourd'hui. Seul le recul change. Aujourd'hui, chaque coup repousse de 1,75 m : la cible sort de portée et l'enchaînement casse. La chaîne repart à zéro après 0,8 s sans frapper.
- **Lance** : la pointe, c'est le dernier 0,8 m. Elle brille plus fort que le manche.
- **Dague** : le dos, c'est le tiers arrière de la cible (120°).
- **Arc** : portée et dégâts montent avec la charge. Le flash dure 0,2 s à pleine charge. Après, on peut garder la flèche, mais elle ne traverse plus.
- **Arbalète** : recharge seule en 1,24 s. Dasher la termine tout de suite, même au milieu.
- **Disque** : rappel possible une fois l'aller terminé. Il revient seul au bout de 4 s. Marcher dessus le ramasse aussi. S'il part dans le vide, il revient.

### Dégâts par seconde et coups pour tuer
Contre 100 PV, si tout touche, sans carte ni sort. Le temps compte la préparation du premier coup, pas le trajet des flèches et carreaux. En vrai match, la cible bouge et le recul coupe les enchaînements : ce sera plus long.

| Arme | Calcul | Dégâts par seconde | Coups pour tuer | Temps pour tuer |
|---|---|---|---|---|
| Épée légère | 12 / 0,36 s | **33** | 9 | 2,9 s |
| Épée lourde | 26 / 0,90 s | **29** | 4 | 3,0 s |
| Dague de face | 5 / 0,20 s | **25** | 20 | 3,8 s |
| Dague dans le dos | 10 / 0,20 s | **50** | 10 | 1,8 s |
| Lance, pointe | 18 / 0,52 s | **35** | 6 | 2,7 s |
| Lance, manche | 9 / 0,52 s | **17** | 12 | 5,9 s |
| Arc, pleine charge | 25 / 1,20 s | **21** | 4 | 4,4 s |
| Arc, tir rapide | 7 / 0,50 s | **14** | 15 | 7,1 s |
| Arbalète de près, sans dash | 30 / 2,02 s | **15** | 10 | 6,1 s |
| Arbalète de près, dash à chaque fois | 30 / 1,20 s | **25** | 10 | 3,4 s |
| Arbalète de loin, sans dash | 18 / 2,02 s | **9** | 17 | 10,4 s |
| Arbalète de loin, dash à chaque fois | 18 / 1,20 s | **15** | 17 | 6,1 s |
| Disque, aller et retour touchent | 30 / 1,08 s | **28** | 7 touches | 3,4 s |
| Disque, aller seulement | 12 / 1,08 s | **11** | 9 | 8,8 s |

Repère : la boule de feu de base fait 21 par seconde, 7 coups, 4,2 s.

### Deux règles communes
1. **Les effets suivent la force du coup.** Un coup de 12 pose un effet normal ; un coup de 24, le double ; un coup de 5, moins de la moitié. Ça vaut pour le feu, le givre, les explosions, et pour « Corps à corps » (0,4 s de recharge gagnée pour 12 dégâts). Sans ça, la dague gèle les gens en boucle et lance ses sorts à l'infini.
2. **Une attaque touche chaque joueur une seule fois.** Trois lances en éventail couvrent plus large, mais ne font pas ×3 sur la même cible. L'Écho est une nouvelle attaque : il peut retoucher.

## 4. La même carte, un résultat différent par arme
C'est ici que les builds deviennent vraiment différents.

| Arme | Ricochet | Charge creuse | Fourche | Comète | Écho | Gros calibre |
|---|---|---|---|---|---|---|
| Épée légère | une lame saute sur un 2e joueur proche | petite explosion sur chaque touché | 3 arcs en éventail | l'arc reste dans l'air un instant | un fantôme refait le coup au même endroit | arc plus grand |
| Épée lourde | **la cible devient la balle** : elle rebondit sur les murs et blesse qui elle percute | grosse explosion au sol, même dans le vide | 3 fissures partent devant | grand croissant qui reste au sol | 2e coup dans l'autre sens | presque un tour complet |
| Dague | un éclat saute sur le joueur voisin, ×2 s'il est de dos | chaque coup plante une charge, tout saute 0,8 s après le dernier | 3 dagues en éventail | petites coupures au sol sous les pas | le fantôme frappe **de l'autre côté** de la cible, donc souvent dans le dos | lame aussi longue qu'une épée |
| Lance | la ligne se plie sur les murs | explosion au bout de la pointe | un trident de 3 lignes | une ligne de 3 m reste au sol | une 2e lance part de la pointe, plus loin | ligne deux fois plus large |
| Arc | la flèche rebondit | explosion à la taille de la charge | la flèche se divise en 3 à l'impact | longue traînée sur tout le trajet | 2e flèche dans la même ligne | flèche énorme et lente |
| Arbalète | chaque carreau rebondit | les carreaux restent plantés et **sautent quand tu recharges** : le dash est le détonateur | chaque carreau se divise en petits éclats | 3 petites traînées | la rafale repart de l'endroit où tu étais | les 3 carreaux deviennent un seul gros |
| Disque | il fait du billard avant de se planter | il explose en se plantant et au départ du retour | 3 disques, tous reviennent | la traînée est posée à l'aller et au retour | un 2e disque part quand le premier revient | disque très large, plus lent |

**Éléments** : ils changent la matière de la lame ou du tir, et la trace laissée. Le feu laisse des braises, le givre des cristaux, la foudre un arc vers le voisin. La garde garde toujours la couleur du joueur.

## 5. Deux builds par arme
Les cartes sont posées sur l'arme, sauf mention contraire.

| Arme | Build simple | Build fou |
|---|---|---|
| Épée légère | **Lame gelée** : Givre + Arc électrique + *Corps à corps*. Tu gèles, ça éclate, et tes sorts reviennent plus vite. | **Chaises musicales** : Échange + Écho + Relais. Tu touches, vous échangez vos places. Le fantôme frappe là où tu visais, donc à côté de toi maintenant : tu prends les autres à revers. Et un Cercle froid part de ta cible. |
| Épée lourde | **Batteur** : Ricochet + Charge creuse, avec *Poteau électrique*. Tu envoies les gens sur les murs, les autres et ton poteau. | **La puce au marteau** : *Miniature* + Gros calibre + Retour de flamme. Tout petit, tout rapide, avec une lame géante qui frappe devant et derrière. |
| Dague | **Boucher** : Sangsue, avec *Puits*. Le puits regroupe tout le monde, tu passes dans les dos et tu te soignes. | **Le hérisson** : Écho + Charge creuse + Mèche. Tu couvres la cible de charges des deux côtés, tu t'en vas, elle explose bien plus tard. |
| Lance | **Garde-barrière** : Brasier + Comète, avec *Onde*. Tu traces des lignes de feu et tu repousses les gens dedans. | **La salle des miroirs** : Fourche + Ricochet + Arc électrique, avec *Mur de givre*. Ton trident se plie sur tes propres murs de glace et les électrise. |
| Arc | **Feu et glace** : Givre, avec *Tapis de braises*. Ta flèche traverse les braises et arrive avec les deux éléments : elle déclenche sa réaction toute seule. | **Ascenseur** : Échange + Ricochet, avec *Onde*. Tu te mets au bord du vide et tu tires avec un rebond. La cible prend ta place au bord, il reste à la faire pousser par ta *Doublure*. |
| Arbalète | **Démineur** : Charge creuse, avec Comète posée sur le dash. Tu plantes 3 carreaux, tu dashes, tout saute et le sol brille derrière toi. | **Boule de neige** : *Orbe d'orage* avec Aimant à sorts dessus, Fourche + Brasier sur l'arbalète. Tu tires dans ton propre orbe lent. Il avale les carreaux, grossit et avance sur tout le monde. |
| Disque | **Frontière** : Brasier + Comète, avec *Onde*. Tu poses une ligne de feu entre toi et les autres, tu les pousses dedans, tu rappelles. | **Tornade** : Fourche + Ricochet + Givre, avec *Puits*. Trois disques rebondissent, le puits les attire et ils ressortent mélangés à tes autres sorts. |

## 6. Le verdict sur le grimoire
**On l'enlève. Le disque le remplace.**

- **Doublon avec les sorts.** Une petite onde magique, c'est un 5e sort, dans un jeu où tu en as déjà 4.
- **Doublon avec une carte.** Son seul effet à lui, « toucher recharge les sorts », existe déjà : c'est « Corps à corps », et elle marche avec toutes les armes.
- **On ne le voit pas.** Vu de haut, un livre ne dit ni sa portée ni son danger. Une lame, si.

Le joueur qui veut jouer mage ne perd rien. Le disque est l'arme du mage : il travaille planté au sol pendant qu'on lance ses sorts. Et contrairement au grimoire, il apporte un jeu nouveau : se placer pour que la cible soit entre lui et toi.

Différence avec la carte Boomerang du GDD : elle fait revenir un sort tout seul. Le disque, lui, reste là et revient quand **tu** le décides.

## 7. Les cartes liées aux armes

### Changer d'arme
| Id | Rareté | Effet | Tags | Image et son |
|---|---|---|---|---|
| `AUG_WEAPON_SWAP` (une carte par arme, ex. « Prendre la lance ») | argent | Remplace l'arme. Les transformations posées restent. L'arme arrive avec **une transformation argent en plus**, montrée sur la carte. Si les 3 places sont prises, une des transformations posées gagne un niveau. | WEAPON | l'ancienne arme se brise, la nouvelle se forme dans la main ; un choc d'acier |

- La carte montre **l'arme précise**. Pas de deuxième menu.
- 1 carte d'arme maximum par offre, à partir du round 2, jamais l'arme qu'on a déjà.
- Le bonus est là parce qu'une carte dépensée pour changer d'arme doit valoir une carte normale.
- La variante prismatique reste quand on change d'arme (règle du client du 2026-12-22 : toute carte marche avec toute arme).

### Une variante prismatique par arme
Proposée à partir du round 4 avec les 7 armes (règle du client), gardée au changement d'arme. Chaque case est mesurée par `WeaponMatrixTests` (tableau dans `docs/qa/COMBOS_ARMES.md`). Une seule à la fois. Elle ne prend pas de place et garde les transformations. Les ids commencent par `AUG_WEAPON_`.

| Id | Arme | Carte | Effet | Tags | Image et son |
|---|---|---|---|---|---|
| `LIGHT_THROUGH` | Épée légère | **Traversée** | Le 3e coup te fait passer à travers les gens sur 4 m et les coupe au passage. | WEAPON, MELEE, DASH | trait d'acier droit, un temps de silence, puis la coupe |
| `HEAVY_QUAKE` | Épée lourde | **Soulève-terre** | Le coup fait sortir une rangée de blocs sur 6 m. Elle projette, puis reste 3 s comme un mur. | WEAPON, MELEE, TERRAIN | blocs qui jaillissent un par un, grondement qui avance |
| `DAGGER_SHADOW` | Dague | **Ombre cousue** | Toucher dans le dos cloue l'ombre de la cible au sol pendant 2 s. Frapper l'ombre blesse la cible à 60 %, où qu'elle soit. | WEAPON, MELEE | ombre plate à la couleur de la cible, fil qui les relie, bruit de couture |
| `SPEAR_SKEWER` | Lance | **Brochette** | La pointe embroche. Tu portes la cible 0,6 s maximum, puis tu la lances à 5 m. Elle peut se dégager en dashant. | WEAPON, MELEE | cible au bout de la lance, corde tendue puis lâchée |
| `BOW_TIGHTROPE` | Arc | **Fil tendu** | Une flèche à pleine charge reste plantée 3 s. Un fil te relie à elle et fait 8 dégâts à qui le touche, 2 fois par seconde maximum. Bouge pour balayer. | WEAPON, PROJ | fil lumineux à la couleur du joueur, vibration de corde |
| `CROSSBOW_SPIN` | Arbalète | **Toupie** | Dasher recharge et tire 6 carreaux tout autour de toi. | WEAPON, PROJ, DASH | couronne de 6 traits, cliquetis rapide |
| `DISC_TRIO` | Toutes | **Trio** | Disque : 3 disques, posés un par un, le 4e appui les rappelle tous. Arc et arbalète : 3 tirs en éventail (±15°), les côtés à 60 %. Mêlée : le coup part aussi à ±30°, à 60 %. | WEAPON, PROJ | 3 anneaux au sol, une note qui monte à chaque disque |

**Toute carte de frappe marche avec les 7 armes** (2026-12-23) : le disque et les tirs d'arc et d'arbalète passent par les mêmes cartes que les sorts (au lancer : Salve, Traînée, Écho ; au toucher : Éclat, Charge creuse ; Gros calibre, Tout ou rien et les bonus de frappe lèvent leurs dégâts). Éventail : un arc plus large fait partir 3 tirs (±¼ des degrés en plus, côtés à 60 %), le disque a une portée de toucher plus grande. Reflet : le tir ou le disque renvoie les projectiles qu'il croise ; la lance renvoie dans une ligne. Troisième coup et Traversée comptent les coups sur une durée adaptée à l'arme (cycle de l'arme + 0,4 s, +1 s pour le disque). Tête chercheuse sur un coup de mêlée : le coup se tourne vers l'ennemi le plus proche dans le cône. Knockback (Batte) : aussi sur le disque.

« Tout ou rien » sur une arme : dégâts ×2,5, mais tout le geste prend deux fois plus de temps, puisqu'une arme n'a pas de recharge.

## 8. Risqué, ou à régler en jouant

| Risque | Ce qu'on regarde | Si ça rate |
|---|---|---|
| **Un coup qui tue d'un seul coup** : lourde + Tout ou rien + Peau de verre fait 91 dégâts | Aucune mort en un coup depuis 100 PV | Plafond de 60 dégâts par coup, à mettre **dès le départ** |
| **La lourde éjecte trop** : à 50 PV, la cible glisse de 9 m sur une arène de 14 à 18 m | 30 à 60 % des morts par chute, toutes armes confondues | Baisser son recul de 10 à 8 m/s |
| **L'arc joue à fuir** | Part de victoires de l'arc sous 35 % à 4 joueurs ; pas plus de 20 % des rounds en mort subite | Baisser la portée de 11 à 9 m, puis la vitesse pendant la charge |
| **L'arbalète est faible** pour qui ne comprend pas le dash | 3 nouveaux joueurs sur 4 le trouvent en moins d'un round | Faire clignoter le dash quand elle est vide |
| **La dague dans le dos** fait 50 par seconde, surtout à 4 | Temps moyen passé dans un dos sous 1 s d'affilée | Passer de ×2 à ×1,7 |
| **Le disque planté se perd à l'écran** | Sur 5 captures à 4 joueurs, on retrouve le propriétaire de chaque disque | Fil fin entre le disque et le joueur |
| **La lance colle mal en vue de haut** : 0,5 m de large, c'est peu | Un débutant touche au moins 1 coup sur 3 | Élargir à 0,7 m |
| **Trop de clouages** : givre, Brochette, Puits | Jamais plus de 1 s sans pouvoir bouger | 1,5 s de protection après chaque blocage |
| **Équilibre général** | Sur 20 parties, chaque arme gagne entre 15 et 35 % des rounds joués à 4 ; prise dans 10 à 70 % des offres | Toucher aux temps d'abord, aux dégâts ensuite |

**Pour l'ordre de fabrication**, je conseille épée légère, épée lourde, lance et arbalète d'abord. Ces quatre-là testent déjà la distance, le rythme et le tir. Le disque vient ensuite, dès que son dessin est validé.
