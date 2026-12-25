# Les sorts, version 4 : 3 familles et 12 sorts en plus

**Proposition du 2026-12-25, à valider par le client. Rien n'est codé, rien n'a été joué.** Les chiffres sont des valeurs de départ. S'ajoute à `SORTS_V3.md`, qui reste valable : on passerait de 21 à 33 sorts et de 7 à 10 familles.

**L'idée** : les sorts actuels blessent, poussent ou bloquent. Presque aucun ne **tire**, ne **colle** ou ne fait **rebondir** les gens. Ce sont les trois nouvelles familles. Et les 12 sorts ont chacun un geste qu'on n'a pas encore : frotter le stick, taper en rythme, gonfler, dérouler puis tirer.

## 1. Les 3 nouvelles familles

| Famille | Passif, sur un sort ou sur l'arme | Coup fort | Comment on la joue |
|---|---|---|---|
| **Étoffe** | **Fil** : 1 s après le coup, la cible est tirée de 2 m **vers toi, là où tu es à ce moment-là**. Un dash coupe le fil | 3 m | On frappe, puis on court se placer. De l'autre côté d'un trou, par exemple |
| **Résine** | **Poisseux** : pendant 3 s, la première personne ou caisse que la cible touche reste **collée à elle** 1,2 s. À deux, chacun tire de son côté. Un dash décolle | 2 s | On fait se toucher les gens, et on tape dans le tas |
| **Tambour** | **Rebond** : pendant 3 s, la prochaine fois qu'on la pousse, la cible **rebondit** 2 fois sur les murs, blocs et joueurs. 5 dégâts à elle et à ceux qu'elle cogne | 3 rebonds | On vise le mur, pas la personne |

- **En duel** : le Fil et le Rebond marchent sans rien changer. Pour Poisseux, les murs collent aussi (0,5 s), et le lanceur peut se retrouver collé à sa cible. C'est le passif le plus faible à deux.
- **Sur l'arme** : mêmes règles que les 7 autres (jauge à 12, 1 s de pause, deux éléments au plus). Trois cartes : **Faufilure**, **Glu**, **Peau tendue**.
- **À savoir** : le Rebond ressemble à Flipper, une règle de partie déjà refusée. Ici il touche une seule personne, 3 s, parce que quelqu'un l'a frappée. Si le client n'en veut toujours pas, Tambour perd son passif.

**Les réactions** : pas de nouvelles paires à apprendre, une phrase par famille, comme pour le vent et l'ombre.
**Le fil transporte** (la cible tirée donne son état à ceux qu'elle cogne). **La résine conserve** (l'état dure deux fois plus longtemps). **Le tambour répète** (l'état refait son effet à chaque rebond).

**Les reconnaître en gris**

| Famille | Silhouette | Geste | Jamais |
|---|---|---|---|
| **Étoffe** | grande surface souple, plis et franges | se déroule, claque | raide, ni debout et noire comme une ombre |
| **Résine** | grosses gouttes opaques reliées par des fils | s'étire, lâche d'un coup | de nappe plate et brillante comme l'eau |
| **Tambour** | disque de peau tendue, cordes en zigzag autour d'un fût | s'enfonce, renvoie | de pointe ni de flamme |

Couleurs à choisir par la DA. Attention à la résine : le jaune ambré est trop près du joueur jaune et du feu.

## 2. Les 12 sorts, par envie

Pour les cartes, toujours les trois mêmes, afin de comparer : **Fourche** (part en 3), **Division** (finit en 5 petites copies), **Boomerang** (revient).

### 1. Le Tapis (étoffe) `SPELL_RUG`
- **Manette** : appui, un tapis se déroule devant toi. Réappui, **tu le tires d'un coup sec**.
- **Les autres** : tout ce qui est dessus tombe et glisse jusqu'à tes pieds, joueurs, caisses et cailloux.
- **Drôle** : trois personnes se battent sur ton tapis sans l'avoir remarqué. Il fait aussi un pont au-dessus du vide, tant que tu ne tires pas.
- **Cartes** : *Fourche*, trois tapis en éventail tirés d'un seul geste. *Division*, il se déchire en 5 carpettes qui se déroulent et tirent à leur tour. *Boomerang*, il te les amène, puis les renvoie d'où ils viennent.
- **Combo, Gros caillou** : pose le caillou au bout du tapis. Quand tu tires, il arrive avec tout le monde et fauche ceux qui sont devant lui.

### 2. La Chenille (résine) `SPELL_CONGA`
- **Manette** : appui, puis cours. **Ceux que tu frôles s'accrochent derrière toi, en file.** Réappui, tu piles : la file fouette et part devant.
- **Les autres** : ils suivent ton chemin, mais peuvent toujours frapper celui de devant. Un dash décroche.
- **Drôle** : c'est la chenille des mariages, avec des épées. Dans un virage serré au bord du vide, c'est le dernier qui paie.
- **Cartes** : *Fourche*, deux fausses têtes courent à tes côtés, chacune avec sa file. *Division*, au coup de frein, 5 petites chenilles partent accrocher ceux qui restent. *Boomerang*, la file lancée revient se raccrocher à toi.
- **Combo, Traînée de poudre** : tu sèmes la poudre en promenant la file, tu fermes la boucle, et ils sont tous dedans.

### 3. Le Perchoir (pierre) `SPELL_PERCH`
- **Manette** : appui, **une pile de 4 grosses pierres te soulève**. Tu tires et tu lances tes sorts de là-haut.
- **Les autres** : l'épée ne t'atteint plus. Ils frappent la pile : **chaque coup fait sauter une pierre**, qui file droit et blesse, et tu descends d'un étage.
- **Drôle** : tout le monde scie ta tour en se tirant des pierres dessus sans le vouloir. À la dernière, tu tombes assis, sonné.
- **Cartes** : *Fourche*, trois piles, et tu sautes de l'une à l'autre. *Division*, chaque pierre éjectée éclate en 5 cailloux. *Boomerang*, la pierre éjectée revient se remettre sous toi, en passant par le dos de celui qui l'a frappée.
- **Combo, Roulis** : d'habitude il suffit de te frapper pour arrêter le Roulis. Perché, tu penches l'arène bien tranquille.

### 4. Feu aux fesses (feu) `SPELL_ROCKET_SEAT`
- **Manette** : appui au contact, tu accroches une fusée au dos de quelqu'un.
- **Les autres** : **la victime fonce droit devant et ne peut plus que tourner.** Au premier choc, ça explose pour les deux.
- **Drôle** : c'est elle qui conduit, donc elle choisit sur qui ça finit. Souvent sur toi.
- **Cartes** : *Fourche*, les deux plus proches s'allument aussi. *Division*, l'explosion lâche 5 petites fusées qui s'accrochent à qui elles touchent. *Boomerang*, au bout, la fusée fait demi-tour et ramène la victime à son départ.
- **Combo, Gros caillou** : accroche la fusée au caillou. Personne ne le conduit, il traverse toute l'arène.

### 5. Le Tuyau (eau) `SPELL_HOSE`
- **Manette** : maintiens, un gros jet repousse ce que tu vises. **Ton tuyau traîne par terre derrière toi**, jusqu'à l'endroit où tu as appuyé.
- **Les autres** : ils reculent sous le jet, ou **marchent sur le tuyau** pour le couper.
- **Drôle** : le tuyau gonfle sous le pied. Dès que le pied se lève, tout part d'un coup, trois fois plus fort, sur celui qui regardait dans le jet.
- **Cartes** : *Fourche*, trois jets. *Division*, le jet éclate au bout en 5 petits jets. *Boomerang*, l'eau pousse, puis reflue et ramène les gens vers toi.
- **Combo, Collet** : tu les pousses au jet jusqu'au flocon. Trempés, ils gèlent tout de suite (réaction Prise en glace).

### 6. Saute-mouton (tambour) `SPELL_LEAPFROG`
- **Manette** : appui, tu sautes là où tu vises. **Si tu retombes sur une tête, tu rebondis** : vise la suivante, 4 sauts au plus.
- **Les autres** : celui qui sert de tremplin est aplati un instant. Un pas de côté et tu t'écrases, sonné.
- **Drôle** : à 4, il y a trois têtes à enchaîner, et on voit tout le monde s'écarter en levant les yeux. Les caisses et le Gros caillou servent aussi de tremplin.
- **Cartes** : *Fourche*, deux doubles sautent à ta gauche et à ta droite. *Division*, à l'arrivée, 5 petits sauteurs repartent sur les têtes proches. *Boomerang*, après la dernière tête, tu refais le chemin à l'envers.
- **Combo, Tornade** : elle rassemble les gens, tu leur marches dessus.

### 7. Coup de jus (foudre) `SPELL_STATIC`
- **Manette** : maintiens et **frotte le stick gauche de droite à gauche**. Plus tu frottes, plus tu te charges. Puis touche quelqu'un.
- **Les autres** : ils voient tes cheveux se dresser et s'enfuient. S'ils te poussent contre un mur ou une caisse, tu te vides pour rien.
- **Drôle** : le piétinement ridicule, puis la course pour refiler la décharge.
- **Cartes** : *Fourche*, la décharge prend aussi deux personnes de plus. *Division*, elle lâche 5 étincelles qui courent chercher quelqu'un. *Boomerang*, une partie de la charge te revient, prête pour une deuxième touche.
- **Combo, Tuyau** : arrose tout le monde, puis touche une seule personne. Tous les trempés à côté prennent (réaction Court-circuit).

### 8. Trois coups (tambour) `SPELL_THREE_BEATS`
- **Manette** : appui, un gros tambour sort sous tes pieds et tu sautes dessus. **Réappuie pile à l'atterrissage**, deux fois.
- **Les autres** : chaque coup envoie un anneau qui les repousse, de plus en plus grand. On le passe en dash, au bon moment.
- **Drôle** : tout le canapé finit par suivre le même rythme, y compris ceux qui le subissent. Raté, le tambour sonne creux et s'arrête.
- **Cartes** : *Fourche*, trois tambours frappés ensemble. *Division*, le dernier coup fait sortir 5 petits tambours qui le répètent. *Boomerang*, l'anneau arrive au bout, puis revient : il faut le passer deux fois.
- **Combo, Sosie** : ton ombre joue aussi. Les anneaux partent de deux endroits et se croisent.

### 9. Le Moulinet (étoffe) `SPELL_WHIRL`
- **Manette** : appui, ton écharpe attrape quelqu'un. **Fais tourner le stick droit pour le faire tournoyer**, réappuie pour lâcher.
- **Les autres** : la personne qui tourne renverse ceux qu'elle croise. Te frapper la libère.
- **Drôle** : un pote devient ton arme, et tout le monde attend de voir de quel côté tu vas le lâcher.
- **Cartes** : *Fourche*, trois écharpes, donc un manège. *Division*, là où il atterrit, 5 petites écharpes attrapent ses voisins et les font tourner. *Boomerang*, il revient dans ta main pour un tour de plus.
- **Combo, Vague** : la Vague le trempe, et il part 40 % plus loin quand tu lâches.

### 10. La Baudruche (vent) `SPELL_PUFF`
- **Manette** : **appuie plusieurs fois pour gonfler** une boule d'air. Arrête d'appuyer, elle part.
- **Les autres** : elle se dégonfle en zigzaguant partout et bouscule tout le monde. Un coup la crève.
- **Drôle** : un souffle de trop et elle t'éclate à la figure. Tout le canapé sait à quel moment tu aurais dû t'arrêter.
- **Cartes** : *Fourche*, trois boules partent chacune de leur côté. *Division*, elle finit en 5 petites qui se dégonflent aussi. *Boomerang*, elle revient dans ta main à moitié pleine, prête à être regonflée.
- **Combo, Saute de vent** : elle va n'importe où, et d'un coup elle va où tu veux.
- **Image** : une pelote de traits fins avec des feuilles prises dedans, pas un ballon lisse. Le vent n'a jamais de forme pleine.

### 11. Ombres longues (ombres) `SPELL_LONG_SHADOWS`
- **Manette** : appui, le soir tombe : **l'ombre des autres s'allonge au sol**. Tu fais tourner la lumière au stick droit. Frapper une ombre, c'est frapper son propriétaire, en moins fort.
- **Les autres** : ils éloignent leur ombre des lames, ou frappent eux aussi celles qui passent.
- **Drôle** : c'est jouer à marcher sur les ombres. Tu amènes celle de l'un sous l'épée de l'autre.
- **Cartes** : *Fourche*, trois ombres par personne. *Division*, à la fin, chaque ombre se découpe en 5 bouts qu'on peut encore frapper un moment. *Boomerang*, la lumière repart en arrière toute seule et les ombres balaient l'arène une deuxième fois.
- **Combo, Éclair** : un seul trait qui coupe trois ombres touche trois personnes.

### 12. L'Ambre (résine) `SPELL_AMBER`
- **Manette** : maintiens, une goutte grossit devant toi. Lâche, elle tombe et **met en pause ce qui bouge dessous** : tirs, cailloux, joueurs lancés.
- **Les autres** : ils peuvent casser l'ambre. **Tout repart alors à la même vitesse, dans le sens du coup.** Un joueur pris en sort seul au bout de 1 s.
- **Drôle** : une boule de feu, un caillou et un pote en plein vol, figés ensemble. Personne ne sait qui va oser taper dedans.
- **Cartes** : *Fourche*, trois gouttes. *Division*, en cassant, elle fait 5 petites gouttes qui rattrapent ce qui s'échappe. *Boomerang*, ce qui sort fait l'aller-retour et repasse par l'ambre.
- **Combo, Boule de feu** : range trois boules dans ton ambre, attends que quelqu'un s'approche, casse.

## 3. Lesquels faire, et ce qu'ils coûtent

Coût estimé en parcourant le code des sorts, pas mesuré.

| Envie | Sort | Coût | Pourquoi |
|---|---|---|---|
| 1 | **Le Tapis** | moyen | un rectangle et un glissement ; le pont ressemble à Pont de glace |
| 2 | **La Chenille** | moyen | Retardataire enregistre déjà un trajet, Glisse emporte déjà des gens |
| 3 | Le Perchoir | **cher** | jouer en hauteur touche les coups, les tirs et la chute ; les pierres éjectées reprennent Gros caillou |
| 4 | **Feu aux fesses** | petit | une course forcée et une explosion |
| 5 | Le Tuyau | **cher** | le tuyau au sol doit suivre, se couper et gonfler |
| 6 | Saute-mouton | moyen | saut en cloche, et savoir sur qui on retombe |
| 7 | **Coup de jus** | petit | une charge et un contact ; reste à bien lire le frottement |
| 8 | **Trois coups** | petit | des anneaux et une fenêtre de rythme |
| 9 | Le Moulinet | moyen | tenir et faire tourner quelqu'un sans passer dans les murs |
| 10 | La Baudruche | moyen | trajet fou, mais identique pour tous en ligne |
| 11 | Ombres longues | **cher** | un deuxième corps à toucher par joueur, et une lumière qui tourne |
| 12 | L'Ambre | **cher** | mettre en pause puis relancer chaque objet du jeu, avec toutes ses cartes |

**Premier lot recommandé, 5 sorts** : **le Tapis, la Chenille, Trois coups, Feu aux fesses, Coup de jus**. On essaie d'un coup les trois nouvelles familles, sans aucun sort cher.
**Deuxième lot** : le Perchoir, Saute-mouton, le Moulinet, la Baudruche.
**À décider après** : le Tuyau, Ombres longues, l'Ambre.

La glace n'a rien de nouveau, exprès : elle a déjà 4 sorts. Remplir chaque famille à égalité ramènerait la grille déjà refusée.

## 4. Chiffres de départ et défense

| Sort | Chiffres | Comment on s'en sort |
|---|---|---|
| Le Tapis | 8 × 2 m, 6 s, 8 dégâts, au sol 0,4 s, rech. 7 s | quitter le tapis, dasher quand le lanceur tire |
| La Chenille | 3 s, 3 personnes, 10 dégâts et recul 2,5 m au coup de frein, rech. 8 s | dash, ou frapper la tête de file |
| Le Perchoir | 4 pierres, 5 s, 12 dégâts par pierre, sonné 0,5 s, rech. 9 s | scier la pile, tirer dessus |
| Feu aux fesses | contact 1,5 m, 1,5 s à 11 m/s, 16 dégâts, recul 2 m, rech. 6 s | viser quelqu'un, ou tourner en rond loin du vide |
| Le Tuyau | 2 s, jet de 6 m, pousse à 4 m/s, 6 dégâts, retour ×3, rech. 7 s | le côté, un bloc, le pied sur le tuyau |
| Saute-mouton | saut de 5 m, 4 au plus, 8 dégâts par tête, 2 fois la même au plus, sonné 0,5 s si raté, rech. 7 s | un pas de côté |
| Coup de jus | charge pleine en 1,2 s, gardée 4 s, 8 à 26 dégâts, recul 0,5 à 2,5 m, rech. 5 s | fuir, le pousser contre un mur, le toucher de loin |
| Trois coups | un coup toutes les 0,6 s, 3, 4,5 et 6 m, 6 dégâts et recul 1,5 m par anneau, rech. 8 s | dasher à travers l'anneau, tirer sur le tambour |
| Le Moulinet | portée 4 m, 1,2 s, 6 dégâts aux gens percutés, lancer 5 m et 10 dégâts, rech. 9 s | esquiver l'écharpe ; ensuite, compter sur les autres |
| La Baudruche | 8 souffles au plus (elle éclate entre le 6e et le 8e, elle tremble avant), 1 à 4 s de vol, 5 dégâts, recul 2 m, rech. 6 s | la crever, s'abriter |
| Ombres longues | 3 s, ombres de 4 m, coups à 50 %, celles des autres seulement, rech. 10 s | tenir son ombre contre un mur ou loin des lames |
| L'Ambre | goutte de 1 à 2 m, 4 s, 8 objets au plus, 0 dégât, rech. 8 s | s'écarter de l'ombre de la goutte, la casser du bon côté |

Le plafond de 60 dégâts par lancer et par personne tient toujours, avec toutes les cartes.

## 5. Le test des cousins

Sans leur élément ni leur décor, pour vérifier qu'aucune phrase n'existe déjà dans les 21.

| Sort | Je fais… | Le plus proche, et la différence |
|---|---|---|
| Le Tapis | je tire le sol sous leurs pieds | **Déménagement** les emporte et les lance ; ici ils viennent à moi |
| La Chenille | je promène une file de gens derrière moi | **Glisse** pousse devant en ligne droite, et ils ne peuvent rien faire |
| Le Perchoir | je monte, et on me scie | **Gros caillou** : on y frappe aussi une pierre, mais personne n'est dessus |
| Feu aux fesses | je transforme quelqu'un en fusée qu'il conduit | **Réacteur** : c'est moi qui vole |
| Le Tuyau | je pousse en continu en protégeant ce qui traîne derrière moi | **Vague** part une fois et n'a pas de point faible |
| Saute-mouton | je saute de tête en tête | aucun |
| Coup de jus | je me charge en frottant, puis je touche | aucun dans les 21 ; Torche (refusée) brûlait tout ce qui approchait |
| Trois coups | je tape en rythme | aucun |
| Le Moulinet | je fais d'un joueur une masse qui tourne | **Déménagement** porte aussi quelqu'un, mais on ne frappe pas avec |
| La Baudruche | je gonfle sans savoir où ça craque | aucun |
| Ombres longues | je déplace les ombres pour qu'on tape dedans | **Roulis** : stick droit et toute l'arène aussi, mais je reste libre de bouger |
| L'Ambre | je mets la bagarre en pause, un autre la relance | **Collet** fige un joueur ; ici on garde surtout ce qui vole |

**Les points faibles**
- **La paire à surveiller** : Ombres longues et Roulis, à cause du stick droit. Le Roulis plaît déjà : si on les confond, c'est Ombres longues qui sort.
- **Trois sorts prennent la main** sur quelqu'un un instant (Chenille, Moulinet, Feu aux fesses). Jamais plus de 3 s, et la victime garde toujours quelque chose à faire, sauf dans le Moulinet : c'est pour ça qu'il dure 1,2 s.
- **L'Ambre** rappelle les tirs arrêtés en l'air, écartés dans `SORTS_V2.md`. La différence, c'est que tout le monde peut la casser et choisir où ça repart.

## 6. Lisible à 4, sans texte
- Chaque sort montre son état par l'objet : le tapis se tend, les cheveux se dressent, le tuyau gonfle, la boule d'air tremble avant d'éclater.
- Le propriétaire se lit à son picto, tissé dans le tapis et l'écharpe, peint sur le tambour, percé dans les ombres.
- Trois coups : un cercle se referme sur le bord du tambour pour montrer quand appuyer. Le rythme doit se lire sans le son.
- Ombres longues : les ombres frappables sont noires et nettes, les ombres normales restent floues.
- Clavier : frotter, c'est alterner Q et D ; tourner, c'est faire un cercle à la souris.

## Questions au client
1. **Étoffe, Résine et Tambour : on garde les trois ?** Recommandé : oui. S'il faut en enlever une, la Résine, la plus faible en duel.
2. **Le premier lot de 5 te va ?** Recommandé : oui. Si un sort plus loin dans la liste te fait plus envie, on l'échange.
