#!/bin/bash
# bande.sh <dossier> <sortie.jpg> <clip> [<clip>...] : une ligne vue du jeu (j) par clip, plus le profil (c) en dessous. 11 images au plus.
D=$1; O=$2; shift 2; T=$(mktemp -d); k=0
for c in $*; do for v in c j; do i=0; for f in $(ls $D/${c}_${v}[0-9][0-9].png | head -11); do cp $f $T/$(printf %02d $k)_$(printf %02d $i).png; i=$((i+1)); done
 ffmpeg -y -loglevel error -framerate 1 -i "$T/$(printf %02d $k)_%02d.png" -vf "scale=180:-1,tile=11x1" -frames:v 1 $T/r$(printf %02d $k).png; k=$((k+1)); done; done
ffmpeg -y -loglevel error -framerate 1 -i "$T/r%02d.png" -vf "tile=1x$k" -frames:v 1 -q:v 3 $O; rm -r $T
