# Animer les persos : méthode

Tirée des recherches du 2026-12-20. Les sources trouvées sont maigres : aucune ne montre une IA qui anime une course ou une frappe de bout en bout. Ce qui est marqué « choix » est notre décision, pas un fait sourcé.

## Méthode (choix)
1. **Partir d'un vrai mouvement** de la banque Quaternius (CC0, usage commercial permis), transféré sur notre squelette avec l'outil `retarget` du skill `blender-animation`.
2. **Le styliser à la main** : exagérer les poses clés, tenir la pose d'impact, accélérer et freiner franchement, décaler cheveux, jupe et bras.
3. **Contrôler par des mesures puis des images**, corriger, deux ou trois tours au plus.

Sans banque : poses clés en code, pieds placés par IK, puis cuisson en rotations.

## Sources de mouvement
| Source | Décision | Raison |
|---|---|---|
| [Quaternius UAL 1](https://quaternius.itch.io/universal-animation-library) | retenue | CC0 ; version gratuite de 45 animations ; `Jog_Fwd_Loop` et `Sprint_Loop` présents ; fichiers et liste dans `mouvements/LISEZMOI.md` |
| [Quaternius UAL 2](https://quaternius.itch.io/universal-animation-library-2) | retenue | CC0 ; version gratuite de 42 animations, dont `Sword_Regular_A`, son retour, des combos et `Sword_Dash` |
| Mixamo | réserve | compte Adobe ; fichiers bruts à ne pas mettre dans le dépôt ; conditions pas relues à la source |
| Kimodo (NVIDIA) | réserve | génération par texte ; environ 17 Go de mémoire vidéo, 8 Go sur la machine ; convertisseur à écrire |
| Bandai Namco | écartée | usage non commercial |
| LAFAN1 | écartée | non commercial d'après la recherche, pas relu à la source |
| HY-Motion (Tencent) | écartée | 24 à 26 Go de mémoire vidéo, licence pas lue, ni boucles ni objets d'après une source tierce |

## Contraintes du jeu
- **Course** : 6 m/s, sur place dans le clip. Vitesse de lecture = vitesse réelle ÷ (distance par cycle ÷ durée du cycle). Départ en 0,08 s, arrêt en 0,06 s.
- **Frappe** : 0,36 s = préparation 0,06, coup 0,10, retour 0,20. Arc de 120°, portée 1,6 m, vitesse réduite de moitié. L'animation suit la simulation, elle ne la retarde jamais.
- Frappe en courant : couche haut du corps avec masque. Vérifier que le bassin ne casse pas la pose.
- Vue de haut et de loin : la silhouette et l'arc de la lame passent avant les détails.

## Contrôles
- **Pieds** : pied considéré posé sous 5 cm de haut ; glissement si plus de 0,2 m/s par rapport au sol ([seuils d'un banc d'essai NVIDIA](https://research.nvidia.com/labs/sil/projects/kimodo/docs/benchmark/metrics.html), à adapter à une course stylisée).
- **Boucle** : pose et vitesse identiques au début et à la fin (`loop_check`).
- **Images** : planche des poses clés de côté et depuis la caméra du jeu, puis silhouette seule.
- **Dans Unity** : mêmes mesures après import (Foot IK, compression), puis capture dans la rue.
