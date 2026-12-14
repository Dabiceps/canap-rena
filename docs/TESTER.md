# Tester Canap'Rena dans Unity

1. Ouvre Unity Hub, puis le projet `arene-canape/game` (Unity 6000.3.11f1).
   Si Unity est déjà ouvert : reviens dessus, il recompile tout seul les derniers changements (attends la fin de la barre de chargement).
2. Dans la fenêtre Project, ouvre la scène `Assets/_Project/Scenes/Dev/IlotTest.unity`.
3. Branche une manette si tu veux jouer à 2.
4. Appuie sur **Play** (▶ en haut). Clique une fois dans la vue Game pour qu'elle reçoive le clavier.

## Touches

| Action | Joueur 1 (clavier + souris) | Joueur 2 (première manette) |
|---|---|---|
| Bouger | ZQSD ou flèches | stick gauche |
| Viser | souris | stick droit |
| Frapper (épée) | J ou clic gauche | X (Xbox) / ▢ (PS) |
| Sort | K ou clic droit | B / ○, ou RB |
| Dash | Espace | A / ✕, ou LB |
| Choisir une carte (tirage) | 1, 2 ou 3 | choix automatique pour l'instant |
| Rejouer (fin de match) | Entrée | A / ✕ |

## Déroulé d'un match
Compte à rebours, puis le round. Au bout de 50 s, c'est la mort subite : l'arène rétrécit par anneaux. Ensuite, chaque joueur tire 3 cartes d'augmentation et en garde une. Le premier à 5 rounds gagne.

## Ce qui est utile à me remonter
- Le feel : vitesse, poids des coups, dash, lisibilité des effets.
- Les augmentations qui te paraissent nulles ou trop fortes.
- Tout ce qui bug, avec ce que tu faisais à ce moment-là.

Arrête le jeu avec Play une deuxième fois. Le score repart à zéro à chaque Play.
