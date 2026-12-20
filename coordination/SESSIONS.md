# Conversations par sujet (demande du client, 2026-12-19)

Chaque gros sujet a sa conversation, avec un responsable à qui le client peut parler directement. Le superviseur (conversation principale) découpe les sujets, suit les rapports, règle les conflits et fusionne.

| Sujet | Responsable | Périmètre de fichiers | Où |
|---|---|---|---|
| DA persos | conversation « DA » | `docs/art/persos/` | dossier principal |
| DA map | conversation « DA map » | `docs/art/map/` | dossier principal |
| DA armes | conversation « DA armes » | `docs/art/armes/` | dossier principal |
| DA magie | conversation « DA magie » | `docs/art/magie/` | dossier principal |
| Identité (nom, logo) | conversation « identité » | `docs/art/identite/` | dossier principal |
| Sons (SFX, pas de musique) | conversation « sons » | `docs/audio/da/` | dossier principal |
| UI en jeu | conversation « UI » | `game/` (code UI et ce qu'il faut pour l'anneau et la barre), `docs/ux/` | worktree à part |
| Map « rue des lanternes » en jeu, avec caméra et rendu look C | conversation « map-rue » | `game/` (map, caméra, rendu), `docs/level/` | worktree à part |

## Règles communes
1. **Parler au client** en français, tutoiement, entre frères (« sheyguey », « zehma », « wallah »), court et concret. Ce qu'il dit dans une conversation vaut décision pour ce sujet.
2. **Décisions** : `DECISIONS.md` est lu par tous, écrit par le superviseur seul. Chaque conversation note les siennes dans `coordination/sessions/<sujet>.md` (décisions, état, reste) ; le superviseur les reporte.
3. **Optimiseur** : tout lancement d'agent passe par un brief du `producer` (règles de `PROMPTS.md` et `COUTS.md`). Ce qui se fait en quelques appels se fait sans agent. Pas d'agent Opus.
4. **Unity** : règle 18 de `PROMPTS.md` (`-batchmode`, jamais de fenêtre, jamais de focus volé). Jamais sur le `game/` du dossier principal, que le client garde ouvert. Dans un worktree, Unity tourne sur le `game/` de ce worktree. **Une seule instance batch à la fois** pour tout le studio : vérifier avant qu'aucun `Unity.exe` avec `-batchmode` ne tourne, sinon attendre qu'il finisse. Ne jamais arrêter un Unity qu'on n'a pas lancé.
5. **Git** : commits petits, par chemins explicites, jamais `git add -A`. Pas de push, pas de fusion : le superviseur s'en charge avec l'accord du client.
6. **Skill `antialgorithm`** (`~/.claude/skills/antialgorithm`) : à utiliser pour tout choix créatif encore ouvert (silhouettes, noms, formes, compositions). Les choix du client (bible, look C, dispositions, refus) passent toujours avant. `check.py` ne marche pas sur ce PC (numpy, Pillow et cairo absents) : contrôler les rendus à l'œil.
7. **Quota** : s'arrêter proprement plutôt que laisser un travail à moitié fait ; commit avant chaque grosse étape.
8. **Notification téléphone** (PushNotification) seulement quand quelque chose est prêt à regarder ou bloque sur le client.
9. **Outils 3D** (installés le 2026-12-19 sur demande du client, **DA validée le 2026-12-20 : Blender autorisé, le corps des persos d'abord, une conversation à la fois**) :
   - 28 skills `blender-*` dans `~/.claude/skills/` (EL4CTEO/blender-skills 2.1.1) : voie par défaut, Blender 5.3 (Steam) en Python sans fenêtre, une ou deux images de contrôle par itération.
   - Blender MCP (`.mcp.json`, mcp-for-blender 2.6.7, télémétrie coupée, mode sûr) : seulement pour travailler à deux dans un Blender ouvert. Pas d'import d'assets ni de génération par IA.
   - `C:\Users\alexa\Tools\3d\` : AutoRemesher 1.2.0 et gltfpack 1.3 (meshoptimizer) ; `xatlas` 0.0.11 dans Python 3.12. En réserve, si QuadriFlow et les UV de Blender ne suffisent pas.
