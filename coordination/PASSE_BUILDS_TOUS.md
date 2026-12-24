# Passe du 2026-12-25 : tous les sorts en builds, raretés, gestes, multi

Le client a joué la boule de feu à 14 cartes : « c'est exactement ça que j'imaginais ». Il veut ça partout. **Dernier commit de chaque équipe : 01:00.** Ensuite, assemblage. Ce qui n'est pas fini à 01:00 reste débranché et c'est écrit dans la note de suivi.

## Ce que le client demande
1. Tous les sorts décidés, y compris les 8 qui manquent, transformés par les cartes comme la boule de feu.
2. Trois raretés. À la fin d'un round, **tout le monde a la même rareté** sur ses 3 propositions. Le plus cassé va dans la plus haute. Les cartes se distinguent à l'œil selon la rareté.
3. Des cartes qui jouent avec les raretés (obtenir une carte au-dessus, en effacer une…).
4. Un vrai geste du perso pour chaque sort (« le zigzag : quand il le fait tourner, son perso fait un truc avec sa main »).
5. Animations et effets améliorés là où c'est nécessaire. **Pas de slop, on garde la DA actuelle, on ne dénature rien.**
6. Multi vérifié, avec son interface ; une touche Tab pour voir qui a quelles augmentes.

## Raretés
Le jeu s'appelle Respell : les cartes sont de l'écriture.

| Rang | Nom | Id gardé | Idée |
|---|---|---|---|
| 1 | **Griffonnée** | `RAR_SILVER` | une ligne de plus : simple, franche |
| 2 | **Gravée** | `RAR_GOLD` | change la façon de jouer le sort |
| 3 | **Interdite** | `RAR_PRISMATIC` | casse le jeu |

- Les ids techniques ne changent pas. Les noms, couleurs et bords changent. Pas de doré, jamais une couleur de joueur ; la rareté se lit aussi **à la forme du bord**, pas seulement à la couleur.
- Une rareté est tirée par round, la même pour tous les joueurs, les 3 propositions et les 2 choix. Tirage déterministe (graine du match).
- Chances Griffonnée / Gravée / Interdite : après le round 1 : 65/30/5 ; round 2 : 45/43/12 ; round 3 : 30/48/22 ; ensuite 20/48/32. Au plus tard au 4e choix, une Interdite est sortie dans le match.
- Le premier choix (arme) n'a pas de rareté affichée.
- S'il n'y a pas 3 cartes possibles de cette rareté pour un joueur, on complète avec la rareté juste en dessous, sans le cacher.
- Répartition des 14 cartes : **Griffonnée** Ricochet, Gros calibre, Tête chercheuse, Semis. **Gravée** Fourche, Boomerang, Charge creuse, Avalanche, Laisse, Pluie. **Interdite** Division, Écho, Satellites, Fusion. Les autres cartes gardent leur rang actuel, sauf incohérence évidente (à noter).

### Cartes qui jouent avec les raretés
| Carte | Rang | Effet |
|---|---|---|
| **Brouillon** | Griffonnée | reçois une carte Gravée au hasard |
| **Rature** | Griffonnée | efface une de tes cartes au hasard, reçois deux cartes du même rang |
| **Marché noir** | Gravée | reçois une carte Interdite au hasard, mais perds une de tes Gravées s'il y en a une |
| **Plagiat** | Gravée | copie une carte au hasard du joueur en tête |
| **Réécriture** | Gravée | toutes tes Griffonnées deviennent des Gravées au hasard |
| **Page blanche** | Interdite | efface toutes tes cartes de sort et reçois autant de cartes, chacune un rang au-dessus |
| **Deux plumes** | Interdite | reçois deux Interdites au hasard, sur deux sorts différents si possible |

Règles : jamais l'arme ni un sort effacés ; jamais deux fois la même carte sur le même porteur ; une carte reçue agit vraiment sur son porteur ; une carte-méta n'en donne jamais une autre ; elle n'est pas proposée si elle n'aurait aucun effet. Ce qui est perdu et reçu se voit sur l'écran de choix.

## Les cartes sur les sorts
La règle : **chaque carte agit au moment fort du sort** (tableau du §3 de `docs/design/SORTS_V3.md`), et l'enfant est toujours une vraie copie réduite du sort, avec toutes ses cartes. Exemples : Muraille + Division = le mur s'écroule en 5 petits murs qui tombent à leur tour ; Zigzag + Fourche = trois éclairs que tu conduis ensemble ; Vague + Boomerang = la vague se retire et te ramène les gens ; Tornade + Satellites = des tornades qui tournent autour de toi. Garde-fous de `docs/design/BUILDS.md` inchangés : 40 objets par lancer, 60 dégâts par lancer et par personne.

Interdit : une carte acceptée qui ne fait rien. Si une carte n'a vraiment aucun sens sur un sort, elle n'est pas proposée ; c'est l'exception, à justifier en une ligne.

## Qui fait quoi (personne ne touche les fichiers d'un autre)
| Session | Branche (depuis `main`) | Travail | Fichiers |
|---|---|---|---|
| `gameplay` | `claude/builds-tous` | les 14 cartes sur les 13 sorts existants ; retrouver les 2 ms perdues | `Gameplay/Simulation` existant, `Gameplay/Kit`, `BuildsTests*` |
| `sorts-lot1` | `claude/sorts-lot3` | les 8 sorts manquants : Collet, Gros caillou, Saute de vent, Sosie, Déménagement, Glisse, Retardataire, Roulis (dans cet ordre) | nouveaux fichiers `GameplayWorld.<Sort>.cs`, ajouts minimes au catalogue |
| `map-rue` | `claude/raretes` | tirage par rareté, répartition, 7 cartes-méta | `Gameplay/Round`, `Data/Augmentations`, `Data/Gameplay/ROUND_TUNING*` |
| `anim-corps` | `claude/gestes-sorts` | un geste par sort, pied du disque, finitions des animations | `Presentation/Animation` |
| `vfx-sorts-jeu` | `claude/builds-vue-tous` | l'image des cartes sur les 13 sorts existants | `Presentation/Magie` existant |
| `vfx-impacts` | `claude/sorts-lot3-vue` | l'image des 8 nouveaux sorts, et leurs icônes | nouveaux fichiers `Presentation/Magie/MagicView.<Sort>.cs`, `UI/SpellIcons.cs` |
| `ui` | `claude/ui-raretes` | cartes par rareté, écran Tab, écrans en ligne | `UI`, `Match/Lobby` hors réseau |
| `multi` | `claude/multi-v9` | remise à niveau sur `main`, synchro des builds, essais | réseau, `MatchHost`, `GameplayWorldHost` |

**Contrats d'abord.** `sorts-lot1` écrit dans les 10 premières minutes `coordination/sessions/sorts-lot3.md` (ids, états lisibles, évènements), même avant le code. `gameplay` fait pareil dans `coordination/sessions/builds.md`. `map-rue` dans `coordination/sessions/raretes.md` : comment lire la rareté du round et ce qu'une carte-méta a donné ou effacé. `multi` dans `coordination/sessions/multi.md` : l'interface que les écrans appellent. Les autres lisent ces fichiers dans le worktree de l'équipe.

## Règles pour tous
- Notes de départ : `git switch -c <branche> main` dans ton worktree. Vérifie avant qu'il est propre ; s'il ne l'est pas, enregistre ce qui est à toi sur l'ancienne branche.
- Unity : **deux places**. Verrous `C:/Users/alexa/AppData/Local/Temp/respell-unity.lock` et `respell-unity-2.lock` (mkdir / rmdir). La deuxième seulement s'il reste plus de 5 Go de mémoire libre. Verrou mort : plus de 15 min sans Unity en batch. `-batchmode -mute`, jamais `-nographics`, jamais de fenêtre, jamais le projet ouvert du client. N'arrête que l'Unity que tu as lancé.
- Regroupe tes essais : tests filtrés seulement, 3 lancements d'un même test au plus. La série complète se fait à l'assemblage.
- La simulation reste déterministe et sans Unity : le multi en dépend.
- Pas de push, pas de fusion dans `main`, pas de téléchargement, pas d'image tierce, aucune donnée du client dans les fichiers.
- Commits courts et fréquents. À la fin : message de compte rendu de 15 lignes au plus (fait, pas fait, tests, à vérifier).
