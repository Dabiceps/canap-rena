# DA de l'interface : La lame, choisie par le client

Dernière mise à jour : 2026-12-22. Sources : `docs/art/ui/`. Page privée : https://claude.ai/artifact/PgFTXfhxwf29VTEd4mD94u (slug `b7a3f79c-aa2a-481d-8dcf-07aea23d6702`). **Choix du client, 2026-12-22 : A, La lame.** Rien n'est encore codé dans Unity.

Les choix du client sont dans la base de la page : collection `choix`, documents `D` et `A`, champs `choix` (oui, presque, non) et `note`.

## Les directions
Retour du client, 2026-12-22 : L'anneau et Le sort refusés (« à chier »), trop de choses en combat, le perso pas beau de près, l'épée « pourquoi pas » mais il y aura beaucoup d'armes ; le podium de La lame lui plaît. Il demande une autre proposition.
- **D, La coupe** (non retenue, reste dans la page pour mémoire) : ce qui est visé est tranché comme le logo, haut os `#F4EFE6`, bas couleur du joueur, à la pente de la coupe du logo (`PENTE` = 0,0585). Aucune forme d'arme. Les persos ne sont montrés qu'en silhouette tranchée (lobby, podium). Code : `coupe.js`, CSS `[data-d=D]`, police Archivo (900 large penchée, 600 pour lire).
- **A, La lame : choisie.** Ce que tu vises devient une épée, l'acier sort d'une garde à ta couleur. Sans le gros perso au titre ; le podium est celui qui a plu.
- B et C : retirées du code (encore dans l'historique git, commit `1130e4c`).

**Combat, commun** : barre de PV au-dessus du perso et 4 crans de recharge (dans l'ordre L2, L1, R1, R2), un chrono en haut. Plus d'icônes de sorts autour des persos, plus de score permanent. L'icône d'un sort ne sort que 0,6 s, avec ses secondes, quand on l'appuie pendant sa recharge. **Ça contredit `KIT.md` (« le HUD montre les 4 sorts sous chaque joueur ») : à valider par le game designer.**

Communs : anneau au sol (celui du jeu) et barre au-dessus du perso, choix en 4 quarts, texte de 24 px minimum en 1080p.

**Logo : « la coupe », choisi par le client.** L'écran titre rejoue l'animation validée (`da-identite.md`) en grand, attend la touche, puis le logo monte à sa place au menu en 0,42 s pendant que la transition de la direction passe. Places dans `LOGO` (`ecrans.js`). `logo-anim.js` est écrit par `node docs/art/ui/src/anim-logo.mjs` à partir de `docs/art/identite/src/` : le relancer si l'animation change.

**Armes** : textes selon `ARMES.md`. Le grimoire est retiré. Le disque n'a pas encore de dessin, donc il n'est pas montré : prévoir sa place, 3 armes proposées parmi 7.

## Remplacer l'image de map à droite des menus (2026-12-22, en attente du choix du client)
Le client ne veut plus de la map en faux sur le côté des menus. Trois propositions, sans rien changer à La lame, au logo, à Alegreya Sans ni à la nuit. Captures et planches dans `docs/art/ui/fonds/`, code dans `docs/art/ui/fonds.js` (`index.html?d=A&f=fil|ratelier|sol`).
- **Le fil** (aucune image) : une ligne fine os à la pente de la coupe du logo traverse l'écran, le titre est posé dessus et les choix sont dessous. Le lobby, ce sont les 4 noms en très grand. Dans les réglages, la valeur de la ligne choisie (ou la carte sur « Lancer ») s'affiche en très grand à droite. Pour uGUI : une Image de 3 px tournée, et du texte.
- **Le râtelier** : 4 lames pendues à une barre, une par manette. Une lame vide est en contour gris, une lame branchée en acier sombre, et une lame prête en acier clair avec une garde à la couleur du joueur. Au titre, le râtelier montre les manettes branchées. Au lobby, il remplit le milieu. Dans les réglages, il montre qui joue. Pour uGUI : 3 sprites (garde, lame, pointe), teintés.
- **Le sol** : le sol vide de l'arène en traits fins qui s'effacent sur les bords, avec les anneaux des joueurs posés dessus (pointillés quand la place est libre). Au lobby et dans les réglages, de petites silhouettes à la couleur du joueur. Pour uGUI : un sprite de grille avec un dégradé alpha, des anneaux, et des silhouettes `img/s-*.webp`. Les silhouettes actuelles tiennent une épée : il faudra des poses sans arme.
Options et pause suivent la même idée : le fil sous le titre, le râtelier à droite, ou le sol à droite.

## Pour le dev UI (uGUI, tout dans `game/Assets/_Project/Code/UI/UiStyle.cs`)
Suivre A, La lame (colonne A du tableau). Le HUD de combat attend l'accord du game designer (voir plus haut). Mesures et formes exactes : `dessin.js` (formes), `ecrans.js` (positions en 1920 x 1080, origine en haut à gauche), `ui.css` (tailles), `donnees.js` (icônes, couleurs).

Commun :
- Joueurs : Rouge `#D8403A`, Bleu `#2F7FE0`, Jaune `#F2B91E`, Vert `#2FB58A`. Toujours avec le numéro ou le nom : en vue daltonienne, rouge et vert se rapprochent. Encre du contour `#1B1528`, os `#F4EFE6`.
- Éléments : couleurs dans `EL`, jamais utilisées pour dire à qui c'est.
- Rareté : 1 à 3 crans, plus de mot ni d'or. À valider par le game design.
- « Sur quoi ? » : le bouton de l'action choisit l'action directement (L1 pose sur le sort de L1), flèches et croix marchent aussi, triangle reprend la carte. Une place pleine est grisée et marquée « plein ».
- Touches PS, Xbox et clavier selon la manette de chaque joueur, pas une seule famille pour tout l'écran.
- Icônes : tracés SVG de `IC` (cadre 64 x 64). Les exporter en PNG blanc et sombre, ou passer par le paquet Vector Graphics si le lead dev l'accepte.
- `UiStyle` a aujourd'hui une seule police et deux sprites. Il faudra deux graisses, les sprites ci-dessous et les durées.

| | D, La coupe | A, La lame |
|---|---|---|
| Polices (OFL, TTF à récupérer sur Google Fonts) | Archivo variable : 900 largeur 125 italique, 600 normal | Alegreya Sans 900 et 800 |
| Titre, sous-titre, bouton | 96, 52, 44 | 104, 56, 46 |
| Fond | nuit `#16122A`, fil de la couleur du logo le long de la coupe | nuit `#17152A` |
| Visé | le texte se coupe en deux : haut `#F4EFE6`, bas couleur du joueur, moitiés écartées de 6 px ; cartes : plaque penchée coupée pareil | acier `#E6EDF4`, ombre `#BFCCDA`, texte `#1B1528` |
| Sprites | aucun : plaques penchées en polygones (masques ou image 9 tranches), silhouettes des héros (`img/s-*.webp`) | lame en 3 tranches, lame debout pour les cartes, garde teintable |
| Changement d'écran | un fil blanc tranche l'écran, puis les deux moitiés de l'ancien écran s'écartent, 0,42 s | la lame coupe l'écran, 0,23 s |
| Validation | les moitiés s'écartent puis se recalent, 0,18 s | 0,14 s |

Garder les transitions hors du temps de jeu, et ne jamais bloquer les quatre joueurs quand un seul valide.

## Vérifié
- 2026-12-22 : les 9 écrans de La coupe et le titre et le combat de La lame regardés en capture. Parcours titre à podium au clavier et quatre manettes simulées dans les deux directions : passent. Aucun texte sous 24 px hors touches, aucun débordement après correction de « Lancer ».

## Pas vérifié
- De vraies manettes, une vraie télé à 3 m, l'enregistrement en ligne d'un choix depuis la page publiée.
- Le rendu dans Unity et son coût. Les silhouettes tranchées demandent un masque ou un shader de découpe.

## Limites des images
Le perso, les armes et la rue viennent du jeu. Les six autres maps sont des images de DA, avec d'anciens persos. Scores, noms et cartes sont des exemples. L'écran de vote n'est pas dessiné : il garde ses 4 cartes au centre et reprendra la carte de la direction choisie.

Refaire les captures : `bash docs/art/ui/src/captures.sh <dossier>`.
