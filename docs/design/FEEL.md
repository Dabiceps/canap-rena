# Le ressenti : dash, coups, vibrations

**Proposition d'accord entre le game designer et le QA, 2026-12-21 : rien n'a encore été joué.** Audit du QA : `docs/qa/FEEL_AUDIT.md`.

**L'idée** : le jeu répond tout de suite, chaque coup a un poids, et 4 joueurs restent lisibles. Les commandes d'abord, le spectacle ensuite.

## 1. Les références
« Lu » : source ouverte. « Extrait » : vu dans un résultat de recherche, moins sûr.

| Source | Ce qu'on en prend |
|---|---|
| [Smash, arrêt sur image](https://www.ssbwiki.com/Hitlag) (lu) | L'arrêt grandit avec les dégâts : (dégâts × 0,65 + 6) images. Il est réduit à 0,86 à 4 joueurs. Même logique, en 5 fois plus court |
| [Celeste, code](https://raw.githubusercontent.com/NoelFB/Celeste/master/Source/Player/Player.cs) (lu en partie) | Dash de 0,15 s, sortie avec élan (course 90, dash 240, sortie 160). Pardon de 0,1 s au bord, aide sur les coins |
| [Dead Cells, astuces](https://80.lv/articles/dead-cells-hidden-tricks-that-make-the-game-feel-fair) (lu) | 30 à 40 petites aides jamais affichées |
| [Hades, joueurs sur Steam](https://steamcommunity.com/app/1145360/discussions/0/5185299686162074064) (extrait, fil à confirmer) | Frapper pendant le dash enlève la protection |
| [Règle des 100 ms](https://gamejuice.pages.dev/articles/controls-responsiveness-100ms-rule) (extrait) | Au-delà, la réponse ne paraît plus immédiate |
| [Vlambeer](https://gamedeveloper.com/design/vlambeer-co-founder-shares-advice-on-building-better-action-games) (extrait) | Ajouter les retours un par un |
| [TowerFall](https://www.gamedeveloper.com/design/the-magic-of-i-towerfall-i-depth-simplicity-community) (extrait) | Tout se lit d'un regard |
| [Xbox, guide 110](https://learn.microsoft.com/en-us/gaming/accessibility/xbox-accessibility-guidelines/110) (lu) | La vibration se coupe, se dose, et ne porte jamais seule une information |
| [Unity, vibrations](https://docs.unity.com/en-us/com.unity.inputsystem/7.1.0/manual/gamepad-haptics) (extrait) | Deux moteurs : grave = poids, aigu = précision |

Aucun chiffre trouvé sur les vibrations par événement : **toutes celles du §2 sont des estimations**, comme les autres valeurs sans source.

## 2. Les événements
Vibration : moteur grave / moteur aigu / durée en ms. Aucune secousse de caméra si rien n'est écrit.

| Événement | Arrêt | Image | Son | Vibration |
|---|---|---|---|---|
| **Dash** | non | étiré à 1,25, tassé à 0,9 à l'arrivée, poussière au départ et à l'arrivée | souffle d'air | 0 / 0,35 / 60 |
| **Dash contre un mur** | non | écrasé contre le mur, poussière | choc mat | 0,2 / 0,2 / 60 |
| **Coup dans le vide** | non | le corps suit la lame | lame dans l'air | 0 / 0,15 / 40 |
| **Je touche** (12) | 40 ms | rien sur moi ; caméra 0,05 m | impact clair de l'arme | 0,15 / 0,45 / 70 |
| **Je suis touché** (12) | 40 ms | corps blanc 50 ms, penché ; **ma barre de PV tremble** (l'anneau garde sa taille : demande du client, 2026-12-23) | **un 2e son**, le corps, plus grave, avec une hauteur par joueur | 0,5 / 0,3 / 120 |
| **Coup lourd** (26) | 80 ms | pareil en plus fort ; caméra 0,10 m dans le sens du coup | impact grave + corps | je touche 0,6 / 0,5 / 130 ; touché 0,9 / 0,5 / 200 |
| **Parade réussie** | 80 ms | flash blanc à l'arme ; caméra 0,04 m | tintement unique | pareur 0,3 / 0,8 / 90 ; attaquant 0,5 / 0,2 / 120 |
| **Parade ratée** | non | garde ouverte 250 ms | souffle mat | 0 / 0,1 / 40 |
| **Sort lancé** | non | recul du bras et du buste | départ court | 0,1 / 0,3 / 50 |
| **Sort qui touche** (15) | 40 ms, cible seule | comme un coup reçu ; caméra 0,05 m | impact + corps | lanceur 0 / 0,3 / 50 ; cible 0,4 / 0,3 / 100 |
| **Dégât de zone** | non | petite lueur de l'élément sur la victime, **rien chez le propriétaire** | grésillement bas, 2 par seconde maximum | victime 0,15 / 0 / 50, 2 par seconde maximum |
| **Élimination** | 80 ms | la victime part dans le sens du coup ; caméra 0,12 m | impact + note grave | tueur 0,7 / 0,7 / 180 ; victime 1 / 0,6 / 300 |
| **Chute** | non | bras qui battent, le perso rapetisse ; **une marque à sa couleur au bord, 0,5 s** | sifflement qui descend, **dès que le sol manque** | victime 0,6 / 0 / 250 ; celui qui a poussé 0,2 / 0,5 / 100 |
| **Dash prêt** | non | l'anneau, rempli, pulse une fois | petit clic | 0 / 0,15 / 30 |
| **Sort prêt** | non | son icône s'allume | clic si la recharge dure 3 s ou plus | non |
| **Appui refusé** | non | l'anneau ou l'icône tremble 100 ms | petit « toc » sourd | non |
| **Début / fin de round** | non | en garde / pose du gagnant et ralenti 0,6 s | coup clair / jingle | tous 0,2 / 0,4 / 80 ; gagnant 0,4 / 0,4 / 300 |

**Qui vient d'être touché ?** Un seul son partagé ne le dit pas, le QA a raison. Donc deux sons : l'arme dit « ça a touché », le corps dit « c'est lui ». L'image donne déjà la réponse sans son ni vibration.

**Appui refusé.** L'anneau se remplit pendant la recharge : on voit le temps restant avant même d'appuyer. Le « toc » ne sort que si la recharge dépasse le tampon, au plus 2 fois par seconde. Si le perso est occupé par un coup, rien : on le voit déjà.

**Mort.** Le corps reste visible dès la première image. Le flash devient un anneau autour de lui, à 50 % d'opacité maximum sur le corps, en 0,15 s.

**Chute.** Personne ne remonte, donc la mort compte au bout de **0,30 s** au lieu de 0,7 s (profondeur 1,1 m au lieu de 5). L'image, elle, continue de tomber : c'est à ajouter côté affichage.

### L'arrêt sur image : je change d'avis
Avant, je gardais tout en visuel. Mais avec un recul, le perso affiché saute ensuite de 0,4 à 0,6 m.

**Nouvelle règle : la cible reste vraiment sur place pendant l'arrêt, puis son recul part.**
- **Seul son déplacement est suspendu.** Ses minuteurs continuent : recharges, protection, gel, coup en cours.
- **Pas d'arrêt** si elle est en dash, protégée, gelée, en chute ou morte, ni à l'épée lourde pendant la préparation et le coup. Si l'un de ces états arrive pendant l'arrêt, il y met fin.
- **Si son dash est prêt, il la libère au même pas.**
- **Plafond : 80 ms sur 300 ms glissantes, par cible, toutes sources confondues.** Une fois atteint, le recul part tout de suite.
- L'image et la réalité sont au même endroit : plus de saut. On voit le choc, puis le départ.
- Le recul part après l'arrêt et **garde la même distance**. L'attaquant n'est figé qu'à l'image, donc ses dégâts par seconde non plus. Son écart reste sous 0,2 m, car il avance au ralenti pendant un coup.
- Durées : 20 ms pour la dague, 40 pour 12 dégâts, 80 pour 26.

Le test du QA (0,2 m au plus après 3 images) passe déjà aujourd'hui, d'après la formule de rattrapage : 8 % de l'écart reste après 50 ms. Le vrai défaut est la vitesse du saut. Il faut donc mesurer l'écart **à chaque image**.

## 3. Le dash

| Point | Aujourd'hui | Proposé |
|---|---|---|
| Vitesse | 26,7 m/s pendant 0,15 s, 4 m | **8 pas de 20 ms, soit 0,16 s : 30 m/s pendant 5 pas, puis 24, 16 et 10 m/s ; toujours 4 m** |
| Sortie | 6 m/s d'un coup | stick poussé : 10 puis 6 m/s en 0,06 s ; stick au centre : comme aujourd'hui, pour ne pas glisser dans le vide |
| Invulnérable | 0,12 s | pareil : 6 pas sur 8. Les 2 derniers sont punissables |
| Appui gardé | 0,12 s | **0,16 s pour toutes les actions** : un appui fait pendant le dash n'est jamais perdu |
| Au-dessus du vide | coupé après 0,1 s | **il va au bout** |
| Contre un mur de face | recharge payée, aucun signe | **il s'arrête et rend la main tout de suite**, avec un choc ; l'invulnérabilité s'arrête avec lui ; recharge non remboursée |

**Pas de montée en vitesse** : le QA demandait une montée et une descente. Une montée retarderait la réponse. Le freinage, lui, dure 3 pas.

**Le vide.** Couper un dash en l'air ressemble à un bug. Il va donc au bout, puis on tombe **tout de suite** s'il n'y a pas de sol, sans délai de pardon en plus. Le pardon de 0,1 s reste pour la marche. Trou franchissable, en partant pile du bord :

| | Trou maximum |
|---|---|
| Aujourd'hui | 3,2 m : il plane jusqu'à 2,7 m, et se sauve si le pas suivant trouve du sol |
| Nouvelle courbe, dash toujours coupé | 3,5 m |
| **Nouvelle courbe, dash qui va au bout** | **4 m** |

Règle pour les maps : un trou de 3 blocs se passe, 4 blocs demandent d'être parfait, 5 ne se passent pas. Aucune map actuelle ne change (vérifié par le QA), sauf peut-être les trous créés par la mort subite et les événements.

**Le mur.** « De face » veut dire : plus de 80 % du déplacement bloqué pendant 2 pas. Glisser le long d'un mur reste permis. Pas de remboursement : sinon, dasher dans un mur devient une protection bon marché.

**Ce que le dash annule** : la préparation et le retour d'un coup, et la charge de l'arc. Jamais le coup lui-même : l'appui attend. Exception, **l'épée lourde** : seulement à partir de la moitié du retour (0,22 s), sinon elle perd son point faible. Bloqué pendant une parade ratée et un gel. Il s'ajoute au recul, il ne l'efface pas. Une frappe n'annule jamais un dash.

## 4. Les règles à 4 joueurs
- **Priorité** : élimination et chute, parade, coup lourd, coup, dash et lancer, recharge.
- **Caméra** : on garde la plus forte secousse, sans additionner. Maximum 0,12 m, 0,2 s, jamais de rotation.
- **Vibration** : seulement la manette concernée, la plus forte valeur par moteur, 300 ms maximum. Tout s'arrête à la pause, à la fin du round, à la déconnexion et en quittant.
- **Son** : l'anti-doublon de 40 ms compte **par cible**, plus par type. Deux joueurs touchés font deux impacts ; un même joueur touché deux fois n'en fait qu'un. Passer de 8 à 16 voix, impacts prioritaires.
- **Dégât continu** : l'événement le dit lui-même. On ne le devine pas à une direction nulle.
- **Options** : secousses 0, 50 ou 100 % ; vibrations 0 à 100 % par joueur, dans le lobby ; flashs réduits.

## 5. Les temps dans les données
**Ce qui est écrit est ce qui se passe.** Zéro, c'est le pas où le coup démarre. Une préparation de 0,06 s donne les dégâts exactement 0,06 s après. Le coup suivant peut partir après préparation + coup + retour. Le pas de départ ne compte pas.
- **Toutes les durées sont des multiples de 20 ms**, le pas de la simulation.
- **Épée légère** : ses vrais chiffres sont 0,04 / 0,10 / 0,22. On garde ce ressenti et on corrige la donnée. Total et dégâts par seconde inchangés.
- **Arc, arbalète et disque** : arrondis reportés dans `ARMES.md`, avec les dégâts par seconde.
- On reste à 50 pas par seconde tant que le délai n'est pas mesuré.

## 6. L'ordre de travail
Un lot à la fois. Le test automatique se fait tout de suite, la question attend des joueurs.

| # | Lot | Test automatique | Question de playtest, plus tard |
|---|---|---|---|
| 1 | Temps des données, annulation par le dash, appuis gardés | Dégâts au temps écrit, au pas près. Dash prêt, appuyé à chaque pas d'une frappe légère : il part en 0,12 s au plus | « Combien de fois as-tu appuyé pour rien ? » |
| 2 | Courbe, vide et mur | 4 m à 0,05 près en 8 pas ; vitesses 30 × 5, 24, 16, 10 ; trou de 3,9 m passé, 4,1 m raté ; arrêt au 2e pas bloqué par un mur, pas en glissant | « Le dash est-il puissant ? Sais-tu où tu arrives ? » |
| 3 | Vibrations | Un coup sur J2 ne fait vibrer J2 qu'en « touché » et l'attaquant qu'en « je touche » ; les autres à 0 ; tout à 0 en fin de round | « Yeux fermés : tu touches, ou tu es touché ? » |
| 4 | Arrêt sur image | Écart entre image et réalité de 0,2 m au plus, **à chaque image** ; recul total inchangé ; un dash libère au même pas ; minuteurs jamais suspendus ; aucun arrêt dans les états exclus ni pour une zone ; 3 attaquants + dague : jamais plus de 80 ms sur toute fenêtre de 300 ms | « Tu vois un recul ou un saut ? » |
| 5 | Coup reçu, sons par cible | 2 cibles à 30 ms = 2 impacts ; même cible = 1 ; l'attaquant ne devient jamais blanc | « Qui vient d'être touché ? » |
| 6 | Mort et chute | Son au pas où la chute commence ; mort à 0,30 s ; flash à 50 % au plus sur le corps | « Qui est mort, et comment ? » |
| 7 | Recharge et appui refusé | « Prêt » envoyé une seule fois ; 10 appuis en 1 s = 2 « toc » au plus | « Tu sais quand ton dash revient ? Le toc t'agace ? » |
| 8 | Caméra et options | 10 coups en 0,2 s : 0,12 m au plus ; à zéro, rien ne bouge ni ne vibre | « L'écran bouge trop, ou pas assez ? » |

Le délai entre l'appui et l'image est à mesurer à part, avec le lead dev : but 50 ms en moyenne, jamais plus de 100 ms.

## 7. Accord avec le QA

| # | Point | Décision | Avis du QA |
|---|---|---|---|
| 1 | Donner ou recevoir un coup | deux sons, barre de PV de la victime | d'accord. Testable en pur C# (sorties de son et d'image par événement). |
| 2 | Dash au-dessus du vide | il va au bout, puis chute immédiate ; 4 m au plus | d'accord, avec précisions. Le trou « aujourd'hui » est bien 3,2 m (coupé au 6e pas, 0,12 s) : mon 2,7 m était faux. Écrire que le pardon de 0,1 s n'est supprimé qu'après un dash, pas à la marche ; et que la chute en plein dash (`PlayerSimulation.cs:333-337`) est suspendue. Cartes (`Data/Maps/*.json`, cases de 1 m, lues par script) : ILOT n'a aucun trou entre deux sols ; RUE n'a qu'un seul trou de 4 cases (ligne 22, x 24-27) et il sépare deux murs de bâtiments, pas deux sols : aucune carte ne change. Non vérifié : trous créés par l'effondrement (`suddenDeath`) et les événements. |
| 3 | Saut après l'arrêt | la cible reste vraiment sur place 20 à 80 ms, le dash la libère. **Statut : les 4 conditions (a) à (d) et les tests du QA sont acceptés et écrits au §2 ; signature du QA à confirmer** | **refusé : trop flou pour toucher la simulation.** Dire : (a) la cible garde ses minuteurs (recharges, i-frames, gel, coup en cours) pendant l'arrêt, seul son déplacement est suspendu ; (b) pas d'arrêt si elle est en dash, protégée, tombante, morte ou gelée, ni pour l'épée lourde pendant sa préparation et son coup (elle ne doit pas être repoussée) ; (c) le plafond « 80 ms par 300 ms » est **glissant, par cible**, comptée toutes sources confondues, pas par attaquant ; (d) le recul reste de même distance (démarre après l'arrêt). Calcul : 3 attaquants à la légère donnent 3 x 40 ms, plafonné à 80 : pas de boucle infinie (27 % d'immobilité au pire), mais sans (c) un 3 contre 1 en tire 120 ms. Test à ajouter : 3 attaquants + dague, jamais plus de 80 ms immobile sur toute fenêtre de 300 ms ; dash appuyé pendant l'arrêt = parti au même pas. |
| 4 | Mesure de ce saut | à chaque image, pas après 3 images | d'accord. Faisable en PlayMode avec un temps d'image simulé, sans client. |
| 5 | Appui refusé | tremblement et « toc », 2 par seconde au plus, sans vibration | d'accord. Fenêtre de 2 par seconde testable avec une horloge factice. |
| 6 | Recharge | l'anneau se remplit, puis pulse | d'accord. À vérifier en playtest : l'anneau fait 0,23 m d'épaisseur, soit 6 à 9 px à 4 joueurs sur la vidéo de la rue. |
| 7 | Mort | anneau autour du corps, 50 % d'opacité au plus | d'accord. |
| 8 | Chute | son immédiat, mort à 0,30 s, marque au bord | d'accord. 1,1 m en 0,30 s est exact (g = 25). Attention : le perso mort ne bouge plus (`StepFalling` s'arrête à la mort), donc « l'image continue de tomber » demande du code de présentation, pas seulement la donnée. |
| 9 | Dash contre un mur | arrêt immédiat, choc, pas de remboursement | d'accord sur le principe. À écrire : seuil de « mur de face » (déplacement bloqué à plus de 80 % sur 2 pas, pas en glissant), et si les i-frames s'arrêtent avec le dash (je veux oui). |
| 10 | Temps des données | temps réels, multiples de 20 ms, pas de départ non compté | d'accord. Vérifié : la légère 0,04 / 0,10 / 0,22 est bien ce que fait le code (dégâts au 3e pas, `PlayerSimulation.cs:629-640`), total 0,36 inchangé. Tableau §5 contre `ARMES.md` : dague, lance, lourde déjà multiples de 20 ms ; arc 0,10 / 0,05 / 0,35 -> 0,10 / 0,06 / 0,34 garde 0,50 ; disque 0,05 -> 0,06. Une erreur : l'arbalète 1,25 s -> **1,24 s** (1,22 s s'éloigne de 0,03 s). |
| 11 | Dégâts de zone | ni arrêt, ni flash blanc, ni secousse, rien chez le propriétaire | d'accord. Il faut un champ « dégât continu » dans l'événement (§4), sinon on retombe sur le défaut actuel. |
| 12 | Sons fusionnés | anti-doublon par cible, 16 voix | d'accord. La logique d'anti-doublon doit sortir de `SfxPlayer` (MonoBehaviour) pour être testée sans son. |
| 13 | Dash qui annule un coup | préparation et retour ; épée lourde à part ; tampon de 0,16 s partout | d'accord. Vérifié : un appui pendant le coup attend la fin du coup (0,10 s au pire + 1 pas = 0,12 s, le test du lot 1 est tenable). Ajouter : tampon des coups et sorts aussi à 0,16 s, sinon un appui dans les 0,03 premières secondes du dash (0,15 s) est perdu. Et 0,15 s de tampon pour un dash de 0,15 s est à la limite exacte : prendre 0,16 s. |
| 14 | Courbe du dash | variante du QA retenue : 8 pas, 0,16 s, sans montée | d'accord. Vérifié par le calcul : 30 m/s sur 5 pas = 3,0 m ; freinage linéaire 30 -> 10 m/s en 0,05 s, vitesse prise **au milieu du pas** : 26 x 0,02 + 18 x 0,02 + 12 x 0,01 (demi-pas) = 0,52 + 0,36 + 0,12 = 1,0 m ; total 4,00 m. Si le code prend la vitesse au début du pas on obtient 4,18 m, à la fin 3,82 m : le test « 4 m à 0,05 près » exige d'écrire « milieu du pas ». Correction du texte : le freinage dure **2,5 pas** (3 touchés), pas 3. Variante sans demi-pas si la fragilité gêne : 0,16 s, vitesses 30, 30, 30, 30, 30, 24, 16, 10 = 4,00 m exact, i-frames 0,12 s = 6 pas. |
| 15 | Vibrations | valeurs du §2, réglables par joueur | d'accord comme valeurs de départ, aucune n'est sourcée. Non vérifié : que `SetMotorSpeeds` marche sur toutes les manettes du client (DualSense ou Xbox sous Windows). Tests faisables avec une fausse sortie de vibration. |
