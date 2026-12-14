# Règles de prompt des agents (reprises de Bagarre au PMU, J4)

1. Un agent neuf par jalon : réveiller un agent qui porte plus de 100 000 tokens d'historique coûte trop cher. Le prompt donne le rôle (déjà dans `.claude/agents/`), la tâche, les fichiers à lire et un renvoi vers le jalon, jamais une copie du BRIEF ou du jalon.
2. Chaque agent a un critère d'arrêt vérifiable et une limite de temps ; une fois atteint, il s'arrête et rend son rapport.
3. Lecture ciblée : grep avant Read, jamais de fichier entier au-delà de 200 lignes (offset/limit).
4. Tâches mécaniques (comptage, logs, vérifications, conversions) : sous-agents Haiku ; jamais Opus en sous-agent.
5. Messages entre agents de 5 lignes au plus ; rapport final de 10 lignes au plus : livré, vérifié, reste.
6. Le modèle figure dans chaque définition d'agent ; on ne donne que l'intention et les contraintes, pas la méthode ligne à ligne.
7. Modèles par défaut (le producteur ajuste par tâche) : Opus pour le game designer, le dev, l'animateur et le tech artist ; Sonnet pour le producteur et les autres ; Haiku pour les sous-agents mécaniques.
8. Pas d'échanges d'accusés de réception entre agents.
9. Aucun agent n'est lancé sans brief validé par le producteur ; Opus ou plus de 15 min = feu vert du client demandé par le boss.
10. Bornes de périmètre explicites (Anthropic : Opus élargit la tâche de lui-même et sur-vérifie) : « fais ce qui est demandé, pas plus ». Pas de consigne « vérifie deux fois » ni « lance un sous-agent pour vérifier » ; le critère d'arrêt est un fait vérifiable (fichier créé, test précis vert, compilation).
11. Consigne de délégation dans le brief de tout agent qui peut lancer des sous-agents : « Ne délègue que pour un travail indépendant et gros ; ne délègue pas ce que tu finis en quelques appels ; Haiku pour le mécanique, un seul sous-agent plutôt que plusieurs. »
12. Longueur demandée au livrable : rapport de 10 lignes au plus ; documents écrits : la substance, sans titres de remplissage ni résumés redondants.
13. Effort demandé par le producteur avec le brief (low pour le mécanique et les assets en lot, medium par défaut, high seulement pour du code difficile) ; il se fixe en début de tâche et ne change pas en cours.
14. Un lot = un propriétaire jusqu'au livrable. Pas de chaîne planificateur, exécutant, testeur, relecteur sur la même fonction : chaque passage de relais perd du contexte et coûte une relecture.

## Gabarit de brief (à copier pour chaque lancement d'agent)

Le producteur remplit les champs ; le boss colle le texte tel quel dans l'outil Agent. Viser 10 à 15 lignes. Rien n'est copié du BRIEF ni du jalon : on donne le chemin et la section.

```
Rôle : <agent> (déjà défini dans .claude/agents/). Modèle : <haiku|sonnet|opus>. Effort : <low|medium|high>. Limite : <N> min.
Objectif : <une phrase : le résultat voulu et pourquoi (le « pourquoi » évite les contresens)>.
Lis (et rien d'autre) : <chemin:lignes ou section>, <chemin:lignes> ; grep avant Read, pas de fichier entier au-delà de 200 lignes.
Livrable : <fichier(s) à créer ou modifier, chemins exacts>. Format : <tableau / liste de N éléments / code>.
Périmètre : fais ce qui est demandé, pas plus. Hors périmètre : <ce qu'on ne touche pas : fichiers, refactor, doc, polish>.
Contraintes : <règles de projet qui comptent ici, restées courtes ; sinon renvoi vers COUTS.md §2 pour Unity>.
Arrêt : tu t'arrêtes dès que <critère vérifiable : fichier écrit, test X vert, compile sans erreur>. Si tu bloques ou si tu dépasses la limite : rends ce qui est fait et dis ce qui manque, sans insister.
Sous-agents : <aucun | Haiku seulement pour <tâche mécanique>>. Pas de vérification en double.
Rapport : 10 lignes au plus : livré (chemins), vérifié (comment), reste. Pas de code ni de log collés.
Si on coupe : <ce qu'on sacrifie en premier>.
```

Exemple court (tâche mécanique) :
```
Rôle : qa. Modèle : haiku. Effort : low. Limite : 5 min.
Objectif : savoir si les 12 prefabs de armes ont tous un Rigidbody (un test de fumée sans lancer Unity).
Lis : Assets/Prefabs/Weapons/*.prefab (grep « Rigidbody » seulement).
Livrable : la liste des prefabs sans Rigidbody, dans le rapport. Aucun fichier modifié.
Arrêt : liste complète. Rapport : 5 lignes.
```

15. **Structure du code : Graphify d'abord** (repository_id `Dabiceps/canap-rena`). Pour savoir où X est défini, qui appelle Y, l'impact d'un changement ou les tests liés : `graphify_find`, `query_graph` (skeleton=true), `graphify_callers`, `graphify_impact`, `graphify_tests_for`, puis Read ciblé sur ce qu'ils désignent. Si le `commitSha` du résultat égale le HEAD, on ne revérifie pas par grep. Grep reste pour les chaînes littérales et les fichiers non indexés (assets YAML, docs).

16. **Pas de build pour le client** (demande du client, 2026-12-14). Il teste dans Unity (voir `docs/TESTER.md`). Plus de build dans `game/Builds/`. Un build sert seulement à une capture de contrôle : il se fait dans la copie du scratchpad et il est supprimé juste après. Si la passe n'a pas besoin de capture, on n'en fait pas (tests EditMode seulement).

17. **UI : maquettes avant concept** (demande du client, 2026-12-14). Tout nouvel écran ou élément d'UI (HUD, cartes, vote, lobby, podium, menus) passe d'abord par des maquettes de l'artiste UI (2 ou 3 pistes, images PNG ou page de maquettes), montrées au client. Aucun dev UI ne code un nouveau concept visuel avant que le client ait choisi une piste. Le code UI déjà livré reste provisoire (gris, fonctionnel) jusqu'à ce choix.

18. **Unity ne vole jamais l'écran du client** (demande du client, 2026-12-15). Le client joue sur son écran principal. Unity ne se lance qu'en `-batchmode`, sans `-nographics` (le GPU sert aux captures). Jamais de fenêtre sur l'écran principal, jamais de vol de focus. Si une fenêtre est inévitable, lancer en fond `C:\Users\alexa\AppData\Local\Temp\claude\s\018729565649\scratchpad\move-unity.ps1` (il déplace la fenêtre hors de l'écran principal). Cette règle figure dans tout brief qui touche Unity ; seul le lead dev lance Unity.
