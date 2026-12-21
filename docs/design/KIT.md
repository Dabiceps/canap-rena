# Le kit : arme, 4 sorts, parade, combos

Demande du client du 2026-12-21. Ce document l'emporte sur le GDD §2.1 (« aucun bouton supplémentaire »), §3.4 et §4 quand ils se contredisent. Tous les chiffres sont des valeurs de départ, à régler en playtest.

**But** : une liberté totale de build. Deux parties ne se ressemblent jamais, et une simple boule de feu peut devenir un truc de dingue.

## 1. Les touches
| Manette (PS / Xbox) | Action | Clavier (AZERTY) |
|---|---|---|
| Stick gauche / droit | bouger / viser | ZQSD / souris |
| Carré / X | frappe de l'arme | clic gauche |
| Croix / A | dash | Espace |
| Rond / B | **parade** | F |
| L1, R1, L2, R2 | **sorts 1 à 4** | clic droit, A, E, R |
| Triangle / Y | relance pendant le choix (libre en combat) | R pendant le choix |

Les 4 sorts sont sur les gâchettes pour viser au stick droit sans lâcher les pouces. L1 et R1 ne font plus dash et sort : un bouton, une action.

**Parade** (interprétation de la dictée du client, « mettre un pari », à confirmer) : fenêtre de 0,2 s, recharge 1,5 s. Un sort paré repart vers son lanceur et devient à nous ; une frappe parée fait reculer l'attaquant et le ralentit 0,5 s. Ratée, elle laisse vulnérable 0,25 s.

## 2. Le déroulé
1. **Début de partie, choix 1 : l'arme.** 3 armes proposées parmi 7.
2. **Choix 2 : le premier sort.** 3 sorts proposés, d'éléments différents.
3. **Après chaque round : 1 choix parmi 3 cartes**, de types mélangés. Tant qu'un joueur a moins de 4 sorts, au moins une carte est un sort pendant les rounds 1 à 4.
4. Un sort pris quand les 4 emplacements sont pleins remplace celui qu'on désigne.

## 3. Les armes
Une arme change la frappe : rythme, portée, zone, enchaînement. Elle ne touche pas aux sorts.

| Arme | Frappe | Ce qui la rend différente |
|---|---|---|
| Épée légère | arc 120°, 1,6 m, 0,36 s | l'actuelle, l'équilibre |
| Épée lourde | arc 160°, 2,2 m, lente, gros recul | casse les caisses, ne peut pas être interrompue pendant le coup |
| Dague | courte, très rapide | dégâts ×2 dans le dos |
| Lance | ligne étroite de 3 m | plus de dégâts à la pointe |
| Arc | flèche ; maintenir pour charger | la charge augmente portée et dégâts |
| Arbalète | 3 carreaux rapides puis recharge | pression à distance |
| Grimoire | petite onde magique | toucher réduit de 0,5 s la recharge des sorts |

**Cartes d'arme** pendant la partie : changer d'arme (les transformations posées sur la frappe restent), et plus tard des variantes prismatiques.

## 4. Les porteurs : la règle qui fait les combos
Un **porteur** est une action qui reçoit des cartes : la frappe, le dash, la parade et chacun des 4 sorts.

- Une carte de **transformation** se **pose sur un porteur choisi par le joueur**, pas sur tout à la fois. « Explosion » sur le dash, sur la frappe ou sur le sort 3 donne trois builds différents.
- **3 places par sort et par arme, 2 pour le dash, 1 pour la parade.** On ne peut donc pas tout mettre sur le même sort. Monter une carte de niveau ne prend pas de place.
- Une carte **globale** (survie, stats, règles) s'applique au joueur, sans place.
- Toute transformation doit faire quelque chose de lisible sur tous les porteurs. Si c'est impossible, la carte dit lesquels elle accepte.

Exemples de ce que donne une même carte :

| Carte | Sur un projectile | Sur la frappe | Sur le dash | Sur une zone |
|---|---|---|---|---|
| Ricochet | rebondit | l'arc touche une 2e cible proche | le dash rebondit sur les murs | la zone saute une fois plus loin |
| Charge creuse | explose à l'impact | explose sur la cible touchée | explose à l'arrivée | explose en finissant |
| Fourche | se divise en 3 | 3 coups en éventail | 2 doubles partent sur les côtés | 3 petites zones |
| Comète | traînée derrière | l'arc reste au sol | traînée sur le trajet | la zone dure plus longtemps |
| Écho | repart 0,35 s après | 2e coup fantôme | 2e dash fantôme | la zone revient |
| Gros calibre | plus gros, plus lent | plus large | percute les joueurs | plus grande |

## 5. Les sorts de base (12)
| Sort | Élément | Forme |
|---|---|---|
| Boule de feu | feu | projectile |
| Souffle | feu | cône court, maintenu |
| Tapis de braises | feu | zone lancée |
| Pique de glace | glace | projectile rapide et perçant |
| Mur de givre | glace | mur qui bloque les tirs |
| Cercle froid | glace | explosion autour de soi |
| Éclair | foudre | ligne instantanée |
| Orbe d'orage | foudre | orbe lent qui frappe autour de lui |
| Poteau électrique | foudre | objet posé, un arc le relie au joueur |
| Onde | magie pure | cône qui repousse |
| Puits | magie pure | zone qui attire joueurs et projectiles |
| Doublure | magie pure | clone fixe qui répète le prochain sort |

Recharges de 0,7 s (boule de feu) à 8 s (puits).

### Évolutions
Quand les 3 places d'un sort sont pleines, le prochain choix propose **2 évolutions** de ce sort en plus des cartes. L'évolution garde les 3 transformations et change la forme. Exemples pour la boule de feu : **Soleil** (énorme, lent, il attire puis éclate) ou **Essaim** (12 flammèches qui cherchent leur cible). Avec Ricochet et Fourche posés dessus, on obtient un soleil qui rebondit et se divise, ou un essaim qui se multiplie.

Objectif : 2 évolutions par sort, soit 24.

## 6. Les éléments se mélangent
1. **Sur un joueur** : les réactions actuelles (Choc thermique, Éclatement, Surcharge).
2. **Entre les sorts, dans la map**, quel que soit le lanceur, en données (une table, pas de cas particulier) :
   - un projectile qui traverse une zone prend son élément en plus du sien ;
   - feu + glace au sol = vapeur, qui ralentit et cache un peu ;
   - foudre dans la vapeur ou sur la glace = toute la zone est électrisée ;
   - feu sur un mur de givre = il fond en flaque ;
   - le puits attire tous les projectiles, qui en ressortent avec leurs éléments mélangés ;
   - un objet électrique relié à un mur de givre l'électrifie.
3. **Poser un élément** : Brasier, Givre et Arc électrique deviennent des transformations à poser sur un porteur. Un porteur peut avoir deux éléments, et déclencher donc sa réaction tout seul.

## 7. Les cartes en plus
Principe : reprendre les bonnes **mécaniques du genre** (roguelites, modes d'arène), jamais les noms, icônes ou textes d'un jeu existant. **Pas de cartes à empiler** (« +1 par élimination ») : pas voulu par le client.

| Carte | Type | Effet |
|---|---|---|
| Doublé | globale, prismatique | lancer un sort relance le précédent, s'il est différent, à 40 % |
| Corps à corps | globale, or | toucher à l'arme réduit de 0,4 s toutes les recharges |
| Peau de verre | globale, or | dégâts +40 %, PV −35 % |
| Dos au mur | globale, or | sous 30 % de PV, recharges deux fois plus rapides |
| Sursis | globale, prismatique | une fois par round, un coup mortel laisse à 1 PV et invulnérable 1,2 s |
| Miniature | globale, or | plus petit et plus rapide, mais recul subi augmenté |
| Tout ou rien | transformation, prismatique | le porteur fait ×2,5 dégâts, recharge doublée |
| Retour de flamme | transformation, or | le porteur a un effet inversé derrière soi |
| Sangsue | transformation, or | le porteur soigne une partie de ses dégâts |
| Grappin | transformation, or | le porteur attire la cible au lieu de la repousser |
| Échange | transformation, prismatique | toucher échange les places des deux joueurs |
| Mèche | transformation, argent | l'effet arrive 1 s plus tard, dégâts +60 % |
| Aimant à sorts | transformation, or | attire les autres projectiles du joueur et les fusionne |
| Relais | transformation, prismatique | quand le porteur touche, un autre sort part tout seul de la cible |
| Chaos | globale, prismatique | à chaque round, les transformations changent de porteur au hasard |

## 8. Garde-fous
- Les règles du GDD §4.3 restent : génération limitée, 60 objets par joueur, réactions sans cascade, pas de dégâts sur soi.
- « Relais », « Doublé » et « Doublure » ne se déclenchent jamais entre eux en boucle.
- Le choix reste court : 8 s pour la carte, plus 4 s pour choisir le porteur, sans jamais bloquer (au bout du temps, première place libre compatible).
- Un build cassé de temps en temps, c'est voulu. Mourir en un coup sans pouvoir réagir, non.

## 9. Le choix à l'écran
Une carte à poser se valide avec Croix, puis l'écran demande « Sur quoi ? » : on **appuie sur le bouton de l'action** voulue (L1, R1, L2, R2, Carré, Croix, Rond). Rond ne sert de retour que sur les cartes sans parade ; sinon le retour est Triangle. Le HUD montre les 4 sorts et leurs recharges sous chaque joueur, dans la même disposition que la manette.
