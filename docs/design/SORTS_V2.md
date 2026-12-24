# Les sorts, version 2

**REFUSÉ par le client le 2026-12-23, voir SORTS_V3.md.** **Proposition du 2026-12-23. Rien n'est codé, rien n'a été joué.** Les chiffres sont des valeurs de départ. Remplace `SORTS.md`, refusé par le client : trop de sorts s'y ressemblaient.

**L'essentiel** : 5 familles, 13 sorts, 3 sorts par joueur. Un seul tir droit (la boule de feu), une seule zone au sol, aucun lien. Les familles n'ont pas le même nombre de sorts, et c'est voulu.

**Ce qui change** : avant, chaque élément avait son tir, sa zone et son objet. Maintenant, chaque sort part d'une situation drôle entre joueurs sur un canapé, et l'élément vient après.

**Repères** : 100 PV, course 6 m/s, dash de 4 m toutes les 1,2 s, arène de 14 à 18 m. Reculs en mètres pour une cible à 100 PV.

## 1. Les 5 familles

Le passif s'applique à chaque adversaire touché par un sort de la famille.

| Famille | Passif | Comment on la joue | Forme |
|---|---|---|---|
| **Feu** | **Brûlure** : 3 dégâts/s pendant 4 s. **Touche quelqu'un et tu la lui refiles**, avec le temps qui reste (pas de retour avant 1 s) | Avec les pieds : on court, on tourne autour, on vole | masse ronde, langues qui montent |
| **Glace** | **Patins** : pendant 2,5 s, tu glisses sur 1,5 m avant de t'arrêter. Le recul ne change pas | Avec patience : tout se joue sur le bon moment | facettes droites, immobiles, qui cassent net |
| **Foudre** | **Spasme** : ton arme frappe toute seule, une fois, là où tu regardes (au plus une fois toutes les 2 s) | Avec les mains des autres : elle se trompe toujours de personne | trait brisé, très bref |
| **Eau** | **Siphon** : tes recharges en cours s'allongent de 0,8 s, celles du lanceur raccourcissent d'autant. Tu es aussi **trempé** 3 s, ce qui sert aux réactions | Avec ce que les autres ont déjà fait : leurs tirs, leur place, leur élan | nappe basse, bord courbe, gouttes |
| **Pierre** | **Lourd** : pas de dash pendant 1,5 s, mais recul divisé par 2. Puis 2 s sans pouvoir être alourdi | Avec le sol : on l'arrache, on se cache dedans | gros morceaux, poussière courte |

Un joueur en feu court après les autres. Un joueur frappé par la foudre peut toucher son voisin, ou toi si tu es en face.

## 2. Les 13 sorts

« Rech. » = recharge. Nos sorts ne nous blessent pas, sauf si c'est écrit.

### Feu
**Boule de feu** `SPELL_FIREBALL` (gardée, validée)
- **Boutons** : appui. **On voit** : la boule file tout droit et éclate sur le premier touché.
- **Chiffres** : 14 dégâts, 14 m/s, portée 10 m, recul 0,3 m, rech. 0,7 s.
- **Défense** : pas de côté, bloc, parade. **Drôle** : la brûlure qu'on se refile ensuite en courant.
- **Risque** : aucun, elle existe déjà.

**Traînée de poudre** `SPELL_POWDER_TRAIL`
- **Boutons** : maintiens et cours, la poudre coule derrière toi. Lâche : elle s'allume sous tes pieds et le feu remonte ta course. **Si tu as fermé une boucle, tout l'intérieur saute.** **On voit** : une ligne grise, puis une flamme qui la parcourt.
- **Chiffres** : 3 s ou 14 m au plus, feu à 18 m/s, ligne 14 dégâts, boucle 24 dégâts et recul 2,5 m, rech. 6 s. Une boucle est fermée si ses deux bouts sont à moins de 1 m.
- **Défense** : sortir du dessin, frapper la ligne pour la couper, ou l'allumer trop tôt avec du feu ou de la foudre. **Drôle** : trois joueurs qui se battent sans voir que le quatrième court autour d'eux. **Risque** : poudre peu visible sur certains sols.

**Réacteur** `SPELL_JET`
- **Boutons** : maintiens et vise **à l'opposé** de là où tu veux aller. Tu passes au-dessus du vide. **On voit** : un jet de flammes dans un sens, un perso qui part dans l'autre.
- **Chiffres** : 1,2 s au plus, 9 m/s, jet de 2,5 m derrière toi, 5 dégâts toutes les 0,3 s (15 au plus), rech. 7 s. Réservoir vide au-dessus du vide : tu tombes.
- **Défense** : quitter le jet, attendre à l'atterrissage, le frapper en vol pour le dévier. **Drôle** : on se rate souvent, et tout le monde le voit. **Risque** : commande inversée difficile. Si le test échoue, on part dans le sens visé.

### Glace
**Pas un geste** `SPELL_FREEZE_CHECK`
- **Boutons** : un appui, puis tu vas cueillir ceux qui restent plantés. C'est 1, 2, 3, soleil. **On voit** : trois tintements, le bord de l'écran givre, puis **tout adversaire qui bouge ou attaque gèle**.
- **Chiffres** : alerte 1 s, contrôle 0,7 s, gel 0,9 s et 6 dégâts, rech. 10 s. Être poussé compte comme bouger. Un coup reçu casse le gel. Après un gel, 2,5 s sans pouvoir être regelé.
- **Défense** : lâcher le stick. **La parade reste permise** : on attend le lanceur, immobile, prêt à parer. **Drôle** : pousser un pote immobile pour qu'il gèle. **Risque** : ne pas comprendre pourquoi on a gelé la première fois.

**Ardoise** `SPELL_TAB`
- **Boutons** : appui, puis touche quelqu'un avec ton arme. Pendant 3 s, **il ne sent plus rien** : dégâts et reculs sont mis de côté, puis il reçoit tout d'un coup. **On voit** : une flèche de glace à ses pieds, qui s'allonge et tourne à chaque coup. Elle montre où il va partir.
- **Chiffres** : arme prête 4 s, compte de 3 s, dégâts gardés +20 % (60 au plus), envol de 12 m au plus, rech. 9 s. Tomber dans le vide tue toujours.
- **Défense** : aller au centre, ou se faire frapper de l'autre côté pour retourner la flèche. Il peut aussi attaquer sans peur pendant 3 s. **Drôle** : toute la table se jette sur lui. **Risque** : peu utile si personne ne frappe la cible.

### Foudre
**Multiprise** `SPELL_SOCKET`
- **Boutons** : appui, puis vise. **Le prochain sort lancé par un adversaire sort de tes mains**, là où tu vises. **On voit** : ta main levée grésille. L'autre appuie, rien ne part de chez lui, tout part de chez toi.
- **Chiffres** : 3 s, toute l'arène, un seul sort pris, rech. 8 s (4 s si personne n'a rien lancé). La victime ne paie que la moitié de sa recharge.
- **Défense** : lancer exprès son plus petit sort, ou finir à l'arme. **Drôle** : « mais c'était MON sort ! »
- **Risque** : croire que le bouton est cassé. Il faut un éclair bref de sa main à la tienne.

**Fils croisés** `SPELL_CROSSED_WIRES`
- **Boutons** : appui près d'un adversaire. **Pendant 3 s, tu joues son perso et il joue le tien.** **On voit** : les deux anneaux changent de place. **Ton anneau est toujours sous le perso que tu diriges.**
- **Chiffres** : portée 4 m, signal 0,35 s, rech. 12 s. Chacun garde ses propres PV : si tu fais frapper son corps, c'est lui qui perd. On utilise l'arme et les sorts du corps qu'on a. Fini plus tôt si un corps perd 30 PV.
- **Garde-fou** : pendant l'échange, on ne peut ni marcher ni dasher dans le vide. Être poussé fait toujours tomber.
- **Défense** : dash ou parade au signal ; ensuite, vider les sorts de son corps à lui. **Drôle** : chacun tient l'autre en otage, et les deux derniers joueurs ne savent plus qui taper.
- **Risque** : le plus gros de la liste, se perdre. À tester très tôt.

**Dernier arrivé** `SPELL_LAST_ONE_IN`
- **Boutons** : appui, puis éloigne-toi. **La foudre tombera sur l'adversaire le plus loin de toi.** **On voit** : une étincelle au-dessus du plus loin ; elle change de tête dès que l'ordre change.
- **Chiffres** : 2,5 s, 20 dégâts. À moins de 4 m de toi, on est à l'abri. Tu marches à 70 %, sans dash. Rech. 8 s.
- **Défense** : courir vers le lanceur, ou pousser un autre plus loin que soi. **Drôle** : tout le monde fonce sur la personne qu'il voulait fuir.
- **Risque** : trop facile à fuir ou à subir en duel, selon la vitesse du lanceur.

### Eau
**Éponge** `SPELL_SPONGE`
- **Boutons** : maintiens pour **boire tous les tirs qui te touchent**, les tiens compris. Tu gonfles. Lâche : tu recraches tout devant toi. **On voit** : un perso de plus en plus rond et lent, avec les tirs avalés qui tournent dedans.
- **Chiffres** : 2 s au plus, vitesse 50 %, 5 tirs au plus, taille ×1,7 au plus, éventail de 40°, 70 % des dégâts d'origine. À vide : jet de 3 m, 6 dégâts, recul 2 m. Rech. 6 s.
- **Défense** : ne plus lui tirer dessus et **le frapper à l'arme : il éclate**, les tirs partent partout et il est projeté à 3 m. **Drôle** : le ballon qu'on veut crever, sans être à côté. **Risque** : faible quand toute la table est en mêlée.

**Roulis** `SPELL_ROLL`
- **Boutons** : maintiens et **penche toute l'arène** au stick droit, comme un plateau. Tu restes planté sur place. **On voit** : la map s'incline de 5° et l'eau ruisselle vers le bas. Joueurs et tirs dévient.
- **Chiffres** : 0,4 s pour pencher, 2,5 s au plus, glissade de 3 m/s, 6 dégâts si on cogne un bloc ou un joueur, rech. 11 s. Un coup reçu l'arrête.
- **Défense** : remonter la pente, se caler contre un bloc, aller frapper le lanceur. **Drôle** : quatre persos qui courent sur place.
- **Risque** : mal au cœur. Seule l'image penche, le calcul est une simple poussée ; un réglage coupe l'inclinaison.

**Ressac** `SPELL_UNDERTOW`
- **Boutons** : 1er appui, la place de **tout le monde** est marquée. 2e appui, **chacun est ramené à sa marque, toi aussi**. **On voit** : une empreinte d'eau par joueur, avec son picto ; puis l'eau emporte tout le monde.
- **Chiffres** : 4 s pour réappuyer, alerte 0,4 s, trajet 0,3 s, 8 dégâts à ceux ramenés de plus de 3 m, rech. 9 s. Rattrape aussi ceux qui sont en train de tomber.
- **Défense** : regarder où est sa marque et ce qu'on y prépare ; dasher à l'arrivée. **Drôle** : la mêlée qu'on venait de fuir recommence.
- **Risque** : se perdre des yeux. Le trajet doit se voir, pas de téléportation.

### Pierre
**Déménagement** `SPELL_MOVE_OUT`
- **Boutons** : appui, tu **arraches un morceau de sol avec ceux qui sont dessus** et tu le portes. Réappui : tu le lances. **On voit** : une fissure, un trou, et quelqu'un qui râle au-dessus de ta tête.
- **Chiffres** : 2 × 2 cases devant toi, fissure 0,25 s, porté 2 s au plus à 70 % de vitesse, lancer à 6 m en 0,6 s, 20 dégâts à l'arrivée, rech. 8 s. Le passager prend 10 dégâts. Le trou se referme après 5 s, un seul par joueur.
- **Garde-fou** : lancé au-dessus du vide, le morceau y flotte 4 s. Le passager est sur une île, avec un dash pour revenir. Pas de trou dans le dernier îlot de la mort subite.
- **Défense** : quitter la fissure, sauter du morceau en dash. **Drôle** : livrer un pote au milieu des deux autres.
- **Risque** : cher, et le trou doit marcher sur les 7 maps, même celles au sol épais.

**Bonneteau** `SPELL_SHELL_GAME`
- **Boutons** : appui, tu t'enfermes dans **un bloc sur trois, et ils se mélangent**. Réappui : tu sors en éclatant. Ta manette vibre quand c'est ton bloc qui bouge. **On voit** : trois blocs pareils qui s'échangent de plus en plus vite.
- **Chiffres** : mélange 1,2 s (intouchable), puis 2 s au plus, sortie 14 dégâts sur 1,5 m, rech. 10 s. Mauvais bloc : 10 dégâts à celui qui l'a frappé. Bon bloc : tu es sonné 0,5 s et repoussé de 2,5 m.
- **Défense** : suivre des yeux, ou s'éloigner. **Drôle** : tout le canapé crie « celui de gauche ! ».
- **Risque** : à quatre, trop d'action autour pour suivre. On ralentit le mélange si moins d'un joueur sur deux trouve.

**Sorts de salle** : Pas un geste, Dernier arrivé, Roulis et Ressac concernent toute l'arène. Deux actifs au plus en même temps, jamais deux fois le même. Un appui refusé ne coûte pas de recharge.

## 3. Le test

### Chaque sort sans son élément ni son décor
| Sort | Je fais… | Les autres doivent… |
|---|---|---|
| Boule de feu | je vise et je tire, souvent | faire un pas de côté |
| Traînée de poudre | je cours en dessinant un piège | sortir du dessin ou couper le trait |
| Réacteur | je vise derrière moi pour m'envoler | attendre que je retombe |
| Pas un geste | je punis ceux qui bougent | lâcher leur manette |
| Ardoise | je fais noter tous les coups pris par quelqu'un | se jeter sur lui ; lui, se placer pour son envol |
| Multiprise | j'attends qu'un autre appuie à ma place | se retenir ou gâcher un petit sort |
| Fils croisés | je joue le perso d'un autre | abîmer mon corps en protégeant le leur |
| Dernier arrivé | je m'éloigne pour désigner le plus loin | courir vers moi |
| Éponge | je me laisse tirer dessus pour tout rendre | arrêter de tirer et venir me crever |
| Roulis | je penche le terrain au stick | courir à contre-pente |
| Ressac | je ramène tout le monde à sa place d'avant | se souvenir d'où ils étaient |
| Déménagement | je ramasse le sol avec quelqu'un dessus | descendre à temps |
| Bonneteau | je me cache parmi trois | deviner où je suis |

### Résultat
- **Quotas** : 1 tir droit (Boule), 1 zone au sol (Poudre), 0 lien. Déménagement lance aussi quelque chose, mais en cloche, après l'avoir arraché et porté.
- **Les paires les plus proches** : Multiprise et Fils croisés (un bouton volé, ou un corps entier) ; Pas un geste et Dernier arrivé (deux alertes, mais l'une dit « stop » et l'autre « cours ») ; Roulis et Ressac (deux déplacements de tous, l'un en direct au stick, l'autre décidé avant).
- **Le point faible** : 4 sorts sur 13 touchent toute l'arène. Ce pourrait être la nouvelle répétition. Si le client le sent, Dernier arrivé sort en premier.
- **Idées supprimées par le test** : un sol gelé partout (trop proche de Roulis, devenu le passif de la glace) ; une bombe qu'on se passe (devenue le passif du feu) ; des tirs arrêtés en l'air (trop proche d'Éponge) ; rappeler un mort pour 6 s (très drôle à quatre, mais bouton mort en duel).

### Ce qui reste de l'ancienne liste
**Un seul sort : la boule de feu.** Deux ont un ancêtre et passent le test : Ressac vient de Retour, mais ramène tout le monde ; Déménagement vient de Pavé, mais laisse un trou et emporte les gens. Les 17 autres disparaissent.

## 4. Les réactions

Même règle qu'avant : deux éléments différents sur la même personne, il se passe quelque chose. Les deux états partent, au plus une réaction toutes les 0,5 s, pas de cascade. La foudre laisse une marque de 1,5 s pour ça.

| Paire | Réaction | Effet | |
|---|---|---|---|
| Eau + foudre | **Court-circuit** | 8 dégâts à la cible et à tous les trempés à moins de 4 m ; toutes leurs armes partent en même temps | adaptée |
| Eau + glace | **Prise en glace** | gel de 0,8 s | gardée |
| Feu + foudre | **Surcharge** | explosion de 2 m, 10 dégâts, recul 1,8 m | gardée |
| Feu + glace | **Fonte** | la cible devient trempée, prête pour un 3e élément | sans flaque |
| Feu + eau | **Cocotte** | la brûlure s'éteint, la vapeur propulse la cible de 3 m là où elle regarde | remplace Vapeur |
| Feu + pierre | **Brique chaude** | la brûlure repart pour 4 s et **ne se refile plus** | remplace Lave |
| Glace + foudre | **Éclatement** | Patins et 5 dégâts à tous les autres à moins de 3 m | adaptée |
| Foudre + pierre | **Aimant** | 2,5 s : les tirs à moins de 2,5 m tournent vers la cible | gardée |
| Glace + pierre | **Palet** | le prochain coup la fait glisser jusqu'à 8 m, en renversant ceux qu'elle croise | remplace Cul-de-sac |
| Eau + pierre | **Embourbé** | ses recharges s'arrêtent 2 s | remplace Boue |

Lave, Vapeur, Boue et les flaques sont enlevées : c'étaient encore des zones au sol. Dans la map, deux règles restent : **feu ou foudre allume la poudre, l'eau l'efface.**

## 5. Les cartes : une seule règle

**Chaque sort a un moment fort : l'instant où il fait son effet, et sur qui. Toutes les cartes agissent à ce moment-là.** Rien n'est réservé.
- **Cartes de touche** (Charge creuse, Sangsue, Grappin, Échange, Relais, éléments) : sur chaque personne concernée ; s'il n'y en a pas, à l'endroit de l'effet.
- **Cartes de répétition** : Écho refait le moment fort 0,35 s après ; Ricochet le refait sur la personne la plus proche ; Fourche en fait trois plus petits.
- **Cartes de taille et de temps** (Gros calibre, Comète, Mèche, Tout ou rien) : changent sa taille, sa durée, son délai, ses dégâts.

**Lancer sans bouton** (Doublé, Relais, Leurre, Multiprise) : le sort joue sa version courte. Une copie n'est jamais recopiée.

| Sort | Moment fort | Version courte | Exemple de carte |
|---|---|---|---|
| Boule de feu | l'impact | la même | Fourche : trois boules |
| Traînée de poudre | la mise à feu | poudre sur les 5 derniers mètres courus | Écho : le trait brûle deux fois |
| Réacteur | l'extinction du jet | poussée de 0,4 s | Charge creuse : tu exploses à l'arrivée |
| Pas un geste | le contrôle | contrôle de 0,3 s, même alerte | Écho : il regarde **une deuxième fois** |
| Ardoise | l'envol | marque le plus proche à 3 m, pendant 1,5 s | Ricochet : celui qu'il percute s'envole aussi |
| Multiprise | le vol du sort | 1 s | Fourche : le sort volé sort en trois |
| Fils croisés | l'échange | 1 s | Échange : les corps changent aussi de place |
| Dernier arrivé | la foudre | décompte de 1,2 s | Ricochet : l'avant-dernier y passe aussi |
| Éponge | le crachat | jet à vide | Gros calibre : avale 8 tirs |
| Roulis | le plus fort de la pente | un coup de roulis de 0,8 s, là où tu vises | Écho : la pente repart dans l'autre sens |
| Ressac | le retour | ramène à 1 s en arrière | Charge creuse : chaque arrivée explose |
| Déménagement | l'atterrissage | un morceau d'une case part tout droit en cloche | Grappin : attire ceux qui sont autour |
| Bonneteau | la sortie | un faux bloc piégé | Charge creuse : les trois blocs explosent |

**Six combos**
1. **Impossible de rester debout** : Pas un geste, puis Roulis pendant l'alerte. Le sol glisse, donc tout le monde bouge, donc tout le monde gèle, sauf ceux calés contre un bloc.
2. **Trappe** : Ressac, puis Déménagement sur la marque d'un adversaire, puis le retour. Il revient au-dessus du trou et n'a que son dash pour s'en sortir.
3. **La facture** : Ardoise, puis Fils croisés sur le même joueur. Tu promènes son corps devant les autres, flèche vers le vide, et tu lui rends pour l'envol.
4. **Canon humain** : Boule de feu avec Fourche et Ricochet, puis Éponge. Tu bois tes propres rebonds et tu recraches cinq boules.
5. **Venez me chercher** : Dernier arrivé, puis Bonneteau. Ils doivent courir vers toi, sans savoir quel bloc tu es. L'étincelle sur le plus loin leur donne un indice.
6. **Mauvaise adresse** : Multiprise avec Fourche, au moment où un adversaire arrache le sol. Trois morceaux partent de tes mains, avec ceux qui étaient dessus, et lui reste les bras vides.

## 6. Limites et suite

- 60 dégâts au plus par coup, une recharge jamais sous 40 % de sa valeur de départ (règles d'avant, gardées).
- **Trois sorts** sur L1, R1, R2 ; la parade sur L2 en plus de Rond. Inchangé.
- **Image** : aucun effet plus haut que la taille, sauf un perso porté. Rien d'opaque devant un perso. La couleur du joueur reste dans l'anneau, y compris pendant Fils croisés.
- **Moins de sorts font mal directement** : l'arme doit suffire à tuer. À surveiller : la durée médiane d'un round doit rester entre 40 et 70 s.

### Les 6 à prototyper d'abord, en formes grises
| Ordre | Sort | Pourquoi |
|---|---|---|
| 1 | **Pas un geste** | Peu cher, règle connue de tous. S'il ne fait pas rire, l'idée de départ est à revoir |
| 2 | **Fils croisés** | Le plus fort et le plus risqué : autant savoir tout de suite |
| 3 | **Roulis** | Vérifie le confort à l'écran, et le combo avec le n° 1 |
| 4 | **Ardoise** | Marche avec les 7 armes et le recul déjà codés |
| 5 | **Dernier arrivé** | Peu cher, dit si deux sorts de salle sont déjà trop |
| 6 | **Déménagement** | Le plus cher : vérifie les trous sur les vraies maps avant de s'engager |

La boule de feu existe déjà et sert de repère. Éponge et Multiprise viennent ensuite, car ils ont besoin des sorts des autres.

**Réussi si**, sur 10 testeurs : 8 expliquent le sort après l'avoir vu une fois ; 7 en racontent un sans qu'on demande ; aucun ne perd son perso plus de 1 s pendant Fils croisés ; chaque sort est pris dans 10 à 70 % de ses offres, en duel comme à quatre.

### Questions au client
1. **Ces 13 sorts vont-ils dans le bon sens ?** S'il en reste deux qui se ressemblent pour toi, lesquels ?
2. **Fils croisés : perdre son perso 3 s, drôle ou pénible ?** Recommandé : le tester avant de décider. C'est celui qu'on racontera le plus.
