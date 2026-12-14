# Rapport QA J1 passe 4 : capture noire, rien de constaté

## Conditions
- Commit 70197a7, build `game/Builds/J1_P4/CanapRena.exe` (D3D12, GPU NVIDIA, 1280x720 fenêtré).
- Commande : `node tools/capture.mjs --duration 40` (`-mute -demo`), 2 essais.
- Captures : `docs/qa/captures/2026-12-14-03-07-17/` et `docs/qa/captures/2026-12-14-03-08-15/` (ignorées par git).

## Constat
| Point | Statut | Preuve |
|---|---|---|
| Le build démarre | vu | Player.log : `[MatchHost] -demo: 2 players scripted.`, `draft: 10 augmentations, seed 20261214, demo`, aucune exception |
| Fenêtre trouvée par la capture | vu | `Window: Canap'Rena` |
| Image du jeu | **non vu : toutes les images sont noires** | `contact.png` et 4 `shot_*.png` identiques (4 349 octets), vidéo 62 Ko pour 40 s, aux 2 essais |
| Compte à rebours, mouvements, tirs, gagnant | non vérifiable | capture noire |
| Phase de tirage (3 cartes), round 2 avec carte | non vérifiable | idem ; le log ne trace pas les phases |
| Mort subite, augmentations visibles | non vérifiable | idem |
| Plantage, joueur coincé | non vu côté log (pas de crash) ; écran figé non vérifiable | |

## Hypothèses (non tranchées)
1. gdigrab ne capte pas une fenêtre D3D12 (contenu GPU, surface flip-model) : le plus probable, la fenêtre existe mais gdigrab lit du noir. Piste : forcer `-force-d3d11` dans capture.mjs, ou capturer via `ddagrab` (duplication de bureau), ou région du bureau plutôt que `title=`.
2. Session verrouillée ou écran éteint (captures faites de nuit) : à exclure.
3. Rendu réellement noir (caméra, scène) : à exclure en lançant à la main avec `-force-d3d11`.

## Non vérifiable en démo, de toute façon
Le mode démo prouve que la boucle et les effets tournent, pas le fun : feel du controller, lisibilité à 4, temps mort ressenti, son (coupé).

## Recommandation passe 5
- Corriger la capture (D3D11 ou `ddagrab`), puis relancer ce QA avant tout autre jugement.
- Ajouter dans le log du build une ligne par transition de phase (Countdown, Fight, RoundEnd, Draft, MatchEnd) : le comptage par logs devient possible sans image.
- Le verdict « la boucle tourne » reste à prouver.
