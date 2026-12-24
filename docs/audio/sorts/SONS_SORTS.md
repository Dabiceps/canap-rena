# Les sons des sorts

2026-12-23. Suit `docs/design/SORTS.md` (proposition non validée). **Personne n'a encore écouté ces sons** : tout est vérifié par la mesure. Rien n'est dans `game/`.

## Ce qu'il y a à écouter

Chaque fichier joue la séquence entière d'un sort, aux durées du §6. WAV (48 kHz, 16 bits, mono) et MP3, dans ce dossier.

| Fichier | Ce qu'on entend, dans l'ordre | Durée |
|---|---|---|
| `boule_de_feu` | souffle court (0 s), petit crépitement en vol, pouf (0,6 s), braises | 1,45 s |
| `depart_de_feu` | braise jetée, feu qui s'épaissit pendant 4 s, deux touches (3,1 et 3,6 s), il rétrécit | 5,8 s |
| `eclair` | grésil du fil (0,25 s), claquement, un petit saut vers le voisin (0,36 s) | 0,75 s |
| `nuage` | départ vers la cible, ronron, 3 tics de plus en plus serrés (2,7 s), claquement (3,4 s) | 3,85 s |
| `vague` | l'eau se lève, froissement qui monte, éclaboussure (0,93 s) | 1,45 s |
| `tourbillon` | l'eau se met à tourner, spirale 3 s, retombe | 3,7 s |
| `glace_court` | exemple de famille : craquement sec, éclats, puis rien | 0,75 s |
| `pierre_court` | exemple de famille : raclement, silence, choc grave, quelques morceaux | 1,25 s |

Ce sont des **séquences d'écoute**, pas les clips du jeu. En jeu, les durées suivent les événements : il faudra des clips séparés (départ, boucle, impact, fin), à découper après le choix du client.

Refaire : `node docs/audio/sorts/src/gen.mjs`, puis `node docs/audio/sorts/src/mesure.mjs`. Sources et licences : `SOURCES.md` (tout en CC0, plus un bourdon de synthèse pour le Nuage). Mesures : `mesures.json`.

## La matière de chaque famille

| Famille | Reconnaissable à | Forme dans le temps | Zone | N'a jamais |
|---|---|---|---|---|
| **Feu** | souffle chaud et grave, crépitement | gonfle puis se ronge | grave et bas médium | claquement sec, note, tintement |
| **Glace** | craquement de glace, éclats qui tintent | attaque nette, puis **silence** | aigu (au-dessus de 1,5 kHz) | boucle, souffle, grave |
| **Foudre** | grésil électrique, claquement sec | rien, puis tout, puis plus rien | haut médium et aigu | queue longue, roulement de tonnerre, grave soutenu |
| **Eau** | froissement et éclaboussure de vraie eau | attaque douce, monte, s'étale | médium | attaque sèche, grave, crépitement |
| **Pierre** | raclement, choc grave, morceaux qui tombent | lourd, avec un silence avant le choc | grave et médium | aigu brillant, son continu (hors raclement) |

Aucun enregistrement n'est partagé entre deux familles.

## Niveaux et priorités

Niveau = les 50 ms les plus fortes du fichier, en dBFS. Volume en jeu : le même que le reste (`Hero`, 0,8 × 0,6). Repères mesurés des sons actuels : touche -10, épée -15, tir -18.

| Niveau | dBFS | Pour |
|---|---|---|
| N1 | -16 | gros impact à longue recharge |
| N2 | -18 | impact courant |
| N3 | -22 | départ, lancement |
| N4 | -27 | boucle, trajet, durée |
| N5 | -33 | fond presque inaudible |

Priorité : **P1** mort et coup qui touche (sons actuels), **P2** signal de danger à entendre, **P3** impact et réaction, **P4** départ, **P5** boucle.

Variations : « 3 » = trois fichiers, jamais le même deux fois de suite, hauteur ±5 %. Les signaux (tics, fil, bulles) gardent une hauteur fixe.

## Les 20 sorts

| Sort | Déclenchements | Couches | Durée | Niveau | Prio | Var. |
|---|---|---|---|---|---|---|
| **Boule de feu** | lancer, impact | souffle court ; pouf + braises ; vol presque muet | 0,3 + 0,8 s | N3 / N2 | P4, P3 | 4 |
| **Souffle** | début, boucle, relâche | souffle continu grave ; coupe en 60 ms | 1,4 s au plus | N3 / N4 | P4 | 2 |
| **Départ de feu** | jet, boucle, touche, fin | petit allumage ; feu qui s'épaissit ; bouffée par touche | 5 s | N4, touche N3 | P5 | 2 |
| **Torche** | allumage, boucle, clignote, fin | « wouf » ; crépitement léger qui hoquette à la fin | 3 s | N3 / N5 | P4 | 2 |
| **Épines** | lancer | 5 craquements de plus en plus rapides, le dernier double à la fourche | 0,45 s | N2 | P3 | 3 |
| **Miroir** | pose, renvoi, casse | prise sèche ; **la seule note tenue de la glace** au renvoi ; bris | 0,15 / 0,3 / 0,3 s | N3 / N2 / N2 | P3 | 3 au renvoi |
| **Glaçon** | prise, éclat | craquement sec ; silence ; éclatement | 0,1 + 0,4 s | N3 / N1 | P3 | 2 |
| **Collet** | pose, armé, déclenche | posé muet ; petit déclic à 0,6 s ; deux claquements serrés | 0,1 / 0,3 s | N5 / N1 | P4, P2 | 2 |
| **Éclair** | fil, claquement | grésil qui monte ; claquement sec ; grésillement court | 0,25 + 0,3 s | N4 / N1 | P2, P3 | 3 |
| **Poteau** | plante, arc, contact | clac ; arc muet tant que personne n'est près ; zap au contact | 5 s | N3 / N5 / N2 | P3 | 3 au contact |
| **Nuage** | accroche, ronron, tics, frappe | départ ; ronron ; 3 tics ; claquement avec du corps | 0,4 + 3 s | N4 / N4 / N2 / N1 | P2 sur les tics | 2 |
| **Retour** | pose, rappel | clic ; aspiration à l'envers puis claquement | 0,1 / 0,3 s | N4 / N2 | P3 | 2 |
| **Vague** | lever, front, arrivée | remous ; froissement qui monte ; éclaboussure | 0,95 + 0,4 s | N3 / N2 | P3 | 3 |
| **Tourbillon** | début, boucle, fin | remous ; eau qui tourne, 1,1 à 1,6 tour par seconde | 3 s | N3 / N4 | P5 | 2 |
| **Geyser** | bulles, jet | bulles qui accélèrent (**enregistrement manquant**) ; jet | 0,8 + 0,3 s | N3 / N1 | P2, P3 | 2 |
| **Glisse** | début, boucle, choc | glissement d'eau continu ; éclaboussure au contact | 1 s au plus | N3 / N4 / N2 | P4 | 2 |
| **Pavé** | levée, vol, chute, fissure | raclement qui suit la charge ; silence en vol ; choc grave | 0,8 + 0,6 + 0,4 s | N4 / N1 | P2, P3 | 3 |
| **Muraille** | sortie, bascule, choc | grondement court ; craquement pendant 0,4 s ; gros choc | 0,25 / 0,4 / 0,4 s | N3 / N2 / N1 | P2, P3 | 2 |
| **Ancre** | lancer, plante, tension, casse | maillons ; choc mat ; maillons seulement quand elle se tend | 2 s | N3 / N2 / N4 | P3 | 3 |
| **Statue** | monte, copie, tombe | pierre qui frotte ; petit choc quand les yeux s'allument ; effritement | 0,25 / 0,2 / 0,4 s | N4 / N3 / N4 | P4 | 2 |

Le sort copié par la Statue joue son propre son à -4 dB. Écho, Doublé et Relais aussi : la copie ne doit pas couvrir l'original.

## Les réactions

Un son de réaction **remplace** l'impact du 2e élément : on ne les empile pas.

| Réaction | Déclenchement | Couches | Durée | Niveau | Prio | Var. |
|---|---|---|---|---|---|---|
| Court-circuit | eau + foudre | éclaboussure, puis un zap par joueur relié (3 au plus, 40 ms d'écart) | 0,35 s | N1 | P3 | 2 |
| Prise en glace | eau + glace | petite éclaboussure coupée net par un craquement | 0,25 s | N2 | P3 | 2 |
| Surcharge | feu + foudre | un claquement, puis une bouffée de feu grave | 0,4 s | N1 | P3 | 2 |
| Fonte | feu + glace | un éclat qui tinte, puis eau qui coule | 0,35 s | N3 | P3 | 2 |
| Vapeur | feu + eau | « pschh » qui meurt vite, le nuage reste muet | 0,8 s | N3 | P3 | 2 |
| Lave | feu + pierre | bouffée grave et grésillement lourd (**bouillonnement manquant**) | 0,6 s | N3 | P3 | 2 |
| Éclatement | glace + foudre | bris de verre, sans le claquement | 0,3 s | N2 | P3 | 3 |
| Aimant | foudre + pierre | petits cailloux qui s'entrechoquent deux fois | 0,4 s | N3 | P3 | 2 |
| Cul-de-sac | glace + pierre | trois chocs de pierre à 60 ms d'écart, un craquement | 0,4 s | N2 | P3 | 2 |
| Boue | eau + pierre | succion molle (**enregistrement à trouver**) | 0,4 s | N3 | P3 | 2 |

Entre les sorts, dans la map : mêmes sons que la réaction de la même paire, à -4 dB et une seule fois à l'apparition. Flaque électrisée : grésil N5 en boucle. Feu éteint par l'eau : Vapeur. Miroir ou cristaux qui fondent : Fonte. Vague figée : Prise en glace. Éclair coupé en deux par un Miroir : la note du renvoi. Bloc chargé par la foudre : silence, puis zap au contact.

Les passifs n'ont **pas** de son à chaque dégât : Brûlure, Givre, Trempé et Lesté sonnent à la pose seulement (N4), au plus une fois par seconde et par joueur.

## Les règles à 4 joueurs

Le moteur a 16 voix, plus 4 pour les pas (`SfxPlayer`).

**Nombre de voix**
- Sorts et réactions : 8 voix au plus, dont 3 boucles. Les coups, les morts et l'épée gardent le reste.
- 2 voix au plus par sort, 3 par famille, 2 par joueur (sa boucle et son dernier son).
- Le même clip n'est pas relancé avant 80 ms. Une réaction au plus toutes les 150 ms à l'écran.

**Ce qui se coupe**
- Plus de voix : on coupe la priorité la plus basse, puis la plus ancienne, en 30 ms. Un P2 n'est jamais coupé par un P3, P4 ou P5.
- 4e boucle demandée : la plus ancienne s'arrête. Deux boucles identiques : une seule joue.

**Ce qui baisse**
- Sous une mort, une explosion ou 20 dégâts et plus : les boucles perdent 6 dB pendant 0,25 s.
- Chaque boucle en plus de la première : -3 dB sur toutes les boucles.
- Plus de 3 impacts en 100 ms : les suivants à -6 dB.
- La musique garde sa baisse actuelle sous les gros coups. Aucun sort ne la baisse.

**Comment une boucle s'arrête**
- Fin normale : fondu de 0,3 s, au rythme de l'image (0,5 s pour le Départ de feu).
- Souffle relâché : 60 ms, « s'arrête net ».
- Sort cassé ou annulé (Court-circuit, lanceur mort, éteint par l'eau) : 60 ms, puis le son de la cause.
- Fin de round, pause, menu : toutes les boucles en 0,2 s. Aucune boucle sans durée maximale : elle s'arrête seule à la durée du sort + 0,5 s.

## Mesures

| Fichier | Crête | 50 ms les plus fortes | Momentané | Centre du spectre | Plus long blanc |
|---|---|---|---|---|---|
| boule_de_feu | -3,0 | -17,1 | -24,8 LUFS | 613 Hz | 50 ms |
| depart_de_feu | -3,0 | -23,5 | -29,4 | 1,7 kHz | 90 ms |
| eclair | -3,0 | -17,4 | -22,3 | 4,1 kHz | 0 |
| nuage | -3,0 | -17,1 | -22,1 | 2,1 kHz | 70 ms |
| vague | -3,0 | -21,6 | -23,7 | 1,8 kHz | 0 |
| tourbillon | -5,5 | -22,7 | -24,8 | 1,4 kHz | 0 |
| glace_court | -3,0 | -20,8 | -23,6 | 5,2 kHz | 60 ms |
| pierre_court | -4,4 | -16,6 | -22,5 | 1,2 kHz | 120 ms (voulu) |

- Départ et fin de chaque fichier à zéro. Au plus 10 ms de blanc au début. Les MP3 ne dépassent pas -2,8 dB.
- Sauts brusques d'échantillon : 32 dans `depart_de_feu`, 4 dans `boule_de_feu`, 1 dans `pierre_court`, 0 ailleurs. Ceux du feu viennent du crépitement (la source en a 19 en 2,1 s).
- **4 sorts à la fois avec la musique** (volumes du jeu, `big_mojo` et `ibn_al_noor`, impacts groupés) : crête du mélange -6,3 dB, pas d'écrêtage. Les sorts sont en médiane 6 à 15 dB **sous** la musique, et ressortent de 8 à 17 dB au plus fort.
- Dans leur meilleure bande, les sorts dépassent la musique de 18 à 24 dB ; le coup qui touche, de 29. Les coups restent devant. Éclair, Vague et glace sortent jusqu'à 5 dB de plus que l'épée au-dessus de 4 kHz : à baisser en premier si le client les trouve trop présents.

## Ce qui manque

| Manque | Pour | Il faudrait |
|---|---|---|
| Bulles et gouttes (« ploc ») | Geyser, fin de Vague | un enregistrement CC0 de bulles dans l'eau et de grosses gouttes. Rien n'est imité à la place |
| Eau qui tourne | Tourbillon | une eau remuée en rond. Ici : un remous d'eau dont le volume tourne |
| Allumette | Départ de feu | une allumette craquée. Ici : un petit allumage de gaz |
| Pierre qui frotte | Pavé, Statue | une dalle traînée. Ici : du gravier ralenti |
| Maillons | Ancre | la seule chaîne du dossier (fs448917) n'a pas été examinée |
| Succion, bouillonnement | Boue, Lave | boue et liquide épais |

Tout téléchargement demande l'accord du client.

## Objections au game design

| Problème | Solution proposée |
|---|---|
| Miroir, Collet et Épines sont tous des craquements | Miroir : seul à tinter une note. Collet : double claquement. Épines : série qui accélère |
| Ronron du Nuage et bourdon du Poteau se confondent et fatiguent | Seul le Nuage ronronne. Le Poteau est muet, et zappe quand on le touche |
| « Claquement inversé » du Retour se confond avec l'Éclair | Aspiration à l'envers avant le claquement |
| On n'esquive pas l'Éclair à l'oreille : 0,25 s de petit grésil sous la musique | Le fil doit se lire à l'image ; le son ne fait que confirmer |
| Brûlure toutes les secondes à 4 joueurs : crépitement permanent | Son à la pose seulement, rien par dégât |
| « Long pschh » de la Vapeur (2,5 s) couvre fils, tics et épées | Bouffée de 0,8 s, puis nuage muet |
| « Vibration basse » de l'Aimant : inaudible sur une télé, confondue avec le Nuage | Cailloux qui s'entrechoquent |
| Court-circuit « claquement mouillé » trop proche de l'Éclair | L'eau d'abord, puis un zap par joueur relié |
| Surcharge, impact de la boule et explosion : trois « boum » | Surcharge : claquement puis bouffée, moins de 0,4 s |
| Vague, Tourbillon, Glisse, Geyser : quatre sons d'eau continus | Montée unique, rotation, glissement, bulles. Sans bulles enregistrées, le Geyser ne s'entend pas venir |
| Cul-de-sac (trois chocs) ressemble à la Muraille (trois blocs) | Cul-de-sac : trois chocs secs et un craquement de glace |
