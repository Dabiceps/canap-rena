#!/bin/bash
# bash shots-v4.sh <dossier absolu> : planches de la v4 (L trait net, M sang d'étoile, N pinceau), une version par processus
o=$1;ps=();bad=0
for d in L M N;do node capture.mjs "$o/$d-groupe.png" "m=groupe&d=$d&dist=6.9" "$o/$d-visages.png" "m=portrait&d=$d&h=880" "$o/$d-jeu.png" "m=iso&d=$d" "$o/$d-silhouettes.png" "m=sil&d=$d&h=560" & ps+=($!);done
for p in "${ps[@]}";do wait $p||bad=1;done;exit $bad
