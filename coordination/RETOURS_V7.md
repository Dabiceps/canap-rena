# Retours de jeu du client, 2026-12-24 (essai des 13 sorts)

Statut : **lancé la nuit du 24**. Le client laisse carte blanche (recherche, agents, méthode), tant que ça reste dans la DA et l'idée du jeu.

## Bugs
- **Anneau du joueur mangé par le sol** (capture, carte désert) : lignes posées à 4 cm au-dessus des pieds, le relief du décor les coupe. `PlayerMarkers.cs`, `UiStyle.RingLift`.
- **Choix à 4 propositions au clavier : la touche 4 ne répond pas.** `MatchHost.ReadDraftInput` ne lit que 1, 2, 3.
- **Parade** : le perso doit **flasher en blanc** pendant qu'il pare.

## Animations
- **Jambes** : « toujours pas fan ».
- **Références à changer : Hades**, pas des gens filmés immobiles. Nos persos frappent en courant.
- **Dague** : « on fait que planter, c'est pas très beau » : revoir la façon d'attaquer.
- **Épée légère** : un peu bizarre, la deuxième main fait n'importe quoi.
- **Lance** : encore bizarre, tenue trop au bout. **La tenir au milieu** (remplace « par le bas du manche » du 23).
- Bien : épée lourde, arc, disque (« vraiment bien »).

## Effets des sorts
- **Boule de feu : vraiment bien, ne pas y toucher.** Éclair toujours bien.
- Tout le reste doit être **plus « waouh »** : « putain c'est beau, ça claque ». Pas slop pour autant.
- **Zigzag** : plus propre, mais moins impressionnant qu'avant.
- **Miroir** : trop transparent, ne fait pas assez glace.
- Règles validées : Glaçon (« laisse comme t'as mis »), Réacteur (« intéressant »), Vague, Traînée, Retour, Vis-à-vis : « pas mal ».

## Roguelite : le gros sujet
« Je fais mon pool de 4 sorts et bye bye. » Il veut la sensation de Binding of Isaac : la prochaine partie doit être **complètement différente, à l'œil aussi**, pas « le même sort avec le truc qui sépare en 3 ». Constat dans le code : une soixantaine de cartes qui modifient une action, mais **les évolutions prévues dans KIT.md §5 n'ont jamais été codées**, et rien ne change la nature d'un sort, d'une arme ou du perso.
