# Retours de jeu du client, 2026-12-23 : plan

Statut : **planifié, rien n'est lancé.** Le client éteint son PC. Reprise sur son message.
Version jouée : `b5d2047` (main local, non poussé). Retour arrière possible : étiquette `avant-animations-v6`.

## 0. À la reprise, avant tout
- La suite PlayMode de l'état joué n'a jamais donné de résultat (EditMode : 729 sur 730, 1 ignoré). L'extinction l'a sans doute coupée : à relancer.
- Vérifier : verrou `respell-unity.lock` resté en place, scène `InitTestScene*` orpheline dans le worktree `anim-corps-37c61e`.
- Le travail non enregistré de `anim-corps` est aussi dans le commit `9913ae6`. Repartir d'une branche à jour avec main.

## 1. Jambes et haut du corps (priorité 1, le défaut le plus cité)
| Retour | Constat ou piste | À faire |
|---|---|---|
| Lourde, arbalète, dague : les jambes ne vont plus avec le haut | Piste, à confirmer en jeu : en courant, jambes de la course et buste du coup sont mélangés (`HeroMotion.cs` 534-547) | Accorder pas, bassin et buste ; pied d'appui du côté du coup ; pas de réception à la fin. À l'arrêt, en courant, en reculant, de côté |
| Dague en rafale : le corps gigote | Chaque coup rejoue toute la charge et tout le retour | Coups enchaînés : gauche-droite continu, buste qui reste engagé, grand geste au premier et au dernier seulement |
| Légère tenue à l'envers en courant | À reproduire en jeu | Lame vers l'avant ou le côté, prise normale |
| Arc : jambes bizarres en chargeant | Lié à la visée figée, voir 2 | Pas de côté et reculs qui suivent la visée |

## 2. Règles de jeu (dev gameplay)
| Retour | Constat dans le code | À faire |
|---|---|---|
| Arc : impossible de tourner en chargeant | La direction du coup semble figée au début (`ActionDirection`), à confirmer | Viser librement pendant la charge, tirer là où l'on vise au lâcher |
| Lourde : casse le sol sous le joueur | Confirmé : `BreakBlocksInArc` ignore l'angle à moins de 0,7 m et ne regarde pas la hauteur | Ne casser que devant, jamais sous les pieds |
| Disque lancé de haut : s'arrête en l'air | Confirmé : planté en fin de portée à la hauteur du lancer | Il retombe et se plante au sol ; au-dessus du vide, il revient (déjà le cas) |
| Pic fendu : la zone traversée ralentit | N'existe pas | Traînée de givre au sol qui ralentit. Départ proposé : 2,5 s, -30 %, pas le lanceur. À régler en jeu |
| Zigzag : peur à la manette | Personne ne l'a essayé à la manette | Essai manette d'abord. Si c'est dur : aide légère vers la visée au réappui |

## 3. Effets : enlever le côté « slop » (priorité 2)
Validés, à ne pas refaire : Tornade, Éclair, Muraille, Vague, Vis-à-vis (son préféré pour l'instant). Muraille : « vraiment très très bien ».
- **Gelé** : le plus net. Reprendre le glaçon de la page des sorts, que le client préfère.
- **Zigzag** : angles et fin à refaire ; propre de près.
- **Boule de feu** : petite passe de finition, elle plaît déjà.
- **Zigzag + carte qui sépare en 3** : effet manquant, à ajouter.
- Méthode : regarder de près image par image, moins de couches, formes dessinées et nettes, une planche avant le moteur.

## 4. Ordre et sessions
1. En parallèle, fichiers séparés : règles (2) ; effets (3) sur planche ; gestes (1) dans Blender.
2. Ensuite, branchement des gestes en jeu, une fois la visée de l'arc faite.
3. Réunion sur une branche à part, une seule série complète de tests, contrôle des images par le chef de projet.
4. Vidéo au client, puis fusion dans main avec son accord.
Vider les longues sessions avant de leur redonner du travail.

## 5. En attente du client
- Couleurs au lobby dans sa version (branche `claude/couleurs-lobby`).
- Envoi sur GitHub des commits locaux.
