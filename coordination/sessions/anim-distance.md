# Animations des armes à distance : suivi

Branche `claude/anim-distance-b0a9c0`, un commit par arme. 11 clips livrés dans `game/Assets/_Project/Art/Models/Characters/HerosHomme/` : garde et course pour l'arc, l'arbalète et le disque, plus les gestes `arc`, `arbalete`, `recharge`, `disque`, `rattrape`.

- **Contrat pour le branchement** : `docs/art/persos/blender/v6/distance-temps.md`. Tant qu'il n'est pas appliqué dans `HeroWeapon.cs` et `HeroMotion.cs`, les nouveaux clips s'afficheront mal (arme redressée hors des mains, buste tourné du mauvais côté).
- **Planches et vidéo muette** : `docs/art/persos/planches-v6/distance/`.
- **Retouche arbalète et disque (23 décembre)** : 7 clips refaits, planches `arbalete-retouche-*` et `disque-retouche-*` (cote, jeu). Dans le contrat, seules les courbes `Twist` changent. Les planches et la vidéo d'avant montrent la première version de ces deux armes.
- **Refaire un clip** : poses dans `distance_clips.py`, squelette et IK dans `distance_base.py`, mesures et vues dans `distance_vues.py`, prises en main dans `distance_reperes.py`.

## Choix
- L'arme suit la main droite, la main gauche vient se poser dessus. Plus de redressement automatique.
- Les jambes des courses viennent de `heros-homme-course.fbx` : mêmes appuis, même vitesse, pas sonores intacts.
- Au repos et en course, l'arc est couché devant les hanches, les deux mains dessus (retour du client). En course, la main libre a été essayée puis écartée : elle passait à travers l'arc. Planches : `arc-couche-*`.
- L'arc se tire plus loin qu'avant (0,43 m au lieu de 0,35), jusqu'à la joue.
- Le disque se lance paume vers le bas, à plat, comme un discobole.

- Arbalète : le poids part sur la jambe avant, puis le recul traverse l'arme, l'épaule, le buste et le bassin, avec un léger retard à chaque étape.
- Disque : même tenue au repos et en course, à plat sur le côté, trouvée par calcul pour garder le poignet droit (27° au plus en course, 38° au repos).

## À vérifier dans Unity
- Tir à l'arbalète en courant : le recul du bassin ne se voit que debout, puisque les jambes viennent de la course.
- Course avec le disque : il monte à hauteur d'épaule une fois par cycle.
- Le disque tenu à plat est plus large vu d'en haut : vérifier qu'il ne gêne pas la lecture à quatre joueurs.
- La reprise du squelette par Unity (humanoïde) peut décaler un peu les mains : `Reach` doit rattraper la main gauche.
- La corde de l'arbalète ne bouge pas pendant la recharge : elle est fixe dans le modèle.
- Le tissu n'est pas simulé dans les planches.
