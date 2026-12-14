# Rapport QA — J1, passe 6

Build : `game/Builds/J1_P6/CanapRena.exe`, lancé en `-mute -demo -capture <dossier> -captureEvery 5 -quitAfter 120 -suddenDeathStart 12` (contrôle du lead dev, relu par le boss ; pas d'agent QA séparé pour économiser).

**Rappel : le mode démo prouve que la boucle et les effets tournent, pas le fun.**

## Réponses
1. **Durée des rounds** : 13,9 / 6,7 / 12,2 / 9,0 / 11,1 / 6,7 s en phase Active. Tous > 5 s. Match fini 1-5 à t = 93 s. Les bots ne sortent plus seuls de la map (rayon sûr 6 m).
2. **Mort subite** : atteinte aux rounds 1 et 3 (seuil forcé à 12 s).
3. **Augmentations** (9 sur 10 tirées) :
   - Déclenchées en combat : PROJ_TRAIL (81), PROJ_SPLIT (78), PROJ_MULTI (54), PROJ_EXPLODE (36), ELEM_FIRE (22), ELEM_FROST (12), DASH_TRAIL (9).
   - MELEE_BAT et PROJ_BOUNCE : ce sont des bonus de stat passifs (`StatModifierEffect`), ils n'écrivent pas de ligne `trigger`. Leur effet est couvert par les tests EditMode, pas par le journal.
   - MELEE_WAVE : jamais tirée sur ce match.

## À faire plus tard
- `tools/capture.mjs` ne transmet pas d'arguments en plus au jeu (`-suddenDeathStart`) : à ajouter.
- Journal : ajouter un compteur pour les bonus passifs (rebonds faits, reculs de batte) afin de les voir en démo.
- Temps mort entre rounds (3 s de fin + 3 s de compte à rebours) : tuning pour le game designer, à décider par le client.
- Revue 4, point 7 (le gel coupe-t-il le dash ?) : décision de GDD.
