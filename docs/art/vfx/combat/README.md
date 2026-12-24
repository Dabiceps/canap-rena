# Effets de combat

Remplace les cubes, flashs et anneaux provisoires. Tout est dessiné par un seul shader (`Art/Vfx/Combat/Resources/CombatFx.shader`), sans texture ni asset extérieur.

## Les trois familles
| Famille | Aspect | Quand |
|---|---|---|
| Sang | rouge profond, mouillé, gouttes et filets, taches qui sèchent puis s'effacent (26 au plus) | coup reçu, mort |
| Poussière | pâle, molle, basse, couleur du sol foulé | dash, pas, coup lourd, chute |
| Étincelles | fines, chaudes, très courtes | parade, coup, mort |

## Les effets
- **Coup** : un éclat dans le sens du coup. Entaille pour les épées et le disque, piqûre pour la dague et la lance, choc et poussière pour un coup lourd (24 dégâts et plus), éclat court pour flèche et carreau.
- **Mort** : gerbe dans le sens du dernier coup, énergie et anneau au sol à la couleur du joueur, braises, lumière brève. Le corps reste visible dès la première image.
- **Parade** : étincelles et onde en croissant à l'arme. Pas de « garde brisée » : le jeu n'a pas cet événement.
- **Traînées** : elles partent avec les dégâts, jamais à l'appui sur la touche ; largeur et durée propres à chaque arme. Flèche, carreau et disque ont la leur.
- **Dash** : nuage au départ et à l'arrivée, filets d'air entre les deux. **Pas** : petite bouffée selon le sol. **Chute** : éraflure à la couleur du joueur au bord.

## Réglages
- `CombatFx.cs` : les recettes (tailles, durées, couleurs). `WeaponTrails.cs` : une ligne par arme. `FxPool.cs` : les réserves.
- `FeelOptions.Blood` coupe le sang (pas encore de ligne dans le menu). `FeelOptions.ReducedFlashes` retire les éclats blancs de ces effets.

## Images
`<effet>-rue.jpg` et `<effet>-main.jpg` (argile claire), six images par ligne, de gauche à droite. `effets-de-combat.mp4` : toutes les scènes sur la rue, à demi-vitesse, sans son.
Pour les refaire : lancer `CombatFxTests.Film_EveryEffect_FourPlayers` avec `FX_VIDEO=<dossier>` et `FX_MAPS=RUE,MAIN`, puis `planches.sh <dossier> docs/art/vfx/combat`.

## Budget mesuré
Quatre joueurs qui se frappent sans arrêt, une mort toutes les 1,6 s, image 1920x1080, RTX 5060 portable et Ryzen 9 9955HX, tests en lot :
- calcul des effets : 0,18 à 0,26 ms par image en moyenne, 1,6 ms au pire ;
- image complète : 7,6 à 9,2 ms en moyenne avec les effets, 7,7 à 9,6 ms sans les dessiner, donc un coût de dessin noyé dans le bruit ;
- 284 éléments à la fois au plus, pour 736 places ; aucune allocation, même réserve pleine ;
- 2 appels de dessin et 3 lumières sans ombre au plus.

Mesure faite sur une machine puissante : à refaire sur un PC modeste.
