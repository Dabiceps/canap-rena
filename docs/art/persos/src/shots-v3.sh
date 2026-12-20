#!/bin/bash
# bash shots-v3.sh <dossier absolu> : planches de la v3 (H cheveux, I vêtement, K corps)
o=$1;a=();for d in H I K;do a+=("$o/$d-groupe.png" "m=groupe&d=$d" "$o/$d-jeu.png" "m=iso&d=$d" "$o/$d-silhouettes.png" "m=sil&d=$d&h=560");done;node capture.mjs "${a[@]}"
