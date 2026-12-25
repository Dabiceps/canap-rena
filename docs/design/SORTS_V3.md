# Les sorts, version 3

**Validé par le client le 2026-12-23 pour un premier lot à essayer. Rien n'est codé, rien n'a été joué.** Les chiffres sont des valeurs de départ. Ce document remplace `SORTS.md` et `SORTS_V2.md`.

**L'essentiel** : 7 familles, 21 sorts, 3 sorts par joueur. Le passif de chaque famille se pose aussi sur l'arme, avec une carte.

**D'où viennent les sorts** : 16 sont choisis ou décrits par le client. 5 sont proposés ici, marqués **(à valider)** : Zigzag, Gros caillou, Saute de vent et deux des trois ombres. Le client avait demandé qu'on cherche dans ces directions.

**Repères** : 100 PV, course 6 m/s, dash de 4 m toutes les 1,2 s, arène de 14 à 18 m. Reculs en mètres pour une cible à 100 PV. « Rech. » = recharge.

## 1. Les 7 familles

Chaque passif marche pareil, que ce soit un sort ou l'arme qui touche.

| Famille | Passif | Comment on la joue |
|---|---|---|
| **Feu** | **Brûlure** : 3 dégâts/s pendant 4 s. En touchant quelqu'un, tu la lui refiles avec le temps qui reste (pas de retour avant 1 s) | En mouvement : tirer, courir, voler |
| **Glace** | **Givre** : 1 marque, −12 % de vitesse, 2 s. À la 3e marque, gel de 0,8 s, puis 2,5 s sans pouvoir être regelé | On prépare le terrain, puis on punit |
| **Foudre** | **Saut** : un arc part vers 1 voisin à moins de 3 m, 4 dégâts. Sans voisin, il revient sur la cible 0,3 s après | Vite et précis : l'angle compte |
| **Eau** | **Trempé** : 3 s, les poussées suivantes portent 40 % plus loin | On emporte les gens vers le bord |
| **Pierre** | **Lesté** : le dash est deux fois plus court pendant 1,5 s, puis 2 s de répit | On change le terrain |
| **Vent** | **Dérive** : pendant 1,5 s, une brise pousse la cible à 1,2 m/s **dans le sens du coup reçu**. Elle s'arrête au bord du vide | On change la direction des choses |
| **Ombres** | **Ombre collée** : 3 s. Le prochain coup reçu est refait 0,5 s plus tard, à 40 %, à l'endroit où il a touché. Bouger suffit à l'éviter | On attaque de deux endroits |

Lesté remplace le « pas de dash » d'avant : on garde le contrôle de son perso, juste moins bien.

### Les reconnaître en gris, sans le son
| Famille | Silhouette | Geste | Jamais |
|---|---|---|---|
| **Feu** | masse ronde, langues qui montent | gonfle, lèche | d'arête droite |
| **Glace** | facettes et pointes, mates | jaillit, ne bouge plus, casse net | de courbe |
| **Foudre** | trait brisé | claque et disparaît | de masse pleine |
| **Eau** | nappe basse, bord courbe et brillant | coule, avance | de pointe |
| **Pierre** | gros morceaux, peu nombreux | se soulève, retombe lourd | de lumière |
| **Vent** | **presque rien** : 3 à 5 traits courbes et fins, plus la poussière et les feuilles de la map | tourne, file | de forme pleine, ni de bord épais |
| **Ombres** | **silhouette plate et debout**, comme découpée dans du papier noir, bas effiloché | glisse sans bouger les jambes | de volume, de visage, d'anneau |

**Une ombre ne se confond avec rien.** L'ombre normale d'un perso est couchée et floue ; celle d'un sort est debout, plate et nette, haute de 1,4 m au lieu de 2 m. Le picto de son propriétaire (cercle, triangle, carré, losange) est percé dans son torse : on voit le sol à travers.

Pour tous : vif seulement à l'instant du danger, rien d'opaque devant un perso, jamais la couleur d'un joueur, aucune zone qui dure au-dessus du genou.
## 2. Les 21 sorts

Un sort touche chaque joueur une fois par lancer, sauf mention contraire. Nos sorts ne nous blessent pas.

### Feu
| Sort | Boutons, et ce qu'on voit | Chiffres | Défense |
|---|---|---|---|
| **Boule de feu** `SPELL_FIREBALL` | Appui. La boule file tout droit et éclate sur le premier touché | 14 dégâts, 14 m/s, 10 m, recul 0,3 m, rech. 0,7 s | pas de côté, bloc, parade |
| **Traînée de poudre** `SPELL_POWDER_TRAIL` | Maintiens et cours : la poudre coule derrière toi. Lâche : le feu remonte le tracé. **Boucle fermée : l'intérieur saute** | 3 s ou 14 m, feu à 18 m/s, ligne 14 dégâts, boucle 24 et recul 2,5 m, rech. 6 s | sortir du dessin, frapper la ligne pour la couper, l'allumer trop tôt |
| **Réacteur** `SPELL_JET` | Maintiens et vise **à l'opposé** d'où tu veux aller. Tu voles, même au-dessus du vide | 1,2 s, 9 m/s, jet de 2,5 m derrière toi, 5 dégâts toutes les 0,3 s (15 au plus), rech. 7 s | quitter le jet, attendre l'atterrissage, le frapper en vol |

### Glace
| Sort | Boutons, et ce qu'on voit | Chiffres | Défense |
|---|---|---|---|
| **Pic fendu** `SPELL_SPLIT_SPIKE` | Appui. Un pic part au ras du sol. **S'il touche quelqu'un, il se casse et des éclats sortent dans son dos**, en éventail. S'il rate, il se brise sans rien faire | pic 10 dégâts, 18 m/s, 7 m ; 3 éclats à −20°, 0 et +20°, 4 m, 8 dégâts ; **5 éclats si la cible est déjà givrée** ; rech. 2,5 s. Les éclats ne retouchent pas la cible | pas de côté, et **ne pas rester derrière quelqu'un** |
| **Miroir** `SPELL_ICE_MIRROR` | Appui. Une plaque de glace se dresse et **renvoie les tirs**, les tiens aussi. Un joueur peut la traverser : elle casse | 3 m de large, à 2 m devant, 5 s, 4 tirs, 2 marques à qui la traverse, rech. 6 s | la contourner, la casser, ne pas tirer dedans |
| **Collet** `SPELL_ICE_SNARE` | Appui. Un flocon se pose au sol. Le premier qui marche dessus est gelé | à 4 m, rayon 0,7 m, prêt en 0,6 s, reste 8 s, 6 dégâts, gel 0,8 s, 2 posés au plus, rech. 5 s | toujours visible : le contourner ou le sauter en dash |
| **Glaçon** `SPELL_ICE_BLOCK` | Appui : tu deviens un bloc. Réappui : tu éclates. Intouchable, mais **on peut te pousser** | 0,9 s (réappui dès 0,4 s), glissade ×1,5, éclat de 3 m, 8 dégâts, 2 marques, recul 1,3 m, rech. 8 s | s'écarter à 3 m, ou le pousser dans le vide |

### Foudre
| Sort | Boutons, et ce qu'on voit | Chiffres | Défense |
|---|---|---|---|
| **Éclair** `SPELL_LIGHTNING` | Appui. Un fil au sol montre la ligne, puis l'éclair tombe dessus d'un coup | fil 0,25 s, 12 m, large 0,8 m, 16 dégâts, rech. 3 s, arrêté par un bloc | quitter le fil |
| **Retour** `SPELL_RECALL` | Appui : une étincelle reste au sol. Réappui : tu y reviens en éclair, à travers les gens | étincelle 4 s, 10 m au plus, ligne visible 0,15 s, 14 dégâts, rech. 6 s | ne pas rester entre lui et l'étincelle |
| **Zigzag** `SPELL_ZIGZAG` **(à valider)** | Appui : un éclair court au sol. **Chaque réappui le fait tourner net là où tu vises**, 3 fois. Il laisse son tracé brisé derrière lui | 9 m/s, 14 m en tout, 10 dégâts, **+4 par virage** (22 au plus), rech. 4,5 s. Tu peux marcher pendant ce temps | bouger au moment du virage, le bloquer, le parer |

### Eau
| Sort | Boutons, et ce qu'on voit | Chiffres | Défense |
|---|---|---|---|
| **Vague** `SPELL_WAVE` | Appui. Un mur d'eau bas avance et emporte tout le monde | 3 m de large, 5 m de trajet, 8 m/s, 9 dégâts (5 avant la v10 : trop peu pour se voir), recul 2,5 m, rech. 4 s | le côté, la traverser en dash, un bloc |
| **Glisse** `SPELL_SURF` | Maintiens : tu surfes et tu tournes au stick. **Tu embarques ceux que tu percutes devant toi**, puis tu t'arrêtes et ils partent | 1 s, 10 m/s, 2 personnes au plus, 8 dégâts, recul 1,8 m à l'arrêt, rech. 7 s | pas de côté, sauter de la vague en dash, poser un bloc |
| **Roulis** `SPELL_ROLL` (à tester) | Maintiens : tu restes planté et **tu penches toute l'arène** au stick droit | 0,4 s pour pencher, 2,5 s, glissade 3 m/s, 6 dégâts si on cogne, rech. 11 s | remonter la pente, se caler, aller le frapper : ça l'arrête |

### Pierre
| Sort | Boutons, et ce qu'on voit | Chiffres | Défense |
|---|---|---|---|
| **Déménagement** `SPELL_MOVE_OUT` | Appui : tu **arraches un bout de sol avec ceux qui sont dessus**. Réappui : tu le lances | 2 × 2 cases, fissure 0,25 s, porté 2 s à 70 % de vitesse, lancer à 6 m, 20 dégâts, passager 10, trou 5 s, rech. 8 s. Au-dessus du vide, le morceau flotte 4 s | quitter la fissure, sauter du morceau en dash |
| **Muraille** `SPELL_WALL` | Appui : un mur sort du sol. Réappui : **il tombe en avant** | 3 cases, haut de 1,1 m, à 2 m, 5 s ; chute annoncée 0,4 s, 3 × 2 m, 18 dégâts, rech. 7 s | ne pas rester devant, le contourner |
| **Gros caillou** `SPELL_SLIDER` **(à valider)** | Appui : un bloc plat se pose devant toi et ne fait rien. **Le premier qui le frappe l'envoie glisser**, et tout le monde peut le renvoyer | reste 6 s, glisse à 10 m/s sur 8 m (16 m/s avec un coup fort), 16 dégâts, recul 2,5 m, 1 par joueur, rech. 6 s. Il n'épargne que le dernier qui l'a frappé | le renvoyer, s'écarter, un mur |

Pourquoi un 3e sort de pierre : il marche avec les 7 armes, et la Vague, la Glisse, le Roulis, la Tornade et le Miroir le déplacent aussi. S'il fait trop « ballon », la pierre reste à deux sorts.

### Vent
| Sort | Boutons, et ce qu'on voit | Chiffres | Défense |
|---|---|---|---|
| **Tornade** `SPELL_TORNADO` | Appui. Elle part de toi, avance lentement et **attire un peu** les gens et les tirs. Son cœur soulève et recrache sur le côté | 3,5 m/s sur 10 m, attire à 1,5 m/s à moins de 3 m, cœur de 0,8 m : 8 dégâts, recul 1,5 m, rech. 7 s | s'écarter en marchant suffit, sauf si quelqu'un nous occupe |
| **Saute de vent** `SPELL_WIND_SHIFT` **(à valider)** | Appui. **Tout ce qui est en l'air ou lancé autour de toi part d'un coup là où tu vises** : tirs, caillou, morceau de sol, joueur en plein dash ou en plein recul | rayon 6 m, garde sa vitesse, les tirs deviennent à toi, 0 dégât, rech. 5 s. Les joueurs simplement debout n'ont que la Dérive | ne pas dasher ni tirer près de lui, le faire gaspiller |

### Ombres
| Sort | Boutons, et ce qu'on voit | Chiffres | Défense |
|---|---|---|---|
| **Sosie** `SPELL_SHADOW_DOUBLE` (l'ancienne Statue) | Appui : une ombre reste sur place. Elle **refait ton prochain sort**, avec les mêmes boutons et la même visée | 5 s, copie à 60 %, disparaît après, rech. 8 s | la casser d'un coup, surveiller les deux côtés |
| **Vis-à-vis** `SPELL_SHADOW_OPPOSITE` **(à valider)** | Appui : une ombre apparaît en face de toi et fait **tes pas et tes coups d'arme à l'envers**, comme dans une glace. Tu vas à gauche, elle vient en face | à 5 m, 4 s, coups à 50 %, bloquée par les murs et le vide, rech. 9 s | sortir d'entre les deux, la casser d'un coup |
| **Retardataire** `SPELL_SHADOW_LATE` **(à valider)** | Appui : une ombre part d'où tu étais il y a 3 s et **refait ton trajet, tes dashs et tes coups** jusqu'à toi | 3 s, coups à 50 %, tracé fin au sol, rech. 8 s | quitter le chemin qu'il vient de prendre, la casser |

**Règles des ombres** : elles ne bloquent personne, n'ont pas de recharge à elles et ne copient jamais une autre ombre. Leurs coups posent Ombre collée, pas les éléments de l'arme.

## 3. Le test

| Sort | Je fais… | Les autres doivent… | Moment fort (pour les cartes) |
|---|---|---|---|
| Boule de feu | je tire, souvent | faire un pas de côté | l'impact |
| Traînée de poudre | je dessine en courant | sortir du dessin | la mise à feu |
| Réacteur | je vise derrière moi pour voler | attendre que je retombe | l'atterrissage |
| Pic fendu | je touche l'un pour avoir les autres | ne pas s'aligner | la cassure |
| Miroir | je tire dans mon panneau | arrêter de tirer | chaque renvoi |
| Collet | je pose un piège et je pousse vers lui | regarder où ils marchent | le gel |
| Glaçon | je me fige, puis j'éclate | fuir, ou me pousser | l'éclat |
| Éclair | je devine où ils seront | quitter la ligne tout de suite | la frappe |
| Retour | je place mon point de départ, j'attaque, je rentre | surveiller mon dos et mon point | l'arrivée |
| Zigzag | je conduis un tir virage par virage | bouger à contretemps | chaque virage |
| Vague | je balaie devant moi | passer par le côté | le contact |
| Glisse | je ramasse les gens et je les emmène | sauter avant l'arrêt | l'arrêt |
| Roulis | je penche le sol | courir à contre-pente | le plus fort de la pente |
| Déménagement | je porte le sol et ses passagers | descendre à temps | l'atterrissage |
| Muraille | je m'abrite, puis je renverse l'abri | quitter l'autre côté | la chute |
| Gros caillou | je sers une balle que tous peuvent frapper | la renvoyer | le choc |
| Tornade | je la suis et je profite du regroupement | s'écarter de son chemin | le cœur |
| Saute de vent | j'attends que ça bouge, puis je change la direction | ne plus dasher ni tirer près de moi | le changement |
| Sosie | je lance un sort de deux endroits | se protéger de deux côtés | la copie |
| Vis-à-vis | je bouge pour déplacer l'autre moi | sortir d'entre nous | chaque coup |
| Retardataire | je me bats là où je veux être rejoué | quitter l'endroit où j'étais | chaque coup |

**Les paires à risque**
- **Miroir et Saute de vent** : l'un est un objet qu'on place d'avance et qui ne fait que renvoyer les tirs. L'autre se joue sur l'instant, dans la direction voulue, et marche aussi sur les joueurs lancés.
- **Retour et Retardataire** : dans l'un, c'est **moi** qui rentre, et je choisis quand. Dans l'autre, je reste et mon passé me rejoint en frappant.
- **Glisse et Réacteur** : l'une reste au sol, blesse devant et emporte les gens. L'autre passe au-dessus du vide, blesse derrière et se dirige à l'envers.
- **Vis-à-vis et Retardataire** : **la paire la plus fragile**, deux ombres qui donnent mes coups. L'une joue maintenant et se pilote, l'autre joue avant et se prépare. Si on les confond au test, Retardataire sort.
- **Boule de feu et Pic fendu** : deux tirs droits. Le Pic ne vaut le coup que s'il y a quelqu'un derrière la cible, ou des marques de givre dessus.

## 4. Le passif sur l'arme

**Comment on l'obtient** : une carte d'élément posée sur l'arme (« Sur quoi ? », puis Carré). **Recommandé** : parmi les 3 cartes des deux premiers choix de cartes, toujours une carte d'élément d'une famille de nos sorts.

À l'image, la lame ou le tir prend la matière de l'élément, la garde garde la couleur du joueur. Sept cartes sœurs, argent, une par famille : **Brasier, Givre, Arc électrique** (elles existent), **Averse** (eau), **Gravats** (pierre), **Bourrasque** (vent), **Hantise** (ombres). Elles suivent les règles de `KIT.md` : 1 place, toute arme, aucune réservée, gardées si on change d'arme. Posées sur un sort, elles lui ajoutent un 2e passif ; sur le dash, elles touchent ceux qu'on traverse ; sur la parade, celui qu'on pare. La même ne se prend pas deux fois sur la même action.

### La règle, la même pour les 7 armes
1. Chaque coup remplit une **jauge sur la cible**, selon ses dégâts de base (dos et pointe compris, cartes non comprises). **À 12, le passif se pose.** La jauge se vide après 3 s sans toucher cette cible.
2. **Une seconde de pause** par cible entre deux poses. La jauge peut se remplir pendant ce temps.
3. Un **coup fort** (24 et plus) pose la version forte.

| Arme | Dégâts de base | Quand le passif part |
|---|---|---|
| Épée légère | 12 | au 1er coup, puis environ un coup sur trois |
| Épée lourde | 26 | à chaque coup, version forte |
| Dague | 5, dos 10 | au 3e coup de face, au 2e dans le dos, puis une fois par seconde |
| Lance | pointe 18, manche 9 | à chaque pointe, ou au 2e coup de manche |
| Arc | rapide 7, chargé 25 | au 2e tir rapide, ou à chaque tir chargé, version forte |
| Arbalète | 10 de près, 6 de loin | au 2e carreau |
| Disque | aller 12, retour 18 | à l'aller, et au retour s'il s'est passé 1 s |

| Famille | Ce que fait le passif quand l'arme touche | Coup fort |
|---|---|---|
| **Feu** | la cible brûle et court après les autres pour s'en débarrasser | 6 s |
| **Glace** | une marque ; rester au contact finit par geler | 2 marques |
| **Foudre** | l'arc saute de la cible à son voisin, même si l'arme est courte | 2 voisins |
| **Eau** | le coup suivant l'envoie plus loin ; idéal avec le 3e coup de l'épée légère | +60 % |
| **Pierre** | elle fuit moins loin, on peut la suivre ou l'ajuster | 2,5 s |
| **Vent** | elle dérive dans le sens du coup : vers le bord, ou vers toi au retour du disque | 2 m/s |
| **Ombres** | le coup suivant, d'où qu'il vienne, revient une 2e fois si elle ne bouge pas | copie à 60 % |

### Deux éléments sur l'arme : oui, deux au plus
- **Ils alternent** : une pose sur deux. Une 3e carte d'élément sur l'arme en remplace une, au choix du joueur.
- L'arme peut donc faire sa réaction toute seule, mais **une fois toutes les 4 s par cible**. Entre-temps, le 2e état remplace le 1er, sans réaction.
- La même limite vaut pour un sort qui porte une carte d'élément. Mélanger un sort et l'arme n'a pas cette limite : c'est le jeu voulu.

### Avec les autres cartes
| Cas | Règle |
|---|---|
| **Trio, Fourche** | Une attaque remplit la jauge une seule fois par cible. Les coups de côté la remplissent chez les autres |
| **Écho, Ricochet** | Nouvelle attaque : elle remplit la jauge selon ses dégâts réduits. La pause de 1 s empêche l'abus |
| **Grappin, Batte** | La Dérive suit le sens où la cible part vraiment |
| **Arc électrique** | Aujourd'hui 25 % de chance ; devient le Saut, sûr mais limité par la jauge |
| **Corps à corps** | Inchangée. L'arc de foudre et la copie d'ombre ne la déclenchent pas |
| **Plafond** | Le coup et sa copie d'ombre font **60 à eux deux** au plus |
| **Boucles** | Un arc, une copie d'ombre et un état étalé par le vent ne remplissent aucune jauge et n'activent aucune carte |

**Les cartes sur les sorts, une seule règle** : elles agissent au **moment fort** du sort (tableau du §3). Celles de touche (Charge creuse, Sangsue, Échange, Relais) visent ceux qui sont touchés à cet instant, sinon le lieu. Écho le refait 0,35 s après, Ricochet sur la personne la plus proche, Fourche en trois plus petits. Gros calibre, Comète et Mèche changent la taille, la durée ou le délai.

## 5. Les réactions : 10 paires et 2 phrases

**À retenir : deux éléments se mélangent. Le vent étale, l'ombre rejoue.** On apprend donc les 5 éléments de base, et les deux nouvelles familles marchent avec tout.

- **Vent + un état** : l'état passe aussi à tous ceux qui sont à moins de 3 m. La cible garde le sien. L'Ombre collée s'étale pareil.
- **Ombre + un état** : quand l'état finit, il revient une fois, pour la moitié de sa durée (1 marque pour le Givre, 1 arc pour la foudre).

| Paire | Réaction | Effet |
|---|---|---|
| Eau + foudre | **Court-circuit** | 8 dégâts à la cible et à tous les trempés à moins de 4 m |
| Eau + glace | **Prise en glace** | gel de 0,8 s tout de suite |
| Feu + foudre | **Surcharge** | explosion de 2 m, 10 dégâts, recul 1,8 m, cible comprise |
| Feu + glace | **Fonte** | la cible devient trempée, prête pour un 3e élément |
| Feu + eau | **Cocotte** | la brûlure s'éteint, la vapeur la propulse de 3 m là où elle regarde |
| Feu + pierre | **Brique chaude** | la brûlure repart pour 4 s et ne se refile plus |
| Glace + foudre | **Éclatement** | 1 éclat par marque part vers les autres : 5 dégâts et 1 marque |
| Foudre + pierre | **Aimant** | 2,5 s : les tirs à moins de 2,5 m tournent vers elle |
| Glace + pierre | **Palet** | le prochain coup la fait glisser jusqu'à 8 m, en renversant ceux qu'elle croise |
| Eau + pierre | **Embourbé** | vitesse −40 % pendant 1,5 s |

Les deux états partent, sauf avec le vent et l'ombre. Une réaction toutes les 0,5 s au plus par cible, jamais en cascade. La foudre laisse une marque de 1,5 s pour pouvoir réagir. Le temps sans regel vaut pour toutes les sources. **À faire d'abord** : les 5 premières, le vent et l'ombre. Dans la map : feu ou foudre allume la poudre, l'eau l'efface.

## 6. Six combos

1. **Aspirateur** : Tornade, puis Pic fendu. Elle serre les gens, tu en touches un, les éclats prennent ceux de derrière.
2. **Deux routes** : Sosie, puis Zigzag. L'ombre tourne quand tu tournes : deux éclairs dessinent la même figure côte à côte.
3. **Entre deux portes** : Vis-à-vis avec l'épée lourde. Tu envoies la cible vers ton ombre, tu frappes encore, elle te la renvoie.
4. **Livraison modifiée** : Déménagement, puis Saute de vent. Tu lances un passager vers la gauche, tu changes d'avis en plein vol.
5. **Piste de glace** : Collet, puis Roulis. Tu penches l'arène vers ton flocon, ils glissent dessus et gèlent.
6. **Rouleau** : Averse sur l'épée légère, puis Vague. Le 1er coup trempe, le 3e envoie à 4,1 m au lieu de 2,9, la Vague finit au bord.

## 7. Le premier lot, en formes grises

| Ordre | À faire | Ce qu'on vérifie |
|---|---|---|
| 1 | **Pic fendu** | Voit-on que les éclats sortent derrière la cible ? |
| 2 | **Vague** | Reprend l'Onde actuelle : simple, bon repère pour les poussées |
| 3 | **Tornade** | « Attire un peu » : gênant, mais jamais un piège |
| 4 | **Zigzag** | Réussit-on un virage voulu dès le 3e essai ? |
| 5 | **Muraille** | Le réappui est-il compris sans explication ? |
| 6 | **Vis-à-vis** | Le plus risqué : sait-on toujours qui est le vrai joueur ? |
| + | **Un passif sur l'arme** : Givre et Averse, avec les 7 armes | La jauge : la dague ne gèle pas en boucle, l'épée lourde reste utile. Réaction Prise en glace |

Boule de feu et Éclair existent déjà et complètent ce lot. **Lot 2** : Roulis (à tester vite, pour le mal au cœur), Gros caillou, Glaçon, Miroir, Collet, Sosie.

**Réussi si**, sur 10 testeurs : 8 expliquent un sort après l'avoir vu une fois ; 9 nomment la famille sur une image en gris ; personne ne frappe une ombre en la prenant pour un joueur plus d'une fois ; aucune arme ne gèle la même cible plus d'une fois toutes les 3 s ; la durée médiane d'un round reste entre 40 et 70 s.

### Questions au client
1. **Zigzag comme 3e sort de foudre ?** Recommandé : oui. On le voit partir, on le conduit, il passe derrière un abri, et plus on ose de virages, plus il fait mal.
2. **Gros caillou comme 3e sort de pierre ?** Recommandé : oui, à essayer au lot 2.
3. **Trois ombres, ou deux ?** Recommandé : essayer les trois, enlever Retardataire si elle ressemble trop à Vis-à-vis.
