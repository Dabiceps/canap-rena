# DA de l'interface : trois directions, le client choisit

Dernière mise à jour : 2026-12-21. Sources : `docs/art/ui/`. Page privée : https://claude.ai/artifact/PgFTXfhxwf29VTEd4mD94u (slug `b7a3f79c-aa2a-481d-8dcf-07aea23d6702`). Rien n'est codé dans Unity, rien n'est choisi.

Les choix du client sont dans la base de la page : collection `choix`, documents `A`, `B`, `C`, champs `choix` (oui, presque, non) et `note`.

## Les directions
- **A, La lame** (ma recommandation) : ce que tu vises devient une épée, l'acier sort d'une garde à ta couleur.
- **B, L'anneau** : aucun panneau, ce que tu vises est posé au sol dans ton anneau.
- **C, Le sort** : plaques d'encre calmes, ce que tu vises prend feu, gèle ou claque. Au titre, le menu suit l'élément du logo ; ailleurs c'est la foudre, le seul élément qui ne ressemble à la couleur d'aucun joueur.

Communs aux trois : anneau au sol et barre au-dessus du perso, choix en 4 quarts, lobby à 4 places en bas, texte de 24 px minimum en 1080p.

**Logo : « la coupe », choisi par le client.** L'écran titre rejoue l'animation validée (`da-identite.md`) en grand, attend la touche, puis le logo monte à sa place au menu en 0,42 s pendant que la transition de la direction passe. Places dans `LOGO` (`ecrans.js`). `logo-anim.js` est écrit par `node docs/art/ui/src/anim-logo.mjs` à partir de `docs/art/identite/src/` : le relancer si l'animation change.

**Armes** : textes selon `ARMES.md`. Le grimoire est retiré. Le disque n'a pas encore de dessin, donc il n'est pas montré : prévoir sa place, 3 armes proposées parmi 7.

## Pour le dev UI (uGUI, tout dans `game/Assets/_Project/Code/UI/UiStyle.cs`)
Attendre le choix. Mesures et formes exactes : `dessin.js` (formes), `ecrans.js` (positions en 1920 x 1080, origine en haut à gauche), `ui.css` (tailles), `donnees.js` (icônes, couleurs).

Commun :
- Joueurs : Rouge `#D8403A`, Bleu `#2F7FE0`, Jaune `#F2B91E`, Vert `#2FB58A`. Toujours avec le numéro ou le nom : en vue daltonienne, rouge et vert se rapprochent. Encre du contour `#1B1528`, os `#F4EFE6`.
- Éléments : couleurs dans `EL`, jamais utilisées pour dire à qui c'est.
- Rareté : 1 à 3 crans, plus de mot ni d'or. À valider par le game design.
- « Sur quoi ? » : le bouton de l'action choisit l'action directement (L1 pose sur le sort de L1), flèches et croix marchent aussi, triangle reprend la carte. Une place pleine est grisée et marquée « plein ».
- Touches PS, Xbox et clavier selon la manette de chaque joueur, pas une seule famille pour tout l'écran.
- Icônes : tracés SVG de `IC` (cadre 64 x 64). Les exporter en PNG blanc et sombre, ou passer par le paquet Vector Graphics si le lead dev l'accepte.
- `UiStyle` a aujourd'hui une seule police et deux sprites. Il faudra deux graisses, les sprites ci-dessous et les durées.

| | A, La lame | B, L'anneau | C, Le sort |
|---|---|---|---|
| Polices (OFL, TTF à récupérer sur Google Fonts) | Alegreya Sans 900 et 800 | Gabarito 800 et 600 | Dela Gothic One, M PLUS 1 800 |
| Titre, sous-titre, bouton | 104, 56, 46 | 96, 54, 44 | 92, 44, 38 |
| Fond | nuit `#17152A` | voile `#100D1C` sur la map | encre `#1B1528` |
| Visé | acier `#E6EDF4`, ombre `#BFCCDA`, texte `#1B1528` | anneau joueur à liseré blanc | plaque couleur de l'élément, flammes au-dessus |
| Sprites | lame en 3 tranches (garde, corps, pointe non étirée), lame debout pour les cartes, garde teintable | anneau vide, anneau plein teintable, 4 versions de coupures (1 à 4) | plaque en 9 tranches, 6 images de flamme par élément |
| Changement d'écran | la lame coupe l'écran, 0,23 s | l'anneau s'ouvre depuis le bouton, 0,32 s | la magie monte, 0,46 s à 12 images/s |
| Validation | 0,14 s | 0,19 s | 0,19 s |

Garder les transitions hors du temps de jeu, et ne jamais bloquer les quatre joueurs quand un seul valide.

## Vérifié
- 27 captures regardées, plus les transitions et la vue daltonienne (deutéranopie seulement).
- Parcours titre à podium au clavier, et quatre manettes simulées qui choisissent en même temps, dans les trois directions. Aucun texte sous 24 px (hors touches), aucun débordement détecté sur les 9 écrans.
- Après le passage à « la coupe » : ouverture et titre dans les trois directions, armes dans les trois, cartes et planche de C regardés de nouveau ; parcours complet et quatre manettes simulées repassés.

## Pas vérifié
- De vraies manettes, une vraie télé à 3 m, l'enregistrement en ligne d'un choix depuis la page publiée.
- Le rendu dans Unity et son coût, surtout les flammes de C à quatre joueurs.

## Limites des images
Le perso, les armes et la rue viennent du jeu. Les six autres maps sont des images de DA, avec d'anciens persos. Scores, noms et cartes sont des exemples. L'écran de vote n'est pas dessiné : il garde ses 4 cartes au centre et reprendra la carte de la direction choisie.

Refaire les captures : `bash docs/art/ui/src/captures.sh <dossier>`.
