#!/bin/bash
# bash shots.sh <dossier absolu> [D E F] : toutes les planches v2, un processus par style
o=$1;shift;ps=();bad=0
for d in ${@:-D E F};do l=${d,,};a=("$o/$d-groupe.png" "m=grille&d=$d" "$o/$d-mains.png" "m=mains&d=$d" "$o/$d-attaque.png" "m=mains&d=$d&s=2" "$o/$d-jeu.png" "m=iso&d=$d" "$o/$d-silhouettes.png" "m=sil&d=$d&h=560")
for i in 0 1 2 3 4 5 6;do a+=("$o/$l$((i+1)).png" "m=carte&d=$d&i=$i&w=640&h=560");done
node capture.mjs "${a[@]}" & ps+=($!);done
for p in "${ps[@]}";do wait $p||bad=1;done;exit $bad
