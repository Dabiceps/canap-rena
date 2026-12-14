# Statut (mis à jour le 2026-12-14)

- J0 : `GDD.md` v0.1 livré (11 sections, 38 augmentations, 8 décisions client D1 à D8 en attente).
- J1 étapes 1 à 4 : socle des augmentations, contrats et boucle, controller, arène L'Îlot, 10 augmentations en données (passes 1 à 4).
- J1 étape 7 : QA par capture et journal de match (passes 4 à 6) ; démo en vrais combats.
- Passe 7 (e54f285) : couleurs des joueurs, retours visuels, cartes uGUI, relance du match ; 189 tests EditMode verts.
- Passe 8 (à lancer, feu vert client donné) : finit le J1 : lobby 1 à 4, manette au tirage, noms de cartes, sons placeholders. Voir `J1.md`.
- Règle 16 : aucun build livré ; le client teste dans Unity (`docs/TESTER.md`).
- Coupés : journal des passifs, MELEE_WAVE en démo (vue à la main), bots (J3).
- Décisions client du 2026-12-14 dans `DECISIONS.md` (D1 à D8 validés), codées en J2 passe 2 (gel coupe le dash, raretés partagées, 3 cartes, bonus au hasard) avec hit-stop, shake et transparence des blocs ; 278 EditMode + 2 PlayMode. Règle 17 : maquettes UI validées par le client avant tout code UI.
- Prochain jalon : J2 (couronne, raretés, 25 augmentations, vraie passe de juice), après test à la main du J1.
- J2 passe 1 (Couronne, 10 malus, prime, raretés, reroll, round prismatique, niveaux) : briefs prêts dans `J2.md` (3 devs Sonnet en parallèle, reviewer, lead dev) ; à lancer, aucun Opus, aucun agent au-delà de 15 min ; ~0,7 à 0,9 M tokens. Règles provisoires dans `DECISIONS.md`.
- Écarts J1 (§10.1) trouvés par grep : hit-stop local, screen shake (hors tremblement d'anneau), transparence des blocs, podium (écran de fin texte seulement) : podium en passe 1, le reste en passe 2 (juice).
- En attente du client ce soir : valider les règles provisoires de `DECISIONS.md` ; rien à tester dans Unity avant la fin de la passe.

## Prochaines étapes (reprise prévue samedi 19/12 au soir, après la remise à zéro du quota hebdo)

Ordre proposé, du plus utile au moins urgent :
1. **Concepts des 4 persos** dans le look choisi (persos toon avec contour, bible §2) : 4 gabarits (élancé, massif, moyen, petit et vif), silhouettes en vue iso, couleurs des joueurs, variante à gabarit unique pour comparer. C'est ce qui débloque l'identité de l'UI.
2. **UI placeholder en jeu** avec les dispositions retenues (anneau au sol + barre au-dessus du perso, choix en 4 quarts, vote au centre, lobby en bas), style neutre, facile à reskinner. Dispositions validées : la règle 17 est respectée.
3. **Look C dans le vrai jeu** : sortir le look C de la scène LookTest pour en faire le rendu par défaut ; retoucher les rampes (trop blanches, effet verre) et les chevrons des murs rebondissants ; mesurer les i/s en vrai match à 4 avec ombres douces.
4. **DA d'UI v3**, après les persos : une identité tirée des persos et du décor peint, à partir des références v2.
5. **Passe juice** (grille des 8 couches VFX/SFX) une fois persos et UI fixés.
6. En attente du client : test du J2 dans Unity (`docs/TESTER.md`), validation des décisions provisoires des passes 3 à 5.
