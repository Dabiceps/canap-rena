#!/bin/bash
# bash shots.sh <dossier absolu> [A B C] : planches (groupe, mains, jeu, silhouettes) et une image par arme
o=$1;shift;for d in ${@:-A B C};do a=("$o/$d-groupe.png" "m=grille&d=$d" "$o/$d-mains.png" "m=mains&d=$d" "$o/$d-jeu.png" "m=iso&d=$d" "$o/$d-silhouettes.png" "m=sil&d=$d&h=640")
for i in 0 1 2 3 4 5 6;do a+=("$o/${d,,}$((i+1)).png" "m=carte&d=$d&i=$i&w=640&h=560");done;node capture.mjs "${a[@]}" & done;wait
