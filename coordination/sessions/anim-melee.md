# Anim-melee : suivi

## Mêlée v6 (2026-12-23)
**Fait** : garde, course et coup pour l'épée légère, l'épée lourde, la dague et la lance (12 FBX, dans `HerosHomme/` et `docs/art/persos/export/`). Les coups gardent leurs noms actuels (`frappe` = épée légère). Durées de jeu inchangées.
- **Contrat pour le branchement** : `docs/art/persos/blender/v6/melee-temps.md` (durées, instants, tables `Twist`).
- **Scripts** : `melee_base.py` (socle), un script par arme, `melee_controle.py` (mesures, planches, vidéo).
- **Planches et vidéo** : `docs/art/persos/planches-v6/melee/`.

**Refaire une arme** : `blender -b --factory-startup docs/art/persos/blender/heros-jeu.blend -P docs/art/persos/blender/v6/melee_<arme>.py`, puis `melee_controle.py -- <arme> docs/art/persos/export <dossier images>`.

## À savoir
- Bassin et jambes de la course = `heros-homme-course.fbx`. Si cette course change, relancer les quatre scripts.
- Le coude et le genou plient autour de leur vrai axe, la torsion du poignet est partagée avec l'avant-bras. Avant, l'avant-bras vrillait jusqu'à 180°.
- Les profondeurs de traversée données par `melee_controle.py` sont des indices : elles comptent aussi la peau qui se touche au pli. Confirmer avec `pres=coup:16,course:0`.

## Pas fait
- Rien n'a été vu dans Unity. Les `.meta` des 8 nouveaux FBX sont à créer par l'éditeur.
- Épée légère : la lame est à 24° à droite de l'axe à l'instant des dégâts ; elle croise l'axe 0,02 s plus tard.
- Épée lourde : le pommeau frôle le ventre juste après l'impact (images 17 à 22), les mesures donnent jusqu'à 4 cm. Pas vu de trou dans les vues de près.
- Épée légère, garde : vue de face depuis la caméra de jeu, la lame pointe vers l'objectif et paraît courte.
- Planches : les taches noires des lignes « avant » viennent du rendu de contrôle, pas des anciens clips.
- Pas de version pour un héros femme ni de deuxième coup d'enchaînement.
