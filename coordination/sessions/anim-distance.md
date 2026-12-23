# Animations des armes à distance : suivi

Branche `claude/anim-distance-b0a9c0`, un commit par arme. 11 clips livrés dans `game/Assets/_Project/Art/Models/Characters/HerosHomme/` : garde et course pour l'arc, l'arbalète et le disque, plus les gestes `arc`, `arbalete`, `recharge`, `disque`, `rattrape`.

- **Contrat pour le branchement** : `docs/art/persos/blender/v6/distance-temps.md`. Tant qu'il n'est pas appliqué dans `HeroWeapon.cs` et `HeroMotion.cs`, les nouveaux clips s'afficheront mal (arme redressée hors des mains, buste tourné du mauvais côté).
- **Planches et vidéo muette** : `docs/art/persos/planches-v6/distance/`.
- **Retouche arbalète et disque (23 décembre)** : 7 clips refaits, planches `arbalete-retouche-*` et `disque-retouche-*` (cote, jeu). Dans le contrat, seules les courbes `Twist` changent. Les planches et la vidéo d'avant montrent la première version de ces deux armes.
- **Refaire un clip** : poses dans `distance_clips.py`, squelette et IK dans `distance_base.py`, mesures et vues dans `distance_vues.py`, prises en main dans `distance_reperes.py`.

## Passe « le buste travaille » (23 décembre)
Retour du client : le perso bouge droit, sans élan. Les 11 clips sont refaits, d'après `docs/art/persos/POSTURES.md` et la série de Muybridge sur le disque (1887, Wikimedia Commons).

- Planches `disque-buste.jpg`, `arbalete-buste.jpg`, `arc-buste.jpg` (silhouettes de côté, puis vue de jeu) et une seule vidéo muette, `buste-avant-apres.mp4`. Les planches plus anciennes montrent les versions précédentes.
- Mesures avant et après, bassin-cou vers la cible (+ = avant), et voyage de la tête :

| Clip | Bascule avant | Bascule après | Tête avant | Tête après |
|---|---|---|---|---|
| Lancer du disque | +5 à +13 | -13 à +41 | 50 cm | 110 cm |
| Rattrapage | +7 à +13 | -11 à +20 | 32 cm | 74 cm |
| Tir à l'arbalète | -5 à +11 | -14 à +23 | 44 cm | 79 cm |
| Recharge | -4 à +28 | -16 à +37 | 63 cm | 97 cm |
| Tir à l'arc | -4 à +4 | -11 à +18 | 16 cm | 49 cm |
| Course disque | +10 à +24 | +17 à +26 | | |
| Course arbalète | +9 à +24 | +17 à +26 | | |
| Course arc | +11 à +17 | +16 à +25 | | |
| Garde disque | +11 à +13 | +15 à +19 | | |
| Garde arbalète | +5 à +7 | +12 à +18 | | |
| Garde arc | +1 à +4 | +9 à +17 | | |

- Côté : à la charge du disque, l'épaule droite est plus basse de 19 à 22° (avant : au plus 6°).
- Visée de l'arc : inchangée de 0,10 à 0,80, à 3° de bascule près ; toute la vie est avant et après.
- Outils : `incl()` règle le buste par rapport à la cible, `ar` et `mr` placent les mains depuis l'épaule (`distance_base.py`) ; `distance_vues.py` mesure le buste et la tête, et rend les silhouettes (option `silhouette`).

## Choix
- L'arme suit la main droite, la main gauche vient se poser dessus. Plus de redressement automatique.
- Les pieds des courses viennent de `heros-homme-course.fbx` : mêmes appuis, même vitesse, pas sonores intacts. Le bassin, lui, vit désormais avec le buste : la règle « bassin identique » est levée pour ces trois courses (voir le contrat).
- Au repos et en course, l'arc est couché devant les hanches, les deux mains dessus (retour du client). En course, la main libre a été essayée puis écartée : elle passait à travers l'arc. Planches : `arc-couche-*`.
- L'arc se tire plus loin qu'avant (0,43 m au lieu de 0,35), jusqu'à la joue.
- Le disque se lance paume vers le bas, à plat, comme un discobole.

- Arbalète : le poids part sur la jambe avant, puis le recul traverse l'arme, l'épaule, le buste et le bassin, avec un léger retard à chaque étape.
- Disque : même tenue au repos et en course, à plat sur le côté, trouvée par calcul pour garder le poignet droit (27° au plus en course, 38° au repos).

## À vérifier dans Unity
- Geste en courant : bassin et jambes doivent venir de la course de l'arme, sinon le buste sera de travers.
- Lancer du disque : le corps avance de 45 cm au-dessus de la jambe avant, sans que le perso se déplace. À voir près d'un mur ou d'un bord.
- Le tissu suit des mouvements bien plus amples qu'avant.
- Tir à l'arbalète en courant : le recul du bassin ne se voit que debout, puisque les jambes viennent de la course.
- Le disque tenu à plat est plus large vu d'en haut : vérifier qu'il ne gêne pas la lecture à quatre joueurs.
- La reprise du squelette par Unity (humanoïde) peut décaler un peu les mains : `Reach` doit rattraper la main gauche.
- La corde de l'arbalète ne bouge pas pendant la recharge : elle est fixe dans le modèle.
- Le tissu n'est pas simulé dans les planches.
