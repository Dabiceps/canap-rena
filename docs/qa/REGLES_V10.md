# Règles v10 (gameplay) : mesures du 2026-12-25

Mesuré par les tests `RarityTests.V10.cs` et `SpellLotTests.V10.cs`, 4 joueurs, tirages au hasard, builds qui se remplissent.

- **Un seul choix par round** : `ConfigurePicks(2)` retiré de `MatchHost` et `MatchFactory` (local et en ligne partagent la même règle). Le premier des trois choix est une carte pour un sort déjà possédé quand il en existe une (chance gardée, jamais imposée). Deux plumes et le 4e choix ne changent pas. Après 6 rounds : **5,6 cartes** par joueur (11,9 avec deux choix) ; 93 % des joueurs ont une Interdite. Pas de second choix ajouté.
- **Round Interdit** : poids du palier le plus haut 3, 6, 10, 15 % (rounds 1 à 4 et plus, avant : 5, 12, 22, 32 %), jamais deux de suite, garantie au round 6 (avant : 4, qui tombait presque à chaque partie). Mesure sur 150 parties de 9 rounds : **19 % des rounds 4 à 9** (garantie comprise).
- **Variété** : carte ou sort déjà proposé au joueur ne revient que s'il n'y a rien de neuf à son rang. 120 parties de 6 rounds, par joueur : cartes proposées 15,1, différentes 13,8 avant (9 % de redites) → 15,1 après (0 %) ; sorts proposés 3,7, différents 3,5 (6 %) → 3,6, tous différents. Réglage `freshOffersFirst` (vrai) pour comparer.
- **Vague** : dans la simulation les dégâts tombaient bien (essayé avec toutes les cartes qui se posent dessus, et après un dash à Pont de glace). Cause probable : 5 dégâts sur 100 de vie, avec un arrêt sur coup et des secousses quasi nuls à ce niveau (`hitStopLowDamage` = 5). Passée à **9** (Tornade 8, Orbe 8, Cercle de froid 8, Pic fendu 10) ; elle ne touche qu'une fois chaque joueur, 3 m de large, 5 m de portée, rech. 4 s.
- **Roulis** : un joueur qui glisse contre un mur en biais (au-delà de 27°) prend aussi le coup de 6 (avant, seulement de face) ; Brasier brûle après le choc.
- **Gros caillou** : renvoie le disque comme le Miroir (dans les deux sens du vol) ; le disque envoie toujours le caillou, comme une flèche.
- Pas réglé ici : `CombosMatrixTests` reste sous 75 % de cases utiles (71 % déjà avant, c'est le travail de l'équipe cartes-partout).
