#!/bin/bash
# bash shots.sh dossier : toutes les planches (groupe, vue de jeu, silhouettes 64 px, gabarit unique)
o=$1;a=();for d in A B C;do a+=("$o/$d-groupe.png" "m=groupe&d=$d" "$o/$d-jeu.png" "m=iso&d=$d" "$o/$d-silhouettes.png" "m=sil&d=$d&h=560" "$o/$d-unique.png" "m=groupe&d=$d&u=1" "$o/$d-unique-silhouettes.png" "m=sil&d=$d&h=560&u=1");done;node capture.mjs "${a[@]}"
