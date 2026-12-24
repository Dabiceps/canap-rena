# Le roguelite : deux parties qui ne se ressemblent pas

> **Refusé par le client le 2026-12-24** (règles de partie et transformations). Remplacé par `BUILDS.md`. Gardé pour mémoire.

Statut : **première version en cours de code, formes grises, à essayer. Pas encore validé par le client.** Chiffres de départ, jamais joués. Ce document remplace `KIT.md` §2 (déroulé des choix) et §5 (évolutions, jamais codées).

## Le problème
Client, 2026-12-24 : « je fais mon pool de 4 sorts et bye bye ». Il veut une partie **complètement différente, à l'œil aussi**, comme dans The Binding of Isaac.

Nos 60 cartes **ajustent** une action (rebondit, se divise, explose). Aucune ne **remplace** ce que tu fais. Dans Isaac, un seul objet change ton attaque en rayon ou en couteau lancé : le geste, le rythme et la silhouette changent d'un coup.

## Ce que montrent les autres jeux
- Remplacer l'attaque, pas l'ajuster (Isaac). Une seule forme gagne, les autres objets la modifient.
- Des emplacements exclusifs : chaque choix en ferme d'autres (Hades).
- Une règle commune à toute la partie, annoncée avant les choix (Anomalies de Hearthstone Battlegrounds).
- Limiter ce qui peut sortir dans une partie (Isaac, League of Legends Arena, Omega Strikers).
- À éviter : les bonus de collection, qui font toujours finir au même endroit (retirés d'Arena), et les règles communes trop longues à lire (retirées de Teamfight Tactics).

Ces exemples viennent surtout de wikis et de notes de développeurs. Aucune source ne chiffre la bonne part de cartes qui transforment.

## La nouvelle boucle : trois couches
**1. La loi de la partie, 2. les métamorphoses, 3. les cartes d'aujourd'hui.**

| Moment | Choix |
|---|---|
| Début | La **loi** et les **4 familles** de la partie s'affichent pour tous |
| Choix 1 et 2 | l'arme, puis un sort |
| **Après le round 1** | **métamorphose** : 1 pour le corps, 1 pour l'arme, 1 pour un sort. On en prend une |
| Après le round 2 | carte normale ou sort |
| **Après le round 3** | **2e métamorphose**, sur un emplacement encore libre |
| Après le round 4 | carte normale ou sort |
| **Après le round 5** | **3e et dernière métamorphose** |
| Ensuite | cartes normales |

- **3 métamorphoses au plus : une pour le corps, une pour l'arme, une pour un sort.**
- **Exclusives** : une métamorphose prise par un joueur n'est plus proposée aux autres. Les 4 joueurs ne se ressemblent donc pas.
- **Les cartes normales s'ajoutent par-dessus** et doivent marcher avec : c'est là que ça devient absurde.
- 7 corps × 5 formes × 7 armes × 5 formes × 13 sorts = 15 925 combinaisons, avant la loi, les 2 autres sorts et les cartes.

## 1. La loi de la partie
Une seule règle, en une phrase, la même pour tous, bots compris. Annoncée au départ et rappelée au début de chaque round.

| Loi | Ce qui change |
|---|---|
| **Flipper** | Quelqu'un de projeté **rebondit** sur les murs et les blocs, et prend 4 dégâts par rebond |
| **Troc** | Éliminer quelqu'un te donne **un de ses sorts** jusqu'à la fin du round |
| **Dernier souffle** | Un éliminé **explose** 1 s plus tard, là où il est tombé |
| **Revenants** | Les éliminés reviennent en **fantômes** : ils ne blessent pas, mais peuvent pousser toutes les 3 s |
| **Même lame** | À chaque round, tout le monde joue **la même arme**, tirée au sort |
| **Lune** | On est projeté plus loin, on dashe plus loin, on retombe plus lentement |

**Le tirage de la partie** : 4 familles d'éléments sur 7, et à peu près la moitié des cartes normales. La partie suivante, ce n'est plus la même boîte. Au moins 2 des 4 familles viennent de feu, glace et foudre tant que les autres n'ont qu'un sort.

## 2. Les métamorphoses
Test pour chacune : **reconnaît-on le joueur à sa silhouette, et joue-t-il autrement ?** Sinon, c'est une carte normale. Chacune a un avantage et un point faible visibles.

### Corps
| Nom | Tu deviens | Point faible |
|---|---|---|
| **Géant** | 1,6 fois plus grand. Tu casses les caisses en marchant, et ton dash devient un **saut qui écrase** | énorme cible, plus lent |
| **Crapaud** | Tu ne cours plus : tu **bondis**, par-dessus les trous et les gens, et tu secoues le sol en retombant | tu ne peux rien faire en l'air, et ton point de chute se voit |
| **Boulet** | Enchaîné à une grosse boule qui **balaie derrière toi** quand tu tournes | elle te retient, et les autres peuvent la frapper vers toi |
| **Revenant** | Tu **flottes** : tu passes au-dessus du vide 1,5 s | tu es repoussé deux fois plus loin |
| **Taupe** | Ton dash **creuse** : tu disparais et tu ressors sous les pieds de quelqu'un | la bosse de terre te trahit |
| **Triplés** | Trois petits toi qui bougent et frappent **ensemble** | un tiers de la vie chacun |
| **Comète** | Tu ne t'arrêtes **jamais**. Plus tu vas vite, plus ton corps cogne | tu ne freines pas près du vide |

### Arme, pour les 7 armes
| Nom | Ce que devient ton arme | Point faible |
|---|---|---|
| **Arme vivante** | Elle quitte ta main et vole : le stick droit la **pilote** pendant que tu cours | tu es sans défense quand elle est loin |
| **Arsenal** | Chaque coup laisse une **copie suspendue** en l'air. Une fois la 5e posée, elles partent toutes où tu vises | elles se voient venir |
| **Mains nues** | Plus d'arme : tu **attrapes et tu lances** les caisses, les sorts et les gens | il faut coller |
| **Fléau** | Elle tourne au bout d'une chaîne, **sans arrêt**, plus large si tu cours | rien au contact |
| **Sentinelle** | Plantée au sol, elle **frappe toute seule**. Tu la déplaces | on peut la renverser |

### Sort, pour tous les sorts
| Nom | Ce que devient ton sort | Point faible |
|---|---|---|
| **Autel** | Tu poses une statue qui le **lance à ta place** toutes les quelques secondes | elle se casse |
| **Réflexe** | Plus de bouton : il part **à chaque dash** | tu ne choisis plus le moment |
| **Démesure** | Tu le charges 1,5 s, puis il part **en gigantesque** | on te voit charger |
| **Greffe** | Il ne part plus de toi, mais de **la dernière personne que tu as frappée** | il faut d'abord toucher |
| **Déluge** | Cinq petits tombent du ciel autour du point visé | le sol prévient |

## 3. Les cartes normales
Elles restent. Règle du client, étendue : **chaque carte marche avec chaque arme, chaque sort et chaque métamorphose.** Un tableau de tests le vérifie, comme pour les armes.
Quand une carte complète un croisement déjà possible, elle le dit : « avec ton Autel : la statue tire en trois ».

## Technique
Une action = **forme** (remplaçable, une seule) + **modificateurs** (les cartes) + **un élément** + **déclencheurs** (un seul niveau de profondeur). La forme décide du geste et de l'image ; les modificateurs se posent dessus sans la connaître. Une courte table d'exceptions pour les cas qui n'ont pas de sens.
La loi et le tirage viennent d'une graine de partie, donc rejouables en test.

## Garde-fous
60 dégâts au plus par coup. Tout danger se voit avant de toucher. Rounds courts et vie remise à zéro : perdre contre un truc absurde doit faire rire, pas durer. Jamais plus de 2 lignes de texte par métamorphose. Le perso reste reconnaissable à sa couleur.

## Premier lot à coder
Le cadre (choix, emplacements, exclusivité, tirage, loi), puis dans l'ordre : **Géant, Arme vivante, Autel, Flipper**. Ensuite **Crapaud, Arsenal, Réflexe, Troc**. Puis **Boulet, Mains nues, Démesure, Dernier souffle**.
**À juger en jouant** : la partie d'après donne-t-elle vraiment envie, et reste-t-elle lisible à quatre ?

## Cadre codé (étape 1, branche `claude/roguelite`)
Valeurs choisies par le dev, à juger en jouant.

**Emplacements** : `PlayerKit.Morph(MorphSlot)` (corps, arme, sort). Le sort métamorphosé est toujours celui de la touche L1 (emplacement 0). Les choix sont gardés jusqu'à la fin de la partie.

**Comment une forme se pose sur une action** (c'est la règle qui évite de coder chaque paire à la main) : une action a une **forme** (le geste et l'image), des **statistiques** (la feuille du porteur : dégâts, portée, recharge, cartes posées dessus), un **élément** et des **déclencheurs** (toucher, tuer, esquiver…). Une métamorphose ne remplace que la forme. Elle doit lire la feuille de statistiques du porteur (frappe, dash, sort L1) et lever les mêmes déclencheurs que la forme normale ; ainsi une carte qui change les dégâts, l'élément ou ajoute un effet « au toucher » marche sans connaître la forme. Exceptions : table `MorphExceptions` (ajoutée avec la première forme qui en a besoin), une ligne par cas sans sens, avec la raison.

**Déroulé** : métamorphoses après les rounds 1, 3 et 5 (`RoundController.MorphRounds`). L'offre prend la place des dernières cartes : une proposition par emplacement libre, tirée dans les formes jouables, jamais une forme déjà prise ni déjà proposée à un autre joueur ce tour-là. Le joueur servi en premier tourne avec les rounds. Pas assez de formes : le reste de l'offre est fait de cartes normales (ou du sort proposé), jamais de blocage. Au round 2 et 4, offre normale. Une forme non codée n'est jamais proposée (`MorphDefinition.Coded`).

**Loi et tirage** (`MatchRules.Draw`, graine = `matchSeed`, nouvelle à chaque vraie partie) : une loi parmi celles qui sont codées, 4 familles sur 7 dont au moins 2 de feu, glace, foudre. Les sorts d'une famille absente ne sortent pas ; les cartes d'une famille absente non plus, et environ la moitié des autres (par la graine). La loi est aussi lue par la simulation : `GameplayWorld.Rules`.

**Annonce** : écran nuit à l'ouverture de la partie, loi + 4 familles, 4 s au moins puis une touche la passe (9 s au plus). La simulation est tenue pendant ce temps, les 30 s de choix partent après. Rappel de la loi en bandeau au début de chaque round suivant.

**Mode d'essai F6** (éditeur) : F7, F8, F9 sorts, F10 arme, F11 élément (déjà là) ; **Num7 ou Inser = forme du corps, Num8 ou Début = arme, Num9 ou Page haut = sort, Num0 ou Suppr = loi**, Maj pour reculer. Le nom de chacune est dans le cadre en bas à gauche, avec « pas encore jouable » tant qu'elle n'est pas codée. F12 reste la capture.
