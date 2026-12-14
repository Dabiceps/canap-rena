# Statut (mis à jour le 2026-12-14)

- J0 : `GDD.md` v0.1 livré (11 sections, 38 augmentations, 8 décisions client D1 à D8 en attente).
- J1 étapes 1 à 4 : socle des augmentations, contrats et boucle, controller, arène L'Îlot, 10 augmentations en données (passes 1 à 4).
- J1 étape 7 : QA par capture et journal de match (passes 4 à 6) ; démo en vrais combats.
- Passe 7 (e54f285) : couleurs des joueurs, retours visuels, cartes uGUI, relance du match ; 189 tests EditMode verts.
- Passe 8 (à lancer, feu vert client donné) : finit le J1 : lobby 1 à 4, manette au tirage, noms de cartes, sons placeholders. Voir `J1.md`.
- Règle 16 : aucun build livré ; le client teste dans Unity (`docs/TESTER.md`).
- Coupés : journal des passifs, MELEE_WAVE en démo (vue à la main), bots (J3).
- Décisions client du 2026-12-14 dans `DECISIONS.md` (D1 à D8 validés). À coder : le gel coupe le dash ; raretés partagées par tous ; offre de 3 cartes ; bonus du premier éliminé et de la prime tiré au hasard entre 4e carte, relance gratuite, rareté de mieux. Règle 17 : maquettes UI validées par le client avant tout code UI.
- Prochain jalon : J2 (couronne, raretés, 25 augmentations, vraie passe de juice), après test à la main du J1.
- J2 passe 1 (Couronne, 10 malus, prime, raretés, reroll, round prismatique, niveaux) : briefs prêts dans `J2.md` (3 devs Sonnet en parallèle, reviewer, lead dev) ; à lancer, aucun Opus, aucun agent au-delà de 15 min ; ~0,7 à 0,9 M tokens. Règles provisoires dans `DECISIONS.md`.
- Écarts J1 (§10.1) trouvés par grep : hit-stop local, screen shake (hors tremblement d'anneau), transparence des blocs, podium (écran de fin texte seulement) : podium en passe 1, le reste en passe 2 (juice).
- En attente du client ce soir : valider les règles provisoires de `DECISIONS.md` ; rien à tester dans Unity avant la fin de la passe.
