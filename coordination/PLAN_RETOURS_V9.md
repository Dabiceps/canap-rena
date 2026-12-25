# Retours du client sur l'assemblage v9 (2026-12-25, 1 h 50) : plan

Statut : **planifié, rien n'est lancé.** Version essayée : `c931b1b` sur `main` (non poussée). Retour en arrière : tag `avant-builds-tous`.

## Ce qui lui plaît (ne pas dénaturer)
Roulis, Gros caillou (« vraiment bien »), Roulis qui agit sur Gros caillou, Ricochet sur Gros caillou, Réacteur, Saute de vent, l'épée qui brûle, l'explosion, les animations (« pas mal du tout »).

## 1. Défauts à corriger d'abord
| Retour | Ce qu'on sait | À faire |
|---|---|---|
| Logo du début : du son seulement sur la glace | Cause pas trouvée. Seuls `logo_arrivee` et `logo_coupe` portent un nom de logo | Un son par élément (feu, glace, foudre), calé sur l'image |
| La Vague ne met pas de dégâts | Fiche : 5 dégâts, 8,37 de poussée. Peut-être trop peu pour se voir, ou un vrai défaut avec Pont de glace : à vérifier en jeu | Vérifier que les 5 dégâts tombent, puis monter le chiffre |
| Le disque traverse le Gros caillou | Cause pas cherchée | Le caillou arrête ou renvoie le disque, comme le Miroir |
| « Pourquoi j'ai 2 cartes ? » | 2 choix par round depuis v8 | **Décidé par le client : un seul choix par round** (« 2 choix, c'est beaucoup trop »). Revoir le rythme : les builds montent deux fois moins vite, donc vérifier qu'une partie donne encore un build marquant, et reprendre Deux plumes et la garantie du 4e choix |
| Trop de rounds interdits | 32 % par round à partir du palier le plus haut, sans rien contre les suites | **Décidé par le client : il en faut, mais 1 sur 3 c'est trop.** Départ proposé : environ 1 sur 6 au plus haut, jamais deux de suite, à régler en jouant |
| Toujours les mêmes Interdites | 21 fiches Interdites sur 80 rangées, mais beaucoup refusées selon le sort | Ne pas reproposer une carte déjà vue tant qu'il en reste ; ouvrir les refus ; en écrire de nouvelles |
| Toujours les mêmes sorts | Tirage des sorts pas encore regardé | Même règle : les sorts pas encore vus d'abord |
| Ça lague un peu | v9 jamais mesurée | Mesurer une partie à 4 avec builds chargés, corriger le plus coûteux |

## 2. Réglages demandés
- Roulis : dégâts quand un joueur est poussé contre un mur. Brasier doit alors pouvoir se poser dessus.
- Toute carte doit pouvoir se poser sur tout sort (suite de « tout marche avec tout ») : Satellites, Fusion, Semis, Avalanche, Laisse, Pluie sur les sorts où elles manquent.

## 3. Combos de sorts entre eux (idée du client, avis demandé)
Exemples du client : boule de feu dans la Tornade = tornade de feu ; feu sur la Muraille = muraille qui brûle.
Avis : oui. Une règle simple plutôt qu'une liste de paires : **un sort qui reste en jeu (Tornade, Muraille, Vague, Gros caillou, Miroir…) prend l'élément de ce qui le touche**, avec un effet propre à lui.
- **Décidé par le client : seulement entre les sorts d'un même joueur.** La boule de feu d'un autre dans ma Tornade ne change rien ; la mienne l'enflamme. Les dégâts sont donc toujours à son lanceur.
- Le sort garde sa forme et change de matière : lisible, et pas une grille famille × type.
- Partir du système de réactions déjà en place. Premier lot : Tornade, Muraille, Vague, Gros caillou × feu, glace, foudre. Une planche d'images au client avant de tout coder.

## 4. Contenu
Plus de sorts et de familles. D'abord une liste d'idées à valider par le client (un geste unique par sort, jamais de grille), avant images et code.

## 5. Restes de la v9
Série PlayMode complète ; message « Ouvre Steam pour jouer en ligne » vide ; deux tests de synchro (`GoingBack_WithLoadedBuilds(21)`, `LoadedBuilds_AWholeMatch(4,150,0.05)`) ; vraies petites copies pour Retour, Poudre, Réacteur, Glaçon, Vis-à-vis ; essai Steam sur deux PC par le client.

## Ordre demain
1. Défauts (1) et réglages (2), en parallèle : sons, règles, tirage, perfs.
2. En même temps : liste de nouveaux sorts et planche des combos, à montrer au client.
3. Après son choix : combos, puis nouveaux sorts.
4. Assemblage, tests, essai.
