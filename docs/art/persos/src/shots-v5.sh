#!/bin/bash
# bash shots-v5.sh <dossier absolu> [P Q ...] : planches de la v5, quatre DA à la fois
o=$1;shift;D=${*:-P Q R S T U V W};export o
echo $D|tr ' ' '\n'|xargs -P 4 -I{} bash -c 'node capture.mjs "$o/{}-groupe.png" "m=groupe&d={}&dist=6.9" "$o/{}-visages.png" "m=portrait&d={}&h=880" "$o/{}-jeu.png" "m=iso&d={}" "$o/{}-silhouettes.png" "m=sil&d={}&h=560"'
