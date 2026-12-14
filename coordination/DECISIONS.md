# Journal des décisions

| Date | Qui | Décision | Raison |
|---|---|---|---|
| 2026-12-13 | Chef de projet | Projet créé dans `REPO/arene-canape`, équipe reprise de Bagarre au PMU et remaniée (ajout d'un artiste VFX / tech-art, fusion des deux animateurs, plus d'optimiseur de coûts dédié : ses règles sont dans `COUTS.md`) | Le juice des sorts est le cœur du jeu ; on garde l'équipe la moins chère possible |
| 2026-12-13 | Chef de projet | Unity 6 URP par défaut, local d'abord, à confirmer au J0 | Moteur installé et maîtrisé sur le projet précédent |
| 2026-12-13 | Client | Un producteur / optimiseur de coûts devient sous-chef de projet : tout lancement d'agent passe par lui | 30 % de l'usage hebdo consommé en une passe ; il faut un vrai prompt engineer entre le boss et les agents |
| 2026-12-13 | Client | Studio découpé par métier : artistes personnages, environnement, tech, VFX, UI, concept ; audio séparé en SFX designer et compositeur ; le prompt engineer est fusionné dans le producteur | Fonctionner comme un vrai studio, un métier par agent |
| 2026-12-13 | Client | Le dev est découpé en pôle : lead dev (architecture, seul à lancer Unity), dev gameplay, dev UI, dev multi, dev outils, dev IA (J3), dev reviewer | Un dev par partie, comme un vrai studio ; le reviewer filtre avant chaque passe Unity |
| 2026-12-13 | Boss | GDD publié en artefact Claude (privé) : https://claude.ai/artifact/9twXhX2f3WPxsuv2MH4PE7 ; page générée par `tools/gdd-page/build.js` depuis GDD.md, à relancer et republier après chaque mise à jour du GDD | Le client veut lire le GDD en page ; script plutôt qu'agent pour le coût |
| 2026-12-13 | Client | Dépôt GitHub du projet : https://github.com/Dabiceps/canap-rena (branche main) ; nom de produit Unity « Canap'Rena » d'après le nom du dépôt | Premier dépôt demandé par le client |
| 2026-12-13 | Client | Système d'augmentations hyper modulaire et scalable : une nouvelle augmentation sans code, un nouvel effet en une classe, un nouveau type en données (règles dans INTEGRATION.md) | Ajouter du contenu doit être très facile pour les devs |
| 2026-12-13 | Client | Ajout d'un dev optimisation (perfs, scripts) et d'un dev VFX (implémentation des VFX en jeu) ; le tech artist garde shaders, éclairage et post-process | Que ça tourne le mieux possible ; les VFX sont le cœur du jeu |
| 2026-12-13 | Client | Skill SFX Designer (Gumroad, v1.5.0) acheté et installé dans ~/.claude/skills ; Python 3.12 installé (winget, utilisateur) ; le SFX designer s'en sert | Sons en couches de qualité pour les sorts et les coups |
| 2026-12-13 | Client | L'ordre de résolution des catégories d'augmentations et des opérations de stats est en données (phases ordonnées avant/après), pas en dur | Pouvoir ajouter une catégorie qui agit avant ou après une autre sans code |
| 2026-12-13 | Client | Graphify connecté au dépôt Dabiceps/canap-rena : les agents l'utilisent pour la structure du code avant grep/Read | Économiser les tokens de lecture |
| 2026-12-14 | Boss (provisoire, à valider par le game designer) | Fin de mort subite : à 90 s de round, s'il reste plusieurs joueurs, le round finit en égalité (personne ne marque) ; durée dans RoundTuning | Le GDD s'arrête à un îlot 4x4 sans dire comment le round finit ; « plafond pratique ≈ 90 s » et règle d'égalité existantes |
