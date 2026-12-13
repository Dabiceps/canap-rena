# Règles de coûts (reprises de Bagarre au PMU)

Tenu par l'optimiseur de coûts. Principe : on traite le goulot d'abord. Ici le goulot est le **temps mur des passes Unity** (compilation 1 à 3 min, tests EditMode 1 à 2 min, PlayMode 3 à 5 min, build 3 à 6 min), puis le contexte relu à chaque appel d'outil.

## 1. Lecture : lire peu, lire ciblé
- Grep avant Read. Read avec `offset`/`limit` (viser 60 à 150 lignes) ; fichier entier seulement s'il fait moins de 200 lignes et qu'on va le modifier.
- Ne relire ni BRIEF.md ni J2.md en entier si déjà lus ; ne jamais lire le GDD en entier : grep du § utile (ex. `§5`, `§14`).
- Ne pas relire un fichier qu'on vient d'écrire ou d'éditer (l'outil signale l'échec).
- Un appel d'outil = relecture du contexte entier. Regrouper les appels indépendants dans un seul message (lectures, greps, envois en parallèle).

## 2. Unity : une passe par étape
- **Regrouper tous les changements** (code, prefabs, SO, scènes) avant de lancer Unity. Cible : 1 compilation + 1 test ciblé par étape, 3 à 4 passes au total pour la passe de 30 min.
- Ne jamais afficher un log Unity entier. Faire `grep -E "error CS|Exception|Failed" log | head -30`, puis `tail -n 40` au besoin. Rediriger le log vers un fichier, lire ensuite l'extrait.
- Tests : `-testFilter` sur la classe ou la méthode touchée. EditMode à chaque étape, **PlayMode une seule fois, à la fin** (build qui compile + 1 PlayMode de fumée).
- Ne pas relancer Unity pour une erreur qu'on peut voir en relisant son diff. Relire le diff d'abord (30 s), Unity ensuite (3 min).
- Pas de build complet avant l'arrêt propre des 30 min, sauf demande explicite du chef de projet.
- Pas de screenshot ni de capture sauf nécessité de validation visuelle ; une seule, en fin d'étape.

## 3. Réutiliser, ne pas réécrire
- Chercher un script, un prefab, un SO ou un outil `tools/` existant avant d'en créer un. Étendre plutôt que remplacer.
- Éditer par Edit ciblé, pas de réécriture de fichier entier pour un changement de quelques lignes.
- Pas de refactor, pas de renommage de masse, pas de nouvelle doc non demandée dans cette passe.
- Pas de recherche web sauf nécessité (API réseau : d'abord les paquets déjà dans `Library/PackageCache` ou la doc locale).

## 4. Communication
- Message entre agents : 1 à 5 lignes, avec le chemin du fichier qui contient le détail. Jamais de copier-coller de code ou de log.
- Rapport intermédiaire (20 min) : 5 lignes (fait / en cours / bloqué / risque / prochaine étape). Rapport final : 5 à 8 lignes.
- Une question à l'optimiseur : 3 lignes (tâche, estimation, ce qui est négociable). Réponse en 5 lignes max.
- Écrire dans STATUS.md une ligne par étape, pas un récit.

## 5. Relancer un agent ou en créer un neuf
- **Relancer (SendMessage)** l'agent qui a déjà le contexte quand la suite touche les mêmes fichiers et que son contexte fait moins d'environ 100 000 tokens : il évite de relire.
- **Agent neuf** seulement si : le contexte de l'ancien est très gros (chaque appel lui coûte cher), la tâche est indépendante et lisible en 2 fichiers, ou on veut une revue à froid. Lui donner chemins + objectif + critère d'arrêt, pas l'historique.
- Ne pas déléguer à un sous-agent ce qu'on fait en 2 appels d'outil : un agent neuf repart de zéro et relit tout.
- Une tâche = un propriétaire ; pas de deux agents sur le même fichier.

## 6. Mesurer avant de lancer (estimation en 1 minute)
Coût ≈ (nb de passes Unity × 3 min) + (nb de fichiers à lire × ~1 appel) + (nb d'agents neufs × relecture du brief, ~10 000 tokens).
- Si la tâche dépasse **10 min de temps mur** ou **2 passes Unity**, consulter l'optimiseur avant.
- Pour chaque tâche, noter : passes Unity prévues, fichiers touchés, ce qu'on coupe si le temps manque.
- Limiter le travail en cours : 1 tâche lourde par expert à la fois, finie avant d'en ouvrir une autre.

## 7. Si le temps manque : ordre de coupe
1. Polish visuel, variantes d'assets, docs annexes.
2. Objets secondaires (flipper, verres en plus), VFX non essentiels.
3. Tests PlayMode étendus (garder la fumée).
4. Jamais coupé : build qui compile, feedback de baffe, chope facilitée, socle multi Steam avec la procédure de test pour le client.

## 8. Par métier, en une ligne
- Dev : un ADR court pour le multi ; choisir la stack qui réutilise le plus de code existant ; batcher compile + tests.
- Artiste : produire en lot via le pipeline `tools/art-pipeline`, un seul export par lot ; placeholders simples d'abord.
- Sound designer : générer les sons en lot par script, un seul import ; pas de musique longue si le temps manque.
- UI/UX : specs courtes (tableaux), un seul UXML/USS par écran, pas de maquette détaillée hors J2.
- Game designer : décider en 10 min, liste classée de 5 éléments maximum, valeurs de tuning chiffrées dans un seul fichier.

## J4 : règles de coût du chef de projet (demande du client : réduire les coûts au maximum)
- **Agents neufs à chaque jalon** : on ne réveille plus les anciens agents, dont l'historique dépasse 200 000 tokens. Un agent neuf lit `BRIEF.md`, le jalon et les fichiers utiles, puis travaille.
- **Le bon modèle pour chaque tâche** :
  - **Opus** seulement pour le code C# difficile (dev, animateur) et les décisions de design (game designer) ;
  - **Sonnet** pour le QA, l'art, le son, le level design et la relecture des prompts ;
  - **Haiku** pour les petites tâches mécaniques (grep, lecture de logs, comptage, vérification de fichiers, conversion d'images).
- **Sous-agents** : chaque agent peut lancer ses propres sous-agents (outil Agent) pour les tâches mécaniques, toujours avec `model: "haiku"`, ou `"sonnet"` si la tâche demande du jugement. Jamais Opus pour un sous-agent. Brief de 10 lignes au maximum, et une réponse de 10 lignes au maximum demandée.
- **Messages** : pas d'accusés de réception ni de « validé », pas de rapport répété. Un message seulement quand l'autre doit agir.
- **Graphify** (si le client l'installe) : se servir de la recherche indexée de Graphify plutôt que de relire des fichiers entiers.
- **Graphify est installé** (le client l'a ajouté le 2026-12-13) : pour chercher dans le code, suivre une dépendance ou mesurer l'impact d'un changement, utilise d'abord les outils Graphify, s'ils te sont disponibles, avant grep ou Read. Attention : dans ce projet le serveur demande encore une autorisation (`/mcp`) ; son gain réel n'est pas mesuré (voir `OUTILS_COUTS.md` B6). Si l'outil n'est pas utilisable, grep ciblé.

## Recherche du 2026-12-13 : règles qui en découlent (détails et sources dans `OUTILS_COUTS.md`)
- **Faire soi-même d'abord** : un sous-agent multiplie les tokens (3 à 10 fois selon Anthropic) et repart à froid. Le boss fait lui-même tout ce qui tient en quelques appels groupés. Un agent neuf est réservé à un travail indépendant et gros (plus de ~15 min ou plus de 10 fichiers) ou à une relecture à froid, une fois par jalon.
- **Pas de sous-agent pour vérifier son propre travail** ni pour « doubler » une vérification : Opus vérifie déjà seul, ces consignes ajoutent du coût sans gain.
- **Parallélisme** : 2 à 3 agents au maximum, fichiers disjoints, jamais « au cas où ». Le parallèle vide le quota plus vite, il ne coûte pas moins par fichier.
- **Découpage** : par lot qui va jusqu'au livrable (code + ses tests EditMode chez le même propriétaire), pas par chaîne de métiers qui se repassent le travail.
- **Session du boss** : `/clear` à chaque jalon (état dans STATUS.md et fichiers de jalon) ; `/compact` seulement à une pause naturelle et jamais après une longue inactivité (le cache est expiré, la requête de résumé coûte plein pot). Choisir modèle et effort en début de session et ne plus y toucher : un changement casse le cache.
- **Rapports et messages** : 10 lignes, chemins de fichiers, pas de code ni de log collés (les résultats des sous-agents s'accumulent dans le contexte du boss).
- **Mesurer** : `/usage` avant et après un agent (attribution par sous-agent, ligne `Prompt cache`) ; lire le rapport en fin de jalon. Un agent qui a coûté plus de 10 % d'une fenêtre est revu : brief trop large, fichiers trop gros, effort trop haut.
- **À valider avec le client** (le producteur ne change rien lui-même) : champs de frontmatter par agent, plafonds `CLAUDE_CODE_MAX_CONCURRENT_SUBAGENTS` et `CLAUDE_CODE_MAX_SUBAGENT_SPAWN_DEPTH`, modèle et effort du boss, connecteurs MCP inutilisés à couper, autorisation de Graphify, hook de filtrage des logs Unity. Voir `OUTILS_COUTS.md` section B et tableau D.
