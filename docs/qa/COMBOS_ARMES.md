# Cartes de frappe et variantes × les 7 armes

Écrit par `WeaponMatrixTests` (ne pas modifier à la main). Règle du client : toute carte marche avec toute arme. **✔** : la carte change l'échange avec cette arme ; **✖** : la carte refuse la frappe ; **⚠** : acceptée mais sans effet mesurable (défaut, le test échoue).

| Carte | Légère | Lourde | Dague | Lance | Arc | Arbalète | Disque |
|---|---|---|---|---|---|---|---|
| ALL_OR_NOTHING | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ | ⚠ |
| DEF_VAMP | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ |
| ELEM_FIRE | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ |
| ELEM_FROST | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ |
| ELEM_SHOCK | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ |
| FLAMEBACK | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ |
| FUSE | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ |
| GRAPPLE | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ |
| KILL_FIREWORK | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ |
| MELEE_ARC | ✔ | ✔ | ✔ | ✔ | ⚠ | ⚠ | ⚠ |
| MELEE_BAT | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ | ⚠ |
| MELEE_REFLECT | ✔ | ⚠ | ✔ | ⚠ | ⚠ | ⚠ | ⚠ |
| MELEE_THIRD | ✔ | ⚠ | ✔ | ✔ | ✔ | ✔ | ⚠ |
| MELEE_WAVE | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ |
| PRISM_CHAIN | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ | ⚠ |
| PRISM_ECHO | ✔ | ✔ | ✔ | ✔ | ⚠ | ⚠ | ⚠ |
| PRISM_NOVA | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ |
| PROJ_BIG | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ | ⚠ |
| PROJ_BOOMERANG | ✔ | ✔ | ✔ | ✔ | ⚠ | ⚠ | ⚠ |
| PROJ_BOUNCE | ✔ | ✔ | ✔ | ✔ | ⚠ | ⚠ | ⚠ |
| PROJ_EXPLODE | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ | ⚠ |
| PROJ_MULTI | ✔ | ✔ | ✔ | ✔ | ⚠ | ⚠ | ⚠ |
| PROJ_PIERCE | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ | ⚠ |
| PROJ_SEEK | ✔ | ⚠ | ⚠ | ✔ | ⚠ | ⚠ | ✔ |
| PROJ_SPLIT | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ | ⚠ |
| PROJ_TRAIL | ✔ | ✔ | ✔ | ✔ | ⚠ | ⚠ | ⚠ |
| RELAY | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ |
| SWAP | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ |
| WEAPON_BOW_TIGHTROPE (variante) | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ |
| WEAPON_CROSSBOW_SPIN (variante) | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ |
| WEAPON_DAGGER_SHADOW (variante) | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ |
| WEAPON_DISC_TRIO (variante) | ✔ | ⚠ | ⚠ | ⚠ | ✔ | ✔ | ✔ |
| WEAPON_HEAVY_QUAKE (variante) | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ |
| WEAPON_LIGHT_THROUGH (variante) | ✔ | ⚠ | ✔ | ✔ | ✔ | ✔ | ⚠ |
| WEAPON_SPEAR_SKEWER (variante) | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ |

41 cases sans effet mesurable sur 245 (à faire pour la règle du client) :
- AUG_ALL_OR_NOTHING avec WEAPON_DISC
- AUG_MELEE_ARC avec WEAPON_BOW
- AUG_MELEE_ARC avec WEAPON_CROSSBOW
- AUG_MELEE_ARC avec WEAPON_DISC
- AUG_MELEE_BAT avec WEAPON_DISC
- AUG_MELEE_REFLECT avec WEAPON_HEAVY
- AUG_MELEE_REFLECT avec WEAPON_SPEAR
- AUG_MELEE_REFLECT avec WEAPON_BOW
- AUG_MELEE_REFLECT avec WEAPON_CROSSBOW
- AUG_MELEE_REFLECT avec WEAPON_DISC
- AUG_MELEE_THIRD avec WEAPON_HEAVY
- AUG_MELEE_THIRD avec WEAPON_DISC
- AUG_PRISM_CHAIN avec WEAPON_DISC
- AUG_PRISM_ECHO avec WEAPON_BOW
- AUG_PRISM_ECHO avec WEAPON_CROSSBOW
- AUG_PRISM_ECHO avec WEAPON_DISC
- AUG_PROJ_BIG avec WEAPON_DISC
- AUG_PROJ_BOOMERANG avec WEAPON_BOW
- AUG_PROJ_BOOMERANG avec WEAPON_CROSSBOW
- AUG_PROJ_BOOMERANG avec WEAPON_DISC
- AUG_PROJ_BOUNCE avec WEAPON_BOW
- AUG_PROJ_BOUNCE avec WEAPON_CROSSBOW
- AUG_PROJ_BOUNCE avec WEAPON_DISC
- AUG_PROJ_EXPLODE avec WEAPON_DISC
- AUG_PROJ_MULTI avec WEAPON_BOW
- AUG_PROJ_MULTI avec WEAPON_CROSSBOW
- AUG_PROJ_MULTI avec WEAPON_DISC
- AUG_PROJ_PIERCE avec WEAPON_DISC
- AUG_PROJ_SEEK avec WEAPON_HEAVY
- AUG_PROJ_SEEK avec WEAPON_DAGGER
- AUG_PROJ_SEEK avec WEAPON_BOW
- AUG_PROJ_SEEK avec WEAPON_CROSSBOW
- AUG_PROJ_SPLIT avec WEAPON_DISC
- AUG_PROJ_TRAIL avec WEAPON_BOW
- AUG_PROJ_TRAIL avec WEAPON_CROSSBOW
- AUG_PROJ_TRAIL avec WEAPON_DISC
- AUG_WEAPON_DISC_TRIO avec WEAPON_HEAVY
- AUG_WEAPON_DISC_TRIO avec WEAPON_DAGGER
- AUG_WEAPON_DISC_TRIO avec WEAPON_SPEAR
- AUG_WEAPON_LIGHT_THROUGH avec WEAPON_HEAVY
- AUG_WEAPON_LIGHT_THROUGH avec WEAPON_DISC
