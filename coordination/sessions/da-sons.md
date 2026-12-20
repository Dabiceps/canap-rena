# Conversation DA : bruitages

Responsable : conversation « DA : les sons ». Dernière mise à jour : 2026-12-20.

## État
**En pause à la demande du client : on reprend les sons avec le skill `sfx-designer` quand les effets visuels (VFX) seront faits.** Tour 3 livré : 3 prises simples et douces des 6 mêmes sons. Aucune prise choisie. Pas de musique (le client la veut plus tard).

| Prise | Contenu |
|---|---|
| `S` Souffle | presque rien que de l'air ; le dash est un simple whoosh |
| `P` Plein | le même naturel avec du corps : vrai impact, tissu, pierre |
| `F` Féerique (avis DA : celle-ci) | l'air de Souffle avec un halo doux de deux ou trois notes fixes (la, mi, si) |
| `L` Lame nue | préférée du tour 1, gardée pour comparer |

- Page d'écoute : https://claude.ai/artifact/UhxSQnC4adMweWEACvxfrC ; collection `choix` (`choix` = `y` ou `n`, `note`) ; slug `e05ea8d9-3b6b-468c-b326-ac60c23b9705`.
- Ids : `S`, `P`, `F` pour une prise, puis `S-epee`, `-touche`, `-sort`, `-explosion`, `-dash`, `-mort`. Le client peut mélanger les prises son par son.
- Fichiers : `docs/audio/da/sons/` (MP3), `SOURCES.md` (auteur et licence par son, tout en CC0 ou synthèse), `mesures.json`.
- Tout refaire, WAV compris : `python -P docs/audio/da/src/gen.py <dossier de travail>` (skill `sfx-designer` nécessaire). Le script remet aussi les formes d'onde dans la page.

## Décisions du client
- Tour 1 : Lame nue est la préférée, mais trop brute, il lui manque la fantasy animée et la magie. La bête et Le ravalé sont refusés comme style du jeu : **la DA sonore doit être globale, pas un thème**. La bête irait pour un sort d'invocation (commit `e95a917`).
- Tour 2 : L'acier chante, Le grand trait et L'éther sont refusés (commit `03440a8`) : **pas agréables à l'oreille**, trop aigus ou trop graves par moments, trop modifiés.
- **Le dash doit être juste un bruit d'air, un whoosh.**
- **Référence d'agrément : Hades 1 et 2.** On s'en inspire, on n'en reprend aucun son.
- Tour 3 (commit `e597bdc`) : **le dash est « pas mal »**, prise non précisée. **Les explosions sont à refaire** : elles sonnent comme des bombes réalistes, il veut des explosions de sorts, de feu et de magie. Pas maintenant.
- Pas de musique pour l'instant.

## Règles tirées des retours
1. Un geste = un vrai son, deux ou trois couches au plus.
2. Aucune hauteur qui glisse, aucune distorsion, 3 demi-tons de réglage au plus.
3. Un whoosh monte, passe et s'éteint : garder la montée d'air (70 à 100 ms), ne pas la couper.
4. La magie est derrière : notes fixes et accordées entre elles, donc jamais fausses quand 4 joueurs jouent ensemble.

## Recherche
- **Hades** : aucune source trouvée sur la fabrication du dash, des coups ou des sorts. Darren Korb fait les sons lui-même, joue beaucoup pour régler l'équilibre, et met en avant le son le plus important du moment. [The Sound of Hades](https://gameplay.co/hades-game-music-sound-design-darren-korb-supergiant-games/)
- **Diablo IV** : vrais enregistrements (bâtons enflammés agités devant les micros pour un sort de feu), jamais deux fois le même son à l'identique, nombre de sons simultanés limité à cause de la vue iso. [Blizzard](https://news.blizzard.com/en-gb/article/23731236/diablo-iv-quarterly-updateoctober-2021)
- **Baldur's Gate 3** : actions puissantes mais subtiles, sans trop en faire. [Larian](https://www.asoundeffect.com/baldurs-gate-3-game-sound-design/)
- **Gêne à l'écoute** : des études pointent l'acuité (aigus perçants), et pour certaines la rugosité. Lu seulement dans des résumés de recherche.

## Contrôles
**Personne n'a écouté ces sons avant le client** : ils sont réglés par la mesure (volume, durée, attaque, spectre).
- `src/confort.py` mesure une acuité et une rugosité approchées. **Elle ne prédit pas le goût du client** : Lame nue, sa préférée, y est la plus rugueuse des quatre versions des tours 1 et 2. Elle sert de garde-fou, pas de note.
- Même volume perçu pour un même son dans toutes les versions. Mêlée : les mêmes 46 sons en 8 s, hauteur ±5 % comme dans le GDD §8.5.

Points faibles connus : Souffle et Féerique partagent les mêmes sources, la différence est le halo ; explosion et mort restent proches ; dans Plein, l'épée et le coup qui touche ont une forme proche ; le sort de Féerique perd un peu de volume en mono.

## Ce qui changera
- **Magie choisie** : une couche par élément (feu, glace, foudre) par-dessus le sort, l'explosion et le dash.
- **Armes choisies** : l'épée et le coup qui touche prennent le poids et la matière de chaque arme.

## Reste
1. Attendre les VFX. Ne rien refaire avant.
2. Refaire les explosions, et revoir le lancement du sort, en explosions de magie calées sur l'image de chaque VFX : le feu ou l'élément devant, pas le souffle de bombe ni les gravats.
3. Pousser les autres sons : 3 à 4 variantes par son, couches par élément et par arme, sons de map et d'interface.
4. Brancher dans Unity à la place des sons provisoires de `docs/audio/SONS_J1.md`.

Note licence : les dossiers `owner-*` du skill `sfx-designer` ne sont pas en CC0, donc pas utilisés.
