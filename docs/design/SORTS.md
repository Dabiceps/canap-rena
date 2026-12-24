# Les sorts élémentaires

**REFUSÉ par le client le 2026-12-23, voir SORTS_V3.md.** **Proposition du 2026-12-23, à valider par le client. Rien n'est codé.** Les chiffres sont des valeurs de départ, calculées mais jamais jouées.

Une fois validé, ce document remplace `KIT.md` §5 et §6 et ses passages sur 4 sorts. Il reprend les états de `ELEMENTS.md` (branche `claude/vfx-sorts-6411ce`, pas encore dans main), mais remplace ses réactions, sa boule d'eau et son rocher : le client ne veut pas d'une boule par élément.

**L'essentiel** : 5 familles, 20 sorts, 10 réactions, 3 sorts par joueur. Une seule boule dans tout le jeu, celle du feu.

**Repères** : 100 PV, course 6 m/s, dash de 4 m toutes les 1,2 s, perso large de 0,8 m. Les reculs sont donnés en mètres pour une cible à 100 PV ; à 50 PV, elle part environ 2,6 fois plus loin.

---

## 1. Les 5 familles

| Famille | En une phrase | Passif : ce que font TOUS ses sorts | Comment on la joue | Sa faiblesse |
|---|---|---|---|---|
| **Feu** | Il ronge. | **Brûlure** : 3 dégâts/s pendant 2 s après le contact | On met la pression de près et on oblige les gens à bouger | Ne repousse presque pas, n'arrête personne. L'eau l'éteint |
| **Glace** | Elle fige. | **Givre** : −12 % de vitesse, 2 s. À la 3e marque, gel de 0,8 s | On prépare le terrain, puis on punit celui qui est figé | Peu de dégâts, il faut anticiper. Le feu la fait fondre |
| **Foudre** | Elle saute. | **Saut** : chaque touche saute sur 1 autre joueur à moins de 3 m, 4 dégâts. Pose aussi Choc, 1,5 s, qui sert aux réactions | On vise les groupes et on frappe au bon moment | Ne repousse pas. En duel, le saut n'a personne à toucher. La pierre l'arrête |
| **Eau** | Elle emporte. | **Trempé** : 3 s, chaque poussée reçue porte 40 % plus loin | On déplace les gens vers le vide, ou vers ses autres sorts | Presque aucun dégât : elle a besoin du bord, de l'arme ou d'un autre sort |
| **Pierre** | Elle bloque. | **Lesté** : pas de dash pendant 1,2 s, puis 2 s sans pouvoir l'être à nouveau | On ferme des passages et on enlève sa fuite à la cible | Lente, on la voit venir. Ses blocs servent aussi aux autres |

### Ce qui change par rapport aux 4 actuelles
- **Feu, glace, foudre : gardées.** La foudre gagne son saut dès le départ. Aujourd'hui il faut une carte, donc on ne voit pas ce qui la rend spéciale. La carte Arc électrique garde ses 2 cibles à 4 m.
- **Magie pure : fondue dans les autres.** Personne ne sait dire ce qu'elle fait en un mot, elle n'a aucune réaction, et son vert est proche de celui du joueur 4. Ses trois idées restent : l'Onde devient la Vague, le Puits devient le Tourbillon, la Doublure devient la Statue.
- **Eau et pierre : ajoutées.** L'une déplace les joueurs, l'autre change le terrain. Aucun élément actuel ne fait ça.
- **Pas de vent, de poison ni de lumière.** Pousser est pris par l'eau, le poison serait une brûlure verte, et la lumière n'a pas de verbe à elle.

### La grammaire de forme
On doit reconnaître la famille **en gris et sans le son**.

| Famille | Silhouette | Geste | Jamais |
|---|---|---|---|
| **Feu** | masse ronde et ventrue, langues qui montent | gonfle, lèche, se ronge | d'arête droite |
| **Glace** | facettes droites, pointes, surface mate | jaillit d'un coup, **ne bouge plus**, casse net | de courbe, ni de mouvement après la pousse |
| **Foudre** | trait brisé qui **relie deux choses** | claque, saute, disparaît | de masse pleine au sol |
| **Eau** | nappe basse et brillante, bord courbe | coule, avance, s'étale | de pointe, ni d'effet plus haut que la taille hors Geyser |
| **Pierre** | gros morceaux irréguliers, peu nombreux | se soulève, retombe lourd, poussière courte | de lumière propre |

Le feu a la seule boule. La glace est immobile, l'eau coule : c'est ce qui les sépare, avant la couleur.

---

## 2. Les 20 sorts

**Règles communes**
- **Appuyer suffit toujours.** Un sort qui se pose vise l'ennemi le plus proche dans un cône de 30° ; sinon, il va au bout de sa portée.
- Un sort touche chaque joueur une seule fois par lancer, sauf mention contraire. Une zone touche au plus toutes les 0,5 s.
- Nos propres sorts ne nous blessent pas et ne nous poussent pas.
- Au plus 2 objets posés par sort et par joueur : au-delà, le plus ancien s'en va avec sa fin animée.
- **Départ de feu et Tourbillon : un seul de chaque par joueur**, parce qu'ils couvrent beaucoup de sol. Le relancer remplace le précédent. Les cartes suivent la même règle (§4).
- La recharge part au début du sort. Pour un sort à maintenir ou à deux appuis, elle part à la fin.

### Feu
| Sort | Bouton | Ce qu'il fait | Chiffres | Comment on l'évite | Seul à faire ça |
|---|---|---|---|---|---|
| **Boule de feu** `SPELL_FIREBALL` | appui | Part tout droit et éclate sur le premier touché | 14 dégâts, 14 m/s, portée 10 m, rayon 0,25 m, recul 0,3 m, recharge 0,7 s | un pas de côté, un bloc, la parade | Le tir simple, celui qu'on relance sans arrêt |
| **Souffle** `SPELL_BREATH` | **maintien** | Tu craches du feu devant toi en marchant à 60 % | cône de 3,5 m et 60°, 8 dégâts toutes les 0,5 s, 1,4 s au plus (3 touches, 24 dégâts), recharge 4 s | sortir du cône, passer dans le dos | Balayer avec le stick pendant qu'il dure |
| **Départ de feu** `SPELL_WILDFIRE` | appui, se pose | Une braise tombe et le feu **grandit tout seul** | portée 7 m, rayon 0,5 m qui passe à 2,2 m en 4 s, éteint à 5 s, 3 dégâts toutes les 0,5 s, un seul par joueur, recharge 6 s | partir tôt, ou l'éteindre avec de l'eau | Une zone petite au début, gênante si on la laisse |
| **Torche** `SPELL_TORCH` | appui, sur soi | Tu prends feu : tu cours plus vite, et tu brûles ceux que tu touches ou frappes | 3 s, vitesse +20 %, contact à 0,9 m, soit l'anneau du joueur : 6 dégâts toutes les 0,5 s, recharge 8 s | s'éloigner, le repousser, le tremper | Ton corps devient l'arme |

### Glace
| Sort | Bouton | Ce qu'il fait | Chiffres | Comment on l'évite | Seul à faire ça |
|---|---|---|---|---|---|
| **Épines** `SPELL_ICE_THORNS` | appui | Des cristaux sortent du sol l'un après l'autre, puis la ligne **se sépare en Y** | tronc de 4 m, puis 2 branches de 3 m à ±25°, large de 0,8 m, 0,45 s pour tout parcourir, 12 dégâts, recul 0,3 m, recharge 3 s | un pas de côté, ou se mettre entre les branches | Plus dangereux de loin sur les côtés que tout droit |
| **Miroir** `SPELL_ICE_MIRROR` | appui, se pose | Une plaque de glace **renvoie les tirs**. Un joueur peut la traverser : elle casse et lui met 2 marques de givre | large de 3 m, à 2 m devant, 5 s, casse après 4 tirs, recharge 6 s | la contourner, la casser, ne pas tirer dedans | Tes propres tirs rebondissent dessus : tu tires dans les coins |
| **Glaçon** `SPELL_ICE_BLOCK` | appui, sur soi, réappui pour casser | Tu deviens un bloc de glace : aucun dégât, mais **on peut te pousser**. Puis tu éclates | bloc 0,9 s (réappui dès 0,4 s), glissade ×1,5 si on te pousse, éclat de 3 m : 8 dégâts, 2 marques, recul 1,3 m, recharge 8 s | se tenir à plus de 3 m, ou le pousser dans le vide | Se protéger en devenant un palet |
| **Collet** `SPELL_ICE_SNARE` | appui, se pose | Un flocon attend au sol. Le premier qui marche dessus est gelé | à 4 m, rayon 0,7 m, prêt en 0,6 s, reste 8 s, 6 dégâts, gel 0,8 s, recharge 5 s | il est toujours visible : le contourner ou le sauter en dash | Il attend qu'on se trompe |

### Foudre
| Sort | Bouton | Ce qu'il fait | Chiffres | Comment on l'évite | Seul à faire ça |
|---|---|---|---|---|---|
| **Éclair** `SPELL_LIGHTNING` | appui | Un fil fin au sol montre la ligne, puis l'éclair tombe dessus **d'un coup**. La direction est fixée à l'appui | fil 0,25 s, ligne de 12 m, rayon 0,4 m, 16 dégâts, recharge 3 s, s'arrête sur un bloc | quitter le fil (en 0,25 s on fait 1,5 m) | Aucun trajet : tout se joue avant |
| **Poteau** `SPELL_POLE` | appui, se pose | Un piquet se plante. Un arc te relie à lui et coupe ceux qui le croisent | posé à 4 m, 5 s, arc actif à moins de 7 m, 7 dégâts toutes les 0,5 s, recharge 8 s | rester du même côté, ou faire tomber le piquet d'une frappe | C'est **toi qui bouges** l'arme en marchant |
| **Nuage** `SPELL_CLOUD` | appui | Un petit nuage s'accroche au-dessus d'un joueur, puis foudroie. **Il passe à celui qu'on touche** | accroche à 8 m, tombe après 3 s, 18 dégâts, rayon 1,2 m, signal pendant 0,7 s, recharge 7 s | le refiler, y compris au lanceur, ou dasher au moment du coup | Il change de victime |
| **Retour** `SPELL_RECALL` | appui, puis **réappui** | Le 1er appui laisse une étincelle au sol. Le 2e montre la ligne un instant, puis t'y ramène en éclair et blesse dessus | étincelle 4 s, 10 m au plus, délai 0,15 s sur place après le réappui, rayon 0,5 m, 14 dégâts, recharge 6 s | ne pas rester entre l'étincelle et lui, s'écarter quand la ligne apparaît | Attaquer puis repartir. Sans sol sous l'étincelle, pas de retour |

### Eau
| Sort | Bouton | Ce qu'il fait | Chiffres | Comment on l'évite | Seul à faire ça |
|---|---|---|---|---|---|
| **Vague** `SPELL_WAVE` | appui | Un mur d'eau bas avance et emporte tout le monde | large de 3 m, 5 m de trajet, 8 m/s, 5 dégâts, recul 2,5 m, flaque de 1,1 m à l'arrivée, recharge 4 s | passer sur le côté, la traverser en dash, se mettre derrière un bloc | Un front large qui avance |
| **Tourbillon** `SPELL_WHIRLPOOL` | appui, se pose | L'eau tourne et **attire** joueurs et tirs. Les tirs en ressortent avec tous les éléments passés dedans | à 6 m, rayon 2,2 m, 3 s, attire à 3,5 m/s, 0 dégât, un seul par joueur, recharge 7 s | courir vers l'extérieur : environ 0,9 s depuis le centre | Regrouper et mélanger |
| **Geyser** `SPELL_GEYSER` | appui, se pose | Le sol fait des bulles, puis l'eau jaillit et éjecte autour | à 7 m, bulles 0,8 s, rayon 1,2 m, 10 dégâts, recul 3,2 m, flaque de 1,2 m, recharge 4 s | sortir des bulles | Choisir de quel côté on veut faire fuir |
| **Glisse** `SPELL_SURF` | **maintien** | Tu surfes et tu tournes au stick. Tu bouscules au passage et tu laisses de l'eau | 1 s au plus, 10 m/s, 8 dégâts, recul 1,8 m, traînée d'eau de 1 m de large pendant 2 s, recharge 7 s | un pas de côté, poser un bloc devant | Piloter une charge. Au-dessus du vide, on tombe |

**Flaque** : reste 4 s, ne blesse pas, trempe et ralentit de 25 %, lanceur compris.

### Pierre
| Sort | Bouton | Ce qu'il fait | Chiffres | Comment on l'évite | Seul à faire ça |
|---|---|---|---|---|---|
| **Pavé** `SPELL_SLAB` | **maintien**, puis lâcher | L'ombre s'éloigne tant que tu tiens. Tu lâches, une grosse dalle passe **par-dessus les murs**. Si elle rate, elle reste là | de 2 à 8 m en 0,8 s, marche à 60 %, vol 0,6 s, rayon 0,8 m, 20 dégâts, recul 0,6 m, bloc d'une case pendant 4 s, recharge 3,5 s | sortir de l'ombre | Choisir la distance, tirer derrière un abri |
| **Muraille** `SPELL_WALL` | appui, puis **réappui** | Un mur sort du sol. Réappuie : **il tombe en avant** | 3 cases, 1,1 m de haut, arrête tous les tirs sauf le Pavé, à 2 m, 5 s. Chute : signal 0,4 s, zone de 3 × 2 m, 18 dégâts, recul 0,3 m, recharge 7 s | ne pas rester devant, le contourner | Un abri qui devient une attaque |
| **Ancre** `SPELL_ANCHOR` | appui, au contact | Tu accroches la cible à un bloc de pierre par une chaîne | portée 2,5 m, 60°, préparation 0,2 s, 8 dégâts, 2 s, la cible reste à moins de 3 m, recharge 6 s | rester loin. Une frappe sur l'ancre la casse | Tenir quelqu'un en laisse. La chaîne le sauve aussi du vide |
| **Statue** `SPELL_STATUE` | appui, se pose | Une statue de toi **répète ton prochain sort** vers l'ennemi le plus proche, puis tombe en morceaux | devant toi, 5 s, occupe une case, copie à 60 % qui pose aussi Lesté, recharge 8 s | la casser en 2 frappes, ou la mettre entre soi et le lanceur | Le même sort de deux endroits, et une réaction toute prête |

### Les 12 sorts actuels
| Sort | Décision | Raison |
|---|---|---|
| Boule de feu | **gardé** | Validée à l'image par le client. C'est la seule boule du jeu |
| Souffle | changé | Devient un vrai maintien ; aujourd'hui c'est un petit cône à chaque appui |
| Tapis de braises | changé en Départ de feu | Un simple rond au sol peut appartenir à n'importe quel élément. Un feu qui grandit, non |
| Pique de glace | changé en Épines | C'était une boule de feu plus rapide |
| Mur de givre | changé en Miroir | Bloquer est maintenant le rôle de la pierre |
| Cercle froid | changé en Glaçon | Il garde son explosion de 3 m, mais on se met en danger pour l'avoir |
| Éclair | changé | Il touche sans prévenir : on ajoute le fil de 0,25 s pour pouvoir l'esquiver |
| Orbe d'orage | **retiré** | C'est une 2e boule. Le Nuage reprend l'idée de l'orage qui suit |
| Poteau électrique | changé | Le code en fait un rond qui blesse. On fait enfin l'arc prévu entre lui et le joueur |
| Onde | changé en Vague | Même rôle, avec un trajet qu'on voit venir |
| Puits | changé en Tourbillon | Même règle, une image que tout le monde comprend |
| Doublure | changé en Statue | Même règle. Elle bloque en plus les tirs |

### Vérification : aucun sort en double
| | Tir ou ligne | Zone posée | Sur soi | Objet ou lien |
|---|---|---|---|---|
| **Feu** | Boule : tir droit · Souffle : cône tenu | Départ de feu : grandit | Torche : aura | |
| **Glace** | Épines : pousse en Y | Collet : attend un pas | Glaçon : bloc, puis éclat | Miroir : renvoie |
| **Foudre** | Éclair : ligne instantanée | | Retour : revenir à un point | Poteau : lien · Nuage : se transmet |
| **Eau** | Vague : front qui avance | Tourbillon : attire · Geyser : minuteur | Glisse : charge pilotée | |
| **Pierre** | Pavé : passe par-dessus | | | Muraille : mur qui tombe · Ancre : laisse · Statue : copie |

Les paires les plus proches, et ce qui les sépare :
- **Retour et Éclair** : l'étincelle seule ne menace personne. Dans les deux cas, un fil au sol veut dire « ça frappe tout de suite ».
- **Poteau et Éclair** : un arc fin qui dure, ou un trait épais de 0,1 s.
- **Épines et Éclair** : l'une avance au sol et s'élargit, l'autre frappe toute sa ligne d'un coup, après un signal.
- **Collet et Geyser** : l'un attend qu'on marche dessus, l'autre part à heure fixe.
- **Miroir et Muraille** : le Miroir laisse passer les gens et renvoie les tirs, la Muraille arrête les deux.
- **Poteau et Ancre** : l'un blesse ceux qui coupent la ligne, l'autre retient sa cible.
- **Torche et Glisse** : la Torche laisse courir normalement, la Glisse remplace la course.

---

## 3. Les réactions

**Règle à dire au joueur : deux éléments différents sur la même personne, il se passe quelque chose.**

Les deux états sont consommés. Une réaction n'en déclenche pas une autre : il faut une nouvelle touche. Une même cible en subit au plus une toutes les 0,5 s. Deux fois le même élément relance seulement sa durée. La réaction appartient à celui qui pose le 2e élément.

### Sur un joueur : les 10 paires
| Paire | Réaction | Ce que ça change | Priorité |
|---|---|---|---|
| Eau + foudre | **Court-circuit** | 8 dégâts à la cible et à **tous les trempés à moins de 4 m**. Leur geste en cours est coupé (charge, maintien, préparation) | **1** |
| Eau + glace | **Prise en glace** | Gel immédiat de 0,8 s, sans attendre 3 marques | **1** |
| Feu + foudre | **Surcharge** | Explosion de 2 m : 10 dégâts, et tout le monde est **projeté** à 1,8 m, cible comprise | **1** |
| Feu + glace | **Fonte** | La glace devient de l'eau : la cible est **trempée**, avec une flaque de 1,5 m sous elle. Prête pour un 3e élément | **1** |
| Feu + eau | **Vapeur** | La brûlure s'éteint. Nuage bas de 2 m, 2,5 s : les tirs y vont deux fois moins vite et les visées automatiques ignorent ceux qui sont dedans | **1** |
| Feu + pierre | **Lave** | Flaque de 1,1 m, 3 s, 3 dégâts toutes les 0,5 s, sous quelqu'un qui ne peut pas dasher | 2 |
| Glace + foudre | **Éclatement** | Le givre saute : un éclat par marque (1 à 3) vise les **autres** joueurs, 5 dégâts et 1 marque chacun. La cible est libérée | 2 |
| Foudre + pierre | **Aimant** | Pendant 2,5 s, tous les tirs à moins de 2,5 m **tournent vers la cible** | 3 |
| Glace + pierre | **Cul-de-sac** | Trois blocs sortent en arc **dans son dos**, 2 s. Elle ne peut plus reculer | 3 |
| Eau + pierre | **Boue** | Flaque de 1,5 m, 4 s : dedans, **ni dash ni recul**, pour personne | 3 |

Changements : le Choc thermique (10 dégâts, rien d'autre) devient la Fonte. La Surcharge pousse. L'Éclatement ne demande plus un gel complet.

### Entre les sorts, dans la map
Vrai quel que soit le lanceur.

| Paire | Ce qu'on voit | Priorité |
|---|---|---|
| Eau + foudre | Flaque, Vague ou Tourbillon **électrisés** : 4 dégâts toutes les 0,5 s, 3 s | **1** (flaque déjà codée) |
| Feu + eau | L'eau **éteint** le Départ de feu et la Torche, et laisse de la vapeur | **1** |
| Feu + foudre | La foudre fait **sauter le feu au sol** : une Surcharge au centre, et le feu disparaît | **1** |
| Feu + glace | Miroir, Collet et cristaux **fondent en flaque** | 2 (mur déjà codé) |
| Glace + eau | Une flaque devient du sol gelé (1 marque en entrant). Une **Vague touchée par la glace s'arrête et devient un Miroir** | 2 |
| Glace + foudre | L'Éclair qui touche un Miroir repart **en deux** | 2 |
| Feu + pierre | Un bloc touché par le feu **fond en lave**. C'est la réponse à un mur gênant | 2 |
| Glace + pierre | Le bloc se couvre de glace et **renvoie les tirs** | 3 |
| Foudre + pierre | Le bloc arrête l'éclair et le garde 3 s : le premier qui le touche prend 8 dégâts | 3 |
| Eau + pierre | Un bloc posé dans une flaque la change en **boue** | 3 |

**Si tout ne peut pas être fait** : les 5 réactions de priorité 1 sur un joueur, plus les 3 de la map. Elles donnent déjà des chaînes à trois éléments, par exemple glace, feu, foudre : givre, Fonte, Court-circuit.

---

## 4. Les cartes et les combos

### Comment les cartes marchent sur les 20 sorts
Aucune carte n'est réservée à un sort. La règle est écrite par type, pas sort par sort.

| Carte | Tir ou ligne | Zone posée | Sur soi | Objet ou lien |
|---|---|---|---|---|
| **Ricochet** | repart sur un mur | saute une fois 2 m plus loin | tu rebondis sur les murs et les joueurs | fait rebondir les tirs qui le touchent |
| **Charge creuse** | explose au bout | explose en finissant | explose quand l'effet s'arrête | explose quand il disparaît |
| **Fourche** | trois lignes | trois petites zones | deux doubles partent sur les côtés | trois petits objets en éventail |
| **Comète** | laisse sa trace au sol | dure 50 % de plus | trace derrière toi | trace entre lui et toi |
| **Écho** | repart 0,35 s après | revient au même endroit | un fantôme refait l'action | l'objet revient une fois |
| **Gros calibre** | plus large et plus lent | plus grande | portée de contact plus grande | plus grand |
| **Grappin** | ramène la cible | pousse vers le centre | attire ceux que tu touches | attire ceux qui le touchent |
| **Échange** | échange avec le 1er touché | échange avec le 1er qui entre | échange au 1er contact | échange avec le 1er qui le touche |

**Lancement automatique.** Écho, Doublé, Relais, Leurre et Statue lancent un sort sans qu'on tienne le bouton. Chaque sort a donc une version automatique :
- **Identique** : Boule, Départ de feu, Épines, Miroir, Collet, Éclair, Poteau, Nuage, Vague, Tourbillon.
- **Vise l'ennemi le plus proche** : Geyser, Pavé, Ancre (s'il est à portée).
- **Raccourci** : Souffle crache une fois ; Torche brûle 1 s autour du point de départ ; Glaçon éclate sans bloc ; Retour trace un éclair de 5 m sans déplacer personne ; Glisse envoie une vague étroite de 5 m ; Muraille sort et tombe aussitôt.
- **Statue** : la copie est un simple bloc qui ne répète rien.

**Départ de feu et Tourbillon, un seul par joueur, avec les cartes :**
- **Écho** : il attend la fin du premier, puis le refait une fois au même endroit, deux fois moins longtemps.
- **Fourche** : trois petites zones de 1,25 m de rayon au plus. Elles comptent pour une seule et ne couvrent pas plus de sol qu'une grande.
- **Statue, Doublé, Relais, Leurre** : la copie n'en crée pas une 2e. Elle **déplace** celle qui est là vers sa propre cible et lui ajoute ses éléments. Le temps restant et la taille ne changent pas. S'il n'y en a aucune, la copie la crée.
- **Gros calibre** : 2,6 m de rayon au plus. **Ricochet** : la zone saute, elle ne se dédouble pas.
- Relancer le sort efface aussi l'Écho et le Rallumage en attente.

Œil du cyclone, Feu d'artifice et Fourche sur un tir utilisent un **petit éclat par famille** : flammèche, aiguille, étincelle, goutte, caillou.

### 10 combos
Les cartes citées existent déjà.

| # | Nom | Ce qu'il faut | Ce qui se passe |
|---|---|---|---|
| 1 | **Baignoire** | Tourbillon + Éclair | Tu attires 2 ou 3 joueurs dans l'eau, tu attends une demi-seconde qu'ils se serrent, tu tires au centre : l'arc saute sur tous les trempés à moins de 4 m |
| 2 | **Curling** | Vague + Épines + épée lourde | Lance la Vague à moins de 3 m, puis les Épines : la cible est encore devant la fourche, donc gelée. Dashe et frappe pour l'envoyer vers le bord. De plus loin, vise avec une branche |
| 3 | **Billard** | Miroir + Boule de feu avec Ricochet + arc avec Ricochet | Tes tirs reviennent dans le dos de gens cachés |
| 4 | **Volcan** | Statue + Départ de feu | La copie rejoint ton feu et lui ajoute la pierre : qui marche dedans reçoit les deux, et la Lave s'ouvre sous lui |
| 5 | **Refile-le** | Nuage + épée lourde avec Batte | Tu accroches le nuage à quelqu'un, puis tu l'envoies dans le tas : le nuage passe à un autre, ou foudroie tout le groupe |
| 6 | **Tournedos** | Ancre + Souffle + Sangsue sur Souffle | Mets-toi sur l'ancre : la cible ne peut pas aller à plus de 3 m, le Souffle porte à 3,5 m, et tu te soignes. La pierre et le feu ouvrent en plus une Lave |
| 7 | **Aller simple** | Retour + Grappin sur la lance | Tu laisses l'étincelle, tu ramènes quelqu'un sur ta ligne, puis tu reviens à travers lui. Il a 0,15 s pour s'écarter |
| 8 | **Clôture** | Poteau + Comète sur Poteau + disque | L'arc laisse une trace au sol, le disque revient à travers ceux qui l'évitent |
| 9 | **Domino** | Muraille avec Charge creuse + arbalète avec Givre | Le mur protège ta recharge. Il tombe, explose, et les ralentis sont dessous |
| 10 | **Boule de nerfs** | Torche + Miniature + Double dash + Corps à corps | Petit, rapide et en feu, tu traverses la mêlée. Les coups d'arme ramènent la Torche plus tôt |

### Boucles et abus, avec leur garde-fou
| Risque | Garde-fou |
|---|---|
| Un tir rebondit sans fin entre deux Miroirs | 3 renvois au plus par tir, 25 m de trajet au plus |
| Statue + Doublé + Relais + Écho se relancent entre eux | **Une copie n'est jamais recopiée** et n'active ni Doublé, ni Relais, ni Statue |
| Vague + glace + Collet : jamais libre | Après un gel, 2,5 s sans pouvoir être regelé, toutes sources confondues |
| Ancre + Pavé + Muraille : plus jamais de dash | Lesté 1,2 s, puis 2 s de répit. L'Ancre limite la distance, pas les coups ni les sorts |
| Glaçon + Retour + Garde + Sursis : intouchable | La recharge de Glaçon ne descend jamais sous 4 s |
| Corps à corps + Dos au mur : sorts en continu | Une recharge ne descend jamais sous 40 % de sa valeur de départ. La Boule reste à 0,7 s |
| Le Nuage passe en boucle entre deux joueurs | Son minuteur de 3 s ne repart jamais. 0,5 s avant de pouvoir le rendre |
| Pavé + Tout ou rien + Mèche + Peau de verre = 112 dégâts | Le plafond de 60 par coup, déjà codé |
| Vague + Geyser près du bord : mort sans réponse | Moins de 1 s après une poussée d'eau, la suivante du même joueur est réduite de moitié |
| Flaques et feux partout à 4 joueurs | 2 objets par sort et par joueur, un seul Départ de feu et un seul Tourbillon. Moins d'un quart du sol couvert, mesuré par le QA |

---

## 5. Trois sorts ou quatre : **trois**

| | 4 sorts | 3 sorts |
|---|---|---|
| Boutons en combat | 7 | **6** |
| Sorts à surveiller à 4 joueurs | 16 | **12** |
| Trios ou quatuors possibles, avec 20 sorts | 4 845 | **1 140, et 7 980 avec les 7 armes** (3 465 aujourd'hui : 12 sorts, 4 emplacements) |
| Places pour les cartes (sorts, arme, dash, parade) | 18 | **15** |
| Dans une partie de 13 rounds (12 choix) | 3 choix partent en sorts, 9 en cartes pour 18 places | **2 choix en sorts, 10 cartes pour 15 places** |

- **On perd un bouton, pas de la variété** : passer de 12 à 20 sorts fait plus que compenser.
- **Les builds se voient plus tôt.** Les cartes se concentrent sur moins d'actions, et les sorts à 3 places pleines arrivent dans presque toutes les parties.
- **Chaque sort compte.** Avec quatre, il y en a souvent un qu'on oublie.
- **Le revers** : moins de lancers. Les recharges de ce document sont déjà réglées pour trois sorts.

### Les boutons
| Manette | Action | Clavier |
|---|---|---|
| L1 | sort 1 | clic droit |
| R1 | sort 2 | A |
| R2 | sort 3 | E |
| **L2 (libéré)** | **parade**, en plus de Rond / B | F |

La parade gagne à passer sur L2 : aujourd'hui, il faut lâcher le stick de visée pour parer. Rond continue de marcher, donc personne n'a rien à réapprendre. Le HUD passe à 3 crans : L1, R1, R2.

### Quand arrive chaque sort
| Moment | Choix |
|---|---|
| Avant le round 1 | l'arme, puis le **sort 1** : 3 sorts de 3 familles différentes |
| Après le round 1 | le **sort 2** : 3 sorts de 3 familles différentes |
| Après le round 2 | 3 cartes |
| Après le round 3 | le **sort 3** : 2 sorts et 1 carte, pour ceux qui veulent attendre |
| Ensuite | 3 cartes. S'il manque un sort, l'une des trois en est un. Sinon, un sort de remplacement au plus une fois sur deux |

Tout le monde a donc 2 sorts dès le round 2 : on voit une réaction dans la première minute de jeu.

### Ce que ça change pour les cartes déjà faites
| Carte ou règle | Effet |
|---|---|
| **« Sur quoi ? »** | 6 réponses au lieu de 7. L2 et Rond désignent tous les deux la parade |
| **Remplacer un sort** | **Les cartes restent sur le bouton** et passent au nouveau sort, comme pour les armes. On ne perd jamais une carte |
| **Doublé** | Inchangé (40 %). Avec trois sorts, on alterne plus facilement |
| **Relais** | Aujourd'hui, un tir simple part de la cible. Proposé : le **sort suivant** part, dans l'ordre L1, R1, R2, à 50 %. Le joueur choisit donc son enchaînement en rangeant ses sorts |
| **Chaos** | Inchangé, 6 actions à mélanger |
| **Brasier, Givre, Arc électrique** | Inchangées. Deux sœurs à ajouter : **Averse** (eau) et **Gravats** (pierre) |
| **Évolutions** | Pas codées. Les 24 prévues étaient réservées à un sort chacune, ce qui casse la règle « aucune carte réservée ». Remplacées par **2 par famille, soit 10**, valables sur n'importe quel sort de la famille |

| Famille | Évolution 1 | Évolution 2 |
|---|---|---|
| Feu | **Contagion** : la brûlure passe aux joueurs à moins de 1,5 m | **Rallumage** : le sort repart une fois là où il s'est éteint |
| Glace | **Froid net** : une cible déjà givrée est gelée tout de suite | **Débris** : ce qui casse lance 3 aiguilles |
| Foudre | **Grand saut** : le saut touche 3 joueurs | **Orage** : la foudre retombe au même endroit 0,6 s après |
| Eau | **Marée** : le sort revient en sens inverse | **Crue** : ses flaques grandissent de moitié en 4 s |
| Pierre | **Réplique** : ses blocs s'écroulent et frappent à 1,5 m autour | **Carrière** : chaque sort laisse un bloc, touché ou non |

---

## 6. Besoins pour l'image et le son

### Règles pour rester calme
Le client veut des effets propres, qui ne ressortent pas trop du décor. On part de la direction déjà essayée dans la rue des lanternes : pas de contour, tons doux, lumière posée sur le sol.

1. **Vif seulement à l'instant du danger**, 0,15 s au plus. Le reste du temps, à peu près moitié moins lumineux et moins saturé.
2. **Ce qui blesse bouge et éclaire. Ce qui ne blesse pas est calme et sans lumière.**
3. Le bord dessiné est le vrai bord de la zone.
4. Une zone qui dure reste sous le genou (0,5 m). Rien d'opaque devant un perso.
5. Un effet terminé a disparu en 0,5 s.
6. Un sort fréquent a un son court et discret. Un sort à longue recharge peut prendre plus de place.

**Son par famille** : feu, souffle grave et crépitement ; glace, craquement et tintement ; foudre, claquement sec et grésillement ; eau, froissement et ploc rond ; pierre, choc grave et raclement. Des bruitages simples, peu transformés. Les états (Brûlure, Givre, Trempé, Lesté) sonnent quand on les reçoit, jamais à chaque dégât. Niveaux et priorités : `docs/audio/sorts/SONS_SORTS.md`.

### Une ligne par sort
Durées en secondes. La taille est celle de la vraie zone.

| Sort | Départ | Trajet ou durée | Impact | Fin | Taille | Doit absolument se lire | Son |
|---|---|---|---|---|---|---|---|
| **Boule de feu** | 0,1 : la flamme gonfle dans la main | 0,7 au plus : boule qui roule | 0,3 : rideau de flammes court | 0,4 : braises | rayon 0,25 m | pas de zone à l'impact | souffle court, pouf |
| **Souffle** | 0,1 : le perso se penche | 1,4 : langues de la bouche | par touche : flammes sur la cible | 0,3 | cône 3,5 m, 60° | le bout et les côtés du cône | souffle continu, s'arrête net |
| **Départ de feu** | 0,3 : braise jetée | 5 : le feu gagne du terrain | flammèche sur qui y entre | 0,5 : rétrécit | rayon 0,5 à 2,2 m, flammes sous 0,5 m | le bord vif, et qu'il grandit. Centre sombre, mais avec des braises partout : il blesse aussi | petite allumette, puis feu qui s'épaissit |
| **Torche** | 0,2 : feu des pieds aux épaules | 3 : l'anneau prend feu par son bord extérieur, sa couleur reste visible ; flammes derrière le corps | flammèche au contact | 0,3, clignote 0,5 avant | rayon 0,9 m | qui est en feu, et bientôt fini | « wouf », puis crépitement léger |
| **Épines** | 0,1 : le pied frappe le sol | 0,45 : cristaux un par un | pointe plus haute sous la cible | 1 debout, puis 0,3 | 4 m + 2 × 3 m, large 0,8 m | l'endroit où ça se sépare | craquements qui accélèrent |
| **Miroir** | 0,15 : la plaque monte | 5 : immobile, bord en pointes, reflet léger | 0,1 : éclat au point de renvoi | 0,3 : casse net | 3 m × 0,3 m | qu'il renvoie, et combien de fissures | seul de la glace à tenir une note, au renvoi |
| **Glaçon** | 0,1 : la glace prend le corps | 0,9 : bloc, le perso visible dedans ; cercle à dents de 3 m au sol dès le début | 0,2 : éclat en couronne | 0,4 | bloc 1 m, éclat 3 m | invulnérable, et le bord à 3 m | prise sèche, silence, éclat |
| **Collet** | 0,6 : flocon qui se dessine | 8 : flocon mat au sol | 0,1 : pointes qui se ferment | 0,3 | rayon 0,7 m | pas prêt, ou prêt | déclic, puis deux claquements serrés |
| **Éclair** | 0,25 : fil fin **au sol**, au centre de la ligne | aucun | 0,1 : trait brisé épais | 0,15 | 12 m, large 0,8 m | le fil, avant le coup | petit grésil, claquement sec ; l'alerte, c'est l'image |
| **Poteau** | 0,2 : le piquet se plante | 5 : arc continu, deux fois plus fin que l'Éclair | étincelle sur qui coupe | 0,2 | arc de 7 m, large 0,3 m | actif ou coupé (trop loin) | muet, zap au contact |
| **Nuage** | 0,4 : file vers la cible | 3 : petit nuage à 0,6 m au-dessus de la tête, avec son ombre au sol | 0,15 : éclair vertical | 0,3 | rayon 1,2 m au coup | **qui le porte**, et les 0,7 dernières secondes | seul à ronronner, 3 tics, claquement |
| **Retour** | 0,1 : étincelle au sol | 4 : étincelle seule, et petites étincelles aux pieds du lanceur ; puis fil au sol 0,15 après le réappui | 0,1 : éclair sur la ligne | 0,2 | 10 m, large 1 m | à qui est l'étincelle, puis la ligne | clic, puis aspiration à l'envers et claquement |
| **Vague** | 0,15 : l'eau se lève | 0,6 : front courbe qui avance | éclaboussure dans le sens de la poussée | 0,3, flaque 4 | 3 m × 5 m | la largeur et le sens | un froissement qui monte une seule fois, ploc |
| **Tourbillon** | 0,3 : l'eau se met à tourner | 3 : spirale basse | aucun | 0,4 | rayon 2,2 m | le bord, et que ça tire vers le centre | eau qui tourne, régulière |
| **Geyser** | 0,8 : bulles de plus en plus serrées | aucun | 0,3 : colonne étroite de 2 m | 0,4, flaque 4 | rayon 1,2 m | le moment où ça part | bulles qui accélèrent, jet (enregistrement de bulles à trouver) |
| **Glisse** | 0,1 : l'eau soulève les pieds | 1 : petite vague sous le perso | éclaboussure de côté | 0,2, traînée 2 | large 1 m, jusqu'à 10 m | la direction | glissement continu |
| **Pavé** | 0 à 0,8 : dalle soulevée, ombre qui s'éloigne | 0,6 : vol haut, la dalle n'est grande qu'à la chute | 0,2 : choc, 4 à 6 gros morceaux | bloc 4, se fissure 1 avant | rayon 0,8 m, puis 1 case | l'ombre au sol | raclement, silence, choc grave |
| **Muraille** | 0,25 : 3 blocs sortent | 5 : immobile, 1,1 m de haut | chute : penche 0,4, choc 0,2 | 0,4 : gravats | 3 cases, chute 3 × 2 m | le sens de la chute | grondement, craquement, choc |
| **Ancre** | 0,2 : bras en arrière | 2 : chaîne ; cercle de 3 m seulement quand elle est tendue (cible à plus de 2,4 m) | 0,1 : l'ancre se plante | 0,3 : chaîne cassée | cône 2,5 m, laisse 3 m | la limite des 3 m | choc mat, maillons quand elle se tend |
| **Statue** | 0,25 : monte du sol | 5 : pose figée unique, sur un socle | 0,2 : ses yeux s'allument, puis le sort copié | 0,4 : tombe en morceaux | 1 case | **ce n'est pas un joueur** : toute grise, sans anneau | pierre qui frotte, effritement |

### Réactions
| Réaction | Image, durée | Doit se lire | Son |
|---|---|---|---|
| Court-circuit | arcs entre les trempés, 0,2 | qui est relié | éclaboussure, puis un zap par joueur relié, 3 au plus |
| Prise en glace | l'eau du corps devient bloc, 0,1 | libre dans 0,8 s | craquement sec |
| Surcharge | flash étroit et souffle au sol, 0,3 | le bord à 2 m | un claquement puis une bouffée, 0,4 s au plus |
| Fonte | les cristaux coulent, 0,3 | la flaque | tintement qui devient ploc |
| Vapeur | nuage blanc sous la taille, 2,5 | les persos restent visibles | « pschh » de 0,8 s, puis nuage muet |
| Lave | croûte sombre, fentes orange, 3 | elle blesse | bouillonnement lourd |
| Éclatement | 1 à 3 aiguilles, 0,3 | vers qui elles partent | verre brisé |
| Aimant | petits cailloux qui tournent autour des pieds, 2,5 | qui attire les tirs | petits cailloux qui s'entrechoquent |
| Cul-de-sac | 3 blocs dans le dos, 2 | où est l'ouverture | trois chocs secs et un craquement de glace |
| Boue | nappe brune et mate, 4 | elle ne blesse pas | succion |

**Déjà dessiné et réutilisable** (branche `claude/vfx-sorts-6411ce`) : la boule de feu validée ; les cristaux à facettes pour Épines et Glaçon ; les arcs pour Éclair et Poteau ; la couronne d'éclaboussures et la flaque pour Geyser ; les gros morceaux et la poussière pour Pavé. La boule d'eau, le rocher qui roule et la lance de glace ne servent plus.

---

## 7. Ordre de production

| Lot | Contenu | Ce qu'on vérifie |
|---|---|---|
| **1. La preuve** | 3 familles, 6 sorts : **Boule de feu, Départ de feu, Éclair, Nuage, Vague, Tourbillon**. 3 réactions : Court-circuit, Surcharge, Vapeur. 3 sorts par joueur, parade sur L2, les 6 autres sorts actuels hors du tirage | Trois familles se jouent-elles vraiment autrement ? |
| **2. Glace** | Épines, Miroir, Glaçon. Prise en glace, Fonte, Éclatement. Carte Averse | Les chaînes à trois éléments |
| **3. Pierre** | Pavé, Muraille, Statue. Lave. Carte Gravats, nouveau Relais | Perdre son dash est-il drôle ou pénible ? |
| **4. Le reste** | Souffle, Torche, Collet, Poteau, Retour, Geyser, Glisse, Ancre | Équilibre, choix au tirage |
| **5. Finitions** | Aimant, Cul-de-sac, Boue, 10 évolutions | Parties longues |

Pourquoi ce premier lot : la boule de feu est déjà validée, le Tourbillon et l'Éclair reprennent des règles qui existent, et seul le Nuage est vraiment nouveau. Chaque lot passe par des **formes grises jouables d'abord**, puis l'image, puis le son.

**Critères de réussite du lot 1**
- 8 testeurs sur 10 expliquent un sort après l'avoir vu une fois.
- 9 sur 10 nomment la famille sur une image en gris.
- 9 sur 10 disent en moins d'une seconde si une zone au sol blesse.
- Au moins 2 réactions par round à 4 joueurs, dont une voulue par le joueur.
- Aucun joueur ne perd de vue son perso plus de 0,5 s.
- Sur 20 parties, chaque sort est pris dans 10 à 70 % de ses offres. Si la foudre passe sous 10 % en duel, on monte son Éclair de 16 à 18.

### Questions au client
1. **Cinq familles (feu, glace, foudre, eau, pierre), et la magie pure disparaît ?** Recommandé : oui. Ses trois sorts continuent sous une forme plus claire : Vague, Tourbillon, Statue.
2. **Trois sorts sur L1, R1 et R2, et L2 devient un deuxième bouton de parade ?** Recommandé : oui. On pare sans lâcher la visée.
3. **La pierre peut-elle bloquer le dash 1,2 s ?** Recommandé : oui, avec 2 s de répit. C'est sa seule vraie menace contre un joueur. Si tu trouves ça frustrant au test, on passe à un dash deux fois plus court.

---

## 8. Accord image et son

Proposition du game design, à valider par le client comme le reste. Sources : `SORTS-objections-image.md` (branche `claude/vfx-sorts-6411ce`) et `docs/audio/sorts/SONS_SORTS.md`.

### Image
| Objection | Décision |
|---|---|
| Tourbillon trop grand | **Accepté** : rayon 2,2 m au lieu de 3, un seul par joueur. En échange, il attire à 3,5 m/s et recharge en 7 s |
| Vague trop grande | **Accepté** : 3 m de large sur 5 m, contre 4 sur 6,5. Même recul |
| Trop de Départs de feu | **Accepté** : un seul par joueur, cartes et copies comprises |
| Départ de feu, centre presque éteint | **Refusé tel quel** : le centre blesse, un trou sombre ferait croire à un abri. Bord vif, centre sombre avec des braises partout |
| Cercles de Glaçon et d'Ancre qui se croisent | **Accepté** : Glaçon pendant le bloc seulement, Ancre quand la chaîne est tendue |
| Retour ressemble à Éclair | **Accepté, avec un ajout** : plus de fil pendant 4 s, ligne visible 0,15 s avant le retour. Sans fil, on ne sait plus à qui est l'étincelle : le lanceur en a de petites aux pieds |
| Poteau ressemble à Éclair | **Accepté** : arc fin et continu. La zone qui blesse reste de 0,3 m |
| Torche, zone invisible | **Accepté** : l'anneau prend feu, par l'extérieur pour garder la couleur du joueur |
| Éclair, fil décalé | **Accepté** : fil au sol |
| Nuage devant le visage | **Accepté** : 0,6 m au-dessus de la tête, ombre au sol |
| Glaçon, bord non annoncé | **Accepté** : le givre dessine les 3 m dès le début |
| Muraille qui cache les joueurs | **Accepté** : 1,1 m de haut. Elle arrête toujours les tirs |
| Pavé devant les persos | **Accepté** : vol haut, l'ombre dit la zone |
| Statue prise pour un joueur | **Accepté** : socle, pierre unie, pose unique, pas d'anneau |
| Test en gris : Miroir et Départ de feu | **Accepté** : Miroir en pointes, flammes sous 0,5 m. À vérifier avec des joueurs |

### Son
| Objection | Décision |
|---|---|
| Miroir, Collet et Épines se confondent | **Accepté** : une note, un double claquement, une série qui accélère |
| Nuage et Poteau se confondent | **Accepté** : seul le Nuage ronronne, le Poteau zappe au contact |
| Retour et Éclair se confondent | **Accepté** : aspiration à l'envers, calée sur les 0,15 s de délai |
| L'Éclair ne s'esquive pas à l'oreille | **Accepté** : l'image prévient, le son confirme |
| Brûlure permanente | **Accepté** : son à la pose seulement, pareil pour les autres états |
| Vapeur trop longue | **Accepté** : 0,8 s de son, le nuage dure toujours 2,5 s |
| Aimant inaudible | **Accepté** : cailloux qui s'entrechoquent |
| Court-circuit proche de l'Éclair | **Accepté** : l'eau d'abord, puis un zap par joueur relié, 3 au plus |
| Trois « boum » | **Accepté** : Surcharge en claquement puis bouffée, 0,4 s au plus |
| Quatre sons d'eau continus | **Accepté** : montée, rotation, glissement, bulles. Le Geyser n'est pas fini tant que les bulles manquent |
| Cul-de-sac ressemble à la Muraille | **Accepté** : chocs secs et craquement de glace |

### À refaire après cet accord
- **Planche** : Tourbillon à 2,2 m, Vague à 3 m, Retour sans fil avec étincelles aux pieds, Muraille à 1,1 m.
- **Son** : Vague raccourcie, car son trajet passe de 0,8 à 0,6 s.
