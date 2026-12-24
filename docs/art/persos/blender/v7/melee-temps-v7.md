# Mêlée v7 : contrat des clips (dague, épée légère, lance)

Entre anim-melee (clips) et anim-corps (jeu). Remplace `v6/melee-temps.md` pour ces trois armes.

## Avance
Les clips sont sur place. Le joueur avance pendant le coup, et le pied d'appui recule d'autant dans le clip :

`x(t) = L * (1 - (1 - t/T)^2)`, `t` = temps du clip, `T` = `Blow`. Rien pendant le retour.

Si l'avance du jeu diffère, le pied d'appui glisse de l'écart.

## Règles communes
- Chaque coup finit dans la pose de départ du suivant : 0,0° et 0,0 cm d'écart. Pas de `Join` entre deux coups enchaînés.
- Le premier coup part de la pose où finit le dernier de la chaîne. Depuis la garde ou la course : `Join` court (0,05 à 0,07 s).
- `Hold` = `Length` : le corps reste engagé. Si aucun coup ne suit, jouer le retour (`-fin`), qui ramène à la garde un pied après l'autre. À couper si le joueur court.
- L'arme suit `Weapon.R`.

## Dague
60 i/s. `Startup` 0,05, `Blow` 0,1167, `Length` 0,2167. Retours : 0,20 s.

| Ordre | Clip | Geste | Pied qui avance | L | Retour à la garde |
|---|---|---|---|---|---|
| 1 | `dague-ouvre` | taille horizontale, droite à gauche | droit | 0,3 m | `dague-ouvre-fin` (nouveau) |
| 2 | `dague-a` | revers remontant, gauche à droite | gauche | 0,3 m | `dague-fin-a` |
| 3 | `dague-b` | estoc court | droit | 0,3 m | `dague-fin-b` |
| 4 | `dague-c` (nouveau) | plongeon en prise inversée, haut droit à bas gauche | gauche | 0,3 m | `dague-c-fin` (nouveau) |
| 5 | `dague-d` (nouveau) | tour complet vers la droite, lame sortie, petit bond | les deux | 0,8 m | `dague-d-fin` (nouveau) |

Puis retour à 1.

- **Prise inversée** : `Weapon.R` tourne de 180° dans la main, à la fin du 3 et à la fin du 4. Son orientation doit donc être lue dans le clip, jamais reprise de la garde.
- **Tour du 5** : le bassin fait un tour entier. Ne pas mélanger ce clip au milieu avec un autre, il prendrait le chemin court.
- **Dégâts** (image 3) : lame devant, à 7° de l'axe au plus. Pointe à 1,3 m du centre au moins, pour une portée de 1,1 m.
