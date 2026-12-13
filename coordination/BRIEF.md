# Brief commun de l'équipe : Arène Canapé (titre de travail)

À lire par chaque membre de l'équipe avant de commencer (grep ou offset/limit si tu l'as déjà lu). Le pitch du client est dans `docs/design/PITCH.md` ; la référence de design sera `GDD.md` à la racine, dès que le game designer l'aura écrit.

## Le jeu
Roguelite PvP de canapé, 1 à 4 joueurs à la manette, vue iso 3/4 en diorama (à la *Captain Toad*). Rounds courts, une augmentation à choisir entre chaque round, des builds qui se combotent et des sorts très visuels. Esprit *Bopl Battle* et Arena de LoL : casu, chill, ça s'enchaîne sans temps mort. **Le juice des sorts et des coups est le cœur de la DA.**

## L'équipe
Les définitions d'agents sont dans `.claude/agents/` (rôle, modèle, dossiers). Résumé :

| Rôle | Fait | Ne fait jamais |
|---|---|---|
| **Chef de projet** (« boss », agent principal) | Parle au client, fixe les intentions, tranche, valide les jalons, demande le feu vert du client pour l'Opus et les tâches longues | Lancer un agent sans passer par le producteur ; produire du code ou des assets |
| **Producteur / optimiseur de coûts** (Sonnet) | Sous-chef de projet : transforme les intentions du boss en plan de production et en briefs d'agents au moindre coût (modèle, effort, fichiers, arrêt) ; tient COUTS.md, PROMPTS.md, OUTILS_COUTS.md ; reçoit les rapports | Produire du code, des assets ou du design ; installer quoi que ce soit |
| **Game designer** (Opus) | GDD, règles, boucle de round, augmentations et sorts, équilibrage, anti-snowball, tuning | Coder, dessiner |
| **Lead dev** (Opus) | Architecture, modules et assemblies, contrats (INTEGRATION.md), intégration, **seul à lancer Unity**, tests et builds | Coder les features des autres |
| **Dev gameplay** (Opus) | Player controller, combat, augmentations en données, blocs et destruction, caméra, boucle de round, Couronne | Lancer Unity, toucher à la présentation |
| **Dev UI** (Sonnet) | Code UI Toolkit : lobby, choix d'augmentations à 4, vote, HUD, Réglages, navigation multi-manettes | Modifier les UXML/USS, lancer Unity |
| **Dev multi** (Opus) | Multi local (appairage des manettes), puis en ligne (Remote Play Together, puis netcode) | Lancer Unity |
| **Dev outils** (Sonnet) | Éditeur de maps, validateur d'augmentations, import des données, scripts de build, capture QA | Lancer Unity |
| **Dev IA** (Sonnet, à partir du J3) | Bots simples pour le solo et les parties automatiques du QA | Lancer Unity |
| **Dev reviewer** (Sonnet) | Relit chaque diff avant intégration, remarques dans docs/tech/REVIEWS.md | Corriger le code lui-même |
| **Dev optimisation** (Sonnet) | Mesure et optimise les perfs (CPU, GPU, mémoire, allocations), pooling, Burst, budgets dans docs/tech/PERF.md | Casser la modularité ; toucher au code d'un autre sans ticket du producteur |
| **Dev VFX** (Sonnet) | Implémente les VFX en jeu : branchement aux événements, pooling, couleur du joueur, lumières, hit-stop et shake côté effets | Faire les effets eux-mêmes (artiste VFX) ou les shaders (tech artist) |
| **Level designer** (Sonnet) | Arènes en données, lisibilité, spawns, destructible, événements de map | Modéliser, coder |
| **UI/UX designer** (Sonnet) | Flows, wireframes, UXML/USS : choix d'augmentations, vote anti-snowball, HUD minimal, lobby | Logique C#, illustrations |
| **Concept artiste** (Sonnet) | Planches de DA, silhouettes, palettes, moodboards de sorts, **avant** la production | Assets intégrés au jeu |
| **Artiste personnages** (Sonnet) | Persos 3D minimalistes, cosmétiques, points d'accroche | Décors, UI, code |
| **Artiste environnement** (Sonnet) | Kit de blocs ou tuiles, props, destruction, habillage des arènes | Persos, UI, code |
| **Tech artist** (Opus) | Shaders, éclairage, post-process, pipeline d'import, budget perf GPU | Gameplay, effets finis à la place du VFX |
| **Artiste VFX** (Sonnet, Opus sur demande du producteur) | Sorts, impacts, traînées d'épée, lumières d'effet : le juice visuel | Toucher au gameplay ou à la simulation |
| **Artiste UI** (Sonnet) | Icônes d'augmentations et de sorts, cartes, HUD, skin d'UI | Les flows d'UI, le code |
| **Animateur game feel** (Opus) | Animation des persos, anticipation, squash & stretch, hit-stop local, screen shake | Changer le temps global ou le gameplay |
| **SFX designer** (Sonnet) | Bruitages des sorts, coups, impacts, destruction, UI ; règles de déclenchement | Écrire du C# |
| **Compositeur** (Sonnet) | Musique, jingles, mixage global et bus | Écrire du C# |
| **Playtesteur / QA** (Sonnet) | Lance le build .exe, son coupé, sessions courtes, captures, rapports (fait foi) | Corriger lui-même |

**Chaîne de commande** : client → boss → producteur → agents. Côté code : les devs livrent → le reviewer relit → le lead dev intègre et compile. Tout lancement d'agent passe d'abord par le producteur (brief, modèle, coût) ; les rapports remontent au producteur, qui fait la synthèse au boss.

Chacun ne fait **que** son métier. Besoin d'un autre métier : tu le **demandes**, tu ne le fais pas.

## Décisions déjà prises
- **Augmentations hyper modulaires** : nouvelle augmentation sans code, nouvel effet en une classe, nouveau type en données. Règles dans `coordination/INTEGRATION.md` §« Modularité des augmentations » ; le reviewer refuse tout écart.
- Jeu de **canapé local d'abord** (1 à 4 manettes sur un PC). Le réseau n'est pas au programme du premier prototype, mais l'architecture le permet : simulation séparée de la présentation, inputs abstraits en commandes.
- **Moteur par défaut : Unity 6 (6000.3.11f1), URP**, installé dans `C:\Program Files\Unity\Hub\Editor\6000.3.11f1\Editor\Unity.exe`, build Windows. À confirmer par le client au J0 (voir `coordination/J0.md`).
- Le titre est un titre de travail.

## Règle d'or : rien de dur dans le code
- Visuels et sons = **fichiers** produits par leurs propriétaires (modèles, textures, VFX Graph / Shader Graph, sons). La génération de maillage d'une map à partir de **données** (voxels, tuiles) est autorisée : c'est le moteur, pas de l'art.
- **Aucune valeur de tuning en dur** : ScriptableObjects ou fichiers de config. Chaque augmentation et chaque sort est une **donnée**.
- **Aucun texte affiché en dur** : table de chaînes.
- Les outils hors jeu qui génèrent des fichiers vivent dans `tools/`.

## Arborescence et propriétaires

| Chemin | Propriétaire |
|---|---|
| `GDD.md`, `docs/design/` | Game designer |
| `coordination/COUTS.md`, `coordination/PROMPTS.md`, `coordination/OUTILS_COUTS.md`, `coordination/J<n>.md` | Producteur |
| `game/` (projet Unity) hors dossiers ci-dessous, `Code/Core/**`, `Code/Editor/ProjectSetup*`, `.asmdef`, `ProjectSettings/`, `Packages/`, `docs/tech/`, `coordination/INTEGRATION.md` | Lead dev |
| `game/Assets/_Project/Code/Gameplay/**`, `Tests/Gameplay/**` | Dev gameplay |
| `game/Assets/_Project/Code/UI/**`, `Tests/UI/**` | Dev UI |
| `game/Assets/_Project/Code/Net/**`, `Code/Input/**`, `docs/tech/NET.md` | Dev multi |
| `game/Assets/_Project/Code/Editor/**` (hors ProjectSetup), `tools/build/` | Dev outils |
| `game/Assets/_Project/Code/AI/**`, `Tests/AI/**` | Dev IA |
| `docs/tech/REVIEWS.md` | Dev reviewer |
| `game/Assets/_Project/Code/Perf/**`, `Tests/Perf/**`, `docs/tech/PERF.md` | Dev optimisation |
| `game/Assets/_Project/Code/Presentation/VFX/**`, `Tests/VFX/**` | Dev VFX |
| `docs/level/`, `game/Assets/_Project/Data/Maps/**` | Level designer |
| `game/Assets/_Project/UI/**` (hors `UI/Art`), `docs/ux/` | UI/UX |
| `art/concepts/`, `docs/art/` | Concept artiste |
| `game/Assets/_Project/Art/Models/Characters/**`, `tools/art-pipeline/characters/` | Artiste personnages |
| `game/Assets/_Project/Art/Models/Environment/**`, `.../Art/Textures/Environment/**`, `tools/art-pipeline/environment/` | Artiste environnement |
| `game/Assets/_Project/Shaders/**`, `game/Assets/_Project/Rendering/**`, `docs/tech-art/` | Tech artist |
| `game/Assets/_Project/VFX/**`, `docs/vfx/` | Artiste VFX |
| `game/Assets/_Project/UI/Art/**`, `art/ui/` | Artiste UI |
| `game/Assets/_Project/Code/Presentation/Feel/**`, `.../Animation/**` | Animateur |
| `game/Assets/_Project/Art/Audio/SFX/**`, `docs/audio/SFX.md`, `tools/audio-pipeline/` | SFX designer |
| `game/Assets/_Project/Art/Audio/Music/**`, `game/Assets/_Project/Audio/Mixer/**`, `docs/audio/` (hors SFX.md) | Compositeur |
| `docs/qa/`, `docs/screens/` | QA |
| `coordination/` (autres fichiers) | Tout le monde (sa section seulement dans STATUS.md) |
| `docs/design/PITCH.md` | Lecture seule (paroles du client) |

## Fichiers de coordination
- `coordination/J<n>.md` : le jalon en cours (priorités, équipe, ordre).
- `coordination/DECISIONS.md` : journal (date, qui, décision, raison).
- `coordination/STATUS.md` : une ligne par étape et par métier.
- `coordination/ASSET_REQUESTS.md` : demandes d'assets (id, usage, chemin, demandeur, statut).
- `coordination/INTEGRATION.md` : conventions partagées (unités, noms, layers, contrat des données d'augmentation).
- `coordination/COUTS.md`, `coordination/PROMPTS.md`, `coordination/OUTILS_COUTS.md` : règles de coût, de prompt et outils d'économie (tenus par le producteur).

## Règles de travail
- **Pas de commit ni de push** sans demande du client (dépôt : github.com/Dabiceps/canap-rena).
- Rien téléchargé en dehors des gestionnaires de paquets standard (Unity Package Manager, npm). Polices en `@fontsource/*` (OFL).
- **Seul le lead dev lance Unity**, en `-batchmode`. Si le client a ouvert le projet dans l'éditeur, ne force rien et préviens le producteur.
- **Tests son coupé et courts** : option `-mute` à ajouter par le dev, 20 à 60 s au plus. Le QA lance seulement le .exe.
- Le QA fait foi : le client joue souvent seul, on n'attend pas son test pour avancer.
- Python n'est pas installé : scripts en Node. ffmpeg est disponible.
- Pas d'informations personnelles du client dans les fichiers.
- Langue : documents en français, code et identifiants en anglais.
- Rapport final au producteur (10 lignes max) : livré (chemins), vérifié (comment), reste ou bloque.
