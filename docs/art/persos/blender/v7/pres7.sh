#!/bin/bash
# pres7.sh <arme> <sortie> <clip:image,...> : vues de pres des FBX livres (melee_controle.py)
cd "$(dirname "$0")/.."; W=$(cygpath -m $TEMP)/v7/pres-$1; rm -rf $W; "/c/Program Files (x86)/Steam/steamapps/common/Blender/blender.exe" -b --factory-startup -P v6/melee_controle.py -- $1 ../export $W suite=$(echo $3 | tr , '\n' | cut -d: -f1 | awk '!v[$0]++' | paste -sd,) pres=$3 2>&1 | grep -iE "error|line "
N=$(echo $3 | tr , '\n' | wc -l); T=$(mktemp -d); k=0; for v in a b c d; do for ((j=0;j<N;j++)); do cp $W/pres_$v$j.png $T/$(printf %03d $k).png; k=$((k+1)); done; done; ffmpeg -y -loglevel error -framerate 1 -i "$T/%03d.png" -vf "scale=300:-1,tile=${N}x4" -frames:v 1 -q:v 3 $2; rm -r $T
