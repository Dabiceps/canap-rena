# Passe v10 (2026-12-25, à partir de 11 h) : qui fait quoi

À lire avant : `coordination/PLAN_RETOURS_V9.md` (retours et décisions du client) et la note de ta session dans `coordination/sessions/`. Base : `main`.

| Équipe | Branche à créer depuis `main` | Travail |
|---|---|---|
| gameplay | `claude/regles-v10` | Un seul choix par round ; Interdits plus rares, jamais deux de suite ; variété du tirage (cartes et sorts pas encore vus d'abord, sur toute la partie) ; Vague ; Roulis contre un mur ; disque et Gros caillou |
| sorts-lot1 | `claude/cartes-partout` | Toutes les cartes agissent sur tous les sorts ; vraies petites copies pour Retour, Poudre, Réacteur, Glaçon, Vis-à-vis |
| vfx-sorts-jeu | `claude/combos-planche` | Planche des combos entre sorts, à montrer au client **avant** de coder la règle |
| vfx-impacts | `claude/perfs-v10` | Mesurer puis alléger une partie à 4 avec builds chargés |
| da-sons | `claude/sons-logo` | Sons du feu, de la glace et de la foudre au logo |
| multi | `claude/multi-ecrans` (à remettre sur `main`) | Message « Ouvre Steam », tests de synchro restants |
| da-magie | documents seulement | Liste de nouveaux sorts et de nouvelles familles, à valider par le client |

## Précisions
**Un choix par round.** Le premier choix servait les sorts déjà possédés : garder cette chance sans l'imposer. Reprendre Deux plumes, la garantie du 4e choix et `Net/Play/MatchFactory`. Mesurer combien de cartes a un joueur en fin de partie et si un build marquant arrive encore ; le noter, sans ajouter de second choix en douce.
**Raretés.** Départ : environ 1 round Interdit sur 6 au plus haut, jamais deux de suite, au moins un par partie longue.
**Vague.** 5 dégâts, appliqués dans le code : trouver pourquoi le client n'en a pas vu, puis proposer un chiffre comparé aux autres sorts.
**Combos.** Règle retenue : un sort qui reste en jeu prend l'élément de ce qui le touche, **seulement entre les sorts d'un même joueur**. Il garde sa forme et change de matière.
**Disque.** Le Gros caillou l'arrête ou le renvoie, comme le Miroir.

## Règles communes
- Ne pas dénaturer : la DA, la boule de feu, Roulis, Gros caillou, Réacteur, Saute de vent et les animations plaisent au client.
- Unity seulement dans ton dossier, `-batchmode -mute`, jamais `-nographics`, jamais de fenêtre. Deux places : `C:/Users/alexa/AppData/Local/Temp/respell-unity.lock`, puis `respell-unity-2.lock` si plus de 5 Go de mémoire sont libres (`mkdir` pour prendre, `rmdir` pour rendre).
- Tests ciblés sur ce que tu changes ; après un échec, relancer seulement ce qui a échoué ; 3 lancements au plus par test. La série complète se fait à l'assemblage.
- Avant de dire « fini » : ça compile, et tu as regardé tes images. Rien de coupé en deux entre équipes : si tu ajoutes un nom public, vérifier qu'il n'existe pas déjà.
- Enregistrer sur ta branche, ne rien pousser, ne rien fusionner. Ne pas toucher au projet Unity de `main`, que le client a ouvert.
- Aucun téléchargement ni installation. Rien qui imite un jeu existant.
- Finir par un compte rendu de 10 lignes au plus : fait, vérifié comment, pas vérifié.
- Limite de la semaine à 68 % : pas de sous-agents, pas de relecture générale du projet.

## Fin de passe (demande du client, 2026-12-25)
« Quand tu auras fini, moi je serai plus là, est-ce que tu peux éteindre mon PC ? » : une fois tout enregistré, réuni à part et testé, bilan envoyé, plus aucun Unity de test ni session au travail, éteindre le PC sans forcer la fermeture des programmes.

## État à l'extinction, 2026-12-25

- Tout est réuni et testé sur `claude/assemblage-v10`, tête `b5ec11a`. Pas dans `main` : attendre l'accord du client.
- Série complète lancée une fois. EditMode : 1016 sur 1054, 36 échecs corrigés et repassés. PlayMode : 135 sur 161, 3 échecs corrigés et repassés, 23 tests à la demande. La série n'a pas été relancée en entier après les corrections.
- Corrigé pendant l'assemblage : la mémoire du tirage voyage en ligne (`RoundController._seen`), geste de Déménagement porté dès la fissure.
- À demander au client : mettre la v10 dans sa version ; l'aspect des combos ; quels nouveaux sorts coder (`docs/design/SORTS_V4.md`).
- Jamais vérifié : manette, écoute des sons du logo, Steam sur deux PC.
