# Pitch du client (2026-12-13)

Source de vérité pour le game designer. Reformulé à partir du pitch oral du client ; les questions qu'il pose sont à trancher dans le GDD (avec une recommandation), pas ici.

## Le jeu en une phrase
Un roguelite PvP de canapé, de 1 à 4 joueurs à la manette : on enchaîne des rounds courts, entre chaque round on choisit une augmentation, et les builds deviennent de plus en plus fous et spectaculaires.

## Ce que veut le client
- **Vue** : isométrique un peu top-down, le terrain vu de biais comme un diorama, à la *Captain Toad: Treasure Tracker*.
- **Genre** : roguelite PvP multijoueur, party game casu et chill. Références : *Bopl Battle* (référence principale pour l'esprit), *Archero* et les jeux mobiles d'arène où l'on tape les autres joueurs, le mode **Arena de LoL** pour les augmentations. Un jeu d'Ankama pas encore sorti ressemble à l'idée (nom non connu).
- **Boucle** : round → proposition d'augmentations → choix → round → augmentations → choix… Ça s'enchaîne.
- **Flow** : UI minimaliste, presque pas de chargement, très peu de temps sur le scoreboard. On est sur le canapé, manette en main, c'est chill : « tac tac tac, on joue ».
- **Essence du jeu** : un gameplay facile à prendre en main ; des augmentations et des sorts **visuels**, **jolis à voir**, qui **se combotent bien** et font de **beaux effets** (lumière, particules, juice).
- **Anti-snowball fun** : quand un joueur gagne trop d'affilée, les autres choisissent entre lui **retirer une augmentation** de son build ou lui **imposer une augmentation / un malus**.
- **Player controller** propre : c'est la base de tout.
- **DA** : à choisir, plutôt **minimaliste**. Le client enverra plus tard des vidéos (TikTok, screens) sur comment donner du juice aux VFX (sorts, coups d'épée) : c'est la DA recherchée.

## Questions ouvertes du client (le GDD doit y répondre avec une recommandation)
1. **Tech de la map** : voxel (map modulable, destruction, augmentations qui créent ou détruisent du terrain) **ou** tilemap de cubes / d'hexagones à la Captain Toad ?
2. **Caméra** : fixe ou rotative ? Peut-on changer d'angle de vue ?
3. **Événements aléatoires** pendant les rounds : oui / non, lesquels ?
4. Plus largement : quelle tech (moteur) ? Par défaut Unity 6 (déjà installé et maîtrisé par l'équipe sur le projet précédent).
