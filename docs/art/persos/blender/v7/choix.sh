#!/bin/bash
# choix.sh <dossier> <sortie> <cams> <images "0 1 2"> <clip>... : planche avec seulement ces images
D=$1; O=$2; V=$3; I=$4; shift 4; T=$(mktemp -d); P=(); N=$(echo $I | wc -w)
for c in $(echo $V | tr , ' '); do for n in "$@"; do j=0; for i in $I; do cp $D/${n}_$c$(printf %03d $i).png $T/${n}_$c$(printf %03d $j).png; j=$((j+1)); done; done; "$(dirname "$0")/planche7.sh" $T $T/$c.png $c $N ${Z:-240} "$@"; P+=(-i $T/$c.png); done
[ ${#P[@]} = 2 ] && ffmpeg -y -loglevel error "${P[@]}" -q:v 3 $O || ffmpeg -y -loglevel error "${P[@]}" -filter_complex vstack=inputs=$((${#P[@]}/2)) -q:v 3 $O; rm -r $T
