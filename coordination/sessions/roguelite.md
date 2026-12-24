# Session roguelite (branche claude/roguelite, dossier gameplay-reste-ed900b)

Brief : docs/design/ROGUELITE.md (fait foi). Étape 1 = cadre, étape 2 = 3 lots de 4 (un commit chacun).

## Fait
- Étape 1 en cours d'écriture : voir le dernier commit de la branche.

## En cours
- Étape 1 : tests du cadre (MorphFrameTests), puis commit et compte rendu.

## Suite
1. Géant, Arme vivante, Autel, loi Flipper (flipper la loi + mettre `Coded=true` dans MorphCatalog / LawCatalog).
2. Crapaud, Arsenal, Réflexe, loi Troc.
3. Boulet, Mains nues, Démesure, loi Dernier souffle.
4. Tableau de tests forme × (13 sorts, 7 armes), sur le modèle de WeaponMatrixTests.
5. Bots : savoir se servir de chaque forme (BotBrain).

## Pour reprendre
- Tests : `bash docs/art/persos/blender/v6/unity.sh <dossier> EditMode <filtre>` depuis la racine du dossier (verrou partagé, 3 lancements au plus du même test).
- Les 6 fichiers `InitTestScene*` non suivis ne sont pas à committer.
