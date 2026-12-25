# Essayer le jeu en ligne avec deux PC

Il faut deux PC Windows, deux comptes Steam différents et amis entre eux.

## Préparer
1. Copier **le même dossier** `game/Builds/EssaiSteam` sur les deux PC. Deux versions différentes se refusent. (Pour le refaire : menu Unity `CanapRena/Tools/Build du jeu complet (Windows)`.) Il démarre sur le titre.
2. Ouvrir Steam sur chaque PC, chacun avec son compte, en ligne.
3. Lancer `CanapRena.exe` sur les deux. Steam affichera « Spacewar » : c'est le numéro d'essai de Valve, normal.

## Jouer
1. PC 1 : **En ligne**, puis **Créer une partie**. Le code s'affiche en haut.
2. PC 2 : **En ligne**, **Parties de mes amis**, attendre 3 à 6 secondes que le nom de l'ami apparaisse, puis valider.
3. PC 2 : **Prêt** (Entrée ou A). PC 1 : **Lancer** (Entrée ou A).
4. Jouer jusqu'au podium. Sur le PC 1, Entrée ou A ramène tout le monde au lobby en ligne. Relancer une partie.

## À vérifier
| Essai | Attendu |
|---|---|
| Rejoindre par code : envoyer le code du PC 1, puis sur le PC 2 **Rejoindre avec un code** | on arrive dans le lobby |
| Partie privée (à la souris, bouton **Visibilité**) | l'ami ne la voit pas, le code marche |
| Inviter (R ou Y au lobby ; si Steam ne peut pas s'afficher, le code est copié), ou « Rejoindre la partie » dans la liste d'amis Steam, avec Respell déjà ouvert sur les deux | on arrive dans le lobby |
| Pseudos, couleur (gauche / droite), carte (haut / bas, hôte) | les mêmes sur les deux PC |
| Une manette en plus sur un PC : au lobby, **F1** puis **F6**, et F1 pour fermer | deux joueurs sur ce PC |
| Pause d'un côté | les deux s'arrêtent, l'autre lit « Zoé a mis en pause. » |
| Fermer le jeu de l'hôte en pleine partie | l'autre continue |
| Couper internet du PC 2 en pleine partie | « Connexion perdue » en quelques secondes ; le PC 1 continue |
| Steam fermé, puis **En ligne** | « Ouvre Steam pour jouer en ligne. », et le jeu local marche |

**Le plus important : le PC 1 et le PC 2 montrent-ils la même partie ?** (mêmes morts, mêmes scores). C'est le seul point que je n'ai pas pu prouver, car il dépend des deux processeurs.

## Si ça ne va pas
Noter ce qui s'affiche et l'heure, puis envoyer le journal de **chaque** PC :
`C:\Users\<nom>\AppData\LocalLow\CanapRena\Canap'Rena\Player.log`

## Limites de cet essai
- Accepter une invitation avec Respell fermé ouvre Spacewar, pas Respell. Réglé le jour où le jeu aura son propre numéro.
- Le panneau F1 ne sert plus qu'à jouer à plusieurs sur le même PC, en attendant un vrai écran.
