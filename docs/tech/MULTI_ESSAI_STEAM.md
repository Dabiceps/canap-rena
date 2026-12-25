# Essayer le jeu en ligne avec deux PC

Il faut deux PC Windows, deux comptes Steam différents et amis entre eux.

## Préparer
1. Copier **le même dossier** `game/Builds/EssaiSteam` sur les deux PC. Deux versions différentes se refusent. (Pour le refaire : menu `CanapRena/Tools/Build IlotTest (Windows)`, dossier `game/Builds/J1_P4`.) Il démarre sur le lobby de combat, sans le menu titre.
2. Ouvrir Steam sur chaque PC, chacun avec son compte, en ligne.
3. Lancer `CanapRena.exe` sur les deux. Steam affichera « Spacewar » : c'est le numéro d'essai de Valve, normal.

## Jouer
1. PC 1 : **F1**, puis **F2** (créer, amis seulement). Le code s'affiche.
2. PC 2 : **F1**, attendre 3 à 6 secondes, puis **F5** quand le nom de l'ami apparaît.
3. PC 2 : **F2** (prêt). PC 1 : **F2** (lancer).
4. Jouer jusqu'au podium. Sur le PC 1, Entrée ou A ramène tout le monde au lobby. Relancer une partie.

## À vérifier
| Essai | Attendu |
|---|---|
| Rejoindre par code : F5 sur le PC 1 copie le code, l'envoyer, le copier sur le PC 2, F4 | on arrive dans le lobby |
| Partie privée (F3) | l'ami ne la voit pas, le code marche |
| Inviter (F4 au lobby), ou « Rejoindre la partie » dans la liste d'amis Steam, avec Respell déjà ouvert sur les deux | on arrive dans le lobby |
| Pseudos, avatars, couleur (F3) | les mêmes sur les deux PC |
| Une manette en plus sur un PC (F6) | deux joueurs sur ce PC |
| Pause d'un côté | les deux s'arrêtent |
| Fermer le jeu de l'hôte en pleine partie | l'autre continue |
| Couper internet du PC 2 en pleine partie | « Connexion perdue » en quelques secondes ; le PC 1 continue |
| Steam fermé, puis F1 | un message, et le jeu local marche |

**Le plus important : le PC 1 et le PC 2 montrent-ils la même partie ?** (mêmes morts, mêmes scores). C'est le seul point que je n'ai pas pu prouver, car il dépend des deux processeurs.

## Si ça ne va pas
Noter ce qui s'affiche et l'heure, puis envoyer le journal de **chaque** PC :
`C:\Users\<nom>\AppData\LocalLow\CanapRena\Canap'Rena\Player.log`

## Limites de cet essai
- Accepter une invitation avec Respell fermé ouvre Spacewar, pas Respell. Réglé le jour où le jeu aura son propre numéro.
- Le panneau F1 est un outil d'essai. Les vrais écrans « En ligne » le remplaceront.
