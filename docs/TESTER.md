# Tester Canap'Rena dans Unity

1. Ouvre Unity Hub, puis le projet `arene-canape/game` (Unity 6000.3.11f1).
   Si Unity est déjà ouvert : reviens dessus, il recompile tout seul les derniers changements (attends la fin de la barre de chargement ; les 8 sons s'importent à ce moment).
2. Dans la fenêtre Project, ouvre la scène `Assets/_Project/Scenes/Dev/IlotTest.unity`.
3. Branche 1 à 3 manettes si tu veux jouer à plusieurs (4 joueurs max, clavier compris).
4. Appuie sur **Play** (▶ en haut). Clique une fois dans la vue Game pour qu'elle reçoive le clavier.

## Lobby (avant le match)
- **Rejoindre** : Entrée au clavier, bouton Sud (A / ✕) à la manette. Chacun prend une couleur.
- **Lancer** : Entrée ou Start d'un joueur déjà rejoint (2 joueurs minimum).
- **Quitter** : Échap au clavier, bouton Est (B / ○) à la manette.

## Touches en match

| Action | Clavier + souris | Manette |
|---|---|---|
| Bouger | ZQSD ou flèches | stick gauche |
| Viser | souris | stick droit |
| Frapper (épée) | J ou clic gauche | X (Xbox) / ▢ (PS) |
| Sort | K ou clic droit | B / ○, ou RB |
| Dash | Espace | A / ✕, ou LB |
| Choisir une carte (tirage) | 1, 2 ou 3 | stick gauche ou croix gauche/droite pour viser, A / ✕ pour valider |
| Rejouer (fin de match) | Entrée | A / ✕ |

Sans choix à la fin du temps du tirage, la carte est choisie automatiquement.

## Déroulé d'un match
Compte à rebours, puis le round. Au bout de 50 s, c'est la mort subite : l'arène rétrécit par anneaux. Ensuite, chaque joueur tire 3 cartes d'augmentation (nom et effet écrits dessus) et en garde une. Le premier à 5 rounds gagne.

## Couronne, vote, raretés (J2 passe 1)
- **Couronne** : 3 victoires d'affilée (à partir du round 3) ; une couronne s'affiche sur le porteur. En partie à 2 c'est long : lance avec la graine de démo pour accélérer.
- **Vote** : les joueurs votent pour 1 carte parmi 4 (manette : gauche/droite + Sud ; clavier : 1 à 4) ; la carte gagnante s'applique au porteur.
- **Reroll** : Nord (Y / △) à la manette ou R au clavier, pendant le tirage ; 1 par partie, +1 de prime.
- **Cadres de rareté** : argent, or, prismatique (animé) sur les cartes ; round 6 = round prismatique. Une offre fait 3 cartes, 4 avec un bonus.
- **Podium** : à la fin du match, classement des joueurs avec leurs scores.

## Règles client et game feel (J2 passe 2)
À regarder dans cet ordre, en Play sur `IlotTest` (les réglages sont dans `Assets/_Project/Resources/FeelTuning.asset`, modifiables en direct dans l'inspecteur) :
1. **Hit-stop local** : frappe un adversaire. Les deux joueurs touchés se figent une fraction de seconde (30 à 80 ms, plus long avec les dégâts), pose et effets compris ; les autres joueurs, les projectiles et le décompte continuent. Pas de ralenti global. Si le rattrapage après l'arrêt te paraît saccadé : `hitStopCatchUp`.
2. **Tremblement de caméra** : les gros coups (dégâts à partir de 6) secouent la caméra, plus fort avec les dégâts, jamais au-delà de `shakeMax`. Pour le couper : décoche `shakeEnabled` dans `FeelTuning`, ou lance un build/QA avec `-noshake`. En Play dans l'éditeur, passe par `shakeEnabled`.
3. **Transparence** : place-toi derrière un mur ou une couverture vu de la caméra : le bloc devient translucide (`occluderAlpha`, fondu `occluderFadeSeconds`) puis redevient opaque quand tu en sors. Les sols et rampes ne changent jamais. Si un bloc reste opaque ou devient tout noir, dis-le moi : c'est le matériau `Resources/GhostBlock.mat`.
4. **Tirage : mêmes raretés pour tous** : à chaque round, regarde les cadres de rareté (argent, or, prismatique) des cartes de deux joueurs : ils sont identiques emplacement par emplacement ; seules les augmentations diffèrent. Une offre normale fait **3 cartes**.
5. **Bonus au hasard** : le premier éliminé du round, et le joueur qui fait la prime (il a éliminé le porteur de la couronne), tirent chacun un bonus au hasard à l'ouverture du tirage, annoncé par une bannière : « Bonus : 4e carte ! » (une 4e carte dans la ligne), « Bonus : relance offerte ! » (le compteur de relances monte, mais pour ce round seulement), « Bonus : rareté en plus ! » (une carte monte d'une rareté). Les poids (1/1/1) sont dans `RoundTuning`. Joue plusieurs matchs pour voir les trois.
6. **Gel pendant un dash** : si un joueur gelé est en plein dash, le dash s'arrête net (et son invulnérabilité aussi). À revoir en playtest.
7. **Provisoire, à confirmer** : la prime garde sa relance permanente en plus du bonus au hasard ; le repli de rareté (rareté vide) reste propre à chaque joueur.

## Sons
Placeholders (frappe, touche, dash, sort, mort, explosion, décompte, carte choisie), volume modéré. Ils ne sont là que pour juger le ressenti des coups, pas la musique ni le mixage final.

## Ce qui est utile à me remonter
- Le feel : vitesse, poids des coups, dash, lisibilité des effets et des cartes.
- Les augmentations qui te paraissent nulles ou trop fortes.
- Tout ce qui bug (lobby, manette au tirage), avec ce que tu faisais à ce moment-là.

Arrête le jeu avec Play une deuxième fois. Le score repart à zéro à chaque Play.
